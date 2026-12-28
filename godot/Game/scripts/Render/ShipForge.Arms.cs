using SandboxShip.Sim.Data;

namespace SandboxShip.Render;

public static partial class ShipForge
{
    const double ArmLength = 2.15, ArmBulk = 1.3;

    static Built Arm(Faction f)
    {
        var r = P(Hardpoints.Defs[HardpointRole.Arm].Radius) * ArmBulk;
        var y = new Yard((int)Math.Ceiling(r * 1.25) + 1, (int)Math.Ceiling(r * ArmLength) + 1, f, 900);
        var c = y.C;
        var cy = y.Cy;
        var top = cy - r * ArmLength + 1;
        c.Raise(c.Rect(-r * 0.95, cy - r * 0.35, r * 0.95, cy + r * 0.85), M.Plate, 5, 2);
        c.Inset(c.Rect(-r * 0.95, cy - r * 0.35, r * 0.95, cy + r * 0.85), 1.6f, 0.9f);
        y.K.Base(HardpointRole.Turret, 0, cy + r * 0.2, r * 0.9);
        switch (f)
        {
            case Faction.Klaed: Anvil(y, r, cy, top); break;
            case Faction.Nairan: Spear(y, r, cy, top); break;
            case Faction.Nautolan: Dart(y, r, cy, top); break;
            case Faction.Orghast: Thrower(y, r, cy, top); break;
            case Faction.Vahri: Hook(y, r, cy, top); break;
            case Faction.Aelith: Facets(y, r, cy, top); break;
            case Faction.Xyrr: Comb(y, r, cy, top); break;
            case Faction.Mekhane: Rings(y, r, cy, top); break;
        }
        return y.Paint();
    }

    static void Anvil(Yard y, double r, double cy, double top)
    {
        var c = y.C;
        c.Raise(c.Rect(-r * 0.8, cy - r * 0.35, r * 0.8, cy + r * 0.95), M.Hull, 9, 2);
        c.Raise(c.Rect(-r * 0.46, top + r * 0.4, r * 0.46, cy), M.Plate, 11, 2.5f);
        for (var b = top + r * 0.75; b < cy - r * 0.3; b += r * 0.32) c.Raise(c.Rect(-r * 0.54, b, r * 0.54, b + r * 0.13), M.Trim, 12, 1);
        c.Raise(c.Rect(-r * 0.68, top, r * 0.68, top + r * 0.52), M.Hull, 13, 1.5f);
        c.Carve(c.Rect(r * 0.4, top + r * 0.12, r * 0.68, top + r * 0.2), 2.5f);
        c.Carve(c.Rect(r * 0.4, top + r * 0.31, r * 0.68, top + r * 0.39), 2.5f);
        c.Carve(c.Rect(-r * 0.26, top, r * 0.26, top + r * 0.3), 4);
        c.Glow(c.Rect(-r * 0.2, top, r * 0.2, top + r * 0.14), M.Core, 1);
        c.Glow(c.Rect(-r * 0.32, cy + r * 0.25, r * 0.32, cy + r * 0.62), M.Core, 1);
        c.Glow(c.Rect(-r * 0.16, cy + r * 0.33, r * 0.16, cy + r * 0.54), M.Core, 2);
        y.Lamp(r * 0.62, cy + r * 0.75, M.Light, true);
    }

    static void Spear(Yard y, double r, double cy, double top)
    {
        var c = y.C;
        c.Raise(c.Body((r * 0.35, cy - r * 0.6), (r * 0.7, cy - r * 0.1), (r * 0.7, cy + r * 0.7), (r * 0.4, cy + r)), M.Hull, 8, 3);
        c.Raise(c.Pair((r * 0.2, top + r * 0.1), (r * 0.36, top + r * 0.45), (r * 0.46, cy - r * 0.2), (r * 0.2, cy - r * 0.2)), M.Trim, 11, 1.5f);
        c.Glow(c.Rect(-r * 0.12, top + r * 0.3, r * 0.12, cy - r * 0.2), M.Glass, 1);
        c.Glow(c.Rect(-r * 0.05, top + r * 0.2, r * 0.05, cy - r * 0.2), M.Glass, 2);
        for (var b = top + r * 0.6; b < cy - r * 0.3; b += r * 0.36) c.Raise(c.Rect(-r * 0.58, b, r * 0.58, b + r * 0.12), M.Plate, 12, 1);
        c.Raise(c.Oval(0, cy + r * 0.35, r * 0.4, r * 0.4), M.Plate, 11, 1.5f);
        c.Glow(c.Oval(0, cy + r * 0.35, r * 0.28, r * 0.28), M.Glass, 1);
        c.Glow(c.Oval(0, cy + r * 0.35, r * 0.13, r * 0.13), M.Glass, 2);
        y.Lamp(r * 0.55, cy + r * 0.6, M.Light);
    }

    static void Dart(Yard y, double r, double cy, double top)
    {
        var c = y.C;
        c.Raise(c.Oval(0, cy + r * 0.3, r * 0.82, r * 0.78), M.Hull, 10, 5);
        c.Raise(c.Oval(r * 0.5, cy + r * 0.62, r * 0.32, r * 0.36), M.Trim, 11, 3);
        c.Raise(c.Body((r * 0.05, top), (r * 0.16, top + r * 0.5), (r * 0.2, cy - r * 0.9), (r * 0.52, cy - r * 0.1)), M.Trim, 13, 3);
        c.Raise(c.Pair((r * 0.18, cy - r * 1.0), (r * 0.62, cy - r * 0.62), (r * 0.2, cy - r * 0.7)), M.Trim, 12, 1.5f);
        for (var b = cy - r * 0.55; b < cy; b += r * 0.2) c.Carve(c.Rect(-r * 0.34, b, r * 0.34, b + r * 0.05), 1.2f);
        c.Glow(c.Oval(0, cy + r * 0.3, r * 0.36, r * 0.3), M.Accent, 1);
        c.Glow(c.Oval(-r * 0.08, cy + r * 0.24, r * 0.15, r * 0.13), M.Accent, 2);
        c.Glow(c.Rect(-0.5, top + r * 0.2, 0.5, cy - r * 0.6), M.Accent, 1);
        y.Lamp(r * 0.5, cy + r * 0.62, M.Accent);
    }

    static void Thrower(Yard y, double r, double cy, double top)
    {
        var c = y.C;
        c.Raise(c.Pair((r * 0.42, top + r * 0.45), (r * 0.78, top + r * 0.3), (r * 0.98, cy + r * 0.4), (r * 0.55, cy + r * 0.5)), M.Hull, 11, 2.5f);
        for (var b = top + r * 0.7; b < cy; b += r * 0.42) c.CarveLine(c.Rect(-r, top, r, cy + r * 0.5), r * 0.4, b, r, b + r * 0.06, 1.2f);
        c.Raise(c.Rect(-r * 0.9, cy + r * 0.35, r * 0.9, cy + r), M.Plate, 12, 2);
        c.Carve(c.Rect(-r * 0.4, top + r * 0.5, r * 0.4, cy + r * 0.3), 1.5f);
        var rock = c.Body((r * 0.16, cy - r * 1.02), (r * 0.36, cy - r * 0.86), (r * 0.42, cy - r * 0.5), (r * 0.3, cy - r * 0.2), (r * 0.12, cy - r * 0.12));
        c.Raise(rock, M.Trim, 15, 5);
        c.Carve(c.Oval(r * 0.16, cy - r * 0.62, r * 0.1, r * 0.08), 1.6f);
        c.Glow(c.Rect(-r * 0.3, cy + r * 0.05, r * 0.3, cy + r * 0.16), M.Core, 1);
        c.Glow(c.Rect(-r * 0.55, cy + r * 0.62, r * 0.55, cy + r * 0.7), M.Light, 1);
        y.Lamp(r * 0.62, top + r * 0.5, M.Light, true);
    }

    static void Hook(Yard y, double r, double cy, double top)
    {
        var c = y.C;
        c.Raise(c.Rect(-r * 0.2, top + r * 0.5, r * 0.2, cy + r * 0.2), M.Plate, 9, 1.5f);
        c.Raise(c.Rect(r * 0.24, top + r * 0.95, r * 0.4, cy), M.Hull, 10, 1);
        c.Raise(c.Body((r * 0.04, top), (r * 0.44, top + r * 0.62), (r * 0.14, top + r * 0.5), (r * 0.12, top + r * 0.9)), M.Trim, 14, 1.5f);
        c.Raise(c.Rect(-r * 0.85, cy + r * 0.05, r * 0.85, cy + r * 0.75), M.Hull, 11, 5);
        for (var dx = r * 0.1; dx < r * 0.7; dx += r * 0.18) c.Carve(c.Rect(dx, cy + r * 0.08, dx + r * 0.05, cy + r * 0.72), 1.4f);
        c.Raise(c.Rect(r * 0.78, cy - r * 0.05, r * 0.98, cy + r * 0.85), M.Plate, 13, 1);
        c.Glow(c.Rect(-0.5, top + r * 0.95, 0.5, cy), M.Accent, 1);
        y.Lamp(r * 0.88, cy + r * 0.4, M.Accent);
        y.Lamp(r * 0.32, top + r * 1.05, M.Light, true);
    }

    static void Facets(Yard y, double r, double cy, double top)
    {
        var c = y.C;
        c.Raise(c.Body((r * 0.4, cy - r * 0.5), (r * 0.84, cy + r * 0.1), (r * 0.6, cy + r * 0.8), (r * 0.2, cy + r)), M.Hull, 9, 3);
        c.Raise(c.Pair((r * 0.4, cy - r * 1.2), (r * 0.6, cy - r * 0.7), (r * 0.62, cy - r * 0.1), (r * 0.36, cy - r * 0.2)), M.Trim, 11, 2);
        var gem = c.Body((r * 0.06, top), (r * 0.34, top + r * 0.6), (r * 0.36, cy - r * 0.55), (r * 0.12, cy + r * 0.1));
        c.Raise(gem, M.Trim, 13, 4);
        c.Glow(gem, M.Glass, 0);
        c.Glow(c.Pair((0, top + r * 0.2), (r * 0.2, top + r * 0.65), (r * 0.06, cy - r * 0.5), (0, cy - r * 0.3)), M.Glass, 1);
        c.Glow(c.Pair((0, top + r * 0.4), (r * 0.08, top + r * 0.7), (0, cy - r * 0.6)), M.Glass, 2);
        c.Glow(c.Oval(0, cy + r * 0.42, r * 0.2, r * 0.26), M.Core, 1);
        y.Lamp(r * 0.5, cy + r * 0.4, M.Glass);
    }

    static void Comb(Yard y, double r, double cy, double top)
    {
        var c = y.C;
        c.Raise(c.Body((r * 0.5, top + r * 0.55), (r * 0.92, top + r * 1.0), (r * 1.0, cy - r * 0.1), (r * 0.7, cy + r * 0.8), (r * 0.25, cy + r)), M.Hull, 10, 4);
        foreach (var (dx, row) in new[] { (0.0, 0.0), (0.0, 1.0), (0.0, 2.0), (0.52, 0.5), (0.52, 1.5) })
        {
            var at = top + r * (0.95 + row * 0.56);
            c.Raise(c.Oval(dx * r, at, r * 0.27, r * 0.25), M.Trim, 13, 1.5f);
            c.Carve(c.Oval(dx * r, at, r * 0.2, r * 0.18), 3);
            c.Glow(c.Oval(dx * r, at, r * 0.14, r * 0.12), M.Accent, row == 1 || dx > 0 ? 1 : 2);
        }
        c.Raise(c.Pair((r * 0.3, top + r * 0.7), (r * 0.52, top + r * 0.05), (r * 0.56, top + r * 0.75)), M.Trim, 12, 1.5f);
        c.Glow(c.Oval(0, cy + r * 0.62, r * 0.18, r * 0.14), M.Accent, 1);
        y.Lamp(r * 0.72, cy + r * 0.2, M.Accent);
    }

    static void Rings(Yard y, double r, double cy, double top)
    {
        var c = y.C;
        c.Raise(c.Rect(-r * 0.16, top + r * 0.4, r * 0.16, cy + r * 0.3), M.Plate, 8, 1.5f);
        for (var i = 0; i < 3; i++)
        {
            var (at, half) = (top + r * (0.42 + i * 0.6), r * (0.42 + i * 0.16));
            var ring = c.Oval(0, at, half, half * 0.62);
            c.Raise(ring, i == 1 ? M.Hull : M.Trim, 10 + i, 1.5f);
            c.Carve(c.Oval(0, at, half * 0.68, half * 0.4), 3);
            c.Glow(c.Oval(0, at, half * 0.56, half * 0.3), M.Accent, 1);
            c.Glow(c.Oval(0, at, half * 0.24, half * 0.14), M.Accent, 2);
            y.Lamp(half * 0.84, at, M.Light, true);
        }
        c.Raise(c.Rect(-r * 0.7, cy + r * 0.3, r * 0.7, cy + r * 0.95), M.Hull, 10, 1.5f);
        c.Inset(c.Rect(-r * 0.7, cy + r * 0.3, r * 0.7, cy + r * 0.95), 1.5f, 0.9f);
        c.Glow(c.Rect(-r * 0.45, cy + r * 0.58, r * 0.45, cy + r * 0.66), M.Accent, 1);
    }
}
