using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.AbilitySystem;
using static SandboxShip.Sim.Steps;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim.Tests;

public class ArmTests
{
    static readonly Side Mine = new(0), Foe = new(1);

    public static TheoryData<Faction> Races => [.. Factions.All];
    public static TheoryData<Faction> Strikers => [.. Factions.All.Where(f => Arms.Of(Arms.For(f)!.Value).Aim != ArmTarget.Self)];

    static World NewWorld(Faction race)
    {
        var w = CreateWorld(6000, 4000);
        AddSide(w, Mine, race, 100000);
        AddSide(w, Foe, Faction.Klaed, 100000);
        return w;
    }

    static (Entity Titan, AbilityId Arm) Titan(World w, Faction race, double x = 1000, double y = 2000)
    {
        var titan = SpawnShip(w, Mine, ShipClass.Titan, x, y);
        Quiet(w, titan);
        return (titan, Arms.For(race)!.Value);
    }

    static Entity Target(World w, ShipClass cls, double x, double y)
    {
        var t = SpawnShip(w, Foe, cls, x, y);
        Quiet(w, t);
        t.ShieldRegen = 0;
        return t;
    }

    static void Quiet(World w, Entity e)
    {
        e.Stance = Stance.Hold;
        e.Weapons = [];
        foreach (var p in ChildrenOf(w, e.Id)) (p.Weapons, p.Hangar) = ([], null);
        foreach (var f in w.Factions.Values) f.AutoAbilities = false;
    }

    static double Life(Entity e) => Math.Max(0, e.Hull) + e.Shield;

    static AbilityState State(Entity e, AbilityId id) => e.Abilities.Find(a => a.Id == id)!;

    [Theory, MemberData(nameof(Races))]
    public void Only_the_three_biggest_ships_of_a_race_carry_its_arm(Faction race)
    {
        foreach (var cls in Ships.Warships)
        {
            var w = NewWorld(race);
            var ship = SpawnShip(w, Mine, cls, 1000, 1000);
            var armed = cls is ShipClass.Titan or ShipClass.Leviathan or ShipClass.Colossus;
            Assert.Equal(armed, ArmSystem.Mount(w, ship) is not null);
            Assert.Equal(armed ? 1 : 0, ship.Abilities.Count(a => Arms.Is(a.Id)));
        }
    }

    [Fact]
    public void Each_race_has_an_arm_of_its_own_and_the_errants_none()
    {
        Assert.Equal(Factions.All.Count, Factions.All.Select(Arms.For).Distinct().Count());
        var w = NewWorld(Faction.Klaed);
        AddFaction(w, Faction.Errant, 0);
        Assert.Null(ArmSystem.Mount(w, SpawnShip(w, Faction.Errant, ShipClass.Colossus, 1000, 1000)));
    }

    [Theory, InlineData(ShipClass.Titan), InlineData(ShipClass.Leviathan), InlineData(ShipClass.Colossus)]
    public void Each_race_carries_its_arm_somewhere_else(ShipClass cls)
    {
        var places = Factions.All.Select(f => Arms.SlotOf(f, cls)!).Select(s => (s.X, s.Y)).ToList();
        Assert.Equal(places.Count, places.Distinct().Count());
    }

    [Theory, MemberData(nameof(Strikers))]
    public void Every_arm_hurts_what_it_is_aimed_at(Faction race)
    {
        var w = NewWorld(race);
        var (titan, arm) = Titan(w, race);
        var t = Target(w, ShipClass.Dreadnought, 1700, 2000);
        var before = Life(t);
        Assert.True(UseAbility(w, titan, arm, new Aim(t.X, t.Y, t.Id)).Ok);
        Run(w, 1);
        Assert.Equal(before, Life(t));
        Run(w, 8);
        Expect.Greater(before - Life(t), 1100);
        Expect.Greater(State(titan, arm).Cooldown, 30);
    }

    [Theory, MemberData(nameof(Strikers))]
    public void An_arm_shot_off_fires_no_more(Faction race)
    {
        var w = NewWorld(race);
        var (titan, arm) = Titan(w, race);
        var t = Target(w, ShipClass.Dreadnought, 1700, 2000);
        var before = Life(t);
        Assert.True(UseAbility(w, titan, arm, new Aim(t.X, t.Y, t.Id)).Ok);
        Run(w, 0.5);
        ArmSystem.Mount(w, titan)!.Hull = 0;
        Run(w, 8);
        Assert.Equal(before, Life(t));
        State(titan, arm).Cooldown = 0;
        Assert.False(UseAbility(w, titan, arm, new Aim(t.X, t.Y, t.Id)).Ok);
        Assert.Equal(0, State(titan, arm).Cooldown);
    }

    [Fact]
    public void A_target_lost_while_charging_gives_most_of_the_reload_back()
    {
        var w = NewWorld(Faction.Klaed);
        var (titan, arm) = Titan(w, Faction.Klaed);
        var t = Target(w, ShipClass.Frigate, 1700, 2000);
        Assert.True(UseAbility(w, titan, arm, new Aim(t.X, t.Y, t.Id)).Ok);
        Run(w, 0.5);
        t.Hull = 0;
        Run(w, 0.5);
        Assert.Empty(w.Strikes);
        Expect.Less(State(titan, arm).Cooldown, Arms.Lost + 0.1);
    }

    [Theory, MemberData(nameof(Strikers))]
    public void A_target_gone_on_the_last_step_before_the_shot_does_not_break_the_battle(Faction race)
    {
        var w = NewWorld(race);
        var (titan, arm) = Titan(w, race);
        var t = Target(w, ShipClass.Frigate, 1700, 2000);
        Assert.True(UseAbility(w, titan, arm, new Aim(t.X, t.Y, t.Id)).Ok);
        Run(w, 0.5);
        Assert.Single(w.Strikes).Delay = 0.001;
        w.Entities.Remove(t.Id);
        AbilitySystem.UpdateAbilities(w, 1.0 / 30);
        Assert.Empty(w.Strikes);
    }

    [Fact]
    public void The_aegis_covers_the_fleet_until_its_projector_is_lost()
    {
        var w = NewWorld(Faction.Nairan);
        var (titan, arm) = Titan(w, Faction.Nairan);
        var near = SpawnShip(w, Mine, ShipClass.Frigate, 1200, 2000);
        var far = SpawnShip(w, Mine, ShipClass.Frigate, 2500, 2000);
        Assert.True(UseAbility(w, titan, arm, null).Ok);
        Run(w, 0.5);
        Assert.Equal((Arms.AegisTaken, Arms.AegisTaken, 1), (DamageTaken(w, titan), DamageTaken(w, near), DamageTaken(w, far)));
        ArmSystem.Mount(w, titan)!.Hull = 0;
        Run(w, 0.5);
        Assert.Equal(1, DamageTaken(w, near));
        State(titan, arm).Cooldown = 0;
        Assert.False(UseAbility(w, titan, arm, null).Ok);
    }

    [Fact]
    public void An_automatic_aegis_waits_for_the_fleet_to_be_struck()
    {
        var w = NewWorld(Faction.Nairan);
        var (titan, arm) = Titan(w, Faction.Nairan);
        w.Factions[Mine].AutoAbilities = true;
        Run(w, 2);
        Assert.Equal(0, State(titan, arm).Cooldown);
        Hurt(w, titan, 10, Foe);
        Run(w, 1);
        Expect.Greater(State(titan, arm).Active, 0);
    }

    [Theory, InlineData(ShipClass.Titan, 12), InlineData(ShipClass.Colossus, 24)]
    public void The_wing_flies_for_a_while_then_is_gone(ShipClass cls, int size)
    {
        var w = NewWorld(Faction.Mekhane);
        var ship = SpawnShip(w, Mine, cls, 1000, 2000);
        Quiet(w, ship);
        int Wing() => w.Entities.Count(e => e.Kind == EntityKind.Ship && e.Cls == ShipClass.Interceptor && e.Launched);
        Assert.True(UseAbility(w, ship, AbilityId.Wing, null).Ok);
        Run(w, 1);
        Assert.Equal(size, Wing());
        Run(w, Arms.WingLife);
        Assert.Equal(0, Wing());
    }

    [Fact]
    public void The_wing_goes_for_the_enemy()
    {
        var w = NewWorld(Faction.Mekhane);
        var (titan, arm) = Titan(w, Faction.Mekhane);
        var t = Target(w, ShipClass.Dreadnought, 1600, 2000);
        var before = Life(t);
        Assert.True(UseAbility(w, titan, arm, null).Ok);
        Run(w, 12);
        Expect.Less(Life(t), before);
    }

    [Fact]
    public void The_siphon_goes_through_shields_and_mends_its_ship()
    {
        var w = NewWorld(Faction.Nautolan);
        var (titan, arm) = Titan(w, Faction.Nautolan);
        titan.Hull = titan.MaxHull / 2;
        var t = Target(w, ShipClass.Dreadnought, 1700, 2000);
        var hull = titan.Hull;
        Assert.True(UseAbility(w, titan, arm, new Aim(t.X, t.Y, t.Id)).Ok);
        Run(w, 3);
        Assert.Equal(t.MaxShield, t.Shield);
        Expect.Close(2600, t.MaxHull - t.Hull);
        Expect.Greater(titan.Hull - hull, 1000 - 1);
    }

    [Fact]
    public void The_harpoon_drags_a_ship_and_leaves_the_raid_boss_where_it_is()
    {
        var w = NewWorld(Faction.Vahri);
        AddFaction(w, Faction.Errant, 0);
        var (titan, arm) = Titan(w, Faction.Vahri);
        var t = Target(w, ShipClass.Dreadnought, 1850, 2000);
        Assert.True(UseAbility(w, titan, arm, new Aim(t.X, t.Y, t.Id)).Ok);
        Run(w, 8);
        Expect.Less(t.X, 1850 - 300);
        Assert.Null(t.Effects.TowedBy);
        var boss = SpawnShip(w, Faction.Errant, ShipClass.Colossus, 1700, 3000);
        Assert.False(ArmSystem.Towable(w, boss));
        var station = SpawnStation(w, Foe, 1500, 2500);
        State(titan, arm).Cooldown = 0;
        Assert.False(UseAbility(w, titan, arm, new Aim(station.X, station.Y, station.Id)).Ok);
    }

    [Fact]
    public void The_prism_leaps_to_the_next_foes_weaker_each_time()
    {
        var w = NewWorld(Faction.Aelith);
        var (titan, arm) = Titan(w, Faction.Aelith);
        var row = Enumerable.Range(0, 6).Select(i => Target(w, ShipClass.Battlecruiser, 1600 + 250 * i, 2000)).ToList();
        foreach (var t in row) t.Shield = t.MaxShield = 5000;
        Assert.True(UseAbility(w, titan, arm, new Aim(row[0].X, row[0].Y, row[0].Id)).Ok);
        Run(w, 2.5);
        var lost = row.Select(t => t.MaxShield - t.Shield).ToList();
        for (var i = 1; i <= Arms.Refractions; i++) Expect.Close(lost[i - 1] * Arms.RefractionShare, lost[i]);
        Assert.Equal(0, lost[Arms.Refractions + 1]);
    }

    [Fact]
    public void The_mosquitoes_go_from_a_dead_prey_to_the_next()
    {
        var w = NewWorld(Faction.Xyrr);
        var (titan, arm) = Titan(w, Faction.Xyrr);
        var first = Target(w, ShipClass.Battlecruiser, 1500, 2000);
        var next = Target(w, ShipClass.Dreadnought, 1900, 2000);
        Assert.True(UseAbility(w, titan, arm, new Aim(first.X, first.Y, first.Id)).Ok);
        Run(w, 4);
        Expect.Less(Life(first), first.MaxHull + first.MaxShield);
        var before = Life(next);
        first.Hull = 0;
        Run(w, 4);
        Expect.Less(Life(next), before);
        ArmSystem.Mount(w, titan)!.Hull = 0;
        Run(w, 0.5);
        Assert.Empty(w.Strikes);
        var left = Life(next);
        Run(w, 2);
        Assert.Equal(left, Life(next));
    }

    [Theory, MemberData(nameof(Strikers))]
    public void An_automatic_titan_fires_its_arm_by_itself(Faction race)
    {
        var w = NewWorld(race);
        var (titan, arm) = Titan(w, race);
        Target(w, ShipClass.Dreadnought, 1700, 2000);
        Target(w, ShipClass.Battlecruiser, 1750, 2100);
        w.Factions[Mine].AutoAbilities = true;
        Run(w, 3);
        Expect.Greater(State(titan, arm).Cooldown, 0);
    }

    [Theory, MemberData(nameof(Strikers))]
    public void A_charging_arm_crosses_the_network_and_a_save(Faction race)
    {
        var w = NewWorld(race);
        var (titan, arm) = Titan(w, race);
        var t = Target(w, ShipClass.Dreadnought, 1700, 2000);
        Assert.True(UseAbility(w, titan, arm, new Aim(t.X, t.Y, t.Id)).Ok);
        Run(w, 0.5);
        var replica = CreateWorld(6000, 4000);
        using var bytes = new MemoryStream();
        Snapshot.Write(w, Foe, new BinaryWriter(bytes));
        bytes.Position = 0;
        Snapshot.Read(new BinaryReader(bytes), replica);
        var s = Assert.Single(replica.Strikes);
        Assert.Equal((arm, w.Strikes[0].Mount, w.Strikes[0].Target), (s.Arm, s.Mount, s.Target));
        var copy = StateWire.Read<World>(StateWire.Write(w));
        Run(w, 5);
        Run(copy, 5);
        Assert.Equal(Life(w.Entities.Get(t.Id)!), Life(copy.Entities.Get(t.Id)!));
    }
}
