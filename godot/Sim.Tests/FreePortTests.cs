// The free port (not in the web version): a neutral station at the middle of a skirmish's map,
// taken as a zone control beacon, whose holder's camp hires its mercenaries for much less.
using SandboxShip.Sim.Data;
using SandboxShip.Sim.Net;
using Xunit;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim.Tests;

public class FreePortTests
{
    static readonly Side Klaed = Faction.Klaed, Nairan = Faction.Nairan, Nautolan = Faction.Nautolan;

    static World Skirmish(bool port = true, BattleMode mode = BattleMode.Standard, List<Slot>? slots = null, int seed = 11, TerrainDensity terrain = TerrainDensity.None) =>
        Scenario.CreateSkirmish(new SkirmishOptions
        {
            Mode = mode, Seed = seed, FreePort = port, Credits = 50000, Terrain = terrain,
            Slots = slots ?? [new(Faction.Klaed, Faction.Klaed), new(Faction.Nairan, Faction.Nairan)],
        });

    /// <summary>A ship that will not die during the test, its guns silent: only its presence counts.</summary>
    static Entity Sentinel(World w, Side side, IPoint at, double dx = 0)
    {
        var e = SpawnShip(w, side, ShipClass.Bulwark, at.X + dx, at.Y);
        e.Hull = e.MaxHull = 1e9;
        e.Weapons = [];
        return e;
    }

    [Fact]
    public void It_stands_alone_at_the_middle_of_a_standard_skirmish_only()
    {
        var w = Skirmish();
        var port = Assert.Single(w.Mode.Beacons);
        Assert.Same(port, FreePorts.Of(w));
        Assert.Equal((w.Width / 2, w.Height / 2), (port.X, port.Y));
        Assert.Null(port.Holder);
        Assert.Null(FreePorts.Of(Skirmish(port: false)));
        // Zone control's beacons are no port, asked for or not.
        var zones = Skirmish(mode: BattleMode.Zones);
        Assert.Equal(3, zones.Mode.Beacons.Count);
        Assert.Null(FreePorts.Of(zones));
        Sentinel(zones, Klaed, zones.Mode.Beacons[1]);
        Steps.Run(zones, ZoneControl.CaptureTime + 1);
        Assert.Equal(Klaed, zones.Mode.Beacons[1].Holder);
        Assert.Equal(Structures.MercenaryPremium, FreePorts.PremiumOf(zones, Klaed));
    }

    [Theory]
    [InlineData(1), InlineData(2), InlineData(3), InlineData(4), InlineData(5), InlineData(6)]
    public void No_field_nor_terrain_lies_under_it(int seed)
    {
        var w = Skirmish(seed: seed, terrain: TerrainDensity.Dense);
        var port = FreePorts.Of(w)!;
        Assert.All(w.Fields, f => Expect.Greater(Dist(f, port), f.Radius + FreePorts.Radius));
        Assert.DoesNotContain(w.Terrain, p => p.Holds(port.X, port.Y, FreePorts.Radius));
    }

    [Fact]
    public void Its_holder_hires_for_less_and_loses_that_with_it()
    {
        var w = Skirmish();
        var port = FreePorts.Of(w)!;
        var build = Structures.ShipCost(w, Klaed, ShipClass.Frigate);
        Assert.Equal(Js.Round(build * Structures.MercenaryPremium), Structures.HireCost(w, Klaed, ShipClass.Frigate));
        var ship = Sentinel(w, Klaed, port);
        Steps.Run(w, ZoneControl.CaptureTime + 1);
        Assert.Equal(Klaed, port.Holder);
        Assert.Equal(Js.Round(build * FreePorts.Premium), Structures.HireCost(w, Klaed, ShipClass.Frigate));
        Assert.Equal(Js.Round(Structures.ShipCost(w, Nairan, ShipClass.Frigate) * Structures.MercenaryPremium), Structures.HireCost(w, Nairan, ShipClass.Frigate));
        // What is paid is what is shown.
        var before = w.Factions[Klaed].Credits;
        Assert.True(Commands.Apply(w, Klaed, new Command.HireShip(ShipClass.Frigate)).Ok);
        Assert.Equal(before - Js.Round(build * FreePorts.Premium), w.Factions[Klaed].Credits);
        // Left empty, it stays theirs; a foe alone there undoes the hold, then takes it.
        ship.Hull = 0;
        Steps.Run(w, 5);
        Assert.Equal(Klaed, port.Holder);
        Sentinel(w, Nairan, port);
        Steps.Run(w, ZoneControl.CaptureTime + 1);
        Assert.Null(port.Holder);
        Assert.False(FreePorts.Held(w, Klaed));
        Steps.Run(w, ZoneControl.CaptureTime + 1);
        Assert.Equal(Nairan, port.Holder);
    }

    [Fact]
    public void A_whole_team_has_its_prices()
    {
        var w = Skirmish(slots: [new(Klaed, Faction.Klaed, 1), new(Nairan, Faction.Nairan, 1), new(Nautolan, Faction.Nautolan, 2)]);
        FreePorts.Of(w)!.Holder = Klaed;
        Assert.Equal(FreePorts.Premium, FreePorts.PremiumOf(w, Nairan));
        Assert.Equal(Structures.MercenaryPremium, FreePorts.PremiumOf(w, Nautolan));
    }

    [Fact]
    public void No_structure_goes_on_it()
    {
        var w = Skirmish();
        var port = FreePorts.Of(w)!;
        w.Factions[Klaed].Credits = 1e6;
        SpawnShip(w, Klaed, ShipClass.Frigate, port.X + 400, port.Y);
        Assert.Equal("Emplacement occupé", Structures.CheckPlacement(w, Klaed, BuildableType.Outpost, port.X + 20, port.Y).Reason);
        Assert.True(Structures.CheckPlacement(w, Klaed, BuildableType.Outpost, port.X + 250, port.Y).Ok);
    }

    [Fact]
    public void An_AI_sends_a_party_to_it_keeps_the_rest_home_and_leaves_ships_there()
    {
        var w = Skirmish(slots: [new(Klaed, Faction.Klaed, 0, Difficulty.Normal), new(Nairan, Faction.Nairan)]);
        var port = FreePorts.Of(w)!;
        var f = w.Factions[Klaed];
        var home = StationOf(w, Klaed)!;
        // Alone, one ship stays home: a party is half of what waits there at most.
        var ships = new List<Entity> { SpawnShip(w, Klaed, ShipClass.Frigate, home.X + 200, home.Y) };
        FreePorts.Think(w, f);
        Assert.All(ships, e => Assert.Null(e.Order));
        for (var i = 1; i < 4; i++) ships.Add(SpawnShip(w, Klaed, ShipClass.Frigate, home.X + 200, home.Y + i * 60));
        FreePorts.Think(w, f);
        var sent = ships.Where(e => e.Order is { Type: OrderType.AttackMove }).ToList();
        Assert.InRange(sent.Count, 1, 2);
        // Those are enough: nobody follows them.
        FreePorts.Think(w, f);
        Assert.Equal(sent.Count, ships.Count(e => e.Order is not null));
        foreach (var e in sent)
        {
            (e.X, e.Y, e.Order) = (port.X, port.Y, null);
            Assert.True(FreePorts.Posted(w, e));
        }
        ZoneControl.Hold(w, ZoneControl.CaptureTime);
        Assert.True(FreePorts.Held(w, Klaed));
        // Held, it calls nobody else.
        FreePorts.Think(w, f);
        Assert.Equal(0, ships.Count(e => e.Order is not null));
    }

    [Fact]
    public void An_AI_leaves_it_to_foes_too_many_for_its_party()
    {
        var w = Skirmish(slots: [new(Klaed, Faction.Klaed, 0, Difficulty.Normal), new(Nairan, Faction.Nairan)]);
        w.Fog = false;
        var port = FreePorts.Of(w)!;
        var home = StationOf(w, Klaed)!;
        for (var i = 0; i < 4; i++) SpawnShip(w, Klaed, ShipClass.Frigate, home.X + 200, home.Y + i * 60);
        for (var i = 0; i < 4; i++) SpawnShip(w, Nairan, ShipClass.Battlecruiser, port.X, port.Y + i * 90);
        Vision.UpdateVision(w, 1);
        FreePorts.Think(w, w.Factions[Klaed]);
        Assert.DoesNotContain(w.Entities, e => e.Side == Klaed && e.Order is not null);
    }

    [Fact]
    public void Two_AIs_fight_over_it_and_hire()
    {
        var w = Skirmish(slots: [new(Klaed, Faction.Klaed, 0, Difficulty.Normal), new(Nairan, Faction.Nairan, 0, Difficulty.Normal)]);
        Steps.Run(w, 600);
        Assert.NotNull(FreePorts.Of(w)!.Claim);
    }

    [Fact]
    public void The_lobby_offers_it_in_a_skirmish_and_sends_it_over_the_network()
    {
        var l = Lobby.Create(LobbyMode.Skirmish, 5);
        Assert.True(l.HasFreePort);
        Assert.True(l.Skirmish().FreePort);
        Assert.True(LobbyRules.Apply(l, Lobby.Host, true, new LobbyRequest.Settings(LobbySettings.Of(l) with { FreePort = false })));
        Assert.False(l.Skirmish().FreePort);
        foreach (var mode in Enum.GetValues<LobbyMode>().Where(m => m != LobbyMode.Skirmish))
        {
            var other = Lobby.Create(mode, 5);
            Assert.False(other.HasFreePort);
            Assert.False(other.Skirmish().FreePort);
        }
    }

    [Fact]
    public void A_replica_sees_who_holds_it()
    {
        var w = Skirmish();
        var port = FreePorts.Of(w)!;
        (port.Holder, port.Claim, port.Progress, port.Contested) = (Nairan, Nairan, 1, true);
        using var ms = new MemoryStream();
        using (var bw = new BinaryWriter(ms, System.Text.Encoding.UTF8, leaveOpen: true)) Snapshot.Write(w, Klaed, bw);
        ms.Position = 0;
        var replica = new World();
        Snapshot.Read(new BinaryReader(ms), replica);
        var seen = FreePorts.Of(replica)!;
        Assert.Equal((port.X, port.Y), (seen.X, seen.Y));
        Assert.Equal((Nairan, true), (seen.Holder, seen.Contested));
        Assert.True(FreePorts.Held(replica, Nairan));
    }

    [Fact]
    public void A_replay_and_a_save_keep_it()
    {
        var w = Skirmish(slots: [new(Klaed, Faction.Klaed), new(Nairan, Faction.Nairan, 0, Difficulty.Normal)]);
        Assert.True(Replays.Record(w));
        Sentinel(w, Klaed, FreePorts.Of(w)!);
        Steps.Run(w, ZoneControl.CaptureTime + 1);
        using var replay = new MemoryStream();
        Replays.Write(replay, Replays.Of(w, Klaed, "essai", 0)!);
        replay.Position = 0;
        Assert.True(Replays.Read(replay).Options.FreePort);
        using var save = new MemoryStream();
        BattleSaves.Write(save, w, new BattleSaveHead(Klaed, BattleSaves.NewBattleId(), false, new BattleView(0, 0, 1, new Dictionary<int, int[]>()), "essai", 0));
        save.Position = 0;
        var back = BattleSaves.Read(save).World;
        Assert.True(back.Origin!.FreePort);
        Assert.True(FreePorts.Held(back, Klaed));
    }
}
