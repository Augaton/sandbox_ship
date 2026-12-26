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
- Port franc (2026-12-26, à la demande de l'utilisateur : « sur les escarmouche, ajouter le batiment au centre comme sur
  empire at war ? » ; branche `port-franc`, depuis `dev` d5079ff) : une station neutre au centre exact de la carte, d'après
  les docks marchands d'Empire at War. Escarmouche standard seule, case du salon cochée par défaut (`LobbySettings.FreePort`,
  `SkirmishOptions.FreePort`) ; ni autres modes, ni bac à sable, ni batailles de campagne.
  - Règle (`Sim/Modes/FreePorts.cs`) : c'est une balise du contrôle de zone (`ZoneControl.Hold`, partagé : rayon 320, 12 s,
    gelée si deux camps y sont), un lieu et non une entité : rien ne lui tire dessus ni ne la heurte. Tant qu'un camp la
    tient, toute l'équipe engage ses mercenaires à 1,25 fois le prix au lieu de 2,5 (`Structures.HireCost`). Aucune structure
    à moins de 175 de son centre, aucun champ d'astéroïdes ni terrain dessous.
  - IA (Normale et Difficile) : `FreePorts.Think` y envoie ses vaisseaux inactifs les plus proches, au moins 500 crédits de
    valeur et 1,2 fois les ennemis vus autour, jamais plus de la moitié de ce qui attend, et plus rien après son assaut
    final. Ceux qui y sont restent en garde (`Posted`), hors des rappels et des raids. Le port tenu et son chantier
    occupé, elle engage des mercenaires.
  - Écran : la station des Errants de niveau 3 sous l'anneau de capture, un bandeau en haut (à qui il est, prix des
    mercenaires), les annonces de prise et de perte, un anneau doré sur l'aperçu du salon.
  - Formats : protocole 40, instantanés de bataille 22, rejeux 6 et sauvegardes de bataille 2 (les plus anciens se lisent
    encore, sans port). Les serveurs dédiés sont à mettre à jour avec le jeu.
  - Mesures (IA contre IA, Normale, 1 contre 1, sans terrain ni raid, 48 parties par cas ; banc hors du dépôt,
    `sandbox_ship_banc/port-franc`) : sans port, Kla'ed, Nairan et Nautolan à 50 % chacun, médiane 35,1 min ; avec, 41, 53
    et 56 %, médiane 35,3 min, aucun nul. À 32 parties par race, ces écarts restent dans le bruit. Port toujours pris, 8,2
    prises par partie, tenu 75 % du temps ; le premier à le prendre gagne 50 % des parties, celui qui le tient le plus
    longtemps 60 %. Le banc interdisait les structures à 110 du centre et non à 175.
  - Tests : `FreePortTests` (dont réplique réseau, rejeu et sauvegarde), et la lecture des anciens rejeux dans `ReplayTests`.
  - Non mesuré : l'IA Difficile, les parties à plus de deux camps, le terrain dense. Aucune partie jouée à la main ni en
    réseau réel.
