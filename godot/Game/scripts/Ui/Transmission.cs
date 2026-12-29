using Godot;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using static SandboxShip.Ui.HudKit;

namespace SandboxShip.Ui;

public sealed partial class Transmission : Control
{
    const int Face = 104, Wide = 380, Pad = 12;
    const double Linger = 3.2, PerLetter = 0.055, Fade = 0.25, Hurry = 0.6;

    readonly Queue<MissionLine> waiting = new();
    readonly Dictionary<Warlord, Envoy.Live> faces = [];
    readonly Func<Warlord, Color> tint;
    readonly Label name, words;
    double left;

    public Transmission(IEnumerable<Warlord> cast, Func<Warlord, Color> tint)
    {
        this.tint = tint;
        MouseFilter = MouseFilterEnum.Stop;
        CustomMinimumSize = Size = new Vector2(Wide, Face);
        Visible = false;
        TooltipText = "Clic : passer";
        var shade = Ignore(new TextureRect
        {
            Texture = new GradientTexture2D { Width = 64, Height = 1, Gradient = new Gradient { Offsets = [0, 0.7f, 1], Colors = [UiTheme.Ink with { A = 0.85f }, UiTheme.Ink with { A = 0.7f }, UiTheme.Ink with { A = 0 }] } },
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        });
        shade.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(shade);
        foreach (var who in cast)
        {
            var face = Envoy.Live.Of(Missions.RaceOf(who), tint(who), new Vector2I(Face, Face));
            face.Size = new Vector2(Face, Face);
            face.Visible = false;
            faces[who] = face;
            AddChild(face);
        }
        var column = Column(2);
        column.Alignment = BoxContainer.AlignmentMode.Center;
        column.Position = new Vector2(Face + Pad, 0);
        column.Size = new Vector2(Wide - Face - 2 * Pad, Face);
        AddChild(column);
        name = column.Add(Text("", size: 13, bold: true));
        words = column.Add(Text("", size: 14, wrap: true));
        words.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
    }

    public float? Bottom => Visible ? Position.Y + Size.Y : null;

    public void Say(MissionLine line)
    {
        waiting.Enqueue(line);
        if (!Visible) Next();
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) return;
        AcceptEvent();
        left = 0;
    }

    void Next()
    {
        if (!waiting.TryDequeue(out var line))
        {
            Visible = false;
            return;
        }
        var opening = !Visible;
        (Visible, Modulate) = (true, Colors.White);
        foreach (var (who, face) in faces) face.Visible = who == line.Who;
        name.Text = Missions.NameOf(line.Who);
        Paint(name, tint(line.Who));
        words.Text = Lang.T(line.Text);
        Speak(faces[line.Who], words, line);
        left = Linger + words.Text.Length * PerLetter;
        if (opening && !Settings.Current.ReduceMotion) FadeIn(this, Fade);
        Sfx.Play(Sound.Open);
    }

    public static void Speak(Envoy.Live face, Label words, MissionLine line)
    {
        var feeling = Enum.Parse<Feeling>(line.Mien.ToString());
        face.Mood(false, feeling);
        face.React(feeling, line.Mien switch
        {
            Mien.Joy => Gesture.Nod,
            Mien.Anger => Gesture.Lean,
            Mien.Doubt => Gesture.Tilt,
            Mien.Worry => Gesture.Shake,
            Mien.Awe => Gesture.Startle,
            _ => Gesture.None,
        });
        face.Speak(words, true);
    }

    public void Tick(double seconds, bool still)
    {
        if (!Visible) return;
        ProcessMode = still ? ProcessModeEnum.Disabled : ProcessModeEnum.Inherit;
        if (still) return;
        left -= seconds / (waiting.Count > 0 ? Hurry : 1);
        if (left > 0) return;
        if (waiting.Count > 0) Next();
        else if (Settings.Current.ReduceMotion || left < -Fade) Visible = false;
        else Modulate = Colors.White with { A = (float)Math.Clamp(1 + left / Fade, 0, 1) };
    }
}
