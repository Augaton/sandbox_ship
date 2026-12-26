// What the battle modes show on the battlefield and the minimap (not in the web version): the
// beacons of zone control, a ring in their holder's color and their capture as an arc; a
// skirmish's free port, a station of the Errants' under the same ring; the
// flagships of regicide, crowned; and the toasts and alerts of each mode's events.
using Godot;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;
using SandboxShip.Ui;

namespace SandboxShip.Battle;

public partial class BattleScreen
{
    /// <summary>The beacons, above the fog: who holds them is no secret.</summary>
    DrawCanvas? modeMarks;

    void BuildModeView()
    {
        if (FreePorts.Of(World) is { } port) BuildPort(port);
        if (World.Mode.Beacons.Count > 0) modeMarks = Layer(Depth.Fog + 1, "modes", DrawBeacons);
        else if (World.Mode.Kind == BattleMode.Convoy) modeMarks = Layer(Depth.Fog + 1, "modes", DrawConvoy);
    }

    /// <summary>The free port's station: the Errants' own at level 3, at the size of any other, under the fog and the ships. It never changes, so it is drawn once.</summary>
    void BuildPort(Beacon port)
    {
        if (Assets.StationLook(Faction.Errant, 3) is not { } look) return;
        var root = new Node2D { ZIndex = Depth.Z(Depth.Structure), Position = new Vector2((float)port.X, (float)port.Y) };
        foreach (var l in look.Layers)
        {
            var s = (Node2D)Sprite(l.Key, Station.Radius * 2 * l.Size / Assets.OpaqueSize(l.Key), null);
            s.Position = new Vector2((float)(l.X * Station.Radius), (float)(l.Y * Station.Radius));
            root.AddChild(s);
        }
        viewsRoot.AddChild(root);
    }

    /// <summary>
    /// The convoy, above the fog: its goal, a ring and a disc; around the transport, the reach
    /// where ships escort or halt it, in its camp's color, red while held.
    /// </summary>
    void DrawConvoy(CanvasItem g)
    {
        var m = World.Mode;
        var z = Zoom;
        Draw.Disc(g, m.GoalX, m.GoalY, Convoys.Arrive, Palette.Accent with { A = 0.06f }, z);
        Draw.Ring(g, m.GoalX, m.GoalY, Convoys.Arrive, Palette.Accent with { A = 0.9f }, 3 / z, z);
        if (Convoys.Transport(World) is not { } t) return;
        var color = m.Run == ConvoyRun.Contested ? Palette.Danger : Palette.Of(World, t.Side);
        Draw.Ring(g, t.X, t.Y, Convoys.Radius, color with { A = 0.4f }, 2 / z, z);
    }

    /// <summary>A beacon: a disc and ring in its holder's color, its capture as an arc in the taker's, a red pulse while contested, its letter; the free port has its station in the middle, its name under it.</summary>
    void DrawBeacons(CanvasItem g)
    {
        var z = Zoom;
        var pulse = 0.5 + 0.5 * Math.Sin(Now / 200);
        var r = ZoneControl.Radius;
        var port = FreePorts.Of(World) is not null;
        for (var i = 0; i < World.Mode.Beacons.Count; i++)
        {
            var b = World.Mode.Beacons[i];
            var color = b.Holder is Side h ? Palette.Of(World, h) : Palette.Muted;
            Draw.Disc(g, b.X, b.Y, r, color with { A = b.Holder is null ? 0.03f : 0.06f }, z);
            Draw.Ring(g, b.X, b.Y, r, color with { A = 0.8f }, 2 / z, z);
            if (!port) Draw.Ring(g, b.X, b.Y, 30, color with { A = 0.9f }, 3 / z, z);
            if (b.Claim is Side c && b.Progress < 1)
            {
                Draw.Ring(g, b.X, b.Y, r + 10 / z, Palette.Line with { A = 0.8f }, 5 / z, z);
                Draw.Arc(g, b.X, b.Y, r + 10 / z, -Math.PI / 2, -Math.PI / 2 + b.Progress * Math.Tau, 64, Palette.Of(World, c), 5 / z);
            }
            if (b.Contested) Draw.Ring(g, b.X, b.Y, r - 8 / z, Palette.Danger with { A = (float)(0.4 + 0.5 * pulse) }, 3 / z, z);
            if (port) Draw.Text(g, UiTheme.Mono, Lang.T("Port franc"), b.X, b.Y + FreePorts.Radius + 22 / z, 16, Palette.Text, z, Palette.Bg);
            else Draw.Text(g, UiTheme.Mono, Hud.BeaconName(i), b.X, b.Y + 9 / z, 22, Palette.Text, z, Palette.Bg);
        }
    }

    /// <summary>On the minimap: the beacons and their capture; the flagships, which everyone knows the place of, pulsing.</summary>
    public void DrawModeMarks(CanvasItem g, double sx, double sy)
    {
        var m = World.Mode;
        foreach (var b in m.Beacons)
        {
            var at = new Vector2((float)(b.X * sx), (float)(b.Y * sy));
            var color = b.Holder is Side h ? Palette.Of(World, h) : Palette.Muted;
            g.DrawArc(at, 6, 0, Mathf.Tau, 24, color, 2);
            if (b.Claim is Side c && b.Progress < 1) g.DrawArc(at, 9, -Mathf.Pi / 2, -Mathf.Pi / 2 + (float)b.Progress * Mathf.Tau, 24, Palette.Of(World, c), 2);
            if (b.Contested) g.DrawArc(at, 9, 0, Mathf.Tau, 24, Palette.Danger, 1);
        }
        var pulse = (float)(0.5 + 0.5 * Math.Sin(Now / 300));
        foreach (var (side, id) in m.Flagships)
        {
            if (World.Entities.Get(id) is not { } e) continue;
            var at = new Vector2((float)(e.X * sx), (float)(e.Y * sy));
            g.DrawArc(at, 5 + 2 * pulse, 0, Mathf.Tau, 24, Palette.Of(World, side, 0.5f + 0.4f * pulse), 2);
            g.DrawCircle(at, 2.5f, Palette.Of(World, side));
        }
        // The hunt's colossus, which everyone knows the place of, pulsing in red.
        if (m.Kind == BattleMode.ColossusHunt && ColossusHunt.Colossus(World) is { } boss)
        {
            var at = new Vector2((float)(boss.X * sx), (float)(boss.Y * sy));
            g.DrawArc(at, 7 + 3 * pulse, 0, Mathf.Tau, 24, Palette.Danger with { A = 0.5f + 0.4f * pulse }, 2);
        }
        // The convoy's goal, and its transport, which everyone knows the place of, on its way there.
        if (m.Kind == BattleMode.Convoy)
        {
            var goal = new Vector2((float)(m.GoalX * sx), (float)(m.GoalY * sy));
            g.DrawArc(goal, 6, 0, Mathf.Tau, 24, Palette.Accent, 2);
            if (Convoys.Transport(World) is { } t)
            {
                var at = new Vector2((float)(t.X * sx), (float)(t.Y * sy));
                g.DrawLine(at, goal, Palette.Accent with { A = 0.4f }, 1);
                g.DrawArc(at, 5 + 2 * pulse, 0, Mathf.Tau, 24, Palette.Of(World, t.Side, 0.5f + 0.4f * pulse), 2);
            }
        }
    }

    /// <summary>Toasts and alerts for the events of the battle mode; a lost flagship may be the player's defeat.</summary>
    void ShowModeEvent(SimEvent ev)
    {
        var w = World;
        string Race(Side s) => Factions.Defs[Worlds.RaceOf(w, s)].Name;
        switch (ev)
        {
            case WaveIncoming wi:
                Alert(Hud.WaveNews(wi.Wave), wi.X, wi.Y, true);
                if (wi.Boss is not null) Sfx.Play(Sound.Horn);
                // A level more of elite Errants is worth a word of its own.
                if (Survival.Elite(wi.Wave) > Survival.Elite(wi.Wave - 1))
                    Hud.Toast($"Errants d'élite, niveau {Survival.Elite(wi.Wave)} : plus solides, et leurs armes frappent plus fort");
                break;
            case WaveCleared wc:
                Hud.WaveBeaten(wc);
                break;
            case BeaconTaken pt when FreePorts.Of(w) is not null:
                Hud.Toast(pt.Side == Opts.Player ? "Port franc pris : tes mercenaires coûtent moitié moins"
                    : Worlds.Allies(w, pt.Side, Opts.Player) ? "Port franc pris par un allié : tes mercenaires coûtent moitié moins"
                    : $"Les {Race(pt.Side)} ont pris le Port franc : leurs mercenaires leur coûtent moitié moins");
                if (pt.Side == Opts.Player) Sfx.Play(Sound.Built);
                break;
            case BeaconLost pl when FreePorts.Of(w) is not null:
                Hud.Toast(Worlds.Allies(w, pl.Side, Opts.Player) ? "Port franc perdu : tes mercenaires reprennent leur prix fort" : $"Port franc repris aux {Race(pl.Side)}");
                break;
            case BeaconTaken bt:
                var taken = Hud.BeaconName(bt.Beacon);
                Hud.Toast(bt.Side == Opts.Player ? $"Balise {taken} prise" : Worlds.Allies(w, bt.Side, Opts.Player) ? $"Balise {taken} prise par un allié" : $"Les {Race(bt.Side)} ont pris la balise {taken}");
                if (bt.Side == Opts.Player) Sfx.Play(Sound.Built);
                break;
            case BeaconLost bl:
                var lost = Hud.BeaconName(bl.Beacon);
                Hud.Toast(Worlds.Allies(w, bl.Side, Opts.Player) ? $"Balise {lost} perdue" : $"Balise {lost} reprise aux {Race(bl.Side)}");
                break;
            case FlagshipLost fl:
                Hud.Toast(fl.Side == Opts.Player ? "Ton vaisseau amiral est détruit"
                    : Worlds.Allies(w, fl.Side, Opts.Player) ? "Le vaisseau amiral d'un allié est détruit : sa flotte s'autodétruit"
                    : $"Vaisseau amiral des {Race(fl.Side)} abattu : leur flotte s'autodétruit");
                Sfx.Play(Sound.Horn);
                if (!defeated && w.Winner is null && Opts.Campaign is null && Replay is null && (GaveUp || Modes.Out(w, Opts.Player)))
                {
                    defeated = true;
                    Hud.ShowEnd(false);
                }
                break;
            case ClockWarning cw when World.Mode.Kind == BattleMode.Regicide:
                Hud.Toast(cw.Left > 0
                    ? $"Mort subite dans {cw.Left / 60:0} min : les vaisseaux amiraux perdront les trois quarts de leurs boucliers et ne se répareront plus"
                    : "Mort subite : les vaisseaux amiraux n'ont plus qu'un quart de leurs boucliers et ne se réparent plus");
                Sfx.Play(cw.Left > 0 ? Sound.Alert : Sound.Horn);
                break;
            case ClockWarning cw when World.Mode.Kind == BattleMode.Convoy:
                Hud.Toast($"Convoi : plus que {cw.Left / 60:0} min");
                Sfx.Play(Sound.Alert);
                break;
            case ClockWarning cw:
                Hud.Toast($"Assaut : plus que {cw.Left / 60:0} min");
                Sfx.Play(Sound.Alert);
                break;
        }
    }
}
