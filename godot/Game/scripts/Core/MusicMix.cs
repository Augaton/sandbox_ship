using Godot;

namespace SandboxShip.Core;

internal static class MusicMix
{
    public static double Fade(double g)
    {
        var k = Math.Clamp(g, 0, 1);
        return Math.Sin(k * k * (3 - 2 * k) * Math.PI / 2);
    }

    public static double Follow(double now, double goal, double delta, double down, double up)
    {
        var step = delta / (goal < now ? down : up);
        return goal < now ? Math.Max(goal, now - step) : Math.Min(goal, now + step);
    }

    public static Gate Fight() => new(0.30, 0.12, 10, 40);

    internal sealed class Gate(double on, double off, double hold, double least)
    {
        public bool Open { get; private set; }
        double below, opened;

        public void Update(double intensity, double delta)
        {
            if (!Open)
            {
                if (intensity < on) return;
                (Open, below, opened) = (true, 0, 0);
                return;
            }
            opened += delta;
            below = intensity < off ? below + delta : 0;
            if (below >= hold && opened >= least) Open = false;
        }

        public void Reset() => (Open, below, opened) = (false, 0, 0);
    }

    internal sealed class Ducker
    {
        public double Level { get; private set; } = 1;
        double goal = 1, hold;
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

    public static void Check()
    {
        var ok = true;
        double worst = 0, last = 0;
        for (var i = 0; i <= 1000; i++)
        {
            double a = Fade(i / 1000.0), b = Fade(1 - i / 1000.0);
            worst = Math.Max(worst, Math.Abs(a * a + b * b - 1));
            ok &= a >= last;
            last = a;
        }
        ok &= worst < 1e-9 && Fade(0) == 0 && Fade(1) == 1;
        GD.Print($"Fondu : puissance à {worst:E1} de 1 partout");
        foreach (var (mid, swing, period) in new[] { (0.25, 0.20, 6.0), (0.25, 0.12, 3.0), (0.50, 0.25, 4.0) })
        {
            var gate = Fight();
            int turns = 0;
            for (var f = 0; f < 120 * 60; f++)
            {
                var before = gate.Open;
                gate.Update(mid + swing * Math.Sin(Math.Tau * f / 60 / period), 1 / 60.0);
                if (gate.Open != before) turns++;
            }
            ok &= turns <= 1;
            GD.Print($"Combat, intensité {mid:F2} ± {swing:F2} toutes les {period} s : {turns} bascule(s) en 120 s");
        }
        var fight = Fight();
        double energy = 3, calm = -1;
        for (var f = 0; f < 120 * 60 && calm < 0; f++)
        {
            fight.Update(1 - Math.Exp(-energy), 1 / 60.0);
            energy *= Math.Exp(-1 / 60.0 / 6);
            if (!fight.Open) calm = f / 60.0;
        }
        ok &= calm is >= 39 and < 60;
        GD.Print($"Fin du combat : retour au calme à {calm:F1} s");
        foreach (var (name, depth, hold) in new[] { ("cor", 0.45, 1.4), ("alerte", 0.7, 0.6) })
        {
            var ducker = new Ducker();
            ducker.Trigger(depth, hold);
            double deepest = 1, back = -1;
            for (var f = 1; f < 10 * 60; f++)
            {
                var level = ducker.Update(1 / 60.0);
                deepest = Math.Min(deepest, level);
                if (back < 0 && f > 20 && level >= 0.98) back = f / 60.0 - hold;
            }
            ok &= Math.Abs(deepest - depth) <= 0.02 && back is > 0.8 and < 2.2;
            GD.Print($"Effacement, {name} : creux {deepest:F3}, retour {back:F2} s après");
        }
        GD.Print(ok ? "Transitions : OK" : "Transitions : ÉCHEC");
    }
}
