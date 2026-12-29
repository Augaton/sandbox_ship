// The battle view: runs the simulation at a fixed step and shows it. Port of
// src/scenes/BattleScene.ts; drawing is in BattleScreen.Draw.cs.
using Godot;
using SandboxShip.Core;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;
using SandboxShip.Ui;

namespace SandboxShip.Battle;

public partial class BattleScreen : Node
{
    const int MaxStepsPerFrame = 20;
    /// <summary>Room around the map that the camera can show.</summary>
    public const double Margin = 600;

    /// <summary>Detail levels by zoom: below Simple, flames, turrets and sparks go; below Icons, small craft become chevrons.</summary>
    public const double LodSimple = 0.5, LodIcons = 0.35;

    static readonly HashSet<Sound> QuietAfar = [Sound.Bullet, Sound.Laser, Sound.Hit, Sound.Shield, Sound.Burst, Sound.Intercept];

    public World World { get; private set; } = null!;
    public BattleOptions Opts { get; private set; } = null!;
    public Hud Hud { get; private set; } = null!;
    public Selection Controls { get; private set; } = null!;
    /// <summary>Where the player's orders go (Sim/Commands.cs): applied at once here, as single player always did.</summary>
    public ICommandSink<Command> Sink { get; private set; } = null!;
    public readonly HashSet<int> Selected = [];
    public double Speed { get; private set; } = 1;
    public bool Paused { get; private set; }
    /// <summary>Attacks and losses, newest last; Backspace goes back through them.</summary>
    public readonly List<Alert> Alerts = [];
    /// <summary>A replay played: it steps the world, with the commands recorded (Sim/Replays.cs).</summary>
    public ReplayPlayer? Replay { get; private set; }
    /// <summary>Watching a replay with no fog at all; else through the eyes of Opts.Player.</summary>
    public bool Reveal { get; private set; }
    /// <summary>A replay jumping ahead: the step it goes to, a few hundred steps a frame.</summary>
    long seekTo;
    const int SeekStepsPerFrame = 300;
    Ui.Tutorial? tutorial;
    /// <summary>Where the tutorial's card ends down the screen; null without a tutorial.</summary>
    public float? TutorialBottom => tutorial?.Bottom ?? (Opts.Coach is { } coach && IsInstanceValid(coach) ? coach.Bottom : Hud?.TransmissionBottom);
    static readonly Result Watching = Result.Fail("Rediffusion : aucun ordre possible");

    double acc;
    int alertCursor = -1;
    /// <summary>Set once a campaign battle is decided.</summary>
    BattleResult? result;
    /// <summary>The player's station fell while others fight on.</summary>
    bool defeated;
    /// <summary>The player gave up: the losses that follow are no news.</summary>
    public bool GaveUp { get; private set; }
    bool stalemateWarned;

    /// <summary>Camera: the world point at the center of the screen, and the zoom.</summary>
    public Vector2 Center;
    public float Zoom = 1;
    Camera2D camera = null!;
    Render.Lens lens = null!;
    Backdrop backdrop = null!;
    double shakeUntil, shakeIntensity, shakeFor;
    /// <summary>Whether the shake dies down over its time rather than stopping short.</summary>
    bool shakeFades;
    readonly Random random = new();

    public static BattleScreen Create(BattleOptions opts) => new() { Opts = opts };

    public IEnumerable<Faction> RacesAhead()
    {
        if (Dev.Dump is not null || Dev.Start is "gallery" or "arms" or "works") return Factions.All;
        if (Opts.Demo) return [];
        if (Opts.Mission is { } mission) return mission.Races;
        var world = Opts.Resume?.World ?? Opts.Net?.World ?? Opts.Campaign?.World ?? (Opts.Replay is { } recorded ? new ReplayPlayer(recorded).World : null);
        return world is null ? Opts.Slots.Select(s => s.Race) : world.Factions.Values.Select(f => f.Race).Concat(world.Entities.Select(e => e.Race)).Distinct();
    }

    /// <summary>Milliseconds since start, as Phaser's scene clock.</summary>
    public static double Now => Godot.Time.GetTicksMsec();

    public override void _Ready()
    {
        // A drawn map keeps its seed: "same map" restarts it.
        if (Opts.Seed is null && Opts.Campaign is null) Opts = Opts with { Seed = random.Next(1, 1_000_000_000) };
        var o = Opts;
        var sandbox = o.Mode == GameMode.Sandbox;
        if (o.Demo)
        {
            World = Showcase.Create(o.Seed ?? 1);
            Opts = o = o with { Player = World.Factions.Keys.First() };
        }
        else if (o.Replay is { } recorded)
        {
            Replay = new ReplayPlayer(recorded);
            World = Replay.World;
        }
        else if (o.Resume is { } saved) World = saved.World;
        else if (o.Mission is { } mission) World = mission.Create(o.Difficulty).World;
        else World = o.Net?.World ?? o.Campaign?.World ?? (Dev.Start == "stress" ? StressScene(o) : Scenario.CreateSkirmish(new SkirmishOptions
        {
            // In the sandbox, nobody plays by itself: the others only do what the player spawns.
            Slots = [.. o.Slots.Select(s => sandbox ? s with { AI = null } : s)],
            Credits = sandbox ? 50000 : o.Credits, Seed = o.Seed ?? 1,
            Map = o.Map, Size = o.Size, Fog = o.Fog && !sandbox, Raid = o.Raid, Events = o.Events && !sandbox, Terrain = o.Terrain,
            Mode = o.Rules, ZoneTarget = o.ZoneTarget, AssaultMinutes = o.AssaultMinutes, WaveStrength = o.WaveStrength,
        }));
        // The sandbox's tools are open in a game played alone, outside the campaign; a replay and a save have them as recorded.
        if (o.Replay is null && o.Resume is null) World.SandboxTools = o.Campaign is null && !o.Demo && o.Net is null && !o.Tutorial && o.Mission is null;
        // A battle of a lobby played alone can be saved: it has an id of its own, for its saves and the profile.
        if (o.Replay is null && !o.Tutorial && o.Campaign is null && !o.Demo && o.Net is null && (World.Origin is not null || World.Script is not null) && o.BattleId is null)
            Opts = o = o with { BattleId = BattleSaves.NewBattleId() };
        Sink = o.Net?.Sink ?? (o.Replay is not null ? new LocalSink<Command>(_ => Watching) : new LocalSink<Command>(c =>
        {
            var r = Commands.Apply(World, Opts.Player, c);
            tutorial?.Saw(c, r);
            Opts.Coach?.Saw(c, r);
            return r;
        }));
        // A battle of a lobby, played alone or stepped here for everyone, keeps its commands for its replay;
        // a saved one goes on with those of its save, from its start (or none, if it kept none).
        if (o.Replay is null && o.Resume is null && !o.Tutorial && o.Mission is null && o.Campaign is null && !o.Demo && (o.Net is null || o.Net.Host is not null) && Dev.Skip == 0 && Dev.Wave == 0 && Dev.End == 0
            && Dev.Start is "menu" or "battle" or "sandbox") Replays.Record(World);
        // Checking the late waves of a survival game, or its end: it begins at wave --wave, a few seconds away.
        if (Dev.Wave > 1 && World.Mode.Kind == BattleMode.Survival && o.Replay is null && o.Resume is null && (o.Net is null || o.Net.Host is not null))
        {
            World.Mode.Wave = World.Mode.Cleared = Dev.Wave - 1;
            World.Mode.NextWave = World.Time + 5;
        }
        // A campaign battle's AI plays the side facing the player; in the stress scene's campaign battle, both sides.
        if (o.Campaign is { } cb) campaignFoe = [cb.Attacker == o.Player ? cb.Defender : cb.Attacker];
        else if (Dev.Start == "stress" && Dev.FleetCap is not null && o.Net is null) campaignFoe = [.. World.Factions.Keys];
        // The player's ships use their abilities by themselves if the player wants so.
        var own = o.Demo || o.Replay is not null ? null : World.Factions.GetValueOrDefault(o.Player);
        if (own is not null) Sink.Send(new Command.SetAutoAbilities(Settings.Current.AutoAbilities));
        if (own is not null && (Settings.Current.ManualAbilities & Abilities.AllMask) is not 0 and var manual) Sink.Send(new Command.SetManualAbilities(manual));
        if (Dev.Skip > 0 && own is not null && o.Campaign is null && o.Resume is null)
        {
            // Checking a screen: both sides play ahead on the AI.
            own.AI = Worlds.NewAI(o.Difficulty);
            Steps.Run(World, Dev.Skip);
        }
        if (Dev.End > 0 && own is not null && o.Net is null) PlayToEnd(own);
        if (Dev.Zoom is float dz) Zoom = dz;
        // Each battle takes the next backdrop in turn; the menu's showcase shows that next one without taking it,
        // and --backdrop forces one without moving the turn.
        var turn = Settings.Current.BackdropTurn;
        if (!o.Demo && Dev.Backdrop is null)
        {
            Settings.Current.BackdropTurn = Backdrops.Next(turn);
            Settings.Current.Save();
        }
        backdrop = new Backdrop(Dev.Backdrop ?? Backdrops.At(turn), o.Seed ?? World.Seed, new Vector2((float)World.Width / 2, (float)World.Height / 2), clearLeft: o.Demo);
        AddChild(backdrop);
        if (!Opts.Demo) Sfx.Need(RacesAhead());
        BuildWorldView();
        camera = new Camera2D();
        worldRoot.AddChild(camera);
        camera.MakeCurrent();
        var home = (IPoint?)Worlds.StationOf(World, o.Player) ?? FleetCenter(o.Player);
        CenterOn(home.X, home.Y);
        // A saved battle comes back where the player was looking, at the nearest zoom level.
        if (o.Resume?.View is { } view && double.IsFinite(view.X) && double.IsFinite(view.Y))
        {
            CenterOn(view.X, view.Y);
            Zoom = Selection.Zooms.MinBy(z => Math.Abs(z - view.Zoom));
        }
        lens = new Render.Lens(worldRoot, backdrop);
        AddChild(lens);
        Controls = new Selection(this);
        AddChild(Controls);
        if (o.Resume is not null) Controls.Groups = new(o.Resume.View.Groups);
        Hud = new Hud(this, sandbox, o.Campaign?.Title);
        AddChild(Hud);
        if (o.Resume is not null) Resumed();
        if (Dev.NoHud) Hud.Visible = false;
        if (o.Net is not null) NetReady();
        if (o.Demo)
        {
            Hud.Visible = false;
            Hud.ProcessMode = ProcessModeEnum.Disabled;
            Controls.ProcessMode = ProcessModeEnum.Disabled;
            CenterOn(World.Width / 2, World.Height / 2);
            Watch(0);
            return;
        }
        if (Replay is not null)
        {
            // No HUD to give orders with: the replay's own bar instead.
            Hud.Visible = false;
            Hud.ProcessMode = ProcessModeEnum.Disabled;
            AddChild(new Ui.ReplayBar(this));
            return;
        }
        o.Coach?.Attach(this);
        if (o.Tutorial)
        {
            tutorial = new Ui.Tutorial(this);
            AddChild(tutorial);
        }
        if (Dev.Start == "gallery") Gallery();
        if (Dev.Start == "arms") ArmsRange();
        if (Dev.Start == "works") WorksYard();
        if (Dev.Start == "jumps") Jumps();
        if (Dev.Start is "levels" or "levels5") Levels(Dev.Start == "levels5");
        if (Dev.Start == "raid" && World.Entities.FirstOrDefault(e => e.Type == "colossus") is { } boss)
        {
            World.Fog = false;
            CenterOn(boss.X, boss.Y);
        }
        if (Dev.Start == "stress") CenterOn(World.Width / 2, World.Height / 2);
        if (Dev.Start == "stress" || Dev.Measure)
        {
            // A measured save plays at once, rather than paused as one taken up again is.
            Paused = false;
            StressProbe.Attach(this, GetViewport(), fogMask);
        }
        if (Dev.At is Vector2 at) CenterOn(at.X, at.Y);
        if (Dev.Veterans is { } which && own is not null && o.Net is null) ShowVeterans(own, which);
        if (Dev.Bombard is { } shelling && own is not null && o.Net is null) ShowBombard(own, shelling == "aim");
        // Checking the codex over a battle (--codex): from the pause menu, as a player opens it.
        if (Dev.Codex is { } codex && Dev.Start != "menu") Callable.From(() =>
        {
            Hud.PauseMenu();
            Hud.ShowCodex(Hud.PauseMenu, codex);
        }).CallDeferred();
        if (Dev.Escape) Callable.From(Hud.PauseMenu).CallDeferred();
        if (Dev.Panel is { } panel) Callable.From(() => Hud.DevPanel(panel)).CallDeferred();
    }

    // Saving (Sim/BattleSaves.cs).

    /// <summary>
    /// Whether the battle counts for the profile and the survival records: not one taken up again
    /// from earlier than it had gone, nor one whose end already counted (Profiles.ResumeBattle).
    /// </summary>
    public bool Fair { get; private set; } = true;
    /// <summary>The battle's end was shown: nothing left to save.</summary>
    bool ended;
    /// <summary>Left for a new start ("Recommencer"): no automatic save; and saved already as it was left.</summary>
    bool abandoned, leftSaved;

    /// <summary>Whether the battle can be saved now: one of a lobby played alone, undecided, the player still in it, on a run that writes saves.</summary>
    public bool CanSave => Opts.BattleId is not null && BattleSaves.CanSave(World) && !defeated && !ended && BattleStore.Writes;

    /// <summary>Whether leaving now saves the battle: one too young to be worth taking up again is let go, as its replay.</summary>
    public bool SavesOnLeaving => CanSave && World.StepCount >= ReplayStore.MinSteps;

    BattleSaveHead Head(string name = "") =>
        new(Opts.Player, Opts.BattleId!, Opts.Mode == GameMode.Sandbox, new BattleView(Center.X, Center.Y, Zoom, Controls.Groups), Ui.Menu.Version, Clock, name);

    static long Clock => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    /// <summary>What the save dialog offers to call it: "Escarmouche, Kla'ed, 23 min, 19/11/2026 14:05".</summary>
    public string DefaultSaveName() =>
        BattleSaves.DefaultName(Lang.T(Opts.Mission?.Name ?? ReplayStore.Mode(World.Origin!, Opts.Mode == GameMode.Sandbox)), World.Factions[Opts.Player].Race, World.Time, DateTimeOffset.Now);

    /// <summary>Saves the battle under the player's name for it (the Escape menu's "Sauvegarder"); false when it cannot be.</summary>
    public bool SaveAs(string name)
    {
        if (!CanSave) return false;
        var named = name.Trim().Length > 0 ? name.Trim() : DefaultSaveName();
        var id = BattleSaves.SaveAs(BattleStore.Folder, World, Head(named));
        if (id is not null) PlayerProfile.Saved(this);
        return id is not null;
    }

    /// <summary>The battle's quick save (F5), over its last one; false when it cannot be written.</summary>
    public bool QuickSave()
    {
        if (!CanSave || !BattleSaves.SaveQuick(BattleStore.Folder, World, Head())) return false;
        PlayerProfile.Saved(this);
        return true;
    }

    /// <summary>The battle's quick save as the folder has it: null with the reason none can be taken up (none yet, or unreadable).</summary>
    public BattleSaves.Slot? QuickSlot(out string? problem)
    {
        problem = null;
        if (Opts.BattleId is not { } id || Opts.Net is not null || Opts.Replay is not null)
        {
            problem = "Cette bataille ne se sauvegarde pas.";
            return null;
        }
        var slot = BattleSaves.List(BattleStore.Folder).FirstOrDefault(s => s.Id == BattleSaves.QuickId(id));
        problem = slot is null ? "Aucune sauvegarde rapide de cette bataille : F5 en fait une." : slot.Info is null ? slot.Problem : null;
        return problem is null ? slot : null;
    }

    /// <summary>
    /// The quick save taken up (F9) in place of this battle, which keeps its automatic save when leaving would have written one
    /// (SavesOnLeaving); false, with why, when it cannot be read.
    /// </summary>
    public bool QuickLoad(BattleSaves.Slot slot, out string? problem)
    {
        if (BattleSaves.Load(slot.Path, out problem) is not { } save) return false;
        Main.Instance.StartBattle(BattleOptions.FromSave(save));
        return true;
    }

    /// <summary>
    /// Leaving for the menu or the desktop, undecided: the battle's automatic save, which "Continuer"
    /// takes up. Once, whether the screen goes first or the game quits.
    /// </summary>
    public void SaveOnLeaving()
    {
        if (leftSaved || abandoned || !SavesOnLeaving) return;
        leftSaved = true;
        if (BattleSaves.SaveAuto(BattleStore.Folder, World, Head())) PlayerProfile.Saved(this);
        else GD.PushWarning("Sauvegarde automatique de la bataille impossible");
    }

    /// <summary>The battle's end is shown (won, lost, or out of it): it no longer saves, and its automatic save goes.</summary>
    public void Ended()
    {
        if (ended) return;
        ended = true;
        if (Opts.BattleId is { } id && BattleStore.Writes) BattleSaves.DeleteAuto(BattleStore.Folder, id);
    }

    /// <summary>
    /// A saved battle taken up again: paused, for the player to find their bearings; and told when it
    /// no longer counts for the profile.
    /// </summary>
    void Resumed()
    {
        Fair = PlayerProfile.Resumed(this);
        Paused = true;
        Hud.RefreshModes();
        Hud.Toast("Bataille reprise, en pause");
        if (!Fair) Hud.Toast("Reprise en arrière : la bataille ne compte plus pour le profil");
    }

    /// <summary>
    /// --veterans: a fleet for the player beside their station, as the reserve would bring it (a skirmish
    /// begins with none), its first three promoted to ranks 3, 2 and 1, the first two with the news of it
    /// (ring, label, toast), the second a third of the way to the next; three frigates wait in the reserve, two of
    /// them veterans, as a campaign fleet's would. Then the fleet selected ("one": the elite alone; "1",
    /// "2", "3": the ship of that rank), holding, on a patrol with a move queued after it; "rescue": the elite
    /// shot down at once, its crew's pod selected on its way home (Rescues.cs). A dev run's look at what the
    /// selection panel, the field and the reserve show of veterans.
    /// </summary>
    void ShowVeterans(FactionState own, string which)
    {
        own.AI = null;
        var ships = World.Entities.Where(e => e.Side == Opts.Player && e.Kind == EntityKind.Ship && !e.Launched).ToList();
        if (ships.Count == 0 && Worlds.StationOf(World, Opts.Player) is { } station)
        {
            var toward = Math.Atan2(World.Height / 2 - station.Y, World.Width / 2 - station.X);
            ShipClass[] fleet = which == "fleet"
                ? [ShipClass.Frigate, ShipClass.Battlecruiser, ShipClass.Titan, ShipClass.Support, ShipClass.Corvette, ShipClass.Corvette, ShipClass.Artillery, ShipClass.Artillery, ShipClass.Rammer]
                : [ShipClass.Frigate, ShipClass.Battlecruiser, ShipClass.Frigate, ShipClass.Bulwark, ShipClass.Support];
            var offsets = Movement.FormationOffsets(fleet.Length, 150);
            for (var i = 0; i < fleet.Length; i++)
            {
                var (x, y) = (station.X + Math.Cos(toward) * 650 + offsets[i].X, station.Y + Math.Sin(toward) * 650 + offsets[i].Y);
                ships.Add(Worlds.SpawnShip(World, Opts.Player, fleet[i], x, y, toward));
            }
            for (var i = 0; i < 3; i++) own.Reserve.Add(new ReserveShip(ShipClass.Frigate));
            own.ReserveRanks.Add(ShipClass.Frigate, 2);
            own.ReserveRanks.Add(ShipClass.Frigate, 1);
        }
        if (ships.Count == 0) return;
        for (var i = 0; i < Math.Min(3, ships.Count); i++) Veterans.Promote(World, ships[i], 3 - i, news: i < 2);
        if (ships.Count > 1) ships[1].Xp += (Veterans.Needed(ships[1].Size, 3) - Veterans.Needed(ships[1].Size, 2)) / 3;
        if (which == "rescue")
        {
            ships[0].Hull = 0;
            Worlds.RemoveDead(World);
            Selected.Clear();
            foreach (var pod in World.Entities.Where(e => e.Pod && e.Side == Opts.Player))
            {
                Selected.Add(pod.Id);
                CenterOn(pod.X - 150, pod.Y);
            }
            return;
        }
        var pick = which switch
        {
            "one" => ships.Take(1).ToList(),
            "1" or "2" or "3" => ships.Where(s => s.Rank == which[0] - '0').Take(1).ToList(),
            _ => ships,
        };
        if (pick.Count == 0) return;
        Selected.Clear();
        foreach (var s in pick) Selected.Add(s.Id);
        var ids = pick.Select(s => s.Id).ToArray();
        var c = new Point(pick.Average(s => s.X), pick.Average(s => s.Y));
        var ahead = c.X < World.Width / 2 ? 700 : -700;
        Sink.Send(new Command.SetStance(ids, Stance.Hold));
        Sink.Send(new Command.Patrol(ids, [new Point(c.X + ahead, c.Y), new Point(c.X + ahead, c.Y + 450)]));
        Sink.Send(new Command.Move(ids, c.X, c.Y - 350, Queued: true));
        CenterOn(c.X + ahead / 4.0, c.Y + 100);
    }

    /// <summary>
    /// --bombard: three siege guns of the player's within 1 300 of the foe's station, out of sight of it in the fog,
    /// selected, shelling it blind, played ahead to a shell about to burst in the fog and two more on their way.
    /// With aim, the order being aimed instead, the pointer past their reach.
    /// </summary>
    void ShowBombard(FactionState own, bool aim)
    {
        own.AI = null;
        var foe = World.Entities.FirstOrDefault(e => e.Type == "station" && Worlds.Foes(World, e.Side, Opts.Player));
        if (Worlds.StationOf(World, Opts.Player) is not { } home || foe is null) return;
        var (dx, dy) = (home.X - foe.X, home.Y - foe.Y);
        var len = Math.Sqrt(dx * dx + dy * dy);
        (dx, dy) = (dx / len, dy / len);
        var reach = Ships.Defs[ShipClass.Artillery].AreaRange;
        var guns = new List<Entity>();
        for (var i = 0; i < 3; i++)
        {
            var side = (i - 1) * 110.0;
            guns.Add(Worlds.SpawnShip(World, Opts.Player, ShipClass.Artillery, foe.X + dx * (reach - 40) - dy * side, foe.Y + dy * (reach - 40) + dx * side, Math.Atan2(-dy, -dx)));
        }
        Selected.Clear();
        foreach (var g in guns) Selected.Add(g.Id);
        // The guns and their spot in the room right of the selection panel, at the bottom left.
        void Frame(double x, double y)
        {
            if (Dev.At is null) CenterOn((guns.Average(g => g.X) + x) / 2 - 120 / Zoom, (guns.Average(g => g.Y) + y) / 2 + 20 / Zoom);
        }
        if (aim)
        {
            Controls.SetMode(new BombardMode());
            Controls.Hover = new Vector2((float)(foe.X - dx * 300 + dy * 200), (float)(foe.Y - dy * 300 - dx * 200));
            Frame(Controls.Hover.X, Controls.Hover.Y);
            return;
        }
        Sink.Send(new Command.Bombard([.. guns.Select(g => g.Id)], foe.X, foe.Y));
        // Played ahead to a shell about to burst and two on their way, still in the guns' sight.
        var flight = (reach - 40) / Ships.Defs[ShipClass.Artillery].Weapons[0].ProjectileSpeed - 0.6;
        for (var i = 0; i < guns.Count; i++) guns[i].Weapons[0].Cooldown = i == 0 ? 0 : flight - 0.4 - (i - 1) * 0.9;
        Steps.Run(World, flight);
        Frame(foe.X, foe.Y);
    }

    public override void _ExitTree()
    {
        StressProbe.Detach();
        if (World is not null) SaveOnLeaving();
        PlayerProfile.Flush(leaving: true);
        // The beams' hum goes with the battle.
        if (!Opts.Demo) Sfx.StopHum();
        // The battle's replay, as it stands when the player leaves it; a saved battle's, from its start.
        if (World?.Log is not null && Replays.Of(World, Opts.Player, Ui.Menu.Version, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), Opts.Mode == GameMode.Sandbox) is { } replay)
            ReplayStore.Save(replay, Opts.BattleId);
        // Left to the menu, the tutorial's galaxy goes with its battle: the card may be gone already.
        if (Opts.Coach is { } coach && IsInstanceValid(coach)) coach.Detach(this);
        if (Opts.Net is not { } net || net.Screen != this) return;
        net.Screen = null;
        // A campaign battle over the network: the session stops showing it here.
        if (Opts.Campaign is not null) net.Session.LeftFront(net);
    }

    Entity Dress(Entity e, Faction race)
    {
        e.Race = race;
        foreach (var part in World.Entities.Where(p => p.ParentId == e.Id)) {
            part.Race = race;
            if (part.Type == Arms.Part && Arms.SlotOf(race, e.Cls) is { } slot) {
                (part.Ox, part.Oy, part.Radius) = (slot.X, slot.Y, slot.Radius!.Value);
                var (c, d) = (Math.Cos(e.Angle), Math.Sin(e.Angle));
                (part.X, part.Y) = (e.X + slot.X * c - slot.Y * d, e.Y + slot.X * d + slot.Y * c);
            }
        }
        if (e.Kind == EntityKind.Ship && Arms.AbilityOf(race, e.Cls) is AbilityId arm) foreach (var a in e.Abilities) if (Arms.Is(a.Id)) a.Id = arm;
        return e;
    }

    /// <summary>Checking the looks: one ship of each class per faction, the neutral Errants last, platforms at each level, a lab, a star lance charging; paused.</summary>
    void Gallery()
    {
        // Rows as far apart as the longest hull, bow up.
        var rowGap = Ships.All.Max(c => Ships.Defs[c].Radius) * 2.6;
        var y = 200 + rowGap / 2;
        foreach (var f in Factions.All.Append(Faction.Errant))
        {
            var side = Commands.SeatFor(World, f) ?? Opts.Player;
            var x = 400.0;
            foreach (var c in Ships.All)
            {
                // Bow up: a long hull takes the room of its girth across, and its length down the row.
                var r = Ships.Defs[c].Beam > 0 ? Ships.Defs[c].Beam * 1.3 : Ships.Defs[c].Radius;
                x += r + 40;
                Dress(Worlds.SpawnShip(World, side, c, x, y, -Math.PI / 2), f);
                x += r + 40;
            }
            y += rowGap;
        }
        // Each race's stations, levels 1 to 4 with their parts, then each of its buildings at each of its levels.
        foreach (var f in Factions.All.Append(Faction.Errant))
        {
            var side = Commands.SeatFor(World, f) ?? Opts.Player;
            var x = 300.0;
            for (var level = 1; level <= Station.Levels.Count; level++)
            {
                x += 190;
                Dress(Worlds.SpawnStation(World, side, x, y, level), f);
                x += 190;
            }
            foreach (var type in Buildables.All)
            {
                var def = Buildables.Defs[type];
                if (!Buildables.Builds(f, type)) continue;
                for (var level = 1; level <= 1 + (def.Tiers?.Count ?? 0); level++)
                {
                    x += def.Radius + 45;
                    var b = Dress(Worlds.SpawnStructure(World, side, type, x, y), f);
                    for (var t = 1; t < level; t++) Structures.ApplyTier(World, b);
                    if (type == BuildableType.StarLance) b.Abilities[0].Cooldown *= 0.4;
                    x += def.Radius + 45;
                }
            }
            y += 420;
        }
        World.Fog = false;
        Paused = true;
        CenterOn(1700, 1150);
    }

    void ArmsRange()
    {
        World.Fog = false;
        var me = Opts.Player;
        var foe = World.Factions.Keys.First(s => Worlds.Foes(World, s, me));
        foreach (var f in World.Factions.Values) f.AutoAbilities = false;
        var cls = Dev.Zoom is < 0.5f ? ShipClass.Colossus : ShipClass.Titan;
        for (var i = 0; i < Factions.All.Count; i++)
        {
            var race = Factions.All[i];
            var (x, y) = (1400.0 + i % 2 * 1900, 500.0 + i / 2 * 760);
            var ship = Dress(Worlds.SpawnShip(World, me, cls, x, y), race);
            var target = Worlds.SpawnShip(World, foe, ShipClass.Dreadnought, x + 780, y + 60, Math.PI);
            Worlds.SpawnShip(World, foe, ShipClass.Battlecruiser, x + 900, y - 130, Math.PI);
            Worlds.SpawnShip(World, foe, ShipClass.Frigate, x + 1000, y + 130, Math.PI);
            foreach (var e in World.Entities) if (e.Kind != EntityKind.Structure && World.Entities.Get(e.ParentId)?.Kind != EntityKind.Structure) (e.Weapons, e.Hangar, e.Stance) = ([], null, Stance.Hold);
            AbilitySystem.UseAbility(World, ship, Arms.For(race)!.Value, new Aim(target.X, target.Y, target.Id));
            foreach (var e in World.Entities) if (ArmSystem.OfWing(e)) (e.Race, e.CarrierId) = (race, null);
            Movement.IssueMove(World, World.Entities.Where(ArmSystem.OfWing).Select(e => e.Id).ToArray(), target.X, target.Y, true);
        }
        CenterOn(1850, 880);
    }

    void WorksYard()
    {
        World.Fog = false;
        BuildableType[] types = [BuildableType.Lab, BuildableType.Platform, BuildableType.IonCannon];
        for (var i = 0; i < Factions.All.Count; i++)
        {
            var race = Factions.All[i];
            var (x, y) = (900.0 + i % 4 * 400, 700.0 + i / 4 * 420);
            Dress(Worlds.SpawnStructure(World, Opts.Player, BuildableType.Outpost, x, y), race);
            for (var n = 0; n < types.Length; n++)
            {
                var type = n == 2 && Factions.Trait(race).Building is BuildableType own ? own : types[n];
                var a = (n * 120 - 60) * Math.PI / 180;
                var site = Dress(Worlds.SpawnStructure(World, Opts.Player, type, x + Math.Cos(a) * 140, y + Math.Sin(a) * 140, false), race);
                site.BuildTime = 24 + n * 4;
            }
        }
        CenterOn(1500, 910);
    }

    /// <summary>
    /// --start=jumps: ships of the reserve on their way at each stage of their jump, from the line's
    /// to a leviathan, one about to come out among craft, and a dreadnought in hand under the
    /// pointer, with where it may come.
    /// </summary>
    void Jumps()
    {
        World.Fog = false;
        var me = Opts.Player;
        var station = Worlds.StationOf(World, me)!;
        var f = World.Factions[me];
        var dx = (double)Math.Sign(World.Width / 2 - station.X);
        var (x0, y0) = (station.X, station.Y);
        (ShipClass Cls, double X, double Y, double Left)[] calls =
        [
            (ShipClass.Battlecruiser, x0 + dx * 450, y0 - 420, 2.6), (ShipClass.Carrier, x0 + dx * 820, y0 - 330, 1.0),
            (ShipClass.Leviathan, x0 + dx * 620, y0 + 60, 4.5), (ShipClass.Dreadnought, x0 + dx * 380, y0 + 480, 1.6),
        ];
        foreach (var (cls, x, y, left) in calls)
        {
            f.Reserve.Add(new ReserveShip(cls));
            if (!Reserves.Deploy(World, me, new ReserveShip(cls), x, y).Ok) continue;
            World.Jumps[^1].Left = left;
        }
        // Craft where the dreadnought comes out: thrown aside.
        for (var i = 0; i < 6; i++) Worlds.SpawnShip(World, me, ShipClass.Fighter, x0 + dx * 380 + Math.Cos(i) * 90, y0 + 480 + Math.Sin(i) * 90, i);
        f.Reserve.Add(new ReserveShip(ShipClass.Dreadnought));
        Controls.ArmDeploy(new ReserveShip(ShipClass.Dreadnought));
        Controls.Hover = new Vector2((float)(x0 + dx * 900), (float)(y0 + 420));
        CenterOn(x0 + dx * 560, y0 + 40);
    }

    /// <summary>
    /// --start=levels: the structures' levels at a glance. The player's station at level 3, its
    /// doctrine still to pick and its fourth level under way; a platform, a mine, a laboratory, a
    /// repair dock, an ion cannon and an outpost at each of their levels and one of each going up, a
    /// platform taking its next, and the platforms and mines selected (the group's upgrade). --start=levels5: the citadel instead, a
    /// fortress, its siege shield up.
    /// </summary>
    void Levels(bool citadel)
    {
        World.Fog = false;
        var me = Opts.Player;
        var f = World.Factions[me];
        var station = Worlds.StationOf(World, me)!;
        f.Credits = 100000;
        // Levels at once: each upgrade queued, then done on the spot.
        for (var level = station.Level; level < (citadel ? Station.Levels.Count : 3); level++)
        {
            Structures.EnqueueUpgrade(World, me);
            f.BuildQueue[^1].Remaining = 0;
            Structures.UpdateProduction(World, 0.01);
        }
        if (citadel)
        {
            Structures.ChooseDoctrine(World, me, StationDoctrine.Fortress);
            if (station.Abilities.Find(a => a.Id == Station.SiegeAbility) is { } siege) siege.Active = Abilities.Defs[siege.Id].Duration;
        }
        else
        {
            Structures.EnqueueUpgrade(World, me);
            f.BuildQueue[^1].Remaining = f.BuildQueue[^1].Total * 0.45;
        }
        var dx = (double)Math.Sign(World.Width / 2 - station.X);
        var (x0, y0) = (station.X + dx * 300, station.Y - 260);
        var row = 0;
        foreach (var type in new[] { BuildableType.Platform, BuildableType.Mine, BuildableType.Lab, BuildableType.RepairDock, BuildableType.IonCannon, BuildableType.Outpost }.Concat(Factions.Trait(f.Race).Building is BuildableType own ? [own] : []))
        {
            var levels = 1 + (Buildables.Defs[type].Tiers?.Count ?? 0);
            for (var level = 1; level <= levels; level++)
            {
                var b = Worlds.SpawnStructure(World, me, type, x0 + dx * (level - 1) * 95, y0 + row * 95);
                for (var t = 1; t < level; t++) Structures.ApplyTier(World, b);
                if (type is BuildableType.Platform or BuildableType.Mine && level < levels) Selected.Add(b.Id);
            }
            // One more of each, going up.
            Worlds.SpawnStructure(World, me, type, x0 + dx * 4 * 95, y0 + row * 95, false).Build = 0.3 + 0.1 * row;
            row++;
        }
        // A platform taking its second level, halfway.
        var busy = World.Entities.First(e => e.Side == me && e.Type == "platform" && e.Level == 1);
        Structures.UpgradeStructure(World, me, busy.Id);
        f.BuildQueue[^1].Remaining = f.BuildQueue[^1].Total * 0.5;
        Selected.Remove(busy.Id);
        CenterOn(station.X + dx * 300, station.Y);
    }

    /// <summary>--start=stress: the three fleets' scene, or with --fleet-cap a campaign battle of more than a thousand ships under that cap.</summary>
    static World StressScene(BattleOptions o) =>
        Dev.FleetCap is null ? Stress.Create(o.Seed ?? 7, o.Terrain) : Stress.Planet(o.Seed ?? 7, Dev.FleetCapPoints);

    Point FleetCenter(Side side)
    {
        var ships = World.Entities.Where(e => e.Side == side).ToList();
        if (ships.Count > 0) return new Point(ships.Average(e => e.X), ships.Average(e => e.Y));
        // A campaign attacker still in hyperspace: where it comes in.
        var jumps = World.Jumps.Where(j => j.Side == side).ToList();
        if (jumps.Count > 0) return new Point(jumps.Average(j => j.X), jumps.Average(j => j.Y));
        return new Point(World.Width / 2, World.Height / 2);
    }

    public override void _Process(double delta)
    {
        var probe = StressProbe.Current;
        probe?.Frame();
        var whole = StressProbe.Start();
        var t = StressProbe.Start();
        // A player's replica of a battle over the network is never stepped: snapshots bring it up
        // to date; nor is a campaign battle on its host, which the session steps.
        if (!Paused && (Opts.Net is null || Opts.Net.Host is not null))
        {
            // Measuring: one step a frame whatever the frame rate, so that every run shows the same battle.
            acc += probe is not null ? Steps.Step : Math.Min(delta, 0.1) * Speed;
            var n = 0;
            while (acc >= Steps.Step && n < MaxStepsPerFrame)
            {
                Opts.Net?.Host?.BeforeStep();
                if (Replay is { } replaying)
                {
                    if (replaying.Over) break;
                    replaying.Step();
                }
                else Steps.StepWorld(World);
                if (campaignFoe.Count > 0) Sim.Battle.UpdateBattleAI(World, campaignFoe, Steps.Step);
                if (Opts.Demo && World.Time >= nextSteer) Steer();
                acc -= Steps.Step;
                n++;
            }
            // Too slow to keep up, or at the end of a replay: drop the backlog rather than spiral.
            if (n == MaxStepsPerFrame || Replay?.Over == true) acc = 0;
        }
        if (Replay is { } seeking && seekTo > World.StepCount) seeking.SkipTo(Math.Min(seekTo, World.StepCount + SeekStepsPerFrame));
        if (Opts.Net is not null) NetFrame(delta);
        StressProbe.Stop("sim", t);
        CheckCampaignEnd();
        if (Opts.Demo) Watch(delta);
        else Controls.Tick(delta * 1000);
        probe?.Hold();
        ClampCamera();
        t = StressProbe.Start();
        // What counts for the player's profile, before the events go.
        PlayerProfile.Watch(this);
        ConsumeEvents();
        StressProbe.Stop("events", t);
        t = StressProbe.Start();
        StartFlow(delta);
        SyncViews(delta);
        SyncWorks();
        SyncShields();
        SyncAbilities(delta);
        SyncStrikes(delta);
        SyncSummons(delta);
        StressProbe.Stop("views", t);
        t = StressProbe.Start();
        SyncShots();
        SyncFumes();
        StressProbe.Stop("shots", t);
        TickRifts();
        RedrawLayers();
        t = StressProbe.Start();
        backdrop.Sync(Center, Zoom);
        StressProbe.Stop("backdrop", t);
        t = StressProbe.Start();
        if (!Opts.Demo && Replay is null) Hud.Tick(delta * 1000);
        StressProbe.Stop("hud", t);
        StressProbe.Stop("battle process", whole);
    }

    // The menu's backdrop.

    /// <summary>Screen width on the left that the menu covers: the fight is framed in the rest.</summary>
    public float DemoInset;
    /// <summary>Set when the showcase fight is over, a few seconds after one side is left (or after too long).</summary>
    public bool DemoOver { get; private set; }
    double nextSteer, lastStanding = double.MaxValue;
    /// <summary>In a campaign battle, the side the AI plays.</summary>
    IReadOnlyList<Side> campaignFoe = [];

    /// <summary>Every two seconds: the idle ships back into the fight, and is it over?</summary>
    void Steer()
    {
        nextSteer = World.Time + 2;
        Showcase.Steer(World);
        if (Showcase.Standing(World) > 1) lastStanding = World.Time;
        else if (lastStanding == double.MaxValue) lastStanding = World.Time;
        DemoOver = World.Time - lastStanding > 5 || World.Time > 200;
    }

    /// <summary>The camera drifts to where the ships are and zooms to take them in, beside the menu.</summary>
    void Watch(double delta)
    {
        double sx = 0, sy = 0;
        var n = 0;
        foreach (var e in World.Entities)
        {
            if (e.Kind != EntityKind.Ship) continue;
            sx += e.X;
            sy += e.Y;
            n++;
        }
        if (n == 0) return;
        var mid = new Vector2((float)(sx / n), (float)(sy / n));
        // The spread of the ships near the middle: stragglers far off do not widen the view.
        float x0 = mid.X, x1 = mid.X, y0 = mid.Y, y1 = mid.Y;
        foreach (var e in World.Entities)
        {
            if (e.Kind != EntityKind.Ship || Math.Abs(e.X - mid.X) > 1400 || Math.Abs(e.Y - mid.Y) > 1000) continue;
            x0 = Math.Min(x0, (float)e.X);
            x1 = Math.Max(x1, (float)e.X);
            y0 = Math.Min(y0, (float)e.Y);
            y1 = Math.Max(y1, (float)e.Y);
        }
        var free = new Vector2(Math.Max(320, ScreenSize.X - DemoInset), ScreenSize.Y);
        var want = Math.Clamp(Math.Min(free.X / (x1 - x0 + 500), free.Y / (y1 - y0 + 400)), 0.6f, 1.1f);
        var mid2 = new Vector2((x0 + x1) / 2, (y0 + y1) / 2);
        // Slow, as a camera that follows the action rather than jumps to it; at once the first time.
        var k = delta <= 0 ? 1f : 1 - (float)Math.Exp(-delta * 0.5);
        Zoom += (want - Zoom) * k;
        var target = mid2 - new Vector2(DemoInset / 2 / Zoom, 0);
        Center += (target - Center) * (delta <= 0 ? 1f : 1 - (float)Math.Exp(-delta * 0.8));
    }

    // Camera.

    public Vector2 ScreenSize => GetViewport().GetVisibleRect().Size;

    public void CenterOn(double x, double y) => Center = new Vector2((float)x, (float)y);

    /// <summary>Keeps the view over the map and its margin, as Phaser's camera bounds do.</summary>
    void ClampCamera()
    {
        var size = ScreenSize / Zoom;
        float Clamp(float c, double from, double length, float view)
        {
            var lo = (float)from + view / 2;
            var hi = (float)(from + length) - view / 2;
            // A view wider than the map and its margin sits over its middle.
            return hi < lo ? (lo + hi) / 2 : Math.Clamp(c, lo, hi);
        }
        Center = new Vector2(
            Clamp(Center.X, -Margin, World.Width + 2 * Margin, size.X),
            Clamp(Center.Y, -Margin, World.Height + 2 * Margin, size.Y));
        camera.Position = Center;
        camera.Zoom = new Vector2(Zoom, Zoom);
        var shake = Now < shakeUntil ? shakeIntensity * (shakeFades ? (shakeUntil - Now) / shakeFor : 1) : 0;
        camera.Offset = shake > 0
            ? new Vector2((float)((random.NextDouble() - 0.5) * 2 * shake * ScreenSize.X), (float)((random.NextDouble() - 0.5) * 2 * shake * ScreenSize.Y)) / Zoom
            : Vector2.Zero;
    }

    void Shake(double ms, double intensity, bool fades = false)
    {
        if (Settings.Current.ReduceMotion) return;
        shakeUntil = Now + ms;
        (shakeFor, shakeIntensity, shakeFades) = (ms, intensity, fades);
    }

    /// <summary>The world point under a screen point.</summary>
    Vector2 ScreenPoint(Vector2 world) => (world - Center) * Zoom + ScreenSize / 2;

    public Vector2 WorldPoint(Vector2 screen) => Center + (screen - ScreenSize / 2) / Zoom;

    /// <summary>The world rectangle on screen this frame.</summary>
    public Rect2 ViewRect()
    {
        var size = ScreenSize / Zoom;
        return new Rect2(Center - size / 2, size);
    }

    public bool OnScreen(double x, double y) => ViewRect().HasPoint(new Vector2((float)x, (float)y));

    // Game flow.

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
        // A battle over the network goes at ×1, for everyone.
        if (Opts.Net is not null) return;
        Speed = speed;
        Paused = false;
        Hud.RefreshModes();
    }

    /// <summary>Starts the battle again, on the same map or on a new one: a new battle, the one left unsaved.</summary>
    public void Restart(bool newMap = false)
    {
        abandoned = true;
        Main.Instance.StartBattle((newMap ? Opts with { Seed = random.Next(1, 1_000_000_000) } : Opts) with { Resume = null, BattleId = null });
    }

    /// <summary>Back to the menu; over the network, out of the game (a player's side goes to the AI, a host closes it).</summary>
    public void ToMenu()
    {
        Opts.Net?.Session.Leave();
        Main.Instance.ShowMenu();
    }

    void CheckCampaignEnd()
    {
        var c = Opts.Campaign;
        if (c is null || result is not null) return;
        // Warn before a battle where nobody hits anything ends on its own.
        var quiet = World.Time - World.LastDamage;
        if (quiet > Sim.Battle.Stalemate - 30 && !stalemateWarned)
        {
            stalemateWarned = true;
            Hud.Toast("Aucun tir depuis longtemps : dans 30 s, l'attaquant se replie");
        }
        else if (quiet < Sim.Battle.Stalemate - 30) stalemateWarned = false;
        // Over the network, the host decides, and says so (CampaignOver): a replica does not hold enough to judge.
        if (Opts.Net is not null || Sim.Battle.Outcome(World, c.Attacker, c.Defender) is not BattleResult r) return;
        result = r;
        var winner = r == BattleResult.Attacker ? c.Attacker : c.Defender;
        Hud.ShowBattleEnd(winner == Opts.Player, ReturnToGalaxy, toll: Main.Instance.CampaignToll(c.BattleId, r));
    }

    /// <summary>Leaves a campaign battle to play on by itself, back on the galaxy map.</summary>
    public void Delegate()
    {
        if (Opts.Campaign is not CampaignBattle c || result is not null) return;
        Main.Instance.DelegateCampaignBattle(c.BattleId);
    }

    /// <summary>The attacker can fall back: its surviving ships return to the planet they came from.</summary>
    public void Retreat()
    {
        if (Opts.Campaign is not CampaignBattle { NoRetreat: false } c || c.Attacker != Opts.Player || result is not null) return;
        result = BattleResult.Retreat;
        Main.Instance.RetreatCampaignBattle(c.BattleId);
    }

    /// <summary>
    /// Why the player cannot give up this battle now, or null: not a campaign battle (its attacker retreats), a replay, the
    /// tutorial, the sandbox, a battle one only watches, one that is decided, a side with nothing left.
    /// </summary>
    public string? SurrenderOff =>
        Opts.Campaign is not null ? "En campagne, l'attaquant bat en retraite."
        : Replay is not null || Opts.Demo || Opts.Tutorial || Opts.Mission is not null ? "Pas dans cette bataille."
        : Opts.Mode == GameMode.Sandbox ? "Pas en bac à sable."
        : Opts.Net is { Watching: true } ? "Tu regardes cette bataille."
        : World.Winner is not null ? "La bataille est décidée."
        : defeated || !World.Entities.Any(e => e.Side == Opts.Player) ? "Ton camp n'a plus rien."
        : null;

    /// <summary>
    /// The player's side gives up: all it has is lost, and the battle ends as its mode says (Sim/Surrender.cs). Alone, the game
    /// runs on so that the step that follows decides it; over the network, the host tells everyone.
    /// </summary>
    public void Surrender()
    {
        if (SurrenderOff is not null) return;
        var r = Sink.Send(new Command.Surrender());
        if (!r.Ok)
        {
            Hud.Toast(r.Reason);
            return;
        }
        GaveUp = true;
        if (Opts.Net?.Host is not null) Opts.Net.Session.GaveUp();
        else Hud.Toast("Tu as abandonné la bataille");
        if (Opts.Net is null && Paused) TogglePause();
    }

    void ReturnToGalaxy() => Main.Instance.FinishCampaignBattle(Opts.Campaign!.BattleId, result!.Value);

    /// <summary>
    /// Checking the end screen (--end=SECONDS): the battle played ahead, every side on the AI, until
    /// decided or that old, then its end once the view is up. A campaign battle's end opens only once
    /// decided, as it would (CheckCampaignEnd): before that, there is no way back to the galaxy.
    /// </summary>
    void PlayToEnd(FactionState own)
    {
        if (Opts.Campaign is { } c)
        {
            while (World.Time < Dev.End && Sim.Battle.Outcome(World, c.Attacker, c.Defender) is null)
            {
                Steps.StepWorld(World);
                Sim.Battle.UpdateBattleAI(World, [c.Attacker, c.Defender], Steps.Step);
            }
        }
        else
        {
            own.AI = Worlds.NewAI(Opts.Difficulty);
            while (World.Time < Dev.End && World.Winner is null) Steps.StepWorld(World);
        }
        World.Events.Clear();
        if (Opts.Campaign is null) Callable.From(() => Hud.ShowEnd(World.Winner is Side w && Worlds.Allies(World, w, Opts.Player))).CallDeferred();
    }

    /// <summary>Whether the player sees this entity right now (always true for their own).</summary>
    public bool CanSee(Entity e) => Reveal || Vision.IsVisible(World, Opts.Player, e);

    /// <summary>Whether the player's side sees this spot: an eye of its own or of an ally's on it, or no fog.</summary>
    public bool InSight(double x, double y)
    {
        if (Reveal || !World.Fog) return true;
        foreach (var e in World.Entities)
        {
            if (!Worlds.Allies(World, e.Side, Opts.Player)) continue;
            var r = Vision.VisionOf(e);
            if (r > 0 && (e.X - x) * (e.X - x) + (e.Y - y) * (e.Y - y) <= r * r) return true;
        }
        return false;
    }

    /// <summary>A replay watched through a side's eyes, or (null) with no fog at all. The world's own fog, which the battle plays by, is left alone.</summary>
    public void ViewAs(Side? side)
    {
        Reveal = side is null;
        if (side is { } s) Opts = Opts with { Player = s };
    }

    /// <summary>A replay jumps `seconds` ahead, played out fast without its explosions and sounds.</summary>
    public void SeekBy(double seconds)
    {
        if (Replay is null) return;
        seekTo = Math.Max(seekTo, World.StepCount) + (long)Math.Round(seconds / Steps.Step);
    }

    /// <summary>
    /// A replay jumps to `seconds` from its start, whatever jump was under way. Ahead, it plays out
    /// fast from where it stands; back, it replays from the beginning, fast, since a step cannot be
    /// undone. Selection and Hud read World live, so the fresh player's world takes over cleanly.
    /// </summary>
    public void SeekTo(double seconds)
    {
        if (Replay is null) return;
        var target = Math.Clamp((long)Math.Round(seconds / Steps.Step), 0, Replay.Replay.Length);
        if (target < World.StepCount)
        {
            Replay = new ReplayPlayer(Replay.Replay);
            World = Replay.World;
            Selected.Clear();
            // Shots are heard once by id (SyncShots): the fresh world's come again with lower ones.
            lastShot = 0;
            // Ids start again too: the old world's arrivals, rifts and shield hits would show on other ships.
            arrivals.Clear();
            rifts.Clear();
            ClearShields();
            ClearAbilityFx();
            ClearBurnFx();
            ClearStrikeFx();
            ClearSummonFx();
        }
        seekTo = target;
    }

    /// <summary>Still jumping ahead in a replay.</summary>
    public bool Seeking => Replay is not null && seekTo > World.StepCount && !Replay.Over;

    // Events of the step: explosions, hits, alerts, sounds.

    void ConsumeEvents()
    {
        var w = World;
        foreach (var ev in w.Events)
        {
            switch (ev)
            {
                case Destroyed d:
                    // What an ability summoned and whose time is up goes quietly (BattleScreen.Summons.cs).
                    if (Faded(d)) break;
                    Explode(d.Id, d.X, d.Y, d.Radius);
                    Play(d.Radius >= 50 ? Sound.BigExplosion : Sound.Explosion, d.X, d.Y, Math.Min(1, 0.4 + d.Radius / 60));
                    // A part lost is no news of its own: a ship's would raise nine alerts as it dies, and a
                    // station under fire already says so (UnderFire).
                    if (!GaveUp && d.Side == Opts.Player && d.Kind == EntityKind.Structure) Alert($"Perte : {Names.TypeName(d.EntityType)}", d.X, d.Y, true);
                    // Out of a free-for-all before it ends, with no ally left holding a station (or in
                    // regicide, a flagship), or out by one's own choice (allies fight on): say so now, the others may fight on for long.
                    if (d.EntityType == "station" && d.Side == Opts.Player && Opts.Campaign is null && Opts.Mission is null && Replay is null && w.Winner is null && !defeated && (GaveUp || Modes.Out(w, Opts.Player)))
                    {
                        defeated = true;
                        Hud.ShowEnd(false);
                    }
                    // A pod lost has its own toast (CrewNews).
                    else if (!GaveUp && d.Side == Opts.Player && d.Kind != EntityKind.Hardpoint && d.EntityType != Ids.Of(ShipClass.EscapePod) && !OnScreen(d.X, d.Y)) Alert($"Perte : {Names.TypeName(d.EntityType)}", d.X, d.Y);
                    break;
                case Hit h:
                    Impact(h.X, h.Y, h.TargetId, h.ShieldId is not null);
                    if (h.ShieldId is int sid) ShieldHit(sid, h.X, h.Y, h.Kind);
                    Play(h.ShieldId is not null ? Sound.Shield : Sound.Hit, h.X, h.Y, 0.6);
                    if (h.Side == Opts.Player) UnderFire(h.TargetId, h.X, h.Y);
                    break;
                case Collided c:
                    Clash(c);
                    break;
                case Intercepted i:
                    Blast(i.X, i.Y, 5, shards: false);
                    Play(Sound.Intercept, i.X, i.Y, 0.5);
                    break;
                case RaidWon rw:
                    var tech = rw.Tech is TechId t ? $", {Techs.Defs[t].Name} niveau {World.Factions[rw.Side].Research[t]}" : "";
                    if (rw.Side == Opts.Player)
                    {
                        Hud.Toast($"Colosse abattu : +{rw.Credits:0} crédits{tech}");
                        Sfx.Play(Sound.Horn);
                    }
                    else Hud.Toast($"Les {Factions.Defs[Worlds.RaceOf(w, rw.Side)].Name} ont abattu le Colosse");
                    break;
                case Delivered dl:
                    // Every ship comes from the reserve, out of hyperspace.
                    if (w.Entities.Get(dl.Id) is { } come && (CanSee(come) || come.Side == Opts.Player)) Hyperspace(come);
                    break;
                case Built b:
                    var built = w.Entities.Get(b.Id);
                    if (built?.Side == Opts.Player)
                    {
                        Hud.Toast(built.Type == "starLance" ? "Lance stellaire en service : elle charge" : "Construction terminée");
                        Sfx.Play(Sound.Built);
                    }
                    // Everyone hears of a star lance, wherever it stands.
                    else if (built?.Type == "starLance" && !Opts.Demo)
                    {
                        Hud.Toast($"Les {Factions.Defs[built.Race].Name} ont mis en service une Lance stellaire");
                        Sfx.Play(Sound.Alert);
                    }
                    break;
                // The same, on a replica that does not see the lance.
                case LanceOnline lo:
                    Hud.Toast($"Les {Factions.Defs[Worlds.RaceOf(w, lo.Side)].Name} ont mis en service une Lance stellaire");
                    Sfx.Play(Sound.Alert);
                    break;
                case Victory v:
                    if (!defeated && Replay is null) Hud.ShowEnd(Worlds.Allies(w, v.Side, Opts.Player));
                    break;
                case Rebuilt r:
                    if (r.Side == Opts.Player) Hud.Toast($"{Names.TypeName(r.Role)} reconstruit");
                    break;
                case Promoted p:
                    if (w.Entities.Get(p.Id) is not { } veteran) break;
                    if (CanSee(veteran)) PromotionShown(veteran, p.Rank);
                    if (p.Side != Opts.Player) break;
                    var step = p.Rank >= Veterans.MaxRank ? "élite" : $"rang {p.Rank}";
                    // An elite to choose for: it says so, its gains are in the panel with the choice.
                    var choose = p.Rank >= Veterans.MaxRank && veteran.Doctrine == EliteDoctrine.None && veteran.Hero is null && EliteDoctrines.Of(veteran.Cls) is not null;
                    Hud.Toast(choose ? $"Promotion : {Names.EntityName(veteran)}, élite · choisis sa doctrine dans le panneau de sélection"
                        : $"Promotion : {Names.EntityName(veteran)}, {step} · {Ui.Hud.GainsLine(p.Rank)}");
                    break;
                // What befalls an elite's crew (Rescues.cs): the player's own only.
                case CrewNews c when c.Side == Opts.Player && !Opts.Demo:
                    var crew = Ships.Defs[c.Crew].Name;
                    Hud.Toast(c.Fate switch
                    {
                        CrewFate.Ejected => $"Vaisseau d'élite perdu : {crew} · son équipage s'éjecte",
                        CrewFate.Rescued => $"Équipage rescapé : le prochain vaisseau de classe {crew} sortira au rang {Rescues.CrewRank}",
                        _ => $"Capsule abattue : l'équipage d'élite ({crew}) est perdu",
                    });
                    if (c.Fate == CrewFate.Rescued) Sfx.Play(Sound.Built);
                    break;
                case CrewNews:
                    break;
                case AbilityUsed { Id: AbilityId.StarLance } lance when !Opts.Demo:
                    Hud.Toast(lance.Side == Opts.Player ? "Frappe stellaire lancée" : "Frappe stellaire en approche : fuyez la zone !");
                    Sfx.Play(Sound.Horn);
                    if (lance.Side != Opts.Player) Alert("Frappe stellaire", lance.Tx, lance.Ty, true);
                    LanceFired(lance.EntityId);
                    break;
                case AbilityUsed a:
                    SummonCast(a);
                    if (w.Entities.Get(a.EntityId) is { } e)
                    {
                        // A mark shows on its target, seen or not its hunter.
                        if (a.Id == AbilityId.HuntMark || CanSee(e)) AbilityFx(a, e);
                        if (CanSee(e))
                        {
                            AbilityShown(e, a.Id);
                            if (a.Id == AbilityId.Saturation) SaturationCast(a);
                            if (Arms.Is(a.Id)) Play(Sound.ArmCharge, e.X, e.Y, race: Arms.RaceOf(a.Id));
                            else Play(Sound.Ability, e.X, e.Y);
                        }
                    }
                    if (a.Id == AbilityId.Jam) JamCast(a);
                    else if (a.Id == AbilityId.StarLance) LanceFired(a.EntityId);
                    break;
                // A foe's siege shell bursting where the player sees nothing: as a host would not send it.
                case StrikeLanded { Strike: { Kind: StrikeKind.Shell } shell } when !Worlds.Allies(w, shell.Side, Opts.Player) && !InSight(shell.X, shell.Y):
                    break;
                case StrikeLanded s:
                    StrikeShown(s.Strike);
                    if (s.Strike.Kind == StrikeKind.Arm) Play(Sound.ArmStrike, s.Strike.X2, s.Strike.Y2, race: Arms.RaceOf(s.Strike.Arm));
                    else Play(s.Strike.Kind switch { StrikeKind.Orbital => Sound.BigExplosion, StrikeKind.Shell => Sound.Explosion, _ => Sound.Beam }, s.Strike.X2, s.Strike.Y2);
                    break;
                default:
                    if (!Opts.Demo) ShowModeEvent(ev);
                    break;
            }
        }
        if (!Opts.Demo) Music.Feel(w.Events, w.Beams.Count, Paused);
        w.Events.Clear();
    }

    /// <summary>
    /// Plays a sound from (x, y): panned to its side of the screen, and only if in view. Seen
    /// from afar, single shots and hits stay silent; explosions and abilities still carry.
    /// </summary>
    void Play(Sound s, double x, double y, double gain = 1, Faction? race = null)
    {
        if (Opts.Demo || (Zoom < LodSimple && QuietAfar.Contains(s))) return;
        var v = ViewRect();
        var w = v.Size.X;
        var h = v.Size.Y;
        if (x < v.Position.X - w * 0.1 || x > v.End.X + w * 0.1 || y < v.Position.Y - h * 0.1 || y > v.End.Y + h * 0.1) return;
        // Seen from afar, a battle is quieter, and what is far from the centre of the screen is duller still.
        var off = Math.Max(Math.Abs(x - v.GetCenter().X) / (w / 2), Math.Abs(y - v.GetCenter().Y) / (h / 2));
        Sfx.Play(s, ((x - v.Position.X) / w * 2 - 1) * 0.8, gain * Math.Min(1, 0.45 + Zoom * 0.55), far: SfxMix.Far(Zoom, off), race: race);
    }

    /// <summary>One of the player's things took a hit: structures always raise an alert, ships only out of sight.</summary>
    void UnderFire(int id, double x, double y)
    {
        if (World.Entities.Get(id) is not { } t) return;
        var owner = AbilitySystem.OwnerOf(World, t);
        if (owner.Kind == EntityKind.Structure) Alert($"Attaque : {Names.TypeName(owner.Type)}", x, y, true);
        else if (!OnScreen(x, y)) Alert("Attaque : tes vaisseaux", x, y);
    }

    /// <summary>Reports an attack or a loss, unless one was reported near there lately.</summary>
    void Alert(string text, double x, double y, bool always = false)
    {
        if (Opts.Demo) return;
        var now = Now;
        if (!Ui.Alerts.IsNews(Alerts, x, y, now) && !(always && text.StartsWith("Perte"))) return;
        Alerts.Add(new Alert(text, x, y, now));
        if (Alerts.Count > 12) Alerts.RemoveAt(0);
        alertCursor = -1;
        Sfx.Play(Sound.Alert);
        Hud.Alert(text, () => CenterOn(x, y));
    }

    /// <summary>Centers the view on the latest alert; again, on the one before, and so on.</summary>
    public void JumpToAlert()
    {
        if (Alerts.Count == 0)
        {
            Hud.Toast("Aucune alerte");
            return;
        }
        alertCursor = alertCursor <= 0 ? Alerts.Count - 1 : alertCursor - 1;
        var a = Alerts[alertCursor];
        CenterOn(a.X, a.Y);
    }
}
