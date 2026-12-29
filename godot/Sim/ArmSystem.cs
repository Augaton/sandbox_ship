using SandboxShip.Sim.Data;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim;

public static class ArmSystem
{
    public static Entity? Mount(World world, Entity ship)
    {
        if (ship.Kind != EntityKind.Ship || !Arms.Carries(ship.Cls)) return null;
        foreach (var part in ChildrenOf(world, ship.Id)) if (part.Type == Arms.Part && part.Hull > 0) return part;
        return null;
    }

    public static bool Usable(World world, Entity e, AbilityId id) => !Arms.Is(id) || Mount(world, e) is not null;

    public static bool Towable(World world, Entity t) =>
        t.Kind == EntityKind.Ship && t.Race != Faction.Errant && !(world.Mode.Kind == BattleMode.Convoy && world.Mode.Convoy == t.Id);

    internal static string? Refusal(World world, Entity e, AbilityId id, Entity? target)
    {
        if (Mount(world, e) is null) return "Atout détruit";
        return id is AbilityId.Harpoon or AbilityId.SiphonDart && target is { Kind: not EntityKind.Ship } ? "Seulement sur un vaisseau" : null;
    }

    internal static void Launch(World world, Entity e, AbilityDef def, Point p, Entity? target)
    {
        var arm = Arms.Of(def.Id);
        var mount = Mount(world, e)!;
        if (def.Id == AbilityId.Wing) Scramble(world, e, mount);
        if (arm.Aim == ArmTarget.Self) return;
        world.Strikes.Add(new Strike
        {
            Kind = StrikeKind.Arm, Arm = def.Id, Side = e.Side, By = e.Id, Mount = mount.Id, Target = target?.Id,
            X = mount.X, Y = mount.Y, X2 = p.X, Y2 = p.Y,
            Radius = arm.Aim == ArmTarget.Area ? def.Radius!.Value : target!.Girth,
            Damage = arm.Damage * Arms.Power(e.Cls), Mult = new SizeMult(Structure: arm.Structure), Delay = arm.Charge, Total = arm.Charge,
        });
    }

    public static bool OfWing(Entity e) => e is { Kind: EntityKind.Ship, Launched: true, Expires: not null, Cls: ShipClass.Interceptor };

    static Entity? Prey(World world, Entity e)
    {
        if (world.Entities.Get(e.TargetId) is { Hull: > 0 } target) return AbilitySystem.OwnerOf(world, target);
        Entity? best = null;
        foreach (var t in world.Grid.Near(e.X, e.Y, Arms.WingReach))
        {
            if (t.Kind == EntityKind.Hardpoint || t.Hull <= 0 || !AbilitySystem.Hostile(world, e.Side, t)) continue;
            if (best is null || Dist(t, e) < Dist(best, e) || (Dist(t, e) == Dist(best, e) && t.Id < best.Id)) best = t;
        }
        return best;
    }

    static void Scramble(World world, Entity e, Entity mount)
    {
        var n = (int)(Arms.WingSize * Arms.Power(e.Cls));
        var wing = new int[n];
        var prey = Prey(world, e);
        for (var i = 0; i < n; i++)
        {
            var a = i * Math.PI * 2 / n;
            var ship = SpawnShip(world, e.Side, ShipClass.Interceptor, mount.X + Math.Cos(a) * (mount.Radius + 15), mount.Y + Math.Sin(a) * (mount.Radius + 15), e.Angle);
            if (prey is null) Movement.Assign(ship, e, ship.X, ship.Y);
            (ship.Launched, ship.Expires) = (true, Arms.WingLife);
            ship.Hull = ship.MaxHull *= Arms.WingForce;
            wing[i] = ship.Id;
        }
        if (prey is not null) Movement.IssueMove(world, wing, prey.X, prey.Y, true, false);
    }

    internal static bool Holds(World world, Strike s, double dt)
    {
        if (s.Arm == AbilityId.Mosquitoes && s.Echo > 0) return Swarm(world, s, dt);
        if (s.Echo > 0 || Arms.Of(s.Arm).Flight is > 0 and var flight && s.Delay < flight) return true;
        if (world.Entities.Get(s.By) is not { Hull: > 0 } ship || world.Entities.Get(s.Mount) is not { Hull: > 0 } mount) return false;
        (s.X, s.Y) = (mount.X, mount.Y);
        if (s.Target is null) return true;
        if (world.Entities.Get(s.Target) is { Hull: > 0 } t && Vision.IsVisible(world, s.Side, t)
            && Gap(t, ship.X, ship.Y) <= Abilities.Defs[s.Arm].Range!.Value * Arms.Reach)
        {
            (s.X2, s.Y2) = (t.X, t.Y);
            return true;
        }
        foreach (var a in ship.Abilities) if (a.Id == s.Arm) a.Cooldown = Math.Min(a.Cooldown, Arms.Lost);
        return false;
    }

    internal static Strike? Land(World world, Strike s)
    {
        var by = world.Entities.Get(s.By);
        var t = world.Entities.Get(s.Target);
        switch (s.Arm)
        {
            case AbilityId.AnvilGun:
                AbilitySystem.Hurt(world, t!, s.Damage, s.Side, by: by);
                break;
            case AbilityId.SiphonDart:
            {
                var before = Math.Max(0, t!.Hull);
                AbilitySystem.Hurt(world, t, s.Damage, s.Side, by: by, pierce: true);
                if (by is not null) by.Hull = Math.Min(by.MaxHull, by.Hull + (before - Math.Max(0, t.Hull)) * Arms.SiphonShare);
                break;
            }
            case AbilityId.Harpoon:
                AbilitySystem.Hurt(world, t!, s.Damage, s.Side, by: by);
                if (Towable(world, t!) && by is not null && t!.Hull > 0) (t.Effects.Towed, t.Effects.TowedBy) = (Arms.TowTime, by.Id);
                break;
            case AbilityId.Prism:
                Refract(world, s, t!, by);
                return null;
            case AbilityId.Mosquitoes when s.Echo > 0:
                return null;
            case AbilityId.Mosquitoes:
                world.Events.Add(new StrikeLanded(s));
                return new Strike
                {
                    Kind = s.Kind, Arm = s.Arm, Side = s.Side, By = s.By, Mount = s.Mount, Target = s.Target, X = s.X, Y = s.Y, X2 = s.X, Y2 = s.Y,
                    Radius = s.Radius, Damage = s.Damage, Delay = Arms.SwarmTime, Total = Arms.SwarmTime, Echo = 1,
                };
            default:
                AbilitySystem.Land(world, s);
                return null;
        }
        world.Events.Add(new StrikeLanded(s));
        return null;
    }

    static bool Swarm(World world, Strike s, double dt)
    {
        if (world.Entities.Get(s.By) is not { Hull: > 0 } ship || world.Entities.Get(s.Mount) is not { Hull: > 0 } hive) return false;
        (s.X, s.Y) = (hive.X, hive.Y);
        var t = world.Entities.Get(s.Target);
        if (t is not { Hull: > 0 })
        {
            t = Nearest(world, s, s.X2, s.Y2, Arms.SwarmReach, []);
            if (t is null) return false;
            (s.Target, s.Radius) = (t.Id, t.Girth);
        }
        var d = Hypot(t.X - s.X2, t.Y - s.Y2);
        var step = Math.Min(d, Arms.SwarmSpeed * dt);
        if (d > 0) (s.X2, s.Y2) = (s.X2 + (t.X - s.X2) / d * step, s.Y2 + (t.Y - s.Y2) / d * step);
        if (d <= Arms.SwarmBite) AbilitySystem.Hurt(world, t, s.Damage * dt, s.Side, by: ship);
        return true;
    }

    static Entity? Nearest(World world, Strike s, double x, double y, double reach, List<Entity> except)
    {
        Entity? best = null;
        var near = double.PositiveInfinity;
        foreach (var t in world.Grid.Near(x, y, reach))
        {
            if (t.Kind == EntityKind.Hardpoint || t.Hull <= 0 || !AbilitySystem.Hostile(world, s.Side, t) || except.Contains(t)) continue;
            var d = Gap(t, x, y);
            if (d > reach || d > near || (d == near && t.Id > best!.Id)) continue;
            (near, best) = (d, t);
        }
        return best;
    }

    static void Refract(World world, Strike s, Entity first, Entity? by)
    {
        var struck = new List<Entity>();
        var (x, y, damage) = (s.X, s.Y, s.Damage);
        for (var t = first; t is not null && struck.Count <= Arms.Refractions; damage *= Arms.RefractionShare)
        {
            struck.Add(t);
            AbilitySystem.Hurt(world, t, damage, s.Side, by: by);
            world.Events.Add(new StrikeLanded(new Strike
            {
                Kind = s.Kind, Arm = s.Arm, Side = s.Side, By = s.By, Mount = s.Mount, X = x, Y = y, X2 = t.X, Y2 = t.Y,
                Radius = t.Girth, Damage = damage, Total = s.Total, Echo = struck.Count - 1,
            }));
            (x, y) = (t.X, t.Y);
            t = Nearest(world, s, x, y, Arms.RefractionReach, struck);
        }
    }

    internal static void Tow(World world, Entity e, double dt)
    {
        var fx = e.Effects;
        fx.Towed = Math.Max(0, fx.Towed - dt);
        var ship = world.Entities.Get(fx.TowedBy);
        if (ship is not { Hull: > 0 } || Gap(ship, e.X, e.Y) <= e.Radius + Arms.TowGap) fx.Towed = 0;
        if (fx.Towed <= 0)
        {
            fx.TowedBy = null;
            return;
        }
        var d = Math.Max(1, Dist(ship!, e));
        var pull = e.Beam > 0 ? 45 : e.Size switch { SizeClass.Small => 260, SizeClass.Medium => 170, _ => 110 };
        (e.KnockX, e.KnockY) = ((ship!.X - e.X) / d * pull, (ship.Y - e.Y) / d * pull);
    }

    static bool UnderFire(World world, Entity e, double radius)
    {
        var struck = 0.0;
        foreach (var t in world.Grid.Near(e.X, e.Y, radius))
            if (t.Kind == EntityKind.Ship && !t.Launched && world.Time - t.HitAt < 1.5 && Allies(world, t.Side, e.Side) && Gap(t, e.X, e.Y) <= radius) struck += AbilitySystem.Worth(t);
        return struck >= 4000;
    }

    internal static Aim? AutoAim(World world, Entity e, AbilityDef def)
    {
        if (Mount(world, e) is null) return null;
        var arm = Arms.Of(def.Id);
        if (def.Id == AbilityId.Aegis) return UnderFire(world, e, def.Radius!.Value) ? new Aim(e.X, e.Y) : null;
        if (def.Id == AbilityId.Wing) return e.TargetId is null ? null : new Aim(e.X, e.Y);
        if (arm.Aim == ArmTarget.Area) return AbilitySystem.RichestTarget(world, e, def, 1500);
        var shipsOnly = def.Id is AbilityId.Harpoon or AbilityId.SiphonDart;
        var range = def.Range!.Value;
        Entity? best = null;
        var most = 800.0;
        foreach (var t in world.Grid.Near(e.X, e.Y, range))
        {
            if (t.Kind == EntityKind.Hardpoint || t.Size == SizeClass.Small || (shipsOnly && t.Kind != EntityKind.Ship) || !AbilitySystem.Hostile(world, e.Side, t)) continue;
            var worth = AbilitySystem.Worth(t);
            if (worth < most || (best is not null && worth == most && t.Id > best.Id) || Gap(t, e.X, e.Y) > range) continue;
            (most, best) = (worth, t);
        }
        return best is null ? null : new Aim(best.X, best.Y, best.Id);
    }
}
