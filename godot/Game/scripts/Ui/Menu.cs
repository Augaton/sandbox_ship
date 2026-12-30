// Main menu: a column on the left over a fight that plays behind it, then every other screen in a
// wide panel that slides out from it, leaving a strip of the fight on its right: the new game's
// lobby (Menu.Lobby.cs), the saves, the options with the keys, the credits. The new game's modes
// (Menu.Modes.cs) take the whole window. Started as a
// port of src/ui/menu.ts; the layout and the backdrop fight are this version's, the screens follow
// the mockup of 2026-12-04 (a trail over each title, two panes, the keys of a screen in its footer).
using System.Globalization;
using Godot;
using SandboxShip.Battle;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;

namespace SandboxShip.Ui;

public partial class Menu : Node
{
    /// <summary>The game's version, as in package.json (which the web version reads at build time).</summary>
    public const string Version = "2.15.0";

    enum Screen { Home, Modes, Lobby, Options, Credits, Multiplayer, Replays, Load, Profile, Codex, Missions }

    /// <summary>Width of the panel: the home column; the other screens', which leaves at least a strip of the fight on its right.</summary>
    const float HomeWidth = 420, Wide = 1150, Strip = 130;
    /// <summary>The panel's padding; on the right, the scroll bar takes the gutter.</summary>
    const float PadX = 56, PadRight = 38, PadTop = 36, PadBottom = 28, Gutter = 14;
    /// <summary>The home veil fades out over this many pixels past the column.</summary>
    const float Fade = 220;
    /// <summary>
    /// A new screen: the panel slides to its width while the content comes in from the left;
    /// its parts fade in one after the other, top to bottom.
    /// </summary>
    const double Slide = 0.28, Rise = 0.22, Stagger = 0.04, StaggerMax = 0.4;
    const float Enter = 28;
    /// <summary>The wide panel's tone, a little bluer than the background.</summary>
    static readonly Color PanelTone = new(13 / 255f, 16 / 255f, 24 / 255f);

    static int NewSeed() => Random.Shared.Next(1, 1_000_000);

    Screen screen;
    Control root = null!, veil = null!, frame = null!;
    VBoxContainer header = null!, body = null!;
    HBoxContainer footer = null!;
    /// <summary>The line over the lobby's footer.</summary>
    Control rule = null!;
    ScrollContainer scroll = null!;
    float width = HomeWidth;
    /// <summary>How far left of its place the content is, sliding in; how much the panel's edge glows amber, fading.</summary>
    float shift, glow;
    Tween? sliding, appearing;
    /// <summary>The buttons of the screen shown: the first one, and those a click rebuilds the screen from.</summary>
    Button? first;
    readonly Dictionary<string, Button> keyed = [];
    /// <summary>The home entry that opened the screen shown: it has the focus again on the way back.</summary>
    string? opener;
    /// <summary>Whether the last input was a key: only then does the focused button show it.</summary>
    bool viaKeys;
    /// <summary>The home screen's line that says what the entry under the pointer or the keys opens.</summary>
    Label? homeHint;

    /// <summary>The fight behind the menu, a new one each time the last one is over.</summary>
    BattleScreen? demo;
    ColorRect curtain = null!;
    HBoxContainer caption = null!;
    Wordmark? logo;
    bool nextRound;
    /// <summary>The scenes behind the choice of a mode: over the fight on that screen alone.</summary>
    ModeStage stage = null!;

    public override void _Ready()
    {
        NewRound();
        var under = new CanvasLayer { Layer = 1 };
        AddChild(under);
        curtain = new ColorRect { Color = Palette.Bg, MouseFilter = Control.MouseFilterEnum.Ignore, Modulate = Colors.Transparent };
        curtain.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        under.AddChild(curtain);

        var ui = new CanvasLayer { Layer = 2 };
        AddChild(ui);
        root = new Control { Theme = Screens };
        Sfx.HoverSounds(root);
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        ui.AddChild(root);
        veil = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        veil.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        veil.Draw += DrawVeil;
        root.AddChild(veil);

        caption = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        caption.AddThemeConstantOverride("separation", 8);
        caption.SetAnchorsPreset(Control.LayoutPreset.BottomRight);
        caption.GrowHorizontal = Control.GrowDirection.Begin;
        caption.GrowVertical = Control.GrowDirection.Begin;
        caption.OffsetLeft = caption.OffsetRight = -24;
        caption.OffsetTop = caption.OffsetBottom = -20;
        root.AddChild(caption);
        Caption();
        stage = new ModeStage { Visible = false };
        root.AddChild(stage);

        // Anchored to the screen's height: whatever its content asks for a moment, it comes back to it.
        frame = new MarginContainer();
        frame.SetAnchorsPreset(Control.LayoutPreset.LeftWide);
        frame.AddThemeConstantOverride("margin_left", (int)PadX);
        frame.AddThemeConstantOverride("margin_top", (int)PadTop);
        frame.AddThemeConstantOverride("margin_right", (int)(PadRight - Gutter));
        frame.AddThemeConstantOverride("margin_bottom", (int)PadBottom);
        root.AddChild(frame);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 18);
        frame.AddChild(column);
        header = new VBoxContainer();
        header.AddThemeConstantOverride("separation", 2);
        column.AddChild(header);
        scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        column.AddChild(scroll);
        var content = new MarginContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        content.AddThemeConstantOverride("margin_right", (int)Gutter);
        scroll.AddChild(content);
        body = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        content.AddChild(body);
        // The footer ends where the content does, short of the scroll bar's gutter.
        var ruled = new MarginContainer();
        ruled.AddThemeConstantOverride("margin_right", (int)Gutter);
        rule = new ColorRect { Color = Palette.Line, CustomMinimumSize = new Vector2(0, 1), MouseFilter = Control.MouseFilterEnum.Ignore };
        ruled.AddChild(rule);
        column.AddChild(ruled);
        var foot = new MarginContainer();
        foot.AddThemeConstantOverride("margin_right", (int)Gutter);
        column.AddChild(foot);
        footer = new HBoxContainer();
        foot.AddChild(footer);
        root.Resized += () =>
        {
            // A window resized: the panel keeps its strip of the fight, unless it is sliding.
            if (sliding is null || !sliding.IsRunning()) width = WidthOf(screen);
            options?.Roomy(WidthOf(screen) >= OptionsPage.RoomyFrom);
            LobbyResized();
            Fit();
            // The modes are laid out for the window's size.
            Callable.From(() =>
            {
                if (screen == Screen.Modes) Rebuild(peek ?? "");
            }).CallDeferred();
        };

        foreach (var l in Remembered()) lobbies[l.Mode] = l;
        var start = Dev.Menu switch
        {
            "new" => Screen.Modes,
            "missions" => Screen.Missions,
            "credits" => Screen.Credits,
            "load" => Screen.Load,
            "options" or "controls" => Screen.Options,
            "multiplayer" or "join" => Screen.Multiplayer,
            "replays" => Screen.Replays,
            "profile" => Screen.Profile,
            "codex" => Screen.Codex,
            "skirmish" => Screen.Lobby,
            var m when m.StartsWith("lobby-", StringComparison.Ordinal) => Screen.Lobby,
            var m when m.StartsWith("options-", StringComparison.Ordinal) => Screen.Options,
            _ => Screen.Home,
        };
        // A page of the options: options-display, options-sound...; the keys', as it was called before.
        if (Dev.Menu == "controls") Options.Shown = Options.Page.Keys;
        if (start == Screen.Options && Enum.TryParse<Options.Page>(Dev.Menu.Replace("options-", ""), true, out var page)) Options.Shown = page;
        if (Briefed is not null) start = Screen.Missions;
        if (start is Screen.Modes or Screen.Lobby or Screen.Missions) opener = "new";
        if (start == Screen.Lobby) DevLobby(Dev.Menu == "skirmish" ? LobbyMode.Skirmish : Enum.Parse<LobbyMode>(Dev.Menu["lobby-".Length..], true));
        start = NetStart(start);
        width = WidthOf(start);
        Show(start);
        Updates.Found += OnNewer;
        TreeExiting += () => Updates.Found -= OnNewer;
        Updates.Check(Main.Instance);
    }

    public override void _Input(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true }) viaKeys = true;
        else if (e is InputEventMouseButton { Pressed: true }) viaKeys = false;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (!e.IsActionPressed("ui_cancel")) return;
        // A choice open over the lobby closes first, its button focused again.
        if (popover is not null)
        {
            GetViewport().SetInputAsHandled();
            ClosePopover(true);
            return;
        }
        // Then the exchange of two starts, waiting for the second.
        if (screen == Screen.Lobby && swapping)
        {
            GetViewport().SetInputAsHandled();
            swapping = false;
            Rebuild("act:swap");
            return;
        }
        if (screen == Screen.Home) return;
        GetViewport().SetInputAsHandled();
        Back();
    }

    public override void _Process(double delta)
    {
        NetTick();
        BriefTick(delta);
        FitSeats();
        // Who fights behind, as long as it keeps clear of the panel.
        // Its minimum size, not its place: a hidden control keeps the size it had.
        caption.Visible = root.Size.X + caption.OffsetRight - caption.GetCombinedMinimumSize().X >= width + 16;
        if (demo is null) return;
        // Hidden by the modes' stage, the fight waits.
        demo.ProcessMode = stage.Covers ? ProcessModeEnum.Disabled : ProcessModeEnum.Inherit;
        demo.DemoInset = width;
        if (demo.DemoOver && !nextRound) CrossRound();
    }

    // The fight behind.

    void NewRound()
    {
        var next = BattleScreen.Create(new BattleOptions { Demo = true, Seed = Random.Shared.Next(1, 1_000_000_000) });
        next.DemoInset = width;
        if (demo is not null)
        {
            demo.ProcessMode = ProcessModeEnum.Disabled;
            demo.QueueFree();
        }
        demo = next;
        AddChild(demo);
        // Under the menu's layers, whatever the order of the children.
        MoveChild(demo, 0);
    }

    /// <summary>The fight is over: the view goes dark, a new one starts, the view comes back.</summary>
    async void CrossRound()
    {
        nextRound = true;
        var dark = CreateTween();
        dark.TweenProperty(curtain, "modulate:a", 1.0, 0.8);
        dark.Parallel().TweenProperty(caption, "modulate:a", 0.0, 0.8);
        await ToSignal(dark, Tween.SignalName.Finished);
        if (!IsInsideTree()) return;
        NewRound();
        Caption();
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        var light = CreateTween();
        light.TweenProperty(curtain, "modulate:a", 0.0, 1.0);
        light.Parallel().TweenProperty(caption, "modulate:a", 1.0, 1.0);
        nextRound = false;
    }

    /// <summary>Who fights behind the menu, at the bottom right, each side in its color.</summary>
    void Caption()
    {
        foreach (var child in caption.GetChildren()) child.QueueFree();
        if (demo is null) return;
        var sides = demo.Opts.Demo && demo.World is { } w ? w.Factions.Values.ToList() : [];
        for (var i = 0; i < sides.Count; i++)
        {
            if (i > 0 && i == sides.Count - 1) caption.AddChild(Shadowed("contre"));
            var color = Palette.SideRgb(sides[i].Id, sides[i].Color);
            caption.AddChild(Picture(Logos.Emblem(sides[i].Race, 1, color), new Vector2(16, 16)));
            caption.AddChild(Shadowed(Factions.Defs[sides[i].Race].Name + (i < sides.Count - 2 ? "," : ""), Palette.Hex(color)));
        }
    }

    /// <summary>Small text that stays readable over the ships passing under it.</summary>
    static Label Shadowed(string text, Color? color = null)
    {
        var l = UiTheme.Text(text, color ?? Palette.Muted, 13);
        l.AddThemeConstantOverride("outline_size", 4);
        l.AddThemeColorOverride("font_outline_color", Palette.Bg);
        return l;
    }

    /// <summary>
    /// The veil under the panel: on the home screen a shade that fades from the left edge into
    /// the fight, with no edge; wider, a panel to read on, its edge flaring amber as it opens.
    /// It goes from one to the other as the panel slides.
    /// </summary>
    void DrawVeil()
    {
        var h = veil.Size.Y;
        var panel = Math.Clamp((width - HomeWidth) / Math.Max(1, WidthOf(Screen.Modes) - HomeWidth), 0, 1);
        var solid = Palette.Bg.Lerp(PanelTone, panel) with { A = 0.9f + 0.05f * panel };
        var clear = solid with { A = 0 };
        var edge = width * panel;
        var fade = Fade * (1 - panel);
        if (edge > 0) veil.DrawRect(new Rect2(0, 0, edge, h), solid);
        if (width + fade > edge + 0.5f) veil.DrawPolygon([new(edge, 0), new(width + fade, 0), new(width + fade, h), new(edge, h)], [solid, clear, clear, solid]);
        if (panel <= 0) return;
        if (glow > 0.01f)
        {
            Color lit = Palette.Accent with { A = 0.5f * glow * panel }, gone = Palette.Accent with { A = 0 };
            veil.DrawPolygon([new(width, 0), new(width + 22, 0), new(width + 22, h), new(width, h)], [lit, gone, gone, lit]);
        }
        veil.DrawLine(new Vector2(width, 0), new Vector2(width, h), Palette.Line.Lerp(Palette.Accent, glow) with { A = (0.6f + 0.4f * glow) * panel }, 1);
    }

    // Screens.

    /// <summary>The panel follows its width, the modes the window's; the veil, and the fight's framing, with it.</summary>
    void Fit()
    {
        frame.OffsetLeft = shift;
        frame.OffsetRight = (screen == Screen.Modes ? root.Size.X : width) + shift;
        veil.QueueRedraw();
    }

    void SetWidth(float w)
    {
        width = w;
        Fit();
    }

    void SetShift(float s)
    {
        shift = s;
        Fit();
    }

    void SetGlow(float g)
    {
        glow = g;
        veil.QueueRedraw();
    }

    float WidthOf(Screen s) => s == Screen.Home ? HomeWidth : Math.Max(HomeWidth, Math.Min(Wide, root.Size.X - Strip));

    /// <summary>How deep a screen is: home, a screen it opens, the lobby past the modes. Going deeper sounds as opening, back as closing.</summary>
    static int Depth(Screen s) => s switch { Screen.Home => 0, Screen.Lobby or Screen.Missions => 2, _ => 1 };

    /// <summary>Esc, or "Retour": from the lobby to the modes, from anywhere else home; the entry that led there has the focus again.</summary>
    void Back()
    {
        if (NetBack()) return;
        if (screen == Screen.Lobby)
        {
            Remember();
            Show(Screen.Modes);
            Settle(keyed.GetValueOrDefault($"mode:{mode}"), 0);
            return;
        }
        if (screen == Screen.Missions)
        {
            peek = "missions";
            Show(Screen.Modes);
            Settle(keyed.GetValueOrDefault("missions"), 0);
            return;
        }
        var from = opener;
        Show(Screen.Home);
        if (from is not null) Settle(keyed.GetValueOrDefault(from), 0);
    }

    /// <summary>The trail's first step: back, screen after screen, to the home screen (leaving a game over the network on the way).</summary>
    void GoHome()
    {
        for (var i = 0; i < 4 && screen != Screen.Home; i++) Back();
    }

    /// <summary>
    /// Shows a screen: the panel slides to its width, its edge flares amber, the content slides and
    /// fades in; at once with calmer motion asked for (the options).
    /// </summary>
    void Show(Screen next, bool animate = true)
    {
        if (animate && Depth(next) != Depth(screen)) Sfx.Play(Depth(next) > Depth(screen) ? Sound.Open : Sound.Close);
        var opening = screen == Screen.Home && next != Screen.Home;
        screen = next;
        // A lobby opens on the player's own seat, its lists at their top.
        (seatShown, swapping, lobbyAt) = (-1, false, default);
        Build();
        var to = WidthOf(next);
        sliding?.Kill();
        var moving = animate && !Settings.Current.ReduceMotion;
        stage.Raise(next == Screen.Modes, moving ? Slide : 0);
        if (moving)
        {
            sliding = CreateTween().SetParallel().SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
            sliding.TweenMethod(Callable.From<float>(SetWidth), width, to, Slide);
            sliding.TweenMethod(Callable.From<float>(SetShift), -Enter, 0f, Slide + 0.12).SetTrans(Tween.TransitionType.Expo);
            if (opening || next != Screen.Home) sliding.TweenMethod(Callable.From<float>(SetGlow), 1f, 0f, 0.7);
            Appear();
        }
        else
        {
            shift = glow = 0;
            SetWidth(to);
        }
        scroll.ScrollVertical = 0;
        Settle(first, 0);
    }

    /// <summary>The parts of the screen fade in one after the other: trail and title, the panes' parts, then the footer.</summary>
    void Appear()
    {
        appearing = CreateTween().SetParallel();
        var i = 0;
        foreach (var part in Parts(header, 0).Concat(Parts(body, 0)).Concat(Parts(footer, 2)))
        {
            part.Modulate = part.Modulate with { A = 0 };
            appearing.TweenProperty(part, "modulate:a", 1.0, Rise).SetDelay(Math.Min(i++ * Stagger, StaggerMax));
        }
        if (i == 0) appearing.Kill();
    }

    public Wordmark? Arrive(double delay)
    {
        Settle(first, 0);
        if (screen != Screen.Home || logo is null) return null;
        sliding?.Kill();
        shift = glow = 0;
        SetWidth(WidthOf(screen));
        appearing?.Kill();
        appearing = CreateTween().SetParallel().SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Sine);
        var plate = logo.GetParent();
        var i = 0;
        foreach (var part in Parts(body, 0).Concat(Parts(footer, 2)).Append(caption))
        {
            part.Modulate = part.Modulate with { A = part == plate ? 1 : 0 };
            if (part != plate) appearing.TweenProperty(part, "modulate:a", 1.0, 0.45).SetDelay(delay + i++ * 0.07);
        }
        return logo;
    }

    /// <summary>The children of a container, those of its columns, grids and panes taken one by one, two levels down.</summary>
    static IEnumerable<Control> Parts(Control container, int depth)
    {
        foreach (var child in container.GetChildren().OfType<Control>())
        {
            if (depth < 2 && (child is VBoxContainer or GridContainer || child.HasMeta(PanesMeta)))
            {
                foreach (var part in Parts(child, depth + 1)) yield return part;
            }
            else yield return child;
        }
    }

    /// <summary>Fills the header, the body and the footer for the screen shown.</summary>
    void Build()
    {
        // A screen rebuilt shows at once: what was fading in is gone.
        appearing?.Kill();
        ClosePopover(false);
        foreach (var part in new Control[] { header, body, footer })
        {
            foreach (var child in part.GetChildren())
            {
                part.RemoveChild(child);
                child.QueueFree();
            }
        }
        first = null;
        keyed.Clear();
        options = null;
        (mapPlate, seatList, ruleList, chatRoom) = (null, null, null, null);
        homeHint = null;
        logo = null;
        // The home screen spaces its parts its own way; every screen starts from here.
        Dress(screen == Screen.Lobby);
        switch (screen)
        {
            case Screen.Home: Home(); break;
            case Screen.Modes: ModesScreen(); break;
            case Screen.Lobby: LobbyScreen(); break;
            case Screen.Missions: MissionsScreen(); break;
            case Screen.Multiplayer: MultiplayerScreen(); break;
            case Screen.Options: OptionsScreen(); break;
            case Screen.Replays: ReplaysScreen(); break;
            case Screen.Profile: ProfileScreen(); break;
            case Screen.Load: LoadScreen(); break;
            case Screen.Codex:
                Titled("Codex", "Qui bat qui : chaque classe, ses armes et ses contres.");
                // It fills the panel, and scrolls its list and its detail each on its own.
                body.AddChild(new Codex(Faction.Klaed, true, Dev.Codex));
                Footer(("Échap", "retour"));
                break;
            case Screen.Credits:
                Titled("Crédits");
                body.AddChild(CreditsPage());
                Footer(("Échap", "retour"));
                break;
        }
        header.Visible = header.GetChildCount() > 0;
        rule.GetParent<Control>().Visible = screen == Screen.Lobby;
    }

    Control CreditsPage()
    {
        var page = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        page.AddThemeConstantOverride("separation", 26);
        var grid = new GridContainer { Columns = WidthOf(Screen.Credits) >= 900 ? 2 : 1, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 40);
        grid.AddThemeConstantOverride("v_separation", 22);
        foreach (var line in Credits.All)
        {
            var block = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            block.AddThemeConstantOverride("separation", 0);
            var role = Faced(UiTheme.Text(line.Role, Palette.Accent), 15, UiTheme.HeaderFace);
            role.Uppercase = true;
            block.AddChild(role);
            if (line.Page is { } address)
            {
                var name = Faced(Link(line.Name, () => OS.ShellOpen(address)), 32, UiTheme.TitleFace);
                name.AddThemeColorOverride("font_color", Palette.Text);
                name.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
                name.TooltipText = address;
                block.AddChild(name);
            }
            else block.AddChild(Faced(UiTheme.Text(line.Name, Palette.Text), 32, UiTheme.TitleFace));
            block.AddChild(Faced(Small(line.Work), 17));
            grid.AddChild(block);
        }
        page.AddChild(grid);
        foreach (var text in Credits.Notes) page.AddChild(Faced(Measure(Paragraph(text, Palette.Muted)), 17));
        return page;
    }

    /// <summary>A paragraph held to a reading width, about 64 letters a line.</summary>
    static Label Measure(Label l)
    {
        l.CustomMinimumSize = new Vector2(600, 0);
        l.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        return l;
    }

    /// <summary>
    /// A screen's tabs, under its title, the one shown on: a tab puts its screen in place, the
    /// focus on its tab, and Back still leads home.
    /// </summary>
    HFlowContainer Tabs(params (string Key, string Label, bool On, Action Open)[] tabs)
    {
        var flow = Flow();
        foreach (var (key, label, on, open) in tabs)
        {
            var k = $"tab:{key}";
            var b = Btn(label, () =>
            {
                open();
                Build();
                Settle(keyed.GetValueOrDefault(k), 0);
            }, on ? On : Seg, k);
            b.CustomMinimumSize = new Vector2(0, 34);
            flow.AddChild(b);
        }
        return flow;
    }

    /// <summary>The player's record, then the replays.</summary>
    HFlowContainer ProfileTabs() => Tabs(
        ("profile", "Statistiques et succès", screen == Screen.Profile, () => screen = Screen.Profile),
        ("replays", "Rediffusions", screen == Screen.Replays, () => screen = Screen.Replays));

    /// <summary>
    /// A screen's header: the trail from home, each step back a link (`parent`, the screen before,
    /// if there is one between), its title, and a line under it if it has one. The trail's links
    /// are no screen's first button.
    /// </summary>
    void Titled(string title, string? note = null, string? parent = null)
    {
        var keep = first;
        header.AddChild(Trail(title, parent, 13));
        header.AddChild(Title(title));
        if (note is not null)
        {
            var l = Note(note);
            l.CustomMinimumSize = new Vector2(280, 0);
            header.AddChild(l);
        }
        first = keep;
    }

    /// <summary>The way from home to the screen shown, each step back a link.</summary>
    HBoxContainer Trail(string title, string? parent, int size)
    {
        var trail = new HBoxContainer();
        trail.AddThemeConstantOverride("separation", 6);
        trail.AddChild(Link("Accueil", GoHome));
        if (parent is not null)
        {
            trail.AddChild(UiTheme.Text("/", Palette.Muted, size));
            trail.AddChild(Link(parent, Back));
        }
        trail.AddChild(UiTheme.Text("/", Palette.Muted, size));
        trail.AddChild(UiTheme.Text(title, Palette.Muted, size));
        return trail;
    }

    /// <summary>The footer of most screens: their keys on the left, "Retour" on the right.</summary>
    void Footer(params (string Key, string? Does)[] keys)
    {
        FooterKeys(keys);
        footer.AddChild(Btn("Retour", Back));
    }

    /// <summary>The footer's left part, taking the room left: the keys that work on the screen, each a cap and what it does.</summary>
    void FooterKeys(params (string Key, string? Does)[] keys)
    {
        var row = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 6);
        foreach (var (key, does) in keys)
        {
            row.AddChild(KeyHint(key));
            if (does is null) continue;
            var gap = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            gap.AddThemeConstantOverride("margin_right", 14);
            gap.AddChild(UiTheme.Text(does, Palette.Muted, 13));
            row.AddChild(gap);
        }
        footer.AddChild(row);
    }

    /// <summary>A key's name drawn as a small amber cap.</summary>
    static PanelContainer KeyHint(string key)
    {
        var cap = new PanelContainer { ThemeTypeVariation = KeyChip, MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        var l = UiTheme.Text(key, Palette.Accent, 12);
        l.HorizontalAlignment = HorizontalAlignment.Center;
        cap.AddChild(l);
        return cap;
    }

    /// <summary>The meta that tells Appear to fade a row of panes' parts one by one.</summary>
    const string PanesMeta = "menu_panes";

    /// <summary>
    /// Two panes side by side, `gap` apart, filling the body's height: each one at its width if
    /// given, else taking the room left.
    /// </summary>
    (VBoxContainer Left, VBoxContainer Right) Panes(float? left, float? right, int gap)
    {
        var row = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        row.AddThemeConstantOverride("separation", gap);
        row.SetMeta(PanesMeta, true);
        VBoxContainer Pane(float? w)
        {
            var pane = new VBoxContainer { SizeFlagsHorizontal = w is null ? Control.SizeFlags.ExpandFill : Control.SizeFlags.Fill };
            if (w is { } fixedWidth) pane.CustomMinimumSize = new Vector2(fixedWidth, 0);
            row.AddChild(pane);
            return pane;
        }
        var l = Pane(left);
        var r = Pane(right);
        body.AddChild(row);
        return (l, r);
    }

    // Home.

    void Home()
    {
        opener = null;
        var latest = SaveSlots.Latest(Campaign.GalaxyScreen.SaveDir);
        var battle = BattleStore.Latest();
        // A short window (720 px): less room around the tagline and the entries a little lower,
        // so that the column fits without a scroll bar over the fight.
        var tight = root.Size.Y < 760;
        body.AddThemeConstantOverride("separation", 0);
        body.AddChild(Spacer(1.0f));
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 0);
        body.AddChild(column);
        logo = new Wordmark().Sized(362);
        logo.Position = new Vector2(-logo.InkLeft(362), 0);
        var plate = new Control { CustomMinimumSize = new Vector2(345, logo.Size.Y), MouseFilter = Control.MouseFilterEnum.Ignore };
        plate.AddChild(logo);
        column.AddChild(plate);
        var tagline = Faced(Note("Stratégie spatiale en temps réel"), 18);
        tagline.CustomMinimumSize = new Vector2(0, 0);
        column.AddChild(Spaced(tagline, 0, tight ? 24 : 34));

        var nav = new VBoxContainer();
        nav.AddThemeConstantOverride("separation", 14);

        // "Continuer" takes up the most recent save, a campaign's or a battle's.
        var saved = latest is not null || battle is not null;
        if (battle?.Info is { } info && (latest is null || battle.SavedAt > latest.Info.SavedAt))
        {
            nav.AddChild(Continue("Continuer la bataille", BattleWhat(info), When(info.SavedAt), () => LoadBattle(battle.Path)));
        }
        else if (latest is not null)
        {
            nav.AddChild(Continue("Continuer la campagne", SaveWhat(latest), When(latest.Info.SavedAt),
                () => Main.Instance.StartCampaign(new MenuChoice { Load = latest.Path })));
        }

        // Three groups: playing, learning about it, the game itself. The tutorial is with the
        // modes, the replays in the profile, the keys in the options; the tutorial shows here too
        // until a first battle is played.
        var play = Group(nav);
        play.AddChild(Nav("Nouvelle partie", () => OpenModes(false), "Campagne, batailles, didacticiels et bac à sable.", !saved, "new"));
        if (saved) play.AddChild(Nav("Charger une partie", () => Open(Screen.Load, "load"), "Toutes tes sauvegardes, de campagne et de bataille.", key: "load"));
        if (PlayerProfile.Current.Stats.Battles == 0)
        {
            play.AddChild(Nav("Didacticiel", () => Main.Instance.StartBattle(Tutorial.Options()), "Une bataille guidée, une chose à la fois.", key: "tutorial"));
        }
        play.AddChild(Nav("Multijoueur", () => Open(Screen.Multiplayer, "multi"), "Rejoindre une partie en réseau, ou héberger la tienne.", key: "multi"));
        var learn = Group(nav);
        learn.AddChild(Nav("Profil", () => Open(Screen.Profile, "profile"), "Statistiques, succès et rediffusions.", key: "profile"));
        learn.AddChild(Nav("Codex", () => Open(Screen.Codex, "codex"), "Qui bat qui : chaque classe, ses armes et ses contres.", key: "codex"));
        var game = Group(nav);
        game.AddChild(Nav("Options", () => Open(Screen.Options, "options"), "Affichage, son, accessibilité et commandes.", key: "options"));
        game.AddChild(Nav("Quitter", Main.Instance.QuitGame, "Fermer le jeu."));
        if (tight)
        {
            foreach (var group in nav.GetChildren())
                foreach (var entry in group.GetChildren().OfType<Button>()) entry.CustomMinimumSize = new Vector2(300, 38);
        }
        column.AddChild(nav);
        homeHint = Faced(UiTheme.Text("", Palette.Muted), 17);
        homeHint.CustomMinimumSize = new Vector2(0, 22);
        column.AddChild(Spaced(homeHint, 18, 0, 17));
        body.AddChild(Spacer(0.9f));

        footer.AddThemeConstantOverride("separation", 20);
        footer.AddChild(Faced(UiTheme.Text($"Version {Version}", Palette.Muted), 16));
        footer.AddChild(Faced(Link("Crédits", () => Open(Screen.Credits, "credits"), "credits"), 16));
        if (Updates.Page is not null) footer.AddChild(Faced(NewerLink(), 16));

        static VBoxContainer Group(VBoxContainer nav)
        {
            var g = new VBoxContainer();
            g.AddThemeConstantOverride("separation", 0);
            nav.AddChild(g);
            return g;
        }
    }

    /// <summary>Room around a control: above, below, on its left.</summary>
    static MarginContainer Spaced(Control c, int top, int bottom, int left = 0)
    {
        var m = new MarginContainer();
        m.AddThemeConstantOverride("margin_top", top);
        m.AddThemeConstantOverride("margin_bottom", bottom);
        m.AddThemeConstantOverride("margin_left", left);
        m.AddChild(c);
        return m;
    }

    /// <summary>The home screen's line under the entries says what `text` the entry under the pointer or the keys opens.</summary>
    void Hint(string text)
    {
        if (homeHint is not null && IsInstanceValid(homeHint)) homeHint.Text = text;
    }

    /// <summary>
    /// The entry that takes the last game up, first of the column and drawn as the others: what it
    /// does in amber, then what the save is and when it was made.
    /// </summary>
    Control Continue(string cta, string what, string when, Action act)
    {
        const int Pad = 14, Lean = 6;
        MarginContainer text = null!;
        var entry = Rich("continue", NavItem, act, $"{cta} : {what}, {when}", col =>
        {
            text = (MarginContainer)col.GetParent();
            col.AddThemeConstantOverride("separation", 2);
            col.AddChild(Faced(UiTheme.Text(cta, Palette.Accent), 23, UiTheme.TitleFace));
            col.AddChild(Faced(Small(what, Palette.Text), 16));
            col.AddChild(Faced(Small(when), 16));
        }, padX: Pad);
        entry.CustomMinimumSize = new Vector2(300, 0);
        entry.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        var button = keyed["continue"];
        Hinted(button, "Reprendre la dernière partie là où tu l'as laissée.");
        // Under the pointer the text moves as the other entries' does, and keeps its width: its lines never break anew.
        button.MouseEntered += () => Shift(Lean);
        button.MouseExited += () => Shift(0);
        return entry;

        void Shift(int by)
        {
            text.AddThemeConstantOverride("margin_left", Pad + 3 + by);
            text.AddThemeConstantOverride("margin_right", Pad - by);
        }
    }

    /// <summary>A link of the footer or of the trail: quiet text, amber under the pointer.</summary>
    Button Link(string text, Action act, string? key = null)
    {
        var b = Btn(text, act, LinkText, key);
        b.CustomMinimumSize = Vector2.Zero;
        b.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        return b;
    }

    /// <summary>A newer version is out: a quiet line beside the version, that opens its release page.</summary>
    Button NewerLink()
    {
        var b = Link($"Nouvelle version {Updates.Newer} disponible", () => OS.ShellOpen(Updates.Page!));
        b.AddThemeColorOverride("font_color", Palette.Accent);
        b.TooltipText = "Ouvre la page de la version sur GitHub";
        return b;
    }

    /// <summary>The answer came while the home screen shows: the line joins its footer.</summary>
    void OnNewer()
    {
        if (screen == Screen.Home && IsInstanceValid(footer)) footer.AddChild(NewerLink());
    }

    /// <summary>When a save was made: "le 03/12/2026 à 21:14".</summary>
    static string When(long savedAt)
    {
        var at = DateTimeOffset.FromUnixTimeMilliseconds(savedAt).ToLocalTime();
        return $"le {at.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)} à {at.ToString("HH:mm", CultureInfo.InvariantCulture)}";
    }

    /// <summary>What a campaign save holds: its name if the player gave it one, then race and planets.</summary>
    static string SaveWhat(SaveSlots.Slot s)
    {
        var what = $"{Factions.Defs[s.Info.Race].Name}, {s.Info.Planets} planète{(s.Info.Planets > 1 ? "s" : "")}";
        return string.IsNullOrWhiteSpace(s.Info.Name) ? what : $"« {s.Info.Name.Trim()} », {what}";
    }

    /// <summary>What a battle save holds, short enough for the home column: past two sides, how many rather than who.</summary>
    static string BattleWhat(BattleSaveInfo i)
    {
        if (Missions.Find(i.Mission) is { } mission) return $"{mission.Name}, {Worlds.Difficulties[i.Options.Difficulty].Name}";
        var slots = i.Options.Slots;
        if (slots.Count <= 2) return ReplayStore.Title(i.Options, i.Sandbox);
        var mode = ReplayStore.Mode(i.Options, i.Sandbox);
        if (i.Options.Mode == BattleMode.Survival) return $"{mode}, {slots.Count} joueurs";
        return slots.All(s => s.Team == 0) ? $"{mode}, {slots.Count} camps"
            : $"{mode} : {string.Join(" contre ", slots.GroupBy(s => s.Team == 0 ? -1 - s.Side.Id : s.Team).Select(g => g.Count()))}";
    }

    // The saves.

    /// <summary>A save in the list: its key ("campaign:id", "battle:id"), kind, title and line, and what it holds.</summary>
    sealed record SaveEntry(string Key, string Kind, string Title, string Line, long SavedAt, string Path, SaveSlots.Slot? Campaign, BattleSaves.Slot? Battle);

    /// <summary>The save whose "Supprimer" was pressed once: a second press deletes it.</summary>
    string? deleting;
    /// <summary>Why the battle save last chosen could not be taken up.</summary>
    string? loadProblem;
    /// <summary>The save picked in the list, shown on the right.</summary>
    string? pickedSave;
    readonly Dictionary<string, Button> saveRows = [];
    VBoxContainer? saveDetail;
    /// <summary>What each save's map is, read once a screen: a campaign's galaxy, a battle's start.</summary>
    readonly Dictionary<string, object?> saveMaps = [];

    /// <summary>
    /// The saves, the campaign's and the battles', the most recent first, on the left; the one
    /// picked on the right, with its map, to load or delete ("Supprimer", twice). A battle save
    /// that cannot be read is listed with why.
    /// </summary>
    void LoadScreen()
    {
        Titled("Charger une partie");
        Footer(("↑", null), ("↓", "parcourir"), ("Entrée", "charger"), ("Échap", "retour"));
        if (loadProblem is not null) body.AddChild(Paragraph(loadProblem, Palette.Danger, 14));
        var entries = Saves();
        saveRows.Clear();
        saveMaps.Clear();
        if (entries.Count == 0)
        {
            body.AddChild(Measure(Paragraph("Aucune sauvegarde. Une campagne se sauvegarde seule en cours de partie, une bataille quand on la quitte ; « Sauvegarder », dans leur menu, en garde une de plus.", Palette.Muted, 14)));
            return;
        }
        if (entries.All(e => e.Key != pickedSave)) pickedSave = entries[0].Key;
        var (list, detail) = Panes(430, null, 40);
        list.AddThemeConstantOverride("separation", 0);
        list.AddChild(Spaced(Small("La plus récente en premier"), 0, 6, 15));
        foreach (var e in entries)
        {
            list.AddChild(SaveRow(e));
            list.AddChild(new ColorRect { Color = Palette.Line with { A = 0.6f }, CustomMinimumSize = new Vector2(0, 1), MouseFilter = Control.MouseFilterEnum.Ignore });
        }
        saveDetail = detail;
        detail.AddThemeConstantOverride("separation", 14);
        ShowSave(entries.First(e => e.Key == pickedSave));
        // The focus on the save picked: the keys go on from it.
        first = saveRows.GetValueOrDefault(pickedSave!) ?? first;
    }

    static List<SaveEntry> Saves()
    {
        var campaigns = SaveSlots.List(Campaign.GalaxyScreen.SaveDir).Select(s => new SaveEntry($"campaign:{s.Id}", "Campagne",
            s.IsAuto ? "Sauvegarde automatique" : string.IsNullOrWhiteSpace(s.Info.Name) ? "Sauvegarde" : s.Info.Name.Trim(),
            $"{Factions.Defs[s.Info.Race].Name}, {s.Info.Planets} planète{(s.Info.Planets > 1 ? "s" : "")}, {When(s.Info.SavedAt)}", s.Info.SavedAt, s.Path, s, null));
        var battles = BattleStore.List().Select(b => new SaveEntry($"battle:{b.Id}", b.Info?.Mission is null ? "Bataille" : "Mission",
            b.Info is null ? $"{b.Id}{BattleSaves.Extension}" : BattleStore.Title(b),
            b.Info is { } i ? BattleLine(i) : b.Problem ?? BattleSaves.Unreadable, b.SavedAt, b.Path, null, b));
        return [.. campaigns.Concat(battles).OrderByDescending(e => e.SavedAt)];
    }

    /// <summary>A battle save's line in the list, in the manner of a campaign's: the player's race, the time played, when.</summary>
    static string BattleLine(BattleSaveInfo i)
    {
        var clock = ReplayStore.Clock(i.Seconds);
        if (Missions.Find(i.Mission) is { } mission) return $"{mission.Name}, {clock} de jeu, {When(i.SavedAt)}";
        var race = BattleRace(i);
        return race is { } r ? $"{Factions.Defs[r].Name}, {clock} de jeu, {When(i.SavedAt)}" : $"{clock} de jeu, {When(i.SavedAt)}";
    }

    static Faction? BattleRace(BattleSaveInfo i) => i.Options.Slots.FirstOrDefault(s => s.Side == i.Player)?.Race;

    /// <summary>A save in the list: a click or the keys pick it, a double click or Entrée on the one picked loads it.</summary>
    Control SaveRow(SaveEntry e)
    {
        var key = $"save:{e.Key}";
        var b = Rich(key, e.Key == pickedSave ? ListRowOn : ListRow, () => ChooseSave(e), $"{e.Kind} : {e.Title}, {e.Line}", col =>
        {
            col.AddThemeConstantOverride("separation", 1);
            col.AddChild(UiTheme.Text(e.Kind, Palette.Accent, 12));
            var name = UiTheme.Text(e.Title);
            name.AddThemeFontOverride("font", Bold);
            name.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            col.AddChild(name);
            col.AddChild(Small(e.Line));
        }, 9, 12);
        var button = keyed[key];
        saveRows[e.Key] = button;
        button.FocusEntered += () =>
        {
            if (viaKeys) PickSave(e);
        };
        button.GuiInput += ev =>
        {
            if (ev is InputEventMouseButton { DoubleClick: true, ButtonIndex: MouseButton.Left }) Callable.From(() => LoadSave(e)).CallDeferred();
        };
        return b;
    }

    void ChooseSave(SaveEntry e)
    {
        if (pickedSave == e.Key && viaKeys)
        {
            LoadSave(e);
            return;
        }
        PickSave(e);
    }

    /// <summary>Shows a save on the right, its row lit; a delete asked for another one is forgotten.</summary>
    void PickSave(SaveEntry e)
    {
        if (pickedSave == e.Key) return;
        pickedSave = e.Key;
        if (deleting != e.Key) deleting = null;
        foreach (var (k, row) in saveRows) row.ThemeTypeVariation = k == e.Key ? ListRowOn : ListRow;
        ShowSave(e);
    }

    void LoadSave(SaveEntry e)
    {
        if (e.Campaign is { } c) Main.Instance.StartCampaign(new MenuChoice { Load = c.Path });
        else if (e.Battle is { Info: not null } b) LoadBattle(b.Path);
    }

    /// <summary>The save picked: its map, its title, what it holds, "Charger" and "Supprimer".</summary>
    void ShowSave(SaveEntry e)
    {
        if (saveDetail is null || !IsInstanceValid(saveDetail)) return;
        foreach (var child in saveDetail.GetChildren())
        {
            saveDetail.RemoveChild(child);
            child.QueueFree();
        }
        var map = SaveMap(e);
        if (map is not null)
        {
            var canvas = new Control
            {
                CustomMinimumSize = new Vector2(420, 252), SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin, ClipContents = true,
                // The seats' numbers are drawn by hand: smoothed as the labels are (UiTheme.SmoothText).
                TextureFilter = CanvasItem.TextureFilterEnum.Linear,
            };
            canvas.AccessibilityName = e.Campaign is not null ? "Aperçu de la galaxie : chaque planète à la couleur de son camp" : "Aperçu de la carte au départ de la bataille";
            canvas.Draw += () =>
            {
                if (map is Galaxy g) DrawSavedGalaxy(canvas, g);
                else if (map is (SkirmishOptions o, World w)) DrawBattleMap(canvas, w, o.Slots, k => (k + 1).ToString(CultureInfo.InvariantCulture));
            };
            saveDetail.AddChild(canvas);
        }
        var title = UiTheme.Text(e.Title, size: 24);
        title.AddThemeFontOverride("font", Bold);
        title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        saveDetail.AddChild(title);
        var facts = new List<(string Key, string Value, Color? Color)>();
        if (e.Campaign is { } c)
        {
            facts.Add(("Race", Factions.Defs[c.Info.Race].Name, Palette.Hex(Factions.Defs[c.Info.Race].Color)));
            facts.Add(("Planètes", map is Galaxy g ? $"{c.Info.Planets} sur {g.Planets.Count}" : c.Info.Planets.ToString(CultureInfo.InvariantCulture), null));
            if (!string.IsNullOrWhiteSpace(c.Info.Others)) facts.Add(("Avec", c.Info.Others, null));
            facts.Add(("Sauvegardée", When(c.Info.SavedAt), null));
        }
        else if (e.Battle is { Info: { } i })
        {
            if (BattleRace(i) is { } r) facts.Add(("Race", Factions.Defs[r].Name, Palette.Hex(Factions.Defs[r].Color)));
            if (Missions.Find(i.Mission) is { } mission)
            {
                facts.Add(("Mission", mission.Name, null));
                facts.Add(("Difficulté", Worlds.Difficulties[i.Options.Difficulty].Name, null));
            }
            else
            {
                facts.Add(("Partie", ReplayStore.Title(i.Options, i.Sandbox), null));
                facts.Add(("Carte", $"carte {Scenario.MapSizes[i.Options.Size].Name.ToLowerInvariant()}", null));
            }
            facts.Add(("Durée", ReplayStore.Clock(i.Seconds), null));
            if (i.Version != Version) facts.Add(("Version", i.Version, Palette.Muted));
            facts.Add(("Sauvegardée", When(i.SavedAt), null));
        }
        else facts.Add(("Problème", e.Line, Palette.Danger));
        saveDetail.AddChild(Facts(facts, 110));
        var actions = new HBoxContainer();
        actions.AddThemeConstantOverride("separation", 8);
        var loadable = e.Campaign is not null || e.Battle is { Info: not null };
        if (loadable) actions.AddChild(Btn("Charger", () => LoadSave(e), Primary, "act:load"));
        var confirm = deleting == e.Key;
        var delete = Btn(confirm ? "Confirmer la suppression" : "Supprimer", () => DeleteSave(e), key: "act:delete");
        if (confirm) delete.AddThemeColorOverride("font_color", Palette.Danger);
        delete.TooltipText = confirm ? "Supprimer pour de bon" : "Supprimer cette sauvegarde (il faut confirmer)";
        actions.AddChild(delete);
        saveDetail.AddChild(Spaced(actions, 4, 0));
    }

    /// <summary>A save's map, read once: a campaign's galaxy as saved, a battle's battlefield as it started; null if it cannot be read.</summary>
    object? SaveMap(SaveEntry e)
    {
        if (saveMaps.TryGetValue(e.Key, out var known)) return known;
        object? map = null;
        try
        {
            if (e.Campaign is not null) map = GalaxySave.Load(e.Path);
            else if (e.Battle is { Info: { Mission: { } id } told }) map = (told.Options, Missions.Find(id)!.Create(told.Options.Difficulty).World);
            else if (e.Battle is { Info: { } i } && (i.Options.Mode == BattleMode.Standard || Scenario.Check(i.Options).Ok))
            {
                map = (i.Options, Scenario.CreateSkirmish(i.Options));
            }
        }
        catch (Exception ex) when (ex is System.Text.Json.JsonException or InvalidOperationException or ArgumentException)
        {
            map = null;
        }
        return saveMaps[e.Key] = map;
    }

    /// <summary>A first press asks to confirm; the second deletes the save.</summary>
    void DeleteSave(SaveEntry e)
    {
        if (deleting != e.Key)
        {
            deleting = e.Key;
            ShowSave(e);
            Settle(keyed.GetValueOrDefault("act:delete"), scroll.ScrollVertical);
            return;
        }
        deleting = null;
        if (e.Campaign is { } c) SaveSlots.Delete(Campaign.GalaxyScreen.SaveDir, c.Id);
        else if (e.Battle is { } b) BattleSaves.Delete(BattleStore.Folder, b.Id);
        pickedSave = null;
        Rebuild("");
    }

    /// <summary>Takes a battle save up again; one that cannot be read says why, at the top of the list of saves.</summary>
    void LoadBattle(string path)
    {
        if (BattleSaves.Load(path, out var problem) is { } save)
        {
            loadProblem = null;
            Main.Instance.StartBattle(BattleOptions.FromSave(save));
            return;
        }
        loadProblem = problem;
        if (screen == Screen.Load) Rebuild("");
        else Open(Screen.Load, "load");
    }

    /// <summary>Facts in two columns: what, in grey at `keyWidth`, then its value, in its color if it has one.</summary>
    static GridContainer Facts(IEnumerable<(string Key, string Value, Color? Color)> facts, float keyWidth)
    {
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 12);
        grid.AddThemeConstantOverride("v_separation", 4);
        foreach (var (key, value, color) in facts)
        {
            var k = UiTheme.Text(key, Palette.Muted, 14);
            k.CustomMinimumSize = new Vector2(keyWidth, 0);
            k.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
            grid.AddChild(k);
            var v = Paragraph(value, color ?? Palette.Text, 14);
            v.CustomMinimumSize = new Vector2(260, 0);
            v.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            grid.AddChild(v);
        }
        return grid;
    }

    // The options.

    /// <summary>The page of the options shown, while they are: it makes room for its picture as the window does.</summary>
    OptionsPage? options;

    /// <summary>The options: their pages as a list on the left, the page shown on the right, what puts it back to its defaults in the footer.</summary>
    void OptionsScreen()
    {
        Titled("Options", "Les changements s'appliquent tout de suite.");
        var (tabs, page) = Panes(150, null, 24);
        tabs.AddThemeConstantOverride("separation", 0);
        foreach (var (key, name) in Options.Pages(false))
        {
            var k = $"tab:{key}";
            var on = Options.Shown == key;
            var tab = Btn(name, () =>
            {
                Options.Shown = key;
                Build();
                Settle(keyed.GetValueOrDefault(k), 0);
            }, on ? ItemOn : Item, k);
            tab.Alignment = HorizontalAlignment.Left;
            tab.CustomMinimumSize = new Vector2(0, 40);
            tabs.AddChild(tab);
            if (on) first = tab;
        }
        options = new OptionsPage(Options.Shown, true, WidthOf(Screen.Options) >= OptionsPage.RoomyFrom);
        page.AddChild(options);
        FooterKeys(("↑", null), ("↓", "choisir"), ("←", null), ("→", "changer"), ("Échap", "retour"));
        footer.AddChild(options.Bar);
        footer.AddChild(Btn("Retour", Back));
    }

    void Open(Screen next, string from)
    {
        Show(next);
        opener = from;
    }

    /// <summary>Applies a choice, then rebuilds the screen with the focus on the button just pressed.</summary>
    void Pick(string key, Action change)
    {
        change();
        Rebuild(key);
    }

    /// <summary>The key of the button last pressed: a rebuild the network asks for puts the focus back there.</summary>
    string lastKey = "";

    /// <summary>Rebuilds the screen where it was scrolled to, with the focus on the button of that key.</summary>
    void Rebuild(string key)
    {
        lastKey = key;
        var at = scroll.ScrollVertical;
        lobbyAt = (seatList?.ScrollVertical ?? 0, ruleList?.ScrollVertical ?? 0);
        Build();
        Settle(keyed.GetValueOrDefault(key), at);
    }

    /// <summary>
    /// Once the new layout is done, a frame later: puts the focus on a button (the first one of
    /// a screen, or the one just pressed) and the scroll where it goes. The focus shows only
    /// when the keyboard is in use.
    /// </summary>
    async void Settle(Button? focus, int scrollTo)
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (!IsInstanceValid(this)) return;
        // Before the focus: the lobby's lists then scroll to it if it is out of sight.
        if (seatList is not null) seatList.ScrollVertical = lobbyAt.Seats;
        if (ruleList is not null) ruleList.ScrollVertical = lobbyAt.Rules;
        if (focus is not null && IsInstanceValid(focus) && focus.IsInsideTree()) focus.GrabFocus(!viaKeys);
        scroll.ScrollVertical = scrollTo;
    }

    /// <summary>
    /// A button with rich content: the button under, its content on top, `padY` and `padX` from
    /// its edges (more on the left, where a lit entry shows its bar).
    /// </summary>
    Control Rich(string key, string variation, Action act, string name, Action<VBoxContainer> fill, int padY = 10, int padX = 12)
    {
        var face = new MarginContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        var button = Btn("", act, variation, key);
        button.AccessibilityName = name;
        button.CustomMinimumSize = Vector2.Zero;
        face.AddChild(button);
        var pad = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        pad.AddThemeConstantOverride("margin_left", padX + 3);
        pad.AddThemeConstantOverride("margin_right", padX);
        pad.AddThemeConstantOverride("margin_top", padY);
        pad.AddThemeConstantOverride("margin_bottom", padY);
        face.AddChild(pad);
        var col = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        col.AddThemeConstantOverride("separation", 4);
        pad.AddChild(col);
        fill(col);
        return face;
    }

    /// <summary>
    /// A choice drawn as a card: a button under, its content on top; `on` outlines it in amber.
    /// `art`: a sprite in the card's right end, its own room, fading toward the text and brighter
    /// under the pointer. `corner`: a line in the bottom right corner over the picture; the text
    /// keeps clear of that line, however long it runs.
    /// </summary>
    Control Tile(string key, bool on, Action act, string name, Action<VBoxContainer> fill, string? art = null, string? corner = null)
    {
        var tile = new MarginContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        var button = Btn("", act, on ? On : null, key);
        button.AccessibilityName = name;
        tile.AddChild(button);
        if (art is not null && Assets.Has(art))
        {
            var picture = Art(art);
            tile.AddChild(picture);
            button.MouseEntered += () => picture.Modulate = Colors.White;
            button.MouseExited += () => picture.Modulate = Dim;
            button.FocusEntered += () => picture.Modulate = Colors.White;
            button.FocusExited += () => picture.Modulate = Dim;
        }
        var pad = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        foreach (var side in new[] { "left", "top", "right", "bottom" }) pad.AddThemeConstantOverride($"margin_{side}", 12);
        if (tile.GetChildCount() > 1) pad.AddThemeConstantOverride("margin_right", 12 + (int)ArtRoom);
        if (corner is not null) pad.AddThemeConstantOverride("margin_bottom", 12 + CornerRoom);
        tile.AddChild(pad);
        var col = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        col.AddThemeConstantOverride("separation", 6);
        pad.AddChild(col);
        fill(col);
        if (corner is not null) tile.AddChild(Corner(corner));
        return tile;
    }

    /// <summary>A card's bottom right corner: a short line over its picture.</summary>
    static MarginContainer Corner(string text)
    {
        var count = UiTheme.Text(text, Palette.Accent, 13);
        count.SizeFlagsHorizontal = count.SizeFlagsVertical = Control.SizeFlags.ShrinkEnd;
        count.MouseFilter = Control.MouseFilterEnum.Ignore;
        count.AddThemeConstantOverride("outline_size", 5);
        count.AddThemeColorOverride("font_outline_color", Palette.Bg);
        var corner = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        corner.AddThemeConstantOverride("margin_right", 10);
        corner.AddThemeConstantOverride("margin_bottom", 8);
        corner.AddChild(count);
        return corner;
    }

    /// <summary>A card's picture, away from the pointer.</summary>
    static readonly Color Dim = new(1, 1, 1, 0.7f);
    /// <summary>The right end of a card left to its picture, and how far past it, toward the text, the picture fades out.</summary>
    const float ArtRoom = 96, ArtFade = 40;
    /// <summary>The height of a card's corner line, kept free under its text.</summary>
    const int CornerRoom = 14;

    /// <summary>
    /// A sprite lying on the right of a card, nose to the right, its tail fading out toward the
    /// text; the card cuts what goes past it.
    /// </summary>
    static Control Art(string key)
    {
        var tex = Assets.Frame(key);
        var (atlas, region) = tex is AtlasTexture a ? (a.Atlas, a.Region) : (tex, new Rect2(Vector2.Zero, tex.GetSize()));
        var art = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, ClipContents = true, Modulate = Dim, TextureFilter = Assets.Filter(key) };
        art.Draw += () =>
        {
            // The opaque part a little longer than the card is high; pack sprites leave room around it.
            var size = art.Size;
            var scale = size.Y * 1.1f / (float)Assets.OpaqueSize(key);
            var drawn = new Vector2(region.Size.Y, region.Size.X) * scale;
            var rect = new Rect2(new Vector2(size.X - ArtRoom / 2 - 4 - drawn.X / 2, (size.Y - drawn.Y) / 2), drawn);
            // Turned a quarter clockwise: the sprite's top, its nose, comes to the right.
            Vector2 Uv(float u, float v) => (region.Position + new Vector2(v, 1 - u) * region.Size) / atlas.GetSize();
            // From x0 to x1 on screen, its opacity going from a0 to a1.
            void Band(float x0, float x1, float a0, float a1)
            {
                float u0 = (x0 - rect.Position.X) / rect.Size.X, u1 = (x1 - rect.Position.X) / rect.Size.X;
                float top = rect.Position.Y, bottom = rect.End.Y;
                Color c0 = new(1, 1, 1, a0), c1 = new(1, 1, 1, a1);
                art.DrawPolygon([new(x0, top), new(x1, top), new(x1, bottom), new(x0, bottom)], [c0, c1, c1, c0], [Uv(u0, 0), Uv(u1, 0), Uv(u1, 1), Uv(u0, 1)], atlas);
            }
            var clear = Math.Max(rect.Position.X, size.X - ArtRoom - ArtFade);
            var full = Math.Max(clear, size.X - ArtRoom * 0.35f);
            if (full > clear) Band(clear, full, 0, 1);
            Band(full, rect.End.X, 1, 1);
        };
        return art;
    }

    /// <summary>A race's ship, its scout or the one asked for, cut to a square of `box` pixels at its own scale, or its emblem if it has no sprite.</summary>
    static Control Ship(Faction race, float box, ShipClass cls = ShipClass.Frigate)
    {
        if (Assets.ShipSprite(race, cls) is { } key && Assets.Has(key)) return new Crop(key, box, Math.Min(1, box * 0.85f / (float)Assets.OpaqueSize(key)));
        return Picture(Logos.Emblem(race, 2), new Vector2(box, box));
    }

    /// <summary>A sprite at its own scale (or `scale` times), cut to a square of `box` pixels around its middle.</summary>
    sealed partial class Crop : Control
    {
        readonly Texture2D tex;
        readonly float scale;

        public Crop(string key, float box, float scale = 1)
        {
            tex = Assets.Frame(key);
            TextureFilter = Assets.Filter(key);
            this.scale = scale;
            CustomMinimumSize = new Vector2(box, box);
            ClipContents = true;
            MouseFilter = MouseFilterEnum.Ignore;
            SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        }

        public override void _Draw()
        {
            var size = tex.GetSize() * scale;
            DrawTextureRect(tex, new Rect2(((Size - size) / 2).Floor(), size), false);
        }
    }

    /// <summary>The planet turning (PlanetView), or its pixel strip played round and round, `box` pixels square; still with calmer motion asked for.</summary>
    sealed partial class Spin : Control
    {
        /// <summary>The strip's animation, a name made once: a string given for it would make a new one each frame.</summary>
        static readonly StringName Default = "default";
        readonly SpriteFrames? frames;
        readonly Texture2D still;
        readonly double turn;
        readonly int count;
        int shown = -1;

        public Spin(string key, float box, double secondsPerTurn)
        {
            var ball = key == Assets.Planet ? PlanetView.On(this, 0, !Settings.Current.ReduceMotion) : null;
            still = ball ?? Assets.Frame(key);
            if (ball is null && Assets.Frames(key) > 1) frames = Assets.Anim(key, true);
            turn = secondsPerTurn;
            count = frames?.GetFrameCount(Default) ?? 1;
            CustomMinimumSize = new Vector2(box, box);
            MouseFilter = MouseFilterEnum.Ignore;
            TextureFilter = TextureFilterEnum.Nearest;
            SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        }

        public override void _Process(double delta)
        {
            if (frames is null || Settings.Current.ReduceMotion) return;
            var at = (int)(Time.GetTicksMsec() / 1000.0 / turn * count) % count;
            if (at == shown) return;
            shown = at;
            QueueRedraw();
        }

        public override void _Draw()
        {
            var tex = frames is not null && shown >= 0 ? frames.GetFrameTexture(Default, shown) : still;
            DrawTextureRect(tex, new Rect2(Vector2.Zero, Size), false);
        }
    }

    // Building blocks, after the mockup's classes.

    /// <summary>
    /// Theme variations: the amber call to action; a chip, off and on; the home entries; a list's
    /// entries and rows, off and lit; the keys'
    /// caps; the trail's links; the footer's keys.
    /// </summary>
    const string Primary = "MenuPrimary", Seg = "MenuSeg", On = "MenuOn", NavItem = "MenuNav", NavLead = "MenuNavLead",
        Item = "MenuItem", ItemOn = "MenuItemOn", ListRow = "MenuRow", ListRowOn = "MenuRowOn", LinkText = "MenuLink", KeyChip = "MenuKey", Popover = "MenuPopover";

    /// <summary>The keys' caps, as the controls screen draws them: at rest, waiting for a new key, sharing it with another command.</summary>
    public const string Cap = "MenuCap", CapWait = "MenuCapWait", CapClash = "MenuCapClash";

    /// <summary>A chip, off and on, for the options wherever they show.</summary>
    public const string Chip = Seg, ChipOn = On;

    /// <summary>An entry of a list of pages, off and on, for the options in a game's menu.</summary>
    public const string Tab = Item, TabOn = ItemOn;

    public static readonly Font Bold = new SystemFont
    {
        FontNames = ((SystemFont)UiTheme.Mono).FontNames, FontWeight = 700, Antialiasing = TextServer.FontAntialiasing.Gray,
    };

    static Theme? theme, screens;

    /// <summary>The menus' look for the dialogs of a battle or of the galaxy: their buttons as the menu's were.</summary>
    public static Theme Look => MenuTheme();

    /// <summary>The look of the menu's screens, and of the options wherever they show.</summary>
    public static Theme Screens => ScreenTheme();

    /// <summary>The dialogs' theme, in 16 pixels as the web menu, with the amber call to action.</summary>
    static Theme MenuTheme()
    {
        if (theme is not null) return theme;
        var t = new Theme();
        t.MergeWith(UiTheme.Get());
        t.DefaultFont = UiTheme.Mono;
        t.DefaultFontSize = 16;
        var raised = Palette.Raised;
        foreach (var type in new[] { "Button", "OptionButton" })
        {
            t.SetStylebox("normal", type, UiTheme.Shaded(raised with { A = 0.95f }, raised with { A = 0.35f }, Palette.Line));
            t.SetStylebox("hover", type, UiTheme.Shaded(raised.Lightened(0.1f), raised with { A = 0.5f }, Palette.Line.Lightened(0.2f), Palette.Accent with { A = 0.8f }));
            t.SetStylebox("pressed", type, UiTheme.Shaded(raised.Darkened(0.25f), raised.Darkened(0.25f) with { A = 0.5f }, Palette.Line, Palette.Accent));
            t.SetStylebox("hover_pressed", type, UiTheme.Shaded(raised.Darkened(0.25f), raised.Darkened(0.25f) with { A = 0.5f }, Palette.Line, Palette.Accent));
            t.SetStylebox("disabled", type, UiTheme.Shaded(raised with { A = 0.45f }, raised with { A = 0.12f }, Palette.Line with { A = 0.5f }));
        }
        t.SetConstant("h_separation", "Button", 8);

        t.SetTypeVariation(Primary, "Button");
        var accent = Palette.Accent;
        t.SetStylebox("normal", Primary, UiTheme.Shaded(accent, accent.Darkened(0.4f), accent));
        t.SetStylebox("hover", Primary, UiTheme.Shaded(accent.Lightened(0.15f), accent.Darkened(0.25f), Palette.Text));
        t.SetStylebox("pressed", Primary, UiTheme.Shaded(accent.Darkened(0.2f), accent.Darkened(0.5f), accent));
        t.SetStylebox("hover_pressed", Primary, UiTheme.Shaded(accent.Darkened(0.2f), accent.Darkened(0.5f), accent));
        t.SetStylebox("focus", Primary, UiTheme.Box(new Color(0, 0, 0, 0), Palette.Text, 12));
        foreach (var c in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color" }) t.SetColor(c, Primary, Palette.Bg);
        t.SetFont("font", Primary, Bold);

        t.SetTypeVariation(On, "Button");
        t.SetStylebox("normal", On, UiTheme.Shaded(accent with { A = 0.24f }, accent with { A = 0.04f }, accent with { A = 0.85f }, accent));
        t.SetStylebox("hover", On, UiTheme.Shaded(accent with { A = 0.32f }, accent with { A = 0.08f }, accent, accent));
        foreach (var c in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color" }) t.SetColor(c, On, Palette.Accent);

        var input = UiTheme.Box(Palette.Raised, pad: 6);
        t.SetStylebox("normal", "LineEdit", input);
        t.SetStylebox("read_only", "LineEdit", UiTheme.Box(Palette.Raised with { A = 0.5f }, pad: 6));
        t.SetStylebox("focus", "LineEdit", UiTheme.Box(new Color(0, 0, 0, 0), Palette.Accent, 6));
        t.SetColor("font_uneditable_color", "LineEdit", Palette.Muted);
        t.SetColor("caret_color", "LineEdit", Palette.Text);
        t.SetColor("selection_color", "LineEdit", Palette.Accent with { A = 0.35f });

        t.SetStylebox("disabled", "OptionButton", UiTheme.Box(Palette.Raised with { A = 0.5f }));
        t.SetColor("font_disabled_color", "OptionButton", Palette.Muted with { A = 0.6f });

        // A check box, focused from the keyboard: an amber frame around it.
        t.SetStylebox("focus", "CheckBox", UiTheme.Box(new Color(0, 0, 0, 0), Palette.Accent, 4));
        t.SetStylebox("focus", "HSlider", UiTheme.Box(new Color(0, 0, 0, 0), Palette.Accent, 2));

        t.SetStylebox("scroll", "VScrollBar", UiTheme.Box(Palette.Bg with { A = 0 }, Palette.Bg with { A = 0 }, 4));
        t.SetStylebox("grabber", "VScrollBar", UiTheme.Box(Palette.Line, Palette.Line, 4));
        t.SetStylebox("grabber_highlight", "VScrollBar", UiTheme.Box(Palette.Muted, Palette.Muted, 4));
        t.SetStylebox("grabber_pressed", "VScrollBar", UiTheme.Box(Palette.Accent, Palette.Accent, 4));
        theme = t;
        return t;
    }

    /// <summary>A flat box: its fill, its border (none if null), its padding, and how wide its border is on each side.</summary>
    static StyleBoxFlat Flat(Color bg, Color? border = null, float x = 16, float y = 4, int left = 1, int top = 1, int right = 1, int bottom = 1)
    {
        var s = new StyleBoxFlat { BgColor = bg, BorderColor = border ?? new Color(0, 0, 0, 0) };
        s.BorderWidthLeft = left;
        s.BorderWidthTop = top;
        s.BorderWidthRight = right;
        s.BorderWidthBottom = bottom;
        s.SetCornerRadiusAll(UiTheme.Radius);
        s.ContentMarginLeft = x + left;
        s.ContentMarginRight = x + right;
        s.ContentMarginTop = y;
        s.ContentMarginBottom = y;
        return s;
    }

    /// <summary>The ring a control focused from the keyboard wears, two pixels out.</summary>
    static StyleBoxFlat Ring(Color color, int width = 2, int gap = 2)
    {
        var s = new StyleBoxFlat { DrawCenter = false, BorderColor = color };
        s.SetBorderWidthAll(width);
        s.SetCornerRadiusAll(UiTheme.Radius + gap);
        s.SetExpandMarginAll(gap + width);
        return s;
    }

    /// <summary>Every state of a button type at once: its boxes, then its text's colors (disabled apart).</summary>
    static void Styles(Theme t, string type, StyleBox normal, StyleBox hover, StyleBox pressed, StyleBox disabled, Color text, Color hoverText, Color off)
    {
        t.SetStylebox("normal", type, normal);
        t.SetStylebox("hover", type, hover);
        t.SetStylebox("pressed", type, pressed);
        t.SetStylebox("hover_pressed", type, pressed);
        t.SetStylebox("disabled", type, disabled);
        t.SetColor("font_color", type, text);
        t.SetColor("font_focus_color", type, text);
        foreach (var c in new[] { "font_hover_color", "font_pressed_color", "font_hover_pressed_color" }) t.SetColor(c, type, hoverText);
        t.SetColor("font_disabled_color", type, off);
    }

    /// <summary>
    /// The screens' theme, after the mockup of 2026-12-04: flat buttons with a thin border, the
    /// amber call to action, chips for short choices, bare entries with a bar for lists, key caps,
    /// and a switch for each on or off setting. Built on the dialogs' theme, which it leaves alone.
    /// </summary>
    static Theme ScreenTheme()
    {
        if (screens is not null) return screens;
        var t = new Theme();
        t.MergeWith(MenuTheme());
        t.DefaultFontSize = 15;
        var raised = Palette.Raised;
        var accent = Palette.Accent;
        var none = new Color(0, 0, 0, 0);
        var muted = Palette.Muted with { A = 0.55f };
        var focus = Ring(accent);
        foreach (var type in new[] { "Button", "OptionButton" })
        {
            Styles(t, type, Flat(raised, Palette.Line), Flat(Palette.Hex(0x212839), accent with { A = 0.6f }),
                Flat(raised.Darkened(0.1f), accent, y: 5), Flat(raised with { A = 0.45f }, Palette.Line with { A = 0.45f }), Palette.Text, Palette.Text, muted);
            t.SetStylebox("focus", type, focus);
        }
        t.SetStylebox("normal", "OptionButton", Flat(raised, Palette.Line, 8));
        t.SetStylebox("hover", "OptionButton", Flat(Palette.Hex(0x212839), accent with { A = 0.6f }, 8));
        t.SetStylebox("pressed", "OptionButton", Flat(raised.Darkened(0.1f), accent, 8));
        t.SetStylebox("disabled", "OptionButton", Flat(raised with { A = 0.7f }, Palette.Line with { A = 0.7f }, 8));
        t.SetFontSize("font_size", "OptionButton", 14);
        t.SetColor("font_disabled_color", "OptionButton", Palette.Muted);

        t.SetTypeVariation(Primary, "Button");
        var lit = Palette.Hex(0xf0b252);
        Styles(t, Primary, Flat(accent, accent), Flat(lit, lit), Flat(accent.Darkened(0.12f), accent.Darkened(0.12f), y: 5), Flat(raised, Palette.Line),
            Palette.Bg, Palette.Bg, Palette.Muted);
        t.SetStylebox("focus", Primary, Ring(Palette.Text));
        t.SetFont("font", Primary, Bold);

        // A chip: a short choice among a few, side by side; on, outlined and lit in amber.
        var chip = Palette.Hex(0x171d2b);
        t.SetTypeVariation(Seg, "Button");
        Styles(t, Seg, Flat(chip, none, 10), Flat(chip, accent with { A = 0.5f }, 10), Flat(chip.Darkened(0.2f), accent, 10, 5),
            Flat(chip with { A = 0.4f }, none, 10), Palette.Text, Palette.Text, Palette.Muted with { A = 0.5f });
        t.SetFontSize("font_size", Seg, 14);
        t.SetTypeVariation(On, "Button");
        Styles(t, On, Flat(accent with { A = 0.14f }, accent, 10), Flat(accent with { A = 0.22f }, accent, 10), Flat(accent with { A = 0.22f }, accent, 10, 5),
            Flat(accent with { A = 0.07f }, accent with { A = 0.4f }, 10), accent, accent, accent with { A = 0.5f });
        t.SetFontSize("font_size", On, 14);

        // The home entries: bare text in a column; under the pointer, a bar on the left and a lit background.
        var navOff = Flat(none, none, 14, 0, 3, 0, 0, 0);
        var navOn = Flat(raised with { A = 0.75f }, accent, 14, 0, 3, 0, 0, 0);
        navOn.ContentMarginLeft = 23;
        foreach (var nav in new[] { NavItem, NavLead })
        {
            t.SetTypeVariation(nav, "Button");
            var color = nav == NavLead ? accent : Palette.Text;
            Styles(t, nav, navOff, navOn, navOn, navOff, color, color, muted);
            t.SetStylebox("focus", nav, Flat(raised with { A = 0.75f }, accent, 14, 0, 3, 0, 0, 0));
            t.SetFontSize("font_size", nav, 23);
            t.SetFont("font", nav, nav == NavLead ? UiTheme.TitleFace : UiTheme.TextFace);
        }

        // A list's entries (the modes, the options' pages) and rows (the saves, the games): lit with a bar on the left.
        t.SetTypeVariation(Item, "Button");
        Styles(t, Item, Flat(none, none, 12, 0, 3, 0, 0, 0), Flat(raised with { A = 0.6f }, none, 12, 0, 3, 0, 0, 0), Flat(raised, none, 12, 0, 3, 0, 0, 0),
            Flat(none, none, 12, 0, 3, 0, 0, 0), Palette.Text, Palette.Text, muted);
        t.SetTypeVariation(ItemOn, "Button");
        Styles(t, ItemOn, Flat(raised, accent, 12, 0, 3, 0, 0, 0), Flat(raised, accent, 12, 0, 3, 0, 0, 0), Flat(raised.Darkened(0.1f), accent, 12, 0, 3, 0, 0, 0),
            Flat(raised with { A = 0.5f }, accent with { A = 0.5f }, 12, 0, 3, 0, 0, 0), Palette.Text, Palette.Text, muted);
        t.SetTypeVariation(ListRow, Item);
        t.SetTypeVariation(ListRowOn, ItemOn);

        // The keys' caps: a thicker edge below, the key in bold amber.
        var capEdge = Palette.Hex(0x3a465c);
        t.SetTypeVariation(Cap, "Button");
        Styles(t, Cap, Flat(raised, capEdge, 10, 2, 1, 1, 1, 3), Flat(raised, accent with { A = 0.7f }, 10, 2, 1, 1, 1, 3), Flat(raised.Darkened(0.1f), accent, 10, 3, 1, 1, 1, 2),
            Flat(raised with { A = 0.5f }, capEdge, 10, 2, 1, 1, 1, 3), accent, accent, muted);
        t.SetFont("font", Cap, Bold);
        t.SetFontSize("font_size", Cap, 14);
        t.SetTypeVariation(CapWait, Cap);
        var waiting = Flat(accent with { A = 0.16f }, accent, 10, 2, 1, 1, 1, 3);
        Styles(t, CapWait, waiting, waiting, waiting, waiting, accent, accent, accent);
        t.SetFont("font", CapWait, UiTheme.Mono);
        t.SetTypeVariation(CapClash, Cap);
        var danger = Palette.Danger;
        Styles(t, CapClash, Flat(raised, danger, 10, 2, 1, 1, 1, 3), Flat(raised, danger.Lightened(0.2f), 10, 2, 1, 1, 1, 3), Flat(raised.Darkened(0.1f), danger, 10, 3, 1, 1, 1, 2),
            Flat(raised with { A = 0.5f }, danger, 10, 2, 1, 1, 1, 3), danger, danger, danger);

        t.SetTypeVariation(LinkText, "Button");
        var bare = new StyleBoxEmpty();
        Styles(t, LinkText, bare, bare, bare, bare, Palette.Muted, accent, muted);
        t.SetStylebox("focus", LinkText, Ring(accent, 1, 2));
        t.SetFontSize("font_size", LinkText, 13);

        t.SetTypeVariation(KeyChip, "PanelContainer");
        // Room above for a capital's accent (É of Échap).
        var key = Flat(none, accent with { A = 0.55f }, 6, 0, 1, 1, 1, 2);
        key.ContentMarginTop = 3;
        key.ContentMarginBottom = 1;
        t.SetStylebox("panel", KeyChip, key);

        t.SetTypeVariation(Popover, "PanelContainer");
        var pop = Flat(Palette.PanelSolid, accent with { A = 0.5f }, 5, 6);
        pop.ShadowColor = new Color(5 / 255f, 6 / 255f, 10 / 255f, 0.7f);
        pop.ShadowSize = 14;
        pop.ShadowOffset = new Vector2(0, 8);
        t.SetStylebox("panel", Popover, pop);

        t.SetStylebox("normal", "LineEdit", Flat(Palette.Bg, Palette.Line, 10, 6));
        t.SetStylebox("read_only", "LineEdit", Flat(Palette.Bg with { A = 0.5f }, Palette.Line with { A = 0.5f }, 10, 6));
        var typing = Flat(none, accent, 10, 6);
        typing.DrawCenter = false;
        t.SetStylebox("focus", "LineEdit", typing);

        // A switch, for a setting on or off: the knob on the left in grey, on the right in amber.
        t.SetIcon("unchecked", "CheckButton", Switch(false, false));
        t.SetIcon("checked", "CheckButton", Switch(true, false));
        t.SetIcon("unchecked_disabled", "CheckButton", Switch(false, true));
        t.SetIcon("checked_disabled", "CheckButton", Switch(true, true));
        foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled" }) t.SetStylebox(state, "CheckButton", bare);
        t.SetStylebox("focus", "CheckButton", Ring(accent));
        screens = t;
        return t;
    }

    /// <summary>The switch's picture: 46 by 26, its knob 16 pixels square, 4 from the edge.</summary>
    static Texture2D Switch(bool on, bool disabled)
    {
        const int W = 46, H = 26, Knob = 16, Gap = 4;
        var img = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);
        var edge = on ? Palette.Accent : Palette.Line;
        // The amber tint as it shows over the panel.
        var fill = on ? PanelTone.Lerp(Palette.Accent, 0.16f) : Palette.Raised;
        var knob = on ? Palette.Accent : Palette.Muted;
        var a = disabled ? 0.45f : 1f;
        img.Fill(edge with { A = a });
        img.FillRect(new Rect2I(1, 1, W - 2, H - 2), fill with { A = a });
        img.FillRect(new Rect2I(on ? W - Gap - Knob : Gap, Gap + 1, Knob, Knob), knob with { A = a });
        // Rounded a little, as the boxes are: the corner pixels go.
        foreach (var (x, y) in new[] { (0, 0), (W - 1, 0), (0, H - 1), (W - 1, H - 1) }) img.SetPixel(x, y, new Color(0, 0, 0, 0));
        return ImageTexture.CreateFromImage(img);
    }

    /// <summary>A button of the menu. Its action runs once the click is over, as it may rebuild the screen under it.</summary>
    Button Btn(string text, Action act, string? variation = null, string? key = null)
    {
        // Passing the mouse on lets the wheel scroll the panel over a button.
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(0, 40), FocusMode = Control.FocusModeEnum.All, MouseFilter = Control.MouseFilterEnum.Pass };
        if (variation is not null) b.ThemeTypeVariation = variation;
        b.Pressed += () => Callable.From(act).CallDeferred();
        if (variation == Primary) Sfx.Confirms(b);
        first ??= b;
        if (key is not null) keyed[key] = b;
        return b;
    }

    /// <summary>An entry of the home column: what it opens is said under the column while it is pointed at or focused. `lead`: the one to start with, in amber.</summary>
    Button Nav(string text, Action act, string hint, bool lead = false, string? key = null)
    {
        var b = Btn(text, act, lead ? NavLead : NavItem, key);
        b.CustomMinimumSize = new Vector2(300, 44);
        b.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        b.Alignment = HorizontalAlignment.Left;
        Hinted(b, hint);
        return b;
    }

    /// <summary>Says `hint` under the home column while the entry is pointed at or focused.</summary>
    void Hinted(Button b, string hint)
    {
        b.MouseEntered += () => Hint(hint);
        b.FocusEntered += () => Hint(hint);
        b.MouseExited += () =>
        {
            if (!b.HasFocus()) Hint("");
        };
    }

    static HFlowContainer Flow(int gap = 8)
    {
        var flow = new HFlowContainer();
        flow.AddThemeConstantOverride("h_separation", gap);
        flow.AddThemeConstantOverride("v_separation", gap);
        return flow;
    }

    static VBoxContainer Section(string title, params Control[] items)
    {
        var s = new VBoxContainer();
        s.AddThemeConstantOverride("separation", 8);
        s.AddChild(Heading(title));
        foreach (var i in items) s.AddChild(i);
        return s;
    }

    /// <summary>A setting with its name above it.</summary>
    static VBoxContainer Labelled(string label, Control item)
    {
        var s = new VBoxContainer();
        s.AddThemeConstantOverride("separation", 5);
        s.AddChild(UiTheme.Text(label, Palette.Muted, 13));
        s.AddChild(item);
        return s;
    }

    /// <summary>Room that pushes the home entries toward the middle of the column.</summary>
    static Control Spacer(float ratio = 1) => new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill, SizeFlagsStretchRatio = ratio, MouseFilter = Control.MouseFilterEnum.Ignore };

    static Label Title(string text)
    {
        var l = UiTheme.Text(text, size: 28);
        l.AddThemeFontOverride("font", Bold);
        return l;
    }

    static Label Heading(string text)
    {
        var l = UiTheme.Text(text, Palette.Text, 16);
        l.AddThemeFontOverride("font", Bold);
        return l;
    }

    static Label Strong(string text, bool on)
    {
        var l = UiTheme.Text(text, on ? Palette.Accent : Palette.Text);
        l.AddThemeFontOverride("font", Bold);
        l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        return l;
    }

    static Label Small(string text, Color? color = null)
    {
        var l = UiTheme.Text(text, color ?? Palette.Muted, 13);
        l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        return l;
    }

    static Label Paragraph(string text, Color? color = null, int size = UiTheme.FontSize)
    {
        var l = UiTheme.Text(text, color, size);
        l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        return l;
    }

    static T Faced<T>(T c, int size, Font? face = null) where T : Control
    {
        c.AddThemeFontOverride("font", face ?? UiTheme.TextFace);
        c.AddThemeFontSizeOverride("font_size", size);
        return c;
    }

    static Label Note(string text) => Paragraph(text, Palette.Muted, 14);

    static TextureRect Picture(Texture2D tex, Vector2 size) => new()
    {
        Texture = tex, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        CustomMinimumSize = size, MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin,
    };

    // A choice that opens over the screen (the lobby's list of modes).

    /// <summary>The choice open over the screen, with the shade that closes it on a click outside, and the button that opened it.</summary>
    Control? popover;
    Button? popoverFrom;

    /// <summary>
    /// Opens `content` in a panel under the button `from` (above it if the screen ends first),
    /// lined up with its left edge, or its right one with `alignRight`. A click outside, Échap or a
    /// choice closes it; the focus goes to `focus`, and back to `from` once it is closed.
    /// </summary>
    void OpenPopover(Button from, Control content, Control? focus, bool alignRight = false)
    {
        ClosePopover(false);
        // The screen's own look goes with what opens over it.
        var shade = new Control { MouseFilter = Control.MouseFilterEnum.Stop, Theme = frame.Theme, TextureFilter = frame.TextureFilter };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var panel = new PanelContainer { ThemeTypeVariation = Popover };
        // A click outside closes it; one on its buttons passes up to here too, and is theirs.
        shade.GuiInput += e =>
        {
            if (e is not InputEventMouseButton { Pressed: true } || panel.GetGlobalRect().HasPoint(shade.GetGlobalMousePosition())) return;
            shade.AcceptEvent();
            Callable.From(() => ClosePopover(true)).CallDeferred();
        };
        root.AddChild(shade);
        panel.AddChild(content);
        shade.AddChild(panel);
        panel.ResetSize();
        var at = from.GetGlobalRect();
        var size = panel.GetCombinedMinimumSize();
        var x = alignRight ? at.End.X - size.X : at.Position.X;
        var y = at.End.Y + 4;
        if (y + size.Y > root.Size.Y - 8) y = at.Position.Y - 4 - size.Y;
        panel.Position = new Vector2(Math.Clamp(x, 8, Math.Max(8, root.Size.X - size.X - 8)), Math.Max(8, y));
        if (!Settings.Current.ReduceMotion)
        {
            panel.Modulate = Colors.Transparent;
            var drop = panel.CreateTween().SetParallel();
            drop.TweenProperty(panel, "modulate:a", 1.0, 0.14);
            drop.TweenProperty(panel, "position:y", panel.Position.Y, 0.14).From(panel.Position.Y - 4);
        }
        popover = shade;
        popoverFrom = from;
        if (focus is Control f) Callable.From(() =>
        {
            if (IsInstanceValid(f) && f.IsInsideTree()) f.GrabFocus(!viaKeys);
        }).CallDeferred();
    }

    /// <summary>Closes the choice open over the screen; `refocus`: its button takes the focus back.</summary>
    void ClosePopover(bool refocus)
    {
        if (popover is null) return;
        popover.QueueFree();
        popover = null;
        if (refocus && popoverFrom is not null && IsInstanceValid(popoverFrom) && popoverFrom.IsInsideTree()) popoverFrom.GrabFocus(!viaKeys);
        popoverFrom = null;
    }
}
