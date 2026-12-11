// Mercenary ships: any class a yard builds (the one-of-a-kind and the hangar craft apart) can be
// hired for the build price times Structures.MercenaryPremium, with no queue and no waiting: in a
// battle the ship is in reserve at once, in a campaign it is in the fleet at its planet.
using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim.Tests;

public class MercenaryShipTests
{
    static readonly Side Klaed = Faction.Klaed, Nairan = Faction.Nairan;

    static World Battle()
    {
        return Scenario.CreateSkirmish(new SkirmishOptions
        {
            Player = Faction.Klaed, Enemies = [Faction.Nairan], EnemyAI = true, Seed = 5, Size = MapSize.Small, Credits = 50000,
        });
    }

    [Fact]
    public void A_hired_ship_waits_in_reserve_at_once_for_the_premium()
    {
        var w = Battle();
        var f = w.Factions[Klaed];
        var before = f.Credits;
        var price = Structures.ShipCost(w, Klaed, ShipClass.Frigate) * Structures.MercenaryPremium;
        Assert.True(Commands.Apply(w, Klaed, new Command.HireShip(ShipClass.Frigate)).Ok);
        Assert.Equal(before - Js.Round(price), f.Credits);
        Assert.Equal(1, Reserves.Waiting(w, Klaed, ShipClass.Frigate));
        Assert.Empty(f.Queue);
        Assert.True(Structures.HireCost(w, Klaed, ShipClass.Frigate) > Structures.ShipCost(w, Klaed, ShipClass.Frigate) * 2);
    }

    [Fact]
    public void A_squadron_is_hired_whole()
    {
        var w = Battle();
        var squad = Ships.Defs[ShipClass.Bomber].Squad ?? 1;
        Assert.True(squad > 1);
        Assert.True(Commands.Apply(w, Klaed, new Command.HireShip(ShipClass.Bomber)).Ok);
        Assert.Equal(squad, Reserves.Waiting(w, Klaed, ShipClass.Bomber));
    }

    [Fact]
    public void Unique_and_hangar_ships_cannot_be_hired_and_a_poor_side_is_refused()
    {
        var w = Battle();
        foreach (var def in Ships.Defs.Values.Where(d => d.FromHangar || d.Limit is not null))
        {
            Assert.False(Commands.Apply(w, Klaed, new Command.HireShip(def.Id)).Ok);
        }
        Assert.False(Commands.Apply(w, Klaed, new Command.HireShip((ShipClass)99)).Ok);
        w.Factions[Klaed].Credits = 10;
        var r = Commands.Apply(w, Klaed, new Command.HireShip(ShipClass.Frigate));
        Assert.False(r.Ok);
        Assert.Equal(10, w.Factions[Klaed].Credits);
    }

    [Fact]
    public void Hiring_in_a_campaign_delivers_to_the_fleet_for_the_premium()
    {
        var g = Galaxies.CreateGalaxy(Faction.Klaed, [Faction.Nairan], false, errants: false, incidents: false);
        var planet = g.Planets.First(p => p.Owner == Klaed && p.Station > 0);
        g.Factions[Klaed].Credits = 100000;
        var build = Galaxies.BuildPrice(g, planet, GalaxyBuild.Ship(ShipClass.Frigate));
        var before = g.Factions[Klaed].Credits;
        var inFleet = Galaxies.FleetsAt(g, planet.Id, Klaed).Sum(f => f.Ships.Of(ShipClass.Frigate));
        Assert.True(Commands.Apply(g, Klaed, new GalaxyCommand.HireShip(planet.Id, ShipClass.Frigate)).Ok);
        Assert.Equal(before - Js.Round(build * Structures.MercenaryPremium), g.Factions[Klaed].Credits);
        Assert.Empty(planet.Units);
        if (planet.Rally is null) Assert.Equal(inFleet + 1, Galaxies.FleetsAt(g, planet.Id, Klaed).Sum(f => f.Ships.Of(ShipClass.Frigate)));
        // Not another side's planet, not a class that is unique, not a planet that does not exist.
        var foreign = g.Planets.First(p => p.Owner == Nairan);
        Assert.False(Commands.Apply(g, Klaed, new GalaxyCommand.HireShip(foreign.Id, ShipClass.Frigate)).Ok);
        Assert.False(Commands.Apply(g, Klaed, new GalaxyCommand.HireShip(planet.Id, ShipClass.Leviathan)).Ok);
        Assert.False(Commands.Apply(g, Klaed, new GalaxyCommand.HireShip(-1, ShipClass.Frigate)).Ok);
    }

    [Fact]
    public void A_campaign_battle_hires_no_mercenaries_the_empire_cap_would_not_count()
    {
        var w = Battle();
        w.Origin = null;
        Assert.False(Commands.Apply(w, Klaed, new Command.HireShip(ShipClass.Frigate)).Ok);
    }

    [Fact]
    public void The_commands_survive_the_wire()
    {
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms);
        Commands.Write(w, new Command.HireShip(ShipClass.Battlecruiser));
        Commands.Write(w, new GalaxyCommand.HireShip(7, ShipClass.Carrier));
        w.Flush();
        ms.Position = 0;
        using var r = new BinaryReader(ms);
        Assert.Equal(new Command.HireShip(ShipClass.Battlecruiser), Commands.ReadCommand(r));
        Assert.Equal(new GalaxyCommand.HireShip(7, ShipClass.Carrier), Commands.ReadGalaxyCommand(r));
    }
}
