// Small raids with something at stake (not in the web version): a pillage takes credits and disturbs the
// planet, a raid beaten pays its defender, and with Nomads: Many they come often, one at a time.
using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.Galaxies;
using static SandboxShip.Sim.Tests.SupplyTests;

namespace SandboxShip.Sim.Tests;

public class RaidsTests
{
    static Galaxy Made(int seed, NomadLevel level, bool incidents = true)
    {
        var g = CreateGalaxy([new Slot(Faction.Klaed, Faction.Klaed), new Slot(Faction.Nairan, Faction.Nairan)], seed, GalaxyGen.GenerateLayout(seed, 2),
            incidents: incidents, setup: new CampaignSetup(false, false, 0, Nomads: level));
        g.Player = (Faction)99;
        return g;
    }

    /// <summary>A band of Errants announced against an undefended Orin, held by the Kla'ed with 500 credits.</summary>
    static Galaxy Band(ShipCounts ships)
    {
        var g = Quiet();
        var orin = g.Planets[Id("Orin")];
        orin.Owner = Faction.Klaed;
        orin.Mines = 2;
        g.Factions[Faction.Klaed].Credits = 500;
        AddShipsAt(g, Faction.Errant, Id("Kaldra"), ships);
        g.Ongoing.Add(new Incident { Kind = IncidentKind.WarBand, Planet = Id("Kaldra"), Other = orin.Id, Remaining = WarBandWarning });
        return g;
    }

    /// <summary>Runs second by second until the pillage: the Kla'ed treasury before the second it happens and after it.</summary>
    static (double Before, double After) Pillaged(Galaxy g)
    {
        for (var t = 0; t < 200; t++)
        {
            var before = g.Factions[Faction.Klaed].Credits;
            g.Events.Clear();
            RunGalaxy(g, 1);
            if (g.Events.Exists(e => e is IncidentEnded { Kind: IncidentKind.WarBand })) return (before, g.Factions[Faction.Klaed].Credits);
        }
        throw new Xunit.Sdk.XunitException("pas de pillage");
    }

    [Fact]
    public void A_pillage_takes_the_stake_in_credits_keeps_the_mines_and_disturbs_the_planet()
    {
        var g = Band(new ShipCounts { [ShipClass.Frigate] = 3 });
        var orin = g.Planets[Id("Orin")];
        var income = PlanetIncome(g, orin);
        var stake = RaidStake(g, orin);
        Assert.Equal(Math.Floor(Math.Max(RaidFloor, 60 * income)), RaidWorth(g, orin));
        Assert.Equal(Math.Min(500, RaidWorth(g, orin)), stake);
        // The stake is what it is when the blow falls: more credits by then, the worth of the planet to a most.
        g.Factions[Faction.Klaed].Credits = 1e9;
        stake = RaidWorth(g, orin);
        g.Factions[Faction.Klaed].Credits = 500;
        // Income keeps coming meanwhile: the treasury is checked at the second the pillage happens.
        var (before, after) = Pillaged(g);
        var ended = Assert.Single(g.Events.OfType<IncidentEnded>(), e => e.Kind == IncidentKind.WarBand);
        Assert.Equal(Math.Min(stake, Math.Floor(before)), ended.Credits);
        Assert.InRange(after, before - ended.Credits, before - ended.Credits + 40);
        Assert.Equal(2, orin.Mines);
        Assert.True(Disturbed(g, orin.Id));
        Assert.Equal(income * DisturbIncome, PlanetIncome(g, orin), 6);
        Assert.Equal((false, Faction.Klaed), (ended.Repelled, ended.Side!.Value));
        // It wears off, with an event of its own, and the income comes back.
        RunGalaxy(g, DisturbTime);
        Assert.False(Disturbed(g, orin.Id));
        Assert.Contains(g.Events, e => e is IncidentEnded { Kind: IncidentKind.Disturbed } d && d.Planet == orin.Id);
        Assert.Equal(income, PlanetIncome(g, orin), 6);
    }

    [Fact]
    public void A_pillage_never_takes_more_than_the_owner_has_nor_drives_it_below_zero()
    {
        var g = Band(new ShipCounts { [ShipClass.Frigate] = 3 });
        g.Factions[Faction.Klaed].Credits = 25;
        Assert.Equal(25, RaidStake(g, g.Planets[Id("Orin")]));
        var (before, after) = Pillaged(g);
        var taken = g.Events.OfType<IncidentEnded>().Single(e => e.Kind == IncidentKind.WarBand).Credits;
        Assert.InRange(taken, 0, Math.Floor(before));
        Assert.True(after >= 0);
        // Nothing in the treasury, nothing to take (the stake is checked where the blow falls), the planet disturbed all the same.
        g = Band(new ShipCounts { [ShipClass.Frigate] = 3 });
        g.Factions[Faction.Klaed].Credits = 0;
        Assert.Equal(0, RaidStake(g, g.Planets[Id("Orin")]));
        g.Factions[Faction.Klaed].Credits = -5;
        Assert.Equal(0, RaidStake(g, g.Planets[Id("Orin")]));
    }

    [Fact]
    public void A_raid_beaten_pays_the_defender_a_share_of_the_worth_on_top_of_the_bounties()
    {
        var g = Band(new ShipCounts { [ShipClass.Frigate] = 2 });
        var orin = g.Planets[Id("Orin")];
        AddShipsAt(g, Faction.Klaed, orin.Id, new ShipCounts { [ShipClass.Battlecruiser] = 3 });
        var worth = RaidWorth(g, orin);
        RunGalaxy(g, WarBandWarning + 60);
        var saved = Assert.Single(g.Events.OfType<IncidentEnded>(), e => e.Repelled);
        Assert.Equal((orin.Id, Faction.Klaed, Math.Floor(worth * SalvageShare)), (saved.Planet, saved.Side!.Value, saved.Credits));
        Assert.True(g.Events.OfType<BountyPaid>().Sum(b => b.Credits) > 0);
        Assert.True(g.Factions[Faction.Klaed].Credits >= 500 + saved.Credits + g.Events.OfType<BountyPaid>().Sum(b => b.Credits));
        Assert.False(Disturbed(g, orin.Id));
        Assert.DoesNotContain(g.Events, e => e is IncidentEnded { Repelled: false, Credits: > 0 });
    }

    [Fact]
    public void Attacking_a_camp_pays_no_salvage()
    {
        var g = Quiet();
        var orin = g.Planets[Id("Orin")];
        orin.Owner = Faction.Errant;
        orin.Camp = true;
        AddShipsAt(g, Faction.Errant, orin.Id, new ShipCounts { [ShipClass.Frigate] = 1 });
        AddShipsAt(g, Faction.Klaed, Id("Kaldra"), new ShipCounts { [ShipClass.Battlecruiser] = 3 });
        var fleet = FleetsAt(g, Id("Kaldra"), Faction.Klaed)[0];
        Assert.True(SendFleet(g, fleet.Id, orin.Id).Ok);
        RunGalaxy(g, 90);
        Assert.Contains(g.Events, e => e is BattleEnded);
        Assert.DoesNotContain(g.Events, e => e is IncidentEnded { Repelled: true });
    }

    [Fact]
    public void Raiders_hold_no_empire_so_the_fleet_cap_neither_binds_them_nor_changes()
    {
        var g = Band(new ShipCounts { [ShipClass.Frigate] = 3 });
        var before = FleetWeight(g, Faction.Klaed);
        g.FleetCap = FleetCap.Low;
        Assert.False(g.Factions.ContainsKey(Faction.Errant));
        RunGalaxy(g, WarBandWarning + 20);
        Assert.Equal(before, FleetWeight(g, Faction.Klaed));
        Assert.True(Disturbed(g, Id("Orin")));
    }

    [Fact]
    public void Small_raids_come_often_one_at_a_time_and_never_at_a_disturbed_planet_half_as_often_with_Few_and_never_with_Off()
    {
        var raids = new Dictionary<NomadLevel, int> { [NomadLevel.Few] = 0, [NomadLevel.Many] = 0 };
        foreach (var (level, seed) in from l in raids.Keys.ToList() from s in Enumerable.Range(1, 6) select (l, s))
        {
            var gap = RaidGap * (level == NomadLevel.Few ? FewRaidPace : 1);
            var g = Made(seed, level);
            // Nobody plays here to take the planets next to the camps: each camp gets one held neighbour, to raid.
            foreach (var camp in g.Planets.Where(p => p.Camp).ToList())
            {
                var next = Neighbours(g, camp.Id).Select(n => g.Planets[n]).FirstOrDefault(n => n.Owner is null);
                if (next is not null) next.Owner = Faction.Klaed;
            }
            var starts = new List<(double Time, int Camp, int Target)>();
            for (var t = 0; t < 1800; t++)
            {
                RunGalaxy(g, 1);
                foreach (var e in g.Events.OfType<IncidentStarted>().Where(e => e.Kind == IncidentKind.WarBand && g.Planets[e.Planet].Camp))
                {
                    Assert.False(Disturbed(g, e.Other));
                    Assert.Single(g.Ongoing, i => i.Kind == IncidentKind.WarBand && g.Planets[i.Planet].Camp);
                    starts.Add((g.Time, e.Planet, e.Other));
                }
                g.Events.Clear();
            }
            raids[level] += starts.Count;
            for (var i = 1; i < starts.Count; i++) Assert.True(starts[i].Time - starts[i - 1].Time >= gap - 1, $"{level}, graine {seed} : deux raids à {starts[i].Time - starts[i - 1].Time:0} s");
        }
        // Thirty minutes, six galaxies: far more than the one in twenty minutes of the lottery.
        Assert.True(raids[NomadLevel.Many] >= 12, $"{raids[NomadLevel.Many]} raids sur six galaxies");
        Assert.True(raids[NomadLevel.Few] >= 4, $"{raids[NomadLevel.Few]} raids sur six galaxies en Rares");
        Assert.True(raids[NomadLevel.Few] < raids[NomadLevel.Many]);
        var none = Made(1, NomadLevel.Off);
        for (var t = 0; t < 1800; t++)
        {
            RunGalaxy(none, 1);
            Assert.DoesNotContain(none.Events, e => e is IncidentStarted { Kind: IncidentKind.WarBand } s && none.Planets[s.Planet].Camp);
            none.Events.Clear();
        }
        Assert.Equal(0, none.NextRaid);
    }

    [Fact]
    public void The_tutorial_galaxy_is_never_raided()
    {
        var g = TutorialGalaxy.Create();
        Assert.False(g.Incidents);
        for (var t = 0; t < 1200; t++) StepGalaxy(g);
        Assert.Empty(g.Ongoing);
        Assert.DoesNotContain(g.Fleets.Values, f => f.Side == Faction.Errant && !(f.At is int at && g.Planets[at].Owner == Faction.Errant));
        Assert.Equal(0, g.NextRaid);
    }

    [Fact]
    public void A_disturbance_and_the_next_raid_time_survive_a_save_and_an_older_save_has_none()
    {
        var g = Made(2, NomadLevel.Many);
        RunGalaxy(g, 300);
        var orin = g.Planets.First(p => p.Owner is Side o && g.Factions.ContainsKey(o));
        g.Ongoing.Add(new Incident { Kind = IncidentKind.Disturbed, Planet = orin.Id, Remaining = 77 });
        Assert.True(g.NextRaid > 0);
        var back = GalaxySave.Deserialize(GalaxySave.Serialize(g))!;
        Assert.Equal(g.NextRaid, back.NextRaid);
        Assert.True(Disturbed(back, orin.Id));
        Assert.Equal(GalaxySave.Serialize(g, 0), GalaxySave.Serialize(back, 0));
        var old = System.Text.Json.Nodes.JsonNode.Parse(GalaxySave.Serialize(g))!.AsObject();
        Assert.True(old.Remove("nextRaid"));
        var loaded = GalaxySave.Deserialize(old.ToJsonString())!;
        Assert.Equal(0, loaded.NextRaid);
        StepGalaxy(loaded);
        Assert.True(loaded.NextRaid >= loaded.Time + FirstRaid);
        old["nextRaid"] = -5;
        Assert.Equal(0, GalaxySave.Deserialize(old.ToJsonString())!.NextRaid);
    }

    [Fact]
    public void A_pillage_and_a_salvage_reach_a_replica_with_their_credits()
    {
        var g = Made(1, NomadLevel.Many);
        g.Player = Faction.Klaed;
        var events = new List<GalaxyEvent>
        {
            new IncidentEnded(IncidentKind.WarBand, 3, -1, Faction.Klaed, 120),
            new IncidentEnded(IncidentKind.WarBand, 3, -1, Faction.Klaed, 60, true),
            new IncidentEnded(IncidentKind.Disturbed, 3),
        };
        using var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms)) GalaxySnapshot.Write(g, Faction.Klaed, w, events, null, default);
        var replica = new Galaxy();
        GalaxySnapshot.ReadChart(new BinaryReader(new MemoryStream(GalaxySnapshot.Chart(g))), replica);
        Assert.NotNull(GalaxySnapshot.Read(new BinaryReader(new MemoryStream(ms.ToArray())), replica));
        Assert.Equal(events, replica.Events);
    }
}
