// Ghosts (GalaxyGhosts.cs): a detachment of one to four stealth cruisers, alone, is unseen by its enemies on the
// galaxy map, goes where it likes without a battle, does missions on enemy planets and is found out by rolls, by a
// sweep or by its own ambush; found out, it is fought by the ordinary battle, with no retreat. Autonomy, the fleet
// cap, the saves, the snapshot (an enemy never receives a ghost) and the commands are held here too.
using System.Text.Json.Nodes;
using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.Galaxies;

namespace SandboxShip.Sim.Tests;

public class GhostsTests
{
    static readonly Side K = Faction.Klaed, N = Faction.Nairan;
    static readonly int West = GalaxyMap.Capitals[0];

    /// <summary>A quiet galaxy: Kla'ed at its capital, Nairan at theirs, no fleet anywhere, no one thinking, no truce, no random event.</summary>
    static Galaxy Quiet()
    {
        var g = CreateGalaxy(Faction.Klaed, [Faction.Nairan], false, errants: false, incidents: false);
        g.Player = (Faction)99;
        foreach (var f in g.Factions.Values) f.AI = null;
        g.Truces.Clear();
        g.Fleets.Clear();
        return g;
    }

    /// <summary>A planet next to the Kla'ed capital, made the Nairan's, with a station of this level.</summary>
    static Planet Front(Galaxy g, int station = 0)
    {
        var p = g.Planets[Neighbours(g, West).First(id => g.Planets[id].Owner is null)];
        (p.Owner, p.Station) = (N, station);
        return p;
    }

    /// <summary>A planet two lanes from the Kla'ed capital (so none of its neighbours is the Kla'ed's), made the Nairan's.</summary>
    static Planet Deep(Galaxy g)
    {
        var hops = Hops(g, [West]);
        var p = g.Planets[hops.First(h => h.Value == 2 && g.Planets[h.Key].Owner is null).Key];
        p.Owner = N;
        return p;
    }

    /// <summary>A Kla'ed detachment of `n` stealth cruisers at its capital.</summary>
    static Fleet Ghost(Galaxy g, int n = 2) => AddShipsAt(g, K, West, new ShipCounts { [ShipClass.Stealth] = n })!;

    static void Run(Galaxy g, double seconds)
    {
        for (var t = 0.0; t < seconds; t += Step) StepGalaxy(g);
    }

    /// <summary>Sends the ghost to `planet` and runs until it is docked there.</summary>
    static Fleet Sneak(Galaxy g, Fleet ghost, Planet planet)
    {
        Assert.True(SendFleet(g, ghost.Id, planet.Id).Ok);
        for (var t = 0.0; t < 120 && ghost.At != planet.Id; t += Step) StepGalaxy(g);
        Assert.Equal(planet.Id, ghost.At);
        return ghost;
    }

    /// <summary>A state of the ghosts' generator whose next `draws` draws all suit `ok`.</summary>
    static long Seed(int draws, Func<double, bool> ok)
    {
        for (long s = 1; ; s++)
        {
            var state = s;
            var good = true;
            for (var i = 0; i < draws && good; i++) good = ok(Rng.ParkMiller(ref state));
            if (good) return s;
        }
    }

    /// <summary>No roll finds a ghost out in these tests: the first ten draws are high, above any risk a short stay on a modest planet runs.</summary>
    static void Unseen(Galaxy g) => g.GhostSeed = Seed(10, d => d >= 0.6);

    /// <summary>The first roll finds it out.</summary>
    static void Doomed(Galaxy g) => g.GhostSeed = Seed(1, d => d < 0.05);

    static List<T> Events<T>(Galaxy g) where T : GalaxyEvent => g.Events.OfType<T>().ToList();

    static byte[] Bytes(Galaxy g, Side viewer)
    {
        using var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms)) GalaxySnapshot.Write(g, viewer, w);
        return ms.ToArray();
    }

    static Galaxy Replica(Galaxy g, Side viewer)
    {
        var replica = new Galaxy();
        GalaxySnapshot.ReadChart(new BinaryReader(new MemoryStream(GalaxySnapshot.Chart(g))), replica);
        Assert.NotNull(GalaxySnapshot.Read(new BinaryReader(new MemoryStream(Bytes(g, viewer))), replica));
        return replica;
    }

    [Fact]
    public void A_ghost_is_one_to_four_stealth_cruisers_alone()
    {
        static Fleet Of(ShipCounts ships, params HeroId[] heroes) => new() { Ships = ships, Heroes = [.. heroes] };
        Assert.True(Of(new() { [ShipClass.Stealth] = 1 }).IsGhost);
        Assert.True(Of(new() { [ShipClass.Stealth] = GhostMax }).IsGhost);
        Assert.True(Of(new() { [ShipClass.Stealth] = 2, [ShipClass.Frigate] = 0 }).IsGhost);
        // An army of them, a ship of another class, a hero, or nothing at all, is a fleet like any other.
        Assert.False(Of(new() { [ShipClass.Stealth] = GhostMax + 1 }).IsGhost);
        Assert.False(Of(new() { [ShipClass.Stealth] = 2, [ShipClass.Frigate] = 1 }).IsGhost);
        Assert.False(Of(new() { [ShipClass.Stealth] = 2 }, new HeroId(Faction.Klaed, HeroRole.Admiral)).IsGhost);
        Assert.False(Of([]).IsGhost);
        Assert.False(Of(new() { [ShipClass.Jammer] = 1 }).IsGhost);
    }

    [Fact]
    public void The_enemy_never_sees_a_ghost_docked_or_on_a_lane_but_its_own_side_and_allies_do()
    {
        var g = Quiet();
        var third = new GalaxyFaction { Id = Faction.Nautolan, Race = Faction.Nautolan, Team = 1 };
        g.Factions[third.Id] = third;
        g.Factions[K].Team = 1;
        var front = Front(g, 1);
        var ghost = Ghost(g);
        // Docked at the enemy planet, where the enemy has eyes: unseen.
        Sneak(g, ghost, front);
        Assert.Contains(front.Id, VisiblePlanets(g, N));
        Assert.False(FleetVisible(g, N, ghost));
        Assert.True(FleetVisible(g, K, ghost));
        Assert.True(FleetVisible(g, Faction.Nautolan, ghost));
        // On a lane between two planets the enemy sees: unseen too, the planets being its eyes.
        Assert.True(SendFleet(g, ghost.Id, West).Ok);
        Run(g, 0.2);
        Assert.NotNull(ghost.To);
        Assert.False(FleetVisible(g, N, ghost));
        // At home it is no less unseen: the enemy sees the planet, not the cruisers.
        Run(g, 30);
        Assert.Equal(West, ghost.At);
        Assert.False(FleetVisible(g, N, ghost));
        // Found out, it is a fleet like any other, seen where its enemy has eyes.
        Sneak(g, ghost, front);
        ghost.Revealed = true;
        Assert.True(FleetVisible(g, N, ghost));
        // A fleet of any other make is seen as ever.
        var plain = AddShipsAt(g, K, West, new ShipCounts { [ShipClass.Stealth] = 2, [ShipClass.Frigate] = 1 })!;
        Assert.True(FleetVisible(g, N, plain) == VisiblePlanets(g, N).Contains(West));
    }

    [Fact]
    public void A_ghost_sees_nothing_of_its_own_but_a_spy_mission_lets_its_side_know_the_planet()
    {
        var g = Quiet();
        Unseen(g);
        var deep = Deep(g);
        var ghost = Sneak(g, Ghost(g), deep);
        // The planet is not a neighbour of any of its side's: no eyes there but the ghost's, which give none.
        Assert.DoesNotContain(deep.Id, VisiblePlanets(g, K));
        Assert.False(Known(g, K, deep));
        Assert.True(StartMission(g, K, ghost.Id, GhostMission.Spy).Ok);
        Run(g, 9);
        Assert.False(Spied(g, K, deep.Id));
        Run(g, 2);
        Assert.True(Spied(g, K, deep.Id));
        Assert.True(Known(g, K, deep));
        Assert.Contains(deep.Id, VisiblePlanets(g, K));
        Assert.Equal(GhostMission.None, ghost.Mission);
        var done = Assert.Single(Events<GhostMissionDone>(g));
        Assert.Equal((deep.Id, K, GhostMission.Spy), (done.PlanetId, done.Side, done.Mission));
        // The enemy neither learns it nor gains from it.
        Assert.False(Spied(g, N, deep.Id));
        // It lasts two minutes, then is gone.
        Run(g, IntelTime + 1);
        Assert.False(Spied(g, K, deep.Id));
        Assert.DoesNotContain(deep.Id, VisiblePlanets(g, K));
    }

    [Fact]
    public void A_snapshot_never_carries_an_enemy_ghost_nor_what_it_did_in_secret()
    {
        var g = Quiet();
        Unseen(g);
        var front = Front(g, 1);
        var deep = Deep(g);
        var docked = Sneak(g, Ghost(g, 3), front);
        var moving = Ghost(g, 1);
        Assert.True(SendFleet(g, moving.Id, deep.Id).Ok);
        Run(g, 0.5);
        Assert.NotNull(moving.To);
        // On its lane, its own side's replica has it with its route, the enemy's has no trace of it.
        var early = Replica(g, K).Fleets[moving.Id];
        Assert.Equal(moving.To, early.To);
        Assert.Equal(moving.Path, early.Path);
        Assert.DoesNotContain(Replica(g, N).Fleets.Values, f => f.Side == K);
        Assert.True(StartMission(g, K, docked.Id, GhostMission.SabotageShields).Ok);
        Run(g, 21);
        Assert.True(Weakened(g, front.Id));
        // The enemy's replica holds no fleet of the Kla'ed, no sabotage of their shields, no word of the mission.
        var enemy = Replica(g, N);
        Assert.DoesNotContain(enemy.Fleets.Values, f => f.Side == K);
        Assert.Empty(enemy.Sabotages);
        Assert.Empty(enemy.Events.OfType<GhostMissionDone>());
        // Its own side's has both, with their state.
        var own = Replica(g, K);
        Assert.Equal(2, own.Fleets.Values.Count(f => f.Side == K && f.IsGhost));
        Assert.Contains(own.Sabotages, s => s.Kind == SabotageKind.Shields && s.Planet == front.Id && s.By == K);
        Assert.Contains(own.Events, e => e is GhostMissionDone { Mission: GhostMission.SabotageShields });
        Assert.Equal(GhostMission.None, own.Fleets[moving.Id].Mission);
        // The ghost at the planet it works at tells its owner what it does and what the planet can see.
        Assert.Equal(GhostMission.None, own.Fleets[docked.Id].Mission);
        Assert.Equal(front.Station, own.Fleets[docked.Id].Detection);
        // A replica writes back the very bytes it was read from, a ghost's state included.
        static byte[] Written(Galaxy x, Side viewer)
        {
            using var ms = new MemoryStream();
            using (var w = new BinaryWriter(ms)) GalaxySnapshot.Write(x, viewer, w, []);
            return ms.ToArray();
        }
        Assert.Equal(Written(g, K), Written(own, K));
        Assert.Equal(Written(g, N), Written(enemy, N));
        // A ghost found out is seen by its enemy, as a fleet of any kind.
        docked.Revealed = true;
        var found = Replica(g, N);
        Assert.True(found.Fleets[docked.Id].Revealed);
        Assert.Equal(3, found.Fleets[docked.Id].Ships.Of(ShipClass.Stealth));
    }

    [Fact]
    public void A_ghost_on_an_enemy_planet_starts_no_battle_and_no_interception_meets_it()
    {
        var g = Quiet();
        Unseen(g);
        var front = Front(g, 2);
        front.Platforms = 3;
        AddShipsAt(g, N, front.Id, new ShipCounts { [ShipClass.Frigate] = 4 });
        Sneak(g, Ghost(g), front);
        Run(g, 9);
        Assert.Empty(g.Battles);
        Assert.Equal(N, front.Owner);
        Assert.Null(front.Occupation);
    }

    [Fact]
    public void A_ghost_meeting_a_fleet_head_on_goes_by_and_a_fleet_passes_a_planet_where_an_enemy_ghost_sits()
    {
        var g = Quiet();
        var next = Neighbours(g, West).First(id => g.Planets[id].Owner is null);
        var runner = AddShipsAt(g, N, next, new ShipCounts { [ShipClass.Frigate] = 2 })!;
        var ghost = Ghost(g, 2);
        Assert.True(SendFleet(g, ghost.Id, next).Ok);
        Assert.True(SendFleet(g, runner.Id, West).Ok);
        Run(g, 40);
        Assert.DoesNotContain(g.Battles, b => b.Lane is not null);
        Assert.Equal(next, ghost.At);
        // The control: a fleet of frigates in its place meets the runner on the lane.
        var control = Quiet();
        var cr = AddShipsAt(control, N, next, new ShipCounts { [ShipClass.Frigate] = 2 })!;
        var cf = AddShipsAt(control, K, West, new ShipCounts { [ShipClass.Frigate] = 2 })!;
        Assert.True(SendFleet(control, cf.Id, next).Ok);
        Assert.True(SendFleet(control, cr.Id, West).Ok);
        for (var t = 0.0; t < 40 && !control.Battles.Exists(b => b.Lane is not null); t += Step) StepGalaxy(control);
        Assert.Contains(control.Battles, b => b.Lane is not null);
        // A fleet that comes to a planet where an unseen enemy sits is not stopped by it, nor does it fight.
        var pass = Quiet();
        var between = Neighbours(pass, West).First(id => pass.Planets[id].Owner is null);
        var beyond = Hops(pass, [West]).First(h => h.Value == 2 && FindPath(pass, West, h.Key)![0] == between).Key;
        AddShipsAt(pass, N, between, new ShipCounts { [ShipClass.Stealth] = 2 });
        var walker = AddShipsAt(pass, K, West, new ShipCounts { [ShipClass.Frigate] = 2 })!;
        Assert.True(SendFleet(pass, walker.Id, beyond).Ok);
        Run(pass, 40);
        Assert.Empty(pass.Battles);
        Assert.Equal(beyond, walker.At);
    }

    [Fact]
    public void On_neutral_ground_a_ghost_takes_nothing_and_is_never_found_out()
    {
        var g = Quiet();
        Doomed(g);
        var neutral = g.Planets[Neighbours(g, West).First(id => g.Planets[id].Owner is null)];
        var ghost = Sneak(g, Ghost(g), neutral);
        // Away from its side's ground it spends its autonomy, but no roll is ever drawn.
        Run(g, 30);
        Assert.Null(neutral.Owner);
        Assert.Null(neutral.Occupation);
        Assert.False(ghost.Revealed);
        Assert.Empty(Events<GhostSpotted>(g));
        Assert.Equal(0, ghost.Detection);
        Assert.False(StartMission(g, K, ghost.Id, GhostMission.Spy).Ok);
        Assert.Equal("Pas en territoire ennemi", StartMission(g, K, ghost.Id, GhostMission.Spy).Reason);
        // A lone fleet of five of them is no ghost: it takes the planet as any fleet does.
        var army = AddShipsAt(g, K, West, new ShipCounts { [ShipClass.Stealth] = GhostMax + 1 })!;
        var second = g.Planets[Neighbours(g, West).Where(id => id != neutral.Id).First(id => g.Planets[id].Owner is null)];
        Assert.True(SendFleet(g, army.Id, second.Id).Ok);
        Run(g, 30);
        Assert.Equal(K, second.Owner);
    }

    [Fact]
    public void The_risk_is_six_percent_a_point_of_detection_four_a_step_and_the_mission_s_up_to_ninety_five()
    {
        Assert.Equal(0.26, Risk(3, 2, GhostMission.None), 9);
        Assert.Equal(0.02, Risk(0, 0, GhostMission.Spy), 9);
        Assert.Equal(0.05 + 0.04 * 3, Risk(0, 3, GhostMission.SabotageProduction), 9);
        Assert.Equal(0.07, Risk(0, 0, GhostMission.SabotageShields), 9);
        Assert.Equal(0.10, Risk(0, 0, GhostMission.Plunder), 9);
        Assert.Equal(0, Risk(0, 0, GhostMission.Ambush), 9);
        Assert.Equal(RiskCap, Risk(8, 30, GhostMission.Plunder), 9);
        // What a planet detects: its station's level, and one each for platforms, an ion cannon, a lab.
        Assert.Equal(0, Detection(new Planet()));
        Assert.Equal(3, Detection(new Planet { Station = 3, Platforms = 9 }) - 1);
        Assert.Equal(7, Detection(new Planet { Station = 4, Platforms = 1, IonCannon = 2, Lab = 1 }));
        // The first step on a planet is safe: nothing to fear until the end of the second.
        var g = Quiet();
        var front = Front(g, 4);
        (front.Platforms, front.IonCannon, front.Lab) = (2, 1, 1);
        Doomed(g);
        var ghost = Sneak(g, Ghost(g), front);
        var arrived = ghost.ArrivedAt;
        Assert.Equal(7, Detection(front));
        Assert.Equal(0, NextRisk(g, ghost, GhostMission.Plunder));
        while (Events<GhostSpotted>(g).Count == 0 && g.Time < arrived + 60) StepGalaxy(g);
        var spotted = Assert.Single(Events<GhostSpotted>(g));
        Assert.Equal((front.Id, K, N, false), (spotted.PlanetId, spotted.Intruder, spotted.Owner, spotted.Swept));
        Assert.InRange(g.Time - arrived, 19.9, 20.3);
        Assert.Equal(7 * 0.06 + 2 * 0.04, Risk(front.Station + 3, 2, GhostMission.None), 9);
    }

    [Fact]
    public void A_ghost_found_out_is_fought_by_the_ordinary_battle_with_no_retreat()
    {
        var g = Quiet();
        Doomed(g);
        var front = Front(g, 4);
        var ghost = Sneak(g, Ghost(g), front);
        while (g.Battles.Count == 0 && g.Time < ghost.ArrivedAt + 60) StepGalaxy(g);
        var battle = Assert.Single(g.Battles);
        Assert.Equal((K, N, front.Id, true), (battle.Attacker, battle.Defender, battle.PlanetId, battle.NoRetreat));
        Assert.Null(battle.Lane);
        Assert.True(ghost.Revealed);
        Assert.Equal(battle.Id, ghost.BattleId);
        // No order falls the ghost back, from anyone.
        var retreat = Commands.Apply(g, K, new GalaxyCommand.Retreat(battle.Id));
        Assert.False(retreat.Ok);
        Assert.StartsWith("Pas de retraite", retreat.Reason);
        Assert.Single(g.Battles);
        // The planet's owner has no retreat to give either, ghost or not: the order is the attacker's.
        Assert.False(Commands.Apply(g, N, new GalaxyCommand.Retreat(battle.Id)).Ok);
        Assert.Single(g.Battles);
        // The battle is told to both teams and carries the flag on the wire; the victim learns of the intruder.
        Assert.True(Replica(g, K).Battles.Single().NoRetreat);
        var victim = Replica(g, N);
        Assert.True(victim.Battles.Single().NoRetreat);
        Assert.Contains(victim.Events, e => e is GhostSpotted { Owner: var o, Intruder: var i } && (o, i) == (N, K));
        // The planet's guard wins: a station 4 against two cruisers.
        for (var t = 0.0; t < 900 && g.Battles.Count > 0; t += Step) StepGalaxy(g);
        Assert.Empty(g.Battles);
        Assert.Equal(N, front.Owner);
        Assert.DoesNotContain(g.Fleets.Values, f => f.Side == K);
        Assert.Equal(BattleResult.Defender, Events<BattleEnded>(g).Last().Result);
    }

    [Fact]
    public void A_battle_that_is_no_ghost_s_keeps_its_retreat()
    {
        var g = Quiet();
        var front = Front(g, 1);
        var army = AddShipsAt(g, K, West, new ShipCounts { [ShipClass.Frigate] = 3 })!;
        Assert.True(SendFleet(g, army.Id, front.Id).Ok);
        for (var t = 0.0; t < 60 && g.Battles.Count == 0; t += Step) StepGalaxy(g);
        var battle = Assert.Single(g.Battles);
        Assert.False(battle.NoRetreat);
        Assert.True(Commands.Apply(g, K, new GalaxyCommand.Retreat(battle.Id)).Ok);
    }

    [Fact]
    public void A_small_garrison_can_lose_to_a_ghost_that_wins_takes_the_planet()
    {
        var g = Quiet();
        g.Player = K;
        Unseen(g);
        var front = Front(g, 0);
        AddShipsAt(g, N, front.Id, new ShipCounts { [ShipClass.Scout] = 1 });
        var ghost = Sneak(g, Ghost(g, 3), front);
        Assert.True(StartMission(g, K, ghost.Id, GhostMission.Ambush).Ok);
        Assert.True(ghost.Revealed);
        Run(g, 1);
        var fight = Assert.Single(g.Battles);
        Choose(g, K, fight.Id, BattleStatus.Auto);
        for (var t = 0.0; t < 900 && g.Battles.Count > 0; t += Step) StepGalaxy(g);
        Assert.Empty(g.Battles);
        Assert.Equal(K, front.Owner);
        Assert.Equal(BattleResult.Attacker, Events<BattleEnded>(g).Last().Result);
        // The survivors are on the planet now as a ghost of the side that holds it, cover whole again.
        var left = Assert.Single(FleetsAt(g, front.Id, K));
        Assert.False(left.Revealed);
        Assert.True(left.IsGhost);
    }

    [Fact]
    public void An_ambush_strikes_first_the_defenders_start_with_half_their_shields()
    {
        var g = Quiet();
        g.Player = K;
        Unseen(g);
        var front = Front(g, 2);
        AddShipsAt(g, N, front.Id, new ShipCounts { [ShipClass.Frigate] = 2 });
        var ghost = Sneak(g, Ghost(g, 4), front);
        Assert.True(StartMission(g, K, ghost.Id, GhostMission.Ambush).Ok);
        Run(g, 0.2);
        var battle = Assert.Single(g.Battles);
        var defenders = battle.World.Entities.Where(e => e.Side == N && e.MaxShield > 0 && e.Kind != EntityKind.Hardpoint).ToList();
        Assert.NotEmpty(defenders);
        Assert.All(defenders, e => Assert.Equal(e.MaxShield * 0.5, e.Shield, 3));
        Assert.All(battle.World.Entities.Where(e => e.Side == K && e.Kind == EntityKind.Ship), e => Assert.Equal(e.MaxShield, e.Shield, 3));
    }

    [Fact]
    public void Sabotaged_shields_start_a_battle_on_that_planet_at_forty_percent_for_two_minutes()
    {
        var g = Quiet();
        g.Player = K;
        Unseen(g);
        var front = Front(g, 2);
        var ghost = Sneak(g, Ghost(g, 2), front);
        Assert.True(StartMission(g, K, ghost.Id, GhostMission.SabotageShields).Ok);
        Run(g, 21);
        Assert.True(Weakened(g, front.Id));
        // The planet's owner learns nothing of it.
        Assert.Empty(Events<PlanetSabotaged>(g));
        var attack = AddShipsAt(g, K, West, new ShipCounts { [ShipClass.Frigate] = 6 })!;
        Assert.True(SendFleet(g, attack.Id, front.Id).Ok);
        for (var t = 0.0; t < 60 && g.Battles.Count == 0; t += Step) StepGalaxy(g);
        var battle = Assert.Single(g.Battles);
        var station = battle.World.Entities.First(e => e.Side == N && e.Kind == EntityKind.Structure && e.MaxShield > 0);
        Assert.Equal(station.MaxShield * (1 - WeakenShare), station.Shield, 3);
        // Without the sabotage the same planet's structures start whole.
        var control = Quiet();
        control.Player = K;
        var cf = Front(control, 2);
        var a2 = AddShipsAt(control, K, West, new ShipCounts { [ShipClass.Frigate] = 6 })!;
        Assert.True(SendFleet(control, a2.Id, cf.Id).Ok);
        for (var t = 0.0; t < 60 && control.Battles.Count == 0; t += Step) StepGalaxy(control);
        var whole = Assert.Single(control.Battles).World.Entities.First(e => e.Side == N && e.Kind == EntityKind.Structure && e.MaxShield > 0);
        Assert.Equal(whole.MaxShield, whole.Shield, 3);
        // And two minutes on, the weakness is gone.
        var later = Quiet();
        Unseen(later);
        var lf = Front(later, 2);
        var lg = Sneak(later, Ghost(later, 2), lf);
        Assert.True(StartMission(later, K, lg.Id, GhostMission.SabotageShields).Ok);
        Run(later, 20 + WeakenTime + 1);
        Assert.False(Weakened(later, lf.Id));
    }

    [Fact]
    public void Sabotaged_production_builds_nothing_for_ninety_seconds_and_its_owner_is_told()
    {
        var g = Quiet();
        Unseen(g);
        var front = Front(g, 1);
        var item = new GalaxyQueueItem { Kind = GalaxyBuildKind.Ship, Cls = ShipClass.Frigate, Remaining = 900, Total = 900 };
        front.Units.Add(item);
        var ghost = Sneak(g, Ghost(g), front);
        Assert.True(StartMission(g, K, ghost.Id, GhostMission.SabotageProduction).Ok);
        Run(g, 19);
        var before = item.Remaining;
        Assert.True(before < 900 - 20);
        Run(g, 2);
        Assert.True(Halted(g, front.Id));
        var sabotaged = Assert.Single(Events<PlanetSabotaged>(g));
        Assert.Equal((front.Id, N, GhostMission.SabotageProduction), (sabotaged.PlanetId, sabotaged.Owner, sabotaged.Mission));
        var halted = item.Remaining;
        Run(g, 60);
        Assert.Equal(halted, item.Remaining, 6);
        Run(g, HaltTime - 60 + 5);
        Assert.False(Halted(g, front.Id));
        Assert.True(item.Remaining < halted);
        // The planet's owner hears of it and the ghost's side of its mission; a third side of neither.
        var third = Replica(g, N);
        Assert.Contains(third.Events, e => e is PlanetSabotaged);
        Assert.DoesNotContain(third.Events, e => e is GhostMissionDone);
        Assert.Contains(Replica(g, K).Events, e => e is GhostMissionDone);
        Assert.DoesNotContain(Replica(g, K).Events, e => e is PlanetSabotaged);
    }

    [Fact]
    public void A_plunder_takes_a_minute_of_the_planet_s_income_no_more_than_its_owner_holds()
    {
        var g = Quiet();
        Unseen(g);
        var front = Front(g, 1);
        g.Factions[N].Credits = 10_000;
        g.Factions[K].Credits = 0;
        var stake = RaidStake(g, front);
        Assert.True(stake >= RaidFloor);
        var ghost = Sneak(g, Ghost(g), front);
        Assert.True(StartMission(g, K, ghost.Id, GhostMission.Plunder).Ok);
        Run(g, 31);
        var done = Assert.Single(Events<GhostMissionDone>(g));
        Assert.Equal(stake, done.Credits);
        Assert.InRange(g.Factions[K].Credits, stake, stake + 1 + 60 * IncomeOf(g, K));
        Assert.InRange(g.Factions[N].Credits, 10_000 - stake, 10_000 - stake + 1 + 60 * IncomeOf(g, N));
        Assert.Equal(stake, Assert.Single(Events<PlanetSabotaged>(g)).Credits);
        // A poor owner is plundered of what it has, an empty treasury not at all.
        var poor = Quiet();
        Unseen(poor);
        var pf = Front(poor, 1);
        // Nothing comes in meanwhile: the Nairan hold 30 credits and no more.
        foreach (var planet in poor.Planets.Where(p => p.Owner == N)) (planet.Income, planet.Station, planet.Mines) = (0, planet.Id == pf.Id ? 1 : 0, 0);
        pf.Station = 0;
        poor.Factions[N].Credits = 30;
        var pg = Sneak(poor, Ghost(poor), pf);
        Assert.True(StartMission(poor, K, pg.Id, GhostMission.Plunder).Ok);
        Run(poor, 31);
        Assert.Equal(30, Assert.Single(Events<GhostMissionDone>(poor)).Credits);
        Assert.Equal(0, poor.Factions[N].Credits, 6);
        poor.Factions[N].Credits = 0;
        Assert.Equal("Trésor vide", StartMission(poor, K, pg.Id, GhostMission.Plunder).Reason);
    }

    [Fact]
    public void A_mission_is_ordered_changed_cancelled_and_lost_on_leaving()
    {
        var g = Quiet();
        Unseen(g);
        var front = Front(g, 1);
        var ghost = Ghost(g);
        // Not docked at an enemy planet: no mission.
        Assert.False(StartMission(g, K, ghost.Id, GhostMission.Spy).Ok);
        Sneak(g, ghost, front);
        Assert.True(StartMission(g, K, ghost.Id, GhostMission.Plunder).Ok);
        Assert.Equal(GhostMission.Plunder, ghost.Mission);
        Run(g, 10);
        Assert.InRange(MissionLeft(g, ghost), MissionTime(GhostMission.Plunder) - 10.3, MissionTime(GhostMission.Plunder) - 9.9);
        Assert.True(StartMission(g, K, ghost.Id, GhostMission.Spy).Ok);
        Assert.Equal(GhostMission.Spy, ghost.Mission);
        Assert.True(StartMission(g, K, ghost.Id, GhostMission.None).Ok);
        Assert.Equal(GhostMission.None, ghost.Mission);
        Run(g, 40);
        Assert.Empty(Events<GhostMissionDone>(g));
        // Another side's fleet, a fleet that is no ghost, one found out: refused.
        Assert.False(Commands.Apply(g, N, new GalaxyCommand.Mission(ghost.Id, GhostMission.Spy)).Ok);
        Assert.False(Commands.Apply(g, K, new GalaxyCommand.Mission(ghost.Id, (GhostMission)77)).Ok);
        Assert.False(Commands.Apply(g, K, new GalaxyCommand.Mission(-5, GhostMission.Spy)).Ok);
        ghost.Revealed = true;
        Assert.Equal("Détachement repéré", StartMission(g, K, ghost.Id, GhostMission.Spy).Reason);
        ghost.Revealed = false;
        Assert.True(Commands.Apply(g, K, new GalaxyCommand.Mission(ghost.Id, GhostMission.Spy)).Ok);
        // Leaving ends it.
        Assert.True(SendFleet(g, ghost.Id, West).Ok);
        Assert.Equal(GhostMission.None, ghost.Mission);
        var plain = AddShipsAt(g, K, West, new ShipCounts { [ShipClass.Stealth] = 1, [ShipClass.Frigate] = 1 })!;
        Assert.False(plain.IsGhost);
        Assert.Equal("Pas un détachement furtif", StartMission(g, K, plain.Id, GhostMission.Spy).Reason);
    }

    [Fact]
    public void Autonomy_runs_out_away_from_home_and_the_ghost_comes_back_its_mission_lost()
    {
        var g = Quiet();
        Unseen(g);
        var front = Front(g, 0);
        var ghost = Ghost(g);
        Assert.Equal(GhostAutonomy, AutonomyLeft(g, ghost));
        Assert.True(SendFleet(g, ghost.Id, front.Id).Ok);
        Run(g, 0.3);
        var left = g.Time;
        // On its side's ground it spends nothing: a lane between two planets of its own.
        Assert.NotNull(ghost.AwaySince);
        while (ghost.At != front.Id) StepGalaxy(g);
        // A mission begun late is lost with the recall: thirty seconds of plunder, begun with twenty left.
        g.Factions[N].Credits = 1000;
        while (AutonomyLeft(g, ghost) > 20) StepGalaxy(g);
        Assert.True(StartMission(g, K, ghost.Id, GhostMission.Plunder).Ok);
        while (Events<GhostRecalled>(g).Count == 0 && g.Time < left + 80) StepGalaxy(g);
        var recalled = Assert.Single(Events<GhostRecalled>(g));
        Assert.Equal((K, front.Id), (recalled.Side, recalled.PlanetId));
        Assert.InRange(g.Time - left, GhostAutonomy - 1, GhostAutonomy + 1);
        Assert.Equal(GhostMission.None, ghost.Mission);
        Assert.NotNull(ghost.To);
        Assert.Equal(West, ghost.Path.Count > 0 ? ghost.Path[^1] : ghost.To);
        // Home again, it is whole again.
        Run(g, 10);
        Assert.Equal(West, ghost.At);
        Run(g, 1);
        Assert.Null(ghost.AwaySince);
        Assert.Equal(GhostAutonomy, AutonomyLeft(g, ghost));
        // No second recall for the one lane home.
        Assert.Single(Events<GhostRecalled>(g));
    }

    [Fact]
    public void An_allied_planet_is_home_to_a_ghost_and_costs_it_no_autonomy()
    {
        var g = Quiet();
        Unseen(g);
        // A third camp of the Kla'ed's team holds a planet beside their capital; the Nairan are at war with both.
        g.Factions[Faction.Nautolan] = new GalaxyFaction { Id = Faction.Nautolan, Race = Faction.Nautolan, Team = 1 };
        g.Factions[K].Team = 1;
        var ally = g.Planets[Neighbours(g, West).First(id => g.Planets[id].Owner is null)];
        ally.Owner = Faction.Nautolan;
        var ghost = Sneak(g, Ghost(g), ally);
        Run(g, 90);
        Assert.Null(ghost.AwaySince);
        Assert.Empty(Events<GhostRecalled>(g));
        // And no risk there either: those are friends.
        Assert.False(ghost.Revealed);
    }

    [Fact]
    public void A_sweep_costs_credits_and_finds_out_every_enemy_ghost_docked_there_for_sure()
    {
        var g = Quiet();
        Unseen(g);
        var front = Front(g, 3);
        g.Factions[N].Credits = 500;
        var ghost = Sneak(g, Ghost(g, 2), front);
        Assert.Equal("Planète non contrôlée", Sweep(g, K, front.Id).Reason);
        Assert.False(Commands.Apply(g, K, new GalaxyCommand.Sweep(front.Id)).Ok);
        Assert.False(Commands.Apply(g, N, new GalaxyCommand.Sweep(9999)).Ok);
        g.Factions[N].Credits = 500;
        Assert.True(Commands.Apply(g, N, new GalaxyCommand.Sweep(front.Id)).Ok);
        Assert.Equal(500 - SweepCost, g.Factions[N].Credits);
        Assert.True(ghost.Revealed);
        var swept = Assert.Single(Events<GhostSwept>(g));
        Assert.Equal((front.Id, N, 1), (swept.PlanetId, swept.Side, swept.Found));
        var spotted = Assert.Single(Events<GhostSpotted>(g));
        Assert.True(spotted.Swept);
        Assert.True(FleetVisible(g, N, ghost));
        // Fought at once, by the ordinary battle.
        Run(g, 0.2);
        var battle = Assert.Single(g.Battles);
        Assert.True(battle.NoRetreat);
        // A sweep of an empty planet is paid all the same, and finds nothing; too poor, it is refused.
        var other = Quiet();
        var of = Front(other, 1);
        other.Factions[N].Credits = SweepCost;
        Assert.True(Sweep(other, N, of.Id).Ok);
        Assert.Equal(0, Assert.Single(Events<GhostSwept>(other)).Found);
        Assert.Equal("Crédits insuffisants", Sweep(other, N, of.Id).Reason);
    }

    [Fact]
    public void A_sweep_leaves_a_ghost_of_an_ally_and_a_ghost_elsewhere_alone()
    {
        var g = Quiet();
        Unseen(g);
        g.Factions[N].Credits = 1000;
        var front = Front(g, 1);
        var elsewhere = g.Planets[Neighbours(g, West).Where(id => id != front.Id).First(id => g.Planets[id].Owner is null)];
        var away = Ghost(g, 1);
        Sneak(g, away, elsewhere);
        var docked = Ghost(g, 1);
        Sneak(g, docked, front);
        Assert.True(Sweep(g, N, front.Id).Ok);
        Assert.True(docked.Revealed);
        Assert.False(away.Revealed);
        // An ally's ghost at the sweeper's planet is no intruder.
        var team = Quiet();
        team.Factions[Faction.Nautolan] = new GalaxyFaction { Id = Faction.Nautolan, Race = Faction.Nautolan, Team = 2 };
        team.Factions[N].Team = 2;
        team.Factions[N].Credits = 1000;
        var tf = Front(team, 1);
        var friend = AddShipsAt(team, Faction.Nautolan, tf.Id, new ShipCounts { [ShipClass.Stealth] = 1 })!;
        Assert.True(Sweep(team, N, tf.Id).Ok);
        Assert.False(friend.Revealed);
        Assert.Equal(0, Assert.Single(Events<GhostSwept>(team)).Found);
    }

    [Fact]
    public void A_ghost_at_home_fights_with_its_planet_like_any_fleet_and_merges_with_the_others()
    {
        var g = Quiet();
        var ghost = Ghost(g, 3);
        var planet = g.Planets[West];
        Assert.False(Lurking(g, ghost));
        // A fleet of frigates joins it: they are one fleet, no ghost any more.
        var merged = AddShipsAt(g, K, West, new ShipCounts { [ShipClass.Frigate] = 2 })!;
        Assert.Same(ghost, merged);
        Assert.False(ghost.IsGhost);
        // An attack on the planet meets the cruisers: they fight in its defense.
        var g2 = Quiet();
        var home = Ghost(g2, 4);
        var foe = AddShipsAt(g2, N, Neighbours(g2, West)[0], new ShipCounts { [ShipClass.Frigate] = 3 })!;
        Assert.True(SendFleet(g2, foe.Id, West).Ok);
        for (var t = 0.0; t < 60 && g2.Battles.Count == 0; t += Step) StepGalaxy(g2);
        var battle = Assert.Single(g2.Battles);
        Assert.Equal(battle.Id, home.BattleId);
        Assert.NotNull(planet);
    }

    [Fact]
    public void Ghosts_on_enemy_ground_stay_apart_and_new_ships_never_join_them()
    {
        var g = Quiet();
        Unseen(g);
        var front = Front(g, 0);
        var one = Sneak(g, Ghost(g, 1), front);
        var two = Sneak(g, Ghost(g, 3), front);
        Run(g, 1);
        // Four cruisers on the one planet make no army: two ghosts, each its own.
        Assert.Equal(2, g.Fleets.Values.Count(f => f.Side == K && f.At == front.Id));
        Assert.True(one.IsGhost && two.IsGhost);
        Assert.Null(AddShipsAt(g, K, front.Id, new ShipCounts(), null));
        var landed = AddShipsAt(g, K, front.Id, new ShipCounts { [ShipClass.Frigate] = 1 })!;
        Assert.NotSame(one, landed);
        Assert.NotSame(two, landed);
    }

    [Fact]
    public void A_ghost_counts_against_the_fleet_cap_like_any_ship()
    {
        var g = Quiet();
        var before = FleetWeight(g, K);
        Ghost(g, 3);
        Assert.Equal(before + 3 * ShipWeight(ShipClass.Stealth), FleetWeight(g, K));
        Assert.Equal(2 * Grain, ShipWeight(ShipClass.Stealth));
        // At the cap, a stealth cruiser is refused as another ship.
        g.FleetCap = FleetCap.Low;
        var cap = (long)FleetCapPoints(g) * Grain;
        var big = AddShipsAt(g, K, West, new ShipCounts { [ShipClass.Frigate] = (int)((cap - FleetWeight(g, K)) / ShipWeight(ShipClass.Frigate)) })!;
        g.Planets[West].Station = 3;
        g.Factions[K].Credits = 100_000;
        Assert.NotNull(big);
        Assert.False(EnqueueBuild(g, K, West, GalaxyBuild.Ship(ShipClass.Stealth)).Ok);
    }

    [Fact]
    public void A_save_keeps_a_ghost_its_mission_its_autonomy_and_what_it_left_and_older_saves_still_read()
    {
        var g = Quiet();
        Unseen(g);
        var front = Front(g, 1);
        var ghost = Sneak(g, Ghost(g, 2), front);
        Assert.True(StartMission(g, K, ghost.Id, GhostMission.SabotageProduction).Ok);
        Run(g, 21);
        Assert.True(StartMission(g, K, ghost.Id, GhostMission.Plunder).Ok);
        var text = GalaxySave.Serialize(g, 0);
        var back = GalaxySave.Deserialize(text)!;
        Assert.NotNull(back);
        var f = back.Fleets[ghost.Id];
        Assert.Equal((GhostMission.Plunder, ghost.MissionAt, ghost.AwaySince), (f.Mission, f.MissionAt, f.AwaySince));
        Assert.Equal(g.GhostSeed, back.GhostSeed);
        var s = Assert.Single(back.Sabotages);
        Assert.Equal((SabotageKind.Production, front.Id, K), (s.Kind, s.Planet, s.By));
        Assert.Equal(GalaxySave.Serialize(g, 0), GalaxySave.Serialize(back, 0));
        // The saved galaxy goes on as the first would.
        Run(g, 20);
        Run(back, 20);
        Assert.Equal(GalaxySave.Serialize(g, 0), GalaxySave.Serialize(back, 0));
        // An older save has none of these fields: a ghost with no mission, full autonomy, nothing left on any planet.
        var node = JsonNode.Parse(text)!.AsObject();
        node.Remove("sabotages");
        node.Remove("ghostSeed");
        foreach (var fleet in node["fleets"]!.AsArray())
        {
            var o = fleet!.AsObject();
            foreach (var key in new[] { "mission", "missionAt", "revealed", "awaySince" }) o.Remove(key);
        }
        var old = GalaxySave.Deserialize(node.ToJsonString())!;
        Assert.NotNull(old);
        Assert.Empty(old.Sabotages);
        var o2 = old.Fleets[ghost.Id];
        Assert.Equal((GhostMission.None, false, null), (o2.Mission, o2.Revealed, o2.AwaySince));
        Assert.Equal(GhostAutonomy, AutonomyLeft(old, o2));
    }

    [Fact]
    public void A_ghost_found_out_when_the_game_is_saved_is_fought_again_once_loaded()
    {
        var g = Quiet();
        Doomed(g);
        var front = Front(g, 3);
        var ghost = Sneak(g, Ghost(g), front);
        while (g.Battles.Count == 0 && g.Time < ghost.ArrivedAt + 60) StepGalaxy(g);
        Assert.Single(g.Battles);
        var back = GalaxySave.Deserialize(GalaxySave.Serialize(g, 0))!;
        Assert.Empty(back.Battles);
        Assert.True(back.Fleets[ghost.Id].Revealed);
        Run(back, 0.5);
        var battle = Assert.Single(back.Battles);
        Assert.True(battle.NoRetreat);
        Assert.Equal((K, N), (battle.Attacker, battle.Defender));
    }

    [Fact]
    public void A_forged_save_is_brought_back_to_numbers_and_planets_that_exist()
    {
        var g = Quiet();
        var front = Front(g, 1);
        var ghost = Sneak(g, Ghost(g, 2), front);
        g.Sabotages.Add(new Sabotage { Planet = front.Id, Kind = SabotageKind.Intel, By = K, Until = g.Time + 50 });
        var node = JsonNode.Parse(GalaxySave.Serialize(g, 0))!.AsObject();
        var marks = node["sabotages"]!.AsArray();
        marks.Add(JsonNode.Parse("""{"planet":99999,"kind":"intel","by":0,"until":5}"""));
        marks.Add(JsonNode.Parse("""{"planet":0,"kind":"production","by":77,"until":5}"""));
        var read = GalaxySave.Deserialize(node.ToJsonString())!;
        Assert.NotNull(read);
        Assert.Single(read.Sabotages);
        // A kind that is none is no save at all.
        marks.Add(JsonNode.Parse("""{"planet":0,"kind":"bogus","by":0,"until":5}"""));
        Assert.Null(GalaxySave.Deserialize(node.ToJsonString()));
        marks.RemoveAt(marks.Count - 1);
        // A mission on a fleet that is no ghost, a revealed flag on it: cleared.
        var fleets = node["fleets"]!.AsArray();
        var fo = fleets[0]!.AsObject();
        fo["ships"] = JsonNode.Parse("""{"frigate":3}""");
        fo["mission"] = "plunder";
        fo["revealed"] = true;
        fo["awaySince"] = 3.0;
        var cleared = GalaxySave.Deserialize(node.ToJsonString())!.Fleets[ghost.Id];
        Assert.Equal((GhostMission.None, false, null), (cleared.Mission, cleared.Revealed, cleared.AwaySince));
        Assert.NotNull(ghost);
    }

    [Fact]
    public void The_commands_go_through_the_wire_and_are_applied_to_the_issuer_s_own_only()
    {
        foreach (GalaxyCommand c in new GalaxyCommand[] { new GalaxyCommand.Mission(7, GhostMission.SabotageShields), new GalaxyCommand.Sweep(11) })
        {
            using var ms = new MemoryStream();
            using (var w = new BinaryWriter(ms)) Commands.Write(w, c);
            Assert.Equal(c, Commands.ReadGalaxyCommand(new BinaryReader(new MemoryStream(ms.ToArray()))));
        }
        // A mission of a kind that is none, a planet past any map, a cut command: refused at the door.
        Assert.Throws<InvalidDataException>(() => Commands.ReadGalaxyCommand(new BinaryReader(new MemoryStream([28, 3, 99]))));
        Assert.ThrowsAny<Exception>(() => Commands.ReadGalaxyCommand(new BinaryReader(new MemoryStream([29, 0xFF, 0xFF, 0xFF, 0x7F]))));
        Assert.Throws<EndOfStreamException>(() => Commands.ReadGalaxyCommand(new BinaryReader(new MemoryStream([28]))));
        Assert.True(Commands.WireVersion >= 13);
    }

    [Fact]
    public void The_enemy_ai_senses_no_ghost_in_what_it_makes_of_a_threat_but_a_fleet_of_any_other_make()
    {
        var g = Quiet();
        var east = GalaxyMap.Capitals[1];
        // A neutral planet next to the Nairan capital, which the Nairan therefore know.
        var near = g.Planets[Neighbours(g, east).First(id => g.Planets[id].Owner is null)];
        Assert.True(Known(g, N, near));
        Assert.Equal(0, GalaxyAi.ThreatOf(g, near, N));
        var ghost = AddShipsAt(g, K, near.Id, new ShipCounts { [ShipClass.Stealth] = 3 })!;
        Assert.Equal(0, GalaxyAi.ThreatOf(g, near, N));
        ghost.Ships[ShipClass.Frigate] = 2;
        Assert.True(GalaxyAi.ThreatOf(g, near, N) > 0);
        g.Fleets.Remove(ghost.Id);
        // Found out, it counts like the rest.
        var found = AddShipsAt(g, K, near.Id, new ShipCounts { [ShipClass.Stealth] = 3 })!;
        found.Revealed = true;
        Assert.True(GalaxyAi.ThreatOf(g, near, N) > 0);
    }
}
