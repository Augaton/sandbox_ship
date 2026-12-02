// Main menu: a column on the left over a fight that plays behind it, then the new game's modes
// and lobby (Menu.Lobby.cs), the options, the controls and the credits in a wider panel that
// slides out from it. Started as a port of src/ui/menu.ts; the layout and the backdrop fight
// are this version's.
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
    public const string Version = "2.3.0";

    enum Screen { Home, Modes, Lobby, Options, Controls, Credits, Multiplayer, Replays, Load, Profile, Codex }

    /// <summary>Width of the panel: the home column, the wider panel of the other screens, a little more for the lobby's six rows.</summary>
    const float HomeWidth = 420, Width = 780, LobbyWidth = 860;
    /// <summary>The panel's padding; on the right, the scroll bar takes the gutter.</summary>
    const float PadX = 48, PadTop = 44, PadBottom = 28, Gutter = 14;
    /// <summary>The veil fades out over this many pixels past the panel.</summary>
    const float Fade = 220;
    /// <summary>
    /// A new screen: the panel slides to its width while the content comes in from the left;
    /// its parts fade in one after the other, top to bottom.
    /// </summary>
    const double Slide = 0.28, Rise = 0.22, Stagger = 0.04, StaggerMax = 0.4;
    const float Enter = 28;

    static int NewSeed() => Random.Shared.Next(1, 1_000_000);

    Screen screen;
    Control root = null!, veil = null!, frame = null!;
    VBoxContainer header = null!, body = null!;
    HBoxContainer footer = null!;
    ScrollContainer scroll = null!;
    float width = HomeWidth;
    /// <summary>How far left of its place the content is, sliding in; how much the panel's edge glows amber, fading.</summary>
    float shift, glow;
    Tween? sliding, appearing;
    Control? preview;
    /// <summary>The buttons of the screen shown: the first one, and those a click rebuilds the screen from.</summary>
    Button? first;
    readonly Dictionary<string, Button> keyed = [];
    /// <summary>The home entry that opened the screen shown: it has the focus again on the way back.</summary>
    string? opener;
    /// <summary>Whether the last input was a key: only then does the focused button show it.</summary>
    bool viaKeys;

    /// <summary>The fight behind the menu, a new one each time the last one is over.</summary>
    BattleScreen? demo;
    ColorRect curtain = null!;
    HBoxContainer caption = null!;
    bool nextRound;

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
        root = new Control { Theme = MenuTheme() };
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

        // Anchored to the screen's height: whatever its content asks for a moment, it comes back to it.
        frame = new MarginContainer();
        frame.SetAnchorsPreset(Control.LayoutPreset.LeftWide);
        frame.AddThemeConstantOverride("margin_left", (int)PadX);
        frame.AddThemeConstantOverride("margin_top", (int)PadTop);
        frame.AddThemeConstantOverride("margin_right", (int)(PadX - Gutter));
        frame.AddThemeConstantOverride("margin_bottom", (int)PadBottom);
        root.AddChild(frame);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 20);
        frame.AddChild(column);
        header = new VBoxContainer();
        header.AddThemeConstantOverride("separation", 8);
        column.AddChild(header);
        scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        column.AddChild(scroll);
        var content = new MarginContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        content.AddThemeConstantOverride("margin_right", (int)Gutter);
        scroll.AddChild(content);
        body = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        body.AddThemeConstantOverride("separation", 22);
        content.AddChild(body);
        // The footer ends where the content does, short of the scroll bar's gutter.
        var foot = new MarginContainer();
        foot.AddThemeConstantOverride("margin_right", (int)Gutter);
        column.AddChild(foot);
        footer = new HBoxContainer();
        footer.AddThemeConstantOverride("separation", 8);
        foot.AddChild(footer);
        root.Resized += Fit;

        foreach (var l in Remembered()) lobbies[l.Mode] = l;
        var start = Dev.Menu switch
        {
            "new" => Screen.Modes,
            "controls" => Screen.Controls,
            "credits" => Screen.Credits,
            "load" => Screen.Load,
            "options" => Screen.Options,
            "multiplayer" or "join" => Screen.Multiplayer,
            "replays" => Screen.Replays,
            "profile" => Screen.Profile,
            "codex" => Screen.Codex,
            "skirmish" => Screen.Lobby,
            var m when m.StartsWith("lobby-", StringComparison.Ordinal) => Screen.Lobby,
            var m when m.StartsWith("options-", StringComparison.Ordinal) => Screen.Options,
            _ => Screen.Home,
        };
        // A page of the options: options-display, options-sound...
        if (start == Screen.Options && Enum.TryParse<Options.Page>(Dev.Menu.Replace("options-", ""), true, out var page)) Options.Shown = page;
        if (start is Screen.Modes or Screen.Lobby) opener = "new";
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
        if (!e.IsActionPressed("ui_cancel") || screen == Screen.Home) return;
        GetViewport().SetInputAsHandled();
        Back();
    }

    public override void _Process(double delta)
    {
        NetTick();
        // Who fights behind, as long as it keeps clear of the panel: three or four sides ran under the lobby's buttons.
        // Its minimum size, not its place: a hidden control keeps the size it had.
        caption.Visible = root.Size.X + caption.OffsetRight - caption.GetCombinedMinimumSize().X >= frame.Position.X + frame.Size.X;
        if (demo is null) return;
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

    /// <summary>Who fights behind the menu, at the bottom right.</summary>
    void Caption()
    {
        foreach (var child in caption.GetChildren()) child.QueueFree();
        if (demo is null) return;
        var sides = demo.Opts.Demo && demo.World is { } w ? w.Factions.Values.ToList() : [];
        for (var i = 0; i < sides.Count; i++)
        {
            if (i > 0 && i == sides.Count - 1) caption.AddChild(Shadowed("contre"));
            caption.AddChild(Picture(Logos.Emblem(sides[i].Race, 1, Palette.SideRgb(sides[i].Id, sides[i].Color)), new Vector2(16, 16)));
            caption.AddChild(Shadowed(Factions.Defs[sides[i].Race].Name + (i < sides.Count - 2 ? "," : "")));
        }
    }

    /// <summary>Small text that stays readable over the ships passing under it.</summary>
    static Label Shadowed(string text)
    {
        var l = UiTheme.Text(text, Palette.Muted, 13);
        l.AddThemeConstantOverride("outline_size", 4);
        l.AddThemeColorOverride("font_outline_color", Palette.Bg);
        return l;
    }

    /// <summary>
    /// The veil under the panel: on the home screen a shade that fades from the left edge into
    /// the fight, with no edge; wider, a panel dark enough to read on, then the fade. It goes from
    /// one to the other as the panel slides.
    /// </summary>
    void DrawVeil()
    {
        var h = veil.Size.Y;
        var solid = Palette.Bg with { A = 0.9f };
        var clear = Palette.Bg with { A = 0 };
        var panel = Math.Clamp((width - HomeWidth) / (Width - HomeWidth), 0, 1);
        var edge = width * panel;
        if (edge > 0) veil.DrawRect(new Rect2(0, 0, edge, h), solid);
        veil.DrawPolygon([new(edge, 0), new(width + Fade, 0), new(width + Fade, h), new(edge, h)], [solid, clear, clear, solid]);
        if (panel > 0) veil.DrawLine(new Vector2(width, 0), new Vector2(width, h), Palette.Line.Lerp(Palette.Accent, glow) with { A = (0.35f + 0.5f * glow) * panel }, 1);
    }

    // Screens.

    /// <summary>The panel follows its width; the veil, and the fight's framing, with it.</summary>
    void Fit()
    {
        frame.OffsetLeft = shift;
        frame.OffsetRight = width + shift;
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

    static float WidthOf(Screen s) => s switch { Screen.Home => HomeWidth, Screen.Lobby or Screen.Multiplayer or Screen.Codex => LobbyWidth, _ => Width };

    /// <summary>How deep a screen is: home, a screen it opens, the lobby past the modes. Going deeper sounds as opening, back as closing.</summary>
    static int Depth(Screen s) => s switch { Screen.Home => 0, Screen.Lobby => 2, _ => 1 };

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
        var from = opener;
        Show(Screen.Home);
        if (from is not null) Settle(keyed.GetValueOrDefault(from), 0);
    }

    /// <summary>
    /// Shows a screen: the panel slides to its width, its edge flares amber, the content slides and
    /// fades in; at once with calmer motion asked for (the options).
    /// </summary>
    void Show(Screen next, bool animate = true)
    {
        if (animate && Depth(next) != Depth(screen)) Sfx.Play(Depth(next) > Depth(screen) ? Sound.Open : Sound.Close);
        screen = next;
        Build();
        var to = WidthOf(next);
        sliding?.Kill();
        if (animate && !Settings.Current.ReduceMotion)
        {
            sliding = CreateTween().SetParallel().SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
            sliding.TweenMethod(Callable.From<float>(SetWidth), width, to, Slide);
            sliding.TweenMethod(Callable.From<float>(SetShift), -Enter, 0f, Slide + 0.12).SetTrans(Tween.TransitionType.Expo);
            sliding.TweenMethod(Callable.From<float>(SetGlow), 1f, 0f, 0.6);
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

    /// <summary>The parts of the screen fade in one after the other: title, note, sections, cards and entries, then the footer.</summary>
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

    /// <summary>The children of a container, those of its columns and grids taken one by one, two levels down.</summary>
    static IEnumerable<Control> Parts(Control container, int depth)
    {
        foreach (var child in container.GetChildren().OfType<Control>())
        {
            if (depth < 2 && child is VBoxContainer or GridContainer)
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
        preview = null;
        switch (screen)
        {
            case Screen.Home: Home(); break;
            case Screen.Modes: ModeCards(); break;
            case Screen.Lobby: LobbyScreen(); break;
            case Screen.Multiplayer: MultiplayerScreen(); break;
            case Screen.Options:
                Titled("Options", "Les changements s'appliquent tout de suite. Échap : retour");
                header.AddChild(OptionsTabs());
                body.AddChild(Options.Body(Options.Shown, true));
                footer.AddChild(Btn("Retour", Back));
                break;
            case Screen.Controls:
                Titled("Options", "Clique une touche, puis appuie sur la nouvelle. Échap : retour");
                header.AddChild(OptionsTabs());
                body.AddChild(new KeysEditor());
                body.AddChild(Section("Souris et touches fixes, en bataille", Controls.List(Controls.BattleFixed, 330)));
                body.AddChild(Section("Souris et touches fixes, sur la carte galactique", Controls.List(Controls.GalaxyFixed, 330)));
                footer.AddChild(Btn("Retour", Back));
                break;
            case Screen.Replays: ReplaysScreen(); break;
            case Screen.Profile: ProfileScreen(); break;
            case Screen.Load: LoadScreen(); break;
            case Screen.Codex:
                Titled("Codex", "Qui bat qui : chaque classe, ses armes et ses contres. Échap : retour");
                // It fills the panel, and scrolls its list and its detail each on its own.
                body.AddChild(new Codex(Faction.Klaed, true, Dev.Codex));
                footer.AddChild(Btn("Retour", Back));
                break;
            case Screen.Credits:
                Titled("Crédits");
                body.AddChild(Paragraph("Sprites : packs Void (flottes, environnement, vaisseau principal) de Foozle, et Space Breaker de zintoki, tous en CC0. Merci à eux."));
                body.AddChild(Paragraph("Vaisseaux des Errants, Rempart, Transporteur, Titan, Léviathan, Colosse, Artillerie, Corvette, Brouilleur et Croiseur furtif : dessinés par le jeu dans la manière de ces packs."));
                body.AddChild(Paragraph("Emblèmes, logo et jeu : Sandbox Ship."));
                body.AddChild(Paragraph("Fait avec Godot Engine. Logo Godot : Andrea Calabró, CC BY 4.0 ; son texte est éclairci pour le fond sombre."));
                footer.AddChild(Btn("Retour", Back));
                break;
        }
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
            flow.AddChild(Btn(label, () =>
            {
                open();
                Build();
                Settle(keyed.GetValueOrDefault(k), 0);
            }, on ? On : null, k));
        }
        return flow;
    }

    /// <summary>The options' pages, then the keys.</summary>
    HFlowContainer OptionsTabs() => Tabs([
        .. Options.Pages.Select(p => (p.Page.ToString(), p.Name, screen == Screen.Options && Options.Shown == p.Page, (Action)(() =>
        {
            screen = Screen.Options;
            Options.Shown = p.Page;
        }))),
        ("controls", "Commandes", screen == Screen.Controls, () => screen = Screen.Controls),
    ]);

    /// <summary>The player's record, then the replays.</summary>
    HFlowContainer ProfileTabs() => Tabs(
        ("profile", "Statistiques et succès", screen == Screen.Profile, () => screen = Screen.Profile),
        ("replays", "Rediffusions", screen == Screen.Replays, () => screen = Screen.Replays));

    void Titled(string title, string? note = null)
    {
        header.AddChild(Title(title));
        var l = Note(note ?? "Échap : retour");
        l.CustomMinimumSize = new Vector2(280, 0);
        header.AddChild(l);
    }

    void Home()
    {
        opener = null;
        var latest = SaveSlots.Latest(Campaign.GalaxyScreen.SaveDir);
        var battle = BattleStore.Latest();
        body.AddChild(Spacer(1.3f));
        var logo = Picture(Logos.Logo(5), new Vector2(345, 45));
        logo.AccessibilityName = "Sandbox Ship";
        body.AddChild(logo);
        var tagline = Note("Stratégie spatiale en temps réel");
        tagline.CustomMinimumSize = new Vector2(0, 56);
        tagline.VerticalAlignment = VerticalAlignment.Top;
        body.AddChild(tagline);

        var nav = new VBoxContainer();
        nav.AddThemeConstantOverride("separation", 0);
        // "Continuer" takes up the most recent save, a campaign's or a battle's.
        if (latest is not null || battle is not null)
        {
            var under = new VBoxContainer();
            under.AddThemeConstantOverride("separation", 0);
            if (battle?.Info is { } info && (latest is null || battle.SavedAt > latest.Info.SavedAt))
            {
                nav.AddChild(Nav("Continuer la bataille", () => LoadBattle(battle.Path), true));
                under.AddChild(Paragraph(ReplayStore.Title(info.Options, info.Sandbox), Palette.Muted, 13));
                under.AddChild(Paragraph(BattleStore.Line(info), Palette.Muted, 13));
            }
            else if (latest is not null)
            {
                nav.AddChild(Nav("Continuer la campagne", () => Main.Instance.StartCampaign(new MenuChoice { Load = latest.Path }), true));
                under.AddChild(Paragraph(SaveLine(latest), Palette.Muted, 13));
            }
            var gap = new MarginContainer();
            gap.AddThemeConstantOverride("margin_bottom", 12);
            gap.AddChild(under);
            nav.AddChild(gap);
            nav.AddChild(Nav("Charger une partie", () => Open(Screen.Load, "load"), key: "load"));
        }
        // The tutorial is with the modes, the replays in the profile, the keys in the options;
        // the tutorial shows here too until a first battle is played.
        nav.AddChild(Nav("Nouvelle partie", () => OpenModes(false), latest is null && battle is null, "new"));
        if (PlayerProfile.Current.Stats.Battles == 0) nav.AddChild(Nav("Didacticiel", () => Main.Instance.StartBattle(Tutorial.Options()), key: "tutorial"));
        nav.AddChild(Nav("Multijoueur", () => Open(Screen.Multiplayer, "multi"), key: "multi"));
        nav.AddChild(Nav("Profil", () => Open(Screen.Profile, "profile"), key: "profile"));
        nav.AddChild(Nav("Codex", () => Open(Screen.Codex, "codex"), key: "codex"));
        nav.AddChild(Nav("Options", () => Open(Screen.Options, "options"), key: "options"));
        nav.AddChild(Nav("Quitter", Main.Instance.QuitGame));
        body.AddChild(nav);
        body.AddChild(Spacer(0.5f));
        footer.AddChild(UiTheme.Text($"Version {Version}", Palette.Muted, 13));
        footer.AddChild(new Control { CustomMinimumSize = new Vector2(12, 0), MouseFilter = Control.MouseFilterEnum.Ignore });
        footer.AddChild(FooterLink("Crédits", () => Open(Screen.Credits, "credits"), "credits"));
        if (Updates.Page is not null) footer.AddChild(NewerLink());
    }

    /// <summary>A quiet entry beside the version, in its size.</summary>
    Button FooterLink(string text, Action act, string? key = null)
    {
        var b = Btn(text, act, NavItem, key);
        b.CustomMinimumSize = new Vector2(0, 0);
        b.AddThemeFontSizeOverride("font_size", 13);
        return b;
    }

    /// <summary>A newer version is out: a quiet line beside the version, that opens its release page.</summary>
    Button NewerLink()
    {
        var b = FooterLink($"Nouvelle version {Updates.Newer} disponible", () => OS.ShellOpen(Updates.Page!));
        b.AddThemeColorOverride("font_color", Palette.Accent);
        b.TooltipText = "Ouvre la page de la version sur GitHub";
        return b;
    }

    /// <summary>The answer came while the home screen shows: the line joins its footer.</summary>
    void OnNewer()
    {
        if (screen == Screen.Home && IsInstanceValid(footer)) footer.AddChild(NewerLink());
    }

    /// <summary>What a save holds: its name if the player gave it one, then race, planets and date.</summary>
    static string SaveLine(SaveSlots.Slot s)
    {
        var when = DateTimeOffset.FromUnixTimeMilliseconds(s.Info.SavedAt).ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
        var what = $"{Factions.Defs[s.Info.Race].Name}, {s.Info.Planets} planète{(s.Info.Planets > 1 ? "s" : "")}, le {when}";
        return string.IsNullOrWhiteSpace(s.Info.Name) ? what : $"« {s.Info.Name.Trim()} », {what}";
    }

    /// <summary>The save whose "Supprimer" was pressed once ("campaign:id", "battle:id"): a second press deletes it.</summary>
    string? deleting;
    /// <summary>Why the battle save last chosen could not be taken up.</summary>
    string? loadProblem;

    /// <summary>
    /// The saves, the campaign's and the battles', the most recent first: a click on one loads it;
    /// "Supprimer", twice, deletes it. A battle save that cannot be read is listed with why.
    /// </summary>
    void LoadScreen()
    {
        Titled("Charger une partie", "La plus récente en premier. Échap : retour");
        if (loadProblem is not null) body.AddChild(Paragraph(loadProblem, Palette.Danger, 14));
        var campaigns = SaveSlots.List(Campaign.GalaxyScreen.SaveDir);
        var battles = BattleStore.List();
        if (campaigns.Count == 0 && battles.Count == 0)
        {
            body.AddChild(Paragraph("Aucune sauvegarde. Une campagne se sauvegarde seule en cours de partie, une bataille quand on la quitte ; « Sauvegarder », dans leur menu, en garde une de plus.", Palette.Muted, 14));
        }
        var list = new VBoxContainer();
        list.AddThemeConstantOverride("separation", 8);
        var rows = campaigns.Select(s => (s.Info.SavedAt, Row: (Func<Control>)(() => CampaignRow(s))))
            .Concat(battles.Select(b => (b.SavedAt, Row: (Func<Control>)(() => BattleRow(b)))));
        foreach (var (_, row) in rows.OrderByDescending(r => r.SavedAt)) list.AddChild(row());
        body.AddChild(list);
        footer.AddChild(Btn("Retour", Back));
    }

    Control CampaignRow(SaveSlots.Slot s)
    {
        var title = s.IsAuto ? "Sauvegarde automatique" : string.IsNullOrWhiteSpace(s.Info.Name) ? "Sauvegarde" : s.Info.Name.Trim();
        var when = DateTimeOffset.FromUnixTimeMilliseconds(s.Info.SavedAt).ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
        var line = $"Campagne : {Factions.Defs[s.Info.Race].Name}, {s.Info.Planets} planète{(s.Info.Planets > 1 ? "s" : "")}, le {when}";
        return SaveRow($"campaign:{s.Id}", title, [line], () => Main.Instance.StartCampaign(new MenuChoice { Load = s.Path }),
            () => SaveSlots.Delete(Campaign.GalaxyScreen.SaveDir, s.Id));
    }

    Control BattleRow(BattleSaves.Slot s)
    {
        string[] lines = s.Info is { } i
            ? [ReplayStore.Title(i.Options, i.Sandbox), BattleStore.Line(i) + (i.Version != Version ? $", version {i.Version}" : "")]
            : [s.Problem ?? BattleSaves.Unreadable];
        return SaveRow($"battle:{s.Id}", s.Info is null ? $"{s.Id}{BattleSaves.Extension}" : BattleStore.Title(s), lines,
            s.Info is null ? null : () => LoadBattle(s.Path), () => BattleSaves.Delete(BattleStore.Folder, s.Id));
    }

    /// <summary>A save in the list: its title and lines, a click to load it (none for one that cannot be read), and its "Supprimer".</summary>
    Control SaveRow(string key, string title, string[] lines, Action? load, Action delete)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        void Fill(VBoxContainer col)
        {
            var name = UiTheme.Text(title);
            name.AddThemeFontOverride("font", Bold);
            name.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            col.AddChild(name);
            foreach (var line in lines) col.AddChild(Small(line));
        }
        if (load is not null) row.AddChild(Tile($"load:{key}", false, load, $"Charger : {title}", Fill));
        else
        {
            var broken = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            Fill(broken);
            row.AddChild(broken);
        }
        var confirm = deleting == key;
        var button = Btn(confirm ? "Confirmer" : "Supprimer", () => DeleteSave(key, delete), key: $"delete:{key}");
        button.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        button.CustomMinimumSize = new Vector2(130, 40);
        if (confirm) button.AddThemeColorOverride("font_color", Palette.Danger);
        button.TooltipText = confirm ? "Supprimer pour de bon" : "Supprimer cette sauvegarde (il faut confirmer)";
        row.AddChild(button);
        return row;
    }

    /// <summary>A first press asks to confirm; the second deletes the save.</summary>
    void DeleteSave(string key, Action delete)
    {
        if (deleting != key)
        {
            deleting = key;
            Rebuild($"delete:{key}");
            return;
        }
        deleting = null;
        delete();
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
        if (focus is not null && IsInstanceValid(focus) && focus.IsInsideTree()) focus.GrabFocus(!viaKeys);
        scroll.ScrollVertical = scrollTo;
    }

    /// <summary>
    /// A choice drawn as a card: a button under, its content on top; `on` outlines it in amber.
    /// `art`: a sprite in the card's right end, its own room, fading toward the text and brighter
    /// under the pointer. `corner`: how many play it, in the bottom right corner over the picture;
    /// the text keeps clear of that line, however long it runs.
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

    // Building blocks, after the menu classes of src/ui/hud.css.

    /// <summary>Theme variations: the amber call to action, a choice that is on (aria-pressed), and the home entries.</summary>
    const string Primary = "MenuPrimary", On = "MenuOn", NavItem = "MenuNav", NavMain = "MenuNavMain";

    static readonly Font Bold = new SystemFont
    {
        FontNames = ((SystemFont)UiTheme.Mono).FontNames, FontWeight = 700, Antialiasing = TextServer.FontAntialiasing.Gray,
    };

    static Theme? theme;

    /// <summary>A home entry: bare text, brighter or amber under the pointer or the keys, as in the menus of the older shooters.</summary>
    static StyleBoxEmpty Bare() => new() { ContentMarginLeft = 0, ContentMarginRight = 12, ContentMarginTop = 4, ContentMarginBottom = 4 };

    /// <summary>A card's picture, away from the pointer.</summary>
    static readonly Color Dim = new(1, 1, 1, 0.7f);
    /// <summary>The right end of a card left to its picture, and how far past it, toward the text, the picture fades out.</summary>
    const float ArtRoom = 96, ArtFade = 40;
    /// <summary>The height of a card's corner line, kept free under its text: a long description ran under "2 à 6 joueurs".</summary>
    const int CornerRoom = 14;

    /// <summary>
    /// A sprite lying on the right of a card, nose to the right, its tail fading out toward the
    /// text; the card cuts what goes past it.
    /// </summary>
    static Control Art(string key)
    {
        var tex = Assets.Frame(key);
        var (atlas, region) = tex is AtlasTexture a ? (a.Atlas, a.Region) : (tex, new Rect2(Vector2.Zero, tex.GetSize()));
        var art = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, ClipContents = true, Modulate = Dim };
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

    /// <summary>The menus' look, for the dialogs of a battle or of the galaxy too: their buttons as the menu's.</summary>
    public static Theme Look => MenuTheme();

    /// <summary>The shared theme, in 16 pixels as the web menu, with its variations.</summary>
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

        foreach (var nav in new[] { NavItem, NavMain })
        {
            t.SetTypeVariation(nav, "Button");
            foreach (var state in new[] { "normal", "disabled", "hover", "pressed", "hover_pressed", "focus" }) t.SetStylebox(state, nav, Bare());
            t.SetColor("font_color", nav, nav == NavMain ? Palette.Text : Palette.Text with { A = 0.72f });
            foreach (var c in new[] { "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color" }) t.SetColor(c, nav, Palette.Accent);
            t.SetFontSize("font_size", nav, 20);
            t.SetConstant("outline_size", nav, 4);
            t.SetColor("font_outline_color", nav, Palette.Bg with { A = 0.6f });
        }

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

    /// <summary>An entry of the home column; `main`: the one to start with, brighter than the others.</summary>
    Button Nav(string text, Action act, bool main = false, string? key = null)
    {
        var b = Btn(text, act, main ? NavMain : NavItem, key);
        b.CustomMinimumSize = new Vector2(0, 40);
        b.Alignment = HorizontalAlignment.Left;
        return b;
    }

    /// <summary>Buttons side by side, one of which is on.</summary>
    HFlowContainer Group<T>(string name, IEnumerable<(T Value, string Label)> items, T current, Action<T> set, Func<T, bool>? disabled = null) where T : struct
    {
        var flow = Flow();
        foreach (var (value, label) in items)
        {
            var key = $"{name}:{value}";
            var b = Btn(label, () => Pick(key, () => set(value)), value.Equals(current) ? On : null, key);
            b.CustomMinimumSize = new Vector2(0, 44);
            b.Disabled = disabled?.Invoke(value) ?? false;
            flow.AddChild(b);
        }
        return flow;
    }

    static HFlowContainer Flow()
    {
        var flow = new HFlowContainer();
        flow.AddThemeConstantOverride("h_separation", 8);
        flow.AddThemeConstantOverride("v_separation", 8);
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
        s.AddThemeConstantOverride("separation", 4);
        s.AddChild(UiTheme.Text(label, Palette.Muted, 13));
        s.AddChild(item);
        return s;
    }

    /// <summary>Room that pushes the home entries toward the middle of the column.</summary>
    static Control Spacer(float ratio = 1) => new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill, SizeFlagsStretchRatio = ratio, MouseFilter = Control.MouseFilterEnum.Ignore };

    static Label Title(string text)
    {
        var l = UiTheme.Text(text, size: 26);
        l.AddThemeFontOverride("font", Bold);
        return l;
    }

    static Label Heading(string text)
    {
        var l = UiTheme.Text(text, Palette.Text, 15);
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

    static Label Small(string text)
    {
        var l = UiTheme.Text(text, Palette.Muted, 13);
        l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        return l;
    }

    static Label Paragraph(string text, Color? color = null, int size = UiTheme.FontSize)
    {
        var l = UiTheme.Text(text, color, size);
        l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        return l;
    }

    static Label Note(string text) => Paragraph(text, Palette.Muted, 14);

    static TextureRect Picture(Texture2D tex, Vector2 size) => new()
    {
        Texture = tex, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        CustomMinimumSize = size, MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin,
    };
}
