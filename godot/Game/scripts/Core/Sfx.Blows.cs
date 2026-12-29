using System.Collections.Concurrent;

namespace SandboxShip.Core;

public static partial class Sfx
{
    static readonly Dictionary<Sound, double> BlowLoudness = new()
    {
        [Sound.Explosion] = 0.0611, [Sound.BigExplosion] = 0.1495, [Sound.Crash] = 0.0939,
        [Sound.Hit] = 0.0076, [Sound.Shield] = 0.0073, [Sound.Intercept] = 0.0058,
    };

    static readonly ConcurrentDictionary<Sound, Takes[]> blowStreams = [];

    static int BlowTakes(Sound sound) => sound is Sound.Hit or Sound.Shield ? 4 : 3;

    static IEnumerable<string> BlowFiles() =>
        BlowLoudness.Keys.SelectMany(sound => Enumerable.Range(0, BlowTakes(sound)).SelectMany(take => Blow(sound, take).Parts)).OfType<Recorded>().Select(r => r.File).Distinct();

    static bool RenderBlows()
    {
        foreach (var sound in BlowLoudness.Keys)
        {
            var takes = new Takes[BlowTakes(sound)];
            for (var take = 0; take < takes.Length; take++)
            {
                if (quitting) return false;
                takes[take] = Pack(RenderBlow(sound, take));
            }
            blowStreams[sound] = takes;
        }
        return true;
    }

    static Rendering RenderBlow(Sound sound, int take) => Leveled(Natural(Blow(sound, take)), BlowLoudness[sound]);

    static Recipe Blow(Sound sound, int take)
    {
        string Pick(params string[] files) => files[take % files.Length];
        var k = take switch { 0 => 1.0, 1 => 0.94, 2 => 1.06, _ => 0.98 };
        Recipe recipe = sound switch
        {
            Sound.Explosion => new(
            [
                Clip(Pick("firework_2", "firework_boom", "firework_1"), 0.85 * k, fade: 0.5), Clip(Pick("ground_slam_4", "ground_slam_1", "ground_slam_3"), 0.6 * k, 1.2),
                Clip(Pick("car_crash_1", "car_crash_2", "car_crash_1"), 0.9 * k, 0.5, at: 0.03, fade: 0.7), Clip("thunder_1", 1.15 * k, 0.5, at: 0.02, from: 0.15 + 0.2 * take, length: 1.1, attack: 0.02, fade: 0.8),
            ], 0.36, 0.7) { Drive = 2.4 },
            Sound.BigExplosion => new(
            [
                Clip(Pick("gun_deep_1", "gun_deep_2", "gun_deep_3"), 0.55 * k), Clip("firework_boom", 0.55 * k, 0.9, fade: 0.6), Clip("ground_slam_4", 0.4 * k, 1.4), Clip("ground_slam_1", 0.45 * k, 0.9, at: 0.05),
                Clip("thunder_1", 0.75 * k, at: 0.03, from: 0.1 + 0.15 * take, length: 2.4, attack: 0.02, fade: 1.7), Clip(Pick("car_crash_1", "car_crash_2", "car_crash_1"), 0.65 * k, 0.6, at: 0.09, fade: 1),
                Clip("firework_3", 0.7 * k, 0.4, at: 0.25, from: 0.3, length: 2, attack: 0.1, fade: 1.3), Clip(Pick("car_crash_2", "car_crash_1", "car_crash_2"), 0.8 * k, 0.3, at: 0.62 + 0.09 * take, fade: 0.8),
            ], 0.42, 0.95) { Drive = 2.8 },
            Sound.Crash => new(
            [
                Clip(Pick("car_crash_1", "car_crash_2", "car_crash_1"), 0.7 * k, fade: 0.8), Clip("impactPlate_heavy_004", 0.65 * k, 0.9), Clip("ground_slam_1", 0.6 * k, 0.7),
                Clip("gate_3", 0.7 * k, 0.4, at: 0.12, length: 1.3, attack: 0.06, fade: 0.8, to: 0.6 * k), Clip("clang_3", 0.7 * k, 0.25, at: 0.02, fade: 0.9),
            ], 0.34, 0.75) { Drive = 2.2 },
            Sound.Hit => new(
            [
                Clip(Pick("impactPlate_heavy_000", "impactPlate_heavy_002", "impactPlate_heavy_004", "hammer_1"), 1.1 * k, length: 0.3),
                Clip(Pick("hammer_5", "clang_4", "hammer_4", "impactTin_medium_003"), 0.85 * k, 0.45, length: 0.16),
            ], 0.14, 0.3) { Drive = 1.8 },
            Sound.Shield => new(
            [
                Clip("electric_1", 0.85 * k, 0.8, from: 0.55 * take, length: 0.28, attack: 0.003, fade: 0.22), Clip("ground_slam_3", 1.1 * k, 0.45, length: 0.18),
                Clip(Pick("impactGlass_medium_004", "bell_3", "impactGlass_medium_004", "bell_3"), 0.6 * k, 0.35, length: 0.4), Clip("hiss_2", 1.05 * k, 0.25, length: 0.25),
            ], 0.26, 0.45),
            _ => new(
            [
                Clip(Pick("gun_crack_1", "gun_dry_2", "gun_crack_3"), 1.4 * k, length: 0.14), Clip(Pick("matchstick_1", "twig_snap_1", "matchstick_1"), 1.2 * k, 0.4, length: 0.16),
            ], 0.16, 0.3) { Drive = 1.8 },
        };
        return recipe with { Parts = Loosened(recipe.Parts, 7919u + 131u * (uint)sound + (uint)take) };
    }
}
