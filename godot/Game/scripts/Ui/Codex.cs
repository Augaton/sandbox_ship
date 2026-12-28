// The codex: every ship class, hero and race, who beats whom (Sim/Counters.cs). One screen, on
// the main menu (Menu.cs, a screen of its own) and in a dialog of the battle's pause menu and of
// the galaxy's help (Panel); time stands still behind it there, as behind the other menus. Its
// texts are those of the panels where they exist: weapons as the production tooltip names them,
// abilities and heroes as the selection panel tells them, traits as the top bar's tooltip.
using System.Globalization;
using Godot;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;
using static SandboxShip.Ui.HudKit;

namespace SandboxShip.Ui;

public partial class Codex : VBoxContainer
{
    public enum Kind { Ships, Heroes, Races }

    /// <summary>What each class is for, in a line: the one text the data does not hold.</summary>
    static readonly Dictionary<ShipClass, string> Roles = new()
    {
        [ShipClass.Scout] = "Rapide et fragile : il part devant la flotte et harcèle les appareils.",
        [ShipClass.Fighter] = "Appareil d'interception, nombreux et rapide, contre les petits vaisseaux.",
        [ShipClass.Bomber] = "Torpilles contre les grosses coques et les bâtiments ; sans défense contre la flak.",
        [ShipClass.Support] = "Répare les alliés autour de lui ; sa flak tient les appareils à distance.",
        [ShipClass.Torpedo] = "Torpilles lourdes à tête chercheuse : la réponse aux grosses coques.",
        [ShipClass.Frigate] = "Le vaisseau de ligne de base : rayon continu, flak et générateur de bouclier.",
        [ShipClass.Battlecruiser] = "Vaisseau de ligne lourd : canon à rail, lasers, lance-roquettes et flak.",
        [ShipClass.Bulwark] = "Un mur : plus solide qu'un cuirassé pour bien moins cher, il attire le feu ennemi.",
        [ShipClass.Carrier] = "Presque sans canons, mais deux grands hangars qui lancent sans cesse.",
        [ShipClass.Dreadnought] = "Le poids lourd de la ligne : rayon lourd, canon à rail, torpilles, roquettes, ions, flak et hangar.",
        [ShipClass.Titan] = "Vaisseau capital : deux rayons lourds sur la quille, une batterie de tourelles de tous types et un hangar.",
        [ShipClass.Leviathan] = "Au-dessus du Titan : batterie spinale, bordées de tourelles de tous types sur les deux flancs, deux hangars.",
        [ShipClass.Colossus] = "Le vaisseau ultime, au prix d'une flotte entière : ses quatre générateurs de bouclier sont la clé.",
        [ShipClass.Artillery] = "Obus de siège à très longue portée, durs à abattre, contre les défenses et les grosses coques ; perdue de près.",
        [ShipClass.Corvette] = "Rapide, par deux : son écran de flak abat appareils, torpilles et obus.",
        [ShipClass.Jammer] = "À peine armé : son brouillage raccourcit la portée ennemie et coupe la recharge des boucliers.",
        [ShipClass.Stealth] = "Invisible de loin tant qu'il ne tire pas : il chasse les mines et les avant-postes. En campagne, un à quatre croiseurs furtifs seuls sont un fantôme : l'ennemi ne les voit pas, ils entrent sans combat chez lui et y mènent des missions.",
        [ShipClass.Rammer] = "Sans une seule arme : il fonce sur l'ennemi à pleine puissance et l'écrase de sa proue blindée, les grosses coques d'abord. Les appareils lui échappent, et la flotte adverse a le temps de tirer avant le choc.",
        [ShipClass.Interceptor] = "Par trois, très rapide : sa salve de roquettes harcèle la ligne puis il repart avant la riposte.",
        [ShipClass.Brood] = "Petit porte-vaisseaux bon marché : elle enfante des chasseurs sans relâche, à l'abri derrière la flotte.",
        [ShipClass.Sentinel] = "Antique, unique : trois rayons anciens et un dôme de bouclier sur la flotte. Se débloque par l'étude des ruines, en campagne seulement.",
    };

    static string SizeName(SizeClass s) => s switch
    {
        SizeClass.Small => "Petit vaisseau",
        SizeClass.Medium => "Vaisseau moyen",
        _ => "Grand vaisseau",
    };

    /// <summary>The list's width, and the picture's size in the detail.</summary>
    const float ListW = 236;
    static readonly Vector2 PictureSize = new(232, 132);

    Faction race;
    Kind kind;
    ShipClass cls = ShipClass.Frigate;
    HeroRole hero = HeroRole.Admiral;
    /// <summary>The race the Races page shows: one of the playable three, or the Errants.</summary>
    Faction shownRace;
    readonly bool focusable;
    readonly HBoxContainer kinds = Row(4);
    readonly HFlowContainer races = Flow(4);
    readonly VBoxContainer list = Column(4), detail = Column(14);
    readonly ScrollContainer listScroll, detailScroll;

    /// <summary>
    /// The codex in `race`'s colors and prices. `focusable`: reachable with the keyboard, as on the
    /// menu (in battle, Space and Enter stay the game's). `open`: what it shows first, as --codex
    /// names it (Open).
    /// </summary>
    public Codex(Faction race, bool focusable = false, string? open = null)
    {
        this.race = shownRace = Factions.All.Contains(race) ? race : Faction.Klaed;
        this.focusable = focusable;
        SizeFlagsVertical = SizeFlags.ExpandFill;
        AddThemeConstantOverride("separation", 12);
        var top = new HFlowContainer();
        top.AddThemeConstantOverride("h_separation", 24);
        top.AddThemeConstantOverride("v_separation", 8);
        kinds.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        races.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        races.CustomMinimumSize = new Vector2(480, 0);
        top.AddChild(kinds);
        top.AddChild(races);
        AddChild(top);
        var panes = Row(16);
        panes.SizeFlagsVertical = SizeFlags.ExpandFill;
        AddChild(panes);
        // Room for the scroll bars, which would otherwise cover the end of the lines.
        var listPad = Ignore(new MarginContainer());
        listPad.AddThemeConstantOverride("margin_right", 12);
        listPad.AddChild(list);
        listScroll = Scroll(listPad);
        listScroll.CustomMinimumSize = new Vector2(ListW, 0);
        listScroll.SizeFlagsHorizontal = SizeFlags.Fill;
        panes.AddChild(listScroll);
        var pad = Ignore(new MarginContainer());
        pad.AddThemeConstantOverride("margin_right", 14);
        pad.AddChild(detail);
        detailScroll = Scroll(pad);
        detailScroll.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        panes.AddChild(detailScroll);
        if (open is not null) Open(open);
        Rebuild(false);
    }

    /// <summary>
    /// What --codex asks to show first: a ship class ("frigate"), a hero by role ("hero-admiral"),
    /// a race ("race-nairan"), each perhaps after a race to show it in ("nairan:frigate").
    /// </summary>
    void Open(string what)
    {
        if (what.Split(':', 2) is [var r, var rest] && Enum.TryParse<Faction>(r, true, out var f) && Factions.All.Contains(f))
        {
            race = shownRace = f;
            what = rest;
        }
        if (what.StartsWith("hero-", StringComparison.Ordinal) && Enum.TryParse<HeroRole>(what[5..], true, out var role)) (kind, hero) = (Kind.Heroes, role);
        else if (what.StartsWith("race-", StringComparison.Ordinal) && Enum.TryParse<Faction>(what[5..], true, out var shown))
        {
            kind = Kind.Races;
            ShowRace(shown);
        }
        else if (Enum.TryParse<ShipClass>(what, true, out var c)) (kind, cls) = (Kind.Ships, c);
    }

    /// <summary>
    /// The codex as a dialog, for the battle's pause menu and the galaxy's help: as large as the
    /// screen allows, its button to close it under it. `onClose` runs when it is closed.
    /// </summary>
    public static PanelContainer Panel(Faction race, Action onClose, string? open = null)
    {
        var p = HudKit.Panel(24, 20);
        var box = Column(12);
        p.AddChild(box);
        var head = Row(16);
        head.AddChild(Text("Codex", size: 22, bold: true));
        var note = Text("Qui bat qui : chaque classe, ses armes et ses contres.", Palette.Muted, 14);
        note.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        head.AddChild(note);
        box.AddChild(head);
        var screen = ((SceneTree)Engine.GetMainLoop()).Root.GetVisibleRect().Size;
        var codex = new Codex(race, open: open)
        {
            CustomMinimumSize = new Vector2(Math.Min(1040, screen.X - 80), Math.Max(320, Math.Min(620, screen.Y - 190))),
        };
        box.AddChild(codex);
        var close = Primary(Button("Fermer", onClose));
        close.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        box.AddChild(close);
        return p;
    }

    /// <summary>A button whose action runs once the click is over, as it rebuilds the codex under it.</summary>
    Button Btn(string text, Action act, string tip = "", int height = 36)
    {
        var b = Button(text, null, tip, height);
        b.Pressed += () => Callable.From(act).CallDeferred();
        if (focusable) b.FocusMode = FocusModeEnum.All;
        return b;
    }

    /// <summary>The list's line on, which has the focus again after a rebuild from the keyboard.</summary>
    LabelButton? selected;

    /// <summary>Fills the tabs, the list and the detail anew; `refocus`, after the player's choice, gives the focus back on the menu.</summary>
    void Rebuild(bool refocus = true)
    {
        selected = null;
        foreach (var box in new Control[] { kinds, races, list, detail })
        {
            foreach (var child in box.GetChildren())
            {
                box.RemoveChild(child);
                child.QueueFree();
            }
        }
        foreach (var (k, label) in new[] { (Kind.Ships, "Vaisseaux"), (Kind.Heroes, "Héros"), (Kind.Races, "Races") })
        {
            var b = Btn(label, () => Show(k));
            Outline(b, k == kind ? Palette.Accent : null, square: true);
            kinds.AddChild(b);
        }
        if (!Assets.Ready(race)) Forge(race);
        // The race whose sprites, prices and heroes show: the player's at first.
        foreach (var f in Factions.All)
        {
            var b = Btn(Factions.Defs[f].Name, () => SetRace(f), $"{Factions.Defs[f].Trait.Name} : {Factions.Defs[f].Trait.Description}");
            b.Icon = Logos.Emblem(f, 1);
            Outline(b, f == race ? Palette.Accent : null, square: true);
            races.AddChild(b);
        }
        switch (kind)
        {
            case Kind.Ships:
                foreach (var c in Ships.Warships) list.AddChild(Entry(Ships.Defs[c].Name, ShortPrice(c), Assets.ShipIcon(race, c), c == cls, () => ShowShip(c)));
                ShipDetail(cls);
                break;
            case Kind.Heroes:
                foreach (var h in Heroes.Of(race))
                {
                    var role = h.Id.Role;
                    list.AddChild(Entry(h.Name, h.Title, Assets.ShipIcon(race, h.Base), role == hero, () => ShowHero(role)));
                }
                HeroDetail(Heroes.Defs[new HeroId(race, hero)]);
                break;
            case Kind.Races:
                foreach (var f in Factions.All.Append(Faction.Errant))
                    list.AddChild(Entry(Factions.Defs[f].Name, Factions.Defs[f].Trait.Name, Logos.Emblem(f, 2), f == shownRace, () => ShowRace(f)));
                RaceDetail(shownRace);
                break;
        }
        detailScroll.ScrollVertical = 0;
        if (refocus && focusable && selected is not null && selected.IsInsideTree()) selected.GrabFocus();
    }

    async void Forge(Faction f)
    {
        await Assets.Need([f]);
        if (IsInstanceValid(this) && !IsQueuedForDeletion() && race == f) Rebuild();
    }

    void Show(Kind k)
    {
        kind = k;
        Rebuild();
    }

    void SetRace(Faction f)
    {
        race = shownRace = f;
        Rebuild();
    }

    void ShowShip(ShipClass c) => (kind, cls) = (Kind.Ships, c);

    void ShowHero(HeroRole role) => (kind, hero) = (Kind.Heroes, role);

    void ShowRace(Faction f)
    {
        shownRace = f;
        if (Factions.All.Contains(f)) race = f;
    }

    /// <summary>A line of the list: its picture, its name and a smaller line; a click shows it, rebuilt once the click is over.</summary>
    LabelButton Entry(string name, string small, Texture2D? icon, bool on, Action pick)
    {
        var b = new LabelButton(true, 8, 3) { MinSize = new Vector2(0, 44), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        if (focusable) b.FocusMode = FocusModeEnum.All;
        b.Add(name, Palette.Text, 14, wrap: true);
        b.Add(small, Palette.Muted, 12, wrap: true);
        b.SetIcon(icon);
        b.Marked = on;
        b.Paint();
        Outline(b, on ? Palette.Accent : null, false, true);
        if (on) selected = b;
        b.Pressed += () => Callable.From(() =>
        {
            pick();
            Rebuild();
        }).CallDeferred();
        return b;
    }

    string ShortPrice(ShipClass c) => $"{N(Ships.Cost(c, race))} cr, {N(Ships.Defs[c].BuildTime)} s";

    /// <summary>A multiplier as the language writes it: "×2,5" in French.</summary>
    static string Times(double m) => "×" + Number(m);

    /// <summary>A number as the language writes it: "1,5" in French.</summary>
    static string Number(double v) => v.ToString("0.##", Lang.Current == Lang.French ? CultureInfo.GetCultureInfo("fr-FR") : CultureInfo.InvariantCulture);

    /// <summary>A share in whole percents: "50 %".</summary>
    static string Share(double v) => $"{N(Js.Round(v * 100))} %";

    /// <summary>
    /// How a class grows a veteran (Veterans.cs): what teaches it, past the damage it deals for every
    /// class; the experience each rank takes for its size; what each rank gives.
    /// </summary>
    static Control[] VeteranLines(ShipClass c)
    {
        var learns = c switch
        {
            ShipClass.Support => $"Apprend des dégâts qu'il inflige et de ses réparations : {Share(Veterans.MendShare)} de la coque rendue aux alliés.",
            ShipClass.Bulwark => $"Apprend des dégâts qu'il inflige et, pendant sa Provocation, de ceux qu'il encaisse, comptés {Times(Veterans.TauntShare)}.",
            ShipClass.Jammer => $"Apprend des dégâts qu'il inflige et de chaque Brouillage : {Share(Veterans.JamShare)} de la robustesse de chaque ennemi pris dedans.",
            ShipClass.Carrier or ShipClass.Brood => $"Apprend des dégâts qu'il inflige, et de {Share(Veterans.CraftShare)} de ceux de ses appareils.",
            _ => $"Apprend des dégâts qu'il inflige, et de {Share(Veterans.KillShare)} de la robustesse de la cible pour le coup de grâce.",
        };
        // What a building teaches, every class alike.
        var buildings = Para($"Contre un bâtiment, coups et coup de grâce ne comptent que pour {Share(Veterans.StructureShare)}.", Palette.Muted);
        var size = Ships.Defs[c].Size;
        var steps = $"Rangs à {Number(Veterans.Needed(size, 1))}, {Number(Veterans.Needed(size, 2))} et {Number(Veterans.Needed(size, 3))} fois sa robustesse "
            + $"(coque et bouclier). Par rang : {Hud.GainsLine(1)}.";
        // Its crew rescued (Rescues.cs).
        var rescue = Para($"Détruit au rang d'élite, il éjecte son équipage dans une capsule de sauvetage : recueilli par une station ou un Transporteur allié, "
            + $"l'équipage fait sortir au rang {Rescues.CrewRank} le prochain vaisseau de cette classe.", Palette.Muted);
        // The campaign's academy (Galaxies.AcademyRank, TrainMaxRank).
        var academy = Para($"En campagne, une académie militaire fait sortir au rang {Galaxies.AcademyRank} les vaisseaux qu'elle construit, et forme une flotte posée sur sa planète "
            + $"jusqu'au rang {Galaxies.TrainMaxRank} : les rangs suivants se gagnent au combat.", Palette.Muted);
        if (EliteDoctrines.Of(c) is not { } pair) return [Para(learns, Palette.Muted), buildings, Para(steps, Palette.Muted), academy, rescue];
        // An elite's doctrines, one to take for good.
        var (a, b) = (EliteDoctrines.Defs[pair.Offense], EliteDoctrines.Defs[pair.Defense]);
        return [Para(learns, Palette.Muted), buildings, Para(steps, Palette.Muted), academy,
            Para($"Doctrine d'élite, une seule et pour de bon : {a.Name} ({a.Effect}) ou {b.Name} ({b.Effect}).", Palette.Muted), rescue];
    }

    static Label Heading(string text) => Text(text, Palette.Text, 15, bold: true);

    /// <summary>A paragraph wrapped to the width the detail gives it.</summary>
    static Label Para(string text, Color? color = null)
    {
        var l = Text(text, color, wrap: true);
        l.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        return l;
    }

    /// <summary>The picture, then beside it the name, a line and smaller lines under them.</summary>
    void Header(Control picture, string name, string line, params string[] smaller)
    {
        var row = Row(16);
        row.AddChild(picture);
        var col = Column(4);
        col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        col.AddChild(Text(name, Palette.Accent, 20, bold: true));
        col.AddChild(Para(line));
        foreach (var s in smaller) col.AddChild(Para(s, Palette.Muted));
        row.AddChild(col);
        detail.AddChild(row);
    }

    /// <summary>Figures side by side, each its name above its value.</summary>
    void Figures(params (string Name, string Value)[] figures)
    {
        var flow = new HFlowContainer();
        flow.AddThemeConstantOverride("h_separation", 28);
        flow.AddThemeConstantOverride("v_separation", 8);
        foreach (var (name, value) in figures)
        {
            var col = Column(0);
            col.AddChild(Text(name, Palette.Muted, 13));
            col.AddChild(Text(value, Palette.Text, 17, bold: true));
            flow.AddChild(col);
        }
        detail.AddChild(flow);
    }

    void Section(string title, params Control[] items)
    {
        var col = Column(6);
        col.AddChild(Heading(title));
        foreach (var i in items) col.AddChild(i);
        detail.AddChild(col);
    }

    /// <summary>An ability, its name over what it does.</summary>
    static Control AbilityLine(AbilityId id)
    {
        var col = Column(0);
        var head = Row(8);
        head.AddChild(new GlyphIcon(Glyphs.Of(id), Palette.Hex(Abilities.Defs[id].Color), 20));
        head.AddChild(Text(Abilities.Defs[id].Name, Palette.Accent, 15));
        col.AddChild(head);
        col.AddChild(Para(Abilities.Defs[id].Description, Palette.Muted));
        return col;
    }

    /// <summary>The matchups, a button each that shows that class; the buildings, a plain chip.</summary>
    Control Matchups(IEnumerable<ShipClass?> foes, string none)
    {
        var flow = new HFlowContainer();
        flow.AddThemeConstantOverride("h_separation", 6);
        flow.AddThemeConstantOverride("v_separation", 6);
        foreach (var foe in foes)
        {
            if (foe is not ShipClass c)
            {
                var chip = Ignore(HudKit.Panel(8, 4));
                var row = Row(6);
                row.AddChild(Ignore(new TextureRect { Texture = Assets.StationIcon(race, 1), StretchMode = TextureRect.StretchModeEnum.KeepCentered }));
                row.AddChild(Text("Bâtiments", size: 14));
                chip.AddChild(row);
                flow.AddChild(chip);
                continue;
            }
            var b = Btn(Ships.Defs[c].Name, () =>
            {
                ShowShip(c);
                Rebuild();
            }, height: 40);
            b.Icon = Assets.ShipIcon(race, c);
            flow.AddChild(b);
        }
        if (flow.GetChildCount() == 0) flow.AddChild(Text(none, Palette.Muted, 14));
        return flow;
    }

    /// <summary>The order of the ships that shell spots (the artillery), its figures from the data.</summary>
    static Control BombardLine(ShipDef def)
    {
        var (reach, gun) = (def.AreaRange, Weapons.MaxRange(def.Weapons));
        var col = Column(0);
        col.AddChild(Text("Bombarder une zone", Palette.Accent, 15));
        col.AddChild(Para($"Pilonne un point à chaque recharge, même dans le brouillard, jusqu'à un autre ordre : jusqu'à {N(reach)}, plus loin que son canon ; "
            + $"au-delà, elle s'approche d'abord. Ses obus tombent jusqu'à {Number(Combat.ShellSpread * 100)} % de la distance du point visé "
            + $"({N(Js.Round(Combat.ShellSpread * gun))} à {N(gun)}, {N(Js.Round(Combat.ShellSpread * reach))} à {N(reach)}) et éclatent sur {N(Combat.ShellBlast)} : "
            + "ennemis seulement, avec les multiplicateurs de l'arme. La défense ponctuelle les abat en vol.", Palette.Muted));
        return col;
    }

    /// <summary>Strong against, weak against: the counters of a class, worked out from the data.</summary>
    void Counters(ShipClass c)
    {
        Section("Forte contre", Matchups(Sim.Counters.StrongAgainst(c), "Aucune cible de prédilection"));
        Section("Faible contre", Matchups(Sim.Counters.WeakAgainst(c).Select(f => (ShipClass?)f), "Aucune faiblesse nette"));
    }

    /// <summary>What the weapons say that their names do not: point defense, ions, a reach past the defenses.</summary>
    List<string> Notes(ShipClass c)
    {
        var notes = new List<string>();
        var weapons = Sim.Counters.WeaponsOf(c).ToList();
        if (weapons.Any(w => w.PointDefense)) notes.Add("Défense ponctuelle : sa flak abat les torpilles, les missiles et les obus en vol.");
        if (weapons.FirstOrDefault(w => w.ShieldMult != 1 || w.HullMult != 1) is { } ion)
            notes.Add($"{Times(ion.ShieldMult)} contre les boucliers, {Times(ion.HullMult)} contre la coque ({Names.WeaponName(ion)}).");
        // A reach past the defenses, all of them or all but one: the siege gun's, the capital ships'.
        var range = Js.Round(Sim.Counters.RangeOf(c) * Factions.Trait(race).Range);
        var short_ = Sim.Counters.Defenses().Where(d => d.Range >= range).Select(d => d.Name).ToList();
        if (short_.Count == 0) notes.Add($"Portée {N(range)} : plus loin que toutes les défenses.");
        else if (short_.Count == 1) notes.Add($"Portée {N(range)} : plus loin que toutes les défenses sauf : {short_[0]}.");
        return notes;
    }

    void ShipDetail(ShipClass c)
    {
        var def = Ships.Defs[c];
        var trait = Factions.Trait(race);
        var lines = new List<string> { SizeName(def.Size) };
        if (def.Limit is not null) lines.Add(def.LimitReason);
        if (def.Race is Faction only) lines.Add($"Réservé aux {Factions.Defs[only].Name} : les autres races ne l'ont qu'en mercenaire");
        lines.Add($"{Ships.OrderName(c)} : {N(Ships.Cost(c, race))} cr, {N(def.BuildTime)} s, station niveau {def.MinStationLevel}");
        Header(new ShipPicture(race, c), def.Name, Roles[c], [.. lines]);
        Figures(("Coque", N(Js.Round(def.Hull * trait.Hull))), ("Bouclier", N(Js.Round(def.Shield * trait.Shield))),
            ("Vitesse", N(Js.Round(def.Speed * trait.Speed))), ("Portée", N(Js.Round(Sim.Counters.RangeOf(c) * trait.Range))));
        Section("Armes", Para(Names.Armament(c)));
        var arm = Arms.AbilityOf(race, c);
        if (arm is AbilityId special) Section("Arme spéciale", AbilityLine(special), Para(ArmNote(c), Palette.Muted));
        var abilities = Arms.Abilities(race, c).Where(a => a != arm).ToList();
        if (abilities.Count > 0) Section(abilities.Count > 1 ? "Capacités" : "Capacité", [.. abilities.Select(AbilityLine)]);
        if (def.AreaRange > 0) Section("Ordre", BombardLine(def));
        if (c != ShipClass.Colossus) Section("Vétéran", VeteranLines(c));
        Counters(c);
        foreach (var note in Notes(c)) detail.AddChild(Para(note, Palette.Muted));
    }

    static string ArmNote(ShipClass c)
    {
        var note = "Montée sur le flanc : l'ennemi peut la détruire, et elle ne tire plus.";
        return Arms.Power(c) is > 1 and var power ? $"{Lang.T(note)} {Lang.T($"Sur ce vaisseau, dégâts ×{N(power)}.")}" : note;
    }

    void HeroDetail(HeroDef h)
    {
        var trait = Factions.Trait(race);
        var ship = Ships.Defs[h.Base];
        Header(new ShipPicture(race, h.Base), h.Name, h.Description, $"{h.Title}, vaisseau : {ship.Name}",
            $"{N(h.Cost)} cr, {N(h.BuildTime)} s, station niveau {h.MinStationLevel}. Reconstruit {N(h.Respawn)} s après sa perte");
        Figures(("Coque", N(Js.Round(ship.Hull * h.Hull * trait.Hull))), ("Bouclier", N(Js.Round(ship.Shield * h.Shield * trait.Shield))),
            ("Vitesse", N(Js.Round(ship.Speed * h.Speed * trait.Speed))), ("Portée", N(Js.Round(Sim.Counters.RangeOf(h.Base) * trait.Range))), ("Dégâts", Times(h.Damage)));
        Section("Armes", Para(Names.Armament(h.Base)));
        Section("Pouvoir", AbilityLine(h.Ability));
        if (h.Id.Role == HeroRole.Admiral)
            detail.AddChild(Para($"Commandement : à {N(Abilities.CommandRadius)} ou moins de lui, les alliés font plus de dégâts et vont plus vite.", Palette.Muted));
        Counters(h.Base);
    }

    void RaceDetail(Faction f)
    {
        var def = Factions.Defs[f];
        var emblem = Ignore(new TextureRect
        {
            Texture = Logos.Emblem(f, 6), StretchMode = TextureRect.StretchModeEnum.KeepCentered, CustomMinimumSize = new Vector2(PictureSize.Y, PictureSize.Y),
        });
        Header(emblem, def.Name, $"{def.Trait.Name} : {def.Trait.Description}");
        Exclusives(f);
        var heroes = Heroes.Of(f).ToList();
        if (heroes.Count == 0) return;
        var col = Column(8);
        foreach (var h in heroes)
        {
            var role = h.Id.Role;
            var b = new LabelButton(true, 8, 3) { MinSize = new Vector2(0, 44), SizeFlagsHorizontal = SizeFlags.ExpandFill };
            if (focusable) b.FocusMode = FocusModeEnum.All;
            b.Add($"{h.Name}, {h.Title.ToLowerInvariant()}", Palette.Text, 14, wrap: true);
            b.Add(h.Description, Palette.Muted, 12, wrap: true);
            b.SetIcon(Assets.ShipIcon(f, h.Base));
            b.Paint();
            b.Pressed += () => Callable.From(() =>
            {
                race = f;
                ShowHero(role);
                Rebuild();
            }).CallDeferred();
            col.AddChild(b);
        }
        Section("Héros", col);
    }

    void Exclusives(Faction f)
    {
        var col = Column(8);
        foreach (var c in Ships.All.Where(c => Ships.Defs[c].Race == f))
        {
            var ship = Ships.Defs[c];
            var b = new LabelButton(true, 8, 3) { MinSize = new Vector2(0, 44), SizeFlagsHorizontal = SizeFlags.ExpandFill };
            if (focusable) b.FocusMode = FocusModeEnum.All;
            b.Add(ship.Name, Palette.Text, 14, wrap: true);
            b.Add(Roles[c], Palette.Muted, 12, wrap: true);
            b.SetIcon(Assets.ShipIcon(f, c));
            b.Paint();
            b.Pressed += () => Callable.From(() =>
            {
                race = f;
                ShowShip(c);
                Rebuild();
            }).CallDeferred();
            col.AddChild(b);
        }
        if (Factions.Trait(f).Building is BuildableType type)
        {
            var building = Buildables.Defs[type];
            var row = Row(12);
            row.AddChild(Ignore(new TextureRect { Texture = Assets.BuildingIcon(f, type, 1 + (building.Tiers?.Count ?? 0)), StretchMode = TextureRect.StretchModeEnum.KeepCentered, CustomMinimumSize = new Vector2(56, 56) }));
            var lines = Column(2);
            lines.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            lines.AddChild(Text(building.Name, Palette.Text, 16));
            lines.AddChild(Para(Names.BuildingRole(type), Palette.Muted));
            lines.AddChild(Para($"{N(building.Cost)} cr, {N(building.BuildTime)} s, station niveau {building.MinStationLevel}", Palette.Muted));
            lines.AddChild(Para(Hud.BuildingFigures(building, f).Trim(), Palette.Muted));
            row.AddChild(lines);
            col.AddChild(row);
        }
        if (col.GetChildCount() > 0) Section("Exclusivité", col);
        else col.Free();
    }

    /// <summary>
    /// A ship as the battle draws it (BattleScreen.CreateView, --start=gallery): its hull's layers
    /// in its race's colors, and over them each of its parts on its slot, bow to the right.
    /// </summary>
    sealed partial class ShipPicture : Control
    {
        /// <summary>Screen pixels a world unit takes at most: a scout stays a scout, not a smear.</summary>
        const double MostScale = 3.5;
        readonly Faction race;
        readonly ShipClass cls;

        public ShipPicture(Faction race, ShipClass cls)
        {
            this.race = race;
            this.cls = cls;
            CustomMinimumSize = PictureSize;
            MouseFilter = MouseFilterEnum.Ignore;
            ClipContents = true;
            var smooth = Assets.Filter(Look.Layers[0].Key);
            Resized += () => TextureFilter = PixelScale() < 1 && smooth == TextureFilterEnum.Nearest ? TextureFilterEnum.Linear : smooth;
        }

        Look Look => Assets.ShipLook(race, cls);

        /// <summary>Screen pixels per world unit: the hull's length fits the width, its girth the height.</summary>
        double PixelScale()
        {
            var def = Ships.Defs[cls];
            var length = 2 * def.Radius * Math.Max(1, Look.Layers.Max(l => l.Size));
            var girth = def.Beam > 0 ? 3.2 * def.Beam : length;
            return Math.Min(MostScale, Math.Min((Size.X - 20) / length, (Size.Y - 16) / girth));
        }

        public override void _Draw()
        {
            DrawStyleBox(UiTheme.Box(Palette.Bg with { A = 0.55f }, Palette.Line), new Rect2(Vector2.Zero, Size));
            ShipArt.Draw(this, race, cls, Size / 2, PixelScale());
        }
    }
}
