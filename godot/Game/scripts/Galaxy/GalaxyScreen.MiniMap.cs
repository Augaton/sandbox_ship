// The galaxy's mini-map: the whole galaxy in a small frame at the bottom right of the map area,
// once the view is zoomed in, with the rectangle of what the view shows. A click or a drag in it
// brings the view there.
using Godot;
using SandboxShip.Core;
using SandboxShip.Sim;

namespace SandboxShip.Campaign;

public partial class GalaxyScreen
{
    /// <summary>The frame's size at most, in pixels, and its gap to the map area's corner.</summary>
    const float MiniW = 200, MiniH = 150, MiniGap = 8;
    /// <summary>Milliseconds between two redraws of a still view: fleets move and planets change hands.</summary>
    const double MiniRefreshMs = 250;
    static readonly Color MiniLane = Palette.Hex(0x46536b);

    MiniMapView mini = null!;

    /// <summary>
    /// Drawn only when the view changes, the window is resized, or every MiniRefreshMs. It is a
    /// control, so that the map under it gets neither its clicks nor the pointer's hover.
    /// </summary>
    sealed partial class MiniMapView : Control
    {
        readonly GalaxyScreen scene;
        /// <summary>What the last redraw showed: view center, zoom, window size, shown or not.</summary>
        (double X, double Y, double Zoom, Vector2 Size, bool On) drawn;
        double age;
        bool dragging;
        /// <summary>Pixels of the frame per map unit.</summary>
        float k = 1;

        public MiniMapView(GalaxyScreen scene)
        {
            this.scene = scene;
            Visible = false;
            MouseFilter = MouseFilterEnum.Stop;
        }

        public void Tick(double delta)
        {
            // The whole galaxy on screen leaves nothing to find on a smaller one.
            var on = Settings.Current.MiniMap && scene.zoom > 1.001 && !scene.Hud.DiplomacyOpen;
            var now = (scene.cx, scene.cy, scene.zoom, scene.laidOut, on);
            age += delta * 1000;
            if (now == drawn && age < MiniRefreshMs) return;
            drawn = now;
            age = 0;
            Visible = on;
            if (!on) return;
            var g = scene.Galaxy;
            k = (float)Math.Min(MiniW / g.W, MiniH / g.H);
            Size = new Vector2((float)(g.W * k), (float)(g.H * k));
            var area = scene.MapArea();
            Position = new Vector2(area.End.X - Size.X - MiniGap, area.End.Y - Size.Y - MiniGap);
            QueueRedraw();
        }

        public override void _Draw()
        {
            var g = scene.Galaxy;
            var player = scene.Player;
            DrawRect(new Rect2(Vector2.Zero, Size), Palette.Panel);
            foreach (var (a, b) in g.Lanes) DrawLine(At(g.Planets[a].X, g.Planets[a].Y), At(g.Planets[b].X, g.Planets[b].Y), MiniLane, 1);
            // As on the big map: ownership is known everywhere, the rest only where the player has eyes.
            var seen = Galaxies.VisiblePlanets(g, player);
            foreach (var p in g.Planets)
            {
                var color = (p.Owner is Side o ? Palette.Of(g, o) : Neutral) with { A = Galaxies.Known(g, player, p, seen) ? 1 : 0.5f };
                var at = At(p.X, p.Y);
                // With adapted colors a side wears its shape as well (as in a battle's mini-map): two sides of close lightness still differ.
                if (Palette.Marked && p.Owner is Side owner) Render.Draw.Mark(this, owner, at.X, at.Y, 3.4, color, 1);
                else DrawCircle(at, 2.5f, color);
            }
            foreach (var f in g.Fleets.Values)
            {
                if (f.Side != player) continue;
                var (x, y) = scene.FleetPoint(f);
                var c = At(x, y);
                // Hollow, so that a fleet at home leaves its planet's color to be read.
                DrawRect(new Rect2(c - new Vector2(3, 3), new Vector2(6, 6)), Palette.Text, false, 1);
            }
            // What the view shows (the part of the map area a planet is centered in), kept inside the frame.
            var free = scene.FreeArea();
            var topLeft = new Vector2((float)((free.Position.X - scene.ox) / scene.s * k), (float)((free.Position.Y - scene.oy) / scene.s * k));
            var bottomRight = new Vector2((float)((free.End.X - scene.ox) / scene.s * k), (float)((free.End.Y - scene.oy) / scene.s * k));
            var view = new Rect2(topLeft, bottomRight - topLeft).Intersection(new Rect2(Vector2.Zero, Size));
            DrawRect(view, Palette.Accent with { A = 0.9f }, false, 1);
            DrawRect(new Rect2(Vector2.Zero, Size), Palette.Line, false, 1);
        }

        Vector2 At(double x, double y) => new((float)(x * k), (float)(y * k));

        public override void _GuiInput(InputEvent ev)
        {
            switch (ev)
            {
                case InputEventMouseButton { ButtonIndex: MouseButton.Left } b:
                    dragging = b.Pressed;
                    if (dragging) Look(b.Position);
                    break;
                case InputEventMouseMotion m when dragging:
                    Look(m.Position);
                    break;
            }
            AcceptEvent();
        }

        /// <summary>The view brought to the map point under a point of the frame.</summary>
        void Look(Vector2 at) => scene.CenterOn(Math.Clamp(at.X, 0, Size.X) / k, Math.Clamp(at.Y, 0, Size.Y) / k);
    }
}
