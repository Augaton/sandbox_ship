using SandboxShip.Sim.Data;
using static SandboxShip.Sim.Data.ShipClass;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim;

public sealed class ConvoyMission : MissionRun
{
    public const double Escort = 650, Threat = 420, Arrive = 260;
    public const int Needed = 2;
    const double Armor = 2.6, Crawl = 0.75, Jam = 8, Limp = 0.6;

    static readonly Side Orghast = Faction.Orghast;
    readonly List<int> convoy = [];
    readonly MissionGoal bring, all;
    readonly Dictionary<int, (double X, double Y, double Time)> seen = [];
    int saved, waiting, side = 1;

    public override string Id => "convoi";

    Point Exit => new(World.Width - 450, World.Height / 2);

    public ConvoyMission(Difficulty difficulty) : base(new MapSizeDef(7600, 3000, ""), 73, difficulty, Faction.Nairan, Faction.Klaed)
    {
        var middle = World.Height / 2;
        Join(Faction.Nairan, 1);
        Join(Faction.Klaed, 2);
        Join(Faction.Orghast, 1);
        Scenario.ScatterFields(World, 9, [new Point(500, middle), new Point(2200, middle), new Point(4000, middle), new Point(5800, middle), Exit], 420);
        for (var i = 0; i < 3; i++)
        {
            var ship = SpawnShip(World, Orghast, Carrier, 520, middle + (i - 1) * 330);
            foreach (var part in ChildrenOf(World, ship.Id))
            {
                if (part.Hangar is not null) World.Entities.Remove(part.Id);
                else part.Hull = part.MaxHull *= Armor;
            }
            ship.Hangar = null;
            ship.Stance = Stance.Hold;
            ship.Hull = ship.MaxHull *= Armor;
            convoy.Add(ship.Id);
        }
        Spawn(Player, 1050, middle, 0, (Battlecruiser, 2), (Bulwark, 1), (Frigate, 4), (Support, 2), (Corvette, 3));
        SpawnHero(World, Player, new HeroId(Faction.Nairan, HeroRole.Ace), 1300, middle);

        bring = Goal("Mener au moins deux transporteurs au point de saut", total: Needed);
        all = Goal("Sauver les trois transporteurs", optional: true);
        Mark = new MissionMark(Exit.X, Exit.Y, Arrive);
        Begin();
    }

    protected override void Plot()
    {
        var middle = World.Height / 2;
        At(2, () => Say(Warlord.Karrag, "Nous avançons. Tes vaisseaux devant, nos coques derrière."));
        When(() => Lead > 1500, () =>
        {
            Ambush(3000, 0.22, (Scout, Some(3)), (Frigate, Some(2)));
            Ambush(3000, 0.78, (Fighter, Some(6)));
            Say(Warlord.Selis, "Contacts des deux côtés. Garde l'escorte serrée, ne les poursuis pas.", Mien.Worry);
        });
        When(() => Lead > 3000, () =>
        {
            Ambush(4700, 0.5, (Battlecruiser, Some(2)), (Frigate, Some(3)), (Rammer, Some(1)));
            Say(Warlord.Vorrak, "Karrag ! Tu fuis avec tes cailloux ? Je vais en faire du gravier.", Mien.Joy);
        });
        When(() => Lead > 3600, () => Say(Warlord.Karrag, "La pierre plie moins vite que le fer, Vorrak. Tu l'apprendras.", Mien.Anger));
        When(() => Lead > 4700, () =>
        {
            Jump(Player, Lead - 200, middle, 0, (Frigate, 3), (Support, 1));
            Say(Warlord.Selis, "J'ai pu détourner quelques frégates. Elles sortent d'hyperespace près de toi.", Mien.Joy);
        });
        When(() => Lead > 5200, () =>
        {
            Ambush(3900, 0.5, (Torpedo, Some(3)), (Frigate, Some(2)));
            Ambush(6500, 0.2, (Battlecruiser, Some(1)), (Bomber, Some(4)));
            Say(Warlord.Vorrak, "Derrière toi, commandant. Il fallait regarder derrière toi.", Mien.Joy);
        });
        When(() => convoy.Count + saved < 3, () =>
        {
            Settle(all, false);
            Say(Warlord.Karrag, "Une coque perdue. Des familles entières... Continue. Ne t'arrête pas.", Mien.Worry);
        });
        When(() => convoy.Count + saved < Needed,
            () => Finish(false, Warlord.Karrag, "Il ne reste personne à escorter. La pierre n'oubliera pas ce jour.", Mien.Worry));
        When(() => saved >= Needed && convoy.Count == 0, () =>
        {
            if (saved == 3) Settle(all);
            Settle(bring);
            Finish(true, Warlord.Karrag, saved == 3
                ? "Les trois coques sont passées. Tu as une dette de pierre chez nous, commandant. Nous la paierons."
                : "Deux coques sur trois. Nous pleurerons plus tard. Tu as tenu parole.", saved == 3 ? Mien.Joy : Mien.Calm);
        });
        When(() => !Alive(Player),
            () => Finish(false, Warlord.Vorrak, "Plus d'escorte. Ouvrez les soutes, prenez ce qui brille.", Mien.Joy));
    }

    double Lead
    {
        get
        {
            var x = saved > 0 ? Exit.X : 0;
            foreach (var id in convoy) if (World.Entities.Get(id) is { } e) x = Math.Max(x, e.X);
            return x;
        }
    }

    void Go(Entity ship, double x, double y)
    {
        seen[ship.Id] = (ship.X, ship.Y, World.Time);
        Movement.IssueMove(World, [ship.Id], x, y);
    }

    void Ambush(double x, double lane, params (ShipClass, int)[] ships)
    {
        var target = convoy.Select(id => World.Entities.Get(id)).OfType<Entity>().FirstOrDefault();
        var at = target is null ? Middle(Player) : new Point(target.X, target.Y);
        var y = World.Height * lane;
        Hunt(Spawn(Foe, x, y, Math.Atan2(at.Y - y, at.X - x), ships), at.X, at.Y);
        Alert("Embuscade kla'ed", x, y);
    }

    public override double Pace(Entity e)
    {
        if (e.Side != Orghast) return 1;
        var left = e.MaxEngines == 0 ? 1 : Math.Max(0.15, (double)(e.Engines ?? 0) / e.MaxEngines);
        return Crawl * Math.Max(1, Limp / left);
    }

    protected override void Think()
    {
        for (var i = convoy.Count - 1; i >= 0; i--)
        {
            if (World.Entities.Get(convoy[i]) is not { } ship)
            {
                convoy.RemoveAt(i);
                continue;
            }
            if (Hypot(ship.X - Exit.X, ship.Y - Exit.Y) <= Arrive)
            {
                foreach (var part in ChildrenOf(World, ship.Id)) World.Entities.Remove(part.Id);
                World.Entities.Remove(ship.Id);
                convoy.RemoveAt(i);
                saved++;
                Tally(bring, Math.Min(saved, Needed));
                continue;
            }
            bool guarded = false, held = false;
            foreach (var e in World.Entities)
            {
                if (e.Kind != EntityKind.Ship || e.Launched || e.Pod) continue;
                var d = Hypot(e.X - ship.X, e.Y - ship.Y);
                if (e.Side == Player && d < Escort) guarded = true;
                else if (e.Side == Foe && d < Threat) held = true;
            }
            if (!guarded || held)
            {
                if (ship.Order is not null) Movement.IssueStop(World, [ship.Id]);
                if (!guarded && !held && ++waiting == 80) Say(Warlord.Karrag, "Nos coques attendent ton escorte, commandant. Reviens près de nous.", Mien.Doubt);
            }
            else if (ship.Order is null) Go(ship, Exit.X, Exit.Y);
            else if (!seen.TryGetValue(ship.Id, out var last) || Hypot(ship.X - last.X, ship.Y - last.Y) > 20) seen[ship.Id] = (ship.X, ship.Y, World.Time);
            else if (World.Time - last.Time > Jam)
            {
                side = -side;
                Go(ship, ship.X + 250, Math.Clamp(ship.Y + side * 450, 300, World.Height - 300));
            }
        }
    }
}
