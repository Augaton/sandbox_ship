// Ghosts in the planet panel (Galaxies, GalaxyGhosts.cs): under "Ta flotte", a detachment of stealth cruisers shows how much autonomy it
// has left and, on an enemy planet, the missions it can carry out with the risk of each, or the one under way and how far along; an
// own planet has the button that sweeps it. The notes of what ghosts left on a planet, and the alerts their events give, are here too.
using Godot;
using SandboxShip.Core;
using SandboxShip.Sim;
using SandboxShip.Ui;

namespace SandboxShip.Campaign;

public partial class GalaxyHud
{
    /// <summary>The live lines of the ghosts shown: the fleet, its autonomy line, and its mission or risk line.</summary>
    readonly List<(int Fleet, Label Autonomy, Label Status)> ghostLines = [];
    Button? sweepButton;

    /// <summary>A stretch of galaxy time in steps (a ghost's unit of stay): at least one.</summary>
    static string Steps(double seconds) => Count(Math.Max(1, (int)Math.Ceiling(seconds / Galaxies.GhostBeat - 1e-9)));

    /// <summary>"1 pas", "3 pas": "1 pas" apart, its English has no plural.</summary>
    static string Count(int n) => n == 1 ? "1 pas" : $"{n} pas";

    /// <summary>What a mission is called on its button, and in the log.</summary>
    static string MissionName(GhostMission m) => m switch
    {
        GhostMission.Spy => "Espionner",
        GhostMission.SabotageProduction => "Saboter la production",
        GhostMission.SabotageShields => "Saboter les boucliers",
        GhostMission.Plunder => "Piller le trésor",
        GhostMission.Ambush => "Embuscade",
        _ => "Aucune",
    };

    static string MissionTip(GhostMission m) => m switch
    {
        GhostMission.Spy => $"La planète, sa garnison et sa station te sont connues pendant {Steps(Galaxies.IntelTime)} après la mission, même une fois le détachement reparti.",
        GhostMission.SabotageProduction => $"La planète ne construit plus rien pendant {Steps(Galaxies.HaltTime)} : ni file de vaisseaux ni bâtiments.",
        GhostMission.SabotageShields => $"Les boucliers de la station et des plateformes démarrent une bataille à {HudKit.Percent(1 - Galaxies.WeakenShare)} pendant {Steps(Galaxies.WeakenTime)} : prépare une attaque.",
        GhostMission.Plunder => "Une minute du revenu de la planète passe de la caisse de son propriétaire à la tienne, pas plus que ce qu'il a.",
        GhostMission.Ambush => $"Le détachement se montre et tire le premier : les boucliers des défenseurs démarrent à {HudKit.Percent(1 - Galaxies.SurpriseShare)}. La bataille est lancée aussitôt, sans retraite.",
        _ => "",
    };

    /// <summary>
    /// The ghosts the player has docked at the planet shown: what they are, their autonomy and, on an enemy planet, their missions.
    /// A ghost sees nothing of its own, so this is shown for a planet the player does not know too.
    /// </summary>
    void RenderGhosts(Planet p)
    {
        var g = G;
        var player = Player;
        foreach (var f in Galaxies.FleetsAt(g, p.Id, player).Where(x => x.IsGhost && !x.Revealed))
        {
            var id = f.Id;
            var tag = Text("", Palette.Muted, 12);
            body.AddChild(H3("Détachement furtif", tag));
            body.AddChild(Text("Invisible pour l'ennemi, sur la carte comme en route. Chez toi il se bat comme une flotte ordinaire ; ailleurs il se cache et ne défend rien.", Palette.Muted, 13, wrap: true));
            var autonomy = Text("", wrap: true);
            var status = Text("", wrap: true);
            body.AddChild(autonomy);
            body.AddChild(status);
            ghostLines.Add((id, autonomy, status));
            if (Galaxies.HostileGround(g, p, player) && f.At == p.Id)
            {
                if (f.Mission is not (GhostMission.None or GhostMission.Ambush))
                {
                    var stop = Btn("Annuler la mission", () => Order(id, GhostMission.None));
                    stop.TooltipText = "Le détachement reste là sans rien faire, au risque du temps passé.";
                    body.AddChild(stop);
                }
                else
                {
                    body.AddChild(Text("Missions : durée et risque de repérage à chaque pas", Palette.Muted, 13, wrap: true));
                    foreach (var m in new[] { GhostMission.Spy, GhostMission.SabotageProduction, GhostMission.SabotageShields, GhostMission.Plunder })
                    {
                        // The mission's name over its length and its risk at the next roll, which the live lines keep up to date.
                        var mission = m;
                        var b = new LabelButton { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MinSize = new Vector2(0, 46) };
                        b.Add(MissionName(m), Palette.Text, 14);
                        b.Add("", Palette.Accent, 12);
                        HudKit.OnPress(b, () => Order(id, mission));
                        b.TooltipText = MissionTip(m);
                        b.AccessibilityName = MissionName(m);
                        b.SetMeta("mission", (int)m);
                        body.AddChild(b);
                    }
                    var ambush = Btn("Embuscade : attaquer aussitôt", () => Order(id, GhostMission.Ambush));
                    ambush.TooltipText = MissionTip(GhostMission.Ambush);
                    ambush.AccessibilityName = MissionName(GhostMission.Ambush);
                    HudKit.Outline(ambush, Palette.Danger);
                    body.AddChild(ambush);
                }
            }
            else
            {
                body.AddChild(Text("Hors du territoire d'un camp en guerre avec toi : aucun risque d'être repéré, aucune mission.", Palette.Muted, 13, wrap: true));
            }
        }
        UpdateGhosts(p);
    }

    void Order(int fleet, GhostMission mission)
    {
        var r = scene.Sink.Send(new GalaxyCommand.Mission(fleet, mission));
        if (!r.Ok) Toast(r.Reason);
        RefreshSoon();
    }

    /// <summary>The lines of the ghosts shown, and the sweep button, brought up to date.</summary>
    void UpdateGhosts(Planet? p)
    {
        var g = G;
        for (var i = ghostLines.Count - 1; i >= 0; i--)
        {
            var (id, autonomy, status) = ghostLines[i];
            if (!IsInstanceValid(autonomy) || !IsInstanceValid(status) || !g.Fleets.TryGetValue(id, out var f)) continue;
            var left = Galaxies.AutonomyLeft(g, f);
            autonomy.Text = left >= Galaxies.GhostAutonomy ? $"Autonomie pleine : {Steps(Galaxies.GhostAutonomy)}" : $"Autonomie : encore {Steps(left)} sur {Steps(Galaxies.GhostAutonomy)}, puis il rentre seul";
            HudKit.Paint(autonomy, left < 2 * Galaxies.GhostBeat ? Palette.Danger : Palette.Text);
            if (p is null || f.At != p.Id || !Galaxies.HostileGround(g, p, Player))
            {
                status.Text = "";
                continue;
            }
            var presence = Galaxies.Presence(f, g.Time);
            var risk = Galaxies.NextRisk(g, f, f.Mission);
            var step = presence < 1 ? "Premier pas sur la planète : sans risque." : $"Repérage au prochain pas : {HudKit.Percent(risk)} (détection {f.Detection}, {Count(presence)} ici).";
            status.Text = f.Mission is GhostMission.None or GhostMission.Ambush
                ? step
                : $"{MissionName(f.Mission)} : encore {Steps(Galaxies.MissionLeft(g, f))}. {step}";
            HudKit.Paint(status, risk >= 0.5 ? Palette.Danger : Palette.Text);
        }
        if (sweepButton is { } sweep && IsInstanceValid(sweep)) sweep.Disabled = G.Factions[Player].Credits < Galaxies.SweepCost;
        foreach (var b in body.GetChildren().OfType<LabelButton>().Where(b => b.HasMeta("mission")))
        {
            if (!IsInstanceValid(b)) continue;
            var m = (GhostMission)(int)b.GetMeta("mission");
            var f = ghostLines.Count > 0 && g.Fleets.TryGetValue(ghostLines[0].Fleet, out var first) ? first : null;
            if (f is null) continue;
            b.Line(1).Text = $"{Steps(Galaxies.MissionTime(m))} · repérage {HudKit.Percent(Galaxies.NextRisk(g, f, m))}";
        }
    }

    /// <summary>On a planet of the player's: the button of the sweep.</summary>
    void RenderSweep(Planet p)
    {
        var id = p.Id;
        sweepButton = Btn($"Balayer la planète · {N(Galaxies.SweepCost)} cr", () =>
        {
            var r = scene.Sink.Send(new GalaxyCommand.Sweep(id));
            if (!r.Ok) Toast(r.Reason);
            RefreshSoon();
        });
        sweepButton.TooltipText = "Fouille la planète : tout détachement furtif ennemi qui s'y cache est démasqué à coup sûr, et le combat s'engage. "
            + "Le balayage se paie même s'il ne trouve rien.";
        sweepButton.AccessibilityName = "Balayer la planète";
        body.AddChild(sweepButton);
    }

    /// <summary>What ghosts left on the planet shown, as the player may know it: its production halted, a spy's knowledge, shields weakened.</summary>
    void RenderGhostNotes(Planet p)
    {
        var g = G;
        var player = Player;
        foreach (var s in g.Sabotages.Where(s => s.Planet == p.Id))
        {
            var left = s.Until - g.Time;
            if (s.Kind == SabotageKind.Production && p.Owner is Side o && Galaxies.Allies(g, o, player))
                body.AddChild(Notice("Production sabotée", $"Rien ne se construit ici pendant {Steps(left)} encore.", Palette.Danger));
            else if (s.Kind == SabotageKind.Production && Galaxies.Allies(g, s.By, player))
                body.AddChild(Notice("Production sabotée", $"Ton détachement a arrêté la production ici pour {Steps(left)} encore.", Palette.Accent));
            else if (s.Kind == SabotageKind.Shields && Galaxies.Allies(g, s.By, player))
                body.AddChild(Notice("Boucliers affaiblis", $"Une bataille ici commence avec {HudKit.Percent(1 - Galaxies.WeakenShare)} des boucliers de la station et des plateformes, pendant {Steps(left)} encore.", Palette.Accent));
            else if (s.Kind == SabotageKind.Intel && Galaxies.Allies(g, s.By, player))
                body.AddChild(Notice("Renseignement", $"Cette planète te reste connue grâce à ton espion, {Steps(left)} encore.", Palette.Accent));
        }
    }

    /// <summary>What a stretch of the panel's ghost state looks like, so that the panel is made again when it changes.</summary>
    string GhostSignature(Planet p)
    {
        var g = G;
        var marks = string.Join(",", g.Sabotages.Where(s => s.Planet == p.Id).Select(s => $"{s.Kind}{s.By}{Math.Ceiling((s.Until - g.Time) / Galaxies.GhostBeat)}"));
        var fleets = string.Join(",", Galaxies.FleetsAt(g, p.Id, Player).Where(f => f.IsGhost).Select(f => $"{f.Id}{f.Mission}{f.Revealed}"));
        return $"{marks}/{fleets}/{Galaxies.HostileGround(g, p, Player)}";
    }

    /// <summary>The news ghosts make, for whom it concerns: the player's own detachments, and its planets.</summary>
    void GhostEvent(GalaxyEvent ev)
    {
        var g = G;
        var player = Player;
        switch (ev)
        {
            case GhostSpotted s when s.Intruder == player:
                Alert($"{g.Planets[s.PlanetId].Name} : ton détachement est repéré{(s.Swept ? " par un balayage" : "")}, le combat s'engage sans retraite", s.PlanetId);
                break;
            case GhostSpotted s when s.Owner == player:
                Alert($"{g.Planets[s.PlanetId].Name} : intrus repéré{(s.Swept ? " par ton balayage" : "")}, un détachement furtif de {NameOf(s.Intruder)}", s.PlanetId);
                break;
            case GhostMissionDone d when d.Side == player:
                var name = g.Planets[d.PlanetId].Name;
                switch (d.Mission)
                {
                    case GhostMission.Spy: Notify($"{name} : espionnage terminé, la planète t'est connue pour {Steps(Galaxies.IntelTime)}", d.PlanetId); break;
                    case GhostMission.SabotageProduction: Notify($"{name} : production sabotée pour {Steps(Galaxies.HaltTime)}", d.PlanetId); break;
                    case GhostMission.SabotageShields: Notify($"{name} : boucliers affaiblis pour {Steps(Galaxies.WeakenTime)}, l'attaque peut venir", d.PlanetId); break;
                    case GhostMission.Plunder: Notify($"{name} : pillage réussi, +{N(Js.Round(d.Credits))} cr", d.PlanetId); break;
                }
                Sfx.Play(Sound.Built);
                break;
            case PlanetSabotaged s when s.Owner == player && s.Mission == GhostMission.Plunder:
                Alert($"{g.Planets[s.PlanetId].Name} pillée en secret : {N(Js.Round(s.Credits))} cr perdus", s.PlanetId);
                break;
            case PlanetSabotaged s when s.Owner == player:
                Alert($"{g.Planets[s.PlanetId].Name} : production sabotée par un intrus, rien ne se construit pendant {Steps(Galaxies.HaltTime)}", s.PlanetId);
                break;
            case GhostRecalled c when c.Side == player:
                Notify($"Autonomie épuisée : le détachement de {g.Planets[c.PlanetId].Name} rentre", c.PlanetId);
                break;
            case GhostSwept w when w.Side == player:
                Notify(w.Found == 0 ? $"Balayage de {g.Planets[w.PlanetId].Name} : rien trouvé" : $"Balayage de {g.Planets[w.PlanetId].Name} : {w.Found} intrus démasqué{(w.Found > 1 ? "s" : "")}", w.PlanetId);
                break;
        }
    }
}
