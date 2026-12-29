// Player preferences, kept in user://settings.json between sessions. Port of src/ui/settings.ts.
using System.Text.Json;
using SandboxShip.Sim;

namespace SandboxShip.Core;

/// <summary>The sides' colors on screen: the ones chosen, or one per side that color-blind eyes tell apart.</summary>
public enum SideColors { Standard, Adapted }

/// <summary>Ships' turrets in the battle view: always drawn, or left out while the screen is crowded with ships (Crowd).</summary>
public enum TurretsShown { Always, NotInCrowds }

/// <summary>
/// How the fog of war is drawn: a fine mask, or a coarser one redrawn less often. Only its picture
/// changes: what the player's side does not see stays hidden either way.
/// </summary>
public enum FogQuality { Fine, Light }

public enum ShipStyle { Military, Classic }

public enum RenderSize { Native, Performance, Balanced, Quality, Super, Auto }

/// <summary>How much smoke, fire, debris and wakes a battle shows at once, and how long it stays (Fumes, BattleScreen.Burn).</summary>
public enum EffectsAmount { Light, Normal, Rich }

public sealed class Settings
{
    /// <summary>Pan the battle view when the pointer touches a screen edge.</summary>
    public bool EdgePan { get; set; } = true;
    /// <summary>Show the galaxy's mini-map on the campaign map while the view is zoomed in.</summary>
    public bool MiniMap { get; set; } = true;
    /// <summary>Show hull and shield bars on everything, not only on damaged or selected units.</summary>
    public bool AlwaysBars { get; set; }
    /// <summary>
    /// Ships' turrets: always drawn, or left out in the big battles, when the screen is crowded with
    /// ships. Always by default: at the usual zoom, hulls without them show their bare sockets.
    /// </summary>
    public TurretsShown Turrets { get; set; } = TurretsShown.Always;
    /// <summary>The fog of war's picture: fine, or lighter for the graphics chip.</summary>
    public FogQuality Fog { get; set; } = FogQuality.Fine;
    /// <summary>Smoke, fire, debris and wakes: fewer for a modest machine, more for a strong one.</summary>
    public EffectsAmount Effects { get; set; } = EffectsAmount.Normal;
    /// <summary>
    /// Hulls, parts and buildings, the planet, the smoke and the fire drawn smooth rather than in pixels
    /// (Sim/Refine.cs, Globe.cs and FxFrames.cs; Plating, PlanetView, Fumes). What the game draws as it
    /// loads follows what this was then: a change is complete only after a new start.
    /// </summary>
    public bool SmoothHulls { get; set; } = true;
    public ShipStyle Ships { get; set; } = ShipStyle.Military;
    public bool Lights { get; set; } = true;
    public RenderSize Render { get; set; } = RenderSize.Native;
    public bool Bloom { get; set; } = true;
    public bool Sharpen { get; set; } = true;
    /// <summary>The player's ships use their abilities by themselves when it is worth it.</summary>
    public bool AutoAbilities { get; set; } = true;
    public ulong ManualAbilities { get; set; }
    public bool SelectionDetails { get; set; }
    /// <summary>In the campaign, a battle the player is almost sure to win resolves on its own, without asking.</summary>
    public bool AutoResolveWon { get; set; } = true;
    /// <summary>Sound effects volume, 0 to 1.</summary>
    public double Volume { get; set; } = 0.5;
    /// <summary>Music volume, 0 to 1.</summary>
    public double MusicVolume { get; set; } = 0.5;
    public bool Muted { get; set; }
    /// <summary>The name other players see, in a game over the network; at first, the system's user name.</summary>
    public string PlayerName { get; set; } = UserName();
    /// <summary>The last host joined by address, as "address:port".</summary>
    public string JoinAddress { get; set; } = $"127.0.0.1:{Sim.Net.Protocol.DefaultPort}";
    /// <summary>The online server, "address:port", typed by the player (empty: local network only): the games it lists, and the relay of those hosted online.</summary>
    public string MasterAddress { get; set; } = "";
    /// <summary>The window: framed, the whole screen, or borderless over the screen (Display).</summary>
    public DisplayMode Display { get; set; } = DisplayMode.Windowed;
    /// <summary>The framed window's size, in pixels.</summary>
    public int WindowWidth { get; set; } = 1280;
    public int WindowHeight { get; set; } = 800;
    /// <summary>The scale of what is drawn, 1 as made: the interface, and the view with it. Only once chosen (UiScaleChosen).</summary>
    public double UiScale { get; set; } = 1;
    /// <summary>Whether the player chose UiScale in the options; until then, the scale follows the window's size (Display).</summary>
    public bool UiScaleChosen { get; set; }
    /// <summary>What an older file said of the vertical sync; Sync goes by it when it has none (FramePace.Read).</summary>
    public bool VSync { get; set; } = true;
    /// <summary>How the frames follow the screen; never null once loaded.</summary>
    public FrameSync? Sync { get; set; }
    /// <summary>Frames a second at most where the screen does not set the pace (FramePace.Cap); 0 for no cap.</summary>
    public int MaxFps { get; set; } = 60;
    /// <summary>Calmer motion: no growing cards at the start, no sliding menus, no shaking view.</summary>
    public bool ReduceMotion { get; set; }
    /// <summary>"fr" or "en"; empty, the system's language when it is English, French otherwise (Lang).</summary>
    public string Language { get; set; } = "";
    /// <summary>The sides' colors: as chosen in the lobby, or a palette told apart with any color blindness (Palette).</summary>
    public SideColors Colors { get; set; } = SideColors.Standard;
    /// <summary>Look once a launch, on the menu, whether a newer version is out (Updates).</summary>
    public bool CheckUpdates { get; set; } = true;
    /// <summary>The keys the player chose, by command; the others keep their default (Bindings).</summary>
    public Dictionary<string, Bindings.Combo> Keys { get; set; } = [];
    /// <summary>The battle backdrops' turn (Sim.Backdrops): the next battle takes Backdrops.At(BackdropTurn), then moves it on.</summary>
    public int BackdropTurn { get; set; }

    const string Path = "user://settings.json";

    static string UserName()
    {
        var name = System.Environment.UserName;
        return name.Length > 0 ? char.ToUpperInvariant(name[0]) + name[1..] : "Joueur";
    }

    public static Settings Current { get; } = Load();

    /// <summary>The settings as they come: what the options go back to. Read only.</summary>
    public static Settings Defaults { get; } = Fresh();

    static Settings Fresh()
    {
        var s = new Settings();
        s.Sane();
        return s;
    }

    static Settings Load()
    {
        Settings? s = null;
        try
        {
            var text = Godot.FileAccess.FileExists(Path) ? Godot.FileAccess.GetFileAsString(Path) : "";
            if (text.Length > 0) s = JsonSerializer.Deserialize<Settings>(text);
        }
        catch (Exception e) when (e is JsonException or NotSupportedException or ArgumentException)
        {
            // A damaged file: the settings as they come.
        }
        s ??= new();
        s.Sane();
        return s;
    }

    /// <summary>
    /// What the file brought, brought back within what the game expects: a damaged or edited file
    /// never leaves a null or an absurd number behind it (no name at all, a scale of nothing).
    /// </summary>
    void Sane()
    {
        var d = new Settings();
        PlayerName ??= d.PlayerName;
        JoinAddress ??= d.JoinAddress;
        MasterAddress ??= d.MasterAddress;
        Language ??= d.Language;
        Keys ??= [];
        Volume = double.IsFinite(Volume) ? Math.Clamp(Volume, 0, 1) : d.Volume;
        MusicVolume = double.IsFinite(MusicVolume) ? Math.Clamp(MusicVolume, 0, 1) : d.MusicVolume;
        if (!Enum.IsDefined(Display)) Display = d.Display;
        if (!Enum.IsDefined(Colors)) Colors = d.Colors;
        if (!Enum.IsDefined(Turrets)) Turrets = d.Turrets;
        if (!Enum.IsDefined(Fog)) Fog = d.Fog;
        if (!Enum.IsDefined(Render)) Render = d.Render;
        if (!Enum.IsDefined(Ships)) Ships = d.Ships;
        if (!Enum.IsDefined(Effects)) Effects = d.Effects;
        Sync = FramePace.Read(VSync, Sync);
        WindowWidth = Math.Clamp(WindowWidth, 640, 7680);
        WindowHeight = Math.Clamp(WindowHeight, 360, 4320);
        // An older file has no UiScaleChosen: a scale other than 100 % was chosen (Sim.InterfaceScale.Read).
        (UiScale, UiScaleChosen) = Sim.InterfaceScale.Read(UiScale, UiScaleChosen);
        MaxFps = MaxFps == 0 ? 0 : Math.Clamp(MaxFps, 10, 1000);
    }

    public void Save()
    {
        // A capture run (--shot), or one with colors forced (--colors), leaves the player's settings as they were.
        if (Dev.Shot is not null || Dev.Colors is not null) return;
        using var f = Godot.FileAccess.Open(Path, Godot.FileAccess.ModeFlags.Write);
        // Without a writable user folder, the settings last for this session only.
        f?.StoreString(JsonSerializer.Serialize(this));
    }
}
