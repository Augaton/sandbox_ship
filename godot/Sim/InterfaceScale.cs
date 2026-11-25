// The interface's scale (not in the web version): the one the player chose in the options, else one
// that follows the window's size, so that a 1080p or 1440p screen does not show menus made for
// 1280×800 in a corner. Game/scripts/Core/Display.cs applies it; Game/scripts/Core/Settings.cs keeps
// the choice.
namespace SandboxShip.Sim;

public static class InterfaceScale
{
    /// <summary>The scales the options offer: the interface, and the battle and the galaxy with it.</summary>
    public static IReadOnlyList<double> Offered { get; } = [0.75, 0.9, 1, 1.1, 1.25, 1.5];

    /// <summary>The window the interface is laid out for, at 100 %.</summary>
    public const int Width = 1280, Height = 800;

    /// <summary>
    /// The scale a window of this size calls for while the player has chosen none: the largest
    /// offered that leaves the interface its 1280×800, never under 100 %. On a screen 1920 wide or
    /// more: 100 % up to 800 pixels high, 110 % at 900, 125 % at 1080, 150 % from 1200 on.
    /// </summary>
    public static double Auto(int width, int height)
    {
        var room = Math.Min(width / (double)Width, height / (double)Height);
        var best = 1.0;
        foreach (var s in Offered)
        {
            if (s > best && s <= room + 1e-9) best = s;
        }
        return best;
    }

    /// <summary>
    /// The scale a settings file holds, brought within those offered, and whether the player chose
    /// it. A file written before the automatic scale has no `chosen`: a scale other than 100 % was
    /// chosen there; 100 %, the default, was written whether the player touched it or not, and now
    /// follows the window, as for a player who never did.
    /// </summary>
    public static (double Scale, bool Chosen) Read(double scale, bool chosen)
    {
        if (!double.IsFinite(scale)) return (1, false);
        var sane = Math.Clamp(scale, Offered[0], Offered[^1]);
        return (sane, chosen || Math.Abs(sane - 1) > 1e-9);
    }
}
