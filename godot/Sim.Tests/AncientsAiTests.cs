// The campaign AI and the ancient researches (GalaxyAiAncients.cs): it probes the ruins near its planets, digs them with a fleet that
// clearly outweighs the guard, builds an Institute once it has dug something, studies by its personality (never the Cataclysm),
// and fires the Lance of the First Age only at a camp it fights, within reach, with a fleet of its own near, and once per charge.
using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.Galaxies;
using static SandboxShip.Sim.Tests.SupplyTests;

namespace SandboxShip.Sim.Tests;

public class AncientsAiTests
{
    static readonly Side K = Faction.Klaed, N = Faction.Nairan;

    /// <summary>The classic galaxy, quiet and at war, Kla'ed an AI of this personality at Vesper with credits; Orin next door holds ruins.</summary>
    static Galaxy Ruined(Personality personality = Personality.Balanced, Difficulty difficulty = Difficulty.Normal, int guard = 8)
    {
        var g = Quiet();
        g.Truces.Clear();
        g.Factions[K].Credits = 1_000_000;
        g.Factions[K].AI = new GalaxyAIState { Difficulty = difficulty, Personality = personality };
        var orin = g.Planets[Id("Orin")];
        orin.Special = PlanetSpecial.Ruins;
        orin.Site = new AncientSite { Kind = Fragment.Weapon, Guard = guard };
        return g;
    }

    static Planet Orin(Galaxy g) => g.Planets[Id("Orin")];

    static Planet Vesper(Galaxy g) => g.Planets[Id("Vesper")];

    static AncientState Mine(Galaxy g) => g.Factions[K].Ancient;

    static void Think(Galaxy g) => GalaxyAi.Antiquities(g, K, g.Factions[K].AI!);

    static Fleet Frigates(Galaxy g, int n, int at, Side? side = null) => AddShipsAt(g, side ?? K, at, new ShipCounts { [ShipClass.Frigate] = n })!;

    [Fact]
    public void The_AI_probes_the_ruin_near_its_planets_once_and_the_easy_AI_plays_none_of_it()
    {
        var g = Ruined();
        Think(g);
        Assert.Equal(Orin(g).Id, Assert.Single(Mine(g).Probes).Planet);
        // One probe at a time: nothing more while it is on its way.
        Think(g);
        Assert.Single(Mine(g).Probes);
        var easy = Ruined(difficulty: Difficulty.Easy);
        Think(easy);
        Assert.Empty(Mine(easy).Probes);
        // A poor treasury waits.
        var poor = Ruined();
        poor.Factions[K].Credits = Ancients.ProbeCost * 2;
        Think(poor);
        Assert.Empty(Mine(poor).Probes);
    }

    [Fact]
    public void The_AI_builds_an_Institute_once_it_has_dug_something_and_can_pay_it_and_not_before()
    {
        var g = Ruined();
        Think(g);
        Assert.DoesNotContain(Vesper(g).Buildings, b => b.Kind == GalaxyBuildKind.Institute);
        Mine(g).Add(Fragment.Weapon, 2);
        Vesper(g).Station = Ancients.InstituteStation;
        g.Factions[K].Credits = Ancients.InstituteCost * 1.4;
        Think(g);
        Assert.DoesNotContain(Vesper(g).Buildings, b => b.Kind == GalaxyBuildKind.Institute);
        g.Factions[K].Credits = 1_000_000;
        Think(g);
        Assert.Contains(g.Planets.Where(p => p.Owner == K).SelectMany(p => p.Buildings), b => b.Kind == GalaxyBuildKind.Institute);
    }

    [Fact]
    public void Each_personality_studies_in_its_own_order_and_none_studies_the_Cataclysm()
    {
        Galaxy WithInstitute(Personality personality)
        {
            var g = Ruined(personality);
            Vesper(g).Institute = 1;
            Mine(g).Add(Fragment.Weapon, 10);
            Mine(g).Add(Fragment.Hull, 10);
            Mine(g).Add(Fragment.Core, 10);
            return g;
        }
        var fighter = WithInstitute(Personality.Aggressive);
        Think(fighter);
        Assert.Equal(AncientTech.Resonance, Mine(fighter).Study!.Tech);
        var shielded = WithInstitute(Personality.Defensive);
        Think(shielded);
        Assert.Equal(AncientTech.Alloys, Mine(shielded).Study!.Tech);
        // One at a time.
        Think(shielded);
        Assert.Equal(AncientTech.Alloys, Mine(shielded).Study!.Tech);
        // Everything but the Cataclysm studied, with all the fragments it takes: it stays unstudied.
        var done = WithInstitute(Personality.Aggressive);
        foreach (var t in Ancients.All.Where(t => t != AncientTech.Cataclysm)) Mine(done).Done.Add(t);
        Think(done);
        Assert.Null(Mine(done).Study);
    }

    [Fact]
    public void The_AI_pays_a_study_only_with_a_reserve_left()
    {
        var g = Ruined(Personality.Aggressive);
        Vesper(g).Institute = 1;
        Mine(g).Add(Fragment.Weapon, 5);
        g.Factions[K].Credits = Ancients.Defs[AncientTech.Resonance].Credits * 1.5;
        Think(g);
        Assert.Null(Mine(g).Study);
        g.Factions[K].Credits += 1000;
        Think(g);
        Assert.NotNull(Mine(g).Study);
    }

    [Fact]
    public void The_AI_builds_the_Sentinel_once_it_has_studied_it_and_can_pay_it()
    {
        var g = Ruined();
        g.Planets[Id("Vesper")].Station = 3;
        Mine(g).Done.AddRange([AncientTech.SentinelPlans, AncientTech.SentinelShip]);
        g.Factions[K].Credits = Ships.Defs[ShipClass.Sentinel].Cost - 1;
        Think(g);
        Assert.DoesNotContain(Vesper(g).Units, u => u.Cls == ShipClass.Sentinel);
        g.Factions[K].Credits = 1_000_000;
        Think(g);
        Assert.Contains(g.Planets.Where(p => p.Owner == K).SelectMany(p => p.Units), u => u.Cls == ShipClass.Sentinel);
    }

    // The digs.

    [Fact]
    public void A_fleet_that_outweighs_a_known_guard_by_a_fifth_digs_where_it_stands_and_a_weaker_one_does_not()
    {
        var g = Ruined(guard: 8);
        Orin(g).Owner = K;
        Mine(g).Known.Add(Orin(g).Id);
        var weak = Frigates(g, 4, Orin(g).Id);
        GalaxyAi.UpdateGalaxyAI(g, 3);
        Assert.Null(weak.Dig);
        // Frigates are two points each: ten of them are twenty against a guard of eight.
        Frigates(g, 8, Orin(g).Id);
        GalaxyAi.UpdateGalaxyAI(g, 3);
        Assert.NotNull(FleetsAt(g, Orin(g).Id, K).Single().Dig);
    }

    [Fact]
    public void A_fleet_never_digs_a_guard_it_does_not_know_and_the_easy_AI_does_not_dig()
    {
        var g = Ruined(guard: 8);
        Orin(g).Owner = K;
        Frigates(g, 20, Orin(g).Id);
        GalaxyAi.UpdateGalaxyAI(g, 3);
        Assert.Null(FleetsAt(g, Orin(g).Id, K).Single().Dig);
        var easy = Ruined(difficulty: Difficulty.Easy, guard: 8);
        Orin(easy).Owner = K;
        Mine(easy).Known.Add(Orin(easy).Id);
        Frigates(easy, 20, Orin(easy).Id);
        GalaxyAi.UpdateGalaxyAI(easy, 3);
        Assert.Null(FleetsAt(easy, Orin(easy).Id, K).Single().Dig);
    }

    [Fact]
    public void A_digging_fleet_comes_back_whole_when_enemies_come_near()
    {
        var g = Ruined(guard: 8);
        Orin(g).Owner = K;
        Mine(g).Known.Add(Orin(g).Id);
        var fleet = Frigates(g, 12, Orin(g).Id);
        GalaxyAi.UpdateGalaxyAI(g, 3);
        Assert.NotNull(fleet.Dig);
        // A strong Nairan fleet next door, seen from the planet: the dig is given up.
        Frigates(g, 40, Id("Kaldra"), N);
        g.Factions[K].AI!.Timer = 0;
        GalaxyAi.UpdateGalaxyAI(g, 3);
        Assert.Null(FleetsAt(g, Orin(g).Id, K).Single().Dig);
    }

    [Fact]
    public void An_idle_fleet_goes_to_dig_the_known_ruin_of_its_own_planet_within_two_lanes()
    {
        var g = Ruined(guard: 8);
        Orin(g).Owner = K;
        Mine(g).Known.Add(Orin(g).Id);
        var fleet = Frigates(g, 12, Vesper(g).Id);
        GalaxyAi.UpdateGalaxyAI(g, 3);
        Assert.Equal((int?)Orin(g).Id, fleet.To);
    }

    // The Lance.

    /// <summary>Kla'ed holds the Lance of the First Age at an Institute on Vesper, a frigate fleet there, and Nairan holds Orin with a fleet.</summary>
    static Galaxy Armed()
    {
        var g = Ruined();
        Vesper(g).Institute = 1;
        Mine(g).Done.AddRange([AncientTech.Resonance, AncientTech.FirstLance]);
        Orin(g).Owner = N;
        Frigates(g, 6, Orin(g).Id, N);
        Frigates(g, 3, Vesper(g).Id);
        return g;
    }

    [Fact]
    public void The_AI_fires_the_Lance_at_a_camp_it_fights_within_reach_with_a_fleet_near_and_only_once_per_charge()
    {
        var g = Armed();
        Think(g);
        Assert.True(Mine(g).LanceCharge > 0);
        Assert.Single(g.Events.OfType<AncientFired>());
        Assert.Equal(Ancients.LanceMistrust, Mine(g).Mistrust);
        // The weapon is charging: no second shot, however often it thinks.
        for (var i = 0; i < 5; i++) Think(g);
        Assert.Single(g.Events.OfType<AncientFired>());
    }

    [Fact]
    public void The_AI_does_not_fire_at_a_truce_partner_with_no_fleet_near_with_a_high_mistrust_or_without_the_weapon()
    {
        var truce = Armed();
        truce.Truces.Add(new Truce { A = K, B = N, Remaining = 600 });
        Think(truce);
        Assert.Empty(truce.Events.OfType<AncientFired>());
        var alone = Armed();
        foreach (var f in FleetsAt(alone, Vesper(alone).Id, K).ToList()) alone.Fleets.Remove(f.Id);
        Think(alone);
        Assert.Empty(alone.Events.OfType<AncientFired>());
        var feared = Armed();
        Mine(feared).Mistrust = Ancients.Dreaded - 15;
        Think(feared);
        Assert.Empty(feared.Events.OfType<AncientFired>());
        var unarmed = Armed();
        Mine(unarmed).Done.Remove(AncientTech.FirstLance);
        Think(unarmed);
        Assert.Empty(unarmed.Events.OfType<AncientFired>());
    }
}
