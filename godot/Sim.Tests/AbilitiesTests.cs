// Port of tests/abilities.test.ts.
using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.AbilitySystem;
using static SandboxShip.Sim.Steps;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim.Tests;

public class AbilitiesTests
{
    static World NewWorld()
    {
        var w = CreateWorld(6000, 4000);
        AddFaction(w, Faction.Klaed, 100000);
        AddFaction(w, Faction.Nairan, 100000);
        AddFaction(w, Faction.Nautolan, 100000);
        return w;
    }

    static HeroId Hero(Faction f, HeroRole r) => new(f, r);

    /// <summary>No guns on the ship nor on its turrets: what a test sees is the ability's work alone.</summary>
    static Entity Disarm(World w, Entity e)
    {
        foreach (var part in ChildrenOf(w, e.Id).Prepend(e)) part.Weapons = [];
        e.Range = 0;
        return e;
    }

    /// <summary>
    /// A target that stays put and does not shoot back: flown by hand with nothing pressed, it
    /// neither gets out of the way of blows nor falls back to be repaired (Movement).
    /// </summary>
    static Entity Dummy(World w, double x, double y, Faction faction = Faction.Nairan)
    {
        var dummy = Disarm(w, SpawnShip(w, faction, ShipClass.Support, x, y));
        dummy.Pilot = new Pilot();
        return dummy;
    }

    // Aimed abilities.

    [Fact]
    public void A_point_ability_is_brought_back_within_range_an_enemy_ability_needs_a_seen_enemy_in_range()
    {
        var w = NewWorld();
        var kesh = SpawnHero(w, Faction.Klaed, Hero(Faction.Klaed, HeroRole.Ace), 1000, 1000);
        var near = Dummy(w, 1500, 1000);
        var far = Dummy(w, 2500, 1000);
        Assert.Equal(Result.Fail("Choisis un ennemi"), UseAbility(w, kesh));
        Assert.Equal(Result.Fail("Cible hors de portée"), UseAbility(w, kesh, new Aim(far.X, far.Y, far.Id)));
        Assert.True(UseAbility(w, kesh, new Aim(near.X, near.Y, near.Id)).Ok);

        var vorrak = SpawnHero(w, Faction.Klaed, Hero(Faction.Klaed, HeroRole.Admiral), 1000, 2000);
        Assert.True(UseAbility(w, vorrak, new Aim(5000, 2000)).Ok);
        Expect.Close(1000 + Abilities.Defs[AbilityId.OrbitalStrike].Range!.Value, w.Strikes[0].X, 5);
    }

    [Fact]
    public void The_orbital_strike_lands_after_its_delay_on_enemies_only()
    {
        var w = NewWorld();
        var vorrak = Disarm(w, SpawnHero(w, Faction.Klaed, Hero(Faction.Klaed, HeroRole.Admiral), 1000, 1000));
        var foe = Dummy(w, 1600, 1000);
        var friend = Dummy(w, 1650, 1000, Faction.Klaed);
        var outside = Dummy(w, 1600, 1400);
        var hull = foe.Hull + foe.Shield;
        UseAbility(w, vorrak, new Aim(1600, 1000));
        Run(w, Abilities.OrbitalDelay - 0.2);
        Expect.Close(hull, foe.Hull + foe.Shield, 0);
        Run(w, 0.4);
        Expect.Less(foe.Hull + foe.Shield, hull - 600);
        Assert.Equal(friend.MaxHull, friend.Hull);
        Assert.Equal(outside.MaxHull, outside.Hull);
    }

    [Fact]
    public void The_titans_spinal_beam_strikes_everything_on_its_line_after_charging()
    {
        var w = NewWorld();
        var titan = Disarm(w, SpawnShip(w, Faction.Klaed, ShipClass.Titan, 1000, 1000));
        var onLine = Dummy(w, 1800, 1000);
        var offLine = Dummy(w, 1800, 1200);
        UseAbility(w, titan, new Aim(2000, 1000));
        Run(w, Abilities.SpinalCharge + 0.1);
        Expect.Less(onLine.Hull, onLine.MaxHull);
        Assert.Equal(offLine.MaxHull, offLine.Hull);
    }

    [Fact]
    public void The_spinal_beam_waits_for_the_bow_goes_with_it_and_the_ship_holds_still_while_it_leaves()
    {
        var w = NewWorld();
        var titan = Disarm(w, SpawnShip(w, Faction.Klaed, ShipClass.Titan, 1000, 1000));
        titan.Speed = 32;
        var foe = Dummy(w, 1000, 1800);
        // Told to go the other way: the beam comes first, the order after it.
        Movement.IssueMove(w, [titan.Id], 3000, 1000);
        UseAbility(w, titan, new Aim(1000, 1800));
        // A quarter turn, longer than the charge: nothing leaves before the bow is on the aim.
        var turn = Math.PI / 2 / Ships.Defs[ShipClass.Titan].TurnRate;
        Expect.Greater(turn, Abilities.SpinalCharge + 1);
        var waited = 0.0;
        while (w.Strikes.Count > 0 && waited < 20)
        {
            var (x, y, angle) = (titan.X, titan.Y, titan.Angle);
            StepWorld(w);
            waited += Step;
            if (w.Strikes.Count == 0) break;
            // The line is the keel's, as the ship stood when the step began.
            var s = w.Strikes[0];
            Expect.Close(0, Hypot(s.X - x, s.Y - y), 5);
            Expect.Close(angle, Math.Atan2(s.Y2 - s.Y, s.X2 - s.X), 5);
            Assert.Equal(foe.MaxHull, foe.Hull);
        }
        Expect.Close(turn, waited, 0);
        Expect.Less(foe.Hull, foe.MaxHull);
        Expect.Close(Math.PI / 2, titan.Angle, 2);
        // The bow stays on the beam as long as it shows, then the order goes on.
        var bow = titan.Angle;
        Run(w, Abilities.SpinalHold - 0.1);
        Assert.Equal(bow, titan.Angle);
        Run(w, 2);
        Expect.Less(titan.Angle, bow - 0.2);
    }

    [Fact]
    public void A_ship_lost_as_it_charges_its_spinal_beam_fires_nothing()
    {
        var w = NewWorld();
        var titan = Disarm(w, SpawnShip(w, Faction.Klaed, ShipClass.Titan, 1000, 1000));
        var foe = Dummy(w, 1800, 1000);
        UseAbility(w, titan, new Aim(1800, 1000));
        Run(w, 1);
        titan.Hull = 0;
        Run(w, 2);
        Assert.Empty(w.Strikes);
        Assert.Equal(foe.MaxHull, foe.Hull);
    }

    [Fact]
    public void A_pilot_s_spinal_beam_fires_where_the_bow_points_at_the_end_of_the_charge()
    {
        var w = NewWorld();
        var titan = Disarm(w, SpawnShip(w, Faction.Klaed, ShipClass.Titan, 1000, 1000));
        titan.Pilot = new Pilot();
        var (ahead, aimed) = (Dummy(w, 1800, 1000), Dummy(w, 1000, 1800));
        UseAbility(w, titan, new Aim(1000, 1800));
        Run(w, Abilities.SpinalCharge + 0.1);
        Expect.Less(ahead.Hull, ahead.MaxHull);
        Assert.Equal(aimed.MaxHull, aimed.Hull);
        // The helm is locked while the beam leaves.
        titan.Pilot.Turn = 1;
        Run(w, 0.5);
        Assert.Equal(0, titan.Angle);
        Run(w, 1);
        Expect.Greater(titan.Angle, 0);
    }

    [Theory]
    [InlineData(1800, 1200, true)]
    [InlineData(1000, 1800, false)]
    public void An_automatic_spinal_beam_only_goes_for_what_the_bow_can_be_on_in_time(double x, double y, bool fires)
    {
        var w = NewWorld();
        w.Factions[Faction.Klaed].AutoAbilities = true;
        var titan = Disarm(w, SpawnShip(w, Faction.Klaed, ShipClass.Titan, 1000, 1000));
        // It picks a target as with its guns; holding, it does not turn to it by itself.
        titan.Range = 900;
        titan.Stance = Stance.Hold;
        var foe = Dummy(w, x, y);
        Run(w, 1.5);
        Assert.Equal(foe.Id, titan.TargetId);
        Assert.Equal(fires, w.Strikes.Count > 0);
    }

    /// <summary>A blow from the sky coming down at once on a spot.</summary>
    static void Blow(World w, double x, double y, double damage = 650, StrikeKind kind = StrikeKind.Orbital, double radius = 220)
    {
        w.Strikes.Add(new Strike { Kind = kind, Side = Faction.Klaed, X = x, Y = y, X2 = kind == StrikeKind.Beam ? x + 500 : x, Y2 = y, Radius = radius, Damage = damage, Delay = 0.01, Total = 0.01 });
        Run(w, 0.05);
    }

    [Theory]
    [InlineData(StrikeKind.Orbital)]
    [InlineData(StrikeKind.Beam)]
    [InlineData(StrikeKind.Stellar)]
    public void A_blow_from_the_sky_takes_a_ship_s_shield_once_and_leaves_its_parts_alone_while_it_holds(StrikeKind kind)
    {
        var w = NewWorld();
        var ship = Disarm(w, SpawnShip(w, Faction.Nairan, ShipClass.Dreadnought, 2000, 2000));
        ship.Pilot = new Pilot();
        var parts = ChildrenOf(w, ship.Id);
        var (shield, hull) = (ship.Shield, ship.Hull);
        Blow(w, 1900, 2000, kind: kind);
        // Blow by part, the 650 came off its shield ten times over.
        Assert.InRange(shield - ship.Shield, 640, 650);
        Assert.Equal(hull, ship.Hull);
        Assert.All(parts, p => Assert.Equal(p.MaxHull, p.Hull));
    }

    [Fact]
    public void Its_shield_down_a_ship_takes_the_blow_once_and_each_part_a_share_of_it()
    {
        var w = NewWorld();
        var ship = Disarm(w, SpawnShip(w, Faction.Nairan, ShipClass.Dreadnought, 2000, 2000));
        ship.Pilot = new Pilot();
        ship.Shield = 0;
        ship.MaxShield = 0;
        var parts = ChildrenOf(w, ship.Id);
        var hull = ship.Hull;
        Blow(w, 2000, 2000);
        Expect.Close(hull - 650, ship.Hull, 0);
        Assert.All(parts, p => Expect.Close(p.MaxHull - 650 * Abilities.PartShare, p.Hull, 0));
    }

    [Fact]
    public void A_blow_on_a_station_leaves_its_turrets_and_its_generator_standing()
    {
        var w = NewWorld();
        var station = SpawnStation(w, Faction.Nairan, 2000, 2000, 2);
        var parts = ChildrenOf(w, station.Id);
        var shield = station.Shield;
        Blow(w, 2000, 2000);
        Run(w, 0.1);
        // It used to take all four turrets off, and the generator with the shield of the whole station.
        Assert.Equal(parts.Count, ChildrenOf(w, station.Id).Count);
        Assert.InRange(shield - station.Shield, 640, 650);
        Assert.All(parts, p => Expect.Close(p.MaxHull - 650 * Abilities.PartShare, p.Hull, 0));
    }

    [Fact]
    public void A_ship_only_grazed_by_a_blow_takes_it_on_its_shield_once()
    {
        var w = NewWorld();
        var ship = Disarm(w, SpawnShip(w, Faction.Nairan, ShipClass.Dreadnought, 2000, 2000));
        ship.Pilot = new Pilot();
        var (shield, nose) = (ship.Shield, ChildrenOf(w, ship.Id).MaxBy(p => p.X)!);
        // Its forward turret is in the blast, its centre beyond it.
        Blow(w, nose.X + 200, nose.Y, radius: 200 + nose.Radius - 1);
        Assert.InRange(shield - ship.Shield, 640, 650);
    }

    [Fact]
    public void Energy_research_speeds_up_ships_abilities_not_the_star_lance()
    {
        var w = NewWorld();
        w.Factions[Faction.Klaed].Research[TechId.Energy] = 2;
        var ship = SpawnShip(w, Faction.Klaed, ShipClass.Frigate, 1000, 1000);
        Assert.True(UseAbility(w, ship).Ok);
        Expect.Close(Abilities.Defs[AbilityId.Overcharge].Cooldown * (1 - 2 * Techs.EnergyBonus), ship.Abilities[0].Cooldown);
        var lance = SpawnStructure(w, Faction.Klaed, BuildableType.StarLance, 3000, 3000);
        lance.Abilities[0].Cooldown = 0;
        Assert.True(UseAbility(w, lance, new Aim(5000, 3000)).Ok);
        Assert.Equal(Abilities.Defs[AbilityId.StarLance].Cooldown, lance.Abilities[0].Cooldown);
    }

    [Fact]
    public void A_broadside_reloads_its_guns_from_bow_to_stern_one_part_after_the_other()
    {
        var w = NewWorld();
        var ship = SpawnShip(w, Faction.Klaed, ShipClass.Dreadnought, 2000, 2000);
        var armed = ChildrenOf(w, ship.Id).Prepend(ship).Where(p => p.Weapons.Count > 0).ToList();
        foreach (var part in armed) foreach (var gun in part.Weapons) gun.Cooldown = 99;
        Assert.True(UseAbility(w, ship, AbilityId.Broadside, null).Ok);
        // Bow first: the further forward a part, the sooner its guns are ready; the ship's own count amidships.
        var order = armed.OrderBy(p => p.Weapons[0].Cooldown).ToList();
        Assert.True(order.Count > 2);
        for (var i = 0; i < order.Count; i++)
        {
            foreach (var gun in order[i].Weapons) Expect.Close(i * BroadsideStagger, gun.Cooldown, 6);
            if (i > 0) Assert.True((order[i - 1] == ship ? 0 : order[i - 1].Ox) >= (order[i] == ship ? 0 : order[i].Ox));
        }
    }

    // Hero powers.

    [Fact]
    public void A_mark_makes_the_target_take_half_again_as_much_damage()
    {
        var w = NewWorld();
        var kesh = Disarm(w, SpawnHero(w, Faction.Klaed, Hero(Faction.Klaed, HeroRole.Ace), 1000, 1000));
        var prey = Dummy(w, 1300, 1000);
        UseAbility(w, kesh, new Aim(prey.X, prey.Y, prey.Id));
        Assert.Equal(1.5, DamageTaken(w, prey));
        Run(w, Abilities.Marked + 0.1);
        Assert.Equal(1, DamageTaken(w, prey));
    }

    [Fact]
    public void A_shield_dome_halves_the_damage_its_allies_take()
    {
        var w = NewWorld();
        var selis = SpawnHero(w, Faction.Nairan, Hero(Faction.Nairan, HeroRole.Admiral), 1000, 1000);
        var inside = Dummy(w, 1200, 1000, Faction.Nairan);
        var outside = Dummy(w, 2000, 1000, Faction.Nairan);
        UseAbility(w, selis);
        StepWorld(w);
        Assert.Equal(0.5, DamageTaken(w, inside));
        Assert.Equal(1, DamageTaken(w, outside));
    }

    [Fact]
    public void A_cloaked_ace_cannot_be_seen_or_targeted_then_shows_again()
    {
        var w = NewWorld();
        var ilo = SpawnHero(w, Faction.Nairan, Hero(Faction.Nairan, HeroRole.Ace), 1000, 1000);
        var hunter = SpawnShip(w, Faction.Klaed, ShipClass.Frigate, 1200, 1000);
        UseAbility(w, ilo);
        Run(w, 1);
        Assert.False(Vision.IsVisible(w, Faction.Klaed, ilo));
        Assert.NotEqual(ilo.Id, hunter.TargetId);
        Run(w, Abilities.Defs[AbilityId.Cloak].Duration);
        Assert.True(Vision.IsVisible(w, Faction.Klaed, ilo));
    }

    [Fact]
    public void An_EMP_strips_shields_and_holds_enemy_ships_still()
    {
        var w = NewWorld();
        var tavi = SpawnHero(w, Faction.Nairan, Hero(Faction.Nairan, HeroRole.Engineer), 1000, 1000);
        var a = SpawnShip(w, Faction.Klaed, ShipClass.Frigate, 1200, 1000);
        a.Order = Order.Move(3000, 1000);
        UseAbility(w, tavi);
        Assert.Equal(0, a.Shield);
        Run(w, 1);
        Expect.Less(a.Speed, 5);
        Assert.Equal(0, a.Shield);
        Run(w, Abilities.Stunned);
        Assert.Equal(0, a.Effects.Stunned);
    }

    [Fact]
    public void Spores_eat_the_hull_through_the_shields()
    {
        var w = NewWorld();
        var kael = Disarm(w, SpawnHero(w, Faction.Nautolan, Hero(Faction.Nautolan, HeroRole.Ace), 1000, 1000));
        var prey = Dummy(w, 1300, 1000);
        UseAbility(w, kael, new Aim(prey.X, prey.Y, prey.Id));
        Run(w, 2);
        Expect.Greater(prey.Shield, 0);
        Expect.Less(prey.Hull, prey.MaxHull);
    }

    [Fact]
    public void A_graft_mends_allies_over_time()
    {
        var w = NewWorld();
        var om = SpawnHero(w, Faction.Nautolan, Hero(Faction.Nautolan, HeroRole.Engineer), 1000, 1000);
        // Beyond the reach of Om's own repair beam, within the graft.
        var hurt = Dummy(w, 1350, 1000, Faction.Nautolan);
        hurt.Hull = hurt.MaxHull * 0.3;
        UseAbility(w, om);
        Run(w, 5);
        Expect.Greater(hurt.Hull, hurt.MaxHull * 0.3 + hurt.MaxHull * 0.1);
    }

    [Fact]
    public void A_swarm_and_a_field_turret_only_last_a_while()
    {
        var w = NewWorld();
        var yshra = SpawnHero(w, Faction.Nautolan, Hero(Faction.Nautolan, HeroRole.Admiral), 1000, 1000);
        var ondra = SpawnHero(w, Faction.Klaed, Hero(Faction.Klaed, HeroRole.Engineer), 3000, 3000);
        UseAbility(w, yshra);
        UseAbility(w, ondra, new Aim(3100, 3000));
        // The mother ship's own hangar launches fighters too: count the swarm only.
        int Fighters() => w.Entities.Count(e => e.Type == "fighter" && e.Expires is not null);
        int Turrets() => w.Entities.Count(e => e.Type == "platform" && e.Side == Faction.Klaed);
        Assert.Equal(8, Fighters());
        Assert.Equal(1, Turrets());
        Run(w, 46);
        Assert.Equal(0, Fighters());
        Assert.Equal(0, Turrets());
    }

    [Fact]
    public void An_admiral_commands_allies_around_deal_more_damage()
    {
        var w = NewWorld();
        var frigate = SpawnShip(w, Faction.Klaed, ShipClass.Frigate, 1100, 1000);
        var before = Combat.DamageMult(w, frigate);
        SpawnHero(w, Faction.Klaed, Hero(Faction.Klaed, HeroRole.Admiral), 1000, 1000);
        StepWorld(w);
        Expect.Close(before * 1.15, Combat.DamageMult(w, frigate), 5);
    }

    [Fact]
    public void An_AI_faction_uses_its_powers_when_they_are_worth_it()
    {
        var w = NewWorld();
        w.Factions[Faction.Nairan].AutoAbilities = true;
        var tavi = SpawnHero(w, Faction.Nairan, Hero(Faction.Nairan, HeroRole.Engineer), 1000, 1000);
        SpawnShip(w, Faction.Klaed, ShipClass.Frigate, 1200, 1000);
        Run(w, 1);
        Assert.Equal(0, tavi.Ability!.Cooldown);
        SpawnShip(w, Faction.Klaed, ShipClass.Frigate, 1200, 1100);
        Run(w, 1);
        Expect.Greater(tavi.Ability!.Cooldown, 0);
    }

    // Titan.

    // The web version allowed one titan; this one allows two.
    [Fact]
    public void Two_titans_at_most_counting_those_in_the_queue()
    {
        var w = NewWorld();
        SpawnStation(w, Faction.Klaed, 700, 2000, 3);
        w.Factions[Faction.Klaed].Credits = 100000;
        Assert.True(Structures.EnqueueShip(w, Faction.Klaed, ShipClass.Titan).Ok);
        Assert.True(Structures.EnqueueShip(w, Faction.Klaed, ShipClass.Titan).Ok);
        Assert.Equal(Result.Fail("Titan : 2 au plus à la fois"), Structures.CanBuildShip(w, Faction.Klaed, ShipClass.Titan));
    }
}
