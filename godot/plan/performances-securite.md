# Performances et sécurité

Passes de mesure et de relecture, dans leur ordre. Entrées dans l'ordre où elles ont été écrites, la plus récente en dernier.

- Performances (2026-10-30) : la simulation n'était pas optimisée dans le jeu exporté (Godot
  compile en « ExportRelease », configuration que `Sim.csproj` ne connaissait pas) ; corrigé, une
  très grosse bataille passe de 7,9 à 2 ms de simulation par image. Les objets de calcul réutilisés
  par le mouvement sont propres à chaque fil (des mondes simulés en parallèle se les partageaient :
  tests, préchauffage). Pendant le chargement, un préchauffage simule hors écran une escarmouche,
  un combat et une petite campagne : plus de saccade à la première décision de l'IA.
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
    fermeture », dans [reseau.md](reseau.md)).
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
- Passe de sécurité et de performance après la 2.6.0 (2026-12-08). Relu : abandon, nomades, mini-carte, menu unique. Rien à corriger.
  `Surrender` est refusée avant le journal et sans champ (le camp vient de l'hôte) ; l'instantané de galaxie 9 valide le genre
  d'événement (`Enum.IsDefined`), borne la flotte de la caravane (`Math.Max(0, …)`) et ne s'en sert que comme clé de
  recherche ; le salon lit `Nomads` comme un booléen ; le débit des ordres par joueur (`Protocol.Rate`) borne déjà le journal.
  Coût : la mini-carte ne se redessine que si la vue change ou toutes les 250 ms, sans allocation ; les camps ne coûtent rien
  au pas de galaxie (mesuré dans l'entrée Nomades). 1089 tests, build sans avertissement. Version 2.7.0 (protocole 28).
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
- Passe de sécurité et de performance après la 2.12.0 (2026-12-27, demandée par l'utilisateur ; branche `claude/project-thread-w176lm`). Protocole 43 → 44 : les serveurs dédiés `--server` sont à réinstaller ; relais et sauvegardes inchangés.
  - Réseau : en liaison directe, rien ne bornait ce qu'un joueur envoie à son hôte (seul le relais le faisait). `PeerIntake` : 1 000 paquets et 256 Kio par seconde, 4 000 paquets et 2 Mio d'un coup ; au-delà, le joueur est renvoyé et ses paquets ne sont plus déchiffrés.
  - Pause : chaque demande était relayée à tous, avec un instantané de galaxie en campagne, sans limite, spectateurs compris. Quatre d'un coup puis une toutes les 2 s ; un spectateur ne met plus en pause.
  - Demande de regarder une bataille de campagne : répétée, elle remettait à zéro le budget d'instantanés et en faisait partir un entier par image. Ignorée si le joueur regarde déjà ; le rythme des demandes et des changements de vue est borné.
  - Serveur en ligne : les limites par adresse comptent un réseau IPv6 /64 comme une seule adresse ; le jeton de liaison directe vient du générateur cryptographique.
  - Noms : plus de caractères invisibles, qui permettaient de se faire passer pour un autre.
  - `install.sh` : un dossier contenant un espace, `|`, `&` ou `%` donne un lanceur valide. Publication : un fichier `SHA256SUMS` accompagne les archives.
  - Simulation, résultat identique (six mondes du banc et huit escarmouches de 15 min, empreinte et état complet) : le ciblage pèse d'abord la cible actuelle et écarte avant tout calcul de distance ce qui ne peut pas la battre ; allure des flottes, contournement, réparations, défense de point et séparation des petits appareils passent moins d'entités. Campagne sans plafond : 1,96-2,10 → 1,83-1,87 ms par pas (médianes, trois paires alternées) ; ciblage forcé (minimum) : 8,80 → 6,96, 12,27 → 10,05 et 15,24 → 12,56 ms.
  - Essayé et jeté : copie contiguë des candidats dans la grille, plus lente (1,82 → 1,90 ms).
  - Place d'un joueur parti : elle se reprenait sur son seul nom. L'hôte donne à chaque joueur une clé tirée au hasard (`SeatKeys`, dans `Welcome`), renvoyée dans `Hello` pour revenir ; le jeu la garde dans `user://return.json`, donc même après un redémarrage.
  - Ouvert : une campagne sauvegardée puis reprise rend encore les places par le nom ; un mot de passe la protège.
  - Suite : 1 399 tests verts, 20 mesures ignorées ; hôte, joueur et spectateur essayés sans fenêtre sur la même machine.
- Passe de performance après la 2.14.0 (2026-12-28, demandée par l'utilisateur ; branche `claude/project-thread-w176lm`). Aucun numéro de protocole, de commande, d'instantané ni de sauvegarde ne change ; la simulation d'une bataille n'est pas touchée.
  - Mesuré depuis la 2.13.0, sans carte graphique (rendu logiciel, 4 cœurs) : les PR 8 à 13 ont surtout alourdi l'image (+55 à +82 % sur la bataille de test) et le chargement (6,3 → 12,4 à 13,1 s ; mémoire 0,9 → 3,2 Go au plus haut). Le pas de simulation n'a pris que 8 % au pire à nombre de vaisseaux comparable, le réseau rien.
  - Image : les ombres ont leur propre shader, sans l'éclairage qu'elles jetaient ; la coque lisse saute le calcul là où il n'y a rien à peindre ; les tourelles et pièces fixes partagent un matériau. 116,2 → 96,5 et 107,7 → 89,1 ms (−17 %, deux paires alternées, `--start=stress`), pour 121 → 142 appels de dessin.
  - Mode compatibilité (OpenGL) : au-delà de 256 instances, le moteur refusait les réglages propres à chaque vaisseau (« Too many instances », 2 556 à 2 871 refus dans la bataille de test) et les coques se dessinaient trouées, presque invisibles. `Plating.Lease` en réserve 160 aux grandes coques ; les autres prennent le matériau commun, sans roulis ni brûlures. Plus aucun refus, tous les vaisseaux se voient.
  - Chargement : dessin des coques vectorisé (`Slab`, `Noise.Walk`), les plus grosses d'abord, ramassage de la mémoire au-delà de 800 Mo. 12,4 à 13,1 → 9,9 à 10,2 s ; mémoire au plus haut 2,5 à 3,2 → 1,5 à 1,8 Go. Les 160 dessins des huit races sont identiques à l'octet près.
  - Essayé et jeté : tableaux de `Slab` réutilisés d'une coque à l'autre (`ArrayPool`), aucun gain de temps ni de mémoire.
  - Pas mesuré : une vraie carte graphique.
  - Suite : 1 549 tests verts, 20 mesures ignorées ; même état de bataille que `dev` au même instant ; `lang.py --check` à 0.
