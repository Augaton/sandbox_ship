using Godot;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;

namespace SandboxShip.Battle;

public partial class BattleScreen
{
    const double DroneHop = 2.4, DroneFlight = 0.35, DronePace = 130, DroneRush = 300, DroneDock = 0.8, DroneStagger = 3.5;
    const double CraneSweep = 11, OpenTime = 1.6, SupplyReach = 1800, DroneSize = 1.25, DroneReach = 8.5 * DroneSize;
    const int DroneHops = 3, CradlesAtMost = 4;
    static readonly Color ScaffoldShadow = new(0, 0, 0, 0.34f);

    sealed class Cradle
    {
        public required double X, Y, R;
        public required int Salt;
        public required Node2D Left, Right, Crane, Trolley, Shadow;
        public float CraneScale;
        public double HeadX, HeadY;
    }

    sealed class Drone
    {
        public required Node2D Body, Girder, Shadow;
        public required int Index;
        public double X, Y, Angle, Offset;
        public double WeldX, WeldY;
        public bool Welding, Moving, Fresh;
    }

    sealed class Crew
    {
        public required int Id;
        public required Side Side;
        public required Node2D Root;
        public required double X, Y, R;
        public required Color Glow;
        public readonly List<Cradle> Cradles = [];
        public readonly List<Drone> Drones = [];
        public readonly List<Circle> Spots = [];
        public int HomeId;
        public double HomeX, HomeY, Born, Open;
        public bool Docked, Shown;
    }

    Node2D crewsRoot = null!;
    readonly Dictionary<int, Crew> crews = [];
    readonly List<int> disbanded = [];

    void SyncCrews()
    {
        var near = Zoom >= LodSimple;
        if (near)
            foreach (var (id, k) in works)
                if (!crews.ContainsKey(id) && World.Entities.Get(id) is { } e) Hire(e, k);
        var rect = ViewRect().Grow(60);
        var any = false;
        foreach (var (id, c) in crews)
        {
            var e = World.Entities.Get(id);
            var busy = works.ContainsKey(id);
            if (e is not null && !CanSee(e) || !busy && !near)
            {
                disbanded.Add(id);
                continue;
            }
            c.Open = Math.Clamp(c.Open + (busy ? flow : -flow) / OpenTime, 0, 1);
            if (c.Docked && (World.Entities.Get(c.HomeId) is not { } home || !CanSee(home))) Stock(c);
            var span = new Rect2((float)(c.X - c.R * 2), (float)(c.Y - c.R * 2), (float)(c.R * 4), (float)(c.R * 4)).Expand(new Vector2((float)c.HomeX, (float)c.HomeY));
            var shown = near && rect.Intersects(span);
            if (shown != c.Shown) c.Root.Visible = c.Shown = shown;
            any |= shown;
            if (shown)
            {
                foreach (var cradle in c.Cradles) Rig(c, cradle);
                foreach (var d in c.Drones) Fly(c, d, busy);
            }
            if (!busy && c.Open <= 0 && (!shown || Home(c))) disbanded.Add(id);
        }
        foreach (var id in disbanded)
        {
            crews[id].Root.QueueFree();
            crews.Remove(id);
        }
        disbanded.Clear();
        worksLayer.Visible = any;
        if (!any) return;
        if (flow > 0) WeldSparks(rect);
        worksLayer.QueueRedraw();
    }

    static bool Home(Crew c)
    {
        foreach (var d in c.Drones) if (d.Body.Visible) return false;
        return true;
    }

    void Hire(Entity e, double progress)
    {
        if (Assets.TackleOf(e.Race, Tackle.Drone) is null) return;
        var flare = Warships.LiveryOf(e.Race).Flare;
        var root = new Node2D();
        crewsRoot.AddChild(root);
        var c = new Crew
        {
            Id = e.Id, Side = e.Side, Root = root, X = e.X, Y = e.Y, R = e.Radius, Shown = true,
            Glow = new Color(flare.R, flare.G, flare.B).Lerp(Colors.White, 0.35f), Born = flown, Open = progress > 0.06 ? 1 : 0,
        };
        var station = e.Type == "station";
        if (station)
        {
            foreach (var slot in e.Level < Station.Levels.Count ? Station.Levels[e.Level].Hardpoints : [])
                c.Spots.Add(new Circle(e.X + slot.X, e.Y + slot.Y, slot.Radius ?? Hardpoints.Defs[slot.Role].Radius));
            for (var i = 0; i < Math.Min(CradlesAtMost, c.Spots.Count); i++) c.Cradles.Add(Build(c, e, c.Spots[i], i));
        }
        else c.Cradles.Add(Build(c, e, new Circle(e.X, e.Y, e.Radius), 0));
        if (c.Spots.Count == 0) c.Spots.Add(new Circle(e.X, e.Y, e.Radius));
        Supply(c, e, station);
        var drones = station ? 6 : 3;
        var (fly, cycle) = Shift(c);
        for (var i = 0; i < drones; i++)
        {
            var shadow = Piece(e.Race, Tackle.Drone, DroneSize, true)!;
            var body = Piece(e.Race, Tackle.Drone, DroneSize)!;
            var girder = Piece(e.Race, Tackle.Girder, DroneSize)!;
            girder.Position = new Vector2(0, (float)(-DroneReach / body.Scale.Y));
            girder.Scale /= body.Scale;
            root.AddChild(shadow);
            root.AddChild(body);
            body.AddChild(girder);
            var d = new Drone
            {
                Body = body, Girder = girder, Shadow = shadow, Index = i, X = c.HomeX, Y = c.HomeY,
                Offset = c.Open >= 1 ? Hash(e.Id, i) * cycle : cycle - fly - i * Math.Min(DroneStagger, cycle / drones), Fresh = c.Open < 1,
            };
            if (c.Open >= 1) (d.X, d.Y, _, _) = Course(c, d);
            c.Drones.Add(d);
        }
        crews[e.Id] = c;
    }

    void Supply(Crew c, Entity e, bool station)
    {
        if (station)
        {
            (c.HomeX, c.HomeY, c.HomeId, c.Docked) = (e.X, e.Y, e.Id, true);
            return;
        }
        Entity? best = null;
        var least = SupplyReach;
        foreach (var o in World.Entities)
        {
            if (o.Kind != EntityKind.Structure || o.Side != e.Side || o.Id == e.Id || o.Build < 1 || o.Type != "station" && o.Type != "outpost" || !CanSee(o)) continue;
            var far = Worlds.Hypot(o.X - e.X, o.Y - e.Y);
            if (far < least) (best, least) = (o, far);
        }
        if (best is null) Stock(c);
        else (c.HomeX, c.HomeY, c.HomeId, c.Docked) = (best.X, best.Y, best.Id, true);
    }

    static void Stock(Crew c)
    {
        var side = Hash(c.Id, 5) < 0.5 ? -1 : 1;
        (c.HomeX, c.HomeY, c.Docked) = (c.X + side * c.R * Scaffolds.Side, c.Y + c.R * Scaffolds.Reach, false);
    }

    static Node2D? Piece(Faction race, Tackle t, double scale, bool shadow = false)
    {
        if (Assets.TackleOf(race, t) is not { } l) return null;
        var size = Scaffolds.Radius(t) * 2 * l.Size / Assets.OpaqueSize(l.Key) * scale;
        return new Sprite2D
        {
            Texture = Assets.Plated(l.Key), Material = shadow ? Assets.ShadowPlate(l.Key) : Assets.PartPlate(l.Key),
            Scale = Vector2.One * (float)size, Modulate = shadow ? ScaffoldShadow : Colors.White, ZIndex = shadow ? -1 : 0,
        };
    }

    static Cradle Build(Crew c, Entity e, Circle at, int salt)
    {
        var k = at.R / Scaffolds.Span;
        var shadow = Piece(e.Race, Tackle.Crane, k, true)!;
        var (left, right) = (Piece(e.Race, Tackle.Rail, k)!, Piece(e.Race, Tackle.Rail, k)!);
        var (crane, trolley) = (Piece(e.Race, Tackle.Crane, k)!, Piece(e.Race, Tackle.Trolley, Math.Max(0.6, k))!);
        foreach (var n in new[] { shadow, left, right, crane, trolley }) c.Root.AddChild(n);
        return new Cradle { X = at.X, Y = at.Y, R = at.R, Salt = salt, Left = left, Right = right, Crane = crane, Trolley = trolley, Shadow = shadow, CraneScale = crane.Scale.Y };
    }

    void Rig(Crew c, Cradle k)
    {
        var rails = EaseOutCubic(Math.Min(1, c.Open * 2));
        var bridge = EaseOutCubic(Math.Clamp(c.Open * 2 - 1, 0, 1));
        var still = Settings.Current.ReduceMotion;
        var t = still ? 0 : (flown + Hash(c.Id, k.Salt, 3) * 60) / CraneSweep;
        var y = k.Y + Math.Sin(t * Math.Tau) * k.R * 0.92;
        var x = k.X + Math.Sin(t * Math.Tau * 2.7) * k.R * 0.8 * bridge;
        var side = k.R * (Scaffolds.Side + 0.7 * (1 - rails));
        k.Left.Position = new Vector2((float)(k.X - side), (float)k.Y);
        k.Right.Position = new Vector2((float)(k.X + side), (float)k.Y);
        k.Left.Modulate = k.Right.Modulate = new Color(1, 1, 1, (float)rails);
        k.Crane.Visible = k.Trolley.Visible = k.Shadow.Visible = bridge > 0.01;
        k.Crane.Position = new Vector2((float)k.X, (float)y);
        k.Crane.Scale = k.Shadow.Scale = new Vector2((float)(k.CraneScale * bridge), k.CraneScale);
        k.Shadow.Position = k.Crane.Position + ShadowFall * (float)(k.R * 0.16);
        k.Trolley.Position = new Vector2((float)x, (float)y);
        (k.HeadX, k.HeadY) = (x, y);
    }

    static (double Fly, double Cycle) Shift(Crew c)
    {
        var fly = Math.Clamp(Worlds.Hypot(c.HomeX - c.X, c.HomeY - c.Y) / DronePace, 1, 9);
        return (fly, DroneHops * DroneHop + fly * 2 + DroneDock);
    }

    static (double X, double Y) WeldSpot(Crew c, int drone, int n)
    {
        var at = c.Spots[(int)(Hash(c.Id + 2, drone, n) * c.Spots.Count) % c.Spots.Count];
        var a = Hash(c.Id, drone, n) * Math.Tau;
        var r = at.R * (0.25 + 0.65 * Hash(c.Id + 1, drone, n));
        return (at.X + Math.Cos(a) * r, at.Y + Math.Sin(a) * r);
    }

    static (double X, double Y) Held(Crew c, int drone, int n)
    {
        var (x, y) = WeldSpot(c, drone, n);
        var a = Hash(c.Id, drone, n) * Math.Tau;
        return (x + Math.Cos(a) * DroneReach, y + Math.Sin(a) * DroneReach);
    }

    (double X, double Y, int Weld, bool Laden) Course(Crew c, Drone d)
    {
        var (fly, cycle) = Shift(c);
        var t = flown - c.Born + d.Offset;
        if (d.Fresh && t < cycle - fly) return (c.HomeX, c.HomeY, -1, false);
        if (Settings.Current.ReduceMotion) cycle = DroneHops * DroneHop;
        var turn = (int)Math.Floor(t / cycle);
        var u = t - turn * cycle;
        var first = turn * DroneHops;
        if (u < DroneHops * DroneHop)
        {
            var hop = (int)(u / DroneHop);
            var f = u / DroneHop - hop;
            var to = Held(c, d.Index, first + hop);
            if (f >= DroneFlight || hop == 0) return (to.X, to.Y, first + hop, hop == 0 && f < DroneFlight);
            var from = Held(c, d.Index, first + hop - 1);
            var k = EaseOutCubic(f / DroneFlight);
            return (from.X + (to.X - from.X) * k, from.Y + (to.Y - from.Y) * k, -1, false);
        }
        u -= DroneHops * DroneHop;
        var laden = u >= fly;
        var spot = Held(c, d.Index, laden ? first + DroneHops : first + DroneHops - 1);
        var s = laden ? 1 - Math.Clamp((u - fly - DroneDock) / fly, 0, 1) : u / fly;
        s = s * s * (3 - 2 * s);
        var (dx, dy) = (c.HomeX - spot.X, c.HomeY - spot.Y);
        var bow = Math.Sin(s * Math.PI) * 0.12 * (laden ? 1 : -1);
        return (spot.X + dx * s - dy * bow, spot.Y + dy * s + dx * bow, -1, laden);
    }

    void Fly(Crew c, Drone d, bool busy)
    {
        var (x, y, weld, laden) = busy ? Course(c, d) : (c.HomeX, c.HomeY, -1, false);
        var (dx, dy) = (x - d.X, y - d.Y);
        var far = Math.Sqrt(dx * dx + dy * dy);
        var step = Math.Min(far, DroneRush * flow);
        if (far > 1e-6) (d.X, d.Y) = (d.X + dx / far * step, d.Y + dy / far * step);
        d.Moving = step > 12 * flow && flow > 0 || flow <= 0 && d.Moving;
        d.Welding = weld >= 0 && far < 2 && !laden;
        if (weld >= 0) (d.WeldX, d.WeldY) = WeldSpot(c, d.Index, weld);
        var aim = weld >= 0 && far < 20 ? Math.Atan2(d.WeldY - d.Y, d.WeldX - d.X) : far > 0.01 ? Math.Atan2(dy, dx) : d.Angle;
        d.Angle += Math.IEEERemainder(aim - d.Angle, Math.Tau) * (1 - Math.Exp(-flow * 7));
        var left = Worlds.Hypot(d.X - c.HomeX, d.Y - c.HomeY);
        var alpha = c.Docked || !busy ? Math.Clamp((left - 4) / 26, 0, 1) : 1;
        d.Body.Visible = d.Shadow.Visible = alpha > 0.01;
        if (!d.Body.Visible) return;
        var at = new Vector2((float)d.X, (float)d.Y);
        d.Body.Position = at;
        d.Body.Rotation = d.Shadow.Rotation = (float)(d.Angle + Facing);
        d.Body.Modulate = new Color(1, 1, 1, (float)alpha);
        d.Shadow.Position = at + ShadowFall * 6;
        d.Shadow.Modulate = ScaffoldShadow with { A = ScaffoldShadow.A * (float)alpha };
        d.Girder.Visible = laden;
    }

    static bool Flicker(int id, int salt, double t) => Hash(id + salt, (int)(t * 14)) < 0.65;

    void WeldSparks(Rect2 rect)
    {
        if (fumes.Crowded) return;
        foreach (var c in crews.Values)
        {
            if (!c.Shown) continue;
            foreach (var d in c.Drones)
            {
                if (!d.Welding || fumes.Between(0, 1) > flow * 6 || !rect.HasPoint(new Vector2((float)d.WeldX, (float)d.WeldY))) continue;
                fumes.Sparks(d.WeldX, d.WeldY, d.Angle + Math.PI, 0.9, 2, 46, 0.45, c.Glow);
            }
            if (c.Open < 1) continue;
            foreach (var k in c.Cradles)
                if (fumes.Between(0, 1) < flow * 5) fumes.Sparks(k.HeadX, k.HeadY, fumes.Between(0, 1) * Math.Tau, 0.8, 2, 38, 0.4, c.Glow);
        }
    }

    void DrawCrews(CanvasItem g)
    {
        foreach (var c in crews.Values)
        {
            if (!c.Shown) continue;
            var lamp = Palette.Of(World, c.Side);
            if (c.Open >= 1)
                foreach (var k in c.Cradles)
                    Draw.Glow(g, k.HeadX, k.HeadY, Flicker(c.Id, 40 + k.Salt, flown) ? 13 : 9, c.Glow with { A = 0.6f }, Zoom);
            foreach (var d in c.Drones)
            {
                if (!d.Body.Visible) continue;
                var (cos, sin) = (Math.Cos(d.Angle) * DroneSize, Math.Sin(d.Angle) * DroneSize);
                if (d.Moving) Draw.Glow(g, d.X - cos * 7.5, d.Y - sin * 7.5, 6, c.Glow with { A = 0.75f * d.Body.Modulate.A }, Zoom);
                if (d.Welding && Flicker(c.Id, d.Index, flown))
                {
                    foreach (var s in ArmSides) Draw.Stroke(g, d.X + cos * 7.6 - sin * 1.4 * s, d.Y + sin * 7.6 + cos * 1.4 * s, d.WeldX, d.WeldY, c.Glow with { A = 0.9f }, 0.9);
                    Spot(g, d.WeldX, d.WeldY, 2, 17, c.Glow, 0.36);
                }
                if ((flown * 1.4 + d.Index * 0.3) % 1 < 0.5) Draw.Glow(g, d.X - cos * 2, d.Y - sin * 2, 3.4, lamp with { A = d.Body.Modulate.A }, Zoom);
            }
        }
    }

    static readonly int[] ArmSides = [-1, 1];
}
