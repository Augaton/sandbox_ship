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
    static readonly Sound[] Common = [.. Enum.GetValues<Sound>().Except(ArmSounds)];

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
                    takes.Add(new([.. Enumerable.Range(0, RacePanSteps).Select(step => Packed(Panned(r.Dry, step, RacePanSteps)))],
                        r.Left is { } left && r.Right is { } right ? Packed(Stereo(left, right)) : null));
                }
                if (takes.Count > 0) sounds[sound] = [.. takes];
            }
            raceStreams[race] = sounds;
        }
    }

    static int TakesFor(Sound sound) => sound is Sound.ArmCharge or Sound.ArmStrike ? 1 : 3;

    static IEnumerable<string> RaceFiles(Faction race) =>
        Shots.Concat(ArmSounds).SelectMany(sound => Enumerable.Range(0, TakesFor(sound)).Select(take => RecipeOf(sound, race, take)))
            .OfType<Recipe>().SelectMany(r => r.Parts).OfType<Recorded>().Select(r => r.File).Distinct();

    static Recipe? RecipeOf(Sound sound, Faction race, int take) =>
        sound switch { Sound.ArmCharge => Charge(race), Sound.ArmStrike => Strikes(race), _ => Shot(sound, race, take) };

    static AudioStreamWav Packed(byte[] stereo)
    {
        var wav = new byte[MusicTrack.HeaderSize + stereo.Length];
        MusicTrack.Header(wav, stereo.Length / 4);
        BitConverter.TryWriteBytes(wav.AsSpan(24), Rate);
        BitConverter.TryWriteBytes(wav.AsSpan(28), Rate * 4);
        stereo.CopyTo(wav, MusicTrack.HeaderSize);
        return AudioStreamWav.LoadFromBuffer(wav, new Godot.Collections.Dictionary { ["compress/mode"] = 2, ["edit/loop_mode"] = 1 });
    }

    static Rendering? Render(Sound sound, Faction race, int take = 0)
    {
        var recipe = RecipeOf(sound, race, take);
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

    static Recorded Clip(string file, double pitch = 1, double gain = 1, double at = 0, double length = 5, double from = 0, double? attack = null, double? fade = null, double? to = null)
    {
        var whole = Recording(file).Length / (double)Rate;
        var span = Math.Min(length, (whole - from) / Math.Max(pitch, to ?? pitch));
        return new(file, span, pitch) { At = at, From = from, Gain = gain, Attack = attack, Fade = fade ?? Math.Min(0.25, span * 0.5), PitchTo = to };
    }

    static Recipe Shot(Sound sound, Faction race, int take)
    {
        string Pick(params string[] files) => files[take % files.Length];
        var k = take switch { 0 => 1.0, 1 => 0.95, _ => 1.06 };
        return race switch
        {
            Faction.Klaed => sound switch
            {
                Sound.Bullet => new([Clip(Pick("gunshot_3", "gunshot_4", "gunshot_2"), k, 1, length: 0.22), Clip("ground_slam_5", 1.2 * k, 0.4, length: 0.12)], 0.08, 0.3),
                Sound.Burst => new([Clip(Pick("gunshot_4", "gunshot_3", "gunshot_2"), 0.85 * k, 1, length: 0.2), Clip("ground_slam_2", k, 0.6, length: 0.16)], 0.08, 0.3),
                Sound.Rail => new([Clip("gunshot_1", 0.8 * k, 1, length: 0.7), Clip("ground_slam_4", 0.8 * k, 0.8), Clip("explosionCrunch_000", 1.3 * k, 0.5, length: 0.4)], 0.18, 0.5),
                Sound.Laser => new([Clip("laserSmall_000", 0.8 * k, 1), Clip(Pick("gunshot_3", "gunshot_4", "gunshot_2"), 0.75 * k, 0.55, length: 0.25)], 0.12, 0.4),
                Sound.Ray => new([Clip("laserLarge_001", 0.75 * k, 1), Clip("ground_slam_2", 0.7 * k, 0.6), Clip("gunshot_1", 0.7, 0.4, length: 0.5)], 0.2, 0.5),
                Sound.Ion => new([Clip("laserSmall_001", 0.6 * k, 0.8), Clip("laserSmall_000", 0.6 * k, 0.7), Clip("ground_slam_5", k, 0.4, length: 0.15)], 0.12, 0.4),
                Sound.Missile => new([Clip("thrusterFire_000", 0.85 * k, 1, length: 0.5, attack: 0.02, fade: 0.35), Clip("ground_slam_5", 0.9 * k, 0.6)], 0.12, 0.4),
                _ => new([Clip("thrusterFire_001", 0.65 * k, 1, length: 0.7, attack: 0.04, fade: 0.45), Clip("ground_slam_4", 0.6, 0.9), Clip("gunshot_4", 0.5, 0.35)], 0.18, 0.5),
            },
            Faction.Nairan => sound switch
            {
                Sound.Bullet => new([Clip("laserSmall_002", 1.7 * k, 1, length: 0.13), Clip(Pick("impactMetal_light_000", "lever_1", "lever_2"), 1.4 * k, 0.4, length: 0.08)], 0.12, 0.35),
                Sound.Burst => new([Clip("laserSmall_002", 1.3 * k, 1, length: 0.15), Clip("doorOpen_000", 1.5 * k, 0.4, length: 0.1)], 0.12, 0.35),
                Sound.Rail => new([Clip("laserLarge_003", 1.35 * k, 1, length: 0.45), Clip("doorOpen_001", 1.1 * k, 0.5, length: 0.35), Clip("impactMetal_light_000", 0.9, 0.5)], 0.2, 0.5),
                Sound.Laser => new([Clip(Pick("laserRetro_002", "laserRetro_003", "laserRetro_002"), 0.9 * k, 1), Clip("doorOpen_000", 1.2 * k, 0.3, length: 0.2)], 0.16, 0.45),
                Sound.Ray => new([Clip("laserLarge_003", 1.05 * k, 1), Clip("portal_3", 0.8 * k, 0.5), Clip("doorOpen_001", 0.8, 0.3)], 0.22, 0.55),
                Sound.Ion => new([Clip("laserSmall_001", 1.15 * k, 1), Clip("portal_3", 1.3 * k, 0.6, length: 0.25)], 0.16, 0.45),
                Sound.Missile => new([Clip("doorOpen_001", 0.85 * k, 0.7, attack: 0.01), Clip("thrusterFire_002", 1.4 * k, 1, length: 0.42, attack: 0.03, fade: 0.3)], 0.14, 0.4),
                _ => new([Clip("portal_1", 0.75 * k, 0.8), Clip("thrusterFire_002", 1.05 * k, 1, length: 0.65, attack: 0.05, fade: 0.4)], 0.2, 0.5),
            },
            Faction.Nautolan => sound switch
            {
                Sound.Bullet => new([Clip(Pick("pop_3", "bubbles_3", "squish_4"), 1.1 * k, 1, length: 0.18), Clip(Pick("splash_4", "splash_1", "splash_5"), 1.5 * k, 0.6, length: 0.14)], 0.16, 0.45),
                Sound.Burst => new([Clip(Pick("splash_4", "pop_3", "bubbles_3"), 0.9 * k, 1, length: 0.2), Clip(Pick("squish_3", "squish_4", "squish_3"), 0.9 * k, 0.5, length: 0.15)], 0.16, 0.45),
                Sound.Rail => new([Clip("splash_2", 0.8 * k, 1), Clip("ground_slam_4", 0.8 * k, 0.8), Clip("bubbles_2", 1.1, 0.5, at: 0.05)], 0.26, 0.6),
                Sound.Laser => new([Clip("laserSmall_003", 0.75 * k, 1), Clip(Pick("bubbles_5", "bubbles_2", "bubbles_3"), 1.3 * k, 0.8, length: 0.28), Clip("splash_1", 1.2, 0.35, length: 0.2)], 0.24, 0.55),
                Sound.Ray => new([Clip("laserLarge_001", 0.6 * k, 0.8), Clip("bubbles_2", 0.8 * k, 0.9), Clip("splash_5", 0.8, 0.5)], 0.28, 0.65),
                Sound.Ion => new([Clip("laserSmall_003", 1.1 * k, 0.8), Clip(Pick("squish_3", "squish_4", "squish_3"), 1.2 * k, 0.7), Clip("bubbles_3", 1.4 * k, 0.7)], 0.24, 0.55),
                Sound.Missile => new([Clip("thrusterFire_001", 1.1 * k, 0.8, length: 0.45, attack: 0.04, fade: 0.3), Clip(Pick("splash_5", "splash_1", "splash_2"), 0.9 * k, 0.8), Clip("bubbles_5", k, 0.5)], 0.22, 0.55),
                _ => new([Clip("thrusterFire_001", 0.7 * k, 0.8, length: 0.7, attack: 0.06, fade: 0.45), Clip("splash_2", 0.6 * k, 0.9), Clip("bubbles_2", 0.7, 0.8, at: 0.12)], 0.26, 0.65),
            },
            Faction.Orghast => sound switch
            {
                Sound.Bullet => new([Clip(Pick("impactMining_000", "impactMining_001", "impactMining_003"), 1.35 * k, 1, length: 0.18), Clip("dig_1", 1.3 * k, 0.5, length: 0.1)], 0.12, 0.4),
                Sound.Burst => new([Clip(Pick("impactMining_001", "impactMining_003", "impactMining_000"), 1.05 * k, 1, length: 0.22), Clip("ground_slam_2", 1.1 * k, 0.5, length: 0.14)], 0.12, 0.4),
                Sound.Rail => new([Clip("impactMining_000", 0.7 * k, 1), Clip("ice_3", 0.9 * k, 0.8), Clip("ground_slam_4", 0.7, 0.9)], 0.22, 0.6),
                Sound.Laser => new([Clip(Pick("ice_4", "ice_3", "ice_4"), 1.3 * k, 0.9, length: 0.3), Clip("laserSmall_000", 0.55 * k, 0.8), Clip(Pick("impactMining_003", "impactMining_000", "impactMining_001"), k, 0.8, length: 0.25)], 0.16, 0.5),
                Sound.Ray => new([Clip("laserLarge_000", 0.5 * k, 0.9, length: 0.8), Clip("ice_3", 0.7 * k, 0.8), Clip("impactMining_001", 0.7, 0.9)], 0.24, 0.6),
                Sound.Ion => new([Clip("ice_4", 1.6 * k, 0.8, length: 0.25), Clip("laserSmall_001", 0.45 * k, 0.7, length: 0.35), Clip("impactMining_003", 1.2 * k, 0.6, length: 0.2)], 0.16, 0.5),
                Sound.Missile => new([Clip("thrusterFire_001", 0.8 * k, 1, length: 0.5, attack: 0.03, fade: 0.35), Clip(Pick("impactMining_000", "impactMining_001", "impactMining_003"), 0.85 * k, 0.9)], 0.14, 0.45),
                _ => new([Clip("whoosh_1", 0.8 * k, 0.6, length: 0.8, attack: 0.1), Clip("thrusterFire_001", 0.5 * k, 0.9, length: 0.8, attack: 0.05, fade: 0.5), Clip("impactMining_003", 0.55, 1)], 0.2, 0.6),
            },
            Faction.Vahri => sound switch
            {
                Sound.Bullet => new([Clip(Pick("gunshot_2", "gunshot_3", "gunshot_4"), 1.35 * k, 1, length: 0.12), Clip(Pick("clang_4", "impactTin_medium_001", "impactTin_medium_003"), 1.2 * k, 0.6, length: 0.12), Clip("reload_3", 1.2 * k, 0.35, at: 0.05)], 0.06, 0.25),
                Sound.Burst => new([Clip(Pick("gunshot_3", "gunshot_2", "gunshot_4"), 1.15 * k, 1, length: 0.14), Clip(Pick("impactTin_medium_003", "clang_4", "impactTin_medium_001"), k, 0.7), Clip("casing_2", 1.1 * k, 0.15, at: 0.06, length: 0.2)], 0.06, 0.25),
                Sound.Rail => new([Clip("gunshot_2", 0.8 * k, 1), Clip("impactMetal_000", 1.1 * k, 0.8, length: 0.4), Clip("reload_4", 0.9, 0.4, at: 0.16)], 0.14, 0.4),
                Sound.Laser => new([Clip(Pick("laserRetro_000", "laserRetro_001", "laserRetro_000"), 1.05 * k, 1), Clip(Pick("clang_4", "impactTin_medium_003", "impactTin_medium_001"), 0.9 * k, 0.6)], 0.1, 0.35),
                Sound.Ray => new([Clip("laserLarge_001", 1.05 * k, 1), Clip("chain_2", 0.8 * k, 0.45), Clip("impactMetal_000", 0.8 * k, 0.6, length: 0.4)], 0.16, 0.45),
                Sound.Ion => new([Clip("laserSmall_001", 0.85 * k, 1), Clip("hiss_1", 1.1 * k, 0.3, length: 0.25), Clip(Pick("impactTin_medium_001", "clang_4", "impactTin_medium_003"), 1.3 * k, 0.5)], 0.1, 0.35),
                Sound.Missile => new([Clip("hiss_1", 0.8 * k, 0.5, length: 0.4), Clip("thrusterFire_000", 1.2 * k, 1, length: 0.42, attack: 0.02, fade: 0.3), Clip("reload_3", 0.8 * k, 0.5)], 0.1, 0.35),
                _ => new([Clip("clang_4", 0.6 * k, 0.8), Clip("thrusterFire_000", 0.75 * k, 1, length: 0.65, attack: 0.04, fade: 0.4), Clip("chain_2", 0.7, 0.4)], 0.16, 0.45),
            },
            Faction.Aelith => sound switch
            {
                Sound.Bullet => new([Clip(Pick("impactGlass_light_000", "impactGlass_light_001", "impactGlass_light_003"), 1.25 * k, 1), Clip("laserSmall_002", 2 * k, 0.3, length: 0.08)], 0.2, 0.5),
                Sound.Burst => new([Clip(Pick("impactGlass_light_001", "impactGlass_light_003", "impactGlass_light_000"), 0.85 * k, 1), Clip("porcelain_1", 1.1 * k, 0.5)], 0.2, 0.5),
                Sound.Rail => new([Clip("impactGlass_medium_004", 0.9 * k, 1), Clip("porcelain_4", k, 0.6), Clip("laserLarge_003", 1.6 * k, 0.6, length: 0.35)], 0.3, 0.65),
                Sound.Laser => new([Clip("laserRetro_003", 0.75 * k, 0.55), Clip(Pick("impactGlass_medium_004", "impactGlass_light_000", "impactGlass_light_003"), 1.2 * k, 1, length: 0.35)], 0.26, 0.6),
                Sound.Ray => new([Clip("laserLarge_003", 1.4 * k, 0.8), Clip("bell_3", 0.75 * k, 0.5, length: 0.7), Clip("impactGlass_medium_004", 0.8 * k, 0.7)], 0.32, 0.65),
                Sound.Ion => new([Clip("laserSmall_002", 1.3 * k, 0.6), Clip(Pick("porcelain_1", "impactGlass_light_001", "impactGlass_light_000"), 0.8 * k, 1), Clip("bell_3", 1.6 * k, 0.25, length: 0.3)], 0.26, 0.6),
                Sound.Missile => new([Clip("thrusterFire_002", 1.7 * k, 0.8, length: 0.4, attack: 0.03, fade: 0.3), Clip(Pick("porcelain_4", "impactGlass_medium_004", "porcelain_4"), 0.9 * k, 0.8)], 0.22, 0.5),
                _ => new([Clip("thrusterFire_002", 1.2 * k, 0.9, length: 0.65, attack: 0.05, fade: 0.4), Clip("impactGlass_medium_004", 0.55 * k, 0.9), Clip("chime_4", 0.8, 0.25)], 0.28, 0.6),
            },
            Faction.Xyrr => sound switch
            {
                Sound.Bullet => new([Clip(Pick("crickets_3", "twig_snap_1", "wing_flap_2"), 1.3 * k, 1, length: 0.12), Clip(Pick("squish_4", "squish_3", "squish_4"), 1.6 * k, 0.7, length: 0.1)], 0.06, 0.3),
                Sound.Burst => new([Clip(Pick("twig_snap_1", "crickets_3", "twig_snap_1"), 0.9 * k, 0.9, length: 0.14), Clip(Pick("squish_3", "squish_4", "squish_3"), 1.1 * k, 1, length: 0.14)], 0.06, 0.3),
                Sound.Rail => new([Clip("whip_1", 1.1 * k, 1, length: 0.4), Clip("squish_3", 0.7 * k, 0.8), Clip("bee_2", 1.4 * k, 0.6, from: 0.3, length: 0.35)], 0.12, 0.4),
                Sound.Laser => new([Clip("bee_2", 1.7 * k, 1, from: 0.2 + 0.2 * take, length: 0.28, attack: 0.005), Clip("laserSmall_003", 1.1 * k, 0.6)], 0.08, 0.35),
                Sound.Ray => new([Clip("bee_1", 1.5 * k, 1, from: 0.2, length: 0.5, attack: 0.005), Clip("laserLarge_001", 0.9 * k, 0.7), Clip("hiss_1", k, 0.25)], 0.12, 0.45),
                Sound.Ion => new([Clip("hiss_1", 1.3 * k, 0.6, length: 0.3), Clip("squish_4", 0.9 * k, 0.8), Clip("bee_2", 2.1 * k, 0.6, from: 0.4, length: 0.25, attack: 0.005)], 0.08, 0.35),
                Sound.Missile => new([Clip("wing_flap_2", 1.2 * k, 0.8), Clip("bee_1", 1.9 * k, 0.9, from: 0.2 + 0.2 * take, length: 0.42, attack: 0.03), Clip("thrusterFire_002", 1.2 * k, 0.5, length: 0.4, attack: 0.03)], 0.08, 0.35),
                _ => new([Clip("squish_3", 0.55 * k, 1), Clip("bee_1", 0.9 * k, 0.9, from: 0.2, length: 0.7, attack: 0.05), Clip("thrusterFire_001", 0.8 * k, 0.6, length: 0.6, attack: 0.05)], 0.14, 0.45),
            },
            Faction.Mekhane => sound switch
            {
                Sound.Bullet => new([Clip(Pick("hammer_4", "lever_2", "lever_1"), 1.25 * k, 1, length: 0.12), Clip("laserRetro_001", 1.6 * k, 0.6, length: 0.1)], 0.05, 0.25),
                Sound.Burst => new([Clip(Pick("lever_1", "hammer_4", "lever_2"), 0.8 * k, 1, length: 0.16), Clip("impactMetal_000", 1.7 * k, 0.7, length: 0.12)], 0.05, 0.25),
                Sound.Rail => new([Clip("doorClose_000", 1.4 * k, 0.5, length: 0.35, from: 0.25), Clip("hammer_4", 0.6 * k, 0.8, at: 0.12), Clip("impactMetal_000", 0.9 * k, 1, at: 0.12, length: 0.45)], 0.12, 0.4),
                Sound.Laser => new([Clip("laserRetro_001", 0.95 * k, 1), Clip(Pick("unlock_4", "lever_1", "lever_2"), 1.1 * k, 0.6)], 0.08, 0.3),
                Sound.Ray => new([Clip("laserLarge_000", 1.15 * k, 1), Clip("drill_2", 1.2 * k, 0.45, length: 0.45), Clip("hammer_4", 0.7, 0.6)], 0.14, 0.4),
                Sound.Ion => new([Clip("electric_1", 1.2 * k, 0.7, from: 0.5 * take, length: 0.25, attack: 0.003), Clip("laserRetro_001", 1.3 * k, 0.8), Clip("lever_2", 0.9, 0.5)], 0.08, 0.3),
                Sound.Missile => new([Clip("unlock_4", 0.9 * k, 0.9), Clip("thrusterFire_000", 1.05 * k, 1, at: 0.03, length: 0.42, attack: 0.02, fade: 0.3)], 0.1, 0.35),
                _ => new([Clip("doorOpen_000", 0.7 * k, 0.4), Clip("reload_4", 0.7 * k, 0.8), Clip("thrusterFire_001", 0.75 * k, 1, at: 0.06, length: 0.65, attack: 0.04, fade: 0.4)], 0.16, 0.45),
            },
            _ => throw new ArgumentOutOfRangeException(nameof(race)),
        };
    }

    static Recipe? Charge(Faction race) => race switch
    {
        Faction.Klaed => new(
        [
            Clip("engineCircular_000", 0.55, 0.9, length: 2.55, attack: 1.2, fade: 0.12, to: 1.15),
            Clip("electric_1", 0.8, 0.5, length: 2.55, attack: 2, fade: 0.1),
            Clip("impactMetal_000", 0.6, 0.7), Clip("reload_4", 0.6, 0.5, at: 0.55), Clip("impactMetal_000", 0.7, 0.8, at: 1.1), Clip("reload_4", 0.75, 0.6, at: 1.6),
        ], 0.18, 0.55),
        Faction.Nairan => new(
        [
            Clip("forceField_002", 0.5, 1, length: 1.7, attack: 0.15, fade: 1.1), Clip("portal_2", 0.6, 0.7, length: 1.3, fade: 0.8),
            Clip("doorOpen_001", 0.5, 0.35), Clip("chime_1", 0.5, 0.3, length: 2.6, attack: 0.2, fade: 1.6), Clip("ground_slam_4", 0.6, 0.7, at: 0.12),
        ], 0.32, 0.75),
        Faction.Nautolan => new(
        [
            Clip("water_flow_1", 0.8, 0.8, length: 2.05, attack: 1.4, fade: 0.15), Clip("bubbles_1", 0.75, 0.9, length: 2.05, attack: 0.6, fade: 0.15, to: 1.3),
            Clip("engineCircular_000", 0.35, 0.6, length: 2.05, attack: 1.2, fade: 0.15, to: 0.7),
        ], 0.3, 0.7),
        Faction.Orghast => new(
        [
            Clip("gate_2", 0.8, 0.9, length: 1.45, attack: 0.1, fade: 0.1),
            .. Enumerable.Range(0, 5).Select(i => Clip(i % 2 == 0 ? "impactMining_001" : "impactMining_003", 1.2 + 0.06 * i, 0.4 + 0.08 * i, at: i * 0.29, length: 0.25)),
            Clip("impactMining_000", 0.55, 1, at: 1.5), Clip("ground_slam_4", 0.6, 0.9, at: 1.5), Clip("whoosh_1", 0.9, 0.7, at: 1.52, length: 1.3, attack: 0.15, fade: 0.5),
        ], 0.22, 0.6),
        Faction.Vahri => new(
        [
            Clip("wrench_1", 0.9, 0.8, length: 1.45, attack: 0.02, fade: 0.1), Clip("chain_1", 0.8, 0.7, length: 1.45, fade: 0.1),
            Clip("engineCircular_000", 0.7, 0.5, length: 1.45, attack: 0.9, fade: 0.08, to: 1.3), Clip("clang_4", 0.7, 0.8),
        ], 0.12, 0.4),
        Faction.Aelith => new(
        [
            Clip("chime_1", 0.6, 0.6, attack: 0.05), Clip("chime_4", 0.75, 0.6, at: 0.5), Clip("chime_1", 0.9, 0.7, at: 0.95), Clip("chime_4", 1.12, 0.75, at: 1.35),
            Clip("bell_3", 1, 0.5, at: 1.7), Clip("bell_3", 1.5, 0.5, at: 1.95), Clip("forceField_002", 0.6, 0.6, at: 0.75, length: 1.45, attack: 1.2, fade: 0.1, to: 0.6),
        ], 0.38, 0.8),
        Faction.Xyrr => new(
        [
            Clip("bee_1", 0.8, 0.9, length: 1.5, attack: 0.8, fade: 0.1, to: 0.95), Clip("bee_2", 0.9, 0.7, length: 1.3, at: 0.2, attack: 0.9, fade: 0.1),
            Clip("squish_3", 0.5, 0.7), Clip("wing_flap_2", 0.8, 0.6, at: 0.7), Clip("wing_flap_2", 1, 0.7, at: 1.1),
        ], 0.12, 0.45),
        Faction.Mekhane => new(
        [
            Clip("unlock_4", 0.7, 0.8), Clip("doorOpen_000", 0.6, 0.7, at: 0.08), Clip("drill_2", 0.7, 0.4, at: 0.1, length: 0.5),
            .. Enumerable.Range(0, 6).SelectMany(i => new[]
            {
                Clip(i % 2 == 0 ? "impactMetal_000" : "reload_4", 1 + 0.05 * i, 0.6, at: 0.6 + i * 0.17, length: 0.25),
                Clip("thrusterFire_000", 1.1 + 0.06 * i, 0.7, at: 0.63 + i * 0.17, length: 0.6, attack: 0.02, fade: 0.45),
            }),
        ], 0.16, 0.5),
        _ => null,
    };

    static Recipe? Strikes(Faction race) => race switch
    {
        Faction.Klaed => new(
        [
            Clip("gunshot_1", 0.5, 1), Clip("lowFrequency_explosion_000", 0.8, 1, length: 2.2, from: 0.12, fade: 1.2), Clip("explosionCrunch_003", 0.75, 0.6, fade: 1),
            Clip("laserLarge_001", 0.45, 0.6), Clip("clang_3", 0.7, 0.25, at: 0.03, fade: 1.2),
        ], 0.3, 0.9),
        Faction.Nautolan => new(
        [
            Clip("whip_1", 0.8, 0.9), Clip("splash_2", 0.6, 1), Clip("ground_slam_4", 0.5, 0.9), Clip("bubbles_1", 0.9, 0.9, at: 0.25, length: 1.6, attack: 0.1, fade: 0.5, to: 0.55),
            Clip("water_flow_1", 1.2, 0.4, at: 0.2, length: 1.5, attack: 0.2, fade: 0.8),
        ], 0.3, 0.7),
        Faction.Orghast => new(
        [
            Clip("impactMining_000", 0.45, 1), Clip("explosionCrunch_004", 0.65, 1, length: 2.2, fade: 1.2), Clip("ice_2", 0.6, 0.7, at: 0.08, fade: 1),
            Clip("ground_slam_4", 0.45, 0.9), Clip("thunder_1", 0.8, 0.5, at: 0.05, fade: 1.2), Clip("dig_1", 0.6, 0.35, at: 0.7), Clip("dig_1", 0.75, 0.25, at: 1.05),
        ], 0.26, 0.8),
        Faction.Vahri => new(
        [
            Clip("gunshot_2", 0.6, 0.7), Clip("impactMetal_003", 0.55, 1, fade: 0.7), Clip("clang_4", 0.6, 0.8, at: 0.02), Clip("clang_3", 0.9, 0.4, at: 0.02, fade: 1),
            Clip("chain_1", 0.9, 0.6, at: 0.3, fade: 0.8), Clip("chain_3", 0.75, 0.6, at: 0.2),
        ], 0.22, 0.6),
        Faction.Aelith => new(
        [
            Clip("laserLarge_003", 1.1, 0.8), Clip("porcelain_4", 0.8, 1), Clip("ground_slam_4", 0.7, 0.6), Clip("magic_5", 0.8, 0.4, attack: 0.02, fade: 0.8),
            .. new[] { 1.1, 0.95, 0.8, 0.65 }.SelectMany((p, i) => new[] { Clip("impactGlass_medium_004", p, 0.9 - 0.12 * i, at: i * 0.13), Clip("bell_3", 1.6 * p, 0.3 - 0.04 * i, at: i * 0.13) }),
        ], 0.36, 0.8),
        Faction.Xyrr => new(
        [
            Clip("squish_3", 0.5, 0.8), Clip("wing_flap_2", 0.7, 0.6), Clip("hiss_1", 0.8, 0.3),
            Clip("bee_4", 1.1, 0.7, length: 3.4, attack: 0.15, fade: 1.3), Clip("bee_1", 0.95, 0.9, attack: 0.1, fade: 0.4), Clip("bee_2", 1.2, 0.8, at: 0.5, attack: 0.2, fade: 0.4),
            Clip("bee_1", 1.25, 0.8, at: 1.1, attack: 0.2, fade: 0.5), Clip("bee_2", 0.9, 0.7, at: 1.5, attack: 0.2, fade: 0.9), Clip("bee_1", 1.05, 0.6, at: 2.0, attack: 0.2, fade: 0.9),
        ], 0.14, 0.45),
        _ => null,
    };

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
