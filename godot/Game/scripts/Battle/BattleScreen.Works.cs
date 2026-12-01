// The structures' levels on the battlefield. Under the bars, a diamond per level, the ones
// reached lit. While a level is under way, its site shows to all who see the building: the next
// level's hull and parts as a hologram over the building, as the jumps show what comes,
// construction drones going round it and welding, and its progress in a ring. A fortress's
// station keeps a halo, its doctrine's mark.
using Godot;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;

namespace SandboxShip.Battle;

public partial class BattleScreen
{
    const int WorkDrones = 3;
    static readonly Color HoloTint = new(0.62f, 0.88f, 1f);

    /// <summary>How many levels a structure has: the station's, a building's tiers and one; 1 for anything else.</summary>
    static int LevelsOf(Entity e) =>
        e.Type == "station" ? Station.Levels.Count
        : e.Kind == EntityKind.Structure && Ids.IsBuildable(e.Type, out var type) ? 1 + (Buildables.Defs[type].Tiers?.Count ?? 0)
        : 1;

    /// <summary>A diamond per level centred on (x, y), those reached filled; nothing for a structure of one level.</summary>
    static void LevelMarks(CanvasItem g, Entity e, double x, double y, double z)
    {
        var levels = LevelsOf(e);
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

    /// <summary>The levels under way, every side's, over the buildings the player sees; then the fortresses' halos.</summary>
    void DrawWorks(CanvasItem g)
    {
        var rect = ViewRect().Grow(300);
        foreach (var f in World.Factions.Values)
        {
            foreach (var work in f.BuildQueue)
            {
                var e = work.Kind == QueueKind.Upgrade ? Worlds.StationOf(World, f.Id) : World.Entities.Get(work.TargetId);
                if (e is null || !rect.HasPoint(new Vector2((float)e.X, (float)e.Y)) || !CanSee(e)) continue;
                DrawSite(g, e, work.Total > 0 ? 1 - work.Remaining / work.Total : 0);
            }
            if (f.Doctrine == StationDoctrine.Fortress && Worlds.StationOf(World, f.Id) is { } station && rect.HasPoint(new Vector2((float)station.X, (float)station.Y)) && CanSee(station))
                DrawHalo(g, station);
        }
    }

    /// <summary>A building taking its next level, `k` of the way there.</summary>
    void DrawSite(CanvasItem g, Entity e, double k)
    {
        var z = Zoom;
        var now = Now / 1000;
        var next = e.Level + 1;
        var look = e.Type == "station" ? Assets.StationLook(e.Race, next)
            : Ids.IsBuildable(e.Type, out var type) ? Assets.BuildingLook(e.Race, type, next) : null;
        var flicker = 0.75 + 0.25 * Math.Sin(now * 17 + e.Id);
        // The next level's hull, faint, coming clearer as the work goes on.
        if (look is not null)
        {
            var layer = look.Layers[0];
            Draw.Sprite(g, Assets.Frame(layer.Key), e.X, e.Y, 0, LayerScale(e, layer.Key, layer.Size),
                HoloTint with { A = (float)((0.14 + 0.22 * k) * flicker) });
        }
        // The station's new parts at their places.
        if (e.Type == "station" && next <= Station.Levels.Count)
        {
            foreach (var slot in Station.Levels[next - 1].Hardpoints)
            {
                var part = Assets.PartLook(e.Race, slot.Role, Hardpoints.Defs[slot.Role].Weapons.FirstOrDefault());
                if (part is null) continue;
                var layer = part.Layers[0];
                var size = Hardpoints.Defs[slot.Role].Radius * 2 * layer.Size / Assets.OpaqueSize(layer.Key);
                Draw.Sprite(g, Assets.Frame(layer.Key), e.X + slot.X, e.Y + slot.Y, Math.Atan2(slot.Y, slot.X) + Facing, size,
                    HoloTint with { A = (float)((0.3 + 0.35 * k) * flicker) });
            }
        }
        // Its progress round it, and the drones that build it.
        var r = e.Radius * (e.Type == "station" ? 1.45 : 1.6) + 10 / z;
        Draw.Ring(g, e.X, e.Y, r, Palette.Hex(0x2a3446, 0.7f), 3 / z, z);
        Draw.Arc(g, e.X, e.Y, r, -Math.PI / 2, -Math.PI / 2 + Math.Tau * k, Math.Max(8, (int)(48 * k)), Palette.Hex(0xe8a13a, 0.9f), 3 / z);
        for (var i = 0; i < WorkDrones; i++)
        {
            var a = now * 0.7 + i * Math.Tau / WorkDrones + e.Id;
            var (dx, dy) = (Math.Cos(a) * r * 0.82, Math.Sin(a) * r * 0.82);
            Draw.Disc(g, e.X + dx, e.Y + dy, 2.5 / z, HyperWhite, z);
            // Welding now and then: a short beam to the hull.
            if (Hash(e.Id, i, (int)(now * 3)) < 0.55)
                Draw.Line(g, e.X + dx, e.Y + dy, e.X + dx * 0.55, e.Y + dy * 0.55, HyperLight with { A = 0.6f }, 1.2 / z);
        }
    }

    /// <summary>A fortress's station: a slow halo, its doctrine's mark.</summary>
    void DrawHalo(CanvasItem g, Entity station)
    {
        var z = Zoom;
        var pulse = 0.5 + 0.5 * Math.Sin(Now / 900.0);
        var r = station.Radius * 1.75;
        Draw.Disc(g, station.X, station.Y, r, Palette.Hex(0x5aa9e6, 0.05f), z);
        Draw.Ring(g, station.X, station.Y, r, Palette.Hex(0x5aa9e6, (float)(0.25 + 0.2 * pulse)), 2 / z, z);
    }
}
