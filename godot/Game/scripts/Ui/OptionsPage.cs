// A page of the options as it shows, on the main menu's screen and in a game's menu: a row a
// setting, and beside them what the one pointed at or focused does, its picture and its default.
// The keys have a page of their own (KeysEditor).
using Godot;
using SandboxShip.Core;

namespace SandboxShip.Ui;

public sealed partial class OptionsPage : VBoxContainer
{
    /// <summary>Width of the controls, the same on every row; and of what a name keeps at least.</summary>
    const int ControlWidth = 310, NameWidth = 110;

    /// <summary>The menu's panel is this wide or more for the picture, or the drawn keyboard, to fit beside or over the rows.</summary>
    public const float RoomyFrom = 1000;

    sealed record Row(Setting Setting, PanelContainer Face, Label Why, Button Back);

    readonly List<Row> rows = [];
    Setting? shown;
    readonly OptionPicture picture = new();
    readonly Label title = UiTheme.Text("", size: 18), about = Words("", 14), byDefault = Words("", 13);
    /// <summary>What the setting does, under the rows, where there is no room beside them.</summary>
    readonly Label line = Words("", 13);
    readonly Control? aside;
    readonly KeysEditor? keys;
    /// <summary>What takes the window back as it was, while its new mode or size waits for a yes.</summary>
    readonly Stack<Action> undo = new();
    KeepDisplay? asking;

    /// <summary>Everything on the page back to its default, and back again. The menu puts it in its footer.</summary>
    public ResetBar Bar { get; }

    /// <summary>
    /// `inGame`: the place whose keys the page of keys shows, and the page keeps its own reset button; none on the main menu.
    /// `focusable`: reachable with the keyboard; not in a battle over the network, where Space and Enter stay the game's.
    /// </summary>
    public OptionsPage(Options.Page page, bool focusable, bool roomy, Bindings.Where? inGame = null)
    {
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        SizeFlagsVertical = SizeFlags.ExpandFill;
        AddThemeConstantOverride("separation", 12);
        // Three lines, the most a setting needs beside the button of a game's menu: the rows do not move from one to the next.
        line.CustomMinimumSize = new Vector2(120, 56);
        line.VerticalAlignment = VerticalAlignment.Center;
        if (page == Options.Page.Keys)
        {
            keys = new KeysEditor(inGame, focusable);
            AddChild(keys);
            Bar = new ResetBar(Options.NameOf(page), focusable, () => Settings.Current.Keys.Count > 0, () =>
            {
                var old = new Dictionary<string, Bindings.Combo>(Settings.Current.Keys);
                keys.SetAll(new Dictionary<string, Bindings.Combo>());
                return () => keys.SetAll(old);
            });
            keys.Changed += Bar.Refresh;
        }
        else
        {
            var make = new SettingMaker(focusable, Picked, () =>
            {
                if (IsInstanceValid(this) && !IsQueuedForDeletion()) Refresh();
            });
            Bar = new ResetBar(Options.NameOf(page), focusable, () => rows.Any(r => r.Setting.Changed()), () =>
            {
                var back = rows.Where(r => r.Setting.Changed()).Select(r => r.Setting.Keep()).ToList();
                foreach (var r in rows) if (r.Setting.Changed()) r.Setting.Reset();
                return () => back.ForEach(put => put());
            });
            var split = HudKit.Row(24);
            split.SizeFlagsVertical = SizeFlags.ExpandFill;
            AddChild(split);
            var list = new VBoxContainer();
            list.AddThemeConstantOverride("separation", 0);
            foreach (var (head, settings) in Options.Groups(page, make))
            {
                if (head.Length > 0) list.AddChild(Pad(UiTheme.Text(head, Palette.Muted, 13), 10, rows.Count > 0 ? 18 : 0, 10, 4));
                foreach (var setting in settings) list.AddChild(Make(setting, focusable));
            }
            var scroll = HudKit.Scroll(Pad(list, 0, 0, 8, 0));
            scroll.FollowFocus = true;
            scroll.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            split.AddChild(scroll);
            aside = Aside();
            split.AddChild(aside);
            Look(rows[0].Setting);
        }
        if (inGame is null)
        {
            AddChild(line);
            Roomy(roomy);
        }
        else
        {
            // In a game's menu, the line and the button share the foot of the page.
            var foot = HudKit.Row(16);
            line.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            foot.AddChild(line);
            foot.AddChild(Bar);
            AddChild(foot);
            Roomy(false);
        }
        Refresh();
    }

    /// <summary>Whether there is room beside the rows for the picture, or over the keys for the keyboard.</summary>
    public void Roomy(bool roomy)
    {
        if (aside is not null) aside.Visible = roomy;
        keys?.Roomy(roomy);
        line.Visible = !roomy && keys is null || Bar.GetParent() == line.GetParent();
    }

    static Label Words(string text, int size)
    {
        var l = UiTheme.Text(text, size == 13 ? Palette.Muted : null, size);
        l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        return l;
    }

    static MarginContainer Pad(Control c, int left, int top, int right, int bottom)
    {
        var m = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
        m.AddThemeConstantOverride("margin_left", left);
        m.AddThemeConstantOverride("margin_top", top);
        m.AddThemeConstantOverride("margin_right", right);
        m.AddThemeConstantOverride("margin_bottom", bottom);
        m.AddChild(c);
        return m;
    }

    VBoxContainer Aside()
    {
        var box = HudKit.Column(10);
        box.CustomMinimumSize = new Vector2(OptionPicture.W, 0);
        title.AddThemeFontOverride("font", Menu.Bold);
        title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        foreach (var part in new Control[] { picture, title, about, byDefault }) box.AddChild(part);
        return box;
    }

    static StyleBoxFlat Face(Color bg) => new()
    {
        BgColor = bg, BorderColor = Palette.Line with { A = 0.7f }, BorderWidthBottom = 1,
        ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 6, ContentMarginBottom = 6,
    };

    static readonly StyleBoxFlat Plain = Face(Colors.Transparent), Lit = Face(Palette.Raised);

    /// <summary>A setting's row: its name, and why it cannot change if so; the arrow back to its default once changed; its control.</summary>
    PanelContainer Make(Setting setting, bool focusable)
    {
        var face = new PanelContainer { MouseFilter = MouseFilterEnum.Pass, CustomMinimumSize = new Vector2(0, 50) };
        var parts = HudKit.Row(8);
        face.AddChild(parts);
        var words = HudKit.Column(0);
        words.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        words.CustomMinimumSize = new Vector2(NameWidth, 0);
        var name = UiTheme.Text(setting.Name);
        name.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        words.AddChild(name);
        var why = UiTheme.Text("", Palette.Muted, 12);
        why.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        words.AddChild(why);
        parts.AddChild(words);
        // Its place is kept when there is nothing to undo.
        var slot = HudKit.Ignore(new CenterContainer { CustomMinimumSize = new Vector2(28, 0) });
        var back = new BackButton
        {
            FocusMode = focusable ? FocusModeEnum.All : FocusModeEnum.None, TooltipText = "Remettre par défaut", AccessibilityName = $"{setting.Name} : remettre par défaut",
        };
        back.Pressed += () =>
        {
            // The button goes with the change: the setting takes the keyboard from it.
            if (back.HasFocus()) Focusable(setting.Control)?.GrabFocus(!back.HasFocus(true));
            setting.Reset();
        };
        slot.AddChild(back);
        parts.AddChild(slot);
        var held = HudKit.Row(0);
        held.CustomMinimumSize = new Vector2(ControlWidth, 0);
        held.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        held.AddChild(setting.Control);
        parts.AddChild(held);
        face.MouseEntered += () => Look(setting);
        foreach (var c in Controls(face)) c.FocusEntered += () => Look(setting);
        rows.Add(new Row(setting, face, why, back));
        return face;
    }

    static IEnumerable<Control> Controls(Node n) => n.GetChildren().OfType<Control>().SelectMany(c => Controls(c).Prepend(c));

    static Control? Focusable(Control c) => Controls(c).Prepend(c).FirstOrDefault(x => x.FocusMode == FocusModeEnum.All && x is not BaseButton { Disabled: true });

    /// <summary>Says what a setting does, beside the rows or under them, and lights its row.</summary>
    void Look(Setting setting)
    {
        shown = setting;
        foreach (var r in rows) r.Face.AddThemeStyleboxOverride("panel", r.Setting == setting ? Lit : Plain);
        Tell();
    }

    void Tell()
    {
        if (shown is not { } s) return;
        picture.Show(s.Picture);
        title.Text = s.Name;
        about.Text = line.Text = s.About();
        byDefault.Visible = s.Default is not null;
        byDefault.Text = s.Default is { } d ? $"Par défaut : {d()}" : "";
        HudKit.Paint(byDefault, s.Changed() ? Palette.Accent : Palette.Muted);
    }

    /// <summary>Every row as the settings are now: one may light, stop or free another.</summary>
    void Refresh()
    {
        foreach (var (setting, _, why, back) in rows)
        {
            setting.Refresh();
            why.Text = setting.Off() ?? "";
            why.Visible = why.Text.Length > 0;
            back.Visible = setting.Changed();
        }
        Tell();
        Bar.Refresh();
    }

    /// <summary>A setting changed. `back`: it is one the player may not see the result of, and this undoes it.</summary>
    void Picked(Action? back)
    {
        if (back is not null)
        {
            undo.Push(back);
            if (asking is null)
            {
                asking = new KeepDisplay(Bar.Focusable, Answered);
                AddChild(asking);
            }
            else asking.Restart();
        }
        // Until the player says the window is right, the file keeps the one before: a game closed on a black screen opens on the old one.
        if (asking is null) Settings.Current.Save();
        Bar.Forget();
        Refresh();
    }

    void Answered(bool keep)
    {
        var asked = asking;
        Close(keep);
        Refresh();
        asked?.GiveBack();
    }

    /// <summary>The question goes: the window stays as it is, or as it was.</summary>
    void Close(bool keep)
    {
        asking?.QueueFree();
        asking = null;
        while (undo.TryPop(out var back)) if (!keep) back();
        // The page may have been put back whole just before: with the old window, it no longer is.
        if (!keep) Bar.Forget();
        Settings.Current.Save();
    }

    public override void _ExitTree()
    {
        // The page goes with no answer (a battle over the network ends): the window is as it was.
        if (asking is not null) Close(false);
    }

    /// <summary>The arrow turning back that puts a setting to its default.</summary>
    sealed partial class BackButton : Button
    {
        public BackButton()
        {
            CustomMinimumSize = new Vector2(28, 34);
            MouseFilter = MouseFilterEnum.Pass;
            var bare = new StyleBoxEmpty();
            foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed" }) AddThemeStyleboxOverride(state, bare);
            MouseEntered += QueueRedraw;
            MouseExited += QueueRedraw;
        }

        public override void _Draw()
        {
            var ink = IsHovered() ? Palette.Text : Palette.Accent;
            var mid = Size / 2;
            DrawArc(mid, 6, -Mathf.Pi * 0.75f, Mathf.Pi * 0.8f, 20, ink, 1.8f, true);
            var tip = mid + new Vector2(6, 0).Rotated(-Mathf.Pi * 0.75f);
            DrawPolyline([tip + new Vector2(-1, -5), tip, tip + new Vector2(5, 0.5f)], ink, 1.8f, true);
        }
    }
}

/// <summary>
/// The button that puts a page back to its defaults, then, until something else changes, the one
/// that takes it back. `reset` does it and gives what undoes it.
/// </summary>
public sealed partial class ResetBar : HBoxContainer
{
    readonly Label notice = UiTheme.Text("", Palette.Muted, 13);
    readonly Button button;
    readonly string page;
    readonly Func<bool> changed;
    Action? undo;
    bool busy;

    public bool Focusable { get; }

    public ResetBar(string page, bool focusable, Func<bool> changed, Func<Action> reset)
    {
        (this.page, this.changed, Focusable) = (page, changed, focusable);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        AddThemeConstantOverride("separation", 14);
        notice.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        AddChild(notice);
        button = new Button { CustomMinimumSize = new Vector2(0, 40), FocusMode = focusable ? FocusModeEnum.All : FocusModeEnum.None };
        button.Pressed += () =>
        {
            busy = true;
            if (undo is { } back)
            {
                undo = null;
                back();
            }
            else undo = reset();
            busy = false;
            Refresh();
        };
        AddChild(button);
    }

    /// <summary>Something else changed since: there is no going back past it.</summary>
    public void Forget()
    {
        if (!busy) undo = null;
    }

    public void Refresh()
    {
        if (busy) return;
        var done = undo is not null;
        notice.Visible = done;
        notice.Text = $"{page} : tout est par défaut.";
        button.Text = done ? "Annuler" : "Remettre la page par défaut";
        button.Disabled = !done && !changed();
    }
}

/// <summary>
/// Asks whether the window's new mode or size is right, over everything: without an answer in 15
/// seconds, on a screen that may show nothing, it is not. Échap is a no.
/// </summary>
public sealed partial class KeepDisplay : CanvasLayer
{
    const double Wait = 15;
    readonly Label count = UiTheme.Text("", Palette.Muted, 13);
    readonly ColorRect bar = HudKit.ProgressBar();
    readonly Button no, yes;
    readonly Action<bool> answer;
    /// <summary>What had the keyboard before it asked.</summary>
    Control? before;
    double left = Wait;

    public KeepDisplay(bool focusable, Action<bool> answer)
    {
        this.answer = answer;
        Layer = 90;
        var root = new Control { MouseFilter = Control.MouseFilterEnum.Stop, Theme = Menu.Screens };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        var shade = HudKit.Ignore(new ColorRect { Color = Palette.Bg with { A = 0.75f } });
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(shade);
        var center = HudKit.Ignore(new CenterContainer());
        center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(center);
        var panel = HudKit.Panel(24, 24, Palette.Accent);
        center.AddChild(panel);
        var box = HudKit.Column(12);
        box.CustomMinimumSize = new Vector2(400, 0);
        panel.AddChild(box);
        box.AddChild(HudKit.Text("Garder cet affichage ?", size: 20, bold: true));
        box.AddChild(count);
        var track = HudKit.Ignore(new Control { CustomMinimumSize = new Vector2(0, 6) });
        track.AddChild(bar);
        box.AddChild(track);
        var actions = HudKit.Row(8);
        actions.Alignment = BoxContainer.AlignmentMode.End;
        no = HudKit.Button("Revenir", () => this.answer(false));
        yes = HudKit.Primary(HudKit.Button("Garder", () => this.answer(true)));
        foreach (var b in new[] { no, yes })
        {
            b.FocusMode = focusable ? Control.FocusModeEnum.All : Control.FocusModeEnum.None;
            actions.AddChild(b);
        }
        box.AddChild(actions);
        // The keyboard stays on the two buttons, not on the page behind.
        foreach (var (b, other) in new[] { (no, yes), (yes, no) })
            b.FocusNeighborLeft = b.FocusNeighborRight = b.FocusNeighborTop = b.FocusNeighborBottom = b.FocusNext = b.FocusPrevious = b.GetPathTo(other);
    }

    public override void _Ready()
    {
        Tell();
        before = GetViewport().GuiGetFocusOwner();
        // The answer that loses nothing: a key pressed blind does not keep a black screen.
        if (no.FocusMode == Control.FocusModeEnum.All) no.GrabFocus();
    }

    /// <summary>The keyboard goes back to the setting, its outline shown only if a key gave the answer.</summary>
    public void GiveBack()
    {
        if (IsInstanceValid(before) && before.IsInsideTree()) before.GrabFocus(!no.HasFocus(true) && !yes.HasFocus(true));
    }

    /// <summary>Another change while it asks: the time starts again.</summary>
    public void Restart() => left = Wait;

    void Tell()
    {
        var text = $"Sans réponse, l'ancien revient dans {Math.Ceiling(left)} s.";
        if (count.Text != text) count.Text = text;
        HudKit.Fill(bar, left / Wait);
    }

    public override void _Process(double delta)
    {
        left -= delta;
        if (left <= 0) answer(false);
        else Tell();
    }

    public override void _Input(InputEvent ev)
    {
        if (!ev.IsActionPressed("ui_cancel")) return;
        GetViewport().SetInputAsHandled();
        answer(false);
    }
}
