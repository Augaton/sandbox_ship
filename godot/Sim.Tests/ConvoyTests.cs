// Convoy (not in the web version): team 2 escorts an armored transport to the front of team 1's
// station; it crawls along by itself while its camp's ships are around it and none of the
// other's. Delivered, its camp wins; down, or the clock out, the defense does.
using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim.Tests;

public class ConvoyTests
{
    static readonly Side Klaed = Faction.Klaed, Nairan = Faction.Nairan;

    /// <summary>Kla'ed defends, Nairan escorts; no AI unless asked, so that nothing moves on its own.</summary>
    static World Convoy(int minutes = 15, Difficulty? ai = null, TerrainDensity terrain = TerrainDensity.None) => Scenario.CreateSkirmish(new SkirmishOptions
    {
        Mode = BattleMode.Convoy, Seed = 9, AssaultMinutes = minutes, Terrain = terrain,
        Slots = [new(Klaed, Faction.Klaed, Convoys.Defenders, ai), new(Nairan, Faction.Nairan, Convoys.Escorts, ai)],
    });

    static Entity Transport(World w) => Convoys.Transport(w)!;

    /// <summary>A ship that will not die nor fight: only its presence counts.</summary>
    static void Sentinel(World w, Side side, double x, double y)
    {
        var e = SpawnShip(w, side, ShipClass.Bulwark, x, y);
        e.Hull = e.MaxHull = 1e9;
        e.Weapons = [];
    }

    /// <summary>The escort's ships gone, the transport aside: nothing moves it.</summary>
    static void Strand(World w)
    {
        foreach (var e in w.Entities) if (e.Side == Nairan && e.Kind == EntityKind.Ship && e.Id != w.Mode.Convoy) e.Hull = 0;
        Steps.StepWorld(w);
    }

    [Fact]
    public void An_armored_transport_sets_out_before_the_escorting_station_towards_the_defending_one()
    {
        var w = Convoy(terrain: TerrainDensity.Dense);
        var t = Transport(w);
        Assert.Equal((Nairan, ShipClass.Carrier, Stance.Hold), (t.Side, t.Cls, t.Stance));
        var plain = SpawnShip(w, Nairan, ShipClass.Carrier, 500, 500);
        Assert.Equal(plain.MaxHull * Convoys.Armor, t.MaxHull, 6);
        Assert.Equal(plain.MaxShield * Convoys.Armor, t.MaxShield, 6);
        var target = StationOf(w, Klaed)!;
        Assert.Equal(Convoys.Short, Math.Sqrt(Math.Pow(w.Mode.GoalX - target.X, 2) + Math.Pow(w.Mode.GoalY - target.Y, 2)), 3);
        Expect.Less(Dist(t, StationOf(w, Nairan)!), 400);
        Assert.Equal(15 * 60, w.Mode.Deadline);
        // Level 2 stations, the defense's two guard platforms and none for the escort, no terrain even when asked for.
        Assert.Equal([Convoys.StartLevel, Convoys.StartLevel], new[] { target.Level, StationOf(w, Nairan)!.Level });
        Assert.Equal(2, w.Entities.Count(e => e.Type == "platform" && e.Side == Klaed));
        Assert.DoesNotContain(w.Entities, e => e.Type == "platform" && e.Side == Nairan);
        Assert.Empty(w.Terrain);
    }

    [Fact]
    public void Every_seat_defends_or_escorts_and_both_are_there()
    {
        Assert.False(Scenario.Check(new SkirmishOptions { Mode = BattleMode.Convoy, Slots = [new(Klaed, Faction.Klaed, 1), new(Nairan, Faction.Nairan, 1)] }).Ok);
        Assert.False(Scenario.Check(new SkirmishOptions { Mode = BattleMode.Convoy, Slots = [new(Klaed, Faction.Klaed, 0), new(Nairan, Faction.Nairan, 2)] }).Ok);
        Assert.True(Scenario.Check(new SkirmishOptions { Mode = BattleMode.Convoy, Slots = [new(Klaed, Faction.Klaed, 1), new(Nairan, Faction.Nairan, 2)] }).Ok);
    }

    [Fact]
    public void It_goes_only_escorted_and_a_foe_beside_it_halts_it()
    {
        var w = Convoy();
        var t = Transport(w);
        Strand(w);
        Steps.Run(w, 2);
        Assert.Equal(ConvoyRun.Halted, w.Mode.Run);
        var (x, y) = (t.X, t.Y);
        Steps.Run(w, 5);
        Expect.Less(Math.Sqrt(Math.Pow(t.X - x, 2) + Math.Pow(t.Y - y, 2)), 1);
        // One of its camp beside it: it sets out, at a crawl.
        Sentinel(w, Nairan, t.X + 100, t.Y);
        Steps.Run(w, 10);
        Assert.Equal(ConvoyRun.Moving, w.Mode.Run);
        var moved = Math.Sqrt(Math.Pow(t.X - x, 2) + Math.Pow(t.Y - y, 2));
        Expect.Greater(moved, 60);
        Expect.Less(moved, 10 * Movement.CruiseSpeed(w, t) + 1);
        Expect.Greater(w.Mode.Progress, 0);
        // A foe beside it: held, whatever its escort.
        Sentinel(w, Klaed, t.X, t.Y + 150);
        Steps.Run(w, 2);
        Assert.Equal(ConvoyRun.Contested, w.Mode.Run);
        Assert.Null(t.Order);
        (x, y) = (t.X, t.Y);
        Steps.Run(w, 3);
        Expect.Less(Math.Sqrt(Math.Pow(t.X - x, 2) + Math.Pow(t.Y - y, 2)), 1);
    }

    [Fact]
    public void It_crawls_at_its_pace()
    {
        var w = Convoy();
        var plain = SpawnShip(w, Nairan, ShipClass.Carrier, 500, 500);
        Assert.Equal(Convoys.Pace, Movement.CruiseSpeed(w, Transport(w)) / Movement.CruiseSpeed(w, plain), 6);
    }

    [Fact]
    public void Delivered_its_camp_wins()
    {
        var w = Convoy();
        var t = Transport(w);
        (t.X, t.Y) = (w.Mode.GoalX + 50, w.Mode.GoalY);
        Steps.StepWorld(w);
        Assert.Equal(Nairan, w.Winner);
        Assert.Contains(w.Events, e => e is Victory v && v.Side == Nairan && v.Team == Convoys.Escorts);
    }

    [Fact]
    public void Down_the_defense_wins()
    {
        var w = Convoy();
        Transport(w).Hull = 0;
        Steps.Run(w, 0.5);
        Assert.Equal(Klaed, w.Winner);
    }

    [Fact]
    public void Time_up_the_defense_wins()
    {
        var w = Convoy(minutes: 1);
        Strand(w);
        Steps.Run(w, 59);
        Assert.Null(w.Winner);
        Steps.Run(w, 2);
        Assert.Equal(Klaed, w.Winner);
        Assert.NotNull(Convoys.Transport(w));
    }

    [Fact]
    public void Neither_side_sends_waves_and_the_escort_keeps_by_the_transport()
    {
        var w = Convoy(ai: Difficulty.Normal);
        var t = Transport(w);
        Assert.Null(Modes.WaveTarget(w, w.Factions[Klaed], StationOf(w, Nairan)));
        Assert.Null(Modes.WaveTarget(w, w.Factions[Nairan], StationOf(w, Klaed)));
        // The transport is out of the standard AI's errands.
        Assert.True(Modes.Kept(w, t));
        // The escort's idle warships go ahead of it.
        Steps.Run(w, 20);
        var ahead = w.Entities.Where(e => e.Side == Nairan && e.Kind == EntityKind.Ship && !e.Launched && e.Id != t.Id).ToList();
        Assert.NotEmpty(ahead);
        Expect.Less(ahead.Average(e => Dist(e, t)), Convoys.Radius * 2);
        Expect.Greater(w.Mode.Progress, 0);
    }
}
