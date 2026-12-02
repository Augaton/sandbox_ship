// Battle terrain (not in the web version): nebulae that hide the ships inside them and slow
// their shields, asteroid belts that block ships and light shots, gravity wells that slow down
// and bend whatever comes near. Drawn from the seed on a stream of its own
// (the map itself stays the web version's), the same around every seat; sent once to players.
using SandboxShip.Sim.Data;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim;

/// <summary>
/// A well keeps the number it had beside the minefields, now gone: a battle save from before
/// still reads its wells as wells, and one holding a minefield is refused, never read as a well.
/// </summary>
public enum TerrainKind { Nebula, Belt, Well = 3 }

/// <summary>How much terrain a generated battle map gets: none, a little, or a lot.</summary>
public enum TerrainDensity { None, Light, Dense }

/// <summary>
/// A piece of terrain. A circle (X, Y, Radius), save a belt: a band of rocks from (X, Y) to
/// (X2, Y2), Radius wide on each side.
/// </summary>
public sealed class TerrainPatch(int id, TerrainKind kind, double x, double y, double radius) : IPoint
{
    public int Id = id;
    public TerrainKind Kind = kind;
    public double X { get; set; } = x;
    public double Y { get; set; } = y;
    public double X2 = x, Y2 = y;
    public double Radius = radius;

    /// <summary>How far (x, y) lies from the patch's core: its center, or a belt's spine.</summary>
    public double Distance(double x, double y)
    {
        if (Kind != TerrainKind.Belt) return Hypot(x - X, y - Y);
        var (bx, by) = (X2 - X, Y2 - Y);
        var len2 = bx * bx + by * by;
        var k = len2 > 0 ? Math.Clamp(((x - X) * bx + (y - Y) * by) / len2, 0, 1) : 0;
        return Hypot(x - (X + bx * k), y - (Y + by * k));
    }

    /// <summary>Whether (x, y) lies within `pad` of the patch.</summary>
    public bool Holds(double x, double y, double pad = 0) => Distance(x, y) < Radius + pad;
}

public static class Terrains
{
    /// <summary>
    /// A ship in a nebula is seen only this close, whatever looks at it; its shields and its hull,
    /// if it mends itself, come back there at this share of their pace: every race's own way of
    /// lasting is hampered alike.
    /// </summary>
    public const double NebulaSight = 320, NebulaRepair = 0.5;
    /// <summary>
    /// A gravity well: a ship at its center goes at this share of its speed, and is pulled in at
    /// up to this many pixels a second (less the heavier it is); a shot passing by is bent by up to
    /// this much a second.
    /// </summary>
    public const double WellSlow = 0.5, WellPull = 70, WellBend = 320;
    /// <summary>
    /// The pull never passes this share of the ship's own speed where it is: a well slows a ship
    /// down, never holds it for good (a frigate at a well's center went at 45 and was pulled at 49).
    /// </summary>
    const double WellHold = 0.75;
    /// <summary>Room a ship keeps from a belt when it goes around.</summary>
    const double Clearance = 30;
    /// <summary>The most pieces a battle may have, read from a snapshot or a save: far more than any map has.</summary>
    public const int MaxPieces = 256;

    // Effects.

    /// <summary>The piece of terrain at (x, y), for the view: a belt or a well before the nebula it lies in.</summary>
    public static TerrainPatch? At(World world, double x, double y)
    {
        TerrainPatch? found = null;
        foreach (var p in world.Terrain)
        {
            if (!p.Holds(x, y)) continue;
            if (p.Kind != TerrainKind.Nebula) return p;
            found ??= p;
        }
        return found;
    }

    public static bool InNebula(World world, double x, double y)
    {
        foreach (var p in world.Terrain)
        {
            if (p.Kind == TerrainKind.Nebula && p.Holds(x, y)) return true;
        }
        return false;
    }

    /// <summary>How far an enemy sees `e`: no limit, but close in a nebula.</summary>
    public static double SightCap(World world, Entity e) =>
        world.Terrain.Count > 0 && e.Kind == EntityKind.Ship && InNebula(world, e.X, e.Y) ? NebulaSight : double.PositiveInfinity;

    /// <summary>At what share a ship's shields and hull come back: less in a nebula.</summary>
    public static double RepairShare(World world, Entity e) =>
        world.Terrain.Count > 0 && e.Kind == EntityKind.Ship && InNebula(world, e.X, e.Y) ? NebulaRepair : 1;

    /// <summary>At what share of its speed a ship goes: less the nearer it is to a well's center.</summary>
    public static double SpeedShare(World world, Entity e)
    {
        var share = 1.0;
        foreach (var p in world.Terrain)
        {
            if (p.Kind != TerrainKind.Well || Math.Abs(e.X - p.X) > p.Radius || Math.Abs(e.Y - p.Y) > p.Radius) continue;
            var d = p.Distance(e.X, e.Y);
            if (d < p.Radius) share = Math.Min(share, WellSlow + (1 - WellSlow) * d / p.Radius);
        }
        return share;
    }

    /// <summary>Whether a shot of this kind crashes on the rocks at (x, y): every one but the heavy rays and the beams.</summary>
    public static bool Stops(World world, WeaponKind kind, double x, double y)
    {
        if (kind is WeaponKind.Ray or WeaponKind.Beam) return false;
        foreach (var p in world.Terrain)
        {
            if (p.Kind == TerrainKind.Belt && p.Holds(x, y)) return true;
        }
        return false;
    }

    /// <summary>Whether a structure of this radius may stand at (x, y): not on rocks or in a well.</summary>
    public static bool Clear(World world, double x, double y, double radius)
    {
        foreach (var p in world.Terrain)
        {
            if (p.Kind != TerrainKind.Nebula && p.Holds(x, y, radius)) return false;
        }
        return true;
    }

    /// <summary>The wells of the step: per thread, out of the battle state, as Movement's scratch.</summary>
    [ThreadStatic] static List<TerrainPatch>? wells;

    /// <summary>
    /// Every step, after the ships moved: wells pull ships in and bend shots. Each shot is read
    /// once for all the wells, not once a well: a map may have a dozen wells and thousands of shots.
    /// </summary>
    public static void Update(World world, double dt)
    {
        var found = wells ??= [];
        found.Clear();
        foreach (var p in world.Terrain)
        {
            if (p.Kind != TerrainKind.Well) continue;
            Pull(world, p, dt);
            found.Add(p);
        }
        if (found.Count == 0) return;
        foreach (var s in world.Projectiles)
        {
            // A shell fired at a spot lands on it (Combat.Shell): its scatter is all the aim it misses by.
            if (s.Homing || s.Ttl <= 0 || s.Blast > 0) continue;
            foreach (var p in found) Bend(p, s, dt);
        }
        // Holds no battle's pieces past its step.
        found.Clear();
    }

    static void Pull(World world, TerrainPatch p, double dt)
    {
        foreach (var e in world.Grid.Near(p.X, p.Y, p.Radius))
        {
            if (e.Kind != EntityKind.Ship) continue;
            var (dx, dy) = (p.X - e.X, p.Y - e.Y);
            var d = Hypot(dx, dy);
            if (d >= p.Radius || d < 1) continue;
            var heft = e.Size switch { SizeClass.Small => 1.0, SizeClass.Medium => 0.7, _ => 0.45 };
            var free = WellHold * Movement.CruiseSpeed(world, e) * (WellSlow + (1 - WellSlow) * d / p.Radius);
            var pull = Math.Min(WellPull * heft * (1 - d / p.Radius), free) * dt;
            e.X += dx / d * Math.Min(pull, d);
            e.Y += dy / d * Math.Min(pull, d);
        }
    }

    /// <summary>A shot passing by a well, turned toward its center, its speed kept.</summary>
    static void Bend(TerrainPatch p, Projectile s, double dt)
    {
        var (dx, dy) = (p.X - s.X, p.Y - s.Y);
        // Out of the well's square, at a glance: no root to take.
        if (Math.Abs(dx) >= p.Radius || Math.Abs(dy) >= p.Radius) return;
        var d = Hypot(dx, dy);
        if (d >= p.Radius || d < 1) return;
        var bend = WellBend * (1 - d / p.Radius) * dt;
        var (vx, vy) = (s.Vx + dx / d * bend, s.Vy + dy / d * bend);
        var v = Hypot(vx, vy);
        if (v <= 0) return;
        (s.Vx, s.Vy) = (vx / v * s.Speed, vy / v * s.Speed);
    }

    /// <summary>Pushes a ship out of the rocks it ran into: they do not move.</summary>
    public static void PushOut(World world, Entity e)
    {
        foreach (var p in world.Terrain)
        {
            if (p.Kind != TerrainKind.Belt) continue;
            var min = p.Radius + e.Radius * 0.8;
            var (bx, by) = (p.X2 - p.X, p.Y2 - p.Y);
            var len2 = bx * bx + by * by;
            var k = len2 > 0 ? Math.Clamp(((e.X - p.X) * bx + (e.Y - p.Y) * by) / len2, 0, 1) : 0;
            var (nx, ny) = (p.X + bx * k, p.Y + by * k);
            var (dx, dy) = (e.X - nx, e.Y - ny);
            var d = Hypot(dx, dy);
            if (d >= min) continue;
            if (d < 1e-6)
            {
                // On the spine itself: out to one side, square to it.
                var len = Math.Sqrt(len2);
                (dx, dy, d) = len > 0 ? (-by / len, bx / len, 1) : (1, 0, 1);
            }
            e.X = nx + dx / d * min;
            e.Y = ny + dy / d * min;
        }
    }

    /// <summary>Moves a destination off the rocks: a point inside them could never be reached.</summary>
    public static Point OffRocks(World world, double x, double y, double radius)
    {
        foreach (var p in world.Terrain)
        {
            if (p.Kind != TerrainKind.Belt) continue;
            var min = p.Radius + radius + 4;
            var (bx, by) = (p.X2 - p.X, p.Y2 - p.Y);
            var len2 = bx * bx + by * by;
            var k = len2 > 0 ? Math.Clamp(((x - p.X) * bx + (y - p.Y) * by) / len2, 0, 1) : 0;
            var (nx, ny) = (p.X + bx * k, p.Y + by * k);
            var d = Hypot(x - nx, y - ny);
            if (d >= min) continue;
            var len = Math.Sqrt(len2);
            var (ux, uy) = d > 1e-6 ? ((x - nx) / d, (y - ny) / d) : len > 0 ? (-by / len, bx / len) : (1, 0);
            (x, y) = (nx + ux * min, ny + uy * min);
        }
        return new Point(x, y);
    }

    /// <summary>
    /// Where a ship heading for (x, y) should steer instead, to go around what is in its way: the
    /// nearest belt across its path, by the end that makes the shorter way: the farthest point it
    /// can see on an arc around that end, so that it rounds the end as a string pulled tight
    /// would. A belt with the ship and the point on the same side of it is not in the way: the
    /// ship slides along. (x, y) itself when nothing is in the way. No path search: a fleet never
    /// gets stuck, it slides along.
    /// </summary>
    public static Point Around(World world, Entity e, double x, double y)
    {
        if (world.Terrain.Count == 0) return new Point(x, y);
        var (dx, dy) = (x - e.X, y - e.Y);
        var len = Hypot(dx, dy);
        if (len < 1) return new Point(x, y);
        var (ux, uy) = (dx / len, dy / len);
        TerrainPatch? first = null;
        var firstAt = double.PositiveInfinity;
        var pad = e.Radius + Clearance;
        var (minX, maxX, minY, maxY) = (Math.Min(e.X, x) - pad, Math.Max(e.X, x) + pad, Math.Min(e.Y, y) - pad, Math.Max(e.Y, y) + pad);
        foreach (var p in world.Terrain)
        {
            if (p.Kind != TerrainKind.Belt) continue;
            // Far from the way, at a glance: most pieces, for most ships.
            if (Math.Min(p.X, p.X2) - p.Radius > maxX || Math.Max(p.X, p.X2) + p.Radius < minX
                || Math.Min(p.Y, p.Y2) - p.Radius > maxY || Math.Max(p.Y, p.Y2) + p.Radius < minY) continue;
            if (SameSide(p, e.X, e.Y, x, y)) continue;
            var at = Crossing(p, e.X, e.Y, ux, uy, len, pad);
            if (at < firstAt)
            {
                firstAt = at;
                first = p;
            }
        }
        if (first is null) return new Point(x, y);
        return RoundEnd(first, e, x, y, first.Radius + e.Radius + Clearance);
    }

    /// <summary>
    /// The way around a belt's end: of the points on an arc `room` out from the end, from the
    /// ship's side over the tip to the far side, the farthest the ship can reach in a straight
    /// line clear of the rocks; the first of them if it sees none, hugging the band.
    /// </summary>
    static Point RoundEnd(TerrainPatch p, Entity e, double x, double y, double room)
    {
        var (ax, ay, bx, by) = (p.X, p.Y, p.X2, p.Y2);
        var viaA = Hypot(ax - e.X, ay - e.Y) + Hypot(x - ax, y - ay);
        var viaB = Hypot(bx - e.X, by - e.Y) + Hypot(x - bx, y - by);
        var (ex, ey, ox, oy) = viaA <= viaB ? (ax, ay, bx, by) : (bx, by, ax, ay);
        var span = Hypot(ex - ox, ey - oy);
        // Out of the band at that end, and square to it toward the ship's side.
        var (sx, sy) = span > 0 ? ((ex - ox) / span, (ey - oy) / span) : (1.0, 0.0);
        var (nx, ny) = (-sy, sx);
        if ((e.X - ex) * nx + (e.Y - ey) * ny < 0) (nx, ny) = (-nx, -ny);
        var clear = p.Radius + e.Radius + Clearance / 2;
        var best = default(Point);
        for (var i = 0; i <= ArcSteps; i++)
        {
            var a = Math.PI / 2 - i * Math.PI / ArcSteps;
            var q = new Point(ex + (Math.Cos(a) * sx + Math.Sin(a) * nx) * room, ey + (Math.Cos(a) * sy + Math.Sin(a) * ny) * room);
            if (i == 0 || SpineDistance(p, e.X, e.Y, q.X, q.Y) >= clear) best = q;
        }
        return best;
    }

    /// <summary>Points on the arc around a belt's end, a sixth of a half turn apart: each sees the next past the rocks.</summary>
    const int ArcSteps = 6;

    /// <summary>Whether two points lie on the same side of a band's line, strictly: then it does not stand between them.</summary>
    static bool SameSide(TerrainPatch p, double ax, double ay, double bx, double by)
    {
        var (sx, sy) = (p.X2 - p.X, p.Y2 - p.Y);
        var da = sx * (ay - p.Y) - sy * (ax - p.X);
        var db = sx * (by - p.Y) - sy * (bx - p.X);
        return da * db > 0;
    }

    /// <summary>The shortest distance between the segment from (ax, ay) to (bx, by) and a band's spine.</summary>
    static double SpineDistance(TerrainPatch p, double ax, double ay, double bx, double by)
    {
        static double Cross(double ox, double oy, double px, double py, double qx, double qy) => (px - ox) * (qy - oy) - (py - oy) * (qx - ox);
        // Crossing segments touch.
        var d1 = Cross(ax, ay, bx, by, p.X, p.Y);
        var d2 = Cross(ax, ay, bx, by, p.X2, p.Y2);
        var d3 = Cross(p.X, p.Y, p.X2, p.Y2, ax, ay);
        var d4 = Cross(p.X, p.Y, p.X2, p.Y2, bx, by);
        if (d1 * d2 < 0 && d3 * d4 < 0) return 0;
        return Math.Min(Math.Min(ToSegment(ax, ay, p.X, p.Y, p.X2, p.Y2), ToSegment(bx, by, p.X, p.Y, p.X2, p.Y2)),
            Math.Min(ToSegment(p.X, p.Y, ax, ay, bx, by), ToSegment(p.X2, p.Y2, ax, ay, bx, by)));
    }

    /// <summary>The distance from (x, y) to the segment from (ax, ay) to (bx, by).</summary>
    static double ToSegment(double x, double y, double ax, double ay, double bx, double by)
    {
        var (vx, vy) = (bx - ax, by - ay);
        var len2 = vx * vx + vy * vy;
        var k = len2 > 0 ? Math.Clamp(((x - ax) * vx + (y - ay) * vy) / len2, 0, 1) : 0;
        return Hypot(x - ax - vx * k, y - ay - vy * k);
    }

    /// <summary>How far along a path (from (x, y), along (ux, uy), `len` long) it first comes within `pad` of a belt; infinity if never.</summary>
    static double Crossing(TerrainPatch p, double x, double y, double ux, double uy, double len, double pad)
    {
        var reach = p.Radius + pad;
        // A path that never comes near the band needs no closer look.
        if (SpineDistance(p, x, y, x + ux * len, y + uy * len) >= reach) return double.PositiveInfinity;
        // A band: the nearest of its spine's points to the path, sampled along the spine; a band is short.
        var best = double.PositiveInfinity;
        var span = Hypot(p.X2 - p.X, p.Y2 - p.Y);
        var n = Math.Max(1, (int)Math.Ceiling(span / Math.Max(20, reach * 0.5)));
        for (var i = 0; i <= n; i++)
        {
            var k = (double)i / n;
            var (cx, cy) = (p.X + (p.X2 - p.X) * k, p.Y + (p.Y2 - p.Y) * k);
            best = Math.Min(best, CircleHit(cx - x, cy - y, ux, uy, len, reach));
        }
        return best;
    }

    /// <summary>
    /// Where along a ray (from the origin, along (ux, uy), `len` long) it enters the circle of
    /// radius r at (cx, cy); infinity if it does not, or if it heads away from the center: a ship
    /// on its way out of a circle is not stopped by it.
    /// </summary>
    static double CircleHit(double cx, double cy, double ux, double uy, double len, double r)
    {
        var along = cx * ux + cy * uy;
        if (along <= 0) return double.PositiveInfinity;
        var off2 = cx * cx + cy * cy - along * along;
        if (off2 >= r * r) return double.PositiveInfinity;
        var at = along - Math.Sqrt(r * r - off2);
        return at > len ? double.PositiveInfinity : Math.Max(0, at);
    }

    // The map.

    /// <summary>
    /// Lays the terrain of a generated battle map: the same pieces around every seat, in its own
    /// frame (toward the map's center, and across), and between the seats; a piece that does not
    /// fit for one seat goes for none, and is tried again a little farther off, the same for all.
    /// Nothing on the stations and their surroundings, on the mining fields, the beacons or the
    /// raid's colossus. Its draws are its own, from the seed: the map without terrain is the same
    /// as before, and a dense map is the light one with more.
    /// </summary>
    public static void Generate(World world, TerrainDensity density, IReadOnlyList<Point> spots, int seed)
    {
        // An assault is a race against the clock: whatever slows the attackers down, a detour, a
        // well, a cloud the defenders wait in, hands the defence the game (measured: from 15
        // defences won out of 24 to 21). It has none, and neither has a convoy, whose transport
        // a well or a belt would hold up for good.
        if (density == TerrainDensity.None || spots.Count == 0 || Modes.TwoSided(world.Mode.Kind)) return;
        var state = unchecked(seed * 7919 + 0x2F6E2B);
        double Draw() => Rng.Mulberry32(ref state);
        var c = new Point(world.Width / 2, world.Height / 2);
        // The same choices for every seat: which side gets the band, and a little play in the layout.
        var flip = Draw() < 0.5 ? 1 : -1;
        double Jitter(double amount) => (Draw() * 2 - 1) * amount;
        // Sizes to the map: a small one has less room.
        var k = Math.Clamp(Math.Min(world.Width, world.Height) / 4000, 0.75, 1.2);
        // Around each seat, a band and, on the other flank, a small well: on a small map, often the
        // only piece with room.
        Piece[] light =
        [
            new(TerrainKind.Belt, 0.5 + Jitter(0.05), flip * (0.45 + Jitter(0.05)), 70, (600 + Jitter(100)) * k, 1.2 + Jitter(0.2)),
            new(TerrainKind.Well, 0.55 + Jitter(0.05), -flip * (0.42 + Jitter(0.05)), (200 + Jitter(25)) * k, 0, 0),
        ];
        Piece[] dense =
        [
            new(TerrainKind.Nebula, 0.25 + Jitter(0.05), flip * (0.9 + Jitter(0.08)), (340 + Jitter(40)) * k, 0, 0),
            new(TerrainKind.Belt, 0.9 + Jitter(0.04), -flip * (0.75 + Jitter(0.05)), 70, (480 + Jitter(80)) * k, 1.8 + Jitter(0.2)),
            new(TerrainKind.Well, 0.35 + Jitter(0.05), -flip * (1.0 + Jitter(0.08)), (170 + Jitter(25)) * k, 0, 0),
        ];
        // The middle: a well or a nebula.
        var middle = Draw() < 0.5 ? TerrainKind.Well : TerrainKind.Nebula;
        var middleRadius = (middle == TerrainKind.Well ? 340 + Jitter(30) : 460 + Jitter(50)) * k;
        foreach (var piece in light) Place(world, spots, c, piece, Draw);
        TryAdd(world, spots, [Make(middle, c.X, c.Y, middleRadius)]);
        if (density == TerrainDensity.Dense)
        {
            foreach (var piece in dense) Place(world, spots, c, piece, Draw);
            // Nebulae between the seats as well.
            var between = Between(spots, c, 0.55);
            TryAdd(world, spots, [.. between.Select(p => Make(TerrainKind.Nebula, p.X, p.Y, 320 * k))]);
        }
        Number(world);
    }

    /// <summary>
    /// The terrain of the classic map, the hand-made one for two: always the same, mirrored about
    /// the center, as fair as the map. It does not change with the seed: the classic map never does.
    /// </summary>
    public static void Classic(World world, TerrainDensity density, IReadOnlyList<Point> spots)
    {
        if (density == TerrainDensity.None) return;
        Generate(world, density, spots, 1);
    }

    /// <summary>
    /// A battle over a planet in a nebula (PlanetSpecial.Nebula): the cloud fills the middle of
    /// the field, between the defender's home and where the attacker comes in.
    /// </summary>
    public static void PlanetNebula(World world, Point home, Point away)
    {
        world.Terrain.Add(Make(TerrainKind.Nebula, (home.X + away.X) / 2, (home.Y + away.Y) / 2, 560));
        Number(world);
    }

    /// <summary>A piece of the layout around each seat: its place in the seat's frame, as shares of the way to the center, its size, a band's length and turn.</summary>
    readonly record struct Piece(TerrainKind Kind, double Ahead, double Across, double Radius, double Length, double Turn);

    /// <summary>Tries of a piece: where the layout puts it, then up to this many times again, each a little farther off.</summary>
    const int Tries = 30;

    /// <summary>Open ground kept about the raid's ships past their hull, and room kept about any other ship on the map.</summary>
    const double RaidRoom = 500, ShipRoom = 200;

    static void Place(World world, IReadOnlyList<Point> spots, Point c, Piece piece, Func<double> draw)
    {
        for (var t = 0; t <= Tries; t++)
        {
            var spread = Math.Min(0.5, 0.03 * t);
            var at = t == 0 ? piece : piece with
            {
                // Drawn in from the flanks, where the map's edges are, as the tries go.
                Ahead = Math.Clamp(piece.Ahead + (draw() * 2 - 1) * spread, 0.2, 0.95),
                Across = Math.Clamp(piece.Across * Math.Max(0.4, 1 - 0.02 * t) + (draw() * 2 - 1) * spread, -1.2, 1.2),
                Turn = piece.Turn + (draw() * 2 - 1) * spread * 3,
            };
            if (TryAdd(world, spots, Lay(spots, c, at))) return;
        }
    }

    /// <summary>The piece around every seat, in its frame.</summary>
    static List<TerrainPatch> Lay(IReadOnlyList<Point> spots, Point c, Piece piece)
    {
        var made = new List<TerrainPatch>();
        foreach (var s in spots)
        {
            var (fx, fy) = (c.X - s.X, c.Y - s.Y);
            var reach = Hypot(fx, fy);
            if (reach < 1) return [];
            var (ux, uy) = (fx / reach, fy / reach);
            var (vx, vy) = (-uy, ux);
            var (px, py) = (s.X + ux * reach * piece.Ahead + vx * reach * piece.Across, s.Y + uy * reach * piece.Ahead + vy * reach * piece.Across);
            var p = Make(piece.Kind, px, py, piece.Radius);
            if (piece.Kind == TerrainKind.Belt)
            {
                // A band turned from the seat's axis, centered on its place.
                var a = Math.Atan2(uy, ux) + piece.Turn;
                var (hx, hy) = (Math.Cos(a) * piece.Length / 2, Math.Sin(a) * piece.Length / 2);
                (p.X, p.Y, p.X2, p.Y2) = (px - hx, py - hy, px + hx, py + hy);
            }
            made.Add(p);
        }
        return made;
    }

    /// <summary>Points between neighbouring seats, around the center, `share` of the way out toward them.</summary>
    static List<Point> Between(IReadOnlyList<Point> spots, Point c, double share)
    {
        var angles = spots.Select(s => Math.Atan2(s.Y - c.Y, s.X - c.X)).OrderBy(a => a).ToList();
        var reach = spots.Average(s => Hypot(s.X - c.X, s.Y - c.Y)) * share;
        var out_ = new List<Point>();
        for (var i = 0; i < angles.Count; i++)
        {
            var a = angles[i];
            var b = i + 1 < angles.Count ? angles[i + 1] : angles[0] + Math.Tau;
            var mid = (a + b) / 2;
            out_.Add(new Point(c.X + Math.Cos(mid) * reach, c.Y + Math.Sin(mid) * reach));
        }
        return out_;
    }

    static TerrainPatch Make(TerrainKind kind, double x, double y, double radius) => new(0, kind, x, y, radius);

    /// <summary>Adds the pieces, all or none: each must fit the map and keep clear of everything that matters.</summary>
    static bool TryAdd(World world, IReadOnlyList<Point> spots, List<TerrainPatch> made)
    {
        if (made.Count == 0) return false;
        foreach (var p in made)
        {
            if (!Fits(world, spots, p)) return false;
        }
        // And clear of each other.
        for (var i = 0; i < made.Count; i++)
        {
            for (var j = i + 1; j < made.Count; j++)
            {
                if (Apart(made[i], made[j]) && Overlap(made[i], made[j], 120)) return false;
            }
        }
        world.Terrain.AddRange(made);
        return true;
    }

    static bool Fits(World world, IReadOnlyList<Point> spots, TerrainPatch p)
    {
        const double Margin = 220;
        var hard = p.Kind != TerrainKind.Nebula;
        foreach (var (x, y) in Ends(p))
        {
            if (x < Margin || y < Margin || x > world.Width - Margin || y > world.Height - Margin) return false;
        }
        // Stations, their surroundings and the way out of them.
        var keep = hard ? Station.ConstructionRadius + 150 : Station.ConstructionRadius - 150;
        foreach (var s in spots) if (p.Holds(s.X, s.Y, keep)) return false;
        foreach (var e in world.Entities)
        {
            if (e.Kind == EntityKind.Structure && p.Holds(e.X, e.Y, e.Radius + (hard ? 200 : 0))) return false;
            // Ships a mode put on the map, off their hull (a long one's measured from its keel): the
            // raid keeps open ground about it to be fought on; a seat's ship (a flagship by its
            // station) only room for itself.
            if (e.Kind == EntityKind.Ship && Worlds.Keel(e, p.X, p.Y) is var (kx, ky)
                && p.Holds(kx, ky, e.Girth + (e.Side == Faction.Errant ? RaidRoom : ShipRoom))) return false;
        }
        if (hard)
        {
            foreach (var f in world.Fields) if (p.Holds(f.X, f.Y, f.Radius + 120)) return false;
        }
        // Beacons are fought over in the open: a cloud there would hand them to whoever lasts
        // without shields (measured: the Nairan won 4 zone games out of 24, against 12).
        foreach (var b in world.Mode.Beacons) if (p.Holds(b.X, b.Y, ZoneControl.Radius + 40)) return false;
        foreach (var q in world.Terrain) if (Apart(p, q) && Overlap(p, q, 120)) return false;
        return true;
    }

    /// <summary>Whether two pieces must keep apart: a nebula may hold rocks or a well, not another cloud.</summary>
    static bool Apart(TerrainPatch a, TerrainPatch b) => (a.Kind == TerrainKind.Nebula) == (b.Kind == TerrainKind.Nebula);

    static IEnumerable<(double X, double Y)> Ends(TerrainPatch p)
    {
        if (p.Kind == TerrainKind.Belt)
        {
            yield return (p.X, p.Y);
            yield return (p.X2, p.Y2);
            yield break;
        }
        yield return (p.X - p.Radius, p.Y);
        yield return (p.X + p.Radius, p.Y);
        yield return (p.X, p.Y - p.Radius);
        yield return (p.X, p.Y + p.Radius);
    }

    /// <summary>Whether two patches come within `gap` of each other (a band sampled along its spine).</summary>
    static bool Overlap(TerrainPatch a, TerrainPatch b, double gap)
    {
        if (a.Kind == TerrainKind.Belt && b.Kind == TerrainKind.Belt)
        {
            for (var i = 0; i <= 8; i++)
            {
                var k = i / 8.0;
                if (b.Holds(a.X + (a.X2 - a.X) * k, a.Y + (a.Y2 - a.Y) * k, a.Radius + gap)) return true;
            }
            return false;
        }
        if (a.Kind == TerrainKind.Belt) (a, b) = (b, a);
        return b.Holds(a.X, a.Y, a.Radius + gap);
    }

    /// <summary>Ids in the order laid down.</summary>
    static void Number(World world)
    {
        for (var i = 0; i < world.Terrain.Count; i++) world.Terrain[i].Id = i + 1;
    }
}
