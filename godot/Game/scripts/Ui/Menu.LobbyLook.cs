// The lobby's look and its building blocks, after the mockup of 2026-12-26: the HUD's steel plates
// and Rajdhani rather than the menu's monospace, choices side by side in one frame, plates for the
// map and the seat shown. Amber says three things only: the seat shown, a rule changed from the
// usual one, and the button that goes on; a choice left at its usual value is a lighter steel.
using Godot;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;

namespace SandboxShip.Ui;

public partial class Menu
{
    /// <summary>
    /// The lobby's theme variations: a seat's row (at rest, shown, not playing); a choice in its
    /// frame (off, on at its usual value, on and changed), and that frame; a race's button, off
    /// and on; the footer's large buttons, plain and amber; an amber toggle; a button that draws itself.
    /// </summary>
    const string SeatLine = "LobbySeat", SeatLineOn = "LobbySeatOn", SeatLineOff = "LobbySeatOff",
        Pick0 = "LobbyPick", PickOn = "LobbyPickOn", PickChanged = "LobbyPickChanged", PickFrame = "LobbyPickFrame",
        RaceOff = "LobbyRace", RaceOn = "LobbyRaceOn", Large = "LobbyLarge", LargeOn = "LobbyLargeOn", Lit = "LobbyLit", Bare = "LobbyBare";

    /// <summary>The steel of the lobby's lines and fills, lighter as it stands out.</summary>
    static readonly Color SteelLine = Palette.Hex(0x26334a), SteelDark = Palette.Hex(0x151c27), SteelOn = Palette.Hex(0x3a5070), MapGround = Palette.Hex(0x0a1119);

    static Theme? lobbyLook;

    /// <summary>The lobby's look, for the chat that lies over it (ChatBox).</summary>
    public static Theme LobbyTheme => LobbyLook();

    static Theme LobbyLook()
    {
        if (lobbyLook is not null) return lobbyLook;
        var t = new Theme();
        t.MergeWith(ScreenTheme());
        t.DefaultFont = UiTheme.TextFace;
        // What UiTheme.Text takes for the usual size, so that it need not be set on each label.
        t.DefaultFontSize = UiTheme.FontSize;
        Color accent = Palette.Accent, ink = UiTheme.TextOnAmber, text = Palette.Text, off = UiTheme.TextOff, none = new(0, 0, 0, 0);
        static StyleBoxFlat Square(Color bg, Color border, float x = 12, float y = 2) => UiTheme.Cut(bg, border, 0, x, y);
        // The keyboard's focus is blue, as amber already says what is chosen; inside, as the frames touch.
        var focus = Square(none, Palette.Shield, 0, 0);
        focus.DrawCenter = false;
        focus.SetBorderWidthAll(2);
        void Kind(string type, StyleBox normal, StyleBox hover, StyleBox disabled, Color color, Color colorOff, string? from = "Button")
        {
            if (from is not null) t.SetTypeVariation(type, from);
            Styles(t, type, normal, hover, hover, disabled, color, color, colorOff);
            t.SetStylebox("focus", type, focus);
        }

        foreach (var type in new[] { "Button", "OptionButton" })
        {
            var x = type == "Button" ? 12 : 8;
            Kind(type, Square(UiTheme.Face, UiTheme.FaceEdge, x), Square(UiTheme.FaceHover, UiTheme.FaceEdge, x), Square(UiTheme.FaceOff, UiTheme.FaceOffEdge, x), text, off, null);
            t.SetFontSize("font_size", type, UiTheme.FontSize);
        }
        Kind(Lit, Square(accent, accent), Square(accent.Lightened(0.15f), accent), Square(UiTheme.FaceOff, UiTheme.FaceOffEdge), ink, off);
        Kind(Large, Square(UiTheme.Face, UiTheme.FaceEdge, 28), Square(UiTheme.FaceHover, UiTheme.FaceEdge, 28), Square(UiTheme.FaceOff, UiTheme.FaceOffEdge, 28), text, off);
        Kind(LargeOn, Square(accent, accent, 28), Square(accent.Lightened(0.15f), accent, 28), Square(UiTheme.FaceOff, UiTheme.FaceOffEdge, 28), ink, off);
        foreach (var large in new[] { Large, LargeOn })
        {
            t.SetFontSize("font_size", large, 20);
            t.SetFont("font", large, UiTheme.TitleFace);
        }

        Kind(SeatLine, Square(SteelDark, SteelLine), Square(UiTheme.Face, SteelLine), Square(SteelDark, SteelLine), text, off);
        Kind(SeatLineOn, Square(Palette.Hex(0x222c3b), accent), Square(Palette.Hex(0x222c3b), accent), Square(Palette.Hex(0x222c3b), accent), text, off);
        // Its dashed edge is drawn by its row (SeatEntry): a style box has none.
        Kind(SeatLineOff, Square(none, none), Square(UiTheme.Face, none), Square(none, none), off, off);

        Kind(Pick0, Square(UiTheme.FaceOff, none, 7), Square(Palette.Hex(0x243244), none, 7), Square(UiTheme.FaceOff, none, 7), Palette.Hex(0xc3cbd8), off);
        Kind(PickOn, Square(SteelOn, none, 7), Square(SteelOn, none, 7), Square(Palette.Hex(0x2b3a4f), none, 7), Colors.White, text);
        Kind(PickChanged, Square(accent, none, 7), Square(accent.Lightened(0.1f), none, 7), Square(accent, none, 7), ink, ink);
        t.SetTypeVariation(PickFrame, "PanelContainer");
        // The gaps between its choices let its fill through: their dividing lines.
        t.SetStylebox("panel", PickFrame, Square(Palette.Hex(0x2b3a4f), UiTheme.FaceEdge, 1, 1));

        Kind(RaceOff, Square(UiTheme.Face, Palette.Hex(0x2b3a4f)), Square(UiTheme.FaceHover, Palette.Hex(0x2b3a4f)), Square(UiTheme.Face, Palette.Hex(0x2b3a4f)), text, off);
        Kind(RaceOn, Square(SteelOn, UiTheme.Header), Square(SteelOn, UiTheme.Header), Square(SteelOn, UiTheme.Header), text, off);
        var bare = new StyleBoxEmpty();
        Kind(Bare, bare, bare, bare, text, off);

        t.SetStylebox("focus", LinkText, focus);
        t.SetFontSize("font_size", LinkText, UiTheme.FontSize);
        var well = Palette.Hex(0x0b0f16);
        t.SetStylebox("normal", "LineEdit", Square(well, UiTheme.FaceEdge, 8));
        t.SetStylebox("read_only", "LineEdit", Square(well, UiTheme.FaceOffEdge, 8));
        t.SetStylebox("focus", "LineEdit", focus);
        var pop = Square(Palette.Hex(0x131922), UiTheme.Header, 8, 8);
        t.SetStylebox("panel", Popover, pop);
        t.SetStylebox("panel", "PopupMenu", Square(Palette.Hex(0x131922), UiTheme.Header, 8, 6));
        t.SetStylebox("hover", "PopupMenu", Square(SteelOn, none, 4));
        t.SetColor("font_hover_color", "PopupMenu", Colors.White);
        lobbyLook = t;
        return t;
    }

    /// <summary>The panel's frame for the screen shown: the lobby, the fullest one, has its own look and less room around it.</summary>
    void Dress(bool lobby)
    {
        frame.Theme = lobby ? LobbyLook() : null;
        // Scaled by a fraction (125 % in 1920×1080), letters read to the nearest pixel lose lines of them; the ships keep their own filter.
        frame.TextureFilter = lobby ? CanvasItem.TextureFilterEnum.Linear : CanvasItem.TextureFilterEnum.ParentNode;
        frame.AddThemeConstantOverride("margin_top", lobby ? 22 : (int)PadTop);
        frame.AddThemeConstantOverride("margin_bottom", lobby ? 20 : (int)PadBottom);
        frame.GetChild<VBoxContainer>(0).AddThemeConstantOverride("separation", lobby ? 10 : 18);
        body.AddThemeConstantOverride("separation", lobby ? 16 : 22);
        footer.AddThemeConstantOverride("separation", lobby ? 12 : 8);
    }

    /// <summary>A part's title: "Joueurs", "Règles", the seat shown.</summary>
    static Label Head(string text, int size = 21)
    {
        var l = UiTheme.Text(text, Palette.Text, size);
        l.AddThemeFontOverride("font", UiTheme.TitleFace);
        return l;
    }

    /// <summary>A line of the lobby that wraps, its lines closer than the face sets them.</summary>
    static Label Lines(string text, Color? color = null, int size = UiTheme.FontSize)
    {
        var l = Paragraph(text, color ?? Palette.Muted, size);
        l.AddThemeConstantOverride("line_spacing", -3);
        return l;
    }

    /// <summary>A button of the lobby, `height` pixels high.</summary>
    Button Plain(string text, Action act, string key, int height = 34, string? variation = null)
    {
        var b = Btn(text, act, variation, key);
        b.CustomMinimumSize = new Vector2(0, height);
        b.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        return b;
    }

    /// <summary>One of a few choices: its label, what a screen reader and its tooltip add, and whether it can be taken.</summary>
    readonly record struct Pickable(string Label, string? Tip = null, bool Off = false, string? Name = null);

    /// <summary>
    /// A few choices side by side in one frame, `at` the one on (-1: none), in amber when it is not
    /// the `usual` one (null: they have none). Not `open`, only the choice made shows, and takes no click.
    /// </summary>
    PanelContainer Choices(string key, string name, IReadOnlyList<Pickable> items, int at, int? usual, Action<int> pick, bool open = true, bool fill = false)
    {
        var frame = new PanelContainer { ThemeTypeVariation = PickFrame, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 1);
        frame.AddChild(row);
        for (var i = 0; i < items.Count; i++)
        {
            if (!open && i != at) continue;
            var (item, index, k) = (items[i], i, $"{key}:{i}");
            var b = Btn(item.Label, () => Pick(k, () => pick(index)), i != at ? Pick0 : usual is { } u && u != at ? PickChanged : PickOn, k);
            b.CustomMinimumSize = new Vector2(0, 30);
            if (fill) b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            b.Disabled = !open || item.Off;
            if (b.Disabled) b.FocusMode = Control.FocusModeEnum.None;
            b.AccessibilityName = $"{name} : {item.Name ?? item.Label}";
            if (item.Tip is not null) b.TooltipText = b.AccessibilityDescription = item.Tip;
            row.AddChild(b);
        }
        return frame;
    }

    /// <summary>A name in grey, `width` wide, and what it names on the rest of the line.</summary>
    static HBoxContainer Field(string name, Control what, float width)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 0);
        var l = UiTheme.Text(name, Palette.Muted);
        l.CustomMinimumSize = new Vector2(width, 32);
        l.VerticalAlignment = VerticalAlignment.Center;
        row.AddChild(l);
        what.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        what.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        row.AddChild(what);
        return row;
    }

    /// <summary>
    /// A seat's number on its color, a disc for a capital; its side's shape on a corner with adapted
    /// colors, which it wears in battle; `lit`: an amber ring, the seat shown.
    /// </summary>
    static Control Badge(int number, Color color, Side? side, float box = 28, bool disc = false, bool lit = false)
    {
        var badge = new Control { CustomMinimumSize = new Vector2(box, box), MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        var text = number.ToString(System.Globalization.CultureInfo.InvariantCulture);
        badge.Draw += () =>
        {
            var mid = badge.Size / 2;
            var r = box / 2;
            void Shape(float reach, Color c)
            {
                if (disc) badge.DrawCircle(mid, reach, c, true, -1, true);
                else badge.DrawRect(new Rect2(mid - new Vector2(reach, reach), new Vector2(reach, reach) * 2), c);
            }
            if (lit) Shape(r + 4, Palette.Accent);
            if (lit || disc) Shape(r + 1, Palette.Bg);
            Shape(r - (disc ? 1 : 0), color);
            var font = UiTheme.TitleFace;
            var size = (int)(box * 0.65f);
            var w = font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;
            badge.DrawString(font, new Vector2(mid.X - w / 2, mid.Y + (font.GetAscent(size) - font.GetDescent(size)) / 2), text, HorizontalAlignment.Left, -1, size, Palette.Bg);
            if (Palette.Marked && side is { } s) Draw.Mark(badge, s, mid.X + r - 2, mid.Y - r + 2, 6, color, 1);
        };
        return badge;
    }

    /// <summary>A small check mark, beside "prêt".</summary>
    static Control Tick(Color color)
    {
        var tick = new Control { CustomMinimumSize = new Vector2(13, 13), MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        tick.Draw += () => tick.DrawPolyline([new(2, 7), new(5, 10), new(11, 3.5f)], color, 2, true);
        return tick;
    }

    /// <summary>A race's scout at its own scale, cut to `box`.</summary>
    static Control Scout(Faction race, Vector2 box)
    {
        var ship = Ship(race, box.X, ShipClass.Scout);
        ship.CustomMinimumSize = box;
        ship.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        return ship;
    }
}
