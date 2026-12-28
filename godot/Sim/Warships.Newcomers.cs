namespace SandboxShip.Sim;

public static partial class Warships
{
    sealed partial class Block(Slab s, int seed) : Yard(s, seed)
    {
        protected override (double X, double T)[] Profile => [(0.72, 0), (0.72, 0.09), (1.12, 0.09), (1.12, 0.26), (0.86, 0.26), (0.86, 0.36), (1.22, 0.36), (1.22, 0.66), (0.96, 0.66), (0.96, 0.75), (1.22, 0.75), (1.22, 0.97), (0.8, 0.97), (0.8, 1)];

        public override void Plate(Slab.Zone a, double unit, double detail = 0.35)
        {
            S.Rim(a, 1.7 * U, U, 0.9 * U);
            S.Panels(a, unit * 2.2, unit * 1.2, U, 0.9 * U, 1.8 * U, Salt++);
        }

        void Rune(double x, double y, double k)
        {
            foreach (var (ax, ay, bx, by) in new[] { (-1.0, -1.0, 1.0, -1.0), (1.0, -1.0, 1.0, 0.0), (1.0, 0.0, -0.2, 0.0), (-0.2, 0.0, -0.2, 1.0), (-0.2, 1.0, 1.0, 1.0) })
                S.Light(S.Bar(x + ax * k * 0.6, y + ay * k, x + bx * k * 0.6, y + by * k, Math.Max(0.5 * U, k * 0.13)), Metal.Lamp, 0.95);
        }

        void Tower(double x, double y, double r, double h)
        {
            var foot = S.Rise(S.Box(x, y - r, y + r, r), h, r * 0.12, Metal.Steel, 0.9);
            S.Rim(foot, 1.2 * U, 0.8 * U, 0.7 * U);
            foreach (var (dx, dy) in new[] { (-0.72, -0.72), (0.72, -0.72), (-0.72, 0.72), (0.72, 0.72) }) S.Rise(S.Box(x + dx * r, y + dy * r - r * 0.3, y + dy * r + r * 0.3, r * 0.3), h + r * 0.4, r * 0.08, Metal.Steel, 1.12);
            S.Sink(S.Box(x, y - r * 0.4, y + r * 0.4, r * 0.4), r * 0.4, Metal.Void);
            S.Light(S.Box(x, y - r * 0.22, y + r * 0.22, r * 0.22), Metal.Lamp, 0.9);
        }

        public override void Main(double top, double bottom, double w, double detail = 0.35)
        {
            var len = bottom - top;
            Plate(S.Rise(S.Body(Along(Profile, top, bottom, w)), w * 0.34, Math.Max(U, w * 0.08)), Unit(w), detail);
            Mark(top, bottom, w);
            foreach (var (a, b, k, z) in new[] { (0.05, 0.3, 0.72, 0.5), (0.32, 0.95, 0.9, 0.5), (0.4, 0.9, 0.62, 0.68), (0.5, 0.84, 0.38, 0.86) })
                Plate(S.Rise(S.Box(0, top + len * a, top + len * b, w * k), w * z, Math.Max(0.8 * U, w * 0.06), Metal.Steel, 0.92 + 0.12 * z), Unit(w) * 0.9, detail);
            for (var y = top + len * 0.38; y < top + len * 0.64; y += Math.Max(3.2 * U, len * 0.06)) S.Rise(S.Box(w * 1.1, y, y + Math.Max(1.6 * U, len * 0.03), w * 0.12), w * 0.46, 0.4 * U, Metal.Steel, 1.18);
            S.Sink(S.Box(0, top + len * 0.08, top + len * 0.27, w * 0.16), 1.4 * U, Metal.Dark);
            Rune(0, top + len * 0.175, w * 0.24);
            if (w > 8 * U) Rune(w * 0.76, top + len * 0.56, w * 0.13);
        }

        protected override void Mark(double top, double bottom, double w)
        {
            var len = bottom - top;
            S.Color(S.Box(w * 0.98, top + len * 0.1, top + len * 0.25, w * 0.1));
            S.Color(S.Box(w * 1.02, top + len * 0.77, top + len * 0.83, w * 0.2));
        }

        public override void Bridge(double cx, double y, double half, double len, double h)
        {
            foreach (var (k, z) in new[] { (1.25, 0.0), (0.95, 0.4), (0.62, 0.8) })
            {
                var step = S.Rise(S.Box(cx, y - len * k * 0.8, y + len * k * 0.8, half * k), h + half * z, 0.6 * U, Metal.Steel, 1.0 + z * 0.2);
                S.Rim(step, 1.1 * U, 0.7 * U, 0.6 * U);
            }
            S.Light(S.Box(cx, y - len * 0.42, y - len * 0.42 + Math.Max(U, len * 0.12), half * 0.45), Metal.Lamp, 1.2);
        }

        public override void Nozzle(double x, double y, double r)
        {
            Plate(S.Rise(S.Box(x, y - r * 3, y - r * 0.4, r * 1.4), r * 1.2, r * 0.12, Metal.Steel, 0.82), Math.Max(3 * U, r), 0);
            S.Rise(S.Box(x, y - r * 0.9, y, r * 1.2), r * 0.9, r * 0.1, Metal.Dark, 1.2);
            S.Scorch(S.Box(x, y - r * 1.3, y, r * 1.3), 0.7, r * 0.5);
            foreach (var k in new[] { -0.55, 0.55 }) S.Light(S.Box(x + k * r, y - Math.Max(1.2 * U, r * 0.35), y + U, r * 0.4), Metal.Flare, 1.7);
            Jets(x, y - 0.4 * U, r);
        }

        public override void Turret(double x, double y, double r, double h, int barrels = 2)
        {
            S.Rise(S.Box(x, y - r * 1.15, y + r * 1.15, r * 1.15), h, r * 0.1, Metal.Steel, 0.85);
            Gun(x + (x > 0 || barrels < 3 ? 0 : r * 0.45), y - r * 0.4, r * 2.1, Math.Max(0.8 * U, r * 0.3), h + r * 0.4);
            var house = S.Rise(S.Box(x, y - r * 0.8, y + r * 0.9, r * 0.8), h + r * 0.8, 0.5 * U, Metal.Steel, 1.12);
            S.Rim(house, U, 0.7 * U, 0.6 * U);
            S.Light(S.Box(x, y + r * 0.2, y + r * 0.45, r * 0.35), Metal.Lamp, 0.9);
        }

        public override void Sponson(double x, double y, double r, double h)
        {
            if (x > 0) Plate(S.Rise(S.Box(x - r * 0.8, y - r * 1.5, y + r * 1.5, r * 2), h, r * 0.15, Metal.Steel, 0.92), r, 0);
        }

        public override void Flank(double dx, double top, double bottom, double w, double h)
        {
            var len = bottom - top;
            foreach (var t in new[] { 0.12, 0.5, 0.88 }) S.Rise(S.Box(dx - w * 1.1, top + len * (t - 0.07), top + len * (t + 0.07), w), h * 0.7, h * 0.08, Metal.Dark, 1.25);
            Plate(S.Rise(S.Box(dx, top, bottom, w * 1.05), h, w * 0.08), Math.Max(3.6 * U, w * 0.8), 0.3);
            Plate(S.Rise(S.Box(dx, top + len * 0.2, bottom - len * 0.2, w * 0.72), h * 1.25, w * 0.07, Metal.Steel, 1.08), Math.Max(3.2 * U, w * 0.6), 0);
            Tower(dx, top + w * 0.9, w * 1.1, h * 1.4);
            Tower(dx, bottom - w * 1.1, w * 1.1, h * 1.4);
            S.Color(S.Box(dx + w * 0.85, top + len * 0.3, bottom - len * 0.3, w * 0.12));
        }

        public override void Wing(double root, double y, double span, double depth, double h)
        {
            Plate(S.Rise(S.Shape(true, (root * 0.4, y + depth * 0.06), (span * 0.7, y + depth * 0.06), (span * 0.7, y + depth * 0.2), (span * 0.92, y + depth * 0.2), (span * 0.92, y + depth * 0.84), (span * 0.7, y + depth * 0.84), (span * 0.7, y + depth), (root * 0.4, y + depth)), h * 0.85, h * 0.12, Metal.Steel, 0.92), Math.Max(3.6 * U, depth * 0.28), 0.2);
            var block = S.Rise(S.Box(span * 0.82, y + depth * 0.32, y + depth * 0.72, span * 0.07), h * 1.2, 0.5 * U, Metal.Steel, 1.12);
            S.Rim(block, U, 0.7 * U, 0.6 * U);
            S.Color(S.Box(span * 0.82, y + depth * 0.45, y + depth * 0.6, span * 0.07));
        }

        public override void Prong(double dx, double top, double bottom, double w, double h)
        {
            var len = bottom - top;
            Plate(S.Rise(S.Box(dx, top + len * 0.04, bottom, w * 1.05), h, w * 0.08), Math.Max(3.6 * U, w * 0.9), 0.2);
            Plate(S.Rise(S.Box(dx, top, top + len * 0.26, w * 1.3), h * 1.3, w * 0.1, Metal.Steel, 0.9), Math.Max(3.6 * U, w * 0.7), 0);
            S.Light(S.Box(dx, top + len * 0.34, top + len * 0.8, Math.Max(0.5 * U, w * 0.1)), Metal.Lamp, 0.8);
        }

        public override void Canopy(double y, double r)
        {
            S.Rise(S.Box(0, y - r * 1.1, y + r * 1.3, r * 1.15), S.TopAt(0, y) + r * 0.5, 0.5 * U, Metal.Dark, 1.5);
            S.Light(S.Box(0, y - r * 0.7, y - r * 0.1, r * 0.75), Metal.Lamp, 1.1);
        }

        protected override void Ram(double h)
        {
            foreach (var (top, w, z) in new[] { (-1.0, 0.6, 0.24), (-0.86, 0.74, 0.32), (-0.68, 0.6, 0.42) })
                Plate(S.Rise(S.Box(0, top * h, (top + 0.42) * h, w * h), z * h, 0.03 * h, Metal.Steel, 0.8 + z * 0.6), 0.12 * h, 0);
            Rune(0, -0.47 * h, 0.1 * h);
        }

        protected override void Shield(double h)
        {
            foreach (var (x, y, z) in new[] { (0.0, -1.0, 0.36), (0.36, -0.94, 0.33), (0.7, -0.8, 0.3) })
            {
                var stone = S.Rise(S.Box(x * h, y * h, (y + 0.46) * h, 0.2 * h), z * h, 0.03 * h, Metal.Steel, 1.02);
                Plate(stone, 0.1 * h, 0);
                Rune(x * h, (y + 0.23) * h, 0.08 * h);
            }
            S.Color(S.Box(0.84 * h, -0.72 * h, -0.44 * h, 0.04 * h));
        }

        protected override void Regalia(double h, double w, double flank, double pod)
        {
            Plate(S.Rise(S.Box(0, -h, -h * 0.8, w * 1.35), w * 0.62, w * 0.06, Metal.Steel, 0.9), w * 0.28, 0.2);
            Plate(S.Rise(S.Box(0, -h * 0.97, -h * 0.83, w * 1.0), w * 0.8, w * 0.05, Metal.Steel, 1.08), w * 0.25, 0);
            Rune(0, -h * 0.9, w * 0.17);
            foreach (var y in new[] { -0.36, 0.02, 0.4 }) Tower(w * 1.05, h * y, w * 0.24, w * 0.82);
            Plate(S.Rise(S.Box((w + flank) / 2, h * 0.1, h * 0.24, (flank - w) / 2 + pod), w * 0.5, w * 0.05, Metal.Steel, 0.95), w * 0.24, 0);
            S.Color(S.Box(flank, h * 0.12, h * 0.22, pod * 0.5));
        }

        protected override (double X, double Y)[] Facets => [(0.24, -1), (0.24, -0.62), (0.44, -0.62), (0.44, -0.05), (0.86, -0.05), (0.86, 0.5), (0.6, 0.5), (0.6, 0.84), (0.0, 0.84)];
    }

    sealed partial class Fang(Slab s, int seed) : Yard(s, seed)
    {
        protected override (double X, double T)[] Profile => [(0.1, 0), (0.24, 0.06), (0.42, 0.3), (0.9, 0.38), (0.72, 0.52), (0.66, 0.62), (1.1, 0.74), (0.84, 0.88), (0.6, 0.92), (0.56, 1)];

        public override void Plate(Slab.Zone a, double unit, double detail = 0.35)
        {
            S.Rim(a, 1.4 * U, 0.8 * U, 0.7 * U);
            S.Panels(a, unit * 1.1, unit * 2.6, 0.8 * U, 0.6 * U, 1.7 * U, Salt++);
            if (detail > 0) S.Fit(a, unit * 0.5, detail * 1.2, Rand);
        }

        (double X, double Y)[] Blade(double x0, double y0, double x1, double y1, double half) => [(x0 - half, y0), (x1, y1), (x0 + half, y0), (x0, y0 + half * 0.8)];

        public override void Main(double top, double bottom, double w, double detail = 0.35)
        {
            var len = bottom - top;
            for (var t = 0.4; t < 0.72; t += 0.08) S.Tube(w * 0.3, top + len * t, w * 1.05, top + len * (t + 0.04), Math.Max(0.5 * U, w * 0.05), w * 0.2, Metal.Bright, 0.7);
            Plate(S.Rise(S.Body(Along(Profile, top, bottom, w)), w * 0.4, Math.Max(1.2 * U, w * 0.24)), Unit(w), detail);
            Mark(top, bottom, w);
            var ridge = S.Rise(S.Body((0.02 * w, top + len * 0.08), (w * 0.24, top + len * 0.36), (w * 0.34, top + len * 0.7), (w * 0.2, top + len * 0.94)), w * 0.62, w * 0.2, Metal.Dark, 1.45);
            S.Rim(ridge, 1.2 * U, 0.7 * U, 0.6 * U);
            for (var t = 0.42; t < 0.86; t += 0.11) S.Rise(S.Shape(true, (0.02 * w, top + len * (t + 0.05)), (w * 0.6, top + len * (t - 0.03)), (w * 0.62, top + len * t), (0.02 * w, top + len * (t + 0.09))), w * 0.66, w * 0.05, Metal.Steel, 1.15);
            S.Rise(S.Shape(false, (w * 0.3, top + len * 0.5), (w * 0.74, top + len * 0.46), (w * 0.7, top + len * 0.6), (w * 0.34, top + len * 0.62)), w * 0.56, 0.5 * U, Metal.Bright, 0.8);
            S.Tube(-w * 0.42, top + len * 0.4, -w * 0.42, top + len * 0.18, 0.45 * U, w * 0.5, Metal.Bright, 0.9);
        }

        protected override void Mark(double top, double bottom, double w)
        {
            var len = bottom - top;
            S.Color(S.Shape(true, (0, top), (w * 0.3, top + len * 0.13), (w * 0.4, top + len * 0.3), (w * 0.14, top + len * 0.2)));
            foreach (var t in new[] { 0.66, 0.73, 0.8 }) S.Color(S.Shape(true, (w * 0.5, top + len * t), (w * 1.2, top + len * (t + 0.03)), (w * 1.2, top + len * (t + 0.055)), (w * 0.5, top + len * (t + 0.025))));
        }

        public override void Bridge(double cx, double y, double half, double len, double h)
        {
            S.Rise(S.Shape(cx > 0, (cx - half * 0.3, y - len * 1.3), (cx + half * 0.3, y - len * 1.3), (cx + half * 1.1, y + len * 0.3), (cx + half * 0.6, y + len), (cx - half * 0.6, y + len), (cx - half * 1.1, y + len * 0.3)), h + half * 0.4, half * 0.4, Metal.Dark, 1.5);
            S.Light(S.Shape(cx > 0, (cx - half * 0.2, y - len), (cx + half * 0.2, y - len), (cx + half * 0.6, y - len * 0.1), (cx - half * 0.6, y - len * 0.1)), Metal.Lamp, 1.0);
            S.Tube(cx + half * 0.5, y + len * 0.5, cx + half * 1.3, y + len * 1.5, 0.45 * U, h + half * 0.6, Metal.Bright);
        }

        public override void Nozzle(double x, double y, double r)
        {
            S.Tube(x, y - r * 4.2, x, y - r * 0.8, r * 0.85, r * 0.5, Metal.Steel, 0.8);
            for (var k = 1.4; k < 4; k += 0.9) S.Rise(S.Box(x, y - r * k, y - r * k + Math.Max(U, r * 0.25), r * 1.1), r * 1.5, 0.4 * U, Metal.Dark, 1.7);
            S.Rise(S.Shape(x > 0, (x - r * 0.8, y - r * 1.4), (x + r * 0.8, y - r * 1.4), (x + r * 1.25, y), (x - r * 1.25, y)), r * 1.1, r * 0.3, Metal.Dark, 1.3);
            S.Scorch(S.Box(x, y - r * 2, y, r * 1.2), 1, r * 0.7);
            S.Light(S.Box(x, y - Math.Max(1.3 * U, r * 0.4), y + U, r), Metal.Flare, 1.8);
            Jets(x, y - 0.4 * U, r * 1.05);
        }

        public override void Turret(double x, double y, double r, double h, int barrels = 2)
        {
            S.Rise(S.Disc(x, y, r), h, r * 0.3, Metal.Dark, 1.2);
            foreach (var k in new[] { -0.5, 0.0, 0.5 }) Gun(x + k * r, y - r * 0.3, r * (2.3 - Math.Abs(k)), Math.Max(0.45 * U, r * 0.1), h + r * 0.4);
            S.Rise(S.Shape(x > 0, (x - r * 0.4, y - r), (x + r * 0.4, y - r), (x + r * 1.1, y + r * 0.6), (x, y + r * 0.9), (x - r * 1.1, y + r * 0.6)), h + r * 0.75, r * 0.4, Metal.Steel, 1.1);
        }

        public override void Sponson(double x, double y, double r, double h)
        {
            if (x > 0) S.Rise(S.Shape(true, (x - r * 3, y + r * 1.4), (x, y - r * 1.1), (x + r * 1.2, y - r * 0.3), (x + r * 0.5, y + r * 1.1), (x - r * 3, y + r * 2.4)), h, r * 0.4, Metal.Steel, 0.9);
        }

        public override void Flank(double dx, double top, double bottom, double w, double h)
        {
            var len = bottom - top;
            foreach (var t in new[] { 0.3, 0.42, 0.62, 0.74 }) S.Tube(dx - w * 2.4, top + len * (t + 0.08), dx, top + len * t, Math.Max(0.6 * U, w * 0.12), h * 0.4, Metal.Dark, 1.5);
            Plate(S.Rise(S.Shape(true, (dx + w * 0.7, top - len * 0.12), (dx + w * 1.05, top + len * 0.3), (dx + w * 0.8, top + len * 0.56), (dx + w * 1.15, bottom - len * 0.16), (dx + w * 0.5, bottom), (dx - w * 0.6, bottom), (dx - w * 0.9, top + len * 0.5), (dx - w * 0.5, top + len * 0.12)), h, w * 0.45), Math.Max(3.6 * U, w * 0.6), 0.5);
            S.Rise(S.Shape(true, (dx + w * 0.3, top + len * 0.2), (dx + w * 0.5, top + len * 0.7), (dx - w * 0.4, top + len * 0.8), (dx - w * 0.3, top + len * 0.35)), h * 1.3, w * 0.25, Metal.Dark, 1.6);
            foreach (var t in new[] { 0.1, 0.18, 0.26 }) S.Color(S.Shape(true, (dx - w, top + len * (t + 0.03)), (dx + w * 1.3, top + len * t), (dx + w * 1.3, top + len * (t + 0.03)), (dx - w, top + len * (t + 0.06))));
        }

        public override void Wing(double root, double y, double span, double depth, double h)
        {
            var blade = S.Rise(S.Shape(true, (root * 0.4, y + depth * 0.3), (span * 0.62, y - depth * 0.1), (span, y - depth * 0.75), (span * 0.94, y + depth * 0.1), (span * 0.7, y + depth * 0.62), (span * 0.62, y + depth * 0.52), (span * 0.5, y + depth * 0.84), (root * 0.4, y + depth)), h * 0.8, h * 0.4, Metal.Steel, 0.95);
            Plate(blade, Math.Max(3.6 * U, depth * 0.2), 0.3);
            S.Tube(root * 0.6, y + depth * 0.62, span * 0.88, y - depth * 0.12, Math.Max(0.6 * U, h * 0.2), h * 0.7, Metal.Dark, 1.6);
            S.Color(S.Shape(true, (span * 0.78, y - depth * 0.35), (span * 1.05, y - depth * 0.9), (span * 0.95, y + depth * 0.12), (span * 0.85, y + depth * 0.2)));
        }

        public override void Prong(double dx, double top, double bottom, double w, double h)
        {
            var len = bottom - top;
            Plate(S.Rise(S.Shape(true, (dx - w * 0.5, top - len * 0.02), (dx + w * 0.6, top + len * 0.3), (dx + w * 1.2, top + len * 0.62), (dx + w * 0.8, bottom), (dx - w, bottom), (dx - w * 0.2, top + len * 0.42)), h, w * 0.5), Math.Max(3.6 * U, w * 0.7), 0.3);
            for (var t = 0.45; t < 0.85; t += 0.14) S.Rise(S.Shape(true, Blade(dx + w * 0.7, top + len * t, dx + w * 1.7, top + len * (t - 0.1), w * 0.3)), h * 0.9, w * 0.15, Metal.Bright, 0.8);
            S.Color(S.Box(dx, top - len * 0.03, top + len * 0.2, w));
        }

        public override void Canopy(double y, double r)
        {
            var z = S.TopAt(0, y);
            S.Rise(S.Body((r * 0.1, y - r * 2.4), (r * 0.9, y + r * 0.6), (r * 0.4, y + r * 1.4)), z + r * 0.6, r * 0.5, Metal.Dark, 1.4);
            S.Light(S.Body((r * 0.06, y - r * 1.9), (r * 0.6, y + r * 0.4), (r * 0.2, y + r * 0.8)), Metal.Lamp, 0.85);
        }

        protected override void Launcher(double x, double from, double to, double r)
        {
            foreach (var k in new[] { -0.55, 0.55 })
            {
                S.Tube(x + k * r, from + (k > 0 ? r * 1.4 : 0), x + k * r, to, r * 0.52, r * 0.9, Metal.Steel, 1.0);
                S.Color(S.Box(x + k * r, from + (k > 0 ? r * 1.4 : 0), from + r * (k > 0 ? 2.4 : 1), r * 0.5));
            }
            for (var y = from + r * 3; y < to; y += r * 2.6) S.Rise(S.Box(x, y, y + Math.Max(U, r * 0.4), r * 1.2), r * 1.7, 0.4 * U, Metal.Dark, 1.6);
        }

        protected override void Ram(double h)
        {
            foreach (var (x, top, k) in new[] { (0.12, -1.0, 0.14), (0.34, -0.78, 0.13), (0.56, -0.5, 0.12) })
            {
                S.Rise(S.Shape(true, ((x - k * 0.7) * h, top * h), ((x + k) * h, (top + 0.4) * h), ((x + k * 0.8) * h, (top + 0.68) * h), ((x - k) * h, (top + 0.64) * h)), 0.36 * h, 0.08 * h, Metal.Bright, 0.85);
                S.Color(S.Box(x * h, (top + 0.42) * h, (top + 0.5) * h, k * h));
            }
        }

        protected override void Shield(double h)
        {
            for (var i = 0; i < 4; i++)
            {
                var (x, y) = (0.12 + i * 0.22, -0.98 + i * i * 0.07);
                Plate(S.Rise(S.Shape(true, ((x - 0.14) * h, y * h), ((x + 0.12) * h, (y + 0.02) * h), ((x + 0.17) * h, (y + 0.36) * h), ((x - 0.1) * h, (y + 0.42) * h)), (0.36 - i * 0.03) * h, 0.03 * h, i % 2 == 0 ? Metal.Steel : Metal.Bright, i % 2 == 0 ? 1 : 0.75), 0.1 * h, 0.3);
            }
            foreach (var y in new[] { -0.84, -0.72 }) S.Color(S.Shape(true, (0, y * h), (0.5 * h, (y + 0.1) * h), (0.5 * h, (y + 0.15) * h), (0, (y + 0.05) * h)));
        }

        protected override void Regalia(double h, double w, double flank, double pod)
        {
            foreach (var (y, k) in new[] { (-0.62, 1.5), (-0.4, 1.9), (-0.18, 2.3) })
            {
                var fin = S.Rise(S.Shape(true, (w * 0.4, h * (y + 0.12)), (w * k, h * (y - 0.16)), (w * k * 0.86, h * (y + 0.05)), (w * 0.4, h * (y + 0.24))), w * 0.5, w * 0.14, Metal.Steel, 1.08);
                S.Rim(fin, w * 0.06, 0.8 * U, 0.6 * U);
                S.Color(S.Shape(true, (w * k * 0.7, h * (y - 0.08)), (w * k, h * (y - 0.16)), (w * k * 0.86, h * (y + 0.05)), (w * k * 0.68, h * (y + 0.08))));
            }
            foreach (var y in new[] { 0.36, 0.56, 0.76 }) S.Tube(w * 0.3, h * y, flank, h * (y - 0.1), w * 0.07, w * 0.5, Metal.Bright, 0.7);
            S.Light(S.Box(w * 0.55, h * 0.3, h * 0.8, w * 0.04), Metal.Lamp, 1.1);
        }

        protected override (double X, double Y)[] Facets => [(0.03, -1), (0.16, -0.5), (0.3, -0.1), (0.94, -0.56), (0.8, 0.16), (0.5, 0.42), (0.62, 0.86), (0.3, 0.7), (0.0, 0.88)];
    }

    sealed partial class Gem(Slab s, int seed) : Yard(s, seed)
    {
        protected override (double X, double T)[] Profile => [(0.02, 0), (0.62, 0.2), (0.94, 0.5), (0.7, 0.8), (0.34, 1)];

        public override void Plate(Slab.Zone a, double unit, double detail = 0.35) => S.Rim(a, 1.3 * U, 0.7 * U, 0.5 * U);

        void Crystal(double cx, double y0, double cy, double y1, double half, double z, double shade = 1, double lean = 0, Metal m = Metal.Steel)
        {
            var (tip, foot) = (cx + lean * (y0 - cy), cx + lean * (y1 - cy));
            var stone = S.Rise(S.Shape(cx > 0, (tip, y0), (cx + half, cy - (cy - y0) * 0.36), (cx + half * 0.94, cy + (y1 - cy) * 0.4), (foot, y1), (cx - half * 0.94, cy + (y1 - cy) * 0.4), (cx - half, cy - (cy - y0) * 0.36)), z, half, m, shade);
            Plate(stone, half);
            S.Shade(S.Shape(cx > 0, (tip, y0), (cx + half, cy - (cy - y0) * 0.36), (cx + half * 0.94, cy + (y1 - cy) * 0.4), (cx + half * 0.12, cy)), 0.7);
            S.Shade(S.Shape(cx > 0, (tip, y0), (cx - half, cy - (cy - y0) * 0.36), (cx + half * 0.12, cy)), 1.35);
            S.Light(S.Bar(tip * 0.9 + cx * 0.1, y0 + (cy - y0) * 0.3, cx + half * 0.12, cy, Math.Max(0.45 * U, half * 0.05)), Metal.Lamp, 1.2);
            S.Light(S.Bar(cx + half * 0.12, cy, foot, y1 - (y1 - cy) * 0.35, Math.Max(0.45 * U, half * 0.04)), Metal.Lamp, 0.8);
        }

        public override void Main(double top, double bottom, double w, double detail = 0.35)
        {
            var len = bottom - top;
            Crystal(w * 0.66, top + len * 0.34, top + len * 0.6, top + len * 0.92, w * 0.34, w * 0.36, 0.85, -0.22);
            Crystal(w * 0.44, top + len * 0.14, top + len * 0.44, top + len * 0.82, w * 0.36, w * 0.5, 1.0, -0.1);
            var core = S.Rise(S.Body((0.02 * w, top), (w * 0.4, top + len * 0.26), (w * 0.52, top + len * 0.52), (w * 0.36, top + len * 0.86), (0.02 * w, bottom)), w * 0.8, w * 0.52, Metal.Steel, 1.1);
            Plate(core, w * 0.4);
            Mark(top, bottom, w);
            S.Shade(S.Shape(true, (0.01, top + len * 0.02), (w * 0.4, top + len * 0.26), (w * 0.52, top + len * 0.52), (0.01, top + len * 0.4)), 0.78);
            S.Light(S.Body((0.01, top + len * 0.36), (w * 0.1, top + len * 0.5), (0.01, top + len * 0.68)), Metal.Lamp, 1.5);
            S.Light(S.Bar(0, top + len * 0.1, 0, bottom - len * 0.12, Math.Max(0.45 * U, w * 0.025)), Metal.Lamp, 1.1);
        }

        protected override void Mark(double top, double bottom, double w)
        {
            var len = bottom - top;
            S.Color(S.Body((0.01, top), (w * 0.3, top + len * 0.19), (0.01, top + len * 0.27)), 0.9);
            S.Color(S.Shape(true, (w * 0.36, top + len * 0.72), (w * 0.8, top + len * 0.7), (w * 0.6, top + len * 0.86), (w * 0.3, top + len * 0.88)), 0.8);
        }

        public override void Bridge(double cx, double y, double half, double len, double h)
        {
            S.Rise(S.Shape(cx > 0, (cx, y - len * 1.4), (cx + half, y - len * 0.1), (cx, y + len), (cx - half, y - len * 0.1)), h + half * 0.9, half * 0.8, Metal.Bright, 1.0);
            S.Light(S.Shape(cx > 0, (cx, y - len * 0.9), (cx + half * 0.4, y - len * 0.1), (cx, y + len * 0.5), (cx - half * 0.4, y - len * 0.1)), Metal.Lamp, 1.5);
        }

        public override void Nozzle(double x, double y, double r)
        {
            foreach (var k in new[] { -0.75, 0.0, 0.75 }) S.Rise(S.Shape(x > 0 || k > 0, (x + k * r, y - r * 3.4), (x + (k + 0.55) * r, y - r * 1.4), (x + (k * 1.3 + 0.2) * r, y - r * 0.1), (x + (k * 1.3 - 0.2) * r, y - r * 0.1), (x + (k - 0.55) * r, y - r * 1.4)), r * (1.2 - Math.Abs(k) * 0.4), r * 0.5, Metal.Dark, 1.8);
            S.Light(S.Shape(x > 0, (x, y - r * 1.7), (x + r * 0.7, y), (x - r * 0.7, y)), Metal.Flare, 1.5);
            Jets(x, y - 0.4 * U, r * 0.7);
        }

        public override void Turret(double x, double y, double r, double h, int barrels = 2)
        {
            S.Rise(S.Shape(x > 0, (x, y - r * 1.2), (x + r, y), (x, y + r * 1.2), (x - r, y)), h, r * 0.3, Metal.Dark, 1.6);
            S.Rise(S.Shape(x > 0, (x, y - r * 2.5), (x + r * 0.5, y), (x, y + r), (x - r * 0.5, y)), h + r * 0.9, r * 0.45, Metal.Bright, 0.95);
            S.Light(S.Shape(x > 0, (x, y - r * 2.4), (x + r * 0.16, y - r * 0.4), (x, y + r * 0.3), (x - r * 0.16, y - r * 0.4)), Metal.Lamp, 1.5);
        }

        public override void Sponson(double x, double y, double r, double h)
        {
            if (x > 0) Crystal(x - r * 0.8, y - r * 2.2, y, y + r * 2, r * 1.8, h, 0.9);
        }

        public override void Flank(double dx, double top, double bottom, double w, double h)
        {
            var len = bottom - top;
            S.Light(S.Rise(S.Bar(dx - w * 2, top + len * 0.6, dx, top + len * 0.5, Math.Max(0.6 * U, w * 0.12)), h * 0.4, 0.5 * U, Metal.Dark), Metal.Lamp, 0.7);
            Crystal(dx - w * 0.5, top + len * 0.3, top + len * 0.64, bottom, w * 0.7, h * 0.9, 0.85, 0.06);
            Crystal(dx + w * 0.45, top + len * 0.12, top + len * 0.5, bottom - len * 0.1, w * 0.65, h * 1.1, 0.95, -0.05);
            Crystal(dx, top - len * 0.1, top + len * 0.36, top + len * 0.8, w * 0.72, h * 1.5, 1.08);
            S.Color(S.Shape(true, (dx, top - len * 0.12), (dx + w * 0.7, top + len * 0.18), (dx - w * 0.7, top + len * 0.18)), 0.9);
        }

        public override void Wing(double root, double y, double span, double depth, double h)
        {
            foreach (var (k, t, z) in new[] { (1.0, 0.66, 0.9), (0.76, 0.36, 1.0), (0.52, 0.1, 1.1) })
            {
                var (ex, ey) = (span * k, y + depth * (t + 0.5));
                var shard = S.Rise(S.Shape(true, (root * 0.4, y + depth * (t - 0.12)), (ex * 0.7, y + depth * (t + 0.02)), (ex, ey), (ex * 0.6, y + depth * (t + 0.34)), (root * 0.4, y + depth * (t + 0.24))), h * z, h * 0.8, Metal.Steel, 0.8 + z * 0.2);
                Plate(shard, depth * 0.1);
                S.Light(S.Bar(root * 0.9, y + depth * (t + 0.08), ex * 0.92, ey - depth * 0.06, 0.45 * U), Metal.Lamp, 1.1);
                S.Color(S.Shape(true, (ex * 0.8, y + depth * (t + 0.1)), (ex * 1.02, ey + depth * 0.02), (ex * 0.72, y + depth * (t + 0.44))), 0.9);
            }
        }

        public override void Prong(double dx, double top, double bottom, double w, double h)
        {
            var len = bottom - top;
            Crystal(dx + w * 0.4, top + len * 0.32, top + len * 0.7, bottom, w * 0.8, h * 0.9, 0.85);
            Crystal(dx, top, top + len * 0.56, bottom, w * 0.9, h * 1.3, 1.05);
        }

        public override void Canopy(double y, double r)
        {
            var z = S.TopAt(0, y);
            S.Rise(S.Body((0.01, y - r * 2), (r * 0.9, y), (0.01, y + r * 1.6)), z + r * 0.7, r * 0.8, Metal.Bright);
            S.Light(S.Body((0.01, y - r * 1.2), (r * 0.45, y), (0.01, y + r * 0.8)), Metal.Lamp, 1.6);
        }

        protected override void Launcher(double x, double from, double to, double r)
        {
            Crystal(x, from - r, (from + to) / 2, to, r * 1.1, r * 1.7);
            S.Light(S.Disc(x, from + r * 0.9, r * 0.34), Metal.Lamp, 1.6);
        }

        protected override void Dish(double x, double y, double r)
        {
            for (var i = 0; i < 6; i++)
            {
                var a = i * Math.PI / 3 + 0.3;
                var (c, q) = (Math.Cos(a), Math.Sin(a));
                S.Rise(S.Shape(true, (x + c * r * 1.05, y + q * r * 1.05), (x + (c * 0.5 - q * 0.26) * r, y + (q * 0.5 + c * 0.26) * r), (x + c * r * 0.2, y + q * r * 0.2), (x + (c * 0.5 + q * 0.26) * r, y + (q * 0.5 - c * 0.26) * r)), r * 0.4, r * 0.2, Metal.Steel, 0.85 + i % 2 * 0.3);
            }
            S.Rise(S.Disc(x, y, r * 0.3), r * 0.6, r * 0.28, Metal.Bright);
            S.Light(S.Disc(x, y, r * 0.18), Metal.Lamp, 1.7);
        }

        protected override void Ram(double h)
        {
            Crystal(0.5 * h, -0.62 * h, -0.2 * h, 0.12 * h, 0.13 * h, 0.26 * h, 0.85, -0.3);
            Crystal(0.28 * h, -0.86 * h, -0.36 * h, 0.12 * h, 0.16 * h, 0.34 * h, 0.95, -0.16);
            Plate(S.Rise(S.Body((0.01, -h), (0.22 * h, -0.42 * h), (0.16 * h, 0.1 * h), (0.01, 0.2 * h)), 0.46 * h, 0.2 * h, Metal.Bright), 0.1 * h);
            S.Light(S.Bar(0, -0.86 * h, 0, 0.02 * h, 0.014 * h), Metal.Lamp, 1.4);
        }

        protected override void Shield(double h)
        {
            foreach (var (x, y, k) in new[] { (0.82, -0.5, 0.13), (0.6, -0.74, 0.17), (0.32, -0.9, 0.19) }) Crystal(x * h, (y - 0.12) * h, (y + 0.12) * h, (y + 0.52) * h, k * h, 0.3 * h, 0.95, -x * 0.5);
            Plate(S.Rise(S.Body((0.01, -h), (0.22 * h, -0.8 * h), (0.16 * h, -0.4 * h), (0.01, -0.26 * h)), 0.38 * h, 0.2 * h, Metal.Steel, 1.1), 0.1 * h);
            S.Light(S.Bar(0, -0.9 * h, 0, -0.4 * h, 0.014 * h), Metal.Lamp, 1.4);
        }

        protected override void Regalia(double h, double w, double flank, double pod)
        {
            foreach (var (x, y, k) in new[] { (1.5, 0.1, 0.24), (1.24, -0.16, 0.28), (0.98, -0.42, 0.3) }) Crystal(w * x, h * (y - 0.3), h * y, h * (y + 0.34), w * k, w * 0.62, 0.95, -0.12);
            foreach (var y in new[] { 0.34, 0.54, 0.74 })
            {
                S.Rise(S.Shape(true, (w * 0.3, h * (y - 0.08)), (w * 0.66, h * y), (w * 0.3, h * (y + 0.1)), (w * 0.12, h * y)), w * 1.02, w * 0.2, Metal.Bright, 0.9);
                S.Light(S.Bar(w * 0.2, h * y, w * 0.56, h * y, w * 0.02), Metal.Lamp, 1.4);
            }
        }

        protected override (double X, double Y)[] Facets => [(0.02, -1), (0.2, -0.56), (0.12, -0.3), (0.52, -0.34), (0.42, 0.0), (0.86, 0.2), (0.6, 0.5), (0.44, 0.92), (0.2, 0.64), (0.02, 0.9)];
    }

    sealed partial class Hive(Slab s, int seed) : Yard(s, seed)
    {
        protected override (double X, double T)[] Profile => [(0.4, 0), (0.62, 0.06), (0.6, 0.18), (0.34, 0.24), (0.74, 0.32), (0.72, 0.42), (0.4, 0.47), (0.98, 0.56), (1.04, 0.72), (0.78, 0.88), (0.3, 1)];

        public override void Plate(Slab.Zone a, double unit, double detail = 0.35)
        {
            S.Rim(a, 1.5 * U, 0.9 * U, 0.8 * U);
            S.Scales(a, Math.Max(4.5 * U, unit * 1.3), 0.25, Math.Max(0.8 * U, unit * 0.14), 0, 0);
        }

        void Limb(double x0, double y0, double x1, double y1, double x2, double y2, double r, double h)
        {
            S.Tube(x0, y0, x1, y1, r, h, Metal.Dark, 1.5);
            S.Tube(x1, y1, x2, y2, r * 0.7, h * 0.9, Metal.Dark, 1.8);
            S.Dome(x1, y1, r * 1.35, h, 0.8, Metal.Steel, 1.1);
        }

        void Eye(double x, double y, double r, double z)
        {
            S.Dome(x, y, r * 1.25, z, 0.6, Metal.Dark, 1.2);
            S.Light(S.Disc(x, y, r * 0.95), Metal.Lamp, 0.85);
            S.Light(S.Disc(x - r * 0.2, y - r * 0.3, r * 0.35), Metal.Lamp, 1.7);
            if (r > 2.4 * U) for (var k = -0.6; k < 0.9; k += 0.5) S.Sink(S.Bar(x - r, y + k * r, x + r, y + (k + 0.15) * r, 0.35 * U), 0.4 * U, Metal.Dark);
        }

        public override void Main(double top, double bottom, double w, double detail = 0.35)
        {
            var len = bottom - top;
            var limb = Math.Max(0.7 * U, w * 0.09);
            foreach (var (t, k, d) in new[] { (0.3, 1.5, -0.12), (0.38, 1.75, 0.04), (0.46, 1.6, 0.2) }) Limb(w * 0.4, top + len * t, w * k * 0.8, top + len * (t + d * 0.4 - 0.02), w * k, top + len * (t + d + 0.06), limb, w * 0.2);
            Plate(S.Swell(S.Smooth((w * 0.02, top + len * 0.42), (w * 0.78, top + len * 0.5), (w * 1.04, top + len * 0.68), (w * 0.72, top + len * 0.9), (w * 0.1, bottom)), w * 0.6, w * 0.8), w * 0.4);
            for (var t = 0.56; t < 0.92; t += 0.09)
            {
                var half = w * (0.98 - Math.Pow((t - 0.66) * 2.4, 2));
                S.Rise(S.Shape(true, (0.01, top + len * (t + 0.01)), (half, top + len * (t - 0.022)), (half, top + len * (t - 0.004)), (0.01, top + len * (t + 0.034))), w * 0.62, 0.6 * U, Metal.Dark, 1.0);
            }
            S.Color(S.Shape(true, Slab.Curve((w * 0.3, top + len * 0.56), (w * 0.85, top + len * 0.6), (w * 0.8, top + len * 0.74), (w * 0.4, top + len * 0.78))), 0.85);
            Plate(S.Swell(S.Smooth((w * 0.02, top + len * 0.2), (w * 0.6, top + len * 0.27), (w * 0.72, top + len * 0.37), (w * 0.4, top + len * 0.48), (w * 0.02, top + len * 0.5)), w * 0.7, w * 0.55, Metal.Steel, 1.08), w * 0.3);
            Plate(S.Swell(S.Smooth((w * 0.02, top + len * 0.04), (w * 0.42, top + len * 0.05), (w * 0.6, top + len * 0.14), (w * 0.34, top + len * 0.24), (w * 0.02, top + len * 0.26)), w * 0.62, w * 0.45, Metal.Dark, 1.5), w * 0.3);
            foreach (var t in new[] { 0.6, 0.7, 0.8 }) S.Light(S.Disc(w * 0.2, top + len * t, Math.Max(0.7 * U, w * 0.08)), Metal.Lamp, 1.0);
            Eye(w * 0.4, top + len * 0.13, Math.Max(1.3 * U, w * 0.17), w * 0.55);
            Mark(top, bottom, w);
        }

        protected override void Mark(double top, double bottom, double w)
        {
            var len = bottom - top;
            S.Tube(w * 0.24, top + len * 0.06, w * 0.38, top - len * 0.015, Math.Max(0.6 * U, w * 0.08), w * 0.4, Metal.Dark, 2);
            S.Tube(w * 0.38, top - len * 0.015, w * 0.1, top - len * 0.04, Math.Max(0.5 * U, w * 0.055), w * 0.4, Metal.Bright, 0.8);
        }

        public override void Bridge(double cx, double y, double half, double len, double h)
        {
            S.Swell(S.Shape(cx > 0, Slab.Curve((cx, y - len), (cx + half, y - len * 0.2), (cx + half * 0.7, y + len), (cx - half * 0.7, y + len), (cx - half, y - len * 0.2))), h + half * 0.6, half * 0.9, Metal.Steel, 1.15);
            foreach (var k in new[] { -0.4, 0.1, 0.6 }) S.Light(S.Disc(cx + half * (cx == 0 ? 0.3 : 0), y + len * k, Math.Max(0.7 * U, half * 0.16)), Metal.Lamp, 1.2);
        }

        public override void Nozzle(double x, double y, double r)
        {
            S.Swell(S.Shape(x > 0, Slab.Curve((x, y - r * 3), (x + r * 1.3, y - r * 1.7), (x + r * 0.8, y - r * 0.2), (x - r * 0.8, y - r * 0.2), (x - r * 1.3, y - r * 1.7))), r * 1.3, r * 1.1, Metal.Steel, 0.8);
            S.Dome(x, y - r * 0.6, r * 0.85, r * 0.8, 0.4, Metal.Dark, 1.3);
            S.Light(S.Disc(x, y - r * 0.4, r * 0.62), Metal.Flare, 1.3);
            S.Light(S.Box(x, y - Math.Max(U, r * 0.4), y + U, r * 0.5), Metal.Flare, 1.8);
            Jets(x, y - 0.4 * U, r * 0.6);
        }

        public override void Turret(double x, double y, double r, double h, int barrels = 2)
        {
            S.Dome(x, y, r * 1.1, h, 0.7, Metal.Steel, 0.95);
            foreach (var k in new[] { -0.45, 0.45 })
            {
                S.Tube(x + k * r, y - r * 0.4, x + k * r * 1.3, y - r * 1.4, Math.Max(0.5 * U, r * 0.2), h + r * 0.5, Metal.Dark, 1.8);
                S.Tube(x + k * r * 1.3, y - r * 1.4, x + k * r * 0.5, y - r * 2.2, Math.Max(0.45 * U, r * 0.13), h + r * 0.5, Metal.Bright, 0.8);
            }
            S.Light(S.Disc(x, y, Math.Max(0.8 * U, r * 0.36)), Metal.Lamp, 1.1);
        }

        public override void Sponson(double x, double y, double r, double h)
        {
            if (x > 0) Limb(x - r * 3, y + r * 0.6, x - r * 1.2, y - r * 0.6, x, y, r * 0.6, h * 0.8);
        }

        public override void Flank(double dx, double top, double bottom, double w, double h)
        {
            var len = bottom - top;
            foreach (var t in new[] { 0.24, 0.5, 0.76 }) Limb(dx - w * 2.2, top + len * (t + 0.05), dx - w * 1.1, top + len * (t - 0.04), dx, top + len * t, Math.Max(0.7 * U, w * 0.18), h * 0.5);
            foreach (var (a, b, k) in new[] { (0.62, 1.0, 0.8), (0.32, 0.7, 1.05), (0.0, 0.4, 0.9) })
            {
                var pod = S.Swell(S.Shape(true, Slab.Curve((dx, top + len * a), (dx + w * k, top + len * (a * 0.6 + b * 0.4)), (dx + w * k * 0.6, top + len * b), (dx - w * k * 0.6, top + len * b), (dx - w * k, top + len * (a * 0.6 + b * 0.4)))), h * (1 + 0.15 * k), w * 0.9);
                S.Scales(pod, Math.Max(4 * U, len * 0.05), 0.2, Math.Max(0.8 * U, w * 0.1), 0, 0);
                S.Light(S.Disc(dx + w * 0.3, top + len * (a * 0.5 + b * 0.5), Math.Max(0.8 * U, w * 0.16)), Metal.Lamp, 1.0);
            }
            S.Color(S.Shape(true, Slab.Curve((dx, top + len * 0.02), (dx + w * 0.7, top + len * 0.14), (dx, top + len * 0.2), (dx - w * 0.7, top + len * 0.14))), 0.9);
        }

        public override void Wing(double root, double y, double span, double depth, double h)
        {
            foreach (var (k, t) in new[] { (0.86, 0.5), (1.0, 0.0) })
            {
                var wing = S.Swell(S.Shape(true, Slab.Curve((root * 0.4, y + depth * t), (span * k * 0.55, y + depth * (t - 0.32)), (span * k, y + depth * (t + 0.02)), (span * k * 0.92, y + depth * (t + 0.4)), (span * k * 0.5, y + depth * (t + 0.44)), (root * 0.4, y + depth * (t + 0.24)))), h * 0.5, h * 0.35, Metal.Glass);
                S.Rim(wing, 0.9 * U, 0.8 * U, 0.4 * U);
                foreach (var (a, b) in new[] { (0.94, 0.02), (0.88, 0.3), (0.6, 0.36) }) S.Tube(root * 0.6, y + depth * (t + 0.1), span * k * a, y + depth * (t + b), Math.Max(0.45 * U, h * 0.09), h * 0.55, Metal.Steel, 1.1);
                S.Tube(root * 0.5, y + depth * (t + 0.02), span * k * 0.6, y + depth * (t - 0.26), Math.Max(0.5 * U, h * 0.13), h * 0.6, Metal.Dark, 1.6);
                S.Color(S.Disc(span * k * 0.86, y + depth * (t + 0.1), depth * 0.1), 0.9);
            }
        }

        public override void Prong(double dx, double top, double bottom, double w, double h)
        {
            var len = bottom - top;
            var jaw = S.Swell(S.Shape(true, Slab.Curve((dx - w * 1.1, top), (dx + w * 0.5, top + len * 0.08), (dx + w * 1.4, top + len * 0.4), (dx + w * 0.9, bottom), (dx - w * 0.8, bottom), (dx + w * 0.3, top + len * 0.46), (dx - w * 0.1, top + len * 0.2))), h, w * 0.8, Metal.Dark, 1.7);
            S.Scales(jaw, Math.Max(4 * U, len * 0.08), 0.4, Math.Max(0.8 * U, w * 0.12), 0, 0);
            foreach (var t in new[] { 0.24, 0.36, 0.48 }) S.Rise(S.Shape(true, (dx + w * 0.3, top + len * t), (dx - w * 0.5, top + len * (t + 0.03)), (dx + w * 0.3, top + len * (t + 0.07))), h * 0.8, w * 0.1, Metal.Bright, 0.9);
        }

        public override void Canopy(double y, double r)
        {
            var z = S.TopAt(0, y);
            Eye(r * 0.85, y - r * 0.3, Math.Max(1.2 * U, r * 0.8), z - r * 0.1);
        }

        protected override void Launcher(double x, double from, double to, double r)
        {
            for (var y = from + r; y < to; y += r * 1.7)
            {
                S.Dome(x, y, r * 1.02, r * 0.8, 0.8, Metal.Steel, 0.95);
                S.Light(S.Disc(x, y - r * 0.1, r * 0.4), Metal.Lamp, 0.9);
            }
        }

        protected override void Dish(double x, double y, double r)
        {
            S.Swell(S.Disc(x, y, r), r * 0.5, r * 0.5, Metal.Steel, 0.9);
            foreach (var (a, k) in new[] { (0.0, 0.0), (0.0, 0.58), (1.05, 0.58), (2.09, 0.58), (3.14, 0.58), (4.19, 0.58), (5.24, 0.58) })
            {
                S.Sink(S.Disc(x + Math.Cos(a) * k * r, y + Math.Sin(a) * k * r, r * 0.25), r * 0.3, Metal.Void);
                S.Light(S.Disc(x + Math.Cos(a) * k * r, y + Math.Sin(a) * k * r, r * 0.16), Metal.Lamp, 1.1);
            }
        }

        protected override void Ram(double h)
        {
            var horn = S.Swell(S.Smooth((0.06 * h, -h), (0.12 * h, -0.8 * h), (0.34 * h, -0.5 * h), (0.5 * h, -0.2 * h), (0.3 * h, 0.08 * h), (0.0, 0.1 * h)), 0.44 * h, 0.24 * h, Metal.Dark, 1.8);
            S.Scales(horn, 0.1 * h, 0.4, 0.02 * h, 0, 0);
            foreach (var (x, y) in new[] { (0.44, -0.62), (0.64, -0.36) }) S.Swell(S.Shape(true, Slab.Curve((x * h, y * h), ((x + 0.06) * h, (y + 0.2) * h), ((x - 0.1) * h, (y + 0.46) * h), ((x - 0.2) * h, (y + 0.38) * h), ((x - 0.04) * h, (y + 0.18) * h))), 0.3 * h, 0.08 * h, Metal.Bright, 0.85);
            Eye(0.2 * h, -0.2 * h, 0.06 * h, 0.4 * h);
        }

        protected override void Shield(double h)
        {
            var shell = S.Swell(S.Smooth((0.0, -h), (0.5 * h, -0.94 * h), (0.86 * h, -0.62 * h), (0.94 * h, -0.2 * h), (0.6 * h, -0.36 * h), (0.0, -0.44 * h)), 0.4 * h, 0.3 * h);
            S.Scales(shell, 0.16 * h, 0.3, 0.03 * h, 0, 0);
            S.Sink(S.Bar(0, -h, 0, -0.4 * h, 0.8 * U), U, Metal.Dark);
            foreach (var (x, y) in new[] { (0.24, -0.78), (0.52, -0.68), (0.34, -0.56), (0.74, -0.46) }) S.Color(S.Disc(x * h, y * h, 0.075 * h), 0.95);
        }

        protected override void Regalia(double h, double w, double flank, double pod)
        {
            foreach (var y in new[] { -0.56, -0.34, -0.12 }) Limb(w * 0.6, h * y, w * 1.5, h * (y - 0.1), w * 1.9, h * (y + 0.1), w * 0.11, w * 0.4);
            foreach (var (x, y, k) in new[] { (0.62, 0.42, 0.22), (0.86, 0.58, 0.2), (0.6, 0.72, 0.21), (0.9, 0.32, 0.17) })
            {
                S.Dome(w * x, h * y, w * k, w * 0.5, 0.9, Metal.Steel, 0.9);
                S.Light(S.Disc(w * x, h * y, w * k * 0.5), Metal.Lamp, 0.9);
            }
            S.Swell(S.Shape(true, Slab.Curve((w * 0.2, -h * 0.99), (w * 1.1, -h * 0.94), (w * 1.24, -h * 0.76), (w * 0.8, -h * 0.68), (w * 0.86, -h * 0.84))), w * 0.6, w * 0.24, Metal.Dark, 1.8);
        }

        protected override (double X, double Y)[] Facets => [(0.1, -1), (0.24, -0.86), (0.18, -0.6), (0.34, -0.46), (0.3, -0.3), (0.9, -0.2), (0.96, 0.24), (0.5, 0.34), (0.42, 0.7), (0.0, 0.94)];
    }

    sealed partial class Engine(Slab s, int seed) : Yard(s, seed)
    {
        protected override (double X, double T)[] Profile => [(0.5, 0), (0.78, 0.07), (0.78, 0.36), (0.96, 0.42), (0.96, 0.84), (0.7, 0.94), (0.7, 1)];

        public override void Plate(Slab.Zone a, double unit, double detail = 0.35)
        {
            S.Rim(a, 1.4 * U, 0.7 * U, 0.6 * U);
            S.Rim(a, 1.4 * U + unit * 0.6, 0.6 * U, 0.5 * U);
        }

        void Halo(double x, double y, double r, double thick, double z, double glow = 1)
        {
            for (var i = 0; i < 8; i++)
            {
                var (a, b) = ((i + 0.1) * Math.PI / 4, (i + 0.9) * Math.PI / 4);
                for (var k = 0; k < 4; k++)
                {
                    var (p, q) = (a + (b - a) * k / 4, a + (b - a) * (k + 1) / 4);
                    if (x == 0 && Math.Cos((p + q) / 2) < 0) continue;
                    S.Rise(S.Bar(x + Math.Cos(p) * r, y + Math.Sin(p) * r, x + Math.Cos(q) * r, y + Math.Sin(q) * r, thick), z, thick * 0.35, Metal.Steel, 1.0);
                }
            }
            for (var i = 0; i < 32; i++)
            {
                var (p, q) = (i * Math.Tau / 32, (i + 1) * Math.Tau / 32);
                if (x == 0 && Math.Cos((p + q) / 2) < 0) continue;
                S.Light(S.Bar(x + Math.Cos(p) * r, y + Math.Sin(p) * r, x + Math.Cos(q) * r, y + Math.Sin(q) * r, Math.Max(0.45 * U, thick * 0.2)), Metal.Lamp, glow);
            }
        }

        static (double X, double Y)[] Hex(double cx, double cy, double r) => [.. Enumerable.Range(0, 6).Select(i => (cx + Math.Sin(i * Math.PI / 3) * r, cy - Math.Cos(i * Math.PI / 3) * r))];

        public override void Main(double top, double bottom, double w, double detail = 0.35)
        {
            var len = bottom - top;
            S.Rise(S.Box(0, top + len * 0.12, top + len * 0.92, w * 0.5), w * 0.2, 0.5 * U, Metal.Dark, 0.9);
            S.Light(S.Box(0, top + len * 0.05, top + len * 0.6, Math.Max(0.8 * U, w * 0.1)), Metal.Lamp, 1.25);
            var rail = S.Rise(S.Shape(true, (w * 0.24, top), (w * 0.62, top + len * 0.05), (w * 0.72, top + len * 0.34), (w * 0.94, top + len * 0.4), (w * 0.94, top + len * 0.86), (w * 0.66, bottom), (w * 0.2, bottom), (w * 0.2, top + len * 0.62), (w * 0.32, top + len * 0.54), (w * 0.32, top + len * 0.36), (w * 0.2, top + len * 0.3)), w * 0.5, w * 0.1);
            Plate(rail, w * 0.34);
            Mark(top, bottom, w);
            for (var t = 0.1; t < 0.32; t += 0.075) S.Rise(S.Box(0, top + len * t, top + len * t + Math.Max(U, len * 0.022), w * 0.34), w * 0.46, 0.4 * U, Metal.Bright, 0.75);
            var hub = S.Rise(S.Shape(false, Hex(0, top + len * 0.66, w * 0.62)), w * 0.72, w * 0.08, Metal.Steel, 1.1);
            S.Rim(hub, w * 0.14, 0.8 * U, 0.7 * U);
            Halo(0, top + len * 0.66, w * 0.36, w * 0.09, w * 0.84, 1.2);
            S.Sink(S.Disc(0, top + len * 0.66, w * 0.24), w * 0.2, Metal.Void);
            S.Light(S.Disc(0, top + len * 0.66, w * 0.15), Metal.Lamp, 1.6);
            foreach (var t in new[] { 0.48, 0.58, 0.68, 0.78 }) S.Light(S.Bar(w * 0.7, top + len * t, w * 0.86, top + len * t, 0.45 * U), Metal.Lamp, 0.9);
        }

        protected override void Mark(double top, double bottom, double w)
        {
            var len = bottom - top;
            S.Color(S.Box(w * 0.46, top + len * 0.03, top + len * 0.1, w * 0.3));
            S.Color(S.Box(w * 0.58, top + len * 0.86, top + len * 0.91, w * 0.4));
        }

        public override void Bridge(double cx, double y, double half, double len, double h)
        {
            var pad = S.Rise(S.Shape(cx > 0, Hex(cx, y, Math.Max(half, len) * 1.05)), h + half * 0.3, half * 0.1, Metal.Dark, 1.6);
            S.Rim(pad, U, 0.7 * U, 0.5 * U);
            S.Dome(cx, y, half * 0.72, h + half * 0.3, 0.8, Metal.Bright, 0.8);
            S.Light(S.Disc(cx, y - half * 0.1, half * 0.34), Metal.Lamp, 1.6);
        }

        public override void Nozzle(double x, double y, double r)
        {
            var body = S.Rise(S.Box(x, y - r * 3, y - r * 0.6, r * 1.2, r * 0.3), r * 1.2, r * 0.15, Metal.Steel, 0.9);
            S.Rim(body, U, 0.7 * U, 0.5 * U);
            S.Rise(S.Box(x, y - r, y, r * 1.05), r * 0.9, r * 0.12, Metal.Dark, 1.4);
            foreach (var k in new[] { 1.3, 1.8, 2.3 }) S.Light(S.Box(x, y - r * k, y - r * k + 0.8 * U, r * 0.8), Metal.Flare, 0.9);
            S.Light(S.Box(x, y - Math.Max(1.2 * U, r * 0.4), y + U, r * 0.85), Metal.Flare, 1.8);
            Jets(x, y - 0.4 * U, r * 0.85);
        }

        public override void Turret(double x, double y, double r, double h, int barrels = 2)
        {
            S.Rise(S.Shape(x > 0, Hex(x, y, r * 1.2)), h, r * 0.1, Metal.Dark, 1.4);
            foreach (var k in new[] { -0.36, 0.36 }) S.Rise(S.Box(x + k * r, y - r * 2.3, y + r * 0.6, r * 0.2), h + r * 0.6, r * 0.06, Metal.Steel, 1.05);
            S.Light(S.Box(x, y - r * 2.1, y - r * 0.4, Math.Max(0.45 * U, r * 0.12)), Metal.Lamp, 1.3);
            S.Dome(x, y, r * 0.62, h + r * 0.5, 0.7, Metal.Steel, 1.15);
            S.Light(S.Disc(x, y, Math.Max(0.7 * U, r * 0.22)), Metal.Lamp, 1.5);
        }

        public override void Sponson(double x, double y, double r, double h)
        {
            if (x <= 0) return;
            S.Rise(S.Box(x - r * 1.5, y - r * 0.4, y + r * 0.4, r * 1.6), h * 0.8, 0.5 * U, Metal.Dark, 1.4);
            S.Rise(S.Shape(true, Hex(x, y, r * 1.5)), h, r * 0.15, Metal.Steel, 0.95);
        }

        public override void Flank(double dx, double top, double bottom, double w, double h)
        {
            var len = bottom - top;
            foreach (var t in new[] { 0.3, 0.7 })
            {
                S.Rise(S.Box(dx - w * 1.4, top + len * (t - 0.03), top + len * (t + 0.03), w * 1.2), h * 0.6, 0.5 * U, Metal.Dark, 1.3);
                S.Light(S.Bar(dx - w * 2.2, top + len * t, dx - w * 0.8, top + len * t, 0.45 * U), Metal.Lamp, 0.8);
            }
            foreach (var k in new[] { -0.56, 0.56 }) Plate(S.Rise(S.Box(dx + k * w, top + (k < 0 ? len * 0.08 : 0), bottom - (k < 0 ? 0 : len * 0.08), w * 0.44, w * 0.18), h, w * 0.08), w * 0.3);
            S.Rise(S.Box(dx, top + len * 0.1, bottom - len * 0.1, w * 0.14), h * 0.5, 0.3 * U, Metal.Dark);
            S.Light(S.Box(dx, top + len * 0.12, bottom - len * 0.12, Math.Max(0.5 * U, w * 0.09)), Metal.Lamp, 1.2);
            var n = Math.Max(2, (int)Math.Round(len / (w * 3)));
            for (var i = 0; i < n; i++) S.Rise(S.Box(dx, top + len * (0.16 + 0.68 * i / (n - 1.0)) - w * 0.22, top + len * (0.16 + 0.68 * i / (n - 1.0)) + w * 0.22, w * 0.8, w * 0.1), h * 1.25, 0.5 * U, Metal.Steel, 1.12);
            S.Color(S.Box(dx + w * 0.56, top, top + len * 0.07, w * 0.44));
        }

        public override void Wing(double root, double y, double span, double depth, double h)
        {
            var c = y + depth * 0.5;
            S.Rise(S.Box((root * 0.5 + span) / 2, c - depth * 0.1, c + depth * 0.1, (span - root * 0.5) / 2), h * 0.6, 0.5 * U, Metal.Dark, 1.4);
            S.Light(S.Bar(root, c, span * 0.8, c, 0.5 * U), Metal.Lamp, 0.9);
            Plate(S.Rise(S.Box(span * 0.9, y - depth * 0.2, y + depth * 1.2, span * 0.1, span * 0.05), h * 1.1, h * 0.15), span * 0.08);
            Plate(S.Rise(S.Box(span * 0.62, y + depth * 0.1, y + depth * 0.9, span * 0.07, span * 0.03), h * 0.9, h * 0.12, Metal.Steel, 0.95), span * 0.06);
            S.Color(S.Box(span * 0.9, y + depth * 0.02, y + depth * 0.14, span * 0.1));
            S.Color(S.Box(span * 0.9, y + depth * 0.86, y + depth * 0.98, span * 0.1));
        }

        public override void Prong(double dx, double top, double bottom, double w, double h)
        {
            var len = bottom - top;
            Plate(S.Rise(S.Shape(true, (dx - w * 0.6, top), (dx + w * 0.8, top), (dx + w, top + len * 0.08), (dx + w, bottom), (dx - w * 0.6, bottom)), h, w * 0.1), w * 0.5);
            for (var t = 0.08; t < 0.9; t += 0.16) S.Light(S.Box(dx - w * 0.5, top + len * t, top + len * (t + 0.08), Math.Max(0.6 * U, w * 0.12)), Metal.Lamp, 1.2);
            S.Color(S.Box(dx, top + len * 0.02, top + len * 0.07, w));
        }

        public override void Canopy(double y, double r)
        {
            var z = S.TopAt(0, y);
            S.Dome(0, y, r * 1.1, double.IsNaN(z) ? r : z, 0.7, Metal.Dark, 1.6);
            S.Light(S.Disc(0, y - r * 0.1, r * 0.55), Metal.Lamp, 1.6);
        }

        protected override void Launcher(double x, double from, double to, double r)
        {
            var pod = S.Rise(S.Box(x, from, to, r * 1.05, r * 0.3), r * 1.5, r * 0.12);
            S.Rim(pod, U, 0.7 * U, 0.5 * U);
            S.Sink(S.Shape(true, Hex(x, from + r * 1.2, r * 0.7)), r * 0.6, Metal.Void);
            S.Light(S.Shape(true, Hex(x, from + r * 1.2, r * 0.34)), Metal.Lamp, 1.4);
            S.Light(S.Bar(x, from + r * 2.6, x, to - r, 0.45 * U), Metal.Lamp, 0.9);
        }

        protected override void Dish(double x, double y, double r)
        {
            S.Rise(S.Disc(x, y, r * 0.8), r * 0.16, r * 0.1, Metal.Dark, 1.0);
            Halo(x, y, r * 0.86, r * 0.14, r * 0.46, 1.4);
            Halo(x, y, r * 0.5, r * 0.09, r * 0.4, 1.1);
            S.Dome(x, y, r * 0.24, r * 0.4, 0.9, Metal.Bright);
            S.Light(S.Disc(x, y, r * 0.13), Metal.Lamp, 1.8);
        }

        protected override void Ram(double h)
        {
            Plate(S.Rise(S.Shape(true, (0.1 * h, -h), (0.34 * h, -0.86 * h), (0.6 * h, -0.4 * h), (0.6 * h, -0.02 * h), (0.34 * h, 0.04 * h), (0.1 * h, -0.2 * h)), 0.42 * h, 0.05 * h, Metal.Bright, 0.8), 0.14 * h);
            S.Rise(S.Box(0, -0.8 * h, 0.04 * h, 0.12 * h), 0.2 * h, 0.4 * U, Metal.Dark);
            S.Light(S.Box(0, -0.78 * h, -0.04 * h, 0.05 * h), Metal.Lamp, 1.4);
            foreach (var y in new[] { -0.6, -0.38, -0.16 }) S.Rise(S.Box(0, y * h, (y + 0.07) * h, 0.16 * h), 0.46 * h, 0.5 * U, Metal.Steel, 1.1);
        }

        protected override void Shield(double h)
        {
            foreach (var (x, y) in new[] { (0.62, -0.42), (0.78, -0.12), (0.0, -0.78), (0.32, -0.62), (0.32, -0.98), (0.62, -0.78) })
            {
                if (y < -0.9) continue;
                var tile = S.Rise(S.Shape(x > 0, Hex(x * h, y * h, 0.19 * h)), 0.34 * h, 0.02 * h, Metal.Steel, 1.0);
                S.Rim(tile, 0.035 * h, 0.8 * U, 0.6 * U);
                S.Light(S.Shape(x > 0, Hex(x * h, y * h, 0.05 * h)), Metal.Lamp, 1.3);
            }
            S.Color(S.Shape(false, Hex(0, -0.78 * h, 0.12 * h)), 0.8);
        }

        protected override void Regalia(double h, double w, double flank, double pod)
        {
            Halo(0, -h * 0.5, w * 1.45, w * 0.15, w * 0.6, 1.4);
            foreach (var y in new[] { -0.74, -0.26 }) S.Rise(S.Box(w * 0.7, h * y, h * (y + 0.03), w * 0.5), w * 0.52, 0.5 * U, Metal.Dark, 1.4);
            foreach (var y in new[] { 0.1, 0.42, 0.74 })
            {
                S.Rise(S.Box((w + flank) / 2, h * y, h * (y + 0.05), (flank - w) / 2 + pod * 0.6), w * 0.42, 0.5 * U, Metal.Steel, 0.95);
                S.Light(S.Bar(w * 0.9, h * (y + 0.025), flank, h * (y + 0.025), w * 0.02), Metal.Lamp, 1.1);
            }
            S.Color(S.Box(flank, h * 0.8, h * 0.84, pod));
        }

        protected override (double X, double Y)[] Facets => [(0.1, -1), (0.3, -0.8), (0.3, -0.16), (0.52, 0.02), (0.52, -0.3), (0.86, -0.1), (0.86, 0.66), (0.52, 0.86), (0.52, 0.5), (0.3, 0.5), (0.2, 0.86), (0.0, 0.86)];
    }
}
