using SandboxShip.Sim.Data;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim;

public enum Warlord { Selis, Vorrak, Karrag, Sirra }

public enum Mien { Calm, Joy, Anger, Doubt, Worry, Awe }

public sealed record MissionLine(Warlord Who, string Text, Mien Mien = Mien.Calm);

public enum GoalState { Open, Done, Failed }

public sealed class MissionGoal(string text, bool optional)
{
    public string Text { get; } = text;
    public bool Optional { get; } = optional;
    public GoalState State;
    public int Count, Total;
}

public sealed record MissionMark(double X, double Y, double Radius);

public sealed record MissionSaid(MissionLine Line) : SimEvent;

public sealed record MissionGoals : SimEvent;

public sealed record MissionAlert(string Text, double X, double Y) : SimEvent;

public abstract class MissionRun
{
    const double Beat = 0.25, Curtain = 4;

    [Unsaved] List<(Func<bool> When, Action Then)> beats = [];
    bool[] fired = [];
    readonly Dictionary<int, Point> hunts = [];
    double next, end = double.PositiveInfinity;
    bool won;

    public abstract string Id { get; }
    public World World { get; }
    public Difficulty Difficulty { get; }
    public Side Player { get; }
    public Side Foe { get; }
    public List<MissionGoal> Goals { get; } = [];
    public MissionMark? Mark { get; protected set; }
    public (string Text, double At)? Clock { get; protected set; }
    public MissionLine? LastWord { get; private set; }
    public bool Ending => !double.IsPositiveInfinity(end);

    protected MissionRun(MapSizeDef size, int seed, Difficulty difficulty, Faction player, Faction foe)
    {
        World = CreateWorld(size.W, size.H, seed);
        World.Fog = true;
        World.Script = this;
        (Difficulty, Player, Foe) = (difficulty, player, foe);
    }

    protected abstract void Plot();

    protected void Begin()
    {
        beats = [];
        Plot();
        fired = new bool[beats.Count];
    }

    internal bool Rejoin(World world)
    {
        if (!ReferenceEquals(World, world)) return false;
        beats = [];
        Plot();
        return fired is not null && fired.Length == beats.Count;
    }

    internal bool Sound(Func<double, double, bool> onMap) =>
        World.Factions.ContainsKey(Player) && World.Factions.ContainsKey(Foe) && Missions.Find(Id)!.Races.All(r => World.Factions.ContainsKey(r))
        && double.IsFinite(next) && !double.IsNaN(end) && (!Ending || LastWord is not null)
        && hunts.Values.All(p => onMap(p.X, p.Y))
        && (Mark is not { } m || onMap(m.X, m.Y) && double.IsFinite(m.Radius))
        && (Clock is not { } c || c.Text is not null && double.IsFinite(c.At));

    protected FactionState Join(Faction race, int team, double credits = 0)
    {
        var f = AddSide(World, race, race, credits, team);
        f.AutoAbilities = true;
        return f;
    }

    protected double Force => Difficulty switch { Difficulty.Easy => 0.75, Difficulty.Hard => 1.35, _ => 1 };

    protected int Some(int n) => Math.Max(1, (int)Js.Round(n * Force));

    protected void When(Func<bool> when, Action then) => beats.Add((when, then));

    protected void At(double time, Action then) => When(() => World.Time >= time, then);

    protected void Say(Warlord who, string text, Mien mien = Mien.Calm) => World.Events.Add(new MissionSaid(new MissionLine(who, text, mien)));

    protected void Alert(string text, double x, double y) => World.Events.Add(new MissionAlert(text, x, y));

    protected MissionGoal Goal(string text, bool optional = false, int total = 0)
    {
        var goal = new MissionGoal(text, optional) { Total = total };
        Goals.Add(goal);
        World.Events.Add(new MissionGoals());
        return goal;
    }

    protected void Settle(MissionGoal goal, bool done = true)
    {
        if (goal.State != GoalState.Open) return;
        goal.State = done ? GoalState.Done : GoalState.Failed;
        World.Events.Add(new MissionGoals());
    }

    protected void Tally(MissionGoal goal, int count)
    {
        if (goal.Count == count) return;
        goal.Count = count;
        World.Events.Add(new MissionGoals());
    }

    protected void Finish(bool victory, Warlord who, string text, Mien mien)
    {
        if (Ending) return;
        won = victory;
        end = World.Time + Curtain;
        Clock = null;
        Mark = null;
        LastWord = new MissionLine(who, text, mien);
        foreach (var goal in Goals) if (goal.State == GoalState.Open) goal.State = victory && !goal.Optional ? GoalState.Done : GoalState.Failed;
    }

    protected List<Entity> Spawn(Side side, double x, double y, double angle, params (ShipClass Cls, int Count)[] ships)
    {
        var classes = ships.SelectMany(s => Enumerable.Repeat(s.Cls, s.Count)).OrderByDescending(c => Ships.Defs[c].Radius).ToList();
        var spots = Movement.FormationOffsets(classes.Count, 110).OrderBy(p => Hypot(p.X, p.Y)).ToList();
        return [.. classes.Select((c, i) => SpawnShip(World, side, c, Clamp(x + spots[i].X, World.Width), Clamp(y + spots[i].Y, World.Height), angle))];
    }

    protected void Jump(Side side, double x, double y, double angle, params (ShipClass Cls, int Count)[] ships)
    {
        var classes = ships.SelectMany(s => Enumerable.Repeat(s.Cls, s.Count)).OrderByDescending(c => Ships.Defs[c].Radius).ToList();
        var spots = Movement.FormationOffsets(classes.Count, 150).OrderBy(p => Hypot(p.X, p.Y)).ToList();
        for (var i = 0; i < classes.Count; i++)
            Reserves.JumpIn(World, side, new ReserveShip(classes[i]), Clamp(x + spots[i].X, World.Width), Clamp(y + spots[i].Y, World.Height), angle);
    }

    static double Clamp(double v, double max) => Math.Clamp(v, 80, max - 80);

    protected void Hunt(IEnumerable<Entity> ships, double x, double y)
    {
        var list = ships.ToList();
        foreach (var e in list)
        {
            e.Stance = Stance.Aggressive;
            hunts[e.Id] = new Point(x, y);
        }
        Movement.IssueMove(World, list.Select(e => e.Id), x, y, true);
    }

    protected Entity? HeroOf(HeroId id)
    {
        foreach (var e in World.Entities) if (e.Hero == id) return e;
        return null;
    }

    protected IEnumerable<Entity> Fleet(Side side)
    {
        foreach (var e in World.Entities) if (e.Side == side && e.Kind == EntityKind.Ship && !e.Launched && !e.Pod) yield return e;
    }

    protected bool Alive(Side side) => Fleet(side).Any() || World.Jumps.Exists(j => j.Side == side) || World.Factions[side].Reserve.Count > 0;

    protected Point Middle(Side side)
    {
        double x = 0, y = 0;
        var n = 0;
        foreach (var e in Fleet(side)) (x, y, n) = (x + e.X, y + e.Y, n + 1);
        return n == 0 ? new Point(World.Width / 2, World.Height / 2) : new Point(x / n, y / n);
    }

    public virtual double Pace(Entity e) => 1;

    public virtual bool Kept(Entity e) => false;

    protected virtual void Step(double dt) { }

    protected virtual void Think() { }

    public void Update(double dt)
    {
        if (World.Winner is not null) return;
        if (World.Time >= end)
        {
            Modes.Win(World, won ? Player : Foe);
            return;
        }
        Step(dt);
        if (Ending || World.Time < next) return;
        next = World.Time + Beat;
        for (var i = 0; i < beats.Count && !Ending; i++)
        {
            if (fired[i] || !beats[i].When()) continue;
            fired[i] = true;
            beats[i].Then();
        }
        if (Ending) return;
        Think();
        Resume();
    }

    void Resume()
    {
        if (hunts.Count == 0) return;
        List<int>? gone = null;
        foreach (var (id, at) in hunts)
        {
            if (World.Entities.Get(id) is not { } e) (gone ??= []).Add(id);
            else if (e.Order is null && !e.Mending && !e.Retreating && Hypot(e.X - at.X, e.Y - at.Y) > 350) Movement.IssueMove(World, [id], at.X, at.Y, true);
        }
        foreach (var id in gone ?? []) hunts.Remove(id);
    }
}
