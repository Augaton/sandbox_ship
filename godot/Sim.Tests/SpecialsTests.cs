// Planet specials not in the web version: nebulae, relays and ancient ruins (the dig is in AncientsTests). Generated galaxies
// get them on top of the web version's layout, which stays as the fixtures expect it.
using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.Galaxies;
using static SandboxShip.Sim.Tests.SupplyTests;

namespace SandboxShip.Sim.Tests;

public class SpecialsTests
{
    static readonly PlanetSpecial[] New = [PlanetSpecial.Nebula, PlanetSpecial.Relay, PlanetSpecial.Ruins];

    [Fact]
    public void Generated_galaxies_get_new_specials_apart_from_the_web_layout_and_the_classic_map_none()
    {
        foreach (var seed in new[] { 1, 2, 21, 42, 99 })
        {
            foreach (var size in new[] { MapSize.Small, MapSize.Medium, MapSize.Large })
            {
                var layout = GalaxyGen.GenerateLayout(seed, 2, size);
                // The layout itself keeps the web version's draws: only the four old kinds.
                Assert.DoesNotContain(layout.Planets, p => p.Special is PlanetSpecial s && New.Contains(s));
                var g = CreateGalaxy(Faction.Klaed, [Faction.Nairan], true, seed, layout);
                var added = g.Planets.Where(p => p.Special is PlanetSpecial s && New.Contains(s)).ToList();
                // A fifth of the planets drawn among three kinds, and the ruins the galaxy needs on top (Ancients.SiteCount).
                Expect.GreaterOrEqual(added.Count, Math.Max(2, g.Planets.Count / 5));
                Expect.GreaterOrEqual(added.Count(p => p.Special == PlanetSpecial.Ruins), Ancients.SiteCount(g.Planets.Count));
                foreach (var p in added)
                {
                    Assert.Null(layout.Planets[p.Id].Special);
                    Assert.DoesNotContain(p.Id, layout.Capitals);
                }
                // Every old special is where the layout put it.
                foreach (var p in g.Planets.Where(p => !added.Contains(p))) Assert.Equal(layout.Planets[p.Id].Special, p.Special);
                // The same seed gives the same ones.
                var again = CreateGalaxy(Faction.Klaed, [Faction.Nairan], true, seed, GalaxyGen.GenerateLayout(seed, 2, size));
                Assert.Equal(g.Planets.Select(p => p.Special), again.Planets.Select(p => p.Special));
            }
        }
        Assert.DoesNotContain(CreateGalaxy(Faction.Klaed, [Faction.Nairan]).Planets, p => p.Special is PlanetSpecial s && New.Contains(s));
        // Each new kind as often as the others: in turn, from a random one.
        var drawn = new[] { 1, 2, 21, 42, 99 }.SelectMany(seed => CreateGalaxy(Faction.Klaed, [Faction.Nairan], true, seed, GalaxyGen.GenerateLayout(seed, 2, MapSize.Large)).Planets)
            .Where(p => p.Special is PlanetSpecial s && New.Contains(s)).GroupBy(p => p.Special!.Value).ToDictionary(x => x.Key, x => x.Count());
        Assert.Equal(New.Length, drawn.Count);
        // The ruins come on top of the draw (the sites of the ancients), so the three kinds are not even any more: nebulae and relays are.
        Assert.True(Math.Abs(drawn[PlanetSpecial.Nebula] - drawn[PlanetSpecial.Relay]) <= 5, string.Join(", ", drawn));
    }

    [Fact]
    public void A_nebula_hides_the_fleets_docked_in_it_from_their_enemies()
    {
        var g = Quiet();
        var orin = g.Planets[Id("Orin")];
        orin.Special = PlanetSpecial.Nebula;
        // Orin is next to the Kla'ed capital: in sight.
        var hidden = AddShipsAt(g, Faction.Nairan, orin.Id, new ShipCounts { [ShipClass.Frigate] = 3 })!;
        Assert.Contains(orin.Id, VisiblePlanets(g, Faction.Klaed));
        Assert.False(FleetVisible(g, Faction.Klaed, hidden));
        Assert.True(FleetVisible(g, Faction.Nairan, hidden));
        // Once it leaves, it shows.
        Assert.True(SendFleet(g, hidden.Id, Id("Vesper")).Ok);
        Assert.True(FleetVisible(g, Faction.Klaed, hidden));
        // The Errants are known to all, nebula or not.
        var guard = AddShipsAt(g, Faction.Errant, orin.Id, new ShipCounts { [ShipClass.Frigate] = 1 })!;
        Assert.True(FleetVisible(g, Faction.Klaed, guard));
    }

    [Fact]
    public void A_relay_speeds_its_owner_s_fleets_on_the_lane_they_leave_it_by()
    {
        var g = Quiet();
        var orin = g.Planets[Id("Orin")];
        orin.Special = PlanetSpecial.Relay;
        orin.Owner = Faction.Klaed;
        var ships = new ShipCounts { [ShipClass.Frigate] = 1 };
        var own = AddShipsAt(g, Faction.Klaed, orin.Id, ships)!;
        var other = AddShipsAt(g, Faction.Nairan, Id("Maru"), ships)!;
        // Kla'ed leaves the relay; Nairan, the same ship, leaves a planet without one.
        Assert.True(SendFleet(g, own.Id, Id("Sorel")).Ok);
        Assert.True(SendFleet(g, other.Id, Id("Thessa")).Ok);
        StepGalaxy(g);
        var speed = FleetSpeed(ships) * Step;
        Expect.Close(speed * RelaySpeed / Worlds.Dist(orin, g.Planets[Id("Sorel")]), own.Progress, 9);
        Expect.Close(speed / Worlds.Dist(g.Planets[Id("Maru")], g.Planets[Id("Thessa")]), other.Progress, 9);
        // Someone else's relay does nothing for a fleet.
        orin.Owner = Faction.Nairan;
        Assert.Equal(1, LaneSpeed(g, own));
    }

    [Theory]
    [InlineData(Faction.Klaed, 1)]
    [InlineData(Faction.Orghast, 0.95)]
    [InlineData(Faction.Vahri, 1.15)]
    public void A_fleet_crosses_the_galaxy_at_its_race_s_pace(Faction race, double pace)
    {
        var g = CreateGalaxy(race, [Faction.Nairan], false, errants: false, incidents: false);
        var home = g.Planets.First(p => p.Owner == race && p.Special != PlanetSpecial.Relay);
        var fleet = new Fleet { Side = race, From = home.Id, To = Neighbours(g, home.Id).First() };
        Expect.Close(pace, LaneSpeed(g, fleet), 6);
    }
}
