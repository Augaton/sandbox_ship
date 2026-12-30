// What an AI remembers of a player's deeds (not in the web version): the acts. Every move of its
// trust in a player (Galaxies.Trusts, the one place all of them pass through) leaves a line: what
// was done, what it weighed, and how long the AI keeps it in mind. Trust stays the single source of
// the AI's answers: an act only explains it, so nothing is counted twice. A betrayal is kept the
// longest. Nothing is kept of what an AI does to another AI (no one reads it, and a game between
// AIs stays what it was), nor of the trust that peace, trade and alliances build second by second
// (their cause, TrustCause.Peace and the others, says it). The player's word, which every AI
// weighs, is its reputation (GalaxyFaction.Reputation, Regard): there is no second number.
using System.Text.Json.Serialization;
using SandboxShip.Sim.Data;

namespace SandboxShip.Sim;

/// <summary>
/// What a player did that an AI remembers: the view words each (kind, not text, goes over the
/// network and into saves). Good deeds, wrongs and betrayals; new kinds go last.
/// </summary>
public enum ActKind
{
    Attacked, TruceBroken, AllianceBroken, VisionDropped, TradeDropped, JointWarDropped, JointWarBetrayed, PeaceDenounced, TributeStopped, Witnessed,
    Demanded, Extorted, AncientFired,
    Gift, TributeLifted, HelpGiven, HelpKept, JointWarKept,
    HelpIgnored, HelpBroken,
    ServiceOwed, ServiceReturned, EmptyThreat, GoalReached, GoalDropped, Thanked, Reassured, WarningIgnored, CounterPaid, VassalFreed,
}

/// <summary>
/// One act an AI remembers of a player: `Weight` is what it moved the AI's trust by (the share that
/// was really applied), `Remaining` of `Span` galaxy seconds is how long it is kept: what it weighs
/// now is `Weight` × `Remaining` / `Span`.
/// </summary>
public sealed class Act
{
    public ActKind Kind;
    public double Weight, Remaining, Span;

    /// <summary>What the act still weighs: it fades to nothing as it is forgotten.</summary>
    [JsonIgnore]
    public double Now => Span > 0 ? Weight * Math.Clamp(Remaining / Span, 0, 1) : 0;
}

public sealed partial class GalaxyAIState
{
    /// <summary>What it remembers of each player's deeds, at most Galaxies.MaxActs a player: oldest news first.</summary>
    public Dictionary<Side, List<Act>> Acts = [];
}

public static partial class Galaxies
{
    /// <summary>The most acts an AI keeps of one player: past it, the lightest goes.</summary>
    public const int MaxActs = 10;

    /// <summary>Galaxy seconds a betrayal stays in mind at least, a favour owed, and any other act.</summary>
    const double BetrayalSpan = 1800, FavourSpan = 12 * Ancients.Turn, OrdinarySpan = 600;

    /// <summary>
    /// How long an act of this kind, of this weight, is kept: as long as the trust it moved takes to
    /// drift back to nothing (TrustFade), and no less than its kind's span; a betrayal or a goal
    /// reached the longest, a favour owed twelve turns.
    /// </summary>
    static double SpanOf(ActKind kind, double weight)
    {
        if (kind == ActKind.ServiceOwed) return FavourSpan;
        var least = kind is ActKind.TruceBroken or ActKind.AllianceBroken or ActKind.VisionDropped or ActKind.JointWarDropped or ActKind.JointWarBetrayed
            or ActKind.PeaceDenounced or ActKind.TributeStopped or ActKind.GoalReached or ActKind.GoalDropped ? BetrayalSpan : OrdinarySpan;
        return Math.Max(least, Math.Abs(weight) / TrustFade);
    }

    /// <summary>The act a trust move of this cause is, when the call does not say: none for peace, trade and alliances' slow gain.</summary>
    static ActKind? ActOf(TrustCause cause, double delta) => cause switch
    {
        TrustCause.Attacks => ActKind.Attacked,
        TrustCause.Gifts => delta > 0 ? ActKind.Gift : null,
        TrustCause.Demands => ActKind.Demanded,
        TrustCause.Ultimatum => ActKind.Extorted,
        TrustCause.Help => delta > 0 ? ActKind.HelpKept : ActKind.HelpIgnored,
        TrustCause.Betrayal => ActKind.TruceBroken,
        TrustCause.Witness => ActKind.Witnessed,
        TrustCause.Ancient => ActKind.AncientFired,
        TrustCause.JointWar => delta > 0 ? ActKind.JointWarKept : ActKind.JointWarDropped,
        TrustCause.Trade => delta < 0 ? ActKind.TradeDropped : null,
        TrustCause.Favor => delta < 0 ? ActKind.ServiceOwed : ActKind.ServiceReturned,
        TrustCause.Goal => delta > 0 ? ActKind.GoalReached : ActKind.GoalDropped,
        TrustCause.Notice => delta > 0 ? ActKind.Thanked : ActKind.WarningIgnored,
        _ => null,
    };

    /// <summary>
    /// The AI keeps a new act of `other`, a player: one already kept of the same kind absorbs it
    /// (what it still weighs plus this, kept afresh), or the act is added, the lightest leaving
    /// when there are too many. What weighs under half a point is not worth a line.
    /// </summary>
    static void Remember(GalaxyAIState ai, Side other, ActKind kind, double weight)
    {
        if (!ai.Acts.TryGetValue(other, out var list)) ai.Acts[other] = list = [];
        var at = list.FindIndex(a => a.Kind == kind);
        if (at >= 0)
        {
            var a = list[at];
            a.Weight = Math.Clamp(a.Now + weight, -TrustMax, TrustMax);
            if (Math.Abs(a.Weight) < 0.5) list.RemoveAt(at);
            else (a.Span, a.Remaining) = (SpanOf(kind, a.Weight), SpanOf(kind, a.Weight));
            return;
        }
        var span = SpanOf(kind, weight);
        list.Add(new Act { Kind = kind, Weight = weight, Remaining = span, Span = span });
        if (list.Count > MaxActs) list.RemoveAt(list.IndexOf(list.MinBy(a => Math.Abs(a.Now))!));
    }

    /// <summary>The acts an AI keeps of `other` fade with time; the forgotten go. In place, nothing allocated: asked for every AI at every step.</summary>
    static void FadeActs(GalaxyAIState ai, double dt)
    {
        if (ai.Acts.Count == 0) return;
        foreach (var (other, list) in ai.Acts)
        {
            for (var i = list.Count - 1; i >= 0; i--)
            {
                if ((list[i].Remaining -= dt) <= 0) list.RemoveAt(i);
            }
            if (list.Count == 0) ai.Acts.Remove(other);
        }
    }

    /// <summary>The act of this kind the AI keeps of `other`, if it still does.</summary>
    public static Act? ActFor(GalaxyAIState ai, Side other, ActKind kind)
    {
        if (!ai.Acts.TryGetValue(other, out var list)) return null;
        foreach (var a in list)
        {
            if (a.Kind == kind) return a;
        }
        return null;
    }

    /// <summary>An act forgotten at once: a favour returned wipes the debt's line.</summary>
    static void Forget(GalaxyAIState ai, Side other, ActKind kind)
    {
        if (ai.Acts.TryGetValue(other, out var list)) list.RemoveAll(a => a.Kind == kind);
    }

    /// <summary>
    /// Acts kept of a faction as a save or a snapshot gives them: only known factions, no more than MaxActs a
    /// faction, finite weights and times, each act's span and time kept in order. A forged list would bring down
    /// the screen that sums them.
    /// </summary>
    internal static void SaneActs(Galaxy g)
    {
        foreach (var f in g.Factions.Values)
        {
            if (f.AI is not { } ai) continue;
            foreach (var (other, list) in ai.Acts.ToList())
            {
                list.RemoveAll(a => !Enum.IsDefined(a.Kind) || !double.IsFinite(a.Weight) || !double.IsFinite(a.Remaining) || !double.IsFinite(a.Span) || a.Span <= 0 || a.Remaining <= 0);
                foreach (var a in list)
                {
                    a.Weight = Math.Clamp(a.Weight, -TrustMax, TrustMax);
                    a.Span = Math.Min(a.Span, 1e5);
                    a.Remaining = Math.Min(a.Remaining, a.Span);
                }
                if (list.Count > MaxActs) list.RemoveRange(MaxActs, list.Count - MaxActs);
                if (list.Count == 0 || !g.Factions.ContainsKey(other)) ai.Acts.Remove(other);
            }
            foreach (var d in new[] { ai.Owed, ai.SupportRest })
            {
                foreach (var (other, left) in d.ToList())
                {
                    if (!g.Factions.ContainsKey(other) || !double.IsFinite(left) || left <= 0) d.Remove(other);
                    else d[other] = Math.Min(left, 1e5);
                }
            }
            ai.NoticeWait = double.IsFinite(ai.NoticeWait) ? Math.Clamp(ai.NoticeWait, 0, 1e5) : 0;
        }
    }
}
