// The galaxy campaign: planets, lanes and fleets on the move, the clock, saving, and the way
// to and from the battle view. Port of src/scenes/GalaxyScene.ts; the panels are in
// GalaxyHud.cs, the campaign over the network in GalaxyScreen.Net.cs. The namespace is not
// "Galaxy", which would hide the simulation's Galaxy type.
using Godot;
using SandboxShip.Battle;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;
using SandboxShip.Ui;

namespace SandboxShip.Campaign;

public partial class GalaxyScreen : Node
{
    /// <summary>Room kept free for the HUD: top bar and the planet panel on the right.</summary>
    const float Top = 64;
    /// <summary>Wide enough for two columns of production buttons, each a picture and a name beside it.</summary>
    public const float PanelW = 380;
    static readonly Color Neutral = Palette.Hex(0x6b7588);
    static readonly Color LaneColor = Palette.Hex(0x3b4c66);
    static readonly Color BattleColor = Palette.Hex(0xe8705f);
    const double AutosaveMs = 20000;
    /// <summary>Time the galaxy may take per frame, in milliseconds.</summary>
    const double StepBudgetMs = 12;

    /// <summary>
    /// The campaign's saves (SaveSlots): the automatic one and those the player names; "Continuer
    /// la campagne" takes the most recent, "Charger une partie" lists them all.
    /// </summary>
    public static string SaveDir => ProjectSettings.GlobalizePath("user://saves");
    /// <summary>The single save of older versions, moved into SaveDir once (MigrateSaves).</summary>
    static string LegacySavePath => ProjectSettings.GlobalizePath("user://campaign.json");
    /// <summary>Where the host saves a campaign played over the network, apart: what "Reprendre la campagne" hosts again.</summary>
    public static string NetSavePath => Dev.SavePath ?? ProjectSettings.GlobalizePath("user://campaign-net.json");

    public Galaxy Galaxy { get; private set; } = null!;
    public MenuChoice Opts { get; private set; } = null!;
    /// <summary>The local player's side: the save's, or the menu's first seat.</summary>
    public Side Player => Galaxy.Player;
    public GalaxyHud Hud { get; private set; } = null!;
    /// <summary>Where the player's orders go (Sim/Commands.cs): applied at once here, as single player always did.</summary>
    public ICommandSink<GalaxyCommand> Sink { get; private set; } = null!;
    /// <summary>Planet shown in the panel.</summary>
    public int? Selected;
    /// <summary>
    /// Planets selected together, the one shown among them: the player's, or those where a fleet
    /// of theirs waits. Empty when the planet shown is someone else's.
    /// </summary>
    public readonly List<int> Selection = [];
    public double Speed { get; private set; } = 1;
    public bool Paused { get; private set; }

    /// <summary>Pixels the pointer must travel, button held, for a click to become a selection rectangle.</summary>
    const float DragMin = 6;
    /// <summary>From where the left button went down on the map to the pointer, while it is held.</summary>
    Rect2? box;
    int? hover;
    double acc;
    bool ended, knockedOut;
    /// <summary>Milliseconds since the last autosave.</summary>
    double saveTimer;
    bool pointerInside = true;

    Battle.Backdrop sky = null!;
    double drift;
    DrawCanvas under = null!, over = null!, glow = null!;
    readonly List<PlanetGlobe> planets = [];
    readonly List<PlanetRing> rings = [];
    /// <summary>Owner emblem next to each planet.</summary>
    readonly List<Sprite2D> emblems = [];
    /// <summary>Screen scale and offset of the map, and the screen size they were fitted to.</summary>
    double s = 1, ox, oy;
    Vector2 laidOut;

    public static GalaxyScreen Create(MenuChoice opts) => new() { Opts = opts };

    bool prepared;

    public void Prepare()
    {
        if (prepared) return;
        prepared = true;
        if (Opts.Net is { } net) Galaxy = net.Galaxy;
        else Begin(Opts);
    }

    public override void _Ready()
    {
        Prepare();
        var opts = Opts;
        if (opts.Net is { } net)
        {
            // Over the network, the galaxy is the session's: the host's own, or a replica.
            Galaxy = net.Galaxy;
            Sink = net.Sink;
            net.Screen = this;
            NetReady();
        }
        else
        {
            // Alone, the galaxy waits for the player's first orders.
            Paused = !Dev.RunsClock;
            if (Dev.Speed > 0) Speed = Dev.Speed;
        }
        var home = Galaxy.Planets.FindIndex(p => p.Owner == Galaxy.Player);
        Click(home >= 0 ? home : null, false);
        Build();
        if (Dev.Deals && opts.Net is null) DevDeals();
        // Checking the codex over the galaxy (--codex): from the help, as a player opens it.
        if (Dev.Codex is { } codex && opts.Net is null) Hud.ShowCodex(codex);
        if (Dev.Panel is { } panel) Hud.DevPanel(panel);
    }


    /// <summary>
    /// Checking the diplomacy screen (--deals, with --seats=3 for two AIs): the opening peace
    /// lifted; the first AI far stronger, at war with the player, at peace with the other, trusting
    /// the player a little, and demanding a tribute; trade with the second. The screen open on the
    /// first, to which the player proposes a truce and an alliance, each answered by a
    /// counter-offer; with --deals=open, nothing proposed yet, the peace intention open; with
    /// --deals=accept, the truce's counter-offer accepted; with --deals=relations, the second tab;
    /// with --deals=opening, nothing changed, the opening peace on, the peace intention open.
    /// --deals=memory, goals, choose, defend, hunt, proposal, threat, mail and ultimatum show the diplomacy of acts instead (DevContacts).
    /// </summary>
    void DevDeals()
    {
        var g = Galaxy;
        var rivals = g.Factions.Values.Where(f => f.Id != Player && f.AI is not null).Select(f => f.Id).ToList();
        if (rivals.Count == 0) return;
        var first = rivals[0];
        if (Dev.DealsView is "memory" or "goals" or "choose" or "defend" or "hunt" or "proposal" or "threat" or "mail" or "ultimatum")
        {
            DevContacts(Dev.DealsView, rivals);
            return;
        }
        if (Dev.DealsView == "opening")
        {
            Hud.OpenDiplomacy(first);
            Hud.Intend(GalaxyHud.Intent.Peace);
            return;
        }
        g.Truces.RemoveAll(t => t.Opening);
        Galaxies.AddShipsAt(g, first, g.Planets.First(p => p.Owner == first).Id, new ShipCounts { [ShipClass.Battlecruiser] = 20 });
        // Balanced, it wants 40 of trust for an alliance: 10 short, its counter-offer asks 400 credits.
        g.Factions[first].AI!.Personality = Personality.Balanced;
        g.Factions[first].AI!.Trust[Player] = 30;
        g.Factions[Player].Credits = Math.Max(g.Factions[Player].Credits, 3000);
        foreach (var other in rivals.Skip(1))
        {
            g.Truces.Add(new Truce { A = first, B = other, Remaining = Galaxies.TruceTime });
            g.Truces.Add(new Truce { A = Player, B = other, Remaining = Galaxies.TruceTime });
            Sink.Send(new GalaxyCommand.ProposeAccord(other, DealKind.Trade));
        }
        void Drain()
        {
            foreach (var ev in g.Events) Hud.OnEvent(ev);
            g.Events.Clear();
        }
        Drain();
        Hud.OpenDiplomacy(first);
        g.Offers.Add(new DealOffer { From = first, To = Player, Kind = DealKind.Demand, Amount = 60, PerMinute = true, Remaining = Galaxies.OfferTime });
        g.Events.Add(new DealOffered(first, Player, DealKind.Demand, 60, true));
        Drain();
        if (Dev.DealsView is "offer" or "player" or "reshape")
        {
            Hud.DevPlayer(first, Dev.DealsView);
            Drain();
            return;
        }
        if (Dev.DealsView is "war" or "treaty" or "vassal" or "sue")
        {
            Hud.DevWar(first, Dev.DealsView);
            Drain();
            return;
        }
        if (Dev.DealsView is "table" or "bargain")
        {
            Hud.DevTable(first);
            Drain();
            return;
        }
        if (Dev.DealsView == "open")
        {
            Hud.Intend(GalaxyHud.Intent.Peace);
            return;
        }
        foreach (var kind in (ReadOnlySpan<DealKind>)[DealKind.Truce, DealKind.Alliance])
        {
            Hud.Propose(first, kind);
            Drain();
        }
        if (Dev.DealsView == "accept")
        {
            Hud.Answer(first, DealKind.Truce, true);
            Drain();
        }
        if (Dev.DealsView == "relations") Hud.ShowRelations();
    }

    /// <summary>
    /// Checking the diplomacy of acts (--deals=memory|goals|choose|defend|hunt|proposal|threat|mail|ultimatum, with --seats=3): the opening peace lifted, the first AI the
    /// common enemy of the player and the second. `memory`: the screen on the second, allied, which supported the player (a favour owed),
    /// remembers a few acts, and holds a goal half done; `goals`: the same, no goal yet, the planets to take listed; `choose`: the same, a fleet of the first AI at the capital's gate, the planets to hold listed;
    /// `defend` and `hunt`: that goal (hold the capital, destroy that fleet) half done; `proposal`: the screen closed, the second AI's proposal of the goal to defend written. `threat`: the screen on the first, at peace, which defied an ultimatum and
    /// left a threat open. `mail`: the screen closed, two messages written by the second (the card, the top bar's count). `ultimatum`:
    /// the first, at peace, demands credits (the dialog with its counter-offer).
    /// </summary>
    void DevContacts(string view, List<Side> rivals)
    {
        if (rivals.Count < 2) return;
        var g = Galaxy;
        var (foe, friend) = (rivals[0], rivals[1]);
        g.Truces.RemoveAll(t => t.Opening);
        g.Factions[Player].Credits = 3000;
        g.Factions[friend].Credits = 3000;
        var ai = g.Factions[friend].AI!;
        ai.Personality = Personality.Balanced;
        ai.Trust[Player] = 45;
        void Drain()
        {
            foreach (var ev in g.Events) Hud.OnEvent(ev);
            g.Events.Clear();
        }
        void Cap(Side side, int ships) =>
            Galaxies.AddShipsAt(g, side, g.Planets.First(p => p.Owner == side).Id, new ShipCounts { [ShipClass.Battlecruiser] = ships });
        switch (view)
        {
            case "memory":
            case "goals":
            case "choose":
            case "defend":
            case "hunt":
            case "proposal":
                // A planet next to the player's capital is the foe's: the goal has a target, and the foe's fleet there threatens the capital.
                var capital = g.Planets.First(p => p.Owner == Player).Id;
                if (g.Planets.FirstOrDefault(p => p.Owner != Player && Galaxies.Neighbours(g, capital).Contains(p.Id)) is { } border)
                {
                    border.Owner = foe;
                    if (view is "choose" or "defend" or "hunt" or "proposal")
                        Galaxies.AddShipsAt(g, foe, border.Id, new ShipCounts { [ShipClass.Battlecruiser] = 3 });
                }
                g.Pacts.Add(new Pact { Kind = DealKind.Alliance, A = Player, B = friend });
                Cap(Player, 6);
                Cap(friend, 6);
                Galaxies.AskSupport(g, Player, friend);
                ai.Acts.TryGetValue(Player, out var acts);
                acts ??= ai.Acts[Player] = [];
                acts.Add(new Act { Kind = ActKind.Gift, Weight = 12, Span = 600, Remaining = 340 });
                acts.Add(new Act { Kind = ActKind.JointWarKept, Weight = 8, Span = 600, Remaining = 500 });
                acts.Add(new Act { Kind = ActKind.Attacked, Weight = -10, Span = 600, Remaining = 120 });
                if (view == "memory" && g.Planets.FirstOrDefault(p => p.Owner == foe && Galaxies.CanSetGoal(g, Player, friend, p.Id).Ok) is { } aim)
                {
                    Galaxies.SetGoal(g, Player, friend, aim.Id);
                    var goal = Galaxies.GoalOf(g, Player, friend)!;
                    (goal.Remaining, goal.ShareA, goal.ShareB) = (1500, goal.Need * 0.35, goal.Need * 0.25);
                }
                else if (view is "defend" or "hunt")
                {
                    var kind = view == "defend" ? AimKind.Defend : AimKind.Destroy;
                    var target = kind == AimKind.Defend ? capital : Galaxies.Quarries(g, Player, friend).First().Planet;
                    Galaxies.SetGoal(g, Player, friend, target, kind, kind == AimKind.Destroy ? foe : null);
                    var goal = Galaxies.GoalOf(g, Player, friend)!;
                    (goal.Remaining, goal.ShareA, goal.ShareB, goal.Done) = (1500, goal.Need * 0.35, goal.Need * 0.25, goal.Need * 0.6);
                }
                else if (view == "proposal")
                {
                    ai.NoticeWait = 0;
                    GalaxyAi.Rally(g, friend, ai);
                }
                Drain();
                if (view != "proposal") Hud.OpenDiplomacy(friend);
                if (view == "goals") Hud.ShowGoals();
                if (view == "choose") Hud.ShowGoals(AimKind.Defend);
                break;
            case "threat":
                Cap(Player, 40);
                g.Truces.Add(new Truce { A = Player, B = foe, Remaining = Galaxies.TruceTime });
                Hud.OpenDiplomacy(foe);
                Hud.Propose(foe, DealKind.Ultimatum, 9000);
                Drain();
                break;
            case "mail":
                g.Pacts.Add(new Pact { Kind = DealKind.Alliance, A = Player, B = friend });
                GalaxyAi.Praise(g, Player, foe);
                Galaxies.ProposeDeal(g, friend, Player, DealKind.Trade);
                Drain();
                break;
            default:
                g.Truces.Add(new Truce { A = Player, B = foe, Remaining = Galaxies.TruceTime });
                Cap(foe, 30);
                Galaxies.ProposeDeal(g, foe, Player, DealKind.Ultimatum, 600);
                Drain();
                break;
        }
    }

    /// <summary>The campaign tutorial's card, in its galaxy only.</summary>
    public CampaignTutorial? Coach { get; private set; }

    /// <summary>A galaxy of its own: new, loaded from a save (the most recent one to continue), played ahead (--skip), or the tutorial's.</summary>
    void Begin(MenuChoice opts)
    {
        // The tutorial's fixed galaxy, which reads no save and never touches one: no file is moved
        // aside for it (KeepAuto below), none written nor cleared (SaveFile is null for it).
        if (opts.Tutorial)
        {
            Galaxy = TutorialGalaxy.Create();
            Sink = new LocalSink<GalaxyCommand>(c =>
            {
                var r = Commands.Apply(Galaxy, Player, c);
                Coach?.Saw(c, r);
                return r;
            });
            return;
        }
        var file = opts.Load ?? (opts.Resume ? SaveSlots.Latest(SaveDir)?.Path : null);
        var saved = file is not null ? GalaxySave.Load(file) : null;
        // Another campaign is about to take the automatic save: the one there keeps a file of its own.
        if (SaveFile is not null && file != SaveSlots.PathOf(SaveDir, SaveSlots.Auto)) SaveSlots.KeepAuto(SaveDir);
        var slots = opts.Slots;
        var layout = opts.Map == MapKind.Classic && slots.Count == 2
            ? GalaxyGen.Classic
            : GalaxyGen.GenerateLayout(opts.Seed, slots.Count, opts.Size);
        Galaxy = saved ?? Galaxies.CreateGalaxy(slots, opts.Seed, layout, setup: CampaignSetup.Of(opts.Peace, opts.FleetCap, opts.Nomads, opts.Control));
        // The player may sit at any seat of the lobby, not only the first.
        if (saved is null && opts.Me is Side me) Galaxy.Player = me;
        // --armada: a fleet of the stress scene besides the player's own at its capital, for captures of the fleet cap.
        if (Dev.Armada && saved is null && Galaxy.Planets.FindIndex(p => p.Owner == Galaxy.Player) is var capital and >= 0)
        {
            Galaxies.AddShipsAt(Galaxy, Galaxy.Player, capital, Stress.Armada());
        }
        if (Dev.Veterans is not null && saved is null) DevVeterans();
        if (Dev.Ghosts && saved is null) DevGhosts();
        if (Dev.Captive is not null && saved is null) DevCaptive(Dev.Captive == "rescue");
        Sink = new LocalSink<GalaxyCommand>(c => Commands.Apply(Galaxy, Player, c));
        if (Dev.Skip > 0 && saved is null) PlayAhead(Dev.Skip);
    }

    /// <summary>
    /// Checking the ghosts (--ghosts): the first planet beside the player's capital goes to a rival, a station of level 2 and platforms on it, with
    /// a detachment of three of the player's stealth cruisers docked there, ordered to plunder, and another of two at the capital.
    /// </summary>
    void DevGhosts()
    {
        var g = Galaxy;
        if (g.Planets.FindIndex(p => p.Owner == g.Player) is not (var capital and >= 0)) return;
        // The opening peace would forbid every mission: it is over for this check.
        g.Truces.Clear();
        var rival = g.Factions.Keys.First(s => s != g.Player && !Galaxies.Allies(g, s, g.Player) && s != Faction.Errant);
        var front = g.Planets[Galaxies.Neighbours(g, capital).First(id => g.Planets[id].Owner != g.Player)];
        foreach (var f in Galaxies.FleetsAt(g, front.Id).ToList()) g.Fleets.Remove(f.Id);
        (front.Owner, front.Station, front.Platforms, front.Lab) = (rival, 2, 1, 1);
        g.Factions[rival].Credits = Math.Max(g.Factions[rival].Credits, 5000);
        var ghost = Galaxies.AddShipsAt(g, g.Player, front.Id, new ShipCounts { [ShipClass.Stealth] = 3 })!;
        // `free`: no mission yet, two steps spent there; else a plunder begun. `sweep`: a ghost of the rival hides at the capital.
        if (Dev.Panel == "ghostfree") (ghost.ArrivedAt, ghost.AwaySince) = (g.Time - 25, g.Time - 25);
        else Galaxies.StartMission(g, g.Player, ghost.Id, GhostMission.Plunder);
        ghost.Detection = Galaxies.Detection(front);
        if (Dev.Panel == "sweep") Galaxies.AddShipsAt(g, rival, capital, new ShipCounts { [ShipClass.Stealth] = 2 });
        Selected = front.Id;
        Selection.Clear();
        Selection.Add(front.Id);
        var spare = Galaxies.Neighbours(g, front.Id).Where(id => id != capital && g.Planets[id].Owner is not Side o && !Galaxies.FleetsAt(g, id).Any()).Select(id => (int?)id).FirstOrDefault();
        if (spare is int other) Galaxies.AddShipsAt(g, g.Player, other, new ShipCounts { [ShipClass.Stealth] = 2 });
    }

    /// <summary>
    /// Checking the capture (--captive): the first planet beside the player's capital is the player's, with nothing to guard it but two
    /// frigates, and a band of five is announced against it from the next planet over; the band captures them as the galaxy plays on
    /// (--speed=8). With `rescue`, the band already holds them there, and the capital's fleet, grown, is sent to take them back.
    /// </summary>
    void DevCaptive(bool rescue)
    {
        var g = Galaxy;
        if (g.Planets.FindIndex(p => p.Owner == g.Player) is not (var capital and >= 0)) return;
        g.Truces.Clear();
        var front = g.Planets[Galaxies.Neighbours(g, capital).First(id => Galaxies.Neighbours(g, id).Any(n => n != capital))];
        var from = Galaxies.Neighbours(g, front.Id).First(n => n != capital);
        foreach (var f in Galaxies.FleetsAt(g, front.Id).ToList()) g.Fleets.Remove(f.Id);
        (front.Owner, front.Station, front.Platforms, front.Mines) = (g.Player, 0, 0, 1);
        var lone = Galaxies.AddShipsAt(g, g.Player, front.Id, new ShipCounts { [ShipClass.Frigate] = 2 })!;
        var band = new ShipCounts { [ShipClass.Frigate] = 5 };
        if (rescue)
        {
            Galaxies.AddShipsAt(g, Faction.Errant, front.Id, band);
            lone.HeldUntil = g.Time + 100;
            Galaxies.AddShipsAt(g, g.Player, capital, new ShipCounts { [ShipClass.Battlecruiser] = 4 });
            Galaxies.SendFleet(g, Galaxies.FleetsAt(g, capital, g.Player).First().Id, front.Id);
        }
        else
        {
            g.Ongoing.Add(new Incident { Kind = IncidentKind.WarBand, Planet = from, Other = front.Id, Remaining = Galaxies.WarBandWarning, Ships = band });
            g.Events.Add(new IncidentStarted(IncidentKind.WarBand, from, front.Id, g.Player));
        }
        Selected = front.Id;
        Selection.Clear();
        Selection.Add(front.Id);
    }

    /// <summary>
    /// Checking the veterans of the campaign (--veterans): the player's capital fleet grows and
    /// has veterans of every rank, every other fleet a few (the Errants' guard, the independents'
    /// garrisons), and the capital has a level 1 military academy.
    /// </summary>
    void DevVeterans()
    {
        var g = Galaxy;
        if (g.Planets.FindIndex(p => p.Owner == g.Player) is not (var capital and >= 0)) return;
        var ranks = new RankCounts();
        ranks.Add(ShipClass.Frigate, 1, 2);
        ranks.Add(ShipClass.Frigate, 2, 1);
        ranks.Add(ShipClass.Battlecruiser, 2, 1);
        ranks.Add(ShipClass.Battlecruiser, 3, 1);
        ranks.Add(ShipClass.Bomber, 1, 2);
        Galaxies.AddShipsAt(g, g.Player, capital, new ShipCounts { [ShipClass.Frigate] = 4, [ShipClass.Battlecruiser] = 3, [ShipClass.Bomber] = 3, [ShipClass.Support] = 2 },
            ranks: ranks);
        foreach (var f in g.Fleets.Values.Where(f => f.Side != g.Player))
        {
            foreach (var (cls, n) in f.Ships)
            {
                f.Ranks.Add(cls, 1, (n + 1) / 2);
                f.Ranks.Add(cls, 2, n / 4);
            }
            f.Ranks.Fit(f.Ships);
        }
        g.Planets[capital].Academy = 1;
    }

    /// <summary>The map's layers: the stars behind, the planets, what is drawn under and over them; then the HUD.</summary>
    void Build()
    {
        sky = new Battle.Backdrop(BackdropKind.Seeded, Galaxy.Planets.Count + Galaxy.Lanes.Count, Vector2.Zero, bare: true);
        AddChild(sky);

        var map = new CanvasLayer { Layer = 0 };
        AddChild(map);
        under = new DrawCanvas { OnDraw = DrawUnder };
        map.AddChild(under);
        glow = new DrawCanvas { OnDraw = DrawTerritories, Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add }, TextureFilter = CanvasItem.TextureFilterEnum.Linear };
        map.AddChild(glow);
        map.MoveChild(glow, 0);
        foreach (var p in Galaxy.Planets)
        {
            var globe = new PlanetGlobe(KindOf(p), p.Id * 7 + 3, RingedAt(p));
            map.AddChild(globe);
            planets.Add(globe);
            var ring = new PlanetRing();
            map.AddChild(ring);
            rings.Add(ring);
            var emblem = new Sprite2D { Visible = false, Scale = new Vector2(0.6f, 0.6f) };
            map.AddChild(emblem);
            emblems.Add(emblem);
        }
        over = new DrawCanvas { OnDraw = DrawOver };
        map.AddChild(over);
        AddChild(new Lens(null, null, crisp: false));

        Hud = new GalaxyHud(this);
        AddChild(Hud);
        mini = new MiniMapView(this);
        Hud.AddOverlay(mini);
        if (Opts.Tutorial)
        {
            Coach = new CampaignTutorial(this);
            AddChild(Coach);
        }
    }

    /// <summary>Checking the screen (--skip): the galaxy plays ahead with the player on the AI, its battles resolved on their own.</summary>
    void PlayAhead(double seconds)
    {
        var own = Galaxy.Factions[Galaxy.Player];
        own.AI = new GalaxyAIState { Difficulty = Opts.Difficulty };
        for (var t = 0.0; t < seconds && Galaxy.Winner is null; t += Galaxies.Step)
        {
            foreach (var b in Galaxy.Battles) Galaxies.ChooseBattle(Galaxy, b.Id, BattleStatus.Auto);
            Galaxies.StepGalaxy(Galaxy);
        }
        own.AI = null;
        Galaxy.Events.Clear();
    }

    /// <summary>One of its battles is shown: the galaxy is hidden and does not play, as a sleeping Phaser scene.</summary>
    public void Sleep()
    {
        box = null;
        panFrom = null;
        ProcessMode = ProcessModeEnum.Disabled;
        // The tutorial's card stays: it teaches the fleet cap in the battle.
        foreach (var layer in GetChildren().OfType<CanvasLayer>()) layer.Visible = layer == Coach;
    }

    /// <summary>Back from the battle view.</summary>
    public void Wake()
    {
        ProcessMode = ProcessModeEnum.Inherit;
        foreach (var layer in GetChildren().OfType<CanvasLayer>()) layer.Visible = true;
        Hud.Tooltip(null, Vector2.Zero);
    }

    /// <summary>Fits the galaxy into the screen space the HUD leaves free; the view zooms and pans from there (GalaxyScreen.View.cs).</summary>
    void Layout(Vector2 size)
    {
        var first = laidOut == Vector2.Zero;
        laidOut = size;
        Fit(first);
    }

    double Sx(double x) => ox + x * s;

    double Sy(double y) => oy + y * s;

    /// <summary>Screen radius: richer planets look bigger.</summary>
    double Radius(Planet p) => Math.Max(12, (18 + p.Income * 3.4) * s);

    public Rect2? PlanetSpot(int id)
    {
        var p = Galaxy.Planets[id];
        var r = (float)Radius(p) + 4;
        var at = new Vector2((float)Sx(p.X), (float)Sy(p.Y));
        return GetViewport().GetVisibleRect().HasPoint(at) ? new Rect2(at - new Vector2(r, r), new Vector2(r, r) * 2) : null;
    }

    int? Pick(Vector2 at)
    {
        foreach (var p in Galaxy.Planets)
        {
            if (Worlds.Hypot(Sx(p.X) - at.X, Sy(p.Y) - at.Y) <= Radius(p) + 10) return p.Id;
        }
        return null;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMMouseEnter) pointerInside = true;
        else if (what == NotificationWMMouseExit)
        {
            pointerInside = false;
            Hud?.Tooltip(null, Vector2.Zero);
        }
        else if (what == NotificationApplicationFocusOut) panFrom = null;
    }

    /// <summary>Clicks and moves that no panel took: they are on the map.</summary>
    public override void _UnhandledInput(InputEvent ev)
    {
        switch (ev)
        {
            case InputEventMouseMotion m:
                hover = Pick(m.Position);
                Hud.Tooltip(hover, m.Position);
                break;
            case InputEventMouseButton { Pressed: true } mb when mb.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown or MouseButton.Middle:
                ViewButton(mb);
                GetViewport().SetInputAsHandled();
                break;
            case InputEventMouseButton { Pressed: true } mb when mb.ButtonIndex is MouseButton.Left or MouseButton.Right:
                // As a click on the web canvas, it takes the focus off a fleet quantity being typed.
                GetViewport().GuiReleaseFocus();
                if (mb.ButtonIndex == MouseButton.Right)
                {
                    // Picking a rally point or a lance's target: a right click gives up, as in battle.
                    if (CancelLance() | CancelAncient()) Hud.Toast("Tir annulé");
                    else if (Rallying) Rallying = false;
                    else if (Pick(mb.Position) is int dest)
                    {
                        if (mb.CtrlPressed) RallyTo(dest);
                        else Order(dest, Bindings.Held(Bindings.SendOne));
                    }
                }
                // A click, or a selection rectangle if the pointer moves: told apart on release.
                else box = new Rect2(mb.Position, Vector2.Zero);
                GetViewport().SetInputAsHandled();
                break;
            case InputEventKey { Pressed: true, Echo: false } k:
                OnKey(k);
                break;
        }
    }

    /// <summary>Moves and the release while the left button is held on the map: seen before the HUD, so that a drag can cross it.</summary>
    public override void _Input(InputEvent ev)
    {
        ViewInput(ev);
        if (box is not Rect2 b) return;
        switch (ev)
        {
            case InputEventMouseMotion m:
                box = new Rect2(b.Position, m.Position - b.Position);
                break;
            case InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Left } mb:
                box = null;
                var rect = new Rect2(b.Position, mb.Position - b.Position);
                if (Dragged(rect)) BoxSelect(rect.Abs(), mb.ShiftPressed);
                else if (!MapClick(b.Position, mb.ShiftPressed)) Click(Pick(b.Position), mb.ShiftPressed);
                GetViewport().SetInputAsHandled();
                break;
        }
    }

    static bool Dragged(Rect2 b) => Math.Abs(b.Size.X) >= DragMin || Math.Abs(b.Size.Y) >= DragMin;

    /// <summary>Whether a planet can join a selection of several: the player's, or one where a fleet of theirs waits.</summary>
    bool Selectable(int id) => Galaxy.Planets[id].Owner == Player || Galaxies.FleetsAt(Galaxy, id, Player).Count > 0;

    /// <summary>Planets the orders go to: the whole selection when it holds several, else the planet shown.</summary>
    public IReadOnlyList<int> Targets => Selection.Count > 1 ? Selection : Selected is int id ? [id] : [];

    /// <summary>A click on the map: one planet shown alone, or with Shift, one more (or one less) in the selection.</summary>
    void Click(int? id, bool shift)
    {
        if (!shift || id is not null) SelectedFleet = null;
        if (!shift)
        {
            Selected = id;
            Selection.Clear();
            if (id is int only && Selectable(only)) Selection.Add(only);
            return;
        }
        if (id is not int p) return;
        if (!Selectable(p))
        {
            Hud.Toast("Seules tes planètes, et celles où attend ta flotte, s'ajoutent à la sélection");
            return;
        }
        if (Selection.Remove(p))
        {
            if (Selected == p) Selected = Selection.Count > 0 ? Selection[^1] : null;
            return;
        }
        Selection.Add(p);
        Selected = p;
    }

    /// <summary>
    /// Selects the player's planets the rectangle touches (with Shift, adds them). The panel
    /// keeps its planet if it is among them, else shows one of the player's.
    /// </summary>
    void BoxSelect(Rect2 rect, bool shift)
    {
        SelectedFleet = null;
        Rallying = false;
        if (!shift) Selection.Clear();
        foreach (var p in Galaxy.Planets)
        {
            var x = Sx(p.X);
            var y = Sy(p.Y);
            var r = Radius(p);
            var touches = x + r >= rect.Position.X && x - r <= rect.End.X && y + r >= rect.Position.Y && y - r <= rect.End.Y;
            if (touches && Selectable(p.Id) && !Selection.Contains(p.Id)) Selection.Add(p.Id);
        }
        if (Selected is int shown && Selection.Contains(shown)) return;
        if (Selection.Count > 0)
        {
            var owned = Selection.FindIndex(id => Galaxy.Planets[id].Owner == Player);
            Selected = Selection[Math.Max(0, owned)];
        }
        else if (!shift) Selected = null;
    }

    void OnKey(InputEventKey ev)
    {
        // A dialog has the keys: Échap closes it, Enter presses its first button, the map's keys wait.
        if (Hud.DialogOpen)
        {
            if (ev.Keycode == Key.Escape) Hud.Escape();
            else if (ev.Keycode is not (Key.Enter or Key.KpEnter) || !Hud.Accept()) return;
            GetViewport().SetInputAsHandled();
            return;
        }
        if (ViewKey(ev))
        {
            GetViewport().SetInputAsHandled();
            return;
        }
        if (Bindings.Pressed(ev, Bindings.Pause))
        {
            TogglePause();
            GetViewport().SetInputAsHandled();
            return;
        }
        switch (ev.Keycode)
        {
            case Key.Escape:
                // A lance's target or the rally point being picked first, then the diplomacy screen, the drawer, the selection, then the menu.
                if (CancelLance() | CancelAncient()) Hud.Toast("Tir annulé");
                else if (Rallying) Rallying = false;
                else if (!Hud.CloseDiplomacy() && !Hud.CloseDrawer())
                {
                    // Nothing left to close or to deselect: the menu, as in battle.
                    if (Selected is null && Selection.Count == 0 && SelectedFleet is null) Hud.OpenMenu();
                    Selected = null;
                    Selection.Clear();
                    SelectedFleet = null;
                }
                GetViewport().SetInputAsHandled();
                break;
            // The web dialogs focus their first button: Enter presses it.
            case Key.Enter or Key.KpEnter:
                if (Hud.Accept()) GetViewport().SetInputAsHandled();
                break;
        }
    }

    /// <summary>
    /// Sends the ships picked in the panel from the selected planet to `dest`; from several planets,
    /// every fleet there. With `one`, a single ship (Galaxies.OneShip), whatever the panel says.
    /// </summary>
    void Order(int dest, bool one)
    {
        if (SelectedFleet is int moving)
        {
            Redirect(moving, dest);
            return;
        }
        if (Selection.Count > 1)
        {
            SendAll(dest, one);
            return;
        }
        if (Selected is not int from || from == dest) return;
        var fleet = Galaxies.FleetsAt(Galaxy, from, Player).FirstOrDefault();
        if (fleet is null)
        {
            Hud.Toast("Aucune flotte à toi sur cette planète");
            return;
        }
        var (ships, heroes) = one ? Galaxies.OneShip(fleet) : Hud.SendCounts();
        // Those that leave take the fleet's best veterans, or its rookies, as the panel says.
        var r = Sink.Send(new GalaxyCommand.SendFleet(fleet.Id, dest, ships, [.. heroes], Hud.VeteransFirst));
        if (!r.Ok)
        {
            Hud.Toast(r.Reason);
            return;
        }
        if (one) Hud.Toast($"Vers {Galaxy.Planets[dest].Name} : {GalaxyHud.DescribeShips(ships, heroes)}");
        // The fleet left: show what stays, with fresh quantities, before the next order.
        Hud.Refresh();
    }

    /// <summary>Sends every fleet of the player waiting at the selected planets to `dest`, each one whole; with `one`, a single ship of each.</summary>
    void SendAll(int dest, bool one)
    {
        var g = Galaxy;
        var fleets = Selection.Where(id => id != dest).SelectMany(id => Galaxies.FleetsAt(g, id, Player)).ToList();
        if (fleets.Count == 0)
        {
            Hud.Toast("Aucune flotte à envoyer depuis ces planètes");
            return;
        }
        var sent = 0;
        var stayed = new List<string>();
        foreach (var f in fleets)
        {
            var at = g.Planets[f.At!.Value].Name;
            var (ships, heroes) = Galaxies.OneShip(f);
            var r = Sink.Send(one ? new GalaxyCommand.SendFleet(f.Id, dest, ships, [.. heroes]) : new GalaxyCommand.SendFleet(f.Id, dest));
            if (r.Ok) sent++;
            else stayed.Add($"{at} ({GalaxyHud.Lower(r.Reason)})");
        }
        var to = g.Planets[dest].Name;
        var left = sent switch { 0 => "Aucune flotte n'est partie", 1 => $"1 flotte partie vers {to}", _ => $"{sent} flottes parties vers {to}" };
        Hud.Toast(stayed.Count > 0 ? $"{left} ; restée{(stayed.Count > 1 ? "s" : "")} : {string.Join(", ", stayed)}" : left);
        if (sent > 0) Hud.Refresh();
    }

    public void TogglePause()
    {
        // Over the network, for everyone: the host decides, then tells this screen (NetPaused).
        if (Opts.Net is { } net)
        {
            net.Session.AskPause(!Paused);
            return;
        }
        Paused = !Paused;
        Hud.RefreshModes();
    }

    public void SetSpeed(double speed)
    {
        // Over the network, the host sets it for everyone.
        if (Opts.Net is { } net)
        {
            net.Session.SetGalaxySpeed(speed);
            return;
        }
        Speed = speed;
        Paused = false;
        Hud.RefreshModes();
    }

    /// <summary>
    /// Where this campaign is saved as it goes, if anywhere: alone, the automatic save; over the
    /// network, the host's own (a player keeps none); the tutorial, nowhere. A capture run (--shot)
    /// leaves the player's saves as they were, unless --save names a file of its own.
    /// </summary>
    string? SaveFile => SaveSlots.CampaignFile(Opts.Tutorial || Galaxy?.Tutorial == true, Opts.Net is not null, Opts.Net is { Replica: true },
        Dev.Shot is not null, Dev.SavePath is not null, SaveDir, NetSavePath);

    /// <summary>Alone and out of the game: the campaign is over for the player, whoever fights on.</summary>
    bool OverAlone => Opts.Net is null && Galaxy.Factions[Player].Eliminated;

    /// <summary>Saves the campaign, unless it is over.</summary>
    public void Save()
    {
        if (SaveFile is string file && Galaxy.Winner is null && !OverAlone && !(Opts.Net is null ? SaveSlots.SaveAuto(Galaxy, SaveDir) : GalaxySave.Save(Galaxy, file)))
            Hud.Toast("Sauvegarde impossible");
        saveTimer = 0;
    }

    /// <summary>What a save of this campaign is called unless the player names it: race, planets, now.</summary>
    public string DefaultSaveName() => SaveSlots.DefaultName(Galaxy.Factions[Player].Race, Galaxy.Planets.Count(p => p.Owner == Player), DateTimeOffset.Now, Lang.T);

    /// <summary>
    /// Saves the campaign under the player's name, beside the automatic save. Not over the network,
    /// once it is over, nor in a capture run: false then, as when it cannot be written.
    /// </summary>
    public bool SaveAs(string name)
    {
        if (Opts.Net is not null || Dev.Shot is not null || Opts.Tutorial || Galaxy.Winner is not null || OverAlone) return false;
        return SaveSlots.SaveAs(Galaxy, SaveDir, name.Trim().Length > 0 ? name : DefaultSaveName()) is not null;
    }

    /// <summary>At the start: the single save of older versions moves into SaveDir, the old file kept aside. Never in a capture run.</summary>
    public static void MigrateSaves()
    {
        if (Dev.Shot is null && !Dev.Service) SaveSlots.Migrate(LegacySavePath, SaveDir);
    }

    /// <summary>Back to the menu; over the network, out of the game (a player's side goes to the AI, a host closes it for all).</summary>
    public void ToMenu()
    {
        Save();
        Opts.Net?.Session.Leave();
        Main.Instance.ShowMenu();
    }

    /// <summary>
    /// Plays a battle in the tactical view; the galaxy sleeps until it ends. Over the network, the
    /// choice goes to the host, which opens the battle view once every human side in it has chosen.
    /// </summary>
    public void Fight(int battleId)
    {
        var b = Galaxy.Battles.Find(x => x.Id == battleId);
        if (b is null) return;
        Sink.Send(new GalaxyCommand.ChooseBattle(battleId, BattleStatus.Tactical));
        Answered(battleId);
        if (Opts.Net is not null) return;
        var player = Player;
        var opts = new BattleOptions
        {
            Player = player,
            Mode = GameMode.Campaign,
            Campaign = new CampaignBattle(b.World, battleId, Galaxies.BattleName(Galaxy, b.PlanetId, b.Lane), b.Attacker, b.Defender, b.NoRetreat),
            Coach = Coach,
        };
        Save();
        Main.Instance.StartBattle(opts);
    }

    public void AutoResolve(int battleId)
    {
        Sink.Send(new GalaxyCommand.ChooseBattle(battleId, BattleStatus.Auto));
        Answered(battleId);
    }

    /// <summary>The player left a battle they were commanding: it plays on by itself.</summary>
    public void DelegateBattle(int battleId)
    {
        Sink.Send(new GalaxyCommand.DelegateBattle(battleId));
        Save();
    }

    /// <summary>The player, attacking, fell back from a battle they were commanding.</summary>
    public void Retreat(int battleId)
    {
        Sink.Send(new GalaxyCommand.Retreat(battleId));
        Save();
    }

    /// <summary>What a battle waiting for its conclusion costs the player, a line each, for its end screen.</summary>
    public IReadOnlyList<string>? TollLines(int battleId, BattleResult result) => Galaxy.Battles.Find(b => b.Id == battleId) is { } b
        ? GalaxyHud.TollLines(Galaxy, Galaxies.TollOf(Galaxy, b, result), b.Attacker == Player, b.PlanetId, b.Defender == Player && result != BattleResult.Attacker)
        : null;

    /// <summary>Called when a tactical battle ends in the battle view; over the network, the host concluded it already.</summary>
    public void FinishBattle(int battleId, BattleResult result)
    {
        if (Opts.Net is null) Galaxies.ConcludeBattle(Galaxy, battleId, result);
        Save();
    }

    public override void _Process(double delta)
    {
        var size = GetViewport().GetVisibleRect().Size;
        if (size != laidOut) Layout(size);
        TickView(delta);
        var g = Galaxy;
        // Over the network, the session steps the host's galaxy, and a player's replica follows snapshots.
        if (Opts.Net is not null) NetFrame(delta);
        else if (Paused) Hud.Banner($"En pause : {Bindings.Label(Bindings.Pause)} lance le temps");
        else
        {
            Hud.Banner(Hud.ControlLine());
            acc += Math.Min(delta, 0.25) * Speed;
            // A big battle resolving on its own can make a step slow: past the budget, the rest
            // carries over to the next frames rather than freezing this one.
            var deadline = Godot.Time.GetTicksUsec() + (ulong)(StepBudgetMs * 1000);
            while (acc >= Galaxies.Step && Godot.Time.GetTicksUsec() < deadline)
            {
                Galaxies.StepGalaxy(g);
                acc -= Galaxies.Step;
            }
            acc = Math.Min(acc, 1);
        }
        // A dev run's fleets sent and prompts answered (--raid, --choose...) alone as over the network.
        if (Opts.Net is null) DevCampaign();
        foreach (var ev in g.Events) Hud.OnEvent(ev);
        g.Events.Clear();
        // A planet lost, or left by the fleet that waited there, drops out of the selection; a
        // planet shown alone stays shown, as it always did.
        if (Selection.RemoveAll(id => !Selectable(id)) > 0 && Selection.Count > 0 && Selected is int shown && !Selection.Contains(shown))
        {
            Selected = Selection[0];
        }
        FollowFleet();
        // A battle commanded from a view that is no longer running has nobody to finish it (alone:
        // over the network, it runs in the session).
        if (Opts.Net is null) foreach (var b in g.Battles) if (b.Status == BattleStatus.Tactical) Galaxies.Reopen(b);
        // A battle waiting for the player is asked about whenever no other dialog is open: a
        // prompt pushed aside (by the help, or by a second battle at once) comes back, rather
        // than leaving the galaxy waiting forever. Over the network, until the player has chosen.
        var pending = g.Battles.Find(b => b.Status == BattleStatus.Pending && Galaxies.HumansIn(g, b).Contains(Player) && !b.Choices.ContainsKey(Player)
            && !answered.Contains(b.Id));
        if (pending is not null && g.Winner is null && !Hud.DialogOpen)
        {
            if (ResolvesAlone(pending)) ResolveAlone(pending);
            else Prompt(pending);
        }
        if (g.Winner is not null && !ended)
        {
            ended = true;
            Hud.ShowEnd(Galaxies.Won(g, Player));
            if (SaveFile is string file) GalaxySave.Clear(file);
        }
        // Out with others still fighting: no waiting minutes for a winner to hear of it.
        else if (g.Winner is null && !knockedOut && g.Factions[Player].Eliminated)
        {
            knockedOut = true;
            Hud.ShowKnockedOut(g.Factions.Values.Any(f => f.Id != Player && !f.Eliminated && Galaxies.Allies(g, f.Id, Player)));
            if (Opts.Net is null && SaveFile is string lost) GalaxySave.Clear(lost);
        }
        saveTimer += delta * 1000;
        if (saveTimer >= AutosaveMs) Save();
        // The pointer left the map for a panel, or the window: no planet summary.
        if (!pointerInside || GetViewport().GuiGetHoveredControl() is not null) Hud.Tooltip(null, Vector2.Zero);
        drift += delta;
        sky.Sync(new Vector2((float)(cx * s * 0.6 + drift * 6), (float)(cy * s * 0.6)), 1);
        glow.QueueRedraw();
        SyncSprites();
        under.QueueRedraw();
        over.QueueRedraw();
        mini.Tick(delta);
        Hud.Tick(delta * 1000);
    }

    /// <summary>
    /// Fog of war on the planet sprites: ownership is known everywhere, the rest only where the
    /// player has eyes, and at the Errants' site, known to all.
    /// </summary>
    void SyncSprites()
    {
        var seen = Galaxies.VisiblePlanets(Galaxy, Player);
        foreach (var p in Galaxy.Planets)
        {
            var sprite = planets[p.Id];
            sprite.Modulate = sprite.Modulate with { A = Galaxies.Known(Galaxy, Player, p, seen) ? 1 : 0.45f };
            var badge = emblems[p.Id];
            // The independents have no emblem: their grey ring says whose the planet is.
            badge.Visible = p.Owner is Side o && o != Galaxies.Independent;
            if (badge.Visible) badge.Texture = GalaxyHud.EmblemTexture(Galaxy, p.Owner!.Value);
        }
    }

    static readonly PlanetKind[] Kinds =
    [
        PlanetKind.Terran, PlanetKind.Desert, PlanetKind.Ocean, PlanetKind.Gas, PlanetKind.Ice, PlanetKind.Barren, PlanetKind.Lava, PlanetKind.Terran, PlanetKind.Toxic, PlanetKind.Desert, PlanetKind.Ocean,
    ];

    static PlanetKind KindOf(Planet p) => Kinds[p.Id * 4 % Kinds.Length];

    static bool RingedAt(Planet p) => KindOf(p) == PlanetKind.Gas || p.Id % 9 == 5;

    void DrawTerritories(DrawCanvas d)
    {
        var g = Galaxy;
        Color Tint(Planet p, float a) => (p.Owner is Side o && o != Galaxies.Independent ? Palette.Of(g, o) : Neutral) with { A = a };
        Vector2 At(Planet p) => new((float)Sx(p.X), (float)Sy(p.Y));
        foreach (var (a, b) in g.Lanes)
        {
            var (pa, pb) = (g.Planets[a], g.Planets[b]);
            var held = pa.Owner is Side o && o != Galaxies.Independent && pb.Owner == o;
            halos.Band(At(pa), At(pb), held ? 9 : 6, Tint(pa, held ? 0.42f : 0.22f), Tint(pb, held ? 0.42f : 0.22f));
        }
        foreach (var p in g.Planets)
        {
            var r = (float)Radius(p);
            var owned = p.Owner is Side o && o != Galaxies.Independent;
            halos.Spot(At(p), r * (owned ? 5f : 2.6f), Tint(p, owned ? 0.42f : 0.2f));
        }
        halos.Flush(d);
    }

    readonly GlowBatch halos = new();

    void DrawUnder(DrawCanvas u)
    {
        var g = Galaxy;
        foreach (var (a, b) in g.Lanes)
        {
            var pa = g.Planets[a];
            var pb = g.Planets[b];
            Draw.Line(u, Sx(pa.X), Sy(pa.Y), Sx(pb.X), Sy(pb.Y), LaneColor, 1.5);
        }
        DrawMarksUnder(u);
        DrawRoutes(u);
        DrawLances(u);
        // Route previews from the selected planets to the hovered one, where the player has a fleet.
        if (hover is not int to) return;
        foreach (var from in Targets)
        {
            if (from == to || Galaxies.FleetsAt(g, from, Player).Count == 0) continue;
            var prev = g.Planets[from];
            foreach (var id in Galaxies.FindPath(g, from, to) ?? [])
            {
                var next = g.Planets[id];
                u.DrawDashedLine(new Vector2((float)Sx(prev.X), (float)Sy(prev.Y)), new Vector2((float)Sx(next.X), (float)Sy(next.Y)), Palette.Accent with { A = 0.55f }, 2, 7);
                prev = next;
            }
        }
    }

    void DrawOver(DrawCanvas o)
    {
        var g = Galaxy;
        var t = Godot.Time.GetTicksMsec() / 1000.0;
        var player = Player;
        var font = UiTheme.Mono;
        var nameHeight = font.GetHeight(14);

        var seen = Galaxies.VisiblePlanets(g, player);
        foreach (var p in g.Planets)
        {
            var x = Sx(p.X);
            var y = Sy(p.Y);
            var r = Radius(p);
            Draw.Text(o, font, p.Name, x, y + r + 10 + nameHeight, 14, Palette.Text, 1);
        }
        foreach (var p in g.Planets)
        {
            var x = Sx(p.X);
            var y = Sy(p.Y);
            var r = Radius(p);
            var visible = Galaxies.Known(g, player, p, seen);
            var ring = (p.Owner is Side owner ? Palette.Of(g, owner) : Neutral) with { A = visible ? 1 : 0.5f };
            // With adapted colors the owner wears its shape too, opposite the race's emblem: two sides of one race differ by it.
            if (Palette.Marked && p.Owner is Side marked && marked != Galaxies.Independent) Draw.Mark(o, marked, x + r + 6, y - r - 6, 5, ring, 1);
            var picked = p.Id == Selected && Selection.Count > 1 ? 3 : p.Id == Selected || Selection.Contains(p.Id) ? 2 : p.Id == hover ? 1 : 0;
            var (taken, taker) = (0.0, Colors.White);
            if (visible && p.Occupation is { } occ)
                (taken, taker) = (Math.Clamp(1 - occ.Remaining / (p.Owner is not null ? GalaxyRules.CaptureTime : GalaxyRules.NeutralCaptureTime), 0, 1), Palette.Of(g, occ.Side));
            // Who is winning its independents over, and how far along.
            var (courted, suitor) = (0.0, Colors.White);
            foreach (var c in g.Courtships)
                if (visible && c.Planet == p.Id && 1 - c.Remaining / Galaxies.CourtTime is var won && won > courted) (courted, suitor) = (Math.Min(won, 1), Palette.Of(g, c.Side));
            rings[p.Id].Show(new PlanetRing.State(r, ring, p.Owner is Side holder && holder != Galaxies.Independent, picked, taker, taken, suitor, courted, visible && Galaxies.BattleAt(g, p.Id)));
            if (!visible) continue;
            // One pip per station level, above the planet.
            for (var i = 0; i < p.Station; i++) Draw.Rect(o, x - p.Station * 4 + i * 8, y - r - 12, 6, 6, Palette.Text);
        }
        DrawMarksOver(o);
        DrawAncients(o);

        // Fleets that met on a lane fight where they met.
        foreach (var b in g.Battles)
        {
            if (b.Lane is not { } l) continue;
            var (pa, pb) = (g.Planets[l.A], g.Planets[l.B]);
            Draw.Ring(o, Sx(pa.X + (pb.X - pa.X) * l.T), Sy(pa.Y + (pb.Y - pa.Y) * l.T), 16, BattleColor with { A = (float)(0.5 + 0.5 * Math.Sin(t * 6)) }, 3, 1);
        }
        foreach (var f in g.Fleets.Values)
        {
            // The Errants' guard never leaves their site, known to all.
            if (!Galaxies.FleetVisible(g, player, f, seen) && f.Side != Faction.Errant) continue;
            var count = Sim.Battle.CountShips(f.Ships) + f.Heroes.Count;
            var elite = f.Ranks.Total(Veterans.MaxRank) > 0;
            var color = Palette.Of(g, f.Side);
            if (f.At is int at)
            {
                // The owner's fleets and its allies' on its left, the others on its right.
                var p = g.Planets[at];
                var side = p.Owner is Side owner ? Galaxies.Allies(g, f.Side, owner) : f.Side == player;
                FleetMarker(o, Sx(p.X) + (side ? -1 : 1) * (Radius(p) + 18), Sy(p.Y), side ? 0 : Math.PI, color, f.Side, count, elite, Galaxies.Cloaked(f),
                    f.HeldUntil is double until ? Math.Max(0, until - g.Time) : null);
            }
            else if (f.To is int to)
            {
                var a = g.Planets[f.From];
                var b = g.Planets[to];
                var x = Sx(a.X + (b.X - a.X) * f.Progress);
                var y = Sy(a.Y + (b.Y - a.Y) * f.Progress);
                FleetMarker(o, x, y, Math.Atan2(b.Y - a.Y, b.X - a.X), color, f.Side, count, elite, Galaxies.Cloaked(f));
            }
        }
        DrawFleetMarks(o);
        if (box is Rect2 drag && Dragged(drag))
        {
            var rect = drag.Abs();
            o.DrawRect(rect, Palette.Accent with { A = 0.08f });
            o.DrawRect(rect, Palette.Accent with { A = 0.8f }, false, 1);
        }
    }

    /// <summary>
    /// Fleet marker: a triangle in its side's color pointing along `angle`, with the ship count
    /// above it; with an `elite` aboard, the elite's insignia (Insignia.Draw) beside the count,
    /// on the side away from where it points: away from the planet a docked fleet stands by.
    /// A fleet a raid holds (`held`: the seconds before it is carried off) is dimmed, edged and counted in the danger color, a clock under it.
    /// </summary>
    static void FleetMarker(DrawCanvas o, double x, double y, double angle, Color c, Side side, int count, bool elite, bool ghost = false, double? held = null)
    {
        const double r = 8;
        var sideColor = c;
        Vector2 Pt(double a) => new((float)(x + Math.Cos(angle + a) * r), (float)(y + Math.Sin(angle + a) * r));
        Vector2[] tri = [Pt(0), Pt(2.5), Pt(-2.5)];
        if (held is double left)
        {
            o.DrawColoredPolygon(tri, c with { A = 0.3f });
            o.DrawPolyline([.. tri, tri[0]], Palette.Danger, 2);
            Draw.Text(o, HudKit.Bold, $"{(int)left / 60}:{(int)left % 60:00}", x + (Math.Cos(angle) > 0 ? -9 : 9), y + 20, 11, Palette.Danger, 1);
            c = Palette.Danger;
        }
        else if (ghost)
        {
            // A ghost (only its own side sees it): the same triangle, hollow, its edge in the side's color.
            o.DrawColoredPolygon(tri, c with { A = 0.22f });
            o.DrawPolyline([.. tri, tri[0]], c, 2);
        }
        else
        {
            o.DrawColoredPolygon(tri, c);
            o.DrawPolyline([.. tri, tri[0]], Palette.Bg, 1);
        }
        var font = HudKit.Bold;
        var text = count.ToString();
        // Centered on y - 16, as the web label's origin.
        Draw.Text(o, font, text, x, y - 16 + font.GetHeight(13) / 2, 13, c, 1);
        var away = Math.Cos(angle) > 0 ? -1 : 1;
        var half = font.GetStringSize(text, HorizontalAlignment.Left, -1, 13).X / 2;
        // With adapted colors the side's shape stands beside the count, on the side the elite's insignia does not take.
        if (Palette.Marked) Draw.Mark(o, side, x - away * (half + 8), y - 16, 4.5, sideColor, 1);
        if (!elite) return;
        Insignia.Draw(o, Veterans.MaxRank, x + away * (half + 9), y - 16, 12);
    }
}
