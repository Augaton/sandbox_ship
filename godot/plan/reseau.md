# Réseau

Multijoueur, protocole, serveur en ligne, relais. Entrées dans l'ordre où elles ont été écrites, la plus récente en dernier.

- Camps, races et équipes (fondation du salon multijoueur) : la simulation sépare le camp (`Side` : qui possède
  quoi, qui combat qui) de la race (`Faction` : traits, prix, héros, sprites, noms). Jusqu'à six camps, deux
  d'une même race possibles ; chacun a sa couleur (celle de sa race pour les camps 0 à 3, puis six couleurs de
  joueur). Les camps d'une même équipe sont alliés : jamais visés ni blessés, frappes et lance comprises ; ils se
  réparent, voient et gagnent ensemble, et en campagne partagent planètes, voies et ravitaillement sans
  combattre. Les Errants (camp 3) restent ennemis de tous. Escarmouche et campagne se créent depuis des places
  (`Slot`) ; les anciennes sauvegardes se chargent. Sans équipes, les parties sont identiques à avant. Galaxies
  générées : 4 planètes de plus par joueur au-delà de trois (petite et moyenne), pour séparer les capitales.
- Multijoueur, fondations (pas encore de réseau) : tout ce que fait le joueur, en bataille comme en campagne,
  devient une commande (`Sim/Commands.cs` : données pures, ids et points, sans le camp qui la donne) qu'applique
  `Commands.Apply` : un camp n'ordonne que ce qui est à lui et ne vise que ce que son équipe voit ; une commande
  mal formée est refusée. Chaque écran envoie les siennes à un « puits » (`Sim/CommandSinks.cs`) : appliquées
  sur-le-champ en solo (parties identiques), gardées pour le pas suivant chez un hôte. Les outils du bac à sable
  ne servent qu'au jeu seul (`World.SandboxTools`). Instantanés de bataille (`Sim/Snapshot*.cs`) : ce que voit
  l'équipe d'un joueur, en binaire versionné, relu dans une copie du monde sans rien simuler ; 48 Ko pour la
  bataille de mesure (1 270 entités), 1,6 Ko pour un duel à 5 min.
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
- Réseau et fermeture (2026-12-07, à la demande de l'utilisateur ; branche `reseau240`). Protocole 26, instantanés de
  bataille 20 : le relais public doit être mis à jour.
  - Les parasites du brouillage s'affichent chez les clients réseau (`Jammed` est dans les instantanés ; une sauvegarde
    qui en porte une valeur négative ou non finie est refusée).
  - Journal de rediffusion de l'hôte : les listes d'identifiants sont réduites à ceux qui existent et appartiennent à
    l'émetteur, chacun une fois ; une seule commande de pilotage attend par client et par pas ; un outil du bac à sable
    refusé n'est pas gardé. Reste : un client qui répète « tout sélectionner » fait encore garder environ 20 × N
    identifiants par seconde.
  - Quitter pendant le chargement arrête la forge des vaisseaux et l'attend : plus d'avertissement « Leaked unsafe
    reference to Image ». Un plantage (139) vu une fois avant le correctif avec `--quit-after 1`
    venait sans doute de la musique : son fil compressait encore un morceau dans le moteur pendant que celui-ci s'éteignait.
    Corrigé le 2026-12-29 (`MusicPlayer.Compress`, `_ExitTree`) : l'arrêt attend la compression en cours et n'en laisse plus partir.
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
- Échange de départs au salon (2026-12-26, branche `salon`) : la demande `LobbyRequest.Swap(place, avec)`, étiquette 10, réservée à celui qui mène et refusée dans une campagne reprise (`LobbyRoomTests`, `GalaxyNetTests`). Protocole 43 : un jeu ou un serveur dédié (`--server`) plus ancien est refusé, donc les serveurs dédiés sont à réinstaller avec cette version. Le relais a sa propre version (`Relay.Wire`), inchangée : il n'est pas à refaire. Les équipes en un clic et « Par défaut » n'ajoutent rien au protocole : ils envoient les demandes `SetTeam` et de réglages qui existaient.
- Compétences à la main (2026-12-27) : commande de bataille `SetManualAbilities`, étiquette 37, un entier de 32 bits. Commandes 18 → 20, instantanés 25 → 26, protocole 47 → 49 : 48 et les commandes 19 sont réservés à la PR 8. Les rediffusions des versions 18 et 19 se lisent. Le réglage est remis à zéro quand un joueur quitte la partie.
- Cinq nouvelles races (2026-12-28) : cinq valeurs de `Faction`, deux `ShipClass`, trois `BuildableType`, un `GalaxyBuildKind` (`Landmark`) (les bâtiments uniques d'une planète tiennent dans un octet de l'instantané de galaxie : 1 271 octets au lieu de 1 411 à six camps, sous le MTU de 1 392). Protocole 49 → 51, commandes 20 → 22. Les rediffusions des versions 20 et 21 se lisent.
- Atouts de race (2026-12-28) : huit `AbilityId`, un `HardpointRole`, un `ZoneKind` (`Aegis`), un `StrikeKind` avec l'atout, sa pièce, sa cible et son rang, et l'état « remorqué » d'un vaisseau. Le masque des compétences à la main passe à 64 bits : étiquette 38, l'étiquette 37 (32 bits) se lit encore. Un tir qui part et arrive hors de la vue d'un camp ne lui est pas envoyé. Protocole 51 → 53, commandes 22 → 24, instantanés 26 → 27. Les rediffusions des versions 22 et 23 se lisent.
- Table de négociation (PR 8, 2026-12-28) : un ordre de galaxie de plus. Protocole 53 → 54, commandes 24 → 25. Les rediffusions des versions 22 à 24 se lisent.
- Négociation entre joueurs (2026-12-28) : deux ordres de galaxie, `AnswerBargain` (42 : camp, numéro, oui ou non) et `WithdrawBargain` (43), un événement `BargainClosed`, et les termes du marché dans l'offre et son annonce, envoyés aux deux joueurs concernés seulement (moins de 80 octets de plus par instantané pendant qu'il attend, rien sinon). Protocole 54 → 55, commandes 25 → 26, instantanés de galaxie 17 → 18. Les rediffusions de la version 25 se lisent. La limite de débit des offres couvre proposer et contre-proposer.
