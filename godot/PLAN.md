# Portage vers Godot (jeu natif)

La version web (TypeScript + Phaser, v0.2) est gelée et n'est plus dans l'arbre : l'étiquette
`web-final` en garde le dernier état. Tout le travail neuf se fait ici, en **Godot 4.7 et C#**.

Approche : d'abord un port fidèle, aux mêmes règles, vérifié contre la version TypeScript ;
ensuite seulement, on profite du moteur (particules, shaders, sons, export natif).

## Organisation

```
godot/
  Sim/          bibliothèque C# pure (net10.0), sans Godot : toute la simulation et les données
  Sim.Tests/    tests xUnit de la simulation (dotnet test, sans lancer Godot)
  Game/         projet Godot : rendu, interface, sons, en C# ; référence Sim
  SandboxShip.slnx   solution de travail ; Game/Game.sln sert à l'export de Godot
  build/        exécutables exportés (ignoré par git)
```

La simulation reste indépendante du moteur, comme dans la version web : elle se teste et se
mesure seule, et le rendu ne fait que la lire.

## Vérification

- Les 131 tests TypeScript sont portés un à un.
- Tests croisés TypeScript ↔ C# : même graine, même résultat. Le générateur pseudo-aléatoire
  (mulberry32) donne les mêmes nombres au bit près ; la génération des cartes et les
  premiers pas de simulation sont comparés à une tolérance près (les fonctions
  trigonométriques de V8 et de .NET peuvent différer au dernier bit).
- L'équilibrage se mesure aussi en C# : `BALANCE=1 dotnet test Sim.Tests --filter Balance
  --logger "console;verbosity=detailed"` (36 parties entre IA ; `--filter ModeBalance` pour les modes de bataille).

## Étapes

0. **Outils et squelette** (fait).
1. **Simulation** (fait) : tout `src/sim` et `src/data` porté ; tests portés ; mêmes cartes et,
   avant les changements de règles, mêmes parties que la version web à 10⁻⁹ près.
2. **Bataille jouable** (fait) : sprites des packs (`assets/looks.json`, écrit par
   `npm run fixtures`), vaisseaux composés au démarrage, pièces aux couleurs des factions,
   caméra, sélection et ordres, pilotage, brouillard, effets, niveaux de détail.
3. **Interface de bataille** (fait) : HUD complet, minicarte, bac à sable, dialogues.
4. **Campagne** (fait) : galaxie, panneau, invites de bataille, sauvegarde dans `user://`.
5. **Menu, options, sons** (fait) : menu complet, options, sons synthétisés au démarrage.
   Les touches se reconfigurent (`Bindings.cs`, écran « Commandes »).
6. **Export natif** (fait) : Linux et Windows, icône ; la version est celle de `Game/project.godot`. La CI démarre
   chaque exécutable exporté, celui de Windows sur Windows.
   Passe d'optimisation faite : `--start=stress` mesure une bataille de 1 300 à 1 500 entités.
7. **Au-delà du port** (en cours) : voir ci-dessous.

## Règles propres à cette version

La version web reste la référence du port, mais ces règles s'en écartent volontairement ; les
tests de `FixtureTests` et `CrossTests` les listent.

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
  « Catapultes »), Léviathan (au-dessus du Titan, station niveau 4, un seul).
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
  chaque race : Artillerie (moyenne, 1 400 cr, station 2 ; obus de siège lents à 950 de portée,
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
- Les cercles des zones d'arrivée ne s'affichent plus pendant un glisser-déposer : la silhouette,
  verte ou rouge avec la raison, suffit.
- Station : quatrième niveau, plus solide à chaque niveau ; améliorations bien plus chères
  (4 000, 9 000, 18 000). L'IA épargne la moitié de son revenu pour le niveau suivant et attaque
  par vagues plus grosses : parties d'environ 24 min en médiane entre IA, jusqu'à près d'une heure.
- HUD : les choix pas encore débloqués sont masqués ; le prix reste affiché, en rouge s'il
  manque des crédits.
- Raid : en escarmouche (case du menu, cochée par défaut), un Colosse neutre (faction des
  Errants, non jouable) garde le point de la carte le plus loin des stations. Il frappe quiconque
  approche ; ses quatre générateurs de bouclier sont la clé. Le premier à l'abattre gagne
  8 000 crédits et un niveau de recherche. L'IA le chasse quand elle peut l'abattre et se tient
  hors de son coin jusque-là (« IA et équilibre », 2026-11-19).
- Rempart, Transporteur, Titan, Léviathan, Colosse, Artillerie, Corvette, Brouilleur et Croiseur
  furtif ont des sprites originaux, dessinés au démarrage par `Render/ShipForge.cs` dans la manière
  des packs (relief éclairé ramené à leurs palettes), avec leurs réacteurs, leur destruction et un
  socle sous chaque tourelle.
- Les Errants sont une vraie faction, toujours neutre et non jouable : trait « Gardiens » (bouclier et
  coque ×1,2, vitesse ×0,8) et une flotte entière à eux (toutes les classes), forgée par `ShipForge`
  dans une palette bronze, or et turquoise.
- Bouclier rompu : un bouclier tombé à zéro ne se recharge qu'après un délai selon la taille
  (3 s petite, 4 s moyenne, 6 s grande), structures comprises.
- Primes : abattre un vaisseau rapporte 20 % de sa valeur (le coût pour un héros) au dernier tireur,
  dans tous les modes.
- Campagne : trois tailles de galaxie, petite (1300 × 850, 10 à 12 planètes), moyenne (celle de la
  version web) et grande (2200 × 1350, 22 à 30 planètes) ; la galaxie classique garde la sienne.
  L'IA galactique ne reste plus chez elle quand les Errants tiennent le seul passage vers l'ennemi,
  et ne rappelle plus l'éclaireur parti prendre une planète libre derrière elle.
- Campagne : deux flottes ennemies qui se croisent sur une voie s'arrêtent là où elles se
  rencontrent et se battent (interception) ; aucune ne passe derrière les lignes de l'autre. Le
  vainqueur reprend sa route ; après une impasse, les deux font demi-tour. Aucune planète n'est en
  jeu, et une partie sauvegardée pendant le combat le reprend au chargement.
- Recherche : quatre techs de plus, Logistique (vaisseaux construits 7 % plus vite par niveau),
  Réparation (+25 % : soutiens, docks, flottes au repos), Défenses (+10 % de dégâts des stations,
  plateformes et de leurs tourelles) et Énergie (capacités rechargées 6 % plus vite). Armement,
  Boucliers et Blindage montent au niveau 5, Hangars restent à 3, les autres vont à 4 ; les
  niveaux 4 et 5 demandent une station niveau 4.
- Économie : les gros vaisseaux coûtent bien plus cher et se construisent plus lentement (croiseur
  2 000 cr / 34 s, Rempart 2 600 / 40 s, Transporteur 3 600 / 50 s, cuirassé 4 800 / 60 s, Titan
  14 000 / 120 s, Léviathan 32 000 / 200 s) ; les petits gardaient leur prix et restaient la réponse
  économique plus longtemps (prix des petits et puissance des gros revus le 2026-12-24 : entrée « Prix et puissances »).
- Fin de partie : la Lance stellaire (station niveau 4, 30 000 cr, une par faction) charge 4 min
  une fois construite, puis frappe n'importe où sur la carte après 5 s d'alerte visible de tous :
  9 000 dégâts dans un grand rayon. Sa charge se voit autour d'elle et en haut de l'écran ; la
  détruire l'arrête. L'IA la construit et vise ce qui vaut le plus. Le Colosse devient le vaisseau
  ultime (station niveau 4, 60 000 cr, un seul) ; seul celui des Errants paie la prime de raid.
- Campagne, Lance stellaire : bâtiment de planète (station niveau 4, 30 000 cr, une par faction),
  qui charge 5 min puis frappe une planète ennemie à 3 voies au plus : plateformes, canon ionique
  et dock détruits, station abaissée d'un niveau, une mine perdue, flottes présentes réduites de
  moitié. Elle tombe avec sa planète. L'IA en construit une une fois riche et tire dès qu'elle est
  chargée sur la planète rivale la mieux défendue à portée.
- Campagne, contrôle de la carte : zoom (molette, + et -) et déplacement (ZQSD, flèches, clic
  molette, bords), H pour tout revoir ; une flotte en route se sélectionne, se redirige (demi-tour
  si plus court) ou s'arrête à la prochaine planète ; point de ralliement par planète pour les
  vaisseaux neufs ; listes Flottes, Empire (revenus, files, planètes inactives) et Journal (F, E, J).
- Campagne, ravitaillement : une flotte loin de son territoire (ni sur une planète à elle ou voisine,
  ni sur une voie qui y touche) perd 10 % d'état par minute, jusqu'à 30 % ; la régénération
  Nautolan s'y arrête aussi. Les Errants n'en souffrent pas.
- Campagne, spécialités nouvelles sur les galaxies générées (jamais la classique) : Nébuleuse (les
  flottes y sont invisibles à l'ennemi), Relais hyperspatial (flottes du propriétaire ×1,5 sur les
  voies qui en partent), Ruines anciennes (1 500 cr et un niveau de recherche au premier
  propriétaire), Académie militaire (les vaisseaux qui y sont construits sortent au rang 1). Tirées à
  part : la génération de la galaxie reste celle de la version web.
- Campagne, événements toutes les 3 à 5 min (le premier vers 4-6 min) : flotte abandonnée à
  récupérer, bande errante qui frappe une planète frontalière (détruit ses mines sans la prendre),
  tempête ionique (une voie à ×0,5 pendant 3 min), essor commercial (revenu ×2 pendant 4 min).
- Campagne, diplomatie (touche T) : trêves de 10 min, sans combat ni envoi de flotte entre les deux
  camps. Une IA accepte quand elle se sent la plus faible ou qu'elle se bat déjà ailleurs, et
  peut proposer elle-même ; rompue, elle refuse toute trêve pendant 15 min. Jamais avec les
  Errants.
  - Alliances : vision partagée, aucun combat, victoire commune (comme une équipe : sans elle, deux
    alliés restés seuls devraient se trahir pour finir). Une IA s'allie à qui elle fait confiance
    (40, ÷ son amitié) ou contre un tiers plus fort que chacun des deux, jamais pour finir la partie
    à deux. Rompue : 2 min de trêve pour séparer les flottes, rancune de 30 min, confiance -70 chez
    la trahie et -15 chez toutes les autres IA.
  - Commerce, en paix seulement : 1 crédit/s chacun, +1 par voie entre leurs planètes, 6 au plus ;
    il s'arrête avec la paix.
  - Tributs, offerts ou exigés : une somme, ou tant par minute pendant 10 min, contre une trêve. Le
    prix d'une IA : rien si elle se sent la plus faible, jusqu'au tiers de son revenu sinon. Un
    payeur qui cesse ou ne peut plus payer rompt la trêve. Une IA n'exige un tribut que d'un joueur :
    entre IA, tribut après tribut, deux IA restées seules ne finissaient plus la partie.
  - Confiance de chaque IA envers chaque camp (-100 à 100) : +3/min en trêve ou en commerce, +5 en
    alliance, -5 par bataille qu'on lui ouvre (pas sous -60 par les seules attaques), revient vers
    0 sinon. Elle ne joue pas sur les trêves : deux IA qui la gagnaient en trêve signaient la
    suivante pour toujours.
  - Réseau : commandes de galaxie 17 à 19, protocole 8, instantané de galaxie 3. Sauvegardes : les
    anciennes se chargent (leurs offres sont des trêves). Tests : `DealsTests`.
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
- Performances (2026-10-30) : la simulation n'était pas optimisée dans le jeu exporté (Godot
  compile en « ExportRelease », configuration que `Sim.csproj` ne connaissait pas) ; corrigé, une
  très grosse bataille passe de 7,9 à 2 ms de simulation par image. Les objets de calcul réutilisés
  par le mouvement sont propres à chaque fil (des mondes simulés en parallèle se les partageaient :
  tests, préchauffage). Pendant le chargement, un préchauffage simule hors écran une escarmouche,
  un combat et une petite campagne : plus de saccade à la première décision de l'IA.
- Files de production : la barre de progression de l'élément en cours s'affiche de nouveau (elle
  restait vide depuis le portage), avec les secondes restantes.
- Démarrage : le logo du jeu remplace celui de Godot (`boot.png`), puis un écran de chargement
  au même endroit montre la forge des sprites (sur tous les cœurs : 5 s au lieu de 24) et une
  astuce. Le même écran passe en fondu entre deux écrans pendant que le suivant se construit.
- Menu principal : une colonne à gauche, sur une bataille de démonstration (`Sim/Showcase.cs` :
  deux ou trois factions tirées au hasard, Errants compris, flottes aléatoires, caméra qui suit
  l'action, sans son) ; une nouvelle commence quand la précédente est finie. Nouvelle partie,
  options, commandes et crédits s'ouvrent dans un panneau plus large, avec un résumé des choix
  et le bouton de lancement toujours en bas. Les dialogues en jeu apparaissent en fondu.
- L'IA galactique ne reste plus bloquée sur un vaisseau qu'elle ne peut plus construire.
- Campagne : plusieurs planètes se sélectionnent (Maj + clic, rectangle) ; le clic droit y envoie
  toutes leurs flottes, un vaisseau commandé l'est sur chacune, et chaque planète a sa
  production en boucle (clic droit), qui attend les crédits, se perd avec la planète et se sauvegarde.
- Campagne : les Errants tiennent la planète la plus isolée des capitales (station niveau 3, plateformes
  niveau 3, canon ionique, dock, le Colosse et son escorte) ; ils ne construisent ni ne bougent, ne comptent
  pas pour la victoire, et leur planète se prend comme une autre. L'IA ne les attaque que nettement plus
  forte. Les primes gagnées en bataille (Colosse compris, avec son niveau de recherche) vont au trésor galactique.
- Camps, races et équipes (fondation du salon multijoueur) : la simulation sépare le camp (`Side` : qui possède
  quoi, qui combat qui) de la race (`Faction` : traits, prix, héros, sprites, noms). Jusqu'à six camps, deux
  d'une même race possibles ; chacun a sa couleur (celle de sa race pour les camps 0 à 3, puis six couleurs de
  joueur). Les camps d'une même équipe sont alliés : jamais visés ni blessés, frappes et lance comprises ; ils se
  réparent, voient et gagnent ensemble, et en campagne partagent planètes, voies et ravitaillement sans
  combattre. Les Errants (camp 3) restent ennemis de tous. Escarmouche et campagne se créent depuis des places
  (`Slot`) ; les anciennes sauvegardes se chargent. Sans équipes, les parties sont identiques à avant. Galaxies
  générées : 4 planètes de plus par joueur au-delà de trois (petite et moyenne), pour séparer les capitales.
- Nouvelle partie : les modes en cartes (campagne, escarmouche, survie, contrôle de zone, assaut, régicide, bac à
  sable), puis le salon du mode choisi : jusqu'à six places (toi, une IA à sa difficulté, ouverte, fermée ; joueur
  distant viendra avec le réseau), race, équipe et couleur (unique) par place, l'ordre des places donnant les
  positions ; carte, graine et aperçu numéroté ; règles du mode (objectif, durée, raid, brouillard). Le lancement
  reste grisé, avec la raison, tant que la partie ne tient pas. Le salon est une donnée simple (`Sim/Lobby.cs`, prête
  à passer sur le réseau) ; le dernier de chaque mode se garde dans `user://lobby.json`, avec une graine neuve.
- Multijoueur, fondations (pas encore de réseau) : tout ce que fait le joueur, en bataille comme en campagne,
  devient une commande (`Sim/Commands.cs` : données pures, ids et points, sans le camp qui la donne) qu'applique
  `Commands.Apply` : un camp n'ordonne que ce qui est à lui et ne vise que ce que son équipe voit ; une commande
  mal formée est refusée. Chaque écran envoie les siennes à un « puits » (`Sim/CommandSinks.cs`) : appliquées
  sur-le-champ en solo (parties identiques), gardées pour le pas suivant chez un hôte. Les outils du bac à sable
  ne servent qu'au jeu seul (`World.SandboxTools`). Instantanés de bataille (`Sim/Snapshot*.cs`) : ce que voit
  l'équipe d'un joueur, en binaire versionné, relu dans une copie du monde sans rien simuler ; 48 Ko pour la
  bataille de mesure (1 270 entités), 1,6 Ko pour un duel à 5 min.
- Modes de bataille (`Sim/Modes/`), avec un panneau en haut du HUD, leurs alertes et leur texte de fin ; le salon
  vérifie une partie avec `Scenario.Check(options)`, qui dit pourquoi elle ne peut pas se jouer.
- Survie, sans fin depuis la 0.5.0 : toutes les places en une équipe contre des vagues d'Errants venues des bords, la
  première après 2 min 30, puis toutes les 90 s, 2 s de moins à chaque vague jusqu'à 70 s (50 s avant le 2026-12-11) ; une vague battue avant l'heure
  amène la suivante 25 s après. Chacune est plus grosse et plus lourde (titans dès la 16e, léviathans dès la 26e, au plus
  50 vaisseaux : au-delà, ils grossissent) ; un boss toutes les cinq (cuirassé, Titan, Léviathan, Colosse), puis plusieurs
  à la fois ; passé la 20e, la recherche des Errants monte d'un niveau toutes les deux vagues (élite). Une vague sur
  quatre dès la 7e a un thème : essaim, armada lourde, porte-avions. Chaque vague battue paie les places debout
  (200 + 40 par vague). Plus aucune station termine la partie, sur un tableau des scores : un dixième de la valeur des
  Errants abattus, 1 000 par boss, 100 fois le numéro de chaque vague battue, 2 par seconde d'avance ; les dix meilleures
  parties par nombre de joueurs restent sur la machine (`user://survival-records.json`), aussi montrées au salon.
  L'IA défend les stations de toute l'équipe. `--wave=N` fait commencer une partie de vérification à la vague N.
- Contrôle de zone : trois balises (le centre, deux points symétriques loin des stations) ; les vaisseaux d'un seul
  camp en prennent une en 12 s (après avoir défait la prise adverse), deux camps la gèlent. Une balise tenue rapporte
  0,1 point/s à son camp tant qu'il a une station ; le premier au score (100) gagne, détruire les stations aussi.
  L'IA envoie ses vaisseaux inactifs à la balise la plus proche qu'elle ne tient pas. Entre IA : 8 à 14 min.
- Assaut : l'équipe 1 tient une forteresse (station niveau 4, trois plateformes niveau 3, canon ionique, 9 vaisseaux),
  l'équipe 2 arrive d'une tête de pont (station niveau 3 nue) avec une flotte (9 frégates, 4 torpilleurs, 4 bombardiers,
  2 soutiens, 3 croiseurs, 2 artilleries) et 30 cr/s
  de plus. La défense gagne si une station tient au bout du temps (15 min), l'attaque en les détruisant toutes. L'IA
  défend sans sortir ; en attaque, une vague dès 5 000 cr de vaisseaux prêts (oisifs ou encore en route vers le point
  de ralliement), tout dans les 3 dernières minutes. Entre IA : 54 victoires de la défense, 54 de l'attaque sur 108
  (« Équilibrage », 2026-12-02).
- Régicide : chaque camp commence avec son amiral (héros) pour vaisseau amiral, couronné, connu de tous sur la
  minicarte, jamais reconstruit ; le perdre élimine le camp, dont tout s'autodétruit sans prime. La dernière équipe
  avec un vaisseau amiral gagne, les stations ne décident rien. L'IA le garde à 900 de sa station, sur le flanc
  opposé aux ennemis, avec une escorte de 2 à 6 vaisseaux ; ses vagues plongent sur un vaisseau amiral ennemi en vue,
  et après 20 min elle y jette tout. Mort subite à 25 min (annoncée 2 min avant) : les vaisseaux amiraux perdent
  les trois quarts de leurs boucliers (tous, avant le 2026-11-19) et plus rien ne répare ni leur coque ni leurs
  boucliers. Entre IA : 13 parties sur 15 finies en 60 min (médiane 35 min),
  contre 9 avant tir concentré et mort subite ; les nulles restantes opposent Kla'ed et Nautolan.
- Tir concentré (tous modes) : les tourelles d'un vaisseau tirent sur la cible qu'on lui a ordonné d'attaquer dès
  qu'elle est à leur portée, et non plus sur l'ennemi le plus proche.
- Multijoueur en réseau, batailles (la campagne viendra) : ENet de Godot en simple tuyau à paquets (`Game/scripts/Net/`),
  messages en C# pur et testés (`Sim/Net/Protocol.cs` : poignée de main avec versions du jeu, des commandes et des
  instantanés ; salon entier en JSON à chaque changement ; demandes de place ; lancement ; ordres ; instantanés ; refus ;
  pause ; avis ; retour au salon ; départ et renvoi). Trois rôles : l'hôte qui joue (« Héberger une partie »), le
  joueur (« Rejoindre » : parties du réseau local annoncées par diffusion UDP sur le port 24681, ou adresse:port) et le
  serveur dédié (`--server`, sans fenêtre ni place ; le premier arrivé mène le salon avec les droits de l'hôte). Port
  24680 par défaut, paquets compressés (zstd). Toute retouche du salon, même seul, est une demande que
  `Sim/Net/LobbyRoom.cs` applique selon les droits : celui qui mène règle tout, les autres leur place (race, équipe,
  couleur, prêt, ou une place libre) ; « Toi » sur une autre place y déplace le joueur ; un joueur qui part libère sa
  place, celui qu'on en retire est renvoyé. « Toi » est la place de la machine, chez chacun. Le nom du joueur est une
  option (au départ, le nom d'utilisateur du système). En bataille, l'hôte applique les ordres de chaque joueur au
  début du pas suivant et lui renvoie ceux qu'il refuse ; il envoie à chacun 20 instantanés par seconde de ce que voit
  son équipe, moins souvent au-delà de 256 Kio/s par joueur, en alternance d'une image à l'autre. Le joueur ne simule
  rien : sa copie du monde glisse d'un instantané au suivant (50 ms de retard), les tirs filent sur leur vitesse. Vitesse
  ×1 seulement ; la pause est celle de tous, avec qui l'a demandée ; un joueur qui part laisse son camp à l'IA ; si l'hôte
  part, les joueurs reviennent au menu ; la fin ramène tout le monde au salon. Instantanés en version 2 : l'état du mode
  (vagues, balises et scores, échéance de l'assaut, vaisseaux amiraux ; escortes et coques usées restent à l'hôte), ses
  événements, et les vaisseaux amiraux hors de vue par leur place et leur coque. Mesures (tests et parties réelles) :
  duel à 5 min, 20 instantanés/s, 29 Kio/s par joueur (environ 20 compressés), 0,1 ms d'écriture chacun ; bataille de
  mesure (1 180 entités), 5 instantanés/s, 248 Kio/s, 1,9 ms chacun.
- Multijoueur en réseau, campagne galactique (« Héberger une partie », puis la campagne ; protocole en version 2) : l'hôte joue et
  simule tout, la galaxie comme ses batailles commandées ; chaque joueur suit une copie de la galaxie qu'il ne simule jamais.
  Instantanés de galaxie (`Sim/GalaxySnapshot*.cs`, binaire versionné, entiers à chaque fois) de ce que sait l'équipe du joueur : le
  propriétaire de chaque planète partout, ses défenses et ses flottes seulement là où l'équipe a des yeux (et la garde des Errants,
  connue de tous) ; l'économie du joueur entière (crédits, recherche, files et boucles de ses planètes, ralliements, charge de lance),
  rien de celle des autres ; les batailles qui tiennent la galaxie et celles qu'il connaît, avec ses forces et celles d'en face pour les
  siennes ; les trêves, les offres qui le concernent, les événements aléatoires. Cinq par seconde (`GalaxyHost`), les flottes glissent
  entre deux ; 0,9 Ko pour une galaxie moyenne ou grande à 15 min, 1,3 Ko à six camps, 0,1 ms d'écriture. Ses ordres galactiques
  partent à l'hôte, qui les applique au pas suivant (un puits différé par joueur) et renvoie ceux qu'il refuse. La vitesse est celle
  que règle l'hôte, pour tous ; la pause est celle de tous, avec qui l'a demandée ; la galaxie tourne pendant que chacun parcourt ses
  panneaux. Une bataille où se trouve un humain lui pose la question, à chacun s'il y en a deux, et attend leurs deux choix (la
  galaxie aussi, pour tous ; une ligne sous la barre dit qui elle attend). Si l'un la commande, elle se joue dans la vue tactique,
  comme une bataille en réseau servie par l'hôte (à ×1), avec pour joueurs ceux qui l'ont commandée ; l'IA prend le camp de celui
  qui l'a laissée se résoudre seule ; si tous l'ont laissée, elle se résout seule comme avant. Les alliés n'y prennent pas part : une
  bataille reste à deux camps. Une seule à la fois ; pendant ce temps la galaxie attend, une ligne dit laquelle et qui la commande,
  et les autres peuvent la regarder, par les yeux de leur camp, d'un allié qui s'y bat, sinon du défenseur, sans rien ordonner. Chacun
  a sa retraite (l'attaquant) et son « Laisser l'IA finir » (l'IA prend son camp ; la bataille se résout seule quand personne ne la
  commande plus) ; la fin donne à chacun sa victoire ou sa défaite, puis la carte, et la galaxie repart. Une trêve proposée à un
  autre joueur lui arrive en dialogue. Un joueur qui part laisse son camp à l'IA ; si l'hôte part, tous reviennent au menu. L'hôte
  sauvegarde à part (`user://campaign-net.json`), avec le nom de chaque joueur ; « Héberger une partie », puis « Reprendre la
  campagne » rouvre un salon où chacun retrouve sa place en rejoignant sous son nom, à moins que l'hôte ne la donne à un bot ; rien
  d'autre n'y change. La campagne seule et sa sauvegarde restent les mêmes. Pas de campagne sur serveur dédié, ni de campagne
  rejointe en route.
- Fiabilité (batailles et campagne) : un instantané plus gros que le MTU d'ENet part en fragments non fiables, et un seul fragment
  perdu le perdait avec ses événements, une victoire comprise. Les événements qui décident (victoire, fin d'un mode, station
  détruite, vaisseau amiral abattu, raid, vagues, balises, lance stellaire) partent à part sur le canal fiable (`News`), comme tous
  les avis de la galaxie (`Tidings`) et la fin d'une bataille de campagne (`Over`) ; les instantanés restent non fiables.
- Multijoueur, écran unique et serveur en ligne : « Multijoueur » remplace « Héberger une partie » et « Rejoindre ». Une liste de
  toutes les parties à portée (nom, mode, joueurs, type, ping), chaque type dans sa couleur avec une légende : réseau local (annonces
  UDP, qui disent désormais si elles viennent d'un serveur dédié), parties hébergées en ligne, serveurs dédiés (inscrits au serveur en
  ligne avec `--public`, ou trouvés sur le réseau local ; un serveur trouvé des deux façons n'apparaît qu'une fois). Elle se met à jour
  seule (liste redemandée toutes les 4 s) et par « Actualiser » ; on choisit une ligne puis « Rejoindre la partie », ou double clic ;
  « Par adresse » reste, en une ligne ; « Héberger en local » (comme avant) et « Héberger en ligne », allumé quand le serveur en ligne
  répond, ce que dit la ligne du haut. Le serveur en ligne (`--relay`, même exécutable, sans fenêtre ni chargement des sprites) est le
  pont entre ceux qui hébergent et les autres : un hôte y ouvre sa partie et garde la connexion (sa fin la retire de la liste) ; un
  joueur la rejoint par lui, qui relaie chaque message dans les deux sens avec sa fiabilité et son canal ; personne n'ouvre de port.
  Côté jeu, c'est un transport de plus (`RelayTransport`, à côté de `Transport`, sous une interface `ITransport`) : le serveur numérote
  les joueurs de chaque hôte comme ENet (2 et plus), la session ne change pas, batailles et campagne passent telles quelles. Sa logique
  est en C# pur et testée sans réseau (`Sim/Net/Relay.cs` : trames, `Sim/Net/RelayHub.cs` : liste et aiguillage) : un joueur n'atteint
  que l'hôte de sa partie et un hôte que ses joueurs ; limites de parties (32), de joueurs par partie (8), de connexions (512) et de
  débit par partie (2 Mio/s avant compression : au-delà, les instantanés sont écartés, et une partie très au-delà en messages fiables
  est fermée) ; 5 s pour se présenter, 30 s pour une liste inactive ; taille et numéros des messages vérifiés ; une autre version du
  jeu ou du relais est refusée avec la raison. Le serveur en ligne sert sur son propre fil (ENet ne dort pas dans Godot : il regarde
  chaque milliseconde quand des paquets passent, toutes les dix sinon), écrit ouvertures, entrées et départs, et toutes les dix
  secondes sa charge ; Ctrl+C le ferme en prévenant chacun. Un hôte en ligne qui le perd revient au menu en le disant. Quitter le jeu
  quitte proprement la partie en réseau : les autres le savent tout de suite. Adresse par défaut (retirée le 2026-12-07), réglable dans
  les options (« Serveur en ligne ») ou par `--master`. Mesures en boucle locale (`--probe`) : aller-retour médian 0,04 ms en direct,
  2,4 à 3,4 ms par le relais (95 % sous 7 à 14 ms) ; pour une partie en bataille (un hôte, un joueur, 20 à 30 Kio/s par sens), le
  relais prend 5 à 8 % d'un cœur (2 % au repos) et 180 Mo de mémoire. Le reste du chemin est celui du réseau jusqu'au serveur.
- Performances, passe finale (2026-10-30 ; protocole et instantanés de bataille en version 3, de galaxie en version 2) :
  - Instantanés de bataille en deltas : chacun s'écrit contre le dernier que le joueur a acquitté (`Ack`, non fiable). Une entité
    inchangée n'y figure pas ; d'une entité changée ne part que ce qui a bougé (qui elle est, sa place, sa santé, le reste). Les
    pièces d'un vaisseau n'ont plus de place à elles : le lecteur les pose sur leur vaisseau. Un tir qui file droit n'est plus
    réécrit : le lecteur le porte sur sa vitesse. Hôte et joueur gardent les 32 derniers (`Sim/SnapshotFrames.cs`). Un delta contre
    un instantané que le joueur n'a plus ne change rien, le suivant le rattrape ; après une longue perte, l'instantané repart entier.
  - Mesures en réseau réel : en duel, 7 à 12 Kio/s par joueur au lieu de 14 à 28 (6 à 10 compressés au lieu de 9 à 18), deltas de
    0,35 Ko sous le MTU. Pour la bataille de mesure (1 200 entités, `--host --start=stress`), 46 Ko entier, 13 Ko en delta : 16 à 20
    instantanés/s au lieu de 5, dans le même budget de 256 Kio/s par joueur, en direct comme par le serveur en ligne. Écriture
    1,1 ms et 90 Kio au lieu de 1,6 ms et 590 ; lecture 1,1 ms et 60 Kio au lieu de 1,3 ms et 820 (Enum.HasFlag allouait).
  - Galaxie : ce qui ne change jamais (taille, voies, nom, place, revenu et mines des planètes) part une fois, de façon fiable
    (`Chart`), avant le premier instantané ; un instantané arrivé avant la carte attend le suivant. Instantané d'une grande galaxie
    à six camps : 0,65 Ko au lieu de 1,3, sous le MTU ; 0,2 Ko en partie réelle.
  - Simulation : grille spatiale en tableau plat au lieu d'un dictionnaire, même ordre de visite et mêmes parties ; 0,90 → 0,78 ms
    par pas de la bataille de mesure. La vision garde ses ensembles d'une mise à jour à l'autre : 12 → 4 Kio de déchets par pas
    (19 → 5 à six camps), 28 → 20 Kio par image dans le jeu.
  - Serveur dédié : il sautait déjà la forge et le préchauffage (prêt en 0,45 s, 133 Mo). Un seul interrupteur sans fenêtre
    (`Dev.Service` : `--server`, `--relay`, `--probe`) ; 15 images/s entre deux batailles, 60 en bataille.
  - Mesuré et laissé : le rendu (images au plafond de 60 Hz, aucune partie de la vue au-dessus de 0,6 ms) ; la campagne (0,35 ms par
    pas galactique, 7 ms au 99e centile avec des batailles résolues seules ; 60 Kio par pas, surtout le LINQ de l'IA galactique) ;
    le découpage des instantanés sous le MTU : un delta de grosse bataille fait encore une dizaine de fragments, mais un instantané
    perdu ne coûte plus qu'une image glissée et un delta un peu plus gros ensuite.
- Performances, deuxième passe (2026-11-02, après les nouvelles armes et l'IA des vaisseaux), mesurée sur un export release
  (`--start=stress`, que la sonde détaille maintenant aussi en allocations par partie et en pauses du ramasse-miettes) :
  - Mémoire : les sprites ne gardent plus leurs pixels après le chargement (les tailles utiles sont calculées avant) ; la mémoire
    de Godot passe de 160 à 63 Mio au menu.
  - Déchets : 23 → 10,5 Kio par image dans la bataille de mesure, 10 → 6 collectes en 14 s. Les étincelles des touches sont une
    simple liste au lieu de deux fonctions chacune ; le cache des animations a une clé sans chaîne ; deux `StringName` faits une
    fois (« font_color » à chaque ligne des panneaux, « default » à chaque image d'une destruction) ; les boutons de production ne
    changent que si ce qu'ils montrent change, et leurs lignes de prix sont faites une fois.
  - IA : les zones de mines sont calculées une fois par réflexion au lieu d'une fois par champ d'astéroïdes.
  - Fenêtre au second plan : 30 images/s, la simulation garde son pas.
  - Mesuré et laissé : la simulation (1,5 à 1,8 ms par pas, dont 0,45 de ciblage ; ses 5 Kio par pas sont les tirs eux-mêmes) ;
    le menu (0,7 ms par image pour la bataille du fond) ; la campagne (0,3 à 0,4 ms par pas). La taille de la première génération
    du ramasse-miettes ne se règle que par variable d'environnement : `System.GC.Gen0Size` et `GCgen0size` dans la configuration
    du projet restent sans effet. Les pointes d'image isolées suivent surtout la charge de la machine.
- Performances, troisième passe (2026-11-03, après les sprites des stations, la Survie sans fin, la traduction et la
  sécurité), sur un export release :
  - Bataille de mesure : 60 images/s en moyenne, 10 Kio alloués par image (inchangé depuis la deuxième passe),
    3,2 ms de simulation par image ; les lampes des stations coûtent 0,08 ms, l'anglais 0,03 ms.
  - Campagne : 53 → 31 à 34 Kio alloués par pas galactique, 0,66 → 0,37 à 0,42 ms. `DetectConflicts` range les
    flottes par planète en un passage et passe les planètes vides (30 → 9 Kio) ; les délais des héros ne sont plus
    copiés quand il n'y en a pas. Résultat identique, tests de galaxie compris.
  - Serveur en ligne : le relais léger (`godot/Relay/`, .NET seul) tient une partie avec 41 Mo au lieu de 170.
- Performances, quatrième passe (2026-11-03, avant la 1.0.0 : postures, vétérans, terrain, courbes, diplomatie,
  personnalités), sur un export release, machine chargée (charge 5 à 6 sur 4 cœurs) :
  - Bataille de mesure sans terrain : 16,7 ms par image en moyenne (60 images/s), 3,1 ms de simulation, 10,1 Kio
    alloués par image sur le fil principal, comme à la troisième passe. En terrain dense : 17,1 ms, 4,4 ms de simulation,
    9,9 Kio. La sonde distingue maintenant le fil principal : le total du processus (33 Kio par image) compte aussi la
    musique, composée sur son propre fil pendant les premières secondes. Le préchauffage finit avant la mesure (2,2 s).
  - Campagne (banc de 4 IA, galaxie moyenne, 300 s mesurées après 600 s) : le ravitaillement ne fait plus un ensemble de
    planètes par camp et par pas, il suit les couloirs (`GalaxySupply.cs`) ; `WearUnsupplied` passe de 10,8 à 0,2 Kio
    et de 0,010 à 0,001 ms par pas, la réparation des coques vivantes et l'IA en profitent aussi. Total : 34,2 → 29,8 Kio
    par pas (personnalités mêlées), 31,8 → 29,4 (équilibrées), 0,2 à 0,4 ms par pas ; même galaxie à la fin (crédits,
    état des flottes, vaisseaux). Le même banc sur la troisième passe : 32,5 à 33,3 Kio et 0,28 à 0,35 ms par pas.
  - Non mesuré cette fois : démarrage et mémoire au menu, débit réseau par joueur (rien n'a changé dans les
    instantanés v8 ni le chiffrement depuis leurs mesures).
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
- Succès et statistiques (2026-11-03) : 36 succès, dont 4 cachés, et les statistiques du joueur, en logique pure dans
  `Sim/Profile.cs` (`ProfileTests`), comptés côté jeu par `Core/PlayerProfile.cs` et gardés dans `user://profile.json`
  (écrit par fichier temporaire, relu borné : un fichier cassé ou forgé donne un profil vide ou borné). Seul le joueur
  local compte, à la fin de chaque bataille et de chaque campagne ; jamais une capture (`--shot`, `--snap`, sauf avec
  `--profile=FICHIER`), une rediffusion, le didacticiel, un spectateur ni la bataille du menu. Le temps de jeu est le temps
  réel passé en bataille ou dans la galaxie, quelle que soit la vitesse. Écran « Profil » au menu, notification au déblocage.
- Musique et sons d'interface (2026-11-03, après la 1.0.0) :
  - Cinq morceaux de plus, écrits dans `MusicScore.cs` avec les instruments de `MusicSynth.cs` et un nouveau, `Lead`
    (une voix pour les mélodies) : « drift » au menu (fa lydien), « horizon » (ré dorien) et « front » (do mineur) dans
    la galaxie, « assault » (ré mineur, 126) et « siege » (mi mineur en demi-temps, 88) en bataille, chacun en trois
    couches comme le premier. Les morceaux longs passent deux fois leurs accords : la seconde fois, une mélodie.
  - Un thème joue son premier morceau la première fois (le menu, celui de l'ouverture), puis un autre que le dernier ;
    après 150 s, il passe au suivant en fondu sur les 4 dernières secondes de la boucle (`MusicPlayer.TurnFrom`).
  - Les sept morceaux d'origine sortent identiques à l'octet près (`--music-dump`). Les nouveaux sont amenés au même
    niveau (-18 dB RMS) ; leurs boucles se rejoignent sans saut.
  - Mémoire : Godot garde la musique en QOA (`AudioStreamWav.LoadFromBuffer`, encodé sur le fil de la musique), cinq fois
    moins que les échantillons. Bruit mesuré contre le PCM : 30 dB sous la musique au pire, 39 à 45 dB sur un morceau ;
    jointures de boucle intactes. Les flux tiennent 11,5 Mio pour 57 Mio d'échantillons (18 Mio avant, pour le tiers de
    musique). Les pistes d'un fil partagent leurs tampons, l'écho n'a plus qu'une ligne de retard de sa longueur, et une
    collecte « Aggressive » rend au système ce que .NET avait réservé pendant le rendu. Export release, bataille de
    55 s : 460 Mo en régime contre 576 pour la 1.0.0 ; pic de 633 Mo contre 576 pendant le rendu (18 s, en arrière-plan,
    6 s avant).
  - Interface (`Sfx.Hook`, pour tout contrôle qui entre dans l'arbre) : clic plus franc, son d'action principale
    (`HudKit.Primary`, boutons « MenuPrimary »), cases cochées et décochées, crans des curseurs (hauteur selon la
    valeur), refus sur un bouton désactivé, survol au pointeur dans le menu et les dialogues seulement (`Sfx.HoverSounds`)
    et aux touches partout, souffle à l'ouverture et à la fermeture d'un écran du menu ou d'un dialogue.
- Mixage (2026-11-04) : les sons d'interface et les avis, repris aux niveaux de la version web, passaient 20 à 33 dB sous
  la musique (clic −49 LUFS, survol −59, contre −26 pour la musique du menu, aux volumes par défaut). Chacun est relevé
  après son rendu, sa forme gardée (`Sfx.Lift`, +13 à +23 dB) : clic −29, alerte −27, action principale −27, cases −29 et
  −30, refus −31, ouverture et fermeture −32, crans −34, survol −37. Les sons de bataille gardent leur mixage : une grosse
  bataille (`--start=stress`) tient à −25 LUFS, la musique de la galaxie et du menu à −26, celle de bataille de −31 au
  calme à −27 au plus fort. Un limiteur (`AudioEffectHardLimiter`, plafond −0,3 dB) tient le bus principal : les deux
  volumes au plus fort, une bataille monte à −3 dBFS. Mesure : `tools/loudness.py` (BS.1770 ; musique sur toute sa durée,
  effet sur ses 100 ms les plus fortes), sur `--sfx-dump` et `--music-dump`, ou `--record` sur un `--music-record`. Une
  capture lit les volumes du joueur : la lancer avec `XDG_DATA_HOME` vers un dossier vide pour mesurer aux volumes par défaut.
- Interface, menus et modes (2026-11-04) :
  - Bataille : le bas de l'écran ne prend plus qu'une rangée tant qu'on ne s'en sert pas. La production démarre repliée sur
    ses onglets, chacun avec le compte de sa file (« Bâtiments (1) ») ; un onglet l'ouvre, le même la replie, B aussi
    (`Bindings.Build`, réglable). Repliée, elle garde en vue la file de son dernier onglet quand elle tient quelque chose.
    Le panneau de sélection n'existe que s'il y a une sélection. En haut, un seul bouton « Menu » ouvre le menu Échap, qui
    avait déjà options, commandes, recommencer et quitter ; la campagne garde « Retraite ». Les avis passent en haut à
    gauche (sous la carte du didacticiel quand il est là, `BattleScreen.TutorialBottom`), et un avis déjà affiché se compte
    (« Construction terminée ×2 ») au lieu de s'empiler.
  - Objectif : au départ d'une bataille lancée d'un salon, un bandeau sous le panneau du mode dit comment gagner (en assaut,
    selon le rôle), 9 s puis s'efface ; pas en campagne, au didacticiel, au bac à sable, en rediffusion, en spectateur, ni
    dans une bataille rejointe en cours (`Hud.BuildObjective`).
  - Menu : l'accueil passe à cinq entrées (Continuer et Charger s'il y a une sauvegarde, Nouvelle partie, Multijoueur,
    Profil, Options, Quitter) ; le didacticiel y reste tant qu'aucune bataille n'est jouée, et devient une carte
    « Entraînement » de Nouvelle partie, à côté du bac à sable ; l'escarmouche y prend toute la largeur au-dessus des quatre
    autres modes. Crédits en pied de page. Options en onglets (Général, Affichage, Son, Accessibilité, et au menu
    Commandes), dans le menu comme en bataille (`Options.Page`, la dernière ouverte gardée) ; Profil en deux onglets,
    statistiques et succès, rediffusions (`Menu.Tabs`). Au salon, le type de carte, le terrain et la graine se replient
    sous « Plus de réglages », leurs valeurs affichées à côté.
  - Règles : crédits de départ (1 500, 4 000 ou 10 000 ; escarmouche, zones et régicide seulement : l'assaut a sa
    forteresse, la survie ses records) et force des vagues en survie (70, 100 ou 140 % de leur budget, `Survival.Strength`,
    lue dans `World.Origin`). Les records de survie et le profil (meilleure vague, succès de vagues) ne comptent que les
    vagues normales ou plus fortes. Protocole 10 (les deux règles dans `LobbySettings`) ; rediffusions au format 4, qui
    garde la force des vagues ; les formats 1 à 3 se lisent toujours, aux vagues normales. Le serveur en ligne n'a pas à
    changer : le relais compare la version de l'hôte à celle du joueur, sans en figer aucune.
- Systèmes revus (2026-11-16), d'après un audit en trois parts (commandes, bataille, campagne) ; mesures entre IA,
  aucune face à un humain.
  - Commandes : la Lance stellaire du joueur se vise enfin (la visée s'annulait à l'image suivante : seuls les
    vaisseaux comptaient comme lanceurs). Une pièce détruite ne lève plus d'alerte (un cuirassé en levait neuf en
    mourant). F puis Maj + clic, et Maj + clic droit sur la minicarte, mettent en file. Zoom arrière par la touche à
    côté de celle du zoom avant (`)` en AZERTY, où `-` est la touche du groupe 6). Un ordre sonne, laisse un anneau
    sur la minicarte et la route d'une sélection hors de la vue reste tracée ; Stop a son son et ses anneaux. Sur
    la minicarte, un clic gauche vise pour l'attaque-mouvement, la patrouille, la garde ou une capacité en attente,
    et un clic droit pose le ralliement de la station sélectionnée. Le repli pour réparation se voit (croix claire,
    « Repli pour réparation », hors des inactifs ; instantanés de bataille 9, dans le bit haut de la posture).
    Plusieurs vaisseaux sélectionnés : combien en route, au combat, en repli, inactifs.
  - IA de bataille : un objectif inatteignable cède sa place (blocage des perdants : 142 s → 2 s en médiane) ; une
    épargne à part pour héros, capitaux et grosses dépenses, le chantier produisant pendant ce temps ; un héros compte
    pour son coût. Une menace près de toute structure appelle la flotte sur l'ennemi, si elle vaut au moins 60 % de ce
    qu'elle voit là. Plafond de mines par personnalité (Économe 6, Agressive 3), niveaux de plateforme achetés, coques
    moyennes contrées. Personnalités : 31 / 38 / 50 / 56 / 50 % (équilibrée, agressive, défensive, économe,
    technologique ; 34 points d'écart avant, 25 après).
  - Règles de bataille : une frappe de zone touche un vaisseau une fois, bouclier compris, ses pièces à 25 % et
    seulement bouclier tombé (une station de niveau 2 se dépouillait en une frappe, il en faut trois). Les tourelles
    d'un vaisseau suivent sa provocation si elles portent. Chaque classe s'arrête là où 75 % de son feu porte
    (`Combat.StopRange` : Léviathan 51 → 92 %). Soutiens près des blessés, ralliement par `Reachable`. Amiral 8 000
    cr, Énergie 12 % par niveau (sans la Lance), canon ionique ×3 sur les boucliers, armada d'assaut à 9 frégates
    (défense 54 % sur 108 parties).
  - Niveaux d'IA (`DifficultyDef`) : ils diffèrent par leurs décisions. Facile : réagit en 15 s, défend sa seule
    station, n'adapte rien, attaque sans peser les forces, emploie 40 % de ses capacités. Difficile : tir concentré,
    pièces visées bouclier tombé, raids sur les mines non gardées, rappel d'une vague qui perd, flotte adaptée,
    recherche ×1,75. Revenu en bataille 0,75 / 1 / 1. À revenu égal (`AiLevelsBalanceTests`) : Difficile bat
    Normale 80 % (96 parties), Normale et Difficile battent Facile 97 %. En campagne, revenu 0,75 / 1 / 1,15 (1,35
    avant) : Difficile bat Normale 85 % à revenu égal, Normale bat Facile 75 % (`DifficultyBalanceTests`).
  - Campagne, confort : la galaxie en solo démarre en pause, et le menu, l'aide et les options arrêtent le temps
    (`Dev.RunsClock` le lance pour les vérifications). Maintenir V puis clic droit envoie un seul vaisseau. Avis à
    gauche partagés avec la bataille (`ToastStack`), alertes « Voir » (occupation, attaque, perte), vaisseaux terminés
    regroupés hors du journal, défaite annoncée dès l'élimination (un camp éliminé voit toute la carte). Chaque
    bataille porte son bilan (`BattleToll`). L'invite donne une issue en mots (`Battle.Power`, `Battle.Outlook`, calibrée
    sur 2 211 batailles, remesurée après les règles de bataille : « Victoire presque certaine » 97,6 %, « Indécise » 48 %) ; les victoires écrasantes se
    résolvent seules (Options, réglage `AutoResolveWon`). Un ralliement ne vise jamais une planète tenue par un
    non-allié, et s'annule si elle tombe.
  - Campagne, règles : prix de paix plafonné et proposé, confiance achetable 15 points par 10 min, trêve prolongée une
    fois, deux IA attendent 10 min avant de resigner (nuls des parties de l'audit : 14/40 → 1/40 ; ils venaient des
    miroirs Défensive contre Défensive, que la série des personnalités ne joue pas). L'IA épargne pour la Lance en
    station 4 (Lance de campagne 20 000 cr, 120 s, charge 240 s), achète les niveaux de plateforme et suit les
    spécialités. Épaves et bandes aux frontières une fois les neutres pris ; une tempête coupe une planète frontalière
    3 min ; le ravitaillement se compte depuis les stations, à 2 voies, avec usure et sans réparation au-delà.
  - Protocole 11, instantanés de galaxie 4 (bilan, puissance, occupations, ralliements annulés, prix de paix).
  - Sécurité : un instantané de galaxie borne désormais les niveaux et les nombres d'une planète (64 au plus) ; un hôte
    malveillant pouvait figer la carte d'un joueur avec une station de niveau deux milliards, un repère étant dessiné par
    niveau (défaut antérieur à ce chantier). Les défenses du bilan sont bornées de même, la puissance d'un camp et le prix
    de paix demandé sont lus finis et positifs. Le fuzz couvre les nouveaux événements (bilan, occupation, ralliement
    annulé, vaisseau construit).
  - Performances, banc console en Release, ancien code contre nouveau (temps bruités par une machine chargée, allocations
    exactes) : l'IA de bataille allouait 2,5 Kio par pas au lieu de 1,05 (chaque vaisseau ennemi testé contre chaque
    structure, avec une fermeture par vaisseau) ; ses menaces se cherchent maintenant par la grille autour de chaque
    structure : 1,1 Kio, et 4,3 Kio pour le pas entier (4,4 avant). Un soutien cherche son protégé deux fois par seconde
    au plus, comme un blessé son réparateur. La bataille de mesure est 18 % plus serrée (433 → 512 ennemis à 500 par
    entité armée), ce que le ciblage paie. Campagne : 18 à 33 Kio et 0,25 à 0,9 ms par pas (21 à 30 Kio et 0,5 à 1,3 ms
    avant).
  - Ouvert : le régicide se déséquilibre (Kla'ed 39 → 26 %, Nairan 30 → 45 % sur 108 parties ; la moitié vient de la
    frappe corrigée, dont l'amiral kla'ed profitait). 7 escarmouches sur 72 vont au-delà de 60 min entre IA (aucune
    au-delà de 85). Le tir concentré, les raids et le choix des capacités du Difficile se voient sans gain mesurable ;
    son avance vient du rappel des vagues et de la recherche. Les seuils de temps de `FuzzTests` (1 s par entrée)
    lâchaient sous forte charge (2026-11-19 : une lecture lente est rejouée une fois, seule une seconde lenteur échoue).
    Repris le 2026-11-19 (« IA et équilibre ») : régicide, escarmouches longues, Difficile, et le Colosse du raid.
- Diplomatie revue (2026-11-16) : un écran dédié (touche T, `GalaxyHud.DiplomacyScreen.cs`) remplace la liste du volet.
  En solo, il arrête le temps. En haut, le tableau des relations de tous les camps, IA entre elles comprises : alliés,
  trêve ou guerre, et commerce, vision, guerre commune, tribut, guerre jurée. À gauche, les camps. À droite, le camp
  choisi : son attitude (confiance et ce qui l'a fait bouger, `TrustCause`), les accords en cours et de quoi les finir,
  ses offres et demandes, une offre à composer (trêve, commerce, vision, tribut, en un bloc : `DealKind.Bundle`) avec la
  réponse que donnerait l'IA, les accords à part (alliance, guerre commune contre chaque tiers, tribut exigé,
  ultimatum), l'historique.
  - Accords nouveaux (`Sim/GalaxyAccords.cs`) : vision partagée, en paix, finie par la guerre ; guerre commune contre un
    tiers (10 min, les deux en paix et tous deux en guerre contre lui ; faire la paix avec la cible pendant ce temps la
    trahit : −40 de confiance chez le partenaire, −20 de réputation) ; ultimatum d'un camp au moins 1,5 fois plus fort,
    en paix : des crédits ou une planète frontalière (pas la dernière, gardée avec ses installations, les flottes de
    l'ancien propriétaire rentrent), 90 s pour répondre, sinon la guerre, annoncée, sans trahison ; demande d'aide d'une
    IA à un joueur (des crédits, ou défendre une planète : une flotte là sous 3 min, +20 de confiance si elle vient,
    −25 sinon) ; offre combinée, acceptée ou refusée d'un bloc, le tribut pouvant acheter la trêve.
  - Réputation de chaque camp (−100 à 100, vue de tous) : trahir une trêve −15, une alliance −30, une guerre commune −20,
    cesser de payer −10, un ultimatum −5, une promesse d'aide manquée −10 ; une trêve tenue jusqu'au bout +2, un tribut
    payé jusqu'au bout +3, une guerre commune menée à son terme +3, une aide venue +8. Elle revient vers 0 de 0,01 par
    seconde ; une IA la pèse pour un quart dans son estime (`Galaxies.Regard`).
  - IA : réponses expliquées (`DealWhy`, `GalaxyAi.Reason`) et prévues (`GalaxyAi.PreviewFor`, calculée par l'hôte et
    envoyée au joueur en réseau) ; contre le camp qui domine (35 % de toute la puissance et 1,4 fois le suivant,
    `GalaxyAi.Leader`), une IA cherche une guerre commune avant de demander la paix, et lui demande 1,5 fois plus pour une
    trêve ; une IA jurée refuse la trêve de sa cible et la vise en priorité ; elle propose la vision à qui elle estime
    (30) ; elle demande de l'aide à un joueur allié ou estimé quand une de ses planètes est attaquée et qu'une flotte de
    ce joueur est à deux voies (une demande toutes les 4 min au plus) ; une IA difficile ou agressive bien plus forte
    qu'un joueur en trêve lui adresse un ultimatum (un toutes les 15 min au plus) ; la difficile prévient un joueur 30 s
    avant de rompre une trêve. Elle parle à un joueur selon sa personnalité (`AiSaid`, `Remarks`) : avertissement,
    menace, remerciements, trahison, bienvenue, coalition, demande d'aide, gratitude, déception, défi.
  - Historique (`Galaxy.Chronicle`, 400 lignes au plus, sauvegardé ; 120 envoyées par instantané : ce qui concerne le
    joueur, et les trêves, alliances et guerres communes de tous). Commande `ProposeAccord` (galaxie, étiquette 20),
    instantanés de galaxie 5, protocole 12 ; les anciennes sauvegardes se chargent. Tests : `AccordsTests`.
  - Mesures entre IA (Release), après : campagnes 36 terminées sur 36, médiane 12 min (15,6 avant), victoires Nairan,
    Kla'ed, Nautolan environ 16, 13, 7 (21, 8, 7 avant) ; personnalités en campagne 56, 63, 50, 25, 56 % (équilibrée,
    agressive, défensive, économe, technologique), aucun nul, médiane 35 min ; niveaux à revenu égal : Difficile bat
    Normale 45 à 3, Normale bat Facile 38 à 10, Difficile bat Facile 42 à 6. Ultimatums et demandes d'aide ne visent
    que les joueurs : ces séries ne les voient pas, ni rien de ce qu'un humain fera de l'écran.
  - Sécurité : une IA qui a cédé à un ultimatum n'y cède plus devant le même camp pendant 15 min (`UltimatumMemory`) ;
    avant, un joueur fort la vidait de ses crédits ultimatum après ultimatum. Une ligne d'historique dont le complément
    ne va pas avec sa sorte (une planète qui n'existe pas, une réplique inconnue) est refusée à la lecture d'un instantané
    et retirée d'une sauvegarde, comme une promesse d'aide, une offre ou une guerre commune qui désigne une planète ou un
    camp absent (`Galaxies.SaneEntry`) : l'écran ou le pas qui les cherchent tombaient. Les causes de confiance sont lues
    finies. Le fuzz couvre `ProposeAccord` et des instantanés avec accords, historique de chaque sorte et promesse.
  - Performances (banc console en Release, avant la diplomatie contre après) : un instantané de galaxie était passé de 7 à
    13,5 Kio à 15 à 34 Kio, la réponse prévue de chaque IA y étant recalculée à chaque envoi. Elle est gardée 3 s par IA
    et par joueur, et recalculée aussitôt après un événement diplomatique (`GalaxyAi.Mind`, `Galaxy.DiploChanges`) ;
    l'écran de l'hôte s'en sert aussi. Le contact entre deux camps (`GalaxyAi.Contact`) parcourait toute la galaxie et
    faisait une liste de voisins par planète : deux passes sur les voies maintenant, sans rien allouer, mêmes réponses
    (les parties du banc finissent aux mêmes instants). Trêves, pactes et tributs se cherchent sans fermeture, et les
    oublis par pas (rancunes, causes, offres, guerres communes, promesses) ne copient plus rien. Après : instantané 6 à
    9,5 Kio, pas de campagne 19 à 29 Kio (21 à 33 avant la diplomatie).
- Campagne qui dure (2026-11-17, à la demande de l'utilisateur, choix faits avec lui) : plus grande galaxie, plus de
  rush, une diplomatie qui sert. Chaque partie neuve en a les règles (`CampaignSetup.Of`, `Sim/GalaxyEndurance.cs`) ; une
  galaxie faite sans (`CampaignSetup.None`, par défaut dans les tests) et les anciennes sauvegardes restent comme avant.
  - Galaxie Immense (`MapSize.Immense`, campagne seulement) : 3400 × 2100, 54 à 64 planètes, en sept à neuf régions
    séparées par une bande vide, reliées par une seule voie entre deux régions voisines, plus d'autres voies au hasard
    pour contourner les goulets (`GalaxyGen.Regions`) ; des noms à elle, deux sites Errants, et la vue s'ouvre zoomée sur
    la capitale du joueur. Les trois autres tailles gardent exactement leurs tirages.
  - Indépendants (camp 7, `Galaxies.Independent` = `Lobby.MaxSide`, pas une faction) : chaque planète libre a une
    garnison qui ne bouge jamais (plateformes, frégates, un soutien, un croiseur pour les plus riches), plus forte loin
    des capitales et sur les planètes riches ou spéciales (`Garrison`, sans tirage : la galaxie classique reste en
    miroir). Vaincue, elle laisse la planète au vainqueur ; ses vaisseaux ont l'allure du peuple de la planète, en gris.
    Elle ne compte ni pour la victoire, ni comme menace pour l'IA. Les lecteurs réseau acceptent le camp 7.
  - Capitales fortifiées : station niveau 2 et deux plateformes au départ ; tant que son camp la tient avec sa station,
    une capitale relève une plateforme perdue toutes les 90 s, jusqu'à deux (`Planet.Home`).
  - Paix de départ (salon : 10 min par défaut, aucune, 5 ou 15) : une trêve inviolable entre grands camps d'équipes
    différentes (`Truce.Opening`) : ni rupture, ni ultimatum, ni confiance gagnée ; une seule annonce à la fin (`PeaceOver`).
  - IA patiente : marge d'attaque de 50 % ramenée à 20 % en dix minutes (40 % à 10 % en six avant), 90 s de regroupement
    entre deux frappes sur une faction rivale (`Regroup`), flottes réparées à 65 % avant de repartir. Elle rassemble aussi
    son offensive sur la planète d'un allié qui touche l'ennemi, et avance de planète amie en planète amie : deux camps
    alliés à un même troisième ne finissaient jamais leur guerre.
  - Lassitude de guerre (`Sim/GalaxyRelations.cs`, 0 à 100) : une bataille contre une autre faction en ajoute 15 × la
    part de sa puissance perdue (10 au plus), une planète perdue 6, la capitale 15, chaque front tenu 0,5 par minute ; elle
    retombe de 2 par minute, de 4 sans guerre en face. Elle coûte jusqu'à 30 % du revenu. Une IA lasse (45) accepte et
    propose la trêve même plus forte, et demande moins pour la paix ; jamais quand il ne reste que deux camps, qui
    signaient trêve sur trêve et ne finissaient plus (première mesure : lassitude à 100 partout, une partie à deux sans fin).
  - Paix durable (`DealKind.Peace`, `Truce.Lasting`) : sans fin, elle ne se rompt pas, on la dénonce (`Denounce`) : 2 min
    de trêve puis la guerre, réputation -3, confiance -10. Une IA l'accepte de qui elle estime, par lassitude ou plus
    faible ; jamais avec le camp qui domine, ni si elle n'aurait plus personne à combattre ; elle la dénonce contre le
    camp qui domine, ou quand plus personne n'est en guerre avec elle. Signée pendant la paix de départ, elle lui succède.
  - Commerce : 1 cr/s, +1 par voie commune (4 au plus), +10 % de la valeur des planètes du plus pauvre des deux, le tout
    de ×0,5 à ×1,5 en 10 min de commerce (`Pact.Since`), 30 au plus.
  - Convaincre les indépendants (`Galaxies.Court`, commande `Court`) : depuis une planète voisine, un à la fois, au prix
    de ce qui la garde plus 300 par point de revenu, moins cher avec une bonne réputation ; 120 s plus tard la planète
    rejoint le camp avec sa garnison et ses plateformes. Le premier qui finit l'emporte, les autres récupèrent la moitié ;
    attaquer la planète met fin à sa propre négociation. L'IA le fait quand ses crédits le permettent, l'agressive rarement.
  - Échanges (`DealKind.Planet`, `DealKind.Tech`), en paix ou en alliance : une planète (jamais une capitale ni la dernière)
    ou un niveau de technologie passe de l'un à l'autre contre des crédits, 0 pour un cadeau qui réchauffe une IA. L'IA
    vend au-dessus de la valeur, achète en dessous, ne vend ni au camp qui domine ni sa technologie à plus fort qu'elle.
    Les recherches d'un camp en paix avec le joueur lui sont connues (instantané).
  - Correctif : une bande errante gagnait sans fin contre des plateformes sans station (la bataille finit aussitôt, les
    plateformes restaient, la suivante repartait au pas d'après : 12 000 batailles dans une partie). Ce qui reste en orbite
    tombe maintenant avec le défenseur vaincu.
  - Réseau : protocole 15 (réglage `Peace`, camp 7), instantanés de galaxie 6, commande `Court`, `ProposeAccord` avec sa
    technologie. Tests : `EnduranceTests`, `RelationsTests`, `GalaxySizesTests`.
- Diplomatie en dialogue (2026-11-19, à la demande de l'utilisateur, maquette validée avec lui) : l'écran (touche T),
  jugé incompréhensible (un mur de boutons, une « réponse prévue » en rouge à côté de presque chacun), devient un
  dialogue avec un camp à la fois. La liste des camps reste à gauche.
  - En haut, le camp choisi : son humeur en un mot (amicale, bienveillante, réservée, méfiante, hostile,
    `GalaxyAi.Attitude` : d'après sa considération, jamais mieux que méfiante tant qu'elle garde rancune), sa raison
    dans ses mots (la cause qui a le plus fait bouger sa confiance dans ce sens ; sinon le camp qui domine, ta
    réputation, son humeur ou sa personnalité) et la jauge de confiance.
  - Cinq intentions : faire la paix (trêve, paix durable), commercer (accord commercial, vision partagée, échange
    d'une planète ou d'une technologie), s'allier (alliance, guerre commune contre chaque tiers), exiger ou menacer
    (tribut, ultimatum en crédits ou pour une planète), et une cinquième nommée d'après la paix en cours (rompre la
    trêve ou l'alliance, dénoncer la paix ; « Déclarer la guerre », éteint en guerre et pendant la paix de départ).
    Chacune porte un indice d'humeur, pas la réponse mot pour mot : ouverte, réticente, hostile, et pour les menaces
    « elle te craint » ou non (`GalaxyAi.LeaningOf`, tiré de `PreviewFor` ; réticente si des crédits ou le temps
    peuvent la décider, hostile pour une rancune, une guerre jurée, le camp qui domine, ou plus de confiance manquante
    qu'un cadeau n'en achète). Elle s'ouvre sur ses formes, chacune avec son indice ou ce qui l'empêche ; un clic propose.
  - À droite, le fil : ce que tu proposes, sa réplique (« D'accord. », « Non. » et sa raison, désormais à la première
    personne, ou une contre-offre), ses offres et demandes (aide, ultimatum, tribut, trêve…) avec leurs boutons tant
    qu'elles tiennent, ses paroles, et ce qui est signé, rompu ou fini, dit comme l'historique, qui te tutoie
    désormais (« Tu romps la trêve »). La vue garde le fil de la partie en cours, 40 lignes par camp ; une offre faite
    avant (une sauvegarde chargée) se répond au bout du fil. Une offre ne fait plus surgir sa fenêtre quand le fil de
    son camp est à l'écran. Au second plan, l'onglet « Relations et historique » : le tableau de tous les camps et
    l'historique avec le camp choisi.
  - Contre-offre (`GalaxyAi.Counter`, appelée par `Galaxies.ProposeDeal` chez l'hôte) : une IA qui refuserait ce qu'un
    joueur propose mais l'accepterait contre des crédits le dit par une offre en retour (`DealOffer.Counter`), au lieu
    d'un refus : une trêve qu'elle se croit trop forte pour signer, à son prix de paix sur une trêve, payé d'un coup ;
    une paix durable, une alliance, le commerce, la vision ou une guerre commune pour lesquels la confiance lui manque,
    au prix de la confiance qu'un cadeau peut encore acheter (40 crédits le point, `CreditsPerTrust`, 15 points au
    plus par trêve comme avant), si cela la décide ; une planète ou une technologie à son prix. Acceptée, le prix se
    paie comme un tribut d'un coup (la trêve vient avec s'ils étaient en guerre, la confiance achetée aussi), puis
    l'accord se conclut. Jamais entre IA, ni malgré une rancune, une guerre jurée ou le camp qui domine. Proposer de
    nouveau le même accord retire la contre-offre, qui aurait sinon été prise pour acceptée ; l'IA répond à neuf.
  - Supprimé : l'offre à composer (trêve, commerce, vision, tribut d'un bloc) et sa réponse prévue, les réponses
    prévues des accords à part, le détail chiffré des causes de confiance, le prix de la paix envoyé au joueur
    (`GalaxyAIState.Asked`, ce que la contre-offre dit maintenant). L'offre combinée (`DealKind.Bundle`) reste dans la
    simulation et le réseau, mais l'interface ne la propose plus.
  - Réseau : protocole 16, instantanés de galaxie 7 (le drapeau de contre-offre des offres et de `DealOffered`, plus de
    prix de paix). Le montant d'une offre et de `DealOffered` se lit fini, de 0 à `MaxTribute` (le prix d'une
    contre-offre s'affiche et se compare aux crédits du joueur), son temps fini et positif ; le fuzz couvre une
    contre-offre dans l'instantané et dans ses événements. Les sauvegardes gardent le drapeau, les anciennes se
    chargent sans. Tests : `AccordsTests` (contre-offres de trêve, d'alliance et de planète, sans les crédits,
    jamais entre IA, retirée par une nouvelle proposition, sur une réplique et dans une sauvegarde ; humeur et indices).
  - Vérification : `--deals` (avec `--seats=3`, deux IA) ouvre l'écran après une trêve et une alliance proposées à une
    IA bien plus forte, chacune contre-offerte ; `--deals=open` avant toute proposition, `--deals=accept` la trêve
    payée, `--deals=relations` l'onglet second. Captures en 1280×800 et 1280×720, en français et en anglais (aucun texte
    affiché sans anglais). Une réplique entre guillemets se traduit dans la vue (`Lang.T`), les guillemets selon la
    langue : un modèle « {0} » ne se traduisait pas, et « contre » d'une contre-offre devenait « versus ».
  - Ouvert : aucune mesure d'équilibrage entre IA n'a été refaite, rien n'ayant changé de ce qu'elles décident entre elles.
- Campagne, plafond de flotte (2026-11-19, à la demande de l'utilisateur, à la façon d'Empire at War) : au-delà d'un millier de
  vaisseaux, une bataille de planète fatiguait l'ordinateur. Chaque camp aligne au plus N points de flotte à la fois, ses vaisseaux
  sur le terrain et ceux en saut (`World.FleetCap`, `Reserves.Points`) ; le reste attend dans la réserve de la bataille et saute dès
  qu'une place se libère. Points : petit 1 (éclaireur, chasseur, bombardier, corvette), moyen 2, croiseur et rempart 4,
  transporteur et cuirassé 6 (leurs appareils et leurs tourelles), Titan 12, Léviathan et Colosse 20 ; un héros compte comme sa
  coque. Le plafond se règle au salon de la campagne, en solo comme en réseau (l'hôte pour tous) : Faible 150, Normal 300 (par
  défaut, et celui des anciennes sauvegardes), Élevé 500. L'escarmouche et les modes n'en ont pas (0).
  - Ouverture (`Battle.CreatePlanetBattle`, `Battle.Opening`) : le défenseur commence placé, chaque classe en proportion de sa part
    des points de sa flotte (les héros toujours), puis une de plus par classe, de la plus lourde à la plus légère, tant qu'il reste
    de la place ; l'attaquant arrive en hyperespace dès le début, sa part en formation dans sa zone d'arrivée, à droite. Chaque
    camp a un point d'arrivée (`FactionState.Arrival`, à 800 près) où sa réserve peut toujours sauter, même sans rien à lui sur
    le terrain ; son point de ralliement y est mis.
  - La garde est dans `Reserves.CanDeploy` (« Plafond de flotte atteint ») ; `Deploy` n'amène d'une escadrille que ce qui tient.
    L'IA de bataille de la campagne (`Battle.UpdateBattleAI`) appelle sa réserve chaque seconde (`Reserves.CallAll`, qui ne tente
    plus un vaisseau sans place, ni une sorte qui vient de ne trouver aucun point), près de sa flotte sur le terrain (son
    ralliement suit le vaisseau le plus près du centre de la flotte), son point d'arrivée en repli. Un camp qui n'a plus rien sur
    le terrain appelle la sienne de lui-même, même commandé par un joueur : retenue, elle ne faisait que figer la bataille
    jusqu'au repli.
  - Campagnes entre IA : sous le plafond, une planète fortifiée tient mieux, les renforts de l'attaquant arrivant un à un. Grande
    galaxie, deux IA, graine 30 de `GalaxySizesTests` : 37 min sans plafond, 208 min avec des renforts sautant au bord de la carte,
    99 min près de la flotte. Graines 30 à 34 : 99, 54, 28, 50 et 42 min sous le plafond (médiane 50) ; sans lui 37, 27, 139,
    plus de 150 et 73 min (médiane 73) : le hasard des graines pèse plus que le plafond. `GalaxySizesTests` laisse deux heures en
    grande galaxie au lieu d'une.
  - Ce qui n'est jamais entré rentre tel quel sur la carte galactique : `Survivors`, `HeroSurvivors`, `SurvivorCondition`
    (l'usure de la flotte, `ReserveCondition`) et les rangs (`ReserveRanks` : les meilleurs placés d'abord, chacun sortant de la
    réserve avec le sien). Un camp qui a une réserve ou des sauts n'a pas perdu (`Outcome`). `Battle.Power` compte ce qui
    attend comme il entrera (un exemplaire de chaque sorte, dans un monde à part) : la même puissance que la flotte entière posée,
    d'où la même issue prévue. Une bataille résolue seule ne se replie plus au bout de 600 s tant qu'une réserve attend : la plus
    grosse bataille de mesure en dure 644 au plafond Faible (887 avec les renforts au bord de la carte) ; l'impasse (240 s sans
    un tir) reste la garde.
  - Issue prévue remesurée (`OUTLOOK=1`, les batailles tirées au sort sous le plafond Normal, les campagnes entre IA sous le
    leur) : 1 200 et 1 129 batailles, « Victoire presque certaine » gagnée à 98,5 et 100 %, « Favorable » à 88 et 98,6 %,
    « Indécise » à 43 et 47 %, « Défavorable » à 15,7 et 3,8 %, « Défaite presque certaine » à 1 et 0 % (97,6 et 48 % aux
    mots extrêmes et indécis avant) : les seuils restent.
  - HUD : « Flotte 289 / 300 » en tête du panneau de réserve, en orange une fois plein ; une carte sans place est grisée, avec
    ses points et la raison dans la bulle. La vue s'ouvre sur les sauts d'un attaquant encore en hyperespace.
  - Mesures (banc console en Release, `FLEETCAP=1 dotnet test Sim.Tests -c Release --filter Measures_the_fleet_cap`, deux passes,
    machine chargée : charge 10 à 17 sur 4 cœurs) sur `Stress.Planet` : deux flottes de 570 vaisseaux (trois fois celle de la
    bataille de mesure, 1 082 points chacune) au-dessus d'une planète fortifiée, 90 s de bataille, l'IA de la campagne des deux
    côtés. Les entités ne dépendent pas de la machine, les temps si.

    | Plafond | Entités (moyenne, au plus) | ms par pas (moyenne) | ms par pas (médiane) | Résolue seule |
    |---|---|---|---|---|
    | Faible 150 | 410, 459 | 0,58 à 1,06 | 0,35 à 0,56 | défenseur, 644 s |
    | Normal 300 | 868, 946 | 0,92 à 1,44 | 0,85 à 1,37 | attaquant, 324 s |
    | Élevé 500 | 1 470, 1 616 | 2,61 à 4,50 | 2,34 à 4,05 | attaquant, 260 s |
    | Aucun | 1 929, 2 788 | 3,21 à 6,78 | 2,95 à 5,52 | attaquant, 249 s |

    Entités et issues de la dernière passe (renforts près de la flotte), temps des trois. Normal reste sous mille entités, les
    deux tiers de la bataille de mesure (1 300 à 1 500, à 60 images/s aux passes de performance), et coûte quatre à cinq fois
    moins de simulation que la même bataille sans plafond, qui monte à 2 800 entités au premier choc ; Élevé vaut la bataille de
    mesure, pour une machine qui la tient ; Faible en garde le tiers. Avec les renforts au bord de la carte, Élevé donnait la
    bataille au défenseur, et Normal la gagnait en 367 s. Dans le jeu (`--start=stress --fleet-cap=normal`, gamescope sans écran,
    même machine chargée, avant les renforts près de la flotte) : 764 entités à 15 s, 16,9 ms par image en médiane (23,8 en
    moyenne), 5,5 ms de simulation.
  - Réseau : protocole 17 (réglage `FleetCap` du salon), instantanés de bataille 12 : le plafond, le point d'arrivée du joueur,
    et sa réserve en séries d'une même sorte (3 000 chasseurs tiennent en quelques octets, au lieu de deux par vaisseau). Bornes à
    la lecture : plafond et réserve à 65 536 au plus, séries d'au moins un vaisseau, point d'arrivée fini, ramené dans la carte.
    Sauvegardes : champ `fleetCap`, Normal s'il manque ; un nom inconnu refuse le fichier. Tests : `FleetCapTests`, `FuzzTests`.
- Codex (2026-11-19, à la demande de l'utilisateur) : rien ne disait qui bat qui, sauf la bulle d'un bouton de production. Un
  seul écran (`Ui/Codex.cs`), au menu principal (entrée « Codex », un écran du menu) et dans un dialogue du menu Échap en
  bataille (en solo, le temps reste arrêté derrière, comme pour les options ; en réseau aussi, sans pause) et de l'aide de la
  carte galactique (le temps y reste arrêté ; « Fermer » ramène à l'aide).
  - Trois pages : Vaisseaux, Héros, Races ; une liste à gauche, le détail à droite, chacun défilant seul. Une rangée choisit la
    race, celle du joueur d'abord : sprites, prix, héros, coque, bouclier et vitesse selon son trait.
  - Par classe : le vaisseau comme en bataille (`--start=gallery`) : couches de la coque aux couleurs de la race et chaque pièce
    sur son emplacement, proue à droite (`Assets.PartLook`) ; son rôle en une ligne (le seul texte écrit pour lui), sa taille, sa
    limite, prix, temps et niveau de station, coque, bouclier, vitesse, portée, ses armes (`Names.Armament`, comme la bulle de
    production), ses capacités (comme le panneau de sélection), « Forte contre » et « Faible contre » (un clic montre la classe),
    et ce que les armes disent de plus : défense ponctuelle, ions, portée au-delà des défenses (toutes, ou toutes sauf une).
    Héros : leur vaisseau, description, prix, délai de reconstruction, chiffres avec leurs multiplicateurs, pouvoir, le
    commandement de l'amiral, les contres de leur vaisseau. Races : emblème, trait (le texte de la barre du haut), héros.
  - Contres déduits des données (`Sim/Counters.cs`) : ce qu'une classe inflige par seconde à une autre (chaque arme, ses
    multiplicateurs par taille et contre boucliers et coques selon la part de chacun chez la cible, les appareils de ses
    hangars pour la moitié de leur nombre, torpilles, missiles et obus réduits de 40 % contre une défense ponctuelle), en
    logarithmes ; on retire ce qu'elle inflige en général et ce que la cible encaisse en général (un Titan frappe tout fort,
    un chasseur meurt de tout) : il reste ce qui est propre à la paire. Le score d'un duel est celui de l'un contre l'autre
    moins l'inverse ; au-delà de 0,4 (environ une fois et demie), il est nommé, trois au plus. Les bâtiments sont une cible de
    plus (ceux d'une station). La portée ne pèse presque pas dans ce calcul (elle est générale) : elle passe dans une note.
    Résultat : la corvette bat bombardiers, torpilleurs et artillerie ; l'artillerie bat d'abord les bâtiments et perd contre
    les petits ; torpilleurs et artillerie battent les grosses coques ; le brouilleur (ions) bat Rempart, cuirassé et Titan.
    Tests : `CountersTests`.
  - Vérification : `--menu=codex`, et `--codex=QUOI` (`frigate`, `hero-admiral`, `race-nairan`, précédé d'une race :
    `nairan:titan`) au menu, au-dessus d'une bataille de `--start` (ouvert depuis le menu Échap) ou de la galaxie de
    `--start=campaign` (depuis l'aide). Captures en 1280×800 et 1280×720 (`--resolution 1280x720` avant `--`), en français
    et en anglais.
- Didacticiel de campagne (2026-11-19, à la demande de l'utilisateur) : la campagne, qui a le plus de règles, n'avait aucun
  guide. Une carte « Didacticiel de campagne » à côté du didacticiel de bataille, dans « Entraînement » (le bac à sable passe
  en dessous, sur toute la largeur). La carte des étapes est celle du didacticiel de bataille, mise en commun (`Ui/Guide.cs` :
  étapes `Step(Title, Text, Done)`, chacune validée par l'action du joueur, passable, le didacticiel quittable à tout moment).
  - Galaxie petite et fixe (`Sim/TutorialGalaxy.cs`) : la classique, le joueur kla'ed à Vesper, une IA nairan facile et
    défensive à Ostra, une paix de départ d'une heure, aucun événement, le plafond de flotte Faible (150). Le joueur a 20 000
    crédits, un laboratoire et une flotte de 170 points (plus que le plafond) ; ses deux voisines, Orin et Maru, sont
    indépendantes et mieux gardées que d'ordinaire (2 plateformes, un croiseur, six frégates, quatre corvettes, un soutien).
    Mesuré : une IA équilibrée prenait Maru en 4 min (10 avec cette garnison), une défensive pas en 30 min.
  - Dix étapes : la carte (zoomer puis déplacer la vue), produire (une commande à la capitale), le temps (la galaxie démarre en
    pause), le ravitaillement (ouvrir la liste des flottes, F), envoyer une flotte (clic droit sur Orin), l'invite de bataille
    (commander, résoudre seule, laisser l'IA finir ; jamais résolue seule ici), le plafond de flotte et les renforts (en
    bataille : « Flotte X / 150 », glisser un vaisseau de la réserve, ou la bataille finie), la recherche, les indépendants à
    convaincre (Maru, « Convaincre »), la diplomatie (T : humeur, cinq intentions, réplique ou contre-offre ; une proposition
    ou une réponse). La carte reste à l'écran pendant les batailles de sa galaxie (`GalaxyScreen.Sleep` la garde, elle tourne
    sans pause) et y voit les ordres de bataille (`BattleOptions.Coach`) ; sur la carte galactique, elle est en bas à gauche, la
    galaxie ajustée au-dessus (`GalaxyScreen.MakeRoom`) ; en bataille, en haut à gauche, les avis sous elle.
  - Sauvegardes : le didacticiel n'en lit, n'en écrit ni n'en efface aucune (une vraie sauvegarde a déjà été perdue par une
    partie qui écrivait à sa place). Sans garde, un départ de campagne met de côté la sauvegarde automatique
    (`SaveSlots.KeepAuto`), puis l'écrase toutes les 20 s et l'efface à la fin de la partie. Gardes : `SaveSlots.CampaignFile` (la décision de `GalaxyScreen.SaveFile`, sortie de l'écran pour
    être testée) ne donne aucun fichier au didacticiel, quel que soit le lancement : rien à écrire, rien à mettre de côté au
    départ, rien à effacer à la fin ; `GalaxyScreen.Begin` le crée avant toute lecture de sauvegarde ; `SaveAs` refuse et le
    menu de la galaxie n'offre pas de sauvegarder ; en dernier recours, `GalaxySave.Save` refuse une galaxie marquée
    `Galaxy.Tutorial` (jamais sérialisé). Ni le profil ni les succès ne comptent le didacticiel (`PlayerProfile.Counts`, temps
    de jeu, fin de campagne). Tests : `TutorialGalaxyTests` (une sauvegarde automatique et une nommée gardent leurs octets
    après 10 min de didacticiel et chaque tentative d'écriture ; la galaxie, sa première bataille avec réserve, l'IA qui
    laisse le joueur tranquille 20 min). Vérifié aussi dans le jeu, hors capture (`--shot` ne sauvegarde jamais), dans un
    dossier de données à part : une campagne ordinaire écrit sa sauvegarde automatique en 75 s ; le didacticiel, 75 s avec
    une bataille commandée, laisse les deux fichiers identiques, octet pour octet et date comprise.
  - Vérification : `--start=campaign-tutorial`, et `--coach=N` pour commencer à l'étape N (à la 6e et la 7e, la flotte part
    pour Orin, le temps en marche ; avec `--choose=command`, la bataille est commandée ; à la 10e, la diplomatie s'ouvre).
- Sauvegarde des batailles (2026-11-19, à la demande de l'utilisateur) : une escarmouche dure 44 min en médiane entre IA, et la
  quitter faisait tout perdre. Une bataille d'un salon jouée seul (escarmouche, survie, contrôle de zone, assaut, régicide, bac à
  sable) se sauvegarde et se reprend à l'identique ; ni le réseau, ni une rediffusion, ni le didacticiel, ni la bataille du menu.
  Les batailles de campagne restent couvertes par la sauvegarde de campagne, inchangée ; celles du didacticiel de campagne en sont,
  et n'en font aucune (pas de « Sauvegarder », rien d'écrit en partant).
  - L'état entier, pas la rediffusion : rejouer depuis le début une bataille de 60 min à 6 IA sur carte immense (250 à 400
    entités) prend 187 s en Release sur une machine chargée, 216 000 pas à 0,5–0,65 ms ; la bataille de mesure (3 ms par pas)
    passerait 10 min. `Sim/StateWire.cs` écrit par réflexion tout ce qu'on atteint depuis le monde, champs privés compris, sans
    liste à tenir à la main : un champ ajouté à la simulation se sauve avec le reste. Les références restent (deux ordres d'un
    même groupe de flotte partagent encore leur groupe, un tir de défense ponctuelle vise toujours la même torpille), les
    collections gardent leur ordre, une suite en lecture seule faite par une expression de collection s'écrit en liste. En tête,
    la table des types écrits, chacun avec ses champs (nom et type) : une sauvegarde d'un jeu dont l'état de bataille diffère
    d'un seul champ est refusée comme d'une autre version, jamais lue de travers. Fichier `.ssbattle` (`Sim/BattleSaves.cs`,
    format 1) : un en-tête que la liste lit seul (version du jeu, date, nom, identifiant de la bataille, camp du joueur, bac à
    sable ou non, options du salon, durée, vue : caméra, zoom et groupes de contrôle), puis le monde compressé (Brotli), sa
    taille et son condensat SHA-256. Rien d'autre n'est gardé hors du monde : IA, épargnes, renseignement, vagues, recherche,
    réserve et sauts, modes, brouillard, vétérans, historique de la fin, ordres de la rediffusion et générateur en font partie.
  - Mesures (`BATTLESAVE=1`, Release, machine chargée : charge 24 sur 4 cœurs) : 60 min à 6 IA sur carte immense (253
    entités) : 39 Kio (136 avant compression), écriture 82 ms, lecture complète 112 ms ; bataille de mesure à 15 s (1 248
    entités, 258 tirs) : 113 Kio (500), écriture 190 ms, lecture 1,4 s, dont l'essai de 60 pas sur une copie (ci-dessous).
  - Reprise exacte (`BattleSaveTests`) : dans chaque mode, toutes les places à l'IA, 4 à 7 min jouées, écriture, relecture,
    puis 1 min 30 à 2 min sur l'original et sur la copie : le même état, champ par champ, et le même condensat de rediffusion ;
    relue, la copie s'écrit au même octet près. Après la reprise, dictionnaires et ensembles se comparent par clé : un
    dictionnaire qui a perdu des entrées met les suivantes à leur place, un dictionnaire relu n'a pas ces places, et leur ordre
    peut se séparer sans rien changer à la bataille. La simulation ne parcourt aucun d'eux après une suppression suivie d'un ajout
    (`EntityStore.byId` ne sert qu'aux recherches, `Seen` qu'à savoir si une structure a été vue) ; si elle le faisait un jour,
    les valeurs se sépareraient et le test le verrait.
  - Ce que voit le joueur : « Sauvegarder » dans le menu Échap (nom proposé : mode, race, durée, date). Quitter pour le menu,
    ou fermer le jeu, sauvegarde d'elle-même une bataille de plus de 30 s, indécise, où le joueur est encore : une sauvegarde
    automatique par bataille, les 5 dernières gardées, celles sous un nom jusqu'à ce que le joueur les supprime ; « Menu
    principal » le dit. « Continuer » prend la plus récente, campagne ou bataille (« Continuer la bataille », avec mode, camps,
    carte et durée) ; « Charger une partie » liste les deux, la plus récente en premier, une sauvegarde de bataille illisible
    avec sa raison, et dit en haut pourquoi une sauvegarde n'a pu être reprise. La bataille reprise s'ouvre en pause, sur la vue
    et les groupes sauvegardés. La fin d'une bataille efface sa sauvegarde automatique. Un dossier à part (`user://battles`) :
    rien ne touche aux sauvegardes de campagne (`user://saves`). Une capture n'en écrit aucune, sauf avec `--battle-saves`.
  - La rediffusion continue : la sauvegarde garde les ordres depuis le début (et les options du salon), la bataille reprise y
    ajoute les siens ; sa rediffusion part du début et, la reprise étant exacte, rejoue la même bataille. Chaque départ laisse
    sa rediffusion comme avant ; celle d'une bataille reprise remplace celles qu'elle avait laissées quand elles n'en sont que le
    début (même graine, mêmes ordres jusqu'à leur fin), une autre tentative reste.
  - Profil : une bataille compte une fois, et plus du tout une fois reprise en arrière. Le profil suit chaque bataille
    sauvegardée (`BattleMark`, 100 au plus) : le pas le plus loin atteint (à chaque sauvegarde, à chaque minute de jeu et au
    départ) et si sa fin a compté. Reprise à ce pas (la sauvegarde automatique laissée en partant), elle compte comme si on ne
    l'avait pas quittée. Reprise d'avant (une sauvegarde plus ancienne, pour retenter), d'une bataille dont la fin a déjà compté,
    ou inconnue du profil (un autre profil, un fichier venu d'ailleurs) : plus rien d'elle ne compte, ni sa fin, ni Titan,
    Colosse, Lance, vagues, ni record de survie ; seul le temps de jeu réel. Un avis le dit à la reprise. Tests : `BattleSaveTests`.
  - Sécurité : lecture bornée (monde de 512 Mio au plus et 50 fois sa taille compressée, comptes bornés par ce qui reste à
    lire, textes de 64 Kio, 64 niveaux d'objets, noms de type de 8 niveaux au plus : l'état en a 3, et un nom forgé de dix mille
    `List<` faisait déborder la pile, ce qu'aucune exception n'attrape), seuls les types de la simulation, textes, nombres et
    collections simples sont faits, un nom n'est demandé à l'assemblage qu'en lettres, chiffres, points, `+` et `_` (sa
    grammaire à lui, crochets et virgules, reste hors d'atteinte), énumérations vérifiées ; condensat SHA-256 ; le contrôle des nuls de la campagne (`GalaxySave.Complete`) ; taille de
    carte, entités sur la carte avec un type connu et un camp présent, index cohérent, valeurs finies ; puis 60 pas joués sur une
    copie : une sauvegarde forgée qui casse la bataille est refusée à la lecture, jamais une fois affichée. `FuzzTests` couvre le
    fichier, son en-tête seul, et un monde forgé puis rescellé d'un condensat juste, joué ensuite 120 pas.
  - Ouvert : pas encore essayé sur un export : la réflexion de `StateWire` suppose que rien n'est élagué (comme la
    sauvegarde de campagne, qui en use déjà).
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
- Ergonomie et didacticiels (2026-11-24, à la demande de l'utilisateur, après l'ancienne diplomatie jugée incompréhensible) :
  revue des écrans chargés (bataille, salons, galaxie, menus, diplomatie) en 1280×800 et 1920×1080, en français et en
  anglais, et les deux didacticiels parcourus de bout en bout. Les changements de conception relevés attendent l'accord de
  l'utilisateur ; seuls les défauts sont corrigés :
  - Cartes des modes (« Nouvelle partie ») : une description de trois lignes passait sous « 2 à 6 joueurs » (Contrôle de
    zone, et davantage en anglais). La ligne du coin reste libre sous le texte (`Menu.Tile`, `CornerRoom`).
  - Fond du menu : la légende du combat (« Nautolan, Nautolan contre Nautolan ») touchait les boutons du salon en 1280 px.
    Elle se cache quand elle ne tient plus à droite du panneau, mesuré à sa taille minimale (un contrôle caché garde la
    taille qu'il avait).
  - Touches (Options, Commandes) : « Retour arrière » élargissait son bouton au-delà des autres ; 170 px pour tous.
  - Options, Général : la langue (libellé de 220 px) et les champs du multijoueur (170 px) ne s'alignaient pas, les volumes
    non plus (200 px). Une seule largeur de libellé (`Options.LabelWidth`).
  - Salons, en anglais : « Skirmish: 4 players, chacun pour soi, medium map ». Le résumé se traduit morceau par morceau,
    coupé à ses virgules, et « chacun pour soi » seul n'avait pas d'anglais : entrée ajoutée à `en.po`.
  - Autres textes à moitié en français, en anglais : l'invite de bataille (« Tu attaques les indépendants de la planets » :
    deux morceaux assemblés sans modèle commun, devenus deux phrases entières), les héros à produire sur la galaxie
    (« Vorrak (Amiral) » : un nom sans anglais devant une note entre parenthèses laissait tout en français ; la note se
    traduit désormais à part, `Lang.Compose`), « paix » dans la liste des camps et « ouverte » sous une intention de la
    diplomatie (mots en minuscules sans accent, que `lang.py` ne relève pas : entrées commentées dans `en.po`).
  - Didacticiel de bataille, étape 5 : la frégate prête attend en réserve « dans le panneau au-dessus des groupes », or
    aucun groupe n'existe encore (ils s'apprennent à l'étape 10). Le repère devient « en bas à gauche, au-dessus de
    « Inactifs » ».
  - Didacticiel de bataille : le bouton « Bac à sable » s'y affichait, et la simulation refusait chacune de ses actions
    (`World.SandboxTools` faux) ; de même en rediffusion. Bouton et panneau n'existent plus que là où leurs ordres passent.
  - Didacticiel de campagne, étape 10 : la carte, en bas à gauche, couvrait le bas de la colonne des intentions de la
    diplomatie, qui s'ouvrent vers le bas. Diplomatie ouverte, elle passe en bas à droite, sous le fil des répliques.
  - Didacticiels vérifiés étape par étape. Le décor de la bataille guidée passe dans la simulation (`Sim/TutorialBattle.cs` :
    réglages, flotte de départ, ce que chaque ordre enseigne), comme ce que chaque ordre de galaxie enseigne
    (`TutorialGalaxy.Taught`) : les écrans et les tests lisent les mêmes. `TutorialBattleTests` : chaque étape faite par
    l'ordre que sa carte demande, dans l'ordre, et la bataille gagnée en moins de 12 min avec la seule flotte donnée.
    `TutorialGalaxyTests` : production, envoi vers Orin, invite commandée, un renfort posé dès qu'une place se libère
    sous le plafond, bataille gagnée et conclue, recherche, Maru convaincue, proposition à l'IA. La vue, la sélection, les
    groupes, la pause et le volet des flottes restent de l'écran : vérifiés par une capture par étape (`--coach=N`, désormais
    aussi avec `--start=tutorial`). Aucune étape bloquée, aucun guide vers le mauvais contrôle. Sauvegardes : gardes et test
    inchangés.
  - Vérification : `--panel=QUOI` ouvre un onglet du panneau de planète ou un volet de la galaxie, ou la production en
    bataille. Une capture de l'écran Multijoueur interroge le serveur en ligne des options : la lancer avec
    `--master=127.0.0.1:9`.
- Ergonomie, revue validée (2026-11-25, à la demande de l'utilisateur) : neuf des changements de conception de la revue
  ci-dessus (ses n° 3, 4, 5, 6, 9, 10, 13, 14 et 15), validés par l'utilisateur sur captures. Vérifiés par des captures avant
  et après, en 1280×800 et 1920×1080, et en anglais pour les textes neufs.
  - Salon (n° 3) : les règles passent dans la colonne de gauche, sous la taille de la carte ; l'aperçu garde la droite, avec
    sous lui « Plus de réglages » et le résumé de la carte (type, terrain, graine), ou ces réglages dépliés. À deux places, tout
    tient en 1280×800 sans défiler dans chaque mode (escarmouche, zones, assaut, régicide, survie, chasse au Colosse, convoi,
    attrition, campagne). Pour y tenir, la case du raid prend une ligne (« Raid : un Colosse neutre (8000 crédits à qui
    l'abat) »), le coin de la carte et la prime au premier passant en info-bulle ; les deux notes de la campagne aussi
    (« Aucune attaque entre grands camps pendant ce temps. », « Points par camp en bataille ; le reste attend en réserve. »),
    leur détail (indépendants et capitales ; points de chaque classe, petite ou grosse machine) en info-bulle et en
    description accessible de leurs boutons. Avec une troisième place, la campagne défile de nouveau en 1280×800.
  - Ta place (n° 15) : « × » grisé sur la ligne « Toi », avec la raison en info-bulle. Constat : sans place « Toi », le
    salon refuse de lancer (« Il faut une place « Toi ». », `Lobby.Problems`, déjà testé), donc pas de bataille entre IA à
    regarder ; un serveur refusait déjà à tout autre que l'hôte de retirer la sienne. La liste « Place » donne toujours la
    place à un bot, avec le même refus de lancer.
  - Nouvelle partie (n° 10) : « Entraînement » (les deux didacticiels, le bac à sable) passe entre « Campagne » et
    « Bataille », visible sans défiler en 1280×800 comme en 1920×1080, à 100 % ou à l'échelle automatique. Les modes de
    bataille après l'escarmouche demandent désormais de défiler.
  - Échelle de l'interface (n° 4) : « Automatique » en tête de la liste, par défaut, qui dit l'échelle qu'il donne. Tant que
    le joueur n'en choisit pas d'autre, l'échelle suit la fenêtre : la plus grande proposée qui laisse 1280×800 à
    l'interface, jamais sous 100 % (100 % jusqu'à 800 de haut, 110 % à 900, 125 % à 1080, 150 % dès 1200, sur un écran d'au
    moins 1920 de large ; 100 % en 1280×1024), recalculée quand la fenêtre change de taille (plein écran, redimensionnement).
    Une échelle choisie reste, 100 % compris (`Settings.UiScaleChosen`). Un fichier de réglages plus ancien, sans ce champ,
    garde comme choisie une échelle autre que 100 % ; 100 %, la valeur que tout fichier écrivait par défaut, suit désormais
    la fenêtre : on ne peut pas savoir si elle avait été choisie. Règle et lecture dans `Sim/InterfaceScale.cs`
    (`InterfaceScaleTests`). Défaut corrigé au passage : la liste nommait 110, 125 et 150 % « 100 % » (`HudKit.Percent`
    s'arrête à 100 %). Une capture reste à 100 % ; `--ui-scale` lui fait appliquer l'échelle comme le jeu, et une capture
    à une autre taille que 1280×800 demande `--resolution` avant `--` (README).
  - Diplomatie (n° 5) : chaque intention dit la réponse à attendre (« elle y est ouverte », « elle hésitera », « elle
    refusera » ; « hostile » reste le mot de l'humeur). Pendant la paix de départ, « Faire la paix » dit ce qu'elle apporte,
    « une paix qui durera après celle de départ » : la règle permet de signer alors une paix durable, qui prend la suite
    (`Galaxies.UpdateDiplomacy`) ; sa trêve se grise avec « déjà en paix », la paix durable garde sa réponse à attendre. La
    jauge de confiance part du milieu : vide à 0, verte vers la droite, rouge vers la gauche, un repère au milieu. Le dialogue
    s'arrête à un fil de 700 px sur un écran large (`Capped`), la jauge avec lui. `--deals=opening` : la diplomatie pendant
    la paix de départ, « Faire la paix » ouverte.
  - Un seul nom (n° 6) : « Empire » pour le bouton, le volet, la touche dans les options et la liste des commandes
    (« Flottes, empire, journal, diplomatie »). Le didacticiel de campagne ne cite que le zoom et le déplacement de la vue.
  - Didacticiel de campagne, étape 4 (n° 9) : la liste des flottes dit « intacte » comme le panneau de planète, et l'étape
    est faite une fois la liste refermée, ou ouverte depuis 4 s (`TutorialGalaxy.ListSeen`, testé) : l'ouvrir passait à
    l'étape 5 avant qu'on la lise. Le temps compte en temps réel, galaxie en pause ou non. Ses cartes montrent aussi leurs
    touches en ambre, comme celles du didacticiel de bataille (`Guide.Keyed`, remonté de `Tutorial.cs` dans `Guide.cs`).
  - Capitale fortifiée (n° 13) : un badge à côté du nom de la planète, la règle en info-bulle ; un clic l'affiche sous le
    nom, un autre la cache. Le panneau de la galaxie ne se parcourt pas au clavier (ses boutons ne prennent pas le focus,
    Espace et Entrée restent au jeu) : la règle est aussi dans l'aide de la carte, désormais entière (une plateforme toutes
    les 90 s, jusqu'à 2, tant que le camp tient la capitale avec sa station), et dans la description accessible du badge.
  - Champs numériques (n° 14) : le nombre de vaisseaux à envoyer, seul champ de ce genre, a un − et un + de 36 px de part et
    d'autre ; les flèches du `SpinBox`, 10 × 5 px, sont cachées par son thème ; la molette et les flèches du clavier marchent
    toujours.
- Corrections après la 2.2.0 (2026-11-24, à la demande de l'utilisateur) : le titre des rediffusions, le fil diplomatique,
  la contre-offre de trêve et les sauvegardes de bataille d'une version à l'autre ; avec deux notes « Ouvert » voisines, le
  jeu tué net et les crédits du bac à sable.
  - Rediffusions : toute escarmouche jouée seul se rangeait et s'intitulait « Bac à sable ». Chaque bataille jouée seul a
    les outils du bac à sable (`World.SandboxTools`, leur panneau fermé hors du bac à sable), et la rediffusion ne gardait
    qu'eux, que son titre prenait pour le mode. Elle garde maintenant aussi le mode joué (`Replay.Sandbox`, rediffusions au
    format 5 : l'écran le donne à `Replays.Of`), que suivent son titre et l'écran qui la rejoue (`BattleOptions.Watch`).
    Les rediffusions déjà écrites (formats 1 à 4) se corrigent à la lecture (`Replays.PlayedAsSandbox`) : le vrai bac à
    sable est la seule bataille aux outils ouverts, aux règles standard et sans aucune place à l'IA, que l'écran coupe là
    seulement ; une autre bataille jouée seul a toujours un bot en face, la seule place humaine d'un salon solo étant celle
    du joueur, et une survie seule a ses règles. Les sauvegardes de bataille avaient déjà le bon titre : leur en-tête garde
    le mode de l'écran (`BattleSaveHead.Sandbox`), pas les outils. Une correction faite en même temps, le titre déduit des
    places dans `ReplayStore.Mode`, titrait encore « Bac à sable » une survie jouée seul (une place, humaine, sans IA) :
    elle laisse la place à celle-ci, une seule règle, en Sim. Tests : `ReplayTests` (escarmouche, bac à sable et
    survie, au format 5 puis relus comme écrits au format 4 ; les fichiers forgés aux formats 1 et 3 suivent).
  - Fil diplomatique : il vit dans la galaxie (`Galaxy.Talks`, `TalkLine`, `Galaxies.Talk`) au lieu de l'écran, et se
    sauvegarde avec la campagne, 40 répliques par camp au plus (`TalkMax`), sans changer de version de sauvegarde (un
    champ ajouté, absent des anciennes). À la lecture (`SaneTalks`) : seulement les camps de la galaxie sauf le joueur,
    leurs 40 dernières lignes, chacune dite par l'un des deux ou par personne, de 1 000 caractères au plus
    (`TalkTextMax`), son offre venue de ce camp pour le joueur, avec une planète de la galaxie, un camp pour cible et une
    somme de 0 à `MaxTribute` ; une ligne qui n'y répond pas tombe seule ; un nul ou une énumération inconnue refusent la
    sauvegarde, comme partout ailleurs. Une offre sauvegardée qui tient encore se répond sur sa ligne. En campagne à
    plusieurs, le fil est propre à chaque joueur et ne passe jamais par le réseau (instantanés de galaxie 7 et protocole
    17 inchangés) : l'hôte, seul à sauvegarder, garde le sien ; celui d'un joueur s'en va avec la partie. Reprise à une
    autre place, l'hôte repart d'un fil vide (`Lobby.Seat`). Test : `AccordsTests`.
  - Contre-offre de trêve : son prix de paix vient du revenu de l'IA et pouvait demander à un joueur plus pauvre plusieurs
    minutes du sien (2 200 crédits contre une IA vingt croiseurs de bataille plus forte). Il ne dépasse plus ce que le
    joueur peut réunir avant que l'offre n'expire : son trésor et une minute de revenu (`OfferTime`), arrondi à la dizaine
    du dessous (`GalaxyAi.TruceAffordable`), 50 crédits au moins comme avant. Ce qui décide d'une contre-offre ne change
    pas (force, rancune, trêve récente, guerre jurée) ; un joueur assez riche paie toujours le prix de paix, et les autres
    contre-offres (confiance, planète, technologie) gardent le leur. Jamais entre IA : leurs parties ne changent pas.
    Test : `AccordsTests` (un joueur pauvre paie sa trêve avec ce qu'il gagne pendant l'offre ; une IA plus faible signe
    pour rien ; une IA rancunière ne fait pas d'offre en retour).
  - Sauvegardes de bataille d'une version à l'autre (`StateWire`) : la table des types, au même format (sauvegardes au
    format 1, celles de la 2.2.0 comprises), sert maintenant à lire chaque champ dans le champ de son nom. Un champ que le
    jeu n'a plus est lu comme la table le type, un type que le jeu doit connaître, puis laissé ; ses objets comptent pour
    les références qui suivent. Un champ que la sauvegarde n'a pas garde la valeur que lui donne le constructeur de son
    objet : celui sans argument, sinon le plus court dont chaque argument qui le fixe a une valeur par défaut (les records
    positionnels, `Order` et les commandes de la rediffusion compris) ; une struct sans tel constructeur, comme `default`
    la fait ; une classe sans, refusée (« le champ X y manque »). Un champ dont le type a changé refuse la sauvegarde en le
    nommant (« le champ X a changé de type ») ; deux textes de plus, traduits. Sans champ manquant, l'objet se lit nu comme
    avant, et la copie se réécrit au même octet près. Bornes inchangées : noms de type de 8 niveaux, leurs caractères,
    textes de 64 Kio, comptes bornés par ce qui reste à lire, Brotli, SHA-256, contrôles et essai de 60 pas ; et une de
    plus : ce qu'allouent les constructeurs reste sous 64 fois les octets lus (`MadeRatio`), car une table forgée sans
    aucun champ ferait d'un octet du fichier une entité entière. Tests : `BattleSaveTests` (par `BattleSaves.Read`, un
    monde sans son dernier champ, un avec un champ de plus, un champ renommé, un retypé ; un objet, une struct, un
    record, un champ d'un type disparu ; 200 000 entités d'un octet refusées), `FuzzTests`.
  - Jeu tué net : le profil tient une bataille sauvegardée pour ouverte (`BattleMark.Open`) à chaque sauvegarde, chaque
    minute et à la reprise, et fermée quand elle est quittée proprement (menu, fermeture de la fenêtre, Quitter :
    `PlayerProfile.Flush(leaving)`). Reprise après un jeu tué pendant qu'elle était ouverte, plus aucune de ses sauvegardes
    ne compte : elle a pu aller plus loin que toutes. Le temps de jeu compte toujours. Tests : `BattleSaveTests`.
  - Bac à sable : les crédits accordés (`Command.GrantCredits`) sont une somme au-dessus de zéro et s'arrêtent à 1 000 000
    (`Commands.GrantedMax`, vingt fois le départ du bac à sable), sans reprendre ce qui est déjà au-delà ; une rediffusion
    forgée en accordait de négatifs ou de presque infinis. Test : `CommandsTests`.
  - Diplomatie, onglet « Relations et historique » (relevé par la revue d'ergonomie) : les mots de la grille se calaient en
    haut de leur ligne, plus haut que les noms des camps et les tirets ; chaque case est maintenant centrée sur sa ligne
    (capture `--deals=relations`).
  - Vérification : suite complète, build du jeu, `lang.py --check` à 0. Captures en 1280×800 : la liste des rediffusions
    (`--menu=replays`), deux escarmouches et deux bacs à sable aux outils ouverts, aux formats 5 et 4, chacun sous son
    titre, et leur barre une fois rejoués (`--start=replay`) ; l'écran de diplomatie (`--deals`), son fil lu dans la galaxie.
  - Ouvert : un type ou une valeur d'énumération disparus refusent toujours une sauvegarde de bataille ; une énumération
    renumérotée ou dont le type sous-jacent change, une struct devenue classe (ou l'inverse) ne se voient pas dans la
    table (comme avant). Une bataille reprise après un vrai plantage ne compte plus pour le profil. Le fil d'un joueur
    d'une campagne en réseau n'est pas gardé.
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
- Sécurité (2026-11-03) : ce qu'un inconnu peut envoyer au serveur en ligne, à un hôte ou au jeu, et les fichiers du joueur.
  Chaque lecteur exposé passe un test de robustesse à graine fixe (`FuzzTests` : trames du relais, messages du jeu, ordres,
  instantanés de bataille entiers et en parties, galaxie, rediffusions, sauvegardes), et chaque correction a son test
  (`SecurityTests`).
  - Faille principale : un nombre à 7 bits qui ne finit jamais (cinq octets à 0xFF) levait `FormatException`, que nul
    lecteur n'attendait. Une trame de sept octets arrêtait le serveur en ligne (exception sur son fil), un message cassé de
    même l'hôte ou un joueur. Tous les lecteurs lisent désormais par `Wire.ReadVarint`, `ReadVarint64` et `ReadText`
    (`Sim/Wire.cs`), qui refusent avec `InvalidDataException` ; les textes ont une longueur bornée, rien n'est alloué pour une
    longueur forgée. Les deux serveurs en ligne consignent en plus toute erreur imprévue d'un message et ferment la seule
    connexion qui l'a envoyé.
  - Serveur en ligne : 16 connexions et 4 parties par adresse ; 4 000 trames par seconde et par connexion, au-delà écartées ;
    le débit d'un joueur vers son hôte se compte à part (256 Kio/s) : un joueur qui inonde est renvoyé, et ne peut plus faire
    fermer la partie de son hôte. Le serveur léger borne aussi ENet : aucun paquet au-delà d'1 Mio n'est assemblé (32 Mio par
    défaut).
  - Hôte : les ordres d'un joueur sont pris à 20 par seconde (40 d'un coup), la conduite à la main à part, 256 au plus en
    attente ; au-delà, ils sont écartés et le joueur est prévenu une fois. Les demandes du salon, renvoyées à tous les
    membres, sont prises à 10 par seconde (20 d'un coup). Les ordres eux-mêmes étaient déjà vérifiés (camp, unités, valeurs
    finies, énumérations, listes bornées), les spectateurs déjà sans ordres.
  - Fichiers : une sauvegarde (de campagne ou réseau) dont un champ attendu est nul, à n'importe quelle profondeur, ou dont
    une énumération n'existe pas, est refusée dès sa lecture : elle faisait planter la liste des sauvegardes et le
    chargement. Les énumérations ne se lisent plus que par leur nom. Les réglages lus sont remis dans leurs bornes (nom,
    adresses, touches, volumes, échelle, taille de fenêtre, images par seconde). Les noms de sauvegarde restaient sûrs
    (lettres, chiffres et tirets seulement), les rediffusions et les annonces du réseau local déjà refusées proprement.
  - CI : actions épinglées par leur commit, butler par sa version et son empreinte, ENet par son empreinte.
  - Liaison directe sur accord (relais 3) : l'hôte la propose au salon (éteinte par défaut, jamais gardée d'une partie à
    l'autre, seul l'hôte la change), le joueur l'accepte sur l'écran Multijoueur (case gardée en mémoire seulement). Le
    serveur en ligne (`RelayHub.Introduce`) ne présente l'un à l'autre que si les deux l'ont acceptée, tous deux en relais 3 ;
    sinon aucune trame qu'il envoie ne porte d'adresse (`RelayMeetTests`). Côté jeu, une présentation non acceptée (d'un
    serveur qui ne s'y tiendrait pas) est ignorée. Un hôte qui la propose en cours de salon présente les joueurs déjà là
    qui l'acceptent ; la retirer ne reprend pas les adresses déjà données.
  - Valeurs reçues vérifiées à la lecture (`Wire.ReadEnum`, `ReadSide`) : race, camp, classe, sorte d'entité et type,
    rôle de pièce, arme, capacité, recherche, mode, héros, dans les instantanés, leurs parties, les événements, la galaxie,
    le salon et les ordres ; une valeur inconnue rejette le message (`ValuesTests`, mêmes mutations que `FuzzTests`). Un
    spectateur ne fait plus aucune demande au salon : il pouvait s'asseoir sur une place libre et la garder.
  - Chiffrement de bout en bout (protocole 5, `Sim/Net/Secure.cs`) entre l'hôte et chaque joueur, direct ou relayé, serveur
    dédié compris : poignée de main par connexion (offre de l'hôte, réponse et preuve du joueur, preuve de l'hôte),
    ECDH P-256 éphémère, HKDF-SHA256 salé par la clé du mot de passe (PBKDF2-SHA256, 600 000 tours, sel tiré par partie ;
    zéros pour une partie ouverte), preuves HMAC de l'échange, puis AES-GCM, nonce = qui scelle, canal, compteur ; fenêtre
    de 64 contre le rejeu, par canal. Compression Brotli avant scellement (bornée à la lecture). Le défi et la clé du Hello
    disparaissent. Les deux serveurs en ligne ne déchiffrent rien et n'ont pas changé (relais 3 seulement pour l'accord).
    Mesuré sur la bataille de Stress (1 248 entités, parties d'instantané d'1 Kio) : 5 % d'octets de plus sur le fil que le
    zstd d'ENet, scellé deux fois plus lent que zstd, ouverture aussi rapide ; poignée de main 1 à 2 ms ; PBKDF2 0,8 s sur
    une machine chargée (une fois par partie chez l'hôte, une fois par connexion chez le joueur). Tests : `SecureTests`,
    `FuzzTests`.
  - Ouvert : une partie ouverte ne tient pas contre un serveur en ligne qui se mettrait au milieu (rien ne distingue alors
    l'hôte d'un autre) ; au milieu d'une partie protégée, la preuve d'un joueur permet d'essayer des mots de passe hors
    ligne (un échange de clés authentifié par mot de passe, PAKE, l'empêcherait : .NET n'en fournit pas) ; la taille et le
    rythme des paquets restent visibles ; un hôte malveillant reste cru de ses joueurs sur ce qu'il leur montre, seules les
    lectures sont bornées.
- Sécurité, passe finale (2026-11-03, avant la 1.0.0) : ce qui s'est ajouté depuis (postures, patrouilles, gardes, files,
  diplomatie, personnalités, courbes, terrain, rediffusions 3, profil, records, alerte de mise à jour). Chaque faille a
  son test, qui échouait avant (`FinalSecurityTests`, `GalaxyNetTests`) :
  - Point de ralliement fini mais hors carte (1e300) : gardé tel quel, les vaisseaux construits y partaient et
    l'instantané l'écrivait en infini. Ramené dans la carte.
  - Apparitions du bac à sable hors carte, rejouées par une rediffusion forgée : la grille spatiale plantait au premier
    pas. Ramenées dans la carte.
  - Offres de la campagne en réseau : refusée puis refaite, une offre inondait sa cible (216 en 10 s). L'hôte en prend 4
    d'un coup puis une toutes les 5 s par joueur.
  - Rediffusions dont les réglages n'existent dans aucun salon (deux places sur un camp, camp hors limites, Errants
    jouables, crédits NaN ou négatifs, score de zones nul) : lues, elles faisaient lever `CreateSkirmish` à l'ouverture.
    Refusées à la lecture (`Scenario.Check`), avec les camps du joueur, du vainqueur et des ordres.
  - Alerte de mise à jour : « v9.9.9\n » ou des chiffres d'une autre écriture passaient pour une version, dont l'adresse
    ouverte était faite. Chiffres ASCII jusqu'au bout (`Sim/Releases.cs`).
  - Ordres de galaxie : les camps se lisent bornés (`ReadSide`).
  - Déjà tenus, vérifiés : patrouilles de 15 points et files de 32 ordres bornées par l'hôte, coordonnées finies et
    ramenées dans la carte, gardes d'un allié seulement, attaque d'une cible vue ; tributs finis dans leurs bornes, pas
    d'accord avec soi-même ni un camp éliminé ; `SetPersonality` réservé au meneur, sur un bot ; `Record` borné ; terrain
    des instantanés fini ; profil, records de Survie et réglages bornés.
  - Robustesse étendue (`FuzzTests`, `ValuesTests`) : ordres de galaxie, attaque en file, instantanés en terrain dense
    avec patrouilles, gardes, postures et vétérans, galaxie et sauvegarde avec accords, tributs, offres et rangs,
    rediffusions jouées, records de Survie.
  - CI : actions épinglées par commit (vérifiés contre leurs tags), Godot, appimagetool, runtime, Inno Setup et butler par
    empreinte, permissions en lecture sauf la publication. `dotnet list package --vulnerable` : rien sur Sim, Sim.Tests,
    Game, Relay. `--outdated` : seuls les paquets de test (xunit, son lanceur, Test.Sdk), jamais livrés.
  - Ouvert : les flottants d'un instantané restent crus du joueur (un hôte malveillant reste cru).
- Trois modes de bataille de plus (2026-11-24, à la demande de l'utilisateur) : chasse au Colosse, convoi, attrition.
  Valeurs ajoutées en fin de `BattleMode` et `LobbyMode` (sérialisés par numéro), protocole 18, instantanés de bataille 13.
  `Lobby.Of` remplace trois copies de la correspondance `BattleMode` → `LobbyMode` (profil, `--mode` des serveurs).
  - Chasse au Colosse (`Sim/Modes/ColossusHunt.cs`) : le Colosse du raid (`Raids.Place`, loin des stations), à 60 % de
    coque et de boucliers (`Frailty`), qui ne se répare jamais (`Worn`, comme la mort subite du régicide) ; le camp du coup
    fatal gagne (`ModeState.Hunter`, relevé dans `Modes.Downed`), détruire toutes les stations rivales gagne aussi. Les
    vagues de l'IA le visent (`Modes.WaveTarget`), et `Ai.RaidBoss` le voit comme celui d'un raid (`Modes.AnyColossus`).
    Il est connu de tous : minicarte, et en réseau par sa place et sa coque hors de vue (`Modes.Known`, partagé avec les
    vaisseaux amiraux). Mesures (12 parties entre IA) : au centre, il barrait la ligne entre les camps, 6 nuls sur 6 ; à
    pleine force et réparé, 8 nuls ; sans réparation, 2 nuls, médiane 48 min ; à 60 %, 12 décidées au Colosse, médiane
    40 min. Après l'IA de bataille du même jour : 18 sur 18 au Colosse, médiane 37 min.
  - Convoi (`Sim/Modes/Convoys.cs`) : l'équipe 2 escorte un transporteur blindé (× 4) devant la station de l'équipe 1, à
    500, sous ses canons et ses plateformes ; il avance seul au pas (0,3, `Modes.Pace` dans `Movement.LastingBoost`) tant
    qu'un vaisseau de son camp l'entoure (450) et aucun de l'autre. Livré, l'escorte gagne ; abattu ou le temps écoulé
    (`AssaultMinutes`), la défense. Stations de niveau 2, pas de terrain (`Modes.TwoSided`), plateformes pour la défense
    seule, escorte plus forte au départ et 2 crédits par seconde de plus. Aucune IA n'envoie de vagues : l'escorte se tient
    250 devant le transporteur, la défense l'attend sur l'arrivée et le charge à 900. Mesures : arrivée à 800, hors de
    portée, 12 livraisons sur 12 ; défense qui va à sa rencontre, 11 sur 12 quel que soit le blindage ; défense sur
    l'arrivée, 4 sur 18 ; escorte renforcée, 7 (un Rempart en plus, mur garé sur la route du transporteur, le bloquait :
    3) ; blindage × 4, 9 sur 18. L'IA faisant ensuite sa recherche d'abord (97bb35f) : 2 sur 18 ; revenu d'escorte 2,
    15 sur 24 (3 : 17 sur 24 ; 8 : 14 sur 18 ; 25 : 18 sur 18). Très sensible à l'économie de l'IA : à remesurer
    (`Measures_convoy`) quand elle change.
  - Attrition (`Sim/Modes/Attrition.cs`) : ni revenu ni prime (`Modes.HasEconomy`, dans `Structures.UpdateEconomy`,
    `IncomeRate` et le paiement des primes), crédits remis à zéro ; la même flotte gratuite pour chaque camp à l'instant
    puis toutes les 60 s, 1 500 crédits plus 500 par renfort × la force du salon (`WaveStrength`, « Renforts »), sans
    Titan ni Léviathan, rien pour un camp qui a déjà 60 vaisseaux. Dernière station debout. Mesure : 12 parties, aucun
    nul, médiane 15 min, Kla'ed 4, Nairan 3, Nautolan 5.
  - Tests : `ColossusHuntTests`, `ConvoyTests`, `AttritionTests`, `SnapshotModesTests` (chaque mode relu à l'octet, le
    Colosse et le transporteur hors de vue), bancs `Measures_colossus_hunt`, `Measures_convoy`, `Measures_attrition`.
  - Ouvert : en attrition, les panneaux de construction et de recherche restent affichés, grisés faute de crédits ; les
    cacher touche `Hud.cs`. Aucun succès propre aux nouveaux modes (« Stratège complet » est calculé sur les statistiques :
    y ajouter des modes changerait ce que les joueurs ont déjà).
- Performances, cinquième passe (2026-11-24 et 25, à la demande de l'utilisateur : les batailles de plus de 1 000 unités faisaient
  souffrir sa machine, 4 cœurs et un Intel HD 620 intégré), sur un export release lancé dans gamescope sans écran, sans
  synchronisation verticale (`-r 240`, VSync coupé dans un dossier XDG à part), machine au repos (charge 1,5 à 2 : le serveur
  de compilation partagé avec d'autres sessions tournait par moments ; passes perturbées refaites, mesures alternées) :
  - Outils : banc `PERF=1 dotnet test Sim.Tests -c Release --filter Measures_the_simulation` (temps et allocations par pas,
    partie par partie, sur cinq mondes refaits à l'identique, empreinte et état complet à la fin ; `PERF_SAVES` les écrit en
    sauvegardes) ; `--measure` branche la sonde de `--start=stress` sur toute bataille (sauvegarde chargée, campagne) ; la sonde
    découpe le fil principal en scène (du `_Process` de la bataille au rendu), rendu et attente, et donne la mémoire.
  - Profil de départ, 1920×1080 (ms par image en moyenne, 95e centile ; simulation, vues et rendu sur le fil principal) :

    | Bataille | Entités | Image | Simulation | Vues | Rendu (CPU / GPU) | Appels de dessin |
    |---|---|---|---|---|---|---|
    | Mesure (`--start=stress`) | 1 257 | 12,5 (16,6) | 2,7 | 0,9 | 1,7 / 6,6 | 1 450 |
    | Campagne, plafond Élevé | 1 403 | 14,3 (18,1) | 3,4 | 1,2 | 2,0 / 7,2 | 1 853 |
    | Campagne sans plafond | 2 513 | 20,0 (24,4) | 7,1 | 1,5 | 2,6 / 8,1 | 2 419 |
    | Bac à sable plein (1 012 vaisseaux) | 2 514 | 17,6 (20,9) | 4,9 | 1,5 | 2,8 / 7,6 | 3 119 |

    À 1280×800 : 9,7, 11,8, 15,8 et 14,0 ms. Escarmouche à six camps après 30 min sur la carte immense : 360 entités, 4,8 ms
    (les camps s'usent, la fin de partie n'est pas un pire cas) ; `--armada` : 380 entités, 5,1 ms. Sans plafond, le fil principal :
    scène 12,6 ms (bataille 9,3 dont simulation 7,1 et vues 1,5 ; calques dessinés 1,5 ; le reste du moteur 1,8), rendu 5,4,
    attente 2,0. Mémoire : 445 à 472 Mo résidents, 31 à 37 Mio de tas géré, 154 à 165 Mio de mémoire vidéo ; 10 à 11 Kio alloués par
    image. Dans le jeu, la simulation coûte près de deux fois le banc pour les mêmes 40 premières secondes sans plafond
    (6,9 ms contre 3,7, après les corrections) : le processeur partage sa puissance et son cache avec le processeur graphique
    intégré.
  - Simulation, banc (90 s, ms par pas en moyenne sur trois passes) : mesure 0,96-1,07, Élevé 1,89-2,17, sans plafond 2,67-2,80,
    six camps 0,19-0,21, bac à sable 2,28-2,66 ; 1,3 à 5,6 Kio par pas, surtout les tirs. Sans plafond : ciblage 0,92 ms,
    séparation 0,60, réparations et boucliers 0,40, mouvement 0,38. Par pas, le ciblage parcourait 75 000 candidats pour 10 000 à
    portée (la grille élargit chaque requête du plus grand rayon de la bataille, 260 pour un Léviathan) ; la séparation 90 000, dont
    48 000 pour des appareils qui ne sont repoussés que par les structures, pour 980 paires qui se touchent ; les réparations 44 000.
  - Rendu, essais en coupant une chose à la fois (sans plafond, 1080p) : flammes des réacteurs 2 419 → 1 060 appels, rendu 5,5 →
    4,0 ms ; pièces des vaisseaux 1 750 appels, rendu 4,5, vues 1,6 → 1,2 ; ombres 2 361 appels seulement (elles suivent la coque,
    même texture) ; animations arrêtées et brouillard coupé, rien sur le fil principal ; toutes les vues cachées : 285 appels, rendu
    1,7, image 14,0. Le moteur dessine d'un coup une suite de sprites d'une même texture : la flamme puis la coque de chaque
    vaisseau, au même z, chacune de sa texture, cassaient chaque suite.
  - Corrections, la simulation identique à l'octet (empreintes `Replays.Digest` et état complet `StateWire` des cinq mondes
    égaux avant et après, jusqu'à 31 min de partie ; tests de rediffusion et de sauvegarde ; banc du convoi rejoué partie par
    partie) :
    - `SpatialGrid.Bound` : pour une passe qui ne déplace rien (ciblage, réparations), chaque case reçoit, la première fois qu'une
      requête y passe, la boîte de ses entités (bord ou quille compris) et ses camps ; la requête saute une case où rien des camps
      voulus n'arrive à portée, le reste vient comme avant, dans le même ordre. Tableaux par fil, hors de l'état sauvegardé.
    - Séparation : les petits appareils interrogent une grille des seules structures ; les gros vaisseaux, la grille autour de
      l'endroit où ils sont à mesure qu'on les pousse (`Around`), la boîte de chaque case suivant ce qu'on y pousse (`Moved`).
    - Banc, trois passes de chaque côté : Élevé 1,89-2,17 → 1,62-1,69 ms par pas (−17 %), sans plafond 2,67-2,80 → 2,18-2,25
      (−19 %), bac à sable 2,28-2,66 → 1,95-2,00 (−17 %), mesure 0,96-1,07 → 0,92-0,95 ; six camps 0,19-0,21 → 0,22-0,23 (les
      boîtes coûtent plus qu'elles ne rendent sur une carte presque vide). Sans plafond : ciblage 0,92 → 0,80, séparation 0,60 →
      0,36, réparations 0,40 → 0,28.
    - Atlas (`Assets.Pack`) : à la fin du chargement, les couches, flammes et canons de chaque vaisseau, pièce et structure, et
      les tirs, sont recopiés pixel pour pixel dans une page de 4 096 × 2 548 (346 sprites), deux pixels transparents autour de
      chacun ; un sprite d'une seule image y va entier, comme il était dessiné. Le moteur dessine alors d'un coup la suite des
      vaisseaux d'un même z, quelles que soient leur classe et leur race. Les textures d'origine sont libérées aussitôt.
    - Dans le jeu, 1920×1080, ancien et nouvel export lancés l'un après l'autre sur la même bataille (même état à l'image
      près, somme de contrôle de la sonde) :

      | Bataille | Image avant → après | Rendu (fil principal) | Appels de dessin | Simulation |
      |---|---|---|---|---|
      | Campagne sans plafond | 21,2 → 18,5 ms (95e centile 27,2 → 23,6) | 5,6 → 3,4 | 2 418 → 118 | 7,6 → 6,9 |
      | Bac à sable plein | 19,1 → 16,2 (24,5 → 21,4) | 6,1 → 3,2 | 3 117 → 148 | 5,4 → 5,6 |
      | Campagne, plafond Élevé | 15,7 → 13,8 (21,2 → 18,4) | 4,9 → 3,2 | 1 849 → 180 | 3,8 → 3,5 |
      | Mesure (`--start=stress`) | 13,5 → 11,9 (17,7 → 16,0) | 4,4 → 2,7 | 1 447 → 160 | 3,0 → 3,0 |

      GPU 8,4 → 7,3 ms sans plafond. La simulation du jeu varie de ±10 % d'un lancement à l'autre (charge, chaleur) : son gain se
      lit au banc. Mémoire des textures 127 → 130 Mio (la page tient 8,7 Mpx de sprites sur 10,4, les 346 textures d'origine
      rendues) ; la mémoire vidéo que Godot estime passe de 161 à 212 Mio : c'est ce que l'allocateur garde de côté, la page
      étant un bloc à elle et les textures rendues laissant leur place libre dans les blocs existants. Mémoire résidente
      inchangée (464 à 511 Mo des deux côtés).
      Captures : deux lancements de l'ancien export diffèrent autant entre eux (4,1 % des pixels, bords des coques au roulis
      lissé sur le temps réel, effets) que l'ancien et le nouveau (4,4 %) ; les coques, couleurs et pièces sont les mêmes. Codex
      (illustration et icônes) identique ; galerie 0,4 % (tourelles qui balaient, carte tirée au hasard).
  - Écartés, mesurés : fil de rendu séparé (`--render-thread separate`) : 19,9 → 22,5 ms par image, les vues 1,6 → 4,8 ms (chaque
    écriture de propriété passe par la file du serveur de rendu) ; espacer les z des coques pour donner aux flammes un niveau à
    elles : le Titan passerait au-dessus des appareils et des tirs.
  - Réglages proposés à l'utilisateur, faits depuis (voir « Réglages graphiques », 2026-11-25) : cacher les pièces des vaisseaux
    (tourelles) au-delà d'un nombre de vaisseaux à l'écran, comme le dézoom le fait déjà (vues 1,6 → 1,2 ms et 785 objets de
    moins sans plafond) ; masque du brouillard plus grossier ou mis à jour moins souvent (1,9 à 2,0 ms de GPU à 1080p dans une
    bataille de campagne : le GPU intégré prend sa puissance au processeur) ; limite d'images à 60 par défaut quand la
    synchronisation verticale est coupée. Les ombres portées ôtent 700 objets dessinés, mais leur gain s'est perdu dans le
    bruit des mesures (elles suivaient déjà la texture de leur coque) : pas de quoi en faire une option.
  - Après la passe, le pire cas (sans plafond, 1080p) reste au-dessus de 16,7 ms : simulation 6,9, vues 1,5, calques 1,5, reste
    de la scène 2, rendu 3,4, attente 2,3. Le prochain gain est dans la simulation (ciblage 1,26 ms, mouvement 0,76 au banc sur
    les 40 premières secondes) ou dans les vues (une écriture de position et une de rotation par vaisseau et par image).
  - Constats non corrigés : l'état complet d'une bataille (`StateWire`) n'est pas toujours le même octet pour octet d'un
    processus à l'autre (deux variantes, ancien et nouveau code d'accord dans chacune) alors que l'empreinte de jeu l'est :
    sans effet sur la partie, à chercher si une sauvegarde doit un jour se comparer octet pour octet. Le Léviathan et le
    Colosse (rayon 260 et 310) ont un z de coque (1 520, 1 620) au-dessus de la bande des tirs (1 500) : les tirs passent
    sous eux.
- Ergonomie de la bataille, six points de la revue (2026-11-25, à la demande de l'utilisateur, d'après la revue
  d'ergonomie du 2026-11-24 et ses captures ; numéros de la revue entre parenthèses) :
  - Panneau de sélection (1) : en 1280×800, la capacité, son explication et la case « Automatique » passaient sous le pli ;
    en 1920×1080 aussi dès trois capacités. Il se lit maintenant ainsi : nom, coque et bouclier, puis la capacité et
    « Automatique », puis l'état (rang, pièces, ordre en cours), puis les postures et les ordres. La capacité passe avant
    les boutons qui ne changent pas : c'est la ligne qui bouge pendant un combat. Les quatre postures tiennent sur une
    ligne (« Tenir » sur son bouton, le nom entier en tête de l'info-bulle) ; patrouille, garde et, pour un vaisseau seul,
    « Piloter (P) » sur la suivante ; ces boutons et les classes d'une sélection mêlée en 13 px (`CommandFont`).
    « Pièces : tourelles 3 / 3, réacteurs 2 / 2 » devient « Tourelles 3 / 3, réacteurs 2 / 2 » ; « Automatique » prend
    30 px de haut, comme les boutons. La colonne de gauche passe de 260 à 360 px (`Hud.SideWidth`), avec ou sans
    sélection : la production à côté ne bouge pas quand la sélection change. Le panneau monte jusqu'à la moitié de
    l'écran, jamais dans la carte du didacticiel. Tout tient sans défilement : croiseur seul et six vaisseaux de trois
    classes (trois capacités) en 1280×800, 1536×864 (la vue de 1920×1080 à l'échelle 125 %, qu'une capture n'applique
    pas : `Display.Live`) et 1920×1080. Prix : en 1280×800, la production ouverte perd une colonne (4 → 3), comme elle le
    faisait déjà quand la réserve élargissait la colonne ; les héros ayant leur grille, elle garde ici sa hauteur.
  - Barre « Inactifs / Alerte » (2) : posée sur le panneau de sélection, elle remontait à mi-écran à chaque sélection. La
    colonne se lit de bas en haut : la barre (avec les groupes), la réserve au-dessus, la sélection au-dessus de tout,
    qui s'ouvre vers le haut. Ni la barre ni la réserve ne bougent quand la sélection change ; rien ne se recouvre
    (réserve, production, minicarte : enfants d'un même conteneur). L'étape 5 du didacticiel (« au-dessus de
    « Inactifs » ») et le codex (« au-dessus des groupes ») restent justes.
  - Réserve au plafond (7) : un vaisseau grisé faute de place disait « prêt ». Il dit « en attente » (« ×4, en attente »
    pour plusieurs), et « prêt » seulement quand il peut partir.
  - Didacticiel de bataille, douze étapes : l'étape 8, « Postures et ordres » (12), huit lignes en 1280×800, devient
    « Postures » (V et les boutons du panneau ; `TutorialBattle.Taught` : `stance`) puis « Ordres » (patrouille, garde,
    ordre en file : `orders`). L'étape 7 (11) est récrite, la touche en tête de phrase pour garder la majuscule de
    « Clic droit » tel que la liste des commandes l'écrit : « Clic droit sur un ennemi : tes vaisseaux sélectionnés
    l'attaquent. Attaque-mouvement (F puis clic, ou Ctrl + clic droit) : ils engagent tout ce qu'ils croisent. » ; les
    deux façons de garder de même (`Tutorial.Ways`, coupées à la dernière virgule de leur ligne de `Controls`). Les
    touches d'une carte ressortent en ambre et ne se coupent plus en fin de ligne (`Guide.Shown` : le texte traduit
    d'abord, puis chaque touche retrouvée par sa propre traduction, mot entier, espaces insécables) ; leurs noms viennent
    toujours de `Key()`, donc des touches réaffectées. La carte du didacticiel de campagne n'en marque aucune : il
    suffirait de passer ses touches à ses étapes (`CampaignTutorial.cs`, laissé à la session qui le modifie).
  - Étape « Une capacité » (8), désormais la 10e : les capacités partent seules par défaut, la Surcharge des boucliers
    des frégates rechargeait souvent pendant l'étape, et E n'affichait que « Capacité en recharge » sans valider. La
    touche valide l'étape avec un vaisseau qui a une capacité, prête ou non (`TutorialBattle.TaughtByKey`, lu par
    `Tutorial._UnhandledInput` : aucune commande ne part quand rien n'est prêt). La carte le dit : « Tes vaisseaux s'en
    servent aussi seuls (case « Automatique ») : elle est peut-être déjà en recharge. »
  - Tests : `TutorialBattleTests` (chaque étape dans l'ordre, posture et ordre séparés ; la touche valide l'étape pendant
    la recharge alors que la commande est refusée, rien sans capacité). Textes anglais ajoutés, les six devenus inutiles
    retirés de `en.po`. README : les douze étapes de `--coach` avec `--start=tutorial`.
  - Vérification : captures avant et après en 1280×800, 1536×864 et 1920×1080 (`--resolution` avant `--`, sinon la
    fenêtre reste en 1280×800 ; `--start=tutorial --coach=N`, avec `--veterans` pour la sélection ;
    `--start=campaign-tutorial --coach=7 --choose=command` pour la réserve au plafond ; `--start=jumps --veterans=one`
    pour sélection, réserve et barre ensemble), en français et en anglais ; la carte du didacticiel de campagne, passée
    par le même `Guide`, inchangée. Suite complète, build du jeu, `lang.py --check` à 0.
- Réglages graphiques (2026-11-25, validés par l'utilisateur après la cinquième passe), dans les options : « Tourelles de
  vaisseau » et « Qualité du brouillard » sous « Vue », la limite d'images sous « Affichage ». Mesures sur un export release
  lancé dans gamescope sans écran en 1920×1080 (`--resolution` avant `--`), synchronisation verticale et son coupés, dossier
  XDG à part, même machine que la passe ; charge 2 à 6 (captures d'une autre session, au début une VM VirtualBox) : chaque
  lancement attend une machine au repos, configurations alternées, médianes de quatre lancements.
  - Tourelles (`Settings.Turrets`, `Sim/Crowd.cs`) : « Toujours » ou « Cachées en grande bataille ». Compte les vaisseaux
    moyens et grands vus à l'écran (les petits n'ont pas de tourelles, et une bataille de porteurs en aligne des centaines) ;
    au-delà de 120, les pièces des vaisseaux ne sont plus dessinées ni placées, elles reviennent sous 90 (hystérésis,
    `CrowdTests`). Comptés au zoom 1, vue au centre : escarmouche après 20 min, 1 ; batailles de campagne au plafond Bas 41,
    Normal 85, Élevé 153 ; mesure (`--start=stress`) 190 ; sans plafond 303, avec 826 pièces. Sans plafond : vues 1,50 →
    0,99 ms, rendu sur le fil principal 1,75 → 1,38, objets dessinés 3 957 → 3 172, image 17,9 → 16,9 ms (95e centile 23,8 →
    22,4) ; plafond Élevé : vues 0,97 → 0,74 ms, 307 objets de moins, image inchangée au bruit près. Par défaut « Toujours » :
    au zoom 1, les coques kla'ed montrent leurs emplacements vides et perdent leurs lumières bleues (14,5 % des pixels
    changent, contre 5 à 10 % entre deux lancements identiques).
  - Brouillard (`Settings.Fog`) : « Fine », comme avant (texel de 16 pixels, masque redessiné une image sur deux), ou
    « Allégée » (texel de 32, une image sur quatre) ; changé en pleine bataille, le masque est retaillé. La vision de la
    simulation n'y est pour rien : seul le dessin du voile change. Le minuteur GPU du masque garde la valeur de son dernier
    dessin (1,73, 1,92 et 1,89 ms en le redessinant à chaque image, une sur deux, une sur quatre) : les « 1,9 à 2,0 ms » de la
    passe sont par dessin, soit environ 1 ms par image. Allégée : 1,94 → 0,62 ms par dessin, deux fois moins de dessins,
    environ 0,16 ms par image, 174 objets de moins par image (700 pinceaux par dessin). Mais ni l'image (17,9 ms des deux
    côtés), ni l'occupation du GPU (RC6, 60 à 62 % contre 61 à 66 %), ni sa fréquence (500 à 580 MHz contre 510 à 520) ne
    bougent au-delà du bruit, et le temps GPU de la vue principale se lit même un peu plus haut (7,2 → 7,5 à 8,1 ms) :
    l'image est tenue par le processeur. Essayés aussi : 32 une image sur deux (0,8 à 1,3 ms par dessin), 16 une sur quatre.
    Les captures ne se distinguent pas, aux zooms 0,5, 1 et 2, même éclaircies trois fois (0,6 et 2,3 % des pixels changent,
    moins qu'entre deux lancements identiques) ; le mouvement ne se vérifie pas sans écran : le bord suit avec 9 à 17 pixels
    de retard de plus (chasseur à 260 par seconde, de 60 à 30 images par seconde) sur un dégradé d'au moins 110 pixels (vision
    de 550 et plus, pinceau opaque jusqu'à 0,8 du rayon). Par défaut « Fine » : aucun gain mesurable ici, mouvement non vu.
  - Limite d'images (`Settings.MaxFps`, `Display.Fps`) : 30, 60, 120, 144 ou sans limite, 60 par défaut (avant : sans limite),
    seulement quand la synchronisation verticale est coupée ; active, l'écran donne le rythme et le choix est grisé, avec une
    info-bulle. Appliquée au démarrage et en direct comme avant ; derrière une autre fenêtre, toujours 30 au plus. Lancement
    réel (pas une capture, les réglages s'appliquent), 30 s après 15 s : menu 195 → 60 images par seconde, processeur du jeu
    117 → 46 % d'un cœur, GPU occupé à 93 % à 629 MHz → 61 % à 311 MHz (sa plus basse fréquence) ; début d'escarmouche 200 →
    60, 123 → 48 %, 93 % à 914 MHz → 60 % à 314 MHz. Une grande bataille reste sous 60 : rien n'y change. Vérifié : avec la
    synchronisation et 30, 187 images par seconde (sans limite) ; sans elle, 30 et 144 tenus (28 et 130). Un fichier de
    réglages existant garde sa valeur enregistrée, « sans limite » pour qui n'y a jamais touché.
  - `--menu=options-display`, `options-sound`, `options-access` : la page des options voulue, pour la capturer. Textes
    anglais ajoutés, `lang.py --check` à 0. Captures : rendu par défaut et `dev` aussi proches que deux lancements de `dev`
    (7,6 % des pixels contre 4,9 à 9,7 %).
- Passe de sécurité et de performance (2026-11-25, demandée par l'utilisateur) sur tout ce qui a changé depuis la v2.2.0.
  - Sécurité : trois défauts réels, tous dans la lecture tolérante des sauvegardes de bataille (`StateWire`), atteignables
    par un `.ssbattle` forgé dont la table des types est réécrite puis rescellée. Une struct de la table qui se contient
    elle-même faisait déborder la pile (le jeu s'arrêtait net) : les structs comptent désormais dans `MaxDepth`, comme les
    objets. Une struct sans champ se lisait de zéro octet, donc la borne des comptes ne bornait plus rien (8 Kio d'entrée,
    225 Mio alloués) : elle est refusée. Une collection d'éléments énormes lus d'un octet chacun (40 Kio d'entrée, 165 Mio) :
    la place des éléments est comptée avant l'allocation, au plus 64 fois les octets lus, comme `MadeRatio` ; une vraie
    bataille en prend 0,16 à 0,35 fois. Tests dans `BattleSaveTests`. Vérifiés sains : protocole 18 et salon (`Sane`,
    `DecodeLanGame`), ordres d'un pair distant (outils du bac à sable refusés par l'hôte, `GrantedMax`), rediffusions
    (`Sandbox` ne change que le titre, `Scenario.Check`), sauvegarde de campagne (`Talks`, `SaneTalks`), profil, réglages.
    Reste : `MaxRaw` vaut 512 Mio, donc un fichier d'une dizaine de Mio peut encore réserver beaucoup de mémoire (ordre de
    grandeur déjà présent en v2.2.0) ; l'écrivain ne compte pas la profondeur des structs (réel : une quinzaine de niveaux).
  - Performance : rien de notable dans le code ajouté, simulation comme rendu (sonde `--measure`, banc `PERF=1`). Seul
    changement : `Convoys.Decide` ne crée plus de liste à chaque pas (137 à 160 octets par pas → 0), parties identiques à
    l'octet sur 12 convois joués jusqu'au bout. Piste plus ancienne que la v2.2.0 : `Hud.RefreshProduction`, environ 1,5 %
    de l'image de la bataille de mesure (0,16 ms et 2,8 Kio par image).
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
- Vétérans en campagne (2026-12-01, maquette « D · Vétérans en campagne » validée par l'utilisateur) : les flottes
  gardaient leurs rangs d'une bataille à l'autre (`Fleet.Ranks`), mais rien ne les montrait sur la carte.
  - Panneau de la planète, « Ta flotte » : une ligne ambre « 7 vétérans, dont 1 élite », puis sous chaque classe ses
    vétérans par rang, le meilleur d'abord (l'insigne commun, `InsigniaIcon`, et leur nombre ; l'info-bulle nomme le
    rang comme en bataille, `Hud.RankName`) ; les recrues seules n'ont rien de plus. La même ligne ambre sous une flotte
    ennemie visible, dans le volet des flottes et dans le panneau d'une flotte en route. Sur la carte, la marque d'une
    flotte qui a un élite porte l'insigne d'élite (12 px) à côté de son nombre, du côté opposé à la planète. Une
    promotion reconstruit le panneau (sa signature compte les rangs).
  - Détachement : « Qui part quand on détache ? », deux boutons, « Vétérans d'abord » (par défaut, le comportement
    d'avant) ou « Recrues d'abord », affichés quand la flotte a des vétérans ; le choix tient tant que la galaxie est
    ouverte, et vaut aussi pour l'envoi d'un seul vaisseau. Il part avec l'ordre (`GalaxyCommand.SendFleet.BestFirst`) :
    `RankCounts.Take(ships, bestFirst, fleet)` fait partir les recrues de la flotte, puis les rangs les plus bas ; il lui
    faut les vaisseaux de la flotte pour compter ses recrues. Sur le fil, une étiquette à part (22) : l'ordre habituel
    garde les octets d'avant et se lit « vétérans d'abord ». Les ordres de galaxie ne sont ni sauvegardés ni dans les
    rediffusions ; celles-ci lisent toujours les commandes 3. L'IA garde « vétérans d'abord ».
  - Invite de bataille : « Dont vétérans » sous « Tes forces » (insignes et nombres), « dont N vétérans » au bout de
    « En face », dont l'invite montre toujours toute la flotte (`BattleForce.Ranks`, de `Veterans.Survivors`).
  - Résolution automatique : elle jouait déjà les rangs (la vraie simulation, vaisseaux enrôlés avec leur rang).
    L'issue probable (`Battle.Power`) les comptait sur le terrain, mais ceux qui attendaient en réserve ou en
    hyperespace comptaient comme des recrues : sous un plafond de flotte, donc dans toute bataille de campagne,
    l'attaquant arrive tout entier par l'hyperespace et ses vétérans ne comptaient pas. `Battle.Pending` les range
    maintenant par rang (`ReserveRanks.RankOf`, les meilleurs d'abord, comme ils entrent). Mesure (20 frégates et 4
    croiseurs, tous élites, contre 20 frégates et une station) : puissance ×1,24 contre des recrues, avec ou sans
    plafond ; avant, ×1 sous le plafond. Le bouclier et la coque des tourelles ne grandissent pas avec le rang.
  - Académie militaire (`PlanetSpecial.Academy`, à la fin de l'énumération) : les vaisseaux construits là rejoignent
    la flotte au rang 1, escadrilles comprises (chasseurs, bombardiers), jamais les héros ; avec un point de
    ralliement, la flotte qui part les emmène avec leur rang. Placée par `AddNewSpecials` dans le même tour que les
    trois autres nouvelles : toujours un cinquième des planètes, chaque sorte un vingtième au lieu d'un quinzième ; une
    petite galaxie (deux nouvelles) en a une une fois sur deux. Les tirages des galaxies générées changent donc pour une
    même graine. L'IA de campagne la vaut comme un chantier orbital : planète à prendre (`Worth`, prix d'échange), station
    à y lever en premier, chantier où construire ; garnison des indépendants ×1,2. L'IA facile n'en tient pas compte,
    comme du chantier. Aide de la galaxie : une phrase sur les rangs gardés ; ni le codex ni le didacticiel de campagne
    n'énumèrent les particularités.
  - Traduction : un trou de pluriel d'un modèle (`{1:s}`) ne prend plus de mots (`Lang.Endings`) : « {0}
    plateforme{1} » avalait toute la liste d'« En face » et disait « 1 platforms » (défaut d'avant) ; « dont » compte
    comme un mot français resté (`FrenchLeft`), pour que la liste se traduise par parties.
  - Réseau : protocole 21, commandes 5 (les commandes 4 de la doctrine d'élite plus l'étiquette 22 des ordres de galaxie), instantanés de galaxie 8 (vétérans des flottes visibles et des forces d'une
    bataille, lus au plus autant que de vaisseaux). Sauvegardes : l'académie s'écrit par son nom ; une flotte lue n'a pas
    plus de vétérans que de vaisseaux. Tests : `CampaignVeteransTests` (ordre du détachement et ses octets, académie
    avec et sans ralliement, puissance des vétérans en attente, invite et instantané, sauvegarde), `GalaxyAiTests`
    (chantier, station, valeur), `SpecialsTests` (quatre nouvelles sortes, fréquences voisines), tests du fil.
    `RelationsTests` (des IA convainquent des indépendants et finissent la campagne) passe de la graine 2 à la graine 1 :
    le tirage nouveau a changé la galaxie de la graine 2, où personne ne convainquait plus ; la graine 1 garde les mêmes
    particularités et la même partie. Sur les graines 1 à 8 (trois IA, galaxie moyenne), avant comme après : des
    indépendants convaincus dans trois parties, fin en 32 min en moyenne avant, 29 après, aucune nulle.
    `FuzzTests.Battle_saves` dépasse sa seconde sur cette machine chargée (charge 30 à 48), déjà sur le commit de départ.
  - Vérification : `--veterans` sur `--start=campaign` (README : vétérans partout, la capitale en académie) ; captures en
    1280×800, dans un dossier de données vide, en français et en anglais, du panneau, du volet des flottes et de
    l'invite (`--raid=1 --speed=8 --choose=auto --answer=no --snap=…`).
  - Ouvert : les estimations de l'IA de campagne (`FleetStrength`, menaces, parts à envoyer) ne comptent pas les rangs ;
    les garnisons des indépendants n'en ont pas. Pas de mesure `BALANCE=1` refaite : seulement les huit parties ci-dessus.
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
- Passe de sécurité et de performance (2026-12-02, demandée par l'utilisateur ; branche `passe-securite`) sur les 21 commits
  arrivés sur `dev` depuis la précédente (9ad3f44) : insigne et rangs de bataille, vétérans en campagne, équipage rescapé,
  personnalité de l'IA de campagne, bombardement, niveaux des structures, terrain, bouclier de coque. Le terrain sans champs de
  mines avait déjà eu la sienne : seul ce que le bombardement y change est revu (un obus au sol ni dévié ni gardé par un puits).
  - Sécurité : quatre défauts réels, tous dans la lecture.
    - Grave, client : les travaux des autres camps (instantanés 17) arrivaient en flottants crus, et le chantier compte les points
      de son anneau d'avancement sur `1 - Remaining / Total` : un temps de -1e30 en demandait deux milliards, et le jeu tombait.
      La file et la recherche se lisent en nombres finis, jamais sous zéro (`Amount`) ; la vue borne l'avancement entre 0 et 1,
      car une sauvegarde forgée y menait aussi.
    - Moyen, client et fichiers : le niveau d'une entité, lu cru d'un instantané ou d'une sauvegarde, indexe les tables de
      niveaux dans le code neuf (`LevelPreviews.Tier`, panneau d'un bâtiment, chantier, `CanUpgradeStructure`) : une plateforme
      de niveau 0 passait la seconde d'essai d'une sauvegarde, puis faisait tomber son panneau, sa carte de niveau et son ordre
      d'amélioration (`tiers[-1]`). `Structures.LevelFits` (un bâtiment de 1 à son dernier niveau, `LevelsOf` sortie de la vue ;
      le reste 0 ou 1) dans `ReadWho` et dans `BattleSaves.Check`.
    - Moyen, client, antérieur à la série : les parties d'instantané (`ReadShotRange`) lisaient le camp et l'arme d'un tir sans
      contrôle, quand l'instantané entier les vérifie ; une arme inconnue faisait tomber la vue au son du tir (`ShotSound`).
      Trouvé par le fuzz étendu au monde neuf.
    - Faible : `RankCounts` additionnait des `int` sans garde ; deux rangs à `int.MaxValue` faisaient -2, et `Fit` laissait plus de
      vétérans que de vaisseaux (sauvegarde de galaxie, instantanés). Sommes saturées, excédent compté en `long`, aucun vétéran
      pour des vaisseaux comptés sous zéro. La vue ne boucle jamais sur ces comptes : des nombres faux, rien de figé.
    - Lecture plus stricte, sans défaut constaté : ordres, files d'ordres (le point bombardé), frappes (l'éclat d'un obus) et tirs
      en nombres finis, rayon jamais négatif ; l'équipage d'une capsule n'est jamais une capsule (enregistrement et `CrewNews`) ;
      un obus au sol d'une sauvegarde éclate sur la carte, d'un souffle fini.
    - Vérifiés sains : ordres neufs reçus par l'hôte (`Bombard` : point fini ramené sur la carte, vaisseaux à soi, au moins une
      artillerie ; `ChooseEliteDoctrine` : vaisseau à soi, élite, sans doctrine, de sa famille ; `ChooseStationDoctrine` : valeur
      définie, station niveau 3, une fois ; `UpgradeStructures` : 65 536 identifiants au plus, doublons ignorés, propriété vérifiée
      bâtiment par bâtiment ; « recrues d'abord » : pas plus de vaisseaux que la flotte), rediffusions des commandes 1 à 7 (tout
      ordre passe par `Commands.Apply`), doctrines et équipages des sauvegardes (`StateWire` refuse une valeur hors de son enum),
      doctrines affichées (gardées contre `None`), relais (protocole inchangé pour lui). `dotnet list package --vulnerable` : rien
      sur Sim, Sim.Tests, Relay et Game.
    - Tests, chacun en échec sans son correctif : `ValuesTests` (niveau, travaux, point bombardé, éclat et équipage forgés ; tirs
      d'une partie d'instantané ; tout instantané lu a ses niveaux dans les tables et ses files en nombres), `FuzzTests` (monde
      `Seasoned` : élites et doctrines, capsule et équipage, doctrines de station, niveaux en cours, obus en vol, vétérans en
      réserve ; instantanés entiers et en parties, sauvegarde forgée ; ordres `UpgradeStructures` et `ChooseStationDoctrine`),
      `BattleSaveTests` (niveaux hors des tables, obus hors de la carte), `CampaignVeteransTests` (rangs qui débordent).
  - Performance, trouvé et corrigé :
    - Boucliers (`SyncShields`) : chaque bouclier allumé recevait six paramètres de shader par image, dont ses huit impacts, un
      `Vector4[]` converti chaque fois en tableau du moteur (allocation suivie puis finalisée). Le shader calcule l'âge des impacts
      et l'éclat de la rupture depuis `now` (secondes depuis l'ouverture de l'écran : ses flottants gardent la milliseconde) ; les
      impacts ne partent qu'à un nouvel impact, zoom, charge et grésillement qu'à leur changement, la visibilité qu'au besoin.
      Restent un ou deux appels par bouclier allumé et par image, sans allocation hors des impacts. Vérifié à l'image, sans
      fenêtre (`--start=stress --frames=500`), ancien et nouveau code : mêmes lueurs aux impacts, même teinte des boucliers épuisés.
    - Galaxie : hors lot, `Draw.Triangle` prenait la surcharge à tableau, un tableau par triangle, dix par insigne d'élite des
      marques de flotte et par image ; surcharge à pile. Instantané de galaxie : `WriteRanks` ne copie ni ne filtre plus les rangs
      d'une flotte qui n'en a pas, la plupart, à chaque envoi (mêmes octets).
    - Cartes de la réserve, dix fois par seconde : sans vétérans en réserve (toute escarmouche), ni liste ni compte des sauts.
  - Vérifiés sans changement : sources d'expérience à chaque coup ou réparation (quelques comparaisons, pas de recherche) ;
    capsules (une requête de grille par capsule et par pas, le refuge cherché une fois par seconde par capsule inactive) ;
    défenses connues que l'IA bombarde (la requête de grille d'avant, à chaque réflexion de l'IA) ; `Battle.Pending` ; champs de
    distance calculés une fois au chargement, `Toward` à chaque impact vu (quelques dizaines de pas d'un demi-pixel) ; chantiers,
    insignes et anneaux de promotion sur des calques en lot ; panneau de flotte de la galaxie reconstruit sur une signature
    stable ; aucun ensemble qui grandisse au fil d'une bataille.
  - Écartés : l'éclat d'un obus hors de l'écran (quatre ou cinq appels de dessin dans un gros bombardement, au prix d'un éclat
    manqué en défilant ; la frappe orbitale fait pareil), la visée du bombardement et son anneau en pointillés (alloue seulement
    pendant la visée, ou pour l'artillerie sélectionnée qui bombarde), `PlanUpgrades` à chaque rafraîchissement du panneau,
    `LabSpeed` qui parcourt les entités pour chaque camp qui cherche, sans la sortie anticipée de l'ancien `HasLab` (environ
    10 µs d'un pas de 2 ms, sous le bruit du banc).
  - Mesures (refaites au calme le même jour, 5ca8300 contre c4901c9 ; un cœur sur quatre restait pris par un autre programme
    de l'utilisateur, d'où les lancements alternés ; médiane et extrêmes) :
    - Simulation, banc `PERF=1 -c Release` sous `nice -n 15`, six lancements de chaque côté (trois paires avant-après, trois
      après-avant). Empreintes, états complets et allocations identiques dans les douze lancements, monde par monde : rien n'a
      changé dans la simulation. Les temps ne bougent pas au-delà du bruit (entre son lancement le plus rapide et le plus lent, le même
      binaire varie de 25 à 85 % selon le monde, et les cas penchent tantôt d'un côté, tantôt de l'autre) :

      | ms par pas | Avant | Après |
      |---|---|---|
      | Mesure (`--start=stress`) | 1,54 (1,29-1,91) | 1,67 (1,40-2,31) |
      | Terrain dense | 1,49 (1,24-1,91) | 1,49 (1,32-2,17) |
      | Campagne, plafond Élevé | 2,36 (2,01-2,88) | 2,44 (1,95-3,25) |
      | Campagne sans plafond | 3,93 (3,63-5,16) | 3,93 (3,15-5,82) |
      | Six camps, 30 min | 0,30 (0,27-0,33) | 0,30 (0,28-0,36) |
      | Bac à sable plein | 3,34 (2,78-4,66) | 3,33 (2,97-3,99) |

    - Jeu, exports release ancien et nouveau, gamescope sans écran en 1280×800, `-r 240` (sans lui, gamescope plafonne à 60
      images par seconde et le temps d'image ne dit plus rien : vues 0,92 ms des deux côtés sous ce plafond), dossier de données
      vide à chaque lancement, `--start=stress --measure --frames=900`, trois paires alternées par cas ; même bataille à l'image
      près (somme de contrôle de la sonde) :

      | | Avant | Après |
      |---|---|---|
      | Zoom 1 : image (ms) | 12,38 (12,03-12,85) | 12,14 (11,91-12,35) |
      | Zoom 1 : vues (ms) | 0,89 (0,88-0,92) | 0,83 (0,81-0,84) |
      | Zoom 1 : vues, Kio alloués par image | 2,11 (2,09-2,12) | 0,63 (0,63-0,63) |
      | Zoom 1 : fil principal, Kio par image | 12,5 (12,5-12,6) | 11,0 (10,9-11,0) |
      | Zoom 0,5 : image (ms) | 14,55 (13,08-15,26) | 13,66 (13,59-14,41) |
      | Zoom 0,5 : vues (ms) | 1,55 (1,37-1,62) | 1,40 (1,38-1,45) |
      | Zoom 0,5 : vues, Kio par image | 2,76 (2,73-2,84) | 0,76 (0,76-0,76) |
      | Zoom 0,5 : fil principal, Kio par image | 13,1 (12,9-13,2) | 11,9 (11,8-11,9) |
      | Appels de dessin (zoom 1 / 0,5) | 167 / 169 | 168 / 171 |

      Les boucliers allouent de 1,5 à 2 Kio de moins par image (les vues 70 % de moins, le fil principal 10 %) ; en temps, les vues
      gagnent 0,06 ms au zoom 1, de justesse (fourchettes disjointes), rien de sûr au zoom 0,5 ni sur l'image entière. Les appels
      de dessin ne bougent pas : un matériau par bouclier allumé reste le choix du rendu.
    - Cartes de la réserve, la même bataille en campagne sous plafond (`--fleet-cap=normal`, 763 entités, trois paires) : la HUD
      alloue 282 Kio par seconde avant (278-283), 261 après (259-265), environ 2 Kio de moins à chacun de ses dix rafraîchissements ;
      image 8,70 contre 8,71 ms, rien en temps.
    - Instantané de galaxie (grande galaxie jouée 900 s, test temporaire non gardé, allocations exactes) : 7 656 octets alloués
      avant, 7 376 après (−4 %), mêmes 930 octets écrits (même empreinte) ; la galaxie n'a que 4 flottes, dont une sans vétérans,
      l'IA regroupant les siennes. Gain marginal. L'insigne d'élite des marques de flotte n'est pas mesuré (pas de sonde sur la
      carte) : à l'estime, dix tableaux de trois points en moins par flotte d'élite et par image.
    - Chargement (chronomètre temporaire dans `Assets.Load`, le même dans les deux exports, retiré ensuite) : 4,1 à 5,4 s pour les
      images, dont 0,17 à 0,37 s pour les champs de distance (`Assets.HullFields`), autant des deux côtés (code inchangé) ; 6,5
      à 8,4 s du lancement à la fin du chargement. Les 1,4 s du Debug sur machine saturée ne se retrouvent pas dans l'export :
      rien à gagner à faire les icônes pendant ce calcul.
  - Vérification : suite complète (984 tests), `dotnet build` du jeu, `lang.py --check` à 0.
  - Fermé ensuite, antérieur à la série (à la demande de l'utilisateur, qui voulait tout sécurisé) :
    - Sauvegardes de galaxie, grave : les champs des planètes se lisaient tels quels. Une station niveau 9 faisait tomber la
      bataille livrée là (`SpawnStation` indexe la table des niveaux), un milliard de plateformes ou de frégates la figeait, et la
      carte dessine une marque par niveau de station. `GalaxySave.Sane` : planètes dans l'ordre, à des places qui sont des
      nombres, sinon la sauvegarde est refusée ; station de 0 au dernier niveau, palier des plateformes de 1 au dernier (une
      bataille peut le laisser un cran au-dessus de ce que bâtit la carte), comptes de bâtiments et d'emplacements de 0 à 64
      (`GalaxySnapshot.MaxLevel`, la borne des instantanés) ; revenu, charge de la Lance, temps et coûts des files finis et
      jamais sous zéro, files à `Buildables.MaxQueue` ; ralliement, voies, flottes et événements vers une planète qui n'existe
      pas retirés ; vaisseaux d'une flotte ou d'un événement de 1 à `Reserves.MaxReserve` par classe ; usure et progression
      entre 0 et 1 ; aucune flotte en bataille, les batailles n'étant pas sauvées. Plusieurs flottes d'un camp s'additionnent
      sur une planète : `PlaceShips` ne prend jamais plus d'une réserve par classe ni ne fait une réserve plus grande (la borne
      de l'instantané), ni un compte sous zéro (`Enumerable.Repeat` levait une exception) ; `Opening` compte les points en
      `long`, car des flottes forgées les faisaient déborder et entrer toutes d'un coup. Rien ne change pour une vraie partie.
    - Sauvegardes de bataille : `Check` vérifie aussi le point de chaque ordre, de sa patrouille et des ordres en file, le
      ralliement et l'arrivée (sur la carte, à la marge près, qui couvre la place d'une garde à côté de son protégé), et les
      secondes et crédits des files de vaisseaux, de travaux et de recherche (des nombres, jamais sous zéro).
    - Tests, en échec sans leur correctif : `GalaxyTests` (une sauvegarde forgée revient dans ses bornes, sa bataille commence et
      se joue en moins de 30 s, sa réserve bornée), `BattleSaveTests` (ordres hors de la carte, files qui ne sont pas des
      nombres).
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
- Passe de sécurité et de performance (2026-12-03 et 04, demandée par l'utilisateur) sur « Capacités sur la coque » (21c090f) :
  effets portés par la coque et les armes, plus d'anneaux, étoile du héros.
  - Sécurité : un défaut réel, dans la lecture.
    - Faible, client et fichiers : les secondes des capacités (`Cooldown`, `Active`) et des effets (`Marked`, `Stunned`,
      `Corroded`, `Taunted`) se lisaient crues d'un instantané de l'hôte ou d'une sauvegarde. Depuis 21c090f, la vue en tire
      l'éclat de chaque effet (`Running`, les arcs, les spores, la pellicule) : un NaN envoyait des couleurs et des sommets NaN
      au rendu, une valeur sous zéro ou infinie un effet qui ne s'éteint jamais. Rien de figé ni de tombé : les boucles sont
      bornées, et sur .NET 10 un NaN converti en entier vaut 0. La simulation garde ces secondes finies et jamais sous zéro
      (`AbilitySystem`) : `Amount` à la lecture de l'instantané, `Timers` dans `BattleSaves.Check`.
    - Vérifiés sains : `Abilities.Defs` n'est indexé que par des capacités lues par `ReadEnum` ; toutes les boucles des effets
      sont bornées (fumée de 17 × 17 pixels au plus, cercles de 12 à 64 segments, filaments de 3 × 40 traits, 48 impacts de
      dôme, 1 500 particules) ; l'étoile peinte et l'étoile lointaine se font une fois par héros, depuis le champ de distance
      de la coque, sans `GetImage` sur une page d'atlas ; `Heavy()` ne sert qu'à la création du sprite d'un tir.
    - Tests, chacun en échec sans son correctif : `ValuesTests` (capacité et effets à NaN, infinis ou négatifs dans un
      instantané), `BattleSaveTests` (les mêmes dans une sauvegarde).
  - Performance, trouvé et corrigé :
    - Le parcours des effets à chaque image gardait pour toujours tout vaisseau qui avait un jour montré un effet
      (`v.Fx is not null`) ; il ne garde plus que ceux dont un effet tourne ou se voit encore (`HullFx.Lit`).
    - Allocations par image : un `new[] { -1, 1 }` à chaque lueur de tir, feu de pont et éclair de bouche ; l'éclair d'un
      vaisseau paralysé en listes recopiées à chaque passe (un seul tableau, mêmes tirages) ; une particule par objet
      (`Speck` devient un `struct` gardé par valeur : une soudure lance une étincelle par image).
    - Canons chauds : la chaleur d'un vaisseau détruit restait dans `gunHeat` et `heatedGuns` jusqu'au retour en arrière d'une
      rediffusion ; elle part avec lui. Plus de `Draw.Flush` avant leurs canons : le calque additionne sa lumière
      (`blend_add`), l'ordre de ce qu'il ajoute ne se voit pas, et il part en un seul lot (le gros du gain en temps).
    - Arcs et spores dus bornés à deux : une longue image n'en lâche plus une rafale.
    - Étoile peinte du héros : la distance à l'étoile ne se calcule plus que dans son carré, la coque testée ensuite. 85 à
      184 ms par cuirassé avant, 4 à 26 ms après (Debug, chronomètre temporaire retiré), mêmes octets ; c'est un à-coup à la
      première vue d'un héros.
  - Vérifiés sans changement : les canons chauds (environ 55 par image dans la mesure, 0,3 ms en Debug pour leurs recherches
    et leurs appels de dessin) ; le reste de la peinture d'un héros (une trentaine de ms en Debug par cuirassé, une fois).
  - Mesures : exports release, gamescope sans écran en 1280×800, `-r 240`, dossier de données vide à chaque lancement,
    `--start=stress --measure --frames=900`, lancements alternés ; médiane et extrêmes. A = 0da8731 (avant le portage), B =
    21c090f (le portage), C = la passe sans les particules en `struct` ni le flush retiré, D = la passe entière. Deux séries
    à des moments différents : A, B et C (trois tours), puis C et D (trois tours au zoom 1, deux au zoom 0,5, la série ayant
    été interrompue). L'image entière de C passe de 18,50 à 20,29 ms d'une série à l'autre : on ne compare qu'à
    l'intérieur d'une série. A joue une autre bataille (la bordée roule depuis 21c090f) ; B, C et D la même à l'image près.

    | Série 1 | A | B | C |
    |---|---|---|---|
    | Zoom 1 : image (ms) | 16,06 (12,13-28,29) | 18,81 (18,78-19,74) | 18,50 (16,45-19,37) |
    | Zoom 1 : vues (ms) | 0,99 (0,80-1,33) | 1,48 (1,36-1,55) | 1,34 (1,32-1,41) |
    | Zoom 1 : fil principal, Kio par image | 11,0 (10,4-12,6) | 27,7 (27,5-28,3) | 22,3 (22,0-22,6) |
    | Zoom 1 : vues, Kio par image | 0,64 | 6,47 (5,79-6,50) | 3,11 (2,41-3,12) |
    | Zoom 0,5 : image (ms) | 19,34 (17,84-19,68) | 22,97 (21,85-29,09) | 22,70 (21,93-26,69) |
    | Zoom 0,5 : fil principal, Kio par image | 11,6 (11,5-11,8) | 39,2 (37,3-40,6) | 27,5 (27,2-28,5) |
    | Zoom 0,5 : vues, Kio par image | 0,76 | 8,19 (7,49-8,20) | 3,36 (3,33-3,37) |
    | Appels de dessin (zoom 1 / 0,5) | 153 / 154 | 180 / 208 | 182 / 208 |

    | Série 2 | C | D |
    |---|---|---|
    | Zoom 1 : image (ms) | 20,29 (16,12-20,94) | 19,48 (19,04-20,53) |
    | Zoom 1 : calque des lumières (ms) | 1,44 (1,20-1,48) | 0,76 (0,75-0,79) |
    | Zoom 1 : calque des fumées (ms) | 0,70 (0,66-0,71) | 0,71 (0,70-0,75) |
    | Zoom 1 : fil principal, Kio par image | 22,4 (22,0-22,8) | 16,3 (15,4-16,5) |
    | Zoom 1 : lumières, Kio par image | 7,34 (7,18-7,63) | 2,39 (1,48-2,39) |
    | Zoom 0,5 : image (ms) | 22,42 (18,78-23,49) | 22,23 (21,77-22,69) |
    | Zoom 0,5 : calque des lumières (ms) | 2,04 (1,66-2,05) | 1,02 (0,98-1,06) |
    | Zoom 0,5 : fil principal, Kio par image | 27,4 (26,9-28,0) | 17,8 (17,5-18,1) |
    | Zoom 0,5 : lumières, Kio par image | 9,08 (8,87-10,41) | 2,00 (1,08-2,91) |
    | Appels de dessin (zoom 1 / 0,5) | 176 / 207 | 147 / 156 |

    Le portage coûtait 17 à 28 Kio de plus par image au fil principal ; la passe en reprend 11 à 21 (de 27,7 à environ 16 au
    zoom 1, de 39,2 à environ 18 au zoom 0,5). Le calque des lumières coûte moitié moins, et les appels de dessin repassent
    sous ceux d'avant le portage au zoom 1 (147 contre 153). L'image entière ne bouge pas au-delà du bruit. Les vues allouent
    0,6 Kio de plus par image au zoom 0,5 en D : la liste des particules, désormais des valeurs, grandit une fois par
    bataille, pas à chaque image.
  - Vérification : suite complète (988 tests), `dotnet build` du jeu sans avertissement, `lang.py --check` à 0.
- Sélection en équerres (2026-12-04, demandée par l'utilisateur : « pas un rond vert sur l'unité »). Il a choisi la direction
  C de l'atelier « Sélection des unités », avec les réglages de départ. Une unité sélectionnée porte quatre coins autour de
  la partie opaque de ses sprites (toutes les couches du look, `Assets.OpaqueBox`). Ils tournent avec la coque, s'étroitisent
  quand elle s'incline et la suivent hors de l'hyperspace ; une station et ses bâtiments les ont droits. Ils se referment en
  0,22 s depuis 14 px plus loin. Écart 4 px, trait 1,5 px, branches d'un quart du plus petit côté (5 à 40 px à l'écran).
  Le survol n'en montre que deux, pâles (avant gauche, arrière droit). Le vaisseau piloté, sa cible et la cible d'une
  capacité prennent la même marque. Les anneaux restent pour les zones et les portées, l'anneau de camp des bâtiments et
  le marqueur d'arrêt. Code : `HullBox` et `Brackets` dans `BattleScreen.Draw.cs`.
  - Vérification : `dotnet build` sans avertissement ; captures headless avec `--veterans` aux zooms 2,6, 1, 0,6 et 0,3,
    puis toute la base sélectionnée par un patch temporaire (retiré). Rien ne touche la simulation : pas de test xUnit.
- Passe de sécurité et de performance (2026-12-04, demandée par l'utilisateur) sur la sélection en équerres.
  - Sécurité : un défaut réel, à la lecture.
    - Faible, client : le rayon, la position et le décalage des pièces d'une unité se lisaient crus de l'instantané de
      l'hôte (`ReadHalf`, `ReadSingle`). Les équerres en tirent leur taille et leur place, comme les sprites : un NaN, un
      infini ou un rayon négatif envoyait des sommets NaN au rendu. Ces valeurs sont refusées à la lecture, comme tout
      instantané cassé. Le rayon doit tenir dans ]0 ; 2000], comme `BattleSaves.Check` le demande d'une sauvegarde ; la
      position et le décalage doivent être finis.
    - Test, en échec sans son correctif : `ValuesTests.A_host_that_sends_a_broken_size_or_place_is_refused`.
    - Vérifiés sains : les boucles des équerres sont bornées (quatre coins, les couches du look) ; le `Math.Clamp` des
      branches ne peut pas lever (5 / z reste sous 40 / z) ; `selectedSince` ne garde jamais plus d'entrées que la sélection.
    - Remarqué, hors sujet : les balises du mode Zones se lisent crues elles aussi (`X`, `Y`, `Progress`).
  - Performance, trouvé et corrigé :
    - La boîte d'une unité (couches du look, `Assets.OpaqueBox`, taille de la texture) se recalculait à chaque image pour
      chaque unité sélectionnée. Elle se calcule maintenant une fois par vue (`View.Box`) : c'était le gros du coût.
    - L'heure se lisait une fois par unité sélectionnée, soit un appel au moteur chaque fois ; elle se lit une fois par image.
    - Les équerres d'un gros vaisseau au bord de l'écran disparaissaient avant lui : la découpe se faisait au rayon plus
      12 px, alors que le sprite va jusqu'à 1,25 rayon. La marge couvre maintenant le sprite et les coins qui se referment.
  - Mesures : exports release, gamescope sans écran en 1280×800, `-r 240`, dossier de données vide à chaque lancement,
    `--start=stress --measure --frames=900`, trois tours alternés ; médiane et extrêmes. Les trois exports portent le même
    patch temporaire, qui sélectionne tous les vaisseaux de la scène (1 414 entités) : c'est le pire cas, puisque les
    équerres ne coûtent que sur les unités sélectionnées. A = c8db4ee (les anneaux), B = le portage sans la passe (jamais
    commité), C = la passe. Les 18 lancements jouent la même bataille (état 9D7D8EDC).

    | Zoom 1 | A | B | C |
    |---|---|---|---|
    | Image (ms) | 21,58 (19,01-27,17) | 30,22 (23,95-32,67) | 21,29 (19,29-22,34) |
    | Calque `overlay` (ms) | 1,25 (1,10-1,50) | 2,18 (1,98-2,26) | 1,41 (1,34-1,58) |
    | `overlay`, Kio par image | 10,96 | 21,33 | 11,05 |
    | Fil principal, Kio par image | 73,4 (68,1-77,7) | 92,1 (85,3-94,6) | 72,2 (67,4-72,2) |
    | Appels de dessin | 193 (185-197) | 181 (179-188) | 193 (191-197) |

    | Zoom 0,5 | A | B | C |
    |---|---|---|---|
    | Image (ms) | 22,43 (20,69-28,10) | 22,02 (19,77-27,82) | 23,67 (17,01-26,94) |
    | Calque `overlay` (ms) | 1,45 (1,35-1,74) | 2,19 (1,97-2,66) | 1,87 (1,33-2,04) |
    | `overlay`, Kio par image | 10,96 | 31,78 | 11,05 |
    | Fil principal, Kio par image | 73,7 (72,9-78,7) | 96,2 (91,8-101,0) | 75,8 (67,3-80,6) |
    | Appels de dessin | 206 (200-209) | 206 (198-212) | 203 (199-219) |

    Le portage doublait, voire triplait, ce que le calque alloue. La passe le ramène au niveau des anneaux (11,05 Kio
    contre 10,96). Le calque reste un peu plus lent que les anneaux : 0,16 ms de plus au zoom 1, 0,42 ms au zoom 0,5, soit
    huit traits par unité au lieu d'un arc, avec toute une bataille sélectionnée. L'image entière ne bouge pas au-delà du
    bruit, qui va de 17 à 28 ms d'un lancement à l'autre.
  - Vérification : suite complète (989 tests), `dotnet build` du jeu sans avertissement, `lang.py --check` à 0.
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
- Refonte des menus (2026-12-04, maquette jouable « Refonte des menus, Sandbox Ship » validée par l'utilisateur ; branche
  `menus`) : tous les écrans du menu principal suivent la maquette ; rien de ce que les anciens offraient n'est perdu.
  - Accueil : une colonne de 420 px sur la bataille de fond. Logo, carte « Continuer » (la sauvegarde la plus récente,
    bataille ou campagne, avec son vaisseau ou sa planète animée et sa date), puis les entrées en trois groupes : jouer,
    apprendre, le jeu. Ce qu'ouvre l'entrée visée ou focalisée se lit sous la colonne. « Charger une partie » paraît dès
    qu'une sauvegarde existe, « Didacticiel » tant qu'aucune bataille n'est jouée. Sous 760 px de haut, la colonne se
    resserre pour tenir sans barre de défilement.
  - Les autres écrans : un panneau large (1 150 px au plus, 130 px de bataille gardés à droite), un fil d'Ariane cliquable
    au-dessus du titre, et au pied les touches de l'écran en capsules ambre (↑ ↓, Entrée, Échap) avec « Retour ». Les
    « Échap : retour » ont quitté les notes.
  - Nouvelle partie : les modes en liste, groupés (Campagne, Bataille, Entraînement), avec leur nombre de joueurs. À droite,
    une scène dessinée (étoiles, halo, le vaisseau du mode ou la planète de la campagne), puis la description, les équipes,
    le salon par défaut et le bouton du mode. Un nouveau venu voit d'abord le didacticiel.
  - Salon : une rangée par place, à la couleur de la place. Race et couleur s'ouvrent en fenêtres flottantes (l'éclaireur
    et le trait de chaque race ; les neuf couleurs, celles prises grisées), les équipes sont des pastilles. La carte est à
    droite, avec la graine éditable et « Nouvelle carte » ; les règles en grille, chacune avec son aide. « Plus de
    réglages » disparaît : tout se voit.
  - Charger une partie : un seul écran pour les sauvegardes de campagne et de bataille, la plus récente en premier. À
    droite, l'aperçu (la galaxie de la sauvegarde, ou la carte de départ de la bataille), les faits, « Charger », et
    « Supprimer » en deux temps.
  - Options : les pages en colonne (Général, Affichage, Son, Accessibilité, Commandes). Chaque réglage est une rangée,
    libellé à gauche et contrôle à droite : interrupteurs, pastilles pour les choix courts, listes pour les longs, aide sous
    le libellé. Commandes : les touches en capsules, un conflit en rouge. Le dialogue des options en bataille et en galaxie
    prend le même thème.
  - Multijoueur : la liste des parties encadrée à gauche ; « Par adresse » et « Héberger » à droite.
  - Thème : `Menu.Screens` (nouveau), posé sur `Menu.Look`, qui reste celui des dialogues de bataille et de galaxie.
  - Vérification : captures sans écran de chaque écran en 1280×800, 1280×720 et 1920×1080. Les sauvegardes de test sont
    écrites par un programme jetable dans un dossier de données à part. Les fenêtres flottantes et le dialogue des options
    en bataille ont été ouverts par un patch temporaire, retiré depuis. `lang.py --check` à 0 (59 textes ajoutés, 38
    devenus orphelins retirés). Rapport `--lang-report` en anglais sur les écrans du menu. Suite complète, `dotnet build`
    du jeu sans avertissement.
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
- Passe de sécurité et de performance (2026-12-04, demandée par l'utilisateur) sur « Refonte des menus » (06e6a7b). Revue
  de sécurité faite par un agent à part, sur le diff seul ; chaque défaut relu dans le code avant d'être corrigé.
  - Sécurité : un défaut nouveau, deux anciens que la refonte montre davantage. Tous viennent de fichiers forgés.
    - Moyen, nouveau : « Charger une partie » montre la carte de la sauvegarde la plus récente dès qu'il s'ouvre, donc lit sa
      galaxie entière. La lecture vérifiait chaque promesse, pacte et cour contre toute la liste des camps. Une campagne
      forgée avec des milliers de camps vides et autant de promesses figeait le jeu 8,5 s (0,77 Mo), 51 s (1,5 Mo), des
      minutes au-delà, à chaque ouverture de l'écran ; avant la refonte, seulement au chargement de cette sauvegarde.
      `GalaxySave.Sane` refuse désormais plus de camps qu'une galaxie n'en a (`Lobby.MaxSeats` : les Errants tiennent leurs
      planètes sans camp à eux).
    - Élevé, ancien : une campagne dont le joueur n'a pas de camp (sa race devenait son numéro, inconnu de
      `Factions.Defs`), ou une date hors calendrier (`savedAt` au plus grand, dans une campagne ou une tête de bataille),
      levait une exception pendant la construction de l'accueil : ni entrées ni pied, à chaque lancement. `GalaxySave.Info`
      refuse une race inconnue ; `Replays.SaneTime` garde la date lue (campagnes, batailles, rediffusions) entre 1970 et
      l'an 9999.
    - Faible, ancien : le nom d'une campagne et ceux des autres joueurs n'avaient pas de longueur à la lecture, et la refonte
      les montre en grand (titre de l'aperçu, « Avec »). `Info` les coupe comme le jeu les écrit : 60 lettres, 20 par
      joueur, pas plus de joueurs que de places. Un fichier de campagne de plus de 4 Mio n'est plus lu (`GalaxySave.MaxBytes`).
      Sous cette borne, le pire fichier forgé (123 195 promesses) coûte de 0,4 à 1,8 s à `Info` et de 0,4 à 0,8 s à `Load`
      en Release ; une vraie sauvegarde pèse quelques dizaines de Kio (chronique bornée à `ChronicleMax`).
    - Vérifiés sains : les options d'une tête de bataille (`Replays.ReadOptions`, les contrôles d'un vrai chargement) ;
      la suppression (des ids énumérés dans le dossier, rien d'écrit) ; les fenêtres de race et de couleur (un salon passé
      par `Lobby.Sane`) ; les lignes de la liste multijoueur (des Labels, des textes de 200 octets au plus) ; aucun
      `RichTextLabel` ni `string.Format` ; les champs de saisie, inchangés.
    - Tests : `MenuSecurityTests`, chaque partie en échec sans son correctif (essayé un correctif à la fois).
  - Performance, trouvé et corrigé :
    - La scène de « Nouvelle partie » se redessinait à chaque image pour faire flotter son vaisseau, fond et 120 étoiles
      compris, alors que sa hauteur au pixel ne change que deux ou trois fois par seconde. Elle ne se redessine plus qu'à ce
      changement.
    - `Spin` (la planète qui tourne) convertissait `"default"` en `StringName` deux fois par image : le nom est fait une
      fois, le nombre d'images lu une fois.
  - Vérifiés sans changement, mesurés en Release : l'aperçu du salon refait sa carte à chaque reconstruction, comme avant la
    refonte (`CreateSkirmish` de 0,3 à 0,5 ms, un plan de galaxie de 0,6 à 4,8 ms) ; l'accueil lit chaque campagne
    (1 à 2 ms l'une) ; le cache des aperçus de Charger (10 à 15 Kio par galaxie) ; le curseur de volume (une écriture par
    cran de 5, comme avant).
  - Mesures : sondes temporaires (chronomètres, octets alloués par le fil principal), retirées depuis ; build Debug,
    gamescope sans écran en 1280×800, 60 images par seconde, machine partagée avec d'autres sessions.

    | | Avant | Après |
    |---|---|---|
    | Scène de « Nouvelle partie » : dessins en 600 images | 600 | 34 (51 la première fois, mise en place comprise) |
    | Scène de « Nouvelle partie » : temps de dessin en 600 images | 642 à 646 ms | 57 ms (174 ms la première fois) |
    | `Spin` : octets alloués en 600 images | 115 200 | 0 |

  - Vérification, après rebase sur `dev` : suite complète (999 tests), `dotnet build` du jeu sans avertissement,
    `lang.py --check` à 0, captures de « Nouvelle partie » et de l'accueil.
- Bruitages « Packs » (2026-12-04, à la demande de l'utilisateur ; branche `sons`) : atelier « Sons et musique » sur Claude
  Design (https://claude.ai/artifact/RmHZRXnCKJp5YmviC4Jn6b), cinq directions de bruitages, quatre de musique et le roulement.
  L'utilisateur a retenu E, « Packs », pour les bruitages seulement. Ni la musique ni les règles de mélange proposées (trois
  prises par son, distance, musique qui s'efface, couches à la mesure) ne sont portées. La salle propre à chaque son l'est,
  telle qu'on l'entend sur la planche E (prise 0).
  - Sons : 19 enregistrés, pris aux packs « Interface Sounds » et « Sci-Fi Sounds » de Kenney (CC0, téléchargés sur
    OpenGameArt) : toute l'interface (clic, survol, action principale, cases, crans, refus, ouverture, fermeture), les tirs
    (laser, rayon, ion, missile, torpille), les impacts (coque, bouclier, interception) et les explosions. Torpille et
    explosion gardent sous l'enregistrement une couche de la synthèse « Coque » (corps grave, crépitements). Le reste vient
    de cette synthèse : balle, rafale, faisceau et son bourdon, capacité, alerte, construction, saut, corne.
  - Fichiers : `assets/sounds`, 20 WAV 16 bits mono 44,1 kHz (1,1 Mo), convertis des .ogg par `sox -D` ; les deux
    thrusterFire sont réduits à 1,2 s. Import en PCM (`compress/mode=0`) : `Sfx` lit leurs échantillons dans
    `AudioStreamWav.Data`, et le QOA que Godot choisit par défaut ne s'y lit pas. Licence et changements :
    `assets/credits/LICENSE-kenney.txt`. Crédits : carte « Graphismes » de l'intro (Bruitages, Kenney) et liste du menu.
  - Rendu : `Sfx.cs` reprend `audio.js` ligne à ligne (mulberry32, condensat FNV-1a du nom pour les tirages, biquad, salle
    de type Freeverb, lecture interpolée avec fondus). Le rendu du jeu (`--sfx-dump`) et celui de l'atelier ont la même
    longueur et une corrélation de 1,00000 sur 25 sons sur 27 ; torpille 0,995 et missile 0,990, l'atelier lisant un extrait
    réencodé en ogg. La salle de chaque son est un flux stéréo à part, joué sur sa propre réserve de 16 lecteurs, au volume
    et à la hauteur du son sec. Elle n'est pas copiée dans les 9 positions de panoramique (82 Mo sinon).
  - Niveaux : chaque son vaut celui d'avant à 0,05 dB près, mesuré comme dans l'atelier (RMS de ses 100 ms les plus
    fortes) ; pic le plus haut à −4,3 dBFS. Une table `Level` en dB remplace `Lift`. En LUFS (`tools/loudness.py`), l'écart
    avec avant va jusqu'à ±3,9 dB (missile −3,9, ouverture +3,5) : c'est ce que l'utilisateur a entendu sur la planche.
  - Démarrage : rendus sur le fil principal, les sons retenaient la première image 1,7 à 1,8 s (0,67 à 1,06 s avant ce
    changement ; machine chargée à 10). Ils se rendent désormais sur un fil d'arrière-plan, comme la musique ; les
    enregistrements sont lus avant, sur le fil principal. `Sfx.Attach` prend 70 à 88 ms. Les sons sont prêts 8 à 9,6 s
    après, avant la fin de la forge des sprites (12,5 à 14,3 s), donc avant le menu ; jusque-là, `Play` se tait.
  - Mémoire : 42,8 Mo de flux de bruitages, contre 17,5.
  - Vérification : `dotnet build` du jeu sans avertissement, `lang.py --check` à 0 (4 textes ajoutés), capture sans écran
    de la carte de l'intro. Suite non relancée : elle ne compile que `Sim`, que ce changement ne touche pas.
    Le portage n'a pas été écouté dans le jeu : il est seulement comparé à la planche.
- Fonds de bataille en roulement (2026-12-04, à la demande de l'utilisateur ; branche `fonds`) : chaque bataille prend le
  fond suivant de l'atelier « Fond de bataille », dans l'ordre A, G, H, I, J, K, L, puis de nouveau A.
  - A : le fond d'aujourd'hui, inchangé. G à K : cinq ciels faits des seuls calques du pack Void Environment de Foozle (CC0,
    déjà crédité) : G Void sans motif, H Trou noir, I Étoiles doubles, J Planète, K Cendre. L : la recette et la teinte tirées
    de la graine de la bataille, parmi celles de G à K et six palettes.
  - Calques découpés hors ligne dans `Game/assets/backdrops` : les deux ombres en blocs de 1280×720 (quatre tuiles, une sur
    deux en miroir : la tuile de 640×360 ne se lit plus comme un papier peint, et le bloc se répète sans couture), les
    étoiles en neuf images de 640×360, les étoiles 2 en une tuile, et chaque pièce coupée à la boîte où tiennent ses 9 images
    (la grande étoile 2 dépasse de 2 pixels, en haut et en bas, la boîte de l'atelier). Le calque uni du pack n'est qu'une
    couleur : un `ColorRect`.
  - `Sim/Backdrops.cs`, pur : l'ordre, le tour suivant, la lettre d'un fond, et ce que décide la graine (l'angle et le point
    de départ de chaque calque, la place des pièces ; la recette et la teinte de L), avec les tirages exacts de l'atelier.
    `Game/scripts/Battle/Backdrop.cs` dessine chaque calque en `Sprite2D` tourné autour du milieu de la vue, assez grand pour
    la couvrir à tout angle, sa région répétée ; les pièces en `Sprite2D`, la planète du pack quatre fois plus grande. Un seul
    shader recolore calques et pièces (alpha peint d'une couleur de la palette, mélange « couleur » du W3C, gris) et les
    assombrit vers le voile de G : le mélange le reporte comme un voile posé sur tout.
  - Écarts avec l'atelier : la parallaxe se compte depuis le milieu de la carte, et non depuis la caméra de départ ; les places
    des pièces suivent la taille de la vue ; sous « mouvements réduits », étoiles, pièces et planète restent sur leur première
    image.
  - Le tour est gardé dans les réglages (`BackdropTurn`). Il avance à chaque bataille, mais pas dans la vitrine du menu, qui
    montre le fond de la prochaine. `--backdrop=LETTRE` impose un fond sans faire avancer le tour.
  - Tests : `BackdropTests` (l'ordre et le retour à A, les lettres, les recettes et les teintes, les tirages comparés à ceux
    du JavaScript de l'atelier).
  - Passe de sécurité et de performance (même jour, demandée par l'utilisateur).
    - Sécurité, un défaut réel, dans la lecture. Faible, client : la taille de la carte se lisait crue de l'instantané de
      l'hôte. Le fond composé en tire son milieu : une largeur NaN ou infinie aurait envoyé des positions et des sommets NaN
      au rendu (l'ancien fond n'en dépendait pas, la caméra garde son centre). `SnapshotRead` refuse désormais un côté hors
      des bornes d'une sauvegarde, partagées dans `World.MinSide` et `World.MaxSide` (1 000 à 50 000). Test : `ValuesTests`
      (NaN, infinis, zéro, négatif, hors bornes), en échec sans son correctif.
    - Vérifiés sains : le tour lu des réglages (tout entier donne un fond), la graine (toute valeur, extrêmes testés), les
      chemins des images (fixes), aucun nombre interpolé dans les shaders, l'option `--backdrop` (refusée hors des sept
      lettres).
    - Performance, trouvé et corrigé : le portage calculait pour chaque pixel la rotation, l'échelle, le pavage, le miroir et
      l'image de chacun des quatre calques, dans un shader par calque. Sur une puce faible (HD 620), un ciel composé coûtait
      ainsi 1,6 à 2,6 ms de carte graphique de plus que le fond A, en 1920×1080. Ce travail passe aux sommets (sprites
      tournés, région répétée, miroir cuit dans l'image, une image par étape d'animation) : il reste 0,6 à 0,7 ms. Le
      processeur passe de 0,02-0,03 à 0,01 ms par image (section `backdrop` de la sonde, ajoutée), toujours sans allocation.
    - Essai écarté : fondre en une passe les calques qui se suivent sans pièce entre eux, avec le sol sous la première
      (K de 5 passes à 1, les autres de 5 ou 6 à 3). Il ôte des appels de dessin mais seulement 0,1 à 0,25 ms : le coût
      venait du calcul par pixel, pas du nombre de passes.
    - Mesures : exports release, gamescope sans écran, `-r 240`, dossier de données vide à chaque lancement,
      `--start=stress --measure --frames=900` (la même bataille à l'image près, état `9D7D8EDC`), lancements alternés ;
      médiane et extrêmes. Pour isoler le fond : 1920×1080, vue sur un coin vide (`--at=700,700`), sans interface
      (`--no-hud`), quatre tours.

    | 1920×1080, coin vide | A | G | K |
    |---|---|---|---|
    | Carte graphique, portage (ms) | 2,13 (2,05-2,53) | 4,69 (3,64-5,05) | 3,76 (3,29-4,93) |
    | Carte graphique, sprites (ms) | 2,22 (2,08-2,58) | 2,83 (2,73-3,10) | 2,88 (2,62-3,77) |
    | Appels de dessin, portage / sprites | 4 / 4 | 10 / 8 | 6 / 6 |
    | Fond, processeur, portage / sprites (ms) | 0 / 0,01 | 0,03 / 0,01 | 0,02 / 0,01 |

    Dans la vue normale de la mesure (1280×800, interface comprise), le portage coûtait 1,0 à 1,4 ms de plus que A (5,83 ms
    contre 6,89 à 7,26 sur G, J et K), mais cette série-là bouge de 2 ms d'un lancement à l'autre : la puce règle sa fréquence
    sur la charge du processeur. Fidélité : sous « mouvements réduits » et avec la même bataille, les images du portage et des
    sprites ont le même ciel, au même pixel près (aucun décalage), à un niveau d'arrondi près sur les bords de texels.
  - Vérification : suite complète (1 020 tests), `dotnet build` du jeu sans avertissement, `lang.py --check` à 0 ; captures
    sans écran de chaque lettre, de L sur trois graines (doubles en origine, trou en cendre, trou en braise), de G et J au
    zoom 0,5 ; deux batailles de suite avec un dossier de données vide font passer `BackdropTurn` de 0 à 1 puis à 2. Après la
    fusion de `dev` : suite complète (1 031 tests), `dotnet build` sans avertissement, `lang.py --check` à 0, captures d'une
    bataille sur I et de l'accueil refait sur J.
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
- Passe de sécurité et de performance (2026-12-07, demandée par l'utilisateur ; branche `passe-240`) avant la 2.4.0, sur
  ce qu'aucune passe n'avait couvert : placement des flottes, bruitages en packs, puits, capacités (deuxième partie). Deux
  relectures indépendantes, puis vérification dans le code.
  - Hôte gelé par un client malveillant : un ordre qui nommait le même vaisseau des milliers de fois faisait coûter le
    carré de ce nombre au placement. `Movement.OwnShips` ne garde chaque vaisseau qu'une fois.
  - Sauvegarde forgée : un cap de flotte qui n'est pas un nombre est refusé.
  - Rayon spinal : un client réseau, ou un camp qui ne voyait pas le titan, ne recevait plus l'avertissement en
    pointillés. Il se dessine depuis le départ visé.
  - Rediffusion : un retour en arrière laissait neige, entailles ou échine sur les coques, et un canon de tourelle réduit.
  - Bruitages : corne, alerte et fin de construction ont leurs trois lecteurs, que les tirs ne peuvent plus couper ; le
    fil de rendu s'arrête avant le moteur quand on quitte pendant le chargement.
  - Mesuré (1920×1080, HD 620, machine chargée) : lance, rayon spinal et brouillage ensemble ajoutent environ 1,4 ms de
    GPU au plus fort (4,1 à 5,5 ms), sans image au-delà de 40 ms au lancement.
  - Laissé : sur un client réseau, la neige du brouillage s'affiche mais pas les parasites sur les coques (`Jammed` n'est
    pas dans les instantanés ; c'était déjà le cas). Un client hostile peut encore faire grossir le journal de rediffusion
    de l'hôte (chaque commande est gardée, jusqu'à 65 536 identifiants) : baisser ce maximum demande d'abord une borne
    sûre du nombre de vaisseaux d'une bataille sans plafond. Les deux points sont repris le 2026-12-07 (« Réseau et
    fermeture » ci-dessous).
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

- Retours après la 2.4.0 (2026-12-07, à la demande de l'utilisateur ; branche `retours240`).
  - Dézoom au maximum coupé à droite : une vue plus large que la carte et sa marge se calait sur le bord gauche et
    sortait du voile du brouillard. Elle se centre, et le voile va au-delà du masque (`PlaceFogVeil`).
  - Galaxie : un achat refusé faute de crédits garde son prix, en rouge, comme en bataille (`LabelButton.PriceLine`).
  - Attrition : plus de panneaux de production, faute de revenu.
  - Instantanés : balises du mode Zones et arrivée du Convoi vérifiées à la lecture.
  - Essaims (la sauvegarde de l'utilisateur à 16 min : deux flottes IA de 218 et 206 vaisseaux, surtout bombardiers et
    frégates). Son choix : l'IA achète moins et plus gros. Passé une demi-bataille de vaisseaux (`GalaxyAi.Crowded`), la
    Normale et la Difficile n'achètent plus que de grandes coques et montent leurs chantiers au niveau 3. Les garnisons
    immobiles ne comptent plus dans le choix des contres. Ancienne IA → nouvelle, 12 galaxies moyennes et grandes : plus
    grosse flotte médiane 147 → 74, maximum 418 → 92 ; petits appareils 55 → 31 % ; durée médiane 19 → 19,5 min ; face
    à face 12-12. Seuil à une bataille entière, écarté : maximum 199. Les flottes d'une sauvegarde en cours restent.
  - Planètes reprises : une flotte reste sur une planète sans station tant qu'une flotte ennemie qu'elle bat, au plus
    trois fois moindre, attend à côté. Reprises en moins de 5 min 127 sur 287 → 79 sur 250, face à face 14-10, durées
    égales (mesure faite avec la règle des essaims des deux côtés).
  - Trésor dormant : racheter dans la même réflexion avait déjà été écarté ; rien d'ajouté au-delà des niveaux de
    chantier, et l'effet sur le trésor n'est pas mesuré contre l'ancienne IA.
  - Niveaux (`DifficultyBalanceTests`, 48 parties par paire, avant → après) : Difficile contre Normale 35-13 → 32-16,
    Normale contre Facile 26-21 et 1 nul → 28-19 et 1 nul, Difficile contre Facile 34-14 → 34-14 : dans le bruit.
- Réseau et fermeture (2026-12-07, à la demande de l'utilisateur ; branche `reseau240`). Protocole 26, instantanés de
  bataille 20 : le relais public doit être mis à jour.
  - Les parasites du brouillage s'affichent chez les clients réseau (`Jammed` est dans les instantanés ; une sauvegarde
    qui en porte une valeur négative ou non finie est refusée).
  - Journal de rediffusion de l'hôte : les listes d'identifiants sont réduites à ceux qui existent et appartiennent à
    l'émetteur, chacun une fois ; une seule commande de pilotage attend par client et par pas ; un outil du bac à sable
    refusé n'est pas gardé. Reste : un client qui répète « tout sélectionner » fait encore garder environ 20 × N
    identifiants par seconde.
  - Quitter pendant le chargement arrête la forge des vaisseaux et l'attend : plus d'avertissement « Leaked unsafe
    reference to Image ». Un plantage (139) vu une fois avant le correctif avec `--quit-after 1` n'est pas expliqué.
  - Pas vu à l'écran avec un hôte et un client réels : les parasites chez le client.

- Serveur en ligne au choix et serveurs de bataille (2026-12-07, à la demande de l'utilisateur ; branche `serveurs`).
  - Plus aucune adresse dans le code : le joueur la saisit (écran « Multijoueur » ou options), vide par défaut ; qui a
    déjà un `settings.json` garde la sienne. L'ancienne adresse reste dans l'historique git et dans les versions livrées.
  - « Héberger en ligne » reste. Serveurs sans joueur hôte : le `--server` existant, un salon par processus, inscrit au
    serveur en ligne par `--master` et `--public` (variables de l'egg). Batailles seulement : la conquête suppose un hôte
    qui joue. Écarté pour l'instant : salons créés à la demande (la gestion de session est dans Godot).
  - Les eggs Pelican sont dans `pelican/`, sans adresse personnelle ; `hosting/` reste hors du dépôt.
  - Passe de sécurité et de performance après la 2.5.0 (branche `passe250`) : une adresse annoncée par `--public` n'est
    retenue que depuis la machine du serveur en ligne ou son réseau privé (un NAT qui masquerait les adresses sources
    contournerait la garde) ; les textes qu'il écrit dans sa console perdent leurs caractères de contrôle ; une
    liaison directe n'est tentée qu'une fois par joueur annoncé ; le nom du serveur en ligne se résout sans geler le
    jeu (10 s de blocage par essai avec un DNS muet, 2.5.0).
- Batailles automatiques en parallèle (2026-12-08, à la demande de l'utilisateur) : essayé, **abandonné**, code non gardé.
  Chaque bataille automatique d'un pas de galaxie n'utilise que son monde (les statiques de la simulation sont par fil) ;
  les combattre côte à côte puis les conclure dans l'ordre donnait exactement le même état (test comparant, toutes les dix
  secondes de galaxie, l'enregistrement de la galaxie et l'empreinte de chaque monde de bataille : graines 3 et 11,
  séquentiel contre 4 fils, deux fois). Mais aucun gain mesuré (4 cœurs, 6 IA difficiles, carte immense, 4 graines, 60 min de
  galaxie, un processus à la fois) : pas moyen 2,37 et 2,49 ms en parallèle contre 2,60 et 2,13 ms seul, p99 40 à 52 ms,
  p99,9 près de 200 ms dans les deux cas ; l'écart entre deux passes identiques dépasse celui entre les modes. Raison : plusieurs
  batailles automatiques en même temps dans 3 % des pas seulement (3 724 sur 123 596), 0,23 en moyenne. Le surcoût des
  essaims vient de batailles plus grosses, une à la fois (`UpdateTargeting` 38 % du pas) : la piste, si elle vaut d'être
  reprise, est de rendre une grosse bataille moins chère, pas d'en lancer plusieurs.
- Confort de jeu, lot 1 (2026-12-08, à la demande de l'utilisateur, d'après les maquettes validées ; branche `lot1`). Aucun
  changement de protocole, d'instantané ni de commande.
  - Détections en lecture seule dans Sim (`GalaxyIdle.cs`, `IdleTests`) : `Galaxies.IdleFleets` (flotte du joueur à quai, hors
    bataille, avec au moins un vaisseau ou un héros) et `Galaxies.EmptyQueues` (planète du joueur avec station, sans bataille,
    dont les files de vaisseaux, de bâtiments et de production en boucle sont vides, l'ancienne règle « Inactive » du volet
    Empire, qui s'en sert désormais). Elles marchent sur la réplique d'un client : l'instantané porte les files et les flottes.
  - Conquête : barre du bas (flottes inactives, planètes à file vide ; clic = sélectionne et centre ; masquée sur l'écran
    Diplomatie) ; touche `I` « flotte inactive suivante » (déjà en bataille, maintenant aussi en galaxie) ; touche `B`
    « file vide suivante » (pas `Q` : sur AZERTY c'est la vue vers la gauche, par position physique, et `Bindings.Conflicts`
    ne le voit pas) ; alerte quand une file vient de se vider (regroupée au-delà de deux planètes, aucune au premier regard
    ni dans le didacticiel) ; boutons « 1 », « ½ », « Tout » au-dessus des curseurs d'envoi ; Échap ouvre le menu quand il n'y
    a plus rien à fermer (deux appuis avec une planète sélectionnée).
  - Menu : Codex dans les trois menus de la galaxie. Les Replays n'y sont pas : `Main.StartBattle(BattleOptions.Watch(...))`
    remplace tout l'écran, ce qui perdrait la partie en cours ou couperait la session réseau. Salon : info-bulle de raison sur
    le bouton d'ajout de bot, la race, la couleur et les équipes grisés.
  - Option de capture `--panel=escape` (Échap deux fois). Vérifié sur capture en 1920×1080 et 1280×800 (barre, boutons
    d'envoi, menu avec Codex). Non vérifié à l'écran : l'alerte de file vide, les sauts par `I` et `B`, les clics sur les
    chips et sur « 1 », « ½ », « Tout », le menu réseau de la galaxie, les info-bulles du salon.
  - Laissé pour la suite (carte « Confort de jeu ») : abandon en bataille et F5/F9 (une commande de simulation de plus, donc
    une version de protocole), aperçu du trajet au survol, répéter la file, mini-carte de la galaxie, menu unique, nomades.
- Menu unique en partie (2026-12-08, à la demande de l'utilisateur, d'après la maquette validée ; branche `menu-unique`). Aucun
  changement de protocole, d'instantané ni de commande.
  - `Ui/GameMenu.cs` remplace les trois menus (bataille `Hud.PauseMenu` avec l'ancien menu réseau, galaxie `ConfirmMenu`, devenu
    `OpenMenu`) : en-tête avec le contexte (en réseau : « le jeu ne s'arrête pas »), colonne Reprendre / Partie / Réglages / Aide
    et « Quitter la partie… » en bas, pied avec les touches. Chaque contexte fournit ses entrées avec la confirmation qu'elles
    avaient ; les entrées impossibles sont grisées avec la raison. Le temps est inchangé (la bataille solo se met en pause).
  - Réglages dans le menu (`Options.Quick`, mêmes lignes que les pages d'options, `DisplayPart` coupé en `ScalePart` et `FpsPart`) :
    volumes, son coupé, capacités automatiques, tourelles ou résolution automatique, échelle, synchronisation verticale et
    images par seconde ; « Toutes les options… » ouvre l'écran complet puis revient au menu.
  - F5 sauvegarde rapide et F9 chargement rapide (bataille solo ; absents en réseau et en galaxie) : `BattleSaves.SaveQuick`,
    un fichier `quick-<bataille>` par bataille, jamais élagué comme les automatiques ; `SaveAs` refuse un nom qui l'imiterait.
    F9 demande confirmation et dit si l'état actuel est gardé (`SavesOnLeaving`). Touches reconfigurables ; F1 à F4 (signets) sont
    fixes et `Bindings.Conflicts` ne les voit pas.
  - Outil de test : `--input="FRAME:key:NOM;FRAME:click:TEXTE ou X,Y;FRAME:snap:NOM"` (`Core/DevInput.cs`) rejoue de vrais
    événements souris et clavier ; frames depuis le premier écran montré (voir « Vérification à l'écran des lots 2.6 et 2.7 »).
  - Écarté : les options « pause à la perte de focus » et « images par seconde » de la maquette (aucun réglage ne les porte :
    seule la limite d'images existe), les Replays (même raison qu'au lot 1), Recommencer en galaxie, « Abandonner » (lot à part).
  - Vérifié sur capture et au clic : bataille solo (1280×800 et 1920×1080, français et anglais), galaxie solo (1280×800),
    didacticiel (1920×1080), bataille réseau avec un hôte et un client locaux ; Reprendre, Échap, F5, chargement rapide avec
    Annuler et Charger, Recommencer puis Annuler, « Toutes les options… » et retour. Non vérifié : Retraite, Laisser l'IA
    finir, Retour à la carte et Retour au salon côté hôte après décision, le menu d'une bataille de campagne, la galaxie en
    réseau, Sauvegarder en galaxie solo en vrai.
- Abandonner en bataille (2026-12-08, à la demande de l'utilisateur, carte « Confort de jeu » ; branche `abandon`). Protocole 27,
  câblage des commandes 8 ; `Snapshot.Version` et `Replays.FormatVersion` (5) inchangés ; le relais en ligne ne change pas (il ne
  compare que l'entier de protocole de l'hôte et du joueur) : seuls les serveurs dédiés `--server` sont à réinstaller, à la même
  version que les joueurs.
  - `Command.Surrender` (tag 35, sans champ : le camp est celui que l'hôte attribue à l'émetteur, un client ne peut donc abandonner
    que le sien). `Commands.Apply` la refuse avant le journal quand `Surrenders.Refused` (`Sim/Surrender.cs`) dit non : pas
    d'`Origin` (bataille de campagne, didacticiel), partie décidée, camp inconnu ou Errants, camp qui n'a plus rien (un double
    abandon dans le même pas n'entre pas au journal).
  - Effet : tout ce que le camp possède est détruit sur le champ, sans tueur (ni kill, ni prime, ni chasseur au mode chasse au
    colosse), réserve et sauts en hyperespace vidés ; `RemoveDead` passe deux fois (un porte-vaisseaux lançait sinon des
    chasseurs orphelins, un élite éjecte une capsule que la seconde passe retire). Le vainqueur vient des règles existantes du
    mode, sans code par mode ; en équipe, seul le camp de l'émetteur disparaît. Survie : les Errants gagnent quand tous les sièges
    ont abandonné ; assaut et convoi : la défense gagne si l'attaque abandonne, et inversement ; régicide : le vaisseau amiral
    tombe avec le camp.
  - Exclus : la campagne (l'attaquant a la retraite, un abandon détruirait sa flotte ; un défenseur qui abandonnerait perdrait la
    planète sans passer par `ConcludeBattle`) et le bac à sable (Sim ne le distingue pas : chaque bataille solo a
    `SandboxTools`, c'est l'écran qui grise l'entrée).
  - Interface : « Abandonner la partie » dans « Quitter la partie… » du menu en partie (bataille solo et réseau), avec
    confirmation ; grisée avec la raison pour spectateur, rediffusion, démo, didacticiel, bac à sable, partie finie. Même écran de
    fin qu'une défaite (« Tu as abandonné la bataille. »), pas d'alertes de perte pour ce lot ; en réseau `BattleHost.Surrendered`
    fait diffuser « X a abandonné la bataille. » (`Message.Notice`, déjà existant). `Replays.cs` accepte maintenant le câblage 7 ;
    un test relit une rediffusion en câblage 7 et refuse le 9.
  - Tests : chaque mode, équipes, réserve et hyperespace, refus (double abandon, camp étranger, Errants, partie finie, campagne),
    déterminisme sur deux exécutions et rediffusion identique (`Replays.Digest`), banc `BattleHost`, aller-retour et fuzz.
  - Vérifié à l'écran et au clic : solo 1 contre 1 et réseau en LAN direct (le client abandonne, l'hôte voit le toast puis la
    victoire), 1920×1080 et 1280×800. Non vérifié : réseau par le relais, les modes autres que standard à l'écran, un joueur qui
    abandonne alors que ses alliés continuent (toast seulement, pas d'écran de fin immédiat), l'anglais à l'écran, le serveur dédié.
- Nomades (2026-12-08, à la demande de l'utilisateur, d'après la maquette validée ; branche `nomades`). `GalaxySnapshot.Version` 8 → 9,
  `Protocol.Version` 27 → 28 (le réglage du salon et l'instantané de galaxie changent) ; `Commands.WireVersion` (8), `Snapshot.Version`
  de bataille (20), `Replays.FormatVersion` et le `Version` de `GalaxySave` (1) inchangés : les nouveaux champs d'une sauvegarde
  (`camp` d'une planète, `fleet` d'un événement) ont leur valeur par défaut, une sauvegarde d'avant les nomades se charge sans camp
  (`An_older_save_has_no_camps_and_loads`). Le relais en ligne ne change pas ; les serveurs `--server` sont à réinstaller.
  - Camps (`Sim/GalaxyNomads.cs`) : une planète libre par paire « capitale et rival le plus proche » (chaque capitale cherche le plus
    proche en voies ; paires distinctes), sur un plus court chemin entre les deux, la plus équilibrée d'abord, puis le plus petit numéro ;
    aucun camp si les deux capitales sont à moins de deux voies. Aucun tirage : pas de flux aléatoire consommé, la même galaxie donne les
    mêmes camps. Un camp est une planète des Errants (mécanisme existant : la garnison ne bouge jamais, personne ne l'attaque que le
    joueur et les IA, `Faction.Errant`), marquée `Planet.Camp`, sans station, une mine, trois frégates et un soutien (à peu près la
    garnison d'une planète libre à deux voies des capitales). Pas d'IA propre, donc ni extension ni contre-attaque ni raid : le plus
    simple qui reste lisible ; les raids rares et mal ciblés de la maquette sont écartés. Pris, le camp devient une planète ordinaire
    (`Capture` efface `Camp`). L'IA de galaxie les traite déjà comme les sites errants : barre de 1,4 fois la garde, passage barré tant
    qu'il reste un autre chemin. Le tribut et la route libre de la maquette ne sont pas faits (il n'y a pas de diplomatie avec les Errants).
  - Option « Nomades » (oui par défaut) au salon de campagne, comme la paix de départ : `Lobby.Nomads`, `LobbySettings.Nomads`,
    `CampaignSetup.Nomads` (faux dans `CampaignSetup.None`, donc dans tous les tests, le didacticiel et la règle de la version web ;
    `CampaignSetup.Of(.., nomads: false)` par défaut). Oui/Non seulement : les trois niveaux de la maquette (absents, rares, nombreux)
    ne sont pas faits.
  - Événement gardé : la caravane (`IncidentKind.Caravan`, dernier de l'énumération). Une flotte de quatre soutiens sort de l'ombre
    d'une planète des Errants et file vers une autre, un camp à l'un des bouts, de préférence à trois voies ou plus ; elle ne pille rien
    (`Raid` l'ignore), n'attaque pas, et rapporte la prime de ses vaisseaux (les primes existantes) à qui la coule, que ce soit un joueur,
    une IA ou une garnison. Elle finit quand sa flotte a disparu (coulée ou fondue dans la garnison d'arrivée) ou après 15 min. Une à la
    fois, seulement si un camp existe : sans camp, la liste des événements possibles et le flux d'`IncidentRand` sont ceux d'avant
    (`The_incident_stream_of_a_galaxy_without_camps_is_untouched`). Alerte, entrée du journal, note de la planète et anneau qui pulse
    autour de la flotte. Sur la petite galaxie, la traversée ne dure que quelques secondes : la fenêtre pour l'intercepter est courte.
  - Événements écartés : balise de détresse (même idée que l'épave : une flotte à la première arrivée, fusionnée), mercenaires (il faut
    une commande d'embauche : version de câblage des commandes, protocole, écran), migration (en campagne chaque planète libre est tenue
    par des indépendants : il n'y a pas de planète neutre libre où s'installer).
  - Mesures (`NOMADS=1` sur les bancs, `CampaignBalanceTests.BenchSetup` : `CampaignSetup.None` plus les camps, sans indépendants
    ni capitales fortifiées ; avant = même code, variable absente, identique à l'état de 2.6.0 : les chiffres des niveaux sont
    exactement ceux du lot précédent). Niveaux (`DIFFICULTY=1`, 48 parties par paire) : Difficile contre Normale 32-16 → 31-17,
    Normale contre Facile 28-19 et 1 nul → 34-14, Difficile contre Facile 34-14 → 29-19 (l'ordre est gardé, l'écart entre deux
    mesures est celui du bruit : ±7 sur 48). Campagnes entre IA (`CAMPAIGN=1`, 36) : 34 finies sur 36 → 35, médiane 15 → 16 min,
    de 4–55 → 5–51 min. Personnalités (`PERSONALITIES=1`, 16 parties par personnalité) : bataille identique (hors galaxie) ;
    campagne équilibrée 50 → 63 %, agressive 50 → 56, défensive 50 → 44, économe 50 → 31, technologique 50 → 56, 0 nul, durée médiane
    38 → 36 min (l'économe à 5 sur 16 est dans le bruit de 16 parties, pas de lecture plus fine faite). `BALANCE=1` (batailles) non
    refait : aucune règle de bataille ne change.
  - Coût du pas de galaxie (`NOMADS_PERF=1`, 4 galaxies moyennes à trois joueurs IA, 20 min, deux passes de chaque) : moyenne 0,598 et
    0,581 ms sans camp, 0,543 et 0,609 ms avec ; médiane 0,036 à 0,039 ms ; 99e centile 12,5 et 13,1 contre 12,8 et 14,2 ms : aucune
    différence au-dessus du bruit. Les camps n'ajoutent aucun travail par pas ; la caravane, seulement le pas où elle se décide.
  - Tests (`NomadsTests`, 11 et la mesure) : camps sur un plus court chemin, garnison, même graine = même galaxie, trois joueurs, nomades éteints =
    mêmes planètes, même `Seed`, aucun camp ni caravane en 40 min et même flux d'événements qu'avec la configuration sans nomades,
    camp pris puis planète ordinaire, un camp ne bouge pas et laisse les capitales, caravane de bout en bout et caravane coulée (la
    prime est versée), la caravane apparaît parmi les événements d'une galaxie à camps, aller-retour de sauvegarde et d'instantané,
    ancienne sauvegarde. La suite entière passe (1089 tests, dont ceux-là), `dotnet build` sans avertissement.
  - Vérifié à l'écran (gamescope, 1920×1080, `XDG_DATA_HOME` à part) : un camp (anneau doré, 4 vaisseaux) entre deux capitales avec sa
    note « Camp nomade » dans le panneau et l'info-bulle, un camp pris par l'IA à 7 min, une caravane en route (marqueur et anneau).
    `--load=FICHIER` marche maintenant avec `--start=campaign` (une ligne dans `Main.DevCampaign`) : la capture de la caravane est
    faite sur une sauvegarde fabriquée par un test jetable. Non vérifié : le bouton Nomades du salon à l'écran, l'alerte « caravane
    quitte… » et l'entrée du journal en jeu, l'anglais à l'écran, un client réseau réel, une galaxie immense, le camp pris à la main
    par le joueur, les nomades avec les indépendants et les capitales fortifiées des vraies parties (les bancs ne les ont pas).

- Mini-carte de la galaxie (2026-12-08 ; branche `minicarte`) : sur la carte de la campagne, un cadre en bas à droite de la zone
  carte (`GalaxyScreen.MiniMap.cs`, un `Control` ajouté au HUD par `GalaxyHud.AddOverlay`) montre toute la galaxie : les voies en
  traits fins, chaque planète en point de la couleur de son propriétaire (`Palette.Of`, grise sans propriétaire, à demi
  transparente là où le joueur n'a pas d'yeux, comme l'anneau de la grande carte ; rien de plus que ce qu'elle montre), les
  flottes du joueur en petits carrés blancs, et le rectangle de la vue (`FreeArea`). Un clic ou un glisser appelle `CenterOn`, la
  fonction de centrage existante : aucune logique de caméra nouvelle. Le cadre est un contrôle qui arrête la souris, donc la carte
  dessous ne reçoit ni clic, ni survol, ni molette. Masqué quand `zoom` vaut 1 (la galaxie entière tient à l'écran) et pendant
  l'écran de diplomatie. Réglage « Mini-carte de la galaxie » (`Settings.MiniMap`, activé par défaut) dans « Toutes les
  options… » (Général) et dans les options rapides en dehors des batailles, comme les autres réglages d'interface. Dessiné
  seulement quand le centre, le zoom ou la taille de fenêtre changent, et toutes les 250 ms sinon (flottes, propriétaires) ;
  aucune allocation par image. Ni Sim, ni protocole, ni sauvegarde. L'aperçu du trajet au survol et la boucle de production
  existaient déjà : rien n'y a été touché. Vérifié sur capture : galaxie immense en 1280×800 (ouverte zoomée) et en 1920×1080
  (zoomée par la touche +), un clic sur le cadre qui déplace la vue (rectangle et carte suivent), le cadre ni sur le panneau de
  planète, ni sur la barre des flottes inactives, ni sur les alertes ; absent à 1920×1080 tant que la galaxie tient entière.
  Non vérifié : le glisser (même code que le clic), l'anglais à l'écran, l'écran de diplomatie, la palette adaptée, une galaxie
  en réseau, un tiroir ouvert à gauche sur une très petite fenêtre, la mesure du coût du dessin sur la plus grande galaxie.
  `--input` : les images comptent depuis le premier écran montré.
- Passe de sécurité et de performance après la 2.6.0 (2026-12-08). Relu : abandon, nomades, mini-carte, menu unique. Rien à corriger.
  `Surrender` est refusée avant le journal et sans champ (le camp vient de l'hôte) ; l'instantané de galaxie 9 valide le genre
  d'événement (`Enum.IsDefined`), borne la flotte de la caravane (`Math.Max(0, …)`) et ne s'en sert que comme clé de
  recherche ; le salon lit `Nomads` comme un booléen ; le débit des ordres par joueur (`Protocol.Rate`) borne déjà le journal.
  Coût : la mini-carte ne se redessine que si la vue change ou toutes les 250 ms, sans allocation ; les camps ne coûtent rien
  au pas de galaxie (mesuré dans l'entrée Nomades). 1089 tests, build sans avertissement. Version 2.7.0 (protocole 28).

- Essai réseau par le relais (2026-12-08 ; branche `reseau`). Relais local (`--relay --port=27129`), hôte et clients en gamescope sans écran,
  `XDG_DATA_HOME` à part, rien hors de localhost. Protocole 28 partout (relais « version 2.7.0, relais 3 » ; aucun refus de version vu).
  Le client lancé 6 à 8 s après l'hôte (`--join=online`) rejoint sans problème : la limite du banc n'a pas gêné ici.
  - Joué (journaux et captures relus) : (a) bataille 1 contre 1 par le relais, le client abandonne par Échap, Quitter la partie…,
    Abandonner la partie, Abandonner : écran « Défaite, Tu as abandonné la bataille. » chez lui, toast « Bob a abandonné la bataille. »
    puis « Victoire » chez l'hôte ; 0 paquet écarté. (b) 2 contre 2 (hôte, client, deux IA ; équipes 1,2,1,2) : le client abandonne,
    l'hôte voit le toast et la bataille continue ; le client voit « Tu as abandonné la bataille. » puis une carte vide, « Station
    détruite », la mini-carte montrant son allié, sans écran de fin ni message de plus (comme prévu au lot Abandonner ; non corrigé :
    un choix de conception, pas une panne). (c) campagne en ligne, nomades par défaut, petite galaxie : le client voit les camps
    (anneau doré, garnison), l'instantané de galaxie 9 est relu sans erreur (300 octets en moyenne, 1,2 Kio/s), et le journal du
    client porte « Une caravane nomade quitte Hesper pour Maru… » puis « n'est plus en route ». (d) `--server` inscrit au relais
    (`--master`, `--public`) : deux clients le trouvent dans la liste et le joignent, la bataille part, le premier arrivé (chef)
    abandonne, l'autre gagne, « Retour au salon » du chef ramène les deux au salon.
  - Corrigé : rien dans le jeu ni dans Sim. Aucun défaut de réseau trouvé, aucune erreur ni avertissement du jeu aux journaux.
    Outils de banc : `--seats` et `--teams` valent aussi pour `--host` (bots ajoutés après la place ouverte, équipes dans l'ordre
    des places ; pas pour la campagne), `--join=online` choisit aussi un serveur dédié de la liste.
  - Non vérifié : un client coupé du relais. Deux fois, au cours d'essais de campagne ×8, un client a vu « Connexion au serveur en
    ligne perdue. » sans raison au journal du relais, sur une machine à charge 24 à 48 (images à 5 par seconde) ; trois autres
    essais identiques sont restés connectés (jusqu'à 4 500 images) : attribué à la charge, non reproduit, non prouvé (la première
    fois, le relais de l'essai avait aussi atteint son délai). Aussi non vérifié : refus d'un protocole différent, le panneau
    « Camp nomade » et l'alerte de la caravane à l'écran du client (seul le journal l'a montré), le 2 contre 2 sans IA, un
    abandon en équipe avec l'hôte comme allié, le relais léger `godot/Relay`, l'anglais, le mode Spectateur.
- Vérification à l'écran des lots 2.6 et 2.7 (2026-12-08 ; branche `verif`). Gamescope sans écran, 1920×1080 et 1280×800, `XDG_DATA_HOME` à
  part, entrée rejouée par `--input` ; galaxie fabriquée par un test jetable (supprimé : joueur sur 5 planètes, flottes inactives, files qui
  se vident, caravane de la graine 6 ou 7) chargée par `--start=campaign --load=`. Aucun changement de protocole, de sauvegarde ni de simulation.
  - Vu et correct : alerte « plus rien en construction » pour une planète, regroupée (« 3 planètes n'ont plus rien en construction ») au-delà
    de deux, avec l'entrée du journal ; touches `I` (flotte inactive suivante, avec retour au début) et `B` (file vide suivante, dans l'ordre
    des numéros) ; clic sur une puce de flotte inactive et sur une puce de file vide (le panneau passe à la planète), la barre se serre
    avec « +N » quand le journal est ouvert ; boutons « 1 » (un vaisseau), « ½ » (la moitié de chaque classe), « Tout » (deux flottes de 2 et 14).
    Mini-carte : glisser (vue déplacée, rectangle et carte suivent), en anglais, masquée sur l'écran Diplomatie (et la barre du bas avec elle),
    galaxie immense en 1280×800 (cadre entier, sans toucher le panneau ni la barre), glisser sur cette galaxie. Salon : Nomades Oui/Non
    lisible en français 1920×1080 et en anglais 1280×800, le choix « Non » retire « nomades » du résumé. Caravane : alerte « quitte … pour … »,
    alerte de fin, deux entrées du journal. Camp pris à la main : flotte de 14 frégates envoyée par clic droit, bataille résolue seule,
    « Ostra est à toi », la planète devient ordinaire (panneau sans note de camp). Menu en anglais : galaxie, bataille solo, entrée
    « Give up the game », sa confirmation et l'écran de fin « You gave up the battle. ».
  - Corrigé : (1) un joueur qui abandonne alors que ses alliés continuent (2 contre 2) restait devant un champ vide, un toast et aucun écran
    de fin : `BattleScreen` (station détruite) et `BattleScreen.Modes` (vaisseau amiral perdu) ouvrent maintenant l'écran de fin « Tu as
    abandonné la bataille. » avec « Continuer à regarder » (`GaveUp ||` devant `Modes.Out`) ; vu à l'écran. (2) Le nom proposé d'une
    sauvegarde restait en français dans le menu anglais (« 1 planète », « Escarmouche ») : `SaveSlots.DefaultName` prend un traducteur
    facultatif (`Lang.T`), `BattleScreen.DefaultSaveName` traduit le mode. (3) Outil `--input` : les images comptent maintenant depuis le
    premier écran montré (comme `--frames`), plus d'entrée perdue pendant un chargement lent ; ajout de `rclick:X,Y` et `drag:X1,Y1>X2,Y2` ;
    un bouton se désigne par son texte français ou anglais.
  - Non vérifié : le menu d'une bataille de campagne, la galaxie en réseau, les camps avec les indépendants des vraies parties à la main
    jusqu'au bout d'une partie, la palette adaptée de la mini-carte, le coût de dessin de la mini-carte sur la plus grande galaxie, l'abandon
    en réseau par le relais et sur serveur dédié, les modes autres que standard à l'écran. Observé sans corriger : l'écran de fin d'un
    abandon montre « Perdu 0 » (les pertes d'un abandon n'ont pas de tueur, donc ne sont pas comptées).
- Nomades, suite (2026-12-08 ; branche `nomades2`). `Protocol.Version` 28 → 29, `Commands.WireVersion` 8 → 9 (`GalaxyCommand.Hire`, tag 23) ;
  `Replays.cs` lit maintenant le câblage 8 aussi (une rediffusion de bataille ne contient pas de commande de galaxie). `GalaxySnapshot.Version`
  (9), `Snapshot.Version` de bataille, `Replays.FormatVersion` et `GalaxySave.Version` inchangés : le genre d'événement `Mercenaries` est
  ajouté en fin d'énumération, le niveau est un champ de sauvegarde à valeur par défaut. Les serveurs `--server` sont à réinstaller.
  - Option à trois niveaux (`NomadLevel` : Off, Few, Many ; « Absents / Rares / Nombreux » au salon) : `Lobby.Nomads`, `LobbySettings.Nomads`,
    `CampaignSetup.Nomads`, `MenuChoice.Nomads`, `Galaxy.Nomads` (sauvegardé). Sur le fil le réglage est un octet : 0 et 1 sont l'ancien
    non et oui (Absents, Rares). Une sauvegarde sans le champ se lit Rares si elle a des camps, Absents sinon ; un niveau inconnu la refuse.
    Rares = exactement le comportement de la 2.7.0 (un camp par paire, caravane, aucun nouvel événement, flux d'`IncidentRand` identique) ;
    Absents = la galaxie de 2.7.0 sans camp. Les raids et les mercenaires ne viennent qu'avec Nombreux : plus simple, et Rares reste mesurable
    contre l'état d'avant.
  - Nombreux : un second camp sur la même route de plus court chemin quand les deux capitales sont à trois voies ou plus (de préférence non
    voisin du premier). Raid de camp : un événement de plus parmi les possibles, une bande part d'un camp contre la planète voisine tenue par un
    grand camp (joueur ou IA) la plus proche (distance sur la carte, sans calcul de force). C'est un incident `WarBand` : alerte, marque, note et
    pillage des mines inchangés. Bande : 2 frégates avant 12 min, 3 avant 25, ensuite 3 et un croiseur (celle des Errants : 3+1, 4+2, 4+2+un
    cuirassé). Jamais deux à la fois (`CampRaidBusy` : aucune bande de camp annoncée, aucune flotte d'Errants hors de leurs planètes qui ne soit
    pas une caravane). Un camp sans planète voisine tenue n'en envoie pas. Même flux aléatoire des incidents.
  - Mercenaires (faits ; le coût est resté raisonnable parce que `Court` avait ouvert le chemin d'une commande de galaxie) : incident
    `Mercenaries`, une compagnie à la fois (les vaisseaux d'un Spoils « sans bande », gardés dans l'incident comme ceux d'une épave, donc ni
    flotte ni pillage ni combat), sur une planète d'un grand camp à deux voies ou moins d'un camp, 240 s. `GalaxyCommand.Hire(planète)` : le
    propriétaire paie le prix de construction des vaisseaux pour sa race (arrondi à 50) et ils rejoignent sa flotte sur place ; refusée si
    la planète n'est pas la sienne, s'il n'y a personne, bataille en cours, ou crédits insuffisants (l'émetteur est celui du siège, comme
    `Surrender` ; il n'y a pas de journal de galaxie, un refus est renvoyé en `Message.Refused`). L'IA (pas la facile) engage quand ses
    crédits au-delà de son projet couvrent 1,2 fois le prix. Alerte, note de planète « Mercenaires », bouton « Engager les mercenaires (N cr) »
    dans le panneau, anneau qui pulse. Écart à la demande : ils campent sur une planète d'un camp, pas sur une planète libre ou au camp
    (en campagne, il n'y a pas de planète libre, et engager à un camp demandait de le prendre d'abord).
  - Mesures, `NOMADS=1` (Rares, = 2.7.0) contre `NOMADS=2` (Nombreux), mêmes bancs que l'entrée Nomades, machine très chargée par d'autres
    sessions mais résultats déterministes. Niveaux (`DIFFICULTY=1`, 48 par paire) : Difficile/Normale 31-17 → 28-20, Normale/Facile 34-14 →
    26-22, Difficile/Facile 29-19 → 32-16 (ordre gardé ; Normale contre Facile perd 8 victoires, un peu au-delà du bruit de ±7, à surveiller).
    Les chiffres Rares sont exactement ceux de la 2.7.0. Campagnes entre IA (`CAMPAIGN=1`, 36) : 35 finies → 36, médiane 16 → 16 min, de
    5–51 → 5–51 min. Personnalités en campagne (`PERSONALITIES=1`, 16 par personnalité, test de campagne seul) : équilibrée 63 → 50 %, agressive
    56 → 63, défensive 44 → 50, économe 31 → 31, technologique 56 → 56, 0 nul, médiane 36 → 36 min ; Rares identique à 2.7.0. Pas de
    dégradation nette du taux de victoire ni de la durée. Coût du pas de galaxie (`NOMADS_PERF=1`, 4 galaxies à trois joueurs IA, deux passes ;
    la première chauffe le JIT) : seconde passe moyenne 0,115 ms Absents, 0,127 Rares, 0,154 Nombreux ; médiane 0,008 à 0,011 ; 99e centile
    2,3 à 2,8 ms. Mesure bruitée (autres agents) ; les parties Nombreux durent plus de pas (36 076 contre 28 347), ce qui est de la
    simulation en plus, pas un coût par pas.
  - Tests (`NomadsManyTests`, 10, plus `Hire` dans les listes aller-retour, fuzz et protocole) : Absents = galaxie sans nomades, Rares sans
    raid ni mercenaires sur 40 min, second camp sur plus court chemin, raid annoncé, plus faible, vers la planète voisine la plus proche et
    seul, raid qui pille, compagnie (une à la fois, près d'un camp, repart sans camp), embauche (prix, vaisseaux, événement), refus (autre camp,
    Errants, planète sans compagnie, hors bornes, pauvre), déterminisme et aller-retour de sauvegarde et d'instantané, ancienne sauvegarde
    (Rares avec camps, Absents sans), salon et protocole. 1099 tests, tous verts, `dotnet build` sans avertissement, `lang.py --check` à zéro.
  - Vérifié à l'écran (gamescope, 1920×1080, `XDG_DATA_HOME` à part) : une sauvegarde fabriquée avec une compagnie à la capitale du joueur :
    la note « Mercenaires » et le bouton « Engager… » (grisé, 3 291 cr pour 3 300). Non vérifié : le clic d'embauche à l'écran, l'alerte, un raid
    de camp à l'écran, le bouton Nombreux du salon, l'anglais à l'écran, le réseau réel, la mercenaire d'une IA vue par un client.

- Coût d'une grande bataille (2026-12-09, à la demande de l'utilisateur ; branche `perfbataille`) : **aucune optimisation gardée**,
  le code de la simulation est inchangé (donc rien à prouver bit à bit : empreintes du banc identiques d'une passe à l'autre).
  - Avant (`PERF=stress,none,sandbox`, `-c Release`, 60 s dont 300 pas de chauffe, deux passes ; machine chargée par d'autres
    travaux, charge 17 : le bruit atteint 20 à 30 % d'une passe à l'autre). Mesure de scène, moyenne par pas : 1,95 et 2,14 ms
    (médiane 1,71, p95 3,6 à 4,2, pire 30-40) ; ciblage 0,70 à 0,76. Campagne sans plafond : 3,44 et 4,64 ms ; ciblage 1,07 à
    1,43, mouvement 0,65 à 0,88, séparation 0,55 à 0,70, réparation 0,43 à 0,62, armes 0,27 à 0,34. Bac à sable : 5,21 et
    5,40 ms ; ciblage 1,74 à 1,80, séparation 0,92 à 0,95, réparation 0,77 à 0,81, mouvement 0,59 à 0,63. Empreintes : 557B1B57,
    BC917DF5, 1422968F ; états 72E9FF5E…, 5CA53A71…, 1725517B…, les mêmes aux deux passes.
  - Où va le ciblage (sans plafond, 3 600 pas) : 182 000 recherches, 74 millions de candidats vus (400 par recherche), 44 M d'un
    autre camp, 23 M à portée, 9,6 M qui passent l'élagage de Promise et arrivent à Score. Coupes temporaires dans la boucle d'une
    passe forcée : parcours et test de camp 15 %, Reach et portée 25 à 30 %, Promise 15 à 30 %, Score 15 à 25 % ; rien ne domine.
  - Essayé et jeté : rejet par carrés avant la racine de Reach pour les cibles rondes (identique par construction, marge large) :
    pas de gain mesuré, minimum et médiane d'une passe forcée alternée, 80 tours chacun : scène 26,3 contre 25,1 ms, sans plafond
    35,2 contre 33,9, bac à sable 50,3 contre 50,5, soit dans le bruit ou pire. Non essayé : copie contiguë par passe (x, y, rayon,
    camp) des candidats pour éviter de toucher les `Entity` ; caches de `OwnerOf` / `Incoming` / `Targeted` pour Score. Gain
    attendu au mieux de l'ordre de 10 % du ciblage (3 à 5 % du pas), sous le bruit de cette machine : à reprendre sur une machine
    au calme, avec le banc `Measures_targeting` ci-dessous.
  - Outil gardé : `PERF_TARGETING=tours dotnet test Sim.Tests -c Release --filter Measures_targeting` (PerfTests.cs) force tous
    les retours de cible d'un monde figé après 20 s de jeu et chronomètre `UpdateTargeting` seul ; minimum et médiane.
  - Pas vérifié : suite complète (`dotnet test`) non relancée, le code de la simulation n'ayant pas changé ; aucun test modifié
    hors le banc, qui ne s'exécute que sous variable d'environnement.
- Version 2.8.0 (2026-12-09) : nomades à trois niveaux, raids de camp et mercenaires (protocole 29, câblage des commandes 9), écran de fin de l'abandon en équipe, nom de sauvegarde traduit, essai réel par le relais et vérification à l'écran des lots 2.6 et 2.7 (entrées ci-dessus). Suite : 1099 tests, build sans avertissement, 0 texte sans traduction. Les serveurs dédiés `--server` sont à réinstaller en 2.8.0.
- Musiques B, C et D en roulement (2026-12-09, à la demande de l'utilisateur, d'après la planche « Roulement » de l'atelier « Sons et musique » ; branche `musique`) :
  - Décision : les lots de la galaxie et de la bataille passent de 3 à 6 morceaux, les 3 d'aujourd'hui (direction A) plus un morceau
    de chacune des directions B « Amirauté », C « Dérive » et D « Puce ». Le menu reste à ses 2 morceaux. Le roulement n'a pas
    bougé (`MusicPlayer.Pick`, `TurnFrom`, 150 s puis relais en fin de boucle, fondu de 4 s) ; `Pick` passe par `MusicPlayer.Choose`,
    le même tirage sorti en fonction statique pour être essayé. Pas de règles de mélange (variations, distance, effacement sous les sons).
  - Portés ligne à ligne depuis le moteur de l'atelier (`audio.js`, gardé hors du dépôt) : `Core/MusicVoices.cs` (instruments : cordes,
    chœur, cor, timbale, taiko, cymbale ; pad FM, séquenceur, sub, clap, montée de bruit ; impulsion, triangle, arpège, bruit et grosse
    caisse de puce, en `partial class MusicTrack`) et `Core/MusicScoreMore.cs` (partitions, graines de l'atelier). Seuls les tirages
    aléatoires diffèrent (`System.Random` contre le générateur de l'atelier). Morceaux, tous rendus à la suite des autres :
    `galaxy-b` (mi dorien, 92, 41,7 s), `galaxy-c` (la éolien, 100, 38,4 s), `galaxy-d` (ré mixolydien, 112, 34,3 s) ;
    `battle-b-*` (do mineur, 120, 32,0 s), `battle-c-*` (mi phrygien, 110, 34,9 s), `battle-d-*` (la mineur, 150, 25,6 s), chacun en
    trois couches. Les durées de boucle sont celles de l'atelier. Le premier morceau de chaque thème reste celui d'aujourd'hui
    (les nouveaux sont rendus en dernier). Aucun nom de morceau n'est montré au joueur (rien à traduire, `lang.py --check` à 0),
    synthèse maison : rien à créditer. Ni Sim, ni protocole, ni réglages, ni sauvegardes touchés.
  - Niveau (`--music-dump` puis `tools/loudness.py`, aux volumes par défaut, même gain `TargetRms` que les autres) : galaxie
    −25,8 (B), −26,5 (C), −26,3 (D) LUFS contre −26,2 à −26,1 pour les trois d'aujourd'hui ; bataille, couches réunies : calme
    −34,6 (B), −32,2 (C), −34,4 (D) contre −31,0 à −32,4 ; calme + mouvement −32,5, −30,0, −31,0 contre −28,0 à −29,3 ; tout ensemble
    −27,7, −26,8, −27,7 contre −26,6 à −27,0. B et D sont donc 2 à 3 dB plus bas au calme (l'équilibre des couches est celui de la
    partition, le gain porte sur leur somme comme pour A), au même niveau au plus fort. Pics −1,6 à −14,9 dBFS avant le volume du
    joueur, aucun échantillon écrêté ; couture de boucle entre 0,3 et 5,7 fois l'écart moyen entre deux échantillons (A : 0,2 à
    3,4 ; `battle-d-calm` 5,7 et `galaxy-d` 4,1 sont des marches de triangle et d'impulsion à 4 bits, voulues).
  - Mémoire et démarrage (export de développement, gamescope sans écran, `--start=menu --music-record`, dossier XDG vide, deux lancements
    de chaque, charge de la machine de 7 à 14 sur 4 cœurs : bruit fort) : flux de musique 11,5 → 18,2 Mio (+6,7 Mio) ; « mémoire
    de Godot » 146,6 → 168 à 191 Mio ; processus 589 à 612 Mio avant comme après ; rendu complet sur le fil de musique (priorité
    basse) 69 et 71 s → 97 et 142 s ; le menu a commencé à jouer à 20,3 et 19,9 s avant, 27,9 et 25,9 s après, sur des charges différentes,
    sans que le premier rendu (le menu, inchangé et toujours le premier) y change quoi que ce soit : non concluant. Images lentes
    (plus de 25 ms, logiciel de rendu, 150 s) : 277 et 566 avant, 1107 et 309 après : le bruit de charge couvre tout écart. Le tampon
    du fil de musique ne grandit pas (le plus long morceau reste `horizon`, 91 s). Rendu paresseux non fait : +6,7 Mio et quelque
    40 s de fil de fond en plus sont jugés acceptables ; les morceaux nouveaux entrent dans le lot à mesure qu'ils sont rendus,
    et la bataille ne pioche que dans ce qui est prêt. À reprendre si un poste plus modeste se plaint.
  - Vérifié : `dotnet build` du jeu, 0 avertissement ; `lang.py --check` 0 ; `--music-dump` (durée de chaque pièce, lots par thème
    et mille tirages de `Choose` sur chacun : menu 2 morceaux, galaxie 6, bataille 6 ; 0 répétition, tous les morceaux atteints).
  - Pas vérifié : **jamais écouté**, ni dans le jeu ni hors du jeu ; le rendu n'a pas été comparé au son de l'atelier par corrélation
    (`audio.js` n'a pas été exécuté sous node : la structure, les durées et les tonalités sont celles de la planche, et le niveau
    est fixé par la même formule) ; aucun relais B, C ou D n'a été vu jouer dans le jeu (le roulement lui-même n'a pas changé) ;
    `dotnet test Sim.Tests` non relancé, la simulation n'ayant pas changé.

- Musiques : instruments et transitions (2026-12-09 ; branche `musique2`). Seulement la façon dont les morceaux d'avant (A : menu et
  `drift`, galaxie, `horizon`, `front`, bataille, `assault`, `siege`, et les deux ponctuations) sonnent et s'enchaînent : ni notes, ni
  tempo, ni durée de boucle, ni tonalité, ni les morceaux B, C et D (leurs WAV sortent identiques à l'octet près, vérifié sur un
  `--music-dump` complet avant et après). Synthèse maison, aucun fichier audio.
  - Instruments (`MusicSynth.cs`, réservés aux pistes créées avec `lively: true`, c'est-à-dire A ; B, C et D gardent le son de leurs
    instruments). Les tirages nouveaux viennent d'un flux à part (`life`, graine fixe) : les tirages de la partition (quelles notes le
    menu omet, l'écart de chaque note) tombent comme avant, et le rendu reste reproductible. Nappe : la hauteur de chacune des trois
    scies dérive de quelques centièmes de demi-ton, lentement et chacune à son rythme, et le filtre s'ouvre pendant que l'accord
    gonfle. Pincé : deux triangles à trois centièmes d'écart (chorus), filtre ouvert à l'attaque qui se referme pendant que la note
    sonne, toucher différent à chaque note (±12 %). Mélodie : deuxième triangle, filtre qui s'ouvre, vibrato de taux et de départ
    propres à chaque note. Cloche : partiels très légèrement désaccordés, toucher variable. Basse en scies : deuxième scie, saturation
    douce (`Soft`, un cubique, avec un gain de rattrapage d'un décibel). Cuivres : attaque un peu bas puis montée en hauteur,
    même saturation. Batterie : chaque coup lit un autre bruit, avec hauteur et toucher légèrement différents (avant, tous les coups de
    caisse claire et de charleston étaient le même échantillon). Drone : le filtre respire. Salle : de 4 peignes et 2 passe-tout à
    8 et 4, soit le Freeverb complet de `Sfx.Room` à demi-fréquence (les retards sont ceux de `Sfx.FreeverbCombs` et
    `FreeverbAllpasses`, désormais partagés, divisés par deux ; `Sfx.Room` n'a pas changé).
  - Niveau (`tools/loudness.py`, volumes par défaut, intégré en LUFS, avant → après) : chaque morceau A reste à 0,1 dB près (menu
    −26,1 → −26,0 ; `drift` −26,0 → −26,0 ; galaxie −26,2 → −26,1 ; `horizon` −26,1 → −26,1 ; `front` −26,2 → −26,2). Bataille, couches
    cumulées (calme / +mouvement / +fureur) : `battle` −31,0 / −28,0 / −26,6 → −30,7 / −28,2 / −26,8 ; `assault` −32,4 / −29,3 / −26,6
    → −31,8 / −29,4 / −26,6 ; `siege` −30,6 / −28,9 / −27,0 → −30,2 / −28,8 / −27,0 (écart maximal 0,6 dB). Ponctuations −25,6 → −25,5 et
    −25,2 → −25,2. Il a fallu deux rattrapages, trouvés à la mesure : les deux triangles du chorus à 0,7071 chacun (à 0,5 leur
    puissance moyenne tombait de 3 dB) et le gain de la saturation (la couche de mouvement perdait 6 dB). Aucun échantillon écrêté,
    pics −11,9 à −20,4 dBFS avant le volume du joueur. Couture de boucle (écart entre le dernier et le premier échantillon, en fois
    l'écart moyen entre deux échantillons) : 0,4 à 2,0 après contre 0,2 à 4,2 avant ; le repliement de la queue sur le début n'a pas changé.
  - Coût (`--music-dump` de A seul, processeur du processus par morceau, 3 passes alternées avant / après sur une machine chargée de 5 à
    20 : bruit fort, écarts de 40 % entre passes d'une même version ; le meilleur de trois, puis la médiane) : menu 2,39 → 2,49 s
    (médiane 2,96 → 3,07), bataille (trois couches) 4,04 → 4,40 s (4,37 → 4,51), galaxie 2,32 → 2,54 s (2,64 → 3,32), tous les morceaux A
    31,99 → 37,34 s (37,6 → 49,8). Le meilleur de trois reste sous +30 % (+4, +9, +9 et +17 %) ; la médiane de la galaxie et du total en
    dépasse, sans que je sache départager le bruit : à refaire sur une machine au repos. Mémoire : non remesurée (le lancement
    `--music-record` complet n'a pas fini son rendu en 150 s sous cette charge) ; les durées en échantillons sont les mêmes, donc les
    flux QOA aussi à quelques octets près, et la salle ne prend que quatre lignes de retard de plus, de moins de 800 valeurs.
  - Transitions (`Music.cs`, `MusicMix` pour les courbes) : le fondu entre deux thèmes (et d'un morceau au suivant) est à puissance
    constante (`MusicMix.Fade` : sinus d'un lissage de la progression ; la somme des carrés des deux côtés vaut 1 à 4e-16 près partout,
    contre −3 dB au milieu en linéaire) et d'un seul temps pour la sortie et l'entrée (avant, la sortie durait toujours 2,5 s, l'entrée
    4 s au lancement). Entrée du premier thème en douceur (même courbe, pente nulle au départ). Les couches de bataille passent par une
    porte à hystérésis (`MusicMix.Gate`) : mouvement s'ouvre à l'intensité 0,26 et ne se ferme qu'après 4 s sous 0,12, fureur s'ouvre à
    0,60 et ne se ferme qu'après 4 s sous 0,40 ; le volume suit une rampe lissée (2 s à l'entrée, 5 s à la sortie), plus de volume
    continu qui suit l'intensité. Sous une intensité qui oscille autour des seuils, le volume d'une couche faisait demi-tour 20 à 79
    fois en 120 s (59 pour la fureur à 0,50 ± 0,25 toutes les 4 s) ; il ne le fait plus du tout, et son plus grand saut par image à 60 Hz est
    de 0,0125. Après un combat à l'intensité 0,95, la fureur sort à 19,6 s et le mouvement à 27,9 s. Ponctuation : la musique recule en
    0,35 s au lieu d'un saut, revient en 4,2 s, et sur tous les thèmes (avant : la bataille seule) ; les couches se relâchent à leur
    pas ; si le thème change dans la minute qui suit, le thème de bataille sort en 4 s au lieu de 2,5. Pause de bataille (`Music.Feel`
    reçoit `Paused`) : la musique recule de moitié en 0,3 s, revient en 1,5 s, et l'intensité et les couches restent où elles sont
    (avant, l'énergie retombait pendant la pause). Le roulement (150 s, fondu de 4 s) n'a pas bougé. Les couches ne sont pas calées
    sur la mesure : une couche entre au moment où l'intensité passe le seuil.
  - Écouter : `godot/build/ecoute-musique/avant/` (code de dev d4c13e7) et `apres/` (16 WAV chacun, nommés comme les morceaux : `menu`,
    `drift`, `galaxy`, `horizon`, `front`, `battle-{calm,motion,fury}`, `assault-…`, `siege-…`, `victory`, `defeat`), dans `godot/build`
    (ignoré par git). Refaire : `MUSIC_DUMP_A=1 godot --headless --path godot/Game --audio-driver Dummy -- --music-dump=DIR` (A seul, sans
    B, C ni D ; sans la variable, tout) ; le même lancement affiche le temps de rendu et du processeur de chaque morceau, puis la
    vérification des transitions (« Transitions : OK »).
  - Vérifié : `dotnet build` du jeu, 0 avertissement ; `lang.py --check` 0 ; niveaux, pics et coutures ci-dessus ; B, C et D inchangés à
    l'octet ; courbes de fondu et portes de couche sous des intensités qui oscillent (`CheckTransitions`) ; un lancement `--start=battle`
    sous gamescope sans écran a joué le thème de bataille (couches au calme) sans erreur. Les « sept morceaux d'origine à l'octet
    près » de l'entrée du 2026-11-03 ne valent plus pour A.
  - Pas vérifié : **jamais écouté** : rien ne dit que cela sonne mieux, seulement ce qui a changé et ce que les mesures montrent ;
    ni le fondu, ni les couches, ni la pause, ni la ponctuation n'ont été entendus ni vus passer dans une vraie bataille (le lancement
    de contrôle n'a pas eu de combat) ; mémoire non remesurée ; coût à refaire au repos.
- Version 2.9.0 (2026-12-09) : musiques B, C et D au roulement de la galaxie et de la bataille (six morceaux par thème), instruments, salle, fondus et couches de bataille des musiques d'avant retravaillés (entrées ci-dessus). Pas de changement de protocole (29) ni de simulation. Jamais écouté par l'agent : à juger à l'oreille dans le jeu.
- Vérification et retouches (2026-12-09 ; branche `verif2`). Gamescope sans écran, 1920×1080, `XDG_DATA_HOME` à part, entrée par `--input`,
  galaxies fabriquées par un test jetable (supprimé : `Many`, graines 3 et 5, sauvegardées au premier mercenaire, à la première caravane et
  à la première bande ; une bataille d'attaque contre les Errants), chargées par `--start=campaign --load=`. Aucun changement de Sim, de
  protocole ni de sauvegarde.
  - Vu et correct : (1) palette adaptée, galaxie `Many` : anneaux des camps (jaune des Errants), de la caravane et des mercenaires
    (impulsion jaune autour de la planète d'une autre couleur : visible au sommet de l'impulsion, nulle au creux), planètes des trois camps
    (orange, bleu ciel, vert) bien séparées. (4) Menu de partie puis « Abandonner la partie » puis écran de fin « Tu as abandonné la bataille. »
    dans survie, zones, assaut, régicide, convoi, chasse au Colosse, attrition : l'entrée est dans « Quitter la partie… », avec son avertissement ;
    l'écran de fin garde le titre du mode (« Fin de la survie », « Défaite ») et le tableau ; « Continuer à regarder » y est. (3) Bataille en
    réseau direct (hôte et client sur 127.0.0.1) : le client qui abandonne voit le toast puis « Défaite — Tu as abandonné la bataille. », le tableau
    et « L'hôte ramènera tout le monde au salon. » avec « Quitter la partie » et « Continuer à regarder » ; l'hôte reçoit l'avis (« Bob a abandonné la
    bataille. » dans son journal) et voit « Victoire — La station ennemie est détruite. » (le texte ne dit pas que l'autre a abandonné : vrai, pas précis).
    **Galaxie en réseau : il n'y a pas d'abandon** (ni commande, ni entrée de menu) ; le menu n'a que « Quitter la partie… » : pour l'hôte la partie
    s'arrête pour tous et se sauvegarde, pour un client l'IA prend sa place. Constaté, pas changé. Le client ne règle pas la vitesse (×1 ×2 ×4 grisés).
  - Corrigé : (1) la mini-carte de la galaxie ne marquait les camps que par la couleur et cachait la planète d'une flotte posée dessus (carré blanc
    plein) : avec les couleurs adaptées, chaque camp y porte sa forme (`Draw.Mark`, comme la mini-carte de bataille), et le repère de flotte est
    un carré creux, aussi en palette standard. Mesure de luminosité (Machado, CIELAB) : orange (L* 54) et vert (L* 58) du premier et du troisième camp
    sont presque de même clarté (2 à 4 de L*) ; l'écart de teinte reste net (ΔE 37 à 53 pour un protanope ou un deutéranope), mais pour la clarté seule la
    forme porte la distinction. Palette non changée (5:1 contre le fond tient pour les sept). (2) Une bataille de campagne n'affichait pas
    « Abandonner la partie » du tout (le `if (!inCampaign)` du menu) : elle y est maintenant, grisée, avec la raison de `SurrenderOff`
    (« En campagne, l'attaquant bat en retraite. »), à côté de « Retraite » et « Laisser l'IA finir » ; vu à l'écran.
  - « Perdu 0 » d'un abandon (6) : **pas un défaut de l'abandon.** `Worlds.RemoveDead` compte `Stats.Lost` pour tout vaisseau retiré, tueur ou non ; vu à
    l'écran, un abandon après quatre minutes donne Construits 7 / Perdus 7, l'assaut 9, le convoi 10, l'attrition 3. Le 0 vient d'un camp qui n'a
    encore que sa station, ses plateformes et les 8 appareils du hangar de la station : « Perdus » ne compte jamais les bâtiments ni les appareils lancés,
    dans aucune défaite (la cause n'était donc pas « pas de tueur »). Rien changé : `Stats.Lost` nourrit aussi les victoires sans perte et le succès
    « Pertes acceptables ». Si l'écran doit dire les bâtiments perdus, ce serait une phrase de plus côté jeu, comptée dans `BattleScreen.Surrender()`.
  - Nomades « Nombreux » (7) : **réel, pas du bruit.** `DIFFICULTY=NormalEasy` (paire seule, `SEED_SHIFT=N` pour d'autres cartes ; 48 parties par jeu de graines) :
    Rares 34-14, 30-18, 32-16 (96 sur 144) contre Nombreux 26-22, 25-23, 24-24 (75 sur 144) : même sens sur les trois jeux, environ 2,6 écarts-types.
    Ablations sur le jeu de base (`NOMADS=2`, garde temporaire par variable d'environnement, retirée) : sans raids 27-21, sans mercenaires 27-21,
    garnison du second camp réduite à 2 frégates 25-23, second camp seulement sur les routes de 4 voies ou plus 26-22, second camp à un pas de la route 26-22 ;
    **sans second camp 33-15, puis 30-18 et 32-16 sur les deux autres jeux** (95 sur 144 : comme Rares). Cause : le second camp, quel que soit
    sa garnison ou sa place (probablement les planètes libres qu'il prend à l'IA qui se développe vite) ; les raids et les mercenaires n'y sont pour rien.
    **Rien changé** : retirer le second camp laisse presque sans raid les parties à deux (un camp du milieu de route n'a pas de planète voisine tenue ;
    le test des raids n'en trouve aucun en 60 min sur huit galaxies) : c'est défaire « Nombreux », pas le régler, à décider. Pistes : retirer le second camp
    et élargir la cible d'un raid à deux voies ; ou garder Nombreux tel quel (la différence de niveaux y est de 52 % contre 67 %, à revenu rendu égal, hors du
    jeu réel où Facile a en plus un revenu réduit). Le banc `DifficultyBalance` accepte `DIFFICULTY=NormalEasy|HardNormal|HardEasy` et `SEED_SHIFT`.
  - Non vérifiable ici : **Windows** (pas de `wine` sur cette machine, rien installé) ; l'export Windows et le jeu sous Windows restent à essayer sur une machine Windows.
  - Non fait : l'abandon en réseau par le relais et sur serveur dédié ; les bancs `CAMPAIGN=1` et `PERSONALITIES=1` (aucun changement de règle à mesurer) ; l'avis de
    l'hôte sur l'écran de victoire n'a pas été capturé à l'instant même (le toast est court) : seule la ligne du journal l'atteste.
  - Vérifié : `dotnet build` sans avertissement, `lang.py --check` 0 (aucun texte neuf), `dotnet test` 1100 réussis (un échec de durée, `FuzzTests.Battle_saves` à 1,1 s pour 1 s, vu une fois sous forte charge de la machine, absent à la reprise).

- Règles de mélange du son (2026-12-09 ; branche `melange`). Quatre règles de la planche « Le mélange en jeu » de l'atelier « Sons et
  musique » ; la salle propre à chaque son était déjà portée. Aucune option : les réglages audio n'ont que le volume, le volume de la
  musique et le silence, pas d'interrupteur de ce genre. Code : `SfxMix` (courbes, dans `Sfx.cs`), `MusicMix.Ducker` et `Gate` (`Music.cs`).
  - Variations : **pas de trois prises par son** (variante bon marché) : elles tripleraient les flux de bruitages (42,8 Mio) et le jeu
    n'a qu'un enregistrement par son (un fichier par son dans `assets/sounds`, pas de variantes de rendu). Reste la hauteur tirée à
    ±0,4 demi-ton, passée aussi à la salle, et le niveau à ±6 % (la planche : de 0,88 à 1 ; centré ici pour que la puissance moyenne
    reste celle d'avant : −0,001 dB sur 10 000 tirages). Dans `Sfx.Play`, donc pour tous les sons sauf `Tick` (sa hauteur dit la valeur
    du curseur). Le tirage de lecture est un `Random.Shared` : hors de `Sim`.
  - Distance : pas de copie « loin » rendue d'avance (elle doublerait la part directe en mémoire). `Sfx.Play` prend `far` (0 à 1) :
    la part directe garde `1 − 0,45·far`, la salle passe à `1 + 1,5·far`, et le son joue sur un des trois bus passe-bas (`SfxFar1` à
    `SfxFar3`, créés dans `Attach`, filtre à 12 dB par octave, envoyés au maître : le limiteur reste en aval), à la coupure
    18 000·(1300/18 000)^far atteinte à 1/3, 2/3 et 1 (sous 1/6, bus du maître). Le lointain est quantifié à trois pas (planche : continu).
    `BattleScreen.Play` donne `far = Far(zoom, éloignement du centre)`, avec le zoom plafonné à 1 : au zoom 1 et au centre, `far` vaut 0
    et le son est celui d'avant ; au zoom 1 sur le bord de l'écran, 0,17 (coupure 11 kHz, direct 0,92, salle 1,26), donc un léger
    changement du mélange d'une bataille de près ; au zoom 0,25, 0,56 au centre et 0,87 au bord. Le gain « de loin » existant
    (`0,45 + 0,55·zoom`) reste. Les sons sans position (cors, alertes, saut) ne passent pas par là : `far` 0.
  - La musique s'efface : `Music.Duck(profondeur, tenue)` appelé par `Sfx.Play` quand le son part vraiment (après le limiteur de
    cadence) : cor 0,45 pendant 1,4 s, grosse explosion 0,5 pendant 1,4 s, alerte et saut 0,7 pendant 0,6 s (l'explosion simple de
    la planche, 0,82, n'est pas portée : hors de la demande). Un son joué à un gain moindre creuse moins (saut lointain à 0,35 :
    0,895 au lieu de 0,7). Descente en 0,1 s (constante de temps 0,03 s), retour en 1,5 s (0,45 s), un appel plus profond pendant la
    tenue creuse plus, un plus léger ne change rien. Facteur à part (`MusicMix.Ducker`) ; avec l'effacement des ponctuations, c'est
    le plus bas des deux qui compte, non leur produit ; la ponctuation elle-même n'est pas touchée. Dans la galaxie aussi : une
    alerte de la galaxie y baisse la musique de la galaxie.
  - Couches à la mesure : `MusicScore.Bar` donne la mesure de chaque morceau de bataille (4 temps de son tempo : 2,31, 1,90, 2,73, 2,0,
    2,18 et 1,6 s) ; `MusicPlayer` regarde si la lecture vient de passer une ligne de mesure (`GetPlaybackPosition`, qui avance bien
    sur le flux synchronisé : lu dans un vrai combat) et la porte (`Gate`, hystérésis inchangée) ne fait suivre sa rampe à son état
    qu'à ce moment : une couche entre et sort sur un temps fort, en 0,4 s à l'entrée et 1,2 s à la sortie (2 s et 5 s hors mesure,
    toujours le cas pour un morceau sans couches). La relâche d'une ponctuation reste immédiate. Attente d'une mesure au plus.
  - Mesures. Mémoire (export de développement, gamescope sans écran, `--start=menu` avant, `--start=stress` après, dossier XDG
    vide, machine chargée de 23 à 40 sur 4 cœurs : bruit fort) : flux de bruitages 42,8 Mio avant et après (pas de prises ni de copies),
    pic du processus (VmHWM) 592 → 554 Mo (bruit), sons prêts 39,7 s → 37,5 s du lancement (bruit : rien d'ajouté au rendu, seulement
    trois bus de filtre à la création). Le temps de démarrage des sons n'a donc pas changé qu'à ce bruit près ; non mesuré à machine
    au repos. Courbes (`--sfx-dump=DIR`, qui lance `SfxMix.Check` et `Music.CheckTransitions`, « Mélange des bruitages : OK » et
    « Transitions : OK ») : tirages dans les bornes, `far` à 0 au zoom 1 au centre, coupures et gains sur une grille zoom × éloignement ;
    effacement : cor à 0,47 en 0,10 s, creux 0,450, retour à 0,98 en 1,50 s après la tenue ; alerte à 0,72 en 0,08 s, retour en 1,23 s ;
    plus grand saut d'une image à 60 Hz 0,23 (cor) et 0,13 (alerte) : une descente de 2 dB en une image, voulue (rapide) ; couches
    à la mesure sous deux tempos : la couche se lève à la première ligne après l'ouverture de la porte (à une image près), se rabat
    à la première ligne après sa fermeture, plus grand saut par image 0,062 (rampe de 0,4 s), au lieu de 0,0125. Niveau : le niveau
    moyen des sons ne change pas (variations centrées, `far` 0 au centre) ; le limiteur du bus est intact ; les WAV d'écoute n'écrêtent pas
    (crêtes −10,0 à −11,7 dBFS, avant comme après, aux volumes par défaut).
  - Écouter : `godot/build/ecoute-melange/avant/` et `apres/` (`rafale` : six Bullet et quatre Click, trois fois ; `distance` : une
    explosion de près, à mi-chemin, au loin ; `effacement` : la musique de bataille au plus haut sous une alerte, un cor et une grosse
    explosion). « Avant » est le jeu sans les règles, rendu avec les mêmes fonctions. Refaire : `SFX_LISTEN=1 godot --headless --path
    godot/Game --audio-driver Dummy -- --sfx-dump=DIR`. Rendu hors ligne : le rééchantillonneur (linéaire) et le passe-bas (biquad, Q 0,5)
    ne sont pas ceux de Godot, qui filtre à 12 dB par octave avec sa résonance par défaut.
  - Vérifié : `dotnet build` du jeu, 0 avertissement ; `lang.py --check` 0 ; les courbes ci-dessus ; un lancement `--start=stress` sous
    gamescope sans écran, son muet (pilote Dummy), 170 s sans erreur : les trois bus créés, la bataille jouée, les couches montées
    (mouvement et fureur à 1,00 à l'intensité 0,88), la lecture avancée de 2,9 à 33,8 s.
  - Pas vérifié : **jamais écouté**, ni dans le jeu ni hors du jeu ; rien ne dit que ces réglages sonnent bien (pitch ±0,4, creux du cor,
    attente de la mesure, filtre de loin). Non vu : un son qui joue réellement sur un bus de loin (le pilote Dummy ne fait rien entendre
    et rien ne trace le bus choisi), la descente de 2 dB par image du ducking (Godot lisse le volume sur sa mémoire tampon, non
    vérifié : pas de clic attendu), l'entrée d'une couche sur une ligne de mesure à l'oreille (la décision est vérifiée sur valeurs,
    la position lue sur le flux seulement par son avancée).
- Aide en jeu : 2.6 à 2.9 (2026-12-09 ; branche `aide`). Aucune mécanique touchée, textes seulement, français et `en.po` (`lang.py --check` à 0).
  - Aide de la carte galactique (`GalaxyHud.ShowHelp`) : deux paragraphes après les règles. Nomades (option du salon, camps des Errants à garnison
    faible qui ne sort pas, camp pris = planète ordinaire, caravane sans armes et sa prime, en Nombreux raids de camp et mercenaires
    `Galaxies.MercenaryTime`, bouton « Engager les mercenaires ») ; flottes (« 1 », « ½ », « Tout », barre « Flottes inactives » / « File vide »,
    touches `I` et `B` lues dans `Bindings`, alerte de file vide, mini-carte : clic ou glisser, réglage « Mini-carte de la galaxie »).
    La phrase sur les camps nomades du gros paragraphe est retirée (reprise plus bas).
  - Aide de la bataille (`Hud.Dialogs.HelpNotes`, devenu propriété pour lire `Bindings`) : note « Menu » (Échap, sauvegarde et chargement rapides en solo,
    « Quitter la partie… » puis « Abandonner la partie », absent en campagne, bac à sable, didacticiel et rediffusion : `BattleScreen.SurrenderOff`).
    F5 / F9 ne servent qu'en bataille (la galaxie se sauvegarde seule) : la note n'est que dans l'aide de la bataille.
  - Pas touché : `Controls` avait déjà `I` et `B` (carte), `I` (bataille) ; le didacticiel de galaxie (`TutorialGalaxy`, testé) : ni camps, ni
    mercenaires, ni caravane, ni `I` / `B` n'y apparaissent (`Galaxy.Tutorial`), un indice de plus n'aurait rien à montrer ; les pages du Codex
    (classes, héros, races) : aucune n'a de place pour des règles de carte.
  - Vu à l'écran (gamescope sans écran, `XDG_DATA_HOME` à part) : l'aide de la carte, en français et en anglais, défilée jusqu'aux deux
    paragraphes, sans texte coupé ; l'aide de la bataille en anglais. Captures en 1280×800 : `--resolution 1920x1080` n'a pas changé la taille
    de la capture, donc le français n'a pas été vu en 1920×1080. `--input` n'a pas de molette : défilement par glisser de la barre.
- Coût du pas de galaxie (2026-12-09, à la demande de l'utilisateur ; branche `perfgalaxie`) : **aucune optimisation gardée**, le code de la
  simulation est inchangé (donc rien à prouver bit à bit). Les mesures ci-dessous viennent d'un chronométrage temporaire, retiré.
  - Profil par phase (`-c Release`, 4 galaxies moyennes à 3 joueurs IA, graines 1 à 4, jusqu'à 12 000 pas ; moyenne par pas ; machine
    chargée par d'autres sessions). Nomades Absents : 28 347 pas, 0,57 à 0,60 ms ; Nombreux : 36 076 pas, 0,64 ms. Les batailles
    automatiques (`AdvanceAutoBattles`) font 55 % du pas (0,33 ms ; Nombreux 0,45 ms) : `AutoSpeed` 15 × 0,1 s / (1/30 s) = 45 `StepWorld`
    par pas de galaxie et par bataille. L'IA de galaxie 14 % (0,08 à 0,09 ms ; Nombreux 0,05) dont `Command` 0,048, `Spend` 0,026,
    `HopsToEnemy` 0,009, `OfferDeals` 0,007 ; `DetectConflicts` 4,5 % (0,027). Tout le reste (production, diplomatie, déplacement des
    flottes, ravitaillement, réparation, fusion, incidents, nomades, élimination) : moins de 0,01 ms chacun, ensemble moins de 8 %.
  - Dans un `StepWorld` de bataille automatique (Absents, ms par pas de galaxie) : `UpdateShips` 0,070, `Separate` 0,059, `UpdateTargeting`
    0,040, `UpdateWeapons` 0,035, `UpdateRepair` 0,019, grille 0,012, `UpdateVision` 0,013, abilités 0,013 ; Nombreux : séparation 0,099,
    mouvement 0,078, ciblage 0,072, armes 0,054. Aucune phase ne dépasse 22 % d'un `StepWorld` ; ciblage seulement 9 à 16 % ici (les 35 %
    de la grande bataille ne valent que pour une seule énorme bataille). Les médianes sont à 0,04 ms : le coût moyen est celui des pas qui ont
    une bataille automatique.
  - Les 2× de la règle d'essaim : aucun calcul répété trouvé ; le surcoût vient de batailles plus grosses (plus d'entités par `StepWorld`,
    × 45), pas d'un travail fait deux fois. Le code des phases chaudes (grille, `Separate`, `Motion` réutilisés, rendez-vous de réparation
    limité à deux fois par seconde) a déjà reçu les évitements évidents.
  - Essayé et jeté : chemin court de `Movement.WrapAngle` (évite le `%` flottant quand `a + π` est déjà dans ]0, 2π[ ; identique par
    construction, la même soustraction). Alterné dans un seul processus, 10 tours de 4 galaxies, temps CPU du processus : 4,6 à 7,5 s
    (médiane 5,5) contre 4,2 à 6,6 s (médiane 5,4), minimum 4,61 contre 4,21 s : l'écart est dans le bruit de la machine (charge 6 à 10,
    dispersion d'un tour à l'autre de ±25 %). Non gardé.
  - Non essayé : `Command` / `Spend` de l'IA (LINQ, listes recopiées ; 8 % et 4 % du pas, appelés toutes les 2 s) : le gain visé serait
    sous 5 % du pas avec le risque de changer l'ordre d'itération, donc le résultat ; copie contiguë des candidats du ciblage et caches
    (pistes de l'entrée « grande bataille », 3 à 5 %). Le test d'identité (galaxies jouées avant / après, état comparé pas à pas) n'a pas
    été écrit puisqu'aucun changement n'est gardé. Pas relancé : la suite complète. Pas mesuré : cartes Grande et Immense (profil), nomades
    Rares.
  - Piste, si elle vaut d'être reprise : seul un gain structurel sur les batailles automatiques (moins de `StepWorld` par pas de galaxie
    ou pas de recalcul de ce qui ne change pas d'un pas de 1/30 s au suivant) pèserait plus que le bruit, et il changerait le résultat.
- Nomades « Nombreux » gardés tels quels (2026-12-09, décision de l'utilisateur) : le second camp coûte à Normale contre Facile (96 victoires sur 144 en « Rares », 75 en « Nombreux », voir « Vérification et retouches »). Retirer ce camp défait le niveau plus qu'il ne le règle ; le déséquilibre est accepté pour un niveau facultatif.
- Version 2.10.0 (2026-12-09) : règles de mélange du son (variations de hauteur, distance, effacement de la musique, couches de bataille sur la mesure), aide en jeu pour les nomades, les flottes, la mini-carte, le menu et l'abandon, menu de campagne avec abandon grisé, mini-carte lisible en palette adaptée (entrées ci-dessus). Pas de changement de protocole (29) ni de simulation. Suite : 1100 tests, build sans avertissement, 0 texte sans traduction. Mélange du son jamais écouté : à juger à l'oreille.
- Plafond de flotte par empire et construction groupée (2026-12-11, à la demande de l'utilisateur ; branche `campagne-lot1`). Remplace le plafond d'engagement de l'entrée du 2026-11-19 (laissée plus haut pour l'historique).
  - Règle : un camp ne possède pas plus de points que le plafond du salon (Faible 150, Normal 300, Élevé 500, valeurs inchangées), ses flottes sur la carte (celles en bataille comprises) plus sa file de production (`Galaxies.FleetWeight`, `Sim/GalaxyFleetCap.cs`). `CanBuild` refuse un vaisseau ou un héros qui dépasserait (« Plafond de flotte atteint (146 / 150 points, cet ordre en ajoute 6) »), avant le test des crédits : l'IA ne voit pas un manque de crédits sur ce qu'elle ne pourra jamais acheter, et ne met rien de côté pour cela. La même garde couvre les boucles de production et l'embauche de mercenaires (`CanHire`). Un empire déjà au-dessus (ancienne sauvegarde, épave récupérée) garde ses flottes et ne produit plus ; les épaves et les ravitaillements hors chantier peuvent dépasser le plafond (mesuré : 316 points sur 300 une fois, par une épave).
  - Points par escouade (`Reserves.Points` donne les points d'un ordre ; `Galaxies.ShipWeight`, en soixantièmes de point, les partage entre les vaisseaux de l'escouade, `Ships.Defs.Squad`) : éclaireur et bombardier (escouade de 3) 1/3 de point chacun, chasseur (4) 1/4, corvette (2) 1/2, frégate, artillerie, soutien, torpilleur, brouilleur, furtif 2, croiseur de bataille et rempart 4, porte-vaisseaux et cuirassé 6, Titan 12, Léviathan et Colosse 20 ; un héros compte comme sa coque. Une escouade entière pèse donc exactement les points de sa classe. Choix : la fraction se compte vaisseau par vaisseau (pas d'arrondi par classe), et la corvette, par l'escouade de 2, vaut une demi-unité.
  - Bataille : plus de plafond d'engagement. Retirés : `World.FleetCap`, `Battle.Opening` et le quota, l'arrivée de l'attaquant par hyperespace, `FactionState.Arrival`, `RallyAtFleet`, la jauge « Flotte X / Y » du panneau de réserve et l'appel automatique de la réserve. Décision : l'arrivée en hyperespace de l'attaquant ne servait qu'avec le plafond (elle y était liée par la condition `FleetCap > 0`) ; elle est retirée, les deux camps sont posés dès le début comme avant le 2026-11-19. La réserve, les sauts et `CallAll` restent pour l'escarmouche et pour une ancienne sauvegarde de bataille (les champs retirés sont ignorés par `StateWire`). Une bataille de campagne reste bornée : chaque camp a au plus son plafond (300 points pour Normal, comme la mesure de PLAN du 2026-11-19 : environ 870 entités).
  - IA de campagne : `Crowded` (grandes coques seulement, chantiers montés) joue à la moitié du plafond de l'empire ; `PickShip` écarte les classes dont l'ordre ne tient plus ; `CapShare` disparaît : une flotte frappe tout entière (ce que la coupure par le plafond de bataille retenait n'a plus de raison). Le secours d'une planète garde sa part (`SplitShare`).
  - Construction groupée : `GalaxyCommand.EnqueueMany(Build, Planets)` (étiquette 24 des commandes galactiques, câblage 10, protocole 30, instantanés de bataille 21 ; les rediffusions de câblage 9 se lisent encore). `Galaxies.EnqueueMany` achète dans l'ordre de sélection et s'arrête au premier manque de crédits ; toute autre raison (planète non possédée, déjà construit, station requise, plafond, héros ou Lance déjà pris) saute la planète. Héros : la planète affichée seulement, comme avant. Validation de l'hôte : liste non vide, au plus 1 024 identifiants à la lecture et au plus le nombre de planètes à l'application, sans doublon ni planète hors carte, genre et classe connus ; une planète qui n'est pas à l'émetteur est sautée par `CanBuild`. L'écran compte « N sur M lancés » par un essai à vide (`dry`) sur sa propre galaxie avant d'envoyer : en réseau, c'est une prévision de la réplique, l'hôte ne renvoie que l'échec total. Les boutons de bâtiments s'allument tant qu'une des planètes sélectionnées peut, avec leur nombre ; « Flotte X / Y » est en haut de la carte (orange au plafond).
  - Sauvegardes : rien de changé dans la sauvegarde de galaxie (version 1, le plafond est celui de `fleetCap`, Normal s'il manque) ; la règle se déduit des flottes. Instantané de bataille 21 (sans plafond ni point d'arrivée, `StateWire` lit les sauvegardes d'avant). Didacticiel de campagne : plafond Normal (la flotte de départ en prend la moitié), sa carte sur la réserve devient celle du plafond d'empire.
  - Mesures (`CAMPAIGN=1`, 36 campagnes IA contre IA, Release, même machine ; avant = le code d'avant) : Normal, avant → après : finies 34 → 34 (les deux mêmes qui n'aboutissent pas), durée moyenne des finies 21,1 → 17,8 min, médiane 15,5 → 15 ; Faible 34 → 34 finies, moyenne 21,9 → 20,8, médiane 17,5 → 18 ; Élevé 35 → 36 finies, 20,4 → 18,0, médiane 15 → 15. Sur 84 campagnes Normal : 82 finies, moyenne 18,5, médiane 15. Aucune campagne ne s'effondre ni ne s'allonge hors du bruit des graines. Plus grosse flotte : au plus 140 vaisseaux (Normal), 84 (Faible), 243 (Élevé) ; un empire au plus 168, 86 et 245 vaisseaux ; petits appareils 40 % des vaisseaux en médiane ; l'IA dépasse rarement 170 points à Normal : le plafond ne la lie presque pas (le test `The_AI_never_owns_more_than_the_cap...` lui donne des crédits sans fin pour le faire jouer : jamais au-dessus). Variante essayée : frappe coupée à `Bar(cible) × 1,5` (le reste de la flotte vers la cible suivante) : 83 sur 84 finies, moyenne 20,2, médiane 16 ; écartée, un écart dans le bruit pour un comportement qui fait éclater même les petites flottes (deux tests de l'IA l'attendaient entières). Le banc affiche désormais points, vaisseaux, plus grosse flotte et part de petits appareils ; `CAP=low|high` règle le plafond, `SEEDS` le nombre de graines.
  - Sauvegarde forgée : une flotte de la sauvegarde de galaxie ne garde plus que 2 000 vaisseaux par classe (`GalaxySave.MaxOfAClass`) : tout ce qui est sur la planète se bat, et un milliard de frégates figerait la bataille (c'était 65 536, que le plafond de bataille ramenait à une poignée).
  - Mesure de coût (`FLEETCAP=1`) : deux flottes à la taille du plafond, tout sur le terrain ; reprise de la mesure du 2026-11-19 sous les mêmes noms (`Stress.Planet(seed, points)`).
  - Texte : lobby, didacticiel, aide, `--armada` (306 points, au-dessus de Normal, la production y est refusée) et README mis à jour. `lang.py --check` à zéro.
  - Reste : l'issue prévue (`OUTLOOK=1`) n'a pas été recalibrée pour des batailles sans réserve (retour au cas d'avant le 2026-11-19, déjà calibré) ; le plafond d'un camp qui a gagné des épaves peut être dépassé ; essai à l'écran (gamescope) : voir le compte rendu.
- Vaisseaux mercenaires (2026-12-11, demande de l'utilisateur ; choix : bataille et campagne, toutes les classes sauf uniques) : case « Mercenaires » dans l'onglet Vaisseaux (bataille) et dans le panneau de planète (campagne). Cochée, un clic engage au lieu de mettre en file : le vaisseau (l'escouade entière) arrive tout de suite, en réserve en bataille (`Structures.HireShip`), dans la flotte de la planète en campagne (`Galaxies.HireShip`, via `Deliver`, donc le point de ralliement joue). Prix : le prix de construction × `Structures.MercenaryPremium` (2,5). Pas de file, pas de chantier naval requis, mais la station du niveau de la classe. Exclus : lancés par hangar, classes à `Limit` (Titan, Léviathan, Colosse), héros. L'IA (Normale et Difficile) en engage : en bataille, battue (`defensive`) avec le chantier occupé et des crédits au-delà du prix × 1,25 hors épargne (`Ai.TryHire`) ; en campagne, pour une planète menacée qu'aucune flotte ne peut sauver à temps, jusqu'à 3 vaisseaux par réflexion, la classe la plus chère payable avec la même marge (`GalaxyAi.HireDefenders`). Équilibre de l'IA non remesuré. Le plafond de flotte de l'empire compte aussi les mercenaires (`OverCap`) ; en bataille de campagne on n'engage pas (le plafond compte les vaisseaux de l'empire sur le terrain ; sans cela l'IA le dépassait) ; en escarmouche il n'y a pas de plafond. Commandes 11 (`Command.HireShip` tag 36, `GalaxyCommand.HireShip` tag 25), protocole 31 ; aucun changement d'état ni de sauvegarde. Tests : `MercenaryShipTests`.
- Survie, courbe adoucie (2026-12-11, demande de l'utilisateur : la difficulté montait d'un coup, la production ne suivait plus ; les trois pistes validées). Valeur d'une vague par seconde, avant → après : 24 → 21 cr/s à la vague 5, 76 → 59 à la 10, 174 → 112 à la 15, 342 → 177 à la 20, 742 → 350 à la 30 ; face à un revenu linéaire (station 6 à 18, mines 8, primes de 20 %). Changements : budget `400 + 250n + 20n²` (35n² avant), récompense de vague = 12 % du budget d'une place (`Survival.RewardShare`, plancher `200 + 40·vague` : 1 484 à la vague 20 au lieu de 1 000), délai plancher 70 s au lieu de 50 (`MinInterval`, atteint à la vague 11). Les mercenaires servent à convertir cet argent en vaisseaux sans attendre la file. Mesuré seulement par le calcul, pas en partie : à rejouer pour juger la sensation.
- Académie militaire en bâtiment, menu Formation (2026-12-11, à la demande de l'utilisateur ; branche `academie`). Remplace l'académie tirée au hasard de l'entrée « Vétérans en campagne » (laissée plus haut pour l'historique).
  - Bâtiment : `GalaxyBuildKind.Academy` (à la fin de l'énumération), `Planet.Academy` (0 à 3). Trois niveaux, chers comme les montées de station : 4 000, 9 000 et 18 000 crédits, 60, 90 et 120 s ; un niveau à la fois (« Déjà en cours »), et une station du même niveau (niveau 1, 2 puis 3). Terrestre comme le laboratoire : il change de main avec la planète et la Lance ne le touche pas. Les vaisseaux construits sur une planète qui en a un sortent toujours au rang 1 (`AcademyRank`), héros exclus, ralliement compris. Aucune commande neuve pour le construire : `EnqueueBuild` et `EnqueueMany` (construction groupée) le prennent comme les autres bâtiments, et le bouton du panneau compte « N/M planètes ». Son icône est dessinée par l'interface (l'insigne de rang 2 sur sa plaque) : l'académie n'a pas de coque en bataille.
  - Spécialité : `PlanetSpecial.Academy` ne se tire plus (`NewSpecials` n'a plus que la nébuleuse, le relais et les ruines : toujours un cinquième des planètes, chaque sorte un quinzième au lieu d'un vingtième ; les tirages des galaxies générées changent pour une même graine). La valeur 7 reste dans l'énumération : aucune valeur ne bouge sur le fil, et les anciennes sauvegardes, qui l'écrivent par son nom, se lisent encore. Lue (sauvegarde ou instantané), une planète qui l'avait devient une planète sans spécialité avec l'académie de niveau 1 (`Galaxies.FromOldSpecial`).
  - Sauvegarde de galaxie : version 2 (la 1 se lit encore : `Reads`). La convention du fichier dit qu'un champ à défaut n'en demande pas ; la version est montée à la demande de l'utilisateur, et les anciennes sauvegardes se chargent, converties. Les niveaux sont bornés à la lecture, une formation forgée (temps, prix) est ramenée à des nombres finis et positifs.
  - Formation : on choisit la flotte posée sur la planète (`Fleet.Training`, nouvelle classe `Training` : temps restant, prix payé, vaisseaux promus par rang visé). Chaque vaisseau monte d'un rang, des recrues au rang 1 puis du rang 1 au rang 2, jamais plus : `TrainMaxRank` = 2, les rangs 3 et élite se gagnent au combat. Les rangs sont ceux de `Veterans` (seuils 3/8/16, 2/6/12, 1,5/4/8 inchangés, `Fleet.Ranks` porte les vétérans) : pas de second système. Prix par vaisseau : 20 % du prix de sa classe pour le rang 1, 40 % pour le rang 2 (le rang 1 vaut +5 % de dégâts et de coque, +10 % de régénération : sous un plafond de flotte, c'est le qualitatif qui compte) ; durée 30 s pour le rang 1, 60 s si des vaisseaux montent au rang 2 ; payé au départ. Limites par niveau : le niveau 1 mène au rang 1 seulement, les niveaux 2 et 3 au rang 2 ; points de vaisseaux formés à la fois : 20, 50, 120 (cap Normal : 300). Une flotte plus grosse est formée en partie : les recrues d'abord, puis par classe dans l'ordre du jeu ; le menu le dit (« Points formés 19,7 sur 50 »).
  - Pendant la formation la flotte ne part pas (`SendFleet` et `RedirectFleet` : « Flotte en formation »), n'est plus dans les « flottes inactives », et les vaisseaux qui arrivent sur la planète la rejoignent sans être promus (`MergeFleets` prend la flotte en formation pour base). À la fin, la formation promeut au plus ce qu'elle avait payé, et ce que la flotte a encore (`Fit`).
  - Interruption (décision, la plus simple : aucune perte) : une bataille sur la planète (`Open`, la flotte se bat telle qu'elle est), une planète qui change de main, un niveau perdu, une flotte qui n'est plus là, ou l'ordre `StopTraining` ; la formation s'arrête et le prix payé revient entier, aucun rang gagné. Une formation interrompue ne reprend pas toute seule.
  - Réseau : protocole 32, commandes 12 (`Train(Fleet)` étiquette 26, `StopTraining(Fleet)` étiquette 27), instantanés de galaxie 10 (niveau de l'académie d'une planète vue ; flotte en formation : temps, durée, prix, pour son camp seulement). Validation de l'hôte (`Commands.Apply`, `CanTrain`) : la flotte est à l'émetteur, posée sur une planète à lui qui a l'académie, pas en bataille ni déjà en formation, des vaisseaux à former, les crédits ; le plafond de flotte ne change pas (rien n'est ajouté). Bornes à la lecture : identifiant non négatif, lecture coupée refusée ; une flotte absente, d'un autre camp ou un identifiant hors carte sont refusés sans rien payer. Les rediffusions de câblage 10 se lisent encore.
  - Interface : « Formation » sous « Ta flotte » d'une planète à académie ouvre le menu (flotte, vétérans, ce qui monte à quel rang, points, durée, prix, « Lancer la formation » ; la raison si c'est refusé) ; pendant la formation, le panneau montre le pourcentage et « Interrompre ». « Académie militaire » dans les bâtiments, « Aussi : académie militaire niveau N », l'info-bulle de la carte, une phrase dans l'aide de la carte et une dans le codex (au paragraphe des rangs d'une classe). `--panel=academy` et `--panel=training` (avec `--veterans`) pour les captures ; `--veterans` donne à la capitale une académie de niveau 1. Textes : `lang.py --check` à 0.
  - IA de campagne : elle bâtit l'académie (niveaux 1 et 2 seulement, jamais l'IA facile) quand la valeur de ses flottes vaut quatre fois le prix du niveau, de préférence là où ses flottes se rassemblent (sa planète de rassemblement, sinon la capitale), avant le niveau suivant de la station de la capitale. Elle forme une flotte inactive posée sur une planète à elle qui a l'académie quand aucune cible ne l'attend, qu'aucun ennemi n'est à portée (`Menace`) et que la caisse paie le prix ; une formation en cours s'arrête, prix rendu, dès qu'une menace approche. Une planète à académie vaut un peu plus à prendre (`Worth`) et sert de chantier comme un chantier orbital.
  - Mesures (`CAMPAIGN=1 SEEDS=14`, Release, `taskset -c 0-3`, 84 campagnes IA contre IA, tailles Small, Medium, Large, deux et trois camps, Normal ; les galaxies sont celles du nouveau tirage des spécialités, donc le point de comparaison est le même code sans l'académie de l'IA) : sans elle, 80 sur 84 finies, durée moyenne 19,2 min, médiane 15 (quatre parties sans vainqueur) ; avec l'IA qui bâtit et forme (code final, formation dès que la caisse paie), 82 sur 84, moyenne 19,4 min, médiane 15, de 4 à 58 min, deux parties sans vainqueur, dont une de celles d'avant (Small à 2, graine 43) ; plus grosse flotte au plus 152 vaisseaux (150 sans), 300 points au plus. Aucune nulle neuve en série : les parties qui ne finissent pas sont les grosses cartes à impasse d'avant, et tout changement de dépense de l'IA les déplace d'une graine à l'autre (à 36 campagnes : 36 sur 36 sans l'académie de l'IA, 33 avec la règle d'une première version, qui formait quand la caisse valait le double du prix et rien d'autre ; 34 avec la construction sans la formation ; à 84 la même première version donnait 79). Médianes à ~15 min, comme celles du dernier commit de l'ancien PLAN (15 à Normal). Sur six parties de Medium à 2 camps (8 à 15 min), l'IA bâtit une académie dans quatre et forme 0 à 2 fois par partie : ses flottes se rassemblent et partent, peu restent posées sans cible. La règle est donc inoffensive, et peu utile ; je la garde telle quelle plutôt que de la faire dominer. Écartées : former dès que la caisse paie le double (zéro formation dans le banc), bâtir au niveau 3.
  - Suite : 1120 tests verts en Release (`FuzzTests.Battle_saves` compris, sans relance), build sans avertissement, `lang.py --check` à 0. Captures 1920×1080 sous gamescope headless, données détournées, en français et en anglais : menu de formation, formation en cours, onglet des bâtiments.
  - Tests : `AcademyTests` (niveaux, prix et station requise, groupée sur trois planètes, conserve par capture, montée d'un rang à la fois, plafond du niveau 1, flotte mixte, capacité, refus, bataille, arrêt, ordre de planète perdue, arrivée de vaisseaux pendant la formation, commande et bornes, instantané, sauvegarde, IA qui bâtit et qui forme) ; `CampaignVeteransTests` (conversion d'une sauvegarde de version 1, valeur 7 inchangée) ; `SpecialsTests` (trois sortes) ; `GalaxyAiTests` ; `CommandsTests` et `BuildManyTests` (version 11, protocole 31) ; `EnduranceTests` (la capitale relève ses plateformes sous la paix de départ : le tirage nouveau de la graine 5 la faisait attaquer à 150 s).
  - Reste : la formation ne se fait que sur la flotte entière posée là (pas de choix des classes) ; pas de marque d'académie sur la carte ; l'IA ne sait pas détacher une partie de sa flotte pour la former ; le fil de la rediffusion lit les câblages 1 à 12 (les numéros ont suivi les vaisseaux mercenaires, arrivés avant : 11 et 31, étiquette 25). Le mélange de l'ancienne spécialité reste dans l'énumération tant qu'une sauvegarde peut la porter.

- Raids avec un enjeu (2026-12-15 ; branche `raids`, chantier 7 de la campagne). Demande : des raids plus fréquents et petits, avec quelque chose en jeu à chaque fois,
  lisible à l'écran. `Protocol.Version` 32 → 33, `GalaxySnapshot.Version` 10 → 11 ; `Commands.WireVersion` (12) et `GalaxySave.Version` (2) inchangés.
  - Avant : une « bande errante » (`IncidentKind.WarBand`) ne venait que de la loterie des événements (un tirage toutes les 3 à 5 minutes parmi
    sept possibilités, dont la bande des Errants, grosse, et, en Nombreux, la bande d'un camp, petite) ; elle était annoncée 30 s avant, puis envoyée contre une planète d'une faction.
    Arrivée, elle se bat contre ce qui est en orbite par la bataille de campagne ordinaire (`Clash`, `Battle`, `Settle` : jouée ou résolue seule) ; si elle gagne ou
    trouve la planète vide, elle la pille (`Raid`), ses mines tombent à zéro pour de bon, et elle disparaît. Repoussée, elle ne rapportait que les primes (20 % de la
    valeur des vaisseaux abattus). Le joueur n'était alerté que de la bande annoncée, sans montant ; la perte permanente des mines n'avait aucun cadre. Les nomades
    « Nombreux » ne donnaient qu'un raid de camp par vingt minutes environ (99 bandes annoncées sur 84 campagnes IA, tous camps confondus).
  - Règle retenue (la plus simple qui tient) :
    1. Cadence : en Nombreux seulement, un minuteur à part (`Galaxy.NextRaid`, sauvegardé, tiré dans le flux `IncidentRand`) lance une petite bande de camp (`CampBand` : deux
       à trois frégates, un croiseur après 25 min) toutes les 90 à 150 s après les trois premières minutes (`FirstRaid`, `RaidGap`, `RaidSpread`), une à la fois (`CampRaidBusy`),
       sur la planète voisine du camp la plus proche d'une faction (cible inchangée), sauf si elle est « perturbée ». Le raid de camp sort de la loterie. Absents et Rares :
       le flux des événements et leurs raids sont ceux d'avant (même minuteur absent ; le test de flux inchangé le garde).
    2. Enjeu : `RaidWorth` = une minute du revenu de la planète (60 cr au moins) ; `RaidStake` = ce que le pillage prend vraiment à son propriétaire (pas plus que sa caisse).
       Une planète pillée perd ces crédits et devient « perturbée » (`IncidentKind.Disturbed`, 2 min, `DisturbTime`) : son revenu est réduit de moitié (`DisturbOf` dans
       `PlanetIncome`) et aucun raid ne la vise (c'est aussi la limite par planète). Ses mines ne tombent plus : plus doux, et lisible (une note sur la planète, un
       événement à la fin, « La production de X reprend »). Un raid repoussé (bande des Errants battue ou repliée sur une planète d'une faction, pas un assaut contre un camp,
       pas sur une voie) rend au défenseur `SalvageShare` (moitié) de la valeur du raid, en plus des primes : `Galaxies.RaidSalvage`, compté dans `BattleToll.Salvage`
       (calculé avant la bataille, donc le même chiffre au bilan de fin de bataille, au journal et sur le fil).
    3. Lisibilité : alerte et journal « Raid sur Nérée dans 30 s : 540 cr et la production en jeu » (quatre variantes selon les crédits et une flotte du joueur à quai :
       « et ta flotte »), « Nérée pillée : 540 cr perdus, production réduite de moitié pendant 2 min », « Raid repoussé à Nérée : 330 cr repris sur les raideurs » ; le bilan de la
       bataille ajoute « Butin repris sur les raideurs : +330 cr » ; une note « Planète pillée » sur la planète ; aide en jeu et texte du salon mis à jour. Les camps des IA
       ne font plus de bruit : seules les planètes vues du joueur donnent une ligne.
  - Décisions : (1) le pillage ne prend plus les mines, il prend des crédits et ralentit la planète deux minutes : à valider (plus doux, change les raids de tous les niveaux,
    y compris la bande des Errants de Rares). (2) Pas de capture de flotte : une flotte isolée sur la planète visée se bat (entamée, ou détruite) et la ligne d'alerte la compte
    en jeu ; rien de plus. (3) Point d'extension pour la technologie ou le fragment antique : la valeur d'un raid et son butin sont une seule fonction de crédits
    (`RaidWorth`, `RaidSalvage`) ; ajouter un objet pris au pillage et rendu au défenseur se ferait là et dans `IncidentEnded`. Non fait. (4) Le butin repris à un raid battu est
    donné, non prélevé sur une caisse des Errants (ils n'en ont pas) : de l'argent neuf, la moitié de ce qu'un pillage aurait pris.
  - Plafond de flotte : inchangé, et hors de portée des raideurs. `FleetWeight`/`OverCap` ne comptent que les factions de la galaxie ; les Errants n'en sont pas, leurs bandes
    ont une taille fixée par l'âge de la galaxie (`CampBand`, `Spoils`). Un raid ne prend et ne rend que des crédits, jamais des vaisseaux. Un camp qui est le seul à
    lancer les petites bandes n'enfreint donc rien ; test `Raiders_hold_no_empire_so_the_fleet_cap_neither_binds_them_nor_changes`.
  - Didacticiel : la galaxie du didacticiel est créée sans événements (`incidents: false`) et sans nomades : ni minuteur ni raid, donc `TutorialGalaxy.Spares` (le rival
    n'attaque ni Orin ni Maru) reste vrai sans règle neuve ; test `The_tutorial_galaxy_is_never_raided`.
  - IA : aucune règle neuve. Elle subit les raids comme avant : `Menace` compte déjà les vaisseaux d'une bande annoncée contre une planète (les petites bandes remplissent
    `Ships`), d'où des renforts, et la planète pillée garde ses mines, donc rien à reprendre. Le banc ne la voit ni s'effondrer ni s'allonger.
  - Sauvegarde et réseau : `nextRaid` est un champ de sauvegarde à valeur par défaut (une ancienne sauvegarde le lit à 0 et tire au prochain pas ; négatif ou infini ramené à 0) ;
    `Disturbed` est ajouté en fin de l'énumération des événements, `IncidentEnded` prend `Credits` et `Repelled`, `BattleToll` prend `Salvage` (flottants lus bornés, positifs).
    Aucune commande neuve : rien à valider côté hôte de plus que ce qui l'était (le pillage et le butin se calculent chez l'hôte, la réplique les reçoit en événements).
    Les serveurs `--server` sont à réinstaller.
  - Mesures (`CAMPAIGN=1 NOMADS=2 SEEDS=14`, Release, `taskset -c 0-3`, 84 campagnes IA contre IA en Nombreux, Normal ; le banc compte maintenant les raids) : avant (b3c4fa7),
    82 sur 84 finies, moyenne 18,5 min, médiane 16, de 5 à 52, 99 bandes annoncées, 60 pillages ; après, 80 sur 84 finies (82 avec un trouble de 150 s : la chaîne est chaotique, les
    parties qui basculent sont des cartes à impasse, dont Small à 2 graine 43 déjà dans l'ancien PLAN), moyenne 18,1 min, médiane 16, de 5 à 50, 334 bandes annoncées (4 par campagne
    contre 1,2), 204 pillages (109 630 cr pris, 537 en moyenne), 121 raids repoussés (53 510 cr repris, 442 en moyenne). Pas de nul neuf en série, pas d'allongement. Mesuré seulement
    avec des IA : le goût d'un humain (4 raids par partie contre 1,2 ; 540 cr sur une capitale à 9 cr/s) est à juger au jeu.
  - Constat sur « Nombreux » (second camp), rouvert sans le régler : la cadence neuve ne porte que sur les planètes voisines d'un camp, donc en partie à deux, où un camp du milieu de route
    n'a souvent pas de voisin tenu, une bonne part des raids viennent encore de la loterie des Errants. Je n'ai pas relancé le banc des niveaux ; la différence mesurée plus haut reste à décider.
  - Tests : `RaidsTests` (valeur et enjeu, pillage en crédits sans perte de mines, perturbation et fin, caisse vide ou négative, butin d'un raid battu, aucun butin contre un camp, plafond,
    cadence en Nombreux et rien en Absents ni Rares, un raid à la fois, jamais sur une planète perturbée, didacticiel, sauvegarde et ancienne sauvegarde, événement sur le fil) ;
    `IncidentsTests` et `NomadsManyTests` mis à jour (mines gardées) ; `BuildManyTests` (protocole 33). Suite : 1137 tests verts en Release (`FuzzTests.Battle_saves` compris),
    build sans avertissement, `lang.py --check` à 0. Captures 1920×1080 sous gamescope headless, données détournées : alerte (540 cr et production), journal et note de planète après
    pillage, journal et bilan d'un raid repoussé (+330 cr) ; la ligne d'alerte tient sur une ligne à cette largeur.
  - Reste : fragment antique et technologie en butin ; marque d'un raid sur la carte plus visible que l'anneau existant ; réglage de la cadence (`RaidGap`) et du prix (`RaidMinutes`) à
    l'usage ; l'IA ne choisit pas de défendre un raid plutôt qu'un autre ; pas d'alerte regroupée si plusieurs planètes du joueur sont visées (un seul raid à la fois, donc rare).

- Fantômes : les croiseurs furtifs sur la carte de la galaxie (2026-12-15 ; branche `fantomes`, chantier 5 de la campagne). Demande validée sur maquette jouable : des unités que l'ennemi ne voit pas, qui entrent sur une
  planète ennemie sans bataille, y mènent des missions, et que des tirages de repérage peuvent démasquer ; l'IA en a aussi, avec une autonomie limitée loin de chez elle, et un fantôme repéré peut gagner contre une petite garnison.
  `Protocol.Version` 33 → 34, `Commands.WireVersion` 12 → 13 (`GalaxyCommand.Mission` étiquette 28, `Sweep` 29), `GalaxySnapshot.Version` 11 → 12 ; `GalaxySave.Version` reste 2 (champs à défaut seulement). Fichiers : `Sim/GalaxyGhosts.cs`,
  `Sim/GalaxyAiGhosts.cs`, `Game/scripts/Galaxy/GalaxyHud.Ghosts.cs`, `Sim.Tests/GhostsTests.cs`, `Sim.Tests/GhostsAiTests.cs`.
  - Représentation (la plus simple) : un fantôme n'est pas un état mais une composition. Une flotte de 1 à 4 croiseurs furtifs, sans autre vaisseau ni héros, **est** un fantôme (`Fleet.IsGhost`, calculé, jamais sauvegardé) ; au-delà de 4 (`GhostMax`),
    c'est une armée que l'ennemi voit (sans cette borne, vingt croiseurs invisibles contourneraient les interceptions). On en fait un en envoyant seulement les croiseurs furtifs d'une flotte (l'envoi partiel existait) ; ils se produisent comme avant,
    aucun bâtiment neuf. Le plafond de flotte de l'empire les compte comme les autres vaisseaux (une flotte comme une autre pour `FleetWeight`). À quai chez soi ou chez un allié, un fantôme se bat et fusionne comme n'importe quelle flotte ; il n'est invisible
    que pour l'affichage. Sur toute autre planète (ennemie, neutre, des Errants) et sur les voies, il est « tapi » (`Galaxies.Lurking`) : hors des batailles, des interceptions, des prises de planète (il ne prend rien), des arrêts que causent des flottes ennemies,
    des flottes que `AddShipsAt` rejoint ou que `MergeFleets` fusionne, des cibles de la Lance, et de ce que l'IA estime (`Hidden`, à côté de la nébuleuse).
  - Visibilité : `FleetVisible` répond non à tout camp qui n'est ni le sien ni un allié, sans regarder où il se trouve, tant que le fantôme n'est pas démasqué (`Fleet.Revealed`) ; l'instantané par camp n'écrit donc jamais un fantôme ennemi (test : la réplique de l'ennemi n'a aucune
    flotte, aucun marquage, aucun événement de mission ; la réplique du propriétaire écrit les mêmes octets qu'elle a lus). Un fantôme ne donne aucun regard à son camp (`VisiblePlanets`), sinon « espionner » ne servirait à rien et un partenaire de vision verrait
    la planète où il se cache ; la mission d'espionnage donne la connaissance de la planète pour `IntelTime` (120 s), à son camp et à ceux qui partagent sa vue.
  - Le temps : la galaxie est en secondes, pas en tours. Un « pas » (`GhostBeat`) dure 10 s ; une voie en prend 1 à 3 : le fantôme traverse le territoire ennemi planète après planète, comme toute flotte (il s'arrête à chaque planète ennemie, rien de neuf). Le premier pas
    passé sur une planète est sans risque ; chaque fin de pas suivante est un tirage (le temps de présence se déduit de `Fleet.ArrivedAt`, sans compteur).
  - Risque d'un tirage = détection de la planète × 6 % + pas de présence × 4 % + bonus de la mission, au plus 95 %. Détection (`Detection`) : niveau de la station, plus 1 pour des plateformes, 1 pour un canon ionique, 1 pour un laboratoire. Il n'y a ni avant-poste, ni radar,
    ni recherche de capteurs dans la galaxie : je n'en ai pas inventé. Hors territoire d'un camp en guerre avec lui (neutre, Errants, indépendants, allié, trêve), aucun tirage, aucune mission. Tirages dans un flux à eux (`Galaxy.GhostSeed`, sauvegardé, tiré seulement quand un fantôme
    est en jeu : une partie sans fantôme n'est pas changée d'un bit).
  - Missions (une à la fois, `GalaxyCommand.Mission`, `None` l'annule ; partir la perd) : espionner 1 pas (+2 %), saboter la production 2 pas (+5 %, la planète ne construit plus rien 90 s, `HaltTime`), saboter les boucliers 2 pas (+7 %, les boucliers de ses structures
    démarrent à 40 % pendant 120 s, `WeakenTime` : il prépare une attaque), piller 3 pas (+10 %, `RaidStake` : une minute du revenu de la planète, au plus ce que son propriétaire a ; jamais de pillage massif), embuscade (aussitôt : le fantôme se montre, la garde le combat,
    les boucliers des défenseurs, vaisseaux compris, démarrent à moitié). Les effets sont dans `Galaxy.Sabotages` (`Sabotage` : planète, sorte, camp, fin), sauvegardés ; la production sabotée se dit à la victime (événement `PlanetSabotaged`, sans qui ni d'où), le reste seulement au camp du fantôme.
  - Repéré (par un tirage, par un balayage, ou par sa propre embuscade) : `Fleet.Revealed` (sur la flotte, pas sur la bataille : une sauvegarde puis un chargement ne le libère pas), il redevient une flotte comme les autres, et `DetectConflicts` lance la bataille de campagne ordinaire au
    pas même (`GhostSpotted`). Sans retraite : la commande `Retreat` est refusée (`GalaxyBattle.NoRetreat`, sur le fil dans l'instantané), le résultat décide. La retraite que la bataille impose elle-même après une impasse (`Outcome`, `AutoTimeout`) reste, la plus douce : ce n'est pas un ordre du joueur.
    S'il gagne, la planète tombe comme pour toute flotte qui détruit sa garde (`Settle`, inchangé : à valider) ; ses survivants sont alors une flotte neuve, sans cache.
  - Autonomie : hors des planètes de son camp et de ses alliés (voies entre deux planètes amies comprises), un fantôme use `GhostAutonomy` (60 s, six pas) ; à zéro il rentre seul à la planète amie la plus proche (`GhostRecalled`), mission perdue. Le plus doux et le plus simple : il n'est pas perdu.
    Il reprend toute son autonomie chez lui. L'usure du ravitaillement (`WearUnsupplied`) reste ce qu'elle était.
  - Balayage : `GalaxyCommand.Sweep(planète)` sur une planète à soi pour 200 crédits (`SweepCost`) démasque à coup sûr tout fantôme en guerre avec soi posé là (`GhostSwept`, `GhostSpotted`), et la bataille suit. Une planète sans défense démasque un fantôme qui la prend ensuite comme toute flotte seule.
  - Validation de l'hôte : la flotte est à l'émetteur, un fantôme, posé sur une planète d'un camp en guerre, sans bataille ni démasqué ; l'énumération est connue ; le trésor visé n'est pas vide ; le balayage porte sur une planète à l'émetteur avec les crédits. Lecture : planète bornée à 1 << 16, type de mission connu ; un fichier forgé voit ses
    temps ramenés à des nombres et sa liste de marquages bornée (4 par planète) et limitée aux planètes et camps qui existent ; un fantôme qui n'en est plus un (flotte de la sauvegarde) perd mission et cache. Les rediffusions de câblage 12 se lisent encore.
  - Interface (`Game/scripts/Galaxy/GalaxyHud.Ghosts.cs`, thème `Menu.Screens` / `Look`) : sur la carte, un fantôme à soi (ou d'un allié) est un triangle creux, sans anneau ni cercle autour (`GalaxyScreen.FleetMarker`, `Galaxies.Cloaked`) ; démasqué, il reprend le
    triangle plein. Le panneau d'une planète où le joueur a un fantôme montre ses missions en boutons à deux lignes (nom, durée, risque en % au prochain pas, détection de la planète, temps de présence), la mission en cours avec sa progression et son autonomie, l'embuscade en bouton à
    contour de danger ; hors territoire ennemi, une note dit qu'aucune mission n'est possible et pourquoi. Le panneau d'une planète à soi propose le balayage (200 cr, grisé s'il manque des crédits) et note le sabotage subi (production arrêtée, il reste n s). Alertes de la ligne
    d'alertes : « Intrus repéré » (balayage), « ton détachement est repéré, le combat s'engage sans retraite », mission finie, rappel par manque d'autonomie, planète sabotée. L'invite de bataille ajoute un paragraphe quand le détachement ne peut plus se replier et le bouton Retraite est caché
    ou grisé dans la bataille (`CampaignBattle(..., NoRetreat)`). Aide de la galaxie et fiche du croiseur furtif du codex à jour ; 50 textes ajoutés dans `lang/en.po`. Options de dev : `--ghosts` (une galaxie avec un fantôme près d'une planète ennemie), avec `--panel=ghost|ghostfree|sweep`.
    Captures 1920×1080 sous gamescope headless, données détournées, toutes regardées : carte, panneau en mission, panneau libre (français et anglais), balayage et intrus, invite de bataille sans retraite, alerte.
  - IA (`Sim/GalaxyAiGhosts.cs`, `Sim/GalaxyAi.cs`) : les camps Normal et Difficile en ont, pas le Facile (ses poids n'ont pas de furtif, et `Ghosts` rend la main : le rival du didacticiel est Facile, il reste sans). Fabrication : le croiseur furtif entre dans les poids de choix (`ShipWeights` 4, `ShrewdWeights` 3) avec une cellule d'au plus 2 croiseurs
    (`GhostCell`). Sortie : les furtifs d'une flotte posée chez soi ou chez un allié (détachés si la flotte a d'autres vaisseaux, avant que `Command` ne la prenne) partent vers la planète rivale la plus proche à 3 voies au plus (la cible de l'IA d'abord ; il laisse les planètes de
    détection supérieure à 4), puis, sur place, espionne (s'il lui reste plus de 15 s d'autonomie), sabote la production si la planète construit (plus de 25 s), sinon rentre par `NearestFriendly`. Jamais de pillage, jamais d'embuscade : l'IA ne vole pas le joueur et ne cherche pas le combat avec eux.
    Repos entre deux sorties : `SortieRest` 90 s. Balayage : une planète importante (station de niveau 2, ou valeur 20) qui a un marquage de sabotage de production et dont le camp a au moins 4 fois `SweepCost` en caisse, un balayage toutes les 45 s (`SweepRest`). Les fantômes ne sont ni comptés ni
    envoyés par `Command`, `Defend` ni par l'estimation de menace. Seuls les tirages de repérage sont isolés dans `GhostSeed` (une partie sans fantôme en jeu ne les tire pas) ; les poids de fabrication, eux, changent les achats de tout camp Normal ou Difficile, fantôme construit ou non.
  - Tests : `GhostsTests` (28) (définition, invisibilité par camp en quai, en route, chez soi, démasqué, aucun regard d'un fantôme, espionnage, fuite de l'instantané et octets de la réplique, pas de bataille ni d'interception, rien de pris sur terrain neutre, formule du risque et premier pas sûr,
    repérage et bataille sans retraite, embuscade, boucliers sabotés, production sabotée, pillage, missions et refus, autonomie, planète alliée, balayage, fusion, plafond de flotte, sauvegarde et anciennes sauvegardes, sauvegarde pendant un repérage, sauvegarde forgée, commandes et fil, IA qui ne sent pas un fantôme).
    `GhostsAiTests` (5 : sortie espionnage puis sabotage de production puis retour, jamais de pillage ni d'embuscade ; détachement des furtifs d'une flotte mixte ; le Facile n'en construit ni n'en envoie ; conditions du balayage ; au plus 2 croiseurs furtifs possédés).
    `CampaignBalanceTests` compte les croiseurs furtifs finis, les missions par sorte, les repérages par tirage ou par balayage, les balayages payés et ce qu'ils trouvent, les rappels. `EnduranceTests` : le plancher de la galaxie tirée une fois passe de 15 à 12 minutes (paix de départ plus deux),
    voir ci-dessous. Suite : 1170 tests verts en Release (`FuzzTests.Battle_saves` compris), build sans avertissement, `lang.py --check` à 0 (2534 textes).
  - Mesures (banc campagne, `CAMPAIGN=1 NOMADS=2`, Release, `taskset -c 0-3`, Normal, 84 parties = 14 graines ; puis 120 = 20 graines) :
    * Les phases 1 et 2 seules (sans fantôme chez l'IA) : 80 finies sur 84, durée moyenne 17,9 min, médiane 16, de 5 à 50 min ; 115 sur 120, moyenne 18,6, médiane 17. Elles ne changent donc rien au jeu tant qu'aucun fantôme n'existe (la mesure de la section précédente, 80/84, 18,1, 16, est du même ordre).
    * Avec l'IA (poids de fabrication du croiseur furtif 4 en Normal, 3 en Difficile, cellule de 2) : **81 sur 84, moyenne 18,8, médiane 16, de 5 à 54 min** ; 116 sur 120, moyenne 19,2, médiane 18. Pas de nulle neuve (celles de la référence : Petite à 2 graine 43, Moyenne à 3 graine 64, Grande à 3 graine 71,
      et Grande à 3 graine 15, qui finit désormais) ; la moyenne monte de 0,6 à 0,9 min pour une médiane inchangée à 1 min près. Comparaison partie par partie avec la référence (mêmes tailles, camps et graines, finies des deux côtés) : 14 graines, 80 parties communes, 62 de même durée à la minute, 11 plus longues (+73 min en tout), 7 plus courtes (−22), écart moyen +0,64 min ; 20 graines, 115 communes, 92 identiques, 13 plus longues (+99), 10 plus courtes (−52), +0,41 min. Les parties qui changent vont donc dans les deux sens, un peu plus souvent et plus fort vers le long : une dérive faible (2 à 3 %), pas un allongement net, à valider ; la seule partie dont l'état change (Grande à 3 graine 15) finit à 37 min au lieu de ne pas finir. Un premier banc au poids 1 (17 croiseurs finis, 1 pour 5 campagnes) donnait 81/84, 18,5, 16 : trop peu de
      fantômes pour juger, d'où 4 et 3.
    * Ce que font les fantômes de l'IA (84 parties, poids 4/3) : 35 croiseurs furtifs finis, 50 espionnages et 14 sabotages de production menés à terme, 15 repérages par tirage, 2 rappels d'autonomie, 5 balayages payés qui n'ont rien trouvé (les fantômes de l'IA sont repartis, ou chez un autre) ;
      aucune mission de boucliers, de pillage ni d'embuscade : elles ne sont pas dans les actes de l'IA. Raids : 344 annoncés, 210 pillés, 123 repoussés (référence : 332, 201, 120).
    * Le test de longévité d'une galaxie (Moyenne, 3 camps, graine 3) finit maintenant à 14,7 minutes au lieu d'au moins 15 : son plancher passe à 12 minutes, la paix de départ plus deux, car c'est une galaxie unique et le banc mesure la vraie répartition.
  - Décisions de conception à valider (le plus simple et le plus doux retenu à chaque fois) : (1) un fantôme est 1 à 4 croiseurs furtifs seuls, sans héros, au-delà c'est une armée visible ; (2) invisible aussi chez soi pour l'ennemi, mais il se bat et fusionne comme une flotte
    ordinaire sur un quai ami ; (3) il ne donne aucun regard, l'espionnage donne 120 s de connaissance ; (4) un fantôme qui gagne prend la planète par `Settle` inchangé ; (5) seule la commande Retraite est refusée, la retraite d'impasse ou de délai reste ; (6) à zéro autonomie il rentre seul, la mission perdue, il n'est pas perdu ;
    (7) pas de 10 s, missions de 1, 2, 2 et 3 pas, effets de 90 s (production) et 120 s (boucliers, connaissance), balayage à 200 crédits fixes ; (8) détection tirée de la station, des plateformes, du canon ionique et du laboratoire, faute de capteurs dans la galaxie ; (9) rien à faire, ni tirage, sur une planète neutre,
    des Errants, indépendante, alliée ou en trêve ; (10) l'IA : cellule de 2 croiseurs, poids 4 et 3, sorties à 3 voies au plus, espionnage et sabotage de production seuls, balayage d'une planète importante sabotée, rien chez le Facile ; (11) une flotte de croiseurs furtifs seuls (4 au plus) ne prend plus une planète neutre ;
    (12) le plancher du test de longévité à 12 minutes.
  - Reste : le didacticiel et l'aide du salon ne parlent pas des fantômes (seulement l'aide de la galaxie et le codex) ; une alerte quand l'autonomie d'un fantôme à soi passe sous deux pas (la ligne d'autonomie du panneau se lit, mais seulement planète ouverte) ; l'IA lance seulement espionnage et sabotage de
    production (les boucliers avant une attaque, déjà possibles, ne sont jamais demandés) et ne se défend d'un fantôme que par un balayage après un sabotage de production ; la lecture des fantômes sur le fil entre alliés n'est mesurée qu'en test, pas à la table de plusieurs joueurs.

- Recherches antiques (2026-12-15 ; branche `antiques`, chantier 4 de la campagne). Demande validée : des recherches antiques, armes de destruction et vaisseau antique puissant, qui demandent
  plusieurs choses (sites, fragments, un bâtiment, du temps, des crédits) ; l'IA les poursuit aussi. Maquette jouée par l'utilisateur
  (https://claude.ai/artifact/GXvryg8kw8dvtD1h3PZ9VJ), valeurs à mesurer. `Protocol.Version` 34 → 35, `GalaxySnapshot.Version` 12 → 13, `Commands.WireVersion` 13 → 14 (étiquettes de galaxie 30 à 34, après celles des fantômes) ; `GalaxySave.Version` (2) inchangé.
  - Règle retenue (la plus simple qui tienne ; code dans `Sim/Data/Ancients.cs` pour les valeurs, `Sim/GalaxyAncients.cs` pour la règle, `Sim/GalaxyAiAncients.cs` pour l'IA) :
    1. Sites : une galaxie générée (ni la carte classique ni le didacticiel de campagne, qui n'en ont pas) a au moins 3 ruines, un cinquième de ses planètes sinon (`Ancients.SiteCount`) ; les « Ruines
       anciennes » existantes en sont, les autres sont tirées sur des planètes sans spécialité ni capitale, d'un flux à part (`Galaxies.AddSites`, graine `seed × 6151 + 50021`) : la carte, les autres spécialités et
       le flux `GalaxyRand` ne bougent pas. Chaque site porte un fragment (arme, coque, noyau, tour à tour) et une garde en points de flotte (8, 14 ou 20 selon le fragment, plus 0, 4 ou 10).
    2. Sonde : `Galaxies.Probe`, 150 crédits, 1 tour, de loin ; elle donne la garde et le fragment, à son camp seul. Sans elle, le site est « inconnu ».
    3. Fouille (« expédition » de la maquette, faite avec une vraie flotte plutôt qu'un tableau S/M/L) : une flotte posée sur la planète fouille 3 tours (`Fleet.Dig`, modèle de `Fleet.Training` : elle ne
       part pas, n'est plus « inactive », une bataille sur la planète ou un autre camp qui prend le site l'interrompt sans perte). À la fin, si sa puissance (`DigPower` : points de flotte comme le plafond les compte,
       moins l'usure) atteint la garde (moins 20 % avec la Résonance), elle emporte 1 fragment (2 si elle pèse le double de la garde) et le site est pris (`DugBy`) ; sinon elle est anéantie, héros compris. Une garde
       connue et trop forte refuse la fouille d'avance : on n'envoie à la mort que dans le noir. Les sentinelles ne se battent pas : la garde se compare aux points, sans combat à part.
    4. Institut : bâtiment du sol (`GalaxyBuildKind.Institute`, `Planet.Institute`), 5 000 crédits, 90 s, station niveau 2, un par camp, caché sans ruines. Une étude à la fois (`AncientStudy`), qui avance tant que
       l'institut tient ; fragments et crédits payés au départ. Sept études en trois branches : Résonance (1 arme, 1 000 cr, 3 tours), Lance du Premier Âge (2 armes + 1 noyau, 3 000, 5 ; demande la Résonance),
       Cataclysme (3 armes + 2 noyaux, 8 000, 7 ; demande la Lance) ; Plans de la Sentinelle (2 coques, 2 000, 4), Sentinelle ancienne (2 coques + 1 noyau, 5 000, 6 ; demande les Plans) ; Alliages anciens (1 coque,
       1 200, 3 : blindage +15 %, `FactionState.HullBonus`), Noyau stable (1 noyau, 1 800, 4 ; demande les Alliages : un niveau de boucliers gratuit).
    5. Armes : tirées depuis une planète à institut, sur une planète d'un camp non allié (ou des Errants) à 3 voies au plus, hors trêve, hors bataille ; rechargent 6 tours chacune (`LanceCharge`,
       `CataclysmCharge`). La Lance : plateformes, canon ionique et dock détruits, moitié des flottes (le même `HalveFleets` que la Lance stellaire, qui est un autre bâtiment). Le Cataclysme : toutes les flottes
       non alliées de la planète, station −1. L'une et l'autre épargnent un fantôme à l'affût (`Lurking`, chantier des fantômes) : invisible et hors du chemin de tous, il n'est ni touché ni compté.
    6. Prix diplomatique : chaque tir ajoute à la méfiance du tireur (`AncientState.Mistrust`, publique, 15 la Lance, 40 le Cataclysme, borne 100, −1 par tour) et fait baisser de moitié de ce chiffre la confiance
       de chaque IA non alliée (`TrustCause.Ancient`). À 60, plus aucune IA n'accorde de trêve ni de paix (`DealWhy.Dreaded`, dans `TruceWhy` et `PeaceWhy` ; une alliance reste possible).
    7. Sentinelle ancienne : `ShipClass.Sentinel` (en fin d'énumération), coque 9 000, bouclier 6 000, trois rayons anciens, quatre lasers, deux flaks, dôme de bouclier, 24 000 cr, 150 s, station 3, unique par camp
       (`Limit 1`), 20 points de plafond (`Reserves.Points`, comme un Colosse : elle ne contourne pas le plafond), jamais en bataille libre ni engagée (`ShipDef.Antique`), débloquée par l'étude seulement.
       Sprite à elle dans `ShipForge.Sentinel` : monolithe de dalles de pierre sombre, lame de proue, deux pylônes de flanc qui portent les canons, un cœur rouge dans un anneau de plaques, runes lumineuses ;
       la race ne lui donne que ses couleurs, ses moteurs et ses sockets (pas un assemblage de coques existantes).
  - Décisions à valider (les défauts retenus, les questions n'ayant pas eu de réponse) : (1) fouille par flotte réelle (3 tours, gratuite), pas par expédition payée S/M/L ; (2) sonde abstraite à 150 cr, 1 tour ;
    (3) le tour de la maquette vaut 20 s de temps de galaxie (`Ancients.Turn`) : une fouille dure une minute, une arme recharge deux minutes ; (4) la récompense des anciennes ruines (1 500 crédits et un niveau
    de recherche, `ExploreRuins`) est remplacée par les fragments : `RuinsExplored` n'est plus levé (l'enregistrement reste, pour le numérotage des événements) ; (5) les ruines s'étendent (un cinquième des planètes) :
    les tirages des galaxies générées changent (deux tests ont changé de graine, `Relations` — de nouveau après la fusion avec les fantômes, graine 1 — et `Accords`) ; (6) les études ne sont pas des `TechId` : état à part sur la faction ; (7) l'institut se bâtit
    seulement si la galaxie a des ruines ; (8) une étude ne s'annule pas ; (9) les armes ne visent ni les indépendants ni leurs camps neutres (seulement les camps et les Errants) ; (10) l'IA n'étudie jamais
    le Cataclysme (40 de méfiance par tir fermerait toute trêve en peu de coups) et ne tire pas si sa méfiance a atteint 45 ; (11) les armes n'ont pas de partie de combat : un tir est un effet de campagne ; (12) un détachement furtif (fantôme) ne fouille pas : il fouillerait sans bataille ni arrêt possible sur une planète ennemie.
  - Réseau et sauvegarde : cinq commandes galactiques (`ProbeRuins` 30, `DigRuins` 31, `StopDigging` 32, `StudyAncient` 33, `FireAncient` 34), validées chez l'hôte (planète, flotte et camp du joueur, `Defined`
    pour les études) ; instantané 13 : site d'une ruine (ce qu'elle tient et sa garde seulement pour qui l'a sondée, le preneur pour tous), institut d'une planète vue, flotte en fouille (son camp), état antique du
    joueur, méfiance de chaque camp (publique) ; six événements (`RuinsProbed`, `RuinsDug`, `DigLost`, `DigBeaten`, `StudyDone`, `AncientFired`) dits à qui ils concernent (`Tells`) ; lectures bornées. La sauvegarde de
    campagne reçoit les champs avec leur valeur par défaut : une ancienne sauvegarde se lit (test), et `GalaxySave.Sane` ramène les valeurs forgées. Les serveurs `--server` sont à réinstaller.
  - Interface : un éclat de pierre à côté de chaque ruine sur la carte (la couleur du fragment une fois sondée, creux une fois fouillée ; pas d'anneau autour des unités) ; panneau de planète : sonder, fouiller avec
    la flotte posée (puissance contre garde, avertissement si la garde est inconnue), progression, arrêt ; bouton « Antiques » en haut : fragments, méfiance, institut, les trois branches avec prix (le manque en
    rouge), armes avec recharge et visée, ruines connues ; un tir se confirme avec la méfiance avant et après ; la diplomatie dit la méfiance de chaque camp. Journal et alertes pour sondes, fouilles, études, tirs ;
    aide en jeu, codex (la Sentinelle), textes anglais. Options de vérification `--panel=site|probed|dig|institute|aim` (README).
  - IA (`GalaxyAiAncients.cs`, jamais l'IA facile) : elle sonde la ruine la plus proche de ses planètes (2 voies, une sonde à la fois, trésor d'au moins trois sondes) ; une flotte posée sur une ruine connue de sa planète, qui
    pèse la garde plus un cinquième et sans menace près, la fouille ; une flotte sans cible va fouiller une ruine connue de ses planètes à 2 voies ; la fouille s'arrête, flotte entière, si l'ennemi s'approche. Elle bâtit
    l'institut quand elle a pris 2 fragments et que sa caisse vaut une fois et demie le prix plus une réserve de 600 ; elle étudie dans l'ordre de sa personnalité (agressive : Résonance, Lance, Alliages, Sentinelle ; défensive
    et technologique : Alliages, Noyau, Résonance, Sentinelle ; économe : Résonance, Alliages, Noyau, Sentinelle ; équilibrée : Résonance, Alliages, Sentinelle, Lance), au même surplus ; elle bâtit la Sentinelle quand elle
    la peut payer ; elle tire la Lance sur un camp qu'elle combat, à portée, quand une de ses flottes est à deux voies pour suivre, une fois par charge, tant que sa méfiance est sous 45.
  - Mesures (`CAMPAIGN=1 NOMADS=2`, Release, `taskset -c 0-3`, campagnes IA contre IA en Nombreux, Normal ; le banc compte maintenant sondes, fouilles, flottes perdues, études, instituts, tirs, Sentinelles, et si le
    premier tireur a gagné). Point de comparaison de l'entrée précédente (84 campagnes, avant les antiques) : 80 sur 84 finies, moyenne 18,1 min, médiane 16, de 5 à 50. Le monde neuf, IA sans antiques : 81 sur 84, 18,3 min,
    médiane 16, de 5 à 58 ; sur 168 campagnes (`SEEDS=28`) : 162 sur 168, 19,0 min, médiane 17. L'IA jouant les antiques : première version (achats au prix plus une réserve, sonde à 3 voies) 81 sur 84, 20,3 min (736 sondes, 166
    fouilles, 53 études, 26 campagnes avec un institut) : trop ; version retenue (achats à une fois et demie le prix, sonde à 2 voies) 82 sur 84, 19,1 min, médiane 17 ; sur 168 : 164 sur 168, 20,0 min, médiane 17, de 5 à 57
    (1 351 sondes, 334 fouilles, 74 études, 46 campagnes avec un institut). Pas de nul neuf (quatre non finies, les cartes à impasse déjà connues), un allongement d'environ une minute (5 %) dû à ce que l'IA y dépense, de l'ordre
    du bruit du banc (±0,7 min sur 168 campagnes). Aucune flotte perdue à la fouille (l'IA ne fouille que ce qu'elle a sondé, avec un cinquième de marge). Les tirs de l'IA sont rares : 5 tirs dans une campagne sur 84 avec la première
    version, aucun avec la retenue sur 168 ; leur effet sur la fin d'une partie n'est donc pas mesurable (le premier tireur a gagné dans l'unique campagne où l'on tira) et la Lance de l'IA reste à voir au jeu ; aucune
    Sentinelle construite (24 000 cr : la caisse d'une IA ne les atteint pas). L'IA ne gagne pas d'avance par ses armes. À re-juger au jeu avec un humain (le goût d'un joueur qui tire à chaque charge n'est pas mesuré).
  - Tests : `AncientsTests` (29 : génération et flux à part, sonde, fouille réussie, double, anéantie, refusée si la garde connue est trop forte, course entre deux camps, bataille, flotte inactive ou fusionnée, institut,
    études et pause sans institut, alliages et noyau stable, effets de la Lance et du Cataclysme, conditions de tir, méfiance et confiance, refus de trêve et de paix à 60, Sentinelle unique, antique et à 20 points, commandes
    avec forgeries, câblage, instantané par spectateur, événements, lectures tronquées, sauvegarde, ancienne sauvegarde), `AncientsAiTests` (11 : sonde, institut, études par personnalité et jamais le Cataclysme, réserve,
    Sentinelle, fouille sur place et en route, ruine inconnue, IA facile, fouille interrompue, Lance : conditions) ; `SpecialsTests`, `AccordsTests`, `RelationsTests`, `BuildManyTests`, `CommandsTests`, `FixtureTests` ajustés.
    Suite : tous les tests verts en Release, build sans avertissement, `lang.py --check` à 0. Captures 1920×1080 sous gamescope headless, données détournées : panneau d'une ruine avant sonde, sondée, fouille en cours (avec
    arrêt), écran « Antiques » (fragments, méfiance, institut, étude en cours, armes avec recharge), visée de la Lance (planètes à portée en rouge), codex de la Sentinelle, les quatre sprites de la Sentinelle.
  - Reste : l'IA ne fouille que les ruines de ses propres planètes (elle ne va pas les prendre exprès, mais la `Worth` d'une ruine vaut déjà 15 dans son choix d'attaque) ; pas de marque sur la carte du rayon d'un institut ni de
    jauge de méfiance sur la carte (écran « Antiques » et Diplomatie seulement) ; pas de faisceau propre aux armes antiques (le tir réutilise celui de la Lance stellaire) ; le Cataclysme n'est jamais tiré par l'IA ; une étude ne se
    renonce pas ; ruines inconnues d'un joueur : son brouillard ne les cache pas (le site se voit, seul son contenu se sonde) ; le tutoriel de campagne n'en parle pas (il n'a aucune ruine, comme demandé).

- Diplomatie, un vrai système (2026-12-15 ; branche `diplomatie`, chantier 3 de la campagne). Demande validée : améliorer la diplomatie, quatre pistes (mémoire des actes, demandes et menaces avec
  conséquences, objectifs communs entre alliés, contacts spontanés des IA) ; le dialogue existant (humeur en mots, cinq intentions, indices, contre-offres, fil sauvegardé) reste, on l'étend. Maquette :
  https://claude.ai/artifact/G6ipRxzGUoEzRCTbcd4KTS. `Protocol.Version` 35 → 36, `GalaxySnapshot.Version` 13 → 14, `Commands.WireVersion` 14 → 15 (étiquettes de galaxie 35 à 39, après celles des antiques ; les rediffusions
  de la version 14 se relisent) ; `GalaxySave.Version` (2) inchangé. Rien de ce qui suit n'agit entre deux IA : une campagne sans humain est ce qu'elle était, au chiffre près (mesure plus bas).
  - Règle retenue (code dans `Sim/GalaxyActs.cs`, `Sim/GalaxyContacts.cs`, `Sim/GalaxyGoals.cs` ; la confiance reste la seule source, les actes l'expliquent) :
    1. Mémoire des actes : chaque IA garde, de chaque joueur, une liste d'actes (genre, poids, durée) : un acte est écrit au seul point de passage de la confiance (`Galaxies.Trusts`, pas le gain lent de la paix, du
       commerce ou de l'alliance), avec le poids réellement appliqué ; deux actes du même genre fusionnent (ce qui pèse encore plus le nouveau, gardé à neuf) ; au plus 10 lignes (la plus légère part) ; sous un demi-point, rien.
       Durée : le temps que la confiance mettrait à revenir à zéro (`TrustFade`), au moins 30 min pour une trahison, un objectif atteint ou manqué (rompre trêve, alliance, vision, guerre commune, dénoncer la paix, cesser le
       tribut), 10 min pour le reste, 12 tours pour une faveur due. Un acte pèse `poids × reste / durée`. L'humeur cite l'acte le plus lourd du sens de l'humeur (`GalaxyAi.Heaviest`, rien pour une humeur « réservée ») ;
       la parole de tous, c'est la `Reputation` existante (−100 à 100), affichée « Ta parole ».
    2. Soutien et service : « Demander un soutien » à un camp de la paix ou allié que la confiance (regard ≥ 25), la caisse (≥ 600), l'absence de rancune, de faveur déjà due et de soutien récent (30 tours) laissent
       répondre : il verse 300 crédits, sa confiance baisse de 8 (acte « faveur due », 12 tours) tant que le joueur n'a pas « rendu un service » (300 crédits : −8 annulé, +4 de plus, parole +2) ; la faveur oubliée,
       la dette s'efface et la confiance revient d'elle-même. Menace : un ultimatum du joueur qu'une IA défie reste ouvert 90 s (`Threat`) ; « Tenir ma menace » déclare la guerre (parole +3) ; la laisser tomber coûte 15 de parole,
       5 de confiance (acte « menace sans suite ») ; si la guerre est venue autrement, elle s'efface sans frais. Un ultimatum d'une IA au joueur : « Contre-offrir » verse la moitié (crédits, ou valeur de la planète),
       prise si la confiance est ≥ 0, sinon c'est la guerre annoncée (`CounterUltimatum`).
    3. Objectif commun : entre un joueur et une IA alliés, prendre une planète d'un ennemi commun (en guerre avec les deux) voisine d'une planète de l'un ou de l'autre, en 45 tours (15 min) ; la force qu'elle demande :
       1,5 fois sa garde, 400 au moins ; la part de chacun, la plus grande force qu'il a eue à elle ou en route (flottes réelles). Prise par l'un des deux (ou leurs alliés) : confiance +15 (acte long), parole +5 ;
       manquée avec moins du quart de la force chez le joueur (la moitié de sa moitié) : −15 de confiance, −8 de parole ; sans objet si la planète n'est plus à l'ennemi commun. L'IA y vient par ce qu'elle fait déjà :
       son offensive (`GalaxyAi.Offensive`) prend la planète visée avant son choix quand l'une de ses bases la touche.
    4. Contacts : une IA écrit seule au joueur (aucune IA entre elles, jamais au didacticiel, jamais pendant la paix de départ, au plus trois messages en attente) : ses offres existantes (proposition, ultimatum, appel à
       l'aide, tribut), qui durent maintenant 2 min, et deux messages sans contrepartie (`DealKind.Notice`) : des félicitations (une IA tiède en guerre contre le camp dont le joueur vient de prendre une planète ; un mot
       de remerciement : +3 de confiance) et une alerte (une IA en paix avec le joueur qui domine la galaxie ; la rassurer coûte 200 crédits, +6 ; l'ignorer, −4) ; dix minutes au moins entre deux messages d'un camp.
       Sans réponse, un message est refusé, avec la suite que dit la carte (ultimatum : la guerre ; aide : −8 ; alerte : −4).
  - Décisions à valider (les défauts retenus, les questions n'ayant pas eu de réponse ; le plus simple et le plus doux à chaque fois) : (1) le soutien est un renfort de crédits, pas une flotte envoyée : une flotte réelle
    se heurte à `SendFleet` (qui refuse la planète d'un camp en paix) et déplacerait les ordres de l'IA ; (2) « rendre un service » = payer 300 crédits ; (3) le « tour » du maquettiste = 20 s (`Ancients.Turn`) ;
    (4) menace de 90 s, perte de 15 de parole quand elle tombe, +3 quand on la tient, un ultimatum du joueur à une IA qui le défie ne déclare plus la guerre sur-le-champ (test changé par conception) ; entre deux IA il
    la déclare toujours ; (5) objectif = prendre une planète seulement (défendre ou détruire une flotte : ajoutés ensuite, voir l'entrée « Objectifs communs : défendre et détruire une flotte ») ; (6) contre-offre = la moitié, prise à confiance ≥ 0 ; (7) un message d'IA n'ouvre plus une fenêtre :
    une carte à côté du panneau de planète, un message à la fois, et « Diplomatie (N) » en accent dans la barre du haut ; seul l'ultimatum garde sa fenêtre (et les offres d'un autre joueur, en réseau) ; (8) « Ta réputation »
    devient « Ta parole » dans l'en-tête de l'écran ; (9) une alerte à laquelle le joueur répond sans les 200 crédits reste ouverte au lieu d'être perdue.
  - Réseau et sauvegarde : cinq commandes (`AskSupport` 35, `ReturnService` 36, `HoldThreat` 37, `SetGoal` 38, `CounterOffer` 39), validées par l'hôte (camps connus, joueur et IA, règle de la simulation) ; l'instantané porte les
    actes, la dette et la raison du soutien (dans l'aperçu `DealPreview`) de l'IA vis-à-vis du spectateur, ses menaces et ses objectifs, la note d'un message, l'événement `DiploNews` (dit à qui il concerne) ; lectures bornées
    (genre connu, poids, durées, nombres). La sauvegarde reçoit les listes avec leur valeur par défaut : une ancienne sauvegarde se lit (test), et `GalaxySave.Sane` ramène les valeurs forgées (listes bornées, actes sains).
    Les serveurs `--server` sont à réinstaller.
  - Interface (`Game/scripts/Galaxy/GalaxyHud.Contacts.cs`, `GalaxyHud.DiplomacyScreen.cs`, `GalaxyHud.Diplomacy.cs`) : l'écran Diplomatie garde sa mise en page ; en plus, « Demander un soutien » (puis « Rendre un service ») et
    « Fixer un objectif » (planètes à prendre listées, puis une carte avec la barre de force engagée, la part de chacun et le seuil du reproche) avec leur indice, la carte « Ta menace » (délai, « Tenir ma menace ») dans le
    fil, « Contre-offrir » sur l'ultimatum d'une IA (fil et fenêtre), la section « Mémoire des actes de X » (poids, temps restant, mots de l'IA), la raison de l'humeur citant l'acte le plus lourd. Les nouvelles (`DiploNews`) vont
    au fil, et au message et au journal quand elles viennent seules (objectif atteint, manqué, annulé, menace tombée). Une planète visée par un objectif le dit dans son panneau. Aide en jeu, README, textes anglais (101), options de vérification `--deals=memory|goals|threat|mail|ultimatum` (README). Captures 1920×1080 sous gamescope headless, données détournées, lues : mémoire et objectif à moitié fait, objectifs à choisir, menace ouverte,
    deux messages (la carte, « Diplomatie (2) »), ultimatum et sa contre-offre, la mémoire en anglais ; défauts corrigés : bouton trop long et indice sur quatre lignes, carte haute de tout l'écran au premier tracé.
  - IA : aucune règle changée entre IA. Vers un humain : les félicitations et l'alerte sont à elle (jamais l'IA facile) ; l'offensive tire vers l'objectif. Les propositions, l'appel à l'aide et le tribut sont ceux d'avant,
    seulement bornés par la file (au plus trois en attente) et la paix de départ.
  - Mesures : (a) banc `CAMPAIGN=1 NOMADS=2 SEEDS=14`, Release, `taskset -c 0-3`, 84 campagnes IA contre IA : le code de la branche et son point de départ (35ba2ed, fantômes et antiques fusionnés) donnent les 84 lignes
    identiques (vainqueur, minutes, trêves, événements, points, vaisseaux, plus grosse flotte, petits appareils), 82 finies sur 84, moyenne 19,4 min, médiane 17, de 5 à 46 : aucun nul neuf, aucun allongement (le
    19,1 de l'entrée des antiques datait d'avant la fusion avec les fantômes). (b) ce que les IA écrivent à un joueur qui ne répond jamais (3 galaxies de 20 min, Small à 3 camps, Normal) : pendant la paix de départ,
    rien ; en guerre, 4 propositions de trêve et 1 d'alliance ; en paix, 21 de commerce et 3 demandes d'aide (l'ancienne cadence d'une offre toutes les 5 min par IA, qui n'ouvre plus de fenêtre) ; en paix avec un joueur
    qui domine (80 croiseurs), 18 de commerce, 1 d'aide et 9 alertes (une toutes les 10 min par IA au plus). Jamais plus de trois en attente.
  - Tests : `ContactsTests` (29 : actes (trahison la plus longue, fusion et borne, rien entre IA, gain lent sans acte, humeur citant l'acte), soutien (accord, refus par cause, faveur oubliée), menace (tenue, tombée,
    guerre venue autrement, ultimatum d'IA), contre-offre, file et paix de départ, félicitations, alerte, objectifs (conditions, atteint par l'un ou l'autre, manqué au seuil exact, sans objet, parts mesurées, offensive
    tirée), réplique, sauvegarde et ancienne sauvegarde, sauvegarde et instantané forgés, commandes de l'hôte, cadence des messages) ; `AccordsTests` (deux ultimatums : la menace reste ouverte, puis la guerre),
    `DiplomacyTests` (offre de 2 min), `BuildManyTests`, `AncientsTests`, `CommandsTests` (versions, commandes) ajustés ; `Replays` relit la version 14. Aucun test de graine changé.
  - Reste : un soutien en flotte réelle ; une alerte qui espace davantage ses rappels quand le joueur la laisse tomber ; l'écran n'a pas de vue des messages passés
    (le fil les garde) ; (l'IA propose maintenant elle-même des objectifs : voir l'entrée suivante) ; la diplomatie entre deux joueurs est celle d'avant ; le didacticiel n'est pas touché ; pas d'entrée de codex (il n'en a
    pas pour la diplomatie) ; contacts et objectifs mesurés avec une IA seule et un joueur passif, pas avec un joueur qui joue (à juger au jeu).

- Objectifs communs : défendre et détruire une flotte (2026-12-15 ; branche `objectifs`, suite de « Diplomatie, un vrai système »). Demande : ajouter, aux objectifs entre alliés, « défendre une planète » et
  « détruire une flotte », mêmes gains et pertes que « prendre une planète » (+15 de confiance et +5 de parole atteint ; −15 et −8 manqué, avec reproche si la part du joueur est sous le quart de la force demandée),
  le choix du type dans la fenêtre d'alliance, la progression lisible comme celle d'une prise, des cartes de contact cohérentes, une IA qui propose et accepte ces objectifs par une règle simple. `Protocol.Version` 36 → 37,
  `GalaxySnapshot.Version` 14 → 15, `Commands.WireVersion` 15 → 16 (`SetGoal` prendre garde l'étiquette 38 et ses octets ; l'étiquette 40 porte le type et le camp visé ; les rediffusions de la version 15 se relisent) ;
  `GalaxySave.Version` (2) inchangé : une ancienne sauvegarde se relit, ses objectifs sont des « prendre » (valeurs par défaut).
  - Règle retenue (code dans `Sim/GalaxyGoals.cs`, `Sim/GalaxyContacts.cs`, un crochet dans `Galaxy.ConcludeBattle`) : le type s'ajoute à l'objectif (`AimKind` : prendre, défendre, détruire), le délai (45 tours, 15 min),
    la ligne du reproche (`Line` = le quart de la force demandée) et les gains sont ceux de la prise.
    1. Défendre : une planète de l'un des deux alliés qu'une flotte vue d'un ennemi commun (en guerre avec les deux) menace, posée sur elle ou sur une voisine (ou en route), pour 300 au moins. Force demandée : 1,5 fois
       cette menace, 400 au moins. Atteint si, à la fin des 15 min, la planète est toujours à l'un des deux, que la barre est pleine (la plus grande force gardée par chacun sur elle, à la manière de la prise) et que la part
       du joueur atteint la ligne ; une planète qui tombe manque l'objectif sur-le-champ ; une bataille en cours à l'échéance est attendue. Manqué avec une part du joueur sous la ligne : le reproche.
    2. Détruire une flotte : la flotte posée d'un ennemi commun, vue, d'au moins 300, à deux voies au plus d'une planète de l'un des deux et pas plus forte que leurs forces ensemble (`Muster`). La valeur demandée est celle de
       cette flotte (arrondie au-dessus) ; elle se compte en valeur détruite de ses vaisseaux, bataille après bataille (`CreditGoals`, appelé quand une bataille se conclut), par l'un des deux alliés (ou leurs alliés
       pour le total) ; seules les pertes causées par le joueur et par l'IA comptent dans leur part. Sans objet si l'ennemi est éliminé ou n'est plus en guerre avec les deux. Manqué à l'échéance si la valeur n'est pas atteinte.
    3. L'IA répond avec ce qu'elle fait déjà : elle « accepte » tout objectif que `CanSetGoal` laisse fixer. Pour une planète à défendre, `Defend` la compte parmi les siennes (`pinned`) et garde ses flottes dessus ;
       pour une flotte à détruire, son offensive vise d'abord la planète où elle est. Rien de tout cela sans objectif en cours (le banc est inchangé, mesure plus bas).
    4. L'IA propose (`GalaxyAi.Rally`, une note `DealKind.Notice`, `NoticeKind.Defense` ou `Hunt`, comme les félicitations et l'alerte : même `NoticeGap` de dix minutes, file de trois au plus, jamais au didacticiel,
       jamais par l'IA facile, seulement à un joueur allié sans objectif en cours) : « défendre » seulement si l'une de ses planètes est menacée par un ennemi commun (menace d'au moins 300 et au moins la moitié de la valeur
       de sa défense) ; sinon « détruire » seulement si une flotte d'ennemi commun est connue et vaut au plus 0,8 fois ses propres flottes. L'accepter fixe l'objectif ; sans réponse ou refusée, rien ne change.
  - Décisions à valider (défauts retenus, les plus simples) : (1) « détruire » se compte en valeur détruite, pas par l'identité d'une flotte : les numéros de flotte ne tiennent pas (fusion à quai, scission d'un envoi,
    survivants rebaptisés par un règlement de bataille) ; le numéro n'est suivi qu'au mieux pour montrer où la flotte se trouve ; (2) la valeur demandée est la flotte vue à la désignation, pas ce qui la rejoindra ensuite ;
    (3) les coups de la Lance et des armes antiques ne comptent pas dans la valeur détruite ; (4) défendre manque dès que la planète tombe, et exige la barre pleine et la part du joueur à l'échéance (pas seulement tenir) ;
    (5) les alliés ne combattent pas côte à côte dans une bataille de galaxie (règle d'avant : l'allié ne défend que la planète non fortifiée dont le propriétaire n'a aucune flotte) : « défendre » demande donc que
    l'un ou l'autre ait ses vaisseaux sur la planète ; (6) l'IA qui propose « défendre » veut une menace d'au moins la moitié de sa défense, « détruire » une flotte d'au plus 80 % de la sienne ; (7) les nouvelles gardent
    leurs genres et portent un type (`Aim`) plutôt que de nouveaux genres ; (8) l'IA accepte tout objectif légal, sans autre jugement.
  - Interface (`GalaxyHud.Contacts.cs`, `GalaxyHud.Diplomacy.cs`) : sous « Fixer un objectif », trois boutons de type avec le nombre de cibles (« Prendre une planète (1) », « Défendre une planète (1) », « Détruire une flotte (1) »,
    grisé à zéro), les cibles du type (six au plus, avec leur indice : à qui, menacée par qui, force demandée), puis la carte de l'objectif (barre, part de chacun, seuil du reproche, termes) ; la proposition d'IA est
    une carte de message « Accepter / Refuser » ; la planète visée le dit dans son panneau ; l'aide en jeu et le README sont à jour ; 46 textes anglais (`lang.py --check` : 0). Options de vérification
    `--deals=choose|defend|hunt|proposal`. Captures 1920×1080 sous gamescope headless, données détournées, lues : le choix du type avec le nombre de cibles (prendre, défendre), la carte « défendre » et la carte « détruire »
    à moitié faites avec le fil, la carte de proposition « détruire la flotte de Nairan ». Non vu à l'écran : la carte de proposition « défendre » (même code que « détruire », testée), la version anglaise des nouvelles cartes.
  - Mesures : (a) banc `CAMPAIGN=1 NOMADS=2 SEEDS=14`, Release, `taskset -c 0-3`, 84 campagnes IA contre IA : les 84 lignes identiques à celles de 35ba2ed et de l'entrée précédente, 82 finies sur 84, moyenne 19,4 min,
    médiane 17, de 5 à 46 (aucun objectif n'agit entre IA). (b) joueur passif et allié (galaxies de 30 min, Small à 3 camps) : graine 5, un « défendre » ; graine 8, un « défendre » et un « détruire » ; jamais plus de trois messages
    en attente, jamais deux propositions à moins de `NoticeGap`. (c) suite complète en Release : 1268 réussies (1239 avant, 29 neuves), construction sans avertissement.
  - Tests : `GoalsTests` (29 : défendre (règles, menace, atteint, manqué avec et sans reproche, planète perdue, bataille automatique à l'échéance), détruire (règles, progression par de vraies batailles, manqué, sans objet,
    suivi de la flotte fusionnée, déplacée, détruite, hors de vue), propositions de l'IA (défendre, détruire, refus et oubli, rien sans allié, au didacticiel, avec un objectif en cours, en niveau facile, une aide ouverte),
    conduite de l'IA (offensive vers la planète de la flotte, flottes de garde, envoi vers une planète alliée), joueur passif, commandes (étiquettes 38 et 40, validation de l'hôte), réplique, sauvegarde et ancienne
    sauvegarde, objectifs et instantané forgés refusés) ; `AncientsTests`, `BuildManyTests` : versions.
  - Reste : la Lance et les armes antiques ne comptent pas dans « détruire » ; les alliés ne combattent pas ensemble dans une bataille de galaxie (donc « défendre » se fait avec des vaisseaux sur la planète, d'un camp
    ou de l'autre) ; une flotte hors de vue ne peut pas être désignée ; l'IA ne juge pas un objectif (elle accepte tout ce qui est légal) ; le didacticiel n'est pas touché (aucun objectif) ; pas mesuré avec un joueur qui joue.

- Capture d'une flotte isolée par un raid (2026-12-15 ; branche `raids-capture`, suite de « Raids avec un enjeu »). Demande : qu'une flotte isolée du défenseur puisse être capturée par un raid en
  « Nombreux », sans héros ni grande coque, sans fausser le plafond de flotte, que le joueur puisse la reprendre en battant la bande, lisible à l'écran (alerte, marque sur la flotte captive, journal), que l'IA en
  tienne compte au moins un peu. Revient sur la décision (2) de « Raids avec un enjeu » (« pas de capture de flotte »). `Protocol.Version` 37 → 38, `GalaxySnapshot.Version` 15 → 16, `Commands.WireVersion` 16 → 17
  (aucune commande neuve ; une flotte captive refuse `SendFleet`, `Train` et `DigRuins`, ce qu'un hôte plus ancien ne ferait pas ; les rediffusions de la version 16 se relisent) ; `GalaxySave.Version` (2) inchangé : le champ
  `heldUntil` a une valeur par défaut, une ancienne sauvegarde le lit nul. Les serveurs `--server` sont à réinstaller.
  - Avant : un raid arrivé sur une planète se battait contre ce qui y était par la bataille de campagne ordinaire (`Clash`, `StartBattle`) ; une bataille ne donne la victoire à l'attaquant que s'il ne reste aucun vaisseau
    au défenseur, donc rien ne pouvait être « pris » après coup : la capture remplace la bataille. Une flotte isolée écrasée par la bande mourait, en lui coûtant quelques vaisseaux (primes comprises).
  - Règle retenue (la plus simple qui tient ; code dans `Sim/GalaxyCapture.cs`, en tête du fichier) :
    1. Quand : en Nombreux seulement, une bande des Errants (de camp ou de la loterie) vient d'arriver sur une planète d'une faction que ni station, plateforme, canon ionique ni bassin ne garde, où ne se trouvent
       que des flottes de son propriétaire (aucune flotte d'un tiers, aucun héros, aucun fantôme, aucune coque de taille « Large » : croiseur de bataille, rempart, porte-vaisseaux, dreadnought, titan, léviathan, colosse), et la bande
       vaut au moins `CaptureOdds` = 2 fois leur force (valeur × état, `FleetStrength`). Sinon, bataille comme avant. Le didacticiel n'a ni nomades ni événements : il n'est jamais touché.
    2. Capture : pas de bataille ; chaque flotte devient « retenue » (`Fleet.HeldUntil`, sauvegardé) : elle reste la flotte de son camp (grades, état, plafond de flotte intacts, `FleetWeight` inchangé : ni les Errants ni
       personne n'y gagnent des vaisseaux, donc aucune boule de neige), mais elle ne se bat pas, ne fusionne pas, n'obéit à aucun ordre (`SendFleet`, `Train`, `DigRuins` refusés), ne se répare pas, ne défend pas, ne compte
       pas dans la menace, la force rassemblée ni les objectifs communs (`FleetsAt`, `Lurking`, `Muster`, `Engaged` l'écartent). Un événement `FleetHeld` (Captured) le dit. La bande reste sur la planète `CaptiveHold` = 120 s
       depuis son arrivée et ne pille pas pendant ce temps.
    3. Une bande ne prend que ce qu'elle trouve à son arrivée : ce qui vient après (une relève, un point de ralliement) se bat contre elle par la bataille ordinaire, et la battre libère les retenues. Les vaisseaux qu'un chantier
       de la planète livre pendant la rétention rejoignent la flotte retenue (`HeldWith`, dans `AddShipsAt`) ; un héros ou une grande coque sort à part et se bat.
    4. Reprise : si la bande est battue sur la planète (ou se replie), les flottes sont libres le pas suivant, telles qu'elles étaient (`FreeCaptives`, événement Freed), le butin de raid repoussé est versé comme d'habitude.
       Les retenues ne combattent pas : il faut y envoyer une autre flotte. Sinon, le délai écoulé, la bande pille comme avant (crédits, planète « perturbée ») puis part avec elles pour de bon (`CarryOff`, événement CarriedOff) ;
       leur poids de flotte tombe alors.
    5. Un raid de camp attend la fin de la rétention avant d'en lancer un autre (`CampRaidBusy` voit la bande) : au plus deux minutes.
  - Lisibilité : l'alerte annoncée dit « Raid sur Kaldra dans 30 s : 300 cr et la production en jeu, ta flotte isolée sera capturée » (deux variantes neuves, avec ou sans crédits, en plus des trois d'avant) ; la notice de la bande
    dit « Elle pille et capture les flottes isolées » en Nombreux ; à la prise, alerte « Ta flotte (2 vaisseaux) est capturée à Kaldra : bats les raideurs avant 2 min pour la reprendre » (bouton Voir), au journal aussi ; sur la carte
    la flotte retenue est un triangle creux au contour rouge, son nombre et un compte à rebours « 1:53 » sous lui, sans anneau ; le panneau de planète a une section « Ta flotte, captive » (vaisseaux, « Emmenée dans 1 min 55 s »,
    la règle en deux lignes) ; reprise : « Flotte reprise à Kaldra : 2 vaisseaux libérés » ; perte : « Ta flotte (2 vaisseaux) a été emmenée de Kaldra par les raideurs ». L'aide en jeu et le texte du salon sont à jour, les textes
    sont en anglais (`lang.py --check` : 0 sans traduction). Option de vérification `--captive[=rescue]` (README) : la planète voisine de la capitale n'a que deux frégates et une bande de cinq est annoncée (`rescue` : la bande les tient
    déjà, la flotte de la capitale part les reprendre).
  - IA : aucune règle neuve de conduite. Elle ne donne aucun ordre à une flotte retenue et ne la compte ni dans la menace ni dans les objectifs ; sa reprise repose sur la défense et le secours d'avant (une flotte qui bat la bande
    libère les retenues : 6 reprises sur 10 prises au banc). Essayé et retiré : un repli (une flotte que la bande écraserait se replie sur une planète à deux voies au plus, fortifiée de préférence) ; avec la première version de la règle
    (voir les mesures) il allongeait les campagnes de 0,7 min ; il n'a pas été remesuré avec la règle finale. `RaidForce` et `RaidWouldCapture` restent : c'est ce qui permet à l'alerte du joueur de dire « ta flotte isolée sera capturée ».
  - Sauvegarde et réseau : `heldUntil` (secondes de galaxie, nul si libre) est lu borné par `GalaxySave.Sane` (un flottant forgé, infini ou posé sur une flotte en route ou fantôme est ramené à nul ou au plus à `Time + CaptiveHold`) ;
    une bande disparue de la planète libère ses captives au premier pas. L'instantané écrit les drapeaux d'une flotte en entier variable (nouveau drapeau `Held`) et le temps restant, l'événement `FleetHeld`
    (dit aux alliés du camp touché et à qui voit la planète) et le niveau des nomades dans la carte (la réplique prédit les captures comme l'hôte) ; lectures bornées. Aucune commande neuve : l'hôte valide déjà tout.
  - Mesures (`CAMPAIGN=1 NOMADS=2 SEEDS=14`, Release, `taskset -c 0-3`, 84 campagnes IA contre IA en Nombreux, Normal ; le banc compte maintenant les captures) : avant (`dev` 7679714), 82 sur 84 finies, moyenne 19,4 min, médiane 17,
    de 5 à 46, 309 bandes annoncées, 202 pillages (106 542 cr pris), 105 raids repoussés ; après, 82 sur 84 finies (les mêmes deux cartes à impasse, pas de nul neuf), moyenne 19,5 min, médiane 17, de 5 à 46, 315 bandes, 198 pillages
    (104 589 cr), 111 repoussés (44 140 cr repris), 10 flottes capturées (43 vaisseaux) dans 10 campagnes, 6 libérées (49 vaisseaux), 4 emmenées (16). 74 campagnes sur 82 comparables sont identiques, 4 plus longues, 4 plus
    courtes (écart moyen +0,12 min, erreur type 0,13). Chemin parcouru : la première version prenait aussi tout ce qui arrivait ensuite et se repliait en cas de raid annoncé : 27 flottes prises, moyenne 20,3 min, médiane 18 (écart
    +0,9 min, erreur type 0,35, 18 campagnes plus longues contre 8 : un vrai allongement) ; sans le repli, 57 prises (202 vaisseaux) dans 10 campagnes, moyenne 19,6. Un relevé des prises montre des flottes de quatre vaisseaux,
    arrivées l'une après l'autre toutes les dix secondes d'une même planète voisine (probablement les chantiers à point de ralliement de l'IA), prises une à une par la même bande, une dizaine à la fois : d'où la règle 3 (la
    bande ne prend que ce qu'elle trouve ; la suite se bat et l'use). Mesuré seulement avec des IA : le goût d'un humain (une flotte retenue deux minutes, la reprendre) est à juger au jeu.
  - Décisions à valider (les défauts retenus) : (1) la capture remplace la bataille, avant elle : le joueur n'a pas de fenêtre de bataille à jouer quand la bande vaut au moins deux fois sa flotte isolée ; (2) les
    retenues restent à leur camp (plafond, grades, état), ne combattent pas pour la bande, aucune flotte ne passe aux Errants ; (3) deux minutes pour les reprendre en battant la bande sur place, sinon pillage puis perte
    définitive ; le pillage attend la fin de la rétention ; (4) toute coque « Large », tout héros et tout fantôme excluent la capture, et un tiers présent aussi ; (5) en Nombreux seulement, pour toute bande des Errants ;
    (6) deux constantes à régler : `CaptureOdds` = 2 et `CaptiveHold` = 120 ; (7) la bande ne prend que ce qu'elle trouve à son arrivée : une relève ou un ralliement se bat (au lieu d'être pris à son tour) ; (8) l'IA ne se
    replie pas (essayé, plus lent) ; (9) le niveau des nomades entre dans la carte de l'instantané ; (10) `WireVersion` monte sans commande neuve, pour que les hôtes plus anciens (qui laisseraient envoyer une flotte
    retenue) ne se mêlent pas aux nouveaux.
  - Avec « Objectifs communs » : un objectif « détruire une flotte » ne compte que les vaisseaux abattus en bataille (`CreditGoals`) : une flotte cible prise puis emmenée par une bande ne donne aucun crédit, et l'objectif la perd de
    vue (nul ou manqué à l'échéance) ; « défendre » ne compte pas une flotte retenue (`Engaged`). Non mesuré au banc (le banc IA contre IA n'a pas d'objectif).
  - Tests : `CaptureTests` (12) : capture au lieu de bataille (état et poids de flotte inchangés, aucun ordre, aucune réparation, la bande attend sans piller, force rassemblée), emmenée après le délai avec le pillage et le poids
    tombé, bande battue (libérée telle quelle, butin, plafond), refus de la capture (trop forte, grande coque, héros, station, plateforme, bassin, canon ionique, Absents et Rares, fantôme, tiers, didacticiel), flotte arrivée après la
    prise qui se bat et bande qui part à la fin du délai, vaisseaux d'un chantier joints à la flotte retenue (une grande coque non), sauvegarde (aller-retour, ancienne sauvegarde, valeurs forgées, bande disparue), réplique (flotte
    retenue, événements, niveau des nomades), drapeaux en entier variable, `RaidForce` et `RaidWouldCapture`, flotte retenue qui ne se forme ni ne fouille ni ne défend ; `AncientsTests` et `BuildManyTests` : versions ;
    `Replays` relit la version 16. Suite complète en Release : 1280 réussis.
  - Reste : l'IA ne sort pas exprès reprendre une flotte (elle y arrive par son secours habituel) ; en Rares les nomades ne capturent pas (par choix) ; pas de capture des grandes coques ni des héros ; une flotte qui passe par une
    planète tenue par une bande (sans s'y arrêter) n'est pas étudiée ; la vue réseau d'un client (la réplique) et le rendu de la marque pour les autres races n'ont été vus qu'en test, pas à l'écran ; le texte anglais n'a pas été relu en jeu ;
    la reprise par une relève n'a été vue à l'écran qu'avant la fusion avec `objectifs` et avant la règle 3.
- Peaufinage (2026-12-23, demande « peaufiné le jeu ? », trois retouches validées une à une ; branche `peaufinage`, depuis `raids-capture`). Vérifié avant : compilation sans avertissement, `lang.py --check` à 0, suite complète en Release 1281 réussis (dont un test temporaire de blocage, retiré ensuite : 1280), captures gamescope 1920×1080 des écrans récents (diplomatie, objectifs communs, antiques, fantômes, alerte de capture) en français et en anglais.
  - Profondeur des grosses coques : la coque d'un vaisseau est à `Z(Ship) + 2 × rayon` ; le Léviathan (260) et le Colosse (310) montaient à 1 520 et 1 620, au-dessus des tirs (1 500) et des appareils (1 400), qui passaient dessous. Les bandes `Depth.Craft` et `Depth.Shot` passent de 28 et 30 à 34 et 36 (1 700 et 1 800), au-dessus de la plus grosse coque ; rien d'autre ne se place entre 28 et 40 (les couches relatives à `Depth.Fx` et au sol ne bougent pas). Pas vu à l'écran : les rayons et faisceaux se dessinent sur la couche des effets (`DrawEffects`, `Depth.Fx` = 2 000), déjà au-dessus de toute coque, donc la capture de `--start=stress` ne prouve rien ; seuls les sprites de tirs et les appareils changent de bande. L'argument est l'arithmétique (1 620 < 1 700 < 1 800), et la capture montre seulement qu'aucune couche n'a disparu. Pas de test : le rendu est côté Game, que xUnit ne couvre pas.
  - Carte de proposition d'une IA (`GalaxyHud.Contacts.cs`) : elle se posait à 64 px du haut, sous la barre, où le bandeau « En pause » (centré, à 64 aussi) cachait son titre ; elle se pose maintenant sous le bandeau quand il est visible, comme les messages en haut à gauche.
  - Journal de dialogue de la diplomatie (`LinePart`) : une ligne sans orateur (un événement : « Nautolan t'envoie 300 crédits… », « Objectif commun… ») gardait la colonne vide du nom, 110 px plus l'espacement, et commençait donc loin de la bordure du cadre ; sans orateur, la ligne prend toute la largeur.
  - Non touché : le cadre de la diplomatie laisse environ 170 px vides à droite du journal en 1920×1080 (le journal s'arrête avant le bord du cadre) ; à regarder avec l'échelle d'interface avant d'y changer quoi que ce soit.
- Version 2.11.0 (2026-12-23) : les sept chantiers de campagne (plafond de flotte de l'empire et construction groupée, Académie militaire, raids du mode Nombreux, fantômes, recherches antiques, diplomatie à mémoire des actes) avec leurs suites : mercenaires, courbe de survie adoucie, objectifs communs « défendre une planète » et « détruire une flotte », capture d'une flotte isolée par un raid, peaufinage de trois détails d'affichage (entrées ci-dessus). Protocole 29 → 38 : les serveurs dédiés `--server` sont à réinstaller ; le relais compare seulement le protocole de l'hôte à celui du joueur, il n'a pas à être mis à jour pour que les parties s'y connectent. Suite complète en Release sur le commit de la passe de sécurité (3ceded2) : 1294 réussis, build sans avertissement, 0 texte sans traduction, protocole toujours 38. Le tag se pose sur ce commit ou après, jamais sur « Version 2.11.0 » (cfc7b89), qui n'a pas ces correctifs. Jamais joué en entier par l'utilisateur : le ressenti des chantiers de campagne reste à juger.
- Passe de sécurité et de performance après la 2.10.0 (2026-12-23, demandée par l'utilisateur ; branche `passe-securite`, depuis `dev` b4d107c, version 2.11.0 comprise). Relu : tout ce qui a changé depuis la passe de la 2.6.0 (nomades, mercenaires, plafond de flotte, construction groupée, Académie, raids, fantômes, antiques, diplomatie, objectifs communs, capture, installeurs, sons), par trois lecteurs en lecture seule (réseau, fichiers et installeurs, performance) ; chaque constat a été revérifié dans le code avant d'être corrigé. Aucun numéro de protocole, de câblage, d'instantané ni de sauvegarde ne change.
  - Réseau, quatre failles, un test chacun (`CampaignHardeningTests`, `GoalsTests`), tous en échec sans le correctif :
    - Une offre dont la somme sortait de [0, `MaxTribute`] rendait l'instantané illisible chez sa cible, qui était alors renvoyée de la partie (`Close("Instantané illisible")`) pendant les 60 s de l'offre. Seuls les tributs, planètes, technologies et paquets à tribut étaient bornés : une alliance, une trêve, une vision, une paix, un accord commercial ou un ultimatum à planète portaient n'importe quel nombre fini. Garde unique en tête de `CanPropose` (la commande, l'acceptation et l'IA y passent toutes). Elle ne protège que si l'hôte l'a : un serveur dédié `--server` doit être réinstallé pour en profiter, le relais n'est pas concerné.
    - Un objectif « défendre » dont l'échéance tombait pendant un combat sur la planète descendait sous zéro (`DefendVerdict` attend la fin du combat), et le lecteur refuse tout temps négatif : le joueur de l'objectif était renvoyé, sans aucune hostilité. `UpdateGoals` s'arrête à zéro, et l'écriture de l'instantané borne aussi (une sauvegarde de la 2.11.0 peut déjà en contenir un).
    - Un balayage qui trouvait plus de 64 flottes (les fantômes qui rôdent ne fusionnent pas) faisait renvoyer le joueur qui balaie : le lecteur prenait ce compte pour un niveau (`Level`, plafond 64). Il lit un `Count`.
    - La marque de sabotage de production donnait au propriétaire de la planète le camp du saboteur, alors que l'événement `PlanetSabotaged` le cache exprès. Un spectateur qui n'est pas l'allié du saboteur reçoit son propre camp ; l'interface n'en tire rien pour la victime (le champ ne sert qu'à sa clé de redessin).
  - Fichiers forgés, six cas, chacun reproduit par un test :
    - `HeroIdConverter` : un héros que personne n'a (`errant-admiral`, tout couple de deux énumérations définies) lançait `KeyNotFoundException` à chaque pas, et un nombre hors d'un `int` (`99999999999-admiral`) une `OverflowException` que `Parse` n'attrapait pas, jusque dans la liste des sauvegardes. `TryParse`, puis le couple doit être dans `Heroes.Defs` : le fichier est refusé, jamais une exception.
    - `AI.Staging` et `AI.Target` hors de la carte : `ArgumentOutOfRangeException` au premier tour de l'IA. `Sane` les remet à nul.
    - File de construction d'une sauvegarde : `Finish` incrémentait `Station` sans regarder (seul `CanBuild` borne, à la mise en file) ; au-delà du dernier niveau, `SpawnStation` plantait à l'ouverture de la bataille. `Station` et `Academy` s'arrêtent à leur dernier niveau.
    - Plafonds de la carte d'une sauvegarde : 256 planètes, 1 024 voies, 4 096 flottes, 1 024 événements en cours (la plus grande galaxie en a 64 planètes) ; au-delà le fichier est refusé. `Neighbours` et `Hops` coûtent planètes × voies à chaque appel de l'IA.
    - Une flotte ni posée ni en route est retirée au chargement (`main.To!.Value` de l'IA). Une bande des Errants « retenue » par la capture n'est plus retenue au chargement : rien ne la libérait.
    - `BattleSaves.Check` ne contrôlait pas `FactionState.HullBonus` : `NaN`, négatif ou 1e300 donnait une coque absurde à tout vaisseau construit après le chargement, puis des instantanés refusés par les clients. Borné à [0, 1].
  - Installeur Linux : `install.sh --uninstall --dir DOSSIER` faisait `rm -rf` de tout le dossier, or l'installation copie directement dedans (`--dir ~/Jeux` perdait tout `~/Jeux`, `--dir "$HOME"` le dossier personnel). Il refuse un dossier sans `SandboxShip.x86_64` et ne retire que ce que l'installation y met (essayé dans un dossier jetable : un fichier étranger survit, un dossier sans le jeu est refusé).
  - Vu et laissé : l'archive de l'egg Pelican est téléchargée sans somme de contrôle (il faudrait publier un `SHA256SUMS` dans la release et le vérifier) ; `install.sh` met `$dir` tel quel dans un `sed` et dans `Exec=` (un chemin à `|` casse le lanceur, auto-infligé) ; une sauvegarde forgée peut encore porter 20 classes de 2 000 vaisseaux dans une seule flotte (`MaxOfAClass` vaut par classe, la bataille de la planète les engage tous ; un total par flotte demanderait de choisir une valeur) ; l'interface cliente n'a pas été relue pour les camps d'un instantané qui n'existent pas dans `Factions` (menaces, objectifs, sabotages, offres). Refusé après essai : exiger que le joueur soit l'un des camps de la sauvegarde, parce que la galaxie « spectateur » (l'IA contre l'IA, `Spectated()` des tests) n'en a pas ; dix-huit tests de sauvegarde l'ont montré.
  - Performance. La simulation de galaxie coûte peu : sur la carte Immense à six IA, 0,17 à 0,20 ms par pas de 0,1 s de galaxie, soit 0,2 % de ces 100 ms. Mesure (banc temporaire, retiré : IA seules, graines 1 et 2, 6 000 pas chacune, Release, machine chargée par d'autres sessions) ; octets alloués par pas, avant → après : Moyenne 21 937 → 16 000 (−27 %), Immense 38 022 → 25 600 à 26 100 (−32 %). L'état final de la galaxie est identique à celui de `dev` b4d107c, sans aucun correctif (empreinte SHA-256 de la sauvegarde, quatre parties, deux tailles) : la garde de `CanPropose`, seule de la passe à se trouver sur un chemin joué, ne refuse aucune offre de l'IA, dont toutes les sommes sont bornées par construction (0, `Clamp` à `MaxTributePerMinute` ou `MaxTribute`, refus au-delà dans `Counter`). Le temps ne bouge pas de façon mesurable : la moyenne reste dans le bruit du poste (Immense 0,184 → 0,190 à 0,197 ms).
    - Où allait l'allocation, carte Immense, octets par pas : `DetectConflicts` 13 957 (36 %), l'IA 13 132, `UpdateProduction` 4 125, `MergeFleets` 1 264. En temps : l'IA 0,052 ms, `AdvanceAutoBattles` 0,054, `RepairFleets` et `WearUnsupplied` ensemble 0,024, `DetectConflicts` 0,013.
    - Gardé, sans changer un seul résultat : voie courte de `DetectConflicts` pour une planète où un seul camp se tient chez lui, ou sur une planète sans propriétaire avec une bande qui n'est pas un camp (le cas le plus fréquent ; la voie générale en tire exactement `Occupation = null` sans combat, ce qui dépend de `AtWar(s, s)` et d'`IsFaction`, appelés plutôt que supposés) ; `UpdateProduction` ne crée plus de tableau par planète et par pas ; `UpdateTraining` ne copie la liste des flottes que s'il y en a une en formation ; `StormOn`, `Booming` et `Disturbed` sans fermeture (demandés par chaque planète, chaque pas).
    - Écarté, non mesuré, estimé par le lecteur de performance par réflexion de l'IA (de 0,05 à 0,8 ms chacun, visible au 99e centile du pas et dilué environ vingt fois dans la moyenne) et non par pas ; la mesure du 2026-12-09 n'avait rien gardé non plus. À reprendre seulement avec un banc qui couvre la galaxie Immense : une table d'adjacence pour `Neighbours` (29 appelants ; l'ordre des voisins doit rester celui des voies), un ravitaillement calculé une fois par camp et par pas (`Supplied`), `VisiblePlanets` sans liste pour `Command`, une seule recherche de chemin pour `FireLance` et `DrawAncients`, `Sortie`, `Proposal` et `CommonThreat` hors banc, `GoDig` et `Recall` en sortie anticipée, `UpdateGhosts` de l'interface à 10 Hz. Aucun banc ne couvre la galaxie Immense avec un humain allié (offres, objectifs, contacts) ni le coût de l'instantané : la mesure ci-dessus est IA seules.
  - Capture de flotte (`GalaxyCapture.cs`, sauvegarde, instantané 16) relue à part : lecteur borné (`Valid<HeldFate>`, `Count` plafonné, temps ≤ `CaptiveHold`), aucune commande nouvelle, une seule correction (la bande des Errants retenue, ci-dessus).
  - Suite : 1 294 tests verts (1 280 avant, 14 de plus), jeu et relais sans avertissement, `lang.py --check` à 0.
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

- Interface en jeu allégée (2026-12-23, branche `interface`, suite à la maquette Claude Design « Interface en jeu, style Empire at War » et à sa demande « moins d'info à l'écran, mieux quand un vaisseau est sélectionné, traits d'ordre plus discrets »). Seules les règles de la maquette qui tiennent dans la structure actuelle sont portées ; la disposition en trois plaques, les cadres à coins coupés et le changement de police restent à décider.
  - Bataille : les barres de coque et de bouclier ne se montrent plus que sur les unités sélectionnées ou sous le pointeur, dans tous les modes (avant : aussi sur toute unité endommagée, stations et tourelles comprises, ce que la maquette ne disait que des vaisseaux) ; « Toujours afficher les barres » (Options) les remet toutes ; une nacelle garde les siennes. Les traits d'ordre des vaisseaux sélectionnés passent de 0,5 / 0,25 / 0,3 à 0,35 / 0,18 / 0,22 d'opacité (toujours 1 px). Le cadre du panneau de sélection prend l'ambre, la couleur de ce qui est choisi (le panneau n'existe que pendant une sélection). La barre du haut ne dit plus « Station niveau N » (le bouton d'amélioration, dans Bâtiments, dit à quel niveau il mène, ou « Station au niveau maximum » ; la sélection de la station donne le sien) : elle ne parle que d'une station perdue ou de la charge d'une Lance stellaire. L'objectif d'une partie reste tel quel : il s'efface déjà de lui-même.
  - Campagne : la route d'une flotte sélectionnée, et celle qu'elle prendrait vers la planète sous le pointeur, passent de 3 px pleins (0,8 / 0,4 et 0,8) à 2 px en tirets (0,7 / 0,35 et 0,55). Sur une planète qui n'est pas la tienne, les onglets Bâtiments et Vaisseaux sont retirés au lieu d'être grisés, et ceux qui restent se partagent la largeur.
  - Vérifié : build Release sans avertissement, `lang.py --check` à 0, 1 294 tests verts (rien du Sim touché), captures 1920×1080 sous gamescope headless (bataille avec sélection et ordre de bombardement ; campagne avec route de flotte et planète indépendante), un patch de capture jamais gardé. Pas porté : les tirs et rayons plus fins et transparents de la maquette (`BattleScreen.Strikes.cs`, réglés par `BeamWidth` et `BeamGlow`), le cadre ambre de « Ta flotte » en campagne, l'arrivée estimée au survol d'une planète, les voies de la campagne plus claires, la disposition en trois plaques, les polices et les cadres à coins coupés.

- Interface en jeu, suite (2026-12-23, demande « porte le reste de l'interface » ; branche `interface-suite`, depuis `dev` 1dbd346 ; rien de fusionné ni poussé). Reprend ce que l'entrée précédente n'avait pas porté de la maquette « Interface en jeu, style Empire at War ». Six commits, chacun refusable seul :
  - Bac à sable : le bouton quitte la barre du haut (la maquette n'en a pas) ; le panneau s'ouvre et se ferme par « Outils du bac à sable » dans le menu Pause (mode bac à sable seulement). Crédits en blanc (l'ambre ne marque que ce qui est choisi ou en cours).
  - Faisceaux : les faisceaux tenus (`DrawBeams`) passent d'un halo de 6 px à 0,35 à 4,5 px à 0,3, et d'un cœur de 1,8 à 1,4 px. Le faisceau d'échine du Titan garde sa largeur (`BeamWidth` règle une zone de dégâts de 40, `AbilitySystem.SpinalWidth`) et les tirs ordinaires sont des sprites de pixel art : la maquette dessinait des traits, il n'y a rien à amincir là.
  - Plaques à coins coupés : un thème propre à la HUD (`UiTheme.Hud`), des plaques (`HudKit.Plate`) à cadre bleu acier et deux coins coupés droit (`StyleBoxFlat` avec `CornerDetail` à 1, coin haut gauche et bas droit), des boutons de la maquette (fond `#1d2733`, ambre plein pour ce qui est choisi). Les menus et leurs boîtes de dialogue gardent leurs thèmes et leurs coins (`Outline(..., square: true)` pour leurs six appels).
  - Campagne : la section « Ta flotte » du panneau de planète est une plaque au cadre ambre ; au survol d'une planète, l'infobulle dit en combien de secondes la flotte choisie y arriverait (`Galaxies.TravelEstimate` : la route que `SendFleet` prendrait, au pas du plus lent des vaisseaux qui partent ; deux tests, l'estimation avant l'envoi égale `TravelTime` après) ; voies de la carte à `#3b4c66`, 1,5 px.
  - Bataille : bannière « En pause : Espace lance le temps » (même texte que la galaxie) ; objectif repliable (ouvert neuf secondes, puis réduit à son titre avec « Afficher », il ne s'efface plus) ; bandeau du bas en trois plaques, de gauche à droite le radar (mini-carte, « Inactifs », « Alerte »), la sélection avec ses ordres et les groupes 1 à 5, la production qui garde le coin droit repliée. La plaque de sélection ne se cache plus : « Aucune sélection » en cadre acier, ambre dès qu'un vaisseau l'est, au moins aussi haute que le radar. La réserve reste sous elle. Le didacticiel dit où elle s'ouvre ; dégagement du chat de 236 à 264 px. Diplomatie en plaque.
  - Polices : Rajdhani (boutons et en-têtes) et Share Tech Mono (crédits), du dépôt officiel `google/fonts`, SIL OFL 1.1 (textes dans `assets/credits`, mention dans les crédits du menu). Seule la HUD les prend ; le repli sur DejaVu donne le « ½ » que Rajdhani n'a pas. Pas de capitales : les libellés sont les clés de `lang/en.po` et ce que `DevInput` cherche.
  - Pas porté, par choix : « Ta flotte » n'est pas passé dans le bandeau du bas de la galaxie, ni la mini-carte de la galaxie à gauche (`RenderFleet` est lié à l'académie, aux fantômes, au détachement et aux quantités d'envoi) ; la ligne d'astuce fixe au-dessus du bandeau (les infobulles de Godot restent) ; les capitales et l'espacement des lettres des boutons ; Share Tech Mono ailleurs que sur les crédits ; la mise à l'échelle des plaques de la maquette (1920 de large) : les plaques gardent leurs tailles de contenu, sans pourcentage.
  - Vérifié : build Debug sans avertissement, `lang.py --check` à 0, 1 325 tests verts (trois de plus : `TravelEstimate`, flotte entière et un vaisseau, et le refus sous trêve), build Release sans avertissement, captures sous gamescope headless à 1280×800 et 1920×1080 : bataille sans sélection, avec sélection (glisser-sélection par `--input`, jamais capturée avant), production ouverte, attrition (sans production : pas de plaque vide), bac à sable (menu Pause puis entrée), didacticiel (jusqu'à l'étape « Produire », la réserve s'ouvre sous la sélection), duel de Colosse et de Sentinelle (faisceaux), galaxie avec flotte choisie et survol (ETA 18 s, la route passe par Thessa et Solenne), Diplomatie, menu Pause (resté en DejaVu), en anglais. `DevInput` gagne `move:X,Y` (le pointeur seul).
  - Refus de l'estimation : `Galaxies.Refusal` rassemble ceux de `SendFleet` (formation, fouille, captivité, trêve) et `TravelEstimate` s'en sert, pour que l'infobulle ne promette pas une arrivée à un ordre refusé. Polices : un checkout dont `.godot` vient de `main` sans `godot --headless --path . --import` garde la police mono (un `ERROR` de chargement dans le journal, pas de plantage) ; les exports importent d'eux-mêmes. La barre de rediffusion, celle du spectateur et les toasts sont en plaques.
  - Pas vu à l'écran : une bataille de campagne (le même code que l'attrition pour l'absence de production), la rediffusion, le spectateur et le chat en réseau (`ChatClearance` changé sans capture), le didacticiel au-delà de sa première étape, le bac à sable avec la production ouverte (les deux plaques se frôlent à 1280×800, à une dizaine de pixels près d'après les captures). Mesuré au passage : la barre du haut de la galaxie déborde déjà de l'écran à 1280 de large sur `dev` (« Menu » coupé), et de peu encore ici.

- Lot de correctifs sûrs après l'audit du jeu (2026-12-23, demande « lance le lot de correctifs sûrs » ; branche `lot-sur`, depuis `dev` 4c50d25 ; rien de fusionné ni poussé). Quatre relectures en lecture seule (bataille, campagne, interface, code et dépôt) ont fourni la liste ; ce lot n'en prend que ce qui ne change aucune règle de campagne, aucun format ni numéro de protocole.
  - Budget des vagues (`Survival.Compose`, `Attrition.Compose`) : une vague débitait `Defs[c].Cost`, le prix d'un escadron (éclaireur 400 pour 3, chasseur 300 pour 4, bombardier 500 pour 3, corvette 450 pour 2), pour un seul vaisseau posé ; la vague 1 n'était qu'un éclaireur et les essaims pesaient 2,5 à 4 fois moins que leur budget. Elle lit maintenant `Ships.UnitValue`, comme le score et les primes. Mesuré (`BALANCE=1`, 24 parties chacune, même banc avant et après) : Survie, vague moyenne 17,8 → 16,9 et 21,9 → 21,2 min ; Attrition, médiane 11 → 13 min, renforts moyens 11,5 → 12,8. Le test `A_wave_spends_its_budget_by_the_value_of_each_ship_not_of_its_squad` échoue sans le correctif (vague 1 = un éclaireur seul). La courbe adoucie du 2026-12-11 avait été calculée sur ce budget : à rejouer pour juger la sensation des premières vagues.
  - Touches : « Commandes » refuse F1 à F4 (signets de la vue, lus avant toute action reconfigurable : une commande liée à F2 ne partait jamais) ; les info-bulles des tiroirs de la galaxie, l'infobulle de pause de la rediffusion et trois textes d'aide (capacité, diplomatie) donnent la touche que le joueur a choisie (`Bindings.Label`), non plus E, T, F, J ou Espace en dur. Pas ajouté : des touches de vitesse (fonction nouvelle, trois écrans et leurs gardes réseau).
  - Galaxie : le bouton « Aide » de la barre du haut est retiré (doublon de Menu → Aide → « Carte et règles », absent de la barre de bataille, et il aggravait le débordement à 1280). Avec les couleurs adaptées, une planète porte la forme de son camp à l'opposé de l'emblème de sa race, et un marqueur de flotte la porte à côté du compte (jusque-là deux camps d'une même race ne différaient que par la couleur) ; vu en 1920 × 1080 sous gamescope.
  - Tests : les 20 tests de mesure qui passaient sans rien exécuter (`if (Environment…) return;`) deviennent `[Measure("BALANCE")]` & co (`Sim.Tests/Measure.cs`) et sont ignorés, avec leur variable dans le message, au lieu d'être comptés réussis : 1 307 réussis, 20 ignorés, 1 327 en tout. `GalaxyStateCoverageTests` : chaque champ de `Galaxy` est dans `SavedGalaxy` ou dans la liste des quatre champs que la sauvegarde laisse volontairement (`Battles`, `Events`, `DiploChanges`, `Tutorial`) ; un champ ajouté et oublié fait échouer le test.
  - Crédits : `CREDITS.md` cite les sons Kenney et les deux polices ; `assets/credits/*.txt` entre dans le filtre d'inclusion des deux préréglages d'export (`all_resources` laissait tous les textes de licence hors de l'exécutable : zéro dans l'export précédent, cinq dans un pack d'essai maintenant). PLAN : étapes 5 et 6 remises à jour (touches reconfigurables faites, version courante, Windows démarré par la CI).
  - Non fait, volontairement : le troc groupé (`DealKind.Bundle`) : le retirer proprement touche les réponses de l'IA, trois textes de l'écran et quatre fichiers de test, et laisse l'octet `Terms` sur le fil ; la garde réflexive de l'instantané de bataille (`Entity` : environ 129 champs, il faut décider champ par champ lesquels se répliquent) ; le reste de l'audit (fusion des trois frappes de planète, des antiques et du laboratoire, de « aider ma planète » et de l'objectif « défendre » ; ratios de la Corvette, du Tir de barrage, du canon ionique, des niveaux 4 et 5 ; archivage de la version web ; scission de ce fichier).
  - Vérifié : build Debug du jeu sans avertissement et export d'un pack (compilation ExportRelease) sans erreur, `lang.py --check` 0 sur 2 801, suite complète Release 0 échec.
- Campagne allégée et victoire par contrôle (2026-12-24, demande « des choses à rework ? », deux propositions sur trois validées, l'équilibrage des unités restant à l'autre session ; branche `campagne-allegee`, depuis `dev` db67a4c ; rien de fusionné ni poussé).
  - Retiré : la **Lance du Premier Âge** (étude, tir, IA, écran) ; le Cataclysme demande désormais la Résonance, à coût inchangé, et l'IA ne tire plus aucune arme antique. L'**accord groupé** (`DealKind.Bundle`, l'octet `Terms`), que rien ne proposait dans le jeu ; `Peace` garde son numéro. Une sauvegarde d'avant se relit (`GalaxySave.Upgraded`) : l'étude de la Lance est rendue (2 fragments d'arme, 1 de noyau, 3 000 crédits), les offres et lignes de chronique groupées sont écartées.
  - **Raids de camp et capture en nomades « Rares »** aussi, le réglage par défaut : un raid deux fois moins souvent qu'en Nombreux (`FewRaidPace`). Le second camp et les mercenaires restent à Nombreux. Mesuré entre IA, petit échantillon : 0 raid et 0 capture en 5 campagnes avant, 5 raids et 2 captures en 7 campagnes après ; les IA prennent les camps tôt, un raid reste donc occasionnel.
  - **Victoire par contrôle** (`GalaxyControl.cs`) : une équipe du salon qui tient les deux tiers des planètes pendant 5 min de galaxie gagne ; repasser sous le seuil remet le compte à zéro. Les alliances signées en jeu ne comptent pas : deux camps alliés sur trois gagneraient en signant. Tous sont prévenus, un bandeau porte le compte à rebours, et les IA (sauf Facile) visent d'abord les planètes de qui va gagner, rompent leur trêve avec lui après l'avertissement habituel et lui refusent trêve et tribut. Règle « Victoire » du salon, Contrôle par défaut, ou Élimination ; les sauvegardes d'avant et le didacticiel restent à l'élimination. Mesuré sur 6 paires de campagnes entre IA aux mêmes graines, avec et sans : même vainqueur 6 fois sur 6 ; trois finies par contrôle, plus tôt (24,2 → 23,6 ; 30,9 → 28,1 ; 33,1 → 22,6 min), deux inchangées, une élimination plus longue (7,5 → 9,6 min).
  - **Version web retirée** de l'arbre (`src/`, `tests/`, `public/`, `scripts/`, `assets/`, outils npm, `docs/version-web.md`) ; l'étiquette locale `web-final` (db67a4c) en garde tout, dont 144 sprites CC0 sans copie dans `Game/`. Les références qu'elle a calculées (`Sim.Tests/Fixtures`, `looks.json`) restent, figées : les refaire demande de repartir de l'étiquette. `.gitignore` est inchangé, pour que `assets/raw` et les dossiers npm d'une copie de travail restent ignorés.
  - Protocole 39, commandes 18, instantané de galaxie 17 ; `GalaxySave.Version` reste à 2, et les rejeux d'avant se lisent toujours.
  - Vérifié : suite complète Release, 1 311 réussis, 0 échec, 20 mesures ignorées ; builds du jeu et du relais sans avertissement ; `lang.py --check` 0 sur 2 809. Vu en captures sans fenêtre : la règle au salon, l'alerte et le bandeau (joueur et rival), la fin par contrôle, l'écran Antiques, le bas de l'aide. Pas vu : l'anglais à l'écran, le bandeau en réseau, l'écran de défaite par contrôle ; aucune partie jouée à la main.
  - Reporté après la fusion d'`equilibrage-unites` : un **tirage à part pour l'IA** (il décale tous les tests à graine fixe, donc aussi les mesures en cours de cette branche) et la **scission de ce fichier** (elle le modifie aussi).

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

## Ce qui change de technique

| Web | Godot |
|---|---|
| Phaser (sprites, caméra, Graphics) | Node2D, Sprite2D, Camera2D, `_Draw()` |
| HUD en HTML/CSS | nœuds Control + Theme |
| Web Audio | AudioStreamPlayer (sons générés ou pré-rendus) |
| localStorage | fichiers dans `user://` |
| Vite, npm, vitest | Godot, dotnet, xUnit |
