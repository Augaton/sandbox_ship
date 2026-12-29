// Mouse and keyboard in battle: selection, orders, control groups, camera, hand flying, and
// the sandbox's spawning. Port of src/input/selection.ts. The keys are the player's
// (Bindings): letter shortcuts follow the keyboard layout (P is P on AZERTY too), camera keys
// are physical positions (ZQSD on AZERTY, WASD on QWERTY); Échap and the groups' digits stay.
using Godot;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;

namespace SandboxShip.Battle;

public abstract record Mode;
public sealed record SelectMode : Mode;
public sealed record PlaceMode(BuildableType Type) : Mode;
public sealed record AttackMoveMode : Mode;
/// <summary>Picking a patrol's points: each Shift + click adds one, a plain click (or letting Shift go) sends it.</summary>
public sealed record PatrolMode(List<Point> Points) : Mode;
/// <summary>Picking the ally the selected ships guard.</summary>
public sealed record GuardMode : Mode;
/// <summary>Picking the spot the selected artillery shells (Command.Bombard).</summary>
public sealed record BombardMode : Mode;
/// <summary>Picking where (or whom) an ability is aimed at.</summary>
public sealed record AbilityMode(AbilityId Id) : Mode;
/// <summary>Sandbox: `What` is a ship class, a structure, "station" or a hero role, as the web version names them.</summary>
public sealed record SpawnMode(Faction Faction, string What) : Mode;
/// <summary>Picking where a ship of the reserve comes out of hyperspace: dropped there from the reserve, or a click.</summary>
public sealed record DeployMode(ReserveShip Ship) : Mode;

public sealed record Ghost(BuildableType Type, double X, double Y, bool Ok, string Reason);

public partial class Selection : Node
{
    public static readonly float[] Zooms = [0.25f, 0.5f, 0.75f, 1, 1.5f, 2, 3];
    const float Edge = 10;
    const float PanSpeed = 900;
    /// <summary>Shift held: the view pans this much faster.</summary>
    const float PanFast = 2.5f;
    const double DoubleTapMs = 350;
    /// <summary>Time constant of the eased zoom, in milliseconds.</summary>
    const double ZoomEaseMs = 70;
    /// <summary>A stopped fleet's rings: enough to see it, not one a ship of a big fleet.</summary>
    const int StopRings = 24;

    readonly BattleScreen scene;
    public Mode Mode { get; private set; } = new SelectMode();
    /// <summary>Selection rectangle in world coordinates, while dragging.</summary>
    public Rect2? Box { get; private set; }
    /// <summary>Pointer position in world coordinates.</summary>
    public Vector2 Hover;
    /// <summary>Ship flown by hand, if any.</summary>
    public int? PilotId { get; private set; }
    bool pointerInside = true;
    readonly Dictionary<int, List<int>> groups = [];
    /// <summary>Camera bookmarks (F1–F4): a view saved with Ctrl or Maj, jumped to on its own. In memory only, not saved with the battle.</summary>
    readonly Dictionary<int, (float X, float Y, float Zoom)> bookmarks = [];
    (int Group, double Time) lastTap = (-1, 0);
    Vector2? panFrom;
    /// <summary>Zoom level the camera eases towards, and the screen point that stays put meanwhile.</summary>
    (float Zoom, Vector2 At) zoomGoal;
    bool firing;
    (int Id, double Time) lastClick = (-1, 0);
    /// <summary>Which idle ship I selects next.</summary>
    int idleTurn;
    readonly Random random = new();
    /// <summary>The flown ship's controls as last sent: they go again only when they change.</summary>
    Command.PilotInput? sentInput;
    /// <summary>A ship of the reserve is being dragged: let go over the battlefield, it is called in there.</summary>
    bool deployDrag;

    public Selection(BattleScreen scene)
    {
        this.scene = scene;
        zoomGoal = (scene.Zoom, scene.ScreenSize / 2);
    }

    World World => scene.World;
    Side Player => scene.Opts.Player;
    ICommandSink<Command> Sink => scene.Sink;

    /// <summary>The entity under a point; small entities win over the big ones they overlap. Enemies the viewer cannot see are left out.</summary>
    public static Entity? PickAt(World world, double x, double y, double slop, Side? viewer = null)
    {
        Entity? best = null;
        var bestRatio = double.PositiveInfinity;
        var at = new Point(x, y);
        foreach (var e in world.Entities)
        {
            if (viewer is Side v && !Vision.IsVisible(world, v, e)) continue;
            // A long hull is picked along its keel, not across the whole circle round it.
            var ratio = e.Beam > 0 ? (Worlds.Gap(e, x, y) + e.Beam) / (e.Beam + slop) : Worlds.Dist(e, at) / (e.Radius + slop);
            if (ratio <= 1 && ratio < bestRatio)
            {
                bestRatio = ratio;
                best = e;
            }
        }
        return best;
    }

    /// <summary>What may use an ability among the selection: own ships, and own structures that have one (a star lance).</summary>
    public List<Entity> Casters()
    {
        var out_ = OwnShips();
        foreach (var id in scene.Selected)
        {
            if (World.Entities.Get(id) is { Kind: EntityKind.Structure, Build: >= 1 } e && e.Side == Player && e.Abilities.Count > 0) out_.Add(e);
        }
        return out_;
    }

    public List<Entity> OwnShips()
    {
        var out_ = new List<Entity>();
        foreach (var id in scene.Selected)
        {
            var e = World.Entities.Get(id);
            if (e is not null && e.Kind == EntityKind.Ship && e.Side == Player) out_.Add(e);
        }
        return out_;
    }

    public void SetMode(Mode mode)
    {
        Mode = mode;
        scene.Hud.RefreshModes();
    }

    double Slop => 6 / scene.Zoom;

    public override void _Notification(int what)
    {
        if (what == NotificationWMMouseEnter) pointerInside = true;
        else if (what == NotificationWMMouseExit) pointerInside = false;
        else if (what == NotificationApplicationFocusOut)
        {
            firing = false;
            Box = null;
            panFrom = null;
        }
    }

    /// <summary>Whether the pointer is over the battlefield, not over the HUD or outside the window.</summary>
    public bool PointerOver => pointerInside && GetViewport().GuiGetHoveredControl() is null;

    public override void _UnhandledInput(InputEvent ev)
    {
        switch (ev)
        {
            case InputEventMouseButton { Pressed: true } mb when mb.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown:
                ZoomStep(mb.ButtonIndex == MouseButton.WheelUp ? 1 : -1, mb.Position);
                GetViewport().SetInputAsHandled();
                break;
            case InputEventMouseButton { Pressed: true } mb:
                OnDown(mb);
                GetViewport().SetInputAsHandled();
                break;
            case InputEventKey { Pressed: true, Echo: false } k:
                OnKey(k);
                break;
        }
    }

    /// <summary>Moves and releases: seen before the HUD, so that a drag can cross it. Held keys are the InputMap's (Bindings).</summary>
    public override void _Input(InputEvent ev)
    {
        switch (ev)
        {
            case InputEventMouseMotion m:
                OnMove(m);
                break;
            case InputEventMouseButton { Pressed: false } mb:
                OnUp(mb);
                break;
            // Shift let go with patrol points picked: the patrol goes.
            case InputEventKey { Pressed: false, Keycode: Key.Shift } when Mode is PatrolMode { Points.Count: > 0 } pm:
                SendPatrol(pm.Points);
                break;
        }
    }

    void OnDown(InputEventMouseButton p)
    {
        var w = scene.WorldPoint(p.Position);
        if (PilotId is not null)
        {
            if (p.ButtonIndex == MouseButton.Left) firing = true;
            return;
        }
        if (p.ButtonIndex == MouseButton.Middle)
        {
            panFrom = p.Position;
            return;
        }
        if (p.ButtonIndex == MouseButton.Right)
        {
            if (Mode is not SelectMode) SetMode(new SelectMode());
            else if (p.CtrlPressed) AttackMove(w.X, w.Y, p.ShiftPressed);
            else OrderAt(w.X, w.Y, p.ShiftPressed);
            return;
        }
        if (p.ButtonIndex != MouseButton.Left) return;
        if (!ModeClick(w, p.ShiftPressed, Slop)) Box = new Rect2(w, Vector2.Zero);
    }

    /// <summary>A left click at this world point for the mode under way; false when the mode takes no click.</summary>
    bool ModeClick(Vector2 w, bool shift, double slop)
    {
        switch (Mode)
        {
            case PatrolMode m:
                m.Points.Add(new Point(w.X, w.Y));
                scene.Marker(w.X, w.Y, Palette.Hex(0xe8a13a));
                if (!shift || m.Points.Count >= Movement.MaxRoute - 1) SendPatrol(m.Points);
                break;
            case GuardMode:
            {
                // A part of a ship stands for the ship, as for a right click.
                var picked = PickAt(World, w.X, w.Y, slop, Player);
                var ward = picked is null ? null : AbilitySystem.OwnerOf(World, picked);
                if (ward is null || !Worlds.Allies(World, ward.Side, Player))
                {
                    scene.Hud.Toast("Choisis un allié");
                    break;
                }
                GuardOrder(ward, shift);
                if (!shift) SetMode(new SelectMode());
                break;
            }
            case PlaceMode m:
            {
                var r = Sink.Send(new Command.PlaceStructure(m.Type, w.X, w.Y));
                if (!r.Ok) scene.Hud.Toast(r.Reason);
                else if (!shift) SetMode(new SelectMode());
                break;
            }
            case AttackMoveMode:
                AttackMove(w.X, w.Y, shift);
                if (!shift) SetMode(new SelectMode());
                break;
            case BombardMode:
                Bombard(w.X, w.Y, shift);
                if (!shift) SetMode(new SelectMode());
                break;
            case AbilityMode m:
            {
                var t = PickAt(World, w.X, w.Y, slop, Player);
                var used = AimAbility(m.Id, new Aim(w.X, w.Y, t is not null && Worlds.Foes(World, t.Side, Player) ? t.Id : null));
                if (used && (!shift || !Wielders().Exists(s => CanCast(s, m.Id)))) SetMode(new SelectMode());
                break;
            }
            case SpawnMode m:
                Spawn(m, w.X, w.Y);
                break;
            case DeployMode m:
                CallIn(m, w.X, w.Y, shift);
                break;
            default:
                return false;
        }
        return true;
    }

    async void Spawn(SpawnMode m, double x, double y)
    {
        if (!Assets.Ready(m.Faction))
        {
            scene.Hud.Toast($"{Factions.Defs[m.Faction].Name} : en préparation, placement dès que c'est prêt");
            await Assets.Need([m.Faction]);
            if (!GodotObject.IsInstanceValid(scene) || !scene.IsInsideTree() || scene.IsQueuedForDeletion()) return;
        }
        var r = Sink.Send(new Command.Spawn(m.Faction, m.What, x, y, random.NextDouble() * Math.Tau));
        if (!r.Ok) scene.Hud.Toast(r.Reason);
    }

    /// <summary>A ship of the reserve, from its button: picked up to be dropped on the battlefield, or clicked there.</summary>
    public void ArmDeploy(ReserveShip ship)
    {
        SetMode(new DeployMode(ship));
        deployDrag = true;
    }

    /// <summary>
    /// Calls the ship in at (x, y). With Shift, the next of the same kind stays in hand; otherwise,
    /// or with none left, back to selecting.
    /// </summary>
    void CallIn(DeployMode m, double x, double y, bool shift)
    {
        var r = Sink.Send(new Command.Deploy(m.Ship.Cls, m.Ship.Hero, x, y));
        if (!r.Ok)
        {
            scene.Hud.Toast(r.Reason);
            return;
        }
        scene.Marker(x, y, Palette.Hex(0x9fd4ff));
        if (!shift || World.Factions[Player].Reserve.Count(s => s == m.Ship) <= 1) SetMode(new SelectMode());
    }

    void AttackMove(double x, double y, bool queued = false)
    {
        var ids = OwnShips().Select(s => s.Id).ToArray();
        if (ids.Length == 0) return;
        Sink.Send(new Command.Move(ids, x, y, true, queued));
        scene.Marker(x, y, Palette.Hex(0xe8a13a));
    }

    /// <summary>The selected ships round the points picked, from where they are; back to selecting.</summary>
    void SendPatrol(List<Point> points)
    {
        var ids = OwnShips().Select(s => s.Id).ToArray();
        if (ids.Length > 0) Report(Sink.Send(new Command.Patrol(ids, [.. points])));
        SetMode(new SelectMode());
    }

    /// <summary>The selected ships shell the spot: those that can (Gunners), the others go on as they were.</summary>
    void Bombard(double x, double y, bool queued)
    {
        var ids = OwnShips().Select(s => s.Id).ToArray();
        if (ids.Length > 0 && Report(Sink.Send(new Command.Bombard(ids, x, y, queued)))) scene.Marker(x, y, Palette.Hex(0xe05a4a));
    }

    /// <summary>The selected ships of the player's that shell spots (ShipDef.AreaRange): its artillery.</summary>
    public List<Entity> Gunners() => [.. OwnShips().Where(s => Ships.Defs[s.Cls].AreaRange > 0)];

    /// <summary>The selected ships, but the ward itself, guard it.</summary>
    void GuardOrder(Entity ward, bool queued)
    {
        var ids = OwnShips().Where(s => s.Id != ward.Id).Select(s => s.Id).ToArray();
        if (ids.Length == 0) return;
        Report(Sink.Send(new Command.Guard(ids, ward.Id, queued)));
        scene.Marker(ward.X, ward.Y, Palette.Hex(0x5aa9e6));
    }

    /// <summary>The order after the first selected ship's current stance, for all of them; its name shown.</summary>
    public void CycleStance()
    {
        var ships = OwnShips();
        if (ships.Count == 0) return;
        var i = Array.IndexOf(StanceOrder, ships[0].Stance);
        SetStance(StanceOrder[(i + 1) % StanceOrder.Length]);
    }

    /// <summary>Stances in the order the key goes through them, and the panel shows them.</summary>
    public static readonly Stance[] StanceOrder = [Stance.Aggressive, Stance.Defensive, Stance.Hold, Stance.Passive];

    public static string StanceName(Stance s) => s switch
    {
        Stance.Aggressive => "Agressive",
        Stance.Hold => "Tenir la position",
        Stance.Passive => "Passive",
        _ => "Défensive",
    };

    public void SetStance(Stance stance)
    {
        var ids = OwnShips().Select(s => s.Id).ToArray();
        if (ids.Length == 0) return;
        if (Report(Sink.Send(new Command.SetStance(ids, stance)))) scene.Hud.Toast($"Posture : {StanceName(stance)}");
    }

    /// <summary>Patrol or guard mode for the selected ships, from the keys or the panel's buttons.</summary>
    public void ArmPatrol()
    {
        if (OwnShips().Count > 0) SetMode(new PatrolMode([]));
    }

    public void ArmAttackMove()
    {
        if (OwnShips().Count > 0) SetMode(new AttackMoveMode());
    }

    public void ArmGuard()
    {
        if (OwnShips().Count > 0) SetMode(new GuardMode());
    }

    /// <summary>Bombarding a zone, for the artillery among the selected ships: from the key or the panel's button.</summary>
    public void ArmBombard()
    {
        if (Gunners().Count > 0) SetMode(new BombardMode());
        else if (OwnShips().Count > 0) scene.Hud.Toast("Aucune artillerie dans la sélection");
    }

    /// <summary>A refusal shows as a toast; whether the command went through.</summary>
    bool Report(Result r)
    {
        if (!r.Ok) scene.Hud.Toast(r.Reason);
        return r.Ok;
    }

    /// <summary>
    /// A left click on the minimap: an order waiting for its point goes there, `slop` wide as a
    /// pixel of the minimap is many of the world's. False otherwise, and the click looks there:
    /// placing a building takes the battlefield's precision, so the view comes to it first.
    /// </summary>
    public bool MinimapAim(Vector2 w, bool shift, double slop) =>
        Mode is AttackMoveMode or PatrolMode or GuardMode or BombardMode or AbilityMode && ModeClick(w, shift, slop);

    /// <summary>
    /// A right click on the minimap, as on the battlefield: it drops a mode under way; else the
    /// selected ships go there, by a plain move or an attack move, `queued` after their orders;
    /// or, with the station selected, it sets the rally point.
    /// </summary>
    public void MinimapOrder(double x, double y, bool attack, bool queued)
    {
        if (Mode is not SelectMode)
        {
            SetMode(new SelectMode());
            return;
        }
        var ids = OwnShips().Select(s => s.Id).ToArray();
        if (ids.Length == 0) Rally(x, y);
        else if (attack) AttackMove(x, y, queued);
        else
        {
            Sink.Send(new Command.Move(ids, x, y, Queued: queued));
            scene.Marker(x, y, Palette.Hex(0x6fd08c));
        }
    }

    /// <summary>With the station selected, its rally point goes here.</summary>
    void Rally(double x, double y)
    {
        var station = Worlds.StationOf(World, Player);
        if (station is null || !scene.Selected.Contains(station.Id)) return;
        Sink.Send(new Command.SetRally(x, y));
        scene.Marker(x, y, Palette.Hex(0x6fd08c));
    }

    /// <summary>Stops the selected ships: a ring on each and a sound say it was taken.</summary>
    public void StopSelection()
    {
        var ships = OwnShips();
        if (ships.Count == 0 || !Report(Sink.Send(new Command.Stop([.. ships.Select(s => s.Id)])))) return;
        foreach (var s in ships.Take(StopRings)) scene.Ring(s.X, s.Y, Palette.Muted);
        Sfx.Play(Sound.ToggleOff);
    }

    /// <summary>Warships with nothing to do: no order, no target, not flown. Hangar craft and pods do not count.</summary>
    public List<Entity> IdleShips() =>
        World.Entities.Where(e => e.Kind == EntityKind.Ship && e.Side == Player && !e.Launched && !e.Pod && e.Order is null && e.TargetId is null && e.Pilot is null && !e.Mending).ToList();

    /// <summary>Selects the next idle ship and centers on it; with `all`, selects every idle ship.</summary>
    public void SelectIdle(bool all)
    {
        var idle = IdleShips();
        if (idle.Count == 0)
        {
            scene.Hud.Toast("Aucun vaisseau inactif");
            return;
        }
        var sel = scene.Selected;
        sel.Clear();
        if (all)
        {
            foreach (var e in idle) sel.Add(e.Id);
            return;
        }
        var s = idle[idleTurn++ % idle.Count];
        sel.Add(s.Id);
        scene.CenterOn(s.X, s.Y);
    }

    /// <summary>The control groups as a battle save keeps them: number, ships.</summary>
    public Dictionary<int, int[]> Groups
    {
        get => groups.ToDictionary(g => g.Key, g => g.Value.ToArray());
        set
        {
            groups.Clear();
            foreach (var (digit, ships) in value) groups[digit] = [.. ships];
        }
    }

    /// <summary>Control groups that still have ships: number, ships alive.</summary>
    public List<(int Group, int Alive)> GroupSizes() =>
        groups.OrderBy(g => g.Key).Select(g => (g.Key, g.Value.Count(World.Entities.Has))).Where(g => g.Item2 > 0).ToList();

    void OnMove(InputEventMouseMotion p)
    {
        Hover = scene.WorldPoint(p.Position);
        if (panFrom is Vector2 from)
        {
            scene.Center -= (p.Position - from) / scene.Zoom;
            panFrom = p.Position;
        }
        if (Box is Rect2 b) Box = new Rect2(b.Position, Hover - b.Position);
    }

    void OnUp(InputEventMouseButton p)
    {
        if (p.ButtonIndex == MouseButton.Middle) panFrom = null;
        if (p.ButtonIndex == MouseButton.Left) firing = false;
        // A ship dragged from the reserve and let go over the battlefield comes there; let go on
        // the HUD (a plain click on its button), it waits for a click on the battlefield.
        if (p.ButtonIndex == MouseButton.Left && deployDrag)
        {
            deployDrag = false;
            if (Mode is DeployMode dm && PointerOver)
            {
                var w = scene.WorldPoint(p.Position);
                CallIn(dm, w.X, w.Y, p.ShiftPressed);
            }
            return;
        }
        if (Box is not Rect2 b || p.ButtonIndex != MouseButton.Left) return;
        Box = null;
        var shift = p.ShiftPressed;
        var sel = scene.Selected;
        var zoom = scene.Zoom;
        if (Math.Abs(b.Size.X) * zoom < 6 && Math.Abs(b.Size.Y) * zoom < 6)
        {
            var end = b.End;
            var e = Hovered(end.X, end.Y);
            var now = BattleScreen.Now;
            var dbl = e is not null && e.Id == lastClick.Id && now - lastClick.Time < DoubleTapMs;
            lastClick = (e?.Id ?? -1, now);
            if ((dbl || p.CtrlPressed) && e?.Kind is EntityKind.Ship or EntityKind.Structure && e.Side == Player)
            {
                // Double click or Ctrl + click: every ship of that class on screen, or every building
                // of that kind (to take their levels at once).
                if (!shift && !dbl) sel.Clear();
                var view = scene.ViewRect();
                foreach (var s in World.Entities)
                {
                    if (s.Kind == e.Kind && s.Side == Player && s.Type == e.Type && view.HasPoint(new Vector2((float)s.X, (float)s.Y))) sel.Add(s.Id);
                }
                return;
            }
            if (!shift) sel.Clear();
            if (e is not null && shift && sel.Contains(e.Id)) sel.Remove(e.Id);
            else if (e is not null) sel.Add(e.Id);
            return;
        }
        var box = b.Abs();
        if (!shift) sel.Clear();
        bool Caught(Entity e) => e.X + e.Radius >= box.Position.X && e.X - e.Radius <= box.End.X && e.Y + e.Radius >= box.Position.Y && e.Y - e.Radius <= box.End.Y;
        // A ship counts as soon as its hull overlaps the rectangle: big ships are easy to catch.
        var ships = false;
        foreach (var e in World.Entities)
        {
            if (e.Kind != EntityKind.Ship || e.Side != Player || !Caught(e)) continue;
            sel.Add(e.Id);
            ships = true;
        }
        if (ships) return;
        // No ship in it: one's buildings, to take their levels at once.
        foreach (var e in World.Entities)
        {
            if (e.Kind == EntityKind.Structure && e.Side == Player && Caught(e)) sel.Add(e.Id);
        }
    }

    /// <summary>What a click at this point would pick: a part of one of your ships stands for the ship.</summary>
    public Entity? Hovered(double? x = null, double? y = null)
    {
        var e = PickAt(World, x ?? Hover.X, y ?? Hover.Y, Slop, Player);
        var parent = World.Entities.Get(e?.ParentId);
        return e is not null && parent?.Kind == EntityKind.Ship && e.Side == Player ? parent : e;
    }

    /// <summary>
    /// Right click: attack the foe under the cursor, guard the ally under it (one not selected),
    /// or move there; `queued` (Shift), once the orders given before are done. With the station
    /// selected, sets the rally point.
    /// </summary>
    void OrderAt(double x, double y, bool queued = false)
    {
        var ships = OwnShips();
        if (ships.Count > 0)
        {
            var t = PickAt(World, x, y, Slop, Player);
            var ids = ships.Select(s => s.Id).ToArray();
            var ward = t is null ? null : AbilitySystem.OwnerOf(World, t);
            if (t is not null && Worlds.Foes(World, t.Side, Player))
            {
                Sink.Send(new Command.Attack(ids, t.Id, queued));
                scene.Marker(t.X, t.Y, Palette.Hex(0xe05a4a));
            }
            else if (ward is not null && !scene.Selected.Contains(ward.Id) && ward.Kind != EntityKind.Hardpoint)
            {
                GuardOrder(ward, queued);
            }
            else
            {
                Sink.Send(new Command.Move(ids, x, y, Queued: queued));
                scene.Marker(x, y, Palette.Hex(0x6fd08c));
            }
            return;
        }
        Rally(x, y);
    }

    /// <summary>Aims for the next zoom level in or out; the world point under `at` stays put.</summary>
    public void ZoomStep(int dir, Vector2 at)
    {
        var i = Array.IndexOf(Zooms, zoomGoal.Zoom);
        var zoom = Zooms[Math.Clamp((i < 0 ? 3 : i) + dir, 0, Zooms.Length - 1)];
        zoomGoal = (zoom, at);
    }

    /// <summary>Eases the camera zoom towards its goal, in log space so that in and out feel alike.</summary>
    void EaseZoom(double delta)
    {
        var (goal, at) = zoomGoal;
        var z = scene.Zoom;
        if (z == goal) return;
        var t = 1 - Math.Exp(-delta / ZoomEaseMs);
        var ratio = Math.Log(goal / z);
        var next = Math.Abs(ratio) < 0.01 ? goal : (float)(z * Math.Exp(ratio * t));
        // Zooming around the center: shift it to keep the anchor point fixed.
        var half = scene.ScreenSize / 2;
        var anchor = scene.Center + (at - half) / z;
        scene.Zoom = next;
        scene.Center = anchor - (at - half) / next;
    }

    void CenterOnSelection()
    {
        var pts = scene.Selected.Select(id => World.Entities.Get(id)).Where(e => e is not null).ToList();
        if (pts.Count > 0) scene.CenterOn(pts.Average(e => e!.X), pts.Average(e => e!.Y));
    }

    /// <summary>The keys of the battle: Échap and the groups' digits as they are, the others as the player set them (Bindings).</summary>
    void OnKey(InputEventKey ev)
    {
        // Saving and loading fast work whatever the selection, the mode or a dialog open.
        if (Bindings.Pressed(ev, Bindings.QuickSave))
        {
            scene.Hud.QuickSave();
            return;
        }
        if (Bindings.Pressed(ev, Bindings.QuickLoad))
        {
            scene.Hud.QuickLoad();
            return;
        }
        if (Bindings.Pressed(ev, Bindings.Pilot))
        {
            TogglePilot();
            return;
        }
        if (Bindings.Pressed(ev, Bindings.Ability))
        {
            UseAbilities();
            return;
        }
        if (ev.AltPressed && ev.PhysicalKeycode is >= Key.Key1 and <= Key.Key9)
        {
            var row = AbilityRow();
            var slot = (int)(ev.PhysicalKeycode - Key.Key1);
            if (slot < row.Count) UseAbilities(row[slot]);
            return;
        }
        if (PilotId is not null)
        {
            if (ev.Keycode == Key.Escape) StopPilot();
            else if (Bindings.Pressed(ev, Bindings.Pause)) scene.TogglePause();
            return;
        }
        if (Bindings.Pressed(ev, Bindings.SelectAll))
        {
            scene.Selected.Clear();
            foreach (var e in World.Entities) if (e.Kind == EntityKind.Ship && e.Side == Player) scene.Selected.Add(e.Id);
            return;
        }
        if (Bindings.Pressed(ev, Bindings.SelectCombat))
        {
            scene.Selected.Clear();
            foreach (var e in World.Entities)
                if (e.Kind == EntityKind.Ship && e.Side == Player && e.Cls is not (ShipClass.Scout or ShipClass.Support or ShipClass.EscapePod)) scene.Selected.Add(e.Id);
            return;
        }
        if (ev.Keycode is >= Key.F1 and <= Key.F4)
        {
            var slot = (int)(ev.Keycode - Key.F1);
            if (ev.CtrlPressed || ev.ShiftPressed)
            {
                // The zoom aimed at, one of Zooms: mid-ease, scene.Zoom is between two, and ZoomStep would lose its place.
                bookmarks[slot] = (scene.Center.X, scene.Center.Y, zoomGoal.Zoom);
                scene.Hud.Toast($"Signet {slot + 1} posé");
            }
            else if (bookmarks.TryGetValue(slot, out var v))
            {
                scene.Zoom = v.Zoom;
                zoomGoal = (v.Zoom, scene.ScreenSize / 2);
                scene.CenterOn(v.X, v.Y);
            }
            return;
        }
        var digit = ev.PhysicalKeycode - Key.Key0;
        if (digit is >= 1 and <= 9)
        {
            if (ev.ShiftPressed && !ev.CtrlPressed) AddToGroup((int)digit);
            else if (ev.CtrlPressed) groups[(int)digit] = OwnShips().Select(s => s.Id).ToList();
            else RecallGroup((int)digit);
            return;
        }
        var center = scene.ScreenSize / 2;
        if (ev.Keycode == Key.Escape)
        {
            // A dialog first, then the current mode, then the selection; with nothing left, the pause menu.
            if (scene.Hud.Escape()) return;
            if (Mode is not SelectMode) SetMode(new SelectMode());
            else if (scene.Selected.Count > 0) scene.Selected.Clear();
            else scene.Hud.PauseMenu();
        }
        else if (Bindings.Pressed(ev, Bindings.Pause)) scene.TogglePause();
        else if (Bindings.Pressed(ev, Bindings.AttackMove)) ArmAttackMove();
        else if (Bindings.Pressed(ev, Bindings.Patrol)) ArmPatrol();
        else if (Bindings.Pressed(ev, Bindings.Guard)) ArmGuard();
        else if (Bindings.Pressed(ev, Bindings.Bombard)) ArmBombard();
        else if (Bindings.Pressed(ev, Bindings.Stance)) CycleStance();
        else if (Bindings.Pressed(ev, Bindings.Stop)) StopSelection();
        else if (Bindings.Pressed(ev, Bindings.CenterSelection)) CenterOnSelection();
        else if (Bindings.Pressed(ev, Bindings.LastAlert)) scene.JumpToAlert();
        else if (Bindings.Pressed(ev, Bindings.Idle)) SelectIdle(ev.ShiftPressed);
        else if (Bindings.Pressed(ev, Bindings.Build)) scene.Hud.ToggleProduction();
        else if (Bindings.Pressed(ev, Bindings.Mute))
        {
            Settings.Current.Muted = !Settings.Current.Muted;
            Settings.Current.Save();
            scene.Hud.Toast(Settings.Current.Muted ? "Son coupé" : "Son rétabli");
        }
        else if (Bindings.Pressed(ev, Bindings.ZoomIn)) ZoomStep(1, center);
        else if (Bindings.Pressed(ev, Bindings.ZoomOut)) ZoomStep(-1, center);
        else if (Bindings.Pressed(ev, Bindings.CenterStation))
        {
            if (Worlds.StationOf(World, Player) is { } st) scene.CenterOn(st.X, st.Y);
        }
    }

    /// <summary>Adds the selected ships to a control group, keeping those already in it (Maj + digit); makes the group if new.</summary>
    public void AddToGroup(int n)
    {
        var list = groups.TryGetValue(n, out var have) ? have : groups[n] = [];
        foreach (var e in OwnShips()) if (!list.Contains(e.Id)) list.Add(e.Id);
    }

    public void RecallGroup(int n)
    {
        var ids = groups.GetValueOrDefault(n)?.Where(World.Entities.Has).ToList() ?? [];
        if (ids.Count == 0) return;
        var sel = scene.Selected;
        sel.Clear();
        foreach (var id in ids) sel.Add(id);
        var now = BattleScreen.Now;
        if (lastTap.Group == n && now - lastTap.Time < DoubleTapMs)
        {
            var e = World.Entities.Get(ids[0])!;
            scene.CenterOn(e.X, e.Y);
        }
        lastTap = (n, now);
    }

    const double CastEchoMs = 600;
    readonly Dictionary<(int Ship, AbilityId Id), double> casts = [];

    bool CanCast(Entity e, AbilityId id) =>
        e.Abilities.Exists(a => a.Id == id && a.Cooldown == 0) && ArmSystem.Usable(World, e, id) && !(casts.TryGetValue((e.Id, id), out var at) && BattleScreen.Now - at < CastEchoMs);

    List<Entity> Wielders() => World.Entities.Get(PilotId) is { } piloted ? [piloted] : Casters();

    public List<AbilityId> AbilityRow()
    {
        var row = new List<AbilityId>();
        foreach (var e in Wielders())
            foreach (var a in e.Abilities) if (!row.Contains(a.Id) && ArmSystem.Usable(World, e, a.Id)) row.Add(a.Id);
        row.Sort();
        return row;
    }

    public void UseAbilities(AbilityId? only = null)
    {
        if (Mode is AbilityMode aiming && (only ?? aiming.Id) == aiming.Id)
        {
            if (PointerOver) ModeClick(Hover, Input.IsKeyPressed(Key.Shift), Slop);
            else SetMode(new SelectMode());
            return;
        }
        var ships = Wielders();
        var row = only is AbilityId one ? [one] : AbilityRow();
        var ready = row.Where(id => ships.Exists(s => CanCast(s, id))).ToList();
        if (ready.Count == 0)
        {
            if (row.Count > 0) scene.Hud.Toast("Capacité en recharge");
            return;
        }
        var all = Input.IsKeyPressed(Key.Shift);
        foreach (var id in ready) if (Abilities.Defs[id].Target == AbilityTarget.Self) Cast(ships, id, all);
        var aimed = ready.FindIndex(id => Abilities.Defs[id].Target != AbilityTarget.Self);
        if (aimed < 0) return;
        var aid = ready[aimed];
        if (World.Entities.Get(PilotId) is { Pilot: Pilot p } piloted)
        {
            var t = Combat.AimedTarget(World, piloted, p, Abilities.Defs[aid].Range ?? 0);
            AimAbility(aid, new Aim(p.AimX, p.AimY, t?.Id));
            return;
        }
        SetMode(new AbilityMode(aid));
    }

    void Cast(List<Entity> ships, AbilityId id, bool all)
    {
        var able = ships.Where(s => CanCast(s, id) && s.Effects.Stunned <= 0).ToList();
        if (able.Count == 0)
        {
            scene.Hud.Toast("Paralysé");
            return;
        }
        if (Abilities.Defs[id].Radius is not null && !all) able = [able.MaxBy(s => AbilitySystem.Merit(World, s, id))!];
        foreach (var s in able) Send(s, id, null);
    }

    Result Send(Entity s, AbilityId id, Aim? aim)
    {
        var r = Sink.Send(new Command.UseAbility(s.Id, id, aim));
        if (!r.Ok) return r;
        if (casts.Count > 256) casts.Clear();
        casts[(s.Id, id)] = BattleScreen.Now;
        return r;
    }

    public Entity? Aimer(AbilityId id, double x, double y) =>
        Wielders().Where(s => CanCast(s, id) && s.Effects.Stunned <= 0).MinBy(s => Worlds.Hypot(s.X - x, s.Y - y));

    bool AimAbility(AbilityId id, Aim aim)
    {
        if (Aimer(id, aim.X, aim.Y) is not { } first)
        {
            scene.Hud.Toast("Capacité en recharge");
            return false;
        }
        var ships = Input.IsKeyPressed(Key.Ctrl) ? Wielders().Where(s => CanCast(s, id)).ToList() : [first];
        var reason = "";
        var used = false;
        foreach (var s in ships)
        {
            var r = Send(s, id, aim);
            if (r.Ok) used = true;
            else reason = r.Reason;
        }
        if (!used) scene.Hud.Toast(reason);
        return used;
    }

    /// <summary>Takes the controls of the one selected ship, or gives them back.</summary>
    public void TogglePilot()
    {
        if (PilotId is not null)
        {
            StopPilot();
            return;
        }
        var ships = OwnShips();
        if (ships.Count != 1)
        {
            scene.Hud.Toast("Sélectionne un seul de tes vaisseaux pour le piloter");
            return;
        }
        var s = ships[0];
        Sink.Send(new Command.StartPilot(s.Id));
        sentInput = null;
        PilotId = s.Id;
        Box = null;
        SetMode(new SelectMode());
    }

    public void StopPilot()
    {
        if (PilotId is int id) Sink.Send(new Command.StopPilot(id));
        PilotId = null;
        firing = false;
        scene.Hud.RefreshModes();
    }

    /// <summary>The controls, sent whenever they change; the world may not show them flown yet (a host answers later).</summary>
    void UpdatePilot()
    {
        var s = World.Entities.Get(PilotId);
        if (s is null)
        {
            StopPilot();
            scene.Hud.Toast("Vaisseau perdu");
            return;
        }
        var thrust = (Bindings.Held(Bindings.PanUp) ? 1 : 0) - (Bindings.Held(Bindings.PanDown) ? 1 : 0);
        var turn = (Bindings.Held(Bindings.PanRight) ? 1 : 0) - (Bindings.Held(Bindings.PanLeft) ? 1 : 0);
        var aim = scene.WorldPoint(GetViewport().GetMousePosition());
        var input = new Command.PilotInput(s.Id, thrust, turn, aim.X, aim.Y, firing);
        if (input != sentInput)
        {
            Sink.Send(input);
            sentInput = input;
        }
        // The camera follows the ship, a little behind.
        scene.Center += (new Vector2((float)s.X, (float)s.Y) - scene.Center) * 0.15f;
    }

    /// <summary>Per frame: eased zoom, then hand flying or camera panning (keys, edges).</summary>
    public void Tick(double delta)
    {
        EaseZoom(delta);
        // Its casters gone (destroyed, deselected), an ability has nothing left to aim with, nor a
        // bombardment without its guns; a ship no longer in reserve (called in already), nothing to call in.
        if (Mode is AbilityMode m && !Casters().Exists(s => s.Abilities.Exists(a => a.Id == m.Id))) SetMode(new SelectMode());
        if (Mode is BombardMode && Gunners().Count == 0) SetMode(new SelectMode());
        if (Mode is DeployMode d && !(World.Factions.TryGetValue(Player, out var own) && own.Reserve.Contains(d.Ship))) SetMode(new SelectMode());
        if (PilotId is not null)
        {
            UpdatePilot();
            return;
        }
        var p = GetViewport().GetMousePosition();
        var size = scene.ScreenSize;
        var fast = Input.IsKeyPressed(Key.Shift) ? PanFast : 1;
        var step = (float)(PanSpeed * fast * delta / 1000) / scene.Zoom;
        // A capture window (--shot) is not being played: wherever the pointer is, the view stays.
        var edge = Settings.Current.EdgePan && PointerOver && panFrom is null && Dev.Shot is null;
        // Ctrl + a key gives an order (Ctrl + A selects everything): the view keys rest while Ctrl is down.
        var keys = !Input.IsKeyPressed(Key.Ctrl);
        var c = scene.Center;
        if ((keys && Bindings.Held(Bindings.PanLeft)) || (edge && p.X < Edge)) c.X -= step;
        if ((keys && Bindings.Held(Bindings.PanRight)) || (edge && p.X > size.X - Edge)) c.X += step;
        if ((keys && Bindings.Held(Bindings.PanUp)) || (edge && p.Y < Edge)) c.Y -= step;
        if ((keys && Bindings.Held(Bindings.PanDown)) || (edge && p.Y > size.Y - Edge)) c.Y += step;
        scene.Center = c;
    }

    /// <summary>Ghost of the ship being called in: where, which way it would face, and whether it can (and why not).</summary>
    public (ReserveShip Ship, double X, double Y, double Angle, Result Check)? DeployGhost()
    {
        if (Mode is not DeployMode m) return null;
        var (x, y) = ((double)Hover.X, (double)Hover.Y);
        return (m.Ship, x, y, Reserves.Heading(World, Player, x, y), Reserves.CanDeploy(World, Player, m.Ship, x, y));
    }

    /// <summary>Ghost of the structure being placed: where it would go, whether it can, and why not.</summary>
    public Ghost? PlacementGhost()
    {
        if (Mode is not PlaceMode m) return null;
        var p = Structures.CheckPlacement(World, Player, m.Type, Hover.X, Hover.Y);
        return new Ghost(m.Type, p.X, p.Y, p.Ok, p.Reason);
    }
}
