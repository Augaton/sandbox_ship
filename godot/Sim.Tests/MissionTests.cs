using SandboxShip.Sim.Data;
using Xunit;
using Xunit.Abstractions;

namespace SandboxShip.Sim.Tests;

public class MissionTests(ITestOutputHelper output)
{
    public static TheoryData<string> Ids => [.. Missions.All.Select(m => m.Id)];

    static MissionRun Start(string id, Difficulty difficulty = Difficulty.Normal) => Missions.Find(id)!.Create(difficulty);

    sealed record Record(bool Won, double Time, List<string> Said, double Slowest);

    static Record Play(MissionRun run, bool active, double limit, Action<MissionRun>? watch = null)
    {
        var w = run.World;
        var said = new List<string>();
        if (active) Commands.Apply(w, run.Player, new Command.SetAutoAbilities(true));
        if (active && Worlds.StationOf(w, run.Player) is not null) w.Factions[run.Player].AI = Worlds.NewAI();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (w.Winner is null && w.Time < limit)
        {
            Steps.StepWorld(w);
            if (active && w.StepCount % 60 == 0) Command(run);
            watch?.Invoke(run);
            foreach (var e in w.Events) if (e is MissionSaid s) said.Add(s.Line.Text);
            w.Events.Clear();
        }
        return new Record(Worlds.Won(w, run.Player), w.Time, said, clock.Elapsed.TotalMilliseconds / Math.Max(1, w.StepCount));
    }

    static string Stuck(World w, Side side) => string.Join(" | ", w.Entities.Where(e => e.Side == side && e.Kind == EntityKind.Ship).Take(5).Select(e => $"{e.Cls} {e.X:F0},{e.Y:F0} {e.Order?.Type}>{e.Order?.X:F0},{e.Order?.Y:F0} cible {(w.Entities.Get(e.TargetId) is { } t ? $"{t.Side} {t.Kind} {t.X:F0},{t.Y:F0}" : "-")} {e.Stance}"));

    static void Command(MissionRun run)
    {
        var w = run.World;
        var idle = w.Entities.Where(e => e.Side == run.Player && e.Kind == EntityKind.Ship && !e.Launched && !e.Pod && !e.Mending && !e.Retreating && (e.Order is not { Type: OrderType.AttackMove } o || run.Mark is { } m && Worlds.Hypot(o.X - m.X, o.Y - m.Y) > 500)).ToList();
        if (idle.Count == 0) return;
        var charge = w.Entities.Where(e => e.Kind == EntityKind.Ship && e.Side != run.Player && e.Side != run.Foe && Worlds.Allies(w, e.Side, run.Player)).ToList();
        if (run is ConvoyMission && charge.Count > 0)
        {
            var last = charge.MinBy(e => e.X)!;
            Movement.IssueMove(w, idle.Where(e => Worlds.Dist(e, last) > 350).Select(e => e.Id), last.X + 200, last.Y, true);
        }
        else if (run.Mark is { } mark && (Worlds.StationOf(w, run.Player) is null || run is EmberMission)) Movement.IssueMove(w, idle.Select(e => e.Id), mark.X, mark.Y, true);
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void A_mission_starts_with_its_goals_and_can_be_made_again(string id)
    {
        foreach (var d in Enum.GetValues<Difficulty>())
        {
            var run = Start(id, d);
            Assert.Same(run, run.World.Script);
            Assert.NotEmpty(run.Goals);
            Assert.All(run.Goals, g => Assert.Equal(GoalState.Open, g.State));
            Assert.Contains(run.World.Entities, e => e.Side == run.Player && e.Kind == EntityKind.Ship);
            Assert.True(BattleSaves.CanSave(run.World));
            Assert.Equal(Missions.Find(id)!.Races.Order(), run.World.Factions.Values.Select(f => f.Race).Order());
        }
        var (a, b) = (Start(id), Start(id));
        Steps.Run(a.World, 40);
        Steps.Run(b.World, 40);
        Assert.Equal(a.World.Entities.Select(e => (e.Id, e.X, e.Y, e.Hull)), b.World.Entities.Select(e => (e.Id, e.X, e.Y, e.Hull)));
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void A_mission_played_is_won(string id)
    {
        var run = Start(id);
        var r = Play(run, true, 3000);
        output.WriteLine($"{id} : {(r.Won ? "gagnée" : "perdue")} en {r.Time / 60:F1} min, {r.Slowest:F2} ms par pas");
        foreach (var line in r.Said) output.WriteLine($"  {line}");
        Assert.True(r.Won, $"{id} : {run.LastWord?.Text ?? "sans fin"}, {r.Time:F0} s");
        Assert.All(run.Goals.Where(g => !g.Optional), g => Assert.Equal(GoalState.Done, g.State));
        Assert.NotNull(run.LastWord);
    }

    sealed class MeasuredIds : TheoryAttribute
    {
        public MeasuredIds()
        {
            if (Environment.GetEnvironmentVariable("BALANCE") is null) Skip = "mesure : à lancer avec BALANCE=1";
        }
    }

    [MeasuredIds]
    [MemberData(nameof(Ids))]
    public void Measures_missions(string id)
    {
        var games = Enum.GetValues<Difficulty>().SelectMany(d => Enumerable.Range(0, 8).Select(k => (Difficulty: d, Seed: k))).ToList();
        var results = new Record[games.Count];
        var last = new string[games.Count];
        Parallel.For(0, games.Count, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, i =>
        {
            var run = Start(id, games[i].Difficulty);
            run.World.Seed += games[i].Seed * 7919;
            var fell = 0.0;
            results[i] = Play(run, true, 2700, r =>
            {
                if (fell == 0 && r is ForgeMission && !r.World.Entities.Any(e => e.Hero == Missions.HeroOf(Warlord.Vorrak))) fell = r.World.Time;
            });
            var idle = Play(Start(id, games[i].Difficulty), false, 900);
            last[i] = $"{results[i].Time / 60:F0}{(results[i].Won ? "+" : run.World.Winner is null ? "=" : "-")}{(fell > 0 ? $"(V{fell / 60:F0})" : "")}{(idle.Won ? " SANS JOUER" : "")}{(run.World.Winner is null ? $" [{string.Join(", ", run.Goals.Select(g => $"{g.Text} {g.State} {g.Count}"))} ; {string.Join(" ", run.World.Entities.Where(e => e.Kind == EntityKind.Ship).GroupBy(e => (e.Race, e.Order?.Type, e.Mending)).Select(g => $"{g.Key}x{g.Count()}@{g.First().X:F0},{g.First().Y:F0}"))} ; {Stuck(run.World, run.Player)}]" : "")}";
        });
        foreach (var d in Enum.GetValues<Difficulty>())
        {
            var mine = Enumerable.Range(0, games.Count).Where(i => games[i].Difficulty == d).ToList();
            output.WriteLine($"{id} {d} : {mine.Count(i => results[i].Won)}/{mine.Count}  {string.Join(" ", mine.Select(i => last[i]))}");
        }
    }

    static byte[] Saved(MissionRun run)
    {
        using var ms = new MemoryStream();
        BattleSaves.Write(ms, run.World, new BattleSaveHead(run.Player, "0123456789abcdef", false, new BattleView(1, 2, 1, new Dictionary<int, int[]>()), "test", 1_800_000_000_000));
        return ms.ToArray();
    }

    static void Advance(MissionRun run, double seconds)
    {
        for (var end = run.World.Time + seconds; run.World.Time < end && run.World.Winner is null;)
        {
            Steps.StepWorld(run.World);
            if (run.World.StepCount % 60 == 0) Command(run);
            run.World.Events.Clear();
        }
    }

    [Theory]
    [InlineData("braise", 100, 120)]
    [InlineData("braise", 298, 15)]
    [InlineData("convoi", 90, 90)]
    [InlineData("prime", 170, 90)]
    [InlineData("forge", 250, 60)]
    [InlineData("forge", 560, 60)]
    public void A_mission_read_back_plays_on_exactly_as_the_one_left_running(string id, double before, double after)
    {
        var run = Start(id, Difficulty.Hard);
        Commands.Apply(run.World, run.Player, new Command.SetAutoAbilities(true));
        if (Worlds.StationOf(run.World, run.Player) is not null) run.World.Factions[run.Player].AI = Worlds.NewAI();
        Advance(run, before);
        var save = BattleSaves.Read(new MemoryStream(Saved(run)));
        Assert.Equal((id, Difficulty.Hard), (save.Info.Mission, save.Info.Options.Difficulty));
        var copy = save.World.Script;
        Assert.IsType(run.GetType(), copy);
        Assert.Same(save.World, copy!.World);
        Assert.Equal(StateWire.Write(run.World), StateWire.Write(copy.World));
        Advance(run, after);
        Advance(copy, after);
        Assert.Null(BattleSaveTests.Diff(run.World, copy.World));
        Assert.Equal(run.Goals.Select(g => (g.State, g.Count)), copy.Goals.Select(g => (g.State, g.Count)));
    }

    [Fact]
    public void A_mission_over_is_not_saved_and_one_forged_is_refused()
    {
        const System.Reflection.BindingFlags own = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        void Refused(MissionRun run, [System.Runtime.CompilerServices.CallerLineNumber] int line = 0)
        {
            var e = Xunit.Record.Exception(() => BattleSaves.Read(new MemoryStream(Saved(run))));
            Assert.True(e is InvalidDataException, $"ligne {line} : {e}");
        }
        MissionRun With(string id, string field, object? value)
        {
            var run = Start(id);
            var at = run.GetType().GetField(field, own) ?? typeof(MissionRun).GetField(field, own)!;
            at.SetValue(run, value);
            return run;
        }
        BattleSaves.Read(new MemoryStream(Saved(Start("forge"))));
        Refused(With("forge", "fired", new bool[3]));
        Refused(With("forge", "next", double.NaN));
        Refused(With("forge", "hunts", new Dictionary<int, Point> { [1] = new(double.NaN, 4) }));
        Refused(With("forge", "raze", null));
        var torn = Start("forge");
        torn.World.Script = Start("forge");
        Refused(torn);
        var alone = Start("prime");
        alone.World.Factions.Remove(Faction.Vahri);
        Refused(alone);
        var both = Start("braise");
        both.World.Origin = new SkirmishOptions();
        Refused(both);
        var lost = Start("braise");
        foreach (var e in lost.World.Entities) if (e.Side == lost.Player) e.Hull = 0;
        Steps.Run(lost.World, 1);
        Assert.True(lost.Ending);
        Assert.False(BattleSaves.CanSave(lost.World));
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void A_mission_ends_lost_once_the_player_has_nothing_left(string id)
    {
        var run = Start(id);
        Steps.Run(run.World, 5);
        foreach (var e in run.World.Entities) if (e.Side == run.Player || e.Side == (Side)Faction.Orghast) e.Hull = 0;
        Steps.Run(run.World, 6);
        Assert.Equal(run.Foe, run.World.Winner);
        Assert.NotNull(run.LastWord);
        Assert.All(run.Goals, g => Assert.Equal(GoalState.Failed, g.State));
    }

    [Fact]
    public void The_convoy_waits_for_its_escort()
    {
        var run = Start("convoi");
        var w = run.World;
        Side orghast = Faction.Orghast;
        double Lead() => w.Entities.Where(e => e.Side == orghast && e.Kind == EntityKind.Ship).Max(e => e.X);
        Steps.Run(w, 10);
        var from = Lead();
        Assert.True(from > 560);
        foreach (var e in w.Entities) if (e.Side == run.Player && e.Kind == EntityKind.Ship) (e.X, e.GuardX, e.Stance) = (6500, 6500, Stance.Hold);
        Steps.Run(w, 5);
        from = Lead();
        Steps.Run(w, 20);
        Assert.InRange(Lead() - from, -5, 5);
    }

    [Fact]
    public void Sirra_changes_sides_instead_of_dying()
    {
        var run = Start("prime");
        var w = run.World;
        Side vahri = Faction.Vahri;
        Steps.Run(w, 152);
        Assert.True(Worlds.Foes(w, vahri, run.Player));
        var sirra = w.Entities.Single(e => e.Hero == Missions.HeroOf(Warlord.Sirra));
        sirra.Hull = sirra.MaxHull * 0.4;
        Steps.StepWorld(w);
        Assert.True(Worlds.Allies(w, vahri, run.Player));
        Assert.True(sirra.Hull >= sirra.MaxHull * BountyMission.Yield);
        Assert.DoesNotContain(w.Entities, e => e.Side == run.Player && w.Entities.Get(e.TargetId)?.Side == vahri);
        Assert.Equal(GoalState.Done, run.Goals[1].State);
    }

    [Fact]
    public void Every_warlord_who_speaks_belongs_to_the_mission()
    {
        foreach (var m in Missions.All)
        {
            Assert.NotEmpty(m.Brief);
            Assert.All(m.Brief, l => Assert.Contains(Missions.RaceOf(l.Who), Missions.All.SelectMany(x => x.Races)));
        }
        Assert.Equal(Missions.All.Count, Missions.All.Select(m => m.Id).Distinct().Count());
    }

    [Fact]
    public void Missions_open_one_after_the_other_and_keep_the_hardest_win()
    {
        var p = new Profile();
        var win = new BattleRecap(LobbyMode.Skirmish, true, Faction.Nairan, 600, 10, 2, 3);
        Assert.True(Missions.Open(p.Stats, 0));
        Assert.False(Missions.Open(p.Stats, 1));
        Profiles.RecordMission(p, "braise", Difficulty.Hard, win with { Won = false }, 1);
        Assert.False(Missions.Open(p.Stats, 1));
        Profiles.RecordMission(p, "braise", Difficulty.Hard, win, 1);
        Profiles.RecordMission(p, "braise", Difficulty.Easy, win, 1);
        Profiles.RecordMission(p, "inconnue", Difficulty.Easy, win, 1);
        Assert.True(Missions.Open(p.Stats, 1));
        var back = Profiles.Parse(Profiles.Serialize(p));
        Assert.Equal((int)Difficulty.Hard, back.Stats.Missions["braise"]);
        Assert.Single(back.Stats.Missions);
        Assert.Empty(p.Stats.Played);
        foreach (var m in Missions.All.Skip(1)) Profiles.RecordMission(p, m.Id, Difficulty.Normal, win, 1);
        Assert.Contains("missions", p.Unlocked.Keys);
        Assert.DoesNotContain("missions-hard", p.Unlocked.Keys);
        Assert.Empty(Profiles.Parse("""{"Stats":{"Missions":{"faux":9}}}""").Stats.Missions);
    }
}
