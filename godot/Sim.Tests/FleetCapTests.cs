// The empire's fleet cap (not in the web version): a side owns no more points of ships and heroes
// than the campaign's cap lets it, its fleets and its queued orders together; production stops
// there, a side above it keeps its fleets and builds nothing, and a battle engages everything on
// its planet. Small craft weigh by the squadron they are built in.
//   FLEETCAP=1 dotnet test Sim.Tests -c Release --filter Measures_the_fleet_cap --logger "console;verbosity=detailed"
using System.Diagnostics;
using SandboxShip.Sim.Data;
using SandboxShip.Sim.Net;
using Xunit;
using Xunit.Abstractions;
using static SandboxShip.Sim.Galaxies;

namespace SandboxShip.Sim.Tests;

public class FleetCapTests(ITestOutputHelper output)
{
    static readonly Side A = Lobby.SideOf(0), D = Lobby.SideOf(1);
    const double AutoDt = 1.0 / 30;

    /// <summary>A galaxy of two sides, none of them played or thought for, a capital each, a cap of `cap`.</summary>
    static (Galaxy G, Planet Home) Quiet(FleetCap cap = FleetCap.Normal)
    {
        var g = CreateGalaxy(Faction.Klaed, [Faction.Nairan], true, errants: false, incidents: false, setup: CampaignSetup.Of(0, cap));
        g.Player = (Faction)99;
        foreach (var f in g.Factions.Values) f.AI = null;
        g.Truces.Clear();
        var home = g.Planets.First(p => p.Owner == Faction.Klaed);
        return (g, home);
    }

    /// <summary>Takes every ship and hero of a side off the map, queues included.</summary>
    static void Strip(Galaxy g, Side side)
    {
        foreach (var f in g.Fleets.Values.Where(f => f.Side == side).ToList()) g.Fleets.Remove(f.Id);
        foreach (var p in g.Planets.Where(p => p.Owner == side)) p.Units.Clear();
    }

    [Fact]
    public void Points_go_by_the_order_so_small_craft_weigh_by_the_squadron()
    {
        Assert.Equal(1, Reserves.Points(ShipClass.Fighter));
        Assert.Equal(1, Reserves.Points(ShipClass.Corvette));
        Assert.Equal(2, Reserves.Points(ShipClass.Frigate));
        Assert.Equal(4, Reserves.Points(ShipClass.Battlecruiser));
        Assert.Equal(6, Reserves.Points(ShipClass.Dreadnought));
        Assert.Equal(12, Reserves.Points(ShipClass.Titan));
        Assert.Equal(20, Reserves.Points(ShipClass.Colossus));
        // A bomber, a third of a point; a fighter a quarter; a corvette a half; a frigate two.
        Assert.Equal(Grain / 3, ShipWeight(ShipClass.Bomber));
        Assert.Equal(Grain / 3, ShipWeight(ShipClass.Scout));
        Assert.Equal(Grain / 4, ShipWeight(ShipClass.Fighter));
        Assert.Equal(Grain / 2, ShipWeight(ShipClass.Corvette));
        Assert.Equal(2 * Grain, ShipWeight(ShipClass.Frigate));
        // Whatever the squadron, an order weighs its class's points, and a squadron's size divides the grain.
        foreach (var cls in Ships.Warships)
        {
            var squad = Ships.Defs[cls].Squad ?? 1;
            Assert.Equal(0, Grain % squad);
            Assert.Equal(Reserves.Points(cls) * Grain, ShipWeight(cls) * squad);
            Assert.Equal(Reserves.Points(cls) * Grain, OrderWeight(GalaxyBuild.Ship(cls)));
        }
        // No order but a ship's or a hero's weighs anything, and no order outweighs the lowest cap.
        Assert.Equal(0, OrderWeight(GalaxyBuild.Of(GalaxyBuildKind.Mine)));
        Assert.All(Ships.Warships, c => Assert.True(Reserves.Points(c) <= Reserves.CapPoints(FleetCap.Low)));
        Assert.Equal(150, Reserves.CapPoints(FleetCap.Low));
        Assert.Equal(300, Reserves.CapPoints(FleetCap.Normal));
        Assert.Equal(500, Reserves.CapPoints(FleetCap.High));
    }

    [Fact]
    public void A_side_owns_its_fleets_in_battle_too_its_heroes_and_its_queue_and_nobody_elses()
    {
        var (g, home) = Quiet();
        Strip(g, Faction.Klaed);
        Strip(g, Faction.Nairan);
        Assert.Equal(0, FleetWeight(g, Faction.Klaed));
        var fleet = AddShipsAt(g, Faction.Klaed, home.Id, new ShipCounts { [ShipClass.Frigate] = 3, [ShipClass.Bomber] = 4, [ShipClass.Fighter] = 2 })!;
        // 3 frigates, 6; four bombers, 1 and 1/3; two fighters, a half.
        Assert.Equal(6 * Grain + 80 + 30, FleetWeight(g, Faction.Klaed));
        Assert.Equal(6 + 4 / 3.0 + 0.5, FleetPoints(g, Faction.Klaed), 6);
        // A hero weighs as his hull.
        var hero = Heroes.Of(Faction.Klaed).First().Id;
        fleet.Heroes.Add(hero);
        Assert.Equal(6 * Grain + 80 + 30 + HeroWeight(hero), FleetWeight(g, Faction.Klaed));
        // Fleets in a battle are still its side's.
        var before = FleetWeight(g, Faction.Klaed);
        fleet.BattleId = 99;
        Assert.Equal(before, FleetWeight(g, Faction.Klaed));
        // An order in a yard's queue weighs the order, a building nothing.
        Assert.True(EnqueueBuild(g, Faction.Klaed, home.Id, GalaxyBuild.Ship(ShipClass.Bomber)).Ok);
        Assert.Equal(before + Grain, FleetWeight(g, Faction.Klaed));
        Assert.True(EnqueueBuild(g, Faction.Klaed, home.Id, GalaxyBuild.Of(GalaxyBuildKind.Mine)).Ok);
        Assert.Equal(before + Grain, FleetWeight(g, Faction.Klaed));
        Assert.Equal(0, FleetWeight(g, Faction.Nairan));
    }

    [Fact]
    public void Production_stops_at_the_cap_whatever_the_credits_and_says_why()
    {
        var (g, home) = Quiet(FleetCap.Low);
        Strip(g, Faction.Klaed);
        home.Station = 3;
        var cap = Reserves.CapPoints(FleetCap.Low);
        // 140 points: one frigate fits, a battlecruiser (4) does not.
        AddShipsAt(g, Faction.Klaed, home.Id, new ShipCounts { [ShipClass.Dreadnought] = 23, [ShipClass.Frigate] = 1 });
        Assert.Equal(cap - 10, FleetPoints(g, Faction.Klaed));
        g.Factions[Faction.Klaed].Credits = 1_000_000;
        var big = GalaxyBuild.Ship(ShipClass.Dreadnought);
        Assert.True(CanBuild(g, Faction.Klaed, home.Id, GalaxyBuild.Ship(ShipClass.Battlecruiser)).Ok);
        Assert.True(CanBuild(g, Faction.Klaed, home.Id, big).Ok);
        Assert.True(EnqueueBuild(g, Faction.Klaed, home.Id, big).Ok);
        // 146 points: a battlecruiser (4) fits, a dreadnought (6) no longer.
        Assert.Equal(cap - 4, FleetPoints(g, Faction.Klaed));
        var refused = CanBuild(g, Faction.Klaed, home.Id, big);
        Assert.False(refused.Ok);
        Assert.StartsWith("Plafond de flotte atteint", refused.Reason);
        Assert.Contains("146 / 150", refused.Reason);
        Assert.True(EnqueueBuild(g, Faction.Klaed, home.Id, GalaxyBuild.Ship(ShipClass.Battlecruiser)).Ok);
        // 150 of 150: nothing more, not a frigate, not a hero; a building yes.
        foreach (var cls in new[] { ShipClass.Frigate, ShipClass.Fighter, ShipClass.Scout })
            Assert.StartsWith("Plafond de flotte atteint", CanBuild(g, Faction.Klaed, home.Id, GalaxyBuild.Ship(cls)).Reason);
        Assert.StartsWith("Plafond de flotte atteint", CanBuild(g, Faction.Klaed, home.Id, GalaxyBuild.HeroOf(Heroes.Of(Faction.Klaed).First().Id)).Reason);
        Assert.True(CanBuild(g, Faction.Klaed, home.Id, GalaxyBuild.Of(GalaxyBuildKind.Mine)).Ok || CanBuild(g, Faction.Klaed, home.Id, GalaxyBuild.Of(GalaxyBuildKind.Lab)).Ok);
        // The cap is said before the credits: nothing to save for.
        g.Factions[Faction.Klaed].Credits = 0;
        Assert.StartsWith("Plafond de flotte atteint", CanBuild(g, Faction.Klaed, home.Id, GalaxyBuild.Ship(ShipClass.Frigate)).Reason);
        // The other side is not held by it.
        var their = g.Planets.First(p => p.Owner == Faction.Nairan);
        their.Station = 1;
        g.Factions[Faction.Nairan].Credits = 10_000;
        Assert.True(CanBuild(g, Faction.Nairan, their.Id, GalaxyBuild.Ship(ShipClass.Frigate)).Ok);
        // Losses free room again.
        var fleet = FleetsAt(g, home.Id, Faction.Klaed).Single();
        fleet.Ships[ShipClass.Dreadnought] -= 2;
        g.Factions[Faction.Klaed].Credits = 1_000_000;
        Assert.True(CanBuild(g, Faction.Klaed, home.Id, GalaxyBuild.Ship(ShipClass.Frigate)).Ok);
    }

    [Fact]
    public void A_side_above_the_cap_keeps_its_fleets_and_builds_nothing_and_a_loop_waits()
    {
        var (g, home) = Quiet(FleetCap.Low);
        home.Station = 1;
        // Older saves, ships won, ships found: well past 150 points.
        AddShipsAt(g, Faction.Klaed, home.Id, new ShipCounts { [ShipClass.Battlecruiser] = 60 });
        var before = FleetsAt(g, home.Id, Faction.Klaed).Sum(f => f.Ships.Of(ShipClass.Battlecruiser));
        g.Factions[Faction.Klaed].Credits = 1_000_000;
        Assert.True(FleetPoints(g, Faction.Klaed) > Reserves.CapPoints(FleetCap.Low));
        Assert.False(EnqueueBuild(g, Faction.Klaed, home.Id, GalaxyBuild.Ship(ShipClass.Scout)).Ok);
        // A loop is allowed to be set, and builds nothing while over.
        Assert.True(SetLoop(g, Faction.Klaed, home.Id, ShipClass.Frigate, true).Ok);
        RunGalaxy(g, 60);
        Assert.Empty(home.Units);
        Assert.Equal(before, FleetsAt(g, home.Id, Faction.Klaed).Sum(f => f.Ships.Of(ShipClass.Battlecruiser)));
        // It goes on once losses bring the side back under.
        var fleet = FleetsAt(g, home.Id, Faction.Klaed).Single();
        fleet.Ships[ShipClass.Battlecruiser] = 10;
        StepGalaxy(g);
        Assert.NotEmpty(home.Units);
    }

    [Fact]
    public void Mercenaries_count_against_the_cap_as_built_ships_do()
    {
        var g = CreateGalaxy(Faction.Klaed, [Faction.Nairan], true, errants: false, incidents: false, setup: new CampaignSetup(false, false, 0, FleetCap.Low, NomadLevel.Many));
        g.Player = (Faction)99;
        var home = g.Planets.First(p => p.Owner == Faction.Klaed);
        var company = new Incident { Kind = IncidentKind.Mercenaries, Planet = home.Id, Ships = new ShipCounts { [ShipClass.Battlecruiser] = 2 }, Remaining = 100 };
        g.Ongoing.Add(company);
        g.Factions[Faction.Klaed].Credits = 1_000_000;
        Strip(g, Faction.Klaed);
        Assert.True(CanHire(g, Faction.Klaed, home.Id).Ok);
        AddShipsAt(g, Faction.Klaed, home.Id, new ShipCounts { [ShipClass.Battlecruiser] = 36 });
        // 144 + 8 is past 150.
        var r = CanHire(g, Faction.Klaed, home.Id);
        Assert.False(r.Ok);
        Assert.StartsWith("Plafond de flotte atteint", r.Reason);
    }

    [Fact]
    public void A_battle_engages_everything_on_the_planet_with_no_reserve_and_no_jump()
    {
        var ships = new ShipCounts { [ShipClass.Frigate] = 120, [ShipClass.Fighter] = 40, [ShipClass.Battlecruiser] = 10 };
        var w = Battle.CreatePlanetBattle(new BattleSide { Side = A, Race = Faction.Klaed, Ships = ships },
            new BattleSide { Side = D, Race = Faction.Nairan, Ships = new ShipCounts { [ShipClass.Frigate] = 300 } }, PlanetDefense.None, 5);
        foreach (var side in new[] { A, D })
        {
            Assert.Empty(w.Factions[side].Reserve);
        }
        Assert.Empty(w.Jumps);
        Assert.Equal(170, w.Entities.Count(e => e.Kind == EntityKind.Ship && e.Side == A && !e.Launched));
        Assert.Equal(300, w.Entities.Count(e => e.Kind == EntityKind.Ship && e.Side == D && !e.Launched));
    }

    [Fact]
    public void The_AI_never_owns_more_than_the_cap_and_keeps_spending_on_the_rest_at_it()
    {
        // Low, so that it binds; without events, whose derelict ships and mercenaries come from outside the yards.
        var g = CreateGalaxy(Faction.Klaed, [Faction.Nairan], true, 12, setup: CampaignSetup.Of(0, FleetCap.Low), errants: false, incidents: false);
        g.Player = (Faction)99;
        g.Factions[Faction.Klaed].AI = new GalaxyAIState { Difficulty = Difficulty.Normal };
        var most = 0.0;
        var capped = 0;
        var given = new Dictionary<Side, double>();
        while (g.Winner is null && g.Time < 30 * 60)
        {
            // Rich, so that credits never hold it back: only the cap can.
            foreach (var f in g.Factions.Values) f.Credits = 5_000_000;
            RunGalaxy(g, 5);
            // A planet won over brings its garrison whatever the cap says: what it brings past the cap is allowed, what the yards add is not.
            var joined = g.Events.OfType<Joined>().Select(j => j.Side).ToHashSet();
            g.Events.Clear();
            foreach (var side in g.Factions.Keys)
            {
                var points = FleetPoints(g, side);
                if (joined.Contains(side)) given[side] = Math.Max(given.GetValueOrDefault(side), points);
                most = Math.Max(most, points - Math.Max(0, given.GetValueOrDefault(side) - Reserves.CapPoints(FleetCap.Low)));
                if (points + 1 > Reserves.CapPoints(FleetCap.Low)) capped++;
            }
        }
        Assert.True(most <= Reserves.CapPoints(FleetCap.Low), $"{most} points");
        Assert.True(capped > 0, "the cap never bound: a poor test");
    }

    [Fact]
    public void A_campaign_keeps_its_fleet_cap_in_its_saves_and_its_lobby()
    {
        var lobby = Lobby.Create(LobbyMode.Campaign, 3);
        lobby.FleetCap = FleetCap.Low;
        Assert.True(lobby.Sane());
        var g = CreateGalaxy(lobby.Slots(), 4, errants: false, incidents: false, setup: lobby.Setup());
        Assert.Equal(FleetCap.Low, g.FleetCap);
        Assert.Equal(Reserves.CapPoints(FleetCap.Low), FleetCapPoints(g));
        var text = GalaxySave.Serialize(g);
        Assert.Equal(FleetCap.Low, GalaxySave.Deserialize(text)!.FleetCap);
        // A save from before the cap: normal.
        Assert.Contains("\"fleetCap\":\"low\"", text);
        Assert.Equal(FleetCap.Normal, GalaxySave.Deserialize(text.Replace(",\"fleetCap\":\"low\"", ""))!.FleetCap);
        // An unknown cap is a broken save, and a broken lobby.
        Assert.Null(GalaxySave.Deserialize(text.Replace("\"fleetCap\":\"low\"", "\"fleetCap\":\"huge\"")));
        lobby.FleetCap = (FleetCap)7;
        Assert.False(lobby.Sane());
        Assert.False(LobbySettings.Of(lobby).Sane);
        // A galaxy made without a setup, as the tests make them: normal.
        Assert.Equal(FleetCap.Normal, CreateGalaxy(Faction.Klaed, [Faction.Nairan]).FleetCap);
    }

    [Fact]
    public void A_save_above_the_cap_reads_back_whole_and_still_cannot_build()
    {
        var (g, home) = Quiet(FleetCap.Low);
        home.Station = 1;
        AddShipsAt(g, Faction.Klaed, home.Id, new ShipCounts { [ShipClass.Battlecruiser] = 50, [ShipClass.Bomber] = 7 });
        var back = GalaxySave.Deserialize(GalaxySave.Serialize(g))!;
        Assert.Equal(FleetWeight(g, Faction.Klaed), FleetWeight(back, Faction.Klaed));
        Assert.True(FleetPoints(back, Faction.Klaed) > Reserves.CapPoints(FleetCap.Low));
        back.Factions[Faction.Klaed].Credits = 1_000_000;
        Assert.StartsWith("Plafond de flotte atteint", CanBuild(back, Faction.Klaed, home.Id, GalaxyBuild.Ship(ShipClass.Scout)).Reason);
    }

    [Fact]
    public void A_battle_snapshot_carries_a_long_reserve_in_a_few_bytes_and_refuses_forged_ones()
    {
        World Held(int reserve)
        {
            var w = Battle.CreatePlanetBattle(new BattleSide { Side = A, Race = Faction.Klaed, Ships = new ShipCounts { [ShipClass.Frigate] = 5 } },
                new BattleSide { Side = D, Race = Faction.Nairan, Ships = new ShipCounts { [ShipClass.Frigate] = 4 } }, PlanetDefense.None, 5);
            for (var i = 0; i < reserve; i++) w.Factions[A].Reserve.Add(new ReserveShip(ShipClass.Fighter));
            return w;
        }
        byte[] Write(World world)
        {
            using var ms = new MemoryStream();
            using (var bw = new BinaryWriter(ms)) Snapshot.Write(world, A, bw);
            return ms.ToArray();
        }
        var bytes = Write(Held(3000));
        var replica = new World();
        Snapshot.Read(new BinaryReader(new MemoryStream(bytes)), replica);
        Assert.Equal(3000, replica.Factions[A].Reserve.Count);
        Assert.Equal(bytes, Write(replica));
        // Thousands of fighters in a few bytes: one run of a kind.
        Assert.True(bytes.Length < 4000, $"{bytes.Length} octets");
        Assert.Throws<InvalidDataException>(() => Snapshot.Read(new BinaryReader(new MemoryStream(Write(Held(Reserves.MaxReserve + 1)))), new World()));
        // The version moved with the cap's leaving the battle.
        Assert.Equal(21, Snapshot.Version);
    }

    /// <summary>
    /// The measure behind the three caps (PLAN.md): two fleets of the cap's size over a fortified planet,
    /// every ship on the field at once, as in the campaign, then three times the Normal fleet, past any cap
    /// since the rule; entities on the field and milliseconds a step.
    /// </summary>
    [Fact]
    public void Measures_the_fleet_cap()
    {
        if (Environment.GetEnvironmentVariable("FLEETCAP") is null) return;
        var seconds = double.Parse(Environment.GetEnvironmentVariable("FLEETCAP_SECONDS") ?? "90", System.Globalization.CultureInfo.InvariantCulture);
        foreach (var cap in new[] { FleetCap.Low, FleetCap.Normal, FleetCap.High }.Select(Reserves.CapPoints).Append(0))
        {
            var w = Stress.Planet(7, cap);
            var steps = new List<double>();
            var entities = new List<int>();
            var clock = new Stopwatch();
            for (var t = 0.0; t < seconds && Battle.Outcome(w, A, D) is null; t += Steps.Step)
            {
                clock.Restart();
                Steps.StepWorld(w);
                Battle.UpdateBattleAI(w, [A, D], Steps.Step);
                steps.Add(clock.Elapsed.TotalMilliseconds);
                entities.Add(w.Entities.Count);
                w.Events.Clear();
            }
            // The first seconds pay for the JIT: measured past them.
            var settled = steps.Skip(300).Order().ToList();
            var fielded = entities.Skip(300).ToList();
            output.WriteLine($"flottes de {(cap == 0 ? "trois fois la flotte de mesure" : cap + " points")} : {fielded.Average():0} entités en moyenne ({fielded.Max()} au plus), "
                + $"{settled.Average():0.00} ms par pas (médiane {settled[settled.Count / 2]:0.00}, 95e centile {settled[settled.Count * 95 / 100]:0.00}), {w.Time:0} s");
            // Then to the end, as the galaxy resolves a battle on its own: how long it takes, and how it ends.
            var auto = Stress.Planet(7, cap);
            BattleResult? result = null;
            for (var t = 0.0; result is null && t < 1800; t += AutoDt)
            {
                Steps.StepWorld(auto, AutoDt);
                Battle.UpdateBattleAI(auto, [A, D], AutoDt);
                auto.Events.Clear();
                result = Battle.Outcome(auto, A, D);
            }
            output.WriteLine($"  résolue seule : {result?.ToString() ?? "pas d'issue"} à {auto.Time:0} s (la galaxie se replie à {GalaxyRules.AutoTimeout:0} s), "
                + $"survivants {Battle.CountShips(Battle.Survivors(auto, A))} et {Battle.CountShips(Battle.Survivors(auto, D))}");
        }
    }
}
