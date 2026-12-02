// What veterans change, AI against AI: the same skirmishes played twice, once as the rules are,
// once with every rank and all experience taken away as soon as earned. Prints win rates, game
// lengths and how far ships rose, class by class (highest rank reached, median and top experience),
// and what became of the elites' crews (Rescues.cs): pods out, taken aboard, shot down, crews boarded.
// A measure, not a check, and a long one: it only runs when asked,
//   VETERANS=1 dotnet test Sim.Tests --filter VeteransMeasure --logger "console;verbosity=detailed"
// VETERANS=FILE: the lines go to that file as well, as they come. SEEDS=N: N seeds per pair of
// races instead of 3 (18 skirmishes a series).
using SandboxShip.Sim.Data;
using Xunit;
using Xunit.Abstractions;

namespace SandboxShip.Sim.Tests;

public class VeteransMeasureTests(ITestOutputHelper output)
{
    static readonly int Seeds = int.TryParse(Environment.GetEnvironmentVariable("SEEDS"), out var n) && n > 0 ? n : 3;
    const double Limit = 60 * 60;
    const double Dt = 1.0 / 30;

    [Fact]
    public void Measures_what_veterans_change()
    {
        if (Environment.GetEnvironmentVariable("VETERANS") is null) return;
        Series(true);
        Series(false);
    }

    void Series(bool veterans)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var wins = Factions.All.ToDictionary(f => f, _ => 0);
        var games = Factions.All.ToDictionary(f => f, _ => 0);
        var lengths = new List<double>();
        // Ships built, and the highest rank each reached.
        var reached = new int[Veterans.MaxRank + 1];
        // Each ship's class, highest rank and most experience, class by class at the end.
        var ships = new List<(ShipClass Cls, int Rank, double Xp)>();
        var draws = 0;
        // Escape pods by what became of them (CrewFate), and the crews that boarded a ship or still waited at the end.
        var fates = new int[3];
        int boarded = 0, waiting = 0;
        foreach (var a in Factions.All)
        {
            foreach (var b in Factions.All)
            {
                if (a == b) continue;
                for (var seed = 1; seed <= Seeds; seed++)
                {
                    var w = Scenario.CreateSkirmish(new SkirmishOptions { Player = a, Enemies = [b], EnemyAI = true, Seed = seed * 101 });
                    w.Factions[a].AI = Worlds.NewAI();
                    w.Factions[a].AutoAbilities = true;
                    var best = new Dictionary<int, (ShipClass Cls, int Rank, double Xp)>();
                    var rescued = 0;
                    while (w.Winner is null && w.Time < Limit)
                    {
                        Steps.StepWorld(w, Dt);
                        foreach (var e in w.Entities)
                        {
                            if (e.Kind != EntityKind.Ship || e.Launched || e.Pod) continue;
                            if (!veterans && (e.Rank > 0 || e.Xp > 0))
                            {
                                Veterans.Promote(w, e, 0);
                                e.Xp = 0;
                            }
                            var was = best.GetValueOrDefault(e.Id, (e.Cls, 0, 0));
                            best[e.Id] = (e.Cls, Math.Max(was.Rank, e.Rank), Math.Max(was.Xp, e.Xp));
                        }
                        foreach (var ev in w.Events)
                        {
                            if (ev is not CrewNews c) continue;
                            fates[(int)c.Fate]++;
                            if (c.Fate == CrewFate.Rescued) rescued++;
                        }
                        w.Events.Clear();
                    }
                    var left = w.Factions.Values.Sum(f => f.Crews.Total());
                    (boarded, waiting) = (boarded + rescued - left, waiting + left);
                    foreach (var ship in best.Values) reached[ship.Rank]++;
                    ships.AddRange(best.Values);
                    games[a]++;
                    games[b]++;
                    if (w.Winner is Side won)
                    {
                        wins[Worlds.RaceOf(w, won)]++;
                        lengths.Add(w.Time);
                    }
                    else draws++;
                    Say($"{a} contre {b}, graine {seed}: {(w.Winner is Side s ? Worlds.RaceOf(w, s).ToString() : "nul")} en {Js.Round(w.Time / 60)} min");
                }
            }
        }
        Say($"--- {(veterans ? "avec" : "sans")} vétérans ({Js.Round(clock.Elapsed.TotalMinutes)} min de calcul) ---");
        foreach (var f in Factions.All) Say($"{f}: {wins[f]} / {games[f]} ({Js.Round(100.0 * wins[f] / games[f])} %)");
        Say($"nuls ({Limit / 60} min sans vainqueur): {draws}");
        lengths.Sort();
        if (lengths.Count > 0)
            Say($"durée: médiane {Js.Round(lengths[lengths.Count / 2] / 60)} min, de {Js.Round(lengths[0] / 60)} à {Js.Round(lengths[^1] / 60)} min");
        var built = reached.Sum();
        Say($"vaisseaux: {built}, rang atteint: " + string.Join(", ", reached.Select((n, r) => $"{r}: {n} ({Js.Round(1000.0 * n / Math.Max(1, built)) / 10} %)")));
        if (!veterans) return;
        var (ejected, saved, downed) = (fates[(int)CrewFate.Ejected], fates[(int)CrewFate.Rescued], fates[(int)CrewFate.Lost]);
        Say($"capsules: {ejected} éjectées, {saved} recueillies ({Js.Round(100.0 * saved / Math.Max(1, ejected))} %), {downed} abattues, "
            + $"{ejected - saved - downed} encore en vol à la fin; équipages montés à bord: {boarded}, en attente à la fin: {waiting}");
        Say("classe | construits | rang max 0/1/2/3 | rang 1+ | élite | XP médiane | XP max");
        foreach (var cls in Enum.GetValues<ShipClass>())
        {
            var of = ships.Where(s => s.Cls == cls).ToList();
            if (of.Count == 0) continue;
            var ranks = Enumerable.Range(0, Veterans.MaxRank + 1).Select(r => of.Count(s => s.Rank == r)).ToList();
            var xp = of.Select(s => s.Xp).Order().ToList();
            double Share(int n) => Js.Round(1000.0 * n / of.Count) / 10;
            Say($"{cls} | {of.Count} | {string.Join("/", ranks)} | {Share(of.Count - ranks[0])} % | {Share(ranks[Veterans.MaxRank])} % "
                + $"| {Js.Round(100 * xp[xp.Count / 2]) / 100} | {Js.Round(100 * xp[^1]) / 100}");
        }
    }

    void Say(string line)
    {
        output.WriteLine(line);
        if (Environment.GetEnvironmentVariable("VETERANS") is { } file && file != "1") File.AppendAllText(file, line + "\n");
    }
}
