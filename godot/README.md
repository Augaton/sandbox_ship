# Sandbox Ship — version Godot

Version native du jeu, en Godot 4.7 et C# : voir [PLAN.md](PLAN.md) pour l'avancement et les
règles propres à cette version.

## Outils installés

- SDK .NET 10 dans `~/.dotnet`, commande `dotnet` (lien dans `~/.local/bin`).
- Godot 4.7.2 .NET dans `~/.local/opt/Godot_v4.7.2-stable_mono_linux_x86_64`, commande
  `godot` (lien dans `~/.local/bin`).

Pour couper la télémétrie de .NET, ajouter à `~/.bashrc` :
`export DOTNET_CLI_TELEMETRY_OPTOUT=1`.

## Lancer

Depuis la racine du dépôt :

```bash
godot --path godot/Game                     # lance le jeu
godot -e --path godot/Game                  # ouvre l'éditeur (F5 lance le jeu)
dotnet test godot/SandboxShip.slnx          # tests de la simulation, sans Godot
# mesures longues, à la demande : BALANCE=1 (escarmouches ; --filter AiLevelsBalance : les niveaux de l'IA
# de bataille), CAMPAIGN=1 (campagnes entre IA), PERSONALITIES=1, DIFFICULTY=1 (niveaux de l'IA de
# galaxie), CONTROL=1 (avec CAMPAIGN=1 : la victoire par contrôle permise), OUTLOOK=1 (calibration de l'issue probable des invites ; -c Release --filter Measures_the_outlook),
# BATTLESAVE=1 (une bataille de MINUTES=60 min sauvegardée et relue, contre la même rejouée depuis le début ;
# -c Release --filter Measures_a_long_battle_s_save),
# FLEETCAP=1 (coût d'une bataille de campagne dont chaque camp a la flotte d'un plafond ; -c Release --filter Measures_the_fleet_cap),
# PERF=1 (temps et allocations par pas, partie par partie, dans les pires batailles ; -c Release --filter Measures_the_simulation ;
# PERF_SAVES=DOSSIER y écrit ces batailles en sauvegardes, pour --load=FICHIER --measure)
# dotnet test godot/Sim.Tests --filter Balance --logger "console;verbosity=detailed"
```

À la première ouverture, l'éditeur importe le projet ; s'il signale l'assemblage C#
manquant, le bouton « Build » (marteau, en haut à droite) le compile.

Options pour vérifier un écran sans passer par le menu, après `--` :
`--start=menu|battle|sandbox|campaign|gallery|works|jumps|levels|levels5|tutorial|campaign-tutorial|mission` (`mission` : une mission scénarisée, `--mission=braise|convoi|prime|forge`, `--level=easy|normal|hard` ; `gallery` : chaque classe de vaisseau et chaque
niveau de plateforme, en pause ; `levels` : la station niveau 3, sa doctrine à choisir et son niveau 4 en chantier, chaque bâtiment à chacun
de ses niveaux et un de chaque en construction, une plateforme qui monte et une sélection de bâtiments (amélioration groupée) ; `levels5` : la citadelle en forteresse, bouclier de siège levé ;
`jumps` : des vaisseaux de la réserve en hyperespace à chaque stade,
un qui en sort parmi des chasseurs, un autre en main sous le pointeur ; `campaign-tutorial` : le didacticiel de campagne, que
`--coach=N` commence à l'étape N : à la 6e et la 7e, la flotte part pour Orin, et avec `--choose=command` la bataille est
commandée ; à la 10e, la diplomatie s'ouvre ; avec `--start=tutorial`, la carte du didacticiel de bataille commence à l'étape N,
de 1 à 12 : la vue, sélectionner, déplacer, une mine, produire, la réserve, attaquer, postures, ordres, une capacité, un
groupe, la victoire), `--skip=SECONDES` (partie jouée d'avance par l'IA), `--zoom=Z`,
`--backdrop=A|G|H|I|J|K|L` (le fond de la bataille, par sa lettre, sans faire avancer le roulement des fonds),
`--at=X,Y` (centre la vue de bataille), `--menu=home|new|controls|credits|options|codex|lobby-MODE` (`new` : les
modes ; `lobby-skirmish`, `lobby-campaign`, `lobby-assault`… : le salon de ce mode, que `--seats=N` remplit
d'IA et où `--teams=1,2,…` place les équipes dans l'ordre des places ; `options-game`, `options-display`,
`options-graphics`, `options-sound`, `options-access`, `options-online`, `options-keys` : cette page des options),
`--size=small|medium|large|huge|immense` (carte de `--start`, ou galaxie jusqu'à `large`), `--mode=survival|zones|assault|regicide|colossushunt|convoy|attrition`
(règles de `--start=battle` ; en assaut et en convoi, le joueur défend), `--shot=image.png --frames=N`
(capture puis quitte ; les images se comptent une fois le chargement fini), `--dump=dossier`
(sprites composés, stations, pièces et bâtiments dessinés par le jeu, et `boot.png`, le logo de
l'écran de démarrage), `--races=orghast,vahri` (les races de
`--start=battle`, `sandbox` et `campaign`, le joueur d'abord), `--no-hud` (la bataille sans son interface, pour capturer le terrain ;
`--start=gallery` montre chaque vaisseau, puis pour chaque race ses stations des niveaux 1 à 4 et
chacun de ses bâtiments à chacun de ses niveaux ; `--start=arms`, l'atout de chaque race en action ; `--start=works`, les chantiers de chaque race, du premier rail au démontage), `--veterans[=one|1|2|3|rescue]` (bataille locale : une flotte
pour le joueur près de sa station, ses trois premiers vaisseaux promus aux rangs 3, 2 et 1, l'élite et le deuxième avec l'annonce
de leur promotion, trois frégates en réserve dont deux vétérans ; la flotte, ou avec `one` l'élite, avec `1`, `2` ou `3`
le vaisseau de ce rang, sélectionnée, en position tenue, sur une patrouille suivie d'un déplacement en file ; avec `rescue`,
l'élite abattu sur-le-champ et la capsule de sauvetage de son équipage sélectionnée sur le chemin de la station ; campagne neuve de
`--start=campaign` : des vétérans de chaque rang dans la flotte de la capitale du joueur, grossie, quelques-uns
dans toutes les autres flottes, et la capitale reçoit une académie militaire de niveau 1 ; avec `--raid=1 --speed=8
--choose=auto --answer=no --snap=DOSSIER`, l'invite de la première bataille), `--bombard[=aim]` (bataille locale : trois
artilleries du joueur à 1 260 de la station ennemie, dans le brouillard, sélectionnées et bombardant la station à l'aveugle, jouées
d'avance jusqu'à un obus qui éclate et deux en vol ; avec `aim`, l'ordre en cours de visée, le pointeur hors de leur portée ;
`--zoom=0.6` les montre en entier), `--fleet-cap=low|normal|high|none`
(plafond de flotte de l'empire dans `--start=campaign` ; avec `--start=stress`, la scène devient une bataille de campagne au-dessus
d'une planète fortifiée, chaque camp avec la flotte de ce plafond (`none` : trois fois la flotte de mesure), tout ce qui est sur la
planète se bat, les deux camps à l'IA de bataille de la campagne), `--armada` (une campagne neuve donne au joueur, à sa capitale,
une flotte de la bataille de mesure : 192 vaisseaux, 306 points, juste au-dessus du plafond Normal : la production y est refusée),
`--measure` (toute bataille mesurée comme `--start=stress` : un pas par image, puis le
détail de l'image dans la console avant de quitter ; une sauvegarde chargée ne reste pas en pause), `--codex=QUOI` (le codex ouvert sur une classe, `frigate`, un héros, `hero-admiral`, ou
une race, `race-nairan`, précédés au besoin de la race à montrer, `nairan:titan` ; avec `--menu=codex`, ou au-dessus d'une
bataille de `--start`, ouvert depuis le menu Échap, ou de la galaxie de `--start=campaign`, depuis l'aide),
`--battle-saves=DOSSIER` (les sauvegardes de bataille listées et gardées là au lieu de `user://battles` ; une capture les
écrit alors, dont la sauvegarde automatique de la bataille qu'elle quitte), `--load=FICHIER` (reprend cette sauvegarde de
bataille au démarrage), `--escape` (ouvre le menu Échap de la bataille une fois la vue prête), `--panel=QUOI` (sur la galaxie de `--start=campaign`, un
onglet du panneau de planète, `buildings`, `ships`, `research`, ou un volet, `fleets`, `empire`, `log`, ou, avec `--veterans`, `academy` (le menu de formation de la flotte de la capitale, académie de niveau 2) et `training` (la formation lancée), ou, sur une galaxie générée (`--seats=3`), `site`, `probed` et `dig` (la ruine la plus proche de la capitale, avant sa sonde, après, puis fouillée par une flotte posée là), `institute` (l'écran « Antiques » avec des fragments, une étude et de la méfiance) et `aim` (le Cataclysme en visée) ; en bataille, la production
ouverte sur `ships`, `buildings` ou `research`), `--ghosts` (campagne neuve : la planète voisine de la capitale du joueur passe à un rival, avec une station de niveau 2, une plateforme et un laboratoire ; un détachement de trois croiseurs furtifs du joueur y est posé, au pillage, et un autre de deux sur une planète voisine ; la trêve de départ est levée ; avec `--panel=ghost` la planète où il se cache est montrée, `ghostfree` sans mission et après deux pas, avec le risque de chaque mission, `sweep` un balayage de la capitale où se cache un détachement du rival ; `--speed=8` laisse jouer la galaxie, le détachement se fait repérer et la bataille attend son choix), `--captive[=rescue]` (campagne neuve, nomades Nombreux : la planète voisine de la capitale du joueur n'a pour la garder que deux frégates, une bande de cinq est annoncée contre elle ; avec `--speed=8` elle les capture, l'alerte, la flotte captive et son compte à rebours se voient sur la carte et dans le panneau (`--panel=captive` montre la planète, `log` le journal) ; avec `rescue`, la bande les tient déjà et la flotte de la capitale, grossie, part les reprendre, `--choose=auto` jouant la bataille), `--deals[=open|accept|relations|table|bargain|opening|memory|goals|choose|defend|hunt|proposal|threat|mail|ultimatum|offer|player|reshape|war|treaty|vassal|sue]` (sur la galaxie de `--start=campaign`,
la diplomatie ouverte sur des offres faites ; `opening` : pendant la paix de départ, l'intention « Faire la paix » ouverte ; avec `--seats=3` : `table` un marché posé sur la table de négociation, `bargain` le même équilibré et conclu,
`memory` l'écran sur un allié qui a soutenu le joueur, garde des actes en mémoire et tient un objectif commun à moitié fait, `goals` le même sans objectif, les planètes à prendre listées, `choose` le même avec une flotte du premier rival aux portes de la capitale, les planètes à défendre listées, `defend` et `hunt` cet objectif à moitié fait (tenir la capitale, détruire cette flotte), `proposal` l'écran fermé et la proposition d'objectif de l'allié écrite, `threat` une menace restée
ouverte après un ultimatum défié, `mail` l'écran fermé avec deux messages d'IA qui attendent, `ultimatum` l'ultimatum d'une IA et sa contre-offre),
`--ui-scale` (une capture met l'interface à l'échelle comme le jeu : celle des réglages, sinon celle que demande la fenêtre ;
sans elle, une capture reste à 100 %). Pour une capture
en 1280×720 : `--resolution 1280x720` avant `--`, et `-H 720 -h 720` pour gamescope (de même pour toute autre taille :
sans `--resolution`, la fenêtre garde ses 1280×800). Ajouter `--disable-vsync`
avant `--` si la fenêtre est cachée : sinon le compositeur la ralentit. Avec `--shot`, la
fenêtre ne prend pas le clavier, et ni les réglages, ni la sauvegarde de campagne, ni les sauvegardes de bataille ne
sont touchés.
Pour une capture sans aucune fenêtre à l'écran (gamescope, déjà installé) :
`gamescope --backend headless -W 1280 -H 800 -w 1280 -h 800 -- godot --path godot/Game --disable-vsync -- --shot=image.png`.

## Jouer en réseau

Les batailles et la campagne se jouent à plusieurs, en réseau local ou par Internet. Tout passe par l'écran
« Multijoueur » du menu principal.

- **La liste** : toutes les parties à portée, une ligne chacune (nom, mode, joueurs, type, ping), dans la couleur
  de son type : vert pour le réseau local (annonces UDP), bleu pour les parties hébergées en ligne (par le serveur
  en ligne), violet pour les serveurs dédiés (inscrits au serveur en ligne ou trouvés sur le réseau local). Elle se
  met à jour d'elle-même ; « Actualiser » redemande la liste au serveur en ligne. La ligne du haut dit s'il répond.
- **Rejoindre** : choisir une ligne, puis « Rejoindre la partie » (ou double clic, ou Entrée sur la ligne choisie).
  « Par adresse » rejoint un hôte à son `adresse:port` (port 24680 par défaut). Ton nom se change dans les options.
  Une partie protégée porte un cadenas : son mot de passe se tape sous l'adresse ; il ne part jamais, pas même
  haché (il entre dans les clés du chiffrement), et n'est jamais enregistré. Un mot de passe tapé pour une partie
  ouverte la fait refuser : videz le champ. « Regarder » entre sans place, au salon ou en
  pleine bataille, si l'hôte prend des spectateurs ; une barre choisit alors la vue (tout, sans brouillard, ou un camp).
  Coupé d'une partie en cours, « Revenir dans … » rend sa place sous le même nom : l'IA la tenait en attendant.
- **Chiffrement** : tout le trafic de jeu entre l'hôte et chaque joueur est chiffré de bout en bout, en direct comme
  par le serveur en ligne, qui ne transmet que des octets illisibles : clés éphémères (ECDH P-256) à chaque connexion,
  puis AES-GCM ; un paquet modifié ou rejoué est écarté. Une partie protégée tient aussi contre un serveur en ligne
  malveillant qui se mettrait au milieu : sans le mot de passe, il ne peut ni lire ni se faire passer pour l'hôte (il
  peut seulement essayer des mots de passe hors ligne, chaque essai coûtant 600 000 tours de PBKDF2 : un mot de passe
  long tient). Une partie ouverte ne protège que d'une écoute passive. Sous Linux, le jeu et le serveur dédié ont
  besoin d'OpenSSL (libssl 3 ou 1.1, présent sur presque toutes les distributions et dans l'image Pelican
  `dotnet_10`) ; sous Windows, rien à installer.
- **Discussion** : un panneau dans le salon ; en bataille et sur la galaxie, Entrée ouvre la ligne à écrire. L'hôte
  relaie chaque ligne à tous (texte brut, 160 lettres, quatre d'affilée puis une toutes les 1,5 s).
- **Liaison directe**, en ligne, seulement si les deux bouts l'acceptent : l'hôte la propose au salon (« Liaison
  directe », éteinte par défaut, pour cette partie seulement), le joueur l'accepte sur l'écran Multijoueur (une case,
  décochée à chaque lancement du jeu). Le serveur présente alors l'un à l'autre, et chacun voit l'adresse IP de
  l'autre ; s'ils se joignent directement (la plupart des box le permettent), leurs messages ne passent plus par lui,
  sinon tout reste relayé. Sans les deux accords, tout passe par le serveur en ligne, qui ne donne l'adresse de
  personne. Le salon dit laquelle est en place. Le serveur en ligne doit être de cette version (relais 3) ; il sert
  aussi les jeux plus anciens, sans liaison directe.
- **Héberger en local** : puis le mode. Le salon s'ouvre avec toi et une place « Joueur distant · libre » ; il
  donne l'adresse à communiquer. Tu règles tout ; chaque joueur règle sa place et se dit prêt ; « Lancer la partie »
  s'allume quand tout le monde l'est. Sur Internet, l'hôte ouvre le port **24680 en UDP** vers sa machine (box,
  pare-feu). Les annonces du réseau local passent par le port 24681 en UDP (diffusion) : si un pare-feu les bloque,
  rejoindre par adresse marche toujours.
- **Héberger en ligne** (allumé quand le serveur en ligne répond) : la même chose, mais la partie s'inscrit au
  serveur en ligne et tout passe par lui ; personne n'ouvre de port. Elle s'affiche dans la liste de chacun tant
  que l'hôte reste, et disparaît quand il part.
- **Campagne** : héberger, puis « Campagne galactique ». L'hôte règle la vitesse pour tous, chacun peut mettre en
  pause. Elle se sauvegarde chez l'hôte (`user://campaign-net.json`) ; pour la reprendre, héberger (en local ou en
  ligne), puis « Reprendre la campagne » : chaque joueur retrouve sa place en rejoignant sous le même nom (son nom se
  règle dans les options), ou l'hôte la donne à un bot. Pas de campagne sur serveur dédié.
- **Serveur en ligne** : aucun par défaut ; saisir son `adresse:port` dans l'écran « Multijoueur » (ou les options).
  Sans lui, seules les parties du réseau local s'affichent.

**Serveur dédié**, sans fenêtre ni joueur à lui ; le premier joueur arrivé mène le salon (réglages, places,
lancement), le suivant s'il part :

```bash
godot --headless --path godot/Game -- --server --port=24680 --name="Mon serveur" --mode=zones
```

`--mode` (`survival`, `zones`, `assault`, `regicide`, `colossushunt`, `convoy`, `attrition` ; une escarmouche sans lui) fixe le mode du salon. La campagne n'y est pas.
Le serveur écrit dans la console qui arrive et part, les lancements, et toutes les dix secondes ce que coûte
la bataille (instantanés par seconde et par joueur, temps d'écriture, débit avant et après compression).
Ctrl+C l'arrête. Avec `--public`, il s'inscrit aussi au serveur en ligne (`--master`, sinon celui des options ; sans adresse, il ne s'inscrit pas) et
s'affiche dans la liste de tous, à l'adresse d'où le serveur en ligne le voit et sur son `--port`
(`--public=ADRESSE` pour en donner une autre, retenue seulement si le serveur en ligne est sur la même machine ou le même réseau privé) ; les joueurs le rejoignent directement : son port doit être ouvert.

**Serveur en ligne** (le pont entre ceux qui hébergent et ceux qui rejoignent) : il tient la liste des parties et
relaie celles hébergées en ligne, entre chaque joueur et son hôte, avec la fiabilité et le canal de chaque
message. Ce n'est pas un serveur de jeu : il ne simule rien. Même exécutable que le jeu, sans fenêtre :

```bash
godot --headless --path godot/Game -- --relay --port=27029
# exporté : ./SandboxShip.x86_64 --headless -- --relay --port=27029
```

Il n'ouvre que ce port (UDP). Sa ligne « à l'écoute sur le port » dit qu'il est prêt ; il écrit chaque partie ouverte
ou fermée, chaque joueur qui entre ou part, et toutes les dix secondes sa charge : parties, joueurs, débit avant et
après compression, paquets écartés, processeur. Limites : 32 parties, 8 joueurs par partie, 2 Mio/s de l'hôte vers
ses joueurs avant compression et 256 Kio/s de chaque joueur vers son hôte (au-delà, les instantanés sont écartés ; un
hôte qui dépasse de loin en messages fiables perd sa partie, un joueur est renvoyé), 512 connexions dont 16 et
4 parties par adresse, 4 000 messages par seconde et par connexion, 5 s pour se présenter, messages d'1 Mio au plus. Un joueur n'atteint que l'hôte de sa partie, un
hôte que ses joueurs ; une autre version du jeu est refusée avec la raison. Ctrl+C l'arrête après avoir prévenu
chacun. Sur Pelican, les eggs sont dans [`pelican/`](../pelican/LISEZMOI.md).

**Serveur en ligne léger** (`godot/Relay`) : le même serveur, en programme à part, en .NET 10 seul, sans Godot ni
le jeu : même `RelayHub`, même ENet (1.3.18, celui que Godot embarque, compilé depuis sa source officielle à
empreinte figée), même compression zstd que Godot, mêmes limites et mêmes lignes dans la console. Il tient en
1,4 Mio, est prêt en une demi-seconde, et occupe environ 40 Mio de mémoire en partie, contre 170 pour le jeu lancé
avec `--relay`. Il n'écoute qu'en IPv4.

```bash
godot/Relay/native/build.sh                                   # son ENet : libsandboxship_enet.so
dotnet run --project godot/Relay -c Release -- --port=27029   # le serveur
```

La CI le publie avec le jeu : `SandboxShip-relay-<version>-linux-x86_64.tar.gz` ; il lui faut le runtime .NET 10
(`./sandbox-ship-relay --port=27029`). SIGTERM ou Ctrl+C l'arrêtent après avoir prévenu chacun.

Pour vérifier sans clic, après `--` : `--host` (héberge un salon de `--mode` avec une place libre, et lance
trois secondes après que tout le monde est prêt), `--join=ADRESSE:PORT` (rejoint, et se dit prêt une fois
assis), `--name=NOM`, `--port=N`, `--order=SECONDES` (les vaisseaux du joueur, construits au départ, partent en
attaque-mouvement vers le centre à cet âge de la bataille), `--pause=SECONDES` (le joueur met alors la partie
en pause pour tous), `--start=stress` (avec `--host` : la bataille de mesure, servie au joueur), `--menu=multiplayer` (l'écran « Multijoueur »), `--master=ADRESSE:PORT` (le serveur en ligne, à la
place de celui des options), `--online` (avec `--host` : héberge en ligne), `--join=online` (choisit dans la liste la
première partie hébergée en ligne ou serveur dédié inscrit, puis la rejoint), `--beacon=PORT` (les annonces du réseau
local sur un autre port que 24681), `--probe` (mesure l'aller-retour d'un message, directement sur `--port` puis par
`--master`, et s'arrête), `--password=MOT` (la partie hébergée, ou le serveur dédié, en demande un ; celui avec
lequel `--join` répond), `--spectate` (avec `--join` : entre en spectateur), `--say=TEXTE` (une ligne dans la
discussion, une fois assis), `--direct` (en ligne, la partie hébergée propose la liaison directe, et `--join` l'accepte ; sans lui, tout reste relayé). En campagne (`--host --mode=campaign`) : `--speed=N` (vitesse de la galaxie,
chez l'hôte), `--attack=S,…` et `--raid=S,…` (à ces âges de la galaxie, les flottes du joueur partent vers la planète la plus proche
d'un autre joueur, ou vers celle des Errants), `--build=S,…` (des frégates à chaque planète, autant que les crédits le permettent),
`--choose=command|auto,…` (réponses aux invites de bataille, dans l'ordre, la dernière répétée), `--truce=S` (une trêve proposée à
l'autre joueur ; avec `--deals=player`, un marché), `--answer=yes|no` (réponse aux offres), `--watch` (regarde une bataille commandée par d'autres), `--pause=S` (pause
pour tous à cet âge, reprise 4 s après), `--save=FICHIER` (la sauvegarde de l'hôte, même avec `--shot` ; ce que lit `--resume`),
`--resume` (avec `--host` : le salon de la campagne sauvegardée), `--snap=DOSSIER` (captures numérotées aux moments clés : invites,
batailles et leur fin, offres, salon, départ). Par exemple, un hôte et un joueur sans fenêtre :

```bash
cd godot/Game
gamescope --backend headless -W 1280 -H 800 -w 1280 -h 800 -- godot --path . --disable-vsync --max-fps 60 -- --host --order=30 --frames=3000 --shot=hote.png &
gamescope --backend headless -W 1280 -H 800 -w 1280 -h 800 -- godot --path . --disable-vsync --max-fps 60 -- --join=127.0.0.1:24680 --name=Bob --order=30 --frames=2400 --shot=joueur.png
```

Et une campagne : Bob attaque Alice, tous deux commandent la bataille, puis Bob propose une trêve qu'Alice accepte ; l'hôte
sauvegarde dans `/tmp/net.json`, que `--resume` reprend ensuite, Bob rejoignant sa place :

```bash
gamescope --backend headless -W 1280 -H 800 -w 1280 -h 800 -- godot --path . --disable-vsync --max-fps 60 -- --host --mode=campaign --size=small --name=Alice --speed=4 --choose=command --answer=yes --order=5 --save=/tmp/net.json --snap=/tmp/alice --frames=13000 --shot=alice.png &
gamescope --backend headless -W 1280 -H 800 -w 1280 -h 800 -- godot --path . --disable-vsync --max-fps 60 -- --join=127.0.0.1:24680 --name=Bob --attack=20 --truce=90 --choose=command --order=5 --snap=/tmp/bob --frames=12800 --shot=bob.png
```

Par un serveur en ligne local, sur un port d'essai : Alice héberge en ligne, Bob la trouve dans la liste et la rejoint
par le relais, sans aucun port de jeu ouvert entre eux (`--mode=campaign` chez Alice pour une campagne) :

```bash
godot --headless --path . -- --relay --port=27129 &
gamescope --backend headless -W 1280 -H 800 -w 1280 -h 800 -- godot --path . --disable-vsync --max-fps 60 -- --host --online --master=127.0.0.1:27129 --name=Alice --order=30 --frames=5400 --shot=alice.png &
gamescope --backend headless -W 1280 -H 800 -w 1280 -h 800 -- godot --path . --disable-vsync --max-fps 60 -- --join=online --master=127.0.0.1:27129 --name=Bob --order=30 --snap=/tmp/bob --frames=6600 --shot=bob.png
```

## Traduction

Le code écrit en français ; l'anglais est dans `Game/lang/en.po`, avec pour clé le texte
français, et `{0}`, `{1}`… pour les valeurs d'un texte composé (`$"Coque {a} / {b}"` devient
« Coque {0} / {1} »). Le jeu traduit ce qu'il affiche au moment où il l'affiche
(`Game/scripts/Core/Lang.cs`) : les contrôles de Godot le font d'eux-mêmes, le texte dessiné à la
main passe par `Lang.T`. Côté anglais, `{1:s}` écrit « s » si la valeur 1 n'est pas vide (un
pluriel français construit par le code), `{1:one|many}` choisit l'une des deux formes. La
simulation garde son français : ses textes sont traduits à l'affichage, comme le reste.

```bash
python3 godot/tools/lang.py --check   # textes du code sans anglais (sortie 1 s'il en manque)
python3 godot/tools/lang.py --add     # les ajoute à en.po, à traduire
python3 godot/tools/lang.py --prune   # retire les entrées vides que le code n'affiche plus
godot/tools/lang-check.sh "godot --path godot/Game" manquants.txt captures/   # textes vus en jeu sans anglais
```

`--lang=fr|en` choisit la langue d'un lancement, `--lang-report=FICHIER` y écrit chaque texte
affiché sans anglais.

## Exporter

Les modèles d'export 4.7.2 .NET sont dans `~/.local/share/godot/export_templates`.

```bash
cd godot/Game
mkdir -p ../build/linux ../build/windows   # Godot ne crée pas le dossier d'export
godot --headless --export-release "Linux" ../build/linux/SandboxShip.x86_64
godot --headless --export-release "Windows" ../build/windows/SandboxShip.exe
```

Chaque export donne l'exécutable et un dossier `data_Game_*` à garder à côté de lui. La CI
(`.github/workflows/build.yml`) fait les mêmes exports depuis un clone neuf, après
`godot --headless --import` ; un tag `vX.Y.Z` les publie en release (voir le README à la racine).
