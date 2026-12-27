// The options, on the main menu's options screen and in the pause menu's dialog: changes
// apply and are saved right away. Port of src/ui/options.ts, grouped by what they touch; each
// setting a row, its name (and a line of help) on the left, its control on the right: a switch,
// chips for a short choice, a list for a long one, a slider, a line of text.
using Godot;
using SandboxShip.Core;
using SandboxShip.Sim;

namespace SandboxShip.Ui;

public static class Options
{
    /// <summary>The options' pages, each a tab: what a player looks for is on one screen, without scrolling.</summary>
    public enum Page { General, Display, Graphics, Sound, Access, Quick }

    public static readonly (Page Page, string Name)[] Pages =
        [(Page.General, "Général"), (Page.Display, "Affichage"), (Page.Graphics, "Graphique"), (Page.Sound, "Son"), (Page.Access, "Accessibilité")];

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
        HBoxContainer TurretChips(Action? then = null) => Chips("Tourelles de vaisseau", ["Toujours", "Cachées en grande bataille"], (int)s.Turrets, focus, i =>
        {
            s.Turrets = (TurretsShown)i;
            then?.Invoke();
        });
        void Turrets(HBoxContainer chips) => Add("Tourelles de vaisseau", chips, tip:
            $"Au-delà de {Sim.Crowd.Hide} vaisseaux moyens ou grands à l'écran, leurs tourelles ne sont plus dessinées (elles reviennent sous {Sim.Crowd.Show}) : l'image coûte moins cher dans les grandes batailles.");

        switch (page)
        {
            case Page.Quick:
                Head("Son");
                Sound();
                Head("Jeu");
                Abilities();
                if (inBattle) Turrets(TurretChips());
                else Switch("Résoudre seules les batailles écrasantes en ma faveur", x => x.AutoResolveWon, (x, v) => x.AutoResolveWon = v);
                Head("Affichage");
                if (!inBattle) MiniMap();
                ScalePart(s, focus, Add);
                FpsPart(s, focus, Add);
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
                DisplayPart(s, focus, Add);
                break;
            case Page.Graphics:
            {
                // What the battle view draws, lighter for a modest machine or richer for a strong one: all at once, or one by one.
                HBoxContainer quality = null!, effects = null!, lights = null!, hulls = null!, turrets = null!, fog = null!;
                void Changed() => Light(quality, Array.IndexOf(Qualities, Quality.Of(s)));
                quality = Chips("Qualité", ["Basse", "Équilibrée", "Maximale"], Array.IndexOf(Qualities, Quality.Of(s)), focus, i =>
                {
                    (s.Effects, s.Lights, s.SmoothHulls, s.Turrets, s.Fog) = (Qualities[i].Effects, Qualities[i].Lights, Qualities[i].SmoothHulls, Qualities[i].Turrets, Qualities[i].Fog);
                    Render.Plating.Smooth();
                    foreach (var (row, on) in new[] { (effects, (int)s.Effects), (lights, s.Lights ? 1 : 0), (hulls, s.SmoothHulls ? 1 : 0), (turrets, (int)s.Turrets), (fog, (int)s.Fog) }) Light(row, on);
                });
                Add("Qualité", quality, "Règle d'un coup tout ce qui suit.");
                Head("Détail");
                effects = Chips("Fumée, feu et débris", ["Réduits", "Normaux", "Riches"], (int)s.Effects, focus, i =>
                {
                    s.Effects = (EffectsAmount)i;
                    Changed();
                });
                Add("Fumée, feu et débris", effects, "Riches : pour une carte graphique dédiée.");
                lights = Chips("Lueurs", ["Coupées", "Actives"], s.Lights ? 1 : 0, focus, i =>
                {
                    s.Lights = i == 1;
                    Changed();
                });
                Add("Lueurs", lights, "La lumière des moteurs, des tirs et des explosions.");
                hulls = Chips("Contours des vaisseaux", ["Bruts", "Lissés"], s.SmoothHulls ? 1 : 0, focus, i =>
                {
                    s.SmoothHulls = i == 1;
                    Render.Plating.Smooth();
                    Changed();
                });
                Add("Contours des vaisseaux", hulls, "Lissés : moins d'escaliers sur une coque de biais.");
                turrets = TurretChips(Changed);
                Turrets(turrets);
                fog = Chips("Qualité du brouillard", ["Fine", "Allégée"], (int)s.Fog, focus, i =>
                {
                    s.Fog = (FogQuality)i;
                    Changed();
                });
                Add("Qualité du brouillard", fog, tip:
                    "Allégée : le brouillard de guerre est dessiné plus grossièrement et moins souvent, ses bords un peu plus flous, pour soulager le processeur graphique. Ce qui est caché le reste.");
                // Which one draws, on a computer with two: the engine takes the dedicated one unless told otherwise (--gpu-index).
                Head("Matériel");
                var card = UiTheme.Text(RenderingServer.GetVideoAdapterName());
                card.AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled;
                // Some drivers add their own name and version to it: on two lines rather than past the panel.
                (card.AutowrapMode, card.CustomMinimumSize, card.HorizontalAlignment) = (TextServer.AutowrapMode.WordSmart, new Vector2(380, 0), HorizontalAlignment.Right);
                Add("Carte graphique utilisée", card);
                break;
            }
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

    /// <summary>What a level of quality sets.</summary>
    readonly record struct Quality(EffectsAmount Effects, bool Lights, bool SmoothHulls, TurretsShown Turrets, FogQuality Fog)
    {
        public static Quality Of(Settings s) => new(s.Effects, s.Lights, s.SmoothHulls, s.Turrets, s.Fog);
    }

    /// <summary>The levels offered, light first; the middle one is what the settings start as.</summary>
    static readonly Quality[] Qualities =
    [
        new(EffectsAmount.Light, false, false, TurretsShown.NotInCrowds, FogQuality.Light),
        Quality.Of(new Settings()),
        new(EffectsAmount.Rich, true, true, TurretsShown.Always, FogQuality.Fine),
    ];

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
    static void DisplayPart(Settings s, Control.FocusModeEnum focus, Func<string, Control, string?, string?, Label> add)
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
        FpsPart(s, focus, add);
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

    /// <summary>How the frames follow the screen, and the cap for when it does not set the pace.</summary>
    static void FpsPart(Settings s, Control.FocusModeEnum focus, Func<string, Control, string?, string?, Label> add)
    {
        var fps = Array.IndexOf(Display.FpsLimits, s.MaxFps);
        var fpsChoice = List("Images par seconde", Display.FpsLimits.Select(n => n == 0 ? "Sans limite" : n.ToString()), fps < 0 ? Display.FpsLimits.Length - 1 : fps, focus, i =>
        {
            s.MaxFps = Display.FpsLimits[i];
            Display.Fps();
        });
        Label? syncHelp = null, fpsHelp = null;
        void Explain()
        {
            Say(syncHelp!, s.Sync switch
            {
                FrameSync.Off => "Le moins de retard, mais l'image peut se déchirer.",
                FrameSync.Adaptive => "Comme « Active », mais l'image se déchire au lieu de saccader quand le jeu ralentit.",
                FrameSync.Fast => "Fast Sync (NVIDIA) ou Enhanced Sync (AMD) : peu de retard, sans déchirure. Utile au double des images de l'écran, donc sans limite.",
                FrameSync.Variable => "Pour un écran à fréquence variable, activée dans le pilote NVIDIA ou AMD. Le jeu reste juste sous la fréquence de l'écran.",
                _ => "Évite les déchirures de l'image.",
            });
            fpsChoice.Disabled = s.Sync is not (FrameSync.Off or FrameSync.Fast);
            Say(fpsHelp!, s.Sync == FrameSync.Variable ? $"{Display.Cap()} au plus, d'après l'écran." : fpsChoice.Disabled ? "L'écran donne le rythme." : "");
        }
        var sync = List("Synchronisation verticale", ["Coupée", "Active", "Adaptative", "Rapide", "G-SYNC / FreeSync"], (int)(s.Sync ?? FrameSync.On), focus, i =>
        {
            s.Sync = (FrameSync)i;
            Display.Sync();
            Explain();
            // The engine finds out as it draws what the card does not have.
            ((SceneTree)Engine.GetMainLoop()).CreateTimer(0.3).Timeout += () =>
            {
                if (GodotObject.IsInstanceValid(syncHelp) && !Display.SyncHeld) Say(syncHelp, "Cette carte graphique ne la propose pas : « Active » la remplace.");
            };
        });
        syncHelp = add("Synchronisation verticale", sync, null, null);
        fpsHelp = add("Images par seconde", fpsChoice, null, null);
        Explain();
    }

    /// <summary>The chip `on` of a row lit, the others not; none for a number outside it.</summary>
    static void Light(HBoxContainer row, int on)
    {
        foreach (var (chip, i) in row.GetChildren().OfType<Button>().Select((c, i) => (c, i))) chip.ThemeTypeVariation = i == on ? Menu.ChipOn : Menu.Chip;
    }

    /// <summary>Chips side by side for a short choice, the one chosen lit; saved and applied as it is picked.</summary>
    static HBoxContainer Chips(string name, IEnumerable<string> items, int selected, Control.FocusModeEnum focus, Action<int> pick)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 4);
        foreach (var (item, i) in items.Select((item, i) => (item, i)))
        {
            var chip = new Button
            {
                Text = item, ThemeTypeVariation = i == selected ? Menu.ChipOn : Menu.Chip, CustomMinimumSize = new Vector2(32, 34), FocusMode = focus,
                MouseFilter = Control.MouseFilterEnum.Pass, AccessibilityName = $"{name} : {item}",
            };
            chip.Pressed += () =>
            {
                Light(row, i);
                pick(i);
                Settings.Current.Save();
            };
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
