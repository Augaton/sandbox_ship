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

    [Theory, MemberData(nameof(Races))]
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
        Expect.Greater(before - Life(t), 1300);
        Expect.Greater(State(titan, arm).Cooldown, 30);
    }

    [Theory, MemberData(nameof(Races))]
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

    [Fact]
    public void The_ion_spear_strips_shields_and_stuns_along_its_line()
    {
        var w = NewWorld(Faction.Nairan);
        var (titan, arm) = Titan(w, Faction.Nairan);
        var near = Target(w, ShipClass.Battlecruiser, 1500, 2060);
        var far = Target(w, ShipClass.Battlecruiser, 1900, 2060);
        var aside = Target(w, ShipClass.Battlecruiser, 1600, 2600);
        Assert.True(UseAbility(w, titan, arm, new Aim(1400, 2074)).Ok);
        for (var i = 0; i < 300 && w.Strikes.Count > 0; i++) Run(w, Step);
        Assert.Equal((0, 0), (near.Shield, far.Shield));
        Expect.Greater(near.Effects.Stunned, 0);
        Assert.Equal(aside.MaxShield, aside.Shield);
        Assert.Equal(0, aside.Effects.Stunned);
        Expect.Greater(near.Hull, near.MaxHull * 0.5);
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
        Expect.Close(2000, t.MaxHull - t.Hull);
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
    public void The_resonator_strikes_three_times_harder_and_harder()
    {
        var w = NewWorld(Faction.Mekhane);
        var (titan, arm) = Titan(w, Faction.Mekhane);
        var station = SpawnStation(w, Foe, 1800, 2000);
        station.Shield = station.MaxShield = 50000;
        Assert.True(UseAbility(w, titan, arm, new Aim(1800, 2000)).Ok);
        var blows = new List<double>();
        for (var i = 0; i < 400; i++)
        {
            Run(w, Step);
            blows.AddRange(w.Events.OfType<StrikeLanded>().Select(s => s.Strike.Damage));
            w.Events.Clear();
        }
        Assert.Equal([800, 1200, 1800], blows);
        Assert.Empty(w.Strikes);
    }

    [Fact]
    public void Point_defense_thins_the_brood()
    {
        double Lost(bool guarded)
        {
            var w = NewWorld(Faction.Xyrr);
            var (titan, arm) = Titan(w, Faction.Xyrr);
            var t = Target(w, ShipClass.Dreadnought, 1850, 2000);
            t.Hull = t.MaxHull = 50000;
            for (var i = 0; guarded && i < 6; i++) SpawnShip(w, Foe, ShipClass.Corvette, 1800, 1850 + 60 * i).Stance = Stance.Hold;
            Assert.True(UseAbility(w, titan, arm, new Aim(t.X, t.Y, t.Id)).Ok);
            Run(w, 8);
            return t.MaxHull + t.MaxShield - Life(t);
        }
        Expect.Less(Lost(true), Lost(false));
    }

    [Theory, MemberData(nameof(Races))]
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

    [Theory, MemberData(nameof(Races))]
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
