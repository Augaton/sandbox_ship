// A ship drawn in a panel (the codex, the options' pictures) as the battle draws it
// (BattleScreen.CreateView, --start=gallery): its hull's layers in its race's colors, and over
// them each of its parts on its slot.
using Godot;
using SandboxShip.Core;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;

namespace SandboxShip.Render;

public static class ShipArt
{
    /// <summary>
    /// The ship centered on `at`, `k` pixels per world unit, its bow turned `angle` from the right.
    /// `parts`: with its turrets and other parts, or its bare hull. On an item that has the battle's
    /// material (Assets.Plate), that one finds the smooth drawing by itself.
    /// </summary>
    public static void Draw(CanvasItem g, Faction race, ShipClass cls, Vector2 at, double k, double angle = 0, bool parts = true, float alpha = 1, float shade = 1, Vector2 shadow = default, double burn = -1)
    {
        var def = Ships.Defs[cls];
        var look = Assets.ShipLook(race, cls);
        if (shadow != default)
            foreach (var l in look.Layers) Sprite(g, at + shadow, k, angle, l.Key, def.Radius, l.Size, -l.Y * def.Radius, l.X * def.Radius, Colors.Black, 0, 0.42f * alpha, 1);
        if (burn >= 0 && look.Engine is { } engine && Assets.Anim(engine, true) is var flames && flames.GetFrameCount(Loop) is > 0 and var count)
        {
            var tex = flames.GetFrameTexture(Loop, (int)(burn * 12) % count);
            var s = Scale(look, def, k);
            g.DrawSetTransform(at, (float)(angle + Math.PI / 2), new Vector2(s, s));
            g.DrawTexture(tex, -tex.GetSize() / 2, new Color(1, 1, 1, alpha));
        }
        foreach (var l in look.Layers) Sprite(g, at, k, angle, l.Key, def.Radius, l.Size, -l.Y * def.Radius, l.X * def.Radius, look.Tint ? Palette.Of(race) : Colors.White, 0, alpha, shade);
        IEnumerable<HardpointSlot> slots = parts ? [.. def.Hardpoints ?? [], .. Arms.SlotOf(race, cls) is { } arm ? [arm] : Array.Empty<HardpointSlot>()] : [];
        Parts(g, race, slots, at, k, angle, alpha, shade);
        g.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    static readonly StringName Loop = "default";

    static float Scale(Look look, ShipDef def, double k) => (float)(def.Radius * 2 * look.Layers[0].Size / Assets.OpaqueSize(look.Layers[0].Key) * k);

    public static void Glow(GlowBatch glow, Faction race, ShipClass cls, Vector2 at, double k, double angle, float strength)
    {
        var look = Assets.ShipLook(race, cls);
        if (look.Engine is not { } engine || Assets.FlameOf(engine) is not { } flame) return;
        var s = Scale(look, Ships.Defs[cls], k);
        var hue = Assets.Military && race != Faction.Errant && Warships.LiveryOf(race).Flare is var f ? new Color((float)f.R, (float)f.G, (float)f.B) : Palette.Of(race);
        var middle = new Vector2(Assets.FrameWidth(engine) ?? 0, Assets.FrameHeight(engine) ?? 0) / 2;
        var back = Vector2.Left.Rotated((float)angle);
        foreach (var (x, w) in flame.Nozzles)
        {
            var from = at + ((new Vector2((float)x, flame.Top) - middle) * s).Rotated((float)(angle + Math.PI / 2));
            var wide = Math.Max(2.5f, (float)w * s);
            glow.Oval(from + back * wide * 1.6f, back * wide * 3.2f, wide * 1.3f, hue with { A = 0.5f * strength });
            glow.Spot(from, wide * 1.1f, hue.Lightened(0.4f) with { A = 0.45f * strength });
        }
    }

    public static void Parts(CanvasItem g, Faction race, IEnumerable<HardpointSlot> slots, Vector2 at, double k, double angle = 0, float alpha = 1, float shade = 1, bool outward = false)
    {
        foreach (var slot in slots)
        {
            var weapon = (slot.Weapons ?? Hardpoints.Defs[slot.Role].Weapons).FirstOrDefault();
            if (Assets.PartLook(race, slot.Role, weapon) is not { } part) continue;
            Sprite(g, at, k, angle, part.Layers[0].Key, slot.Radius ?? Hardpoints.Defs[slot.Role].Radius, part.Layers[0].Size, slot.X, slot.Y, Colors.White, outward ? Math.Atan2(slot.Y, slot.X) : slot.Role == HardpointRole.Arm ? Arms.Rest(race) : 0, alpha, shade);
        }
    }

    static void Sprite(CanvasItem g, Vector2 at, double k, double angle, string key, double radius, double size, double x, double y, Color tint, double turn, float alpha, float shade)
    {
        var tex = g.Material is null ? Assets.Frame(key) : Assets.Plated(key);
        var s = (float)(radius * 2 * size / Assets.OpaqueSize(key) * k);
        // A sprite is drawn bow up: a quarter turn brings it to the right.
        g.DrawSetTransform(at + new Vector2((float)(x * k), (float)(y * k)).Rotated((float)angle), (float)(angle + turn + Math.PI / 2), new Vector2(s, s));
        g.DrawTexture(tex, -tex.GetSize() / 2, new Color(tint.R * shade, tint.G * shade, tint.B * shade, alpha));
    }
}
