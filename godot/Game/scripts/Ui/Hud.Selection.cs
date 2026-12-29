// The battle HUD's selection panel: what is selected, its hull, shields, parts and state,
// the buttons that act on it, and the abilities of the selected ships. Port of
// refreshSelection, describe and abilityButtons in src/ui/hud.ts.
using Godot;
using SandboxShip.Battle;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;
using static SandboxShip.Ui.HudKit;

namespace SandboxShip.Ui;

public partial class Hud
{
    /// <summary>The selected own ships' state for one ability: how many are ready, how long it still runs, the shortest wait.</summary>
    sealed record AbilityGroup(AbilityId Id, int Count, int Ready, double Active, double Wait);

    /// <summary>The panel's command buttons (classes of a mixed selection, stances, orders): a line of four fits its width.</summary>
    const int CommandFont = 15, CommandHeight = 30;

    bool Folded(List<Entity> ents) => !Settings.Current.SelectionDetails && Foldable(ents);

    bool Foldable(List<Entity> ents) => ents.Count > 0 && ents.All(e => e.Side == Player && e.Kind == EntityKind.Ship && !e.Pod) || buildPanel is not null && OwnStationSelected();

    void ToggleDetails()
    {
        Settings.Current.SelectionDetails = !Settings.Current.SelectionDetails;
        Settings.Current.Save();
        timer = 0;
    }

    HudTile FoldButton()
    {
        var b = new HudTile(Glyphs.Of(OrderGlyph.More), Palette.Muted, ToggleDetails).Sized(28, 22);
        b.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
        return b;
    }

    static void PaintFold(HudTile b, bool choose = false)
    {
        var folded = !Settings.Current.SelectionDetails;
        b.Set(new HudTile.Look("", "", 0, 0, 0, !folded || choose));
        b.TooltipText = choose ? "Choisir la doctrine d'élite" : folded ? "Montre le rang, les pièces et l'état de la sélection" : "Libère la vue : ne garde que l'essentiel";
    }

    bool selectionPointed;
    Vector2 mouse;

    public override void _Input(InputEvent ev)
    {
        if (ev is InputEventMouseMotion motion) mouse = motion.Position;
    }

    void PointSelection()
    {
        var on = selectionPanel.Visible && selectionPanel.GetGlobalRect().Grow(selectionPointed ? 24 : 0).HasPoint(mouse);
        if (on == selectionPointed) return;
        selectionPointed = on;
        timer = 0;
    }

    /// <summary>
    /// What is selected, from the top: what it is, its hull and shields, its ability (what it does and
    /// whether it is ready, the "automatic" box under it), its state, then the stances and the orders.
    /// The ability comes before the buttons that stay the same: it is the line that changes in a fight.
    /// </summary>
    void RefreshSelection()
    {
        scene.Selected.RemoveWhere(id => !World.Entities.Has(id));
        var ents = scene.Selected.Select(id => World.Entities.Get(id)!).ToList();
        List<Part> parts;
        var folded = ents.Count == 0 || Folded(ents);
        if (selectionFramed != !folded)
        {
            selectionFramed = !folded;
            selectionPanel.AddThemeStyleboxOverride("panel", folded ? new StyleBoxEmpty() : UiTheme.Cut(UiTheme.Ink, Palette.Accent.Lerp(UiTheme.Ink, 0.45f) with { A = 1 }, UiTheme.PlateCut, 8, 7));
            selectionPanel.MouseFilter = folded ? Control.MouseFilterEnum.Ignore : Control.MouseFilterEnum.Stop;
            selectionScroll.MouseFilter = selectionPanel.MouseFilter;
        }
        if (ents.Count == 0)
        {
            parts = [];
        }
        else if (ents.Count == 1 && !folded)
        {
            parts = Describe(ents[0]);
        }
        else
        {
            var counts = new List<(string Type, int N, Entity E)>();
            foreach (var e in ents)
            {
                var i = counts.FindIndex(c => c.Type == e.Type);
                // Each class shown by its best veteran: its chip wears that insignia.
                if (i >= 0) counts[i] = counts[i] with { N = counts[i].N + 1, E = e.Rank > counts[i].E.Rank ? e : counts[i].E };
                else counts.Add((e.Type, 1, e));
            }
            parts = folded ? [Chips(counts, true, Undecided(ents).Count > 0), .. FleetGauges(ents, true)]
                : [Title($"{ents.Count} unités", 0, Foldable(ents)), Chips(counts, false), .. FleetGauges(ents, false), .. (List<Part>)[.. DoctrineParts(ents), .. GroupUpgrade(ents), States(ents)]];
        }
        var groups = AbilityGroups(ents);
        Sync(selection, parts);
        Sync(detail, AbilityDetail(groups, folded));
        detail.Visible = detail.GetChildCount() > 0;
        var any = ents.Count > 0;
        if (selectionScroll.Visible != any) selectionScroll.Visible = any;
        selectionPanel.Visible = any || groupbar.Visible;
        var width = any && !folded ? DetailWidth : SideWidth;
        if (center.CustomMinimumSize.X != width) center.CustomMinimumSize = new Vector2(width, 0);
        var orders = !folded || selectionPointed ? OrderParts(ents, folded && groups.Count > 0) : [];
        Sync(commands, [.. AbilityTiles(groups, !folded), .. folded ? [] : orders]);
        Sync(extras, folded ? orders : []);
        extras.Visible = extras.GetChildCount() > 0;
        commands.Visible = commands.GetChildCount() > 0;
    }

    /// <summary>One of the panel's command buttons: smaller text, sharing its line with the others.</summary>
    static Button CommandButton(string text, Action act, string tip)
    {
        var b = Button(text, act, tip, CommandHeight);
        b.AddThemeFontSizeOverride("font_size", CommandFont);
        b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        return b;
    }

    /// <summary>
    /// For the selected own ships: their stance, four buttons on one line with the one they all have
    /// marked (dimly when only some have it); under them the patrol and guard orders, a click from their
    /// mode, with artillery among them bombarding a zone, and for one ship alone, piloting it.
    /// </summary>
    List<Part> OrderParts(List<Entity> ents, bool auto)
    {
        // A pod's are its own (PodParts): its stance stays passive, it is no ship to fly.
        var ships = ents.Where(e => e.Side == Player && e.Kind == EntityKind.Ship && !e.Launched && !e.Pod).ToList();
        if (ships.Count == 0) return [];
        var c = scene.Controls;
        // Piloting takes one ship, as its key does (Selection.TogglePilot).
        var pilot = ents.Count == 1;
        var reach = ships.Max(e => Ships.Defs[e.Cls].AreaRange);
        var bombard = reach > 0;
        var folded = Folded(ents);
        var parts = new List<Part>();
        if (!folded) parts.Add(
            new Part("stances", () =>
            {
                var flow = Flow(4);
                foreach (var s in Selection.StanceOrder)
                {
                    var stance = s;
                    flow.AddChild(CommandButton(StanceLabel(s), () => c.SetStance(stance), $"{Selection.StanceName(s)} : {StanceTip(s)}"));
                }
                return flow;
            }, n =>
            {
                for (var i = 0; i < Selection.StanceOrder.Length; i++)
                {
                    var s = Selection.StanceOrder[i];
                    Outline(n.GetChild<Button>(i), ships.All(e => e.Stance == s) ? Palette.Accent : ships.Any(e => e.Stance == s) ? Palette.Muted : null);
                }
            }));
        parts.Add(new Part($"orders{(bombard ? ":bombard" : "")}{(pilot ? ":pilot" : "")}{(folded ? ":stance" : "")}{(auto ? ":auto" : "")}", () =>
            {
                var flow = Flow(HudTile.Gap);
                void Tile(OrderGlyph glyph, Action act) => flow.AddChild(new HudTile(Glyphs.Of(glyph), Palette.Text, act));
                Tile(OrderGlyph.Attack, c.ArmAttackMove);
                Tile(OrderGlyph.Patrol, c.ArmPatrol);
                Tile(OrderGlyph.Guard, c.ArmGuard);
                Tile(OrderGlyph.Stop, c.StopSelection);
                if (bombard) Tile(OrderGlyph.Bombard, c.ArmBombard);
                if (pilot) Tile(OrderGlyph.Pilot, c.TogglePilot);
                if (folded) Tile(OrderGlyph.Defensive, c.CycleStance);
                if (auto) Tile(OrderGlyph.Auto, ToggleAutomatic);
                return flow;
            }, n =>
            {
                var i = 0;
                void Tell(string name, string key, bool armed, string tip)
                {
                    var tile = n.GetChild<HudTile>(i++);
                    var label = Bindings.Label(key);
                    tile.Set(new HudTile.Look(label, "", 0, 0, 0, armed));
                    var text = $"{Lang.T(name)} ({label})\n{Lang.T(tip)}";
                    if (tile.TooltipText != text) tile.TooltipText = text;
                }
                Tell("Attaque", Bindings.AttackMove, c.Mode is AttackMoveMode, "Clic : où aller, en engageant tout ce qui croise la route");
                Tell("Patrouille", Bindings.Patrol, c.Mode is PatrolMode, "Clic : où patrouiller ; Maj + clics : plusieurs points");
                Tell("Garder", Bindings.Guard, c.Mode is GuardMode, "Clic sur un allié à garder ou escorter");
                Tell("Stop", Bindings.Stop, false, "Arrête les vaisseaux sélectionnés et oublie leurs ordres");
                if (bombard) Tell("Bombarder", Bindings.Bombard, c.Mode is BombardMode, $"Clic : où pilonner, même dans le brouillard, jusqu'à {N(reach)} (plus loin, elle s'approche) ; plus c'est loin, moins c'est précis. Ennemis seulement");
                if (pilot) Tell("Piloter", Bindings.Pilot, c.PilotId is not null, $"Piloter le vaisseau sélectionné : {Bindings.Movement()} ou flèches, clic gauche pour tirer");
                if (!folded) return;
                var stance = ships[0].Stance;
                n.GetChild<HudTile>(i).Show(Glyphs.Of(stance switch { Stance.Aggressive => OrderGlyph.Aggressive, Stance.Hold => OrderGlyph.Hold, Stance.Passive => OrderGlyph.Passive, _ => OrderGlyph.Defensive }));
                Tell($"Posture : {Selection.StanceName(stance)}", Bindings.Stance, false, StanceTip(stance));
                if (auto) TellAuto(n.GetChild<HudTile>(i));
            }));
        return parts;
    }

    static Color HullColor(double share) => share > 0.6 ? Palette.Ok : share > 0.3 ? Palette.Accent : Palette.Danger;

    static List<Part> FleetGauges(List<Entity> ents, bool folded)
    {
        double hull = 0, maxHull = 0, shield = 0, maxShield = 0;
        foreach (var e in ents)
        {
            hull += Math.Max(0, e.Hull);
            maxHull += e.MaxHull;
            shield += e.Shield;
            maxShield += e.MaxShield;
        }
        if (maxHull <= 0) return [];
        if (folded) return [GapPart(3), GaugePair(maxShield > 0 ? shield / maxShield : null, hull / maxHull)];
        var parts = new List<Part> { GapPart(6) };
        if (maxShield > 0) parts.Add(GaugePart(ents.Count > 1 ? "Boucliers" : "Bouclier", Math.Floor(shield), Js.Round(maxShield), Palette.Shield));
        parts.Add(GaugePart(ents.Count > 1 ? "Coques" : "Coque", Math.Ceiling(hull), Js.Round(maxHull), HullColor(hull / maxHull)));
        parts.Add(GapPart(2));
        return parts;
    }

    static Part GaugePair(double? shield, double hull)
    {
        var tip = (shield is double s ? $"{Lang.T("Bouclier")} : {Percent(s)}\n" : "") + $"{Lang.T("Coque")} : {Percent(hull)}";
        var tone = HullColor(hull);
        return new Part($"pair:{shield is not null}:{tone.ToHtml()}", () =>
        {
            var row = Row(4);
            row.MouseFilter = Control.MouseFilterEnum.Pass;
            row.CustomMinimumSize = new Vector2(172, 0);
            row.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
            if (shield is not null) row.Add(Bar(Palette.Shield, 5)).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            row.Add(Bar(tone, 5)).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            return row;
        }, n =>
        {
            if (shield is double share) n.GetChild<ProgressBar>(0).Value = share;
            n.GetChild<ProgressBar>(n.GetChildCount() - 1).Value = hull;
            if (n.TooltipText != tip) n.TooltipText = tip;
        });
    }

    /// <summary>A stance on its button: "Tenir" for holding the position, the full name in its tip, so that the four share a line.</summary>
    static string StanceLabel(Stance s) => s == Stance.Hold ? "Tenir" : Selection.StanceName(s);

    static string StanceTip(Stance s) => s switch
    {
        Stance.Aggressive => "Va chercher l'ennemi de loin et le poursuit. Part se faire réparer sous 30 % de coque",
        Stance.Hold => "Ne bouge pas : tire sur ce qui passe à portée, même très abîmé",
        Stance.Passive => "Ne tire pas, sauf ordre d'attaque : pour les éclaireurs. Part se faire réparer sous 30 % de coque",
        _ => "Riposte, puis revient à son poste. Part se faire réparer sous 30 % de coque",
    };

    /// <summary>The panel's title, a veteran's insignia right after it (none below rank 1).</summary>
    Part Title(string text, int rank = 0, bool fold = false) => new(fold ? "title:fold" : "title", () =>
    {
        var m = Ignore(new MarginContainer());
        var row = Row(8);
        row.AddChild(Text("", size: 15, bold: true, wrap: true));
        row.AddChild(new InsigniaIcon(0, 20));
        if (fold)
        {
            row.AddChild(Ignore(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }));
            row.AddChild(FoldButton());
        }
        m.AddChild(row);
        return m;
    }, n =>
    {
        var row = n.GetChild(0);
        var label = row.GetChild<Label>(0);
        label.Text = text;
        // As wide as its text, wrapped past the panel's width less the insignia's: the insignia stays beside it.
        var width = Bold.GetStringSize(label.Tr(text), HorizontalAlignment.Left, -1, 15).X + 2;
        var room = (selection.Size.X > 0 ? selection.Size.X : SideWidth - 20) - (fold ? 76 : 28);
        label.CustomMinimumSize = new Vector2(Math.Min(width, room), 0);
        row.GetChild<InsigniaIcon>(1).Rank = rank;
        if (fold) PaintFold(row.GetChild<HudTile>(3));
    });

    /// <summary>One button per class in a mixed selection, the insignia of its best veteran in its corner: a click keeps only that class.</summary>
    Part Chips(List<(string Type, int N, Entity E)> counts, bool fold, bool choose = false) => new($"chips:{fold}:" + string.Join(",", counts.Select(c => c.Type)), () =>
    {
        var row = Row(HudTile.Gap);
        var flow = row.Add(Flow(HudTile.Gap));
        flow.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        if (fold) flow.CustomMinimumSize = new Vector2(Math.Min(counts.Count * (HudTile.Side + HudTile.Gap) - HudTile.Gap, SideWidth - 32), 0);
        if (fold) flow.SizeFlagsHorizontal = Control.SizeFlags.Fill;
        if (fold) row.AddChild(FoldButton());
        foreach (var (type, _, e) in counts)
        {
            void Keep() => scene.Selected.RemoveWhere(id => World.Entities.Get(id)?.Type != type);
            if (e.Kind == EntityKind.Ship && Assets.ShipIcon(e.Race, e.Cls) is { } icon)
            {
                var tile = flow.Add(new HudTile(icon, Keep));
                tile.TooltipText = $"Garder seulement : {Names.EntityName(e)}";
                tile.AddChild(new InsigniaIcon(0, 14) { Position = new Vector2(1, 1), Size = new Vector2(14, 14) });
                continue;
            }
            var b = new LabelButton(false, 6, 2) { MinSize = new Vector2(0, CommandHeight), TooltipText = $"Garder seulement : {Names.EntityName(e)}" };
            b.Add("", Palette.Text, CommandFont);
            b.Pressed += Keep;
            flow.AddChild(b);
        }
        return row;
    }, n =>
    {
        var flow = n.GetChild(0);
        for (var i = 0; i < counts.Count; i++)
        {
            if (flow.GetChild(i) is HudTile tile)
            {
                tile.Set(new HudTile.Look("", $"×{counts[i].N}", 0, 0, 0, false));
                tile.GetChild<InsigniaIcon>(0).Rank = counts[i].E.Rank;
            }
            else flow.GetChild<LabelButton>(i).Line(0).Text = counts[i].N > 1 ? $"{counts[i].N}× {Names.EntityName(counts[i].E)}" : Names.EntityName(counts[i].E);
        }
        if (fold) PaintFold(n.GetChild<HudTile>(1), choose);
    });

    /// <summary>What an own ship is doing, in its panel and its tip: ramming, or falling back to be repaired, comes first, whatever its order.</summary>
    static string Doing(Entity e) => e.Ramming ? "Éperonne l'ennemi" : e.Mending ? "Repli pour réparation" : e.Order is { } o ? OrderName(o.Type) : e.TargetId is not null ? "Au combat" : "Inactif";

    /// <summary>Several ships selected: how many are on their way, fighting, falling back and idle. Each its own label, none when zero.</summary>
    Part States(List<Entity> ents) => new("states", () =>
    {
        var flow = Flow(12);
        for (var i = 0; i < 4; i++) flow.AddChild(Text("", Palette.Muted, 13));
        return flow;
    }, n =>
    {
        var ships = ents.Where(e => e.Side == Player && e.Kind == EntityKind.Ship && !e.Launched).ToList();
        // Shelling a spot is fighting, from wherever it is.
        var (back, fight) = (ships.Count(e => e.Mending), ships.Count(e => !e.Mending && (e.TargetId is not null || e.Order?.Type is OrderType.Attack or OrderType.Bombard)));
        var way = ships.Count(e => !e.Mending && e.TargetId is null && e.Order is { Type: not (OrderType.Attack or OrderType.Bombard) });
        void Show(int i, string text, int count)
        {
            var label = n.GetChild<Label>(i);
            label.Visible = count > 0;
            label.Text = text;
        }
        Show(0, $"En route : {way}", way);
        Show(1, $"Au combat : {fight}", fight);
        Show(2, $"En repli : {back}", back);
        Show(3, $"Inactifs : {ships.Count - way - fight - back}", ships.Count - way - fight - back);
    });

    /// <summary>
    /// Several of one's buildings selected: their next levels at once, in the selection's order
    /// while the credits last (Structures.UpgradeMany), the station's among them. The button says
    /// how many the credits pay for, of how many could go.
    /// </summary>
    List<Part> GroupUpgrade(List<Entity> ents)
    {
        var ids = ents.Where(e => e.Side == Player && e.Kind == EntityKind.Structure).Select(e => e.Id).ToArray();
        if (ids.Length < 2) return [];
        var (ready, paid, cost) = Structures.PlanUpgrades(World, Player, ids);
        if (ready == 0) return [];
        var text = paid == ready ? $"Améliorer la sélection : {ready} bâtiments ({N(cost)} cr)" : $"Améliorer {paid} sur {ready} ({N(cost)} cr)";
        return [ActionPart("upgrade-all", text, () =>
        {
            var r = scene.Sink.Send(new Command.UpgradeStructures(ids));
            Report(r);
            if (r.Ok && paid < ready) Toast($"{paid} sur {ready} améliorés : crédits insuffisants pour les autres");
        }, paid == 0 ? "Crédits insuffisants" : null)];
    }

    /// <summary>A button of the panel, as wide as its text; wrapped when the panel is narrower.</summary>
    Part ActionPart(string key, string text, Action act, string? refused = null, string tip = "") => new(key, () => Button("", act), n =>
    {
        var b = (Button)n;
        b.Text = text;
        b.Disabled = refused is not null;
        b.TooltipText = tip != "" ? tip : refused ?? "";
        var width = b.GetThemeFont("font").GetStringSize(text, HorizontalAlignment.Left, -1, b.GetThemeFontSize("font_size")).X + 18;
        var wrap = selection.Size.X > 0 && width > selection.Size.X;
        b.AutowrapMode = wrap ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off;
        b.SizeFlagsHorizontal = wrap ? Control.SizeFlags.Fill : Control.SizeFlags.ShrinkBegin;
    });

    /// <summary>One entity: what it is, its hull and shields, then `abilities` (its own, AbilityParts), then the rest of its state.</summary>
    List<Part> Describe(Entity e)
    {
        if (e.Pod) return PodParts(e);
        var own = e.Side == Player;
        var lines = new List<Part> { Title(Names.EntityName(e), e.Kind == EntityKind.Ship ? e.Rank : 0, Foldable([e])) };
        if (e.Hero is HeroId hero) lines.Add(TextPart($"{Heroes.Defs[hero].Title}, {Heroes.Defs[hero].Description}", Palette.Muted));
        lines.Add(TextPart(Factions.Defs[e.Race].Name + (own ? "" : $" ({Relation(e)})"), Palette.Muted));
        lines.Add(GapPart(4));
        if (e.MaxShield > 0) lines.Add(GaugePart("Bouclier", Math.Floor(e.Shield), Js.Round(e.MaxShield), Palette.Shield));
        lines.Add(GaugePart("Coque", Math.Ceiling(e.Hull), Js.Round(e.MaxHull), HullColor(e.Hull / e.MaxHull)));
        lines.Add(GapPart(2));
        if (!own)
        {
            foreach (var a in e.Abilities) lines.Add(TextPart($"Capacité : {Abilities.Defs[a.Id].Name}. {Abilities.Defs[a.Id].Description}", Palette.Muted));
        }
        if (e.Build < 1) lines.Add(TextPart($"En construction : {Percent(e.Build)}"));
        if (e.Kind == EntityKind.Ship && (e.Rank > 0 || own && e.Xp > 0)) lines.AddRange(RankParts(e, own));
        lines.AddRange(DoctrineParts([e]));
        if (e.Type == "station")
        {
            lines.Add(TextPart($"Niveau {e.Level}, {Worlds.ChildrenOf(World, e.Id).Count} points d'attache"));
            // Its doctrine shows to all, the enemy's too: its part on the station says it as well.
            if (World.Factions.TryGetValue(e.Side, out var side) && side.Doctrine != StationDoctrine.None)
                lines.Add(TextPart($"Doctrine : {StationDoctrines.Defs[side.Doctrine].Name}", Palette.Accent));
            if (own) lines.Add(TextPart("Clic droit : point de ralliement", Palette.Muted));
        }
        var tiers = e.Kind == EntityKind.Structure && Ids.IsBuildable(e.Type, out var type) ? Buildables.Defs[type].Tiers : null;
        if (tiers is not null)
        {
            lines.Add(TextPart($"Niveau {e.Level} / {tiers.Count + 1}"));
            var work = own && World.Factions.TryGetValue(Player, out var mine) ? mine.BuildQueue.Find(q => q.Kind == QueueKind.Tier && q.TargetId == e.Id) : null;
            if (work is not null)
            {
                // Its next level on the way, alongside every other building work.
                lines.Add(TextPart($"Niveau {e.Level + 1} dans {Math.Ceiling(work.Remaining)} s"));
                lines.Add(BarPart(1 - work.Remaining / work.Total, Palette.Accent));
            }
            else if (own && e.Level <= tiers.Count)
            {
                var r = Structures.CanUpgradeStructure(World, Player, e.Id);
                var id = e.Id;
                var preview = LevelPreviews.Tier(World, e);
                lines.Add(ActionPart($"tier:{id}", $"Améliorer au niveau {e.Level + 1} ({N(Structures.TierCost(World, e, tiers[e.Level - 1]))} cr)",
                    () => Report(scene.Sink.Send(new Command.UpgradeStructure(id))), r.Ok ? null : r.Reason,
                    preview is not null ? PreviewText(Lang.T($"Niveau {preview.Level}"), preview) : ""));
                if (!r.Ok) lines.Add(TextPart(r.Reason, Palette.Muted));
                // What the level brings, before and after.
                if (preview is not null) lines.Add(TextPart(GainsLine(preview), Palette.Muted));
            }
        }
        if (e.Hangar is { } hangar) lines.Add(TextPart($"Appareils lancés : {hangar.Launched.Count} / {hangar.Def.Cap}"));
        if (e.Income > 0) lines.Add(TextPart($"Revenu : +{N(e.Income)} cr/s"));
        if (e.Kind == EntityKind.Hardpoint && World.Entities.Get(e.ParentId) is { } parent)
        {
            lines.Add(TextPart($"Sur : {Names.EntityName(parent)}", Palette.Muted));
        }
        var slots = e.Kind == EntityKind.Ship ? Ships.Defs[e.Cls].Hardpoints : null;
        if (slots is not null)
        {
            var parts = Worlds.ChildrenOf(World, e.Id);
            var turrets = parts.Count(p => p.Weapons.Count > 0);
            var maxTurrets = slots.Count(s => s.Role is HardpointRole.Turret or HardpointRole.HeavyTurret);
            // "Tourelles 3 / 3, réacteurs 2 / 2": the panel's width on one line.
            var status = new List<string> { $"Tourelles {turrets} / {maxTurrets}" };
            if (e.MaxEngines > 0) status.Add($"réacteurs {e.Engines} / {e.MaxEngines}");
            lines.Add(TextPart(string.Join(", ", status)));
            if (Arms.AbilityOf(e.Race, e.Cls) is AbilityId arm)
                lines.Add(TextPart(parts.Any(p => p.Type == Arms.Part) ? $"Atout : {Abilities.Defs[arm].Name}" : "Atout détruit", parts.Any(p => p.Type == Arms.Part) ? null : Palette.Danger));
            if (e.ShieldGens == 0) lines.Add(TextPart("Générateur de bouclier détruit"));
        }
        var fx = e.Effects;
        var states = new List<string>();
        if (fx.Marked > 0) states.Add($"marqué {N(Math.Ceiling(fx.Marked))} s");
        if (fx.Stunned > 0) states.Add($"paralysé {N(Math.Ceiling(fx.Stunned))} s");
        if (fx.Corroded > 0) states.Add($"rongé {N(Math.Ceiling(fx.Corroded))} s");
        if (fx.Taunted > 0) states.Add($"provoqué {N(Math.Ceiling(fx.Taunted))} s");
        if (fx.Towed > 0) states.Add($"remorqué {N(Math.Ceiling(fx.Towed))} s");
        if (e.ShieldDown > 0) states.Add($"bouclier rompu {N(Math.Ceiling(e.ShieldDown))} s");
        if (e.Expires is double expires) states.Add($"disparaît dans {N(Math.Ceiling(expires))} s");
        if (states.Count > 0) lines.Add(TextPart(string.Join(", ", states), Palette.Danger));
        // Piloting it is a button of the orders' line (OrderParts).
        if (e.Kind == EntityKind.Ship && own) lines.Add(TextPart(e.Pilot is not null ? "Piloté" : Doing(e), Palette.Muted));
        return lines;
    }

    /// <summary>
    /// An escape pod (Rescues.cs): whose crew it carries, its hull, what it brings home, and for its
    /// own side a button for each kind of haven, a station or a carrier, greyed with why when there is none.
    /// </summary>
    List<Part> PodParts(Entity e)
    {
        var crew = Ships.Defs[e.Crew].Name;
        var lines = new List<Part>
        {
            Title(Names.EntityName(e), Veterans.MaxRank),
            TextPart($"Équipage d'élite · {crew}", Palette.Muted),
        };
        if (e.Side != Player) lines.Add(TextPart($"{Factions.Defs[e.Race].Name} ({Relation(e)})", Palette.Muted));
        lines.Add(TextPart($"Coque {N(Math.Ceiling(e.Hull))} / {N(Js.Round(e.MaxHull))}"));
        lines.Add(BarPart(e.Hull / e.MaxHull, Palette.Ok));
        lines.Add(TextPart("Rapide, sans arme", Palette.Muted, 12));
        if (e.Side != Player) return lines;
        lines.Add(GapPart(6));
        lines.Add(TextPart("Si elle rejoint une station ou un Transporteur", bold: true));
        lines.Add(TextPart($"Le prochain vaisseau de classe {crew} sortira au rang {Rescues.CrewRank}."));
        if (scene.Opts.Campaign is not null) lines.Add(TextPart($"En campagne, la flotte garde ce rang {Rescues.CrewRank} pour un vaisseau de cette classe."));
        lines.Add(TextPart("Abattue, l'expérience est perdue.", Palette.Accent));
        lines.Add(GapPart(4));
        var (station, carrier) = Rescues.Havens(World, e);
        var id = e.Id;
        void Join(Entity? haven)
        {
            if (haven is not null) Report(scene.Sink.Send(new Command.Guard([id], haven.Id)));
        }
        lines.Add(ActionPart($"pod:station:{id}", "Rejoindre la station", () => Join(Rescues.Havens(World, e).Station), station is null ? "Aucune station alliée" : null));
        lines.Add(ActionPart($"pod:carrier:{id}", "Rejoindre le Transporteur", () => Join(Rescues.Havens(World, e).Carrier), carrier is null ? "Aucun Transporteur allié" : null));
        return lines;
    }

    /// <summary>
    /// A ship's rank (Veterans.cs): its name; for the player's own, how far it is towards the next on a bar
    /// of three steps, experience being theirs to know; what its rank gives it, seen by all as the rank
    /// is, and for its own, beside it, what the next step would. Small type: the panel must still fit
    /// in half a 1280 × 800 screen with an ability, the stances and the orders.
    /// </summary>
    List<Part> RankParts(Entity e, bool own)
    {
        var next = own && e.Rank < Veterans.MaxRank ? e.Rank + 1 : 0;
        var from = e.Rank > 0 ? Veterans.Needed(e.Size, e.Rank) : 0;
        var done = next > 0 ? Math.Clamp((e.Xp - from) / (Veterans.Needed(e.Size, next) - from), 0, 1) : 1;
        var parts = new List<Part> { GapPart(4), RankLine(RankName(e.Rank), next > 0 ? $"{Percent(done)} vers {StepName(next)}" : "") };
        if (e.Doctrine != EliteDoctrine.None) parts.Add(TextPart(DoctrineLine(e.Doctrine), Palette.Accent, 12));
        if (next > 0) parts.Add(RankSteps(e.Rank, done));
        if (own && Undecided([e]).Count > 0)
        {
            var (damage, hull, regen) = Gains(e.Rank);
            parts.Add(TextPart($"Dégâts +{N(damage)} %, coque +{N(hull)} %, boucliers et réparation +{N(regen)} %", Palette.Muted, 12));
        }
        else if (e.Rank > 0) parts.Add(GainsPart(e.Rank, next));
        else if (next > 0)
        {
            var (damage, hull, regen) = Gains(next);
            parts.Add(TextPart($"{StepName(next)} : +{N(damage)} %, +{N(hull)} % et +{N(regen)} %", Palette.Muted, 12));
        }
        return parts;
    }

    /// <summary>An elite's doctrine, under its rank: "Doctrine : Canonnier · Portée +10 %".</summary>
    static string DoctrineLine(EliteDoctrine d) => $"Doctrine : {EliteDoctrines.Defs[d].Name} · {EliteDoctrines.Defs[d].Effect}";

    /// <summary>
    /// The selected own elites without a doctrine, if they are all of one family (EliteDoctrines.Of): a
    /// choice made for one is made for them all. None otherwise.
    /// </summary>
    List<Entity> Undecided(List<Entity> ents)
    {
        var elites = ents.Where(e => e.Side == Player && e.Kind == EntityKind.Ship && e.Hero is null && e.Rank >= Veterans.MaxRank
            && e.Doctrine == EliteDoctrine.None && EliteDoctrines.Of(e.Cls) is not null).ToList();
        return elites.Count > 0 && elites.All(e => EliteDoctrines.Of(e.Cls) == EliteDoctrines.Of(elites[0].Cls)) ? elites : [];
    }

    /// <summary>
    /// "Doctrine d'élite": for the selected own elites still to choose, one button for each of their
    /// family's two, its name over what it does; pressed, it is theirs for good (Command.ChooseEliteDoctrine).
    /// </summary>
    List<Part> DoctrineParts(List<Entity> ents)
    {
        var elites = Undecided(ents);
        if (elites.Count == 0) return [];
        var (offense, defense) = EliteDoctrines.Of(elites[0].Cls)!.Value;
        var ids = elites.Select(e => e.Id).ToArray();
        return
        [
            GapPart(6),
            new Part($"doctrine:{string.Join(",", ids)}", () =>
            {
                var box = Panel(10, 8, Palette.Accent);
                var col = box.Add(Column(6));
                var head = col.Add(Row(8));
                head.Add(Text("Doctrine d'élite", bold: true)).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                head.AddChild(Text(ids.Length > 1 ? $"pour les {ids.Length}, un seul choix" : "un seul choix", Palette.Muted, 12));
                foreach (var d in new[] { offense, defense })
                {
                    var def = EliteDoctrines.Defs[d];
                    var b = new LabelButton(true, 10, 4) { MinSize = new Vector2(0, 42) };
                    b.Add(def.Name, Palette.Text).AddThemeFontOverride("font", Bold);
                    b.Add(def.Effect, Palette.Muted, 12, wrap: true);
                    b.Paint();
                    var doctrine = d;
                    b.Pressed += () => Report(scene.Sink.Send(new Command.ChooseEliteDoctrine(ids, doctrine)));
                    col.AddChild(b);
                }
                col.AddChild(Text("Sans choix, il reste élite sans doctrine.", Palette.Muted, 12, wrap: true));
                return box;
            }),
            GapPart(4),
        ];
    }

    /// <summary>The rank's name, in amber, and how far towards the next at the other end of the line.</summary>
    static Part RankLine(string name, string towards) => new("rank-line", () =>
    {
        var row = Row(8);
        var left = row.Add(Text("", Palette.Accent, bold: true));
        left.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        row.AddChild(Text("", Palette.Muted, 12));
        return row;
    }, n =>
    {
        n.GetChild<Label>(0).Text = name;
        n.GetChild<Label>(1).Text = towards;
    });

    /// <summary>The experience bar in three steps (Rang 1, Rang 2, Élite): those reached full, the next as far as it is.</summary>
    static Part RankSteps(int rank, double done) => new("rank-steps", () =>
    {
        var col = Column(1);
        var bars = col.Add(Row(3));
        var names = col.Add(Row(3));
        for (var step = 1; step <= Veterans.MaxRank; step++)
        {
            bars.Add(Bar(Palette.Accent, 7)).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            var name = names.Add(Text(StepName(step), Palette.Muted, 11));
            name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            name.CustomMinimumSize = new Vector2(1, 0);
        }
        return col;
    }, n =>
    {
        var bars = n.GetChild(0);
        for (var step = 1; step <= Veterans.MaxRank; step++)
            bars.GetChild<ProgressBar>(step - 1).Value = step <= rank ? 1 : step == rank + 1 ? done : 0;
    });

    /// <summary>
    /// "Ce que lui donne son rang", then a line each: damage, hull, shields and repair; with `next`
    /// (a step to come, 0 for none), a column of what that step gives, headed by its name.
    /// </summary>
    static Part GainsPart(int rank, int next) => new($"gains:{next > 0}", () =>
    {
        var grid = Ignore(new GridContainer { Columns = next > 0 ? 3 : 2 });
        grid.AddThemeConstantOverride("h_separation", 12);
        grid.AddThemeConstantOverride("v_separation", 0);
        string[] lines = ["Ce que lui donne son rang", "Dégâts", "Coque", "Boucliers et réparation"];
        foreach (var what in lines)
        {
            var head = what == lines[0];
            grid.Add(Text(what, head ? Palette.Muted : Palette.Text, 12)).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            grid.Add(Text("", Palette.Accent, 12)).HorizontalAlignment = HorizontalAlignment.Right;
            if (next > 0) grid.Add(Text("", Palette.Muted, 12)).HorizontalAlignment = HorizontalAlignment.Right;
        }
        return grid;
    }, n =>
    {
        var cols = next > 0 ? 3 : 2;
        var (damage, hull, regen) = Gains(rank);
        double[] now = [damage, hull, regen];
        var (d2, h2, r2) = Gains(next);
        double[] then = [d2, h2, r2];
        if (next > 0) n.GetChild<Label>(2).Text = StepName(next);
        for (var i = 0; i < 3; i++)
        {
            n.GetChild<Label>((i + 1) * cols + 1).Text = $"+{N(now[i])} %";
            if (next > 0) n.GetChild<Label>((i + 1) * cols + 2).Text = $"+{N(then[i])} %";
        }
    });

    AbilityId? overTile;

    public AbilityId? PointedAbility => overTile;

    List<AbilityGroup> AbilityGroups(List<Entity> ents)
    {
        var groups = new List<AbilityGroup>();
        foreach (var e in ents)
        {
            if (e.Side != Player || e.Build < 1) continue;
            foreach (var ab in e.Abilities)
            {
                if (!ArmSystem.Usable(World, e, ab.Id)) continue;
                var i = groups.FindIndex(s => s.Id == ab.Id);
                var a = i >= 0 ? groups[i] : new AbilityGroup(ab.Id, 0, 0, 0, double.PositiveInfinity);
                a = a with
                {
                    Count = a.Count + 1, Ready = a.Ready + (ab.Cooldown == 0 ? 1 : 0), Active = Math.Max(a.Active, ab.Active),
                    Wait = ab.Cooldown > 0 ? Math.Min(a.Wait, ab.Cooldown) : a.Wait,
                };
                if (i >= 0) groups[i] = a;
                else groups.Add(a);
            }
        }
        groups.Sort((a, b) => a.Id.CompareTo(b.Id));
        return groups;
    }

    static string HowTo(AbilityDef def) => def.Target switch
    {
        AbilityTarget.Point => "Puis clic où viser, ou la même touche une deuxième fois : le vaisseau le plus proche tire. Maj + clic : encore un autre ; Ctrl + clic : tous ensemble.",
        AbilityTarget.Enemy => "Puis clic sur un ennemi, ou la même touche une deuxième fois au-dessus de lui : le vaisseau le plus proche s'en charge. Maj + clic : encore un autre ; Ctrl + clic : tous ensemble.",
        _ => def.Radius is null ? "Tous les vaisseaux sélectionnés s'en servent." : "Le vaisseau le mieux placé s'en sert. Maj : tous ensemble.",
    };

    bool ByItself(AbilityId id) => Settings.Current.AutoAbilities && (Settings.Current.ManualAbilities & Abilities.Bit(id)) == 0;

    void ToggleAutomatic()
    {
        Settings.Current.AutoAbilities = !Settings.Current.AutoAbilities;
        Settings.Current.Save();
        timer = 0;
    }

    void ToggleAuto(AbilityId id)
    {
        var s = Settings.Current;
        if (!s.AutoAbilities)
        {
            Toast("Active d'abord les capacités automatiques");
            return;
        }
        s.ManualAbilities ^= Abilities.Bit(id);
        s.Save();
        var name = Lang.T(Abilities.Defs[id].Name);
        Toast(ByItself(id) ? $"{name} : automatique" : $"{name} : à la main");
        timer = 0;
    }

    List<Part> AbilityDetail(List<AbilityGroup> groups, bool folded)
    {
        var id = scene.Controls.Mode is AbilityMode m ? m.Id : overTile;
        if (groups.Find(g => g.Id == id) is not { } a)
        {
            if (folded || groups.Count != 1) return [];
            a = groups[0];
        }
        if (folded && scene.Controls.Mode is not AbilityMode) return [];
        var def = Abilities.Defs[a.Id];
        var state = scene.Controls.Mode is AbilityMode ? "clique pour viser"
            : a.Active > 0 ? $"active encore {N(Math.Ceiling(a.Active))} s"
            : a.Ready == 0 ? $"recharge {N(Math.Ceiling(a.Wait))} s"
            : a.Count > 1 ? $"prêts : {a.Ready} sur {a.Count}" : "prête";
        return
        [
            new Part("ability-head", () =>
            {
                var row = Row(8);
                var name = row.Add(Text("", bold: true));
                name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                name.ClipText = true;
                row.AddChild(Text("", Palette.Accent, 12));
                return row;
            }, n =>
            {
                n.GetChild<Label>(0).Text = def.Name;
                n.GetChild<Label>(1).Text = state;
            }),
            .. folded ? (List<Part>)[] : [TextPart(def.Description, Palette.Muted, 12)],
        ];
    }

    List<Part> AbilityTiles(List<AbilityGroup> groups, bool auto)
    {
        if (groups.Count == 0)
        {
            overTile = null;
            return [];
        }
        if (overTile is AbilityId gone && !groups.Exists(g => g.Id == gone)) overTile = null;
        return
        [
            new Part($"abilities:{auto}:" + string.Join(",", groups.Select(a => a.Id)), () =>
            {
                var flow = Flow(HudTile.Gap);
                foreach (var a in groups)
                {
                    var id = a.Id;
                    var tile = new HudTile(Glyphs.Of(id), Palette.Hex(Abilities.Defs[id].Color), () => scene.Controls.UseAbilities(id));
                    tile.GuiInput += ev =>
                    {
                        if (ev is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }) return;
                        tile.AcceptEvent();
                        ToggleAuto(id);
                    };
                    tile.MouseEntered += () => PointAt(id);
                    tile.MouseExited += () => { if (overTile == id) PointAt(null); };
                    tile.TreeExiting += () => { if (overTile == id) overTile = null; };
                    flow.AddChild(tile);
                }
                if (auto) flow.AddChild(new HudTile(Glyphs.Of(OrderGlyph.Auto), Palette.Text, ToggleAutomatic));
                return flow;
            }, n =>
            {
                for (var i = 0; i < groups.Count; i++)
                {
                    var a = groups[i];
                    var def = Abilities.Defs[a.Id];
                    var tile = n.GetChild<HudTile>(i);
                    var wait = a.Ready > 0 ? 0 : a.Wait;
                    var length = def.Duration > 0 ? def.Duration : 1;
                    tile.Set(new HudTile.Look(
                        i < 9 ? $"{i + 1}" : "", a.Count > 1 ? $"{a.Ready}/{a.Count}" : "",
                        (int)Math.Ceiling(wait), (int)Math.Ceiling(60 * Math.Clamp(wait / def.Cooldown, 0, 1)), (int)Math.Ceiling(60 * Math.Clamp(a.Active / length, 0, 1)),
                        scene.Controls.Mode is AbilityMode m && m.Id == a.Id, Manual: !ByItself(a.Id)));
                    var tip = $"{Lang.T(def.Name)} (Alt + {i + 1})\n{Lang.T(def.Description)}\n{Lang.T(HowTo(def))}\n{Lang.T(ByItself(a.Id) ? "Automatique ; clic droit : la garder à la main." : "À la main ; clic droit : la laisser automatique.")}";
                    if (tile.TooltipText != tip) tile.TooltipText = tip;
                }
                if (auto) TellAuto(n.GetChild<HudTile>(groups.Count));
            }),
        ];
    }

    static void TellAuto(HudTile tile)
    {
        var on = Settings.Current.AutoAbilities;
        tile.Set(new HudTile.Look("", "", 0, 0, 0, on));
        var about = $"{Lang.T(on ? "Capacités automatiques" : "Capacités à la main")}\n{Lang.T("Tes vaisseaux utilisent leurs capacités seuls quand c'est utile. Clic droit sur une capacité : la garder à la main")}";
        if (tile.TooltipText != about) tile.TooltipText = about;
    }

    void PointAt(AbilityId? id)
    {
        overTile = id;
        timer = 0;
    }
}
