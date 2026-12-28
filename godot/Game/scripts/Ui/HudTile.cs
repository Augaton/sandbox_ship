using Godot;
using SandboxShip.Core;

namespace SandboxShip.Ui;

public partial class HudTile : Button
{
    public const int Side = 32, Gap = 3;

    public readonly record struct Look(string Key, string Count, int Wait, int Sweep, int Left, bool Armed, bool Manual = false, bool Off = false, int Done = 0);

    string path = "";
    readonly Color tint;
    readonly Texture2D? picture;
    Look look;

    public HudTile() { }

    public HudTile(string path, Color tint, Action press)
    {
        (this.path, this.tint) = (path, tint);
        FocusMode = FocusModeEnum.None;
        ActionMode = ActionModeEnum.Press;
        CustomMinimumSize = new Vector2(Side, Side);
        Pressed += press;
    }

    public HudTile(Texture2D? picture, Action press) : this("", Colors.White, press)
    {
        this.picture = picture;
        TextureFilter = TextureFilterEnum.Nearest;
    }

    public HudTile Sized(float width, float height)
    {
        CustomMinimumSize = new Vector2(width, height);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        return this;
    }

    public void Show(string glyph)
    {
        if (path == glyph) return;
        path = glyph;
        QueueRedraw();
    }

    public void Set(Look next)
    {
        if (next == look) return;
        look = next;
        HudKit.Outline(this, next.Left > 0 ? Palette.Ok : next.Armed ? Palette.Accent : null, text: false);
        QueueRedraw();
    }

    public override GodotObject _MakeCustomTooltip(string forText) => HudKit.Tip(forText);

    public override void _Draw()
    {
        if (picture is not null) DrawTexture(picture, ((Size - picture.GetSize()) / 2).Floor(), new Color(1, 1, 1, look.Off ? 0.45f : 1));
        var waiting = look.Wait > 0;
        var ink = look.Off ? Palette.Muted : look.Armed ? Palette.Accent : tint;
        if (waiting) ink = ink.Lerp(UiTheme.Face, 0.62f);
        var center = new Vector2(Size.X / 2, Size.Y / 2 + (look.Key != "" || look.Count != "" ? 3 : 0));
        if (path != "") Glyphs.Draw(this, path, center, look.Key != "" || look.Count != "" ? 18 : Math.Min(22, Size.Y - 6), ink, 1.5f);
        if (waiting)
        {
            Sweep(look.Sweep / 60f);
            Write(look.Wait.ToString(), UiTheme.HeaderFace, 16, new Vector2(Size.X / 2, center.Y + 5), HorizontalAlignment.Center, Palette.Text);
        }
        if (look.Left > 0) DrawRect(new Rect2(3, Size.Y - 5, (Size.X - 6) * look.Left / 60f, 3), Palette.Ok);
        if (look.Done > 0) DrawRect(new Rect2(3, Size.Y - 5, (Size.X - 6) * look.Done / 60f, 3), Palette.Accent);
        if (look.Key != "") Write(look.Key, UiTheme.HeaderFace, 11, new Vector2(4, 11), HorizontalAlignment.Left, look.Armed ? Palette.Accent : Palette.Muted);
        if (look.Count != "") Write(look.Count, UiTheme.HeaderFace, 11, new Vector2(Size.X - 3, Size.Y - 4), HorizontalAlignment.Right, Palette.Text);
        if (look.Manual) DrawRect(new Rect2(Size.X - 8, Size.Y - 8, 4, 4), Palette.Accent);
    }

    void Sweep(float left)
    {
        if (left <= 0) return;
        var half = Size / 2 - new Vector2(2, 2);
        var points = new List<Vector2> { Size / 2 };
        var end = -Mathf.Pi / 2;
        var start = end - Mathf.Tau * left;
        const int steps = 32;
        var n = Math.Max(2, (int)(steps * left));
        for (var i = 0; i <= n; i++)
        {
            var d = Vector2.FromAngle(start + (end - start) * i / n);
            points.Add(Size / 2 + d * Math.Min(half.X / Math.Max(0.001f, Math.Abs(d.X)), half.Y / Math.Max(0.001f, Math.Abs(d.Y))));
        }
        if (left < 0.999f) DrawColoredPolygon([.. points], new Color(0.02f, 0.03f, 0.05f, 0.55f));
        else DrawRect(new Rect2(2, 2, Size.X - 4, Size.Y - 4), new Color(0.02f, 0.03f, 0.05f, 0.55f));
    }

    void Write(string text, Font font, int size, Vector2 at, HorizontalAlignment align, Color color)
    {
        var width = font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;
        var x = align == HorizontalAlignment.Left ? at.X : align == HorizontalAlignment.Right ? at.X - width : at.X - width / 2;
        DrawStringOutline(font, new Vector2(x, at.Y), text, HorizontalAlignment.Left, -1, size, 4, UiTheme.Ink with { A = 0.9f });
        DrawString(font, new Vector2(x, at.Y), text, HorizontalAlignment.Left, -1, size, color);
    }
}
