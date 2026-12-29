using Godot;
using SandboxShip.Battle;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;

namespace SandboxShip.Ui;

public partial class Hud
{
    public bool DialogOpen => modal is not null;

    Rect2? Spot(Tab id, Control button) =>
        buildPanel is null ? null : Beacon.Around(buildOpen && tab == id ? button : tabs[id].Button);

    public Rect2? MineSpot() => scene.Controls.Mode is PlaceMode ? null : Spot(Tab.Buildings, structureButtons[BuildableType.Mine]);

    public Rect2? FrigateSpot() => Spot(Tab.Ships, shipButtons[ShipClass.Frigate]);

    public Rect2? ReserveSpot() => Beacon.Around(reservePanel);

    public Rect2? SelectionSpot() => scene.Selected.Count > 0 ? Beacon.Around(selectionPanel) : null;

    public Rect2? RadarSpot() => Beacon.Around(radar);
}
