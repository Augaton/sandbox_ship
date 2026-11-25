// The battle HUD's selection panel: what is selected, its hull, shields, parts and state,
// the buttons that act on it, and the abilities of the selected ships. Port of
// refreshSelection, describe and abilityButtons in src/ui/hud.ts.
using Godot;
using SandboxShip.Battle;
using SandboxShip.Core;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;
using static SandboxShip.Ui.HudKit;

namespace SandboxShip.Ui;

public partial class Hud
{
    /// <summary>The selected own ships' state for one ability: how many are ready, how long it still runs, the shortest wait.</summary>
    sealed record AbilityGroup(AbilityId Id, int Ready, double Active, double Wait);

    /// <summary>The panel's command buttons (classes of a mixed selection, stances, orders): a line of four fits its width.</summary>
    const int CommandFont = 13, CommandHeight = 30;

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
        // Nothing selected, no panel: the battle has the room.
        selectionPanel.Visible = ents.Count > 0;
        if (ents.Count == 0)
        {
            parts = [];
        }
        else if (ents.Count == 1)
        {
            parts = Describe(ents[0], AbilityParts(ents));
        }
        else
        {
            var counts = new List<(string Type, int N, Entity E)>();
            foreach (var e in ents)
            {
                var i = counts.FindIndex(c => c.Type == e.Type);
                if (i >= 0) counts[i] = counts[i] with { N = counts[i].N + 1 };
                else counts.Add((e.Type, 1, e));
            }
            parts = [Title($"{ents.Count} unités"), Chips(counts), .. AbilityParts(ents), States(ents)];
        }
        parts.AddRange(OrderParts(ents));
        Sync(selection, parts);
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
    /// mode, and for one ship alone, piloting it.
    /// </summary>
    List<Part> OrderParts(List<Entity> ents)
    {
        var ships = ents.Where(e => e.Side == Player && e.Kind == EntityKind.Ship && !e.Launched).ToList();
        if (ships.Count == 0) return [];
        var c = scene.Controls;
        // Piloting takes one ship, as its key does (Selection.TogglePilot).
        var pilot = ents.Count == 1;
        return
        [
            GapPart(6),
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
            }),
            GapPart(4),
            new Part(pilot ? "orders:pilot" : "orders", () =>
            {
                var flow = Flow(4);
                flow.AddChild(CommandButton("", c.ArmPatrol, "Clic : où patrouiller ; Maj + clics : plusieurs points"));
                flow.AddChild(CommandButton("", c.ArmGuard, "Clic sur un allié à garder ou escorter"));
                if (pilot) flow.AddChild(CommandButton("", c.TogglePilot, $"Piloter le vaisseau sélectionné : {Bindings.Movement()} ou flèches, clic gauche pour tirer"));
                return flow;
            }, n =>
            {
                var (patrol, guard) = (n.GetChild<Button>(0), n.GetChild<Button>(1));
                patrol.Text = $"Patrouille ({Bindings.Label(Bindings.Patrol)})";
                guard.Text = $"Garder ({Bindings.Label(Bindings.Guard)})";
                Outline(patrol, c.Mode is PatrolMode ? Palette.Accent : null);
                Outline(guard, c.Mode is GuardMode ? Palette.Accent : null);
                if (!pilot) return;
                var fly = n.GetChild<Button>(2);
                fly.Text = $"Piloter ({Bindings.Label(Bindings.Pilot)})";
                Outline(fly, c.PilotId is not null ? Palette.Accent : null);
            }),
        ];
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

    static Part Title(string text) => new("title", () =>
    {
        var m = Ignore(new MarginContainer());
        m.AddThemeConstantOverride("margin_bottom", 6);
        m.AddChild(Text("", bold: true, wrap: true));
        return m;
    }, n => n.GetChild<Label>(0).Text = text);

    /// <summary>One button per class in a mixed selection: a click keeps only that class.</summary>
    Part Chips(List<(string Type, int N, Entity E)> counts) => new("chips:" + string.Join(",", counts.Select(c => c.Type)), () =>
    {
        var flow = Flow(4);
        foreach (var (type, _, e) in counts)
        {
            var b = Button("", () => scene.Selected.RemoveWhere(id => World.Entities.Get(id)?.Type != type), $"Garder seulement : {Names.EntityName(e)}", CommandHeight);
            b.AddThemeFontSizeOverride("font_size", CommandFont);
            flow.AddChild(b);
        }
        return flow;
    }, n =>
    {
        for (var i = 0; i < counts.Count; i++) n.GetChild<Button>(i).Text = $"{counts[i].N}× {Names.EntityName(counts[i].E)}";
    });

    /// <summary>What an own ship is doing, in its panel and its tip: falling back to be repaired comes first, whatever its order.</summary>
    static string Doing(Entity e) => e.Mending ? "Repli pour réparation" : e.Order is { } o ? OrderName(o.Type) : e.TargetId is not null ? "Au combat" : "Inactif";

    /// <summary>Several ships selected: how many are on their way, fighting, falling back and idle. Each its own label, none when zero.</summary>
    Part States(List<Entity> ents) => new("states", () =>
    {
        var flow = Flow(12);
        for (var i = 0; i < 4; i++) flow.AddChild(Text("", Palette.Muted, 13));
        return flow;
    }, n =>
    {
        var ships = ents.Where(e => e.Side == Player && e.Kind == EntityKind.Ship && !e.Launched).ToList();
        var (back, fight) = (ships.Count(e => e.Mending), ships.Count(e => !e.Mending && (e.TargetId is not null || e.Order?.Type == OrderType.Attack)));
        var way = ships.Count(e => !e.Mending && e.TargetId is null && e.Order is { Type: not OrderType.Attack });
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

    /// <summary>A button of the panel, as wide as its text; wrapped when the panel is narrower.</summary>
    Part ActionPart(string key, string text, Action act, string? refused = null) => new(key, () => Button("", act), n =>
    {
        var b = (Button)n;
        b.Text = text;
        b.Disabled = refused is not null;
        b.TooltipText = refused ?? "";
        var width = b.GetThemeFont("font").GetStringSize(text, HorizontalAlignment.Left, -1, b.GetThemeFontSize("font_size")).X + 18;
        var wrap = selection.Size.X > 0 && width > selection.Size.X;
        b.AutowrapMode = wrap ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off;
        b.SizeFlagsHorizontal = wrap ? Control.SizeFlags.Fill : Control.SizeFlags.ShrinkBegin;
    });

    /// <summary>One entity: what it is, its hull and shields, then `abilities` (its own, AbilityParts), then the rest of its state.</summary>
    List<Part> Describe(Entity e, List<Part> abilities)
    {
        var own = e.Side == Player;
        var lines = new List<Part> { Title(Names.EntityName(e)) };
        if (e.Hero is HeroId hero) lines.Add(TextPart($"{Heroes.Defs[hero].Title}, {Heroes.Defs[hero].Description}", Palette.Muted));
        lines.Add(TextPart(Factions.Defs[e.Race].Name + (own ? "" : $" ({Relation(e)})"), Palette.Muted));
        lines.Add(TextPart($"Coque {N(Math.Ceiling(e.Hull))} / {N(Js.Round(e.MaxHull))}"));
        lines.Add(BarPart(e.Hull / e.MaxHull, Palette.Ok));
        if (e.MaxShield > 0)
        {
            lines.Add(TextPart($"Bouclier {N(Math.Floor(e.Shield))} / {N(Js.Round(e.MaxShield))}"));
            lines.Add(BarPart(e.Shield / e.MaxShield, Palette.Shield));
        }
        lines.AddRange(abilities);
        if (!own)
        {
            foreach (var a in e.Abilities) lines.Add(TextPart($"Capacité : {Abilities.Defs[a.Id].Name}. {Abilities.Defs[a.Id].Description}", Palette.Muted));
        }
        if (e.Build < 1) lines.Add(TextPart($"En construction : {Percent(e.Build)}"));
        if (e.Kind == EntityKind.Ship && (e.Rank > 0 || own && e.Xp > 0))
        {
            lines.Add(TextPart(e.Rank > 0 ? RankName(e.Rank) : "Recrue", Palette.Accent));
            // Towards the next rank, for the player's own: experience is theirs to know.
            if (own && e.Rank < Veterans.MaxRank)
            {
                var from = e.Rank > 0 ? Veterans.Needed(e.Rank) : 0;
                lines.Add(BarPart((e.Xp - from) / (Veterans.Needed(e.Rank + 1) - from), Palette.Accent));
            }
        }
        if (e.Type == "station")
        {
            lines.Add(TextPart($"Niveau {e.Level}, {Worlds.ChildrenOf(World, e.Id).Count} points d'attache"));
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
                lines.Add(ActionPart($"tier:{id}", $"Améliorer au niveau {e.Level + 1} ({N(tiers[e.Level - 1].Cost)} cr)",
                    () => Report(scene.Sink.Send(new Command.UpgradeStructure(id))), r.Ok ? null : r.Reason));
                if (!r.Ok) lines.Add(TextPart(r.Reason, Palette.Muted));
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
            if (e.ShieldGens == 0) lines.Add(TextPart("Générateur de bouclier détruit"));
        }
        var fx = e.Effects;
        var states = new List<string>();
        if (fx.Marked > 0) states.Add($"marqué {N(Math.Ceiling(fx.Marked))} s");
        if (fx.Stunned > 0) states.Add($"paralysé {N(Math.Ceiling(fx.Stunned))} s");
        if (fx.Corroded > 0) states.Add($"rongé {N(Math.Ceiling(fx.Corroded))} s");
        if (fx.Taunted > 0) states.Add($"provoqué {N(Math.Ceiling(fx.Taunted))} s");
        if (e.ShieldDown > 0) states.Add($"bouclier rompu {N(Math.Ceiling(e.ShieldDown))} s");
        if (e.Expires is double expires) states.Add($"disparaît dans {N(Math.Ceiling(expires))} s");
        if (states.Count > 0) lines.Add(TextPart(string.Join(", ", states), Palette.Danger));
        // Piloting it is a button of the orders' line (OrderParts).
        if (e.Kind == EntityKind.Ship && own) lines.Add(TextPart(e.Pilot is not null ? "Piloté" : Doing(e), Palette.Muted));
        return lines;
    }

    /// <summary>
    /// One button per ability among the selected own ships: what it does, and whether it is
    /// running, ready or recharging. With "automatic" on, the ships use it by themselves.
    /// </summary>
    List<Part> AbilityParts(List<Entity> ents)
    {
        var byId = new List<AbilityGroup>();
        foreach (var e in ents)
        {
            if (e.Side != Player) continue;
            foreach (var ab in e.Abilities)
            {
                var i = byId.FindIndex(s => s.Id == ab.Id);
                var a = i >= 0 ? byId[i] : new AbilityGroup(ab.Id, 0, 0, double.PositiveInfinity);
                a = ab.Cooldown == 0 ? a with { Ready = a.Ready + 1 } : a with { Wait = Math.Min(a.Wait, ab.Cooldown) };
                a = a with { Active = Math.Max(a.Active, ab.Active) };
                if (i >= 0) byId[i] = a;
                else byId.Add(a);
            }
        }
        if (byId.Count == 0) return [];
        var key = "abilities:" + string.Join(",", byId.Select(a => a.Id));
        return
        [
            GapPart(4),
            new Part(key, () =>
            {
                var box = Column(4);
                foreach (var a in byId)
                {
                    var def = Abilities.Defs[a.Id];
                    var id = a.Id;
                    // It reacts on press: the panel redraws every second with its cooldown.
                    var b = new LabelButton(true, 8, 2) { MinSize = new Vector2(0, 40), ActionMode = BaseButton.ActionModeEnum.Press };
                    b.Add(def.Name, Palette.Text, wrap: true);
                    b.Add("", Palette.Accent, 12, wrap: true);
                    b.Add(def.Description, Palette.Muted, 12, wrap: true);
                    b.Pressed += () => scene.Controls.UseAbilities(id);
                    box.AddChild(b);
                }
                var auto = box.Add(Check("Automatique", Settings.Current.AutoAbilities, on =>
                {
                    Settings.Current.AutoAbilities = on;
                    Settings.Current.Save();
                }, "Tes vaisseaux utilisent leurs capacités seuls quand c'est utile", 13, Palette.Muted));
                // As tall as the command buttons under it: the whole panel fits on a small screen.
                auto.CustomMinimumSize = new Vector2(0, CommandHeight);
                return box;
            }, n =>
            {
                var mode = scene.Controls.Mode;
                for (var i = 0; i < byId.Count; i++)
                {
                    var a = byId[i];
                    var def = Abilities.Defs[a.Id];
                    var key = Bindings.Label(Bindings.Ability);
                    var state = a.Active > 0 ? $"active encore {N(Math.Ceiling(a.Active))} s"
                        : a.Ready == 0 ? $"recharge {N(Math.Ceiling(a.Wait))} s"
                        : def.Target == AbilityTarget.Point ? $"prête : {key}, puis clic où viser"
                        : def.Target == AbilityTarget.Enemy ? $"prête : {key}, puis clic sur un ennemi"
                        : $"prête : {key}";
                    var aiming = mode is AbilityMode m && m.Id == a.Id;
                    var b = n.GetChild<LabelButton>(i);
                    b.Line(1).Text = aiming ? "clique pour viser, Échap pour annuler" : state;
                    b.Marked = aiming;
                    Outline(b, a.Active > 0 ? Palette.Ok : aiming ? Palette.Accent : null, false);
                    b.Paint();
                }
                n.GetChild<CheckBox>(byId.Count).SetPressedNoSignal(World.Factions[Player].AutoAbilities);
            }),
            GapPart(4),
        ];
    }
}
