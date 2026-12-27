// More nomads (not in the web version): the third level of the option, a camp's raid, mercenaries for hire.
using SandboxShip.Sim.Data;
using SandboxShip.Sim.Net;
using Xunit;
using static SandboxShip.Sim.Galaxies;

namespace SandboxShip.Sim.Tests;

public class NomadsManyTests
{
    static Galaxy Made(int seed, NomadLevel level, int players = 2, bool incidents = true)
    {
        var slots = Enumerable.Range(0, players).Select(i => new Slot((Faction)i, (Faction)i)).ToList();
        var g = CreateGalaxy(slots, seed, GalaxyGen.GenerateLayout(seed, players), incidents: incidents, setup: new CampaignSetup(false, false, 0, Nomads: level));
        g.Player = (Faction)99;
        return g;
    }

    static List<Planet> Camps(Galaxy g) => g.Planets.Where(p => p.Camp).ToList();

    [Fact]
    public void Off_is_the_galaxy_of_the_version_before_and_only_Many_has_mercenaries()
    {
        foreach (var seed in new[] { 1, 2, 3, 4 })
        {
            var none = Made(seed, NomadLevel.Off);
            var plain = CreateGalaxy([new Slot(Faction.Klaed, Faction.Klaed), new Slot(Faction.Nairan, Faction.Nairan)], seed, GalaxyGen.GenerateLayout(seed, 2), setup: CampaignSetup.None);
            plain.Player = (Faction)99;
            Assert.Equal(GalaxySave.Serialize(plain, 0), GalaxySave.Serialize(none, 0));
            // Raids of the camps only where there are camps, mercenaries with Many alone.
            foreach (var level in new[] { NomadLevel.Off, NomadLevel.Few })
            {
                var g = Made(seed, level);
                var seen = new HashSet<(IncidentKind, int)>();
                for (var t = 0; t < 2400; t += 5)
                {
                    RunGalaxy(g, 5);
                    foreach (var i in g.Ongoing) seen.Add((i.Kind, i.Planet));
                    g.Events.Clear();
                }
                Assert.DoesNotContain(seen, s => s.Item1 == IncidentKind.Mercenaries);
                if (level == NomadLevel.Off) Assert.DoesNotContain(seen, s => s.Item1 == IncidentKind.WarBand && g.Planets[s.Item2].Camp);
            }
        }
        Assert.Equal(NomadLevel.Few, (NomadLevel)1);
        Assert.Equal(NomadLevel.Off, (NomadLevel)0);
    }

    [Fact]
    public void Many_places_a_second_camp_on_a_shortest_road_where_the_road_is_long_enough_and_never_fewer()
    {
        var more = 0;
        foreach (var seed in Enumerable.Range(1, 12))
        {
            var few = Camps(Made(seed, NomadLevel.Few));
            var many = Made(seed, NomadLevel.Many);
            var camps = Camps(many);
            Assert.True(camps.Count >= few.Count);
            Assert.True(camps.Count <= 2 * few.Count);
            Assert.Equal(few.Select(c => c.Id), camps.Select(c => c.Id).Where(few.Select(c => c.Id).Contains));
            more += camps.Count - few.Count;
            foreach (var c in camps)
            {
                Assert.Equal(Faction.Errant, c.Owner);
                Assert.Equal(3, many.Fleets.Values.Single(f => f.At == c.Id).Ships.Of(ShipClass.Frigate));
            }
        }
        Assert.True(more > 0, "aucun second camp sur douze galaxies");
    }

    /// <summary>Runs a Many galaxy, calling `look` each second, until it returns true or 80 minutes have passed.</summary>
    static bool Until(Galaxy g, Func<Galaxy, bool> look, int minutes = 80)
    {
        for (var t = 0; t < minutes * 60; t++)
        {
            RunGalaxy(g, 1);
            var found = look(g);
            g.Events.Clear();
            if (found) return true;
        }
        return false;
    }

    [Fact]
    public void A_camp_raid_is_announced_weaker_than_the_Errants_band_aimed_at_the_nearest_planet_and_alone()
    {
        var found = 0;
        foreach (var seed in Enumerable.Range(1, 8))
        {
            var g = Made(seed, NomadLevel.Many);
            var seen = new List<(double Time, int Camp, int Target)>();
            Until(g, x =>
            {
                foreach (var e in x.Events.OfType<IncidentStarted>().Where(e => e.Kind == IncidentKind.WarBand && x.Planets[e.Planet].Camp))
                {
                    var band = x.Ongoing.Single(i => i.Kind == IncidentKind.WarBand && i.Planet == e.Planet);
                    // Weaker than the Errants' own band of the same age (3 frigates and a cruiser at least).
                    Assert.True(Battle.CountShips(band.Ships) <= 4);
                    Assert.True(band.Ships.Of(ShipClass.Battlecruiser) <= 1);
                    // The nearest planet next to the camp that a galaxy faction holds.
                    var camp = x.Planets[e.Planet];
                    var nearest = Neighbours(x, camp.Id).Select(n => x.Planets[n]).Where(n => n.Owner is Side o && x.Factions.ContainsKey(o) && !Disturbed(x, n.Id))
                        .OrderBy(n => Math.Abs(n.X - camp.X) + Math.Abs(n.Y - camp.Y)).ThenBy(n => n.Id).First();
                    Assert.Equal(nearest.Id, e.Other);
                    // No other camp band on, announced or on its way.
                    Assert.Single(x.Ongoing, i => i.Kind == IncidentKind.WarBand && x.Planets[i.Planet].Camp);
                    Assert.DoesNotContain(x.Fleets.Values, f => f.Side == Faction.Errant && !(f.At is int at && x.Planets[at].Owner == Faction.Errant)
                        && !x.Ongoing.Exists(i => i.Kind == IncidentKind.Caravan && i.Fleet == f.Id)
                        && !x.Events.OfType<IncidentStarted>().Any(s => s.Kind == IncidentKind.WarBand && s.Planet == f.At && !x.Planets[s.Planet].Camp));
                    seen.Add((x.Time, e.Planet, e.Other));
                }
                return false;
            }, 60);
            found += seen.Count;
        }
        Assert.True(found > 0, "aucun raid de camp sur huit galaxies");
    }

    [Fact]
    public void A_camp_raid_pillages_the_planet_it_reaches_like_a_war_band()
    {
        var g = Made(2, NomadLevel.Many, incidents: false);
        var camp = Camps(g)[0];
        var target = Neighbours(g, camp.Id).Select(n => g.Planets[n]).FirstOrDefault(n => n.Owner is Side o && g.Factions.ContainsKey(o));
        if (target is null)
        {
            // Hand the camp a neighbour of a faction: a planet of Klaed's next door.
            target = g.Planets[Neighbours(g, camp.Id)[0]];
            target.Owner = Faction.Klaed;
        }
        target.Mines = 2;
        x_credits(g, target);
        target.Station = 0;
        target.Platforms = 0;
        foreach (var f in g.Fleets.Values.Where(f => f.At == target.Id).ToList()) g.Fleets.Remove(f.Id);
        g.Ongoing.Add(new Incident { Kind = IncidentKind.WarBand, Planet = camp.Id, Other = target.Id, Remaining = WarBandWarning, Ships = new ShipCounts { [ShipClass.Frigate] = 2 } });
        RunGalaxy(g, 120);
        Assert.Equal(2, target.Mines);
        Assert.True(Disturbed(g, target.Id));
        Assert.Equal(Faction.Errant, camp.Owner);
    }

    static void x_credits(Galaxy g, Planet target) => g.Factions[target.Owner!.Value].Credits = 1000;

    static (Galaxy G, Incident Company, Side Owner) WithCompany(int seed)
    {
        var g = Made(seed, NomadLevel.Many);
        Incident? company = null;
        Until(g, x => (company = x.Ongoing.Find(i => i.Kind == IncidentKind.Mercenaries)) is not null, 120);
        Assert.NotNull(company);
        return (g, company!, g.Planets[company!.Planet].Owner!.Value);
    }

    static (Galaxy G, Incident Company, Side Owner) AnyCompany()
    {
        foreach (var seed in Enumerable.Range(1, 8))
        {
            var g = Made(seed, NomadLevel.Many);
            Incident? company = null;
            Until(g, x => (company = x.Ongoing.Find(i => i.Kind == IncidentKind.Mercenaries)) is not null, 120);
            if (company is not null) return (g, company, g.Planets[company.Planet].Owner!.Value);
        }
        throw new Xunit.Sdk.XunitException("aucune compagnie sur huit galaxies");
    }

    [Fact]
    public void Mercenaries_camp_near_a_camp_for_a_while_and_only_one_company_at_a_time()
    {
        var (g, company, _) = AnyCompany();
        Assert.Single(g.Ongoing, i => i.Kind == IncidentKind.Mercenaries);
        Assert.True(Hops(g, Camps(g).Select(c => c.Id))[company.Planet] <= 2);
        Assert.True(Battle.CountShips(company.Ships) > 0);
        // Nobody hires: they go, and the event says so without a side.
        g.Factions.Values.ToList().ForEach(f => f.Credits = 0);
        g.Factions.Values.ToList().ForEach(f => f.AI = null);
        var at = company.Planet;
        for (var t = 0; t < 300 && g.Ongoing.Contains(company); t++)
        {
            RunGalaxy(g, 1);
            if (g.Events.OfType<IncidentEnded>().FirstOrDefault(e => e.Kind == IncidentKind.Mercenaries) is { } ended)
            {
                Assert.Equal(at, ended.Planet);
                Assert.Null(ended.Side);
            }
            g.Events.Clear();
        }
        Assert.DoesNotContain(g.Ongoing, i => i == company);
    }

    [Fact]
    public void Hiring_pays_the_price_and_the_ships_join_the_owner_at_once()
    {
        var (g, company, owner) = AnyCompany();
        var f = g.Factions[owner];
        f.Credits = 100000;
        var price = MercenaryPrice(g, owner, company.Ships);
        Assert.True(price > 0);
        var before = g.Fleets.Values.Where(x => x.At == company.Planet && x.Side == owner).Sum(x => Battle.CountShips(x.Ships));
        var r = Commands.Apply(g, owner, new GalaxyCommand.Hire(company.Planet));
        Assert.True(r.Ok, r.Reason);
        Assert.Equal(100000 - price, f.Credits);
        Assert.DoesNotContain(g.Ongoing, i => i.Kind == IncidentKind.Mercenaries);
        var after = g.Fleets.Values.Where(x => x.At == company.Planet && x.Side == owner).Sum(x => Battle.CountShips(x.Ships));
        Assert.Equal(before + Battle.CountShips(company.Ships), after);
        Assert.Contains(g.Events, e => e is IncidentEnded { Kind: IncidentKind.Mercenaries } ended && ended.Side == owner);
        // The second time there is nobody to hire.
        Assert.False(Commands.Apply(g, owner, new GalaxyCommand.Hire(company.Planet)).Ok);
    }

    [Fact]
    public void Hiring_is_refused_for_the_wrong_planet_the_wrong_side_the_poor_and_a_galaxy_without_them()
    {
        var (g, company, owner) = AnyCompany();
        var other = g.Factions.Keys.First(s => s != owner);
        g.Factions[owner].Credits = 100000;
        Assert.False(Commands.Apply(g, other, new GalaxyCommand.Hire(company.Planet)).Ok);
        Assert.False(Commands.Apply(g, new Side(99), new GalaxyCommand.Hire(company.Planet)).Ok);
        Assert.False(Commands.Apply(g, Faction.Errant, new GalaxyCommand.Hire(company.Planet)).Ok);
        foreach (var bad in new[] { -1, g.Planets.Count, 1 << 20 }) Assert.False(Commands.Apply(g, owner, new GalaxyCommand.Hire(bad)).Ok);
        var elsewhere = g.Planets.First(p => p.Id != company.Planet);
        Assert.False(Commands.Apply(g, owner, new GalaxyCommand.Hire(elsewhere.Id)).Ok);
        g.Factions[owner].Credits = MercenaryPrice(g, owner, company.Ships) - 1;
        var poor = Commands.Apply(g, owner, new GalaxyCommand.Hire(company.Planet));
        Assert.False(poor.Ok);
        Assert.Equal(g.Factions[owner].Credits, MercenaryPrice(g, owner, company.Ships) - 1);
        Assert.Contains(g.Ongoing, i => i.Kind == IncidentKind.Mercenaries);
    }

    [Fact]
    public void The_same_Many_galaxy_runs_the_same_way_twice_and_a_save_and_a_snapshot_keep_the_company()
    {
        var (g, company, _) = AnyCompany();
        var back = GalaxySave.Deserialize(GalaxySave.Serialize(g))!;
        Assert.Equal(NomadLevel.Many, back.Nomads);
        Assert.Equal(GalaxySave.Serialize(g, 0), GalaxySave.Serialize(back, 0));
        Assert.Contains(back.Ongoing, i => i.Kind == IncidentKind.Mercenaries && i.Planet == company.Planet && Battle.CountShips(i.Ships) == Battle.CountShips(company.Ships));
        RunGalaxy(g, 200);
        RunGalaxy(back, 200);
        Assert.Equal(GalaxySave.Serialize(g, 0), GalaxySave.Serialize(back, 0));

        using var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms)) GalaxySnapshot.Write(g, Faction.Klaed, w);
        var replica = new Galaxy();
        GalaxySnapshot.ReadChart(new BinaryReader(new MemoryStream(GalaxySnapshot.Chart(g))), replica);
        Assert.NotNull(GalaxySnapshot.Read(new BinaryReader(new MemoryStream(ms.ToArray())), replica));
        Assert.Equal(g.Ongoing.Select(i => (i.Kind, i.Planet, i.Other)), replica.Ongoing.Select(i => (i.Kind, i.Planet, i.Other)));
    }

    [Fact]
    public void A_save_from_before_the_levels_reads_Few_with_camps_and_Off_without()
    {
        foreach (var (level, expected) in new[] { (NomadLevel.Few, NomadLevel.Few), (NomadLevel.Off, NomadLevel.Off) })
        {
            var json = System.Text.Json.Nodes.JsonNode.Parse(GalaxySave.Serialize(Made(3, level)))!.AsObject();
            Assert.True(json.Remove("nomads"));
            var back = GalaxySave.Deserialize(json.ToJsonString())!;
            Assert.Equal(expected, back.Nomads);
            RunGalaxy(back, 60);
        }
        // A level that does not exist is read as none.
        var bad = System.Text.Json.Nodes.JsonNode.Parse(GalaxySave.Serialize(Made(3, NomadLevel.Off)))!.AsObject();
        bad["nomads"] = "beaucoup";
        Assert.Null(GalaxySave.Deserialize(bad.ToJsonString()));
    }

    [Fact]
    public void The_lobby_carries_the_level_and_refuses_one_that_does_not_exist()
    {
        var l = new Lobby();
        Assert.Equal(NomadLevel.Few, l.Nomads);
        Assert.True(LobbySettings.Of(l).Sane);
        Assert.False((LobbySettings.Of(l) with { Nomads = (NomadLevel)9 }).Sane);
        foreach (var level in Enum.GetValues<NomadLevel>())
        {
            var settings = LobbySettings.Of(l) with { Nomads = level };
            var back = (LobbyRequest.Settings)((Message.Ask)Protocol.Decode(Protocol.Encode(new Message.Ask(new LobbyRequest.Settings(settings))))).Request;
            Assert.Equal(level, back.Values.Nomads);
        }
    }
}
