using SandboxShip.Sim.Data;

namespace SandboxShip.Sim;

public enum GunShape { Laser, HeavyLaser, Ray, Flak, Beam, Burst, Swarm, Ion, Torpedo, Rail, Rocket }

public readonly record struct Lantern(double X, double Y, bool Blink);

public sealed record Stronghold(int W, int H, byte[] Sprite, byte[] Color, byte[] Facing, double PerUnit, IReadOnlyList<Lantern> Lanterns);

public static partial class Warships
{
    static Stronghold Raise(Faction f, double halfW, double halfH, double perUnit, int seed, Action<Yard> draw)
    {
        var s = new Slab(halfW + 2, halfH + 2, perUnit, seed + (int)f * 101);
        var y = YardOf(f, s, seed + (int)f * 101);
        draw(y);
        s = s.Trim(0);
        var (sprite, color, facing) = s.Render(LiveryOf(f));
        return new Stronghold(s.Width, s.Height, sprite, color, facing, s.PerUnit, y.Lanterns);
    }

    public static Stronghold Station(Faction f, int level)
    {
        var half = level switch { 1 => 140.0, 2 => 152, 3 or 4 => 190, _ => 198 };
        return Raise(f, level == 3 ? 160 : half, half, 0.74, 4000 + level, y => y.Fortress(level));
    }

    public static Stronghold Part(Faction f, HardpointRole role, GunShape gun)
    {
        var r = Hardpoints.Defs[role].Radius;
        return Raise(f, r * 1.4, r * (role is HardpointRole.Turret or HardpointRole.HeavyTurret ? 1.9 : 1.4), 1.5, 4100 + (int)role * 13 + (int)gun, y => y.Fitting(role, gun, r));
    }

    public static Stronghold Building(Faction f, BuildableType type, int level)
    {
        var r = Buildables.Defs[type].Radius;
        return Raise(f, r * 1.4, r * 1.4, 1.4, 4300 + (int)type * 7 + level, y => y.Works(type, level, r));
    }

    public static Stronghold? BuildingGun(Faction f, BuildableType type, int level)
    {
        GunShape? gun = (type, level) switch
        {
            (BuildableType.Platform, 1) => GunShape.Laser,
            (BuildableType.Platform, 2) => GunShape.HeavyLaser,
            (BuildableType.Platform, _) => GunShape.Ray,
            (BuildableType.Outpost, 1) => GunShape.Flak,
            (BuildableType.Outpost, 2) => GunShape.Laser,
            (BuildableType.Outpost, _) => GunShape.HeavyLaser,
            (BuildableType.IonCannon, _) => GunShape.Ion,
            (BuildableType.Spire, _) => GunShape.Ray,
            _ => null,
        };
        var r = Buildables.Defs[type].Radius;
        if (type == BuildableType.Mine)
        {
            var wheel = r * (0.4 + (level - 1) * 0.05);
            return Raise(f, wheel * 1.15, wheel * 1.15, 1.4, 4500 + level, y => y.Drill(wheel, 4 + 2 * level));
        }
        if (gun is not GunShape g) return null;
        var size = type switch { BuildableType.IonCannon => r * 0.88, BuildableType.Spire => r * (0.6 + level * 0.06), BuildableType.Outpost => r * (0.3 + level * 0.04), _ => r * (0.45 + level * 0.06) };
        var reach = type == BuildableType.IonCannon && level >= 2 ? 1.3 : 1;
        return Raise(f, size * 1.3, size * (reach > 1 ? 3 : 2.7), 1.4, 4600 + (int)type * 5 + level, y => y.Weapon(g, size, type == BuildableType.IonCannon || level >= 3, reach));
    }

    public static Stronghold? BuildingRig(Faction f, BuildableType type, int level)
    {
        if (type is not (BuildableType.Lab or BuildableType.Relay or BuildableType.Outpost or BuildableType.RepairDock)) return null;
        var r = Buildables.Defs[type].Radius;
        return Raise(f, r * 1.2, r * 1.2, 1.4, 4700 + (int)type * 5 + level, y => y.Rig(type, level, r));
    }

    public static Stronghold StarLance(Faction f) => Raise(f, 62, 66, 1.3, 4900, y => y.Lance());

    abstract partial class Yard
    {
        public List<Lantern> Lanterns { get; } = [];

        protected abstract (double X, double Y)[] Outline { get; }
        protected virtual double Taper => 0.1;

        protected static (double X, double Y)[] Whole(params (double X, double Y)[] half) => [.. half, .. half.Reverse().Where(p => p.X != 0).Select(p => (-p.X, p.Y))];

        protected Slab.Zone Foot(double cx, double cy, double rx, double ry) => S.Shape(cx > 0, [.. Outline.Select(p => (cx + p.X * rx, cy + p.Y * ry))]);

        protected Slab.Zone Slat(double ax, double ay, double bx, double by, double half0, double half1)
        {
            var len = Math.Max(1e-6, Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay)));
            var (nx, ny) = (-(by - ay) / len, (bx - ax) / len);
            return S.Shape(ax > 0.01 || bx > 0.01, (ax + nx * half0, ay + ny * half0), (bx + nx * half1, by + ny * half1), (bx - nx * half1, by - ny * half1), (ax - nx * half0, ay - ny * half0));
        }

        protected Slab.Zone Arc(double r, double half, double from, double to)
        {
            const int Steps = 8;
            var p = new List<(double, double)>();
            for (var i = 0; i <= Steps; i++) p.Add((Math.Cos(from + (to - from) * i / Steps) * (r + half), Math.Sin(from + (to - from) * i / Steps) * (r + half)));
            for (var i = Steps; i >= 0; i--) p.Add((Math.Cos(from + (to - from) * i / Steps) * (r - half), Math.Sin(from + (to - from) * i / Steps) * (r - half)));
            return S.Shape(true, [.. p]);
        }

        protected virtual Slab.Zone Tier(Slab.Zone a, double h, double edge, double unit, double detail = 0.35, Metal m = Metal.Steel, double shade = 1)
        {
            S.Rise(a, h, edge, m, shade);
            Plate(a, unit, detail);
            return a;
        }

        public void Lit(double x, double y, bool blink = false)
        {
            S.Light(S.Disc(x, y, 0.9 * U), Metal.Lamp, 1.4);
            Lanterns.Add(new(x, y, blink));
            if (x > 0) Lanterns.Add(new(-x, y, blink));
        }

        public virtual void Truss(double ax, double ay, double bx, double by, double w, double h)
        {
            var len = Math.Max(1e-6, Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay)));
            var (ux, uy) = ((bx - ax) / len, (by - ay) / len);
            var (nx, ny) = (-uy * w * 0.82, ux * w * 0.82);
            S.Rise(Slat(ax, ay, bx, by, w * 0.8, w * 0.8), h * 0.45, 0.5 * U, Metal.Dark, 0.9);
            for (var t = 0.0; t < len - w * 0.5; t += w * 1.5)
            {
                var e = Math.Min(len, t + w * 1.5);
                S.Tube(ax + ux * t + nx, ay + uy * t + ny, ax + ux * e - nx, ay + uy * e - ny, Math.Max(0.45 * U, w * 0.1), h * 0.5, Metal.Steel, 0.9);
            }
            foreach (var k in new[] { -1.0, 1.0 }) S.Tube(ax + nx * k, ay + ny * k, bx + nx * k, by + ny * k, Math.Max(0.7 * U, w * 0.22), h * 0.55, Metal.Steel, 1.05);
        }

        public virtual void Annex(double x, double y, double hw, double hh, double h)
        {
            var unit = Unit(Math.Min(hw, hh));
            Tier(Foot(x, y, hw, hh), h * 0.78, Math.Max(0.9 * U, Math.Min(hw, hh) * 0.14), unit, 0.25);
            Tier(Foot(x, y, hw * 0.76, hh * 0.76), h, Math.Max(0.8 * U, Math.Min(hw, hh) * 0.1), unit, 0.25, Metal.Steel, 1.08);
        }

        public virtual void Hub(double y, double r, double h)
        {
            foreach (var (k, z, shade) in new[] { (1.0, 0.5, 0.94), (0.8, 0.76, 1.04), (0.56, 1.0, 1.12) })
                Tier(Foot(0, y, r * k, r * k), h * z, Math.Max(U, r * 0.06), Unit(r * 0.42), 0.4, Metal.Steel, shade);
            if (r > 24 * U) Dress(y, r, h);
        }

        protected abstract void Dress(double y, double r, double h);
        public abstract void Core(double y, double r, double h);
        public abstract void Hoop(double r, double w, double h);

        protected virtual void Rampart(double r, double w, double h)
        {
            Hoop(r, w, h);
            foreach (var deg in new[] { 14, 30, 60, 76 }) foreach (var s in new[] { -1, 1 }) Merlon(s * deg * Math.PI / 180, r + w * 0.7, w * 0.9, w * 0.42, h * 1.15);
        }

        protected virtual void Merlon(double a, double from, double len, double half, double h)
        {
            var (c, s) = (Math.Cos(a), Math.Sin(a));
            var block = S.Rise(Slat(c * (from - half), s * (from - half), c * (from + len), s * (from + len), half, half * Taper), h, half * 0.5, Metal.Steel, 1.1);
            S.Rim(block, 1.1 * U, 0.7 * U, 0.6 * U);
            Lit(c * (from + len * 0.45), s * (from + len * 0.45));
        }

        public virtual void Cells(double x, double y, double hw, double hh, double h)
        {
            S.Rise(S.Box(x, y - hh, y + hh, hw), h, 0.6 * U, Metal.Steel, 0.8);
            var (nx, ny) = (Math.Max(2, (int)(hw / (3 * U))), Math.Max(2, (int)(hh / (2.4 * U))));
            var (sx, sy) = ((2 * hw - 1.4 * U) / nx, (2 * hh - 1.4 * U) / ny);
            for (var i = 0; i < nx; i++)
                for (var j = 0; j < ny; j++)
                {
                    var (cx, cy) = (x - hw + 0.7 * U + (i + 0.5) * sx, y - hh + 0.7 * U + (j + 0.5) * sy);
                    S.Light(S.Box(cx, cy - sy / 2 + 0.3 * U, cy + sy / 2 - 0.3 * U, sx / 2 - 0.3 * U), Metal.Glass);
                }
        }

        void Post(HardpointRole role, double x, double y) => Socket(role, x, y, Hardpoints.Defs[role].Radius * 0.95);

        public void Fortress(int level)
        {
            double[] both = [-1, 1];
            foreach (var s in both) Truss(0, s * 60, 0, s * 96, 13, 11);
            if (level >= 3) foreach (var s in both) Truss(0, s * 98, 0, s * 148, 11, 11);
            if (level >= 2) Truss(62, 0, 103, 0, 10, 11);
            if (level >= 4) Truss(105, 0, 148, 0, 11, 11);
            foreach (var s in both) Truss(44, s * 42, 75, s * 70, 8, 11);
            if (level >= 3) foreach (var s in both) Truss(75, s * 70, 106, s * 106, level >= 5 ? 8 : 5, 10);
            if (level is 3 or 4) foreach (var s in both) Cells(47, s * 150, 16, 10, 7);
            if (level == 4) foreach (var s in both) Cells(150, s * 47, 10, 16, 7);
            foreach (var s in both) Cells(48, s * 102, 16, 9, 7);
            if (level >= 2) Hoop(126, 8.5, 15);
            if (level >= 5) Rampart(146, 15, 19);
            if (level == 4)
                foreach (var k in new[] { -3, -1, 1, 3 }) Merlon(k * Math.PI / 8, 134, 14, 6, 17);
            foreach (var s in both) Annex(75, s * 70, 21, 21, 20);
            foreach (var s in both) Annex(0, s * 100, 34, 22, 23);
            if (level >= 2) Annex(105, 0, 21, 28, 21);
            if (level >= 3) foreach (var s in both) Annex(0, s * 150, 29, 25, 22);
            if (level >= 4) Annex(150, 0, 25, 29, 22);
            if (level >= 5) foreach (var s in both) Annex(106, s * 106, 25, 25, 24);
            else if (level >= 3) Annex(106, 106, 20, 20, 18);
            Hub(0, 76, 44);
            Core(0, 17 + level * 2, 46);
            if (level is 3 or 4) Dish(106, -106, 15);
            var laid = new HashSet<(double, double)>();
            for (var l = 0; l < level; l++)
                foreach (var slot in Sim.Data.Station.Levels[l].Hardpoints)
                    if (laid.Add((Math.Abs(slot.X), slot.Y))) Post(slot.Role, Math.Abs(slot.X), slot.Y);
            var doctrine = Sim.Data.Station.DoctrineSlot;
            if (level >= 3 && laid.Add((doctrine.X, doctrine.Y))) Post(HardpointRole.Shield, doctrine.X, doctrine.Y);
            foreach (var s in both)
            {
                Lit(28, s * 117, true);
                if (level < 5) Lit(91, s * 70);
            }
            if (level >= 2) Lit(121, 21, true);
        }

        void Collar(double r, double h)
        {
            Tier(Foot(0, 0, r * 1.02, r * 1.02), h, r * 0.12, Math.Max(3.2 * U, r * 0.4), 0, Metal.Steel, 0.86);
            S.Rise(Foot(0, 0, r * 0.8, r * 0.8), h * 1.25, r * 0.08, Metal.Dark, 1.25);
        }

        public void Fitting(HardpointRole role, GunShape gun, double r)
        {
            switch (role)
            {
                case HardpointRole.Turret or HardpointRole.HeavyTurret:
                    Collar(r, r * 0.3);
                    Weapon(gun, r * 0.74, role == HardpointRole.HeavyTurret, 1);
                    break;
                case HardpointRole.Hangar:
                    Collar(r, r * 0.3);
                    foreach (var x in new[] { 0.72 }) Tier(S.Box(x * r, -r * 0.8, r * 0.8, r * 0.2, r * 0.05), r * 0.7, r * 0.08, 4 * U, 0);
                    Tier(S.Box(0, -r * 0.86, -r * 0.5, r * 0.8, r * 0.1), r * 0.8, r * 0.08, 4 * U, 0, Metal.Steel, 1.1);
                    S.Sink(S.Box(0, -r * 0.5, r * 0.8, r * 0.5), r * 0.5, Metal.Void);
                    S.Shade(S.Box(0, -r * 0.5, r * 0.8, r * 0.5), 1.6);
                    for (var y = -0.3; y < 0.75; y += 0.26) S.Light(S.Box(0.4 * r, y * r, y * r + 1.1 * U, 0.6 * U), Metal.Lamp, 1.2);
                    S.Light(S.Box(0, r * 0.66, r * 0.78, r * 0.4), Metal.Lamp, 1.0);
                    S.Color(S.Box(0, -r * 0.76, -r * 0.6, r * 0.5));
                    Lit(r * 0.72, r * 0.6, true);
                    break;
                case HardpointRole.Shield:
                    Collar(r, r * 0.3);
                    foreach (var a in new[] { -0.9, 0.0, 0.9 })
                    {
                        var (c, s) = (Math.Cos(a), Math.Sin(a));
                        S.Rise(Slat(c * r * 0.3, s * r * 0.3, c * r * 0.96, s * r * 0.96, r * 0.17, r * 0.1), r * 0.62, r * 0.07, Metal.Steel, 1.1);
                        S.Light(S.Bar(c * r * 0.58, s * r * 0.58, c * r * 0.84, s * r * 0.84, 0.6 * U), Metal.Lamp, 1.3);
                    }
                    Core(0, r * 0.46, r * 0.8);
                    Lit(r * 0.9, 0);
                    break;
                case HardpointRole.Shipyard:
                    Collar(r, r * 0.25);
                    S.Sink(S.Box(0, -r * 0.62, r * 0.62, r * 0.52), r * 0.25, Metal.Dark);
                    foreach (var s in new[] { -1.0, 1.0 }) Truss(-r * 0.8, s * r * 0.78, r * 0.8, s * r * 0.78, r * 0.13, r * 0.9);
                    Truss(r * 0.76, -r * 0.8, r * 0.76, r * 0.8, r * 0.13, r * 0.95);
                    S.Rise(S.Body((0.04 * r, -0.5 * r), (0.2 * r, -0.1 * r), (0.26 * r, 0.4 * r), (0.0, 0.46 * r)), r * 0.35, r * 0.1, Metal.Bright, 0.8);
                    foreach (var y in new[] { -0.22, 0.02, 0.26 }) S.Sink(S.Box(0, y * r, y * r + 0.8 * U, r * 0.3), 0.8 * U);
                    Tier(S.Box(0, -r * 0.12, r * 0.12, r * 0.94, r * 0.04), r * 0.95, 0.7 * U, 5 * U, 0, Metal.Steel, 1.12);
                    Hazard(0, -r * 0.07, r * 0.6, r * 0.14);
                    Lit(r * 0.76, -r * 0.76, true);
                    Lit(r * 0.76, r * 0.76, true);
                    break;
                case HardpointRole.Market:
                    Collar(r, r * 0.25);
                    S.Rise(S.Box(0.66 * r, 0, r * 1.2, r * 0.12, r * 0.03), r * 0.5, 0.6 * U, Metal.Steel, 1.1);
                    for (var j = 0; j < 4; j++)
                        foreach (var x in new[] { 0.0, 0.42, 0.8 })
                        {
                            var y = (-0.76 + j * 0.27) * r;
                            var box = S.Rise(S.Box(x * r, y, y + r * 0.23, x == 0 ? r * 0.19 : r * 0.17), r * (0.6 + 0.1 * ((j + (int)(x * 5)) % 2)), 0.5 * U, (j + (int)(x * 5)) % 3 == 1 ? Metal.Dark : Metal.Steel, 0.9 + 0.12 * ((j * 2 + (int)(x * 5)) % 3));
                            S.Rim(box, U, 0.7 * U, 0.5 * U);
                            if ((j * 2 + (int)(x * 5)) % 5 == 2) S.Color(box);
                        }
                    S.Light(S.Box(0, r * 0.5, r * 0.6, r * 0.4), Metal.Lamp, 1.1);
                    Lit(r * 0.66, r * 1.1, true);
                    break;
                case HardpointRole.Engine:
                    Nozzle(0, r * 0.95, r * 0.6);
                    break;
                default:
                    Collar(r, r * 0.3);
                    break;
            }
        }

        protected virtual void Casing(double r, double h) => Annex(0, 0, r, r, h);

        void Barrel(double x, double from, double to, double half, double h)
        {
            S.Tube(x, -from, x, -to, half, h, Metal.Dark, 1.7);
            S.Tube(x, -to + half * 2.4, x, -to + half, half * 1.45, h, Metal.Dark, 1.3);
            S.Light(S.Box(x, -to, -to + 0.9 * U, half * 0.7), Metal.Lamp, 1.1);
        }

        public void Weapon(GunShape gun, double r, bool heavy, double reach)
        {
            var h = r * 0.6;
            switch (gun)
            {
                case GunShape.Laser:
                    Turret(0, 0, r * 0.86, h, heavy ? 3 : 2);
                    if (r > 8 * U) Casing(r * 0.6, h * 2.3);
                    break;
                case GunShape.HeavyLaser:
                    Turret(0, 0, r * 0.98, h, 3);
                    foreach (var y in new[] { 1.2, 1.5 }) S.Rise(S.Box(0, -r * y, -r * y + Math.Max(U, r * 0.12), r * 0.52, r * 0.04), h + r * 0.75, 0.4 * U, Metal.Steel, 1.1);
                    if (r > 8 * U) Casing(r * 0.7, h * 2.4);
                    break;
                case GunShape.Ray:
                    foreach (var x in heavy ? new[] { 0.36 } : [0.0])
                    {
                        S.Rise(S.Box(x * r, -r * 2.2, 0, r * (heavy ? 0.24 : 0.3), r * 0.06), h * 1.5, r * 0.08, Metal.Dark, 1.5);
                        for (var t = 0.95; t < 2.1; t += 0.3) S.Rise(S.Box(x * r, -r * t - r * 0.12, -r * t, r * (heavy ? 0.33 : 0.42), r * 0.05), h * 1.75, 0.5 * U, Metal.Steel, 1.1);
                        S.Light(S.Box(x * r, -r * 2.25, -r * 0.8, Math.Max(0.6 * U, r * 0.045)), Metal.Flare, 1.3);
                    }
                    Casing(r * 0.86, h * 1.9);
                    break;
                case GunShape.Flak:
                    foreach (var x in new[] { 0.24, 0.56 }) Barrel(x * r, 0, r * (x < 0.3 ? 1.8 : 1.6), Math.Max(0.6 * U, r * 0.09), h);
                    Casing(r * 0.76, h * 1.5);
                    S.Rise(S.Box(0.72 * r, -r * 0.3, r * 0.4, r * 0.18, r * 0.05), h * 1.2, 0.5 * U, Metal.Dark, 1.6);
                    break;
                case GunShape.Beam:
                    S.Rise(S.Shape(true, (r * 0.2, 0), (r * 0.62, -r * 0.5), (r * 0.56, -r * 1.5), (r * 0.26, -r * 2.15), (r * 0.34, -r * 1.3), (r * 0.18, -r * 0.6)), h * 1.4, r * 0.1, Metal.Steel, 1.1);
                    S.Rise(S.Body((0.02 * r, -r * 1.9), (r * 0.17, -r * 1.3), (0.02 * r, -r * 0.6)), h, r * 0.12, Metal.Dark);
                    S.Light(S.Body((0.02 * r, -r * 1.9), (r * 0.15, -r * 1.3), (0.02 * r, -r * 0.6)), Metal.Flare, 1.5);
                    Casing(r * 0.82, h * 1.6);
                    break;
                case GunShape.Burst:
                    foreach (var x in new[] { 0.0, 0.2, 0.38 }) Barrel(x * r, 0, r * (2.15 - x * 0.4), Math.Max(0.55 * U, r * 0.08), h * (1.25 - x * 0.5));
                    foreach (var t in new[] { 1.0, 1.55 }) S.Rise(S.Box(0, -r * t - r * 0.14, -r * t, r * 0.5, r * 0.1), h * 1.7, 0.5 * U, Metal.Dark, 1.6);
                    Casing(r * 0.82, h * 1.6);
                    break;
                case GunShape.Swarm:
                    Casing(r * 0.8, h);
                    Tier(S.Box(0, -r * 1.5, r * 0.4, r * 0.84, r * 0.1), h * 1.8, r * 0.1, 6 * U, 0);
                    for (var j = 0; j < 3; j++)
                        foreach (var x in new[] { 0.0, 0.5 })
                        {
                            var y = -r * (1.2 - j * 0.5);
                            S.Sink(S.Box(x * r, y - r * 0.17, y + r * 0.17, r * 0.18, r * 0.05), r * 0.3, Metal.Void);
                            S.Light(S.Box(x * r, y - r * 0.06, y + r * 0.06, r * 0.08), Metal.Lamp, 1.2);
                        }
                    break;
                case GunShape.Ion:
                    var tip = r * 1.95 * reach;
                    S.Rise(S.Shape(true, (r * 0.24, 0), (r * 0.66, -r * 0.3), (r * 0.6, -tip * 0.8), (r * 0.36, -tip), (r * 0.26, -tip * 0.86)), h * 1.4, r * 0.1, Metal.Steel);
                    S.Rise(S.Box(0, -tip * 0.86, 0, r * 0.3), h * 0.7, 0.5 * U, Metal.Dark, 1.2);
                    S.Light(S.Box(0, -tip * 0.86, 0, r * 0.1), Metal.Flare, 1.5);
                    for (var t = r * 0.8; t < tip * 0.84; t += r * 0.32) S.Rise(S.Box(0, -t - r * 0.11, -t, r * 0.72, r * 0.05), h * 1.55, 0.5 * U, Metal.Dark, 1.6);
                    Casing(r * 0.82, h * 1.7);
                    break;
                case GunShape.Rail:
                    S.Rise(S.Box(r * 0.3, -r * 2.4, 0, r * 0.15, r * 0.03), h * 1.4, 0.6 * U, Metal.Steel, 1.1);
                    S.Rise(S.Box(0, -r * 2.2, 0, r * 0.18), h * 0.7, 0.4 * U, Metal.Dark);
                    S.Light(S.Box(0, -r * 2.2, 0, Math.Max(0.6 * U, r * 0.07)), Metal.Flare, 1.4);
                    foreach (var t in new[] { 0.95, 1.4, 1.85 }) S.Rise(S.Box(0, -r * t - r * 0.13, -r * t, r * 0.52, r * 0.05), h * 1.6, 0.5 * U, Metal.Dark, 1.7);
                    Casing(r * 0.82, h * 1.7);
                    break;
                case GunShape.Rocket:
                    Casing(r * 0.8, h);
                    var tube = Tier(S.Box(r * 0.42, -r * 1.75, r * 0.45, r * 0.36, r * 0.08), h * 1.7, r * 0.14, 6 * U, 0);
                    S.Sink(S.Box(r * 0.42, -r * 1.7, -r * 1.3, r * 0.24, r * 0.06), r * 0.4, Metal.Void);
                    S.Rise(S.Box(r * 0.42, -r * 1.6, -r * 1.3, r * 0.12, r * 0.06), h * 1.5, r * 0.08, Metal.Bright);
                    S.Color(S.Box(r * 0.42, -r * 1.1, -r * 0.9, r * 0.36));
                    S.Rim(tube, U, 0.6 * U, 0.4 * U);
                    break;
                default:
                    Tier(S.Box(0, -r * 1.85, 0, r * 0.46, r * 0.1), h * 1.3, r * 0.16, 6 * U, 0);
                    S.Sink(S.Box(0, -r * 1.8, -r * 1.4, r * 0.3, r * 0.08), r * 0.4, Metal.Void);
                    S.Light(S.Box(0, -r * 1.6, -r * 1.45, r * 0.16), Metal.Lamp, 1.2);
                    S.Color(S.Box(0, -r * 1.25, -r * 1.05, r * 0.46));
                    Casing(r * 0.84, h * 1.6);
                    break;
            }
        }

        static readonly double[] Tripod = [-Math.PI / 2, Math.PI / 6];

        public void Works(BuildableType type, int level, double r)
        {
            double[] both = [-1, 1];
            switch (type)
            {
                case BuildableType.Platform:
                    foreach (var a in Tripod) Truss(Math.Cos(a) * r * 0.3 + 1e-9, Math.Sin(a) * r * 0.3, a < 0 ? 0 : Math.Cos(a) * r * 1.05, Math.Sin(a) * r * 1.05, r * (level >= 2 ? 0.17 : 0.13), r * 0.3);
                    if (level is 2 or 3) foreach (var (a0, a1) in new[] { (-1.2, 0.16), (0.9, 1.5) }) Tier(Arc(r * 0.92, r * 0.13, a0, a1), r * 0.4, r * 0.05, 5 * U, 0);
                    if (level >= 4) Hoop(r * 1.0, r * 0.14, r * 0.35);
                    foreach (var a in Tripod) Annex(a < 0 ? 0 : Math.Cos(a) * r * 1.02, Math.Sin(a) * r * 1.02, r * (0.2 + level * 0.025), r * (0.2 + level * 0.025), r * 0.45);
                    Hub(0, r * (0.6 + Math.Min(level, 3) * 0.06), r * 0.6);
                    if (level >= 4)
                    {
                        foreach (var s in both) Annex(0, s * r * 1.08, r * 0.34, r * 0.32, r * 0.5);
                        Annex(r * 1.04, 0, r * 0.3, r * 0.32, r * 0.5);
                        foreach (var slot in Buildables.Defs[type].Tiers![2].Hardpoints!) if (slot.Y >= 0) Socket(slot.Role, slot.Y * r / 34, -slot.X * r / 34, r * 0.24);
                    }
                    Lit(0, -r * 1.16, true);
                    Lit(r * 0.98, r * 0.6, true);
                    break;
                case BuildableType.Mine:
                    var reach = r * (0.95 + (level - 1) * 0.06);
                    foreach (var a in Tripod)
                    {
                        var (x, y) = (a < 0 ? 0 : Math.Cos(a) * reach, Math.Sin(a) * reach);
                        Truss(a < 0 ? 0 : Math.Cos(a) * r * 0.2, Math.Sin(a) * r * 0.2, x, y, r * (0.1 + level * 0.02), r * 0.3);
                        Annex(x, y, r * 0.17, r * 0.17, r * 0.36);
                    }
                    Annex(r * 0.48, r * 0.1, r * 0.2, r * 0.17, r * 0.4);
                    if (level >= 2)
                    {
                        S.Tube(r * 0.3, -r * 0.2, r * 0.66, -r * 0.5, r * 0.07, r * 0.2, Metal.Bright, 0.8);
                        Annex(r * 0.68, -r * 0.5, r * 0.22, r * 0.2, r * 0.42);
                    }
                    Tier(Foot(0, 0, r * (0.46 + level * 0.04), r * (0.46 + level * 0.04)), r * 0.42, r * 0.06, 5 * U, 0.3);
                    S.Sink(S.Disc(0, 0, r * 0.32), r * 0.25, Metal.Void);
                    if (level >= 3)
                    {
                        S.Tube(r * 0.07, -reach, r * 0.07, -reach - r * 0.3, 0.7 * U, r * 0.36, Metal.Dark, 1.7);
                        S.Rise(S.Box(0, -reach - r * 0.12, -reach + r * 0.14, r * 0.15, r * 0.03), r * 0.5, 0.6 * U, Metal.Steel, 1.15);
                    }
                    Lit(r * 0.48, r * 0.1, true);
                    break;
                case BuildableType.Outpost:
                    Truss(0, -r, 0, r, r * 0.15, r * 0.35);
                    foreach (var t in level >= 2 ? new[] { -0.52, 0.55, 0.95 } : [0.72])
                    {
                        Truss(0, r * t, r * 0.55, r * t, r * 0.08, r * 0.3);
                        Annex(r * 0.66, r * t, r * 0.25, r * 0.17, r * 0.4);
                        Lit(r * 0.84, r * t, true);
                    }
                    if (level >= 3)
                    {
                        Truss(0, 0, r * 0.7, 0, r * 0.08, r * 0.3);
                        Cells(r * 0.9, 0, r * 0.3, r * 0.27, r * 0.25);
                    }
                    Hub(0, r * 0.5, r * 0.6);
                    Annex(0, -r * 0.86, r * 0.21, r * 0.2, r * 0.42);
                    Annex(0, r * 1.0, r * 0.3, r * 0.17, r * 0.42);
                    break;
                case BuildableType.RepairDock:
                    var arm = level >= 2 ? r * 0.96 : r * 0.8;
                    S.Rise(S.Box(0, -r * 0.6, r * 0.7, arm), r * 0.08, 0.5 * U, Metal.Dark, 0.8);
                    for (var y = -0.5; y < 0.65; y += 0.2) S.Light(S.Box(arm * 0.2, y * r, y * r + 0.9 * U, 0.6 * U), Metal.Lamp, 0.8);
                    Tier(S.Box(arm, -r * 0.86, r * 0.86, r * 0.16, r * 0.04), r * 0.42, r * 0.05, 5 * U, 0.4);
                    Tier(S.Box(0, r * 0.66, r * 0.92, arm), r * 0.42, r * 0.05, 5 * U, 0.4);
                    foreach (var t in level >= 2 ? new[] { -0.42, -0.08, 0.26 } : [-0.3, 0.2])
                    {
                        S.Tube(arm - r * 0.1, r * t, r * 0.52, r * (t - 0.08), r * 0.055, r * 0.4, Metal.Steel, 1.1);
                        S.Tube(r * 0.52, r * (t - 0.08), r * 0.32, r * (t + 0.1), r * 0.045, r * 0.4, Metal.Bright, 0.8);
                        S.Dome(r * 0.52, r * (t - 0.08), r * 0.08, r * 0.4, 0.8, Metal.Dark, 1.6);
                        Lit(r * 0.32, r * (t + 0.1), true);
                    }
                    Annex(arm, -r * 0.86, r * 0.23, r * 0.2, r * 0.55);
                    Annex(0, r * 0.84, r * (level >= 2 ? 0.46 : 0.34), r * 0.22, r * 0.6);
                    if (level >= 2) Annex(arm, r * 0.1, r * 0.2, r * 0.24, r * 0.55);
                    S.Color(S.Box(arm, r * 0.45, r * 0.58, r * 0.16));
                    break;
                case BuildableType.IonCannon:
                    foreach (var s in both) Truss(0, 0, r * 0.76, s * r * 0.76, r * 0.15, r * 0.35);
                    if (level >= 2)
                    {
                        Tier(S.Box(r * 0.96, -r * 0.55, r * 0.55, r * 0.13, r * 0.04), r * 0.4, r * 0.05, 5 * U, 0);
                        S.Light(S.Box(r * 0.96, -r * 0.45, r * 0.45, 0.8 * U), Metal.Flare, 1.2);
                    }
                    foreach (var s in both)
                    {
                        var cap = r * (level >= 2 ? 0.32 : 0.27);
                        Annex(r * 0.76, s * r * 0.76, cap, cap, r * 0.5);
                        foreach (var k in new[] { -0.3, 0.1 }) S.Light(S.Box(r * 0.76, s * r * 0.76 + cap * k, s * r * 0.76 + cap * k + U, cap * 0.45), Metal.Flare, 1.2);
                        Lit(r * 0.98, s * r * 0.98, true);
                    }
                    Hub(0, r * 0.64, r * 0.55);
                    break;
                case BuildableType.Wall:
                    foreach (var s in both) Tier(S.Box(0, s * r * 0.7 - r * 0.22, s * r * 0.7 + r * 0.22, r * 0.66), r * 0.36, r * 0.06, 6 * U, 0);
                    Tier(S.Box(0, -r * 0.3, r * 0.3, r), r * 0.34, r * 0.06, 6 * U, 0);
                    Annex(r * 0.88, 0, r * 0.28, r * (level >= 2 ? 0.96 : 0.74), r * 0.6);
                    if (level >= 2) foreach (var s in both) Annex(r * 0.42, s * r * 0.88, r * 0.22, r * 0.2, r * 0.65);
                    Hub(0, r * 0.58, r * 0.7);
                    Core(0, r * 0.22, r * 0.75);
                    Lit(r * 0.88, r * 0.6);
                    Lit(r * 0.88, -r * 0.6);
                    break;
                case BuildableType.Spire:
                    foreach (var a in new[] { -Math.PI / 6, Math.PI / 6, Math.PI / 2 - 1e-9 })
                    {
                        var (c, s) = (a > 1 ? 0 : Math.Cos(a), Math.Sin(a));
                        Truss(c * r * 0.2, s * r * 0.2, c * r * 1.1, s * r * 1.1, r * (level >= 2 ? 0.26 : 0.2), r * 0.42);
                    }
                    if (level >= 2) Hoop(r * 0.88, r * 0.1, r * 0.4);
                    Hub(0, r * 0.62, r * 0.6);
                    break;
                case BuildableType.Relay:
                    foreach (var s in both)
                    {
                        Truss(0, 0, r * 0.74, s * r * 0.74, r * 0.12, r * 0.3);
                        Annex(r * 0.74, s * r * 0.74, r * 0.26, r * 0.26, r * 0.45);
                        Lit(r * 0.74, s * r * 0.74, true);
                    }
                    Hub(0, r * 0.62, r * 0.55);
                    Core(0, r * 0.26, r * 0.6);
                    break;
                default:
                    Truss(0, 0, 0, -r * 0.9, r * 0.11, r * 0.3);
                    if (level >= 2) Truss(r * 0.1, r * 0.1, r * 0.62, r * 0.92, r * 0.11, r * 0.3);
                    if (level >= 3) Truss(r * 0.2, 0, r * 1.0, r * 0.1, r * 0.11, r * 0.3);
                    Hub(0, r * 0.58, r * 0.4);
                    Dome(0, 0, r * 0.4, r * 0.42);
                    if (level >= 2) Dome(r * 0.62, r * 0.94, r * 0.22, r * 0.3);
                    if (level >= 3) Dome(r * 1.02, r * 0.1, r * 0.2, r * 0.3);
                    Dish(0, -r * 0.98, r * (level >= 3 ? 0.32 : 0.26));
                    Lit(r * 0.5, 0);
                    break;
            }
        }

        void Dome(double x, double y, double r, double h)
        {
            Annex(x, y, r * 1.15, r * 1.15, h);
            S.Dome(x, y, r * 0.86, h, 0.6, Metal.Steel, 0.9);
            S.Light(S.Disc(x, y, r * 0.8), Metal.Glass);
            foreach (var k in new[] { -0.4, 0.0, 0.4 })
            {
                S.Rise(S.Bar(x - r * 0.8 * Math.Sqrt(1 - k * k), y + k * r, x + r * 0.8 * Math.Sqrt(1 - k * k), y + k * r, 0.5 * U), h + r * 0.62, 0.3 * U, Metal.Steel, 1.1);
                S.Rise(S.Bar(x + k * r, y - r * 0.8 * Math.Sqrt(1 - k * k), x + k * r, y + r * 0.8 * Math.Sqrt(1 - k * k), 0.5 * U), h + r * 0.62, 0.3 * U, Metal.Steel, 1.1);
            }
        }

        public void Drill(double r, int teeth)
        {
            S.Rise(S.Disc(0, 0, r * 0.74), r * 0.4, r * 0.15, Metal.Dark, 1.4);
            for (var i = 0; i < teeth; i++)
            {
                var a = -Math.PI / 2 + i * Math.Tau / teeth;
                if (Math.Cos(a) < -1e-6) continue;
                var (c, s, d, e) = (Math.Cos(a), Math.Sin(a), Math.Cos(a + 0.35), Math.Sin(a + 0.35));
                S.Rise(Slat(c * r * 0.3, s * r * 0.3, d * r, e * r, r * 0.17, r * 0.05), r * 0.62, r * 0.08, Metal.Bright, 0.9);
            }
            Tier(Foot(0, 0, r * 0.42, r * 0.42), r * 0.8, r * 0.08, 5 * U, 0);
            S.Light(S.Box(0, -r * 0.16, r * 0.16, r * 0.08), Metal.Lamp, 1.4);
        }

        public void Rig(BuildableType type, int level, double r)
        {
            switch (type)
            {
                case BuildableType.Lab or BuildableType.Relay:
                    var at = r * (type == BuildableType.Lab ? 0.8 : 0.78);
                    Hoop(at, r * 0.055, r * 0.3);
                    var count = type == BuildableType.Relay ? 2 : level >= 3 ? 6 : 4;
                    for (var i = 0; i < count; i++)
                    {
                        var a = -Math.PI / 2 + i * Math.Tau / count;
                        if (Math.Cos(a) < -1e-6) continue;
                        var (x, y) = (Math.Cos(a) < 1e-6 ? 0 : Math.Cos(a) * at, Math.Sin(a) * at);
                        Annex(x, y, r * 0.12, r * 0.12, r * 0.45);
                        S.Light(S.Disc(x, y, r * 0.04), Metal.Flare, 1.5);
                    }
                    break;
                case BuildableType.Outpost:
                    var wide = r * (0.32 + level * 0.04);
                    S.Rise(S.Shape(false, Whole((0, -r * 0.02), (wide * 0.6, -r * 0.05), (wide, -r * 0.16), (wide, -r * 0.06), (wide * 0.6, r * 0.07), (0, r * 0.1))), r * 0.3, r * 0.04, Metal.Steel, 1.15);
                    S.Tube(0, 0, 0, -r * 0.24, 0.6 * U, r * 0.32, Metal.Bright);
                    S.Rise(S.Disc(0, r * 0.04, r * 0.08), r * 0.4, r * 0.03, Metal.Dark, 1.5);
                    S.Light(S.Disc(0, -r * 0.24, 0.9 * U), Metal.Lamp, 1.6);
                    break;
                default:
                    var arm = level >= 2 ? r * 0.96 : r * 0.8;
                    Truss(-arm, 0, arm, 0, r * 0.08, r * 0.6);
                    Tier(S.Box(arm, -r * 0.13, r * 0.13, r * 0.09, r * 0.02), r * 0.6, 0.6 * U, 5 * U, 0);
                    Tier(S.Box(0, -r * 0.12, r * 0.12, r * 0.13, r * 0.03), r * 0.7, 0.6 * U, 5 * U, 0, Metal.Steel, 1.15);
                    S.Light(S.Box(0, -r * 0.04, r * 0.04, r * 0.05), Metal.Lamp, 1.4);
                    break;
            }
        }

        public void Lance()
        {
            foreach (var y in new[] { -20.0, 6.0, 40.0 }) Truss(0, y, 34, y, 4.5, 9);
            Flank(38, -14, 52, 8, 11);
            Prong(17, -61, 14, 8, 15);
            S.Rise(S.Box(0, -40, 10, 5), 6, 0.6 * U, Metal.Dark, 1.2);
            S.Light(S.Box(0, -40, 10, 1.6), Metal.Flare, 1.6);
            Annex(0, 46, 21, 13, 17);
            Hub(16, 27, 24);
            Core(16, 9.5, 26);
        }
    }
}
