# Intelligence artificielle

IA de bataille et de campagne, personnalités, niveaux de difficulté. Entrées dans l'ordre où elles ont été écrites, la plus récente en dernier.

- Personnalités d'IA (`Sim/Data/Personalities.cs`), en bataille comme en campagne : équilibrée (l'IA
  d'avant, au calcul près), agressive, défensive, économe, technologique. Au salon, « Au hasard » par
  défaut, tiré de la graine et de la place (le même partout, sans toucher aux tirages du monde) ;
  rediffusions 3. Tests : `PersonalityTests` ; séries IA contre IA : `PersonalityBalanceTests`.
  - Séries du 2026-11-03 (chaque paire, même race des deux côtés, chaque départ tour à tour : 16
    parties par personnalité). Bataille (60 min au plus) : technologique 75 %, défensive 63 %,
    équilibrée 44 %, économe 31 %, agressive 25 % ; 2 nuls ; médiane 38 min. La technologique fait
    jeu égal avec l'équilibrée et bat surtout les trois autres. Avant réglage : agressive 6 %,
    technologique 81 %. Campagne (petite galaxie, 60 min au plus) : équilibrée, agressive et
    technologique 56 %, économe 38 %, défensive 31 % ; 2 nuls ; médiane 31 min. À ±24 points près
    sur 16 parties : la technologique en bataille reste à surveiller.
  - Le 2026-11-17, avec les plateformes de départ, la technologique ne cherchait pas plus que les
    autres contre un joueur passif : sa chance de recherche passe de 0,2 à 0,35. L'IA compte dans sa
    flotte les vaisseaux en réserve et en saut. Séries de personnalités pas encore refaites.
- Campagne, IA : offensives groupées (rassemblement puis attaque à 1,4 fois la défense, 1,1 après
  6 min d'attente), renforts vers une planète menacée, récupération des épaves, retour des flottes
  usées. Parties entre IA : toutes finies, médiane 14 min.
- L'IA galactique ne reste plus bloquée sur un vaisseau qu'elle ne peut plus construire.
- IA et équilibre (2026-11-19), d'après la liste « Ouvert » des systèmes revus. Mesures entre IA de difficulté normale,
  en Release (mêmes parties qu'en Debug, dix fois plus vite : les 36 escarmouches en 4 min). Le banc d'escarmouche
  prend `RAID=1` (le Colosse du raid, coché par défaut au salon, n'y était pas) et `SEEDS=N` ; celui des modes prend
  `RAID=1`, et `SEEDS` vaut aussi pour les duels du régicide ; celui des niveaux prend `PAIRING=Hard-Normal`.
  - Raid : avec le Colosse, les escarmouches entre IA s'enlisaient : 17 nuls sur 72 (graines 1 à 12, Kla'ed 31 %,
    Nairan 42 %, Nautolan 42 %), contre 2 sur 36 sans lui. Sur 36 parties, il mangeait 127 500 cr de vaisseaux et
    73 structures : mines rebâties sur le champ à sa portée (14 dans une partie), escortes envoyées tenir ce champ,
    flotte lancée sur ses chasseurs comme sur une menace. L'IA reconnaît maintenant le Colosse du raid (un Colosse
    errant sans station errante, dans un mode à raid : pas celui d'une planète errante de campagne) et tient hors de
    son coin (`Ai.BossReach`, 1 500) ses mines, avant-postes, escortes, éclaireurs et raids, et ne prend ses gardiens
    pour une menace que chez elle. Elle le chasse (`Ai.Hunt`) quand un groupe tiré de sa flotte au repos, les plus
    proches d'abord, vaut 0,8 fois ses gardiens, × l'audace de sa personnalité (`Edge`, celle de la campagne :
    agressive 0,85, défensive 1,25), et que ce qui reste chez elle vaut encore 70 % de l'armée ennemie vue ; la
    Facile ne le chasse jamais. La valeur compte la recherche, les traits et, vus, les dégâts (`Ai.Worth` : prix ×
    √(dégâts × endurance)) : sans recherche, une flotte au mélange de l'IA l'abat avec 40 000 cr et en garde de 40 à
    90 %, en perd tout avec 30 000 cinq fois sur six ; trois niveaux d'armes, coque et boucliers
    suffisent avec 30 000 (20 000 perdent tout). Le Difficile ne rappelle pas une chasse. Le seuil de 0,8 vient
    d'un essai à 0,65 : 30 bombardiers et 17 croiseurs, juste assez sur le papier, mouraient sans entamer la coque
    (les rayons du Colosse déchirent les grosses coques). Après : 13 nuls sur 72, Kla'ed 44 %, Nairan 38 %,
    Nautolan 42 %, médiane 41 min ; le Colosse ne mange plus que 46 500 cr de vaisseaux sur 36 parties, surtout des
    armées qui se battent entre elles dans son coin, et aucune structure. Il n'est jamais abattu entre IA : leurs
    armées (2 000 à 16 000 cr toute la partie) sont loin du compte ; la chasse sert contre un joueur, ou sur un
    Colosse affaibli. Sans Colosse, rien ne change (36 parties identiques). Tests : `RaidTests`.
  - Escarmouches longues : les 36 parties habituelles tombaient bien (2 nuls) ; sur 72 (graines 1 à 12), 12 nuls
    sans Colosse, 13 avec, après le raid. Dans ces nuls, aucune coque de station n'est touchée en 60 min (les
    boucliers absorbent tout) : chaque camp perd 50 000 à 77 000 cr de vaisseaux chez l'autre, dont la moitié
    tués par la station et les plateformes (14 000 à 37 000 cr en 30 min), et les plateformes entamées se
    réparent entre deux vagues. Les armées restent entre 1 000 et 15 000 cr, presque toujours en attaque :
    ni flotte oisive, ni épargne (sauf pour un héros). L'artillerie d'une vague s'arrête maintenant devant les
    défenses connues de la station visée, là où elle les voit encore (sa vue, 800, est plus courte que sa
    portée, 950) et hors de leur portée (plateforme 520), en position tenue, et les pilonne pendant que le reste
    entre ; plus de défense à pilonner, elle entre aussi (`Ai.Siege`). Le canon ionique (900) reste à la vague.
    L'IA prend deux artilleries par défense connue, douze au plus (une et six avant). Après : 8 nuls sur 72 avec
    Colosse, 7 sans (25 → 15 sur 144), Kla'ed 39 %, Nairan 50 %, Nautolan 46 % (40, 38, 47 avant), médiane 43
    à 44 min (41 à 43). Pas en assaut : l'assaillant y gagne à la première ruée, et en siège il ne prenait
    plus que 3 forteresses sur 36 au lieu de 9 (exempté : 10). Essais écartés : renforts du tout-pour-le-tout
    par groupes de 60 % de la vague au lieu de 30 % (26 nuls sur 72), les mêmes avec une vague attendue qui
    grossit encore après chaque envoi (22), renforts dès 15 % (17), le siège sans plus d'artillerie (8 et 13
    nuls : 21 sur 144, les canons trop peu nombreux mouraient avant d'avoir fini). Attaquer plus gros, c'est
    attaquer plus rarement, et les défenses se réparent entre-temps. Tests : `AiLevelsTests` (siège).
  - Difficile : chacun de ses trois comportements contestés, mesuré seul, en Difficile complet contre Difficile
    privé de lui (96 parties, escarmouche sans Colosse, code du raid). Tir concentré : 45 gagnées, 44 perdues,
    7 nuls ; en visant plutôt le vaisseau aux plus forts dégâts par point de coque et de bouclier : 30 contre 54.
    Raids sur les mines non gardées : 47 contre 35. Choix des capacités (réparer pour plusieurs, impulsion sur les
    grosses coques, salves gardées des petits, frappe orbitale et canon spinal où ils font le plus de mal, marque
    sur la cible désignée) : 38 contre 48 ; réduit au choix du point de frappe : 39 contre 40. Le tir concentré
    et le choix des capacités sont retirés (une IA difficile se sert de ses capacités comme les autres), les raids
    restent, avec les pièces visées bouclier tombé, le rappel des vagues, la flotte adaptée et la recherche ×1,75.
    À revenu égal (`AiLevelsBalanceTests`, 96 parties, après le siège) : Difficile bat Normale 81 fois avant
    (84 %, 8 nuls), 84 après (88 %, 2 nuls). Le salon décrit le Difficile sans le tir concentré.
  - Régicide : le banc des modes ne joue que 12 duels ; avec `SEEDS=18`, 108 duels (et 3 parties à trois). Les
    « Kla'ed 26 %, Nairan 45 % » de la liste ne se retrouvent pas sur ce banc : sur le code d'origine, Kla'ed 50 %,
    Nairan 31 %, Nautolan 69 %, aucun nul, médiane 35 min ; après le raid, le siège et le Difficile, 51, 39 et 60 %.
    La médiane passe la mort subite (25 min), qui ôtait aux vaisseaux amiraux tous leurs boucliers : celui des
    Nairan tient par eux (×2,2, ×1,4 de race, 4 620 sur 8 876 points), la Mère-nef nautolane par sa coque
    (6 160, qui se régénérait jusque-là). À la mort subite, un vaisseau amiral garde maintenant un quart de ses
    boucliers, que rien ne recharge plus (`Regicide.SuddenShields`) : Kla'ed 49 %, Nairan 47 %, Nautolan 54 %,
    aucun nul, médiane 38 min, 8 parties sur 108 à 50 min ou plus (3 avant). Essais écartés : boucliers gardés
    entiers (47, 49, 46 %, mais 6 nuls, 15 parties à 50 min ou plus), la moitié (49, 53, 46 %, 2 nuls, 14),
    Mère-nef à coque ×1,9 au lieu de 2,2 (56, 42, 53 %), dégâts kla'ed 1,15 → 1,2 (46, 46, 58 %). Ce dernier,
    « jamais appliqué » d'après la liste, l'est depuis le 2026-11-03 à 1,15 (1,1 dans la version web) ; le pas
    suivant, 1,2, a aussi été mesuré en escarmouche (72 parties, Colosse, après le siège) : Kla'ed 40 → 50 %,
    Nairan 48 → 44 %, Nautolan 46 → 40 %, 8 nuls comme avant. Non appliqué : rien pour le régicide, et zones,
    assaut et campagne restent à mesurer ; c'est la piste pour les Kla'ed, à 39 % en escarmouche sur 144 parties
    (déjà 40 % avant ces chantiers : les 50 % de la mesure à 36 parties tenaient aux graines 1 à 6).
- IA tactique (2026-11-20) : le combat de chaque vaisseau et du groupe au contact, et l'emploi des classes spéciales
  (`Combat.cs`, `Movement.cs`, `AbilitySystem.cs`), qui valent pour l'IA comme pour les vaisseaux du joueur laissés à
  eux-mêmes. Chaque comportement est mesuré seul, en Release, en face à face : 96 escarmouches entre deux IA normales
  de même race, donc à revenu égal, chacune à chaque départ (graines 101 à 1616, sans Colosse), l'une avec, l'autre
  sans. Un banc de batailles de flottes en miroir, sans station, triait les essais avant, en quelques secondes :
  16 000 cr au mélange de l'IA, avec ou sans quelques vaisseaux d'une classe ajoutés, trois races, huit graines ;
  48 batailles vague contre vague, 24 d'une vague contre une flotte qui l'attend, 24 l'inverse. L'un et l'autre, et
  l'interrupteur de mesure (dans l'état de la faction), sont retirés une fois mesuré.
  - Transporteur : il fermait jusqu'à la portée de sa DCA (310), comme chaque classe le fait de l'essentiel de ses
    canons, et prenait les coups au milieu de ses appareils. Il se tient maintenant à 550 de ce qu'il combat, ordre
    d'attaque du joueur compris, et ses appareils y vont seuls (`Movement.CarrierStandoff`) : 63 gagnées, 24 perdues,
    9 nuls (Kla'ed 20-9, Nairan 24-7, Nautolan 19-8). Au banc, avec deux transporteurs par flotte : 36 contre 12 vague
    contre vague, 18 contre 6 à l'attaque (2 contre 22 entre deux flottes sans), 23 contre 1 en défense. Escarmouches
    entre IA (72, avec Colosse, avant → après) : Kla'ed 40 → 42 %, Nairan 48 → 52 %, Nautolan 46 → 50 %, nuls 8 → 3,
    médiane 44 → 38 min. Zones et assaut inchangés (24 parties chacun ; défense 15, attaque 9) ; survie à peine (vague
    moyenne 15,7 → 15,8). Régicide, 108 duels : Kla'ed 49 → 50 %, Nairan 47 → 38 %, Nautolan 54 → 63 %, médiane
    38 → 37 min, aucun nul ; 29 duels changent de vainqueur, dans les deux sens (le régicide bascule au moindre
    changement) : à surveiller, non corrigé. Niveaux à revenu égal (24 parties par appariement) : Difficile bat
    Normale 75 → 79 %, Normale bat Facile 58 → 79 % (nuls 5 → 1), Difficile bat Facile 92 → 96 %. Bataille de mesure :
    9,32 → 9,48 Kio par pas (21 entités de plus, des appareils qui survivent avec leur porteur), temps comparables sur
    une machine chargée ; le retrait ne coûte qu'une comparaison. Tests : `TierTests`.
  - Ciblage, essais écartés (face à face, gagnées-perdues-nuls) : les soutiens à portée visés d'abord (×1,5),
    42-42-12 ; au banc, 29 contre 19 vague contre vague. Les appareils lancés sur leur propre cible quand leurs armes
    égratignent à peine celle de leur porteur (chasseurs contre un gros vaisseau, bombardiers contre de petits
    appareils), comme la DCA d'une tourelle le fait déjà : 50-39-7, puis 42-46-8 sur 96 autres graines, transporteur
    en retrait des deux côtés ; au banc pourtant 33 contre 15, et 44 contre 4 avec deux transporteurs par flotte. Un
    canon de coque dans le même cas sur l'ennemi le plus proche qui lui convient : 47-43-6. Ce qui tire sur un soutien
    ou une artillerie alliés visé d'abord (×1,3) : neutre au banc (23 contre 25), non joué. Comme le tir concentré du
    19 (45-44, et 30-54 sur le vaisseau aux plus forts dégâts par point de vie), ces priorités gagnent des batailles
    de flottes au banc sans gagner de parties. Le score de `Combat` concentre déjà le feu là où il compte : l'arme
    selon la taille de la cible, ×1,6 pour la presque morte, ×0,15 pour celle que les tirs en vol abattront déjà,
    +30 % par voisin sur la même cible (trois au plus), ×1,25 pour qui le vise. Une priorité de plus fait surtout
    tirer en trop sur une cible fragile (un soutien a 300 points) ou déjà condamnée.
  - Mouvement, essais écartés : la flotte engage au pas du plus lent au lieu de fermer chacun à sa vitesse ; au banc,
    l'attaque tombe de 9 contre 15 à 5 contre 19 (plus de temps sous le feu de qui attend), vague contre vague 24
    contre 24 ; non joué. Le soutien derrière son protégé, du côté opposé à l'ennemi, au lieu de le rejoindre au
    front : 44-49-3 ; au banc 30 contre 18 vague contre vague mais 5 contre 19 à l'attaque, 23 contre 25 avec trois
    soutiens par flotte. Le brouilleur tenu à 550 comme le transporteur : 18 contre 30 au banc vague contre vague (son
    canon ionique compte). Le repli de groupe d'une vague qui perd est déjà celui du Difficile (`Ai.CallBackLosing`,
    la stratégie) ; pour les vaisseaux du joueur, il défierait ses ordres : pas d'essai.
  - Capacités, essais écartés : la Provocation du Rempart quand au moins deux ennemis à portée tirent sur un autre
    allié que lui, et s'il garde 40 % de sa coque et de ses boucliers (au lieu de trois ennemis quels qu'ils soient) :
    45-46-5 ; au banc, deux Remparts par flotte, 32 contre 16 vague contre vague. Les catapultes du transporteur
    seulement quand ses hangars ont de la place (pleins, elles ne lancent rien et se rechargent 40 s) : 48-43-5 ; au
    banc 38 contre 10. Le brouillage où les ennemis valent le plus (au lieu d'où ils sont le plus nombreux) : neutre
    au banc (27 contre 21, 5 contre 19 à l'attaque, 19 contre 5 en défense, comme sans). Le camouflage du croiseur
    furtif seulement à portée de tir, pour que ses 8 s de dégâts doublés portent : au banc, trois croiseurs par
    flotte, 18 contre 30 vague contre vague, 11 contre 13 à l'attaque (3 contre 21 sans), 17 contre 7 en défense (21
    contre 3 sans) ; le croiseur voilé qui ne se découvre pas pour de petits appareils : 24 contre 24. Bordée, salve
    et tir de barrage quand l'essentiel des armes porte, et non la plus longue : 24 contre 24. Le rayon spinal du
    Titan jamais sur un petit appareil (qui l'esquive, et ne vaut pas 900 dégâts) : au banc, un Titan par flotte, 28
    contre 20, 10 contre 14 à l'attaque (7 contre 17 sans), 20 contre 4 en défense (17 contre 7 sans) ; en face à
    face, les 96 parties restent identiques (45-45-6) : leurs Titans n'y tirent jamais sur un petit appareil. Les
    capacités du Léviathan (dôme, frappe orbitale, impulsion, catapultes) n'ont pas été reprises : un au plus, en
    station 4, et le choix du point de frappe était déjà sans gain le 19.
- IA de bataille, stratégie (2026-11-20) : vagues, composition et objectifs (`Ai.cs`), la tactique de chaque vaisseau
  restant à l'entrée précédente. Chaque comportement est mesuré seul, en face à face : une IA avec contre la même sans,
  de même difficulté (Normale), donc à revenu égal, chaque paire de races sur 5 graines, chaque départ tour à tour
  (90 parties, escarmouche sans Colosse, en Release) ; un résultat prometteur est rejoué sur 5 autres graines, et ce
  qui ne vaut que pour une race sur 10 autres encore. Le banc demande un interrupteur dans l'état de l'IA : il n'est
  pas gardé. La plupart des essais ont été faits avant le transporteur en retrait ; ce qui est gardé a été remesuré
  après. Référence après le transporteur en retrait : Kla'ed 42 %, Nairan 52 %, Nautolan 50 %, 3 nuls sur 72,
  médiane 38 min (escarmouche avec Colosse, graines 1 à 12).
  - Constat : entre IA, les armées restent entre 2 000 et 12 000 cr toute l'heure ; les vagues meurent sur les
    défenses (une vague de 2 000 cr échoue contre deux plateformes et la station sans flotte), aucune coque de
    station n'est touchée dans les parties nulles. Passé 25 min, l'IA qui a pris le niveau 3 garde 3 000 à 7 500 cr
    que son seul chantier ne dépense pas assez vite (33 à 60 cr/s selon la classe, pour 48 à 55 de revenu). Titans
    et Léviathans ne sont presque jamais construits entre IA : 0 et 0 sur 72 parties, 1 Titan après le transporteur.
  - Cibles tendres, jeu des Nairan : une vague nairane envoyée sur la station ennemie (vague, renforts du
    tout-pour-le-tout, contre-attaque) passe d'abord par la mine, l'avant-poste, le dock ou le laboratoire ennemi
    qu'elle connaît, plus près de sa station que la station ennemie ne l'est, et qu'aucun canon ennemi ne garde
    (station à 800, plateforme à sa portée + 100 ; une flotte vue n'y compte pas) : la flotte ennemie doit sortir le
    défendre loin de ses canons, ou perdre le revenu. Chaque IA en a un ou deux (ses deux premières mines sont
    derrière sa station, à 430). Une vague qui n'a plus rien à faire là va à la cible suivante, ou à la station si
    elle vaut une vague ; une poignée attend la suivante. Normale et Difficile seulement, règles standard seulement.
    Pour toutes les races, avant le transporteur en retrait : 95 gagnées, 63 perdues, 22 nuls sur 180 ; après : 89,
    86 et 5, mais Nairan 38 contre 20, Kla'ed 23 contre 36, Nautolan 28 contre 30, dans les deux moitiés. Les
    boucliers nairans reviennent entre le combat pour la cible et le suivant ; les coques kla'ed, sans régénération,
    arrivent entamées à la station. Nairan seuls, graines 11 à 20 : 35, 20 et 5 (73, 40 et 7 sur 120). Escarmouche
    avec Colosse (72 parties) : Kla'ed 38 %, Nairan 60 %, Nautolan 44 %, 4 nuls, médiane 36 min : l'écart des races
    se creuse (10 points → 22), contre le souhait de relever les Kla'ed ; à trancher (le changement tient dans
    `Ai.ChoosesTargets`). Niveaux à revenu égal (48 parties par appariement) : Difficile bat Normale 42 fois (88 %,
    aucun nul), 42 aussi sans ; Normale bat Facile 40 fois (83 %, 4 nuls), 38 (79 %, 2 nuls) sans. Les 97 %
    des systèmes revus ne tenaient plus avant ce chantier : 30 sur 48 (63 %) sur le code du 2026-11-19, avant le
    transporteur en retrait. Pour toutes les races, le régicide
    bougeait de 5 à 7 points (Kla'ed 46 %, Nairan 42 %, Nautolan 61 % sur 108 duels) : d'où les seules règles
    standard ; zones (finies aux points vers 11 min), assaut, régicide et survie ne changent pas.
    Personnalités (40 parties, même race des deux côtés) : équilibrée 19 %, agressive 19 %, défensive 19 %, économe
    63 %, technologique 94 %, 6 nuls ; avant 13, 25, 19, 69 et 94 %, 5 nuls : l'écart des personnalités, bien plus
    grand que le 2026-11-03 (de 25 à 75 %), est antérieur à ce chantier.
    Tests : `AiLevelsTests` (cibles tendres des Nairan ; la Facile et les autres races vont droit à la station).
  - Armées et assauts, essais écartés (gagnées, perdues, nuls sur 90, avant le transporteur en retrait sauf
    mention) : le reste de la vague tient près de son artillerie, en défensive, jusqu'à la chute des défenses
    qu'elle pilonne (2 min au plus) : 32, 44, 14 ; rassemblement à 1 800 de la station visée, hors de portée de ses
    défenses, les renforts rejoignant le gros, toute la vague partant ensemble 30 s après les premiers arrivés : 42,
    30, 18, puis 44, 42, 4 après ; armée ennemie comptée par les vaisseaux vus, moins ceux vus disparaître, au lieu
    d'un souvenir qui s'efface : 44, 42, 4 ; contre-attaque après un assaut repoussé pour toutes les personnalités :
    42, 42, 6 ; artillerie au compte (deux par défense connue, douze au plus, au lieu d'un poids sur chaque commande :
    elle fait un quart des commandes et 35 à 40 % des dépenses) : 42, 40, 8 ; coques selon le débit du chantier dès
    3 000 cr libres (crédits par seconde de construction) : 48, 32, 10 puis 41, 42, 7, et pour les seuls Nairan, qui
    y gagnaient, 28, 21, 11 sur 60 autres parties. Après le transporteur en retrait : rien d'épargné pour un niveau
    de station dans les 8 min avant le tout-pour-le-tout (il viendrait trop tard pour payer ; une partie perdue par
    les Kla'ed, qui gardaient 10 000 cr pour le niveau 3 à 24 min, quand la flotte nairane triplait la leur) : 48, 37,
    5, puis 46, 42, 2 et 49, 39, 2 (143, 118 et 9 sur 270, chaque race un peu devant) : constant mais petit. Pas
    mesurés : vague plafonnée selon le revenu, rien d'épargné pour un gros achat passé le tout-pour-le-tout (le
    chantier, pas l'épargne, retient les crédits), l'IA qui répond à l'artillerie qui pilonne ses défenses hors de
    son rayon de garde.
  - Jeu des races, essais écartés : composition selon le trait (Kla'ed deux fois plus de soutiens et moitié moins
    de Remparts ; Nairan moitié moins de chasseurs et bombardiers, coques les plus blindées × 1,3 ; Nautolan grosses
    coques × 1,3, moitié moins de soutiens) : 44, 40, 6 (Kla'ed 14-12, Nairan 12-17, Nautolan 18-11) ; recherche de
    la force de la race un niveau devant (armes, boucliers, coque) et une plateforme de plus par niveau pour les
    Nairan : 40, 42, 8 ; vagues kla'ed aux quatre cinquièmes de la valeur attendue : 22, 29, 9 sur 60. Les Kla'ed
    perdent plus de vaisseaux chez eux que les autres (687 000 cr sur 48 parties, Nairan 548 000, Nautolan 655 000) :
    leur faiblesse est en défense, et aller droit à la station reste leur meilleur jeu.
  - Classes spéciales, essais écartés : les croiseurs furtifs au repos partent, en passive (vus de près
    seulement), sur la mine, l'avant-poste, le dock ou le laboratoire ennemi non gardé le plus proche, ne tirent que
    sur lui et rentrent si une flotte les trouve : 42, 42, 6 (2 à 3 croiseurs par partie). Titan et Léviathan, presque
    jamais construits entre IA, n'ont pas de rôle mesurable ; un Titan prêt vaut à lui seul une vague, et la
    formation le met déjà en tête ; le transporteur se tient en retrait depuis l'entrée précédente.
- IA de campagne stratège (2026-11-20, à la demande de l'utilisateur) : la carte galactique seulement (où vont les flottes,
  quoi défendre, quoi construire où), chaque comportement mesuré en face à face, IA avec contre IA sans, à revenu égal, en
  Release. Banc `StrategyBalanceTests` (`STRATEGY=1` ; `NEW` et `OLD` : ce que chaque camp laisse de côté, par un
  interrupteur de mesure `GalaxyAIState.Without`) : il est dans l'historique, au commit « IA de campagne : un achat hors de
  portée de deux minutes de revenu ne bloque plus les suivants », et sorti du dépôt avec l'interrupteur une fois mesuré.
  Campagnes aux règles d'une partie neuve (indépendants, capitales fortifiées, paix de départ de 10 min, plafond Normal),
  même race, même personnalité, niveau Normal des deux côtés, chacun à chaque place ; quatre graines qui tirent chacune une
  personnalité (Kla'ed agressive, Nairan défensive, Nautolan économe, Nairan technologique), en galaxie moyenne, grande et
  immense : 24 parties par série. La plupart des cartes donnent la victoire à une place quelle que soit l'IA (entre deux IA
  d'avant, la même partie de chaque place) : seules les cartes gagnées des deux places départagent vraiment.
  - Épargne (gardée) : dans une galaxie moyenne (graine 1, technologique des deux côtés), l'IA d'avant n'avait ni
    laboratoire ni recherche après 40 min, deux stations sur neuf planètes, et 10 000 à 12 000 crédits qui dormaient. Elle
    épargnait pour le niveau 4 de sa capitale (18 000) pendant ses tours d'infrastructure, dépensait ce qu'elle avait mis
    de côté pendant ses tours de vaisseaux, et ne l'atteignait jamais ; ce vœu bloquait tout ce qui venait après lui
    (laboratoire, recherche, stations, plateformes). Un achat que deux minutes de revenu ne paient pas est maintenant passé
    au lieu d'être attendu (`SaveHorizon`), sauf par la Facile, inchangée ; un vaisseau hors de portée laisse la place à une
    autre classe. Même partie : laboratoire dès 5 min, recherche continue, trois à sept stations, fin en 44 min au lieu de
    76. Face à face : 17 gagnées, 7 perdues (moyenne 6-2, grande 5-3, immense 6-2), cinq cartes gagnées des deux places
    contre aucune ; agressive 4 sur 6, défensive 4, économe 5, technologique 4. Variante plus étroite, la montée de la
    capitale seulement placée après la station de rassemblement, le laboratoire et la recherche : 16 gagnées, 6 perdues,
    2 nuls (cartes 4 à 0), le même allongement en immense ; la règle générale reste.
  - Découpage (gardé, pour la durée) : en grande galaxie (graine 31), le gagnant promenait après 30 min une seule pile de
    1 300 points, quatre fois le plafond, qui prenait une planète à la fois pendant que de petites flottes reprenaient
    derrière elle les planètes à station restées vides : 55 min pour conclure une partie jouée. Une flotte bien au-delà du
    plafond se partage maintenant (sauf chez la Facile) : chaque frappe prend une fois et demie ce qui tient sous le plafond,
    ou ce que sa cible demande (`SplitShare`, `CapShare`), et le reste frappe la cible voisine suivante, ou reste ; sous le
    plafond, rien ne change. Seul contre l'IA d'avant : 11 gagnées, 12 perdues, un nul. Il sert avec l'épargne, qui allonge
    les campagnes immenses : deux IA mieux développées s'y tenaient tête des heures (une pile de 745 000 contre 162 000,
    31 planètes contre 24, sans conclure en 180 min) ; avec le découpage, un nul au lieu de trois sur les quatre cartes.
  - Durées (une partie par carte, les deux camps pareils) : IA d'avant, moyenne 23 à 76 min (médiane 38), grande 45 à 79
    (57), immense 51 à 57 et un nul à 180 min (graine 5) ; épargne seule, moyenne 15 à 60 (44), grande 24 à 92 (59),
    immense 108 et trois nuls ; épargne et découpage en immense, 83 à 124 min et un nul (graine 10).
    Après le rebasage sur l'IA de bataille du jour (transporteur en retrait, vagues nairanes) : IA d'avant, moyenne 18 à
    78 min (médiane 28), grande 42 à 88 (72), immense 52 à 178 (65), aucun nul ; IA d'aujourd'hui (épargne et découpage),
    moyenne 15 à 62 (47), grande 32 à 83 (55), immense 68 à 137 (97) et un nul à 180 min (graine 10).
  - Contrôle après le rebasage, épargne et découpage contre l'IA d'avant : 16 gagnées, 8 perdues, aucun nul (moyenne 5-3,
    grande 5-3, immense 6-2), quatre cartes gagnées des deux places contre aucune ; agressive 3 sur 6, défensive 4,
    économe 5, technologique 4.
  - Personnalités en campagne (`PERSONALITIES=1`, petite galaxie sans les règles d'une partie neuve, épargne seule) :
    équilibrée 63 → 56 %, agressive 56 → 44, défensive 38 → 31, économe 31 → 44, technologique 63 → 63 ; le même écart de
    32 points ; médiane 42 → 34 min, mais deux nuls à 60 min (agressive contre économe, graine 10) au lieu d'aucun. Races
    (`CAMPAIGN=1`, 36 campagnes, épargne seule) : 33 finies sur 36 avant comme après, médiane 17 → 16 min, Kla'ed 15 → 16,
    Nairan 14 → 13, Nautolan 4 → 4.
  - Niveaux : la Facile ne reçoit ni l'épargne ni le découpage, ses décisions sont celles d'avant ; la Normale bat l'IA
    d'avant 17 à 7, l'écart avec la Facile grandit donc. La Difficile reçoit les deux ; Difficile contre Normale n'est pas
    remesuré (`DifficultyBalanceTests`).
  - Coût d'un pas (`STRATEGY_COST=1`, première heure, parties différentes, machine chargée) : la part de l'IA ne monte pas,
    0,21 → 0,18 ms en grande galaxie à deux, 0,80 → 0,36 en immense à trois, 0,23 → 0,18 en immense à six ; 11 → 8,5 Kio,
    54 → 38 et 28 → 24,5 par pas.
  - Écartés, chacun seul contre l'IA d'avant (24 parties) : la réserve mobile (une part de la flotte la plus proche,
    au-delà de deux voies, vers une planète qu'aucune flotte voisine ne sauve, contre les raids derrière le front) 12 à 12 ;
    viser juste (compter dans une frappe les flottes ennemies en route vers la cible : en galaxie moyenne, graine 1,
    25 550 lancés sur une capitale quand 123 600 y rentraient) 12 à 12 ; les goulets (armer d'abord les planètes que
    l'ennemi doit traverser pour en atteindre d'autres, jusqu'à trois voies du front) 12 à 12 ; les fronts (une flotte qui
    tient sa planète contre les flottes rivales voisines y reste au lieu de rejoindre le rassemblement, et la Normale vise
    elle aussi un rival occupé ailleurs) 11 à 13 ; découpage, réserve, goulets et fronts ensemble, 10 à 14. L'expansion
    groupée (sans rival à portée, les flottes se rassemblent pour prendre ensemble une planète indépendante voisine : en
    grande galaxie, graine 31, une IA restait à 10 planètes toute la paix de départ avec 17 000 de flotte et 11 800 crédits)
    : 13 à 11 (grande 7-1, immense 2-6, où les rivaux restent longtemps hors de portée) ; limitée à la paix de départ,
    15 à 9 (cartes 4 à 1) ; mais par-dessus l'épargne, contre l'épargne seule, 13 à 9 et deux nuls (cartes 2 à 1) : pas
    assez net. À trois camps (grande et immense, 24 parties, les quatre premiers comportements) : 15 victoires partagées par
    alliance, 2 pour la nouvelle seule, 6 pour les anciennes, un nul : les alliances entre IA décident, une série à trois ne
    départage rien.
  - Ouvert : les campagnes immenses entre IA de même force durent plus qu'avant ; une IA agressive restait sans laboratoire
    toute une campagne immense, même avec l'épargne (stations et vaisseaux passent avant lui) ; personnalités, races et coût
    mesurés avec l'épargne seule, avant le découpage.
- Personnalités, double-tirage de recherche retiré (2026-11-24, à la demande de l'utilisateur) : la technologique avait,
  en plus du tirage de recherche partagé (`Ai.cs`, chemin normal), un tirage prioritaire réservé à elle, en tête des
  objectifs, qui faisait sauter la recherche devant plateformes, améliorations et avant-postes et composait sur toute la
  bataille — le commentaire l'avouait déjà (« toujours trop »). Retiré : elle recherche par le seul chemin partagé, encore
  plus que les autres par son `ResearchOdds` 0,35 (le plus haut), sans préempter ses autres achats.
  - Référence, duels de bataille (40 parties, même race, revenu égal, Normale) : équilibrée 19, agressive 19, défensive 19,
    économe 63, technologique 94 %, 6 nuls, médiane 37 min. Après : 19, 19, 31, 75, 56 %, 8 nuls, médiane 36 — la
    technologique tombe de 94 à 56, l'écart de 75 à 56 points. L'économe devient la tête (75 %) : les deux jeux d'économie
    battent toujours les trois qui ne montent pas en puissance.
  - Campagne (40 parties) : identique à la référence (56, 50, 31, 50, 63 %, 0 nul) — le double-tirage ne touche que l'IA
    de bataille, pas les campagnes entre IA. `PersonalityTests` vert (la technologique reste la plus chercheuse).
  - Essai écarté avant celui-ci (mesuré, sans effet) : technologique `LabOdds` 0,6 → 0,35 — le labo sort au même tick (le
    premier tir de dé passe sous les deux seuils), partie octet pour octet identique. `LabOdds` ne retarde le labo que de
    quelques ticks ; ce n'est pas le levier.
  - Ouvert : l'économe (75 %) est le prochain levier si l'on veut resserrer encore ; son avantage (mines, avant-postes,
    épargne → revenu) est légitime, pas un double-tirage, donc plus délicat à corriger sans lui retirer son identité.
  - Remplacé le même jour par l'entrée suivante : le tirage en tête est rendu à la technologique et donné aux autres
    personnalités, ce qui resserre davantage (écart de 38 points au lieu de 59 sur un tournoi de 120 parties).
- IA de bataille, quatre points (2026-11-24, à la demande de l'utilisateur) : jeu des Kla'ed, personnalités, Titans et
  Léviathans, régicide. Chaque comportement est mesuré seul, en Release, en face à face : une IA avec contre la même sans,
  Normale des deux côtés (revenu égal), chaque paire ordonnée de races sur 5 graines, chaque camp à chaque départ
  (90 parties, escarmouche sans Colosse) ; ce qui ne vaut que pour une race, 60 parties sur 10 graines. Les personnalités,
  par un tournoi plus large que `PersonalityBalanceTests` : chaque paire, chaque race, chaque départ, 60 parties par
  graine, deux graines. Le banc et l'interrupteur de mesure (dans l'état de l'IA) ne sont pas gardés.
  - Personnalités (gardé) : la technologique gagnait parce qu'elle recherchait deux fois plus que les autres (14,7 niveaux
    par demi-heure contre 7 à 9, tournoi de 60 parties) et que les autres attaquaient ses défenses à perte. Trace d'une
    partie équilibrée contre technologique (Kla'ed, graine 101) : à 8 min, une vague équilibrée de 3 950 cr meurt sur la
    station et ses plateformes (2 800 perdus en face) ; l'équilibrée, dépassée, cesse d'épargner, perd une mine (revenu 24
    contre 37) et reste au niveau 2 ; la technologique, qui attend une vague de 5 850 et recherche, épargne, passe au
    niveau 3 à 24 min, prend sa 4e mine (revenu 48 à 55) et l'emporte à 36 min avec 2-2-2 en armes, blindage et boucliers
    contre 1-1-1 ; 46 000 cr perdus contre 26 000. Rechercher autant ne suffisait pas : avec le tirage de recherche en
    tête des objectifs pour toutes (12 à 15 niveaux par demi-heure chacune), la technologique battait encore l'équilibrée
    5 fois sur 6. C'est que la recherche allait au moins avancé des dix domaines, dans l'ordre : une IA qui recherchait
    peu restait au premier niveau d'armes pendant que propulsion, hangars et énergie prenaient leur tour. Maintenant, en
    Normale et Difficile (`Ai.PickTech`, `Ai.ChooseGoal`) : armes, blindage, boucliers et mines d'abord, aussi haut que la
    station le permet (la défensive y joint ses défenses), le reste ensuite ; et le tirage de recherche en tête des
    objectifs, réservé jusque-là à la technologique, pour toutes les personnalités, chacune à ses chances (la technologique
    cherche toujours le plus). La Facile est inchangée. Tournoi de 120 parties (graines 1 et 2 ; équilibrée, agressive,
    défensive, économe, technologique) : sans le tirage en tête de la technologique (078a595, ci-dessus) 44, 12, 33, 71,
    65 %, 12 nuls, écart de 59 points ; après 31, 42, 33, 69, 62 %, 6 nuls, écart de 38 points. Sur la graine 1 seule,
    le code d'avant 078a595 : 38, 17, 29, 67, 75 %, 6 nuls ; l'ordre seul : 33, 33, 42, 58, 79 % ; le tirage en tête
    seul : 38, 21, 42, 71, 75 %. Face à face, l'équilibrée nouvelle contre l'ancienne : 67 gagnées, 18 perdues, 5 nuls
    sur 90 (Kla'ed 18-9, Nairan 25-4, Nautolan 24-5) : l'IA réglée à la main n'est plus si facile. Tests :
    `AiLevelsTests` (ordre de la recherche ; la comparaison des niveaux en recherche passe de 8 à 12 min : à 8, la
    Normale, qui recherche tôt elle aussi, avait 17 niveaux sur six parties et la Difficile 16 ; à 12, 22 et 24).
  - Personnalités, essais écartés (ordre de recherche gardé ; dans l'ordre : équilibrée, agressive, défensive, économe,
    technologique) : l'avantage qui lance une vague compte aussi les défenses connues autour de la station visée (la vague
    de 8 min de la trace) : 33, 25, 33, 67, 83 % sur 60 parties ; vague de l'équilibrée × 1,3 : 38, 25, 33, 63, 88 % ;
    économe épargnant 60 % de son revenu au lieu de 80 % et défensive moins portée sur ses plateformes (0,4 et 0,2 au lieu
    de 0,6 et 0,4), sur 120 parties : 42, 27, 35, 83, 56 % (l'économe, qui épargne moins, arme plus tôt et gagne
    davantage). Équilibrée contre technologique (24 parties), l'équilibrée prenant un trait de la technologique :
    tout-pour-le-tout à 35 min, 1 contre 23 ; grosses coques (× 1,3, petites × 0,85), 4 contre 20. L'économe reste en
    tête (69 %) : son avantage est son revenu, qui fait son identité.
  - Titans et Léviathans (gardé) : tirés au hasard parmi les autres classes (poids 1 sur une vingtaine) quand aucun gros
    achat n'était en cours, puis épargnés à la moitié du revenu, ils n'étaient presque jamais finis (0 ou 1 sur 72
    parties) : au niveau 3, la place du gros achat est le plus souvent prise par l'amiral (8 000 cr, les crédits libres
    plafonnent alors vers 8 000), et l'épargne se dépense dès que l'IA se trouve dépassée. Une IA normale ou difficile,
    sa station assez haute, une flotte de 8 vaisseaux autour et aucun vaisseau de cette classe en service, en fait
    maintenant son gros achat à la place d'un héros attendu, et y met ce qu'elle a de libre (`Ai.Capital`) : un
    Léviathan au niveau 4, sinon un Titan. La Facile ne change pas. Face à face (90 parties) : 39 gagnées, 45 perdues,
    6 nuls, pas nettement pire ; 7 Titans, tous dans des parties de 36 à 60 min, dont le camp en gagne 5, en
    perd 1 et fait 1 nul ; le reste de l'écart vient d'épargnes commencées et non finies. Escarmouche avec Colosse
    (72 parties, les deux camps) : 24 Titans au lieu de 0. Écartés : la même règle seulement une fois la moitié du prix
    là et sans héros attendu (1 Titan sur 90 parties, 44 contre 44) ; seulement passé le tout-pour-le-tout de la
    personnalité (38 contre 46, 6 nuls, 6 Titans). Tests : `AiLevelsTests` (le Titan avant le héros, puis construit ; la
    Facile garde son héros ; le test du héros épargné donne un Titan à l'IA avant sa seconde partie).
  - Kla'ed : les 38 % de la référence tenaient aux graines 1 à 12. Sur les graines 13 à 24, le code d'avant donne
    Kla'ed 54 %, Nairan 56 %, Nautolan 40 % ; sur les 144 parties, 46, 58 et 42 % : l'écart des races est celui des
    Nairan et de leurs cibles tendres, pas une faiblesse des Kla'ed. Ils perdent bien un tiers de plus chez eux (230 000 cr
    à moins de 1 500 de leur station sur 16 parties, Nairan 168 000, Nautolan 178 000), mais rien de leur défense ne
    gagne, Kla'ed seuls avec contre sans (60 parties) : un dock de réparation dès trois vaisseaux, au point de ralliement
    où la flotte attend, 29-29-2 ; repli à 250 de la station d'une flotte plus faible que ce qui la menace hors de la
    couverture de ses canons, 27-28-5 ; une plateforme au pied de chaque mine et avant-poste que nul canon ne garde, contre
    les cibles tendres nairanes, 31-27-2 (contre les Nairan 8-12). Les dégâts kla'ed × 1,2, repli prévu, ne sont pas
    appliqués : sur 144 parties les Kla'ed ne sont pas les plus faibles. Avec les deux changements gardés, sur les mêmes
    144 parties : Kla'ed 47 %, Nairan 56 %, Nautolan 44 %.
  - Régicide : remesuré sur 108 autres duels (graines 19 à 36, sur le banc de face à face, qui rejoue à l'identique les
    escarmouches de `BalanceTests`) : Kla'ed 50 %, Nairan 40 %, Nautolan 58 %, 1 nul ; l'écart tient (graines 1 à 18 :
    50, 38, 63 %). Ce qui frappe les vaisseaux amiraux (48 duels) : l'amirale nairane reçoit 38 % de ses dégâts des
    appareils lancés (28 % des seuls bombardiers), l'amiral kla'ed 28 %, la Mère-nef 32 % ; les appareils, que le
    transporteur en retrait garde en vie, usent en continu les boucliers dont l'amirale vit, pendant que la Mère-nef
    régénère 1 % de sa coque par seconde jusqu'à la mort subite. Les as (éclaireurs héros) font l'autre grosse part. Écartés : l'escorte du vaisseau amiral
    prise d'abord parmi les frégates et les corvettes (Kla'ed 43 %, Nairan 44 %, Nautolan 63 %) ; la chasse aux vaisseaux
    amiraux à la mort subite plutôt qu'à 20 min, quand plus rien ne répare (51, 42, 57 %). Les deux changements gardés le
    resserrent, sans rien de propre au régicide : graines 1 à 18, Kla'ed 46 %, Nairan 54 %, Nautolan 47 %, 2 nuls, médiane
    37 min ; graines 19 à 36, 47, 40, 63 % ; sur les 216 duels, 47, 47, 55 % au lieu de 50, 39, 60 %. Le régicide bascule
    toujours au moindre changement : ce resserrement vient des graines 1 à 18.
  - Contrôles, code final contre code d'avant (`dev` à a88e29b) : escarmouche avec Colosse (72 parties) Kla'ed 38 → 50 %,
    Nairan 60 → 58 %, Nautolan 44 → 40 %, nuls 4 → 1, médiane 36 → 38 min. Niveaux à revenu égal (48 parties par
    appariement) : la Normale bat la Facile 40 fois (83 %, 4 nuls), comme avant ; la Difficile bat la Normale 36 fois
    (75 %, aucun nul) au lieu de 42 (88 %) : la Normale recherche tôt elle aussi, l'avance de la Difficile en recherche
    (× 1,75) ne paraît plus qu'après 12 min ; la Difficile bat la Facile 48 fois sur 48. `PersonalityBalanceTests`
    (40 parties) : équilibrée 25 %, agressive 44 %, défensive 25 %, économe 75 %, technologique 69 %, 2 nuls, médiane
    42 min (078a595 : 19, 19, 31, 75, 56 %, 8 nuls, médiane 36 ; avant lui : 19, 19, 19, 63, 94 %). Zones (24 parties) :
    Kla'ed 7 → 6, Nairan 9 → 10, Nautolan 8 → 8 sur 16, toutes aux points (3 par destruction avant), médiane 11 → 12 min.
    Assaut (72 parties) : la défense tient 45 → 49 fois ; sur les 24 habituelles 15 → 19, que ni l'assaillant (20) ni
    tout l'assaut (18) privés de la recherche en tête ne ramènent : écart non corrigé, dans le bruit sur 72. Survie :
    vague moyenne 15,8 → 15,9. Coût d'un pas (trois escarmouches de 40 min, un fil, parties différentes, machine chargée) :
    0,20 → 0,19 ms et 0,39 → 0,37 Kio par pas. La campagne n'est pas touchée : ses batailles ont leur propre IA
    (`Battle.UpdateBattleAI`).
  - Ouvert : l'économe (69 à 75 %) et l'équilibrée et la défensive (25 à 33 %) restent hors de la fourchette de 35 à
    65 % ; la Difficile ne bat plus la Normale que trois fois sur quatre ; les Nautolan (40 à 44 %) sont la race la plus
    faible.
- IA de campagne, temps morts (2026-11-24, à la demande de l'utilisateur) : supprimer les temps morts et les parties nulles
  des campagnes entre IA, pas les raccourcir. Banc `StrategyBalanceTests` repris de l'historique, avec un journal minute
  par minute de chaque partie (planètes, stations, recherche, crédits, flottes et où est la plus grosse, cible et
  rassemblement, part du temps en regroupement, prises, batailles, trêves, départs des grosses flottes et ce qu'elles
  vont faire) ; banc et interrupteur `GalaxyAIState.Without` dans l'historique (commit « IA de campagne : le laboratoire
  et la recherche avant le niveau suivant de la capitale »), retirés ensuite. Règles d'avant : partie neuve, même race et
  personnalité, Normale des deux côtés, chacune à chaque place, 24 parties par face-à-face ; durées sur une partie par
  carte, la même IA des deux côtés. Référence reproduite à l'identique : moyenne 15 à 62 min (médiane 47), grande 32 à
  83 (55), immense 68 à 137 (97) et un nul à 180 min (graine 10).
  - Temps morts trouvés dans les douze journaux de référence :
    - Trêves entre deux IA seules : six parties sur douze passaient 9 à 19 min en trêve, toutes les personnalités qui
      cherchent la paix (moyenne, graine 10 : de 11 à 20 et de 30 à 40 min, sur 62). La défensive (`Peace` 1,6) propose
      sous 1,12 fois la force de l'autre, qui accepte sous 1,6 fois : deux défensives voisines signaient dès la fin de la
      paix de départ, puis dès la fin du repos entre deux trêves. La lassitude avait déjà sa garde « jamais à deux », pas
      la force.
    - Aller-retour de la grosse flotte : `Defend` envoyait à une planète menacée à deux voies la flotte voisine entière,
      que le rassemblement rappelait dès la menace levée. Grande, graine 10 : 374 départs de grosses flottes (30 % de la
      force du camp, 20 000 au moins), 201 vers une planète à soi, 142 vers le rassemblement, 31 vers l'ennemi ; de 56
      à 59 min, le gagnant (76 000 à 105 000, contre un camp de 1 à 8 planètes) fait 22 ↔ 5 quatre à cinq fois par minute.
    - Rassemblement hors d'atteinte : la Normale garde son offensive tant que le rassemblement reste à elle et la cible
      à l'ennemi, même quand aucune flotte n'y va par ses planètes. Immense, graine 10 : cible 46 depuis 58 de 36 à
      64 min, la flotte de 280 000 jamais à 58 ; la partie finit nulle.
    - Reprises : une planète prise est reprise par son ancien maître en moins de 5 min pour près de la moitié des prises
      (immense, graine 10 : 133 sur 265 ; graine 5 : 77 sur 124 ; grande, graine 10 : 33 sur 59) ; la capture rase la
      station, rien n'est gagné.
    - Économie bloquée : la montée de la capitale (9 000 puis 18 000) ouvrait les tours d'infrastructure ; vingt
      secondes de revenu ne la payaient pas et les tours de vaisseaux dépensaient le reste. L'agressive (deux tours de
      vaisseaux sur trois) : laboratoire à 30 min (immense, graine 15) et 37 min (grande), 2 niveaux de recherche à
      30 min contre 14 à 33 pour les autres. Grande, graine 15 : à 10 min, un camp à 15 planètes et 2,5 fois le revenu de
      l'autre n'a qu'une station et 12 400 crédits dormants ; il met 39 min à conclure.
    - Économie qui dort : un seul achat par réflexion (2 s). En fin de partie immense, le gagnant achète à chaque
      réflexion et ses crédits montent encore : 126 000 à 42 min, 730 000 au plus (économe, graine 5), 461 000
      (technologique), 218 000 (agressive).
    - Pas un temps mort : le regroupement de 90 s entre deux frappes (90 à 100 % du temps chez un gagnant), choix de la
      campagne qui dure ; laissé.
  - Gardés, chacun seul contre l'IA d'avant :
    - Pas de trêve entre deux IA qui laisserait l'une sans guerre (`GalaxyAi.LastWar`, réponse et offre) ; avec un
      joueur, rien ne change. 12 à 12 par construction (pas de trêve dans une partie mixte, la même partie des deux
      places) ; ces parties sans trêve : médianes 27, 47 et 101 min, aucun nul (immense, graine 10 : 103 min).
    - Rassemblement choisi, et gardé, parmi les planètes que la plus forte flotte atteint par des planètes amies, d'où
      elle est ou va (`GalaxyAi.Reach`) ; ailleurs seulement si aucune ne touche un rival. 12 à 12, cartes 1 à 1, aucun
      nul ; des deux côtés en immense, graine 10 : 121 min au lieu du nul, reprises 73 sur 135.
    - Renfort défensif et secours : la moitié en plus de ce qui manque (`SplitShare`), le reste de la flotte libre.
      12 à 11, un nul, cartes 1 à 1 ; des deux côtés en grande, graine 10 : 48 min au lieu de 83, départs 47 / 48 / 23,
      reprises 11 sur 35.
    - Le niveau suivant de la capitale après la station de rassemblement, le laboratoire et la recherche (la variante
      mesurée le 2026-11-20 à 16 contre 6) : 14 à 10, cartes 3 à 1, agressive 4 sur 6.
    - La Facile n'a aucun des quatre (elle ne propose pas de trêve et personne ne lui en propose à deux).
  - Écartés : l'épargne d'infrastructure gardée des vaisseaux (ce que les tours d'infrastructure mettent de côté, hors de
    portée des tours de vaisseaux) 6 à 18, cartes 0 à 6 : les vaisseaux manquent ; racheter dans la même réflexion tant
    que le trésor dépasse deux minutes de revenu 11 à 12, un nul, cartes 2 à 2, des durées sans gain (158 min en grande,
    un nul en immense) : plus de vaisseaux n'aide pas à conclure.
  - Les quatre ensemble contre l'IA d'avant : 15 à 8, un nul, cartes 4 à 0 (agressive 5 sur 6, défensive 4, économe 4,
    technologique 2).
  - Durées, la même IA des deux côtés : moyenne 15 à 22 min (médiane 21), grande 18 à 33 (29), immense 56 à 98 (65),
    aucun nul, aucune minute de trêve ; reprises en moins de 5 min, immense graine 10 : 60 sur 151, graine 5 : 27 sur 59 ;
    agressive : laboratoire à 10 et 4 min en immense, 8 et 3 en grande, 20 et 18 niveaux de recherche à 30 min. Plus
    courtes de moitié : les parties longues l'étaient par ces temps morts (grande, graine 15 : 39 → 18 min, le camp à
    2,5 fois le revenu convertit son avance au lieu de dormir dessus). Sur la base rebasée (modes du jour), les douze
    journaux sont identiques à l'octet.
  - Niveaux (`DifficultyBalanceTests`, revenu égal, 48 parties par paire, avant → après) : Difficile contre Normale 38-8
    et 2 nuls → 39-9 ; Normale contre Facile 35-11 et 2 nuls → 33-15 ; Difficile contre Facile 42-5 et 1 nul → 38-10.
    C'est la fin des trêves entre deux IA seules : sans elle (les trois autres gardés), 32-16, 43-5 et 45-3 ; la
    Normale, entamée par la frappe précoce de la Facile, s'en tirait par une trêve. Sans le rassemblement : 40-8, 32-16,
    38-10 ; sans le renfort : 34-12, 28-16, 35-10 ; sans le laboratoire : 40-8, 30-18, 35-13. Les décisions de la Facile
    ne changent pas : huit campagnes Facile contre Facile (moyenne et grande) ont le même journal, minute par minute,
    avec l'IA d'avant et celle d'aujourd'hui ; face à un joueur, elle est la même.
  - Personnalités en campagne (`PERSONALITIES=1`, 40 parties, avant → après) : équilibrée 56 → 56 %, agressive 50 → 56,
    défensive 31 → 25, économe 50 → 56, technologique 63 → 56 ; aucun nul ; médiane 35 → 29 min ; écart 32 → 31 points.
  - Races (`CAMPAIGN=1`, 36 campagnes) : terminées 32 → 35, médiane 16 → 14 min, Kla'ed 16 → 20, Nairan 12 → 12,
    Nautolan 4 → 3, trêves signées 14 → 10.
  - Coût d'un pas (`STRATEGY_COST=1`, première heure, l'IA d'avant puis celle d'aujourd'hui, mêmes cartes, machine
    libre) : grande à deux 0,085 → 0,025 ms (la partie finit plus tôt), immense à trois 0,086 → 0,117 ms, immense à six
    0,056 → 0,064 ; 10,9 → 9,2 Kio, 35 → 50 et 23,6 → 26,5 par pas : les parts envoyées en renfort font plus de flottes
    à commander.
  - Aucun champ d'état, aucun message ni instantané ne change (protocole et instantanés de galaxie inchangés). Tests :
    `GalaxyAiTests` (deux IA seules sans trêve, une avec un joueur ou un tiers ; rassemblement atteignable, même une
    offensive déjà prévue ; renfort en part ; laboratoire et recherche malgré un niveau de capitale hors de portée).
  - Ouvert : les campagnes entre IA durent moitié moins (médianes 21, 29 et 65 min) ; s'il les faut plus longues, ce sera
    par les règles (paix de départ, regroupement) plutôt que par des temps morts. Les reprises restent nombreuses en
    immense (40 % des prises à la graine 10) : de petites flottes reprennent les planètes laissées sans garde. La
    défensive reste la personnalité la plus faible en campagne (25 %).
- IA de bataille, personnalités et bombardement (2026-12-07, à la demande de l'utilisateur ; branche `ia-bataille240`).
  Mesures en Release, bancs et interrupteur de mesure non gardés. Tournoi des personnalités : chaque paire, chaque race,
  chaque départ, Normale des deux côtés, 60 parties par graine (celui du 2026-11-24).
  - Personnalités (gardé, `Personalities.cs`, rien dans `Ai.cs`) : défensive 5 mines au lieu de 4 (au-delà de 4, elle les
    prend un niveau de station plus tôt) ; agressive croissance de vague 1,15 → 1,3 et recherche 0,2 → 0,3 ; économe
    recherche 0,25 → 0,15 et épargne 80 → 90 % du revenu. Sur 600 parties (graines 1 à 10), dans l'ordre équilibrée,
    agressive, défensive, économe, technologique : avant 53, 32, 29, 78, 53 %, 12 nuls ; après 48, 44, 45, 55, 50 %,
    18 nuls. Sur les graines 7 à 10, qui n'ont servi à aucun choix (240 parties) : avant 57, 32, 23, 77, 56 % ; après 45,
    50, 48, 54, 47 %. Banc `PERSONALITIES=1` seul (40 parties) : 56, 50, 38, 56, 44 %, 1 nul. L'IA de galaxie ne change
    pas (elle ne lit que l'épargne, plafonnée à 60 %) ; les batailles de campagne, si. Test : `PersonalityTests` (l'économe reste celle qui veut le plus de mines, la technologique celle qui cherche le plus).
  - Bruit : 48 parties par personnalité (deux graines) bougent d'environ 20 points d'un jeu de graines à l'autre (un
    essai donnait 46 % à l'économe sur les graines 1 et 2, 67 % sur les graines 3 à 6) ; juger sur six graines au moins.
  - Écartés (taux de la personnalité réglée, 24 à 96 parties) : économe à 5 mines, vague 1,1, croissance 1,3, sans
    plateformes, tout-pour-le-tout à 25 min, deux avant-postes, épargne 50 %, sans lance et grosses coques × 0,8, sans son
    avance d'une mine (`MineQuota` à niveau + 1 au lieu de + 2) : 79 à 85 % (réf. 79 à 83) ; à 4 mines, 71 %, mais ce
    n'est plus l'économe. Agressive à 5 mines : 63 % sur 360 parties, la technologique perdant jusqu'à 0 contre 11 ; à
    4 mines, 27 à 38 % ; vaisseaux moins légers, vague 1,0, épargne 70 %, plateformes comme l'équilibrée,
    tout-pour-le-tout à 1 900 s : 27 à 39 %. Défensive : vague 1,0, 27 % ; moins de plateformes, 35 % ; 6 mines, 54 %
    seule, 38 % à côté d'une agressive à 5 mines.
  - Bombardement hors siège (écarté) : une artillerie en vague bombarde un bâtiment ennemi connu, hors de vue, à portée
    de zone. Face à face contre l'IA d'avant (90 parties, équilibrées, chaque paire ordonnée de races, 5 graines, chaque
    départ) : tout bâtiment, 44 gagnées, 43 perdues, 3 nuls (99 ordres dans 34 parties) ; bâtiments sans arme seulement,
    45, 42, 3 (72 ordres, 25 parties). Rien gagné : l'IA ne bombarde toujours qu'en siège. Pas essayé : contre une flotte
    (l'obus vole 3,4 s et tombe à 200 près), ni en assaut.
- Force des flottes, tirage de l'IA et camouflage (2026-12-25, demande « des améliorations à faire ? », points 2, 6 et 8 validés ;
  branche `ameliorations`).
  - **Force.** `Battle.FleetValue`, que lisent toutes les estimations de la campagne (offensives, défense, objectifs communs,
    captures, lassitude), comptait les coques à leur prix. Depuis « Prix et puissances », un Titan vaut 2,6 fois son prix au combat
    et un Léviathan 1,95 : elle compte maintenant prix × puissance (`Ships.Weight`), un héros avec la puissance de sa classe.
    Aucun appelant n'y comptait des crédits. Effet mesuré : 240 campagnes entre deux IA de même race, l'une à l'ancienne
    estimation, l'autre à la nouvelle, chaque graine jouée dans les deux sens : 51,2 ± 1,2 % pour la nouvelle. L'estimation est
    juste mais pèse peu : les grosses coques renforcées ne font que 11 % des flottes de l'IA.
  - **Tirage.** L'IA tire ses choix dans sa propre suite (`Worlds.AiRand`, `World.AiSeed` ; `Galaxies.AiRand`, `Galaxy.AiSeed`), comme
    les fantômes et les événements. Avant, un achat tiré de plus décalait la dispersion des tirs, les interceptions, les vagues et
    les graines des batailles : le moindre réglage de l'IA changeait des tests sans rapport. Une sauvegarde plus ancienne tire sa
    suite de sa graine.
  - **Titan compté deux fois.** Ce changement a fait tomber un test qui passait par chance : `ClassCount` comptait les vaisseaux
    d'une flotte engagée dans la flotte et encore dans la bataille. Avec un Titan au combat, le second était refusé, au joueur
    comme à l'IA. Une flotte en bataille reste sur la carte jusqu'à la fin : elle ne compte plus qu'une fois.
  - **Camouflage.** En zones, les capacités automatiques ne lancent plus un camouflage dans le cercle d'une balise, qui y met fin
    aussitôt (`ZoneControl.Lit`). Zones, 404 parties : Kla'ed 52, Nairan 49, Nautolan 49 % (±3).
  - Pas changé : l'IA de bataille estime encore les vaisseaux à leur prix (`Ai.ShipValue`). Ses seuils contre le Colosse sont
    calés sur ces prix ; à reprendre avec eux.
- Épargne de l'IA dépassée (2026-12-27, demande « trouve pourquoi l'IA Normale bat moins la Facile » ; branche `texte-carte`).
  - **Cause.** Depuis « Niveaux plus longs et tout plus cher », Normale ne battait plus Facile que 42 fois sur 72 à revenu égal (62 avant,
    12 nuls au lieu de 1). Une IA qui se juge dépassée (`Outmatched`, moins de 70 % de l'armée vue en face) puisait dans l'épargne de sa
    station ; Facile, qui ne pèse rien, jamais. À 6 000 crédits, le niveau 2 s'épargne jusque dans les premiers combats : Normale y
    perdait 11 600 crédits d'épargne par partie (1 500 avant) et l'atteignait à 27 min, contre 14 pour Facile. Ni le Titan au niveau 4 ni
    l'assaut final plus tardif n'y sont pour quelque chose (contre-épreuves, un changement à la fois).
  - **Règle** (`Ai.Save`). Dépassée, l'IA garde son épargne et s'arme avec ce qui rentre. Deux exceptions y puisent comme avant : les modes
    où un camp tient sous les attaques (`Modes.HoldsOut` : Assaut, Convoi, Survie), trop courts pour qu'un niveau de station serve, et la
    Défensive, dont les plateformes sont le jeu.
  - **Mesures** (avant → après, revenu égal pour les niveaux) : Normale bat Facile 42 → 64 sur 72 (nuls 12 → 3) ; Difficile bat Normale
    67 → 61 sur 72 (p = 0,18) ; Difficile bat Facile 23 → 24 sur 24. Assaut, Convoi, Survie, Attrition, campagnes et difficulté en
    campagne : parties identiques. Médianes : Régicide 41 min, Zones 12, chasse au Colosse 41 → 43, escarmouche 47 → 45. Races : 12, 14 et
    10 → 13, 10 et 13 sur 24 (Kla'ed, Nairan, Nautolan), dans le hasard.
  - **Tempéraments** (120 batailles, 48 chacun ; équilibrée, agressive, défensive, économe, technologique) : 25, 18, 15, 27, 25 →
    28, 18, 20, 24, 23. Sans l'exception de la Défensive : 33, 23, 4, 28, 25.
  - **Rythme** en escarmouche (72 camps) : station 2 inchangée (11 min), station 3 33 → 61 camps, station 4 0 → 9, Cuirassé 20 → 42 camps ;
    toujours aucun Titan.
  - **Écarté** : épargne toujours gardée (l'attaque gagne 44 assauts sur 72 au lieu de 27, la Survie tombe de 17 à 11 min) ; ouverte
    seulement quand un ennemi est près de la station (Normale 53 sur 72, assaut 29) ou d'un de ses bâtiments (48 et 25).
  - Pas mesuré : l'exception de la Défensive sur des graines neuves, et les parties contre un joueur. Tests : `AiLevelsTests` (`Outmatched_…`).
