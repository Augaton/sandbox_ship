using SandboxShip.Sim.Data;
using static SandboxShip.Sim.Galaxies;

namespace SandboxShip.Sim;

public sealed class War
{
    public Side A, B;
    public double Score;
    public int? ClaimA, ClaimB;
    public double SinceA, SinceB;
}

public sealed partial class Galaxy
{
    public List<War> Wars = [];
}

public sealed partial class GalaxyAIState
{
    public double TreatyWait;
}

public static partial class Galaxies
{
    public const double WarMax = 100, WarEdge = 25, WarRout = 50, VassalScore = 70, VassalMight = 0.5, VassalShare = 0.2;
    public const double ClaimTime = 60, ClaimRest = 120, ClaimBonus = 2;
    const double WarBattle = 30, WarBattleMax = 15, WarPlanet = 8, WarCapital = 25, WarFade = 1, FreedTrust = 15;

    public static War? WarOf(Galaxy g, Side a, Side b)
    {
        foreach (var w in g.Wars) if (Pair(w.A, w.B, a, b)) return w;
        return null;
    }

    public static double WarScore(Galaxy g, Side side, Side other) => WarOf(g, side, other) is { } w ? w.A == side ? w.Score : -w.Score : 0;

    public static int? ClaimOf(Galaxy g, Side side, Side other) => WarOf(g, side, other) is { } w ? w.A == side ? w.ClaimA : w.ClaimB : null;

    static double ClaimedAt(War w, Side side) => w.A == side ? w.SinceA : w.SinceB;

    public static double ClaimWait(Galaxy g, Side side, Side other) =>
        WarOf(g, side, other) is { } w && ClaimedAt(w, side) > 0 ? Math.Max(0, ClaimedAt(w, side) + ClaimRest - g.Time) : 0;

    public static double ClaimRipens(Galaxy g, Side side, Side other) =>
        WarOf(g, side, other) is { } w && ClaimOf(g, side, other) is not null ? Math.Max(0, ClaimedAt(w, side) + ClaimTime - g.Time) : 0;

    static bool Watched(Galaxy g, Side a, Side b) =>
        g.Factions.TryGetValue(a, out var x) && g.Factions.TryGetValue(b, out var y) && (x.AI is null || y.AI is null);

    static War? Wage(Galaxy g, Side a, Side b)
    {
        if (g.Tutorial || !Watched(g, a, b) || !AtWar(g, a, b)) return null;
        if (WarOf(g, a, b) is { } war) return war;
        war = new War { A = a, B = b };
        g.Wars.Add(war);
        return war;
    }

    static void Gain(Galaxy g, Side winner, Side loser, double by)
    {
        if (by == 0 || Wage(g, winner, loser) is not { } w) return;
        w.Score = Math.Clamp(w.Score + (w.A == winner ? by : -by), -WarMax, WarMax);
        g.DiploChanges++;
    }

    static void GainBattle(Galaxy g, Side attacker, Side defender, double lostAttacker, double lostDefender) =>
        Gain(g, attacker, defender, Math.Clamp((lostDefender - lostAttacker) * WarBattle, -WarBattleMax, WarBattleMax));

    static void GainPlanet(Galaxy g, Planet p, Side from, Side to)
    {
        var claimed = ClaimOf(g, to, from) == p.Id;
        var ripe = claimed && ClaimRipens(g, to, from) <= 0;
        Gain(g, to, from, (p.Home == from ? WarCapital : WarPlanet) * (ripe ? ClaimBonus : 1));
        if (!claimed || WarOf(g, to, from) is not { } w) return;
        if (w.A == to) w.ClaimA = null;
        else w.ClaimB = null;
        Herald(g, NewsKind.ClaimTaken, to, from, p.Id);
    }

    static void Herald(Galaxy g, NewsKind mine, Side by, Side other, int planet)
    {
        if (g.Factions[by].AI is null) Note(g, new DiploNews(mine, by, other, planet));
        if (g.Factions[other].AI is null) Note(g, new DiploNews(mine == NewsKind.Claimed ? NewsKind.Coveted : NewsKind.ClaimLost, other, by, planet));
    }

    public static Result CanClaim(Galaxy g, Side side, Side other, int planet)
    {
        if (g.Tutorial || side == other || !g.Factions.TryGetValue(side, out var a) || !g.Factions.TryGetValue(other, out var b) || a.Eliminated || b.Eliminated
            || !Watched(g, side, other)) return Result.Fail("Aucun accord possible");
        if (!AtWar(g, side, other)) return Result.Fail("Il faut être en guerre");
        if ((uint)planet >= (uint)g.Planets.Count || g.Planets[planet].Owner != other) return Result.Fail("Ce n'est pas une de ses planètes");
        if (g.Planets[planet].Home == other) return Result.Fail("Une capitale ne se revendique pas");
        if (ClaimOf(g, side, other) == planet) return Result.Fail("Déjà revendiquée");
        if (!Neighbours(g, planet).Exists(n => g.Planets[n].Owner == side)) return Result.Fail("Planète trop loin de tes frontières");
        return ClaimWait(g, side, other) > 0 ? Result.Fail("Tu viens déjà de revendiquer une planète") : Result.OK;
    }

    public static Result Claim(Galaxy g, Side side, Side other, int planet)
    {
        var can = CanClaim(g, side, other, planet);
        if (!can.Ok) return can;
        var w = Wage(g, side, other)!;
        if (w.A == side) (w.ClaimA, w.SinceA) = (planet, g.Time);
        else (w.ClaimB, w.SinceB) = (planet, g.Time);
        Herald(g, NewsKind.Claimed, side, other, planet);
        return Result.OK;
    }

    public static Side? LordOf(Galaxy g, Side side)
    {
        foreach (var p in g.Pacts) if (p.Lord is Side l && l != side && (p.A == side || p.B == side)) return l;
        return null;
    }

    public static bool Vassal(Galaxy g, Side lord, Side side) => PactOf(g, DealKind.Alliance, lord, side)?.Lord == lord;

    static double Levy(Galaxy g, Side side, double income)
    {
        foreach (var p in g.Pacts)
        {
            if (p.Lord is not Side lord || p.A != side && p.B != side) continue;
            if (lord != side) return income * (1 - VassalShare);
            income += VassalDues(g, p.A == lord ? p.B : p.A);
        }
        return income;
    }

    public static double VassalDues(Galaxy g, Side vassal)
    {
        var s = 0.0;
        foreach (var p in g.Planets) if (p.Owner == vassal) s += PlanetIncome(g, p);
        return s * VassalShare;
    }

    static void Subdue(Galaxy g, Side lord, Side vassal)
    {
        g.Offers.RemoveAll(o => o.Kind is DealKind.Alliance or DealKind.Truce or DealKind.Peace or DealKind.Vision or DealKind.Demand && Pair(o.From, o.To, lord, vassal));
        PeaceWithTarget(g, lord, vassal);
        foreach (var other in g.Factions.Values)
        {
            if (other.Eliminated || other.Id == vassal || !Vassal(g, lord, other.Id) || Allied(g, other.Id, vassal)) continue;
            if (TruceOf(g, other.Id, vassal) is not { } peace)
            {
                Sign(g, other.Id, vassal);
                peace = TruceOf(g, other.Id, vassal)!;
            }
            peace.Lasting = true;
        }
        g.Pacts.Add(new Pact { Kind = DealKind.Alliance, A = lord, B = vassal, Since = g.Time, Lord = lord });
        Note(g, new PactSigned(DealKind.Vassal, lord, vassal));
    }

    static Result Release(Galaxy g, Side lord, Side vassal)
    {
        Unbind(g, lord, vassal, TruceTime);
        Trusts(g, vassal, lord, FreedTrust, cause: TrustCause.Gifts, act: ActKind.VassalFreed);
        Repute(g, lord, 3);
        Note(g, new DiploNews(NewsKind.VassalFreed, lord, vassal));
        return Result.OK;
    }

    static void Unbind(Galaxy g, Side lord, Side vassal, double truce)
    {
        g.Pacts.Remove(PactOf(g, DealKind.Alliance, lord, vassal)!);
        g.Truces.Add(new Truce { A = lord, B = vassal, Remaining = truce, Renewed = true });
    }

    static void UpdateWars(Galaxy g, double dt)
    {
        for (var i = g.Wars.Count - 1; i >= 0; i--)
        {
            var w = g.Wars[i];
            if (!g.Factions.TryGetValue(w.A, out var a) || !g.Factions.TryGetValue(w.B, out var b) || a.Eliminated || b.Eliminated || !AtWar(g, w.A, w.B))
            {
                g.Wars.RemoveAt(i);
                g.Offers.RemoveAll(o => o.Kind == DealKind.Bargain && Pair(o.From, o.To, w.A, w.B) && g.Factions.TryGetValue(o.From, out var maker) && maker.AI is not null);
                continue;
            }
            w.Score = w.Score > 0 ? Math.Max(0, w.Score - WarFade * dt / 60) : Math.Min(0, w.Score + WarFade * dt / 60);
            if (w.ClaimA is int pa && g.Planets[pa].Owner != w.B) w.ClaimA = null;
            if (w.ClaimB is int pb && g.Planets[pb].Owner != w.A) w.ClaimB = null;
        }
        if (Math.Floor(g.Time) == Math.Floor(g.Time - dt)) return;
        for (var i = g.Pacts.Count - 1; i >= 0; i--)
        {
            if (g.Pacts[i] is not { Lord: Side lord } pact) continue;
            var vassal = pact.A == lord ? pact.B : pact.A;
            if (GalaxyAi.Might(g, vassal) <= GalaxyAi.Might(g, lord) * RevoltMight) continue;
            Unbind(g, lord, vassal, NoticeTime);
            Note(g, new DiploNews(NewsKind.VassalRevolt, lord, vassal));
            i = Math.Min(i, g.Pacts.Count);
        }
    }

    public const double RevoltMight = 1.2;

    internal static void SaneWars(Galaxy g)
    {
        var pairs = new HashSet<(Side, Side)>();
        bool Known(int? planet) => planet is not int p || (uint)p < (uint)g.Planets.Count;
        g.Wars.RemoveAll(w => w is null || w.A == w.B || !g.Factions.ContainsKey(w.A) || !g.Factions.ContainsKey(w.B) || !double.IsFinite(w.Score)
            || !double.IsFinite(w.SinceA) || !double.IsFinite(w.SinceB) || !Known(w.ClaimA) || !Known(w.ClaimB)
            || !pairs.Add(w.A.Id < w.B.Id ? (w.A, w.B) : (w.B, w.A)));
        foreach (var w in g.Wars) (w.Score, w.SinceA, w.SinceB) = (Math.Clamp(w.Score, -WarMax, WarMax), Math.Clamp(w.SinceA, 0, g.Time), Math.Clamp(w.SinceB, 0, g.Time));
        foreach (var p in g.Pacts)
        {
            if (p.Lord is Side l && (p.Kind != DealKind.Alliance || l != p.A && l != p.B || g.Factions.TryGetValue(p.A == l ? p.B : p.A, out var v) && v.AI is null)) p.Lord = null;
        }
    }
}

public static partial class GalaxyAi
{
    const double TreatyPause = 300, TreatyLosing = 35, TreatyWinning = 35, WarWorth = 0.4;

    static double Beaten(Galaxy g, Side side, Side from) => WarScore(g, from, side);

    static bool Person(Galaxy g, Side side) => g.Factions.TryGetValue(side, out var f) && f.AI is null;

    static double StrongPrice(Galaxy g, Side side, Side from) =>
        Math.Max(CounterLeast, Math.Min(PeacePrice(g, side, from) * TruceTime / 60, TruceAffordable(g, from)));

    static bool Costly(Galaxy g, Side side, Side from) => Person(g, from) && AtWar(g, side, from) && TruceWhy(g, side, from) == DealWhy.Stronger && PeacePrice(g, side, from) > 0;

    static double WarWeight(Galaxy g, Side side, Side from)
    {
        var score = Beaten(g, side, from);
        if (score <= 0 || !AtWar(g, side, from)) return 0;
        var realm = 0.0;
        foreach (var p in g.Planets) if (p.Owner == side) realm += PlanetValue(g, p);
        return Round50(realm * WarWorth * score / WarMax);
    }

    static double TreatyShare(Bargain b) => b.Brings(DealKind.Truce) ? 0.5 : 1;

    static DealWhy VassalWhy(Galaxy g, Side side, Side from)
    {
        if (!AtWar(g, side, from) || Beaten(g, side, from) < VassalScore || Holds(g, side)) return DealWhy.Proud;
        return Might(g, side) <= Might(g, from) * VassalMight ? DealWhy.Yes : DealWhy.Proud;
    }

    static void Covet(Galaxy g, Side side, GalaxyAIState ai)
    {
        if (Clumsy(ai) || g.Tutorial) return;
        foreach (var h in g.Factions.Values)
        {
            if (h.AI is not null || h.Eliminated || !AtWar(g, side, h.Id) || ClaimOf(g, side, h.Id) is not null || ClaimWait(g, side, h.Id) > 0) continue;
            Planet? best = null;
            var most = 0.0;
            foreach (var p in g.Planets)
            {
                if (p.Owner != h.Id || !CanClaim(g, side, h.Id, p.Id).Ok) continue;
                var score = Worth(p) / (DefenseValue(g, p) + 1000);
                if (score > most) (best, most) = (p, score);
            }
            if (best is not null) Claim(g, side, h.Id, best.Id);
        }
    }

    static double Coveted(Galaxy g, Side side, Planet p) => p.Owner is Side o && g.Wars.Count > 0 && ClaimOf(g, side, o) == p.Id ? 1.5 : 1;

    static void OfferTreaty(Galaxy g, Side side, GalaxyAIState ai, double interval)
    {
        ai.TreatyWait = Math.Max(0, ai.TreatyWait - interval);
        if (ai.TreatyWait > 0 || Clumsy(ai)) return;
        foreach (var h in g.Factions.Values)
        {
            if (h.AI is not null || h.Eliminated) continue;
            var score = Beaten(g, side, h.Id);
            if (Math.Abs(score) < Math.Min(TreatyLosing, TreatyWinning) || !AtWar(g, side, h.Id)) continue;
            if ((score > 0 ? Sue(g, side, h.Id) : Dictate(g, side, h.Id, -score)) is not { } terms) continue;
            if (!Galaxies.OfferTreaty(g, side, h.Id, terms).Ok) continue;
            ai.TreatyWait = TreatyPause;
            return;
        }
    }

    static double Promised(Galaxy g, Side side)
    {
        var s = 0.0;
        foreach (var o in g.Offers) if (o.From == side && o.Terms is { Credits: > 0 } b) s += b.Credits;
        return s;
    }

    static DealKind? TreatyKind(Galaxy g, Side side, Side to) =>
        PeaceWhy(g, side, to) is DealWhy.Yes or DealWhy.Stronger ? DealKind.Peace : TruceWhy(g, side, to) is DealWhy.Yes or DealWhy.Stronger ? DealKind.Truce : null;

    static Bargain? Sue(Galaxy g, Side side, Side to)
    {
        if (TreatyKind(g, side, to) is not { } kind) return null;
        var budget = WarWeight(g, side, to) * (kind == DealKind.Truce ? 0.5 : 1) * 0.8;
        var planets = new List<int>();
        if (ClaimOf(g, to, side) is int wanted && CanLay(g, side, to, wanted).Ok && PlanetAsk(PlanetValue(g, g.Planets[wanted]), Regard(g, side, to)) is var price && price <= budget)
        {
            planets.Add(wanted);
            budget -= price;
        }
        var credits = Math.Min(MaxTribute, Round50(Math.Min(budget, MeansOnce(g, side))));
        return planets.Count == 0 && credits < 100 ? null : new Bargain(credits, [.. planets], [], [kind]);
    }

    static Bargain? Dictate(Galaxy g, Side side, Side to, double score)
    {
        if (score < TreatyWinning / Math.Clamp(DefOf(g, side).Peace, 0.5, 1) || TreatyKind(g, side, to) is not { } kind) return null;
        if (ClaimOf(g, side, to) is int wanted && CanLay(g, side, to, wanted).Ok) return new Bargain(0, [wanted], [], [kind]);
        var ransom = Math.Min(Round50(g.Factions[to].Credits), Math.Max(200, Round50(IncomeOf(g, to) * 120)));
        return ransom < 100 ? null : new Bargain(-ransom, [], [], [kind]);
    }
}
