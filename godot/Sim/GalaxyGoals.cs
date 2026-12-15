// A common goal between allies (not in the web version): a player and an allied AI take one enemy
// planet together, within a time. The AI brings its share by what it does anyway, wage war: the
// planet gets the better of its offensive's choice (GalaxyAi.Offensive), and what each side brings
// is the fleets it sends there. Taken by either (or their allies), the goal is reached: the AI trusts
// the player more, and the player's word is worth more; missed, the player that sent less than
// half its part loses both. One kind of goal only: taking a planet. Defending one, or destroying a
// fleet, are not done.
using SandboxShip.Sim.Data;
using static SandboxShip.Sim.Galaxies;

namespace SandboxShip.Sim;

/// <summary>
/// A planet two allies mean to take: `A` the player who set it, `B` the AI that follows. `Need` is the force the planet takes
/// (fleet value of the sides together), `ShareA` and `ShareB` the most each brought towards it, `Remaining` galaxy seconds left.
/// </summary>
public sealed class Goal
{
    public Side A, B;
    public int Planet;
    public double Remaining, Need, ShareA, ShareB;
}

public sealed partial class Galaxy
{
    /// <summary>The goals allies set themselves, one at a time between two of them.</summary>
    public List<Goal> Goals = [];
}

public static partial class Galaxies
{
    /// <summary>
    /// Galaxy seconds a goal lasts (forty-five turns), the least force it asks, and the share of the player's half it must have brought
    /// (half of it) not to be blamed when the planet is not taken in time.
    /// </summary>
    public const double GoalTime = 45 * Ancients.Turn, GoalFloor = 400, GoalPart = 0.5;
    /// <summary>How many times what guards the planet the force it takes: its guard is not all it faces.</summary>
    const double GoalMargin = 1.5;
    /// <summary>What a goal reached gives the AI's trust and the player's word, what one missed by the player takes away.</summary>
    public const double GoalTrust = 15, GoalWord = 5, GoalBlameTrust = -15, GoalBlameWord = -8;

    /// <summary>The goal `a` and `b` share, if any.</summary>
    public static Goal? GoalOf(Galaxy g, Side a, Side b)
    {
        foreach (var x in g.Goals)
        {
            if ((x.A == a && x.B == b) || (x.A == b && x.B == a)) return x;
        }
        return null;
    }

    /// <summary>The planet an AI's allies set it to take, if any: its offensive turns to it (GalaxyAi.Offensive).</summary>
    public static int? GoalAim(Galaxy g, Side ai)
    {
        if (g.Goals.Count == 0) return null;
        foreach (var x in g.Goals)
        {
            if (x.B == ai) return x.Planet;
        }
        return null;
    }

    /// <summary>
    /// Whether the player `from` may set the allied AI `with` the goal of taking `planet`: an enemy planet of both (a faction at war with
    /// both), next to a planet of one or of the allies of one, no goal between them already. Never in the tutorial.
    /// </summary>
    public static Result CanSetGoal(Galaxy g, Side from, Side with, int planet)
    {
        if (!g.Factions.TryGetValue(from, out var a) || !g.Factions.TryGetValue(with, out var b) || a.AI is not null || b.AI is null || a.Eliminated || b.Eliminated || g.Tutorial)
            return Result.Fail("Aucun accord possible");
        if (!Allies(g, from, with)) return Result.Fail("Il faut une alliance");
        if (GoalOf(g, from, with) is not null) return Result.Fail("Un objectif est déjà en cours");
        if ((uint)planet >= (uint)g.Planets.Count || g.Planets[planet].Owner is not Side owner || !g.Factions.TryGetValue(owner, out var o) || o.Eliminated
            || !AtWar(g, owner, from) || !AtWar(g, owner, with)) return Result.Fail("Ce n'est pas une planète de votre ennemi commun");
        return Neighbours(g, planet).Exists(n => g.Planets[n].Owner is Side mine && (Allies(g, mine, from) || Allies(g, mine, with)))
            ? Result.OK : Result.Fail("Planète trop loin de vos frontières");
    }

    /// <summary>What the planet takes: its guard once and a half, GoalFloor at the least.</summary>
    public static double GoalNeed(Galaxy g, int planet) => Math.Max(GoalFloor, Math.Ceiling(DefenseValue(g, g.Planets[planet]) * GoalMargin));

    /// <summary>The player sets its allied AI a goal: take `planet` within GoalTime.</summary>
    public static Result SetGoal(Galaxy g, Side from, Side with, int planet)
    {
        var can = CanSetGoal(g, from, with, planet);
        if (!can.Ok) return can;
        g.Goals.Add(new Goal { A = from, B = with, Planet = planet, Remaining = GoalTime, Need = GoalNeed(g, planet) });
        Note(g, new DiploNews(NewsKind.GoalSet, from, with, planet, GoalNeed(g, planet)));
        return Result.OK;
    }

    /// <summary>What `side` brings to bear on a planet at this moment: the value of its fleets that stand there or are headed there.</summary>
    static double Engaged(Galaxy g, Side side, int planet)
    {
        var s = 0.0;
        foreach (var f in g.Fleets.Values)
        {
            if (f.Side != side) continue;
            var heading = f.At ?? (f.Path.Count > 0 ? f.Path[^1] : f.To ?? -1);
            if (heading == planet) s += FleetStrength(f);
        }
        return s;
    }

    /// <summary>
    /// Goals advance: what each side sends towards the planet is counted (the most it ever sent at once); taken by either partner or an
    /// ally of one, a goal is reached; its planet in the hands of no one still at war with both, it is void (nobody is to blame);
    /// out of time, the player is blamed when it sent less than GoalPart of its half. An alliance that ended takes its goal with it.
    /// </summary>
    static void UpdateGoals(Galaxy g, double dt)
    {
        for (var i = g.Goals.Count - 1; i >= 0; i--)
        {
            var x = g.Goals[i];
            if (!g.Factions.TryGetValue(x.A, out var a) || !g.Factions.TryGetValue(x.B, out var b) || a.Eliminated || b.Eliminated || !Allies(g, x.A, x.B))
            {
                g.Goals.RemoveAt(i);
                continue;
            }
            x.Remaining -= dt;
            x.ShareA = Math.Max(x.ShareA, Engaged(g, x.A, x.Planet));
            x.ShareB = Math.Max(x.ShareB, Engaged(g, x.B, x.Planet));
            var owner = g.Planets[x.Planet].Owner;
            if (owner is Side taker && (Allies(g, taker, x.A) || Allies(g, taker, x.B)))
            {
                g.Goals.RemoveAt(i);
                Trusts(g, x.B, x.A, GoalTrust, cause: TrustCause.Goal, act: ActKind.GoalReached);
                Repute(g, x.A, GoalWord);
                Note(g, new DiploNews(NewsKind.GoalReached, x.A, x.B, x.Planet));
            }
            else if (owner is not Side foe || !g.Factions.TryGetValue(foe, out var f) || f.Eliminated || !AtWar(g, foe, x.A) || !AtWar(g, foe, x.B))
            {
                g.Goals.RemoveAt(i);
                Note(g, new DiploNews(NewsKind.GoalVoid, x.A, x.B, x.Planet));
            }
            else if (x.Remaining <= 0)
            {
                g.Goals.RemoveAt(i);
                var blamed = x.ShareA < x.Need / 2 * GoalPart;
                if (blamed)
                {
                    Trusts(g, x.B, x.A, GoalBlameTrust, cause: TrustCause.Goal, act: ActKind.GoalDropped);
                    Repute(g, x.A, GoalBlameWord);
                }
                Note(g, new DiploNews(NewsKind.GoalMissed, x.A, x.B, x.Planet, blamed ? 1 : 0));
            }
        }
    }

    /// <summary>Whether a goal is as a save or a snapshot gives it: its sides and planet known, its times and shares numbers.</summary>
    internal static bool SaneGoal(Galaxy g, Goal x) =>
        g.Factions.ContainsKey(x.A) && g.Factions.ContainsKey(x.B) && x.A != x.B && (uint)x.Planet < (uint)g.Planets.Count
        && double.IsFinite(x.Remaining) && double.IsFinite(x.Need) && double.IsFinite(x.ShareA) && double.IsFinite(x.ShareB)
        && x.Need >= 0 && x.ShareA >= 0 && x.ShareB >= 0 && x.Remaining <= 1e5 && x.Need <= 1e9 && x.ShareA <= 1e9 && x.ShareB <= 1e9;
}
