// A common goal between allies (not in the web version): a player and an allied AI set themselves one task, within a time.
// Three kinds. Taking an enemy planet: the AI brings its share by what it does anyway, wage war (the planet gets the better
// of its offensive's choice, GalaxyAi.Offensive), and what each side brings is the fleets it sends there. Defending a planet
// of one of them that a common enemy threatens: held to the end, with a force of both there (the AI treats the planet as
// its own to defend, GalaxyAi.Command). Destroying a fleet of a common enemy: the value of its ships that the allies
// destroy, counted battle by battle (CreditGoals), so that a fleet that merges, splits, falls back or is rebuilt cannot
// lose the goal its way. Reached, the AI trusts the player more and the player's word is worth more; missed, the player
// that brought less than a quarter of the need loses both.
using SandboxShip.Sim.Data;
using static SandboxShip.Sim.Galaxies;

namespace SandboxShip.Sim;

/// <summary>What a goal asks. `Take` is first: a save without the field, or a goal of before, is a planet to take. New kinds go last: their numbers travel and are saved.</summary>
public enum AimKind { Take, Defend, Destroy }

/// <summary>
/// A task two allies set themselves: `A` the player, `B` the AI. `Need` is the force it takes (Take: the fleet value of the sides together
/// at the planet; Defend: the same, against the threat; Destroy: the value of the ships to destroy), `ShareA` and `ShareB` what each
/// brought towards it (the most it ever had there, or for Destroy the value it destroyed), `Remaining` galaxy seconds left.
/// </summary>
public sealed class Goal
{
    public Side A, B;
    /// <summary>The planet to take, to hold, or where the fleet to destroy was last seen.</summary>
    public int Planet;
    public double Remaining, Need, ShareA, ShareB;
    public AimKind Kind;
    /// <summary>Destroy: the side whose ships are to be destroyed; Defend: the strongest enemy at the planet's gates, when the goal was set.</summary>
    public Side? Foe;
    /// <summary>Destroy: the value of that side's ships the allies destroyed since (`ShareA` and `ShareB` are the parts of the two, their allies bring the rest).</summary>
    public double Done;
    /// <summary>Destroy: the fleet that was designated, as far as it can be followed (0 once lost: it merged into another, or fell); only its place is kept then.</summary>
    public int Fleet;
}

/// <summary>A fleet of an enemy of two allies that they may be set to destroy: the side, the planet it stands at, the value of its ships there.</summary>
public readonly record struct Quarry(Side Foe, int Planet, double Value);

public sealed partial class Galaxy
{
    /// <summary>The goals allies set themselves, one at a time between two of them.</summary>
    public List<Goal> Goals = [];
}

public static partial class Galaxies
{
    /// <summary>
    /// Galaxy seconds a goal lasts (forty-five turns), the least force it asks, and the share of the player's half it must have brought
    /// (half of it) not to be blamed when the goal is missed.
    /// </summary>
    public const double GoalTime = 45 * Ancients.Turn, GoalFloor = 400, GoalPart = 0.5;
    /// <summary>How many times what guards the planet, or threatens it, the force it takes: its guard is not all it faces.</summary>
    const double GoalMargin = 1.5;
    /// <summary>What a goal reached gives the AI's trust and the player's word, what one missed by the player takes away.</summary>
    public const double GoalTrust = 15, GoalWord = 5, GoalBlameTrust = -15, GoalBlameWord = -8;
    /// <summary>The least a fleet is worth to be hunted, and the least a threat is worth to be defended against.</summary>
    public const double FleetFloor = 300;
    /// <summary>How much of an AI's own fleets a fleet it proposes to destroy may be worth, at most.</summary>
    public const double HuntEdge = 0.8;

    /// <summary>The goal `a` and `b` share, if any.</summary>
    public static Goal? GoalOf(Galaxy g, Side a, Side b)
    {
        foreach (var x in g.Goals)
        {
            if ((x.A == a && x.B == b) || (x.A == b && x.B == a)) return x;
        }
        return null;
    }

    /// <summary>The planet an AI's allies set it to take, or where they set it to destroy a fleet, if any: its offensive turns to it (GalaxyAi.Offensive).</summary>
    public static int? GoalAim(Galaxy g, Side ai)
    {
        if (g.Goals.Count == 0) return null;
        foreach (var x in g.Goals)
        {
            if (x.B == ai && x.Kind != AimKind.Defend) return x.Planet;
        }
        return null;
    }

    /// <summary>The planet an AI's allies set it to defend, if any: its fleets there stay, and it defends it as its own, an ally's included (GalaxyAi.Command).</summary>
    public static int? GoalGuard(Galaxy g, Side ai)
    {
        if (g.Goals.Count == 0) return null;
        foreach (var x in g.Goals)
        {
            if (x.B == ai && x.Kind == AimKind.Defend) return x.Planet;
        }
        return null;
    }

    /// <summary>Where an AI's allies set it to destroy a fleet, if they did: its fleets strike there first, when they can (GalaxyAi.Command).</summary>
    public static int? GoalHunt(Galaxy g, Side ai)
    {
        if (g.Goals.Count == 0) return null;
        foreach (var x in g.Goals)
        {
            if (x.B == ai && x.Kind == AimKind.Destroy) return x.Planet;
        }
        return null;
    }

    /// <summary>What a side's fleets are worth together.</summary>
    public static double Muster(Galaxy g, Side side)
    {
        var s = 0.0;
        foreach (var f in g.Fleets.Values)
        {
            if (f.Side == side && !Captive(f)) s += FleetStrength(f);
        }
        return s;
    }

    /// <summary>The planet and the planets one lane from it.</summary>
    static List<int> Gates(Galaxy g, int planet)
    {
        var near = Neighbours(g, planet);
        return [planet, .. near];
    }

    /// <summary>
    /// What the enemies of both `a` and `b` that `a` sees (its allies' eyes included) bring to the gates of a planet: the fleets there, one lane
    /// from it, or on their way to it, at war with both; `foe` the strongest of those sides. Ghosts that are not found out are not seen.
    /// </summary>
    public static double CommonThreat(Galaxy g, Side a, Side b, int planet, out Side? foe)
    {
        var gates = Gates(g, planet);
        var seen = VisiblePlanets(g, a);
        var by = new Dictionary<Side, double>();
        foreach (var f in g.Fleets.Values)
        {
            if (!g.Factions.TryGetValue(f.Side, out var side) || side.Eliminated || !AtWar(g, f.Side, a) || !AtWar(g, f.Side, b) || Lurking(g, f)) continue;
            var close = f.At is int at ? gates.Contains(at) : f.To is int to && gates.Contains(to);
            if (!close || !FleetVisible(g, a, f, seen)) continue;
            by[f.Side] = by.GetValueOrDefault(f.Side) + FleetStrength(f);
        }
        foe = null;
        var total = 0.0;
        foreach (var (s, v) in by)
        {
            total += v;
            if (foe is null || v > by[foe.Value]) foe = s;
        }
        return total;
    }

    /// <summary>
    /// The fleets of an enemy of both that `from` sees docked within two lanes of a planet of `from` or `with`, worth FleetFloor at least: each side's
    /// ships at a planet, as MergeFleets keeps them (one fleet there), strongest first.
    /// </summary>
    public static List<Quarry> Quarries(Galaxy g, Side from, Side with)
    {
        var found = new List<Quarry>();
        var seen = VisiblePlanets(g, from);
        var mine = new HashSet<int>();
        foreach (var p in g.Planets)
        {
            if (p.Owner != from && p.Owner != with) continue;
            mine.Add(p.Id);
            foreach (var n in Neighbours(g, p.Id))
            {
                mine.Add(n);
                foreach (var m in Neighbours(g, n)) mine.Add(m);
            }
        }
        var value = new Dictionary<(Side, int), double>();
        foreach (var f in g.Fleets.Values)
        {
            if (f.At is not int at || f.BattleId is not null || !mine.Contains(at) || !g.Factions.TryGetValue(f.Side, out var foe) || foe.Eliminated
                || !AtWar(g, f.Side, from) || !AtWar(g, f.Side, with) || Lurking(g, f) || !FleetVisible(g, from, f, seen)) continue;
            value[(f.Side, at)] = value.GetValueOrDefault((f.Side, at)) + Battle.FleetValue(f.Ships, f.Heroes);
        }
        foreach (var ((foe, at), v) in value)
        {
            if (v >= FleetFloor) found.Add(new Quarry(foe, at, v));
        }
        found.Sort((x, y) => y.Value.CompareTo(x.Value));
        return found;
    }

    /// <summary>
    /// Whether the player `from` may set the allied AI `with` this goal: Take, an enemy planet of both (a faction at war with both), next to a
    /// planet of one or of the allies of one; Defend, a planet of one of the two that an enemy of both threatens (CommonThreat, FleetFloor at
    /// least); Destroy, the fleet of `foe` docked at `planet` (Quarries), worth no more than the allies' fleets together. No goal between
    /// them already, never in the tutorial.
    /// </summary>
    public static Result CanSetGoal(Galaxy g, Side from, Side with, int planet, AimKind kind = AimKind.Take, Side? foe = null)
    {
        if (!g.Factions.TryGetValue(from, out var a) || !g.Factions.TryGetValue(with, out var b) || a.AI is not null || b.AI is null || a.Eliminated || b.Eliminated || g.Tutorial)
            return Result.Fail("Aucun accord possible");
        if (!Allies(g, from, with)) return Result.Fail("Il faut une alliance");
        if (GoalOf(g, from, with) is not null) return Result.Fail("Un objectif est déjà en cours");
        if ((uint)planet >= (uint)g.Planets.Count || !Enum.IsDefined(kind)) return Result.Fail("Aucun accord possible");
        switch (kind)
        {
            case AimKind.Defend:
                if (g.Planets[planet].Owner != from && g.Planets[planet].Owner != with) return Result.Fail("Ce n'est pas une planète de l'un de vous deux");
                return CommonThreat(g, from, with, planet, out _) >= FleetFloor ? Result.OK : Result.Fail("Aucun ennemi commun ne la menace");
            case AimKind.Destroy:
                if (foe is not Side target || !Quarries(g, from, with).Exists(q => q.Foe == target && q.Planet == planet)) return Result.Fail("Cette flotte n'est pas à portée, ou plus vue");
                return QuarryValue(g, from, planet, target) <= Muster(g, from) + Muster(g, with) ? Result.OK : Result.Fail("Cette flotte est trop forte pour vous deux");
        }
        if (g.Planets[planet].Owner is not Side owner || !g.Factions.TryGetValue(owner, out var o) || o.Eliminated
            || !AtWar(g, owner, from) || !AtWar(g, owner, with)) return Result.Fail("Ce n'est pas une planète de votre ennemi commun");
        return Neighbours(g, planet).Exists(n => g.Planets[n].Owner is Side mine && (Allies(g, mine, from) || Allies(g, mine, with)))
            ? Result.OK : Result.Fail("Planète trop loin de vos frontières");
    }

    /// <summary>What the planet takes: its guard once and a half, GoalFloor at the least.</summary>
    public static double GoalNeed(Galaxy g, int planet) => Math.Max(GoalFloor, Math.Ceiling(DefenseValue(g, g.Planets[planet]) * GoalMargin));

    /// <summary>What it takes to hold a planet against the enemies at its gates: once and a half their strength, GoalFloor at the least.</summary>
    public static double GoalNeed(Galaxy g, Side from, Side with, int planet) =>
        Math.Max(GoalFloor, Math.Ceiling(CommonThreat(g, from, with, planet, out _) * GoalMargin));

    /// <summary>What `foe` has docked at `planet`, as `from` sees it: the value of those ships (what the goal asks to destroy).</summary>
    static double QuarryValue(Galaxy g, Side from, int planet, Side foe)
    {
        foreach (var q in Quarries(g, from, from)) if (q.Foe == foe && q.Planet == planet) return q.Value;
        return 0;
    }

    /// <summary>
    /// The player sets its allied AI a goal within GoalTime: take `planet`, hold it, or destroy the ships `foe` has docked there. Destroy asks
    /// for them to the last one: their value at this moment, rounded up.
    /// </summary>
    public static Result SetGoal(Galaxy g, Side from, Side with, int planet, AimKind kind = AimKind.Take, Side? foe = null)
    {
        var can = CanSetGoal(g, from, with, planet, kind, foe);
        if (!can.Ok) return can;
        var x = new Goal { A = from, B = with, Planet = planet, Remaining = GoalTime, Kind = kind };
        switch (kind)
        {
            case AimKind.Defend:
                x.Need = GoalNeed(g, from, with, planet);
                CommonThreat(g, from, with, planet, out x.Foe);
                break;
            case AimKind.Destroy:
                x.Foe = foe;
                x.Need = Math.Ceiling(Quarries(g, from, with).First(q => q.Foe == foe && q.Planet == planet).Value);
                var fleet = FleetsAt(g, planet, foe).Where(f => !Lurking(g, f)).OrderByDescending(FleetStrength).FirstOrDefault();
                x.Fleet = fleet?.Id ?? 0;
                break;
            default:
                x.Need = GoalNeed(g, planet);
                break;
        }
        g.Goals.Add(x);
        Note(g, new DiploNews(NewsKind.GoalSet, from, with, planet, x.Need, kind));
        return Result.OK;
    }

    /// <summary>What `side` brings to bear on a planet at this moment: the value of its fleets that stand there or are headed there.</summary>
    static double Engaged(Galaxy g, Side side, int planet)
    {
        var s = 0.0;
        foreach (var f in g.Fleets.Values)
        {
            if (f.Side != side || Captive(f)) continue;
            var heading = f.At ?? (f.Path.Count > 0 ? f.Path[^1] : f.To ?? -1);
            if (heading == planet) s += FleetStrength(f);
        }
        return s;
    }

    /// <summary>
    /// The ships of an enemy a battle destroyed count towards the goals that ask for them (Destroy): the value the allies' side destroyed goes
    /// to its part, and to the goal's total; their allies' counts for the total only.
    /// </summary>
    static void CreditGoals(Galaxy g, GalaxyBattle b, BattleToll toll)
    {
        foreach (var (lost, killer, losses) in new[] { (b.Attacker, b.Defender, toll.Attacker), (b.Defender, b.Attacker, toll.Defender) })
        {
            var value = Battle.FleetValue(losses.Ships, losses.Heroes);
            if (value <= 0) continue;
            foreach (var x in g.Goals)
            {
                if (x.Kind != AimKind.Destroy || x.Foe != lost) continue;
                if (killer == x.A) x.ShareA += value;
                else if (killer == x.B) x.ShareB += value;
                else if (!Allies(g, killer, x.A) && !Allies(g, killer, x.B)) continue;
                x.Done += value;
            }
        }
    }

    /// <summary>
    /// A goal to destroy a fleet follows it as far as it is seen (by the player or the AI): the fleet's id while it lasts, else the fleet of
    /// the same side where it was last (it merged); where it stands, or heads, is the planet the AI turns to. Out of sight, its last place stands.
    /// </summary>
    static void Follow(Galaxy g, Goal x)
    {
        if (x.Foe is not Side foe) return;
        if (!(x.Fleet > 0 && g.Fleets.TryGetValue(x.Fleet, out var f) && f.Side == foe))
        {
            f = FleetsAt(g, x.Planet, foe).Where(q => !Lurking(g, q)).OrderByDescending(FleetStrength).FirstOrDefault();
            x.Fleet = f?.Id ?? 0;
        }
        if (f is null || f.BattleId is not null || (!FleetVisible(g, x.A, f) && !FleetVisible(g, x.B, f))) return;
        x.Planet = f.At ?? f.To ?? x.Planet;
    }

    /// <summary>Whether `x`'s planet is held by the alliance (its owner is one of the two or an ally of one).</summary>
    static bool Held(Galaxy g, Goal x) => g.Planets[x.Planet].Owner is Side o && (Allies(g, o, x.A) || Allies(g, o, x.B));

    /// <summary>How a goal stands: still going, reached, void (nobody is to blame), or missed.</summary>
    enum Verdict { Pending, Reached, Void, Missed }

    /// <summary>
    /// Goals advance. Take: what each side sends towards the planet is counted (the most it ever sent at once); taken by either partner or an
    /// ally of one, the goal is reached; the planet in the hands of no one still at war with both, it is void (nobody is to blame). Defend: what
    /// each side keeps at the planet is counted the same; it falls, the goal is missed; held to the end with the need met and the player's
    /// quarter of it there, reached (a fight going on there is waited out). Destroy: the value destroyed is counted by CreditGoals; the need
    /// met, it is reached; the enemy gone or at peace with one of them, void. Out of time, missed: the player is blamed when it brought less
    /// than GoalPart of its half. An alliance that ended takes its goal with it.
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
            var before = x.Remaining;
            // Not below nothing: a defence over a planet still fought for outlives its time, and the replica refuses a negative time.
            x.Remaining = Math.Max(0, x.Remaining - dt);
            if (x.Kind == AimKind.Destroy)
            {
                if ((int)before != (int)x.Remaining) Follow(g, x);
            }
            else
            {
                x.ShareA = Math.Max(x.ShareA, Engaged(g, x.A, x.Planet));
                x.ShareB = Math.Max(x.ShareB, Engaged(g, x.B, x.Planet));
            }
            var verdict = x.Kind switch
            {
                AimKind.Defend => DefendVerdict(g, x),
                AimKind.Destroy => DestroyVerdict(g, x),
                _ => TakeVerdict(g, x),
            };
            if (verdict == Verdict.Pending) continue;
            g.Goals.RemoveAt(i);
            if (verdict == Verdict.Reached)
            {
                Trusts(g, x.B, x.A, GoalTrust, cause: TrustCause.Goal, act: ActKind.GoalReached);
                Repute(g, x.A, GoalWord);
                Note(g, new DiploNews(NewsKind.GoalReached, x.A, x.B, x.Planet, Aim: x.Kind));
            }
            else if (verdict == Verdict.Void) Note(g, new DiploNews(NewsKind.GoalVoid, x.A, x.B, x.Planet, Aim: x.Kind));
            else
            {
                var blamed = x.ShareA < Line(x);
                if (blamed)
                {
                    Trusts(g, x.B, x.A, GoalBlameTrust, cause: TrustCause.Goal, act: ActKind.GoalDropped);
                    Repute(g, x.A, GoalBlameWord);
                }
                Note(g, new DiploNews(NewsKind.GoalMissed, x.A, x.B, x.Planet, blamed ? 1 : 0, x.Kind));
            }
        }
    }

    /// <summary>What the player must have brought, at the least, not to be blamed for a goal missed: a quarter of the need (GoalPart of its half).</summary>
    public static double Line(Goal x) => x.Need / 2 * GoalPart;

    static Verdict TakeVerdict(Galaxy g, Goal x)
    {
        var owner = g.Planets[x.Planet].Owner;
        if (owner is Side taker && (Allies(g, taker, x.A) || Allies(g, taker, x.B))) return Verdict.Reached;
        if (owner is not Side foe || !g.Factions.TryGetValue(foe, out var f) || f.Eliminated || !AtWar(g, foe, x.A) || !AtWar(g, foe, x.B)) return Verdict.Void;
        return x.Remaining <= 0 ? Verdict.Missed : Verdict.Pending;
    }

    static Verdict DefendVerdict(Galaxy g, Goal x)
    {
        if (!Held(g, x)) return Verdict.Missed;
        // A fight over the planet at the last moment is let to end: it may still fall.
        if (x.Remaining > 0 || BattleAt(g, x.Planet)) return Verdict.Pending;
        return x.ShareA + x.ShareB >= x.Need && x.ShareA >= Line(x) ? Verdict.Reached : Verdict.Missed;
    }

    static Verdict DestroyVerdict(Galaxy g, Goal x)
    {
        if (x.Foe is not Side foe || !g.Factions.TryGetValue(foe, out var f) || f.Eliminated || !AtWar(g, foe, x.A) || !AtWar(g, foe, x.B)) return Verdict.Void;
        if (x.Done >= x.Need) return Verdict.Reached;
        return x.Remaining <= 0 ? Verdict.Missed : Verdict.Pending;
    }

    /// <summary>Whether a goal is as a save or a snapshot gives it: its sides and planet known, its times and shares numbers.</summary>
    internal static bool SaneGoal(Galaxy g, Goal x) =>
        g.Factions.ContainsKey(x.A) && g.Factions.ContainsKey(x.B) && x.A != x.B && (uint)x.Planet < (uint)g.Planets.Count && Enum.IsDefined(x.Kind)
        && double.IsFinite(x.Remaining) && double.IsFinite(x.Need) && double.IsFinite(x.ShareA) && double.IsFinite(x.ShareB) && double.IsFinite(x.Done)
        && x.Need >= 0 && x.ShareA >= 0 && x.ShareB >= 0 && x.Done >= 0 && x.Remaining <= 1e5 && x.Need <= 1e9 && x.ShareA <= 1e9 && x.ShareB <= 1e9 && x.Done <= 1e9
        && x.Fleet >= 0 && (x.Foe is not Side foe || g.Factions.ContainsKey(foe)) && (x.Kind != AimKind.Destroy || x.Foe is not null);
}
