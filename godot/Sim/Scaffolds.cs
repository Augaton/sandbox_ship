using SandboxShip.Sim.Data;

namespace SandboxShip.Sim;

public enum Tackle { Rail, Crane, Trolley, Drone, Girder }

public static class Scaffolds
{
    public const double Span = 30, Side = 1.42, Reach = 1.3;

    public static double Radius(Tackle t) => t switch { Tackle.Rail or Tackle.Crane => Span, Tackle.Trolley => 6, Tackle.Girder => 5, _ => 7 };
}

public static partial class Warships
{
    public static Stronghold Scaffold(Faction f, Tackle t)
    {
        var r = Scaffolds.Radius(t);
        var (w, h) = t switch
        {
            Tackle.Rail => (r * 0.45, r * (Scaffolds.Reach + 0.4)),
            Tackle.Crane => (r * (Scaffolds.Side + 0.35), r * 0.45),
            _ => (r * 1.5, r * 1.7),
        };
        return Raise(f, w, h, t is Tackle.Rail or Tackle.Crane ? 1.8 : 3, 5000 + (int)t, y => y.Rigging(t, r));
    }

    abstract partial class Yard
    {
        public void Rigging(Tackle t, double r)
        {
            double[] both = [-1, 1];
            switch (t)
            {
                case Tackle.Rail:
                    var end = r * Scaffolds.Reach;
                    Truss(0, -end, 0, end, r * 0.085, r * 0.3);
                    foreach (var s in both)
                    {
                        Annex(0, s * end, r * 0.17, r * 0.15, r * 0.36);
                        Lit(0, s * end, true);
                    }
                    Annex(0, 0, r * 0.12, r * 0.12, r * 0.34);
                    break;
                case Tackle.Crane:
                    foreach (var s in both) Truss(0, s * r * 0.09, r * Scaffolds.Side, s * r * 0.09, r * 0.05, r * 0.28);
                    Annex(r * Scaffolds.Side, 0, r * 0.15, r * 0.2, r * 0.4);
                    S.Color(S.Box(r * Scaffolds.Side, -r * 0.05, r * 0.05, r * 0.1));
                    break;
                case Tackle.Trolley:
                    Annex(0, 0, r * 0.8, r * 0.72, r * 0.6);
                    S.Light(S.Disc(0, 0, r * 0.26), Metal.Flare, 1.5);
                    break;
                case Tackle.Girder:
                    Truss(0, 0, r * 1.25, 0, r * 0.26, r * 0.4);
                    S.Color(S.Box(r * 0.95, -r * 0.24, r * 0.24, r * 0.14));
                    break;
                default:
                    Wing(r * 0.3, r * 0.1, r * 0.62, r * 0.55, r * 0.3);
                    Nozzle(r * 0.22, r * 0.86, r * 0.17);
                    foreach (var k in new[] { 0.42 })
                    {
                        S.Tube(r * k, -r * 0.35, r * (k + 0.16), -r * 0.8, r * 0.075, r * 0.4, Metal.Dark, 1.7);
                        S.Tube(r * (k + 0.16), -r * 0.8, r * 0.2, -r * 1.18, r * 0.065, r * 0.42, Metal.Bright, 0.95);
                        S.Light(S.Disc(r * 0.2, -r * 1.18, r * 0.09), Metal.Flare, 1.3);
                    }
                    Main(-r * 0.72, r * 0.8, r * 0.42, 0);
                    S.Light(S.Disc(0, -r * 0.36, r * 0.13), Metal.Lamp, 1.4);
                    break;
            }
        }
    }
}
