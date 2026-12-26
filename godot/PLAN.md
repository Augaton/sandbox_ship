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

Chaque entrée dit ce qui a changé, pourquoi, et ce qui a été mesuré. Elles sont rangées par
sujet dans [plan/](plan/) :

| Fichier | Contenu |
|---|---|
| [combat.md](plan/combat.md) | Ce que font les vaisseaux, les pièces, les capacités, les structures et le terrain en bataille ; économie et recherche de bataille. |
| [campagne.md](plan/campagne.md) | Carte, flottes, planètes, événements, nomades, diplomatie, fantômes, recherches antiques. |
| [ia.md](plan/ia.md) | IA de bataille et de campagne, personnalités, niveaux de difficulté. |
| [equilibrage.md](plan/equilibrage.md) | Prix, puissances, traits de race et modes, réglés sur des mesures entre IA. |
| [modes.md](plan/modes.md) | Survie, contrôle de zone, assaut, régicide, chasse au Colosse, convoi, attrition ; raid, port franc. |
| [reseau.md](plan/reseau.md) | Multijoueur, protocole, serveur en ligne, relais. |
| [interface.md](plan/interface.md) | HUD, menus, écrans, codex, didacticiels, ergonomie, réglages graphiques, fonds. |
| [sons.md](plan/sons.md) | Bruitages, morceaux, mixage. |
| [performances-securite.md](plan/performances-securite.md) | Passes de mesure et de relecture, dans leur ordre. |
| [versions.md](plan/versions.md) | Numéros de version, vérifications à l'écran, lots qui touchent à plusieurs domaines. |

Une nouvelle entrée va à la fin du fichier de son sujet, avec sa date et sa branche. Un renvoi
du genre « voir PLAN.md, "Prix et puissances" » se retrouve par `grep -rn "Prix et puissances" plan/`.

## Ce qui change de technique

| Web | Godot |
|---|---|
| Phaser (sprites, caméra, Graphics) | Node2D, Sprite2D, Camera2D, `_Draw()` |
| HUD en HTML/CSS | nœuds Control + Theme |
| Web Audio | AudioStreamPlayer (sons générés ou pré-rendus) |
| localStorage | fichiers dans `user://` |
| Vite, npm, vitest | Godot, dotnet, xUnit |
