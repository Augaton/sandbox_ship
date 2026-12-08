// The bar under the map: the player's idle fleets and the planets that can build and build nothing,
// a click on a chip going to its planet; the notice when a queue runs out, and the keys that step
// through both lists (Galaxies.IdleFleets and EmptyQueues, which a network client's replica answers too).
using Godot;
using SandboxShip.Core;
using SandboxShip.Sim;
using SandboxShip.Ui;

namespace SandboxShip.Campaign;

public partial class GalaxyHud
{
    /// <summary>Width of a chip, and the gap between two.</summary>
    const int ChipW = 120, ChipGap = 6;

    PanelContainer idleBar = null!;
    HBoxContainer idleRow = null!;
    /// <summary>What the bar shows now, to rebuild it only when that changes: a click is lost on a button rebuilt under the pointer.</summary>
    string idleSig = "";
    /// <summary>The planets whose queue was empty at the last look; null before the first, which tells nothing.</summary>
    HashSet<int>? emptyKnown;
    /// <summary>The fleet and the planet the keys went to last: the next press goes to the next id.</summary>
    int lastIdleFleet = -1, lastEmptyPlanet = -1;

    /// <summary>Pixels the bar takes at the bottom of the map, 0 while it is hidden.</summary>
    public float BarRoom { get; private set; }

    void BuildIdleBar()
    {
        idleBar = HudKit.Panel(10, 6);
        idleBar.Visible = false;
        idleRow = HudKit.Row(ChipGap);
        idleBar.AddChild(idleRow);
        root.AddChild(idleBar);
    }

    static Button Chip(string text, string tip, Action act, bool alert)
    {
        var b = HudKit.Button(text, act, tip, 32);
        b.CustomMinimumSize = new Vector2(ChipW, 32);
        b.ClipText = true;
        b.AddThemeFontSizeOverride("font_size", 13);
        b.AccessibilityName = tip;
        if (alert) HudKit.Outline(b, Palette.Accent);
        return b;
    }

    void UpdateIdle()
    {
        var g = G;
        var fleets = Galaxies.IdleFleets(g, Player);
        var empty = Galaxies.EmptyQueues(g, Player);
        NoticeEmptyQueues(empty);
        // Beside the open drawer, left of the planet panel: as many chips as the width holds.
        var left = 8 + DrawerRight;
        var width = root.Size.X - GalaxyScreen.PanelW - 16 - left;
        var room = width - 20 - (fleets.Count > 0 ? 160 : 0) - (empty.Count > 0 ? 90 : 0) - 80;
        var slots = Math.Max(2, (int)(room / (ChipW + ChipGap)));
        var planets = Math.Min(empty.Count, slots / 2);
        var shown = Math.Min(fleets.Count, slots - planets);
        planets = Math.Min(empty.Count, slots - shown);
        var sig = $"{DiplomacyOpen}|{left}|{width}|{string.Join(",", fleets.Take(shown).Select(f => $"{f.Id}:{f.At}:{Sim.Battle.CountShips(f.Ships) + f.Heroes.Count}"))}/{fleets.Count}"
            + $"|{string.Join(",", empty.Take(planets).Select(p => p.Id))}/{empty.Count}";
        // Placed by hand, at the bottom left: anchors let a panel that grew stay grown.
        if (sig == idleSig)
        {
            idleBar.Position = new Vector2(left, root.Size.Y - 8 - idleBar.Size.Y);
            return;
        }
        idleSig = sig;
        foreach (var c in idleRow.GetChildren())
        {
            idleRow.RemoveChild(c);
            c.QueueFree();
        }
        idleBar.Visible = fleets.Count + empty.Count > 0 && !DiplomacyOpen;
        if (fleets.Count > 0)
        {
            idleRow.AddChild(Text("Flottes inactives", Palette.Muted, 13));
            foreach (var f in fleets.Take(shown))
            {
                var at = g.Planets[f.At!.Value];
                var n = Sim.Battle.CountShips(f.Ships) + f.Heroes.Count;
                idleRow.AddChild(Chip($"{at.Name} · {n}", $"Flotte inactive à {at.Name} : {ShipCount(n)}. Clic : aller à la planète.", () => scene.ShowPlanet(at.Id), false));
            }
            if (fleets.Count > shown) idleRow.AddChild(Text($"+{fleets.Count - shown}", Palette.Muted, 13));
        }
        if (empty.Count > 0)
        {
            if (fleets.Count > 0) idleRow.AddChild(new VSeparator());
            idleRow.AddChild(Text("File vide", Palette.Accent, 13));
            foreach (var p in empty.Take(planets))
            {
                var id = p.Id;
                idleRow.AddChild(Chip(p.Name, $"{p.Name} : rien en construction. Clic : aller à la planète.", () => scene.ShowPlanet(id), true));
            }
            if (empty.Count > planets) idleRow.AddChild(Text($"+{empty.Count - planets}", Palette.Muted, 13));
        }
        idleBar.CustomMinimumSize = new Vector2(Math.Max(0, width), 0);
        idleBar.ResetSize();
        idleBar.Position = new Vector2(left, root.Size.Y - 8 - idleBar.Size.Y);
        BarRoom = idleBar.Visible ? idleBar.Size.Y + 8 : 0;
        scene.MakeRoom();
    }

    /// <summary>A planet whose queue ran out since the last look: a notice with a way to it, in the log too. The first look tells nothing, nor does the tutorial.</summary>
    void NoticeEmptyQueues(List<Planet> empty)
    {
        var now = empty.Select(p => p.Id).ToHashSet();
        if (emptyKnown is not null && !G.Tutorial)
        {
            var fresh = empty.Where(p => !emptyKnown.Contains(p.Id)).ToList();
            if (fresh.Count > 2) Notify($"{fresh.Count} planètes n'ont plus rien en construction", fresh[0].Id);
            else foreach (var p in fresh) Notify($"{p.Name} : plus rien en construction", p.Id);
        }
        emptyKnown = now;
    }

    /// <summary>The view goes to the next planet with an idle fleet, in order, and wraps.</summary>
    public void JumpToIdleFleet()
    {
        var fleets = Galaxies.IdleFleets(G, Player);
        if (fleets.Count == 0)
        {
            Toast("Aucune flotte inactive");
            return;
        }
        var f = fleets.Find(x => x.Id > lastIdleFleet) ?? fleets[0];
        lastIdleFleet = f.Id;
        scene.ShowPlanet(f.At!.Value);
    }

    /// <summary>The view goes to the next planet whose queue is empty, in order, and wraps.</summary>
    public void JumpToEmptyQueue()
    {
        var planets = Galaxies.EmptyQueues(G, Player);
        if (planets.Count == 0)
        {
            Toast("Aucune planète à file vide");
            return;
        }
        var p = planets.Find(x => x.Id > lastEmptyPlanet) ?? planets[0];
        lastEmptyPlanet = p.Id;
        scene.ShowPlanet(p.Id);
    }
}
