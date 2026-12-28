using SandboxShip.Sim.Data;
using static SandboxShip.Sim.Galaxies;

namespace SandboxShip.Sim;

public sealed record Bargain(double Credits, int[] Planets, TechId[] Techs, DealKind[] Accords, Side? Target = null)
{
    public const int MaxPlanets = 4, MaxTechs = 8, MaxAccords = 4;

    public bool Empty => Credits == 0 && Planets.Length == 0 && Techs.Length == 0 && Accords.Length == 0;

    public bool Brings(DealKind kind) => Array.IndexOf(Accords, kind) >= 0;

    public bool BringsPeace => Brings(DealKind.Truce) || Brings(DealKind.Peace) || Brings(DealKind.Alliance);
}

public readonly record struct BargainTerm(DealKind Kind, int Id, double Value, DealWhy Why);

public sealed record BargainView(List<BargainTerm> Terms, double Balance, DealWhy Why, double Goodwill)
{
    public bool Accepted => Why == DealWhy.Yes;
}

public static partial class Galaxies
{
    public static Result CanBargain(Galaxy g, Side from, Side to, Bargain b)
    {
        if (g.Tutorial || Teammates(g, from, to) || !g.Factions.TryGetValue(from, out var maker) || !g.Factions.TryGetValue(to, out var other)
            || maker.AI is not null || other.AI is null) return Result.Fail("Aucun accord possible");
        if (maker.Eliminated || other.Eliminated) return Result.Fail("Faction éliminée");
        if (b.Empty) return Result.Fail("Rien sur la table");
        if (!double.IsFinite(b.Credits) || Math.Abs(b.Credits) > MaxTribute) return Result.Fail("Montant invalide");
        if (b.Planets.Length > Bargain.MaxPlanets || b.Techs.Length > Bargain.MaxTechs || b.Accords.Length > Bargain.MaxAccords
            || Twice(b.Planets) || Twice(b.Techs) || Twice(b.Accords)) return Result.Fail("Ordre invalide");
        if (b.Credits > maker.Credits) return Result.Fail("Crédits insuffisants");
        if (b.Brings(DealKind.Alliance) && (b.Brings(DealKind.Truce) || b.Brings(DealKind.Peace) || b.Brings(DealKind.Vision))
            || b.Brings(DealKind.Truce) && b.Brings(DealKind.Peace)) return Result.Fail("Un de ces accords comprend déjà l'autre");
        var settled = b.BringsPeace;
        if (!settled && AtWar(g, from, to)) return Result.Fail("Il faut d'abord la paix");
        foreach (var kind in b.Accords)
        {
            if (kind is not (DealKind.Truce or DealKind.Peace or DealKind.Alliance or DealKind.Trade or DealKind.Vision or DealKind.JointWar)) return Result.Fail("Ordre invalide");
            var can = CanPropose(g, from, to, kind, target: kind == DealKind.JointWar ? b.Target : null, settled: settled);
            if (!can.Ok) return can;
        }
        var (mine, theirs) = (0, 0);
        foreach (var id in b.Planets)
        {
            var can = CanTradePlanet(g, from, to, id, 0, settled);
            if (!can.Ok) return can;
            if (g.Planets[id].Owner == from) mine++;
            else theirs++;
        }
        if (mine > 0 && g.Planets.Count(p => p.Owner == from) <= mine || theirs > 0 && g.Planets.Count(p => p.Owner == to) <= theirs) return Result.Fail("Sa dernière planète");
        foreach (var tech in b.Techs)
        {
            var can = CanTradeTech(g, from, to, tech, 0, settled);
            if (!can.Ok) return can;
        }
        return Result.OK;
    }

    public static Result CanLay(Galaxy g, Side from, Side to, int planet) => CanTradePlanet(g, from, to, planet, 0, true);

    public static Result CanLay(Galaxy g, Side from, Side to, TechId tech) => CanTradeTech(g, from, to, tech, 0, true);

    static bool Twice<T>(T[] list)
    {
        for (var i = 1; i < list.Length; i++)
        {
            if (Array.IndexOf(list, list[i], 0, i) >= 0) return true;
        }
        return false;
    }

    public static Result ProposeBargain(Galaxy g, Side from, Side to, Bargain b)
    {
        var can = CanBargain(g, from, to, b);
        if (!can.Ok) return can;
        var view = GalaxyAi.Weigh(g, to, from, b);
        if (!view.Accepted)
        {
            var no = Result.Fail(GalaxyAi.Reason(view.Why));
            Note(g, new DealRefused(from, to, DealKind.Bargain, no.Reason));
            return no;
        }
        g.Offers.RemoveAll(o => o.Counter && o.From == to && o.To == from && b.Brings(o.Kind));
        var (maker, other) = (g.Factions[from], g.Factions[to]);
        maker.Credits -= b.Credits;
        other.Credits += b.Credits;
        Note(g, new Concluded(DealKind.Bargain, b.Credits >= 0 ? from : to, b.Credits >= 0 ? to : from, Math.Abs(b.Credits)));
        foreach (var kind in (ReadOnlySpan<DealKind>)[DealKind.Alliance, DealKind.Peace, DealKind.Truce])
        {
            if (b.Brings(kind)) Conclude(g, from, to, kind, 0, false, null, null);
        }
        if (b.Brings(DealKind.Truce) && view.Terms.Exists(t => t.Kind == DealKind.Truce && t.Value < 0)) TruceOf(g, from, to)!.Paid = true;
        foreach (var id in b.Planets) Cede(g, g.Planets[id], g.Planets[id].Owner == from ? to : from);
        foreach (var tech in b.Techs)
        {
            var (giver, taker) = TechSides(g, from, to, tech)!.Value;
            g.Factions[taker].Research[tech]++;
            Note(g, new Concluded(DealKind.Bargain, giver, taker, 0, (int)tech));
        }
        foreach (var kind in b.Accords)
        {
            if (kind is DealKind.Trade or DealKind.Vision or DealKind.JointWar) Conclude(g, from, to, kind, 0, false, kind == DealKind.JointWar ? b.Target : null, null);
        }
        BuyTrust(g, to, from, view.Goodwill / CreditsPerTrust);
        g.DiploChanges++;
        return Result.OK;
    }
}

public static partial class GalaxyAi
{
    public static double NeedOf(Galaxy g, Side side, DealKind kind) => Needs(DefOf(g, side), kind);

    public static double PursesOf(Galaxy g, Side side) => g.Factions[side].AI!.Preview is null ? MeansOnce(g, side) : 0;

    static double PlanetBid(double worth, double regard) => worth * (0.8 + regard / 500);

    static double PlanetAsk(double worth, double regard) => Math.Ceiling(worth * (1.4 - regard / 250) / 50) * 50;

    static double TechBid(double worth) => worth * 0.8;

    static double TechAsk(double worth, double regard) => Math.Ceiling(worth * (1.3 - regard / 250) / 50) * 50;

    static double Round50(double v) => Math.Floor(v / 50) * 50;

    public static BargainView Weigh(Galaxy g, Side side, Side from, Bargain b)
    {
        var ai = g.Factions[side].AI!;
        var known = ai.Preview is null;
        var mind = ai.Preview ?? Mind(g, side, from);
        var regard = Regard(g, side, from);
        var leads = Leader(g) == from;
        var terms = new List<BargainTerm>();
        if (b.Credits != 0)
            terms.Add(new(DealKind.Tribute, -1, b.Credits, known && -b.Credits > MeansOnce(g, side) ? DealWhy.NoMeans : DealWhy.Yes));
        var realm = 0.0;
        foreach (var p in g.Planets) if (p.Owner == side) realm += Worth(p);
        var ceded = 0.0;
        foreach (var id in b.Planets)
        {
            var p = g.Planets[id];
            var worth = PlanetValue(g, p);
            if (p.Owner == from)
            {
                terms.Add(new(DealKind.Planet, id, Round50(PlanetBid(worth, regard)), DealWhy.Yes));
                continue;
            }
            ceded += Worth(p);
            var why = leads ? DealWhy.Leader : regard < -10 ? DealWhy.Distrust : p.Station >= 2 || ceded > realm * 0.25 ? DealWhy.Treasured : DealWhy.Yes;
            terms.Add(new(DealKind.Planet, id, -PlanetAsk(worth, regard), why));
        }
        foreach (var tech in b.Techs)
        {
            var (giver, taker) = TechSides(g, side, from, tech)!.Value;
            var worth = TechValue(g.Factions[taker].Research[tech], tech);
            if (taker == side)
            {
                terms.Add(new(DealKind.Tech, (int)tech, Round50(TechBid(worth)), DealWhy.Yes));
                continue;
            }
            var why = leads ? DealWhy.Leader : regard < 0 ? DealWhy.Distrust : Might(g, from) > Might(g, giver) * 1.2 ? DealWhy.Arming : DealWhy.Yes;
            terms.Add(new(DealKind.Tech, (int)tech, -TechAsk(worth, regard), why));
        }
        var trust = 0.0;
        var dearest = -1;
        foreach (var kind in b.Accords)
        {
            var why = kind switch
            {
                DealKind.Truce => mind.Truce,
                DealKind.Peace => mind.Peace,
                DealKind.Alliance => mind.Alliance,
                DealKind.Trade => mind.Trade,
                DealKind.Vision => mind.Vision,
                _ => b.Target is Side t ? mind.JointWar.GetValueOrDefault(t, DealWhy.NoThreat) : DealWhy.NoThreat,
            };
            var price = 0.0;
            if (why == DealWhy.Stronger) price = Math.Max(CounterLeast, Math.Min(PeacePrice(g, side, from) * TruceTime / 60, TruceAffordable(g, from)));
            else if (why is DealWhy.NotTrusted or DealWhy.Distrust)
            {
                price = TrustPrice(g, side, from, kind, b.Target);
                if (price > trust)
                {
                    if (dearest >= 0) terms[dearest] = terms[dearest] with { Value = 0 };
                    (trust, dearest) = (price, terms.Count);
                }
                else if (price > 0) (price, why) = (0, DealWhy.Yes);
            }
            if (price > 0) why = DealWhy.Yes;
            terms.Add(new(kind, kind == DealKind.JointWar ? b.Target?.Id ?? -1 : -1, -price, why));
        }
        var (balance, answer) = (0.0, DealWhy.Yes);
        foreach (var t in terms)
        {
            balance += t.Value;
            if (answer == DealWhy.Yes) answer = t.Why;
        }
        if (answer == DealWhy.Yes && balance < 0) answer = DealWhy.Unbalanced;
        return new BargainView(terms, balance, answer, Math.Max(0, balance) + trust);
    }
}
