// What a hostile player, a hostile host or a forged file may do to a campaign, found by the security pass after the 2.10.0: an offer's sum
// that no replica can read, a snapshot the sweep of ghosts or a saboteur's mark breaks or gives away, and a save that names a hero nobody
// has, an AI planning on a planet off the map, a queue that builds past the last level, a map too big to walk, a fleet nowhere.
using System.Text.Json.Nodes;
using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.Galaxies;

namespace SandboxShip.Sim.Tests;

public class CampaignHardeningTests
{
    /// <summary>Four sides, the first two players: Alice and Bob.</summary>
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

    static Galaxy Replica(Galaxy g, Side viewer)
    {
        using var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms)) GalaxySnapshot.Write(g, viewer, w, null, null, default);
        var replica = new Galaxy();
        GalaxySnapshot.ReadChart(new BinaryReader(new MemoryStream(GalaxySnapshot.Chart(g))), replica);
        GalaxySnapshot.Read(new BinaryReader(new MemoryStream(ms.ToArray())), replica);
        return replica;
    }

    static JsonObject Saved(Galaxy g) => JsonNode.Parse(GalaxySave.Serialize(g, 0))!.AsObject();

    static int Capital(Galaxy g, Side side) => g.Planets.First(p => p.Owner == side).Id;

    // The network: an offer's sum.

    [Theory]
    [InlineData(DealKind.Truce)]
    [InlineData(DealKind.Alliance)]
    [InlineData(DealKind.Vision)]
    [InlineData(DealKind.Trade)]
    [InlineData(DealKind.Peace)]
    public void An_offer_with_a_sum_out_of_bounds_is_refused_whatever_its_kind(DealKind kind)
    {
        var g = Campaign(out var alice, out var bob);
        foreach (var bad in new[] { 1e9, -1, MaxTribute + 1 })
        {
            Assert.Equal(Result.Fail("Montant invalide"), ProposeDeal(g, alice, bob, kind, bad));
            Assert.False(Commands.Apply(g, alice, new GalaxyCommand.ProposeDeal(bob, kind, bad, false)).Ok);
        }
        Assert.Empty(g.Offers);
        // What a player may offer another still goes through, and its target's snapshot reads it.
        Assert.True(ProposeDeal(g, alice, bob, DealKind.Alliance).Ok);
        Assert.Equal(DealKind.Alliance, Assert.Single(Replica(g, bob).Offers).Kind);
    }

    // The network: a snapshot of what a sweep finds and what a saboteur leaves.

    [Fact]
    public void A_sweep_that_finds_more_fleets_than_a_level_reaches_is_still_read()
    {
        var g = Campaign(out var alice, out _);
        g.Events.Add(new GhostSwept(Capital(g, alice), alice, GalaxySnapshot.MaxLevel + 40));
        Assert.Contains(Replica(g, alice).Events, e => e is GhostSwept { Found: GalaxySnapshot.MaxLevel + 40 });
    }

    [Fact]
    public void A_planets_owner_is_told_that_its_production_is_halted_not_by_whom()
    {
        var g = Campaign(out var alice, out var bob);
        var target = Capital(g, bob);
        g.Sabotages.Add(new Sabotage { Planet = target, Kind = SabotageKind.Production, By = alice, Until = g.Time + 100 });
        var told = Assert.Single(Replica(g, bob).Sabotages);
        Assert.Equal(target, told.Planet);
        Assert.NotEqual(alice, told.By);
        // The saboteur knows it was its own.
        Assert.Equal(alice, Assert.Single(Replica(g, alice).Sabotages).By);
    }

    // Saves: forged files.

    [Fact]
    public void A_save_naming_a_hero_nobody_has_or_a_number_past_an_int_is_refused_as_a_file_not_thrown()
    {
        var g = Campaign(out var alice, out _);
        AddShipsAt(g, alice, Capital(g, alice), new ShipCounts { [ShipClass.Frigate] = 2 });
        var real = Heroes.Defs.Keys.First().ToString();
        // A real hero loads; the Errants have none, and a number is no race.
        foreach (var (hero, loads) in new[] { (real, true), ("errant-admiral", false), ("errant-ace", false), ("99999999999-admiral", false), ("klaed-99999999999", false), ("klaed", false) })
        {
            var save = Saved(g);
            foreach (var fleet in save["fleets"]!.AsArray()) fleet!["heroes"] = new JsonArray(hero);
            // Never an exception, whatever the hero: a file that cannot be read is no file (null).
            Assert.Null(Record.Exception(() => GalaxySave.Deserialize(save.ToJsonString())));
            Assert.Equal(loads, GalaxySave.Deserialize(save.ToJsonString()) is not null);
        }
    }

    [Fact]
    public void A_save_whose_AI_plans_on_a_planet_off_the_map_loses_the_plan_not_the_game()
    {
        var g = Campaign(out var alice, out _);
        g.Factions.Values.First(f => f.Id != alice).AI ??= new GalaxyAIState { Difficulty = Difficulty.Normal };
        var save = Saved(g);
        var ai = save["factions"]!.AsArray().First(f => f!["ai"] is JsonObject)!["ai"]!;
        (ai["staging"], ai["target"]) = (99999, -4);
        var loaded = GalaxySave.Deserialize(save.ToJsonString());
        Assert.NotNull(loaded);
        Assert.All(loaded!.Factions.Values.Where(f => f.AI is not null), f => Assert.True(f.AI!.Staging is null && f.AI.Target is null));
        RunGalaxy(loaded, 120);
    }

    [Fact]
    public void A_save_with_a_fleet_nowhere_or_a_map_too_big_to_walk_is_cleaned_or_refused()
    {
        var g = Campaign(out var alice, out _);
        AddShipsAt(g, alice, Capital(g, alice), new ShipCounts { [ShipClass.Frigate] = 2 });
        // A fleet that stands nowhere and goes nowhere leaves the file, the others stay.
        var lost = Saved(g);
        var fleets = lost["fleets"]!.AsArray();
        var before = fleets.Count;
        fleets[0]!["at"] = null;
        fleets[0]!["to"] = null;
        Assert.Equal(before - 1, GalaxySave.Deserialize(lost.ToJsonString())!.Fleets.Count);
        // Lanes past what the largest galaxy needs by far.
        var crowded = Saved(g);
        var lanes = crowded["lanes"]!.AsArray();
        var first = lanes[0]!.DeepClone();
        while (lanes.Count <= 1024) lanes.Add(first.DeepClone());
        Assert.Null(GalaxySave.Deserialize(crowded.ToJsonString()));
        Assert.NotNull(GalaxySave.Deserialize(Saved(g).ToJsonString()));
    }

    [Fact]
    public void A_fleet_held_by_a_band_of_the_Errants_is_not_held_when_loaded()
    {
        var g = Campaign(out _, out _);
        var band = AddShipsAt(g, Faction.Errant, g.Planets.First(p => p.Owner is null).Id, new ShipCounts { [ShipClass.Frigate] = 2 });
        Assert.NotNull(band);
        band!.HeldUntil = g.Time + 60;
        var loaded = GalaxySave.Deserialize(GalaxySave.Serialize(g, 0))!;
        Assert.Null(loaded.Fleets[band.Id].HeldUntil);
    }

    // Saves: a queue that builds past the last level.

    [Fact]
    public void A_queue_from_a_save_never_builds_a_station_or_an_academy_past_its_last_level()
    {
        var g = Campaign(out var alice, out _);
        var planet = g.Planets[Capital(g, alice)];
        planet.Station = Station.Levels.Count;
        planet.Academy = AcademyLevels;
        foreach (var kind in new[] { GalaxyBuildKind.Station, GalaxyBuildKind.Academy })
            planet.Buildings.Add(new GalaxyQueueItem { Kind = kind, Remaining = 0, Total = 0, Cost = 0 });
        StepGalaxy(g);
        StepGalaxy(g);
        Assert.Empty(planet.Buildings);
        Assert.Equal(Station.Levels.Count, planet.Station);
        Assert.Equal(AcademyLevels, planet.Academy);
        // The battle it opens spawns the station: the level is one that exists.
        Assert.NotNull(Station.Levels[planet.Station - 1]);
    }
}
