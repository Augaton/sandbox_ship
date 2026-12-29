// The scenes behind the choice of a mode (Ui/ModeStage.cs draws them): each mode told by the game's
// own ships at work, in a space of 1400×680. Your side is Nairan, the enemy Klaed, the neutrals
// Errant, whatever the lobby holds: the scene says the rules, not the game to come. Laid out in the
// mockup of 2026-12-26.
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;
using static SandboxShip.Sim.Data.ShipClass;

namespace SandboxShip.Ui;

/// <summary>Whose a mark or a word is: yours, the enemy's, the neutrals'; an order given (amber); a lane of the galaxy.</summary>
public enum SceneInk { You, Foe, Wild, Order, Lane }

/// <summary>How a piece behaves: a ship bobs, a planet turns, the rest keeps still; a wreck is dark, a ghost see-through.</summary>
public enum PieceKind { Ship, Still, Planet, Wreck, Ghost }

/// <summary>A sprite of a scene: its middle, its turn in degrees clockwise from up, the size of its pixels; `Tint` picks a planet's color.</summary>
public sealed record ScenePiece(string Key, float X, float Y, float Turn, float Scale, PieceKind Kind, int Tint = 0, (Faction Race, ShipClass Cls)? Hull = null, (Faction Race, int Level)? Station = null);

/// <summary>
/// What a mark draws from (X, Y): to (A, B) a lane, a dashed route with its arrow head, a dashed trail without,
/// shots, a streak; a ring of radius A; a beacon's zone, its letter in Text; a crown; a box A wide and B high.
/// </summary>
public enum MarkKind { Lane, Route, Trail, Shot, Streak, Ring, Zone, Crown, Box }

public sealed record SceneMark(MarkKind Kind, SceneInk Ink, float X, float Y, float A = 0, float B = 0, string Text = "");

/// <summary>A word on the scene, centered on (X, Y), in French as every text of the interface.</summary>
public sealed record SceneTag(string Text, float X, float Y, SceneInk Ink);

public sealed record ModeScene(ScenePiece[] Pieces, SceneMark[] Marks, SceneTag[] Tags);

public static class ModeScenes
{
    public const float Width = 1400, Height = 680;

    const SceneInk You = SceneInk.You, Foe = SceneInk.Foe, Wild = SceneInk.Wild, Order = SceneInk.Order;

    public static ModeScene Of(LobbyMode mode) => mode switch
    {
        LobbyMode.Campaign => Campaign(),
        LobbyMode.Skirmish => Skirmish(),
        LobbyMode.Survival => Waves(),
        LobbyMode.Zones => Zones(),
        LobbyMode.Assault => Siege(),
        LobbyMode.Regicide => Flagships(),
        LobbyMode.ColossusHunt => Hunt(),
        LobbyMode.Convoy => Convoy(),
        LobbyMode.Attrition => Reinforced(),
        _ => Sandbox(),
    };

    static ModeScene Campaign() => new(
        [
            Planet(170, 430, 1.5f, 0), Planet(390, 220, 0.9f, 1), Planet(450, 580, 0.8f, 2), Planet(660, 380, 1.1f, 3),
            Planet(800, 130, 0.8f, 4), Planet(880, 590, 0.9f, 2), Planet(1010, 330, 0.8f, 3), Planet(1240, 190, 1.5f, 5),
            Planet(1200, 500, 0.9f, 1), Ship(You, Frigate, 530, 304, 121, 1.25f), Ship(You, Fighter, 500, 252, 121, 1.25f), Ship(You, Fighter, 468, 306, 121, 1.25f),
            Ship(Foe, Frigate, 1030, 548, 254, 1.25f), Ship(Foe, Fighter, 1080, 505, 254, 1.25f), Ship(Foe, Fighter, 1096, 562, 254, 1.25f),
        ],
        [
            Lane(170, 430, 390, 220), Lane(170, 430, 450, 580), Lane(390, 220, 660, 380), Lane(450, 580, 660, 380), Lane(390, 220, 800, 130),
            Lane(800, 130, 1010, 330), Lane(660, 380, 1010, 330), Lane(450, 580, 880, 590), Lane(880, 590, 1200, 500), Lane(1010, 330, 1240, 190),
            Lane(1240, 190, 1200, 500), Lane(660, 380, 880, 590), Ring(You, 170, 430, 82), Ring(You, 390, 220, 51), Ring(You, 450, 580, 46),
            Ring(Foe, 1240, 190, 82), Ring(Foe, 1200, 500, 51), Ring(Foe, 880, 590, 51), Route(Order, 566, 325, 606, 349),
        ],
        [Tag("Ta capitale", 170, 528, You), Tag("Capitale ennemie", 1240, 288, Foe), Tag("Planète libre", 660, 452, Wild)]);

    static ModeScene Skirmish() => new(
        [
            Base(You, 2, 150, 345, 1.5f), Base(Foe, 2, 1240, 335, 1.5f), Rock(690, 70, 20, 2), Rock(760, 630, 200, 2), Rock(640, 640, 90, 1.5f),
            Ship(You, Dreadnought, 480, 345, 90), Ship(You, Frigate, 500, 190, 96), Ship(You, Frigate, 500, 500, 84),
            Ship(You, Battlecruiser, 370, 565, 80), Ship(You, Fighter, 650, 150, 100), Ship(You, Fighter, 690, 205, 100),
            Ship(You, Fighter, 640, 250, 100), Ship(You, Bomber, 655, 470, 80), Ship(You, Bomber, 620, 530, 80), Ship(Foe, Dreadnought, 920, 330, 270),
            Ship(Foe, Frigate, 880, 190, 264), Ship(Foe, Frigate, 890, 480, 276), Ship(Foe, Battlecruiser, 1020, 110, 262),
            Ship(Foe, Fighter, 722, 262, 268), Ship(Foe, Fighter, 736, 372, 268), Ship(Foe, Bomber, 780, 430, 280), Ship(Foe, Bomber, 800, 550, 285),
        ],
        [
            Shot(You, 548, 345, 690, 338), Shot(You, 530, 190, 620, 190), Shot(You, 528, 500, 600, 494), Shot(Foe, 850, 326, 745, 322),
            Shot(Foe, 845, 190, 752, 196), Shot(Foe, 855, 484, 740, 476),
        ],
        [Tag("Ta station", 150, 516, You), Tag("Station ennemie", 1240, 506, Foe)]);

    static ModeScene Waves() => new(
        [
            Base(You, 4, 700, 340, 1.25f), Ship(You, Frigate, 780, 119, 20), Ship(You, Frigate, 927, 279, 75), Ship(You, Battlecruiser, 925, 500, 125),
            Ship(You, Frigate, 700, 575, 180), Ship(You, Frigate, 507, 475, 235), Ship(You, Battlecruiser, 452, 236, 290),
            Ship(Wild, Dreadnought, 1215, 350, 270), Ship(Wild, Frigate, 1115, 220, 262), Ship(Wild, Frigate, 1050, 545, 285),
            Ship(Wild, Fighter, 1035, 280, 265), Ship(Wild, Fighter, 1025, 420, 275), Ship(Wild, Battlecruiser, 165, 130, 112),
            Ship(Wild, Frigate, 290, 90, 118), Ship(Wild, Frigate, 170, 270, 100), Ship(Wild, Fighter, 330, 185, 112),
            Ship(Wild, Fighter, 380, 120, 116), Ship(Wild, Bomber, 250, 590, 62), Ship(Wild, Frigate, 150, 540, 70), Ship(Wild, Fighter, 335, 540, 60),
            Ship(Wild, Fighter, 330, 630, 55), Ship(Wild, Fighter, 760, 20, 184), Ship(Wild, Fighter, 690, -6, 180), Ship(Wild, Bomber, 830, -10, 190),
        ],
        [
            Route(Wild, 985, 350, 955, 349), Route(Wild, 395, 510, 432, 490), Route(Wild, 748, 62, 744, 92),
        ],
        [Tag("Ta station", 700, 664, You), Tag($"Un boss toutes les {Survival.BossEvery} vagues", 1262, 478, Wild), Tag("Vague", 165, 28, Wild)]);

    static ModeScene Zones() => new(
        [
            Ship(You, Frigate, 165, 440, 50), Ship(You, Frigate, 290, 520, 60), Ship(You, Bomber, 215, 560, 40),
            Ship(You, Battlecruiser, 560, 400, 75), Ship(You, Frigate, 610, 270, 95), Ship(You, Fighter, 520, 300, 80),
            Ship(You, Fighter, 545, 250, 80), Ship(Foe, Battlecruiser, 850, 260, 255), Ship(Foe, Frigate, 800, 390, 280),
            Ship(Foe, Fighter, 890, 350, 265), Ship(Foe, Fighter, 880, 420, 270), Ship(Foe, Frigate, 1110, 240, 230),
            Ship(Foe, Frigate, 1240, 160, 240), Ship(Foe, Fighter, 1180, 95, 220), Ship(You, Scout, 420, 600, 70), Rock(930, 600, 30, 2),
            Rock(450, 80, 80, 2),
        ],
        [
            Zone(You, 230, 470, "A"), Zone(Wild, 700, 330, "B"), Zone(Foe, 1170, 190, "C"), Shot(You, 620, 378, 700, 352),
            Shot(You, 640, 272, 740, 264), Shot(Foe, 775, 282, 690, 300), Shot(Foe, 770, 384, 700, 372),
        ],
        [Tag("À toi : elle marque", 230, 648, You), Tag("Disputée : rien ne bouge", 700, 508, Wild), Tag("À l'ennemi", 1170, 368, Foe)]);

    static ModeScene Siege() => new(
        [
            Base(You, 4, 170, 340, 1.5f), .. Platform(You, 430, 140, 90), .. Platform(You, 500, 340, 90), .. Platform(You, 430, 540, 90),
            Ship(You, Frigate, 410, 250, 90), Ship(You, Frigate, 410, 440, 90), Ship(Foe, Dreadnought, 990, 225, 268),
            Ship(Foe, Dreadnought, 990, 465, 272), Ship(Foe, Battlecruiser, 860, 345, 270), Ship(Foe, Artillery, 1190, 170, 262),
            Ship(Foe, Artillery, 1190, 530, 278), Ship(Foe, Frigate, 800, 190, 262), Ship(Foe, Frigate, 800, 500, 278),
            Ship(Foe, Fighter, 690, 270, 268), Ship(Foe, Fighter, 660, 330, 268), Ship(Foe, Fighter, 690, 420, 272),
            Ship(Foe, Carrier, 1200, 350, 270),
        ],
        [
            Route(Foe, 750, 120, 560, 150), Route(Foe, 750, 580, 560, 535), Shot(You, 470, 140, 640, 170), Shot(You, 545, 334, 612, 330),
            Shot(You, 545, 346, 612, 350), Shot(You, 470, 540, 640, 505), Shot(Foe, 800, 345, 560, 342), Shot(Foe, 925, 256, 480, 160),
            Shot(Foe, 925, 436, 480, 525),
        ],
        [Tag("Forteresse, équipe 1", 170, 560, You), Tag("Équipe 2, à l'assaut", 1200, 618, Foe)]);

    static ModeScene Flagships() => new(
        [
            Ship(You, Dreadnought, 400, 410, 72, 2.4f), Ship(Foe, Dreadnought, 1010, 260, 252, 2.4f), Ship(You, Frigate, 300, 240, 75),
            Ship(You, Frigate, 470, 600, 68), Ship(You, Bulwark, 645, 425, 72), Ship(You, Bulwark, 590, 235, 72), Ship(You, Fighter, 735, 330, 72),
            Ship(You, Fighter, 700, 545, 72), Ship(You, Support, 170, 470, 72), Ship(Foe, Frigate, 1205, 400, 255), Ship(Foe, Frigate, 930, 80, 248),
            Ship(Foe, Bulwark, 775, 180, 252), Ship(Foe, Bulwark, 845, 440, 252), Ship(Foe, Fighter, 690, 90, 252),
            Ship(Foe, Support, 1245, 200, 252),
        ],
        [
            Crown(You, 385, 268), Crown(Foe, 1010, 112), Shot(You, 700, 340, 850, 280), Shot(You, 740, 420, 800, 435), Shot(Foe, 700, 205, 640, 232), Shot(Foe, 770, 465, 700, 440),
        ],
        [Tag("Ton vaisseau amiral", 235, 580, You), Tag("L'amiral ennemi", 1050, 430, Foe)]);

    static ModeScene Hunt() => new(
        [
            Ship(Wild, Colossus, 700, 335, 80, 1.75f), Ship(You, Battlecruiser, 360, 612, 42), Ship(You, Frigate, 505, 612, 30),
            Ship(You, Frigate, 185, 560, 55), Ship(You, Bomber, 590, 570, 18), Ship(You, Bomber, 655, 612, 12), Ship(You, Fighter, 735, 565, 5),
            Ship(You, Fighter, 780, 600, 0), Ship(Foe, Battlecruiser, 1080, 90, 225), Ship(Foe, Frigate, 940, 70, 205),
            Ship(Foe, Frigate, 1180, 190, 240), Ship(Foe, Bomber, 850, 130, 195), Ship(Foe, Bomber, 990, 150, 212), Ship(Foe, Fighter, 770, 90, 185),
            Ship(Foe, Fighter, 720, 60, 180),
        ],
        [
            Shot(You, 415, 552, 470, 470), Shot(You, 530, 570, 585, 475), Shot(You, 604, 542, 635, 455), Shot(You, 737, 545, 745, 440),
            Shot(Foe, 1035, 135, 930, 240), Shot(Foe, 925, 103, 890, 225), Shot(Foe, 765, 112, 756, 230),
        ],
        [Tag("Le Colosse, neutre", 1185, 480, Wild), Tag("Ton camp", 185, 632, You), Tag("Camp ennemi", 1240, 90, Foe)]);

    static ModeScene Convoy() => new(
        [
            Base(You, 2, 140, 340, 1.5f), .. Platform(You, 330, 215, 90), .. Platform(You, 330, 465, 90), Ship(Foe, Carrier, 880, 340, 270, 2.5f),
            Ship(Foe, Frigate, 760, 230, 268), Ship(Foe, Frigate, 760, 450, 272), Ship(Foe, Battlecruiser, 1080, 220, 268),
            Ship(Foe, Battlecruiser, 1080, 460, 272), Ship(Foe, Fighter, 680, 320, 270), Ship(Foe, Fighter, 680, 365, 270),
            Ship(Foe, Corvette, 930, 170, 265), Ship(Foe, Corvette, 930, 510, 275), Ship(You, Frigate, 610, 110, 130),
            Ship(You, Bomber, 540, 170, 125), Ship(You, Bomber, 690, 90, 140), Ship(You, Frigate, 600, 580, 50), Ship(You, Bomber, 540, 520, 55),
        ],
        [
            Ring(You, 400, 340, 34), Trail(Foe, 1390, 340, 1040, 340), Route(Foe, 610, 340, 450, 340), Shot(You, 640, 140, 725, 205),
            Shot(You, 630, 555, 722, 475),
        ],
        [Tag("Station à défendre", 140, 516, You), Tag("Arrivée", 400, 398, Wild), Tag("Transporteur escorté", 880, 590, Foe)]);

    public static ModeScene Story() => new(
        [
            Base(You, 2, 150, 345, 1.5f), Ship(You, Dreadnought, 470, 345, 90, 2.5f), Ship(You, Frigate, 610, 150, 96), Ship(You, Frigate, 610, 540, 84),
            Ship(Wild, Carrier, 400, 95, 95), Ship(Wild, Carrier, 400, 575, 85), Ship(You, Fighter, 680, 235, 95), Ship(You, Fighter, 680, 455, 85),
            Ship(Foe, Dreadnought, 960, 345, 270, 2.5f), Ship(Foe, Battlecruiser, 1060, 160, 262), Ship(Foe, Battlecruiser, 1060, 530, 278),
            Ship(Foe, Fighter, 800, 260, 265), Ship(Foe, Fighter, 800, 430, 275), Ship(Foe, Frigate, 900, 90, 255), Ship(Foe, Frigate, 900, 600, 285),
        ],
        [Shot(You, 550, 345, 690, 345), Shot(Foe, 870, 340, 745, 338), Ring(You, 470, 345, 105), Ring(Foe, 960, 345, 105)],
        [Tag("Selis Vaun", 470, 468, You), Tag("Vorrak", 960, 468, Foe), Tag("Convoi à protéger", 400, 652, Wild)]);

    static ModeScene Reinforced() => new(
        [
            Base(You, 1, 60, 340, 1.25f), Base(Foe, 1, 1340, 340, 1.25f), Ship(You, Dreadnought, 430, 340, 90), Ship(You, Battlecruiser, 440, 170, 92),
            Ship(You, Battlecruiser, 440, 510, 88), Ship(You, Frigate, 560, 250, 90), Ship(You, Frigate, 560, 430, 90),
            Ship(You, Frigate, 540, 90, 95), Ship(You, Frigate, 540, 590, 85), Ship(Foe, Dreadnought, 970, 340, 270),
            Ship(Foe, Battlecruiser, 960, 170, 268), Ship(Foe, Battlecruiser, 960, 510, 272), Ship(Foe, Frigate, 840, 250, 270),
            Ship(Foe, Frigate, 840, 430, 270), Ship(Foe, Frigate, 860, 90, 265), Ship(Foe, Frigate, 860, 590, 275), Wreck(You, Frigate, 690, 560, 200),
            Wreck(Foe, Frigate, 720, 130, 40), Wreck(Foe, Battlecruiser, 700, 340, 310), Ship(You, Frigate, 250, 200, 90),
            Ship(You, Frigate, 250, 480, 90), Ship(Foe, Frigate, 1150, 200, 270), Ship(Foe, Frigate, 1150, 480, 270),
        ],
        [
            Streak(You, 110, 200, 215, 200), Streak(You, 110, 480, 215, 480), Streak(Foe, 1290, 200, 1185, 200), Streak(Foe, 1290, 480, 1185, 480),
            Shot(You, 596, 250, 690, 252), Shot(You, 596, 430, 680, 428), Shot(Foe, 804, 256, 730, 262), Shot(Foe, 804, 424, 735, 420),
        ],
        [Tag("Renforts, chaque minute", 220, 588, You), Tag("Les mêmes en face", 1180, 588, Foe)]);

    static ModeScene Sandbox() => new(
        [
            Ship(You, Titan, 125, 350, 0, 1.4f), Ship(You, Dreadnought, 325, 460, 0), Ship(You, Battlecruiser, 480, 460, 0),
            Ship(You, Carrier, 630, 458, 0), Ship(You, Frigate, 745, 500, 0), Ship(You, Bomber, 820, 510, 0), Ship(You, Fighter, 885, 512, 0),
            Ship(Foe, Frigate, 745, 360, 180), Ship(Foe, Bomber, 820, 350, 180), Ship(Foe, Fighter, 885, 348, 180),
            Ship(Foe, Battlecruiser, 480, 240, 180), Ship(Foe, Dreadnought, 325, 200, 180), Ship(Foe, Carrier, 630, 222, 180),
            Ghost(Wild, Dreadnought, 1130, 340, 0), Rock(1000, 130, 20, 2), Rock(1290, 590, 100, 2), Rock(1050, 620, 60, 1.5f),
        ],
        [
            Box(1010, 195, 240, 280),
        ],
        [Tag("Clic : posé ici", 1130, 500, Order)]);

    public static ModeScene FirstBattle() => new(
        [
            Ship(You, Frigate, 330, 350, 80, 3), Ship(You, Fighter, 250, 250, 80, 3), Ship(You, Fighter, 230, 440, 80, 3),
            Ship(Foe, Scout, 1080, 230, 250, 3), Ship(Foe, Fighter, 1140, 320, 255, 3), Rock(720, 560, 30, 3), Rock(830, 590, 120, 2),
            Base(You, 1, 60, 650, 1.5f),
        ],
        [
            Route(Order, 440, 330, 970, 245), Box(150, 180, 270, 330),
        ],
        [Tag("Sélectionner", 285, 532, Order), Tag("Envoyer", 700, 240, Order), Tag("Attaquer", 1110, 410, Order)]);

    public static ModeScene FirstCampaign() => new(
        [
            Planet(230, 440, 2, 0), Planet(560, 220, 1.4f, 1), Planet(900, 440, 1.4f, 3), Planet(1190, 220, 2, 5),
            Ship(You, Frigate, 390, 333, 56, 1.25f), Ship(You, Fighter, 330, 340, 56, 1.25f), Ship(You, Fighter, 366, 390, 56, 1.25f),
        ],
        [
            Lane(230, 440, 560, 220), Lane(560, 220, 900, 440), Lane(900, 440, 1190, 220), Ring(You, 230, 440, 108), Ring(Foe, 1190, 220, 108),
            Route(Order, 418, 315, 480, 273),
        ],
        [Tag("Ta première flotte part de là", 230, 566, You), Tag("Planète libre", 560, 314, Wild), Tag("Le rival", 1190, 346, Foe)]);

    // The pieces and the marks, by what they are.

    static Faction Race(SceneInk side) => side switch { SceneInk.You => Faction.Nairan, SceneInk.Foe => Faction.Klaed, _ => Faction.Errant };

    static ScenePiece Ship(SceneInk side, ShipClass c, float x, float y, float turn, float scale = 2, PieceKind kind = PieceKind.Ship) =>
        new(Assets.ShipLook(Race(side), c).Layers[0].Key, x, y, turn, scale, kind, Hull: (Race(side), c));

    public static double Length(ShipClass c) => 1.5 * Ships.Defs[c].Radius + 12;

    static ScenePiece Wreck(SceneInk side, ShipClass c, float x, float y, float turn) => Ship(side, c, x, y, turn, kind: PieceKind.Wreck);

    static ScenePiece Ghost(SceneInk side, ShipClass c, float x, float y, float turn) => Ship(side, c, x, y, turn, kind: PieceKind.Ghost);

    static ScenePiece Base(SceneInk side, int level, float x, float y, float scale) =>
        new(Assets.StationLook(Race(side), level)?.Layers[0].Key ?? "", x, y, 0, scale, PieceKind.Still, Station: (Race(side), level));

    /// <summary>A platform at its top tier, its gun over it.</summary>
    static IEnumerable<ScenePiece> Platform(SceneInk side, float x, float y, float turn)
    {
        if (Assets.BuildingLook(Race(side), BuildableType.Platform, 3) is not { } look) yield break;
        foreach (var layer in look.Layers) yield return new(layer.Key, x, y, turn, 2, PieceKind.Still);
        if (look.Gun is { } gun) yield return new(gun.Key, x, y, turn, 2, PieceKind.Still);
    }

    static ScenePiece Rock(float x, float y, float turn, float scale) => new(Assets.Asteroids[0], x, y, turn, scale, PieceKind.Still);

    static ScenePiece Planet(float x, float y, float scale, int tint) => new("", x, y, 0, scale, PieceKind.Planet, tint);

    static SceneMark Lane(float x, float y, float a, float b) => new(MarkKind.Lane, SceneInk.Lane, x, y, a, b);
    static SceneMark Route(SceneInk ink, float x, float y, float a, float b) => new(MarkKind.Route, ink, x, y, a, b);
    static SceneMark Trail(SceneInk ink, float x, float y, float a, float b) => new(MarkKind.Trail, ink, x, y, a, b);
    static SceneMark Shot(SceneInk ink, float x, float y, float a, float b) => new(MarkKind.Shot, ink, x, y, a, b);
    static SceneMark Streak(SceneInk ink, float x, float y, float a, float b) => new(MarkKind.Streak, ink, x, y, a, b);
    static SceneMark Ring(SceneInk ink, float x, float y, float r) => new(MarkKind.Ring, ink, x, y, r);
    static SceneMark Zone(SceneInk ink, float x, float y, string letter) => new(MarkKind.Zone, ink, x, y, 150, 0, letter);
    static SceneMark Crown(SceneInk ink, float x, float y) => new(MarkKind.Crown, ink, x, y);
    static SceneMark Box(float x, float y, float w, float h) => new(MarkKind.Box, SceneInk.Order, x, y, w, h);
    static SceneTag Tag(string text, float x, float y, SceneInk ink) => new(text, x, y, ink);
}
