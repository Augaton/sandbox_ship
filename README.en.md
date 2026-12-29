<p align="center">
  <img src="docs/images/banner.webp" alt="Sandbox Ship" width="100%">
</p>

<p align="center">English · <a href="README.md">Français</a></p>

**Sandbox Ship** is a real-time space strategy game in pixel art. Build a station, defend it,
launch fleets and conquer a galaxy planet by planet, alone against the AI or with up to six
players over the network, in teams.

**[Download the latest version](../../releases/latest)** for Linux or Windows.

| | |
|---|---|
| ![The main menu, a battle playing behind it](docs/images/menu.webp) | ![A large three-sided battle](docs/images/bataille.webp) |
| ![The galactic campaign map](docs/images/campagne.webp) | ![The lobby of a four-player skirmish, in two teams](docs/images/salon.webp) |

The screenshots show the game in French; it plays in English too (Options, Language).

## The game

- **Galactic campaign**: planets linked by lanes, on a small, medium or large galaxy. Income,
  stations, mines and platforms, research in tiers, fleets intercepting each other on the
  lanes. Each encounter is commanded as a battle or resolves on its own.
- **Missions**: four battles that tell one story, "Operation Ashes". The warlords talk to you
  before and during the fight. Three difficulties.
- **Diplomacy**: a screen of its own with the relations of every side. Truces, alliances,
  trade, shared vision, joint wars, tributes, ultimatums and bundled offers. Before each offer,
  the answer the AI would give; its trust explained, a reputation everyone sees, the history of
  your accords. The AIs speak in their personality's words, ask for help and league against the
  side that dominates.
- **Skirmish**, and its variants: Survival (waves of Errants), Zone control (beacons to hold),
  Assault (a fortress to take in time), Regicide (each side has its flagship).
- **Battle events**: a derelict fleet to claim, an Errant freighter to raid, a stellar flare that drops
  every shield; on or off in the lobby.
- **Sandbox**: AI off, plenty of credits, place what you want where you want.
- **Eight playable races**, each with its look, its trait, three heroes and something of its own:
  - Kla'ed (weapons +17%): Rammer; Nairan (shields +40%): Stealth cruiser and Jammer; Nautolan
    (regenerating hulls): Bulwark;
  - Orghast (hulls +27%, slower): the Rampart wall, a building; Vahri (faster, bounties +90%):
    Interceptor; Aelith (range +15%, damage +5%): the Crystal spire, a building; Xyrr (ships built
    faster and cheaper): Broodship; Mekhane (abilities recharge faster, shields +30%): the Relay, a building;
  - Titan, Leviathan and Colossus carry their race's asset, each in its own place on the hull, powerful, slow to recharge and
    destructible: giant cannon, fleet shield, siphon stinger, asteroid catapult, harpoon, prism, mosquito
    swarm or interceptor wing.

  Exclusive ships can be hired as mercenaries, buildings cannot. The Errants, neutral, guard the raid sites.
- **Twenty ship classes**, from the scout to the Colossus. The big ones have destructible
  parts: turrets, engines, shield generators, hangars. Bullets, lasers, torpedoes, rays,
  continuous beams, bursts that reload, missile swarms and ion cannons; flak shoots missiles down
  in flight. Enemy hulls that collide damage each other, and a ship with no turret left rams;
  the Rammer, unarmed, is made for nothing else.
  In the endgame, the Star lance strikes anywhere on the map.
- **An AI in three levels** that differ in how they play, not only in what they earn: the Easy
  one reacts late and defends only its station, the Normal one defends everything it holds, the
  Hard one focuses its fire, raids mines and calls back a losing wave. Ships that pick their
  targets, keep their distance, dodge announced strikes and fall back to get repaired.
- **Over the network**, up to six players, campaign included: on the local network (games show
  up by themselves), through the online server (nothing to open at home) or on a dedicated
  server.
- **A soundtrack by real composers**, under free licenses: two pieces in the menu, three in the
  galaxy, six in battle, where the music turns from calm to combat as the firing picks up.
- **In French or in English**, as chosen in the options.

## Playing

Every version's files are on the [Releases](../../releases) page. The `main-build` and
`dev-build` pre-releases carry the latest state of each branch, rebuilt on every push.

- **Linux, AppImage**: download `SandboxShip-<version>-linux-x86_64.AppImage`, make it
  executable (`chmod +x SandboxShip-*.AppImage`, or Properties, "Executable"), then run it. It
  needs FUSE (the `fuse3` or `fuse` package), there on most distributions; without it, run the
  AppImage with `--appimage-extract-and-run`. The saves stay in
  `~/.local/share/godot/app_userdata/Sandbox Ship`, outside the AppImage: a newer version finds
  them.
- **Windows, installer**: run `SandboxShip-<version>-windows-x86_64-setup.exe`. It installs the
  game for the current user only, without administrator rights, in
  `%LOCALAPPDATA%\Programs\Sandbox Ship`, with a Start menu shortcut; a newer version installs
  over it. To uninstall: Settings, Apps, Sandbox Ship. The saves, settings and profile
  (`%APPDATA%\Godot\app_userdata\Sandbox Ship`) stay, unless you choose to delete them. Without
  a window: `SandboxShip-…-setup.exe /VERYSILENT`, and `unins000.exe /VERYSILENT` in the game's
  folder, which then keeps the saves.
- **Archives**: extract the Linux archive, then run `./SandboxShip.x86_64`; or the Windows zip,
  then run `SandboxShip.exe`. Keep the executable and its `data_Game_*` folder side by side.

Neither the installer nor the Windows executable is signed: if Windows shows "Windows protected
your PC", choose "More info", then "Run anyway".

The main battle controls; all of them are in the game, Options, "Controls" tab:

| Key | Effect |
|---|---|
| Left click, drag | Select |
| Right click | Move, or attack the target under the pointer (Shift: queued) |
| Right click on the minimap | Send the selection there, or set the station's rally point there |
| F then click | Attack-move: engages everything on the way |
| E | Abilities of the selected ships |
| Alt + 1 to 9 | A single ability, by its number in the panel (Shift: all ships together); a second time, fire under the cursor |
| Right-click an ability | Keep it by hand, or let it go by itself |
| P | Fly the selected ship |
| B | Open or fold the production |
| Ctrl + 1 to 9, then 1 to 9 | Create a group, then recall it |
| WASD or arrows, wheel | Move the view, zoom |
| Space | Pause |

Keys can be changed in the "Controls" screen.

## Building

You need the .NET 10 SDK and Godot 4.7.2 .NET, with its export templates to export.

```bash
dotnet test godot/Sim.Tests       # the simulation's tests, without Godot
godot --path godot/Game           # runs the game
godot -e --path godot/Game        # opens the editor

cd godot/Game                     # exports
mkdir -p ../build/linux ../build/windows
godot --headless --export-release "Linux" ../build/linux/SandboxShip.x86_64
godot --headless --export-release "Windows" ../build/windows/SandboxShip.exe
```

The AppImage is made from the Linux export by `godot/packaging/appimage.sh`, the Windows
installer by Inno Setup with `godot/packaging/SandboxShip.iss`; the tools' versions and how they
are used are in the CI.

The code and its documentation are in French. Launch options, network play and servers are
described in [godot/README.md](godot/README.md); progress and the rules of this version, in
[godot/PLAN.md](godot/PLAN.md).

## Translation

The code writes French; the English is in [godot/Game/lang/en.po](godot/Game/lang/en.po), keyed
by the French text, with `{0}`, `{1}`... for the values of composed texts. The game translates
what it shows as it shows it ([godot/Game/scripts/Core/Lang.cs](godot/Game/scripts/Core/Lang.cs)).

```bash
python3 godot/tools/lang.py --check     # texts of the code without English
python3 godot/tools/lang.py --add       # adds them to en.po, to translate
godot/tools/lang-check.sh "godot --path godot/Game" missing.txt   # texts shown in play without English
```

## Continuous integration and releases

The GitHub CI ([.github/workflows/build.yml](.github/workflows/build.yml)) runs the tests, then
the Linux and Windows exports, on every push to `main` or `dev` and on every pull request, and
keeps the archives, the AppImage and the Windows installer in the run. It then publishes them:

- a push to `main` or `dev` rebuilds that branch's pre-release (`main-build`, `dev-build`), whose
  files keep the same names, so the same download addresses;
- a `vX.Y.Z` tag publishes the version's release, once the game carries that number;
- a pull request publishes nothing.

Before anything is published, both exports are started without a window, each on its own
system: a battle and the campaign must run a few hundred frames and stop by themselves. The
AppImage starts a battle the same way. On the Windows machine, the installer installs silently,
the installed game starts a battle, then the uninstaller removes it and keeps the player's
files. The packages are made by appimagetool and its runtime, and by Inno Setup, each
downloaded at a pinned version and hash ([godot/packaging/](godot/packaging/)). A version also
goes to itch.io when the repository names the game in the `ITCH_GAME` variable and
butler's key is in the `BUTLER_API_KEY` secret.

## The repository

- `godot/`: the game, in Godot 4.7 and C#.
  - `Sim/`: the simulation, in plain C#, deterministic, with a fixed step.
  - `Sim.Tests/`: its tests (xUnit).
  - `Game/`: the Godot project, with rendering, interface and network.
- `docs/`: this README's images.

The first version of the game, in TypeScript and Phaser, is no longer in the tree: the `web-final`
tag keeps its last state, sources, sprites and documentation.

## Credits and license

Sprites: the Void packs by Foozle and Space Breaker by zintoki, under CC0. Godot Engine logo:
Andrea Calabró, under CC BY 4.0. The details are in [CREDITS.md](CREDITS.md).

The game's code is under the [MIT](LICENSE) license. The works above keep their own.
