// How the frames follow the screen's refreshes (Settings.Sync), and how many a second that leaves.
// Game/scripts/Core/Display.cs applies it; Game/scripts/Ui/Options.cs offers it.
namespace SandboxShip.Sim;

/// <summary>
/// Off: shown as they come, torn at times. On: one a refresh. Adaptive: the same, but a late frame
/// is shown at once, torn, rather than a refresh later. Fast: the newest at each refresh, those in
/// between never shown (NVIDIA's Fast Sync, AMD's Enhanced Sync). Variable: the screen waits for the
/// game (G-SYNC, FreeSync).
/// </summary>
public enum FrameSync { Off, On, Adaptive, Fast, Variable }

public static class FramePace
{
    /// <summary>The sync a settings file asks for: an older one only says whether there is one.</summary>
    public static FrameSync Read(bool vsync, FrameSync? sync) => sync is { } s && Enum.IsDefined(s) ? s : vsync ? FrameSync.On : FrameSync.Off;

    /// <summary>
    /// Frames a second at most, 0 for no cap: none where the screen sets the pace, the player's
    /// choice where nothing does.
    /// </summary>
    public static int Cap(FrameSync sync, int chosen, double refresh) => sync switch
    {
        FrameSync.On or FrameSync.Adaptive => 0,
        FrameSync.Variable => Under(refresh),
        _ => Math.Max(0, chosen),
    };

    /// <summary>
    /// Just under a screen's refresh rate, so that a frame is never early and never waits: the
    /// margin the engine's documentation gives (Engine.MaxFps), wider on fast screens. A rate the
    /// system does not know is taken for 60.
    /// </summary>
    static int Under(double refresh)
    {
        var hz = refresh > 0 ? refresh : 60;
        return Math.Max(30, (int)(hz - hz * hz / 3600));
    }
}
