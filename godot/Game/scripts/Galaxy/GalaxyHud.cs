// Panels over the galaxy map: top bar, planet panel (planet, buildings, ships, research),
// planet summary under the pointer, messages and dialogs. Like the battle HUD, it reads the
// simulation and calls its commands. Port of src/ui/galaxyHud.ts; built with the battle
// HUD's blocks (Ui/HudKit.cs).
using Godot;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;
using SandboxShip.Ui;

namespace SandboxShip.Campaign;

public partial class GalaxyHud : CanvasLayer
{
    const double RefreshMs = 100;
    static readonly int[] Speeds = [1, 2, 4];
    static readonly ShipClass[] ShipyardClasses = [.. Ships.All.Where(c => !Ships.Defs[c].FromHangar)];
    static readonly GalaxyBuildKind[] Buildings =
    [
        GalaxyBuildKind.Station, GalaxyBuildKind.Mine, GalaxyBuildKind.Platform, GalaxyBuildKind.PlatformTier,
        GalaxyBuildKind.Lab, GalaxyBuildKind.Academy, GalaxyBuildKind.RepairDock, GalaxyBuildKind.IonCannon, GalaxyBuildKind.Landmark, GalaxyBuildKind.StarLance,
        GalaxyBuildKind.Institute,
    ];

    enum Tab { Planet, Buildings, Ships, Research }

    static readonly (Tab Id, string Label)[] Tabs = [(Tab.Planet, "Planète"), (Tab.Buildings, "Bâtiments"), (Tab.Ships, "Vaisseaux"), (Tab.Research, "Recherche")];

    readonly GalaxyScreen scene;
    Control root = null!;
    Label credits = null!, income = null!, owned = null!, researching = null!;
    readonly List<(Button B, int Speed)> speedButtons = [];
    VBoxContainer body = null!;
    readonly ToastStack toasts = new();
    Control? modal;
    /// <summary>The dialog's first button, which the web version focuses: Enter presses it.</summary>
    Button? modalFirst;
    /// <summary>What Échap does in the open dialog when it does not just close it: back to the dialog it came from.</summary>
    Action? modalBack;
    /// <summary>The open dialog waits for its answer: Échap leaves it.</summary>
    bool modalStays;
    /// <summary>The menu or the help stopped time, and starts it again when they close.</summary>
    bool heldByDialog;
    /// <summary>The player was told of a defeat when they fell: the campaign's end only says who won.</summary>
    bool defeatTold;
    PanelContainer tip = null!;
    VBoxContainer tipBox = null!;
    Vector2 tipAt;
    /// <summary>Under the top bar: alone, that time stands still; over the network, what holds the galaxy for everyone.</summary>
    PanelContainer banner = null!;
    Label bannerText = null!;
    Tab tab = Tab.Planet;
    double timer;
    string lastPanel = "";
    /// <summary>Planet and fleet the send quantities were typed for: they are kept only while both stay the same.</summary>
    string lastFleet = "";
    readonly List<(LabelButton B, GalaxyBuild Build)> buttons = [];
    /// <summary>The mercenaries switch of the ships tab: a click hires at once, for more, instead of queueing.</summary>
    bool hiring;
    readonly Dictionary<TechId, LabelButton> techButtons = [];
    readonly List<(ShipClass Cls, SpinBox Box)> sendShips = [];
    readonly List<(HeroId Hero, CheckBox Box)> sendHeroes = [];
    /// <summary>Parts of the panel updated in place: progress of the first build and research, fleet condition, occupation.</summary>
    ColorRect? buildBar, researchBar;
    Label? condition, occupation;
    /// <summary>Winning over an independent planet: what it costs or how it goes, and the button to start.</summary>
    Label? courtLabel;
    Button? courtButton;
    Button? hireButton;

    public GalaxyHud(GalaxyScreen scene) => this.scene = scene;

    Galaxy G => scene.Galaxy;
    Side Player => scene.Player;
    /// <summary>The player's race: its ship prices and heroes.</summary>
    Faction Race => G.Factions[Player].Race;

    /// <summary>A side as the panels name it: by its race; over the network, another player's by its name too, "Bob (Nairan)".</summary>
    string NameOf(Side side)
    {
        if (side == Galaxies.Independent) return "Indépendants";
        var race = Factions.Defs[Galaxies.RaceOf(G, side)].Name;
        return side != Player && G.Humans.TryGetValue(side, out var name) ? $"{name} ({race})" : race;
    }

    public static string DescribeShips(ShipCounts ships, IEnumerable<HeroId>? heroes = null)
    {
        var parts = (heroes ?? []).Select(h => $"{Heroes.Defs[h].Name} ({Heroes.Defs[h].Title.ToLowerInvariant()})")
            .Concat(ShipyardClasses.Where(c => ships.Of(c) > 0).Select(c => $"{ships.Of(c)}× {Ships.Defs[c].Name}"))
            .ToList();
        return parts.Count > 0 ? string.Join(", ", parts) : "aucun vaisseau";
    }

    /// <summary>"8 vétérans, dont 1 élite"; nothing without veterans.</summary>
    public static string DescribeVeterans(RankCounts ranks)
    {
        var all = ranks.Total();
        var elite = ranks.Total(Veterans.MaxRank);
        if (all == 0) return "";
        return elite > 0 ? $"{all} vétéran{(all > 1 ? "s" : "")}, dont {elite} élite{(elite > 1 ? "s" : "")}" : $"{all} vétéran{(all > 1 ? "s" : "")}";
    }

    /// <summary>
    /// The veterans of each rank, the best first: its insignia, then how many (`count`, by rank);
    /// a rank with none is left out. Each names its rank in its tooltip.
    /// </summary>
    static HBoxContainer RankIcons(Func<int, int> count)
    {
        var row = HudKit.Row(10);
        for (var rank = Veterans.MaxRank; rank >= 1; rank--)
        {
            var n = count(rank);
            if (n <= 0) continue;
            var item = HudKit.Row(3);
            item.MouseFilter = Control.MouseFilterEnum.Pass;
            item.TooltipText = $"{Hud.RankName(rank)} : {n}";
            item.AddChild(new InsigniaIcon(rank));
            item.AddChild(Text(N(n), size: 14));
            row.AddChild(item);
        }
        return row;
    }

    /// <summary>A fleet's veterans, for the panel's Signature: a promotion rebuilds the panel as a loss does.</summary>
    static string RanksSignature(RankCounts ranks) =>
        string.Join(",", Ships.All.Where(c => ranks.Of(c) > 0).Select(c => $"{c}{ranks.Of(c, 1)}.{ranks.Of(c, 2)}.{ranks.Of(c, 3)}"));

    /// <summary>
    /// Who leaves first when ships are sent away from a fleet: its best veterans (true, as the AI
    /// does), or its rookies. Kept for the whole session, whatever planet is shown.
    /// </summary>
    public bool VeteransFirst { get; private set; } = true;

    /// <summary>", état 64 %" for a damaged fleet; nothing for a whole one.</summary>
    string Condition(Fleet f) => (f.Condition < 1 ? $", état {HudKit.Percent(f.Condition)}" : "") + Supply(f);

    static string N(double v) => HudKit.N(v);

    /// <summary>A reason inside a sentence: "Station requise" becomes "station requise".</summary>
    public static string Lower(string s) => s.Length > 0 ? char.ToLowerInvariant(s[0]) + s[1..] : s;

    /// <summary>" (crédits insuffisants : 2)": why some planets refused an order, nothing when none did.</summary>
    static string Refusals(IEnumerable<Result> refused)
    {
        var why = refused.GroupBy(r => r.Reason).Select(r => $"{Lower(r.Key)} : {r.Count()}").ToList();
        return why.Count > 0 ? $" ({string.Join(", ", why)})" : "";
    }

    /// <summary>Who holds a planet, as the panel and the summary name it.</summary>
    string OwnerName(Planet p) => p.Owner switch
    {
        null => "Neutre",
        Side o when o == Faction.Errant => $"{Factions.Defs[Faction.Errant].Name}, neutres",
        Side o when o == Galaxies.Independent => $"Indépendants ({Factions.Defs[Galaxies.IndependentRace(p)].Name})",
        Side o => NameOf(o),
    };

    /// <summary>Whether the Errants' colossus still guards their planet, fighting there or not.</summary>
    static bool ColossusAt(Galaxy g, Planet p) =>
        g.Fleets.Values.Any(f => f.At == p.Id && f.Side == Faction.Errant && f.Ships.Of(ShipClass.Colossus) > 0);

    /// <summary>What a raid on the Errants pays, as a sentence.</summary>
    static string RaidBounty(bool colossus) =>
        (colossus ? $"Abattre leur Colosse rapporte {N(Raids.Bounty)} crédits et un niveau de recherche ; chaque" : "Leur Colosse est tombé ; chaque")
        + $" vaisseau abattu rapporte {HudKit.Percent(Worlds.KillShare)} de sa valeur.";

    /// <summary>A side's emblem, its race's in its color, at twice its 16 pixels as the web HUD draws it.</summary>
    public static Texture2D EmblemTexture(Galaxy g, Side side) =>
        Logos.Emblem(Galaxies.RaceOf(g, side), 2, Palette.Rgb(g, side));

    // Building blocks.

    /// <summary>A label centered in its row; wrapped labels take the room left in the row.</summary>
    static Label Text(string text, Color? color = null, int size = UiTheme.FontSize, bool bold = false, bool wrap = false)
    {
        var l = HudKit.Text(text, color, size, bold, wrap);
        l.VerticalAlignment = VerticalAlignment.Center;
        if (wrap) l.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        return l;
    }

    static Button Btn(string text, Action act, bool primary = false)
    {
        var b = HudKit.Button(text, act);
        return primary ? HudKit.Primary(b) : b;
    }

    TextureRect Emblem(Side side) => new()
    {
        Texture = EmblemTexture(G, side), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        CustomMinimumSize = new Vector2(24, 24), MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    /// <summary>A heading, with the side's emblem before it.</summary>
    HBoxContainer Heading(string text, Side? side, int size)
    {
        var h = HudKit.Row(8);
        // The independents have no emblem of their own (they would wear the Errants').
        if (side is Side s && s != Galaxies.Independent) h.AddChild(Emblem(s));
        h.AddChild(Text(text, size: size, bold: true));
        return h;
    }

    /// <summary>A subheading of the panel, muted, a little apart from what comes before.</summary>
    static MarginContainer H3(string text, Control? after = null)
    {
        var m = HudKit.Ignore(new MarginContainer());
        m.AddThemeConstantOverride("margin_top", 6);
        var row = HudKit.Row(8);
        row.AddChild(Text(text, Palette.Muted, bold: true));
        if (after is not null) row.AddChild(after);
        m.AddChild(row);
        return m;
    }

    /// <summary>A note of the panel: a colored bar, then a bold title over its text.</summary>
    static HBoxContainer Notice(string title, string text, Color color)
    {
        var box = HudKit.Row(8);
        box.AddChild(HudKit.Ignore(new ColorRect { Color = color, CustomMinimumSize = new Vector2(3, 0) }));
        var lines = HudKit.Column(0);
        lines.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        lines.AddChild(Text(title, bold: true, wrap: true));
        lines.AddChild(Text(text, wrap: true));
        box.AddChild(lines);
        return box;
    }

    /// <summary>A grid button of the panel: what it makes, pictured, then its name, then its price or why not, smaller.</summary>
    static LabelButton GridButton(string name, Action act, Texture2D? icon = null)
    {
        var b = new LabelButton { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MinSize = new Vector2(0, 40) };
        b.Add(name, Palette.Text, 14, wrap: true);
        b.Add("", Palette.Accent, 12, wrap: true);
        b.SetIcon(icon);
        HudKit.OnPress(b, act);
        return b;
    }

    /// <summary>The picture of what a build makes, in the player's race: the ship, the hero's, the station or the platforms of the next level, the building.</summary>
    Texture2D? BuildIcon(Planet p, GalaxyBuild build) => build.Kind switch
    {
        GalaxyBuildKind.Ship => Assets.ShipIcon(Race, build.Cls),
        GalaxyBuildKind.Hero => Assets.ShipIcon(Race, Heroes.Defs[build.Hero].Base),
        GalaxyBuildKind.Station => Assets.StationIcon(Race, p.Station + 1),
        GalaxyBuildKind.Mine => Assets.BuildingIcon(Race, BuildableType.Mine),
        GalaxyBuildKind.Platform => Assets.BuildingIcon(Race, BuildableType.Platform, p.PlatformTier),
        GalaxyBuildKind.PlatformTier => Assets.BuildingIcon(Race, BuildableType.Platform, p.PlatformTier + 1),
        GalaxyBuildKind.Lab => Assets.BuildingIcon(Race, BuildableType.Lab),
        GalaxyBuildKind.RepairDock => Assets.BuildingIcon(Race, BuildableType.RepairDock),
        GalaxyBuildKind.IonCannon => Assets.BuildingIcon(Race, BuildableType.IonCannon),
        GalaxyBuildKind.StarLance => Assets.BuildingIcon(Race, BuildableType.StarLance),
        GalaxyBuildKind.Landmark => Factions.Trait(Race).Building is BuildableType own ? Assets.BuildingIcon(Race, own) : null,
        GalaxyBuildKind.Academy => AcademyIcon(),
        GalaxyBuildKind.Institute => InstituteIcon(),
        _ => null,
    };

    static GridContainer Grid()
    {
        var g = HudKit.Ignore(new GridContainer { Columns = 2 });
        g.AddThemeConstantOverride("h_separation", 6);
        g.AddThemeConstantOverride("v_separation", 6);
        return g;
    }

    /// <summary>
    /// A queue item: a right click cancels it, a stray left click keeps it (and, as a right
    /// click on the web, makes no click sound). The first one shows its progress.
    /// </summary>
    static Button QueueButton(string name, Action cancel, out ColorRect bar)
    {
        var b = new Button
        {
            Text = name, FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(0, 32), ButtonMask = MouseButtonMask.Right,
        };
        b.Pressed += cancel;
        b.SetMeta("label", name);
        bar = HudKit.ProgressBar();
        b.AddChild(bar);
        return b;
    }

    /// <summary>
    /// Tabs are narrow, four abreast: 13 pixel text and 2 pixels of padding, as in the web panel.
    /// The chosen one has an amber border and text.
    /// </summary>
    static void TabStyle(Button b, bool chosen)
    {
        var border = chosen ? Palette.Accent : Palette.Line;
        StyleBoxFlat Box(Color bg, Color line) => UiTheme.Box(bg, line, pad: 2);
        b.AddThemeStyleboxOverride("normal", Box(Palette.Raised, border));
        b.AddThemeStyleboxOverride("hover", Box(Palette.Raised.Lightened(0.08f), chosen ? border : Palette.Accent with { A = 0.6f }));
        b.AddThemeStyleboxOverride("pressed", Box(Palette.Raised.Darkened(0.15f), Palette.Accent));
        b.AddThemeStyleboxOverride("disabled", Box(Palette.Raised with { A = 0.5f }, Palette.Line));
        b.AddThemeFontSizeOverride("font_size", 13);
        if (!chosen) return;
        foreach (var state in new[] { "font_color", "font_hover_color", "font_pressed_color" }) b.AddThemeColorOverride(state, Palette.Accent);
    }

    /// <summary>The element under way: how far it is, and how many seconds are left on its button.</summary>
    static void Progress(ColorRect? bar, double done, double left)
    {
        if (bar is null || !IsInstanceValid(bar)) return;
        HudKit.Fill(bar, done);
        if (bar.GetParent() is not Button b) return;
        var text = $"{b.GetMeta("label").AsString()} ({N(Math.Ceiling(left))} s)";
        if (b.Text != text) b.Text = text;
    }

    /// <summary>Puts a control over the panels, under the dialogs opened later.</summary>
    public void AddOverlay(Control c) => root.AddChild(c);

    public override void _Ready()
    {
        Layer = 1;
        root = new Control { Theme = UiTheme.Hud(), MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        var f = Factions.Defs[Race];

        var bar = HudKit.Plate(8, 4);
        bar.SetAnchorsPreset(Control.LayoutPreset.TopWide);
        bar.OffsetLeft = 8;
        bar.OffsetRight = -8;
        bar.OffsetTop = 8;
        root.AddChild(bar);
        var row = HudKit.Row(16);
        bar.AddChild(row);
        var faction = Heading(f.Name, Player, UiTheme.FontSize);
        faction.MouseFilter = Control.MouseFilterEnum.Pass;
        faction.TooltipText = $"{f.Trait.Name} : {f.Trait.Description}";
        row.AddChild(faction);
        var money = HudKit.Row(8);
        money.AddChild(Text("Crédits"));
        credits = HudKit.Readout("", Colors.White, 18);
        money.AddChild(credits);
        income = HudKit.Readout("", Palette.Muted);
        money.AddChild(income);
        owned = Text("", Palette.Muted);
        money.AddChild(owned);
        row.AddChild(money);
        researching = Text("", Palette.Muted);
        // It takes the room left in the bar, and is cut short rather than push the buttons out.
        researching.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        researching.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        researching.SizeFlagsStretchRatio = 20;
        row.AddChild(researching);
        row.AddChild(HudKit.Ignore(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }));
        row.AddChild(DrawerButtons());
        var speeds = HudKit.Row(4);
        row.AddChild(speeds);
        var pause = Btn("Pause", scene.TogglePause);
        speedButtons.Add((pause, 0));
        foreach (var s in Speeds) speedButtons.Add((Btn($"×{s}", () => scene.SetSpeed(s)), s));
        foreach (var (b, _) in speedButtons) speeds.AddChild(b);
        var group = HudKit.Row(4);
        row.AddChild(group);
        group.AddChild(Btn("Menu", OpenMenu));

        var panel = HudKit.Plate(12, 12);
        panel.AnchorLeft = 1;
        panel.AnchorRight = 1;
        panel.AnchorBottom = 1;
        panel.OffsetLeft = -8 - GalaxyScreen.PanelW;
        panel.OffsetRight = -8;
        panel.OffsetTop = 64;
        panel.OffsetBottom = -8;
        root.AddChild(panel);
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = false };
        panel.AddChild(scroll);
        body = HudKit.Column(8);
        body.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        scroll.AddChild(body);
        BuildDrawer();
        BuildIdleBar();
        BuildContactCard();

        banner = HudKit.Ignore(HudKit.Plate(12, 6));
        banner.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        banner.GrowHorizontal = Control.GrowDirection.Both;
        banner.OffsetTop = 64;
        bannerText = Text("", Palette.Accent, bold: true);
        banner.AddChild(bannerText);
        banner.Visible = false;
        root.AddChild(banner);

        root.AddChild(toasts.Box);

        tip = HudKit.Ignore(HudKit.Plate(10, 8));
        tip.Visible = false;
        tipBox = HudKit.Column(0);
        tip.AddChild(tipBox);
        tip.MinimumSizeChanged += PlaceTip;
        root.AddChild(tip);

        // Tooltips name keys, which the options open over the map may change.
        Bindings.Changed += RefreshModes;
        TreeExiting += () => Bindings.Changed -= RefreshModes;
        RefreshModes();
        Refresh();
    }

    public void Toast(string text) => toasts.Add(text);

    public void RefreshModes()
    {
        // Over the network, the host sets the speed for everyone; anyone pauses.
        var host = scene.Opts.Net is not { Replica: true };
        foreach (var (b, s) in speedButtons)
        {
            HudKit.Outline(b, (s == 0 ? scene.Paused : !scene.Paused && scene.Speed == s) ? Palette.Accent : null);
            if (s != 0) b.Disabled = !host;
            b.TooltipText = s == 0 ? scene.PausedBy is { } who ? $"En pause, demandée par {who} ({Bindings.Label(Bindings.Pause)})" : $"Pause ({Bindings.Label(Bindings.Pause)})"
                : host ? $"Vitesse ×{s}" : "L'hôte règle la vitesse pour tous";
        }
        foreach (var (b, id) in drawerButtons)
        {
            var (_, _, title, binding) = Drawers.First(d => d.Id == id);
            b.TooltipText = $"{title} ({Bindings.Label(binding)})";
        }
    }

    /// <summary>A line under the top bar while time stands still, or something holds the galaxy for everyone; none hides it.</summary>
    public void Banner(string? text)
    {
        banner.Visible = text is not null;
        if (text is not null && bannerText.Text != text) bannerText.Text = text;
    }

    public void Tick(double delta)
    {
        toasts.Tick();
        // As in battle, under the top bar on the left: beside the open drawer, under a banner.
        var toastsAt = new Vector2(8 + DrawerRight, banner.Visible ? banner.Position.Y + banner.Size.Y + 8 : 64);
        if (toasts.Box.Position != toastsAt) toasts.Box.Position = toastsAt;
        timer -= delta;
        if (timer > 0) return;
        timer = RefreshMs;
        Refresh();
    }

    /// <summary>A click in the panel acts, then the panel follows, once the button's signal is over.</summary>
    void RefreshSoon() => Callable.From(() =>
    {
        if (IsInstanceValid(this) && IsInsideTree()) Refresh();
    }).CallDeferred();

    /// <summary>The player's planets among those the orders go to.</summary>
    List<int> OwnTargets() => [.. scene.Targets.Where(id => G.Planets[id].Owner == Player)];

    /// <summary>
    /// A ship or a building goes to every selected planet of the player's, in the order they were selected, while the
    /// treasury lasts (one command, Galaxies.EnqueueMany); a hero, to the planet shown. The planets that cannot are
    /// passed over, and the toast tells how many took it: worked out on this machine's galaxy first, which over the
    /// network may lag the host's by a moment.
    /// </summary>
    void Enqueue(GalaxyBuild build)
    {
        List<int> targets = build.Kind == GalaxyBuildKind.Hero ? scene.Selected is int shown ? [shown] : [] : OwnTargets();
        GalaxyCommand Order(int planet) => hiring && build.Kind == GalaxyBuildKind.Ship ? new GalaxyCommand.HireShip(planet, build.Cls) : new GalaxyCommand.EnqueueBuild(planet, build);
        if (targets.Count == 1)
        {
            var r = scene.Sink.Send(Order(targets[0]));
            if (!r.Ok) Toast(r.Reason);
        }
        else if (targets.Count > 1 && hiring && build.Kind == GalaxyBuildKind.Ship)
        {
            // Mercenaries: one on each planet that can take them, in the order selected, until the treasury runs dry.
            var refused = new List<Result>();
            foreach (var id in targets)
            {
                var r = scene.Sink.Send(Order(id));
                if (r.Ok) continue;
                refused.Add(r);
                if (r.Reason == "Crédits insuffisants") break;
            }
            var name = Ships.Defs[build.Cls].Name;
            Toast(refused.Count == targets.Count
                ? $"{name} : aucune planète n'a pu l'engager{Refusals(refused)}"
                : $"{name} : {targets.Count - refused.Count} sur {targets.Count} engagés{Refusals(refused)}");
        }
        else if (targets.Count > 1)
        {
            var batch = Galaxies.EnqueueMany(G, Player, targets, build, dry: true);
            var name = G.Planets[targets[0]] is var p ? Galaxies.BuildName(p, build, Race) : "";
            if (batch.Took > 0) scene.Sink.Send(new GalaxyCommand.EnqueueMany(build, [.. targets]));
            Toast(batch.Took == 0
                ? $"{name} : aucune planète n'a pu le lancer{Refusals(batch.Refusals)}"
                : $"{name} : {batch.Took} sur {batch.Asked} lancés{Refusals(batch.Refusals)}");
        }
        RefreshSoon();
    }

    /// <summary>
    /// Right click on a ship: keeps it in production at every selected planet that can build it,
    /// or, if they all do already, stops it there.
    /// </summary>
    void ToggleLoop(ShipClass cls)
    {
        var g = G;
        var targets = OwnTargets();
        if (targets.Count == 0) return;
        var name = Ships.Defs[cls].Name;
        var looping = targets.Where(id => g.Planets[id].Repeat.Contains(cls)).ToList();
        var able = targets.Where(id => Galaxies.CanLoop(g, Player, id, cls).Ok).ToList();
        if (looping.Count > 0 && able.All(looping.Contains))
        {
            foreach (var id in looping) scene.Sink.Send(new GalaxyCommand.SetLoop(id, cls, false));
            Toast($"{name} : production en boucle arrêtée{(targets.Count > 1 ? $" sur {looping.Count} planète{(looping.Count > 1 ? "s" : "")}" : "")}");
        }
        else if (targets.Count == 1)
        {
            var r = scene.Sink.Send(new GalaxyCommand.SetLoop(targets[0], cls, true));
            Toast(r.Ok ? $"{name} : production en boucle lancée" : r.Reason);
        }
        else
        {
            var refused = targets.Select(id => scene.Sink.Send(new GalaxyCommand.SetLoop(id, cls, true))).Where(r => !r.Ok).ToList();
            var took = targets.Count - refused.Count;
            Toast(took == 0
                ? $"{name} : production en boucle impossible{Refusals(refused)}"
                : $"{name} : production en boucle lancée sur {took} planète{(took > 1 ? "s" : "")} sur {targets.Count}{Refusals(refused)}");
        }
        RefreshSoon();
    }

    void Cancel(int index, QueueSide which)
    {
        if (scene.Selected is int planet) scene.Sink.Send(new GalaxyCommand.CancelBuild(planet, index, which));
        RefreshSoon();
    }

    void Research(TechId tech)
    {
        var r = scene.Sink.Send(new GalaxyCommand.StartTech(tech));
        if (!r.Ok) Toast(r.Reason);
        RefreshSoon();
    }

    /// <summary>Ships and heroes to send, as chosen in the fleet section of the panel (everything by default).</summary>
    public (ShipCounts Ships, List<HeroId> Heroes) SendCounts()
    {
        var ships = new ShipCounts();
        foreach (var (cls, box) in sendShips)
        {
            var n = (int)Math.Max(0, Math.Min(box.MaxValue, Math.Floor(box.Value)));
            if (n > 0) ships[cls] = n;
        }
        return (ships, [.. sendHeroes.Where(h => h.Box.ButtonPressed).Select(h => h.Hero)]);
    }

    public void Refresh()
    {
        var g = G;
        var player = Player;
        var f = g.Factions[player];
        var n = g.Planets.Count(p => p.Owner == player);
        credits.Text = N(Math.Floor(f.Credits));
        income.Text = $"+{N(Js.Round(Galaxies.IncomeOf(g, player)))}/s"
            + (f.Weariness >= 1 ? $" (lassitude −{HudKit.Percent(Galaxies.WearyCost * f.Weariness / Galaxies.WearyMax)})" : "");
        income.TooltipText = f.Weariness >= 1
            ? $"Lassitude de guerre : {N(Math.Round(f.Weariness))} sur {N(Galaxies.WearyMax)}. Les pertes et les fronts tenus contre d'autres grands camps l'augmentent ; la paix la fait retomber."
            : "";
        // The empire's fleet against its cap: ships and queued orders, a squadron counting once.
        var cap = Galaxies.FleetCapPoints(g);
        var used = (int)Math.Ceiling(Galaxies.FleetPoints(g, player));
        owned.Text = $"{n} planète{(n > 1 ? "s" : "")}, flotte {used} / {cap}";
        HudKit.Paint(owned, used >= cap ? Palette.Accent : Palette.Muted);
        owned.TooltipText = used >= cap
            ? $"Plafond de flotte atteint : {used} points sur {cap}, vaisseaux en file compris. Aucun chantier ne produit tant que des vaisseaux ne sont pas perdus."
            : $"Plafond de flotte : {used} points sur {cap}, vaisseaux en file compris. Un vaisseau pèse selon sa taille, 1 pour un petit appareil, 2 pour une frégate, jusqu'à 20 pour un Colosse ; les petits appareils se comptent par escouade, un bombardier pour un tiers de point.";
        var job = f.Researching;
        var waiting = f.ResearchQueue.Count;
        researching.Text = job is not null
            ? $"Recherche : {Techs.Defs[job.Tech].Name} {HudKit.Percent(1 - job.Remaining / job.Total)}{(waiting > 0 ? $", {waiting} en file" : "")}"
            : "";
        var planet = scene.Selected is int id ? g.Planets[id] : null;
        var sig = Signature(planet);
        if (sig != lastPanel)
        {
            lastPanel = sig;
            RenderPanel(planet);
        }
        UpdatePanel(planet);
        UpdateExtras(planet);
        UpdateLance(planet);
        UpdateGhosts(planet);
        UpdateHeld();
        UpdateSite(planet);
        UpdateInstitute();
        UpdateIdle();
        UpdateContacts();
    }

    /// <summary>Changes that need the panel rebuilt; everything else is updated in place.</summary>
    string Signature(Planet? p)
    {
        var g = G;
        var f = g.Factions[Player];
        var research = $"{string.Concat(Techs.All.Select(t => f.Research[t]))}:{string.Join(",", ResearchQueue.Jobs(f).Select(j => j.Tech))}";
        if (p is null) return $"{tab}|none|{research}|{TransitSignature(Transit())}";
        var fleets = string.Join(";", Galaxies.FleetsAt(g, p.Id).Select(fl => $"{fl.Side}:{DescribeShips(fl.Ships, fl.Heroes)}:{RanksSignature(fl.Ranks)}:{fl.Training is not null}:{fl.Dig is not null}"))
            + "/" + string.Join(";", Galaxies.HeldAt(g, p.Id).Select(fl => $"{fl.Id}:{DescribeShips(fl.Ships, fl.Heroes)}"));
        var battle = Galaxies.BattleAt(g, p.Id);
        var visible = Galaxies.Known(g, Player, p);
        // Several planets selected: which, how many of them are the player's, and their fleets.
        var selection = scene.Selection.Count > 1
            ? $"{string.Join(",", scene.Selection)}/{OwnTargets().Count}/"
                + string.Join(";", scene.Selection.SelectMany(id => Galaxies.FleetsAt(g, id, Player)).Select(fl => DescribeShips(fl.Ships, fl.Heroes)))
            : "";
        return string.Join("|", tab, hiring, p.Id, visible, p.Owner, p.Station, p.Mines, p.Platforms, p.PlatformTier, p.Lab, p.Academy, SiteSignature(p), p.RepairDock, p.IonCannon, p.Landmark, fleets, Courted(p), GhostSignature(p),
            string.Join(",", p.Units.Select(q => q.Kind)), string.Join(",", p.Buildings.Select(q => q.Kind)), battle, p.Occupation?.Side, research, selection, DepthSignature(p));
    }

    void RenderPanel(Planet? p)
    {
        var own = p?.Owner == Player;
        // Quantities typed in the fleet section, kept if the same fleet is shown again.
        var previous = sendShips.ToDictionary(x => x.Cls, x => x.Box.Value);
        var checkedHeroes = sendHeroes.ToDictionary(x => x.Hero, x => x.Box.ButtonPressed);
        foreach (var c in body.GetChildren())
        {
            body.RemoveChild(c);
            c.QueueFree();
        }
        buttons.Clear();
        techButtons.Clear();
        sendShips.Clear();
        sendHeroes.Clear();
        buildBar = researchBar = null;
        condition = occupation = null;
        courtLabel = trainLabel = null;
        ghostLines.Clear();
        heldLines.Clear();
        sweepButton = null;
        probeLabel = digLabel = null;
        probeButton = digButton = null;
        courtButton = null;
        hireButton = null;
        eta = rallyLabel = null;
        rallySet = rallyClear = null;
        if (tab is Tab.Buildings or Tab.Ships && !own) tab = Tab.Planet;

        var many = scene.Selection.Count;
        if (p is not null)
        {
            var head = Heading(p.Name, p.Owner, 20);
            body.AddChild(head);
            body.AddChild(Text(OwnerName(p), Palette.Muted));
            if (p.Home is Side home && home == p.Owner) body.AddChild(Fortified(head, home));
            if (many > 1) body.AddChild(Text($"Sélection : {many} planètes", Palette.Accent, bold: true));
        }
        else if (Transit() is not null) body.AddChild(Heading("Flotte en route", Player, 20));
        else body.AddChild(Heading("Carte galactique", null, 20));
        // Building and shipbuilding belong to your own planets: elsewhere their tabs are left out, not grayed.
        var shown = Tabs.Where(t => own || t.Id is not (Tab.Buildings or Tab.Ships)).ToList();
        var tabs = HudKit.Ignore(new GridContainer { Columns = shown.Count });
        tabs.AddThemeConstantOverride("h_separation", 4);
        foreach (var (id, label) in shown)
        {
            var b = HudKit.Button(label, () =>
            {
                tab = id;
                RefreshSoon();
            }, height: 36);
            b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            b.ClipText = true;
            TabStyle(b, tab == id);
            tabs.AddChild(b);
            tabButtons[id] = b;
        }
        body.AddChild(tabs);

        if (tab == Tab.Research) RenderResearch();
        else if (p is null && Transit() is { } moving) RenderTransit(moving);
        else if (p is null)
        {
            body.AddChild(Text("Clic sur une planète : la sélectionner. Maj + clic, ou glisser sur la carte : en sélectionner plusieurs.\n"
                + "Clic droit sur une autre : y envoyer ta flotte.", Palette.Muted, wrap: true));
            body.AddChild(Text("Une flotte seule sur une planète sans défense la prend après quelques secondes.", Palette.Muted, wrap: true));
        }
        else if (tab == Tab.Planet) RenderPlanet(p, previous, checkedHeroes);
        else if (tab == Tab.Ships)
        {
            var yards = OwnTargets().Count;
            body.AddChild(Text(yards > 1
                ? $"Clic : un vaisseau sur chacune des {yards} planètes, tant que les crédits et le plafond de flotte le permettent. Clic droit : production en boucle sur toutes. Les héros, sur {p.Name} seulement."
                : "Clic droit sur un vaisseau : production en boucle, qui attend les crédits.", Palette.Muted, wrap: true));
            // An antique hull is offered once its study is done: before, the button would only say no.
            var builds = ShipyardClasses.Where(c => !Ships.Defs[c].Antique || G.Factions[Player].Ancient.Has(AncientTech.SentinelShip))
                .Where(c => hiring || Ships.Builds(Race, c))
                .Select(GalaxyBuild.Ship).Concat(Heroes.Of(Race).Select(h => GalaxyBuild.HeroOf(h.Id)));
            RenderBuilds(p, [.. builds]);
        }
        else
        {
            if (many > 1) body.AddChild(Text("Clic : sur chaque planète sélectionnée, dans l'ordre de sélection, tant que les crédits suffisent.", Palette.Muted, wrap: true));
            RenderBuilds(p, [.. Buildings.Where(k => k != GalaxyBuildKind.Institute || Galaxies.HasSites(G)).Where(k => k != GalaxyBuildKind.Landmark || Factions.Trait(Race).Building is not null).Select(GalaxyBuild.Of)]);
        }
    }

    void RenderPlanet(Planet p, Dictionary<ShipClass, double> previous, Dictionary<HeroId, bool> checkedHeroes)
    {
        var g = G;
        var player = Player;
        if (p.Camp && p.Owner == Faction.Errant)
        {
            body.AddChild(Notice("Camp nomade",
                "Quelques vaisseaux des Errants, qui ne quittent jamais le camp : ni station, ni construction, et ils ne comptent pas pour la victoire. "
                + "Les vaincre est facultatif : le camp et sa mine reviennent au vainqueur, et chaque vaisseau abattu rapporte sa prime.", Palette.Of(Faction.Errant)));
        }
        else if (p.Owner == Faction.Errant)
        {
            body.AddChild(Notice("Site de raid neutre",
                "Les Errants gardent cette planète sans jamais en bouger, ni construire ; ils ne comptent pas pour la victoire. "
                + $"{RaidBounty(ColossusAt(g, p))} Vaincus, ils laissent la planète au vainqueur.", Palette.Of(Faction.Errant)));
        }
        if (p.Owner == Galaxies.Independent)
        {
            body.AddChild(Notice("Planète indépendante",
                "Sa garnison ne quitte jamais la planète et ne compte pas pour la victoire. Elle se défend contre quiconque l'attaque : "
                + "vaincue, elle laisse la planète au vainqueur. Plus une planète est riche et loin des capitales, plus sa garnison est forte.",
                Palette.Of(g, Galaxies.Independent)));
            courtLabel = Text("", wrap: true);
            body.AddChild(courtLabel);
            var planet = p.Id;
            courtButton = Btn("", () =>
            {
                var r = scene.Sink.Send(new GalaxyCommand.Court(planet));
                if (!r.Ok) Toast(r.Reason);
                RefreshSoon();
            });
            body.AddChild(courtButton);
        }
        // A capital its side holds has its badge beside its name (Fortified); one taken says whose it was.
        if (p.Home is Side home && home != p.Owner)
        {
            body.AddChild(Notice($"Capitale {(home == player ? "perdue" : $"de : {NameOf(home)}")}", "Reprise par son camp, ses plateformes se relèveraient seules.", Palette.Accent));
        }
        if (p.Special is PlanetSpecial special)
        {
            var def = GalaxyMap.Specials[special];
            body.AddChild(Notice(def.Name, def.Description, Palette.Accent));
        }
        RenderSite(p);
        foreach (var (title, text, color) in DepthNotes(p)) body.AddChild(Notice(title, text, color));
        RenderGhostNotes(p);
        if (p.Owner == player && Galaxies.CompanyAt(g, p.Id) is not null)
        {
            var company = p.Id;
            hireButton = Btn("", () =>
            {
                var r = scene.Sink.Send(new GalaxyCommand.Hire(company));
                if (!r.Ok) Toast(r.Reason);
                RefreshSoon();
            });
            body.AddChild(hireButton);
        }
        if (!Galaxies.Known(g, player, p))
        {
            body.AddChild(Text("Hors de portée de tes capteurs : défenses et flottes inconnues. Approche une flotte ou prends une planète voisine pour voir.", Palette.Muted, wrap: true));
            if (scene.Selection.Count <= 1) RenderGhosts(p);
            return;
        }
        var fromStation = p.Station * GalaxyRules.StationIncome;
        var perMine = GalaxyRules.MineIncome * (p.Special == PlanetSpecial.Rich ? 2 : 1);
        body.AddChild(Text($"Revenu +{N(p.Income)}/s{(fromStation > 0 ? $", +{N(fromStation)}/s de la station" : "")}, plus {N(perMine)}/s par mine", wrap: true));
        body.AddChild(Text($"Mines {p.Mines} / {p.MineSlots}", wrap: true));
        body.AddChild(Text($"{(p.Station > 0 ? $"Station niveau {p.Station}" : "Pas de station")}, plateformes {p.Platforms} / {Galaxies.PlatformCap(p)}", wrap: true));
        var extra = new List<string>();
        if (p.Lab > 0) extra.Add("laboratoire");
        if (p.Academy > 0) extra.Add($"académie militaire niveau {p.Academy}");
        if (p.Institute > 0) extra.Add("institut des antiques");
        if (p.RepairDock > 0) extra.Add("dock de réparation");
        if (p.IonCannon > 0) extra.Add("canon ionique");
        if (p.Landmark > 0 && Galaxies.LandmarkOf(g, p) is BuildableType landmark) extra.Add(Lang.T(Buildables.Defs[landmark].Name).ToLowerInvariant());
        if (extra.Count > 0) body.AddChild(Text($"Aussi : {string.Join(", ", extra)}", wrap: true));
        if (p.Owner == player && p.Station > 0) RenderRally();
        if (p.Owner == player && p.StarLance > 0) RenderLance(p);
        if (p.Owner == player && scene.Selection.Count <= 1) RenderSweep(p);
        if (p.Occupation is not null)
        {
            occupation = Text("", wrap: true);
            body.AddChild(occupation);
        }
        if (Galaxies.BattleAt(g, p.Id)) body.AddChild(Text("Combat en cours", bold: true));

        if (scene.Selection.Count > 1) RenderSelectionFleets();
        else
        {
            RenderFleet(p, previous, checkedHeroes);
            RenderGhosts(p);
            RenderHeld(p);
        }
        // Fleets hidden in a nebula do not show.
        foreach (var f in Galaxies.FleetsAt(g, p.Id).Where(x => x.Side != player && Galaxies.FleetVisible(g, player, x)))
        {
            body.AddChild(H3($"Flotte {NameOf(f.Side)}"));
            body.AddChild(Text($"{DescribeShips(f.Ships, f.Heroes)}{Condition(f)}", wrap: true));
            var veterans = DescribeVeterans(f.Ranks);
            if (veterans.Length > 0) body.AddChild(Text(veterans, Palette.Accent, wrap: true));
        }
    }

    /// <summary>Whether a fortified capital's rule shows under its badge: a click on the badge shows it, another hides it.</summary>
    bool capitalTold;

    /// <summary>
    /// A fortified capital's badge beside its name, its rule in its tooltip; a click shows the rule
    /// under the name, or hides it (the help tells it too). Returned: that rule, hidden until then.
    /// Read once, it no longer pushes the panel down each time the capital is selected.
    /// </summary>
    Control Fortified(HBoxContainer head, Side home)
    {
        var rule = $"Tant que {(home == Player ? "tu la tiens" : "son camp la tient")} avec sa station, ses plateformes détruites se relèvent seules : "
            + $"une toutes les {N(Galaxies.RaiseTime)} s, jusqu'à {Galaxies.CapitalPlatforms}.";
        var badge = HudKit.Button("Capitale fortifiée", null, $"{rule} Clic : afficher ou cacher cette règle.", 28);
        badge.AddThemeFontSizeOverride("font_size", 13);
        badge.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        badge.AccessibilityName = "Capitale fortifiée";
        badge.AccessibilityDescription = rule;
        HudKit.Outline(badge, Palette.Accent);
        head.AddChild(badge);
        var told = HudKit.Row(8);
        told.AddChild(HudKit.Ignore(new ColorRect { Color = Palette.Accent, CustomMinimumSize = new Vector2(3, 0) }));
        told.AddChild(Text(rule, wrap: true));
        told.Visible = capitalTold;
        badge.Pressed += () =>
        {
            capitalTold = !capitalTold;
            told.Visible = capitalTold;
        };
        return told;
    }

    /// <summary>The player's fleets at the selected planets: a right click sends them all, whole.</summary>
    void RenderSelectionFleets()
    {
        var g = G;
        body.AddChild(H3("Flottes de la sélection"));
        var any = false;
        foreach (var id in scene.Selection)
        {
            foreach (var f in Galaxies.FleetsAt(g, id, Player))
            {
                body.AddChild(Text($"{g.Planets[id].Name} : {DescribeShips(f.Ships, f.Heroes)}", wrap: true));
                any = true;
            }
        }
        body.AddChild(Text(any ? "Clic droit sur une planète : y envoyer toutes ces flottes, entières." : "Aucune flotte à toi sur ces planètes.", Palette.Muted, wrap: true));
    }

    /// <summary>The player's fleet at the planet shown, with how many of each ship to send.</summary>
    void RenderFleet(Planet p, Dictionary<ShipClass, double> previous, Dictionary<HeroId, bool> checkedHeroes)
    {
        var g = G;
        var player = Player;
        var own = Galaxies.FleetsAt(g, p.Id, player).FirstOrDefault();
        var fleetSig = own is not null ? $"{p.Id}:{DescribeShips(own.Ships, own.Heroes)}" : "";
        if (fleetSig != lastFleet)
        {
            previous.Clear();
            checkedHeroes.Clear();
        }
        lastFleet = fleetSig;
        if (own is not null)
        {
            var first = body.GetChildCount();
            condition = Text("", Palette.Muted, 12);
            body.AddChild(H3("Ta flotte", condition));
            var veterans = DescribeVeterans(own.Ranks);
            if (veterans.Length > 0) body.AddChild(Text(veterans, Palette.Accent, wrap: true));
            if (p.Owner == player && p.Academy > 0) RenderTraining(p, own);
            body.AddChild(QuickSend(own));
            foreach (var c in ShipyardClasses)
            {
                var n = own.Ships.Of(c);
                if (n == 0) continue;
                var row = HudKit.Row(8);
                // Its name, and under it its veterans by rank; rookies alone have nothing more.
                var named = HudKit.Column(2);
                named.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                named.AddChild(Text($"{Ships.Defs[c].Name} ({n})", wrap: true));
                var ranks = own.Ranks;
                if (ranks.Of(c) > 0) named.AddChild(RankIcons(rank => ranks.Of(c, rank)));
                row.AddChild(named);
                var box = new SpinBox
                {
                    MinValue = 0, MaxValue = n, Step = 1, Rounded = true, UpdateOnTextChanged = true,
                    Value = Math.Min(n, previous.TryGetValue(c, out var v) ? v : n),
                    CustomMinimumSize = new Vector2(56, 36), TooltipText = $"{Ships.Defs[c].Name} à envoyer",
                    AccessibilityName = $"{Ships.Defs[c].Name} à envoyer",
                };
                var edit = box.GetLineEdit();
                // Enter confirms the number and gives the keys back to the map (Space: pause).
                edit.TextSubmitted += _ => edit.ReleaseFocus();
                row.AddChild(Stepper(box));
                body.AddChild(row);
                sendShips.Add((c, box));
            }
            foreach (var h in own.Heroes)
            {
                var row = HudKit.Row(8);
                row.AddChild(Text($"{Heroes.Defs[h].Name} ({Heroes.Defs[h].Title.ToLowerInvariant()})", wrap: true));
                var box = new CheckBox { ButtonPressed = checkedHeroes.GetValueOrDefault(h, true), FocusMode = Control.FocusModeEnum.None };
                row.AddChild(box);
                body.AddChild(row);
                sendHeroes.Add((h, box));
            }
            if (own.Ranks.Total() > 0) body.AddChild(Detachment());
            body.AddChild(Text("Clic droit sur une planète : envoyer ces vaisseaux.", Palette.Muted, wrap: true));
            body.AddChild(Text($"{Bindings.Label(Bindings.SendOne)} + clic droit : un seul vaisseau.", Palette.Muted, wrap: true));
            // The section goes in a plate framed in amber: the fleet is the one picked, as the mockup frames it.
            var frame = HudKit.Plate(10, 8, Palette.Accent.Lerp(UiTheme.Ink, 0.45f) with { A = 1 });
            var inside = frame.Add(HudKit.Column(8));
            var section = Enumerable.Range(first, body.GetChildCount() - first).Select(i => body.GetChild(i)).ToList();
            foreach (var part in section)
            {
                body.RemoveChild(part);
                inside.AddChild(part);
            }
            body.AddChild(frame);
        }
    }

    /// <summary>
    /// "1", "½" and "Tout" over the quantities: they set every one at once, to a single ship (as
    /// the one-ship key sends it), to half of each class rounded up, or to the whole fleet.
    /// </summary>
    Control QuickSend(Fleet own)
    {
        void Apply(Func<ShipClass, int, int> ships, Func<HeroId, int, bool> heroes)
        {
            foreach (var (cls, box) in sendShips) box.Value = ships(cls, (int)box.MaxValue);
            for (var i = 0; i < sendHeroes.Count; i++) sendHeroes[i].Box.ButtonPressed = heroes(sendHeroes[i].Hero, i);
        }
        var row = HudKit.Row(4);
        foreach (var (label, tip, act) in new (string, string, Action)[]
        {
            ("1", "Un seul vaisseau : le moins cher, ou un héros s'il n'y a que lui", () =>
            {
                var one = Galaxies.OneShip(own);
                Apply((c, _) => one.Ships.Of(c), (h, _) => one.Heroes.Contains(h));
            }),
            ("½", "La moitié de chaque classe, arrondie au-dessus, et la moitié des héros", () => Apply((_, n) => (n + 1) / 2, (_, i) => i < (sendHeroes.Count + 1) / 2)),
            ("Tout", "Toute la flotte", () => Apply((_, n) => n, (_, _) => true)),
        })
        {
            var b = HudKit.Button(label, act, tip, 32);
            b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            b.AccessibilityName = $"Envoyer : {tip}";
            row.AddChild(b);
        }
        return row;
    }

    /// <summary>Who leaves first when only some ships are sent: two buttons side by side, the chosen one in amber.</summary>
    Control Detachment()
    {
        var box = HudKit.Column(4);
        box.AddChild(Text("Qui part quand on détache ?", Palette.Muted, 13));
        var pair = HudKit.Ignore(new GridContainer { Columns = 2 });
        pair.AddThemeConstantOverride("h_separation", 4);
        var buttons = new List<(bool Best, Button Button)>();
        void Paint()
        {
            foreach (var (best, b) in buttons) HudKit.Outline(b, best == VeteransFirst ? Palette.Accent : null);
        }
        foreach (var (best, label, tip) in new[]
        {
            (true, "Vétérans d'abord", "Les vaisseaux envoyés emmènent les meilleurs vétérans de la flotte ; les recrues restent."),
            (false, "Recrues d'abord", "Les vaisseaux envoyés sont d'abord les recrues ; les vétérans restent avec la flotte."),
        })
        {
            var b = HudKit.Button(label, () =>
            {
                VeteransFirst = best;
                Paint();
            }, tip, 36);
            b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            b.ClipText = true;
            b.AccessibilityName = label;
            pair.AddChild(b);
            buttons.Add((best, b));
        }
        Paint();
        box.AddChild(pair);
        return box;
    }

    /// <summary>
    /// A number to type between a − and a + as tall as it: the spin box's own arrows, ten pixels by
    /// five, were hard to hit. They are hidden; the wheel and the arrow keys still step it.
    /// </summary>
    static HBoxContainer Stepper(SpinBox box)
    {
        foreach (var item in new[] { "buttons_width", "set_min_buttons_width_from_icons", "field_and_buttons_separation" }) box.AddThemeConstantOverride(item, 0);
        foreach (var item in new[] { "updown", "up", "up_hover", "up_pressed", "up_disabled", "down", "down_hover", "down_pressed", "down_disabled" })
            box.AddThemeIconOverride(item, NoIcon);
        box.AddThemeStyleboxOverride("field_and_buttons_separator", new StyleBoxEmpty());
        var less = HudKit.Button("−", () => box.Value -= box.Step, "Un vaisseau de moins", 36);
        var more = HudKit.Button("+", () => box.Value += box.Step, "Un vaisseau de plus", 36);
        less.CustomMinimumSize = more.CustomMinimumSize = new Vector2(36, 36);
        less.AccessibilityName = $"{box.AccessibilityName} : un de moins";
        more.AccessibilityName = $"{box.AccessibilityName} : un de plus";
        void Bounds()
        {
            less.Disabled = box.Value <= box.MinValue;
            more.Disabled = box.Value >= box.MaxValue;
        }
        box.ValueChanged += _ => Bounds();
        Bounds();
        var row = HudKit.Row(4);
        row.AddChild(less);
        row.AddChild(box);
        row.AddChild(more);
        return row;
    }

    /// <summary>Nothing to draw: the spin boxes' arrows, which the buttons beside them replace.</summary>
    static readonly Texture2D NoIcon = ImageTexture.CreateFromImage(Image.CreateEmpty(1, 1, false, Image.Format.Rgba8));

    void RenderBuilds(Planet p, List<GalaxyBuild> builds)
    {
        var which = builds[0].Kind == GalaxyBuildKind.Ship ? QueueSide.Units : QueueSide.Buildings;
        if (which == QueueSide.Units)
        {
            body.AddChild(HudKit.Check("Mercenaires", hiring, on => { hiring = on; RefreshSoon(); },
                $"Engager au lieu de construire : les vaisseaux arrivent tout de suite, pour {Structures.MercenaryPremium:0.#} fois le prix. Il faut la station du niveau voulu."));
        }
        var grid = Grid();
        foreach (var build in builds)
        {
            var b = GridButton(Galaxies.BuildName(p, build, Race), () => Enqueue(build), BuildIcon(p, build));
            if (build.Kind == GalaxyBuildKind.Hero)
            {
                var hero = Heroes.Defs[build.Hero];
                var power = Abilities.Defs[hero.Ability];
                b.TooltipText = $"{hero.Description} {power.Name} : {power.Description}";
            }
            if (build.Kind == GalaxyBuildKind.Ship)
            {
                // Right click: keep this class in production, as in battle; it works on a greyed button too.
                b.GuiInput += ev =>
                {
                    if (ev is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }) return;
                    b.AcceptEvent();
                    ToggleLoop(build.Cls);
                };
            }
            grid.AddChild(b);
            buttons.Add((b, build));
        }
        body.AddChild(grid);
        var queue = which == QueueSide.Units ? p.Units : p.Buildings;
        var flow = HudKit.Flow(4);
        if (queue.Count == 0) flow.AddChild(Text("File vide", Palette.Muted));
        else
        {
            flow.AddChild(Text(scene.Selection.Count > 1 ? $"File de {p.Name} (clic droit : annuler)" : "File (clic droit : annuler)", Palette.Muted));
            // Queued buildings are named as they were ordered: "Station", not "Améliorer la station".
            var bare = new Planet { PlatformTier = p.PlatformTier };
            for (var i = 0; i < queue.Count; i++)
            {
                var q = queue[i];
                var name = q.Kind == GalaxyBuildKind.Ship ? Ships.OrderName(q.Cls) : Galaxies.BuildName(bare, q.Build, Race);
                var index = i;
                flow.AddChild(QueueButton(name, () => Cancel(index, which), out var bar));
                if (i == 0) buildBar = bar;
            }
        }
        body.AddChild(flow);
    }

    void RenderResearch()
    {
        var g = G;
        var player = Player;
        var f = g.Factions[player];
        var speed = Galaxies.ResearchSpeed(g, player);
        body.AddChild(Text("Recherche commune à toute ta faction. Il faut un laboratoire, et une station du niveau visé (niveau 4 pour les derniers niveaux)."
            + (speed > 1 ? " Les archives anciennes accélèrent la recherche." : ""), Palette.Muted, wrap: true));
        var grid = Grid();
        foreach (var tech in Techs.All)
        {
            var b = GridButton($"{Techs.Defs[tech].Name} {f.Research[tech]}/{Techs.Defs[tech].MaxLevel}", () => Research(tech));
            b.TooltipText = Techs.Defs[tech].Effect;
            grid.AddChild(b);
            techButtons[tech] = b;
        }
        body.AddChild(grid);
        // Each queued level is named by the level it reaches.
        var reached = Techs.All.ToDictionary(t => t, t => f.Research[t]);
        var jobs = ResearchQueue.Jobs(f);
        var flow = HudKit.Flow(4);
        if (jobs.Count == 0) flow.AddChild(Text("Aucune recherche en file", Palette.Muted));
        else
        {
            flow.AddChild(Text("File (clic droit : annuler)", Palette.Muted));
            for (var i = 0; i < jobs.Count; i++)
            {
                var name = $"{Techs.Defs[jobs[i].Tech].Name} {++reached[jobs[i].Tech]}";
                var index = i;
                flow.AddChild(QueueButton(name, () =>
                {
                    scene.Sink.Send(new GalaxyCommand.CancelTech(index));
                    RefreshSoon();
                }, out var bar));
                if (i == 0) researchBar = bar;
            }
        }
        body.AddChild(flow);
    }

    /// <summary>Who is winning over the planet's independents, for the panel's signature.</summary>
    string Courted(Planet p) => string.Join(",", G.Courtships.Where(c => c.Planet == p.Id).Select(c => c.Side));

    /// <summary>The courtship lines of an independent planet: its price and how, or who is winning it over and how long it has left.</summary>
    void UpdateCourt(Planet p)
    {
        if (courtLabel is null || courtButton is null) return;
        var g = G;
        var player = Player;
        var mine = g.Courtships.Find(c => c.Side == player && c.Planet == p.Id);
        var rivals = g.Courtships.Where(c => c.Planet == p.Id && c.Side != player).Select(c => $"{NameOf(c.Side)} aussi, encore {N(Math.Ceiling(c.Remaining))} s").ToList();
        var price = Galaxies.CourtPrice(g, player, p);
        courtLabel.Text = (mine is not null
            ? $"Négociation en cours : la planète te rejoint dans {N(Math.Ceiling(mine.Remaining))} s, sauf si on la prend avant."
            : $"Convaincre ses indépendants de te rejoindre sans combat : {N(price)} crédits et {N(Galaxies.CourtTime)} s. Garnison et plateformes passent de ton côté ; "
                + "une meilleure réputation coûte moins cher. L'attaquer met fin à la négociation.")
            + (rivals.Count > 0 ? $" En course : {string.Join(" ; ", rivals)}." : "");
        courtButton.Visible = mine is null;
        var r = Galaxies.CanCourt(g, player, p.Id);
        courtButton.Text = $"Convaincre ({N(price)} cr)";
        courtButton.Disabled = !r.Ok;
        courtButton.TooltipText = r.Ok ? "" : r.Reason;
    }

    void UpdatePanel(Planet? p)
    {
        var g = G;
        var player = Player;
        var f = g.Factions[player];
        if (p is not null) UpdateCourt(p);
        if (p is not null && hireButton is not null && Galaxies.CompanyAt(g, p.Id) is { } company)
        {
            var price = Galaxies.MercenaryPrice(g, player, company.Ships);
            var r = Galaxies.CanHire(g, player, p.Id);
            hireButton.Text = $"Engager les mercenaires ({N(price)} cr)";
            hireButton.Disabled = !r.Ok;
            hireButton.TooltipText = r.Ok ? "" : r.Reason;
        }
        if (p is not null)
        {
            foreach (var (b, build) in buttons)
            {
                if (build.Kind == GalaxyBuildKind.Ship)
                {
                    ShipState(b, p, build.Cls);
                    continue;
                }
                // Several planets selected: enabled while one of them can, with how many can.
                var targets = OwnTargets();
                var ready = targets.Count > 1 ? targets.Count(id => Galaxies.CanBuild(g, player, id, build).Ok) : 0;
                var r = ready > 0 ? Result.OK : Galaxies.CanBuild(g, player, p.Id, build);
                var detail = $"{N(Galaxies.BuildPrice(g, p, build))} cr, " + (targets.Count > 1 ? $"{ready}/{targets.Count} planètes" : $"{N(Js.Round(Galaxies.BuildTime(g, p, build)))} s");
                var tip = r.Ok ? detail : r.Reason;
                // A station's next level: what it brings, as over the battle's button.
                if (build.Kind == GalaxyBuildKind.Station && StationTip(p.Station) is { Length: > 0 } preview) tip = $"{tip}\n{preview}";
                ShowState(b, r, detail, tip);
            }
            var which = tab == Tab.Ships ? p.Units : p.Buildings;
            if (which.Count > 0) Progress(buildBar, 1 - which[0].Remaining / which[0].Total, which[0].Remaining);
            var own = Galaxies.FleetsAt(g, p.Id, player).FirstOrDefault();
            UpdateTrainingLine(own);
            if (condition is not null && own is not null)
            {
                var c = own.Condition;
                var home = p.Owner == player;
                condition.Text = (c >= 1 ? "intacte" : $"état {HudKit.Percent(c)}{(home ? ", en réparation" : "")}") + Supply(own);
                HudKit.Paint(condition, c < 0.5 ? Palette.Danger : Palette.Muted);
            }
            if (occupation is not null && p.Occupation is { } occ)
            {
                occupation.Text = $"Prise par {NameOf(occ.Side)} dans {N(Math.Ceiling(occ.Remaining))} s";
            }
        }
        foreach (var (tech, b) in techButtons)
        {
            var level = ResearchQueue.PlannedLevel(f, tech);
            var queued = level - f.Research[tech];
            var def = Techs.Defs[tech];
            b.Line(0).Text = $"{def.Name} {f.Research[tech]}/{def.MaxLevel}{(queued > 0 ? $" (+{queued})" : "")}";
            var r = Galaxies.CanResearchTech(g, player, tech);
            var detail = level < def.MaxLevel ? $"{N(def.Costs[level])} cr, {N(def.Times[level])} s" : "Terminé";
            ShowState(b, r, detail, $"{def.Effect}. {(r.Ok ? detail : r.Reason)}");
        }
        if (f.Researching is { } job) Progress(researchBar, 1 - job.Remaining / job.Total, job.Remaining);
    }

    /// <summary>
    /// A ship button: enabled while one of the selected planets can build it, with how many can;
    /// green while it is in a production loop, with how many planets keep it. A loop waiting for
    /// credits keeps its button lit, so that it shows.
    /// </summary>
    void ShipState(LabelButton b, Planet p, ShipClass cls)
    {
        var g = G;
        var build = GalaxyBuild.Ship(cls);
        var targets = OwnTargets();
        var many = targets.Count > 1;
        var ready = targets.Count(id => hiring ? Galaxies.CanHireShip(g, Player, id, cls).Ok : Galaxies.CanBuild(g, Player, id, build).Ok);
        var loops = hiring ? 0 : targets.Count(id => g.Planets[id].Repeat.Contains(cls));
        // The planet shown speaks for the others when none of them can.
        var r = ready > 0 ? Result.OK : hiring ? Galaxies.CanHireShip(g, Player, p.Id, cls) : Galaxies.CanBuild(g, Player, p.Id, build);
        var price = N(hiring ? Galaxies.HireShipPrice(g, p, cls) : Galaxies.BuildPrice(g, p, build));
        var wait = hiring ? "tout de suite" : $"{N(Js.Round(Galaxies.BuildTime(g, p, build)))} s";
        var detail = many ? $"{price} cr, {ready}/{targets.Count} planètes" : $"{price} cr, {wait}";
        var line = b.PriceLine(r, detail);
        if (loops > 0) line += loops == targets.Count ? ", en boucle" : $", boucle {loops}/{targets.Count}";
        var hint = hiring ? "Mercenaires : livrés à l'instant, sans file." : many ? "Clic : un sur chaque planète sélectionnée. Clic droit : production en boucle sur toutes." : "Clic droit : production en boucle.";
        b.Disabled = !r.Ok && loops == 0;
        b.Line(1).Text = line;
        b.TooltipText = $"{(r.Ok ? detail : r.Reason)}. {hint}";
        b.SetColor(1, loops > 0 ? Palette.Ok : Palette.Accent);
        b.Paint();
        HudKit.Outline(b, loops > 0 ? Palette.Ok : null, false);
    }

    /// <summary>The station button's preview of the next level, and what it was made for.</summary>
    string stationTip = "";
    (int Level, Faction Race, string Language) stationTipKey = (-1, default, "");

    string StationTip(int level)
    {
        var key = (level, Race, Lang.Current);
        if (key == stationTipKey) return stationTip;
        stationTipKey = key;
        return stationTip = LevelPreviews.StationAt(Race, level) is { } p ? Ui.Hud.PreviewText(Lang.T($"Station niveau {p.Level}"), p) : "";
    }

    /// <summary>A grid button's state: enabled with its price, or grey with its price in red or the short reason why not.</summary>
    static void ShowState(LabelButton b, Result r, string detail, string tooltip)
    {
        b.Disabled = !r.Ok;
        b.Line(1).Text = b.PriceLine(r, detail);
        b.TooltipText = tooltip;
        b.Paint();
    }

    /// <summary>
    /// When the fleet picked would arrive at `to` if a right click sent it now, by the route and at the pace the order would have
    /// (Galaxies.TravelEstimate); with several planets selected, every fleet there whole, the last to arrive. Null when no fleet
    /// is picked, or none could go.
    /// </summary>
    string? Arrival(Planet to)
    {
        if (scene.SelectedFleet is not null) return null;
        var g = G;
        var several = scene.Selection.Count > 1;
        var (ships, heroes) = SendCounts();
        double? last = null;
        foreach (var from in scene.Targets.Where(id => id != to.Id))
        {
            if (Galaxies.FleetsAt(g, from, Player).FirstOrDefault() is not { } fleet) continue;
            var eta = several ? Galaxies.TravelEstimate(g, fleet, to.Id) : Galaxies.TravelEstimate(g, fleet, to.Id, ships, heroes);
            if (eta is { } t && t > (last ?? 0)) last = t;
        }
        if (last is not { } seconds) return null;
        return several ? $"Tes flottes y arrivent en {N(Math.Ceiling(seconds))} s" : $"Ta flotte y arrive en {N(Math.Ceiling(seconds))} s";
    }

    /// <summary>Summary of the planet under the pointer, so that it can be read without selecting it.</summary>
    public void Tooltip(int? planetId, Vector2 at)
    {
        if (planetId is not int id || modal is not null)
        {
            tip.Visible = false;
            return;
        }
        var g = G;
        var p = g.Planets[id];
        var lines = new List<string> { p.Name, OwnerName(p) };
        if (p.Camp && p.Owner == Faction.Errant) lines.Add("Camp nomade");
        else if (p.Owner == Faction.Errant) lines.Add(ColossusAt(g, p) ? $"Site de raid : le Colosse vaut {N(Raids.Bounty)} crédits" : "Site de raid : le Colosse est tombé");
        if (p.Home is Side home && home == p.Owner) lines.Add("Capitale fortifiée");
        if (p.Special is PlanetSpecial sp) lines.Add(GalaxyMap.Specials[sp].Name);
        foreach (var (title, _, _) in DepthNotes(p)) lines.Add(title);
        if (!Galaxies.Known(g, Player, p)) lines.Add("Hors de portée de tes capteurs");
        else
        {
            if (p.Station > 0) lines.Add($"Station niveau {p.Station}");
            if (p.Platforms > 0) lines.Add($"{p.Platforms} plateforme{(p.Platforms > 1 ? "s" : "")}");
            if (p.IonCannon > 0) lines.Add("Canon ionique");
            if (p.Landmark > 0 && Galaxies.LandmarkOf(g, p) is BuildableType landmark) lines.Add(Buildables.Defs[landmark].Name);
            if (p.Academy > 0) lines.Add($"Académie militaire niveau {p.Academy}");
            lines.Add($"Revenu +{N(Math.Round(Galaxies.PlanetIncome(g, p), 1))}/s");
            foreach (var f in Galaxies.FleetsAt(g, p.Id).Where(f => Galaxies.FleetVisible(g, Player, f)))
                lines.Add($"{NameOf(f.Side)} : {DescribeShips(f.Ships, f.Heroes)}{Condition(f)}");
            if (Arrival(p) is { } arrival) lines.Add(arrival);
            if (Galaxies.BattleAt(g, p.Id)) lines.Add("Combat en cours");
            else if (p.Occupation is { } occ) lines.Add($"Prise par {NameOf(occ.Side)} dans {N(Math.Ceiling(occ.Remaining))} s");
        }
        while (tipBox.GetChildCount() < lines.Count) tipBox.AddChild(Text("", size: 14, bold: tipBox.GetChildCount() == 0));
        for (var i = 0; i < tipBox.GetChildCount(); i++)
        {
            var l = tipBox.GetChild<Label>(i);
            l.Visible = i < lines.Count;
            if (!l.Visible) continue;
            l.Text = lines[i];
            // At most 380 pixels wide with its margins, as the web tooltip: longer lines wrap.
            var wide = UiTheme.Mono.GetStringSize(lines[i], HorizontalAlignment.Left, -1, 14).X > 360;
            l.AutowrapMode = wide ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off;
            l.CustomMinimumSize = new Vector2(wide ? 360 : 0, 0);
        }
        tip.Visible = true;
        tipAt = at;
        PlaceTip();
    }

    void PlaceTip()
    {
        tip.ResetSize();
        var size = tip.GetCombinedMinimumSize();
        var screen = root.Size;
        tip.Position = new Vector2(Math.Min(tipAt.X + 16, screen.X - size.X - 8), Math.Min(tipAt.Y + 16, screen.Y - size.Y - 8));
    }

    /// <summary>
    /// The menu (GameMenu), the map's Menu button and Échap. Alone, time stops behind it; over the network, the game goes on and
    /// leaving says what becomes of it.
    /// </summary>
    public void OpenMenu()
    {
        var net = scene.Opts.Net;
        if (net is null) HoldTime();
        Action back = OpenMenu;
        string? saveOff = null;
        if (net is not null) saveOff = net.Replica ? "Seul l'hôte sauvegarde la campagne." : "La campagne se sauvegarde seule chez l'hôte.";
        else if (G.Tutorial) saveOff = "Le didacticiel ne se sauvegarde pas : tes sauvegardes de campagne restent telles quelles.";
        else if (G.Winner is not null) saveOff = "La campagne est finie.";
        List<GameMenu.Entry> leave = [];
        if (net is null)
            leave.Add(new("Menu principal", G.Tutorial ? "Le didacticiel ne se sauvegarde pas." : "La campagne se sauvegarde seule ; « Continuer la campagne » reprend la sauvegarde la plus récente.", scene.ToMenu, null, true));
        else
            leave.Add(new("Quitter la partie", !net.Replica ? "La partie s'arrête pour tous les joueurs ; elle est sauvegardée." : "L'IA prend ta place jusqu'à la fin.",
                () => Ask("Quitter la partie ?", !net.Replica ? "La partie s'arrête pour tous les joueurs. Elle est sauvegardée : « Multijoueur », héberger, puis « Reprendre la campagne », "
                        + "la rouvre, chacun reprenant sa place."
                    : "L'IA prend ta place jusqu'à la fin.", "Quitter", scene.ToMenu, back), null, true));
        var where = G.Tutorial ? "Didacticiel" : $"Campagne en cours depuis {Names.Duration(G.Time)}";
        var spec = new GameMenu.Spec("Menu", $"{where} · {(net is null ? "solo" : "réseau")}",
            net is null ? null : "Le jeu ne s'arrête pas pendant ce menu.",
            CloseModal, new GameMenu.Save(scene.DefaultSaveName, saveOff is null ? scene.SaveAs : null, saveOff),
            [], [new("Carte et règles", "Les touches de la carte galactique et les règles de la campagne.", ShowHelp),
                new("Codex", "Qui bat qui : chaque classe, ses armes et ses contres.", () => ShowCodex(back: back))],
            leave, false, Toast, [("Échap", "reprendre")], true);
        OpenModal(GameMenu.Panel(spec));
    }

    /// <summary>Asks before an action that cannot be undone; `back` is where Annuler, and Échap, go.</summary>
    void Ask(string title, string text, string action, Action onYes, Action back)
    {
        var (p, box) = Dialog();
        box.AddChild(Heading(title, null, 22));
        box.AddChild(HudKit.Para(text));
        box.AddChild(Actions(Btn("Annuler", back), Btn(action, onYes, primary: true)));
        OpenModal(p, back);
    }

    public void OnEvent(GalaxyEvent ev)
    {
        var g = G;
        var player = Player;
        OnDepthEvent(ev);
        switch (ev)
        {
            case GhostSpotted or GhostMissionDone or PlanetSabotaged or GhostRecalled or GhostSwept:
                GhostEvent(ev);
                break;
            case RuinsProbed or RuinsDug or DigLost or DigBeaten or StudyDone or AncientFired:
                AncientEventShown(ev);
                break;
            case LanceFired lf:
                LanceFiredShown(lf);
                if (lf.Side == player) PlayerProfile.Moment(Profiles.Moment.Lance);
                break;
            case BattleStarted s when g.Battles.Find(x => x.Id == s.BattleId) is { Lane: null } attacked && attacked.Defender == player && g.Planets[attacked.PlanetId].Owner == player:
                Alert($"{g.Planets[attacked.PlanetId].Name} attaquée", attacked.PlanetId);
                break;
            case OccupationBegun o when o.From == player:
                // In the seconds the player lives them, at the speed of the moment.
                Alert($"{g.Planets[o.PlanetId].Name} occupée par {NameOf(o.Side)} : prise dans {N(Math.Ceiling(GalaxyRules.CaptureTime / scene.Speed))} s", o.PlanetId);
                break;
            case RallyCancelled r when r.Side == player:
                Notify($"Ralliement de {g.Planets[r.PlanetId].Name} vers {g.Planets[r.Target].Name} annulé : planète perdue", r.PlanetId);
                Sfx.Play(Sound.Alert);
                break;
            case Captured c:
                var planet = g.Planets[c.PlanetId];
                if (c.Side == player)
                {
                    Notify($"{planet.Name} est à toi", planet.Id);
                    Sfx.Play(Sound.Built);
                }
                else if (c.From == player) Alert($"{planet.Name} perdue", planet.Id);
                else if (c.From == Faction.Errant) Notify($"{planet.Name} : les Errants tombent devant {NameOf(c.Side)}", planet.Id);
                else if (c.From == Galaxies.Independent && Galaxies.Known(g, player, planet)) Notify($"{planet.Name} : les indépendants tombent devant {NameOf(c.Side)}", planet.Id);
                break;
            // Production loops make ships all the time: counted together, and left out of the log.
            case PlanetBuilt b when b.Side == player && b.Ship:
                Toast($"Vaisseau terminé : {b.What}");
                Sfx.Play(Sound.Built);
                break;
            case PlanetBuilt b when b.Side == player:
                Notify($"{g.Planets[b.PlanetId].Name} : {b.What} terminé", b.PlanetId);
                Sfx.Play(Sound.Built);
                break;
            case TechResearched t when t.Side == player:
                Notify($"Recherche terminée : {Techs.Defs[t.Tech].Name} niveau {g.Factions[player].Research[t.Tech]}");
                Sfx.Play(Sound.Built);
                break;
            case BountyPaid bp when bp.Side == player:
                var taught = bp.Tech is TechId tech ? $", {Techs.Defs[tech].Name} niveau {g.Factions[player].Research[tech]}" : "";
                var of = bp.Lane is { } l ? $"de l'interception entre {g.Planets[l.A].Name} et {g.Planets[l.B].Name}" : $"de la bataille de {g.Planets[bp.PlanetId].Name}";
                Notify($"Primes {of} : +{N(Js.Round(bp.Credits))} crédits{taught}", bp.PlanetId);
                break;
            case BattleEnded e when e.Attacker == player || e.Defender == player:
                // A defender whose foe falls back holds: that is its victory, as Outcome judges it.
                var good = (e.Result == BattleResult.Attacker ? e.Attacker : e.Defender) == player;
                var what = e.Result == BattleResult.Retreat
                    ? (e.Attacker == player ? "retraite" : "l'ennemi se replie")
                    : good ? "victoire" : "défaite";
                Report($"{Galaxies.BattleName(g, e.PlanetId, e.Lane)} : {what}", TollLines(g, e.Toll, e.Attacker == player, e.PlanetId, e.Defender == player && good), e.PlanetId, good);
                Sfx.Play(good ? Sound.Built : Sound.Alert);
                break;
        }
    }

    /// <summary>
    /// A battle's toll for a side, a line each, as its notice, the log and its end screen give it:
    /// what it lost, its fallen heroes, what it shot down, and what changed at the planet.
    /// `kept`: the side holds the planet still, and what it lost there costs it income.
    /// </summary>
    public static List<string> TollLines(Galaxy g, BattleToll toll, bool attacking, int planetId, bool kept)
    {
        var (mine, theirs) = attacking ? (toll.Attacker, toll.Defender) : (toll.Defender, toll.Attacker);
        var lost = Sim.Battle.CountShips(mine.Ships) > 0;
        var lines = new List<string>();
        if (lost) lines.Add($"Pertes : {DescribeShips(mine.Ships)}");
        if (mine.Heroes.Count > 0) lines.Add($"{(mine.Heroes.Count > 1 ? "Héros tombés" : "Héros tombé")} : {DescribeShips(new ShipCounts(), mine.Heroes)}");
        if (!lost && mine.Heroes.Count == 0) lines.Add("Aucune perte");
        if (Sim.Battle.CountShips(theirs.Ships) + theirs.Heroes.Count > 0) lines.Add($"Abattus : {DescribeShips(theirs.Ships, theirs.Heroes)}");
        if (toll.Salvage > 0 && !attacking) lines.Add($"Butin repris sur les raideurs : +{N(toll.Salvage)} cr");
        if (toll.Before is { } before && toll.After is { } after && DefenseChanges(g, before, after, planetId, kept) is { Length: > 0 } changes) lines.Add(changes);
        return lines;
    }

    /// <summary>What a battle changed at a planet, each part apart so that it translates alone: "Station 2 → 1, Mines 3 → 0, Revenu −14/s".</summary>
    static string DefenseChanges(Galaxy g, PlanetDefense before, PlanetDefense after, int planetId, bool kept)
    {
        var parts = new List<string>();
        if (before.Station != after.Station) parts.Add($"Station {before.Station} → {after.Station}");
        if (before.Platforms != after.Platforms) parts.Add($"Plateformes {before.Platforms} → {after.Platforms}");
        if (before.Mines != after.Mines) parts.Add($"Mines {before.Mines} → {after.Mines}");
        if (before.RepairDock > after.RepairDock) parts.Add("Dock de réparation perdu");
        if (before.IonCannon > after.IonCannon) parts.Add("Canon ionique perdu");
        if (before.Landmark > after.Landmark) parts.Add("Bâtiment exclusif perdu");
        var income = (before.Mines - after.Mines) * Galaxies.MineYield(g, g.Planets[planetId]) + (before.Station - after.Station) * GalaxyRules.StationIncome;
        if (kept && income > 0) parts.Add($"Revenu −{N(Math.Round(income, 1))}/s");
        return string.Join(", ", parts);
    }

    /// <summary>A likely outcome in words, and its color.</summary>
    public static (string Word, Color Color) OutlookWord(BattleOutlook outlook) => outlook switch
    {
        BattleOutlook.CertainVictory => ("Victoire presque certaine", Palette.Ok),
        BattleOutlook.Favorable => ("Favorable", Palette.Ok),
        BattleOutlook.Unfavorable => ("Défavorable", Palette.Danger),
        BattleOutlook.CertainDefeat => ("Défaite presque certaine", Palette.Danger),
        _ => ("Indécise", Palette.Text),
    };

    /// <summary>A battle too one-sided to ask about: a line says so, and its toll comes when it ends.</summary>
    public void ResolvedAlone(GalaxyBattle b) =>
        Notify($"{Galaxies.BattleName(G, b.PlanetId, b.Lane)} : résolue seule, victoire presque certaine", b.PlanetId);

    public bool DialogOpen => modal is not null;

    /// <summary>Échap in a dialog: it closes, or gives way to the one it came from; one that waits for an answer stays.</summary>
    public void Escape()
    {
        if (modal is null || modalStays) return;
        if (modalBack is { } back) back();
        else CloseModal();
    }

    /// <summary>Alone, time stops behind the menu, the options and the help, unless the player had stopped it already: then it stays so when they close.</summary>
    void HoldTime()
    {
        if (scene.Opts.Net is not null || scene.Paused) return;
        scene.TogglePause();
        heldByDialog = true;
    }

    /// <summary>Presses the open dialog's first button; false without a dialog.</summary>
    public bool Accept()
    {
        if (modalFirst is null || !IsInstanceValid(modalFirst)) return false;
        modalFirst.EmitSignal(BaseButton.SignalName.Pressed);
        return true;
    }

    /// <summary>A dialog panel and the column its content goes in.</summary>
    static (PanelContainer Panel, VBoxContainer Box) Dialog()
    {
        var p = HudKit.Panel(24, 24);
        var box = HudKit.Column(16);
        p.AddChild(box);
        return (p, box);
    }

    static HBoxContainer Actions(params Button[] buttons)
    {
        var row = HudKit.Row(8);
        foreach (var b in buttons) row.AddChild(b);
        return row;
    }

    /// <summary>Opens a dialog in place of the open one. `back`: what Échap does in it, if not close it. `stays`: it waits for an answer, Échap leaves it.</summary>
    void OpenModal(PanelContainer content, Action? back = null, bool stays = false)
    {
        // From one dialog to the next, the shade stays: only the panel changes.
        var shaded = modal is not null;
        modal?.QueueFree();
        // The menus' look: their buttons fade as the main menu's do.
        var m = HudKit.Ignore(new Control { Theme = Ui.Menu.Look });
        Sfx.HoverSounds(m);
        m.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var shade = new ColorRect { Color = Palette.Bg with { A = 0.7f }, MouseFilter = Control.MouseFilterEnum.Stop };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        m.AddChild(shade);
        var center = HudKit.Ignore(new CenterContainer());
        center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        center.AddChild(content);
        m.AddChild(center);
        root.AddChild(m);
        if (!shaded)
        {
            HudKit.FadeIn(shade);
            Sfx.Play(Sound.Open);
        }
        HudKit.FadeIn(center);
        modal = m;
        modalFirst = FirstButton(content);
        modalBack = back;
        modalStays = stays;
        tip.Visible = false;
    }

    static Button? FirstButton(Node n)
    {
        foreach (var c in n.GetChildren())
        {
            if (c is Button b) return b;
            if (FirstButton(c) is { } inner) return inner;
        }
        return null;
    }

    void CloseModal()
    {
        if (modal is not null) Sfx.Play(Sound.Close);
        modal?.QueueFree();
        modal = null;
        modalFirst = null;
        modalBack = null;
        modalStays = false;
        if (!heldByDialog) return;
        heldByDialog = false;
        if (scene.Paused) scene.TogglePause();
    }

    /// <summary>Closes the dialog open, if any: a dev run answering it.</summary>
    public void CloseDialog() => CloseModal();

    /// <summary>Over the network, a battle others command in the battle view: watch it, or stay on the map.</summary>
    public void ShowFight(string title, string text, Action watch)
    {
        Sfx.Play(Sound.Alert);
        var (p, box) = Dialog();
        box.AddChild(Heading(title, null, 22));
        box.AddChild(HudKit.Para(text));
        box.AddChild(Actions(Btn("Regarder", () =>
        {
            CloseModal();
            watch();
        }, primary: true), Btn("Rester sur la carte", CloseModal)));
        OpenModal(p);
    }

    /// <summary>The galaxy is on hold until the player picks how to fight.</summary>
    public void PromptBattle(GalaxyBattle b)
    {
        Sfx.Play(Sound.Alert);
        var g = G;
        var player = Player;
        var enemy = b.Attacker == player ? b.Defender : b.Attacker;
        // Over the network, a replica's battle has no world: what each side brings came with the snapshot.
        var (mine, foe) = (Galaxies.ForceOf(b, player), Galaxies.ForceOf(b, enemy));
        var def = foe.Defense;
        var theirs = new List<string> { DescribeShips(foe.Ships, foe.Heroes) };
        if (def.IonCannon > 0) theirs.Insert(0, "canon ionique");
        if (def.Landmark > 0) theirs.Insert(0, "bâtiment exclusif");
        if (def.Station > 0) theirs.Insert(0, $"station niveau {def.Station}");
        if (def.Platforms > 0) theirs.Insert(0, $"{def.Platforms} plateforme{(def.Platforms > 1 ? "s" : "")}");
        var (p, box) = Dialog();
        box.AddChild(Heading(Galaxies.BattleName(g, b.PlanetId, b.Lane), enemy, 22));
        var them = enemy == Faction.Errant ? "les Errants" : enemy == Galaxies.Independent ? "les indépendants de la planète" : NameOf(enemy);
        box.AddChild(HudKit.Para(b.Lane is not null ? $"Ta flotte croise une flotte {NameOf(enemy)} en chemin : impossible de passer sans combattre."
            // Whole sentences, each its own template: put together, "{0} {1}." had none, and the English came out mangled.
            : b.Attacker == player ? $"Tu attaques {them}." : $"Tu es attaqué par {them}."));
        if (enemy == Faction.Errant) box.AddChild(HudKit.Para(RaidBounty(foe.Ships.Of(ShipClass.Colossus) > 0), Palette.Muted));
        if (b.NoRetreat) box.AddChild(HudKit.Para(b.Attacker == player ? "Ton détachement furtif est repéré : il ne peut plus se replier, le combat décide." : "Un détachement furtif est repéré : il ne peut plus se replier.", Palette.Accent));
        // Over the network, the other side may be a player too: the battle starts once both have chosen.
        if (enemy != player && g.Humans.TryGetValue(enemy, out var rival))
        {
            box.AddChild(HudKit.Para($"{rival} joue en face : la bataille commence quand vous avez choisi tous les deux. Si l'un de vous la commande, "
                + "l'IA prend le camp de celui qui la laisse se résoudre seule.", Palette.Muted));
        }
        var dl = HudKit.Ignore(new GridContainer { Columns = 2 });
        dl.AddThemeConstantOverride("h_separation", 16);
        dl.AddThemeConstantOverride("v_separation", 4);
        void Item(string term, string value, Color? color = null)
        {
            dl.AddChild(Text(term, Palette.Accent));
            dl.AddChild(HudKit.Para(value, color, max: 340));
        }
        Item("Tes forces", DescribeShips(mine.Ships, mine.Heroes));
        if (mine.Ranks.Total() > 0)
        {
            dl.AddChild(Text("Dont vétérans", Palette.Accent));
            dl.AddChild(RankIcons(mine.Ranks.Total));
        }
        // Their veterans show as their ships do: the prompt tells their whole fleet.
        if (foe.Ranks.Total() is var seasoned and > 0) theirs.Add($"dont {seasoned} vétéran{(seasoned > 1 ? "s" : "")}");
        Item("En face", string.Join(", ", theirs));
        var (word, hue) = OutlookWord(Galaxies.OutlookOf(b, player));
        Item("Issue probable", word, hue);
        box.AddChild(dl);
        box.AddChild(Actions(
            Btn("Commander la bataille", () =>
            {
                CloseModal();
                scene.Fight(b.Id);
            }, primary: true),
            Btn("Résolution automatique", () =>
            {
                CloseModal();
                scene.AutoResolve(b.Id);
            })));
        // Closed unanswered, it would only come back at once: the galaxy waits for this answer.
        OpenModal(p, stays: true);
    }

    /// <summary>The banner's line while a team holds the galaxy, its count to victory running; null otherwise.</summary>
    public string? ControlLine() => G.Holder is not Side holder || G.Winner is not null ? null
        : Galaxies.Teammates(G, holder, Player) ? $"Tu contrôles la galaxie : victoire dans {Left(Galaxies.ControlTime - G.Held)}"
        : $"{NameOf(holder)} contrôle la galaxie : défaite dans {Left(Galaxies.ControlTime - G.Held)}";

    public void ShowEnd(bool won)
    {
        if (defeatTold)
        {
            var (done, lines) = Dialog();
            lines.AddChild(Heading("Fin de la campagne", null, 22));
            lines.AddChild(HudKit.Para($"Les {Factions.Defs[Galaxies.RaceOf(G, G.Winner!.Value)].Name} l'emportent."));
            lines.AddChild(Actions(Btn("Menu", scene.ToMenu, primary: true)));
            OpenModal(done);
            return;
        }
        Music.Sting(won);
        // The tutorial counts for nothing, as the battle's does not.
        if (!G.Tutorial) PlayerProfile.CampaignEnded(won);
        var (p, box) = Dialog();
        box.AddChild(Heading(won ? "Victoire" : "Défaite", Player, 22));
        box.AddChild(HudKit.Para(Galaxies.WonByControl(G)
            ? won ? $"Les deux tiers de la galaxie sont restés à toi pendant {Minutes(Galaxies.ControlTime)}."
                : $"{NameOf(G.Winner!.Value)} a tenu les deux tiers de la galaxie pendant {Minutes(Galaxies.ControlTime)}."
            : won ? "Plus aucune faction rivale n'a de planète." : "Tu n'as plus aucune planète."));
        if (scene.Opts.Net is { Replica: false }) box.AddChild(HudKit.Para("Retourner au menu termine la partie pour tous les joueurs.", Palette.Muted));
        box.AddChild(Actions(Btn("Menu", scene.ToMenu, primary: true)));
        OpenModal(p);
    }

    /// <summary>
    /// The player is out while others fight on: defeat now, unless allies may still win it for them.
    /// They may watch what comes next, nothing hidden any more, or leave.
    /// </summary>
    public void ShowKnockedOut(bool allies)
    {
        if (!allies)
        {
            defeatTold = true;
            Music.Sting(false);
            if (!G.Tutorial) PlayerProfile.CampaignEnded(false);
        }
        var (p, box) = Dialog();
        box.AddChild(Heading(allies ? "Éliminé" : "Défaite", Player, 22));
        box.AddChild(HudKit.Para(allies ? "Tu n'as plus ni planète ni flotte, mais tes alliés se battent encore : leur victoire sera la tienne."
            : "Tu n'as plus ni planète ni flotte. La galaxie continue sans toi."));
        if (scene.Opts.Net is { Replica: false }) box.AddChild(HudKit.Para("Retourner au menu termine la partie pour tous les joueurs.", Palette.Muted));
        box.AddChild(Actions(Btn("Regarder la suite", CloseModal, primary: true), Btn("Quitter", scene.ToMenu)));
        OpenModal(p);
    }

    /// <summary>
    /// The codex (Ui/Codex.cs), by default over the help: time stays still behind both, and closing it goes back to the help.
    /// `open`: what it shows first (--codex). `back`: the dialog it came from instead, the menu's.
    /// </summary>
    public void ShowCodex(string? open = null, Action? back = null)
    {
        if (back is null)
        {
            if (modal is null) ShowHelp();
            back = ShowHelp;
        }
        OpenModal(Ui.Codex.Panel(Race, back, open), back);
    }

    void ShowHelp()
    {
        HoldTime();
        var (p, box) = Dialog();
        box.AddChild(Heading("Carte galactique", null, 22));
        // The keys and the rules scroll on a small window, so that the dialog and its button stay on screen.
        var content = HudKit.Column(16);
        var pad = HudKit.Ignore(new MarginContainer());
        // Room for the scroll bar, which would otherwise cover the end of the lines.
        pad.AddThemeConstantOverride("margin_right", 14);
        pad.AddChild(content);
        var scroll = HudKit.Scroll(pad);
        box.AddChild(scroll);
        content.AddChild(Controls.List(Controls.Galaxy));
        if (scene.Opts.Net is null) content.AddChild(HudKit.Para($"La galaxie démarre en pause : donne tes premiers ordres, puis lance le temps ({Bindings.Label(Bindings.Pause)}). Le menu et l'aide l'arrêtent aussi.", Palette.Muted));
        content.AddChild(HudKit.Para("Les planètes libres sont tenues par des indépendants, dont la garnison se défend : plus la planète est riche et loin des capitales, plus elle est forte. "
            + $"On peut aussi les convaincre de te rejoindre sans combat depuis une planète voisine : des crédits et {N(Galaxies.CourtTime)} s, garnison comprise, moins cher avec une bonne réputation. "
            + "La guerre entre grands camps use : pertes, planètes perdues et fronts tenus font monter la lassitude, qui ronge le revenu ; la paix la fait retomber, et une IA lasse cherche la paix. "
            + "Une paix durable ne finit jamais d'elle-même et ne se rompt pas : on la dénonce, avec un préavis. Le commerce grandit avec la paix, et l'on peut échanger planètes et technologies contre des crédits. "
            + $"Chaque capitale démarre avec une station niveau {Galaxies.CapitalStation} ; tant que son camp la tient avec sa station, elle relève seule ses plateformes détruites, "
            + $"une toutes les {N(Galaxies.RaiseTime)} s, jusqu'à {Galaxies.CapitalPlatforms}. "
            + "Au début, une paix de départ (réglée au salon) interdit toute attaque entre grands camps ; elle ne se rompt pas. "
            + $"Une flotte seule prend une planète sans défense en {N(GalaxyRules.CaptureTime)} s ({N(GalaxyRules.NeutralCaptureTime)} s si elle est neutre). "
            + "Quand deux camps se rencontrent, la bataille se commande dans la vue tactique ou se résout seule. "
            + "Tes vaisseaux gardent leurs rangs de vétéran d'une bataille à l'autre. "
            + "Les flottes traversent les planètes neutres ou alliées et s'arrêtent aux planètes ennemies. Tu perds quand tu n'as plus de planète. "
            + "Chaque planète a deux files : bâtiments et vaisseaux. Certaines planètes ont un bonus. "
            + $"À plus de {N(Galaxies.SupplyLanes)} voies de tes stations, une flotte est hors ravitaillement : elle s'use de {HudKit.Percent(Galaxies.SupplyWear * 60)} par minute et ne se répare plus. "
            + $"L'écran Diplomatie ({Bindings.Label(Bindings.Diplomacy)}) montre les relations de tous les camps et, avant chaque offre, la réponse d'une IA : trêves, alliances, commerce, vision partagée, guerres communes, tributs et ultimatums ; trahir abîme ta réputation auprès de tous. Toutes les quelques minutes, un événement survient : épave à récupérer, bande errante, tempête ionique, essor commercial, caravane nomade à couler. "
            + "Les Errants, neutres, gardent la planète la plus isolée avec leur Colosse : ils n'en bougent jamais et ne comptent pas pour la victoire. "
            + $"Chaque vaisseau abattu rapporte {HudKit.Percent(Worlds.KillShare)} de sa valeur ; le Colosse, {N(Raids.Bounty)} crédits et un niveau de recherche. "
            + "La campagne se sauvegarde toute seule ; « Continuer la campagne » la reprend depuis le menu.", Palette.Muted));
        if (G.Control)
        {
            content.AddChild(HudKit.Para($"Une équipe qui tient {Galaxies.ControlPlanets(G)} planètes, les deux tiers de la galaxie, pendant {Minutes(Galaxies.ControlTime)} gagne aussi la campagne. "
                + "Passer dessous remet le décompte à zéro, et les IA rompent leurs trêves avec elle.", Palette.Muted));
        }
        content.AddChild(HudKit.Para("Diplomatie, au-delà des offres : chaque IA retient tes actes (« Mémoire des actes » de l'écran Diplomatie) ; ils pèsent sur sa confiance puis s'estompent, les trahisons le plus longtemps, et ta parole compte auprès de tous les camps. "
            + $"Avec un camp en paix ou allié, « Demander un soutien » t'envoie {N(Galaxies.SupportAmount)} crédits mais te laisse lui devoir un service : sa confiance baisse de {N(Galaxies.ServiceTrust)} jusqu'à ce que tu le rendes ({N(Galaxies.ServiceCost)} crédits), au plus {Minutes(Galaxies.ServiceTime)}. "
            + $"Un ultimatum qu'un camp défie reste une menace ouverte {Left(Galaxies.ThreatTime)} : « Tenir ma menace » déclare la guerre et ta parole monte de {N(Galaxies.ThreatKept)} ; la laisser tomber la fait baisser de {N(-Galaxies.ThreatLapsed)}. "
            + $"Entre alliés, « Fixer un objectif » désigne, en {Minutes(Galaxies.GoalTime)}, une planète ennemie à prendre, une planète des deux à défendre contre un ennemi commun, ou la flotte d'un ennemi commun à détruire : atteint, sa confiance monte de {N(Galaxies.GoalTrust)} et ta parole de {N(Galaxies.GoalWord)} ; "
            + $"manqué sans que tu aies tenu au moins le quart de la force demandée, elles baissent de {N(-Galaxies.GoalBlameTrust)} et de {N(-Galaxies.GoalBlameWord)}. "
            + "Les IA t'écrivent aussi d'elles-mêmes : proposition, ultimatum, appel à l'aide, félicitations, avertissement. Un message à la fois, avec son délai et ce que vaut le silence ; jamais pendant la paix de départ.", Palette.Muted));
        content.AddChild(HudKit.Para("Nomades : selon l'option « Nomades » du salon (Absents, Rares, Nombreux), les Errants tiennent des camps, des planètes entre les capitales : une garnison faible qui ne sort jamais, ni station ni construction. "
            + "Les prendre est facultatif ; un camp pris devient une planète ordinaire. Une caravane sans armes traverse parfois la carte : qui la coule touche la valeur de ses vaisseaux. "
            + $"Un camp lance une petite bande contre la planète voisine, une à la fois : toutes les {N(Galaxies.RaidGap / 60)} à {N((Galaxies.RaidGap + Galaxies.RaidSpread) / 60)} minutes environ en Nombreux, {N(Galaxies.FewRaidPace)} fois moins souvent en Rares. En Nombreux, des mercenaires campent {Minutes(Galaxies.MercenaryTime)} sur une planète proche d'un camp : si elle est à toi, le bouton « Engager les mercenaires » de la planète les achète contre des crédits. "
            + $"Un raid est annoncé {N(Galaxies.WarBandWarning)} s à l'avance avec ce qu'il met en jeu : des crédits (une minute du revenu de la planète), sa production et une flotte qui s'y trouve. "
            + $"Une planète pillée perd ces crédits et ne rapporte que la moitié pendant {Minutes(Galaxies.DisturbTime)} ; aucun raid ne la vise d'ici là. Un raid repoussé rend à son défenseur {HudKit.Percent(Galaxies.SalvageShare)} de sa valeur, en plus des primes. "
            + $"Une flotte isolée (sans station, plateforme, canon ionique ni bassin sur la planète, sans héros ni grande coque) que la bande écrase d'au moins {N(Galaxies.CaptureOdds)} fois n'est pas combattue : elle est capturée, retenue {Minutes(Galaxies.CaptiveHold)} sur la planète. "
            + "Elle ne combat ni n'obéit, mais compte toujours dans ton plafond de flotte ; battre la bande là-bas la libère telle qu'elle était, sinon la bande la pille et l'emmène pour de bon.", Palette.Muted));
        content.AddChild(HudKit.Para("Flottes : dans l'envoi d'une planète, « 1 », « ½ » et « Tout » règlent d'un coup les quantités. En bas, « Flottes inactives » et « File vide » listent ce qui attend un ordre ; "
            + $"{Bindings.Label(Bindings.Idle)} et {Bindings.Label(Bindings.EmptyQueue)} vont à la suivante, et une alerte prévient quand une file se vide. "
            + "Zoomée, la carte montre en bas à droite une mini-carte : un clic ou un glisser y déplace la vue (réglage « Mini-carte de la galaxie »).", Palette.Muted));
        content.AddChild(HudKit.Para("Académie militaire : un bâtiment à trois niveaux, cher, qui demande une station du même niveau. Les vaisseaux construits sur sa planète sortent au rang 1. "
            + "Sa planète ouvre aussi le menu « Formation » de la flotte qui y est posée : chaque vaisseau y monte d'un rang, jusqu'au rang 2, contre des crédits et du temps ; "
            + "les niveaux 2 et 3 prennent plus de vaisseaux à la fois, le niveau 2 donne accès au rang 2. Les rangs 3 et élite se gagnent au combat. "
            + "Pendant la formation la flotte reste sur la planète ; une bataille ici l'interrompt, sans rang gagné et sans perte de crédits.", Palette.Muted));
        content.AddChild(HudKit.Para($"Fantômes : une à {N(Galaxies.GhostMax)} croiseurs furtifs, seuls dans une flotte (envoie-les à part), sont invisibles pour l'ennemi, sur la carte comme en route ; "
            + "ils entrent sur ses planètes sans combat. Hors de chez toi ils ne prennent ni ne défendent rien. Sur une planète d'un camp en guerre avec toi, un fantôme mène une mission à la fois : "
            + $"espionner (la planète t'est connue {Steps(Galaxies.IntelTime)}), saboter la production ({Steps(Galaxies.HaltTime)} d'arrêt), saboter les boucliers (ils démarrent une bataille à {HudKit.Percent(1 - Galaxies.WeakenShare)}), piller (une minute de revenu) "
            + "ou l'embuscade (il se montre et tire le premier). Un pas dure "
            + $"{N(Galaxies.GhostBeat)} s de galaxie ; le premier pas sur une planète est sans risque, puis chaque pas peut le faire repérer : {HudKit.Percent(Galaxies.DetectionRisk)} par point de détection de la planète "
            + $"(niveau de la station, plus 1 pour des plateformes, un canon ionique et un laboratoire), {HudKit.Percent(Galaxies.PresenceRisk)} par pas déjà passé là, plus le risque de la mission, {HudKit.Percent(Galaxies.RiskCap)} au plus. "
            + "Repéré, un fantôme est une flotte comme une autre : la bataille s'engage, sans retraite possible, et il peut gagner contre une petite garnison. "
            + $"Hors de chez toi, son autonomie est de {Steps(Galaxies.GhostAutonomy)} : ensuite il rentre seul. Contre les fantômes ennemis, « Balayer la planète » ({N(Galaxies.SweepCost)} cr) démasque à coup sûr ceux qui s'y cachent. "
            + "L'IA a aussi des fantômes.", Palette.Muted));
        if (Galaxies.HasSites(G))
        {
            content.AddChild(HudKit.Para($"Recherches antiques : certaines ruines, marquées d'un éclat de pierre, tiennent un fragment d'arme, de coque ou de noyau, gardé par des sentinelles qui valent des points de flotte. "
                + $"Une sonde ({N(Ancients.ProbeCost)} cr, {Span(Ancients.ProbeTurns * Ancients.Turn)}) révèle la garde et le fragment ; une flotte posée sur la planète fouille {Span(Ancients.DigTurns * Ancients.Turn)} et les emporte si elle pèse la garde, "
                + "sinon elle est anéantie. Qui finit le premier prend les ruines. "
                + $"L'institut des antiques (station niveau {Ancients.InstituteStation}, un par camp) étudie les fragments, une étude à la fois, dans le bouton « Antiques » : arme de destruction, Sentinelle ancienne (un seul vaisseau, très puissant) et technologies. "
                + $"Le Cataclysme frappe une planète ennemie jusqu'à {Ancients.Reach} voies de l'institut, puis recharge {Span(Ancients.CataclysmRecharge)}. Chaque tir augmente la méfiance des autres camps, qui baisse peu à peu : à {N(Ancients.Dreaded)}, aucune IA n'accorde plus de trêve ni de paix.", Palette.Muted));
        }
        // The codex comes back here when it is closed: time stays still until the help closes too.
        box.AddChild(Actions(Btn("Codex", () => ShowCodex()), Btn("Fermer", CloseModal, primary: true)));
        OpenModal(p);
        // Wrapped lines know their height once laid out: the scroll takes it then, up to what the window leaves.
        Callable.From(() =>
        {
            if (IsInstanceValid(scroll)) HudKit.Fit(scroll, root.Size.Y - 200);
        }).CallDeferred();
    }
}
