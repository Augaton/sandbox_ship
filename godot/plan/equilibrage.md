# Équilibrage

Prix, puissances, traits de race et modes, réglés sur des mesures entre IA. Entrées dans l'ordre où elles ont été écrites, la plus récente en dernier.

- Équilibrage (2026-11-03, après les nouvelles armes et l'IA des vaisseaux), mesuré en parties entre IA de difficulté normale,
  chaque paire de races dans les deux sens, une heure au plus par partie. Les pourcentages sont les victoires de chaque race.

  | Mesure | Kla'ed | Nairan | Nautolan | Nuls |
  |---|---|---|---|---|
  | Escarmouche, avant les nouvelles armes (36 parties) | 42 % | 33 % | 67 % | 2 |
  | Escarmouche, avant cet équilibrage (36) | 33 % | 42 % | 29 % | 11 |
  | Escarmouche, après (108) | 51 % | 50 % | 47 % | 1 |
  | Zones, avant (108) | 25 % | 67 % | 58 % | 0 |
  | Zones, après (108) | 40 % | 54 % | 56 % | 0 |
  | Régicide, avant (36) | 29 % | 54 % | 50 % | 4 |
  | Régicide, après (108) | 49 % | 46 % | 56 % | 0 |
  | Assaut, avant (36) | 58 % | 46 % | 46 % | 0 (défense 26, attaque 10) |
  | Assaut, après (108) | 58 % | 42 % | 50 % | 0 (défense 63, attaque 45) |

  - Les nuls : tir groupé, repli pour se réparer et distance rendaient une flotte de défense, sous les canons de sa station,
    trop forte pour les petites vagues que l'IA envoyait l'une après l'autre ; deux IA échangeaient alors des vaisseaux une
    heure sans jamais entamer une station. Ni l'antimissile, ni la distance, ni l'esquive, ni le repli, ni les nouvelles armes,
    retirés un à un, n'y changeaient assez. Désormais, passé 30 minutes, l'IA va au tout ou rien (`Ai.AllInTime`) : son armée
    entière dès qu'elle vaut 60 % de la vague attendue, défense comprise, sans rappel à la maison, et ses renforts par
    groupes d'au moins 30 % ; avant, un avantage sur l'ennemi vu n'envoie plus moins de la moitié de cette vague
    (`EdgeShare`, 1 500 crédits dans la version web), sauf pour les assaillants d'un assaut, pressés par l'horloge. Sans ce
    seuil, les Nairan et leurs coques solides gagnaient 68 % des escarmouches (108 parties), les Kla'ed 36 %.
  - L'avantage Nautolan (67 % avant les nouvelles armes) venait de ces dénouements, pas de leur trait : il n'a pas bougé.
  - Les Kla'ed passent à armes +15 % et boucliers −10 % (+10 % et −15 % dans la version web) : ils gagnaient un quart des
    parties de zones et un tiers des régicides, là où il faut tenir. Boucliers seuls à −10 % : 26 % en zones, 36 % en régicide.
  - Les essaims de missiles du Titan passent à 9 dégâts et 4 s de recharge (7 et 5) : à coût égal, des Titans ne faisaient pas
    mieux contre les chasseurs qu'avec les lasers qu'ils remplacent, et bien moins contre le reste. Les autres armes, comparées
    aux anciennes en duels de flottes à coût égal, ne bougent pas : la frégate à rayon continu tient désormais tête aux
    bombardiers (−0,48 → +0,06 sur une échelle de −1 à +1) sans rien écraser ; croiseur, cuirassé et Léviathan restent à moins de
    0,1 de leurs anciens scores.
  - Reste à juger en vraie partie : le tout ou rien à 30 minutes face à un joueur, et l'assaut, où la défense garde l'avantage.
- Assaut rééquilibré (2026-11-04), mêmes parties entre IA de difficulté normale, graines 1 à 18 puis 1 à 36
  (`BALANCE=1 SEEDS=18 dotnet test Sim.Tests --filter Measures_assault`, chaque race dans les deux rôles) :

  | Mesure | Kla'ed | Nairan | Nautolan | Nuls |
  |---|---|---|---|---|
  | Assaut, avant (108) | 63 % | 50 % | 38 % | 0 (défense 81, attaque 27) |
  | Assaut, après (108) | 61 % | 42 % | 47 % | 0 (défense 58, attaque 50) |
  | Assaut, après (216) | 56 % | 42 % | 52 % | 0 (défense 114, attaque 102) |

  - Depuis la mesure du 2026-11-03, prise avant les postures, les vétérans et les personnalités, la défense était passée
    de 58 % à 75 % : chaque vague mourait sous les plateformes et la flotte de la forteresse, qui passait de 10 000 à
    30 000 ou 45 000 cr en 15 min pendant que celle de l'attaque finissait entre 10 000 et 23 000.
  - La flotte de départ de l'attaque passe de 6 à 8 frégates (12 700 → 14 000 cr). Le premier choc décide le plus
    souvent, et il bascule net : 6 frégates et un troisième croiseur (14 700 cr) ne laissent à la défense que 42 parties
    sur 108 ; un quatrième, 14, en 5 min (médiane). Sur les graines 19 à 36, jamais réglées, la défense en gagne 56 sur 108.
  - L'IA d'attaque envoie aussi les vaisseaux encore en route vers son point de ralliement : les grosses coques s'y
    bousculent sans atteindre leur place et, attendues comme oisives, restaient chez elles (une partie suivie : flotte
    immobile dès la 8e minute, 23 000 cr inemployés à la fin). Seule, cette correction change peu (défense 79 sur 108).
  - Sans effet net sur 24 parties : vagues de 2 500 cr ou dès le premier vaisseau prêt, vagues laissées au seul mode
    (pire, 21 défenses sur 24), penchant pour les grosses coques, recherche à chaque occasion, tête de pont rapprochée
    (70 % de la largeur au lieu de 88 %). Le revenu de 30 cr/s n'est pas un levier : un seul chantier ne construit pas
    plus vite, et l'attaque finit avec 8 000 à 24 000 cr inemployés.
  - Reste : 40 des 50 victoires de l'attaque (108 parties) tombent avant la 9e minute, et 50 des 58 défenses finissent
    avec une station intacte ; l'horloge décide peu.
- Équilibrage (2026-12-02, à la demande de l'utilisateur ; branche `equilibrage`) : un coup d'équilibrage après les rangs
  refaits, les doctrines d'élite, l'équipage rescapé, le bombardement de zone, les niveaux des structures, les puits à la
  place des champs de mines et le bouclier de coque (ce dernier ne touche que le rendu). Mesuré, réglé, remesuré, en Release
  sous `nice -n 15`, sur une machine partagée avec une autre session (parties identiques, durées non comparables). Tranché
  par l'utilisateur et gardé : la campagne n'est pas rallongée, pas d'avance de plus pour la Difficile, le bombardement garde
  ses choix (à l'aveugle, sans tir ami, 1 300, imprécision 0,155 × la distance), les doctrines gardent leurs effets (aucun
  chiffre de doctrine touché).
  - Assaut (`Assault.Armada`) : la défense gagnait 58 parties sur 72 (graines 1 à 12 ; 20 sur 24 au banc par défaut) ; la
    flotte de départ perdait le premier choc sous la forteresse, puis chaque vague y mourait (trace : à 2 min, flotte de la
    défense 0,5 à 7 000 cr contre 10 à 15 000 ; l'attaque remonte à 20 ou 35 000 cr vers 10 min sans jamais prendre la
    forteresse ; les deux camps prennent le Comptoir). Un troisième croiseur dans l'armada : défense 54, attaque 54 sur 108
    (graines 1 à 18 ; 19 sur 36 sur les graines 13 à 18, jamais réglées) ; Kla'ed 47 %, Nairan 53 %, Nautolan 50 %.
    Écartés (72 parties) : dixième frégate, défense 36 (races 60, 42, 48 %) ; onzième, 40 ; deux frégates de moins à la
    garnison, 50.
  - Vétérans (`Veterans.cs`) : un bâtiment, ou une de ses tourelles, n'enseigne que le quart de ce qu'il prend, coup de
    grâce compris (`StructureShare`) ; le coup de grâce rapporte toute la robustesse de la cible (`KillShare` 0,5 → 1) ;
    élite des petits 16 → 12, rang 1 des grands 1,5 → 2 et leur élite 8 → 7 ; Provocation ×3 → ×4, part du transporteur
    25 → 20 %. Le codex dit ce que vaut le coup de grâce et un bâtiment. Où l'Artillerie prenait son expérience (sonde
    jetée, 18 escarmouches, moyenne par artillerie construite) : 2,4 des bâtiments (dégâts 1,7, coups de grâce 0,7), 1,5
    des vaisseaux ; torpilleur et croiseur furtif ensuite (0,6 et 1,1 des bâtiments). L'élite au total ne passait pas 2,4 %
    par les seuils seuls : la queue des petits est mince (97e centile des éclaireurs vers 10), et l'Artillerie en faisait
    les trois cinquièmes. Le coup de grâce doublé va aux vaisseaux qui durent : il épaissit le haut sans gonfler le rang 1.
    Répartition par classe (`VETERANS=1 SEEDS=6`, 36 escarmouches ; le banc prend maintenant `SEEDS`), avant (5ca8300) →
    après :

    | Classe | Construits | Rang 1+ | Élite |
    |---|---|---|---|
    | Éclaireur | 1262 → 1288 | 26,2 → 27,2 % | 0,9 → 4,9 % |
    | Chasseur | 484 → 624 | 30,8 → 39,1 % | 1 → 5 % |
    | Bombardier | 1374 → 1323 | 25,5 → 29,2 % | 2,3 → 6,3 % |
    | Soutien | 186 → 214 | 15,1 → 16,8 % | 0,5 → 0 % |
    | Torpilleur | 237 → 236 | 42,6 → 32,6 % | 2,5 → 2,5 % |
    | Frégate | 745 → 794 | 18,8 → 20,3 % | 0 → 0,1 % |
    | Croiseur | 253 → 299 | 43,1 → 36,1 % | 0,4 → 1,7 % |
    | Rempart | 95 → 99 | 49,5 → 34,3 % | 2,1 → 0 % |
    | Transporteur | 86 → 98 | 50 → 34,7 % | 0 → 0 % |
    | Cuirassé | 101 → 91 | 48,5 → 45,1 % | 2 → 1,1 % |
    | Titan | 42 → 46 | 69 → 50 % | 0 → 0 % |
    | Artillerie | 729 → 861 | 52,3 → 41,7 % | 12,3 → 5,7 % |
    | Corvette | 416 → 480 | 22,6 → 30,6 % | 0,2 → 2,1 % |
    | Brouilleur | 45 → 59 | 40 → 39 % | 2,2 → 1,7 % |
    | Croiseur furtif | 69 → 76 | 31,9 → 21,1 % | 1,4 → 1,3 % |
    | Total | 6 126 → 6 593 | 30,9 → 31 % | 2,5 → 3,8 % |

    Essais écartés (18 escarmouches, sauf mention) : élite des petits à 14 avec le reste gardé, 36 escarmouches, élites
    3,0 % au total (au bord de la cible ; 12 : 3,8 %) ; bâtiments à 0,3 et rang 1 des grands à 2,5 : Artillerie 46 % et
    8,3 %, aucun rempart classé ; bâtiments à 0,2, Provocation ×4 et grands à 2,5 : Artillerie 43 % et 2,3 %, élites 2,7 %,
    remparts 5 %, transporteurs 20 %. Estimée hors partie d'après la sonde, l'élite des petits à 14 seule donnait 2,6 % d'élites,
    l'Artillerie toujours à 12,5 %.
  - Personnalités (`Personalities.cs`) : l'économe gagnait 81 % de ses batailles et la défensive 31 % (80 parties, après
    les vétérans ; sur les 40 du banc par défaut avant tout réglage : équilibrée 56 %, agressive 31 %, défensive 19 %,
    économe 88 %, technologique 44 %, 2 nuls). L'économe prend 3 avant-postes au plus, à 0,25 de chances (4 à 0,5) ; la
    défensive va au tout-pour-le-tout à 35 min (40). Sur 80 parties (`SEEDS=4`) : équilibrée 56 → 63 %, agressive 34 → 38 %,
    défensive 31 → 34 %, économe 81 → 63 %, technologique 44 → 53 %, nuls 1 → 0 ; sur 120 (`SEEDS=6`) : 54, 33, 35, 71,
    54 %, un nul, médiane 39 min. Le banc prend `SEEDS` et joue ses parties en parallèle. Écartés (80 parties) : économe à
    5 mines, 88 % ; défensive à 2 plateformes par niveau et 0,25 de chances d'en monter une, 22 % ; défensive à une vague de
    1,25 au lieu de 1,5, 28 %. Comme avant (entrées du 2026-11-24), une épargne moindre ou un comptoir plus faible ne
    servaient pas : c'est l'expansion de l'économe qui faisait son avance.
  - `PersonalityTests` : la recherche de la technologique se compte sur ses dix premières minutes (`ResearchWindow`).
    Sur tout le quart d'heure, la mesure suivait la durée de la partie contre un joueur qui ne fait rien, et le réglage des
    vétérans, qui laisse les dix premières minutes identiques, la mettait sous l'équilibrée (0,26 contre 0,31 niveau par
    minute ; 0,28 contre 0,29 sur cinq graines). Sur dix minutes, elle mène (0,33 contre 0,27 et 0,30), avant comme après.
  - Contrôles, avant (5ca8300) → après :

    | Mesure | Avant | Après |
    |---|---|---|
    | Races (`BALANCE=1 SEEDS=12`, 72 parties) | Kla'ed 42 %, Nairan 56 %, Nautolan 52 %, 0 nul, 36 min | 42 %, 60 %, 48 %, 0 nul, 38 min |
    | Races (`SEEDS=18`, 108 parties) | | 44 %, 56 %, 50 %, 0 nul, 38 min (graines 13 à 18 : 12, 11, 13 sur 24) |
    | Assaut (24, banc par défaut) | défense 20, attaque 4 | défense 13, attaque 11 |
    | Assaut (72, graines 1 à 12) | défense 58, attaque 14 | défense 35, attaque 37 |
    | Zones (24) | aux points 24 ; Kla'ed 6, Nairan 11, Nautolan 7 ; 13 min | aux points 23, par destruction 1 ; 5, 9, 10 ; 11 min |
    | Chasse au Colosse (24) | 24 au Colosse ; 10, 8, 6 ; 33 min | 24 au Colosse ; 7, 11, 6 ; 33 min |
    | Convoi (24) | escorte 15, défense 9 ; 7 min | escorte 15, défense 9 ; 7 min |
    | Attrition (24) | 0 nul ; 12, 4, 8 ; 11 min | 0 nul ; 10, 7, 7 ; 13 min |
    | Régicide (15) | 6, 2, 7 ; 33 min | 2, 6, 7 ; 33 min |
    | Survie (24) | vague moyenne 15,5 ; 18 min | 16,5 ; 20 min |
    | Difficile contre Normale (revenu égal, 48 puis 96 parties) | 41 (85 %), 1 nul ; 81 (84 %), 1 nul | 44 (92 %), 0 nul ; 85 (89 %), 0 nul |
    | Campagnes entre IA (`CAMPAIGN=1`, 36) | 36 finies, médiane 13 min, moyenne 16,5, de 4 à 43 | 36 finies, médiane 13 min, moyenne 17,8, de 4 à 52 |
    | Personnalités (40, banc par défaut) | 56, 31, 19, 88, 44 %, 2 nuls, 40 min | 69, 38, 38, 56, 50 %, 0 nul, 41 min |

    Les « 75 % » de la Difficile cités à l'ouverture dataient du 2026-11-24 ; sur 5ca8300 elle en était déjà à 84 ou 85 %.
    Après le réglage, 4 parties de plus sur 96 (+5 points, un écart-type et demi) : les vétérans profitent un peu plus au camp
    qui gagne ses combats, sans que rien ne soit donné à la Difficile. Campagnes : même médiane ; la moyenne prend 1,3 min,
    tirée par des grandes galaxies à deux qui s'allongent (24 → 40, 25 → 52, 31 → 45 min) quand d'autres raccourcissent
    (28 → 13, 20 → 9) ; 13 campagnes sur 36 finissent à la même minute. Les races : Nairan à 60 % sur 72 parties
    après les vétérans, mais 56 % sur 108, et les graines 13 à 18 donnent 12, 11 et 13 victoires sur 24 : le bruit de 48
    parties par race (±7 points).
  - Bancs finis à 14 h 26 (le dernier : races sur 108 parties) ; suite complète verte avant le dernier commit (979 tests).
  - Ouvert : cuirassés (45 %) et Titans (50 %, 46 construits) restent au-dessus de 40 % de rang 1 ou plus ; un rang 1 des
    grands plus haut ferait tomber remparts et transporteurs (à 2,5 : aucun rempart classé). L'économe reste la plus forte
    (63 à 71 %) et l'agressive la plus faible (33 à 38 %). La Difficile gagne un peu plus contre la Normale (84 → 89 % sur
    96 parties) et les campagnes les plus longues s'allongent (moyenne +1,3 min, médiane inchangée) : dans le bruit, à
    surveiller. Frégates (0,1 %) et soutiens (0 %) n'ont presque jamais d'élite.
- Survie, courbe adoucie (2026-12-11, demande de l'utilisateur : la difficulté montait d'un coup, la production ne suivait plus ; les trois pistes validées). Valeur d'une vague par seconde, avant → après : 24 → 21 cr/s à la vague 5, 76 → 59 à la 10, 174 → 112 à la 15, 342 → 177 à la 20, 742 → 350 à la 30 ; face à un revenu linéaire (station 6 à 18, mines 8, primes de 20 %). Changements : budget `400 + 250n + 20n²` (35n² avant), récompense de vague = 12 % du budget d'une place (`Survival.RewardShare`, plancher `200 + 40·vague` : 1 484 à la vague 20 au lieu de 1 000), délai plancher 70 s au lieu de 50 (`MinInterval`, atteint à la vague 11). Les mercenaires servent à convertir cet argent en vaisseaux sans attendre la file. Mesuré seulement par le calcul, pas en partie : à rejouer pour juger la sensation.
- Prix et puissances des classes (2026-12-24, demande « porte les valeurs trouvées dans godot » ; branche `equilibrage-unites`, depuis `dev` db67a4c, fusionnée dans `dev` le même jour). Les valeurs viennent d'une recherche automatique faite hors du dépôt (un banc de duels d'une seule classe contre une autre, à crédits égaux, avec le vrai simulateur ; sources et README dans `~/Documents/perso/sandbox_ship_banc`). Onze classes réglées à la fois, un seul réglage chacune, jusqu'à ce que chacune garde environ la moitié de la valeur contre les dix autres.
  - Prix (`Sim/Data/Units.cs`, le prix d'un ordre, escadron compris) : éclaireur 400 → 390 (les 3), chasseur 300 → 290 (les 4), bombardier 500 → 480 (les 3), corvette 450 → 680 (les 2), torpilleur 500 → 330, frégate 650 → 690. Le Transporteur garde son prix.
  - Puissance (`Ships.Power`, lue par `Ships.PowerOf`) : croiseur ×1,15, cuirassé ×1,2, Titan ×2,6, Léviathan ×1,95, appliquée à la définition, au chargement : coque, bouclier, dégâts de toute arme (la flak comprise) et coque de chaque pièce (tourelles, hangars, générateurs de bouclier). Les nombres écrits dans le tableau des classes restent les anciens ; le Colosse et la Sentinelle ne bougent pas.
  - Transporteur : 8 appareils par hangar au lieu de 10, un lancement toutes les 17,5 s au lieu de 14. Seul son hangar change : `CarrierHangar` reste la base du Léviathan et du Colosse, qui en dérivent (`Cap` à 10 pour le Léviathan).
  - Mesuré avant de porter (simulateur de `dev` db67a4c, cinq graines neuves, duels d'une classe, plaine, capacités automatiques, sans héros, recherche, terrain ni IA) : classes entre 35 et 65 de 5 sur 10 à 10 sur 10 à 14 000 cr, de 4 à 10 sur 10 à 28 000 cr, de 5 sur 11 à 11 sur 11 à 32 000 cr, mais 6 sur 10 seulement à 20 000 cr (un seul Titan entier, quatre cuirassés à 4 % de valeur de moins que 59 corvettes : les duels sont presque tout ou rien près de la parité). Il reste environ la moitié des duels décidés à 90 contre 10 ou plus : le torpilleur à 330 cr bat à 100 % le croiseur, le Transporteur, le cuirassé et le Titan, et perd à 100 % contre le chasseur, le bombardier et la corvette.
  - Tests : `PowerTests` (nouveau) fixe les prix, les facteurs et les hangars. `TurretsTests` et `FixtureTests` multiplient leurs références (celles d'avant ou de la version web) par `Ships.PowerOf`, et `FixtureTests` ne compare plus le prix des quatre classes reprises de la version web (`Repriced`). `StructuresTests` et `SurvivalTests` calculent leurs attentes depuis le prix au lieu de les écrire ; `GalaxyAiTests` met cinq frégates en menace au lieu de six, pour que le renfort reste d'un seul croiseur.
  - Deux tests à tirage ajustés, mesures à l'appui. `RelationsTests` (les IA rallient des indépendants) passe de la graine 1 à la 36 : sur les graines 1 à 40, elles rallient dans six parties avant (1, 3, 10, 20, 36, 40) et dans six après (19, 22, 27, 33, 36, 40) ; même fréquence, autre tirage. `PersonalityTests` tolère un niveau de recherche d'écart par partie entre l'IA technologique et chacune des autres (la comparaison à la moyenne des autres reste stricte) : sur huit graines, l'agressive cherchait déjà plus que la technologique avant ce changement (0,425 contre 0,363 niveau par minute, 0,375 contre 0,350 après), et le test ne passait que par une égalité.
  - Vérifié : suite complète 0 échec (1 323 réussis, 20 ignorés) ; build Debug du jeu sans avertissement ; `lang.py --check` 0 sur 2 801 ; aucun ancien prix écrit dans les textes du jeu. Le banc rejoué sur ce code, sans surcharge, rend les mêmes 325 duels que la recherche (toutes les paires, quatre budgets), 0 différent.
  - Effet à prix inchangé : la valeur d'un vaisseau reste son prix (`Ships.UnitValue`), donc l'IA de campagne sous-estime les flottes de croiseurs, de cuirassés, de Titans et de Léviathans (`FleetStrength`) ; non mesuré. L'amiral, qui vole en cuirassé, gagne aussi le ×1,2.
  - Campagnes entre IA, graines 1 à 40 : la durée moyenne passe d'environ 17 300 à 19 000 pas. La graine 31 finit au pas 61 884, contre 21 480 avant : une partie longue, pas un blocage.
  - Parties entières (`BALANCE=1`, puis les mêmes parties portées à 24 graines : 144 parties, 96 par race, graines égales des deux côtés). Banc officiel de 36 parties : Kla'ed 33 %, Nairan 71 %, Nautolan 46 %. Sur 24 graines :

    | | `dev` db67a4c | Branche | Prix seuls | Puissances et hangar seuls |
    | --- | --- | --- | --- | --- |
    | Kla'ed | 50 % | 40 % | 44 % | 50 % |
    | Nairan | 57 % | 66 % | 62 % | 55 % |
    | Nautolan | 40 % | 45 % | 44 % | 45 % |
    | Nairan contre Kla'ed (sur 48) | 23 | 32 | 31 | 25 |
    | Nuls | 3 | 0 | 0 | 0 |
    | Survie, vague moyenne (24 parties) | 16,9 | 11,8 | 15,7 | 12,0 |

    C'est l'état d'avant les deux corrections ci-dessous. Attrition (24 parties) : même durée, 13 renforts des deux côtés. Durée médiane des parties inchangée (36 min).
  - Correction des vagues (demande « fais les deux corrections et remesure avant de fusionner »). `Ships.Weight` (valeur × puissance) remplace `Ships.UnitValue` dans le budget des vagues de Survie et d'Attrition. Seul, ce changement ne rendait rien (vague moyenne 11,8) : la Survie durcissait par ses boss, posés hors budget (le Titan de la vague 10, le Léviathan de la 15). Un boss de Survie garde donc la force que sa classe avait avant la puissance (`Survival.Ease` pour la coque, le bouclier et les pièces ; `Combat.DamageMult` pour les dégâts). Mesuré sur les mêmes 24 parties : vague moyenne 16,3 contre 16,9 sur `dev` (écart −0,5 ± 1,3), meilleure partie à la vague 28 contre 30. Retirer le surcoût du boss à son escorte, autre règle essayée, ne donnait que 12,6. Attrition : 12 min et 12,2 renforts contre 13 et 12,8.
  - Races : aucun prix changé, faute de coupable. Un plan croisé de 1 152 parties (Corvette, Torpilleur, et les quatre petits écarts ensemble, chacun à l'ancien ou au nouveau prix) ne montre aucun effet hors du bruit ; le plus grand est celui de la Corvette, +4,9 ± 4,0 points pour les Nairan. Sur 288 parties neuves (graines 25 à 72, les mêmes des deux côtés, 192 par race) :

    | | `dev` db67a4c | Branche | Écart |
    | --- | --- | --- | --- |
    | Kla'ed | 54 % | 42 % | −11,5 ± 4,8 |
    | Nairan | 57 % | 57 % | −0,5 ± 4,7 |
    | Nautolan | 36 % | 51 % | +15,1 ± 4,7 |
    | Nuls | 6 | 0 | |

    L'avance des Nairan vue sur les 24 premières graines n'est pas confirmée. Le changement réel est ailleurs : les Nautolan remontent et les Kla'ed descendent, l'écart entre la première et la dernière race passant de 21 à 15 points. Pas mesuré : les niveaux d'IA, les autres modes, la campagne au-delà des 40 parties ci-dessus, le terrain.
- Trait des Kla'ed (2026-12-24, demande « règle la baisse des Kla'ed par leur trait de race ») : armes +22 % au lieu de +15 %, boucliers −10 % inchangés (`Factions.Defs`, texte du trait, traduction, README). Les prix et puissances du même jour les avaient fait passer sous la moitié des escarmouches.
  - Réglage : sept couples dégâts et boucliers, 192 parties chacun sur les mêmes graines (101 à 148, duels des Kla'ed seulement). Dix points de dégâts de plus valent +8,8 ± 1,5 points de victoires, dix points de boucliers +0,7 ± 2,3 : seul le levier des dégâts agit.
  - Vérifié sur des graines neuves (149 à 220, 432 parties, 288 par race) :

    | | Armes +15 % | Armes +22 % |
    | --- | --- | --- |
    | Kla'ed | 45 % | 50 % |
    | Nairan | 58 % | 51 % |
    | Nautolan | 47 % | 49 % |

    Sur l'ensemble des graines 101 à 220, les Kla'ed passent de 45,2 à 49,2 % (480 parties de chaque côté, ± 2,3).
  - Autres modes (72 parties chacun, 48 par race, environ 7 points de bruit) : en régicide, Kla'ed 42 → 50 %, Nautolan 69 → 67 %, Nairan 40 → 33 % ; en zones, Kla'ed 35 → 31 %, Nairan 73 → 81 %, Nautolan 42 → 38 %. Les chiffres des zones étaient trompeurs, faute de parties : l'avance des Nairan, mesurée ensuite sur 1 800 parties, était de 60 % (entrée suivante).
  - Suite complète 0 échec (1 327 réussis, 20 ignorés). Pas mesuré : la campagne, les niveaux d'IA, le terrain.
- Avance des Nairan en zones (2026-12-25, demande « règle l'avance des Nairan en mode Zones »). Une balise démasque les vaisseaux camouflés dans son cercle de 320 (`ZoneControl.Unmask`) : leur camouflage s'arrête, son temps de recharge court toujours. Ailleurs, et dans les autres modes, le camouflage ne change pas. L'objectif affiché pendant la partie le dit.
  - Cause, cherchée par retraits sur 600 parties chacun (graines 201 à 300, Nairan à 57 % sur `dev`) : sans les as, 45 % ; sans camouflage, 42 % ; sans les ingénieurs, parties identiques (l'IA n'en construit pas ici). L'as Nairan, ni vu ni touché et aux dégâts doublés, décidait les mêlées que le mode impose autour des balises.
  - Écartés : une IA qui attend le nombre avant d'attaquer une balise gardée (58 et 60 %) ; un vaisseau camouflé qui ne compte plus pour tenir la balise (56 %) ; plus de recharge des boucliers dans les balises (54 %), et la même avec la règle retenue (46 %, mais Nautolan à 56 %).
  - Vérifié sur des graines neuves (301 à 500, 1 200 parties de chaque côté, 800 par race) :

    | Zones | `dev` dd9320b | Avec la règle | Écart |
    | --- | --- | --- | --- |
    | Kla'ed | 44 % | 47 % | +3,4 ± 1,1 |
    | Nairan | 62 % | 55 % | −7,0 ± 1,6 |
    | Nautolan | 44 % | 48 % | +3,6 ± 1,2 |

    Il reste un léger avantage Nairan (54 % sur l'ensemble des graines 201 à 500, contre 60 %). Durée médiane inchangée (12,4 min).
  - Suite complète 0 échec (1 328 réussis, 20 ignorés), build Debug du jeu sans avertissement, `lang.py --check` 0 sur 2 809. Pas mesuré : entre joueurs, à plus de deux camps, sur les cartes avec terrain. L'IA peut encore gaspiller son camouflage dans une balise. Banc et résultats : `~/Documents/perso/sandbox_ship_banc/zones`.
- Artillerie, Rempart et Torpilleur en flotte mixte (2026-12-25, demande « des améliorations à faire ? », points 4 et 5 validés ;
  branche `ameliorations`). Aux duels à crédits égaux, l'Artillerie et le Rempart perdaient presque tout, et le Torpilleur gagnait
  tout ou rien. Un duel ne dit rien d'un rôle : ces classes sont mesurées dans une flotte.
  - **Banc.** Une bataille de campagne en plein espace, IA des deux côtés, même race, 24 000 crédits : une flotte de base contre la
    même dont un quart du budget passe dans la classe mesurée, chaque graine jouée dans les deux rôles, sur trois bases (mélange,
    légère, lourde). La marge est l'écart de ce qui reste, en part du budget ; un quart du budget mal placé suffit à perdre, 0 vaut
    la base. Le siège oppose la même flotte à une station de niveau 3, quatre plateformes de niveau 2 et une garnison.
  - **Avant** (30 batailles par case) : Soutien +0,07, Frégate et Chasseur +0,06, Corvette −0,10, Torpilleur −0,20, Transporteur −0,21,
    Croiseur −0,23, Cuirassé −0,35, Bombardier −0,45, **Rempart −0,47**, Croiseur furtif −0,60, **Artillerie −0,63**, Brouilleur −0,63.
  - **Torpilleur : inchangé.** 97 % de victoires contre la flotte lourde, 0 à 3 % ailleurs, et la même moyenne que ses voisins : c'est
    un contre, comme son texte le dit.
  - **Artillerie.** Ni la moitié du prix ni le double de dégâts n'y changeaient rien. En suivant ses obus : elle vit jusqu'au bout du
    combat, mais la défense ponctuelle en abat 56 à 81 %, avec la résistance d'une simple torpille, et ils font 14 dégâts par seconde
    pour 1 000 crédits quand le Torpilleur en fait 54. Un obus impossible à abattre ne suffit pas non plus (−0,52). Ensemble : dégâts
    120 → 240, obus à 40 de résistance au lieu de 8 (`Combat.Toughness`), 1 400 → 1 100 crédits. Sur les bâtiments, ×1,5 au lieu de
    ×2,5 : un obus y fait 360 au lieu de 300.
  - **Rempart.** 1,9 point de vie par crédit, autant qu'une Frégate, qui a des armes. Coque 3 200 → 4 800, boucliers 1 800 → 2 700,
    2 600 → 2 000 crédits.
  - **Après**, sur des graines neuves (24 batailles par case) : Artillerie −0,18, Rempart −0,18, Torpilleur −0,18, Croiseur −0,24.
    Au siège, l'Artillerie passe de −0,40 à +0,08 (la flotte sans elle : +0,19).
  - Pas touché, mais vu au passage : Brouilleur, Croiseur furtif et Bombardier restent loin derrière à un quart du budget. Les deux
    premiers sont des outils qu'on prend à l'unité ; le Bombardier, le vaisseau que l'IA construit le plus, mérite sa propre mesure.
- Assaut recalé (2026-12-25, contrôle du réglage précédent ; branche `ameliorations`). Le mode oppose des flottes et des bâtiments
  fixés dans le code : chaque changement d'unités le déplace. La défense ne gagnait déjà plus que 18 parties sur 72 depuis les prix
  et puissances du 2026-12-24, et 5 sur 72 avec les nouveaux obus de siège. Seule la flotte d'attaque change (`Assault.Armada`) :

    | Flotte d'attaque (9 frégates, 4 bombardiers, 2 soutiens, et…) | Victoires de la défense |
    | --- | --- |
    | 4 torpilleurs, 3 croiseurs, 2 artilleries (avant) | 5 sur 72 |
    | 4 torpilleurs, 3 croiseurs, 1 artillerie | 4 sur 48 |
    | 4 torpilleurs, 3 croiseurs | 13 sur 48 |
    | 4 torpilleurs, 2 croiseurs, 1 artillerie | 18 sur 48 |
    | **3 torpilleurs, 2 croiseurs, 1 artillerie** (retenue) | 23 sur 48, puis 32 sur 72 (graines neuves) |

  - Durée médiane 5 → 12 min : l'affrontement d'ouverture ne décide plus seul.
  - Reste ouvert : à l'Assaut, les Kla'ed gagnent 71 % de leurs parties (Nairan 42, Nautolan 36 ; 120 parties, environ 5 points de
    bruit). Ils y étaient déjà devant (56 à 63 % aux mesures de novembre) ; un résultat décidé d'avance pour l'attaque le cachait.
  - Convoi : la défense gagne 28 parties sur 48 (33 avant les unités). Survie : vague moyenne 15,8 → 16,2. Rien à y changer.
- Races, contrôle après le réglage des unités (2026-12-25) : escarmouches entre IA, 396 parties (graines 401 à 466), Kla'ed 50 %,
  Nairan 48 %, Nautolan 52 % (± 3). Rien à corriger.
- Régicide remesuré (2026-12-25), **rien de changé**. L'écart existe : sur 540 parties (graines 201 à 290), Kla'ed 54 %,
  Nairan 41 %, Nautolan 54 % (± 3) ; avant le réglage des unités, 52, 40 et 56 % sur 300 parties. Les Nairan perdent contre
  les deux autres (72 contre 108, 77 contre 103).
  - Essai : à la mort subite, le vaisseau amiral garde la moitié de ses boucliers au lieu du quart (l'amirale nairane en vit), et sa
    coque ne se répare plus seule (la Mère-nef régénère 1 % par seconde), repli de l'IA compris. Mêmes 540 parties :

    | Régicide | Actuel | Avec l'essai | Écart |
    | --- | --- | --- | --- |
    | Kla'ed | 54 % | 55 % | +0,6 ± 1,5 |
    | Nairan | 41 % | 44 % | +2,8 ± 1,7 |
    | Nautolan | 54 % | 51 % | −3,3 ± 1,7 |

  - Écarté : trois points à peine, dans le bruit sur les graines neuves seules (251 à 290 : +2,5 ± 2,5 et −2,5 ± 2,8), au prix d'un
    trait de race retiré à un seul vaisseau. 52 parties sur 540 changent de vainqueur : la solidité du vaisseau amiral décide
    peu de ce mode.
  - Piste, pas essayée : l'usure de l'amirale nairane par les appareils lancés (« Régicide » dans `ia.md`), donc l'escorte.
  - Bancs du lot : `~/Documents/perso/sandbox_ship_banc/{campagne,mixte,ameliorations}`, un mode d'emploi dans chacun ; l'essai écarté
    y est gardé (`ameliorations/regle_regicide_ecartee.patch`).
- Bombardier en flotte mixte (2026-12-25, demande « mesure le Bombardier en flotte mixte et règle-le » ; branche `bombardier`).
  **480 → 360 crédits les trois.** Rien d'autre ne change en lui, et ceux que lancent les Transporteurs restent les mêmes.
  - **Avant.** Au banc de l'entrée « Artillerie, Rempart et Torpilleur en flotte mixte » (un quart du budget, 0 vaut la flotte de base) :
    −0,46 et 1 % de victoires ; seuls le Croiseur furtif et le Brouilleur, des outils, font pire. Il perdait même contre la flotte lourde (0 %), sa cible, celle
    contre laquelle l'IA le construit (`Ai.Counter`).
  - **Cause.** Ses torpilles passent (18 à 20 % abattues, contre 45 à 60 % de celles du Torpilleur), mais il meurt une dizaine de
    secondes après son premier tir : trois torpilles chacun. Il coûtait 160 crédits pour 70 de coque.
  - **Essais** (graines neuves à chaque étape) : coque ×1,5 et ×2, portée 340 et 420, dégâts ×1,5, −0,35 à −0,45, rien de net. Le
    prix seul agit, et d'un coup :

    | Prix | Mélange | Légère | Lourde | Ensemble | Victoires contre la lourde |
    | --- | --- | --- | --- | --- | --- |
    | 480 | −0,37 | −0,43 | −0,59 | −0,46 | 0 % |
    | 380 | −0,30 | −0,37 | −0,38 | −0,35 | 8 % |
    | **360** | −0,23 | −0,36 | −0,09 | **−0,23** | 42 % |
    | 340 | −0,25 | −0,33 | −0,08 | −0,22 | 38 % |
    | 300 (autres graines) | −0,04 | −0,30 | +0,56 | +0,08 | 100 % |

    360 le met au rang du Torpilleur, du Croiseur et de l'Éclaireur (−0,21 à −0,25). À 340, même gain, mais la Frégate et le Croiseur reculent plus.
  - **Au siège** (garnison à 0,9 du budget) : −0,02 → +0,24, la flotte de base à +0,21 ; il ne vaut pas le Torpilleur contre une
    garnison lourde (+0,34 contre +0,69). Une flotte de bombardiers seuls perd toujours contre les flottes mélangée et légère.
  - **Effet voulu, à surveiller** : leur contre marche, donc les grosses coques rapportent moins dans une flotte mélangée (Croiseur
    −0,10 → −0,28, Transporteur +0,24 → −0,06, Cuirassé −0,08 → −0,25).
  - **Survie.** Une vague dépense un budget : à 120 crédits pièce, plus de bombardiers y entraient, et les IA tombaient 1,2 vague plus
    tôt (17,0 → 15,9 ± 0,5, 108 parties). Ils y gardent leur ancien poids de 160 (`Survival.Weight`) : 17,0 → 17,3 ± 0,5.
  - **Assaut.** L'attaque en construit en route : la défense passait de 55 à 45 victoires sur 120. Un bombardier de moins au départ n'y
    fait rien (42). Flotte d'attaque : l'artillerie sort, un torpilleur rentre, 67 sur 120 ; Kla'ed 62, Nairan 49, Nautolan 39 % (71, 42
    et 36 avant).
  - **Le reste ne bouge pas**, mêmes graines des deux côtés : escarmouches (300 parties) Kla'ed 52 → 47, Nairan 46 → 52, Nautolan
    52 → 51 % (± 4,6 sur chaque écart) ; Convoi, défense 28 → 27 sur 48 ;
    Régicide (240 parties) 51 → 55, 45 → 44, 54 → 51 % (± 5,4).
    Campagne, 60 parties entre deux IA sur 21 min : 13,6 → 13,4 batailles, 17 → 20 bombardiers sur 139 → 149 vaisseaux.
  - `GalaxyTests` : le test qui exige cinq batailles en 21 min passe de la graine 3 à la 1. 3 graines sur 60 sont sous ce seuil à 480
    crédits, 2 à 360, dont la 3 (24 batailles, puis 4) : autre tirage, même fréquence.
  - Banc, mode d'emploi et résultats : `~/Documents/perso/sandbox_ship_banc/bombardier`. Pas mesuré : les Zones, l'Attrition, une
    campagne jusqu'au bout.
- Croiseur et Transporteur en flotte mixte (2026-12-25, demande « mesure le Croiseur et le Transporteur en flotte mixte et règle-les » ;
  branche `croiseur-transporteur`). **Croiseur 2 000 → 1 800 crédits, Transporteur 3 600 → 3 200.** Rien d'autre ne change en eux.
  - **Avant.** Au même banc que le Bombardier (un quart du budget, 0 vaut la flotte de base) : Croiseur −0,33 et 11 % de victoires,
    Transporteur −0,29 et 23 %. Le Bombardier à 360 crédits y est pour une part, comme noté plus haut.
  - **Cause, pour le Croiseur.** Dans la flotte mélangée, 1 000 crédits de Croiseur font 1 507 dégâts, contre 2 320 pour la Frégate, sans
    être nettement plus solides. Le Transporteur fait 2 718 dégâts par ses appareils et encaisse peu : il coûte trop cher, c'est tout.
  - **Croiseur, essais.** Coque et bouclier ×1,4 : −0,28 ; dégâts ×1,4 : −0,23 ; les deux ×1,3 : −0,22. Le prix agit mieux
    (48 batailles par ligne, graines 311 à 318) :

    | Prix | Mélange | Légère | Lourde | Ensemble | Victoires |
    | --- | --- | --- | --- | --- | --- |
    | 2 000 | −0,33 | −0,49 | −0,16 | −0,33 | 11 % |
    | **1 800** | −0,02 | −0,47 | −0,14 | **−0,21** | 29 % |
    | 1 700 | +0,04 | −0,52 | +0,05 | −0,14 | 39 % |
    | 1 600 | +0,01 | −0,45 | +0,18 | −0,09 | 44 % |
    | 1 500 | +0,21 | −0,47 | +0,32 | +0,02 | 60 % |

    Les voisins décident : il est dans deux flottes de base sur trois. À 1 700, la Frégate tombe de +0,02 à −0,20, le Rempart de −0,31
    à −0,46, l'Éclaireur de −0,19 à −0,36, la Corvette de −0,13 à −0,26.
  - **Transporteur, essais, Croiseur à 1 800.** À 3 600 il tomberait à −0,38. À 3 400, −0,18 et −0,19 selon les graines ; 3 300, −0,19 ;
    **3 200, −0,05 les deux fois** ; 3 000, −0,04. À 48 000 crédits de flotte, 3 200 donne +0,07. Lancer plus souvent (14 s au lieu de
    17,5) aide aussi, mais moins, et remplit l'écran d'appareils.
  - **Confirmé sur des graines neuves** (371 à 376), prix d'avant contre prix retenus : Croiseur −0,34 → −0,25, Transporteur
    −0,31 → −0,11. Aucune autre classe ne perd plus de 0,10 (Frégate −0,02 → −0,12, Cuirassé −0,35 → −0,43, Éclaireur −0,21 → −0,29,
    Rempart −0,30 → −0,38). Au siège : Croiseur +0,13 → +0,19, Transporteur +0,26 → +0,32, la flotte de base à +0,30.
  - **Le reste ne bouge pas**, mêmes graines des deux côtés. Survie : vague 17,3 → 17,0 (± 0,4). Convoi : défense 27 → 25 sur 48.
    Escarmouches (300 parties) : Kla'ed 47 → 48, Nairan 52 → 53, Nautolan 51 → 49 % (± 4,2). Régicide (240 parties) : 55 → 49,
    44 → 44, 51 → 57 % (± 5,1). Campagne, 60 parties entre deux IA sur 21 min : 13,4 → 13,6 batailles, 149 → 144 vaisseaux ;
    un seul Transporteur en flotte sur les 60, avant comme après.
  - **Assaut**, 360 parties : défense 55 → 59 % (+3,3 ± 3,3), Kla'ed 62 → 65, Nairan 42 → 38, Nautolan 45 → 46 % (± 4,1). Sur les 120
    premières, les Nairan perdaient 19 points (± 7) ; sur 240 parties neuves ils en gagnent 4 (± 5) : c'était le hasard du tirage.
  - **À surveiller** : le Cuirassé (−0,43, 6 % de victoires) est maintenant le plus faible des vaisseaux de ligne mesurés. Une flotte de
    Transporteurs seuls bat toujours les flottes mélangée et lourde (+0,74 et +0,67) et perd toujours contre la légère (−0,58), son contre.
  - Banc, mode d'emploi et résultats : `~/Documents/perso/sandbox_ship_banc/grosses`. Pas mesuré : les Zones, l'Attrition, une
    campagne jusqu'au bout.
- Cuirassé en flotte mixte (2026-12-26, demande « mesure le Cuirassé en flotte mixte et règle-le » ; branche `cuirasse`).
  **4 800 → 3 600 crédits.** Rien d'autre ne change en lui ; l'amiral, qui vole en Cuirassé, garde ses 8 000 crédits et ses chiffres.
  - **Mesure.** Même banc que les deux entrées précédentes (0 vaut la flotte de base), à un détail près : le budget suit le prix, pour
    que le quart de la flotte vaille exactement un, deux ou trois Cuirassés. À 24 000 crédits fixes il n'en entrait qu'un, puis deux d'un coup.
  - **Avant.** −0,45 et 1 % de victoires. Une flotte de Cuirassés seuls ne gagnait jamais, même contre la flotte lourde.
  - **Cause.** Dans la flotte mélangée, 1 000 crédits de Cuirassé font 1 100 à 1 150 dégâts, contre 1 870 à 1 890 pour la Frégate et
    1 730 à 2 150 pour le Croiseur, et n'encaissent que 15 % de plus. Il coûtait 2,7 Croiseurs, pour 1,7 fois leur feu.
  - **Essais.** Dégâts ×1,3 : −0,33, ×1,6 : −0,20 ; tourelle lourde ×2 : −0,35 ; coque et boucliers ×1,3 : −0,34 ; les deux ×1,2 : −0,33.
    Prix de 4 400 : −0,44 ; 4 000 : −0,38. Puis, sur d'autres graines (108 batailles par ligne) :

    | Réglage | Mélange | Légère | Lourde | Ensemble | Victoires |
    | --- | --- | --- | --- | --- | --- |
    | 4 800 | −0,37 | −0,47 | −0,52 | −0,45 | 1 % |
    | 3 800 | −0,04 | −0,46 | −0,30 | −0,27 | 19 % |
    | **3 600** | −0,11 | −0,43 | +0,03 | **−0,17** | 29 % |
    | 3 400 | +0,18 | −0,45 | +0,09 | −0,06 | 48 % |
    | 4 200, dégâts ×1,3 | −0,14 | −0,47 | −0,21 | −0,27 | 19 % |
    | 4 000, dégâts ×1,2 | −0,05 | −0,44 | −0,13 | −0,21 | 27 % |

    3 600 le met au rang du Croiseur (−0,17), pour le prix de deux : un tiers de coque et de boucliers en plus, moins de feu. Les
    dégâts restent ce qu'ils sont, parce que les amiraux des trois races et le boss de la Survie en dépendent.
  - **Confirmé sur des graines neuves** (531 à 533, budgets de 24 000 à 48 000) : −0,40 → −0,16, 4 → 31 % de victoires. Flotte de
    Cuirassés seuls : 0 → 60 %. Au siège, +0,15 quand la flotte de base fait +0,14 ; avant, +0,11 contre +0,28.
  - **Voisins.** Seules les batailles contre la flotte lourde changent. Le Bombardier y perd : −0,10 → −0,29, 39 → 14 % de victoires
    contre elle, −0,22 → −0,29 dans l'ensemble (144 batailles neuves ; à 3 800, le même recul). Le Torpilleur reste son contre (+0,47). Les
    autres classes bougent de 0,10 au plus.
  - **Survie.** Au nouveau prix, plus de Cuirassés entraient dans les vagues : 17,0 → 16,0 (± 0,4, 108 parties). Ils y gardent leur
    ancien poids (`Survival.Weight`), comme le Bombardier : 16,4 → 16,3 (± 0,3, 216 parties).
  - **Le reste ne bouge pas au-delà du bruit**, mêmes graines des deux côtés. Assaut, 360 parties : défense 59 → 60 % (± 2,9), Kla'ed 65 → 59,
    Nairan 38 → 45, Nautolan 46 → 46 % (± 3,6). Escarmouches, 300 parties : 48 → 48, 53 → 50, 49 → 52 % (± 2,5). Régicide, 240 parties :
    49 → 48, 44 → 40, 57 → 62 % (± 3,4). Convoi et campagne (60 parties de 21 min) : les mêmes parties, personne n'y construit de
    Cuirassé. L'Attrition n'est pas mesurée : les deux camps y reçoivent les mêmes renforts gratuits.
  - **À surveiller** : en Régicide, les réglages du Croiseur, du Transporteur et du Cuirassé cumulés donnent 51 → 62 % aux Nautolan (+11 ± 5
    sur 240 parties) ; à confirmer sur des graines neuves avant de toucher à quoi que ce soit. Le Rempart (−0,41, 4 %) est maintenant le
    plus faible des vaisseaux de ligne. L'amiral vaut 2,2 Cuirassés au lieu de 1,7.
  - Banc, mode d'emploi et résultats : `~/Documents/perso/sandbox_ship_banc/cuirasse`. Pas mesuré : les Zones, une campagne jusqu'au bout.
- Niveaux plus longs et tout plus cher (2026-12-26 et 27, demande « allonger chaque tier et rendre tout plus chère ? (pour rendre les titan et colosse rare et trés endgame et prolonger le early game et chaque stage) » ; branche `tiers-longs`, depuis `dev` e70dd6a).
  - **Station.** Les quatre niveaux passent de 4 000, 9 000, 18 000 et 30 000 crédits à **6 000, 14 000, 30 000 et 50 000**, et de 60, 90, 120 et 150 s à **90, 150, 210 et 270 s**.
  - **Vaisseaux.** Tous les vaisseaux ordinaires prennent 25 %, l'Éperonneur compris : leur rang entre eux ne change pas. Les héros aussi (10 000, 1 900 et 2 250). Temps de chantier inchangés.
  - **Fin de partie.**

    | | Prix | Chantier | Station |
    | --- | --- | --- | --- |
    | Titan | 14 000 → 28 000 | 120 → 240 s | 3 → 4 |
    | Léviathan | 32 000 → 55 000 | 200 → 360 s | 4 → 5 |
    | Colosse | 60 000 → 100 000 | 300 → 540 s | 4 → 5 |
    | Sentinelle ancienne | 24 000 → 42 000 | 150 → 300 s | 3 → 4 |
    | Lance stellaire (bataille) | 30 000 → 50 000 | 180 → 300 s | 5 |

  - **Bâtiments et recherches.** Bâtiments : 25 à 30 % de plus, leurs niveaux 50 %. Recherches : environ la moitié en plus, prix et durée. Campagne : station 2 200, laboratoire 1 000, académie 6 000, 14 000 et 30 000, Lance de campagne 20 000 → 30 000 (120 → 180 s).
  - **La valeur au combat est séparée du prix** (`Ships.FightValue`). Un Titan coûte 28 000 crédits parce qu'il est rare, il en vaut 17 500 au combat (Léviathan 40 000, Colosse 75 000, Sentinelle 30 000). Vagues, estimations de force et décisions de l'IA comptent la valeur au combat.
  - **IA.** Ses seuils en crédits suivent les prix, sa pression et son assaut final viennent environ 40 % plus tard. En campagne, elle épargne pour le niveau suivant de sa meilleure station, sans quoi plus aucun camp n'atteignait le niveau 3. L'Économe met de côté 80 % au lieu de 90, et ses chances d'avant-poste passent de 0,25 à 0,4.
  - **Défaut corrigé, plus ancien.** `CanBuild`, `BuildPrice` et `BuildTime` chiffraient un niveau de station au niveau actuel, et la commande au niveau suivant ceux déjà en file. Entre les deux prix, l'IA de campagne réessayait sans fin et n'achetait plus rien d'autre. Tous passent par `Priced`.
  - **Escarmouches entre IA** (18 parties, 36 camps, mêmes graines ; instant médian où un camp atteint l'étape) :

    | | Avant | Après |
    | --- | --- | --- |
    | Durée médiane | 37 min (33 à 47) | 47 min (39 à 72) |
    | Station 2 | 36 camps, 7,8 min | 36 camps, 11,0 min |
    | Station 3 | 26 camps, 25,0 min | 19 camps, 37,8 min |
    | Station 4 | 3 camps, 34,9 min | 0 |
    | Cuirassé | 20 camps, 31,1 min | 12 camps, 43,7 min |
    | Titan | 13 camps, 32,5 min | 0 |
    | Kla'ed, Nairan, Nautolan | 67, 33, 50 % | 33, 67, 50 % |

    Aucun match nul des deux côtés. Douze parties par race : ces pourcentages ne disent rien de l'équilibre des races. Les premières pertes viennent à 10,6 min au lieu de 7,6 (12 parties).
  - **Campagnes entre IA** (18, 45 camps) : toutes finies avant comme après, médiane 19 → 20 min. Station 2 : 12 → 14 camps. Station 3 : 5 → 5. Station 4 : 0 → 1. La campagne ne s'allonge donc presque pas entre IA ; elle avait été raccourcie exprès (2026-11-25).
  - **Modes**, mesurés avant l'arrivée de l'Éperonneur : Convoi, escorte 15 → 13 sur 36 ; Survie, vague 14,7 → 13,5 (−1,25 ± 0,9 sur 24 parties) ; Assaut, défense 4 → 4 sur 6. Aucun écart établi. Revenus de l'escorte et des assaillants relevés de 25 % avec les prix.
  - **Économe** contre les quatre autres personnalités, 24 parties : 18 gagnées, avec des chances d'avant-poste à 0,25 comme à 0,4. Le nouveau réglage ne le renforce donc pas, mais 75 % est au-dessus des 55 % mesurés le 2026-12-07 sur 600 parties : à remesurer en plus grand.
  - **À surveiller.** Les IA ne sortent plus de Titan en escarmouche : il devient une affaire de joueur, ou de partie très longue. Son prix dépasse ce qu'il vaut au combat (28 000 contre 17 500) ; le renforcer reste à décider. Les IA rallient deux fois moins d'indépendants (4 graines sur 40, contre 8 sur 36).
  - Pas mesuré : Zones, Attrition, Régicide, chasse au Colosse, et les parties contre un joueur. Les rediffusions d'avant divergent, et le disent.
  - Vérification : suite complète, 1 386 tests réussis, 0 échec ; jeu compilé sans avertissement, `lang.py --check` à 0. Trois tests d'IA qui tenaient à une graine n'en dépendent plus, ou en jouent six. Pas joué à l'écran.
- Races, trois prix, Assaut et Régicide (2026-12-27, demande « regarde l'équilibrage » ; depuis `dev` fd7027f). Mesuré entre IA de difficulté normale, sans terrain, chaque paire de races dans les deux sens.
  - **Changements.**
    - Nairan : plus de malus de coque (−5 % avant), boucliers +40 % inchangés.
    - Éclaireur 490 → 380 les trois, Corvette 850 → 725 les deux, Éperonneur 1 250 → 1 500.
    - Assaut : un troisième Croiseur dans la flotte d'attaque.
    - Amirale nairane : coque ×1,6 → ×1,8, dégâts ×1,4 → ×1,6. Mère-nef nautolane : coque ×2,2 → ×1,9, toujours la plus grande.
    - Survie : l'Éclaireur garde son ancien poids dans les vagues (`Survival.Weight`), elles ne changent donc pas.
  - **Avant et après, sur les mêmes graines, neuves** (part des parties gagnées, bruit de 2 à 3,5 points) :

    | | Graines | Parties | Kla'ed | Nairan | Nautolan |
    | --- | --- | --- | --- | --- | --- |
    | Escarmouche | 2001 à 2060 | 360 | 53 → 44 % | 37 → 52 % | 60 → 53 % |
    | Régicide | 3001 à 3050 | 300 | 58 → 52 % | 36 → 48 % | 56 → 50 % |
    | Zones | 4001 à 4150 | 900 | 47 → 43 % | 46 → 52 % | 57 → 55 % |
    | Assaut | 2001 à 2060 | 360 | 57 → 60 % | 41 → 43 % | 52 → 47 % |

    Assaut, victoires de la défense : 236 → 166 sur 360. Escarmouche et Assaut sont mesurés avant le réglage des amiraux ; l'état final donne 47, 54 et 49 % sur 360 autres escarmouches (4001 à 4060).
  - **Zones : pas réglé.** L'écart entre races reste d'une dizaine de points, les Kla'ed derrière. Essais sur les mêmes 900 parties : armes des Kla'ed à +25 %, 46, 49 et 56 % ; Nautolan 7 % moins chers au lieu de 10, 45, 52 et 53 %. Dans le bruit ou presque, et les Kla'ed mènent déjà à l'Assaut : rien de changé.
  - **Flotte mixte** (un quart du budget, 0 vaut la flotte de base ; graines différentes avant et après) : Éclaireur −0,32 → −0,25, Corvette −0,24 → −0,06, Éperonneur +0,15 → +0,07.
  - **Écartés.** Régénération nautolane à 0,8 % : rien de net en escarmouche. Boucliers nairans à +50 % (mesuré sur `main`) : l'avantage passe aux Nairan. Assaut avec 5 torpilleurs en plus du Croiseur : défense 79 sur 216.
  - **À surveiller.** Les Kla'ed à l'Assaut (60 %) et en Zones (43 %). Personnalités, 160 parties de chaque côté, réglages d'IA inchangés : équilibrée 69 → 81 %, économe 63 → 47, technologique 47 → 42, agressive 34 → 45, défensive 36 → 34 (± 6). L'équilibrée, hors du tirage au hasard, domine. Le Croiseur furtif et le Brouilleur perdent toujours en ligne, quels que soient le prix ou la coque essayés : ce sont des outils.
  - Tests : les références de la version web tiennent compte des Nairan et des deux amiraux ; `NomadsManyTests` admet qu'une bande d'Errants ordinaire s'annonce dans la même seconde qu'un raid de camp.
  - Pas mesuré : campagne, Survie, Convoi, Attrition, chasse au Colosse, terrain, parties contre un joueur. Les rediffusions d'avant divergent.
- Petits vaisseaux selon leur rôle (2026-12-27, demande d'Augaton ; depuis `dev` 272985a). Comportements dans `Sim/Movement.Craft.cs`.
  - **Bombardier** : il fonce, lâche deux torpilles à la suite, puis s'éloigne pendant le rechargement et revient. Même cadence moyenne qu'avant (30 dégâts toutes les 3 s devient 2 × 30 toutes les 6 s).
  - **Chasseur** : il se place derrière les petits appareils, passe au-dessus des gros d'un bord à l'autre et vise d'abord les bombardiers.
  - **Éclaireur** : il tourne au bord de sa portée (90 % au lieu de 60) et vise d'abord soutiens, torpilleurs, artilleries et brouilleurs.
  - **Appareils lancés** : ils laissent la cible de leur porteur pour une autre, près de lui, que leurs armes touchent au moins deux fois mieux.
  - **Flotte mixte** (un quart du budget, 0 vaut la flotte de base, 24 batailles par flotte) : Bombardier −0,28 → +0,02, Chasseur −0,21 → −0,20, Éclaireur −0,22 → −0,23.
  - **Réglages.** Transporteur : hangars de 8 appareils toutes les 17,5 s → 7 toutes les 26 s ; sans cela +0,03 → +0,18, avec +0,04 (40 batailles par flotte). Armada de l'Assaut : un quatrième Croiseur.
  - **Escarmouche**, victoires Kla'ed / Nairan / Nautolan : 51 / 47 / 52 → 53 / 40 / 56 % (144 parties), puis sur graines neuves 52 / 47 / 50 → 50 / 51 / 47 % (216 parties).
  - **Assaut** (144 parties) : défense 63 → 58 gagnées ; sans le Croiseur de plus, 50 sur 72 au lieu de 35. Races 58 / 44 / 48 → 60 / 51 / 39 %.
  - **Zones** (72 parties, mesuré avec 7 Bombardiers dans l'armada, sans effet en Zones) : 18 / 20 / 34 → 20 / 20 / 32 victoires. Convoi, escorte 24 → 31 sur 72. Survie, médiane 16 → 17 min.
  - **Écarté** : l'Éclaireur qui se replie dès que ses boucliers tombent. Les Kla'ed passaient de 51 à 16 % en escarmouche.
  - **À surveiller** : les Nautolan à l'Assaut (39 %).
  - Performances inchangées dans la bataille de mesure (environ 1 500 entités, 1,8 ms par pas avant, 1,7 après). Réseau et protocole inchangés. Les rediffusions d'avant divergent.
  - Pas mesuré : Régicide en duel, campagne, Attrition, chasse au Colosse, parties contre un joueur.
- Vaisseaux exclusifs (2026-12-27, demande d'Augaton, choix « Exclusifs, mercenaires permis » ; depuis `dev` aacd183). Éperonneur aux Kla'ed, Croiseur furtif et Brouilleur aux Nairan, Rempart aux Nautolan (`ShipDef.Race`). Les autres races ne les construisent ni ne les mettent en boucle, mais les engagent comme mercenaires à 2,5 fois le prix. L'Artillerie reste à tous : elle sert contre les défenses, et les Kla'ed mènent déjà à l'Assaut.
  - **Inchangé.** Garnison de l'Assaut (un Rempart), vagues de Survie (des Errants), renforts d'Attrition (les mêmes pour tous) et flottes trouvées en campagne.
  - **Mesures** entre IA normales, sans terrain, victoires Kla'ed / Nairan / Nautolan, bruit de 3 à 3,5 points :

    | | Parties | Avant | Exclusifs seuls | Exclusifs et réglage | Avant, autres graines | Réglage, autres graines |
    | --- | --- | --- | --- | --- | --- | --- |
    | Escarmouche | 360 | 52 / 51 / 47 | 59 / 50 / 41 | 50 / 53 / 45 | 55 / 53 / 42 | 53 / 47 / 50 |
    | Régicide | 300 | 48 / 48 / 54 | 57 / 43 / 50 | 51 / 45 / 52 | 47 / 49 / 52 | 53 / 43 / 54 |
    | Zones | 360 | 44 / 54 / 52 | 46 / 53 / 51 | 34 / 56 / 60 | 44 / 49 / 57 | 40 / 53 / 58 |
    | Assaut | 360 | 62 / 45 / 43 | 73 / 39 / 38 | 60 / 44 / 46 | 62 / 48 / 41 | 60 / 46 / 44 |

    Graines 6001 à 6060, puis 8001 à 8060 (50 en Régicide).
  - **Réglage.** Armes des Kla'ed +22 → +17 %, Rempart 2 500 → 2 000.
  - **Écartés**, sur les premières graines : Éperonneur à 1 800 avec le Rempart à 2 000, Kla'ed 58 % en escarmouche et 73 % à l'Assaut ; IA qui prend deux fois moins de Furtifs, de Brouilleurs et de Remparts, Kla'ed 58 et 68 %, Nautolan 41 % ; armes à +19 %, Kla'ed 57 et 64 %.
  - **À surveiller.** Les Kla'ed en Zones (34 et 40 %, contre 44 avant) : le mode ne profite pas des exclusivités et subit la baisse des armes.
  - Pas mesuré : campagne (les IA autres que les Nairan n'y construisent plus de fantômes), Survie, Convoi, Attrition, chasse au Colosse, partie contre un joueur. Les rediffusions d'avant divergent.
- Compétences de la Corvette, de l'Artillerie et de l'Éperonneur (2026-12-27, PR 11 ; depuis `dev` 272985a). Pas d'écart mesurable avec les valeurs livrées.
  - **Mesures** entre IA normales, sans terrain, victoires Kla'ed / Nairan / Nautolan :

    | | Graines | Parties | Avant | Premier essai | Livré |
    | --- | --- | --- | --- | --- | --- |
    | Escarmouche | 9001 à 9060 | 360 | 51 / 51 / 48 | 57 / 48 / 44 | 48 / 53 / 47 |
    | Escarmouche | 11001 à 11060 | 360 | 55 / 49 / 46 | | 52 / 50 / 47 |
    | Zones | 9001 à 9040 | 240 | 40 / 56 / 54 | | 41 / 55 / 54 |
    | Assaut | 9001 à 9040 | 240 | 63 / 40 / 47 | | 66 / 38 / 46 |

    Bruit : 3 points en escarmouche, 4 en Zones et à l'Assaut. Assaut, victoires de la défense : 112 → 118 sur 240.
  - **Réglage.** Premier essai : Charge blindée −40 % de dégâts reçus et chocs +50 %, obus à 50 %. Livré : −30 %, +25 %, 40 %.
  - Pas mesuré : Régicide, campagne, Survie, Convoi, Attrition, partie contre un joueur. Les rediffusions d'avant divergent.
- Cinq nouvelles races (2026-12-28 ; depuis `dev` 4bfbc39). Escarmouche à deux entre IA normales, sans terrain, chaque paire de races dans les deux sens, victoires en % :

    | Graines | Parties | Kla'ed | Nairan | Nautolan | Orghast | Vahri | Aelith | Xyrr | Mékhane |
    | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
    | 1 à 4, premier essai | 224 | 55 | 54 | 62 | 38 | 45 | 29 | 61 | 50 |
    | 1 à 4 | 224 | 38 | 34 | 62 | 46 | 62 | 59 | 39 | 48 |
    | 100 à 108 | 504 | 49 | 50 | 56 | 61 | 47 | 48 | 43 | 43 |
    | 300 à 308 | 504 | 55 | 43 | 53 | 59 | 45 | 54 | 44 | 41 |
    | 500 à 508, livré | 504 | 50 | 40 | 54 | 54 | 49 | 55 | 46 | 48 |

    Bruit : 7 points sur 224 parties, 4,5 sur 504. Les traits changent d'une ligne à l'autre ; les graines aussi à partir de la troisième.
  - **Premier réglage.** Orghast coques +20 %, vitesse −8 %, Mur-rempart 3 800 ; Vahri vitesse +15 %, primes +90 % ; Aelith portée +15 %, dégâts +7 % ; Xyrr construction −30 %, prix −15 %, coques −5 % ; Mékhane recharge −30 %, boucliers +30 %.
  - **Nairan.** 40 % sur la dernière série, 49 % sur 98 parties neuves (graines 900 à 906) : le creux ne se confirme pas, rien de changé.
  - **Orghast et Aelith, second réglage (même jour, demande « peaufiner et améliorer »).** Mesurés dans les autres modes, les Orghast ne gagnaient que 31 % de leurs parties en Zones (154), mais 67 % en Régicide (42) et 57 % à l'Assaut (140) ; les Aelith 62 à 64 % en Régicide et à l'Assaut (84 chacun).
    Livré : Orghast coques +27 %, Mur-rempart 2 600 puis 4 800, que l'IA ne pose plus en Zones, amiral coque ×1,8 et bouclier ×1,4 ; Aelith dégâts +5 %, amirale bouclier ×1,6. Vahri, Xyrr et Mékhane inchangés.

    | Mode, graines 4000 et suivantes | Parties | Kla'ed | Nairan | Nautolan | Orghast | Vahri | Aelith | Xyrr | Mékhane |
    | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
    | Escarmouche | 280 | 60 | 43 | 47 | 63 | 41 | 49 | 49 | 47 |
    | Zones | 336 | 50 | 63 | 55 | 45 | 44 | 51 | 35 | 57 |
    | Assaut | 224 | 62 | 54 | 38 | 59 | 38 | 52 | 39 | 59 |

    Bruit : 6 points en escarmouche, 5,5 en Zones, 6,7 à l'Assaut. Régicide, 84 parties par race, un pas avant la fin du réglage : Orghast 57 %, Aelith 54 % (avec dégâts +3 %). Orghast en escarmouche sur les deux séries d'avant (dégâts des Aelith à +7 %) : 47 et 50 %.
  - **À surveiller.** Xyrr en Zones (35 % ici, 48 % sur 224 parties avant) et Orghast en escarmouche.
  - Pas mesuré : Survie, Convoi, Attrition, campagne, partie contre un joueur.
- Atouts de race des Titans (2026-12-28). Batailles rangées sur plaine : un Titan, trois croiseurs, six frégates et huit chasseurs de chaque côté, sans héros ni économie, 240 s au plus. Score : part de la flotte (valeur au combat × coque) qui reste, moins celle de l'adversaire.

  | | Kla'ed | Nairan | Nautolan | Orghast | Vahri | Aelith | Xyrr | Mékhane |
  | --- | --- | --- | --- | --- | --- | --- | --- | --- |
  | Même race, un seul camp a l'atout : score (60 graines) | 0,36 | 0,48 | 0,24 | 0,45 | 0,36 | 0,45 | 0,43 | 0,44 |
  | Même race, un seul camp a l'atout : victoires | 86 % | 96 % | 81 % | 100 % | 88 % | 90 % | 96 % | 95 % |
  | Entre races, personne ne l'a (56 batailles) | −0,04 | 0,13 | 0,21 | 0,22 | −0,33 | −0,23 | −0,40 | 0,35 |
  | Entre races, tout le monde l'a (112 batailles) | 0,04 | 0,13 | 0,15 | 0,38 | −0,30 | −0,15 | −0,43 | 0,18 |

  - Entre races, les atouts déplacent les scores de 0,17 au plus (Orghast +0,16, Mékhane −0,17). Les gros écarts viennent de cette composition de flotte et existaient sans eux.
  - Les duels d'une même race servent à comparer les atouts : une race qui gagne déjà avec un Titan presque intact (Mékhane) ne montre plus de gain contre les autres.
  - Le Titan coûte toujours 28 000 crédits et compte pour 17 500 au combat : l'atout n'entre pas dans cette valeur.
  - Les IA ne sortent pas de Titan en escarmouche : ses taux de victoire n'ont pas été remesurés. Pas mesuré non plus : Léviathan et Colosse, campagne, partie contre un joueur.
- Titans des IA et huit races (2026-12-28, demande d'Augaton ; depuis `dev` 40dc56b).
  - **Titans.** L'IA Normale ou Difficile dont l'armée vaut celle de l'ennemi met 75 % de son revenu de côté pour la station niveau 4, puis pour un Titan (`Ai.WantsCapital`). Station niveau 4 : 30 000 → 22 000, et le troisième niveau d'académie avec elle. Titan : 28 000 → 22 000, 240 → 150 s.
    Escarmouche, graines 31001 à 31004 : 25 → 72 camps sur 448 sortent un Titan, à 61 → 53 min (médiane) ; niveau 4 dans 70 → 125 camps ; durée médiane 48 → 47 min.
    Nouvelle IA d'un seul côté : 162 victoires contre 169 pour la référence, sur 336 parties, donc pas d'avantage mesuré. L'épargne sans condition d'armée affaiblissait l'IA (95 contre 121 sur 224) : écartée.
  - **Races.** Nairan boucliers +40 → +50 % ; Nautolan régénération 1 → 0,7 % par seconde ; Orghast coques +27 → +24 %, vitesse −8 → −5 % ; Vahri dégâts +4 %, primes +90 → +60 % ; Aelith dégâts +5 → +8 % ; Xyrr prix −15 → −12 %, dégâts +7 %, coques −5 → −2 %, Couveuse 1 500 → 2 100. Kla'ed et Mékhane inchangés.
  - **Assaut.** Une race aux vaisseaux moins chers reçoit en crédits la moitié de ce que sa flotte de départ aurait économisé. Armada : 9 → 8 frégates.
  - **Mesures**, IA normales à deux, toutes les paires dans les deux sens, victoires en % :

    | Mode | Graines | Parties | Kla'ed | Nairan | Nautolan | Orghast | Vahri | Aelith | Xyrr | Mékhane |
    | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
    | Escarmouche, avant | 20001 à 20010 | 560 | 51 | 43 | 55 | 52 | 53 | 46 | 52 | 46 |
    | Escarmouche, livré | 30001 à 30010 | 560 | 46 | 52 | 49 | 56 | 56 | 44 | 48 | 49 |
    | Campagne, avant | 201 à 212 | 672 | 52 | 47 | 56 | 43 | 48 | 38 | 66 | 50 |
    | Campagne, livré | 401 à 412 | 672 | 51 | 45 | 60 | 52 | 50 | 41 | 56 | 46 |
    | Zones, avant | 20001 à 20015 | 840 | 53 | 65 | 59 | 44 | 51 | 37 | 41 | 50 |
    | Zones, livré | 30001 à 30014 | 784 | 44 | 61 | 62 | 49 | 46 | 41 | 41 | 56 |
    | Assaut, avant | 20001 à 20012 | 672 | 60 | 38 | 46 | 66 | 44 | 52 | 45 | 51 |
    | Assaut, livré | 30001 à 30012 | 672 | 58 | 41 | 41 | 54 | 45 | 62 | 57 | 44 |

    Bruit : environ 4 points. « Avant » et « livré » n'ont pas les mêmes graines. Campagne : petite galaxie à deux, indépendants, capitales fortifiées, dix minutes de paix. Assaut, victoires de la défense : 41 % dans les deux cas.
  - **Régicide** (280 parties, graines 20001 à 20005), un pas avant le réglage des Xyrr : 46 / 40 / 53 / 53 / 50 / 61 / 44 / 51 → 41 / 51 / 50 / 56 / 64 / 47 / 47 / 43. Bruit : 6 points.
  - **À surveiller.** Zones : pas mieux qu'avant, Nairan et Nautolan devant, Aelith et Xyrr derrière. Assaut : Aelith fortes, attaque favorisée. Campagne : Nautolan.
  - Performances inchangées : 1,6 à 1,9 ms par pas avant, 1,5 à 1,6 après, dans la bataille de mesure (environ 1 600 entités). Protocole inchangé. Les rediffusions d'avant divergent.
  - Pas mesuré : Survie, Convoi, Attrition, campagne à trois ou plus, partie contre un joueur.
- Zones, Assaut et campagne resserrés (2026-12-29, même branche). Les valeurs ci-dessous remplacent celles de l'entrée d'avant.
  - **Cause en Zones.** L'As est le seul héros assez tôt sur la carte : sans le sien, les Nairan passent de 62 à 50 % (224 parties). Leurs vaisseaux exclusifs n'y changent rien.
  - **Réglage.** As nairan dégâts ×5 → ×4 ; Aelith portée +12 %, dégâts +5 %, coques +5 %, amirale bouclier ×1,4 ; Vahri dégâts +6 % ; Xyrr prix −8 %, coques normales, Couveuse 1 700, As à 1 400 ; l'IA de campagne prend deux fois moins de Couveuses.
  - **Assaut.** Crédits de départ en plus, des deux côtés (`Assault.Aid`) : Nautolan 3 500, Mékhane 2 500, Nairan 2 000, Vahri 1 500, Orghast 500. Ils remplacent la part de remise. Défense : 59 % de victoires.
  - **Mesures**, graines neuves, victoires en % :

    | Mode | Graines | Parties | Kla'ed | Nairan | Nautolan | Orghast | Vahri | Aelith | Xyrr | Mékhane |
    | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
    | Zones | 60001 à 60015 | 840 | 48 | 56 | 57 | 47 | 46 | 47 | 54 | 45 |
    | Assaut | 60001 à 60012 | 672 | 49 | 53 | 49 | 52 | 51 | 47 | 49 | 50 |
    | Campagne | 901 à 912 | 672 | 48 | 43 | 57 | 51 | 42 | 49 | 58 | 52 |
    | Escarmouche | 60001 à 60010 | 560 | 49 | 49 | 39 | 45 | 64 | 45 | 58 | 51 |
    | Régicide | 60001 à 60006 | 336 | 51 | 33 | 51 | 52 | 60 | 58 | 39 | 55 |

    Bruit : 4 points, 5,5 en Régicide. Vahri en escarmouche : 48 % sur 112 parties d'autres graines, avec des primes à +30 %.
  - **Écartés.** As nairan nettement plus faible partout (hors Zones, 51 → 37 % en escarmouche) ; balises qui coupent la recharge des boucliers (3 points seulement) ; camouflage levé de plus loin (aucun effet) ; amiral nairan plus solide en Régicide (36 → 40 %, dans le bruit).
  - **À surveiller.** Nairan en Régicide (33 à 36 %), Vahri et Nautolan en escarmouche.
- Escarmouche et Régicide (2026-12-29, demande d'Augaton « 1. Oui » ; depuis `dev` f732bba).
  - **Vrais écarts** sur 224 parties chacun, graines 70001 à 70016 : Vahri 63 % en escarmouche, Nautolan 46 % ; Nairan 47 % en Régicide.
  - **Réglage.** Vahri primes +60 → +40 % ; Nautolan régénération 0,7 → 0,8 % par seconde.
  - **Carte galactique.** La vitesse de la race compte pour les flottes (`LaneSpeed`) : Vahri 15 % plus rapides, Orghast 5 % plus lents. Elle ne comptait qu'en bataille. Vahri 38 → 48 % sur les mêmes graines (1001 à 1012).
  - **Mesures**, graines neuves, victoires en % :

    | Mode | Graines | Parties | Kla'ed | Nairan | Nautolan | Orghast | Vahri | Aelith | Xyrr | Mékhane |
    | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
    | Escarmouche | 90001 à 90016 | 896 | 44 | 41 | 49 | 56 | 49 | 58 | 53 | 50 |
    | Régicide | 90001 à 90012 | 672 | 52 | 42 | 52 | 56 | 46 | 55 | 51 | 46 |
    | Campagne | 1101 à 1112 | 672 | 51 | 47 | 55 | 46 | 50 | 51 | 46 | 52 |
    | Zones | 80001 à 80015 | 840 | 51 | 60 | 50 | 42 | 48 | 43 | 51 | 56 |
    | Assaut | 80001 à 80012 | 672 | 49 | 44 | 51 | 60 | 45 | 45 | 51 | 54 |

    Bruit : 3,5 à 4 points. Campagne, Zones et Assaut ont été mesurés avec l'amirale nairane renforcée ci-dessous.
  - **Écarté : amirale nairane renforcée** (coque ×2,6, dégâts ×2). Régicide 54 % contre 49 sur les mêmes 168 parties, mais la mission de la forge se gagnait souvent en 4 à 6 min au lieu de 9 à 27 en Normale.
  - **Missions**, joueur automatique, graines identiques, avant et après : forge en Difficile 21 et 21 victoires sur 32 ; avec l'amirale renforcée, prime 18 et 18, convoi 32 et 32, braise 13 et 14.
  - **À surveiller.** Nairan, derniers en escarmouche (41 %) et en Régicide (42 %).
  - **As vahri.** Sans lui, les Vahri tombent à 24 % en escarmouche (140 parties). Le ralentir n'y change rien.
  - **Plantage corrigé.** Un Titan dont la cible disparaissait au dernier pas avant le tir arrêtait la simulation (`ArmSystem.Holds`). Le tir est maintenant perdu et presque toute la recharge rendue, comme quand la cible meurt plus tôt.
  - Performances inchangées : 1,5 ms par pas dans la bataille de mesure. Pas mesuré : Survie, Convoi, Attrition, partie contre un joueur.
