using SandboxShip.Sim.Data;

namespace SandboxShip.Sim;

public sealed record Warship(int W, int H, byte[] Sprite, byte[] Color, byte[] Facing, double PerUnit, IReadOnlyList<(double X, double Y, double R)> Nozzles);

public static partial class Warships
{
    public static bool Has(Faction f, ShipClass cls) => f != Faction.Errant && cls is not (ShipClass.EscapePod or ShipClass.Sentinel);

    public static IEnumerable<ShipClass> Classes(Faction f) => Ships.All.Where(c => Has(f, c));

    public static Livery LiveryOf(Faction f) => f switch
    {
        Faction.Klaed => new(new(0.335f, 0.315f, 0.30f), new(0.15f, 0.142f, 0.138f), new(0.56f, 0.12f, 0.075f), new(1f, 0.62f, 0.24f), new(1f, 0.50f, 0.20f), new(0.31f, 0.19f, 0.12f), 0.36f, 0.36f, 0.34f, 1f, 0f),
        Faction.Nairan => new(new(0.47f, 0.50f, 0.545f), new(0.155f, 0.175f, 0.215f), new(0.10f, 0.29f, 0.56f), new(0.50f, 0.84f, 1f), new(0.32f, 0.72f, 1f), new(0.33f, 0.37f, 0.43f), 0.4f, 0.14f, 0.12f, 0.6f, 0.4f),
        Faction.Orghast => new(new(0.44f, 0.415f, 0.375f), new(0.17f, 0.16f, 0.15f), new(0.80f, 0.79f, 0.75f), new(1f, 0.84f, 0.5f), new(1f, 0.90f, 0.72f), new(0.27f, 0.24f, 0.19f), 0.45f, 0.5f, 0.2f, 0.5f, 0f),
        Faction.Vahri => new(new(0.25f, 0.30f, 0.32f), new(0.10f, 0.125f, 0.14f), new(0.05f, 0.56f, 0.55f), new(0.35f, 1f, 0.94f), new(0.2f, 0.95f, 0.9f), new(0.30f, 0.20f, 0.13f), 0.55f, 0.36f, 0.36f, 1f, 0.15f),
        Faction.Aelith => new(new(0.56f, 0.38f, 0.55f), new(0.24f, 0.13f, 0.27f), new(0.86f, 0.22f, 0.52f), new(1f, 0.62f, 0.90f), new(1f, 0.45f, 0.78f), new(0.42f, 0.30f, 0.52f), 0.35f, 0.2f, 0.05f, 0.35f, 1f),
        Faction.Xyrr => new(new(0.40f, 0.35f, 0.15f), new(0.145f, 0.12f, 0.075f), new(0.66f, 0.72f, 0.10f), new(0.86f, 1f, 0.32f), new(0.80f, 1f, 0.25f), new(0.24f, 0.15f, 0.08f), 0.45f, 0.36f, 0.12f, 0.6f, 0.5f),
        Faction.Mekhane => new(new(0.345f, 0.335f, 0.40f), new(0.12f, 0.115f, 0.16f), new(0.36f, 0.20f, 0.66f), new(0.76f, 0.56f, 1f), new(0.62f, 0.42f, 1f), new(0.20f, 0.19f, 0.27f), 0.2f, 0.08f, 0.06f, 0.35f, 0.6f),
        _ => new(new(0.285f, 0.30f, 0.265f), new(0.12f, 0.14f, 0.13f), new(0.17f, 0.33f, 0.17f), new(0.56f, 1f, 0.44f), new(0.45f, 1f, 0.45f), new(0.23f, 0.185f, 0.15f), 0.5f, 0.42f, 0.14f, 0.85f, 0.3f),
    };

    static double Density(double radius) => radius switch { <= 14 => 2.4, <= 20 => 2.0, <= 30 => 1.7, <= 52 => 1.35, <= 70 => 1.2, <= 160 => 0.92, <= 210 => 0.84, _ => 0.78 };

    public static Warship Build(Faction f, ShipClass cls)
    {
        var def = Ships.Defs[cls];
        var half = def.Radius * 1.25;
        var seed = (int)cls * 7 + (int)f * 101 + 1;
        var broad = cls is ShipClass.Titan or ShipClass.Leviathan or ShipClass.Colossus ? 0.75 : 1.04;
        var s = new Slab(half * broad + 2, half * 1.16 + 3, Density(def.Radius), seed);
        var y = YardOf(f, s, seed);
        y.Lay(cls, half);
        y.Fittings(def, half);
        s = s.Trim(half * 0.14);
        var (sprite, color, facing) = s.Render(LiveryOf(f));
        return new Warship(s.Width, s.Height, sprite, color, facing, s.PerUnit, [.. s.Nozzles.Select(n => ((n.X * s.PerUnit) + s.Width / 2.0, n.Y * s.PerUnit + s.Height / 2.0, n.R * s.PerUnit))]);
    }

    static Yard YardOf(Faction f, Slab s, int seed) => f switch
    {
        Faction.Klaed => new Hammer(s, seed),
        Faction.Nairan => new Dagger(s, seed),
        Faction.Orghast => new Block(s, seed),
        Faction.Vahri => new Fang(s, seed),
        Faction.Aelith => new Gem(s, seed),
        Faction.Xyrr => new Hive(s, seed),
        Faction.Mekhane => new Engine(s, seed),
        _ => new Ray(s, seed),
    };

    public static byte[] Flames(Warship w, Faction f, int frames)
    {
        var strip = new byte[w.W * frames * w.H * 4];
        var hue = LiveryOf(f).Flare;
        foreach (var (nx, ny, r) in w.Nozzles)
        {
            for (var x = Math.Max(0, (int)Math.Round(nx - r)); x < Math.Min(w.W, Math.Max((int)Math.Round(nx + r), (int)Math.Round(nx - r) + 2)); x++)
            {
                for (var y = Math.Max(0, (int)(ny - 2)); y < Math.Min(w.H, (int)(ny + 3 + r)); y++)
                {
                    for (var i = 0; i < frames; i++)
                    {
                        var k = (y * w.W * frames + i * w.W + x) * 4;
                        (strip[k], strip[k + 1], strip[k + 2], strip[k + 3]) = ((byte)(hue.R * 255), (byte)(hue.G * 255), (byte)(hue.B * 255), 255);
                    }
                }
            }
        }
        return strip;
    }

    abstract partial class Yard(Slab s, int seed)
    {
        protected readonly Slab S = s;
        protected readonly double U = s.Pixel;
        protected readonly Random Rand = new(seed);
        protected int Salt = seed;

        protected abstract (double X, double T)[] Profile { get; }
        public abstract void Flank(double dx, double top, double bottom, double w, double h);
        public abstract void Wing(double root, double y, double span, double depth, double h);
        public abstract void Prong(double dx, double top, double bottom, double w, double h);
        protected abstract void Mark(double top, double bottom, double w);
        public abstract void Canopy(double y, double r);

        protected (double X, double Y)[] Along((double X, double T)[] p, double top, double bottom, double w) => [.. p.Select(q => (q.X * w, top + (bottom - top) * q.T))];

        public virtual void Plate(Slab.Zone a, double unit, double detail = 0.35)
        {
            S.Rim(a, 1.6 * U, 0.9 * U, 0.8 * U);
            S.Panels(a, unit * 1.5, unit * 2.1, 0.8 * U, 0.65 * U, 1.9 * U, Salt++);
            if (detail > 0) S.Fit(a, unit * 0.55, detail, Rand);
        }

        protected double Unit(double w) => Math.Clamp(w * 0.42, 3.6 * U, 11 * U);

        public virtual void Main(double top, double bottom, double w, double detail = 0.35)
        {
            var len = bottom - top;
            var hull = S.Rise(S.Body(Along(Profile, top, bottom, w)), w * 0.34, Math.Max(1.2 * U, w * 0.2));
            Plate(hull, Unit(w), detail);
            Mark(top, bottom, w);
            var deck = S.Rise(S.Body(Along(Profile, top + len * 0.07, bottom - len * 0.05, w * 0.66)), w * 0.52, Math.Max(U, w * 0.12), Metal.Steel, 1.06);
            Plate(deck, Unit(w), detail);
            var spine = S.Rise(S.Box(0, top + len * 0.24, bottom - len * 0.1, w * 0.24, w * 0.1), w * 0.64, Math.Max(0.8 * U, w * 0.07), Metal.Dark, 1.15);
            S.Rim(spine, 1.3 * U, 0.8 * U, 0.6 * U);
            for (var y = top + len * 0.27; y < bottom - len * 0.13; y += Math.Max(3 * U, w * 0.22)) S.Sink(S.Box(0, y, y + 0.9 * U, w * 0.15), 0.9 * U);
        }

        public virtual void Bridge(double cx, double y, double half, double len, double h)
        {
            var foot = S.Rise(S.Box(cx, y - len, y + len, half, half * 0.35), h, Math.Max(0.8 * U, half * 0.2), Metal.Steel, 1.1);
            S.Rim(foot, 1.3 * U, 0.8 * U, 0.7 * U);
            S.Rise(S.Box(cx, y - len * 0.72, y + len * 0.5, half * 0.68, half * 0.25), h + half * 0.5, half * 0.16, Metal.Steel, 1.2);
            S.Light(S.Box(cx, y - len * 0.6, y - len * 0.6 + Math.Max(1.1 * U, len * 0.1), half * 0.5), Metal.Lamp, 1.1);
            S.Rise(S.Box(cx, y - len * 0.28, y + len * 0.3, half * 0.4), h + half * 0.85, half * 0.12, Metal.Dark, 1.2);
            S.Tube(cx - half * 0.75, y + len * 0.08, cx + half * 0.75, y + len * 0.08, Math.Max(0.45 * U, half * 0.06), h + half * 0.9, Metal.Bright);
            S.Tube(cx - half * 0.5, y + len * 0.3, cx + half * 0.5, y + len * 0.3, Math.Max(0.45 * U, half * 0.05), h + half * 0.8, Metal.Bright);
            S.Dome(cx, y - len * 0.02, half * 0.2, h + half * 0.9, 0.8, Metal.Bright);
        }

        protected void Jets(double x, double y, double r)
        {
            S.Nozzles.Add((x, y, r));
            if (x > 0) S.Nozzles.Add((-x, y, r));
        }

        public virtual void Nozzle(double x, double y, double r)
        {
            var len = r * 2.4;
            S.Rise(S.Box(x, y - len * 1.5, y - len * 0.55, r * 1.25, r * 0.3), r * 1.1, r * 0.4, Metal.Dark, 1.1);
            S.Tube(x, y - len, x, y - r * 0.9, r * 0.9, r * 0.3, Metal.Dark, 1.35);
            S.Scorch(S.Box(x, y - len * 0.8, y, r * 0.95), 0.9, r * 0.8);
            for (var k = y - len * 0.75; k < y - r * 0.8; k += Math.Max(1.8 * U, r * 0.35)) S.Sink(S.Box(x, k, k + 0.7 * U, r), 0.7 * U);
            S.Light(S.Box(x, y - Math.Max(1.2 * U, r * 0.35), y + U, r * 0.72), Metal.Flare, 1.7);
            Jets(x, y - 0.4 * U, r * 0.75);
        }

        public void Socket(HardpointRole role, double x, double y, double r)
        {
            var top = Math.Max(r * 0.7, double.IsNaN(S.TopAt(x, y)) ? 0 : S.TopAt(x, y));
            if (role == HardpointRole.Hangar)
            {
                var pad = S.Rise(S.Box(x, y - r * 1.25, y + r * 1.25, r * 1.15, r * 0.25), top + r * 0.12, r * 0.15, Metal.Steel, 1.05);
                S.Rim(pad, U, 0.8 * U, 0.5 * U);
                S.Sink(S.Box(x, y - r, y + r, r * 0.85), r * 0.3, Metal.Dark);
                foreach (var side in new[] { -1.0, 1.0 })
                {
                    var door = S.Rise(S.Box(x, y + side * r * 0.47 - r * 0.42, y + side * r * 0.47 + r * 0.42, r * 0.74, r * 0.06), top, r * 0.08, Metal.Steel, 0.8);
                    S.Rim(door, U, 0.7 * U, 0.5 * U);
                    foreach (var k in new[] { -0.18, 0.12 }) S.Sink(S.Box(x, y + r * (side * 0.47 + k), y + r * (side * 0.47 + k) + 0.9 * U, r * 0.56), 0.8 * U);
                    foreach (var dx in new[] { -0.62, 0.62 }) S.Light(S.Disc(x + dx * r, y + side * r * 0.78, 0.8 * U), Metal.Lamp, 1.1);
                }
                return;
            }
            var ring = S.Rise(S.Disc(x, y, r * 1.1), top + r * 0.1, r * 0.14, Metal.Steel, 0.92);
            S.Rim(ring, r * 0.12, 0.7 * U, 0.4 * U);
            var cover = S.Rise(S.Box(x, y - r * 0.66, y + r * 0.66, r * 0.6, r * 0.22), top + r * 0.22, r * 0.1, Metal.Steel, 0.98);
            S.Rim(cover, 1.2 * U, 0.6 * U, 0.4 * U);
            foreach (var k in new[] { -0.3, 0.0, 0.3 }) S.Sink(S.Box(x, y + r * k - 0.4 * U, y + r * k + 0.4 * U, r * 0.42), 0.6 * U);
        }

        public virtual void Sponson(double x, double y, double r, double h)
        {
            if (x <= 0) return;
            S.Rise(S.Shape(true, (x - r * 2.6, y - r * 0.9), (x, y - r * 1.5), (x + r * 1.1, y - r * 0.8), (x + r * 1.1, y + r * 0.8), (x, y + r * 1.5), (x - r * 2.6, y + r * 1.9)), h, r * 0.35, Metal.Steel, 0.95);
        }

        public void Gun(double x, double y, double len, double r, double h)
        {
            S.Tube(x, y, x, y - len, r, h, Metal.Dark, 1.5);
            S.Tube(x, y - len + r, x, y - len, r * 1.45, h, Metal.Dark, 1.2);
        }

        public virtual void Turret(double x, double y, double r, double h, int barrels = 2)
        {
            S.Rise(S.Disc(x, y, r * 1.15), h, r * 0.25, Metal.Dark, 1.1);
            for (var i = 0; i < barrels; i++) Gun(x + (i - (barrels - 1) / 2.0) * r * 0.7, y - r * 0.5, r * 2, Math.Max(0.5 * U, r * 0.14), h + r * 0.35);
            S.Rise(S.Shape(x > 0, (x - r * 0.55, y - r * 0.9), (x + r * 0.55, y - r * 0.9), (x + r * 0.85, y), (x + r * 0.6, y + r * 0.85), (x - r * 0.6, y + r * 0.85), (x - r * 0.85, y)), h + r * 0.7, r * 0.3, Metal.Steel, 1.12);
        }

        public void Hazard(double cx, double y, double half, double tall)
        {
            var w = Math.Max(1.3 * U, half * 0.2);
            for (var x = cx - half; x < cx + half - w; x += 2 * w) S.Shade(S.Shape(cx > 0, (x, y + tall), (x + w * 0.5, y), (x + w * 1.5, y), (x + w, y + tall)), 1.7);
        }

        public void Lamps(double x, double from, double to, double step)
        {
            for (var y = from; y < to; y += step) S.Light(S.Disc(x, y, 0.75 * U), Metal.Lamp, 1.3);
        }

        public void Fittings(ShipDef def, double h)
        {
            foreach (var slot in def.Hardpoints ?? [])
            {
                if (slot.Y < 0) continue;
                var r = slot.Radius ?? Hardpoints.Defs[slot.Role].Radius;
                if (slot.Role != HardpointRole.Engine) Socket(slot.Role, slot.Y, -slot.X, r);
            }
        }

        public void Lay(ShipClass cls, double h)
        {
            switch (cls)
            {
                case ShipClass.Scout:
                    Wing(0.16 * h, 0.12 * h, 0.7 * h, 0.42 * h, 0.12 * h);
                    S.Tube(0.13 * h, -0.55 * h, 0.13 * h, -h, 0.45 * U, 0.1 * h, Metal.Bright);
                    Main(-0.86 * h, 0.86 * h, 0.27 * h, 0.2);
                    S.Dome(0, 0.28 * h, 0.17 * h, 0.2 * h, 0.5, Metal.Bright);
                    S.Color(S.Box(0, 0.5 * h, 0.64 * h, 0.3 * h));
                    S.Rim(S.Disc(0, 0.28 * h, 0.17 * h), 0.06 * h, 0.8 * U, 0.6 * U);
                    Canopy(-0.42 * h, 0.1 * h);
                    Nozzle(0, h, 0.15 * h);
                    break;
                case ShipClass.Fighter:
                    Wing(0.14 * h, -0.05 * h, 0.92 * h, 0.55 * h, 0.12 * h);
                    Gun(0.56 * h, 0.2 * h, 0.72 * h, 0.05 * h, 0.12 * h);
                    Gun(0.4 * h, 0.2 * h, 0.55 * h, 0.05 * h, 0.12 * h);
                    S.Color(S.Box(0.7 * h, 0, 0.55 * h, 0.07 * h));
                    Main(-0.98 * h, 0.8 * h, 0.23 * h, 0.15);
                    Canopy(-0.3 * h, 0.12 * h);
                    Nozzle(0.16 * h, 0.95 * h, 0.13 * h);
                    break;
                case ShipClass.Interceptor:
                    Wing(0.18 * h, 0.14 * h, 0.86 * h, 0.44 * h, 0.12 * h);
                    foreach (var x in new[] { 0.34, 0.54 }) Launcher(x * h, (x == 0.34 ? -0.52 : -0.3) * h, 0.44 * h, 0.085 * h);
                    Main(-0.98 * h, 0.86 * h, 0.24 * h, 0.2);
                    Canopy(-0.34 * h, 0.12 * h);
                    Nozzle(0.15 * h, h, 0.13 * h);
                    break;
                case ShipClass.Brood:
                    Wing(0.3 * h, 0.36 * h, 0.82 * h, 0.4 * h, 0.09 * h);
                    Flank(0.52 * h, -0.36 * h, 0.76 * h, 0.17 * h, 0.17 * h);
                    Main(-0.96 * h, 0.92 * h, 0.4 * h, 0.4);
                    Bridge(0, 0.68 * h, 0.11 * h, 0.12 * h, 0.26 * h);
                    Turret(0, -0.62 * h, 0.075 * h, 0.2 * h);
                    Nozzle(0.2 * h, h, 0.11 * h);
                    break;
                case ShipClass.Bomber:
                    Wing(0.3 * h, 0.0, 0.94 * h, 0.5 * h, 0.12 * h);
                    foreach (var x in new[] { 0.56, 0.78 })
                    {
                        S.Tube(x * h, -0.42 * h + (x - 0.5) * h, x * h, 0.4 * h, 0.085 * h, 0.12 * h, Metal.Steel, 1.1);
                        S.Color(S.Disc(x * h, -0.45 * h + (x - 0.5) * h, 0.09 * h), 0.9);
                    }
                    Main(-0.96 * h, 0.84 * h, 0.36 * h, 0.2);
                    S.Sink(S.Box(0, -0.02 * h, 0.5 * h, 0.15 * h), 1.2 * U, Metal.Dark);
                    S.Rise(S.Box(0, 0, 0.48 * h, 0.3 * U), 0.3 * h, 0.2 * U, Metal.Steel);
                    Canopy(-0.55 * h, 0.13 * h);
                    Turret(0, 0.62 * h, 0.1 * h, 0.24 * h);
                    Nozzle(0.24 * h, 0.98 * h, 0.13 * h);
                    break;
                case ShipClass.Corvette:
                    Wing(0.2 * h, 0.3 * h, 0.66 * h, 0.36 * h, 0.1 * h);
                    Sponson(0.42 * h, -0.12 * h, 0.13 * h, 0.12 * h);
                    Main(-0.98 * h, 0.88 * h, 0.27 * h, 0.25);
                    S.Color(S.Box(0, 0.44 * h, 0.58 * h, 0.4 * h));
                    Turret(0.42 * h, -0.12 * h, 0.125 * h, 0.12 * h);
                    Turret(0, -0.45 * h, 0.1 * h, 0.17 * h);
                    Bridge(0, 0.16 * h, 0.13 * h, 0.2 * h, 0.2 * h);
                    Nozzle(0.14 * h, h, 0.11 * h);
                    break;
                case ShipClass.Support:
                    S.Rise(S.Box(0.38 * h, -0.42 * h, 0.72 * h, 0.05 * h), 0.08 * h, U, Metal.Dark);
                    foreach (var y in new[] { -0.36, -0.06, 0.24, 0.54 })
                    {
                        S.Rise(S.Box(0.38 * h, (y + 0.1) * h, (y + 0.14) * h, 0.2 * h), 0.08 * h, 0.5 * U, Metal.Dark);
                        var box = S.Rise(S.Box(0.5 * h, y * h, (y + 0.25) * h, 0.17 * h, 0.03 * h), 0.2 * h, 0.04 * h, Metal.Steel, y is -0.06 or 0.54 ? 0.8 : 1.12);
                        S.Rim(box, 0.05 * h, 0.8 * U, 0.7 * U);
                        if (y == 0.24) S.Color(S.Box(0.5 * h, 0.34 * h, 0.39 * h, 0.17 * h));
                    }
                    Main(-0.9 * h, 0.9 * h, 0.28 * h, 0.35);
                    S.Tube(0.12 * h, -0.5 * h, 0.52 * h, -0.72 * h, 0.035 * h, 0.2 * h, Metal.Bright);
                    S.Tube(0.52 * h, -0.72 * h, 0.4 * h, -0.98 * h, 0.03 * h, 0.2 * h, Metal.Bright);
                    S.Dome(0.52 * h, -0.72 * h, 0.06 * h, 0.2 * h, 0.8, Metal.Dark, 1.3);
                    S.Rise(S.Disc(0, 0.2 * h, 0.2 * h), 0.22 * h, 0.03 * h, Metal.Deck, 1.1);
                    S.Light(S.Box(0, 0.06 * h, 0.34 * h, 0.045 * h), Metal.Lamp, 1.2);
                    S.Light(S.Box(0, 0.155 * h, 0.245 * h, 0.14 * h), Metal.Lamp, 1.2);
                    Bridge(0, -0.36 * h, 0.12 * h, 0.15 * h, 0.2 * h);
                    Nozzle(0.13 * h, h, 0.11 * h);
                    break;
                case ShipClass.Torpedo:
                    Wing(0.2 * h, 0.2 * h, 0.72 * h, 0.4 * h, 0.08 * h);
                    foreach (var x in new[] { 0.36, 0.58 }) Launcher(x * h, (x == 0.36 ? -0.8 : -0.58) * h, 0.46 * h, 0.1 * h);
                    Main(-0.98 * h, 0.9 * h, 0.22 * h, 0.3);
                    Bridge(0, 0.3 * h, 0.12 * h, 0.17 * h, 0.17 * h);
                    Nozzle(0.12 * h, h, 0.1 * h);
                    break;
                case ShipClass.Frigate:
                    Wing(0.24 * h, 0.36 * h, 0.7 * h, 0.4 * h, 0.09 * h);
                    Flank(0.36 * h, 0.0, 0.8 * h, 0.12 * h, 0.13 * h);
                    Main(-0.98 * h, 0.9 * h, 0.29 * h);
                    Bridge(0, 0.7 * h, 0.1 * h, 0.12 * h, 0.2 * h);
                    Turret(0, -0.62 * h, 0.075 * h, 0.17 * h);
                    Nozzle(0.16 * h, h, 0.1 * h);
                    break;
                case ShipClass.Jammer:
                    S.Tube(0.1 * h, 0.12 * h, 0.62 * h, 0.12 * h, 0.05 * h, 0.05 * h);
                    S.Tube(0.1 * h, 0.3 * h, 0.55 * h, 0.16 * h, 0.03 * h, 0.05 * h);
                    Dish(0.63 * h, 0.12 * h, 0.33 * h);
                    S.Tube(0, -0.5 * h, 0, -h, 0.035 * h, 0.12 * h, Metal.Dark, 1.4);
                    foreach (var (y, x) in new[] { (-0.94, 0.12), (-0.84, 0.2), (-0.72, 0.28) }) S.Tube(0.001, y * h, x * h, y * h, 0.5 * U, 0.12 * h, Metal.Bright);
                    Main(-0.62 * h, 0.88 * h, 0.23 * h, 0.4);
                    Bridge(0, 0.3 * h, 0.12 * h, 0.16 * h, 0.17 * h);
                    Lamps(0.16 * h, -0.3 * h, 0.1 * h, 0.16 * h);
                    Nozzle(0.1 * h, h, 0.09 * h);
                    break;
                case ShipClass.Stealth:
                    Shadow(h);
                    break;
                case ShipClass.Artillery:
                    Flank(0.42 * h, 0.12 * h, 0.86 * h, 0.15 * h, 0.16 * h);
                    Main(-0.28 * h, 0.9 * h, 0.34 * h, 0.4);
                    S.Rise(S.Box(0, -0.4 * h, 0.44 * h, 0.17 * h, 0.05 * h), 0.27 * h, 0.05 * h, Metal.Dark, 1.2);
                    S.Tube(0.13 * h, -0.46 * h, 0.13 * h, 0.25 * h, 0.035 * h, 0.26 * h, Metal.Bright);
                    S.Tube(0, 0.3 * h, 0, -0.9 * h, 0.085 * h, 0.26 * h, Metal.Steel, 1.1);
                    for (var y = -0.75; y < -0.4; y += 0.12) S.Sink(S.Box(0, y * h, y * h + U, 0.1 * h), 0.7 * U);
                    S.Rise(S.Box(0, -h, -0.86 * h, 0.14 * h, 0.03 * h), 0.36 * h, 0.05 * h, Metal.Dark, 1.3);
                    foreach (var y in new[] { -0.965, -0.915 }) S.Sink(S.Box(0.09 * h, y * h, (y + 0.025) * h, 0.05 * h), 0.12 * h, Metal.Void);
                    S.Color(S.Box(0, -0.62 * h, -0.56 * h, 0.09 * h));
                    var breech = S.Rise(S.Box(0, 0.22 * h, 0.52 * h, 0.15 * h, 0.04 * h), 0.42 * h, 0.05 * h, Metal.Steel, 1.12);
                    S.Rim(breech, 0.04 * h, 0.8 * U, 0.7 * U);
                    Hazard(0, 0.44 * h, 0.12 * h, 0.05 * h);
                    Nozzle(0.16 * h, h, 0.1 * h);
                    break;
                case ShipClass.Rammer:
                    Flank(0.4 * h, 0.0, 0.84 * h, 0.14 * h, 0.15 * h);
                    Main(-0.5 * h, 0.88 * h, 0.36 * h, 0.3);
                    Ram(h);
                    Bridge(0, 0.3 * h, 0.12 * h, 0.14 * h, 0.27 * h);
                    Nozzle(0.12 * h, h, 0.12 * h);
                    Nozzle(0.4 * h, 0.97 * h, 0.11 * h);
                    break;
                case ShipClass.Bulwark:
                    Flank(0.42 * h, -0.2 * h, 0.8 * h, 0.15 * h, 0.14 * h);
                    S.Rise(S.Shape(true, (0.08 * h, -0.7 * h), (0.5 * h, -0.62 * h), (0.42 * h, -0.05 * h), (0.08 * h, 0.1 * h)), 0.09 * h, 0.03 * h, Metal.Dark, 1.15);
                    Main(-0.78 * h, 0.9 * h, 0.32 * h, 0.45);
                    Shield(h);
                    Bridge(0, 0.34 * h, 0.12 * h, 0.17 * h, 0.23 * h);
                    Turret(0.42 * h, 0.2 * h, 0.075 * h, 0.15 * h);
                    Turret(0, -0.12 * h, 0.08 * h, 0.2 * h);
                    Nozzle(0.13 * h, h, 0.11 * h);
                    Nozzle(0.42 * h, 0.93 * h, 0.09 * h);
                    break;
                case ShipClass.Carrier:
                    Deck(h);
                    break;
                case ShipClass.Battlecruiser:
                    Wing(0.3 * h, 0.35 * h, 0.8 * h, 0.4 * h, 0.08 * h);
                    Flank(0.5 * h, -0.12 * h, 0.8 * h, 0.12 * h, 0.12 * h);
                    Prong(0.24 * h, -0.86 * h, -0.2 * h, 0.09 * h, 0.12 * h);
                    Main(-0.98 * h, 0.9 * h, 0.31 * h, 0.4);
                    Turret(0.5 * h, 0.16 * h, 0.05 * h, 0.13 * h);
                    Turret(0.5 * h, 0.42 * h, 0.05 * h, 0.13 * h);
                    Bridge(0, 0.7 * h, 0.1 * h, 0.1 * h, 0.2 * h);
                    Lamps(0.26 * h, 0.35 * h, 0.8 * h, 0.12 * h);
                    Nozzle(0.24 * h, h, 0.09 * h);
                    Nozzle(0, 0.98 * h, 0.07 * h);
                    break;
                case ShipClass.Dreadnought:
                    Wing(0.34 * h, 0.4 * h, 0.82 * h, 0.4 * h, 0.08 * h);
                    Flank(0.56 * h, -0.1 * h, 0.84 * h, 0.12 * h, 0.12 * h);
                    Prong(0.27 * h, -0.94 * h, -0.4 * h, 0.09 * h, 0.12 * h);
                    Main(-0.98 * h, 0.92 * h, 0.37 * h, 0.45);
                    foreach (var y in new[] { 0.1, 0.36, 0.6 }) Turret(0.56 * h, y * h, 0.045 * h, 0.13 * h);
                    Bridge(0, 0.7 * h, 0.1 * h, 0.1 * h, 0.23 * h);
                    Lamps(0.32 * h, 0.4 * h, 0.85 * h, 0.09 * h);
                    Nozzle(0.224 * h, h, 0.09 * h);
                    Nozzle(0.07 * h, 0.99 * h, 0.055 * h);
                    Nozzle(0.56 * h, 0.95 * h, 0.07 * h);
                    break;
                case ShipClass.Titan:
                    Wing(76, 104, 122, 84, 10);
                    Flank(62, -26, 186, 25, 17);
                    Prong(31, -200, -62, 16, 15);
                    Main(-h, 202, 50, 0.5);
                    Regalia(h, 50, 62, 25);
                    Citadel(-16, 88, 34, 28);
                    Bridge(0, 40, 17, 25, 44);
                    foreach (var y in new[] { -8.0, 74.0 }) Turret(29, y, 8, 26, 3);
                    Lamps(46, -40, 190, 15);
                    Nozzle(0, h, 15);
                    Nozzle(32, 206, 12);
                    Nozzle(62, 196, 15);
                    break;
                case ShipClass.Leviathan:
                    Wing(118, 130, 178, 118, 13);
                    foreach (var y in new[] { -40.0, 20.0, 84.0, 150.0, 212.0 }) S.Rise(S.Box(70, y, y + 20, 34, 3), 11, 3, Metal.Dark, 1.1);
                    Flank(100, -96, 246, 36, 24);
                    Prong(38, -h, -96, 24, 21);
                    S.Rise(S.Box(58, 14, 82, 26, 6), 20, 4);
                    Main(-250, 280, 72, 0.55);
                    Regalia(h, 72, 100, 36);
                    Citadel(6, 88, 46, 40);
                    Bridge(0, 48, 22, 30, 62);
                    Plate(S.Rise(S.Box(0, 182, 252, 40, 9), 38, 5, Metal.Steel, 0.95), 13, 0.7);
                    Heart(0, 192, 16, 40);
                    foreach (var y in new[] { 112.0, 138.0 }) Turret(40, y, 9, 36, 3);
                    Lamps(66, -70, 260, 18);
                    Nozzle(0, h - 2, 21);
                    Nozzle(45, 286, 16);
                    Nozzle(100, 258, 21);
                    break;
                case ShipClass.Colossus:
                    foreach (var y in new[] { -120.0, -36.0, 58.0, 140.0, 216.0, 280.0 }) S.Rise(S.Box(90, y, y + 24, 42, 3), 15, 4, Metal.Dark, 1.1);
                    Wing(148, 190, 226, 126, 15);
                    Flank(128, -180, 312, 42, 29);
                    Prong(74, -h, -84, 31, 26);
                    Main(-290, 344, 84, 0.6);
                    Regalia(h, 84, 128, 42);
                    Citadel(98, 150, 56, 47);
                    Bridge(0, 122, 26, 28, 72);
                    Plate(S.Rise(S.Box(0, -28, 66, 54, 14), 44, 6, Metal.Steel, 0.95), 15, 0.7);
                    Heart(0, 18, 30, 46);
                    Plate(S.Rise(S.Box(0, 240, 286, 50, 10), 44, 5, Metal.Steel, 1.0), 14, 0.7);
                    foreach (var y in new[] { 188.0, 214.0 }) Turret(26, y, 10, 42, 3);
                    foreach (var y in new[] { -232.0, -208.0 }) Turret(32, y, 10, 34, 3);
                    Lamps(78, -130, 320, 20);
                    Nozzle(29, h, 23);
                    Nozzle(76, 352, 16);
                    Nozzle(128, 326, 25);
                    break;
            }
        }

        protected virtual void Launcher(double x, double from, double to, double r)
        {
            S.Rise(S.Box(x, from, to, r, r * 0.25), r * 1.4, r * 0.5);
            foreach (var y in new[] { from + r * 1.2, (from + to) / 2, to - r * 2.5 }) S.Sink(S.Box(x, y, y + U, r), U);
            S.Rivets(S.Box(x, from, to, r), 1.6 * U, 5 * U);
            S.Color(S.Box(x, from + r * 1.8, from + r * 2.6, r));
            S.Sink(S.Disc(x, from + r * 0.45, r * 0.6), r * 0.8, Metal.Void);
        }

        protected virtual void Dish(double x, double y, double r)
        {
            S.Rise(S.Disc(x, y, r), r * 0.42, r * 0.15, Metal.Steel, 1.1);
            S.Sink(S.Disc(x, y, r * 0.82), r * 0.2);
            S.Rim(S.Disc(x, y, r), r * 0.5, 0.8 * U, 0.6 * U);
            for (var i = 0; i < 6; i++) S.Sink(S.Bar(x, y, x + Math.Cos(i * Math.PI / 3) * r * 0.8, y + Math.Sin(i * Math.PI / 3) * r * 0.8, 0.45 * U), 0.6 * U);
            S.Tube(x, y, x, y - r * 0.5, 0.5 * U, r * 0.6, Metal.Bright);
            S.Dome(x, y, r * 0.2, r * 0.5, 0.8, Metal.Dark, 1.3);
            S.Light(S.Disc(x, y, r * 0.1), Metal.Lamp, 1.6);
        }

        protected virtual void Ram(double h)
        {
            foreach (var (k, z) in new[] { (0.0, 0.2), (0.16, 0.3), (0.32, 0.4) })
            {
                var top = (-1 + k * 0.9) * h;
                var w = (0.62 - k * 0.55) * h;
                var wedge = S.Rise(S.Body((0.05 * h, top), (w * 0.55, top + 0.3 * h), (w, top + 0.72 * h), (w * 0.92, top + 0.86 * h), (w * 0.45, top + 0.62 * h), (0.0, top + 0.5 * h)), z * h, 0.07 * h, k == 0 ? Metal.Dark : Metal.Steel, k == 0 ? 1.5 : 1.05);
                S.Rim(wedge, 0.045 * h, 0.9 * U, 0.8 * U);
            }
            S.Color(S.Shape(true, (0.2 * h, -0.46 * h), (0.26 * h, -0.38 * h), (0.26 * h, -0.22 * h), (0.2 * h, -0.3 * h)));
            S.Color(S.Shape(true, (0.09 * h, -0.62 * h), (0.15 * h, -0.54 * h), (0.15 * h, -0.38 * h), (0.09 * h, -0.46 * h)));
        }

        void Citadel(double from, double to, double w, double h)
        {
            foreach (var (k, trim, z) in new[] { (1.0, 0.0, 1.0), (0.76, 0.08, 1.25), (0.54, 0.16, 1.5) })
                Plate(S.Rise(S.Box(0, from + (to - from) * trim, to - (to - from) * trim * 0.6, w * k, w * 0.2), h * z, w * 0.08, Metal.Steel, 1.0 + 0.06 * k), 10, 0.5);
        }

        protected abstract void Regalia(double h, double w, double flank, double pod);

        void Heart(double x, double y, double r, double z)
        {
            S.Rise(S.Disc(x, y, r * 1.5), z, r * 0.25, Metal.Dark, 1.2);
            S.Sink(S.Disc(x, y, r * 1.05), r * 0.35, Metal.Void);
            S.Light(S.Disc(x, y, r * 0.78), Metal.Core, 0.9);
            S.Light(S.Disc(x, y, r * 0.45), Metal.Core, 1.6);
            for (var i = 0; i < 3; i++) S.Rise(S.Bar(x + 0.001, y - r * 1.1 + i * r * 1.1, x + r * 1.1, y - r * 1.1 + i * r * 1.1, r * 0.09), z, r * 0.05, Metal.Steel);
        }

        protected virtual void Shield(double h)
        {
            var plow = S.Rise(S.Body((0.36 * h, -h), (0.72 * h, -0.86 * h), (0.96 * h, -0.5 * h), (0.96 * h, -0.2 * h), (0.74 * h, -0.28 * h), (0.5 * h, -0.5 * h), (0.0, -0.58 * h)), 0.3 * h, 0.09 * h);
            Plate(plow, 0.12 * h, 0.15);
            var crest = S.Rise(S.Body((0.28 * h, -0.95 * h), (0.64 * h, -0.8 * h), (0.85 * h, -0.5 * h), (0.85 * h, -0.36 * h), (0.68 * h, -0.5 * h), (0.42 * h, -0.68 * h), (0.0, -0.72 * h)), 0.37 * h, 0.05 * h, Metal.Steel, 1.12);
            S.Rim(crest, 0.03 * h, 0.8 * U, 0.7 * U);
            foreach (var x in new[] { 0.14, 0.34, 0.54, 0.74 }) S.Sink(S.Bar(x * h, -h, x * h * 0.82, -0.3 * h, 0.5 * U), 0.8 * U);
            S.Color(S.Shape(true, (0.72 * h, -0.62 * h), (0.8 * h, -0.52 * h), (0.8 * h, -0.4 * h), (0.72 * h, -0.5 * h)));
        }

        void Deck(double h)
        {
            Wing(0.5 * h, 0.44 * h, 0.8 * h, 0.4 * h, 0.07 * h);
            Flank(28, -0.72 * h, 0.9 * h, 13, 9);
            Main(-0.9 * h, 0.94 * h, 0.26 * h, 0.2);
            var deck = S.Rise(S.Body((0.1 * h, -h), (0.2 * h, -0.93 * h), (0.2 * h, 0.86 * h), (0.14 * h, 0.92 * h)), 0.22 * h, 0.03 * h, Metal.Deck, 1.0);
            S.Rim(deck, 1.4 * U, 0.8 * U, 0.5 * U);
            S.Panels(deck, 9, 12, 0.7 * U, 0.35 * U, 2 * U, Salt++);
            for (var y = -0.62; y < 0.4; y += 0.11) S.Shade(S.Box(0, y * h, (y + 0.055) * h, 0.55 * U), 2.1);
            S.Shade(S.Box(0.155 * h, -0.62 * h, 0.8 * h, 0.4 * U), 1.9);
            Lamps(0.178 * h, -0.6 * h, 0.8 * h, 0.1 * h);
            foreach (var y in new[] { -0.2, 0.12 }) S.Rim(S.Box(0.085 * h, y * h, (y + 0.16) * h, 0.05 * h), 0.6 * U, 0.8 * U, 0.8 * U);
            Hazard(0, 0.74 * h, 0.12 * h, 0.05 * h);
            for (var i = 0; i < 4; i++)
            {
                var y = (-0.12 + i * 0.19) * h;
                S.Sink(S.Box(29, y, y + 0.12 * h, 6), 4, Metal.Void);
                S.Light(S.Box(29, y + 0.1 * h, y + 0.12 * h, 5.4), Metal.Lamp, 1.1);
            }
            Island(0.24 * h, 0.2 * h, h);
            Nozzle(0.1 * h, h, 0.07 * h);
            Nozzle(28, 0.98 * h, 0.08 * h);
        }

        void Island(double x, double y, double h)
        {
            Slab.Zone One(double a, double b, double half) => S.Shape(false, (x - half, y + a), (x + half * 0.5, y + a), (x + half, y + a + half * 0.5), (x + half, y + b), (x - half, y + b));
            S.Rise(One(-0.16 * h, 0.2 * h, 0.065 * h), 0.3 * h, 0.015 * h, Metal.Steel, 1.12);
            S.Rise(One(-0.12 * h, 0.06 * h, 0.045 * h), 0.36 * h, 0.012 * h, Metal.Steel, 1.2);
            S.Light(S.Shape(false, (x - 0.035 * h, y - 0.105 * h), (x + 0.03 * h, y - 0.105 * h), (x + 0.03 * h, y - 0.085 * h), (x - 0.035 * h, y - 0.085 * h)), Metal.Lamp, 1.2);
            S.Rise(One(0.0, 0.14 * h, 0.03 * h), 0.4 * h, 0.01 * h, Metal.Dark, 1.3);
        }

        protected virtual (double X, double Y)[] Facets => [(0.03, -1), (0.2, -0.45), (0.86, 0.62), (0.8, 0.78), (0.42, 0.62), (0.3, 0.92), (0.0, 0.8)];

        void Shadow(double h)
        {
            var p = Facets;
            (double X, double Y)[] At(double k, double dy) => [.. p.Select(q => (q.X * h * k, (q.Y * k + dy) * h))];
            var skin = S.Rise(S.Body(At(1, 0)), 0.16 * h, 0.13 * h, Metal.Dark, 1.05);
            S.Rim(skin, 0.05 * h, 0.8 * U, 0.6 * U);
            var back = S.Rise(S.Body((0.02 * h, -0.62 * h), (0.16 * h, -0.2 * h), (0.24 * h, 0.4 * h), (0.14 * h, 0.72 * h), (0.0, 0.76 * h)), 0.27 * h, 0.13 * h, Metal.Dark, 1.2);
            S.Rim(back, 0.06 * h, 0.8 * U, 0.6 * U);
            foreach (var (a, b) in new[] { (-0.1, 0.5), (0.12, 0.62), (0.34, 0.72) })
            {
                S.Sink(S.Bar(0.2 * h, a * h, 0.62 * h, b * h, 0.4 * U), 0.7 * U);
                S.Sink(S.Bar(0.2 * h, a * h, 0.12 * h, (a + 0.1) * h, 0.4 * U), 0.7 * U);
            }
            S.Sink(S.Box(0.06 * h, 0.02 * h, 0.3 * h, 0.035 * h), 0.05 * h, Metal.Void);
            Canopy(-0.4 * h, 0.06 * h);
            S.Color(S.Bar(0.66 * h, 0.5 * h, 0.78 * h, 0.66 * h, 0.035 * h), 0.8);
            foreach (var x in new[] { 0.09, 0.2 })
            {
                S.Sink(S.Box(x * h, 0.6 * h, 0.72 * h, 0.05 * h), 0.05 * h, Metal.Void);
                S.Light(S.Box(x * h, 0.67 * h, 0.7 * h, 0.04 * h), Metal.Flare, 1.0);
            }
            S.Nozzles.Add((0.16 * h, 0.86 * h, 0.07 * h));
            S.Nozzles.Add((-0.16 * h, 0.86 * h, 0.07 * h));
        }
    }
}
