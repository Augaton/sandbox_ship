// The bar over a replay played (Sim/Replays.cs), in place of the battle's HUD: what it is, where it
// stands, and how to watch it: pause, speeds up to ×8, back or ahead 30 s, a clickable timeline to
// any moment (back replays fast from the start, since a step cannot be undone), whose eyes (or none
// of the fog), from the start again, back to the menu. No order can be given: the battle is the one
// recorded. At the end it says whether it came out as recorded.
using Godot;
using SandboxShip.Battle;
using SandboxShip.Core;
using SandboxShip.Sim.Data;

namespace SandboxShip.Ui;

public partial class ReplayBar : CanvasLayer
{
    static readonly double[] Speeds = [1, 2, 4, 8];
    const int Size = 28;

    readonly BattleScreen scene;
    Label clock = null!, note = null!;
    HudTile pause = null!;
    Button speed = null!;
    Control track = null!;
    ColorRect fill = null!;
    /// <summary>The end's word is showing; noted: the profile counted this replay, once whatever the jumps back.</summary>
    bool ended, noted;

    public ReplayBar(BattleScreen scene) => this.scene = scene;

    public override void _Ready()
    {
        Layer = 2;
        var root = new Control { Theme = UiTheme.Hud(), MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        var panel = HudKit.Plate(8, 6);
        panel.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        panel.GrowHorizontal = Control.GrowDirection.Both;
        panel.OffsetTop = 8;
        root.AddChild(panel);
        var column = HudKit.Column(5);
        panel.AddChild(column);
        var row = HudKit.Row(4);
        column.AddChild(row);
        var replay = scene.Replay!.Replay;
        HudTile Tile(OrderGlyph glyph, Action act, string tip)
        {
            var t = row.Add(new HudTile(Glyphs.Of(glyph), Palette.Text, act).Sized(Size, Size));
            t.TooltipText = tip;
            return t;
        }
        Button Small(string text, Action act, string tip)
        {
            var b = row.Add(HudKit.Button(text, act, tip, Size));
            b.AddThemeFontSizeOverride("font_size", 14);
            return b;
        }
        pause = Tile(OrderGlyph.Pause, scene.TogglePause, $"Pause ({Bindings.Label(Bindings.Pause)})");
        speed = Small("×1", () => StepSpeed(1), "Vitesse : clic, plus vite ; clic droit, moins vite");
        speed.CustomMinimumSize = new Vector2(42, Size);
        speed.GuiInput += ev =>
        {
            if (ev is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }) return;
            speed.AcceptEvent();
            StepSpeed(-1);
        };
        Small("−30 s", () => scene.SeekTo(scene.World.Time - 30), "Reculer de 30 secondes (la bataille rejoue vite depuis le début)");
        Small("+30 s", () => scene.SeekBy(30), "Avancer de 30 secondes, sans les explosions ni les sons");
        clock = HudKit.Text("", Palette.Text, 13);
        clock.CustomMinimumSize = new Vector2(112, 0);
        clock.HorizontalAlignment = HorizontalAlignment.Center;
        clock.TooltipText = ReplayStore.Title(replay);
        clock.MouseFilter = Control.MouseFilterEnum.Stop;
        row.AddChild(clock);
        row.AddChild(View(replay));
        Tile(OrderGlyph.Again, () => scene.Restart(), "Revoir depuis le début");
        Tile(OrderGlyph.Close, scene.ToMenu, "Retour au menu (Échap)");

        track = new Control { CustomMinimumSize = new Vector2(0, 8), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Stop, TooltipText = "La barre du temps : cliquer pour aller à ce moment de la bataille" };
        var back = new ColorRect { Color = Palette.Raised, MouseFilter = Control.MouseFilterEnum.Ignore };
        back.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        track.AddChild(back);
        fill = new ColorRect { Color = Palette.Accent with { A = 0.85f }, MouseFilter = Control.MouseFilterEnum.Ignore };
        track.AddChild(fill);
        track.GuiInput += Scrub;
        column.AddChild(track);

        note = HudKit.Text("", Palette.Muted, 12, wrap: true);
        VersionNote(replay);
        column.AddChild(note);
        // Checking the screen: --skip jumps ahead, --speed plays faster.
        if (Dev.Skip > 0) scene.SeekBy(Dev.Skip);
        if (Dev.Speed > 0) scene.SetSpeed(Dev.Speed);
    }

    void StepSpeed(int step)
    {
        var i = Math.Max(0, Array.IndexOf(Speeds, scene.Speed));
        scene.SetSpeed(Speeds[(i + step + Speeds.Length) % Speeds.Length]);
    }

    /// <summary>Whose eyes the replay is watched through, each side's fog, or none at all.</summary>
    OptionButton View(Sim.Replay replay)
    {
        var view = new OptionButton { FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(118, Size), TooltipText = "Voir la bataille avec le brouillard d'un camp, ou tout voir", AccessibilityName = "Vue" };
        view.AddThemeFontSizeOverride("font_size", 14);
        view.AddItem("Tout voir");
        var sides = new List<Side?> { null };
        foreach (var slot in replay.Options.Slots)
        {
            view.AddItem($"Vue {Factions.Defs[slot.Race].Name}");
            sides.Add(slot.Side);
        }
        view.Selected = Math.Max(0, sides.IndexOf(replay.Player));
        view.ItemSelected += i => scene.ViewAs(sides[(int)i]);
        return view;
    }

    public override void _Process(double delta)
    {
        var player = scene.Replay!;
        var total = player.Replay.Seconds;
        clock.Text = $"{Time(scene.World.Time)} / {Time(total)}{(scene.Seeking ? " »" : "")}";
        pause.Show(Glyphs.Of(scene.Paused ? OrderGlyph.Play : OrderGlyph.Pause));
        pause.Set(new HudTile.Look("", "", 0, 0, 0, scene.Paused));
        var frac = total > 0 ? Math.Clamp(scene.World.Time / total, 0, 1) : 0;
        fill.Position = Vector2.Zero;
        fill.Size = new Vector2((float)(track.Size.X * frac), track.Size.Y);
        speed.Text = $"×{HudKit.N(scene.Speed)}";
        HudKit.Outline(speed, scene.Speed != 1 ? Palette.Accent : null);
        if (!player.Over)
        {
            // Back before the end (the timeline, −30 s): the end's word goes until the end comes again.
            if (ended)
            {
                ended = false;
                VersionNote(player.Replay);
            }
            return;
        }
        if (ended) return;
        ended = true;
        if (player.Faithful == true && !noted)
        {
            noted = true;
            PlayerProfile.Moment(Sim.Profiles.Moment.Replay);
        }
        note.Visible = true;
        note.Text = player.Faithful == true ? "Fin de la rediffusion."
            : "Cette rediffusion ne rejoue plus la bataille enregistrée : elle vient sans doute d'une autre version du jeu.";
        note.AddThemeColorOverride("font_color", player.Faithful == true ? Palette.Ok : Palette.Danger);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (!e.IsActionPressed("ui_cancel")) return;
        GetViewport().SetInputAsHandled();
        scene.ToMenu();
    }

    /// <summary>The note under the bar while the replay plays: shown only for a replay of another version.</summary>
    void VersionNote(Sim.Replay replay)
    {
        note.AddThemeColorOverride("font_color", Palette.Muted);
        note.Visible = replay.Version != Menu.Version;
        note.Text = $"Enregistrée avec la version {replay.Version} du jeu : elle peut ne pas rejouer exactement la même bataille.";
    }

    /// <summary>Click on the timeline: jump to that moment of the battle (back replays fast from the start).</summary>
    void Scrub(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } mb && track.Size.X > 0)
            scene.SeekTo(Math.Clamp(mb.Position.X / track.Size.X, 0, 1) * scene.Replay!.Replay.Seconds);
    }

    /// <summary>A battle's clock: "3:07", "1:02:45".</summary>
    static string Time(double seconds)
    {
        var s = (int)seconds;
        return s >= 3600 ? $"{s / 3600}:{s % 3600 / 60:00}:{s % 60:00}" : $"{s / 60}:{s % 60:00}";
    }
}
