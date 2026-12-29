// The music: themes for the menu (under the opening too), the galaxy and battle, a few pieces to
// each, a battle's in three layers that come in as the fighting grows, and two stings for a
// battle's or a campaign's end. MusicScore writes it, MusicTrack renders it on a background thread
// as the game starts, the menu's first, and Godot keeps it compressed. A theme plays its first
// piece the first time, another the next time or after a few minutes; the themes cross-fade as the
// screens change. Nothing of it on a dedicated or online server, nor in a capture unless
// --music-record asks for it.
using System.Collections.Concurrent;
using Godot;

namespace SandboxShip.Core;

public enum MusicTheme { None, Menu, Galaxy, Battle }

public static class Music
{
    /// <summary>The loudness every theme is brought to, as RMS: some 18 dB under full scale, under the effects.</summary>
    const double TargetRms = 0.126;
    /// <summary>
    /// The music at the options' full volume, against the effects at theirs: in a big battle, at
    /// the default volumes, it sits a few decibels under the effects' din.
    /// </summary>
    public const double Level = 0.6;

    static MusicPlayer? player;

    /// <summary>Starts rendering, under `host` which stays for the whole session; the themes play once rendered.</summary>
    public static void Attach(Node host)
    {
        if (player is not null || (Dev.Shot is not null && Dev.MusicRecord is null)) return;
        player = new MusicPlayer();
        host.AddChild(player);
    }

    /// <summary>Plays a theme, cross-fading from the one playing; None fades out.</summary>
    public static void Play(MusicTheme theme) => player?.Request(theme);

    /// <summary>What a battle frame did: its hits and losses raise the battle's intensity, which falls back by itself; paused, the music steps back and the intensity holds.</summary>
    public static void Feel(IReadOnlyList<Sim.SimEvent> events, int beams, bool paused = false) => player?.Feel(events, beams, paused);

    /// <summary>A battle's or a campaign's end: its sting over the music, which steps back.</summary>
    public static void Sting(bool won) => player?.Sting(won);

    /// <summary>A big call (horn, alert, explosion, jump) sounds: the music steps back to `depth` of its level for `hold` seconds, then returns.</summary>
    public static void Duck(double depth, double hold) => player?.DuckUnder(depth, hold);

    /// <summary>--music-record: the game's whole sound as it was mixed, saved as it quits.</summary>
    public static void SaveRecording() => player?.SaveRecording();

    // Rendering.

    /// <summary>
    /// A rendered piece, or one layer of a battle's (Layer, from 0): its theme (None for a sting),
    /// its WAV file of 16-bit stereo samples, its length in frames, whether it loops.
    /// </summary>
    internal sealed record Stem(string Piece, int Layer, MusicTheme Theme, byte[] Wav, int Frames, bool Loop)
    {
        public string Name => Layer < 0 ? Piece : $"{Piece}-{LayerNames[Layer]}";
    }

    /// <summary>A battle piece's layers: always there, once ships trade fire, at the battle's height.</summary>
    internal static readonly string[] LayerNames = ["calm", "motion", "fury"];

    /// <summary>
    /// Every piece, the menu's first: the opening plays it while the rest is rendered. Then each
    /// theme's first and the stings, then the others, each theme's second before any third.
    /// </summary>
    internal static IEnumerable<Stem> Render()
    {
        yield return Alone("menu", MusicTheme.Menu, MusicScore.Menu());
        foreach (var s in Layers("battle", MusicScore.BattleCalm, MusicScore.BattleMotion, MusicScore.BattleFury)) yield return s;
        yield return Alone("galaxy", MusicTheme.Galaxy, MusicScore.Galaxy());
        yield return Alone("victory", MusicTheme.None, MusicScore.Victory(), false);
        yield return Alone("defeat", MusicTheme.None, MusicScore.Defeat(), false);
        foreach (var s in Layers("assault", MusicScore.AssaultCalm, MusicScore.AssaultMotion, MusicScore.AssaultFury)) yield return s;
        yield return Alone("horizon", MusicTheme.Galaxy, MusicScore.Horizon());
        yield return Alone("drift", MusicTheme.Menu, MusicScore.Drift());
        foreach (var s in Layers("siege", MusicScore.SiegeCalm, MusicScore.SiegeMotion, MusicScore.SiegeFury)) yield return s;
        yield return Alone("front", MusicTheme.Galaxy, MusicScore.Front());
        // The workshop's other directions, one galaxy piece and one battle piece each: B "Amirauté",
        // C "Dérive", D "Puce". They join the same lots, last, so that each theme's first piece is still today's.
        yield return Alone("galaxy-b", MusicTheme.Galaxy, MusicScore.GalaxyB());
        foreach (var s in Layers("battle-b", MusicScore.BattleCalmB, MusicScore.BattleMotionB, MusicScore.BattleFuryB)) yield return s;
        yield return Alone("galaxy-c", MusicTheme.Galaxy, MusicScore.GalaxyC());
        foreach (var s in Layers("battle-c", MusicScore.BattleCalmC, MusicScore.BattleMotionC, MusicScore.BattleFuryC)) yield return s;
        yield return Alone("galaxy-d", MusicTheme.Galaxy, MusicScore.GalaxyD());
        foreach (var s in Layers("battle-d", MusicScore.BattleCalmD, MusicScore.BattleMotionD, MusicScore.BattleFuryD)) yield return s;
    }

    static Stem Alone(string name, MusicTheme theme, MusicTrack track, bool loop = true)
    {
        var (l, r) = track.Mix(loop);
        // A sting is measured over its first seconds, not over its fading tail.
        var measured = loop ? l.Length : Math.Min(l.Length, 3 * MusicTrack.Rate);
        return new Stem(name, -1, theme, MusicTrack.Wav(l, r, Gain(l[..measured], r[..measured], loop ? TargetRms : TargetRms * 1.25), loop), l.Length, loop);
    }

    /// <summary>
    /// A battle piece's layers, each mixed as soon as it is written (its buffers free then), under
    /// one gain set on the three together: their balance is the score's.
    /// </summary>
    static IEnumerable<Stem> Layers(string piece, params Func<MusicTrack>[] scores)
    {
        var layers = scores.Select(s => s().Mix(true)).ToArray();
        var sumL = new float[layers[0].L.Length];
        var sumR = new float[layers[0].R.Length];
        foreach (var (l, r) in layers)
        {
            for (var i = 0; i < sumL.Length; i++)
            {
                sumL[i] += l[i];
                sumR[i] += r[i];
            }
        }
        var gain = Gain(sumL, sumR, TargetRms);
        for (var i = 0; i < layers.Length; i++) yield return new Stem(piece, i, MusicTheme.Battle, MusicTrack.Wav(layers[i].L, layers[i].R, gain, true), layers[i].L.Length, true);
    }

    /// <summary>
    /// A piece as Godot plays it, compressed to QOA: a fifth of its samples' size, its noise 30 dB
    /// under the music where it is loudest and some 40 over a whole piece (measured on the menu's,
    /// the galaxy's and the battle's). Made on the rendering thread.
    /// </summary>
    internal static AudioStreamWav Stream(Stem s) => AudioStreamWav.LoadFromBuffer(s.Wav, new Godot.Collections.Dictionary
    {
        ["compress/mode"] = 2,
        ["edit/loop_mode"] = s.Loop ? 2 : 1,
        ["edit/loop_begin"] = 0,
        ["edit/loop_end"] = s.Loop ? s.Frames : -1,
    });

    /// <summary>What brings a buffer to `rms`, short of peaks above 0.85.</summary>
    static double Gain(float[] l, float[] r, double rms)
    {
        double sum = 0, peak = 0;
        for (var i = 0; i < l.Length; i++)
        {
            sum += l[i] * l[i] + r[i] * r[i];
            peak = Math.Max(peak, Math.Max(Math.Abs(l[i]), Math.Abs(r[i])));
        }
        var now = Math.Sqrt(sum / (2.0 * l.Length));
        return Math.Min(now > 0 ? rms / now : 1, peak > 0 ? 0.85 / peak : 1);
    }

    /// <summary>--music-dump=dir: every piece as a WAV file there (the battle's layers apart), for listening or measuring.</summary>
    public static void Dump(string dir)
    {
        System.IO.Directory.CreateDirectory(dir);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        long bytes = 0;
        double lap = 0, cpu = System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalSeconds;
        List<(MusicTheme, string)> pieces = [];
        // MUSIC_DUMP_A=1: only the first pieces of each theme (the rotation's A), which come before the workshop's B, C and D: quick to redo while working on them.
        var onlyA = System.Environment.GetEnvironmentVariable("MUSIC_DUMP_A") == "1";
        foreach (var s in Render())
        {
            if (onlyA && s.Piece.Split('-') is [_, "b" or "c" or "d", ..]) break;
            bytes += s.Wav.Length;
            if (s.Theme != MusicTheme.None && !pieces.Contains((s.Theme, s.Piece))) pieces.Add((s.Theme, s.Piece));
            // The time since the last piece came out: a battle piece's first layer carries the three layers' rendering.
            // Both the wall clock and the processor's time: a busy machine bruits the first, the second holds steadier.
            var cpuNow = System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalSeconds;
            GD.Print($"  {s.Name} : {s.Frames / (double)MusicTrack.Rate:F2} s, rendue en {watch.Elapsed.TotalSeconds - lap:F2} s, processeur {cpuNow - cpu:F2} s");
            (lap, cpu) = (watch.Elapsed.TotalSeconds, cpuNow);
            // The loop alone, without the start copied past its end for Godot.
            var head = new byte[MusicTrack.HeaderSize];
            MusicTrack.Header(head, s.Frames);
            using var f = System.IO.File.Create(System.IO.Path.Combine(dir, $"{s.Name}.wav"));
            f.Write(head);
            f.Write(s.Wav, MusicTrack.HeaderSize, s.Frames * 4);
        }
        GD.Print($"Musique : rendue en {watch.Elapsed.TotalSeconds:F2} s, {bytes / 1048576.0:F1} Mio de samples, dans {dir}");
        if (!onlyA) Check(pieces);
        CheckTransitions();
    }

    /// <summary>
    /// The transitions' curves, run without sound: the cross-fade's power, the layers' gates under an
    /// intensity that swings around their thresholds (against the continuous mapping and linear ramps
    /// they replace), a layer's way out once the fighting stops, and the sting's duck.
    /// </summary>
    internal static void CheckTransitions()
    {
        var ok = true;
        // The cross-fade: of equal power all the way, eased at both ends, rising only.
        double worst = 0, last = 0, steepest = 0;
        for (var i = 0; i <= 1000; i++)
        {
            double a = MusicMix.Fade(i / 1000.0), b = MusicMix.Fade(1 - i / 1000.0);
            worst = Math.Max(worst, Math.Abs(a * a + b * b - 1));
            if (a < last) ok = false;
            if (i > 0) steepest = Math.Max(steepest, a - last);
            last = a;
        }
        ok &= worst < 1e-9 && MusicMix.Fade(0) == 0 && MusicMix.Fade(1) == 1;
        GD.Print($"Fondu : puissance des deux côtés à {worst:E1} de 1 partout (linéaire : 0,50 au milieu, soit -3 dB ; ici {2 * MusicMix.Fade(0.5) * MusicMix.Fade(0.5):F2}), "
            + $"croissant, pente d'entrée {MusicMix.Fade(0.01) / 0.01:F2} (linéaire : 1,00), pas le plus raide {steepest * 1000:F1} pour mille");
        // Layers under an intensity that swings: how often each layer's volume turns round, old rule and new.
        var rules = new (string Name, double Mid, double Swing, double Period, Func<MusicMix.Gate> Gate, double From, double To)[]
        {
            ("motion", 0.25, 0.20, 6, MusicMix.Motion, 0.12, 0.4),
            ("motion", 0.25, 0.12, 3, MusicMix.Motion, 0.12, 0.4),
            ("fury", 0.50, 0.25, 4, MusicMix.Fury, 0.45, 0.8),
        };
        foreach (var r in rules)
        {
            var gate = r.Gate();
            double now = 0, before = 0, oldLevel = 0, oldBefore = 0;
            int turns = 0, oldTurns = 0;
            double step = 0, oldStep = 0, lastNew = 0, lastOld = 0;
            for (var f = 0; f < 120 * 60; f++)
            {
                var intensity = r.Mid + r.Swing * Math.Sin(Math.Tau * f / 60 / r.Period);
                now = gate.Update(intensity, 1 / 60.0);
                var k = Math.Clamp((intensity - r.From) / (r.To - r.From), 0, 1);
                var goal = k * k * (3 - 2 * k);
                oldLevel = goal > oldLevel ? Math.Min(goal, oldLevel + 1 / 60.0 / 2) : Math.Max(goal, oldLevel - 1 / 60.0 / 5);
                // A turn: the volume was rising and now falls, or the other way, by more than a thousandth.
                if ((now - lastNew) * (lastNew - before) < 0 && Math.Abs(now - lastNew) > 1e-3) turns++;
                if ((oldLevel - lastOld) * (lastOld - oldBefore) < 0 && Math.Abs(oldLevel - lastOld) > 1e-3) oldTurns++;
                step = Math.Max(step, Math.Abs(now - lastNew));
                oldStep = Math.Max(oldStep, Math.Abs(oldLevel - lastOld));
                (before, lastNew, oldBefore, lastOld) = (lastNew, now, lastOld, oldLevel);
            }
            ok &= turns <= 2 && step <= 1.5 / 2 / 60;
            GD.Print($"Couche {r.Name}, intensité {r.Mid:F2} ± {r.Swing:F2} toutes les {r.Period} s : le volume fait demi-tour {turns} fois en 120 s (règle d'avant : {oldTurns}), plus grand saut par image {step:F4}");
        }
        // The fighting stops at once, from the height of a battle: the energy falls as in the player.
        var (motion, fury) = (MusicMix.Motion(), MusicMix.Fury());
        double energy = 3, tMotion = -1, tFury = -1;
        for (var f = 0; f < 120 * 60; f++)
        {
            var intensity = 1 - Math.Exp(-energy);
            var (m, y) = (motion.Update(intensity, 1 / 60.0), fury.Update(intensity, 1 / 60.0));
            energy *= Math.Exp(-1 / 60.0 / 6);
            if (tFury < 0 && y <= 0 && !fury.Open && f > 60) tFury = f / 60.0;
            if (tMotion < 0 && m <= 0 && !motion.Open && f > 60) tMotion = f / 60.0;
        }
        ok &= tFury > 0 && tMotion > tFury - 1;
        GD.Print($"Fin du combat, à l'intensité 0,95 : la couche de fureur est sortie à {tFury:F1} s, celle de mouvement à {tMotion:F1} s");
        // A sting's duck, at 60 images a second: no jump, a quick step back and a slow return.
        double duck = 1, biggest = 0, tDown = -1, tUp = -1;
        for (var f = 0; f < 20 * 60; f++)
        {
            var goal = f < 2 * 60 ? 0.3 : 1;
            var next = MusicMix.Follow(duck, goal, 1 / 60.0, 0.5, 6);
            biggest = Math.Max(biggest, Math.Abs(next - duck));
            duck = next;
            if (tDown < 0 && duck <= 0.3) tDown = f / 60.0;
            if (tUp < 0 && f > 120 && duck >= 1) tUp = f / 60.0 - 2;
        }
        ok &= biggest < 0.04;
        GD.Print($"Ponctuation : la musique recule à 0,3 en {tDown:F2} s, revient en {tUp:F2} s, plus grand saut par image {biggest:F4}");
        // The layers keep to the bar: a gate that opens (and shuts) between two bar lines moves at the next one, and fast.
        foreach (var bar in new[] { 60 / 104.0 * 4, 0.4 * 4 })
        {
            var gate = MusicMix.Motion();
            double now = 0, prior = 0, worstStep = 0, opened = -1, rose = -1, shut = -1, fell = -1, sinceBar = 0;
            for (var f = 0; f < 40 * 60; f++)
            {
                var t = f / 60.0;
                var onBar = (sinceBar += 1 / 60.0) >= bar;
                if (onBar) sinceBar -= bar;
                // Fighting from 3.1 s to 12.1 s, then still: the gate opens as the intensity reaches it, and shuts 4 s after it falls.
                prior = now;
                now = gate.Update(t is >= 3.1 and < 12.1 ? 0.5 : 0, 1 / 60.0, onBar);
                if (opened < 0 && gate.Open) opened = t;
                if (opened >= 0 && rose < 0 && now > 0) rose = t;
                if (rose >= 0 && shut < 0 && !gate.Open) shut = t;
                if (shut >= 0 && fell < 0 && now < prior) fell = t;
                worstStep = Math.Max(worstStep, Math.Abs(now - prior));
            }
            // Each ramp starts at the first bar line after the gate moved (within a frame of it), and no step is steeper than the ramp's.
            double Line(double at) => Math.Ceiling(at / bar) * bar;
            ok &= opened >= 3.1 && rose >= Line(opened) - 1 / 60.0 - 1e-6 && rose <= Line(opened) + 2 / 60.0
                && shut > 0 && fell >= Line(shut) - 1 / 60.0 - 1e-6 && fell <= Line(shut) + 2 / 60.0 && worstStep <= 1.5 / 0.4 / 60 + 1e-9 && now == 0;
            GD.Print($"Couche à la mesure (mesure {bar:F2} s) : porte ouverte à {opened:F2} s, la couche se lève à {rose:F2} s (première mesure {Line(opened):F2} s), "
                + $"porte fermée à {shut:F2} s, elle baisse à {fell:F2} s (première mesure {Line(shut):F2} s), plus grand saut par image {worstStep:F4}");
        }
        // The big calls: the music steps back fast, holds, comes back slowly, without a jump at 60 images a second; a deeper call goes deeper, a shallower one changes nothing.
        foreach (var (name, depth, hold) in new[] { ("Cor (0,45, 1,4 s)", 0.45, 1.4), ("Alerte (0,7, 0,6 s)", 0.7, 0.6) })
        {
            var ducker = new MusicMix.Ducker();
            ducker.Trigger(depth, hold);
            double level = 1, jump = 0, toDepth = -1, back = -1, deepest = 1;
            for (var f = 1; f < 10 * 60; f++)
            {
                var next = ducker.Update(1 / 60.0);
                jump = Math.Max(jump, Math.Abs(next - level));
                level = next;
                deepest = Math.Min(deepest, level);
                if (toDepth < 0 && level <= depth + 0.02) toDepth = f / 60.0;
                if (back < 0 && f > 20 && level >= 0.98) back = f / 60.0 - hold;
            }
            ok &= deepest >= depth - 0.02 && deepest <= depth + 0.005 && toDepth is > 0 and < 0.25 && back is > 0.8 and < 2.2 && jump < 0.45;
            GD.Print($"Effacement, {name} : à {depth + 0.02:F2} en {toDepth:F2} s (creux {deepest:F3}), tenu {hold} s, revenu à 0,98 {back:F2} s après, plus grand saut par image {jump:F3}");
        }
        var mixed = new MusicMix.Ducker();
        mixed.Trigger(0.7, 0.6);
        mixed.Trigger(0.45, 1.4);
        mixed.Trigger(0.7, 0.6);
        double floor = 1;
        for (var f = 0; f < 60; f++) floor = Math.Min(floor, mixed.Update(1 / 60.0));
        ok &= floor < 0.47;
        GD.Print($"Effacement, une alerte sous un cor : creux {floor:F3} (le plus profond tient)");
        GD.Print(ok ? "Transitions : OK" : "Transitions : ÉCHEC");
    }

    /// <summary>The lot each theme turns through, and `MusicPlayer.Choose` on it a thousand times: never the same piece twice in a row, every piece reached.</summary>
    static void Check(List<(MusicTheme Theme, string Piece)> pieces)
    {
        foreach (var theme in new[] { MusicTheme.Menu, MusicTheme.Galaxy, MusicTheme.Battle })
        {
            var lot = pieces.Where(p => p.Theme == theme).Select(p => p.Piece).ToList();
            var (before, repeats, seen) = (lot[0], 0, new HashSet<string> { lot[0] });
            for (var i = 0; i < 1000; i++)
            {
                var next = MusicPlayer.Choose(lot, before, Random.Shared);
                if (next == before) repeats++;
                seen.Add(next);
                before = next;
            }
            GD.Print($"Lot {theme} ({lot.Count}) : {string.Join(", ", lot)} ; 1000 tirages, {repeats} répétition(s), {seen.Count} morceaux atteints");
        }
    }
}

/// <summary>
/// The curves of the music's changes, apart from the player so that they can be checked: the cross-fade's,
/// a one-way smoothing, and the gate a battle layer comes and goes through.
/// </summary>
internal static class MusicMix
{
    /// <summary>
    /// The volume of a deck whose share of a cross-fade is `g`, 0 to 1: eased at both ends, and of equal
    /// power with the deck taking the rest (the squares of Fade(g) and Fade(1 - g) add up to 1), so that
    /// the middle of a fade is not a dip.
    /// </summary>
    public static double Fade(double g)
    {
        var k = Math.Clamp(g, 0, 1);
        return Math.Sin(k * k * (3 - 2 * k) * Math.PI / 2);
    }

    /// <summary>`now` moving towards `goal` at a steady pace, as if it crossed 0 to 1 in `down` seconds when falling, `up` when rising.</summary>
    public static double Follow(double now, double goal, double delta, double down, double up)
    {
        var step = delta / (goal < now ? down : up);
        return goal < now ? Math.Max(goal, now - step) : Math.Min(goal, now + step);
    }

    /// <summary>The gates of a battle's second layer (ships trade fire) and third (its height), as the intensity (0 to 1) moves them.</summary>
    public static Gate Motion() => new(0.26, 0.12, 4);
    public static Gate Fury() => new(0.60, 0.40, 4);

    /// <summary>
    /// A battle layer's gate: it opens when the intensity reaches `On`, and shuts only once the
    /// intensity has stayed under `Off` (lower) for `Hold` seconds, so that fighting that rises and
    /// falls around one level does not make the layer pump. Its volume then rides to 1 or 0 on a smooth
    /// ramp, in two seconds up and five down.
    /// </summary>
    internal sealed class Gate(double on, double off, double hold)
    {
        public readonly double On = on, Off = off;
        public bool Open { get; private set; }
        double below, ramp;
        /// <summary>What the ramp follows: `Open`, at once, or as it stood at the last bar line when the layers keep to the bar.</summary>
        bool applied;
        /// <summary>Seconds to ride up and down: two and five, or 0.4 and 1.2 when the layers keep to the bar (they enter on a downbeat, so they can enter fast).</summary>
        const double In = 2, Out = 5, BarIn = 0.4, BarOut = 1.2;

        /// <summary>
        /// The layer's volume, 0 to 1, after `delta` seconds at this intensity. `onBar` null: the layer
        /// comes and goes as the gate opens and shuts. A bool: the layer keeps to the bar, and follows
        /// the gate only from the frame where `onBar` is true (a bar line has just passed).
        /// </summary>
        public double Update(double intensity, double delta, bool? onBar = null)
        {
            if (!Open) Open = intensity >= On;
            else
            {
                below = intensity < Off ? below + delta : 0;
                if (below >= hold) Open = false;
            }
            if (onBar is not false) applied = Open;
            var (rise, fall) = onBar is null ? (In, Out) : (BarIn, BarOut);
            ramp = applied ? Math.Min(1, ramp + delta / rise) : Math.Max(0, ramp - delta / fall);
            return ramp * ramp * (3 - 2 * ramp);
        }

        /// <summary>The layer goes at its usual pace, at once (not waiting for a bar line).</summary>
        public void Release() => (Open, below, applied) = (false, 0, false);

        public void Reset() => (Open, below, ramp, applied) = (false, 0, 0, false);
    }

    /// <summary>
    /// What the big calls do to the music: it steps back to a depth (fast), holds there, then returns
    /// (slowly). A deeper call during the hold goes deeper; a shallower one changes nothing.
    /// </summary>
    internal sealed class Ducker
    {
        public double Level { get; private set; } = 1;
        double goal = 1, hold;
        /// <summary>Time constants, in seconds: going down 0.03 (a tenth of a second to get there), coming back 0.45 (a second and a half).</summary>
        const double Down = 0.03, Up = 0.45;

        public void Trigger(double depth, double seconds)
        {
            goal = hold > 0 ? Math.Min(goal, depth) : depth;
            hold = Math.Max(hold, seconds);
        }

        public double Update(double delta)
        {
            if (hold > 0) hold -= delta;
            else goal = 1;
            Level += (goal - Level) * (1 - Math.Exp(-delta / (goal < Level ? Down : Up)));
            return Level;
        }
    }
}

/// <summary>
/// Plays the music: two players to cross-fade the themes, and a piece of a theme into the next;
/// a battle's three layers in one synchronized stream whose volumes follow the intensity; a player
/// for the stings.
/// </summary>
public partial class MusicPlayer : Node
{
    /// <summary>Seconds to cross-fade from a theme to the next; the first one, under the opening, comes in slower.</summary>
    const double CrossFade = 2.5, FirstFade = 4;
    /// <summary>
    /// A piece that has played this long gives way to another of its theme, cross-fading over
    /// TurnFade seconds so that it is gone as its loop ends.
    /// </summary>
    const double Turn = 150, TurnFade = 4;
    /// <summary>How long the intensity takes to fall by e, with no more fighting: some ten seconds to calm down.</summary>
    const double Settle = 6;
    /// <summary>Under a sting, the music steps back to this share, in half a second, and comes back over six seconds.</summary>
    const double Duck = 0.3, DuckIn = 0.5, DuckOut = 6;
    /// <summary>Paused, the music steps back to this share in a third of a second, and comes back over a second and a half.</summary>
    const double Hush = 0.5, HushIn = 0.3, HushOut = 1.5;
    /// <summary>A battle's music leaves over this long, after a sting (the battle is over), instead of the usual cross-fade.</summary>
    const double AfterBattle = 4;

    readonly ConcurrentQueue<(Music.Stem Stem, AudioStreamWav Stream)> rendered = new();
    /// <summary>Each theme's pieces ready to play, in the order they came.</summary>
    readonly Dictionary<MusicTheme, List<AudioStream>> pieces = [];
    /// <summary>The piece each theme played last: the next one is another.</summary>
    readonly Dictionary<MusicTheme, AudioStream> last = [];
    /// <summary>A battle piece's layers as they come, until all are in.</summary>
    readonly Dictionary<string, AudioStreamWav?[]> layering = [];
    readonly Dictionary<string, AudioStreamWav> stings = [];
    readonly Deck[] decks = new Deck[2];
    AudioStreamPlayer sting = null!;
    MusicTheme wanted = MusicTheme.None;
    bool started;
    double master, intensity, energy, duck = 1, hush = 1, sinceSting = 1e9;
    /// <summary>The big calls' step back, apart from the stings'.</summary>
    readonly MusicMix.Ducker under = new();
    /// <summary>A battle piece's bar, in seconds, so that its layers enter on a downbeat; and the bar the playback was in last frame.</summary>
    readonly Dictionary<AudioStream, double> bars = [];
    int lastBar = -1;
    bool paused;
    /// <summary>The battle's second and third layers: when each comes in and goes, with hysteresis.</summary>
    readonly MusicMix.Gate[] gates = [MusicMix.Motion(), MusicMix.Fury()];
    readonly double[] layers = [1, 0, 0];
    AudioEffectRecord? recorder;
    /// <summary>Set by the rendering thread once every piece is out of it, for a recording run's measure.</summary>
    volatile bool allRendered;
    bool measured;

    /// <summary>A player and its share of the volume, going to `Target`; how long its piece has played.</summary>
    sealed class Deck(AudioStreamPlayer player)
    {
        public readonly AudioStreamPlayer Player = player;
        public MusicTheme Theme;
        public double Gain, Target, Speed, Played;
    }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        for (var i = 0; i < decks.Length; i++)
        {
            var p = new AudioStreamPlayer();
            AddChild(p);
            decks[i] = new Deck(p);
        }
        sting = new AudioStreamPlayer();
        AddChild(sting);
        if (Dev.MusicRecord is not null)
        {
            recorder = new AudioEffectRecord();
            AudioServer.AddBusEffect(0, recorder);
            recorder.SetRecordingActive(true);
        }
        if (recorder is not null) Measure("avant la musique");
        // Below the loading's own work: the forge has every core first. The samples are
        // compressed here too, and only the compressed stream goes to the main thread.
        var thread = new System.Threading.Thread(() =>
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            // Godot keeps the stream: the samples stay here, to be collected.
            foreach (var s in Music.Render())
            {
                if (!Compress(s)) return;
            }
            if (recorder is not null) GD.Print($"Musique rendue en {watch.Elapsed.TotalSeconds:F2} s");
            // .NET would keep the rendering's buffers reserved for good: one collection, a few
            // milliseconds, gives them back.
            MusicTrack.Release();
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
            allRendered = true;
        }) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal, Name = "Musique" };
        thread.Start();
    }

    readonly object closing = new();
    bool quitting;

    bool Compress(Music.Stem stem)
    {
        lock (closing)
        {
            if (quitting) return false;
            rendered.Enqueue((stem with { Wav = [] }, Music.Stream(stem)));
            return true;
        }
    }

    public override void _ExitTree()
    {
        lock (closing) quitting = true;
    }

    public void Request(MusicTheme theme)
    {
        wanted = theme;
        if (Current() is { } d && d.Theme == theme && d.Target > 0) return;
        Switch();
    }

    /// <summary>The deck playing the wanted theme, or the one coming in.</summary>
    Deck? Current() => decks.FirstOrDefault(d => d.Target > 0);

    /// <summary>Fades out what plays and brings the wanted theme in, once a piece of it is rendered.</summary>
    void Switch()
    {
        // One time for both sides, so that what goes and what comes stay of equal power; a battle just over gives way slowly.
        var fade = !started ? FirstFade : sinceSting < 60 && decks.Any(d => d.Theme == MusicTheme.Battle && d.Target > 0) ? AfterBattle : CrossFade;
        foreach (var d in decks)
        {
            if (d.Theme == wanted && wanted != MusicTheme.None) continue;
            d.Target = 0;
            d.Speed = 1 / fade;
        }
        if (wanted == MusicTheme.None || decks.Any(d => d.Theme == wanted && d.Target > 0)) return;
        // A deck still fading out of the theme comes back up from where it is; else the quieter one takes a piece of it.
        var deck = decks.FirstOrDefault(d => d.Theme == wanted && d.Player.Playing);
        if (deck is null)
        {
            if (Pick(wanted) is not { } stream) return;
            deck = decks.OrderBy(d => d.Gain).First();
            Load(deck, wanted, stream);
        }
        deck.Target = 1;
        deck.Speed = 1 / fade;
        started = true;
        if (wanted == MusicTheme.Battle)
        {
            energy = intensity = 0;
            foreach (var g in gates) g.Reset();
            layers[1] = layers[2] = 0;
            duck = 1;
            sinceSting = 1e9;
        }
    }

    /// <summary>The piece a theme plays next: its first the first time, then any other than the one it played last.</summary>
    AudioStream? Pick(MusicTheme theme)
    {
        if (!pieces.TryGetValue(theme, out var list)) return null;
        if (!last.TryGetValue(theme, out var before)) return last[theme] = list[0];
        return last[theme] = Choose(list, before, Random.Shared);
    }

    /// <summary>Any piece of the lot but `before`, or `before` when it is alone.</summary>
    internal static T Choose<T>(IReadOnlyList<T> list, T before, Random random) where T : notnull
    {
        var others = list.Where(p => !p.Equals(before)).ToList();
        return others.Count == 0 ? before : others[random.Next(others.Count)];
    }

    static void Load(Deck deck, MusicTheme theme, AudioStream stream)
    {
        deck.Theme = theme;
        deck.Gain = deck.Played = 0;
        deck.Player.Stream = stream;
        deck.Player.VolumeDb = -80;
        deck.Player.Play();
    }

    /// <summary>The piece playing gives way, as its loop ends, to another of its theme on the other deck.</summary>
    void TurnFrom(Deck from)
    {
        if (Pick(from.Theme) is not { } stream || stream == from.Player.Stream) return;
        var to = decks.First(d => d != from);
        Load(to, from.Theme, stream);
        (to.Target, to.Speed) = (1, 1 / TurnFade);
        (from.Target, from.Speed) = (0, 1 / TurnFade);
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
        if (!stings.TryGetValue(won ? "victory" : "defeat", out var s)) return;
        sting.Stream = s;
        sting.Play();
        sinceSting = 0;
        // The battle's layers fall away over their usual time, to its calm.
        energy = 0;
        foreach (var g in gates) g.Release();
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
        while (rendered.TryDequeue(out var r)) Take(r.Stem, r.Stream);
        if (recorder is not null && allRendered && rendered.IsEmpty && !measured)
        {
            measured = true;
            Measure($"musique prête, ses flux tiennent {held / 1048576.0:F1} Mio");
        }
        var settings = Settings.Current;
        var target = settings.Muted ? 0 : Math.Clamp(settings.MusicVolume, 0, 1) * Music.Level;
        // Quick but never a jump: muting with M must not click.
        master += (target - master) * Math.Min(1, delta / 0.15);
        // The intensity holds while the battle is paused.
        if (!paused) energy *= Math.Exp(-delta / Settle);
        intensity = 1 - Math.Exp(-energy);
        // The stings duck the music, which comes back slowly once they are over; a pause hushes it, quickly, and it comes back gently.
        sinceSting += delta;
        duck = MusicMix.Follow(duck, sting.Playing || sinceSting < 0.3 ? Duck : 1, delta, DuckIn, DuckOut);
        hush = MusicMix.Follow(hush, paused ? Hush : 1, delta, HushIn, HushOut);
        var calls = under.Update(delta);
        if (Current() is { Gain: >= 1 } now && now.Played >= Turn && now.Player.Stream is { } playing
            && playing.GetLength() - now.Player.GetPlaybackPosition() <= TurnFade && pieces.GetValueOrDefault(now.Theme)?.Count > 1)
        {
            TurnFrom(now);
        }
        // The layers come and go on the downbeat: whether the battle piece has just passed a bar line.
        bool? onBar = null;
        if (Current() is { Theme: MusicTheme.Battle, Player: { Playing: true, Stream: { } piece } battlePlayer } && bars.TryGetValue(piece, out var bar))
        {
            var index = (int)Math.Floor(battlePlayer.GetPlaybackPosition() / bar);
            onBar = index != lastBar;
            lastBar = index;
        }
        else lastBar = -1;
        // Paused, the layers stay as they are.
        for (var i = 0; i < gates.Length; i++) layers[i + 1] = gates[i].Update(intensity, paused ? 0 : delta, onBar);
        foreach (var d in decks)
        {
            if (d.Gain != d.Target) d.Gain = d.Gain < d.Target ? Math.Min(d.Target, d.Gain + d.Speed * delta) : Math.Max(d.Target, d.Gain - d.Speed * delta);
            if (!d.Player.Playing) continue;
            d.Played += delta;
            var level = MusicMix.Fade(d.Gain) * master * Math.Min(duck, calls) * hush;
            if (d.Gain <= 0 && d.Target <= 0)
            {
                d.Player.Stop();
                d.Theme = MusicTheme.None;
                continue;
            }
            d.Player.VolumeDb = Mathf.LinearToDb((float)Math.Max(level, 1e-5));
            if (d.Player.Stream is AudioStreamSynchronized battle)
            {
                for (var i = 0; i < 3; i++) battle.SetSyncStreamVolume(i, Mathf.LinearToDb((float)Math.Max(layers[i], 1e-5)));
            }
        }
        sting.VolumeDb = Mathf.LinearToDb((float)Math.Max(master, 1e-5));
        // A recording run says how the music followed the screens and the fighting.
        if (recorder is not null && (logged += delta) >= 2)
        {
            logged = 0;
            var decksNow = string.Join(", ", decks.Select(d => $"{d.Theme} {pieces.GetValueOrDefault(d.Theme)?.IndexOf(d.Player.Stream!) ?? -1} {d.Gain:F2} à {d.Player.GetPlaybackPosition():F1} s"));
            GD.Print($"Musique {Time.GetTicksMsec() / 1000.0:F1} s : {decksNow}, intensité {intensity:F2}, couches {layers[0]:F2} {layers[1]:F2} {layers[2]:F2}");
        }
    }

    double logged;

    /// <summary>A rendered piece, here on the main thread: a sting, a theme's piece, or a battle's layer, the piece once all its layers are in.</summary>
    void Take(Music.Stem s, AudioStreamWav wav)
    {
        if (recorder is not null) held += (ulong)wav.Data.Length;
        if (s.Theme == MusicTheme.None) stings[s.Piece] = wav;
        else if (s.Layer < 0) Add(s.Theme, wav);
        else
        {
            if (!layering.TryGetValue(s.Piece, out var parts)) layering[s.Piece] = parts = new AudioStreamWav?[Music.LayerNames.Length];
            parts[s.Layer] = wav;
            if (parts.All(p => p is not null))
            {
                layering.Remove(s.Piece);
                var battle = new AudioStreamSynchronized { StreamCount = parts.Length };
                if (MusicScore.Bar(s.Piece) is > 0 and var length) bars[battle] = length;
                for (var i = 0; i < parts.Length; i++)
                {
                    battle.SetSyncStream(i, parts[i]);
                    battle.SetSyncStreamVolume(i, i == 0 ? 0 : -80);
                }
                Add(s.Theme, battle);
            }
        }
        // The theme asked for before it was ready.
        if (wanted != MusicTheme.None && Current() is null) Switch();
    }

    void Add(MusicTheme theme, AudioStream stream)
    {
        if (!pieces.TryGetValue(theme, out var list)) pieces[theme] = list = [];
        list.Add(stream);
    }

    /// <summary>The compressed streams' size, counted on a recording run.</summary>
    ulong held;

    /// <summary>A recording run's memory measure: Godot's own, where the streams' samples live, and .NET's once collected.</summary>
    static void Measure(string when)
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GD.Print($"Musique, {when} : mémoire de Godot {OS.GetStaticMemoryUsage() / 1048576.0:F1} Mio, tas .NET {GC.GetTotalMemory(true) / 1048576.0:F1} Mio"
            + $" ({GC.GetGCMemoryInfo().TotalCommittedBytes / 1048576.0:F1} Mio réservés), processus {System.Environment.WorkingSet / 1048576.0:F0} Mio");
    }
}
