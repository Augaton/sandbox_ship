using Godot;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Ui;

namespace SandboxShip.Battle;

public partial class BattleScreen
{
    void DrawMission(CanvasItem g)
    {
        if (World.Script?.Mark is not { } m) return;
        var z = Zoom;
        var pulse = Settings.Current.ReduceMotion ? 0.5f : (float)(0.5 + 0.5 * Math.Sin(Now / 400));
        Draw.Disc(g, m.X, m.Y, m.Radius, Palette.Accent with { A = 0.04f }, z);
        Draw.Ring(g, m.X, m.Y, m.Radius, Palette.Accent with { A = 0.45f + 0.35f * pulse }, 2 / z, z);
    }

    void MarkMission(CanvasItem g, double sx, double sy)
    {
        if (World.Script?.Mark is not { } m) return;
        var pulse = Settings.Current.ReduceMotion ? 0.5f : (float)(0.5 + 0.5 * Math.Sin(Now / 300));
        g.DrawArc(new Vector2((float)(m.X * sx), (float)(m.Y * sy)), 5 + 2 * pulse, 0, Mathf.Tau, 24, Palette.Accent, 2);
    }
}
