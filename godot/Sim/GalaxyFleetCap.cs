// The empire's fleet cap (not in the web version): a side may own no more points of ships and
// heroes than the campaign's cap (Galaxy.FleetCap, Reserves.CapPoints) lets it, counting its fleets
// on the map, in battle too, and what its yards have queued. Production stops at the cap, and a
// side above it (a save from before the rule, ships won or found) keeps its fleets, but builds
// nothing until losses bring it under. A battle engages everything on its planet: the cap is
// no battle's.
//
// Points (Reserves.Points) are those of an order, so that small craft, built by squadrons, weigh
// by the squadron: a bomber is a third of a point, a fighter a quarter, a corvette a half.
//
//   class                                                   order     one ship
//   scout (3 to an order), bomber (3), fighter (4)           1         1/3, 1/3, 1/4
//   corvette (2)                                             1         1/2
//   frigate, artillery, support, torpedo, jammer, stealth    2         2
//   battlecruiser, bulwark                                   4         4
//   carrier, dreadnought                                     6         6
//   titan                                                    12        12
//   leviathan, colossus                                      20        20
//   a hero                                                   the points of his hull
//
// Weights are kept in sixtieths of a point, so that thirds, quarters and halves add up exactly.
using SandboxShip.Sim.Data;

namespace SandboxShip.Sim;

/// <summary>What `EnqueueMany` did (or would do, on a dry run): how many planets took the order, how many were asked, and why the others did not.</summary>
public sealed record BuildBatch(int Took, int Asked, List<Result> Refusals);

public static partial class Galaxies
{
    /// <summary>Sixtieths of a point in a point: every squadron size (2, 3, 4) divides it.</summary>
    public const int Grain = 60;

    /// <summary>What one ship of a class weighs against the cap, in sixtieths: its order's points shared among the ships of its squadron.</summary>
    public static int ShipWeight(ShipClass cls) => Reserves.Points(cls) * Grain / (Data.Ships.Defs[cls].Squad ?? 1);

    /// <summary>What a hero weighs against the cap, in sixtieths: as his hull.</summary>
    public static int HeroWeight(HeroId hero) => Reserves.Points(Data.Heroes.Defs[hero].Base) * Grain;

    /// <summary>What an order adds to its side's fleet, in sixtieths: a squadron or a ship, or a hero; nothing for a building.</summary>
    public static int OrderWeight(GalaxyBuild build) => build.Kind switch
    {
        GalaxyBuildKind.Ship => Reserves.Points(build.Cls) * Grain,
        GalaxyBuildKind.Hero => HeroWeight(build.Hero),
        _ => 0,
    };

    /// <summary>The weight of a fleet's ships and heroes, in sixtieths.</summary>
    static long Weight(Fleet f)
    {
        long weight = 0;
        foreach (var (cls, n) in f.Ships) weight += (long)n * ShipWeight(cls);
        foreach (var hero in f.Heroes) weight += HeroWeight(hero);
        return weight;
    }

    /// <summary>
    /// What a side owns against the cap, in sixtieths: every fleet of its own (those in a battle are
    /// still on the map until it ends), and the ships and heroes waiting in its planets' queues.
    /// </summary>
    public static long FleetWeight(Galaxy g, Side side)
    {
        long weight = 0;
        foreach (var f in g.Fleets.Values) if (f.Side == side) weight += Weight(f);
        foreach (var p in g.Planets)
        {
            if (p.Owner != side) continue;
            foreach (var q in p.Units) weight += OrderWeight(new GalaxyBuild(q.Kind, q.Cls, q.Hero));
        }
        return weight;
    }

    /// <summary>The points a side owns, ships and queued orders alike (a fraction when a squadron is not whole).</summary>
    public static double FleetPoints(Galaxy g, Side side) => FleetWeight(g, side) / (double)Grain;

    /// <summary>The galaxy's cap, in points.</summary>
    public static int FleetCapPoints(Galaxy g) => Reserves.CapPoints(g.FleetCap);

    /// <summary>
    /// Why a side may not take an order of `added` more sixtieths, `held` of them already ordered in the
    /// same batch (a dry run); null when it fits. Counts what it owns now.
    /// </summary>
    static Result? OverCap(Galaxy g, Side side, int added, long held = 0)
    {
        if (added <= 0) return null;
        var cap = (long)FleetCapPoints(g) * Grain;
        var used = FleetWeight(g, side) + held;
        if (used + added <= cap) return null;
        return Result.Fail($"Plafond de flotte atteint ({Points(used)} / {FleetCapPoints(g)} points, cet ordre en ajoute {Points(added)})");
    }

    /// <summary>Sixtieths as points, rounded up: 299 and 2/3 points stand as 300 of 300, as no order fits there.</summary>
    static int Points(long weight) => (int)((weight + Grain - 1) / Grain);

    /// <summary>The room a side has under the cap, in sixtieths; none past it.</summary>
    public static long FleetRoom(Galaxy g, Side side) => Math.Max(0, (long)FleetCapPoints(g) * Grain - FleetWeight(g, side));

    /// <summary>What an `EnqueueMany` has taken so far, for a dry run: the credits spent, the weight ordered, the planets that took it.</summary>
    sealed class Ordered
    {
        public double Spent;
        public long Weight;
        public int Took;
    }

    /// <summary>
    /// The same build on each planet, in the order given, as `EnqueueBuild` would on each; the first
    /// one the treasury cannot pay stops the rest, any other refusal (not its planet, already built,
    /// a prerequisite, the cap) passes that planet over. With `dry`, nothing changes: what it would do.
    /// </summary>
    public static BuildBatch EnqueueMany(Galaxy g, Side side, IReadOnlyList<int> planets, GalaxyBuild build, bool dry = false)
    {
        var refusals = new List<Result>();
        var held = dry ? new Ordered() : null;
        var took = 0;
        foreach (var id in planets)
        {
            var r = dry ? CanBuild(g, side, id, build, held) : EnqueueBuild(g, side, id, build);
            if (r.Ok)
            {
                took++;
                if (held is not null)
                {
                    held.Spent += Priced(g, g.Planets[id], build).Cost;
                    held.Weight += OrderWeight(build);
                    held.Took++;
                }
                continue;
            }
            refusals.Add(r);
            if (r.Reason == NoCredits) break;
        }
        return new BuildBatch(took, planets.Count, refusals);
    }

    const string NoCredits = "Crédits insuffisants";
}
