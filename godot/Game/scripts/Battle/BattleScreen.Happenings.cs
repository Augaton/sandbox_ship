using Godot;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;
using SandboxShip.Ui;

namespace SandboxShip.Battle;

public partial class BattleScreen
{
    static readonly Color FlareTint = new(1f, 0.55f, 0.2f), DerelictTint = new(0.5f, 0.55f, 0.62f, 0.85f);

    void DrawHappening(DrawCanvas g)
    {
        if (World.Happening is not { } h || h.Kind == HappeningKind.None) return;
        var z = Zoom;
        var pulse = (float)(0.5 + 0.5 * Math.Sin(Now / 250));
        switch (h.Kind)
        {
            case HappeningKind.Derelict:
                DrawDerelict(g, h, z, pulse);
                break;
            case HappeningKind.Cargo:
                if (h.Begun && Happenings.Cargo(World) is { } cargo) Draw.Ring(g, cargo.X, cargo.Y, cargo.Radius + 40, Palette.Accent with { A = 0.4f + 0.4f * pulse }, 2 / z, z);
                else if (!h.Begun) Draw.DashedRing(g, h.X, h.Y, 120, Palette.Accent with { A = 0.4f + 0.4f * pulse }, 3 / z, z);
                break;
            case HappeningKind.Flare when h.Begun:
                Draw.Rect(g, 0, 0, World.Width, World.Height, FlareTint with { A = 0.05f + 0.03f * pulse });
                break;
        }
    }

    void DrawDerelict(DrawCanvas g, HappeningState h, double z, float pulse)
    {
        var r = Happenings.Radius;
        if (!h.Begun)
        {
            Draw.DashedRing(g, h.X, h.Y, r, Palette.Accent with { A = 0.3f + 0.4f * pulse }, 2 / z, z);
            return;
        }
        var color = h.Claim is Side by ? Palette.Of(World, by) : Palette.Accent;
        Draw.Disc(g, h.X, h.Y, r, color with { A = 0.05f }, z);
        Draw.Ring(g, h.X, h.Y, r, color with { A = 0.8f }, 2 / z, z);
        if (h.Claim is Side c && h.Progress > 0) Draw.Arc(g, h.X, h.Y, r + 10 / z, -Math.PI / 2, -Math.PI / 2 + h.Progress * Math.Tau, 64, Palette.Of(World, c), 5 / z);
        if (h.Contested) Draw.Ring(g, h.X, h.Y, r - 8 / z, Palette.Danger with { A = 0.4f + 0.5f * pulse }, 3 / z, z);
        var race = Worlds.RaceOf(World, h.Claim ?? Opts.Player);
        var ships = Happenings.Ships(h.Value);
        var count = ships.Values.Sum();
        var i = 0;
        foreach (var (cls, n) in ships)
        {
            for (var k = 0; k < n; k++, i++)
            {
                var a = i * Math.Tau / count;
                var reach = count == 1 ? 0 : 170;
                var layer = Assets.ShipLook(race, cls).Layers[0];
                var scale = Ships.Defs[cls].Radius * 2 * layer.Size / Assets.OpaqueSize(layer.Key);
                Draw.Sprite(g, Assets.Frame(layer.Key), h.X + Math.Cos(a) * reach, h.Y + Math.Sin(a) * reach, a + Math.Sin(Now / 3000 + i) * 0.1 + Facing, scale, DerelictTint);
            }
        }
    }

    void MarkHappening(CanvasItem g, double sx, double sy)
    {
        if (World.Happening is not { } h || h.Kind is HappeningKind.None or HappeningKind.Flare) return;
        var pulse = (float)(0.5 + 0.5 * Math.Sin(Now / 250));
        var place = Happenings.Cargo(World) is { } cargo ? (cargo.X, cargo.Y) : (h.X, h.Y);
        var at = new Vector2((float)(place.X * sx), (float)(place.Y * sy));
        var color = h.Contested ? Palette.Danger : h.Claim is Side c ? Palette.Of(World, c) : Palette.Accent;
        if (h.Kind == HappeningKind.Cargo) g.DrawDashedLine(at, new Vector2((float)(h.GoalX * sx), (float)(h.GoalY * sy)), Palette.Accent with { A = 0.4f }, 1, 4);
        g.DrawArc(at, 6 + 3 * pulse, 0, Mathf.Tau, 24, color with { A = 0.5f + 0.5f * pulse }, 2);
        g.DrawCircle(at, 2.5f, color);
    }

    void ShowHappening(HappeningNews n)
    {
        var mine = n.Side is Side s && s == Opts.Player;
        var allied = !mine && n.Side is Side a && Worlds.Allies(World, a, Opts.Player);
        var who = n.Side is Side by ? Factions.Defs[Worlds.RaceOf(World, by)].Name : "";
        switch (n.Kind, n.Phase)
        {
            case (HappeningKind.Derelict, HappeningPhase.Announced):
                Alert($"Flotte à la dérive dans {Happenings.Warning:0} s : tiens la place pour la saisir", n.X, n.Y, true);
                break;
            case (HappeningKind.Derelict, HappeningPhase.Begun):
                Alert("Flotte à la dérive : elle est à qui tient la place", n.X, n.Y, true);
                break;
            case (HappeningKind.Derelict, HappeningPhase.Claimed):
                Hud.Toast(mine ? "Flotte à la dérive saisie : elle est à toi" : allied ? "Un allié a saisi la flotte à la dérive" : $"Les {who} ont saisi la flotte à la dérive");
                if (mine) Sfx.Play(Sound.Built);
                break;
            case (HappeningKind.Derelict, HappeningPhase.Lost):
                Hud.Toast("La flotte à la dérive s'est perdue dans le vide");
                break;
            case (HappeningKind.Cargo, HappeningPhase.Announced):
                Alert($"Cargo des Errants dans {Happenings.Warning:0} s : {n.Value} crédits à qui l'abat", n.X, n.Y, true);
                break;
            case (HappeningKind.Cargo, HappeningPhase.Begun):
                Alert("Le cargo des Errants traverse la carte", n.X, n.Y, true);
                break;
            case (HappeningKind.Cargo, HappeningPhase.Claimed):
                Hud.Toast(mine ? $"Cargo abattu : +{n.Value} crédits" : allied ? "Un allié a abattu le cargo" : $"Les {who} ont abattu le cargo");
                if (mine) Sfx.Play(Sound.Built);
                break;
            case (HappeningKind.Cargo, HappeningPhase.Lost):
                Hud.Toast("Le cargo des Errants s'est échappé");
                break;
            case (HappeningKind.Flare, HappeningPhase.Announced):
                Hud.Toast($"Éruption stellaire dans {Happenings.Warning:0} s : tous les boucliers vont tomber");
                Sfx.Play(Sound.Alert);
                break;
            case (HappeningKind.Flare, HappeningPhase.Begun):
                Hud.Toast($"Éruption stellaire : plus aucun bouclier pendant {Happenings.FlareTime:0} s");
                Sfx.Play(Sound.Horn);
                break;
            case (HappeningKind.Flare, HappeningPhase.Over):
                Hud.Toast("L'éruption est passée : les boucliers se rechargent");
                break;
        }
    }
}
