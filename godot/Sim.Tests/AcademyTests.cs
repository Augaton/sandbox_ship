// The military academy, a building of the planet (Galaxies.AcademyLevels): three levels, dear; ships built
// there come out at rank 1 (CampaignVeteransTests); a fleet docked there can be trained, to rank 2 at the most,
// for credits and time, and stays at the planet while it lasts. A battle, a planet lost or a stop ends it
// with the price back. The command and its bounds, the snapshot and the save carry it, and the AI builds the
// academy and trains its idle fleet.
using SandboxShip.Sim.Data;
using SandboxShip.Sim.Net;
using Xunit;
using static SandboxShip.Sim.Galaxies;

namespace SandboxShip.Sim.Tests;

public class AcademyTests
{
    static readonly Side K = Faction.Klaed;
    static readonly int West = GalaxyMap.Capitals[0];
    static readonly GalaxyBuild Academy = GalaxyBuild.Of(GalaxyBuildKind.Academy);

    /// <summary>A quiet galaxy: Kla'ed at its capital, a station level 3 there, a lot of credits, nobody else moving.</summary>
    static Galaxy Quiet(int academy = 2)
    {
        var g = CreateGalaxy(Faction.Klaed, [Faction.Nairan], false, errants: false, incidents: false);
        g.Player = (Faction)99;
        foreach (var f in g.Factions.Values) f.AI = null;
        g.Truces.Clear();
        var home = g.Planets[West];
        home.Station = 3;
        home.Academy = academy;
        g.Factions[K].Credits = 1_000_000;
        return g;
    }

    static Fleet Home(Galaxy g, ShipCounts? ships = null, RankCounts? ranks = null)
    {
        foreach (var f in FleetsAt(g, West, K)) g.Fleets.Remove(f.Id);
        return AddShipsAt(g, K, West, ships ?? new ShipCounts { [ShipClass.Frigate] = 4, [ShipClass.Battlecruiser] = 2 }, ranks: ranks)!;
    }

    static RankCounts Ranks(ShipClass c, params int[] byRank)
    {
        var r = new RankCounts();
        for (var i = 0; i < byRank.Length; i++) r.Add(c, i + 1, byRank[i]);
        return r;
    }

    static void Run(Galaxy g, double seconds)
    {
        for (var t = 0.0; t < seconds; t += Step) StepGalaxy(g);
    }

    [Fact]
    public void The_academy_has_three_levels_each_dearer_each_needing_a_station_of_its_level()
    {
        var g = Quiet(0);
        var home = g.Planets[West];
        home.Station = 0;
        Assert.Equal("Station niveau 1 requise", CanBuild(g, K, West, Academy).Reason);
        var prices = new List<double>();
        for (var level = 1; level <= AcademyLevels; level++)
        {
            home.Station = level - 1;
            if (level > 1) Assert.Equal($"Station niveau {level} requise", CanBuild(g, K, West, Academy).Reason);
            home.Station = Math.Max(level, 1);
            prices.Add(BuildPrice(g, home, Academy));
            var credits = g.Factions[K].Credits;
            Assert.True(EnqueueBuild(g, K, West, Academy).Ok);
            Assert.Equal(credits - prices[^1], g.Factions[K].Credits);
            // One level at a time: the next waits for this one.
            Assert.Equal("Déjà en cours", CanBuild(g, K, West, Academy).Reason);
            Run(g, BuildTime(g, home, Academy) + 1);
            Assert.Equal(level, home.Academy);
        }
        Assert.Equal(Station.Levels.Skip(1).Take(3).Select(l => l.UpgradeCost), prices);
        Assert.Equal("Niveau maximum", CanBuild(g, K, West, Academy).Reason);
        // The names: first the building, then its improvement.
        Assert.Equal("Académie militaire", BuildName(new Planet(), Academy));
        Assert.Equal("Améliorer l'académie", BuildName(new Planet { Academy = 1 }, Academy));
    }

    [Fact]
    public void An_academy_is_ordered_on_several_planets_at_once_and_stays_through_a_capture()
    {
        var g = Quiet(0);
        var others = g.Planets.Where(p => p.Owner != K && p.Owner != Faction.Nairan).Take(2).ToList();
        foreach (var p in others) (p.Owner, p.Station) = (K, 1);
        int[] planets = [West, .. others.Select(p => p.Id)];
        var batch = EnqueueMany(g, K, planets, Academy);
        Assert.Equal((3, 3), (batch.Took, batch.Asked));
        Run(g, BuildTime(g, g.Planets[West], Academy) + 10);
        Assert.All(planets, id => Assert.Equal(1, g.Planets[id].Academy));
        // A hostile list is refused as any other build's: a build of another kind that does not exist is not read.
        Assert.False(Commands.Apply(g, K, new GalaxyCommand.EnqueueMany(new GalaxyBuild((GalaxyBuildKind)99), [West])).Ok);
        // Ground, like a lab: it changes hands with the planet.
        var p0 = others[0];
        AddShipsAt(g, Faction.Nairan, p0.Id, new ShipCounts { [ShipClass.Battlecruiser] = 30 });
        g.Fleets.Values.Where(f => f.Side == K && f.At == p0.Id).ToList().ForEach(f => g.Fleets.Remove(f.Id));
        Run(g, 120);
        Assert.True(p0.Owner == Faction.Nairan);
        Assert.Equal(1, p0.Academy);
    }

    [Fact]
    public void A_formation_climbs_each_ship_one_rank_the_price_paid_at_the_start_and_to_rank_2_at_the_most()
    {
        var g = Quiet(2);
        var f = Home(g);
        var plan = PlanTraining(g, f, g.Planets[West])!;
        Assert.Equal(6, plan.Ships);
        Assert.Equal(4, plan.Promote.Of(ShipClass.Frigate, 1));
        Assert.Equal(2, plan.Promote.Of(ShipClass.Battlecruiser, 1));
        var expected = Js.Round(4 * Data.Ships.Cost(ShipClass.Frigate, Faction.Klaed) * 0.2 + 2 * Data.Ships.Cost(ShipClass.Battlecruiser, Faction.Klaed) * 0.2);
        Assert.Equal(expected, plan.Cost);
        Assert.Equal(30, plan.Time);
        var credits = g.Factions[K].Credits;
        Assert.True(Train(g, K, f.Id).Ok);
        Assert.Equal(credits - expected, g.Factions[K].Credits);
        // Held at the planet: no order to leave, no second formation.
        Assert.Equal("Flotte en formation", SendFleet(g, f.Id, Neighbours(g, West)[0]).Reason);
        Assert.Equal("Flotte en formation", RedirectFleet(g, f.Id, Neighbours(g, West)[0]).Reason);
        Assert.Equal("Déjà en formation", CanTrain(g, K, f.Id).Reason);
        Assert.DoesNotContain(f, IdleFleets(g, K));
        Run(g, 29);
        Assert.Equal(0, f.Ranks.Total());
        Run(g, 2);
        Assert.Null(f.Training);
        Assert.Equal(4, f.Ranks.Of(ShipClass.Frigate, 1));
        Assert.Equal(2, f.Ranks.Of(ShipClass.Battlecruiser, 1));
        Assert.Contains(f, IdleFleets(g, K));
        Assert.Contains(g.Events, e => e is PlanetBuilt { What: "Stage de formation" });
        // The second climb, to rank 2, dearer and longer.
        var second = PlanTraining(g, f, g.Planets[West])!;
        Assert.Equal(6, second.Ships);
        Assert.Equal(60, second.Time);
        Expect.Greater(second.Cost, plan.Cost);
        Assert.True(Train(g, K, f.Id).Ok);
        Run(g, 61);
        Assert.Equal((0, 4, 0), (f.Ranks.Of(ShipClass.Frigate, 1), f.Ranks.Of(ShipClass.Frigate, 2), f.Ranks.Of(ShipClass.Frigate, 3)));
        // Rank 2 is the top of a formation: ranks 3 and elite are won in battle.
        Assert.Equal("Rien à former : rang 2 déjà atteint", CanTrain(g, K, f.Id).Reason);
    }

    [Fact]
    public void A_level_1_academy_reaches_rank_1_only_and_holds_fewer_ships_the_rest_wait_their_turn()
    {
        var g = Quiet(1);
        var ships = new ShipCounts { [ShipClass.Frigate] = 20, [ShipClass.Battlecruiser] = 2 };
        var f = Home(g, ships, Ranks(ShipClass.Frigate, 5));
        var plan = PlanTraining(g, f, g.Planets[West])!;
        // Room for 20 points: the rookies first (15 frigates, 30 points, are far over it), and no rank 2 at this level.
        Assert.Equal(0, plan.Promote.Total(2));
        Assert.True(plan.Cut);
        Assert.Equal(TrainRoom(1) * Grain, plan.Weight);
        Assert.Equal(10, plan.Promote.Of(ShipClass.Frigate, 1));
        Assert.Equal(0, plan.Promote.Of(ShipClass.Battlecruiser, 1));
        Assert.True(Train(g, K, f.Id).Ok);
        Run(g, 31);
        Assert.Equal(15, f.Ranks.Of(ShipClass.Frigate, 1));
        // All of one rank are done at level 1: a fleet of rank 1 has nothing left to learn there.
        var done = Home(g, new ShipCounts { [ShipClass.Frigate] = 4 }, Ranks(ShipClass.Frigate, 4));
        Assert.Equal("Rien à former à ce niveau : le niveau 2 mène au rang 2", CanTrain(g, K, done.Id).Reason);
        g.Planets[West].Academy = 2;
        Assert.True(CanTrain(g, K, done.Id).Ok);
    }

    [Fact]
    public void A_fleet_with_elites_keeps_them_and_a_mixed_one_climbs_by_one_rank_each()
    {
        var g = Quiet(3);
        var ships = new ShipCounts { [ShipClass.Frigate] = 6 };
        var f = Home(g, ships, Ranks(ShipClass.Frigate, 2, 1, 1));
        var plan = PlanTraining(g, f, g.Planets[West])!;
        // Two rookies to rank 1, two of rank 1 to rank 2, the rank 2 and the elite stay.
        Assert.Equal((2, 2), (plan.Promote.Of(ShipClass.Frigate, 1), plan.Promote.Of(ShipClass.Frigate, 2)));
        Assert.Equal(60, plan.Time);
        Assert.True(Train(g, K, f.Id).Ok);
        Run(g, 61);
        Assert.Equal((2, 3, 1), (f.Ranks.Of(ShipClass.Frigate, 1), f.Ranks.Of(ShipClass.Frigate, 2), f.Ranks.Of(ShipClass.Frigate, 3)));
        Assert.Equal(6, f.Ships.Of(ShipClass.Frigate));
    }

    [Fact]
    public void A_formation_needs_the_planet_the_academy_the_credits_and_a_fleet_of_the_issuer()
    {
        var g = Quiet(1);
        var f = Home(g);
        var price = PlanTraining(g, f, g.Planets[West])!.Cost;
        g.Factions[K].Credits = price - 1;
        Assert.Equal("Crédits insuffisants", CanTrain(g, K, f.Id).Reason);
        Assert.Null(f.Training);
        Assert.Equal(price - 1, g.Factions[K].Credits);
        g.Factions[K].Credits = price;
        g.Planets[West].Academy = 0;
        Assert.Equal("Pas d'académie", CanTrain(g, K, f.Id).Reason);
        g.Planets[West].Academy = 1;
        Assert.Equal("Flotte indisponible", CanTrain(g, Faction.Nairan, f.Id).Reason);
        Assert.Equal("Flotte indisponible", CanTrain(g, K, 99999).Reason);
        g.Planets[West].Owner = Faction.Nairan;
        Assert.Equal("Planète non contrôlée", CanTrain(g, K, f.Id).Reason);
        g.Planets[West].Owner = K;
        // A fleet on a lane is not at an academy.
        Assert.True(SendFleet(g, f.Id, Neighbours(g, West)[0]).Ok);
        Assert.Equal("Flotte indisponible", CanTrain(g, K, f.Id).Reason);
    }

    [Fact]
    public void A_battle_on_the_planet_ends_the_formation_and_gives_the_price_back()
    {
        var g = Quiet(2);
        var f = Home(g, new ShipCounts { [ShipClass.Frigate] = 4 });
        var credits = g.Factions[K].Credits;
        Assert.True(Train(g, K, f.Id).Ok);
        var paid = credits - g.Factions[K].Credits;
        Assert.True(paid > 0);
        Run(g, 10);
        // An enemy fleet arrives: the battle opens, the fleet fights as it is.
        var foe = AddShipsAt(g, Faction.Nairan, West, new ShipCounts { [ShipClass.Frigate] = 2 })!;
        g.Truces.Clear();
        Run(g, 1);
        Assert.NotEmpty(g.Battles);
        Assert.Null(f.Training);
        Assert.True(g.Factions[K].Credits >= credits);
        Assert.Equal(0, f.Ranks.Total());
        // It does not start again by itself once the battle is over.
        g.Battles.Clear();
        foreach (var fl in g.Fleets.Values) fl.BattleId = null;
        g.Fleets.Remove(foe.Id);
        Run(g, 40);
        Assert.Equal(0, f.Ranks.Total());
    }

    [Fact]
    public void A_formation_stops_with_the_price_back_when_ordered_and_when_the_planet_falls_or_the_fleet_goes()
    {
        var g = Quiet(2);
        var f = Home(g);
        var credits = g.Factions[K].Credits;
        Assert.True(Train(g, K, f.Id).Ok);
        Assert.True(StopTraining(g, K, f.Id).Ok);
        Assert.Equal(credits, g.Factions[K].Credits);
        Assert.Equal("Pas en formation", StopTraining(g, K, f.Id).Reason);
        Assert.Equal("Flotte indisponible", StopTraining(g, Faction.Nairan, f.Id).Reason);
        // The planet changes hands during it.
        Assert.True(Train(g, K, f.Id).Ok);
        g.Planets[West].Owner = Faction.Nairan;
        Run(g, 1);
        Assert.Null(f.Training);
        Assert.Equal(credits, g.Factions[K].Credits);
        Assert.Equal(0, f.Ranks.Total());
    }

    [Fact]
    public void Ships_that_join_a_fleet_in_formation_are_not_promoted_and_the_fleet_keeps_its_formation()
    {
        var g = Quiet(2);
        var f = Home(g, new ShipCounts { [ShipClass.Frigate] = 4 });
        Assert.True(Train(g, K, f.Id).Ok);
        Run(g, 5);
        // Four more come out of the yard; one of them lost before the end does not make the others fall short.
        AddShipsAt(g, K, West, new ShipCounts { [ShipClass.Frigate] = 3, [ShipClass.Support] = 1 });
        Run(g, 1);
        var here = FleetsAt(g, West, K);
        Assert.Single(here);
        Assert.Same(f, here[0]);
        Assert.NotNull(f.Training);
        f.Ships[ShipClass.Frigate] = 5;
        Run(g, 30);
        Assert.Equal(4, f.Ranks.Of(ShipClass.Frigate, 1));
        Assert.Equal(1, f.Ships.Of(ShipClass.Support));
        Assert.Equal(0, f.Ranks.Of(ShipClass.Support));
        // Losses beyond the promoted: no more ranks than ships.
        var g2 = Quiet(2);
        var f2 = Home(g2, new ShipCounts { [ShipClass.Frigate] = 4 });
        Assert.True(Train(g2, K, f2.Id).Ok);
        f2.Ships[ShipClass.Frigate] = 1;
        Run(g2, 31);
        Assert.Equal(1, f2.Ranks.Of(ShipClass.Frigate, 1));
    }

    [Fact]
    public void The_command_is_applied_for_the_issuer_s_own_fleet_only_and_goes_through_the_wire()
    {
        var g = Quiet(2);
        var f = Home(g);
        foreach (GalaxyCommand c in new GalaxyCommand[] { new GalaxyCommand.Train(7), new GalaxyCommand.StopTraining(300) })
        {
            using var ms = new MemoryStream();
            using (var w = new BinaryWriter(ms)) Commands.Write(w, c);
            var back = Commands.ReadGalaxyCommand(new BinaryReader(new MemoryStream(ms.ToArray())));
            Assert.Equal(c, back);
        }
        // Another side's fleet, a fleet that does not exist, a negative id: refused, nothing paid.
        var credits = g.Factions[K].Credits;
        Assert.False(Commands.Apply(g, Faction.Nairan, new GalaxyCommand.Train(f.Id)).Ok);
        Assert.False(Commands.Apply(g, K, new GalaxyCommand.Train(-1)).Ok);
        Assert.False(Commands.Apply(g, K, new GalaxyCommand.Train(int.MaxValue)).Ok);
        Assert.False(Commands.Apply(g, Faction.Nairan, new GalaxyCommand.StopTraining(f.Id)).Ok);
        Assert.Equal(credits, g.Factions[K].Credits);
        Assert.True(Commands.Apply(g, K, new GalaxyCommand.Train(f.Id)).Ok);
        Assert.False(Commands.Apply(g, Faction.Nairan, new GalaxyCommand.StopTraining(f.Id)).Ok);
        Assert.NotNull(f.Training);
        Assert.True(Commands.Apply(g, K, new GalaxyCommand.StopTraining(f.Id)).Ok);
        Assert.Equal(credits, g.Factions[K].Credits);
        // Cut short, a command is no command: the reader throws.
        Assert.Throws<EndOfStreamException>(() => Commands.ReadGalaxyCommand(new BinaryReader(new MemoryStream([26]))));
    }

    [Fact]
    public void A_snapshot_shows_a_fleet_its_side_s_formation_and_the_academy_s_level_to_those_who_see_the_planet()
    {
        var l = Lobby.Create(LobbyMode.Campaign, 4);
        l.Size = MapSize.Small;
        l.SetKind(l.Seats[1], SeatKind.Human, 1001);
        var g = CreateGalaxy(l.Slots(), 4, l.Layout());
        var (alice, bob) = (Lobby.SideOf(0), Lobby.SideOf(1));
        g.Player = alice;
        var home = g.Planets.First(p => p.Owner == alice);
        home.Academy = 2;
        home.Station = 3;
        g.Factions[alice].Credits = 100000;
        var f = FleetsAt(g, home.Id, alice)[0];
        Assert.True(Train(g, alice, f.Id).Ok);
        Run(g, 4);
        byte[] Bytes(Side viewer)
        {
            using var ms = new MemoryStream();
            using (var w = new BinaryWriter(ms)) GalaxySnapshot.Write(g, viewer, w, null, null, default);
            return ms.ToArray();
        }
        Galaxy Read(byte[] bytes)
        {
            var replica = new Galaxy();
            GalaxySnapshot.ReadChart(new BinaryReader(new MemoryStream(GalaxySnapshot.Chart(g))), replica);
            GalaxySnapshot.Read(new BinaryReader(new MemoryStream(bytes)), replica);
            return replica;
        }
        var mine = Read(Bytes(alice));
        Assert.Equal(2, mine.Planets[home.Id].Academy);
        var seen = mine.Fleets[f.Id].Training!;
        Assert.InRange(seen.Remaining, 20, 27);
        Assert.Equal(30, seen.Total);
        Assert.Equal(f.Training!.Cost, seen.Cost);
        // The other side sees no formation of a fleet that is not its own.
        var theirs = Read(Bytes(bob));
        Assert.Null(theirs.Fleets.GetValueOrDefault(f.Id)?.Training);
    }

    [Fact]
    public void A_save_carries_the_academy_and_a_formation_and_reads_a_forged_one_as_harmless()
    {
        var g = Quiet(3);
        var f = Home(g, new ShipCounts { [ShipClass.Frigate] = 4 });
        Assert.True(Train(g, K, f.Id).Ok);
        Run(g, 10);
        var back = GalaxySave.Deserialize(GalaxySave.Serialize(g, 1))!;
        Assert.Equal(3, back.Planets[West].Academy);
        var t = back.Fleets[f.Id].Training!;
        Assert.Equal(f.Training!.Cost, t.Cost);
        Assert.Equal(4, t.Promote.Of(ShipClass.Frigate, 1));
        // And it goes on from there.
        Run(back, 25);
        Assert.Equal(4, back.Fleets[f.Id].Ranks.Of(ShipClass.Frigate, 1));
        // A level far above the top is brought down, a forged price and time to nothing negative.
        var text = GalaxySave.Serialize(g, 1).Replace("\"academy\":3", "\"academy\":99");
        Assert.Equal(AcademyLevels, GalaxySave.Deserialize(text)!.Planets[West].Academy);
    }

    /// <summary>The AI of the other side on the classic map, its capital with a station and credits, Kla'ed passive and far.</summary>
    static Galaxy Ai(Difficulty level)
    {
        var g = CreateGalaxy(Faction.Klaed, [Faction.Nairan], true, errants: false, incidents: false);
        g.Player = Faction.Nautolan;
        g.Planets[Id("Calyx")].Owner = Faction.Nairan;
        g.Factions[Faction.Nairan].AI!.Difficulty = level;
        g.Factions[Faction.Nairan].Credits = 100000;
        return g;
    }

    static int Id(string name) => GalaxyMap.Planets.ToList().FindIndex(p => p.Name == name);

    [Fact]
    public void The_AI_builds_an_academy_once_its_fleet_is_worth_it_the_easy_AI_never()
    {
        foreach (var (level, wise) in new[] { (Difficulty.Normal, true), (Difficulty.Hard, true), (Difficulty.Easy, false) })
        {
            var g = Ai(level);
            var calyx = g.Planets[Id("Calyx")];
            calyx.Station = 2;
            foreach (var p in g.Planets.Where(p => p.Owner == Faction.Nairan)) p.Mines = p.MineSlots;
            // Too small a fleet: no academy.
            RunGalaxy(g, 0.3);
            Assert.DoesNotContain(g.Planets, p => p.Buildings.Exists(q => q.Kind == GalaxyBuildKind.Academy));
            AddShipsAt(g, Faction.Nairan, calyx.Id, new ShipCounts { [ShipClass.Battlecruiser] = 12, [ShipClass.Frigate] = 10 });
            var built = false;
            for (var t = 0.0; t < 600 && !built; t += 1)
            {
                RunGalaxy(g, 1);
                built = g.Planets.Exists(p => p.Academy > 0 || p.Buildings.Exists(q => q.Kind == GalaxyBuildKind.Academy));
            }
            Assert.Equal(wise, built);
        }
    }

    [Fact]
    public void The_AI_trains_its_idle_fleet_at_its_academy_when_it_can_pay_twice_and_stops_when_enemies_come_near()
    {
        var g = Ai(Difficulty.Normal);
        var calyx = g.Planets[Id("Calyx")];
        (calyx.Station, calyx.Academy) = (3, 2);
        // Nothing to strike, nobody near: no free planet, no enemy next door.
        foreach (var p in g.Planets.Where(p => p.Owner is null)) p.Owner = Faction.Nairan;
        foreach (var f in g.Fleets.Values.Where(f => f.Side == K).ToList()) g.Fleets.Remove(f.Id);
        var fleet = AddShipsAt(g, Faction.Nairan, calyx.Id, new ShipCounts { [ShipClass.Frigate] = 6 })!;
        g.Factions[Faction.Nairan].Credits = 100000;
        RunGalaxy(g, 6);
        Assert.NotNull(fleet.Training);
        // An enemy fleet next door: the formation ends at once and the price is back.
        var next = Neighbours(g, calyx.Id)[0];
        AddShipsAt(g, K, next, new ShipCounts { [ShipClass.Battlecruiser] = 8 });
        g.Truces.Clear();
        RunGalaxy(g, 6);
        Assert.Null(fleet.Training);
        Assert.Equal(0, fleet.Ranks.Total());
        // Too poor to pay it: it does not start.
        var poor = Ai(Difficulty.Normal);
        var c2 = poor.Planets[Id("Calyx")];
        (c2.Station, c2.Academy) = (3, 2);
        foreach (var p in poor.Planets.Where(p => p.Owner is null)) p.Owner = Faction.Nairan;
        foreach (var f in poor.Fleets.Values.Where(f => f.Side == K).ToList()) poor.Fleets.Remove(f.Id);
        var f2 = AddShipsAt(poor, Faction.Nairan, c2.Id, new ShipCounts { [ShipClass.Frigate] = 6 })!;
        poor.Factions[Faction.Nairan].Credits = PlanTraining(poor, f2, c2)!.Cost - 1;
        poor.Factions[Faction.Nairan].AI!.Timer = 0;
        RunGalaxy(poor, 0.2);
        Assert.Null(f2.Training);
        // The easy AI does not train.
        var easy = Ai(Difficulty.Easy);
        var c3 = easy.Planets[Id("Calyx")];
        (c3.Station, c3.Academy) = (3, 2);
        var f3 = AddShipsAt(easy, Faction.Nairan, c3.Id, new ShipCounts { [ShipClass.Frigate] = 6 })!;
        RunGalaxy(easy, 6);
        Assert.Null(f3.Training);
    }
}
