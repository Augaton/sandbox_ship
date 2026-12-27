// The look of every panel, button and text: dark panels, amber accent, monospace, square
// corners, as in the web HUD (src/ui/hud.css).
using Godot;
using SandboxShip.Core;

namespace SandboxShip.Ui;

public static class UiTheme
{
    public const int FontSize = 15;
    public const int Radius = 3;

    public static readonly Font Mono = new SystemFont
    {
        FontNames = ["DejaVu Sans Mono", "Liberation Mono", "Menlo", "Consolas", "monospace"],
        Antialiasing = TextServer.FontAntialiasing.Gray,
    };

    static Font Load(string file, double spacing = 0)
    {
        // A checkout whose fonts were never imported (`godot --headless --path . --import`) keeps the mono font: no crash.
        if (GD.Load<FontFile>($"res://assets/fonts/{file}") is not { } face) return Mono;
        // The glyphs the face lacks (the one-half sign of the quick send, the superscript two) come from the mono font.
        face.Fallbacks = [Mono];
        face.Antialiasing = TextServer.FontAntialiasing.Gray;
        return new FontVariation { BaseFont = face, SpacingGlyph = (int)spacing };
    }

    /// <summary>
    /// The HUD's own faces (OFL, assets/credits): Rajdhani for what is pressed and what heads a block, Share Tech Mono for
    /// readouts. The menus and their dialogs keep Mono: only the HUD's theme (Hud) and its headers take these.
    /// </summary>
    public static readonly Font ButtonFont = Load("Rajdhani-SemiBold.ttf", 1), HeaderFace = Load("Rajdhani-Bold.ttf", 2), Readout = Load("ShareTechMono-Regular.ttf");

    /// <summary>The same two faces with their letters set as drawn, for a screen of rows and sentences: the lobby (Menu.LobbyLook.cs).</summary>
    public static readonly Font TextFace = Load("Rajdhani-SemiBold.ttf"), TitleFace = Load("Rajdhani-Bold.ttf");

    static Theme? theme;

    public static StyleBoxFlat Box(Color bg, Color? border = null, int pad = 8)
    {
        var s = new StyleBoxFlat
        {
            BgColor = bg,
            BorderColor = border ?? Palette.Line,
            ContentMarginLeft = pad, ContentMarginRight = pad, ContentMarginTop = pad / 2f + 2, ContentMarginBottom = pad / 2f + 2,
        };
        s.SetBorderWidthAll(border is null && bg.A == 0 ? 0 : 1);
        s.SetCornerRadiusAll(Radius);
        return s;
    }

    /// <summary>
    /// A button's face, drawn as an image: `from` on the left fading to `to` on the right, a
    /// one-pixel border fading with it, and on the left an amber `bar` when lit (the menus' buttons). Stretched to any
    /// size: the middle of the image stretches, its edges keep their width. The edges take one pixel of the fill with the
    /// border: smoothed with the button's text (SmoothText), the border would run into the part that stretches.
    /// </summary>
    public static StyleBoxTexture Shaded(Color from, Color to, Color border, Color? bar = null)
    {
        const int W = 128, H = 8, Bar = 3;
        var img = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);
        for (var x = 0; x < W; x++)
        {
            var f = x / (W - 1f);
            var fill = from.Lerp(to, f);
            var line = border with { A = border.A * (1 - 0.7f * f) };
            for (var y = 0; y < H; y++)
            {
                var edge = y == 0 || y == H - 1 || x == W - 1 || (x == 0 && bar is null);
                img.SetPixel(x, y, bar is { } b && x < Bar ? b : edge ? line : fill);
            }
        }
        var s = new StyleBoxTexture
        {
            Texture = ImageTexture.CreateFromImage(img),
            TextureMarginLeft = 1 + (bar is null ? 1 : Bar), TextureMarginRight = 2, TextureMarginTop = 2, TextureMarginBottom = 2,
            ContentMarginLeft = 12, ContentMarginRight = 12, ContentMarginTop = 6, ContentMarginBottom = 6,
        };
        return s;
    }

    /// <summary>The corners the HUD's plates and buttons cut: 14 pixels on a plate, 7 on a button (the in-game mockup).</summary>
    public const int PlateCut = 14, ButtonCut = 7, ButtonFontSize = 17;

    /// <summary>The HUD's own colors, from the mockup: a steel frame around a dark ink, buttons a little lighter, amber for what is chosen.</summary>
    public static readonly Color Steel = Palette.Hex(0x34465e), Ink = Palette.Hex(0x131922, 0.94f), Face = Palette.Hex(0x1d2733),
        FaceEdge = Palette.Hex(0x3f5169), FaceHover = Palette.Hex(0x2a3a50), FaceOff = Palette.Hex(0x161d27), FaceOffEdge = Palette.Hex(0x252f3e),
        TextOff = Palette.Hex(0x8793a6), TextOnAmber = Palette.Hex(0x0d1117), Header = Palette.Hex(0x8fa6c4);

    /// <summary>
    /// A box with its top left and bottom right corners cut straight, as the mockup's plates and buttons: a corner radius of
    /// one segment is a bevel, not a curve. The content keeps clear of the cut by its margins.
    /// </summary>
    public static StyleBoxFlat Cut(Color bg, Color border, int cut, float padX, float padY)
    {
        var s = new StyleBoxFlat
        {
            BgColor = bg, BorderColor = border, CornerDetail = 1,
            CornerRadiusTopLeft = cut, CornerRadiusBottomRight = cut,
            ContentMarginLeft = padX, ContentMarginRight = padX, ContentMarginTop = padY, ContentMarginBottom = padY,
        };
        s.SetBorderWidthAll(1);
        return s;
    }

    static Theme? hud;

    /// <summary>
    /// The HUD's theme: the shared one with the buttons of the mockup, cut on two corners. The menus and their dialogs have their own
    /// (Menu.Look, Menu.Screens), which merge the shared one, so they do not take this.
    /// </summary>
    public static Theme Hud()
    {
        if (hud is not null) return hud;
        var t = new Theme();
        t.MergeWith(Get());
        t.SetStylebox("normal", "Button", Cut(Face, FaceEdge, ButtonCut, 8, 6));
        t.SetStylebox("hover", "Button", Cut(FaceHover, FaceEdge, ButtonCut, 8, 6));
        t.SetStylebox("pressed", "Button", Cut(Face.Darkened(0.25f), FaceEdge, ButtonCut, 8, 6));
        t.SetStylebox("hover_pressed", "Button", Cut(Face.Darkened(0.25f), FaceEdge, ButtonCut, 8, 6));
        t.SetStylebox("disabled", "Button", Cut(FaceOff, FaceOffEdge, ButtonCut, 8, 6));
        t.SetStylebox("focus", "Button", new StyleBoxEmpty());
        t.SetColor("font_disabled_color", "Button", TextOff);
        t.SetColor("font_pressed_color", "Button", Palette.Text);
        t.SetFont("font", "Button", ButtonFont);
        t.SetFontSize("font_size", "Button", ButtonFontSize);
        return hud = t;
    }

    /// <summary>The shared theme: set it on each screen's root Control.</summary>
    public static Theme Get()
    {
        if (theme is not null) return theme;
        var t = new Theme { DefaultFont = Mono, DefaultFontSize = FontSize };
        foreach (var type in new[] { "Label", "Button", "CheckBox", "OptionButton", "LineEdit", "RichTextLabel", "TooltipLabel", "ItemList" })
        {
            t.SetColor("font_color", type, Palette.Text);
        }
        t.SetColor("font_hover_color", "Button", Palette.Text);
        t.SetColor("font_pressed_color", "Button", Palette.Accent);
        t.SetColor("font_focus_color", "Button", Palette.Text);
        t.SetColor("font_disabled_color", "Button", Palette.Muted with { A = 0.6f });
        t.SetColor("default_color", "RichTextLabel", Palette.Text);
        t.SetStylebox("normal", "Button", Box(Palette.Raised));
        t.SetStylebox("hover", "Button", Box(Palette.Raised.Lightened(0.08f), Palette.Accent with { A = 0.6f }));
        t.SetStylebox("pressed", "Button", Box(Palette.Raised.Darkened(0.15f), Palette.Accent));
        t.SetStylebox("disabled", "Button", Box(Palette.Raised with { A = 0.5f }));
        t.SetStylebox("focus", "Button", Box(new Color(0, 0, 0, 0), Palette.Accent));
        t.SetStylebox("panel", "PanelContainer", Box(Palette.Panel, pad: 10));
        t.SetStylebox("panel", "Panel", Box(Palette.Panel));
        t.SetStylebox("panel", "TooltipPanel", Box(Palette.PanelSolid, Palette.Accent with { A = 0.5f }));
        t.SetStylebox("normal", "LineEdit", Box(Palette.Bg));
        t.SetStylebox("normal", "OptionButton", Box(Palette.Raised));
        t.SetStylebox("hover", "OptionButton", Box(Palette.Raised.Lightened(0.08f), Palette.Accent with { A = 0.6f }));
        t.SetStylebox("pressed", "OptionButton", Box(Palette.Raised.Darkened(0.15f), Palette.Accent));
        t.SetStylebox("focus", "OptionButton", Box(new Color(0, 0, 0, 0), Palette.Accent));
        t.SetStylebox("panel", "PopupMenu", Box(Palette.PanelSolid));
        t.SetColor("font_color", "PopupMenu", Palette.Text);
        t.SetColor("font_hover_color", "PopupMenu", Palette.Accent);
        t.SetStylebox("hover", "PopupMenu", Box(Palette.Raised));
        t.SetStylebox("grabber_area", "HSlider", Box(Palette.Accent with { A = 0.6f }, pad: 2));
        t.SetStylebox("slider", "HSlider", Box(Palette.Raised, pad: 2));
        t.SetStylebox("bg", "ProgressBar", Box(Palette.Bg, pad: 0));
        t.SetStylebox("fill", "ProgressBar", Box(Palette.Accent, Palette.Accent, pad: 0));
        t.SetStylebox("panel", "ScrollContainer", new StyleBoxEmpty());
        theme = t;
        return t;
    }

    /// <summary>
    /// Smooths the text of every control that writes some, as it comes into the tree. At a scale that is not whole (125 % at
    /// 1080p) a control sits between two pixels of the screen, and the project's filter, the nearest pixel, made for the
    /// sprites, drops a row or a column of its letters. A control that has set its own filter keeps it: a picture inside a
    /// button has to, or it is smoothed with the text.
    /// </summary>
    public static void SmoothText(Node n)
    {
        if (n is Label or RichTextLabel or LineEdit or Button && n is CanvasItem { TextureFilter: CanvasItem.TextureFilterEnum.ParentNode } c)
            c.TextureFilter = CanvasItem.TextureFilterEnum.Linear;
    }

    public static Label Text(string text, Color? color = null, int size = FontSize)
    {
        var l = new Label { Text = text };
        if (color is Color c) l.AddThemeColorOverride("font_color", c);
        if (size != FontSize) l.AddThemeFontSizeOverride("font_size", size);
        return l;
    }
}
