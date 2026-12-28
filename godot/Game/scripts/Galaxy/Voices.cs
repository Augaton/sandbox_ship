using SandboxShip.Sim.Data;

namespace SandboxShip.Campaign;

enum Tone { Even, Kind, Hard }

static class Voices
{
    public static string Of(Faction race, Tone tone) => (race.ToString().ToLowerInvariant(), tone) switch
    {
        ("klaed", Tone.Even) => "Le feu couve.",
        ("klaed", Tone.Kind) => "Bois avec nous !",
        ("klaed", Tone.Hard) => "Le fer répondra.",
        ("nairan", Tone.Even) => "Nous t'observons.",
        ("nairan", Tone.Kind) => "La lumière te guide.",
        ("nairan", Tone.Hard) => "Tu troubles l'ordre.",
        ("nautolan", Tone.Even) => "Les courants t'amènent.",
        ("nautolan", Tone.Kind) => "L'eau est calme ici.",
        ("nautolan", Tone.Hard) => "Les abysses t'attendent.",
        ("orghast", Tone.Even) => "Parle. La pierre écoute.",
        ("orghast", Tone.Kind) => "Notre porte est ouverte.",
        ("orghast", Tone.Hard) => "La pierre n'oublie rien.",
        ("vahri", Tone.Even) => "Fais vite, j'ai une proie.",
        ("vahri", Tone.Kind) => "Tiens, mon client préféré !",
        ("vahri", Tone.Hard) => "Ta tête vaut cher, tu sais ?",
        ("aelith", Tone.Even) => "Ta lueur nous parvient.",
        ("aelith", Tone.Kind) => "Nos éclats résonnent.",
        ("aelith", Tone.Hard) => "Tu sonnes faux.",
        ("xyrr", Tone.Even) => "La ruche entend.",
        ("xyrr", Tone.Kind) => "La ruche t'accepte.",
        ("xyrr", Tone.Hard) => "La ruche a faim.",
        ("mekhane", Tone.Even) => "Canal ouvert.",
        ("mekhane", Tone.Kind) => "Compatibilité confirmée.",
        ("mekhane", Tone.Hard) => "Menace identifiée.",
        _ => "Nous t'écoutons.",
    };
}
