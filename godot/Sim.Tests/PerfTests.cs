// The simulation's cost in the heaviest battles a player meets (PLAN.md, performance passes):
// milliseconds and bytes allocated a step, part by part, on worlds made the same way every run.
// A measure, not a check, run when asked:
//   PERF=1 dotnet test godot/Sim.Tests -c Release --filter Measures_the_simulation --logger "console;verbosity=detailed"
// PERF=six,sandbox,... measures only those worlds (stress, dense, high, none, six, sandbox); PERF_SECONDS=60 the
// time measured in each. PERF_SAVES=DIR also writes the skirmish worlds there as battle saves, as they stand
// when the measure starts, for the game's own measure (--load=FILE --measure). Each world's digest at
// the end (Replays.Digest, then the whole state's) says whether a change kept the battles the same; the
// whole state's has come in one of two variants from one process to the next, the battle the same
// (PLAN.md, fifth performance pass): compare it with a run that printed the same variant for another world.
using System.Diagnostics;
using System.Security.Cryptography;
using SandboxShip.Sim.Data;
using Xunit;
using Xunit.Abstractions;

namespace SandboxShip.Sim.Tests;

public class PerfTests(ITestOutputHelper output)
{
    /// <summary>Steps.StepWorld's parts, in its order, each timed on its own.</summary>
    static readonly (string Name, Action<World, double> Run)[] Parts =
    [
        ("grille", (w, _) => w.Grid.Rebuild(w.Entities)),
        ("ia", Ai.UpdateAI),
        ("économie", (w, dt) =>
        {
            Structures.UpdateEconomy(w, dt);
            Structures.UpdateProduction(w, dt);
            Reserves.Update(w, dt);
            Structures.UpdateResearch(w, dt);
            Structures.UpdateConstruction(w, dt);
            Structures.UpdateRebuild(w, dt);
            Structures.UpdateHangars(w, dt);
        }),
        ("vision", Vision.UpdateVision),
        ("ciblage", Combat.UpdateTargeting),
        ("capacités", AbilitySystem.UpdateAbilities),
        ("mouvement", (w, dt) =>
        {
            Movement.UpdateShips(w, dt);
            Movement.Drift(w, dt);
            Terrains.Update(w, dt);
        }),
        ("séparation", (w, _) => Movement.Separate(w)),
        ("attaches", (w, _) => Worlds.AttachHardpoints(w)),
        ("armes", Combat.UpdateWeapons),
        ("projectiles", Combat.UpdateProjectiles),
        ("réparation", (w, dt) =>
        {
            Combat.UpdateRepair(w, dt);
            Combat.UpdateShields(w, dt);
        }),
        ("morts", (w, _) => Worlds.RemoveDead(w)),
        ("fin", (w, dt) =>
        {
            Modes.Update(w, dt);
            Worlds.CheckVictory(w);
            w.History?.Step(w);
        }),
    ];

    /// <summary>One world to measure: how it is made, and the sides a campaign battle's AI plays (none in a skirmish).</summary>
    sealed record Case(string Key, string Name, Func<World> Make, Side[] CampaignSides);

    static readonly Side A = Lobby.SideOf(0), D = Lobby.SideOf(1);

    static IEnumerable<Case> Cases() =>
    [
        new("stress", "bataille de mesure (--start=stress)", () => Stress.Create(7), []),
        new("dense", "bataille de mesure en terrain dense", () => Stress.Create(7, TerrainDensity.Dense), []),
        new("high", "bataille de campagne, deux flottes au plafond Élevé", () => Stress.Planet(7, Reserves.CapPoints(FleetCap.High)), [A, D]),
        new("none", "bataille de campagne, trois fois la flotte de mesure (hors plafond)", () => Stress.Planet(7, 0), [A, D]),
        new("six", "escarmouche à six camps, carte immense, 30 min jouées", () => SixSides(30), []),
        new("sandbox", "bac à sable, deux armées jusqu'à la limite", () => Sandbox(), []),
    ];

    /// <summary>A step of the simulation, as Steps.StepWorld plays it, each part timed and its allocations counted.</summary>
    static void Step(World w, Side[] campaign, double[] ms, long[] bytes)
    {
        w.StepCount++;
        w.Time += Steps.Step;
        for (var i = 0; i <= Parts.Length; i++)
        {
            var t = Stopwatch.GetTimestamp();
            var b = GC.GetAllocatedBytesForCurrentThread();
            if (i < Parts.Length) Parts[i].Run(w, Steps.Step);
            else if (campaign.Length > 0) Battle.UpdateBattleAI(w, campaign, Steps.Step);
            ms[i] += Stopwatch.GetElapsedTime(t).TotalMilliseconds;
            bytes[i] += GC.GetAllocatedBytesForCurrentThread() - b;
        }
    }

    /// <summary>
    /// A skirmish of six AIs on the largest map, the colossus's raid on as the lobby has it, three of
    /// them hard, played `minutes` ahead: a late game with every side's fleet built up.
    /// </summary>
    public static World SixSides(double minutes)
    {
        Slot Seat(int i, Difficulty d) => new(Lobby.SideOf(i), (Faction)(i % 3), 0, d);
        var w = Scenario.CreateSkirmish(new SkirmishOptions
        {
            Seed = 11, Size = MapSize.Immense, Raid = true,
            Slots = [.. Enumerable.Range(0, 6).Select(i => Seat(i, i < 3 ? Difficulty.Normal : Difficulty.Hard))],
        });
        while (w.Time < minutes * 60 && w.Winner is null)
        {
            Steps.StepWorld(w);
            w.Events.Clear();
        }
        return w;
    }

    /// <summary>
    /// The sandbox as a player fills it: two armies spawned face to face in the middle (the stress
    /// scene's fleet three times over, alternately, until the sandbox's limit refuses more), then
    /// both sides set on the AI, which the sandbox's tools allow.
    /// </summary>
    public static World Sandbox()
    {
        var w = Scenario.CreateSkirmish(new SkirmishOptions
        {
            Slots = [new(Faction.Klaed, Faction.Klaed), new(Faction.Nairan, Faction.Nairan)], Credits = 50000, Seed = 7, Size = MapSize.Large, Fog = false,
        });
        w.SandboxTools = true;
        var fleet = Stress.Armada().SelectMany(k => Enumerable.Repeat(k.Key, k.Value * 3)).OrderByDescending(c => Ships.Defs[c].Radius).ToList();
        var (cx, cy) = (w.Width / 2, w.Height / 2);
        var done = false;
        for (var k = 0; k < fleet.Count && !done; k++)
        {
            foreach (var (race, dir) in new[] { (Faction.Klaed, -1), (Faction.Nairan, 1) })
            {
                // Rows of 24 across the map's middle, the heaviest nearest the other army.
                var (row, col) = (k / 24, k % 24);
                var spawn = new Command.Spawn(race, Ids.Of(fleet[k]), cx + dir * (700 + row * 110), cy + (col - 11.5) * 110, dir < 0 ? 0 : Math.PI);
                if (!Commands.Apply(w, Faction.Klaed, spawn).Ok) done = true;
            }
        }
        Assert.True(Commands.Apply(w, Faction.Klaed, new Command.SetAI(Faction.Klaed, Difficulty.Normal)).Ok);
        Assert.True(Commands.Apply(w, Faction.Klaed, new Command.SetAI(Faction.Nairan, Difficulty.Normal)).Ok);
        return w;
    }

    [Fact]
    public void Measures_the_simulation()
    {
        if (Environment.GetEnvironmentVariable("PERF") is not { } which) return;
        var seconds = double.Parse(Environment.GetEnvironmentVariable("PERF_SECONDS") ?? "60", System.Globalization.CultureInfo.InvariantCulture);
        var saves = Environment.GetEnvironmentVariable("PERF_SAVES");
        foreach (var c in Cases().Where(c => which == "1" || which.Split(',').Contains(c.Key)))
        {
            var clock = Stopwatch.StartNew();
            var w = c.Make();
            var made = clock.Elapsed.TotalSeconds;
            if (saves is not null && w.Origin is not null)
            {
                // The view: the middle of the fight, or on a map that large, the player's station.
                var player = w.Factions.Keys.First();
                var (x, y) = c.Key == "six" && Worlds.StationOf(w, player) is { } home ? (home.X, home.Y) : (w.Width / 2, w.Height / 2);
                var head = new BattleSaveHead(player, BattleSaves.NewBattleId(), c.Key == "sandbox", new BattleView(x, y, 0.5, new Dictionary<int, int[]>()), "perf", 0, c.Key);
                Assert.True(BattleSaves.Save(Path.Combine(saves, c.Key + BattleSaves.Extension), w, head));
            }
            var ms = new double[Parts.Length + 1];
            var bytes = new long[Parts.Length + 1];
            var steps = new List<double>();
            var entities = new List<int>();
            var gc0 = GC.CollectionCount(0);
            var total0 = GC.GetAllocatedBytesForCurrentThread();
            var count = (int)Math.Round(seconds / Steps.Step);
            for (var i = 0; i < count && w.Winner is null; i++)
            {
                var t = Stopwatch.GetTimestamp();
                // The first seconds pay for the JIT: kept apart from the parts.
                if (i < 300) StepWhole(w, c.CampaignSides);
                else Step(w, c.CampaignSides, ms, bytes);
                if (i >= 300)
                {
                    steps.Add(Stopwatch.GetElapsedTime(t).TotalMilliseconds);
                    entities.Add(w.Entities.Count);
                }
                w.Events.Clear();
            }
            var n = steps.Count;
            var sorted = steps.Order().ToList();
            output.WriteLine($"{c.Name} : faite en {made:0.0} s ; {n} pas mesurés, {entities.Average():0} entités en moyenne ({entities.Max()} au plus), {w.Projectiles.Count} tirs à la fin");
            output.WriteLine($"  ms par pas : moyenne {steps.Average():0.000}, médiane {sorted[n / 2]:0.000}, 95e centile {sorted[n * 95 / 100]:0.000}, pire {sorted[^1]:0.00} ; "
                + $"{(GC.GetAllocatedBytesForCurrentThread() - total0) / (double)count / 1024:0.00} Kio alloués par pas, {GC.CollectionCount(0) - gc0} collectes");
            var parts = Parts.Select(p => p.Name).Append("ia de campagne").Select((name, i) => (name, ms: ms[i] / n, kib: bytes[i] / (double)n / 1024)).Where(p => p.ms > 0.0005 || p.kib > 0);
            output.WriteLine("  parties (ms, Kio par pas) : " + string.Join(", ", parts.OrderByDescending(p => p.ms).Select(p => $"{p.name} {p.ms:0.000} / {p.kib:0.00}")));
            output.WriteLine($"  empreinte {Replays.Digest(w):X8}, état {Convert.ToHexString(SHA256.HashData(StateWire.Write(w)))[..16]} à {w.Time:0.00} s");
        }
    }

    /// <summary>
    /// Targeting alone, on a frozen fight: the scene's world played 20 s, then every retarget forced due and
    /// Combat.UpdateTargeting timed, `rounds` times (PERF_TARGETING=rounds). The machine's noise is
    /// mostly additive: compare the minimum and the median of two builds, not one run.
    /// </summary>
    [Fact]
    public void Measures_targeting()
    {
        if (Environment.GetEnvironmentVariable("PERF_TARGETING") is not { } r) return;
        foreach (var c in Cases().Where(c => c.Key is "stress" or "none" or "sandbox"))
        {
            var w = c.Make();
            for (var i = 0; i < 1200 && w.Winner is null; i++)
            {
                StepWhole(w, c.CampaignSides);
                w.Events.Clear();
            }
            var times = new List<double>();
            for (var k = 0; k < int.Parse(r); k++)
            {
                foreach (var e in w.Entities) e.Retarget = 0;
                var t = Stopwatch.GetTimestamp();
                Combat.UpdateTargeting(w, 0);
                times.Add(Stopwatch.GetElapsedTime(t).TotalMilliseconds);
            }
            times.Sort();
            output.WriteLine($"ciblage forcé, {c.Key} : {w.Entities.Count} entités, minimum {times[0]:0.00} ms, médiane {times[times.Count / 2]:0.00} ms");
        }
    }

    static void StepWhole(World w, Side[] campaign)
    {
        Steps.StepWorld(w);
        if (campaign.Length > 0) Battle.UpdateBattleAI(w, campaign, Steps.Step);
    }

    /// <summary>The measure's step is Steps.StepWorld's, part for part: a part added there and forgotten here shows.</summary>
    [Fact]
    public void The_measured_step_is_the_simulation_s()
    {
        var (a, b) = (Stress.Create(7), Stress.Create(7));
        var (ms, bytes) = (new double[Parts.Length + 1], new long[Parts.Length + 1]);
        for (var i = 0; i < 90; i++)
        {
            Steps.StepWorld(a);
            Step(b, [], ms, bytes);
        }
        Assert.Equal(Replays.Digest(a), Replays.Digest(b));
        Assert.Equal(StateWire.Write(a), StateWire.Write(b));
    }
}
