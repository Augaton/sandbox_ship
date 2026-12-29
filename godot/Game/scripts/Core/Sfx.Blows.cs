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
                Clip(Pick("blast_missile", "blast_torpedo", "blast_small"), k, fade: 0.6), Clip(Pick("gun_deep_1", "gun_deep_2", "gun_deep_3"), 0.7 * k, 0.45, length: 0.4),
                Clip(Pick("rocks_medium", "rocks_small", "rocks_medium"), 1.15 * k, 0.3, at: 0.07, from: 0.3 * take, length: 1.3, attack: 0.05, fade: 0.8),
            ], 0.14, 0.7) { Drive = 1.4 },
            Sound.BigExplosion => new(
            [
                Clip(Pick("blast_large", "blast_deep", "blast_medium"), 0.88 * k, length: 3.8, fade: 1.8), Clip(Pick("blast_small", "blast_torpedo", "blast_missile"), 0.7 * k, 0.7, fade: 0.9),
                Clip(Pick("gun_deep_1", "gun_deep_2", "gun_deep_3"), 0.5 * k, 0.5), Clip(Pick("blast_missile", "blast_small", "blast_torpedo"), 0.85 * k, 0.45, at: 0.55 + 0.12 * take, fade: 0.9),
                Clip(Pick("rocks_small", "rocks_medium", "rocks_small"), 0.8 * k, 0.4, at: 0.3, attack: 0.15, fade: 1.4),
            ], 0.16, 0.95) { Drive = 1.6 },
            Sound.Crash => new(
            [
                Clip(Pick("rocks_medium", "rocks_small", "rocks_medium"), 0.8 * k, fade: 1), Clip(Pick("impactPlate_heavy_004", "impactPlate_heavy_002", "impactPlate_heavy_000"), 0.6 * k, 0.8),
                Clip(Pick("car_crash_1", "car_crash_2", "car_crash_1"), 0.6 * k, 0.6, at: 0.02, fade: 0.9), Clip(Pick("blast_missile", "blast_torpedo", "blast_missile"), 0.7 * k, 0.7, length: 1.4, fade: 0.9),
            ], 0.18, 0.75) { Drive = 1.6 },
            Sound.Hit => new(
            [
                Clip(Pick("impactPlate_heavy_000", "impactPlate_heavy_002", "impactPlate_heavy_004", "hammer_1"), 1.05 * k, length: 0.3),
                Clip(Pick("shard_hit", "blast_tiny", "shard_hit", "blast_tiny"), 1.3 * k, 0.6, length: 0.3, attack: 0.002, fade: 0.2),
                Clip(Pick("gun_crack_1", "gun_dry_2", "gun_crack_3", "gun_dry_1"), 0.9 * k, 0.45, length: 0.12),
            ], 0.08, 0.3) { Drive = 1.4 },
            Sound.Shield => new(
            [
                Clip("ionic_blast", (1.15 + 0.09 * take) * k, length: 0.5, attack: 0.002, fade: 0.4), Clip("electric_1", 0.85 * k, 0.55, from: 0.55 * take, length: 0.28, attack: 0.003, fade: 0.22),
                Clip("shard_hit", 1.2 * k, 0.4, length: 0.25),
            ], 0.12, 0.45),
            _ => new(
            [
                Clip(Pick("gun_crack_1", "gun_dry_2", "gun_crack_3"), 1.4 * k, length: 0.14), Clip("blast_tiny", 1.7 * k, 0.6, at: 0.01, length: 0.25, fade: 0.18), Clip(Pick("matchstick_1", "twig_snap_1", "matchstick_1"), 1.2 * k, 0.3, length: 0.16),
            ], 0.1, 0.3) { Drive = 1.4 },
        };
        return recipe with { Parts = Loosened(recipe.Parts, 7919u + 131u * (uint)sound + (uint)take) };
    }
}
