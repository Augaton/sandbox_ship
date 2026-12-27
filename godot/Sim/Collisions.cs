// Hulls that meet (not in the web version). Where: long hulls meet as far as the bow they are
// drawn with, and swing as they are pushed off center, so that two of them slide past each other.
// What it costs: two foes whose hulls hit lose speed and hull, by their masses and by how fast they
// closed in; ships of a side and its allies only push each other apart (Movement.Separate).
using SandboxShip.Sim.Data;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim;

public static class Collisions
{
    /// <summary>
    /// Hull lost by each of two hulls that hit, for each unit of the blow: the mass they share (Mass)
    /// × the speed they closed in at. Two titans at full speed, bow to bow: 2 700 each of their 25 000
    /// hull and shield; a titan ramming another one at a stand: 5 200.
    /// </summary>
    public const double Crush = 0.007;

    /// <summary>
    /// Two foes closing in slower than this only rub, and what a faster blow does is counted from
    /// there. A ram has no such grace: it goes on crushing for as long as its engines push.
    /// </summary>
    public const double Rub = 30;

    /// <summary>The most a push swings a long hull in a step, in radians: hulls put on each other part without spinning.</summary>
    const double MaxSwing = 0.02;

    /// <summary>A blow that closes in at least this fast is told each time; one hull grinding on another, every GrindBeat steps.</summary>
    const double Jolt = 10;
    const int GrindBeat = 10;

    /// <summary>A blow is taken bow first within 60° of the heading (its cosine): past that, a prow is no use.</summary>
    const double BowFirst = 0.5;

    /// <summary>What a ship weighs against another: by the size of its hull, as when they push each other apart.</summary>
    public static double Mass(Entity e) => e.Radius * e.Radius;

    /// <summary>Half the length of the keel other hulls meet: from the middle to where the bow rounds off; 0 for a round hull.</summary>
    static double HalfKeel(Entity e) => e.Beam > 0 ? Math.Max(0, e.Bow - e.Beam) : 0;

    /// <summary>The point of the keel other hulls meet that is nearest to (x, y).</summary>
    public static (double X, double Y) Keel(Entity e, double x, double y)
    {
        var half = HalfKeel(e);
        if (half <= 0) return (e.X, e.Y);
        var (c, s) = (Math.Cos(e.Angle), Math.Sin(e.Angle));
        var t = Math.Clamp((x - e.X) * c + (y - e.Y) * s, -half, half);
        return (e.X + c * t, e.Y + s * t);
    }

    /// <summary>The nearest points of two hulls' keels: where they meet.</summary>
    public static (double Ax, double Ay, double Bx, double By) Nearest(Entity a, Entity b)
    {
        var (ha, hb) = (HalfKeel(a), HalfKeel(b));
        var (ca, sa) = (Math.Cos(a.Angle), Math.Sin(a.Angle));
        var (cb, sb) = (Math.Cos(b.Angle), Math.Sin(b.Angle));
        var (rx, ry) = (b.X - a.X, b.Y - a.Y);
        var turn = ca * cb + sa * sb;
        var (alongA, alongB) = (rx * ca + ry * sa, rx * cb + ry * sb);
        var cross = 1 - turn * turn;
        // Along a, where the two lines come nearest; keels side by side: abeam of b's middle.
        var t = Math.Clamp(cross > 1e-9 ? (alongA - turn * alongB) / cross : alongA, -ha, ha);
        // The nearest of b's keel to it, then of a's to that one.
        var u = Math.Clamp(t * turn - alongB, -hb, hb);
        t = Math.Clamp(alongA + u * turn, -ha, ha);
        return (a.X + ca * t, a.Y + sa * t, b.X + cb * u, b.Y + sb * u);
    }

    /// <summary>A long hull pushed by (dx, dy) at the point (x, y) of it swings, as a rod would: the further from its middle, the more.</summary>
    public static void Swing(Entity e, double x, double y, double dx, double dy)
    {
        if (e.Beam <= 0) return;
        var turn = 3 * ((x - e.X) * dy - (y - e.Y) * dx) / (e.Bow * e.Bow);
        e.Angle = Movement.WrapAngle(e.Angle + Math.Clamp(turn, -MaxSwing, MaxSwing));
    }

    /// <summary>
    /// Two foes whose hulls touch at (x, y), (nx, ny) the way from a to b: they lose the speed they
    /// closed in at, the lighter thrown aside the more, and hurt each other alike, but for an armored
    /// prow and for what a ram's side, race and rank add to its damage.
    /// </summary>
    public static void Hit(World world, Entity a, Entity b, double x, double y, double nx, double ny)
    {
        // Wrecks not cleared away yet stop nothing.
        if (a.Hull <= 0 || b.Hull <= 0) return;
        var closing = Along(a, nx, ny) - Along(b, nx, ny);
        if (closing <= 0) return;
        // A structure does not budge: all of the blow is the ship's.
        var fixedB = b.Kind == EntityKind.Structure;
        var (ma, mb) = (Mass(a), Mass(b));
        var shared = fixedB ? ma : ma * mb / (ma + mb);
        Push(a, -nx, -ny, closing * shared / ma);
        if (!fixedB) Push(b, nx, ny, closing * shared / mb);
        var speed = a.Ramming || b.Ramming ? closing : closing - Rub;
        if (speed <= 0) return;
        // An armored prow gives more than it takes; what makes a ram's blows harder leaves those it takes alone.
        var edge = Prow(a, nx, ny) / Prow(b, -nx, -ny);
        var (toB, toA) = (edge * Bonus(world, a), Bonus(world, b) / edge);
        // Neither gives more than is left of it, nor more than it takes to break the other.
        var blow = Math.Min(Crush * shared * speed, Math.Min((Left(a) + 1) / toA, (Left(b) + 1) / toB));
        AbilitySystem.Hurt(world, b, blow * toB, a.Side, by: a);
        AbilitySystem.Hurt(world, a, blow * toA, b.Side, by: b);
        if (speed >= Jolt || world.StepCount % GrindBeat == 0) world.Events.Add(new Collided(x, y, a.Id, b.Id, blow * Math.Max(toA, toB)));
    }

    /// <summary>What a blow along (nx, ny) from `e` is multiplied by: its prow if it is made to ram and meets it bow first, else 1.</summary>
    static double Prow(Entity e, double nx, double ny) =>
        e.Kind == EntityKind.Ship && Ships.Defs[e.Cls].Prow is > 0 and var prow && Math.Cos(e.Angle) * nx + Math.Sin(e.Angle) * ny > BowFirst ? prow : 1;

    /// <summary>A ram's hull is its weapon: it hits as much harder as its guns would (Combat.DamageMult). One that only bumps has no such bonus.</summary>
    static double Bonus(World world, Entity e) => e.Ramming ? Combat.DamageMult(world, e) * (AbilitySystem.IsActive(world, e, AbilityId.Charge) ? Abilities.ChargeBlow : 1) : 1;

    static double Left(Entity e) => Math.Max(0, e.Hull) + e.Shield;

    /// <summary>How fast a ship goes along (nx, ny), what throws it aside included; a structure stands still.</summary>
    static double Along(Entity e, double nx, double ny) =>
        e.Kind == EntityKind.Structure ? 0 : (Math.Cos(e.Angle) * e.Speed + e.KnockX) * nx + (Math.Sin(e.Angle) * e.Speed + e.KnockY) * ny;

    /// <summary>
    /// Gives a ship `dv` more speed along (dx, dy): what lies along its heading goes to its engines'
    /// speed, down to a stop, the rest throws it aside (Movement.Drift).
    /// </summary>
    static void Push(Entity e, double dx, double dy, double dv)
    {
        var (c, s) = (Math.Cos(e.Angle), Math.Sin(e.Angle));
        var along = dv * (dx * c + dy * s);
        if (e.Speed >= 0) along = Math.Max(along, -e.Speed);
        e.Speed += along;
        e.KnockX += dx * dv - c * along;
        e.KnockY += dy * dv - s * along;
    }
}
