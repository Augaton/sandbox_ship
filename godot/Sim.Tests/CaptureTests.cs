// A raid captures an isolated fleet (not in the web version): a band of the Errants that docks where only a few light ships stand,
// with no fortification, holds them instead of fighting a battle it would win to the last ship. They come back if the band is
// beaten within the hold; else the band pillages and carries them off.
using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.Galaxies;
using static SandboxShip.Sim.Tests.SupplyTests;

namespace SandboxShip.Sim.Tests;

public class CaptureTests
{
    static ShipCounts Frigates(int n) => new() { [ShipClass.Frigate] = n };

    /// <summary>
    /// A band of three frigates announced against an unfortified Orin, held by the Kla'ed, with Nomads: Many: and `held` the fleet it finds there.
    /// Nobody is human, so every battle plays itself.
    /// </summary>
    static (Galaxy G, Planet Orin, Fleet? Fleet) Scene(ShipCounts? held = null, ShipCounts? band = null, NomadLevel nomads = NomadLevel.Many)
    {
        var g = Quiet();
        g.Nomads = nomads;
        var orin = g.Planets[Id("Orin")];
        orin.Owner = Faction.Klaed;
        orin.Mines = 2;
        g.Factions[Faction.Klaed].Credits = 500;
        var fleet = held is null ? null : AddShipsAt(g, Faction.Klaed, orin.Id, held);
        AddShipsAt(g, Faction.Errant, Id("Kaldra"), band ?? Frigates(3));
        g.Ongoing.Add(new Incident { Kind = IncidentKind.WarBand, Planet = Id("Kaldra"), Other = orin.Id, Remaining = WarBandWarning });
        return (g, orin, fleet);
    }

    /// <summary>Runs second by second until `done`, collecting the events of each second; fails after `limit` seconds.</summary>
    static List<GalaxyEvent> Until(Galaxy g, Func<List<GalaxyEvent>, bool> done, int limit = 400)
    {
        var all = new List<GalaxyEvent>();
        for (var t = 0; t < limit; t++)
        {
            g.Events.Clear();
            RunGalaxy(g, 1);
            all.AddRange(g.Events);
            if (done(all)) return all;
        }
        throw new Xunit.Sdk.XunitException("l'événement attendu n'est pas venu");
    }

    static bool Captured(List<GalaxyEvent> events) => events.OfType<FleetHeld>().Any(h => h.Fate == HeldFate.Captured);

    [Fact]
    public void A_band_captures_a_small_isolated_fleet_instead_of_fighting_it()
    {
        var (g, orin, fleet) = Scene(Frigates(1));
        var weight = FleetWeight(g, Faction.Klaed);
        var events = Until(g, Captured);
        // Worn by an earlier fight, say: what it is when it is taken is what it is when it is freed.
        fleet!.Condition = 0.7;
        var held = Assert.Single(events.OfType<FleetHeld>());
        Assert.Equal((orin.Id, Faction.Klaed, HeldFate.Captured, 1), (held.PlanetId, held.Side, held.Fate, held.Count));
        Assert.DoesNotContain(events, e => e is BattleStarted);
        Assert.True(Captive(fleet));
        Assert.Equal(g.Time + CaptiveHold, fleet.HeldUntil!.Value, 0.5);
        // Still the Kla'ed's fleet, ships and condition untouched, and still counted against their cap: the capture makes and unmakes nothing.
        Assert.Equal((Faction.Klaed, 1, 0.7), (fleet.Side, fleet.Ships.Of(ShipClass.Frigate), fleet.Condition));
        Assert.Equal(weight, FleetWeight(g, Faction.Klaed));
        Assert.True(g.Fleets.ContainsKey(fleet.Id));
        // It adds nothing to what its side can muster for a goal: it cannot fight.
        Assert.True(FleetStrength(fleet) > 0);
        Assert.Equal(g.Fleets.Values.Where(f => f.Side == Faction.Klaed && f.Id != fleet.Id).Sum(FleetStrength), Muster(g, Faction.Klaed), 0.001);
        // Held, it is no one's to command, defend or fight with: not in the planet's free fleets, no order, no mending.
        Assert.DoesNotContain(FleetsAt(g, orin.Id), f => f.Id == fleet.Id);
        Assert.Equal([fleet.Id], HeldAt(g, orin.Id).Select(f => f.Id));
        Assert.False(SendFleet(g, fleet.Id, Id("Vesper")).Ok);
        RunGalaxy(g, 20);
        Assert.Equal(0.7, fleet.Condition);
        // The band waits on the planet with its prize, and has not pillaged yet.
        Assert.Contains(g.Fleets.Values, f => f.Side == Faction.Errant && f.At == orin.Id);
        Assert.False(Disturbed(g, orin.Id));
    }

    [Fact]
    public void The_band_pillages_and_carries_its_captives_off_when_the_hold_runs_out()
    {
        var (g, orin, fleet) = Scene(Frigates(1));
        var weight = FleetWeight(g, Faction.Klaed);
        var gone = FleetWeight(g, Faction.Klaed) - fleet!.Ships.Sum(s => s.Value * ShipWeight(s.Key));
        var events = Until(g, Captured);
        var until = fleet.HeldUntil!.Value;
        events.AddRange(Until(g, e => e.Exists(x => x is IncidentEnded { Kind: IncidentKind.WarBand })));
        Assert.True(g.Time >= until - 1, "le raid ne part qu'à la fin de la prise");
        var lost = Assert.Single(events.OfType<FleetHeld>(), h => h.Fate == HeldFate.CarriedOff);
        Assert.Equal((orin.Id, Faction.Klaed, 1), (lost.PlanetId, lost.Side, lost.Count));
        Assert.False(g.Fleets.ContainsKey(fleet.Id));
        Assert.DoesNotContain(g.Fleets.Values, f => f.Side == Faction.Errant && f.At == orin.Id);
        Assert.Equal(gone, FleetWeight(g, Faction.Klaed));
        Assert.True(weight > gone);
        // The raid is what it was: the stake taken, the planet disturbed.
        var ended = events.OfType<IncidentEnded>().Single(e => e.Kind == IncidentKind.WarBand);
        Assert.True(ended.Credits > 0);
        Assert.True(Disturbed(g, orin.Id));
        Assert.Equal(2, orin.Mines);
    }

    [Fact]
    public void Beating_the_band_frees_the_fleet_as_it_was_and_the_fleet_cap_never_moves()
    {
        var (g, orin, fleet) = Scene(Frigates(1));
        Until(g, Captured);
        fleet!.Condition = 0.6;
        var weight = FleetWeight(g, Faction.Klaed);
        // Three cruisers arrive from the yard: too big to be prey, strong enough to beat three frigates.
        AddShipsAt(g, Faction.Klaed, orin.Id, new ShipCounts { [ShipClass.Battlecruiser] = 3 });
        var arrived = FleetWeight(g, Faction.Klaed);
        Assert.Equal(weight + 3 * ShipWeight(ShipClass.Battlecruiser), arrived);
        // Step by step: the step after it is freed, the fleet merges with the cruisers.
        var events = new List<GalaxyEvent>();
        for (var i = 0; i < 6000 && !events.Exists(x => x is FleetHeld { Fate: HeldFate.Freed }); i++)
        {
            g.Events.Clear();
            StepGalaxy(g);
            events.AddRange(g.Events);
        }
        var freed = Assert.Single(events.OfType<FleetHeld>(), h => h.Fate == HeldFate.Freed);
        Assert.Equal((orin.Id, Faction.Klaed, 1), (freed.PlanetId, freed.Side, freed.Count));
        Assert.Contains(events, e => e is BattleEnded { Result: BattleResult.Defender });
        // The same fleet, free: its condition is what it was, it can be sent, and nothing was made or lost in the cap.
        Assert.False(Captive(fleet));
        Assert.Equal((0.6, 1), (fleet.Condition, fleet.Ships.Of(ShipClass.Frigate)));
        Assert.DoesNotContain(g.Fleets.Values, f => f.Side == Faction.Errant && f.At == orin.Id);
        Assert.True(FleetWeight(g, Faction.Klaed) <= arrived);
        Assert.True(SendFleet(g, g.Fleets.Values.First(f => f.Side == Faction.Klaed && f.At == orin.Id).Id, Id("Vesper")).Ok);
        // The raid beaten pays its salvage as ever, and the planet is not pillaged.
        Assert.Contains(events, e => e is IncidentEnded { Repelled: true, Credits: > 0 });
        Assert.False(Disturbed(g, orin.Id));
    }

    [Fact]
    public void A_fleet_that_could_hold_a_heavy_one_a_fortified_planet_or_another_mode_is_fought_not_captured()
    {
        // Too strong for the band (twice its worth or less).
        var (g, orin, _) = Scene(Frigates(2));
        var events = Until(g, e => e.Exists(x => x is BattleStarted or FleetHeld));
        Assert.Contains(events, e => e is BattleStarted);
        Assert.DoesNotContain(events, e => e is FleetHeld);
        // A large hull: a cruiser alone is fought for.
        (g, orin, _) = Scene(new ShipCounts { [ShipClass.Battlecruiser] = 1 }, Frigates(8));
        events = Until(g, e => e.Exists(x => x is BattleStarted or FleetHeld));
        Assert.Contains(events, e => e is BattleStarted);
        Assert.DoesNotContain(events, e => e is FleetHeld);
        // A hero.
        (g, orin, var fleet) = Scene(Frigates(1), Frigates(8));
        var hero = Heroes.Defs.Keys.First(h => h.Faction == Faction.Klaed);
        fleet!.Heroes.Add(hero);
        events = Until(g, e => e.Exists(x => x is BattleStarted or FleetHeld));
        Assert.Contains(events, e => e is BattleStarted);
        Assert.DoesNotContain(events, e => e is FleetHeld);
        // A station, a platform, a dock, an ion cannon: it is not isolated.
        foreach (var set in new Action<Planet>[] { p => p.Station = 1, p => p.Platforms = 1, p => p.RepairDock = 1, p => p.IonCannon = 1 })
        {
            (g, orin, _) = Scene(Frigates(1));
            set(orin);
            events = Until(g, e => e.Exists(x => x is BattleStarted or FleetHeld));
            Assert.Contains(events, e => e is BattleStarted);
            Assert.DoesNotContain(events, e => e is FleetHeld);
        }
        // Not with Nomads: Few or Off, and not when the band is a ghost's hunter: only a band of the Errants captures.
        foreach (var level in new[] { NomadLevel.Off, NomadLevel.Few })
        {
            (g, orin, _) = Scene(Frigates(1), null, level);
            events = Until(g, e => e.Exists(x => x is BattleStarted or FleetHeld));
            Assert.Contains(events, e => e is BattleStarted);
            Assert.DoesNotContain(events, e => e is FleetHeld);
        }
    }

    [Fact]
    public void A_ghost_or_an_ally_among_the_prey_makes_the_band_fight()
    {
        var (g, orin, _) = Scene(new ShipCounts { [ShipClass.Stealth] = 1 });
        Assert.Null(Prey(g, orin, 1e6));
        (g, orin, _) = Scene(Frigates(1));
        Assert.NotNull(Prey(g, orin, 1e6));
        // A fleet of anyone else docked there (not the owner's, not the Errants') leaves the battle as it is.
        AddShipsAt(g, Faction.Nairan, orin.Id, Frigates(1));
        Assert.Null(Prey(g, orin, 1e6));
        // The tutorial's galaxy has no Many, no band: nothing to capture.
        var tutorial = TutorialGalaxy.Create();
        Assert.All(tutorial.Planets.Where(p => p.Owner is not null), p => Assert.Null(Prey(tutorial, p, 1e9)));
    }

    [Fact]
    public void A_fresh_fleet_captured_later_shares_the_end_of_the_hold_and_the_hold_is_bounded()
    {
        var (g, orin, first) = Scene(Frigates(1));
        Until(g, Captured);
        RunGalaxy(g, 30);
        var second = AddShipsAt(g, Faction.Klaed, orin.Id, new ShipCounts { [ShipClass.Corvette] = 1 })!;
        Assert.NotEqual(first!.Id, second.Id);
        Until(g, e => e.OfType<FleetHeld>().Any(h => h.Fate == HeldFate.Captured), 30);
        Assert.Equal(first.HeldUntil, second.HeldUntil);
        // Fed ship by ship, the planet cannot keep the band there: it leaves when the first hold ends.
        var until = first.HeldUntil!.Value;
        Until(g, e => e.Exists(x => x is IncidentEnded { Kind: IncidentKind.WarBand }), 200);
        Assert.InRange(g.Time, until - 1, until + 3);
        Assert.False(g.Fleets.ContainsKey(first.Id) || g.Fleets.ContainsKey(second.Id));
    }

    [Fact]
    public void A_held_fleet_survives_a_save_and_a_forged_one_is_brought_back_in_line()
    {
        var (g, orin, fleet) = Scene(Frigates(1));
        Until(g, Captured);
        var back = GalaxySave.Deserialize(GalaxySave.Serialize(g))!;
        Assert.Equal(fleet!.HeldUntil, back.Fleets[fleet.Id].HeldUntil);
        Assert.Equal(GalaxySave.Serialize(g, 0), GalaxySave.Serialize(back, 0));
        // An older save has no such field: every fleet is free.
        var old = System.Text.Json.Nodes.JsonNode.Parse(GalaxySave.Serialize(g))!.AsObject();
        foreach (var f in old["fleets"]!.AsArray()) f!.AsObject().Remove("heldUntil");
        Assert.All(GalaxySave.Deserialize(old.ToJsonString())!.Fleets.Values, f => Assert.False(Captive(f)));
        // A forged time: far in the future (cut to one hold), not a number, or on a fleet that is on a lane.
        foreach (var (value, expected) in new (string, double?)[] { ("1e300", g.Time + CaptiveHold), ("-5", -5) })
        {
            old = System.Text.Json.Nodes.JsonNode.Parse(GalaxySave.Serialize(g))!.AsObject();
            foreach (var f in old["fleets"]!.AsArray()) if (f!["id"]!.GetValue<int>() == fleet.Id) f.AsObject()["heldUntil"] = System.Text.Json.Nodes.JsonNode.Parse(value);
            var loaded = GalaxySave.Deserialize(old.ToJsonString())!.Fleets[fleet.Id];
            Assert.Equal(expected, loaded.HeldUntil);
        }
        old = System.Text.Json.Nodes.JsonNode.Parse(GalaxySave.Serialize(g))!.AsObject();
        foreach (var f in old["fleets"]!.AsArray()) if (f!["id"]!.GetValue<int>() == fleet.Id) { f.AsObject()["at"] = null; f.AsObject()["to"] = orin.Id; }
        Assert.Null(GalaxySave.Deserialize(old.ToJsonString())?.Fleets.GetValueOrDefault(fleet.Id)?.HeldUntil);
        // A held fleet whose band is gone in the save is freed at the first step.
        back.Fleets.Remove(back.Fleets.Values.First(f => f.Side == Faction.Errant && f.At == orin.Id).Id);
        StepGalaxy(back);
        Assert.False(Captive(back.Fleets[fleet.Id]));
    }

    [Fact]
    public void A_held_fleet_and_its_events_reach_a_replica()
    {
        var (g, orin, fleet) = Scene(Frigates(1));
        g.Player = Faction.Klaed;
        var events = Until(g, Captured);
        var sent = new List<GalaxyEvent> { new FleetHeld(orin.Id, Faction.Klaed, HeldFate.Captured, 2), new FleetHeld(orin.Id, Faction.Klaed, HeldFate.Freed, 2), new FleetHeld(orin.Id, Faction.Klaed, HeldFate.CarriedOff, 1) };
        using var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms)) GalaxySnapshot.Write(g, Faction.Klaed, w, sent, null, default);
        var replica = new Galaxy();
        GalaxySnapshot.ReadChart(new BinaryReader(new MemoryStream(GalaxySnapshot.Chart(g))), replica);
        Assert.NotNull(GalaxySnapshot.Read(new BinaryReader(new MemoryStream(ms.ToArray())), replica));
        Assert.Equal(sent, replica.Events);
        // The nomads level is in the chart: a client foresees a capture as the host will do it.
        Assert.Equal(NomadLevel.Many, replica.Nomads);
        var seen = replica.Fleets[fleet!.Id];
        Assert.True(Captive(seen));
        Assert.Equal(fleet.HeldUntil!.Value, seen.HeldUntil!.Value, 0.01);
        // A free fleet is read free, even on a replica that had it held.
        fleet.HeldUntil = null;
        using var again = new MemoryStream();
        using (var w = new BinaryWriter(again)) GalaxySnapshot.Write(g, Faction.Klaed, w, null, null, default);
        Assert.NotNull(GalaxySnapshot.Read(new BinaryReader(new MemoryStream(again.ToArray())), replica));
        Assert.False(Captive(replica.Fleets[fleet.Id]));
        Assert.NotEmpty(events);
    }

    [Fact]
    public void The_fleet_flags_beyond_a_byte_are_read_back_for_every_other_flag_too()
    {
        // A fleet that is held and fights at once is not made, but the flags are a varint now: a held fleet on a lane is refused as forged.
        var (g, orin, fleet) = Scene(Frigates(1));
        Until(g, Captured);
        fleet!.Condition = 0.25;
        var replica = new Galaxy();
        using var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms)) GalaxySnapshot.Write(g, Faction.Klaed, w, null, null, default);
        GalaxySnapshot.ReadChart(new BinaryReader(new MemoryStream(GalaxySnapshot.Chart(g))), replica);
        Assert.NotNull(GalaxySnapshot.Read(new BinaryReader(new MemoryStream(ms.ToArray())), replica));
        Assert.Equal(0.25, replica.Fleets[fleet.Id].Condition, 0.001);
        Assert.Equal(orin.Id, replica.Fleets[fleet.Id].At);
    }

    [Fact]
    public void The_raid_force_counts_the_announced_band_and_the_alert_knows_what_it_would_capture()
    {
        var (g, orin, _) = Scene(Frigates(1));
        // A band announced from the lottery (still a fleet where it gathers) and a camp's band (its ships in the incident) count alike.
        var force = RaidForce(g, orin.Id);
        Assert.Equal(FleetStrength(FleetsAt(g, Id("Kaldra"), Faction.Errant)[0]), force);
        Assert.True(RaidWouldCapture(g, orin));
        var band = FleetsAt(g, Id("Kaldra"), Faction.Errant)[0];
        g.Fleets.Remove(band.Id);
        g.Ongoing[0].Ships = Frigates(3);
        Assert.Equal(Battle.FleetValue(Frigates(3)), RaidForce(g, orin.Id));
        Assert.True(RaidWouldCapture(g, orin));
        // Nothing aimed at the planet, nothing to capture; a fortified planet is never prey.
        Assert.Equal(0, RaidForce(g, Id("Vesper")));
        orin.Station = 1;
        Assert.False(RaidWouldCapture(g, orin));
    }

    [Fact]
    public void The_AI_pulls_an_isolated_fleet_a_raid_would_capture_back_to_a_planet_the_band_cannot_take_it_on()
    {
        foreach (var captured in new[] { true, false })
        {
            var g = CreateGalaxy(Faction.Klaed, [Faction.Nairan], true, errants: false, incidents: false);
            g.Player = Faction.Nautolan;
            g.Nomads = NomadLevel.Many;
            var orin = g.Planets[Id("Orin")];
            var next = Neighbours(g, orin.Id).Where(n => n != Id("Vesper")).Select(n => g.Planets[n]).First();
            orin.Owner = next.Owner = Faction.Nairan;
            next.Station = 1;
            var fleet = AddShipsAt(g, Faction.Nairan, orin.Id, Frigates(1))!;
            // A camp's band of three frigates, or a single one that the fleet can face.
            g.Ongoing.Add(new Incident { Kind = IncidentKind.WarBand, Planet = Id("Kaldra"), Other = orin.Id, Remaining = WarBandWarning, Ships = Frigates(captured ? 3 : 1) });
            RunGalaxy(g, 3);
            if (captured)
            {
                Assert.True(fleet.To == next.Id || fleet.At == next.Id, "la flotte isolée se replie sur la planète fortifiée");
                Assert.Empty(HeldAt(g, orin.Id));
            }
            else Assert.True(fleet.At == orin.Id, "une flotte que la bande n'écrase pas reste");
        }
    }

    [Fact]
    public void A_held_fleet_is_nobodys_to_train_dig_or_send_and_does_not_defend()
    {
        var (g, orin, fleet) = Scene(Frigates(1));
        Until(g, Captured);
        Assert.False(CanTrain(g, Faction.Klaed, fleet!.Id).Ok);
        Assert.False(CanDig(g, Faction.Klaed, fleet.Id).Ok);
        Assert.False(SendFleet(g, fleet.Id, Id("Vesper")).Ok);
        // Not counted as what guards the planet, for the AI's estimate of it.
        Assert.Equal(0, DefenseValue(g, orin));
    }
}
