// The goals allies set themselves beyond taking a planet (GalaxyGoals.cs): holding a planet that an enemy of both threatens, and
// destroying a fleet of an enemy of both; what each asks, how each ends (reached, missed, void), how a fleet that merges, moves or
// vanishes leaves the goal to close cleanly; what an AI proposes and how it turns to its ally's task; and that all of it
// crosses the wire, the replica and the save.
using System.Text.Json.Nodes;
using SandboxShip.Sim.Data;
using Xunit;
using Xunit.Abstractions;
using static SandboxShip.Sim.Galaxies;

namespace SandboxShip.Sim.Tests;

public class GoalsTests(ITestOutputHelper output)
{
    static readonly Side Klaed = Faction.Klaed, Nairan = Faction.Nairan, Nautolan = Faction.Nautolan;

    /// <summary>Three factions, the Kla'ed player and two AIs, without Errants nor random events; the AIs hold their tongues and their fleets (`quiet`).</summary>
    static Galaxy Three(bool quiet = true)
    {
        var g = CreateGalaxy(
            [new Slot(Klaed, Faction.Klaed), new Slot(Nairan, Faction.Nairan, 0, Difficulty.Normal), new Slot(Nautolan, Faction.Nautolan, 0, Difficulty.Normal)],
            5, GalaxyGen.GenerateLayout(5, 3, MapSize.Small), errants: false, incidents: false);
        g.Player = Klaed;
        if (quiet)
        {
            foreach (var f in g.Factions.Values.Where(f => f.AI is not null)) f.AI!.Timer = 1e9;
        }
        return g;
    }

    static int Capital(Galaxy g, Side side) => g.Planets.First(p => p.Owner == side).Id;

    static Fleet Ships(Galaxy g, Side side, int planet, int cruisers) =>
        AddShipsAt(g, side, planet, new ShipCounts { [ShipClass.Battlecruiser] = cruisers })!;

    static void Truce(Galaxy g, Side a, Side b) => g.Truces.Add(new Truce { A = a, B = b, Remaining = TruceTime });

    /// <summary>A planet next to `a`'s capital given to `b`: its id.</summary>
    static int Border(Galaxy g, Side a, Side b)
    {
        var p = g.Planets.First(p => p.Owner is null && Neighbours(g, Capital(g, a)).Contains(p.Id));
        p.Owner = b;
        return p.Id;
    }

    static GalaxyAIState Ai(Galaxy g, Side side) => g.Factions[side].AI!;

    /// <summary>
    /// Klaed and Nairan allied, Nautolan, their foe, holding the planet next to Klaed's capital: the planet. The AI keeps a fleet at its capital
    /// (`muster`: what the two can bring against a fleet they are set to destroy).
    /// </summary>
    static (Galaxy G, int Front) Front(bool quiet = true, int muster = 12)
    {
        var g = Three(quiet);
        g.Pacts.Add(new Pact { Kind = DealKind.Alliance, A = Klaed, B = Nairan });
        if (muster > 0) Ships(g, Nairan, Capital(g, Nairan), muster);
        return (g, Border(g, Klaed, Nautolan));
    }

    /// <summary>The first `n` ships a battle holds of a side, taken out of it.</summary>
    static void Destroy(GalaxyBattle b, Side side, int n)
    {
        foreach (var e in b.World.Entities.Where(e => e.Side == side && e.Kind == EntityKind.Ship && e.Hero is null).Take(n).ToList()) e.Hull = 0;
        Worlds.RemoveDead(b.World);
    }

    /// <summary>`attacker` falls on the planet the foe holds: the battle that opens, waiting for its end.</summary>
    static GalaxyBattle Clash(Galaxy g, Side attacker, int planet, int cruisers)
    {
        Ships(g, attacker, planet, cruisers).ArrivedAt = g.Time + 1;
        StepGalaxy(g);
        return Assert.Single(g.Battles);
    }

    // ---- Defending a planet.

    [Fact]
    public void A_goal_to_defend_asks_a_planet_of_the_two_that_an_enemy_of_both_threatens()
    {
        var (g, front) = Front();
        var capital = Capital(g, Klaed);
        Assert.Equal(Result.Fail("Aucun ennemi commun ne la menace"), SetGoal(g, Klaed, Nairan, capital, AimKind.Defend));
        Ships(g, Nautolan, front, 3);
        Assert.Equal(Result.Fail("Ce n'est pas une planète de l'un de vous deux"), SetGoal(g, Klaed, Nairan, front, AimKind.Defend));
        Assert.Equal(Result.Fail("Ce n'est pas une planète de l'un de vous deux"), SetGoal(g, Klaed, Nairan, Capital(g, Nautolan), AimKind.Defend));
        // An enemy of the AI only is no enemy of both.
        Truce(g, Klaed, Nautolan);
        Assert.False(SetGoal(g, Klaed, Nairan, capital, AimKind.Defend).Ok);
        g.Truces.Clear();
        Assert.Equal(Result.Fail("Aucun accord possible"), SetGoal(g, Nairan, Klaed, capital, AimKind.Defend));
        Assert.True(SetGoal(g, Klaed, Nairan, capital, AimKind.Defend).Ok);
        var goal = Assert.Single(g.Goals);
        var threat = CommonThreat(g, Klaed, Nairan, capital, out var foe);
        Assert.Equal((Klaed, Nairan, capital, AimKind.Defend, Nautolan, GoalTime), (goal.A, goal.B, goal.Planet, goal.Kind, goal.Foe, goal.Remaining));
        Assert.Equal(Nautolan, foe);
        Assert.Equal(Math.Max(GoalFloor, Math.Ceiling(threat * 1.5)), goal.Need);
        Assert.Contains(g.Events, e => e is DiploNews { Kind: NewsKind.GoalSet, Aim: AimKind.Defend } n && n.Planet == capital);
        Assert.Equal(Result.Fail("Un objectif est déjà en cours"), SetGoal(g, Klaed, Nairan, capital, AimKind.Defend));
    }

    [Fact]
    public void A_threat_is_the_visible_fleets_of_enemies_of_both_at_the_planet_s_gates_and_no_other()
    {
        var (g, front) = Front();
        var capital = Capital(g, Klaed);
        // Far away, and a weak one next door: no threat worth a goal.
        var far = g.Planets.First(p => p.Owner == Nautolan && !Neighbours(g, capital).Contains(p.Id) && p.Id != front);
        Ships(g, Nautolan, far.Id, 6);
        Assert.Equal(0, CommonThreat(g, Klaed, Nairan, capital, out _));
        AddShipsAt(g, Nautolan, front, new ShipCounts { [ShipClass.Scout] = 1 });
        Expect.Less(CommonThreat(g, Klaed, Nairan, capital, out _), FleetFloor);
        Assert.False(CanSetGoal(g, Klaed, Nairan, capital, AimKind.Defend).Ok);
        // One on its way to the planet counts; an ally's does not.
        var coming = Ships(g, Nautolan, far.Id, 3);
        coming.At = null;
        coming.From = front;
        coming.To = capital;
        coming.Progress = 0.4;
        Expect.GreaterOrEqual(CommonThreat(g, Klaed, Nairan, capital, out _), FleetFloor);
        Ships(g, Nairan, front, 9);
        var with = CommonThreat(g, Klaed, Nairan, capital, out var foe);
        Assert.Equal(Nautolan, foe);
        Assert.Equal(with, CommonThreat(g, Klaed, Nairan, capital, out _));
    }

    [Fact]
    public void A_goal_to_defend_is_reached_when_the_planet_is_held_with_the_force_and_the_player_s_quarter_of_it()
    {
        var (g, front) = Front();
        var capital = Capital(g, Klaed);
        Ships(g, Nautolan, front, 3);
        Assert.True(SetGoal(g, Klaed, Nairan, capital, AimKind.Defend).Ok);
        Ai(g, Nairan).Trust[Klaed] = 10;
        var goal = g.Goals[0];
        (goal.ShareA, goal.ShareB) = (goal.Need * 0.3, goal.Need * 0.7);
        // Held, but the time is not up.
        goal.Remaining = 30;
        RunGalaxy(g, 2);
        Assert.Single(g.Goals);
        goal.Remaining = 1;
        RunGalaxy(g, 2);
        Assert.Empty(g.Goals);
        Assert.Equal(10 + GoalTrust, TrustOf(g, Nairan, Klaed), 0);
        Assert.Equal(GoalWord, g.Factions[Klaed].Reputation, 1);
        Assert.NotNull(ActFor(Ai(g, Nairan), Klaed, ActKind.GoalReached));
        Assert.Contains(g.Events, e => e is DiploNews { Kind: NewsKind.GoalReached, Aim: AimKind.Defend });
    }

    [Fact]
    public void A_goal_to_defend_held_without_the_force_or_without_the_player_is_missed_and_the_player_blamed_only_below_its_quarter()
    {
        foreach (var (a, b, blamed) in new[] { (0.25, 0.0, false), (0.1, 5.0, true), (0.0, 0.0, true) })
        {
            var (g, front) = Front();
            var capital = Capital(g, Klaed);
            Ships(g, Nautolan, front, 3);
            Assert.True(SetGoal(g, Klaed, Nairan, capital, AimKind.Defend).Ok);
            Ai(g, Nairan).Trust[Klaed] = 10;
            var goal = g.Goals[0];
            (goal.ShareA, goal.ShareB, goal.Remaining) = (goal.Need * a, goal.Need * b, 1);
            // The planet's own garrison is not the force: only the fleets the two keep there.
            RunGalaxy(g, 2);
            Assert.Empty(g.Goals);
            Assert.Equal(blamed ? 10 + GoalBlameTrust : 10, TrustOf(g, Nairan, Klaed), 0);
            Assert.Equal(blamed ? GoalBlameWord : 0, g.Factions[Klaed].Reputation, 1);
            Assert.Contains(g.Events, e => e is DiploNews { Kind: NewsKind.GoalMissed, Aim: AimKind.Defend } n && n.Amount == (blamed ? 1 : 0));
        }
    }

    [Fact]
    public void A_goal_to_defend_is_missed_the_moment_the_planet_falls()
    {
        var (g, front) = Front();
        var capital = Capital(g, Klaed);
        Ships(g, Nautolan, front, 3);
        Assert.True(SetGoal(g, Klaed, Nairan, capital, AimKind.Defend).Ok);
        g.Planets[capital].Owner = Nautolan;
        RunGalaxy(g, 1);
        Assert.Empty(g.Goals);
        Assert.Contains(g.Events, e => e is DiploNews { Kind: NewsKind.GoalMissed, Aim: AimKind.Defend, Amount: 1 });
        // Given to the ally, a planet is held still.
        var (h, front2) = Front();
        var other = Neighbours(h, front2).First(n => h.Planets[n].Owner is null);
        h.Planets[other].Owner = Klaed;
        Ships(h, Nautolan, front2, 3);
        Assert.True(SetGoal(h, Klaed, Nairan, other, AimKind.Defend).Ok);
        h.Planets[other].Owner = Nairan;
        RunGalaxy(h, 1);
        Assert.Single(h.Goals);
    }

    [Fact]
    public void A_defence_over_a_fight_that_outlives_its_time_stays_at_no_time_and_its_snapshot_is_readable()
    {
        var (g, front) = Front();
        var capital = Capital(g, Klaed);
        Ships(g, Nautolan, front, 3);
        Assert.True(SetGoal(g, Klaed, Nairan, capital, AimKind.Defend).Ok);
        var goal = g.Goals[0];
        (goal.ShareA, goal.ShareB) = (goal.Need, goal.Need);
        Ships(g, Nautolan, capital, 5).ArrivedAt = g.Time + 1;
        StepGalaxy(g);
        Assert.Single(g.Battles).Status = BattleStatus.Auto;
        goal.Remaining = 0.05;
        for (var i = 0; i < 5; i++) StepGalaxy(g);
        // The fight goes on past the time: the goal is still pending, with nothing left, not less than nothing (the replica refuses a negative time).
        Assert.Single(g.Battles);
        Assert.Single(g.Goals);
        Assert.Equal(0, goal.Remaining);
        Assert.Equal(0, Assert.Single(Replica(g, Klaed).Goals).Remaining);
        // A goal saved by an older build with less than nothing left is sent as nothing.
        goal.Remaining = -3;
        Assert.Equal(0, Assert.Single(Replica(g, Klaed).Goals).Remaining);
    }

    [Fact]
    public void A_fight_over_the_planet_at_the_last_moment_is_let_to_end_before_the_goal_is_judged()
    {
        var (g, front) = Front();
        var capital = Capital(g, Klaed);
        Ships(g, Nautolan, front, 3);
        Assert.True(SetGoal(g, Klaed, Nairan, capital, AimKind.Defend).Ok);
        var goal = g.Goals[0];
        (goal.ShareA, goal.ShareB) = (goal.Need, goal.Need);
        Ships(g, Nautolan, capital, 5).ArrivedAt = g.Time + 1;
        StepGalaxy(g);
        var battle = Assert.Single(g.Battles);
        // Left to resolve itself (the galaxy does not wait for it), the fight is on when the time is up.
        battle.Status = BattleStatus.Auto;
        goal.Remaining = 0.05;
        StepGalaxy(g);
        Assert.Single(g.Battles);
        Assert.Single(g.Goals);
        ConcludeBattle(g, battle.Id, BattleResult.Defender);
        StepGalaxy(g);
        Assert.Empty(g.Goals);
        Assert.Contains(g.Events, e => e is DiploNews { Kind: NewsKind.GoalReached, Aim: AimKind.Defend });
        // The planet lost in that fight, the goal is missed.
        var (h, front2) = Front();
        var capital2 = Capital(h, Klaed);
        Ships(h, Nautolan, front2, 3);
        Assert.True(SetGoal(h, Klaed, Nairan, capital2, AimKind.Defend).Ok);
        (h.Goals[0].ShareA, h.Goals[0].ShareB) = (h.Goals[0].Need, h.Goals[0].Need);
        Ships(h, Nautolan, capital2, 5).ArrivedAt = h.Time + 1;
        StepGalaxy(h);
        var fight = Assert.Single(h.Battles);
        fight.Status = BattleStatus.Auto;
        h.Goals[0].Remaining = 0.05;
        StepGalaxy(h);
        Assert.Single(h.Goals);
        ConcludeBattle(h, fight.Id, BattleResult.Attacker);
        StepGalaxy(h);
        Assert.Empty(h.Goals);
        Assert.Contains(h.Events, e => e is DiploNews { Kind: NewsKind.GoalMissed, Aim: AimKind.Defend });
    }

    [Fact]
    public void The_force_kept_at_a_planet_to_defend_is_counted_as_for_taking_one()
    {
        var (g, front) = Front();
        var capital = Capital(g, Klaed);
        Ships(g, Nautolan, front, 3);
        Assert.True(SetGoal(g, Klaed, Nairan, capital, AimKind.Defend).Ok);
        var mine = Ships(g, Klaed, capital, 4);
        var friend = Ships(g, Nairan, capital, 2);
        RunGalaxy(g, 0.3);
        Assert.Equal(FleetStrength(mine), g.Goals[0].ShareA, 3);
        Assert.Equal(FleetStrength(friend), g.Goals[0].ShareB, 3);
    }

    // ---- Destroying a fleet.

    [Fact]
    public void A_goal_to_destroy_asks_a_fleet_of_an_enemy_of_both_that_is_seen_docked_in_reach_and_not_too_strong()
    {
        var (g, front) = Front();
        var capital = Capital(g, Klaed);
        Assert.Equal(Result.Fail("Cette flotte n'est pas à portée, ou plus vue"), SetGoal(g, Klaed, Nairan, front, AimKind.Destroy, Nautolan));
        // Too small to be hunted.
        AddShipsAt(g, Nautolan, front, new ShipCounts { [ShipClass.Scout] = 1 });
        Assert.Empty(Quarries(g, Klaed, Nairan));
        var fleet = Ships(g, Nautolan, front, 3);
        var quarry = Assert.Single(Quarries(g, Klaed, Nairan));
        Assert.Equal((Nautolan, front), (quarry.Foe, quarry.Planet));
        Assert.Equal(Battle.FleetValue(fleet.Ships), quarry.Value, 3);
        // The wrong foe, the wrong planet, a foe at peace with one of them, another's goal.
        Assert.False(SetGoal(g, Klaed, Nairan, front, AimKind.Destroy, Nairan).Ok);
        Assert.False(SetGoal(g, Klaed, Nairan, front, AimKind.Destroy, null).Ok);
        Assert.False(SetGoal(g, Klaed, Nairan, capital, AimKind.Destroy, Nautolan).Ok);
        Truce(g, Nairan, Nautolan);
        Assert.Empty(Quarries(g, Klaed, Nairan));
        g.Truces.Clear();
        // Out of reach: further than two lanes from any planet of the two.
        var far = g.Planets.First(p => p.Owner == Nautolan && Hops(g, g.Planets.Where(q => q.Owner == Klaed || q.Owner == Nairan).Select(q => q.Id)).GetValueOrDefault(p.Id, 99) > 2);
        Ships(g, Nautolan, far.Id, 3);
        Assert.DoesNotContain(Quarries(g, Klaed, Nairan), q => q.Planet == far.Id);
        // Too strong for the two together.
        var (strong, front2) = Front();
        Ships(strong, Nautolan, front2, 80);
        Assert.Equal(Result.Fail("Cette flotte est trop forte pour vous deux"), SetGoal(strong, Klaed, Nairan, front2, AimKind.Destroy, Nautolan));
        Assert.True(SetGoal(g, Klaed, Nairan, front, AimKind.Destroy, Nautolan).Ok);
        var goal = Assert.Single(g.Goals);
        Assert.Equal((AimKind.Destroy, Nautolan, front, 0), (goal.Kind, goal.Foe, goal.Planet, goal.Done));
        Assert.Equal(Math.Ceiling(Battle.FleetValue(fleet.Ships)), goal.Need);
        Assert.Equal(fleet.Id, goal.Fleet);
        Assert.Contains(g.Events, e => e is DiploNews { Kind: NewsKind.GoalSet, Aim: AimKind.Destroy });
    }

    [Fact]
    public void A_fleet_the_player_does_not_see_cannot_be_designated()
    {
        var (g, _) = Front();
        var far = g.Planets.First(p => p.Owner == Nautolan);
        Ships(g, Nautolan, far.Id, 3);
        Assert.DoesNotContain(far.Id, VisiblePlanets(g, Klaed));
        Assert.False(CanSetGoal(g, Klaed, Nairan, far.Id, AimKind.Destroy, Nautolan).Ok);
    }

    [Fact]
    public void The_ships_destroyed_count_for_the_one_that_destroys_them_and_the_goal_is_reached_when_their_value_is_met()
    {
        var (g, front) = Front();
        Ships(g, Nautolan, front, 4);
        Assert.True(SetGoal(g, Klaed, Nairan, front, AimKind.Destroy, Nautolan).Ok);
        Ai(g, Nairan).Trust[Klaed] = 10;
        var goal = g.Goals[0];
        var one = Battle.FleetValue(new ShipCounts { [ShipClass.Battlecruiser] = 1 });
        // The player's fleet takes out two of the four; its own loss counts for nothing.
        var first = Clash(g, Klaed, front, 6);
        Destroy(first, Nautolan, 2);
        ConcludeBattle(g, first.Id, BattleResult.Defender);
        RunGalaxy(g, 0.3);
        Assert.Equal((2 * one, 2 * one, 0), (goal.Done, goal.ShareA, goal.ShareB));
        Assert.Single(g.Goals);
        // The ally takes out the rest: the goal is reached, the player's share what it destroyed.
        var second = Clash(g, Nairan, front, 6);
        Destroy(second, Nautolan, 2);
        ConcludeBattle(g, second.Id, BattleResult.Attacker);
        RunGalaxy(g, 0.3);
        Assert.Empty(g.Goals);
        Assert.Equal(4 * one, goal.Done, 3);
        Assert.Equal((2 * one, 2 * one), (goal.ShareA, goal.ShareB));
        Assert.Equal(10 + GoalTrust, TrustOf(g, Nairan, Klaed), 0);
        Assert.Equal(GoalWord, g.Factions[Klaed].Reputation, 1);
        Assert.Contains(g.Events, e => e is DiploNews { Kind: NewsKind.GoalReached, Aim: AimKind.Destroy });
    }

    [Fact]
    public void A_battle_between_others_counts_for_no_goal()
    {
        var (g, front) = Front();
        Ships(g, Nautolan, front, 4);
        Assert.True(SetGoal(g, Klaed, Nairan, front, AimKind.Destroy, Nautolan).Ok);
        // The foe loses ships to a fleet that is the independents': the allies did not destroy them.
        var battle = Clash(g, Klaed, front, 6);
        Destroy(battle, Nautolan, 4);
        battle.Attacker = Independent;
        ConcludeBattle(g, battle.Id, BattleResult.Attacker);
        Assert.Equal(0, g.Goals[0].Done);
    }

    [Fact]
    public void A_goal_to_destroy_missed_at_the_end_blames_the_player_below_its_quarter_of_the_value()
    {
        foreach (var (share, blamed) in new[] { (0.25, false), (0.2, true) })
        {
            var (g, front) = Front();
            Ships(g, Nautolan, front, 4);
            Assert.True(SetGoal(g, Klaed, Nairan, front, AimKind.Destroy, Nautolan).Ok);
            Ai(g, Nairan).Trust[Klaed] = 10;
            var goal = g.Goals[0];
            (goal.Done, goal.ShareA, goal.Remaining) = (goal.Need * 0.9, goal.Need * share, 1);
            RunGalaxy(g, 2);
            Assert.Empty(g.Goals);
            Assert.Equal(blamed ? 10 + GoalBlameTrust : 10, TrustOf(g, Nairan, Klaed), 0);
            Assert.Contains(g.Events, e => e is DiploNews { Kind: NewsKind.GoalMissed, Aim: AimKind.Destroy } n && n.Amount == (blamed ? 1 : 0));
        }
    }

    [Fact]
    public void A_goal_to_destroy_is_void_when_the_enemy_is_at_peace_with_one_of_them_or_gone()
    {
        var (g, front) = Front();
        Ships(g, Nautolan, front, 4);
        Assert.True(SetGoal(g, Klaed, Nairan, front, AimKind.Destroy, Nautolan).Ok);
        Truce(g, Nairan, Nautolan);
        RunGalaxy(g, 1);
        Assert.Empty(g.Goals);
        Assert.Contains(g.Events, e => e is DiploNews { Kind: NewsKind.GoalVoid, Aim: AimKind.Destroy });
        Assert.Equal(0, g.Factions[Klaed].Reputation, 1);
        var (h, front2) = Front();
        Ships(h, Nautolan, front2, 4);
        Assert.True(SetGoal(h, Klaed, Nairan, front2, AimKind.Destroy, Nautolan).Ok);
        h.Factions[Nautolan].Eliminated = true;
        RunGalaxy(h, 1);
        Assert.Empty(h.Goals);
    }

    [Fact]
    public void A_fleet_that_merges_moves_or_vanishes_leaves_the_goal_to_follow_it_or_to_end_at_its_time()
    {
        var (g, front) = Front();
        var fleet = Ships(g, Nautolan, front, 4);
        Assert.True(SetGoal(g, Klaed, Nairan, front, AimKind.Destroy, Nautolan).Ok);
        var goal = g.Goals[0];
        // Merged into another of the same side: the goal takes that one.
        g.Fleets.Remove(fleet.Id);
        var other = Ships(g, Nautolan, front, 2);
        RunGalaxy(g, 2);
        Assert.Equal((other.Id, front), (goal.Fleet, goal.Planet));
        // It sets out: the goal follows it, seen, to the planet it heads for.
        var next = Neighbours(g, front).First(n => n != Capital(g, Klaed) && g.Planets[n].Owner != Klaed);
        Assert.True(SendFleet(g, other.Id, next).Ok);
        RunGalaxy(g, 2);
        Assert.Equal(next, goal.Planet);
        // It vanishes (a battle elsewhere, a fleet that went home): the goal keeps its last place, loses its fleet and ends at its time, missed.
        g.Fleets.Remove(other.Id);
        RunGalaxy(g, 2);
        Assert.Equal((0, next), (goal.Fleet, goal.Planet));
        Assert.Single(g.Goals);
        goal.Remaining = 1;
        Ai(g, Nairan).Trust[Klaed] = 10;
        RunGalaxy(g, 2);
        Assert.Empty(g.Goals);
        Assert.Equal(10 + GoalBlameTrust, TrustOf(g, Nairan, Klaed), 0);
    }

    [Fact]
    public void A_fleet_out_of_sight_keeps_the_last_place_it_was_seen_at()
    {
        var (g, front) = Front();
        var fleet = Ships(g, Nautolan, front, 4);
        Assert.True(SetGoal(g, Klaed, Nairan, front, AimKind.Destroy, Nautolan).Ok);
        var goal = g.Goals[0];
        var seen = VisiblePlanets(g, Klaed);
        var far = g.Planets.First(p => p.Owner is null && !seen.Contains(p.Id));
        // It is somewhere nobody looks.
        fleet.At = far.Id;
        fleet.From = far.Id;
        RunGalaxy(g, 2);
        Assert.Equal(front, goal.Planet);
        Assert.Equal(fleet.Id, goal.Fleet);
    }

    // ---- What the AIs do.

    /// <summary>The AI's capital is threatened by a fleet next door: one big enough for it to ask the ally to help hold it.</summary>
    static (Galaxy G, int Capital, int Foe) Threatened(bool quiet = false)
    {
        var g = Three(quiet);
        g.Pacts.Add(new Pact { Kind = DealKind.Alliance, A = Klaed, B = Nairan });
        var capital = Capital(g, Nairan);
        var foe = Border(g, Nairan, Nautolan);
        for (var n = 1; n < 80 && CommonThreat(g, Klaed, Nairan, capital, out _) * 2 < DefenseValue(g, g.Planets[capital]); n++) Ships(g, Nautolan, foe, 1);
        Ai(g, Nairan).Timer = 0;
        Ai(g, Nautolan).Timer = 1e9;
        return (g, capital, foe);
    }

    [Fact]
    public void An_AI_proposes_to_defend_its_planet_that_an_enemy_of_both_threatens_and_the_player_may_accept_it()
    {
        var (g, capital, _) = Threatened();
        RunGalaxy(g, 6);
        var offer = Assert.Single(g.Offers, o => o.From == Nairan && o.To == Klaed && o.Kind == DealKind.Notice);
        Assert.Equal((DealKind.Notice, NoticeKind.Defense, capital, (Side?)Nautolan), (offer.Kind, offer.Note, offer.Planet, offer.Target));
        Assert.Contains(g.Events, e => e is DealOffered { Kind: DealKind.Notice, Note: NoticeKind.Defense });
        Assert.Empty(g.Goals);
        Assert.True(AcceptDeal(g, Klaed, Nairan, DealKind.Notice).Ok);
        var goal = Assert.Single(g.Goals);
        Assert.Equal((Klaed, Nairan, capital, AimKind.Defend, (Side?)Nautolan), (goal.A, goal.B, goal.Planet, goal.Kind, goal.Foe));
        Assert.DoesNotContain(g.Offers, o => o.Kind == DealKind.Notice);
    }

    [Fact]
    public void A_proposal_let_to_lapse_or_refused_changes_nothing_and_is_not_made_again_before_the_gap()
    {
        var (g, capital, foe) = Threatened();
        RunGalaxy(g, 6);
        RunGalaxy(g, ContactTime + 5);
        Assert.DoesNotContain(g.Offers, o => o.Kind == DealKind.Notice);
        Assert.Empty(g.Goals);
        // Nothing is written in its memory, nor in the player's word, by a proposal that went unanswered.
        Assert.Null(ActFor(Ai(g, Nairan), Klaed, ActKind.WarningIgnored));
        Assert.Null(ActFor(Ai(g, Nairan), Klaed, ActKind.GoalDropped));
        Assert.Equal(0, g.Factions[Klaed].Reputation, 1);
        // Its notice gap runs: it does not write again before it is over.
        Expect.Greater(Ai(g, Nairan).NoticeWait, NoticeGap - ContactTime - 40);
        RunGalaxy(g, 100);
        Assert.DoesNotContain(g.Offers, o => o.Kind == DealKind.Notice);
        // When it is over, it proposes anew if the enemy is still there; a refusal changes nothing.
        Ai(g, Nairan).NoticeWait = 0;
        if (CommonThreat(g, Klaed, Nairan, capital, out _) * 2 < DefenseValue(g, g.Planets[capital])) Ships(g, Nautolan, foe, 30);
        Ai(g, Nairan).Timer = 0;
        RunGalaxy(g, 6);
        Assert.Contains(g.Offers, o => o.Kind == DealKind.Notice && o.Note == NoticeKind.Defense);
        RefuseDeal(g, Klaed, Nairan, DealKind.Notice);
        Assert.Empty(g.Goals);
        Assert.Null(ActFor(Ai(g, Nairan), Klaed, ActKind.WarningIgnored));
    }

    [Fact]
    public void An_AI_proposes_nothing_without_an_allied_player_in_the_tutorial_with_a_goal_already_or_when_easy()
    {
        var (g, capital, _) = Threatened();
        g.Pacts.Clear();
        RunGalaxy(g, 6);
        Assert.DoesNotContain(g.Offers, o => o.Kind == DealKind.Notice);
        var (h, _, _) = Threatened();
        h.Tutorial = true;
        RunGalaxy(h, 6);
        Assert.DoesNotContain(h.Offers, o => o.Kind == DealKind.Notice);
        var (k, kc, _) = Threatened();
        Assert.True(SetGoal(k, Klaed, Nairan, kc, AimKind.Defend).Ok);
        RunGalaxy(k, 6);
        Assert.DoesNotContain(k.Offers, o => o.Kind == DealKind.Notice);
        var (e, _, _) = Threatened();
        Ai(e, Nairan).Difficulty = Difficulty.Easy;
        RunGalaxy(e, 6);
        Assert.DoesNotContain(e.Offers, o => o.Kind == DealKind.Notice);
        // A call for help already open for the planet is not doubled.
        var (r, rc, _) = Threatened();
        r.Offers.Add(new DealOffer { From = Nairan, To = Klaed, Kind = DealKind.Help, Planet = rc, Remaining = 100 });
        RunGalaxy(r, 6);
        Assert.DoesNotContain(r.Offers, o => o.Kind == DealKind.Notice && o.Note == NoticeKind.Defense);
    }

    [Fact]
    public void An_AI_proposes_to_destroy_a_fleet_it_is_the_stronger_of_when_none_threatens_its_planets()
    {
        var g = Three(false);
        g.Pacts.Add(new Pact { Kind = DealKind.Alliance, A = Klaed, B = Nairan });
        var foe = Border(g, Nairan, Nautolan);
        var fleet = Ships(g, Nautolan, foe, 1);
        // Too weak to threaten, strong enough to hunt: and the AI has fleets to do it with.
        Assert.True(CommonThreat(g, Klaed, Nairan, Capital(g, Nairan), out _) * 2 < DefenseValue(g, g.Planets[Capital(g, Nairan)]));
        Assert.True(Battle.FleetValue(fleet.Ships) >= FleetFloor);
        Ships(g, Nairan, Capital(g, Nairan), 10);
        Ai(g, Nairan).Timer = 0;
        Ai(g, Nautolan).Timer = 1e9;
        RunGalaxy(g, 0.3);
        var offer = Assert.Single(g.Offers, o => o.From == Nairan && o.To == Klaed && o.Kind == DealKind.Notice);
        Assert.Equal((NoticeKind.Hunt, foe, (Side?)Nautolan), (offer.Note, offer.Planet, offer.Target));
        Assert.True(AcceptDeal(g, Klaed, Nairan, DealKind.Notice).Ok);
        Assert.Equal((AimKind.Destroy, Nautolan, foe), (g.Goals[0].Kind, g.Goals[0].Foe, g.Goals[0].Planet));
        // A fleet worth more than four fifths of its own is not for it to propose.
        var h = Three(false);
        h.Pacts.Add(new Pact { Kind = DealKind.Alliance, A = Klaed, B = Nairan });
        var foe2 = Border(h, Nairan, Nautolan);
        Ships(h, Nautolan, foe2, 14);
        Ai(h, Nairan).Timer = 0;
        Ai(h, Nautolan).Timer = 1e9;
        RunGalaxy(h, 0.3);
        Assert.DoesNotContain(h.Offers, o => o.Kind == DealKind.Notice && o.Note == NoticeKind.Hunt);
    }

    [Fact]
    public void An_accepted_proposal_that_no_longer_holds_is_refused_by_the_simulation()
    {
        var (g, capital, foe) = Threatened();
        RunGalaxy(g, 6);
        Assert.Single(g.Offers, o => o.Kind == DealKind.Notice);
        // The threat is gone by the time the player answers.
        foreach (var f in FleetsAt(g, foe, Nautolan)) g.Fleets.Remove(f.Id);
        Assert.False(AcceptDeal(g, Klaed, Nairan, DealKind.Notice).Ok);
        Assert.Empty(g.Goals);
    }

    [Fact]
    public void An_AI_turns_its_offensive_to_the_planet_where_the_fleet_its_ally_set_it_to_destroy_stands()
    {
        (Galaxy G, int One, int Other) Setup()
        {
            var g = Three(false);
            g.Pacts.Add(new Pact { Kind = DealKind.Alliance, A = Klaed, B = Nairan });
            var one = Border(g, Nairan, Nautolan);
            var other = Border(g, Nairan, Nautolan);
            Ai(g, Nautolan).Timer = 1e9;
            return (g, one, other);
        }
        foreach (var (a, b) in new[] { (0, 1), (1, 0) })
        {
            var (g, one, other) = Setup();
            var planets = new[] { one, other };
            Ships(g, Nautolan, planets[a], 2);
            RunGalaxy(g, 4);
            // Without a word, the planet with the fleet is the one it spares.
            var chosen = Ai(g, Nairan).Target;
            var (h, _, _) = Setup();
            Ships(h, Nautolan, planets[a], 2);
            Assert.True(SetGoal(h, Klaed, Nairan, planets[a], AimKind.Destroy, Nautolan).Ok);
            RunGalaxy(h, 4);
            Assert.Equal(planets[a], Ai(h, Nairan).Target);
            output.WriteLine($"without a goal the AI chose {chosen}, with one {Ai(h, Nairan).Target} (the fleet is at {planets[a]})");
        }
    }

    [Fact]
    public void An_AI_defends_the_planet_its_ally_set_it_to_hold_as_its_own_and_its_fleets_there_stay()
    {
        // A fleet of the AI docked at the player's capital would strike the enemy next door; set to defend it, it stays.
        foreach (var goal in new[] { false, true })
        {
            var (g, front) = Front(false, 0);
            var capital = Capital(g, Klaed);
            Ai(g, Nautolan).Timer = 1e9;
            var guard = Ships(g, Nairan, capital, 30);
            Ships(g, Nautolan, front, 3);
            if (goal) Assert.True(SetGoal(g, Klaed, Nairan, capital, AimKind.Defend).Ok);
            Ai(g, Nairan).Timer = 0;
            RunGalaxy(g, 4);
            var stayed = g.Fleets.Values.Any(f => f.Side == Nairan && f.At == capital && f.BattleId is null);
            output.WriteLine($"goal {goal}: the AI's fleet at the capital {(stayed ? "stays" : "leaves")}");
            Assert.Equal(goal, stayed);
        }
    }

    [Fact]
    public void An_AI_sends_a_fleet_within_two_lanes_to_an_ally_planet_it_was_set_to_defend_when_an_enemy_comes_near()
    {
        var (g, front) = Front(false, 0);
        var capital = Capital(g, Klaed);
        Ai(g, Nautolan).Timer = 1e9;
        var spare = Neighbours(g, capital).First(n => n != front && g.Planets[n].Owner is null);
        g.Planets[spare].Owner = Nairan;
        var help = Ships(g, Nairan, spare, 12);
        Ships(g, Nautolan, front, 8);
        Assert.True(SetGoal(g, Klaed, Nairan, capital, AimKind.Defend).Ok);
        Ai(g, Nairan).Timer = 0;
        RunGalaxy(g, 1);
        Assert.True(g.Fleets.Values.Any(f => f.Side == Nairan && (f.To == capital || f.Path.Contains(capital) || f.At == capital)), "no fleet of the AI is headed to the planet");
    }

    // ---- A passive player.

    /// <summary>
    /// A player who never answers, allied with one AI whose planets an enemy threatens, in the galaxy for half an hour: what the AI proposes. No
    /// more than ContactQueue messages wait at once, and the goals it proposes come no oftener than its notices (NoticeGap).
    /// </summary>
    [Fact]
    public void A_passive_allied_player_hears_the_goals_an_AI_proposes_rarely_and_never_more_than_the_queue_holds()
    {
        const double Length = 1800;
        var rows = new List<string>();
        foreach (var seed in new[] { 5, 8 })
        {
            var g = CreateGalaxy(
                [new Slot(Klaed, Faction.Klaed), new Slot(Nairan, Faction.Nairan, 0, Difficulty.Normal), new Slot(Nautolan, Faction.Nautolan, 0, Difficulty.Normal)],
                seed, GalaxyGen.GenerateLayout(seed, 3, MapSize.Small), errants: false, incidents: false);
            g.Player = Klaed;
            g.Pacts.Add(new Pact { Kind = DealKind.Alliance, A = Klaed, B = Nairan });
            var foe = Border(g, Nairan, Nautolan);
            Ships(g, Nautolan, foe, 3);
            var kinds = new Dictionary<string, int>();
            var last = new Dictionary<Side, double>();
            for (var t = 0.0; t < Length && g.Winner is null; t += Step)
            {
                StepGalaxy(g, Step);
                Assert.True(Backlog(g, Klaed) <= ContactQueue, $"{Backlog(g, Klaed)} messages wait at {g.Time}");
                foreach (var e in g.Events)
                {
                    if (e is not DealOffered { To: var to, Kind: DealKind.Notice } o || to != Klaed) continue;
                    kinds[o.Note.ToString()] = kinds.GetValueOrDefault(o.Note.ToString()) + 1;
                    if (last.TryGetValue(o.From, out var before)) Expect.GreaterOrEqual(g.Time - before, NoticeGap - 1);
                    last[o.From] = g.Time;
                }
                g.Events.Clear();
            }
            rows.Add($"seed {seed}: {Length / 60} min, notices to a passive allied player: {(kinds.Count == 0 ? "none" : string.Join(", ", kinds.OrderBy(k => k.Key).Select(k => $"{k.Key} {k.Value}")))}");
        }
        foreach (var row in rows) output.WriteLine(row);
    }

    // ---- Wire, replica and save.

    static byte[] Bytes(GalaxyCommand c)
    {
        using var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms)) Commands.Write(w, c);
        return ms.ToArray();
    }

    [Fact]
    public void The_goal_commands_cross_the_wire_the_planet_to_take_with_the_bytes_it_had()
    {
        foreach (var c in new GalaxyCommand[]
        {
            new GalaxyCommand.SetGoal(Nairan, 7),
            new GalaxyCommand.SetGoal(Nairan, 7, AimKind.Defend),
            new GalaxyCommand.SetGoal(Nairan, 7, AimKind.Destroy, Nautolan),
        })
        {
            Assert.Equal(c, Commands.ReadGalaxyCommand(new BinaryReader(new MemoryStream(Bytes(c)))));
        }
        Assert.Equal([38, (byte)Nairan.Id, 7], Bytes(new GalaxyCommand.SetGoal(Nairan, 7)));
        Assert.Equal(40, Bytes(new GalaxyCommand.SetGoal(Nairan, 7, AimKind.Defend))[0]);
        // A kind nobody knows is refused on reading; one that reads but makes no sense, by the host.
        Assert.Throws<InvalidDataException>(() => Commands.ReadGalaxyCommand(new BinaryReader(new MemoryStream([40, (byte)Nairan.Id, 9, 7, 0]))));
        Assert.Throws<EndOfStreamException>(() => Commands.ReadGalaxyCommand(new BinaryReader(new MemoryStream([40, (byte)Nairan.Id, 1]))));
        var (g, front) = Front();
        Assert.False(Commands.Apply(g, Klaed, new GalaxyCommand.SetGoal(Nairan, front, (AimKind)9)).Ok);
        Assert.False(Commands.Apply(g, Klaed, new GalaxyCommand.SetGoal(Nairan, front, AimKind.Destroy, Nautolan)).Ok);
        Assert.False(Commands.Apply(g, Klaed, new GalaxyCommand.SetGoal(Nairan, 99999, AimKind.Defend)).Ok);
        Assert.False(Commands.Apply(g, Klaed, new GalaxyCommand.SetGoal(Nairan, front, AimKind.Destroy, new Side(6))).Ok);
        Ships(g, Nautolan, front, 3);
        Assert.True(Commands.Apply(g, Klaed, new GalaxyCommand.SetGoal(Nairan, front, AimKind.Destroy, Nautolan)).Ok);
        // The AI's side issues nothing in its own name.
        Assert.False(Commands.Apply(g, Nairan, new GalaxyCommand.SetGoal(Klaed, front, AimKind.Destroy, Nautolan)).Ok);
    }

    static Galaxy Replica(Galaxy g, Side viewer)
    {
        var replica = new Galaxy();
        GalaxySnapshot.ReadChart(new BinaryReader(new MemoryStream(GalaxySnapshot.Chart(g))), replica);
        using var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms, System.Text.Encoding.UTF8, true)) GalaxySnapshot.Write(g, viewer, w, g.Events.ToList(), null, default);
        ms.Position = 0;
        GalaxySnapshot.Read(new BinaryReader(ms), replica);
        return replica;
    }

    [Fact]
    public void The_replica_learns_the_kind_of_a_goal_its_enemy_its_progress_and_the_kind_of_its_news()
    {
        var (g, front) = Front();
        Ships(g, Nautolan, front, 4);
        Assert.True(SetGoal(g, Klaed, Nairan, front, AimKind.Destroy, Nautolan).Ok);
        g.Goals[0].Done = 321;
        var replica = Replica(g, Klaed);
        var goal = Assert.Single(replica.Goals);
        Assert.Equal((AimKind.Destroy, (Side?)Nautolan, front, 321.0), (goal.Kind, goal.Foe, goal.Planet, goal.Done));
        Assert.Contains(replica.Events, e => e is DiploNews { Kind: NewsKind.GoalSet, Aim: AimKind.Destroy });
        Assert.Empty(Replica(g, Nautolan).Goals);
        g.Goals.Clear();
        Assert.True(SetGoal(g, Klaed, Nairan, Capital(g, Klaed), AimKind.Defend).Ok);
        Assert.Equal((AimKind.Defend, (Side?)Nautolan), (Replica(g, Klaed).Goals[0].Kind, Replica(g, Klaed).Goals[0].Foe));
    }

    [Fact]
    public void A_save_keeps_a_goal_of_each_kind_and_an_older_goal_is_a_planet_to_take()
    {
        var (g, front) = Front();
        Ships(g, Nautolan, front, 4);
        Assert.True(SetGoal(g, Klaed, Nairan, front, AimKind.Destroy, Nautolan).Ok);
        g.Goals[0].Done = 77;
        var text = GalaxySave.Serialize(g, 0);
        var back = GalaxySave.Deserialize(text)!;
        Assert.Equal(text, GalaxySave.Serialize(back, 0));
        Assert.Equal((AimKind.Destroy, (Side?)Nautolan, 77.0), (back.Goals[0].Kind, back.Goals[0].Foe, back.Goals[0].Done));
        // A goal as the last version wrote it: no kind, no enemy, nothing destroyed.
        var old = JsonNode.Parse(text)!.AsObject();
        var goal = old["goals"]![0]!.AsObject();
        Assert.True(goal.Remove("kind") && goal.Remove("foe") && goal.Remove("done") && goal.Remove("fleet"));
        var older = GalaxySave.Deserialize(old.ToJsonString())!;
        var taken = Assert.Single(older.Goals);
        Assert.Equal((AimKind.Take, (Side?)null, 0.0, 0), (taken.Kind, taken.Foe, taken.Done, taken.Fleet));
        RunGalaxy(older, 2);
    }

    [Fact]
    public void A_forged_goal_in_a_save_is_dropped()
    {
        var (g, front) = Front();
        Ships(g, Nautolan, front, 4);
        Assert.True(SetGoal(g, Klaed, Nairan, front, AimKind.Destroy, Nautolan).Ok);
        var forged = JsonNode.Parse(GalaxySave.Serialize(g, 0))!.AsObject();
        var goals = forged["goals"]!.AsArray();
        // A destroy goal with no enemy, a fleet of nobody, an enemy unknown, a done count that is not one.
        goals.Add(JsonNode.Parse($$"""{"a":{{Klaed.Id}},"b":{{Nairan.Id}},"planet":{{front}},"remaining":5,"need":1,"shareA":0,"shareB":0,"kind":"destroy"}"""));
        goals.Add(JsonNode.Parse($$"""{"a":{{Klaed.Id}},"b":{{Nairan.Id}},"planet":{{front}},"remaining":5,"need":1,"shareA":0,"shareB":0,"kind":"destroy","foe":9}"""));
        goals.Add(JsonNode.Parse($$"""{"a":{{Klaed.Id}},"b":{{Nairan.Id}},"planet":{{front}},"remaining":5,"need":1,"shareA":0,"shareB":0,"kind":"destroy","foe":{{Nautolan.Id}},"done":-4}"""));
        goals.Add(JsonNode.Parse($$"""{"a":{{Klaed.Id}},"b":{{Nairan.Id}},"planet":{{front}},"remaining":5,"need":1,"shareA":0,"shareB":0,"kind":"destroy","foe":{{Nautolan.Id}},"fleet":-1}"""));
        var back = GalaxySave.Deserialize(forged.ToJsonString());
        Assert.NotNull(back);
        Assert.Single(back!.Goals);
        RunGalaxy(back, 2);
    }

    [Fact]
    public void A_forged_snapshot_with_an_unknown_kind_of_goal_is_refused()
    {
        var (g, front) = Front();
        Ships(g, Nautolan, front, 4);
        Assert.True(SetGoal(g, Klaed, Nairan, front, AimKind.Destroy, Nautolan).Ok);
        g.Goals[0].Kind = (AimKind)9;
        var replica = new Galaxy();
        GalaxySnapshot.ReadChart(new BinaryReader(new MemoryStream(GalaxySnapshot.Chart(g))), replica);
        using var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms, System.Text.Encoding.UTF8, true)) GalaxySnapshot.Write(g, Klaed, w, [], null, default);
        Assert.Throws<InvalidDataException>(() => GalaxySnapshot.Read(new BinaryReader(new MemoryStream(ms.ToArray())), replica));
    }
}
