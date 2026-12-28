// The military academy (not in the web version): a building of the planet, three levels, dear like a
// station's upgrades. Ships built on a planet that has one come out at rank 1, and a fleet docked
// there can be trained: for credits and time it climbs a rank, to rank 2 at the most. Ranks 3 and
// elite are earned in battle only. The ranks are the ones of Veterans.cs, carried by Fleet.Ranks.
//
// A formation (`Training`, on the fleet) holds the fleet at the planet: it takes no order to leave
// while it lasts. A battle on the planet ends it, and so does a captured planet, a fleet that is not
// there any more, or a stop ordered: the credits paid come back whole, and the fleet keeps the
// ranks it had. The formation names the ships it promotes (by class, to which rank) when it
// starts; ships that joined the fleet since, or were lost, change nothing of it (Fit at the end).
using SandboxShip.Sim.Data;

namespace SandboxShip.Sim;

/// <summary>A formation under way: how long is left, what was paid, and the ships it promotes, counted by the rank each reaches.</summary>
public sealed class Training
{
    public double Remaining, Total, Cost;
    public RankCounts Promote = [];
}

/// <summary>What a formation would be: the ships it promotes by the rank they reach, their number, the price, the time, the weight in sixtieths of a point.</summary>
public sealed record TrainPlan(RankCounts Promote, int Ships, double Cost, double Time, long Weight, bool Cut);

public static partial class Galaxies
{
    /// <summary>The rank of the ships a military academy builds.</summary>
    public const int AcademyRank = 1;

    /// <summary>The highest rank a formation gives: the next ones are won in battle.</summary>
    public const int TrainMaxRank = 2;

    public const int AcademyLevels = 3;

    /// <summary>The price and time of each level, as a station's upgrades (6 000, 14 000 and 22 000): a veteran fleet is worth them under a fleet cap.</summary>
    static readonly double[] AcademyCosts = [6000, 14000, 22000], AcademyTimes = [90, 150, 210];

    /// <summary>How many points of ships one formation takes, by level: the Normal cap is 300 points.</summary>
    static readonly int[] AcademyRoom = [20, 50, 120];

    /// <summary>Share of a ship's price a formation takes, and seconds, for the step to rank 1 then to rank 2.</summary>
    static readonly double[] StepShare = [0.2, 0.4], StepTime = [30, 60];

    const string InTraining = "Flotte en formation";

    /// <summary>The highest rank a formation at an academy of this level gives: rank 1 at level 1, rank 2 above.</summary>
    public static int TrainReach(int level) => Math.Min(TrainMaxRank, level);

    /// <summary>Points of ships one formation takes at an academy of this level.</summary>
    public static int TrainRoom(int level) => level is >= 1 and <= AcademyLevels ? AcademyRoom[level - 1] : 0;

    /// <summary>
    /// What a formation of this fleet would be at this planet's academy: each ship climbs one rank, rookies to
    /// rank 1 and then rank 1 to rank 2, within the academy's reach and room. Rookies come first, then class by
    /// class in the game's order; `Cut`: the room did not hold them all. Null at a planet with no academy.
    /// </summary>
    public static TrainPlan? PlanTraining(Galaxy g, Fleet fleet, Planet planet)
    {
        if (planet.Academy <= 0) return null;
        var race = RaceOf(g, fleet.Side);
        var room = (long)TrainRoom(planet.Academy) * Grain;
        var promote = new RankCounts();
        var ships = 0;
        long weight = 0;
        double cost = 0, time = 0;
        var cut = false;
        fleet.Ranks.Fit(fleet.Ships);
        for (var step = 1; step <= TrainReach(planet.Academy); step++)
        {
            foreach (var cls in Data.Ships.All)
            {
                if (Data.Ships.Defs[cls].FromHangar) continue;
                var ready = step == 1 ? fleet.Ships.Of(cls) - fleet.Ranks.Of(cls) : fleet.Ranks.Of(cls, step - 1);
                if (ready <= 0) continue;
                var each = Math.Max(1, ShipWeight(cls));
                var take = (int)Math.Min(ready, room / each);
                cut |= take < ready;
                if (take <= 0) continue;
                room -= (long)take * each;
                weight += (long)take * each;
                ships += take;
                cost += take * Data.Ships.Cost(cls, race) * StepShare[step - 1];
                time = Math.Max(time, StepTime[step - 1]);
                promote.Add(cls, step, take);
            }
        }
        return new TrainPlan(promote, ships, Js.Round(cost), time, weight, cut);
    }

    /// <summary>Whether the side can start a formation of this fleet now, and if not, why.</summary>
    public static Result CanTrain(Galaxy g, Side side, int fleetId)
    {
        if (!g.Fleets.TryGetValue(fleetId, out var fleet) || fleet.Side != side || fleet.At is not int at || fleet.BattleId is not null) return Result.Fail("Flotte indisponible");
        if (Captive(fleet)) return Result.Fail(InCaptivity);
        var planet = g.Planets[at];
        if (planet.Owner != side || !g.Factions.TryGetValue(side, out var f)) return Result.Fail("Planète non contrôlée");
        if (planet.Academy <= 0) return Result.Fail("Pas d'académie");
        if (fleet.Training is not null) return Result.Fail("Déjà en formation");
        if (fleet.Dig is not null) return Result.Fail(InDig);
        if (BattleAt(g, at)) return Result.Fail("Combat en cours");
        if (PlanTraining(g, fleet, planet) is not { Ships: > 0 } plan)
            return Result.Fail(planet.Academy < TrainMaxRank ? "Rien à former à ce niveau : le niveau 2 mène au rang 2" : "Rien à former : rang 2 déjà atteint");
        return f.Credits < plan.Cost ? Result.Fail(NoCredits) : Result.OK;
    }

    /// <summary>A planet read with the old special that the academy was: the building at level 1 instead (no more than the building's own level if it had one).</summary>
    internal static void FromOldSpecial(Planet p)
    {
        if (p.Special != PlanetSpecial.Academy) return;
        p.Special = null;
        p.Academy = Math.Max(1, p.Academy);
    }

    /// <summary>A formation read from a save: finite, not negative, and no rank beyond what a formation gives.</summary>
    internal static void SaneTraining(Fleet f)
    {
        if (f.Training is not { } t) return;
        static double Amount(double v) => double.IsFinite(v) ? Math.Max(0, v) : 0;
        (t.Remaining, t.Total, t.Cost) = (Amount(t.Remaining), Amount(t.Total), Amount(t.Cost));
        t.Promote ??= [];
    }

    /// <summary>Starts the formation: its price is paid now, the fleet stays at the planet until it ends.</summary>
    public static Result Train(Galaxy g, Side side, int fleetId)
    {
        var r = CanTrain(g, side, fleetId);
        if (!r.Ok) return r;
        var fleet = g.Fleets[fleetId];
        var plan = PlanTraining(g, fleet, g.Planets[fleet.At!.Value])!;
        g.Factions[side].Credits -= plan.Cost;
        fleet.Training = new Training { Remaining = plan.Time, Total = plan.Time, Cost = plan.Cost, Promote = plan.Promote };
        return Result.OK;
    }

    /// <summary>Stops the fleet's formation, and gives back what it cost.</summary>
    public static Result StopTraining(Galaxy g, Side side, int fleetId)
    {
        if (!g.Fleets.TryGetValue(fleetId, out var fleet) || fleet.Side != side) return Result.Fail("Flotte indisponible");
        if (fleet.Training is null) return Result.Fail("Pas en formation");
        CancelTraining(g, fleet);
        return Result.OK;
    }

    /// <summary>Ends a fleet's formation with no promotion and the credits back to its side; nothing for a fleet not in one.</summary>
    static void CancelTraining(Galaxy g, Fleet fleet)
    {
        if (fleet.Training is not { } t) return;
        if (g.Factions.TryGetValue(fleet.Side, out var f)) f.Credits += t.Cost;
        fleet.Training = null;
    }

    /// <summary>The formations advance; one ends when it cannot go on, or when it is done and its ships climb.</summary>
    static void UpdateTraining(Galaxy g, double dt)
    {
        // Copied to be changed while walked, only when there is something to walk.
        List<Fleet>? training = null;
        foreach (var f in g.Fleets.Values)
        {
            if (f.Training is not null) (training ??= []).Add(f);
        }
        if (training is null) return;
        foreach (var fleet in training)
        {
            if (fleet.Training is not { } t) continue;
            if (fleet.At is not int at || fleet.BattleId is not null || g.Planets[at].Owner != fleet.Side || g.Planets[at].Academy <= 0 || BattleAt(g, at))
            {
                CancelTraining(g, fleet);
                continue;
            }
            if ((t.Remaining -= dt) > 0) continue;
            Promote(fleet, t.Promote);
            fleet.Training = null;
            g.Events.Add(new PlanetBuilt(at, fleet.Side, "Stage de formation"));
        }
    }

    /// <summary>
    /// The promotions of a formation, as far as the fleet still has the ships: first the rank 1 that climb to
    /// rank 2, then the rookies to rank 1, so that a ship climbs once.
    /// </summary>
    static void Promote(Fleet fleet, RankCounts promote)
    {
        fleet.Ranks.Fit(fleet.Ships);
        for (var rank = TrainMaxRank; rank >= 1; rank--)
        {
            foreach (var cls in Data.Ships.All)
            {
                var want = promote.Of(cls, rank);
                if (want <= 0) continue;
                var from = rank == 1 ? fleet.Ships.Of(cls) - fleet.Ranks.Of(cls) : fleet.Ranks.Of(cls, rank - 1);
                var n = Math.Min(want, Math.Max(0, from));
                if (rank > 1) fleet.Ranks.Add(cls, rank - 1, -n);
                fleet.Ranks.Add(cls, rank, n);
            }
        }
    }
}
