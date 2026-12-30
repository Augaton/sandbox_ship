// What a player and an AI say to each other beyond deals (not in the web version): a player asks an AI
// it likes for a reinforcement, which leaves a favour owed until it is returned; a threat an AI does not
// fear stays open for a while, to be kept (war) or to lapse (the player's word suffers); an AI writes
// to a player of its own accord, with a reason and a delay, one message at a time and not too often:
// its congratulations after a great deed, its warning when the player grows too strong. The other
// contacts (a truce, an alliance, trade, vision, a joint war, an ultimatum, a demand for tribute, a
// request for help) are offers as before (DealOffer), written to a player under the same rules
// (ContactGate). Nothing here concerns two AIs: they keep to what they did.
using SandboxShip.Sim.Data;
using static SandboxShip.Sim.Galaxies;

namespace SandboxShip.Sim;

/// <summary>
/// What a notice, an AI's word to a player (DealKind.Notice), is about: a great deed worth its congratulations, a power that worries it,
/// or a goal it proposes (`Defense`: to hold its planet, the offer's `Planet`, against `Target`; `Hunt`: to destroy the fleet `Target`
/// has at the offer's `Planet`); answered yes, the goal is set (Galaxies.SetGoal). New kinds go last: their numbers travel.
/// </summary>
public enum NoticeKind { Praise, Alarm, Defense, Hunt }

/// <summary>What a diplomatic news item (DiploNews) tells; `A` is always the player, `B` the AI, but for a goal or a threat's maker.</summary>
public enum NewsKind
{
    SupportGiven, ServiceReturned, ThreatOpened, ThreatHeld, ThreatLapsed, GoalSet, GoalReached, GoalMissed, GoalVoid, CounterAccepted, CounterRefused, Thanked, Reassured,
    Claimed, Coveted, ClaimTaken, ClaimLost, VassalFreed, VassalRevolt,
}

/// <summary>
/// Something that happened between a player (`A`) and an AI (`B`) that the diplomacy screen words in its thread: a support
/// given (`Amount` credits), a service returned, a threat opened (its credits, or its `Planet`), kept or lapsed, a goal set,
/// reached, missed (`Amount` 1: the player is blamed) or void (`Planet`; `Aim` what the goal asked), a counter-offer taken (`Amount`) or turned down,
/// thanks accepted, an AI reassured (`Amount` credits).
/// </summary>
public sealed record DiploNews(NewsKind Kind, Side A, Side B, int Planet = -1, double Amount = 0, AimKind Aim = AimKind.Take) : GalaxyEvent;

/// <summary>An ultimatum a player made that an AI defied, still open: kept by war (Galaxies.HoldThreat) or left to lapse.</summary>
public sealed class Threat
{
    public Side From, To;
    /// <summary>The planet the ultimatum demanded, or null for credits (`Amount`).</summary>
    public int? Planet;
    public double Amount;
    /// <summary>Galaxy seconds left to keep it.</summary>
    public double Remaining;
}

public sealed partial class Galaxy
{
    /// <summary>The threats players made that their targets defied, still open (none for another AI's).</summary>
    public List<Threat> Threats = [];
}

public sealed partial class GalaxyAIState
{
    /// <summary>Galaxy seconds left of the favour each player owes the AI for a support: the AI's trust is the lower for it until returned.</summary>
    public Dictionary<Side, double> Owed = [];
    /// <summary>Galaxy seconds before the AI supports each player again.</summary>
    public Dictionary<Side, double> SupportRest = [];
    /// <summary>Galaxy seconds before the AI writes a notice again (to any player).</summary>
    public double NoticeWait;
}

public static partial class Galaxies
{
    /// <summary>A threat an AI defied stays open this long (an ultimatum's own time): then it lapses.</summary>
    public const double ThreatTime = UltimatumTime;
    /// <summary>What a threat that lapses costs the maker's word, and what keeping it earns; what an AI forgives the maker of a threat that lapsed less.</summary>
    public const double ThreatLapsed = -15, ThreatKept = 3, ThreatMocked = 5;

    /// <summary>The credits an AI sends a player it supports, and the same to return the favour: nothing is gained or lost but time and trust.</summary>
    public const double SupportAmount = 300, ServiceCost = 300;
    /// <summary>Galaxy seconds a favour is owed (twelve turns), and an AI waits before it supports again (thirty).</summary>
    public const double ServiceTime = 12 * Ancients.Turn, SupportWait = 30 * Ancients.Turn;
    /// <summary>The trust a support costs the AI towards the player that asked, what returning the favour gives back, and a little more for the gesture.</summary>
    public const double ServiceTrust = 8, ServiceBonus = 4;
    /// <summary>The regard an AI needs of a player to support it.</summary>
    public const double SupportRegard = 25;

    /// <summary>Galaxy seconds an AI's word to a player waits for an answer; messages waiting for a player before the AIs hold their tongues; and between two notices of an AI.</summary>
    public const double ContactTime = 120, NoticeGap = 30 * Ancients.Turn;
    public const int ContactQueue = 3;
    /// <summary>Credits it costs to reassure a worried AI, the trust it gives, and what ignoring its warning takes off; the trust thanks give.</summary>
    public const double ReassureCost = 200, ReassureTrust = 6, NoticeIgnored = 4, ThanksTrust = 3;

    /// <summary>The credits a counter-offer to an ultimatum is, of what it asks; and the regard an AI needs of a player to take it.</summary>
    public const double CounterShare = 0.5, CounterRegard = 0;

    // ---- Contacts: what an AI may write to a player.

    /// <summary>How many offers of AIs a player has still to answer.</summary>
    public static int Backlog(Galaxy g, Side player)
    {
        var n = 0;
        foreach (var o in g.Offers)
        {
            if (o.To == player && g.Factions.TryGetValue(o.From, out var f) && f.AI is not null) n++;
        }
        return n;
    }

    /// <summary>
    /// Whether an AI may write to a player now, whatever it wants to say: never in the tutorial, nor while the opening peace stands
    /// between them, nor to a player with ContactQueue messages to answer already.
    /// </summary>
    static Result ContactGate(Galaxy g, Side from, Side to)
    {
        if (g.Tutorial || TruceOf(g, from, to) is { Opening: true }) return Result.Fail("Pas maintenant");
        return Backlog(g, to) >= ContactQueue ? Result.Fail("Trop de messages en attente") : Result.OK;
    }

    /// <summary>
    /// The player answers an AI that wrote (a notice answered yes): thanks, or a few credits to reassure the worried, a little trust either way;
    /// or the goal the AI proposed, set as the player sets one (the rules of the simulation hold it as much as when it was made).
    /// </summary>
    static Result Heed(Galaxy g, Side player, Side ai, DealOffer offer)
    {
        var about = offer.Note;
        if (about is NoticeKind.Defense or NoticeKind.Hunt)
            return SetGoal(g, player, ai, offer.Planet ?? -1, about == NoticeKind.Defense ? AimKind.Defend : AimKind.Destroy, offer.Target);
        if (about == NoticeKind.Alarm)
        {
            if (g.Factions[player].Credits < ReassureCost) return Result.Fail("Crédits insuffisants");
            g.Factions[player].Credits -= ReassureCost;
            g.Factions[ai].Credits += ReassureCost;
            Trusts(g, ai, player, ReassureTrust, cause: TrustCause.Notice, act: ActKind.Reassured);
            Note(g, new DiploNews(NewsKind.Reassured, player, ai, Amount: ReassureCost));
        }
        else
        {
            Trusts(g, ai, player, ThanksTrust, cause: TrustCause.Notice, act: ActKind.Thanked);
            Note(g, new DiploNews(NewsKind.Thanked, player, ai));
        }
        return Result.OK;
    }

    // ---- Support and favours.

    /// <summary>Whether `from`, a player, may ask `to`, an AI at peace with it or allied, for a reinforcement; and if not, why.</summary>
    public static Result CanAskSupport(Galaxy g, Side from, Side to)
    {
        if (!g.Factions.TryGetValue(from, out var a) || !g.Factions.TryGetValue(to, out var b) || a.AI is not null || b.AI is null || a.Eliminated || b.Eliminated || g.Tutorial)
            return Result.Fail("Aucun accord possible");
        if (!Allied(g, from, to) && !AtPeace(g, from, to)) return Result.Fail("Il faut la paix ou une alliance");
        var why = GalaxyAi.SupportWhy(g, to, from);
        return why == DealWhy.Yes ? Result.OK : Result.Fail(GalaxyAi.Reason(why));
    }

    /// <summary>
    /// A player asks an AI for a reinforcement: SupportAmount credits cross over now, the AI's trust falls by ServiceTrust until the
    /// favour is returned (ReturnService) or ServiceTime has passed. The simplest support that is safe: the AI's fleets keep their
    /// own orders, and no fleet may be sent to a planet of a side one is at peace with.
    /// </summary>
    public static Result AskSupport(Galaxy g, Side from, Side to)
    {
        var can = CanAskSupport(g, from, to);
        if (!can.Ok) return can;
        var ai = g.Factions[to].AI!;
        g.Factions[to].Credits -= SupportAmount;
        g.Factions[from].Credits += SupportAmount;
        ai.Owed[from] = ServiceTime;
        ai.SupportRest[from] = SupportWait;
        Trusts(g, to, from, -ServiceTrust, cause: TrustCause.Favor);
        Note(g, new DiploNews(NewsKind.SupportGiven, from, to, Amount: SupportAmount));
        return Result.OK;
    }

    /// <summary>A player pays an AI that supported it back, ServiceCost: the debt and its line in the AI's memory go, its trust returns, with a little more.</summary>
    public static Result ReturnService(Galaxy g, Side from, Side to)
    {
        if (!g.Factions.TryGetValue(from, out var a) || !g.Factions.TryGetValue(to, out var b) || a.AI is not null || b.AI is not { } ai || a.Eliminated || b.Eliminated)
            return Result.Fail("Aucun accord possible");
        if (!ai.Owed.ContainsKey(from)) return Result.Fail("Tu ne lui dois rien");
        if (a.Credits < ServiceCost) return Result.Fail("Crédits insuffisants");
        a.Credits -= ServiceCost;
        b.Credits += ServiceCost;
        ai.Owed.Remove(from);
        Forget(ai, from, ActKind.ServiceOwed);
        Trusts(g, to, from, ServiceTrust + ServiceBonus, cause: TrustCause.Favor);
        Repute(g, from, 2);
        Note(g, new DiploNews(NewsKind.ServiceReturned, from, to, Amount: ServiceCost));
        return Result.OK;
    }

    // ---- Threats.

    /// <summary>The threat `from` made `to` that is still open, if any.</summary>
    public static Threat? ThreatOf(Galaxy g, Side from, Side to)
    {
        foreach (var t in g.Threats)
        {
            if (t.From == from && t.To == to) return t;
        }
        return null;
    }

    /// <summary>An AI defied a player's ultimatum: the threat stays open ThreatTime (a player's own to another's goes through the offers).</summary>
    static void OpenThreat(Galaxy g, Side from, Side to, double amount, int? planet)
    {
        // Between AIs, nothing keeps a threat: the defiance is war at once, as it always was.
        if (g.Factions[from].AI is not null)
        {
            Defied(g, from, to);
            return;
        }
        g.Threats.Add(new Threat { From = from, To = to, Planet = planet, Amount = amount, Remaining = ThreatTime });
        Note(g, new DiploNews(NewsKind.ThreatOpened, from, to, planet ?? -1, amount));
    }

    /// <summary>The player keeps its threat: war is declared on the one that defied it, announced, no betrayal; its word is the better for it.</summary>
    public static Result HoldThreat(Galaxy g, Side from, Side to)
    {
        if (ThreatOf(g, from, to) is not { } t) return Result.Fail("Aucune menace en cours");
        g.Threats.Remove(t);
        Repute(g, from, ThreatKept);
        Note(g, new DiploNews(NewsKind.ThreatHeld, from, to, t.Planet ?? -1));
        Defied(g, from, to);
        return Result.OK;
    }

    /// <summary>Threats run out; one that lapses costs its maker's word, and the target mocks it. One whose sides are at war already, or gone, is dropped.</summary>
    static void UpdateThreats(Galaxy g, double dt)
    {
        for (var i = g.Threats.Count - 1; i >= 0; i--)
        {
            var t = g.Threats[i];
            if (!g.Factions.TryGetValue(t.From, out var a) || !g.Factions.TryGetValue(t.To, out var b) || a.Eliminated || b.Eliminated || !AtPeace(g, t.From, t.To))
            {
                g.Threats.RemoveAt(i);
                continue;
            }
            if ((t.Remaining -= dt) > 0) continue;
            g.Threats.RemoveAt(i);
            Repute(g, t.From, ThreatLapsed);
            Trusts(g, t.To, t.From, -ThreatMocked, cause: TrustCause.Ultimatum, act: ActKind.EmptyThreat);
            Note(g, new DiploNews(NewsKind.ThreatLapsed, t.From, t.To, t.Planet ?? -1, t.Amount));
        }
    }

    // ---- A counter-offer to an AI's ultimatum.

    /// <summary>What a player may pay to be let off an AI's ultimatum: CounterShare of the credits it asks, or of a planet's worth, to the ten.</summary>
    public static double CounterPrice(Galaxy g, DealOffer ultimatum)
    {
        var worth = ultimatum.Planet is int p && (uint)p < (uint)g.Planets.Count ? PlanetValue(g, g.Planets[p]) : ultimatum.Amount;
        return Math.Min(MaxTribute, Math.Max(10, Math.Round(worth * CounterShare / 10) * 10));
    }

    /// <summary>
    /// The player `player` answers the ultimatum `ai` made it with credits instead of what it asks: an AI that regards it enough
    /// (CounterRegard) takes them and lets it be; any other takes it for a refusal, and the war it announced comes.
    /// </summary>
    public static Result CounterUltimatum(Galaxy g, Side player, Side ai)
    {
        if (!g.Factions.TryGetValue(player, out var p) || !g.Factions.TryGetValue(ai, out var a) || p.AI is not null || a.AI is null) return Result.Fail("Aucun accord possible");
        var offer = g.Offers.Find(o => o.From == ai && o.To == player && o.Kind == DealKind.Ultimatum);
        if (offer is null) return Result.Fail("Aucune offre");
        var price = CounterPrice(g, offer);
        if (p.Credits < price) return Result.Fail("Crédits insuffisants");
        g.Offers.Remove(offer);
        if (Regard(g, ai, player) >= CounterRegard)
        {
            p.Credits -= price;
            a.Credits += price;
            Trusts(g, ai, player, 2, cause: TrustCause.Gifts, act: ActKind.CounterPaid);
            Note(g, new DiploNews(NewsKind.CounterAccepted, player, ai, offer.Planet ?? -1, price));
            return Result.OK;
        }
        Note(g, new DiploNews(NewsKind.CounterRefused, player, ai, offer.Planet ?? -1, price));
        Defied(g, ai, player);
        return Result.OK;
    }

    /// <summary>Whether a threat is as a save or a snapshot gives it: its sides and planet known, its times numbers.</summary>
    internal static bool SaneThreat(Galaxy g, Threat t) =>
        g.Factions.ContainsKey(t.From) && g.Factions.ContainsKey(t.To) && t.From != t.To && double.IsFinite(t.Remaining) && double.IsFinite(t.Amount) && t.Amount is >= 0 and <= MaxTribute
        && (t.Planet is not int p || (uint)p < (uint)g.Planets.Count);
}

public static partial class GalaxyAi
{
    /// <summary>
    /// Whether the AI `side` would give a player `from` the reinforcement it asks: its trust enough (SupportRegard), no favour already
    /// owed, not too soon after the last, and the credits to part with. The AI that bears a grudge says so.
    /// </summary>
    public static DealWhy SupportWhy(Galaxy g, Side side, Side from)
    {
        var ai = g.Factions[side].AI!;
        if (Grudge(g, side, from)) return DealWhy.Grudge;
        if (ai.Owed.ContainsKey(from)) return DealWhy.Owed;
        if (ai.SupportRest.ContainsKey(from)) return DealWhy.Rest;
        if (Regard(g, side, from) < SupportRegard) return DealWhy.NotTrusted;
        return g.Factions[side].Credits >= 2 * SupportAmount ? DealWhy.Yes : DealWhy.NoMeans;
    }

    /// <summary>
    /// The AIs that were at war with the faction a player has just taken a planet from, not at war with the player, and warm to it, congratulate
    /// it (a notice), each not too often (NoticeGap).
    /// </summary>
    public static void Praise(Galaxy g, Side taker, Side from)
    {
        if (g.Tutorial || g.Factions[taker].AI is not null) return;
        foreach (var f in g.Factions.Values)
        {
            if (f.AI is not { } ai || f.Eliminated || f.Id == taker || f.Id == from || Clumsy(ai) || ai.NoticeWait > 0) continue;
            if (!AtWar(g, f.Id, from) || AtWar(g, f.Id, taker) || Regard(g, f.Id, taker) < 10) continue;
            if (ProposeDeal(g, f.Id, taker, DealKind.Notice, note: NoticeKind.Praise).Ok) ai.NoticeWait = NoticeGap;
        }
    }

    /// <summary>
    /// An AI at peace with a player who dominates the galaxy warns it (a notice): it fears the league it may have to join. One at a
    /// time and not too often; no AI warns a player when there is none, nor in the tutorial.
    /// </summary>
    static void Warn(Galaxy g, Side side, GalaxyAIState ai)
    {
        if (ai.NoticeWait > 0 || g.Tutorial || Clumsy(ai) || !g.Factions.Values.Any(f => f.AI is null && !f.Eliminated)) return;
        if (Leader(g) is not Side top || top == side || g.Factions[top].AI is not null || !AtPeace(g, side, top) || Allied(g, side, top)) return;
        if (ProposeDeal(g, side, top, DealKind.Notice, note: NoticeKind.Alarm).Ok) ai.NoticeWait = NoticeGap;
    }

    /// <summary>
    /// An AI proposes a goal to a player it is allied with (a notice, shared with the others' wait): to defend its planet that an enemy of both
    /// threatens, else to destroy the fleet of an enemy of both that it sees and is the stronger of. Nothing without such a player, none
    /// with a goal already, in the tutorial, nor for the easy AI.
    /// </summary>
    public static void Rally(Galaxy g, Side side, GalaxyAIState ai)
    {
        if (ai.NoticeWait > 0 || g.Tutorial || Clumsy(ai)) return;
        foreach (var h in g.Factions.Values)
        {
            if (h.AI is not null || h.Eliminated || !Allied(g, side, h.Id) || GoalOf(g, h.Id, side) is not null) continue;
            var (planet, foe, note) = Proposal(g, side, h.Id);
            if (foe is null) continue;
            if (ProposeDeal(g, side, h.Id, DealKind.Notice, planet: planet, target: foe, note: note).Ok)
            {
                ai.NoticeWait = NoticeGap;
                return;
            }
        }
    }

    /// <summary>
    /// What an AI would have its ally do: defend its own planet most threatened by enemies of both (worth FleetFloor at least, and half of what
    /// holds the planet), unless it has asked for help there already; else destroy the strongest fleet of an enemy of both within its reach that is
    /// worth no more than HuntEdge of its own fleets. The foe is null when it has nothing to propose.
    /// </summary>
    static (int Planet, Side? Foe, NoticeKind Note) Proposal(Galaxy g, Side ai, Side human)
    {
        (int, Side?, NoticeKind) best = (-1, null, NoticeKind.Defense);
        var worst = 0.0;
        foreach (var p in g.Planets)
        {
            if (p.Owner != ai || g.Offers.Exists(o => o.From == ai && o.Kind == DealKind.Help && o.Planet == p.Id)) continue;
            var threat = CommonThreat(g, human, ai, p.Id, out var foe);
            if (threat < FleetFloor || threat * 2 < DefenseValue(g, p) || threat <= worst || !CanSetGoal(g, human, ai, p.Id, AimKind.Defend).Ok) continue;
            (best, worst) = ((p.Id, foe, NoticeKind.Defense), threat);
        }
        if (best.Item2 is not null) return best;
        var mine = Muster(g, ai) * HuntEdge;
        foreach (var q in Quarries(g, human, ai))
        {
            if (q.Value <= mine && CanSetGoal(g, human, ai, q.Planet, AimKind.Destroy, q.Foe).Ok) return (q.Planet, q.Foe, NoticeKind.Hunt);
        }
        return best;
    }
}
