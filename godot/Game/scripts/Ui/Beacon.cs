using Godot;
using SandboxShip.Core;

namespace SandboxShip.Ui;

public partial class Beacon : Control
{
    Rect2? target;

    public Beacon()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
    }

    public static Rect2? Around(Control? c) => c is not null && IsInstanceValid(c) && c.IsVisibleInTree() ? c.GetGlobalRect() : null;

    public void Show(Rect2? next)
    {
        Visible = next is not null;
        if (next is null) return;
        if (next != target)
        {
            target = next;
            QueueRedraw();
        }
        Modulate = Settings.Current.ReduceMotion ? Colors.White : new Color(1, 1, 1, 0.78f + 0.22f * MathF.Sin(Time.GetTicksMsec() / 260f));
    }

    public override void _Draw()
    {
        if (target is not { } r) return;
        r = r.Grow(5);
        DrawRect(r, Palette.Accent with { A = 0.35f }, false, 5);
        DrawRect(r, Palette.Accent, false, 2);
    }
}
