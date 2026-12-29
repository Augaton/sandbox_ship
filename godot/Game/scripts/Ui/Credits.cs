namespace SandboxShip.Ui;

public static class Credits
{
    public readonly record struct Line(string Role, string Name, string Work, string? Page = null);

    static readonly Line
        foozle = new("Graphismes", "Foozle", "Void Fleet, Void Environment, Void Main Ship", "https://foozlecc.itch.io"),
        zintoki = new("Graphismes", "zintoki", "Space Breaker", "https://zintoki.itch.io/space-breaker"),
        kenney = new("Bruitages", "Kenney", "Interface Sounds, Sci-Fi Sounds, Impact Sounds", "https://www.kenney.nl"),
        pablo = new("Musiques", "Matthew Pablo", "Orbital Colossus, Imminent Threat, Blackmoor Tides, CC BY 3.0", "http://www.matthewpablo.com"),
        zhelanov = new("Musiques", "Alexandr Zhelanov", "Rise of Spirit, Heart of Machine, CC BY 3.0", "https://soundcloud.com/alexandr-zhelanov"),
        maxstack = new("Musiques", "Maxstack", "Through Space, Nebula, A New Journey, Orbital Elevator, Enemy Unknown, CC BY-SA 3.0", "https://opengameart.org/users/maxstack"),
        human = new("Portraits", "MakeHuman", "Data Collection AB, Joel Palmius, Jonas Hauquier", "http://www.makehumancommunity.org");

    public static readonly Line[][] Opening = [[foozle, zintoki], [kenney, human]];

    public static readonly Line[] All =
    [
        new("Un jeu de", "Augaton", "Emblèmes, logo et jeu", "https://github.com/Augaton/sandbox_ship"),
        foozle, zintoki, kenney,
        new("Bruitages", "OpenGameArt, Freesound", "Enregistrements CC0 des armes, explosions et impacts", "https://opengameart.org"),
        new("Bruitages", "Endless Sky", "Explosions du domaine public : Nbs Dark, AlanCat et Freesound", "https://endless-sky.github.io"),
        pablo, zhelanov, maxstack,
        new("Musiques", "Muncheybobo", "Dark City, CC BY 3.0", "https://opengameart.org/users/muncheybobo"),
        new("Musiques", "Nikola Whallon", "Landing Sinister (défaite), CC BY 3.0"),
        human,
        new("Moteur", "Godot Engine", "Logo Godot : Andrea Calabró, CC BY 4.0", "https://godotengine.org"),
        new("Polices", "Rajdhani", "Indian Type Foundry, licence SIL OFL 1.1"),
        new("Polices", "Share Tech Mono", "Carrois Type Design, licence SIL OFL 1.1"),
    ];

    public static readonly string[] Notes =
    [
        "Les packs de Foozle, zintoki et Kenney, les sons d'OpenGameArt et de Freesound et le maillage de MakeHuman sont offerts en CC0 : merci à eux.",
        "Vaisseaux des Errants, Rempart, Transporteur, Titan, Léviathan, Colosse, Artillerie, Corvette, Brouilleur, Croiseur furtif et Éperonneur : dessinés par le jeu dans la manière de ces packs. Une partie des sons est synthétisée par le jeu.",
        "La musique de victoire est la fin de Rise of Spirit, celle de défaite un extrait de Landing Sinister ; les autres morceaux sont joués tels quels, à volume ajusté.",
        "Le texte du logo Godot est éclairci pour le fond sombre.",
    ];
}
