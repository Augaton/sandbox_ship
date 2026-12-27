namespace SandboxShip.Sim;

public static partial class Warships
{
    sealed class Hammer(Slab s, int seed) : Yard(s, seed)
    {
        protected override (double X, double T)[] Profile => [(0.55, 0), (0.84, 0.025), (0.84, 0.13), (0.64, 0.17), (0.64, 0.33), (1, 0.41), (1, 0.89), (0.84, 0.95), (0.84, 1)];

        protected override void Mark(double top, double bottom, double w)
        {
            var len = bottom - top;
            S.Color(S.Box(w * 0.75, top + len * 0.05, top + len * 0.1, w * 0.12));
            S.Color(S.Box(w * 0.85, top + len * 0.5, top + len * 0.56, w * 0.2));
            S.Color(S.Box(w * 0.85, top + len * 0.575, top + len * 0.59, w * 0.2));
        }

        public override void Flank(double dx, double top, double bottom, double w, double h)
        {
            var len = bottom - top;
            foreach (var t in new[] { 0.3, 0.7 }) S.Rise(S.Box(dx - w * 1.1, top + len * (t - 0.05), top + len * (t + 0.05), w * 0.8), h * 0.55, h * 0.12, Metal.Dark, 1.15);
            var hull = S.Rise(S.Box(dx, top, bottom, w, w * 0.4), h, w * 0.32);
            Plate(hull, Math.Max(3.6 * U, w * 0.6), 0.3);
            var cap = S.Rise(S.Box(dx, top + len * 0.08, bottom - len * 0.08, w * 0.55, w * 0.2), h * 1.25, w * 0.15, Metal.Steel, 1.08);
            S.Rim(cap, 1.3 * U, 0.8 * U, 0.6 * U);
            for (var y = top + len * 0.14; y < bottom - len * 0.12; y += Math.Max(5 * U, w * 0.9)) S.Sink(S.Box(dx, y, y + 0.9 * U, w * 0.55), 0.8 * U);
            S.Color(S.Box(dx, top + len * 0.03, top + len * 0.075, w));
        }

        public override void Wing(double root, double y, double span, double depth, double h)
        {
            var slab = S.Rise(S.Shape(true, (root * 0.5, y), (span * 0.92, y + depth * 0.14), (span * 0.92, y + depth * 0.86), (root * 0.5, y + depth)), h * 0.7, h * 0.3, Metal.Steel, 0.9);
            Plate(slab, Math.Max(3.6 * U, depth * 0.24), 0.2);
            var tip = S.Rise(S.Box(span * 0.92, y - depth * 0.08, y + depth * 1.1, span * 0.075, span * 0.03), h, h * 0.35);
            S.Rim(tip, 1.2 * U, 0.8 * U, 0.6 * U);
            S.Color(S.Box(span * 0.92, y + depth * 0.02, y + depth * 0.2, span * 0.075));
        }

        public override void Prong(double dx, double top, double bottom, double w, double h)
        {
            var len = bottom - top;
            var arm = S.Rise(S.Shape(true, (dx - w * 0.8, top), (dx + w * 0.5, top), (dx + w, top + w * 0.7), (dx + w, bottom), (dx - w, bottom), (dx - w, top + w * 0.3)), h, w * 0.3);
            Plate(arm, Math.Max(3.6 * U, w * 0.7), 0.4);
            S.Color(S.Box(dx, top + len * 0.1, top + len * 0.15, w));
        }

        public override void Canopy(double y, double r)
        {
            S.Rise(S.Box(0, y - r, y + r * 1.3, r * 1.1, r * 0.35), S.TopAt(0, y) + r * 0.5, r * 0.4, Metal.Dark, 1.3);
            S.Light(S.Box(0, y - r * 0.6, y + r * 0.5, r * 0.75, r * 0.2), Metal.Glass);
            S.Rise(S.Box(0, y - r * 0.6, y + r * 0.5, 0.3 * U), S.TopAt(0, y) + 0.2 * U, 0.1 * U, Metal.Dark);
        }

        protected override (double X, double Y)[] Facets => [(0.2, -1), (0.34, -0.84), (0.34, -0.3), (0.84, 0.28), (0.84, 0.72), (0.5, 0.72), (0.42, 0.92), (0.0, 0.84)];
    }

    sealed class Dagger(Slab s, int seed) : Yard(s, seed)
    {
        protected override (double X, double T)[] Profile => [(0.05, 0), (0.42, 0.13), (0.68, 0.27), (0.84, 0.42), (1, 0.68), (1, 0.84), (0.72, 0.93), (0.66, 1)];

        protected override void Mark(double top, double bottom, double w)
        {
            var len = bottom - top;
            S.Color(S.Shape(true, (w * 0.62, top + len * 0.38), (w * 1.1, top + len * 0.5), (w * 1.1, top + len * 0.545), (w * 0.62, top + len * 0.425)));
            S.Color(S.Shape(true, (w * 0.62, top + len * 0.45), (w * 1.1, top + len * 0.57), (w * 1.1, top + len * 0.585), (w * 0.62, top + len * 0.465)));
            S.Color(S.Body((0.0, top), (w * 0.3, top + len * 0.1), (0.0, top + len * 0.07)), 0.9);
        }

        public override void Flank(double dx, double top, double bottom, double w, double h)
        {
            var len = bottom - top;
            S.Rise(S.Shape(true, (dx - w * 1.9, top + len * 0.42), (dx, top + len * 0.34), (dx, top + len * 0.82), (dx - w * 1.9, top + len * 0.76)), h * 0.5, h * 0.12, Metal.Dark, 1.15);
            var hull = S.Rise(S.Shape(true, (dx - w * 0.5, top), (dx + w * 0.2, top + len * 0.1), (dx + w, top + len * 0.34), (dx + w, bottom - len * 0.1), (dx + w * 0.6, bottom), (dx - w * 0.8, bottom), (dx - w, bottom - len * 0.12), (dx - w, top + len * 0.2)), h, w * 0.4);
            Plate(hull, Math.Max(3.6 * U, w * 0.6), 0.25);
            S.Rise(S.Bar(dx - w * 0.2, top + len * 0.16, dx, bottom - len * 0.12, w * 0.24), h * 1.25, w * 0.12, Metal.Steel, 1.1);
            S.Color(S.Shape(true, (dx + w * 0.3, top + len * 0.36), (dx + w, top + len * 0.42), (dx + w, top + len * 0.5), (dx + w * 0.3, top + len * 0.44)));
        }

        public override void Wing(double root, double y, double span, double depth, double h)
        {
            var blade = S.Rise(S.Shape(true, (root * 0.4, y - depth * 0.15), (span * 0.7, y + depth * 0.5), (span, y + depth * 1.12), (span * 0.93, y + depth * 1.2), (span * 0.6, y + depth * 0.98), (root * 0.4, y + depth * 0.95)), h * 0.75, h * 0.35);
            Plate(blade, Math.Max(3.6 * U, depth * 0.24), 0.15);
            S.Sink(S.Bar(root, y + depth * 0.62, span * 0.78, y + depth * 0.86, 0.45 * U), 0.7 * U);
            S.Color(S.Shape(true, (span * 0.8, y + depth * 0.68), (span, y + depth * 1.12), (span * 0.93, y + depth * 1.2), (span * 0.76, y + depth * 1.05)), 0.95);
        }

        public override void Prong(double dx, double top, double bottom, double w, double h)
        {
            var len = bottom - top;
            var arm = S.Rise(S.Shape(true, (dx - w * 0.5, top), (dx + w * 0.4, top + len * 0.2), (dx + w, top + len * 0.55), (dx + w, bottom), (dx - w, bottom), (dx - w, top + len * 0.22)), h, w * 0.45);
            Plate(arm, Math.Max(3.6 * U, w * 0.7), 0.3);
            S.Color(S.Shape(true, (dx - w * 0.5, top), (dx + w * 0.1, top + len * 0.13), (dx - w * 0.9, top + len * 0.13)), 0.95);
        }

        public override void Canopy(double y, double r)
        {
            var z = S.TopAt(0, y);
            S.Rise(S.Body((0.0, y - r * 2), (r * 0.9, y - r * 0.2), (r * 0.8, y + r * 1.4), (0.0, y + r * 1.8)), z + r * 0.6, r * 0.7, Metal.Dark, 1.3);
            S.Light(S.Body((0.0, y - r * 1.6), (r * 0.6, y - r * 0.1), (r * 0.5, y + r * 0.8), (0.0, y + r)), Metal.Glass);
        }
    }

    sealed class Ray(Slab s, int seed) : Yard(s, seed)
    {
        protected override (double X, double T)[] Profile => [(0.3, 0), (0.5, 0.05), (0.46, 0.16), (0.72, 0.3), (1, 0.48), (1.06, 0.58), (0.84, 0.72), (0.56, 0.84), (0.5, 1)];

        protected override void Mark(double top, double bottom, double w)
        {
            var len = bottom - top;
            S.Color(S.Shape(true, (w * 0.82, top + len * 0.44), (w * 1.1, top + len * 0.56), (w * 0.82, top + len * 0.68), (w * 0.94, top + len * 0.56)));
            S.Color(S.Box(0, top + len * 0.03, top + len * 0.05, w * 0.5));
        }

        public override void Flank(double dx, double top, double bottom, double w, double h)
        {
            var len = bottom - top;
            foreach (var t in new[] { 0.32, 0.6 }) S.Rise(S.Shape(true, (dx - w * 2, top + len * (t - 0.02)), (dx, top + len * (t - 0.09)), (dx, top + len * (t + 0.09)), (dx - w * 2, top + len * (t + 0.05))), h * 0.5, h * 0.12, Metal.Dark, 1.15);
            var hull = S.Rise(S.Shape(true, (dx - w * 0.3, top), (dx + w * 0.3, top), (dx + w * 0.7, top + len * 0.16), (dx + w * 1.1, top + len * 0.46), (dx + w * 0.8, bottom - len * 0.16), (dx + w * 0.5, bottom), (dx - w * 0.6, bottom), (dx - w, bottom - len * 0.2), (dx - w, top + len * 0.22)), h, w * 0.5);
            Plate(hull, Math.Max(3.6 * U, w * 0.6), 0.25);
            var cap = S.Rise(S.Shape(true, (dx, top + len * 0.12), (dx + w * 0.5, top + len * 0.45), (dx, bottom - len * 0.12), (dx - w * 0.5, top + len * 0.45)), h * 1.28, w * 0.25, Metal.Steel, 1.08);
            S.Rim(cap, 1.3 * U, 0.8 * U, 0.6 * U);
            S.Color(S.Shape(true, (dx + w * 0.6, top + len * 0.3), (dx + w * 1.1, top + len * 0.46), (dx + w * 0.7, top + len * 0.62), (dx + w * 0.8, top + len * 0.46)));
        }

        public override void Wing(double root, double y, double span, double depth, double h)
        {
            var fin = S.Rise(S.Shape(true, (root * 0.4, y - depth * 0.3), (span * 0.62, y - depth * 0.02), (span, y + depth * 0.5), (span * 0.8, y + depth * 0.62), (span * 0.55, y + depth * 0.66), (root * 0.4, y + depth * 1.1)), h * 0.75, h * 0.35);
            Plate(fin, Math.Max(3.6 * U, depth * 0.24), 0.15);
            S.Sink(S.Bar(root, y + depth * 0.25, span * 0.86, y + depth * 0.46, 0.45 * U), 0.7 * U);
            S.Color(S.Shape(true, (span * 0.72, y + depth * 0.12), (span, y + depth * 0.5), (span * 0.8, y + depth * 0.62), (span * 0.84, y + depth * 0.46)), 0.95);
        }

        public override void Prong(double dx, double top, double bottom, double w, double h)
        {
            var len = bottom - top;
            var arm = S.Rise(S.Shape(true, (dx + w * 0.1, top), (dx + w * 0.7, top + len * 0.1), (dx + w * 1.1, top + len * 0.42), (dx + w * 0.7, bottom), (dx - w, bottom), (dx - w * 0.3, top + len * 0.42)), h, w * 0.45);
            Plate(arm, Math.Max(3.6 * U, w * 0.7), 0.3);
            S.Color(S.Shape(true, (dx + w * 0.75, top + len * 0.24), (dx + w * 1.1, top + len * 0.42), (dx + w * 0.85, top + len * 0.62), (dx + w * 0.7, top + len * 0.42)));
        }

        public override void Canopy(double y, double r)
        {
            var z = S.TopAt(0, y);
            S.Rise(S.Body((r * 0.5, y - r), (r * 1.1, y), (r * 0.5, y + r * 1.4)), z + r * 0.5, r * 0.5, Metal.Dark, 1.3);
            foreach (var k in new[] { -0.4, 0.25 }) S.Light(S.Shape(true, (0.001, y + r * (k - 0.25)), (r * 0.7, y + r * (k + 0.1)), (r * 0.7, y + r * (k + 0.45)), (0.001, y + r * (k + 0.1))), Metal.Glass);
        }

        protected override (double X, double Y)[] Facets => [(0.1, -0.92), (0.3, -0.5), (0.96, 0.12), (0.7, 0.3), (0.44, 0.5), (0.24, 0.94), (0.0, 0.84)];
    }
}
