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
    public static void Draw(CanvasItem g, Faction race, ShipClass cls, Vector2 at, double k, double angle = 0, bool parts = true, float alpha = 1)
    {
        var def = Ships.Defs[cls];
        var look = Assets.ShipLook(race, cls);
        void Sprite(string key, double radius, double size, double x, double y, Color tint, double turn = 0)
        {
            var tex = g.Material is null ? Assets.Frame(key) : Assets.Plated(key);
            var s = (float)(radius * 2 * size / Assets.OpaqueSize(key) * k);
            // A sprite is drawn bow up: a quarter turn brings it to the right.
            g.DrawSetTransform(at + new Vector2((float)(x * k), (float)(y * k)).Rotated((float)angle), (float)(angle + turn + Math.PI / 2), new Vector2(s, s));
            g.DrawTexture(tex, -tex.GetSize() / 2, tint with { A = alpha });
        }
        foreach (var l in look.Layers) Sprite(l.Key, def.Radius, l.Size, -l.Y * def.Radius, l.X * def.Radius, look.Tint ? Palette.Of(race) : Colors.White);
        IEnumerable<HardpointSlot> slots = parts ? [.. def.Hardpoints ?? [], .. Arms.SlotOf(race, cls) is { } arm ? [arm] : Array.Empty<HardpointSlot>()] : [];
        foreach (var slot in slots)
        {
            var weapon = (slot.Weapons ?? Hardpoints.Defs[slot.Role].Weapons).FirstOrDefault();
            if (Assets.PartLook(race, slot.Role, weapon) is not { } part) continue;
            Sprite(part.Layers[0].Key, slot.Radius ?? Hardpoints.Defs[slot.Role].Radius, part.Layers[0].Size, slot.X, slot.Y, Colors.White, slot.Role == HardpointRole.Arm ? Arms.Rest(race) : 0);
        }
        g.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
