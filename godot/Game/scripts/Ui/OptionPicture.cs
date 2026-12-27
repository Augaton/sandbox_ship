// What a setting changes, drawn beside it on the options screen (OptionsPage): the picture
// follows the setting as it is, so that a choice is seen before a battle shows it.
using Godot;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;
using Shapes = SandboxShip.Render.Draw;

namespace SandboxShip.Ui;

public sealed partial class OptionPicture : Control
{
    public enum Of
    {
        None, Language, EdgePan, Bars, MiniMap, Abilities, AutoResolve, Window, Scale, Sync, Fps, Effects, Hulls, Turrets, Fog,
        Music, Volume, Motion, Colors, Name, Server, Updates,
    }

    public const int W = 286, H = 164;
    const int CaptionHeight = 26;
    static readonly Vector2 Middle = new(W / 2f, (H - CaptionHeight) / 2f);

    Of shown;
    /// <summary>The drawing, apart from its frame: the hulls' shader is on it alone.</summary>
    readonly Control art;
    /// <summary>Its words, over it: smoothed as the labels are (UiTheme.SmoothText), where the ships keep the nearest pixel.</summary>
    readonly Control words;
    readonly List<(Transform2D Place, Vector2 At, string Text, HorizontalAlignment Align, float Width, int Size, Color Color)> said = [];
    /// <summary>Where the picture draws now, when it is moved or scaled.</summary>
    Transform2D place = Transform2D.Identity;
    readonly Control[] bands;

    public OptionPicture()
    {
        CustomMinimumSize = new Vector2(W, H);
        SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        MouseFilter = MouseFilterEnum.Ignore;
        art = Layer(TextureFilterEnum.Nearest);
        art.Draw += Paint;
        bands = [Band(0, H * 0.55f, false), Band(H * 0.55f, H, true)];
        words = Layer(TextureFilterEnum.Linear);
        words.Draw += () =>
        {
            foreach (var (at, pos, text, align, width, size, color) in said)
            {
                words.DrawSetTransformMatrix(at);
                words.DrawString(UiTheme.Mono, pos, text, align, width, size, color, TextServer.JustificationFlag.None);
            }
        };
    }

    /// <summary>A layer of the picture, inside its frame.</summary>
    Control Layer(TextureFilterEnum filter)
    {
        var c = new Control { MouseFilter = MouseFilterEnum.Ignore, ClipContents = true, TextureFilter = filter };
        c.SetAnchorsPreset(LayoutPreset.FullRect);
        (c.OffsetLeft, c.OffsetTop, c.OffsetRight, c.OffsetBottom) = (1, 1, -1, -1);
        AddChild(c);
        return c;
    }

    public override void _Draw() => DrawStyleBox(UiTheme.Box(Palette.Bg, Palette.Line), new Rect2(Vector2.Zero, Size));

    /// <summary>Shows a setting's picture, drawn again from the settings as they are now.</summary>
    public void Show(Of what)
    {
        shown = what;
        // The battle's own shader, whose edges the setting softens or not (Plating.Smooth).
        art.Material = what == Of.Hulls && Assets.ShipSprite(Faction.Nairan, ShipClass.Frigate) is { } hull ? Assets.Plate(hull) : null;
        art.TextureFilter = art.Material is null ? Assets.Filter(Assets.ShipLook(Faction.Nairan, ShipClass.Frigate).Layers[0].Key) : TextureFilterEnum.Nearest;
        art.QueueRedraw();
        foreach (var band in bands)
        {
            band.Visible = what == Of.Sync;
            band.QueueRedraw();
        }
    }

    static Settings S => Settings.Current;

    void Paint()
    {
        said.Clear();
        words.QueueRedraw();
        switch (shown)
        {
            case Of.Language:
                foreach (var (text, i) in new[] { "Nouvelle partie", "Charger une partie", "Multijoueur", "Options" }.Select((t, i) => (t, i)))
                    Write(text, 24, 38 + i * 30, 16, i == 0 ? Palette.Accent : Palette.Text);
                break;
            case Of.EdgePan:
            {
                // Pointer on the right edge: the view has moved, or it has not.
                var moved = S.EdgePan ? 70 : 0;
                Stars(moved);
                Ship(Faction.Nairan, ShipClass.Battlecruiser, 170 - moved, 82, 110);
                Ship(Faction.Klaed, ShipClass.Frigate, 330 - moved, 60, 60, Math.PI);
                if (S.EdgePan) art.DrawRect(new Rect2(W - 7, 0, 5, H), Palette.Accent);
                Pointer(new Vector2(W - 22, 74));
                break;
            }
            case Of.Bars:
                Ship(Faction.Nairan, ShipClass.Frigate, W / 4f, 80, 84);
                Bars(W / 4f - 30, 26, 0.35f, 0.6f);
                Ship(Faction.Nairan, ShipClass.Frigate, W * 3 / 4f, 80, 84);
                if (S.AlwaysBars) Bars(W * 3 / 4f - 30, 26, 1, 1);
                Halves("Abîmé", "Intact");
                break;
            case Of.MiniMap:
                Galaxy(Vector2.Zero, 1);
                if (!S.MiniMap) break;
                var corner = new Rect2(W - 104, H - 68, 94, 58);
                art.DrawRect(corner, Palette.Bg);
                Galaxy(corner.Position + new Vector2(18, 10), 0.22f);
                art.DrawRect(new Rect2(corner.Position + new Vector2(22, 12), new Vector2(40, 26)), Palette.Text, false, 1);
                art.DrawRect(corner, Palette.Accent, false, 1);
                break;
            case Of.Abilities:
                Stars(0);
                if (S.AutoAbilities)
                {
                    Shapes.Disc(art, Middle.X, Middle.Y, 58, Palette.Shield with { A = 0.16f }, 1);
                    Shapes.Ring(art, Middle.X, Middle.Y, 58, Palette.Shield, 2, 1);
                }
                Ship(Faction.Nairan, ShipClass.Frigate, Middle.X, Middle.Y, 90);
                Caption(S.AutoAbilities ? "Capacité lancée seule" : $"Attend la touche {Bindings.Label(Bindings.Ability)}");
                break;
            case Of.AutoResolve:
                for (var i = 0; i < 8; i++) Ship(Faction.Nairan, ShipClass.Fighter, 34 + i % 4 * 38, 46 + i / 4 * 46, 28);
                Ship(Faction.Klaed, ShipClass.Fighter, 246, 69, 28, Math.PI);
                Caption(S.AutoResolveWon ? "Victoire, sans ouvrir la bataille" : "La bataille s'ouvre");
                break;
            case Of.Window:
                WindowOnScreen();
                break;
            case Of.Scale:
            {
                Stars(0);
                Ship(Faction.Klaed, ShipClass.Frigate, 210, 60, 70, Math.PI);
                // A panel at the scale shown, against the one laid out for 100 %.
                var k = (float)(S.UiScaleChosen ? S.UiScale : Display.AutoScale());
                place = new Transform2D(0, new Vector2(k, k), 0, new Vector2(10, H - 12));
                art.DrawSetTransformMatrix(place);
                art.DrawStyleBox(UiTheme.Box(Palette.PanelSolid), new Rect2(0, -72, 150, 72));
                Write("Frégate", 10, -52, 13, Palette.Text);
                art.DrawRect(new Rect2(10, -44, 130, 5), Palette.Ok);
                art.DrawStyleBox(UiTheme.Box(Palette.Raised, Palette.Accent), new Rect2(10, -32, 86, 22));
                Write("Capacité", 18, -17, 12, Palette.Accent);
                place = Transform2D.Identity;
                art.DrawSetTransformMatrix(place);
                break;
            }
            case Of.Fps:
            {
                // The faster the pace, the closer two frames of a passing ship.
                var cap = Display.Cap();
                var n = cap switch { 0 => 14, <= 30 => 3, <= 60 => 5, <= 75 => 6, <= 120 => 8, <= 144 => 9, <= 165 => 10, _ => 12 };
                for (var i = 0; i < n; i++) Ship(Faction.Nairan, ShipClass.Fighter, 34 + i * 214 / (n - 1), Middle.Y, 44, alpha: 0.15f + 0.85f * i / (n - 1));
                Caption(cap > 0 ? $"{cap} images par seconde" : S.Sync is FrameSync.Off or FrameSync.Fast ? "Autant que possible" : "Au rythme de l'écran");
                break;
            }
            case Of.Effects:
                Burning();
                break;
            case Of.Hulls:
                // Close and at an angle, where the edges of its pixels show.
                Ship(Faction.Nairan, ShipClass.Frigate, W / 2f, H / 2f, 160, -0.35, parts: false);
                break;
            case Of.Turrets:
                Ship(Faction.Klaed, ShipClass.Battlecruiser, W / 4f, Middle.Y, 122);
                Ship(Faction.Klaed, ShipClass.Battlecruiser, W * 3 / 4f, Middle.Y, 122, parts: S.Turrets == TurretsShown.Always);
                art.DrawLine(new Vector2(W / 2f, 0), new Vector2(W / 2f, H), Palette.Line);
                Halves("Petit combat", $"{Crowd.Hide} vaisseaux");
                break;
            case Of.Fog:
                Stars(0);
                Ship(Faction.Nairan, ShipClass.Frigate, 120, H / 2f, 76);
                Ship(Faction.Klaed, ShipClass.Frigate, 246, 50, 60, Math.PI);
                FogAround(new Vector2(120, H / 2f));
                break;
            case Of.Music:
                Wave(S.MusicVolume);
                break;
            case Of.Volume:
                Wave(S.Volume);
                break;
            case Of.Motion:
                if (!S.ReduceMotion)
                {
                    art.DrawRect(new Rect2(112, 60, 62, 40), Palette.Line, false, 1);
                    art.DrawRect(new Rect2(80, 40, 126, 80), Palette.Muted with { A = 0.6f }, false, 1);
                }
                art.DrawRect(new Rect2(46, 20, 194, 120), Palette.Accent, false, 1);
                Write("Nouvelle partie", 60, 46, 14, Palette.Text);
                break;
            case Of.Colors:
                foreach (var (race, i) in new[] { Faction.Klaed, Faction.Nairan, Faction.Nautolan, Faction.Errant }.Select((r, i) => (r, i)))
                {
                    var (y, color) = (28 + i * 35, Palette.Of(race));
                    if (Palette.Marked) Shapes.Mark(art, race, 28, y, 8, color, 1);
                    else Shapes.Disc(art, 28, y, 5, color, 1);
                    Write(Factions.Defs[race].Name, 50, y + 5, 14, Palette.Text);
                    art.DrawRect(new Rect2(136, y - 4, W - 160, 8), color);
                }
                break;
            case Of.Name:
                Seat(30, Faction.Nairan, S.PlayerName, words: false);
                Seat(74, Faction.Klaed, "IA", words: true);
                Caption("Ta place au salon");
                break;
            case Of.Server:
                Write("Réseau local", 22, 48, 14, Palette.Ok);
                if (S.MasterAddress.Length == 0) Write("En ligne : aucun serveur", 22, 84, 14, Palette.Muted);
                else
                {
                    Write("En ligne, par le serveur", 22, 84, 14, Palette.Ok);
                    Line(S.MasterAddress, 22, 112, 13, Palette.Text, W - 44);
                }
                break;
            case Of.Updates:
                Line(ProjectSettings.GetSetting("application/config/version").AsString(), 22, 62, 26, Palette.Text, W - 44);
                Write("Version installée", 22, 92, 14, Palette.Text);
                Write(S.CheckUpdates ? "Vérifiée à chaque lancement" : "Jamais vérifiée", 22, 118, 13, Palette.Muted);
                break;
        }
    }

    /// <summary>A ship as long as `length` pixels, its bow to the right unless turned.</summary>
    void Ship(Faction race, ShipClass cls, double x, double y, double length, double angle = 0, bool parts = true, float alpha = 1, Control? on = null)
    {
        var world = 2 * Ships.Defs[cls].Radius * Math.Max(1, Assets.ShipLook(race, cls).Layers.Max(l => l.Size));
        ShipArt.Draw(on ?? art, race, cls, new Vector2((float)x, (float)y), length / world, angle, parts, alpha);
    }

    /// <summary>A text of the game, its left end and its baseline at (x, y), in the language shown.</summary>
    void Write(string text, float x, float y, int size, Color color) => Line(Lang.T(text), x, y, size, color, W - x - 8);

    void Line(string text, float x, float y, int size, Color color, float width, HorizontalAlignment align = HorizontalAlignment.Left) =>
        said.Add((place, new Vector2(x, y), text, align, width, size, color));

    /// <summary>What the picture shows, along its bottom.</summary>
    void Caption(string text)
    {
        art.DrawRect(new Rect2(0, H - CaptionHeight, W, CaptionHeight), Palette.PanelSolid);
        Line(Lang.T(text), 0, H - 9, 12, Palette.Text, W - 2, HorizontalAlignment.Center);
    }

    /// <summary>What each half shows.</summary>
    void Halves(string left, string right)
    {
        foreach (var (text, x) in new[] { (left, 0f), (right, W / 2f) })
            Line(Lang.T(text), x, H - 9, 12, Palette.Text, W / 2f, HorizontalAlignment.Center);
    }

    /// <summary>A sky, the same each time, moved `left` pixels.</summary>
    void Stars(float left)
    {
        var random = new Random(7);
        for (var i = 0; i < 40; i++)
            art.DrawRect(new Rect2(random.Next(W + 80) - left, random.Next(H), 2, 2), Palette.Text with { A = 0.15f + 0.5f * random.NextSingle() });
    }

    void Pointer(Vector2 at) => art.DrawColoredPolygon([at, at + new Vector2(0, 19), at + new Vector2(5, 14), at + new Vector2(13, 13)], Palette.Text);

    /// <summary>Shield over hull, as over a unit.</summary>
    void Bars(float x, float y, float shield, float hull)
    {
        foreach (var (at, color, ratio) in new[] { (y, Palette.Shield, shield), (y + 6, Palette.Ok, hull) })
        {
            art.DrawRect(new Rect2(x, at, 60, 4), Palette.Raised);
            art.DrawRect(new Rect2(x, at, 60 * ratio, 4), color);
        }
    }

    static readonly (Vector2 At, Faction? Owner)[] Planets =
        [(new(42, 48), Faction.Nairan), (new(110, 28), Faction.Nairan), (new(94, 112), null), (new(176, 74), Faction.Klaed), (new(246, 34), Faction.Klaed), (new(150, 142), null)];

    static readonly (int From, int To)[] Lanes = [(0, 1), (1, 3), (3, 4), (0, 2), (2, 3), (2, 5)];

    void Galaxy(Vector2 at, float k)
    {
        foreach (var (from, to) in Lanes) art.DrawLine(at + Planets[from].At * k, at + Planets[to].At * k, Palette.Line, k < 1 ? 1 : 2);
        foreach (var (place, owner) in Planets)
        {
            var (p, color) = (at + place * k, owner is { } o ? Palette.Of(o) : Palette.Muted);
            Shapes.Disc(art, p.X, p.Y, k < 1 ? 3 : 10, k < 1 ? color : Palette.Raised, 1);
            if (k >= 1) Shapes.Ring(art, p.X, p.Y, 10, color, 2, 1);
        }
    }

    /// <summary>The window on the screen it is on, both at the same scale.</summary>
    void WindowOnScreen()
    {
        var screen = (Vector2)DisplayServer.ScreenGetSize(DisplayServer.WindowGetCurrentScreen());
        if (screen.X <= 0 || screen.Y <= 0) screen = new Vector2(1920, 1080);
        var k = Math.Min(220 / screen.X, 116 / screen.Y);
        var glass = new Rect2(new Vector2(W / 2f, 72) - screen * k / 2, screen * k);
        art.DrawRect(glass.Grow(4), Palette.Line);
        art.DrawRect(glass, Palette.Raised);
        art.DrawRect(new Rect2(W / 2f - 32, glass.End.Y + 4, 64, 5), Palette.Line);
        var framed = S.Display == DisplayMode.Windowed;
        var size = framed ? new Vector2(Math.Min(S.WindowWidth, screen.X), Math.Min(S.WindowHeight, screen.Y)) * k : glass.Size;
        var window = new Rect2(glass.GetCenter() - size / 2, size);
        art.DrawRect(window, Palette.Bg);
        Ship(Faction.Nairan, ShipClass.Frigate, window.GetCenter().X, window.GetCenter().Y, size.X / 3);
        if (framed) art.DrawRect(new Rect2(window.Position, new Vector2(size.X, 7)), Palette.Accent);
        art.DrawRect(window, Palette.Accent, false, 1);
        Line(framed ? $"{S.WindowWidth} × {S.WindowHeight}" : Lang.T("Tout l'écran"), 0, H - 9, 12, Palette.Text, W, HorizontalAlignment.Center);
    }

    /// <summary>
    /// Part of a passing ship, from one height of the picture to another: without a sync, the lower
    /// one (`late`) is of the next frame, a little further on.
    /// </summary>
    Control Band(float from, float to, bool late)
    {
        var band = new Control { MouseFilter = MouseFilterEnum.Ignore, ClipContents = true, Position = new Vector2(0, from), Size = new Vector2(W, to - from), Visible = false };
        band.Draw += () => Ship(Faction.Nairan, ShipClass.Battlecruiser, W / 2f - 8 + (late && S.Sync == FrameSync.Off ? 18 : 0), H / 2f - from, 210, on: band);
        art.AddChild(band);
        return band;
    }

    /// <summary>A ship on fire: how much smoke and how many embers it leaves.</summary>
    void Burning()
    {
        var random = new Random(11);
        var puffs = S.Effects switch { EffectsAmount.Light => 5, EffectsAmount.Normal => 14, _ => 34 };
        for (var i = 0; i < puffs; i++)
        {
            var far = (i + random.NextDouble()) / puffs;
            Shapes.Disc(art, 150 - far * 130, H / 2f + (random.NextDouble() - 0.5) * (20 + far * 60), 5 + far * 13, Palette.Muted with { A = (float)(0.34 * (1 - far * 0.8)) }, 1);
        }
        Ship(Faction.Klaed, ShipClass.Frigate, 190, H / 2f, 110);
        for (var i = 0; i < puffs; i++)
        {
            var at = new Vector2(150 + random.Next(60), H / 2f - 18 + random.Next(36));
            art.DrawRect(new Rect2(at, new Vector2(3, 3)), i % 3 == 0 ? Palette.Danger : Palette.Accent);
        }
    }

    static readonly Dictionary<FogQuality, GradientTexture2D> fogs = [];

    /// <summary>What a ship sees around it, the rest dark: its edge smooth, or in a few steps.</summary>
    void FogAround(Vector2 eye)
    {
        if (!fogs.TryGetValue(S.Fog, out var fog))
        {
            var dark = Palette.Bg with { A = 0.94f };
            var gradient = S.Fog == FogQuality.Fine
                ? new Gradient { Offsets = [0, 0.3f, 0.38f], Colors = [dark with { A = 0 }, dark with { A = 0 }, dark] }
                : new Gradient { InterpolationMode = Gradient.InterpolationModeEnum.Constant, Offsets = [0, 0.24f, 0.31f, 0.38f, 0.45f],
                    Colors = [dark with { A = 0 }, dark with { A = 0.25f }, dark with { A = 0.5f }, dark with { A = 0.75f }, dark] };
            fogs[S.Fog] = fog = new GradientTexture2D { Gradient = gradient, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new(0.5f, 0.5f), FillTo = new(1, 0.5f), Width = 256, Height = 256 };
        }
        art.DrawTextureRect(fog, new Rect2(eye - new Vector2(220, 220), new Vector2(440, 440)), false);
    }

    /// <summary>A sound's outline at a volume; flat once muted.</summary>
    void Wave(double volume)
    {
        ReadOnlySpan<int> heights = [30, 55, 80, 45, 95, 60, 35, 75, 100, 65, 40, 85, 55, 70, 30, 90, 50, 65, 40, 25];
        for (var i = 0; i < heights.Length; i++)
        {
            var h = S.Muted ? 2 : Math.Max(2, (float)(heights[i] * volume));
            art.DrawRect(new Rect2(22 + i * 12.2f, Middle.Y - h / 2, 8, h), S.Muted ? Palette.Muted : Palette.Accent);
        }
        Caption(S.Muted ? "Silence" : HudKit.Percent(volume));
    }

    /// <summary>A place in the lobby.</summary>
    void Seat(float y, Faction race, string name, bool words)
    {
        art.DrawStyleBox(UiTheme.Box(Palette.Raised), new Rect2(16, y, W - 34, 36));
        art.DrawRect(new Rect2(16, y, 4, 36), Palette.Of(race));
        Line(words ? Lang.T(name) : name, 32, y + 23, 14, Palette.Text, 140);
        Line(Factions.Defs[race].Name, 180, y + 23, 13, Palette.Muted, 86);
    }
}
