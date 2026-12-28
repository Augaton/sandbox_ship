using SandboxShip.Sim.Data;
using Xunit;

namespace SandboxShip.Sim.Tests;

public class NewcomersTests
{
    static readonly Faction[] Newcomers = [Faction.Orghast, Faction.Vahri, Faction.Aelith, Faction.Xyrr, Faction.Mekhane];
    static readonly Side Me = Lobby.SideOf(0), Foe = Lobby.SideOf(1);

    public static TheoryData<Faction> Races => [.. Newcomers];

    static World Battle(Faction race, Faction foe = Faction.Klaed, bool ai = false) => Scenario.CreateSkirmish(new SkirmishOptions
    {
        Slots = [new Slot(Me, race, 0, ai ? Difficulty.Normal : null), new Slot(Foe, foe, 0, ai ? Difficulty.Normal : null)],
        Seed = 5, Size = MapSize.Small, Credits = 100000,
    });

    static Galaxy Campaign(Faction race) => Galaxies.CreateGalaxy([new Slot(Me, race), new Slot(Foe, Faction.Klaed, 0, Difficulty.Normal)], 5, GalaxyGen.GenerateLayout(5, 2, MapSize.Small));

    [Fact]
    public void Each_newcomer_has_one_exclusive_ship_or_building_not_both()
    {
        foreach (var race in Newcomers)
        {
            var ships = Ships.Defs.Values.Count(d => d.Race == race);
            var buildings = Buildables.Defs.Values.Where(d => d.Race == race).Select(d => (BuildableType?)d.Id).ToList();
            Assert.Equal(1, ships + buildings.Count);
            Assert.Equal(buildings.FirstOrDefault(), Factions.Trait(race).Building);
        }
        Assert.All(Factions.Founders, f => Assert.Null(Factions.Trait(f).Building));
    }

    [Fact]
    public void Eight_races_each_with_three_heroes_and_a_color_of_its_own()
    {
        Assert.Equal(8, Factions.All.Count);
        Assert.All(Factions.All, f => Assert.Equal(3, Heroes.Of(f).Count()));
        Assert.Equal(8, Factions.All.Select(f => Factions.Defs[f].Color).Distinct().Count());
        Assert.Equal(Lobby.Colors.Count, Lobby.Colors.Distinct().Count());
        Assert.Equal(9, Lobby.Colors.Count);
    }

    [Theory, MemberData(nameof(Races))]
    public void Only_its_race_places_an_exclusive_building(Faction race)
    {
        var w = Battle(race);
        var station = Worlds.StationOf(w, Me)!;
        station.Level = 3;
        foreach (var type in Buildables.All.Where(t => Buildables.Defs[t].Race is not null))
        {
            var spots = Enumerable.Range(0, 24).Select(i => Structures.CheckPlacement(w, Me, type, station.X + Math.Cos(i * Math.Tau / 24) * 350, station.Y + Math.Sin(i * Math.Tau / 24) * 350));
            Assert.Equal(Buildables.Defs[type].Race == race, spots.Any(s => s.Ok));
        }
    }

    [Theory, MemberData(nameof(Races))]
    public void An_ai_of_the_race_builds_what_is_its_own(Faction race)
    {
        var w = Battle(race, ai: true);
        var seen = false;
        while (w.Time < 25 * 60 && w.Winner is null && !seen)
        {
            Steps.StepWorld(w, 1.0 / 30);
            w.Events.Clear();
            seen = w.Entities.Any(e => e.Side == Me && (e.Kind == EntityKind.Ship ? Ships.Defs[e.Cls].Race == race
                : e.Kind == EntityKind.Structure && Ids.IsBuildable(e.Type, out var t) && Buildables.Defs[t].Race == race));
        }
        Assert.True(seen);
    }

    [Fact]
    public void Traits_reach_range_pace_and_recharge()
    {
        var (aelith, klaed) = (Battle(Faction.Aelith), Battle(Faction.Klaed));
        Assert.Equal(Factions.Trait(Faction.Aelith).Range, Worlds.SpawnShip(aelith, Me, ShipClass.Frigate, 500, 500).Range / Worlds.SpawnShip(klaed, Me, ShipClass.Frigate, 500, 500).Range, 6);
        var xyrr = Battle(Faction.Xyrr);
        Assert.True(Commands.Apply(xyrr, Me, new Command.EnqueueShip(ShipClass.Frigate)).Ok);
        Assert.True(Commands.Apply(klaed, Me, new Command.EnqueueShip(ShipClass.Frigate)).Ok);
        double Time(World w) => w.Factions[Me].Queue[0].Total;
        Assert.Equal(Factions.Trait(Faction.Xyrr).BuildTime, Time(xyrr) / Time(klaed), 6);
    }

    [Fact]
    public void The_reach_shown_is_the_reach_built()
    {
        foreach (var race in Factions.All)
        {
            var w = Battle(race);
            foreach (var type in Buildables.All.Where(t => Buildables.Builds(race, t) && Buildables.Defs[t].Weapons.Count > 0 && Buildables.Defs[t].Zone is null && t != BuildableType.Relay))
                Assert.Equal(Worlds.SpawnStructure(w, Me, type, 500, 500).Range, Buildables.Reach(race, type), 6);
        }
        Assert.Equal(Buildables.RelayRadius, Buildables.Reach(Faction.Mekhane, BuildableType.Relay));
    }

    [Fact]
    public void A_relay_speeds_up_the_recharge_of_friends_near_it_only()
    {
        var w = Battle(Faction.Mekhane);
        var s = Worlds.StationOf(w, Me)!;
        Worlds.SpawnStructure(w, Me, BuildableType.Relay, s.X, s.Y + 300);
        var near = Worlds.SpawnShip(w, Me, ShipClass.Frigate, s.X + 100, s.Y + 300);
        var far = Worlds.SpawnShip(w, Me, ShipClass.Frigate, s.X, s.Y + 300 + Buildables.RelayRadius * 2);
        near.Abilities[0].Cooldown = far.Abilities[0].Cooldown = 20;
        AbilitySystem.UpdateAbilities(w, 1);
        Assert.Equal(20 - Buildables.RelayPace, near.Abilities[0].Cooldown, 6);
        Assert.Equal(19, far.Abilities[0].Cooldown, 6);
    }

    [Theory]
    [InlineData(Faction.Orghast)]
    [InlineData(Faction.Aelith)]
    [InlineData(Faction.Mekhane)]
    public void A_planet_keeps_its_exclusive_building_through_saves_and_snapshots(Faction race)
    {
        var g = Campaign(race);
        var home = g.Planets.First(p => p.Owner == Me);
        home.Station = 3;
        g.Factions[Me].Credits = 50000;
        Assert.True(Commands.Apply(g, Me, new GalaxyCommand.EnqueueBuild(home.Id, GalaxyBuild.Of(GalaxyBuildKind.Landmark))).Ok);
        Assert.False(Commands.Apply(g, Me, new GalaxyCommand.EnqueueBuild(home.Id, GalaxyBuild.Of(GalaxyBuildKind.Landmark))).Ok);
        for (var i = 0; i < 4000 && home.Landmark == 0; i++) Galaxies.UpdateGalaxy(g, 0.1);
        Assert.Equal(1, home.Landmark);
        Assert.Equal(1, GalaxySave.Deserialize(GalaxySave.Serialize(g))!.Planets[home.Id].Landmark);
        Assert.Equal(1, AncientsTests.Replica(g, Me, out _).Planets[home.Id].Landmark);
    }

    [Theory]
    [InlineData(Faction.Klaed)]
    [InlineData(Faction.Vahri)]
    public void A_race_without_one_builds_no_landmark(Faction race)
    {
        var g = Campaign(race);
        var home = g.Planets.First(p => p.Owner == Me);
        home.Station = 3;
        g.Factions[Me].Credits = 50000;
        Assert.False(Commands.Apply(g, Me, new GalaxyCommand.EnqueueBuild(home.Id, GalaxyBuild.Of(GalaxyBuildKind.Landmark))).Ok);
    }

    [Fact]
    public void The_sandbox_seats_a_newcomer_on_a_free_side_and_refuses_what_is_not_its_own()
    {
        var w = Battle(Faction.Klaed, Faction.Nairan);
        w.SandboxTools = true;
        foreach (var race in Newcomers.Take(4)) Assert.True(Commands.Apply(w, Me, new Command.Spawn(race, "frigate", 400, 400, 0)).Ok);
        Assert.Equal("Plus de camp libre pour cette race", Commands.Apply(w, Me, new Command.Spawn(Newcomers[4], "frigate", 400, 400, 0)).Reason);
        Assert.All(w.Factions.Keys, s => Assert.InRange(s.Id, 0, Lobby.MaxSide));
        Assert.False(Commands.Apply(w, Me, new Command.Spawn(Faction.Klaed, "wall", 400, 400, 0)).Ok);
        Assert.Equal(Newcomers.Take(4), w.Factions.Values.Select(f => f.Race).Where(r => r > Faction.Errant).OrderBy(r => r));
    }
}
