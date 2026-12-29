using System.Collections.Concurrent;
using Godot;
using SandboxShip.Sim.Data;

namespace SandboxShip.Core;

public static partial class Sfx
{
    sealed record Takes(AudioStreamWav[] Dry, AudioStreamWav? Room);

    readonly record struct Shape(double Length, double Tone, double Noise);

    const int RacePanSteps = 5;
    const double PeakCeiling = 0.8;

    static readonly Sound[] Shots = [Sound.Bullet, Sound.Burst, Sound.Rail, Sound.Laser, Sound.Ray, Sound.Ion, Sound.Missile, Sound.Torpedo];
    static readonly Sound[] ArmSounds = [Sound.ArmCharge, Sound.ArmStrike];
    static readonly Sound[] Common = [.. Enum.GetValues<Sound>().Except(ArmSounds)];

    static readonly ConcurrentDictionary<Faction, Dictionary<Sound, Takes>> raceStreams = [];
    static readonly HashSet<Faction> raceAsked = [];
    static readonly BlockingCollection<Faction> raceQueue = [];
    static readonly Dictionary<Sound, double> commonLoudness = [];

    static readonly Dictionary<Sound, Shape> ShotShapes = new()
    {
        [Sound.Bullet] = new(0.10, 220, 2200), [Sound.Burst] = new(0.09, 160, 1300), [Sound.Rail] = new(0.26, 300, 3200),
        [Sound.Laser] = new(0.24, 700, 3000), [Sound.Ray] = new(0.46, 450, 2000), [Sound.Ion] = new(0.26, 900, 3500),
        [Sound.Missile] = new(0.42, 180, 1000), [Sound.Torpedo] = new(0.6, 110, 700),
    };

    public static void Need(IEnumerable<Faction> races)
    {
        if (!attached || quitting) return;
        foreach (var race in races) if (race != Faction.Errant && raceAsked.Add(race)) raceQueue.Add(race);
    }

    static Takes? TakesOf(Sound sound, Faction race)
    {
        if (raceStreams.TryGetValue(race, out var takes)) return takes.GetValueOrDefault(sound);
        Need([race]);
        return null;
    }

    static void RenderRaces()
    {
        foreach (var race in raceQueue.GetConsumingEnumerable())
        {
            var takes = new Dictionary<Sound, Takes>();
            foreach (var sound in Shots.Concat(ArmSounds))
            {
                if (quitting) return;
                if (Render(sound, race) is not { } r) continue;
                takes[sound] = new([.. Enumerable.Range(0, RacePanSteps).Select(step => Packed(Panned(r.Dry, step, RacePanSteps)))],
                    r.Left is { } left && r.Right is { } right ? Packed(Stereo(left, right)) : null);
            }
            raceStreams[race] = takes;
        }
    }

    static AudioStreamWav Packed(byte[] stereo)
    {
        var wav = new byte[MusicTrack.HeaderSize + stereo.Length];
        MusicTrack.Header(wav, stereo.Length / 4);
        BitConverter.TryWriteBytes(wav.AsSpan(24), Rate);
        BitConverter.TryWriteBytes(wav.AsSpan(28), Rate * 4);
        stereo.CopyTo(wav, MusicTrack.HeaderSize);
        return AudioStreamWav.LoadFromBuffer(wav, new Godot.Collections.Dictionary { ["compress/mode"] = 2, ["edit/loop_mode"] = 1 });
    }

    static Rendering? Render(Sound sound, Faction race)
    {
        var recipe = sound switch { Sound.ArmCharge => Charge(race), Sound.ArmStrike => Strikes(race), _ => Shot(sound, race) };
        if (recipe is null) return null;
        var r = Produce(recipe);
        var mono = r.Mono();
        var goal = sound switch
        {
            Sound.ArmCharge => 0.9 * CommonLoudness(Sound.Explosion),
            Sound.ArmStrike => 1.25 * CommonLoudness(Sound.BigExplosion),
            _ => CommonLoudness(sound),
        };
        var gain = Math.Min(goal / Math.Max(1e-6, Heard(mono)), PeakCeiling / Math.Max(1e-6, mono.Max(Math.Abs)));
        Scale(r, gain);
        return r;
    }

    static double CommonLoudness(Sound sound)
    {
        if (!commonLoudness.TryGetValue(sound, out var heard)) commonLoudness[sound] = heard = Heard(Render(sound).Mono());
        return heard;
    }

    static double Heard(float[] mono)
    {
        var rumble = new Biquad(Filter.Highpass, 38, 0.5);
        var bright = new Biquad(Filter.Highpass, 1500, 0.7);
        var weighted = new float[mono.Length];
        for (var i = 0; i < mono.Length; i++)
        {
            var x = rumble.Process(mono[i]);
            weighted[i] = (float)(x + 0.585 * bright.Process(x));
        }
        return Loudness(weighted);
    }

    static Recipe Shot(Sound sound, Faction race)
    {
        var (l, f, b) = ShotShapes[sound];
        var wet = Math.Max(f, 420);
        var thrust = sound is Sound.Missile or Sound.Torpedo;
        var r = Mulberry(977u * (uint)race + 31u * (uint)sound);
        var (parts, pitch, share, room, size) = race switch
        {
            Faction.Klaed => (new Part[]
            {
                new Burst(0, 0.03, 0.3, Filter.Bandpass, b, b * 0.4) { Q = 0.9 },
                new Tone(0, Wave.Square, f * 0.8, f * 0.22, l, 0.14, 1100),
                new Tone(0, Wave.Sine, 130, 42, l * 1.4, 0.3),
                new Burst(0, l * 1.5, 0.16, Filter.Lowpass, 1400, 160) { Color = Color.Pink },
            }, 0.78, 0.6, 0.12, 0.35),
            Faction.Nairan => (
            [
                new Burst(0, 0.012, 0.16, Filter.Highpass, 5000, 3500),
                new Tone(0, Wave.Sine, f * 3, f, l, 0.2),
                new Tone(0, Wave.Sine, f * 4.5, f * 1.5, l * 0.8, 0.1),
                new Tone(0, Wave.Triangle, f * 1.01, f * 0.5, l * 1.2, 0.08),
            ], 1.2, 0.35, 0.16, 0.4),
            Faction.Nautolan => (
            [
                new Tone(0, Wave.Sine, wet * 0.6, wet * 1.7, l * 0.5, 0.24),
                new Tone(l * 0.35, Wave.Sine, wet * 0.8, wet * 2.2, l * 0.4, 0.16),
                new Tone(l * 0.7, Wave.Sine, wet * 1.1, wet * 2.9, l * 0.35, 0.09),
                new Burst(0, l * 1.2, 0.14, Filter.Lowpass, 900, 250) { Color = Color.Pink, Attack = 0.012 },
            ], 0.72, 0.35, 0.34, 0.6),
            Faction.Orghast => (
            [
                new Strike(0, Math.Clamp(f * 0.45, 70, 190), [(1, 1, 0.05), (1.59, 0.7, 0.035), (2.92, 0.45, 0.018), (4.7, 0.3, 0.01)], 0.3),
                new Burst(0, 0.05, 0.22, Filter.Bandpass, 700, 300) { Q = 0.8 },
                new Burst(0.01, l * 1.3, 0.2, Filter.Lowpass, 500, 120) { Color = Color.Brown },
                .. Crackle(r, 0.03, 0.06 + l, 6, 0.12, 900),
            ], 0.55, 0.4, 0.2, 0.5),
            Faction.Vahri => (
            [
                .. new[] { 0, 0.032, 0.075 }.SelectMany((at, i) => new Part[]
                {
                    new Burst(at, 0.022, 0.24 - 0.06 * i, Filter.Bandpass, b * (1 - 0.15 * i), b * 0.6) { Q = 1.4 },
                    new Tone(at, Wave.Square, f * (1.2 - 0.2 * i), f * 0.6, 0.045, 0.08, 2600),
                }),
                new Strike(0.004, Math.Clamp(f * 1.7, 300, 900), [(1, 1, 0.045), (2.76, 0.6, 0.03), (5.4, 0.35, 0.016)], 0.12),
                new Tone(0, Wave.Sawtooth, f * 0.7, f * 0.35, l, 0.05, 1500),
            ], 1.06, 0.4, 0.1, 0.3),
            Faction.Aelith => (
            [
                new Strike(0, Math.Clamp(f * 2.2, 620, 2100), [(1, 1, 0.07), (2.32, 0.6, 0.05), (4.25, 0.35, 0.03), (6.63, 0.15, 0.015)], 0.2),
                new Strike(0.03, Math.Clamp(f * 3.3, 930, 3150), [(1, 0.6, 0.06), (2.32, 0.3, 0.035)], 0.13),
                new Tone(0, Wave.Sine, f * 5, f * 2.5, l, 0.05),
            ], 1.45, 0.2, 0.34, 0.6),
            Faction.Xyrr => (
            [
                .. Enumerable.Range(0, (int)Math.Clamp(l / 0.017, 5, 20)).SelectMany(i => new Part[]
                {
                    new Burst(i * 0.017, 0.009, 0.24 * Math.Pow(0.88, i), Filter.Bandpass, 2600 + 1800 * r(), 2300) { Q = 3, Attack = 0.001 },
                    new Tone(i * 0.017, Wave.Sawtooth, 170 + f * 0.35, 150 + f * 0.2, 0.014, 0.12 * Math.Pow(0.9, i), 2800) { Attack = 0.002 },
                }),
                new Tone(0, Wave.Sawtooth, 205, 178, l * 1.1, 0.05, 1900), new Tone(0, Wave.Sawtooth, 219, 187, l * 1.1, 0.05, 1900),
            ], 1.25, 0.25, 0.08, 0.3),
            Faction.Mekhane => (
            [
                .. new[] { 2, 1.5, 1.0, 0.5 }.Select((k, i) => new Tone(i * l * 0.17, Wave.Square, f * k, f * k, l * 0.2, 0.14, 4200) { Attack = 0.001, Hold = l * 0.1 }),
                new Burst(0, 0.008, 0.2, Filter.Highpass, 3000, 3000) { Attack = 0.0005 },
                new Tone(l * 0.6, Wave.Triangle, f * 0.6, f * 1.2, l * 0.5, 0.07),
            ], 0.92, 0.3, 0.06, 0.2),
            _ => throw new ArgumentOutOfRangeException(nameof(race)),
        };
        return new(parts, room, size) { Under = [.. Repitched(Make(sound), pitch)], UnderShare = thrust ? 0.7 : share };
    }

    static IEnumerable<Part> Repitched(Recipe recipe, double k) => recipe.Parts.Select(p => p switch
    {
        Tone t => t with { From = t.From * k, To = t.To * k },
        Burst b => b with { From = b.From * k, To = b.To * k },
        Recorded r => r with { Pitch = r.Pitch * k },
        _ => p,
    });

    static Recipe? Charge(Faction race)
    {
        var r = Mulberry(4001u * ((uint)race + 1));
        return race switch
        {
            Faction.Klaed => new(
            [
                new Tone(0, Wave.Sawtooth, 36, 150, 2.6, 0.16, 700) { Attack = 1.9, Hold = 0.45 },
                new Tone(0, Wave.Sawtooth, 36.6, 153, 2.6, 0.14, 700) { Attack = 1.9, Hold = 0.45 },
                new Tone(0, Wave.Sine, 160, 1300, 2.55, 0.06) { Attack = 2.1, Hold = 0.35 },
                new Burst(0, 2.6, 0.1, Filter.Bandpass, 200, 2400) { Attack = 2.2, Hold = 0.3 },
                .. new[] { 0, 0.45, 0.85, 1.2, 1.5, 1.75, 1.95, 2.12, 2.26, 2.38 }.Select(at => new Strike(at, 210 + at * 60, [(1, 1, 0.03), (2.71, 0.5, 0.02)], 0.08 + at * 0.03)),
            ], 0.2, 0.6),
            Faction.Nairan => new(
            [
                .. new[] { 196, 294, 392, 587.3 }.Select((f, i) => new Tone(i * 0.09, Wave.Sine, f, f * 1.002, 2.6 - i * 0.09, 0.13 - 0.02 * i) { Attack = 0.35, Hold = 0.7 }),
                new Tone(0, Wave.Triangle, 98, 98, 2.4, 0.14) { Attack = 0.3, Hold = 0.8 },
                new Burst(0, 0.9, 0.12, Filter.Bandpass, 300, 5000) { Attack = 0.4 },
                new Recorded("forceField_000", 1.5, 0.55) { At = 0.35, Attack = 0.2, Fade = 1, Gain = 0.5 },
                new Tone(0.35, Wave.Sine, 110, 46, 0.7, 0.35),
            ], 0.36, 0.8),
            Faction.Nautolan => new(
            [
                new Burst(0, 2.05, 0.2, Filter.Bandpass, 180, 1500) { Color = Color.Pink, Attack = 1.6, Hold = 0.25, Q = 1.2 },
                new Tone(0, Wave.Sine, 55, 120, 2.05, 0.2) { Attack = 1.4, Hold = 0.3 },
                .. Enumerable.Range(0, 16).Select(i =>
                {
                    var at = 1.95 * Math.Pow(i / 16.0, 0.6);
                    var f = 220 + 420 * r();
                    return new Tone(at, Wave.Sine, f, f * 2.4, 0.09, 0.08 + 0.05 * at);
                }),
            ], 0.36, 0.75),
            Faction.Orghast => new(
            [
                .. Enumerable.Range(0, 9).Select(i => new Strike(i * 0.155, 118 + i * 4, [(1, 1, 0.035), (1.59, 0.6, 0.025), (3.1, 0.3, 0.01)], 0.13)),
                new Burst(0, 1.5, 0.22, Filter.Lowpass, 220, 420) { Color = Color.Brown, Attack = 0.9, Hold = 0.4 },
                new Tone(0, Wave.Sawtooth, 48, 70, 1.5, 0.05, 320) { Attack = 0.8, Hold = 0.5 },
                new Strike(1.5, 68, [(1, 1, 0.12), (1.59, 0.7, 0.08), (2.92, 0.4, 0.04)], 0.4),
                new Burst(1.5, 0.12, 0.3, Filter.Bandpass, 900, 300) { Q = 0.8 },
                new Burst(1.55, 1.25, 0.2, Filter.Bandpass, 1100, 260) { Attack = 0.25, Hold = 0.4, Q = 1.6 },
            ], 0.24, 0.6),
            Faction.Vahri => new(
            [
                .. Enumerable.Range(0, 20).SelectMany(i =>
                {
                    var at = 1.42 * Math.Pow(i / 20.0, 0.7);
                    return new Part[]
                    {
                        new Strike(at, 640 + 90 * r() + at * 180, [(1, 1, 0.02), (2.76, 0.6, 0.012), (5.4, 0.3, 0.006)], 0.13),
                        new Burst(at, 0.018, 0.16, Filter.Bandpass, 2600, 1800) { Q = 1.5, Attack = 0.001 },
                    };
                }),
                new Tone(0, Wave.Sawtooth, 90, 210, 1.5, 0.07, 900) { Attack = 1, Hold = 0.3 },
                new Tone(0, Wave.Square, 91, 214, 1.5, 0.03, 1400) { Attack = 1, Hold = 0.3 },
            ], 0.14, 0.4),
            Faction.Aelith => new(
            [
                .. new[] { 523.3, 659.3, 784, 987.8, 1175, 1318.5, 1568, 1975.5 }.Select((f, i) =>
                    new Strike(i * 0.25, f, [(1, 1, 0.16), (2.32, 0.4, 0.09), (4.25, 0.2, 0.04)], 0.09 + 0.012 * i)),
                new Tone(0, Wave.Sine, 1046, 2093, 2.25, 0.07) { Attack = 1.8, Hold = 0.25 },
                new Tone(0, Wave.Sine, 1052, 2107, 2.25, 0.07) { Attack = 1.8, Hold = 0.25 },
                new Tone(0, Wave.Triangle, 131, 262, 2.25, 0.1) { Attack = 1.7, Hold = 0.3 },
            ], 0.4, 0.85),
            Faction.Xyrr => new([.. Buzz(r, 0, 1.55, 26, 110, 260, 0.05, 1.1), new Burst(0, 1.55, 0.12, Filter.Bandpass, 400, 2600) { Attack = 1.2, Hold = 0.15, Q = 1.5 }], 0.14, 0.45),
            Faction.Mekhane => new(
            [
                .. new[] { 0, 0.16, 0.32 }.SelectMany(at => new Part[]
                {
                    new Tone(at, Wave.Square, 880, 880, 0.12, 0.07, 3600) { Attack = 0.002, Hold = 0.08 },
                    new Tone(at, Wave.Square, 440, 440, 0.12, 0.07, 2400) { Attack = 0.002, Hold = 0.08 },
                }),
                .. Enumerable.Range(0, 6).SelectMany(i => new Part[]
                {
                    new Strike(0.55 + i * 0.17, 150 + i * 14, [(1, 1, 0.03), (2.76, 0.6, 0.02), (5.4, 0.3, 0.01)], 0.2),
                    new Recorded("thrusterFire_000", 0.55, 1.15 + 0.05 * i) { At = 0.56 + i * 0.17, Attack = 0.02, Fade = 0.45, Gain = 0.5 },
                    new Tone(0.56 + i * 0.17, Wave.Square, 220 + i * 40, 700 + i * 90, 0.32, 0.05, 2600),
                }),
            ], 0.18, 0.5),
            _ => null,
        };
    }

    static Recipe? Strikes(Faction race)
    {
        var r = Mulberry(7013u * ((uint)race + 1));
        return race switch
        {
            Faction.Klaed => new(
            [
                new Recorded("lowFrequency_explosion_000", 2.2, 0.8) { Fade = 1.2 },
                new Recorded("laserLarge_000", 0.7, 0.45) { Fade = 0.5, Gain = 0.8 },
            ], 0.3, 0.9)
            {
                Under =
                [
                    new Burst(0, 0.05, 0.6, Filter.Bandpass, 3400, 900) { Q = 0.8 },
                    new Tone(0, Wave.Sine, 95, 24, 1.3, 0.55),
                    new Tone(0, Wave.Sawtooth, 420, 40, 0.5, 0.22, 1800),
                    new Strike(0.01, 132, [(1, 1, 0.28), (2.71, 0.6, 0.18), (5.2, 0.35, 0.09)], 0.16),
                ],
                UnderShare = 1,
            },
            Faction.Nautolan => new(
            [
                new Burst(0, 0.07, 0.4, Filter.Bandpass, 3000, 500) { Q = 1 },
                new Tone(0, Wave.Sine, 900, 90, 0.22, 0.4),
                new Tone(0, Wave.Sine, 85, 38, 0.6, 0.4),
                new Burst(0.15, 1.5, 0.22, Filter.Bandpass, 380, 900) { Color = Color.Pink, Attack = 0.2, Hold = 0.6, Q = 2 },
                .. Enumerable.Range(0, 18).Select(i =>
                {
                    var f = 420 - 13 * i + 160 * r();
                    return new Tone(0.2 + i * 0.075, Wave.Sine, f, f * 0.45, 0.085, 0.2 - 0.007 * i);
                }),
            ], 0.34, 0.75),
            Faction.Orghast => new(
            [
                new Recorded("explosionCrunch_004", 2.2, 0.62) { Fade = 1.2 },
                new Recorded("lowFrequency_explosion_000", 1.8, 0.7) { Fade = 1, Gain = 0.7 },
            ], 0.28, 0.85)
            {
                Under =
                [
                    new Strike(0, 58, [(1, 1, 0.16), (1.59, 0.8, 0.11), (2.92, 0.5, 0.05), (4.7, 0.3, 0.02)], 0.5),
                    new Burst(0, 0.6, 0.4, Filter.Lowpass, 900, 120) { Color = Color.Brown },
                    .. Crackle(r, 0.1, 1.5, 26, 0.3, 700),
                ],
                UnderShare = 0.9,
            },
            Faction.Vahri => new(
            [
                new Recorded("impactMetal_003", 1.1, 0.5) { Fade = 0.8 },
                new Recorded("impactMetal_000", 0.5, 0.8) { Fade = 0.3, Gain = 0.7 },
            ], 0.24, 0.6)
            {
                Under =
                [
                    new Burst(0, 0.04, 0.4, Filter.Bandpass, 2800, 1400) { Q = 1 },
                    new Tone(0, Wave.Sine, 120, 40, 0.4, 0.4),
                    new Strike(0.02, 86, [(1, 1, 0.24), (2, 0.8, 0.2), (3.01, 0.6, 0.16), (4.03, 0.5, 0.12), (6.1, 0.3, 0.06)], 0.22),
                    .. Enumerable.Range(0, 16).Select(i => new Strike(0.28 + i * 0.062, 900 + 700 * r(), [(1, 1, 0.016), (2.76, 0.6, 0.01)], 0.13 * Math.Pow(0.93, i))),
                ],
                UnderShare = 1.1,
            },
            Faction.Aelith => new(
            [
                new Burst(0, 0.03, 0.3, Filter.Highpass, 5000, 3000),
                new Tone(0, Wave.Sine, 2093, 523, 0.7, 0.2),
                new Tone(0, Wave.Sawtooth, 1046, 262, 0.6, 0.08, 3200),
                new Tone(0, Wave.Sine, 130, 52, 0.7, 0.4),
                .. new[] { 1568, 1318.5, 1046.5, 784 }.SelectMany((f, i) => new Part[]
                {
                    new Strike(i * 0.13, f, [(1, 1, 0.24), (2.32, 0.6, 0.14), (4.25, 0.35, 0.07), (6.63, 0.2, 0.03)], 0.24 * Math.Pow(0.85, i)),
                    new Burst(i * 0.13, 0.03, 0.14, Filter.Highpass, 6000, 4500),
                }),
                .. Enumerable.Range(0, 14).Select(_ => new Strike(0.45 + 0.9 * r(), 2200 + 2600 * r(), [(1, 1, 0.03), (2.32, 0.4, 0.015)], 0.05)),
            ], 0.42, 0.88),
            Faction.Xyrr => new(
            [
                .. Buzz(r, 0, 3.4, 90, 190, 470, 0.055, 0.25),
                new Burst(0, 0.25, 0.25, Filter.Bandpass, 900, 3200) { Q = 1, Attack = 0.05 },
                .. Enumerable.Range(0, 34).Select(_ => new Burst(0.2 + 2.6 * r(), 0.012, 0.16, Filter.Bandpass, 3000 + 2200 * r(), 2600) { Q = 3, Attack = 0.001 }),
            ], 0.14, 0.45),
            _ => null,
        };
    }

    static IEnumerable<Part> Buzz(Func<double> r, double from, double length, int count, double low, double high, double volume, double swell)
    {
        for (var i = 0; i < count; i++)
        {
            var span = 0.18 + 0.32 * r();
            var at = from + (length - span) * i / count;
            var rise = Math.Min(1, 0.25 + (at - from) / swell);
            var fall = Math.Min(1, 0.15 + (from + length - at) / (length * 0.45));
            var f = low + (high - low) * r();
            yield return new Tone(at, Wave.Sawtooth, f, f * (0.8 + 0.45 * r()), span, volume * rise * fall * (0.6 + 0.8 * r()), 2600) { Attack = span * 0.35, Hold = span * 0.2 };
        }
    }

    static void DumpRaces(string dir)
    {
        long bytes = 0;
        foreach (var race in Factions.All)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var folder = System.IO.Path.Combine(dir, race.ToString());
            System.IO.Directory.CreateDirectory(folder);
            long own = 0;
            foreach (var sound in Shots.Concat(ArmSounds))
            {
                if (Render(sound, race) is not { } r) continue;
                for (var step = 0; step < RacePanSteps; step++) own += Packed(Panned(r.Dry, step, RacePanSteps)).Data.Length;
                if (r.Left is { } left && r.Right is { } right) own += Packed(Stereo(left, right)).Data.Length;
                WriteWav(System.IO.Path.Combine(folder, $"{sound}.wav"), r.Mono());
            }
            bytes += own;
            GD.Print($"Sons {race} : {own / 1048576.0:F1} Mio, {watch.ElapsedMilliseconds} ms");
        }
        GD.Print($"Sons des races : {bytes / 1048576.0:F1} Mio");
    }
}
