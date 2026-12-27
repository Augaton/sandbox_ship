// --input="FRAME:ACTION;...": a run that plays what a player would do, through the same input as a player's (the pointer moves
// onto a button, then presses and releases it), to check a screen by using it. A click takes a frame after the pointer moved.
// FRAME counts from the first screen shown (Main.Started), like --frames, so a slow load shifts nothing. Actions: key:NAME,
// click:TEXT or X,Y, dclick:X,Y (a double click), rclick:TEXT or X,Y (right button), drag:X1,Y1>X2,Y2 (press, move over a few frames, release), move:X,Y (the pointer only,
// to show what hovering shows), snap:NAME.
using Godot;

namespace SandboxShip.Core;

public static class DevInput
{
    static readonly List<(ulong Frame, string Action)> steps = Dev.Input!.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Select(s => s.Split(':', 2)).Select(p => (ulong.Parse(p[0]), p[1])).OrderBy(p => p.Item1).ToList();
    static int next;
    static Vector2? pressing;
    /// <summary>The events of a drag, one a frame.</summary>
    static readonly Queue<InputEvent> queued = new();
    static ulong? shown;

    public static void Update(Main main)
    {
        if (!main.Started) return;
        var frame = Engine.GetProcessFrames() - (shown ??= Engine.GetProcessFrames());
        var viewport = main.GetViewport();
        if (queued.TryDequeue(out var queuedEvent)) Input.ParseInputEvent(queuedEvent);
        if (pressing is { } at)
        {
            pressing = null;
            foreach (var pressed in new[] { true, false })
                Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = pressed, Position = at, GlobalPosition = at, ButtonMask = pressed ? MouseButtonMask.Left : 0 });
        }
        while (next < steps.Count && steps[next].Frame <= frame)
        {
            var (_, action) = steps[next++];
            var (kind, arg) = action.Split(':', 2) is [var k, var a] ? (k, a) : (action, "");
            switch (kind)
            {
                case "key":
                    var alt = arg.StartsWith("Alt+", StringComparison.OrdinalIgnoreCase);
                    var key = Enum.Parse<Key>(alt ? arg[4..] : arg, true);
                    foreach (var pressed in new[] { true, false }) Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = pressed, AltPressed = alt });
                    break;
                case "drag" when arg.Split('>') is [var from, var to] && Point(from) is Vector2 start && Point(to) is Vector2 end:
                    queued.Enqueue(new InputEventMouseMotion { Position = start, GlobalPosition = start });
                    queued.Enqueue(Press(MouseButton.Left, start, true));
                    for (var i = 1; i <= 8; i++)
                    {
                        var step = start.Lerp(end, i / 8f);
                        queued.Enqueue(new InputEventMouseMotion { Position = step, GlobalPosition = step, ButtonMask = MouseButtonMask.Left });
                    }
                    queued.Enqueue(Press(MouseButton.Left, end, false));
                    break;
                case "move" when Point(arg) is Vector2 hover:
                    Input.ParseInputEvent(new InputEventMouseMotion { Position = hover, GlobalPosition = hover });
                    break;
                case "rclick" when Point(arg) is Vector2 target:
                    Input.ParseInputEvent(new InputEventMouseMotion { Position = target, GlobalPosition = target });
                    queued.Enqueue(Press(MouseButton.Right, target, true));
                    queued.Enqueue(Press(MouseButton.Right, target, false));
                    break;
                case "dclick" when Point(arg) is Vector2 twice:
                    Input.ParseInputEvent(new InputEventMouseMotion { Position = twice, GlobalPosition = twice });
                    queued.Enqueue(Press(MouseButton.Left, twice, true));
                    queued.Enqueue(Press(MouseButton.Left, twice, false));
                    var second = Press(MouseButton.Left, twice, true);
                    second.DoubleClick = true;
                    queued.Enqueue(second);
                    queued.Enqueue(Press(MouseButton.Left, twice, false));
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

    static Vector2? Point(string text) => text.Split(',') is [var x, var y] && float.TryParse(x, out var fx) && float.TryParse(y, out var fy) ? new Vector2(fx, fy) : null;

    static InputEventMouseButton Press(MouseButton button, Vector2 at, bool pressed) =>
        new() { ButtonIndex = button, Pressed = pressed, Position = at, GlobalPosition = at, ButtonMask = pressed ? (MouseButtonMask)(1 << ((int)button - 1)) : 0 };

    /// <summary>The middle of the first visible button whose text is `text` (in French, or as shown in English), or null.</summary>
    static Vector2? ButtonCenter(Node from, string text)
    {
        foreach (var c in from.GetChildren())
        {
            if (c is Button b && b.IsVisibleInTree() && (b.Text == text || Lang.T(b.Text) == text)) return b.GetGlobalRect().GetCenter();
            if (ButtonCenter(c, text) is { } inner) return inner;
        }
        return null;
    }
}
