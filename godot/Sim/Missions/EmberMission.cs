using SandboxShip.Sim.Data;
using static SandboxShip.Sim.Data.ShipClass;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim;

public sealed class EmberMission : MissionRun
{
    public const double Relief = 300;

    static readonly HeroId Kesh = new(Faction.Klaed, HeroRole.Ace);
    readonly MissionGoal hold, hunt;
    bool arrived;

    public override string Id => "braise";

    Point Home => new(850, World.Height / 2);

    Point Gate => new(World.Width - 300, World.Height / 2);

    public EmberMission(Difficulty difficulty) : base(Scenario.MapSizes[MapSize.Small], 41, difficulty, Faction.Nairan, Faction.Klaed)
    {
        var home = Home;
        Join(Faction.Nairan, 1, 2200);
        Join(Faction.Klaed, 2);
        SpawnStation(World, Player, home.X, home.Y);
        SpawnStructure(World, Player, BuildableType.Lab, home.X - 320, home.Y);
        foreach (var side in new[] { -1, 1 })
        {
            AddField(World, home.X - 350, home.Y + side * 420, 130);
            AddField(World, home.X + 450, home.Y + side * 850, 150);
            AddField(World, World.Width / 2 + 300, home.Y + side * 700, 180);
            SpawnStructure(World, Player, BuildableType.Platform, home.X + 260, home.Y + side * 230);
        }
        Spawn(Player, home.X + 480, home.Y, 0, (Battlecruiser, 1), (Frigate, 3), (Support, 1), (Corvette, 2));

        hold = Goal("Tenir la station jusqu'aux renforts");
        hunt = Goal("Abattre Kesh, l'éclaireuse de Vorrak");
        Clock = ("avant les renforts", Relief);
        Begin();
    }

    protected override void Plot()
    {
        At(2, () => Say(Warlord.Selis, "La flotte est en route. Produis des vaisseaux et garde-les près des plateformes."));
        At(35, () => Raid(-0.5, (Scout, Some(3)), (Frigate, Some(3))));
        At(38, () => Say(Warlord.Vorrak, "Voilà mes éclaireurs. Compte-les bien, ils sont les premiers.", Mien.Anger));
        At(105, () => Raid(0.5, (Fighter, Some(5)), (Frigate, Some(3)), (Torpedo, Some(2))));
        At(170, () => Raid(-0.4, (Battlecruiser, Some(1)), (Frigate, Some(4)), (Bomber, Some(4))));
        At(173, () => Say(Warlord.Selis, "Des bombardiers visent la station. Tes corvettes sont faites pour les arrêter.", Mien.Worry));
        At(235, () =>
        {
            Raid(0, (Battlecruiser, Some(2)), (Frigate, Some(4)), (Torpedo, Some(2)));
            var ace = SpawnHero(World, Foe, Kesh, Gate.X, Gate.Y, Math.PI);
            Hunt([ace], Home.X, Home.Y);
            Say(Warlord.Vorrak, "Kesh ! Marque leur station et finis-en. Je veux la voir brûler.", Mien.Joy);
        });
        At(Relief, () =>
        {
            arrived = true;
            Settle(hold);
            Clock = null;
            Jump(Player, Home.X + 550, Home.Y, 0, (Battlecruiser, 2), (Frigate, 2));
            World.Jumps.Add(new Jump { Id = World.NextJumpId++, Side = Player, Cls = Dreadnought, Hero = Missions.HeroOf(Warlord.Selis), X = Home.X + 350, Y = Home.Y, Left = 3, Total = 3 });
            Say(Warlord.Selis, hunt.State == GoalState.Done
                ? "Tu as tenu, et Kesh est tombée. Il ne me restait plus qu'à venir te féliciter."
                : "Tu as tenu. La flotte est à toi, et moi avec. Kesh est encore là : abats-la.", Mien.Joy);
        });
        When(() => World.Time > 236 && HeroOf(Kesh) is null, () =>
        {
            Settle(hunt);
            Say(Warlord.Vorrak, "Kesh ? Réponds ! Kesh ! Tu me paieras ça, Nairan.", Mien.Awe);
        });
        When(() => arrived && hunt.State == GoalState.Done && World.Jumps.Count == 0,
            () => Finish(true, Warlord.Selis, "Lysandre tient toujours. Vorrak croyait nous surprendre, il vient de nous réveiller.", Mien.Joy));
        When(() => StationOf(World, Player) is null,
            () => Finish(false, Warlord.Vorrak, "Lysandre brûle. Le feu ne demande jamais la permission.", Mien.Joy));
    }

    void Raid(double lane, params (ShipClass, int)[] ships)
    {
        var y = Home.Y + lane * World.Height * 0.8;
        Hunt(Spawn(Foe, Gate.X, y, Math.PI, ships), Home.X, Home.Y);
        Alert("Vague kla'ed en approche", Gate.X, y);
    }

    protected override void Think() =>
        Mark = HeroOf(Kesh) is { } ace && arrived ? new MissionMark(ace.X, ace.Y, 160) : null;
}
