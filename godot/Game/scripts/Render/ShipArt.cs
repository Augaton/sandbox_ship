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
    public static void Draw(CanvasItem g, Faction race, ShipClass cls, Vector2 at, double k, double angle = 0, bool parts = true, float alpha = 1, float shade = 1)
    {
        var def = Ships.Defs[cls];
        var look = Assets.ShipLook(race, cls);
        foreach (var l in look.Layers) Sprite(g, at, k, angle, l.Key, def.Radius, l.Size, -l.Y * def.Radius, l.X * def.Radius, look.Tint ? Palette.Of(race) : Colors.White, 0, alpha, shade);
        IEnumerable<HardpointSlot> slots = parts ? [.. def.Hardpoints ?? [], .. Arms.SlotOf(race, cls) is { } arm ? [arm] : Array.Empty<HardpointSlot>()] : [];
        Parts(g, race, slots, at, k, angle, alpha, shade);
        g.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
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
