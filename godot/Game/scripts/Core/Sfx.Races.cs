using System.Collections.Concurrent;
using Godot;
using SandboxShip.Sim.Data;

namespace SandboxShip.Core;

public static partial class Sfx
{
    sealed record Takes(AudioStreamWav[] Dry, AudioStreamWav? Room);

    const int RacePanSteps = 5;
    const double PeakCeiling = 0.8;

    static readonly Sound[] Shots = [Sound.Bullet, Sound.Burst, Sound.Rail, Sound.Laser, Sound.Ray, Sound.Ion, Sound.Missile, Sound.Torpedo];
    static readonly Sound[] ArmSounds = [Sound.ArmCharge, Sound.ArmStrike];
    static readonly Sound[] Common = [.. Enum.GetValues<Sound>().Except(ArmSounds).Except(BlowLoudness.Keys)];

    static readonly ConcurrentDictionary<Faction, Dictionary<Sound, Takes[]>> raceStreams = [];
    static readonly HashSet<Faction> raceAsked = [];
    static readonly BlockingCollection<Faction> raceQueue = [];
    static readonly Dictionary<Sound, double> commonLoudness = [];

    public static void Need(IEnumerable<Faction> races)
    {
        if (!attached || quitting) return;
        foreach (var race in races)
        {
            if (race == Faction.Errant || !raceAsked.Add(race)) continue;
            foreach (var file in RaceFiles(race)) Recording(file);
            raceQueue.Add(race);
        }
    }

    static Takes? TakesOf(Sound sound, Faction race)
    {
        if (raceStreams.TryGetValue(race, out var sounds)) return sounds.TryGetValue(sound, out var takes) ? takes[Random.Shared.Next(takes.Length)] : null;
        Need([race]);
        return null;
    }

    static void RenderRaces()
    {
        foreach (var race in raceQueue.GetConsumingEnumerable())
        {
            var sounds = new Dictionary<Sound, Takes[]>();
            foreach (var sound in Shots.Concat(ArmSounds))
            {
                var takes = new List<Takes>();
                for (var take = 0; take < TakesFor(sound); take++)
                {
                    if (quitting) return;
                    if (Render(sound, race, take) is not { } r) continue;
                    takes.Add(Pack(r));
                }
                if (takes.Count > 0) sounds[sound] = [.. takes];
            }
            raceStreams[race] = sounds;
        }
    }

    static Takes Pack(Rendering r) => new([.. Enumerable.Range(0, RacePanSteps).Select(step => Packed(Panned(r.Dry, step, RacePanSteps)))],
        r.Left is { } left && r.Right is { } right ? Packed(Stereo(left, right)) : null);

    static int TakesFor(Sound sound) => sound is Sound.ArmCharge or Sound.ArmStrike ? 1 : 3;

    static IEnumerable<string> RaceFiles(Faction race) =>
        Shots.Concat(ArmSounds).SelectMany(sound => Enumerable.Range(0, TakesFor(sound)).Select(take => RecipeOf(sound, race, take)))
            .OfType<Recipe>().SelectMany(r => r.Parts).OfType<Recorded>().Select(r => r.File).Distinct();

    static Recipe? RecipeOf(Sound sound, Faction race, int take) =>
        sound switch { Sound.ArmCharge => Charge(race), Sound.ArmStrike => Strikes(race), _ => Shot(sound, race, take) };

    const int WavHeader = 44;

    static AudioStreamWav Packed(byte[] stereo)
    {
        var wav = new byte[WavHeader + stereo.Length];
        "RIFF"u8.CopyTo(wav);
        BitConverter.TryWriteBytes(wav.AsSpan(4), 36 + stereo.Length);
        "WAVEfmt "u8.CopyTo(wav.AsSpan(8));
        BitConverter.TryWriteBytes(wav.AsSpan(16), 16);
        BitConverter.TryWriteBytes(wav.AsSpan(20), (short)1);
        BitConverter.TryWriteBytes(wav.AsSpan(22), (short)2);
        BitConverter.TryWriteBytes(wav.AsSpan(24), Rate);
        BitConverter.TryWriteBytes(wav.AsSpan(28), Rate * 4);
        BitConverter.TryWriteBytes(wav.AsSpan(32), (short)4);
        BitConverter.TryWriteBytes(wav.AsSpan(34), (short)16);
        "data"u8.CopyTo(wav.AsSpan(36));
        BitConverter.TryWriteBytes(wav.AsSpan(40), stereo.Length);
        stereo.CopyTo(wav, WavHeader);
        return AudioStreamWav.LoadFromBuffer(wav, new Godot.Collections.Dictionary { ["compress/mode"] = 2, ["edit/loop_mode"] = 1 });
    }

    static Rendering? Render(Sound sound, Faction race, int take = 0)
    {
        var recipe = RecipeOf(sound, race, take);
        if (recipe is null) return null;
        var goal = sound switch
        {
            Sound.ArmCharge => 0.9 * CommonLoudness(Sound.Explosion),
            Sound.ArmStrike => 1.25 * CommonLoudness(Sound.BigExplosion),
            _ => CommonLoudness(sound),
        };
        return Leveled(Natural(recipe), goal);
    }

    static Rendering Leveled(Rendering r, double goal)
    {
        var mono = r.Mono();
        Scale(r, Math.Min(goal / Math.Max(1e-6, Heard(mono)), PeakCeiling / Math.Max(1e-6, mono.Max(Math.Abs))));
        return r;
    }

    static double CommonLoudness(Sound sound)
    {
        if (BlowLoudness.TryGetValue(sound, out var blow)) return blow;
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

    static Recorded Clip(string file, double pitch = 1, double gain = 1, double at = 0, double length = 5, double from = 0, double? attack = null, double? fade = null, double? to = null)
    {
        var whole = Recording(file).Length / (double)Rate;
        var span = Math.Min(length, (whole - from) / Math.Max(pitch, to ?? pitch));
        return new(file, span, pitch) { At = at, From = from, Gain = gain, Attack = attack, Fade = fade ?? Math.Min(0.25, span * 0.5), PitchTo = to };
    }

    static Recipe Shot(Sound sound, Faction race, int take)
    {
        string Pick(params string[] files) => files[take % files.Length];
        string Gun(string kind) => $"{kind}_{take + 1}";
        var k = take switch { 0 => 1.0, 1 => 0.96, _ => 1.04 };
        Recipe recipe = race switch
        {
            Faction.Klaed => sound switch
            {
                Sound.Bullet => new([Clip(Gun("gun_crack"), k, length: 0.3), Clip("ground_slam_5", k, 0.35, length: 0.2)], 0.16, 0.3) { Drive = 2.2 },
                Sound.Burst => new([Clip(Gun("gun_heavy"), 0.9 * k, length: 0.32), Clip("ground_slam_2", k, 0.4, length: 0.2)], 0.16, 0.3) { Drive = 2.4 },
                Sound.Rail => new([Clip(Gun("gun_deep"), 0.8 * k), Clip("clang_4", 0.7 * k, 0.35), Clip("firework_1", 0.9 * k, 0.5, length: 0.6)], 0.3, 0.6) { Drive = 2.6 },
                Sound.Laser => new([Clip("spring_4", 0.95 * k, 0.8, length: 0.32, to: 0.6), Clip(Gun("gun_dry"), 0.8 * k, 0.8, length: 0.3)], 0.2, 0.4) { Drive = 2 },
                Sound.Ray => new([Clip("spring_4", 0.65 * k, 0.8, length: 0.6, to: 0.4), Clip(Gun("gun_deep"), 0.7 * k, 0.9, length: 0.7), Clip("electric_1", 0.8, 0.3, length: 0.4)], 0.3, 0.55) { Drive = 2.2 },
                Sound.Ion => new([Clip("electric_1", 0.9 * k, 0.8, from: 0.7 * take, length: 0.24), Clip("spring_3", 0.8 * k, 0.8, to: 0.5), Clip(Gun("gun_dry"), k, 0.4, length: 0.15)], 0.2, 0.4) { Drive = 1.8 },
                Sound.Missile => new([Clip("firework_4", 0.85 * k, length: 0.6, fade: 0.4), Clip(Gun("gun_heavy"), 0.75, 0.4, length: 0.25), Clip("airplane_1", 1.2 * k, 0.4, from: 0.3 * take, length: 0.5, attack: 0.03, fade: 0.35)], 0.2, 0.4) { Drive = 1.8 },
                _ => new([Clip("airplane_1", 0.85 * k, 0.8, from: 0.3 * take, length: 0.85, attack: 0.05, fade: 0.6), Clip("ground_slam_4", 0.75 * k), Clip("firework_4", 0.7, 0.5, length: 0.7, fade: 0.5)], 0.26, 0.55) { Drive = 2 },
            },
            Faction.Nairan => sound switch
            {
                Sound.Bullet => new([Clip(Pick("spring_3", "spring_2", "spring_3"), 1.4 * k, length: 0.14, to: 1.05), Clip(Pick("lever_1", "lever_2", "reload_3"), 1.2 * k, 0.5, length: 0.08)], 0.2, 0.35),
                Sound.Burst => new([Clip("spring_3", 1.15 * k, length: 0.17, to: 0.85), Clip("hiss_2", 1.2 * k, 0.4, length: 0.12)], 0.2, 0.35),
                Sound.Rail => new([Clip("spring_4", 1.25 * k, length: 0.5, to: 0.7), Clip(Gun("gun_crack"), 1.25 * k, 0.5, length: 0.3), Clip("hiss_2", 1, 0.35, length: 0.4)], 0.3, 0.55),
                Sound.Laser => new([Clip("spring_4", 1.35 * k, length: 0.3, to: 0.9), Clip("hiss_2", 1.3 * k, 0.25, length: 0.2)], 0.24, 0.45),
                Sound.Ray => new([Clip("spring_2", 0.85 * k, 0.8, length: 0.45, to: 0.7), Clip("spring_4", 1.05 * k, 0.9, length: 0.55, to: 0.65), Clip("whoosh_4", 1.1 * k, 0.5, length: 0.5)], 0.32, 0.55),
                Sound.Ion => new([Clip("electric_1", 1.25 * k, 0.8, from: 0.6 * take, length: 0.25), Clip("spring_2", 1.25 * k, 0.8, length: 0.26, to: 1)], 0.24, 0.45),
                Sound.Missile => new([Clip("whoosh_4", 1.05 * k, length: 0.5, fade: 0.35), Clip("hiss_2", 0.9 * k, 0.5, length: 0.45), Clip("lever_2", 0.9, 0.5)], 0.22, 0.4),
                _ => new([Clip("whoosh_4", 0.75 * k, length: 0.8, fade: 0.5), Clip("airplane_1", 1.25 * k, 0.6, from: 0.3 * take, length: 0.7, attack: 0.05, fade: 0.5), Clip("spring_2", 0.7 * k, 0.4)], 0.28, 0.55),
            },
            Faction.Nautolan => sound switch
            {
                Sound.Bullet => new([Clip(Pick("splash_4", "bubbles_3", "splash_1"), 1.25 * k, length: 0.2), Clip(Pick("squish_4", "squish_3", "squish_4"), 1.2 * k, 0.5, length: 0.14)], 0.24, 0.45),
                Sound.Burst => new([Clip(Pick("splash_1", "splash_4", "splash_5"), k, length: 0.24), Clip("ground_slam_2", 0.9 * k, 0.45, length: 0.16)], 0.24, 0.45),
                Sound.Rail => new([Clip("splash_2", 0.85 * k), Clip("ground_slam_4", 0.8 * k, 0.9), Clip("whip_1", 0.9 * k, 0.5), Clip("bubbles_2", 1, 0.35, at: 0.1)], 0.36, 0.65),
                Sound.Laser => new([Clip("whip_1", 1.1 * k, 0.6, length: 0.25), Clip("spring_2", 0.75 * k, 0.5, length: 0.3, to: 0.6), Clip(Pick("splash_4", "splash_1", "splash_5"), k, 0.9, length: 0.3)], 0.32, 0.55),
                Sound.Ray => new([Clip("splash_5", 0.75 * k, 0.9), Clip("spring_2", 0.55 * k, 0.6, to: 0.42), Clip("water_flow_1", 1 * k, 0.6, from: 0.3 * take, length: 0.55), Clip("ground_slam_4", 0.8, 0.6)], 0.38, 0.65),
                Sound.Ion => new([Clip(Pick("squish_3", "squish_4", "squish_3"), k, 0.9), Clip("electric_1", 0.75 * k, 0.5, from: 0.6 * take, length: 0.22), Clip("bubbles_3", 1.2 * k, 0.5)], 0.32, 0.55),
                Sound.Missile => new([Clip(Pick("splash_5", "splash_2", "splash_1"), 0.9 * k), Clip("water_flow_1", 1.2 * k, 0.7, from: 0.3 * take, length: 0.5, attack: 0.03, fade: 0.35), Clip("bubbles_5", k, 0.35)], 0.3, 0.5),
                _ => new([Clip("splash_2", 0.7 * k), Clip("airplane_1", 0.7 * k, 0.6, from: 0.3 * take, length: 0.8, attack: 0.06, fade: 0.55), Clip("bubbles_2", 0.8 * k, 0.5, at: 0.14)], 0.36, 0.65),
            },
            Faction.Orghast => sound switch
            {
                Sound.Bullet => new([Clip(Pick("impactMining_000", "impactMining_001", "impactMining_003"), 1.2 * k, length: 0.25), Clip("dig_1", 1.15 * k, 0.6, length: 0.14)], 0.2, 0.4) { Drive = 1.8 },
                Sound.Burst => new([Clip(Pick("impactMining_001", "impactMining_003", "impactMining_000"), k, length: 0.3), Clip("ice_4", 1.2 * k, 0.5, length: 0.18), Clip("ground_slam_2", k, 0.4, length: 0.16)], 0.2, 0.4) { Drive = 1.8 },
                Sound.Rail => new([Clip("impactMining_000", 0.75 * k), Clip("ice_3", 0.9 * k), Clip(Gun("gun_deep"), 0.65 * k, 0.6, length: 0.6)], 0.32, 0.65) { Drive = 2.2 },
                Sound.Laser => new([Clip(Pick("ice_4", "ice_3", "ice_4"), 1.1 * k, length: 0.36), Clip("spring_4", 0.6 * k, 0.4, length: 0.35, to: 0.42), Clip(Pick("impactMining_003", "impactMining_000", "impactMining_001"), k, 0.8, length: 0.3)], 0.24, 0.5) { Drive = 1.6 },
                Sound.Ray => new([Clip("ice_2", 0.8 * k, 0.9, from: 0.3, length: 0.7), Clip("impactMining_001", 0.7 * k), Clip("thunder_1", 1.2 * k, 0.6, from: 0.1, length: 0.7, attack: 0.02)], 0.34, 0.65) { Drive = 1.8 },
                Sound.Ion => new([Clip("ice_4", 1.35 * k, length: 0.28), Clip("electric_1", 0.7 * k, 0.5, from: 0.6 * take, length: 0.28), Clip("dig_1", k, 0.5)], 0.24, 0.5),
                Sound.Missile => new([Clip(Pick("impactMining_000", "impactMining_001", "impactMining_003"), 0.85 * k), Clip("whoosh_1", 1.1 * k, 0.7, from: 0.2, length: 0.55, attack: 0.03, fade: 0.4), Clip("dig_1", 0.8 * k, 0.4)], 0.22, 0.45) { Drive = 1.6 },
                _ => new([Clip("impactMining_003", 0.65 * k), Clip("whoosh_1", 0.75 * k, 0.8, from: 0.2, length: 0.9, attack: 0.06, fade: 0.6), Clip("airplane_1", 0.7, 0.5, from: 0.3 * take, length: 0.8, attack: 0.05, fade: 0.6)], 0.3, 0.6) { Drive = 1.8 },
            },
            Faction.Vahri => sound switch
            {
                Sound.Bullet => new([Clip(Gun("gun_dry"), 1.15 * k, length: 0.2), Clip(Pick("impactTin_medium_001", "clang_4", "impactTin_medium_003"), k, 0.45, length: 0.16)], 0.12, 0.25) { Drive = 2.6 },
                Sound.Burst => new([Clip(Gun("gun_crack"), 1.05 * k, length: 0.22), Clip(Pick("impactTin_medium_003", "impactTin_medium_001", "clang_4"), 0.9 * k, 0.5), Clip("casing_2", k, 0.1, at: 0.07, length: 0.3)], 0.12, 0.25) { Drive = 2.6 },
                Sound.Rail => new([Clip(Gun("gun_heavy"), 0.75 * k), Clip("clang_4", 0.8 * k, 0.6), Clip("reload_4", 0.95, 0.35, at: 0.2)], 0.22, 0.45) { Drive = 3 },
                Sound.Laser => new([Clip("spring_3", 1.1 * k, length: 0.26, to: 0.7), Clip(Gun("gun_dry"), 1.2 * k, 0.6, length: 0.18), Clip("impactTin_medium_001", 0.8 * k, 0.4)], 0.16, 0.35) { Drive = 2.2 },
                Sound.Ray => new([Clip("spring_3", 0.65 * k, 0.8, to: 0.45), Clip(Gun("gun_heavy"), 0.8 * k, 0.8, length: 0.5), Clip("chain_2", 0.85 * k, 0.35), Clip("electric_1", k, 0.35, from: 0.5 * take, length: 0.4)], 0.24, 0.45) { Drive = 2.4 },
                Sound.Ion => new([Clip("electric_1", 1.05 * k, 0.9, from: 0.6 * take, length: 0.26), Clip(Pick("clang_4", "impactTin_medium_003", "impactTin_medium_001"), 1.1 * k, 0.5), Clip("matchstick_1", 1.1 * k, 0.4, length: 0.25)], 0.16, 0.35) { Drive = 1.8 },
                Sound.Missile => new([Clip("matchstick_1", 0.8 * k, 0.8, length: 0.55, fade: 0.35), Clip("firework_4", 1.15 * k, 0.8, length: 0.5, fade: 0.35), Clip("reload_3", 0.85 * k, 0.5)], 0.16, 0.35) { Drive = 1.8 },
                _ => new([Clip("clang_4", 0.7 * k, 0.6), Clip("airplane_1", k, 0.9, from: 0.3 * take, length: 0.75, attack: 0.04, fade: 0.5), Clip("chain_2", 0.8 * k, 0.35), Clip("matchstick_1", 0.65, 0.4, length: 0.6)], 0.22, 0.45) { Drive = 2 },
            },
            Faction.Aelith => sound switch
            {
                Sound.Bullet => new([Clip(Pick("impactGlass_light_000", "impactGlass_light_001", "impactGlass_light_003"), 1.1 * k), Clip(Pick("porcelain_1", "lever_1", "porcelain_1"), 1.2 * k, 0.4, length: 0.1)], 0.3, 0.5),
                Sound.Burst => new([Clip(Pick("impactGlass_light_001", "impactGlass_light_003", "impactGlass_light_000"), 0.85 * k), Clip("porcelain_1", k, 0.6)], 0.3, 0.5),
                Sound.Rail => new([Clip("porcelain_4", 0.95 * k), Clip("impactGlass_medium_004", 0.85 * k, 0.8), Clip(Gun("gun_crack"), 1.2 * k, 0.4, length: 0.25)], 0.4, 0.65),
                Sound.Laser => new([Clip(Pick("impactGlass_medium_004", "impactGlass_light_000", "impactGlass_light_003"), 1.1 * k, 0.9, length: 0.4), Clip("spring_2", 1.4 * k, 0.6, length: 0.25, to: 1.1)], 0.36, 0.6),
                Sound.Ray => new([Clip("impactGlass_medium_004", 0.75 * k), Clip("spring_2", 0.95 * k, 0.7, to: 0.7), Clip("porcelain_4", 0.8 * k, 0.6), Clip("bell_3", 0.8 * k, 0.2, length: 0.7)], 0.42, 0.65),
                Sound.Ion => new([Clip(Pick("porcelain_1", "impactGlass_light_001", "impactGlass_light_000"), 0.9 * k), Clip("electric_1", 1.35 * k, 0.45, from: 0.6 * take, length: 0.22), Clip("impactGlass_medium_004", 1.35 * k, 0.4)], 0.36, 0.6),
                Sound.Missile => new([Clip(Pick("porcelain_4", "impactGlass_medium_004", "porcelain_4"), k, 0.8), Clip("whoosh_4", 1.2 * k, 0.9, length: 0.45, fade: 0.3)], 0.32, 0.5),
                _ => new([Clip("impactGlass_medium_004", 0.65 * k), Clip("whoosh_4", 0.85 * k, 0.9, length: 0.75, fade: 0.5), Clip("porcelain_4", 0.7 * k, 0.5)], 0.38, 0.6),
            },
            Faction.Xyrr => sound switch
            {
                Sound.Bullet => new([Clip(Pick("twig_snap_1", "wing_flap_2", "twig_snap_1"), 1.15 * k, length: 0.14), Clip(Pick("squish_4", "squish_3", "squish_4"), 1.3 * k, 0.8, length: 0.13)], 0.12, 0.3),
                Sound.Burst => new([Clip(Pick("squish_3", "squish_4", "squish_3"), k, length: 0.18), Clip(Pick("crickets_3", "twig_snap_1", "wing_flap_2"), 0.9 * k, 0.6, length: 0.15)], 0.12, 0.3),
                Sound.Rail => new([Clip("whip_1", k), Clip("squish_3", 0.75 * k, 0.8), Clip("ground_slam_2", 0.8 * k, 0.5), Clip("bee_2", 1.25 * k, 0.4, from: 0.3, length: 0.4)], 0.22, 0.45),
                Sound.Laser => new([Clip("bee_2", 1.35 * k, from: 0.1 + 0.25 * take, length: 0.3, attack: 0.008, to: 1), Clip("whip_1", 1.3 * k, 0.4, length: 0.16), Clip("squish_4", 1.1 * k, 0.4)], 0.16, 0.35),
                Sound.Ray => new([Clip("bee_1", 1.3 * k, from: 0.1 + 0.2 * take, length: 0.6, attack: 0.01, to: 0.95), Clip("hiss_2", 0.9 * k, 0.4, length: 0.5), Clip("squish_3", 0.7 * k, 0.6)], 0.2, 0.45),
                Sound.Ion => new([Clip("hiss_2", 1.15 * k, 0.8, length: 0.28), Clip("squish_4", 0.9 * k, 0.8), Clip("electric_1", 0.9 * k, 0.35, from: 0.6 * take, length: 0.2)], 0.16, 0.35),
                Sound.Missile => new([Clip("wing_flap_2", 1.05 * k, 0.8), Clip("bee_1", 1.4 * k, 0.9, from: 0.1 + 0.2 * take, length: 0.5, attack: 0.03, fade: 0.35), Clip("hiss_2", k, 0.3, length: 0.35)], 0.16, 0.35),
                _ => new([Clip("squish_3", 0.65 * k), Clip("bee_1", 0.85 * k, 0.9, from: 0.1 * take, length: 0.8, attack: 0.05, fade: 0.5), Clip("whoosh_1", k, 0.4, from: 0.2, length: 0.7, attack: 0.05, fade: 0.5)], 0.24, 0.45),
            },
            Faction.Mekhane => sound switch
            {
                Sound.Bullet => new([Clip(Pick("turret_2", "hammer_4", "turret_2"), 1.15 * k, length: 0.14), Clip(Pick("lever_2", "lever_1", "reload_3"), k, 0.7, length: 0.12)], 0.1, 0.25) { Drive = 1.8 },
                Sound.Burst => new([Clip("turret_2", 0.9 * k), Clip(Pick("hammer_5", "hammer_4", "hammer_5"), 0.95 * k, 0.7, length: 0.18)], 0.1, 0.25) { Drive = 1.8 },
                Sound.Rail => new([Clip("hammer_4", 0.75 * k, 0.8), Clip(Gun("gun_heavy"), k, 0.8, at: 0.05, length: 0.4), Clip("clang_4", 0.9 * k, 0.4, at: 0.05), Clip("drill_2", 1.1, 0.7, at: 0.08, length: 0.5)], 0.2, 0.4) { Drive = 2 },
                Sound.Laser => new([Clip("electric_1", 1.1 * k, 0.8, from: 0.6 * take, length: 0.26), Clip("turret_2", 0.85 * k, 0.8), Clip("lever_2", 0.9 * k, 0.6)], 0.14, 0.3),
                Sound.Ray => new([Clip("electric_1", 0.75 * k, from: 0.5 * take, length: 0.6), Clip("drill_2", 0.85 * k, 0.6, length: 0.6), Clip("hammer_4", 0.75 * k, 0.8), Clip("spring_3", 0.6, 0.5, to: 0.45)], 0.22, 0.4),
                Sound.Ion => new([Clip("electric_1", 1.3 * k, from: 0.2 + 0.6 * take, length: 0.24), Clip("reload_3", 0.9 * k, 0.6), Clip("turret_2", 1.2 * k, 0.4)], 0.14, 0.3),
                Sound.Missile => new([Clip("unlock_4", 0.95 * k, 0.8), Clip("firework_4", k, 0.9, at: 0.03, length: 0.5, fade: 0.35), Clip("hiss_2", 0.9 * k, 0.4, at: 0.03, length: 0.4)], 0.16, 0.35),
                _ => new([Clip("reload_4", 0.8 * k, 0.8), Clip("airplane_1", 0.95 * k, 0.9, at: 0.05, from: 0.3 * take, length: 0.75, attack: 0.04, fade: 0.5), Clip("generator_1", 0.9 * k, 0.3, length: 0.6, attack: 0.03)], 0.24, 0.45),
            },
            _ => throw new ArgumentOutOfRangeException(nameof(race)),
        };
        return recipe with { Parts = Loosened(recipe.Parts, 4099u * (uint)race + 131u * (uint)sound + (uint)take) };
    }

    static Part[] Loosened(Part[] parts, uint seed)
    {
        var r = Mulberry(seed);
        return [.. parts.Select((p, i) => i == 0 ? p : p with { At = p.At + 0.011 * r(), Gain = p.Gain * (0.82 + 0.36 * r()) })];
    }

    static Recipe? Charge(Faction race) => race switch
    {
        Faction.Klaed => new(
        [
            Clip("car_start_1", 0.7, length: 2.5, attack: 0.5, fade: 0.1, to: 1.2), Clip("electric_1", 0.8, 0.55, length: 2.5, attack: 1.8, fade: 0.08),
            Clip("clang_4", 0.6, 0.6), Clip("reload_4", 0.75, 0.6, at: 0.5), Clip("clang_4", 0.68, 0.6, at: 1.13), Clip("reload_4", 0.8, 0.7, at: 1.71),
        ], 0.26, 0.55) { Drive = 1.8 },
        Faction.Nairan => new(
        [
            Clip("whoosh_4", 0.5, length: 1.7, attack: 0.05, fade: 1), Clip("ground_slam_4", 0.65, 0.8, at: 0.1), Clip("hiss_2", 0.6, 0.5, at: 0.08, fade: 0.9),
            Clip("electric_1", 1.1, 0.3, length: 1.4, attack: 0.1, fade: 1), Clip("clang_3", 1.3, 0.25, at: 0.1, fade: 0.9), Clip("spring_2", 0.55, 0.5),
        ], 0.42, 0.8),
        Faction.Nautolan => new(
        [
            Clip("water_flow_1", 0.85, length: 1.98, attack: 1.2, fade: 0.1), Clip("bubbles_1", 0.8, 0.7, length: 1.98, attack: 0.5, fade: 0.1, to: 1.15), Clip("splash_1", 0.7, 0.5), Clip("squish_3", 0.7, 0.4, at: 0.93),
        ], 0.36, 0.65),
        Faction.Orghast => new(
        [
            Clip("gate_2", 0.85, length: 1.45, attack: 0.08, fade: 0.08), Clip("chain_1", 0.75, 0.4, length: 1.45, fade: 0.1),
            .. new[] { 0, 0.31, 0.58, 0.9, 1.17 }.Select((at, i) => Clip(i % 2 == 0 ? "impactMining_001" : "impactMining_003", 1.1 + 0.03 * i, 0.4 + 0.07 * i, at: at, length: 0.28)),
            Clip("impactMining_000", 0.65, 1, at: 1.5), Clip("ground_slam_4", 0.7, 0.9, at: 1.51), Clip("whoosh_1", 0.9, 0.8, at: 1.52, length: 1.3, attack: 0.12, fade: 0.5),
        ], 0.28, 0.6) { Drive = 1.6 },
        Faction.Vahri => new(
        [
            Clip("wrench_1", 0.95, 0.9, length: 1.45, attack: 0.02, fade: 0.08), Clip("chain_1", 0.85, 0.8, length: 1.45, fade: 0.08),
            Clip("car_start_1", 0.9, 0.6, length: 1.45, attack: 0.5, fade: 0.08, to: 1.3), Clip("clang_4", 0.75, 0.7),
        ], 0.18, 0.4) { Drive = 1.8 },
        Faction.Aelith => new(
        [
            .. new[] { (0.0, 0.7), (0.42, 0.79), (0.8, 0.94), (1.12, 1.05), (1.4, 1.18), (1.65, 1.32), (1.87, 1.4), (2.04, 1.5) }
                .SelectMany((n, i) => new[] { Clip("impactGlass_medium_004", n.Item2, 0.5 + 0.06 * i, at: n.Item1), Clip("porcelain_1", n.Item2, 0.25, at: n.Item1 + 0.01) }),
            Clip("tire_skid_2", 0.6, 0.12, length: 1.4, at: 0.8, attack: 1.1, fade: 0.08, to: 0.8), Clip("whoosh_4", 0.45, 0.4, at: 0.6, length: 1.55, attack: 1.2, fade: 0.1),
        ], 0.45, 0.8),
        Faction.Xyrr => new(
        [
            Clip("bee_1", 0.85, length: 1.48, attack: 0.7, fade: 0.08, to: 1), Clip("bee_2", 0.95, 0.7, length: 1.25, at: 0.2, attack: 0.8, fade: 0.08),
            Clip("squish_3", 0.65, 0.7), Clip("wing_flap_2", 0.85, 0.6, at: 0.62), Clip("wing_flap_2", 0.95, 0.7, at: 1.03), Clip("twig_snap_1", 0.8, 0.4, at: 0.31),
        ], 0.18, 0.45),
        Faction.Mekhane => new(
        [
            Clip("unlock_4", 0.8, 0.9), Clip("drill_2", 0.8, 0.7, at: 0.06, length: 0.55), Clip("hiss_2", 0.8, 0.4, at: 0.3, length: 0.4), Clip("reload_4", 0.8, 0.8, at: 0.42),
            .. new[] { 0.6, 0.79, 0.94, 1.12, 1.27, 1.46 }.SelectMany((at, i) => new[]
            {
                Clip(i % 2 == 0 ? "hammer_4" : "clang_4", 0.8 + 0.04 * i, 0.5, at: at), Clip("firework_4", 0.95 + 0.05 * i, 0.7, at: at + 0.02, length: 0.6, fade: 0.45),
                Clip("airplane_1", 1.1 + 0.06 * i, 0.4, at: at + 0.02, from: 0.2 * i, length: 0.6, attack: 0.03, fade: 0.45),
            }),
        ], 0.24, 0.5) { Drive = 1.6 },
        _ => null,
    };

    static Recipe? Strikes(Faction race) => race switch
    {
        Faction.Klaed => new(
        [
            Clip("gun_deep_1", 0.6), Clip("gun_heavy_2", 0.5, 0.8), Clip("firework_1", 0.55, 0.9, at: 0.02, fade: 0.9), Clip("thunder_1", 0.85, 0.8, at: 0.03, from: 0.1, attack: 0.02, fade: 1.6),
            Clip("car_crash_1", 0.7, 0.5, at: 0.05, fade: 1), Clip("spring_4", 0.45, 0.3, to: 0.3),
        ], 0.4, 0.9) { Drive = 2.8 },
        Faction.Nautolan => new(
        [
            Clip("whip_1", 0.85, 0.8), Clip("splash_2", 0.7), Clip("ground_slam_4", 0.6, 0.9), Clip("gun_deep_2", 0.6, 0.4, length: 0.5),
            Clip("bubbles_1", 0.95, 0.7, at: 0.3, length: 1.5, attack: 0.1, fade: 0.6, to: 0.7), Clip("water_flow_1", 1.1, 0.5, at: 0.2, length: 1.5, attack: 0.2, fade: 0.9),
        ], 0.38, 0.75) { Drive = 1.6 },
        Faction.Orghast => new(
        [
            Clip("impactMining_000", 0.55), Clip("ground_slam_4", 0.55), Clip("thunder_1", 0.8, 0.9, at: 0.02, from: 0.1, attack: 0.02, fade: 1.8), Clip("ice_2", 0.7, 0.8, at: 0.06, from: 0.2, fade: 1),
            Clip("firework_1", 0.5, 0.7, fade: 0.9), Clip("impactMining_001", 0.8, 0.4, at: 0.43), Clip("dig_1", 0.7, 0.4, at: 0.72), Clip("impactMining_003", 0.95, 0.25, at: 0.98), Clip("dig_1", 0.8, 0.25, at: 1.21),
        ], 0.36, 0.85) { Drive = 2.4 },
        Faction.Vahri => new(
        [
            Clip("gun_heavy_1", 0.7, 0.8), Clip("clang_4", 0.65, at: 0.01), Clip("car_crash_1", 0.85, 0.7, at: 0.02, fade: 0.8), Clip("clang_3", 0.9, 0.35, at: 0.02, fade: 1),
            Clip("chain_3", 0.85, 0.6, at: 0.19), Clip("chain_1", 0.95, 0.6, at: 0.36, fade: 0.9),
        ], 0.3, 0.6) { Drive = 2.4 },
        Faction.Aelith => new(
        [
            Clip("porcelain_4", 0.75), Clip("gun_crack_1", 0.7, 0.5), Clip("ground_slam_4", 0.75, 0.6), Clip("spring_2", 0.6, 0.4, to: 0.45),
            .. new[] { (0.0, 1.05), (0.14, 0.92), (0.31, 0.8), (0.45, 0.7) }.Select((n, i) => Clip("impactGlass_medium_004", n.Item2, 0.9 - 0.12 * i, at: n.Item1)),
            .. new[] { 0.37, 0.52, 0.61, 0.78, 0.86, 1.03, 1.24 }.Select((at, i) => Clip(i % 2 == 0 ? "impactGlass_light_001" : "porcelain_1", 1.1 + 0.05 * (i % 3), 0.3 - 0.03 * i, at: at)),
        ], 0.45, 0.85),
        Faction.Xyrr => new(
        [
            Clip("squish_3", 0.6, 0.8), Clip("wing_flap_2", 0.75, 0.7), Clip("hiss_2", 0.8, 0.3),
            Clip("bee_4", 1.05, 0.8, length: 3.4, attack: 0.15, fade: 1.3), Clip("bee_1", 0.95, 0.9, attack: 0.1, fade: 0.4), Clip("bee_2", 1.1, 0.8, at: 0.45, attack: 0.2, fade: 0.4),
            Clip("bee_1", 1.15, 0.8, at: 1.06, attack: 0.2, fade: 0.5), Clip("bee_2", 0.92, 0.7, at: 1.53, attack: 0.2, fade: 0.9), Clip("bee_1", 1.02, 0.6, at: 1.97, attack: 0.2, fade: 0.9),
        ], 0.22, 0.5),
        _ => null,
    };

    static Rendering Natural(Recipe recipe)
    {
        var dry = Mix(recipe.Parts);
        var peak = Math.Max(1e-6f, dry.Max(Math.Abs));
        for (var i = 0; i < dry.Length; i++) dry[i] = (float)Math.Tanh(recipe.Drive * dry[i] / peak);
        var (left, right) = Space(dry, recipe.Room, recipe.Size);
        return new(dry, left, right);
    }

    static (float[], float[]) Space(float[] dry, double send, double size)
    {
        const int Bands = 4, Density = 900, Delay = 330;
        var ring = 0.3 + 1.3 * size;
        var length = (int)(ring * Rate);
        var sources = new float[Bands][];
        for (var band = 0; band < Bands; band++)
        {
            var low = new Biquad(Filter.Lowpass, 7500 * Math.Pow(0.58, band), 0.6);
            var high = new Biquad(Filter.Highpass, 140, 0.7);
            sources[band] = [.. dry.Select(x => (float)high.Process(low.Process(x)))];
        }
        float[] Side(uint seed)
        {
            var r = Mulberry(seed);
            var output = new float[dry.Length + length + Delay];
            var taps = (int)(ring * Density);
            for (var i = 0; i < taps; i++)
            {
                var u = (i + r()) / taps;
                var gain = (float)((r() < 0.5 ? -1 : 1) * Math.Pow(10, -3 * u));
                Echo(output, sources[Math.Min(Bands - 1, (int)(u * Bands * 1.6))], Delay + (int)(u * (length - 1)), gain);
            }
            return output;
        }
        var (left, right) = (Side(71), Side(1907));
        var level = 0.7 * send * Loudness(dry) / Math.Max(1e-6, 0.5 * (Loudness(left) + Loudness(right)));
        for (var i = 0; i < left.Length; i++) (left[i], right[i]) = ((float)(left[i] * level), (float)(right[i] * level));
        return (left, right);
    }

    static void Echo(float[] output, float[] source, int at, float gain)
    {
        var width = System.Numerics.Vector<float>.Count;
        var target = output.AsSpan(at, source.Length);
        var i = 0;
        for (; i <= source.Length - width; i += width)
            (new System.Numerics.Vector<float>(target[i..]) + new System.Numerics.Vector<float>(source, i) * gain).CopyTo(target[i..]);
        for (; i < source.Length; i++) target[i] += source[i] * gain;
    }

    static void DumpRaces(string dir)
    {
        long bytes = 0;
        foreach (var race in Factions.All)
        {
            foreach (var file in RaceFiles(race)) Recording(file);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var folder = System.IO.Path.Combine(dir, race.ToString());
            System.IO.Directory.CreateDirectory(folder);
            long own = 0;
            foreach (var sound in Shots.Concat(ArmSounds))
            {
                for (var take = 0; take < TakesFor(sound); take++)
                {
                    if (Render(sound, race, take) is not { } r) continue;
                    for (var step = 0; step < RacePanSteps; step++) own += Packed(Panned(r.Dry, step, RacePanSteps)).Data.Length;
                    if (r.Left is { } left && r.Right is { } right) own += Packed(Stereo(left, right)).Data.Length;
                    WriteWav(System.IO.Path.Combine(folder, take == 0 ? $"{sound}.wav" : $"{sound}-{take + 1}.wav"), r.Mono());
                }
            }
            bytes += own;
            GD.Print($"Sons {race} : {own / 1048576.0:F1} Mio, {watch.ElapsedMilliseconds} ms");
        }
        GD.Print($"Sons des races : {bytes / 1048576.0:F1} Mio");
    }
}
