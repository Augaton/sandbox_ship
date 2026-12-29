using Godot;

namespace SandboxShip.Core;

public enum MusicTheme { None, Menu, Galaxy, Battle }

public static class Music
{
    public const double Level = 0.6;

    static MusicPlayer? player;

    public static void Attach(Node host)
    {
        if (player is not null || (Dev.Shot is not null && Dev.MusicRecord is null)) return;
        player = new MusicPlayer();
        host.AddChild(player);
    }

    public static void Play(MusicTheme theme) => player?.Request(theme);

    public static void Feel(IReadOnlyList<Sim.SimEvent> events, int beams, bool paused = false) => player?.Feel(events, beams, paused);

    public static void Sting(bool won) => player?.Sting(won);

    public static void Duck(double depth, double hold) => player?.DuckUnder(depth, hold);

    public static void SaveRecording() => player?.SaveRecording();
}

internal enum MusicMood { Menu, Galaxy, Calm, Fight }

internal sealed record MusicPiece(string File, double Loudness, double Tail = 0)
{
    public string Path => $"res://assets/music/{File}.ogg";

    public double Gain(double target) => Math.Pow(10, (target - Loudness) / 20);
}

internal static class MusicLibrary
{
    public static readonly MusicPiece
        Victory = new("victory", -11.8),
        Defeat = new("defeat", -11.0);

    static readonly Dictionary<MusicMood, MusicPiece[]> pieces = new()
    {
        [MusicMood.Menu] = [new("rise_of_spirit", -10.7, 5), new("heart_of_machine", -14.3, 3)],
        [MusicMood.Galaxy] = [new("through_space", -17.1, 14), new("nebula", -19.0, 4), new("a_new_journey", -18.4, 12)],
        [MusicMood.Calm] = [new("orbital_elevator", -17.7, 8), new("dark_city", -20.7), new("enemy_unknown", -18.0)],
        [MusicMood.Fight] = [new("orbital_colossus", -10.6), new("imminent_threat", -11.9), new("blackmoor_tides", -11.3)],
    };

    public static IReadOnlyList<MusicPiece> Of(MusicMood mood) => pieces[mood];

    public static double Target(MusicMood mood) => mood == MusicMood.Calm ? -18 : -15.6;

    public const double StingTarget = -13.5;

    public static MusicPiece After(MusicMood mood, MusicPiece? before, Random random)
    {
        var lot = Of(mood);
        if (before is null) return lot[0];
        var others = lot.Where(p => p != before).ToList();
        return others.Count == 0 ? before : others[random.Next(others.Count)];
    }
}

public partial class MusicPlayer : Node
{
    const double FirstFade = 4, CrossFade = 2.5, TurnFade = 4, ToFight = 2, ToCalm = 7, AfterBattle = 4;
    const double Prepare = 20, Settle = 6;
    const double Duck = 0.3, DuckIn = 0.5, DuckOut = 6;
    const double Hush = 0.5, HushIn = 0.3, HushOut = 1.5;

    sealed class Cue(MusicPiece piece, double from)
    {
        public readonly MusicPiece Piece = piece;
        public readonly double From = from;
        public AudioStream? Stream;
        public bool Failed;
    }

    sealed class Deck(AudioStreamPlayer player)
    {
        public readonly AudioStreamPlayer Player = player;
        public MusicMood Mood;
        public MusicPiece? Piece;
        public double Gain, Target, Speed;

        public double Position => Player.GetPlaybackPosition();
        public double Left => Player.Stream is { } s ? s.GetLength() - (Piece?.Tail ?? 0) - Position : 0;
    }

    readonly Deck[] decks = new Deck[3];
    readonly Dictionary<MusicMood, Cue> cues = [];
    readonly Dictionary<MusicMood, MusicPiece> last = [];
    readonly Dictionary<bool, Cue> stings = [];
    readonly MusicMix.Ducker under = new();
    readonly MusicMix.Gate fight = MusicMix.Fight();
    AudioStreamPlayer sting = null!;
    MusicTheme wanted = MusicTheme.None;
    AudioEffectRecord? recorder;
    double master, energy, intensity, duck = 1, hush = 1, sinceSting = 1e9, stingGain = 1, logged;
    bool started, paused, over;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        for (var i = 0; i < decks.Length; i++) decks[i] = new Deck(NewPlayer());
        sting = NewPlayer();
        if (Dev.MusicRecord is not null)
        {
            recorder = new AudioEffectRecord();
            AudioServer.AddBusEffect(0, recorder);
            recorder.SetRecordingActive(true);
        }
        Next(MusicMood.Menu);
    }

    public override void _ExitTree()
    {
        foreach (var p in decks.Select(d => d.Player).Append(sting))
        {
            p.Stop();
            p.Stream = null;
        }
        cues.Clear();
        stings.Clear();
    }

    AudioStreamPlayer NewPlayer()
    {
        var p = new AudioStreamPlayer();
        AddChild(p);
        return p;
    }

    public void Request(MusicTheme theme)
    {
        if (theme == MusicTheme.Battle)
        {
            energy = intensity = 0;
            over = false;
            fight.Reset();
            if (wanted != MusicTheme.Battle)
            {
                duck = 1;
                sinceSting = 1e9;
                foreach (var mood in new[] { MusicMood.Calm, MusicMood.Fight }) cues.Remove(mood);
            }
            Next(MusicMood.Calm);
            Next(MusicMood.Fight);
            foreach (var won in new[] { true, false })
            {
                if (!stings.ContainsKey(won)) stings[won] = Load(won ? MusicLibrary.Victory : MusicLibrary.Defeat);
            }
        }
        wanted = theme;
    }

    MusicMood? Mood() => wanted switch
    {
        MusicTheme.Menu => MusicMood.Menu,
        MusicTheme.Galaxy => MusicMood.Galaxy,
        MusicTheme.Battle => fight.Open ? MusicMood.Fight : MusicMood.Calm,
        _ => null,
    };

    static Cue Load(MusicPiece piece, double from = 0)
    {
        var cue = new Cue(piece, from);
        cue.Failed = ResourceLoader.LoadThreadedRequest(piece.Path) != Error.Ok;
        return cue;
    }

    static bool Loaded(Cue cue)
    {
        if (cue.Stream is not null) return true;
        if (cue.Failed) return false;
        switch (ResourceLoader.LoadThreadedGetStatus(cue.Piece.Path))
        {
            case ResourceLoader.ThreadLoadStatus.Loaded:
                cue.Stream = ResourceLoader.LoadThreadedGet(cue.Piece.Path) as AudioStream;
                cue.Failed = cue.Stream is null;
                break;
            case ResourceLoader.ThreadLoadStatus.InProgress:
                break;
            default:
                cue.Failed = true;
                break;
        }
        if (cue.Failed) GD.PushWarning($"Musique illisible : {cue.Piece.Path}");
        return cue.Stream is not null;
    }

    Cue Next(MusicMood mood)
    {
        if (cues.TryGetValue(mood, out var cue) && !cue.Failed) return cue;
        var piece = MusicLibrary.After(mood, cue?.Piece ?? last.GetValueOrDefault(mood), Random.Shared);
        return cues[mood] = Load(piece);
    }

    Deck? Current() => decks.FirstOrDefault(d => d.Target > 0 && d.Player.Playing);

    void Follow()
    {
        if (Mood() is not { } mood)
        {
            foreach (var d in decks) (d.Target, d.Speed) = (0, 1 / CrossFade);
            return;
        }
        var now = Current();
        if (now?.Mood == mood)
        {
            if (now.Left > Prepare) return;
            var next = Next(mood);
            if (now.Left <= TurnFade && Loaded(next)) Start(mood, TurnFade, false);
            return;
        }
        var fade = !started ? FirstFade
            : now is null ? CrossFade
            : mood == MusicMood.Fight ? ToFight
            : now.Mood == MusicMood.Fight && mood == MusicMood.Calm ? ToCalm
            : wanted != MusicTheme.Battle && now.Mood is MusicMood.Calm or MusicMood.Fight && sinceSting < 60 ? AfterBattle
            : CrossFade;
        Start(mood, fade, true);
    }

    void Start(MusicMood mood, double fade, bool revive)
    {
        var deck = revive ? decks.FirstOrDefault(d => d.Mood == mood && d.Player.Playing && d.Left > Prepare) : null;
        if (deck is null)
        {
            var cue = Next(mood);
            if (!Loaded(cue)) return;
            cues.Remove(mood);
            deck = decks.OrderBy(d => d.Player.Playing ? d.Gain : -1).First();
            Leave(deck);
            deck.Mood = mood;
            last[mood] = deck.Piece = cue.Piece;
            deck.Gain = 0;
            deck.Player.Stream = cue.Stream;
            deck.Player.VolumeDb = -80;
            deck.Player.Play((float)cue.From);
        }
        foreach (var d in decks) (d.Target, d.Speed) = (d == deck ? 1 : 0, 1 / fade);
        started = true;
    }

    void Leave(Deck deck)
    {
        if (deck.Player.Playing && deck.Piece is { } piece && deck.Left > Prepare * 2 && !cues.ContainsKey(deck.Mood))
        {
            cues[deck.Mood] = new Cue(piece, deck.Position) { Stream = deck.Player.Stream };
        }
        deck.Player.Stop();
        deck.Player.Stream = null;
        deck.Piece = null;
        deck.Gain = 0;
    }

    public void Feel(IReadOnlyList<Sim.SimEvent> events, int beams, bool isPaused)
    {
        paused = isPaused;
        foreach (var e in events)
        {
            energy += e switch
            {
                Sim.Hit => 0.012,
                Sim.Intercepted => 0.004,
                Sim.Destroyed { Radius: >= 40 } => 0.4,
                Sim.Destroyed { Kind: Sim.EntityKind.Ship or Sim.EntityKind.Structure } => 0.15,
                _ => 0,
            };
        }
        energy += beams * 0.0015;
    }

    public void DuckUnder(double depth, double hold) => under.Trigger(depth, hold);

    public void Sting(bool won)
    {
        over = true;
        energy = 0;
        fight.Reset();
        if (!stings.TryGetValue(won, out var cue)) stings[won] = cue = Load(won ? MusicLibrary.Victory : MusicLibrary.Defeat);
        if (cue.Stream is null && !cue.Failed) cue.Stream = ResourceLoader.LoadThreadedGet(cue.Piece.Path) as AudioStream;
        if (cue.Stream is null) return;
        stingGain = cue.Piece.Gain(MusicLibrary.StingTarget);
        sting.Stream = cue.Stream;
        sting.Play();
        sinceSting = 0;
    }

    public void SaveRecording()
    {
        if (recorder is null || Dev.MusicRecord is not string path) return;
        recorder.SetRecordingActive(false);
        var err = recorder.GetRecording()?.SaveToWav(path) ?? Error.Unavailable;
        GD.Print($"Enregistrement du son {path} : {err}");
    }

    public override void _Process(double delta)
    {
        var settings = Settings.Current;
        var volume = settings.Muted ? 0 : Math.Clamp(settings.MusicVolume, 0, 1) * Music.Level;
        master += (volume - master) * Math.Min(1, delta / 0.15);
        if (wanted != MusicTheme.Battle) paused = false;
        if (over) energy = 0;
        if (!paused) energy *= Math.Exp(-delta / Settle);
        intensity = 1 - Math.Exp(-energy);
        fight.Update(intensity, paused ? 0 : delta);
        sinceSting += delta;
        duck = MusicMix.Follow(duck, sting.Playing || sinceSting < 0.3 ? Duck : 1, delta, DuckIn, DuckOut);
        hush = MusicMix.Follow(hush, paused ? Hush : 1, delta, HushIn, HushOut);
        var level = master * Math.Min(duck, under.Update(delta)) * hush;
        Follow();
        foreach (var d in decks)
        {
            if (d.Piece is null) continue;
            d.Gain = MusicMix.Follow(d.Gain, d.Target, delta * d.Speed, 1, 1);
            if (!d.Player.Playing || (d.Gain <= 0 && d.Target <= 0))
            {
                Leave(d);
                continue;
            }
            d.Player.VolumeDb = Decibels(MusicMix.Fade(d.Gain) * level * d.Piece.Gain(MusicLibrary.Target(d.Mood)));
        }
        sting.VolumeDb = Decibels(master * stingGain);
        if (recorder is not null && (logged += delta) >= 2)
        {
            logged = 0;
            var playing = string.Join(", ", decks.Where(d => d.Piece is not null).Select(d => $"{d.Mood} {d.Piece!.File} {d.Gain:F2} à {d.Position:F1} s"));
            GD.Print($"Musique {Time.GetTicksMsec() / 1000.0:F1} s : {playing}, intensité {intensity:F2}");
        }
    }

    static float Decibels(double level) => Mathf.LinearToDb((float)Math.Max(level, 1e-5));
}
