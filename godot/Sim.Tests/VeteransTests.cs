// Veterans, a rule of this version only: experience from the damage a ship deals and the foes it
// finishes, measured against its own toughness, and from each role's trade (mending, drawing fire
// under a taunt, jamming; a carrier learns a share of what its craft do); ranks by size that make a
// ship a little better; and what teaches nothing (mines, foes of no faction, structures).
using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.AbilitySystem;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim.Tests;

public class VeteransTests
{
    static readonly Side Klaed = Faction.Klaed, Nairan = Faction.Nairan;

    static World NewWorld()
    {
        var w = CreateWorld(4000, 4000);
        AddFaction(w, Faction.Klaed, 0);
        AddFaction(w, Faction.Nairan, 0);
        return w;
    }

    static double Toughness(Entity e) => e.MaxHull + e.MaxShield;

    [Fact]
    public void Damage_teaches_its_share_of_the_ship_s_own_toughness_and_the_finishing_blow_more()
    {
        var w = NewWorld();
        var ship = SpawnShip(w, Klaed, ShipClass.Frigate, 500, 500);
        var foe = SpawnShip(w, Nairan, ShipClass.Scout, 900, 500);
        foe.Shield = 0;
        Hurt(w, foe, 1, Klaed, by: ship);
        Expect.Close(1 / Toughness(ship), ship.Xp, 9);
        var left = foe.Hull;
        Hurt(w, foe, 1e6, Klaed, by: ship);
        // Only the hull it had left counts, and the foe's toughness for finishing it.
        Expect.Close((1 + left + Veterans.KillShare * Toughness(foe)) / Toughness(ship), ship.Xp, 9);
        // A wreck not yet cleared away teaches nothing more.
        var xp = ship.Xp;
        Hurt(w, foe, 100, Klaed, by: ship);
        Assert.Equal(xp, ship.Xp);
    }

    [Fact]
    public void A_building_teaches_its_share_of_what_a_ship_would_its_guns_too()
    {
        var w = NewWorld();
        var gun = SpawnShip(w, Klaed, ShipClass.Artillery, 500, 500);
        var lab = SpawnStructure(w, Nairan, BuildableType.Lab, 1400, 500);
        lab.Shield = 0;
        Hurt(w, lab, 100, Klaed, by: gun);
        Expect.Close(Veterans.StructureShare * 100 / Toughness(gun), gun.Xp, 9);
        // Its finishing blow too: a share of what is left and of its toughness.
        var (xp, left) = (gun.Xp, lab.Hull);
        Hurt(w, lab, 1e6, Klaed, by: gun);
        Expect.Close(xp + Veterans.StructureShare * (left + Veterans.KillShare * Toughness(lab)) / Toughness(gun), gun.Xp, 9);
        // A station's turret counts as its station.
        var station = SpawnStation(w, Nairan, 2500, 2500);
        var turret = w.Entities.First(e => e.Kind == EntityKind.Hardpoint && e.ParentId == station.Id && e.Hull > 0);
        station.Shield = 0;
        xp = gun.Xp;
        Hurt(w, turret, 10, Klaed, by: gun);
        Expect.Close(xp + Veterans.StructureShare * 10 / Toughness(gun), gun.Xp, 9);
    }

    [Fact]
    public void A_frigate_downing_a_battlecruiser_learns_more_than_the_other_way_round()
    {
        var w = NewWorld();
        var frigate = SpawnShip(w, Klaed, ShipClass.Frigate, 500, 500);
        var big = SpawnShip(w, Klaed, ShipClass.Battlecruiser, 500, 900);
        Hurt(w, SpawnShip(w, Nairan, ShipClass.Battlecruiser, 900, 500), 1e7, Klaed, by: frigate);
        Hurt(w, SpawnShip(w, Nairan, ShipClass.Frigate, 900, 900), 1e7, Klaed, by: big);
        Expect.Greater(frigate.Xp, big.Xp * 4);
    }

    [Fact]
    public void Ranks_come_with_experience_and_make_a_ship_deadlier_tougher_and_quicker_to_mend()
    {
        var w = NewWorld();
        var ship = SpawnShip(w, Klaed, ShipClass.Frigate, 500, 500);
        var (hull, max) = (ship.Hull * 0.5, ship.MaxHull);
        ship.Hull = hull;
        var damage = Combat.DamageMult(w, ship);
        var kills = 0;
        while (ship.Rank < Veterans.MaxRank && kills < 100)
        {
            Hurt(w, SpawnShip(w, Nairan, ShipClass.Frigate, 900, 500), 1e6, Klaed, by: ship);
            kills++;
        }
        Assert.Equal(Veterans.MaxRank, ship.Rank);
        // An equal foe downed for the first rank, many more for the last.
        Assert.InRange(kills, 5, 20);
        Assert.Equal([1, 2, 3], w.Events.OfType<Promoted>().Where(p => p.Id == ship.Id).Select(p => p.Rank));
        Expect.Close(max * (1 + 3 * Veterans.HullPerRank), ship.MaxHull, 9);
        Expect.Close(hull * (1 + 3 * Veterans.HullPerRank), ship.Hull, 9);
        Expect.Close(damage * (1 + 3 * Veterans.DamagePerRank), Combat.DamageMult(w, ship), 9);
        // Its shields come back faster.
        var rookie = SpawnShip(w, Klaed, ShipClass.Frigate, 500, 900);
        ship.Shield = rookie.Shield = 0;
        ship.ShieldDown = rookie.ShieldDown = 0;
        Combat.UpdateShields(w, 1);
        Expect.Close(rookie.Shield * (1 + 3 * Veterans.RegenPerRank), ship.Shield, 6);
    }

    [Fact]
    public void Shots_whose_ship_is_gone_foes_of_no_faction_and_structures_teach_nothing()
    {
        var w = NewWorld();
        var ship = SpawnShip(w, Klaed, ShipClass.Frigate, 500, 500);
        var foe = SpawnShip(w, Nairan, ShipClass.Frigate, 900, 500);
        Hurt(w, foe, 50, Klaed);
        Assert.Null(foe.ShooterId);
        var stray = SpawnShip(w, new Side(9), ShipClass.Frigate, 900, 900);
        Hurt(w, stray, 50, Klaed, by: ship);
        Assert.Equal(0, ship.Xp);
        var station = SpawnStation(w, Klaed, 2000, 2000);
        var gun = ChildrenOf(w, station.Id).First();
        Hurt(w, foe, 50, Klaed, by: gun);
        Assert.Null(foe.ShooterId);
        Assert.Equal((0.0, 0.0), (station.Xp, gun.Xp));
    }

    [Fact]
    public void A_turret_s_blows_and_a_craft_s_teach_the_ship_they_belong_to()
    {
        var w = NewWorld();
        var big = SpawnShip(w, Klaed, ShipClass.Battlecruiser, 500, 500);
        var turret = ChildrenOf(w, big.Id).First();
        var foe = SpawnShip(w, Nairan, ShipClass.Frigate, 900, 500);
        Hurt(w, foe, 30, Klaed, by: turret);
        Assert.Equal(big.Id, foe.ShooterId);
        Expect.Greater(big.Xp, 0);
        var xp = big.Xp;
        var craft = SpawnShip(w, Klaed, ShipClass.Fighter, 520, 520);
        craft.Launched = true;
        Movement.Assign(craft, big, craft.X, craft.Y);
        Hurt(w, foe, 30, Klaed, by: craft);
        Assert.Equal(big.Id, foe.ShooterId);
        Expect.Greater(big.Xp, xp);
        Assert.Equal(0, craft.Xp);
    }

    [Fact]
    public void In_battle_the_shots_and_beams_that_land_teach_the_ship_that_fired()
    {
        var w = NewWorld();
        var hunter = SpawnShip(w, Klaed, ShipClass.Frigate, 1000, 1000);
        var prey = SpawnShip(w, Nairan, ShipClass.Scout, 1200, 1000);
        prey.Stance = Stance.Passive;
        Steps.Run(w, 30);
        Assert.False(w.Entities.Has(prey.Id));
        Expect.Greater(hunter.Xp, 0);
        var ace = Assert.Single(w.History!.Aces[Klaed]);
        Assert.Equal((hunter.Id, 1), (ace.Id, ace.Kills));
    }

    [Fact]
    public void Large_hulls_rise_sooner_than_medium_ones_and_medium_than_small()
    {
        // Rank 1 comes as soon to a large hull as to a medium one: sooner, too many of them ranked (Veterans.cs).
        Assert.Equal([3.0, 8, 12], Enumerable.Range(1, 3).Select(r => Veterans.Needed(SizeClass.Small, r)));
        Assert.Equal([2.0, 6, 12], Enumerable.Range(1, 3).Select(r => Veterans.Needed(SizeClass.Medium, r)));
        Assert.Equal([2.0, 4, 7], Enumerable.Range(1, 3).Select(r => Veterans.Needed(SizeClass.Large, r)));
        var w = NewWorld();
        var ships = new[] { ShipClass.Scout, ShipClass.Frigate, ShipClass.Battlecruiser }.Select(c => SpawnShip(w, Klaed, c, 500, 500)).ToList();
        foreach (var ship in ships)
        {
            // Just short of its first rank, then just past it.
            var foe = SpawnShip(w, Nairan, ShipClass.Dreadnought, 900, 500);
            // Sturdy enough not to fall: a finishing blow would teach more.
            (foe.Shield, foe.Hull, foe.MaxHull) = (0, 1e6, 1e6);
            var first = Veterans.Needed(ship.Size, 1) * Toughness(ship);
            Hurt(w, foe, first * 0.99, Klaed, by: ship);
            Assert.Equal(0, ship.Rank);
            Hurt(w, foe, first * 0.02, Klaed, by: ship);
            Assert.Equal(1, ship.Rank);
        }
    }

    [Fact]
    public void A_support_learns_half_the_hull_it_mends_for_an_ally_and_a_dock_nothing()
    {
        var w = NewWorld();
        var support = SpawnShip(w, Klaed, ShipClass.Support, 500, 500);
        var ally = SpawnShip(w, Klaed, ShipClass.Frigate, 600, 500);
        ally.Hull = ally.MaxHull / 2;
        var hull = ally.Hull;
        w.Grid.Rebuild(w.Entities);
        Combat.UpdateRepair(w, 1);
        Expect.Greater(ally.Hull, hull);
        Expect.Close(Veterans.MendShare * (ally.Hull - hull) / Toughness(support), support.Xp, 9);
        // Its emergency repair too, for the others round it, not for itself.
        var xp = support.Xp;
        support.Hull = support.MaxHull / 2;
        hull = ally.Hull;
        Assert.True(UseAbility(w, support, AbilityId.Repair, null).Ok);
        Expect.Close(xp + Veterans.MendShare * (ally.Hull - hull) / Toughness(support), support.Xp, 9);
        // A full hull teaches nothing, nor does a dock's mending teach the dock.
        ally.Hull = ally.MaxHull;
        xp = support.Xp;
        Combat.UpdateRepair(w, 1);
        Assert.Equal(xp, support.Xp);
        var dock = SpawnStructure(w, Klaed, BuildableType.RepairDock, 2000, 2000);
        dock.Build = 1;
        var worn = SpawnShip(w, Klaed, ShipClass.Frigate, 2100, 2000);
        worn.Hull = worn.MaxHull / 2;
        w.Grid.Rebuild(w.Entities);
        Combat.UpdateRepair(w, 1);
        Expect.Greater(worn.Hull, worn.MaxHull / 2);
        Assert.Equal(0, dock.Xp);
    }

    [Fact]
    public void A_bulwark_learns_half_of_what_it_takes_while_its_taunt_holds()
    {
        var w = NewWorld();
        var bulwark = SpawnShip(w, Klaed, ShipClass.Bulwark, 500, 500);
        var foe = SpawnShip(w, Nairan, ShipClass.Frigate, 900, 500);
        Hurt(w, bulwark, 100, Nairan, by: foe);
        Assert.Equal(0, bulwark.Xp);
        Assert.True(UseAbility(w, bulwark, AbilityId.Taunt, null).Ok);
        var (hull, shield) = (bulwark.Hull, bulwark.Shield);
        Hurt(w, bulwark, 100, Nairan, by: foe);
        var taken = hull - bulwark.Hull + shield - bulwark.Shield;
        Expect.Greater(taken, 0);
        Expect.Close(Veterans.TauntShare * taken / Toughness(bulwark), bulwark.Xp, 9);
        // A blow from out of any faction teaches nothing.
        var xp = bulwark.Xp;
        Hurt(w, bulwark, 100, new Side(9));
        Assert.Equal(xp, bulwark.Xp);
    }

    [Fact]
    public void A_jammer_learns_a_share_of_the_toughness_of_each_foe_it_jams()
    {
        var w = NewWorld();
        var jammer = SpawnShip(w, Klaed, ShipClass.Jammer, 500, 500);
        var foes = new[] { SpawnShip(w, Nairan, ShipClass.Frigate, 1000, 500), SpawnShip(w, Nairan, ShipClass.Scout, 1050, 560) };
        SpawnShip(w, Nairan, ShipClass.Frigate, 2500, 2500);
        SpawnShip(w, Klaed, ShipClass.Frigate, 1000, 600);
        w.Grid.Rebuild(w.Entities);
        Assert.True(UseAbility(w, jammer, AbilityId.Jam, new Aim(1020, 520)).Ok);
        Expect.Close(Veterans.JamShare * foes.Sum(Toughness) / Toughness(jammer), jammer.Xp, 9);
    }

    [Fact]
    public void A_carrier_learns_a_quarter_of_what_its_craft_do()
    {
        var w = NewWorld();
        var carrier = SpawnShip(w, Klaed, ShipClass.Carrier, 500, 500);
        var craft = SpawnShip(w, Klaed, ShipClass.Fighter, 520, 520);
        craft.Launched = true;
        Movement.Assign(craft, carrier, craft.X, craft.Y);
        var foe = SpawnShip(w, Nairan, ShipClass.Frigate, 900, 500);
        var shield = foe.Shield;
        Hurt(w, foe, 30, Klaed, by: craft);
        Expect.Close(Veterans.CraftShare * (shield - foe.Shield) / Toughness(carrier), carrier.Xp, 9);
    }
}
