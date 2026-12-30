# Campagne galactique

Carte, flottes, planètes, événements, nomades, diplomatie, fantômes, recherches antiques. Entrées dans l'ordre où elles ont été écrites, la plus récente en dernier.

- Campagne : trois tailles de galaxie, petite (1300 × 850, 10 à 12 planètes), moyenne (celle de la
  version web) et grande (2200 × 1350, 22 à 30 planètes) ; la galaxie classique garde la sienne.
  L'IA galactique ne reste plus chez elle quand les Errants tiennent le seul passage vers l'ennemi,
  et ne rappelle plus l'éclaireur parti prendre une planète libre derrière elle.
- Campagne : deux flottes ennemies qui se croisent sur une voie s'arrêtent là où elles se
  rencontrent et se battent (interception) ; aucune ne passe derrière les lignes de l'autre. Le
  vainqueur reprend sa route ; après une impasse, les deux font demi-tour. Aucune planète n'est en
  jeu, et une partie sauvegardée pendant le combat le reprend au chargement.
- Campagne, Lance stellaire : bâtiment de planète (station niveau 5, 30 000 cr, une par faction),
  qui charge 5 min puis frappe une planète ennemie à 3 voies au plus : plateformes, canon ionique
  et dock détruits, station abaissée d'un niveau, une mine perdue, flottes présentes réduites de
  moitié. Elle tombe avec sa planète. L'IA en construit une une fois riche et tire dès qu'elle est
  chargée sur la planète rivale la mieux défendue à portée.
- Campagne, contrôle de la carte : zoom (molette, + et -) et déplacement (ZQSD, flèches, clic
  molette, bords), H pour tout revoir ; une flotte en route se sélectionne, se redirige (demi-tour
  si plus court) ou s'arrête à la prochaine planète ; point de ralliement par planète pour les
  vaisseaux neufs ; listes Flottes, Empire (revenus, files, planètes inactives) et Journal (F, E, J).
- Campagne, ravitaillement : une flotte loin de son territoire (ni sur une planète à elle ou voisine,
  ni sur une voie qui y touche) perd 10 % d'état par minute, jusqu'à 30 % ; la régénération
  Nautolan s'y arrête aussi. Les Errants n'en souffrent pas.
- Campagne, spécialités nouvelles sur les galaxies générées (jamais la classique) : Nébuleuse (les
  flottes y sont invisibles à l'ennemi), Relais hyperspatial (flottes du propriétaire ×1,5 sur les
  voies qui en partent), Ruines anciennes (1 500 cr et un niveau de recherche au premier
  propriétaire), Académie militaire (les vaisseaux qui y sont construits sortent au rang 1). Tirées à
  part : la génération de la galaxie reste celle de la version web.
- Campagne, événements toutes les 3 à 5 min (le premier vers 4-6 min) : flotte abandonnée à
  récupérer, bande errante qui frappe une planète frontalière (détruit ses mines sans la prendre),
  tempête ionique (une voie à ×0,5 pendant 3 min), essor commercial (revenu ×2 pendant 4 min).
- Campagne, diplomatie (touche T) : trêves de 10 min, sans combat ni envoi de flotte entre les deux
  camps. Une IA accepte quand elle se sent la plus faible ou qu'elle se bat déjà ailleurs, et
  peut proposer elle-même ; rompue, elle refuse toute trêve pendant 15 min. Jamais avec les
  Errants.
  - Alliances : vision partagée, aucun combat, victoire commune (comme une équipe : sans elle, deux
    alliés restés seuls devraient se trahir pour finir). Une IA s'allie à qui elle fait confiance
    (40, ÷ son amitié) ou contre un tiers plus fort que chacun des deux, jamais pour finir la partie
    à deux. Rompue : 2 min de trêve pour séparer les flottes, rancune de 30 min, confiance -70 chez
    la trahie et -15 chez toutes les autres IA.
  - Commerce, en paix seulement : 1 crédit/s chacun, +1 par voie entre leurs planètes, 6 au plus ;
    il s'arrête avec la paix.
  - Tributs, offerts ou exigés : une somme, ou tant par minute pendant 10 min, contre une trêve. Le
    prix d'une IA : rien si elle se sent la plus faible, jusqu'au tiers de son revenu sinon. Un
    payeur qui cesse ou ne peut plus payer rompt la trêve. Une IA n'exige un tribut que d'un joueur :
    entre IA, tribut après tribut, deux IA restées seules ne finissaient plus la partie.
  - Confiance de chaque IA envers chaque camp (-100 à 100) : +3/min en trêve ou en commerce, +5 en
    alliance, -5 par bataille qu'on lui ouvre (pas sous -60 par les seules attaques), revient vers
    0 sinon. Elle ne joue pas sur les trêves : deux IA qui la gagnaient en trêve signaient la
    suivante pour toujours.
  - Réseau : commandes de galaxie 17 à 19, protocole 8, instantané de galaxie 3. Sauvegardes : les
    anciennes se chargent (leurs offres sont des trêves). Tests : `DealsTests`.
- Campagne : plusieurs planètes se sélectionnent (Maj + clic, rectangle) ; le clic droit y envoie
  toutes leurs flottes, un vaisseau commandé l'est sur chacune, et chaque planète a sa
  production en boucle (clic droit), qui attend les crédits, se perd avec la planète et se sauvegarde.
- Campagne : les Errants tiennent la planète la plus isolée des capitales (station niveau 3, plateformes
  niveau 3, canon ionique, dock, le Colosse et son escorte) ; ils ne construisent ni ne bougent, ne comptent
  pas pour la victoire, et leur planète se prend comme une autre. L'IA ne les attaque que nettement plus
  forte. Les primes gagnées en bataille (Colosse compris, avec son niveau de recherche) vont au trésor galactique.
- Diplomatie revue (2026-11-16) : un écran dédié (touche T, `GalaxyHud.DiplomacyScreen.cs`) remplace la liste du volet.
  En solo, il arrête le temps. En haut, le tableau des relations de tous les camps, IA entre elles comprises : alliés,
  trêve ou guerre, et commerce, vision, guerre commune, tribut, guerre jurée. À gauche, les camps. À droite, le camp
  choisi : son attitude (confiance et ce qui l'a fait bouger, `TrustCause`), les accords en cours et de quoi les finir,
  ses offres et demandes, une offre à composer (trêve, commerce, vision, tribut, en un bloc : `DealKind.Bundle`) avec la
  réponse que donnerait l'IA, les accords à part (alliance, guerre commune contre chaque tiers, tribut exigé,
  ultimatum), l'historique.
  - Accords nouveaux (`Sim/GalaxyAccords.cs`) : vision partagée, en paix, finie par la guerre ; guerre commune contre un
    tiers (10 min, les deux en paix et tous deux en guerre contre lui ; faire la paix avec la cible pendant ce temps la
    trahit : −40 de confiance chez le partenaire, −20 de réputation) ; ultimatum d'un camp au moins 1,5 fois plus fort,
    en paix : des crédits ou une planète frontalière (pas la dernière, gardée avec ses installations, les flottes de
    l'ancien propriétaire rentrent), 90 s pour répondre, sinon la guerre, annoncée, sans trahison ; demande d'aide d'une
    IA à un joueur (des crédits, ou défendre une planète : une flotte là sous 3 min, +20 de confiance si elle vient,
    −25 sinon) ; offre combinée, acceptée ou refusée d'un bloc, le tribut pouvant acheter la trêve.
  - Réputation de chaque camp (−100 à 100, vue de tous) : trahir une trêve −15, une alliance −30, une guerre commune −20,
    cesser de payer −10, un ultimatum −5, une promesse d'aide manquée −10 ; une trêve tenue jusqu'au bout +2, un tribut
    payé jusqu'au bout +3, une guerre commune menée à son terme +3, une aide venue +8. Elle revient vers 0 de 0,01 par
    seconde ; une IA la pèse pour un quart dans son estime (`Galaxies.Regard`).
  - IA : réponses expliquées (`DealWhy`, `GalaxyAi.Reason`) et prévues (`GalaxyAi.PreviewFor`, calculée par l'hôte et
    envoyée au joueur en réseau) ; contre le camp qui domine (35 % de toute la puissance et 1,4 fois le suivant,
    `GalaxyAi.Leader`), une IA cherche une guerre commune avant de demander la paix, et lui demande 1,5 fois plus pour une
    trêve ; une IA jurée refuse la trêve de sa cible et la vise en priorité ; elle propose la vision à qui elle estime
    (30) ; elle demande de l'aide à un joueur allié ou estimé quand une de ses planètes est attaquée et qu'une flotte de
    ce joueur est à deux voies (une demande toutes les 4 min au plus) ; une IA difficile ou agressive bien plus forte
    qu'un joueur en trêve lui adresse un ultimatum (un toutes les 15 min au plus) ; la difficile prévient un joueur 30 s
    avant de rompre une trêve. Elle parle à un joueur selon sa personnalité (`AiSaid`, `Remarks`) : avertissement,
    menace, remerciements, trahison, bienvenue, coalition, demande d'aide, gratitude, déception, défi.
  - Historique (`Galaxy.Chronicle`, 400 lignes au plus, sauvegardé ; 120 envoyées par instantané : ce qui concerne le
    joueur, et les trêves, alliances et guerres communes de tous). Commande `ProposeAccord` (galaxie, étiquette 20),
    instantanés de galaxie 5, protocole 12 ; les anciennes sauvegardes se chargent. Tests : `AccordsTests`.
  - Mesures entre IA (Release), après : campagnes 36 terminées sur 36, médiane 12 min (15,6 avant), victoires Nairan,
    Kla'ed, Nautolan environ 16, 13, 7 (21, 8, 7 avant) ; personnalités en campagne 56, 63, 50, 25, 56 % (équilibrée,
    agressive, défensive, économe, technologique), aucun nul, médiane 35 min ; niveaux à revenu égal : Difficile bat
    Normale 45 à 3, Normale bat Facile 38 à 10, Difficile bat Facile 42 à 6. Ultimatums et demandes d'aide ne visent
    que les joueurs : ces séries ne les voient pas, ni rien de ce qu'un humain fera de l'écran.
  - Sécurité : une IA qui a cédé à un ultimatum n'y cède plus devant le même camp pendant 15 min (`UltimatumMemory`) ;
    avant, un joueur fort la vidait de ses crédits ultimatum après ultimatum. Une ligne d'historique dont le complément
    ne va pas avec sa sorte (une planète qui n'existe pas, une réplique inconnue) est refusée à la lecture d'un instantané
    et retirée d'une sauvegarde, comme une promesse d'aide, une offre ou une guerre commune qui désigne une planète ou un
    camp absent (`Galaxies.SaneEntry`) : l'écran ou le pas qui les cherchent tombaient. Les causes de confiance sont lues
    finies. Le fuzz couvre `ProposeAccord` et des instantanés avec accords, historique de chaque sorte et promesse.
  - Performances (banc console en Release, avant la diplomatie contre après) : un instantané de galaxie était passé de 7 à
    13,5 Kio à 15 à 34 Kio, la réponse prévue de chaque IA y étant recalculée à chaque envoi. Elle est gardée 3 s par IA
    et par joueur, et recalculée aussitôt après un événement diplomatique (`GalaxyAi.Mind`, `Galaxy.DiploChanges`) ;
    l'écran de l'hôte s'en sert aussi. Le contact entre deux camps (`GalaxyAi.Contact`) parcourait toute la galaxie et
    faisait une liste de voisins par planète : deux passes sur les voies maintenant, sans rien allouer, mêmes réponses
    (les parties du banc finissent aux mêmes instants). Trêves, pactes et tributs se cherchent sans fermeture, et les
    oublis par pas (rancunes, causes, offres, guerres communes, promesses) ne copient plus rien. Après : instantané 6 à
    9,5 Kio, pas de campagne 19 à 29 Kio (21 à 33 avant la diplomatie).
- Campagne qui dure (2026-11-17, à la demande de l'utilisateur, choix faits avec lui) : plus grande galaxie, plus de
  rush, une diplomatie qui sert. Chaque partie neuve en a les règles (`CampaignSetup.Of`, `Sim/GalaxyEndurance.cs`) ; une
  galaxie faite sans (`CampaignSetup.None`, par défaut dans les tests) et les anciennes sauvegardes restent comme avant.
  - Galaxie Immense (`MapSize.Immense`, campagne seulement) : 3400 × 2100, 54 à 64 planètes, en sept à neuf régions
    séparées par une bande vide, reliées par une seule voie entre deux régions voisines, plus d'autres voies au hasard
    pour contourner les goulets (`GalaxyGen.Regions`) ; des noms à elle, deux sites Errants, et la vue s'ouvre zoomée sur
    la capitale du joueur. Les trois autres tailles gardent exactement leurs tirages.
  - Indépendants (camp 7, `Galaxies.Independent` = `Lobby.MaxSide`, pas une faction) : chaque planète libre a une
    garnison qui ne bouge jamais (plateformes, frégates, un soutien, un croiseur pour les plus riches), plus forte loin
    des capitales et sur les planètes riches ou spéciales (`Garrison`, sans tirage : la galaxie classique reste en
    miroir). Vaincue, elle laisse la planète au vainqueur ; ses vaisseaux ont l'allure du peuple de la planète, en gris.
    Elle ne compte ni pour la victoire, ni comme menace pour l'IA. Les lecteurs réseau acceptent le camp 7.
  - Capitales fortifiées : station niveau 2 et deux plateformes au départ ; tant que son camp la tient avec sa station,
    une capitale relève une plateforme perdue toutes les 90 s, jusqu'à deux (`Planet.Home`).
  - Paix de départ (salon : 10 min par défaut, aucune, 5 ou 15) : une trêve inviolable entre grands camps d'équipes
    différentes (`Truce.Opening`) : ni rupture, ni ultimatum, ni confiance gagnée ; une seule annonce à la fin (`PeaceOver`).
  - IA patiente : marge d'attaque de 50 % ramenée à 20 % en dix minutes (40 % à 10 % en six avant), 90 s de regroupement
    entre deux frappes sur une faction rivale (`Regroup`), flottes réparées à 65 % avant de repartir. Elle rassemble aussi
    son offensive sur la planète d'un allié qui touche l'ennemi, et avance de planète amie en planète amie : deux camps
    alliés à un même troisième ne finissaient jamais leur guerre.
  - Lassitude de guerre (`Sim/GalaxyRelations.cs`, 0 à 100) : une bataille contre une autre faction en ajoute 15 × la
    part de sa puissance perdue (10 au plus), une planète perdue 6, la capitale 15, chaque front tenu 0,5 par minute ; elle
    retombe de 2 par minute, de 4 sans guerre en face. Elle coûte jusqu'à 30 % du revenu. Une IA lasse (45) accepte et
    propose la trêve même plus forte, et demande moins pour la paix ; jamais quand il ne reste que deux camps, qui
    signaient trêve sur trêve et ne finissaient plus (première mesure : lassitude à 100 partout, une partie à deux sans fin).
  - Paix durable (`DealKind.Peace`, `Truce.Lasting`) : sans fin, elle ne se rompt pas, on la dénonce (`Denounce`) : 2 min
    de trêve puis la guerre, réputation -3, confiance -10. Une IA l'accepte de qui elle estime, par lassitude ou plus
    faible ; jamais avec le camp qui domine, ni si elle n'aurait plus personne à combattre ; elle la dénonce contre le
    camp qui domine, ou quand plus personne n'est en guerre avec elle. Signée pendant la paix de départ, elle lui succède.
  - Commerce : 1 cr/s, +1 par voie commune (4 au plus), +10 % de la valeur des planètes du plus pauvre des deux, le tout
    de ×0,5 à ×1,5 en 10 min de commerce (`Pact.Since`), 30 au plus.
  - Convaincre les indépendants (`Galaxies.Court`, commande `Court`) : depuis une planète voisine, un à la fois, au prix
    de ce qui la garde plus 300 par point de revenu, moins cher avec une bonne réputation ; 120 s plus tard la planète
    rejoint le camp avec sa garnison et ses plateformes. Le premier qui finit l'emporte, les autres récupèrent la moitié ;
    attaquer la planète met fin à sa propre négociation. L'IA le fait quand ses crédits le permettent, l'agressive rarement.
  - Échanges (`DealKind.Planet`, `DealKind.Tech`), en paix ou en alliance : une planète (jamais une capitale ni la dernière)
    ou un niveau de technologie passe de l'un à l'autre contre des crédits, 0 pour un cadeau qui réchauffe une IA. L'IA
    vend au-dessus de la valeur, achète en dessous, ne vend ni au camp qui domine ni sa technologie à plus fort qu'elle.
    Les recherches d'un camp en paix avec le joueur lui sont connues (instantané).
  - Correctif : une bande errante gagnait sans fin contre des plateformes sans station (la bataille finit aussitôt, les
    plateformes restaient, la suivante repartait au pas d'après : 12 000 batailles dans une partie). Ce qui reste en orbite
    tombe maintenant avec le défenseur vaincu.
  - Réseau : protocole 15 (réglage `Peace`, camp 7), instantanés de galaxie 6, commande `Court`, `ProposeAccord` avec sa
    technologie. Tests : `EnduranceTests`, `RelationsTests`, `GalaxySizesTests`.
- Diplomatie en dialogue (2026-11-19, à la demande de l'utilisateur, maquette validée avec lui) : l'écran (touche T),
  jugé incompréhensible (un mur de boutons, une « réponse prévue » en rouge à côté de presque chacun), devient un
  dialogue avec un camp à la fois. La liste des camps reste à gauche.
  - En haut, le camp choisi : son humeur en un mot (amicale, bienveillante, réservée, méfiante, hostile,
    `GalaxyAi.Attitude` : d'après sa considération, jamais mieux que méfiante tant qu'elle garde rancune), sa raison
    dans ses mots (la cause qui a le plus fait bouger sa confiance dans ce sens ; sinon le camp qui domine, ta
    réputation, son humeur ou sa personnalité) et la jauge de confiance.
  - Cinq intentions : faire la paix (trêve, paix durable), commercer (accord commercial, vision partagée, échange
    d'une planète ou d'une technologie), s'allier (alliance, guerre commune contre chaque tiers), exiger ou menacer
    (tribut, ultimatum en crédits ou pour une planète), et une cinquième nommée d'après la paix en cours (rompre la
    trêve ou l'alliance, dénoncer la paix ; « Déclarer la guerre », éteint en guerre et pendant la paix de départ).
    Chacune porte un indice d'humeur, pas la réponse mot pour mot : ouverte, réticente, hostile, et pour les menaces
    « elle te craint » ou non (`GalaxyAi.LeaningOf`, tiré de `PreviewFor` ; réticente si des crédits ou le temps
    peuvent la décider, hostile pour une rancune, une guerre jurée, le camp qui domine, ou plus de confiance manquante
    qu'un cadeau n'en achète). Elle s'ouvre sur ses formes, chacune avec son indice ou ce qui l'empêche ; un clic propose.
  - À droite, le fil : ce que tu proposes, sa réplique (« D'accord. », « Non. » et sa raison, désormais à la première
    personne, ou une contre-offre), ses offres et demandes (aide, ultimatum, tribut, trêve…) avec leurs boutons tant
    qu'elles tiennent, ses paroles, et ce qui est signé, rompu ou fini, dit comme l'historique, qui te tutoie
    désormais (« Tu romps la trêve »). La vue garde le fil de la partie en cours, 40 lignes par camp ; une offre faite
    avant (une sauvegarde chargée) se répond au bout du fil. Une offre ne fait plus surgir sa fenêtre quand le fil de
    son camp est à l'écran. Au second plan, l'onglet « Relations et historique » : le tableau de tous les camps et
    l'historique avec le camp choisi.
  - Contre-offre (`GalaxyAi.Counter`, appelée par `Galaxies.ProposeDeal` chez l'hôte) : une IA qui refuserait ce qu'un
    joueur propose mais l'accepterait contre des crédits le dit par une offre en retour (`DealOffer.Counter`), au lieu
    d'un refus : une trêve qu'elle se croit trop forte pour signer, à son prix de paix sur une trêve, payé d'un coup ;
    une paix durable, une alliance, le commerce, la vision ou une guerre commune pour lesquels la confiance lui manque,
    au prix de la confiance qu'un cadeau peut encore acheter (40 crédits le point, `CreditsPerTrust`, 15 points au
    plus par trêve comme avant), si cela la décide ; une planète ou une technologie à son prix. Acceptée, le prix se
    paie comme un tribut d'un coup (la trêve vient avec s'ils étaient en guerre, la confiance achetée aussi), puis
    l'accord se conclut. Jamais entre IA, ni malgré une rancune, une guerre jurée ou le camp qui domine. Proposer de
    nouveau le même accord retire la contre-offre, qui aurait sinon été prise pour acceptée ; l'IA répond à neuf.
  - Supprimé : l'offre à composer (trêve, commerce, vision, tribut d'un bloc) et sa réponse prévue, les réponses
    prévues des accords à part, le détail chiffré des causes de confiance, le prix de la paix envoyé au joueur
    (`GalaxyAIState.Asked`, ce que la contre-offre dit maintenant). L'offre combinée (`DealKind.Bundle`) reste dans la
    simulation et le réseau, mais l'interface ne la propose plus.
  - Réseau : protocole 16, instantanés de galaxie 7 (le drapeau de contre-offre des offres et de `DealOffered`, plus de
    prix de paix). Le montant d'une offre et de `DealOffered` se lit fini, de 0 à `MaxTribute` (le prix d'une
    contre-offre s'affiche et se compare aux crédits du joueur), son temps fini et positif ; le fuzz couvre une
    contre-offre dans l'instantané et dans ses événements. Les sauvegardes gardent le drapeau, les anciennes se
    chargent sans. Tests : `AccordsTests` (contre-offres de trêve, d'alliance et de planète, sans les crédits,
    jamais entre IA, retirée par une nouvelle proposition, sur une réplique et dans une sauvegarde ; humeur et indices).
  - Vérification : `--deals` (avec `--seats=3`, deux IA) ouvre l'écran après une trêve et une alliance proposées à une
    IA bien plus forte, chacune contre-offerte ; `--deals=open` avant toute proposition, `--deals=accept` la trêve
    payée, `--deals=relations` l'onglet second. Captures en 1280×800 et 1280×720, en français et en anglais (aucun texte
    affiché sans anglais). Une réplique entre guillemets se traduit dans la vue (`Lang.T`), les guillemets selon la
    langue : un modèle « {0} » ne se traduisait pas, et « contre » d'une contre-offre devenait « versus ».
  - Ouvert : aucune mesure d'équilibrage entre IA n'a été refaite, rien n'ayant changé de ce qu'elles décident entre elles.
- Campagne, plafond de flotte (2026-11-19, à la demande de l'utilisateur, à la façon d'Empire at War) : au-delà d'un millier de
  vaisseaux, une bataille de planète fatiguait l'ordinateur. Chaque camp aligne au plus N points de flotte à la fois, ses vaisseaux
  sur le terrain et ceux en saut (`World.FleetCap`, `Reserves.Points`) ; le reste attend dans la réserve de la bataille et saute dès
  qu'une place se libère. Points : petit 1 (éclaireur, chasseur, bombardier, corvette), moyen 2, croiseur et rempart 4,
  transporteur et cuirassé 6 (leurs appareils et leurs tourelles), Titan 12, Léviathan et Colosse 20 ; un héros compte comme sa
  coque. Le plafond se règle au salon de la campagne, en solo comme en réseau (l'hôte pour tous) : Faible 150, Normal 300 (par
  défaut, et celui des anciennes sauvegardes), Élevé 500. L'escarmouche et les modes n'en ont pas (0).
  - Ouverture (`Battle.CreatePlanetBattle`, `Battle.Opening`) : le défenseur commence placé, chaque classe en proportion de sa part
    des points de sa flotte (les héros toujours), puis une de plus par classe, de la plus lourde à la plus légère, tant qu'il reste
    de la place ; l'attaquant arrive en hyperespace dès le début, sa part en formation dans sa zone d'arrivée, à droite. Chaque
    camp a un point d'arrivée (`FactionState.Arrival`, à 800 près) où sa réserve peut toujours sauter, même sans rien à lui sur
    le terrain ; son point de ralliement y est mis.
  - La garde est dans `Reserves.CanDeploy` (« Plafond de flotte atteint ») ; `Deploy` n'amène d'une escadrille que ce qui tient.
    L'IA de bataille de la campagne (`Battle.UpdateBattleAI`) appelle sa réserve chaque seconde (`Reserves.CallAll`, qui ne tente
    plus un vaisseau sans place, ni une sorte qui vient de ne trouver aucun point), près de sa flotte sur le terrain (son
    ralliement suit le vaisseau le plus près du centre de la flotte), son point d'arrivée en repli. Un camp qui n'a plus rien sur
    le terrain appelle la sienne de lui-même, même commandé par un joueur : retenue, elle ne faisait que figer la bataille
    jusqu'au repli.
  - Campagnes entre IA : sous le plafond, une planète fortifiée tient mieux, les renforts de l'attaquant arrivant un à un. Grande
    galaxie, deux IA, graine 30 de `GalaxySizesTests` : 37 min sans plafond, 208 min avec des renforts sautant au bord de la carte,
    99 min près de la flotte. Graines 30 à 34 : 99, 54, 28, 50 et 42 min sous le plafond (médiane 50) ; sans lui 37, 27, 139,
    plus de 150 et 73 min (médiane 73) : le hasard des graines pèse plus que le plafond. `GalaxySizesTests` laisse deux heures en
    grande galaxie au lieu d'une.
  - Ce qui n'est jamais entré rentre tel quel sur la carte galactique : `Survivors`, `HeroSurvivors`, `SurvivorCondition`
    (l'usure de la flotte, `ReserveCondition`) et les rangs (`ReserveRanks` : les meilleurs placés d'abord, chacun sortant de la
    réserve avec le sien). Un camp qui a une réserve ou des sauts n'a pas perdu (`Outcome`). `Battle.Power` compte ce qui
    attend comme il entrera (un exemplaire de chaque sorte, dans un monde à part) : la même puissance que la flotte entière posée,
    d'où la même issue prévue. Une bataille résolue seule ne se replie plus au bout de 600 s tant qu'une réserve attend : la plus
    grosse bataille de mesure en dure 644 au plafond Faible (887 avec les renforts au bord de la carte) ; l'impasse (240 s sans
    un tir) reste la garde.
  - Issue prévue remesurée (`OUTLOOK=1`, les batailles tirées au sort sous le plafond Normal, les campagnes entre IA sous le
    leur) : 1 200 et 1 129 batailles, « Victoire presque certaine » gagnée à 98,5 et 100 %, « Favorable » à 88 et 98,6 %,
    « Indécise » à 43 et 47 %, « Défavorable » à 15,7 et 3,8 %, « Défaite presque certaine » à 1 et 0 % (97,6 et 48 % aux
    mots extrêmes et indécis avant) : les seuils restent.
  - HUD : « Flotte 289 / 300 » en tête du panneau de réserve, en orange une fois plein ; une carte sans place est grisée, avec
    ses points et la raison dans la bulle. La vue s'ouvre sur les sauts d'un attaquant encore en hyperespace.
  - Mesures (banc console en Release, `FLEETCAP=1 dotnet test Sim.Tests -c Release --filter Measures_the_fleet_cap`, deux passes,
    machine chargée : charge 10 à 17 sur 4 cœurs) sur `Stress.Planet` : deux flottes de 570 vaisseaux (trois fois celle de la
    bataille de mesure, 1 082 points chacune) au-dessus d'une planète fortifiée, 90 s de bataille, l'IA de la campagne des deux
    côtés. Les entités ne dépendent pas de la machine, les temps si.

    | Plafond | Entités (moyenne, au plus) | ms par pas (moyenne) | ms par pas (médiane) | Résolue seule |
    |---|---|---|---|---|
    | Faible 150 | 410, 459 | 0,58 à 1,06 | 0,35 à 0,56 | défenseur, 644 s |
    | Normal 300 | 868, 946 | 0,92 à 1,44 | 0,85 à 1,37 | attaquant, 324 s |
    | Élevé 500 | 1 470, 1 616 | 2,61 à 4,50 | 2,34 à 4,05 | attaquant, 260 s |
    | Aucun | 1 929, 2 788 | 3,21 à 6,78 | 2,95 à 5,52 | attaquant, 249 s |

    Entités et issues de la dernière passe (renforts près de la flotte), temps des trois. Normal reste sous mille entités, les
    deux tiers de la bataille de mesure (1 300 à 1 500, à 60 images/s aux passes de performance), et coûte quatre à cinq fois
    moins de simulation que la même bataille sans plafond, qui monte à 2 800 entités au premier choc ; Élevé vaut la bataille de
    mesure, pour une machine qui la tient ; Faible en garde le tiers. Avec les renforts au bord de la carte, Élevé donnait la
    bataille au défenseur, et Normal la gagnait en 367 s. Dans le jeu (`--start=stress --fleet-cap=normal`, gamescope sans écran,
    même machine chargée, avant les renforts près de la flotte) : 764 entités à 15 s, 16,9 ms par image en médiane (23,8 en
    moyenne), 5,5 ms de simulation.
  - Réseau : protocole 17 (réglage `FleetCap` du salon), instantanés de bataille 12 : le plafond, le point d'arrivée du joueur,
    et sa réserve en séries d'une même sorte (3 000 chasseurs tiennent en quelques octets, au lieu de deux par vaisseau). Bornes à
    la lecture : plafond et réserve à 65 536 au plus, séries d'au moins un vaisseau, point d'arrivée fini, ramené dans la carte.
    Sauvegardes : champ `fleetCap`, Normal s'il manque ; un nom inconnu refuse le fichier. Tests : `FleetCapTests`, `FuzzTests`.
- Vétérans en campagne (2026-12-01, maquette « D · Vétérans en campagne » validée par l'utilisateur) : les flottes
  gardaient leurs rangs d'une bataille à l'autre (`Fleet.Ranks`), mais rien ne les montrait sur la carte.
  - Panneau de la planète, « Ta flotte » : une ligne ambre « 7 vétérans, dont 1 élite », puis sous chaque classe ses
    vétérans par rang, le meilleur d'abord (l'insigne commun, `InsigniaIcon`, et leur nombre ; l'info-bulle nomme le
    rang comme en bataille, `Hud.RankName`) ; les recrues seules n'ont rien de plus. La même ligne ambre sous une flotte
    ennemie visible, dans le volet des flottes et dans le panneau d'une flotte en route. Sur la carte, la marque d'une
    flotte qui a un élite porte l'insigne d'élite (12 px) à côté de son nombre, du côté opposé à la planète. Une
    promotion reconstruit le panneau (sa signature compte les rangs).
  - Détachement : « Qui part quand on détache ? », deux boutons, « Vétérans d'abord » (par défaut, le comportement
    d'avant) ou « Recrues d'abord », affichés quand la flotte a des vétérans ; le choix tient tant que la galaxie est
    ouverte, et vaut aussi pour l'envoi d'un seul vaisseau. Il part avec l'ordre (`GalaxyCommand.SendFleet.BestFirst`) :
    `RankCounts.Take(ships, bestFirst, fleet)` fait partir les recrues de la flotte, puis les rangs les plus bas ; il lui
    faut les vaisseaux de la flotte pour compter ses recrues. Sur le fil, une étiquette à part (22) : l'ordre habituel
    garde les octets d'avant et se lit « vétérans d'abord ». Les ordres de galaxie ne sont ni sauvegardés ni dans les
    rediffusions ; celles-ci lisent toujours les commandes 3. L'IA garde « vétérans d'abord ».
  - Invite de bataille : « Dont vétérans » sous « Tes forces » (insignes et nombres), « dont N vétérans » au bout de
    « En face », dont l'invite montre toujours toute la flotte (`BattleForce.Ranks`, de `Veterans.Survivors`).
  - Résolution automatique : elle jouait déjà les rangs (la vraie simulation, vaisseaux enrôlés avec leur rang).
    L'issue probable (`Battle.Power`) les comptait sur le terrain, mais ceux qui attendaient en réserve ou en
    hyperespace comptaient comme des recrues : sous un plafond de flotte, donc dans toute bataille de campagne,
    l'attaquant arrive tout entier par l'hyperespace et ses vétérans ne comptaient pas. `Battle.Pending` les range
    maintenant par rang (`ReserveRanks.RankOf`, les meilleurs d'abord, comme ils entrent). Mesure (20 frégates et 4
    croiseurs, tous élites, contre 20 frégates et une station) : puissance ×1,24 contre des recrues, avec ou sans
    plafond ; avant, ×1 sous le plafond. Le bouclier et la coque des tourelles ne grandissent pas avec le rang.
  - Académie militaire (`PlanetSpecial.Academy`, à la fin de l'énumération) : les vaisseaux construits là rejoignent
    la flotte au rang 1, escadrilles comprises (chasseurs, bombardiers), jamais les héros ; avec un point de
    ralliement, la flotte qui part les emmène avec leur rang. Placée par `AddNewSpecials` dans le même tour que les
    trois autres nouvelles : toujours un cinquième des planètes, chaque sorte un vingtième au lieu d'un quinzième ; une
    petite galaxie (deux nouvelles) en a une une fois sur deux. Les tirages des galaxies générées changent donc pour une
    même graine. L'IA de campagne la vaut comme un chantier orbital : planète à prendre (`Worth`, prix d'échange), station
    à y lever en premier, chantier où construire ; garnison des indépendants ×1,2. L'IA facile n'en tient pas compte,
    comme du chantier. Aide de la galaxie : une phrase sur les rangs gardés ; ni le codex ni le didacticiel de campagne
    n'énumèrent les particularités.
  - Traduction : un trou de pluriel d'un modèle (`{1:s}`) ne prend plus de mots (`Lang.Endings`) : « {0}
    plateforme{1} » avalait toute la liste d'« En face » et disait « 1 platforms » (défaut d'avant) ; « dont » compte
    comme un mot français resté (`FrenchLeft`), pour que la liste se traduise par parties.
  - Réseau : protocole 21, commandes 5 (les commandes 4 de la doctrine d'élite plus l'étiquette 22 des ordres de galaxie), instantanés de galaxie 8 (vétérans des flottes visibles et des forces d'une
    bataille, lus au plus autant que de vaisseaux). Sauvegardes : l'académie s'écrit par son nom ; une flotte lue n'a pas
    plus de vétérans que de vaisseaux. Tests : `CampaignVeteransTests` (ordre du détachement et ses octets, académie
    avec et sans ralliement, puissance des vétérans en attente, invite et instantané, sauvegarde), `GalaxyAiTests`
    (chantier, station, valeur), `SpecialsTests` (quatre nouvelles sortes, fréquences voisines), tests du fil.
    `RelationsTests` (des IA convainquent des indépendants et finissent la campagne) passe de la graine 2 à la graine 1 :
    le tirage nouveau a changé la galaxie de la graine 2, où personne ne convainquait plus ; la graine 1 garde les mêmes
    particularités et la même partie. Sur les graines 1 à 8 (trois IA, galaxie moyenne), avant comme après : des
    indépendants convaincus dans trois parties, fin en 32 min en moyenne avant, 29 après, aucune nulle.
    `FuzzTests.Battle_saves` dépasse sa seconde sur cette machine chargée (charge 30 à 48), déjà sur le commit de départ.
  - Vérification : `--veterans` sur `--start=campaign` (README : vétérans partout, la capitale en académie) ; captures en
    1280×800, dans un dossier de données vide, en français et en anglais, du panneau, du volet des flottes et de
    l'invite (`--raid=1 --speed=8 --choose=auto --answer=no --snap=…`).
  - Ouvert : les estimations de l'IA de campagne (`FleetStrength`, menaces, parts à envoyer) ne comptent pas les rangs ;
    les garnisons des indépendants n'en ont pas. Pas de mesure `BALANCE=1` refaite : seulement les huit parties ci-dessus.
- Nomades (2026-12-08, à la demande de l'utilisateur, d'après la maquette validée ; branche `nomades`). `GalaxySnapshot.Version` 8 → 9,
  `Protocol.Version` 27 → 28 (le réglage du salon et l'instantané de galaxie changent) ; `Commands.WireVersion` (8), `Snapshot.Version`
  de bataille (20), `Replays.FormatVersion` et le `Version` de `GalaxySave` (1) inchangés : les nouveaux champs d'une sauvegarde
  (`camp` d'une planète, `fleet` d'un événement) ont leur valeur par défaut, une sauvegarde d'avant les nomades se charge sans camp
  (`An_older_save_has_no_camps_and_loads`). Le relais en ligne ne change pas ; les serveurs `--server` sont à réinstaller.
  - Camps (`Sim/GalaxyNomads.cs`) : une planète libre par paire « capitale et rival le plus proche » (chaque capitale cherche le plus
    proche en voies ; paires distinctes), sur un plus court chemin entre les deux, la plus équilibrée d'abord, puis le plus petit numéro ;
    aucun camp si les deux capitales sont à moins de deux voies. Aucun tirage : pas de flux aléatoire consommé, la même galaxie donne les
    mêmes camps. Un camp est une planète des Errants (mécanisme existant : la garnison ne bouge jamais, personne ne l'attaque que le
    joueur et les IA, `Faction.Errant`), marquée `Planet.Camp`, sans station, une mine, trois frégates et un soutien (à peu près la
    garnison d'une planète libre à deux voies des capitales). Pas d'IA propre, donc ni extension ni contre-attaque ni raid : le plus
    simple qui reste lisible ; les raids rares et mal ciblés de la maquette sont écartés. Pris, le camp devient une planète ordinaire
    (`Capture` efface `Camp`). L'IA de galaxie les traite déjà comme les sites errants : barre de 1,4 fois la garde, passage barré tant
    qu'il reste un autre chemin. Le tribut et la route libre de la maquette ne sont pas faits (il n'y a pas de diplomatie avec les Errants).
  - Option « Nomades » (oui par défaut) au salon de campagne, comme la paix de départ : `Lobby.Nomads`, `LobbySettings.Nomads`,
    `CampaignSetup.Nomads` (faux dans `CampaignSetup.None`, donc dans tous les tests, le didacticiel et la règle de la version web ;
    `CampaignSetup.Of(.., nomads: false)` par défaut). Oui/Non seulement : les trois niveaux de la maquette (absents, rares, nombreux)
    ne sont pas faits.
  - Événement gardé : la caravane (`IncidentKind.Caravan`, dernier de l'énumération). Une flotte de quatre soutiens sort de l'ombre
    d'une planète des Errants et file vers une autre, un camp à l'un des bouts, de préférence à trois voies ou plus ; elle ne pille rien
    (`Raid` l'ignore), n'attaque pas, et rapporte la prime de ses vaisseaux (les primes existantes) à qui la coule, que ce soit un joueur,
    une IA ou une garnison. Elle finit quand sa flotte a disparu (coulée ou fondue dans la garnison d'arrivée) ou après 15 min. Une à la
    fois, seulement si un camp existe : sans camp, la liste des événements possibles et le flux d'`IncidentRand` sont ceux d'avant
    (`The_incident_stream_of_a_galaxy_without_camps_is_untouched`). Alerte, entrée du journal, note de la planète et anneau qui pulse
    autour de la flotte. Sur la petite galaxie, la traversée ne dure que quelques secondes : la fenêtre pour l'intercepter est courte.
  - Événements écartés : balise de détresse (même idée que l'épave : une flotte à la première arrivée, fusionnée), mercenaires (il faut
    une commande d'embauche : version de câblage des commandes, protocole, écran), migration (en campagne chaque planète libre est tenue
    par des indépendants : il n'y a pas de planète neutre libre où s'installer).
  - Mesures (`NOMADS=1` sur les bancs, `CampaignBalanceTests.BenchSetup` : `CampaignSetup.None` plus les camps, sans indépendants
    ni capitales fortifiées ; avant = même code, variable absente, identique à l'état de 2.6.0 : les chiffres des niveaux sont
    exactement ceux du lot précédent). Niveaux (`DIFFICULTY=1`, 48 parties par paire) : Difficile contre Normale 32-16 → 31-17,
    Normale contre Facile 28-19 et 1 nul → 34-14, Difficile contre Facile 34-14 → 29-19 (l'ordre est gardé, l'écart entre deux
    mesures est celui du bruit : ±7 sur 48). Campagnes entre IA (`CAMPAIGN=1`, 36) : 34 finies sur 36 → 35, médiane 15 → 16 min,
    de 4–55 → 5–51 min. Personnalités (`PERSONALITIES=1`, 16 parties par personnalité) : bataille identique (hors galaxie) ;
    campagne équilibrée 50 → 63 %, agressive 50 → 56, défensive 50 → 44, économe 50 → 31, technologique 50 → 56, 0 nul, durée médiane
    38 → 36 min (l'économe à 5 sur 16 est dans le bruit de 16 parties, pas de lecture plus fine faite). `BALANCE=1` (batailles) non
    refait : aucune règle de bataille ne change.
  - Coût du pas de galaxie (`NOMADS_PERF=1`, 4 galaxies moyennes à trois joueurs IA, 20 min, deux passes de chaque) : moyenne 0,598 et
    0,581 ms sans camp, 0,543 et 0,609 ms avec ; médiane 0,036 à 0,039 ms ; 99e centile 12,5 et 13,1 contre 12,8 et 14,2 ms : aucune
    différence au-dessus du bruit. Les camps n'ajoutent aucun travail par pas ; la caravane, seulement le pas où elle se décide.
  - Tests (`NomadsTests`, 11 et la mesure) : camps sur un plus court chemin, garnison, même graine = même galaxie, trois joueurs, nomades éteints =
    mêmes planètes, même `Seed`, aucun camp ni caravane en 40 min et même flux d'événements qu'avec la configuration sans nomades,
    camp pris puis planète ordinaire, un camp ne bouge pas et laisse les capitales, caravane de bout en bout et caravane coulée (la
    prime est versée), la caravane apparaît parmi les événements d'une galaxie à camps, aller-retour de sauvegarde et d'instantané,
    ancienne sauvegarde. La suite entière passe (1089 tests, dont ceux-là), `dotnet build` sans avertissement.
  - Vérifié à l'écran (gamescope, 1920×1080, `XDG_DATA_HOME` à part) : un camp (anneau doré, 4 vaisseaux) entre deux capitales avec sa
    note « Camp nomade » dans le panneau et l'info-bulle, un camp pris par l'IA à 7 min, une caravane en route (marqueur et anneau).
    `--load=FICHIER` marche maintenant avec `--start=campaign` (une ligne dans `Main.DevCampaign`) : la capture de la caravane est
    faite sur une sauvegarde fabriquée par un test jetable. Non vérifié : le bouton Nomades du salon à l'écran, l'alerte « caravane
    quitte… » et l'entrée du journal en jeu, l'anglais à l'écran, un client réseau réel, une galaxie immense, le camp pris à la main
    par le joueur, les nomades avec les indépendants et les capitales fortifiées des vraies parties (les bancs ne les ont pas).
- Mini-carte de la galaxie (2026-12-08 ; branche `minicarte`) : sur la carte de la campagne, un cadre en bas à droite de la zone
  carte (`GalaxyScreen.MiniMap.cs`, un `Control` ajouté au HUD par `GalaxyHud.AddOverlay`) montre toute la galaxie : les voies en
  traits fins, chaque planète en point de la couleur de son propriétaire (`Palette.Of`, grise sans propriétaire, à demi
  transparente là où le joueur n'a pas d'yeux, comme l'anneau de la grande carte ; rien de plus que ce qu'elle montre), les
  flottes du joueur en petits carrés blancs, et le rectangle de la vue (`FreeArea`). Un clic ou un glisser appelle `CenterOn`, la
  fonction de centrage existante : aucune logique de caméra nouvelle. Le cadre est un contrôle qui arrête la souris, donc la carte
  dessous ne reçoit ni clic, ni survol, ni molette. Masqué quand `zoom` vaut 1 (la galaxie entière tient à l'écran) et pendant
  l'écran de diplomatie. Réglage « Mini-carte de la galaxie » (`Settings.MiniMap`, activé par défaut) dans « Toutes les
  options… » (Général) et dans les options rapides en dehors des batailles, comme les autres réglages d'interface. Dessiné
  seulement quand le centre, le zoom ou la taille de fenêtre changent, et toutes les 250 ms sinon (flottes, propriétaires) ;
  aucune allocation par image. Ni Sim, ni protocole, ni sauvegarde. L'aperçu du trajet au survol et la boucle de production
  existaient déjà : rien n'y a été touché. Vérifié sur capture : galaxie immense en 1280×800 (ouverte zoomée) et en 1920×1080
  (zoomée par la touche +), un clic sur le cadre qui déplace la vue (rectangle et carte suivent), le cadre ni sur le panneau de
  planète, ni sur la barre des flottes inactives, ni sur les alertes ; absent à 1920×1080 tant que la galaxie tient entière.
  Non vérifié : le glisser (même code que le clic), l'anglais à l'écran, l'écran de diplomatie, la palette adaptée, une galaxie
  en réseau, un tiroir ouvert à gauche sur une très petite fenêtre, la mesure du coût du dessin sur la plus grande galaxie.
  `--input` : les images comptent depuis le premier écran montré.
- Nomades, suite (2026-12-08 ; branche `nomades2`). `Protocol.Version` 28 → 29, `Commands.WireVersion` 8 → 9 (`GalaxyCommand.Hire`, tag 23) ;
  `Replays.cs` lit maintenant le câblage 8 aussi (une rediffusion de bataille ne contient pas de commande de galaxie). `GalaxySnapshot.Version`
  (9), `Snapshot.Version` de bataille, `Replays.FormatVersion` et `GalaxySave.Version` inchangés : le genre d'événement `Mercenaries` est
  ajouté en fin d'énumération, le niveau est un champ de sauvegarde à valeur par défaut. Les serveurs `--server` sont à réinstaller.
  - Option à trois niveaux (`NomadLevel` : Off, Few, Many ; « Absents / Rares / Nombreux » au salon) : `Lobby.Nomads`, `LobbySettings.Nomads`,
    `CampaignSetup.Nomads`, `MenuChoice.Nomads`, `Galaxy.Nomads` (sauvegardé). Sur le fil le réglage est un octet : 0 et 1 sont l'ancien
    non et oui (Absents, Rares). Une sauvegarde sans le champ se lit Rares si elle a des camps, Absents sinon ; un niveau inconnu la refuse.
    Rares = exactement le comportement de la 2.7.0 (un camp par paire, caravane, aucun nouvel événement, flux d'`IncidentRand` identique) ;
    Absents = la galaxie de 2.7.0 sans camp. Les raids et les mercenaires ne viennent qu'avec Nombreux : plus simple, et Rares reste mesurable
    contre l'état d'avant.
  - Nombreux : un second camp sur la même route de plus court chemin quand les deux capitales sont à trois voies ou plus (de préférence non
    voisin du premier). Raid de camp : un événement de plus parmi les possibles, une bande part d'un camp contre la planète voisine tenue par un
    grand camp (joueur ou IA) la plus proche (distance sur la carte, sans calcul de force). C'est un incident `WarBand` : alerte, marque, note et
    pillage des mines inchangés. Bande : 2 frégates avant 12 min, 3 avant 25, ensuite 3 et un croiseur (celle des Errants : 3+1, 4+2, 4+2+un
    cuirassé). Jamais deux à la fois (`CampRaidBusy` : aucune bande de camp annoncée, aucune flotte d'Errants hors de leurs planètes qui ne soit
    pas une caravane). Un camp sans planète voisine tenue n'en envoie pas. Même flux aléatoire des incidents.
  - Mercenaires (faits ; le coût est resté raisonnable parce que `Court` avait ouvert le chemin d'une commande de galaxie) : incident
    `Mercenaries`, une compagnie à la fois (les vaisseaux d'un Spoils « sans bande », gardés dans l'incident comme ceux d'une épave, donc ni
    flotte ni pillage ni combat), sur une planète d'un grand camp à deux voies ou moins d'un camp, 240 s. `GalaxyCommand.Hire(planète)` : le
    propriétaire paie le prix de construction des vaisseaux pour sa race (arrondi à 50) et ils rejoignent sa flotte sur place ; refusée si
    la planète n'est pas la sienne, s'il n'y a personne, bataille en cours, ou crédits insuffisants (l'émetteur est celui du siège, comme
    `Surrender` ; il n'y a pas de journal de galaxie, un refus est renvoyé en `Message.Refused`). L'IA (pas la facile) engage quand ses
    crédits au-delà de son projet couvrent 1,2 fois le prix. Alerte, note de planète « Mercenaires », bouton « Engager les mercenaires (N cr) »
    dans le panneau, anneau qui pulse. Écart à la demande : ils campent sur une planète d'un camp, pas sur une planète libre ou au camp
    (en campagne, il n'y a pas de planète libre, et engager à un camp demandait de le prendre d'abord).
  - Mesures, `NOMADS=1` (Rares, = 2.7.0) contre `NOMADS=2` (Nombreux), mêmes bancs que l'entrée Nomades, machine très chargée par d'autres
    sessions mais résultats déterministes. Niveaux (`DIFFICULTY=1`, 48 par paire) : Difficile/Normale 31-17 → 28-20, Normale/Facile 34-14 →
    26-22, Difficile/Facile 29-19 → 32-16 (ordre gardé ; Normale contre Facile perd 8 victoires, un peu au-delà du bruit de ±7, à surveiller).
    Les chiffres Rares sont exactement ceux de la 2.7.0. Campagnes entre IA (`CAMPAIGN=1`, 36) : 35 finies → 36, médiane 16 → 16 min, de
    5–51 → 5–51 min. Personnalités en campagne (`PERSONALITIES=1`, 16 par personnalité, test de campagne seul) : équilibrée 63 → 50 %, agressive
    56 → 63, défensive 44 → 50, économe 31 → 31, technologique 56 → 56, 0 nul, médiane 36 → 36 min ; Rares identique à 2.7.0. Pas de
    dégradation nette du taux de victoire ni de la durée. Coût du pas de galaxie (`NOMADS_PERF=1`, 4 galaxies à trois joueurs IA, deux passes ;
    la première chauffe le JIT) : seconde passe moyenne 0,115 ms Absents, 0,127 Rares, 0,154 Nombreux ; médiane 0,008 à 0,011 ; 99e centile
    2,3 à 2,8 ms. Mesure bruitée (autres agents) ; les parties Nombreux durent plus de pas (36 076 contre 28 347), ce qui est de la
    simulation en plus, pas un coût par pas.
  - Tests (`NomadsManyTests`, 10, plus `Hire` dans les listes aller-retour, fuzz et protocole) : Absents = galaxie sans nomades, Rares sans
    raid ni mercenaires sur 40 min, second camp sur plus court chemin, raid annoncé, plus faible, vers la planète voisine la plus proche et
    seul, raid qui pille, compagnie (une à la fois, près d'un camp, repart sans camp), embauche (prix, vaisseaux, événement), refus (autre camp,
    Errants, planète sans compagnie, hors bornes, pauvre), déterminisme et aller-retour de sauvegarde et d'instantané, ancienne sauvegarde
    (Rares avec camps, Absents sans), salon et protocole. 1099 tests, tous verts, `dotnet build` sans avertissement, `lang.py --check` à zéro.
  - Vérifié à l'écran (gamescope, 1920×1080, `XDG_DATA_HOME` à part) : une sauvegarde fabriquée avec une compagnie à la capitale du joueur :
    la note « Mercenaires » et le bouton « Engager… » (grisé, 3 291 cr pour 3 300). Non vérifié : le clic d'embauche à l'écran, l'alerte, un raid
    de camp à l'écran, le bouton Nombreux du salon, l'anglais à l'écran, le réseau réel, la mercenaire d'une IA vue par un client.
- Nomades « Nombreux » gardés tels quels (2026-12-09, décision de l'utilisateur) : le second camp coûte à Normale contre Facile (96 victoires sur 144 en « Rares », 75 en « Nombreux », voir « Vérification et retouches »). Retirer ce camp défait le niveau plus qu'il ne le règle ; le déséquilibre est accepté pour un niveau facultatif.
- Plafond de flotte par empire et construction groupée (2026-12-11, à la demande de l'utilisateur ; branche `campagne-lot1`). Remplace le plafond d'engagement de l'entrée du 2026-11-19 (laissée plus haut pour l'historique).
  - Règle : un camp ne possède pas plus de points que le plafond du salon (Faible 150, Normal 300, Élevé 500, valeurs inchangées), ses flottes sur la carte (celles en bataille comprises) plus sa file de production (`Galaxies.FleetWeight`, `Sim/GalaxyFleetCap.cs`). `CanBuild` refuse un vaisseau ou un héros qui dépasserait (« Plafond de flotte atteint (146 / 150 points, cet ordre en ajoute 6) »), avant le test des crédits : l'IA ne voit pas un manque de crédits sur ce qu'elle ne pourra jamais acheter, et ne met rien de côté pour cela. La même garde couvre les boucles de production et l'embauche de mercenaires (`CanHire`). Un empire déjà au-dessus (ancienne sauvegarde, épave récupérée) garde ses flottes et ne produit plus ; les épaves et les ravitaillements hors chantier peuvent dépasser le plafond (mesuré : 316 points sur 300 une fois, par une épave).
  - Points par escouade (`Reserves.Points` donne les points d'un ordre ; `Galaxies.ShipWeight`, en soixantièmes de point, les partage entre les vaisseaux de l'escouade, `Ships.Defs.Squad`) : éclaireur et bombardier (escouade de 3) 1/3 de point chacun, chasseur (4) 1/4, corvette (2) 1/2, frégate, artillerie, soutien, torpilleur, brouilleur, furtif 2, croiseur de bataille et rempart 4, porte-vaisseaux et cuirassé 6, Titan 12, Léviathan et Colosse 20 ; un héros compte comme sa coque. Une escouade entière pèse donc exactement les points de sa classe. Choix : la fraction se compte vaisseau par vaisseau (pas d'arrondi par classe), et la corvette, par l'escouade de 2, vaut une demi-unité.
  - Bataille : plus de plafond d'engagement. Retirés : `World.FleetCap`, `Battle.Opening` et le quota, l'arrivée de l'attaquant par hyperespace, `FactionState.Arrival`, `RallyAtFleet`, la jauge « Flotte X / Y » du panneau de réserve et l'appel automatique de la réserve. Décision : l'arrivée en hyperespace de l'attaquant ne servait qu'avec le plafond (elle y était liée par la condition `FleetCap > 0`) ; elle est retirée, les deux camps sont posés dès le début comme avant le 2026-11-19. La réserve, les sauts et `CallAll` restent pour l'escarmouche et pour une ancienne sauvegarde de bataille (les champs retirés sont ignorés par `StateWire`). Une bataille de campagne reste bornée : chaque camp a au plus son plafond (300 points pour Normal, comme la mesure de PLAN du 2026-11-19 : environ 870 entités).
  - IA de campagne : `Crowded` (grandes coques seulement, chantiers montés) joue à la moitié du plafond de l'empire ; `PickShip` écarte les classes dont l'ordre ne tient plus ; `CapShare` disparaît : une flotte frappe tout entière (ce que la coupure par le plafond de bataille retenait n'a plus de raison). Le secours d'une planète garde sa part (`SplitShare`).
  - Construction groupée : `GalaxyCommand.EnqueueMany(Build, Planets)` (étiquette 24 des commandes galactiques, câblage 10, protocole 30, instantanés de bataille 21 ; les rediffusions de câblage 9 se lisent encore). `Galaxies.EnqueueMany` achète dans l'ordre de sélection et s'arrête au premier manque de crédits ; toute autre raison (planète non possédée, déjà construit, station requise, plafond, héros ou Lance déjà pris) saute la planète. Héros : la planète affichée seulement, comme avant. Validation de l'hôte : liste non vide, au plus 1 024 identifiants à la lecture et au plus le nombre de planètes à l'application, sans doublon ni planète hors carte, genre et classe connus ; une planète qui n'est pas à l'émetteur est sautée par `CanBuild`. L'écran compte « N sur M lancés » par un essai à vide (`dry`) sur sa propre galaxie avant d'envoyer : en réseau, c'est une prévision de la réplique, l'hôte ne renvoie que l'échec total. Les boutons de bâtiments s'allument tant qu'une des planètes sélectionnées peut, avec leur nombre ; « Flotte X / Y » est en haut de la carte (orange au plafond).
  - Sauvegardes : rien de changé dans la sauvegarde de galaxie (version 1, le plafond est celui de `fleetCap`, Normal s'il manque) ; la règle se déduit des flottes. Instantané de bataille 21 (sans plafond ni point d'arrivée, `StateWire` lit les sauvegardes d'avant). Didacticiel de campagne : plafond Normal (la flotte de départ en prend la moitié), sa carte sur la réserve devient celle du plafond d'empire.
  - Mesures (`CAMPAIGN=1`, 36 campagnes IA contre IA, Release, même machine ; avant = le code d'avant) : Normal, avant → après : finies 34 → 34 (les deux mêmes qui n'aboutissent pas), durée moyenne des finies 21,1 → 17,8 min, médiane 15,5 → 15 ; Faible 34 → 34 finies, moyenne 21,9 → 20,8, médiane 17,5 → 18 ; Élevé 35 → 36 finies, 20,4 → 18,0, médiane 15 → 15. Sur 84 campagnes Normal : 82 finies, moyenne 18,5, médiane 15. Aucune campagne ne s'effondre ni ne s'allonge hors du bruit des graines. Plus grosse flotte : au plus 140 vaisseaux (Normal), 84 (Faible), 243 (Élevé) ; un empire au plus 168, 86 et 245 vaisseaux ; petits appareils 40 % des vaisseaux en médiane ; l'IA dépasse rarement 170 points à Normal : le plafond ne la lie presque pas (le test `The_AI_never_owns_more_than_the_cap...` lui donne des crédits sans fin pour le faire jouer : jamais au-dessus). Variante essayée : frappe coupée à `Bar(cible) × 1,5` (le reste de la flotte vers la cible suivante) : 83 sur 84 finies, moyenne 20,2, médiane 16 ; écartée, un écart dans le bruit pour un comportement qui fait éclater même les petites flottes (deux tests de l'IA l'attendaient entières). Le banc affiche désormais points, vaisseaux, plus grosse flotte et part de petits appareils ; `CAP=low|high` règle le plafond, `SEEDS` le nombre de graines.
  - Sauvegarde forgée : une flotte de la sauvegarde de galaxie ne garde plus que 2 000 vaisseaux par classe (`GalaxySave.MaxOfAClass`) : tout ce qui est sur la planète se bat, et un milliard de frégates figerait la bataille (c'était 65 536, que le plafond de bataille ramenait à une poignée).
  - Mesure de coût (`FLEETCAP=1`) : deux flottes à la taille du plafond, tout sur le terrain ; reprise de la mesure du 2026-11-19 sous les mêmes noms (`Stress.Planet(seed, points)`).
  - Texte : lobby, didacticiel, aide, `--armada` (306 points, au-dessus de Normal, la production y est refusée) et README mis à jour. `lang.py --check` à zéro.
  - Reste : l'issue prévue (`OUTLOOK=1`) n'a pas été recalibrée pour des batailles sans réserve (retour au cas d'avant le 2026-11-19, déjà calibré) ; le plafond d'un camp qui a gagné des épaves peut être dépassé ; essai à l'écran (gamescope) : voir le compte rendu.
- Académie militaire en bâtiment, menu Formation (2026-12-11, à la demande de l'utilisateur ; branche `academie`). Remplace l'académie tirée au hasard de l'entrée « Vétérans en campagne » (laissée plus haut pour l'historique).
  - Bâtiment : `GalaxyBuildKind.Academy` (à la fin de l'énumération), `Planet.Academy` (0 à 3). Trois niveaux, chers comme les montées de station : 4 000, 9 000 et 18 000 crédits, 60, 90 et 120 s ; un niveau à la fois (« Déjà en cours »), et une station du même niveau (niveau 1, 2 puis 3). Terrestre comme le laboratoire : il change de main avec la planète et la Lance ne le touche pas. Les vaisseaux construits sur une planète qui en a un sortent toujours au rang 1 (`AcademyRank`), héros exclus, ralliement compris. Aucune commande neuve pour le construire : `EnqueueBuild` et `EnqueueMany` (construction groupée) le prennent comme les autres bâtiments, et le bouton du panneau compte « N/M planètes ». Son icône est dessinée par l'interface (l'insigne de rang 2 sur sa plaque) : l'académie n'a pas de coque en bataille.
  - Spécialité : `PlanetSpecial.Academy` ne se tire plus (`NewSpecials` n'a plus que la nébuleuse, le relais et les ruines : toujours un cinquième des planètes, chaque sorte un quinzième au lieu d'un vingtième ; les tirages des galaxies générées changent pour une même graine). La valeur 7 reste dans l'énumération : aucune valeur ne bouge sur le fil, et les anciennes sauvegardes, qui l'écrivent par son nom, se lisent encore. Lue (sauvegarde ou instantané), une planète qui l'avait devient une planète sans spécialité avec l'académie de niveau 1 (`Galaxies.FromOldSpecial`).
  - Sauvegarde de galaxie : version 2 (la 1 se lit encore : `Reads`). La convention du fichier dit qu'un champ à défaut n'en demande pas ; la version est montée à la demande de l'utilisateur, et les anciennes sauvegardes se chargent, converties. Les niveaux sont bornés à la lecture, une formation forgée (temps, prix) est ramenée à des nombres finis et positifs.
  - Formation : on choisit la flotte posée sur la planète (`Fleet.Training`, nouvelle classe `Training` : temps restant, prix payé, vaisseaux promus par rang visé). Chaque vaisseau monte d'un rang, des recrues au rang 1 puis du rang 1 au rang 2, jamais plus : `TrainMaxRank` = 2, les rangs 3 et élite se gagnent au combat. Les rangs sont ceux de `Veterans` (seuils 3/8/16, 2/6/12, 1,5/4/8 inchangés, `Fleet.Ranks` porte les vétérans) : pas de second système. Prix par vaisseau : 20 % du prix de sa classe pour le rang 1, 40 % pour le rang 2 (le rang 1 vaut +5 % de dégâts et de coque, +10 % de régénération : sous un plafond de flotte, c'est le qualitatif qui compte) ; durée 30 s pour le rang 1, 60 s si des vaisseaux montent au rang 2 ; payé au départ. Limites par niveau : le niveau 1 mène au rang 1 seulement, les niveaux 2 et 3 au rang 2 ; points de vaisseaux formés à la fois : 20, 50, 120 (cap Normal : 300). Une flotte plus grosse est formée en partie : les recrues d'abord, puis par classe dans l'ordre du jeu ; le menu le dit (« Points formés 19,7 sur 50 »).
  - Pendant la formation la flotte ne part pas (`SendFleet` et `RedirectFleet` : « Flotte en formation »), n'est plus dans les « flottes inactives », et les vaisseaux qui arrivent sur la planète la rejoignent sans être promus (`MergeFleets` prend la flotte en formation pour base). À la fin, la formation promeut au plus ce qu'elle avait payé, et ce que la flotte a encore (`Fit`).
  - Interruption (décision, la plus simple : aucune perte) : une bataille sur la planète (`Open`, la flotte se bat telle qu'elle est), une planète qui change de main, un niveau perdu, une flotte qui n'est plus là, ou l'ordre `StopTraining` ; la formation s'arrête et le prix payé revient entier, aucun rang gagné. Une formation interrompue ne reprend pas toute seule.
  - Réseau : protocole 32, commandes 12 (`Train(Fleet)` étiquette 26, `StopTraining(Fleet)` étiquette 27), instantanés de galaxie 10 (niveau de l'académie d'une planète vue ; flotte en formation : temps, durée, prix, pour son camp seulement). Validation de l'hôte (`Commands.Apply`, `CanTrain`) : la flotte est à l'émetteur, posée sur une planète à lui qui a l'académie, pas en bataille ni déjà en formation, des vaisseaux à former, les crédits ; le plafond de flotte ne change pas (rien n'est ajouté). Bornes à la lecture : identifiant non négatif, lecture coupée refusée ; une flotte absente, d'un autre camp ou un identifiant hors carte sont refusés sans rien payer. Les rediffusions de câblage 10 se lisent encore.
  - Interface : « Formation » sous « Ta flotte » d'une planète à académie ouvre le menu (flotte, vétérans, ce qui monte à quel rang, points, durée, prix, « Lancer la formation » ; la raison si c'est refusé) ; pendant la formation, le panneau montre le pourcentage et « Interrompre ». « Académie militaire » dans les bâtiments, « Aussi : académie militaire niveau N », l'info-bulle de la carte, une phrase dans l'aide de la carte et une dans le codex (au paragraphe des rangs d'une classe). `--panel=academy` et `--panel=training` (avec `--veterans`) pour les captures ; `--veterans` donne à la capitale une académie de niveau 1. Textes : `lang.py --check` à 0.
  - IA de campagne : elle bâtit l'académie (niveaux 1 et 2 seulement, jamais l'IA facile) quand la valeur de ses flottes vaut quatre fois le prix du niveau, de préférence là où ses flottes se rassemblent (sa planète de rassemblement, sinon la capitale), avant le niveau suivant de la station de la capitale. Elle forme une flotte inactive posée sur une planète à elle qui a l'académie quand aucune cible ne l'attend, qu'aucun ennemi n'est à portée (`Menace`) et que la caisse paie le prix ; une formation en cours s'arrête, prix rendu, dès qu'une menace approche. Une planète à académie vaut un peu plus à prendre (`Worth`) et sert de chantier comme un chantier orbital.
  - Mesures (`CAMPAIGN=1 SEEDS=14`, Release, `taskset -c 0-3`, 84 campagnes IA contre IA, tailles Small, Medium, Large, deux et trois camps, Normal ; les galaxies sont celles du nouveau tirage des spécialités, donc le point de comparaison est le même code sans l'académie de l'IA) : sans elle, 80 sur 84 finies, durée moyenne 19,2 min, médiane 15 (quatre parties sans vainqueur) ; avec l'IA qui bâtit et forme (code final, formation dès que la caisse paie), 82 sur 84, moyenne 19,4 min, médiane 15, de 4 à 58 min, deux parties sans vainqueur, dont une de celles d'avant (Small à 2, graine 43) ; plus grosse flotte au plus 152 vaisseaux (150 sans), 300 points au plus. Aucune nulle neuve en série : les parties qui ne finissent pas sont les grosses cartes à impasse d'avant, et tout changement de dépense de l'IA les déplace d'une graine à l'autre (à 36 campagnes : 36 sur 36 sans l'académie de l'IA, 33 avec la règle d'une première version, qui formait quand la caisse valait le double du prix et rien d'autre ; 34 avec la construction sans la formation ; à 84 la même première version donnait 79). Médianes à ~15 min, comme celles du dernier commit de l'ancien PLAN (15 à Normal). Sur six parties de Medium à 2 camps (8 à 15 min), l'IA bâtit une académie dans quatre et forme 0 à 2 fois par partie : ses flottes se rassemblent et partent, peu restent posées sans cible. La règle est donc inoffensive, et peu utile ; je la garde telle quelle plutôt que de la faire dominer. Écartées : former dès que la caisse paie le double (zéro formation dans le banc), bâtir au niveau 3.
  - Suite : 1120 tests verts en Release (`FuzzTests.Battle_saves` compris, sans relance), build sans avertissement, `lang.py --check` à 0. Captures 1920×1080 sous gamescope headless, données détournées, en français et en anglais : menu de formation, formation en cours, onglet des bâtiments.
  - Tests : `AcademyTests` (niveaux, prix et station requise, groupée sur trois planètes, conserve par capture, montée d'un rang à la fois, plafond du niveau 1, flotte mixte, capacité, refus, bataille, arrêt, ordre de planète perdue, arrivée de vaisseaux pendant la formation, commande et bornes, instantané, sauvegarde, IA qui bâtit et qui forme) ; `CampaignVeteransTests` (conversion d'une sauvegarde de version 1, valeur 7 inchangée) ; `SpecialsTests` (trois sortes) ; `GalaxyAiTests` ; `CommandsTests` et `BuildManyTests` (version 11, protocole 31) ; `EnduranceTests` (la capitale relève ses plateformes sous la paix de départ : le tirage nouveau de la graine 5 la faisait attaquer à 150 s).
  - Reste : la formation ne se fait que sur la flotte entière posée là (pas de choix des classes) ; pas de marque d'académie sur la carte ; l'IA ne sait pas détacher une partie de sa flotte pour la former ; le fil de la rediffusion lit les câblages 1 à 12 (les numéros ont suivi les vaisseaux mercenaires, arrivés avant : 11 et 31, étiquette 25). Le mélange de l'ancienne spécialité reste dans l'énumération tant qu'une sauvegarde peut la porter.
- Raids avec un enjeu (2026-12-15 ; branche `raids`, chantier 7 de la campagne). Demande : des raids plus fréquents et petits, avec quelque chose en jeu à chaque fois,
  lisible à l'écran. `Protocol.Version` 32 → 33, `GalaxySnapshot.Version` 10 → 11 ; `Commands.WireVersion` (12) et `GalaxySave.Version` (2) inchangés.
  - Avant : une « bande errante » (`IncidentKind.WarBand`) ne venait que de la loterie des événements (un tirage toutes les 3 à 5 minutes parmi
    sept possibilités, dont la bande des Errants, grosse, et, en Nombreux, la bande d'un camp, petite) ; elle était annoncée 30 s avant, puis envoyée contre une planète d'une faction.
    Arrivée, elle se bat contre ce qui est en orbite par la bataille de campagne ordinaire (`Clash`, `Battle`, `Settle` : jouée ou résolue seule) ; si elle gagne ou
    trouve la planète vide, elle la pille (`Raid`), ses mines tombent à zéro pour de bon, et elle disparaît. Repoussée, elle ne rapportait que les primes (20 % de la
    valeur des vaisseaux abattus). Le joueur n'était alerté que de la bande annoncée, sans montant ; la perte permanente des mines n'avait aucun cadre. Les nomades
    « Nombreux » ne donnaient qu'un raid de camp par vingt minutes environ (99 bandes annoncées sur 84 campagnes IA, tous camps confondus).
  - Règle retenue (la plus simple qui tient) :
    1. Cadence : en Nombreux seulement, un minuteur à part (`Galaxy.NextRaid`, sauvegardé, tiré dans le flux `IncidentRand`) lance une petite bande de camp (`CampBand` : deux
       à trois frégates, un croiseur après 25 min) toutes les 90 à 150 s après les trois premières minutes (`FirstRaid`, `RaidGap`, `RaidSpread`), une à la fois (`CampRaidBusy`),
       sur la planète voisine du camp la plus proche d'une faction (cible inchangée), sauf si elle est « perturbée ». Le raid de camp sort de la loterie. Absents et Rares :
       le flux des événements et leurs raids sont ceux d'avant (même minuteur absent ; le test de flux inchangé le garde).
    2. Enjeu : `RaidWorth` = une minute du revenu de la planète (60 cr au moins) ; `RaidStake` = ce que le pillage prend vraiment à son propriétaire (pas plus que sa caisse).
       Une planète pillée perd ces crédits et devient « perturbée » (`IncidentKind.Disturbed`, 2 min, `DisturbTime`) : son revenu est réduit de moitié (`DisturbOf` dans
       `PlanetIncome`) et aucun raid ne la vise (c'est aussi la limite par planète). Ses mines ne tombent plus : plus doux, et lisible (une note sur la planète, un
       événement à la fin, « La production de X reprend »). Un raid repoussé (bande des Errants battue ou repliée sur une planète d'une faction, pas un assaut contre un camp,
       pas sur une voie) rend au défenseur `SalvageShare` (moitié) de la valeur du raid, en plus des primes : `Galaxies.RaidSalvage`, compté dans `BattleToll.Salvage`
       (calculé avant la bataille, donc le même chiffre au bilan de fin de bataille, au journal et sur le fil).
    3. Lisibilité : alerte et journal « Raid sur Nérée dans 30 s : 540 cr et la production en jeu » (quatre variantes selon les crédits et une flotte du joueur à quai :
       « et ta flotte »), « Nérée pillée : 540 cr perdus, production réduite de moitié pendant 2 min », « Raid repoussé à Nérée : 330 cr repris sur les raideurs » ; le bilan de la
       bataille ajoute « Butin repris sur les raideurs : +330 cr » ; une note « Planète pillée » sur la planète ; aide en jeu et texte du salon mis à jour. Les camps des IA
       ne font plus de bruit : seules les planètes vues du joueur donnent une ligne.
  - Décisions : (1) le pillage ne prend plus les mines, il prend des crédits et ralentit la planète deux minutes : à valider (plus doux, change les raids de tous les niveaux,
    y compris la bande des Errants de Rares). (2) Pas de capture de flotte : une flotte isolée sur la planète visée se bat (entamée, ou détruite) et la ligne d'alerte la compte
    en jeu ; rien de plus. (3) Point d'extension pour la technologie ou le fragment antique : la valeur d'un raid et son butin sont une seule fonction de crédits
    (`RaidWorth`, `RaidSalvage`) ; ajouter un objet pris au pillage et rendu au défenseur se ferait là et dans `IncidentEnded`. Non fait. (4) Le butin repris à un raid battu est
    donné, non prélevé sur une caisse des Errants (ils n'en ont pas) : de l'argent neuf, la moitié de ce qu'un pillage aurait pris.
  - Plafond de flotte : inchangé, et hors de portée des raideurs. `FleetWeight`/`OverCap` ne comptent que les factions de la galaxie ; les Errants n'en sont pas, leurs bandes
    ont une taille fixée par l'âge de la galaxie (`CampBand`, `Spoils`). Un raid ne prend et ne rend que des crédits, jamais des vaisseaux. Un camp qui est le seul à
    lancer les petites bandes n'enfreint donc rien ; test `Raiders_hold_no_empire_so_the_fleet_cap_neither_binds_them_nor_changes`.
  - Didacticiel : la galaxie du didacticiel est créée sans événements (`incidents: false`) et sans nomades : ni minuteur ni raid, donc `TutorialGalaxy.Spares` (le rival
    n'attaque ni Orin ni Maru) reste vrai sans règle neuve ; test `The_tutorial_galaxy_is_never_raided`.
  - IA : aucune règle neuve. Elle subit les raids comme avant : `Menace` compte déjà les vaisseaux d'une bande annoncée contre une planète (les petites bandes remplissent
    `Ships`), d'où des renforts, et la planète pillée garde ses mines, donc rien à reprendre. Le banc ne la voit ni s'effondrer ni s'allonger.
  - Sauvegarde et réseau : `nextRaid` est un champ de sauvegarde à valeur par défaut (une ancienne sauvegarde le lit à 0 et tire au prochain pas ; négatif ou infini ramené à 0) ;
    `Disturbed` est ajouté en fin de l'énumération des événements, `IncidentEnded` prend `Credits` et `Repelled`, `BattleToll` prend `Salvage` (flottants lus bornés, positifs).
    Aucune commande neuve : rien à valider côté hôte de plus que ce qui l'était (le pillage et le butin se calculent chez l'hôte, la réplique les reçoit en événements).
    Les serveurs `--server` sont à réinstaller.
  - Mesures (`CAMPAIGN=1 NOMADS=2 SEEDS=14`, Release, `taskset -c 0-3`, 84 campagnes IA contre IA en Nombreux, Normal ; le banc compte maintenant les raids) : avant (b3c4fa7),
    82 sur 84 finies, moyenne 18,5 min, médiane 16, de 5 à 52, 99 bandes annoncées, 60 pillages ; après, 80 sur 84 finies (82 avec un trouble de 150 s : la chaîne est chaotique, les
    parties qui basculent sont des cartes à impasse, dont Small à 2 graine 43 déjà dans l'ancien PLAN), moyenne 18,1 min, médiane 16, de 5 à 50, 334 bandes annoncées (4 par campagne
    contre 1,2), 204 pillages (109 630 cr pris, 537 en moyenne), 121 raids repoussés (53 510 cr repris, 442 en moyenne). Pas de nul neuf en série, pas d'allongement. Mesuré seulement
    avec des IA : le goût d'un humain (4 raids par partie contre 1,2 ; 540 cr sur une capitale à 9 cr/s) est à juger au jeu.
  - Constat sur « Nombreux » (second camp), rouvert sans le régler : la cadence neuve ne porte que sur les planètes voisines d'un camp, donc en partie à deux, où un camp du milieu de route
    n'a souvent pas de voisin tenu, une bonne part des raids viennent encore de la loterie des Errants. Je n'ai pas relancé le banc des niveaux ; la différence mesurée plus haut reste à décider.
  - Tests : `RaidsTests` (valeur et enjeu, pillage en crédits sans perte de mines, perturbation et fin, caisse vide ou négative, butin d'un raid battu, aucun butin contre un camp, plafond,
    cadence en Nombreux et rien en Absents ni Rares, un raid à la fois, jamais sur une planète perturbée, didacticiel, sauvegarde et ancienne sauvegarde, événement sur le fil) ;
    `IncidentsTests` et `NomadsManyTests` mis à jour (mines gardées) ; `BuildManyTests` (protocole 33). Suite : 1137 tests verts en Release (`FuzzTests.Battle_saves` compris),
    build sans avertissement, `lang.py --check` à 0. Captures 1920×1080 sous gamescope headless, données détournées : alerte (540 cr et production), journal et note de planète après
    pillage, journal et bilan d'un raid repoussé (+330 cr) ; la ligne d'alerte tient sur une ligne à cette largeur.
  - Reste : fragment antique et technologie en butin ; marque d'un raid sur la carte plus visible que l'anneau existant ; réglage de la cadence (`RaidGap`) et du prix (`RaidMinutes`) à
    l'usage ; l'IA ne choisit pas de défendre un raid plutôt qu'un autre ; pas d'alerte regroupée si plusieurs planètes du joueur sont visées (un seul raid à la fois, donc rare).
- Fantômes : les croiseurs furtifs sur la carte de la galaxie (2026-12-15 ; branche `fantomes`, chantier 5 de la campagne). Demande validée sur maquette jouable : des unités que l'ennemi ne voit pas, qui entrent sur une
  planète ennemie sans bataille, y mènent des missions, et que des tirages de repérage peuvent démasquer ; l'IA en a aussi, avec une autonomie limitée loin de chez elle, et un fantôme repéré peut gagner contre une petite garnison.
  `Protocol.Version` 33 → 34, `Commands.WireVersion` 12 → 13 (`GalaxyCommand.Mission` étiquette 28, `Sweep` 29), `GalaxySnapshot.Version` 11 → 12 ; `GalaxySave.Version` reste 2 (champs à défaut seulement). Fichiers : `Sim/GalaxyGhosts.cs`,
  `Sim/GalaxyAiGhosts.cs`, `Game/scripts/Galaxy/GalaxyHud.Ghosts.cs`, `Sim.Tests/GhostsTests.cs`, `Sim.Tests/GhostsAiTests.cs`.
  - Représentation (la plus simple) : un fantôme n'est pas un état mais une composition. Une flotte de 1 à 4 croiseurs furtifs, sans autre vaisseau ni héros, **est** un fantôme (`Fleet.IsGhost`, calculé, jamais sauvegardé) ; au-delà de 4 (`GhostMax`),
    c'est une armée que l'ennemi voit (sans cette borne, vingt croiseurs invisibles contourneraient les interceptions). On en fait un en envoyant seulement les croiseurs furtifs d'une flotte (l'envoi partiel existait) ; ils se produisent comme avant,
    aucun bâtiment neuf. Le plafond de flotte de l'empire les compte comme les autres vaisseaux (une flotte comme une autre pour `FleetWeight`). À quai chez soi ou chez un allié, un fantôme se bat et fusionne comme n'importe quelle flotte ; il n'est invisible
    que pour l'affichage. Sur toute autre planète (ennemie, neutre, des Errants) et sur les voies, il est « tapi » (`Galaxies.Lurking`) : hors des batailles, des interceptions, des prises de planète (il ne prend rien), des arrêts que causent des flottes ennemies,
    des flottes que `AddShipsAt` rejoint ou que `MergeFleets` fusionne, des cibles de la Lance, et de ce que l'IA estime (`Hidden`, à côté de la nébuleuse).
  - Visibilité : `FleetVisible` répond non à tout camp qui n'est ni le sien ni un allié, sans regarder où il se trouve, tant que le fantôme n'est pas démasqué (`Fleet.Revealed`) ; l'instantané par camp n'écrit donc jamais un fantôme ennemi (test : la réplique de l'ennemi n'a aucune
    flotte, aucun marquage, aucun événement de mission ; la réplique du propriétaire écrit les mêmes octets qu'elle a lus). Un fantôme ne donne aucun regard à son camp (`VisiblePlanets`), sinon « espionner » ne servirait à rien et un partenaire de vision verrait
    la planète où il se cache ; la mission d'espionnage donne la connaissance de la planète pour `IntelTime` (120 s), à son camp et à ceux qui partagent sa vue.
  - Le temps : la galaxie est en secondes, pas en tours. Un « pas » (`GhostBeat`) dure 10 s ; une voie en prend 1 à 3 : le fantôme traverse le territoire ennemi planète après planète, comme toute flotte (il s'arrête à chaque planète ennemie, rien de neuf). Le premier pas
    passé sur une planète est sans risque ; chaque fin de pas suivante est un tirage (le temps de présence se déduit de `Fleet.ArrivedAt`, sans compteur).
  - Risque d'un tirage = détection de la planète × 6 % + pas de présence × 4 % + bonus de la mission, au plus 95 %. Détection (`Detection`) : niveau de la station, plus 1 pour des plateformes, 1 pour un canon ionique, 1 pour un laboratoire. Il n'y a ni avant-poste, ni radar,
    ni recherche de capteurs dans la galaxie : je n'en ai pas inventé. Hors territoire d'un camp en guerre avec lui (neutre, Errants, indépendants, allié, trêve), aucun tirage, aucune mission. Tirages dans un flux à eux (`Galaxy.GhostSeed`, sauvegardé, tiré seulement quand un fantôme
    est en jeu : une partie sans fantôme n'est pas changée d'un bit).
  - Missions (une à la fois, `GalaxyCommand.Mission`, `None` l'annule ; partir la perd) : espionner 1 pas (+2 %), saboter la production 2 pas (+5 %, la planète ne construit plus rien 90 s, `HaltTime`), saboter les boucliers 2 pas (+7 %, les boucliers de ses structures
    démarrent à 40 % pendant 120 s, `WeakenTime` : il prépare une attaque), piller 3 pas (+10 %, `RaidStake` : une minute du revenu de la planète, au plus ce que son propriétaire a ; jamais de pillage massif), embuscade (aussitôt : le fantôme se montre, la garde le combat,
    les boucliers des défenseurs, vaisseaux compris, démarrent à moitié). Les effets sont dans `Galaxy.Sabotages` (`Sabotage` : planète, sorte, camp, fin), sauvegardés ; la production sabotée se dit à la victime (événement `PlanetSabotaged`, sans qui ni d'où), le reste seulement au camp du fantôme.
  - Repéré (par un tirage, par un balayage, ou par sa propre embuscade) : `Fleet.Revealed` (sur la flotte, pas sur la bataille : une sauvegarde puis un chargement ne le libère pas), il redevient une flotte comme les autres, et `DetectConflicts` lance la bataille de campagne ordinaire au
    pas même (`GhostSpotted`). Sans retraite : la commande `Retreat` est refusée (`GalaxyBattle.NoRetreat`, sur le fil dans l'instantané), le résultat décide. La retraite que la bataille impose elle-même après une impasse (`Outcome`, `AutoTimeout`) reste, la plus douce : ce n'est pas un ordre du joueur.
    S'il gagne, la planète tombe comme pour toute flotte qui détruit sa garde (`Settle`, inchangé : à valider) ; ses survivants sont alors une flotte neuve, sans cache.
  - Autonomie : hors des planètes de son camp et de ses alliés (voies entre deux planètes amies comprises), un fantôme use `GhostAutonomy` (60 s, six pas) ; à zéro il rentre seul à la planète amie la plus proche (`GhostRecalled`), mission perdue. Le plus doux et le plus simple : il n'est pas perdu.
    Il reprend toute son autonomie chez lui. L'usure du ravitaillement (`WearUnsupplied`) reste ce qu'elle était.
  - Balayage : `GalaxyCommand.Sweep(planète)` sur une planète à soi pour 200 crédits (`SweepCost`) démasque à coup sûr tout fantôme en guerre avec soi posé là (`GhostSwept`, `GhostSpotted`), et la bataille suit. Une planète sans défense démasque un fantôme qui la prend ensuite comme toute flotte seule.
  - Validation de l'hôte : la flotte est à l'émetteur, un fantôme, posé sur une planète d'un camp en guerre, sans bataille ni démasqué ; l'énumération est connue ; le trésor visé n'est pas vide ; le balayage porte sur une planète à l'émetteur avec les crédits. Lecture : planète bornée à 1 << 16, type de mission connu ; un fichier forgé voit ses
    temps ramenés à des nombres et sa liste de marquages bornée (4 par planète) et limitée aux planètes et camps qui existent ; un fantôme qui n'en est plus un (flotte de la sauvegarde) perd mission et cache. Les rediffusions de câblage 12 se lisent encore.
  - Interface (`Game/scripts/Galaxy/GalaxyHud.Ghosts.cs`, thème `Menu.Screens` / `Look`) : sur la carte, un fantôme à soi (ou d'un allié) est un triangle creux, sans anneau ni cercle autour (`GalaxyScreen.FleetMarker`, `Galaxies.Cloaked`) ; démasqué, il reprend le
    triangle plein. Le panneau d'une planète où le joueur a un fantôme montre ses missions en boutons à deux lignes (nom, durée, risque en % au prochain pas, détection de la planète, temps de présence), la mission en cours avec sa progression et son autonomie, l'embuscade en bouton à
    contour de danger ; hors territoire ennemi, une note dit qu'aucune mission n'est possible et pourquoi. Le panneau d'une planète à soi propose le balayage (200 cr, grisé s'il manque des crédits) et note le sabotage subi (production arrêtée, il reste n s). Alertes de la ligne
    d'alertes : « Intrus repéré » (balayage), « ton détachement est repéré, le combat s'engage sans retraite », mission finie, rappel par manque d'autonomie, planète sabotée. L'invite de bataille ajoute un paragraphe quand le détachement ne peut plus se replier et le bouton Retraite est caché
    ou grisé dans la bataille (`CampaignBattle(..., NoRetreat)`). Aide de la galaxie et fiche du croiseur furtif du codex à jour ; 50 textes ajoutés dans `lang/en.po`. Options de dev : `--ghosts` (une galaxie avec un fantôme près d'une planète ennemie), avec `--panel=ghost|ghostfree|sweep`.
    Captures 1920×1080 sous gamescope headless, données détournées, toutes regardées : carte, panneau en mission, panneau libre (français et anglais), balayage et intrus, invite de bataille sans retraite, alerte.
  - IA (`Sim/GalaxyAiGhosts.cs`, `Sim/GalaxyAi.cs`) : les camps Normal et Difficile en ont, pas le Facile (ses poids n'ont pas de furtif, et `Ghosts` rend la main : le rival du didacticiel est Facile, il reste sans). Fabrication : le croiseur furtif entre dans les poids de choix (`ShipWeights` 4, `ShrewdWeights` 3) avec une cellule d'au plus 2 croiseurs
    (`GhostCell`). Sortie : les furtifs d'une flotte posée chez soi ou chez un allié (détachés si la flotte a d'autres vaisseaux, avant que `Command` ne la prenne) partent vers la planète rivale la plus proche à 3 voies au plus (la cible de l'IA d'abord ; il laisse les planètes de
    détection supérieure à 4), puis, sur place, espionne (s'il lui reste plus de 15 s d'autonomie), sabote la production si la planète construit (plus de 25 s), sinon rentre par `NearestFriendly`. Jamais de pillage, jamais d'embuscade : l'IA ne vole pas le joueur et ne cherche pas le combat avec eux.
    Repos entre deux sorties : `SortieRest` 90 s. Balayage : une planète importante (station de niveau 2, ou valeur 20) qui a un marquage de sabotage de production et dont le camp a au moins 4 fois `SweepCost` en caisse, un balayage toutes les 45 s (`SweepRest`). Les fantômes ne sont ni comptés ni
    envoyés par `Command`, `Defend` ni par l'estimation de menace. Seuls les tirages de repérage sont isolés dans `GhostSeed` (une partie sans fantôme en jeu ne les tire pas) ; les poids de fabrication, eux, changent les achats de tout camp Normal ou Difficile, fantôme construit ou non.
  - Tests : `GhostsTests` (28) (définition, invisibilité par camp en quai, en route, chez soi, démasqué, aucun regard d'un fantôme, espionnage, fuite de l'instantané et octets de la réplique, pas de bataille ni d'interception, rien de pris sur terrain neutre, formule du risque et premier pas sûr,
    repérage et bataille sans retraite, embuscade, boucliers sabotés, production sabotée, pillage, missions et refus, autonomie, planète alliée, balayage, fusion, plafond de flotte, sauvegarde et anciennes sauvegardes, sauvegarde pendant un repérage, sauvegarde forgée, commandes et fil, IA qui ne sent pas un fantôme).
    `GhostsAiTests` (5 : sortie espionnage puis sabotage de production puis retour, jamais de pillage ni d'embuscade ; détachement des furtifs d'une flotte mixte ; le Facile n'en construit ni n'en envoie ; conditions du balayage ; au plus 2 croiseurs furtifs possédés).
    `CampaignBalanceTests` compte les croiseurs furtifs finis, les missions par sorte, les repérages par tirage ou par balayage, les balayages payés et ce qu'ils trouvent, les rappels. `EnduranceTests` : le plancher de la galaxie tirée une fois passe de 15 à 12 minutes (paix de départ plus deux),
    voir ci-dessous. Suite : 1170 tests verts en Release (`FuzzTests.Battle_saves` compris), build sans avertissement, `lang.py --check` à 0 (2534 textes).
  - Mesures (banc campagne, `CAMPAIGN=1 NOMADS=2`, Release, `taskset -c 0-3`, Normal, 84 parties = 14 graines ; puis 120 = 20 graines) :
    * Les phases 1 et 2 seules (sans fantôme chez l'IA) : 80 finies sur 84, durée moyenne 17,9 min, médiane 16, de 5 à 50 min ; 115 sur 120, moyenne 18,6, médiane 17. Elles ne changent donc rien au jeu tant qu'aucun fantôme n'existe (la mesure de la section précédente, 80/84, 18,1, 16, est du même ordre).
    * Avec l'IA (poids de fabrication du croiseur furtif 4 en Normal, 3 en Difficile, cellule de 2) : **81 sur 84, moyenne 18,8, médiane 16, de 5 à 54 min** ; 116 sur 120, moyenne 19,2, médiane 18. Pas de nulle neuve (celles de la référence : Petite à 2 graine 43, Moyenne à 3 graine 64, Grande à 3 graine 71,
      et Grande à 3 graine 15, qui finit désormais) ; la moyenne monte de 0,6 à 0,9 min pour une médiane inchangée à 1 min près. Comparaison partie par partie avec la référence (mêmes tailles, camps et graines, finies des deux côtés) : 14 graines, 80 parties communes, 62 de même durée à la minute, 11 plus longues (+73 min en tout), 7 plus courtes (−22), écart moyen +0,64 min ; 20 graines, 115 communes, 92 identiques, 13 plus longues (+99), 10 plus courtes (−52), +0,41 min. Les parties qui changent vont donc dans les deux sens, un peu plus souvent et plus fort vers le long : une dérive faible (2 à 3 %), pas un allongement net, à valider ; la seule partie dont l'état change (Grande à 3 graine 15) finit à 37 min au lieu de ne pas finir. Un premier banc au poids 1 (17 croiseurs finis, 1 pour 5 campagnes) donnait 81/84, 18,5, 16 : trop peu de
      fantômes pour juger, d'où 4 et 3.
    * Ce que font les fantômes de l'IA (84 parties, poids 4/3) : 35 croiseurs furtifs finis, 50 espionnages et 14 sabotages de production menés à terme, 15 repérages par tirage, 2 rappels d'autonomie, 5 balayages payés qui n'ont rien trouvé (les fantômes de l'IA sont repartis, ou chez un autre) ;
      aucune mission de boucliers, de pillage ni d'embuscade : elles ne sont pas dans les actes de l'IA. Raids : 344 annoncés, 210 pillés, 123 repoussés (référence : 332, 201, 120).
    * Le test de longévité d'une galaxie (Moyenne, 3 camps, graine 3) finit maintenant à 14,7 minutes au lieu d'au moins 15 : son plancher passe à 12 minutes, la paix de départ plus deux, car c'est une galaxie unique et le banc mesure la vraie répartition.
  - Décisions de conception à valider (le plus simple et le plus doux retenu à chaque fois) : (1) un fantôme est 1 à 4 croiseurs furtifs seuls, sans héros, au-delà c'est une armée visible ; (2) invisible aussi chez soi pour l'ennemi, mais il se bat et fusionne comme une flotte
    ordinaire sur un quai ami ; (3) il ne donne aucun regard, l'espionnage donne 120 s de connaissance ; (4) un fantôme qui gagne prend la planète par `Settle` inchangé ; (5) seule la commande Retraite est refusée, la retraite d'impasse ou de délai reste ; (6) à zéro autonomie il rentre seul, la mission perdue, il n'est pas perdu ;
    (7) pas de 10 s, missions de 1, 2, 2 et 3 pas, effets de 90 s (production) et 120 s (boucliers, connaissance), balayage à 200 crédits fixes ; (8) détection tirée de la station, des plateformes, du canon ionique et du laboratoire, faute de capteurs dans la galaxie ; (9) rien à faire, ni tirage, sur une planète neutre,
    des Errants, indépendante, alliée ou en trêve ; (10) l'IA : cellule de 2 croiseurs, poids 4 et 3, sorties à 3 voies au plus, espionnage et sabotage de production seuls, balayage d'une planète importante sabotée, rien chez le Facile ; (11) une flotte de croiseurs furtifs seuls (4 au plus) ne prend plus une planète neutre ;
    (12) le plancher du test de longévité à 12 minutes.
  - Reste : le didacticiel et l'aide du salon ne parlent pas des fantômes (seulement l'aide de la galaxie et le codex) ; une alerte quand l'autonomie d'un fantôme à soi passe sous deux pas (la ligne d'autonomie du panneau se lit, mais seulement planète ouverte) ; l'IA lance seulement espionnage et sabotage de
    production (les boucliers avant une attaque, déjà possibles, ne sont jamais demandés) et ne se défend d'un fantôme que par un balayage après un sabotage de production ; la lecture des fantômes sur le fil entre alliés n'est mesurée qu'en test, pas à la table de plusieurs joueurs.
- Recherches antiques (2026-12-15 ; branche `antiques`, chantier 4 de la campagne). Demande validée : des recherches antiques, armes de destruction et vaisseau antique puissant, qui demandent
  plusieurs choses (sites, fragments, un bâtiment, du temps, des crédits) ; l'IA les poursuit aussi. Maquette jouée par l'utilisateur
  (https://claude.ai/artifact/GXvryg8kw8dvtD1h3PZ9VJ), valeurs à mesurer. `Protocol.Version` 34 → 35, `GalaxySnapshot.Version` 12 → 13, `Commands.WireVersion` 13 → 14 (étiquettes de galaxie 30 à 34, après celles des fantômes) ; `GalaxySave.Version` (2) inchangé.
  - Règle retenue (la plus simple qui tienne ; code dans `Sim/Data/Ancients.cs` pour les valeurs, `Sim/GalaxyAncients.cs` pour la règle, `Sim/GalaxyAiAncients.cs` pour l'IA) :
    1. Sites : une galaxie générée (ni la carte classique ni le didacticiel de campagne, qui n'en ont pas) a au moins 3 ruines, un cinquième de ses planètes sinon (`Ancients.SiteCount`) ; les « Ruines
       anciennes » existantes en sont, les autres sont tirées sur des planètes sans spécialité ni capitale, d'un flux à part (`Galaxies.AddSites`, graine `seed × 6151 + 50021`) : la carte, les autres spécialités et
       le flux `GalaxyRand` ne bougent pas. Chaque site porte un fragment (arme, coque, noyau, tour à tour) et une garde en points de flotte (8, 14 ou 20 selon le fragment, plus 0, 4 ou 10).
    2. Sonde : `Galaxies.Probe`, 150 crédits, 1 tour, de loin ; elle donne la garde et le fragment, à son camp seul. Sans elle, le site est « inconnu ».
    3. Fouille (« expédition » de la maquette, faite avec une vraie flotte plutôt qu'un tableau S/M/L) : une flotte posée sur la planète fouille 3 tours (`Fleet.Dig`, modèle de `Fleet.Training` : elle ne
       part pas, n'est plus « inactive », une bataille sur la planète ou un autre camp qui prend le site l'interrompt sans perte). À la fin, si sa puissance (`DigPower` : points de flotte comme le plafond les compte,
       moins l'usure) atteint la garde (moins 20 % avec la Résonance), elle emporte 1 fragment (2 si elle pèse le double de la garde) et le site est pris (`DugBy`) ; sinon elle est anéantie, héros compris. Une garde
       connue et trop forte refuse la fouille d'avance : on n'envoie à la mort que dans le noir. Les sentinelles ne se battent pas : la garde se compare aux points, sans combat à part.
    4. Institut : bâtiment du sol (`GalaxyBuildKind.Institute`, `Planet.Institute`), 5 000 crédits, 90 s, station niveau 2, un par camp, caché sans ruines. Une étude à la fois (`AncientStudy`), qui avance tant que
       l'institut tient ; fragments et crédits payés au départ. Sept études en trois branches : Résonance (1 arme, 1 000 cr, 3 tours), Lance du Premier Âge (2 armes + 1 noyau, 3 000, 5 ; demande la Résonance),
       Cataclysme (3 armes + 2 noyaux, 8 000, 7 ; demande la Lance) ; Plans de la Sentinelle (2 coques, 2 000, 4), Sentinelle ancienne (2 coques + 1 noyau, 5 000, 6 ; demande les Plans) ; Alliages anciens (1 coque,
       1 200, 3 : blindage +15 %, `FactionState.HullBonus`), Noyau stable (1 noyau, 1 800, 4 ; demande les Alliages : un niveau de boucliers gratuit).
    5. Armes : tirées depuis une planète à institut, sur une planète d'un camp non allié (ou des Errants) à 3 voies au plus, hors trêve, hors bataille ; rechargent 6 tours chacune (`LanceCharge`,
       `CataclysmCharge`). La Lance : plateformes, canon ionique et dock détruits, moitié des flottes (le même `HalveFleets` que la Lance stellaire, qui est un autre bâtiment). Le Cataclysme : toutes les flottes
       non alliées de la planète, station −1. L'une et l'autre épargnent un fantôme à l'affût (`Lurking`, chantier des fantômes) : invisible et hors du chemin de tous, il n'est ni touché ni compté.
    6. Prix diplomatique : chaque tir ajoute à la méfiance du tireur (`AncientState.Mistrust`, publique, 15 la Lance, 40 le Cataclysme, borne 100, −1 par tour) et fait baisser de moitié de ce chiffre la confiance
       de chaque IA non alliée (`TrustCause.Ancient`). À 60, plus aucune IA n'accorde de trêve ni de paix (`DealWhy.Dreaded`, dans `TruceWhy` et `PeaceWhy` ; une alliance reste possible).
    7. Sentinelle ancienne : `ShipClass.Sentinel` (en fin d'énumération), coque 9 000, bouclier 6 000, trois rayons anciens, quatre lasers, deux flaks, dôme de bouclier, 24 000 cr, 150 s, station 3, unique par camp
       (`Limit 1`), 20 points de plafond (`Reserves.Points`, comme un Colosse : elle ne contourne pas le plafond), jamais en bataille libre ni engagée (`ShipDef.Antique`), débloquée par l'étude seulement.
       Sprite à elle dans `ShipForge.Sentinel` : monolithe de dalles de pierre sombre, lame de proue, deux pylônes de flanc qui portent les canons, un cœur rouge dans un anneau de plaques, runes lumineuses ;
       la race ne lui donne que ses couleurs, ses moteurs et ses sockets (pas un assemblage de coques existantes).
  - Décisions à valider (les défauts retenus, les questions n'ayant pas eu de réponse) : (1) fouille par flotte réelle (3 tours, gratuite), pas par expédition payée S/M/L ; (2) sonde abstraite à 150 cr, 1 tour ;
    (3) le tour de la maquette vaut 20 s de temps de galaxie (`Ancients.Turn`) : une fouille dure une minute, une arme recharge deux minutes ; (4) la récompense des anciennes ruines (1 500 crédits et un niveau
    de recherche, `ExploreRuins`) est remplacée par les fragments : `RuinsExplored` n'est plus levé (l'enregistrement reste, pour le numérotage des événements) ; (5) les ruines s'étendent (un cinquième des planètes) :
    les tirages des galaxies générées changent (deux tests ont changé de graine, `Relations` — de nouveau après la fusion avec les fantômes, graine 1 — et `Accords`) ; (6) les études ne sont pas des `TechId` : état à part sur la faction ; (7) l'institut se bâtit
    seulement si la galaxie a des ruines ; (8) une étude ne s'annule pas ; (9) les armes ne visent ni les indépendants ni leurs camps neutres (seulement les camps et les Errants) ; (10) l'IA n'étudie jamais
    le Cataclysme (40 de méfiance par tir fermerait toute trêve en peu de coups) et ne tire pas si sa méfiance a atteint 45 ; (11) les armes n'ont pas de partie de combat : un tir est un effet de campagne ; (12) un détachement furtif (fantôme) ne fouille pas : il fouillerait sans bataille ni arrêt possible sur une planète ennemie.
  - Réseau et sauvegarde : cinq commandes galactiques (`ProbeRuins` 30, `DigRuins` 31, `StopDigging` 32, `StudyAncient` 33, `FireAncient` 34), validées chez l'hôte (planète, flotte et camp du joueur, `Defined`
    pour les études) ; instantané 13 : site d'une ruine (ce qu'elle tient et sa garde seulement pour qui l'a sondée, le preneur pour tous), institut d'une planète vue, flotte en fouille (son camp), état antique du
    joueur, méfiance de chaque camp (publique) ; six événements (`RuinsProbed`, `RuinsDug`, `DigLost`, `DigBeaten`, `StudyDone`, `AncientFired`) dits à qui ils concernent (`Tells`) ; lectures bornées. La sauvegarde de
    campagne reçoit les champs avec leur valeur par défaut : une ancienne sauvegarde se lit (test), et `GalaxySave.Sane` ramène les valeurs forgées. Les serveurs `--server` sont à réinstaller.
  - Interface : un éclat de pierre à côté de chaque ruine sur la carte (la couleur du fragment une fois sondée, creux une fois fouillée ; pas d'anneau autour des unités) ; panneau de planète : sonder, fouiller avec
    la flotte posée (puissance contre garde, avertissement si la garde est inconnue), progression, arrêt ; bouton « Antiques » en haut : fragments, méfiance, institut, les trois branches avec prix (le manque en
    rouge), armes avec recharge et visée, ruines connues ; un tir se confirme avec la méfiance avant et après ; la diplomatie dit la méfiance de chaque camp. Journal et alertes pour sondes, fouilles, études, tirs ;
    aide en jeu, codex (la Sentinelle), textes anglais. Options de vérification `--panel=site|probed|dig|institute|aim` (README).
  - IA (`GalaxyAiAncients.cs`, jamais l'IA facile) : elle sonde la ruine la plus proche de ses planètes (2 voies, une sonde à la fois, trésor d'au moins trois sondes) ; une flotte posée sur une ruine connue de sa planète, qui
    pèse la garde plus un cinquième et sans menace près, la fouille ; une flotte sans cible va fouiller une ruine connue de ses planètes à 2 voies ; la fouille s'arrête, flotte entière, si l'ennemi s'approche. Elle bâtit
    l'institut quand elle a pris 2 fragments et que sa caisse vaut une fois et demie le prix plus une réserve de 600 ; elle étudie dans l'ordre de sa personnalité (agressive : Résonance, Lance, Alliages, Sentinelle ; défensive
    et technologique : Alliages, Noyau, Résonance, Sentinelle ; économe : Résonance, Alliages, Noyau, Sentinelle ; équilibrée : Résonance, Alliages, Sentinelle, Lance), au même surplus ; elle bâtit la Sentinelle quand elle
    la peut payer ; elle tire la Lance sur un camp qu'elle combat, à portée, quand une de ses flottes est à deux voies pour suivre, une fois par charge, tant que sa méfiance est sous 45.
  - Mesures (`CAMPAIGN=1 NOMADS=2`, Release, `taskset -c 0-3`, campagnes IA contre IA en Nombreux, Normal ; le banc compte maintenant sondes, fouilles, flottes perdues, études, instituts, tirs, Sentinelles, et si le
    premier tireur a gagné). Point de comparaison de l'entrée précédente (84 campagnes, avant les antiques) : 80 sur 84 finies, moyenne 18,1 min, médiane 16, de 5 à 50. Le monde neuf, IA sans antiques : 81 sur 84, 18,3 min,
    médiane 16, de 5 à 58 ; sur 168 campagnes (`SEEDS=28`) : 162 sur 168, 19,0 min, médiane 17. L'IA jouant les antiques : première version (achats au prix plus une réserve, sonde à 3 voies) 81 sur 84, 20,3 min (736 sondes, 166
    fouilles, 53 études, 26 campagnes avec un institut) : trop ; version retenue (achats à une fois et demie le prix, sonde à 2 voies) 82 sur 84, 19,1 min, médiane 17 ; sur 168 : 164 sur 168, 20,0 min, médiane 17, de 5 à 57
    (1 351 sondes, 334 fouilles, 74 études, 46 campagnes avec un institut). Pas de nul neuf (quatre non finies, les cartes à impasse déjà connues), un allongement d'environ une minute (5 %) dû à ce que l'IA y dépense, de l'ordre
    du bruit du banc (±0,7 min sur 168 campagnes). Aucune flotte perdue à la fouille (l'IA ne fouille que ce qu'elle a sondé, avec un cinquième de marge). Les tirs de l'IA sont rares : 5 tirs dans une campagne sur 84 avec la première
    version, aucun avec la retenue sur 168 ; leur effet sur la fin d'une partie n'est donc pas mesurable (le premier tireur a gagné dans l'unique campagne où l'on tira) et la Lance de l'IA reste à voir au jeu ; aucune
    Sentinelle construite (24 000 cr : la caisse d'une IA ne les atteint pas). L'IA ne gagne pas d'avance par ses armes. À re-juger au jeu avec un humain (le goût d'un joueur qui tire à chaque charge n'est pas mesuré).
  - Tests : `AncientsTests` (29 : génération et flux à part, sonde, fouille réussie, double, anéantie, refusée si la garde connue est trop forte, course entre deux camps, bataille, flotte inactive ou fusionnée, institut,
    études et pause sans institut, alliages et noyau stable, effets de la Lance et du Cataclysme, conditions de tir, méfiance et confiance, refus de trêve et de paix à 60, Sentinelle unique, antique et à 20 points, commandes
    avec forgeries, câblage, instantané par spectateur, événements, lectures tronquées, sauvegarde, ancienne sauvegarde), `AncientsAiTests` (11 : sonde, institut, études par personnalité et jamais le Cataclysme, réserve,
    Sentinelle, fouille sur place et en route, ruine inconnue, IA facile, fouille interrompue, Lance : conditions) ; `SpecialsTests`, `AccordsTests`, `RelationsTests`, `BuildManyTests`, `CommandsTests`, `FixtureTests` ajustés.
    Suite : tous les tests verts en Release, build sans avertissement, `lang.py --check` à 0. Captures 1920×1080 sous gamescope headless, données détournées : panneau d'une ruine avant sonde, sondée, fouille en cours (avec
    arrêt), écran « Antiques » (fragments, méfiance, institut, étude en cours, armes avec recharge), visée de la Lance (planètes à portée en rouge), codex de la Sentinelle, les quatre sprites de la Sentinelle.
  - Reste : l'IA ne fouille que les ruines de ses propres planètes (elle ne va pas les prendre exprès, mais la `Worth` d'une ruine vaut déjà 15 dans son choix d'attaque) ; pas de marque sur la carte du rayon d'un institut ni de
    jauge de méfiance sur la carte (écran « Antiques » et Diplomatie seulement) ; pas de faisceau propre aux armes antiques (le tir réutilise celui de la Lance stellaire) ; le Cataclysme n'est jamais tiré par l'IA ; une étude ne se
    renonce pas ; ruines inconnues d'un joueur : son brouillard ne les cache pas (le site se voit, seul son contenu se sonde) ; le tutoriel de campagne n'en parle pas (il n'a aucune ruine, comme demandé).
- Diplomatie, un vrai système (2026-12-15 ; branche `diplomatie`, chantier 3 de la campagne). Demande validée : améliorer la diplomatie, quatre pistes (mémoire des actes, demandes et menaces avec
  conséquences, objectifs communs entre alliés, contacts spontanés des IA) ; le dialogue existant (humeur en mots, cinq intentions, indices, contre-offres, fil sauvegardé) reste, on l'étend. Maquette :
  https://claude.ai/artifact/G6ipRxzGUoEzRCTbcd4KTS. `Protocol.Version` 35 → 36, `GalaxySnapshot.Version` 13 → 14, `Commands.WireVersion` 14 → 15 (étiquettes de galaxie 35 à 39, après celles des antiques ; les rediffusions
  de la version 14 se relisent) ; `GalaxySave.Version` (2) inchangé. Rien de ce qui suit n'agit entre deux IA : une campagne sans humain est ce qu'elle était, au chiffre près (mesure plus bas).
  - Règle retenue (code dans `Sim/GalaxyActs.cs`, `Sim/GalaxyContacts.cs`, `Sim/GalaxyGoals.cs` ; la confiance reste la seule source, les actes l'expliquent) :
    1. Mémoire des actes : chaque IA garde, de chaque joueur, une liste d'actes (genre, poids, durée) : un acte est écrit au seul point de passage de la confiance (`Galaxies.Trusts`, pas le gain lent de la paix, du
       commerce ou de l'alliance), avec le poids réellement appliqué ; deux actes du même genre fusionnent (ce qui pèse encore plus le nouveau, gardé à neuf) ; au plus 10 lignes (la plus légère part) ; sous un demi-point, rien.
       Durée : le temps que la confiance mettrait à revenir à zéro (`TrustFade`), au moins 30 min pour une trahison, un objectif atteint ou manqué (rompre trêve, alliance, vision, guerre commune, dénoncer la paix, cesser le
       tribut), 10 min pour le reste, 12 tours pour une faveur due. Un acte pèse `poids × reste / durée`. L'humeur cite l'acte le plus lourd du sens de l'humeur (`GalaxyAi.Heaviest`, rien pour une humeur « réservée ») ;
       la parole de tous, c'est la `Reputation` existante (−100 à 100), affichée « Ta parole ».
    2. Soutien et service : « Demander un soutien » à un camp de la paix ou allié que la confiance (regard ≥ 25), la caisse (≥ 600), l'absence de rancune, de faveur déjà due et de soutien récent (30 tours) laissent
       répondre : il verse 300 crédits, sa confiance baisse de 8 (acte « faveur due », 12 tours) tant que le joueur n'a pas « rendu un service » (300 crédits : −8 annulé, +4 de plus, parole +2) ; la faveur oubliée,
       la dette s'efface et la confiance revient d'elle-même. Menace : un ultimatum du joueur qu'une IA défie reste ouvert 90 s (`Threat`) ; « Tenir ma menace » déclare la guerre (parole +3) ; la laisser tomber coûte 15 de parole,
       5 de confiance (acte « menace sans suite ») ; si la guerre est venue autrement, elle s'efface sans frais. Un ultimatum d'une IA au joueur : « Contre-offrir » verse la moitié (crédits, ou valeur de la planète),
       prise si la confiance est ≥ 0, sinon c'est la guerre annoncée (`CounterUltimatum`).
    3. Objectif commun : entre un joueur et une IA alliés, prendre une planète d'un ennemi commun (en guerre avec les deux) voisine d'une planète de l'un ou de l'autre, en 45 tours (15 min) ; la force qu'elle demande :
       1,5 fois sa garde, 400 au moins ; la part de chacun, la plus grande force qu'il a eue à elle ou en route (flottes réelles). Prise par l'un des deux (ou leurs alliés) : confiance +15 (acte long), parole +5 ;
       manquée avec moins du quart de la force chez le joueur (la moitié de sa moitié) : −15 de confiance, −8 de parole ; sans objet si la planète n'est plus à l'ennemi commun. L'IA y vient par ce qu'elle fait déjà :
       son offensive (`GalaxyAi.Offensive`) prend la planète visée avant son choix quand l'une de ses bases la touche.
    4. Contacts : une IA écrit seule au joueur (aucune IA entre elles, jamais au didacticiel, jamais pendant la paix de départ, au plus trois messages en attente) : ses offres existantes (proposition, ultimatum, appel à
       l'aide, tribut), qui durent maintenant 2 min, et deux messages sans contrepartie (`DealKind.Notice`) : des félicitations (une IA tiède en guerre contre le camp dont le joueur vient de prendre une planète ; un mot
       de remerciement : +3 de confiance) et une alerte (une IA en paix avec le joueur qui domine la galaxie ; la rassurer coûte 200 crédits, +6 ; l'ignorer, −4) ; dix minutes au moins entre deux messages d'un camp.
       Sans réponse, un message est refusé, avec la suite que dit la carte (ultimatum : la guerre ; aide : −8 ; alerte : −4).
  - Décisions à valider (les défauts retenus, les questions n'ayant pas eu de réponse ; le plus simple et le plus doux à chaque fois) : (1) le soutien est un renfort de crédits, pas une flotte envoyée : une flotte réelle
    se heurte à `SendFleet` (qui refuse la planète d'un camp en paix) et déplacerait les ordres de l'IA ; (2) « rendre un service » = payer 300 crédits ; (3) le « tour » du maquettiste = 20 s (`Ancients.Turn`) ;
    (4) menace de 90 s, perte de 15 de parole quand elle tombe, +3 quand on la tient, un ultimatum du joueur à une IA qui le défie ne déclare plus la guerre sur-le-champ (test changé par conception) ; entre deux IA il
    la déclare toujours ; (5) objectif = prendre une planète seulement (défendre ou détruire une flotte : ajoutés ensuite, voir l'entrée « Objectifs communs : défendre et détruire une flotte ») ; (6) contre-offre = la moitié, prise à confiance ≥ 0 ; (7) un message d'IA n'ouvre plus une fenêtre :
    une carte à côté du panneau de planète, un message à la fois, et « Diplomatie (N) » en accent dans la barre du haut ; seul l'ultimatum garde sa fenêtre (et les offres d'un autre joueur, en réseau) ; (8) « Ta réputation »
    devient « Ta parole » dans l'en-tête de l'écran ; (9) une alerte à laquelle le joueur répond sans les 200 crédits reste ouverte au lieu d'être perdue.
  - Réseau et sauvegarde : cinq commandes (`AskSupport` 35, `ReturnService` 36, `HoldThreat` 37, `SetGoal` 38, `CounterOffer` 39), validées par l'hôte (camps connus, joueur et IA, règle de la simulation) ; l'instantané porte les
    actes, la dette et la raison du soutien (dans l'aperçu `DealPreview`) de l'IA vis-à-vis du spectateur, ses menaces et ses objectifs, la note d'un message, l'événement `DiploNews` (dit à qui il concerne) ; lectures bornées
    (genre connu, poids, durées, nombres). La sauvegarde reçoit les listes avec leur valeur par défaut : une ancienne sauvegarde se lit (test), et `GalaxySave.Sane` ramène les valeurs forgées (listes bornées, actes sains).
    Les serveurs `--server` sont à réinstaller.
  - Interface (`Game/scripts/Galaxy/GalaxyHud.Contacts.cs`, `GalaxyHud.DiplomacyScreen.cs`, `GalaxyHud.Diplomacy.cs`) : l'écran Diplomatie garde sa mise en page ; en plus, « Demander un soutien » (puis « Rendre un service ») et
    « Fixer un objectif » (planètes à prendre listées, puis une carte avec la barre de force engagée, la part de chacun et le seuil du reproche) avec leur indice, la carte « Ta menace » (délai, « Tenir ma menace ») dans le
    fil, « Contre-offrir » sur l'ultimatum d'une IA (fil et fenêtre), la section « Mémoire des actes de X » (poids, temps restant, mots de l'IA), la raison de l'humeur citant l'acte le plus lourd. Les nouvelles (`DiploNews`) vont
    au fil, et au message et au journal quand elles viennent seules (objectif atteint, manqué, annulé, menace tombée). Une planète visée par un objectif le dit dans son panneau. Aide en jeu, README, textes anglais (101), options de vérification `--deals=memory|goals|threat|mail|ultimatum` (README). Captures 1920×1080 sous gamescope headless, données détournées, lues : mémoire et objectif à moitié fait, objectifs à choisir, menace ouverte,
    deux messages (la carte, « Diplomatie (2) »), ultimatum et sa contre-offre, la mémoire en anglais ; défauts corrigés : bouton trop long et indice sur quatre lignes, carte haute de tout l'écran au premier tracé.
  - IA : aucune règle changée entre IA. Vers un humain : les félicitations et l'alerte sont à elle (jamais l'IA facile) ; l'offensive tire vers l'objectif. Les propositions, l'appel à l'aide et le tribut sont ceux d'avant,
    seulement bornés par la file (au plus trois en attente) et la paix de départ.
  - Mesures : (a) banc `CAMPAIGN=1 NOMADS=2 SEEDS=14`, Release, `taskset -c 0-3`, 84 campagnes IA contre IA : le code de la branche et son point de départ (35ba2ed, fantômes et antiques fusionnés) donnent les 84 lignes
    identiques (vainqueur, minutes, trêves, événements, points, vaisseaux, plus grosse flotte, petits appareils), 82 finies sur 84, moyenne 19,4 min, médiane 17, de 5 à 46 : aucun nul neuf, aucun allongement (le
    19,1 de l'entrée des antiques datait d'avant la fusion avec les fantômes). (b) ce que les IA écrivent à un joueur qui ne répond jamais (3 galaxies de 20 min, Small à 3 camps, Normal) : pendant la paix de départ,
    rien ; en guerre, 4 propositions de trêve et 1 d'alliance ; en paix, 21 de commerce et 3 demandes d'aide (l'ancienne cadence d'une offre toutes les 5 min par IA, qui n'ouvre plus de fenêtre) ; en paix avec un joueur
    qui domine (80 croiseurs), 18 de commerce, 1 d'aide et 9 alertes (une toutes les 10 min par IA au plus). Jamais plus de trois en attente.
  - Tests : `ContactsTests` (29 : actes (trahison la plus longue, fusion et borne, rien entre IA, gain lent sans acte, humeur citant l'acte), soutien (accord, refus par cause, faveur oubliée), menace (tenue, tombée,
    guerre venue autrement, ultimatum d'IA), contre-offre, file et paix de départ, félicitations, alerte, objectifs (conditions, atteint par l'un ou l'autre, manqué au seuil exact, sans objet, parts mesurées, offensive
    tirée), réplique, sauvegarde et ancienne sauvegarde, sauvegarde et instantané forgés, commandes de l'hôte, cadence des messages) ; `AccordsTests` (deux ultimatums : la menace reste ouverte, puis la guerre),
    `DiplomacyTests` (offre de 2 min), `BuildManyTests`, `AncientsTests`, `CommandsTests` (versions, commandes) ajustés ; `Replays` relit la version 14. Aucun test de graine changé.
  - Reste : un soutien en flotte réelle ; une alerte qui espace davantage ses rappels quand le joueur la laisse tomber ; l'écran n'a pas de vue des messages passés
    (le fil les garde) ; (l'IA propose maintenant elle-même des objectifs : voir l'entrée suivante) ; la diplomatie entre deux joueurs est celle d'avant ; le didacticiel n'est pas touché ; pas d'entrée de codex (il n'en a
    pas pour la diplomatie) ; contacts et objectifs mesurés avec une IA seule et un joueur passif, pas avec un joueur qui joue (à juger au jeu).
- Objectifs communs : défendre et détruire une flotte (2026-12-15 ; branche `objectifs`, suite de « Diplomatie, un vrai système »). Demande : ajouter, aux objectifs entre alliés, « défendre une planète » et
  « détruire une flotte », mêmes gains et pertes que « prendre une planète » (+15 de confiance et +5 de parole atteint ; −15 et −8 manqué, avec reproche si la part du joueur est sous le quart de la force demandée),
  le choix du type dans la fenêtre d'alliance, la progression lisible comme celle d'une prise, des cartes de contact cohérentes, une IA qui propose et accepte ces objectifs par une règle simple. `Protocol.Version` 36 → 37,
  `GalaxySnapshot.Version` 14 → 15, `Commands.WireVersion` 15 → 16 (`SetGoal` prendre garde l'étiquette 38 et ses octets ; l'étiquette 40 porte le type et le camp visé ; les rediffusions de la version 15 se relisent) ;
  `GalaxySave.Version` (2) inchangé : une ancienne sauvegarde se relit, ses objectifs sont des « prendre » (valeurs par défaut).
  - Règle retenue (code dans `Sim/GalaxyGoals.cs`, `Sim/GalaxyContacts.cs`, un crochet dans `Galaxy.ConcludeBattle`) : le type s'ajoute à l'objectif (`AimKind` : prendre, défendre, détruire), le délai (45 tours, 15 min),
    la ligne du reproche (`Line` = le quart de la force demandée) et les gains sont ceux de la prise.
    1. Défendre : une planète de l'un des deux alliés qu'une flotte vue d'un ennemi commun (en guerre avec les deux) menace, posée sur elle ou sur une voisine (ou en route), pour 300 au moins. Force demandée : 1,5 fois
       cette menace, 400 au moins. Atteint si, à la fin des 15 min, la planète est toujours à l'un des deux, que la barre est pleine (la plus grande force gardée par chacun sur elle, à la manière de la prise) et que la part
       du joueur atteint la ligne ; une planète qui tombe manque l'objectif sur-le-champ ; une bataille en cours à l'échéance est attendue. Manqué avec une part du joueur sous la ligne : le reproche.
    2. Détruire une flotte : la flotte posée d'un ennemi commun, vue, d'au moins 300, à deux voies au plus d'une planète de l'un des deux et pas plus forte que leurs forces ensemble (`Muster`). La valeur demandée est celle de
       cette flotte (arrondie au-dessus) ; elle se compte en valeur détruite de ses vaisseaux, bataille après bataille (`CreditGoals`, appelé quand une bataille se conclut), par l'un des deux alliés (ou leurs alliés
       pour le total) ; seules les pertes causées par le joueur et par l'IA comptent dans leur part. Sans objet si l'ennemi est éliminé ou n'est plus en guerre avec les deux. Manqué à l'échéance si la valeur n'est pas atteinte.
    3. L'IA répond avec ce qu'elle fait déjà : elle « accepte » tout objectif que `CanSetGoal` laisse fixer. Pour une planète à défendre, `Defend` la compte parmi les siennes (`pinned`) et garde ses flottes dessus ;
       pour une flotte à détruire, son offensive vise d'abord la planète où elle est. Rien de tout cela sans objectif en cours (le banc est inchangé, mesure plus bas).
    4. L'IA propose (`GalaxyAi.Rally`, une note `DealKind.Notice`, `NoticeKind.Defense` ou `Hunt`, comme les félicitations et l'alerte : même `NoticeGap` de dix minutes, file de trois au plus, jamais au didacticiel,
       jamais par l'IA facile, seulement à un joueur allié sans objectif en cours) : « défendre » seulement si l'une de ses planètes est menacée par un ennemi commun (menace d'au moins 300 et au moins la moitié de la valeur
       de sa défense) ; sinon « détruire » seulement si une flotte d'ennemi commun est connue et vaut au plus 0,8 fois ses propres flottes. L'accepter fixe l'objectif ; sans réponse ou refusée, rien ne change.
  - Décisions à valider (défauts retenus, les plus simples) : (1) « détruire » se compte en valeur détruite, pas par l'identité d'une flotte : les numéros de flotte ne tiennent pas (fusion à quai, scission d'un envoi,
    survivants rebaptisés par un règlement de bataille) ; le numéro n'est suivi qu'au mieux pour montrer où la flotte se trouve ; (2) la valeur demandée est la flotte vue à la désignation, pas ce qui la rejoindra ensuite ;
    (3) les coups de la Lance et des armes antiques ne comptent pas dans la valeur détruite ; (4) défendre manque dès que la planète tombe, et exige la barre pleine et la part du joueur à l'échéance (pas seulement tenir) ;
    (5) les alliés ne combattent pas côte à côte dans une bataille de galaxie (règle d'avant : l'allié ne défend que la planète non fortifiée dont le propriétaire n'a aucune flotte) : « défendre » demande donc que
    l'un ou l'autre ait ses vaisseaux sur la planète ; (6) l'IA qui propose « défendre » veut une menace d'au moins la moitié de sa défense, « détruire » une flotte d'au plus 80 % de la sienne ; (7) les nouvelles gardent
    leurs genres et portent un type (`Aim`) plutôt que de nouveaux genres ; (8) l'IA accepte tout objectif légal, sans autre jugement.
  - Interface (`GalaxyHud.Contacts.cs`, `GalaxyHud.Diplomacy.cs`) : sous « Fixer un objectif », trois boutons de type avec le nombre de cibles (« Prendre une planète (1) », « Défendre une planète (1) », « Détruire une flotte (1) »,
    grisé à zéro), les cibles du type (six au plus, avec leur indice : à qui, menacée par qui, force demandée), puis la carte de l'objectif (barre, part de chacun, seuil du reproche, termes) ; la proposition d'IA est
    une carte de message « Accepter / Refuser » ; la planète visée le dit dans son panneau ; l'aide en jeu et le README sont à jour ; 46 textes anglais (`lang.py --check` : 0). Options de vérification
    `--deals=choose|defend|hunt|proposal`. Captures 1920×1080 sous gamescope headless, données détournées, lues : le choix du type avec le nombre de cibles (prendre, défendre), la carte « défendre » et la carte « détruire »
    à moitié faites avec le fil, la carte de proposition « détruire la flotte de Nairan ». Non vu à l'écran : la carte de proposition « défendre » (même code que « détruire », testée), la version anglaise des nouvelles cartes.
  - Mesures : (a) banc `CAMPAIGN=1 NOMADS=2 SEEDS=14`, Release, `taskset -c 0-3`, 84 campagnes IA contre IA : les 84 lignes identiques à celles de 35ba2ed et de l'entrée précédente, 82 finies sur 84, moyenne 19,4 min,
    médiane 17, de 5 à 46 (aucun objectif n'agit entre IA). (b) joueur passif et allié (galaxies de 30 min, Small à 3 camps) : graine 5, un « défendre » ; graine 8, un « défendre » et un « détruire » ; jamais plus de trois messages
    en attente, jamais deux propositions à moins de `NoticeGap`. (c) suite complète en Release : 1268 réussies (1239 avant, 29 neuves), construction sans avertissement.
  - Tests : `GoalsTests` (29 : défendre (règles, menace, atteint, manqué avec et sans reproche, planète perdue, bataille automatique à l'échéance), détruire (règles, progression par de vraies batailles, manqué, sans objet,
    suivi de la flotte fusionnée, déplacée, détruite, hors de vue), propositions de l'IA (défendre, détruire, refus et oubli, rien sans allié, au didacticiel, avec un objectif en cours, en niveau facile, une aide ouverte),
    conduite de l'IA (offensive vers la planète de la flotte, flottes de garde, envoi vers une planète alliée), joueur passif, commandes (étiquettes 38 et 40, validation de l'hôte), réplique, sauvegarde et ancienne
    sauvegarde, objectifs et instantané forgés refusés) ; `AncientsTests`, `BuildManyTests` : versions.
  - Reste : la Lance et les armes antiques ne comptent pas dans « détruire » ; les alliés ne combattent pas ensemble dans une bataille de galaxie (donc « défendre » se fait avec des vaisseaux sur la planète, d'un camp
    ou de l'autre) ; une flotte hors de vue ne peut pas être désignée ; l'IA ne juge pas un objectif (elle accepte tout ce qui est légal) ; le didacticiel n'est pas touché (aucun objectif) ; pas mesuré avec un joueur qui joue.
- Capture d'une flotte isolée par un raid (2026-12-15 ; branche `raids-capture`, suite de « Raids avec un enjeu »). Demande : qu'une flotte isolée du défenseur puisse être capturée par un raid en
  « Nombreux », sans héros ni grande coque, sans fausser le plafond de flotte, que le joueur puisse la reprendre en battant la bande, lisible à l'écran (alerte, marque sur la flotte captive, journal), que l'IA en
  tienne compte au moins un peu. Revient sur la décision (2) de « Raids avec un enjeu » (« pas de capture de flotte »). `Protocol.Version` 37 → 38, `GalaxySnapshot.Version` 15 → 16, `Commands.WireVersion` 16 → 17
  (aucune commande neuve ; une flotte captive refuse `SendFleet`, `Train` et `DigRuins`, ce qu'un hôte plus ancien ne ferait pas ; les rediffusions de la version 16 se relisent) ; `GalaxySave.Version` (2) inchangé : le champ
  `heldUntil` a une valeur par défaut, une ancienne sauvegarde le lit nul. Les serveurs `--server` sont à réinstaller.
  - Avant : un raid arrivé sur une planète se battait contre ce qui y était par la bataille de campagne ordinaire (`Clash`, `StartBattle`) ; une bataille ne donne la victoire à l'attaquant que s'il ne reste aucun vaisseau
    au défenseur, donc rien ne pouvait être « pris » après coup : la capture remplace la bataille. Une flotte isolée écrasée par la bande mourait, en lui coûtant quelques vaisseaux (primes comprises).
  - Règle retenue (la plus simple qui tient ; code dans `Sim/GalaxyCapture.cs`, en tête du fichier) :
    1. Quand : en Nombreux seulement, une bande des Errants (de camp ou de la loterie) vient d'arriver sur une planète d'une faction que ni station, plateforme, canon ionique ni bassin ne garde, où ne se trouvent
       que des flottes de son propriétaire (aucune flotte d'un tiers, aucun héros, aucun fantôme, aucune coque de taille « Large » : croiseur de bataille, rempart, porte-vaisseaux, dreadnought, titan, léviathan, colosse), et la bande
       vaut au moins `CaptureOdds` = 2 fois leur force (valeur × état, `FleetStrength`). Sinon, bataille comme avant. Le didacticiel n'a ni nomades ni événements : il n'est jamais touché.
    2. Capture : pas de bataille ; chaque flotte devient « retenue » (`Fleet.HeldUntil`, sauvegardé) : elle reste la flotte de son camp (grades, état, plafond de flotte intacts, `FleetWeight` inchangé : ni les Errants ni
       personne n'y gagnent des vaisseaux, donc aucune boule de neige), mais elle ne se bat pas, ne fusionne pas, n'obéit à aucun ordre (`SendFleet`, `Train`, `DigRuins` refusés), ne se répare pas, ne défend pas, ne compte
       pas dans la menace, la force rassemblée ni les objectifs communs (`FleetsAt`, `Lurking`, `Muster`, `Engaged` l'écartent). Un événement `FleetHeld` (Captured) le dit. La bande reste sur la planète `CaptiveHold` = 120 s
       depuis son arrivée et ne pille pas pendant ce temps.
    3. Une bande ne prend que ce qu'elle trouve à son arrivée : ce qui vient après (une relève, un point de ralliement) se bat contre elle par la bataille ordinaire, et la battre libère les retenues. Les vaisseaux qu'un chantier
       de la planète livre pendant la rétention rejoignent la flotte retenue (`HeldWith`, dans `AddShipsAt`) ; un héros ou une grande coque sort à part et se bat.
    4. Reprise : si la bande est battue sur la planète (ou se replie), les flottes sont libres le pas suivant, telles qu'elles étaient (`FreeCaptives`, événement Freed), le butin de raid repoussé est versé comme d'habitude.
       Les retenues ne combattent pas : il faut y envoyer une autre flotte. Sinon, le délai écoulé, la bande pille comme avant (crédits, planète « perturbée ») puis part avec elles pour de bon (`CarryOff`, événement CarriedOff) ;
       leur poids de flotte tombe alors.
    5. Un raid de camp attend la fin de la rétention avant d'en lancer un autre (`CampRaidBusy` voit la bande) : au plus deux minutes.
  - Lisibilité : l'alerte annoncée dit « Raid sur Kaldra dans 30 s : 300 cr et la production en jeu, ta flotte isolée sera capturée » (deux variantes neuves, avec ou sans crédits, en plus des trois d'avant) ; la notice de la bande
    dit « Elle pille et capture les flottes isolées » en Nombreux ; à la prise, alerte « Ta flotte (2 vaisseaux) est capturée à Kaldra : bats les raideurs avant 2 min pour la reprendre » (bouton Voir), au journal aussi ; sur la carte
    la flotte retenue est un triangle creux au contour rouge, son nombre et un compte à rebours « 1:53 » sous lui, sans anneau ; le panneau de planète a une section « Ta flotte, captive » (vaisseaux, « Emmenée dans 1 min 55 s »,
    la règle en deux lignes) ; reprise : « Flotte reprise à Kaldra : 2 vaisseaux libérés » ; perte : « Ta flotte (2 vaisseaux) a été emmenée de Kaldra par les raideurs ». L'aide en jeu et le texte du salon sont à jour, les textes
    sont en anglais (`lang.py --check` : 0 sans traduction). Option de vérification `--captive[=rescue]` (README) : la planète voisine de la capitale n'a que deux frégates et une bande de cinq est annoncée (`rescue` : la bande les tient
    déjà, la flotte de la capitale part les reprendre).
  - IA : aucune règle neuve de conduite. Elle ne donne aucun ordre à une flotte retenue et ne la compte ni dans la menace ni dans les objectifs ; sa reprise repose sur la défense et le secours d'avant (une flotte qui bat la bande
    libère les retenues : 6 reprises sur 10 prises au banc). Essayé et retiré : un repli (une flotte que la bande écraserait se replie sur une planète à deux voies au plus, fortifiée de préférence) ; avec la première version de la règle
    (voir les mesures) il allongeait les campagnes de 0,7 min ; il n'a pas été remesuré avec la règle finale. `RaidForce` et `RaidWouldCapture` restent : c'est ce qui permet à l'alerte du joueur de dire « ta flotte isolée sera capturée ».
  - Sauvegarde et réseau : `heldUntil` (secondes de galaxie, nul si libre) est lu borné par `GalaxySave.Sane` (un flottant forgé, infini ou posé sur une flotte en route ou fantôme est ramené à nul ou au plus à `Time + CaptiveHold`) ;
    une bande disparue de la planète libère ses captives au premier pas. L'instantané écrit les drapeaux d'une flotte en entier variable (nouveau drapeau `Held`) et le temps restant, l'événement `FleetHeld`
    (dit aux alliés du camp touché et à qui voit la planète) et le niveau des nomades dans la carte (la réplique prédit les captures comme l'hôte) ; lectures bornées. Aucune commande neuve : l'hôte valide déjà tout.
  - Mesures (`CAMPAIGN=1 NOMADS=2 SEEDS=14`, Release, `taskset -c 0-3`, 84 campagnes IA contre IA en Nombreux, Normal ; le banc compte maintenant les captures) : avant (`dev` 7679714), 82 sur 84 finies, moyenne 19,4 min, médiane 17,
    de 5 à 46, 309 bandes annoncées, 202 pillages (106 542 cr pris), 105 raids repoussés ; après, 82 sur 84 finies (les mêmes deux cartes à impasse, pas de nul neuf), moyenne 19,5 min, médiane 17, de 5 à 46, 315 bandes, 198 pillages
    (104 589 cr), 111 repoussés (44 140 cr repris), 10 flottes capturées (43 vaisseaux) dans 10 campagnes, 6 libérées (49 vaisseaux), 4 emmenées (16). 74 campagnes sur 82 comparables sont identiques, 4 plus longues, 4 plus
    courtes (écart moyen +0,12 min, erreur type 0,13). Chemin parcouru : la première version prenait aussi tout ce qui arrivait ensuite et se repliait en cas de raid annoncé : 27 flottes prises, moyenne 20,3 min, médiane 18 (écart
    +0,9 min, erreur type 0,35, 18 campagnes plus longues contre 8 : un vrai allongement) ; sans le repli, 57 prises (202 vaisseaux) dans 10 campagnes, moyenne 19,6. Un relevé des prises montre des flottes de quatre vaisseaux,
    arrivées l'une après l'autre toutes les dix secondes d'une même planète voisine (probablement les chantiers à point de ralliement de l'IA), prises une à une par la même bande, une dizaine à la fois : d'où la règle 3 (la
    bande ne prend que ce qu'elle trouve ; la suite se bat et l'use). Mesuré seulement avec des IA : le goût d'un humain (une flotte retenue deux minutes, la reprendre) est à juger au jeu.
  - Décisions à valider (les défauts retenus) : (1) la capture remplace la bataille, avant elle : le joueur n'a pas de fenêtre de bataille à jouer quand la bande vaut au moins deux fois sa flotte isolée ; (2) les
    retenues restent à leur camp (plafond, grades, état), ne combattent pas pour la bande, aucune flotte ne passe aux Errants ; (3) deux minutes pour les reprendre en battant la bande sur place, sinon pillage puis perte
    définitive ; le pillage attend la fin de la rétention ; (4) toute coque « Large », tout héros et tout fantôme excluent la capture, et un tiers présent aussi ; (5) en Nombreux seulement, pour toute bande des Errants ;
    (6) deux constantes à régler : `CaptureOdds` = 2 et `CaptiveHold` = 120 ; (7) la bande ne prend que ce qu'elle trouve à son arrivée : une relève ou un ralliement se bat (au lieu d'être pris à son tour) ; (8) l'IA ne se
    replie pas (essayé, plus lent) ; (9) le niveau des nomades entre dans la carte de l'instantané ; (10) `WireVersion` monte sans commande neuve, pour que les hôtes plus anciens (qui laisseraient envoyer une flotte
    retenue) ne se mêlent pas aux nouveaux.
  - Avec « Objectifs communs » : un objectif « détruire une flotte » ne compte que les vaisseaux abattus en bataille (`CreditGoals`) : une flotte cible prise puis emmenée par une bande ne donne aucun crédit, et l'objectif la perd de
    vue (nul ou manqué à l'échéance) ; « défendre » ne compte pas une flotte retenue (`Engaged`). Non mesuré au banc (le banc IA contre IA n'a pas d'objectif).
  - Tests : `CaptureTests` (12) : capture au lieu de bataille (état et poids de flotte inchangés, aucun ordre, aucune réparation, la bande attend sans piller, force rassemblée), emmenée après le délai avec le pillage et le poids
    tombé, bande battue (libérée telle quelle, butin, plafond), refus de la capture (trop forte, grande coque, héros, station, plateforme, bassin, canon ionique, Absents et Rares, fantôme, tiers, didacticiel), flotte arrivée après la
    prise qui se bat et bande qui part à la fin du délai, vaisseaux d'un chantier joints à la flotte retenue (une grande coque non), sauvegarde (aller-retour, ancienne sauvegarde, valeurs forgées, bande disparue), réplique (flotte
    retenue, événements, niveau des nomades), drapeaux en entier variable, `RaidForce` et `RaidWouldCapture`, flotte retenue qui ne se forme ni ne fouille ni ne défend ; `AncientsTests` et `BuildManyTests` : versions ;
    `Replays` relit la version 16. Suite complète en Release : 1280 réussis.
  - Reste : l'IA ne sort pas exprès reprendre une flotte (elle y arrive par son secours habituel) ; en Rares les nomades ne capturent pas (par choix) ; pas de capture des grandes coques ni des héros ; une flotte qui passe par une
    planète tenue par une bande (sans s'y arrêter) n'est pas étudiée ; la vue réseau d'un client (la réplique) et le rendu de la marque pour les autres races n'ont été vus qu'en test, pas à l'écran ; le texte anglais n'a pas été relu en jeu ;
    la reprise par une relève n'a été vue à l'écran qu'avant la fusion avec `objectifs` et avant la règle 3.
- Campagne allégée et victoire par contrôle (2026-12-24, demande « des choses à rework ? », deux propositions sur trois validées, l'équilibrage des unités restant à l'autre session ; branche `campagne-allegee`, depuis `dev` db67a4c ; rien de fusionné ni poussé).
  - Retiré : la **Lance du Premier Âge** (étude, tir, IA, écran) ; le Cataclysme demande désormais la Résonance, à coût inchangé, et l'IA ne tire plus aucune arme antique. L'**accord groupé** (`DealKind.Bundle`, l'octet `Terms`), que rien ne proposait dans le jeu ; `Peace` garde son numéro. Une sauvegarde d'avant se relit (`GalaxySave.Upgraded`) : l'étude de la Lance est rendue (2 fragments d'arme, 1 de noyau, 3 000 crédits), les offres et lignes de chronique groupées sont écartées.
  - **Raids de camp et capture en nomades « Rares »** aussi, le réglage par défaut : un raid deux fois moins souvent qu'en Nombreux (`FewRaidPace`). Le second camp et les mercenaires restent à Nombreux. Mesuré entre IA, petit échantillon : 0 raid et 0 capture en 5 campagnes avant, 5 raids et 2 captures en 7 campagnes après ; les IA prennent les camps tôt, un raid reste donc occasionnel.
  - **Victoire par contrôle** (`GalaxyControl.cs`) : une équipe du salon qui tient les deux tiers des planètes pendant 5 min de galaxie gagne ; repasser sous le seuil remet le compte à zéro. Les alliances signées en jeu ne comptent pas : deux camps alliés sur trois gagneraient en signant. Tous sont prévenus, un bandeau porte le compte à rebours, et les IA (sauf Facile) visent d'abord les planètes de qui va gagner, rompent leur trêve avec lui après l'avertissement habituel et lui refusent trêve et tribut. Règle « Victoire » du salon, Contrôle par défaut, ou Élimination ; les sauvegardes d'avant et le didacticiel restent à l'élimination. Mesuré sur 6 paires de campagnes entre IA aux mêmes graines, avec et sans : même vainqueur 6 fois sur 6 ; trois finies par contrôle, plus tôt (24,2 → 23,6 ; 30,9 → 28,1 ; 33,1 → 22,6 min), deux inchangées, une élimination plus longue (7,5 → 9,6 min).
  - **Version web retirée** de l'arbre (`src/`, `tests/`, `public/`, `scripts/`, `assets/`, outils npm, `docs/version-web.md`) ; l'étiquette locale `web-final` (db67a4c) en garde tout, dont 144 sprites CC0 sans copie dans `Game/`. Les références qu'elle a calculées (`Sim.Tests/Fixtures`, `looks.json`) restent, figées : les refaire demande de repartir de l'étiquette. `.gitignore` est inchangé, pour que `assets/raw` et les dossiers npm d'une copie de travail restent ignorés.
  - Protocole 39, commandes 18, instantané de galaxie 17 ; `GalaxySave.Version` reste à 2, et les rejeux d'avant se lisent toujours.
  - Vérifié : suite complète Release, 1 311 réussis, 0 échec, 20 mesures ignorées ; builds du jeu et du relais sans avertissement ; `lang.py --check` 0 sur 2 809. Vu en captures sans fenêtre : la règle au salon, l'alerte et le bandeau (joueur et rival), la fin par contrôle, l'écran Antiques, le bas de l'aide. Pas vu : l'anglais à l'écran, le bandeau en réseau, l'écran de défaite par contrôle ; aucune partie jouée à la main.
  - Reporté après la fusion d'`equilibrage-unites` : un **tirage à part pour l'IA** (il décale tous les tests à graine fixe, donc aussi les mesures en cours de cette branche) et la **scission de ce fichier** (elle le modifie aussi).
- Les Errants ne bouchent plus le seul passage entre les capitales (2026-12-27, branche `texte-carte`).
  - Constat : au banc des tempéraments en campagne (`PERSONALITIES=1`, 40 parties entre IA), 20 nuls à 60 min, toutes les parties de la petite galaxie 10. Les Errants y tenaient Maru, seul passage entre les deux moitiés de la carte.
    `ErrantSite` prenait la planète la plus loin des capitales sans regarder si elle les séparait : 1 à 5 % des galaxies jusqu'à la taille Grande ; sur l'Immense, 4 % à 2 joueurs, 11 % à 4, 21 % à 6 (400 graines par cas jusqu'à la
    Grande à 2 et 3 joueurs, 150 au-delà).
  - Pourquoi l'IA n'y passait pas : elle attend 1,4 fois la garde dans une seule flotte, soit 163 544 depuis les prix du 2026-12-26 (130 878 avant), quand le plafond de 300 points tient environ 165 000 à 177 000 en tout ; et sans rival
    à portée elle n'a pas de cible, donc ses flottes ne se rassemblent pas. Avec les anciens prix, les 20 mêmes parties finissaient en 33 à 46 min.
  - Règle : une planète qui couperait des capitales les unes des autres, l'autre site des Errants fermé aussi, n'est prise qu'en dernier recours. Les autres galaxies gardent leur site ; une sauvegarde garde le sien.
  - Mesuré avec la règle, avant d'y compter les deux sites de l'Immense ensemble (rien de changé pour une petite galaxie) : 0 nul sur 40, médiane 9 min, de 7 à 44 ; dix petites galaxies bouchées, 4 finies en 90 min avant, les dix après,
    en 7 à 18 min.
  - Essayé et écarté : l'IA murée rassemble ses flottes devant les Errants (seule, sans la règle : 7 finies sur 10 en 90 min, aucune avant 75) ; ne plus épargner pour la station (2 sur 10).
  - Reste : une vieille sauvegarde murée garde le défaut, l'IA n'ayant pas changé. Le banc ne joue que deux galaxies (10 et 20) : ses pourcentages par tempérament disent peu.
  - Tests : `GalaxySizesTests` (aucune capitale coupée d'une autre, 130 graines pour six couples taille et joueurs ; l'IA murée, sur une carte murée à la main) ; `GalaxyTests` (le site est le plus isolé de ceux qui laissent le passage). Suite complète en Release : 1 392 réussis, 0 échec, 20 mesures ignorées.
- Un vrai menu de diplomatie (2026-12-27, branche `claude/project-thread-1j9suo`, depuis `dev` 272985a ; demande d'Augaton « un vrai menu de diplomatie à la Stellaris »). Aucune image ni aucun texte de Stellaris : personnages créés pour le jeu.
  - Audience : le représentant du camp en portrait animé, un par race, sa phrase, les intentions avec la réponse probable, et à droite l'opinion chiffrée poste par poste avec les paliers des accords, la puissance relative d'après ce que le joueur voit, les accords en cours, la mémoire des actes.
  - Négociation : un marché de plusieurs termes (crédits, 4 planètes, 8 technologies, 4 accords), pris ou refusé d'un bloc (`GalaxyBargain.cs`). Chaque terme porte sa valeur aux yeux de l'IA ; « Équilibrer » règle les crédits. Les prix sont ceux des contre-offres existantes ; la confiance qui manque à plusieurs accords ne se paie qu'une fois.
  - Choix : en guerre, le marché doit comprendre une trêve, une paix ou une alliance ; pas dans le didacticiel.
  - Entre joueurs (2026-12-28) : la même table, sans prix d'IA (la valeur estimée est donnée à titre indicatif). Le marché attend 3 minutes chez l'autre joueur, qui accepte, refuse, ou reprend les termes sur sa table pour proposer autre chose ; son auteur peut le retirer. Un seul marché en attente dans chaque sens, une contre-proposition remplace celui de l'autre. Il remplace l'ancien échange d'une planète ou d'une technologie entre joueurs.
  - Sécurité entre joueurs : la réponse porte le numéro du marché, jamais ses termes, et l'hôte revérifie tout à l'acceptation (crédits des deux côtés, paix, planètes, niveaux de recherche, et que chaque terme va toujours dans le sens montré). Rien ne change si un seul terme ne tient plus. Aucun refus ne révèle les crédits de l'autre ; en guerre, pas d'échange de technologie, les niveaux restant secrets. Un joueur qui part emporte ses marchés.
  - Protocole 54, commandes 25 ; les instantanés ne changent pas de forme. L'hôte vérifie tout le marché, borne les listes à la lecture et compte l'ordre dans la limite de débit des offres.
  - Coût : un marché pèse 17 à 30 octets, envoyé à la proposition seulement. Évaluer toute la table prend 0,3 ms (27 planètes), refait toutes les 2 s au plus ou à chaque changement. Le décor n'est dessiné qu'une fois par humeur ; le personnage est une image (3,3 Mo en tout pour les huit races, environ 11 Mo de mémoire graphique chacune) animée par un shader, et rien ne se calcule écran fermé. Rendu par le processeur en 1280 × 800 : 16 à 17 images/s à l'audience, 18 sur l'onglet Relations.
  - Reste : jamais vu sur une vraie carte graphique ni joué en réseau à la main. En guerre, l'alliance peut coûter moins cher que la trêve, comme avec les contre-offres d'avant.
  - Vérifié : `BargainTests` (7), suite complète en Release : 1 477 réussis, 0 échec, 20 mesures ignorées ; `lang.py --check` à 0 sur 3 136 ; captures en 1920 × 1080 et 1280 × 800, en français et en anglais.
  - Avatars (2026-12-28, demande d'Augaton « de vrais avatars ») : un personnage 3D par race, sculpté et rendu avec Blender (`tools/envoys`) à partir du maillage humain CC0 de MakeHuman. Le jeu n'embarque que des images : un portrait, 12 regards et 12 bouches par race, la lumière de guerre, un liseré teint à la couleur du camp et une carte de profondeur pour tourner la tête. Pour les refaire : paquet npm `ara3d-data` 1.4.0 décompressé, `ENVOY_ASSETS` sur son dossier `assets`, Python avec `bpy`, `numpy`, `scipy` et `pillow`, puis `bake.py <race> 64`, `drift.py <race>` et `sheet.py <dossier>`.
  - Expressions (2026-12-28, demande d'Augaton) : la réplique s'écrit au rythme de la voix et les lèvres suivent les lettres. Six humeurs (calme, joie, colère, doute, inquiétude, surprise) et des gestes (oui, non, tête penchée, avancée, sursaut) selon la relation, la réponse et ses raisons (`Envoy.Acting.cs`, `GalaxyHud.Audience.cs`). Les vignettes des contacts et de la table suivent l'humeur. « Réduire les mouvements » fige le visage et affiche le texte entier.
  - Finitions (2026-12-28) : entre deux visages, l'image se déforme selon le déplacement 3D de chaque point (`<race>-drift.png`, 47 Ko en tout) au lieu d'un fondu. Posture, respiration et épaules suivent l'humeur ; tentacules et nageoires des Nautolan suivent la tête avec retard ; la tête appuie les mots longs. Même coût : 15 à 17 images/s à l'audience.
  - Huit races (2026-12-28, demande d'Augaton) : un représentant pour les Orghast, Vahri, Aelith, Xyrr et Mékhane (`tools/envoys/newcomers.py`), avec les mêmes 24 regards et bouches. Chaque race a sa façon de bouger (`Envoy.Manner` : débit, énergie, humeur au repos, vivacité, cadence) et trois entrées en matière selon le ton (`Galaxy/Voices.cs`) : Orghast lent et lourd, Vahri vif et moqueur, Aelith posé, Xyrr saccadé, Mékhane régulier et sans souffle. Le tempérament stratégique de l'IA n'en dépend pas. Images : 3,3 Mo pour les huit races. Rendu par le processeur en 1280 × 800, trois contacts : 13 à 15 images/s à l'audience, 15 à 16 sur l'onglet Relations. 1 549 tests réussis.
  - Matières (2026-12-28, retour d'Augaton : « lisse », air « généré par IA ») : `tools/envoys/grit.py` repasse sur toutes les races avant le rendu. Vernis presque retiré, rugosité variée, pores et taches, saleté dans les creux, métaux usés, visages légèrement asymétriques, paupières plus fermées sur cinq races. Lumière principale plus petite et rasante, contre-jour coloré réduit, liseré du jeu presque divisé par deux.
  - Chefs de guerre (2026-12-28, demande d'Augaton : modèles détaillés « comme dans StarCraft », qui inspirent le respect ou la peur) : `tools/envoys/might.py` ajoute à chaque race ses rides, cicatrices, ornements et armures massives ; sourcils froncés au repos (`STERN`), caméra basse et proche (`LOW`). Une passe `mass` marque ce qui suit la tête, rangée dans le bleu de `<race>-light.webp` : les épaules restent en place quand elle tourne.
- Guerres avec enjeu et vrais traités (2026-12-30, branche `claude/project-thread-1vtquy`, depuis `dev` 6c75e78 ; demande d'Augaton « Rework la diplomatie ? », axe choisi par lui parmi trois).
  - **Score de guerre** (`GalaxyWar.cs`), de -100 à +100, entre deux camps dont un joueur au moins : une planète prise +8, une capitale +25, une bataille selon les pertes (15 au plus), et il s'use d'un point par minute. À +25, l'IA accepte d'arrêter et cède des planètes ; à +70, elle peut devenir vassale si sa puissance est sous la moitié de celle du vainqueur.
  - **Revendications** : une planète adverse à la fois, valable après 1 min, à nouveau au bout de 2 min ; prise, elle compte double, et l'IA vaincue la cède au traité même fortifiée. Les IA revendiquent aussi, et la visent davantage.
  - **Traités** : l'avantage de guerre paie une partie du marché (la moitié pour une trêve). L'IA qui perd propose d'elle-même des crédits et des planètes contre l'arrêt ; celle qui gagne pose ses conditions. Une proposition par 5 min et par camp. Les crédits promis ne sont pas dépensés entre-temps.
  - **Vassal** : un allié qui verse 20 % de son revenu. Il se révolte s'il dépasse 1,2 fois la puissance du suzerain ; le suzerain peut le libérer. S'il ne reste que des alliés, la victoire revient au suzerain. Entre joueurs humains, pas de vassalité.
  - Corrigé : en guerre, une paix ou une alliance ne coûte plus jamais moins qu'une trêve quand le camp le plus fort vend son arrêt.
  - Entre IA, rien ne change : 12 campagnes comparées avec `dev`, mêmes vainqueurs, mêmes durées, mêmes flottes, crédits égaux au dernier chiffre d'arrondi près.
  - Mesuré (`WARS=1`, 16 campagnes, une IA à la place du joueur) : le score passe ±25 entre 1 et 10 min. Traités toujours refusés, de 8 à 36 min par campagne ; toujours acceptés, de 17 à 49 min et une à 60 min sans vainqueur. Avec ou sans revendications, même vainqueur dans les 16 parties.
  - Protocole 56, commandes 27, instantané de galaxie 19 ; les sauvegardes et les rejeux d'avant se lisent toujours.
  - Vérifié : `WarTests` ; suite complète en Release : 1 648 réussis, 0 échec, 22 ignorés ; `lang.py --check` à 0 sur 3 444 ; captures `--deals=war|treaty|vassal|sue` en 1920 × 1080 en français ; en anglais, vues avant les dernières retouches de texte.
  - Reste : jamais joué à la main ni en réseau ; une vraie partie d'un joueur humain n'a pas été mesurée ; un joueur qui signe tout allonge nettement la campagne.
