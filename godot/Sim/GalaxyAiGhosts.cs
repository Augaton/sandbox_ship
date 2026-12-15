// The campaign AI's ghosts (GalaxyGhosts.cs): the normal and the hard AI buy a pair of stealth cruisers now and then, and
// send them, as a detachment alone, against a rival planet near them, the one they will strike next if there is one. There the
// ghosts spy, then stop the planet's production, and come home before their autonomy is spent. They never plunder and never
// ambush: a raid for credits against a human was judged too harsh, and the AI is no better at it. When one of its important
// planets has just been sabotaged, the AI pays a sweep of it, now and then. The easy AI does neither.
using SandboxShip.Sim.Data;
using static SandboxShip.Sim.Galaxies;

namespace SandboxShip.Sim;

public sealed partial class GalaxyAIState
{
    /// <summary>Galaxy seconds before the AI sends its ghosts on another sortie, and before it sweeps a planet again.</summary>
    public double GhostRest, SweepRest;
}

public static partial class GalaxyAi
{
    /// <summary>The most stealth cruisers the AI owns at once (ClassCount, queues included), and how far from home it sends them, in lanes.</summary>
    const int GhostCell = 2, SortieHops = 3;
    /// <summary>Galaxy seconds between two sorties, and between two sweeps; the greatest detection of a planet worth the risk.</summary>
    const double SortieRest = 90, SweepRest = 45;
    const int BoldDetection = 4;

    /// <summary>
    /// What the AI does with its ghosts and its sweeps at each thought: ghosts docked at home leave for a rival planet; those on
    /// one carry on with their work, or come home; a sweep follows a sabotage of a planet that matters. The easy AI does none of it.
    /// </summary>
    static void Ghosts(Galaxy g, Side side, GalaxyAIState ai, double interval)
    {
        ai.GhostRest = Math.Max(0, ai.GhostRest - interval);
        ai.SweepRest = Math.Max(0, ai.SweepRest - interval);
        if (Clumsy(ai)) return;
        Sweeping(g, side, ai);
        List<Fleet>? mine = null;
        foreach (var f in g.Fleets.Values)
        {
            if (f.Side == side && f.BattleId is null && f.Training is null && f.At is not null && f.Ships.Of(ShipClass.Stealth) > 0) (mine ??= []).Add(f);
        }
        if (mine is null) return;
        foreach (var f in mine)
        {
            var planet = g.Planets[f.At!.Value];
            if (f.IsGhost && HostileGround(g, planet, side))
            {
                if (!f.Revealed) Working(g, side, f, planet);
            }
            else if (planet.Owner is Side o && (o == side || Allies(g, o, side)) && ai.GhostRest <= 0 && Sortie(g, side, ai, f, planet)) break;
        }
    }

    /// <summary>
    /// Sends the stealth cruisers of a fleet docked at home (the whole fleet if it is a ghost already, else a detachment) at the rival
    /// planet nearest within SortieHops lanes, the next offensive's target first, but for planets that detect too much. True if they left.
    /// </summary>
    static bool Sortie(Galaxy g, Side side, GalaxyAIState ai, Fleet fleet, Planet home)
    {
        var hops = Hops(g, [home.Id]);
        var target = g.Planets
            .Where(p => HostileGround(g, p, side) && hops.TryGetValue(p.Id, out var h) && h <= SortieHops && !TutorialGalaxy.Spares(g, side, p.Id)
                && (!Known(g, side, p) || Detection(p) <= BoldDetection))
            .OrderBy(p => p.Id == ai.Target ? 0 : 1).ThenBy(p => hops[p.Id]).FirstOrDefault();
        if (target is null || FindPath(g, home.Id, target.Id) is not { } path) return false;
        // It stops at the first rival planet on its way: that is where it works.
        var stop = path.First(id => HostileGround(g, g.Planets[id], side));
        var ships = fleet.IsGhost ? null : new ShipCounts { [ShipClass.Stealth] = Math.Min(fleet.Ships.Of(ShipClass.Stealth), GhostMax) };
        if (!SendFleet(g, fleet.Id, stop, ships).Ok) return false;
        ai.GhostRest = SortieRest;
        return true;
    }

    /// <summary>A ghost on a rival planet: spy, then stop its production if there is any, while the autonomy lasts; else home.</summary>
    static void Working(Galaxy g, Side side, Fleet f, Planet planet)
    {
        if (f.Mission != GhostMission.None) return;
        var left = AutonomyLeft(g, f);
        if (left > MissionTime(GhostMission.Spy) + 5 && !Spied(g, side, planet.Id)) StartMission(g, side, f.Id, GhostMission.Spy);
        else if (left > MissionTime(GhostMission.SabotageProduction) + 5 && !Halted(g, planet.Id) && (planet.Station > 0 || planet.Units.Count + planet.Buildings.Count > 0))
            StartMission(g, side, f.Id, GhostMission.SabotageProduction);
        else if (NearestFriendly(g, side, planet.Id) is { } home) SendFleet(g, f.Id, home.Id);
    }

    /// <summary>
    /// A sweep of the planet that matters most among its own whose production was just stopped (that is how it learns an
    /// intruder is about), if the treasury can pay it several times over; one sweep at a time, each SweepRest seconds apart.
    /// </summary>
    static void Sweeping(Galaxy g, Side side, GalaxyAIState ai)
    {
        if (ai.SweepRest > 0 || g.Sabotages.Count == 0 || g.Factions[side].Credits < SweepCost * 4) return;
        var planet = g.Sabotages.Where(s => s.Kind == SabotageKind.Production && g.Planets[s.Planet].Owner == side).Select(s => g.Planets[s.Planet])
            .Where(p => p.Station >= 2 || Worth(p) >= 20).OrderByDescending(Worth).FirstOrDefault();
        if (planet is null || !Galaxies.Sweep(g, side, planet.Id).Ok) return;
        ai.SweepRest = SweepRest;
    }
}
