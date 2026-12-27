using Godot;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;
using SandboxShip.Ui;

namespace SandboxShip.Battle;

public partial class BattleScreen
{
    static readonly Color FlareTint = new(1f, 0.55f, 0.2f), DerelictTint = new(0.3f, 0.34f, 0.42f), ShortTint = new(1f, 0.85f, 0.5f);

    void DrawHappening(DrawCanvas g)
    {
        if (World.Happening is not { } h || h.Kind == HappeningKind.None) return;
        var z = Zoom;
        var pulse = (float)(0.5 + 0.5 * Math.Sin(Now / 250));
        switch (h.Kind)
        {
            case HappeningKind.Derelict:
                DrawDerelict(g, h, z);
                break;
            case HappeningKind.Cargo:
                DrawCargoSign(g, h, z);
                break;
            case HappeningKind.Flare when h.Begun:
                Draw.Rect(g, 0, 0, World.Width, World.Height, FlareTint with { A = 0.05f + 0.03f * pulse });
                break;
        }
    }

    void DrawCargoSign(DrawCanvas g, HappeningState h, double z)
    {
        if (h.Begun)
        {
            if (Happenings.Cargo(World) is { } cargo) Beacon(g, cargo.X, cargo.Y - cargo.Radius - 26 / z, Palette.Accent, Blink(0), z);
            return;
        }
        var heading = Math.Atan2(h.GoalY - h.Y, h.GoalX - h.X);
        var (c, s) = (Math.Cos(heading), Math.Sin(heading));
        for (var i = 0; i < 4; i++)
        {
            var light = (float)Math.Pow(0.5 + 0.5 * Math.Cos(Now / 260 - i * 0.9), 3);
            var (x, y) = (h.X + c * i * 46, h.Y + s * i * 46);
            var color = Palette.Accent with { A = 0.15f + 0.75f * light };
            Draw.Stroke(g, x - c * 14 - s * 18, y - s * 14 + c * 18, x, y, color, 4);
            Draw.Stroke(g, x - c * 14 + s * 18, y - s * 14 - c * 18, x, y, color, 4);
        }
    }

    static float Blink(double phase) => (float)Math.Pow(Math.Max(0, Math.Sin(Now / 420 + phase)), 6);

    static void Beacon(DrawCanvas g, double x, double y, Color color, float light, double z)
    {
        Draw.Glow(g, x, y, 46, color with { A = 0.6f * light }, z);
        Draw.Glow(g, x, y, 13, color.Lerp(Colors.White, 0.5f * light) with { A = 0.35f + 0.65f * light }, z);
    }

    void DrawDerelict(DrawCanvas g, HappeningState h, double z)
    {
        var claimed = h.Claim is not null;
        var color = h.Claim is Side by ? Palette.Of(World, by) : Palette.Accent;
        var shown = h.Begun ? 1f : (float)Math.Clamp(1 - (h.Until - World.Time) / Happenings.Warning, 0.15, 1);
        var berths = Happenings.Berths(h);
        DrawDebris(g, h, shown);
        if (claimed && h.Begun) DrawTows(g, h, berths, color);
        var race = Worlds.RaceOf(World, h.Claim ?? Opts.Player);
        for (var i = 0; i < berths.Count; i++)
        {
            var (cls, x, y, angle) = berths[i];
            var woken = (float)Math.Clamp(h.Progress * berths.Count - i, 0, 1);
            var layer = Assets.ShipLook(race, cls).Layers[0];
            var radius = Ships.Defs[cls].Radius;
            var scale = radius * 2 * layer.Size / Assets.OpaqueSize(layer.Key);
            var drift = (1 - woken) * Math.Sin(Now / 3000 + i * 1.7);
            var (px, py) = (x + drift * 6, y + (1 - woken) * Math.Cos(Now / 3700 + i) * 6);
            if (woken > 0) Draw.Glow(g, px, py, radius * 2.8, color with { A = 0.6f * woken }, z);
            var tint = DerelictTint.Lerp(Colors.White, woken);
            Draw.Sprite(g, Assets.Frame(layer.Key), px, py, angle + drift * 0.12 + Facing, scale, tint with { A = shown });
            if (woken >= 1) continue;
            var (ox, oy) = (Math.Cos(angle) * radius * 0.45, Math.Sin(angle) * radius * 0.45);
            Beacon(g, px + ox, py + oy, Palette.Danger, Blink(i * 1.3) * shown, z);
            var spark = Now / 90 + i * 37;
            if (Math.Sin(spark * 0.13) > 0.8) Draw.Bit(g, px - ox + Math.Sin(spark) * 8, py - oy + Math.Cos(spark * 1.7) * 8, 5, ShortTint);
        }
        DrawBuoys(g, h, color, z);
    }

    static void DrawDebris(DrawCanvas g, HappeningState h, float shown)
    {
        for (var i = 0; i < 48; i++)
        {
            double Pick(int k) => Math.Abs(Math.Sin(h.X * 0.37 + h.Y * 0.11 + i * 12.9898 + k * 78.233) * 43758.5453) % 1;
            var a = Pick(0) * Math.Tau + Now / 90000;
            var reach = 40 + Math.Sqrt(Pick(1)) * (Happenings.Radius - 50);
            var size = 4 + Math.Pow(Pick(2), 3) * 22;
            var spin = Pick(3) * Math.Tau + Now / 2400 * (Pick(4) - 0.5);
            var at = new Vector2((float)(h.X + Math.Cos(a) * reach), (float)(h.Y + Math.Sin(a) * reach));
            var u = Vector2.FromAngle((float)spin) * (float)size;
            var v = u.Orthogonal() * (float)(0.35 + 0.4 * Pick(5));
            var lit = (float)(0.28 + 0.3 * Pick(6) + 0.12 * Math.Sin(spin * 2));
            var metal = new Color(lit, lit * 1.04f, lit * 1.12f, 0.95f * shown);
            Draw.Triangle(g, at - u, at + u * 0.8f + v, at + v * 0.3f - u * 0.2f - v, metal);
            Draw.Triangle(g, at - u, at + u * 0.8f + v, at - u * 0.3f + v, metal.Darkened(0.45f));
        }
    }

    void DrawTows(DrawCanvas g, HappeningState h, List<(ShipClass Cls, double X, double Y, double Angle)> berths, Color color)
    {
        var left = 8;
        foreach (var e in World.Entities)
        {
            if (e.Kind != EntityKind.Ship || e.Launched || e.Pod || h.Claim is not Side by || !Worlds.Allies(World, e.Side, by) || !CanSee(e)) continue;
            if (Worlds.Hypot(e.X - h.X, e.Y - h.Y) > Happenings.Radius) continue;
            var to = berths[Math.Min(berths.Count - 1, (int)(h.Progress * berths.Count))];
            var flicker = (float)(0.3 + 0.12 * Math.Sin(Now / 70 + e.Id));
            Draw.Band(g, e.X, e.Y, to.X, to.Y, color with { A = flicker * 0.5f }, 9, color with { A = flicker });
            if (--left == 0) return;
        }
    }

    static void DrawBuoys(DrawCanvas g, HappeningState h, Color color, double z)
    {
        const int count = 12;
        for (var i = 0; i < count; i++)
        {
            var a = i * Math.Tau / count - Math.PI / 2;
            var (x, y) = (h.X + Math.Cos(a) * Happenings.Radius, h.Y + Math.Sin(a) * Happenings.Radius);
            var lit = h.Contested ? (float)(0.5 + 0.5 * Math.Sin(Now / 110)) : h.Progress * count > i ? 1f : 0.6f * Blink(-i * 0.5);
            Beacon(g, x, y, h.Contested ? Palette.Danger : color, lit, z);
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
