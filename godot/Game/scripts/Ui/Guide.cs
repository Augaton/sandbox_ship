// A tutorial's card: one thing taught at a time, each step done by doing it (seen in the commands
// the player sends, or in the game), each one passable, the tutorial left at any moment. The
// battle's (Tutorial.cs) and the campaign's (CampaignTutorial.cs) fill it with their steps; the
// keys a step names stand out in amber.
using System.Text;
using Godot;
using SandboxShip.Core;

namespace SandboxShip.Ui;

public abstract partial class Guide : CanvasLayer
{
    /// <summary>What a step asks, and how the tutorial knows it is done; `Keys`, the keys its text names, as written in it.</summary>
    protected sealed record Step(string Title, string Text, Func<bool> Done, string[]? Keys = null, Func<Rect2?>? Spot = null);

    /// <summary>A step whose holes are keys: the card shows them in amber.</summary>
    protected static Step Keyed(string title, FormattableString text, Func<bool> done, Func<Rect2?>? spot = null) =>
        new(title, text.ToString(), done, [.. text.GetArguments().Select(a => a?.ToString() ?? "")], spot);

    protected readonly List<Step> Steps = [];
    /// <summary>What the player has done, by name, from the commands that went through.</summary>
    protected readonly HashSet<string> Did = [];
    int current;
    protected PanelContainer Card { get; private set; } = null!;
    Label count = null!, title = null!;
    /// <summary>The step's text, translated here (Shown) rather than by the control: its keys are colored in the language shown.</summary>
    RichTextLabel text = null!;
    Button pass = null!;
    readonly Beacon beacon = new();
    bool closed;

    /// <summary>The card's last words, once every step is done.</summary>
    protected abstract string Ending { get; }

    /// <summary>"Quitter le didacticiel": back to the menu.</summary>
    protected abstract void Leave();

    protected virtual bool Covered => false;

    /// <summary>Every step is done.</summary>
    protected virtual void Finished() { }

    /// <summary>Where the card ends, down the screen: the battle's toasts come under it.</summary>
    public float Bottom => Card.Position.Y + Card.Size.Y;

    /// <summary>Builds the card, `width` pixels wide, top left under the top bar; the steps are in place by then.</summary>
    protected void BuildCard(float width = 400)
    {
        Layer = 2;
        var root = new Control { Theme = UiTheme.Get(), MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        root.AddChild(beacon);
        Card = HudKit.Panel(16, 12, Palette.Accent with { A = 0.6f });
        Card.Position = new Vector2(8, 52);
        Card.CustomMinimumSize = new Vector2(width, 0);
        root.AddChild(Card);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 6);
        Card.AddChild(column);
        count = HudKit.Text("", Palette.Muted, 13);
        column.AddChild(count);
        title = HudKit.Text("", Palette.Accent, 17, bold: true);
        column.AddChild(title);
        text = new RichTextLabel
        {
            BbcodeEnabled = true, FitContent = true, ScrollActive = false, AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = Control.MouseFilterEnum.Ignore, AutoTranslateMode = AutoTranslateModeEnum.Disabled,
            CustomMinimumSize = new Vector2(width - 32, 0),
        };
        // A label's room between lines, as the card had.
        text.AddThemeConstantOverride("line_separation", 3);
        column.AddChild(text);
        var buttons = new HBoxContainer();
        buttons.AddThemeConstantOverride("separation", 8);
        column.AddChild(buttons);
        pass = HudKit.Button("Passer", Next, "Passer cette étape", 34);
        buttons.AddChild(pass);
        buttons.AddChild(HudKit.Button("Quitter le didacticiel", Leave, "Retour au menu", 34));
        ShowStep();
    }

    public override void _Process(double delta)
    {
        if (current < Steps.Count && Steps[current].Done()) Next();
        Card.Visible = !closed && !Covered;
        beacon.Show(Card.Visible && current < Steps.Count ? Steps[current].Spot?.Invoke() : null);
    }

    /// <summary>Shows step `index` (from 0) at once, those before it left behind: a dev run's start further on.</summary>
    protected void SkipTo(int index)
    {
        current = Math.Clamp(index, 0, Steps.Count);
        ShowStep();
    }

    protected void Finish()
    {
        if (current < Steps.Count) SkipTo(Steps.Count);
    }

    void Next()
    {
        if (current >= Steps.Count)
        {
            closed = true;
            return;
        }
        current++;
        Sfx.Play(Sound.Built, 0, 0.5);
        ShowStep();
    }

    void ShowStep()
    {
        if (current >= Steps.Count)
        {
            count.Text = "Didacticiel terminé";
            Finished();
            title.Text = "Bravo";
            pass.Text = "Fermer";
            pass.TooltipText = "";
        }
        else
        {
            count.Text = $"Didacticiel, étape {current + 1} sur {Steps.Count}";
            title.Text = Steps[current].Title;
        }
        text.Text = Shown();
        // As tall as this step's text, no taller: the campaign's card stands on the bottom of the screen.
        Card.ResetSize();
        HudKit.FadeIn(Card, 0.2);
    }

    /// <summary>The language changed: the text, translated here, follows it as the labels do.</summary>
    public override void _Notification(int what)
    {
        if (what != NotificationTranslationChanged || text is null) return;
        text.Text = Shown();
        Card.ResetSize();
    }

    /// <summary>
    /// The step's text in the language shown, its keys in amber. Each key is found in the translated
    /// text as its own translation (the catalog translates a key alike, alone or inside a sentence):
    /// a whole word, once, wherever the translation put it.
    /// </summary>
    string Shown()
    {
        var done = current >= Steps.Count;
        var shown = Lang.T(done ? Ending : Steps[current].Text);
        var marks = new List<(int At, int Length)>();
        foreach (var key in done ? [] : Steps[current].Keys ?? [])
        {
            var k = Lang.T(key);
            for (var at = shown.IndexOf(k, StringComparison.Ordinal); at >= 0 && k.Length > 0; at = shown.IndexOf(k, at + 1, StringComparison.Ordinal))
            {
                var end = at + k.Length;
                var whole = (at == 0 || !char.IsLetterOrDigit(shown[at - 1])) && (end == shown.Length || !char.IsLetterOrDigit(shown[end]));
                if (!whole || marks.Exists(m => at < m.At + m.Length && m.At < end)) continue;
                marks.Add((at, k.Length));
                break;
            }
        }
        marks.Sort();
        var b = new StringBuilder(shown.Length + marks.Count * 24);
        var from = 0;
        foreach (var (at, length) in marks)
        {
            b.Append(Escape(shown[from..at])).Append(KeyColor).Append(Escape(Unbroken(shown.Substring(at, length)))).Append("[/color]");
            from = at + length;
        }
        return b.Append(Escape(shown[from..])).ToString();
    }

    /// <summary>The keys' tag, in the accent's color: a tag, not a text to translate.</summary>
    static readonly string KeyColor = string.Concat("[color=#", Palette.Accent.ToHtml(false), "]");

    /// <summary>A key kept on one line ("Ctrl + clic droit"); a list of them may still wrap after its commas.</summary>
    static string Unbroken(string key) => string.Join(", ", key.Split(", ").Select(k => k.Replace(' ', '\u00A0')));

    /// <summary>A text shown as written: its brackets are not tags.</summary>
    static string Escape(string s) => s.Replace("[", "[lb]");
}
