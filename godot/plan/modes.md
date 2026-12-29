# Modes de bataille

Survie, contrôle de zone, assaut, régicide, chasse au Colosse, convoi, attrition ; raid. Entrées dans l'ordre où elles ont été écrites, la plus récente en dernier.

- Raid : en escarmouche (case du menu, cochée par défaut), un Colosse neutre (faction des
  Errants, non jouable) garde le point de la carte le plus loin des stations. Il frappe quiconque
  approche ; ses quatre générateurs de bouclier sont la clé. Le premier à l'abattre gagne
  8 000 crédits et un niveau de recherche. L'IA le chasse quand elle peut l'abattre et se tient
  hors de son coin jusque-là (« IA et équilibre », 2026-11-19).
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
  2 soutiens, 2 croiseurs, depuis le 2026-12-25) et 30 cr/s
  de plus. La défense gagne si une station tient au bout du temps (15 min), l'attaque en les détruisant toutes. L'IA
  défend sans sortir ; en attaque, une vague dès 5 000 cr de vaisseaux prêts (oisifs ou encore en route vers le point
  de ralliement), tout dans les 3 dernières minutes. Entre IA : 67 victoires de la défense, 53 de l'attaque sur 120
  (« Équilibrage », 2026-12-25).
- Régicide : chaque camp commence avec son amiral (héros) pour vaisseau amiral, couronné, connu de tous sur la
  minicarte, jamais reconstruit ; le perdre élimine le camp, dont tout s'autodétruit sans prime. La dernière équipe
  avec un vaisseau amiral gagne, les stations ne décident rien. L'IA le garde à 900 de sa station, sur le flanc
  opposé aux ennemis, avec une escorte de 2 à 6 vaisseaux ; ses vagues plongent sur un vaisseau amiral ennemi en vue,
  et après 20 min elle y jette tout. Mort subite à 25 min (annoncée 2 min avant) : les vaisseaux amiraux perdent
  les trois quarts de leurs boucliers (tous, avant le 2026-11-19) et plus rien ne répare ni leur coque ni leurs
  boucliers. Entre IA : 13 parties sur 15 finies en 60 min (médiane 35 min),
  contre 9 avant tir concentré et mort subite ; les nulles restantes opposent Kla'ed et Nautolan.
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
- Retiré : le port franc, une station neutre au centre des escarmouches qui rendait les mercenaires moins chers à qui la
  tenait (ajouté puis retiré le 2026-12-26, à la demande de l'utilisateur). Code et mesures dans 87239e6 ; protocole et
  formats reviennent à leurs numéros d'avant (39, instantanés 21, rejeux 5, sauvegardes de bataille 1). La
  pré-version `dev-build` du 2026-12-26 a porté 40, 22, 6 et 2 avec le port : le prochain changement de format les saute.
- Événements en pleine bataille (2026-12-27, choisi par l'utilisateur parmi quatre idées ; `Sim/Happenings.cs`) : escarmouche, régicide et
  chasse au Colosse ; case « Événements » du salon, cochée par défaut. Le premier est annoncé à 4 min, les suivants 3 à 4 min après la fin du
  précédent, 30 s d'avance, jamais deux fois le même de suite, tirés sur un générateur à part.
  - Flotte à la dérive : tenir sa place (320) 12 s la donne, à 60 % de coque et sans bouclier. Placée loin des stations et à distance égale autant
    que possible. Valeur 1 500 cr plus 100 par minute, 8 000 au plus ; perdue après 2 min si personne n'y est.
  - Cargo des Errants, dès 8 min : un Transporteur et 1 à 5 frégates traversent la carte loin des stations, connu de tous ; la même valeur en crédits à qui l'abat.
  - Éruption stellaire : tous les boucliers à zéro pendant 20 s, bâtiments compris.
  - L'IA Normale et Difficile envoie un groupe vers la flotte ou le cargo si rien ne menace sa station ; la Facile reste chez elle. Aucune IA ne prépare l'éruption.
  - Mesure (42 parties entre IA Normales avec raid, sans puis avec événements) : durée médiane 49 → 42 min, premières pertes 11,2 → 8,9 min ;
    victoires Kla'ed 16 → 11, Nairan 13 → 14, Nautolan 13 → 17, trop peu de parties pour juger des races. Flottes saisies 97 fois sur 127 ;
    cargos abattus 7 fois sur 88 : l'IA y va peu. `EVENTS=1` les active dans les bancs `BALANCE=1`.
  - Protocole 45, instantanés 25, rediffusions 7, sauvegardes de bataille 3 (les anciennes se lisent encore, sans événements).
- Missions scénarisées (2026-12-29, idée acceptée par l'utilisateur, prévue pour la version d'après la prochaine ; `Sim/Missions/`) : « Opération Cendres »,
  quatre batailles en solo ouvertes l'une après l'autre, trois difficultés chacune. Les chefs de guerre de la diplomatie parlent au briefing
  (`Ui/Menu.Missions.cs`), pendant la bataille (`Ui/Transmission.cs`, en haut à gauche, s'efface seul, un clic passe) et à l'écran de fin.
  - `MissionRun` tient le scénario : répliques, objectifs, repère sur la carte, compte à rebours. `Modes` lui donne la main (`World.Script`).
    Pas de réseau ni de rediffusion.
  - Sauvegarde en cours de mission (2026-12-29, demandée par l'utilisateur) : comme une bataille de salon (nommée, F5 / F9, automatique en partant,
    « Continuer »). L'état de `MissionRun` part avec le monde ; ses déclencheurs, du code, sont refaits par `Plot` à la lecture (champ `[Unsaved]`) et
    `fired` dit lesquels ont déjà servi. Une mission dont le nombre de déclencheurs a changé refuse la sauvegarde. Format des sauvegardes de bataille 4
    (l'identifiant de la mission dans l'en-tête) ; les formats 1 et 3 se lisent encore.
  - Missions : tenir une station 5 min puis abattre Kesh ; escorter trois transporteurs ; raser trois docks et retourner Sirra Vane à 50 % de coque ;
    prendre la forge de Vorrak avec une base, Karrag puis Sirra en renfort.
  - Mesure (`BALANCE=1`, `MissionTests.Measures_missions`, joueur automatique, 8 graines par case, victoires en Facile / Normale / Difficile) :
    braise 8 / 8 / 6, convoi 8 / 8 / 8, prime 8 / 8 / 7, forge 8 / 7 / 2. Sans jouer, seule « La première braise » en Facile se gagne.
    La forge affronte une IA Facile, sauf en Difficile (Normale) ; à niveau égal, le joueur automatique la perdait plus d'une fois sur deux.
    Forge adoucie en Difficile le 2026-12-29 : les renforts de Karrag arrivent toutes les 200 s au lieu de 300, à partir de 500 s. Sur 64 graines, de 12
    à 36 victoires (32 premières : 6 puis 21 ; 32 neuves : 6 puis 15). Facile et Normale inchangées (7 et 8 sur 8). Écartés sur 32 graines :
    9 000 crédits au départ (5), forge à coque ×1,2 (7), renforts toutes les 240 s (9).
  - Profil : la plus haute difficulté gagnée par mission, deux succès. Vérification : `--start=mission`, `--menu=missions`, `--mission=braise|convoi|prime|forge`, `--level=easy|normal|hard`.
  - Ouvert : équilibre jugé par un joueur automatique seulement.
