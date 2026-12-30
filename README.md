<p align="center">
  <img src="docs/images/banner.webp" alt="Sandbox Ship" width="100%">
</p>

<p align="center"><a href="README.en.md">English</a> · Français</p>

**Sandbox Ship** est un jeu de stratégie spatiale en temps réel, en pixel art. On bâtit une
station, on la défend, on lance des flottes et on conquiert une galaxie planète après planète,
seul contre l'IA ou jusqu'à six joueurs en réseau, par équipes.

**[Télécharger la dernière version](../../releases/latest)** pour Linux ou Windows.

| | |
|---|---|
| ![Le menu principal, une bataille se joue derrière](docs/images/menu.webp) | ![Une grande bataille à trois camps](docs/images/bataille.webp) |
| ![La carte de la campagne galactique](docs/images/campagne.webp) | ![Le salon d'une escarmouche à quatre, en deux équipes](docs/images/salon.webp) |

## Le jeu

- **Campagne galactique** : des planètes reliées par des routes, sur une galaxie petite, moyenne
  ou grande. Revenus, stations, mines et plateformes, recherche par paliers, flottes qui
  s'interceptent sur les routes. Chaque rencontre se commande en bataille ou se résout seule.
- **Missions** : quatre batailles qui racontent une histoire, « Opération Cendres ». Les chefs
  de guerre te parlent avant et pendant le combat. Trois difficultés, sauvegarde à tout moment.
- **Diplomatie** : un écran dédié avec les relations de tous les camps. Trêves, alliances,
  commerce, vision partagée, guerres communes, tributs, ultimatums et offres combinées. Avant
  chaque offre, la réponse que donnerait l'IA ; sa confiance expliquée, une réputation que tous
  voient, l'historique de vos accords. Les IA parlent selon leur personnalité, demandent de
  l'aide et se liguent contre le camp qui domine. Chaque IA garde la mémoire de tes actes (poids
  et durée, les trahisons le plus longtemps) ; on peut lui demander un soutien (et lui devoir un
  service), menacer et tenir sa menace, fixer à un allié un objectif commun, et les IA écrivent
  d'elles-mêmes, un message à la fois, avec son délai.
- **Escarmouche**, et ses variantes : Survie (des vagues d'Errants), Contrôle de zone (des
  balises à tenir), Assaut (une forteresse à prendre à temps), Régicide (chacun son vaisseau
  amiral), Chasse au Colosse (le premier à abattre un Colosse neutre gagne), Convoi (escorter
  un transporteur jusqu'à la station adverse, ou l'arrêter), Attrition (ni revenu ni
  construction, des renforts gratuits chaque minute).
- **Événements de bataille** : une flotte à la dérive à saisir, un cargo des Errants à piller, une éruption
  stellaire qui coupe tous les boucliers ; à cocher ou non dans le salon.
- **Bac à sable** : IA coupée, crédits en abondance, on pose ce qu'on veut où on veut.
- **Huit races** jouables, chacune avec son style, son trait, trois héros et son exclusivité :
  - Kla'ed (armes +17 %) : Éperonneur ; Nairan (boucliers +50 %) : Croiseur furtif et Brouilleur ;
    Nautolan (coques qui se régénèrent) : Rempart ;
  - Orghast (coques +24 %, plus lents) : le bâtiment Mur-rempart ; Vahri (plus rapides, primes +40 %) :
    Intercepteur ; Aelith (portée +12 %, dégâts et coques +5 %) : le bâtiment Aiguille de cristal ; Xyrr (vaisseaux
    plus vite construits et moins chers) : Couveuse ; Mékhane (capacités rechargées plus vite,
    boucliers +30 %) : le bâtiment Relais.
  - Titan, Léviathan et Colosse portent l'atout de leur race, chacune à sa place sur la coque, puissant, lent à recharger et
    destructible : canon géant, bouclier de flotte, dard siphon, catapulte à astéroïdes, harpon, prisme,
    nuée de moustiques ou escadre d'intercepteurs.

  Les vaisseaux exclusifs se louent en mercenaires, pas les bâtiments. Les Errants, neutres, gardent
  les sites de raid.
- **Vingt classes de vaisseaux**, de l'éclaireur au Colosse. Les gros ont des pièces
  destructibles : tourelles, réacteurs, générateurs de bouclier, hangars. Balles, lasers,
  torpilles, rayons, faisceaux continus, rafales à recharge, essaims de missiles et canons à
  ions ; la flak abat les missiles en vol. Les coques ennemies qui se percutent
  s'abîment, et un vaisseau sans plus une tourelle éperonne ; l'Éperonneur, sans arme, n'est
  fait que pour cela. En fin de partie, la Lance stellaire frappe n'importe où sur la carte.
- **Une IA en trois niveaux** qui diffèrent par leur jeu, pas seulement par leur revenu : la
  Facile réagit tard et ne défend que sa station, la Normale défend tout ce qu'elle tient, la
  Difficile concentre ses tirs, pille les mines et rappelle une vague qui perd. Des vaisseaux qui
  choisissent leurs cibles, tiennent leurs distances, esquivent les frappes annoncées et se
  replient pour se faire réparer.
- **En réseau**, jusqu'à six joueurs, campagne comprise : en réseau local (les parties
  s'affichent d'elles-mêmes), par le serveur en ligne (rien à ouvrir chez soi) ou sur un
  serveur dédié.
- **Une bande-son de compositeurs**, sous licence libre : deux morceaux au menu, trois dans la
  galaxie, six en bataille, où la musique passe du calme au combat quand les tirs s'intensifient.
- **En français ou en anglais**, au choix dans les options.

## Jouer

Les fichiers de chaque version sont sur la page [Releases](../../releases). Les pré-releases
`main-build` et `dev-build` portent le dernier état de chaque branche, refait à chaque push.

- **Linux, AppImage** : télécharger `SandboxShip-<version>-linux-x86_64.AppImage`, le rendre
  exécutable (`chmod +x SandboxShip-*.AppImage`, ou Propriétés, « Exécutable »), puis le lancer.
  Il faut FUSE (paquet `fuse3` ou `fuse`), présent sur la plupart des distributions ; sans lui,
  lancer l'AppImage avec `--appimage-extract-and-run`. Les sauvegardes restent dans
  `~/.local/share/godot/app_userdata/Sandbox Ship`, hors de l'AppImage : une version plus
  récente les retrouve.
- **Windows, installeur** : lancer `SandboxShip-<version>-windows-x86_64-setup.exe`. Il installe
  le jeu pour l'utilisateur seul, sans droits d'administrateur, dans
  `%LOCALAPPDATA%\Programs\Sandbox Ship`, avec un raccourci au menu Démarrer ; une version plus
  récente s'installe par-dessus. Pour désinstaller : Paramètres, Applications, Sandbox Ship. Les
  sauvegardes, les réglages et le profil (`%APPDATA%\Godot\app_userdata\Sandbox Ship`) restent,
  sauf si l'on choisit de les effacer. Sans fenêtre : `SandboxShip-…-setup.exe /VERYSILENT`, et
  `unins000.exe /VERYSILENT` dans le dossier du jeu, qui garde alors les sauvegardes.
  L'assistant demande aussi le mode d'affichage (fenêtre, plein écran, sans bordure) et la taille de
  l'interface, qu'il inscrit dans `settings.json` seulement si le joueur n'en a pas encore ; un
  raccourci sur le bureau est proposé. Rien d'autre à installer : le moteur et .NET sont dans le jeu.
- **Linux, script d'installation** : dans l'archive extraite, `./install.sh` pose le jeu dans
  `~/.local/share/SandboxShip` avec une entrée du menu des applications, vérifie OpenSSL et
  pose les mêmes questions (`--yes`, `--dir`, `--display`, `--scale`, `--desktop` pour s'en passer ;
  `--uninstall` retire le jeu et garde les sauvegardes).
- **Archives** : extraire l'archive Linux, puis lancer `./SandboxShip.x86_64` ; ou le zip
  Windows, puis lancer `SandboxShip.exe`. L'exécutable et son dossier `data_Game_*` restent côte
  à côte.

Ni l'installeur ni l'exécutable Windows ne sont signés : si Windows affiche « Windows a protégé
votre ordinateur », choisir « Informations complémentaires », puis « Exécuter quand même ».

Les commandes principales en bataille ; toutes sont dans le jeu, Options, onglet « Commandes » :

| Touche | Effet |
|---|---|
| Clic gauche, glisser | Sélectionner |
| Clic droit | Déplacer, ou attaquer la cible visée (Maj : en file) |
| Clic droit sur la minicarte | Envoyer la sélection là, ou y poser le ralliement de la station |
| F puis clic | Attaque-mouvement : engage tout ce qui croise la route |
| E | Capacités des vaisseaux sélectionnés |
| Alt + 1 à 9 | Une seule capacité, par son numéro dans le panneau (Maj : tous les vaisseaux ensemble) ; une deuxième fois, tirer sous le curseur |
| Clic droit sur une capacité | La garder à la main, ou la laisser automatique |
| P | Piloter le vaisseau sélectionné |
| B | Ouvrir ou replier la production |
| Ctrl + 1 à 9, puis 1 à 9 | Créer un groupe, puis le rappeler |
| ZQSD ou flèches, molette | Déplacer la vue, zoomer |
| Espace | Pause |

## Compiler

Il faut le SDK .NET 10 et Godot 4.7.2 .NET, avec ses modèles d'export pour exporter.

```bash
dotnet test godot/Sim.Tests       # tests de la simulation, sans Godot
godot --path godot/Game           # lance le jeu
godot -e --path godot/Game        # ouvre l'éditeur

cd godot/Game                     # exports
mkdir -p ../build/linux ../build/windows
godot --headless --export-release "Linux" ../build/linux/SandboxShip.x86_64
godot --headless --export-release "Windows" ../build/windows/SandboxShip.exe
```

L'AppImage se fait à partir de l'export Linux par `godot/packaging/appimage.sh`, l'installeur
Windows par Inno Setup avec `godot/packaging/SandboxShip.iss` ; les versions des outils et leur
usage sont dans la CI.

Les options de lancement, le jeu en réseau et les serveurs sont décrits dans
[godot/README.md](godot/README.md) ; l'avancement et les règles propres à cette version, dans
[godot/PLAN.md](godot/PLAN.md).

## Intégration continue et versions

La CI GitHub ([.github/workflows/build.yml](.github/workflows/build.yml)) lance les tests, puis
les exports Linux et Windows, à chaque push sur `main` ou `dev` et à chaque pull request, et
garde dans le run les archives, l'AppImage et l'installeur Windows. Elle les publie ensuite :

- un push sur `main` ou `dev` refait la pré-release de la branche (`main-build`, `dev-build`).
  Ses fichiers gardent le même nom d'un commit à l'autre, donc la même adresse de
  téléchargement, par exemple `releases/download/dev-build/SandboxShip-dev-linux-x86_64.tar.gz` ;
- un tag `vX.Y.Z` publie la release de la version, après avoir vérifié que le jeu porte bien ce
  numéro ;
- une pull request ne publie rien.

Avant toute publication, les deux exports sont lancés sans fenêtre, chacun sur son système
(Linux, puis Windows sur une machine Windows de GitHub) : une bataille et la campagne doivent
tourner quelques centaines d'images et s'arrêter d'elles-mêmes. L'AppImage lance de même une
bataille. Sur la machine Windows, l'installeur s'installe en silence, le jeu installé lance une
bataille, puis le désinstalleur l'enlève en gardant les fichiers du joueur. Les paquets sont
faits par appimagetool et son runtime, et par Inno Setup, chacun téléchargé à une version et
une empreinte figées ([godot/packaging/](godot/packaging/)).

Une version part aussi sur itch.io si le dépôt nomme la page du jeu dans la variable
`ITCH_GAME` (par exemple `augaton/sandbox-ship`, dans Settings, Secrets and variables, Actions,
onglet Variables) et que la clé de butler est dans le secret `BUTLER_API_KEY` (créée sur
<https://itch.io/user/settings/api-keys>). Les canaux sont `linux` et `windows`.

`dev` reçoit le travail en cours, `main` les versions publiées. Pour publier une version :

1. Sur `dev`, mettre le numéro dans `godot/Game/project.godot` (`config/version`),
   `godot/Game/scripts/Ui/Menu.cs` (`Version`) et `godot/Game/export_presets.cfg`
   (`file_version` et `product_version`, avec un `.0` de plus), puis commiter.
2. Avancer `main` sur `dev`, poser le tag et pousser :

```bash
git push . dev:main
git tag v2.15.0 main
git push origin main dev v2.15.0
```

## Le dépôt

- `godot/` : le jeu, en Godot 4.7 et C#.
  - `Sim/` : la simulation, en C# pur, déterministe et à pas fixe.
  - `Sim.Tests/` : ses tests (xUnit).
  - `Game/` : le projet Godot, avec le rendu, l'interface et le réseau.
- `docs/` : les images de ce README.

La première version du jeu, en TypeScript et Phaser, n'est plus dans l'arbre : l'étiquette
`web-final` en garde le dernier état, sources, sprites et documentation.

## Crédits et licence

Sprites : les packs Void de Foozle et Space Breaker de zintoki, en CC0. Logo de Godot Engine :
Andrea Calabró, en CC BY 4.0. Le détail est dans [CREDITS.md](CREDITS.md).

Le code du jeu est sous licence [MIT](LICENSE). Les œuvres citées ci-dessus gardent la leur.
