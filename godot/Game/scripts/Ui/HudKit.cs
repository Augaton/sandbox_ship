// Building blocks of the battle HUD, drawn as the web HUD's stylesheet draws them
// (src/ui/hud.css): panels, labels, buttons with their states, and lists that update their
// nodes in place. Also the small text helpers of src/ui/dom.ts.
using System.Globalization;
using Godot;
using SandboxShip.Core;
using SandboxShip.Sim;

namespace SandboxShip.Ui;

/// <summary>
/// One entry of a list redrawn often (the selection panel, the quick bar, the tooltip): made
/// once, then updated in place while the entry at its place keeps the same key, so that its
/// buttons stay clickable and their tooltips stay open.
/// </summary>
public sealed record Part(string Key, Func<Control> Make, Action<Control>? Update = null);

public static class HudKit
{
    public static readonly Font Bold = new SystemFont
    {
        FontNames = ["DejaVu Sans Mono", "Liberation Mono", "Menlo", "Consolas", "monospace"],
        FontWeight = 700,
        Antialiasing = TextServer.FontAntialiasing.Gray,
    };

    static readonly Dictionary<(Color, bool, bool), (StyleBoxFlat Normal, StyleBoxFlat Hover)> outlines = [];
    static readonly StyleBoxEmpty NoBox = new();

    /// <summary>A number as JavaScript writes it: "0.5", never "0,5".</summary>
    public static string N(double v) => v.ToString(CultureInfo.InvariantCulture);

    /// <summary>A share for reading, French style: "42 %", the space unbreakable.</summary>
    public static string Percent(double v) => $"{N(Js.Round(Math.Clamp(v, 0, 1) * 100))} %";

    /// <summary>Build buttons are narrow: "Station niveau 2 requise" becomes "Niveau 2".</summary>
    public static string ShortReason(string reason)
    {
        return System.Text.RegularExpressions.Regex.Replace(reason, @"^Station niveau (\d) requise$", "Niveau $1");
    }

    /// <summary>Adds a child and returns it, for building trees in one line.</summary>
    public static T Add<T>(this Node parent, T child) where T : Node
    {
        parent.AddChild(child);
        return child;
    }

    public static T Ignore<T>(T c) where T : Control
    {
        c.MouseFilter = Control.MouseFilterEnum.Ignore;
        return c;
    }

    /// <summary>A label, in the HUD's font; `wrap` wraps it to the width its container gives it.</summary>
    public static Label Text(string text, Color? color = null, int size = UiTheme.FontSize, bool bold = false, bool wrap = false)
    {
        var l = UiTheme.Text(text, color, size);
        if (bold) l.AddThemeFontOverride("font", Bold);
        if (wrap) l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        return l;
    }

    /// <summary>The title of a block of the HUD (« Radar », « Objectif »): the mockup's header, in steel blue.</summary>
    public static Label Header(string text, int size = 15)
    {
        var l = UiTheme.Text(text, UiTheme.Header, size);
        l.AddThemeFontOverride("font", UiTheme.HeaderFace);
        return l;
    }

    /// <summary>A number the HUD reads out (credits, income): Share Tech Mono.</summary>
    public static Label Readout(string text, Color? color = null, int size = UiTheme.FontSize)
    {
        var l = UiTheme.Text(text, color, size);
        l.AddThemeFontOverride("font", UiTheme.Readout);
        return l;
    }

    /// <summary>A paragraph as wide as its text, up to `max` pixels, wrapped past that.</summary>
    public static Label Para(string text, Color? color = null, int size = UiTheme.FontSize, int max = 512)
    {
        var l = Text(text, color, size, wrap: true);
        var width = UiTheme.Mono.GetStringSize(text, HorizontalAlignment.Left, -1, size).X + 2;
        l.CustomMinimumSize = new Vector2(Math.Min(max, width), 0);
        return l;
    }

    /// <summary>Changes a label's color, only when it differs: a theme change lays the label out again.</summary>
    /// <summary>Made once: a string where Godot wants a StringName makes a new one at every call, and Paint runs for every line of the panels ten times a second.</summary>
    static readonly StringName FontColor = "font_color";

    public static void Paint(Label l, Color c)
    {
        if (l.GetThemeColor(FontColor) != c) l.AddThemeColorOverride(FontColor, c);
    }

    public static HBoxContainer Row(int gap) => Gap(new HBoxContainer(), gap);

    public static VBoxContainer Column(int gap) => Gap(new VBoxContainer(), gap);

    public static HFlowContainer Flow(int gap)
    {
        var f = Ignore(new HFlowContainer());
        f.AddThemeConstantOverride("h_separation", gap);
        f.AddThemeConstantOverride("v_separation", gap);
        return f;
    }

    static T Gap<T>(T box, int gap) where T : BoxContainer
    {
        box.MouseFilter = Control.MouseFilterEnum.Ignore;
        box.AddThemeConstantOverride("separation", gap);
        return box;
    }

    /// <summary>A thin amber bar along the bottom of its parent, as long as the progress set with Fill.</summary>
    public static ColorRect ProgressBar()
    {
        var bar = Ignore(new ColorRect { Color = Palette.Accent });
        bar.SetAnchor(Godot.Side.Top, 1, true);
        bar.SetAnchor(Godot.Side.Bottom, 1, true);
        bar.SetAnchor(Godot.Side.Right, 0, true);
        bar.OffsetLeft = bar.OffsetRight = bar.OffsetBottom = 0;
        bar.OffsetTop = -3;
        return bar;
    }

    /// <summary>
    /// A progress bar's length, 0 to 1. Its offsets must stay as they are: an anchor moved
    /// alone keeps the control where it was, and the bar would never grow.
    /// </summary>
    public static void Fill(ColorRect bar, double done) => bar.SetAnchor(Godot.Side.Right, (float)Math.Clamp(done, 0, 1), true);

    /// <summary>Fades a control in that was just put on screen: a dialog appears rather than pops.</summary>
    public static void FadeIn(Control c, double seconds = 0.14)
    {
        c.Modulate = Colors.Transparent;
        c.CreateTween().TweenProperty(c, "modulate:a", 1.0, seconds);
    }

    /// <summary>A HUD panel: it takes the clicks over it, the battlefield gets the rest.</summary>
    public static PanelContainer Panel(int padX = 10, int padY = 10, Color? border = null)
    {
        var p = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Stop };
        var s = UiTheme.Box(Palette.Panel, border ?? Palette.Line);
        s.ContentMarginLeft = s.ContentMarginRight = padX;
        s.ContentMarginTop = s.ContentMarginBottom = padY;
        p.AddThemeStyleboxOverride("panel", s);
        return p;
    }

    /// <summary>
    /// A plate of the HUD, as the mockup draws them: a steel frame around dark ink, two corners cut. For what sits on the battlefield;
    /// the dialogs keep Panel's.
    /// </summary>
    public static PanelContainer Plate(int padX = 10, int padY = 10, Color? border = null)
    {
        var p = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Stop };
        p.AddThemeStyleboxOverride("panel", UiTheme.Cut(UiTheme.Ink, border ?? UiTheme.Steel, UiTheme.PlateCut, padX, padY));
        return p;
    }

    /// <summary>A HUD button: 40 pixels high as in the web HUD, never focused (Space and Enter stay the game's).</summary>
    public static Button Button(string text, Action? onPress = null, string tip = "", int height = 40)
    {
        var b = new Button { Text = text, TooltipText = tip, FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(0, height) };
        if (onPress is not null) b.Pressed += onPress;
        return b;
    }

    /// <summary>Runs `act` when the button is pressed (the click sound comes from Sfx, for every button).</summary>
    public static void OnPress(BaseButton b, Action act) => b.Pressed += act;

    /// <summary>The main action of a dialog: amber fading to the right as on the menus, dark bold text.</summary>
    public static Button Primary(Button b)
    {
        Sfx.Confirms(b);
        var accent = Palette.Accent;
        b.AddThemeStyleboxOverride("normal", UiTheme.Shaded(accent, accent.Darkened(0.4f), accent));
        b.AddThemeStyleboxOverride("hover", UiTheme.Shaded(accent.Lightened(0.15f), accent.Darkened(0.25f), Palette.Text));
        b.AddThemeStyleboxOverride("pressed", UiTheme.Shaded(accent.Darkened(0.2f), accent.Darkened(0.5f), accent));
        b.AddThemeStyleboxOverride("hover_pressed", UiTheme.Shaded(accent.Darkened(0.2f), accent.Darkened(0.5f), accent));
        foreach (var key in new[] { "font_color", "font_hover_color", "font_pressed_color" }) b.AddThemeColorOverride(key, Palette.Bg);
        b.AddThemeFontOverride("font", Bold);
        return b;
    }

    /// <summary>
    /// What a toggle shows when it is on: amber (the HUD's colour for what is chosen) filling the button with dark text, or with
    /// `text` false a border of `color` only; a looping production has a green one. Null takes it off. `square`: for the
    /// menus' buttons, which keep their straight corners.
    /// </summary>
    public static void Outline(Button b, Color? color, bool text = true, bool square = false)
    {
        var key = color is Color k ? k.ToHtml() + text + square : "";
        if (b.GetMeta("outline", "").AsString() == key) return;
        b.SetMeta("outline", key);
        if (color is not Color c)
        {
            foreach (var s in new[] { "normal", "hover" }) b.RemoveThemeStyleboxOverride(s);
            foreach (var s in new[] { "font_color", "font_hover_color" }) b.RemoveThemeColorOverride(s);
            return;
        }
        var fill = !square && text && c == Palette.Accent;
        if (!outlines.TryGetValue((c, square, fill), out var boxes))
        {
            boxes = square ? (UiTheme.Box(Palette.Raised, c), UiTheme.Box(Palette.Raised.Lightened(0.08f), c))
                : fill ? (UiTheme.Cut(c, c, UiTheme.ButtonCut, 8, 6), UiTheme.Cut(c.Lightened(0.15f), c, UiTheme.ButtonCut, 8, 6))
                : (UiTheme.Cut(UiTheme.Face, c, UiTheme.ButtonCut, 8, 6), UiTheme.Cut(UiTheme.FaceHover, c, UiTheme.ButtonCut, 8, 6));
            outlines[(c, square, fill)] = boxes;
        }
        b.AddThemeStyleboxOverride("normal", boxes.Normal);
        b.AddThemeStyleboxOverride("hover", boxes.Hover);
        if (!text) return;
        var ink = fill ? UiTheme.TextOnAmber : c;
        b.AddThemeColorOverride("font_color", ink);
        b.AddThemeColorOverride("font_hover_color", ink);
    }

    /// <summary>A check box in the HUD's colors, never focused.</summary>
    public static CheckBox Check(string text, bool on, Action<bool> toggled, string tip = "", int size = UiTheme.FontSize, Color? color = null)
    {
        var c = new CheckBox { Text = text, ButtonPressed = on, TooltipText = tip, FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(0, 40) };
        if (size != UiTheme.FontSize) c.AddThemeFontSizeOverride("font_size", size);
        // The theme draws buttons, and a check box would take their box and their amber pressed state.
        foreach (var key in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled", "focus" }) c.AddThemeStyleboxOverride(key, NoBox);
        foreach (var key in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color" }) c.AddThemeColorOverride(key, color ?? Palette.Text);
        c.AddThemeIconOverride("unchecked", Unchecked);
        c.AddThemeIconOverride("checked", Checked);
        c.Toggled += v => toggled(v);
        return c;
    }

    static readonly Texture2D Unchecked = CheckIcon(false), Checked = CheckIcon(true);

    /// <summary>A check box's box, seen on a dark panel: grey outline when off, amber with a dark tick when on.</summary>
    static Texture2D CheckIcon(bool on)
    {
        const int n = 18;
        var img = Image.CreateEmpty(n, n, false, Image.Format.Rgba8);
        img.Fill(on ? Palette.Accent : Palette.Muted);
        img.FillRect(new Rect2I(1, 1, n - 2, n - 2), on ? Palette.Accent : Palette.Raised);
        if (on)
        {
            // The tick: down from (4, 9) to (7, 12), then up to (13, 6), two pixels thick.
            for (var i = 0; i <= 3; i++) img.FillRect(new Rect2I(4 + i, 9 + i, 2, 2), Palette.Bg);
            for (var i = 0; i <= 6; i++) img.FillRect(new Rect2I(7 + i, 12 - i, 2, 2), Palette.Bg);
        }
        return ImageTexture.CreateFromImage(img);
    }

    public static Label Tip(string text)
    {
        const int size = 14, widest = 380;
        var l = Text(text, Palette.Text, size, wrap: true);
        var font = UiTheme.Hud().DefaultFont ?? ThemeDB.FallbackFont;
        var longest = text.Split('\n').Max(line => font.GetStringSize(line, HorizontalAlignment.Left, -1, size).X);
        l.AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled;
        l.CustomMinimumSize = new Vector2(Math.Min(widest, longest + 8), 0);
        return l;
    }

    /// <summary>A scrolled area as tall as its content, up to `max` pixels.</summary>
    public static ScrollContainer Scroll(Control content)
    {
        var s = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = false };
        // A scrolled child keeps its minimum width unless it expands.
        content.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        s.AddChild(content);
        return s;
    }

    public static void Fit(ScrollContainer s, double max)
    {
        if (s.GetChildCount() == 0) return;
        var h = Math.Min(s.GetChild<Control>(0).GetCombinedMinimumSize().Y, (float)Math.Max(0, max));
        if (s.CustomMinimumSize.Y != h) s.CustomMinimumSize = new Vector2(0, h);
    }

    /// <summary>Brings `box`'s children in line with `parts`: kept and updated while the keys match, made anew from the first that differs.</summary>
    public static void Sync(Container box, IReadOnlyList<Part> parts)
    {
        var kids = box.GetChildren();
        var i = 0;
        for (; i < parts.Count && i < kids.Count; i++)
        {
            if (kids[i].GetMeta("part", "").AsString() != parts[i].Key) break;
            parts[i].Update?.Invoke((Control)kids[i]);
        }
        for (var k = i; k < kids.Count; k++)
        {
            box.RemoveChild(kids[k]);
            kids[k].QueueFree();
        }
        for (; i < parts.Count; i++)
        {
            var c = parts[i].Make();
            c.SetMeta("part", parts[i].Key);
            box.AddChild(c);
            parts[i].Update?.Invoke(c);
        }
    }

    /// <summary>A line of text, wrapped unless `wrap` is off; lines of another look do not share nodes.</summary>
    public static Part TextPart(string text, Color? color = null, int size = UiTheme.FontSize, bool bold = false, bool wrap = true)
    {
        var c = color ?? Palette.Text;
        return new Part($"text:{c.ToHtml()}:{size}:{bold}:{wrap}", () => Text("", c, size, bold, wrap), n => ((Label)n).Text = text);
    }

    /// <summary>Spans side by side on one line: (text, color, bold).</summary>
    public static Part SpansPart(int size, params (string Text, Color Color, bool Bold)[] spans)
    {
        var key = "spans:" + size + string.Concat(spans.Select(s => $":{s.Color.ToHtml()}{s.Bold}"));
        return new Part(key, () =>
        {
            var row = Row(size * 3 / 5);
            foreach (var s in spans) row.AddChild(Text("", s.Color, size, s.Bold));
            return row;
        }, n =>
        {
            for (var i = 0; i < spans.Length; i++) n.GetChild<Label>(i).Text = spans[i].Text;
        });
    }

    /// <summary>A hull or shield bar: 8 pixels, a little room above and more below.</summary>
    public static Part BarPart(double ratio, Color color) => new($"bar:{color.ToHtml()}", () =>
    {
        var m = Ignore(new MarginContainer());
        m.AddThemeConstantOverride("margin_top", 4);
        m.AddThemeConstantOverride("margin_bottom", 8);
        m.AddChild(Bar(color, 8));
        return m;
    }, n => n.GetChild<ProgressBar>(0).Value = Math.Clamp(ratio, 0, 1));

    public static Part GaugePart(string name, double value, double max, Color color, string? text = null) => new($"gauge:{color.ToHtml()}", () =>
    {
        var m = Ignore(new MarginContainer());
        m.AddThemeConstantOverride("margin_bottom", 4);
        m.AddChild(Bar(color.Darkened(0.45f), 18));
        var row = Row(8);
        var left = row.Add(Text("", Palette.Text, 12));
        left.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        row.AddChild(Text("", Palette.Text, 12));
        var pad = Ignore(new MarginContainer());
        pad.AddThemeConstantOverride("margin_left", 7);
        pad.AddThemeConstantOverride("margin_right", 7);
        pad.AddChild(row);
        m.AddChild(pad);
        return m;
    }, n =>
    {
        n.GetChild<ProgressBar>(0).Value = max > 0 ? Math.Clamp(value / max, 0, 1) : 0;
        var row = n.GetChild(1).GetChild(0);
        row.GetChild<Label>(0).Text = name;
        row.GetChild<Label>(1).Text = text ?? $"{N(value)} / {N(max)}";
    });

    /// <summary>A flat bar `height` pixels high, from 0 to 1, in `color` over the darkest of the panels.</summary>
    public static ProgressBar Bar(Color color, int height)
    {
        var bar = new ProgressBar { ShowPercentage = false, MaxValue = 1, Step = 0, CustomMinimumSize = new Vector2(0, height), MouseFilter = Control.MouseFilterEnum.Ignore };
        var fill = UiTheme.Box(color, color, pad: 0);
        fill.SetContentMarginAll(0);
        var bg = UiTheme.Box(Palette.Bg, Palette.Bg, pad: 0);
        bg.SetContentMarginAll(0);
        bar.AddThemeStyleboxOverride("fill", fill);
        bar.AddThemeStyleboxOverride("background", bg);
        return bar;
    }

    public static Part GapPart(int px) => new($"gap:{px}", () => Ignore(new Control { CustomMinimumSize = new Vector2(0, px) }));
}

/// <summary>
/// A button holding labels instead of one text, sized to them: the web HUD's buttons with a
/// name and smaller lines (small) under it or beside it. Disabled, every line turns grey;
/// marked (a pressed toggle), the first line turns amber.
/// </summary>
public partial class LabelButton : Button
{
    readonly BoxContainer box;
    readonly List<Color> colors = [];
    readonly int padX, padY;
    /// <summary>Size the button keeps at least, whatever its labels.</summary>
    public Vector2 MinSize;
    public bool Marked;

    public LabelButton() : this(true, 8, 4) { }

    public LabelButton(bool vertical, int padX, int padY)
    {
        this.padX = padX;
        this.padY = padY;
        FocusMode = FocusModeEnum.None;
        box = vertical ? new VBoxContainer() : new HBoxContainer();
        box.Alignment = BoxContainer.AlignmentMode.Center;
        box.MouseFilter = MouseFilterEnum.Ignore;
        box.AddThemeConstantOverride("separation", vertical ? 0 : 6);
        box.SetAnchorsPreset(LayoutPreset.FullRect);
        box.OffsetLeft = padX;
        box.OffsetRight = -padX;
        box.OffsetTop = padY;
        box.OffsetBottom = -padY;
        AddChild(box);
        box.MinimumSizeChanged += Fit;
    }

    public Label Add(string text, Color color, int size = UiTheme.FontSize, bool wrap = false)
    {
        var l = HudKit.Text(text, color, size, wrap: wrap);
        l.VerticalAlignment = VerticalAlignment.Center;
        colors.Add(color);
        box.AddChild(l);
        Fit();
        return l;
    }

    public override GodotObject _MakeCustomTooltip(string forText) => HudKit.Tip(forText);

    public Label Line(int i) => box.GetChild<Label>(i);

    /// <summary>A control after the lines, in their box: an insignia beside a name.</summary>
    public void Append(Control c)
    {
        box.AddChild(c);
        Fit();
    }

    /// <summary>The `i`-th thing in the box, a line or what Append put there.</summary>
    public T Item<T>(int i) where T : Control => box.GetChild<T>(i);

    TextureRect? icon;

    /// <summary>A picture left of the lines, in a slot of its own, its pixels kept sharp: what the button makes.</summary>
    public void SetIcon(Texture2D? texture)
    {
        if (icon is null)
        {
            if (texture is null) return;
            icon = new TextureRect
            {
                StretchMode = TextureRect.StretchModeEnum.KeepCentered,
                TextureFilter = TextureFilterEnum.Nearest,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            icon.SetAnchorsPreset(LayoutPreset.LeftWide);
            icon.OffsetLeft = padX;
            icon.OffsetRight = padX + Render.Assets.IconSize;
            AddChild(icon);
            box.OffsetLeft = padX + IconRoom;
        }
        icon.Texture = texture;
        Fit();
    }

    public bool Compact { get; private set; }
    Label? badge;

    public void SetTop(Control picture)
    {
        Compact = true;
        Line(0).Visible = false;
        picture.MouseFilter = MouseFilterEnum.Ignore;
        picture.SetAnchorsPreset(LayoutPreset.TopWide);
        picture.OffsetTop = picture is GlyphIcon ? 11 : 1;
        picture.OffsetBottom = Render.Assets.IconSize + 1;
        AddChild(picture);
        box.OffsetTop = Render.Assets.IconSize;
        box.OffsetBottom = -1;
        badge = HudKit.Text("", Palette.Text, 11);
        badge.HorizontalAlignment = HorizontalAlignment.Right;
        badge.SetAnchorsPreset(LayoutPreset.TopWide);
        badge.OffsetRight = -4;
        badge.AddThemeConstantOverride("outline_size", 4);
        badge.AddThemeColorOverride("font_outline_color", UiTheme.Ink);
        AddChild(badge);
        Fit();
    }

    public void SetBadge(string text)
    {
        if (badge is not null && badge.Text != text) badge.Text = text;
    }

    public Control? Face { get; private set; }

    public void SetFace(Control face, int side)
    {
        Face = face;
        face.SetAnchorsPreset(LayoutPreset.CenterLeft);
        face.OffsetLeft = padX;
        face.OffsetRight = padX + side;
        face.OffsetTop = -side / 2f;
        face.OffsetBottom = side / 2f;
        AddChild(face);
        box.OffsetLeft = padX + side + 10;
    }

    /// <summary>The width a picture takes left of the lines, with the gap after it.</summary>
    public const int IconRoom = Render.Assets.IconSize + 6;

    /// <summary>The color a line has while the button is enabled.</summary>
    public void SetColor(int line, Color c) => colors[line] = c;

    /// <summary>Refused only for want of credits: its price line stays readable, in red.</summary>
    public bool Poor;

    /// <summary>
    /// What the price line says: the detail, or the short reason it is refused. Short of credits,
    /// the price still shows, in red: how far off it is matters.
    /// </summary>
    public string PriceLine(Result r, string detail)
    {
        Poor = !r.Ok && r.Reason == "Crédits insuffisants";
        return r.Ok || Poor ? detail : HudKit.ShortReason(r.Reason);
    }

    /// <summary>Shows the state: disabled (grey, faded), marked, and each line's color.</summary>
    public void Paint()
    {
        var off = Disabled;
        Modulate = off ? new Color(1, 1, 1, 0.7f) : Colors.White;
        for (var i = 0; i < colors.Count; i++)
        {
            HudKit.Paint(Line(i), off ? (Poor && i == 1 ? Palette.Danger : Palette.Muted) : i == 0 && Marked ? Palette.Accent : colors[i]);
        }
    }

    void Fit()
    {
        var m = box.GetCombinedMinimumSize();
        if (icon is not null) m = new Vector2(m.X + IconRoom, Math.Max(m.Y, Render.Assets.IconSize));
        if (Compact)
        {
            if (CustomMinimumSize != MinSize) CustomMinimumSize = MinSize;
            return;
        }
        var size = new Vector2(Math.Max(MinSize.X, m.X + 2 * padX), Math.Max(MinSize.Y, m.Y + 2 * padY));
        if (CustomMinimumSize != size) CustomMinimumSize = size;
    }
}
