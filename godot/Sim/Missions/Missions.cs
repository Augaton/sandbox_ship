using SandboxShip.Sim.Data;

namespace SandboxShip.Sim;

public sealed record MissionDef(
    string Id, string Name, string Aim, string About, IReadOnlyList<Faction> Races, IReadOnlyList<string> Goals,
    IReadOnlyList<MissionLine> Brief, Func<Difficulty, MissionRun> Create);

public static class Missions
{
    public const string Operation = "Opération Cendres";

    public static readonly IReadOnlyList<MissionDef> All =
    [
        new("braise", "La première braise", "Tenir la station de Lysandre",
            "Vorrak attaque Lysandre sans prévenir. Ta station est seule, et les renforts sont loin.",
            [Faction.Nairan, Faction.Klaed],
            ["Tenir la station jusqu'aux renforts", "Abattre Kesh, l'éclaireuse de Vorrak"],
            [
                new(Warlord.Selis, "Commandant, Lysandre ne répond plus sur les canaux civils. Les Kla'ed ont passé la frontière cette nuit."),
                new(Warlord.Vorrak, "Nairan ! Votre lumière m'a assez aveuglé. Je prends Lysandre, puis le reste.", Mien.Anger),
                new(Warlord.Selis, "Je viens avec la flotte, mais il me faut du temps. Tiens la station jusque-là. Je compte sur toi.", Mien.Worry),
            ],
            d => new EmberMission(d)),
        new("convoi", "La route des bâtisseurs", "Escorter les transporteurs orghast",
            "Dorn Karrag évacue les siens. Trois transporteurs doivent traverser un secteur tenu par Vorrak.",
            [Faction.Nairan, Faction.Klaed, Faction.Orghast],
            ["Mener au moins deux transporteurs au point de saut", "Sauver les trois transporteurs (facultatif)"],
            [
                new(Warlord.Karrag, "Vorrak a brûlé nos carrières. Mon peuple tient dans trois coques. Elles sont lentes, comme nous."),
                new(Warlord.Selis, "Les Orghast n'oublient ni une dette, ni un affront. Ouvre-leur la route."),
                new(Warlord.Karrag, "Reste près des transporteurs. Sans escorte, ils s'arrêtent. Si tu tiens parole, la pierre s'en souviendra.", Mien.Doubt),
            ],
            d => new ConvoyMission(d)),
        new("prime", "Le prix de Sirra Vane", "Détruire les docks de Vorrak",
            "La flotte de Vorrak se répare dans trois docks cachés. Une corsaire vahri les garde, contre une belle somme.",
            [Faction.Nairan, Faction.Klaed, Faction.Vahri],
            ["Détruire les trois docks", "Faire plier Sirra Vane"],
            [
                new(Warlord.Selis, "Trois docks réparent la flotte de Vorrak. Détruis-les, et il ne pourra plus remplacer ses pertes."),
                new(Warlord.Sirra, "Oh, tu écoutes ce canal ? Parfait. Vorrak me paie pour les garder. Rien de personnel.", Mien.Joy),
                new(Warlord.Selis, "Sirra Vane se bat pour l'argent, pas pour mourir. Secoue-la assez fort et elle changera d'avis.", Mien.Doubt),
            ],
            d => new BountyMission(d)),
        new("forge", "La forge de Vorrak", "Détruire la forge et abattre Vorrak",
            "Vorrak s'est replié sur sa forge. Il est temps de finir cette guerre, avec ceux que tu as gagnés à ta cause.",
            [Faction.Nairan, Faction.Klaed, Faction.Orghast, Faction.Vahri],
            ["Détruire la forge", "Abattre Vorrak"],
            [
                new(Warlord.Vorrak, "Tu as tenu, tu as escorté, tu as acheté des traîtres. Viens donc voir ce que vaut un Kla'ed chez lui !", Mien.Anger),
                new(Warlord.Karrag, "Les Orghast paient leurs dettes. Nos remparts marchent avec toi."),
                new(Warlord.Selis, "Installe ta base, commandant, et prends ton temps. Je me bats sous tes ordres.", Mien.Joy),
            ],
            d => new ForgeMission(d)),
    ];

    public static MissionDef? Find(string? id) => All.FirstOrDefault(m => m.Id == id);

    public static SkirmishOptions OptionsOf(MissionRun run) => new()
    {
        Seed = run.World.Seed, Difficulty = run.Difficulty, Slots = [.. run.World.Factions.Values.Select(f => new Slot(f.Id, f.Race, f.Team))],
    };

    public static int IndexOf(string id)
    {
        for (var i = 0; i < All.Count; i++) if (All[i].Id == id) return i;
        return -1;
    }

    public static bool Open(ProfileStats stats, int index) => index == 0 || (index > 0 && index < All.Count && stats.Missions.ContainsKey(All[index - 1].Id));

    public static Faction RaceOf(Warlord who) => who switch
    {
        Warlord.Selis => Faction.Nairan,
        Warlord.Karrag => Faction.Orghast,
        Warlord.Sirra => Faction.Vahri,
        _ => Faction.Klaed,
    };

    public static HeroId HeroOf(Warlord who) => new(RaceOf(who), HeroRole.Admiral);

    public static string NameOf(Warlord who) => Heroes.Defs[HeroOf(who)].Name;
}
