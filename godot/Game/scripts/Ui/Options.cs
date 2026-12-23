// The options, on the main menu's options screen and in the pause menu's dialog: changes
// apply and are saved right away. Port of src/ui/options.ts, grouped by what they touch; each
// setting a row, its name (and a line of help) on the left, its control on the right: a switch,
// chips for a short choice, a list for a long one, a slider, a line of text.
using Godot;
using SandboxShip.Core;

namespace SandboxShip.Ui;

public static class Options
{
    /// <summary>The options' pages, each a tab: what a player looks for is on one screen, without scrolling.</summary>
    public enum Page { General, Display, Sound, Access, Quick }

    public static readonly (Page Page, string Name)[] Pages =
        [(Page.General, "Général"), (Page.Display, "Affichage"), (Page.Sound, "Son"), (Page.Access, "Accessibilité")];

    /// <summary>The page shown last, on the menu or in battle: the options open on it again.</summary>
    public static Page Shown { get; set; }

    /// <summary>
    /// The settings of a page, in rows under a heading per group. `focusable`: reachable with the
    /// keyboard, as on the menu; in battle, Space and Enter stay the game's.
    /// </summary>
    public static VBoxContainer Body(Page page, bool focusable = false) => Build(page, focusable, false);

    /// <summary>
    /// What a player changes in the middle of a game, for the game menu (GameMenu): sound, play, display; the same rows as
    /// the pages. `inBattle`: the battle view's turrets, else the campaign's automatic resolution.
    /// </summary>
    public static VBoxContainer Quick(bool inBattle, bool focusable) => Build(Page.Quick, focusable, inBattle);

    static VBoxContainer Build(Page page, bool focusable, bool inBattle)
    {
        var s = Settings.Current;
        var focus = focusable ? Control.FocusModeEnum.All : Control.FocusModeEnum.None;
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 0);
        void Head(string name)
        {
            var head = new MarginContainer();
            head.AddThemeConstantOverride("margin_top", 16);
            head.AddChild(UiTheme.Text(name, Palette.Muted, 13));
            box.AddChild(head);
        }
        Label Add(string label, Control control, string? hint = null, string? tip = null)
        {
            var (row, help) = Row(label, control, hint, tip);
            box.AddChild(row);
            return help;
        }
        Label Switch(string label, Func<Settings, bool> get, Action<Settings, bool> set, string? hint = null, Action<bool>? then = null)
        {
            var toggle = new CheckButton { ButtonPressed = get(s), FocusMode = focus, AccessibilityName = label, MouseFilter = Control.MouseFilterEnum.Pass };
            toggle.Toggled += on =>
            {
                set(s, on);
                then?.Invoke(on);
                s.Save();
            };
            return Add(label, toggle, hint);
        }

        void Sound()
        {
            Add("Volume de la musique", Volume(s, focus, "Volume de la musique", x => x.MusicVolume, (x, v) => x.MusicVolume = v));
            Add("Volume des effets", Volume(s, focus, "Volume des effets", x => x.Volume, (x, v) => x.Volume = v));
            Switch("Couper le son", x => x.Muted, (x, v) => x.Muted = v, $"Touche {Bindings.Label(Bindings.Mute)} en bataille.");
        }
        void MiniMap() => Switch("Mini-carte de la galaxie", x => x.MiniMap, (x, v) => x.MiniMap = v, "Sur la carte de la campagne, quand la vue est zoomée.");
        void Abilities() => Switch("Mes vaisseaux utilisent leurs capacités seuls quand c'est utile", x => x.AutoAbilities, (x, v) => x.AutoAbilities = v);
        void Turrets() => Add("Tourelles de vaisseau", Chips("Tourelles de vaisseau", ["Toujours", "Cachées en grande bataille"], (int)s.Turrets, focus, i => s.Turrets = (TurretsShown)i), tip:
            $"Au-delà de {Sim.Crowd.Hide} vaisseaux moyens ou grands à l'écran, leurs tourelles ne sont plus dessinées (elles reviennent sous {Sim.Crowd.Show}) : l'image coûte moins cher dans les grandes batailles.");

        switch (page)
        {
            case Page.Quick:
                Head("Son");
                Sound();
                Head("Jeu");
                Abilities();
                if (inBattle) Turrets();
                else Switch("Résoudre seules les batailles écrasantes en ma faveur", x => x.AutoResolveWon, (x, v) => x.AutoResolveWon = v);
                Head("Affichage");
                if (!inBattle) MiniMap();
                ScalePart(s, focus, Add);
                FpsPart(s, focus, Add, Switch);
                break;
            case Page.General:
                // Each language keeps its own name, in any language.
                var languages = Chips("Langue du jeu", Languages.Select(l => l.Name), Array.FindIndex(Languages, l => l.Code == Lang.Current), focus, i =>
                {
                    s.Language = Languages[i].Code;
                    Lang.Apply(s.Language);
                });
                foreach (var chip in languages.GetChildren().OfType<Button>()) chip.AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled;
                Add("Langue du jeu", languages);
                Switch("Déplacer la vue quand le pointeur touche un bord de l'écran", x => x.EdgePan, (x, v) => x.EdgePan = v);
                MiniMap();
                Switch("Toujours afficher les barres de coque et de bouclier", x => x.AlwaysBars, (x, v) => x.AlwaysBars = v);
                Head("Combat");
                Abilities();
                Head("Campagne");
                Switch("Résoudre seules les batailles écrasantes en ma faveur", x => x.AutoResolveWon, (x, v) => x.AutoResolveWon = v);
                // Only on the menu: in battle, a name could not change any more.
                if (focusable)
                {
                    Head("Multijoueur");
                    Add("Nom du joueur", Field("Nom du joueur", s.PlayerName, "", Sim.Net.LobbyRoom.MaxName, text => s.PlayerName = text), "Celui que voient les autres joueurs.");
                    Add("Serveur en ligne", Field("Serveur en ligne", s.MasterAddress, $"adresse:{Sim.Net.Relay.DefaultPort}", 100, text => s.MasterAddress = text.Trim()), "Vide : parties du réseau local seulement.");
                }
                Head("Mises à jour");
                Switch("Vérifier au lancement si une nouvelle version est sortie", x => x.CheckUpdates, (x, v) => x.CheckUpdates = v);
                break;
            case Page.Display:
                DisplayPart(s, focus, Add, Switch);
                // What the battle view draws, lighter for a modest machine: ships' turrets in a crowd, the fog's picture.
                Head("Grandes batailles");
                Turrets();
                Add("Qualité du brouillard", Chips("Qualité du brouillard", ["Fine", "Allégée"], (int)s.Fog, focus, i => s.Fog = (FogQuality)i), tip:
                    "Allégée : le brouillard de guerre est dessiné plus grossièrement et moins souvent, ses bords un peu plus flous, pour soulager le processeur graphique. Ce qui est caché le reste.");
                break;
            case Page.Sound:
                Sound();
                break;
            case Page.Access:
                Switch("Réduire les animations", x => x.ReduceMotion, (x, v) => x.ReduceMotion = v, "Ouverture, menus, secousses de la vue.");
                // Colors told apart with any color blindness, and each side's shape beside its bars (Palette).
                Add("Couleurs des camps", Chips("Couleurs des camps", ["Standard", "Adaptées aux daltoniens"], (int)s.Colors, focus, i => s.Colors = (SideColors)i),
                    "Des couleurs que chaque daltonisme courant distingue, une par camp, et sa forme à côté de ses barres, sur la minicarte et au salon.");
                break;
        }
        return box;
    }

    /// <summary>
    /// A setting's row: its name and a line of help (hidden while empty) on the left, its control
    /// on the right, a line under it. The help's label comes back, for a row whose help changes.
    /// </summary>
    static (Control Row, Label Help) Row(string label, Control control, string? hint, string? tip)
    {
        var row = new VBoxContainer();
        row.AddThemeConstantOverride("separation", 0);
        var pad = new MarginContainer();
        pad.AddThemeConstantOverride("margin_top", 9);
        pad.AddThemeConstantOverride("margin_bottom", 9);
        var line = new HBoxContainer();
        line.AddThemeConstantOverride("separation", 24);
        var words = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        words.AddThemeConstantOverride("separation", 0);
        var name = UiTheme.Text(label);
        name.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        name.CustomMinimumSize = new Vector2(160, 0);
        if (tip is not null) name.TooltipText = tip;
        if (tip is not null) name.MouseFilter = Control.MouseFilterEnum.Pass;
        words.AddChild(name);
        var help = UiTheme.Text(hint ?? "", Palette.Muted, 12);
        help.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        help.CustomMinimumSize = new Vector2(160, 0);
        help.Visible = !string.IsNullOrEmpty(hint);
        words.AddChild(help);
        line.AddChild(words);
        control.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        control.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
        if (tip is not null && control is Container chips) foreach (var b in chips.GetChildren().OfType<Control>()) b.TooltipText = tip;
        line.AddChild(control);
        pad.AddChild(line);
        row.AddChild(pad);
        row.AddChild(new ColorRect { Color = Palette.Line with { A = 0.7f }, CustomMinimumSize = new Vector2(0, 1), MouseFilter = Control.MouseFilterEnum.Ignore });
        return (row, help);
    }

    /// <summary>A help line set or emptied, shown only with something to say.</summary>
    static void Say(Label help, string text)
    {
        help.Text = text;
        help.Visible = text.Length > 0;
    }

    /// <summary>The languages, each named in itself.</summary>
    static readonly (string Code, string Name)[] Languages = [(Lang.French, "Français"), (Lang.English, "English")];

    /// <summary>The window, the scale of what is drawn, the sync and the frame cap, each applied as it is chosen.</summary>
    static void DisplayPart(Settings s, Control.FocusModeEnum focus, Func<string, Control, string?, string?, Label> add,
        Func<string, Func<Settings, bool>, Action<Settings, bool>, string?, Action<bool>?, Label> toggle)
    {
        var sizes = Display.Sizes().ToList();
        var size = sizes.FindIndex(z => z.X == s.WindowWidth && z.Y == s.WindowHeight);
        // A size set by hand in the file, or too big for this screen, is still shown as it is.
        if (size < 0)
        {
            sizes.Insert(0, new Vector2I(s.WindowWidth, s.WindowHeight));
            size = 0;
        }
        var sizeChoice = List("Taille de la fenêtre", sizes.Select(z => $"{z.X} × {z.Y}"), size, focus, i =>
        {
            (s.WindowWidth, s.WindowHeight) = (sizes[i].X, sizes[i].Y);
            Display.Window();
        });
        sizeChoice.Disabled = s.Display != DisplayMode.Windowed;
        Label? sizeHelp = null;
        add("Mode", Chips("Mode", ["Fenêtre", "Plein écran", "Plein écran sans bordure"], (int)s.Display, focus, i =>
        {
            s.Display = (DisplayMode)i;
            sizeChoice.Disabled = s.Display != DisplayMode.Windowed;
            if (sizeHelp is not null) Say(sizeHelp, sizeChoice.Disabled ? "En fenêtre seulement." : "");
            Display.Window();
        }), null, null);
        sizeHelp = add("Taille de la fenêtre", sizeChoice, sizeChoice.Disabled ? "En fenêtre seulement." : null, null);
        ScalePart(s, focus, add);
        FpsPart(s, focus, add, toggle);
    }

    /// <summary>The scale of what is drawn.</summary>
    static void ScalePart(Settings s, Control.FocusModeEnum focus, Func<string, Control, string?, string?, Label> add)
    {
        // Automatic first, until a scale is chosen: it follows the window's size. Each named as it is,
        // past 100 % too, where HudKit.Percent, made for shares, stops.
        static string Scaled(double x) => $"{HudKit.N(Math.Round(x * 100))} %";
        var scales = Display.Scales.ToList();
        var scale = scales.FindIndex(x => Math.Abs(x - s.UiScale) < 0.001);
        add("Échelle de l'interface", List("Échelle de l'interface", scales.Select(Scaled).Prepend($"Automatique ({Scaled(Display.AutoScale())})"),
            !s.UiScaleChosen ? 0 : 1 + (scale < 0 ? scales.IndexOf(1.0) : scale), focus, i =>
        {
            (s.UiScaleChosen, s.UiScale) = i == 0 ? (false, 1.0) : (true, scales[i - 1]);
            Display.Scale();
        }), null, null);
    }

    /// <summary>The vertical sync and the frame cap it overrules.</summary>
    static void FpsPart(Settings s, Control.FocusModeEnum focus, Func<string, Control, string?, string?, Label> add,
        Func<string, Func<Settings, bool>, Action<Settings, bool>, string?, Action<bool>?, Label> toggle)
    {
        // The cap is for when the sync is off: with it, the screen sets the pace, and the choice waits.
        var fps = Array.IndexOf(Display.FpsLimits, s.MaxFps);
        var fpsChoice = List("Images par seconde", Display.FpsLimits.Select(n => n == 0 ? "Sans limite" : n.ToString()), fps < 0 ? Display.FpsLimits.Length - 1 : fps, focus, i =>
        {
            s.MaxFps = Display.FpsLimits[i];
            Display.Fps();
        });
        fpsChoice.Disabled = s.VSync;
        fpsChoice.TooltipText = "La limite quand la synchronisation verticale est coupée. Sans effet quand elle est active : l'écran donne alors le rythme.";
        Label? fpsHelp = null;
        toggle("Synchronisation verticale", x => x.VSync, (x, v) => x.VSync = v, "Évite les déchirures de l'image.", on =>
        {
            fpsChoice.Disabled = on;
            if (fpsHelp is not null) Say(fpsHelp, on ? "Ignorée avec la synchronisation verticale." : "");
            Display.Sync();
        });
        fpsHelp = add("Images par seconde", fpsChoice, s.VSync ? "Ignorée avec la synchronisation verticale." : null, null);
    }

    /// <summary>Chips side by side for a short choice, the one chosen lit; saved and applied as it is picked.</summary>
    static HBoxContainer Chips(string name, IEnumerable<string> items, int selected, Control.FocusModeEnum focus, Action<int> pick)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 4);
        var chips = new List<Button>();
        foreach (var (item, i) in items.Select((item, i) => (item, i)))
        {
            var chip = new Button
            {
                Text = item, ThemeTypeVariation = i == selected ? Menu.ChipOn : Menu.Chip, CustomMinimumSize = new Vector2(32, 34), FocusMode = focus,
                MouseFilter = Control.MouseFilterEnum.Pass, AccessibilityName = $"{name} : {item}",
            };
            chip.Pressed += () =>
            {
                foreach (var (other, j) in chips.Select((c, j) => (c, j))) other.ThemeTypeVariation = j == i ? Menu.ChipOn : Menu.Chip;
                pick(i);
                Settings.Current.Save();
            };
            chips.Add(chip);
            row.AddChild(chip);
        }
        return row;
    }

    /// <summary>A list for a long choice, saved and applied as it is picked.</summary>
    static OptionButton List(string name, IEnumerable<string> items, int selected, Control.FocusModeEnum focus, Action<int> pick)
    {
        var choice = new OptionButton { CustomMinimumSize = new Vector2(240, 36), FocusMode = focus, AccessibilityName = name, FitToLongestItem = false };
        foreach (var item in items) choice.AddItem(item);
        choice.Selected = selected;
        choice.ItemSelected += i =>
        {
            pick((int)i);
            Settings.Current.Save();
        };
        return choice;
    }

    /// <summary>A line of text, saved as it is typed.</summary>
    static LineEdit Field(string name, string text, string placeholder, int max, Action<string> set)
    {
        var input = new LineEdit { Text = text, PlaceholderText = placeholder, MaxLength = max, CustomMinimumSize = new Vector2(240, 38), AccessibilityName = name };
        input.TextChanged += typed =>
        {
            set(typed);
            Settings.Current.Save();
        };
        return input;
    }

    /// <summary>A volume: a slider and its value.</summary>
    static HBoxContainer Volume(Settings s, Control.FocusModeEnum focus, string name, Func<Settings, double> get, Action<Settings, double> set)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        var value = UiTheme.Text(HudKit.Percent(get(s)));
        value.CustomMinimumSize = new Vector2(48, 0);
        value.HorizontalAlignment = HorizontalAlignment.Right;
        var volume = new HSlider
        {
            MinValue = 0, MaxValue = 100, Step = 5, Value = Math.Round(get(s) * 100), CustomMinimumSize = new Vector2(220, 0), FocusMode = focus,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, AccessibilityName = name,
        };
        volume.ValueChanged += v =>
        {
            set(s, v / 100);
            value.Text = HudKit.Percent(get(s));
            s.Save();
        };
        row.AddChild(volume);
        row.AddChild(value);
        return row;
    }

    /// <summary>The options dialog of the pause menu, a tab a page; `onClose` runs when it is closed.</summary>
    public static PanelContainer Panel(Action onClose)
    {
        var p = HudKit.Panel(24, 24);
        // The menu's look: its switches and chips, as on the options screen.
        p.Theme = Menu.Screens;
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 16);
        p.AddChild(box);
        var title = HudKit.Text("Options", size: 22, bold: true);
        box.AddChild(title);
        var tabs = HudKit.Row(4);
        box.AddChild(tabs);
        // Taller than the screen leaves room for, the settings scroll.
        var screen = ((SceneTree)Engine.GetMainLoop()).Root.GetVisibleRect().Size;
        var scroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            CustomMinimumSize = new Vector2(640, Math.Max(240, Math.Min(460, screen.Y - 260))),
        };
        box.AddChild(scroll);
        var buttons = new Dictionary<Page, Button>();
        void Open(Page page)
        {
            Shown = page;
            foreach (var (key, b) in buttons) HudKit.Outline(b, key == page ? Palette.Accent : null, square: true);
            foreach (var child in scroll.GetChildren()) child.QueueFree();
            var body = Body(page);
            body.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            // Clear of the scroll bar.
            var pad = new MarginContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            pad.AddThemeConstantOverride("margin_right", 14);
            pad.AddChild(body);
            scroll.AddChild(pad);
        }
        foreach (var (page, name) in Pages) buttons[page] = tabs.Add(HudKit.Button(name, () => Open(page), height: 36));
        Open(Shown);
        var close = HudKit.Primary(HudKit.Button("Fermer", onClose));
        close.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
        box.AddChild(close);
        return p;
    }
}
