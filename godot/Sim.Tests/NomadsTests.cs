// Nomads (not in the web version): Errant camps between the capitals and a caravan now and then.
using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.Galaxies;

namespace SandboxShip.Sim.Tests;

public class NomadsTests(Xunit.Abstractions.ITestOutputHelper output)
{
    static readonly CampaignSetup Nomadic = new(false, false, 0, Nomads: NomadLevel.Few);

    /// <summary>A generated galaxy with camps, watched from off the map: battles play on their own and it never ends.</summary>
    static Galaxy Camped(int seed, int players = 2, bool nomads = true, CampaignSetup? setup = null, bool incidents = true)
    {
        var slots = Enumerable.Range(0, players).Select(i => new Slot((Faction)i, (Faction)i)).ToList();
        var g = CreateGalaxy(slots, seed, GalaxyGen.GenerateLayout(seed, players), incidents: incidents, setup: setup ?? (nomads ? Nomadic : CampaignSetup.None));
        g.Player = (Faction)99;
        return g;
    }

    static List<Planet> Camps(Galaxy g) => g.Planets.Where(p => p.Camp).ToList();

    [Fact]
    public void Camps_stand_between_the_capitals_weak_and_the_same_for_the_same_seed()
    {
        foreach (var seed in new[] { 1, 2, 3, 4, 5, 6 })
        {
            var g = Camped(seed);
            var camps = Camps(g);
            Assert.NotEmpty(camps);
            var capitals = g.Planets.Where(p => p.Owner is Side o && g.Factions.ContainsKey(o)).Select(p => p.Id).ToList();
            var (a, b) = (Hops(g, [capitals[0]]), Hops(g, [capitals[1]]));
            foreach (var c in camps)
            {
                Assert.Equal(Faction.Errant, c.Owner);
                Assert.Equal(0, c.Station);
                Assert.Equal(1, c.Mines);
                // On a shortest route between the two capitals, about halfway.
                Assert.Equal(a[capitals[1]], a[c.Id] + b[c.Id]);
                Assert.InRange(a[c.Id] - b[c.Id], -1, 1);
                var guard = g.Fleets.Values.Single(f => f.At == c.Id);
                Assert.Equal(Faction.Errant, guard.Side);
                Assert.Equal(3, guard.Ships.Of(ShipClass.Frigate));
            }
            Assert.Equal(GalaxySave.Serialize(g, 0), GalaxySave.Serialize(Camped(seed), 0));
        }
    }

    [Fact]
    public void Three_players_each_get_a_camp_towards_their_nearest_rival_and_no_more_than_one_per_pair()
    {
        var g = Camped(7, 3);
        Assert.InRange(Camps(g).Count, 1, 3);
        Assert.Equal(Camps(g).Count, Camps(g).Select(c => c.Id).Distinct().Count());
    }

    [Fact]
    public void Without_nomads_the_galaxy_is_as_it_was_and_no_random_number_is_spent()
    {
        foreach (var seed in new[] { 1, 2, 3 })
        {
            var off = Camped(seed, nomads: false);
            Assert.Empty(Camps(off));
            var on = Camped(seed);
            Assert.Equal(off.Seed, on.Seed);
            // Only the camps' planets differ.
            foreach (var p in off.Planets) if (!on.Planets[p.Id].Camp) Assert.Equal(p.Owner, on.Planets[p.Id].Owner);
            // And never a caravan, whatever the events.
            foreach (var g in new[] { off, Camped(seed, setup: CampaignSetup.Of(10)) })
            {
                for (var t = 0; t < 2400; t += 10)
                {
                    RunGalaxy(g, 10);
                    Assert.DoesNotContain(g.Ongoing, i => i.Kind == IncidentKind.Caravan);
                }
            }
        }
    }

    [Fact]
    public void The_incident_stream_of_a_galaxy_without_camps_is_untouched()
    {
        // Same events, same times, as the galaxy made with the setup that has no nomads.
        static List<string> Run(Galaxy g)
        {
            var seen = new List<string>();
            for (var t = 0; t < 1500; t++)
            {
                RunGalaxy(g, 1);
                seen.AddRange(g.Events.OfType<IncidentStarted>().Select(e => $"{g.Time:0}:{e}"));
                g.Events.Clear();
            }
            return seen;
        }
        var a = Run(Camped(3, nomads: false));
        var b = Run(Camped(3, setup: new CampaignSetup(false, false, 0)));
        Assert.Equal(a, b);
    }

    [Fact]
    public void A_camp_can_be_taken_and_is_then_an_ordinary_planet()
    {
        var g = Camped(2, incidents: false);
        var camp = Camps(g)[0];
        var mine = g.Planets.First(p => p.Owner == Faction.Klaed);
        // A fleet next door to the camp, far past its guard.
        var from = Neighbours(g, camp.Id)[0];
        g.Planets[from].Owner = Faction.Klaed;
        AddShipsAt(g, Faction.Klaed, from, new ShipCounts { [ShipClass.Frigate] = 20, [ShipClass.Battlecruiser] = 6 });
        var fleet = g.Fleets.Values.First(f => f.At == from && f.Side == Faction.Klaed);
        Assert.True(SendFleet(g, fleet.Id, camp.Id).Ok);
        RunGalaxy(g, 600);
        Assert.Equal(Faction.Klaed, camp.Owner);
        Assert.False(camp.Camp);
        Assert.NotEqual(mine.Id, camp.Id);
        Assert.DoesNotContain(g.Fleets.Values, f => f.At == camp.Id && f.Side == Faction.Errant);
    }

    [Fact]
    public void A_camp_never_leaves_and_leaves_the_capitals_alone()
    {
        var g = Camped(4);
        var capitals = g.Planets.Where(p => p.Owner is Side o && g.Factions.ContainsKey(o)).Select(p => (p.Id, p.Owner)).ToList();
        var camps = Camps(g).Select(c => c.Id).ToList();
        for (var t = 0; t < 900; t++)
        {
            RunGalaxy(g, 1);
            g.Events.Clear();
            foreach (var c in camps) Assert.Equal(Faction.Errant, g.Planets[c].Owner);
            foreach (var (id, owner) in capitals) Assert.Equal(owner, g.Planets[id].Owner);
        }
    }

    [Fact]
    public void A_caravan_crosses_the_map_unarmed_and_ends_when_it_is_gone()
    {
        var g = Camped(2);
        var camp = Camps(g)[0];
        var site = g.Planets.First(p => p.Owner == Faction.Errant && !p.Camp);
        SendCaravan(g, camp.Id, site.Id);
        var caravan = Assert.Single(g.Ongoing, i => i.Kind == IncidentKind.Caravan);
        Assert.Equal((camp.Id, site.Id), (caravan.Planet, caravan.Other));
        var fleet = g.Fleets[caravan.Fleet];
        Assert.Equal(Faction.Errant, fleet.Side);
        Assert.Equal(4, fleet.Ships.Of(ShipClass.Support));
        Assert.Null(fleet.At);
        Assert.Contains(g.Events, e => e is IncidentStarted { Kind: IncidentKind.Caravan });
        var mines = g.Planets.Select(p => p.Mines).ToList();
        for (var t = 0; t < 900 && g.Ongoing.Contains(caravan); t++) RunGalaxy(g, 1);
        Assert.DoesNotContain(g.Ongoing, i => i.Kind == IncidentKind.Caravan);
        Assert.Contains(g.Events, e => e is IncidentEnded { Kind: IncidentKind.Caravan });
        Assert.DoesNotContain(g.Fleets.Keys, id => id == caravan.Fleet);
        // It pillages nothing: a caravan is no war band.
        Assert.DoesNotContain(g.Events, e => e is IncidentEnded { Kind: IncidentKind.WarBand });
    }

    [Fact]
    public void A_caravan_sunk_by_a_fleet_pays_its_ships_price()
    {
        var g = Camped(2, incidents: false);
        var camp = Camps(g)[0];
        var site = g.Planets.First(p => p.Owner == Faction.Errant && !p.Camp);
        SendCaravan(g, camp.Id, site.Id);
        var caravan = g.Ongoing.Single(i => i.Kind == IncidentKind.Caravan);
        var next = caravan.Planet == camp.Id ? g.Fleets[caravan.Fleet].To!.Value : camp.Id;
        // Klaed's fleet waits at the planet the caravan reaches first (or the camp, if it is already gone).
        g.Planets[next].Owner = Faction.Klaed;
        AddShipsAt(g, Faction.Klaed, next, new ShipCounts { [ShipClass.Frigate] = 20 });
        var credits = g.Factions[Faction.Klaed].Credits;
        RunGalaxy(g, 300);
        Assert.DoesNotContain(g.Ongoing, i => i.Kind == IncidentKind.Caravan);
        Assert.True(g.Factions[Faction.Klaed].Credits > credits);
    }

    [Fact]
    public void Caravans_come_up_among_the_events_of_a_galaxy_with_camps_and_the_same_way_twice()
    {
        List<string> Run(int seed)
        {
            var g = Camped(seed);
            var seen = new List<string>();
            for (var t = 0; t < 3000; t++)
            {
                RunGalaxy(g, 1);
                seen.AddRange(g.Events.OfType<IncidentStarted>().Where(e => e.Kind == IncidentKind.Caravan).Select(e => $"{g.Time:0}:{e}"));
                g.Events.Clear();
            }
            return seen;
        }
        var all = new[] { 1, 2, 3, 4, 5 }.Select(Run).ToList();
        Assert.Contains(all, r => r.Count > 0);
        Assert.Equal(all[0], Run(1));
    }

    [Fact]
    public void Camps_and_caravans_survive_a_save_and_a_snapshot()
    {
        var g = Camped(2);
        var camp = Camps(g)[0];
        var site = g.Planets.First(p => p.Owner == Faction.Errant && !p.Camp);
        SendCaravan(g, camp.Id, site.Id);
        RunGalaxy(g, 20);
        var back = GalaxySave.Deserialize(GalaxySave.Serialize(g))!;
        Assert.Equal(GalaxySave.Serialize(g, 0), GalaxySave.Serialize(back, 0));
        Assert.Equal(Camps(g).Select(c => c.Id), Camps(back).Select(c => c.Id));
        Assert.Equal(g.Ongoing.Select(i => (i.Kind, i.Fleet)), back.Ongoing.Select(i => (i.Kind, i.Fleet)));

        var viewer = Faction.Klaed;
        using var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms)) GalaxySnapshot.Write(g, viewer, w);
        var replica = new Galaxy();
        GalaxySnapshot.ReadChart(new BinaryReader(new MemoryStream(GalaxySnapshot.Chart(g))), replica);
        Assert.NotNull(GalaxySnapshot.Read(new BinaryReader(new MemoryStream(ms.ToArray())), replica));
        Assert.Equal(Camps(g).Select(c => c.Id), Camps(replica).Select(c => c.Id));
        Assert.Equal(g.Ongoing.Select(i => (i.Kind, i.Fleet, i.Planet, i.Other)), replica.Ongoing.Select(i => (i.Kind, i.Fleet, i.Planet, i.Other)));
    }

    [Fact]
    public void An_older_save_has_no_camps_and_loads()
    {
        var g = Camped(3, nomads: false);
        var json = System.Text.Json.Nodes.JsonNode.Parse(GalaxySave.Serialize(g))!.ToJsonString();
        Assert.DoesNotContain("\"camp\":true", json);
        var back = GalaxySave.Deserialize(json)!;
        Assert.Empty(Camps(back));
        RunGalaxy(back, 60);
    }

    /// <summary>NOMADS_PERF=1: the cost of a galaxy step with no nomads, few and many, AI galaxies of three players, 20 minutes each.</summary>
    [Fact]
    public void Measures_the_cost_of_a_galaxy_step()
    {
        if (Environment.GetEnvironmentVariable("NOMADS_PERF") is null) return;
        foreach (var nomads in new[] { NomadLevel.Off, NomadLevel.Few, NomadLevel.Many, NomadLevel.Off, NomadLevel.Few, NomadLevel.Many })
        {
            var steps = new List<double>();
            foreach (var seed in new[] { 1, 2, 3, 4 })
            {
                var g = CreateGalaxy(Faction.Klaed, [Faction.Nairan, Faction.Nautolan], true, seed, GalaxyGen.GenerateLayout(seed, 3, MapSize.Medium),
                    setup: new CampaignSetup(false, false, 0, Nomads: nomads));
                g.Player = (Faction)99;
                g.Factions[Faction.Klaed].AI = new GalaxyAIState { Difficulty = Difficulty.Normal };
                for (var i = 0; i < 12000 && g.Winner is null; i++)
                {
                    var t = System.Diagnostics.Stopwatch.GetTimestamp();
                    StepGalaxy(g);
                    steps.Add(System.Diagnostics.Stopwatch.GetElapsedTime(t).TotalMilliseconds);
                    g.Events.Clear();
                }
            }
            var sorted = steps.Order().ToList();
            output.WriteLine($"nomades {nomads} : {steps.Count} pas, moyenne {steps.Average():0.000} ms, médiane {sorted[sorted.Count / 2]:0.000}, 99e centile {sorted[sorted.Count * 99 / 100]:0.00}");
        }
    }
}
