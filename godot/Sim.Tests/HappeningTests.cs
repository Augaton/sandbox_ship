using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim.Tests;

public class HappeningTests
{
    static readonly Side Klaed = Faction.Klaed, Nairan = Faction.Nairan;

    static World Battle(Difficulty? ai = null, bool events = true, BattleMode mode = BattleMode.Standard, int seed = 9) => Scenario.CreateSkirmish(new SkirmishOptions
    {
        Mode = mode, Seed = seed, Size = MapSize.Small, Events = events, Fog = true,
        Slots = [new(Klaed, Faction.Klaed, 0, ai), new(Nairan, Faction.Nairan, 0, ai)],
    });

    static World With(HappeningKind kind, int seed = 9, Difficulty? ai = null)
    {
        for (var i = seed; i < seed + 40; i++)
        {
            var w = Battle(ai, seed: i);
            w.Time = Happenings.CargoFrom + 60;
            Steps.StepWorld(w);
            if (w.Happening!.Kind == kind) return w;
        }
        throw new InvalidOperationException($"{kind}");
    }

    static int Fleet(World w) => w.Entities.Count(e => e.Kind == EntityKind.Ship && !e.Launched && e.Side == Klaed);

    static void Begin(World w)
    {
        while (!w.Happening!.Begun) Steps.StepWorld(w);
    }

    static World Copy(World w, Side viewer, out byte[] bytes)
    {
        using var ms = new MemoryStream();
        using (var bw = new BinaryWriter(ms)) Snapshot.Write(w, viewer, bw);
        bytes = ms.ToArray();
        var replica = new World();
        Snapshot.Read(new BinaryReader(new MemoryStream(bytes)), replica);
        return replica;
    }

    [Fact]
    public void Nothing_happens_when_turned_off_or_in_a_mode_without_events()
    {
        Assert.Null(Battle(events: false).Happening);
        Assert.Null(Battle(mode: BattleMode.Zones).Happening);
        Assert.NotNull(Battle(mode: BattleMode.Regicide).Happening);
    }

    [Fact]
    public void The_first_event_is_announced_at_four_minutes_and_begins_thirty_seconds_later()
    {
        var w = Battle();
        Steps.Run(w, Happenings.First - 1);
        Assert.Equal(HappeningKind.None, w.Happening!.Kind);
        w.Events.Clear();
        Steps.Run(w, 2);
        Assert.Contains(w.Events, e => e is HappeningNews { Phase: HappeningPhase.Announced });
        Assert.False(w.Happening.Begun);
        Steps.Run(w, Happenings.Warning);
        Assert.Contains(w.Events, e => e is HappeningNews { Phase: HappeningPhase.Begun });
    }

    [Fact]
    public void A_derelict_fleet_goes_to_whoever_holds_its_place()
    {
        var w = With(HappeningKind.Derelict);
        var h = w.Happening!;
        SpawnShip(w, Klaed, ShipClass.Frigate, h.X, h.Y);
        Steps.Run(w, Happenings.Warning / 2);
        Assert.Equal(0, h.Progress);
        Begin(w);
        var foe = SpawnShip(w, Nairan, ShipClass.Scout, h.X + 100, h.Y);
        Steps.StepWorld(w);
        Assert.True(h.Contested);
        w.Entities.Remove(foe.Id);
        var before = Fleet(w);
        w.Events.Clear();
        Steps.Run(w, Happenings.CaptureTime + 1);
        Assert.Contains(w.Events, e => e is HappeningNews { Phase: HappeningPhase.Claimed } n && n.Side == Klaed);
        Assert.Equal(before + Happenings.Ships(h.Value).Values.Sum(), Fleet(w));
        Assert.Equal(HappeningKind.None, h.Kind);
        Assert.True(h.Next >= w.Time + Happenings.Gap - 2);
    }

    [Fact]
    public void A_derelict_nobody_wants_drifts_away()
    {
        var w = With(HappeningKind.Derelict);
        Begin(w);
        w.Events.Clear();
        Steps.Run(w, Happenings.DerelictTime + 1);
        Assert.Contains(w.Events, e => e is HappeningNews { Phase: HappeningPhase.Lost });
    }

    [Fact]
    public void A_cargo_pays_whoever_shoots_it_down_and_is_known_to_all()
    {
        var w = With(HappeningKind.Cargo);
        Begin(w);
        var h = w.Happening!;
        var cargo = Happenings.Cargo(w)!;
        Assert.True(Modes.Known(w, cargo));
        var replica = Copy(w, Klaed, out _);
        Assert.NotNull(Happenings.Cargo(replica));
        var credits = w.Factions[Klaed].Credits;
        cargo.LastHitBy = Klaed;
        cargo.Hull = 0;
        RemoveDead(w);
        Assert.True(w.Factions[Klaed].Credits >= credits + h.Value);
        Assert.Equal(HappeningKind.None, h.Kind);
    }

    [Fact]
    public void A_cargo_left_alone_crosses_the_map_and_leaves_with_its_escort()
    {
        var w = With(HappeningKind.Cargo);
        Begin(w);
        var h = w.Happening!;
        for (var i = 0; i < 60 * 420 && h.Kind == HappeningKind.Cargo; i++) Steps.StepWorld(w);
        Assert.Contains(w.Events, e => e is HappeningNews { Kind: HappeningKind.Cargo, Phase: HappeningPhase.Lost });
        Assert.DoesNotContain(w.Entities, e => e.Race == Faction.Errant);
    }

    [Fact]
    public void A_flare_holds_every_shield_down_then_lets_them_come_back()
    {
        var w = With(HappeningKind.Flare);
        var ship = SpawnShip(w, Klaed, ShipClass.Frigate, 400, 400);
        Assert.True(ship.Shield > 0);
        Begin(w);
        Steps.Run(w, Happenings.FlareTime / 2);
        Assert.All(w.Entities, e => Assert.Equal(0, e.Shield));
        Steps.Run(w, Happenings.FlareTime);
        Assert.True(ship.Shield > 0);
    }

    [Theory]
    [InlineData(HappeningKind.Derelict)]
    [InlineData(HappeningKind.Cargo)]
    [InlineData(HappeningKind.Flare)]
    public void An_event_reads_back_from_a_snapshot(HappeningKind kind)
    {
        var w = With(kind);
        Begin(w);
        var replica = Copy(w, Klaed, out var bytes);
        Copy(replica, Klaed, out var again);
        Assert.Equal(bytes, again);
        var (h, r) = (w.Happening!, replica.Happening!);
        Assert.Equal((h.Kind, h.Begun, (float)h.X, (float)h.Y, h.Until, h.Value, h.Cargo), (r.Kind, r.Begun, (float)r.X, (float)r.Y, r.Until, r.Value, r.Cargo));
        Assert.Contains(replica.Events, e => e is HappeningNews { Phase: HappeningPhase.Begun });
    }

    [Theory]
    [InlineData(HappeningKind.Derelict)]
    [InlineData(HappeningKind.Cargo)]
    public void A_save_goes_on_as_the_battle_did(HappeningKind kind)
    {
        var w = With(kind, ai: Difficulty.Normal);
        Begin(w);
        Steps.Run(w, 5);
        w.Events.Clear();
        using var ms = new MemoryStream();
        BattleSaves.Write(ms, w, new BattleSaveHead(Klaed, "abc123", false, new BattleView(0, 0, 1, new Dictionary<int, int[]>()), "test", 0));
        ms.Position = 0;
        var back = BattleSaves.Read(ms).World;
        Assert.True(back.Origin!.Events);
        Steps.Run(w, 60);
        Steps.Run(back, 60);
        Assert.Equal(Replays.Digest(w), Replays.Digest(back));
    }

    [Fact]
    public void A_save_with_a_broken_event_is_refused()
    {
        var w = With(HappeningKind.Derelict);
        w.Happening!.X = double.NaN;
        using var ms = new MemoryStream();
        BattleSaves.Write(ms, w, new BattleSaveHead(Klaed, "abc123", false, new BattleView(0, 0, 1, new Dictionary<int, int[]>()), "test", 0));
        ms.Position = 0;
        Assert.Throws<InvalidDataException>(() => BattleSaves.Read(ms));
    }

    [Fact]
    public void The_AI_goes_for_a_derelict_and_an_easy_one_stays_home()
    {
        foreach (var level in new[] { Difficulty.Normal, Difficulty.Easy })
        {
            var w = With(HappeningKind.Derelict, ai: level);
            var s = StationOf(w, Klaed)!;
            for (var i = 0; i < 3; i++) SpawnShip(w, Klaed, ShipClass.Frigate, s.X + 200 + 60 * i, s.Y);
            Steps.Run(w, 5);
            Assert.Equal(level == Difficulty.Normal, w.Happening!.Parties.ContainsKey(Klaed));
        }
    }

    [Fact]
    public void Two_battles_of_one_seed_have_the_same_events()
    {
        var (a, b) = (Battle(Difficulty.Hard), Battle(Difficulty.Hard));
        Steps.Run(a, 330, 1.0 / 30);
        Steps.Run(b, 330, 1.0 / 30);
        Assert.Equal(Replays.Digest(a), Replays.Digest(b));
    }
}
