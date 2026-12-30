// The ancient researches (GalaxyAncients.cs): ruins with a guard, a probe, a fleet that digs for three turns and is wiped out
// by a guard it does not reach; fragments; the Institute and its studies; the weapons and the mistrust they earn; the
// Sentinel; and the same through commands, snapshots and saves.
using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.Galaxies;
using static SandboxShip.Sim.Tests.SupplyTests;

namespace SandboxShip.Sim.Tests;

public class AncientsTests
{
    static readonly Side K = Faction.Klaed, N = Faction.Nairan;

    /// <summary>The classic galaxy, quiet: Kla'ed at Vesper with credits, Nairan at Calyx, Orin (next to Vesper) holding ruins of this guard and kind.</summary>
    static Galaxy Ruined(int guard = 8, Fragment kind = Fragment.Weapon)
    {
        var g = Quiet();
        g.Truces.Clear();
        g.Factions[K].Credits = 1_000_000;
        g.Factions[N].Credits = 1_000_000;
        var orin = g.Planets[Id("Orin")];
        orin.Special = PlanetSpecial.Ruins;
        orin.Site = new AncientSite { Kind = kind, Guard = guard };
        return g;
    }

    static Planet Orin(Galaxy g) => g.Planets[Id("Orin")];

    static Fleet Frigates(Galaxy g, int n, Side? side = null, int? at = null) =>
        AddShipsAt(g, side ?? K, at ?? Orin(g).Id, new ShipCounts { [ShipClass.Frigate] = n })!;

    static void Run(Galaxy g, double seconds) => RunGalaxy(g, seconds);

    static AncientState Mine(Galaxy g, Side? side = null) => g.Factions[side ?? K].Ancient;

    static void Learn(Galaxy g, params AncientTech[] techs)
    {
        foreach (var t in techs) Mine(g).Done.Add(t);
    }

    // The ruins.

    [Fact]
    public void Generated_galaxies_hold_ruins_with_a_fragment_and_a_guard_and_the_classic_map_and_the_tutorial_none()
    {
        foreach (var seed in new[] { 1, 2, 21, 42, 99 })
        {
            foreach (var size in new[] { MapSize.Small, MapSize.Medium, MapSize.Large })
            {
                var layout = GalaxyGen.GenerateLayout(seed, 2, size);
                var g = CreateGalaxy(Faction.Klaed, [Faction.Nairan], true, seed, layout);
                var sites = g.Planets.Where(p => p.Site is not null).ToList();
                Assert.Equal(g.Planets.Count(p => p.Special == PlanetSpecial.Ruins), sites.Count);
                Expect.GreaterOrEqual(sites.Count, Ancients.SiteCount(g.Planets.Count));
                foreach (var p in sites)
                {
                    Assert.DoesNotContain(p.Id, layout.Capitals);
                    Assert.Null(layout.Planets[p.Id].Special);
                    Assert.Null(p.Site!.DugBy);
                    var guard = p.Site.Guard - Ancients.BaseGuard(p.Site.Kind);
                    Assert.Contains(guard, Ancients.GuardSteps);
                }
                // The three kinds come in turn, so that each is in the galaxy once it has three ruins.
                if (sites.Count >= 3) Assert.Equal(3, sites.Select(p => p.Site!.Kind).Distinct().Count());
                var again = CreateGalaxy(Faction.Klaed, [Faction.Nairan], true, seed, GalaxyGen.GenerateLayout(seed, 2, size));
                Assert.Equal(g.Planets.Select(p => (p.Id, p.Site?.Kind, p.Site?.Guard)), again.Planets.Select(p => (p.Id, p.Site?.Kind, p.Site?.Guard)));
            }
        }
        Assert.DoesNotContain(CreateGalaxy(Faction.Klaed, [Faction.Nairan]).Planets, p => p.Site is not null);
        Assert.DoesNotContain(TutorialGalaxy.Create().Planets, p => p.Site is not null || p.Special == PlanetSpecial.Ruins);
    }

    [Fact]
    public void The_sites_leave_the_other_specials_and_the_layout_where_they_were_drawn()
    {
        // Ruins are put on planets with no special: every special of the layout, and every planet it names, stays.
        var layout = GalaxyGen.GenerateLayout(42, 2, MapSize.Large);
        var g = CreateGalaxy(Faction.Klaed, [Faction.Nairan], true, 42, layout);
        foreach (var p in g.Planets.Where(p => layout.Planets[p.Id].Special is not null)) Assert.Equal(layout.Planets[p.Id].Special, p.Special);
        Assert.Equal(layout.Planets.Count, g.Planets.Count);
    }

    [Fact]
    public void A_probe_costs_credits_and_a_turn_and_tells_the_guard_and_the_fragment_once()
    {
        var g = Ruined(14, Fragment.Hull);
        var orin = Orin(g);
        var credits = g.Factions[K].Credits;
        Assert.False(KnowsSite(g, K, orin));
        Assert.True(Probe(g, K, orin.Id).Ok);
        Assert.Equal(credits - Ancients.ProbeCost, g.Factions[K].Credits);
        Assert.Equal("Sonde en route", CanProbe(g, K, orin.Id).Reason);
        Run(g, Ancients.Turn - 1);
        Assert.False(KnowsSite(g, K, orin));
        Run(g, 2);
        Assert.True(KnowsSite(g, K, orin));
        Assert.False(KnowsSite(g, N, orin));
        Assert.Single(g.Events.OfType<RuinsProbed>());
        Assert.Equal("Ruines déjà sondées", CanProbe(g, K, orin.Id).Reason);
        // Nothing to probe elsewhere, or with nothing to pay.
        Assert.Equal("Pas de ruines ici", CanProbe(g, K, Id("Maru")).Reason);
        g.Factions[N].Credits = Ancients.ProbeCost - 1;
        Assert.Equal("Crédits insuffisants", CanProbe(g, N, orin.Id).Reason);
    }

    [Fact]
    public void A_probe_of_ruins_already_dug_is_refused()
    {
        var g = Ruined();
        Orin(g).Site!.DugBy = N;
        Assert.Equal("Ruines déjà fouillées", CanProbe(g, K, Orin(g).Id).Reason);
        // Whoever dug them, and everyone, knows what they held.
        Assert.True(KnowsSite(g, K, Orin(g)));
    }

    // The digs.

    [Fact]
    public void A_fleet_that_reaches_the_guard_digs_for_three_turns_and_brings_a_fragment_home()
    {
        var g = Ruined(8, Fragment.Core);
        var fleet = Frigates(g, 4);
        Assert.True(Dig(g, K, fleet.Id).Ok);
        Assert.Equal("Flotte en fouille", SendFleet(g, fleet.Id, Id("Vesper")).Reason);
        Run(g, Ancients.DigTurns * Ancients.Turn - 1);
        Assert.NotNull(fleet.Dig);
        Assert.Equal(0, Mine(g).Core);
        Run(g, 2);
        Assert.Null(fleet.Dig);
        Assert.Equal(1, Mine(g).Core);
        Assert.Equal((Fragment.Core, 1), (Assert.Single(g.Events.OfType<RuinsDug>()).Kind, Assert.Single(g.Events.OfType<RuinsDug>()).Gain));
        Assert.Equal(K, Orin(g).Site!.DugBy);
        // The fleet is whole, and the ruins are spent.
        Assert.Equal(4, g.Fleets[fleet.Id].Ships.Of(ShipClass.Frigate));
        Assert.Equal("Ruines déjà fouillées", CanDig(g, K, fleet.Id).Reason);
        Assert.True(SendFleet(g, fleet.Id, Id("Vesper")).Ok);
    }

    [Fact]
    public void A_fleet_twice_as_strong_as_the_guard_brings_two_fragments()
    {
        var g = Ruined(8);
        Assert.True(Dig(g, K, Frigates(g, 8).Id).Ok);
        Run(g, 62);
        Assert.Equal(2, Mine(g).Weapon);
        Assert.Equal(2, g.Events.OfType<RuinsDug>().Single().Gain);
    }

    [Fact]
    public void A_guard_the_faction_knows_refuses_a_fleet_that_would_not_reach_it_and_one_it_does_not_know_sends_it_to_its_death()
    {
        var g = Ruined(20);
        var fleet = Frigates(g, 4);
        // Unknown: the dig starts, and the sentinels wake at the end.
        var hero = new HeroId(Faction.Klaed, HeroRole.Admiral);
        fleet.Heroes.Add(hero);
        Assert.True(Dig(g, K, fleet.Id).Ok);
        Run(g, 62);
        Assert.False(g.Fleets.ContainsKey(fleet.Id));
        Assert.Null(Orin(g).Site!.DugBy);
        var lost = Assert.Single(g.Events.OfType<DigLost>());
        Assert.Equal((Orin(g).Id, K, 20.0), (lost.PlanetId, lost.Side, lost.Guard));
        Expect.Less(lost.Power, 20);
        // What the faction met, it knows now: it need not probe it again.
        Assert.True(KnowsSite(g, K, Orin(g)));
        Assert.Equal(0, Mine(g).Weapon);
        // Known: the same fleet is refused up front, nothing lost.
        var again = Frigates(g, 4);
        var refusal = CanDig(g, K, again.Id);
        Assert.False(refusal.Ok);
        Assert.StartsWith("Puissance insuffisante", refusal.Reason);
        Assert.Null(again.Dig);
    }

    [Fact]
    public void The_resonance_lowers_the_guard_a_fifth_and_a_hurt_fleet_counts_for_less()
    {
        var g = Ruined(10);
        Assert.Equal(10, GuardFor(g, K, Orin(g)));
        Learn(g, AncientTech.Resonance);
        Assert.Equal(8, GuardFor(g, K, Orin(g)));
        Assert.Equal(10, GuardFor(g, N, Orin(g)));
        // 4 frigates are 8 points: enough for 8, not once they are hurt.
        var fleet = Frigates(g, 4);
        Assert.True(Probe(g, K, Orin(g).Id).Ok);
        Run(g, Ancients.Turn + 1);
        Assert.True(CanDig(g, K, fleet.Id).Ok);
        fleet.Condition = 0.5;
        Assert.False(CanDig(g, K, fleet.Id).Ok);
    }

    [Fact]
    public void Two_sides_dig_the_same_ruins_and_the_first_to_finish_takes_them()
    {
        var g = Ruined(8);
        Orin(g).Owner = null;
        var a = Frigates(g, 4);
        Run(g, 1);
        Assert.True(Dig(g, K, a.Id).Ok);
        Run(g, 30);
        // The other side starts later, truce between the two so that no battle opens on the planet.
        var b = Frigates(g, 4, N);
        g.Truces.Add(new Truce { A = K, B = N, Remaining = 1000, Lasting = true });
        Assert.True(Dig(g, N, b.Id).Ok);
        Run(g, 40);
        Assert.Equal(K, Orin(g).Site!.DugBy);
        Assert.Equal(1, Mine(g).Weapon);
        Assert.Null(b.Dig);
        var beaten = Assert.Single(g.Events.OfType<DigBeaten>());
        Assert.Equal((N, K), (beaten.Side, beaten.By));
        Assert.Equal(0, Mine(g, N).Weapon);
        Assert.True(g.Fleets.ContainsKey(b.Id));
    }

    [Fact]
    public void A_battle_on_the_planet_ends_the_dig_and_a_fleet_that_stops_loses_nothing()
    {
        var g = Ruined(8);
        var fleet = Frigates(g, 4);
        Assert.True(Dig(g, K, fleet.Id).Ok);
        Run(g, 20);
        Assert.True(StopDig(g, K, fleet.Id).Ok);
        Assert.Null(fleet.Dig);
        Assert.Equal("Pas en fouille", StopDig(g, K, fleet.Id).Reason);
        Assert.Equal(4, fleet.Ships.Of(ShipClass.Frigate));
        // Started again, then an enemy fleet comes in from Kaldra.
        Assert.True(Dig(g, K, fleet.Id).Ok);
        var raiders = Frigates(g, 3, N, Id("Kaldra"));
        Assert.True(SendFleet(g, raiders.Id, Orin(g).Id).Ok);
        for (var t = 0.0; t < 300 && g.Battles.Count == 0; t += Step) StepGalaxy(g);
        Assert.NotEmpty(g.Battles);
        Assert.Null(g.Fleets.GetValueOrDefault(fleet.Id)?.Dig);
        Assert.Null(Orin(g).Site!.DugBy);
    }

    [Fact]
    public void A_fleet_digs_only_docked_on_ruins_still_to_dig_in_no_formation_and_a_digging_fleet_is_not_idle_nor_trained()
    {
        var g = Ruined(8);
        var fleet = Frigates(g, 4, K, Id("Vesper"));
        Assert.Equal("Pas de ruines ici", CanDig(g, K, fleet.Id).Reason);
        Assert.Equal("Flotte indisponible", CanDig(g, N, fleet.Id).Reason);
        var there = Frigates(g, 4);
        Assert.Contains(there, IdleFleets(g, K));
        Assert.True(Dig(g, K, there.Id).Ok);
        Assert.DoesNotContain(there, IdleFleets(g, K));
        Assert.Equal("Déjà en fouille", CanDig(g, K, there.Id).Reason);
        // More ships joining it dig with it.
        AddShipsAt(g, K, Orin(g).Id, new ShipCounts { [ShipClass.Frigate] = 2 });
        Run(g, 1);
        Assert.Equal(6, there.Ships.Of(ShipClass.Frigate));
        Assert.NotNull(there.Dig);
        Assert.Single(FleetsAt(g, Orin(g).Id, K));
    }

    // The Institute and its studies.

    static Galaxy WithInstitute(int guard = 8)
    {
        var g = Ruined(guard);
        g.Planets[Id("Vesper")].Station = 2;
        return g;
    }

    [Fact]
    public void The_Institute_is_one_building_for_the_faction_on_a_station_of_level_two_where_the_galaxy_has_ruins()
    {
        var g = WithInstitute();
        var vesper = Id("Vesper");
        var build = GalaxyBuild.Of(GalaxyBuildKind.Institute);
        g.Planets[vesper].Station = 1;
        Assert.Equal("Station niveau 2 requise", CanBuild(g, K, vesper, build).Reason);
        g.Planets[vesper].Station = 2;
        var credits = g.Factions[K].Credits;
        Assert.True(EnqueueBuild(g, K, vesper, build).Ok);
        Assert.Equal(credits - Ancients.InstituteCost, g.Factions[K].Credits);
        Assert.Equal("Un seul Institut", CanBuild(g, K, vesper, build).Reason);
        Run(g, Ancients.InstituteTime + 1);
        Assert.Equal(1, g.Planets[vesper].Institute);
        Assert.Equal("Un seul Institut", CanBuild(g, K, vesper, build).Reason);
        Assert.True(HasInstitute(g, K));
        Assert.False(HasInstitute(g, N));
        // No ruins in the galaxy: nothing to study.
        var classic = Quiet();
        classic.Planets[Id("Vesper")].Station = 2;
        classic.Factions[K].Credits = 100000;
        Assert.Equal("Aucune ruine dans cette galaxie", CanBuild(classic, K, Id("Vesper"), build).Reason);
        Assert.Equal("Institut des antiques", BuildName(g.Planets[vesper], build));
    }

    [Fact]
    public void A_study_needs_an_Institute_its_fragments_its_credits_and_the_study_before_it_and_one_goes_at_a_time()
    {
        var g = WithInstitute();
        var a = Mine(g);
        Assert.Equal("Institut des antiques requis", CanStudy(g, K, AncientTech.Resonance).Reason);
        g.Planets[Id("Vesper")].Institute = 1;
        Assert.Equal("Fragments insuffisants", CanStudy(g, K, AncientTech.Resonance).Reason);
        a.Weapon = 1;
        Assert.Equal("Étude requise : Résonance", CanStudy(g, K, AncientTech.Cataclysm).Reason);
        g.Factions[K].Credits = Ancients.Defs[AncientTech.Resonance].Credits - 1;
        Assert.Equal("Crédits insuffisants", CanStudy(g, K, AncientTech.Resonance).Reason);
        g.Factions[K].Credits = 5000;
        Assert.True(Study(g, K, AncientTech.Resonance).Ok);
        Assert.Equal((0, 4000), (a.Weapon, g.Factions[K].Credits));
        // Paid, and the next one waits.
        a.Hull = 1;
        Assert.Equal("Une étude à la fois", CanStudy(g, K, AncientTech.Alloys).Reason);
        Run(g, 3 * Ancients.Turn - 1);
        Assert.Empty(a.Done);
        Run(g, 2);
        Assert.Equal([AncientTech.Resonance], a.Done);
        Assert.Null(a.Study);
        Assert.Equal("Déjà étudié", CanStudy(g, K, AncientTech.Resonance).Reason);
        Assert.Equal(AncientTech.Resonance, Assert.Single(g.Events.OfType<StudyDone>()).Tech);
        Assert.True(CanStudy(g, K, AncientTech.Alloys).Ok);
    }

    [Fact]
    public void A_study_stops_while_no_Institute_stands_and_goes_on_when_one_does()
    {
        var g = WithInstitute();
        g.Planets[Id("Vesper")].Institute = 1;
        Mine(g).Weapon = 1;
        Assert.True(Study(g, K, AncientTech.Resonance).Ok);
        Run(g, 20);
        g.Planets[Id("Vesper")].Institute = 0;
        var left = Mine(g).Study!.Remaining;
        Run(g, 100);
        Assert.Equal(left, Mine(g).Study!.Remaining);
        g.Planets[Id("Vesper")].Institute = 1;
        Run(g, 100);
        Assert.Null(Mine(g).Study);
        Assert.True(Mine(g).Has(AncientTech.Resonance));
    }

    [Fact]
    public void The_alloys_add_a_fifth_less_five_in_hundred_of_hull_to_the_ships_of_a_battle_and_the_stable_core_a_free_shield_level()
    {
        var g = WithInstitute();
        Assert.Equal(0, HullBonusOf(g, K));
        Learn(g, AncientTech.Alloys);
        Assert.Equal(0.15, HullBonusOf(g, K));
        // In a battle the ships come in with it.
        var fleet = Frigates(g, 2, K, Id("Vesper"));
        var side = new BattleSide { Side = K, Ships = fleet.Ships.Clone(), Research = g.Factions[K].Research, HullBonus = HullBonusOf(g, K) };
        var foe = new BattleSide { Side = N, Ships = new ShipCounts { [ShipClass.Frigate] = 1 }, Research = g.Factions[N].Research };
        var w = Battle.CreatePlanetBattle(side, foe, PlanetDefense.None, 1, false);
        var ship = w.Entities.First(e => e.Side == K && e.Kind == EntityKind.Ship);
        var plain = w.Entities.First(e => e.Side == N && e.Kind == EntityKind.Ship);
        Expect.Close(1.15 * Ships.Defs[ShipClass.Frigate].Hull * Factions.Trait(Faction.Klaed).Hull, ship.MaxHull, 6);
        Expect.Close(Ships.Defs[ShipClass.Frigate].Hull * Factions.Trait(Faction.Nairan).Hull, plain.MaxHull, 6);
        // A stable core: one level of shields, no more than the top.
        g.Planets[Id("Vesper")].Institute = 1;
        Mine(g).Core = 1;
        g.Factions[K].Credits = 100000;
        Assert.True(Study(g, K, AncientTech.StableCore).Ok);
        Run(g, 4 * Ancients.Turn + 1);
        Assert.Equal(1, g.Factions[K].Research[TechId.Shields]);
        Assert.Contains(g.Events.OfType<TechResearched>(), t => t.Side == K && t.Tech == TechId.Shields);
        // At the top level it gives nothing more.
        var h = WithInstitute();
        h.Planets[Id("Vesper")].Institute = 1;
        Learn(h, AncientTech.Alloys);
        Mine(h).Core = 1;
        h.Factions[K].Research[TechId.Shields] = Techs.Defs[TechId.Shields].MaxLevel;
        Assert.True(Study(h, K, AncientTech.StableCore).Ok);
        Run(h, 4 * Ancients.Turn + 1);
        Assert.Equal(Techs.Defs[TechId.Shields].MaxLevel, h.Factions[K].Research[TechId.Shields]);
        Assert.True(Mine(h).Has(AncientTech.StableCore));
    }

    // The weapons.

    /// <summary>Kla'ed with an Institute at Vesper and the Cataclysm studied; Nairan holds Kaldra (two lanes off) with defenses and a fleet.</summary>
    static Galaxy Armed()
    {
        var g = WithInstitute();
        g.Planets[Id("Vesper")].Institute = 1;
        Learn(g, AncientTech.Resonance, AncientTech.Cataclysm);
        var kaldra = g.Planets[Id("Kaldra")];
        kaldra.Owner = N;
        (kaldra.Station, kaldra.Platforms, kaldra.IonCannon, kaldra.RepairDock, kaldra.Mines) = (3, 4, 1, 1, 2);
        AddShipsAt(g, N, kaldra.Id, new ShipCounts { [ShipClass.Frigate] = 6, [ShipClass.Scout] = 3 });
        return g;
    }

    [Fact]
    public void The_Cataclysm_destroys_every_fleet_of_the_planet_and_takes_a_level_off_its_station_and_recharges_six_turns()
    {
        var g = Armed();
        var kaldra = g.Planets[Id("Kaldra")];
        Assert.True(Fire(g, K, AncientTech.Cataclysm, kaldra.Id).Ok);
        Assert.Empty(FleetsAt(g, kaldra.Id));
        Assert.Equal(2, kaldra.Station);
        // Platforms are not its target.
        Assert.Equal(4, kaldra.Platforms);
        var shot = Assert.Single(g.Events.OfType<AncientFired>());
        Assert.Equal((K, AncientTech.Cataclysm, Id("Vesper"), kaldra.Id), (shot.Side, shot.Weapon, shot.From, shot.Target));
        Assert.StartsWith("En charge", Fire(g, K, AncientTech.Cataclysm, kaldra.Id).Reason);
        Run(g, 6 * Ancients.Turn - 1);
        Assert.False(CanFire(g, K, AncientTech.Cataclysm, kaldra.Id).Ok);
        Run(g, 2);
        Assert.True(CanFire(g, K, AncientTech.Cataclysm, kaldra.Id).Ok);
    }

    [Fact]
    public void The_Cataclysm_spares_a_ghost_lurking_on_the_planet_it_strikes()
    {
        var g = Armed();
        var kaldra = g.Planets[Id("Kaldra")];
        // A planet of the Errants, with a Nairan ghost on it: not its own ground, and not found out, so out of the way of the beam.
        kaldra.Owner = Faction.Errant;
        foreach (var f in FleetsAt(g, kaldra.Id).ToList()) g.Fleets.Remove(f.Id);
        var ghost = AddShipsAt(g, N, kaldra.Id, new ShipCounts { [ShipClass.Stealth] = 2 })!;
        Assert.True(Lurking(g, ghost));
        Assert.True(Fire(g, K, AncientTech.Cataclysm, kaldra.Id).Ok);
        Assert.Contains(ghost, FleetsAt(g, kaldra.Id));
        // Found out, it is a fleet like another.
        ghost.Revealed = true;
        Mine(g).CataclysmCharge = 0;
        Assert.True(Fire(g, K, AncientTech.Cataclysm, kaldra.Id).Ok);
        Assert.Empty(FleetsAt(g, kaldra.Id));
    }

    [Fact]
    public void A_ghost_does_not_dig()
    {
        var g = Ruined();
        var ghost = AddShipsAt(g, K, Orin(g).Id, new ShipCounts { [ShipClass.Stealth] = 2 })!;
        Assert.Equal("Un détachement furtif ne fouille pas", CanDig(g, K, ghost.Id).Reason);
        Assert.Null(ghost.Dig);
    }

    [Fact]
    public void A_weapon_needs_its_study_an_enemy_planet_in_reach_of_the_Institute_and_no_truce_ally_or_battle()
    {
        var g = Armed();
        var kaldra = g.Planets[Id("Kaldra")];
        Mine(g).Done.Remove(AncientTech.Cataclysm);
        Assert.Equal("Arme non étudiée", CanFire(g, K, AncientTech.Cataclysm, kaldra.Id).Reason);
        Learn(g, AncientTech.Cataclysm);
        // Resonance is a study, not a weapon.
        Assert.Equal("Ordre invalide", CanFire(g, K, AncientTech.Resonance, kaldra.Id).Reason);
        // Out of reach: the Nairan capital, across the map.
        var capital = g.Planets[GalaxyMap.Capitals[1]];
        Assert.StartsWith("Hors de portée", CanFire(g, K, AncientTech.Cataclysm, capital.Id).Reason);
        // Not an enemy: an empty planet, one of ours, an ally's.
        Assert.Equal("Choisis une planète ennemie", CanFire(g, K, AncientTech.Cataclysm, Id("Orin")).Reason);
        Assert.Equal("Choisis une planète ennemie", CanFire(g, K, AncientTech.Cataclysm, Id("Vesper")).Reason);
        g.Truces.Add(new Truce { A = K, B = N, Remaining = 100 });
        Assert.Equal("Trêve en cours", CanFire(g, K, AncientTech.Cataclysm, kaldra.Id).Reason);
        g.Truces.Clear();
        // No Institute, no shot.
        g.Planets[Id("Vesper")].Institute = 0;
        Assert.Equal("Institut des antiques requis", CanFire(g, K, AncientTech.Cataclysm, kaldra.Id).Reason);
        g.Planets[Id("Vesper")].Institute = 1;
        // A battle over the planet: the fleets in it are the battle's.
        g.Battles.Add(new GalaxyBattle { Id = 99, PlanetId = kaldra.Id, Attacker = K, Defender = N, World = Worlds.CreateWorld(100, 100) });
        Assert.Equal("Combat en cours", CanFire(g, K, AncientTech.Cataclysm, kaldra.Id).Reason);
    }

    [Fact]
    public void A_shot_earns_mistrust_that_falls_a_turn_at_a_time_and_sinks_the_trust_of_every_AI_in_the_shooter()
    {
        var g = Armed();
        g.Factions[N].AI = new GalaxyAIState { Difficulty = Difficulty.Normal };
        var kaldra = g.Planets[Id("Kaldra")];
        var trust = TrustOf(g, N, K);
        Assert.True(Fire(g, K, AncientTech.Cataclysm, kaldra.Id).Ok);
        Assert.Equal(Ancients.CataclysmMistrust, MistrustOf(g, K));
        Assert.Equal(trust - Ancients.CataclysmMistrust * Ancients.TrustShare, TrustOf(g, N, K));
        Run(g, 3 * Ancients.Turn);
        Expect.Close(Ancients.CataclysmMistrust - 3, MistrustOf(g, K), 0);
        // Never beyond the top.
        Mine(g).Mistrust = 90;
        Mine(g).CataclysmCharge = 0;
        AddShipsAt(g, N, kaldra.Id, new ShipCounts { [ShipClass.Frigate] = 2 });
        Assert.True(Fire(g, K, AncientTech.Cataclysm, kaldra.Id).Ok);
        Assert.Equal(Ancients.MistrustMax, MistrustOf(g, K));
        // It is kept by the faction that shot, not by the others.
        Assert.Equal(0, MistrustOf(g, N));
    }

    [Fact]
    public void Past_sixty_of_mistrust_the_AIs_refuse_any_truce_or_peace_and_say_why()
    {
        var g = Quiet();
        g.Truces.Clear();
        g.Factions[N].AI = new GalaxyAIState { Difficulty = Difficulty.Normal };
        // Nairan, outweighed, would take a truce from Kla'ed.
        AddShipsAt(g, K, Id("Vesper"), new ShipCounts { [ShipClass.Dreadnought] = 6 });
        Assert.True(GalaxyAi.AnswerTruce(g, N, K).Ok);
        Mine(g).Mistrust = Ancients.Dreaded - 1;
        Assert.True(GalaxyAi.AnswerTruce(g, N, K).Ok);
        Mine(g).Mistrust = Ancients.Dreaded;
        var refused = GalaxyAi.AnswerTruce(g, N, K);
        Assert.False(refused.Ok);
        Assert.Equal(GalaxyAi.Reason(DealWhy.Dreaded), refused.Reason);
        Assert.False(GalaxyAi.AnswerDeal(g, N, K, DealKind.Peace, 0, false).Ok);
        // The truce it was refused, it takes once the mistrust has fallen.
        Mine(g).Mistrust = 40;
        Assert.True(GalaxyAi.AnswerTruce(g, N, K).Ok);
    }

    // The Sentinel.

    [Fact]
    public void The_Sentinel_is_a_unique_antique_hull_of_twenty_points_built_in_a_campaign_after_its_study_and_nowhere_else()
    {
        var def = Ships.Defs[ShipClass.Sentinel];
        Assert.True(def.Antique);
        Assert.Equal(1, def.Limit);
        Assert.Equal(20, Reserves.Points(ShipClass.Sentinel));
        Assert.Equal(Ancients.SentinelStation, def.MinStationLevel);
        Assert.False(Structures.Hirable(ShipClass.Sentinel));
        // Not in a battle's yards, even at the top station.
        var w = Worlds.CreateWorld(6000, 4000);
        Worlds.AddFaction(w, Faction.Klaed, 1_000_000);
        Worlds.SpawnStation(w, Faction.Klaed, 700, 2000, 4);
        Assert.Equal("Se construit en campagne, après son étude", Structures.CanBuildShip(w, Faction.Klaed, ShipClass.Sentinel).Reason);
        // In a campaign: its study first, then a station of level 4, then one only.
        var g = WithInstitute();
        var vesper = g.Planets[Id("Vesper")];
        vesper.Station = 4;
        var build = GalaxyBuild.Ship(ShipClass.Sentinel);
        Assert.Equal("Étude requise : Sentinelle ancienne", CanBuild(g, K, vesper.Id, build).Reason);
        Learn(g, AncientTech.SentinelPlans, AncientTech.SentinelShip);
        Assert.True(CanBuild(g, K, vesper.Id, build).Ok);
        vesper.Station = 3;
        Assert.Equal("Station niveau 4 requise", CanBuild(g, K, vesper.Id, build).Reason);
        vesper.Station = 4;
        g.Factions[K].Credits = 100000;
        Assert.True(EnqueueBuild(g, K, vesper.Id, build).Ok);
        Assert.Equal(Ships.Defs[ShipClass.Sentinel].LimitReason, CanBuild(g, K, vesper.Id, build).Reason);
        Assert.Equal(20, OrderWeight(build) / Grain);
    }

    [Fact]
    public void The_Sentinel_weighs_twenty_points_against_the_fleet_cap_and_refuses_what_would_pass_it()
    {
        var g = WithInstitute();
        var vesper = g.Planets[Id("Vesper")];
        vesper.Station = 4;
        Learn(g, AncientTech.SentinelPlans, AncientTech.SentinelShip);
        foreach (var f in FleetsAt(g, vesper.Id, K)) g.Fleets.Remove(f.Id);
        var cap = FleetCapPoints(g);
        // Ten points under the cap: the twenty of a Sentinel do not fit.
        AddShipsAt(g, K, vesper.Id, new ShipCounts { [ShipClass.Dreadnought] = (cap - 10) / 6, [ShipClass.Frigate] = (cap - 10) % 6 / 2 });
        Assert.Equal(cap - 10, FleetPoints(g, K));
        Assert.StartsWith("Plafond de flotte atteint", CanBuild(g, K, vesper.Id, GalaxyBuild.Ship(ShipClass.Sentinel)).Reason);
        foreach (var f in FleetsAt(g, vesper.Id, K)) g.Fleets.Remove(f.Id);
        // Built, it takes its twenty points like any hull.
        var before = FleetPoints(g, K);
        AddShipsAt(g, K, vesper.Id, new ShipCounts { [ShipClass.Sentinel] = 1 });
        Assert.Equal(before + 20, FleetPoints(g, K));
    }

    // Commands, the wire.

    [Fact]
    public void The_commands_apply_for_their_issuer_only_and_reject_forged_ones()
    {
        var g = WithInstitute();
        g.Planets[Id("Vesper")].Institute = 1;
        Mine(g).Weapon = 1;
        var orin = Orin(g).Id;
        Assert.True(Commands.Apply(g, K, new GalaxyCommand.ProbeRuins(orin)).Ok);
        Assert.False(Commands.Apply(g, K, new GalaxyCommand.ProbeRuins(5000)).Ok);
        Assert.False(Commands.Apply(g, K, new GalaxyCommand.ProbeRuins(-1)).Ok);
        var fleet = Frigates(g, 4);
        // Someone else's fleet is not the issuer's to send digging.
        Assert.False(Commands.Apply(g, N, new GalaxyCommand.DigRuins(fleet.Id)).Ok);
        Assert.Null(fleet.Dig);
        Assert.True(Commands.Apply(g, K, new GalaxyCommand.DigRuins(fleet.Id)).Ok);
        Assert.False(Commands.Apply(g, N, new GalaxyCommand.StopDigging(fleet.Id)).Ok);
        Assert.NotNull(fleet.Dig);
        Assert.True(Commands.Apply(g, K, new GalaxyCommand.StopDigging(fleet.Id)).Ok);
        Assert.False(Commands.Apply(g, K, new GalaxyCommand.DigRuins(9999)).Ok);
        // A study that is no study, a weapon that is no weapon, a target off the map.
        Assert.False(Commands.Apply(g, K, new GalaxyCommand.StudyAncient((AncientTech)200)).Ok);
        Assert.True(Commands.Apply(g, K, new GalaxyCommand.StudyAncient(AncientTech.Resonance)).Ok);
        Assert.False(Commands.Apply(g, K, new GalaxyCommand.FireAncient(AncientTech.Resonance, orin)).Ok);
        Assert.False(Commands.Apply(g, K, new GalaxyCommand.FireAncient(AncientTech.Cataclysm, 5000)).Ok);
        Assert.False(Commands.Apply(g, K, new GalaxyCommand.FireAncient((AncientTech)99, orin)).Ok);
        // A side that is no faction: nothing.
        Assert.False(Commands.Apply(g, (Faction)77, new GalaxyCommand.StudyAncient(AncientTech.Resonance)).Ok);
    }

    [Fact]
    public void The_commands_cross_the_wire_and_a_forged_or_cut_one_is_refused_as_it_is_read()
    {
        GalaxyCommand[] all =
        [
            new GalaxyCommand.ProbeRuins(7), new GalaxyCommand.DigRuins(12), new GalaxyCommand.StopDigging(3),
            new GalaxyCommand.StudyAncient(AncientTech.StableCore), new GalaxyCommand.FireAncient(AncientTech.Cataclysm, 21),
        ];
        foreach (var c in all)
        {
            using var ms = new MemoryStream();
            using (var w = new BinaryWriter(ms)) Commands.Write(w, c);
            Assert.Equal(c, Commands.ReadGalaxyCommand(new BinaryReader(new MemoryStream(ms.ToArray()))));
        }
        Assert.Equal(27, Commands.WireVersion);
        Assert.Throws<EndOfStreamException>(() => Commands.ReadGalaxyCommand(new BinaryReader(new MemoryStream([30]))));
        Assert.Throws<InvalidDataException>(() => Commands.ReadGalaxyCommand(new BinaryReader(new MemoryStream([33, 200]))));
        Assert.Throws<InvalidDataException>(() => Commands.ReadGalaxyCommand(new BinaryReader(new MemoryStream([34, 200, 1]))));
        // A planet number far past any galaxy.
        Assert.Throws<InvalidDataException>(() => Commands.ReadGalaxyCommand(new BinaryReader(new MemoryStream([30, 0xff, 0xff, 0xff, 0x7f]))));
        Assert.Equal(56, Net.Protocol.Version);
    }

    // Snapshots and saves.

    static Galaxy Campaign(out Side alice, out Side bob)
    {
        var l = Lobby.Create(LobbyMode.Campaign, 4);
        l.Size = MapSize.Small;
        l.SetKind(l.Seats[1], SeatKind.Human, 1001);
        var g = CreateGalaxy(l.Slots(), 4, l.Layout());
        (alice, bob) = (Lobby.SideOf(0), Lobby.SideOf(1));
        g.Player = alice;
        return g;
    }

    internal static Galaxy Replica(Galaxy g, Side viewer, out List<GalaxyEvent> events)
    {
        using var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms)) GalaxySnapshot.Write(g, viewer, w, null, null, default);
        var replica = new Galaxy();
        GalaxySnapshot.ReadChart(new BinaryReader(new MemoryStream(GalaxySnapshot.Chart(g))), replica);
        GalaxySnapshot.Read(new BinaryReader(new MemoryStream(ms.ToArray())), replica);
        events = replica.Events;
        return replica;
    }

    [Fact]
    public void A_snapshot_tells_each_side_what_it_knows_of_the_ruins_and_only_its_own_ancient_state_and_digs()
    {
        var g = Campaign(out var alice, out var bob);
        var ruins = g.Planets.Where(p => p.Site is not null).ToList();
        var (known, hidden, dug) = (ruins[0], ruins[1], ruins[2]);
        known.Site!.Guard = 17;
        known.Site.Kind = Fragment.Hull;
        g.Factions[alice].Credits = 100000;
        Assert.True(Probe(g, alice, known.Id).Ok);
        Run(g, 25);
        dug.Site!.DugBy = bob;
        dug.Site.Kind = Fragment.Core;
        var home = g.Planets.First(p => p.Owner == alice);
        home.Institute = 1;
        var a = Mine(g, alice);
        (a.Weapon, a.Hull, a.Core) = (3, 2, 1);
        a.Done.Add(AncientTech.Resonance);
        a.Study = new AncientStudy { Tech = AncientTech.Alloys, Remaining = 30, Total = 60 };
        a.CataclysmCharge = 44;
        Mine(g, bob).Mistrust = 33;
        // A fleet of Alice's digging on the planet she holds ruins on.
        var fleet = FleetsAt(g, home.Id, alice)[0];
        known.Owner = alice;
        fleet.At = known.Id;
        fleet.From = known.Id;
        fleet.Dig = new Digging { Remaining = 20, Total = 60 };
        var mine = Replica(g, alice, out _);
        Assert.Equal(PlanetSpecial.Ruins, mine.Planets[known.Id].Special);
        Assert.Equal((Fragment.Hull, 17), (mine.Planets[known.Id].Site!.Kind, mine.Planets[known.Id].Site!.Guard));
        Assert.True(KnowsSite(mine, alice, mine.Planets[known.Id]));
        // What she has not probed, she knows nothing of; what is dug, everyone knows.
        Assert.False(KnowsSite(mine, alice, mine.Planets[hidden.Id]));
        Assert.Equal((bob, Fragment.Core), (mine.Planets[dug.Id].Site!.DugBy, mine.Planets[dug.Id].Site!.Kind));
        Assert.Equal(1, mine.Planets[home.Id].Institute);
        var ma = mine.Factions[alice].Ancient;
        Assert.Equal((3, 2, 1), (ma.Weapon, ma.Hull, ma.Core));
        Assert.Equal([AncientTech.Resonance], ma.Done);
        Assert.Equal((AncientTech.Alloys, 30, 60), (ma.Study!.Tech, ma.Study.Remaining, ma.Study.Total));
        Assert.Equal(44, ma.CataclysmCharge);
        Assert.Equal(33, mine.Factions[bob].Ancient.Mistrust);
        Assert.Equal(20, mine.Fleets[fleet.Id].Dig!.Remaining);
        // Bob sees no fragment of Alice's, no study of hers, no dig of her fleet; but the ruins she probed stay hers to know.
        var theirs = Replica(g, bob, out _);
        Assert.Equal((0, 0, 0), (theirs.Factions[alice].Ancient.Weapon, theirs.Factions[alice].Ancient.Hull, theirs.Factions[alice].Ancient.Core));
        Assert.Null(theirs.Factions[alice].Ancient.Study);
        Assert.Null(theirs.Fleets.GetValueOrDefault(fleet.Id)?.Dig);
        Assert.False(KnowsSite(theirs, bob, theirs.Planets[known.Id]));
        Assert.Null(theirs.Planets[known.Id].Site!.DugBy);
    }

    [Fact]
    public void The_events_of_the_ancients_reach_those_who_may_hear_them()
    {
        var g = Campaign(out var alice, out var bob);
        var site = g.Planets.First(p => p.Site is not null);
        g.Events.Clear();
        g.Events.AddRange([
            new RuinsProbed(site.Id, alice), new RuinsProbed(site.Id, bob), new RuinsDug(site.Id, bob, Fragment.Weapon, 2),
            new DigLost(site.Id, alice, 6.5, 14), new DigBeaten(site.Id, bob, alice), new StudyDone(alice, AncientTech.Cataclysm),
            new AncientFired(alice, AncientTech.Cataclysm, site.Id, site.Id),
        ]);
        var told = Replica(g, alice, out var events);
        Assert.Equal(
            ["RuinsProbed", "RuinsDug", "DigLost", "StudyDone", "AncientFired"],
            events.Select(e => e.GetType().Name).ToList());
        Assert.Equal((bob, Fragment.Weapon, 2), (((RuinsDug)events[1]).Side, ((RuinsDug)events[1]).Kind, ((RuinsDug)events[1]).Gain));
        Assert.Equal((6.5, 14.0), (((DigLost)events[2]).Power, ((DigLost)events[2]).Guard));
        // Bob: his own probe, the dig everyone sees, what beat him, the shot; not Alice's loss nor her study.
        Replica(g, bob, out var theirs);
        Assert.Equal(["RuinsProbed", "RuinsDug", "DigBeaten", "AncientFired"], theirs.Select(e => e.GetType().Name).ToList());
        Assert.NotNull(told);
    }

    [Fact]
    public void A_replica_refuses_a_forged_site_or_ancient_state()
    {
        var g = Campaign(out var alice, out _);
        var bytes = new MemoryStream();
        using (var w = new BinaryWriter(bytes)) GalaxySnapshot.Write(g, alice, w, null, null, default);
        var data = bytes.ToArray();
        // Cut anywhere, it throws one of the two exceptions a reader allows, never anything else.
        for (var cut = 1; cut < data.Length; cut += 37)
        {
            var replica = new Galaxy();
            GalaxySnapshot.ReadChart(new BinaryReader(new MemoryStream(GalaxySnapshot.Chart(g))), replica);
            var ex = Record.Exception(() => GalaxySnapshot.Read(new BinaryReader(new MemoryStream(data[..cut])), replica));
            Assert.True(ex is EndOfStreamException or InvalidDataException, ex?.ToString());
        }
    }

    [Fact]
    public void A_save_with_the_Lance_of_the_First_Age_or_a_bundle_still_reads_and_gives_the_Lance_s_price_back()
    {
        var g = WithInstitute();
        var a = Mine(g);
        (a.Weapon, a.Hull, a.Core) = (1, 0, 0);
        a.Done.AddRange([AncientTech.Resonance, AncientTech.Cataclysm]);
        g.Factions[K].Credits = 500;
        g.Factions[N].Ancient.Study = new AncientStudy { Tech = AncientTech.Cataclysm, Remaining = 12, Total = 60 };
        g.Offers.Add(new DealOffer { From = N, To = K, Kind = DealKind.Help, Amount = 60, Remaining = 30 });
        g.Offers.Add(new DealOffer { From = N, To = K, Kind = DealKind.Trade, Remaining = 30 });
        g.Chronicle.Add(new DiploEntry { Kind = ChronicleKind.Refused, Deal = DealKind.Help, A = K, B = N });
        var credits = g.Factions[N].Credits;
        // As the versions that had them wrote them.
        var old = GalaxySave.Serialize(g, 1).Replace("\"cataclysm\"", "\"firstLance\"").Replace("\"help\"", "\"bundle\"");
        var back = GalaxySave.Deserialize(old)!;
        var b = back.Factions[K].Ancient;
        Assert.Equal([AncientTech.Resonance], b.Done);
        Assert.Equal((3, 0, 1, 3500), (b.Weapon, b.Hull, b.Core, back.Factions[K].Credits));
        Assert.Null(back.Factions[N].Ancient.Study);
        Assert.Equal((2, 1, credits + 3000), (back.Factions[N].Ancient.Weapon, back.Factions[N].Ancient.Core, back.Factions[N].Credits));
        Assert.Equal(DealKind.Trade, Assert.Single(back.Offers).Kind);
        Assert.Empty(back.Chronicle);
        // A forged one, its lists something else: refused, not a crash.
        Assert.Null(GalaxySave.Deserialize("{\"factions\":3,\"offers\":\"bundle\"}"));
        Assert.Null(GalaxySave.Deserialize("{\"factions\":[{\"ancient\":{\"done\":[\"firstLance\"],\"weapon\":\"x\"}}]}"));
    }

    [Fact]
    public void A_save_carries_the_ruins_the_Institute_the_studies_and_the_digs_and_clamps_a_forged_one()
    {
        var g = WithInstitute();
        g.Planets[Id("Vesper")].Institute = 1;
        var a = Mine(g);
        (a.Weapon, a.Hull, a.Core) = (4, 3, 2);
        a.Done.AddRange([AncientTech.Resonance, AncientTech.Cataclysm]);
        a.Study = new AncientStudy { Tech = AncientTech.Alloys, Remaining = 12, Total = 60 };
        a.Known.Add(Orin(g).Id);
        a.CataclysmCharge = 50;
        a.Mistrust = 41;
        var fleet = Frigates(g, 4);
        Assert.True(Dig(g, K, fleet.Id).Ok);
        Run(g, 10);
        var back = GalaxySave.Deserialize(GalaxySave.Serialize(g, 1))!;
        var b = back.Factions[K].Ancient;
        Assert.Equal((4, 3, 2), (b.Weapon, b.Hull, b.Core));
        Assert.Equal([AncientTech.Resonance, AncientTech.Cataclysm], b.Done);
        Assert.Equal((AncientTech.Alloys, a.Study!.Remaining), (b.Study!.Tech, b.Study.Remaining));
        Assert.Equal([Orin(g).Id], b.Known);
        Assert.Equal((a.CataclysmCharge, a.Mistrust), (b.CataclysmCharge, b.Mistrust));
        Expect.Close(41 - 10 / Ancients.Turn, b.Mistrust, 6);
        Assert.Equal(1, back.Planets[Id("Vesper")].Institute);
        Assert.Equal(8, back.Planets[Id("Orin")].Site!.Guard);
        Assert.NotNull(back.Fleets[fleet.Id].Dig);
        // And the dig goes on from there.
        Run(back, 60);
        Assert.Equal(K, back.Planets[Id("Orin")].Site!.DugBy);
        // Forged: huge counts, an unknown study, a ruin that is not, a planet off the map, a negative time.
        var text = GalaxySave.Serialize(g, 1).Replace("\"weapon\":4", "\"weapon\":9000000");
        text = System.Text.RegularExpressions.Regex.Replace(text, "\"mistrust\":[0-9.]+", "\"mistrust\":-5");
        var forged = GalaxySave.Deserialize(text)!;
        Assert.Equal(99, forged.Factions[K].Ancient.Weapon);
        Assert.Equal(0, forged.Factions[K].Ancient.Mistrust);
        Assert.Null(GalaxySave.Deserialize(GalaxySave.Serialize(g, 1).Replace("\"resonance\"", "\"nothing\"")));
        var far = GalaxySave.Serialize(g, 1).Replace("\"known\":[" + Orin(g).Id + "]", "\"known\":[99999,-3]");
        Assert.Empty(GalaxySave.Deserialize(far)!.Factions[K].Ancient.Known);
    }

    [Fact]
    public void A_save_from_before_the_ancients_reads_with_no_fragments_no_Institute_and_ruins_made_for_its_planets()
    {
        var g = Quiet();
        g.Planets[Id("Orin")].Special = PlanetSpecial.Ruins;
        var text = GalaxySave.Serialize(g, 1);
        // The saved ruins and the factions' ancient state, taken out as an older game would have written it.
        var doc = System.Text.Json.Nodes.JsonNode.Parse(text)!.AsObject();
        foreach (var p in doc["planets"]!.AsArray()) { p!.AsObject().Remove("site"); p.AsObject().Remove("institute"); }
        foreach (var f in doc["factions"]!.AsArray()) f!.AsObject().Remove("ancient");
        foreach (var f in doc["fleets"]!.AsArray()) f!.AsObject().Remove("dig");
        var back = GalaxySave.Deserialize(doc.ToJsonString())!;
        Assert.NotNull(back);
        Assert.All(back.Factions.Values, f => Assert.Equal((0, 0, 0, 0), (f.Ancient.Weapon, f.Ancient.Hull, f.Ancient.Core, f.Ancient.Done.Count)));
        Assert.All(back.Planets, p => Assert.Equal(0, p.Institute));
        // The ruins it had get a site, the same on every machine; no other planet does.
        var orin = back.Planets[Id("Orin")];
        Assert.NotNull(orin.Site);
        Assert.Null(orin.Site!.DugBy);
        Assert.Equal(orin.Site.Kind, GalaxySave.Deserialize(doc.ToJsonString())!.Planets[Id("Orin")].Site!.Kind);
        Assert.Single(back.Planets, p => p.Site is not null);
    }
}
