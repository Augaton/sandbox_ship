// The campaign AI's ghosts (GalaxyAiGhosts.cs): the normal and hard AI buy a pair of stealth cruisers, send them from home against
// a rival planet near them to spy and stop its production, and sweep an important planet of theirs that was just sabotaged; they never
// plunder nor ambush; the easy AI does none of this.
using SandboxShip.Sim.Data;
using Xunit;
using static SandboxShip.Sim.Galaxies;

namespace SandboxShip.Sim.Tests;

public class GhostsAiTests
{
    static readonly Side K = Faction.Klaed, N = Faction.Nairan;
    static readonly int East = GalaxyMap.Capitals[1];

    /// <summary>The Nairan think, at `difficulty`, with nothing to spend and nothing else to move; the Kla'ed only do what the test says.</summary>
    static Galaxy Quiet(Difficulty difficulty)
    {
        var g = CreateGalaxy(Faction.Klaed, [Faction.Nairan], false, errants: false, incidents: false);
        g.Player = (Faction)99;
        foreach (var f in g.Factions.Values) f.AI = null;
        g.Factions[N].AI = new GalaxyAIState { Difficulty = difficulty };
        g.Truces.Clear();
        g.Fleets.Clear();
        g.Factions[N].Credits = 0;
        return g;
    }

    /// <summary>A planet next to the Nairan capital, made the Kla'ed's, with a station and something in its queue.</summary>
    static Planet Target(Galaxy g)
    {
        var p = g.Planets[Neighbours(g, East).First(id => g.Planets[id].Owner is null)];
        (p.Owner, p.Station) = (K, 2);
        p.Units.Add(new GalaxyQueueItem { Kind = GalaxyBuildKind.Ship, Cls = ShipClass.Frigate, Remaining = 900, Total = 900 });
        return p;
    }

    static void Run(Galaxy g, double seconds)
    {
        for (var t = 0.0; t < seconds; t += Step) StepGalaxy(g);
    }

    /// <summary>The ghosts' generator at a state whose first draws are all high: no roll finds anyone out.</summary>
    static void Unseen(Galaxy g)
    {
        for (long s = 1; ; s++)
        {
            var state = s;
            var good = true;
            for (var i = 0; i < 10 && good; i++) good = Rng.ParkMiller(ref state) >= 0.6;
            if (!good) continue;
            g.GhostSeed = s;
            return;
        }
    }

    [Fact]
    public void A_normal_ai_sends_its_ghosts_to_spy_then_stop_the_production_of_a_rival_planet_and_brings_them_home()
    {
        var g = Quiet(Difficulty.Normal);
        Unseen(g);
        var target = Target(g);
        var ghost = AddShipsAt(g, N, East, new ShipCounts { [ShipClass.Stealth] = 2 })!;
        var done = new List<GhostMissionDone>();
        var away = false;
        for (var t = 0.0; t < 150; t += Step)
        {
            StepGalaxy(g);
            done.AddRange(g.Events.OfType<GhostMissionDone>());
            g.Events.Clear();
            away |= ghost.At == target.Id;
        }
        Assert.True(away);
        // First it spied, then it stopped the production; nothing else, and nothing that costs a rival credits or starts a fight.
        Assert.Equal([GhostMission.Spy, GhostMission.SabotageProduction], done.Select(d => d.Mission).ToList());
        Assert.All(done, d => Assert.Equal(N, d.Side));
        Assert.Empty(g.Battles);
        // Home again, nothing left to do but wait for the next sortie. What the AI bought meanwhile goes where it likes.
        Assert.Equal(East, ghost.At);
        Assert.DoesNotContain(g.Fleets.Values, f => f.Side == N && f.IsGhost && f.At is int at && at != East);
    }

    [Fact]
    public void An_ai_detaches_the_stealth_cruisers_of_a_fleet_into_a_ghost_of_their_own()
    {
        var g = Quiet(Difficulty.Normal);
        Unseen(g);
        var target = Target(g);
        // The frigates are held back from striking the rival (the AI rests between two strikes): only the cruisers go to it.
        g.Factions[N].AI!.Regroup = 1e9;
        Assert.NotNull(target);
        var fleet = AddShipsAt(g, N, East, new ShipCounts { [ShipClass.Frigate] = 2, [ShipClass.Stealth] = 3 })!;
        Run(g, 10);
        // Whatever the frigates did meanwhile, no fleet but a ghost holds a stealth cruiser any more.
        Assert.DoesNotContain(g.Fleets.Values, f => f.Side == N && !f.IsGhost && f.Ships.Of(ShipClass.Stealth) > 0);
        Assert.Equal(0, fleet.Ships.Of(ShipClass.Stealth));
        var ghost = Assert.Single(g.Fleets.Values, f => f.Side == N && f.IsGhost);
        Assert.Equal(3, ghost.Ships.Of(ShipClass.Stealth));
        Assert.True(ghost.To is not null || ghost.At == target.Id);
    }

    [Fact]
    public void The_easy_ai_does_not_use_its_ghosts()
    {
        var g = Quiet(Difficulty.Easy);
        Target(g);
        var ghost = AddShipsAt(g, N, East, new ShipCounts { [ShipClass.Stealth] = 2 })!;
        Run(g, 60);
        Assert.Equal(East, ghost.At);
        Assert.Empty(g.Events.OfType<GhostMissionDone>());
    }

    [Fact]
    public void An_ai_sweeps_an_important_planet_just_sabotaged_and_only_one_that_pays_a_sweep()
    {
        var g = Quiet(Difficulty.Normal);
        Unseen(g);
        var front = Target(g);
        g.Factions[N].Credits = 0;
        // The ghost is the Kla'ed's, at a Nairan planet of station level 2 with the credits to sweep it: the Nairan do not know it is there.
        front.Owner = N;
        g.Factions[N].Credits = 5000;
        var ghost = AddShipsAt(g, K, front.Id, new ShipCounts { [ShipClass.Stealth] = 2 })!;
        Assert.True(StartMission(g, K, ghost.Id, GhostMission.SabotageProduction).Ok);
        var swept = new List<GhostSwept>();
        for (var t = 0.0; t < 40 && swept.Count == 0; t += Step)
        {
            StepGalaxy(g);
            swept.AddRange(g.Events.OfType<GhostSwept>());
        }
        var sweep = Assert.Single(swept);
        Assert.Equal((front.Id, N), (sweep.PlanetId, sweep.Side));
        Assert.True(ghost.Revealed || sweep.Found == 0);
        // Without the credits it does not sweep; the easy AI never does.
        var poor = Quiet(Difficulty.Normal);
        Unseen(poor);
        var pf = Target(poor);
        pf.Owner = N;
        poor.Factions[N].Credits = 100;
        var pg = AddShipsAt(poor, K, pf.Id, new ShipCounts { [ShipClass.Stealth] = 2 })!;
        Assert.True(StartMission(poor, K, pg.Id, GhostMission.SabotageProduction).Ok);
        Run(poor, 40);
        Assert.Empty(poor.Events.OfType<GhostSwept>());
        var easy = Quiet(Difficulty.Easy);
        Unseen(easy);
        var ef = Target(easy);
        ef.Owner = N;
        easy.Factions[N].Credits = 5000;
        var eg = AddShipsAt(easy, K, ef.Id, new ShipCounts { [ShipClass.Stealth] = 2 })!;
        Assert.True(StartMission(easy, K, eg.Id, GhostMission.SabotageProduction).Ok);
        Run(easy, 40);
        Assert.Empty(easy.Events.OfType<GhostSwept>());
    }

    [Fact]
    public void The_ai_owns_at_most_two_stealth_cruisers_and_the_easy_ai_none()
    {
        foreach (var difficulty in new[] { Difficulty.Normal, Difficulty.Hard, Difficulty.Easy })
        {
            var most = 0;
            for (var seed = 1; seed <= 6; seed++)
            {
                var g = CreateGalaxy(Faction.Klaed, [Faction.Nairan], false, seed: seed, errants: false, incidents: false);
                g.Player = (Faction)99;
                g.Factions[K].AI = null;
                g.Factions[N].AI = new GalaxyAIState { Difficulty = difficulty };
                g.Truces.Clear();
                g.Factions[N].Credits = 1_000_000;
                foreach (var p in g.Planets.Where(p => p.Owner == N)) p.Station = 3;
                for (var t = 0.0; t < 600; t += Step)
                {
                    StepGalaxy(g);
                    if (t % 5 < Step) most = Math.Max(most, ClassCount(g, N, ShipClass.Stealth));
                    g.Events.Clear();
                    if (g.Winner is not null) break;
                }
            }
            if (difficulty == Difficulty.Easy) Assert.Equal(0, most);
            else Assert.InRange(most, 0, 2);
        }
    }
}
