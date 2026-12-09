# Héberger Sandbox Ship sur Pelican

Deux eggs :

- **`egg-sandbox-ship-relay.yaml`, le serveur en ligne léger** (conseillé pour le serveur en ligne) : un petit
  programme .NET à part, sans Godot ni le jeu. Quelques Mo, prêt en moins d'une seconde, une quarantaine de Mo de
  mémoire en partie, contre 170 avec le jeu entier. Même protocole, mêmes limites. Voir plus bas.
- **`egg-sandbox-ship.yaml`**, l'export Linux du jeu, pour deux rôles :

- **`relay`, le serveur en ligne** : le pont entre ceux qui hébergent et les autres. Il tient la liste des parties
  de l'écran « Multijoueur » et relaie les parties hébergées en ligne (« Héberger en ligne ») entre chaque joueur et
  son hôte : personne n'ouvre de port chez soi. Il ne simule rien. Le jeu n'en a
  aucun par défaut : chaque joueur saisit son `adresse:port` dans l'écran « Multijoueur ».
- **`server`, un serveur de jeu dédié** : le premier joueur connecté mène le salon (mode, carte, places, lancement).

## Installer

1. Depuis une version qui contient le serveur en ligne, exporter le jeu pour Linux, puis préparer l'archive :
   ```bash
   cd godot/Game && godot --headless --export-release Linux && cd ../..
   pelican/package-server.sh      # écrit pelican/sandbox-ship-server-linux.tar.gz
   ```
2. Dans Pelican : Admin > Eggs > Import, choisir `egg-sandbox-ship.yaml` (ou mettre à jour l'egg déjà importé).
3. Donner les fichiers à chaque serveur, au choix :
   - « Adresse de téléchargement » : l'adresse de l'archive, téléchargée à l'installation ;
   - ou laisser l'adresse vide et déposer par SFTP le contenu de l'archive (`SandboxShip.x86_64` et
     `data_Game_linuxbsd_x86_64/`) à la racine du serveur.

## Le serveur en ligne

Avec l'egg léger (`egg-sandbox-ship-relay.yaml`, à importer dans Admin > Eggs > Import) :

1. Créer un serveur avec cet egg, 128 Mo de mémoire, une allocation **en UDP** (port 27029 d'usage).
2. Variable « Adresse de téléchargement » : l'archive `SandboxShip-relay-<version>-linux-x86_64.tar.gz` d'une
   release GitHub. Par défaut, celle de la v2.10.0 :
   `https://github.com/Augaton/sandbox_ship/releases/download/v2.10.0/SandboxShip-relay-v2.10.0-linux-x86_64.tar.gz`.
3. Le serveur en ligne accepte toutes les versions du jeu : il n'est à réinstaller que si son propre format change.

Avec l'ancien egg (le jeu entier), toujours possible : variable « Rôle » à `relay`, 512 Mo de mémoire.

Dans les deux cas :

1. Démarrer : la console affiche « Serveur en ligne … à l'écoute sur le port 27029 » quand il est prêt, puis chaque
   partie ouverte ou fermée, chaque joueur qui entre ou part, et toutes les dix secondes sa charge (parties, joueurs,
   débit avant et après compression, paquets écartés, processeur).
2. Dans le jeu, « Multijoueur » dit « Serveur en ligne joignable » ; « Héberger en ligne » s'allume.

Limites : 32 parties, 8 joueurs par partie, 2 Mio/s par partie, 512 connexions. L'arrêt (Ctrl+C, ou l'arrêt du
panneau) prévient chaque joueur et chaque hôte connecté. Seul ce port UDP est à ouvrir, sur le serveur.

## Un serveur de jeu dédié

1. Créer un serveur avec cet egg, 1 Go de mémoire, une allocation (le port du jeu, en **UDP**).
2. Variable « Rôle » : `server` ; « Nom du serveur » et « Mode du salon » à choisir.
3. Démarrer : la console affiche « à l'écoute sur le port … » quand le serveur est prêt.
4. Les joueurs le rejoignent par « Multijoueur », « Par adresse », en donnant `adresse:port`.
5. Les fichiers : l'archive `SandboxShip-<version>-linux-x86_64.tar.gz` des releases GitHub, de la même version que
   les joueurs.

Pour qu'il s'affiche dans la liste des joueurs : variable « Serveur en ligne » (`adresse:port`), et « Adresse
publique » si le serveur en ligne ne peut pas la voir (même machine, conteneur ; il ne la retient que dans ce cas ou sur
le même réseau privé, sinon il annonce l'adresse d'où il voit le serveur). Il s'inscrit, se réinscrit si le
serveur en ligne redémarre, et les joueurs le rejoignent directement : son port doit être ouvert. Un serveur par
partie : en créer plusieurs pour plusieurs salons. En 2.4.0, laisser « Serveur en ligne » vide fait seulement répéter un message dans la console.

Une mise à jour du jeu : refaire l'archive, la redonner aux serveurs, réinstaller (ou redéposer les fichiers). Les
joueurs et les serveurs de jeu doivent avoir la même version du jeu ; le serveur en ligne accepte toutes les versions
et refuse, avec la raison, un joueur qui rejoint une partie d'une autre version.
