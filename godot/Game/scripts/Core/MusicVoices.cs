// The instruments of the three other directions the rotation turns through (the workshop's B
// "Amirauté", C "Dérive" and D "Puce"): an orchestra of saws and formants, FM pads and a
// sequencer, a sound chip. Ported line for line from the workshop's engine (audio.js), on the
// same Note / NoteStereo / Svf / Decay as the first instruments; only the random draws differ.
namespace SandboxShip.Core;

public sealed partial class MusicTrack
{
    // B "Amirauté": strings, a choir, horns and drums.

    /// <summary>A string section: three bowed saws a little apart, each its own slow vibrato, the bow opening the filter.</summary>
    public void Strings(double at, double len, double midi, double volume, double att = 0.35, double rel = 0.7, double cut = 2200,
        double pan = 0, double room = 0.5, double echo = 0, double width = 1)
    {
        var f = Hz(midi);
        foreach (var (detune, side) in new[] { (-0.1, -0.55), (0.01, 0.0), (0.11, 0.55) })
        {
            var fv = f * Math.Pow(2, detune / 12);
            var (rate, offset) = (4.8 + rng.NextDouble() * 1.2, rng.NextDouble() * Math.Tau);
            var phase = rng.NextDouble();
            var (lo, hi) = (new Svf(0.7), new Svf(0.7));
            Note(at, len + rel, Math.Clamp(pan + side * width, -1, 1), echo, room, t =>
            {
                var e = Swell(t, len, att, rel) * volume / 3;
                if (e <= 0) return 0;
                var fq = fv * (1 + 0.007 * Math.Clamp((t - 0.2) / 0.5, 0, 1) * Math.Sin(Math.Tau * rate * t + offset));
                var x = Saw(phase, fq);
                phase = Wrap(phase + fq / Rate);
                return hi.High(lo.Low(x, cut * (0.55 + 0.45 * Math.Min(1, t / Math.Max(att, 0.02)))), 110) * e;
            });
        }
    }

    static readonly Dictionary<char, double[]> Vowels = new()
    {
        ['a'] = [730, 1090, 2440], ['o'] = [570, 840, 2410], ['u'] = [300, 870, 2240], ['e'] = [530, 1840, 2480],
    };

    /// <summary>A choir: two voices of saw through three vowel formants.</summary>
    public void Choir(double at, double len, double midi, double volume, char vowel = 'a', double att = 0.9, double rel = 1.5, double room = 0.7)
    {
        var formants = Vowels[vowel];
        var f = Hz(midi);
        foreach (var side in new[] { -0.5, 0.5 })
        {
            var fv = f * Math.Pow(2, side * 0.1 / 12);
            var rate = 5.2 + rng.NextDouble();
            var phase = rng.NextDouble();
            var (b1, b2, b3) = (new Svf(6), new Svf(6), new Svf(6));
            Note(at, len + rel, side * 0.8, 0.1, room, t =>
            {
                var e = Swell(t, len, att, rel) * volume / 2;
                if (e <= 0) return 0;
                var fq = fv * (1 + 0.006 * Math.Min(1, t / 0.6) * Math.Sin(Math.Tau * rate * t));
                var x = Saw(phase, fq);
                phase = Wrap(phase + fq / Rate);
                return (b1.Band(x, formants[0]) + 0.5 * b2.Band(x, formants[1]) + 0.2 * b3.Band(x, formants[2])) / 6 * e;
            });
        }
    }

    /// <summary>A French horn: two saws, warm, the filter opening as it is blown.</summary>
    public void Horn(double at, double len, double midi, double volume, double bright = 1100, double pan = 0, double echo = 0.08, double room = 0.6, double att = 0.1)
    {
        var f = Hz(midi);
        foreach (var (detune, side) in new[] { (-0.04, -0.3), (0.04, 0.3) })
        {
            var fv = f * Math.Pow(2, detune / 12);
            var phase = rng.NextDouble();
            var flt = new Svf(0.8);
            Note(at, len + 0.5, Math.Clamp(pan + side, -1, 1), echo, room, t =>
            {
                var e = Swell(t, len, att, 0.45) * volume / 2;
                if (e <= 0) return 0;
                var fq = fv * (1 + 0.004 * Math.Clamp((t - 0.35) / 0.5, 0, 1) * Math.Sin(Math.Tau * 5 * t));
                var x = Saw(phase, fq);
                phase = Wrap(phase + fq / Rate);
                return flt.Low(x, 250 + bright * Math.Min(1, t / 0.18)) * e;
            });
        }
    }

    /// <summary>A timpani: four struck partials sagging in pitch, a thud of low noise.</summary>
    public void Timpani(double at, double midi, double volume, double pan = 0)
    {
        var f = Hz(midi);
        double[][] modes = [[1, 1, 0.9], [1.5, 0.45, 0.5], [1.98, 0.25, 0.35], [2.44, 0.12, 0.25]];
        var phase = new double[modes.Length];
        var rings = modes.Select(m => new Decay(0.002, m[2])).ToArray();
        var lo = new Svf(0.7);
        Note(at, 3, pan, 0, 0.5, t =>
        {
            var bend = 1 + 0.04 * Math.Exp(-t / 0.05);
            double x = 0;
            for (var j = 0; j < modes.Length; j++)
            {
                x += modes[j][1] * rings[j].Next() * Math.Sin(Math.Tau * phase[j]);
                phase[j] = Wrap(phase[j] + f * modes[j][0] * bend / Rate);
            }
            return (x + 0.6 * lo.Low(NoiseAt(t), 400) * Strike(t, 0.001, 0.025)) * volume;
        });
    }

    /// <summary>A taiko: a sine falling from 100 to 55 Hz under a band of noise.</summary>
    public void Taiko(double at, double volume, double pan = 0)
    {
        var phase = 0.0;
        var band = new Svf(1.4);
        Note(at, 1.2, pan, 0, 0.55, t =>
        {
            phase = Wrap(phase + (55 + 45 * Math.Exp(-t / 0.04)) / Rate);
            return (Math.Sin(Math.Tau * phase) * Strike(t, 0.002, 0.3) + 0.5 * band.Band(NoiseAt(t), 320) / 1.4 * Strike(t, 0.001, 0.04)) * volume;
        });
    }

    /// <summary>A cymbal: struck, or swelling (reversed) up to `at + len`.</summary>
    public void Cymbal(double at, double len, double volume, bool swell = false, double pan = 0)
    {
        var (hi, bp) = (new Svf(0.7), new Svf(1.2));
        Note(at, swell ? len + 0.06 : len, pan, 0, 0.5, t =>
        {
            var n = NoiseAt(t + 0.37);
            var x = hi.High(n, 6000) * 0.7 + bp.Band(n, 9000) * 0.4;
            var e = swell ? Math.Pow(Math.Min(1, t / len), 3) * (t < len ? 1 : Math.Max(0, 1 - (t - len) / 0.05)) : Strike(t, 0.002, len / 4);
            return x * e * volume;
        });
    }

    // C "Dérive": FM and a sequencer.

    /// <summary>An FM pad: two detuned carriers, their index breathing, `pump` ducking them on the beat (every `pump` seconds, 0 for none).</summary>
    public void FmPad(double at, double len, double midi, double volume, double ratio = 2, double index = 1.2, double att = 1.6, double rel = 2.4,
        double cut = 3200, double pump = 0, double width = 1, double echo = 0.15, double room = 0.6)
    {
        var f = Hz(midi);
        foreach (var (detune, side) in new[] { (-0.06, -0.6), (0.06, 0.6) })
        {
            var fc = f * Math.Pow(2, detune / 12);
            var lfo = rng.NextDouble() * Math.Tau;
            var (phase, mod) = (rng.NextDouble(), rng.NextDouble());
            var lp = new Svf(0.6);
            Note(at, len + rel, side * width, echo, room, t =>
            {
                var e = Swell(t, len, att, rel) * volume / 2;
                if (e <= 0) return 0;
                var i = index * (0.65 + 0.35 * Math.Sin(0.35 * t + lfo));
                var x = Math.Sin(Math.Tau * phase + i * Math.Sin(Math.Tau * mod));
                phase = Wrap(phase + fc / Rate);
                mod = Wrap(mod + fc * ratio / Rate);
                var g = pump > 0 ? 1 - 0.7 * Math.Exp(-((at + t) % pump) / 0.08) : 1;
                return lp.Low(x, cut) * e * g;
            });
        }
    }

    /// <summary>A sequencer's note: a saw (or square) through a resonant lowpass snapping open on the note.</summary>
    public void Seq(double at, double len, double midi, double volume, double cut = 500, double env = 2500, double decay = 0.12, double q = 3,
        bool square = false, double pan = 0, double echo = 0.25, double room = 0.2)
    {
        var f = Hz(midi);
        var phase = 0.0;
        var flt = new Svf(q);
        Note(at, len + 0.08, pan, echo, room, t =>
        {
            var e = Swell(t, len, 0.002, 0.06) * volume;
            if (e <= 0) return 0;
            var dt = f / Rate;
            var x = square ? Square(phase, dt) : Saw(phase, f);
            phase = Wrap(phase + dt);
            return Math.Tanh(flt.Low(x, cut + env * Math.Exp(-t / decay)) * 1.2) * e;
        });
    }

    /// <summary>A sub bass: a saturated sine.</summary>
    public void Sub(double at, double len, double midi, double volume, double att = 0.01, double rel = 0.1)
    {
        var f = Hz(midi);
        var phase = 0.0;
        Note(at, len + rel, 0, 0, 0.02, t =>
        {
            var e = Swell(t, len, att, rel) * volume;
            var x = Math.Sin(Math.Tau * phase);
            phase = Wrap(phase + f / Rate);
            return Math.Tanh(x * 1.2) * e;
        });
    }

    /// <summary>A clap: three short bursts of band noise and a longer tail.</summary>
    public void Clap(double at, double volume, double pan = 0)
    {
        var band = new Svf(1.1);
        Note(at, 0.5, pan, 0, 0.35, t =>
        {
            double e = 0;
            double[] offsets = [0, 0.011, 0.022];
            for (var i = 0; i < offsets.Length; i++)
            {
                if (t >= offsets[i]) e = Math.Max(e, Math.Exp(-(t - offsets[i]) / (i == 2 ? 0.11 : 0.008)));
            }
            return band.Band(NoiseAt(t + 0.3), 1200) / 1.1 * e * volume * 1.5;
        });
    }

    /// <summary>A riser: band noise climbing from 400 Hz to 5.4 kHz and swelling up to `at + len`.</summary>
    public void Riser(double at, double len, double volume)
    {
        var band = new Svf(2);
        Note(at, len + 0.05, 0, 0.2, 0.5, t =>
        {
            var k = Math.Min(1, t / len);
            var e = k * k * volume * (t < len ? 1 : Math.Max(0, 1 - (t - len) / 0.05));
            return band.Band(NoiseAt(t + 0.7), 400 + 5000 * k * k) / 2 * e;
        });
    }

    // D "Puce": a sound chip, in ticks of a sixtieth of a second.

    /// <summary>A pulse voice: a set duty, a 4-bit envelope stepped by the tick, a vibrato that comes in late (or none).</summary>
    public void Pulse(double at, double len, double midi, double volume, double duty = 0.25, bool vibrato = true, double vibRate = 5.5, double vibDepth = 0.22,
        double vibDelay = 0.28, double decay = 0.18, double sustain = 0.65, double release = 0.06, double pan = 0, double echo = 0.35, double room = 0.12)
    {
        var f0 = Hz(midi);
        var phase = 0.0;
        var endLevel = sustain + (1 - sustain) * Math.Exp(-len / decay);
        Note(at, len + release + 0.01, pan, echo, room, t =>
        {
            var tick = Math.Floor(t * 60) / 60;
            var e = t < len ? sustain + (1 - sustain) * Math.Exp(-tick / decay) : endLevel * Math.Max(0, 1 - (t - len) / release);
            e = Math.Floor(e * 15 + 0.5) / 15 * volume;
            if (e <= 0) return 0;
            var fq = f0;
            if (vibrato && tick > vibDelay) fq *= Math.Pow(2, vibDepth / 12 * Math.Sin(Math.Tau * vibRate * (t - vibDelay)));
            var dt = fq / Rate;
            var x = PulseWave(phase, dt, duty);
            phase = Wrap(phase + dt);
            return x * e;
        });
    }

    /// <summary>The chip's triangle: four bits, held then cut short.</summary>
    public void ChipTri(double at, double len, double midi, double volume, double pan = 0)
    {
        var f = Hz(midi);
        var phase = 0.0;
        Note(at, len + 0.02, pan, 0, 0.05, t =>
        {
            var e = t < len ? volume : volume * Math.Max(0, 1 - (t - len) / 0.008);
            var x = Triangle4(phase);
            phase = Wrap(phase + f / Rate);
            return x * e;
        });
    }

    /// <summary>A chip arpeggio: a pulse stepping through `midis`, one every `step` seconds.</summary>
    public void ChipArp(double at, double len, int[] midis, double volume, double step = 1.0 / 30, double duty = 0.5, double sustain = 0.7,
        double pan = 0, double echo = 0.3, double room = 0.1)
    {
        var freqs = midis.Select(m => Hz(m)).ToArray();
        var phase = 0.0;
        Note(at, len + 0.04, pan, echo, room, t =>
        {
            var tick = Math.Floor(t * 60) / 60;
            var e = (sustain + (1 - sustain) * Math.Exp(-tick / 0.1)) * (t < len ? 1 : Math.Max(0, 1 - (t - len) / 0.02));
            e = Math.Floor(e * 15 + 0.5) / 15 * volume;
            if (e <= 0) return 0;
            var dt = freqs[(int)Math.Floor(t / step) % freqs.Length] / Rate;
            var x = PulseWave(phase, dt, duty);
            phase = Wrap(phase + dt);
            return x * e;
        });
    }

    /// <summary>The chip's noise register, clocked at `clock` Hz, its 4-bit envelope falling over `decay`.</summary>
    public void ChipNoise(double at, double volume, double clock = 8000, double decay = 0.06, double pan = 0, double echo = 0, double room = 0.08)
    {
        var (reg, phase, level) = (1, 0.0, 1.0);
        Note(at, decay * 6, pan, echo, room, t =>
        {
            phase += clock / Rate;
            while (phase >= 1)
            {
                phase -= 1;
                var bit = (reg ^ (reg >> 1)) & 1;
                reg = (reg >> 1) | (bit << 14);
                level = (reg & 1) != 0 ? 1 : -1;
            }
            var tick = Math.Floor(t * 60) / 60;
            return level * Math.Floor(Math.Exp(-tick / decay) * 15 + 0.5) / 15 * volume;
        });
    }

    /// <summary>The chip's kick: a four-bit triangle sliding from 210 to 50 Hz.</summary>
    public void ChipKick(double at, double volume)
    {
        var phase = 0.0;
        Note(at, 0.25, 0, 0, 0.05, t =>
        {
            var x = Triangle4(phase);
            phase = Wrap(phase + (50 + 160 * Math.Exp(-t / 0.03)) / Rate);
            return x * (t < 0.12 ? 1 : Math.Max(0, 1 - (t - 0.12) / 0.05)) * volume;
        });
    }

    /// <summary>A triangle in sixteen steps.</summary>
    static double Triangle4(double phase) => Math.Round(Triangle(phase) * 7.5, MidpointRounding.AwayFromZero) / 7.5;

    static double Square(double phase, double dt) => (phase < 0.5 ? 1 : -1) + Blep(phase, dt) - Blep((phase + 0.5) % 1, dt);

    static double PulseWave(double phase, double dt, double duty) =>
        (phase < duty ? 1 : -1) + Blep(phase, dt) - Blep(Wrap(phase - duty), dt) - (2 * duty - 1);
}
