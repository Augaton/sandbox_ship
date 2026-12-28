// Rescued crews (not in the web version): the crew of an elite shot down gets out in an escape
// pod, which makes by itself for the nearest station or carrier of its camp. Taken aboard, the
// crew waits for the next ship of its class its side brings in, and makes a rank 2 of it; in a
// campaign, crews still waiting and pods still flying go back with the fleet's veterans. A pod
// shot down is lost with its crew. A pod is no warship: no victory, objective, fleet cap, AI
// estimate or statistic counts it, and downing it teaches nothing.
using SandboxShip.Sim.Data;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim;

public static class Rescues
{
    /// <summary>The rank a rescued crew gives the ship it boards.</summary>
    public const int CrewRank = 2;

    /// <summary>How near a haven's hull a pod is taken aboard, past its own radius: a guard's place behind it is within.</summary>
    public const double Contact = 60;

    /// <summary>Speed a pod is thrown clear of its wreck at, dying out within a second.</summary>
    const double Throw = 160;

    /// <summary>Whether the crew of `e`, just destroyed, gets out: an elite of a faction's, neither a hero, a craft, the colossus nor a pod.</summary>
    public static bool Ejects(World world, Entity e) =>
        e.Kind == EntityKind.Ship && e.Rank >= Veterans.MaxRank && e.Hero is null && !e.Launched
        && e.Cls is not (ShipClass.Colossus or ShipClass.EscapePod) && world.Factions.ContainsKey(e.Side);

    /// <summary>What takes a pod of `side`'s aboard: a station or a carrier of its camp.</summary>
    static bool Haven(World world, Side side, Entity e) =>
        Allies(world, side, e.Side) && e.Hull > 0
        && (e.Kind == EntityKind.Structure ? e.Type == "station" && e.Build >= 1 : e.Kind == EntityKind.Ship && e.Cls is ShipClass.Carrier or ShipClass.Brood);

    /// <summary>The haven of `side`'s nearest (x, y), if any.</summary>
    public static Entity? Nearest(World world, Side side, double x, double y)
    {
        Entity? best = null;
        var bestD = double.PositiveInfinity;
        foreach (var e in world.Entities)
        {
            if (!Haven(world, side, e)) continue;
            var d = Gap(e, x, y);
            if (d < bestD) (best, bestD) = (e, d);
        }
        return best;
    }

    /// <summary>The nearest haven of its side's of each kind, for the pod's panel: a station, a carrier.</summary>
    public static (Entity? Station, Entity? Carrier) Havens(World world, Entity pod)
    {
        Entity? station = null, carrier = null;
        foreach (var e in world.Entities)
        {
            if (!Haven(world, pod.Side, e)) continue;
            var d = Gap(e, pod.X, pod.Y);
            if (e.Kind == EntityKind.Structure)
            {
                if (station is null || d < Gap(station, pod.X, pod.Y)) station = e;
            }
            else if (carrier is null || d < Gap(carrier, pod.X, pod.Y)) carrier = e;
        }
        return (station, carrier);
    }

    /// <summary>The crew of `wreck` out in a pod, thrown clear of it towards its nearest haven, which it then makes for.</summary>
    public static void Eject(World world, Entity wreck)
    {
        var haven = Nearest(world, wreck.Side, wreck.X, wreck.Y);
        var angle = haven is not null ? Math.Atan2(haven.Y - wreck.Y, haven.X - wreck.X) : wreck.Angle;
        var pod = SpawnShip(world, wreck.Side, ShipClass.EscapePod, wreck.X, wreck.Y, angle);
        pod.Crew = wreck.Cls;
        // Unarmed, it picks no target: guarding a haven, it would otherwise go for what the haven fights.
        pod.Stance = Stance.Passive;
        (pod.KnockX, pod.KnockY) = (Math.Cos(angle) * Throw, Math.Sin(angle) * Throw);
        if (haven is not null) Movement.IssueGuard(world, [pod.Id], haven.Id);
        world.Events.Add(new CrewNews(pod.Id, pod.Side, pod.Crew, CrewFate.Ejected));
    }

    /// <summary>
    /// Pods within reach of a haven are taken aboard: their crew waits for the next ship of its
    /// class (FactionState.Crews). Once a second, an idle pod makes for its nearest haven: its own
    /// fell, its player's move is over, or there was none when it got out. After the dead are gone.
    /// </summary>
    public static void Update(World world, double dt)
    {
        var look = Math.Floor(world.Time) != Math.Floor(world.Time - dt);
        List<Entity>? aboard = null;
        foreach (var e in world.Entities)
        {
            if (!e.Pod) continue;
            if (Reached(world, e)) (aboard ??= []).Add(e);
            else if (look && e.Order is null && e.Pilot is null && Nearest(world, e.Side, e.X, e.Y) is { } haven)
                Movement.IssueGuard(world, [e.Id], haven.Id);
        }
        foreach (var e in aboard ?? [])
        {
            world.Entities.Remove(e.Id);
            if (world.Factions.TryGetValue(e.Side, out var f)) f.Crews.Add(e.Crew, CrewRank);
            world.Events.Add(new CrewNews(e.Id, e.Side, e.Crew, CrewFate.Rescued));
        }
    }

    /// <summary>Whether a pod touches a haven of its side's. The grid is the step's: a haven lost since has no hull left.</summary>
    static bool Reached(World world, Entity pod)
    {
        var reach = pod.Radius + Contact;
        foreach (var e in world.Grid.Near(pod.X, pod.Y, reach))
        {
            if (Haven(world, pod.Side, e) && Gap(e, pod.X, pod.Y) <= reach) return true;
        }
        return false;
    }

    /// <summary>A ship of `f`'s just come in (Reserves.Update): a crew waiting for its class makes a rank 2 of it, if it was lower.</summary>
    public static void Board(World world, FactionState f, Entity ship)
    {
        if (ship.Hero is not null || ship.Rank >= CrewRank || f.Crews.Of(ship.Cls, CrewRank) <= 0) return;
        f.Crews.Add(ship.Cls, CrewRank, -1);
        Veterans.Promote(world, ship, CrewRank, news: false);
    }
}
