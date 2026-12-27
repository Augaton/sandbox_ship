using Godot;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;

namespace SandboxShip.Battle;

public partial class BattleScreen
{
    readonly GlowBatch halos = new();
    DrawCanvas lightLayer = null!, hazeLayer = null!;

    static readonly Color FireLight = new(1f, 0.52f, 0.18f), DustTint = new(0.62f, 0.5f, 0.42f);

    void BuildLightLayers()
    {
        lightLayer = Layer(Depth.Fx - 0.3, "lights", DrawLights);
        lightLayer.Batch = null;
        lightLayer.Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
        lightLayer.TextureFilter = CanvasItem.TextureFilterEnum.Linear;
        lightLayer.TextureRepeat = CanvasItem.TextureRepeatEnum.Disabled;
        hazeLayer = Layer(Depth.Field - 0.1, "haze", DrawHaze);
        hazeLayer.Batch = null;
        hazeLayer.TextureFilter = CanvasItem.TextureFilterEnum.Linear;
    }

    void DrawHaze(DrawCanvas g)
    {
        foreach (var f in World.Fields)
        {
            var at = new Vector2((float)f.X, (float)f.Y);
            var r = (float)f.Radius;
            halos.Spot(at, r * 1.7f, DustTint with { A = 0.2f });
            for (var i = 0; i < 5; i++)
            {
                var a = i * 2.4f + (float)(f.X * 0.01);
                halos.Spot(at + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r * 0.6f, r * (0.6f + 0.12f * i), DustTint with { A = 0.13f });
            }
        }
        halos.Flush(g);
    }

    static Color ShotLight(Faction race, WeaponKind kind) => kind switch
    {
        WeaponKind.Torpedo or WeaponKind.Missile => new Color(1f, 0.62f, 0.28f),
        WeaponKind.Ion => IonTint,
        _ => EngineTint(race) is var c && kind == WeaponKind.Bullet ? c.Lerp(new Color(1f, 0.8f, 0.5f), 0.6f) : Palette.Of(race).Lerp(Colors.White, 0.25f),
    };

    void DrawLights(DrawCanvas g)
    {
        if (!Settings.Current.Lights || Zoom < LodIcons) return;
        var rect = ViewRect().Grow(120);
        var crowd = 1f / (1f + Math.Max(0, shipsOnScreen - 25) * 0.02f);
        EngineLights(rect, crowd);
        LampLights(rect);
        ShotLights(rect);
        BeamLights();
        fumes.Lights(halos, FireLight);
        foreach (var b in blazes)
        {
            var age = (float)((flown - b.Born) / b.Life);
            var at = b.At + b.Drift * (float)(flown - b.Born);
            halos.Spot(at, b.Reach * 0.75f, FireLight with { A = 0.42f * (1 - age) });
            if (age < 0.25f) halos.Spot(at, b.Reach * 0.4f, new Color(1f, 0.9f, 0.7f, 0.8f * (1 - age * 4)));
        }
        halos.Flush(g);
    }

    void EngineLights(Rect2 rect, float crowd)
    {
        foreach (var e in World.Entities)
        {
            if (e.Kind != EntityKind.Ship || !views.TryGetValue(e.Id, out var v) || !v.Shown || !v.EngineOn || v.Engine is null || !rect.HasPoint(v.Position)) continue;
            var w = v.Wear;
            var back = new Vector2(-(float)Math.Cos(e.Angle), -(float)Math.Sin(e.Angle));
            var size = (float)Math.Clamp(w.Girth * 1.05, 12, 100) * (0.75f + 0.35f * w.Plume);
            var tint = EngineTint(e.Race) with { A = (e.Size == SizeClass.Small ? 0.55f : 0.6f) * v.Alpha * crowd * Math.Clamp(w.Plume, 0.3f, 1.3f) };
            halos.Oval(Stern(e, v) + back * size * 0.45f, back * size * 1.35f, size, tint);
        }
    }

    void LampLights(Rect2 rect)
    {
        foreach (var e in World.Entities)
        {
            if (e.Type != "station" || e.Build < 1 || !CanSee(e) || !rect.Grow((float)e.Radius).HasPoint(new Vector2((float)e.X, (float)e.Y))) continue;
            var beat = 0.8f + 0.2f * (float)Math.Sin(flown * 1.6 + e.Id);
            halos.Spot(new Vector2((float)e.X, (float)e.Y), (float)e.Radius * 0.55f, EngineTint(e.Race) with { A = 0.34f * beat });
        }
    }

    void ShotLights(Rect2 rect)
    {
        var budget = 900;
        foreach (var p in World.Projectiles)
        {
            var at = new Vector2((float)p.X, (float)p.Y);
            if (!rect.HasPoint(at) || budget-- <= 0) continue;
            var way = new Vector2((float)p.Vx, (float)p.Vy).Normalized();
            var (len, wide, a) = p.Kind switch
            {
                WeaponKind.Torpedo => (24f, 17f, 0.5f),
                WeaponKind.Missile => (14f, 10f, 0.42f),
                WeaponKind.Bullet => IsRailRound(p) ? (34f, 9f, 0.6f) : (10f, 7f, 0.35f),
                WeaponKind.Ion => (24f, 16f, 0.6f),
                WeaponKind.Ray => (34f, 15f, 0.42f),
                _ => (20f, 12f, 0.45f),
            };
            halos.Oval(at, way * len, wide, ShotLight(Worlds.RaceOf(World, p.Side), p.Kind) with { A = a });
        }
    }

    void BeamLights()
    {
        foreach (var b in World.Beams)
        {
            if (World.Entities.Get(b.From) is not { } from || World.Entities.Get(b.To) is not { } to || (!CanSee(from) && !CanSee(to))) continue;
            var (kx, ky) = Worlds.Keel(to, from.X, from.Y);
            var (start, end) = (new Vector2((float)from.X, (float)from.Y), new Vector2((float)kx, (float)ky));
            var len = Math.Max(1, start.DistanceTo(end));
            end += (start - end) / len * (float)(to.Girth * 0.7);
            var throb = 0.8f + 0.2f * (float)Math.Sin(Now / 40 + b.From);
            var tint = Palette.Of(World, b.Side);
            halos.Band(start, end, 11, tint with { A = 0.34f * throb }, tint with { A = 0.42f * throb });
            halos.Spot(start, 16, tint with { A = 0.5f * throb });
            halos.Spot(end, 26, tint.Lerp(Colors.White, 0.35f) with { A = 0.6f * throb });
        }
    }
}
