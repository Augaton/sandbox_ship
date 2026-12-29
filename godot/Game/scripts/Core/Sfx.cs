// Sound effects. Recordings from two of Kenney's packs (assets/sounds, CC0) where synthesis
// sounded thin: the interface, the shots, the hits, the explosions. Synthesis in code for the
// rest, in the manner called "Coque": a strike, a body and a tail, struck metal, a room behind.
// Chosen in the workshop "Sons et musique" (direction E), whose engine this ports line for line.
// Each sound is rendered once at load: its dry part in stereo copies at a few pan positions, its
// room in one stereo stream played beside it, each through a pool of players.
using Godot;
using SandboxShip.Sim.Data;

namespace SandboxShip.Core;

public enum Sound
{
    Bullet, Laser, Torpedo, Ray, Hit, Shield, Explosion, BigExplosion, Ability, Beam, Alert, Built, Click,
    // Not in the web version: a portal opening, and the horn that greets a titan or a leviathan.
    Warp, Horn,
    // This version's weapons: a burst cannon's round, a swarm missile leaving, an ion bolt, a round
    // of point defense meeting what it shot at.
    Burst, Missile, Ion, Intercept,
    // A railgun's slug leaving.
    Rail,
    // Two hulls running into each other.
    Crash,
    // The interface: the pointer coming on a button, a main action, a box ticked and unticked, a
    // slider's step, a disabled button pressed, a screen or a dialog opening and closing.
    Hover, Confirm, ToggleOn, ToggleOff, Tick, Denied, Open, Close,
    ArmCharge, ArmStrike,
}

/// <summary>Lets a sound through at most once per its gap.</summary>
public sealed class Limiter(IReadOnlyDictionary<Sound, double> gaps)
{
    readonly Dictionary<Sound, double> last = [];

    public bool Allow(Sound sound, double now)
    {
        if (last.TryGetValue(sound, out var t) && now - t < gaps.GetValueOrDefault(sound)) return false;
        last[sound] = now;
        return true;
    }
}

/// <summary>
/// The mixing rules of the effects, as plain curves (checked by `Check`, run by --sfx-dump): a repeated
/// sound varies a little, a sound far from the camera is quieter and duller, the big calls make the
/// music step back. From the workshop's board "Le mélange en jeu".
/// </summary>
internal static class SfxMix
{
    /// <summary>A sound's pitch is drawn within this many semitones either way, its level within this share of itself either way (centred, so the mix keeps its level).</summary>
    public const double VarySemitones = 0.4, VaryLevel = 0.06;

    /// <summary>Pitch factor and level factor from two draws of 0 to 1.</summary>
    public static (double Pitch, double Level) Vary(double a, double b) => (Math.Pow(2, (2 * a - 1) * VarySemitones / 12), 1 + (2 * b - 1) * VaryLevel);

    /// <summary>
    /// How far a sound is, 0 (near) to 1: from the zoom (1 or more is as near as it gets) and from how far
    /// off the screen's centre it is (0 at the centre, 1 at the edge).
    /// </summary>
    public static double Far(double zoom, double offCentre)
    {
        var z = Math.Clamp(zoom, 0, 1);
        return Math.Clamp((1 - z) * 0.75 + Math.Clamp(offCentre, 0, 1) * 0.35 * (1 - z * 0.5), 0, 1);
    }

    /// <summary>Low-pass cutoff of a far sound, in Hz: open at 0, 1.3 kHz at 1, geometric between.</summary>
    public static double Cutoff(double far) => 18000 * Math.Pow(1300 / 18000.0, far);

    /// <summary>Shares of its level the direct sound keeps, and the room gains, at a distance.</summary>
    public static double Direct(double far) => 1 - 0.45 * far;
    public static double Room(double far) => 1 + 1.5 * far;

    /// <summary>Filter buses, each at a third more of the way far: a sound plays on the nearest, or on none when it is near.</summary>
    public const int FarBuses = 3;
    public static int Bus(double far) => Math.Clamp((int)Math.Round(far * FarBuses), 0, FarBuses);
    public static double BusFar(int bus) => (double)bus / FarBuses;

    /// <summary>The big calls that make the music step back: how far down (share of its level) and for how long it holds, in seconds.</summary>
    public static readonly Dictionary<Sound, (double Depth, double Hold)> Ducks = new()
    {
        [Sound.Horn] = (0.45, 1.4), [Sound.BigExplosion] = (0.5, 1.4), [Sound.Alert] = (0.7, 0.6), [Sound.Warp] = (0.7, 0.6),
        [Sound.ArmStrike] = (0.5, 1.4),
    };

    /// <summary>A call played at a share of its volume (a far one) steps the music back by that share of its depth.</summary>
    public static double Depth(double depth, double gain) => 1 - (1 - depth) * Math.Clamp(gain, 0, 1);

    /// <summary>The rules on values: draws within bounds, far at the near end as the game was, cutoffs, gains and the duck's curve.</summary>
    public static bool Check()
    {
        var ok = true;
        var random = new Random(1);
        double lo = 9, hi = 0, glo = 9, ghi = 0, power = 0;
        const int Draws = 10000;
        for (var i = 0; i < Draws; i++)
        {
            var (pitch, level) = Vary(random.NextDouble(), random.NextDouble());
            (lo, hi, glo, ghi, power) = (Math.Min(lo, pitch), Math.Max(hi, pitch), Math.Min(glo, level), Math.Max(ghi, level), power + level * level);
        }
        var semis = (12 * Math.Log2(lo), 12 * Math.Log2(hi));
        ok &= semis.Item1 >= -0.4001 && semis.Item2 <= 0.4001 && glo >= 0.94 && ghi <= 1.06 && Math.Abs(10 * Math.Log10(power / Draws)) < 0.05;
        ok &= Vary(0.5, 0.5) == (1, 1);
        GD.Print($"Variations : hauteur de {semis.Item1:F3} à {semis.Item2:F3} demi-ton, niveau de {glo:F3} à {ghi:F3}, puissance moyenne {10 * Math.Log10(power / Draws):+0.000;-0.000} dB sur {Draws} tirages");
        ok &= Far(1, 0) == 0 && Far(3, 0) == 0 && Bus(Far(1, 0)) == 0;
        GD.Print("Distance (le zoom 1 au centre est le son d'avant) :");
        foreach (var zoom in new[] { 1.0, 0.75, 0.5, 0.25 })
        {
            foreach (var off in new[] { 0.0, 0.5, 1.0 })
            {
                var far = Far(zoom, off);
                ok &= far >= 0 && far <= 1 && Cutoff(far) >= 1299 && Cutoff(far) <= 18001;
                GD.Print($"  zoom {zoom:F2}, d={off:F1} : far {far:F2} ({Cutoff(far):F0} Hz, direct {Direct(far):F2}, salle {Room(far):F2}, bus {Bus(far)})");
            }
        }
        ok &= Math.Abs(Cutoff(0) - 18000) < 1e-6 && Math.Abs(Cutoff(1) - 1300) < 1e-6 && Direct(0) == 1 && Room(0) == 1;
        // Each far step is the same distance of the way down in pitch, and farther is never louder nor brighter.
        for (var f = 0.0; f < 1; f += 0.01) ok &= Cutoff(f + 0.01) < Cutoff(f) && Direct(f + 0.01) < Direct(f);
        GD.Print(ok ? "Mélange des bruitages : OK" : "Mélange des bruitages : ÉCHEC");
        return ok;
    }
}

public static partial class Sfx
{
    /// <summary>Shortest gap between two plays of a sound, in ms: a battle fires hundreds of shots.</summary>
    static readonly Dictionary<Sound, double> Gap = new()
    {
        [Sound.Bullet] = 45, [Sound.Laser] = 60, [Sound.Torpedo] = 120, [Sound.Ray] = 150, [Sound.Hit] = 50, [Sound.Shield] = 70,
        [Sound.Explosion] = 90, [Sound.BigExplosion] = 250, [Sound.Ability] = 120, [Sound.Beam] = 300, [Sound.Alert] = 1500,
        [Sound.Built] = 400, [Sound.Click] = 30, [Sound.Warp] = 400, [Sound.Horn] = 2500,
        [Sound.Burst] = 40, [Sound.Missile] = 70, [Sound.Ion] = 90, [Sound.Intercept] = 60, [Sound.Rail] = 120, [Sound.Crash] = 160,
        [Sound.Hover] = 40, [Sound.Confirm] = 120, [Sound.ToggleOn] = 60, [Sound.ToggleOff] = 60, [Sound.Tick] = 45, [Sound.Denied] = 250,
        [Sound.Open] = 150, [Sound.Close] = 150,
        [Sound.ArmCharge] = 150, [Sound.ArmStrike] = 250,
    };

    /// <summary>
    /// Decibels each sound is brought to once rendered, its room in: the loudness of the sound it
    /// replaced (the RMS of its loudest 100 ms, as the workshop matched them), so that the mix
    /// stays as it was tuned. The interface and the notices come within 1 to 3 LU of the menu's
    /// music (-26 LUFS) at the default volumes, a big battle at the music's loudness; measured
    /// with tools/loudness.py on --sfx-dump and --music-dump.
    /// </summary>
    static readonly Dictionary<Sound, double> Level = new()
    {
        [Sound.Bullet] = -10.0, [Sound.Laser] = -31.1, [Sound.Torpedo] = -19.3, [Sound.Ray] = -19.3, [Sound.Hit] = -26.5, [Sound.Shield] = -37.9,
        [Sound.Explosion] = -12.8, [Sound.BigExplosion] = -6.0, [Sound.Ability] = -7.2, [Sound.Beam] = -5.9, [Sound.Alert] = 4.4,
        [Sound.Built] = -1.0, [Sound.Click] = 7.9, [Sound.Warp] = -13.5, [Sound.Horn] = -4.9,
        [Sound.Burst] = -4.8, [Sound.Missile] = -16.0, [Sound.Ion] = -19.0, [Sound.Intercept] = -27.7, [Sound.Rail] = -12.0, [Sound.Crash] = -9.5,
        [Sound.Hover] = -13.1, [Sound.Confirm] = -13.5, [Sound.ToggleOn] = -10.5, [Sound.ToggleOff] = -11.4, [Sound.Tick] = 2.0, [Sound.Denied] = -7.5,
        [Sound.Open] = -12.2, [Sound.Close] = -12.7,
    };

    /// <summary>The hum's level, in decibels, brought to the one it replaced as the sounds are.</summary>
    const double HumLevel = -2.3;

    const int Rate = 44100;
    /// <summary>Stereo copies of each sound's dry part, from hard left to hard right.</summary>
    const int PanSteps = 9;
    /// <summary>Sounds at once; past that, the oldest is cut.</summary>
    const int Voices = 32;
    /// <summary>Rooms at once, beside the sounds; past that, the oldest room is cut (its sound plays on).</summary>
    const int Rooms = 16;

    static readonly Limiter limiter = new(Gap);
    static readonly Dictionary<(Sound, int), AudioStreamWav> streams = [];
    static readonly Dictionary<Sound, AudioStreamWav> roomStreams = [];
    static readonly AudioStreamPlayer[] players = new AudioStreamPlayer[Voices];
    static readonly ulong[] startedAt = new ulong[Voices];
    static readonly AudioStreamPlayer[] rooms = new AudioStreamPlayer[Rooms];
    static readonly ulong[] roomStartedAt = new ulong[Rooms];
    static bool attached;
    /// <summary>Every sound rendered (while the game loads, see Attach); until then, none plays.</summary>
    static volatile bool ready;
    static volatile bool quitting;
    /// <summary>The calls that must be heard to the end (horn, alert, built): their own players, which a battle's fire cannot take.</summary>
    static readonly AudioStreamPlayer[] calls = new AudioStreamPlayer[3];
    static readonly ulong[] callStartedAt = new ulong[3];
    static readonly AudioStreamPlayer[] arms = new AudioStreamPlayer[4];
    static readonly ulong[] armStartedAt = new ulong[4];

    /// <summary>
    /// The held hum of continuous beams: one loop on two players of its own, one heard on the left
    /// and one on the right, panned by their volumes so that it moves without a click.
    /// </summary>
    static readonly AudioStreamPlayer[] hum = new AudioStreamPlayer[2];
    static double humLevel, humPan;
    /// <summary>The hum's loop, in seconds: every partial makes whole cycles in it, so it joins up seamlessly.</summary>
    const double HumLength = 1;

    /// <summary>
    /// Creates the players under `host`, which stays for the whole session, and gives every
    /// control its interface sounds as it comes (Hook).
    /// </summary>
    public static void Attach(Node host)
    {
        if (attached) return;
        attached = true;
        var node = new Node { Name = "Sfx", ProcessMode = Node.ProcessModeEnum.Always };
        host.AddChild(node);
        for (var i = 0; i < Voices; i++)
        {
            players[i] = new AudioStreamPlayer();
            node.AddChild(players[i]);
        }
        for (var i = 0; i < calls.Length; i++)
        {
            calls[i] = new AudioStreamPlayer();
            node.AddChild(calls[i]);
        }
        for (var i = 0; i < arms.Length; i++)
        {
            arms[i] = new AudioStreamPlayer();
            node.AddChild(arms[i]);
        }
        for (var i = 0; i < Rooms; i++)
        {
            rooms[i] = new AudioStreamPlayer();
            node.AddChild(rooms[i]);
        }
        // The far sounds' buses, low-passed, sending to the master where the limiter is.
        for (var k = 1; k <= SfxMix.FarBuses; k++)
        {
            var index = AudioServer.BusCount;
            AudioServer.AddBus();
            AudioServer.SetBusName(index, FarBus[k]);
            AudioServer.SetBusSend(index, FarBus[0]);
            AudioServer.AddBusEffect(index, new AudioEffectLowPassFilter { CutoffHz = (float)SfxMix.Cutoff(SfxMix.BusFar(k)), Db = AudioEffectFilter.FilterDB.Filter12Db });
        }
        var loop = RenderHum();
        for (var i = 0; i < hum.Length; i++)
        {
            hum[i] = new AudioStreamPlayer { Stream = HumStream(loop, right: i == 1) };
            node.AddChild(hum[i]);
        }
        // Every stereo copy now, while loading: made on first play, each one stalled a frame of
        // the battle (a long sound takes milliseconds) and left a large array to the collector.
        // On a thread of their own, as the music: the game waited on them before its first frame.
        // The recordings are read here first. The rendered samples go once copied; the
        // recordings stay, the races' sounds are made from them (Sfx.Races.cs).
        foreach (var r in Common.SelectMany(s => Make(s).Parts).OfType<Recorded>()) Recording(r.File);
        var render = new System.Threading.Thread(() =>
        {
            try
            {
                foreach (var s in Common)
                {
                    if (quitting) return;
                    var r = Render(s);
                    for (var step = 0; step < PanSteps; step++) streams[(s, step)] = Wav(Panned(r.Dry, step, PanSteps));
                    if (r.Left is { } left && r.Right is { } right) roomStreams[s] = Wav(Stereo(left, right));
                }
                ready = true;
                RenderRaces();
            }
            catch (Exception e)
            {
                GD.PushError($"Bruitages non rendus : {e.Message}");
            }
        }) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal, Name = "Sfx" };
        render.Start();
        // Quitting while it renders: it makes engine objects, so it ends before the engine does.
        node.TreeExiting += () =>
        {
            quitting = true;
            raceQueue.CompleteAdding();
            render.Join();
        };
        host.GetTree().NodeAdded += Hook;
        host.GetViewport().GuiFocusChanged += Focused;
    }

    /// <summary>Buttons under a control so marked (the menu, the dialogs) tick as the pointer comes on them; not the game's panels, which it sweeps all the time.</summary>
    const string HoverMeta = "sfx_hover";
    /// <summary>A button so marked sounds as a main action rather than a click.</summary>
    const string ConfirmMeta = "sfx_confirm";
    /// <summary>When a button was last pressed: a screen rebuilt under the pointer does not tick at once after it.</summary>
    static ulong pressedAt;
    /// <summary>The actions that move the focus from a key or a pad.</summary>
    static readonly StringName[] Moves = ["ui_up", "ui_down", "ui_left", "ui_right", "ui_focus_next", "ui_focus_prev"];

    /// <summary>The buttons under `area` tick as the pointer comes on them.</summary>
    public static void HoverSounds(Control area) => area.SetMeta(HoverMeta, true);

    /// <summary>The button sounds as a main action (launch, resume) rather than a click.</summary>
    public static void Confirms(BaseButton b) => b.SetMeta(ConfirmMeta, true);

    /// <summary>
    /// A control's sounds, given as it comes into the tree: a button its press (a box its tick on or
    /// off, a main action its own), its refusal when disabled, its tick under the pointer in a menu
    /// or a dialog; a list its items'; a slider its steps, pitched by its value.
    /// </summary>
    static void Hook(Node n)
    {
        switch (n)
        {
            case BaseButton b:
                b.Pressed += () => Pressed(b);
                b.MouseEntered += () =>
                {
                    if (!b.Disabled && Time.GetTicksMsec() - pressedAt > 150 && Marked(b)) Play(Sound.Hover);
                };
                b.GuiInput += e =>
                {
                    if (b.Disabled && e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) Play(Sound.Denied);
                };
                break;
            case PopupMenu p:
                p.IdFocused += _ => Play(Sound.Hover);
                p.IndexPressed += _ => Pressed(null);
                break;
            case Slider or SpinBox:
                var r = (Godot.Range)n;
                // Only as it is moved by hand, never as a screen sets it.
                r.ValueChanged += _ =>
                {
                    if (r.HasFocus() || r.GetGlobalRect().HasPoint(r.GetGlobalMousePosition())) Play(Sound.Tick, pitch: 0.8 + 0.5 * r.Ratio);
                };
                break;
        }
    }

    static void Pressed(BaseButton? b)
    {
        pressedAt = Time.GetTicksMsec();
        Play(b switch
        {
            CheckBox or CheckButton => b.ButtonPressed ? Sound.ToggleOn : Sound.ToggleOff,
            not null when b.HasMeta(ConfirmMeta) => Sound.Confirm,
            _ => Sound.Click,
        });
    }

    static bool Marked(Node n)
    {
        for (var p = n; p is not null; p = p.GetParent()) if (p.HasMeta(HoverMeta)) return true;
        return false;
    }

    /// <summary>The focus moved by a key or a pad, not put somewhere by a screen: the pointer's tick.</summary>
    static void Focused(Control c)
    {
        foreach (var move in Moves)
        {
            if (!Input.IsActionJustPressed(move)) continue;
            Play(Sound.Hover);
            return;
        }
    }

    /// <summary>
    /// Plays a sound, panned from -1 (left) to 1 (right), at a share of the volume (distance,
    /// size), at a pitch (1 as written). Quiet when muted, and skipped when the same sound just
    /// played, or asked for before the sounds are rendered. Its room, if it has one, plays beside
    /// it, wherever the sound is. Each play differs a little from the last (pitch within 0.4
    /// semitone, level within 6 %), the slider's tick excepted: its pitch tells the value. `far`, 0 to
    /// 1, is the distance from the camera (SfxMix.Far): farther, the sound is duller, its direct part
    /// quieter and its room louder. The big calls make the music step back (SfxMix.Ducks).
    /// </summary>
    public static void Play(Sound sound, double pan = 0, double gain = 1, double pitch = 1, double far = 0, Faction? race = null)
    {
        var settings = Settings.Current;
        if (!ready || settings.Muted || settings.Volume <= 0) return;
        var takes = race is { } own ? TakesOf(sound, own) : null;
        if (takes is null && sound is Sound.ArmCharge or Sound.ArmStrike) sound = sound == Sound.ArmCharge ? Sound.Ability : Sound.BigExplosion;
        if (!limiter.Allow(sound, Time.GetTicksMsec())) return;
        var level = settings.Volume * gain;
        if (level <= 0) return;
        if (SfxMix.Ducks.TryGetValue(sound, out var duck)) Music.Duck(SfxMix.Depth(duck.Depth, gain), duck.Hold);
        if (sound != Sound.Tick)
        {
            var (varied, louder) = SfxMix.Vary(Random.Shared.NextDouble(), Random.Shared.NextDouble());
            (pitch, level) = (pitch * varied, level * louder);
        }
        far = Math.Clamp(far, 0, 1);
        var bus = FarBus[SfxMix.Bus(far)];
        var steps = takes?.Dry.Length ?? PanSteps;
        var step = (int)Math.Round((Math.Clamp(pan, -1, 1) + 1) / 2 * (steps - 1));
        if (takes is not null)
        {
            var arm = sound is Sound.ArmCharge or Sound.ArmStrike;
            Start(arm ? arms : players, arm ? armStartedAt : startedAt, takes.Dry[step], level * SfxMix.Direct(far), pitch, bus);
            if (takes.Room is not null) Start(rooms, roomStartedAt, takes.Room, level * SfxMix.Room(far), pitch, bus);
            return;
        }
        var call = sound is Sound.Horn or Sound.Alert or Sound.Built;
        Start(call ? calls : players, call ? callStartedAt : startedAt, streams[(sound, step)], level * SfxMix.Direct(far), pitch, bus);
        if (roomStreams.TryGetValue(sound, out var room)) Start(rooms, roomStartedAt, room, level * SfxMix.Room(far), pitch, bus);
    }

    /// <summary>The buses a sound plays on: the master, then one low-passed each step farther (made in Attach).</summary>
    static readonly StringName[] FarBus = ["Master", "SfxFar1", "SfxFar2", "SfxFar3"];

    /// <summary>Plays `stream` on the pool's first free player, else on the one that started first.</summary>
    static void Start(AudioStreamPlayer[] pool, ulong[] started, AudioStreamWav stream, double level, double pitch, StringName bus)
    {
        var voice = 0;
        for (var i = 0; i < pool.Length; i++)
        {
            if (!pool[i].Playing)
            {
                voice = i;
                break;
            }
            if (started[i] < started[voice]) voice = i;
        }
        var p = pool[voice];
        p.Stream = stream;
        p.Bus = bus;
        p.VolumeDb = Mathf.LinearToDb((float)level);
        p.PitchScale = (float)pitch;
        p.Play();
        started[voice] = Time.GetTicksMsec();
    }

    /// <summary>
    /// The beams' hum, held as long as it is asked for every frame: `level` 0 to 1 (0 lets it fade
    /// out), panned from -1 (left) to 1 (right). It eases to what is asked within a tenth of a
    /// second or so, never jumping; quiet when muted.
    /// </summary>
    public static void Hum(double level, double pan, double delta)
    {
        if (!attached) return;
        var settings = Settings.Current;
        var target = settings.Muted ? 0 : Math.Clamp(level, 0, 1) * settings.Volume;
        var ease = 1 - Math.Exp(-delta * 10);
        humLevel += (target - humLevel) * ease;
        humPan += (Math.Clamp(pan, -1, 1) - humPan) * ease;
        if (target == 0 && humLevel < 0.002)
        {
            StopHum();
            return;
        }
        var x = (humPan + 1) / 2;
        for (var i = 0; i < hum.Length; i++)
        {
            var gain = humLevel * (i == 0 ? Math.Cos(x * Math.PI / 2) : Math.Sin(x * Math.PI / 2));
            hum[i].VolumeDb = Mathf.LinearToDb((float)Math.Max(gain, 1e-5));
        }
        // Both started together, they stay in step.
        if (!hum[0].Playing)
        {
            foreach (var p in hum) p.Play();
        }
    }

    /// <summary>Silences the hum at once: the battle is gone or paused.</summary>
    public static void StopHum()
    {
        if (!attached) return;
        humLevel = 0;
        foreach (var p in hum) p.Stop();
    }

    /// <summary>One side of the hum's loop: its samples in one channel, silence in the other.</summary>
    static AudioStreamWav HumStream(float[] loop, bool right)
    {
        var data = new byte[loop.Length * 4];
        for (var i = 0; i < loop.Length; i++) Write(data, i * 4 + (right ? 2 : 0), loop[i]);
        return new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Rate, Stereo = true, Data = data,
            LoopMode = AudioStreamWav.LoopModeEnum.Forward, LoopBegin = 0, LoopEnd = loop.Length,
        };
    }

    /// <summary>
    /// The hum: two saws an octave apart (55 and 110 Hz) low passed, a band of noise around 600 Hz,
    /// under a 4 Hz throb. Rendered twice over and the second second kept: the filters have
    /// settled by then, and every partial (the noise too, read a second round) making whole
    /// cycles in a second, its end meets its start.
    /// </summary>
    static float[] RenderHum()
    {
        var n = (int)(HumLength * Rate);
        var buffer = new float[2 * n];
        var lowpass = new Biquad(Filter.Lowpass, 700);
        var band = new Biquad(Filter.Bandpass, 600, 1.2);
        var gain = Math.Pow(10, HumLevel / 20);
        for (var i = 0; i < buffer.Length; i++)
        {
            var t = (double)i / Rate;
            var saws = 0.6 * Oscillator(Wave.Sawtooth, 55 * t % 1, 55.0 / Rate) + 0.4 * Oscillator(Wave.Sawtooth, 110 * t % 1, 110.0 / Rate);
            var x = lowpass.Process(saws) + 0.3 * band.Process(NoiseFx[i % Rate]);
            buffer[i] = (float)(x * (0.82 + 0.18 * Math.Sin(Math.Tau * 4 * t)) * 0.12 * gain);
        }
        return buffer[n..];
    }

    /// <summary>
    /// --sfx-dump: every sound as a mono WAV file in `dir` (its room folded in, as the workshop
    /// measured it), and the hum's loop twice over (its seam shows), to measure them.
    /// </summary>
    public static void Dump(string dir)
    {
        System.IO.Directory.CreateDirectory(dir);
        // The mixing rules on values, and the music's curves (transitions, layers on the bar, the step back).
        SfxMix.Check();
        Music.CheckTransitions();
        if (System.Environment.GetEnvironmentVariable("SFX_LISTEN") == "1")
        {
            Listen(dir);
            return;
        }
        foreach (var s in Common) WriteWav(System.IO.Path.Combine(dir, $"{s}.wav"), Render(s).Mono());
        DumpRaces(dir);
        var loop = RenderHum();
        WriteWav(System.IO.Path.Combine(dir, "BeamHum.wav"), [.. loop, .. loop]);
    }

    /// <summary>
    /// SFX_LISTEN=1 with --sfx-dump: the mixing rules heard, offline, as `avant/` (the sounds as they were) and
    /// `apres/` (the rules) in `dir`: a burst and clicks (`rafale`), an explosion near, half far and far
    /// (`distance`), and a battle's music under an alert, a horn and a big explosion (`effacement`). At the
    /// default volumes. Godot's own resampler and low-pass differ a little from the ones here.
    /// </summary>
    static void Listen(string dir)
    {
        var settings = new Settings();
        double sfxVolume = settings.Volume, musicVolume = settings.MusicVolume * Music.Level;
        var renders = new[] { Sound.Bullet, Sound.Click, Sound.Explosion, Sound.Alert, Sound.Horn, Sound.BigExplosion }.ToDictionary(s => s, Render);
        // A sound at a pitch, a level and a distance: its dry part and its room as the game plays them, low-passed when far.
        float[] Voice(Sound sound, double pitch, double level, double far)
        {
            var r = renders[sound];
            var direct = Resample(r.Dry, pitch, level * SfxMix.Direct(far));
            var wet = r.Left is null || r.Right is null ? [] : Resample(r.Left.Zip(r.Right, (l, rr) => 0.5f * (l + rr)).ToArray(), pitch, level * SfxMix.Room(far));
            var voice = new float[Math.Max(direct.Length, wet.Length)];
            for (var i = 0; i < voice.Length; i++) voice[i] = (i < direct.Length ? direct[i] : 0) + (i < wet.Length ? wet[i] : 0);
            if (far > 0.01)
            {
                var low = new Biquad(Filter.Lowpass, SfxMix.Cutoff(SfxMix.BusFar(SfxMix.Bus(far))), 0.5);
                for (var i = 0; i < voice.Length; i++) voice[i] = (float)low.Process(voice[i]);
            }
            return voice;
        }
        void Put(float[] scene, float[] sound, double at)
        {
            var start = (int)(at * Rate);
            for (var i = 0; i < sound.Length && start + i < scene.Length; i++) scene[start + i] += (float)(sfxVolume * sound[i]);
        }
        // The battle's music at its height: the three layers of the first battle piece, 22 s of it, at the music's level.
        var stems = Music.Render().Take(4).Where(s => s.Layer >= 0).ToArray();
        var music = new float[22 * Rate];
        foreach (var stem in stems)
        {
            for (var i = 0; i < music.Length; i++)
            {
                var (pos, k) = (i / 2, i % 2);
                float Sample(int frame) => (short)(stem.Wav[MusicTrack.HeaderSize + frame * 4] | stem.Wav[MusicTrack.HeaderSize + frame * 4 + 1] << 8) / 32768f
                    + (short)(stem.Wav[MusicTrack.HeaderSize + frame * 4 + 2] | stem.Wav[MusicTrack.HeaderSize + frame * 4 + 3] << 8) / 32768f;
                music[i] += 0.5f * (k == 0 ? Sample(pos) : 0.5f * (Sample(pos) + Sample(pos + 1)));
            }
        }
        foreach (var rules in new[] { false, true })
        {
            var folder = System.IO.Path.Combine(dir, rules ? "apres" : "avant");
            System.IO.Directory.CreateDirectory(folder);
            var random = new Random(7);
            // Without the rules a sound is always the same; with them each play is drawn.
            (double Pitch, double Level) Draw() => rules ? SfxMix.Vary(random.NextDouble(), random.NextDouble()) : (1, 1);
            var burst = new float[9 * Rate];
            for (var round = 0; round < 3; round++)
            {
                for (var k = 0; k < 6; k++)
                {
                    var (p, l) = Draw();
                    Put(burst, Voice(Sound.Bullet, p, l, 0), round * 3 + k * 0.07);
                }
                for (var k = 0; k < 4; k++)
                {
                    var (p, l) = Draw();
                    Put(burst, Voice(Sound.Click, p, l, 0), round * 3 + 0.8 + k * 0.12);
                }
            }
            Save(folder, "rafale", burst);
            var distance = new float[13 * Rate];
            foreach (var (n, far) in new[] { (0, 0.0), (1, 0.5), (2, 1.0) }) Put(distance, Voice(Sound.Explosion, 1, 1, rules ? far : 0), 0.5 + n * 4);
            Save(folder, "distance", distance);
            var duck = new MusicMix.Ducker();
            var scene = new float[music.Length];
            double level = 1, goal = 1;
            var calls = new[] { (3.0, Sound.Alert), (9.0, Sound.Horn), (15.0, Sound.BigExplosion) };
            var frame = 0;
            for (var i = 0; i < scene.Length; i++)
            {
                // The game's 60 images a second: a step at each, the volume ramped between.
                if (i % (Rate / 60) == 0)
                {
                    level = goal;
                    foreach (var (at, sound) in calls) if (frame == (int)(at * 60) && rules) duck.Trigger(SfxMix.Ducks[sound].Depth, SfxMix.Ducks[sound].Hold);
                    goal = duck.Update(1 / 60.0);
                    frame++;
                }
                var u = i % (Rate / 60) / (double)(Rate / 60);
                scene[i] = (float)(musicVolume * music[i] * (level + (goal - level) * u));
            }
            foreach (var (at, sound) in calls) Put(scene, Voice(sound, 1, 1, 0), at);
            Save(folder, "effacement", scene);
        }
        void Save(string folder, string name, float[] scene)
        {
            var peak = scene.Max(Math.Abs);
            WriteWav(System.IO.Path.Combine(folder, $"{name}.wav"), scene);
            GD.Print($"Écoute {System.IO.Path.GetFileName(folder)}/{name} : {scene.Length / (double)Rate:F1} s, crête {peak:F2} ({20 * Math.Log10(peak):F1} dBFS)");
        }
    }

    /// <summary>A sound read at `step` times its speed (linear), at a level.</summary>
    static float[] Resample(float[] x, double step, double level)
    {
        var y = new float[(int)((x.Length - 1) / step)];
        for (var i = 0; i < y.Length; i++)
        {
            var pos = i * step;
            var k = (int)pos;
            y[i] = (float)(level * (x[k] + (pos - k) * (x[k + 1] - x[k])));
        }
        return y;
    }

    /// <summary>A mono, 16-bit WAV file.</summary>
    static void WriteWav(string path, float[] mono)
    {
        var data = new byte[mono.Length * 2];
        for (var i = 0; i < mono.Length; i++) Write(data, i * 2, mono[i]);
        using var f = new System.IO.BinaryWriter(System.IO.File.Create(path));
        f.Write("RIFF"u8);
        f.Write(36 + data.Length);
        f.Write("WAVEfmt "u8);
        f.Write(16);
        f.Write((short)1);
        f.Write((short)1);
        f.Write(Rate);
        f.Write(Rate * 2);
        f.Write((short)2);
        f.Write((short)16);
        f.Write("data"u8);
        f.Write(data.Length);
        f.Write(data);
    }

    /// <summary>A dry part at one pan step, as the web's equal-power stereo panner places a mono source: 16-bit stereo samples.</summary>
    static byte[] Panned(float[] mono, int step, int steps)
    {
        var x = (double)step / (steps - 1);
        var (left, right) = (Math.Cos(x * Math.PI / 2), Math.Sin(x * Math.PI / 2));
        var data = new byte[mono.Length * 4];
        for (var i = 0; i < mono.Length; i++)
        {
            Write(data, i * 4, mono[i] * left);
            Write(data, i * 4 + 2, mono[i] * right);
        }
        return data;
    }

    /// <summary>A room as it comes back, its two sides as they are: 16-bit stereo samples.</summary>
    static byte[] Stereo(float[] left, float[] right)
    {
        var data = new byte[left.Length * 4];
        for (var i = 0; i < left.Length; i++)
        {
            Write(data, i * 4, left[i]);
            Write(data, i * 4 + 2, right[i]);
        }
        return data;
    }

    static AudioStreamWav Wav(byte[] stereo) => new() { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Rate, Stereo = true, Data = stereo };

    static void Write(byte[] data, int at, double v)
    {
        var n = (short)Math.Round(Math.Clamp(v, -1, 1) * short.MaxValue);
        data[at] = (byte)n;
        data[at + 1] = (byte)(n >> 8);
    }

    // Recordings.

    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, float[]> recordings = [];

    /// <summary>
    /// A recording of assets/sounds as mono samples. Imported as they are (16-bit PCM at the
    /// effects' rate, their .import files say so); one that is missing or otherwise is silent,
    /// and said so in the log.
    /// </summary>
    static float[] Recording(string file)
    {
        if (recordings.TryGetValue(file, out var x)) return x;
        var path = $"res://assets/sounds/{file}.wav";
        var s = ResourceLoader.Exists(path) ? GD.Load<AudioStreamWav>(path) : null;
        if (s is not { Format: AudioStreamWav.FormatEnum.Format16Bits, Stereo: false, MixRate: Rate })
        {
            GD.PushError($"Sfx : {path} manque, ou n'est pas en PCM 16 bits mono à {Rate} Hz.");
            return recordings[file] = [];
        }
        var data = s.Data;
        x = new float[data.Length / 2];
        for (var i = 0; i < x.Length; i++) x[i] = (short)(data[2 * i] | data[2 * i + 1] << 8) / 32768f;
        return recordings[file] = x;
    }

    // Synthesis.

    enum Wave { Sine, Square, Sawtooth, Triangle }

    enum Filter { Lowpass, Highpass, Bandpass }

    /// <summary>White noise as it is; pink, softer up high; brown, a rumble.</summary>
    enum Color { White, Pink, Brown }

    /// <summary>
    /// A part of a sound: up over its attack (each kind has its own when none is given), held
    /// `Hold` seconds, then faded out by `Length`; `Gain` scales all of it.
    /// </summary>
    abstract record Part(double At, double Length)
    {
        public double? Attack { get; init; }
        public double Hold { get; init; }
        public double Gain { get; init; } = 1;
        /// <summary>Where the part stops: a little past its fade, as the web version stops its nodes.</summary>
        public virtual double End => At + Length + Tail;
    }

    /// <summary>An oscillator gliding from `From` to `To` Hz, fading out over `Length` seconds.</summary>
    sealed record Tone(double At, Wave Wave, double From, double To, double Length, double Volume, double? Lowpass = null) : Part(At, Length);

    /// <summary>Noise through a filter gliding from `From` to `To` Hz, fading out over `Length`; `Q`, the filter's sharpness when not its default.</summary>
    sealed record Burst(double At, double Length, double Volume, Filter Filter, double From, double To) : Part(At, Length)
    {
        public double? Q { get; init; }
        public Color Color { get; init; }
    }

    /// <summary>Struck modes over `Frequency`: each a ratio, an amplitude and a decay in seconds. It rings seven of its longest decays.</summary>
    sealed record Strike(double At, double Frequency, (double Ratio, double Amplitude, double Decay)[] Modes, double Volume)
        : Part(At, Modes.Max(m => m.Decay) * 7);

    /// <summary>
    /// A recording, read from `From` seconds in at a pitch (by resampling: lower is slower too),
    /// kept `Length` seconds: up over its attack, faded out over its last `Fade` seconds.
    /// </summary>
    sealed record Recorded(string File, double Length, double Pitch = 1) : Part(0, Length)
    {
        public double From { get; init; }
        public double? Fade { get; init; }
        public double? PitchTo { get; init; }
        public override double End => At + Length;
    }

    /// <summary>
    /// How a sound is made: its parts; a synthesis laid under its recordings, at a share of their
    /// loudness; the room behind it, how much of the sound goes there and how long it rings (0 to 1).
    /// </summary>
    sealed record Recipe(Part[] Parts, double Room = 0, double Size = 0.5)
    {
        public Part[] Under { get; init; } = [];
        public double UnderShare { get; init; }
        public double Drive { get; init; } = 1.3;
    }

    static Recipe Make(Sound sound) => sound switch
    {
        // The interface: Kenney's Interface Sounds.
        Sound.Click => new([new Recorded("click_002", 0.05)]),
        Sound.Hover => new([new Recorded("select_002", 0.05)]),
        Sound.Confirm => new([new Recorded("confirmation_001", 0.3)]),
        Sound.ToggleOn => new([new Recorded("toggle_001", 0.12)]),
        Sound.ToggleOff => new([new Recorded("toggle_003", 0.12)]),
        Sound.Tick => new([new Recorded("tick_001", 0.04)]),
        Sound.Denied => new([new Recorded("error_004", 0.17)]),
        Sound.Open => new([new Recorded("open_002", 0.32) { Fade = 0.004 }]),
        Sound.Close => new([new Recorded("close_002", 0.32)]),
        // The shots, the hits and the explosions: Kenney's Sci-Fi Sounds.
        Sound.Laser => new([new Recorded("laserRetro_000", 0.24)], 0.14, 0.4),
        Sound.Ray => new([new Recorded("laserLarge_000", 0.48)], 0.22, 0.5),
        Sound.Ion => new([new Recorded("laserSmall_001", 0.26)], 0.14, 0.4),
        // A thruster's roar, swelling in and dying away.
        Sound.Missile => new([new Recorded("thrusterFire_000", 0.45) { Attack = 0.03, Fade = 0.3 }], 0.14, 0.45),
        // The same roar, slower and lower, over Coque's torpedo: a thump and a long rush.
        Sound.Torpedo => new([new Recorded("thrusterFire_001", 0.6, 0.7) { Attack = 0.06, Fade = 0.35 }], 0.2, 0.5)
        {
            Under =
            [
                new Tone(0, Wave.Sine, 90, 40, 0.3, 0.25), new Burst(0, 0.08, 0.12, Filter.Bandpass, 800, 400),
                new Burst(0.03, 0.6, 0.07, Filter.Bandpass, 600, 1800) { Attack = 0.06 },
                new Tone(0.03, Wave.Sawtooth, 70, 110, 0.55, 0.03, 500) { Attack = 0.05 },
            ],
            UnderShare = 0.7,
        },
        Sound.Hit => new([new Recorded("impactMetal_000", 0.25)], 0.08, 0.3),
        // A force field's hum taken past its swell, where it is loudest.
        Sound.Shield => new([new Recorded("forceField_000", 0.3) { From = 0.1, Attack = 0.004, Fade = 0.2 }], 0.14, 0.4),
        // A metal impact pitched up: a small bright pop.
        Sound.Intercept => new([new Recorded("impactMetal_003", 0.12, 1.7)], 0.1, 0.35),
        // A crunch over Coque's explosion: a crack, a pink roar, a falling thump, debris crackling.
        Sound.Explosion => new([new Recorded("explosionCrunch_000", 1.1) { Fade = 0.5 }], 0.3, 0.7)
        {
            Under =
            [
                new Burst(0, 0.06, 0.3, Filter.Bandpass, 2500, 800), new Burst(0, 0.9, 0.32, Filter.Lowpass, 1600, 120) { Color = Color.Pink },
                new Tone(0, Wave.Sine, 80, 30, 0.6, 0.35), .. Crackle(Draws(sound), 0.12, 0.7, 7, 0.06, 1800),
            ],
            UnderShare = 0.5,
        },
        // A low blast with a long crunch over it.
        Sound.BigExplosion => new([new Recorded("lowFrequency_explosion_000", 2) { Fade = 0.9 }, new Recorded("explosionCrunch_004", 2) { Fade = 0.9, Gain = 0.6 }], 0.3, 0.9),
        // The hit's metal struck slow and low, a crunch as the plating gives, a groan of the hull after it.
        Sound.Crash => new([new Recorded("impactMetal_003", 0.9, 0.4) { Fade = 0.4 }, new Recorded("explosionCrunch_000", 1.1, 0.75) { Fade = 0.6, Gain = 0.6 }], 0.26, 0.8)
        {
            Under = [new Tone(0, Wave.Sine, 75, 32, 0.45, 0.35), new Tone(0.06, Wave.Sawtooth, 98, 58, 0.7, 0.05, 700) { Attack = 0.08 }, new Tone(0.06, Wave.Sawtooth, 103, 55, 0.7, 0.04, 600) { Attack = 0.08 }],
            UnderShare = 0.45,
        },
        // Coque's, synthesised. A round: a crack, a falling thump, a short rumble.
        Sound.Bullet => new([new Burst(0, 0.04, 0.16, Filter.Bandpass, 2200, 1200) { Q = 1.2 }, new Tone(0, Wave.Sine, 220, 70, 0.06, 0.12), new Burst(0, 0.12, 0.03, Filter.Lowpass, 900, 300)], 0.1, 0.35),
        // A dry clap over a thump: six of them in half a second make the burst.
        Sound.Burst => new([new Burst(0, 0.05, 0.2, Filter.Bandpass, 1300, 700) { Q = 1.1 }, new Tone(0, Wave.Square, 140, 60, 0.06, 0.07, 900), new Tone(0, Wave.Sine, 100, 45, 0.08, 0.12)], 0.1, 0.35),
        // A hard crack over a deep falling thump, a thin saw ringing off: one slug, not a burst.
        Sound.Rail => new([new Burst(0, 0.03, 0.3, Filter.Bandpass, 3200, 1500) { Q = 1.0 }, new Tone(0, Wave.Sine, 180, 45, 0.18, 0.2), new Tone(0, Wave.Sawtooth, 900, 300, 0.12, 0.05, 2400)], 0.18, 0.45),
        // Two saws a fifth apart falling an octave, a band of noise, a low sine.
        Sound.Beam => new([new Tone(0, Wave.Sawtooth, 110, 55, 0.9, 0.1, 1200), new Tone(0, Wave.Sawtooth, 165, 82, 0.9, 0.06, 1400), new Burst(0, 0.9, 0.1, Filter.Bandpass, 700, 300) { Q = 1.4 }, new Tone(0, Wave.Sine, 55, 40, 0.8, 0.15)], 0.28, 0.55),
        // A rising saw, two struck notes a fifth apart.
        Sound.Ability => new([new Tone(0, Wave.Sawtooth, 220, 330, 0.25, 0.04, 1500), new Strike(0, 330, [(1, 1, 0.3), (2, 0.4, 0.2), (3.01, 0.25, 0.1)], 0.08), new Strike(0.1, 495, [(1, 1, 0.35), (2, 0.4, 0.2)], 0.07)], 0.28, 0.55),
        // Two held notes falling, each two saws beating.
        Sound.Alert => new(
        [
            new Tone(0, Wave.Sawtooth, 330, 330, 0.24, 0.06, 1400) { Hold = 0.15 }, new Tone(0, Wave.Sawtooth, 332, 332, 0.24, 0.05, 1400) { Hold = 0.15 },
            new Tone(0.28, Wave.Sawtooth, 247, 247, 0.3, 0.06, 1200) { Hold = 0.2 }, new Tone(0.28, Wave.Sawtooth, 249, 249, 0.3, 0.05, 1200) { Hold = 0.2 },
        ], 0.22, 0.5),
        // A chord struck up, note by note, over a low sine.
        Sound.Built => new([.. new[] { 262.0, 330, 392 }.Select((f, i) => new Strike(i * 0.12, f, [(1, 1, 0.5), (2, 0.4, 0.3), (3, 0.2, 0.15)], 0.08)), new Tone(0, Wave.Sine, 65, 65, 0.6, 0.08)], 0.28, 0.55),
        // A whine swelling up, then the portal's blast.
        Sound.Warp => new(
        [
            new Tone(0, Wave.Sawtooth, 40, 160, 1.0, 0.06, 600) { Attack = 0.6 }, new Tone(0, Wave.Sine, 80, 320, 1.0, 0.05) { Attack = 0.7 },
            new Burst(0, 1.0, 0.07, Filter.Bandpass, 200, 1600) { Attack = 0.8 },
            new Tone(0.95, Wave.Sine, 70, 25, 0.8, 0.35), new Burst(0.95, 1.0, 0.25, Filter.Lowpass, 2500, 150) { Color = Color.Pink },
        ], 0.36, 0.75),
        // A brass horn far below: low saws a fifth apart, sounded twice, over a sub-bass, struck metal and a rumble.
        Sound.Horn => new(
        [
            .. new[] { 0.0, 0.6 }.SelectMany(at => new Part[]
            {
                new Tone(at, Wave.Sawtooth, 55, 53, 1.9, 0.14, 380) { Attack = 0.18, Hold = 0.5 },
                new Tone(at, Wave.Sawtooth, 82.5, 79, 1.8, 0.08, 600) { Attack = 0.2, Hold = 0.45 },
                new Tone(at + 0.03, Wave.Sawtooth, 110.5, 106, 1.6, 0.04, 900) { Attack = 0.25, Hold = 0.4 },
            }),
            new Tone(0, Wave.Sine, 41, 36, 3.0, 0.26) { Attack = 0.2 },
            new Strike(0.1, 61, [(1, 1, 0.7), (2.71, 0.35, 0.5), (4.4, 0.2, 0.3)], 0.05),
            new Burst(0, 0.9, 0.07, Filter.Lowpass, 400, 100) { Color = Color.Brown },
        ], 0.3, 0.85),
        _ => throw new ArgumentOutOfRangeException(nameof(sound)),
    };

    /// <summary>`count` bits of debris crackling between `from` and `to` s: short bands of noise above `low` Hz.</summary>
    static Part[] Crackle(Func<double> r, double from, double to, int count, double volume, double low)
    {
        var parts = new Part[count];
        for (var i = 0; i < count; i++)
        {
            var at = from + (to - from) * r();
            var length = 0.01 + 0.03 * r();
            var v = volume * (0.4 + 0.6 * r());
            parts[i] = new Burst(at, length, v, Filter.Bandpass, low + r() * low * 2, low * 0.7) { Q = 2.5 };
        }
        return parts;
    }

    /// <summary>A sound's random draws, as the workshop drew them for its first take: so it sounds as it was chosen.</summary>
    static Func<double> Draws(Sound sound)
    {
        var h = 2166136261u;
        foreach (var c in sound.ToString()) h = (h ^ c) * 16777619u;
        return Mulberry(101u + h);
    }

    /// <summary>The workshop's random numbers (mulberry32), from 0 to 1.</summary>
    static Func<double> Mulberry(uint seed)
    {
        var a = seed;
        return () =>
        {
            a += 0x6D2B79F5;
            var t = a;
            t = (t ^ (t >> 15)) * (t | 1);
            t ^= t + (t ^ (t >> 7)) * (t | 61);
            return (t ^ (t >> 14)) / 4294967296.0;
        };
    }

    /// <summary>Each synthesised part plays this long past its fade, as the web version stops its nodes.</summary>
    const double Tail = 0.02;

    /// <summary>A rendered sound: its dry part, mono, and its room, two sides, if it has one; at its level.</summary>
    readonly record struct Rendering(float[] Dry, float[]? Left, float[]? Right)
    {
        /// <summary>One channel of it, the room's sides halved in, as the workshop measured a sound.</summary>
        public float[] Mono()
        {
            if (Left is null || Right is null) return Dry;
            var m = new float[Left.Length];
            for (var i = 0; i < m.Length; i++) m[i] = (i < Dry.Length ? Dry[i] : 0) + 0.5f * (Left[i] + Right[i]);
            return m;
        }
    }

    static Rendering Render(Sound sound)
    {
        var r = Produce(Make(sound));
        Scale(r, Math.Pow(10, Level[sound] / 20));
        return r;
    }

    static Rendering Produce(Recipe recipe)
    {
        var dry = Mix(recipe.Parts);
        if (recipe.Under.Length > 0)
        {
            var under = Mix(recipe.Under);
            var k = recipe.UnderShare * Loudness(dry) / Math.Max(1e-6, Loudness(under));
            var both = new float[Math.Max(dry.Length, under.Length)];
            dry.CopyTo(both, 0);
            for (var i = 0; i < under.Length; i++) both[i] += (float)(k * under[i]);
            dry = both;
        }
        (float[]? left, float[]? right) = recipe.Room > 0 ? Room(dry, recipe.Room, recipe.Size) : (null, null);
        return new(dry, left, right);
    }

    static void Scale(Rendering r, double gain)
    {
        var g = (float)gain;
        foreach (var a in new[] { r.Dry, r.Left, r.Right })
        {
            if (a is null) continue;
            for (var i = 0; i < a.Length; i++) a[i] *= g;
        }
    }

    /// <summary>Parts summed, as long as the last one lasts.</summary>
    static float[] Mix(Part[] parts)
    {
        var output = new float[(int)Math.Ceiling(parts.Max(p => p.End) * Rate)];
        foreach (var p in parts)
        {
            var start = (int)Math.Round(p.At * Rate);
            var n = Math.Min(output.Length - start, (int)Math.Ceiling((p.End - p.At) * Rate));
            switch (p)
            {
                case Tone t: AddTone(output, start, n, t); break;
                case Burst b: AddBurst(output, start, n, b); break;
                case Strike s: AddStrike(output, start, n, s); break;
                case Recorded r: AddRecorded(output, start, n, r); break;
            }
        }
        return output;
    }

    /// <summary>Loudness as tools/loudness.py first read an effect, and as the workshop matched them: the RMS of its loudest 100 ms.</summary>
    static double Loudness(float[] mono)
    {
        var w = (int)(0.1 * Rate);
        double sum = 0, best = 0;
        for (var i = 0; i < mono.Length; i++)
        {
            sum += mono[i] * mono[i];
            if (i >= w) sum -= mono[i - w] * mono[i - w];
            if (sum > best) best = sum;
        }
        return Math.Sqrt(best / Math.Max(1, Math.Min(w, mono.Length)));
    }

    /// <summary>An exponential glide from `from` to `to` over `length`, then held, as Web Audio ramps a parameter.</summary>
    static double Glide(double from, double to, double length, double t) =>
        t >= length ? Math.Max(1, to) : from * Math.Pow(Math.Max(1, to) / from, t / length);

    /// <summary>Gain: up from silence over `attack`, held `hold`, then an exponential fade to silence at `length`.</summary>
    static double Envelope(double t, double length, double volume, double attack, double hold)
    {
        const double Floor = 0.0001;
        var peak = Math.Max(0.0002, volume);
        if (t < attack) return Floor * Math.Pow(peak / Floor, t / attack);
        if (t < attack + hold) return peak;
        if (t < length) return peak * Math.Pow(Floor / peak, (t - attack - hold) / (length - attack - hold));
        return Floor;
    }

    static void AddTone(float[] output, int start, int n, Tone p)
    {
        var lowpass = p.Lowpass is double cut ? new Biquad(Filter.Lowpass, cut) : null;
        var attack = p.Attack ?? 0.005;
        var phase = 0.0;
        for (var i = 0; i < n; i++)
        {
            var t = (double)i / Rate;
            var dt = Glide(p.From, p.To, p.Length, t) / Rate;
            var x = Oscillator(p.Wave, phase, dt);
            phase += dt;
            phase -= Math.Floor(phase);
            if (lowpass is not null) x = lowpass.Process(x);
            output[start + i] += (float)(x * Envelope(t, p.Length, p.Volume, attack, p.Hold) * p.Gain);
        }
    }

    /// <summary>Four seconds of white noise, read round from 0.3 s in, as the workshop's.</summary>
    static readonly float[] NoiseFx = MakeNoise();

    static float[] MakeNoise()
    {
        var r = Mulberry(7);
        var noise = new float[4 * Rate];
        for (var i = 0; i < noise.Length; i++) noise[i] = (float)(r() * 2 - 1);
        return noise;
    }

    /// <summary>Where a burst starts in the noise, in samples.</summary>
    const int NoiseOffset = (int)(0.3 * Rate);

    static void AddBurst(float[] output, int start, int n, Burst p)
    {
        var filter = new Biquad(p.Filter, p.From, p.Q);
        var attack = p.Attack ?? 0.005;
        double b0 = 0, b1 = 0, b2 = 0, brown = 0;
        for (var i = 0; i < n; i++)
        {
            var t = (double)i / Rate;
            double w = NoiseFx[(NoiseOffset + i) % NoiseFx.Length];
            if (p.Color == Color.Pink)
            {
                b0 = 0.99765 * b0 + w * 0.0990460;
                b1 = 0.96300 * b1 + w * 0.2965164;
                b2 = 0.57000 * b2 + w * 1.0526913;
                w = (b0 + b1 + b2 + w * 0.1848) * 0.25;
            }
            else if (p.Color == Color.Brown)
            {
                brown = (brown + 0.02 * w) / 1.02;
                w = brown * 8;
            }
            filter.Set(Glide(p.From, p.To, p.Length, t));
            output[start + i] += (float)(filter.Process(w) * Envelope(t, p.Length, p.Volume, attack, p.Hold) * p.Gain);
        }
    }

    /// <summary>Each mode a sine dying away at its own rate; the strike comes up over a millisecond and a half.</summary>
    static void AddStrike(float[] output, int start, int n, Strike p)
    {
        var attack = p.Attack ?? 0.0015;
        var modes = p.Modes;
        var level = new double[modes.Length];
        var phase = new double[modes.Length];
        var decay = modes.Select(m => Math.Exp(-1 / (m.Decay * Rate))).ToArray();
        Array.Fill(level, 1);
        for (var i = 0; i < n; i++)
        {
            var t = (double)i / Rate;
            var x = 0.0;
            for (var j = 0; j < modes.Length; j++)
            {
                x += modes[j].Amplitude * level[j] * Math.Sin(Math.Tau * phase[j]);
                phase[j] += p.Frequency * modes[j].Ratio / Rate;
                phase[j] -= Math.Floor(phase[j]);
                level[j] *= decay[j];
            }
            output[start + i] += (float)(x * (t < attack ? t / attack : 1) * p.Volume * p.Gain);
        }
    }

    /// <summary>A recording read at its pitch (between two samples, a cubic), its attack and fade on it alone.</summary>
    static void AddRecorded(float[] output, int start, int n, Recorded p)
    {
        var x = Recording(p.File);
        var part = new float[n];
        var pos = p.From * Rate;
        for (var i = 0; i < n; i++)
        {
            var k = (int)Math.Floor(pos);
            if (k + 1 >= x.Length) break;
            var u = pos - k;
            double x0 = x[Math.Max(0, k - 1)], x1 = x[k], x2 = x[k + 1], x3 = x[Math.Min(x.Length - 1, k + 2)];
            part[i] = (float)(p.Gain * (x1 + 0.5 * u * (x2 - x0 + u * (2 * x0 - 5 * x1 + 4 * x2 - x3 + u * (3 * (x1 - x2) + x3 - x0)))));
            pos += p.PitchTo is double end ? p.Pitch + (end - p.Pitch) * i / n : p.Pitch;
        }
        var attack = Math.Max(1, (int)Math.Round((p.Attack ?? 0.002) * Rate));
        var fade = Math.Max(1, (int)Math.Round((p.Fade ?? Math.Min(0.03, p.Length * 0.3)) * Rate));
        for (var i = 0; i < Math.Min(attack, n); i++) part[i] *= (float)i / attack;
        for (var i = Math.Max(0, n - fade); i < n; i++)
        {
            var u = (float)(n - i) / fade;
            part[i] *= u * u;
        }
        for (var i = 0; i < n; i++) output[start + i] += part[i];
    }

    /// <summary>Freeverb's delays at 44.1 kHz, in samples: the music's room uses them at half that rate.</summary>
    internal static readonly int[] FreeverbCombs = [1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617], FreeverbAllpasses = [556, 441, 341, 225];

    /// <summary>
    /// A room for one sound, in stereo: what comes back of `send` of it, ringing as long as `size`
    /// lets it (0 to 1). Freeverb's eight combs and four allpasses at 44.1 kHz, the right side's
    /// delays 23 samples longer.
    /// </summary>
    static (float[], float[]) Room(float[] dry, double send, double size)
    {
        var n = dry.Length + (int)Math.Round((0.4 + 2.6 * size) * Rate);
        int[] combs = FreeverbCombs, allpasses = FreeverbAllpasses;
        var feedback = 0.7 + 0.27 * size;
        const double Damp = 0.35;
        float[] Side(int spread)
        {
            var output = new float[n];
            foreach (var c in combs)
            {
                var buffer = new float[c + spread];
                var at = 0;
                var store = 0.0;
                for (var i = 0; i < n; i++)
                {
                    var y = buffer[at];
                    store = y * (1 - Damp) + store * Damp;
                    buffer[at] = (float)((i < dry.Length ? dry[i] * send * 0.06 : 0) + store * feedback);
                    if (++at == buffer.Length) at = 0;
                    output[i] += y;
                }
            }
            foreach (var a in allpasses)
            {
                var buffer = new float[a + spread];
                var at = 0;
                for (var i = 0; i < n; i++)
                {
                    var b = buffer[at];
                    var y = -output[i] + b;
                    buffer[at] = output[i] + b * 0.5f;
                    if (++at == buffer.Length) at = 0;
                    output[i] = y;
                }
            }
            return output;
        }
        return (Side(0), Side(23));
    }

    /// <summary>Band-limited where it matters (polyBLEP on the jumps), with Web Audio's phase: every wave starts at 0 going up.</summary>
    static double Oscillator(Wave wave, double phase, double dt)
    {
        switch (wave)
        {
            case Wave.Sine:
                return Math.Sin(phase * Math.Tau);
            case Wave.Square:
                return (phase < 0.5 ? 1 : -1) + Blep(phase, dt) - Blep((phase + 0.5) % 1, dt);
            case Wave.Sawtooth:
                var s = (phase + 0.5) % 1;
                return 2 * s - 1 - Blep(s, dt);
            default:
                return phase < 0.25 ? 4 * phase : phase < 0.75 ? 2 - 4 * phase : 4 * phase - 4;
        }
    }

    static double Blep(double t, double dt)
    {
        if (t < dt)
        {
            t /= dt;
            return t + t - t * t - 1;
        }
        if (t > 1 - dt)
        {
            t = (t - 1) / dt;
            return t * t + t + t + 1;
        }
        return 0;
    }

    /// <summary>
    /// Web Audio's BiquadFilterNode. Without `q`, its default Q of 1 (in dB for low and high pass,
    /// as the spec reads it); with one, that sharpness.
    /// </summary>
    sealed class Biquad
    {
        readonly Filter kind;
        readonly double? q;
        double b0, b1, b2, a1, a2, x1, x2, y1, y2;

        public Biquad(Filter kind, double frequency, double? q = null)
        {
            this.kind = kind;
            this.q = q;
            Set(frequency);
        }

        public void Set(double frequency)
        {
            var w = Math.Tau * Math.Min(frequency, Rate * 0.49) / Rate;
            var (cos, sin) = (Math.Cos(w), Math.Sin(w));
            var alpha = q is double sharp ? sin / (2 * sharp) : kind == Filter.Bandpass ? sin / 2 : sin / (2 * Math.Pow(10, 1 / 20.0));
            var a0 = 1 + alpha;
            (b0, b1, b2) = kind switch
            {
                Filter.Lowpass => ((1 - cos) / 2, 1 - cos, (1 - cos) / 2),
                Filter.Highpass => ((1 + cos) / 2, -(1 + cos), (1 + cos) / 2),
                _ => (alpha, 0.0, -alpha),
            };
            (b0, b1, b2, a1, a2) = (b0 / a0, b1 / a0, b2 / a0, -2 * cos / a0, (1 - alpha) / a0);
        }

        public double Process(double x)
        {
            var y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
            (x2, x1, y2, y1) = (x1, x, y1, y);
            return y;
        }
    }
}
