namespace SandboxShip.Sim;

public static partial class Warships
{
    static IEnumerable<double> Angles(int count, double shift = 0.5)
    {
        for (var i = 0; i < count; i++)
        {
            var a = -Math.PI / 2 + (i + shift) * Math.Tau / count;
            if (Math.Cos(a) > 1e-6) yield return a;
        }
    }

    sealed partial class Hammer
    {
        static readonly (double, double)[] Octagon = Whole((0.42, -1), (1, -0.42), (1, 0.42), (0.42, 1));
        protected override (double X, double Y)[] Outline => Octagon;
        protected override double Taper => 0.8;

        protected override void Dress(double y, double r, double h)
        {
            foreach (var s in new[] { -1.0, 1.0 })
            {
                Furnace(r * 0.86, y + s * r * 0.24 - r * 0.07, r * 0.08, r * 0.14);
                Stack(r * 0.6, y + s * r * 0.58, r * 0.11, h * 0.95);
                S.Color(S.Box(r * 0.2, y + s * r * 0.9 - r * 0.045, y + s * r * 0.9 + r * 0.045, r * 0.17));
                Furnace(r * 0.33, y + s * r * 0.68 - r * 0.05, r * 0.1, r * 0.1);
            }
            S.Tube(r * 0.7, y - r * 0.36, r * 0.7, y + r * 0.36, r * 0.035, h * 0.78, Metal.Bright, 0.7);
            Hazard(0, y + r * 0.42, r * 0.22, r * 0.05);
        }

        public override void Core(double y, double r, double h)
        {
            var pit = S.Rise(S.Box(0, y - r, y + r, r, r * 0.3), h * 1.1, r * 0.14, Metal.Dark, 1.5);
            S.Rivets(pit, 1.4 * U, 3 * U);
            S.Sink(S.Box(0, y - r * 0.7, y + r * 0.7, r * 0.7, r * 0.15), r * 0.2, Metal.Void);
            S.Light(S.Box(0, y - r * 0.62, y + r * 0.62, r * 0.62, r * 0.12), Metal.Flare, 1.0);
            foreach (var k in new[] { -0.4, 0.0, 0.4 }) S.Rise(S.Box(0, y + r * k - r * 0.08, y + r * k + r * 0.08, r * 0.72), h * 1.12, 0.4 * U, Metal.Dark, 1.7);
            S.Rise(S.Box(0, y - r * 0.72, y + r * 0.72, r * 0.09), h * 1.14, 0.4 * U, Metal.Dark, 1.7);
        }

        public override void Hoop(double r, double w, double h)
        {
            foreach (var a in Angles(8, 0))
            {
                var (c, s, d, e) = (Math.Cos(a - 0.37), Math.Sin(a - 0.37), Math.Cos(a + 0.37), Math.Sin(a + 0.37));
                Side(Slat(c * r, s * r, d * r, e * r, w, w));
            }
            foreach (var s in new[] { -1, 1 }) Side(S.Box(0, s * r - w, s * r + w, r * 0.37));
            void Side(Slab.Zone a)
            {
                Tier(a, h, Math.Max(0.8 * U, w * 0.2), Math.Max(3.2 * U, w * 0.9), 0.35);
            }
            foreach (var a in Angles(8))
            {
                var (c, s) = (Math.Cos(a) * r, Math.Sin(a) * r);
                S.Rivets(S.Rise(Foot(c, s, w * 1.5, w * 1.5), h * 1.2, w * 0.2, Metal.Dark, 1.7), 1.4 * U, 3 * U);
                if (w > 4 * U) Furnace(c, s - w * 0.4, w * 0.55, w * 0.8);
            }
        }
    }

    sealed partial class Dagger
    {
        static readonly (double, double)[] Star = Slab.Curve(Whole((0, -1.08), (0.24, -0.84), (0.62, -0.68), (0.84, -0.3), (1.06, 0), (0.84, 0.3), (0.62, 0.68), (0.24, 0.84), (0, 1.08)));
        protected override (double X, double Y)[] Outline => Star;

        protected override Slab.Zone Tier(Slab.Zone a, double h, double edge, double unit, double detail = 0.35, Metal m = Metal.Steel, double shade = 1)
        {
            S.Swell(a, h, edge * 2.6, m, shade);
            Plate(a, unit);
            return a;
        }

        public override void Truss(double ax, double ay, double bx, double by, double w, double h)
        {
            S.Swell(Slat(ax, ay, bx, by, w, w * 0.72), h * 0.7, w * 0.8, Metal.Steel, 0.9);
            S.Rise(Slat(ax, ay, bx, by, w * 0.3, w * 0.2), h * 0.85, 0.5 * U, Metal.Dark, 1.5);
            S.Light(S.Bar(ax, ay, bx, by, 0.5 * U), Metal.Lamp, 1.0);
        }

        protected override void Dress(double y, double r, double h)
        {
            foreach (var a in Angles(4))
            {
                var (c, s) = (Math.Cos(a), Math.Sin(a));
                var blade = S.Swell(Slat(c * r * 0.34, y + s * r * 0.34, c * r * 1.12, y + s * r * 1.12, r * 0.13, r * 0.01), h * 1.02, r * 0.1, Metal.Steel, 1.18);
                S.Rim(blade, 1.6 * U, 0.7 * U, 0.5 * U);
                S.Color(Slat(c * r * 0.9, y + s * r * 0.9, c * r * 1.12, y + s * r * 1.12, r * 0.05, r * 0.01), 0.95);
                S.Light(S.Bar(c * r * 0.5, y + s * r * 0.5, c * r * 0.86, y + s * r * 0.86, 0.6 * U), Metal.Lamp, 1.2);
            }
            S.Trace(Foot(0, y, r, r), r * 0.1, U, -1e9, 1e9, Metal.Lamp, 0.8);
            foreach (var s in new[] { -1.0, 1.0 }) S.Color(S.Shape(false, Whole((0, y + s * r * 1.05), (r * 0.13, y + s * r * 0.86), (0, y + s * r * 0.8))), 0.95);
        }

        public override void Core(double y, double r, double h)
        {
            S.Swell(S.Shape(false, Slab.Curve(Leaf(0, y - r * 1.5, y + r * 1.5, r * 0.8, 0.5))), h * 1.16, r * 0.6, Metal.Steel, 1.2);
            S.Swell(S.Shape(false, (0, y - r * 1.15), (r * 0.5, y), (0, y + r * 1.15), (-r * 0.5, y)), h * 1.22, r * 0.4, Metal.Dark, 1.3);
            S.Light(S.Shape(false, (0, y - r), (r * 0.34, y), (0, y + r), (-r * 0.34, y)), Metal.Lamp, 1.2);
            S.Light(S.Shape(false, (0, y - r * 0.6), (r * 0.14, y), (0, y + r * 0.6), (-r * 0.14, y)), Metal.Lamp, 1.8);
        }

        public override void Hoop(double r, double w, double h)
        {
            var band = S.Swell(S.Ring(r, w * 0.72), h, w * 0.7);
            if (w > 3 * U) S.Trace(band, w * 0.72, 0.9 * U, -1e9, 1e9, Metal.Lamp, 1.0);
            foreach (var a in Angles(12, 0.5))
            {
                var fin = S.Swell(Slat(Math.Cos(a - 0.13) * (r - w * 0.2), Math.Sin(a - 0.13) * (r - w * 0.2), Math.Cos(a + 0.16) * (r + w * 1.5), Math.Sin(a + 0.16) * (r + w * 1.5), w * 0.9, w * 0.05), h * 1.25, w * 0.6, Metal.Steel, 1.12);
                S.Rim(fin, 1.3 * U, 0.7 * U, 0.5 * U);
            }
        }
    }

    sealed partial class Ray
    {
        static readonly (double, double)[] Shell = Slab.Curve(Whole((0, -1.02), (0.36, -0.86), (0.66, -0.88), (0.8, -0.54), (1.04, -0.3), (0.9, 0.04), (1.0, 0.42), (0.68, 0.66), (0.5, 0.98), (0.2, 0.86), (0, 1.0)));
        protected override (double X, double Y)[] Outline => Shell;

        public override void Cells(double x, double y, double hw, double hh, double h) { }

        protected override Slab.Zone Tier(Slab.Zone a, double h, double edge, double unit, double detail = 0.35, Metal m = Metal.Steel, double shade = 1)
        {
            S.Swell(a, h, edge * 3.2, m, shade);
            Plate(a, unit);
            return a;
        }

        public override void Truss(double ax, double ay, double bx, double by, double w, double h)
        {
            var len = Math.Max(1e-6, Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay)));
            S.Swell(Slat(ax, ay, bx, by, w * 0.9, w * 0.7), h * 0.7, w * 0.9, Metal.Dark, 1.5);
            var n = Math.Max(2, (int)(len / (w * 0.75)));
            for (var i = 0; i < n; i++)
            {
                var (x, y) = (ax + (bx - ax) * (i + 0.5) / n, ay + (by - ay) * (i + 0.5) / n);
                S.Dome(x, y, w * (0.95 - 0.25 * i / n), h * 0.35, 0.6, Metal.Steel, i % 2 == 0 ? 1.0 : 0.82);
            }
        }

        protected override void Dress(double y, double r, double h)
        {
            foreach (var a in Angles(8))
            {
                var (c, s) = (Math.Cos(a), Math.Sin(a));
                var (ox, oy) = (-s * r * 0.14, c * r * 0.14);
                var rib = S.Swell(S.Shape(true, Slab.Curve((c * r * 0.3 - ox * 0.7, y + s * r * 0.3 - oy * 0.7), (c * r * 0.72 - ox * 0.4, y + s * r * 0.72 - oy * 0.4), (c * r * 1.14 + ox, y + s * r * 1.14 + oy), (c * r * 0.72 + ox * 0.9, y + s * r * 0.72 + oy * 0.9), (c * r * 0.3 + ox * 0.7, y + s * r * 0.3 + oy * 0.7))), h * 1.04, r * 0.1, Metal.Dark, 1.7);
                S.Rim(rib, 1.8 * U, U, 0.7 * U);
            }
            foreach (var a in Angles(8, 0.02)) S.Light(S.Disc(Math.Cos(a) * r * 0.68, y + Math.Sin(a) * r * 0.68, r * 0.045), Metal.Lamp, 1.2);
            S.Color(S.Shape(true, Slab.Curve((r * 0.8, y - r * 0.42), (r * 1.0, y - r * 0.24), (r * 0.84, y), (r * 0.74, y - r * 0.2))), 0.9);
        }

        public override void Core(double y, double r, double h)
        {
            foreach (var (dx, dy, k) in new[] { (0.0, -0.62, 0.52), (0.55, -0.05, 0.46), (0.0, 0.42, 0.6), (0.62, 0.72, 0.3) })
            {
                S.Dome(dx * r, y + dy * r, r * k, h * 0.98, 0.7, Metal.Dark, 1.5);
                S.Light(S.Shape(dx > 0, Slab.Curve((dx * r, y + (dy - k * 0.62) * r), ((dx + k * 0.42) * r, y + dy * r), (dx * r, y + (dy + k * 0.62) * r), ((dx - k * 0.42) * r, y + dy * r))), Metal.Lamp, 1.15);
                S.Sink(S.Bar(dx * r, y + (dy - k * 0.6) * r, dx * r, y + (dy + k * 0.6) * r, Math.Max(0.5 * U, r * 0.04)), 0.5 * U, Metal.Dark);
            }
        }

        public override void Hoop(double r, double w, double h)
        {
            S.Swell(S.Ring(r, w * 0.6), h * 0.8, w * 0.6, Metal.Dark, 1.5);
            var n = Math.Max(16, (int)(Math.Tau * r / (w * 1.9)) / 2 * 2);
            var i = 0;
            foreach (var a in Angles(n))
            {
                var (c, s) = (Math.Cos(a), Math.Sin(a));
                var k = w * (1.0 + 0.22 * Math.Sin(i * 1.3));
                var bone = S.Swell(Slat(c * (r - k), s * (r - k), c * (r + k * 1.2), s * (r + k * 1.2), w * 0.72, w * 0.4), h * (1 + 0.1 * (i % 2)), w * 0.6, Metal.Steel, i % 2 == 0 ? 1.05 : 0.88);
                S.Rim(bone, 1.2 * U, 0.7 * U, 0.6 * U);
                if (i++ % 3 == 1 && w > 3 * U) S.Light(S.Disc(c * (r + k * 0.35), s * (r + k * 0.35), w * 0.2), Metal.Lamp, 1.2);
            }
        }
    }

    sealed partial class Block
    {
        static readonly (double, double)[] Keep = Whole((0.62, -1), (0.62, -0.84), (0.84, -0.84), (0.84, -0.62), (1, -0.62), (1, 0.62), (0.84, 0.62), (0.84, 0.84), (0.62, 0.84), (0.62, 1));
        protected override (double X, double Y)[] Outline => Keep;

        public override void Cells(double x, double y, double hw, double hh, double h) { }
        protected override double Taper => 1;

        public override void Truss(double ax, double ay, double bx, double by, double w, double h)
        {
            var road = S.Rise(Slat(ax, ay, bx, by, w, w), h * 0.7, 0.6 * U, Metal.Steel, 0.82);
            S.Rim(road, w * 0.3, 0.8 * U, 0.7 * U);
            var len = Math.Max(1e-6, Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay)));
            var (nx, ny) = (-(by - ay) / len * w, (bx - ax) / len * w);
            for (var t = w; t < len; t += w * 1.6) S.Sink(S.Bar(ax + (bx - ax) * t / len + nx, ay + (by - ay) * t / len + ny, ax + (bx - ax) * t / len - nx, ay + (by - ay) * t / len - ny, 0.5 * U), 0.8 * U);
        }

        protected override void Dress(double y, double r, double h)
        {
            foreach (var s in new[] { -1.0, 1.0 })
            {
                Tower(r * 0.72, y + s * r * 0.72, r * 0.15, h * 0.95);
                Rune(r * 0.3, y + s * r * 0.67, r * 0.09);
                S.Color(S.Box(r * 0.94, y + s * r * 0.3 - r * 0.12, y + s * r * 0.3 + r * 0.12, r * 0.035));
            }
            Rune(r * 0.68, y, r * 0.1);
        }

        public override void Core(double y, double r, double h)
        {
            var slab = S.Rise(S.Box(0, y - r, y + r, r), h * 1.14, r * 0.1, Metal.Steel, 1.12);
            S.Rim(slab, r * 0.14, U, 0.9 * U);
            Rune(0, y, r * 0.6);
        }

        public override void Hoop(double r, double w, double h)
        {
            var side = r * 0.94;
            foreach (var s in new[] { -1, 1 }) Tier(S.Box(0, s * side - w, s * side + w, side), h * 0.9, 0.7 * U, Math.Max(3.4 * U, w * 0.9), 0);
            Tier(S.Box(side, -side, side, w), h * 0.9, 0.7 * U, Math.Max(3.4 * U, w * 0.9), 0);
            if (w < 3 * U) return;
            for (var t = -side + w; t < side - w * 0.5; t += w * 1.7)
            {
                foreach (var s in new[] { -1, 1 }) if (t >= 0) S.Rise(S.Box(t, s * (side + w * 0.55) - w * 0.4, s * (side + w * 0.55) + w * 0.4, w * 0.5), h * 1.12, 0.5 * U, Metal.Steel, 1.15);
                S.Rise(S.Box(side + w * 0.55, t - w * 0.5, t + w * 0.5, w * 0.4), h * 1.12, 0.5 * U, Metal.Steel, 1.15);
            }
            foreach (var s in new[] { -1, 1 }) Tower(side, s * side, w * 1.7, h * 1.2);
        }

        protected override void Rampart(double r, double w, double h)
        {
            Hoop(r, w * 0.9, h);
            foreach (var s in new[] { -1, 1 })
            {
                Tower(r * 0.94, s * r * 0.42, w * 1.05, h * 1.25);
                Tower(r * 0.42, s * r * 0.94, w * 1.05, h * 1.25);
                Lit(r * 0.94, s * r * 0.42);
                Lit(r * 0.42, s * r * 0.94);
            }
        }
    }

    sealed partial class Fang
    {
        static readonly (double, double)[] Scrap = Whole((0.1, -1.06), (0.3, -0.76), (0.78, -0.86), (0.72, -0.42), (1.06, -0.1), (0.78, 0.2), (0.92, 0.72), (0.46, 0.7), (0.24, 1.0));
        protected override (double X, double Y)[] Outline => Scrap;

        protected override void Dress(double y, double r, double h)
        {
            foreach (var (a, len) in new[] { (-1.0, 1.24), (-0.35, 1.14), (0.42, 1.26), (1.1, 1.12) })
            {
                var (c, s) = (Math.Cos(a), Math.Sin(a));
                var fin = S.Rise(Slat(c * r * 0.42, y + s * r * 0.42, c * r * len, y + s * r * len, r * 0.13, r * 0.01), h * 0.96, r * 0.06, Metal.Steel, 1.12);
                S.Rim(fin, 1.5 * U, 0.8 * U, 0.7 * U);
                S.Color(Slat(c * r * (len - 0.32), y + s * r * (len - 0.32), c * r * len, y + s * r * len, r * 0.09, r * 0.01));
            }
            foreach (var k in new[] { -0.5, 0.5 }) S.Tube(r * 0.2, y + k * r * 1.3, r * 0.74, y + k * r * 0.5, r * 0.03, h * 0.95, Metal.Bright, 0.7);
            foreach (var t in new[] { -0.12, 0.0, 0.12 }) S.Light(S.Bar(r * 0.62, y + t * r, r * 0.78, y + (t + 0.04) * r, 0.7 * U), Metal.Lamp, 1.2);
        }

        public override void Core(double y, double r, double h)
        {
            S.Rise(S.Shape(false, Whole((0.1 * r, y - r * 1.1), (r, y - r * 0.2), (r * 0.7, y + r * 0.9))), h * 1.12, r * 0.2, Metal.Dark, 1.6);
            foreach (var (k, w) in new[] { (-0.5, 0.4), (-0.1, 0.62), (0.3, 0.6), (0.62, 0.5) }) S.Light(S.Shape(true, (0, y + k * r), (w * r, y + (k + 0.12) * r), (w * r, y + (k + 0.24) * r), (0, y + (k + 0.16) * r)), Metal.Flare, 1.3);
        }

        public override void Hoop(double r, double w, double h)
        {
            foreach (var k in new[] { -0.45, 0.45 }) S.Rise(S.Ring(r + k * w, Math.Max(0.6 * U, w * 0.12)), h * 0.5, 0.5 * U, Metal.Bright, 0.65);
            var i = 0;
            foreach (var a in Angles(18))
            {
                i++;
                if (i % 5 == 3) continue;
                var (off, half) = (w * 0.25 * Math.Sin(i * 2.4), 0.13 + 0.03 * Math.Sin(i * 1.7));
                Tier(Arc(r + off, w * (0.8 + 0.15 * (i % 2)), a - half, a + half), h * (0.85 + 0.08 * (i % 3)), Math.Max(0.7 * U, w * 0.16), Math.Max(3.2 * U, w * 0.7), 0.5, Metal.Steel, 0.86 + 0.13 * (i % 3));
                if (i % 2 == 0)
                {
                    var (c, s) = (Math.Cos(a), Math.Sin(a));
                    S.Rise(Slat(c * r, s * r, Math.Cos(a + 0.05) * (r + w * 2.3), Math.Sin(a + 0.05) * (r + w * 2.3), w * 0.5, w * 0.03), h * 1.15, w * 0.2, Metal.Bright, 0.85);
                    S.Color(Slat(c * (r + w), s * (r + w), Math.Cos(a + 0.05) * (r + w * 2.3), Math.Sin(a + 0.05) * (r + w * 2.3), w * 0.3, w * 0.03));
                }
            }
        }
    }

    sealed partial class Gem
    {
        static readonly (double, double)[] Cut = Whole((0, -1.1), (0.56, -0.74), (0.96, -0.3), (0.86, 0.42), (0.44, 0.84), (0, 1.08));
        protected override (double X, double Y)[] Outline => Cut;

        public override void Cells(double x, double y, double hw, double hh, double h) { }

        void Facet(double cx, double cy, double rx, double ry)
        {
            var p = Outline;
            for (var i = 0; i < p.Length; i++)
            {
                var (a, b) = (p[i], p[(i + 1) % p.Length]);
                if (cx == 0 && a.X + b.X < -1e-6) continue;
                var (mx, my) = ((a.X + b.X) / 2, (a.Y + b.Y) / 2);
                var sun = -(mx + my) / Math.Max(0.1, Math.Sqrt(mx * mx + my * my)) / Math.Sqrt(2);
                S.Shade(S.Shape(true, (cx, cy), (cx + a.X * rx, cy + a.Y * ry), (cx + b.X * rx, cy + b.Y * ry)), 1 + 0.22 * sun);
            }
        }

        public override void Annex(double x, double y, double hw, double hh, double h)
        {
            S.Rise(Foot(x, y, hw, hh), h, Math.Min(hw, hh) * 0.5, Metal.Steel, 1);
            Facet(x, y, hw, hh);
            S.Rim(Foot(x, y, hw * 0.6, hh * 0.6), 0.8 * U, 0.8 * U, 0.7 * U);
            foreach (var s in new[] { -1.0, 1.0 }) S.Light(S.Bar(x, y + s * hh * 0.62, x, y + s * hh * 0.98, 0.5 * U), Metal.Lamp, 1.2);
        }

        public override void Truss(double ax, double ay, double bx, double by, double w, double h)
        {
            S.Rise(Slat(ax, ay, bx, by, w * 0.8, w * 0.5), h * 0.7, w * 0.6, Metal.Dark, 1.6);
            S.Light(S.Bar(ax, ay, bx, by, 0.6 * U), Metal.Lamp, 1.1);
        }

        public override void Hub(double y, double r, double h)
        {
            foreach (var a in Angles(8))
            {
                var (c, s) = (Math.Cos(a), Math.Sin(a));
                Shard(c * r * 0.3, y + s * r * 0.3, c * r * 1.14, y + s * r * 1.14, r * 0.24, h * 0.62, 0.9 - 0.12 * (c + s));
            }
            S.Rise(Foot(0, y, r * 0.72, r * 0.72), h, r * 0.34, Metal.Steel, 1.05);
            Facet(0, y, r * 0.72, r * 0.72);
            if (r > 24 * U) Dress(y, r, h);
        }

        void Shard(double ax, double ay, double bx, double by, double half, double h, double shade)
        {
            var (mx, my) = (ax + (bx - ax) * 0.45, ay + (by - ay) * 0.45);
            var len = Math.Max(1e-6, Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay)));
            var (nx, ny) = (-(by - ay) / len * half, (bx - ax) / len * half);
            S.Rise(S.Shape(true, (ax, ay), (mx + nx, my + ny), (bx, by), (mx - nx, my - ny)), h, half * 0.9, Metal.Steel, shade);
            S.Shade(S.Shape(true, (ax, ay), (mx + nx, my + ny), (bx, by)), nx + ny > 0 ? 0.78 : 1.22);
            S.Light(S.Bar(mx, my, ax + (bx - ax) * 0.92, ay + (by - ay) * 0.92, 0.5 * U), Metal.Lamp, 1.1);
        }

        protected override void Dress(double y, double r, double h)
        {
            foreach (var a in Angles(8)) S.Color(S.Disc(Math.Cos(a) * r * 1.02, y + Math.Sin(a) * r * 1.02, r * 0.09), 0.9);
            foreach (var a in Angles(4)) S.Light(S.Bar(Math.Cos(a) * r * 0.32, y + Math.Sin(a) * r * 0.32, Math.Cos(a) * r * 0.6, y + Math.Sin(a) * r * 0.6, 0.6 * U), Metal.Lamp, 1.2);
        }

        public override void Core(double y, double r, double h)
        {
            S.Rise(S.Shape(false, (0, y - r * 1.3), (r * 0.8, y - r * 0.1), (0, y + r * 1.3), (-r * 0.8, y - r * 0.1)), h * 1.2, r * 0.7, Metal.Bright, 1.0);
            S.Light(S.Shape(false, (0, y - r), (r * 0.5, y - r * 0.1), (0, y + r), (-r * 0.5, y - r * 0.1)), Metal.Lamp, 1.1);
            S.Light(S.Shape(false, (0, y - r * 0.7), (r * 0.2, y - r * 0.1), (0, y + r * 0.6), (-r * 0.2, y - r * 0.1)), Metal.Lamp, 1.8);
        }

        public override void Hoop(double r, double w, double h)
        {
            S.Light(S.Rise(S.Ring(r, Math.Max(0.6 * U, w * 0.12)), h * 0.3, 0.3 * U, Metal.Dark), Metal.Lamp, 0.8);
            var i = 0;
            foreach (var a in Angles(16))
            {
                var spread = 0.17 + 0.02 * (i % 2);
                var (ax, ay, bx, by) = (Math.Cos(a - spread) * r, Math.Sin(a - spread) * r, Math.Cos(a + spread) * r, Math.Sin(a + spread) * r);
                Shard(ax, ay, bx, by, w * (i % 2 == 0 ? 1.25 : 0.85), h, 1.0);
                i++;
            }
        }
    }

    sealed partial class Hive
    {
        static readonly (double, double)[] Pod = Slab.Curve(Whole((0, -1.0), (0.5, -0.92), (0.86, -0.52), (0.98, 0), (0.86, 0.52), (0.5, 0.92), (0, 1.0)));
        protected override (double X, double Y)[] Outline => Pod;

        public override void Cells(double x, double y, double hw, double hh, double h) { }

        protected override Slab.Zone Tier(Slab.Zone a, double h, double edge, double unit, double detail = 0.35, Metal m = Metal.Steel, double shade = 1)
        {
            S.Swell(a, h, edge * 3, m, shade);
            Plate(a, unit);
            return a;
        }

        public override void Truss(double ax, double ay, double bx, double by, double w, double h)
        {
            foreach (var k in new[] { -0.55, 0.55 })
            {
                var (nx, ny) = (-(by - ay), bx - ax);
                var len = Math.Max(1e-6, Math.Sqrt(nx * nx + ny * ny));
                (nx, ny) = (nx / len * w * k, ny / len * w * k);
                Limb(ax + nx * 0.5, ay + ny * 0.5, (ax + bx) / 2 + nx * 1.7, (ay + by) / 2 + ny * 1.7, bx + nx * 0.5, by + ny * 0.5, w * 0.42, h * 0.5);
            }
        }

        void Comb(double x, double y, double r, double z)
        {
            foreach (var (dx, dy) in new[] { (0.0, 0.0), (0.0, -1.0), (0.0, 1.0), (0.87, -0.5), (0.87, 0.5) })
            {
                Cell(x + dx * r, y + dy * r);
                if (x > 0 && dx > 0) Cell(x - dx * r, y + dy * r);
            }
            void Cell(double cx, double cy)
            {
                (double, double)[] Six(double k) => [.. Enumerable.Range(0, 6).Select(i => (cx + Math.Cos(i * Math.PI / 3) * r * k, cy + Math.Sin(i * Math.PI / 3) * r * k))];
                S.Rise(S.Shape(cx > 0, Six(0.6)), z, r * 0.14, Metal.Dark, 1.8);
                S.Sink(S.Shape(cx > 0, Six(0.42)), r * 0.2, Metal.Void);
                S.Light(S.Shape(cx > 0, Six(0.36)), Metal.Lamp, 0.95);
            }
        }

        protected override void Dress(double y, double r, double h)
        {
            foreach (var a in Angles(6))
            {
                var (c, s) = (Math.Cos(a), Math.Sin(a));
                Limb(c * r * 0.6, y + s * r * 0.6, c * r * 1.1 - s * r * 0.1, y + s * r * 1.1 + c * r * 0.1, c * r * 1.2 + s * r * 0.16, y + s * r * 1.2 - c * r * 0.16, r * 0.06, h * 0.7);
            }
            foreach (var s in new[] { -1.0, 1.0 })
            {
                Comb(r * 0.5, y + s * r * 0.52, r * 0.12, h * 0.95);
                S.Color(S.Disc(r * 0.84, y + s * r * 0.2, r * 0.07), 0.95);
                S.Color(S.Disc(r * 0.2, y + s * r * 0.84, r * 0.08), 0.95);
            }
        }

        public override void Core(double y, double r, double h)
        {
            S.Swell(Foot(0, y, r * 1.1, r * 1.1), h * 1.08, r * 0.5, Metal.Steel, 1.1);
            Comb(0, y, r * 0.52, h * 1.14);
        }

        public override void Hoop(double r, double w, double h)
        {
            S.Swell(S.Ring(r, w * 0.5), h * 0.6, w * 0.5, Metal.Dark, 1.6);
            var i = 0;
            foreach (var a in Angles(20))
            {
                var (c, s) = (Math.Cos(a) * r, Math.Sin(a) * r);
                var k = w * (i % 3 == 1 ? 1.3 : 0.95);
                S.Dome(c, s, k, h * 0.45, 0.75, Metal.Steel, i % 2 == 0 ? 1.02 : 0.88);
                if (w > 3 * U)
                {
                    if (i % 3 == 1) Comb(c, s, k * 0.3, h * 0.45 + k * 0.72);
                    else S.Sink(S.Bar(c * (1 - k * 0.6 / r), s * (1 - k * 0.6 / r), c * (1 + k * 0.6 / r), s * (1 + k * 0.6 / r), 0.5 * U), 0.8 * U);
                }
                i++;
            }
        }
    }

    sealed partial class Engine
    {
        static readonly (double, double)[] Frame = Whole((0.5, -0.94), (0.62, -0.88), (1.02, -0.12), (1.02, 0.12), (0.62, 0.88), (0.5, 0.94));
        protected override (double X, double Y)[] Outline => Frame;
        protected override double Taper => 0.7;

        public override void Truss(double ax, double ay, double bx, double by, double w, double h)
        {
            var len = Math.Max(1e-6, Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay)));
            var (nx, ny) = (-(by - ay) / len * w * 0.62, (bx - ax) / len * w * 0.62);
            S.Rise(Slat(ax, ay, bx, by, w * 0.6, w * 0.6), h * 0.4, 0.4 * U, Metal.Dark, 0.8);
            S.Light(S.Bar(ax, ay, bx, by, Math.Max(0.6 * U, w * 0.12)), Metal.Lamp, 1.2);
            foreach (var k in new[] { -1.0, 1.0 }) S.Rise(Slat(ax + nx * k, ay + ny * k, bx + nx * k, by + ny * k, w * 0.32, w * 0.32), h * 0.75, 0.5 * U, Metal.Steel, 0.95);
        }

        protected override void Dress(double y, double r, double h)
        {
            Halo(0, y, r * 0.88, r * 0.045, h * 0.72, 1.1);
            foreach (var a in Angles(6, 0.5))
            {
                var (c, s) = (Math.Cos(a), Math.Sin(a));
                S.Rise(Slat(c * r * 0.6, y + s * r * 0.6, c * r * 1.0, y + s * r * 1.0, r * 0.1, r * 0.08), h * 0.95, r * 0.02, Metal.Steel, 1.12);
                S.Light(S.Bar(c * r * 0.68, y + s * r * 0.68, c * r * 0.94, y + s * r * 0.94, 0.7 * U), Metal.Lamp, 1.2);
            }
            foreach (var s in new[] { -1.0, 1.0 }) S.Color(S.Box(0, y + s * r * 0.72 - r * 0.04, y + s * r * 0.72 + r * 0.04, r * 0.3));
        }

        public override void Core(double y, double r, double h)
        {
            var top = S.Rise(S.Shape(false, Hex(0, y, r * 1.15)), h * 1.12, r * 0.12, Metal.Steel, 1.15);
            S.Rim(top, r * 0.16, 0.8 * U, 0.7 * U);
            foreach (var a in Angles(6)) S.Light(S.Bar(Math.Cos(a) * r * 0.42, y + Math.Sin(a) * r * 0.42, Math.Cos(a) * r * 0.8, y + Math.Sin(a) * r * 0.8, Math.Max(0.7 * U, r * 0.06)), Metal.Lamp, 1.3);
            foreach (var s in new[] { -1.0, 1.0 }) S.Light(S.Bar(0, y + s * r * 0.3, 0, y + s * r * 0.0, Math.Max(0.7 * U, r * 0.16)), Metal.Lamp, 1.6);
        }

        public override void Hoop(double r, double w, double h) => Halo(0, 0, r, w * 0.85, h, 1.2);
    }
}
