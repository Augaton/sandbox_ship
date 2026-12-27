using Godot;

namespace SandboxShip.Render;

public sealed class GlowBatch
{
    const int Side = 64;
    static readonly ImageTexture spot = MakeSpot();

    Vector2[] points = new Vector2[1024], uvs = new Vector2[1024];
    Color[] colors = new Color[1024];
    int[] indices = new int[1536];
    int count;

    static ImageTexture MakeSpot()
    {
        using var img = Image.CreateEmpty(Side, Side, false, Image.Format.Rgba8);
        for (var y = 0; y < Side; y++)
        {
            for (var x = 0; x < Side; x++)
            {
                var r = new Vector2(x + 0.5f - Side / 2f, y + 0.5f - Side / 2f).Length() / (Side / 2f - 1);
                var k = Math.Max(0, 1 - r);
                img.SetPixel(x, y, new Color(1, 1, 1, k * k * (0.55f + 0.45f * k)));
            }
        }
        return ImageTexture.CreateFromImage(img);
    }

    void Corner(Vector2 at, float u, float v, Color c)
    {
        (points[count], uvs[count], colors[count]) = (at, new Vector2(u, v), c);
        count++;
    }

    int Room()
    {
        if (count + 4 > points.Length)
        {
            Array.Resize(ref points, points.Length * 2);
            Array.Resize(ref uvs, points.Length);
            Array.Resize(ref colors, points.Length);
            Array.Resize(ref indices, points.Length / 4 * 6);
        }
        var i = count / 4 * 6;
        (indices[i], indices[i + 1], indices[i + 2], indices[i + 3], indices[i + 4], indices[i + 5]) = (count, count + 1, count + 2, count, count + 2, count + 3);
        return count;
    }

    public void Spot(Vector2 at, float radius, Color color) => Oval(at, new Vector2(radius, 0), radius, color);

    public void Oval(Vector2 at, Vector2 along, float across, Color color)
    {
        if (color.A <= 0.004f) return;
        Room();
        var side = along.Orthogonal().Normalized() * across;
        Corner(at - along - side, 0, 0, color);
        Corner(at + along - side, 1, 0, color);
        Corner(at + along + side, 1, 1, color);
        Corner(at - along + side, 0, 1, color);
    }

    public void Band(Vector2 a, Vector2 b, float half, Color from, Color to)
    {
        if (from.A <= 0.004f && to.A <= 0.004f) return;
        Room();
        var side = (b - a).Orthogonal().Normalized() * half;
        Corner(a - side, 0.5f, 0, from);
        Corner(b - side, 0.5f, 0, to);
        Corner(b + side, 0.5f, 1, to);
        Corner(a + side, 0.5f, 1, from);
    }

    public void Flush(CanvasItem g)
    {
        if (count == 0) return;
        RenderingServer.CanvasItemAddTriangleArray(g.GetCanvasItem(), new ReadOnlySpan<int>(indices, 0, count / 4 * 6),
            new ReadOnlySpan<Vector2>(points, 0, count), new ReadOnlySpan<Color>(colors, 0, count), new ReadOnlySpan<Vector2>(uvs, 0, count),
            ReadOnlySpan<int>.Empty, ReadOnlySpan<float>.Empty, spot.GetRid(), -1);
        count = 0;
    }
}
