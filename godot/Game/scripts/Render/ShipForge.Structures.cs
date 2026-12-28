// Stations, their parts and the buildings around them, drawn in each race's hand as the forged
// ships are: plates lit from the upper left, panel lines, rivets, lit windows. Not in the web
// version, whose stations are assembled from the Space Breaker pack, one look recolored for all.
using Godot;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;

namespace SandboxShip.Render;

public static partial class ShipForge
{
    /// <summary>
    /// World units a structure's pixel stands for, at the size its type is designed for: about
    /// the packs' ships' own, so that everything on the field shares one pixel size.
    /// </summary>
    public const double StructurePixel = 1.5;

    static double P(double world) => world / StructurePixel;

    /// <summary>The silhouette of a weapon, on a part of `role`.</summary>
    public static GunShape GunOf(WeaponDef? w, HardpointRole role) => w?.Kind switch
    {
        WeaponKind.Bullet when w.PointDefense => GunShape.Flak,
        WeaponKind.Bullet when w.Burst > 1 => GunShape.Burst,
        WeaponKind.Bullet when w.IsRail => GunShape.Rail,
        WeaponKind.Bullet => GunShape.Flak,
        WeaponKind.Ray => GunShape.Ray,
        WeaponKind.Beam => GunShape.Beam,
        WeaponKind.Missile when w.IsRocket => GunShape.Rocket,
        WeaponKind.Missile => GunShape.Swarm,
        WeaponKind.Ion => GunShape.Ion,
        WeaponKind.Torpedo => GunShape.Torpedo,
        _ => role == HardpointRole.HeavyTurret ? GunShape.HeavyLaser : GunShape.Laser,
    };

    /// <summary>
    /// A light on a structure: pixels from the sprite's center, its color, where in its cycle it
    /// starts (0 to 1), and whether it blinks rather than breathes.
    /// </summary>
    public readonly record struct Lamp(float X, float Y, Color Color, float Phase, bool Blink);

    /// <summary>A structure's image and the lights the battle view makes live on it.</summary>
    public sealed record Built(Image Image, IReadOnlyList<Lamp> Lamps, double Pixel = StructurePixel, (byte[] Color, byte[] Facing)? Fine = null);

    /// <summary>
    /// A structure on the drawing board: an odd number of columns and rows, so that the middle
    /// falls on a pixel, the lamps noted as they are lit.
    /// </summary>
    sealed class Yard
    {
        public readonly Canvas C;
        public readonly Faction F;
        public readonly Kit K;
        public readonly Hand H;
        public readonly Random Rand;
        /// <summary>The middle, in the canvas's coordinates (pixel row y spans y to y + 1).</summary>
        public readonly double Cy;
        readonly List<(double Dx, int Row, M M, bool Blink, int Side)> lamps = [];

        public Yard(int halfW, int halfH, Faction f, int seed)
        {
            C = new Canvas(halfW * 2 + 1, halfH * 2 + 1);
            F = f;
            K = KitOf(f, C);
            Rand = new Random(seed);
            Cy = halfH + 0.5;
            H = f switch
            {
                Faction.Klaed => new KlaedHand(this),
                Faction.Nairan => new NairanHand(this),
                Faction.Errant => new ErrantHand(this),
                Faction.Orghast => new OrghastHand(this),
                Faction.Vahri => new VahriHand(this),
                Faction.Aelith => new AelithHand(this),
                Faction.Xyrr => new XyrrHand(this),
                Faction.Mekhane => new MekhaneHand(this),
                _ => new NautolanHand(this),
            };
        }

        /// <summary>A lit pixel `dx` from the middle (and its mirror, unless the canvas draws one side) on row `row`, live in battle.</summary>
        public void Lamp(double dx, double row, M m = M.Light, bool blink = false)
        {
            var (x, r) = (Math.Round(dx), (int)Math.Floor(row));
            C.Glow(C.Rect(x - 0.5, r, x + 0.5, r + 1), m, 1);
            lamps.Add((x, r, m, blink, C.Side));
        }

        /// <summary>Draws on one side only: 1 the right, -1 the left, 0 both.</summary>
        public void On(int side, Action draw)
        {
            C.Side = side;
            draw();
            C.Side = 0;
        }

        /// <summary>Lamps round a circle `radius` from (0, cy), `count` of them, starting at `start` radians.</summary>
        public void LampRing(double cy, double radius, int count, double start = 0, M m = M.Light, bool blink = false)
        {
            for (var i = 0; i < count; i++)
            {
                var a = start + i * Math.Tau / count;
                // The mirror draws the left half: only the right half's lamps are placed.
                if (Math.Cos(a) < -1e-6) continue;
                Lamp(Math.Cos(a) * radius, cy + Math.Sin(a) * radius, m, blink);
            }
        }

        public Built Paint(int shade = 0)
        {
            var img = ShipForge.Paint(C, F, shade);
            var colors = Colors(F);
            var list = new List<Lamp>();
            var halfH = C.H / 2.0;
            foreach (var (dx, row, m, blink, side) in lamps)
            {
                var color = colors[m][^1];
                foreach (var x in dx < 0.25 ? [dx] : side != 0 ? [side * dx] : new[] { -dx, dx }) list.Add(new Lamp((float)x, (float)(row + 0.5 - halfH), color, (float)Rand.NextDouble(), blink));
            }
            return new Built(img, list);
        }
    }

    /// <summary>A race's hand for structures: how it builds a hub, a ring, a spar, a module, a gun housing.</summary>
    abstract class Hand(Yard y)
    {
        protected readonly Yard Y = y;
        protected Canvas C => Y.C;

        /// <summary>The body of a station or a building, about `r` round, centered on row `cy`.</summary>
        public abstract void Hub(double cy, double r);
        /// <summary>A ring of hull `r` from the middle, `w` thick.</summary>
        public abstract void Ring(double cy, double r, double w);
        /// <summary>A ring that closes all the way round, as a station's: the race's own ring, unless it leaves gaps in it.</summary>
        public virtual void ClosedRing(double cy, double r, double w) => Ring(cy, r, w);
        /// <summary>A strut from one point to another, `w` thick, and its mirror.</summary>
        public abstract void Spar(double dx0, double y0, double dx1, double y1, double w);
        /// <summary>A block `hw` by `hh` (half sizes) centered `dx` from the middle on row `y`, and its mirror.</summary>
        public abstract void Module(double dx, double y, double hw, double hh);
        /// <summary>The body a gun sits in, `r` round, on row `cy`.</summary>
        public abstract void Housing(double cy, double r);
        /// <summary>The heart of a station: its eye, lit.</summary>
        public abstract void Core(double cy, double r);
        /// <summary>A battlement standing out of a rampart at angle `a` (right half), from `r0` out `len`, `half` wide, a lamp at its tip.</summary>
        public abstract void Merlon(double cy, double a, double r0, double len, double half);
        /// <summary>Armour plate laid over a shape, finished in the race's hand.</summary>
        public abstract void Armor(bool[] shape);

        /// <summary>A citadel's rampart: a ring `w` thick, `r` round, and two lit battlements between each two of its eight towers.</summary>
        public void Rampart(double cy, double r, double w)
        {
            ClosedRing(cy, r, w);
            foreach (var deg in new[] { 15, 30, 60, 75 })
            {
                foreach (var s in new[] { -1, 1 }) Merlon(cy, s * deg * Math.PI / 180, r + w / 2 - 1, 7, 4);
            }
        }

        /// <summary>An arc of armour `w` thick, `r` round, from angle `a0` to `a1` on the right half (and its mirror).</summary>
        public void ArmorArc(double cy, double r, double w, double a0, double a1)
        {
            var far = (r + w) * 1.5;
            var wedge = C.Pair([(0, cy), .. Enumerable.Range(0, 9).Select(i => a0 + (a1 - a0) * i / 8).Select(a => (Math.Cos(a) * far, cy + Math.Sin(a) * far))]);
            Armor(Canvas.And(Annulus(C, cy, r, w), wedge));
        }

        /// <summary>A four-sided plate along angle `a` from (0, cy), from `r0` (`h0` half wide) out to `r1` (`h1` half wide): a merlon, a spire, a point.</summary>
        protected bool[] Blade(double cy, double a, double r0, double r1, double h0, double h1) => Blade(0, cy, a, r0, r1, h0, h1);

        /// <summary>The same from (ox, oy).</summary>
        protected bool[] Blade(double ox, double oy, double a, double r0, double r1, double h0, double h1)
        {
            var (c, s) = (Math.Cos(a), Math.Sin(a));
            (double, double) At(double t, double n) => (ox + c * t - s * n, oy + s * t + c * n);
            return C.Pair(At(r0, -h0), At(r1, -h1), At(r1, h1), At(r0, h0));
        }

        /// <summary>A solar array: dark cells in a frame of plate.</summary>
        public virtual void Panel(double dx, double y, double hw, double hh)
        {
            var frame = C.Rect(dx - hw, y - hh, dx + hw, y + hh);
            C.Raise(frame, M.Plate, 2, 1);
            for (var x = Math.Floor(dx - hw) + 1; x + 3 <= dx + hw; x += 4)
            {
                for (var yy = Math.Floor(y - hh) + 1; yy + 2 <= y + hh; yy += 3)
                {
                    C.Glow(C.Rect(x, yy, x + 3, yy + 2), M.Glass, 0);
                    C.Glow(C.Rect(x, yy, x + 3, yy + 1), M.Glass, 1);
                }
            }
        }

        /// <summary>A dish aerial facing up, its feed lit.</summary>
        public virtual void Dish(double dx, double y, double r)
        {
            C.Raise(C.Oval(dx, y, r, r * 0.8), M.Plate, 5, 2);
            C.Carve(C.Oval(dx, y + r * 0.1, r * 0.7, r * 0.55), 1.8f);
            C.Raise(C.Line(dx, y, dx, y - r * 0.8, 1), M.Trim, 6, 1);
            Y.Lamp(dx, y - r * 0.8, M.Light, true);
        }

        /// <summary>Studs along a line.</summary>
        protected void Rivets(double dx0, double y0, double dx1, double y1, double step)
        {
            var len = Math.Sqrt((dx1 - dx0) * (dx1 - dx0) + (y1 - y0) * (y1 - y0));
            for (var t = 0.0; t <= len; t += step)
            {
                var (x, yy) = (dx0 + (dx1 - dx0) * t / Math.Max(len, 1e-6), y0 + (y1 - y0) * t / Math.Max(len, 1e-6));
                C.Lift(C.Rect(Math.Round(x) - 0.5, Math.Floor(yy), Math.Round(x) + 0.5, Math.Floor(yy) + 1), 0.9f);
            }
        }

    }

    /// <summary>A ring round (0, cy), `r` to its middle line, `w` wide.</summary>
    static bool[] Annulus(Canvas c, double cy, double r, double w) =>
        Canvas.Minus(c.Oval(0, cy, r + w / 2, r + w / 2), c.Oval(0, cy, r - w / 2, r - w / 2));

    /// <summary>Kla'ed: octagons with cut corners, ribbed red caissons, grey girders, yellow dashed trims, cyan eyes.</summary>
    sealed class KlaedHand(Yard y) : Hand(y)
    {
        bool[] Octagon(double cy, double r) => C.Body((r * 0.414, cy - r), (r, cy - r * 0.414), (r, cy + r * 0.414), (r * 0.414, cy + r));

        void Ribs(bool[] shape, double cy, double r, double step)
        {
            for (var dx = 3.0; dx < r - 2; dx += step) C.CarveLine(shape, dx, cy - r, dx, cy + r, 1.1f);
            for (var yy = cy - r + step * 3; yy < cy + r - 2; yy += step * 4) C.CarveLine(shape, 0, yy, r, yy, 1.2f);
        }

        void Dashes(double dx0, double y0, double dx1, double y1)
        {
            var len = Math.Max(Math.Abs(dx1 - dx0), Math.Abs(y1 - y0));
            for (var t = 0.0; t <= len; t += 2)
            {
                var (x, yy) = (dx0 + (dx1 - dx0) * t / Math.Max(len, 1), y0 + (y1 - y0) * t / Math.Max(len, 1));
                C.Glow(C.Rect(Math.Round(x) - 0.5, Math.Floor(yy), Math.Round(x) + 0.5, Math.Floor(yy) + 1), M.Accent, (int)t % 6 < 2 ? 2 : 1);
            }
        }

        public override void Hub(double cy, double r)
        {
            var shape = Octagon(cy, r);
            C.Raise(shape, M.Hull, 4, 2.5f);
            C.Inset(shape, 2.2f);
            Ribs(shape, cy, r, 4);
            // A grey deck on top, its rim dashed yellow, rivets along it.
            var deck = Octagon(cy, r * 0.62);
            C.Raise(deck, M.Plate, 6, 1.5f);
            C.Inset(deck, 1.8f, 0.9f);
            Dashes(r * 0.62 * 0.414, cy - r * 0.62 + 1, r * 0.62 - 1, cy - r * 0.62 * 0.414);
            Dashes(r * 0.62 * 0.414, cy + r * 0.62 - 2, r * 0.62 - 1, cy + r * 0.62 * 0.414);
            Rivets(r * 0.62 - 2, cy - r * 0.3, r * 0.62 - 2, cy + r * 0.3, 3);
            // Lit ports round the rim.
            Y.LampRing(cy, r * 0.84, Math.Clamp((int)(r / 7), 4, 8), Math.PI / 8, M.Light);
        }

        public override void Ring(double cy, double r, double w)
        {
            var outer = Octagon(cy, r + w / 2);
            var ring = Canvas.Minus(outer, Octagon(cy, r - w / 2));
            C.Raise(ring, M.Hull, 4, 1.5f);
            C.Inset(Octagon(cy, r), 0.6f, 1f);
            for (var a = 0.0; a < Math.Tau; a += Math.PI / 12)
            {
                var (c, s) = (Math.Cos(a), Math.Sin(a));
                if (c < 0) continue;
                C.CarveLine(ring, c * (r - w / 2), cy + s * (r - w / 2), c * (r + w / 2), cy + s * (r + w / 2), 1.1f);
            }
            Y.LampRing(cy, r, 8, Math.PI / 8, M.Accent, true);
        }

        public override void Spar(double dx0, double y0, double dx1, double y1, double w)
        {
            var bar = C.Line(dx0, y0, dx1, y1, w);
            C.Raise(bar, M.Plate, 3, 1.5f);
            // A girder: its edges raised, cross braces between them.
            var len = Math.Sqrt((dx1 - dx0) * (dx1 - dx0) + (y1 - y0) * (y1 - y0));
            var (ux, uy) = ((dx1 - dx0) / Math.Max(len, 1e-6), (y1 - y0) / Math.Max(len, 1e-6));
            var (nx, ny) = (-uy * (w / 2 - 1), ux * (w / 2 - 1));
            for (var t = 0.0; t < len; t += w)
            {
                var (ax, ay) = (dx0 + ux * t, y0 + uy * t);
                var (bx, by) = (dx0 + ux * Math.Min(len, t + w), y0 + uy * Math.Min(len, t + w));
                C.CarveLine(bar, ax + nx, ay + ny, bx - nx, by - ny, 1f);
                C.CarveLine(bar, ax - nx, ay - ny, bx + nx, by + ny, 1f);
            }
            if (len > w * 3) Y.Lamp(dx0 + ux * len / 2, y0 + uy * len / 2, M.Accent, true);
        }

        public override void Module(double dx, double y, double hw, double hh)
        {
            var cut = Math.Min(hw, hh) * 0.45;
            var shape = C.Pair((dx - hw + cut, y - hh), (dx + hw - cut, y - hh), (dx + hw, y - hh + cut), (dx + hw, y + hh - cut),
                (dx + hw - cut, y + hh), (dx - hw + cut, y + hh), (dx - hw, y + hh - cut), (dx - hw, y - hh + cut));
            C.Raise(shape, M.Hull, 5, 2);
            C.Inset(shape, 2f);
            for (var x = dx - hw + 3; x < dx + hw - 2; x += 3) C.CarveLine(shape, x, y - hh + 2, x, y + hh - 2, 1f);
            Dashes(dx + hw - 1, y - hh + cut, dx + hw - 1, y + hh - cut);
            Y.Lamp(dx, y - hh + 2, M.Light, true);
        }

        public override void Housing(double cy, double r)
        {
            var hex = C.Body((r * 0.5, cy - r), (r, cy - r * 0.2), (r, cy + r * 0.55), (r * 0.6, cy + r));
            C.Raise(hex, M.Hull, 6, 1.5f);
            C.Inset(hex, 1.5f, 0.8f);
            for (var dx = 2.0; dx < r - 1; dx += 3) C.CarveLine(hex, dx, cy - r * 0.2, dx, cy + r * 0.6, 0.9f);
            C.Glow(C.Line(r - 0.5, cy - r * 0.1, r - 0.5, cy + r * 0.45), M.Accent, 1);
        }

        public override void Core(double cy, double r) => Y.K.Mount(0, cy, r);

        public override void Merlon(double cy, double a, double r0, double len, double half)
        {
            // A grey caisson square to the octagon's side, ribbed across, its face dashed yellow.
            var n = a - Math.IEEERemainder(a, Math.PI / 4);
            var (c, s) = (Math.Cos(n), Math.Sin(n));
            var far = r0 / Math.Cos(a - n);
            var (ox, oy) = (Math.Cos(a) * far - c * r0, cy + Math.Sin(a) * far - s * r0);
            (double, double) At(double t, double k) => (ox + c * t - s * k, oy + s * t + c * k);
            var block = Blade(ox, oy, n, r0 - 4, r0 + len, half, half * 0.75);
            C.Raise(block, M.Plate, 6, 1.5f);
            C.Inset(block, 1.4f, 0.8f);
            for (var t = r0; t < r0 + len - 1; t += 2.5)
            {
                var (p, q) = (At(t, -half), At(t, half));
                C.CarveLine(block, p.Item1, p.Item2, q.Item1, q.Item2, 1f);
            }
            var tip = r0 + len - 1;
            var (d0, d1) = (At(tip, -half * 0.6), At(tip, half * 0.6));
            Dashes(d0.Item1, d0.Item2, d1.Item1, d1.Item2);
            var lamp = At(tip - 2, 0);
            Y.Lamp(lamp.Item1, lamp.Item2, M.Light);
        }

        public override void Armor(bool[] shape)
        {
            C.Raise(shape, M.Hull, 5, 1.5f);
            C.Inset(shape, 1.5f, 0.8f);
            for (var dx = 1.0; dx < C.Cx; dx += 3) C.CarveLine(shape, dx, 0, dx, C.H, 0.9f);
        }
    }

    /// <summary>Nairan: pointed gothic arches, green hull with panel lines following them, beige ridges, violet slots, a teal heart.</summary>
    sealed class NairanHand(Yard y) : Hand(y)
    {
        bool[] Vesica(double cy, double r) => C.Body((0.5, cy - r * 1.12), (r * 0.55, cy - r * 0.86), (r * 0.9, cy - r * 0.42), (r, cy),
            (r * 0.9, cy + r * 0.42), (r * 0.55, cy + r * 0.86), (0.5, cy + r * 1.12));

        void Slots(double dx0, double dx1, double y)
        {
            C.Carve(C.Rect(dx0 - 0.5, y - 1, dx1 + 0.5, y + 4), 1.2f);
            C.Glow(C.Rect(dx0, y, dx1, y + 3), M.Accent, 1);
            C.Glow(C.Rect(dx0, y, dx1, y + 1), M.Accent, 2);
        }

        public override void Hub(double cy, double r)
        {
            var shape = Vesica(cy, r);
            C.Raise(shape, M.Hull, 4, 4);
            C.Inset(shape, 2.5f);
            C.Inset(shape, 7f, 0.9f);
            // Four flying buttresses and a pale ridge in a cross, violet slots in pairs between them.
            foreach (var s in new[] { -1.0, 1.0 }) C.Raise(C.Stroke((r * 0.2, cy + s * r * 0.2), (r * 0.65, cy + s * r * 0.25), (r * 0.95, cy + s * r * 0.75), 4, 2), M.Hull, 6, 2);
            C.Raise(C.Rect(-1.5, cy - r * 1.05, 1.5, cy + r * 1.05), M.Trim, 7, 1.5f);
            C.Raise(C.Rect(0, cy - 1.5, r * 0.95, cy + 1.5), M.Trim, 7, 1.5f);
            for (var yy = cy - r * 0.62; yy < cy + r * 0.55; yy += 9)
            {
                if (Math.Abs(yy - cy) < 5) continue;
                Slots(r * 0.42, r * 0.66, yy);
            }
            Y.LampRing(cy, r * 0.86, Math.Clamp((int)(r / 7), 4, 8), Math.PI / 8, M.Light);
        }

        public override void Ring(double cy, double r, double w)
        {
            var ring = Annulus(C, cy, r, w);
            C.Raise(ring, M.Hull, 4, 2.5f);
            C.Inset(ring, (float)(w / 2 - 0.5), 0.8f);
            // Pointed arches along it: pale ridges every twelfth of a turn.
            for (var a = Math.PI / 12; a < Math.Tau; a += Math.PI / 6)
            {
                var (c, s) = (Math.Cos(a), Math.Sin(a));
                if (c < 0) continue;
                C.Lift(C.Line(c * (r - w / 2), cy + s * (r - w / 2), c * (r + w / 2), cy + s * (r + w / 2), 2), 1.6f);
                C.Dye(C.Line(c * (r - w / 2), cy + s * (r - w / 2), c * (r + w / 2), cy + s * (r + w / 2), 2), M.Trim);
            }
            Y.LampRing(cy, r, 8, Math.PI / 8, M.Accent, false);
        }

        public override void Spar(double dx0, double y0, double dx1, double y1, double w)
        {
            // An arched flying buttress: a curved band, its ridge pale, its edge lit violet.
            var (mx, my) = ((dx0 + dx1) / 2 + (y1 - y0) * 0.12, (y0 + y1) / 2 - (dx1 - dx0) * 0.12);
            C.Raise(C.Stroke((dx0, y0), (mx, my), (dx1, y1), w, w * 0.8), M.Hull, 4, 2.5f);
            C.Raise(C.Stroke((dx0, y0), (mx, my), (dx1, y1), 1.6, 1.4), M.Trim, 6, 1);
            var len = Math.Sqrt((dx1 - dx0) * (dx1 - dx0) + (y1 - y0) * (y1 - y0));
            if (len > w * 3)
            {
                var p = Canvas.Bezier((dx0, y0), (mx, my), (dx1, y1), 0.5);
                Y.Lamp(p.Dx, p.Y, M.Accent, false);
            }
        }

        public override void Module(double dx, double y, double hw, double hh)
        {
            var shape = C.Pair((dx, y - hh), (dx + hw, y - hh * 0.35), (dx + hw, y + hh - 2), (dx + hw - 2, y + hh), (dx - hw + 2, y + hh), (dx - hw, y + hh - 2), (dx - hw, y - hh * 0.35));
            C.Raise(shape, M.Hull, 5, 3);
            C.Inset(shape, 2.5f);
            C.Raise(C.Rect(dx - 0.5, y - hh * 0.7, dx + 0.5, y + hh - 3), M.Trim, 7, 1);
            C.Glow(C.Line(dx + hw, y - hh * 0.25, dx + hw, y + hh - 3), M.Accent, 2);
            Y.Lamp(dx - hw * 0.45, y + hh * 0.3, M.Light);
        }

        public override void Housing(double cy, double r)
        {
            var dome = C.Body((0.5, cy - r * 1.1), (r * 0.65, cy - r * 0.7), (r, cy), (r * 0.8, cy + r * 0.75), (0.5, cy + r));
            C.Raise(dome, M.Hull, 6, 2.5f);
            C.Inset(dome, 1.8f, 0.8f);
            C.Raise(C.Rect(-0.5, cy - r * 0.9, 0.5, cy + r * 0.8), M.Trim, 8, 1);
            C.Glow(C.Rect(r * 0.4, cy + r * 0.05, r * 0.7, cy + r * 0.4), M.Accent, 2);
        }

        public override void Core(double cy, double r)
        {
            C.Raise(C.Oval(0, cy, r, r), M.Trim, 8, 2);
            C.Carve(C.Oval(0, cy, r * 0.72, r * 0.72), 1.4f);
            C.Glow(C.Oval(0, cy, r * 0.55, r * 0.55), M.Light, 1);
            C.Glow(C.Oval(0, cy, r * 0.25, r * 0.25), M.Light, 2);
        }

        public override void Merlon(double cy, double a, double r0, double len, double half)
        {
            // A pointed spire, a pale ridge up it, a violet slot at its foot.
            var (c, s) = (Math.Cos(a), Math.Sin(a));
            var spire = Blade(cy, a, r0 - 4, r0 + len + 3, half, 0.4);
            C.Raise(spire, M.Hull, 5, 2);
            C.Raise(C.Line(c * (r0 - 2), cy + s * (r0 - 2), c * (r0 + len + 1), cy + s * (r0 + len + 1), 1.2), M.Trim, 7, 1);
            C.Glow(C.Line(c * r0 + s * half * 0.6, cy + s * r0 - c * half * 0.6, c * r0 - s * half * 0.6, cy + s * r0 + c * half * 0.6, 1), M.Accent, 2);
            Y.Lamp(c * (r0 + len + 1), cy + s * (r0 + len + 1), M.Light);
        }

        public override void Armor(bool[] shape)
        {
            // Green plate, a pale ridge down its middle.
            C.Raise(shape, M.Hull, 5, 2.5f);
            var d = C.Distance(shape);
            var top = d.Max();
            var ridge = new bool[shape.Length];
            for (var i = 0; i < ridge.Length; i++) ridge[i] = shape[i] && d[i] >= top - 0.4f;
            C.Dye(ridge, M.Trim);
            C.Lift(ridge, 1f);
        }
    }

    /// <summary>Nautolan: stone grown into lobes and etched with mazes, flesh-colored ridges, green crescents, blue chevrons.</summary>
    sealed class NautolanHand(Yard y) : Hand(y)
    {
        void Maze(bool[] shape)
        {
            for (var yy = 2; yy < C.H; yy += 4)
            {
                for (var x = 2; x < C.Cx; x += 4)
                {
                    var dx = C.Cx - x;
                    switch (Y.Rand.Next(3))
                    {
                        case 0: C.CarveLine(shape, dx, yy, dx - 3, yy, 0.9f); break;
                        case 1: C.CarveLine(shape, dx, yy, dx, yy + 3, 0.9f); break;
                        default: C.CarveLine(shape, dx, yy, dx - 2, yy + 2, 0.9f); break;
                    }
                }
            }
        }

        void Crescent(double dx, double y, double r, double tilt)
        {
            for (var t = -0.9; t <= 0.9; t += 0.06)
            {
                var a = tilt + t;
                C.Glow(C.Rect(Math.Round(dx + Math.Cos(a) * r) - 0.5, Math.Floor(y + Math.Sin(a) * r), Math.Round(dx + Math.Cos(a) * r) + 0.5, Math.Floor(y + Math.Sin(a) * r) + 1), M.Accent, Math.Abs(t) < 0.4 ? 2 : 1);
            }
        }

        public override void Hub(double cy, double r)
        {
            // A body grown of five lobes, as a sand dollar.
            var shape = C.Oval(0, cy, r * 0.82, r * 0.82);
            foreach (var a in new[] { -Math.PI / 2, -Math.PI / 10, 3 * Math.PI / 10 })
                shape = Canvas.Or(shape, C.Oval(Math.Abs(Math.Cos(a)) * r * 0.5, cy + Math.Sin(a) * r * 0.5, r * 0.5, r * 0.5));
            C.Raise(shape, M.Hull, 4, 5);
            C.Inset(shape, 2.5f);
            Maze(shape);
            // Flesh ridges out to the lobes, green crescents between them, blue chevrons at the heart.
            foreach (var a in new[] { -Math.PI / 2, -Math.PI / 10, 3 * Math.PI / 10 })
            {
                var (c, s) = (Math.Abs(Math.Cos(a)), Math.Sin(a));
                C.Raise(C.Stroke((c * r * 0.2, cy + s * r * 0.2), (c * r * 0.55, cy + s * r * 0.5 + 2), (c * r * 0.88, cy + s * r * 0.86), 3, 1.5), M.Trim, 7, 1.5f);
            }
            foreach (var a in new[] { -3 * Math.PI / 10, Math.PI / 10, Math.PI / 2 }) Crescent(Math.Abs(Math.Cos(a)) * r * 0.66, cy + Math.Sin(a) * r * 0.66, r * 0.2, a + Math.PI);
            for (var i = 0; i < 3; i++) C.Glow(C.Line(r * 0.22 - i * 2, cy - r * 0.28 + i * 3, 0, cy - r * 0.34 + i * 3, 1.2), M.Glass, i == 0 ? 2 : 1);
            Y.LampRing(cy, r * 0.72, Math.Clamp((int)(r / 7), 4, 8), 0.3, M.Glass);
        }

        public override void Ring(double cy, double r, double w)
        {
            // A broken ring: four crescents of stone, their ridges flesh, lit at their tips.
            foreach (var (a0, a1) in new[] { (-Math.PI / 2 + 0.25, -0.25), (0.25, Math.PI / 2 - 0.25) })
            {
                var am = (a0 + a1) / 2;
                var p0 = (Math.Cos(a0) * r, cy + Math.Sin(a0) * r);
                var p1 = (Math.Cos(a1) * r, cy + Math.Sin(a1) * r);
                var pm = (Math.Cos(am) * r * 1.42, cy + Math.Sin(am) * r * 1.42);
                var band = C.Stroke(p0, pm, p1, w * 0.5, w * 0.5);
                var fat = C.Stroke(p0, (Math.Cos(am) * r * 1.35, cy + Math.Sin(am) * r * 1.35), p1, w * 0.4, w * 0.4);
                C.Raise(Canvas.Or(band, fat), M.Hull, 4, 3);
                Maze(band);
                C.Raise(C.Stroke(p0, pm, p1, 1.5, 1.5), M.Trim, 6, 1);
                Y.Lamp(p0.Item1, p0.Item2, M.Accent, true);
                Y.Lamp(p1.Item1, p1.Item2, M.Accent, true);
            }
        }

        public override void ClosedRing(double cy, double r, double w)
        {
            // A ring of stone grown shut, swelling into a lobe every eighth of a turn, a flesh
            // ridge round its middle, lit green where it swells.
            var ring = Annulus(C, cy, r, w * 0.8);
            for (var a = -3 * Math.PI / 8; a < Math.PI / 2; a += Math.PI / 4)
                ring = Canvas.Or(ring, C.Oval(Math.Cos(a) * r, cy + Math.Sin(a) * r, w * 0.72, w * 0.72));
            C.Raise(ring, M.Hull, 4, 3);
            Maze(ring);
            C.Raise(Annulus(C, cy, r, 1.5), M.Trim, 6, 1);
            for (var a = -3 * Math.PI / 8; a < Math.PI / 2; a += Math.PI / 4)
                Y.Lamp(Math.Cos(a) * (r + w * 0.4), cy + Math.Sin(a) * (r + w * 0.4), M.Accent, true);
        }

        public override void Spar(double dx0, double y0, double dx1, double y1, double w)
        {
            // A tendril, thicker at its root, curling a little.
            var (mx, my) = ((dx0 + dx1) / 2 - (y1 - y0) * 0.08, (y0 + y1) / 2 + (dx1 - dx0) * 0.08);
            var band = C.Stroke((dx0, y0), (mx, my), (dx1, y1), w * 1.15, w * 0.65);
            C.Raise(band, M.Hull, 4, 3);
            Maze(band);
            C.Raise(C.Stroke((dx0, y0), (mx, my), (dx1, y1), 1.6, 1), M.Trim, 6, 1);
        }

        public override void Module(double dx, double y, double hw, double hh)
        {
            var shape = C.Pair((dx, y - hh), (dx + hw, y - hh * 0.1), (dx + hw * 0.55, y + hh), (dx - hw * 0.55, y + hh), (dx - hw, y - hh * 0.1));
            C.Raise(shape, M.Hull, 5, 3);
            C.Inset(shape, 2f);
            Maze(shape);
            C.Raise(C.Line(dx, y - hh + 2, dx, y + hh - 2, 1.5), M.Trim, 7, 1);
            Crescent(dx, y + hh * 0.1, Math.Min(hw, hh) * 0.55, Math.PI / 2);
        }

        public override void Housing(double cy, double r)
        {
            var body = Canvas.Or(C.Oval(0, cy + r * 0.1, r * 0.9, r * 0.85), C.Oval(0, cy - r * 0.45, r * 0.55, r * 0.6));
            C.Raise(body, M.Hull, 6, 2.5f);
            C.Inset(body, 1.6f, 0.8f);
            C.Raise(C.Line(0, cy - r * 0.9, 0, cy + r * 0.8, 1.5), M.Trim, 8, 1);
            Crescent(0, cy + r * 0.15, r * 0.6, Math.PI / 2);
        }

        public override void Core(double cy, double r)
        {
            C.Raise(C.Oval(0, cy, r, r * 0.9), M.Trim, 8, 2);
            C.Carve(C.Oval(0, cy, r * 0.7, r * 0.62), 1.4f);
            C.Glow(C.Oval(0, cy, r * 0.5, r * 0.42), M.Glass, 1);
            C.Glow(C.Oval(0, cy - r * 0.1, r * 0.22, r * 0.18), M.Light, 2);
            Crescent(0, cy, r * 0.85, Math.PI / 2);
        }

        public override void Merlon(double cy, double a, double r0, double len, double half)
        {
            // A knob of stone grown out of the rampart, a flesh ridge out to it, a green crescent round its crown.
            var (c, s) = (Math.Cos(a), Math.Sin(a));
            var at = r0 + len * 0.45;
            var knob = Canvas.Or(C.Oval(c * at, cy + s * at, half * 1.15, half * 1.15), Blade(cy, a, r0 - 4, at, half * 0.8, half));
            C.Raise(knob, M.Hull, 5, 2.5f);
            C.Inset(knob, 1.5f, 0.8f);
            C.Raise(C.Line(c * (r0 - 2), cy + s * (r0 - 2), c * at, cy + s * at, 1.2), M.Trim, 7, 1);
            Crescent(c * at, cy + s * at, half * 0.8, a);
            Y.Lamp(c * at, cy + s * at, M.Glass);
        }

        public override void Armor(bool[] shape)
        {
            C.Raise(shape, M.Hull, 5, 2.5f);
            C.Inset(shape, 1.5f, 0.8f);
            Maze(shape);
        }
    }

    /// <summary>Errants: bronze terraces as old temples, every rim gilded, machinery green with patina, turquoise channels, a violet eye.</summary>
    sealed class ErrantHand(Yard y) : Hand(y)
    {
        void Rim(bool[] shape, int depth = 1)
        {
            var d = C.Distance(shape);
            var band = new bool[shape.Length];
            for (var i = 0; i < band.Length; i++) band[i] = shape[i] && d[i] <= depth + 0.01f;
            C.Dye(band, M.Trim);
            C.Lift(band, 0.8f);
        }

        public override void Hub(double cy, double r)
        {
            // Three terraces, each higher than the one around it, each with its gold rim.
            foreach (var (k, m, h) in new[] { (1.0, M.Hull, 3f), (0.76, M.Hull, 5f), (0.52, M.Plate, 7f) })
            {
                var t = C.Oval(0, cy, r * k, r * k);
                C.Raise(t, m, h, 1.5f);
                Rim(t, k > 0.9 ? 2 : 1);
            }
            // Turquoise channels in a cross across the lower terraces, steps cut into them.
            C.Carve(C.Rect(-1.5, cy - r * 0.98, 1.5, cy + r * 0.98), 1.6f);
            C.Glow(C.Rect(-0.5, cy - r * 0.95, 0.5, cy + r * 0.95), M.Accent, 1);
            C.Carve(C.Rect(0, cy - 1.5, r * 0.98, cy + 1.5), 1.6f);
            C.Glow(C.Rect(0, cy - 0.5, r * 0.95, cy + 0.5), M.Accent, 1);
            for (var a = Math.PI / 8; a < Math.Tau; a += Math.PI / 4)
            {
                var (c, s) = (Math.Cos(a), Math.Sin(a));
                if (c < 0) continue;
                C.CarveLine(C.Oval(0, cy, r, r), c * r * 0.78, cy + s * r * 0.78, c * r * 0.98, cy + s * r * 0.98, 1.2f);
            }
            Y.LampRing(cy, r * 0.88, Math.Clamp((int)(r / 7), 4, 8), Math.PI / 8, M.Accent);
        }

        public override void Ring(double cy, double r, double w)
        {
            var ring = Annulus(C, cy, r, w);
            C.Raise(ring, M.Hull, 4, 1.5f);
            Rim(ring);
            for (var a = 0.0; a < Math.Tau; a += Math.PI / 10)
            {
                var (c, s) = (Math.Cos(a), Math.Sin(a));
                if (c < 0) continue;
                C.CarveLine(ring, c * (r - w / 2), cy + s * (r - w / 2), c * (r + w / 2), cy + s * (r + w / 2), 1.1f);
            }
            Y.LampRing(cy, r, 8, Math.PI / 8, M.Accent, true);
        }

        public override void Spar(double dx0, double y0, double dx1, double y1, double w)
        {
            var bar = C.Line(dx0, y0, dx1, y1, w);
            C.Raise(bar, M.Hull, 3, 1.5f);
            Rim(bar);
            C.Glow(C.Line(dx0, y0, dx1, y1, 1), M.Accent, 1);
        }

        public override void Module(double dx, double y, double hw, double hh)
        {
            var outer = C.Rect(dx - hw, y - hh, dx + hw, y + hh);
            C.Raise(outer, M.Hull, 4, 1.5f);
            Rim(outer);
            var inner = C.Rect(dx - hw * 0.62, y - hh * 0.62, dx + hw * 0.62, y + hh * 0.62);
            C.Raise(inner, M.Plate, 6, 1.5f);
            Rim(inner);
            Y.Lamp(dx, y, M.Accent);
        }

        public override void Housing(double cy, double r)
        {
            var body = C.Oval(0, cy, r, r);
            C.Raise(body, M.Hull, 6, 1.5f);
            Rim(body);
            C.Raise(C.Oval(0, cy, r * 0.6, r * 0.6), M.Plate, 8, 1.5f);
            C.Glow(C.Rect(-0.5, cy - r * 0.55, 0.5, cy + r * 0.55), M.Accent, 1);
        }

        public override void Core(double cy, double r)
        {
            C.Raise(C.Oval(0, cy, r, r), M.Trim, 9, 1.5f);
            C.Carve(C.Oval(0, cy, r * 0.72, r * 0.72), 1.4f);
            C.Glow(C.Oval(0, cy, r * 0.55, r * 0.55), M.Core, 1);
            C.Glow(C.Oval(-r * 0.12, cy - r * 0.15, r * 0.18, r * 0.18), M.Core, 2);
        }

        public override void Merlon(double cy, double a, double r0, double len, double half)
        {
            // A gold point of the citadel's crown, a turquoise gem at its foot.
            var (c, s) = (Math.Cos(a), Math.Sin(a));
            var point = Blade(cy, a, r0 - 4, r0 + len + 2, half, 0.4);
            C.Raise(point, M.Trim, 6.5f, 1);
            C.Raise(C.Oval(c * (r0 - 1), cy + s * (r0 - 1), 2.2, 2.2), M.Trim, 7, 1);
            C.Glow(C.Oval(c * (r0 - 1), cy + s * (r0 - 1), 1.2, 1.2), M.Accent, 1);
            Y.Lamp(c * (r0 + len), cy + s * (r0 + len), M.Accent);
        }

        public override void Armor(bool[] shape)
        {
            C.Raise(shape, M.Hull, 5, 1.5f);
            Rim(shape);
        }
    }

    // The station, level by level: the same plan for every race, each building it its own way.

    /// <summary>
    /// A station of `level`, one outline per level to read it from afar: (1) its hub and the
    /// docks and bastions round it, (2) a closed ring round them all and lit docking bays on its
    /// flank, (3) a spine up and down to its heavy turrets, (4) the same to the sides, a full
    /// cross, and a crown of beacons round the ring, (5) the citadel: a rampart through the
    /// cross's ends and four corner towers, battlements lit between them.
    /// Every part's socket lies where the station's data puts it, on its own side only, for the
    /// parts drawn over them; the doctrine's corner has one from level 3, when a doctrine may be chosen.
    /// </summary>
    public static Built Station(Faction f, int level)
    {
        var halfW = level switch { 1 => 90, 2 or 3 => 98, 4 => 122, _ => 128 };
        var halfH = level switch { 1 => 90, 2 => 98, 3 or 4 => 122, _ => 128 };
        var y = new Yard(halfW, halfH, f, 100 + level);
        var (h, k) = (y.H, y.K);
        var cy = y.Cy;
        // The rampart runs from 86 to 108, through the heavy turrets and the corners, 100 out.
        const double hub = 50, ring = 84, wall = 97;
        var corner = P(Sim.Data.Station.DoctrineSlot.X);
        double[] both = [-1, 1];
        // Arms first, the rest laid over them: up to the shipyard's dock, down to the hangar's.
        foreach (var s in both) h.Spar(0, cy + s * (hub - 6), 0, cy + s * (P(100) - 6), 14);
        if (level >= 3) foreach (var s in both) h.Spar(0, cy + s * P(100), 0, cy + s * P(150), 12);
        if (level >= 2) h.Spar(hub - 6, cy, P(105), cy, 10);
        if (level >= 4) h.Spar(P(105), cy, P(150), cy, 12);
        // Out to the bastions that carry the first turrets, and from level 3 on to the corners.
        foreach (var s in both) h.Spar(hub * 0.62, cy + s * hub * 0.62, P(75), cy + s * P(70), 9);
        if (level >= 3) foreach (var s in both) h.Spar(P(75), cy + s * P(70), corner, cy + s * corner, level >= 5 ? 7 : 4);
        // The ring, and on the citadel the rampart round it, through the cross's ends and the corners.
        if (level >= 2) h.ClosedRing(cy, ring, 10);
        if (level >= 5) h.Rampart(cy, wall, 22);
        // Solar arrays beside the docks, and at levels 3 and 4 beside the heavy bastions (the rampart then takes their place).
        foreach (var s in both) h.Panel(31, cy + s * P(100), 11, 7);
        if (level is 3 or 4) foreach (var s in both) h.Panel(32, cy + s * P(150), 12, 7);
        if (level == 4) foreach (var s in both) h.Panel(P(150), cy + s * 32, 7, 12);
        // The crown of beacons, out from the ring between the arms; the rampart's battlements carry them on.
        if (level == 4)
        {
            for (var a = -3 * Math.PI / 8; a < Math.PI / 2; a += Math.PI / 4)
            {
                var (c, s) = (Math.Cos(a), Math.Sin(a));
                const double at = ring + 13;
                h.Spar(c * (ring + 3), cy + s * (ring + 3), c * (at - 2), cy + s * (at - 2), 4);
                y.C.Raise(y.C.Oval(c * at, cy + s * at, 3.4, 3.4), M.Trim, 8, 1.2f);
                y.C.Glow(y.C.Oval(c * at, cy + s * at, 1.8, 1.8), M.Light, 1);
                y.Lamp(c * at, cy + s * at, M.Light);
            }
        }
        // Bastions and docks: the shipyard's above, the hangar's below, on the flanks from level 2.
        foreach (var s in both) h.Module(P(75), cy + s * P(70), 13, 13);
        foreach (var s in both) h.Module(0, cy + s * P(100), 22, 13);
        if (level >= 2) h.Module(P(105), cy, 13, 18);
        if (level >= 3) foreach (var s in both) h.Module(0, cy + s * P(150), 19, 16);
        if (level >= 4) h.Module(P(150), cy, 16, 19);
        // Corner pads below from level 3 (the doctrine's part, a dish); towers at all four corners on the rampart.
        if (level >= 5) foreach (var s in both) h.Module(corner, cy + s * corner, 15, 15);
        else if (level >= 3) h.Module(corner, cy + corner, 12, 12);
        h.Hub(cy, hub);
        // Docking bays on the flank no part takes: dark mouths, lit.
        if (level >= 2)
        {
            y.On(-1, () =>
            {
                k.Bays(P(105), cy - 12, 3, 6, 14);
                for (var i = 0; i < 3; i++) foreach (var dx in new[] { -5.0, 5.0 }) y.Lamp(P(105) + dx, cy - 12 + i * 9 + 5, M.Light, true);
            });
        }
        // Dishes on the corners no part takes.
        if (level is 3 or 4) h.Dish(corner, cy - corner, 9);
        if (level is 3 or 4) y.On(-1, () => h.Dish(corner, cy + corner, 8));
        if (level >= 5) y.On(-1, () => h.Dish(corner, cy - corner, 10));
        h.Core(cy, 9 + level * 1.5);
        // The sockets of every part the station has at this level, each on its own side.
        void Socket(HardpointRole role, double x, double yy, double radius) =>
            y.On(Math.Sign(x), () => k.Base(role, P(Math.Abs(x)), cy + P(yy), P(radius) * 0.95));
        for (var l = 0; l < level; l++)
        {
            foreach (var slot in Sim.Data.Station.Levels[l].Hardpoints) Socket(slot.Role, slot.X, slot.Y, Hardpoints.Defs[slot.Role].Radius);
        }
        // The doctrine's part may be a shield, a shipyard or docks: a plain socket under the smallest of them.
        var doctrine = Sim.Data.Station.DoctrineSlot;
        if (level >= 3) Socket(HardpointRole.Market, doctrine.X, doctrine.Y, Hardpoints.Defs[HardpointRole.Shield].Radius);
        return y.Paint();
    }

    // The parts: a collar in the race's hand, and over it what the part does.

    /// <summary>A part of a station or a ship, as designed for its role's radius, pointing up.</summary>
    public static Built Part(Faction f, HardpointRole role, GunShape gun)
    {
        if (role == HardpointRole.Arm) return Arm(f);
        var r = P(Hardpoints.Defs[role].Radius);
        var armed = role is HardpointRole.Turret or HardpointRole.HeavyTurret;
        var halfW = (int)Math.Ceiling(r * 1.15) + 1;
        var halfH = armed ? (int)Math.Ceiling(r * 1.75) + 1 : halfW;
        var y = new Yard(halfW, halfH, f, 7 + (int)role * 13 + (int)gun);
        var (c, h, k) = (y.C, y.H, y.K);
        var cy = y.Cy;
        switch (role)
        {
            case HardpointRole.Turret or HardpointRole.HeavyTurret:
                k.Base(HardpointRole.Turret, 0, cy, r);
                if (role == HardpointRole.HeavyTurret) c.Inset(c.Oval(0, cy, r, r), 2.5f, 1f);
                Weapon(y, gun, cy, r * 0.72, role == HardpointRole.HeavyTurret);
                break;
            case HardpointRole.Hangar:
                k.Base(HardpointRole.Turret, 0, cy, r);
                var bay = c.Rect(-r * 0.62, cy - r * 0.55, r * 0.62, cy + r * 0.7);
                c.Raise(bay, M.Plate, 7, 1.5f);
                c.Carve(c.Rect(-r * 0.45, cy - r * 0.35, r * 0.45, cy + r * 0.62), 3f);
                c.Glow(c.Rect(-r * 0.4, cy + r * 0.5, r * 0.4, cy + r * 0.62), M.Light, 1);
                y.Lamp(r * 0.35, cy - r * 0.45, M.Light, true);
                break;
            case HardpointRole.Shield:
                k.Base(HardpointRole.Turret, 0, cy, r);
                c.Raise(c.Oval(0, cy, r * 0.62, r * 0.62), M.Plate, 7, 1.5f);
                c.Glow(c.Oval(0, cy, r * 0.48, r * 0.48), M.Glass, 1);
                c.Glow(c.Oval(-r * 0.1, cy - r * 0.12, r * 0.22, r * 0.22), M.Glass, 2);
                y.LampRing(cy, r * 0.8, 6, Math.PI / 6, M.Glass);
                break;
            case HardpointRole.Shipyard:
                // A gantry: four girders round an open berth, a crane across it, warning lights at its corners.
                k.Base(HardpointRole.Turret, 0, cy, r);
                c.Carve(c.Rect(-r * 0.55, cy - r * 0.55, r * 0.55, cy + r * 0.55), 2.5f);
                foreach (var s in new[] { -1.0, 1.0 }) h.Spar(r * 0.7, cy + s * r * 0.7, -r * 0.7, cy + s * r * 0.7, 3);
                h.Spar(r * 0.7, cy - r * 0.7, r * 0.7, cy + r * 0.7, 3);
                c.Raise(c.Rect(-r * 0.7, cy - 1, r * 0.7, cy + 1), M.Trim, 8, 1);
                y.Lamp(r * 0.7, cy - r * 0.7, M.Accent, true);
                y.Lamp(r * 0.7, cy + r * 0.7, M.Accent, true);
                break;
            case HardpointRole.Market:
                // Trade docks: containers stacked in the race's two colors under a crane, two piers
                // reaching astern past the collar round a lit berth, beacons at their ends.
                k.Base(HardpointRole.Turret, 0, cy, r);
                c.Raise(c.Rect(r * 0.62 - 1.5, cy, r * 0.62 + 1.5, cy + r * 1.12), M.Trim, 6, 1);
                c.Raise(c.Rect(-r * 0.8, cy - r * 0.72, r * 0.8, cy + r * 0.3), M.Plate, 7, 1.5f);
                c.Carve(c.Rect(-r * 0.4, cy + r * 0.38, r * 0.4, cy + r * 0.9), 2.5f);
                c.Glow(c.Rect(-r * 0.32, cy + r * 0.62, r * 0.32, cy + r * 0.62 + 1), M.Light, 1);
                for (var row = 0; row < 2; row++)
                {
                    var top = cy - r * 0.48 + row * 5;
                    foreach (var (x0, x1, m) in new[] { (-1.5, 1.5, row == 0 ? M.Trim : M.Hull), (2.5, 7.5, row == 0 ? M.Hull : M.Trim) })
                    {
                        var box = c.Rect(x0, top, x1, top + 4);
                        c.Raise(box, m, 9, 0.8f);
                        for (var x = x0 + 1.5; x < x1 - 0.5; x += 2) c.Carve(c.Rect(x - 0.5, top + 1, x + 0.5, top + 3), 0.7f);
                    }
                }
                c.Raise(c.Rect(-r * 0.8, cy - r * 0.78, r * 0.8, cy - r * 0.64), M.Trim, 11, 1);
                y.Lamp(r * 0.62, cy + r * 1.05, M.Accent, true);
                y.Lamp(r * 0.8, cy - r * 0.71, M.Light);
                break;
            default:
                // An engine: a block of plate, its nozzle lit.
                c.Raise(c.Rect(-r * 0.75, cy - r, r * 0.75, cy + r * 0.6), M.Plate, 5, 1.5f);
                c.Glow(c.Oval(0, cy + r * 0.55, r * 0.55, r * 0.35), M.Engine, 1);
                c.Glow(c.Oval(0, cy + r * 0.6, r * 0.25, r * 0.18), M.Engine, 2);
                break;
        }
        return y.Paint();
    }

    /// <summary>
    /// A gun's housing and barrels, pointing up from (0, cy), `r` round; `heavy` for the heavy
    /// turrets' bigger guns; `reach` holds an ion projector that much farther out, in capacitor rings.
    /// </summary>
    static void Weapon(Yard y, GunShape gun, double cy, double r, bool heavy, double reach = 1)
    {
        var (c, h) = (y.C, y.H);
        var hr = r * 0.78;
        void Barrel(double dx, double from, double to, double w, M tip = M.Light)
        {
            c.Raise(c.Rect(dx - w / 2, cy - to, dx + w / 2, cy - from), M.Plate, 9, 1);
            if (w >= 2) c.Carve(c.Rect(dx - 0.5, cy - to, dx + 0.5, cy - to + 1), 1.5f);
            c.Glow(c.Rect(dx - w / 2, cy - to, dx + w / 2, cy - to + 1), tip, 1);
        }
        switch (gun)
        {
            case GunShape.Laser or GunShape.HeavyLaser:
                h.Housing(cy, hr);
                var w = gun == GunShape.HeavyLaser || heavy ? 3 : 2;
                Barrel(r * 0.38, r * 0.3, r * 2.3, w);
                if (gun == GunShape.HeavyLaser) for (var t = r * 1.1; t < r * 2.1; t += 4) c.Glow(c.Rect(r * 0.38 - w / 2.0, cy - t, r * 0.38 + w / 2.0, cy - t + 1), M.Accent, 1);
                break;
            case GunShape.Ray:
                h.Housing(cy, hr * 1.05);
                c.Raise(c.Rect(-2.5, cy - r * 2.35, 2.5, cy - r * 0.3), M.Plate, 10, 1.2f);
                for (var t = r * 1.05; t < r * 2.05; t += 3) c.Raise(c.Rect(-3.5, cy - t - 1, 3.5, cy - t), M.Trim, 11, 0.8f);
                c.Glow(c.Rect(-1.5, cy - r * 2.35, 1.5, cy - r * 2.35 + 2), M.Core, 2);
                c.Glow(c.Rect(-0.5, cy - r * 2.2, 0.5, cy - r * 0.5), M.Core, 1);
                break;
            case GunShape.Flak:
                h.Housing(cy, hr * 0.9);
                foreach (var dx in new[] { r * 0.2, r * 0.55 }) Barrel(dx, r * 0.3, r * 1.75, 1, M.Accent);
                c.Raise(c.Rect(-r * 0.6, cy + r * 0.25, r * 0.6, cy + r * 0.7), M.Trim, 7, 1);
                break;
            case GunShape.Beam:
                // A focusing fork: two prongs round a crystal lit from within.
                h.Housing(cy, hr);
                foreach (var t in new[] { 0.0 }) c.Raise(c.Stroke((r * 0.5, cy - r * 0.2 - t), (r * 0.7, cy - r * 1.25), (r * 0.3, cy - r * 2.1), 2.5, 1.5), M.Plate, 9, 1);
                c.Glow(c.Oval(0, cy - r * 1.35, r * 0.26, r * 0.4), M.Glass, 1);
                c.Glow(c.Oval(0, cy - r * 1.4, r * 0.11, r * 0.18), M.Light, 2);
                break;
            case GunShape.Burst:
                // A rotary cannon: barrels in a cluster round a drum.
                h.Housing(cy, hr);
                c.Raise(c.Oval(0, cy - r * 0.45, r * 0.45, r * 0.4), M.Plate, 9, 1.2f);
                foreach (var dx in new[] { 0.0, 1.5 }) Barrel(dx, r * 0.7, r * 2.2, 1, M.Accent);
                c.Glow(c.Rect(-r * 0.45, cy - r * 0.48, r * 0.45, cy - r * 0.42), M.Accent, 1);
                break;
            case GunShape.Swarm:
                // A missile pod: a block of tubes, their mouths ringed with the race's light.
                h.Housing(cy, hr * 0.9);
                var pod = c.Rect(-r * 0.8, cy - r * 1.6, r * 0.8, cy + r * 0.05);
                c.Raise(pod, M.Plate, 9, 1.2f);
                for (var row = 0; row < 3; row++)
                {
                    foreach (var dx in new[] { r * 0.0, r * 0.45 })
                    {
                        var yy = cy - r * 1.4 + row * r * 0.48;
                        c.Carve(c.Rect(dx - 1, yy, dx + 1, yy + 2), 2f);
                        c.Glow(c.Rect(dx - 0.5, yy, dx + 0.5, yy + 1), M.Accent, row == 0 ? 2 : 1);
                    }
                }
                break;
            case GunShape.Ion:
                // A ring projector held out on two arms, its eye blue-white.
                h.Housing(cy, hr);
                var eye = r * 1.7 * reach;
                c.Raise(c.Line(r * 0.45, cy - r * 0.3, r * 0.5, cy - eye + r * 0.35, 2), M.Plate, 9, 1);
                for (var t = r * 0.95; reach > 1 && t < eye - r * 0.6; t += r * 0.38)
                {
                    c.Raise(Annulus(c, cy - t, r * 0.48, 1.4), M.Trim, 10, 0.8f);
                    c.Glow(c.Rect(-r * 0.3, cy - t - 0.5, r * 0.3, cy - t + 0.5), M.Glass, 1);
                }
                c.Raise(Annulus(c, cy - eye, r * 0.55, 2.2), M.Trim, 10, 1);
                c.Glow(c.Oval(0, cy - eye, r * 0.36, r * 0.36), M.Glass, 1);
                c.Glow(c.Oval(0, cy - eye, r * 0.15, r * 0.15), M.Light, 2);
                break;
            case GunShape.Rail:
                // A railgun: two long rails held out on a capacitor block, a lit gap between them.
                h.Housing(cy, hr);
                c.Raise(c.Rect(-r * 0.55, cy - r * 0.95, r * 0.55, cy + r * 0.1), M.Plate, 10, 1.2f);
                foreach (var dx in new[] { -r * 0.32, r * 0.32 }) Barrel(dx, r * 0.6, r * 2.6, 2);
                c.Glow(c.Rect(-0.5, cy - r * 2.5, 0.5, cy - r * 0.9), M.Glass, 1);
                c.Raise(c.Rect(-r * 0.5, cy - r * 1.55 - 1, r * 0.5, cy - r * 1.55), M.Trim, 11, 0.8f);
                break;
            case GunShape.Rocket:
                // A rocket launcher: two wide tubes side by side in a cradle, a warhead lit in each mouth.
                h.Housing(cy, hr * 0.95);
                foreach (var dx in new[] { -r * 0.42, r * 0.42 })
                {
                    c.Raise(c.Rect(dx - r * 0.3, cy - r * 1.9, dx + r * 0.3, cy - r * 0.1), M.Plate, 9, 1.2f);
                    c.Carve(c.Rect(dx - r * 0.2, cy - r * 1.9, dx + r * 0.2, cy - r * 1.6), 2.5f);
                    c.Glow(c.Rect(dx - r * 0.1, cy - r * 1.82, dx + r * 0.1, cy - r * 1.7), M.Accent, 1);
                }
                c.Raise(c.Rect(-r * 0.8, cy - r * 0.6, r * 0.8, cy - r * 0.45), M.Trim, 10, 1);
                break;
            default:
                // A torpedo tube, wide and short, its mouth dark, lit round its lip.
                h.Housing(cy, hr);
                c.Raise(c.Rect(-r * 0.42, cy - r * 1.9, r * 0.42, cy - r * 0.2), M.Plate, 9, 1.2f);
                c.Carve(c.Rect(-r * 0.26, cy - r * 1.9, r * 0.26, cy - r * 1.55), 2.5f);
                c.Glow(c.Rect(-r * 0.42, cy - r * 1.9, r * 0.42, cy - r * 1.9 + 1), M.Accent, 1);
                break;
        }
    }

    // The buildings: a base that stays, and for those that fight or dig, a part that turns over it.

    /// <summary>A building of `type` at `level`, as designed for its type's radius.</summary>
    public static Built Building(Faction f, BuildableType type, int level)
    {
        var r = P(Buildables.Defs[type].Radius);
        var half = (int)Math.Ceiling(r * 1.25) + 2;
        var y = new Yard(half, half, f, 300 + (int)type * 7 + level);
        var (c, h, k) = (y.C, y.H, y.K);
        var cy = y.Cy;
        switch (type)
        {
            case BuildableType.Platform:
                // A gun deck on legs; armored and wider at each level, its mounts more numerous.
                foreach (var a in new[] { -Math.PI / 2, Math.PI / 6 })
                    h.Spar(Math.Abs(Math.Cos(a)) * r * 0.4, cy + Math.Sin(a) * r * 0.4, Math.Abs(Math.Cos(a)) * r * 1.1, cy + Math.Sin(a) * r * 1.1, level >= 2 ? 4 : 3);
                foreach (var a in new[] { -Math.PI / 2, Math.PI / 6 })
                    h.Module(Math.Abs(Math.Cos(a)) * r * 1.05, cy + Math.Sin(a) * r * 1.05, 3 + level * 0.5, 3 + level * 0.5);
                // Levels 2 and 3: armour plates round the deck between its legs.
                if (level is 2 or 3)
                {
                    h.ArmorArc(cy, r * 0.9, 5, -Math.PI / 2 + 0.38, Math.PI / 6 - 0.38);
                    h.ArmorArc(cy, r * 0.9, 5, Math.PI / 6 + 0.38, Math.PI / 2);
                }
                // The bastion: an armored rim round its deck, a socket under each of its four turrets
                // (fore and aft, abeam: the platform's own parts, as on a station).
                if (level >= 4) h.Ring(cy, r * 1.02, 4);
                h.Hub(cy, r * (0.62 + Math.Min(level, 3) * 0.06));
                // Position lights at the ends of its legs, in its side's color in battle.
                y.Lamp(0, cy - r * 1.12, M.Light, true);
                y.Lamp(r * 0.95, cy + r * 0.55, M.Light, true);
                if (level >= 3) foreach (var s in new[] { -1.0, 1.0 }) k.Mount(r * 0.55, cy + s * r * 0.3, 3);
                if (level >= 4)
                {
                    k.Mount(0, cy - r * 1.1, 4);
                    k.Mount(0, cy + r * 1.1, 4);
                    k.Mount(r * 1.06, cy, 4);
                }
                break;
            case BuildableType.Mine:
                // A drilling rig clamped on its rock: three legs, hoppers, a lit head where the drill
                // turns; longer legs and a second pair of hoppers at level 2, a flak gun on its
                // fore leg at level 3, where it gets one.
                var reach = r * (0.95 + (level - 1) * 0.06);
                foreach (var a in new[] { -Math.PI / 2, Math.PI / 6 })
                    h.Spar(Math.Abs(Math.Cos(a)) * r * 0.25, cy + Math.Sin(a) * r * 0.25, Math.Abs(Math.Cos(a)) * reach, cy + Math.Sin(a) * reach, level >= 2 ? 4 : 3);
                foreach (var a in level >= 3 ? [Math.PI / 6] : new[] { -Math.PI / 2, Math.PI / 6 })
                    c.Raise(c.Oval(Math.Abs(Math.Cos(a)) * reach, cy + Math.Sin(a) * reach, 2 + level * 0.5, 2 + level * 0.5), M.Plate, 6, 1);
                h.Module(r * 0.42, cy + r * 0.38, r * 0.2, r * 0.16);
                if (level >= 2)
                {
                    // Chutes from the well up to the second hoppers.
                    c.Raise(c.Line(r * 0.3, cy - r * 0.2, r * 0.6, cy - r * 0.45, 2), M.Plate, 5, 1);
                    h.Module(r * 0.66, cy - r * 0.5, r * 0.22, r * 0.18);
                    y.Lamp(r * 0.66, cy - r * 0.32, M.Accent, true);
                }
                c.Raise(c.Oval(0, cy, r * (0.42 + (level - 1) * 0.04), r * (0.42 + (level - 1) * 0.04)), M.Plate, 7, 1.5f);
                c.Carve(c.Oval(0, cy, r * 0.3, r * 0.3), 2f);
                y.Lamp(r * 0.42, cy + r * 0.38, M.Accent, true);
                if (level >= 3)
                {
                    // The flak gun in place of the fore leg's clamp: its housing, two barrels, lit at their muzzles.
                    var gy = cy - reach + 2;
                    h.Housing(gy, 4.5);
                    foreach (var dx in new[] { 1.0, 2.5 }) c.Raise(c.Rect(dx - 0.5, gy - 6, dx + 0.5, gy - 1), M.Plate, 9, 1);
                    c.Glow(c.Rect(0.5, gy - 6, 3, gy - 5), M.Accent, 1);
                }
                break;
            case BuildableType.Outpost:
                // A port on a long keel: berths down both sides of it, a pair more at level 2, a radar
                // turning on its bow (BuildingRig); great solar wings abeam at level 3.
                h.Spar(0, cy - r * 1.05, 0, cy + r * 1.05, 5);
                foreach (var t in level >= 2 ? new[] { -0.52, 0.55, 0.95 } : [0.72])
                {
                    h.Spar(0, cy + r * t, r * 0.55, cy + r * t, 3);
                    h.Module(r * 0.6, cy + r * t, r * 0.2, r * 0.13);
                    y.Lamp(r * 0.76, cy + r * t, M.Accent, true);
                }
                if (level >= 3)
                {
                    h.Spar(0, cy, r * 1.1, cy, 3);
                    h.Panel(r * 0.88, cy, r * 0.3, r * 0.24);
                }
                h.Hub(cy, r * 0.46);
                h.Module(0, cy - r * 0.86, r * 0.17, r * 0.17);
                h.Module(0, cy + r * 1.02, r * 0.24, r * 0.12);
                break;
            case BuildableType.RepairDock:
                // A cradle: two arms round an open berth, mending arms lit green, a crane across;
                // at level 2 wider, three mending arms a side and a second crane.
                var arm = level >= 2 ? r * 0.98 : r * 0.8;
                h.Spar(arm, cy - r * 0.85, arm, cy + r * 0.7, 8);
                h.Spar(arm, cy + r * 0.75, 0, cy + r * 0.75, 8);
                foreach (var t0 in level >= 2 ? new[] { -0.38, -0.05, 0.28 } : [-0.3, 0.25])
                {
                    c.Raise(c.Line(arm - r * 0.08, cy + r * t0, r * 0.38, cy + r * (t0 + 0.12), 2), M.Plate, 6, 1);
                    c.Glow(c.Rect(r * 0.36 - 0.5, cy + r * (t0 + 0.12), r * 0.36 + 0.5, cy + r * (t0 + 0.12) + 1), M.Light, 2);
                    y.Lamp(r * 0.36, cy + r * (t0 + 0.12), M.Light, true);
                }
                h.Module(arm, cy - r * 0.85, r * 0.2, r * 0.18);
                h.Module(0, cy + r * 0.82, r * (level >= 2 ? 0.42 : 0.3), r * 0.18);
                // Its crane runs along the arms (BuildingRig).
                if (level >= 2)
                {
                    c.Raise(c.Rect(-arm, cy + r * 0.48, arm, cy + r * 0.58), M.Trim, 7, 1);
                    h.Module(arm, cy + r * 0.12, r * 0.14, r * 0.2);
                    y.Lamp(0, cy + r * 0.53, M.Accent, false);
                }
                break;
            case BuildableType.IonCannon:
                // A heavy foundation braced crosswise, four capacitors humming at the ends of its
                // braces; at level 2 each in a glowing coil, and banks along its flanks feeding them.
                foreach (var s in new[] { -1.0, 1.0 }) h.Spar(0, cy, r * 0.72, cy + s * r * 0.72, 5);
                if (level >= 2)
                {
                    c.Raise(c.Rect(r * 0.84, cy - r * 0.62, r * 1.06, cy + r * 0.62), M.Plate, 5, 1.2f);
                    for (var t = -0.5; t <= 0.51; t += 0.25) c.Carve(c.Rect(r * 0.84, cy + r * t - 0.5, r * 1.06, cy + r * t + 0.5), 1f);
                    c.Glow(c.Rect(r * 0.95 - 0.5, cy - r * 0.55, r * 0.95 + 0.5, cy + r * 0.55), M.Glass, 1);
                }
                foreach (var s in new[] { -1.0, 1.0 })
                {
                    var cap = level >= 2 ? r * 0.29 : r * 0.24;
                    c.Raise(c.Oval(r * 0.72, cy + s * r * 0.72, cap, cap), M.Plate, 6, 1.5f);
                    if (level >= 2) c.Glow(Canvas.Minus(c.Oval(r * 0.72, cy + s * r * 0.72, cap - 0.6, cap - 0.6), c.Oval(r * 0.72, cy + s * r * 0.72, cap - 1.8, cap - 1.8)), M.Glass, 1);
                    c.Glow(c.Oval(r * 0.72, cy + s * r * 0.72, r * 0.11, r * 0.11), M.Glass, level >= 2 ? 2 : 1);
                    y.Lamp(r * 0.72, cy + s * r * 0.72, M.Glass, false);
                }
                h.Hub(cy, r * 0.58);
                foreach (var s in new[] { -1.0, 1.0 }) y.Lamp(r * 0.94, cy + s * r * 0.94, M.Light, true);
                break;
            case BuildableType.Wall:
                h.Spar(0, cy, r * 1.08, cy, 8);
                foreach (var s in new[] { -1.0, 1.0 }) h.Spar(r * 0.72, cy, r * 0.72, cy + s * r * 0.8, 5);
                h.Armor(c.Rect(-r * 0.62, cy - r * 0.92, r * 0.62, cy - r * 0.5));
                h.Armor(c.Rect(-r * 0.62, cy + r * 0.5, r * 0.62, cy + r * 0.92));
                h.Module(r * 0.86, cy, r * 0.3, r * (level >= 2 ? 0.92 : 0.7));
                if (level >= 2) foreach (var s in new[] { -1.0, 1.0 }) h.Module(r * 0.46, cy + s * r * 0.86, r * 0.2, r * 0.2);
                h.Hub(cy, r * 0.56);
                break;
            case BuildableType.Spire:
                foreach (var a in new[] { -Math.PI / 6, Math.PI / 6, Math.PI / 2 })
                    h.Spar(Math.Cos(a) * r * 0.3, cy + Math.Sin(a) * r * 0.3, Math.Cos(a) * r * 1.12, cy + Math.Sin(a) * r * 1.12, level >= 2 ? 8 : 6);
                if (level >= 2) h.Ring(cy, r * 0.86, 4);
                h.Hub(cy, r * 0.6);
                break;
            case BuildableType.Relay:
                foreach (var a in new[] { -Math.PI / 4, Math.PI / 4 })
                {
                    h.Spar(Math.Cos(a) * r * 0.3, cy + Math.Sin(a) * r * 0.3, Math.Cos(a) * r, cy + Math.Sin(a) * r, 4);
                    h.Module(Math.Cos(a) * r, cy + Math.Sin(a) * r, r * 0.2, r * 0.2);
                }
                h.Hub(cy, r * 0.6);
                c.Glow(c.Oval(0, cy, r * 0.3, r * 0.3), M.Glass, 1);
                c.Glow(c.Oval(0, cy, r * 0.14, r * 0.14), M.Light, 2);
                break;
            default:
                // The lab: a great glass dome in the middle of an accelerator's ring, which turns
                // round it (BuildingRig), a dish on a mast ahead; at level 2 two smaller domes
                // astern, at level 3 two more abeam and a great array.
                h.Spar(0, cy, 0, cy - r * 0.95, 4);
                h.Dish(0, cy - r * 1.02, r * (level >= 3 ? 0.3 : 0.22));
                if (level >= 2) h.Spar(0, cy, r * 0.62, cy + r * 0.98, 4);
                if (level >= 3) h.Spar(0, cy, r * 1.02, cy + r * 0.1, 4);
                h.Hub(cy, r * 0.56);
                void Dome(double dx, double dy, double rr)
                {
                    c.Raise(c.Oval(dx, dy, rr, rr), M.Plate, 8, 1.5f);
                    c.Glow(c.Oval(dx, dy, rr * 0.78, rr * 0.78), M.Glass, 1);
                    c.Glow(c.Oval(dx - rr * 0.22, dy - rr * 0.28, rr * 0.28, rr * 0.28), M.Glass, 2);
                }
                Dome(0, cy, r * 0.44);
                if (level >= 2) Dome(r * 0.62, cy + r * 0.98, r * 0.2);
                if (level >= 3) Dome(r * 1.04, cy + r * 0.1, r * 0.18);
                break;
        }
        return y.Paint();
    }

    /// <summary>
    /// What turns over a building: its gun, aimed where it shoots, or the mine's drill head,
    /// spinning; null for the buildings with neither.
    /// </summary>
    public static Built? BuildingGun(Faction f, BuildableType type, int level)
    {
        var gun = (type, level) switch
        {
            (BuildableType.Platform, 1) => GunShape.Laser,
            (BuildableType.Platform, 2) => GunShape.HeavyLaser,
            (BuildableType.Platform, _) => GunShape.Ray,
            (BuildableType.Outpost, 1) => GunShape.Flak,
            (BuildableType.Outpost, 2) => GunShape.Laser,
            (BuildableType.Outpost, _) => GunShape.HeavyLaser,
            (BuildableType.IonCannon, _) => GunShape.Ion,
            (BuildableType.Spire, _) => GunShape.Ray,
            (BuildableType.Mine, _) => (GunShape?)null,
            _ => (GunShape?)null,
        };
        var r = P(Buildables.Defs[type].Radius);
        if (type == BuildableType.Mine)
        {
            // The drill head: a toothed wheel round a hub, lit at its middle; bigger and with more teeth at each level.
            var rr = r * (0.4 + (level - 1) * 0.05);
            var y = new Yard((int)Math.Ceiling(rr * 1.05) + 1, (int)Math.Ceiling(rr * 1.05) + 1, f, 900 + level);
            var (c, cy) = (y.C, y.Cy);
            c.Raise(c.Oval(0, cy, rr * 0.8, rr * 0.8), M.Plate, 6, 1.5f);
            for (var a = 0.0; a < Math.Tau; a += Math.Tau / (4 + 2 * level))
            {
                if (Math.Cos(a) < -1e-6) continue;
                c.Raise(c.Line(Math.Cos(a) * rr * 0.5, cy + Math.Sin(a) * rr * 0.5, Math.Cos(a + 0.4) * rr, cy + Math.Sin(a + 0.4) * rr, 2), M.Trim, 8, 1);
            }
            c.Glow(c.Oval(0, cy, rr * 0.3, rr * 0.3), M.Accent, 2);
            return y.Paint();
        }
        if (gun is not GunShape g) return null;
        // The ion cannon is all gun; an outpost's sits on its narrow hub.
        var size = type switch { BuildableType.IonCannon => r * 0.88, BuildableType.Spire => r * (0.6 + level * 0.06), BuildableType.Outpost => r * (0.3 + level * 0.04), _ => r * (0.45 + level * 0.06) };
        // The ion cannon's second level holds its projector farther out, in capacitor rings.
        var reach = type == BuildableType.IonCannon && level >= 2 ? 1.3 : 1;
        var yard = new Yard((int)Math.Ceiling(size * 1.1) + 1, (int)Math.Ceiling(size * (reach > 1 ? 2.8 : 2.2)) + 1, f, 950 + (int)type * 5 + level);
        if (type == BuildableType.Platform && level == 3) Twin(yard, yard.Cy, size);
        else Weapon(yard, g, yard.Cy, size, type == BuildableType.IonCannon || level >= 3, reach);
        if (type == BuildableType.Platform && level >= 4) yard.C.Dye(yard.C.Rect(-0.5, yard.Cy - size * 0.2, 0.5, yard.Cy + size * 0.5), M.Trim);
        return yard.Paint();
    }

    /// <summary>How a building's rig moves over it: it turns, or runs to and fro along the building.</summary>
    public enum RigMotion { Turn, Run }

    /// <summary>What each building's rig does: its motion, how fast, and how far it runs, in radii.</summary>
    public static (RigMotion Motion, double Pace, double Reach) RigOf(BuildableType type) => type switch
    {
        BuildableType.RepairDock => (RigMotion.Run, 0.35, 0.42),
        BuildableType.Outpost => (RigMotion.Turn, 0.9, 0),
        BuildableType.Relay => (RigMotion.Turn, 0.5, 0),
        _ => (RigMotion.Turn, 0.22, 0),
    };

    /// <summary>Where a building's rig sits along it, in radii from its middle, down the sprite.</summary>
    public static double RigAt(BuildableType type) => type switch { BuildableType.Outpost => -0.86, BuildableType.RepairDock => -0.12, _ => 0 };

    /// <summary>
    /// What moves over a building without aiming: the ring that turns round a laboratory's dome, an
    /// outpost's radar, the crane that runs along a dock's arms; null for the others.
    /// </summary>
    public static Built? BuildingRig(Faction f, BuildableType type, int level)
    {
        var r = P(Buildables.Defs[type].Radius);
        var half = (int)Math.Ceiling(r * 1.05) + 2;
        var y = new Yard(half, half, f, 1300 + (int)type * 5 + level);
        var (c, h, cy) = (y.C, y.H, y.Cy);
        switch (type)
        {
            case BuildableType.Lab:
                // The ring, thin, and its magnets: four, six at the last level, lit in turn.
                h.Ring(cy, r * 0.8, 3);
                var magnets = level >= 3 ? 6 : 4;
                for (var i = 0; i < magnets; i++)
                {
                    var a = -Math.PI / 2 + i * Math.Tau / magnets;
                    if (Math.Cos(a) < -1e-6) continue;
                    var (x, yy) = (Math.Cos(a) * r * 0.8, cy + Math.Sin(a) * r * 0.8);
                    c.Raise(c.Oval(x, yy, 2.6, 2.6), M.Plate, 9, 1.2f);
                    c.Glow(c.Oval(x, yy, 1, 1), M.Glass, 2);
                }
                return y.Paint();
            case BuildableType.Relay:
                h.Ring(cy, r * 0.76, 3);
                foreach (var yy in new[] { cy - r * 0.76, cy + r * 0.76 })
                {
                    c.Raise(c.Oval(0, yy, 3, 3), M.Trim, 10, 1.2f);
                    c.Glow(c.Oval(0, yy, 1.4, 1.4), M.Light, 2);
                }
                return y.Paint();
            case BuildableType.Outpost:
                // A radar: a long curved reflector on its mast, its feed held out ahead.
                var wide = r * (0.3 + level * 0.04);
                c.Raise(c.Rect(-wide, cy - 0.5, wide, cy + 1.5), M.Plate, 9, 1);
                c.Raise(c.Rect(wide - 1, cy - 1.5, wide + 1, cy + 0.5), M.Trim, 10, 1);
                c.Raise(c.Line(0, cy, 0, cy - r * 0.2, 1), M.Trim, 10, 1);
                c.Glow(c.Rect(-0.5, cy - r * 0.2 - 1, 0.5, cy - r * 0.2), M.Light, 2);
                return y.Paint();
            case BuildableType.RepairDock:
                // The crane: a girder across the berth, a carriage at either end, its trolley in the middle.
                var arm = level >= 2 ? r * 0.98 : r * 0.8;
                c.Raise(c.Rect(-arm, cy - 1.5, arm, cy + 1.5), M.Trim, 9, 1);
                for (var dx = 2.0; dx < arm - 2; dx += 4) c.Carve(c.Rect(dx, cy - 0.5, dx + 2, cy + 0.5), 1.5f);
                c.Raise(c.Rect(arm - 2, cy - 3, arm + 2, cy + 3), M.Plate, 10, 1);
                c.Raise(c.Rect(-2.5, cy - 2.5, 2.5, cy + 2.5), M.Plate, 11, 1);
                c.Glow(c.Rect(-0.5, cy - 0.5, 0.5, cy + 0.5), M.Accent, 2);
                return y.Paint();
            default: return null;
        }
    }

    /// <summary>The third platform's guns: two heavy barrels side by side in one cradle, banded, pointing up from (0, cy), `r` round.</summary>
    static void Twin(Yard y, double cy, double r)
    {
        var (c, h) = (y.C, y.H);
        h.Housing(cy, r * 0.85);
        c.Raise(c.Rect(-r * 0.75, cy - r * 0.6, r * 0.75, cy - r * 0.15), M.Plate, 8, 1);
        var dx = r * 0.42;
        c.Raise(c.Rect(dx - 1.5, cy - r * 2.25, dx + 1.5, cy - r * 0.3), M.Plate, 9, 1);
        for (var t = r * 0.85; t < r * 1.9; t += 4) c.Raise(c.Rect(dx - 2.5, cy - t - 1, dx + 2.5, cy - t), M.Trim, 10, 0.8f);
        c.Raise(c.Rect(dx - 2.5, cy - r * 2.3, dx + 2.5, cy - r * 2.3 + 2), M.Trim, 10, 0.8f);
        c.Carve(c.Rect(dx - 0.5, cy - r * 2.3, dx + 0.5, cy - r * 2.3 + 1), 1.5f);
        c.Glow(c.Rect(dx - 1.5, cy - r * 2.3, dx + 1.5, cy - r * 2.3 + 1), M.Light, 1);
    }
}
