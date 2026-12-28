using System.Globalization;
using Godot;
using SandboxShip.Sim.Data;

namespace SandboxShip.Ui;

public enum OrderGlyph { Attack, Patrol, Guard, Bombard, Pilot, Stop, Auto, More, Aggressive, Defensive, Hold, Passive, Pause, Goal, Menu, Ships, Buildings, Research, Hire, Play, Again, Close }

public static class Glyphs
{
    const float Grid = 24;
    const string Shield = "M12 3 L19 6 L19 12 L16 18 L12 21 L8 18 L5 12 L5 6 Z";

    static readonly Dictionary<AbilityId, string> Paths = new()
    {
        [AbilityId.Sprint] = "M5 5 L12 12 L5 19 M12 5 L19 12 L12 19",
        [AbilityId.Repair] = "M9 4 L15 4 L15 9 L20 9 L20 15 L15 15 L15 20 L9 20 L9 15 L4 15 L4 9 L9 9 Z",
        [AbilityId.Salvo] = "M6 20 L6 9 M3.5 11.5 L6 9 L8.5 11.5 M12 17 L12 4 M9.5 6.5 L12 4 L14.5 6.5 M18 20 L18 9 M15.5 11.5 L18 9 L20.5 11.5",
        [AbilityId.Overcharge] = Shield + " M13.5 7 L10 12.5 L14 12.5 L10.5 17.5",
        [AbilityId.Barrage] = "M3 6 L10 6 M13 6 L15 6 M18 6 L21 6 M3 12 L13 12 M16 12 L18 12 M20 12 L21 12 M3 18 L10 18 M13 18 L15 18 M18 18 L21 18",
        [AbilityId.Broadside] = "M3 12 L21 12 M6 9 L6 4 M12 9 L12 3 M18 9 L18 4 M6 15 L6 20 M12 15 L12 21 M18 15 L18 20",
        [AbilityId.Spinal] = "M2 7 L8 12 L2 17 Z M10 12 L22 12 M12 8.5 L17 8.5 M12 15.5 L17 15.5",
        [AbilityId.Taunt] = "C12 12 9 M12 6.5 L12 13.5 M12 16.5 L12 17.5",
        [AbilityId.Launch] = "M3 20 L21 20 M12 16 L12 4 M7.5 8.5 L12 4 L16.5 8.5 M6 16 L6 12.5 M18 16 L18 12.5",
        [AbilityId.OrbitalStrike] = "M12 2 L12 14 M8 4 L8 9 M16 4 L16 9 M8.5 10.5 L12 14 L15.5 10.5 M3 17 L7 21 L17 21 L21 17",
        [AbilityId.HuntMark] = "C12 12 6 M12 2 L12 8 M12 16 L12 22 M2 12 L8 12 M16 12 L22 12",
        [AbilityId.FieldTurret] = "M5 21 L19 21 L16 15 L8 15 Z M12 15 L12 11 M7 11 L7 6 L15 6 L15 11 Z M15 8.5 L22 8.5",
        [AbilityId.ShieldDome] = "A12 18 9 180 360 M2 18 L22 18 M9 18 L9 14.5 L12 11.5 L15 14.5 L15 18",
        [AbilityId.Cloak] = "M2 12 L6 8 L12 6 L18 8 L22 12 L18 16 L12 18 L6 16 Z C12 12 2.5 M5 21 L19 3",
        [AbilityId.Emp] = "C12 12 9.5 M13.5 5.5 L9 12.5 L15 11.5 L10.5 18.5",
        [AbilityId.Swarm] = "M12 3 L14.5 8 L9.5 8 Z M5.5 9.5 L8 14.5 L3 14.5 Z M18.5 9.5 L21 14.5 L16 14.5 Z M12 14.5 L14.5 19.5 L9.5 19.5 Z",
        [AbilityId.Spores] = "C9 9 5 C17 15 3.5 C8 18.5 2 C17.5 5.5 1.5",
        [AbilityId.Graft] = "M12 20 L4 12 L4 8 L7 5 L10 5 L12 7.5 L14 5 L17 5 L20 8 L20 12 Z M12 10 L12 15 M9.5 12.5 L14.5 12.5",
        [AbilityId.StarLance] = "M12 1.5 L13.8 9.2 L20.5 11 L13.8 12.8 L12 22.5 L10.2 12.8 L3.5 11 L10.2 9.2 Z",
        [AbilityId.Jam] = "A12 10 4 -50 50 A12 10 8 -50 50 A12 10 4 130 230 A12 10 8 130 230 M12 10 L12 21 M8.5 21 L15.5 21",
        [AbilityId.SiegeShield] = Shield + " M9 15.5 L9 9 L11 9 L11 11 L13 11 L13 9 L15 9 L15 15.5 Z",
        [AbilityId.Flares] = "C12 12 2 M12 7 L12 2.5 M12 17 L12 21.5 M7 12 L2.5 12 M17 12 L21.5 12 M15.5 8.5 L18.7 5.3 M8.5 8.5 L5.3 5.3 M15.5 15.5 L18.7 18.7 M8.5 15.5 L5.3 18.7",
        [AbilityId.Saturation] = "M6 2 L6 9 M4 7 L6 9 L8 7 M12 2 L12 13 M10 11 L12 13 L14 11 M18 2 L18 9 M16 7 L18 9 L20 7 M3 14 L7 20 L17 20 L21 14",
        [AbilityId.Charge] = "M3 6 L12 6 L21 12 L12 18 L3 18 L7 12 Z M12 6 L12 18",
        [AbilityId.AnvilGun] = "M3 8 L15 8 L15 16 L3 16 Z M15 6 L20 6 L20 18 L15 18 M6 8 L6 5 M10 8 L10 5",
        [AbilityId.Aegis] = "A12 17 10 180 360 M2 17 L22 17 A12 17 6 180 360 M12 17 L12 21 M8 21 L16 21",
        [AbilityId.SiphonDart] = "M3 21 L13 11 M11 7 L17 13 M13 11 L21 3 M6 12 L4 8 M12 18 L16 20 C6 18 2",
        [AbilityId.RockThrower] = "M9 3 L15 4 L18 9 L16 14 L10 15 L6 10 Z M3 21 L21 21 M5 18 L8 16 M19 18 L16 16",
        [AbilityId.Harpoon] = "M4 20 L17 7 M12 5 L20 4 L19 12 M4 20 L4 15 M4 20 L9 20",
        [AbilityId.Prism] = "M12 3 L20 18 L4 18 Z M1 13 L8 11 M15 9 L23 5 M16 12 L23 12 M18 15 L23 18",
        [AbilityId.Mosquitoes] = "M12 8 L12 21 M12 11 L3 5 L5 12 Z M12 11 L21 5 L19 12 Z C12 6 2 M10 16 L6 20 M14 16 L18 20",
        [AbilityId.Wing] = "M12 2 L16 10 L12 8 L8 10 Z M5 12 L9 20 L5 18 L1 20 Z M19 12 L23 20 L19 18 L15 20 Z",
    };

    static readonly Dictionary<TechId, string> TechPaths = new()
    {
        [TechId.Weapons] = "M4 9 L14 9 L14 15 L4 15 Z M14 11 L21 11 M14 13 L21 13 M7 15 L5 20 M10 15 L12 20",
        [TechId.Shields] = "A12 17 9 180 360 A12 17 5.5 180 360 M3 17 L21 17",
        [TechId.Armor] = Shield + " M12 3 L12 21 M5 11 L19 11",
        [TechId.Engines] = "M8 3 L16 3 L18 11 L6 11 Z M9 14 L12 21 L15 14",
        [TechId.Mining] = "M5 21 L15 9 M7 7 L12 5.5 L17 8 L20 13 L20 17 M7 7 L10 7.5",
        [TechId.Hangars] = "M3 20 L3 10 L12 4 L21 10 L21 20 M7 20 L7 13 L17 13 L17 20 M7 16.5 L17 16.5",
        [TechId.Logistics] = "M4 8 L12 4 L20 8 L20 16 L12 20 L4 16 Z M4 8 L12 12 L20 8 M12 12 L12 20",
        [TechId.Repair] = "M9 4 L15 4 L15 9 L20 9 L20 15 L15 15 L15 20 L9 20 L9 15 L4 15 L4 9 L9 9 Z",
        [TechId.Fortification] = "M4 21 L4 5 L8 5 L8 8 L10 8 L10 5 L14 5 L14 8 L16 8 L16 5 L20 5 L20 21 Z M10 21 L10 15 L14 15 L14 21",
        [TechId.Energy] = "M14 2 L5 13.5 L11.5 13.5 L9.5 22 L19 10 L12.5 10 Z",
    };

    public static string Of(TechId tech) => TechPaths[tech];

    static readonly Dictionary<OrderGlyph, string> OrderPaths = new()
    {
        [OrderGlyph.Attack] = "M3 21 L12 12 M12 17 L12 12 L7 12 C17 7 4",
        [OrderGlyph.Patrol] = "M4 8 L18 8 M15 4.5 L18.5 8 L15 11.5 M20 16 L6 16 M9 12.5 L5.5 16 L9 19.5",
        [OrderGlyph.Guard] = Shield,
        [OrderGlyph.Bombard] = "C12 13 8 C12 13 3.5 M12 1.5 L12 9 M9.5 6.5 L12 9 L14.5 6.5",
        [OrderGlyph.Pilot] = "C12 12 9 C12 12 2.5 M3 12 L9.5 12 M14.5 12 L21 12 M12 14.5 L12 21",
        [OrderGlyph.More] = "C6 12 1.6 C12 12 1.6 C18 12 1.6",
        [OrderGlyph.Aggressive] = "M4 4 L18 18 M20 4 L6 18 M14 19 L19 14 M5 14 L10 19 M18 18 L21 21 M6 18 L3 21",
        [OrderGlyph.Defensive] = Shield + " M8.5 12 L11 14.5 L15.5 9.5",
        [OrderGlyph.Hold] = "C12 5 2.5 M12 7.5 L12 21 M8 10.5 L16 10.5 M4 14 L6 19 L12 21 L18 19 L20 14",
        [OrderGlyph.Passive] = "M2 12 L7 7.5 L12 6 L17 7.5 L22 12 L17 16.5 L12 18 L7 16.5 Z C12 12 3",
        [OrderGlyph.Pause] = "M8 5 L8 19 M16 5 L16 19 M9.5 5 L9.5 19 M14.5 5 L14.5 19",
        [OrderGlyph.Goal] = "M6 21 L6 3 L18 6.5 L6 11",
        [OrderGlyph.Ships] = "M12 2 L15 9 L15 14 L21 19 L15 18.5 L14 21.5 L10 21.5 L9 18.5 L3 19 L9 14 L9 9 Z",
        [OrderGlyph.Buildings] = "M3 21 L21 21 M5 21 L5 11 L11 7 L11 21 M11 11 L19 11 L19 21 M15 11 L15 4 M12.5 4 L17.5 4 M14 15 L16 15",
        [OrderGlyph.Research] = "M9 3 L15 3 M10 3 L10 9 L4.5 18.5 L6 21 L18 21 L19.5 18.5 L14 9 L14 3 M7.5 15 L16.5 15",
        [OrderGlyph.Hire] = "C12 12 9 C12 12 6 M12 8.5 L12 15.5",
        [OrderGlyph.Play] = "M7 4 L20 12 L7 20 Z",
        [OrderGlyph.Again] = "A12 12 8 -60 220 M16 1.5 L16 5.5 L20 5.5",
        [OrderGlyph.Close] = "M6 6 L18 18 M18 6 L6 18",
        [OrderGlyph.Menu] = "M4 6 L20 6 M4 12 L20 12 M4 18 L20 18",
        [OrderGlyph.Auto] = "A12 12 8 -60 100 A12 12 8 120 280 M13.5 2 L16.5 5 L13 8 M10.5 16 L7.5 19 L11 22",
        [OrderGlyph.Stop] = "M6 6 L18 6 L18 18 L6 18 Z",
    };

    static readonly Dictionary<string, Vector2[][]> parsed = [];

    public static string Of(AbilityId id) => Paths[id];

    public static string Of(OrderGlyph id) => OrderPaths[id];

    public static void Draw(CanvasItem g, string path, Vector2 center, float size, Color color, float width = 2)
    {
        var k = size / Grid;
        var origin = center - Vector2.One * size / 2;
        foreach (var stroke in Strokes(path))
        {
            var points = new Vector2[stroke.Length];
            for (var i = 0; i < stroke.Length; i++) points[i] = origin + stroke[i] * k;
            g.DrawPolyline(points, color, width, true);
        }
    }

    static Vector2[][] Strokes(string path)
    {
        if (parsed.TryGetValue(path, out var done)) return done;
        var strokes = new List<Vector2[]>();
        var line = new List<Vector2>();
        var words = path.Split(' ');
        var at = 0;
        float Next() => float.Parse(words[at++].TrimStart('M', 'L', 'C', 'A'), CultureInfo.InvariantCulture);
        void End()
        {
            if (line.Count > 1) strokes.Add([.. line]);
            line.Clear();
        }
        while (at < words.Length)
        {
            switch (words[at][0])
            {
                case 'M':
                    End();
                    line.Add(new Vector2(Next(), Next()));
                    break;
                case 'Z':
                    at++;
                    line.Add(line[0]);
                    End();
                    break;
                case 'C':
                    End();
                    strokes.Add(Arc(new Vector2(Next(), Next()), Next(), 0, 360));
                    break;
                case 'A':
                    End();
                    strokes.Add(Arc(new Vector2(Next(), Next()), Next(), Next(), Next()));
                    break;
                default:
                    line.Add(new Vector2(Next(), Next()));
                    break;
            }
        }
        End();
        return parsed[path] = [.. strokes];
    }

    static Vector2[] Arc(Vector2 c, float r, float from, float to)
    {
        var n = Math.Max(6, (int)(Math.Abs(to - from) / 15));
        var points = new Vector2[n + 1];
        for (var i = 0; i <= n; i++) points[i] = c + Vector2.FromAngle(Mathf.DegToRad(from + (to - from) * i / n)) * r;
        return points;
    }
}

public partial class GlyphIcon : Control
{
    readonly string path = "";
    readonly Color color;

    public GlyphIcon() { }

    public GlyphIcon(string path, Color color, float size)
    {
        (this.path, this.color) = (path, color);
        CustomMinimumSize = new Vector2(size, size);
        MouseFilter = MouseFilterEnum.Ignore;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
    }

    public override void _Draw()
    {
        if (path != "") Glyphs.Draw(this, path, Size / 2, Math.Min(Size.X, Size.Y), color, 1.6f);
    }
}
