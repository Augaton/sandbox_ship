# Interface

HUD, menus, écrans, codex, didacticiels, ergonomie, réglages graphiques, fonds. Entrées dans l'ordre où elles ont été écrites, la plus récente en dernier.

- Les cercles des zones d'arrivée ne s'affichent plus pendant un glisser-déposer : la silhouette,
  verte ou rouge avec la raison, suffit.
- HUD : les choix pas encore débloqués sont masqués ; le prix reste affiché, en rouge s'il
  manque des crédits.
- Rempart, Transporteur, Titan, Léviathan, Colosse, Artillerie, Corvette, Brouilleur, Croiseur
  furtif et Éperonneur ont des sprites originaux, dessinés au démarrage par `Render/ShipForge.cs` dans la manière
  des packs (relief éclairé ramené à leurs palettes), avec leurs réacteurs, leur destruction et un
  socle sous chaque tourelle.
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
- Nouvelle partie : les modes en cartes (campagne, escarmouche, survie, contrôle de zone, assaut, régicide, bac à
  sable), puis le salon du mode choisi : jusqu'à six places (toi, une IA à sa difficulté, ouverte, fermée ; joueur
  distant viendra avec le réseau), race, équipe et couleur (unique) par place, l'ordre des places donnant les
  positions ; carte, graine et aperçu numéroté ; règles du mode (objectif, durée, raid, brouillard). Le lancement
  reste grisé, avec la raison, tant que la partie ne tient pas. Le salon est une donnée simple (`Sim/Lobby.cs`, prête
  à passer sur le réseau) ; le dernier de chaque mode se garde dans `user://lobby.json`, avec une graine neuve.
- Succès et statistiques (2026-11-03) : 36 succès, dont 4 cachés, et les statistiques du joueur, en logique pure dans
  `Sim/Profile.cs` (`ProfileTests`), comptés côté jeu par `Core/PlayerProfile.cs` et gardés dans `user://profile.json`
  (écrit par fichier temporaire, relu borné : un fichier cassé ou forgé donne un profil vide ou borné). Seul le joueur
  local compte, à la fin de chaque bataille et de chaque campagne ; jamais une capture (`--shot`, `--snap`, sauf avec
  `--profile=FICHIER`), une rediffusion, le didacticiel, un spectateur ni la bataille du menu. Le temps de jeu est le temps
  réel passé en bataille ou dans la galaxie, quelle que soit la vitesse. Écran « Profil » au menu, notification au déblocage.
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
- Vaisseaux et effets plus réalistes (2026-12-26, branche `style`, depuis `dev` 61cbf0a ; demande « refaire un bon coup le style, un truc plus réaliste : quand le vaisseau tourne, fumée, feu »). Dessin seulement : ni les règles, ni les instantanés, ni le protocole ne changent. Code dans `BattleScreen.Burn.cs`, `Render/Plating.cs` (matériau des coques), `Render/Fumes.cs` (particules, remplace `Puffs`), `Sim/Relief.cs` et `Sim/FxFrames.cs` (images calculées au chargement, testées par `FxTests`).
  - Lumière fixe : une coque est éclairée d'en haut à gauche de l'écran quel que soit son cap, d'après un relief tiré de son sprite ; avant, l'ombrage peint tournait avec elle. Un seul matériau pour toute la page d'atlas, les vaisseaux partent toujours par lots.
  - Virages : le roulis est un ressort (il s'installe, dépasse un peu, revient), plus lent sur les grosses coques, et la lumière le suit. Jets de gaz froid sur les flancs des vaisseaux moyens et grands qui tournent. Flamme des moteurs selon la vitesse et l'accélération. Sillage par tuyère qui garde la courbe du trajet, à la place de deux traits droits ; un seul par vaisseau au-delà de 60 sillages à l'écran (`ManyWakes`).
  - Dégâts : la coque noircit par plaques, à des endroits propres à chaque vaisseau ; elle fume sous 60 % de coque (`Fuming`) et brûle sous 35 % (`Smoking`), aux mêmes brèches.
  - Morts : boules de feu décalées, le long de la quille pour une coque longue, fumée qui reste, étincelles, et la coque se casse en morceaux de son propre sprite qui dérivent 4 à 6,5 s (90 au plus). Impacts : étincelles renvoyées par la coque, bleues sur un bouclier. Torpilles et missiles laissent une traînée de fumée.
  - Style : tout est en pixels et en quelques tons plats ; la fumée se déchire au lieu de pâlir, sans dégradé doux ni anneau. (Remplacé le 2026-12-27 par le style Lisse, voir « Planète, fumée et feu sans pixels » ; ceci ne vaut plus que pour le style Pixels.)
  - Mesures (`--start=stress`, 1920×1080, zoom 1, compilation optimisée ; un lancement avant, deux après, machine chargée par d'autres programmes : un ordre de grandeur) : sillages 0,7 → 1,9 à 3,0 ms, particules 0,06 → 1,0 ms, épaves 0,1 à 0,2 ms, soit 2 à 3 ms de plus par image ; GPU 10,3 → 9,2 à 10,1 ms, sans différence lisible ; textures 151 → 169 Mio. En pleine mêlée au zoom 1,5 : sillages 3,0 ms, particules 2,5 ms, GPU 13,0 ms (pas de mesure d'avant à ce cadrage). `GC.Collect` à la fin du chargement, qui rend les tampons des sprites : tas .NET réservé 64 → 29 à 32 Mio.
  - Vérifié : 1 340 tests verts, `lang.py --check` à 0, compilation `ExportRelease` sans avertissement, captures d'une scène d'essai (caps, virages, dégâts, morts ; retirée ensuite) et de la grande bataille. Lu dans le code mais pas vu : la pause (les effets s'arrêtent) et le retour en arrière d'une rediffusion (fumée, épaves et sillages vidés). Pas vu : un client réseau, le jeu en mouvement devant un joueur, un paquet exporté.
- Options graphiques et peaufinage des explosions (2026-12-26, branche `style`, demande « peaufiner les graphismes, options graphiques avec des paramètres compatibles NVIDIA / AMD »).
  - Explosions : les animations de destruction des packs et de la forge sont retirées (24 images, `ShipForge.Wreck`, `Look.Destruction`). Depuis `Blast` et `BreakUp`, elles redessinaient la coque entière puis des disques plats par-dessus les morceaux. Avec elles partent les cercles violets des Nairan. Textures en grande bataille : 169 → 120 Mio (151 avant la refonte visuelle).
  - Options, page « Graphique » : « Qualité » (Basse, Équilibrée, Maximale) règle d'un coup « Fumée, feu et débris » (`Settings.Effects` : 0,3, 1 ou 2,5 fois les particules, un sillage par vaisseau en « Réduits »), « Contours des vaisseaux » (`Settings.SmoothHulls`), les tourelles et le brouillard, qui étaient sous « Affichage ». La carte graphique utilisée y est nommée : sur un portable à deux cartes, `--gpu-index N` (avant `--`) en impose une autre.
  - « Synchronisation verticale » passe de deux à cinq choix (`Sim/FramePace.cs`, testé) : Coupée, Active, Adaptative, Rapide (Fast Sync, Enhanced Sync), G-SYNC / FreeSync. Ce dernier garde la synchronisation et limite les images à r − r² / 3600 (138 pour 144 Hz), la formule de la documentation de Godot (`Engine.MaxFps`). Un mode que la carte n'a pas devient « Active » dans le moteur, et l'option le dit. Un ancien fichier de réglages garde son choix.
  - Écarté : DLSS et FSR. Godot 4.7.2 n'a pas le DLSS, et son FSR (1 et 2) n'agit que sur la 3D ; le jeu est en 2D. MSAA 2D : sans effet sur les textures, donc sur les coques.
  - Contours lissés : une lecture filtrée de la page de sprites, étroite d'un pixel d'écran. Mesuré à 1920×1080, zoom 1,5, Intel HD 620, machine très chargée (22 à 25), huit lancements alternés : 8,9 à 9,2 ms de carte graphique sans, 10,1 à 10,7 avec, soit 1,3 ms. Actifs par défaut, coupés en « Basse ». Une première série non alternée donnait 3 ms : à cette charge, un lancement isolé ne vaut rien. « Maximale » : 10,4 ms, un seul lancement.
  - Vérifié : 1 349 tests verts, exports Linux et Windows faits (celui de Linux joué : bataille, campagne, grande bataille), captures des pages au menu et en bataille, clics simulés sur « Maximale » et « G-SYNC / FreeSync », les cinq synchronisations sous gamescope à 144 Hz (Coupée et Adaptative y sont refusées et remplacées). Pas vérifié : une carte NVIDIA ou AMD, un écran à fréquence variable, Windows.
- Peaufinage des effets de bataille (2026-12-26, branche `style`, depuis `dev` f9de6d7 ; demande « continuer à peaufiner les graphismes »). Dessin seulement : ni les règles, ni les instantanés, ni le protocole ne changent.
  - Lumière des explosions : une explosion éclaire les coques voisines du côté où elle a lieu, en orange et en tons plats, d'après le même relief que le soleil (`Plating`, tableau `blazes`). Six lumières au plus, les plus larges d'abord ; une coque ne reçoit que la plus forte pour elle. Aussi pour les obus d'une frappe orbitale et la Lance stellaire. Coupée quand « Fumée, feu et débris » est sur « Réduits ».
  - Sillages : une courbe entre leurs points dans les virages (`Bends`, quatre morceaux au plus), au lieu d'une ligne brisée ; droits comme avant au-delà de `ManyWakes`.
  - Rayons : le bout n'est plus deux disques plats mais les pixels de la cible chauffés à blanc, avec des étincelles renvoyées vers le tireur (`BeamEnd`). Les traits ne changent pas.
  - Réparation : la taille et le nombre des soudures suivent la coque (`WeldSize`), entières à partir de la frégate ; sur un chasseur, leur lueur le cachait.
  - Fumée des capacités (salve, barrage, bordée, catapultes, frappes, poussière) et boules de feu des obus : dessinées par `Fumes` comme le reste. L'ancienne fumée, des carrés gris posés en grille, est retirée. Comme le reste de la fumée, elle ne se montre plus au zoom le plus lointain (`LodSimple`).
  - Mesures (`--start=stress`, 1920×1080, zoom 1,5, Intel HD 620, machine très chargée, huit lancements alternés) : carte graphique 9,3 à 9,6 ms avant, 9,6 à 10,0 après, soit environ 0,3 ms de plus. Processeur : fumée des capacités 1,8 à 2,0 → 0,03 ms par image, lumières des capacités 3,2 à 3,5 → 2,4 à 3,5, bouts de rayon 0,3 → 0,5 à 0,8, sillages sans écart net (1,4 à 1,6 → 1,5 à 2,2).
  - Vérifié : 1 367 tests verts (aucun ne porte sur ce dessin), `lang.py --check` à 0, compilations Debug et `ExportRelease` sans avertissement, captures d'une scène d'essai (virages, rayons, réparation, explosion, obus ; retirée ensuite) et de la grande bataille, avant et après. Pas vu à l'écran : l'impact de la Lance stellaire, la fumée des catapultes et la poussière des tourelles posées, le jeu en mouvement devant un joueur.
- Reprise de la dernière partie, à l'accueil (2026-12-26, branche `reprise` ; demande « refaire le bouton de reprise de partie pour aller avec le menu principal », version A de la maquette « Bouton de reprise, Sandbox Ship » choisie par l'utilisateur). Remplace la carte « Continuer » de la refonte des menus.
  - « Continuer la bataille » ou « Continuer la campagne » est la première entrée de la colonne : même marge, même largeur (300 px), même barre et même fond sous la souris ou au clavier que les autres. Ni cadre ni image. Trois lignes : l'action en ambre, ce que contient la sauvegarde, sa date. Code : `Menu.Continue`, sur `Rich` et le style `NavItem` ; `ContinueCard` et le style `MenuCard` sont retirés.
  - Au-delà de deux camps, une bataille dit combien et non qui (`Menu.BattleWhat`) : « Bac à sable, 6 camps », « Escarmouche : 3 contre 3 », « Survie, 4 joueurs ». La carte énumérait les six races sur quatre lignes. Les listes de sauvegardes et de rediffusions gardent le détail.
  - Vérifié : compilation sans avertissement, `lang.py --check` à 0, captures (bataille à 6 camps, campagne, nom long, deux camps, aucune sauvegarde, anglais, 1280×720 ; repos, souris, clavier) et clic qui rouvre la bataille en pause, par une scène d'essai retirée ensuite. Les tests ne couvrent que `Sim`, qui ne change pas : suite non relancée. Pas essayé : la reprise d'une campagne au clic (même appel qu'avant).
- Choix du mode de jeu, sur tout l'écran (2026-12-26, branche `choix-mode`, depuis `dev` 6a1a5c1 ; demande « refaire le menu de choix du mode de jeu », puis « porte-le dans le jeu avec le double-clic et le bouton » ; maquette Claude Design « Choix du mode »). Remplace la liste et son vaisseau isolé dans un cadre.
  - Chaque mode est montré par une scène faite des vaisseaux du jeu : `Ui/ModeScenes.cs` les décrit dans un repère de 1400×680, `Ui/ModeStage.cs` les dessine à la taille que laissent la liste et le texte. Ton camp y est toujours Nairan, l'ennemi Kla'ed, le neutre Errant : la scène dit la règle, pas la partie à venir. Vingt images par seconde au plus ; tout est fixe avec « Mouvements réduits ». La bataille du fond, cachée, attend.
  - Sous la scène : les joueurs, la description, le but, ce qu'il faut savoir, les équipes et les réglages gardés du salon. Les nombres viennent des règles ou du salon gardé (`ZoneTarget`, `AssaultMinutes`, `Regicide.SuddenDeath`, `Survival.Grace`…), pas du texte.
  - Gestes, comme sur « Charger une partie » : un clic ou les flèches choisissent, un double-clic ou Entrée ouvre le salon ; le survol ne fait qu'éclairer la ligne. « Lancer avec ces réglages » démarre sans passer par le salon, avec les derniers réglages du mode ; si le salon a un problème, il s'ouvre à la place. Pas en hébergement, où le salon attend les joueurs.
  - Les lignes de la liste prennent la hauteur disponible, de 34 à 52 px ; à partir de 40 px, une deuxième ligne dit quoi faire. Hébergement : le mot de passe passe sous la liste, l'erreur au-dessus du bouton.
  - Code : la section « The modes » de `Menu.Lobby.cs` est devenue `Menu.Modes.cs`. `--input` gagne `dclick:X,Y`.
  - Piège : une texture chargée dans `_Draw` et gardée par aucun champ est libérée par le ramasse-miettes, et Godot dessine alors du blanc.
  - À 125 % (la taille automatique en 1920×1080), le projet lit ses textures au pixel près, lettres comprises : une ligne de pixels y saute. Corrigé d'abord ici seulement, puis dans toute l'interface (voir « Texte net aux échelles non entières »).
  - Vérifié : compilations Debug et `ExportRelease` sans avertissement, `lang.py --check` à 0, captures sous gamescope headless des douze modes en 1280×800 (quatre en couleurs adaptées), de l'hébergement local en 1280×800 et 1280×720 (avec l'erreur d'un port déjà pris), de l'anglais et des mouvements réduits en 1280×720, de quatre modes en 1920×1080 à 125 % ; par entrées simulées : clic, survol, double-clic, Entrée, retour du salon, lancement direct d'une Chasse au Colosse. Les tests ne couvrent que `Sim`, qui ne change pas : suite non relancée. Pas vu : l'hébergement en ligne (seule une phrase change), « Reprendre la campagne », le jeu en mouvement devant un joueur, le coût en images par seconde.
- Nouveau salon (2026-12-26, branche `salon`, depuis `dev` 6a1a5c1 ; demandes « refaire le menu de lobby (maquette claude) » puis « porte le nouveau salon dans godot, garde les quatre ajouts »). Tous les modes, seul et en réseau. L'écran du choix du mode vient de `choix-mode` (entrée précédente).
  - Disposition : les joueurs à gauche, rangés par équipe, avec la discussion dessous en réseau ; la carte de la partie au centre, avec les départs numérotés à la couleur des places et un trait entre alliés ; la place choisie se règle à droite dans une seule fiche (joueur, personnalité, race, équipe, couleur). Les règles passent sous la carte, une par ligne, avec leur explication à côté. Un clic sur une rangée ou sur un départ de la carte choisit la place. Le bas de l'écran résume la partie, ou dit ce qui empêche de la lancer.
  - Quatre ajouts : « Échanger le départ » (deux places échangent leur départ, équipes gardées ; en assaut et en convoi, où le départ dépend de l'équipe, elles l'échangent aussi), équipes en un clic (« Chacun pour soi », « 2 équipes », « 3 équipes », des voisins ensemble : `Lobby.SplitInto`), « Par défaut » dès qu'une règle a changé (la règle changée est en ambre ; garde la graine et les réglages du réseau : `LobbySettings.Usual`), « Changer de mode » sans repasser par l'écran précédent.
  - Retiré en local : « Ouvert », « Fermé » et « Joueur distant » dans la liste d'une place, sans effet sans réseau ; une place inutile se retire. Une sauvegarde de salon qui en contenait les perd à la lecture (`Menu.Remembered`). Prendre une autre place en local donne l'ancienne à un bot.
  - Style : plaques à coins coupés et Rajdhani de l'interface en jeu, au lieu du thème des autres menus. Code dans `Menu.Lobby.cs`, `Menu.LobbyLook.cs` (thème et briques) et `Menu.Seat.cs` (la fiche) ; `ChatBox` prend sa place dans la colonne au lieu de flotter.
  - Fenêtre : en 1280×720 la carte et les rangées se resserrent (`lobbyRoom.Low`, sous 760 px de haut), et les cinq règles tiennent sans défilement, même avec la fiche la plus haute (un bot Nautolan). Trop étroite pour deux colonnes, les joueurs passent au-dessus de la carte et tout défile ensemble.
  - Texte à 125 % : `TextureFilter` à `Linear` sur le panneau du salon, sa discussion et ses fenêtres flottantes (`Menu.Dress`), les vaisseaux gardant leur filtre au pixel. Les autres menus : corrigés à l'entrée suivante.
  - Vérifié : 1 384 tests verts, `lang.py --check` à 0, compilations Debug et `ExportRelease` sans avertissement. Captures sous gamescope headless, par une visite retirée ensuite : les dix modes en 1280×800, 1280×720, 1920×1080 à 125 %, 1000×700, l'anglais, les couleurs adaptées, une partie à deux en réseau local (discussion, place libre, prise, fermée, texte en cours de frappe gardé) et l'hôte en ligne par un relais local. Parcours par `--input` : équipes, échange, règle changée puis « Par défaut », Échap, changement de mode et retour, lancement ; la station est bien au départ échangé.
  - `FuzzTests.Battle_saves` et `Battle_saves_of_elites_pods_doctrines_works_and_shells` ont échoué sur leur limite d'une seconde, machine à une charge de 60 à 140 pour 4 cœurs, puis passé seuls. Mesuré : 0,17 s de processeur au plus par lecture, pour 1,37 s d'horloge. Cette limite se lit en temps réel : un échec sous forte charge n'y prouve rien.
  - Pas vérifié : un échange demandé en réseau à l'écran (testé dans `LobbyRoomTests` et `ProtocolTests`), le salon d'une campagne reprise à l'écran, un serveur dédié avec un vrai client, la navigation au clavier de bout en bout.
- Texte net aux échelles non entières (2026-12-27, branche `texte-net`, depuis `dev` 5042cc2 ; demande « corrige-le dans tous les menus »). À 125 %, un contrôle tombe entre deux pixels de l'écran, et le filtre du projet (au pixel le plus proche, voulu pour les sprites) faisait sauter une ligne ou une colonne des lettres.
  - `UiTheme.SmoothText`, abonné à `NodeAdded` dans `Main` avant le premier écran : tout `Label`, `RichTextLabel`, `LineEdit` ou `Button` (cases et listes comprises) qui n'a pas choisi son filtre est lissé en entrant dans l'arbre. Vaut pour les menus, le HUD, les fenêtres et ce qui viendra. Le filtre du projet ne change pas : les sprites gardent leurs pixels.
  - Un texte tracé à la main dans un `Control` doit demander `Linear` lui-même : fait pour les courbes de fin de bataille et les numéros de carte de « Charger une partie » ; le nouveau salon, arrivé dans `dev` entre-temps, lisse déjà tout son panneau.
  - Une image enfant d'un bouton hérite de son lissage : lui donner `Nearest` (`LabelButton.SetIcon` le fait). Les images posées par `Button.Icon` (races et contres du codex) sont donc un peu adoucies à 125 %, et inchangées à 100 %.
  - Les fonds en dégradé (`UiTheme.Shaded`) gardent un pixel de fond de plus dans leurs bords : lissé, le liseré aurait bavé dans la partie étirée.
  - Bataille et galaxie (2026-12-27, branche `texte-carte`, demande « corrige la bataille et la galaxie ») : `Draw.Text` écrit dans une couche de texte propre à chaque `DrawCanvas` (`DrawCanvas.Words`), un élément enfant lissé, vidé à chaque dessin. Un élément n'a qu'un filtre pour tout ce qu'il trace : lisser le calque aurait flouté les sprites qu'il porte (hologramme d'un saut, vaisseau en placement). Conséquence : le texte passe au-dessus de tout ce que trace son calque.
  - Chaque texte y part d'un pixel entier de l'écran : un point de la carte tombe n'importe où entre deux, et le lissage seul amollissait les lettres, même à 100 %. Les numéros des aperçus de carte sont arrondis pour la même raison.
  - Vérifié pour la bataille et la galaxie : compilations Debug et `ExportRelease` sans avertissement ; captures en 1920×1080 à 125 % de la galaxie, d'un saut avec son décompte, d'un vaisseau en placement, des balises et de l'avis « hors de portée », la galaxie comparée à l'ancien binaire ; à 100 %, galaxie aussi franche qu'avant, à un pixel près. Pas vu : noms de héros, promotions, noms de capacités, compte à rebours d'une rafle (même fonction) ; coût en images par seconde non mesuré.
  - Vérifié : compilations Debug et `ExportRelease` sans avertissement, `lang.py --check` à 0 ; captures sous gamescope headless en 1920×1080 à 125 % de l'accueil, des options, du profil, du codex, du multijoueur, du choix du mode, du salon, du HUD, du menu pause et de l'écran de fin, agrandies sur les lettres et les images ; à 100 % (1280×800), options, codex et écran de fin comparés à l'ancien binaire : rien ne change hors du fond animé. Les tests ne couvrent que `Sim`, qui ne change pas : suite non relancée. Pas vu : « Charger une partie » et la campagne (mêmes fabriques), les échelles 110 % et 150 %, le coût en images par seconde.
  - Après la fusion de `dev` (nouveau salon) : recompilé dans les deux configurations sans avertissement, salon d'escarmouche revu à 125 %.
  - Piège : `--input=click:TEXTE` ignore l'échelle de l'interface ; avec `--ui-scale`, donner des coordonnées en pixels d'écran.
- Options refaites (2026-12-26, branche `options`, depuis `dev` 5a8e2e0 ; demande « refaire le menu de paramètres », d'après une maquette Claude Design qu'il a validée : clavier dessiné gardé, « Général » séparé en « Jeu » et « En ligne »). Interface seulement : ni les règles, ni les instantanés, ni le protocole ne changent, et un fichier de réglages existant se relit tel quel.
  - Chaque réglage est décrit une seule fois (`Ui/Options.cs`, `Setting`) : nom, explication, image, contrôle, défaut, raison quand il est grisé. `SettingMaker` fait les cinq contrôles (interrupteur, choix côte à côte, ‹ › `Stepper` à la place des listes déroulantes, volume, texte), et tout changement passe par le même chemin : appliquer, enregistrer, relire toutes les rangées. Les défauts viennent de `Settings.Defaults`, jamais recopiés.
  - `Ui/OptionsPage.cs` montre une page, la même au menu principal et en partie. À droite, `OptionPicture` dessine l'effet du réglage pointé avec les vrais vaisseaux (`Render/ShipArt.cs`, sorti du codex), puis l'explication et le défaut, qui remplacent les info-bulles. Sous 1 000 pixels de panneau, l'image disparaît et l'explication passe sous les rangées.
  - Retour au défaut : une flèche sur chaque réglage changé, et un bouton pour la page entière, qui devient « Annuler » jusqu'au changement suivant.
  - Mode et taille de la fenêtre : « Garder cet affichage ? », 15 secondes, puis l'ancien revient (`KeepDisplay`). Le fichier de réglages n'est écrit qu'à la réponse : un jeu fermé sur un écran noir se rouvre comme avant.
  - Commandes (`KeysEditor`, `KeyboardMap`) : un clavier dessiné selon la disposition du joueur montre les touches prises, les commandes sont rangées par sujet (`Bindings.Topic`) avec une recherche (une lettre seule cherche la touche, plus long le nom ou la touche), et un conflit propose d'échanger les deux touches. L'échange n'est proposé que si l'autre commande a cette touche pour touche principale. `Bindings.Changed` met à jour les info-bulles qui nomment une touche.
  - En partie : toutes les pages sont dans le menu de pause, sauf « En ligne » ; « Toutes les options… » et sa deuxième fenêtre disparaissent, et les touches se changent aussi pendant une bataille. Le panneau passe de 820 à 940 pixels de large.
  - Libellé changé hors maquette : le brouillard « Fine » devient « Détaillé », car « Fin » se traduit déjà par la touche « End ».
  - Noms des touches : sous Linux (X11), Godot 4.7.2 prend la touche à droite du M pour celle du pavé numérique ; `Bindings.Printed` la retrouve d'après ce qu'imprime le M (« , » en QWERTY, « ; » en AZERTY). Une touche de ponctuation s'affiche par son signe, plus par son nom anglais (« Semicolon »).
  - Vérifié : compilation sans avertissement, `lang.py --check` à 0, captures et clics simulés de chaque page au menu (1024×640, 1280×800, 1920×1080, français et anglais), des options en pause en bataille et sur la carte galactique, du retour au défaut et de son annulation, d'un conflit de touches et de son échange, des claviers AZERTY et QWERTY ; un lancement réel dans gamescope où l'affichage revient seul après 15 secondes, puis où « Garder » est écrit dans le fichier de réglages. Tests : 1 371 verts sur 1 373, les deux autres (`FuzzTests.Battle_saves`, `A_forged_save_comes_back_within_bounds_and_its_battle_plays`) ont dépassé leur limite de temps sur une machine à 80 de charge et passent relancés seuls ; aucun ne porte sur l'interface. Pas vérifié : le menu pendant une bataille en réseau, Windows, un vrai changement de mode d'écran devant un joueur.
  - Fusion de `dev` (nouveau salon, texte net, niveaux plus longs) dans `options` le 2026-12-27 : le clavier dessiné et les textes des images suivent la règle du texte net, sur un calque lissé au-dessus des vaisseaux qui gardent leur filtre au pixel. Revu à 125 % en 1920×1080, en pause en bataille, à l'accueil et au salon d'escarmouche ; `Sim` est celui de `dev`, la suite de tests n'a pas été relancée.
- Bâtiments, apparence et construction (2026-12-26, branche `batiments`, depuis `dev` e70dd6a ; demande « améliorer les bâtiments », choix de l'utilisateur : « leur apparence » et « construire et améliorer »). Dessin et interface seulement : `Sim` n'est pas touché, ni les règles, ni les instantanés, ni le protocole.
  - Plus d'anneau de camp autour des bâtiments et des pièces de station, ni de halo autour d'une station Forteresse (sa pièce de doctrine et le panneau le disent), ni de cercle d'avancement. Deux camps peuvent être de la même race : les feux de position, ceux qui clignotent, prennent la couleur du camp (`DrawLamps`) ; plateformes et canons ioniques en ont reçu.
  - Chantier (`Plating`, paramètre `built`) : le treillis du bâtiment se montre, ses plaques se posent par morceaux dans l'ordre où elles brûleraient, chaudes au bord, ses lumières en dernier. Pareil pour un niveau en cours : la coque et les pièces du niveau suivant se montent par-dessus le bâtiment (`SiteOver`), le bastion à sa taille à lui (l'ancien hologramme le dessinait à celle de la plateforme). Des drones vont de soudure en soudure ; une barre ambre dessous dit l'avancement (`WorkBar`).
  - Matériel de chantier (`Sim/Scaffolds.cs`, `BattleScreen.Crews.cs`) : deux rails, un pont roulant et sa soudeuse, des drones qui apportent des poutres depuis la station ou l'avant-poste le plus proche, dessinés par la main de chaque race. Purement visuel, rien dans la simulation ni le réseau. Un ennemi ne voit d'où viennent les drones que s'il voit ce bâtiment ; sinon ils se servent au pied des rails. À voir avec `--start=works`. 24 chantiers à l'écran : 36 appels de dessin (43 avant), environ 0,2 ms de plus par image, mesuré sans carte graphique.
  - Silhouettes : laboratoire (grand dôme dans un anneau d'accélérateur qui tourne), avant-poste (port sur une longue quille, quais des deux côtés, radar qui tourne), dock (pont roulant qui court le long des bras), canon ionique (croix de renforts, canon plus gros). Pièces mobiles : `ShipForge.BuildingRig`, `RigOf`, `Look.Rig`. Mine, plateforme et station gardent leur dessin.
  - Pose : le bâtiment lui-même sous le pointeur, ses coins verts ou rouges, le cercle de ce qu'il atteint (tir, réparation, zone ouverte), et la raison du refus écrite dessous. Les zones de construction ne montrent plus que leur contour commun (`ZonesOutline`) ; pour une mine, les champs libres sont marqués (`FreeFields`), sans trahir une mine ennemie jamais vue.
  - Onglet Bâtiments : le nombre possédé après le nom, et à côté de chaque bouton le niveau suivant du premier bâtiment de ce type qui peut le prendre, avec son prix ; un clic l'améliore, Maj + clic tous ceux que les crédits permettent (`UpgradeStructures`), clic droit les sélectionne et y mène la vue, un autre à chaque clic. Les infobulles disent à quoi sert le bâtiment et ses chiffres. Corrigé au passage : l'infobulle d'une doctrine, à moitié en français dans le jeu en anglais et plus large que l'écran.
  - `--start=levels` montre aussi les avant-postes et un bâtiment de chaque type en construction.
- Vaisseaux et bâtiments sans pixels (2026-12-26, branche `batiments` ; demande « dépixelisée les vaisseaux et bâtiments pour des apparences plus réalistes »). Dessin seulement : ni les règles, ni les instantanés, ni le protocole ne changent.
  - Une seule passe au chargement, `Sim/Refine.cs` (pur, testé par `RefineTests`), redessine chaque coque, pièce, canon et bâtiment deux fois plus fin, ceux des packs comme ceux de la forge : contours en courbes, traits noirs du bord retirés et ceux du dedans changés en rainures, tons fondus, volume, quelques joints de tôle et un peu de suie. Aucun sprite n'est à refaire, et un nouveau y passe de lui-même.
  - La page d'atlas ne change pas : le shader (`Plating`) lit le dessin fin dans une seconde texture qui couvre les mêmes lignes. Les échelles, les brèches, les flammes, les boucliers et le regroupement des dessins restent donc en pixels du sprite. Hors de ce matériau (menus, codex, épaves, pose, occultation), `Assets.Frame` rend la même texture, déclarée à la taille d'origine (`SetSizeOverride`), et `Assets.Filter` le filtrage qui va avec ; `Assets.Plated` rend le cadre de la page, pour ce qui se dessine avec son matériau.
  - Éclairage continu au lieu de sept tons, avec un reflet du soleil ; bords des brûlures, poutres des chantiers et lampes adoucis ; jets des moteurs lus par une courbe (`curve`), sans version fine à eux.
  - Options, page « Graphique » : « Contours des vaisseaux » devient « Style du dessin », Pixels ou Lisse (`Settings.SmoothHulls`, coupé en « Basse »), pour les coques, la planète, la fumée et le feu à la fois. Avec Pixels au lancement, rien n'est affiné, ni temps ni mémoire ; le changement n'est complet qu'une fois le jeu relancé, ce que dit l'infobulle.
  - Mémoire : la page range ses dessins en ligne d'horizon (`Pack`, `taken`) et non plus en étagères, et le dessin fin garde ses normales sur deux octets par pixel, sans quoi la carte graphique portait 313 Mio de textures au lieu de 120.
- Planète, fumée et feu sans pixels (2026-12-27, même branche ; demande « dépixelise aussi la planète, la fumée et le feu »). Dessin seulement, là encore.
  - Planète : une vraie boule, calculée par le shader de `PlanetView` sur une carte du sol et des nuages que `Sim/Globe.cs` dessine au chargement (1024 × 512, pur, testé par `GlobeTests`). Elle tourne sur un axe penché, en 90 s, et ses nuages glissent lentement par-dessus le sol, avec un côté nuit, un reflet du soleil sur les mers et une atmosphère. Employée partout où l'était l'animation du pack (fond de bataille, ciel « Planet », carte de la galaxie, menu) ; celle-ci reste pour le style Pixels.
  - Fumée et feu : `FxFrames.Sheet(soft)` dessine la même planche deux fois plus fine et en tons continus. 24 images par bouffée au lieu de 12, dans les deux styles : douces, elles se voyaient sauter.
  - Moteurs : les flammes des packs et de la forge, quelques pixels de couleur unie coupés net, sont redessinées au chargement en jets (`Sim/Plume.cs`, pur, testé par `PlumeTests`) : un par tuyère, blanc à la sortie de la coque, de la couleur de la race ensuite, qui s'amincit et vacille. Mêmes images, même échelle : la postcombustion et les sillages n'ont pas à le savoir.
  - Mesures du style Lisse contre Pixels (`--start=stress`, 1920×1080, zoom 1,5, Intel HD 620, machine occupée, deux lancements alternés de chaque) : carte graphique 10,6 et 11,3 ms contre 9,1 et 9,8, soit environ 1,5 ms de plus ; textures 228 Mio contre 111 ; mémoire vive au plus fort du chargement 910 et 944 Mio contre 557 et 585 ; reliefs et dessin fin des 367 sprites 5,6 et 6,7 s contre 0,8 et 1,1. Seul, hors du jeu, le dessin fin prend 3,1 s, pour 6,4 s de processeur sur quatre cœurs.
  - Restent en pixels dans les deux styles : les étoiles des ciels composés du pack, et l'étoile ou la couronne qui remplace la peinture d'un héros ou d'un vaisseau amiral vu de loin (un pixel de dessin par pixel d'écran, exprès : plus fine, elle se perdait).
  - Une boule de feu jeune pouvait être coupée net au bord de son image, défaut ancien que les images de plus ont montré : `Fire` s'y arrête désormais comme `Billow`.
  - Tirs (demande du même jour, « dépixelise aussi les tirs, les missiles et les rayons ») : `Sim/Bolts.cs` (pur, testé par `BoltsTests`) redessine les douze animations des packs au chargement, chacune dans la couleur de la sienne : balles et lasers en gouttes de lumière à cœur blanc et halo, rayons volants en bande de couleur autour d'un cœur blanc qui ondule, torpilles et missiles avec leur corps passé par `Refine` et un jet de `Plume`. Une petite texture à eux, déclarée à l'échelle des animations d'origine : `Assets.Shot` rend l'une ou l'autre, les tailles et les teintes ne changent pas.
  - Rayons : ceux des armes, de la marque du chasseur et de la Lance stellaire sur la carte sont des bandes fondues (`Draw.Band`) au lieu de traits nets, et le bout qui mord une coque une lumière qui vacille au lieu de carrés. Le rayon du Titan, le pilier, le trait de visée et la zone de la Lance stellaire, l'entaille et l'échine échauffée gardent leurs shaders, où `soft` remplace les cellules et le tramage par des dégradés. Le style Pixels garde les cellules choisies à l'atelier.
  - Vérifié (les quatre lots de la branche) : 1 382 tests verts, 20 ignorés, `lang.py --check` à 0, compilations Debug et `ExportRelease` sans avertissement, captures sous gamescope headless du menu, de la carte de la galaxie, du ciel « Planet » et de la grande bataille, celle-ci dans les deux styles, et d'une scène d'essai (retirée depuis) qui tire chaque sorte de projectile et de rayon en style « Lisse ». Pas vu à l'écran : le jeu en mouvement devant un joueur (rotation de la planète, vacillement des jets), la postcombustion avec les nouveaux jets, le changement de style en cours de partie, le tir de la lance sur la carte de la galaxie, la marque du chasseur.
  - Braises et effets des capacités (2026-12-27, demande « dépixelise aussi les braises et les effets des capacités ») : deux outils communs, `Draw.Dot` (un point de lumière rond ; `Draw.Bit` le choisit à la place d'un carré) et `Draw.Stroke` (un trait à bords fondus), que tous les effets appellent. `Pixels`, qui allume les pixels d'une coque, y allume des points qui vont jusqu'au milieu de leurs voisins : la grille disparaît sans changer ce qu'elle dit. Éclats brûlants en braises avec leur lueur, éclats froids en plaques qui tournoient, étincelles étirées par leur vitesse, flammes de tir, arcs, onde de l'EMP, neige du brouilleur, étoile du tir de la lance, charge de sa lentille, marques d'un éperonnage. Les shaders de la rouille, du camouflage, des veines et des coques brouillées lisent le dessin entre ses pixels (`soft`) ; les braises au bord des brûlures (`Plating`) sont une ligne qui enfle et s'amincit. L'étoile d'un héros et la couronne d'un vaisseau amiral ont des bords et une usure fondus. Les canons chauffés par une bordée rougeoient d'après leur dessin fin, du blanc à la bouche au rouge sombre vers la culasse, au lieu d'une silhouette en deux aplats. Le style Pixels garde chaque carré.
  - Deux pièges de ces braises. La carte des brûlures passe d'un bout à l'autre en quelques pixels : un liseré de largeur fixe y faisait moins d'un pixel d'écran et se brisait en points, il s'élargit donc de ce que couvre un pixel (`fwidth`). Et un scintillement dont la vitesse dépend du grain, sans défaut quand chaque pixel a le sien, déphase peu à peu deux points voisins quand le grain est continu : en « Lisse », un seul rythme et un décalage.
  - Vérifié (braises et effets) : compilations Debug et `ExportRelease` sans avertissement, `lang.py --check` à 0, captures sous gamescope headless de la grande bataille à plusieurs moments dans les deux styles, et d'une scène d'essai (retirée depuis) des effets des capacités. `Sim` n'est pas touché par ce lot. Pas vu à l'écran : les marques rougies d'un éperonnage, le camouflage et les spores de près, le jeu en mouvement devant un joueur. Coût par image : voir les mesures ci-dessous.
  - Morceaux d'épave (2026-12-27, demande « dépixelise aussi les morceaux d'épave ») : une coque brisée l'est toujours en polygones de huit côtés, mais en style « Lisse » `WreckShader` (`BattleScreen.Burn.cs`) en déchire les cassures. Chaque sommet dit s'il est sur une cassure ou sur le bord de la coque, qui reste tel quel ; un bruit posé sur la coque mord la cassure, plus largement sur un gros vaisseau, la tôle y est noircie et rougeoie environ deux secondes. Les morceaux débordent d'un cinquième au-delà de leur ligne de cassure pour que la déchirure ne leur ôte pas de matière, partent du centre de leur contour, et leurs points s'écartent moins (0,3 au lieu de 0,45) : trop près d'un côté, ou replié, un contour laissait voir une coupe droite. Le style Pixels garde son découpage.
  - Vérifié (morceaux d'épave) : compilations Debug et `ExportRelease` sans avertissement, captures sous gamescope headless d'une scène d'essai (retirée depuis) qui brise huit coques de deux races sans feu devant, dans les deux styles, à quatre instants, et de la grande bataille en « Lisse ». `Sim` n'est pas touché. Pas vu : les coques du troisième pack en gros plan, une station qui se brise.
  - Mesures de ces deux lots (2026-12-27, style « Lisse », 1920×1080, gamescope sans écran, Intel HD 620, compilation optimisée, 838 images par lancement). Trois versions : A avant les deux lots (`f1dada1`), B avec les braises et les effets (`40922f3`), C avec les épaves en plus (`f0d75f4`). D est C où les canons chauds partent en un seul envoi : un essai, repris depuis au propre (voir « Canons chauds groupés » plus bas). Médianes de trois tours alternés, sur secteur, à une charge de 3 à 12, en ms par image ; d'un tour à l'autre, l'écart entre deux versions varie de moins de 1 ms sur l'image médiane et de moins de 0,5 ms ailleurs.

    | Scène | Mesure | A | B | C | D |
    |---|---|---|---|---|---|
    | Grande bataille (`--start=stress --zoom=1.5`, état `F4043261` partout) | image médiane | 21,1 | 24,9 | 25,0 | 22,6 |
    | | lumières des capacités (processeur) | 1,7 | 4,6 | 4,5 | 2,9 |
    | | épaves (processeur) | 0,08 | 0,08 | 0,09 | 0,09 |
    | | carte graphique | 16,2 | 16,7 | 16,8 | 16,5 |
    | | appels de dessin | 55 | 132 | 132 | 54 |
    | Tous les effets à la fois (scène d'essai, zoom 1,6) | image médiane | 11,1 | 13,0 | | 12,6 |
    | | lumières des capacités (processeur) | 1,8 | 3,6 | | 3,1 |
    | | carte graphique | 8,1 | 8,5 | | 8,5 |
    | Épaves en continu (scène d'essai, zoom 1,6) | image médiane | | 6,7 | 7,3 | |
    | | carte graphique | | 4,3 | 5,3 | |

    - Les braises et les effets coûtent environ 3,7 ms par image dans la grande bataille, presque tout au processeur (2,9 ms de lumières) ; la carte graphique n'en prend que 0,5. Les épaves n'y coûtent rien de lisible, et environ 1 ms de carte graphique dans leur pire cas.
    - Cause : `HotGuns` envoie un polygone par canon chaud (`DrawPolygon`), soit 77 appels de dessin de plus. Les grouper en un seul envoi, comme `DrawWrecks`, en rend 1,6 ms aux lumières et environ 2 ms à l'image : fait, voir plus bas. Le reste, 1,2 ms, vient surtout des particules : voir « Où passe le reste des lumières » plus bas.
    - Une première série de cinq tours, à une charge de 6 à 37 et avec un portable branché en cours de route, dit la même chose des lumières (3,3 à 5,5 ms de plus à chaque tour) mais ne permettait de conclure ni pour la carte graphique ni pour les épaves ; un lancement sur 35 y a dépassé son délai. Pas mesuré : le style « Pixels » sur ces deux lots, une autre carte graphique, l'export publié.
  - Canons chauds groupés (2026-12-27, demande « regroupe les canons chauds ») : en style « Lisse », `HotGuns` range chaque canon dans un `SpriteBatch`, le lot qui servait déjà à la fumée et aux sillages, et tous partent en un envoi par page de sprites. `SpriteBatch.Take` lui dit de découper dans une autre page que la feuille de fumée. La place du canon vient de `PlateOf`, comme celle des coques. Le style Pixels garde ses deux morceaux de sprite par canon, que Godot regroupe déjà de lui-même.
  - Vérifié (canons chauds) : compilations Debug et `ExportRelease` sans avertissement, `lang.py --check` à 0. Une scène d'essai (hors du dépôt) à temps arrêté, avec 99 canons de trois races à trois degrés de chaleur et sous plusieurs angles, donne la même image avant et après dans les deux styles : 3 niveaux sur 255 d'écart au plus sur les lumières, contre 2 entre deux lancements de la même version. Appels de dessin de cette scène en « Lisse » : 103 avant, 5 après. `Sim` n'est pas touché.
  - Mesuré (canons chauds) : la grande bataille ci-dessus, deux lancements alternés de chaque version, même état `F4043261`. Lumières des capacités 4,1 et 5,1 ms avant, 3,0 et 2,8 après ; appels de dessin 125 et 121 avant, 50 et 52 après ; mémoire allouée par les lumières inchangée, à 8,9 Kio par image, contre 36,7 pour l'essai D. La machine était à une charge de 15 à 22 : l'image médiane (30,1 et 33,5 ms avant, 31,8 et 29,5 après) ne permet pas de conclure, et les 2 ms rendues à l'image restent celles de l'essai D.
  - Où passe le reste des lumières (2026-12-27, canons groupés, même grande bataille, une copie de travail qui chronomètre chaque partie). Temps du fil principal au processeur et non à l'horloge, car la machine était à une charge de 22 à 29 ; deux tours alternés, en ms par image :

    | Partie | Lisse | Pixels |
    |---|---|---|
    | Toutes les lumières des capacités | 3,1 et 3,2 | 1,9 et 2,1 |
    | dont particules (`PaintSpecks`) | 1,2 et 1,2 | 0,55 et 0,6 |
    | dont canons chauds, envoi compris | 0,8 et 0,8 | 0,6 et 0,7 |
    | dont autres lumières des coques | 0,4 et 0,4 | 0,3 et 0,3 |
    | dont frappes | 0,15 et 0,2 | 0,05 et 0,05 |

    - Le style « Lisse » coûte donc 1,1 ms de lumières de plus que « Pixels », dont un peu plus de la moitié en particules. Dans cette bataille ce sont surtout des étincelles (environ 156 par image) et des soudures (environ 95), à 2 ou 3 µs pièce, sans étape qui domine.
    - Optimisation des particules essayée, pas retenue : les lueurs (`ShapeBatch.Glow`) écrites directement, leurs angles calculés une fois, à géométrie identique au bit près. Seule, une lueur passe de 0,46 à 0,27 µs ; dans la bataille, trois tours alternés donnent 2,8 à 3,1 ms de lumières sans et 2,8 à 2,9 avec (un tour écarté, ses images ayant duré moitié plus). Au mieux 0,1 ms, pas plus que l'écart entre deux tours, pour un seuil fixé à 0,5. Aller plus loin demanderait de dessiner moins de particules, donc de changer l'image.
    - Piège de ces mesures : une particule vit un temps réel, pas un nombre d'images. Plus la machine est lente, moins il y en a par image, et moins elles semblent coûter : un premier tour, à 48 ms par image, donnait 0,57 ms de particules au lieu de 1,2. Ne comparer que des lancements dont l'image médiane est proche.
  - Fusion de `dev` (options refaites, nouveau salon, choix du mode, texte net, éperonnage) dans `batiments` le 2026-12-27. Les écrans arrivés entre-temps suivent le style du dessin : les planètes des scènes du choix du mode sont des boules de `PlanetView`, sur un calque sous les vaisseaux (`ModeStage`, `ground`) ; l'image « Style du dessin » des options montre une frégate dans le style choisi, un peu moins grossie, sans quoi le dessin lisse paraissait flou.
  - Vérifié après la fusion : 1 425 tests, 20 ignorés, 1 402 verts du premier coup et 3 en échec, passés relancés seuls. `FuzzTests.Battle_saves` et `GalaxyTests.A_forged_save_comes_back_within_bounds_and_its_battle_plays` ont une limite en temps réel, et la machine était à une charge de 25 pour 4 cœurs ; `MenuSecurityTests.What_the_list_shows_of_a_save…` n'en a pas, sa cause n'est pas établie (deux autres relances de sa classe passent, la branche ne touche pas aux sauvegardes). `lang.py --check` à 0 ; captures de la page « Graphique », de l'image du style et du choix du mode.
- Ciels, planètes et lueurs (2026-12-27, demande « améliorer un bon coup les graphismes »). Dessin seulement : ni les règles, ni les instantanés, ni le protocole ne changent.
  - Ciels : les sept fonds gardent leur lettre et leur thème, mais sont dessinés par des shaders (`Render/Cosmos.cs`) : nébuleuse, étoiles qui scintillent, voiles proches, soleils, trou noir. Nébuleuses et étoiles sont calculées une fois par bataille dans des textures de 1024×1024 qui se répètent. Remplace les calques de Foozle et Space Breaker (`assets/backdrops` et deux images de 5,5 Mo retirés).
  - Planètes : `Render/PlanetGlobe.cs`, huit types (tellurique, océan, désert, glace, lave, gazeuse, morte, toxique), en rotation, éclairées par le soleil du fond, avec nuages, atmosphère et anneaux. En bataille, sur la galaxie (type tiré du numéro de la planète) et au choix du mode.
  - Lueurs : `Battle/BattleScreen.Lights.cs` et `Render/GlowBatch.cs`, une couche additive en un seul appel pour les moteurs, les tirs, les rayons, le feu et les explosions. Option « Lueurs », coupée en « Basse ».
  - Galaxie : halo à la couleur du propriétaire, routes teintées entre deux planètes d'un même camp, planètes un peu plus grandes. Champs d'astéroïdes : poussière, gravier, rochers éclairés comme les coques et en rotation lente.
  - Piège : un matériau à `instance uniform` prend une place par objet dans un tampon partagé ; les centaines de rochers le remplissaient. Ils ont `Plating.Still`, le même shader sans ces paramètres.
  - Mesures (`--start=stress`, 1280×720, rendu logiciel llvmpipe, un lancement chacun, à prendre comme un ordre de grandeur) : lueurs 0,7 ms de processeur, rendu 43 → 55 ms. Même état de simulation. Pas mesuré sur une vraie carte graphique.
  - Suite, même jour, branche rebasée sur `dev` par fusion. Style « Lisse » : ciels, planètes, soleils et trou noir en tons continus, étoiles rondes sur des textures de 2048×2048 ; la planète tellurique est la boule de `PlanetView`. Style « Pixels » : tramage et gros pixels.
  - Sprites réalistes (demande « améliore aussi les sprites que j'avais rendus plus réalistes »). `Refine` : diagonales redressées avant le vote des couleurs (`Slant`), rainures plus creuses, occlusion plus large, arêtes usées, joints, rivets, grilles et trappes. `Plating` : ombres froides et lumières chaudes, reflet métallique, liseré, netteté, et une planche de microtôles (`Sim/Plates.cs`, 512×512, testée par `PlatesTests`) lue à la résolution de l'écran, sans rien ajouter à la mémoire des coques. Les astéroïdes ne la portent pas (`plated` à 0).
  - Cercles des planètes de la conquête galactique (demande du même jour) : `Galaxy/PlanetRing.cs`, un shader par planète : anneau lumineux du propriétaire, tirets pour une planète neutre, jauges de capture et de ralliement à tête brillante, crochets de sélection et de survol, onde d'alerte d'une bataille. Immobiles avec « Réduire les animations ».
  - Mesures contre `dev` (`--start=stress`, 1280×720, llvmpipe, 88 images, un lancement chacun) : rendu 63 → 97 ms, image 101 → 137 ms, dessin fin des 371 sprites 6,5 → 7,7 s, même état de simulation (CE4E83F5). Remplace la mesure ci-dessus. Pas mesuré sur une vraie carte graphique.
- Vaisseaux militaires et image finale (2026-12-27, demandes « continue à peaufiner, utilise les technos NVIDIA et AMD » et « un rework des vaisseaux, militaire, peu peint »). Dessin seulement : ni les règles, ni les instantanés, ni le protocole ne changent.
  - `Sim/Slab.cs` sculpte une coque en relief (plaques biseautées, tubes, rainures, panneaux, accessoires) et la rend en métal : usure des arêtes, coulures, peinture écaillée, métal bleui près des tuyères, occlusion. `Sim/Warships.cs` pose 18 classes sur trois familles de coques (`Warships.Races.cs`) : Kla'ed trapus à proue carrée, Nairan en dague, Nautolan en raie. Peinture à la couleur de la race (rouge, bleu, vert), jets et lampes aussi. Les pièces tombent à leur place : tout est en unités du monde.
  - Les Errants, la Sentinelle et la capsule de sauvetage gardent leurs dessins. Stations, tourelles et bâtiments des trois races passent aux mêmes aciers (`ShipForge.Colors`).
  - Option « Style des vaisseaux » : « Militaires » par défaut, « D'origine » pour les anciens ; prise en compte au lancement. Marche en « Lisse » et en « Pixels ».
  - `Render/Lens.cs` : AMD FSR 1 porté en shader Godot (EASU pour agrandir, RCAS pour la netteté), halo lumineux, ondes de choc des grandes explosions. Options « Rendu de la bataille » (50 à 150 %), « Netteté », « Halo lumineux ».
  - Pas fait : DLSS, FSR 2 et suivants demandent des vecteurs de mouvement et une profondeur, qu'un jeu 2D n'a pas. Sortie HDR : elle demanderait Direct3D 12 sous Windows et ne se juge pas sans écran HDR.
  - Piège : `CanvasLayer.CustomViewport` ne se remet pas à `null` (erreur du moteur) ; lui rendre la vue racine.
  - Mesures (`--start=stress`, 1280×720, llvmpipe, 48 images, un lancement chacun, même état 0BC3748C), rendu en ms : anciens vaisseaux sans effets 85, nouveaux sans effets 62, nouveaux avec halo et netteté 94, avec en plus un rendu à 50 % 47. Une page de sprites, comme avant. Pas mesuré sur une vraie carte graphique.
- Un style par camp (2026-12-27, demande « donner un style chacun pour chaque camps »). Dessin seulement.
  - Kla'ed (`Hammer`) : fer brut un peu rouillé, plaques rivetées, tuyaux apparents, grilles de fournaise et cheminées, tuyères carrées. Nairan (`Dagger`) : titane clair, coques lisses et effilées, lignes de lumière bleue, verrières, tuyères plates. Nautolan (`Ray`) : carapace sombre en plaques qui se chevauchent, vertèbres, cornes, veines et yeux verts, tuyères organiques.
  - Chaque camp a sa façon de faire la coque, la passerelle, les tourelles fixes, les flancs, les ailes, les tubes lance-torpilles, les antennes du brouilleur, l'éperon et le bouclier du rempart. Les matières (taches, usure, coulures, brillance) sont dans `Livery`. Les aciers des stations et des tourelles suivent.
- Gros vaisseaux massifs (2026-12-27, demandes « rendre les vaisseaux de haut tier plus swag et massif » et « tout en conservant un jeu opti »). Le Titan, le Léviathan et le Colosse sont redessinés et changent aussi en jeu.
  - Taille (rayon, demi-largeur) : Titan 152, 40 → 170, 78 ; Léviathan 208, 70 → 236, 112 ; Colosse 248, 78 → 290, 140. Emplacements des tourelles écartés d'autant. Un gros vaisseau en contourne un autre avec une marge proportionnelle à sa largeur (`Movement.WideRoom`), sinon deux Titans se frottaient en se croisant.
  - Dessin (`Yard.Regalia`, `Citadel`) : Kla'ed bélier denté, épaules blindées, cheminées et fournaises ; Nairan deux paires d'ailes en lame et nageoires ; Nautolan grandes cornes, côtes et plaques dorsales. Les dessins d'origine et ceux des Errants sont élargis (`Canvas.Widened`).
  - Équilibrage : plus larges, ils prenaient plus de tirs. Coque et bouclier dans la table : Titan 6 000, 3 500 → 6 600, 3 850 ; Léviathan 12 000, 7 000 → 13 800, 8 000 ; Colosse 30 000, 16 000 → 33 000, 17 500.
  - Protocole réseau 47 (46 pris par la PR 8) : le jeu de chaque joueur place lui-même les tourelles, une version précédente les dessinerait mal.
  - Optimisation : les flammes des moteurs étaient rangées par images de la taille du vaisseau, presque vides. `Assets.Pack` ne garde que la partie dessinée (`InkOf`) : 14,3 → 5,4 Mpx, page de 4096×4030 → 4096×1434, vaisseaux agrandis compris.
- Panneau de sélection en bataille (2026-12-27, demande « améliorer les compétences et les menus en jeu »).
  - Compétences en tuiles à icône (`Glyphs`, `HudTile`) : recharge en secondes et en balayage, nombre de vaisseaux prêts, mention « manuel ». Alt + 1 à 9 les lance ; clic droit : automatique ou à la main ; survol : description au-dessus des tuiles et portée sur le champ de bataille (12 cercles au plus).
  - Compétences, postures et ordres restent en bas du panneau, hors du défilement. Boutons Attaque et Stop ajoutés aux ordres. Jauges de coque et de bouclier, pour un vaisseau comme pour toute la sélection. Vaisseaux de la sélection en icônes.
  - Le détail a son conteneur à part : `Sync` recrée tout ce qui suit une partie changée, donc le mettre avec les tuiles les recréerait à chaque survol.
  - Le panneau s'arrête sous l'encart d'objectif quand les deux se croisent (1280 × 720).
  - Vu à l'écran en 1280 × 720, 1280 × 800 (anglais) et 1600 × 900. Pas vérifié : fluidité sur une vraie carte graphique.
- Panneau de sélection replié (2026-12-28, demande « avoir surtout quelque chose de pratique pour le joueur ») : pour ses propres vaisseaux, seulement le nom ou les classes, les jauges, l'état, les compétences et les ordres. « Plus de détails » montre le reste (rang, pièces, doctrine) ; le choix est gardé (`Settings.SelectionDetails`). Une doctrine à choisir garde son bouton.
  - Une compétence visée part sous le curseur à la deuxième pression de sa touche (Alt + chiffre, ou E) ; un deuxième clic sur sa tuile annule la visée.
- Scènes du choix du mode (2026-12-28, capture d'Augaton, « ils sont tous un peu uncanny »). Dessin seulement.
  - Cause : `ModeStage` posait la coque seule, sans tourelles ni hangar, et la dimensionnait en pixels de son image ; les coques militaires en ont environ deux fois plus que les anciennes, d'où des vaisseaux trop gros, empilés et troués.
  - `ShipArt` dessine maintenant ces vaisseaux avec leurs pièces, et les stations avec les leurs. Leur longueur vient du rayon de la classe (`ModeScenes.Length`), plus de l'image.
  - Peaufinage : flammes et lueurs des moteurs, ombres portées, tirs avec éclair au départ et à l'impact, braises sur les épaves, léger balancement (immobile avec « Réduire les animations »), vaisseaux replacés pour ne plus se toucher. Environ 0,8 ms de processeur par dessin, 20 fois par seconde.
  - Sur la coque, un emplacement vide est un capot blindé et un hangar des portes fermées (`Yard.Socket`) : plus de trou noir vu de loin, dans les icônes ou une fois la pièce détruite.
- Interface de bataille allégée (2026-12-28, demande « rend le menu en jeu simple, efficace »).
  - Rien de sélectionné : pas de cadre (il ne reste que les groupes, s'il y en a). Files de production vides : rien n'est affiché. Titres « Radar » et « Capacités » retirés.
  - Un clic sur sa station ouvre la production, et la referme quand on la quitte (`Hud.FollowStation`) , même après un changement d'onglet. Ouverte à la main, elle reste ouverte.
  - Panneau replié : bouclier et coque sur une ligne, en pourcentage ; l'état n'est dit que pour un repli. L'automatique des capacités est la tuile « Auto » au bout des capacités.
  - Mercenaires à droite des onglets ; héros dans la même grille que les vaisseaux.
  - Seul l'onglet ouvert est recalculé (10 fois par seconde) ; fermé, seules les files le sont.
- Interface de bataille minimaliste (2026-12-28, demande « Menu minimaliste in game ? (Car elle reste grande et envahissante) »).
  - Plus de barre en haut : crédits et revenu à gauche ; objectif, pause, vitesse et menu en icônes à droite. La vitesse est un seul bouton (clic : plus vite, clic droit : moins vite).
  - L'objectif disparaît après 9 s ; le drapeau en haut à droite le rouvre. « Inactifs » et « Alerte » n'apparaissent au-dessus de la minicarte que s'il y en a.
  - Messages en haut à gauche : 330 px de large au plus au lieu de 520, texte plus petit (la carte de la galaxie garde les siens).
  - Tuiles de 36 px sans texte ; le nom et la touche sont dans l'infobulle. Replié, la posture est une tuile qui passe à la suivante ; « … » montre les quatre et le reste.
  - Production : trois icônes avec leur nombre en cours et leur avancement. Ouverte, une grille d'icônes avec les prix ; le nom, le prix et la durée du bouton survolé s'écrivent aussitôt en haut. La file est au-dessus des boutons, qui ne bougent donc pas sous le pointeur.
  - Le bouton de niveau d'un bâtiment ne se montre que s'il ne manque que des crédits.
  - Surface couverte en 1280 × 720, objectif fermé : 14,6 → 4,2 % sans sélection, 33 → 13 % avec une flotte de sept classes, 35 → 14 % station ouverte (rectangles des panneaux mesurés sur les captures).
  - Coût de l'interface (`--start=stress`, un lancement chacun, même machine) : 0,89 → 0,95 ms production ouverte, 0,71 → 0,67 ms fermée : inchangé.
- Interface de bataille encore réduite (2026-12-28, « Sa reste encore un peu envahissants ? »), à la suite de la précédente, dont les tailles ci-dessus sont dépassées.
  - Sélection, réserve, crédits et production fermée sans cadre : seules les tuiles (32 px) restent, le vide entre elles laisse cliquer la carte.
  - Ordres, posture et « Auto » n'apparaissent qu'au survol de la sélection, au-dessus, pour que rien ne bouge sous le pointeur. La doctrine à choisir allume « … ».
  - Sa station sélectionnée : son nom et deux fines jauges, le reste dans « … ».
  - Menu de construction ouvert un peu agrandi (« peut être agrandir un peu le menu de construction ? (Pour avoir les infos) ») : 510 px, chaque bouton montre son nom, son prix et sa durée, ou pourquoi il est refusé, sans survol.
  - Minicarte 150 × 100 et translucide, deux messages au plus, objectif 6 s.
  - Surface couverte en 1280 × 720 : 2,8 % sans sélection, 5 % avec sept classes, 14 % station ouverte.
- Interface vérifiée en campagne, spectateur et rediffusion (2026-12-28).
  - Campagne : rien de mal placé, seul « Retraite » est réduit à la taille des autres boutons.
  - Spectateur : production, réserve et « Inactifs » retirés, ils ne servaient à rien. Corrigé : la vue d'un camp montrait la carte vide et les crédits du premier camp, parce que l'écran restait sur les yeux de celui-ci (`Session.Spectate` appelle `BattleScreen.ViewAs`). Si rien du camp choisi n'est à l'écran, la vue va à sa station. « Tout voir » n'affiche plus de crédits.
  - Rediffusion : barre centrée de 524 px au lieu de toute la largeur, une seule rangée d'icônes, le titre de la bataille dans l'infobulle du temps.
- Ouverture refaite (2026-12-28, demande « un truc plus de AAA ») : une seule scène continue au lieu de trois cartes sur fond noir.
  - `Vista` : planète de nuit, villes allumées, soleil qui se lève. Un seul shader plein écran sur deux images précalculées, ciel 4096 × 2304 et sol 8192 × 2048, importées en BC7. Pour les refaire, depuis `godot/tools/opening` (`numba`, `numpy`, `scipy`, `pillow`) : `python3 sky.py ../../Game/assets/opening/sky.webp 4096 2 80` et `python3 ground.py ../../Game/assets/opening/planet.webp 8192`.
  - Pas de vaisseaux sur l'écran titre (choix d'Augaton).
  - Passage au menu : le menu est construit derrière le titre, puis caché et en pause, avant « Appuie sur une touche ». La touche fait glisser le titre jusqu'à sa place dans l'accueil pendant que la planète descend et que les entrées apparaissent une à une (`Intro.Lift`, `Menu.Arrive`).
  - `Wordmark` : titre en métal, lettres tracées puis converties en champ de distance, net à toute taille. Il remplace le logo en pixels dans l'ouverture, l'écran de chargement et l'accueil. `boot.png` garde l'ancien.
  - `Credits` : une seule liste de noms pour l'ouverture et la page Crédits, dont les noms ouvrent leur page web.
  - Une touche pendant les noms mène au menu dès que le jeu est chargé ; sans touche, le titre attend « Appuie sur une touche ». `--intro` passe seul au menu.
  - Mouvement réduit : fondus seuls, sans dérive ni glissement du titre.
  - Mesurer en rendu logiciel avec `compress/mode=0` sur ces deux images : le BC7 y est décodé par le processeur. Pas vérifié : une vraie carte graphique.
- **Bâtiments militaires (2026-12-28).** Stations, pièces, tourelles, bâtiments et lance stellaire sont sculptés comme les coques (`Sim/Strongholds.cs`, un style par race dans `Sim/Strongholds.Races.cs`) : octogones rivetés et fournaises, lames lisses, carapace, forteresse carrée, ferraille à épines, cristaux, ruche, anneaux de machines.
  - Les places des pièces, les rayons et les règles ne changent pas. Les Errants, et les trois races d'origine avec les vaisseaux « D'origine », gardent les anciens dessins (`ShipForge.Structures.cs`).
  - Mesuré en version optimisée, sans carte graphique : environ 0,7 s de plus au démarrage (13 s auparavant), page de sprites de 5,6 à 6,2 Mpx, autant de sprites, même cadence dans la scène de charge.
- **Didacticiels remis à jour (2026-12-29)**, rejoués en entier avec l'interface en icônes.
  - Un cadre ambre (`Ui/Beacon.cs`) entoure ce que l'étape demande : icône des bâtiments puis mine, frégate, réserve, station ennemie ou minicarte, onglet, planète, « Convaincre ». Chaque étape donne le sien (`Step.Spot`), les écrans disent où (`Hud.Coach.cs`, `GalaxyHud.Coach.cs`).
  - Bataille : « Sélectionner » voulait bien de la station, et l'étape suivante bloquait ; il faut maintenant un vaisseau. Gagner avant la dernière étape termine le didacticiel. L'écran de fin porte la conclusion, que la carte des étapes recouvrait.
  - Campagne : l'étape « Envoyer » dit de fermer la liste, qui cachait Orin, et de revenir à l'onglet « Planète » (sinon « Aucun vaisseau choisi ») ; « Convaincre » de même. L'invite de bataille n'est plus recouverte. L'étape 7 dit comment lancer sa flotte.
  - La carte des étapes se cache derrière un dialogue et se ferme une fois le didacticiel fini. L'onglet « Négociation », vide au didacticiel, y est retiré.
  - Aide « Commandes » : capacités, réserve et construction décrites avec les icônes actuelles.
  - Hors didacticiel : `Ctrl + A` gardait la station dans la sélection ; l'infobulle d'une planète pouvait prendre toute la hauteur de l'écran.
- Qualité graphique (2026-12-29, demandée par l'utilisateur pour les PC modestes ; branche `claude/project-thread-w176lm`). « Qualité » existait avec trois niveaux ; « Basse » imposait le dessin en pixels et aucun niveau ne touchait à la résolution.
  - Quatre niveaux : Minimale (l'ancienne « Basse », dessin en pixels), Basse (vaisseaux lisses, lueurs gardées, sans halo ni netteté, effets réduits, brouillard allégé), Équilibrée (par défaut, inchangée), Maximale. Les deux premiers mettent le rendu de la bataille sur « Automatique ». Un réglage de résolution choisi à la main fait sortir du niveau.
  - Rendu « Automatique » (`Sim/RenderPace.cs`, testé) : de 100 à 50 % en six crans, d'après le temps de la carte graphique sur 30 images, pour tenir 60 images par seconde (ou la limite du joueur si elle est plus basse). Il descend tout de suite, ne remonte qu'après un temps calme, de plus en plus long s'il doit redescendre. Sans mesure possible, 67 %. L'interface reste à la pleine résolution.
  - Sans halo, l'image finale ne calcule plus les réductions de l'écran dont lui seul se sert.
  - Mesuré sans carte graphique (rendu logiciel, `--start=stress`, un lancement chacun), par image : Équilibrée 133 à 135 ms, Basse 79 ms, Minimale 55 ms. Les plus chers : halo et netteté, puis le dessin lisse.
  - Vérifié : 1 619 tests verts, 21 mesures ignorées, Vulkan et OpenGL, page en français et en anglais. Pas vérifié : une vraie carte graphique.
