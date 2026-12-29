using Godot;
using SandboxShip.Ui;

namespace SandboxShip.Campaign;

public partial class GalaxyHud
{
    readonly Dictionary<Tab, Button> tabButtons = [];

    public bool DialogWaits => modal is not null && modalStays;

    Rect2? PanelSpot(int planet, Tab wanted, Func<Rect2?> then) =>
        scene.Selected != planet ? scene.PlanetSpot(planet)
        : tab != wanted ? Beacon.Around(tabButtons.GetValueOrDefault(wanted))
        : then();

    public Rect2? DrawerSpot(Drawer id) => Beacon.Around(drawerButtons.Find(d => d.Id == id).B);

    public Rect2? ShipsSpot(int planet) => PanelSpot(planet, Tab.Ships, () => null);

    public Rect2? SendSpot(int from, int to) =>
        drawer != Drawer.None ? DrawerSpot(drawer) : PanelSpot(from, Tab.Planet, () => scene.PlanetSpot(to));

    public Rect2? AnswerSpot() => DialogWaits ? Beacon.Around(modalFirst) : null;

    public Rect2? ResearchSpot() => tab == Tab.Research ? null : Beacon.Around(tabButtons.GetValueOrDefault(Tab.Research));

    public Rect2? CourtSpot(int planet) => PanelSpot(planet, Tab.Planet, () => Beacon.Around(courtButton));
}
