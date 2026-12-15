// The antique researches in the galaxy screen: a ruin's part of the planet panel (probe, dig), the Institute's screen
// (fragments, studies, weapons, the mistrust earned), what the events tell, and the institute's picture.
using Godot;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;
using SandboxShip.Ui;

namespace SandboxShip.Campaign;

public partial class GalaxyHud
{
    static Texture2D? instituteIcon;
    Label? probeLabel, digLabel;
    Button? probeButton, digButton;

    /// <summary>The institute screen's content, rebuilt when what it shows changes; null when it is not open.</summary>
    VBoxContainer? instituteHost;
    string instituteSig = "";
    Label? studyLabel, chargeLabel;

    /// <summary>
    /// The institute's button picture, drawn here like the academy's: a broken pillar of pale stone on a dark plate, framed in the
    /// accent colour, at the size of the buildings' pictures (Assets.IconSize).
    /// </summary>
    static Texture2D InstituteIcon()
    {
        if (instituteIcon is not null) return instituteIcon;
        const int n = Assets.IconSize;
        var gold = Palette.Accent;
        var stone = Palette.Hex(0xb9b3a0);
        var image = Image.CreateEmpty(n, n, false, Image.Format.Rgba8);
        image.Fill(Palette.Hex(0x121620));
        for (var i = 0; i < n; i++)
        {
            for (var t = 0; t < 2; t++)
            {
                image.SetPixel(i, t, gold);
                image.SetPixel(i, n - 1 - t, gold);
                image.SetPixel(t, i, gold);
                image.SetPixel(n - 1 - t, i, gold);
            }
        }
        // A broken pillar: a tall shard leaning to the right, wider at its foot.
        var mid = (n - 1) / 2;
        for (var y = 6; y < n - 6; y++)
        {
            var lean = (int)((n - 6 - y) * 0.18);
            var half = 3 + (y - 6) * 5 / (n - 12);
            for (var x = mid - half + lean; x <= mid + half + lean; x++)
            {
                var edge = x == mid - half + lean || x == mid + half + lean;
                image.SetPixel(x, y, edge ? gold : stone.Darkened(0.3f * (y - 6) / (n - 12)));
            }
        }
        return instituteIcon = ImageTexture.CreateFromImage(image);
    }

    /// <summary>"d'arme", "de coque", "de noyau": what a fragment is of.</summary>
    static string Of(Fragment kind) => kind == Fragment.Weapon ? "d'arme" : $"de {Ancients.Name(kind)}";

    /// <summary>"2 armes", "1 coque": a number of fragments.</summary>
    static string Fragments(Fragment kind, int n) => $"{n} {(n > 1 ? Ancients.Plural(kind) : Ancients.Name(kind))}";

    /// <summary>A length of time as the panels say it: seconds up to a minute and a half, then minutes.</summary>
    static string Span(double seconds) => seconds < 90 ? $"{N(Math.Ceiling(seconds))} s" : Minutes(seconds);

    // The ruins, in the planet panel.

    /// <summary>The ruins of a planet: what is known of them, the probe, and, with a fleet docked, the dig.</summary>
    void RenderSite(Planet p)
    {
        if (p.Site is not { } site) return;
        var g = G;
        var player = Player;
        var id = p.Id;
        var known = Galaxies.KnowsSite(g, player, p);
        if (site.DugBy is Side by)
        {
            body.AddChild(Text($"Fouillées par {NameOf(by)} : le fragment {Of(site.Kind)} est pris. Plus rien à y trouver.", Palette.Muted, wrap: true));
            return;
        }
        if (known)
        {
            var guard = Galaxies.GuardFor(g, player, p);
            var cut = g.Factions[player].Ancient.Has(AncientTech.Resonance) ? " (Résonance comprise)" : "";
            body.AddChild(Text($"Contient : un fragment {Of(site.Kind)}. Garde : {N(guard)} points{cut}. "
                + $"La fouille dure {Span(Ancients.DigTurns * Ancients.Turn)} : une flotte qui pèse la garde emporte le fragment, et deux si elle pèse {Ancients.DoubleGuard:0.#} fois la garde.", wrap: true));
        }
        else
        {
            body.AddChild(Text("Garde et fragment inconnus. Une sonde les révèle de loin ; sans elle, une flotte trop faible serait anéantie, héros compris.", Palette.Muted, wrap: true));
            var row = HudKit.Row(6);
            probeLabel = Text("", Palette.Accent, wrap: true);
            row.AddChild(probeLabel);
            probeButton = Btn($"Sonder ({N(Ancients.ProbeCost)} cr)", () =>
            {
                var r = scene.Sink.Send(new GalaxyCommand.ProbeRuins(id));
                if (!r.Ok) Toast(r.Reason);
                RefreshSoon();
            });
            probeButton.TooltipText = $"Envoie une sonde : {Span(Ancients.ProbeTurns * Ancients.Turn)} plus tard, la garde et le fragment de ces ruines sont connus.";
            row.AddChild(probeButton);
            body.AddChild(row);
        }
        if (Galaxies.FleetsAt(g, id, player).FirstOrDefault() is not { } fleet) return;
        var fid = fleet.Id;
        var line = HudKit.Row(6);
        digLabel = Text("", Palette.Accent, wrap: true);
        line.AddChild(digLabel);
        if (fleet.Dig is not null)
        {
            digButton = Btn("Arrêter", () =>
            {
                var r = scene.Sink.Send(new GalaxyCommand.StopDigging(fid));
                Toast(r.Ok ? "Fouille arrêtée" : r.Reason);
                RefreshSoon();
            });
            digButton.TooltipText = "Arrête la fouille : la flotte peut repartir, rien n'est emporté.";
        }
        else
        {
            digButton = Btn("Fouiller", () =>
            {
                var r = scene.Sink.Send(new GalaxyCommand.DigRuins(fid));
                if (!r.Ok) Toast(r.Reason);
                RefreshSoon();
            });
        }
        line.AddChild(digButton);
        body.AddChild(line);
        UpdateSite(p);
    }

    /// <summary>The ruins' lines kept up to date: the probe on its way, the dig under way, and whether each button can be pressed.</summary>
    void UpdateSite(Planet? p)
    {
        if (p?.Site is null) return;
        var g = G;
        var player = Player;
        if (probeLabel is not null && IsInstanceValid(probeLabel))
        {
            var probe = g.Factions[player].Ancient.Probes.Find(x => x.Planet == p.Id);
            probeLabel.Text = probe is null ? "" : $"Sonde en route : {N(Math.Ceiling(probe.Remaining))} s";
            if (probeButton is not null && IsInstanceValid(probeButton))
            {
                var can = Galaxies.CanProbe(g, player, p.Id);
                probeButton.Disabled = !can.Ok;
                if (!can.Ok) probeButton.TooltipText = can.Reason;
            }
        }
        if (digLabel is null || !IsInstanceValid(digLabel) || Galaxies.FleetsAt(g, p.Id, player).FirstOrDefault() is not { } fleet) return;
        if (fleet.Dig is { } dig)
        {
            digLabel.Text = $"Fouille : {HudKit.Percent(1 - dig.Remaining / Math.Max(dig.Total, 1))}, encore {N(Math.Ceiling(dig.Remaining))} s";
            return;
        }
        var power = Galaxies.DigPower(fleet);
        var canDig = Galaxies.CanDig(g, player, fleet.Id);
        digLabel.Text = Galaxies.KnowsSite(g, player, p) ? $"Ta flotte pèse {N(Math.Round(power, 1))} points" : $"Ta flotte pèse {N(Math.Round(power, 1))} points, contre une garde inconnue";
        if (digButton is not null && IsInstanceValid(digButton))
        {
            digButton.Disabled = !canDig.Ok;
            digButton.TooltipText = canDig.Ok ? $"Fouille pendant {Span(Ancients.DigTurns * Ancients.Turn)}, la flotte posée sur la planète, sans pouvoir en repartir." : canDig.Reason;
        }
    }

    /// <summary>What changes the ruins' lines: they are rebuilt when it does.</summary>
    string SiteSignature(Planet p) =>
        p.Site is not { } s ? $"{p.Institute}" : $"{p.Institute}:{s.DugBy}:{Galaxies.KnowsSite(G, Player, p)}:{Galaxies.Probing(G, Player, p.Id)}";

    // The institute's screen.

    /// <summary>The top bar's button, shown once the galaxy has ruins: fragments, studies and weapons.</summary>
    Button InstituteButton()
    {
        var b = Btn("Antiques", ShowInstitute);
        b.TooltipText = "Les recherches antiques : fragments, études, armes et méfiance des autres camps.";
        b.Visible = Galaxies.HasSites(G);
        return b;
    }

    void ShowInstitute()
    {
        var (panel, box) = Dialog();
        var head = HudKit.Row(12);
        head.AddChild(Heading("Recherches antiques", Player, 22));
        var gap = HudKit.Ignore(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        head.AddChild(gap);
        head.AddChild(Btn("Fermer", CloseModal));
        box.AddChild(head);
        instituteHost = HudKit.Column(10);
        instituteHost.CustomMinimumSize = new Vector2(700, 0);
        // Room for the scroll bar, which would otherwise cover the end of the lines.
        var pad = HudKit.Ignore(new MarginContainer());
        pad.AddThemeConstantOverride("margin_right", 14);
        pad.AddChild(instituteHost);
        var scroll = HudKit.Scroll(pad);
        box.AddChild(scroll);
        BuildInstitute(instituteHost);
        instituteSig = InstituteSignature();
        OpenModal(panel, () =>
        {
            instituteHost = null;
            CloseModal();
        });
        // Wrapped lines know their height once laid out: the scroll takes it then, up to what the window leaves.
        Callable.From(() =>
        {
            if (IsInstanceValid(scroll)) HudKit.Fit(scroll, root.Size.Y - 200);
        }).CallDeferred();
    }

    /// <summary>What changes the institute's screen: it is rebuilt when it does. Progress is updated in place.</summary>
    string InstituteSignature()
    {
        var g = G;
        var player = Player;
        var a = g.Factions[player].Ancient;
        var can = string.Concat(Ancients.All.Select(t => Galaxies.CanStudy(g, player, t).Ok ? '1' : '0'));
        var fire = string.Concat(Ancients.All.Where(t => Ancients.Defs[t].IsWeapon).Select(t => a.ChargeOf(t) > 0 ? '0' : '1'));
        return $"{a.Weapon}.{a.Hull}.{a.Core}|{string.Join(",", a.Done)}|{a.Study?.Tech}|{can}|{fire}|{Galaxies.HasInstitute(g, player)}|{(int)a.Mistrust}|{g.Planets.Count(x => x.Site is { DugBy: null })}";
    }

    void UpdateInstitute()
    {
        if (instituteHost is null || !IsInstanceValid(instituteHost) || modal is null)
        {
            instituteHost = null;
            return;
        }
        var sig = InstituteSignature();
        if (sig != instituteSig)
        {
            instituteSig = sig;
            foreach (var c in instituteHost.GetChildren())
            {
                instituteHost.RemoveChild(c);
                c.QueueFree();
            }
            BuildInstitute(instituteHost);
        }
        var a = G.Factions[Player].Ancient;
        if (studyLabel is not null && IsInstanceValid(studyLabel) && a.Study is { } s)
            studyLabel.Text = $"{Ancients.Defs[s.Tech].Name} : {HudKit.Percent(1 - s.Remaining / Math.Max(s.Total, 1))}, encore {Span(s.Remaining)}";
    }

    void BuildInstitute(VBoxContainer host)
    {
        var g = G;
        var player = Player;
        var a = g.Factions[player].Ancient;
        studyLabel = chargeLabel = null;
        host.AddChild(HudKit.Para("Les ruines livrent des fragments d'armes, de coques et de noyaux. Un institut, bâtiment du sol, les étudie : une étude à la fois. "
            + "Les armes antiques frappent loin, mais les autres camps s'en souviennent.", Palette.Muted, max: 680));
        // Fragments, and the mistrust earned.
        var counts = HudKit.Row(18);
        foreach (var kind in Enum.GetValues<Fragment>()) counts.AddChild(Text($"{Plural(kind)} : {a.Of(kind)}", Palette.Accent, bold: true));
        host.AddChild(counts);
        var mistrust = Text($"Méfiance des autres camps : {N(Math.Round(a.Mistrust))} / {N(Ancients.MistrustMax)}"
            + (a.Mistrust >= Ancients.Dreaded ? " : plus aucune trêve ni paix ne te sera accordée" : $" ; à {N(Ancients.Dreaded)}, plus aucune trêve ni paix"),
            a.Mistrust >= Ancients.Dreaded ? Palette.Danger : a.Mistrust > 0 ? Palette.Accent : Palette.Muted, wrap: true);
        mistrust.TooltipText = $"Chaque tir l'augmente (Lance du Premier Âge +{N(Ancients.LanceMistrust)}, Cataclysme +{N(Ancients.CataclysmMistrust)}) et elle baisse de 1 toutes les {N(Ancients.Turn)} s. "
            + "Elle entame aussi la confiance de chaque camp.";
        host.AddChild(mistrust);
        // The institute itself.
        var held = g.Planets.Find(p => p.Owner == player && p.Institute > 0);
        if (held is not null) host.AddChild(Text($"Institut : {held.Name}. Ses armes portent à {Ancients.Reach} voies.", wrap: true));
        else
        {
            host.AddChild(Notice("Pas d'institut",
                $"Bâtis-en un sur une planète à station niveau {Ancients.InstituteStation} ({N(Ancients.InstituteCost)} cr, {Span(Ancients.InstituteTime)}), onglet Bâtiments. "
                + "Un seul par camp ; sans lui, aucune étude n'avance.", Palette.Accent));
        }
        if (a.Study is not null)
        {
            studyLabel = Text("", Palette.Accent, bold: true, wrap: true);
            host.AddChild(studyLabel);
        }
        foreach (var branch in Enum.GetValues<AncientBranch>())
        {
            host.AddChild(H3(Ancients.Name(branch)));
            foreach (var def in Ancients.Of(branch)) host.AddChild(StudyRow(def, a));
        }
        // The ruins: each one known or told of, to go and look.
        var sites = g.Planets.Where(p => p.Site is not null && Galaxies.Known(g, player, p) || p.Site is not null && Galaxies.KnowsSite(g, player, p)).ToList();
        if (sites.Count == 0) return;
        host.AddChild(H3("Les ruines connues"));
        foreach (var p in sites)
        {
            var site = p.Site!;
            var known = Galaxies.KnowsSite(g, player, p);
            var what = site.DugBy is Side by ? $"fouillées par {NameOf(by)}"
                : known ? $"{Ancients.Name(site.Kind)}, garde {N(Galaxies.GuardFor(g, player, p))}"
                : "pas sondées";
            var row = HudKit.Row(8);
            var label = Text($"{p.Name} : {what}", site.DugBy is null ? null : Palette.Muted, wrap: true);
            row.AddChild(label);
            var id = p.Id;
            row.AddChild(Btn("Voir", () =>
            {
                CloseModal();
                scene.ShowPlanet(id);
            }));
            host.AddChild(row);
        }
    }

    static string Plural(Fragment kind) => char.ToUpperInvariant(Ancients.Plural(kind)[0]) + Ancients.Plural(kind)[1..];

    /// <summary>One study: its name and effect, its price (what is missing in red), and the button that starts it, or fires the weapon it gave.</summary>
    Control StudyRow(AncientDef def, AncientState a)
    {
        var g = G;
        var player = Player;
        var col = HudKit.Column(2);
        var head = HudKit.Row(8);
        head.AddChild(Text(def.Name, bold: true));
        var done = a.Has(def.Id);
        var studying = a.Study?.Tech == def.Id;
        head.AddChild(Text(done ? "étudié" : studying ? "en cours" : "", done ? Palette.Accent : Palette.Muted));
        col.AddChild(head);
        col.AddChild(HudKit.Para(def.Effect, Palette.Muted, max: 520));
        if (done && !def.IsWeapon) return Boxed(col);
        var row = HudKit.Row(8);
        if (!done)
        {
            var parts = new List<string>();
            foreach (var kind in Enum.GetValues<Fragment>())
            {
                if (def.Of(kind) > 0) parts.Add(Fragments(kind, def.Of(kind)));
            }
            parts.Add($"{N(def.Credits)} cr");
            parts.Add(Span(def.Turns * Ancients.Turn));
            var lacking = Enum.GetValues<Fragment>().Any(k => a.Of(k) < def.Of(k)) || g.Factions[player].Credits < def.Credits;
            var price = Text(string.Join(", ", parts), lacking ? Palette.Danger : Palette.Text, wrap: true);
            row.AddChild(price);
            var can = Galaxies.CanStudy(g, player, def.Id);
            var tech = def.Id;
            var go = Btn("Étudier", () =>
            {
                var r = scene.Sink.Send(new GalaxyCommand.StudyAncient(tech));
                if (!r.Ok) Toast(r.Reason);
                RefreshSoon();
            }, primary: can.Ok);
            go.Disabled = !can.Ok;
            go.TooltipText = can.Ok ? "Lance l'étude : fragments et crédits sont payés tout de suite." : can.Reason;
            row.AddChild(go);
            col.AddChild(row);
            if (!can.Ok && def.Needs is AncientTech needs && !a.Has(needs)) col.AddChild(Text($"Demande : {Ancients.Defs[needs].Name}", Palette.Muted));
            return Boxed(col);
        }
        // A weapon studied: its charge, and the button that aims it.
        var weapon = def.Id;
        var charge = a.ChargeOf(weapon);
        var recharge = weapon == AncientTech.Cataclysm ? Ancients.CataclysmRecharge : Ancients.LanceRecharge;
        var state = Text(charge > 0 ? $"Recharge : {HudKit.Percent(1 - charge / recharge)}, encore {Span(charge)}" : "Prête", charge > 0 ? Palette.Muted : Palette.Accent, wrap: true);
        row.AddChild(state);
        var fire = Btn("Tirer", () =>
        {
            CloseModal();
            scene.BeginAncient(weapon);
        }, primary: charge <= 0);
        fire.Disabled = charge > 0 || !Galaxies.HasInstitute(g, player);
        fire.TooltipText = Galaxies.HasInstitute(g, player) ? "Choisis ensuite une planète ennemie à portée de l'institut." : "Il faut un institut.";
        row.AddChild(fire);
        col.AddChild(row);
        return Boxed(col);
    }

    /// <summary>A study's lines in a thin box, to tell them apart.</summary>
    static PanelContainer Boxed(Control content)
    {
        var p = HudKit.Panel(8, 6, Palette.Line);
        p.AddChild(content);
        return p;
    }

    // Aiming a weapon: the screen asks to confirm a shot before it is sent.

    /// <summary>Asks before a weapon is fired: what it does, and what the other camps will think of it.</summary>
    public void ConfirmAncient(AncientTech weapon, int target)
    {
        var g = G;
        var def = Ancients.Defs[weapon];
        var planet = g.Planets[target];
        var can = Galaxies.CanFire(g, Player, weapon, target);
        if (!can.Ok)
        {
            Toast(can.Reason);
            return;
        }
        var add = weapon == AncientTech.Cataclysm ? Ancients.CataclysmMistrust : Ancients.LanceMistrust;
        var now = g.Factions[Player].Ancient.Mistrust;
        var after = Math.Min(Ancients.MistrustMax, now + add);
        var warn = after >= Ancients.Dreaded
            ? $"Méfiance des autres camps : de {N(Math.Round(now))} à {N(Math.Round(after))} : plus aucune trêve ni paix ne te serait accordée."
            : $"Méfiance des autres camps : de {N(Math.Round(now))} à {N(Math.Round(after))} (à {N(Ancients.Dreaded)}, plus aucune trêve).";
        Ask($"{def.Name} sur {planet.Name}", $"{def.Effect}\n{warn}", "Tirer", () =>
        {
            CloseModal();
            var r = scene.Sink.Send(new GalaxyCommand.FireAncient(weapon, target));
            if (!r.Ok) Toast(r.Reason);
            RefreshSoon();
        }, CloseModal);
    }

    // What the events tell.

    void AncientEventShown(GalaxyEvent ev)
    {
        var g = G;
        var player = Player;
        switch (ev)
        {
            case RuinsProbed r when r.Side == player:
            {
                var site = g.Planets[r.PlanetId].Site;
                Notify($"Sonde sur {PlanetName(r.PlanetId)} : {(site is null ? "ruines" : Ancients.Name(site.Kind))}, garde {N(site is null ? 0 : Galaxies.GuardFor(g, player, g.Planets[r.PlanetId]))}", r.PlanetId);
                break;
            }
            case RuinsDug d when d.Side == player:
                Notify($"Ruines de {PlanetName(d.PlanetId)} fouillées : {Fragments(d.Kind, d.Gain)}", d.PlanetId);
                Sfx.Play(Sound.Built);
                break;
            case RuinsDug d:
                Notify($"{NameOf(d.Side)} fouille les ruines de {PlanetName(d.PlanetId)}", d.PlanetId);
                break;
            case DigLost d:
                Alert($"Ta flotte a été anéantie dans les ruines de {PlanetName(d.PlanetId)} : {N(Math.Round(d.Power, 1))} points contre une garde de {N(d.Guard)}", d.PlanetId);
                break;
            case DigBeaten d:
                Notify($"Fouille de {PlanetName(d.PlanetId)} perdue : {NameOf(d.By)} a emporté les ruines avant toi", d.PlanetId);
                break;
            case StudyDone s when s.Side == player:
                Notify($"Étude terminée : {Ancients.Defs[s.Tech].Name}");
                Sfx.Play(Sound.Built);
                break;
            case StudyDone s:
                Notify($"{NameOf(s.Side)} termine une étude antique : {Ancients.Defs[s.Tech].Name}");
                break;
            case AncientFired f:
            {
                var target = g.Planets[f.Target];
                var by = NameOf(f.Side);
                var name = Ancients.Defs[f.Weapon].Name;
                if (f.Side == player) Notify($"{name} : {target.Name} frappée", target.Id);
                else if (target.Owner == player) Alert($"{target.Name} frappée par {name} des {by}", target.Id);
                else Notify($"{by} tire {name} sur {target.Name}", target.Id);
                Sfx.Play(Sound.Horn);
                scene.LanceShot(f.From, f.Target);
                break;
            }
        }
    }

    /// <summary>
    /// Checking the antique researches (--panel=site|probed|dig|institute|aim): the nearest ruin selected, as it is before a probe (`site`), after it
    /// (`probed`), with a fleet digging it (`dig`); the institute's screen with fragments, a study and some mistrust (`institute`); a weapon being aimed (`aim`).
    /// </summary>
    void DevAncients(string what)
    {
        var g = G;
        var player = Player;
        var f = g.Factions[player];
        f.Credits = Math.Max(f.Credits, 30000);
        var capital = g.Planets.First(p => p.Owner == player);
        var site = g.Planets.Where(p => p.Site is not null).OrderBy(p => Math.Abs(p.X - capital.X) + Math.Abs(p.Y - capital.Y)).First();
        var a = f.Ancient;
        if (what is "probed" or "dig") a.Known.Add(site.Id);
        if (what == "dig")
        {
            site.Site!.Guard = 6;
            (site.Owner, site.Station) = (player, 1);
            Galaxies.AddShipsAt(g, player, site.Id, new ShipCounts { [ShipClass.Frigate] = 6, [ShipClass.Bomber] = 6 });
            scene.Sink.Send(new GalaxyCommand.DigRuins(Galaxies.FleetsAt(g, site.Id, player).First().Id));
        }
        if (what is "institute" or "aim")
        {
            (capital.Institute, capital.Station) = (1, 3);
            (a.Weapon, a.Hull, a.Core) = (4, 3, 2);
            a.Done.AddRange([AncientTech.Resonance, AncientTech.FirstLance]);
            a.Study = new AncientStudy { Tech = AncientTech.SentinelPlans, Remaining = 50, Total = 80 };
            a.Mistrust = 35;
            a.LanceCharge = what == "aim" ? 0 : 70;
            foreach (var other in g.Factions.Values.Where(x => x.Id != player)) other.Ancient.Mistrust = 62;
        }
        if (what == "aim") Callable.From(() => scene.BeginAncient(AncientTech.FirstLance)).CallDeferred();
        else if (what == "institute") Callable.From(ShowInstitute).CallDeferred();
        else scene.ShowPlanet(site.Id);
    }
}
