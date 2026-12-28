using Godot;
using SandboxShip.Sim.Data;

namespace SandboxShip.Render;

public static partial class ShipForge
{
    static (Color[] Hull, Color[] Trim, Color[] Plate, Color[] Accent, Color[] Light, Color[] Glass) NewcomerRamps(Faction f)
    {
        static Color[] R(params uint[] rgb) => [.. rgb.Select(c => Color.Color8((byte)(c >> 16), (byte)(c >> 8), (byte)c))];
        return f switch
        {
            Faction.Orghast => (R(0x1d1a16, 0x332f28, 0x524c41, 0x787061, 0xa39a87), R(0x3b382f, 0x635e51, 0x918b7a, 0xbdb8a8, 0xe4e0d3), R(0x15130f, 0x25221c, 0x3b372e, 0x575145, 0x7d7564), R(0xa8752a, 0xffc866, 0xffeec4), R(0xd69a40, 0xffdc94, 0xffffff), R(0x4a3a1e, 0x8c6a30, 0xf0c878)),
            Faction.Vahri => (R(0x101518, 0x1c2529, 0x2e3b40, 0x485a60, 0x6d838a), R(0x07302f, 0x0a504e, 0x0e7a76, 0x18a8a2, 0x4cd8d0), R(0x17110d, 0x2b2019, 0x443429, 0x64503f, 0x8a725c), R(0x127d78, 0x35e6da, 0xd0fffa), R(0x22b0a8, 0x7cfff4, 0xffffff), R(0x0f3338, 0x1f6970, 0x68c8cc)),
            Faction.Aelith => (R(0x331b3a, 0x573360, 0x855488, 0xb67fb2, 0xe6b8de), R(0x5a1238, 0x92205a, 0xcc3c82, 0xf06aae, 0xffb0d6), R(0x1f1029, 0x381f48, 0x563568, 0x7a508c, 0xa67ab6), R(0xc23a8c, 0xff86cc, 0xffe4f6), R(0xe070b4, 0xffc0ea, 0xffffff), R(0x6a3a8a, 0xb074d8, 0xe8c4ff)),
            Faction.Xyrr => (R(0x1b160b, 0x322a13, 0x524620, 0x7a6b30, 0xa89850), R(0x343a08, 0x5c660c, 0x8e9c14, 0xbccc26, 0xe2f064), R(0x150f0a, 0x291e14, 0x433222, 0x624c35, 0x88704f), R(0x7c9410, 0xcdf03a, 0xf4ffc0), R(0x9cc020, 0xe2ff6a, 0xffffff), R(0x1f3340, 0x3c6478, 0x86b4c4)),
            _ => (R(0x15141b, 0x272530, 0x3f3c4b, 0x605c70, 0x8c889e), R(0x22123f, 0x3a2070, 0x5a36a6, 0x8054d6, 0xb08cf8), R(0x0e0e14, 0x1a1a23, 0x2b2b38, 0x434355, 0x646479), R(0x6a40c0, 0xb484ff, 0xeadcff), R(0x8c5ce8, 0xd0b0ff, 0xffffff), R(0x2c1f58, 0x5a40a8, 0xa88cf0)),
        };
    }

    static Dictionary<M, Color[]> NewcomerColors(Faction f)
    {
        var (hull, trim, plate, accent, light, glass) = NewcomerRamps(f);
        return new()
        {
            [M.Hull] = hull, [M.Trim] = trim, [M.Plate] = plate, [M.Accent] = accent, [M.Light] = light,
            [M.Glass] = glass, [M.Engine] = light, [M.Core] = accent,
        };
    }

    static (double Dx, double Y)[] Polygon(double dx, double y, double r, int sides, double turn = 0) =>
        [.. Enumerable.Range(0, sides).Select(i => (dx + Math.Sin(turn + i * Math.Tau / sides) * r, y - Math.Cos(turn + i * Math.Tau / sides) * r))];

    static Canvas Interceptor(Faction f)
    {
        var c = new Canvas(37, 33);
        var k = KitOf(f, c);
        k.Wing(4, 14, 17, 11);
        foreach (var dx in new[] { 8.0, 12.0 })
        {
            c.Raise(c.Rect(dx - 1.5, dx, dx + 1.5, 24), M.Plate, 5, 1);
            c.Glow(c.Rect(dx - 0.5, dx, dx + 0.5, dx + 1), M.Accent, 2);
        }
        k.Spine(0, 30, 4.5);
        c.Glow(c.Oval(0, 9, 1.5, 2.5), M.Glass, 1);
        k.Engines(31, 3);
        return c;
    }

    static Canvas Brood(Faction f)
    {
        var c = new Canvas(67, 67);
        var k = KitOf(f, c);
        k.Wing(12, 38, 31, 16);
        k.Pod(20, 14, 56, 6);
        k.Spine(1, 64, 13);
        k.Bays(20, 26, 3, 6, 7);
        k.Mount(0, 12, 3.5);
        k.Engines(64, 6);
        return c;
    }

    sealed class NewcomerKit(Faction f, Canvas c) : Kit(c)
    {
        bool[] Socket(double dx, double y, double r) => f switch
        {
            Faction.Orghast => C.Rect(dx - r * 0.92, y - r * 0.92, dx + r * 0.92, y + r * 0.92),
            Faction.Vahri => C.Pair(Polygon(dx, y, r * 1.12, 5)),
            Faction.Aelith => C.Pair(Polygon(dx, y, r * 1.1, 6)),
            Faction.Mekhane => C.Pair(Polygon(dx, y, r * 1.08, 8, Math.PI / 8)),
            _ => C.Oval(dx, y, r, r),
        };

        public override void Mount(double dx, double y, double r)
        {
            C.Raise(Socket(dx, y, r), M.Trim, 6, 1.5f);
            C.Carve(C.Oval(dx, y, r * 0.7, r * 0.7), 1.2f);
            C.Glow(C.Oval(dx, y, r * 0.45, r * 0.45), M.Accent, 1);
            C.Glow(C.Oval(dx - r * 0.12, y - r * 0.15, r * 0.15, r * 0.15), M.Light, 2);
        }

        public override void Base(HardpointRole role, double dx, double y, double r)
        {
            var shape = Socket(dx, y, r);
            C.Raise(shape, M.Plate, 6, 1.5f);
            C.Dye(Canvas.Minus(shape, Socket(dx, y, r - 1)), M.Trim);
            C.Carve(C.Oval(dx, y, r * 0.65, r * 0.65), 1.6f);
            if (role == HardpointRole.Shield) C.Glow(C.Oval(dx, y, r * 0.35, r * 0.35), M.Accent, 1);
            if (role == HardpointRole.Hangar) C.Glow(C.Line(dx - r * 0.5, y + r * 0.45, dx + r * 0.5, y + r * 0.45), M.Light, 1);
        }

        public override void Etch(bool[] shape, double top, double half)
        {
            C.Inset(shape, 2.2f, 1f);
            C.Dye(C.Front(shape), M.Trim);
        }

        public override void Spine(double top, double bottom, double half)
        {
            var len = bottom - top;
            var hull = C.Body((half * 0.2, top), (half * 0.8, top + len * 0.2), (half, top + len * 0.5), (half * 0.7, bottom));
            C.Raise(hull, M.Hull, 4);
            Etch(hull, top, half);
            C.Glow(C.Rect(-0.5, top + len * 0.2, 0.5, bottom - len * 0.15), M.Accent, 1);
        }

        public override void Pod(double dx, double top, double bottom, double half)
        {
            var len = bottom - top;
            var pod = C.Pair((dx, top), (dx + half, top + len * 0.25), (dx + half, bottom), (dx - half, bottom), (dx - half, top + len * 0.25));
            C.Raise(pod, M.Hull, 4);
            Etch(pod, top, half);
        }

        public override void Wing(double root, double y, double span, double depth)
        {
            var wing = C.Pair((root, y), (span, y + depth * 0.3), (span, y + depth * 0.8), (root, y + depth));
            C.Raise(wing, M.Hull, 3, 2);
            Etch(wing, y, span);
        }

        public override void Jaw(double dx, double top, double bottom, double half)
        {
            var jaw = C.Pair((dx, top), (dx + half, top + (bottom - top) * 0.4), (dx + half, bottom), (dx - half, bottom));
            C.Raise(jaw, M.Hull, 4);
            Etch(jaw, top, half);
        }
    }

    abstract class NewcomerHand(Yard y) : Hand(y)
    {
        protected void Edge(bool[] shape, M m = M.Trim, float lift = 0.8f, int depth = 1)
        {
            var d = C.Distance(shape);
            var band = new bool[shape.Length];
            for (var i = 0; i < band.Length; i++) band[i] = shape[i] && d[i] <= depth + 0.01f;
            C.Dye(band, m);
            C.Lift(band, lift);
        }

        protected bool[] Shape(double cy, double r, int sides, double turn = 0) => C.Pair(Polygon(0, cy, r, sides, turn));

        protected static IEnumerable<(double C, double S, double A)> Turns(int count, double start = 0)
        {
            for (var i = 0; i < count; i++)
            {
                var a = start + i * Math.Tau / count;
                if (Math.Cos(a) >= -1e-6) yield return (Math.Cos(a), Math.Sin(a), a);
            }
        }

        public override void Core(double cy, double r) => Y.K.Mount(0, cy, r);
    }

    sealed class OrghastHand(Yard y) : NewcomerHand(y)
    {
        void Courses(bool[] shape, double step = 6)
        {
            var odd = false;
            for (var yy = Y.Cy - Math.Ceiling(Y.Cy / step) * step; yy < C.H; yy += step, odd = !odd)
            {
                C.CarveLine(shape, 0, yy, C.Cx, yy, 1.2f);
                for (var dx = odd ? step * 0.7 : 0; dx < C.Cx; dx += step * 1.4) C.CarveLine(shape, dx, yy, dx, yy + step - 1, 1.1f);
            }
        }

        void Slab(bool[] shape, M m, float z)
        {
            C.Raise(shape, m, z, 1.2f);
            Courses(shape);
            Edge(shape, m, 0.9f);
        }

        bool[] Square(double cy, double r) => C.Rect(-r, cy - r, r, cy + r);

        bool[] Cross(double cy, double r) => Canvas.Or(C.Rect(-r, cy - r * 0.62, r, cy + r * 0.62), C.Rect(-r * 0.62, cy - r, r * 0.62, cy + r));

        void Glyph(double dx, double y, double k)
        {
            C.Glow(C.Rect(dx - k, y - k, dx + k, y - k + 1), M.Accent, 1);
            C.Glow(C.Rect(dx - k, y + k - 1, dx + k, y + k), M.Accent, 1);
            C.Glow(C.Rect(dx - 0.5, y - k, dx + 0.5, y + k), M.Accent, 2);
        }

        public override void Hub(double cy, double r)
        {
            Slab(Cross(cy, r), M.Hull, 3);
            Slab(Square(cy, r * 0.7), M.Hull, 5);
            Slab(Square(cy, r * 0.5), M.Hull, 7);
            Slab(Square(cy, r * 0.33), M.Trim, 9);
            foreach (var s in new[] { -1, 1 })
            {
                for (var i = 0; i < 5; i++) C.Carve(C.Rect(-r * 0.12, cy + s * r * (0.5 + i * 0.1) - 0.5, r * 0.12, cy + s * r * (0.5 + i * 0.1) + 0.5), 1.4f);
                Slab(C.Rect(r * 0.68, cy + s * r * 0.45 - r * 0.14, r * 0.96, cy + s * r * 0.45 + r * 0.14), M.Trim, 8);
                if (r > 16) Glyph(r * 0.6, cy + s * r * 0.24, r * 0.06);
                Y.Lamp(r * 0.82, cy + s * r * 0.45, M.Light);
                Y.Lamp(r * 0.42, cy + s * r * 0.85, M.Light);
            }
        }

        public override void Ring(double cy, double r, double w)
        {
            var (o, i) = (r + w / 2, r - w / 2);
            var cut = o * 0.3;
            var outer = C.Body((o - cut, cy - o), (o - cut, cy - o + cut * 0.5), (o - cut * 0.5, cy - o + cut * 0.5), (o - cut * 0.5, cy - o + cut), (o, cy - o + cut), (o, cy + o - cut), (o - cut * 0.5, cy + o - cut), (o - cut * 0.5, cy + o - cut * 0.5), (o - cut, cy + o - cut * 0.5), (o - cut, cy + o));
            var ci = i * 0.3;
            var inner = C.Body((i - ci, cy - i), (i - ci, cy - i + ci * 0.5), (i - ci * 0.5, cy - i + ci * 0.5), (i - ci * 0.5, cy - i + ci), (i, cy - i + ci), (i, cy + i - ci), (i - ci * 0.5, cy + i - ci), (i - ci * 0.5, cy + i - ci * 0.5), (i - ci, cy + i - ci * 0.5), (i - ci, cy + i));
            Slab(Canvas.Minus(outer, inner), M.Hull, 4);
            foreach (var s in new[] { -1.0, 1.0 })
            {
                Y.Lamp(r, cy + s * r * 0.4, M.Accent);
                Y.Lamp(r * 0.4, cy + s * r, M.Accent);
            }
        }

        public override void Spar(double dx0, double y0, double dx1, double y1, double w)
        {
            var bar = C.Line(dx0, y0, dx1, y1, w * 1.15);
            C.Raise(bar, M.Hull, 3, 1.2f);
            var len = Math.Max(1, Math.Sqrt((dx1 - dx0) * (dx1 - dx0) + (y1 - y0) * (y1 - y0)));
            var (nx, ny) = (-(y1 - y0) / len * w, (dx1 - dx0) / len * w);
            for (var t = 0.0; t < len; t += 5)
            {
                var (x, yy) = (dx0 + (dx1 - dx0) * t / len, y0 + (y1 - y0) * t / len);
                C.CarveLine(bar, x - nx / 2, yy - ny / 2, x + nx / 2, yy + ny / 2, 1.2f);
            }
        }

        public override void Module(double dx, double y, double hw, double hh)
        {
            Slab(C.Rect(dx - hw, y - hh, dx + hw, y + hh), M.Hull, 4);
            Slab(C.Rect(dx - hw * 0.62, y - hh * 0.62, dx + hw * 0.62, y + hh * 0.62), M.Trim, 6);
            if (hw > 9)
                foreach (var sx in new[] { -1, 1 })
                    foreach (var sy in new[] { -1, 1 })
                        Slab(C.Rect(dx + sx * (hw - 1.5) - 2, y + sy * (hh - 1.5) - 2, dx + sx * (hw - 1.5) + 2, y + sy * (hh - 1.5) + 2), M.Trim, 8);
            Y.Lamp(dx, y, M.Accent);
        }

        public override void Housing(double cy, double r)
        {
            Slab(Square(cy, r * 0.92), M.Hull, 6);
            C.Raise(C.Rect(-r * 0.55, cy - r * 0.2, r * 0.55, cy + r * 0.7), M.Trim, 8, 1);
            C.Glow(C.Rect(-r * 0.3, cy + r * 0.2, r * 0.3, cy + r * 0.2 + 1), M.Accent, 1);
        }

        public override void Merlon(double cy, double a, double r0, double len, double half)
        {
            var (c, s) = (Math.Cos(a), Math.Sin(a));
            var k = r0 / Math.Max(Math.Abs(c), Math.Abs(s)) * 0.86;
            var (x, yy) = (c * k, cy + s * k);
            Slab(C.Rect(x - half - 0.5, yy - half - 0.5, x + half + 0.5, yy + half + 0.5), M.Trim, 8);
            Y.Lamp(x, yy, M.Light);
        }

        public override void Armor(bool[] shape) => Slab(shape, M.Hull, 5);
    }

    sealed class VahriHand(Yard y) : NewcomerHand(y)
    {
        bool[] Saw(double cy, double r0, double r1, int teeth, double lean)
        {
            var points = new List<(double, double)>();
            for (var i = 0; i < teeth; i++)
            {
                var a = -Math.PI / 2 + i * Math.Tau / teeth;
                points.Add((Math.Cos(a) * r0, cy + Math.Sin(a) * r0));
                points.Add((Math.Cos(a + lean) * r1, cy + Math.Sin(a + lean) * r1));
            }
            return C.Pair([.. points]);
        }

        void Patches(bool[] shape, double cy, double r)
        {
            for (var i = 0; i < r * 0.35; i++)
            {
                var (x, yy) = (Y.Rand.NextDouble() * r, cy + (Y.Rand.NextDouble() * 2 - 1) * r);
                var (w, h) = (2 + Y.Rand.NextDouble() * r * 0.14, 2 + Y.Rand.NextDouble() * r * 0.12);
                var patch = Canvas.And(shape, C.Rect(x, yy, x + w, yy + h));
                C.Lift(patch, 0.9f);
                if (i % 3 == 0) C.Dye(patch, M.Plate);
            }
        }

        void Chevrons(bool[] shape, double cy, double r)
        {
            foreach (var t in new[] { 0.62, 0.74, 0.86 })
                C.Dye(Canvas.And(shape, C.Pair((0, cy - r * t), (r * 0.5, cy - r * (t - 0.24)), (r * 0.5, cy - r * (t - 0.3)), (0, cy - r * (t - 0.06)))), M.Trim);
        }

        public override void Hub(double cy, double r)
        {
            foreach (var (c, s, a) in Turns(6, Math.PI / 6))
            {
                var fin = Blade(cy, a, r * 0.6, r * 1.16, r * 0.17, 0.4);
                C.Raise(fin, M.Hull, 3, 1.5f);
                C.Dye(Blade(cy, a, r * 0.94, r * 1.16, r * 0.1, 0.4), M.Trim);
            }
            var hull = Shape(cy, r * 0.96, 7);
            C.Raise(hull, M.Hull, 4, 2);
            C.Inset(hull, 2.2f);
            Patches(hull, cy, r);
            Chevrons(hull, cy, r);
            foreach (var (c, s, _) in Turns(6)) C.Raise(C.Line(c * r * 0.4, cy + s * r * 0.4, c * r * 0.82, cy + s * r * 0.82, Math.Max(1, r * 0.05)), M.Plate, 6, 1);
            var deck = Shape(cy, r * 0.52, 5, Math.PI);
            C.Raise(deck, M.Plate, 7, 1.5f);
            Edge(deck);
            Y.LampRing(cy, r * 0.74, Math.Clamp((int)(r / 7), 4, 8), Math.PI / 8, M.Light, true);
        }

        public override void Ring(double cy, double r, double w)
        {
            var ring = Annulus(C, cy, r, w * 0.7);
            C.Raise(ring, M.Plate, 3, 1.2f);
            foreach (var (c, s, a) in Turns(12, Math.PI / 12))
            {
                var plate = Canvas.And(Annulus(C, cy, r, w), C.Pair((Math.Cos(a - 0.2) * r * 0.7, cy + Math.Sin(a - 0.2) * r * 0.7), (Math.Cos(a - 0.2) * r * 1.5, cy + Math.Sin(a - 0.2) * r * 1.5), (Math.Cos(a + 0.17) * r * 1.5, cy + Math.Sin(a + 0.17) * r * 1.5), (Math.Cos(a + 0.17) * r * 0.7, cy + Math.Sin(a + 0.17) * r * 0.7)));
                C.Raise(plate, M.Hull, 5, 1.2f);
                var spike = Blade(cy, a, r + w / 2 - 1, r + w / 2 + w * 0.35, w * 0.22, 0.4);
                C.Raise(spike, M.Trim, 5, 1);
            }
            Y.LampRing(cy, r, 8, Math.PI / 8, M.Accent, true);
        }

        public override void Spar(double dx0, double y0, double dx1, double y1, double w)
        {
            var len = Math.Max(1, Math.Sqrt((dx1 - dx0) * (dx1 - dx0) + (y1 - y0) * (y1 - y0)));
            var (ux, uy) = ((dx1 - dx0) / len, (y1 - y0) / len);
            foreach (var k in new[] { -0.36, 0.36 }) C.Raise(C.Line(dx0 - uy * w * k, y0 + ux * w * k, dx1 - uy * w * k, y1 + ux * w * k, Math.Max(1, w * 0.26)), M.Hull, 4, 1);
            for (var t = 1.0; t < len; t += Math.Max(3, w * 0.8))
            {
                var (x, yy) = (dx0 + ux * t, y0 + uy * t);
                C.Raise(C.Line(x + uy * w * 0.45, yy - ux * w * 0.45, x - uy * w * 0.45, yy + ux * w * 0.45, 1), M.Plate, 5, 1);
            }
        }

        public override void Module(double dx, double y, double hw, double hh)
        {
            var hull = C.Pair((dx - hw * 0.3, y - hh), (dx + hw, y - hh * 0.6), (dx + hw * 0.8, y + hh * 0.7), (dx + hw * 0.2, y + hh), (dx - hw, y + hh * 0.7), (dx - hw * 0.9, y - hh * 0.5));
            C.Raise(hull, M.Hull, 5, 1.5f);
            C.Inset(hull, 2f);
            for (var k = -0.5; k < 0.7; k += 0.42) C.Dye(Canvas.And(hull, C.Pair((dx - hw, y + hh * (k + 0.2)), (dx + hw, y + hh * (k - 0.2)), (dx + hw, y + hh * (k - 0.04)), (dx - hw, y + hh * (k + 0.36)))), M.Trim);
            C.Raise(C.Rect(dx - hw * 0.4, y - hh * 0.35, dx + hw * 0.4, y + hh * 0.35), M.Plate, 7, 1);
            Y.Lamp(dx, y, M.Light, true);
        }

        public override void Housing(double cy, double r)
        {
            var hull = C.Body((r * 0.35, cy - r), (r * 1.02, cy + r * 0.35), (r * 0.6, cy + r * 0.95), (0.5, cy + r * 0.6));
            C.Raise(hull, M.Hull, 6, 1.5f);
            C.Inset(hull, 1.5f, 0.8f);
            C.Dye(C.Pair((r * 0.6, cy - r * 0.35), (r * 1.02, cy + r * 0.35), (r * 0.7, cy + r * 0.4)), M.Trim);
            C.Glow(C.Rect(-r * 0.25, cy + r * 0.1, r * 0.25, cy + r * 0.1 + 1), M.Accent, 2);
        }

        public override void Merlon(double cy, double a, double r0, double len, double half)
        {
            var spike = Blade(cy, a, r0 - 4, r0 + len + 4, half * 0.8, 0.4);
            C.Raise(spike, M.Hull, 6, 1.2f);
            C.Dye(Blade(cy, a, r0 + len * 0.4, r0 + len + 4, half * 0.6, 0.4), M.Trim);
            Y.Lamp(Math.Cos(a) * r0, cy + Math.Sin(a) * r0, M.Accent, true);
        }

        public override void Armor(bool[] shape)
        {
            C.Raise(shape, M.Hull, 5, 1.5f);
            Edge(shape, M.Plate);
            for (var dx = 0.0; dx < C.Cx; dx += 7) C.Dye(Canvas.And(shape, C.Pair((dx, 0), (dx + 2.5, 0), (dx + C.H * 0.4 + 2.5, C.H), (dx + C.H * 0.4, C.H))), M.Trim);
        }
    }

    sealed class AelithHand(Yard y) : NewcomerHand(y)
    {
        void Shard(double dx, double y, double a, double back, double reach, double half, float z, M m = M.Hull)
        {
            var (c, s) = (Math.Cos(a), Math.Sin(a));
            (double, double) At(double t, double n) => (dx + c * t - s * n, y + s * t + c * n);
            var stone = C.Pair(At(-back, 0), At(reach * 0.25, -half), At(reach * 0.72, -half * 0.8), At(reach, 0), At(reach * 0.72, half * 0.8), At(reach * 0.25, half));
            C.Raise(stone, m, z, (float)Math.Max(1.2, half * 0.9));
            C.Lift(C.Pair(At(-back, 0), At(reach * 0.25, -half), At(reach * 0.72, -half * 0.8), At(reach, 0)), 0.9f);
            var (p, q) = (At(reach * 0.2, 0), At(reach * 0.8, 0));
            if (half >= 2) C.Glow(C.Line(p.Item1, p.Item2, q.Item1, q.Item2, 1), M.Accent, 1);
        }

        public override void Hub(double cy, double r)
        {
            foreach (var (_, _, a) in Turns(12, Math.PI / 12)) Shard(0, cy, a, 0, r * 0.86, r * 0.15, 3, M.Plate);
            foreach (var (_, _, a) in Turns(8, -Math.PI / 2)) Shard(0, cy, a, 0, r * 1.06, r * 0.19, 4.5f);
            foreach (var (_, _, a) in Turns(8, -Math.PI / 2 + Math.PI / 8)) Shard(0, cy, a, 0, r * 0.66, r * 0.15, 6.5f, M.Trim);
            var gem = Shape(cy, r * 0.34, 8, Math.PI / 8);
            C.Raise(gem, M.Hull, 9, (float)Math.Max(2, r * 0.14));
            Y.LampRing(cy, r * 0.9, 8, 0, M.Light);
        }

        public override void Ring(double cy, double r, double w)
        {
            var n = Math.Clamp((int)(r / 3.2), 12, 28);
            var step = Math.Tau / n;
            foreach (var (c, s, a) in Turns(n, step / 2))
                Shard(Math.Cos(a - step * 0.55) * r, cy + Math.Sin(a - step * 0.55) * r, a + Math.PI / 2, 0, r * step * 1.15, w * (0.42 + 0.1 * Math.Sin(a * 5)), 4, Math.Sin(a * 3) > 0.6 ? M.Trim : M.Hull);
            Y.LampRing(cy, r, 8, Math.PI / 8, M.Light);
        }

        public override void Spar(double dx0, double y0, double dx1, double y1, double w)
        {
            var len = Math.Sqrt((dx1 - dx0) * (dx1 - dx0) + (y1 - y0) * (y1 - y0));
            var a = Math.Atan2(y1 - y0, dx1 - dx0);
            Shard(dx0, y0, a, 0, len * 1.02, w * 0.5, 3, M.Plate);
            Shard(dx0 + (dx1 - dx0) * 0.1, y0 + (y1 - y0) * 0.1, a, 0, len * 0.8, w * 0.32, 4.5f);
        }

        public override void Module(double dx, double y, double hw, double hh)
        {
            var r = Math.Max(hw, hh);
            foreach (var (a, k) in new[] { (-2.5, 0.9), (-0.65, 0.9), (0.65, 0.95), (2.5, 0.95) }) Shard(dx, y, a, 0, r * k, r * 0.26, 4, M.Plate);
            var gem = C.Pair((dx, y - hh * 1.1), (dx + hw * 0.7, y - hh * 0.35), (dx + hw * 0.7, y + hh * 0.35), (dx, y + hh * 1.1), (dx - hw * 0.7, y + hh * 0.35), (dx - hw * 0.7, y - hh * 0.35));
            C.Raise(gem, M.Hull, 6, (float)Math.Max(1.5, r * 0.4));
            C.Lift(C.Pair((dx, y - hh * 1.1), (dx - hw * 0.7, y - hh * 0.35), (dx, y)), 1f);
            Y.Lamp(dx, y, M.Light);
        }

        public override void Housing(double cy, double r)
        {
            var gem = C.Body((0.5, cy - r * 1.1), (r * 0.95, cy - r * 0.2), (r * 0.7, cy + r * 0.7), (0.5, cy + r * 1.05));
            C.Raise(gem, M.Hull, 6, (float)Math.Max(1.5, r * 0.5));
            C.Glow(C.Rect(-0.5, cy - r * 0.6, 0.5, cy + r * 0.6), M.Accent, 1);
        }

        public override void Core(double cy, double r)
        {
            C.Raise(Shape(cy, r * 1.15, 8, Math.PI / 8), M.Trim, 9, 1.5f);
            C.Glow(Shape(cy, r * 0.75, 4), M.Accent, 1);
            C.Glow(Shape(cy, r * 0.4, 4), M.Light, 2);
        }

        public override void Merlon(double cy, double a, double r0, double len, double half)
        {
            Shard(Math.Cos(a) * (r0 - 4), cy + Math.Sin(a) * (r0 - 4), a, 0, len + 9, half * 0.9, 6, M.Trim);
            Y.Lamp(Math.Cos(a) * (r0 + len * 0.5), cy + Math.Sin(a) * (r0 + len * 0.5), M.Light);
        }

        public override void Armor(bool[] shape)
        {
            C.Raise(shape, M.Hull, 5, 2.5f);
            Edge(shape);
        }

        public override void Dish(double dx, double y, double r)
        {
            for (var i = 0; i < 6; i++) Shard(dx, y, i * Math.PI / 3 + Math.PI / 6, 0, r * 1.05, r * 0.24, 5);
            Y.Lamp(dx, y, M.Light, true);
        }

        public override void Panel(double dx, double y, double hw, double hh)
        {
            for (var t = -0.75; t < 0.8; t += 0.5)
            {
                if (hw >= hh) Shard(dx + hw * t, y + hh, -Math.PI / 2, 0, hh * 2, hw * 0.22, 3, M.Plate);
                else Shard(dx - hw, y + hh * t, 0, 0, hw * 2, hh * 0.22, 3, M.Plate);
            }
        }
    }

    sealed class XyrrHand(Yard y) : NewcomerHand(y)
    {
        void Bands(bool[] shape, double cy, double r, double step)
        {
            for (var k = step; k < r; k += step)
                C.Carve(Canvas.And(shape, Annulus(C, cy, k, 1)), 1f);
        }

        void Cells(double dx, double y, double r, int rows)
        {
            for (var j = -rows; j <= rows; j++)
            {
                for (var i = 0; i <= rows; i++)
                {
                    var (x, yy) = (dx + (i + (Math.Abs(j) % 2) * 0.5) * r * 1.9, y + j * r * 1.65);
                    if (Math.Sqrt((x - dx) * (x - dx) + (yy - y) * (yy - y)) > rows * r * 1.8) continue;
                    C.Carve(C.Pair(Polygon(x, yy, r * 0.86, 6)), 2f);
                    C.Glow(C.Oval(x, yy, r * 0.5, r * 0.5), M.Accent, (i + j) % 3 == 0 ? 1 : 0);
                }
            }
        }

        void Leg(double x0, double y0, double x1, double y1, double w, double bend = 0.25)
        {
            var (mx, my) = ((x0 + x1) / 2 + (y1 - y0) * bend, (y0 + y1) / 2 - (x1 - x0) * bend);
            C.Raise(C.Stroke((x0, y0), (mx, my), (x1, y1), w, w * 0.5), M.Plate, 4, 1.5f);
        }

        public override void Hub(double cy, double r)
        {
            foreach (var (c, s, _) in Turns(8, Math.PI / 8)) Leg(c * r * 0.6, cy + s * r * 0.6, c * r * 1.14, cy + s * r * 1.14, Math.Max(2, r * 0.12));
            var shell = C.Oval(0, cy, r * 0.9, r * 0.9);
            foreach (var (c, s, _) in Turns(6)) shell = Canvas.Or(shell, C.Oval(c * r * 0.6, cy + s * r * 0.6, r * 0.38, r * 0.38));
            C.Raise(shell, M.Hull, 4, (float)Math.Max(2, r * 0.16));
            Bands(shell, cy, r, Math.Max(4, r * 0.13));
            foreach (var (c, s, _) in Turns(6))
            {
                var egg = C.Oval(c * r * 0.66, cy + s * r * 0.66, r * 0.19, r * 0.19);
                C.Raise(egg, M.Trim, 7, (float)Math.Max(1.5, r * 0.12));
                Y.Lamp(c * r * 0.66, cy + s * r * 0.66, M.Light, true);
            }
            var comb = C.Oval(0, cy, r * 0.44, r * 0.44);
            C.Raise(comb, M.Plate, 7, 2);
            Edge(comb);
            if (r > 14) Cells(0, cy, r * 0.08, 3);
        }

        public override void Ring(double cy, double r, double w)
        {
            var ring = Annulus(C, cy, r, w * 0.6);
            var n = Math.Clamp((int)(r / 3.5), 10, 26);
            foreach (var (c, s, a) in Turns(n, Math.PI / n)) ring = Canvas.Or(ring, C.Oval(c * r, cy + s * r, w * 0.5, w * 0.5));
            C.Raise(ring, M.Hull, 4, 2.5f);
            foreach (var (c, s, a) in Turns(n, 0)) C.CarveLine(ring, c * (r - w * 0.6), cy + s * (r - w * 0.6), c * (r + w * 0.6), cy + s * (r + w * 0.6), 1.3f);
            foreach (var (c, s, a) in Turns(n, Math.PI / n)) if ((int)(a * 10) % 3 == 0) C.Glow(C.Oval(c * r, cy + s * r, w * 0.18, w * 0.18), M.Accent, 1);
            Y.LampRing(cy, r, 8, Math.PI / 8, M.Light);
        }

        public override void Spar(double dx0, double y0, double dx1, double y1, double w)
        {
            var len = Math.Max(1, Math.Sqrt((dx1 - dx0) * (dx1 - dx0) + (y1 - y0) * (y1 - y0)));
            var step = Math.Max(3, w * 0.8);
            for (var t = 0.0; t <= len; t += step)
            {
                var (x, yy) = (dx0 + (dx1 - dx0) * t / len, y0 + (y1 - y0) * t / len);
                C.Raise(C.Oval(x, yy, w * 0.56, w * 0.56), M.Hull, 3.5f, (float)Math.Max(1.2, w * 0.3));
            }
        }

        public override void Module(double dx, double y, double hw, double hh)
        {
            var shell = C.Oval(dx, y, hw, hh);
            C.Raise(shell, M.Hull, 5, (float)Math.Max(1.5, Math.Min(hw, hh) * 0.4));
            C.CarveLine(shell, dx, y - hh, dx, y + hh, 1.2f);
            foreach (var k in new[] { -0.4, 0.0, 0.4 }) C.CarveLine(shell, dx - hw, y + hh * k, dx + hw, y + hh * k, 1f);
            C.Dye(Canvas.And(shell, C.Oval(dx, y + hh * 0.6, hw * 0.6, hh * 0.3)), M.Trim);
            C.Raise(C.Oval(dx, y - hh * 0.2, hw * 0.3, hh * 0.3), M.Plate, 7, 1);
            Y.Lamp(dx, y - hh * 0.2, M.Light);
        }

        public override void Housing(double cy, double r)
        {
            Leg(r * 0.5, cy - r * 0.4, r * 0.7, cy - r * 1.3, Math.Max(1.5, r * 0.25), -0.25);
            var shell = C.Oval(0, cy + r * 0.1, r * 0.9, r * 0.95);
            C.Raise(shell, M.Hull, 6, (float)Math.Max(1.5, r * 0.4));
            foreach (var k in new[] { 0.3, 0.6 }) C.CarveLine(shell, 0, cy + r * k, r, cy + r * (k - 0.2), 1f);
            C.Glow(C.Oval(r * 0.4, cy - r * 0.35, Math.Max(0.7, r * 0.18), Math.Max(0.7, r * 0.18)), M.Accent, 2);
        }

        public override void Core(double cy, double r)
        {
            C.Raise(C.Oval(0, cy, r, r), M.Trim, 9, 2);
            C.Glow(C.Oval(0, cy, r * 0.68, r * 0.68), M.Accent, 1);
            C.Glow(C.Oval(0, cy, r * 0.18, r * 0.6), M.Accent, 0);
            C.Glow(C.Oval(r * 0.3, cy - r * 0.3, r * 0.14, r * 0.14), M.Light, 2);
        }

        public override void Merlon(double cy, double a, double r0, double len, double half)
        {
            var (c, s) = (Math.Cos(a), Math.Sin(a));
            Leg(c * (r0 - 3), cy + s * (r0 - 3), c * (r0 + len + 3), cy + s * (r0 + len + 3), half * 1.2);
            C.Raise(C.Oval(c * r0, cy + s * r0, half * 0.9, half * 0.9), M.Trim, 7, 2);
            Y.Lamp(c * r0, cy + s * r0, M.Light, true);
        }

        public override void Armor(bool[] shape)
        {
            C.Raise(shape, M.Hull, 5, 2.5f);
            for (var yy = 0; yy < C.H; yy += 5) C.CarveLine(shape, 0, yy, C.Cx, yy + 3, 1f);
        }

        public override void Panel(double dx, double y, double hw, double hh)
        {
            var frame = C.Oval(dx, y, hw * 1.05, hh * 1.05);
            C.Raise(frame, M.Plate, 3, 1);
            C.Glow(C.Oval(dx, y, hw * 0.88, hh * 0.85), M.Glass, 1);
            foreach (var k in new[] { -0.7, -0.2, 0.3, 0.8 }) C.Glow(Canvas.And(frame, C.Line(dx - hw * 0.8, y, dx + hw, y + hh * k)), M.Glass, 0);
        }
    }

    sealed class MekhaneHand(Yard y) : NewcomerHand(y)
    {
        void Circuit(double dx, double y0, double y1)
        {
            C.Glow(C.Rect(dx - 0.5, y0, dx + 0.5, y1), M.Accent, 1);
            C.Glow(C.Rect(dx - 1.5, y1 - 1, dx + 1.5, y1 + 1), M.Accent, 2);
        }

        public override void Hub(double cy, double r)
        {
            var hull = Shape(cy, r * 1.04, 6);
            C.Raise(hull, M.Hull, 4, 1.5f);
            C.Inset(hull, 2.2f);
            C.Inset(hull, (float)Math.Max(4, r * 0.16), 1f);
            foreach (var (c, s, a) in Turns(6, Math.PI / 6))
            {
                C.Raise(Blade(cy, a, r * 0.62, r * 0.98, r * 0.11, r * 0.11), M.Trim, 6, 1);
                C.Glow(C.Line(c * r * 0.5, cy + s * r * 0.5, c * r * 0.86, cy + s * r * 0.86, 1), M.Accent, 1);
            }
            var well = Annulus(C, cy, r * 0.5, Math.Max(2, r * 0.12));
            C.Raise(well, M.Plate, 7, 1);
            C.Glow(Annulus(C, cy, r * 0.5, 1), M.Accent, 1);
            C.Raise(Shape(cy, r * 0.38, 6), M.Plate, 6, 1.2f);
            Y.LampRing(cy, r * 0.94, 6, Math.PI / 6, M.Light);
        }

        public override void Ring(double cy, double r, double w)
        {
            var ring = Annulus(C, cy, r, w);
            C.Raise(ring, M.Hull, 4, 1.2f);
            C.Glow(Annulus(C, cy, r, 1), M.Accent, 1);
            foreach (var (_, _, a) in Turns(12, Math.PI / 12))
            {
                var block = Blade(cy, a, r - w * 0.5 - 1, r + w * 0.5 + 1, w * 0.42, w * 0.42);
                C.Raise(block, M.Plate, 6, 1);
                Edge(block, M.Hull);
            }
            Y.LampRing(cy, r, 12, Math.PI / 12, M.Light, true);
        }

        public override void Spar(double dx0, double y0, double dx1, double y1, double w)
        {
            var bar = C.Line(dx0, y0, dx1, y1, w);
            C.Raise(bar, M.Hull, 3, 1);
            C.Carve(C.Line(dx0, y0, dx1, y1, Math.Max(1, w * 0.4)), 1.2f);
            C.Glow(C.Line(dx0, y0, dx1, y1, 1), M.Accent, 1);
        }

        public override void Module(double dx, double y, double hw, double hh)
        {
            var cut = Math.Min(hw, hh) * 0.3;
            var hull = C.Pair((dx - hw + cut, y - hh), (dx + hw - cut, y - hh), (dx + hw, y - hh + cut), (dx + hw, y + hh - cut), (dx + hw - cut, y + hh), (dx - hw + cut, y + hh), (dx - hw, y + hh - cut), (dx - hw, y - hh + cut));
            C.Raise(hull, M.Hull, 5, 1.2f);
            C.Inset(hull, 2f, 1f);
            C.Raise(C.Rect(dx - hw * 0.5, y - hh * 0.5, dx + hw * 0.5, y + hh * 0.5), M.Plate, 6, 1);
            if (hw > 7) foreach (var s in new[] { -1, 1 }) Circuit(dx + s * hw * 0.72, y - hh * 0.6, y + hh * 0.5);
            Y.Lamp(dx, y, M.Light);
        }

        public override void Housing(double cy, double r)
        {
            var hull = Shape(cy, r * 1.05, 6);
            C.Raise(hull, M.Hull, 6, 1.2f);
            C.Inset(hull, 1.5f, 0.8f);
            C.Glow(Annulus(C, cy, r * 0.5, 1), M.Accent, 1);
        }

        public override void Core(double cy, double r)
        {
            C.Raise(C.Oval(0, cy, r, r), M.Plate, 9, 1.2f);
            C.Glow(Annulus(C, cy, r * 0.76, 1.2), M.Accent, 1);
            C.Glow(C.Oval(0, cy, r * 0.42, r * 0.42), M.Accent, 1);
            C.Glow(C.Oval(0, cy, r * 0.2, r * 0.2), M.Light, 2);
        }

        public override void Merlon(double cy, double a, double r0, double len, double half)
        {
            var pylon = Blade(cy, a, r0 - 3, r0 + len, half * 0.8, half * 0.8);
            C.Raise(pylon, M.Trim, 6, 1);
            C.Glow(C.Line(Math.Cos(a) * r0, cy + Math.Sin(a) * r0, Math.Cos(a) * (r0 + len - 2), cy + Math.Sin(a) * (r0 + len - 2), 1), M.Accent, 2);
            Y.Lamp(Math.Cos(a) * (r0 + len - 1), cy + Math.Sin(a) * (r0 + len - 1), M.Light);
        }

        public override void Armor(bool[] shape)
        {
            C.Raise(shape, M.Hull, 5, 1.2f);
            C.Inset(shape, 1.5f, 0.8f);
        }
    }
}
