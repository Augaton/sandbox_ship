// Hulls that meet (not in the web version): big ones stop at the bow they are drawn with, go
// around each other, and foes that hit hurt each other; a ship out of turrets rams, and one class
// does nothing else.
using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.Movement;
using static SandboxShip.Sim.Steps;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim.Tests;

public class CollisionTests
{
    static World NewWorld()
    {
        var w = CreateWorld(6000, 6000);
        AddFaction(w, Faction.Klaed, 0);
        AddFaction(w, Faction.Nairan, 0);
        return w;
    }

    /// <summary>How far a hull runs from its middle as it is drawn: a sprite is 2.5 radii long.</summary>
    static double Bow(Entity e) => e.Radius * 1.25;

    [Fact]
    public void Two_titans_bow_to_bow_do_not_run_into_each_other()
    {
        var w = NewWorld();
        var a = SpawnShip(w, Faction.Klaed, ShipClass.Titan, 2850, 3000, 0);
        var b = SpawnShip(w, Faction.Klaed, ShipClass.Titan, 3150, 3000, Math.PI);
        a.Stance = b.Stance = Stance.Hold;
        IssueStop(w, [a.Id, b.Id]);
        Run(w, 1);
        // The two bows may touch, no more: they used to overlap by 84.
        Expect.GreaterOrEqual(Dist(a, b), Bow(a) + Bow(b) - (a.Girth + b.Girth) * 0.1 - 1);
    }

    [Fact]
    public void Two_titans_whose_ways_cross_go_around_each_other()
    {
        var w = NewWorld();
        var a = SpawnShip(w, Faction.Klaed, ShipClass.Titan, 2000, 3000, 0);
        var b = SpawnShip(w, Faction.Klaed, ShipClass.Titan, 4000, 3000, Math.PI);
        IssueMove(w, [a.Id], 4000, 3000);
        IssueMove(w, [b.Id], 2000, 3000);
        var closest = double.PositiveInfinity;
        for (var i = 0; i < 110 * 60; i++)
        {
            StepWorld(w);
            var (ax, ay, bx, by) = Collisions.Nearest(a, b);
            closest = Math.Min(closest, Hypot(bx - ax, by - ay) - a.Girth - b.Girth);
        }
        // Never touching, and both there.
        Expect.Greater(closest, 0);
        Assert.InRange(a.X, 3900, 4100);
        Assert.InRange(b.X, 1900, 2100);
    }

    [Fact]
    public void Two_hulls_pushed_together_off_center_swing_and_slide_past()
    {
        var w = NewWorld();
        var a = SpawnShip(w, Faction.Klaed, ShipClass.Titan, 2850, 3000, 0);
        var b = SpawnShip(w, Faction.Klaed, ShipClass.Titan, 3150, 3040, Math.PI);
        a.Stance = b.Stance = Stance.Hold;
        IssueStop(w, [a.Id, b.Id]);
        Run(w, 1);
        // Each bow is pushed away from the other, both hulls turning the same way.
        Expect.Greater(-a.Angle, 0.01);
        Expect.Greater(-WrapAngle(b.Angle - Math.PI), 0.01);
    }

    [Theory]
    // Askew, as a T, side by side, end to end, crossing.
    [InlineData(0, 0, 0, 260, 90, 0.1)]
    [InlineData(0, 0, 0, 0, 300, 0.25)]
    [InlineData(0, 0, 0, 60, 100, 0)]
    [InlineData(0, 0, 0, 500, 0, 0.5)]
    [InlineData(0, 0, 0, 20, 30, 0.2)]
    public void The_nearest_points_of_two_keels_are_the_nearest(double ax, double ay, double aTurn, double bx, double by, double bTurn)
    {
        var w = NewWorld();
        var a = SpawnShip(w, Faction.Klaed, ShipClass.Titan, 3000 + ax, 3000 + ay, aTurn * Math.Tau);
        var b = SpawnShip(w, Faction.Klaed, ShipClass.Titan, 3000 + bx, 3000 + by, bTurn * Math.Tau);
        var (px, py, qx, qy) = Collisions.Nearest(a, b);
        var found = Hypot(qx - px, qy - py);
        // Against every pair of points along the two keels, a unit apart.
        var half = Bow(a) - a.Beam;
        var least = double.PositiveInfinity;
        for (var t = -half; t <= half; t++)
        {
            for (var u = -half; u <= half; u++)
                least = Math.Min(least, Hypot(a.X + Math.Cos(a.Angle) * t - b.X - Math.Cos(b.Angle) * u, a.Y + Math.Sin(a.Angle) * t - b.Y - Math.Sin(b.Angle) * u));
        }
        Assert.InRange(found, least - 1.5, least + 1e-6);
    }

    /// <summary>Takes a ship's guns off it, turret by turret, as fire would.</summary>
    static void Disarm(World w, Entity ship)
    {
        foreach (var part in ChildrenOf(w, ship.Id)) if (part.Weapons.Count > 0) part.Hull = 0;
        RemoveDead(w);
    }

    /// <summary>No weapon left on anything: what is lost from here is lost to the hulls.</summary>
    static void Silence(World w)
    {
        foreach (var e in w.Entities) e.Weapons = [];
    }

    static double Left(Entity e) => e.Hull + e.Shield;

    [Fact]
    public void Foes_that_run_into_each_other_are_both_hurt_and_allies_are_not()
    {
        foreach (var foes in new[] { true, false })
        {
            var w = NewWorld();
            var a = SpawnShip(w, Faction.Klaed, ShipClass.Battlecruiser, 3000, 3000, 0);
            var b = SpawnShip(w, foes ? Faction.Nairan : Faction.Klaed, ShipClass.Battlecruiser, 3080, 3000, Math.PI);
            (a.Speed, b.Speed) = (65, 65);
            var (wasA, wasB) = (Left(a), Left(b));
            for (var i = 0; i < 20; i++) Movement.Separate(Step(w, a, b));
            if (foes)
            {
                Expect.Less(Left(a), wasA - 100);
                Expect.Close(wasA - Left(a), wasB - Left(b), 6);
                // Stopped by it, and told once.
                Expect.Less(a.Speed, 1);
                Assert.Single(w.Events.OfType<Collided>());
            }
            else
            {
                Assert.Equal((wasA, wasB), (Left(a), Left(b)));
                Assert.Empty(w.Events.OfType<Collided>());
            }
        }
    }

    /// <summary>The ships go on straight ahead for a step, with nothing steering them.</summary>
    static World Step(World w, params Entity[] ships)
    {
        foreach (var e in ships) (e.X, e.Y) = (e.X + Math.Cos(e.Angle) * e.Speed * Steps.Step, e.Y + Math.Sin(e.Angle) * e.Speed * Steps.Step);
        return w;
    }

    [Fact]
    public void Foes_that_only_brush_lose_nothing()
    {
        var w = NewWorld();
        var a = SpawnShip(w, Faction.Klaed, ShipClass.Battlecruiser, 3000, 3000, 0);
        var b = SpawnShip(w, Faction.Nairan, ShipClass.Battlecruiser, 3075, 3000, 0);
        a.Speed = Collisions.Rub - 5;
        var was = Left(a) + Left(b);
        for (var i = 0; i < 30; i++) Movement.Separate(Step(w, a, b));
        Assert.Equal(was, Left(a) + Left(b));
    }

    [Theory]
    [InlineData(ShipClass.Frigate)]
    [InlineData(ShipClass.Battlecruiser)]
    [InlineData(ShipClass.Dreadnought)]
    [InlineData(ShipClass.Titan)]
    public void A_ship_out_of_turrets_rams_its_foe_at_full_power(ShipClass cls)
    {
        var w = NewWorld();
        var ram = SpawnShip(w, Faction.Klaed, cls, 3000, 3000, 0);
        var foe = SpawnShip(w, Faction.Nairan, ShipClass.Titan, 3500, 3000, Math.PI / 2);
        foe.Stance = Stance.Hold;
        Assert.Equal(Ships.Defs[cls].Hardpoints!.Count(h => h.Role is HardpointRole.Turret or HardpointRole.HeavyTurret), ram.Guns);
        Disarm(w, ram);
        Assert.Equal(0, ram.Guns);
        Silence(w);
        // The time to pick a target.
        Run(w, 0.6);
        var (was, fastest) = (Left(foe), 0.0);
        for (var i = 0; i < 25 * 60 && !w.Events.Any(e => e is Collided); i++)
        {
            StepWorld(w);
            Assert.True(ram.Ramming);
            fastest = Math.Max(fastest, ram.Speed);
        }
        Expect.Greater(fastest, CruiseSpeed(w, ram) * 1.5);
        var hit = Assert.Single(w.Events.OfType<Collided>());
        Assert.Equal([ram.Id, foe.Id], new[] { hit.A, hit.B }.Order());
        // It then goes on crushing until one of the two gives way: the smaller hull, here the ram.
        ram.Hull = Math.Min(ram.Hull, ram.MaxHull * 0.4);
        Run(w, 25);
        Assert.False(w.Entities.Has(ram.Id));
        Expect.Less(Left(foe), was - ram.MaxHull * 0.4 + foe.ShieldRegen * 50);
    }

    [Fact]
    public void A_ram_goes_for_stations_too_and_not_for_craft()
    {
        var w = NewWorld();
        var ram = SpawnShip(w, Faction.Klaed, ShipClass.Dreadnought, 3000, 3000, 0);
        Disarm(w, ram);
        Silence(w);
        // Nor does its hangar help it.
        foreach (var part in ChildrenOf(w, ram.Id)) part.Hangar = null;
        var craft = SpawnShip(w, Faction.Nairan, ShipClass.Fighter, 3200, 3000);
        craft.Weapons = [];
        Run(w, 1);
        Assert.False(ram.Ramming);
        var platform = SpawnStructure(w, Faction.Nairan, BuildableType.Platform, 3400, 3000);
        platform.Weapons = [];
        var was = Left(platform);
        Run(w, 8);
        Assert.Contains(w.Events, e => e is Collided c && c.A == ram.Id && c.B == platform.Id);
        Assert.True(!w.Entities.Has(platform.Id) || Left(platform) < was - 300);
        Assert.True(w.Entities.Has(craft.Id));
    }

    [Fact]
    public void A_ship_told_to_leave_to_hold_or_to_stay_out_of_it_does_not_ram()
    {
        foreach (var tell in new Action<World, Entity>[]
        {
            (w, e) => IssueMove(w, [e.Id], 1000, 3000),
            (_, e) => e.Stance = Stance.Hold,
            (_, e) => e.Stance = Stance.Passive,
            // A flagship is kept, its battle with it.
            (w, e) => w.Mode.Flagships[e.Side] = e.Id,
        })
        {
            var w = NewWorld();
            var ship = SpawnShip(w, Faction.Klaed, ShipClass.Battlecruiser, 3000, 3000, 0);
            var foe = SpawnShip(w, Faction.Nairan, ShipClass.Dreadnought, 3300, 3000);
            foe.Stance = Stance.Hold;
            Disarm(w, ship);
            Silence(w);
            tell(w, ship);
            Run(w, 3);
            Assert.False(ship.Ramming);
            // Told to attack, it does, whatever its stance.
            IssueAttack(w, [ship.Id], foe.Id);
            Run(w, 0.1);
            Assert.True(ship.Ramming);
        }
    }

    [Fact]
    public void A_ship_with_a_gun_left_a_carrier_with_a_hangar_and_one_without_turrets_fight_on()
    {
        var w = NewWorld();
        var foe = SpawnShip(w, Faction.Nairan, ShipClass.Dreadnought, 3300, 3000);
        foe.Stance = Stance.Hold;
        var cruiser = SpawnShip(w, Faction.Klaed, ShipClass.Battlecruiser, 3000, 2700);
        foreach (var gun in ChildrenOf(w, cruiser.Id).Where(p => p.Weapons.Count > 0).Skip(1)) gun.Hull = 0;
        RemoveDead(w);
        var carrier = SpawnShip(w, Faction.Klaed, ShipClass.Carrier, 3000, 3000);
        Disarm(w, carrier);
        var support = SpawnShip(w, Faction.Klaed, ShipClass.Support, 3000, 3300);
        Silence(w);
        Run(w, 1);
        Assert.Equal((1, 2, null), (cruiser.Guns, carrier.Guns, support.Guns));
        Assert.False(cruiser.Ramming || carrier.Ramming || support.Ramming);
        foreach (var part in ChildrenOf(w, carrier.Id)) if (part.Hangar is not null) part.Hull = 0;
        Run(w, 1);
        Assert.True(carrier.Ramming);
    }

    [Fact]
    public void A_rammer_has_no_gun_and_charges_from_the_start()
    {
        var w = NewWorld();
        var ram = SpawnShip(w, Faction.Klaed, ShipClass.Rammer, 3000, 3000, 0);
        var foe = SpawnShip(w, Faction.Nairan, ShipClass.Battlecruiser, 3500, 3000, Math.PI / 2);
        foe.Stance = Stance.Hold;
        Silence(w);
        Assert.Empty(ram.Weapons);
        Assert.Equal(0, ram.Guns);
        Run(w, 0.6);
        var fastest = 0.0;
        for (var i = 0; i < 10 * 60 && !w.Events.Any(e => e is Collided); i++)
        {
            StepWorld(w);
            Assert.True(ram.Ramming);
            fastest = Math.Max(fastest, ram.Speed);
        }
        Expect.Greater(fastest, CruiseSpeed(w, ram) * 1.8);
        Assert.Single(w.Events.OfType<Collided>());
    }

    [Theory]
    // Bow first, its prow gives more than it takes; struck on its flank, it is a hull like another.
    [InlineData(true)]
    [InlineData(false)]
    public void A_rammers_prow_only_counts_bow_first(bool bowFirst)
    {
        var w = NewWorld();
        var ram = SpawnShip(w, Faction.Klaed, ShipClass.Rammer, 3000, 3000, bowFirst ? 0 : Math.PI / 2);
        var foe = SpawnShip(w, Faction.Nairan, ShipClass.Battlecruiser, 3066, 3000, bowFirst ? Math.PI / 2 : Math.PI);
        if (bowFirst) ram.Speed = 190;
        else foe.Speed = 190;
        var (wasRam, wasFoe) = (Left(ram), Left(foe));
        for (var i = 0; i < 5; i++) Movement.Separate(Step(w, ram, foe));
        var (taken, given) = (wasRam - Left(ram), wasFoe - Left(foe));
        Expect.Greater(taken, 50);
        var prow = Ships.Defs[ShipClass.Rammer].Prow;
        Expect.Close(given / taken, bowFirst ? prow * prow : 1, 3);
        // What is told is what the one hurt the most took.
        Expect.Close(w.Events.OfType<Collided>().Max(c => c.Damage), Math.Max(given, taken), 3);
    }

    [Theory]
    // A ram hits harder by its race and rank, as guns do, and takes no more for it; a ship that only bumps has no bonus.
    [InlineData(true)]
    [InlineData(false)]
    public void Damage_bonuses_count_in_a_ram(bool ramming)
    {
        (double Given, double Taken) Blow(int rank)
        {
            var w = NewWorld();
            var ram = SpawnShip(w, Faction.Klaed, ShipClass.Frigate, 3000, 3000, 0);
            var foe = SpawnShip(w, Faction.Nairan, ShipClass.Battlecruiser, 3066, 3000, Math.PI / 2);
            (ram.Speed, ram.Ramming, ram.Rank) = (190, ramming, rank);
            var (wasRam, wasFoe) = (Left(ram), Left(foe));
            for (var i = 0; i < 5; i++) Movement.Separate(Step(w, ram, foe));
            return (wasFoe - Left(foe), wasRam - Left(ram));
        }
        var (green, veteran) = (Blow(0), Blow(3));
        Expect.Greater(green.Taken, 10);
        Expect.Close(green.Given / green.Taken, ramming ? Factions.Trait(Faction.Klaed).Damage : 1, 3);
        Expect.Close(veteran.Given / green.Given, ramming ? 1 + 3 * Veterans.DamagePerRank : 1, 3);
        Expect.Close(veteran.Taken, green.Taken, 3);
    }

    [Fact]
    public void A_rammer_goes_for_the_big_hull_and_lets_craft_be()
    {
        var w = NewWorld();
        var ram = SpawnShip(w, Faction.Klaed, ShipClass.Rammer, 3000, 3000, 0);
        SpawnShip(w, Faction.Nairan, ShipClass.Fighter, 3100, 3000);
        SpawnShip(w, Faction.Nairan, ShipClass.Frigate, 3000, 3300);
        var big = SpawnShip(w, Faction.Nairan, ShipClass.Dreadnought, 3300, 3000);
        foreach (var e in w.Entities) if (e.Side == Faction.Nairan) e.Stance = Stance.Hold;
        Silence(w);
        Run(w, 0.6);
        Assert.Equal(big, AbilitySystem.OwnerOf(w, w.Entities.Get(ram.TargetId)!));
    }

    [Fact]
    public void Two_rammers_bow_to_bow_do_not_veer_off()
    {
        var w = NewWorld();
        var a = SpawnShip(w, Faction.Klaed, ShipClass.Rammer, 2700, 3000, 0);
        var b = SpawnShip(w, Faction.Nairan, ShipClass.Rammer, 3300, 3000, Math.PI);
        IssueAttack(w, [a.Id], b.Id);
        IssueAttack(w, [b.Id], a.Id);
        for (var i = 0; i < 5 * 60 && !w.Events.Any(e => e is Collided); i++) StepWorld(w);
        var hit = w.Events.OfType<Collided>().First();
        Assert.InRange(hit.X, 2980, 3020);
        Assert.InRange(hit.Y, 2995, 3005);
    }

    [Fact]
    public void Flown_by_hand_a_rammer_charges_while_it_fires()
    {
        var w = NewWorld();
        var ram = SpawnShip(w, Faction.Klaed, ShipClass.Rammer, 1000, 3000, 0);
        ram.Pilot = new Pilot { Thrust = 1 };
        Run(w, 4);
        Assert.False(ram.Ramming);
        Expect.Close(ram.Speed, CruiseSpeed(w, ram), 6);
        ram.Pilot.Firing = true;
        Run(w, 4);
        Assert.True(ram.Ramming);
        Expect.Close(ram.Speed, CruiseSpeed(w, ram) * RamBoost, 6);
    }

    [Fact]
    public void A_replica_hears_of_the_blow_and_sees_its_own_ship_ram()
    {
        var w = NewWorld();
        var own = SpawnShip(w, Faction.Klaed, ShipClass.Frigate, 500, 500);
        var foe = SpawnShip(w, Faction.Nairan, ShipClass.Frigate, 540, 500);
        own.Ramming = foe.Ramming = true;
        own.Stance = Stance.Aggressive;
        var blow = new Collided(520, 500, own.Id, foe.Id, 123);
        var replica = new World();
        using var ms = new MemoryStream();
        using (var bw = new BinaryWriter(ms, System.Text.Encoding.UTF8, true)) Snapshot.Write(w, Faction.Klaed, bw, [blow]);
        ms.Position = 0;
        Snapshot.Read(new BinaryReader(ms), replica);
        Assert.Equal(blow, Assert.Single(replica.Events));
        Assert.Equal((true, Stance.Aggressive), (replica.Entities.Get(own.Id)!.Ramming, replica.Entities.Get(own.Id)!.Stance));
        Assert.False(replica.Entities.Get(foe.Id)!.Ramming);
    }
}
