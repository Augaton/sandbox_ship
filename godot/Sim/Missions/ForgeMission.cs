using SandboxShip.Sim.Data;
using static SandboxShip.Sim.Data.ShipClass;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim;

public sealed class ForgeMission : MissionRun
{
    const double Sally = 0.6, Impatience = 1080;

    static readonly HeroId Vorrak = Missions.HeroOf(Warlord.Vorrak), Selis = Missions.HeroOf(Warlord.Selis), Sirra = Missions.HeroOf(Warlord.Sirra);
    static readonly Side Orghast = Faction.Orghast, Vahri = Faction.Vahri;
    readonly MissionGoal raze, slay;
    readonly int boss;

    public override string Id => "forge";

    Point Home => new(800, World.Height / 2);

    Point Forge => new(World.Width - 850, World.Height / 2);

    public ForgeMission(Difficulty difficulty) : base(Scenario.MapSizes[MapSize.Medium], 131, difficulty, Faction.Nairan, Faction.Klaed)
    {
        var (home, forge) = (Home, Forge);
        Join(Faction.Nairan, 1, 6500);
        AddSide(World, Foe, Faction.Klaed, 500, 2, null, true, difficulty == Difficulty.Hard ? Difficulty.Normal : Difficulty.Easy).AutoAbilities = true;
        Join(Faction.Orghast, 1);
        Join(Faction.Vahri, 1);
        SpawnStation(World, Player, home.X, home.Y, 2);
        var anvil = SpawnStation(World, Foe, forge.X, forge.Y, 3);
        anvil.Hull = anvil.MaxHull *= 1.6;
        foreach (var (at, side) in new[] { (home, Player), (forge, Foe) })
        {
            var ahead = at == home ? 1 : -1;
            SpawnStructure(World, side, BuildableType.Lab, at.X - ahead * 330, at.Y);
            foreach (var turn in new[] { -1, 1 })
            {
                AddField(World, at.X - ahead * 350, at.Y + turn * 430, 130);
                AddField(World, at.X + ahead * 650, at.Y + turn * 1050, 160);
                SpawnStructure(World, side, BuildableType.Platform, at.X + ahead * 270, at.Y + turn * 230);
            }
        }
        foreach (var turn in new[] { -1, 1 })
        {
            var guard = SpawnStructure(World, Foe, BuildableType.Platform, forge.X - 120, forge.Y + turn * 380);
            Structures.ApplyTier(World, guard);
        }
        AddField(World, World.Width / 2, home.Y - 900, 200);
        AddField(World, World.Width / 2, home.Y + 900, 200);
        Spawn(Player, home.X + 520, home.Y, 0, (Battlecruiser, 1), (Frigate, 3), (Support, 1), (Torpedo, 2));
        SpawnHero(World, Player, Selis, home.X + 380, home.Y);
        Spawn(Foe, forge.X - 600, forge.Y, Math.PI, (Battlecruiser, Some(2)), (Frigate, Some(3)));
        var chief = SpawnHero(World, Foe, Vorrak, forge.X + 240, forge.Y, Math.PI);
        chief.Stance = Stance.Hold;
        boss = chief.Id;

        raze = Goal("Détruire la forge");
        slay = Goal("Abattre Vorrak");
        Mark = new MissionMark(forge.X, forge.Y, 260);
        Begin();
    }

    protected override void Plot()
    {
        At(2, () => Say(Warlord.Selis, "La forge est à l'autre bout du secteur. Prends des mines d'abord, la suite se paie."));
        At(75, () => Say(Warlord.Vorrak, "Tu bâtis, petit commandant ? Bien. J'aime quand il y a quelque chose à casser.", Mien.Joy));
        At(240, () =>
        {
            Jump(Orghast, Home.X + 700, Home.Y - 450, 0, (Bulwark, 2), (Battlecruiser, 2), (Frigate, 3));
            Say(Warlord.Karrag, "Karrag tient parole. Mes remparts prennent la route de la forge. Marche avec eux.", Mien.Calm);
        });
        var every = Difficulty == Difficulty.Hard ? 200 : 300;
        for (var time = 300 + every; time <= 1500; time += every)
            At(time, () => Jump(Orghast, Home.X + 700, Home.Y - 450, 0, (Bulwark, 2), (Battlecruiser, 2), (Frigate, 3)));
        At(540, () =>
        {
            var crew = Spawn(Vahri, World.Width / 2, 250, 0.6, (Interceptor, 4), (Battlecruiser, 1), (Torpedo, 2));
            crew.Add(SpawnHero(World, Vahri, Sirra, World.Width / 2 - 200, 250, 0.6));
            Hunt(crew, Forge.X, Forge.Y);
            Alert("Sirra Vane rejoint la bataille", World.Width / 2, 250);
            Say(Warlord.Sirra, "On commence sans moi ? La forge déborde de butin, et je déteste partager. Un peu.", Mien.Joy);
        });
        When(() => World.Time > Impatience || StationOf(World, Foe) is not { } s || s.Hull < s.MaxHull * Sally, () =>
        {
            if (World.Entities.Get(boss) is not { } v) return;
            Hunt([v], Home.X, Home.Y);
            Say(Warlord.Vorrak, "Assez ! Je sors. Que le plus dur des deux reste debout !", Mien.Anger);
        });
        When(() => World.Entities.Get(boss) is null, () =>
        {
            Settle(slay);
            if (StationOf(World, Foe) is not null) Say(Warlord.Selis, "Vorrak est tombé. Sa forge ne tiendra pas longtemps sans lui.", Mien.Joy);
        });
        When(() => StationOf(World, Foe) is null, () =>
        {
            Settle(raze);
            if (World.Entities.Get(boss) is not null) Say(Warlord.Vorrak, "Ma forge... Il me reste mes canons, et ils sont chargés.", Mien.Worry);
        });
        When(() => raze.State == GoalState.Done && slay.State == GoalState.Done,
            () => Finish(true, Warlord.Selis, "La forge est froide. Quatre peuples ont vu ce que tu as fait ici, commandant. Repose-toi, tu l'as mérité.", Mien.Joy));
        When(() => StationOf(World, Player) is null,
            () => Finish(false, Warlord.Vorrak, "Ta base fera de bons lingots. Merci pour le métal, commandant.", Mien.Joy));
    }

    public override bool Kept(Entity e) => e.Id == boss;

    protected override void Think()
    {
        var chief = World.Entities.Get(boss);
        foreach (var ally in new[] { Orghast, Vahri })
        {
            var idle = Fleet(ally).Where(e => e.Order is null && !e.Mending).ToList();
            if (idle.Count > 0) Hunt(idle, Forge.X, Forge.Y);
        }
        Mark = StationOf(World, Foe) is { } s ? new MissionMark(s.X, s.Y, 260) : chief is not null ? new MissionMark(chief.X, chief.Y, 170) : null;
    }
}
