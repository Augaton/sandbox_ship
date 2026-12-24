// The turret pass (2026-12-23): the top ships carry many smaller turrets of every kind where they
// carried a few heavy ones, for the same firepower. These tests keep that: the count and the mix,
// the firepower each ship had, room for every part, and each new kind actually firing.
using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.Steps;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim.Tests;

public class TurretsTests
{
    static IEnumerable<HardpointSlot> Guns(ShipClass cls) =>
        Ships.Defs[cls].Hardpoints!.Where(h => h.Role is HardpointRole.Turret or HardpointRole.HeavyTurret);

    static IEnumerable<WeaponDef> WeaponsOf(HardpointSlot slot) => slot.Weapons ?? Hardpoints.Defs[slot.Role].Weapons;

    /// <summary>Damage a weapon keeps up in a second, its multipliers left out (a beam's is per second already).</summary>
    static double Rate(WeaponDef w) =>
        w.Kind == WeaponKind.Beam ? w.Damage : w.Damage * w.Burst / (w.Cooldown + (w.Burst - 1) * w.BurstGap);

    /// <summary>What the ship's turrets did before the pass, in damage a second: a ceiling and a floor are set round it. The figures are the pass's: a class made stronger since (Ships.PowerOf) has them times its power.</summary>
    public static IEnumerable<object[]> Budgets() =>
    [
        [ShipClass.Battlecruiser, 45.1],
        [ShipClass.Dreadnought, 77.7],
        [ShipClass.Titan, 120.5],
        [ShipClass.Leviathan, 349.2],
        [ShipClass.Colossus, 342.9],
        [ShipClass.Sentinel, 216.2],
    ];

    [Theory]
    [MemberData(nameof(Budgets))]
    public void The_turrets_keep_the_firepower_the_ship_had(ShipClass cls, double before)
    {
        var now = Guns(cls).Sum(g => WeaponsOf(g).Sum(Rate));
        before *= Ships.PowerOf(cls);
        Expect.Greater(now, before * 0.93);
        Expect.Less(now, before * 1.1);
    }

    /// <summary>Damage a second the ship's turrets (flak left out) do to a target of each size, before the pass, then how far it may drift.</summary>
    public static IEnumerable<object[]> Sizes() =>
    [
        [ShipClass.Battlecruiser, new[] { 15.0, 36.8, 33.7, 33.7 }, 0.12],
        [ShipClass.Dreadnought, new[] { 24.6, 54.8, 54.8, 54.8 }, 0.12],
        [ShipClass.Titan, new[] { 76.3, 115.6, 105.8, 103.4 }, 0.12],
        [ShipClass.Leviathan, new[] { 101.2, 320.7, 303.5, 303.5 }, 0.12],
        [ShipClass.Colossus, new[] { 95.0, 320.0, 320.0, 320.0 }, 0.12],
        // The sentinel's ancient weapons do not suffer the small ones' penalties: it hits small ships harder than it did.
        [ShipClass.Sentinel, new[] { 53.3, 193.3, 193.3, 193.3 }, 0.25],
    ];

    // The nominal total is not enough: the rail (x0.15 on small ships) and the rockets took firepower away from the
    // Battlecruiser and the Dreadnought against the small ships that are most of what the AIs build (-15 % and -20 %),
    // and the Nairan went to 69 % of the bench's games. Held to about a tenth, size by size (small, medium, large, structure).
    [Theory]
    [MemberData(nameof(Sizes))]
    public void The_turrets_keep_their_damage_against_each_size(ShipClass cls, double[] before, double drift)
    {
        var sizes = new[] { SizeClass.Small, SizeClass.Medium, SizeClass.Large, SizeClass.Structure };
        var guns = Guns(cls).SelectMany(WeaponsOf).Where(w => !w.PointDefense).ToList();
        for (var i = 0; i < sizes.Length; i++)
        {
            var now = guns.Sum(w => Rate(w) * w.Multipliers.Of(sizes[i]));
            Assert.InRange(now / (before[i] * Ships.PowerOf(cls)), 1 - drift, 1 + drift);
        }
    }

    /// <summary>The hull the ship's light turrets had in all before the pass (the heavy ones are the ones they were).</summary>
    public static IEnumerable<object[]> TurretHulls() =>
    [
        [ShipClass.Battlecruiser, 700.0],
        [ShipClass.Dreadnought, 900.0],
        [ShipClass.Titan, 1200.0],
        [ShipClass.Leviathan, 3280.0],
        [ShipClass.Colossus, 2500.0],
        [ShipClass.Sentinel, 1640.0],
    ];

    // Splitting the guns splits what holds them too: twice the turrets are not twice the hull to shoot through.
    // With the turrets at 220 to 400 hull each (up to twice their old total), the bench (BALANCE=1 SEEDS=24) gave
    // the Kla'ed 36 % of the games and the Nairan 69 %, against 47 and 56 % before the pass; at this total, 50 and 61 %, then 50 and 57 % once the damage by size was set (below).
    [Theory]
    [MemberData(nameof(TurretHulls))]
    public void The_turrets_share_the_hull_they_had(ShipClass cls, double before)
    {
        var now = Guns(cls).Where(g => g.Role == HardpointRole.Turret).Sum(g => g.Hull ?? Hardpoints.Defs[g.Role].Hull);
        before *= Ships.PowerOf(cls);
        Expect.GreaterOrEqual(now, before);
        Expect.Less(now, before * 1.25);
    }

    [Theory]
    [InlineData(ShipClass.Battlecruiser, 6, 4)]
    [InlineData(ShipClass.Dreadnought, 10, 5)]
    [InlineData(ShipClass.Titan, 16, 7)]
    [InlineData(ShipClass.Leviathan, 30, 6)]
    [InlineData(ShipClass.Colossus, 24, 6)]
    [InlineData(ShipClass.Sentinel, 14, 4)]
    public void The_top_ships_carry_many_turrets_of_several_kinds(ShipClass cls, int turrets, int kinds)
    {
        var guns = Guns(cls).ToList();
        Assert.True(guns.Count >= turrets, $"{cls} : {guns.Count} tourelles, {turrets} attendues");
        // Told apart as the panels tell them (Names.WeaponName): by kind, and by what sets a kind's variants apart.
        var distinct = guns.SelectMany(WeaponsOf).Select(w => (w.Kind, w.IsRail, w.IsRocket, w.Burst > 1, w.PointDefense)).Distinct().Count();
        Assert.True(distinct >= kinds, $"{cls} : {distinct} sortes d'armes, {kinds} attendues");
    }

    [Fact]
    public void The_new_kinds_are_carried_by_the_capital_ships()
    {
        var all = Ships.Defs.Keys.Where(c => Ships.Defs[c].Hardpoints is not null).SelectMany(Guns).SelectMany(WeaponsOf).ToList();
        Assert.Contains(all, w => w.IsRail);
        Assert.Contains(all, w => w.IsRocket);
        Assert.Contains(all, w => w.Kind == WeaponKind.Torpedo);
        // The swarm's missiles still home in; the rockets do not.
        Assert.True(Weapons.Swarm.Homing && !Weapons.Swarm.IsRocket);
        Assert.False(Weapons.Rockets.Homing);
    }

    [Fact]
    public void A_part_keeps_clear_of_the_others_on_its_ship()
    {
        foreach (var cls in new[] { ShipClass.Battlecruiser, ShipClass.Dreadnought, ShipClass.Titan, ShipClass.Leviathan, ShipClass.Colossus, ShipClass.Sentinel })
        {
            var slots = Ships.Defs[cls].Hardpoints!;
            for (var i = 0; i < slots.Count; i++)
            {
                for (var j = i + 1; j < slots.Count; j++)
                {
                    var (a, b) = (slots[i], slots[j]);
                    var gap = Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y))
                        - (a.Radius ?? Hardpoints.Defs[a.Role].Radius) - (b.Radius ?? Hardpoints.Defs[b.Role].Radius);
                    Assert.True(gap >= 0, $"{cls} : {a.Role} ({a.X}, {a.Y}) mord sur {b.Role} ({b.X}, {b.Y})");
                }
            }
        }
    }

    [Fact]
    public void A_leviathan_fires_a_railgun_slug_a_torpedo_and_unguided_rockets()
    {
        var w = CreateWorld(8000, 4000);
        AddFaction(w, Faction.Klaed, 0);
        AddFaction(w, Faction.Nairan, 0);
        var ship = SpawnShip(w, Faction.Klaed, ShipClass.Leviathan, 2000, 2000);
        // A target with no guns of its own (a carrier would launch), on the beam of the flank turrets.
        var foe = SpawnShip(w, Faction.Nairan, ShipClass.Bulwark, 2000, 2480);
        foe.Weapons = [];
        var (rail, torpedo, rocket) = (false, false, false);
        for (var i = 0; i < 60 * 25; i++)
        {
            StepWorld(w);
            foreach (var p in w.Projectiles.Where(p => p.Side == ship.Side))
            {
                var speed = Math.Sqrt(p.Vx * p.Vx + p.Vy * p.Vy);
                rail |= p.Kind == WeaponKind.Bullet && speed > Weapons.RailRoundSpeed;
                torpedo |= p.Kind == WeaponKind.Torpedo;
                rocket |= p.Kind == WeaponKind.Missile && !p.Homing;
            }
        }
        Assert.True(rail, "pas de coup de canon à rail");
        Assert.True(torpedo, "pas de torpille");
        Assert.True(rocket, "pas de roquette");
    }
}
