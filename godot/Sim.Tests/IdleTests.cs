// What the map's bottom bar and its "queue empty" alert read (Galaxies.IdleFleets, EmptyQueues):
// docked fleets doing nothing, and planets that can build and have nothing queued. Read-only,
// and true of a network client's replica as of the host's galaxy.
using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.Galaxies;

namespace SandboxShip.Sim.Tests;

public class IdleTests
{
    static readonly int West = GalaxyMap.Capitals[0];
    static readonly int East = GalaxyMap.Capitals[1];

    static Galaxy Quiet() => CreateGalaxy(Faction.Klaed, [Faction.Nairan], false, errants: false);

    [Fact]
    public void A_docked_fleet_is_idle_until_it_leaves_and_again_once_it_docks()
    {
        var g = Quiet();
        var f = FleetsAt(g, West, Faction.Klaed)[0];
        Assert.Equal([f.Id], IdleFleets(g, Faction.Klaed).Select(x => x.Id));
        // The other side's fleets are not ours.
        Assert.DoesNotContain(IdleFleets(g, Faction.Klaed), x => x.Side != Faction.Klaed);
        Assert.NotEmpty(IdleFleets(g, Faction.Nairan));
        var route = FindPath(g, West, East)!;
        Assert.True(SendFleet(g, f.Id, route[0]).Ok);
        Assert.Empty(IdleFleets(g, Faction.Klaed));
        for (var t = 0.0; t < 300 && f.At is null; t += Step) StepGalaxy(g);
        Assert.Equal([f.Id], IdleFleets(g, Faction.Klaed).Select(x => x.Id));
    }

    [Fact]
    public void A_fleet_in_a_battle_is_not_idle()
    {
        var g = Quiet();
        var f = FleetsAt(g, West, Faction.Klaed)[0];
        f.BattleId = 7;
        Assert.Empty(IdleFleets(g, Faction.Klaed));
    }

    [Fact]
    public void A_partial_send_leaves_the_rest_idle_and_the_ones_on_the_lane_are_not()
    {
        var g = Quiet();
        var f = FleetsAt(g, West, Faction.Klaed)[0];
        var one = new ShipCounts();
        var cls = Ships.All.First(c => f.Ships.Of(c) > 1);
        one[cls] = 1;
        Assert.True(SendFleet(g, f.Id, FindPath(g, West, East)![0], one).Ok);
        var idle = IdleFleets(g, Faction.Klaed);
        Assert.Single(idle);
        Assert.Equal(West, idle[0].At);
        Assert.Equal(f.Ships.Of(cls), idle[0].Ships.Of(cls));
    }

    [Fact]
    public void A_planet_with_a_station_and_nothing_queued_is_listed_until_something_is()
    {
        var g = Quiet();
        var capital = g.Planets[West];
        Assert.True(capital.Station > 0);
        Assert.Contains(capital, EmptyQueues(g, Faction.Klaed));
        Assert.DoesNotContain(EmptyQueues(g, Faction.Klaed), p => p.Owner != Faction.Klaed);
        Assert.True(EnqueueBuild(g, Faction.Klaed, West, GalaxyBuild.Ship(ShipClass.Scout)).Ok);
        Assert.DoesNotContain(capital, EmptyQueues(g, Faction.Klaed));
    }

    [Fact]
    public void A_building_queued_or_a_loop_kept_counts_as_something_to_do()
    {
        var g = Quiet();
        var capital = g.Planets[West];
        capital.Repeat.Add(ShipClass.Scout);
        Assert.DoesNotContain(capital, EmptyQueues(g, Faction.Klaed));
        capital.Repeat.Clear();
        Assert.Contains(capital, EmptyQueues(g, Faction.Klaed));
        capital.Buildings.Add(new GalaxyQueueItem { Kind = GalaxyBuildKind.Lab, Remaining = 10, Total = 10 });
        Assert.DoesNotContain(capital, EmptyQueues(g, Faction.Klaed));
    }

    [Fact]
    public void A_planet_without_a_station_or_under_attack_does_not_nag()
    {
        var g = Quiet();
        var capital = g.Planets[West];
        capital.Station = 0;
        Assert.DoesNotContain(capital, EmptyQueues(g, Faction.Klaed));
        capital.Station = 1;
        g.Battles.Add(new GalaxyBattle { Id = 1, PlanetId = West, Attacker = Faction.Nairan, Defender = Faction.Klaed, World = Worlds.CreateWorld(100, 100) });
        Assert.DoesNotContain(capital, EmptyQueues(g, Faction.Klaed));
    }

    [Fact]
    public void They_do_not_change_the_galaxy()
    {
        var g = Quiet();
        var before = GalaxySave.Serialize(g, 1);
        IdleFleets(g, Faction.Klaed);
        EmptyQueues(g, Faction.Klaed);
        Assert.Equal(before, GalaxySave.Serialize(g, 1));
    }

    [Fact]
    public void A_clients_replica_finds_the_same_idle_fleets_and_empty_queues_as_the_host()
    {
        var lobby = Lobby.Create(LobbyMode.Campaign, 4);
        lobby.SetKind(lobby.Seats[1], SeatKind.Human, 1001);
        lobby.AddBot();
        var g = CreateGalaxy(lobby.Slots(), 4, lobby.Layout());
        var alice = Lobby.SideOf(0);
        g.Player = alice;
        g.Humans[alice] = "Alice";
        g.Humans[Lobby.SideOf(1)] = "Bob";
        var home = g.Planets.First(p => p.Owner == alice);
        Assert.True(EnqueueBuild(g, alice, home.Id, GalaxyBuild.Ship(ShipClass.Scout)).Ok);
        using var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms)) GalaxySnapshot.Write(g, alice, w, null, null, default);
        var replica = new Galaxy();
        GalaxySnapshot.ReadChart(new BinaryReader(new MemoryStream(GalaxySnapshot.Chart(g))), replica);
        Assert.NotNull(GalaxySnapshot.Read(new BinaryReader(new MemoryStream(ms.ToArray())), replica));
        Assert.Equal(IdleFleets(g, alice).Select(f => f.Id), IdleFleets(replica, alice).Select(f => f.Id));
        Assert.Equal(EmptyQueues(g, alice).Select(p => p.Id), EmptyQueues(replica, alice).Select(p => p.Id));
        Assert.NotEmpty(IdleFleets(replica, alice));
        Assert.DoesNotContain(EmptyQueues(replica, alice), p => p.Id == home.Id);
    }
}
