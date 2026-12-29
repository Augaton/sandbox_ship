# Sons et musique

Bruitages, morceaux, mixage. Entrées dans l'ordre où elles ont été écrites, la plus récente en dernier.

- Musique et sons d'interface (2026-11-03, après la 1.0.0) :
  - Cinq morceaux de plus, écrits dans `MusicScore.cs` avec les instruments de `MusicSynth.cs` et un nouveau, `Lead`
    (une voix pour les mélodies) : « drift » au menu (fa lydien), « horizon » (ré dorien) et « front » (do mineur) dans
    la galaxie, « assault » (ré mineur, 126) et « siege » (mi mineur en demi-temps, 88) en bataille, chacun en trois
    couches comme le premier. Les morceaux longs passent deux fois leurs accords : la seconde fois, une mélodie.
  - Un thème joue son premier morceau la première fois (le menu, celui de l'ouverture), puis un autre que le dernier ;
    après 150 s, il passe au suivant en fondu sur les 4 dernières secondes de la boucle (`MusicPlayer.TurnFrom`).
  - Les sept morceaux d'origine sortent identiques à l'octet près (`--music-dump`). Les nouveaux sont amenés au même
    niveau (-18 dB RMS) ; leurs boucles se rejoignent sans saut.
  - Mémoire : Godot garde la musique en QOA (`AudioStreamWav.LoadFromBuffer`, encodé sur le fil de la musique), cinq fois
    moins que les échantillons. Bruit mesuré contre le PCM : 30 dB sous la musique au pire, 39 à 45 dB sur un morceau ;
    jointures de boucle intactes. Les flux tiennent 11,5 Mio pour 57 Mio d'échantillons (18 Mio avant, pour le tiers de
    musique). Les pistes d'un fil partagent leurs tampons, l'écho n'a plus qu'une ligne de retard de sa longueur, et une
    collecte « Aggressive » rend au système ce que .NET avait réservé pendant le rendu. Export release, bataille de
    55 s : 460 Mo en régime contre 576 pour la 1.0.0 ; pic de 633 Mo contre 576 pendant le rendu (18 s, en arrière-plan,
    6 s avant).
  - Interface (`Sfx.Hook`, pour tout contrôle qui entre dans l'arbre) : clic plus franc, son d'action principale
    (`HudKit.Primary`, boutons « MenuPrimary »), cases cochées et décochées, crans des curseurs (hauteur selon la
    valeur), refus sur un bouton désactivé, survol au pointeur dans le menu et les dialogues seulement (`Sfx.HoverSounds`)
    et aux touches partout, souffle à l'ouverture et à la fermeture d'un écran du menu ou d'un dialogue.
- Mixage (2026-11-04) : les sons d'interface et les avis, repris aux niveaux de la version web, passaient 20 à 33 dB sous
  la musique (clic −49 LUFS, survol −59, contre −26 pour la musique du menu, aux volumes par défaut). Chacun est relevé
  après son rendu, sa forme gardée (`Sfx.Lift`, +13 à +23 dB) : clic −29, alerte −27, action principale −27, cases −29 et
  −30, refus −31, ouverture et fermeture −32, crans −34, survol −37. Les sons de bataille gardent leur mixage : une grosse
  bataille (`--start=stress`) tient à −25 LUFS, la musique de la galaxie et du menu à −26, celle de bataille de −31 au
  calme à −27 au plus fort. Un limiteur (`AudioEffectHardLimiter`, plafond −0,3 dB) tient le bus principal : les deux
  volumes au plus fort, une bataille monte à −3 dBFS. Mesure : `tools/loudness.py` (BS.1770 ; musique sur toute sa durée,
  effet sur ses 100 ms les plus fortes), sur `--sfx-dump` et `--music-dump`, ou `--record` sur un `--music-record`. Une
  capture lit les volumes du joueur : la lancer avec `XDG_DATA_HOME` vers un dossier vide pour mesurer aux volumes par défaut.
- Bruitages « Packs » (2026-12-04, à la demande de l'utilisateur ; branche `sons`) : atelier « Sons et musique » sur Claude
  Design (https://claude.ai/artifact/RmHZRXnCKJp5YmviC4Jn6b), cinq directions de bruitages, quatre de musique et le roulement.
  L'utilisateur a retenu E, « Packs », pour les bruitages seulement. Ni la musique ni les règles de mélange proposées (trois
  prises par son, distance, musique qui s'efface, couches à la mesure) ne sont portées. La salle propre à chaque son l'est,
  telle qu'on l'entend sur la planche E (prise 0).
  - Sons : 19 enregistrés, pris aux packs « Interface Sounds » et « Sci-Fi Sounds » de Kenney (CC0, téléchargés sur
    OpenGameArt) : toute l'interface (clic, survol, action principale, cases, crans, refus, ouverture, fermeture), les tirs
    (laser, rayon, ion, missile, torpille), les impacts (coque, bouclier, interception) et les explosions. Torpille et
    explosion gardent sous l'enregistrement une couche de la synthèse « Coque » (corps grave, crépitements). Le reste vient
    de cette synthèse : balle, rafale, faisceau et son bourdon, capacité, alerte, construction, saut, corne.
  - Fichiers : `assets/sounds`, 20 WAV 16 bits mono 44,1 kHz (1,1 Mo), convertis des .ogg par `sox -D` ; les deux
    thrusterFire sont réduits à 1,2 s. Import en PCM (`compress/mode=0`) : `Sfx` lit leurs échantillons dans
    `AudioStreamWav.Data`, et le QOA que Godot choisit par défaut ne s'y lit pas. Licence et changements :
    `assets/credits/LICENSE-kenney.txt`. Crédits : carte « Graphismes » de l'intro (Bruitages, Kenney) et liste du menu.
  - Rendu : `Sfx.cs` reprend `audio.js` ligne à ligne (mulberry32, condensat FNV-1a du nom pour les tirages, biquad, salle
    de type Freeverb, lecture interpolée avec fondus). Le rendu du jeu (`--sfx-dump`) et celui de l'atelier ont la même
    longueur et une corrélation de 1,00000 sur 25 sons sur 27 ; torpille 0,995 et missile 0,990, l'atelier lisant un extrait
    réencodé en ogg. La salle de chaque son est un flux stéréo à part, joué sur sa propre réserve de 16 lecteurs, au volume
    et à la hauteur du son sec. Elle n'est pas copiée dans les 9 positions de panoramique (82 Mo sinon).
  - Niveaux : chaque son vaut celui d'avant à 0,05 dB près, mesuré comme dans l'atelier (RMS de ses 100 ms les plus
    fortes) ; pic le plus haut à −4,3 dBFS. Une table `Level` en dB remplace `Lift`. En LUFS (`tools/loudness.py`), l'écart
    avec avant va jusqu'à ±3,9 dB (missile −3,9, ouverture +3,5) : c'est ce que l'utilisateur a entendu sur la planche.
  - Démarrage : rendus sur le fil principal, les sons retenaient la première image 1,7 à 1,8 s (0,67 à 1,06 s avant ce
    changement ; machine chargée à 10). Ils se rendent désormais sur un fil d'arrière-plan, comme la musique ; les
    enregistrements sont lus avant, sur le fil principal. `Sfx.Attach` prend 70 à 88 ms. Les sons sont prêts 8 à 9,6 s
    après, avant la fin de la forge des sprites (12,5 à 14,3 s), donc avant le menu ; jusque-là, `Play` se tait.
  - Mémoire : 42,8 Mo de flux de bruitages, contre 17,5.
  - Vérification : `dotnet build` du jeu sans avertissement, `lang.py --check` à 0 (4 textes ajoutés), capture sans écran
    de la carte de l'intro. Suite non relancée : elle ne compile que `Sim`, que ce changement ne touche pas.
    Le portage n'a pas été écouté dans le jeu : il est seulement comparé à la planche.
- Musiques B, C et D en roulement (2026-12-09, à la demande de l'utilisateur, d'après la planche « Roulement » de l'atelier « Sons et musique » ; branche `musique`) :
  - Décision : les lots de la galaxie et de la bataille passent de 3 à 6 morceaux, les 3 d'aujourd'hui (direction A) plus un morceau
    de chacune des directions B « Amirauté », C « Dérive » et D « Puce ». Le menu reste à ses 2 morceaux. Le roulement n'a pas
    bougé (`MusicPlayer.Pick`, `TurnFrom`, 150 s puis relais en fin de boucle, fondu de 4 s) ; `Pick` passe par `MusicPlayer.Choose`,
    le même tirage sorti en fonction statique pour être essayé. Pas de règles de mélange (variations, distance, effacement sous les sons).
  - Portés ligne à ligne depuis le moteur de l'atelier (`audio.js`, gardé hors du dépôt) : `Core/MusicVoices.cs` (instruments : cordes,
    chœur, cor, timbale, taiko, cymbale ; pad FM, séquenceur, sub, clap, montée de bruit ; impulsion, triangle, arpège, bruit et grosse
    caisse de puce, en `partial class MusicTrack`) et `Core/MusicScoreMore.cs` (partitions, graines de l'atelier). Seuls les tirages
    aléatoires diffèrent (`System.Random` contre le générateur de l'atelier). Morceaux, tous rendus à la suite des autres :
    `galaxy-b` (mi dorien, 92, 41,7 s), `galaxy-c` (la éolien, 100, 38,4 s), `galaxy-d` (ré mixolydien, 112, 34,3 s) ;
    `battle-b-*` (do mineur, 120, 32,0 s), `battle-c-*` (mi phrygien, 110, 34,9 s), `battle-d-*` (la mineur, 150, 25,6 s), chacun en
    trois couches. Les durées de boucle sont celles de l'atelier. Le premier morceau de chaque thème reste celui d'aujourd'hui
    (les nouveaux sont rendus en dernier). Aucun nom de morceau n'est montré au joueur (rien à traduire, `lang.py --check` à 0),
    synthèse maison : rien à créditer. Ni Sim, ni protocole, ni réglages, ni sauvegardes touchés.
  - Niveau (`--music-dump` puis `tools/loudness.py`, aux volumes par défaut, même gain `TargetRms` que les autres) : galaxie
    −25,8 (B), −26,5 (C), −26,3 (D) LUFS contre −26,2 à −26,1 pour les trois d'aujourd'hui ; bataille, couches réunies : calme
    −34,6 (B), −32,2 (C), −34,4 (D) contre −31,0 à −32,4 ; calme + mouvement −32,5, −30,0, −31,0 contre −28,0 à −29,3 ; tout ensemble
    −27,7, −26,8, −27,7 contre −26,6 à −27,0. B et D sont donc 2 à 3 dB plus bas au calme (l'équilibre des couches est celui de la
    partition, le gain porte sur leur somme comme pour A), au même niveau au plus fort. Pics −1,6 à −14,9 dBFS avant le volume du
    joueur, aucun échantillon écrêté ; couture de boucle entre 0,3 et 5,7 fois l'écart moyen entre deux échantillons (A : 0,2 à
    3,4 ; `battle-d-calm` 5,7 et `galaxy-d` 4,1 sont des marches de triangle et d'impulsion à 4 bits, voulues).
  - Mémoire et démarrage (export de développement, gamescope sans écran, `--start=menu --music-record`, dossier XDG vide, deux lancements
    de chaque, charge de la machine de 7 à 14 sur 4 cœurs : bruit fort) : flux de musique 11,5 → 18,2 Mio (+6,7 Mio) ; « mémoire
    de Godot » 146,6 → 168 à 191 Mio ; processus 589 à 612 Mio avant comme après ; rendu complet sur le fil de musique (priorité
    basse) 69 et 71 s → 97 et 142 s ; le menu a commencé à jouer à 20,3 et 19,9 s avant, 27,9 et 25,9 s après, sur des charges différentes,
    sans que le premier rendu (le menu, inchangé et toujours le premier) y change quoi que ce soit : non concluant. Images lentes
    (plus de 25 ms, logiciel de rendu, 150 s) : 277 et 566 avant, 1107 et 309 après : le bruit de charge couvre tout écart. Le tampon
    du fil de musique ne grandit pas (le plus long morceau reste `horizon`, 91 s). Rendu paresseux non fait : +6,7 Mio et quelque
    40 s de fil de fond en plus sont jugés acceptables ; les morceaux nouveaux entrent dans le lot à mesure qu'ils sont rendus,
    et la bataille ne pioche que dans ce qui est prêt. À reprendre si un poste plus modeste se plaint.
  - Vérifié : `dotnet build` du jeu, 0 avertissement ; `lang.py --check` 0 ; `--music-dump` (durée de chaque pièce, lots par thème
    et mille tirages de `Choose` sur chacun : menu 2 morceaux, galaxie 6, bataille 6 ; 0 répétition, tous les morceaux atteints).
  - Pas vérifié : **jamais écouté**, ni dans le jeu ni hors du jeu ; le rendu n'a pas été comparé au son de l'atelier par corrélation
    (`audio.js` n'a pas été exécuté sous node : la structure, les durées et les tonalités sont celles de la planche, et le niveau
    est fixé par la même formule) ; aucun relais B, C ou D n'a été vu jouer dans le jeu (le roulement lui-même n'a pas changé) ;
    `dotnet test Sim.Tests` non relancé, la simulation n'ayant pas changé.
- Musiques : instruments et transitions (2026-12-09 ; branche `musique2`). Seulement la façon dont les morceaux d'avant (A : menu et
  `drift`, galaxie, `horizon`, `front`, bataille, `assault`, `siege`, et les deux ponctuations) sonnent et s'enchaînent : ni notes, ni
  tempo, ni durée de boucle, ni tonalité, ni les morceaux B, C et D (leurs WAV sortent identiques à l'octet près, vérifié sur un
  `--music-dump` complet avant et après). Synthèse maison, aucun fichier audio.
  - Instruments (`MusicSynth.cs`, réservés aux pistes créées avec `lively: true`, c'est-à-dire A ; B, C et D gardent le son de leurs
    instruments). Les tirages nouveaux viennent d'un flux à part (`life`, graine fixe) : les tirages de la partition (quelles notes le
    menu omet, l'écart de chaque note) tombent comme avant, et le rendu reste reproductible. Nappe : la hauteur de chacune des trois
    scies dérive de quelques centièmes de demi-ton, lentement et chacune à son rythme, et le filtre s'ouvre pendant que l'accord
    gonfle. Pincé : deux triangles à trois centièmes d'écart (chorus), filtre ouvert à l'attaque qui se referme pendant que la note
    sonne, toucher différent à chaque note (±12 %). Mélodie : deuxième triangle, filtre qui s'ouvre, vibrato de taux et de départ
    propres à chaque note. Cloche : partiels très légèrement désaccordés, toucher variable. Basse en scies : deuxième scie, saturation
    douce (`Soft`, un cubique, avec un gain de rattrapage d'un décibel). Cuivres : attaque un peu bas puis montée en hauteur,
    même saturation. Batterie : chaque coup lit un autre bruit, avec hauteur et toucher légèrement différents (avant, tous les coups de
    caisse claire et de charleston étaient le même échantillon). Drone : le filtre respire. Salle : de 4 peignes et 2 passe-tout à
    8 et 4, soit le Freeverb complet de `Sfx.Room` à demi-fréquence (les retards sont ceux de `Sfx.FreeverbCombs` et
    `FreeverbAllpasses`, désormais partagés, divisés par deux ; `Sfx.Room` n'a pas changé).
  - Niveau (`tools/loudness.py`, volumes par défaut, intégré en LUFS, avant → après) : chaque morceau A reste à 0,1 dB près (menu
    −26,1 → −26,0 ; `drift` −26,0 → −26,0 ; galaxie −26,2 → −26,1 ; `horizon` −26,1 → −26,1 ; `front` −26,2 → −26,2). Bataille, couches
    cumulées (calme / +mouvement / +fureur) : `battle` −31,0 / −28,0 / −26,6 → −30,7 / −28,2 / −26,8 ; `assault` −32,4 / −29,3 / −26,6
    → −31,8 / −29,4 / −26,6 ; `siege` −30,6 / −28,9 / −27,0 → −30,2 / −28,8 / −27,0 (écart maximal 0,6 dB). Ponctuations −25,6 → −25,5 et
    −25,2 → −25,2. Il a fallu deux rattrapages, trouvés à la mesure : les deux triangles du chorus à 0,7071 chacun (à 0,5 leur
    puissance moyenne tombait de 3 dB) et le gain de la saturation (la couche de mouvement perdait 6 dB). Aucun échantillon écrêté,
    pics −11,9 à −20,4 dBFS avant le volume du joueur. Couture de boucle (écart entre le dernier et le premier échantillon, en fois
    l'écart moyen entre deux échantillons) : 0,4 à 2,0 après contre 0,2 à 4,2 avant ; le repliement de la queue sur le début n'a pas changé.
  - Coût (`--music-dump` de A seul, processeur du processus par morceau, 3 passes alternées avant / après sur une machine chargée de 5 à
    20 : bruit fort, écarts de 40 % entre passes d'une même version ; le meilleur de trois, puis la médiane) : menu 2,39 → 2,49 s
    (médiane 2,96 → 3,07), bataille (trois couches) 4,04 → 4,40 s (4,37 → 4,51), galaxie 2,32 → 2,54 s (2,64 → 3,32), tous les morceaux A
    31,99 → 37,34 s (37,6 → 49,8). Le meilleur de trois reste sous +30 % (+4, +9, +9 et +17 %) ; la médiane de la galaxie et du total en
    dépasse, sans que je sache départager le bruit : à refaire sur une machine au repos. Mémoire : non remesurée (le lancement
    `--music-record` complet n'a pas fini son rendu en 150 s sous cette charge) ; les durées en échantillons sont les mêmes, donc les
    flux QOA aussi à quelques octets près, et la salle ne prend que quatre lignes de retard de plus, de moins de 800 valeurs.
  - Transitions (`Music.cs`, `MusicMix` pour les courbes) : le fondu entre deux thèmes (et d'un morceau au suivant) est à puissance
    constante (`MusicMix.Fade` : sinus d'un lissage de la progression ; la somme des carrés des deux côtés vaut 1 à 4e-16 près partout,
    contre −3 dB au milieu en linéaire) et d'un seul temps pour la sortie et l'entrée (avant, la sortie durait toujours 2,5 s, l'entrée
    4 s au lancement). Entrée du premier thème en douceur (même courbe, pente nulle au départ). Les couches de bataille passent par une
    porte à hystérésis (`MusicMix.Gate`) : mouvement s'ouvre à l'intensité 0,26 et ne se ferme qu'après 4 s sous 0,12, fureur s'ouvre à
    0,60 et ne se ferme qu'après 4 s sous 0,40 ; le volume suit une rampe lissée (2 s à l'entrée, 5 s à la sortie), plus de volume
    continu qui suit l'intensité. Sous une intensité qui oscille autour des seuils, le volume d'une couche faisait demi-tour 20 à 79
    fois en 120 s (59 pour la fureur à 0,50 ± 0,25 toutes les 4 s) ; il ne le fait plus du tout, et son plus grand saut par image à 60 Hz est
    de 0,0125. Après un combat à l'intensité 0,95, la fureur sort à 19,6 s et le mouvement à 27,9 s. Ponctuation : la musique recule en
    0,35 s au lieu d'un saut, revient en 4,2 s, et sur tous les thèmes (avant : la bataille seule) ; les couches se relâchent à leur
    pas ; si le thème change dans la minute qui suit, le thème de bataille sort en 4 s au lieu de 2,5. Pause de bataille (`Music.Feel`
    reçoit `Paused`) : la musique recule de moitié en 0,3 s, revient en 1,5 s, et l'intensité et les couches restent où elles sont
    (avant, l'énergie retombait pendant la pause). Le roulement (150 s, fondu de 4 s) n'a pas bougé. Les couches ne sont pas calées
    sur la mesure : une couche entre au moment où l'intensité passe le seuil.
  - Écouter : `godot/build/ecoute-musique/avant/` (code de dev d4c13e7) et `apres/` (16 WAV chacun, nommés comme les morceaux : `menu`,
    `drift`, `galaxy`, `horizon`, `front`, `battle-{calm,motion,fury}`, `assault-…`, `siege-…`, `victory`, `defeat`), dans `godot/build`
    (ignoré par git). Refaire : `MUSIC_DUMP_A=1 godot --headless --path godot/Game --audio-driver Dummy -- --music-dump=DIR` (A seul, sans
    B, C ni D ; sans la variable, tout) ; le même lancement affiche le temps de rendu et du processeur de chaque morceau, puis la
    vérification des transitions (« Transitions : OK »).
  - Vérifié : `dotnet build` du jeu, 0 avertissement ; `lang.py --check` 0 ; niveaux, pics et coutures ci-dessus ; B, C et D inchangés à
    l'octet ; courbes de fondu et portes de couche sous des intensités qui oscillent (`CheckTransitions`) ; un lancement `--start=battle`
    sous gamescope sans écran a joué le thème de bataille (couches au calme) sans erreur. Les « sept morceaux d'origine à l'octet
    près » de l'entrée du 2026-11-03 ne valent plus pour A.
  - Pas vérifié : **jamais écouté** : rien ne dit que cela sonne mieux, seulement ce qui a changé et ce que les mesures montrent ;
    ni le fondu, ni les couches, ni la pause, ni la ponctuation n'ont été entendus ni vus passer dans une vraie bataille (le lancement
    de contrôle n'a pas eu de combat) ; mémoire non remesurée ; coût à refaire au repos.
- Règles de mélange du son (2026-12-09 ; branche `melange`). Quatre règles de la planche « Le mélange en jeu » de l'atelier « Sons et
  musique » ; la salle propre à chaque son était déjà portée. Aucune option : les réglages audio n'ont que le volume, le volume de la
  musique et le silence, pas d'interrupteur de ce genre. Code : `SfxMix` (courbes, dans `Sfx.cs`), `MusicMix.Ducker` et `Gate` (`Music.cs`).
  - Variations : **pas de trois prises par son** (variante bon marché) : elles tripleraient les flux de bruitages (42,8 Mio) et le jeu
    n'a qu'un enregistrement par son (un fichier par son dans `assets/sounds`, pas de variantes de rendu). Reste la hauteur tirée à
    ±0,4 demi-ton, passée aussi à la salle, et le niveau à ±6 % (la planche : de 0,88 à 1 ; centré ici pour que la puissance moyenne
    reste celle d'avant : −0,001 dB sur 10 000 tirages). Dans `Sfx.Play`, donc pour tous les sons sauf `Tick` (sa hauteur dit la valeur
    du curseur). Le tirage de lecture est un `Random.Shared` : hors de `Sim`.
  - Distance : pas de copie « loin » rendue d'avance (elle doublerait la part directe en mémoire). `Sfx.Play` prend `far` (0 à 1) :
    la part directe garde `1 − 0,45·far`, la salle passe à `1 + 1,5·far`, et le son joue sur un des trois bus passe-bas (`SfxFar1` à
    `SfxFar3`, créés dans `Attach`, filtre à 12 dB par octave, envoyés au maître : le limiteur reste en aval), à la coupure
    18 000·(1300/18 000)^far atteinte à 1/3, 2/3 et 1 (sous 1/6, bus du maître). Le lointain est quantifié à trois pas (planche : continu).
    `BattleScreen.Play` donne `far = Far(zoom, éloignement du centre)`, avec le zoom plafonné à 1 : au zoom 1 et au centre, `far` vaut 0
    et le son est celui d'avant ; au zoom 1 sur le bord de l'écran, 0,17 (coupure 11 kHz, direct 0,92, salle 1,26), donc un léger
    changement du mélange d'une bataille de près ; au zoom 0,25, 0,56 au centre et 0,87 au bord. Le gain « de loin » existant
    (`0,45 + 0,55·zoom`) reste. Les sons sans position (cors, alertes, saut) ne passent pas par là : `far` 0.
  - La musique s'efface : `Music.Duck(profondeur, tenue)` appelé par `Sfx.Play` quand le son part vraiment (après le limiteur de
    cadence) : cor 0,45 pendant 1,4 s, grosse explosion 0,5 pendant 1,4 s, alerte et saut 0,7 pendant 0,6 s (l'explosion simple de
    la planche, 0,82, n'est pas portée : hors de la demande). Un son joué à un gain moindre creuse moins (saut lointain à 0,35 :
    0,895 au lieu de 0,7). Descente en 0,1 s (constante de temps 0,03 s), retour en 1,5 s (0,45 s), un appel plus profond pendant la
    tenue creuse plus, un plus léger ne change rien. Facteur à part (`MusicMix.Ducker`) ; avec l'effacement des ponctuations, c'est
    le plus bas des deux qui compte, non leur produit ; la ponctuation elle-même n'est pas touchée. Dans la galaxie aussi : une
    alerte de la galaxie y baisse la musique de la galaxie.
  - Couches à la mesure : `MusicScore.Bar` donne la mesure de chaque morceau de bataille (4 temps de son tempo : 2,31, 1,90, 2,73, 2,0,
    2,18 et 1,6 s) ; `MusicPlayer` regarde si la lecture vient de passer une ligne de mesure (`GetPlaybackPosition`, qui avance bien
    sur le flux synchronisé : lu dans un vrai combat) et la porte (`Gate`, hystérésis inchangée) ne fait suivre sa rampe à son état
    qu'à ce moment : une couche entre et sort sur un temps fort, en 0,4 s à l'entrée et 1,2 s à la sortie (2 s et 5 s hors mesure,
    toujours le cas pour un morceau sans couches). La relâche d'une ponctuation reste immédiate. Attente d'une mesure au plus.
  - Mesures. Mémoire (export de développement, gamescope sans écran, `--start=menu` avant, `--start=stress` après, dossier XDG
    vide, machine chargée de 23 à 40 sur 4 cœurs : bruit fort) : flux de bruitages 42,8 Mio avant et après (pas de prises ni de copies),
    pic du processus (VmHWM) 592 → 554 Mo (bruit), sons prêts 39,7 s → 37,5 s du lancement (bruit : rien d'ajouté au rendu, seulement
    trois bus de filtre à la création). Le temps de démarrage des sons n'a donc pas changé qu'à ce bruit près ; non mesuré à machine
    au repos. Courbes (`--sfx-dump=DIR`, qui lance `SfxMix.Check` et `Music.CheckTransitions`, « Mélange des bruitages : OK » et
    « Transitions : OK ») : tirages dans les bornes, `far` à 0 au zoom 1 au centre, coupures et gains sur une grille zoom × éloignement ;
    effacement : cor à 0,47 en 0,10 s, creux 0,450, retour à 0,98 en 1,50 s après la tenue ; alerte à 0,72 en 0,08 s, retour en 1,23 s ;
    plus grand saut d'une image à 60 Hz 0,23 (cor) et 0,13 (alerte) : une descente de 2 dB en une image, voulue (rapide) ; couches
    à la mesure sous deux tempos : la couche se lève à la première ligne après l'ouverture de la porte (à une image près), se rabat
    à la première ligne après sa fermeture, plus grand saut par image 0,062 (rampe de 0,4 s), au lieu de 0,0125. Niveau : le niveau
    moyen des sons ne change pas (variations centrées, `far` 0 au centre) ; le limiteur du bus est intact ; les WAV d'écoute n'écrêtent pas
    (crêtes −10,0 à −11,7 dBFS, avant comme après, aux volumes par défaut).
  - Écouter : `godot/build/ecoute-melange/avant/` et `apres/` (`rafale` : six Bullet et quatre Click, trois fois ; `distance` : une
    explosion de près, à mi-chemin, au loin ; `effacement` : la musique de bataille au plus haut sous une alerte, un cor et une grosse
    explosion). « Avant » est le jeu sans les règles, rendu avec les mêmes fonctions. Refaire : `SFX_LISTEN=1 godot --headless --path
    godot/Game --audio-driver Dummy -- --sfx-dump=DIR`. Rendu hors ligne : le rééchantillonneur (linéaire) et le passe-bas (biquad, Q 0,5)
    ne sont pas ceux de Godot, qui filtre à 12 dB par octave avec sa résonance par défaut.
  - Vérifié : `dotnet build` du jeu, 0 avertissement ; `lang.py --check` 0 ; les courbes ci-dessus ; un lancement `--start=stress` sous
    gamescope sans écran, son muet (pilote Dummy), 170 s sans erreur : les trois bus créés, la bataille jouée, les couches montées
    (mouvement et fureur à 1,00 à l'intensité 0,88), la lecture avancée de 2,9 à 33,8 s.
  - Pas vérifié : **jamais écouté**, ni dans le jeu ni hors du jeu ; rien ne dit que ces réglages sonnent bien (pitch ±0,4, creux du cor,
    attente de la mesure, filtre de loin). Non vu : un son qui joue réellement sur un bus de loin (le pilote Dummy ne fait rien entendre
    et rien ne trace le bus choisi), la descente de 2 dB par image du ducking (Godot lisse le volume sur sa mémoire tampon, non
    vérifié : pas de clic attendu), l'entrée d'une couche sur une ligne de mesure à l'oreille (la décision est vérifiée sur valeurs,
    la position lue sur le flux seulement par son avancée).
- Sons par race (2026-12-29, demande d'Augaton ; `Core/Sfx.Races.cs`). Chaque race a ses huit tirs (balle, rafale, rail, laser, rayon, ion,
  missile, torpille) et le son de son arme spéciale. Les impacts, explosions, faisceaux tenus et l'interface restent communs, les Errants gardent
  les tirs communs.
  - Deux versions refusées par Augaton : la première synthétisée (« fais que les sons fasse pas "IA" »), la deuxième encore faite de lasers et de
    moteurs électroniques, sous l'écho à peignes (« sa fais moins IA mais encore un peu »). Depuis, que des prises de son superposées :
    Kla'ed coups de feu, tonnerre et moteurs ; Nairan ressorts et souffles d'air ; Nautolan éclaboussures et bulles ; Orghast pioche, pierre et
    glace qui craque ; Vahri coups de feu, tôle et chaînes ; Aelith verre et porcelaine ; Xyrr abeilles et ailes ; Mékhane marteaux, leviers
    et arcs électriques. Les lasers viennent de vrais ressorts frappés, dont la hauteur descend.
  - Rendu (`Natural`) : transpositions modérées, lecture cubique, saturation douce (`Drive`), couches décalées et dosées un peu différemment à
    chaque prise (`Loosened`), écho diffus qui s'assombrit (`Space`) au lieu des peignes de `Room`, gardés pour les sons communs.
  - Trois prises par tir (fichiers et hauteurs différents), tirées au hasard : une salve ne répète pas le même son.
  - Armes spéciales : `Sound.ArmCharge` au lancement, calé sur la charge de `Arms`, puis `Sound.ArmStrike` à l'impact. Égide et Escadre n'ont
    que le premier. Quatre lecteurs réservés : les tirs ne les coupent pas. L'impact fait reculer la musique comme une grosse explosion.
  - Niveaux : chaque prise est amenée au niveau du tir commun, pondéré comme l'oreille (`Heard`) ; la première mesurée avec `loudness.py`, de
    −0,7 à +0,9 LU. La cadence limite reste comptée par type de tir, toutes races réunies : pas plus de voix qu'avant.
  - Coût : rendus à la demande sur le fil des bruitages (`Sfx.Need`, à l'ouverture d'une bataille), 0,8 à 1,4 s par race (code optimisé) ; lecture des
    fichiers sur le fil principal, 20 à 30 ms par race. En QOA, cinq positions de panoramique : 3,1 à 4,9 Mio par race, 30,3 Mio
    pour les huit. Fichiers : 6 Mo de plus. Tant qu'une race n'est pas prête, le son commun joue.
  - Vérifié : `--start=stress` sans écran, tirs des trois races, avec traces temporaires. `--start=arms` l'a été sur la première version (même
    branchement). Refaire les WAV : `--sfx-dump=DIR`, un dossier par race. Pas vérifié : à l'oreille, et le coût sur un poste modeste.
- Vraies musiques (2026-12-29, demande d'Augaton ; `Core/Music.cs`, `Core/MusicMix.cs`). Toute la musique synthétisée est retirée (partitions,
  instruments, couches, `--music-dump`) au profit de morceaux de compositeurs sous CC BY 3.0 et CC BY-SA 3.0 (`assets/music`,
  `assets/credits/LICENSE-music.txt`). Les entrées plus haut sur les morceaux A, B, C et D ne valent plus.
  - Menu : Rise of Spirit (sous l'ouverture), Heart of Machine. Galaxie : Through Space, Nebula, A New Journey. Bataille au calme : Dark City,
    Orbital Elevator, Enemy Unknown. Combat : Orbital Colossus, Imminent Threat, Blackmoor Tides. Victoire : la fin de Rise of Spirit. Défaite :
    un extrait de Landing Sinister.
  - Un morceau se joue en entier (sa fin éteinte mise à part, `Tail`), puis passe à un autre du même lot en 4 s. Quitté en route, il reprend où il en était (galaxie après une bataille).
  - Bataille : le combat s'ouvre à l'intensité 0,30 (fondu de 2 s) et se referme après 10 s sous 0,12, jamais avant 40 s (fondu de 7 s).
  - Niveaux : chaque morceau est ramené à une cible, d'après son LUFS intégré noté dans `MusicLibrary` (`tools/loudness.py` les remesure) : −15,6
    au menu, dans la galaxie et au combat, −18 au calme, avant le volume du joueur. C'est le niveau de l'ancienne musique.
  - Chargement : un morceau n'est lu qu'au moment de servir, sur les fils de Godot ; plus aucun rendu au démarrage.
  - Vérifié : `dotnet build` sans avertissement, `lang.py --check` à 0, `Sim.Tests`, `--sfx-dump` (« Transitions : OK »), la vraie partie
    (`--start=menu`, `--start=stress`) et un scénario minuté (galaxie, bataille, combat, victoire, retour, relais de morceau). Pas vérifié : à l'oreille.
- Explosions, impacts et boucliers (2026-12-29, demande d'Augaton ; `Core/Sfx.Blows.cs`). Explosion, grosse explosion, collision, impact sur la coque,
  sur un bouclier et interception quittent la synthèse et le pack Sci-Fi Sounds pour des prises de son CC0 superposées, avec le rendu des sons de race
  (`Natural`). Premier essai avec des feux d'artifice, de la tôle et du verre, jugé trop faible par Augaton (« De meilleur son ? ») : chaque prise part
  maintenant d'une vraie explosion entière du jeu libre Endless Sky (domaine public), avec un coup de feu pour l'attaque et un éboulement pour les
  débris. Coque : plaque de métal et éclat. Bouclier : décharge ionique et arc électrique. Moins d'écho et de saturation ajoutés.
  - Trois prises par son, quatre pour les impacts de coque et de bouclier. Niveaux gardés (`BlowLoudness`) : +0,1 à +0,5 LU d'écart avec avant.
  - Rendus juste après les sons de l'interface, avant ceux des races, sans retarder le menu ; environ 6,3 Mio en QOA. Avant ce rendu, ils se taisent.
  - Restent synthétiques : le bourdon des faisceaux, la capacité, l'alerte, la construction, le saut, la corne, et des tirs des Errants.
  - Vérifié : `--start=stress` sans écran, avec traces temporaires. Pas vérifié : à l'oreille.
