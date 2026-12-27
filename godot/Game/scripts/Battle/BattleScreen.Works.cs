// The structures going up on the battlefield, and their levels. Under the bars, a diamond per
// level, the ones reached lit. A building under way shows its girders and is plated patch by patch
// (Plating); so do the hull and the parts of a next level, over the building as it stands. Drones
// go from weld to weld over the site, and a bar under it says how far it is, to all who see it.
using Godot;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;
using SandboxShip.Ui;

namespace SandboxShip.Battle;

public partial class BattleScreen
{
    /// <summary>Seconds a drone takes from one weld to the next, and the share of them it flies.</summary>
    const double DroneHop = 2.4, DroneFlight = 0.35;
    static readonly Color DroneHull = Palette.Hex(0xb9c0cc), DroneDark = Palette.Hex(0x4a5262), WeldLight = Palette.Hex(0xcfe6ff);

    /// <summary>A building's next level going up over it: its sprites, the level they show and how much of them is up.</summary>
    sealed class Site
    {
        public required Node2D Root;
        public required List<Node2D> Parts;
        public int Level;
        public float Raised = -1;
    }

    /// <summary>The works of this frame, by the building they are on, how far along; those the player sees.</summary>
    readonly Dictionary<int, double> works = [];
    /// <summary>The buildings whose view has a site.</summary>
    readonly List<int> sited = [];

    /// <summary>A diamond per level centred on (x, y), those reached filled; nothing for a structure of one level.</summary>
    static void LevelMarks(CanvasItem g, Entity e, double x, double y, double z)
    {
        var levels = Structures.LevelsOf(e);
        if (levels < 2) return;
        var (r, gap) = (3.2 / z, 9 / z);
        var left = x - gap * (levels - 1) / 2;
        for (var i = 0; i < levels; i++)
        {
            var cx = left + i * gap;
            Vector2 P(double dx, double dy) => new((float)(cx + dx), (float)(y + dy));
            var (top, right, bottom, leftPt) = (P(0, -r), P(r, 0), P(0, r), P(-r, 0));
            if (i < e.Level)
            {
                var lit = Palette.Hex(0xe8a13a);
                Draw.Triangle(g, top, right, bottom, lit);
                Draw.Triangle(g, top, bottom, leftPt, lit);
            }
            else
            {
                var dim = Palette.Hex(0x949eb0, 0.8f);
                var w = 1.2 / z;
                Draw.Line(g, top.X, top.Y, right.X, right.Y, dim, w);
                Draw.Line(g, right.X, right.Y, bottom.X, bottom.Y, dim, w);
                Draw.Line(g, bottom.X, bottom.Y, leftPt.X, leftPt.Y, dim, w);
                Draw.Line(g, leftPt.X, leftPt.Y, top.X, top.Y, dim, w);
            }
        }
    }

    /// <summary>How far the work on a building is, 0 to 1; null when there is none.</summary>
    double? WorkOn(Entity e) => works.TryGetValue(e.Id, out var k) ? k : null;

    /// <summary>After the views: what is going up, every side's as far as the player sees, and the sparks of the welds.</summary>
    void SyncWorks()
    {
        works.Clear();
        foreach (var f in World.Factions.Values)
        {
            foreach (var work in f.BuildQueue)
            {
                var e = work.Kind == QueueKind.Upgrade ? Worlds.StationOf(World, f.Id) : World.Entities.Get(work.TargetId);
                // Within its bounds whatever a save or a host says.
                if (e is null || !CanSee(e) || !views.TryGetValue(e.Id, out var v)) continue;
                var k = works[e.Id] = work.Total > 0 ? Math.Clamp(1 - work.Remaining / work.Total, 0, 1) : 0;
                if (v.Site is null) SiteOver(e, v);
                if (v.Site is not { } site || Math.Abs(k - site.Raised) < 0.008) continue;
                site.Raised = (float)k;
                foreach (var p in site.Parts) Plating.Raise(p, site.Raised, v.Wear.Seed);
            }
        }
        // Done, the building has a new view, without a site; called off or out of sight, the site goes.
        for (var i = sited.Count - 1; i >= 0; i--)
        {
            if (views.TryGetValue(sited[i], out var v) && v.Site is { } site)
            {
                if (works.ContainsKey(sited[i])) continue;
                site.Root.QueueFree();
                v.Site = null;
            }
            sited.RemoveAt(i);
        }
        foreach (var e in World.Entities)
        {
            if (e.Kind == EntityKind.Structure && e.Build < 1 && CanSee(e)) works[e.Id] = Math.Clamp(e.Build, 0, 1);
        }
        worksLayer.Visible = Zoom >= LodSimple && works.Count > 0;
        if (!worksLayer.Visible) return;
        if (flow > 0) WeldSparks();
        worksLayer.QueueRedraw();
    }

    /// <summary>The next level's hull and parts, laid over a building's own hull and under what moves on it.</summary>
    void SiteOver(Entity e, View v)
    {
        var next = e.Level + 1;
        var station = e.Type == "station";
        Look? look = null;
        IReadOnlyList<HardpointSlot> slots = [];
        var radius = e.Radius;
        if (station && next <= Station.Levels.Count) (look, slots) = (Assets.StationLook(e.Race, next), Station.Levels[next - 1].Hardpoints);
        else if (Ids.IsBuildable(e.Type, out var type) && Buildables.Defs[type].Tiers is { } tiers && next - 2 < tiers.Count)
        {
            var tier = tiers[next - 2];
            (look, slots, radius) = (Assets.BuildingLook(e.Race, type, next), tier.Hardpoints ?? [], tier.Radius ?? radius);
        }
        if (look is null) return;
        var site = new Site { Root = new Node2D(), Parts = [], Level = next };
        void Lay(Layer l, double r, double x, double y, double turn)
        {
            var s = (Node2D)Sprite(l.Key, r * 2 * l.Size / Assets.OpaqueSize(l.Key), null);
            s.Position = new Vector2((float)x, (float)y);
            s.Rotation = (float)turn;
            site.Root.AddChild(s);
            site.Parts.Add(s);
        }
        // Its last layer: under a mine's, its rock stays as it is.
        Lay(look.Layers[^1], radius, 0, 0, 0);
        foreach (var slot in slots)
        {
            if (Assets.PartLook(e.Race, slot.Role, (slot.Weapons ?? Hardpoints.Defs[slot.Role].Weapons).FirstOrDefault()) is { } part)
                Lay(part.Layers[0], slot.Radius ?? Hardpoints.Defs[slot.Role].Radius, slot.X, slot.Y, Math.Atan2(slot.Y, slot.X) + Facing);
        }
        v.Root.AddChild(site.Root);
        v.Root.MoveChild(site.Root, v.Hull[^1].GetIndex() + 1);
        v.Site = site;
        sited.Add(e.Id);
    }

    /// <summary>A building as far up as it is built, its rig at work once it stands.</summary>
    void SyncRise(Entity e, View v, bool seen)
    {
        var built = (float)Math.Clamp(e.Build, 0, 1);
        if (built != v.Raised && (built >= 1 || Math.Abs(built - v.Raised) >= 0.008f))
        {
            v.Raised = built;
            // The last layer: a mine's rock was there before it.
            Plating.Raise(v.Hull[^1], built, v.Wear.Seed);
            if (v.Rig is not null) Plating.Raise(v.Rig, built, v.Wear.Seed);
            if (v.Gun is not null) Plating.Raise(v.Gun, built, v.Wear.Seed);
        }
        if (v.Rig is null || built < 1 || !seen || flow <= 0 || !Ids.IsBuildable(e.Type, out var type)) return;
        var (motion, pace, reach) = ShipForge.RigOf(type);
        var t = flown * pace + e.Id;
        if (motion == ShipForge.RigMotion.Turn) v.Rig.Rotation = (float)(t % Math.Tau);
        else v.Rig.Position = new Vector2(0, (float)((ShipForge.RigAt(type) + reach * Math.Sin(t)) * e.Radius));
    }

    /// <summary>The drones on a building's site: more on a station.</summary>
    static int DronesOn(Entity e) => e.Radius > 60 ? 6 : 2;

    /// <summary>Where a drone is over its site, how far through its weld (0 while it flies), and which weld that is.</summary>
    (double X, double Y, double Weld, int Hop) DroneAt(Entity e, int i)
    {
        var t = flown / DroneHop + Hash(e.Id, i) * 7;
        var hop = (int)t;
        (double X, double Y) Spot(int n)
        {
            var a = Hash(e.Id, i, n) * Math.Tau;
            var r = e.Radius * (0.35 + 0.65 * Hash(e.Id + 1, i, n));
            return (e.X + Math.Cos(a) * r, e.Y + Math.Sin(a) * r);
        }
        var (from, to) = (Spot(hop), Spot(hop + 1));
        var f = t - hop;
        var k = EaseOutCubic(Math.Min(1, f / DroneFlight));
        return (from.X + (to.X - from.X) * k, from.Y + (to.Y - from.Y) * k, f < DroneFlight ? 0 : (f - DroneFlight) / (1 - DroneFlight), hop);
    }

    void WeldSparks()
    {
        if (fumes.Crowded) return;
        var rect = ViewRect().Grow(40);
        foreach (var id in works.Keys)
        {
            if (World.Entities.Get(id) is not { } e) continue;
            for (var i = 0; i < DronesOn(e); i++)
            {
                if (fumes.Between(0, 1) > flow * 5) continue;
                var (x, y, weld, hop) = DroneAt(e, i);
                if (weld <= 0 || !rect.HasPoint(new Vector2((float)x, (float)y))) continue;
                fumes.Sparks(x, y, Hash(id, i, hop) * Math.Tau, 0.7, 2, 42, 0.45, SparkTint);
            }
        }
    }

    /// <summary>The drones at work: a few pixels of hull, a lamp, and the light of their welds.</summary>
    void DrawWorks(CanvasItem g)
    {
        const double px = ShipForge.StructurePixel;
        var rect = ViewRect().Grow(40);
        foreach (var id in works.Keys)
        {
            if (World.Entities.Get(id) is not { } e) continue;
            for (var i = 0; i < DronesOn(e); i++)
            {
                var (x, y, weld, hop) = DroneAt(e, i);
                if (!rect.HasPoint(new Vector2((float)x, (float)y))) continue;
                // It holds off its weld, on the side it came to.
                var a = Hash(id, i, hop) * Math.Tau;
                var (dx, dy) = (x + Math.Cos(a) * 4 * px, y + Math.Sin(a) * 4 * px);
                if (weld > 0 && Hash(id + i, (int)(flown * 14)) < 0.65)
                    Spot(g, x, y, 2 * px, 5 * px, WeldLight, 0.22);
                Draw.Rect(g, dx - 2 * px, dy - px, 4 * px, 2 * px, DroneDark);
                Draw.Rect(g, dx - px, dy - 2 * px, 2 * px, 3 * px, DroneHull);
                if ((flown * 1.4 + i * 0.3) % 1 < 0.5) Draw.Rect(g, dx - 0.5 * px, dy - 1.5 * px, px, px, Palette.Of(World, e.Side));
            }
        }
    }

    /// <summary>
    /// A building in hand, as it would stand: its own sprites, its corners green or red, how far it
    /// would reach (its guns, its repairs, the ground it opens), and why it cannot go there.
    /// </summary>
    void DrawPlacement(DrawCanvas g, Ghost ghost, Color color, double z)
    {
        var def = Buildables.Defs[ghost.Type];
        var look = Assets.BuildingLook(Worlds.RaceOf(World, Opts.Player), ghost.Type, 1);
        var reach = def.Weapons.Count > 0 && def.Zone is null ? Weapons.MaxRange(def.Weapons) : def.Repair?.Range ?? def.Zone ?? 0;
        if (reach > 0) Draw.Ring(g, ghost.X, ghost.Y, reach, color with { A = 0.35f }, 1.5 / z, z);
        if (look is not null)
        {
            var tint = Colors.White.Lerp(color, ghost.Ok ? 0.25f : 0.7f) with { A = 0.75f };
            foreach (var l in new[] { look.Rig, look.Gun }.OfType<Layer>().Prepend(look.Layers[^1]))
                Draw.Sprite(g, Assets.Frame(l.Key), ghost.X + l.X * def.Radius, ghost.Y + l.Y * def.Radius, 0, def.Radius * 2 * l.Size / Assets.OpaqueSize(l.Key), tint);
        }
        var r = def.Radius * 1.25 + 4 / z;
        Corners(g, ghost.X, ghost.Y, r, color, z);
        if (!ghost.Ok) Draw.Text(g, UiTheme.Mono, Lang.T(ghost.Reason), ghost.X, ghost.Y + r + 18 / z, 14, color.Lightened(0.25f), z, new Color(0.03f, 0.04f, 0.06f, 0.9f));
    }

    /// <summary>Four corners round a spot, `r` from its middle.</summary>
    static void Corners(CanvasItem g, double x, double y, double r, Color color, double z)
    {
        var arm = r * 0.4;
        foreach (var (sx, sy) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
        {
            Draw.Line(g, x + sx * r, y + sy * r, x + sx * (r - arm), y + sy * r, color, BracketStroke / z);
            Draw.Line(g, x + sx * r, y + sy * r, x + sx * r, y + sy * (r - arm), color, BracketStroke / z);
        }
    }

    /// <summary>The asteroid fields no mine works yet as far as the player knows, while one is being placed.</summary>
    void FreeFields(CanvasItem g, Color color, double z)
    {
        foreach (var field in World.Fields)
        {
            // An enemy's mine not seen yet is not given away.
            var mine = World.Entities.Get(field.MineId);
            if (mine is null || mine.Side != Opts.Player && !CanSee(mine) && !Vision.WasSeen(World, Opts.Player, mine)) Corners(g, field.X, field.Y, field.Radius, color, z);
        }
    }

    /// <summary>Where building is allowed: the edge of all the areas together, not each one's circle over the others.</summary>
    static void ZonesOutline(CanvasItem g, List<Circle> zones, Color color, double z)
    {
        const int steps = 96;
        for (var n = 0; n < zones.Count; n++)
        {
            var c = zones[n];
            for (var i = 0; i < steps; i++)
            {
                var (a0, a1) = (i * Math.Tau / steps, (i + 1) * Math.Tau / steps);
                var middle = (a0 + a1) / 2;
                var (mx, my) = (c.X + Math.Cos(middle) * c.R, c.Y + Math.Sin(middle) * c.R);
                if (zones.Where((o, at) => at != n && Worlds.Hypot(o.X - mx, o.Y - my) < o.R).Any()) continue;
                Draw.Line(g, c.X + Math.Cos(a0) * c.R, c.Y + Math.Sin(a0) * c.R, c.X + Math.Cos(a1) * c.R, c.Y + Math.Sin(a1) * c.R, color, 1.5 / z);
            }
        }
    }

    /// <summary>How far a building's work is: an amber bar under it, past a station's parts.</summary>
    static void WorkBar(CanvasItem g, Entity e, double k, double z)
    {
        var (w, h) = (Math.Max(28 / z, e.Radius * 1.6), 4 / z);
        var (x, y) = (e.X - w / 2, e.Y + e.Radius * (e.Type == "station" ? 2 : 1.3) + 4 / z);
        Draw.Rect(g, x - 1 / z, y - 1 / z, w + 2 / z, h + 2 / z, Palette.Hex(0x0b0d12, 0.8f));
        Draw.Rect(g, x, y, w * k, h, Palette.Hex(0xe8a13a));
    }
}
