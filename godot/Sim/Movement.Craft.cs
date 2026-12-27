using SandboxShip.Sim.Data;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim;

public static partial class Movement
{
    const double Weave = 0.4, WeavePace = 3;
    const double TurnBack = 0.9, BreakLeg = 400, StillBreaking = 0.5;
    const double OverflyLead = 200, OverflyShare = 0.55;
    const double TailGap = 60, TailSpeed = 40;
    const double HarassShare = 0.9;
    const double Engaged = 8, BetterPrey = 2;

    static readonly double[] BreakTurns = [0.6, -0.6, 1.5, -1.5];

    static void EngageCraft(World world, Entity e, Motion def, Entity t, double dt)
    {
        var overStructure = AbilitySystem.OwnerOf(world, t).Kind == EntityKind.Structure;
        switch (e.Cls)
        {
            case ShipClass.Bomber when e.Weapons.Count > 0:
                Bomb(world, e, def, t, dt);
                break;
            case ShipClass.Fighter when t.Size == SizeClass.Small && t.Speed > TailSpeed:
                Tail(world, e, def, t, dt);
                break;
            case ShipClass.Fighter when !overStructure:
                Overfly(world, e, def, t, dt);
                break;
            case ShipClass.Scout:
                Circle(world, e, def, t, HarassShare, dt);
                break;
            default:
                Circle(world, e, def, t, 0.6, dt);
                break;
        }
    }

    static void Circle(World world, Entity e, Motion def, Entity t, double share, double dt)
    {
        var orbit = t.Radius + e.Range * share;
        var a = world.Time * (def.Speed * 0.8 / orbit) + e.Id;
        SteerTo(world, e, def, t.X + Math.Cos(a) * orbit, t.Y + Math.Sin(a) * orbit, dt, 0);
    }

    static void Bomb(World world, Entity e, Motion def, Entity t, double dt)
    {
        var tube = e.Weapons[0];
        var back = TurnBack + Math.Max(0, Gap(t, e.X, e.Y) - tube.Def.Range) / Math.Max(1, def.Speed);
        if (tube.Shots < tube.Def.Burst || tube.Cooldown <= back) SteerWeaving(world, e, def, t.X - e.X, t.Y - e.Y, dt);
        else BreakAway(world, e, def, t, dt);
    }

    static void BreakAway(World world, Entity e, Motion def, Entity t, double dt)
    {
        var away = Math.Atan2(e.Y - t.Y, e.X - t.X);
        var side = (((int)(world.Time / 6) + e.Id) & 1) == 0 ? 1 : -1;
        var (dx, dy) = (-Math.Cos(away), -Math.Sin(away));
        foreach (var turn in BreakTurns)
        {
            var (c, s) = (Math.Cos(away + turn * side), Math.Sin(away + turn * side));
            var (x, y) = (e.X + c * BreakLeg, e.Y + s * BreakLeg);
            if (x < 0 || y < 0 || x > world.Width || y > world.Height) continue;
            (dx, dy) = (c, s);
            break;
        }
        SteerWeaving(world, e, def, dx * BreakLeg, dy * BreakLeg, dt);
    }

    static void Tail(World world, Entity e, Motion def, Entity t, double dt)
    {
        var lead = Math.Min(1, Dist(e, t) / Math.Max(1, def.Speed)) * t.Speed - TailGap;
        SteerTo(world, e, def, t.X + Math.Cos(t.Angle) * lead, t.Y + Math.Sin(t.Angle) * lead, dt, 0);
    }

    static void Overfly(World world, Entity e, Motion def, Entity t, double dt)
    {
        var (dx, dy) = (t.X - e.X, t.Y - e.Y);
        var d = Math.Max(1, Hypot(dx, dy));
        var (c, s) = (Math.Cos(e.Angle), Math.Sin(e.Angle));
        if (c * dx + s * dy < 0 && Gap(t, e.X, e.Y) < e.Range * OverflyShare) (dx, dy) = (c * OverflyLead, s * OverflyLead);
        else (dx, dy) = (dx * (1 + OverflyLead / d), dy * (1 + OverflyLead / d));
        SteerWeaving(world, e, def, dx, dy, dt);
    }

    static void SteerWeaving(World world, Entity e, Motion def, double dx, double dy, double dt)
    {
        var a = Weave * Math.Sin(world.Time * WeavePace + e.Id);
        var (c, s) = (Math.Cos(a), Math.Sin(a));
        SteerTo(world, e, def, e.X + dx * c - dy * s, e.Y + dx * s + dy * c, dt, 0);
    }

    static bool Reloading(Entity e) =>
        e.Cls == ShipClass.Bomber && e.Weapons.Count > 0 && e.Weapons[0] is var tube && tube.Shots == tube.Def.Burst && tube.Cooldown > StillBreaking;

    public static bool KeepsTarget(World world, Entity e) =>
        e.Kind == EntityKind.Ship && e.Size == SizeClass.Small && e.Stance is Stance.Aggressive or Stance.Defensive && Reloading(e)
        && HostileTarget(world, e) is { } t && Vision.IsVisible(world, e.Side, t);

    static bool InFight(World world, Entity e) => e.Size == SizeClass.Small && world.Time - e.FiredAt < Engaged;

    public static Entity? QuarryOf(World world, Entity craft, Entity carrier)
    {
        var focus = FocusOf(world, carrier);
        if (focus is null || craft.CarrierId != carrier.Id) return focus;
        return HostileTarget(world, craft) is { } own && own != focus && Dist(own, carrier) < Leash
            && Combat.EffectOf(craft.Cls, own.Size) >= Combat.EffectOf(craft.Cls, focus.Size) * BetterPrey ? own : focus;
    }
}
