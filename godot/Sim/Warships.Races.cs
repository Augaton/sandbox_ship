namespace SandboxShip.Sim;

public static partial class Warships
{
    sealed partial class Hammer(Slab s, int seed) : Yard(s, seed)
    {
        protected override (double X, double T)[] Profile => [(0.62, 0), (0.92, 0.02), (0.92, 0.15), (0.66, 0.17), (0.66, 0.34), (1, 0.38), (1, 0.62), (0.9, 0.64), (0.9, 0.7), (1, 0.72), (1, 0.92), (0.86, 0.94), (0.86, 1)];

        public override void Plate(Slab.Zone a, double unit, double detail = 0.35)
        {
            base.Plate(a, unit, detail);
            S.Rivets(a, 2.6 * U, 3.2 * U);
        }

        void Furnace(double x, double y, double half, double tall)
        {
            S.Sink(S.Box(x, y, y + tall, half), 1.4 * U, Metal.Void);
            for (var k = y + 0.8 * U; k < y + tall - 0.5 * U; k += 2 * U) S.Light(S.Box(x, k, k + U, half * 0.85), Metal.Flare, 0.95);
        }

        void Stack(double x, double y, double r, double h)
        {
            S.Rise(S.Disc(x, y, r), h, r * 0.3, Metal.Dark, 1.5);
            S.Sink(S.Disc(x, y, r * 0.68), r * 0.9, Metal.Void);
            S.Light(S.Disc(x, y, r * 0.42), Metal.Flare, 0.7);
            S.Scorch(S.Disc(x, y, r), 0.8, r * 0.4);
        }

        public override void Main(double top, double bottom, double w, double detail = 0.35)
        {
            var len = bottom - top;
            Plate(S.Rise(S.Body(Along(Profile, top, bottom, w)), w * 0.36, Math.Max(1.2 * U, w * 0.12)), Unit(w) * 1.1, detail);
            Mark(top, bottom, w);
            var side = Math.Max(0.6 * U, w * 0.05);
            foreach (var x in new[] { 0.79, 0.9 }) S.Tube(w * x, top + len * 0.42, w * x, top + len * 0.9, side, w * 0.36, Metal.Dark, 1.5);
            for (var y = top + len * 0.45; y < top + len * 0.88; y += Math.Max(4 * U, len * 0.1)) S.Rise(S.Box(w * 0.845, y, y + 1.6 * U, w * 0.13), w * 0.44, 0.5 * U);
            Plate(S.Rise(S.Box(0, top + len * 0.035, top + len * 0.14, w * 0.7, w * 0.08), w * 0.5, w * 0.08, Metal.Steel, 1.08), Unit(w), 0.2);
            foreach (var (a, b, k) in new[] { (0.16, 0.37, 0.5), (0.39, 0.66, 0.68), (0.68, 0.95, 0.68) })
                Plate(S.Rise(S.Box(0, top + len * a, top + len * b, w * k, w * 0.1), w * 0.56, Math.Max(U, w * 0.09), Metal.Steel, a > 0.6 ? 0.94 : 1.05), Unit(w), detail);
            var spine = S.Rise(S.Box(0, top + len * 0.2, top + len * 0.92, w * 0.2), w * 0.66, Math.Max(0.6 * U, w * 0.04), Metal.Dark, 1.2);
            S.Rim(spine, 1.2 * U, 0.8 * U, 0.6 * U);
            foreach (var t in new[] { 0.24, 0.5, 0.74 }) Furnace(0, top + len * t, w * 0.13, Math.Max(4 * U, len * 0.06));
            Stack(w * 0.5, top + len * 0.84, Math.Max(1.6 * U, w * 0.13), w * 0.78);
        }

        protected override void Mark(double top, double bottom, double w)
        {
            var len = bottom - top;
            S.Color(S.Box(w * 0.8, top + len * 0.03, top + len * 0.11, w * 0.14));
            S.Color(S.Box(w * 0.85, top + len * 0.39, top + len * 0.44, w * 0.2));
            Hazard(w * 0.85, top + len * 0.86, w * 0.14, Math.Max(2 * U, len * 0.03));
        }

        public override void Bridge(double cx, double y, double half, double len, double h)
        {
            Plate(S.Rise(S.Box(cx, y - len, y + len, half * 1.1), h, 0.6 * U, Metal.Steel, 1.05), Math.Max(3.6 * U, half), 0);
            S.Rise(S.Box(cx, y - len * 0.8, y + len * 0.35, half * 0.8), h + half * 0.5, 0.6 * U, Metal.Steel, 1.18);
            S.Light(S.Box(cx, y - len * 0.72, y - len * 0.72 + Math.Max(U, len * 0.09), half * 0.7), Metal.Lamp, 1.2);
            S.Rise(S.Box(cx, y - len * 0.45, y + len * 0.2, half * 0.5), h + half * 0.95, 0.6 * U, Metal.Dark, 1.5);
            S.Tube(cx - half * 0.9, y - len * 0.1, cx + half * 0.9, y - len * 0.1, Math.Max(0.5 * U, half * 0.08), h + half, Metal.Bright, 0.8);
            Stack(cx + (cx > 0 ? 0 : half * 0.45), y + len * 0.65, Math.Max(1.3 * U, half * 0.24), h + half * 0.8);
        }

        public override void Nozzle(double x, double y, double r)
        {
            var body = S.Rise(S.Box(x, y - r * 3.2, y - r * 0.9, r * 1.3), r * 1.15, r * 0.2, Metal.Steel, 0.85);
            S.Rivets(body, 1.4 * U, 2.6 * U);
            Furnace(x, y - r * 2.6, r * 0.8, r * 0.9);
            S.Rise(S.Box(x, y - r * 1.1, y, r * 1.05), r * 0.9, r * 0.25, Metal.Dark, 1.4);
            S.Scorch(S.Box(x, y - r * 1.2, y, r * 1.05), 0.8, r * 0.5);
            S.Sink(S.Box(x, y - r * 0.9, y, 0.45 * U), 0.8 * U);
            S.Light(S.Box(x, y - Math.Max(1.2 * U, r * 0.32), y + U, r * 0.82), Metal.Flare, 1.7);
            Jets(x, y - 0.4 * U, r * 0.85);
        }

        public override void Turret(double x, double y, double r, double h, int barrels = 2)
        {
            S.Rise(S.Box(x, y - r * 1.05, y + r * 1.05, r * 1.05, r * 0.25), h, r * 0.2, Metal.Dark, 1.2);
            for (var i = 0; i < barrels; i++) Gun(x + (i - (barrels - 1) / 2.0) * r * 0.75, y - r * 0.5, r * 1.9, Math.Max(0.6 * U, r * 0.2), h + r * 0.35);
            var house = S.Rise(S.Box(x, y - r * 0.8, y + r * 0.9, r * 0.85), h + r * 0.7, r * 0.12, Metal.Steel, 1.12);
            S.Rim(house, 1.1 * U, 0.7 * U, 0.6 * U);
        }

        public override void Flank(double dx, double top, double bottom, double w, double h)
        {
            var len = bottom - top;
            foreach (var t in new[] { 0.22, 0.5, 0.78 })
            {
                S.Rise(S.Box(dx - w * 1.1, top + len * (t - 0.045), top + len * (t + 0.045), w * 0.8), h * 0.6, h * 0.1, Metal.Dark, 1.2);
                S.Tube(dx - w * 1.9, top + len * (t + 0.07), dx - w * 0.6, top + len * (t + 0.07), Math.Max(0.6 * U, w * 0.09), h * 0.4, Metal.Bright, 0.7);
            }
            Plate(S.Rise(S.Box(dx, top, bottom, w, w * 0.22), h, w * 0.14), Math.Max(3.6 * U, w * 0.7), 0.3);
            var n = Math.Max(2, (int)Math.Round(len / (w * 3.2)));
            for (var i = 0; i < n; i++)
            {
                var (a, b) = (top + len * (0.07 + 0.88 * i / n), top + len * (0.07 + 0.88 * (i + 0.86) / n));
                var slab = S.Rise(S.Box(dx, a, b, w * 0.72), h * 1.28, w * 0.09, Metal.Steel, i % 2 == 0 ? 1.1 : 0.95);
                S.Rivets(slab, 1.5 * U, 3 * U);
            }
            S.Color(S.Box(dx, top, top + len * 0.055, w));
        }

        public override void Wing(double root, double y, double span, double depth, double h)
        {
            Plate(S.Rise(S.Shape(true, (root * 0.5, y), (span * 0.92, y + depth * 0.1), (span * 0.92, y + depth * 0.9), (root * 0.5, y + depth)), h * 0.7, h * 0.2, Metal.Steel, 0.9), Math.Max(3.6 * U, depth * 0.24), 0.2);
            foreach (var k in new[] { 0.3, 0.7 }) S.Tube(root * 0.6, y + depth * k, span * 0.9, y + depth * k, Math.Max(0.6 * U, h * 0.16), h * 0.6, Metal.Dark, 1.5);
            var tip = S.Rise(S.Box(span * 0.91, y - depth * 0.12, y + depth * 1.12, span * 0.09), h, h * 0.2);
            S.Rivets(tip, 1.4 * U, 3 * U);
            S.Color(S.Box(span * 0.91, y - depth * 0.02, y + depth * 0.2, span * 0.09));
            Furnace(span * 0.91, y + depth * 0.8, span * 0.05, depth * 0.2);
        }

        public override void Prong(double dx, double top, double bottom, double w, double h)
        {
            var len = bottom - top;
            Plate(S.Rise(S.Box(dx, top, bottom, w, w * 0.15), h, w * 0.18), Math.Max(3.6 * U, w * 0.8), 0.35);
            S.Rivets(S.Rise(S.Box(dx, top + len * 0.03, top + len * 0.2, w * 1.15), h * 1.2, w * 0.15, Metal.Dark, 1.5), 1.5 * U, 3 * U);
            S.Color(S.Box(dx, top + len * 0.24, top + len * 0.29, w));
        }

        public override void Canopy(double y, double r)
        {
            S.Rise(S.Box(0, y - r, y + r * 1.3, r * 1.2), S.TopAt(0, y) + r * 0.5, r * 0.25, Metal.Dark, 1.5);
            for (var k = -0.6; k < 0.8; k += 0.5) S.Light(S.Box(0, y + r * k, y + r * k + Math.Max(U, r * 0.24), r * 0.85), Metal.Lamp, 0.9);
        }

        protected override void Regalia(double h, double w, double flank, double pod)
        {
            var ram = S.Rise(S.Body((w * 0.5, -h), (w * 1.05, -h * 0.97), (w * 1.28, -h * 0.9), (w * 1.28, -h * 0.79), (w * 0.95, -h * 0.75), (0.0, -h * 0.77)), w * 0.62, w * 0.1, Metal.Dark, 1.75);
            Plate(ram, w * 0.3, 0.2);
            for (var x = 0.18; x < 1.2; x += 0.26) S.Rise(S.Box(w * x, -h * 0.985 + Math.Max(0, x - 0.5) * h * 0.08, -h * 0.9, w * 0.07), w * 0.72, w * 0.04, Metal.Bright, 0.8);
            Hazard(w * 0.8, -h * 0.82, w * 0.4, h * 0.03);
            var shoulder = S.Rise(S.Shape(true, (w * 0.7, -h * 0.2), (flank + pod * 1.3, -h * 0.12), (flank + pod * 1.3, h * 0.02), (w * 0.7, h * 0.06)), w * 0.5, w * 0.08, Metal.Steel, 0.92);
            Plate(shoulder, w * 0.3, 0.4);
            S.Color(S.Box(flank + pod * 0.9, -h * 0.2, h * 0.05, pod * 0.25));
            foreach (var k in new[] { 0.5, 0.62, 0.74 })
            {
                Stack(w * 0.84, h * k, w * 0.14, w * 0.85);
                Furnace(flank - pod * 0.1, h * (k + 0.02), pod * 0.42, h * 0.05);
            }
            S.Tube(w * 0.86, h * 0.1, w * 0.86, h * 0.44, w * 0.09, w * 0.5, Metal.Bright, 0.65);
        }

        protected override (double X, double Y)[] Facets => [(0.24, -1), (0.36, -0.88), (0.36, -0.3), (0.84, 0.2), (0.84, 0.72), (0.54, 0.72), (0.46, 0.92), (0.0, 0.86)];
    }

    sealed partial class Dagger(Slab s, int seed) : Yard(s, seed)
    {
        protected override (double X, double T)[] Profile => [(0.04, 0), (0.3, 0.1), (0.52, 0.22), (0.7, 0.36), (0.9, 0.55), (1, 0.72), (0.94, 0.86), (0.7, 0.95), (0.6, 1)];

        public override void Plate(Slab.Zone a, double unit, double detail = 0.35)
        {
            S.Rim(a, 1.5 * U, 0.8 * U, 0.5 * U);
            S.Panels(a, unit * 3.2, unit * 4.6, 0.7 * U, 0.45 * U, 2.2 * U, Salt++);
        }

        (double X, double Y)[] Leaf(double cx, double top, double bottom, double half, double belly = 0.6) =>
            [(cx, top), (cx + half * 0.55, top + (bottom - top) * belly * 0.4), (cx + half, top + (bottom - top) * belly), (cx + half * 0.6, bottom), (cx - half * 0.6, bottom), (cx - half, top + (bottom - top) * belly), (cx - half * 0.55, top + (bottom - top) * belly * 0.4)];

        Slab.Zone Spear(double cx, double top, double bottom, double half, double belly = 0.6) => S.Shape(cx > 0, Slab.Curve(Leaf(cx, top, bottom, half, belly)));

        public override void Main(double top, double bottom, double w, double detail = 0.35)
        {
            var len = bottom - top;
            var hull = S.Swell(S.Smooth(Along(Profile, top, bottom, w)), w * 0.42, w * 0.42);
            Plate(hull, Unit(w));
            if (w > 9 * U) S.Trace(hull, w * 0.13 + U, 0.8 * U, top + len * 0.3, top + len * 0.86, Metal.Lamp, 0.75);
            Mark(top, bottom, w);
            var deck = S.Swell(S.Smooth(Along(Profile, top + len * 0.12, bottom - len * 0.06, w * 0.56)), w * 0.6, w * 0.3, Metal.Steel, 1.08);
            S.Rim(deck, 1.4 * U, 0.8 * U, 0.6 * U);
            S.Rise(Spear(0, top + len * 0.3, bottom - len * 0.03, w * 0.17), w * 0.74, w * 0.12, Metal.Dark, 1.25);
            S.Rise(Spear(0, top + len * 0.36, bottom - len * 0.06, Math.Max(U, w * 0.06)), w * 0.86, w * 0.06, Metal.Steel, 1.12);
            foreach (var t in new[] { 0.6, 0.7 }) S.Sink(S.Bar(w * 0.34, top + len * t, w * 0.46, top + len * (t + 0.07), Math.Max(0.6 * U, w * 0.035)), U, Metal.Dark);
        }

        protected override void Mark(double top, double bottom, double w)
        {
            var len = bottom - top;
            S.Color(S.Body((0.0, top), (w * 0.34, top + len * 0.11), (0.0, top + len * 0.15)), 0.95);
            S.Color(S.Shape(true, (w * 0.6, top + len * 0.56), (w * 1.1, top + len * 0.7), (w * 1.1, top + len * 0.76), (w * 0.6, top + len * 0.62)));
        }

        public override void Bridge(double cx, double y, double half, double len, double h)
        {
            S.Swell(Spear(cx, y - len * 1.3, y + len, half, 0.62), h + half * 0.35, half * 0.6, Metal.Steel, 1.12);
            S.Rise(Spear(cx, y - len * 0.85, y + len * 0.6, half * 0.55, 0.6), h + half * 0.75, half * 0.4, Metal.Dark, 1.3);
            S.Light(Spear(cx, y - len * 0.7, y + len * 0.1, half * 0.36, 0.7), Metal.Glass);
            S.Light(S.Bar(cx, y + len * 0.25, cx, y + len * 0.5, Math.Max(0.6 * U, half * 0.08)), Metal.Lamp, 1.4);
        }

        public override void Nozzle(double x, double y, double r)
        {
            S.Swell(S.Shape(x > 0, Slab.Curve((x - r * 0.7, y - r * 3.4), (x + r * 0.7, y - r * 3.4), (x + r * 1.05, y - r * 1.8), (x + r * 1.1, y - r * 0.4), (x - r * 1.1, y - r * 0.4), (x - r * 1.05, y - r * 1.8))), r * 1.1, r * 0.9, Metal.Dark, 1.9);
            S.Rise(S.Box(x, y - r * 0.75, y, r * 1.15, r * 0.15), r * 0.9, r * 0.3, Metal.Dark, 1.2);
            S.Scorch(S.Box(x, y - r * 1.2, y, r * 1.2), 0.6, r * 0.5);
            S.Light(S.Box(x, y - Math.Max(1.4 * U, r * 0.42), y + U, r * 0.95), Metal.Flare, 1.8);
            S.Light(S.Bar(x, y - r * 2.6, x, y - r * 1.5, Math.Max(0.5 * U, r * 0.1)), Metal.Flare, 1.1);
            Jets(x, y - 0.4 * U, r * 0.95);
        }

        public override void Sponson(double x, double y, double r, double h)
        {
            if (x <= 0) return;
            S.Swell(S.Shape(true, Slab.Curve((x - r * 2.6, y - r * 2.4), (x, y - r * 1.4), (x + r * 1.1, y), (x, y + r * 1.4), (x - r * 2.6, y + r * 1.2))), h, r * 0.8, Metal.Steel, 0.95);
        }

        public override void Turret(double x, double y, double r, double h, int barrels = 2)
        {
            S.Swell(S.Disc(x, y, r * 1.1), h + r * 0.2, r * 0.5, Metal.Dark, 1.3);
            var apart = barrels > 2 ? r * 0.55 : r * 0.36;
            Gun(x + apart, y - r * 0.2, r * 2.4, Math.Max(0.5 * U, r * 0.12), h + r * 0.4);
            Gun(x - apart, y - r * 0.2, r * 2.4, Math.Max(0.5 * U, r * 0.12), h + r * 0.4);
            S.Swell(Spear(x, y - r * 1.3, y + r * 1.1, r * 0.72, 0.65), h + r * 0.85, r * 0.5, Metal.Steel, 1.15);
            S.Light(S.Bar(x, y - r * 0.2, x, y + r * 0.6, Math.Max(0.5 * U, r * 0.09)), Metal.Lamp, 1.2);
        }

        public override void Flank(double dx, double top, double bottom, double w, double h)
        {
            var len = bottom - top;
            S.Swell(S.Shape(true, (dx - w * 2, top + len * 0.5), (dx, top + len * 0.36), (dx, top + len * 0.84), (dx - w * 2, top + len * 0.8)), h * 0.55, h * 0.4, Metal.Dark, 1.2);
            var hull = S.Swell(Spear(dx, top - len * 0.04, bottom, w * 1.04, 0.6), h, w * 0.75);
            Plate(hull, Math.Max(3.6 * U, w * 0.6));
            S.Trace(hull, w * 0.2 + U, 0.8 * U, top + len * 0.3, top + len * 0.85, Metal.Lamp, 0.9);
            S.Swell(Spear(dx, top + len * 0.16, bottom - len * 0.08, w * 0.42), h * 1.3, w * 0.3, Metal.Steel, 1.1);
            S.Color(S.Box(dx, top - len * 0.05, top + len * 0.07, w), 0.95);
        }

        public override void Wing(double root, double y, double span, double depth, double h)
        {
            var blade = S.Swell(S.Shape(true, (root * 0.4, y - depth * 0.35), (span * 0.45, y + depth * 0.16), (span * 0.8, y + depth * 0.66), (span, y + depth * 1.3), (span * 0.78, y + depth * 1.02), (span * 0.5, y + depth * 0.86), (root * 0.4, y + depth * 0.95)), h * 0.75, h * 0.8);
            Plate(blade, Math.Max(3.6 * U, depth * 0.24));
            S.Light(S.Bar(root * 1.3, y + depth * 0.45, span * 0.76, y + depth * 0.84, 0.5 * U), Metal.Lamp, 1.0);
            S.Color(S.Shape(true, (span * 0.8, y + depth * 0.66), (span, y + depth * 1.3), (span * 0.78, y + depth * 1.02)), 0.95);
        }

        public override void Prong(double dx, double top, double bottom, double w, double h)
        {
            var len = bottom - top;
            var arm = S.Swell(S.Shape(true, Slab.Curve((dx - w * 0.7, top), (dx + w * 0.3, top + len * 0.22), (dx + w, top + len * 0.6), (dx + w * 0.9, bottom), (dx - w, bottom), (dx - w, top + len * 0.3))), h, w * 0.7);
            Plate(arm, Math.Max(3.6 * U, w * 0.7));
            S.Light(S.Bar(dx - w * 0.6, top + len * 0.16, dx - w * 0.6, bottom - len * 0.2, 0.5 * U), Metal.Lamp, 1.1);
            S.Color(S.Box(dx, top - w, top + len * 0.12, w * 1.2), 0.95);
        }

        public override void Canopy(double y, double r)
        {
            var z = S.TopAt(0, y);
            S.Swell(Spear(0, y - r * 2.6, y + r * 2, r * 0.95, 0.6), z + r * 0.7, r * 0.7, Metal.Dark, 1.3);
            S.Light(Spear(0, y - r * 2.2, y + r * 1.2, r * 0.62, 0.65), Metal.Glass);
        }

        protected override void Launcher(double x, double from, double to, double r)
        {
            var pod = S.Swell(S.Shape(true, Slab.Curve((x - r * 0.75, from), (x + r * 0.75, from), (x + r, from + r * 2), (x + r, to - r * 2), (x + r * 0.5, to), (x - r * 0.5, to), (x - r, to - r * 2), (x - r, from + r * 2))), r * 1.5, r * 0.9);
            S.Rim(pod, r * 0.35, 0.7 * U, 0.5 * U);
            S.Light(S.Bar(x, from + r * 3, x, to - r * 3, 0.5 * U), Metal.Lamp, 1.0);
            S.Color(S.Box(x, from + r * 1.4, from + r * 2, r));
            S.Sink(S.Disc(x, from + r * 0.6, r * 0.52), r * 0.8, Metal.Void);
        }

        protected override void Dish(double x, double y, double r)
        {
            S.Swell(S.Disc(x, y, r), r * 0.36, r * 0.2, Metal.Steel, 1.05);
            S.Sink(S.Disc(x, y, r * 0.8), r * 0.4, Metal.Void);
            S.Rise(S.Bar(x, y - r * 0.78, x, y + r * 0.78, r * 0.09), r * 0.32, r * 0.05);
            S.Rise(S.Bar(x - r * 0.78, y, x + r * 0.78, y, r * 0.09), r * 0.32, r * 0.05);
            S.Swell(S.Disc(x, y, r * 0.34), r * 0.5, r * 0.3, Metal.Steel, 1.15);
            S.Trace(S.Disc(x, y, r), r * 0.1, 0.9 * U, -1e9, 1e9, Metal.Lamp, 1.2);
            S.Light(S.Disc(x, y, r * 0.14), Metal.Lamp, 1.7);
        }

        protected override void Ram(double h)
        {
            var lance = S.Swell(S.Smooth((0.0, -h), (0.08 * h, -0.7 * h), (0.2 * h, -0.34 * h), (0.4 * h, 0.0), (0.3 * h, 0.12 * h), (0.0, 0.02 * h)), 0.42 * h, 0.2 * h, Metal.Bright, 0.95);
            S.Rim(lance, 0.05 * h, 0.8 * U, 0.6 * U);
            foreach (var (x, top) in new[] { (0.27, -0.66), (0.48, -0.4) })
            {
                S.Swell(S.Shape(true, (x * h, top * h), ((x + 0.1) * h, (top + 0.36) * h), ((x + 0.08) * h, (top + 0.62) * h), ((x - 0.12) * h, (top + 0.56) * h), ((x - 0.05) * h, (top + 0.3) * h)), 0.26 * h, 0.09 * h);
                S.Color(S.Box(x * h, top * h, (top + 0.12) * h, 0.1 * h), 0.95);
            }
            S.Light(S.Bar(0, -0.62 * h, 0, -0.14 * h, 0.018 * h), Metal.Lamp, 1.5);
        }

        protected override void Shield(double h)
        {
            var arc = S.Swell(S.Smooth((0.0, -h), (0.4 * h, -0.93 * h), (0.74 * h, -0.7 * h), (0.97 * h, -0.14 * h), (0.78 * h, -0.34 * h), (0.5 * h, -0.58 * h), (0.0, -0.66 * h)), 0.32 * h, 0.14 * h);
            Plate(arc, 0.09 * h);
            S.Trace(arc, 0.07 * h, 0.022 * h, -2 * h, -0.3 * h, Metal.Lamp, 1.3);
            S.Color(S.Shape(true, (0.84 * h, -0.5 * h), (0.99 * h, -0.1 * h), (0.8 * h, -0.34 * h)), 0.95);
        }

        protected override void Regalia(double h, double w, double flank, double pod)
        {
            foreach (var (y, span, k) in new[] { (-0.5, 1.75, 0.5), (-0.24, 2.05, 0.6) })
            {
                var blade = S.Swell(S.Shape(true, (w * 0.4, h * (y - 0.12)), (w * span * 0.7, h * (y + 0.05)), (w * span, h * (y + 0.24)), (w * span * 0.72, h * (y + 0.16)), (w * 0.4, h * (y + 0.14))), w * k, w * 0.2, Metal.Steel, 1.08);
                S.Rim(blade, w * 0.05, 0.8 * U, 0.6 * U);
                S.Light(S.Bar(w * 0.8, h * (y + 0.05), w * span * 0.82, h * (y + 0.175), w * 0.022), Metal.Lamp, 1.2);
                S.Color(S.Shape(true, (w * span * 0.82, h * (y + 0.1)), (w * span, h * (y + 0.24)), (w * span * 0.8, h * (y + 0.2))), 0.95);
            }
            foreach (var x in new[] { 0.36, 0.6 })
            {
                S.Rise(Spear(w * x, h * (x == 0.36 ? 0.4 : 0.5), h * 0.95, w * 0.075), w * (1.0 - x * 0.3), w * 0.07, Metal.Steel, 1.15);
                S.Light(S.Bar(w * x, h * 0.62, w * x, h * 0.88, w * 0.02), Metal.Lamp, 1.3);
            }
            S.Swell(Spear(flank, -h * 0.16, h * 0.9, pod * 0.3, 0.7), pod * 1.0, pod * 0.25, Metal.Dark, 1.4);
        }

        protected override (double X, double Y)[] Facets => [(0.02, -1), (0.12, -0.5), (0.4, 0.1), (0.9, 0.86), (0.6, 0.66), (0.34, 0.9), (0.0, 0.74)];
    }

    sealed partial class Ray(Slab s, int seed) : Yard(s, seed)
    {
        protected override (double X, double T)[] Profile => [(0.22, 0), (0.46, 0.05), (0.5, 0.14), (0.66, 0.26), (1, 0.42), (1.08, 0.55), (0.88, 0.7), (0.56, 0.82), (0.5, 0.92), (0.42, 1)];

        public override void Plate(Slab.Zone a, double unit, double detail = 0.35)
        {
            S.Rim(a, 1.8 * U, 1.1 * U, 0.8 * U);
            S.Scales(a, Math.Max(5 * U, unit * 1.6), 0.55, Math.Max(U, unit * 0.22), 0, 0);
        }

        void Eyes(double x, double y, double r, double top)
        {
            foreach (var (dx, dy, k) in new[] { (0.0, 0.0, 1.0), (0.7, -1.5, 0.6), (0.1, -2.5, 0.42) })
            {
                S.Dome(x + r * dx, y + r * dy, r * k * 1.25, top, 0.7, Metal.Dark, 1.3);
                S.Light(S.Disc(x + r * dx, y + r * dy, r * k * 0.72), Metal.Lamp, 1.0);
                S.Light(S.Disc(x + r * dx, y + r * dy - r * k * 0.2, r * k * 0.3), Metal.Lamp, 1.8);
            }
        }

        public override void Main(double top, double bottom, double w, double detail = 0.35)
        {
            var len = bottom - top;
            var step = Math.Max(6 * U, len * 0.085);
            var hull = S.Swell(S.Smooth(Along(Profile, top, bottom, w)), w * 0.42, w * 0.6);
            S.Scales(hull, step, 0.6, Math.Max(U, w * 0.09), 0, 0);
            Mark(top, bottom, w);
            var back = S.Swell(S.Smooth(Along(Profile, top + len * 0.05, bottom - len * 0.04, w * 0.6)), w * 0.62, w * 0.4, Metal.Steel, 1.12);
            S.Scales(back, step, -0.5, Math.Max(U, w * 0.09), 1.0, w * 0.5);
            var n = Math.Max(4, (int)(len / Math.Max(5 * U, w * 0.42)));
            for (var i = 0; i < n; i++)
            {
                var t = (i + 0.5) / n;
                var r = w * (0.09 + 0.1 * Math.Sin(Math.PI * Math.Pow(t, 0.8)));
                S.Swell(S.Shape(false, Slab.Curve((0, top + len * (0.1 + 0.84 * t) - r * 1.3), (r, top + len * (0.1 + 0.84 * t) + r * 0.5), (0, top + len * (0.1 + 0.84 * t) + r * 0.9), (-r, top + len * (0.1 + 0.84 * t) + r * 0.5))), w * 0.78, r * 0.8, Metal.Dark, 1.5);
            }
        }

        protected override void Mark(double top, double bottom, double w)
        {
            var len = bottom - top;
            S.Color(S.Shape(true, Slab.Curve((w * 0.8, top + len * 0.36), (w * 1.12, top + len * 0.52), (w * 0.85, top + len * 0.72), (w * 0.96, top + len * 0.54))), 0.9);
        }

        public override void Bridge(double cx, double y, double half, double len, double h)
        {
            S.Swell(S.Shape(cx > 0, Slab.Curve((cx, y - len * 1.1), (cx + half, y - len * 0.2), (cx + half * 0.6, y + len), (cx - half * 0.6, y + len), (cx - half, y - len * 0.2))), h + half * 0.5, half * 0.9, Metal.Dark, 1.5);
            if (cx == 0) Eyes(half * 0.32, y - len * 0.45, Math.Max(1.2 * U, half * 0.22), h + half * 0.45);
            else Eyes(cx, y - len * 0.4, half * 0.25, h + half * 0.45);
        }

        public override void Nozzle(double x, double y, double r)
        {
            S.Swell(S.Shape(x > 0, Slab.Curve((x, y - r * 3.6), (x + r * 1.1, y - r * 2), (x + r * 1.25, y - r * 0.9), (x + r * 0.8, y), (x - r * 0.8, y), (x - r * 1.25, y - r * 0.9), (x - r * 1.1, y - r * 2))), r * 1.2, r, Metal.Dark, 1.45);
            for (var k = 0; k < 4; k++) S.Sink(S.Bar(x + (x > 0 ? -r : 0), y - r * (1 + k * 0.55), x + r, y - r * (1 + k * 0.55), 0.45 * U), 0.9 * U);
            S.Light(S.Disc(x, y - r * 0.3, r * 0.62), Metal.Flare, 1.1);
            S.Light(S.Box(x, y - Math.Max(U, r * 0.3), y + U, r * 0.6), Metal.Flare, 1.8);
            Jets(x, y - 0.4 * U, r * 0.65);
        }

        public override void Sponson(double x, double y, double r, double h)
        {
            if (x <= 0) return;
            var pad = S.Swell(S.Shape(true, Slab.Curve((x - r * 2.6, y - r * 1.2), (x, y - r * 1.5), (x + r * 1.3, y - r * 0.2), (x + r * 0.4, y + r * 1.3), (x - r * 2.6, y + r * 2))), h, r, Metal.Steel, 0.95);
            S.Scales(pad, Math.Max(4 * U, r * 0.9), 0.4, U, 0, 0);
        }

        public override void Turret(double x, double y, double r, double h, int barrels = 2)
        {
            S.Dome(x, y, r * 1.15, h, 0.4, Metal.Dark, 1.3);
            var len = r * 2.1;
            S.Tube(x, y, x, y - len, Math.Max(0.7 * U, r * 0.3), h + r * 0.3, Metal.Dark, 1.7);
            for (var k = 0.5; k < 1; k += 0.22) S.Tube(x - r * 0.38, y - len * k, x + r * 0.38, y - len * k, Math.Max(0.4 * U, r * 0.08), h + r * 0.4, Metal.Steel);
            S.Swell(S.Shape(x > 0, Slab.Curve((x, y - r * 1.05), (x + r * 0.85, y - r * 0.1), (x + r * 0.5, y + r), (x - r * 0.5, y + r), (x - r * 0.85, y - r * 0.1))), h + r * 0.9, r * 0.8, Metal.Steel, 1.15);
            S.Light(S.Disc(x, y, Math.Max(0.8 * U, r * 0.2)), Metal.Lamp, 1.3);
        }

        public override void Flank(double dx, double top, double bottom, double w, double h)
        {
            var len = bottom - top;
            foreach (var t in new[] { 0.25, 0.45, 0.65 }) S.Swell(S.Shape(true, Slab.Curve((dx - w * 2.2, top + len * (t + 0.04)), (dx - w, top + len * (t - 0.05)), (dx, top + len * (t - 0.06)), (dx, top + len * (t + 0.05)), (dx - w, top + len * (t + 0.05)), (dx - w * 2.2, top + len * (t + 0.11)))), h * 0.55, h * 0.5, Metal.Dark, 1.4);
            var hull = S.Swell(S.Shape(true, Slab.Curve((dx - w * 0.45, top - len * 0.02), (dx + w * 0.4, top + len * 0.06), (dx + w * 0.95, top + len * 0.24), (dx + w * 1.18, top + len * 0.5), (dx + w * 0.75, bottom - len * 0.14), (dx + w * 0.3, bottom), (dx - w * 0.5, bottom), (dx - w, bottom - len * 0.2), (dx - w, top + len * 0.2))), h, w * 0.95);
            S.Scales(hull, Math.Max(5 * U, len * 0.09), 0.3, Math.Max(U, w * 0.14), 0, 0);
            foreach (var t in new[] { 0.3, 0.48, 0.66 }) S.Light(S.Bar(dx - w * 0.5, top + len * t, dx - w * 0.72, top + len * (t + 0.05), Math.Max(0.6 * U, w * 0.07)), Metal.Lamp, 1.1);
            S.Color(S.Shape(true, (dx + w * 0.7, top + len * 0.26), (dx + w * 1.3, top + len * 0.5), (dx + w * 0.7, top + len * 0.7), (dx + w * 0.9, top + len * 0.48)), 0.9);
        }

        public override void Wing(double root, double y, double span, double depth, double h)
        {
            var fin = S.Swell(S.Shape(true, Slab.Curve((root * 0.4, y - depth * 0.4), (span * 0.55, y - depth * 0.24), (span * 0.92, y + depth * 0.16), (span, y + depth * 0.86), (span * 0.8, y + depth * 0.48), (span * 0.66, y + depth * 0.86), (span * 0.5, y + depth * 0.58), (span * 0.36, y + depth * 1.02), (root * 0.4, y + depth * 1.05))), h * 0.75, h * 0.9);
            S.Rim(fin, 1.8 * U, U, 0.7 * U);
            foreach (var (x, t) in new[] { (0.97, 0.7), (0.66, 0.74), (0.38, 0.88) }) S.Tube(root * 0.8, y + depth * 0.1, span * x, y + depth * t, Math.Max(0.5 * U, h * 0.13), h * 0.62, Metal.Dark, 1.6);
            S.Color(S.Shape(true, (span * 0.82, y - depth * 0.05), (span * 1.1, y + depth * 0.3), (span, y + depth * 0.9), (span * 0.86, y + depth * 0.4)), 0.9);
        }

        public override void Prong(double dx, double top, double bottom, double w, double h)
        {
            var len = bottom - top;
            var horn = S.Swell(S.Shape(true, Slab.Curve((dx - w * 0.7, top), (dx + w * 0.7, top + len * 0.14), (dx + w * 1.35, top + len * 0.45), (dx + w * 0.8, bottom), (dx - w, bottom), (dx - w * 0.1, top + len * 0.5), (dx + w * 0.1, top + len * 0.24))), h, w * 0.8);
            S.Scales(horn, Math.Max(4 * U, len * 0.09), 0.5, Math.Max(U, w * 0.14), 0, 0);
            S.Shade(S.Box(dx, top - w, top + len * 0.14, w * 1.4), 1.35);
        }

        public override void Canopy(double y, double r) => Eyes(r * 0.55, y - r * 0.5, Math.Max(1.1 * U, r * 0.42), S.TopAt(0, y) + r * 0.1);

        protected override void Launcher(double x, double from, double to, double r)
        {
            var pod = S.Swell(S.Shape(true, Slab.Curve((x - r * 0.6, from), (x + r * 0.6, from), (x + r * 1.05, from + r * 2.6), (x + r * 0.95, to - r * 3), (x + r * 0.2, to + r), (x - r * 0.2, to + r), (x - r * 0.95, to - r * 3), (x - r * 1.05, from + r * 2.6))), r * 1.5, r);
            S.Scales(pod, Math.Max(4 * U, r * 1.7), 0.5, Math.Max(U, r * 0.3), 0, 0);
            S.Sink(S.Disc(x, from + r * 0.5, r * 0.55), r * 0.8, Metal.Void);
            S.Light(S.Disc(x, from + r * 0.5, r * 0.26), Metal.Lamp, 0.8);
            S.Light(S.Disc(x, from + r * 2.6, Math.Max(0.8 * U, r * 0.22)), Metal.Lamp, 1.2);
        }

        protected override void Dish(double x, double y, double r)
        {
            S.Swell(S.Disc(x, y, r), r * 0.4, r * 0.35, Metal.Dark, 1.5);
            S.Sink(S.Disc(x, y, r * 0.72), r * 0.12);
            for (var i = 0; i < 8; i++)
            {
                var (a, b) = (i * Math.Tau / 8, i * Math.Tau / 8 + 0.55);
                S.Tube(x + Math.Cos(a) * r * 0.3, y + Math.Sin(a) * r * 0.3, x + Math.Cos(b) * r * 0.94, y + Math.Sin(b) * r * 0.94, r * 0.075, r * 0.3, Metal.Steel, 1.2);
            }
            S.Dome(x, y, r * 0.4, r * 0.28, 0.7, Metal.Dark, 1.4);
            S.Light(S.Disc(x, y, r * 0.24), Metal.Lamp, 1.0);
            S.Light(S.Disc(x, y, r * 0.1), Metal.Lamp, 1.9);
        }

        protected override void Ram(double h)
        {
            var jaw = S.Swell(S.Shape(true, Slab.Curve((0.1 * h, -0.98 * h), (0.42 * h, -0.8 * h), (0.62 * h, -0.4 * h), (0.5 * h, 0.06 * h), (0.16 * h, 0.1 * h), (0.32 * h, -0.36 * h), (0.24 * h, -0.7 * h))), 0.3 * h, 0.16 * h);
            S.Scales(jaw, 0.13 * h, 0.4, 0.04 * h, 0, 0);
            foreach (var y in new[] { -0.7, -0.52, -0.34 }) S.Rise(S.Shape(true, (0.1 * h, y * h), (0.34 * h, (y - 0.03) * h), (0.36 * h, (y + 0.09) * h)), 0.22 * h, 0.04 * h, Metal.Bright, 0.95);
            var skull = S.Swell(S.Smooth((0.0, -0.62 * h), (0.16 * h, -0.42 * h), (0.24 * h, -0.1 * h), (0.0, 0.08 * h)), 0.4 * h, 0.2 * h, Metal.Steel, 1.1);
            S.Scales(skull, 0.12 * h, -0.5, 0.035 * h, 0, 0);
            Eyes(0.08 * h, -0.36 * h, 0.04 * h, 0.38 * h);
        }

        protected override void Shield(double h)
        {
            var shell = S.Swell(S.Smooth((0.0, -0.94 * h), (0.36 * h, -h), (0.76 * h, -0.8 * h), (0.98 * h, -0.4 * h), (0.86 * h, -0.02 * h), (0.74 * h, -0.3 * h), (0.44 * h, -0.46 * h), (0.0, -0.4 * h)), 0.36 * h, 0.26 * h);
            foreach (var a in new[] { 0.0, 0.17, 0.34, 0.52, 0.7 }) S.Sink(S.Bar(a * h, -1.05 * h + a * a * 0.4 * h, a * 0.85 * h, -0.2 * h, 0.7 * U), 1.3 * U);
            foreach (var a in new[] { 0.085, 0.255, 0.43, 0.61 }) S.Light(S.Disc(a * h, (-0.86 + a * a * 0.4) * h, 0.026 * h), Metal.Lamp, 1.3);
            S.Rim(shell, 0.07 * h, U, 0.9 * U);
            S.Color(S.Shape(true, (0.86 * h, -0.66 * h), (1.1 * h, -0.4 * h), (0.9 * h, 0), (0.88 * h, -0.36 * h)), 0.9);
        }

        protected override void Regalia(double h, double w, double flank, double pod)
        {
            var o = flank + pod * 0.6;
            var horn = S.Swell(S.Shape(true, Slab.Curve((flank * 0.72, h * 0.06), (o, -h * 0.12), (o + pod * 0.9, -h * 0.38), (o + pod * 0.5, -h * 0.66), (w * 0.95, -h * 0.9), (o - pod * 0.35, -h * 0.6), (o - pod * 0.15, -h * 0.36), (flank * 0.62, -h * 0.14))), w * 0.62, w * 0.3, Metal.Steel, 1.05);
            S.Scales(horn, h * 0.07, 0.35, w * 0.07, 0, 0);
            for (var i = 0; i < 5; i++)
            {
                var y = h * (0.02 + i * 0.15);
                var reach = pod * (1.35 - 0.12 * i);
                S.Swell(S.Shape(true, Slab.Curve((flank + pod * 0.3, y - h * 0.04), (flank + pod + reach * 0.5, y - h * 0.03), (flank + pod + reach * 0.75, y + h * 0.09), (flank + pod * 0.9, y + h * 0.05), (flank + pod * 0.3, y + h * 0.05))), pod * 0.7, pod * 0.3, Metal.Dark, 1.6);
                S.Dome(flank - pod * 0.7, y + h * 0.05, pod * 0.24, pod * 0.75, 0.8, Metal.Dark, 1.3);
                S.Light(S.Disc(flank - pod * 0.7, y + h * 0.05, pod * 0.15), Metal.Lamp, 1.15);
            }
            foreach (var k in new[] { 0.5, 0.64, 0.78 })
                S.Swell(S.Shape(true, Slab.Curve((w * 0.3, h * (k - 0.03)), (w * 0.78, h * (k + 0.02)), (w * 0.92, h * (k + 0.13)), (w * 0.6, h * (k + 0.07)), (w * 0.3, h * (k + 0.05)))), w * 0.82, w * 0.12, Metal.Steel, 1.2);
        }

        protected override (double X, double Y)[] Facets => [(0.1, -0.86), (0.3, -0.62), (0.7, -0.2), (0.98, 0.34), (0.7, 0.24), (0.5, 0.56), (0.3, 0.4), (0.16, 0.96), (0.0, 0.84)];
    }
}
