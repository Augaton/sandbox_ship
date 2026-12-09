// The rotation's other directions, written out for MusicTrack as MusicScore writes today's: the
// workshop's B "Amirauté" (an orchestra), C "Dérive" (FM and a sequencer) and D "Puce" (a sound
// chip), one galaxy piece and one battle piece in three layers each. Ported from the workshop's
// engine (audio.js); the random draws differ, the notes do not. Seeds are the workshop's.
namespace SandboxShip.Core;

public static partial class MusicScore
{
    /// <summary>A melody's notes (beats into the chord, beats held, MIDI), placed from `at` with a beat of `beat` seconds.</summary>
    static void Sing((double At, double Hold, int Midi)[] notes, double at, double beat, Action<double, double, int> play)
    {
        foreach (var (b, h, m) in notes) play(at + b * beat, h * beat, m);
    }

    // B "Amirauté".

    /// <summary>The galaxy's, B: pizzicati moving over held strings, a timpani on each chord, a flute-like lead over the second half. E dorian, 92 a minute.</summary>
    public static MusicTrack GalaxyB()
    {
        const double Beat = 60.0 / 92, Length = 8 * Beat;
        var t = new MusicTrack(8 * Length, 9, 223, echoTime: Beat * 0.75, echoFeedback: 0.28, roomSize: 0.86, roomWet: 0.35);
        Chord[] chords =
        [
            new(40, [55, 59, 62, 66]), new(36, [52, 55, 59, 64]), new(38, [54, 57, 62, 66]), new(35, [54, 59, 62, 66]),
            new(40, [55, 59, 64, 67]), new(45, [57, 60, 64, 69]), new(36, [55, 60, 64, 67]), new(38, [54, 57, 62, 69]),
        ];
        (double, double, int)[][] melody =
        [
            [(0, 3, 71), (3, 1, 74), (4, 4, 76)], [(0, 2, 72), (2, 2, 71), (4, 4, 69)],
            [(0, 3, 67), (3, 1, 69), (4, 3, 71), (7, 1, 74)], [(0, 6, 73), (6, 2, 69)],
        ];
        int[] pizz = [0, 2, 1, 3, 2, 1, 3, 2, 0, 2, 1, 3, 2, 3, 1, 2];
        for (var i = 0; i < chords.Length; i++)
        {
            var at = i * Length;
            var (bass, pad) = (chords[i].Bass, chords[i].Pad);
            foreach (var m in pad) t.Strings(at, Length, m, 0.05, att: 1.5, rel: 1.8, cut: 1800);
            t.Strings(at, Length, bass + 12, 0.1, att: 0.8, rel: 1.4, cut: 900);
            for (var e = 0; e < pizz.Length; e++)
            {
                t.Pluck(at + e * Beat / 2 + t.Jitter(0.006), pad[pizz[e]], e % 4 == 0 ? 0.1 : 0.07, 0.16, e % 2 == 1 ? 0.4 : -0.4, 0.2, 0.3, 2400);
            }
            t.Timpani(at, bass + 12, 0.08);
            if (i % 2 == 0) t.Bell(at + 4 * Beat, pad[3] + 24, 0.04, 0.4);
            if (i >= 4) Sing(melody[i - 4], at, Beat, (w, h, m) => t.Lead(w, h - 0.04, m + 12, 0.07, -0.15, 3000, 0.3, 0.5));
        }
        return t;
    }

    const double BattleBeatB = 0.5;
    const double BattleLoopB = 16 * 4 * BattleBeatB;

    static readonly Chord[] BattleChordsB =
    [
        new(36, [55, 60, 63]), new(32, [56, 60, 63]), new(39, [55, 58, 63]), new(34, [53, 58, 62]),
        new(36, [55, 60, 63]), new(41, [56, 60, 65]), new(43, [55, 60, 62]), new(43, [55, 59, 62]),
    ];

    static MusicTrack BattleTrackB(int seed, double wet) =>
        new(BattleLoopB, 8, seed, echoTime: BattleBeatB * 0.75, echoFeedback: 0.25, roomSize: 0.86, roomWet: wet);

    /// <summary>B's first battle layer: low strings, a choir on "ou", timpani on the bar. C minor, 120 a minute.</summary>
    public static MusicTrack BattleCalmB()
    {
        var t = BattleTrackB(231, 0.4);
        const double Length = 8 * BattleBeatB, B = BattleBeatB;
        for (var i = 0; i < BattleChordsB.Length; i++)
        {
            var at = i * Length;
            var (bass, pad) = (BattleChordsB[i].Bass, BattleChordsB[i].Pad);
            t.Strings(at, Length, bass + 12, 0.16, att: 0.6, rel: 1.2, cut: 900);
            t.Strings(at, Length, bass, 0.12, att: 0.5, rel: 1.2, cut: 600);
            foreach (var m in pad) t.Strings(at, Length, m - 12, 0.06, att: 1.0, rel: 1.4, cut: 1400);
            t.Choir(at, Length, pad[0], 0.05, 'u', att: 1.2, rel: 1.6);
            t.Timpani(at, bass + 12, 0.16);
            t.Timpani(at + 4 * B, bass + 12, 0.1);
            t.Timpani(at + 7.5 * B, bass + 19, 0.06);
        }
        return t;
    }

    /// <summary>B's second layer: an ostinato of strings in sixteenths, taikos on the beat.</summary>
    public static MusicTrack BattleMotionB()
    {
        var t = BattleTrackB(237, 0.3);
        const double Length = 8 * BattleBeatB, B = BattleBeatB;
        int[] index = [0, 0, 1, 0, 2, 0, 1, 0, 0, 0, 1, 0, 2, 1, 2, 1];
        for (var i = 0; i < BattleChordsB.Length; i++)
        {
            var at = i * Length;
            var pad = BattleChordsB[i].Pad;
            for (var s = 0; s < 32; s++)
            {
                t.Strings(at + s * B / 4, B / 4 * 0.6, pad[index[s % 16]] - 12, s % 4 == 0 ? 0.13 : 0.09, att: 0.006, rel: 0.06, cut: 2600, width: 0.4, room: 0.3);
            }
            for (var bar = 0; bar < 2; bar++)
            {
                var b = at + bar * 4 * B;
                t.Taiko(b, 0.28, -0.2);
                t.Taiko(b + 2 * B, 0.22, 0.2);
                if (bar == 1)
                {
                    t.Taiko(b + 3.5 * B, 0.16, 0.3);
                    t.Taiko(b + 3.75 * B, 0.18, -0.3);
                }
            }
        }
        return t;
    }

    /// <summary>B's third layer: the theme on horns in octaves, brass stabs, snare, cymbals.</summary>
    public static MusicTrack BattleFuryB()
    {
        var t = BattleTrackB(241, 0.3);
        const double Length = 8 * BattleBeatB, B = BattleBeatB;
        (double, double, int)[][] theme =
        [
            [(0, 3, 67), (3, 1, 63), (4, 2, 67), (6, 2, 72)], [(0, 4, 72), (4, 2, 70), (6, 2, 68)],
            [(0, 3, 67), (3, 1, 70), (4, 4, 75)], [(0, 4, 74), (4, 2, 72), (6, 2, 70)],
            [(0, 3, 72), (3, 1, 75), (4, 2, 79), (6, 2, 77)], [(0, 4, 75), (4, 2, 72), (6, 2, 77)],
            [(0, 4, 74), (4, 4, 72)], [(0, 6, 71), (6, 2, 74)],
        ];
        for (var i = 0; i < BattleChordsB.Length; i++)
        {
            var at = i * Length;
            var (bass, pad) = (BattleChordsB[i].Bass, BattleChordsB[i].Pad);
            Sing(theme[i], at, B, (w, h, m) =>
            {
                t.Horn(w, h - 0.04, m, 0.14, bright: 1500, pan: -0.2);
                t.Horn(w, h - 0.04, m - 12, 0.1, bright: 1200, pan: 0.2);
            });
            foreach (var m in pad) t.Brass(at + 2.5 * B, B * 0.5, m, 0.07, (m % 3 - 1) * 0.3);
            foreach (var m in pad) t.Brass(at + 6.5 * B, B * 0.5, m, 0.06, (m % 3 - 1) * 0.3);
            t.Timpani(at, bass + 12, 0.2);
            for (var bar = 0; bar < 2; bar++)
            {
                var b = at + bar * 4 * B;
                t.Snare(b + B, 0.22, 0.15);
                t.Snare(b + 3 * B, 0.22, 0.15);
                t.Taiko(b, 0.3);
            }
            for (var k = 0; k < 8; k++) t.Snare(at + 7 * B + k * B / 8, 0.06 + k * 0.02, 0.1);
            if (i % 2 == 1) t.Cymbal(at + 4 * B, 4 * B, 0.1, swell: true);
            else t.Cymbal(at, 3, 0.12);
        }
        return t;
    }

    // C "Dérive".

    /// <summary>The galaxy's, C: a sequencer in sixteenths whose filter opens over the loop, FM pads, a kick on the half time. A aeolian, 100 a minute.</summary>
    public static MusicTrack GalaxyC()
    {
        const double Beat = 0.6, Length = 8 * Beat, Loop = 8 * Length;
        var t = new MusicTrack(Loop, 9, 323, echoTime: Beat * 0.75, echoFeedback: 0.35, roomSize: 0.86, roomWet: 0.35);
        (int Root, int[] Tones)[] chords =
        [
            (45, [0, 3, 7, 10]), (41, [0, 4, 7, 11]), (43, [0, 4, 7, 10]), (40, [0, 3, 7, 10]),
            (45, [0, 3, 7, 10]), (38, [0, 3, 7, 10]), (41, [0, 4, 7, 11]), (43, [0, 4, 7, 10]),
        ];
        (int Tone, int Octave)[] figure =
        [
            (0, 0), (0, 1), (2, 0), (0, 1), (1, 0), (0, 1), (2, 0), (3, 0), (0, 0), (0, 1), (2, 0), (0, 1), (1, 1), (0, 1), (2, 0), (1, 0),
        ];
        for (var i = 0; i < chords.Length; i++)
        {
            var at = i * Length;
            var (root, tones) = chords[i];
            for (var s = 0; s < 32; s++)
            {
                var when = at + s * Beat / 4;
                var (k, oct) = figure[s % 16];
                t.Seq(when, Beat / 4 * 0.8, root + 12 + tones[k] + 12 * oct, s % 4 == 0 ? 0.11 : 0.08,
                    cut: 300 + 1400 * (0.5 - 0.5 * Math.Cos(Math.Tau * when / Loop)), env: 1800, decay: 0.09, q: 3.5, pan: s % 2 == 1 ? 0.3 : -0.3, echo: 0.3, room: 0.2);
            }
            foreach (var d in tones) t.FmPad(at, Length, root + 24 + d, 0.04, att: 1.5, rel: 2, ratio: 2, index: 0.9, cut: 2400);
            t.Sub(at, Length - 0.1, root, 0.12, 0.02, 0.2);
            for (var bar = 0; bar < 2; bar++) t.Kick(at + bar * 4 * Beat, 0.2);
            for (var e = 0; e < 8; e++) t.Hat(at + (e + 0.5) * Beat, 0.03, 0.3);
        }
        return t;
    }

    const double BattleBeatC = 60.0 / 110;
    const double BattleLoopC = 16 * 4 * BattleBeatC;

    static readonly (int Root, int[] Tones)[] BattleChordsC =
    [
        (40, [0, 3, 7]), (41, [0, 4, 7]), (43, [0, 4, 7]), (41, [0, 4, 7]), (40, [0, 3, 7]), (36, [0, 4, 7]), (38, [0, 4, 7]), (41, [0, 4, 7]),
    ];

    static readonly int[] SequenceC = [0, 0, 1, 0, 2, 0, 1, 0, 0, 2, 1, 0, 2, 1, 0, 1];

    static MusicTrack BattleTrackC(int seed, double wet) =>
        new(BattleLoopC, 8, seed, echoTime: BattleBeatC * 0.75, echoFeedback: 0.32, roomSize: 0.85, roomWet: wet);

    /// <summary>C's first battle layer: a pulsing sub, a filtered sequence, a dark pad. E phrygian, 110 a minute.</summary>
    public static MusicTrack BattleCalmC()
    {
        var t = BattleTrackC(331, 0.35);
        const double Length = 8 * BattleBeatC, B = BattleBeatC;
        for (var i = 0; i < BattleChordsC.Length; i++)
        {
            var at = i * Length;
            var (root, tones) = BattleChordsC[i];
            foreach (var d in tones) t.FmPad(at, Length, root + 12 + d, 0.06, ratio: 1, index: 1.6, cut: 1400, att: 1.2, rel: 1.8);
            for (var e = 0; e < 16; e++) t.Sub(at + e * B / 2, B / 2 * 0.7, root, e % 2 == 1 ? 0.06 : 0.09);
            for (var s = 0; s < 32; s++) t.Seq(at + s * B / 4, B / 4 * 0.7, root + 12 + tones[SequenceC[s % 16]], 0.07, cut: 250, env: 500, decay: 0.08, q: 3, pan: s % 2 == 1 ? 0.25 : -0.25);
        }
        return t;
    }

    /// <summary>C's second layer: the sequence opened, the pad pumping, an open hat.</summary>
    public static MusicTrack BattleMotionC()
    {
        var t = BattleTrackC(337, 0.3);
        const double Length = 8 * BattleBeatC, B = BattleBeatC;
        for (var i = 0; i < BattleChordsC.Length; i++)
        {
            var at = i * Length;
            var (root, tones) = BattleChordsC[i];
            for (var s = 0; s < 32; s++)
            {
                t.Seq(at + s * B / 4, B / 4 * 0.75, root + 24 + tones[SequenceC[(s + 3) % 16]] + (s % 8 == 6 ? 12 : 0), s % 4 == 0 ? 0.08 : 0.06,
                    cut: 500, env: 2600, decay: 0.1, q: 4, pan: s % 2 == 1 ? -0.35 : 0.35, echo: 0.3);
            }
            for (var e = 0; e < 8; e++) t.Hat(at + (e + 0.5) * B, 0.05, 0.25, true);
            foreach (var d in tones) t.FmPad(at, Length, root + 24 + d, 0.05, pump: B, att: 0.3, rel: 0.6, index: 1, cut: 2600);
        }
        return t;
    }

    /// <summary>C's third layer: four on the floor, claps, an acid line, noise risers.</summary>
    public static MusicTrack BattleFuryC()
    {
        var t = BattleTrackC(341, 0.25);
        const double Length = 8 * BattleBeatC, B = BattleBeatC;
        (double, double, int)[][] melody =
        [
            [(0, 1.5, 76), (1.5, 1.5, 79), (3, 1, 83), (4, 3, 81), (7, 1, 79)], [(0, 1.5, 77), (1.5, 1.5, 81), (3, 1, 84), (4, 4, 81)],
            [(0, 1.5, 79), (1.5, 1.5, 83), (3, 1, 86), (4, 3, 83), (7, 1, 81)], [(0, 2, 81), (2, 2, 77), (4, 4, 76)],
            [(0, 1, 76), (1, 1, 77), (2, 2, 79), (4, 2, 83), (6, 2, 79)], [(0, 2, 79), (2, 2, 76), (4, 4, 72)],
            [(0, 2, 74), (2, 2, 78), (4, 4, 81)], [(0, 3, 77), (3, 1, 76), (4, 4, 77)],
        ];
        for (var i = 0; i < BattleChordsC.Length; i++)
        {
            var at = i * Length;
            var (root, tones) = BattleChordsC[i];
            for (var b = 0; b < 8; b++) t.Kick(at + b * B, 0.3);
            for (var b = 1; b < 8; b += 2) t.Clap(at + b * B, 0.22, 0.05);
            for (var h = 1; h < 32; h += 2) t.Hat(at + h * B / 4, h % 4 == 3 ? 0.06 : 0.035, -0.3);
            Sing(melody[i], at, B, (w, h, m) => t.Seq(w, h - 0.03, m, 0.09, cut: 600, env: 3500, decay: 0.18, q: 7, echo: 0.35, room: 0.25));
            foreach (var d in tones) t.Seq(at + 2.5 * B, B * 0.4, root + 24 + d, 0.05, cut: 900, env: 3000, decay: 0.06, q: 2, square: true);
            if (i % 2 == 1) t.Riser(at + 4 * B, 4 * B, 0.09);
        }
        return t;
    }

    // D "Puce".

    /// <summary>The galaxy's, D: a bouncing bass, a light noise kit, quick arpeggios, a thin pulse melody. D mixolydian, 112 a minute.</summary>
    public static MusicTrack GalaxyD()
    {
        const double Beat = 60.0 / 112, Length = 8 * Beat;
        var t = new MusicTrack(8 * Length, 6, 423, echoTime: Beat * 0.5, echoFeedback: 0.35, roomSize: 0.8, roomWet: 0.15);
        Chord[] chords =
        [
            new(38, [54, 57, 62]), new(36, [55, 60, 64]), new(43, [55, 59, 62]), new(38, [54, 57, 62]),
            new(35, [54, 59, 62]), new(36, [55, 60, 64]), new(43, [55, 59, 62]), new(45, [57, 61, 64]),
        ];
        (double, double, int)[][] melody =
        [
            [(0, 1, 74), (1, 1, 76), (2, 2, 78), (4, 1, 81), (5, 1, 78), (6, 2, 76)], [(0, 2, 79), (2, 1, 76), (3, 1, 72), (4, 4, 76)],
            [(0, 1, 74), (1, 1, 76), (2, 2, 79), (4, 2, 83), (6, 2, 81)], [(0, 4, 78), (4, 2, 74), (6, 2, 72)],
            [(0, 1, 74), (1, 1, 78), (2, 2, 81), (4, 2, 83), (6, 2, 81)], [(0, 2, 79), (2, 2, 76), (4, 2, 72), (6, 2, 76)],
            [(0, 3, 74), (3, 1, 79), (4, 4, 83)], [(0, 4, 81), (4, 2, 76), (6, 2, 73)],
        ];
        int[] bassLine = [0, 12, 7, 12, 0, 12, 7, 5];
        for (var i = 0; i < chords.Length; i++)
        {
            var at = i * Length;
            var (root, pad) = (chords[i].Bass, chords[i].Pad);
            for (var e = 0; e < 16; e++) t.ChipTri(at + e * Beat / 2, Beat / 2 * 0.6, root + bassLine[e % 8], 0.15);
            var high = pad.Select(m => m + 12).ToArray();
            for (var bar = 0; bar < 2; bar++)
            {
                var b = at + bar * 4 * Beat;
                t.ChipKick(b, 0.22);
                t.ChipKick(b + 2 * Beat, 0.2);
                t.ChipNoise(b + Beat, 0.07, clock: 6000, decay: 0.08);
                t.ChipNoise(b + 3 * Beat, 0.07, clock: 6000, decay: 0.08);
                for (var h = 0; h < 8; h++) t.ChipNoise(b + h * Beat / 2, h % 2 == 1 ? 0.03 : 0.02, clock: 16000, decay: 0.015, pan: 0.3);
                t.ChipArp(b, 4 * Beat * 0.95, high, 0.03, step: 1.0 / 40, duty: 0.125, echo: 0.2, pan: -0.3);
            }
            Sing(melody[i], at, Beat, (w, h, m) => t.Pulse(w, h * 0.9, m, 0.07, duty: 0.125, echo: 0.3, pan: 0.1));
        }
        return t;
    }

    const double BattleBeatD = 0.4;
    const double BattleLoopD = 16 * 4 * BattleBeatD;

    static readonly Chord[] BattleChordsD =
    [
        new(45, [57, 60, 64]), new(41, [57, 60, 65]), new(48, [55, 60, 64]), new(43, [55, 59, 62]),
        new(45, [57, 60, 64]), new(41, [57, 60, 65]), new(43, [55, 59, 62]), new(40, [56, 59, 64]),
    ];

    static MusicTrack BattleTrackD(int seed) =>
        new(BattleLoopD, 5, seed, echoTime: BattleBeatD * 0.75, echoFeedback: 0.3, roomSize: 0.78, roomWet: 0.12);

    /// <summary>D's first battle layer: a triangle in half notes, a slow arpeggio. A minor, 150 a minute.</summary>
    public static MusicTrack BattleCalmD()
    {
        var t = BattleTrackD(431);
        const double Length = 8 * BattleBeatD, B = BattleBeatD;
        for (var i = 0; i < BattleChordsD.Length; i++)
        {
            var at = i * Length;
            var (root, pad) = (BattleChordsD[i].Bass, BattleChordsD[i].Pad);
            for (var h = 0; h < 4; h++) t.ChipTri(at + h * 2 * B, 2 * B * 0.9, root - 12, 0.15);
            t.ChipArp(at, Length * 0.95, pad, 0.035, step: 1.0 / 12, duty: 0.5, echo: 0.3);
            t.ChipNoise(at, 0.05, clock: 3000, decay: 0.1);
        }
        return t;
    }

    /// <summary>D's second layer: a bass in octaves, fast arpeggios, a hat.</summary>
    public static MusicTrack BattleMotionD()
    {
        var t = BattleTrackD(437);
        const double Length = 8 * BattleBeatD, B = BattleBeatD;
        for (var i = 0; i < BattleChordsD.Length; i++)
        {
            var at = i * Length;
            var (root, pad) = (BattleChordsD[i].Bass, BattleChordsD[i].Pad);
            for (var e = 0; e < 16; e++) t.ChipTri(at + e * B / 2, B / 2 * 0.6, root + (e % 2 == 1 ? 0 : -12), 0.16);
            var high = pad.Select(m => m + 12).ToArray();
            for (var bar = 0; bar < 2; bar++) t.ChipArp(at + bar * 4 * B, 4 * B * 0.95, high, 0.03, step: 1.0 / 40, duty: 0.25, echo: 0.2, pan: 0.25);
            for (var h = 0; h < 16; h++) t.ChipNoise(at + h * B / 2, h % 2 == 1 ? 0.035 : 0.02, clock: 16000, decay: 0.015, pan: -0.25);
        }
        return t;
    }

    static readonly int[] MinorScale = [0, 2, 3, 5, 7, 8, 10];

    /// <summary>`steps` degrees from `midi` in the scale of `tonic` (a pitch class).</summary>
    static int Degrees(int midi, int steps, int tonic, int[] scale)
    {
        var pc = ((midi - tonic) % 12 + 12) % 12;
        var index = Array.IndexOf(scale, pc);
        if (index < 0) index = Math.Max(0, Array.FindIndex(scale, s => s > pc));
        var octave = (int)Math.Floor((midi - tonic - pc) / 12.0) * 12 + tonic;
        var k = index + steps;
        return octave + scale[(k % 7 + 7) % 7] + 12 * (int)Math.Floor(k / 7.0);
    }

    /// <summary>D's third layer: the melody and a counter line, the full kit, rolls.</summary>
    public static MusicTrack BattleFuryD()
    {
        var t = BattleTrackD(441);
        const double Length = 8 * BattleBeatD, B = BattleBeatD;
        (double, double, int)[][] melody =
        [
            [(0, 1, 76), (1, 1, 77), (2, 2, 76), (4, 1, 72), (5, 1, 74), (6, 2, 76)], [(0, 2, 77), (2, 1, 76), (3, 1, 74), (4, 4, 72)],
            [(0, 1, 72), (1, 1, 74), (2, 2, 76), (4, 2, 79), (6, 2, 76)], [(0, 4, 74), (4, 2, 71), (6, 2, 67)],
            [(0, 1, 81), (1, 1, 79), (2, 2, 76), (4, 2, 77), (6, 2, 76)], [(0, 2, 72), (2, 2, 77), (4, 4, 81)],
            [(0, 2, 79), (2, 2, 77), (4, 2, 76), (6, 2, 74)], [(0, 6, 76), (6, 2, 80)],
        ];
        for (var i = 0; i < BattleChordsD.Length; i++)
        {
            var at = i * Length;
            var root = BattleChordsD[i].Bass;
            Sing(melody[i], at, B, (w, h, m) =>
            {
                t.Pulse(w, h * 0.9, m, 0.075, duty: 0.5, vibRate: 6, vibDepth: 0.2, vibDelay: 0.2, echo: 0.2, pan: -0.15);
                var counter = Degrees(m, -2, 9, MinorScale);
                t.Pulse(w, h * 0.9, counter + (root == 40 && counter % 12 == 7 ? 1 : 0), 0.04, duty: 0.125, vibrato: false, echo: 0.2, pan: 0.25);
            });
            for (var bar = 0; bar < 2; bar++)
            {
                var b = at + bar * 4 * B;
                foreach (var k in new[] { 0, 1.5, 2 }) t.ChipKick(b + k * B, 0.24);
                t.ChipNoise(b + B, 0.08, clock: 6500, decay: 0.07);
                t.ChipNoise(b + 3 * B, 0.08, clock: 6500, decay: 0.07);
                if (bar == 1 && i % 2 == 1)
                {
                    for (var k = 0; k < 4; k++) t.ChipNoise(b + (3 + k / 4.0) * B, 0.05 + k * 0.012, clock: 7000, decay: 0.04);
                }
            }
        }
        return t;
    }
}
