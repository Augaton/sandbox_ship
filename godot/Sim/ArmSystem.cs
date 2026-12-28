using SandboxShip.Sim.Data;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim;

public static class ArmSystem
{
    public static Entity? Mount(World world, Entity ship)
    {
        if (ship.Kind != EntityKind.Ship || !Arms.Slots.ContainsKey(ship.Cls)) return null;
        foreach (var part in ChildrenOf(world, ship.Id)) if (part.Type == Arms.Part && part.Hull > 0) return part;
        return null;
    }

    public static bool Usable(World world, Entity e, AbilityId id) => !Arms.Is(id) || Mount(world, e) is not null;

    public static bool Towable(World world, Entity t) =>
        t.Kind == EntityKind.Ship && t.Race != Faction.Errant && !(world.Mode.Kind == BattleMode.Convoy && world.Mode.Convoy == t.Id);

    internal static string? Refusal(World world, Entity e, AbilityId id, Entity? target)
    {
        if (Mount(world, e) is null) return "Arme détruite";
        return id is AbilityId.Harpoon or AbilityId.SiphonDart && target is { Kind: not EntityKind.Ship } ? "Seulement sur un vaisseau" : null;
    }

    internal static void Launch(World world, Entity e, AbilityDef def, Point p, Entity? target)
    {
        var arm = Arms.Of(def.Id);
        var mount = Mount(world, e)!;
        if (arm.Aim == ArmTarget.Line)
        {
            var a = Math.Atan2(p.Y - mount.Y, p.X - mount.X);
            p = new Point(mount.X + Math.Cos(a) * def.Range!.Value, mount.Y + Math.Sin(a) * def.Range!.Value);
        }
        world.Strikes.Add(new Strike
        {
            Kind = StrikeKind.Arm, Arm = def.Id, Side = e.Side, By = e.Id, Mount = mount.Id, Target = target?.Id,
            X = mount.X, Y = mount.Y, X2 = p.X, Y2 = p.Y,
            Radius = arm.Aim switch { ArmTarget.Line => arm.Width, ArmTarget.Area => def.Radius!.Value, _ => target!.Girth },
            Damage = arm.Damage * Arms.Power(e.Cls), Mult = new SizeMult(Structure: arm.Structure), Delay = arm.Charge, Total = arm.Charge,
        });
    }

    internal static bool Holds(World world, Strike s)
    {
        if (s.Echo > 0 || s.Delay < Arms.Of(s.Arm).Flight) return true;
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
        var arm = Arms.Of(s.Arm);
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
            case AbilityId.Broodcast:
                Brood(world, s, t!, by);
                break;
            case AbilityId.IonSpear:
                foreach (var hit in AbilitySystem.Blow(world, s, arm.Shield, arm.Hull))
                    if (hit.Kind == EntityKind.Ship) hit.Effects.Stunned = Math.Max(hit.Effects.Stunned, Arms.IonStun);
                break;
            default:
                AbilitySystem.Blow(world, s, arm.Shield, arm.Hull);
                break;
        }
        world.Events.Add(new StrikeLanded(s));
        if (s.Arm != AbilityId.Resonator || s.Echo >= Arms.Echoes) return null;
        return new Strike
        {
            Kind = s.Kind, Arm = s.Arm, Side = s.Side, By = s.By, Mount = s.Mount, X = s.X, Y = s.Y, X2 = s.X2, Y2 = s.Y2,
            Radius = s.Radius, Damage = s.Damage * Arms.EchoGrowth, Mult = s.Mult, Delay = Arms.EchoDelay, Total = Arms.EchoDelay, Echo = s.Echo + 1,
        };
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

    static void Brood(World world, Strike s, Entity first, Entity? by)
    {
        var prey = new List<Entity> { first };
        while (prey.Count < 5 && Nearest(world, s, first.X, first.Y, Arms.BroodReach, prey) is { } next) prey.Add(next);
        var heading = Math.Atan2(s.Y2 - s.Y, s.X2 - s.X);
        for (var i = 0; i < Arms.BroodSize; i++)
        {
            var t = i % 2 == 0 ? first : prey[i / 2 % prey.Count];
            var a = heading + (i - (Arms.BroodSize - 1) / 2.0) * 0.11;
            var out_ = 20 + 14 * (i % 4);
            world.Projectiles.Add(new Projectile
            {
                Id = world.NextId++, Side = s.Side, Kind = WeaponKind.Missile, From = by?.Id ?? 0,
                X = s.X + Math.Cos(a) * out_, Y = s.Y + Math.Sin(a) * out_, Vx = Math.Cos(a) * Arms.BroodSpeed, Vy = Math.Sin(a) * Arms.BroodSpeed,
                Speed = Arms.BroodSpeed * (0.85 + 0.05 * (i % 7)), Damage = s.Damage, Mult = SizeMult.None, TargetId = t.Id, Homing = true,
                Ttl = 7, Hp = 8,
            });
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

    internal static Aim? AutoAim(World world, Entity e, AbilityDef def)
    {
        if (Mount(world, e) is null) return null;
        var arm = Arms.Of(def.Id);
        if (arm.Aim == ArmTarget.Area) return AbilitySystem.RichestTarget(world, e, def, 1500);
        var shipsOnly = def.Id is AbilityId.Harpoon or AbilityId.SiphonDart;
        var range = def.Range!.Value;
        Entity? best = null;
        var most = 800.0;
        foreach (var t in world.Grid.Near(e.X, e.Y, range))
        {
            if (t.Kind == EntityKind.Hardpoint || t.Size == SizeClass.Small || (shipsOnly && t.Kind != EntityKind.Ship) || !AbilitySystem.Hostile(world, e.Side, t)) continue;
            if (def.Id == AbilityId.IonSpear && t.Shield < t.MaxShield * 0.3) continue;
            var worth = AbilitySystem.Worth(t);
            if (worth < most || (best is not null && worth == most && t.Id > best.Id) || Gap(t, e.X, e.Y) > range) continue;
            (most, best) = (worth, t);
        }
        return best is null ? null : new Aim(best.X, best.Y, best.Id);
    }
}
