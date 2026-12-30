# Versions et lots transverses

Numéros de version, vérifications à l'écran, lots qui touchent à plusieurs domaines. Entrées dans l'ordre où elles ont été écrites, la plus récente en dernier.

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
- Version 2.8.0 (2026-12-09) : nomades à trois niveaux, raids de camp et mercenaires (protocole 29, câblage des commandes 9), écran de fin de l'abandon en équipe, nom de sauvegarde traduit, essai réel par le relais et vérification à l'écran des lots 2.6 et 2.7 (entrées ci-dessus). Suite : 1099 tests, build sans avertissement, 0 texte sans traduction. Les serveurs dédiés `--server` sont à réinstaller en 2.8.0.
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
- Version 2.10.0 (2026-12-09) : règles de mélange du son (variations de hauteur, distance, effacement de la musique, couches de bataille sur la mesure), aide en jeu pour les nomades, les flottes, la mini-carte, le menu et l'abandon, menu de campagne avec abandon grisé, mini-carte lisible en palette adaptée (entrées ci-dessus). Pas de changement de protocole (29) ni de simulation. Suite : 1100 tests, build sans avertissement, 0 texte sans traduction. Mélange du son jamais écouté : à juger à l'oreille.
- Peaufinage (2026-12-23, demande « peaufiné le jeu ? », trois retouches validées une à une ; branche `peaufinage`, depuis `raids-capture`). Vérifié avant : compilation sans avertissement, `lang.py --check` à 0, suite complète en Release 1281 réussis (dont un test temporaire de blocage, retiré ensuite : 1280), captures gamescope 1920×1080 des écrans récents (diplomatie, objectifs communs, antiques, fantômes, alerte de capture) en français et en anglais.
  - Profondeur des grosses coques : la coque d'un vaisseau est à `Z(Ship) + 2 × rayon` ; le Léviathan (260) et le Colosse (310) montaient à 1 520 et 1 620, au-dessus des tirs (1 500) et des appareils (1 400), qui passaient dessous. Les bandes `Depth.Craft` et `Depth.Shot` passent de 28 et 30 à 34 et 36 (1 700 et 1 800), au-dessus de la plus grosse coque ; rien d'autre ne se place entre 28 et 40 (les couches relatives à `Depth.Fx` et au sol ne bougent pas). Pas vu à l'écran : les rayons et faisceaux se dessinent sur la couche des effets (`DrawEffects`, `Depth.Fx` = 2 000), déjà au-dessus de toute coque, donc la capture de `--start=stress` ne prouve rien ; seuls les sprites de tirs et les appareils changent de bande. L'argument est l'arithmétique (1 620 < 1 700 < 1 800), et la capture montre seulement qu'aucune couche n'a disparu. Pas de test : le rendu est côté Game, que xUnit ne couvre pas.
  - Carte de proposition d'une IA (`GalaxyHud.Contacts.cs`) : elle se posait à 64 px du haut, sous la barre, où le bandeau « En pause » (centré, à 64 aussi) cachait son titre ; elle se pose maintenant sous le bandeau quand il est visible, comme les messages en haut à gauche.
  - Journal de dialogue de la diplomatie (`LinePart`) : une ligne sans orateur (un événement : « Nautolan t'envoie 300 crédits… », « Objectif commun… ») gardait la colonne vide du nom, 110 px plus l'espacement, et commençait donc loin de la bordure du cadre ; sans orateur, la ligne prend toute la largeur.
  - Non touché : le cadre de la diplomatie laisse environ 170 px vides à droite du journal en 1920×1080 (le journal s'arrête avant le bord du cadre) ; à regarder avec l'échelle d'interface avant d'y changer quoi que ce soit.
- Version 2.11.0 (2026-12-23) : les sept chantiers de campagne (plafond de flotte de l'empire et construction groupée, Académie militaire, raids du mode Nombreux, fantômes, recherches antiques, diplomatie à mémoire des actes) avec leurs suites : mercenaires, courbe de survie adoucie, objectifs communs « défendre une planète » et « détruire une flotte », capture d'une flotte isolée par un raid, peaufinage de trois détails d'affichage (entrées ci-dessus). Protocole 29 → 38 : les serveurs dédiés `--server` sont à réinstaller ; le relais compare seulement le protocole de l'hôte à celui du joueur, il n'a pas à être mis à jour pour que les parties s'y connectent. Suite complète en Release sur le commit de la passe de sécurité (3ceded2) : 1294 réussis, build sans avertissement, 0 texte sans traduction, protocole toujours 38. Le tag se pose sur ce commit ou après, jamais sur « Version 2.11.0 » (cfc7b89), qui n'a pas ces correctifs. Jamais joué en entier par l'utilisateur : le ressenti des chantiers de campagne reste à juger.
- Lot de correctifs sûrs après l'audit du jeu (2026-12-23, demande « lance le lot de correctifs sûrs » ; branche `lot-sur`, depuis `dev` 4c50d25 ; rien de fusionné ni poussé). Quatre relectures en lecture seule (bataille, campagne, interface, code et dépôt) ont fourni la liste ; ce lot n'en prend que ce qui ne change aucune règle de campagne, aucun format ni numéro de protocole.
  - Budget des vagues (`Survival.Compose`, `Attrition.Compose`) : une vague débitait `Defs[c].Cost`, le prix d'un escadron (éclaireur 400 pour 3, chasseur 300 pour 4, bombardier 500 pour 3, corvette 450 pour 2), pour un seul vaisseau posé ; la vague 1 n'était qu'un éclaireur et les essaims pesaient 2,5 à 4 fois moins que leur budget. Elle lit maintenant `Ships.UnitValue`, comme le score et les primes. Mesuré (`BALANCE=1`, 24 parties chacune, même banc avant et après) : Survie, vague moyenne 17,8 → 16,9 et 21,9 → 21,2 min ; Attrition, médiane 11 → 13 min, renforts moyens 11,5 → 12,8. Le test `A_wave_spends_its_budget_by_the_value_of_each_ship_not_of_its_squad` échoue sans le correctif (vague 1 = un éclaireur seul). La courbe adoucie du 2026-12-11 avait été calculée sur ce budget : à rejouer pour juger la sensation des premières vagues.
  - Touches : « Commandes » refuse F1 à F4 (signets de la vue, lus avant toute action reconfigurable : une commande liée à F2 ne partait jamais) ; les info-bulles des tiroirs de la galaxie, l'infobulle de pause de la rediffusion et trois textes d'aide (capacité, diplomatie) donnent la touche que le joueur a choisie (`Bindings.Label`), non plus E, T, F, J ou Espace en dur. Pas ajouté : des touches de vitesse (fonction nouvelle, trois écrans et leurs gardes réseau).
  - Galaxie : le bouton « Aide » de la barre du haut est retiré (doublon de Menu → Aide → « Carte et règles », absent de la barre de bataille, et il aggravait le débordement à 1280). Avec les couleurs adaptées, une planète porte la forme de son camp à l'opposé de l'emblème de sa race, et un marqueur de flotte la porte à côté du compte (jusque-là deux camps d'une même race ne différaient que par la couleur) ; vu en 1920 × 1080 sous gamescope.
  - Tests : les 20 tests de mesure qui passaient sans rien exécuter (`if (Environment…) return;`) deviennent `[Measure("BALANCE")]` & co (`Sim.Tests/Measure.cs`) et sont ignorés, avec leur variable dans le message, au lieu d'être comptés réussis : 1 307 réussis, 20 ignorés, 1 327 en tout. `GalaxyStateCoverageTests` : chaque champ de `Galaxy` est dans `SavedGalaxy` ou dans la liste des quatre champs que la sauvegarde laisse volontairement (`Battles`, `Events`, `DiploChanges`, `Tutorial`) ; un champ ajouté et oublié fait échouer le test.
  - Crédits : `CREDITS.md` cite les sons Kenney et les deux polices ; `assets/credits/*.txt` entre dans le filtre d'inclusion des deux préréglages d'export (`all_resources` laissait tous les textes de licence hors de l'exécutable : zéro dans l'export précédent, cinq dans un pack d'essai maintenant). PLAN : étapes 5 et 6 remises à jour (touches reconfigurables faites, version courante, Windows démarré par la CI).
  - Non fait, volontairement : le troc groupé (`DealKind.Bundle`) : le retirer proprement touche les réponses de l'IA, trois textes de l'écran et quatre fichiers de test, et laisse l'octet `Terms` sur le fil ; la garde réflexive de l'instantané de bataille (`Entity` : environ 129 champs, il faut décider champ par champ lesquels se répliquent) ; le reste de l'audit (fusion des trois frappes de planète, des antiques et du laboratoire, de « aider ma planète » et de l'objectif « défendre » ; ratios de la Corvette, du Tir de barrage, du canon ionique, des niveaux 4 et 5 ; archivage de la version web ; scission de ce fichier).
  - Vérifié : build Debug du jeu sans avertissement et export d'un pack (compilation ExportRelease) sans erreur, `lang.py --check` 0 sur 2 801, suite complète Release 0 échec.
- Version 2.12.0 (2026-12-27, demande « fusionne dev dans main et publie la version ») : tout ce que `dev` a reçu depuis la 2.11.0, entrées dans les fichiers de chaque sujet. Batailles : collisions entre coques et Éperonneur, tourelles et armes neuves sur les grands vaisseaux, rayon spinal du Titan dans l'axe, prix et puissances recalés, lumière, fumée, feu et épaves, options graphiques. Campagne : victoire par contrôle, raids et capture en nomades « Rares », Lance du Premier Âge et accord groupé retirés. Interface : HUD en plaques, reprise à l'accueil, choix du mode sur tout l'écran, nouveau salon.
  - Protocole 38 → 43 : les serveurs dédiés `--server` sont à réinstaller, et tous les joueurs d'une partie doivent avoir la 2.12.0. Le relais (`Relay.Wire`) n'a pas changé. Formats de sauvegarde inchangés (bataille 1, galaxie 2) ; aucune sauvegarde de la 2.11.0 n'a été rouverte pour l'occasion.
  - Vérifié sur `dev` 86aae54, avant le commit de version : suite complète, exports Linux et Windows, démarrages et installeur, en CI. L'étiquette se pose sur le commit de version, une fois la CI de `main` verte.
- Version 2.13.0 (2026-12-27, demande « push et sortir sous une nouvelle version le tout ») : tout ce que `dev` a reçu depuis la 2.12.0, PR 1 à 7 comprises, entrées dans les fichiers de chaque sujet. Vaisseaux redessinés par camp, style « Lisse », ciels, planètes et carte de la galaxie, FSR 1 ; événements en pleine bataille ; vaisseaux exclusifs ; niveaux de station plus longs, prix relevés et races rééquilibrées ; options refaites, texte net ; passe de sécurité et de performance.
  - Protocole 43 → 45 : les serveurs dédiés `--server` sont à réinstaller, et tous les joueurs d'une partie doivent avoir la 2.13.0. Sauvegardes de bataille 1 → 3 (les anciennes se lisent), galaxie toujours 2, rediffusions 5 → 7 ; aucune sauvegarde de la 2.12.0 n'a été rouverte pour l'occasion.
  - Pas vérifié : fluidité sur une vraie carte graphique, partie en réseau avec les événements, équilibrage en campagne.
- Cinq nouvelles races (2026-12-28, demande « Proposer aussi plus de race ? (Une variété bien plus grande) », puis « faut un style pour chaque race » et « soit bâtiment exclusif soit vaisseaux exclusif ») : Orghast, Vahri, Aelith, Xyrr, Mékhane. Chacune a ses coques (`Sim/Warships.Newcomers.cs`), ses stations et bâtiments (`ShipForge.Newcomers.cs`), son emblème, trois héros aux compétences existantes et une seule exclusivité : Intercepteur (Vahri) et Couveuse (Xyrr) pour les vaisseaux ; Mur-rempart (Orghast, attire les tirs), Aiguille de cristal (Aelith, rayon à 700) et Relais (Mékhane, capacités ×1,5 autour) pour les bâtiments, un par planète en campagne.
  - Camp et race ne se confondent plus au-delà des Errants : une nouvelle race prend une place par `Lobby.SideOf`, et le bac à sable lui trouve un camp libre (`Commands.SeatFor`).
  - Chargement : au démarrage, seulement les trois races d'origine et les Errants, comme avant. Les autres se dessinent quand elles servent (`Assets.Need`) : dès le salon, au codex, ou sous l'écran de chargement d'une bataille ou d'une campagne. Une race pas encore prête montre les dessins des Kla'ed, jamais d'erreur.
  - Les coques des Aelith et des Xyrr sont en cristal et en chitine, pas en métal nu : le test qui limite la part de couleur leur en laisse plus (0,7 contre 0,25).
  - Mesuré avant et après, sans carte graphique : démarrage 32,7 et 33,8 s, mémoire au menu 1 013 à 1 020 et 1 032 Mo, scène de mesure 1,6 et 1,6 ms par pas ; trois parties de 25 min entre races d'origine finissent exactement dans le même état. Deux nouvelles races à dessiner avant une bataille : 18 s sur cette machine lente en Debug.
  - Pas vérifié : vraie carte graphique, partie en réseau à deux machines, avatars de diplomatie (PR 8) pour ces races.
- Atouts de race (2026-12-28) : voir `combat.md`, `equilibrage.md` et `reseau.md`.
  - Durée d'un pas de simulation avant et après, six scènes de `PerfTests` : 1,02 → 1,07 ms, 0,87 → 0,91, 0,88 → 0,95, 2,19 → 2,25, 0,13 → 0,13, 1,69 → 1,67. Allocations par pas : de −2 à +24 % (5,7 → 7,1 Kio dans la plus grosse bataille).
  - Vu en capture (rendu logiciel) : les huit atouts sur un Titan, le module de quatre races sur un Colosse, la fiche du codex. Pas vérifié : vraie carte graphique, partie en réseau à deux machines.
- Version 2.14.0 (2026-12-28, demande « fais une nouvelle version de dev jusqu'a main ») : tout ce que `dev` a reçu depuis la 2.13.0, PR 8 à 13 comprises, entrées dans les fichiers de chaque sujet. Cinq nouvelles races (huit en tout), atouts de race sur le Titan, le Léviathan et le Colosse, redessinés plus massifs ; menu de diplomatie avec un chef de guerre animé par race et une table de négociation ; petits vaisseaux selon leur rôle, compétences propres à la Corvette, à l'Artillerie et à l'Éperonneur ; panneau de sélection refait. Bannière du README refaite avec les rendus du jeu, sans texte français puisque le README anglais la montre aussi.
  - La 2.13.0 n'a jamais reçu d'étiquette : elle est passée sur `main` sans release GitHub. La 2.14.0 est donc la première version publiée depuis la 2.12.0, et contient les deux.
  - Protocole 45 → 54 (43 pour la 2.12.0) : les serveurs dédiés `--server` sont à réinstaller, et tous les joueurs d'une partie doivent avoir la 2.14.0. Le relais n'a pas changé de format ; le réinstaller apporte seulement deux correctifs de sécurité faits après la 2.12.0 (limites par réseau en IPv6, jetons d'un générateur sûr). Numéros de sauvegarde inchangés depuis la 2.13.0 (bataille 3, galaxie 2), rediffusions 7 ; aucune sauvegarde d'une version précédente n'a été rouverte pour l'occasion.
  - Pas vérifié : vraie carte graphique, partie en réseau à deux machines.
- Bac à sable, nouvelles races (2026-12-28, demande « placer au clic ne marche pas sur les nouvelles races ? ») : le bouton « Placer au clic » se grisait sans explication le temps de dessiner la race choisie, et restait gris si on revenait à une race déjà prête. Il reste utilisable et annonce la préparation ; un clic sur la carte place l'élément dès que la race est prête.
  - Une race qui arrive en cours de bataille (placée par un autre joueur, rediffusion) se dessine à ce moment-là, et ses vaisseaux prennent alors leurs vraies coques au lieu de garder celles des Kla'ed.
  - Limite inchangée : six camps à la fois (`Lobby.MaxSeats`), donc six races sur la même carte, Errants en plus.
- Version 2.15.0 (2026-12-30, demande « Sors la version ») : tout ce que `dev` a reçu depuis la 2.14.0, PR 14 à 33, entrées dans les fichiers de chaque sujet. Missions « Opération Cendres » ; négociation entre joueurs humains ; interface de bataille en icônes ; ouverture, accueil et crédits refaits ; bâtiments dans le style de chaque race et chantiers animés ; sons par race, explosions enregistrées et musiques de compositeurs ; IA qui sortent leurs Titans et races rééquilibrées ; niveaux de qualité graphique ; didacticiels remis à jour ; plantage à la fermeture et plantage d'arme de Titan corrigés.
  - Protocole 54 → 55, commandes 25 → 26, instantanés de galaxie 17 → 18 : les serveurs dédiés `--server` sont à réinstaller, et tous les joueurs d'une partie doivent avoir la 2.15.0. Le relais n'a pas changé de format. Sauvegardes de bataille 3 → 4 (les formats 1 et 3 se lisent), galaxie toujours 2, rediffusions toujours 7.
  - Pas vérifié : vraie carte graphique, partie en réseau à deux machines, sons et musiques à l'oreille.
