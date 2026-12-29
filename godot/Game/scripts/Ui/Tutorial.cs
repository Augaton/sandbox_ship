// The guided first battle: a small fleet to start with, a foe on the far side that does nothing but
// defend its station, and a card at the top left that teaches one thing at a time (Guide.cs). Each
// step is done by doing it, seen in the commands the player sends or in the battle. The keys it
// names come from the list of controls (Controls.cs).
using SandboxShip.Battle;
using SandboxShip.Core;
using SandboxShip.Sim;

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

    /// <summary>The two ways of a row of keys, "F puis clic, Ctrl + clic droit": the card joins them with "ou".</summary>
    static (string First, string Last) Ways(string keys)
    {
        var cut = keys.LastIndexOf(", ", StringComparison.Ordinal);
        return cut < 0 ? (keys, keys) : (keys[..cut], keys[(cut + 2)..]);
    }

    public const string Conclusion =
        "Tu connais l'essentiel. Toutes les commandes sont dans le menu, « Commandes » ; la suite se joue en escarmouche ou en campagne.";

    protected override string Ending => Conclusion;

    protected override bool Covered => scene.Hud.DialogOpen;

    protected override void Leave() => scene.ToMenu();

    protected override void Finished() => PlayerProfile.Moment(Profiles.Moment.Tutorial);

    public override void _Ready()
    {
        startCenter = scene.Center;
        startZoom = scene.Zoom;
        TutorialBattle.Fleet(scene.World, scene.Opts.Player);
        var attackMove = Ways(Key("Attaque-mouvement"));
        var guard = Ways(Key("Garder"));
        Steps.AddRange(
        [
            Keyed("La vue", $"Déplace la vue ({Key("Déplacer la vue")}) et zoome ({Key("Zoom")}).",
                () => scene.Center.DistanceTo(startCenter) > 300 && Math.Abs(scene.Zoom - startZoom) > 0.1f),
            Keyed("Sélectionner", $"{Key("Sélectionner")} sur tes vaisseaux, près de ta station ({Bindings.Label(Bindings.CenterStation)} y ramène la vue) : glisser trace un rectangle autour de plusieurs.",
                () => scene.Selected.Any(id => scene.World.Entities.Get(id) is { Kind: EntityKind.Ship } e && e.Side == scene.Opts.Player)),
            Keyed("Déplacer", $"{Key("Déplacer, ou attaquer")} sur un point libre : les vaisseaux sélectionnés y vont, en formation.",
                () => Did.Contains("move")),
            new("Une mine", "Les mines rapportent des crédits. En bas à droite, ouvre les bâtiments, puis choisis la mine : un cadre ambre te montre où cliquer. Pose-la sur un champ d'astéroïdes près de ta station.",
                () => Did.Contains("mine"), Spot: scene.Hud.MineSpot),
            new("Produire", "Dans le même menu, qu'un clic sur ta station ouvre aussi, passe aux vaisseaux et commande une frégate.",
                () => Did.Contains("frigate"), Spot: scene.Hud.FrigateSpot),
            new("La réserve", "Dès que la frégate est prête, son icône apparaît à droite de la minicarte. Glisse-la sur la carte, près de ta station ou de tes vaisseaux : elle arrive par l'hyperespace.",
                () => Did.Contains("deploy"), Spot: scene.Hud.ReserveSpot),
            Keyed("Attaquer", $"{Bindings.Label(Bindings.SelectAll)} sélectionne tes vaisseaux. Va voir la station ennemie d'un clic sur la minicarte. {Key("Déplacer, ou attaquer")} sur elle : ils l'attaquent. Attaque-mouvement ({attackMove.First}, ou {attackMove.Last}) : ils engagent tout ce qu'ils croisent.",
                () => Did.Contains("attack"), FoeSpot),
            Keyed("Postures", $"{Key("Posture suivante")} change la posture des vaisseaux sélectionnés : agressive, défensive, tenir la position ou passive. L'icône de la posture, qui apparaît quand tu passes la souris sur la sélection en bas, fait de même.",
                () => Did.Contains("stance"), scene.Hud.SelectionSpot),
            Keyed("Ordres", $"{Key("Patrouille")} : ils patrouillent, aller-retour. {guard.First}, ou {guard.Last} : ils le gardent. {Key("Ordre en file")} : l'ordre passe après ceux déjà donnés. Plus tard, l'artillerie pourra aussi bombarder une zone ({Key("Bombarder une zone")}).",
                () => Did.Contains("orders")),
            // Abilities go off by themselves by default: the frigates' may be recharging from the attack, and the key
            // pressed then does the step all the same (TutorialBattle.TaughtByKey, seen in _UnhandledInput).
            Keyed("Une capacité", $"Chaque vaisseau a une capacité, une icône en bas de l'écran : sélectionne une frégate et appuie sur {Key("Capacité")}. Tes vaisseaux s'en servent aussi seuls : elle est peut-être déjà en recharge. Clic droit sur l'icône : la garder à la main.",
                () => Did.Contains("ability"), scene.Hud.SelectionSpot),
            Keyed("Un groupe", $"{Key("Créer un groupe")} garde la sélection sous un chiffre ; {Key("Rappeler un groupe")} la rappelle.",
                () => scene.Controls.GroupSizes().Count > 0),
            new("La victoire", "Détruis la station ennemie, à l'autre bout de la carte : ses tourelles d'abord, puis sa coque. Produis des renforts au besoin.",
                () => Worlds.Won(scene.World, scene.Opts.Player)),
        ]);
        BuildCard();
        // --coach=N: a dev run starts at step N, for its captures.
        if (Dev.Coach > 1) SkipTo(Dev.Coach - 1);
    }

    public override void _Process(double delta)
    {
        if (Worlds.Won(scene.World, scene.Opts.Player)) Finish();
        base._Process(delta);
    }

    Godot.Rect2? FoeSpot()
    {
        if (Worlds.StationOf(scene.World, TutorialBattle.Foe) is not { } foe) return null;
        var screen = scene.ScreenSize;
        var at = (new Godot.Vector2((float)foe.X, (float)foe.Y) - scene.Center) * scene.Zoom + screen / 2;
        var half = Godot.Vector2.One * (float)foe.Radius * scene.Zoom;
        return new Godot.Rect2(Godot.Vector2.Zero, screen).HasPoint(at) ? new Godot.Rect2(at - half, half * 2) : scene.Hud.RadarSpot();
    }

    /// <summary>A command the player sent and the simulation took: the steps it may complete.</summary>
    public void Saw(Command c, Result r)
    {
        if (r.Ok && TutorialBattle.Taught(c) is { } done) Did.Add(done);
    }

    /// <summary>
    /// The ability key, seen as the battle sees it: with the ships it would fire (the piloted one, or the
    /// selection), it does the ability's step even when nothing is ready, which sends no command.
    /// </summary>
    public override void _UnhandledInput(Godot.InputEvent ev)
    {
        if (ev is not Godot.InputEventKey { Pressed: true, Echo: false } key || !Bindings.Pressed(key, Bindings.Ability)) return;
        var c = scene.Controls;
        var casters = scene.World.Entities.Get(c.PilotId) is { } piloted ? [piloted] : c.Casters();
        if (TutorialBattle.TaughtByKey(casters) is { } done) Did.Add(done);
    }
}
