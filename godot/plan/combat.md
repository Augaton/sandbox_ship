# Combat, vaisseaux et structures

Ce que font les vaisseaux, les pièces, les capacités, les structures et le terrain en bataille ; économie et recherche de bataille. Entrées dans l'ordre où elles ont été écrites, la plus récente en dernier.

- Les vaisseaux ordonnés ensemble avancent en flotte : au pas du plus lent, les traînards
  rattrapent. Ils se rangent par rôle (`Formations`, « Placement des flottes », 2026-12-04) : lourds
  devant, le Rempart au centre ; ligne et soutiens ; écran ; artillerie en retrait et étalée ;
  transporteurs au fond ; appareils sur les ailes, éclaireurs devant. Un petit pas garde le cap.
- Les appareils lancés escortent leur porteur et attaquent sa cible ; le transporteur se tient à 550 de
  ce qu'il combat et les y laisse aller (« IA tactique », 2026-11-20).
- Postures par vaisseau (`Stance`, défensive par défaut, le comportement d'avant) : agressive (cherche
  plus loin, poursuit sans laisse, reste où le combat l'a mené), tenir la position (ni poursuite, ni
  esquive, ni repli, cible à portée de tir), passive (ne choisit aucune cible, tire seulement sur ordre
  d'attaque). Ordres : patrouille sur 15 points au plus, en formation et en combattant ; garde ou escorte
  d'un allié (vaisseau ou bâtiment, place derrière lui) ; file d'ordres avec Maj (32 au plus). L'IA
  envoie ses vagues en agressive, sa flotte de garde en défensive, l'escorte d'une mine en tenue.
- Vétérans (`Veterans.cs`) : expérience des points de coque et de bouclier ôtés à l'ennemi et de toute
  sa robustesse de plus pour le coup de grâce, rapportés à la robustesse du tireur (une tourelle compte
  pour son vaisseau, un appareil pour le cinquième à son transporteur) ; un bâtiment n'en apprend que le
  quart, coup de grâce compris ; chaque rôle apprend aussi de son
  métier : le soutien de la moitié de la coque qu'il rend, le rempart de ce qu'il encaisse pendant sa
  Provocation (×4), le brouilleur de 5 % de la robustesse de chaque ennemi brouillé ; les camps sans
  faction n'en donnent pas. Rangs à 3, 8 et 12 (petits), 2, 6 et 12 (moyens), 2, 4 et 7
  (grands ; « Équilibrage », 2026-12-02) : par rang +5 % de dégâts, +5 % de coque, +10 % de régénération. Au rang 3, une doctrine
  d'élite de sa famille, une fois et pour de bon (`EliteDoctrines.cs`). Le vrai tireur sert aussi aux
  meilleurs vaisseaux de fin de partie. En campagne, chaque flotte garde ses rangs (`RankCounts`), pas
  ses doctrines : les recrues tombent d'abord, les vaisseaux qui partent emportent les meilleurs, ou les
  recrues d'abord au choix du joueur (« Vétérans en campagne », 2026-12-01). Un élite détruit éjecte son
  équipage dans une capsule de sauvetage ; recueilli par une station ou un Transporteur allié, il fait
  sortir au rang 2 le prochain vaisseau de sa classe (`Rescues.cs`, « Équipage rescapé », 2026-12-02).
- Nouvelles classes : Rempart (tank, « Provocation »), Transporteur (deux grands hangars,
  « Catapultes »), Léviathan (au-dessus du Titan, station niveau 4, puis 5 depuis le 2026-12-26, un seul).
- Vaisseaux capitaux longs (coque en capsule le long du cap : `ShipDef.Beam`, `Worlds.Keel` et
  `Worlds.Gap` ; portée, impacts, collisions, vision, zones des capacités, clic, anneaux, bouclier
  et terrain la suivent), du plus fin au plus massif. Titan : 380 sur 110, une lame à quille
  unique, superstructure en gradins, coques latérales et ailerons à l'arrière. Léviathan : 520 sur
  190, proue fourchue, deux grandes coques latérales portant les bordées, passerelle, 24 pièces, lent
  (vitesse 19, virage 0,11). Colosse : 620 sur 210, trimaran (quille et deux coques extérieures
  reliées par des entretoises), grande fourche à la proue, cœur couronné. Le Colosse du raid est
  couché le long du bord de la carte, flanc vers le centre.
- Cuirassé un cinquième plus grand que dans la version web (rayon 68), ses pièces déplacées et
  agrandies d'autant. Rempart (rayon 50) : un mur, un grand croissant de blindage devant une coque
  ramassée. Transporteur : un pont d'envol éclairé entre deux coques-hangars ouvertes à la proue.
- Terrain : il garde 500 de terrain dégagé autour des vaisseaux du raid, et seulement la place de
  leur coque plus 200 autour des autres vaisseaux posés par un mode (vaisseau amiral du régicide).
- Profondeur : éclaireurs, chasseurs et bombardiers volent au-dessus des autres vaisseaux, sans
  pousser ni être poussés par eux (seulement par les bâtiments). À l'écran, une couche à eux au-dessus
  des vaisseaux, une ombre portée par vaisseau (lumière en haut à gauche, d'autant plus loin qu'il vole
  haut, posée sur les coques survolées), le roulis dans les virages et le décollage des appareils lancés.
- Deux Titans au plus. Les gros vaisseaux ont plusieurs capacités (cuirassé 2, Titan 3,
  Léviathan 4).
- Réserve (`Reserves.cs`) : aucun vaisseau ne sort plus du chantier. Une fois construit, chacun
  attend en réserve (panneau au-dessus des groupes, un bouton par sorte) et se glisse sur la carte,
  ou se place d'un clic (Maj : plusieurs) ; clic droit sur un bouton : tous ceux de cette sorte au
  point de ralliement, chacun sur sa place. Une escadrille arrive d'un bloc, de front. Ils arrivent
  par l'hyperespace près de ses forces : à 900 de ses bâtiments construits, à 600 de ses vaisseaux
  moyens et grands, jamais à moins de 700 d'un bâtiment ennemi ni sur un bâtiment, sur un terrain
  libre. Le saut dure 1,5 s (petits), 2 s (moyens), 3 s (grands), 6 s (Titan, Léviathan, Colosse),
  son point marqué pour tous (silhouette, tunnel de lumière, hologramme). En sortant, le vaisseau
  jaillit de derrière son point, étiré, freine net et laisse des traînées ; l'onde de choc d'une
  grande coque écarte les appareils proches. Un capital arrive autrement (réglé par l'utilisateur
  dans l'atelier « Entrée des capitaux », le 2026-12-01) : pendant le saut, l'espace s'éteint sur
  son point (2,2 rayons), des filets de lumière y tombent, roulement de tonnerre ; au dernier
  vingtième, implosion, et une faille s'ouvre le long de la quille, bord crépitant à la couleur du
  camp, sous les vaisseaux. Il en sort en 5,4 s, chauffé à blanc, un peu au-delà de son point puis
  revenu ; 0,35 s après, éclair, trait de lumière en travers, deux ondes (la seconde à la couleur du
  camp), étincelles, explosion et trompe, secousse qui s'éteint en 1,2 s. La faille claque à 4,5 s.
  La poussée des appareils (simulation) reste au début de la sortie. La réserve et les sauts comptent dans les limites (Titans, Léviathan, héros). L'IA
  appelle sa réserve à son point de ralliement (`Reserves.CallAll`). Réseau : commande `Deploy`
  (commandes 3). Tests : `ReserveTests`. `--start=jumps` montre des sauts à chaque stade.
- Quatre classes de plus (instantanés 11, protocole 14), avec des sprites originaux forgés pour
  chaque race : Artillerie (moyenne, 1 100 cr depuis le 2026-12-25, 1 400 avant, station 2 ; obus de siège lents à 950 de portée,
  ×2,5 contre les bâtiments, presque rien contre les petits, abattus par la défense ponctuelle ;
  « Tir de barrage » ; l'ordre « Bombarder une zone », plus bas), Corvette (petite, deux pour 680 cr depuis le 2026-12-24, 450 avant ;
  deux flaks à défense ponctuelle ; « Salve »), Brouilleur (moyen, 900 cr, station 2 ; « Brouillage » : dans une zone de 320, les
  ennemis, bâtiments compris, perdent 40 % de portée et leurs boucliers ne se rechargent plus
  pendant 10 s), Croiseur furtif (moyen, 1 300 cr, station 2 ; dans le brouillard, ses ennemis ne
  le voient qu'à 300 au plus, sauf dans les 3 s qui suivent un tir ; « Camouflage »). L'IA les
  construit (corvettes contre les essaims, artillerie contre les défenses) et l'attaque de l'assaut
  emmène deux artilleries.
- Les chasseurs se construisent aussi au chantier (4 pour 300), et passent par la réserve.
- Recherche : il faut un laboratoire ; l'escarmouche en donne un derrière chaque station.
- Plateformes : 3 autour de la station, 2 par avant-poste, 1 par mine ; leur aspect suit leur
  niveau. Bien plus solides et plus chères que dans la version web : 600 cr et 2 000 de coque, puis
  +900 (3 500), +1 500 (6 000) et un niveau 4, le bastion (+3 000 cr, station niveau 3, 10 000 de
  coque, rayon 34) : une grande plateforme qui porte quatre tourelles destructibles, deux lourdes
  et deux légères, reconstruites comme celles de la station. En escarmouche (sauf assaut et survie),
  chaque station commence avec deux plateformes niveau 3 devant elle, vers le centre de la carte,
  contre les rushs ; la forteresse de l'assaut garde ses trois plateformes niveau 3. Mesures du
  2026-11-17 (`BALANCE=1`, 36 parties entre IA) : d'abord 21 nuls à 60 min (médiane 50 min) ; les
  stations n'étaient jamais touchées, les flottes restaient petites, la moitié du revenu épargnée
  pour la station. Réglage de l'IA : elle retient les défenses ennemies vues tant qu'elles tiennent
  et prend d'autant plus d'artillerie (+1 par défense connue, 6 au plus) : 14 nuls ; passé son heure
  du tout-pour-le-tout, elle n'épargne plus pour sa station : 2 nuls, médiane 44 min, Kla'ed 50 %,
  Nairan 42 %, Nautolan 50 %. Essais écartés : plateformes de départ niveau 2 (4 nuls, Kla'ed
  29 %), et l'armée du tout-pour-le-tout lancée droit sur la station (29 nuls : un suicide).
- Plus de file de bâtiment : l'amélioration de la station et les niveaux des plateformes et des
  avant-postes avancent tous en même temps, un niveau à la fois par bâtiment (sa barre dans son
  panneau et dans l'onglet Bâtiments).
- Avant-postes : à 1 500 au moins de la station et des autres avant-postes du même camp.
- Cartes d'escarmouche : deux tailles de plus, très grande (10 000 × 6 700) et immense
  (13 000 × 8 700) ; les galaxies restent en trois tailles (une plus grande taille de carte donne
  une grande galaxie).
- Station : quatrième niveau, plus solide à chaque niveau ; améliorations bien plus chères
  (4 000, 9 000, 18 000). L'IA épargne la moitié de son revenu pour le niveau suivant et attaque
  par vagues plus grosses : parties d'environ 24 min en médiane entre IA, jusqu'à près d'une heure.
  Depuis le 2026-12-26 : 6 000, 14 000, 30 000 et 50 000 (entrée « Niveaux plus longs et tout plus cher » d'equilibrage.md), puis 22 000 pour le niveau 4 le 2026-12-28.
- Les Errants sont une vraie faction, toujours neutre et non jouable : trait « Gardiens » (bouclier et
  coque ×1,2, vitesse ×0,8) et une flotte entière à eux (toutes les classes), forgée par `ShipForge`
  dans une palette bronze, or et turquoise.
- Bouclier rompu : un bouclier tombé à zéro ne se recharge qu'après un délai selon la taille
  (3 s petite, 4 s moyenne, 6 s grande), structures comprises.
- Primes : abattre un vaisseau rapporte 20 % de sa valeur (le coût pour un héros) au dernier tireur,
  dans tous les modes.
- Recherche : quatre techs de plus, Logistique (vaisseaux construits 7 % plus vite par niveau),
  Réparation (+25 % : soutiens, docks, flottes au repos), Défenses (+10 % de dégâts des stations,
  plateformes et de leurs tourelles) et Énergie (capacités rechargées 6 % plus vite). Armement,
  Boucliers et Blindage montent au niveau 5, Hangars restent à 3, les autres vont à 4 ; les
  niveaux 4 et 5 demandent une station niveau 4.
- Économie : les gros vaisseaux coûtent bien plus cher et se construisent plus lentement (croiseur
  2 000 cr / 34 s, Rempart 2 600 / 40 s, Transporteur 3 600 / 50 s, cuirassé 4 800 / 60 s, Titan
  14 000 / 120 s, Léviathan 32 000 / 200 s ; depuis le 2026-12-25, croiseur 1 800, Rempart 2 000, Transporteur 3 200 ;
  depuis le 2026-12-26, cuirassé 3 600, puis tout un quart plus cher, le Titan au niveau 4 pour 28 000 et le
  Léviathan au niveau 5 pour 55 000 : entrée « Niveaux plus longs et tout plus cher » d'equilibrage.md ;
  depuis le 2026-12-28, Titan 22 000 / 150 s et station niveau 4 à 22 000) ;
  les petits gardaient leur prix et restaient la réponse économique plus longtemps (prix des petits et puissance des gros revus le 2026-12-24 : entrée « Prix et puissances »).
- Fin de partie : la Lance stellaire (station niveau 4, 30 000 cr, une par faction) charge 4 min
  une fois construite, puis frappe n'importe où sur la carte après 5 s d'alerte visible de tous :
  9 000 dégâts dans un grand rayon. Sa charge se voit autour d'elle et en haut de l'écran ; la
  détruire l'arrête. L'IA la construit et vise ce qui vaut le plus. Le Colosse devient le vaisseau
  ultime (station niveau 4, 60 000 cr, un seul ; niveau 5 et 100 000 cr depuis le 2026-12-26, la Lance
  à 50 000) ; seul celui des Errants paie la prime de raid.
- Tir concentré (tous modes) : les tourelles d'un vaisseau tirent sur la cible qu'on lui a ordonné d'attaquer dès
  qu'elle est à leur portée, et non plus sur l'ennemi le plus proche.
- Rangs de bataille (2026-12-01, validés par l'utilisateur sur maquette ; branche `rangs-bataille`) : des rangs qui se
  lisent, un métier pour chaque rôle, une doctrine pour l'élite. La campagne (D) se fait à part.
  - Rangs lisibles (interface) : sur le terrain, l'insigne commun (`Ui/Insignia.cs` : chevron, deux chevrons, étoile sur
    plaque) remplace les chevrons, à 17 px à l'écran quel que soit le zoom, à droite des barres, vu de tous sous le
    brouillard. Une promotion se voit : anneau doré qui s'ouvre et s'efface en une seconde autour de tout vaisseau vu
    (`Promoted` part aussi vers qui voit le vaisseau, plus seulement vers son équipe), « RANG 2 » ou « ÉLITE » qui monte
    deux secondes au-dessus des siens, et le toast « Promotion : Croiseur, rang 2 · dégâts +10 %, coque +10 %, boucliers
    et réparation +20 % » (valeurs des constantes de `Veterans`, plus de « Frégate promu »). Panneau d'un vaisseau :
    l'insigne à côté du titre, « Recrue », « Vétéran · rang N » ou « Élite · rang 3 » ; pour les siens, la barre en trois
    paliers (Rang 1, Rang 2, Élite) et « 33 % vers Élite » ; « Ce que lui donne son rang » (dégâts, coque, boucliers et
    réparation), vu aussi de l'ennemi, avec pour les siens la colonne du palier suivant. Pour que le croiseur vétéran,
    sa capacité, ses postures et ses ordres tiennent sans défilement en 1280 × 800, le panneau monte jusqu'à 56 % de
    l'écran (la moitié avant) et le bloc de rang est en petit corps. L'insigne du meilleur vétéran de chaque classe sur
    les boutons de la sélection multiple, dans l'infobulle, et sur les cartes de la réserve (celui qui arrivera le
    prochain ; l'infobulle compte les vétérans, « élite ×1, rang 2 ×3 », moins ceux des sauts en cours). Les vétérans de
    la réserve vont au joueur dans l'instantané (instantanés 14, protocole 19). Le codex n'avait pas d'entrée sur les
    vétérans : chaque classe y gagne une section « Vétéran » (ce qui l'instruit, ses seuils, ses doctrines).
  - `--veterans` ne sélectionnait plus rien (une escarmouche commence sans vaisseau, tous passent par la réserve) : il
    pose une flotte près de la station (frégate, croiseur, frégate, rempart, soutien), promeut les trois premiers aux
    rangs 3, 2 et 1 en annonçant les deux premiers, met trois frégates en réserve dont deux vétérans ; `=1`, `=2`, `=3`
    sélectionne le vaisseau de ce rang.
  - Chaque rôle apprend de son métier (simulation), toujours rapporté à la robustesse propre : soutien, la moitié de la
    coque rendue (réparation continue et d'urgence ; stations et docks rien) ; rempart, ce qu'il encaisse d'un camp
    pendant sa Provocation, ×3 (0,5 au départ : aucun rang ; 2 : 9 %) ; brouilleur, 5 % de la robustesse de chaque ennemi
    pris dans un Brouillage, bâtiments compris ; transporteur, le quart de ce que font ses appareils (avant : tout).
    Seuils par taille : petits 3/8/16, moyens 2/6/12, grands 1,5/4/8 (`Veterans.Needed(size, rank)` pour le panneau).
    Mesure (`VETERANS=1`, qui donne maintenant la répartition par classe ; 18 escarmouches, 3 graines × 6 duels de
    races ; part des construits qui atteignent le rang 1 ou plus, et l'élite), avant → après :

    | Classe | Construits | Rang 1+ | Élite | XP médiane |
    |---|---|---|---|---|
    | Éclaireur | 584 → 638 | 23 → 25 % | 1,5 → 1,3 % | 1 → 1,09 |
    | Chasseur | 300 → 212 | 33 → 47 % | 1,3 → 3,8 % | 1,94 → 2,84 |
    | Bombardier | 771 → 750 | 30 → 31 % | 2,7 → 3,2 % | 1,35 → 1,48 |
    | Soutien | 123 → 114 | 0 → 24 % | 0 → 0 | 0,22 → 0,72 |
    | Torpilleur | 107 → 105 | 31 → 46 % | 0 → 2,9 % | 1,17 → 1,67 |
    | Frégate | 418 → 385 | 8 → 17 % (rang 2 : 0 → 2) | 0 → 0 | 0,9 → 0,86 |
    | Croiseur | 148 → 153 | 18 → 40 % (rang 2 : 0 → 8) | 0 → 1,3 % | 1,38 → 1,14 |
    | Rempart | 52 → 52 | 0 → 38 % | 0 → 0 | 0,1 → 1,33 |
    | Transporteur | 48 → 43 | 90 → 51 % | 21 → 0 % | 8,66 → 1,61 |
    | Cuirassé | 29 → 15 | 34 → 47 % (rang 2 : 1 → 1) | 0 → 0 | 2,05 → 1,11 |
    | Titan | 6 → 3 | 50 → 33 % | 0 → 0 | 3,01 → 0,71 |
    | Artillerie | 420 → 380 | 41 → 48 % | 7,4 → 11,1 % | 2,19 → 1,93 |
    | Corvette | 288 → 234 | 19 → 20 % | 0 → 0 | 1,2 → 1,2 |
    | Brouilleur | 37 → 28 | 0 → 29 % | 0 → 0 | 0,2 → 1,28 |
    | Croiseur furtif | 47 → 28 | 19 → 50 % | 0 → 0 | 1,49 → 2,25 |
    | Total | 3 378 → 3 140 | 25 → 32 % | 2,2 → 2,8 % | |

    Essais des facteurs du rempart et du transporteur (même série) : rempart 0,5 / 2 / 3 → 0 / 9 / 32-38 % ; transporteur
    0,25 / 0,35 → 50 / 71 %, aucun élite. L'élite reste sous la cible de 3 % (2,4 à 2,9 % selon les essais) : elle vient des
    bombardiers, de l'artillerie et des chasseurs, que ces facteurs ne touchent pas. Équilibre (`BALANCE=1`, 36 parties),
    avant → après : Kla'ed 46 → 63 %, Nairan 54 → 42 %, Nautolan 38 → 42 %, nuls 3 → 1, médiane 39 → 41 min.
  - Doctrine d'élite (`Sim/Data/EliteDoctrines.cs`) : au rang 3, une parmi deux, une fois et pour de bon. Lignes (frégate à
    léviathan) : Canonnier, portée +10 % (le vaisseau et ses tourelles, `Combat.ReachOf`), ou Cuirasse, dégâts reçus
    −15 %. Légers (éclaireur, chasseur, bombardier, corvette) : Traqueur, vitesse +15 %, ou Duelliste, dégâts contre les
    petits +20 %. Appui (torpilleur, artillerie, furtif, brouilleur) : Salves, cadence +15 % (un rayon fait autant de plus),
    ou Longue-vue, vision +25 %. Soutien : Mécanos, réparation +30 % (continue et d'urgence), ou Blindés, bouclier +25 %.
    Rempart : Bastion, Provocation +3 s, ou Ancré, dégâts reçus −25 % sous 5 de vitesse. Transporteur : Pont d'envol,
    appareils lancés 30 % plus vite, ou Escorte, appareils +20 % de coque. Ni le Colosse ni les héros. Ce qu'une doctrine
    change une fois (bouclier, portée) est fait au choix et défait si le vaisseau perd son rang (la mesure sans vétérans).
    Le joueur choisit dans le panneau de sélection (« Doctrine d'élite », deux boutons, nom et effet) ; plusieurs élites
    sans doctrine d'une même famille sélectionnés : le choix vaut pour tous. Ordre `ChooseEliteDoctrine` (identifiants,
    doctrine ; commandes 4, protocole 20, rediffusions des commandes 3 encore lues), vérifié par l'hôte : vaisseau à soi,
    rang 3, sans doctrine, doctrine de sa famille ; les autres de la liste sont laissés, la raison du premier revient. Le
    toast d'élite dit « choisis sa doctrine dans le panneau de sélection » ; un élite qui a la sienne l'affiche sous son
    rang, panneau et infobulle. L'IA choisit dès la promotion, sans hasard : l'offensive pour Aggressive, Technological et
    Balanced, la défensive pour Defensive et Economic ; en bataille de campagne, `Battle.UpdateBattleAI` le fait chaque
    seconde pour les camps qu'il joue. En campagne, la doctrine n'est pas gardée entre les batailles (`RankCounts` ne
    compte que les rangs) : un élite enrôlé (`Battle.Enlist`) choisit de nouveau, l'IA dans la seconde.
    Technique : `Entity.Doctrine`, instantanés 15 (un octet après le rang d'un élite, vu de tous), condensat de rediffusion
    (nul sans doctrine : les anciennes rediffusions gardent le leur), sauvegardes de bataille : une sauvegarde d'avant
    se lit sans doctrine (`BattleSaveTests`). Équilibre après C : Kla'ed 46 %, Nairan 42 %, Nautolan 54 %, nuls 2,
    médiane 40 min : l'écart des Kla'ed après B (63 %) ne tient pas, 24 parties par race laissent ±10 points. Mesure
    des vétérans après C (les élites de l'IA ont leur doctrine, les parties changent) : élites 3,2 % (103 sur 3 269),
    Artillerie 11 % au plus ; rang 1 ou plus : soutien 17 %, rempart 40 %, brouilleur 25 %, transporteur 55 %, frégate
    17 % (4 rangs 2), croiseur 47 % (15), cuirassé 67 % (2).
  - Tests : `VeteransTests` (seuils par taille, soutien, dock, rempart, mine, brouilleur, transporteur), `EliteDoctrineTests`
    (familles, ordre et refus, choix de l'IA par personnalité, élite enrôlé en campagne, chaque effet), `SnapshotTests`
    (vétérans de la réserve, promotion vue d'un ennemi, doctrine relue et refusée hors des valeurs), `BattleSaveTests`
    (sauvegarde sans doctrine), `CommandsTests` et `FuzzTests` (le nouvel ordre). Captures en 1280 × 800, en français et
    en anglais (panneau d'un vétéran de rang 2, anneau et étiquette, sélection multiple, réserve, choix de doctrine, élite
    qui l'a, codex).
  - Ouvert : l'élite reste au bord de la cible (2,4 à 3,2 % selon les essais, 3 à 6 % voulus) ; la tenir sûrement
    demanderait de toucher aux seuils (par exemple l'élite des petits à 14), décision laissée à l'utilisateur ; la personnalité d'une IA de campagne n'arrive pas dans ses
    batailles (`Battle.UpdateBattleAI` prend « Balanced », donc l'offensive) : il faudrait la passer par `BattleSide`
    depuis `Galaxy.SideOf`, laissé à la fusion avec D ; un élite qui attend sa doctrine allonge le panneau, qui défile
    en 1280 × 800 tant que le choix n'est pas fait.
- Terrain sans champs de mines (2026-12-01, à la demande de l'utilisateur) : le champ de mines n'est plus une pièce du
  terrain de bataille. Un puits gravitationnel de même taille prend sa place autour de chaque joueur, choix de
  l'utilisateur : sans rien à la place, 10 petites cartes sur 50 n'avaient plus de terrain léger, car le champ était
  souvent la seule pièce à y trouver place. Une nébuleuse peut contenir un puits, comme elle contenait des mines : les
  250 cartes mesurées (5 modes, 5 tailles, graines 1 à 10) ont autant de pièces qu'avant, aux mêmes places.
  - Correctif au passage : un puits retenait pour de bon un vaisseau passé par son centre (une frégate y allait à 45 et
    y était attirée à 49) ; l'attraction ne dépasse plus les trois quarts de la vitesse du vaisseau à cet endroit
    (`Terrains.WellHold`). Le puits central avait déjà ce défaut ; les puits latéraux le rendaient visible.
  - Les frappes ne font plus rien au terrain ; `MineBlast` et `Terrains.Neutral` disparaissent. Instantanés de
    bataille 16, protocole 22. `TerrainKind.Well` garde la valeur 3 : une sauvegarde de bataille d'avant qui contient
    un champ de mines est refusée comme illisible, les autres se lisent. Les rediffusions d'avant ne rejouent pas la
    même bataille, ce que leur barre signale déjà pour une autre version.
  - Performance : une carte peut maintenant avoir une douzaine de puits ; chaque tir n'est lu qu'une fois pour tous les
    puits du pas (`Terrains.Update`, liste des puits par fil, hors de l'état de la bataille), parties identiques à
    l'octet. Nouveau cas du banc, `PERF=dense` (bataille de mesure en terrain dense) : les puits y coûtent environ
    0,02 ms d'un pas de 4 à 6 ms, sous le bruit de la mesure. Les instantanés ne portent plus les mines restantes.
  - Sécurité : une sauvegarde de bataille a au plus 256 pièces de terrain (`Terrains.MaxPieces`, la borne déjà
    appliquée aux instantanés) ; sans elle, une sauvegarde forgée de milliers de pièces aurait figé le jeu dans ses pas
    d'essai, chaque tir étant confronté à chaque puits. Lecture des instantanés relue : type de pièce, nombres finis,
    rayon positif, compte borné ; la valeur 2 (l'ancien champ de mines) est refusée.
  - Tests : `TerrainTests` (un puits ne retient jamais un vaisseau, même parti de son centre), `BattleSaveTests`
    (une sauvegarde de 257 pièces est refusée, une de 256 se lit).
  - Plus aucun contour de terrain (2026-12-02, à la demande de l'utilisateur, pour un rendu plus réaliste et moins
    chargé) : après ceux des ceintures et des champs d'astéroïdes, ceux des puits et des nébuleuses, tracés par-dessus
    le brouillard, sont retirés. Sous le brouillard, une pièce ne se lit plus qu'assombrie, par ses nuages, ses rochers
    ou le cœur sombre d'un puits. La minicarte et l'aperçu du salon gardent leurs anneaux.
- Niveaux des structures (2026-12-01, à la demande de l'utilisateur, maquettes « Niveaux des structures » validées en
  entier : A à E, plus l'amélioration groupée ; campagne comprise, doctrine choisie à chaque bataille, chantier visuel seul).
  - Niveau 5 de la station, la citadelle (30 000 cr, 150 s) : revenu 18, coque 18 000, bouclier 6 000, régénération 18,
    deux tourelles lourdes en diagonale, bouclier de siège (capacité, 3 min : la station et ses bâtiments à moins de 650
    encaissent 50 % de dégâts en moins pendant 20 s ; zone `Siege`, les vaisseaux n'en profitent pas). La Lance stellaire
    et la recherche niveau 5 l'attendent (`Techs.StationFor` suit enfin le numéro). En campagne, les planètes montent
    aussi au niveau 5, et la Lance de la galaxie le demande (`Station.Levels.Count`). L'assaut garde ses défenseurs au
    niveau 4 (`Assault.DefenderLevel`), où son armada a été mesurée.
  - Bâtiments à niveaux (`TierDef.Income`, `Repair`, `Research`) : mine 2 (600 cr, revenu 11) et 3 (1 000 cr, station 2,
    revenu 14 et une DCA), dock 2 (portée 380, 22/s), laboratoire 2 (+20 %, station 2) et 3 (+35 %, station 3), canon
    ionique 2 (station 4, recharge 4 s, portée 940 : jamais autant que l'artillerie, 950, qui reste la réponse aux défenses).
    Réparation et vitesse de recherche se lisent au niveau (`DockRepair`, `LabSpeed`).
  - Doctrine de station au niveau 3 (`StationDoctrines`), une fois pour la bataille, sa pièce sur le coin libre de la
    station (`Station.DoctrineSlot`, 106 / 106) : Forteresse (bouclier +50 %, régénération ×2, tourelles +15 % de portée,
    plateformes −25 %, halo bleu), Arsenal (vaisseaux 20 % plus vite, grands vaisseaux −10 %, second chantier), Comptoir
    (revenu +5, mines +25 %, primes 30 % au lieu de 20 %, docks marchands, nouveau rôle `Market`). L'IA choisit d'après sa
    personnalité : défensive et technologique Forteresse (la technologique gagnait déjà le plus : le comptoir creuserait
    l'écart), agressive Arsenal, économique Comptoir, équilibrée Forteresse si menacée ou ennemi proche, Comptoir sinon.
    Un chantier annulé rend le prix du moment : une doctrine ne fait que baisser les prix.
  - IA : paliers des mines et laboratoires en plus des plateformes (`NextTier`), le plus bas d'abord, mines avant
    plateformes sauf pour la défensive.
  - Amélioration groupée : `Command.UpgradeStructures`, dans l'ordre de la sélection tant que les crédits suivent
    (`UpgradeMany`, `PlanUpgrades` pour le bouton). La sélection au cadre prend ses bâtiments quand aucun vaisseau n'y est,
    le double clic (ou Ctrl + clic) sur un bâtiment prend tous ceux de son type à l'écran.
  - Interface : carte du niveau suivant au survol du bouton d'amélioration (`LevelPreviews` : gains avant et après,
    pièces, ce qu'il débloque, chaque mot traduit à part), gains des paliers dans le panneau de sélection, boutons de
    doctrine dans Bâtiments à partir du niveau 3, doctrine affichée sur la station (celle de l'ennemi comprise), prix selon
    la doctrine ; en campagne, la même carte sur le bouton de station d'une planète (`LevelPreviews.StationAt`). Vue de bataille : losanges de niveau sous les barres, chantier visible de tous (hologramme du niveau
    suivant et de ses pièces, drones, anneau d'avancement), halo de la forteresse, zone du bouclier de siège.
  - Réseau : commandes 6, instantanés de bataille 17 (doctrine et travaux en cours de chaque camp), protocole 23. Les
    rediffusions en commandes 3 à 5 se lisent encore. Les travaux des autres camps se lisent bornés (`MaxPublicWorks`).
  - `--start=levels` et `--start=levels5` montrent tout cela d'un coup.
  - Mesures (banc `BALANCE=1`, 36 parties entre IA, avant sur 8c1cb6f, après sur la branche) : Kla'ed 46 → 58 %, Nairan
    54 → 46 %, Nautolan 38 → 46 %, nuls 3 → 0, durée médiane 39 → 40 min ; l'IA construit bien plus de grands vaisseaux
    (Titans 17 → 54, Léviathans 0 → 5, amiraux 11 → 50). Personnalités (`PERSONALITIES=1`, 40 parties, avant sur 0f9f2b5) :
    équilibrée 31 → 50 %, agressive 44 → 50 %, défensive 25 → 13 %, économique 81 → 88 %, technologique 63 → 50 %, nuls
    1 → 0, médiane 40 → 39 min. Écartés, sans gain net : un comptoir plus faible (revenu +4, mines +20 % : économique
    toujours 88 %, défensive 13 %), l'arsenal pour la défensive (19 %). L'économique dominait déjà et la défensive
    restait loin derrière avant ce chantier : à reprendre à part, pas par les doctrines.
- Équipage rescapé (2026-12-02, maquette « E · Équipage rescapé » validée par l'utilisateur ; branche `rangs-rescapes`) :
  l'équipage d'un élite détruit s'éjecte et peut revenir.
  - D'abord un correctif : en bataille de campagne, `Battle.UpdateBattleAI` choisissait la doctrine d'élite avec
    « Balanced », donc l'offensive pour toute IA (ouvert dans « Rangs de bataille »). La personnalité de l'IA de campagne
    passe par `BattleSide.Personality` (`Galaxy.SideOf`) jusqu'au camp du monde de bataille (`FactionState.Personality`),
    que l'IA de bataille suit ; un joueur reste « Balanced ». Test : `EliteDoctrineTests` (une IA défensive prend la
    doctrine défensive, son adversaire l'offensive).
  - Déclenchement (`Sim/Rescues.cs`) : un vaisseau de rang 3 détruit (`Worlds.RemoveDead`), d'un camp qui a une
    faction, ni héros, ni appareil lancé, ni Colosse. Une capsule de sauvetage (`ShipClass.EscapePod`, à la fin de
    l'énumération : petite, coque 60, sans bouclier, vitesse 210, vision 450, sans arme, `FromHangar` : jamais construite,
    refusée aussi par l'outil d'apparition du bac à sable) sort de l'épave, projetée vers son refuge, avec la classe
    du vaisseau perdu (`Entity.Crew`). Elle se voit selon les règles normales et l'ennemi peut la viser.
  - Trajet : elle garde (ordre de garde existant) la station ou le Transporteur de son camp le plus proche ; sans
    refuge, elle attend, et toute capsule inactive en cherche un chaque seconde (son refuge détruit, un déplacement du
    joueur fini, un Transporteur arrivé). Le joueur la sélectionne et la déplace comme un vaisseau ; le panneau propose
    « Rejoindre la station » et « Rejoindre le Transporteur » (ordres de garde), grisés avec la raison faute de refuge.
    Sa posture reste passive (`Movement.SetStance` la laisse) : en garde, elle irait sinon vers ce que combat son refuge ;
    elle ne part jamais se faire réparer.
  - Récupération : à 60 de la coque d'une station ou d'un Transporteur de son camp (la place de garde y est), elle est
    recueillie : `FactionState.Crews` (un `RankCounts`) compte un équipage de rang 2 de sa classe. Le prochain vaisseau
    de cette classe qui sort de l'hyperespace pour ce camp (construit, appelé de la réserve, réserve d'une flotte de
    campagne) passe au rang 2 s'il était plus bas et le consomme ; plus haut, il le laisse au suivant. Sans annonce de
    promotion : le toast de l'équipage l'a dit. En campagne, `Veterans.Survivors` compte les équipages en attente et les
    capsules en vol, puis borne au nombre de vaisseaux (`RankCounts.Fit` dans la fonction commune, batailles de voie
    comprises). Une capsule abattue ne rapporte rien.
  - Exclusions : un camp qui n'a plus que des capsules a perdu (`Battle.Outcome`) ; ni plafond de flotte
    (`Reserves.Used`), ni objectifs des modes (survie, zones, convoi, attrition ; `Modes.Downed` jamais appelé), ni
    estimations de l'IA (`Ai.Warships`, renseignement, menaces, `Battle.Power`, IA de bataille de campagne, IA des
    Errants en survie), ni barre des inactifs ni Ctrl+Maj+A, ni pertes, victimes, dégâts et meilleurs vaisseaux de fin
    de partie, ni expérience (`Veterans.Teaches` : ni l'abattre ni la brouiller). Ciblage : une capsule ne se vise qu'à
    portée de tir, jamais poursuivie (`Combat.BestHostile`), et vaut 0,3 d'une cible de sa taille (`Combat.Promise`) ;
    la flak d'une corvette tire sur une frégate voisine plutôt, sur la capsule seule ; l'IA de bataille de campagne
    n'en fait pas le but de ses vaisseaux inactifs.
  - Rendu : un sprite forgé (`ShipForge.Pod`, avec flammes et destruction, pour chaque race) : canot arrondi dans le
    liseré clair de la race, bande de sa couleur de coque, verrière, une tuyère ; un anneau à la couleur du camp, ses
    barres toujours affichées et l'étoile d'élite (`Insignia.Draw` par `RankMark`), la traînée des petits vaisseaux.
    Panneau : « Capsule de sauvetage » et l'étoile, « Équipage d'élite · {classe} », coque, « Rapide, sans arme », ce qui
    se passe à l'arrivée (la ligne de campagne en campagne seulement), « Abattue, l'expérience est perdue. », les deux
    boutons. Toasts pour le joueur seul, tournés pour ne pas accorder un nom de classe féminin (« le prochain Frégate ») :
    « Vaisseau d'élite perdu : {classe} · son équipage s'éjecte », « Équipage rescapé : le prochain vaisseau de classe
    {classe} sortira au rang 2 », « Capsule abattue : l'équipage d'élite ({classe}) est perdu » ; plus d'alerte « Perte »
    pour une capsule. Codex : une phrase dans la section « Vétéran » de chaque classe ; la liste des classes, la table
    des contres (`Counters`) et l'outil du bac à sable prennent `Ships.Warships` (toutes sauf la capsule).
  - Réseau et fichiers : instantanés 18 (la capsule dans la table des types, la classe de son équipage dans son
    enregistrement, l'événement `CrewNews`), protocole 24. Sauvegardes de bataille : `StateWire` sauve capsules et
    équipages ; une sauvegarde d'avant se lit sans équipage (`BattleSaveTests`). Rediffusions : pas d'ordre nouveau ;
    une rediffusion d'avant où un élite meurt ne rejoue plus la même bataille et le dit (condensat).
  - Tests : `RescueTests` (seul un élite d'une faction s'éjecte ; récupération à une station, à un Transporteur, refuge
    trouvé plus tard ; équipage au prochain vaisseau construit et au prochain appelé de la réserve, pas à un élite ;
    survivants de campagne ; défaite, plafond, puissance, expérience et statistiques ; ciblage ; jamais construite ni
    posée, toujours passive ; instantané ; une rediffusion du bac à sable qui rejoue capsule et équipage),
    `BattleSaveTests`. `--veterans=rescue` : l'élite abattu sur-le-champ, sa capsule sélectionnée (README) ; captures
    en 1280 × 800, en français et en anglais, du panneau, du toast de récupération et du codex.
  - Mesure (`VETERANS=1`, qui compte maintenant les capsules ; 18 escarmouches, environ quatre capsules par partie) : 70
    capsules éjectées, 57 recueillies (81 %), 13 abattues ; 49 équipages montés à bord, 8 encore en attente à la fin.
    Élites 3,1 % (100 sur 3 251), rang 2 7,8 %.
  - Équilibre (`BALANCE=1`) : une première version laissait poursuivre une capsule jusqu'à la portée d'engagement (1,6
    fois la portée de tir) ; en attaque-déplacement, les vagues suivaient les capsules qui rentraient chez elles, jusque
    sous les défenses du camp qui en éjecte le plus. Kla'ed 46 → 67 % sur 36 parties, 44 → 65 % sur 72 (graines 1 à 12,
    `SEEDS=12`). Expériences sur les 36 mêmes parties : sans montée à bord, Kla'ed 63 % ; capsule jamais préférée à une
    autre cible, 63 % ; capsule retirée dès sa naissance (même tirage aléatoire), 38 % : c'était sa présence. Kla'ed
    éjecte le plus (61 capsules pour 101 élites ; Nautolan 44 pour 58, Nairan 19 pour 36). Corrigé (portée de tir
    seulement, pas de but pour l'IA de bataille), 72 parties : Kla'ed 52 %, Nairan 40 %, Nautolan 50 %, 4 nuls, médiane
    38 min (avant E : 44, 46 et 50 %, 5 nuls, 39 min) ; graines 1 à 6 : 46, 38 et 54 %, 3 nuls, 41 min (référence : 46,
    42 et 54 %, 2 nuls, 40 min). Les parties finissent comme avant ; l'IA n'envoie ni ne compte les capsules.
  - Ouvert : une capsule déplacée par le joueur repart vers son refuge dès qu'elle est inactive (pas de « reste là ») ;
    la carte de la réserve ne montre pas le rang 2 qu'un équipage donnera (les équipages ne vont pas dans l'instantané) ;
    l'IA ne protège ni ne chasse les capsules exprès.
- Bombarder une zone (2026-12-02, à la demande de l'utilisateur ; branche `artillerie-zone`) : l'Artillerie pilonne un point,
  vu ou non, sans recharge à attendre. Tranché par l'utilisateur : tir à l'aveugle permis, pas de tir ami, portée de zone 1 300.
  - Ordre `Command.Bombard(ids, X, Y, Queued)` (`OrderType.Bombard`, à la fin de l'énumération), réservé aux vaisseaux dont une
    arme a une portée de zone : la donnée est dans l'arme (`WeaponDef.AreaRange`, 1 300 pour l'obus de siège, dont le canon
    tire à 950 ; `ShipDef.AreaRange` pour le vaisseau). L'hôte vérifie : vaisseaux à soi, au moins un qui bombarde, sinon « Aucun
    vaisseau de la sélection ne bombarde de zone » ; point fini, ramené sur la carte. Les autres d'une sélection mêlée gardent ce
    qu'ils faisaient ; Maj : en file. Comme une patrouille, l'ordre ne finit jamais seul : un ordre en file derrière lui n'arrive pas.
  - Comportement (`Movement.UpdateShip`) : au-delà de sa portée de zone, l'artillerie s'approche jusqu'à 20 en deçà
    (`BombardRoom`, 1 280 à 1 300) puis tient, canon vers le point ; elle tire sur le point à chaque recharge de son arme
    (`Combat.UpdateWeapons`) jusqu'à un autre ordre, et ne choisit aucune cible pendant ce temps (`UpdateTargeting`). Tir de
    barrage, rangs, Salves et trait de race passent par `DamageMult` et `Reload` comme au tir normal. Le Brouillage raccourcit aussi
    la portée de zone (`Combat.AreaReach`), comme celle du canon.
  - Imprécision (`Combat.Impact`) : l'impact est tiré uniformément dans un disque de rayon 0,155 × la distance du tireur au point
    (racine d'un tirage pour le rayon), par le générateur du monde : 0 à bout portant, 147 à 950, 201 à 1 300.
  - L'obus : le projectile existant, lancé vers un point au sol (`Projectile.Blast`, `Gx`, `Gy`, sans cible), droit, à la vitesse de
    l'arme (380 : 3,4 s de vol à 1 300). Choisi plutôt que les frappes (`World.Strikes`) : on le voit voler comme les autres obus de
    siège, il garde leur son, leur sprite, leurs instantanés (les obus déjà envoyés aux joueurs) et leur sauvegarde, et la défense
    ponctuelle l'abat sans code à part : pour elle, une menace qui tombe à sa portée (`Combat.Threat`). Une ceinture d'astéroïdes
    l'arrête comme tout obus ; un puits ne le dévie pas (`Terrains.Update`), il tombe où il a été tiré.
  - L'éclat (`Combat.Burst`) : à la fin du vol, `AbilitySystem.Land` d'une frappe `StrikeKind.Shell` de rayon 70 (même mesure que
    la frappe orbitale : la coque dans le rayon), qui ne passe jamais par `World.Strikes`. Chaque ennemi prend les dégâts de l'arme
    avec ses multiplicateurs de taille (`Strike.Mult`, 1 pour les autres frappes, dont les parties ne changent pas) : ×2,5 sur un
    bâtiment, ×0,5 sur un moyen, ×0,1 sur un petit. Pas de tir ami. L'expérience va au tireur (`Veterans`).
  - Vision : l'événement `StrikeLanded` d'un obus part vers l'équipe du tireur, même dans le brouillard, et vers qui voit le point
    (`Snapshot.Tells`) ; aucun `Hit` : ni barres ni rien des cibles invisibles. La vue locale fait de même (`BattleScreen.InSight`) ;
    l'éclat d'un obus des siens dans le brouillard se voit au-dessus du voile (éclair et anneau ambrés).
  - Interface : bouton « Bombarder une zone (T) » sous Patrouille et Garder quand la sélection contient de l'artillerie ; touche T,
    à côté de R (patrouille), F (attaque-mouvement) et G (garder), B étant la production (`Bindings.Bombard`, reconfigurable).
    En visée : la portée de zone de chaque artillerie sélectionnée, depuis la plus proche le cercle pointillé de l'imprécision à
    cette distance (`Draw.DashedRing`), le rayon d'explosion, et au-delà de 1 300 une ligne et « hors de portée : elle
    s'approchera ». Clic gauche (Maj : en file, garde la visée), clic droit ou Échap annulent, la minicarte vise aussi. Pendant
    l'ordre, pour les siens sélectionnés : ligne rouge et cercle pointillé de l'imprécision sur la zone. État « Bombardement »,
    compté « Au combat ». Aide des commandes, codex de l'Artillerie (section « Ordre », chiffres tirés des données), une phrase
    à l'étape « Ordres » du didacticiel (où l'ordre fait aussi l'étape) ; textes anglais.
  - IA (`Ai.Siege`) : en siège, la défense qu'elle vise (la plus proche connue), si son camp ne la voit plus et qu'elle est dans sa
    portée de zone, elle la bombarde à l'aveugle là où elle l'a vue ; en vue, elle reprend sa place et tire comme avant. Rien que
    son camp n'ait vu. Sonde jetée (graines 101, six duels) : 3 à 17 ordres par partie, 5 à 72 obus, la moitié des éclats sur un
    bâtiment, une partie abattue par les corvettes.
  - Réseau et fichiers : commandes 7 (étiquette 34), instantanés de bataille 19 (l'ordre et l'éclat), protocole 25. Rediffusions :
    les commandes 3 à 6 se lisent encore ; une rediffusion d'avant où une IA assiège peut ne plus rejouer la même bataille et le
    dit (condensat). Sauvegardes : `StateWire` garde l'ordre et les obus en vol ; une sauvegarde d'avant se lit sans (`BattleSaveTests`).
  - Tests : `BombardTests` (seule l'artillerie, 1 300 ; imprécision qui grandit avec la distance, même graine même tirage ; éclat sur
    les ennemis, ×2,5 sur un laboratoire, ×0,5 sur un moyen, rien aux siens ni aux alliés, expérience ; tir dans le brouillard et
    ce qu'en voient les trois camps ; approche jusqu'à 1 300 puis tenue ; fin sur Stop et sur un déplacement, file avec Maj ;
    refus sans arme de zone, vaisseau d'autrui, point invalide, sélection mêlée ; IA qui bombarde une plateforme connue mais
    invisible puis reprend sa place une fois en vue ; fil champ par champ ; rediffusion fidèle), `BattleSaveTests`, `CommandsTests`,
    `FuzzTests`. `--bombard[=aim]` (README) : trois artilleries à 1 260 de la station ennemie dans le brouillard ; captures en
    1280 × 800 de la visée et d'un bombardement en cours.
  - Mesures, avant (6d538c1) → après, mêmes binaires de test que la suite :
    - Équilibre (`BALANCE=1 SEEDS=12`, 72 parties) : Kla'ed 46 → 42 %, Nairan 50 → 56 %, Nautolan 52 → 52 %, nuls 1 → 0,
      médiane 34 → 36 min ; 59 parties sur 72 changent, l'écart reste dans le bruit de 48 parties par race (±7 points).
      Artillerie construite 1 485 → 1 462. La référence citée à l'ouverture du chantier (52, 40 et 50 %, 4 nuls, 38 min, « Équipage rescapé ») ne se retrouve pas sur
      6d538c1, après « Personnalité de l'IA de campagne dans ses batailles » : remesurée là.
    - Modes (`--filter ModeBalance`, défaut) : assaut, convoi, zones et survie identiques partie par partie (le siège n'existe pas
      en assaut) : défense 20, attaque 4 sur 24. Changent les modes où l'IA assiège : attrition 8 parties sur 24 (Kla'ed 12, Nairan
      4, Nautolan 8 avant comme après), régicide 12 sur 12 (Nairan 4 → 2, Kla'ed 3 → 6, Nautolan 5 → 4), chasse au Colosse 2 sur 24.
    - Rangs (`VETERANS=1`, 18 escarmouches) : Artillerie rang 1 ou plus 52,2 → 55,8 %, élite 12,7 → 13 % (362 → 355 construites) ;
      élites toutes classes 2,3 → 2,4 %. (Les 48 % et 11 % de « Rangs de bataille » dataient d'avant les doctrines d'élite.)
  - Ouvert : le Brouillage raccourcit aussi la portée de zone, choix fait ici pour rester comme le canon, à confirmer ; une
    Provocation n'arrache pas une artillerie à son bombardement ; l'IA ne bombarde que la défense de son siège, jamais une flotte
    ni en assaut (où elle n'assiège pas) ; un ordre en file derrière un bombardement n'arrive jamais, comme derrière une
    patrouille ; l'obus des siens disparaît sous le voile du brouillard, seul son éclat s'y voit ; la capture de l'éclat dépend de
    la cadence de la machine (`--frames` à ajuster : 70 à une quinzaine d'images par seconde).
- Puits gravitationnel (2026-12-04, à la demande de l'utilisateur ; branche `puits`) : l'effet « faisait très arcade ».
  Atelier « Puits gravitationnel » sur Claude Design (https://claude.ai/artifact/22uLuaSqr6dUL2NHNMUskJ) : le puits actuel et
  quatre pistes (Lentille, Disque, Courants, Voile), toutes tirées d'un seul shader dont les poids se règlent. L'utilisateur a
  choisi D, Courants, aux réglages de départ : lentille 0,25, torsion 0,2, voile 0,3, lisière 0,3, cœur 1, teinte bleue.
  - Rendu : plus de halo, de disque noir ni d'arcs (le calque `terrain` et `PaintTerrainLive` sont retirés). Chaque puits a un
    `Sprite2D` sur son carré, avec `WellShader`. Le shader relit l'écran (`hint_screen_texture`) : il courbe un peu la lumière
    du fond vers le cœur et la tourne, fait frémir la lisière, assombrit et rougit vers le centre. Puis il pose des filets de
    poussière qui spiralent vers un cœur noir cerclé d'un fil de lumière. Le zoom se déduit du carré lui-même (dérivées de `UV`
    et de `SCREEN_UV`) : rien n'est réglé à chaque image, et le processeur n'a plus rien à faire par image (l'ancien calque se
    redessinait à chaque image). Le bruit se lit dans une texture de 256 px en demi-flottants (`WellNoise`, 32 × 32 cellules
    qui se répètent), deux tranches par lecture. La simulation ne change pas : rediffusions, instantanés et protocole sont
    intacts. La minicarte garde ses deux cercles.
  - Mesures : `--start=stress --terrain=dense --zoom=1.6 --at=3841,1026 --measure`, un puits qui remplit l'écran (le pire cas),
    Intel HD 620, 500 à 600 images par série. La machine était chargée par d'autres sessions (charge de 19 à 23 pour 4 cœurs) :
    les chiffres sont bruités, à refaire machine au repos.

    | Version | GPU par image (ms) |
    |---|---|
    | Ancien puits | 2,86 / 3,02 |
    | Premier portage (bruit calculé par hachage) | 7,79 / 8,30 |
    | Bruit en texture, frémissement calculé sur le bord seul | 6,13 / 6,05 |
    | Et sans `atan` ni `pow`, anneau calculé près du cœur seul, sans mélange (retenu) | 5,75 / 5,64 |

    Diagnostic : sans puits à l'écran, environ 2,7 ms ; avec la seule copie de l'écran et une lecture sur le carré, 4,6 ms.
    L'essentiel du surcoût restant est donc du trafic mémoire (la copie de l'écran, le remplissage du carré), pas du calcul :
    c'est le prix de la lentille. Le temps d'image reste dicté par la simulation, côté processeur.
  - Pièges Godot : `return` est interdit dans `fragment()`. Le shader ne compile pas, et le puits n'est pas dessiné, sans que
    la compilation C# le signale (seul le journal du jeu affiche « SHADER ERROR »). `pow` d'une base négative et `smoothstep`
    inversé sont indéfinis.
  - Vérification : `dotnet build` du jeu sans avertissement. Captures sans fenêtre aux zooms 0,15, 0,7 et 1,6, et sous le
    brouillard de guerre.
- Placement des flottes (2026-12-04, demandé par l'utilisateur, choix faits avec lui sur une maquette jouable : canevas privé
  « Placement des flottes — formations par rôle », https://claude.ai/artifact/6aiCzmdVDLpDSiR41YtQWJ). Première partie :
  ce qui tient dans `Movement.Formation`, sans toucher aux commandes ni à l'état (`Sim/Formations.cs`).
  - Avant : un seul écart pour tous, le plus gros rayon × 2,4 (avec un Titan, 365 entre deux chasseurs) ; des rangées
    carrées ; les vaisseaux de guerre triés par robustesse, si bien que l'artillerie (650) tombait entre frégates et
    torpilleurs, en deuxième ou troisième rangée, serrée ; chaque place donnée par rang de robustesse, quelle que soit la
    position, d'où des vaisseaux qui traversaient la flotte pour la rejoindre.
  - Rangs, de l'avant vers l'arrière (`Formations.RankOf`) : lourds (le Rempart au centre, `Taunt`, puis les plus
    robustes) ; ligne, les soutiens glissés dans ses trous ; écran (corvettes, brouilleurs) étalé sur 1,25 fois la largeur
    du front ; artillerie (`AreaRange` > 0) à 330 au moins derrière le front, 150 entre deux coques (deux fois
    `Combat.ShellBlast` plus 10 : un obus n'en touche qu'une), en quinconce, rangées assez loin pour que la diagonale tienne
    aussi ; transporteurs au fond, à 300 au moins. Appareils en deux ailes, chacune prenant ceux de son côté, escadrilles
    ensemble ; éclaireurs 240 devant le front.
  - Écart propre à chaque coque (les deux rayons plus 26) ; front large plutôt que carré (1,9 fois la racine de la somme
    des carrés des largeurs, entre 420 et 1 600) ; une rangée pleine passe à la suivante.
  - Places : dans chaque rangée, celui qui est à gauche prend la place de gauche ; puis deux vaisseaux de même classe
    échangent leurs places quand la somme des carrés de leurs trajets baisse (8 passes au plus ; à 64 places au plus l'une
    de l'autre dans la liste de la classe, `Formations.Reach`).
  - Petit pas : un ordre à moins de 350 du centre de la flotte garde la direction où elle va (le groupe de l'ordre en cours,
    ou le dernier de la file avec Maj), sinon l'angle moyen des vaisseaux, au lieu de la retourner. Les vaisseaux ne pivotent
    pas à l'arrivée et gardent le cap de leur trajet.
  - Coques longues (Titan, Léviathan, Colosse) comptées à leur rayon : elles arrivent de biais, leur largeur réelle varie.
  - Ni commandes, ni instantanés, ni protocole changés : l'hôte calcule les places. Une rediffusion d'avant où une flotte se
    déplace peut ne plus rejouer la même bataille, et le dit (condensat).
  - Tests : `FormationTests` (artillerie en retrait et jamais deux pièces sous un obus, écart de chaque coque, rangée prise de
    son côté, aucun échange de places qui raccourcirait les trajets, éclaireurs devant et appareils sur les ailes, petit pas
    contre grand pas), tous en échec avec l'ancienne règle. `FleetTests` : le test du pas du plus lent prend des frégates au
    lieu d'éclaireurs, désormais devant.
  - Maquette : la démo de séparation gardait les coques à distance stricte et des vaisseaux restaient bloqués derrière une
    rangée formée ; avec les règles de `Movement.Separate` (chevauchement de 10 %, petits appareils au-dessus), plus aucun.
  - Didacticiel : il promettait que le rival laissait les deux voisins du joueur tranquilles, mais seules leurs garnisons
    l'en empêchaient, et par chance : avec les formations, le même rival défensif monte à 37 vaisseaux et prend Maru à
    16 minutes (`TutorialGalaxyTests`). Choix de l'utilisateur : une règle explicite, `TutorialGalaxy.Spares` ; dans le
    didacticiel seulement, le rival ne frappe jamais Orin ni Maru (`GalaxyAi` : ni frappe d'une flotte proche, ni cible
    d'offensive). Test : un rival renforcé de 12 croiseurs et 30 frégates frappe l'un d'eux en 20 minutes sans la règle,
    jamais avec.
  - `RelationsTests` : le test où les IA rallient des indépendants prend la graine 4 au lieu de 1. Sur les graines 1 à 8,
    les IA courtisent dans trois parties avant (1, 4, 6), dans une après (4), une ou deux fois chacune : la campagne entière
    diverge dès qu'une bataille tourne autrement.
  - Mesures entre IA (`BALANCE=1 SEEDS=18`, 108 parties de difficulté normale, c8db4ee contre cette branche) : Kla'ed
    43 → 47 %, Nairan 51 → 61 %, Nautolan 54 → 42 %, nuls 1 → 0, médiane 37 min des deux côtés (11-59 → 17-54 min).
    Face à face, Nairan contre Nautolan 16-20 → 21-15. Par blocs de six graines, les Nairan gagnent 19, 8 puis 17 parties
    sur 24 (avant 13, 14, 10) ; sur 36 parties seulement (graines 1 à 6), l'écart paraissait deux fois plus grand (79 et
    29 %). Une erreur type vaut 6 points par race : l'écart est d'une à deux, dans le même sens sur deux blocs sur trois.
  - Performance (machine prise par une autre session, charge 11 à 18 : mesures alternées, ordres de grandeur seulement).
    En jeu, rien de visible : le placement ne se calcule qu'à l'ordre donné, et le poste « ia » du banc `PERF=1` (l'IA de
    bataille donne les siens) reste sous 0,03 ms par pas, 0,08 sur la bataille de mesure, avant comme après. Les temps par
    pas bougent de −32 à +25 % selon le monde, mais ce sont d'autres batailles (états différents), pas le coût du code.
    Un ordre à une très grande flotte (test temporaire, sept tirages, médianes) : 100 vaisseaux mêlés 0,3 → 0,8 ms ;
    1 000 mêlés 3,4 → 55 ms d'abord, d'où deux changements : les échanges de places se cherchent classe par classe (mêmes
    places au millième près, 21 ms), puis à 64 places au plus dans la liste de la classe (`Formations.Reach` : 10 ms ;
    1 000 frégates, 35-90 → environ 20 ms ; rien ne change pour une classe de 65 vaisseaux ou moins). Avec la portée, les
    108 parties entre IA finissent toutes de même, et cinq mondes du banc `PERF=1` sur six aboutissent au même état ; seul
    le bac à sable plein, où les IA ordonnent plus de 65 vaisseaux d'une classe, diverge.
  - `FuzzTests.Battle_saves` a échoué deux fois dans la suite complète, sur sa limite d'une seconde par lecture (2,5 s deux
    fois de suite), la machine chargée ; il passe seul, cinq fois de chaque côté. Ses lectures ne sont pas plus lentes
    (800 mondes forgés, sonde temporaire) : pire 351 → 240 ms, 99e centile 179 → 112 ms. Fragilité d'avant : la suite
    lance ses classes en parallèle, et sous forte charge une lecture de 0,3 s passe la seconde.
  - Vérification, après fusion de `dev` : suite complète (996 tests ; `Battle_saves` à part, voir plus haut), `dotnet build`
    du jeu sans avertissement, `lang.py --check` à 0 (aucun texte nouveau).
  - Ouvert, choix de l'utilisateur : rééquilibrer les races après la deuxième partie, qui changera encore les batailles.
  - Reste (deuxième partie, à faire valider) : arrivée ensemble (une allure par vaisseau, donc un champ d'état), clic droit
    glissé pour tracer le front avec l'aperçu des places (commandes, protocole, `en.po`), formes Coin et Cercle.
- Capacités, deuxième partie (2026-12-07, à la demande de l'utilisateur ; branche `capacites2`) : neuf effets réglés dans
  l'atelier du même nom (https://claude.ai/artifact/Jy9BGgAB4AgBK3GVYtV6FP) puis portés. Affichage seul : `Sim`, les
  rediffusions et le protocole ne changent pas.
  - Effets : frappe orbitale en pluie d'obus ; frappe de la lance stellaire en rai (zone, colonne, sol fondu) ; charge de
    la lance en voyants ; rayon spinal en échine, qui laisse des entailles dans les coques ; brouillage en neige ; essaim
    pondu par le porteur, qui se fane à l'échéance ; tourelle de campagne larguée, dépliée puis repliée ; spores en jet,
    dont la rouille part du point d'impact ; vaisseau amiral à couronne peinte.
  - Code : `BattleScreen.Strikes.cs` et `BattleScreen.Summons.cs`. Ils remplacent les anneaux, les traits et
    `DrawFlagships`. Shaders sur la grille du monde, rampe de chaleur à 8 pas tramée en Bayer.
  - Limites : la tourelle peut tirer de son emplacement pendant qu'elle vole ou se déplie, les règles n'ayant pas changé.
    Avec les réglages retenus (teinte 0, bord 0,1), la zone de la lance ne se lit que par les cellules qui scintillent
    sur son pourtour. Chaque obus orbital joue une explosion discrète. Le petit décompte de la lance, au-dessus de la
    zone, peut sortir de l'écran. La couronne rouge se lit mal sur une coque rouge.
  - Vérification : `dotnet build` sans avertissement, suite de 999 tests, `lang.py --check` à 0 (il ignore désormais les
    fragments de shader), captures sans écran des neuf effets sans erreur de shader. Ni joué ni écouté par
    l'utilisateur ; coût par image non mesuré. Après la fusion de `dev` : suite
    complète (1 031 tests), `dotnet build` sans avertissement, `lang.py --check` à 0, capture de la lance et du rayon
    spinal sur le fond J.
- Vaisseaux mercenaires (2026-12-11, demande de l'utilisateur ; choix : bataille et campagne, toutes les classes sauf uniques) : case « Mercenaires » dans l'onglet Vaisseaux (bataille) et dans le panneau de planète (campagne). Cochée, un clic engage au lieu de mettre en file : le vaisseau (l'escouade entière) arrive tout de suite, en réserve en bataille (`Structures.HireShip`), dans la flotte de la planète en campagne (`Galaxies.HireShip`, via `Deliver`, donc le point de ralliement joue). Prix : le prix de construction × `Structures.MercenaryPremium` (2,5). Pas de file, pas de chantier naval requis, mais la station du niveau de la classe. Exclus : lancés par hangar, classes à `Limit` (Titan, Léviathan, Colosse), héros. L'IA (Normale et Difficile) en engage : en bataille, battue (`defensive`) avec le chantier occupé et des crédits au-delà du prix × 1,25 hors épargne (`Ai.TryHire`) ; en campagne, pour une planète menacée qu'aucune flotte ne peut sauver à temps, jusqu'à 3 vaisseaux par réflexion, la classe la plus chère payable avec la même marge (`GalaxyAi.HireDefenders`). Équilibre de l'IA non remesuré. Le plafond de flotte de l'empire compte aussi les mercenaires (`OverCap`) ; en bataille de campagne on n'engage pas (le plafond compte les vaisseaux de l'empire sur le terrain ; sans cela l'IA le dépassait) ; en escarmouche il n'y a pas de plafond. Commandes 11 (`Command.HireShip` tag 36, `GalaxyCommand.HireShip` tag 25), protocole 31 ; aucun changement d'état ni de sauvegarde. Tests : `MercenaryShipTests`.
- Tourelles (2026-12-23, demande « bien plus de tourelles sur les hauts tiers, et plusieurs types de tourelles » ; branche `tourelles`, depuis `dev` ea9edea ; rien de fusionné). Existaient déjà : laser, canon à rafales (cinétique), essaim de missiles guidés, torpille, ion, rayon, faisceau, flak. Choix validés par l'utilisateur : (1) **même puissance, répartie** : la puissance totale d'un vaisseau ne change pas, elle est découpée en plus de tourelles plus petites (l'équilibre est censé rester, seuls l'allure et la destruction pièce par pièce changent) ; (2) trois types neufs : canon à rail, lance-torpilles, lance-roquettes lourd ; (3) vaisseaux touchés : Croiseur, Cuirassé, Titan, Léviathan, Colosse et Sentinelle ancienne (Frégate, Transporteur, Rempart et les petits ne changent pas).
  - Armes neuves (`Weapons`, `Units.cs`) : **canon à rail** (balle, un seul tir, 3 s, vitesse 1 500, ×0,15 sur les petits, ×0,9 moyens, ×1,2 grands, boucliers ×0,6, coque ×1,4 ; portée 450 à 720 et dégâts 13 à 24 selon le vaisseau) ; **lance-torpilles** (la torpille, en petit : portée 480, dégâts 15, 5 s) ; **lance-roquettes** (missile non guidé, rafale de 4 à 0,12 s d'écart, 6 dégâts, 4,5 s, portée 440, ×0,55 sur les petits (0,4 d'abord : voir « Puissance par taille »), ×0,7 sur les structures). Aucun `WeaponKind` neuf, aucune commande, protocole toujours 38 : le rail est « une balle seule à coque > bouclier » (`WeaponDef.IsRail`), la roquette « un missile qui ne guide pas » (`IsRocket`) ; le réseau reconnaît le rail à la vitesse de l'obus (`Weapons.RailRoundSpeed` = 1 200, les rafales vont à 800, la flak à 700 au plus), comme il reconnaît déjà la rafale.
  - Tourelles par vaisseau (légères + lourdes, avant → après) : Croiseur 3 → 6, Cuirassé 5 → 10, Titan 6 → 16, Léviathan 16 → 30, Colosse 11 → 26, Sentinelle 9 → 15. Chaque liste mêle au moins quatre sortes d'armes (le Titan au moins sept ; la Sentinelle s'en tient aux armes des antiques : rayons, faisceaux, lasers, ions, flak, ni rail ni roquettes ni torpilles). Les rayons lourds, les hangars, les boucliers et les réacteurs ne bougent pas. Les emplacements ont été posés en superposant chaque liste aux silhouettes des trois races (couverture de la coque ≥ 0,88, écart d'au moins la somme des rayons + 1) ; les sprites de coque dessinent leurs socles d'eux-mêmes depuis les emplacements.
  - Puissance (dégâts par seconde nominaux des tourelles, avant → après) : Croiseur 45,1 → +5 %, Cuirassé 77,7 → −2 %, Titan 120,5 → +1 %, Léviathan 349,2 → −1 %, Colosse 342,9 → +3 %, Sentinelle 216,2 → −2 %. Le total nominal tenait, mais ne suffisait pas : voir la suite.
  - **Puissance par taille de cible : seconde leçon.** Le rail ne fait que ×0,15 sur les petits et la roquette ×0,4 : contre les petits vaisseaux, qui sont presque tout ce que construisent les IA (bombardiers, éclaireurs, artillerie, frégates, chasseurs, corvettes), le Croiseur perdait 15 % et le Cuirassé 20 % (relevé avant → après, dégâts par seconde sans la flak, avec les multiplicateurs de taille ; les tourelles `PointDefense` sont écartées). Réglé : roquettes ×0,4 → ×0,55 sur les petits, ions du Cuirassé 8 → 10 de dégâts. Relevé final, petits / moyens / grands / structures, avant → après : Croiseur 15,0 / 36,8 / 33,7 / 33,7 → 14,7 / 34,6 / 36,2 / 31,2 ; Cuirassé 24,6 / 54,8 / 54,8 / 54,8 → 23,5 / 55,0 / 59,9 / 56,2 ; Titan 76,3 / 115,6 / 105,8 / 103,4 → 75,8 / 118,7 / 113,2 / 107,3 ; Léviathan 101,2 / 320,7 / 303,5 / 303,5 → 109,4 / 296,8 / 309,6 / 293,6 ; Colosse 95,0 / 320,0 / 320,0 / 320,0 → 87,7 / 317,8 / 334,5 / 324,1 ; Sentinelle 53,3 / 193,3 / 193,3 / 193,3 → 65,2 / 188,4 / 188,4 / 182,8 (petits +22 % : ses armes d'antiques n'ont pas les pénalités des petits ; laissé, vaisseau unique et rare). Pondéré par bouclier (rail ×0,6, ion ×2), le Croiseur perd 11 % sur les moyens (contre 0 pondéré par coque) : laissé. `TurretsTests` garde ces nombres à 12 % près (25 % pour la Sentinelle).
  - **Coque des tourelles : leçon du banc.** Une première version laissait chaque tourelle à 220 à 400 de coque (Titan : 14 tourelles légères à 250, soit 3 500 contre 1 200 avant ; jusqu'à deux fois le total d'avant) : `BALANCE=1 SEEDS=24` (144 parties, 96 par race, mêmes graines des deux côtés) donnait Kla'ed 36 %, Nairan 69 %, Nautolan 43 % contre 47, 56 et 45 % sur `dev` (le duel Nairan contre Kla'ed passait de 22 à 33 victoires sur 48 parties). La coque des tourelles légères vaut ensuite 1,15 fois le total d'avant, vaisseau par vaisseau (810, 1 035, 1 400, 3 740, 2 880, 1 890) : Kla'ed 50 %, Nairan 61 %, Nautolan 38 % (mieux, pas encore au niveau). Puis le réglage de la puissance par taille (ci-dessus) : **Kla'ed 50 %, Nairan 57 %, Nautolan 40 %**, 3 nuls, médiane 36 min (37 sur `dev`) ; par duel (victoires sur 48 parties, `dev` entre parenthèses) : Nairan contre Kla'ed 23 (22), Nairan contre Nautolan 32 (32), Kla'ed contre Nautolan 23 (19). L'écart-type est d'environ 5 points par race et de 7 pour la différence de deux mesures : l'écart le plus grand (Nautolan, −5) n'en vaut pas un. Sur 12 graines, la première version avait donné 44, 65 et 40 % contre 48, 54 et 46 % pour `dev`. Régicide entre IA (dix graines, Nairan contre Kla'ed, durée) : 32,5 min en moyenne sur `dev` (de 24,5 à 43,5), 35,3 avec la passe avant le réglage par taille (de 22,9 à 52,4), les Nairan, premier camp, gagnant 8 parties sur 10 contre 4 sur `dev` : non refait depuis le réglage. Pas mesuré : un banc plus long (36 graines), les niveaux d'IA, la campagne, le terrain.
  - Coût (`PERF=stress,high,sandbox PERF_SECONDS=40`, Release, deux processus en parallèle sur deux cœurs chacun, machine chargée par d'autres sessions ; mesuré sur la première version, la coque des tourelles ne change pas le coût) : bataille de mesure 2,16 → 2,77 ms par pas (+28 %, entités 1 199 → 1 451), deux flottes au plafond Élevé 2,15 → 2,56 ms (+19 %, 1 376 → 1 668), bac à sable 5,48 → 6,05 ms (+10 %, 2 354 → 2 564 ; la limite de 2 857 entités est atteinte des deux côtés). Le pas de simulation dure 33 ms ; le ciblage est la part qui monte (0,77 → 1,08 ms en bataille de mesure). Le Léviathan passe d'environ 27 à 44 pièces, le Titan de 12 à 25, le Colosse de 21 à 34. Les images par seconde n'ont pas été mesurées.
  - Rendu : deux tourelles dessinées (`Gun.Rail` : deux longs rails sur un bloc condensateur à interstice cyan ; `Gun.Rocket` : deux gros tubes dans un berceau, ogives allumées), choisies par `GunOf` ; noms `WeaponName` (« canon à rail », « lance-roquettes ») et leurs traductions anglaises (railgun, rocket launcher) ; descriptions du Codex des quatre classes dont le texte citait leurs armes mises à jour ; l'obus du rail se dessine long, fin et pâle (`IsRailRound`). Son neuf `Sound.Rail` (synthèse, −12 dB, un tir au plus toutes les 120 ms) : mesuré à −44,9 LUFS sur ses 100 ms les plus fortes (rafale −45,4, torpille −42,7, ion −40,5, missile −39,1, balle −51,7) ; **pas écouté**, le niveau est un choix par les chiffres (`QuietAfar` ne le range pas parmi les sons coupés de loin). Vu à l'écran (galerie gamescope 1920×1080, sans HUD) : Croiseur Kla'ed et Nautolan, Cuirassé Nairan, Titan des trois races, Léviathan, Colosse et Sentinelle Nairan : toutes les tourelles sur la coque, sans chevauchement visible. Pas vu à l'écran : le Léviathan, le Colosse et la Sentinelle Kla'ed et Nautolan (seulement par la superposition), aucun tir en bataille (le rail, la roquette et leurs bruits) ; la roquette ressemble en vol à un missile de l'essaim (même sprite à 0,6).
  - Tests : `TurretsTests` (nombre et variété par vaisseau, puissance entre 0,93 et 1,1 fois celle d'avant, coque des tourelles légères entre 1 et 1,25 fois celle d'avant, puissance par taille à 12 % près, aucune pièce qui en recouvre une autre sur les six vaisseaux, les trois sortes neuves portées par des gros vaisseaux, un Léviathan qui tire un obus de rail, une torpille et une roquette non guidée), `ShotCueTests` (le rail est le seul obus à dépasser 1 200). Tests dont les dispositions ou le hasard ont changé : `HardpointsTests` (six tourelles au Croiseur), `FixtureTests` (vaisseaux de la version web : Croiseur, Cuirassé et Titan ne comparent plus que leurs pièces hors tourelles, ensemble `Reslotted`), `WeaponsTests` (le test de rafale vise un Titan sans hangar, celui de l'essaim un chasseur qui reste en place), `EliteDoctrineTests.Volleys_fire_more_often` (la cible passe du Titan au Rempart : les chasseurs du hangar du Titan abattaient le vaisseau à torpilles), `RegicideTests.Between_AIs_it_ends` (limite de 45 à 60 min : sur `dev` la plus longue des dix graines finit à 43,5 min, avec la passe à 52,4 ; la partie est lente, pas bloquée). Cause commune de ces fragilités : chaque pièce tire un nombre au hasard à sa création (`AddHardpoints`), donc plus de pièces décale tout le flux aléatoire de la partie. Suite complète en Release : 1 322 réussis, jeu sans avertissement, `lang.py --check` à 0 (le script ignore « lance-roquettes », à trait d'union : ajouté à la main).
  - Compatibilité : aucun numéro de protocole ne change (comme pour les passes d'équilibre précédentes). Un hôte d'une autre version enverrait des tourelles que les socles dessinés par le client (depuis ses propres emplacements) ne suivent pas : cosmétique seulement. Non essayé : recharger une sauvegarde de bataille faite avant cette passe.
  - Reste : le goût (dix tourelles qui meurent une à une, le bruit du rail, la roquette) est à juger au jeu ; l'IA ne connaît pas les armes neuves autrement que par leurs multiplicateurs (`Counters`) ; le Croiseur a six tourelles à 135 de coque (810 en tout), à vérifier en bataille ; la Sentinelle frappe les petits 22 % plus fort qu'avant ; la Frégate, le Transporteur et le Rempart sont restés comme avant (un joueur qui les compare aux grands verra l'écart).
- Collisions et éperonnage (2026-12-26, demandes « détecter aussi les collisions, quand un vaisseau n'a plus de tourelles il devient l'arme » et « deux Titans face à face qui se rentrent l'un dans l'autre » ; branche `collisions`, partie de `dev` d5afd1f).
  - Cause du recouvrement : une coque est dessinée 2,5 rayons de long, mais la capsule des coques longues s'arrêtait à 2 rayons. Deux Titans proue à proue se tenaient à 296 de centre à centre pour 380 de long, soit 84 de coque l'une dans l'autre. `Entity.Bow` donne la proue dessinée (1,25 rayon) à la séparation seule ; la portée, les impacts et le clic gardent `Worlds.Gap`. Distance mesurée après : 372. Les coques rondes gardent leur cercle : il correspond à leur largeur moyenne (mesurée sur les sprites).
  - Géométrie (`Collisions.cs`) : points les plus proches de deux quilles par le calcul exact, plus par trois projections ; une coque longue poussée hors de son milieu pivote (`Swing`), au plus 0,02 radian par pas, donc deux Titans décalés glissent l'un le long de l'autre.
  - Contournement (`Movement.Skirt`) : un grand vaisseau contourne la première grande coque en travers de sa route, du côté où il passe déjà, à tribord s'ils arrivent de front. Il ignore ce vers quoi il va et sa propre flotte. Deux Titans qui se croisent passent à 151 l'un de l'autre, sans choc.
  - Chocs (`Collisions.Hit`), entre ennemis seulement : chacun perd `Crush` 0,007 × masse partagée (rayon²) × vitesse de rapprochement, et la vitesse avec ; le plus léger est jeté de côté. Sous 30 de rapprochement (`Rub`), rien. Deux Titans lancés de front : environ 2 700 chacun. Un vaisseau ne donne jamais plus que ce qui lui reste, ni plus qu'il n'en faut pour briser l'autre. Un bâtiment ne prend de dégâts que d'un éperonneur : les vaisseaux ordinaires les frôlent en les longeant.
  - Éperonnage (`Movement.Prey`, `Ram`) : `Entity.Guns` compte les tourelles armées encore debout (avec les hangars, pour le Transporteur). À zéro, le vaisseau fonce sur sa cible sans freiner, vitesse et poussée doublées (comme la postcombustion, qui ne s'y ajoute pas), et continue d'écraser tant qu'il pousse. Il ne vise pas les appareils, qu'il survole. L'ordre de déplacement et les postures Tenir et Passive l'en empêchent ; un ordre d'attaque l'emporte sur la posture. Un vaisseau amiral du régicide et le transporteur du convoi ne le font que sur ordre d'attaque. L'IA ne replie plus un vaisseau sans tourelles : elles ne repoussent pas en bataille. Les héros éperonnent comme les autres.
  - Vue : étincelles, feu et secousse au choc (`BattleScreen.Clash`), deux chevrons orange près des barres du vaisseau qui éperonne, « Éperonne l'ennemi » dans le panneau ; paragraphe dans l'aide, astuce de chargement, traductions.
  - Réseau : protocole 41, instantanés de bataille 23 (`Collided`, bit d'éperonnage dans l'octet de posture). 40 et 22 ont servi à la préversion du port franc, retirée. Une sauvegarde de bataille d'avant se lit : ses vaisseaux n'ont pas de compte de tourelles et n'éperonnent pas. Une rediffusion d'avant ne rejoue pas la même bataille, et le dit.
  - Équilibre, 114 escarmouches entre IA de chaque côté (graines 1 à 19, 76 par race), avant → après : Kla'ed 54 → 57 %, Nairan 47 → 49 %, Nautolan 49 → 45 %, dans le bruit (± 6 points) ; durée médiane 34 à 35 → 36 min. Près de la moitié des vaisseaux à tourelles finissent en éperonneurs et quatre sur cinq touchent, surtout des Frégates et des Croiseurs. Mesuré juste avant le dernier resserrage des boucles, qui ne change que la place des grosses coques lue au début du pas.
  - Coût (`PERF=stress,sandbox`, deux versions côte à côte, deux passages) : bataille de mesure 3,54 → 3,67 ms par pas, bac à sable plein 5,57 → 6,00 (contournement et séparation).
  - Reste : à juger au jeu, surtout la force des chocs (`Crush`) et la fréquence des Frégates qui se jettent dès leur unique tourelle perdue. Les modes autres que l'escarmouche n'ont pas été remesurés.
- Rayon spinal dans l'axe de la coque (2026-12-26, demande de l'utilisateur : « tirer dans une direction alors que le vaisseau pivote, ça fait bizarre » ; branche `rayon-spinal`, depuis `dev` f9de6d7).
  - Avant : la ligne était figée au clic, depuis le centre du Titan, qui continuait d'avancer et de tourner pendant les 2 s de charge. Le rayon était dessiné depuis la proue, parallèle à cette ligne : il pouvait sortir de travers, et à côté de la zone qui blesse.
  - Règle : le Titan freine et amène sa proue sur le point visé (`Movement.UpdateShip`) ; la ligne suit la quille à chaque pas (`AbilitySystem.Carry`, `Strike.Heading`). Le tir part après 2 s de charge, ou dès que la proue est sur l'axe si le virage est plus long (0,3 rad/s : environ 5 s pour un quart de tour). La coque garde ensuite son cap 0,8 s, le temps que le rayon s'éteigne (`Abilities.SpinalHold`), puis l'ordre en cours reprend. Un Titan détruit pendant la charge ne tire plus.
  - Piloté à la main : le tir part après 2 s là où pointe la proue ; la barre est bloquée pendant les 0,8 s du tir.
  - Tir automatique et IA : seulement sur une cible que la proue peut atteindre pendant la charge (0,6 rad de chaque côté), donc toujours 2 s d'avertissement.
  - Compatibilité : ni commande, ni instantané, ni protocole ne changent ; un client réseau, à qui l'auteur du tir n'est pas envoyé, retrouve le Titan à l'origine de la ligne (`SpinalOf`). Une sauvegarde faite avant se lit : un rayon déjà en charge y garde sa ligne fixe. Une rediffusion d'avant où un Titan tire peut diverger, et le dit.
  - Mesuré (48 combats, un Titan, 3 Croiseurs et 4 Frégates contre 3 Cuirassés, 4 Croiseurs et 8 Frégates, mêmes graines avant et après) : 21 victoires contre 18, écart dans le bruit ; 2,96 tirs par combat contre 3,00 ; 1,36 vaisseau touché par rayon contre 1,19.
  - Avec les collisions (fusionnées juste avant) : un Titan qui charge n'éperonne pas, il s'arrête comme les autres. Poussé pendant qu'il vise, il ramène sa proue : le tir part toujours, au plus tard en 8,2 s pour un quart de tour sous deux Titans éperonneurs, contre 5,2 s sans gêne (24 cas mesurés).
  - Vérification : quatre tests dans `AbilitiesTests`, capture sans écran d'un tir à 63° de la proue. Pas essayé en réseau ni en pilotage manuel à l'écran.
- Éperonneur et effets de collision (2026-12-26, demande « améliorer les effets de collisions et ajouter le vaisseau "rammer", qui fonce exclusivement sur les autres » ; branche `collisions`, reprise depuis `dev` 5a8e2e0).
  - Classe `ShipClass.Rammer` (« Éperonneur », la dernière de l'énumération, pour que les autres gardent leur numéro) : moyen, coque 1 000, bouclier 300, vitesse 95, 1 000 crédits (1 250 depuis la fusion de `tiers-longs`), 24 s, station de niveau 2, aucune arme, capacité Surcharge. `ShipDef.Prow` (1,4) dit qu'il est fait pour éperonner : il naît avec `Guns` à 0 et suit donc les règles de l'éperonnage déjà en place (`Movement.Prey`, `Ram`), posture et ordres compris.
  - Proue (`Collisions.Prow`) : à moins de 60° de son cap, il donne 1,4 fois le choc et en reçoit 1,4 fois moins ; de flanc ou de poupe, rien de plus qu'un autre. Deux Éperonneurs proue à proue s'annulent. `Collided.Damage` est désormais ce que perd le plus touché des deux.
  - Visée (`Movement.Ram`), pour tous les éperonneurs : l'avance sur la cible se compte à la vitesse de rapprochement. Comptée sur la seule vitesse de l'éperonneur, deux d'entre eux proue à proue se visaient trop loin et s'évitaient.
  - Piloté à la main, un vaisseau sans arme charge moteurs à fond tant que le tir est tenu.
  - IA : il préfère les grosses coques et ignore les appareils (`Combat.RamEffect`). Poids 0,8 en bataille, +1 dès deux grosses coques vues ; la Difficile le pondère par la part de grosses et de petites coques. Présent en campagne (poids 1), dans l'attrition à partir de la vague 3 et dans la vitrine. `Counters` lui prête une puissance fixe et tient ses moyennes sur les classes armées : les affrontements des autres classes n'ont pas bougé.
  - Équilibre (banc hors dépôt : un quart d'une flotte de 21 600 crédits remplacé par la classe, 18 combats, écart de valeur restante en part du budget, avec la visée corrigée) : Éperonneur +0,25 contre une flotte mélangée, −0,26 contre une légère, +0,10 contre une lourde, soit +0,03 en moyenne. À titre de comparaison : Frégate +0,18, Torpilleur +0,13, Croiseur +0,01, Rempart −0,03. Une première version (900 crédits, coque 1 300, proue 1,5) donnait +0,43. Six combats par case : le seul correctif de visée a déplacé une case de 0,36 à 0,25, les écarts d'un dixième ne disent donc rien. L'IA et la campagne n'ont pas été remesurées avec cette classe.
  - Vue (`BattleScreen.Clash.cs`, déplacé de `BattleScreen.cs`) : étincelles le long de la ligne où les coques glissent, plaques arrachées à la couleur de la race, entaille rougeoyante qui refroidit dans la coque, coque qui roule sous le coup, front de choc, secousse selon la force. Pendant la charge : proue chauffée au rouge, onde d'étrave, tuyères et panaches allongés, braises. En effets légers ou quand l'écran est chargé, moins d'étincelles et pas de plaques.
  - Son : `Sound.Crash` (métal ralenti, craquement, plainte de la coque) pour les chocs forts ; les autres gardent `Sound.Hit`.
  - Coques : une par race dans `ShipForge.Rammer` (coin à défenses des Kla'ed, hache des Nairan, tête de marteau des Nautolan, trident des Errants).
  - Réseau : protocole 42, instantanés de bataille 24. Une bataille sauvegardée avant se lit ; une rediffusion d'avant peut diverger, et le dit.
  - `AiTests.Counters_what_it_has_seen…` : le seuil passe de +0,1 à +0,08, et les tirages de 2 000 à 10 000. Les poids donnent +0,105 de frégates (+0,107 avant l'Éperonneur) : l'ancien seuil ne tenait qu'au hasard du tirage.
  - Vérification : suite complète, 1 378 tests réussis ; `FuzzTests.Battle_saves` a dépassé sa limite d'une seconde par lecture pendant la suite (2,0 s, machine très chargée, fragilité déjà notée plus haut) et passe trois fois sur trois lancé seul. Jeu et relais compilés sans avertissement, `lang.py --check` à 0. Captures sans écran d'une charge sur un Titan, d'une charge sur un Croiseur et de deux Éperonneurs proue à proue, sans erreur dans les journaux.
  - Reste : à jouer et à écouter. Un vaisseau qui touche la poupe d'un Titan par le côté mord encore d'environ 14 dans ses nacelles arrière, la capsule n'ayant qu'une largeur.
- Bonus de dégâts dans l'éperonnage (2026-12-26, demande de l'utilisateur ; branche `collisions`, depuis `dev` ed0e9ef) : un vaisseau qui éperonne frappe avec le multiplicateur de ses armes (`Combat.DamageMult` : trait de race, recherche d'armement, rang de vétéran, héros, aura de commandement, capacités de dégâts). Vaut pour l'Éperonneur et pour tout vaisseau sans plus une tourelle.
  - Ce qu'il encaisse ne change pas, et un vaisseau qui heurte sans éperonner n'a aucun bonus (`Collisions.Bonus`).
  - Non compris : les doctrines d'élite (Duelliste ne vise que les petits vaisseaux, que l'éperonneur survole ; Salves est une cadence).
  - Banc de l'Éperonneur (le même que ci-dessus) : +0,36 contre une flotte mélangée, −0,18 contre une légère, +0,08 contre une lourde, soit +0,09 en moyenne contre +0,03 avant ; Frégate +0,17, Croiseur −0,02. Fiche inchangée.
  - Non mesuré : l'équilibre des races, alors que les Kla'ed (+22 %) y gagnent le plus. Ni protocole ni instantané ne changent ; une rediffusion d'avant peut diverger, et le dit.
  - Vérification : suite complète, 1 380 tests réussis ; `FuzzTests.Battle_saves` a de nouveau touché sa limite d'une seconde sous forte charge (1,0 s) et passe trois fois sur trois lancé seul. Jeu et relais compilés sans avertissement.
- L'issue annoncée compte les Éperonneurs (2026-12-26, demande de l'utilisateur ; branche `collisions`, depuis `dev` 40f62a9). `Battle.Power` n'additionnait que les armes et les hangars : un Éperonneur y valait zéro dégât, et l'invite d'une bataille de campagne se trompait de vainqueur. Les choix de l'IA n'étaient pas touchés, elle compare des valeurs de flotte (`FleetStrength`).
  - Règle : un vaisseau fait pour éperonner compte pour `RamRate` 15 dégâts par seconde, fois ses bonus de dégâts, fois `Combat.RamEffect` selon la taille de la cible (rien contre les petits) ; contre une structure, `RamFixed` 0,2.
  - Calage (outil hors dépôt) : 600 batailles entre flottes au hasard, un camp ayant de 30 à 100 % d'Éperonneurs, 200 assauts de station, 300 batailles témoins sans Éperonneur, toutes résolues comme en campagne. Écart logarithmique moyen entre l'annonce et l'issue : 0,861 avant, 0,425 après, 0,341 pour les témoins (0,693 au hasard). Assauts de station : 0,300 avant, 0,282 après.
  - Part des batailles gagnées par l'attaquant selon le mot affiché, avant → après (témoins) : victoire presque certaine 78 → 100 % (99), favorable 78 → 81 % (90), égale 57 → 54 % (50), défavorable 33 → 31 % (24), défaite presque certaine 22 → 5 % (2).
  - Non compté : un vaisseau armé qui finit par éperonner, faute de tourelles.
  - Contrôle du code livré sur 300 batailles neuves : écart 0,426 pour 200 batailles avec Éperonneurs (victoire presque certaine 98 %, défaite presque certaine 9 % sur 47 batailles) ; 0,377 pour 100 assauts de station, tous les mots dans l'ordre. L'annonce reste donc un peu moins sûre avec des Éperonneurs qu'avec des vaisseaux armés.
  - Vérification : suite complète, 1 381 tests réussis, un échec, `FuzzTests.Battle_saves`, sur sa limite d'une seconde (1,4 s) ; relancé seul, il passe une fois sur trois, sous une charge de 67 pour 4 cœurs. `Battle.Power` n'est appelé ni par la lecture d'une sauvegarde ni par un pas de bataille, et ce test est passé sur GitHub à 40f62a9. Jeu compilé sans avertissement.
- Compétences propres à trois vaisseaux (2026-12-27, demande « améliorer les compétences et les menus en jeu »). Corvette, Artillerie et Éperonneur partageaient les leurs avec d'autres coques.
  - Corvette, Salve → Leurres : détruit en vol torpilles, missiles et obus ennemis à 380 ou moins (24 s). Artillerie, Tir de barrage → Tir de saturation : six obus à 40 % de puissance dans un cercle de 200, visé à 950 au plus (40 s) ; la défense antimissile peut les arrêter. Éperonneur, Surcharge → Charge blindée : 6 s, dégâts reçus −30 %, chocs +25 % (35 s).
  - Chaque compétence se garde à la main, une par une (`FactionState.ManualAbilities`, commande `SetManualAbilities`, un bit par compétence, bits inconnus refusés). Les IA ne changent pas de réglage.
  - Un clic lance une compétence de zone depuis un seul vaisseau, le mieux placé (`AbilitySystem.Merit`) ; une compétence visée part du plus proche du point. Maj : un autre ou tous, Ctrl + clic : tous.
  - Tests : `NewAbilitiesTests`.
- Atouts de race sur les plus gros vaisseaux (2026-12-28, demandes « donner des armes spéciales aux espèces sur les vaisseaux de haut tier », puis « pas obligé que ce soit un canon […] un atout majeur »). Titan, Léviathan et Colosse portent un module propre à leur race (`Sim/Data/Arms.cs`, `Sim/ArmSystem.cs`). Les Errants n'en ont pas.
  - Chaque race le porte ailleurs (`Arms.SlotOf`) : Kla'ed flanc tribord, Nairan centre du pont, Nautolan proue, Orghast flanc bâbord arrière, Vahri avant bâbord, Aelith avant tribord, Xyrr poupe, Mékhane flanc bâbord.
  - C'est une pièce de la coque (`HardpointRole.Arm`) : détruite, elle arrête l'effet en cours (tir en charge, Égide, nuée), et la compétence disparaît du panneau ; les intercepteurs déjà lancés restent. Coque 2 000, 2 800 ou 3 600 ; effet ×1, ×1,5 ou ×2 (dégâts, durée de l'Égide, nombre d'intercepteurs) ; 60 s de recharge. Cible perdue pendant la charge : 8 s de recharge seulement.
  - Kla'ed, Canon Enclume : 3 600 sur une cible. Nairan, Égide : 10 s, dégâts reçus −75 % pour les alliés à 420 ou moins ; ne se cumule pas avec le Dôme. Nautolan, Dard siphon : 2 600 à travers les boucliers, la moitié répare le tireur. Orghast, Catapulte à astéroïdes : 2 300 dans un cercle de 240 après 2,8 s, ×1,6 aux bâtiments. Vahri, Harpon : 3 200, puis traction 6 s. Aelith, Prisme : 1 200 et trois rebonds à 70 %. Xyrr, Nuée de moustiques : 220 par seconde pendant 14 s, proie suivante à 700 ou moins. Mékhane, Escadre : 12 intercepteurs, coque et dégâts ×3, 30 s.
  - Les tirs se voient venir (`StrikeKind.Arm`) : une zone s'esquive, un coup visé suit sa cible. La nuée est ce même `Strike`, au deuxième temps : une seule entrée, pas des dizaines d'entités. Le harpon ne tire ni les Errants ni le transport d'un Convoi.
  - L'IA tire sur ce qui vaut le plus à portée, et lève l'Égide quand la flotte dessous est touchée ; les IA de haut niveau visent le module adverse.
  - `--start=arms` montre les huit atouts, sur des Titans, ou sur des Colosses si `--zoom` est sous 0,5. Tests : `ArmTests`.
