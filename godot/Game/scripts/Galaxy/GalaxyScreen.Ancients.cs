// An ancient weapon on the galaxy map: aiming it (the planets it can strike, ringed in red as the star lance's), the shot
// confirmed in the HUD, and the ruins marked beside their planet.
using Godot;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;

namespace SandboxShip.Campaign;

public partial class GalaxyScreen
{
    /// <summary>The weapon being aimed: the next click on a planet asks to fire it there.</summary>
    public AncientTech? AncientAim { get; private set; }

    static readonly Color WeaponColor = Palette.Hex(0xe0614a), HullColor = Palette.Hex(0x6aa9e0), CoreColor = Palette.Hex(0xb98cf0), RuinColor = Palette.Hex(0xcdbf95);

    public void BeginAncient(AncientTech weapon)
    {
        Rallying = false;
        LanceFrom = null;
        AncientAim = weapon;
        Hud.Toast("Clique sur une planète ennemie à portée de l'institut (Échap : annuler)");
    }

    /// <summary>Gives up aiming; false when nothing was being aimed.</summary>
    bool CancelAncient()
    {
        if (AncientAim is null) return false;
        AncientAim = null;
        return true;
    }

    void AimAncient(AncientTech weapon, int? target)
    {
        AncientAim = null;
        if (target is not int t)
        {
            Hud.Toast("Tir annulé");
            return;
        }
        Hud.ConfirmAncient(weapon, t);
    }

    /// <summary>Over the planets: a ruin's mark up and to the right (a broken stone, its fragment's color once probed), and, while aiming, the planets in reach.</summary>
    void DrawAncients(DrawCanvas o)
    {
        var g = Galaxy;
        var t = Godot.Time.GetTicksMsec() / 1000.0;
        foreach (var p in g.Planets)
        {
            if (p.Site is not { } site) continue;
            var known = Galaxies.KnowsSite(g, Player, p);
            var color = site.DugBy is not null ? Palette.Muted : !known ? RuinColor : site.Kind switch { Fragment.Weapon => WeaponColor, Fragment.Hull => HullColor, _ => CoreColor };
            var (cx, cy) = (Sx(p.X) + Radius(p) + 10, Sy(p.Y) - Radius(p) - 6);
            // A leaning shard: a quadrilateral, hollow once dug.
            Vector2[] shard = [new((float)(cx - 7), (float)(cy + 9)), new((float)(cx - 3), (float)(cy - 9)), new((float)(cx + 6), (float)(cy - 4)), new((float)(cx + 8), (float)(cy + 9))];
            Draw.Flush(o);
            if (site.DugBy is null) o.DrawColoredPolygon(shard, color with { A = known ? 1 : (float)(0.65 + 0.3 * Math.Sin(t * 2.5)) });
            o.DrawPolyline([.. shard, shard[0]], site.DugBy is null ? Palette.Bg : color, 1.5f);
        }
        if (AncientAim is not AncientTech weapon) return;
        var pulse = (float)(0.5 + 0.5 * Math.Sin(t * 5));
        foreach (var p in g.Planets)
        {
            if (Galaxies.CanFire(g, Player, weapon, p.Id).Ok)
                Draw.Ring(o, Sx(p.X), Sy(p.Y), Radius(p) + 12, Palette.Danger with { A = 0.5f + 0.4f * pulse }, 3, 1);
        }
    }
}
