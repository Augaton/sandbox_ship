// Attrition (not in the web version): no income and no bounty; every side gets the same free
// reinforcement at once, then every minute, bigger as they go, unless it already flies its cap.
// The last camp with a station wins, as in a skirmish.
using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim.Tests;

public class AttritionTests
{
    static readonly Side Klaed = Faction.Klaed, Nairan = Faction.Nairan;

    /// <summary>Two sides without AI, so that nothing moves on its own; the credits asked for are not given.</summary>
    static World Battle(int strength = 100) => Scenario.CreateSkirmish(new SkirmishOptions
    {
        Mode = BattleMode.Attrition, Seed = 9, WaveStrength = strength, Credits = 4000,
        Slots = [new(Klaed, Faction.Klaed), new(Nairan, Faction.Nairan)],
    });

    static List<Entity> Warships(World w, Side side) => [.. w.Entities.Where(e => e.Side == side && e.Kind == EntityKind.Ship && !e.Launched)];

    static int[] Classes(World w, Side side) => [.. Ships.All.Select(c => Warships(w, side).Count(e => e.Cls == c))];

    static double Value(World w, Side side) => Warships(w, side).Sum(e => Ships.Defs[e.Cls].Cost);

    [Fact]
    public void Nothing_is_earned_and_no_kill_pays()
    {
        var w = Battle();
        Assert.All(w.Factions.Values, f => Assert.Equal(0, f.Credits));
        Steps.Run(w, 30);
        Assert.All(w.Factions.Values, f => Assert.Equal((0.0, 0.0), (f.Credits, f.Stats.Earned)));
        Assert.Equal(0, Structures.IncomeRate(w, Klaed));
        var foe = Warships(w, Nairan)[0];
        foe.LastHitBy = Klaed;
        foe.Hull = 0;
        Steps.StepWorld(w);
        Assert.Equal((0.0, 0), (w.Factions[Klaed].Credits, w.Factions[Klaed].Bounties));
    }

    [Fact]
    public void Every_side_gets_the_same_reinforcement_at_once_then_every_minute()
    {
        var w = Battle();
        Assert.Empty(Warships(w, Klaed));
        Steps.StepWorld(w);
        Assert.Equal(1, w.Mode.Wave);
        var first = Warships(w, Klaed).Count;
        Assert.NotEqual(0, first);
        Assert.Equal(Classes(w, Klaed), Classes(w, Nairan));
        Expect.Less(Value(w, Klaed), Attrition.Budget(1) + 1);
        Expect.Less(Dist(Warships(w, Klaed)[0], StationOf(w, Klaed)!), 1200);
        Steps.Run(w, Attrition.Interval - 2);
        Assert.Equal(1, w.Mode.Wave);
        Steps.Run(w, 3);
        Assert.Equal(2, w.Mode.Wave);
        Expect.Greater(Warships(w, Klaed).Count, first);
        Assert.Equal(Classes(w, Klaed), Classes(w, Nairan));
    }

    [Fact]
    public void Reinforcements_grow_and_the_lobby_scales_them()
    {
        Expect.Greater(Attrition.Budget(10), Attrition.Budget(2));
        var (weak, strong) = (Battle(70), Battle(140));
        Steps.StepWorld(weak);
        Steps.StepWorld(strong);
        Expect.Greater(Value(strong, Klaed), Value(weak, Klaed));
    }

    [Fact]
    public void A_side_at_its_cap_gets_none()
    {
        var w = Battle();
        var s = StationOf(w, Klaed)!;
        for (var i = 0; i < Attrition.Cap; i++) SpawnShip(w, Klaed, ShipClass.Frigate, s.X + 150 + i % 10 * 40, s.Y - 200 + i / 10 * 40);
        Steps.StepWorld(w);
        Assert.Equal(Attrition.Cap, Warships(w, Klaed).Count);
        Assert.NotEmpty(Warships(w, Nairan));
    }

    [Fact]
    public void The_last_station_standing_wins()
    {
        var w = Battle();
        Steps.StepWorld(w);
        var station = StationOf(w, Nairan)!;
        foreach (var e in ChildrenOf(w, station.Id).Prepend(station)) e.Hull = 0;
        Steps.Run(w, 1);
        Assert.Equal(Klaed, w.Winner);
    }
}
