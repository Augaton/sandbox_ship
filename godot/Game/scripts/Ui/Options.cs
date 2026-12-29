// The options: their pages, and each setting once, with its name, what it does, its control and
// its default. The main menu's screen and the game's menu show the same pages (OptionsPage); a
// change applies and is saved right away, but for the window's mode and size, which ask first.
using Godot;
using SandboxShip.Core;
using SandboxShip.Sim;
using Pic = SandboxShip.Ui.OptionPicture.Of;

namespace SandboxShip.Ui;

/// <summary>A setting on its page. `Off`: why it cannot be changed now, if so. `Keep`: what puts it back as it is at this moment.</summary>
public sealed record Setting(string Name, Pic Picture, Func<string> About, Control Control, Action Refresh)
{
    /// <summary>Its default, as the page names it; none for what is only shown.</summary>
    public Func<string>? Default { get; init; }
    public Func<bool> Changed { get; init; } = () => false;
    public Action Reset { get; init; } = () => { };
    public Func<Action> Keep { get; init; } = () => () => { };
    public Func<string?> Off { get; init; } = () => null;
}

public static class Options
{
    /// <summary>The options' pages, each a tab: what a player looks for is on one screen, without scrolling.</summary>
    public enum Page { Game, Display, Graphics, Sound, Access, Online, Keys }

    static readonly (Page Page, string Name)[] All =
    [
        (Page.Game, "Jeu"), (Page.Display, "Affichage"), (Page.Graphics, "Graphique"), (Page.Sound, "Son"), (Page.Access, "Accessibilité"),
        (Page.Online, "En ligne"), (Page.Keys, "Commandes"),
    ];

    /// <summary>The pages to choose from. In a game, a name or a server could not change any more.</summary>
    public static IReadOnlyList<(Page Page, string Name)> Pages(bool inGame) => [.. All.Where(p => !inGame || p.Page != Page.Online)];

    public static string NameOf(Page page) => All.First(p => p.Page == page).Name;

    /// <summary>The page shown last, on the menu or in a game: the options open on it again.</summary>
    public static Page Shown { get; set; }

    /// <summary>What a level of quality sets.</summary>
    readonly record struct Quality(EffectsAmount Effects, bool Lights, bool Bloom, bool Sharpen, bool SmoothHulls, TurretsShown Turrets, FogQuality Fog, RenderSize Render)
    {
        public static Quality Of(Settings s) => new(s.Effects, s.Lights, s.Bloom, s.Sharpen, s.SmoothHulls, s.Turrets, s.Fog, s.Render);

        public void Set(Settings s) => (s.Effects, s.Lights, s.Bloom, s.Sharpen, s.SmoothHulls, s.Turrets, s.Fog, s.Render) = (Effects, Lights, Bloom, Sharpen, SmoothHulls, Turrets, Fog, Render);
    }

    /// <summary>A page's settings, by group; a group without a heading has an empty name.</summary>
    public static IReadOnlyList<(string Head, Setting[] Settings)> Groups(Page page, SettingMaker make) => page switch
    {
        Page.Game =>
        [
            ("", [make.Choice("Langue du jeu", Pic.Language, () => "Change tout de suite, sans relancer le jeu.",
                // Each language keeps its own name, in any language.
                s => Lang.Of(s.Language), (s, v) => s.Language = v, [(Lang.French, "Français"), (Lang.English, "English")], () => Lang.Apply(Settings.Current.Language), translated: false)]),
            ("Vue",
            [
                make.Switch("Défiler au bord de l'écran", Pic.EdgePan, () => $"La vue avance quand le pointeur touche un bord. Les touches {Bindings.Movement()} et les flèches marchent dans les deux cas.",
                    s => s.EdgePan, (s, v) => s.EdgePan = v),
                make.Choice("Barres de coque", Pic.Bars, () => "Au besoin : sur les vaisseaux abîmés ou sélectionnés. Toujours : sur tous, coque et bouclier.",
                    s => s.AlwaysBars, (s, v) => s.AlwaysBars = v, [(false, "Au besoin"), (true, "Toujours")]),
                make.Switch("Mini-carte de la galaxie", Pic.MiniMap, () => "Sur la carte de la campagne, un rappel de toute la galaxie quand la vue est zoomée.", s => s.MiniMap, (s, v) => s.MiniMap = v),
            ]),
            ("Combat et campagne",
            [
                make.Choice("Capacités des vaisseaux", Pic.Abilities, () => $"Automatiques : tes vaisseaux s'en servent seuls quand c'est utile. À la main : ils attendent la touche {Bindings.Label(Bindings.Ability)}.",
                    s => s.AutoAbilities, (s, v) => s.AutoAbilities = v, [(true, "Automatiques"), (false, "À la main")]),
                make.Choice("Victoires écrasantes", Pic.AutoResolve, () => "En campagne, une bataille presque sûrement gagnée se règle sans rien demander, ou s'ouvre comme les autres.",
                    s => s.AutoResolveWon, (s, v) => s.AutoResolveWon = v, [(true, "Résolues seules"), (false, "À jouer")]),
            ]),
        ],
        Page.Display =>
        [
            ("Écran",
            [
                make.Choice("Mode", Pic.Window, () => "Sans bordure couvre tout l'écran et laisse passer vite à une autre fenêtre. Un nouveau mode se confirme, sinon l'ancien revient.",
                    s => s.Display, (s, v) => s.Display = v, [(DisplayMode.Windowed, "Fenêtre"), (DisplayMode.Fullscreen, "Plein écran"), (DisplayMode.Borderless, "Sans bordure")], Display.Window, asks: true),
                make.List("Taille de la fenêtre", Pic.Window, () => "Seules les tailles qui tiennent sur ton écran sont proposées. Une nouvelle taille se confirme, sinon l'ancienne revient.",
                    s => new Vector2I(s.WindowWidth, s.WindowHeight), (s, v) => (s.WindowWidth, s.WindowHeight) = (v.X, v.Y),
                    // A size set by hand in the file, or too big for this screen, is still shown as it is.
                    now => Display.Sizes().Contains(now) ? Display.Sizes() : [now, .. Display.Sizes()], z => $"{z.X} × {z.Y}", Display.Window,
                    () => Settings.Current.Display == DisplayMode.Windowed ? null : "En fenêtre seulement.", asks: true),
                // Automatic first, until a scale is chosen: it follows the window's size.
                make.List("Échelle de l'interface", Pic.Scale, () => "Textes, panneaux et boutons. Automatique suit la taille de la fenêtre.",
                    s => s.UiScaleChosen ? Display.Scales.MinBy(x => Math.Abs(x - s.UiScale)) : (double?)null, (s, v) => (s.UiScaleChosen, s.UiScale) = (v is not null, v ?? 1),
                    _ => [null, .. Display.Scales.Select(x => (double?)x)], x => x is { } chosen ? Scaled(chosen) : $"Automatique ({Scaled(Display.AutoScale())})", Display.Scale),
            ]),
            ("Fluidité",
            [
                make.List("Synchro verticale", Pic.Sync, AboutSync, s => s.Sync ?? FrameSync.On, (s, v) => s.Sync = v, _ => Enum.GetValues<FrameSync>(), v => v switch
                {
                    FrameSync.Off => "Coupée", FrameSync.Adaptive => "Adaptative", FrameSync.Fast => "Rapide", FrameSync.Variable => "G-SYNC / FreeSync", _ => "Active",
                }, () =>
                {
                    Display.Sync();
                    // The engine finds out as it draws what the card does not have: AboutSync says so then.
                    ((SceneTree)Engine.GetMainLoop()).CreateTimer(0.3).Timeout += make.Refresh;
                }),
                make.List("Images par seconde", Pic.Fps, () => "La limite quand l'écran ne donne pas le rythme. Plus bas, la machine chauffe moins.",
                    s => s.MaxFps, (s, v) => s.MaxFps = v, now => Display.FpsLimits.Contains(now) ? Display.FpsLimits : [now, .. Display.FpsLimits], n => n == 0 ? "Sans limite" : n.ToString(), Display.Fps,
                    () => Settings.Current.Sync switch
                    {
                        FrameSync.Off or FrameSync.Fast => null,
                        FrameSync.Variable => $"{Display.Cap()} au plus, d'après l'écran.",
                        _ => "L'écran donne le rythme.",
                    }),
            ]),
        ],
        // What the battle view draws, lighter for a modest machine or richer for a strong one: all at once, or one by one.
        Page.Graphics =>
        [
            ("", [make.Choice("Qualité", Pic.Effects, () => "Règle d'un coup tout ce qui suit. Minimale : dessin en pixels, pour une machine très modeste. Basse : garde les vaisseaux lisses et baisse la résolution quand la carte graphique peine.", Quality.Of, (s, v) => v.Set(s),
                [
                    (new(EffectsAmount.Light, false, false, false, false, TurretsShown.NotInCrowds, FogQuality.Light, RenderSize.Auto), "Minimale"),
                    (new(EffectsAmount.Light, true, false, false, true, TurretsShown.NotInCrowds, FogQuality.Light, RenderSize.Auto), "Basse"),
                    (Quality.Of(Settings.Defaults), "Équilibrée"),
                    (new(EffectsAmount.Rich, true, true, true, true, TurretsShown.Always, FogQuality.Fine, RenderSize.Native), "Maximale"),
                ], Render.Plating.Smooth)]),
            ("Détail",
            [
                make.Choice("Fumée, feu et débris", Pic.Effects, () => "Riches : pour une carte graphique dédiée.",
                    s => s.Effects, (s, v) => s.Effects = v, [(EffectsAmount.Light, "Réduits"), (EffectsAmount.Normal, "Normaux"), (EffectsAmount.Rich, "Riches")]),
                make.Switch("Lueurs", Pic.Effects, () => "La lumière des moteurs, des tirs et des explosions.", s => s.Lights, (s, v) => s.Lights = v),
                make.Switch("Halo lumineux", Pic.Effects, () => "Ce qui brille déborde autour, comme à travers un objectif.", s => s.Bloom, (s, v) => s.Bloom = v),
                make.Choice("Style du dessin", Pic.Hulls, () => "Pixels : plus léger. Le changement n'est complet qu'une fois le jeu relancé.",
                    s => s.SmoothHulls, (s, v) => s.SmoothHulls = v, [(false, "Pixels"), (true, "Lisse")], Render.Plating.Smooth),
                make.Choice("Style des vaisseaux", Pic.Hulls, () => "Militaires : métal nu, blindage et peu de peinture. D'origine : les dessins colorés d'avant. Pris en compte au prochain lancement du jeu.",
                    s => s.Ships, (s, v) => s.Ships = v, [(ShipStyle.Military, "Militaires"), (ShipStyle.Classic, "D'origine")]),
                make.Choice("Tourelles de vaisseau", Pic.Turrets, () => $"Au-delà de {Crowd.Hide} vaisseaux moyens ou grands à l'écran, leurs tourelles ne sont plus dessinées. Elles reviennent sous {Crowd.Show}.",
                    s => s.Turrets, (s, v) => s.Turrets = v, [(TurretsShown.Always, "Toujours"), (TurretsShown.NotInCrowds, "Sauf grande bataille")]),
                make.Choice("Brouillard de guerre", Pic.Fog, () => "Allégé : bords plus flous, redessinés moins souvent, pour soulager la carte graphique. Ce qui est caché le reste.",
                    s => s.Fog, (s, v) => s.Fog = v, [(FogQuality.Fine, "Détaillé"), (FogQuality.Light, "Allégé")]),
            ]),
            ("Résolution (AMD FSR 1)",
            [
                make.List("Rendu de la bataille", Pic.Scale, () => "En dessous de 100 %, l'image est calculée plus petite puis agrandie par FSR 1 : plus fluide, un peu moins fin. Automatique : de 50 à 100 %, selon la carte graphique, pour viser 60 images par seconde. 150 % : plus fin, pour une carte graphique puissante. Marche sur toutes les cartes.",
                    s => s.Render, (s, v) => s.Render = v, _ => [RenderSize.Auto, RenderSize.Performance, RenderSize.Balanced, RenderSize.Quality, RenderSize.Native, RenderSize.Super], v => v switch
                    {
                        RenderSize.Auto => "Automatique", RenderSize.Performance => "Performance (50 %)", RenderSize.Balanced => "Équilibré (59 %)", RenderSize.Quality => "Qualité (67 %)", RenderSize.Super => "Suréchantillonné (150 %)", _ => "Natif (100 %)",
                    }),
                make.Switch("Netteté", Pic.Hulls, () => "Le filtre de netteté de FSR (RCAS), en style « Lisse ». Toujours actif quand l'image est agrandie.", s => s.Sharpen, (s, v) => s.Sharpen = v),
            ]),
            // Which one draws, on a computer with two: the engine takes the dedicated one unless told otherwise (--gpu-index).
            ("Matériel", [make.Shown("Carte graphique", Pic.Effects, () => "Celle qui dessine le jeu.", RenderingServer.GetVideoAdapterName())]),
        ],
        Page.Sound =>
        [
            ("",
            [
                make.Volume("Musique", Pic.Music, () => "Menu, galaxie et bataille.", s => s.MusicVolume, (s, v) => s.MusicVolume = v),
                make.Volume("Effets", Pic.Volume, () => "Tirs, explosions, alertes et boutons.", s => s.Volume, (s, v) => s.Volume = v),
                make.Switch("Couper tout le son", Pic.Music, () => $"La touche {Bindings.Label(Bindings.Mute)} fait la même chose en bataille. Les deux volumes sont gardés.", s => s.Muted, (s, v) => s.Muted = v),
            ]),
        ],
        Page.Access =>
        [
            ("",
            [
                make.Switch("Réduire les animations", Pic.Motion, () => "Pas de cartes qui grandissent à l'ouverture, pas de menus qui glissent, pas de secousses de la vue.", s => s.ReduceMotion, (s, v) => s.ReduceMotion = v),
                // Colors told apart with any color blindness, and each side's shape beside its bars (Palette).
                make.Choice("Couleurs des camps", Pic.Colors, () => "Daltoniens : une couleur par camp que chaque daltonisme courant distingue, et une forme à côté des barres, sur la minicarte et au salon.",
                    s => s.Colors, (s, v) => s.Colors = v, [(SideColors.Standard, "Standard"), (SideColors.Adapted, "Daltoniens")]),
            ]),
        ],
        Page.Online =>
        [
            ("",
            [
                make.Field("Nom du joueur", Pic.Name, () => "Celui que voient les autres joueurs, au salon et dans la discussion.", s => s.PlayerName, (s, v) => s.PlayerName = v, "", Sim.Net.LobbyRoom.MaxName),
                make.Field("Serveur en ligne", Pic.Server, () => "Vide : parties du réseau local seulement.", s => s.MasterAddress, (s, v) => s.MasterAddress = v.Trim(), $"adresse:{Sim.Net.Relay.DefaultPort}", 100),
                make.Switch("Chercher les mises à jour", Pic.Updates, () => "Une fois par lancement, sur le menu, si une nouvelle version est sortie.", s => s.CheckUpdates, (s, v) => s.CheckUpdates = v),
            ]),
        ],
        _ => [],
    };

    /// <summary>A scale named as it is, past 100 % too, where HudKit.Percent, made for shares, stops.</summary>
    static string Scaled(double x) => $"{HudKit.N(Math.Round(x * 100))} %";

    static string AboutSync() => !Display.SyncHeld ? "Cette carte graphique ne la propose pas : « Active » la remplace." : Settings.Current.Sync switch
    {
        FrameSync.Off => "Le moins de retard, mais l'image peut se déchirer.",
        FrameSync.Adaptive => "Comme « Active », mais l'image se déchire au lieu de saccader quand le jeu ralentit.",
        FrameSync.Fast => "Fast Sync (NVIDIA) ou Enhanced Sync (AMD) : peu de retard, sans déchirure. Utile au double des images de l'écran, donc sans limite.",
        FrameSync.Variable => "Pour un écran à fréquence variable, activée dans le pilote NVIDIA ou AMD. Le jeu reste juste sous la fréquence de l'écran.",
        _ => "Évite les déchirures de l'image.",
    };
}

/// <summary>
/// Makes the settings of a page and their controls. `picked` runs after each change, once applied
/// and before it is saved, with what undoes it when it must be confirmed. Without `focusable`, the
/// keyboard stays the game's.
/// </summary>
public sealed class SettingMaker(bool focusable, Action<Action?> picked, Action refresh)
{
    static Settings S => Settings.Current;

    readonly Control.FocusModeEnum focus = focusable ? Control.FocusModeEnum.All : Control.FocusModeEnum.None;

    /// <summary>The page's settings shown again as they are.</summary>
    public void Refresh() => refresh();

    void Pick<T>(T value, Func<Settings, T> get, Action<Settings, T> set, Action? apply, bool asks)
    {
        var old = get(S);
        if (EqualityComparer<T>.Default.Equals(old, value)) return;
        void Put(T v)
        {
            set(S, v);
            apply?.Invoke();
        }
        Put(value);
        picked(asks ? () => Put(old) : null);
    }

    Setting Make<T>(string name, Pic picture, Func<string> about, Control control, Action refresh, Func<Settings, T> get, Action<Settings, T> set, Func<T, string> say, Action? apply = null, Func<string?>? off = null, bool asks = false) =>
        new(name, picture, about, control, refresh)
        {
            Default = () => say(get(Settings.Defaults)),
            Changed = () => !EqualityComparer<T>.Default.Equals(get(S), get(Settings.Defaults)),
            Reset = () => Pick(get(Settings.Defaults), get, set, apply, asks),
            Keep = () =>
            {
                var now = get(S);
                return () => Pick(now, get, set, apply, asks);
            },
            Off = off ?? (() => null),
        };

    /// <summary>On or off: a switch, its state in words beside it.</summary>
    public Setting Switch(string name, Pic picture, Func<string> about, Func<Settings, bool> get, Action<Settings, bool> set)
    {
        var toggle = new CheckButton { FocusMode = focus, AccessibilityName = name, MouseFilter = Control.MouseFilterEnum.Pass, SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd | Control.SizeFlags.Expand };
        toggle.AddThemeFontSizeOverride("font_size", 13);
        static string Say(bool on) => on ? "Activé" : "Désactivé";
        toggle.Toggled += on => Pick(on, get, set, null, false);
        Arrows(toggle, by => Pick(by > 0, get, set, null, false));
        return Make(name, picture, about, toggle, () =>
        {
            toggle.SetPressedNoSignal(get(S));
            toggle.Text = Say(get(S));
        }, get, set, Say);
    }

    /// <summary>A short choice: chips side by side, the one chosen lit.</summary>
    public Setting Choice<T>(string name, Pic picture, Func<string> about, Func<Settings, T> get, Action<Settings, T> set, (T Value, string Text)[] items, Action? apply = null, bool asks = false, bool translated = true)
    {
        var row = HudKit.Row(4);
        row.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        foreach (var ((value, text), i) in items.Select((item, i) => (item, i)))
        {
            var chip = new Button
            {
                Text = text, CustomMinimumSize = new Vector2(32, 36), FocusMode = focus, MouseFilter = Control.MouseFilterEnum.Pass, AccessibilityName = $"{name} : {text}",
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, AutoTranslateMode = translated ? Node.AutoTranslateModeEnum.Inherit : Node.AutoTranslateModeEnum.Disabled,
            };
            chip.AddThemeFontSizeOverride("font_size", 13);
            chip.Pressed += () => Pick(value, get, set, apply, asks);
            Arrows(chip, by =>
            {
                if (i + by < 0 || i + by >= items.Length) return;
                row.GetChild<Button>(i + by).GrabFocus();
                Pick(items[i + by].Value, get, set, apply, asks);
            });
            row.AddChild(chip);
        }
        return Make(name, picture, about, row, () =>
        {
            for (var i = 0; i < items.Length; i++)
                row.GetChild<Button>(i).ThemeTypeVariation = EqualityComparer<T>.Default.Equals(items[i].Value, get(S)) ? Menu.ChipOn : Menu.Chip;
        }, get, set, v => items.First(i => EqualityComparer<T>.Default.Equals(i.Value, v)).Text, apply, null, asks);
    }

    /// <summary>A longer choice, one value at a time. `values`: those offered, given the one there is now.</summary>
    public Setting List<T>(string name, Pic picture, Func<string> about, Func<Settings, T> get, Action<Settings, T> set, Func<T, IReadOnlyList<T>> values, Func<T, string> say, Action? apply = null, Func<string?>? off = null, bool asks = false)
    {
        var stepper = new Stepper { FocusMode = focus, AccessibilityName = name };
        // What was offered as it was drawn: once another value is picked, the one set by hand is gone from it.
        IReadOnlyList<T> offered = [];
        stepper.Picked += i => Pick(offered[i], get, set, apply, asks);
        return Make(name, picture, about, stepper, () =>
        {
            offered = values(get(S));
            stepper.Show(say(get(S)), offered.ToList().IndexOf(get(S)), offered.Count, off?.Invoke() is not null);
        }, get, set, say, apply, off, asks);
    }

    /// <summary>A volume: a slider and its value; it waits while the sound is off.</summary>
    public Setting Volume(string name, Pic picture, Func<string> about, Func<Settings, double> get, Action<Settings, double> set)
    {
        var row = HudKit.Row(10);
        row.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var value = UiTheme.Text("");
        value.CustomMinimumSize = new Vector2(52, 0);
        value.HorizontalAlignment = HorizontalAlignment.Right;
        var slider = new HSlider
        {
            MinValue = 0, MaxValue = 100, Step = 5, CustomMinimumSize = new Vector2(120, 36), FocusMode = focus, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, AccessibilityName = name,
        };
        slider.ValueChanged += v => Pick(v / 100, get, set, null, false);
        row.AddChild(slider);
        row.AddChild(value);
        return Make(name, picture, about, row, () =>
        {
            slider.SetValueNoSignal(Math.Round(get(S) * 100));
            slider.Editable = !S.Muted;
            row.Modulate = new Color(1, 1, 1, S.Muted ? 0.5f : 1);
            value.Text = HudKit.Percent(get(S));
        }, get, set, HudKit.Percent, off: () => S.Muted ? "Son coupé." : null);
    }

    /// <summary>A line of text, saved as it is typed.</summary>
    public Setting Field(string name, Pic picture, Func<string> about, Func<Settings, string> get, Action<Settings, string> set, string placeholder, int max)
    {
        var input = new LineEdit { PlaceholderText = placeholder, MaxLength = max, CustomMinimumSize = new Vector2(120, 38), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, AccessibilityName = name };
        input.TextChanged += typed => Pick(typed, get, set, null, false);
        return Make(name, picture, about, input, () =>
        {
            // Only when it is another text: the caret stays where the player types, and so does a last space.
            if (input.Text.Trim() != get(S).Trim()) input.Text = get(S);
        }, get, set, v => v.Length == 0 ? "vide" : v);
    }

    /// <summary>What the player reads and does not choose.</summary>
    public Setting Shown(string name, Pic picture, Func<string> about, string text)
    {
        var label = UiTheme.Text(text, size: 13);
        label.AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled;
        // Some drivers add their own name and version to a card's: on two lines rather than past the panel.
        (label.AutowrapMode, label.SizeFlagsHorizontal, label.HorizontalAlignment) = (TextServer.AutowrapMode.WordSmart, Control.SizeFlags.ExpandFill, HorizontalAlignment.Right);
        return new(name, picture, about, label, () => { });
    }

    /// <summary>← and → change the value of the control that has the keyboard.</summary>
    static void Arrows(Control control, Action<int> move) => control.GuiInput += ev =>
    {
        var by = ev.IsActionPressed("ui_left", true) ? -1 : ev.IsActionPressed("ui_right", true) ? 1 : 0;
        if (by == 0) return;
        control.AcceptEvent();
        move(by);
    };
}

/// <summary>
/// One value of several between two arrows, a mark for each under it: a click on its left half or
/// ← takes the one before, on its right half or → the one after; Entrée goes round.
/// </summary>
public sealed partial class Stepper : Button
{
    const float Arrow = 34;
    int at, count;
    /// <summary>Where the press came from: the left half, the right one, or the keyboard.</summary>
    int side;

    public event Action<int>? Picked;

    public Stepper()
    {
        CustomMinimumSize = new Vector2(120, 36);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        MouseFilter = MouseFilterEnum.Pass;
        AddThemeFontSizeOverride("font_size", 14);
    }

    public void Show(string text, int index, int values, bool off)
    {
        (Text, at, count, Disabled) = (text, index, values, off);
        QueueRedraw();
    }

    public override void _GuiInput(InputEvent ev)
    {
        if (ev is InputEventMouseButton click) side = click.Position.X < Size.X / 2 ? -1 : 1;
        else if (ev is InputEventKey or InputEventJoypadButton) side = 0;
        var by = ev.IsActionPressed("ui_left", true) ? -1 : ev.IsActionPressed("ui_right", true) ? 1 : 0;
        if (by == 0) return;
        AcceptEvent();
        Go(at + by);
    }

    public override void _Pressed() => Go(side == 0 ? (at + 1) % Math.Max(1, count) : at + side);

    void Go(int to)
    {
        if (!Disabled && to >= 0 && to < count && to != at) Picked?.Invoke(to);
    }

    public override void _Draw()
    {
        var mid = Size.Y / 2;
        foreach (var (x, by) in new[] { (Arrow / 2, -1), (Size.X - Arrow / 2, 1) })
        {
            var open = !Disabled && at + by >= 0 && at + by < count;
            DrawPolyline([new(x - by * 3, mid - 5), new(x + by * 2, mid), new(x - by * 3, mid + 5)], open ? Palette.Text : Palette.Line, 2, true);
        }
        if (count < 2) return;
        var wide = (Size.X - 2 * Arrow - 8 + 3) / count;
        for (var i = 0; i < count; i++) DrawRect(new Rect2(Arrow + 4 + i * wide, Size.Y - 6, wide - 3, 2), i == at && !Disabled ? Palette.Accent : Palette.Line);
    }
}
