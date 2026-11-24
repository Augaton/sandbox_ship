// The guided first battle: a small fleet to start with, a foe on the far side that does nothing but
// defend its station, and a card at the top left that teaches one thing at a time (Guide.cs). Each
// step is done by doing it, seen in the commands the player sends or in the battle. The keys it
// names come from the list of controls (Controls.cs).
using SandboxShip.Battle;
using SandboxShip.Core;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;

namespace SandboxShip.Ui;

public partial class Tutorial : Guide
{
    /// <summary>The tutorial's battle (Sim/TutorialBattle.cs): Kla'ed against Nairan on the small mirrored map, no fog, no AI on the other side.</summary>
    public static BattleOptions Options() => new()
    {
        Player = TutorialBattle.Race, Slots = TutorialBattle.Slots(), Map = TutorialBattle.Map, Size = TutorialBattle.Size, Fog = false, Raid = false,
        Seed = TutorialBattle.Seed, Credits = TutorialBattle.Credits, Tutorial = true,
    };

    readonly BattleScreen scene;
    Godot.Vector2 startCenter;
    float startZoom;

    public Tutorial(BattleScreen scene) => this.scene = scene;

    /// <summary>The keys of an action, as the list of controls has them; that list is the one place they are written.</summary>
    static string Key(string action) =>
        Controls.Battle.FirstOrDefault(c => c.Action.StartsWith(action, StringComparison.Ordinal)).Keys ?? "(voir « Commandes »)";

    protected override string Ending =>
        "Tu connais l'essentiel. Toutes les commandes sont dans le menu, « Commandes » ; la suite se joue en escarmouche ou en campagne.";

    protected override void Leave() => scene.ToMenu();

    protected override void Finished() => PlayerProfile.Moment(Profiles.Moment.Tutorial);

    public override void _Ready()
    {
        startCenter = scene.Center;
        startZoom = scene.Zoom;
        TutorialBattle.Fleet(scene.World, scene.Opts.Player);
        Steps.AddRange(
        [
            new("La vue", $"Déplace la vue ({Key("Déplacer la vue")}) et zoome ({Key("Zoom")}).",
                () => scene.Center.DistanceTo(startCenter) > 300 && Math.Abs(scene.Zoom - startZoom) > 0.1f),
            new("Sélectionner", $"{Key("Sélectionner")} sur tes vaisseaux, près de ta station : glisser trace un rectangle autour de plusieurs.",
                () => scene.Selected.Count > 0),
            new("Déplacer", $"{Key("Déplacer, ou attaquer")} sur un point libre : les vaisseaux sélectionnés y vont, en formation.",
                () => Did.Contains("move")),
            new("Une mine", "Les mines rapportent des crédits. Onglet « Bâtiments » en bas, choisis la mine, puis clique sur un champ d'astéroïdes près de ta station.",
                () => Did.Contains("mine")),
            new("Produire", "Onglet « Vaisseaux » : commande une frégate. Une fois prête, elle attend en réserve, dans le panneau qui s'ouvre en bas à gauche, au-dessus de « Inactifs ».",
                () => Did.Contains("frigate")),
            new("La réserve", "Glisse la frégate de la réserve sur la carte, près de ta station ou de tes vaisseaux : elle arrive par l'hyperespace.",
                () => Did.Contains("deploy")),
            new("Attaquer", $"Vaisseaux sélectionnés, {Key("Déplacer, ou attaquer")} sur un ennemi l'attaque ; {Key("Attaque-mouvement")} engage tout ce qui croise la route.",
                () => Did.Contains("attack")),
            new("Postures et ordres", $"{Key("Posture suivante")} change la posture des vaisseaux sélectionnés : agressive, défensive, tenir la position ou passive. "
                + $"{Key("Patrouille")} les fait patrouiller, {Key("Garder")} garde un allié, {Key("Ordre en file")} met un ordre à la suite des autres. "
                + "Le panneau de sélection a les mêmes boutons.",
                () => Did.Contains("orders")),
            new("Une capacité", $"Chaque vaisseau a une capacité : sélectionne une frégate et appuie sur {Key("Capacité")}. Le panneau de sélection dit ce qu'elle fait.",
                () => Did.Contains("ability")),
            new("Un groupe", $"{Key("Créer un groupe")} garde la sélection sous un chiffre ; {Key("Rappeler un groupe")} la rappelle.",
                () => scene.Controls.GroupSizes().Count > 0),
            new("La victoire", "Détruis la station ennemie, à l'autre bout de la carte : ses tourelles d'abord, puis sa coque. Produis des renforts au besoin.",
                () => Worlds.Won(scene.World, scene.Opts.Player)),
        ]);
        BuildCard();
        // --coach=N: a dev run starts at step N, for its captures.
        if (Dev.Coach > 1) SkipTo(Dev.Coach - 1);
    }

    /// <summary>A command the player sent and the simulation took: the steps it may complete.</summary>
    public void Saw(Command c, Result r)
    {
        if (r.Ok && TutorialBattle.Taught(c) is { } done) Did.Add(done);
    }
}
