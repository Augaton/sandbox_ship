// The menu in a game, the same in a battle alone or over the network and on the galaxy map: its
// header says where the game stands, a column on the left picks what the right shows (the game,
// the options page by page, the help, leaving), its foot lists the keys. What each context does is theirs
// (Hud.PauseMenu, GalaxyHud.GameMenu): they hand it the entries, each with the confirmation it
// had before; the options are the main menu's own pages (OptionsPage).
using Godot;
using SandboxShip.Core;
using static SandboxShip.Ui.HudKit;

namespace SandboxShip.Ui;

public static class GameMenu
{
    public enum Section { Game, Settings, Help, Leave }

    /// <summary>The section shown last: the menu opens on it again.</summary>
    public static Section Shown { get; set; }

    /// <summary>
    /// An action of the menu: its button, a line on what it does, and what it does. `Off`, when it cannot be done now: the
    /// reason, in place of the line and in the button's tooltip, the button grey.
    /// </summary>
    public sealed record Entry(string Label, string About, Action? Act, string? Off = null, bool Danger = false);

    /// <summary>Saving under a name: the one offered, and `Do` (false if it fails); `Do` null when it cannot, `Off` says why.</summary>
    public sealed record Save(Func<string> DefaultName, Func<string, bool>? Do, string? Off);

    /// <summary>
    /// What a context gives the menu. `Note`: a line under the header (the network's, where the game goes on). `Keys`: the foot.
    /// `InBattle`: which keys the options show, the battle's or the galaxy map's; `Toast` says how a save went. `Focusable`: the buttons take the
    /// keyboard (not in a battle over the network, where Space pauses it for everyone).
    /// </summary>
    public sealed record Spec(string Title, string Context, string? Note, Action Resume, Save Save, IReadOnlyList<Entry> Game, IReadOnlyList<Entry> Help,
        IReadOnlyList<Entry> Leave, bool InBattle, Action<string> Toast, IReadOnlyList<(string Key, string What)> Keys, bool Focusable);

    const int Wide = 940, Side = 236;

    public static PanelContainer Panel(Spec m)
    {
        var focus = m.Focusable ? Control.FocusModeEnum.All : Control.FocusModeEnum.None;
        var p = HudKit.Panel(0, 0);
        // The options' look: its switches and chips, and a ring on the focused button.
        p.Theme = Menu.Screens;
        var screen = ((SceneTree)Engine.GetMainLoop()).Root.GetVisibleRect().Size;
        var bodyHeight = Math.Clamp(screen.Y - 194, 336, 506);
        var box = Column(0);
        box.CustomMinimumSize = new Vector2(Math.Min(Wide, screen.X - 40), 0);
        p.AddChild(box);

        // Header: the title, and where the game stands.
        var head = Row(16);
        var title = Text(m.Title, size: 22, bold: true);
        head.AddChild(title);
        var context = Text(m.Context, Palette.Muted, 13);
        context.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        context.HorizontalAlignment = HorizontalAlignment.Right;
        context.VerticalAlignment = VerticalAlignment.Center;
        context.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        head.AddChild(context);
        box.AddChild(Margined(head, 22, 16));
        if (m.Note is not null) box.AddChild(Margined(Text(m.Note, Palette.Accent, 13, wrap: true), 22, 0, bottom: 12));
        box.AddChild(Line());

        // Body: the column of sections, then what the section shows.
        var body = Row(0);
        box.AddChild(body);
        var nav = Column(8);
        // On a short screen, the options' pages make it longer than the menu: it scrolls, its bar taken from its own width.
        nav.CustomMinimumSize = new Vector2(Side - 16, bodyHeight - 36);
        var navScroll = Scroll(Margined(nav, 20, 18));
        navScroll.FollowFocus = true;
        navScroll.CustomMinimumSize = new Vector2(Side + 40, bodyHeight);
        body.AddChild(navScroll);
        body.AddChild(new ColorRect { Color = Palette.Line, CustomMinimumSize = new Vector2(1, 0), MouseFilter = Control.MouseFilterEnum.Ignore });
        var pane = Column(10);
        // The same width whatever the section shows.
        pane.CustomMinimumSize = new Vector2(Math.Min(Wide, screen.X - 40) - Side - 53, 0);
        pane.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        body.AddChild(Margined(pane, 26, 18));

        var buttons = new Dictionary<Section, Button>();
        var pages = Column(0);
        var tabs = new Dictionary<Options.Page, Button>();
        void Show(Section s)
        {
            Shown = s;
            foreach (var (key, b) in buttons) Outline(b, key == s ? Palette.Accent : null, square: true);
            pages.Visible = s == Section.Settings;
            foreach (var (key, b) in tabs) b.ThemeTypeVariation = key == Options.Shown ? Menu.TabOn : Menu.Tab;
            foreach (var c in pane.GetChildren()) c.QueueFree();
            Fill(pane, m, s, bodyHeight - 36, focus);
        }
        Button Nav(string label, Action act, Section? section = null, bool danger = false)
        {
            var b = Button(label, act, "", 44);
            b.Alignment = HorizontalAlignment.Left;
            b.FocusMode = focus;
            b.AccessibilityName = label;
            if (danger) foreach (var key in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" }) b.AddThemeColorOverride(key, Palette.Danger);
            if (section is { } s) buttons[s] = b;
            nav.AddChild(b);
            return b;
        }
        var resume = Primary(Button("Reprendre", m.Resume, "", 44));
        resume.Alignment = HorizontalAlignment.Left;
        resume.FocusMode = focus;
        resume.AccessibilityName = "Reprendre";
        nav.AddChild(resume);
        if (Options.Pages(true).All(p => p.Page != Options.Shown)) Options.Shown = Options.Page.Game;
        foreach (var (s, label) in new[] { (Section.Game, "Partie"), (Section.Settings, "Options"), (Section.Help, "Aide") })
        {
            Nav(label, () => Show(s), s);
            if (s != Section.Settings) continue;
            nav.AddChild(pages);
            foreach (var (page, name) in Options.Pages(true))
            {
                var tab = tabs[page] = Button(name, () =>
                {
                    Options.Shown = page;
                    Show(Section.Settings);
                }, "", 32);
                (tab.Alignment, tab.FocusMode, tab.AccessibilityName) = (HorizontalAlignment.Left, focus, name);
                pages.AddChild(tab);
            }
        }
        nav.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });
        Nav("Quitter la partie…", () => Show(Section.Leave), Section.Leave, danger: true);
        Show(Shown);

        // Foot: the keys.
        box.AddChild(Line());
        var keys = Row(22);
        foreach (var (key, what) in m.Keys)
        {
            var k = Row(6);
            k.AddChild(Text(key, size: 12, bold: true));
            k.AddChild(Text(what, Palette.Muted, 12));
            keys.AddChild(k);
        }
        box.AddChild(Margined(keys, 22, 12));
        if (m.Focusable) resume.CallDeferred(Control.MethodName.GrabFocus);
        return p;
    }

    /// <summary>The right of the menu for one section.</summary>
    static void Fill(VBoxContainer pane, Spec m, Section section, float height, Control.FocusModeEnum focus)
    {
        if (section == Section.Settings)
        {
            var page = new OptionsPage(Options.Shown, m.Focusable, false, m.InBattle ? Bindings.Where.Battle : Bindings.Where.Galaxy) { CustomMinimumSize = new Vector2(0, height) };
            pane.AddChild(page);
            return;
        }
        var content = Column(14);
        var scroll = Scroll(Margined(content, 0, 0, right: 14));
        scroll.CustomMinimumSize = new Vector2(0, height);
        scroll.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        pane.AddChild(scroll);
        switch (section)
        {
            case Section.Game:
                content.AddChild(SaveRow(m, focus));
                foreach (var e in m.Game) content.AddChild(EntryRow(e, focus));
                break;
            case Section.Help:
                foreach (var e in m.Help) content.AddChild(EntryRow(e, focus));
                break;
            case Section.Leave:
                foreach (var e in m.Leave) content.AddChild(EntryRow(e, focus));
                break;
        }
    }

    /// <summary>An action: its button on the left, what it does (or why it cannot be done) beside it.</summary>
    static Control EntryRow(Entry e, Control.FocusModeEnum focus)
    {
        var row = Row(16);
        var b = Button(e.Label, e.Act, e.Off ?? "", 44);
        b.CustomMinimumSize = new Vector2(236, 44);
        b.Alignment = HorizontalAlignment.Left;
        b.FocusMode = focus;
        b.AccessibilityName = e.Label;
        b.Disabled = e.Off is not null || e.Act is null;
        if (e.Danger) foreach (var key in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" }) b.AddThemeColorOverride(key, Palette.Danger);
        row.AddChild(b);
        var about = Para(e.Off ?? e.About, Palette.Muted, 13, 270);
        about.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        row.AddChild(about);
        return row;
    }

    /// <summary>Saving under a name: a line for it, then the button; `Resume` once it is done.</summary>
    static Control SaveRow(Spec m, Control.FocusModeEnum focus)
    {
        var save = m.Save;
        var column = Column(6);
        var row = Row(8);
        var off = save.Do is null;
        var name = new LineEdit
        {
            Text = off ? "" : save.DefaultName(), MaxLength = Sim.BattleSaves.MaxName, CustomMinimumSize = new Vector2(240, 44), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Editable = !off,
            AccessibilityName = "Nom de la sauvegarde", TooltipText = save.Off ?? "", FocusMode = off ? Control.FocusModeEnum.None : Control.FocusModeEnum.All,
        };
        void Do()
        {
            var ok = save.Do!(name.Text);
            m.Toast(ok ? $"Sauvegardée : {(name.Text.Trim().Length > 0 ? name.Text.Trim() : save.DefaultName())}" : "Sauvegarde impossible");
            if (ok) m.Resume();
        }
        name.TextSubmitted += _ => Do();
        row.AddChild(name);
        var button = Button("Sauvegarder", Do, save.Off ?? "", 44);
        button.FocusMode = focus;
        button.AccessibilityName = "Sauvegarder";
        button.Disabled = off;
        row.AddChild(button);
        column.AddChild(row);
        column.AddChild(Para(save.Off ?? "Garde la partie telle qu'elle est, sous ce nom, pour la reprendre plus tard.", Palette.Muted, 13, 520));
        return column;
    }

    static ColorRect Line() => new() { Color = Palette.Line, CustomMinimumSize = new Vector2(0, 1), MouseFilter = Control.MouseFilterEnum.Ignore };

    static MarginContainer Margined(Control c, int x, int y, int? right = null, int? bottom = null)
    {
        var m = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        m.AddThemeConstantOverride("margin_left", x);
        m.AddThemeConstantOverride("margin_right", right ?? x);
        m.AddThemeConstantOverride("margin_top", y);
        m.AddThemeConstantOverride("margin_bottom", bottom ?? y);
        m.AddChild(c);
        return m;
    }
}
