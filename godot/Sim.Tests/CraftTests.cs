using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.Steps;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim.Tests;

public class CraftTests
{
    static World NewWorld()
    {
        var w = CreateWorld(6000, 4000);
        AddFaction(w, Faction.Klaed, 0);
        AddFaction(w, Faction.Nairan, 0);
        return w;
    }

    static Entity Dummy(World w, ShipClass cls, double x, double y)
    {
        var e = SpawnShip(w, Faction.Nairan, cls, x, y);
        foreach (var part in ChildrenOf(w, e.Id).Prepend(e))
        {
            part.Weapons = [];
            part.Hangar = null;
            part.Hull = part.MaxHull = 1e9;
        }
        e.Shield = e.MaxShield = 0;
        e.Pilot = new Pilot();
        return e;
    }

    static List<double> Gaps(World w, Entity e, Entity t, double seconds)
    {
        var gaps = new List<double>();
        for (var i = 0; i < seconds * 60; i++)
        {
            StepWorld(w);
            gaps.Add(Gap(t, e.X, e.Y));
        }
        return gaps;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_bomber_fires_then_breaks_away_and_comes_back(bool ordered)
    {
        var w = NewWorld();
        var target = Dummy(w, ShipClass.Dreadnought, 3000, 2000);
        var bomber = SpawnShip(w, Faction.Klaed, ShipClass.Bomber, 2600, 2000);
        if (ordered) Movement.IssueAttack(w, [bomber.Id], target.Id);
        var gaps = Gaps(w, bomber, target, 40);
        var passes = 0;
        var far = false;
        foreach (var g in gaps)
        {
            if (g > 420) far = true;
            if (far && g <= 260) (passes, far) = (passes + 1, false);
        }
        Expect.GreaterOrEqual(passes, 4);
        Expect.Greater(gaps.Min(), 100);
        Expect.Less(gaps.Max(), 900);
        Expect.GreaterOrEqual(gaps.Count(g => g > 260) / (double)gaps.Count, 0.6);
        Expect.Greater(ChildrenOf(w, target.Id).Prepend(target).Sum(p => p.MaxHull - p.Hull), 300);
    }

    [Fact]
    public void A_bomber_in_a_corner_stays_in_the_fight()
    {
        var w = NewWorld();
        var target = Dummy(w, ShipClass.Dreadnought, 400, 400);
        var bomber = SpawnShip(w, Faction.Klaed, ShipClass.Bomber, 100, 100);
        Movement.IssueAttack(w, [bomber.Id], target.Id);
        Run(w, 30);
        Expect.Greater(ChildrenOf(w, target.Id).Prepend(target).Sum(p => p.MaxHull - p.Hull), 200);
    }

    [Fact]
    public void A_fighter_passes_over_a_big_ship_from_side_to_side()
    {
        var w = NewWorld();
        var target = Dummy(w, ShipClass.Battlecruiser, 3000, 2000);
        var fighter = SpawnShip(w, Faction.Klaed, ShipClass.Fighter, 2850, 2000);
        var gaps = Gaps(w, fighter, target, 20);
        var over = 0;
        for (var i = 1; i < gaps.Count; i++) if (gaps[i] <= 0 && gaps[i - 1] > 0) over++;
        Expect.GreaterOrEqual(over, 4);
        Expect.GreaterOrEqual(gaps.Count(g => g <= fighter.Range) / (double)gaps.Count, 0.9);
    }

    [Fact]
    public void A_fighter_goes_for_a_bomber_before_another_craft()
    {
        var w = NewWorld();
        var fighter = SpawnShip(w, Faction.Klaed, ShipClass.Fighter, 1000, 1000);
        Dummy(w, ShipClass.Scout, 1000, 900);
        var bomber = Dummy(w, ShipClass.Bomber, 1000, 1120);
        Run(w, 0.6);
        Assert.Equal(bomber.Id, fighter.TargetId);
    }

    [Fact]
    public void A_carrier_s_fighter_leaves_the_big_ship_for_a_craft_and_its_bomber_does_the_reverse()
    {
        var w = NewWorld();
        var carrier = SpawnShip(w, Faction.Klaed, ShipClass.Frigate, 1000, 1000);
        carrier.Pilot = new Pilot();
        var big = Dummy(w, ShipClass.Battlecruiser, 1300, 1000);
        var small = Dummy(w, ShipClass.Bomber, 1200, 1100);
        Entity Launch(ShipClass cls)
        {
            var c = SpawnShip(w, Faction.Klaed, cls, 1100, 1050);
            c.Launched = true;
            Movement.Assign(c, carrier, 1100, 1050);
            return c;
        }
        var (fighter, bomber) = (Launch(ShipClass.Fighter), Launch(ShipClass.Bomber));
        (carrier.TargetId, carrier.Retarget) = (big.Id, 100);
        foreach (var part in ChildrenOf(w, carrier.Id).Prepend(carrier)) part.Weapons = [];
        Run(w, 0.6);
        Assert.Equal((small.Id, big.Id), (fighter.TargetId, bomber.TargetId));
        carrier.TargetId = small.Id;
        fighter.Retarget = bomber.Retarget = 0;
        bomber.Weapons[0].Cooldown = 0;
        bomber.Weapons[0].Shots = bomber.Weapons[0].Def.Burst;
        Run(w, 0.1);
        Assert.Equal(big.Id, AbilitySystem.OwnerOf(w, w.Entities.Get(bomber.TargetId)!).Id);
    }

    [Fact]
    public void A_scout_keeps_its_distance_and_goes_for_a_support_ship_first()
    {
        var w = NewWorld();
        var scout = SpawnShip(w, Faction.Klaed, ShipClass.Scout, 3000, 2000);
        Dummy(w, ShipClass.Corvette, 3000, 1800);
        var support = Dummy(w, ShipClass.Support, 3000, 2220);
        Run(w, 0.6);
        Assert.Equal(support.Id, scout.TargetId);
        Run(w, 5);
        var gaps = Gaps(w, scout, support, 10);
        Expect.Greater(gaps.Min(), scout.Range * 0.6);
        Expect.Less(gaps.Max(), scout.Range);
    }
}
