// The chat of a game played over the network (Session.Chat, Sim/Net/Chat.cs). In the lobby, all of
// it over the line to write, in the room the lobby leaves under its players; in battle and on the
// galaxy, the last lines over the view, fading after a while, and a line to write that Entrée
// opens, Entrée sends and Échap closes. Plain text only: nothing in it is read as markup.
using Godot;
using SandboxShip.Core;
using SandboxShip.Network;
using SandboxShip.Sim.Net;

namespace SandboxShip.Ui;

public partial class ChatBox : CanvasLayer
{
    /// <summary>Seconds a line stays over the view, then the time it takes to fade out.</summary>
    const double Shown = 8, Fading = 1.5;
    /// <summary>Lines shown over the view, and with the line to write open.</summary>
    const int Few = 5, Many = 12;
    const float Wide = 440;

    /// <summary>In the lobby, where it goes on screen, null for nowhere; otherwise the overlay of a battle or of the galaxy.</summary>
    readonly Func<Rect2?>? place;
    bool Lobby => place is not null;
    /// <summary>The lobby's lines, each name in its seat's color.</summary>
    RichTextLabel? log;
    int seen = -1;
    /// <summary>Overlay: how far above the bottom of the screen its last line sits, clear of the HUD.</summary>
    readonly float bottom;
    VBoxContainer lines = null!;
    LineEdit input = null!;
    Control frame = null!;
    int version = -1;
    bool open;

    public ChatBox(float bottom = 24)
    {
        this.bottom = bottom;
        Layer = 8;
    }

    /// <summary>The lobby's, at the place asked for each frame.</summary>
    public ChatBox(Func<Rect2?> place) : this() => this.place = place;

    public override void _Ready()
    {
        var root = new Control { Theme = Lobby ? Menu.LobbyTheme : UiTheme.Get(), MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        // As the lobby around it (Menu.Dress).
        if (Lobby) root.TextureFilter = CanvasItem.TextureFilterEnum.Linear;
        AddChild(root);
        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 6);
        input = new LineEdit
        {
            PlaceholderText = Lobby ? "Écrire aux autres joueurs, Entrée envoie" : "Message (Entrée : envoyer, Échap : fermer)",
            MaxLength = Chat.MaxText, AccessibilityName = "Message aux autres joueurs", Visible = Lobby,
            CustomMinimumSize = new Vector2(0, 36),
        };
        input.TextSubmitted += Submit;
        input.GuiInput += e =>
        {
            if (e is not InputEventKey { Pressed: true, Keycode: Key.Escape }) return;
            input.AcceptEvent();
            if (Lobby) input.ReleaseFocus();
            else Close();
        };
        if (Lobby)
        {
            log = new RichTextLabel { BbcodeEnabled = false, ScrollFollowing = true, SizeFlagsVertical = Control.SizeFlags.ExpandFill, AccessibilityName = "Discussion" };
            log.AddThemeFontSizeOverride("normal_font_size", 16);
            column.AddChild(new ColorRect { Color = Palette.Line, CustomMinimumSize = new Vector2(0, 1), MouseFilter = Control.MouseFilterEnum.Ignore });
            column.AddChild(log);
        }
        else
        {
            lines = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            lines.AddThemeConstantOverride("separation", 2);
            column.AddChild(lines);
        }
        column.AddChild(input);
        frame = column;
        root.AddChild(column);
        if (Lobby) return;
        void Place()
        {
            var size = root.Size;
            var h = column.GetCombinedMinimumSize().Y;
            column.Size = new Vector2(Math.Min(Wide, size.X - 32), h);
            column.Position = new Vector2(16, size.Y - h - bottom);
        }
        root.Resized += Place;
        column.Resized += Place;
        column.MinimumSizeChanged += Place;
        Place();
    }

    public override void _Process(double delta)
    {
        if (Session.Current is not { } s)
        {
            frame.Visible = false;
            return;
        }
        if (place is not null)
        {
            Follow(s);
            return;
        }
        frame.Visible = true;
        if (s.Chat.Version != version)
        {
            version = s.Chat.Version;
            Fill(s.Chat);
        }
        Fade(s);
    }

    /// <summary>The lobby's: at its place, written anew when a line comes or when a player changes name or color.</summary>
    void Follow(Session s)
    {
        var at = place!();
        frame.Visible = at is not null;
        // A lobby just rebuilt has not laid its room out yet: the chat stays where it was.
        if (at is { } rect && rect.HasArea()) (frame.Position, frame.Size) = (rect.Position, rect.Size);
        if (s.Room is not { } room || (s.Chat.Version, Session.Changes) == (version, seen)) return;
        (version, seen) = (s.Chat.Version, Session.Changes);
        log!.Clear();
        for (var i = 0; i < s.Chat.Lines.Count; i++)
        {
            var line = s.Chat.Lines[i];
            if (i > 0) log.Newline();
            if (line.Who.Length == 0)
            {
                Write(Lang.T(line.Text), Palette.Muted);
                continue;
            }
            var member = room.Members.Find(m => m.Name == line.Who);
            Write($"{(member?.Peer == s.Me ? Lang.T("Toi") : line.Who)} : ", Menu.PlayerColor(room.Lobby, member?.Peer));
            Write(line.Text, Palette.Text);
        }
        if (s.Chat.Lines.Count == 0) Write(Lang.T("Personne n'a encore rien écrit."), Palette.Muted);

        void Write(string text, Color color)
        {
            log.PushColor(color);
            log.AddText(text);
            log.Pop();
        }
    }

    /// <summary>Entrée, when nothing else took it: opens the line to write over the view.</summary>
    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (Lobby || open || e is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.Enter or Key.KpEnter } || Session.Current is null) return;
        GetViewport().SetInputAsHandled();
        open = true;
        input.Visible = true;
        input.GrabFocus();
        Fill(Session.Current.Chat);
    }

    void Submit(string text)
    {
        Session.Current?.Say(text);
        input.Clear();
        if (!Lobby) Close();
    }

    void Close()
    {
        open = false;
        input.ReleaseFocus();
        input.Visible = false;
        if (Session.Current is { } s) Fill(s.Chat);
    }

    /// <summary>The newest lines, each its author's name then its text; the game's own lines muted.</summary>
    void Fill(ChatLog log)
    {
        foreach (var child in lines.GetChildren()) child.QueueFree();
        var all = log.Lines;
        var n = open ? Many : Few;
        for (var i = Math.Max(0, all.Count - n); i < all.Count; i++)
        {
            var line = all[i];
            var label = UiTheme.Text(line.Who.Length > 0 ? $"{line.Who} : {line.Text}" : line.Text, line.Who.Length > 0 ? Palette.Text : Palette.Muted, 14);
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.MouseFilter = Control.MouseFilterEnum.Ignore;
            label.SetMeta("at", line.At);
            // Readable over the ships passing under it.
            label.AddThemeConstantOverride("outline_size", 4);
            label.AddThemeColorOverride("font_outline_color", Palette.Bg);
            lines.AddChild(label);
        }
    }

    /// <summary>Over the view, a line fades out some seconds after it came, unless the line to write is open.</summary>
    void Fade(Session s)
    {
        foreach (var child in lines.GetChildren())
        {
            if (child is not Label label) continue;
            var age = s.Clock - (double)label.GetMeta("at");
            var a = open ? 1 : age < Shown ? 1 : Math.Max(0, 1 - (age - Shown) / Fading);
            label.Modulate = new Color(1, 1, 1, (float)a);
        }
    }
}
