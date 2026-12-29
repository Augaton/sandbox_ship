namespace SandboxShip.Ui;

public static class Credits
{
    public readonly record struct Line(string Role, string Name, string Work, string? Page = null);

    static readonly Line
        foozle = new("Graphismes", "Foozle", "Void Fleet, Void Environment, Void Main Ship", "https://foozlecc.itch.io"),
        zintoki = new("Graphismes", "zintoki", "Space Breaker", "https://zintoki.itch.io/space-breaker"),
        kenney = new("Bruitages", "Kenney", "Interface Sounds, Sci-Fi Sounds, Impact Sounds", "https://www.kenney.nl"),
        human = new("Portraits", "MakeHuman", "Data Collection AB, Joel Palmius, Jonas Hauquier", "http://www.makehumancommunity.org");

    public static readonly Line[][] Opening = [[foozle, zintoki], [kenney, human]];

    public static readonly Line[] All =
    [
        new("Un jeu de", "Augaton", "Emblèmes, logo et jeu", "https://github.com/Augaton/sandbox_ship"),
        foozle, zintoki, kenney,
        new("Bruitages", "OpenGameArt, Freesound", "Enregistrements CC0 des armes de chaque race", "https://opengameart.org"),
        human,
        new("Moteur", "Godot Engine", "Logo Godot : Andrea Calabró, CC BY 4.0", "https://godotengine.org"),
        new("Polices", "Rajdhani", "Indian Type Foundry, licence SIL OFL 1.1"),
        new("Polices", "Share Tech Mono", "Carrois Type Design, licence SIL OFL 1.1"),
    ];

    public static readonly string[] Notes =
    [
        "Les packs de Foozle, zintoki et Kenney, les sons d'OpenGameArt et de Freesound et le maillage de MakeHuman sont offerts en CC0 : merci à eux.",
        "Vaisseaux des Errants, Rempart, Transporteur, Titan, Léviathan, Colosse, Artillerie, Corvette, Brouilleur, Croiseur furtif et Éperonneur : dessinés par le jeu dans la manière de ces packs. Une partie des sons est synthétisée par le jeu.",
        "Le texte du logo Godot est éclairci pour le fond sombre.",
    ];
}
