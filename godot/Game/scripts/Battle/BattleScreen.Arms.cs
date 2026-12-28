using Godot;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;

namespace SandboxShip.Battle;

public partial class BattleScreen
{
    const double ArmHold = 1.2, ArmTurn = 5, CableIn = 0.25;
    const int Flies = 64;

    readonly Dictionary<int, (double Angle, double Until)> armAims = [];
    readonly Dictionary<int, double> hooked = [];

    readonly Dictionary<int, Vector2> swarms = [];

    static Color ArmColor(AbilityId arm) => arm switch
    {
        AbilityId.AnvilGun => Palette.Hex(0xffa04a),
        AbilityId.Aegis => Palette.Hex(0x7cc8ff),
        AbilityId.SiphonDart => Palette.Hex(0x8dff72),
        AbilityId.RockThrower => Palette.Hex(0xffd9a0),
        AbilityId.Harpoon => Palette.Hex(0x59f2ea),
        AbilityId.Prism => Palette.Hex(0xff8cd8),
        AbilityId.Mosquitoes => Palette.Hex(0xd6ff52),
        _ => Palette.Hex(0xb58cff),
    };

    static bool Loosed(Strike s) => s.Echo > 0 || s.Delay < Arms.Of(s.Arm).Flight;

    void AimArms()
    {
        if (World.Strikes.Count == 0) swarms.Clear();
        foreach (var s in World.Strikes)
            if (s.Kind == StrikeKind.Arm && s.Mount is int mount && Arms.Turns(s.Arm) && !Loosed(s)) armAims[mount] = (Math.Atan2(s.Y2 - s.Y, s.X2 - s.X), Seconds + ArmHold);
    }

    float ArmFacing(Entity e, float now, double delta)
    {
        var rest = e.Angle + Arms.Rest(e.Race);
        if (armAims.TryGetValue(e.Id, out var aim))
        {
            if (Seconds < aim.Until) rest = aim.Angle;
            else armAims.Remove(e.Id);
        }
        var turn = Math.IEEERemainder(rest + Facing - now, Math.Tau);
        return now + (float)(turn * Math.Min(1, delta * ArmTurn));
    }

    static Vector2 Muzzle(double x, double y, double tx, double ty, double radius)
    {
        var d = Math.Max(1, Worlds.Hypot(tx - x, ty - y));
        return new Vector2((float)(x + (tx - x) / d * radius * 2.4), (float)(y + (ty - y) / d * radius * 2.4));
    }

    Vector2 MuzzleOf(Strike s) => !Arms.Turns(s.Arm) ? new Vector2((float)s.X, (float)s.Y) : Muzzle(s.X, s.Y, s.X2, s.Y2, World.Entities.Get(s.Mount)?.Radius ?? 34);

    bool Crosses(double x, double y, double x2, double y2, double pad) =>
        ViewRect().Grow((float)pad).Intersects(new Rect2((float)Math.Min(x, x2), (float)Math.Min(y, y2), (float)Math.Abs(x2 - x) + 1, (float)Math.Abs(y2 - y) + 1));

    void DrawArms(CanvasItem g)
    {
        var z = Zoom;
        foreach (var s in World.Strikes)
        {
            if (s.Kind != StrikeKind.Arm || !Crosses(s.X, s.Y, s.X2, s.Y2, s.Radius + 60)) continue;
            var color = ArmColor(s.Arm);
            var def = Arms.Of(s.Arm);
            if (s.Arm == AbilityId.Mosquitoes && s.Echo > 0)
            {
                Cloud(g, s, color, z);
                continue;
            }
            var k = s.Total > 0 ? Math.Clamp(1 - s.Delay / s.Total, 0, 1) : 1;
            if (def.Aim == ArmTarget.Area)
            {
                Draw.Disc(g, s.X2, s.Y2, s.Radius, color with { A = (float)(0.04 + 0.07 * k) }, z);
                Draw.DashedRing(g, s.X2, s.Y2, s.Radius, color with { A = 0.8f }, 2 / z, z);
                Draw.Ring(g, s.X2, s.Y2, s.Radius * (1 - k), color with { A = (float)(0.7 * k) }, 2 / z, z);
            }
            if (Loosed(s))
            {
                if (s.Arm == AbilityId.RockThrower) Rock(g, s, 1 - s.Delay / def.Flight, z);
                continue;
            }
            var m = MuzzleOf(s);
            if (def.Aim == ArmTarget.Single)
            {
                Draw.Line(g, m.X, m.Y, s.X2, s.Y2, color with { A = (float)(0.1 + 0.4 * k) }, 1.2 / z);
                Draw.Ring(g, s.X2, s.Y2, s.Radius * (1.7 - 0.7 * k), color with { A = (float)(0.3 + 0.5 * k) }, 1.8 / z, z);
            }
            var size = World.Entities.Get(s.Mount)?.Radius ?? 34;
            var beat = 0.85 + 0.15 * Math.Sin(Seconds * (18 + 30 * k));
            Draw.Disc(g, m.X, m.Y, size * (0.25 + 0.85 * k) * beat, color with { A = 0.18f }, z);
            Draw.Disc(g, m.X, m.Y, size * (0.12 + 0.45 * k) * beat, color with { A = 0.55f }, z);
            Draw.Disc(g, m.X, m.Y, size * (0.05 + 0.2 * k) * beat, new Color(1, 1, 1, 0.95f), z);
            for (var i = 0; i < 7; i++)
            {
                var p = (Seconds * 1.4 + i / 7.0) % 1;
                var a = i * 2.4 + Seconds * 0.8;
                var far = size * 2.2 * (1 - p);
                Draw.Bit(g, m.X + Math.Cos(a) * far, m.Y + Math.Sin(a) * far, 5 * p + 1, color with { A = (float)(p * k) });
            }
        }
        Cables(g, z);
        foreach (var e in World.Entities)
        {
            if (e.Kind != EntityKind.Ship || !Arms.Carries(e.Cls) || Running(e, AbilityId.Aegis).Amp is not (> 0 and var amp) || !CanSee(e)) continue;
            var r = Abilities.Defs[AbilityId.Aegis].Radius!.Value;
            if (!Crosses(e.X - r, e.Y - r, e.X + r, e.Y + r, 0)) continue;
            var blue = ArmColor(AbilityId.Aegis);
            Draw.Disc(g, e.X, e.Y, r * amp, blue with { A = (float)(0.07 * amp) }, z);
            Draw.Ring(g, e.X, e.Y, r * amp, blue with { A = (float)(0.75 * amp) }, 5, z);
            Draw.Ring(g, e.X, e.Y, r * amp - 9, blue with { A = (float)(0.25 * amp) }, 9, z);
            if (ArmSystem.Mount(World, e) is not { } eye) continue;
            Draw.Glow(g, eye.X, eye.Y, eye.Radius * (2.2 + 0.3 * Math.Sin(Seconds * 5)), blue with { A = (float)(0.6 * amp) }, z);
        }
    }

    void Cables(CanvasItem g, double z)
    {
        var towing = false;
        foreach (var e in World.Entities)
        {
            if (e.Effects.Towed <= 0) continue;
            towing = true;
            hooked.TryAdd(e.Id, Seconds);
            if (World.Entities.Get(e.Effects.TowedBy) is not { } ship || !CanSee(e) || !Crosses(e.X, e.Y, ship.X, ship.Y, 40)) continue;
            var mount = ArmSystem.Mount(World, ship);
            var (fx, fy) = mount is null ? (ship.X, ship.Y) : (mount.X, mount.Y);
            var k = Math.Min(1, (Seconds - hooked[e.Id]) / CableIn);
            var (tx, ty) = (fx + (e.X - fx) * k, fy + (e.Y - fy) * k);
            var color = ArmColor(AbilityId.Harpoon);
            Draw.Line(g, fx, fy, tx, ty, Palette.Hex(0x0b1214, 0.8f), 7);
            Draw.Line(g, fx, fy, tx, ty, Palette.Hex(0x9fb4b8), 3.5);
            Draw.Line(g, fx, fy, tx, ty, color with { A = 0.35f }, 1.5);
            for (var i = 0; i < 4; i++)
            {
                var p = 1 - (Seconds * 0.6 + i / 4.0) % 1;
                Draw.Bit(g, fx + (tx - fx) * p, fy + (ty - fy) * p, 9, color with { A = 0.9f });
            }
            Draw.Ring(g, tx, ty, Math.Min(26, e.Radius * 0.4), color with { A = 0.9f }, 3, z);
        }
        if (!towing && hooked.Count > 0) hooked.Clear();
    }

    void Cloud(CanvasItem g, Strike s, Color color, double z)
    {
        var key = s.Mount ?? s.By ?? 0;
        var goal = new Vector2((float)s.X2, (float)s.Y2);
        var at = swarms.TryGetValue(key, out var was) && was.DistanceTo(goal) < 400 ? was.Lerp(goal, 0.25f) : goal;
        swarms[key] = at;
        var spread = Math.Clamp(s.Radius * 1.5, 60, 170);
        var fade = (float)Math.Min(1, Math.Min(s.Delay, s.Total - s.Delay + 0.3) * 1.5);
        Draw.Disc(g, at.X, at.Y, spread * 1.05, color with { A = 0.09f * fade }, z);
        for (var i = 0; i < Flies; i++)
        {
            var pace = 1.7 + i * 0.37 % 1.6;
            var turn = Seconds * pace * (i % 2 == 0 ? 1 : -1) + i * 2.399;
            var far = spread * (0.35 + 0.65 * Math.Abs(Math.Sin(Seconds * 0.9 * pace + i * 1.3)));
            var (x, y) = (at.X + Math.Cos(turn) * far, at.Y + Math.Sin(turn * 1.23 + i) * far);
            var beat = 0.55f + 0.45f * (float)Math.Sin(Seconds * 38 + i);
            var (dx, dy) = (-Math.Sin(turn) * 8, Math.Cos(turn * 1.23 + i) * 8);
            Draw.Line(g, x - dy, y + dx, x + dy, y - dx, new Color(0.92f, 1, 0.8f, 0.6f * beat * fade), 3);
            Draw.Line(g, x - dx, y - dy, x + dx, y + dy, Palette.Hex(0x2a2c10, 0.95f * fade), 5);
            Draw.Bit(g, x + dx, y + dy, 5, color with { A = fade });
        }
    }

    static void Rock(CanvasItem g, Strike s, double k, double z)
    {
        k = Math.Clamp(k, 0, 1);
        var (x, y) = (s.X + (s.X2 - s.X) * k, s.Y + (s.Y2 - s.Y) * k);
        var high = Math.Sin(Math.PI * k);
        var r = 34 * (1 + 0.7 * high);
        Draw.Disc(g, x + 40 * high, y + 60 * high, r * 0.8, new Color(0, 0, 0, 0.35f), z);
        for (var i = 1; i <= 6; i++)
        {
            var b = Math.Max(0, k - i * 0.02);
            Draw.Disc(g, s.X + (s.X2 - s.X) * b, s.Y + (s.Y2 - s.Y) * b, r * (1 - i * 0.12), Palette.Hex(0xffb060, 0.13f), z);
        }
        var key = Assets.Asteroids[0];
        Draw.Sprite(g, Assets.Frame(key), x, y, k * 5, r * 2.2 / Assets.OpaqueSize(key), Colors.White);
    }

    void Lance(double x, double y, double x2, double y2, Color color, double width, double ms)
    {
        Add(fxList, ms, (g, k) =>
        {
            var a = (float)Math.Pow(1 - k, 1.5);
            Draw.Line(g, x, y, x2, y2, color with { A = 0.2f * a }, width * 2.4);
            Draw.Line(g, x, y, x2, y2, color with { A = 0.6f * a }, width * (1 - 0.5 * k));
            Draw.Line(g, x, y, x2, y2, new Color(1, 1, 1, a), width * 0.4 * (1 - k));
        });
    }

    void ArmShown(Strike s)
    {
        if (!Crosses(s.X, s.Y, s.X2, s.Y2, s.Radius + 60)) return;
        var color = ArmColor(s.Arm);
        var m = s.Echo > 0 ? new Vector2((float)s.X, (float)s.Y) : MuzzleOf(s);
        var struck = World.Entities.Get(s.Target);
        if (s.Echo == 0 && s.Arm is not (AbilityId.RockThrower or AbilityId.Mosquitoes))
        {
            Fling(new Speck { Kind = SpeckKind.Flash, X = m.X, Y = m.Y, R = 34, C = color, Life = 0.22 });
            var back = new Vector2((float)(s.X - s.X2), (float)(s.Y - s.Y2)).Normalized();
            for (var i = 0; i < 5; i++) Smoke(m.X, m.Y, back.X * Between(10, 50) + Between(-25, 25), back.Y * Between(10, 50) + Between(-25, 25), Between(5, 9), Between(0.8, 1.5));
        }
        switch (s.Arm)
        {
            case AbilityId.AnvilGun:
                Lance(m.X, m.Y, s.X2, s.Y2, color, 20, 420);
                Blast(s.X2, s.Y2, Math.Min(150, s.Radius * 1.1), shards: true);
                Ripple(s.X2, s.Y2, Math.Min(260, s.Radius * 2.4), color);
                if (struck is not null) HitHull(struck, 18);
                Shake(350, 0.006, true);
                break;
            case AbilityId.SiphonDart:
                Lance(m.X, m.Y, s.X2, s.Y2, color, 9, 300);
                Add(fxList, 1500, (g, k) =>
                {
                    var fade = (float)Math.Min(1, 3 * (1 - k));
                    Draw.Line(g, m.X, m.Y, s.X2, s.Y2, Palette.Hex(0x2f6b2a, 0.7f * fade), 6);
                    for (var i = 0; i < 9; i++)
                    {
                        var p = 1 - (k * 3 + i / 9.0) % 1;
                        Draw.Disc(g, m.X + (s.X2 - m.X) * p, m.Y + (s.Y2 - m.Y) * p, 8, color with { A = 0.8f * fade }, Zoom);
                    }
                });
                if (struck is not null) HitHull(struck, 8);
                break;
            case AbilityId.RockThrower:
                Blast(s.X2, s.Y2, s.Radius * 0.9);
                Ripple(s.X2, s.Y2, s.Radius * 1.3, color);
                Shake(450, 0.008, true);
                break;
            case AbilityId.Harpoon:
                Lance(m.X, m.Y, s.X2, s.Y2, color, 6, 250);
                if (struck is not null) HitHull(struck, 12);
                break;
            case AbilityId.Prism:
                Lance(m.X, m.Y, s.X2, s.Y2, color, Math.Max(5, 18 - 3 * s.Echo), 650);
                Fling(new Speck { Kind = SpeckKind.Flash, X = s.X2, Y = s.Y2, R = 26 - 3 * s.Echo, C = color, Life = 0.3 });
                Ripple(s.X2, s.Y2, Math.Min(140, s.Radius * 1.4), color);
                break;
        }
    }
}
