using SandboxShip.Sim.Data;
using Xunit;

namespace SandboxShip.Sim.Tests;

public class ExclusiveShipTests
{
    static readonly (ShipClass Cls, Faction Race)[] Exclusive =
    [
        (ShipClass.Rammer, Faction.Klaed), (ShipClass.Stealth, Faction.Nairan), (ShipClass.Jammer, Faction.Nairan), (ShipClass.Bulwark, Faction.Nautolan),
        (ShipClass.Interceptor, Faction.Vahri), (ShipClass.Brood, Faction.Xyrr),
    ];

    static World Battle(Faction race)
    {
        var w = Scenario.CreateSkirmish(new SkirmishOptions
        {
            Player = race, Enemies = [Factions.Founders.First(f => f != race)], EnemyAI = true, Seed = 5, Size = MapSize.Small, Credits = 500000,
        });
        Worlds.StationOf(w, race)!.Level = 3;
        return w;
    }

    [Fact]
    public void Only_six_classes_belong_to_a_race()
    {
        Assert.Equal(Exclusive.OrderBy(e => e.Cls), Ships.Defs.Values.Where(d => d.Race is not null).Select(d => (d.Id, d.Race!.Value)).OrderBy(e => e.Id));
    }

    [Fact]
    public void A_battle_yard_builds_only_its_race_and_hires_the_rest()
    {
        foreach (var race in Factions.Founders)
        {
            foreach (var (cls, owner) in Exclusive)
            {
                var w = Battle(race);
                Assert.Equal(race == owner, Commands.Apply(w, race, new Command.EnqueueShip(cls)).Ok);
                Assert.Equal(race == owner, Commands.Apply(w, race, new Command.SetLoop(cls, true)).Ok);
                Assert.True(Commands.Apply(w, race, new Command.SetLoop(cls, false)).Ok);
                Assert.True(Commands.Apply(w, race, new Command.HireShip(cls)).Ok);
                Assert.Equal(Ships.Defs[cls].Squad ?? 1, Reserves.Waiting(w, race, cls));
            }
        }
    }

    [Fact]
    public void A_campaign_yard_builds_only_its_race_and_hires_the_rest()
    {
        foreach (var race in Factions.Founders)
        {
            var g = Galaxies.CreateGalaxy(race, [Factions.Founders.First(f => f != race)], false, errants: false, incidents: false);
            var planet = g.Planets.First(p => p.Owner == (Side)race && p.Station > 0);
            planet.Station = 3;
            g.Factions[race].Credits = 500000;
            foreach (var (cls, owner) in Exclusive)
            {
                planet.Units.Clear();
                Assert.Equal(race == owner, Galaxies.CanLoop(g, race, planet.Id, cls).Ok);
                Assert.Equal(race == owner, Commands.Apply(g, race, new GalaxyCommand.EnqueueBuild(planet.Id, GalaxyBuild.Ship(cls))).Ok);
                Assert.True(Commands.Apply(g, race, new GalaxyCommand.HireShip(planet.Id, cls)).Ok);
            }
        }
    }

    [Fact]
    public void The_battle_ai_picks_no_ship_of_another_race()
    {
        foreach (var race in Factions.Founders)
        {
            var w = Battle(race);
            var f = w.Factions[race];
            f.AI = Worlds.NewAI();
            var picks = Enumerable.Range(0, 600).Select(_ => Ai.PickShip(w, f, Worlds.StationOf(w, race)!)).OfType<ShipClass>().ToHashSet();
            Assert.All(picks, c => Assert.True(Ships.Builds(race, c)));
            Assert.Contains(Exclusive.First(e => e.Race == race).Cls, picks);
        }
    }

    [Fact]
    public void A_station_preview_announces_only_what_the_race_builds()
    {
        foreach (var race in Factions.Founders)
        {
            var unlocks = LevelPreviews.StationAt(race, 1)!.Unlocks;
            foreach (var (cls, owner) in Exclusive) Assert.Equal(race == owner, unlocks.Contains(Ships.Defs[cls].Name));
        }
    }
}
