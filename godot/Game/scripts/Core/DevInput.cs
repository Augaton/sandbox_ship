// --input="FRAME:ACTION;...": a run that plays what a player would do, through the same input as a player's (the pointer moves
// onto a button, then presses and releases it), to check a screen by using it. A click takes a frame after the pointer moved.
using Godot;

namespace SandboxShip.Core;

public static class DevInput
{
    static readonly List<(ulong Frame, string Action)> steps = Dev.Input!.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Select(s => s.Split(':', 2)).Select(p => (ulong.Parse(p[0]), p[1])).OrderBy(p => p.Item1).ToList();
    static int next;
    static Vector2? pressing;

    public static void Update(Main main)
    {
        var viewport = main.GetViewport();
        if (pressing is { } at)
        {
            pressing = null;
            foreach (var pressed in new[] { true, false })
                Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = pressed, Position = at, GlobalPosition = at, ButtonMask = pressed ? MouseButtonMask.Left : 0 });
        }
        while (next < steps.Count && steps[next].Frame <= Engine.GetProcessFrames())
        {
            var (_, action) = steps[next++];
            var (kind, arg) = action.Split(':', 2) is [var k, var a] ? (k, a) : (action, "");
            switch (kind)
            {
                case "key":
                    var key = Enum.Parse<Key>(arg, true);
                    foreach (var pressed in new[] { true, false }) Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = pressed });
                    break;
                case "click":
                    var point = arg.Split(',') is [var x, var y] && float.TryParse(x, out var fx) && float.TryParse(y, out var fy) ? new Vector2(fx, fy) : ButtonCenter(viewport, arg);
                    if (point is not Vector2 where)
                    {
                        GD.PrintErr($"--input : aucun bouton « {arg} »");
                        break;
                    }
                    Input.ParseInputEvent(new InputEventMouseMotion { Position = where, GlobalPosition = where });
                    pressing = where;
                    break;
                case "snap":
                    main.Snap(arg, 3);
                    break;
            }
        }
    }

    /// <summary>The middle of the first visible button whose text is `text`, or null.</summary>
    static Vector2? ButtonCenter(Node from, string text)
    {
        foreach (var c in from.GetChildren())
        {
            if (c is Button b && b.IsVisibleInTree() && b.Text == text) return b.GetGlobalRect().GetCenter();
            if (ButtonCenter(c, text) is { } inner) return inner;
        }
        return null;
    }
}
