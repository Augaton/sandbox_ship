// Battle HUD, in Control nodes above the battle view: top bar, selection, production,
// minimap, control groups, toasts and alerts, the sandbox panel, the piloting banner and the
// tooltip; the selection panel is in Hud.Selection.cs, the dialogs in Hud.Dialogs.cs. It
// reads the simulation and calls its commands; it never changes simulation state on its own.
// Port of src/ui/hud.ts; its look is src/ui/hud.css.
using Godot;
using SandboxShip.Battle;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;
using static SandboxShip.Ui.HudKit;

namespace SandboxShip.Ui;

public partial class Hud : CanvasLayer
{
    enum Tab { Ships, Buildings, Research }

    /// <summary>One element of a production queue: what it is, its place, its progress, and how to cancel it.</summary>
    sealed record QueueEntry(string Label, string Key, double Progress, Action Cancel, double? Left = null, Texture2D? Icon = null);

    const double RefreshMs = 100;
    static readonly double[] Speeds = [0.5, 1, 2, 4];
    /// <summary>The build buttons, small to big, the classes added last beside their kin; none left out.</summary>
    static readonly ShipClass[] ShipyardClasses =
    [
        .. new[]
        {
            ShipClass.Scout, ShipClass.Fighter, ShipClass.Interceptor, ShipClass.Bomber, ShipClass.Corvette, ShipClass.Support, ShipClass.Torpedo,
            ShipClass.Frigate, ShipClass.Rammer, ShipClass.Jammer, ShipClass.Stealth, ShipClass.Artillery, ShipClass.Brood,
        }.Concat(Ships.All).Distinct().Where(c => !Ships.Defs[c].FromHangar && !Ships.Defs[c].Antique),
    ];
    const int ColumnWidth = 176, ColumnGap = 4, TileWidth = 46, TileHeight = 50, TierWidth = 40;
    const int SideWidth = 350, DetailWidth = 360, BuildWidth = 420;

    readonly BattleScreen scene;
    readonly bool sandbox;
    /// <summary>The title of a campaign battle (its planet, or its lane): no building, no sandbox, and the attacker may retreat.</summary>
    readonly string? campaign;

    Control root = null!;
    Label credits = null!, level = null!;
    Label? creditsValue, income;
    HudTile pauseButton = null!, objectiveButton = null!;
    Button? speedButton;
    HFlowContainer quickbar = null!, groupbar = null!;
    VBoxContainer center = null!;
    PanelContainer radar = null!;
    bool? selectionFramed;
    /// <summary>The reserve: large hulls built and waiting to be dragged onto the battlefield; hidden while empty.</summary>
    PanelContainer reservePanel = null!;
    HFlowContainer reserveRow = null!;
    /// <summary>How many ships the reserve held at the last refresh: one more is announced.</summary>
    int reserveSeen;
    /// <summary>The reserve by kind of ship, in the order first built, refilled at each refresh.</summary>
    readonly List<(ReserveShip Ship, int Count)> reserveKinds = [];
    /// <summary>Whether a ship come into the reserve was announced already.</summary>
    bool reserveTold;
    ScrollContainer selectionScroll = null!;
    VBoxContainer selection = null!, detail = null!, commands = null!, extras = null!;
    /// <summary>A production tab: its button and its name, what it shows, how many it has under way.</summary>
    sealed record TabParts(HudTile Button, string Label, Control Body, int Queued = 0, int Done = 0);

    readonly Dictionary<Tab, TabParts> tabs = [];
    PanelContainer? buildPanel;
    Control? buildSpacer;
    /// <summary>Whether the production shows its buttons, and on which tab; it starts folded, out of the battle's way.</summary>
    bool buildOpen, stationOpened;
    HudTile? hireCheck;
    Label? pointedLine;
    LabelButton? pointed;
    Tab tab = Tab.Ships;
    PanelContainer selectionPanel = null!;
    readonly List<ScrollContainer> buildScrolls = [];
    readonly List<(GridContainer Grid, int Column)> grids = [];
    HFlowContainer? unitsQueue, buildingsQueue, researchStatus;
    /// <summary>Last rendered signature of each queue.</summary>
    readonly Dictionary<HFlowContainer, string> lists = [];
    readonly Dictionary<ShipClass, LabelButton> shipButtons = [];
    /// <summary>The mercenaries switch of the ships tab: a click hires the ship at once, for more, instead of queueing it.</summary>
    bool hiring;
    readonly Dictionary<BuildableType, LabelButton> structureButtons = [];
    /// <summary>A button for each kind of building the player owns that has levels: its next one.</summary>
    readonly Dictionary<BuildableType, LabelButton> tierButtons = [];
    readonly Dictionary<TechId, LabelButton> techButtons = [];
    readonly Dictionary<HeroId, LabelButton> heroButtons = [];
    Button? upgradeButton;
    /// <summary>The station level the upgrade button pictures, 0 for none.</summary>
    int upgradeLevel;
    /// <summary>The upgrade button's tooltip (what the next level brings), and what it was made for.</summary>
    string upgradeTip = "";
    (int Level, StationDoctrine Doctrine, double Hull, double Shield, string Language) upgradeTipKey;
    /// <summary>From station level 3, the doctrine's title and buttons, until one is picked.</summary>
    readonly Dictionary<StationDoctrine, LabelButton> doctrineButtons = [];
    Control? doctrineTitle, doctrineRow;
    /// <summary>Whether the player was told their station may pick its doctrine.</summary>
    bool doctrineTold;
    Minimap minimap = null!;
    readonly ToastStack toasts = new(compact: true);
    PanelContainer? sandboxPanel;
    OptionButton? spawnFaction, spawnWhat;
    Button? spawnButton;
    PanelContainer pilotBanner = null!, pauseBanner = null!;
    Label pauseText = null!;
    RichTextLabel pilotText = null!;
    PanelContainer tip = null!;
    VBoxContainer tipLines = null!;
    double timer;
    /// <summary>The selection last shown, by size and first ship: a new one refreshes the panel at once.</summary>
    (int Count, int First) selectionSig;

    public Hud(BattleScreen scene, bool sandbox, string? campaign)
    {
        this.scene = scene;
        this.sandbox = sandbox;
        this.campaign = campaign;
    }

    World World => scene.World;
    /// <summary>
    /// The sandbox's button and panel, where the world takes their commands: not in the campaign, over the network, in the
    /// tutorial nor in a replay, where every one of them was refused.
    /// </summary>
    bool SandboxTools => World.SandboxTools && scene.Opts.Replay is null;
    Side Player => scene.Opts.Player;
    /// <summary>The player's race: its ships, prices and heroes.</summary>
    Faction Race => Worlds.RaceOf(World, Player);
    Vector2 Screen => scene.ScreenSize;

    public override void _Ready()
    {
        Layer = 1;
        root = Ignore(new Control { Theme = UiTheme.Hud() });
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        BuildTopbar();
        BuildBottombar();
        if (SandboxTools) BuildSandbox(sandbox);
        BuildOverlays();
        BuildModes();
        BuildObjective();
        KeyTips();
        Bindings.Changed += KeyTips;
        TreeExiting += () => Bindings.Changed -= KeyTips;
        RefreshModes();
        Refresh();
    }

    /// <summary>The tooltips that name a key: the options, open over the battle, may change it.</summary>
    void KeyTips()
    {
        pauseButton.TooltipText = $"Pause ({Bindings.Label(Bindings.Pause)})";
        foreach (var t in tabs.Values) t.Button.TooltipText = $"{t.Label} : ouvrir ou replier ({Bindings.Label(Bindings.Build)})";
    }

    void BuildTopbar()
    {
        var f = Factions.Defs[Race];
        var row = Row(8);
        row.Position = new Vector2(10, 6);
        row.CustomMinimumSize = new Vector2(0, 28);
        root.AddChild(row);
        var emblem = row.Add(Emblem(Player));
        emblem.MouseFilter = Control.MouseFilterEnum.Stop;
        emblem.TooltipText = $"{Lang.T(f.Name)}\n{Lang.T(f.Trait.Name)} : {Lang.T(f.Trait.Description)}";
        credits = row.Add(Text(campaign ?? "", size: 14));
        credits.Visible = campaign is not null;
        if (campaign is null)
        {
            creditsValue = row.Add(Readout("", Colors.White, 17));
            income = row.Add(Readout("", Palette.Muted, 13));
        }
        level = row.Add(Text("", Palette.Accent, 13));
        foreach (var label in row.GetChildren().OfType<Label>())
        {
            label.AddThemeConstantOverride("outline_size", 5);
            label.AddThemeColorOverride("font_outline_color", UiTheme.Ink);
        }

        var tools = Row(4);
        tools.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        tools.GrowHorizontal = Control.GrowDirection.Begin;
        tools.OffsetRight = -8;
        tools.OffsetTop = 8;
        root.AddChild(tools);
        if (campaign is not null && scene.Opts.Campaign is { NoRetreat: false } && scene.Opts.Campaign.Attacker == Player && scene.Opts.Net is not { Watching: true })
        {
            tools.AddChild(Button("Retraite", scene.Retreat, "Les survivants regagnent la planète d'où ils venaient", 28));
        }
        HudTile Tool(OrderGlyph glyph, Action act) => tools.Add(new HudTile(Glyphs.Of(glyph), Palette.Text, act).Sized(28, 28));
        objectiveButton = Tool(OrderGlyph.Goal, ToggleObjective);
        objectiveButton.TooltipText = "Objectif : le lire ou le replier";
        objectiveButton.Visible = false;
        pauseButton = Tool(OrderGlyph.Pause, scene.TogglePause);
        if (scene.Opts.Net is null)
        {
            speedButton = tools.Add(Button("×1", () => StepSpeed(1), "Vitesse : clic, plus vite ; clic droit, moins vite", 28));
            speedButton.CustomMinimumSize = new Vector2(42, 28);
            speedButton.AddThemeFontSizeOverride("font_size", 14);
            speedButton.GuiInput += ev =>
            {
                if (ev is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }) return;
                speedButton.AcceptEvent();
                StepSpeed(-1);
            };
        }
        Tool(OrderGlyph.Menu, PauseMenu).TooltipText = "Menu (Échap) : options, commandes, quitter";
    }

    void StepSpeed(int step)
    {
        var i = Array.IndexOf(Speeds, scene.Speed);
        scene.SetSpeed(Speeds[(i + step + Speeds.Length) % Speeds.Length]);
    }

    /// <summary>The player's star lance in the top bar: building, charging, or ready to fire.</summary>
    string LanceStatus()
    {
        var lance = World.Entities.FirstOrDefault(e => e.Side == Player && e.Type == "starLance");
        if (lance is null) return "";
        if (lance.Build < 1) return $"Lance stellaire en construction {Percent(lance.Build)}";
        var wait = lance.Abilities[0].Cooldown;
        return wait > 0 ? $"Lance stellaire {Percent(1 - wait / Abilities.Defs[AbilityId.StarLance].Cooldown)}" : "Lance stellaire prête";
    }

    /// <summary>Whose an entity is, to the player: "ennemi", "allié", or nothing for its own.</summary>
    string Relation(Entity e) => e.Side == Player ? "" : Worlds.Foes(World, e.Side, Player) ? "ennemi" : "allié";

    /// <summary>A side's emblem, 24 pixels, crisp: its race's, in its color.</summary>
    TextureRect Emblem(Side side) => Ignore(new TextureRect
    {
        Texture = Logos.Emblem(Worlds.RaceOf(World, side), 2, Palette.Rgb(World, side)),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        CustomMinimumSize = new Vector2(24, 24),
        TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
    });

    void BuildBottombar()
    {
        var bar = Row(8);
        bar.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
        bar.OffsetLeft = 8;
        bar.OffsetRight = -8;
        bar.OffsetBottom = -8;
        bar.OffsetTop = -8;
        bar.GrowVertical = Control.GrowDirection.Begin;
        root.AddChild(bar);

        var left = Column(6);
        left.SizeFlagsVertical = Control.SizeFlags.ShrinkEnd;
        bar.AddChild(left);
        quickbar = Flow(4);
        left.AddChild(quickbar);
        radar = Plate(3, 3);
        radar.AddThemeStyleboxOverride("panel", UiTheme.Cut(UiTheme.Ink with { A = 0.5f }, UiTheme.Steel, 0, 3, 3));
        minimap = new Minimap(scene);
        radar.AddChild(minimap);
        left.AddChild(radar);

        center = Column(6);
        center.CustomMinimumSize = new Vector2(SideWidth, 0);
        center.SizeFlagsVertical = Control.SizeFlags.ShrinkEnd;
        bar.AddChild(center);
        // Amber, the color of what is chosen, while something is selected; steel while nothing is.
        selectionPanel = Plate();
        center.AddChild(selectionPanel);
        var inside = Column(HudTile.Gap);
        extras = Column(0);
        inside.AddChild(extras);
        selection = Column(0);
        selectionScroll = Scroll(selection);
        inside.AddChild(selectionScroll);
        detail = Column(2);
        inside.AddChild(detail);
        commands = Column(5);
        inside.AddChild(commands);
        groupbar = Flow(4);
        inside.AddChild(groupbar);
        selectionPanel.AddChild(inside);
        reservePanel = Ignore(Plate());
        reservePanel.AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
        reservePanel.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        reservePanel.Visible = false;
        reserveRow = Flow(4);
        reservePanel.AddChild(reserveRow);
        center.AddChild(reservePanel);

        // Room left to the battle when the production is folded, which then keeps the right; the open production takes it.
        buildSpacer = bar.Add(Ignore(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }));
        // Nothing to build in a campaign battle, nor in attrition, which has no income.
        if (campaign is null && Modes.HasEconomy(World.Mode.Kind)) BuildProduction(bar);
        ShowTab();
    }

    bool OwnStationSelected() => scene.Selected.Count == 1 && World.Entities.Get(scene.Selected.First()) is { Type: "station" } e && e.Side == Player;

    void FollowStation()
    {
        if (buildPanel is null) return;
        var on = OwnStationSelected();
        if (on == stationOpened || on && buildOpen) return;
        stationOpened = on;
        buildOpen = on;
        ShowTab();
    }

    void BuildProduction(HBoxContainer bar)
    {
        buildPanel = Plate(8, 8);
        buildPanel.SizeFlagsVertical = Control.SizeFlags.ShrinkEnd;
        bar.AddChild(buildPanel);
        var box = Column(6);
        buildPanel.AddChild(box);
        var tabRow = box.Add(Row(4));
        Control AddTab(Tab id, string label, OrderGlyph glyph)
        {
            var button = tabRow.Add(new HudTile(Glyphs.Of(glyph), Palette.Text, () => PressTab(id)));
            var body = box.Add(Column(6));
            tabs[id] = new TabParts(button, label, body);
            return body;
        }
        // Buttons scroll inside each tab; tabs and queue stay in view.
        VBoxContainer Scrolled(Control tab)
        {
            var list = Column(6);
            var s = Scroll(list);
            tab.AddChild(s);
            buildScrolls.Add(s);
            return list;
        }
        GridContainer Grid(Control parent, int column = ColumnWidth)
        {
            var g = Ignore(new GridContainer { Columns = 1 });
            g.AddThemeConstantOverride("h_separation", ColumnGap);
            g.AddThemeConstantOverride("v_separation", ColumnGap);
            parent.AddChild(g);
            grids.Add((g, column));
            return g;
        }
        HFlowContainer Queue(Control tab)
        {
            var q = Flow(4);
            tab.AddChild(q);
            tab.MoveChild(q, 0);
            return q;
        }

        var ships = AddTab(Tab.Ships, "Vaisseaux", OrderGlyph.Ships);
        var shipList = Scrolled(ships);
        var shipRow = shipList.Add(Flow(ColumnGap));
        foreach (var cls in ShipyardClasses)
        {
            var b = BuildTile(Ships.OrderName(cls), Assets.ShipIcon(Race, cls));
            // Shift: five at once, as many as the queue and the credits allow.
            b.Pressed += () => Report(scene.Sink.Send(hiring ? new Command.HireShip(cls) : new Command.EnqueueShip(cls, Input.IsKeyPressed(Key.Shift) ? 5 : 1)));
            // Right click: keep this class in production.
            b.GuiInput += ev =>
            {
                if (ev is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }) return;
                b.AcceptEvent();
                var on = World.Factions[Player].Repeat.Contains(cls);
                scene.Sink.Send(new Command.SetLoop(cls, !on));
                Toast($"{Ships.Defs[cls].Name} : production en boucle {(on ? "arrêtée" : "lancée")}");
                Refresh();
            };
            shipRow.AddChild(b);
            shipButtons[cls] = b;
        }
        foreach (var h in Heroes.Of(Race))
        {
            var id = h.Id;
            var b = BuildTile($"{h.Name}, {h.Title.ToLowerInvariant()}", Assets.ShipIcon(Race, h.Base));
            b.SetBadge("★");
            var power = Abilities.Defs[h.Ability];
            b.TooltipText = $"{h.Description} {power.Name} : {power.Description}";
            b.Pressed += () => Report(scene.Sink.Send(new Command.EnqueueHero(id)));
            shipRow.AddChild(b);
            heroButtons[id] = b;
        }
        unitsQueue = Queue(ships);

        var buildings = AddTab(Tab.Buildings, "Bâtiments", OrderGlyph.Buildings);
        var buildingList = Scrolled(buildings);
        upgradeButton = Button("", () => Report(scene.Sink.Send(new Command.UpgradeStation())), "", 36);
        upgradeButton.AddThemeFontSizeOverride("font_size", 14);
        upgradeButton.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        upgradeButton.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
        buildingList.AddChild(upgradeButton);
        // From level 3, the station's doctrine for the battle: three buttons, until one is picked.
        doctrineTitle = Text("Doctrine de la station, pour toute la bataille :", Palette.Accent);
        buildingList.AddChild(doctrineTitle);
        var doctrines = Grid(buildingList);
        doctrineRow = doctrines;
        foreach (var d in StationDoctrines.All)
        {
            var doctrine = d;
            var b = BuildButton(StationDoctrines.Defs[d].Name);
            b.Pressed += () => Report(scene.Sink.Send(new Command.ChooseStationDoctrine(doctrine)));
            doctrines.AddChild(b);
            doctrineButtons[d] = b;
        }
        // Each kind of building: the button that places one and, once some stand, the one that takes them up a level.
        var structureRow = buildingList.Add(Flow(ColumnGap));
        foreach (var type in Buildables.All.Where(t => Buildables.Builds(Race, t)))
        {
            var pair = structureRow.Add(Row(2));
            var b = pair.Add(BuildTile(Buildables.Defs[type].Name, Assets.BuildingIcon(Race, type)));
            b.Pressed += () => scene.Controls.SetMode(new PlaceMode(type));
            structureButtons[type] = b;
            if (Buildables.Defs[type].Tiers is null) continue;
            var up = pair.Add(TierButton());
            up.Visible = false;
            up.Pressed += () => UpgradeKind(type, Input.IsKeyPressed(Key.Shift));
            up.GuiInput += ev =>
            {
                if (ev is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }) return;
                up.AcceptEvent();
                ShowKind(type);
            };
            tierButtons[type] = up;
        }
        buildingsQueue = Queue(buildings);

        var research = AddTab(Tab.Research, "Recherche", OrderGlyph.Research);
        var techRow = Scrolled(research).Add(Flow(ColumnGap));
        foreach (var tech in Techs.All)
        {
            var t = tech;
            var b = BuildTile("", new GlyphIcon(Glyphs.Of(t), Palette.Text, 24));
            b.Pressed += () => Report(scene.Sink.Send(new Command.StartResearch(t)));
            techRow.AddChild(b);
            techButtons[tech] = b;
        }
        researchStatus = Queue(research);
        pointedLine = tabRow.Add(Text("", Palette.Text, 13));
        pointedLine.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        pointedLine.HorizontalAlignment = HorizontalAlignment.Center;
        pointedLine.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        hireCheck = tabRow.Add(new HudTile(Glyphs.Of(OrderGlyph.Hire), Palette.Text, () => { hiring = !hiring; Refresh(); }));
        hireCheck.TooltipText = $"{Lang.T("Mercenaires")}\n{Lang.T($"Engager au lieu de construire : le vaisseau arrive tout de suite en réserve, pour {Structures.MercenaryPremium:0.#} fois le prix. Ni file, ni chantier naval.")}";
    }

    /// <summary>The upgrade button's tooltip: what the station's next level brings, made again only when that changes.</summary>
    string UpgradeTip(FactionState f, Entity? station)
    {
        var key = (station?.Level ?? 0, f.Doctrine, Worlds.HullMult(World, Player), Worlds.ShieldMult(World, Player), Lang.Current);
        if (key == upgradeTipKey) return upgradeTip;
        upgradeTipKey = key;
        return upgradeTip = LevelPreviews.Station(World, Player) is { } p ? PreviewText(Lang.T($"Station niveau {p.Level}"), p) : "";
    }

    /// <summary>A level's preview as lines: its price, each figure before and after, its parts, what it opens. Each word is translated before they are joined.</summary>
    internal static string PreviewText(string title, LevelPreview p)
    {
        var lines = new List<string> { $"{title} : {N(p.Cost)} cr, {N(p.Time)} s" };
        foreach (var g in p.Gains) lines.Add($"{Lang.T(g.Label)} : {g.Before} → {g.After}{g.Unit}");
        if (p.Parts.Count > 0) lines.Add($"{Lang.T("Pièces")} : {string.Join(", ", p.Parts.Select(PartName))}");
        if (p.Unlocks.Count > 0) lines.Add($"{Lang.T("Débloque")} : {string.Join(",\n   ", p.Unlocks.Select(Lang.T).Chunk(3).Select(c => string.Join(", ", c)))}");
        return string.Join("\n", lines);
    }

    /// <summary>A level's figures on one line, for the selection panel.</summary>
    internal static string GainsLine(LevelPreview p) =>
        string.Join(", ", p.Gains.Select(g => $"{Lang.T(g.Label)} {g.Before} → {g.After}{g.Unit}").Concat(p.Parts.Select(PartName)));

    static string PartName((string Name, int Count) part) => part.Count > 1 ? $"{Lang.T(part.Name)} ×{part.Count}" : Lang.T(part.Name);

    LabelButton BuildTile(string name, Texture2D? icon) => BuildTile(name, new TextureRect
    {
        Texture = icon,
        StretchMode = TextureRect.StretchModeEnum.KeepCentered,
        TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
    });

    LabelButton BuildTile(string name, Control picture)
    {
        var b = new LabelButton(true, 2, 1) { MinSize = new Vector2(TileWidth, TileHeight) };
        b.Add(name, Palette.Text, 13);
        b.Add("", Palette.Accent, 12).HorizontalAlignment = HorizontalAlignment.Center;
        b.SetTop(picture);
        Follow(b);
        return b;
    }

    LabelButton TierButton()
    {
        var b = new LabelButton(true, 2, 1) { MinSize = new Vector2(TierWidth, TileHeight) };
        b.Add("", Palette.Text, 12).HorizontalAlignment = HorizontalAlignment.Center;
        b.Add("", Palette.Accent, 12).HorizontalAlignment = HorizontalAlignment.Center;
        return b;
    }

    void Follow(LabelButton b)
    {
        b.MouseEntered += () => { pointed = b; RefreshPointed(); };
        b.MouseExited += () => { if (pointed == b) pointed = null; RefreshPointed(); };
    }

    void RefreshPointed()
    {
        if (pointedLine is null) return;
        var text = "";
        if (pointed is { } b && b.IsVisibleInTree() && shown.TryGetValue(b, out var s))
            text = $"{Lang.T(b.Line(0).Text)} · {Lang.T(s.Ok || b.Poor ? s.Detail : HudKit.ShortReason(s.Reason))}";
        if (pointedLine.Text != text) pointedLine.Text = text;
    }

    /// <summary>A production button: what it makes, pictured, then the name, and under it the price or why it cannot be built.</summary>
    static LabelButton BuildButton(string name, Texture2D? icon = null)
    {
        var b = new LabelButton(true, 8, 4)
        {
            MinSize = new Vector2(ColumnWidth, 44),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        b.Add(name, Palette.Text, 14, wrap: true);
        b.Add("", Palette.Accent, 12, wrap: true);
        b.SetIcon(icon);
        return b;
    }

    /// <summary>A tab pressed: the production opens on it, or folds when it was the one open.</summary>
    void PressTab(Tab id)
    {
        buildOpen = !(buildOpen && tab == id);
        stationOpened &= buildOpen;
        tab = id;
        ShowTab();
    }

    /// <summary>--panel=ships|buildings|research, checking a screen: the production open on that tab.</summary>
    public void DevPanel(string what)
    {
        if (buildPanel is null) return;
        Tab? id = what switch { "ships" => Tab.Ships, "buildings" => Tab.Buildings, "research" => Tab.Research, _ => null };
        if (id is { } open) PressTab(open);
    }

    /// <summary>The production key: opens on the last tab, or folds.</summary>
    public void ToggleProduction()
    {
        if (buildPanel is null) return;
        buildOpen = !buildOpen;
        stationOpened = false;
        ShowTab();
    }

    void ShowTab()
    {
        if (buildPanel is null) return;
        foreach (var (key, t) in tabs)
        {
            PaintTab(key);
            t.Body.Visible = key == tab && buildOpen;
        }
        foreach (var s in buildScrolls) s.Visible = buildOpen;
        buildPanel.AddThemeStyleboxOverride("panel", buildOpen ? UiTheme.Cut(UiTheme.Ink, UiTheme.Steel, UiTheme.PlateCut, 8, 8) : new StyleBoxEmpty());
        buildPanel.MouseFilter = buildOpen ? Control.MouseFilterEnum.Stop : Control.MouseFilterEnum.Ignore;
        buildPanel.CustomMinimumSize = new Vector2(buildOpen ? BuildWidth : 0, 0);
        pointedLine!.Visible = buildOpen;
        hireCheck!.Visible = buildOpen && tab == Tab.Ships;
        timer = 0;
    }

    void SetQueued(Tab id, int n, double progress)
    {
        var next = tabs[id] with { Queued = n, Done = (int)(60 * Math.Clamp(progress, 0, 1)) };
        if (next == tabs[id]) return;
        tabs[id] = next;
        PaintTab(id);
    }

    void PaintTab(Tab id)
    {
        var t = tabs[id];
        t.Button.Set(new HudTile.Look("", t.Queued > 0 ? t.Queued.ToString() : "", 0, 0, 0, buildOpen && id == tab, Done: t.Done));
    }

    void BuildSandbox(bool open)
    {
        var p = Plate(12, 12);
        p.AnchorLeft = p.AnchorRight = 1;
        p.OffsetLeft = -268;
        p.OffsetRight = -8;
        p.OffsetTop = 52;
        p.GrowHorizontal = Control.GrowDirection.Begin;
        p.Visible = open;
        sandboxPanel = p;
        root.AddChild(p);
        var box = Column(8);
        p.AddChild(box);
        box.AddChild(Text("Bac à sable", bold: true));

        VBoxContainer Field(string label)
        {
            var c = Column(4);
            c.AddChild(Text(label, Palette.Muted));
            box.AddChild(c);
            return c;
        }
        var faction = new OptionButton { FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(0, 40) };
        // The neutral Errants can be spawned too, to set up a raid by hand.
        foreach (var id in Factions.All.Append(Faction.Errant))
        {
            faction.AddItem(Factions.Defs[id].Name);
            faction.SetItemMetadata(faction.ItemCount - 1, (int)id);
            if (scene.Opts.Slots.Count > 1 && id == scene.Opts.Slots[1].Race) faction.Select(faction.ItemCount - 1);
        }
        Field("Faction").AddChild(faction);
        faction.ItemSelected += async _ =>
        {
            var race = PickSpawn().Faction;
            spawnButton!.Text = Assets.Ready(race) ? "Placer au clic" : "Placer au clic (préparation…)";
            await Assets.Need([race]);
            if (IsInstanceValid(this) && IsInstanceValid(spawnButton) && Assets.Ready(PickSpawn().Faction)) spawnButton.Text = "Placer au clic";
        };
        var what = new OptionButton { FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(0, 40) };
        void Item(string name, string value)
        {
            what.AddItem(name);
            what.SetItemMetadata(what.ItemCount - 1, value);
            if (value == "frigate") what.Select(what.ItemCount - 1);
        }
        what.AddSeparator("Vaisseaux");
        foreach (var c in Ships.Warships) Item(Ships.Defs[c].Name, Ids.Of(c));
        what.AddSeparator("Structures");
        foreach (var t in Buildables.All) Item(Buildables.Defs[t].Name, Ids.Of(t));
        Item(Station.Name, "station");
        what.AddSeparator("Héros");
        Item("Amiral", "admiral");
        Item("As", "ace");
        Item("Ingénieur", "engineer");
        Field("Élément").AddChild(what);
        spawnFaction = faction;
        spawnWhat = what;

        spawnButton = box.Add(Button("Placer au clic", () =>
        {
            var on = scene.Controls.Mode is SpawnMode;
            scene.Controls.SetMode(on ? new SelectMode() : PickSpawn());
        }));
        void Resync(long _)
        {
            if (scene.Controls.Mode is SpawnMode) scene.Controls.SetMode(PickSpawn());
        }
        faction.ItemSelected += Resync;
        what.ItemSelected += Resync;

        box.AddChild(Check("Brouillard de guerre", World.Fog, on => scene.Sink.Send(new Command.SetFog(on))));
        box.AddChild(Check("IA ennemie active", !open, on =>
        {
            foreach (var s in scene.Opts.Slots)
            {
                if (s.Side != Player) scene.Sink.Send(new Command.SetAI(s.Side, on ? s.AI ?? scene.Opts.Difficulty : null));
            }
        }));
        box.AddChild(Button("+5 000 crédits", () => scene.Sink.Send(new Command.GrantCredits(5000))));
        box.AddChild(Button("Détruire la sélection", () => scene.Sink.Send(new Command.Destroy([.. scene.Selected]))));
    }

    SpawnMode PickSpawn() =>
        new((Faction)spawnFaction!.GetItemMetadata(spawnFaction.Selected).AsInt32(), spawnWhat!.GetItemMetadata(spawnWhat.Selected).AsString());

    /// <summary>Where the toasts start, under the top bar, on the left: the middle is the battle's.</summary>
    const float ToastTop = 42;

    /// <summary>Toasts on the left, the piloting banner centered, the tooltip by the pointer: above the panels.</summary>
    void BuildOverlays()
    {
        toasts.Box.Position = new Vector2(8, ToastTop);
        root.AddChild(toasts.Box);

        var bannerArea = Column(0);
        bannerArea.SetAnchorsPreset(Control.LayoutPreset.TopWide);
        bannerArea.OffsetTop = ModeTop;
        root.AddChild(bannerArea);
        pauseBanner = Ignore(Plate(16, 6));
        pauseBanner.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        pauseBanner.Visible = false;
        pauseText = Text(PauseLine(), Palette.Accent, bold: true);
        pauseBanner.AddChild(pauseText);
        bannerArea.AddChild(pauseBanner);
        pilotBanner = Plate(12, 8, Palette.Accent);
        pilotBanner.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        pilotBanner.Visible = false;
        pilotText = new RichTextLabel { BbcodeEnabled = true, FitContent = true, ScrollActive = false, AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = Control.MouseFilterEnum.Ignore };
        pilotText.AddThemeFontOverride("bold_font", Bold);
        pilotBanner.AddChild(pilotText);
        bannerArea.AddChild(pilotBanner);

        tip = Ignore(Plate(10, 8));
        tip.Visible = false;
        tipLines = Column(0);
        tip.AddChild(tipLines);
        root.AddChild(tip);
    }

    /// <summary>The line of the banner under the top bar while the battle stands still, as the galaxy's.</summary>
    string PauseLine() => scene.PausedBy is { } who ? $"En pause ({who}) : {Bindings.Label(Bindings.Pause)} lance le temps" : $"En pause : {Bindings.Label(Bindings.Pause)} lance le temps";

    /// <summary>Shows the outcome of a command when it was refused.</summary>
    void Report(Result r)
    {
        if (!r.Ok) Toast(r.Reason);
    }

    public void Toast(string text)
    {
        if (root is not null) toasts.Add(text);
    }

    /// <summary>An attack or a loss, with a button to go and see.</summary>
    public void Alert(string text, Action see)
    {
        if (root is not null) toasts.Add(text, see);
    }

    /// <summary>Reflects speed, pause, sandbox and mode states in the buttons.</summary>
    public void RefreshModes()
    {
        if (root is null) return;
        var c = scene.Controls;
        var piloted = World.Entities.Get(c?.PilotId);
        pilotBanner.Visible = piloted is not null;
        if (piloted is not null)
        {
            pilotText.Text = $"[b]Pilotage : {Names.EntityName(piloted)}[/b] " +
                $"[color=#949eb0]{Bindings.Movement()} ou flèches : piloter. Clic gauche maintenu : tirer sur la cible marquée. {Bindings.Label(Bindings.Pilot)} ou Échap : rendre la main.[/color]";
        }
        pauseButton.Set(new HudTile.Look("", "", 0, 0, 0, scene.Paused));
        if (speedButton is not null)
        {
            speedButton.Text = $"×{N(scene.Speed)}";
            Outline(speedButton, scene.Speed != 1 ? Palette.Accent : null);
        }
        var mode = c?.Mode;
        if (spawnButton is not null) Outline(spawnButton, mode is SpawnMode ? Palette.Accent : null);
        foreach (var (type, b) in structureButtons)
        {
            b.Marked = mode is PlaceMode m && m.Type == type;
            Outline(b, b.Marked ? Palette.Accent : null, false);
            b.Paint();
        }
    }

    public void Tick(double delta)
    {
        if (root is null) return;
        PlaceTip();
        toasts.Tick();
        FoldObjective();
        PointSelection();
        var paused = scene.Paused && !menuPaused && modal is null;
        pauseBanner.Visible = paused;
        if (paused && pauseText.Text != PauseLine()) pauseText.Text = PauseLine();
        Layout();
        TickModes(delta);
        timer -= delta;
        // A new selection shows at once, not at the next refresh.
        var sel = scene.Selected;
        var sig = (sel.Count, sel.Count > 0 ? sel.First() : 0);
        if (sig != selectionSig)
        {
            selectionSig = sig;
            timer = 0;
            FollowStation();
        }
        if (timer > 0) return;
        timer = RefreshMs;
        Refresh();
    }

    /// <summary>What CSS does by itself: scrolled areas as tall as their content up to a share of the screen, build buttons in as many columns as fit.</summary>
    void Layout()
    {
        var h = Screen.Y;
        // The tutorial's card holds the top left corner: the toasts come under it.
        var top = scene.TutorialBottom is float card ? card + 8 : ToastTop;
        if (toasts.Box.Position.Y != top) toasts.Box.Position = new Vector2(8, top);
        // The selection opens upwards over the reserve: as tall as what it shows, 56 % of the screen at most (a veteran's
        // rank with an ability, the stances and the orders, in 1280 × 800), and never up into the tutorial's card. Under
        // the scrolled area: the groups, the plate's margins (10 each), the reserve and the column's gap (6).
        var under = (extras.Visible ? extras.GetCombinedMinimumSize().Y + 6 : 0) + (detail.Visible ? detail.GetCombinedMinimumSize().Y + 6 : 0) + (commands.Visible ? commands.GetCombinedMinimumSize().Y + 6 : 0) + (groupbar.Visible ? groupbar.Size.Y + 6 : 0) + 20 + (reservePanel.Visible ? reservePanel.Size.Y + 6 : 0) + 8;
        var ceiling = top;
        if (objective is { Visible: true } goal && goal.GetGlobalRect() is var box && box.Position.X < selectionPanel.GetGlobalRect().End.X) ceiling = Math.Max(ceiling, box.End.Y + 8);
        Fit(selectionScroll, Math.Min(h * 0.56, h - under - ceiling));
        foreach (var s in buildScrolls) Fit(s, Math.Max(104, h * 0.4 - (tabs[tab].Queued > 0 ? 112 : 64)));
        foreach (var (g, column) in grids)
        {
            var width = g.GetParentControl().Size.X;
            var cols = Math.Max(1, (int)((width + ColumnGap) / (column + ColumnGap)));
            if (g.Columns != cols) g.Columns = cols;
        }
        var banner = Math.Min(720, Screen.X - 32) - 24;
        if (pilotText.CustomMinimumSize.X != banner) pilotText.CustomMinimumSize = new Vector2(banner, 0);
        if (modalScroll is not null) Fit(modalScroll, h - 32 - 50 - (modalActions is null ? 0 : modalActions.GetCombinedMinimumSize().Y + 16));
    }

    /// <summary>The tooltip follows the pointer every frame; its text changes with the refresh.</summary>
    void PlaceTip()
    {
        if (!tip.Visible) return;
        var p = GetViewport().GetMousePosition();
        var size = tip.GetCombinedMinimumSize();
        if (tip.Size != size) tip.Size = size;
        tip.Position = new Vector2(Math.Min(p.X + 16, Screen.X - size.X - 8), Math.Max(8, p.Y - size.Y - 12));
    }

    /// <summary>What is under the pointer on the battlefield: name, hull, shields, what it is doing.</summary>
    void RefreshTip()
    {
        var c = scene.Controls;
        var e = c.PointerOver && c.Box is null && c.PilotId is null ? c.Hovered() : null;
        if (e is null || !scene.CanSee(e))
        {
            // Over the terrain, what it does (Hud.Terrain.cs).
            var patch = c.PointerOver && c.Box is null && c.PilotId is null && World.Terrain.Count > 0 ? Terrains.At(World, c.Hover.X, c.Hover.Y) : null;
            if (patch is not null) Sync(tipLines, TerrainTip(patch));
            tip.Visible = patch is not null;
            return;
        }
        const int size = 14;
        var lines = new List<Part>
        {
            SpansPart(size, (Names.EntityName(e), Palette.Text, true), (Factions.Defs[e.Race].Name + (Relation(e) is { Length: > 0 } r ? $", {r}" : ""), Palette.Muted, false)),
            TextPart($"Coque {N(Math.Ceiling(e.Hull))} / {N(Js.Round(e.MaxHull))}" + (e.MaxShield > 0 ? $", bouclier {N(Math.Ceiling(e.Shield))} / {N(Js.Round(e.MaxShield))}" : ""), size: size, wrap: false),
        };
        if (e.Build < 1) lines.Add(TextPart($"En construction : {Percent(e.Build)}", size: size, wrap: false));
        if (e.Rank > 0) lines.Add(RankTip(e.Rank, size));
        if (e.Doctrine != EliteDoctrine.None) lines.Add(TextPart(DoctrineLine(e.Doctrine), Palette.Muted, size, wrap: false));
        foreach (var a in e.Abilities)
        {
            var state = a.Active > 0 ? "active" : a.Cooldown > 0 ? $"recharge {N(Math.Ceiling(a.Cooldown))} s" : "prête";
            lines.Add(TextPart($"{Abilities.Defs[a.Id].Name} : {state}", size: size, wrap: false));
        }
        if (e.Side == Player && e.Kind == EntityKind.Ship)
        {
            var doing = Doing(e);
            lines.Add(TextPart($"{doing}, posture : {Selection.StanceName(e.Stance)}", Palette.Muted, size, wrap: false));
        }
        Sync(tipLines, lines);
        tip.Visible = true;
    }

    static string OrderName(OrderType t) => t switch
    {
        OrderType.Move => "En route",
        OrderType.AttackMove => "Attaque-mouvement",
        OrderType.Patrol => "En patrouille",
        OrderType.Guard => "En escorte",
        OrderType.Bombard => "Bombardement",
        _ => "Attaque",
    };

    /// <summary>A veteran's rank, as the selection panel and the tooltip name it; the campaign's panels too.</summary>
    public static string RankName(int rank) => rank switch
    {
        <= 0 => "Recrue",
        1 => "Vétéran · rang 1",
        2 => "Vétéran · rang 2",
        _ => "Élite · rang 3",
    };

    /// <summary>A step of the experience bar: "Rang 1", "Rang 2", "Élite".</summary>
    static string StepName(int rank) => rank >= Veterans.MaxRank ? "Élite" : $"Rang {rank}";

    /// <summary>What rank `rank` adds (Veterans.cs), in whole percents: damage, hull, shields and repair.</summary>
    static (double Damage, double Hull, double Regen) Gains(int rank) =>
        (Js.Round(Veterans.DamagePerRank * rank * 100), Js.Round(Veterans.HullPerRank * rank * 100), Js.Round(Veterans.RegenPerRank * rank * 100));

    /// <summary>A rank's gains on one line, for the promotion's news: "dégâts +10 %, coque +10 %, boucliers et réparation +20 %".</summary>
    public static string GainsLine(int rank)
    {
        var (damage, hull, regen) = Gains(rank);
        return $"dégâts +{N(damage)} %, coque +{N(hull)} %, boucliers et réparation +{N(regen)} %";
    }

    /// <summary>The rank as a line with its insignia before it, for the tooltip.</summary>
    static Part RankTip(int rank, int size) => new($"rank:{size}", () =>
    {
        var row = Row(6);
        row.AddChild(new InsigniaIcon(0, size + 2));
        row.AddChild(Text("", Palette.Accent, size));
        return row;
    }, n =>
    {
        n.GetChild<InsigniaIcon>(0).Rank = rank;
        n.GetChild<Label>(1).Text = RankName(rank);
    });

    /// <summary>The idle ships and the last alert over the radar, the control groups in the selection's plate: one click away.</summary>
    void RefreshQuickbar()
    {
        var c = scene.Controls;
        var groups = new List<Part>();
        foreach (var (n, count) in c.GroupSizes())
        {
            groups.Add(QuickButton($"group:{n}", n.ToString(), count.ToString(), $"Groupe {n} (touche {n}, deux fois : centrer)", false, () => c.RecallGroup(n)));
        }
        Sync(groupbar, groups);
        groupbar.Visible = groups.Count > 0;
        var calls = new List<Part>();
        var idle = c.IdleShips().Count;
        if (idle > 0) calls.Add(QuickButton("idle", "Inactifs", idle.ToString(), $"Vaisseaux inactifs ({Bindings.Label(Bindings.Idle)} : le suivant, Maj + {Bindings.Label(Bindings.Idle)} : tous)", false, () => c.SelectIdle(Input.IsKeyPressed(Key.Shift))));
        if (scene.Alerts.Count > 0) calls.Add(QuickButton("alert", "Alerte", null, $"Aller à la dernière alerte ({Bindings.Label(Bindings.LastAlert)})", false, scene.JumpToAlert));
        Sync(quickbar, calls);
        quickbar.Visible = calls.Count > 0;
    }

    /// <summary>
    /// The reserve, one button per kind of ship (a hero apart), with how many wait: pressed, the
    /// ship is picked up, to be let go over the battlefield or placed with a click there. A ship
    /// come into the reserve is announced. In a campaign battle, the fleet points on the field
    /// against the cap; a ship there is no room for is greyed until some frees up.
    /// </summary>
    void RefreshReserve(FactionState f)
    {
        // Every ship comes to the reserve: the first is announced, then the large hulls and the heroes.
        if (f.Reserve.Count > reserveSeen && (!reserveTold || f.Reserve[^1].Hero is not null || Ships.Defs[f.Reserve[^1].Cls].Size == SizeClass.Large))
        {
            Toast($"{ReserveName(f.Reserve[^1])} en réserve : glisse-le sur la carte");
            reserveTold = true;
        }
        reserveSeen = f.Reserve.Count;
        reservePanel.Visible = f.Reserve.Count > 0;
        if (f.Reserve.Count == 0) return;
        var c = scene.Controls;
        var armed = c.Mode is DeployMode dm ? dm.Ship : (ReserveShip?)null;
        // Counted in one pass: a reserve holds few kinds.
        reserveKinds.Clear();
        foreach (var s in f.Reserve)
        {
            var i = 0;
            while (i < reserveKinds.Count && reserveKinds[i].Ship != s) i++;
            if (i == reserveKinds.Count) reserveKinds.Add((s, 1));
            else reserveKinds[i] = (s, reserveKinds[i].Count + 1);
        }
        var parts = new List<Part>(reserveKinds.Count);
        foreach (var (ship, count) in reserveKinds)
        {
            var name = ReserveName(ship);
            var held = armed == ship;
            parts.Add(new Part($"reserve:{ship.Cls}:{ship.Hero}", () =>
            {
                var b = new HudTile(Assets.ShipIcon(Race, ship.Cls), () => { }).Sized(TileWidth, HudTile.Side);
                // A campaign fleet's veterans: the insignia of the next to come, on the corner of the ship's picture.
                b.AddChild(new InsigniaIcon(0, 14) { Position = new Vector2(2, 1), Size = new Vector2(14, 14) });
                b.ButtonDown += () => c.ArmDeploy(ship);
                // Right click: all of this kind to the rally point.
                b.GuiInput += ev =>
                {
                    if (ev is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }) return;
                    b.AcceptEvent();
                    CallAllToRally(ship);
                };
                return b;
            }, n =>
            {
                var b = (HudTile)n;
                b.Set(new HudTile.Look("", $"×{count}", 0, 0, 0, held));
                var tip = $"{name} : glisse-le sur la carte, ou clique ici puis sur la carte (Maj : plusieurs) ; clic droit : tous au point de ralliement. Il arrive par l'hyperespace près de tes forces, jamais près d'un bâtiment ennemi.";
                // A skirmish's reserve has no veterans: nothing to count, ten times a second.
                var ranked = ship.Hero is null && f.ReserveRanks.Count > 0;
                var veterans = ranked ? ReserveVeterans(f, ship.Cls, count) : null;
                tip = veterans is { Count: > 0 } ? $"{tip}\nVétérans, les meilleurs d'abord : {string.Join(", ", veterans)}." : tip;
                if (b.TooltipText != tip) b.TooltipText = tip;
                n.GetChild<InsigniaIcon>(n.GetChildCount() - 1).Rank = ranked ? f.ReserveRanks.RankOf(ship.Cls, Jumping(ship.Cls)) : 0;
            }));
        }
        Sync(reserveRow, parts);
        var wide = Math.Min(parts.Count * (TileWidth + 4) - 4, SideWidth);
        if (reserveRow.CustomMinimumSize.X != wide) reserveRow.CustomMinimumSize = new Vector2(wide, 0);
    }

    static string ReserveName(ReserveShip s) => s.Hero is HeroId h ? Heroes.Defs[h].Name : Ships.Defs[s.Cls].Name;

    /// <summary>The player's ships of a class on their way out of hyperspace: they take the best ranks of the reserve's (Reserves.Update).</summary>
    int Jumping(ShipClass cls) => World.Jumps.Count(j => j.Side == Player && j.Cls == cls && j.Hero is null);

    /// <summary>
    /// The veterans among the `count` ships of a class waiting in the reserve, best first ("élite ×1",
    /// "rang 2 ×3"): a campaign fleet's (FactionState.ReserveRanks), less those taken by the jumps under way.
    /// </summary>
    List<string> ReserveVeterans(FactionState f, ShipClass cls, int count)
    {
        var list = new List<string>();
        var skip = Jumping(cls);
        for (var rank = Veterans.MaxRank; rank >= 1 && count > 0; rank--)
        {
            var n = f.ReserveRanks.Of(cls, rank);
            var gone = Math.Min(skip, n);
            (n, skip) = (Math.Min(n - gone, count), skip - gone);
            if (n <= 0) continue;
            list.Add(rank == Veterans.MaxRank ? $"élite ×{n}" : $"rang {rank} ×{n}");
            count -= n;
        }
        return list;
    }

    /// <summary>
    /// Calls every ship of this kind in round the rally point, a squadron at a time, each on a spot
    /// of its own: over the network the host has not taken the first ones yet when the next go.
    /// </summary>
    void CallAllToRally(ReserveShip ship)
    {
        if (!World.Factions.TryGetValue(Player, out var f)) return;
        var def = Ships.Defs[ship.Cls];
        var squad = ship.Hero is null ? def.Squad ?? 1 : 1;
        var calls = (f.Reserve.Count(s => s == ship) + squad - 1) / squad;
        // Room for the hull, or for a squadron side by side.
        var gap = Math.Max(def.Beam > 0 ? def.Radius : def.Radius * 2, squad * Reserves.SquadGap) + 40;
        var taken = new List<(double X, double Y)>();
        string? why = null;
        foreach (var (x, y) in Reserves.Around(f.RallyX, f.RallyY, gap))
        {
            if (taken.Count == calls) break;
            if (taken.Exists(t => Math.Abs(t.X - x) < gap * 0.9 && Math.Abs(t.Y - y) < gap * 0.9)) continue;
            var r = Reserves.CanDeploy(World, Player, ship, x, y);
            if (!r.Ok)
            {
                why ??= r.Reason;
                continue;
            }
            if (scene.Sink.Send(new Command.Deploy(ship.Cls, ship.Hero, x, y)).Ok) taken.Add((x, y));
        }
        if (taken.Count == 0) Toast(why ?? "Aucun point libre au ralliement");
        else scene.Marker(f.RallyX, f.RallyY, Palette.Hex(0x9fd4ff));
    }

    static Part QuickButton(string key, string label, string? count, string tip, bool disabled, Action act) => new(key, () =>
    {
        var b = new LabelButton(false, 8, 0) { MinSize = new Vector2(0, 26), TooltipText = tip };
        b.Add(label, Palette.Text, 14);
        if (count is not null) b.Add("", Palette.Muted, 12);
        b.Pressed += act;
        return b;
    }, n =>
    {
        var b = (LabelButton)n;
        if (count is not null) b.Line(1).Text = count;
        b.Disabled = disabled;
        b.Paint();
    });

    void Refresh()
    {
        if (!World.Factions.TryGetValue(Player, out var f)) return;
        // The setting may change here or in the options dialog.
        if (f.AutoAbilities != Settings.Current.AutoAbilities) scene.Sink.Send(new Command.SetAutoAbilities(Settings.Current.AutoAbilities));
        var manual = Settings.Current.ManualAbilities & Abilities.AllMask;
        if (f.ManualAbilities != manual) scene.Sink.Send(new Command.SetManualAbilities(manual));
        var station = Worlds.StationOf(World, Player);
        RefreshTip();
        RefreshQuickbar();
        RefreshReserve(f);
        if (campaign is not null)
        {
            RefreshSelection();
            minimap.QueueRedraw();
            return;
        }
        creditsValue!.Text = N(Math.Floor(f.Credits));
        // The simulation's own rate: the mining research counted, nothing where the mode has no economy (attrition).
        income!.Text = $"+{N(Structures.IncomeRate(World, Player))}/s";
        // The station's level is on its upgrade button: the bar only tells of a lost station or a Star Lance's charge.
        var lance = LanceStatus();
        level.Text = station is null ? "Station détruite" : lance;
        level.Visible = level.Text != "";

        RefreshProduction(f, station);
        RefreshSelection();
        minimap.QueueRedraw();
    }

    /// <summary>What each production button shows: a refresh that would change nothing leaves it alone, ten times a second.</summary>
    readonly Dictionary<LabelButton, (bool Ok, string Reason, string Detail, string? Before, string? After)> shown = [];
    /// <summary>
    /// The lines of the buttons, by what they describe, made once rather than at every refresh.
    /// Kind: 0 a ship's price (Extra: in a loop), 1 a structure's, 2 a tech level's (Extra: the
    /// level), 3 a tech's name (Extra: level and queued), 4 a hero's price, 6 a mercenary's price.
    /// </summary>
    readonly Dictionary<(int Kind, int Id, int Extra), string> details = [];

    /// <summary>A button's state and tooltip, `before` and `after` the detail or the reason.</summary>
    void SetButton(LabelButton b, Result r, string detail, string? before = null, string? after = null)
    {
        var state = (r.Ok, r.Reason, detail, before, after);
        if (shown.TryGetValue(b, out var was) && was == state) return;
        shown[b] = state;
        b.Disabled = !r.Ok;
        var price = b.PriceLine(r, detail);
        b.Line(1).Text = b.Compact ? Short(detail) : price;
        if (pointed == b) RefreshPointed();
        var line = r.Ok ? detail : r.Reason;
        b.TooltipText = string.Concat(before, Lang.T(line), after);
        b.Paint();
    }

    static string Short(string detail) => detail.IndexOf(" cr") is > 0 and var i ? detail[..i] : detail == "Terminé" ? "max" : detail;

    readonly Dictionary<(ShipClass, string), string> shipTips = [];

    /// <summary>What a ship button's tooltip says after its price: its weapons, then how to order it.</summary>
    string ShipTip(ShipClass cls)
    {
        if (!shipTips.TryGetValue((cls, Lang.Current), out var s))
            shipTips[(cls, Lang.Current)] = s = $"\n{Lang.T("Armes")} : {string.Join(", ", Names.Armament(cls).Split(", ").Select(Lang.T))}\n{Lang.T("Maj + clic : 5 d'un coup. Clic droit : production en boucle.")}";
        return s;
    }

    /// <summary>A building's figures at its first level, a line each, for its button's tooltip. Each word is translated before they are joined.</summary>
    public static string BuildingFigures(BuildableDef def, Faction race)
    {
        var lines = new List<string> { $"{Lang.T("Coque")} : {N(def.Hull)}" };
        if (def.Shield > 0) lines.Add($"{Lang.T("Bouclier")} : {N(def.Shield)}");
        if (def.Income > 0) lines.Add($"{Lang.T("Revenu")} : +{N(def.Income)} cr/s");
        if (def.Weapons.Count > 0) lines.Add($"{Lang.T("Portée")} : {N(Js.Round(Weapons.MaxRange(def.Weapons) * Factions.Trait(race).Range))}");
        if (def.Repair is { } repair) lines.Add($"{Lang.T("Réparation")} : {N(repair.Rate)} /s, {Lang.T("Portée")} {N(repair.Range)}");
        if (def.Zone is double zone) lines.Add($"{Lang.T("Zone")} : {N(zone)}");
        if (def.Id == BuildableType.Relay) lines.Add($"{Lang.T("Zone")} : {N(Buildables.RelayRadius)}, {Lang.T("Recharge des capacités")} +{N(Js.Round((Buildables.RelayPace - 1) * 100))} %");
        return "\n" + string.Join("\n", lines);
    }

    /// <summary>The player's buildings of a kind that stand, the lowest level first: the order they are upgraded in.</summary>
    List<Entity> OwnKind(BuildableType type) =>
        World.Entities.Where(e => e.Side == Player && e.Kind == EntityKind.Structure && e.Build >= 1 && e.Type == Ids.Of(type)).OrderBy(e => e.Level).ToList();

    /// <summary>The next level of one building of a kind, the first that can take it, or of all the credits pay for.</summary>
    void UpgradeKind(BuildableType type, bool all)
    {
        var own = OwnKind(type);
        if (all) Report(scene.Sink.Send(new Command.UpgradeStructures([.. own.Select(e => e.Id)])));
        else if (own.Find(e => Structures.CanUpgradeStructure(World, Player, e.Id).Ok) is { } next) Report(scene.Sink.Send(new Command.UpgradeStructure(next.Id)));
    }

    /// <summary>Selects the player's buildings of a kind and brings the view to one: another at each press.</summary>
    void ShowKind(BuildableType type)
    {
        var own = OwnKind(type).OrderBy(e => e.Id).ToList();
        if (own.Count == 0) return;
        var at = own.Find(e => e.Id > shownKind) ?? own[0];
        shownKind = at.Id;
        scene.Selected.Clear();
        foreach (var e in own) scene.Selected.Add(e.Id);
        scene.CenterOn(at.X, at.Y);
    }

    /// <summary>The building ShowKind last went to.</summary>
    int shownKind;

    /// <summary>
    /// How many of a kind stand, by its name, and beside it the next level of the first of them that
    /// can take it, with what it brings; nothing once they are all at their last.
    /// </summary>
    void RefreshTier(BuildableType type)
    {
        var own = OwnKind(type);
        structureButtons[type].SetBadge(own.Count > 0 ? $"×{own.Count}" : "");
        if (!tierButtons.TryGetValue(type, out var b)) return;
        var checks = own.Where(e => e.Level <= Buildables.Defs[type].Tiers!.Count).Select(e => (E: e, R: Structures.CanUpgradeStructure(World, Player, e.Id))).ToList();
        var pick = checks.OrderBy(c => c.R.Ok ? 0 : 1).FirstOrDefault(c => c.R.Ok || c.R.Reason == "Crédits insuffisants");
        var open = pick.E is not null;
        if (b.Visible != open) b.Visible = open;
        if (!open) return;
        var preview = LevelPreviews.Tier(World, pick.E!)!;
        var level = $"Niv. {preview.Level}";
        if (b.Line(0).Text != level) b.Line(0).Text = level;
        var help = Lang.T("Maj + clic : tous ceux que tes crédits permettent. Clic droit : les montrer sur la carte.");
        SetButton(b, pick.R, N(preview.Cost));
        var tip = $"{(pick.R.Ok ? "" : Lang.T(pick.R.Reason) + "\n")}{PreviewText(Lang.T($"Niveau {preview.Level}"), preview)}\n{help}";
        if (b.TooltipText != tip) b.TooltipText = tip;
    }

    string Detail(int kind, int id, int extra, double cost, double time, string suffix = "")
    {
        if (!details.TryGetValue((kind, id, extra), out var s)) details[(kind, id, extra)] = s = $"{N(cost)} cr, {N(time)} s{suffix}";
        return s;
    }

    /// <summary>Why a structure is out of reach, by the station level it needs.</summary>
    static readonly string[] Locked = [.. Enumerable.Range(0, 6).Select(l => $"Station niveau {l} requise")];

    /// <summary>Shown only once the station is up to it: locked choices stay out of the way.</summary>
    static void Unlocked(Control b, int level, int needed)
    {
        if (b.Visible != level >= needed) b.Visible = level >= needed;
    }

    void RefreshProduction(FactionState f, Entity? station)
    {
        if (buildPanel is null) return;
        var w = World;
        // Without a station (an invasion force), what a level 1 station would allow.
        var level = station?.Level ?? 1;
        hireCheck!.Set(new HudTile.Look("", "", 0, 0, 0, hiring));
        if (buildOpen && tab == Tab.Ships) foreach (var (cls, b) in shipButtons)
        {
            Unlocked(b, hiring || Ships.Builds(f.Race, cls) ? level : -1, Ships.Defs[cls].MinStationLevel);
            if (hiring)
            {
                var hire = Structures.HireCost(w, Player, cls);
                b.SetColor(1, Palette.Accent);
                if (!details.TryGetValue((6, (int)cls, (int)hire), out var line)) details[(6, (int)cls, (int)hire)] = line = $"{N(hire)} cr, tout de suite";
                SetButton(b, Structures.CanHireShip(w, Player, cls), line,
                    after: "\n" + Lang.T("Mercenaire : livré en réserve à l'instant."));
                Outline(b, null, false);
                continue;
            }
            var loop = f.Repeat.Contains(cls);
            b.SetColor(1, loop ? Palette.Ok : Palette.Accent);
            // The price as the side pays it (an arsenal's large hulls less): part of the line's key.
            var price = Structures.ShipCost(w, Player, cls);
            SetButton(b, Structures.CanBuildShip(w, Player, cls), Detail(0, (int)cls, (loop ? 1 : 0) + 2 * (int)price, price, Ships.Defs[cls].BuildTime, loop ? ", en boucle" : ""),
                after: ShipTip(cls));
            Outline(b, loop ? Palette.Ok : null, false);
        }
        if (buildOpen && tab == Tab.Buildings) foreach (var (type, b) in structureButtons)
        {
            var def = Buildables.Defs[type];
            Unlocked(b, level, def.MinStationLevel);
            var pair = b.GetParent<Control>();
            if (pair.Visible != b.Visible) pair.Visible = b.Visible;
            // Without a station (an invasion force), what a level 1 station would allow.
            var cost = Structures.BuildCost(w, Player, type);
            var r = (station?.Level ?? 1) < def.MinStationLevel ? Result.Fail(Locked[def.MinStationLevel])
                : f.Credits < cost ? Result.Fail("Crédits insuffisants")
                : Result.OK;
            SetButton(b, r, Detail(1, (int)type, (int)cost, cost, def.BuildTime), before: Lang.T(Names.BuildingRole(type)) + "\n", after: BuildingFigures(def, f.Race));
            RefreshTier(type);
        }
        var next = station is not null && station.Level < Station.Levels.Count ? Station.Levels[station.Level] : null;
        var up = Structures.CanUpgrade(w, Player);
        // The station it would become, pictured; changed only when its level does.
        var toLevel = next is not null ? station!.Level + 1 : 0;
        if (toLevel != upgradeLevel)
        {
            upgradeLevel = toLevel;
            upgradeButton!.Icon = toLevel > 0 ? Assets.StationIcon(Race, toLevel) : null;
        }
        upgradeButton!.Disabled = !up.Ok;
        upgradeButton.Text = next is not null
            ? $"Station niveau {station!.Level + 1} : {N(next.UpgradeCost)} cr"
            : "Station au niveau maximum";
        var upgradeAbout = up.Ok || next is null ? UpgradeTip(f, station) : $"{Lang.T(up.Reason)}\n{UpgradeTip(f, station)}";
        if (upgradeButton.TooltipText != upgradeAbout) upgradeButton.TooltipText = upgradeAbout;
        var picking = station is not null && station.Level >= StationDoctrines.MinStationLevel && f.Doctrine == StationDoctrine.None;
        if (doctrineRow!.Visible != picking) doctrineRow.Visible = doctrineTitle!.Visible = picking;
        if (picking)
        {
            foreach (var (d, b) in doctrineButtons)
            {
                var def = StationDoctrines.Defs[d];
                SetButton(b, Structures.CanChooseDoctrine(w, Player, d), "définitive", before: $"{Lang.T(def.Effect)}.\n{Lang.T(def.Part)}.\n");
            }
            if (!doctrineTold)
            {
                doctrineTold = true;
                Toast("Station niveau 3 : choisis sa doctrine, dans Bâtiments");
            }
        }
        if (buildOpen && tab == Tab.Research) foreach (var (tech, b) in techButtons)
        {
            // Levels already queued count: the button offers the one after them.
            var def = Techs.Defs[tech];
            var planned = ResearchQueue.PlannedLevel(f, tech);
            var queued = planned - f.Research[tech];
            if (!details.TryGetValue((3, (int)tech, f.Research[tech] * 100 + queued), out var name))
                details[(3, (int)tech, f.Research[tech] * 100 + queued)] = name = $"{def.Name} {f.Research[tech]}/{def.MaxLevel}{(queued > 0 ? $" (+{queued})" : "")}";
            b.Line(0).Text = name;
            b.SetBadge($"{f.Research[tech]}/{def.MaxLevel}");
            var detail = planned < def.MaxLevel ? Detail(2, (int)tech, planned, def.Costs[planned], def.Times[planned]) : "Terminé";
            SetButton(b, Structures.CanResearch(w, Player, tech), detail, before: Lang.T(def.Effect) + "\n");
        }
        if (buildOpen && tab == Tab.Ships) foreach (var (id, b) in heroButtons)
        {
            Unlocked(b, level, Heroes.Defs[id].MinStationLevel);
            SetButton(b, Structures.CanBuildHero(w, Player, id), Detail(4, (int)id.Faction * 16 + (int)id.Role, 0, Heroes.Defs[id].Cost, Heroes.Defs[id].BuildTime));
        }

        RenderList(unitsQueue!, f.Queue.Select((q, i) => new QueueEntry(
            q.Kind == QueueKind.Ship ? Ships.OrderName(q.Cls) : q.Kind == QueueKind.Hero ? Heroes.Defs[q.Hero].Name : "",
            $"index:{i}", i == 0 ? 1 - q.Remaining / q.Total : 0,
            () => scene.Sink.Send(new Command.CancelQueued(i, QueueSide.Units)), i == 0 ? q.Remaining : null,
            Assets.ShipIcon(Race, q.Kind == QueueKind.Hero ? Heroes.Defs[q.Hero].Base : q.Cls))).ToList());
        string WorkName(QueueItem q)
        {
            if (q.Kind != QueueKind.Tier) return "Amélioration de la station";
            var target = w.Entities.Get(q.TargetId);
            return target is not null ? $"{Names.EntityName(target)} niveau {target.Level + 1}" : "Amélioration";
        }
        var sites = w.Entities.Where(e => e.Side == Player && e.Kind == EntityKind.Structure && e.Build < 1).ToList();
        RenderList(buildingsQueue!, [
            // Every building work goes on at once, each with its own progress.
            .. f.BuildQueue.Select((q, i) => new QueueEntry(WorkName(q), $"index:{i}", 1 - q.Remaining / q.Total,
                () => scene.Sink.Send(new Command.CancelQueued(i, QueueSide.Buildings)), q.Remaining)),
            .. sites.Select(e => new QueueEntry(Names.EntityName(e), $"site:{e.Id}", e.Build, () => scene.Sink.Send(new Command.CancelConstruction(e.Id)))),
        ]);
        // Each queued level is named by the level it reaches.
        var reached = f.Research.Clone();
        var jobs = ResearchQueue.Jobs(f).ToList();
        RenderList(researchStatus!, jobs.Select((job, i) => new QueueEntry(
            $"{Techs.Defs[job.Tech].Name} {++reached[job.Tech]}", $"research:{i}", i == 0 ? 1 - job.Remaining / job.Total : 0,
            () => scene.Sink.Send(new Command.CancelResearch(i)), i == 0 ? job.Remaining : null)).ToList());
        SetQueued(Tab.Ships, f.Queue.Count, f.Queue.Count > 0 ? 1 - f.Queue[0].Remaining / f.Queue[0].Total : 0);
        SetQueued(Tab.Buildings, f.BuildQueue.Count + sites.Count, f.BuildQueue.Select(q => 1 - q.Remaining / q.Total).Concat(sites.Select(e => e.Build)).DefaultIfEmpty(0).Max());
        SetQueued(Tab.Research, jobs.Count, jobs.Count > 0 ? 1 - jobs[0].Remaining / jobs[0].Total : 0);
    }

    /// <summary>
    /// Re-renders a queue only when its items change, so that its buttons stay clickable.
    /// Queue buttons cancel on a right click only: a stray left click does not throw away an order.
    /// </summary>
    void RenderList(HFlowContainer target, List<QueueEntry> items)
    {
        var sig = string.Join("|", items.Select(i => i.Key + i.Label));
        if (lists.GetValueOrDefault(target) != sig)
        {
            lists[target] = sig;
            foreach (var c in target.GetChildren())
            {
                target.RemoveChild(c);
                c.QueueFree();
            }
            target.Visible = items.Count > 0;
            if (items.Count > 0)
            {
                foreach (var item in items) target.AddChild(QueueButton(item));
            }
        }
        // The element under way shows how far it is, and how many seconds are left.
        var k = 0;
        foreach (var c in target.GetChildren())
        {
            if (c is not Button b) continue;
            var item = items[k++];
            if (b is HudTile tile)
            {
                tile.Set(new HudTile.Look("", item.Left is double wait ? N(Math.Ceiling(wait)) : "", 0, 0, 0, false, Done: (int)(60 * item.Progress)));
                continue;
            }
            Fill(b.GetChild<ColorRect>(0), item.Progress);
            var text = item.Left is double left ? $"{item.Label} ({N(Math.Ceiling(left))} s)" : item.Label;
            if (b.Text != text) b.Text = text;
        }
    }

    static Button QueueButton(QueueEntry item)
    {
        if (item.Icon is not null)
        {
            var tile = new HudTile(item.Icon, item.Cancel) { ButtonMask = MouseButtonMask.Right, TooltipText = $"{Lang.T(item.Label)}\n{Lang.T("Clic droit : annuler")}" };
            return tile;
        }
        var b = Button(item.Label, null, $"{Lang.T(item.Label)}\n{Lang.T("Clic droit : annuler")}", 28);
        b.AddThemeFontSizeOverride("font_size", 13);
        b.ButtonMask = MouseButtonMask.Right;
        b.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        b.Pressed += item.Cancel;
        b.AddChild(ProgressBar());
        return b;
    }
}
