// The display settings at work: the window's mode and size, the scale of what is drawn, how the
// frames follow the screen and their cap, applied at the start and whenever an option changes.
using Godot;
using SandboxShip.Sim;

namespace SandboxShip.Core;

/// <summary>A framed window, the whole screen to itself, or a borderless window covering the screen.</summary>
public enum DisplayMode { Windowed, Fullscreen, Borderless }

public static class Display
{
    /// <summary>The frame caps offered; 0 for none.</summary>
    public static readonly int[] FpsLimits = [30, 60, 75, 120, 144, 165, 240, 0];
    /// <summary>The scales offered for what is drawn: the interface, and the view with it.</summary>
    public static IReadOnlyList<double> Scales => Sim.InterfaceScale.Offered;
    /// <summary>The framed window's sizes offered, those that fit on the screen.</summary>
    static readonly Vector2I[] AllSizes = [new(1280, 720), new(1280, 800), new(1440, 900), new(1600, 900), new(1920, 1080), new(2560, 1440)];

    /// <summary>Frames a second while another window has the focus, at most: the game plays on, the machine is busy elsewhere.</summary>
    const int UnfocusedFps = 30;

    static bool focused = true;

    /// <summary>Whether the settings apply: not to a server without a window, nor to a capture, which keeps the default view.</summary>
    static bool Live => !Dev.Service && Dev.Shot is null;

    public static IReadOnlyList<Vector2I> Sizes()
    {
        var screen = DisplayServer.ScreenGetUsableRect(DisplayServer.WindowGetCurrentScreen()).Size;
        var fit = AllSizes.Where(s => s.X <= screen.X && s.Y <= screen.Y).ToList();
        return fit.Count > 0 ? fit : [AllSizes[0]];
    }

    /// <summary>Everything, as the game starts.</summary>
    public static void Apply()
    {
        Window();
        Scale();
        // The automatic scale follows the window: framed or over the whole screen, resized.
        Root.SizeChanged += Scale;
        Sync();
    }

    static Window Root => ((SceneTree)Engine.GetMainLoop()).Root;

    /// <summary>The window's mode, and its size when framed, centered on its screen.</summary>
    public static void Window()
    {
        if (!Live) return;
        var s = Settings.Current;
        var mode = s.Display switch
        {
            DisplayMode.Fullscreen => DisplayServer.WindowMode.ExclusiveFullscreen,
            DisplayMode.Borderless => DisplayServer.WindowMode.Fullscreen,
            _ => DisplayServer.WindowMode.Windowed,
        };
        if (DisplayServer.WindowGetMode() != mode) DisplayServer.WindowSetMode(mode);
        if (mode != DisplayServer.WindowMode.Windowed) return;
        var size = new Vector2I(s.WindowWidth, s.WindowHeight);
        if (DisplayServer.WindowGetSize() == size) return;
        DisplayServer.WindowSetSize(size);
        var screen = DisplayServer.ScreenGetUsableRect(DisplayServer.WindowGetCurrentScreen());
        DisplayServer.WindowSetPosition(screen.Position + (screen.Size - size) / 2);
    }

    /// <summary>
    /// The scale of everything drawn in the window: the interface, and the battle and the galaxy
    /// with it (the wheel zooms them back out). The one the player chose, else the one the window's
    /// size calls for (AutoScale). A capture keeps 100 %, unless --ui-scale asks for the player's.
    /// </summary>
    public static void Scale()
    {
        if (Dev.Service || Dev.Shot is not null && !Dev.UiScale) return;
        var s = Settings.Current;
        Root.ContentScaleFactor = (float)Math.Clamp(s.UiScaleChosen ? s.UiScale : AutoScale(), 0.5, 2);
    }

    /// <summary>The scale the window's size calls for while the player has chosen none (Sim.InterfaceScale.Auto).</summary>
    public static double AutoScale() => Sim.InterfaceScale.Auto(Root.Size.X, Root.Size.Y);

    static DisplayServer.VSyncMode Mode => Settings.Current.Sync switch
    {
        FrameSync.Off => DisplayServer.VSyncMode.Disabled,
        FrameSync.Adaptive => DisplayServer.VSyncMode.Adaptive,
        FrameSync.Fast => DisplayServer.VSyncMode.Mailbox,
        // A variable screen too: the cap keeps the frames under its rate, the sync catches one that is early.
        _ => DisplayServer.VSyncMode.Enabled,
    };

    /// <summary>How the frames follow the screen, and the cap that goes with it.</summary>
    public static void Sync()
    {
        if (!Live) return;
        DisplayServer.WindowSetVsyncMode(Mode);
        Fps();
    }

    /// <summary>
    /// Whether the graphics card holds the sync asked for. One it does not have, the engine turns
    /// into the plain vertical sync at the next frame drawn.
    /// </summary>
    public static bool SyncHeld => !Live || DisplayServer.WindowGetVsyncMode() == Mode;

    /// <summary>The frame cap of the sync chosen, on the screen the window is on (FramePace.Cap).</summary>
    public static int Cap() => FramePace.Cap(Settings.Current.Sync ?? FrameSync.On, Settings.Current.MaxFps, DisplayServer.ScreenGetRefreshRate(DisplayServer.WindowGetCurrentScreen()));

    /// <summary>The frame cap; behind other windows, the lower of it and UnfocusedFps.</summary>
    public static void Fps()
    {
        if (!Live) return;
        var cap = Cap();
        Engine.MaxFps = focused ? cap : cap == 0 ? UnfocusedFps : Math.Min(cap, UnfocusedFps);
    }

    /// <summary>The window took or lost the focus.</summary>
    public static void Focus(bool on)
    {
        focused = on;
        Fps();
    }
}
