using SandboxShip.Sim.Data;
using static SandboxShip.Sim.Data.ShipClass;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim;

public sealed class BountyMission : MissionRun
{
    public const double Yield = 0.5;

    static readonly Side Vahri = Faction.Vahri;
    static readonly HeroId Sirra = Missions.HeroOf(Warlord.Sirra);
    readonly List<int> docks = [];
    readonly MissionGoal raze;
    MissionGoal? bend;
    bool turned;
    int corsair;

    public override string Id => "prime";

    public BountyMission(Difficulty difficulty) : base(Scenario.MapSizes[MapSize.Medium], 97, difficulty, Faction.Nairan, Faction.Klaed)
    {
        var middle = World.Height / 2;
        Join(Faction.Nairan, 1);
        Join(Faction.Klaed, 2);
        Join(Faction.Vahri, 2);
        Point[] sites = [new(2500, 850), new(3500, 3200), new(5200, 1700)];
        Scenario.ScatterFields(World, 9, [new Point(600, middle), .. sites], 480);
        foreach (var at in sites)
        {
            docks.Add(SpawnStructure(World, Foe, BuildableType.RepairDock, at.X, at.Y).Id);
            var away = Math.Atan2(middle - at.Y, 600 - at.X);
            foreach (var turn in new[] { -0.7, 0.7 })
                SpawnStructure(World, Foe, BuildableType.Platform, at.X + Math.Cos(away + turn) * 260, at.Y + Math.Sin(away + turn) * 260);
            Spawn(Foe, at.X + Math.Cos(away) * 420, at.Y + Math.Sin(away) * 420, away, (Battlecruiser, at == sites[2] ? 2 : 1), (Frigate, Some(2)), (Torpedo, Some(1)));
        }
        Spawn(Player, 650, middle, 0, (Dreadnought, 1), (Battlecruiser, 3), (Frigate, 5), (Artillery, 1), (Support, 2), (Corvette, 2));

        raze = Goal("Détruire les trois docks", total: docks.Count);
        Begin();
    }

    protected override void Plot()
    {
        At(2, () => Say(Warlord.Selis, "Trois docks, chacun sous la garde de deux plateformes. Choisis ton ordre, et ne disperse pas ta flotte."));
        When(() => docks.Count < 3 || World.Time > 150, () =>
        {
            var at = Middle(Player);
            var x = Math.Min(World.Width - 300, at.X + 1500);
            var crew = Spawn(Vahri, x, at.Y, Math.PI, (Battlecruiser, Some(1)), (Interceptor, Some(4)), (Frigate, Some(2)));
            var captain = SpawnHero(World, Vahri, Sirra, x + 200, at.Y, Math.PI);
            corsair = captain.Id;
            crew.Add(captain);
            Hunt(crew, at.X, at.Y);
            Alert("Corsaires vahri en approche", x, at.Y);
            bend = Goal("Faire plier Sirra Vane");
            Say(Warlord.Sirra, "Bonjour, bonjour ! On m'a promis une prime pour ta coque. Ne bouge pas trop.", Mien.Joy);
        });
        When(() => bend is not null && World.Entities.Get(corsair) is { } s && s.Hull + s.Shield < (s.MaxHull + s.MaxShield) * 0.75,
            () => Say(Warlord.Sirra, "Aïe ! Vorrak n'avait pas dit que tu savais tirer.", Mien.Awe));
        When(() => docks.Count < 2, () =>
        {
            Say(Warlord.Vorrak, "Mes docks ! Sirra, je te paie pour quoi, au juste ?", Mien.Anger);
            var at = Middle(Player);
            Hunt(Spawn(Foe, World.Width - 300, World.Height / 2, Math.PI, (Battlecruiser, Some(2)), (Frigate, Some(3)), (Bomber, Some(3))), at.X, at.Y);
            Alert("Contre-attaque kla'ed", World.Width - 300, World.Height / 2);
        });
        When(() => docks.Count == 0 && turned,
            () => Finish(true, Warlord.Sirra, "Trois docks en moins, un client fâché, une nouvelle amie. Je t'enverrai ma facture.", Mien.Joy));
        When(() => !Alive(Player),
            () => Finish(false, Warlord.Vorrak, "Qu'on traîne leurs carcasses jusqu'à mes docks. Rien ne se perd.", Mien.Joy));
    }

    protected override void Step(double dt)
    {
        if (turned || bend is null || World.Entities.Get(corsair) is not { } s) return;
        var floor = s.MaxHull * Yield;
        if (s.Hull > floor) return;
        s.Hull = floor;
        Turn(s);
    }

    void Turn(Entity s)
    {
        turned = true;
        World.Factions[Vahri].Team = World.Factions[Player].Team;
        s.Shield = s.MaxShield;
        foreach (var e in World.Entities)
        {
            if (World.Entities.Get(e.TargetId) is { } aimed && Allies(World, aimed.Side, e.Side)) e.TargetId = null;
            if (e.Order is { Type: OrderType.Attack } o && World.Entities.Get(o.TargetId) is { } prey && Allies(World, prey.Side, e.Side)) e.Order = null;
        }
        World.Projectiles.RemoveAll(p => World.Entities.Get(p.TargetId) is { } t && Allies(World, t.Side, p.Side));
        World.Visible.Clear();
        Settle(bend!);
        Say(Warlord.Sirra, "Stop, stop ! Je connais un bon investissement quand j'en vois un. Je tire avec toi, maintenant.", Mien.Worry);
        Say(Warlord.Vorrak, "Traîtresse ! Je clouerai ta coque à ma proue !", Mien.Anger);
        if (docks.Count > 0 && World.Entities.Get(docks[0]) is { } dock) Hunt(Fleet(Vahri), dock.X, dock.Y);
    }

    protected override void Think()
    {
        var lost = docks.RemoveAll(id => !World.Entities.Has(id));
        if (lost > 0)
        {
            Tally(raze, 3 - docks.Count);
            if (docks.Count == 0) Settle(raze);
            else if (turned && World.Entities.Get(docks[0]) is { } dock) Hunt(Fleet(Vahri), dock.X, dock.Y);
        }
        var at = Middle(Player);
        if (bend is not null && !turned) Hunt(Fleet(Vahri).Where(e => e.Order is null), at.X, at.Y);
        Mark = docks.Select(id => World.Entities.Get(id)).OfType<Entity>().OrderBy(d => Hypot(d.X - at.X, d.Y - at.Y)).Select(d => new MissionMark(d.X, d.Y, 170)).FirstOrDefault()
            ?? (!turned && World.Entities.Get(corsair) is { } s ? new MissionMark(s.X, s.Y, 170) : null);
    }
}
