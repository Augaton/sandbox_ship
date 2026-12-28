using Godot;

namespace SandboxShip.Render;

public enum Feeling { Calm, Joy, Anger, Doubt, Worry, Awe }

public enum Gesture { None, Nod, Shake, Tilt, Lean, Startle }

public static partial class Envoy
{
    const int Blink = 0, AngerBrow = 1, JoyBrow = 3, SadBrow = 5, AweBrow = 7, DoubtBrow = 8, Aside = 10, Down = 11;
    const int Smile = 0, Frown = 1, Sneer = 2, WideA = 3, WideE = 4, RoundO = 5, Slight = 6, RageA = 7, RageE = 8, GleeA = 9, GleeE = 10, Gasp = 11;

    static int BrowOf(Feeling f) => f switch
    {
        Feeling.Anger => AngerBrow, Feeling.Joy => JoyBrow, Feeling.Worry => SadBrow, Feeling.Awe => AweBrow, Feeling.Doubt => DoubtBrow, _ => -1,
    };

    static int RestOf(Feeling f) => f switch
    {
        Feeling.Joy => Smile, Feeling.Anger or Feeling.Worry => Frown, Feeling.Awe => Gasp, _ => -1,
    };

    static int LidsOf(int brow) => brow is AngerBrow or JoyBrow or SadBrow or DoubtBrow ? brow + 1 : Blink;

    static int LipsOf(char c, Feeling f) => char.ToLowerInvariant(c) switch
    {
        'a' or 'à' or 'â' or 'h' or 'k' or 'g' => f == Feeling.Joy ? GleeA : f == Feeling.Anger ? RageA : WideA,
        'e' or 'é' or 'è' or 'ê' or 'i' or 'î' or 'y' or 's' or 'z' => f == Feeling.Joy ? GleeE : f == Feeling.Anger ? RageE : WideE,
        'o' or 'ô' or 'u' or 'ù' or 'û' or 'w' or 'q' => RoundO,
        'b' or 'm' or 'p' => -1,
        >= 'a' and <= 'ÿ' or 'œ' or >= '0' and <= '9' => Slight,
        _ => RestOf(f),
    };

    sealed class Acting
    {
        const double Pace = 27, Beat = 0.085, Hold = 5;
        string said = "";
        double clock, voice, beat, felt, gestured = 9, wink = 2.5, glance = 4, browMix = 1, mouthMix = 1, pause;
        int browFrom = -1, browTo = -1, mouthFrom = -1, mouthTo = -1, look = -1;
        Feeling feeling;
        Gesture gesture;
        Vector3 turn, aim;
        float lean;

        public Feeling Rest;
        public int Shown { get; private set; } = -1;
        public Vector3 Brow => new(browFrom, browTo, Ease(browMix));
        public Vector3 Mouth => new(mouthFrom, mouthTo, Ease(mouthMix));
        public Vector2 Lids { get; private set; }
        public Vector3 Turn => turn;
        public float Lean => lean;
        public float Breath { get; private set; }

        static float Ease(double t) => (float)(t * t * (3 - 2 * t));

        Feeling Now => felt > 0 ? feeling : Rest;

        public void Say(string text)
        {
            (said, voice, beat, pause, Shown) = (text, 0, 0, 0, 0);
            aim = Vector3.Zero;
        }

        public void Hush() => (said, Shown) = ("", -1);

        public void React(Feeling to, Gesture move) => (feeling, felt, gesture, gestured) = (to, Hold, move, 0);

        public void Freeze()
        {
            Hush();
            (browFrom, browTo, browMix) = (BrowOf(Now), BrowOf(Now), 1);
            (mouthFrom, mouthTo, mouthMix) = (RestOf(Now), RestOf(Now), 1);
            (Lids, turn, lean, Breath) = (Vector2.Zero, Vector3.Zero, 0, 0);
        }

        public void Step(double dt)
        {
            clock += dt;
            if (said.Length == 0) felt = Math.Max(0, felt - dt);
            gestured += dt;
            Talk(dt);
            Look(dt);
            Move(dt);
            Breath = (float)(Math.Sin(clock * 1.3) * 2.6);
        }

        void Talk(double dt)
        {
            var lips = RestOf(Now);
            var speed = 6.0;
            if (said.Length > 0)
            {
                if ((pause -= dt) <= 0) voice += dt * Pace;
                var i = (int)voice;
                Shown = Math.Min(i + 1, said.Length);
                if (i >= said.Length) Hush();
                else
                {
                    if (pause <= 0 && said[i] is '.' or ',' or ';' or ':' or '!' or '?' && i + 1 < said.Length && said[i + 1] == ' ')
                    {
                        pause = said[i] == ',' ? 0.12 : 0.25;
                        voice = i + 1;
                    }
                    if ((beat -= dt) <= 0)
                    {
                        beat = Beat;
                        lips = pause > 0 ? RestOf(Now) : LipsOf(said[i], Now);
                    }
                    else lips = mouthTo;
                    speed = 13;
                    if (GD.Randf() < dt * 1.6) aim = new Vector3((float)GD.RandRange(-0.07, 0.07), (float)GD.RandRange(-0.035, 0.05), (float)GD.RandRange(-0.025, 0.025));
                }
            }
            else if (aim != Vector3.Zero && look < 0) aim = Vector3.Zero;
            mouthMix = Math.Min(1, mouthMix + dt * speed);
            if (lips != mouthTo && mouthMix >= (said.Length > 0 ? 0.6 : 1)) (mouthFrom, mouthTo, mouthMix) = (mouthMix >= 0.6 ? mouthTo : mouthFrom, lips, 0);
        }

        void Look(double dt)
        {
            if ((glance -= dt) <= 0)
            {
                var idle = look < 0 && said.Length == 0 && Now == Feeling.Calm;
                look = idle ? GD.Randf() < 0.65f ? Aside : Down : -1;
                glance = idle ? GD.RandRange(0.7, 1.5) : GD.RandRange(3.0, 7.0);
                aim = look == Aside ? new Vector3(0.10f, 0, 0) : look == Down ? new Vector3(0.02f, 0.05f, 0) : Vector3.Zero;
            }
            if (Now != Feeling.Calm || said.Length > 0) look = -1;
            var brow = look >= 0 ? look : BrowOf(Now);
            browMix = Math.Min(1, browMix + dt * 5);
            if (brow != browTo && browMix >= 1) (browFrom, browTo, browMix) = (browTo, brow, 0);
            if ((wink -= dt) < -0.17) wink = GD.Randf() < 0.18f ? 0.12 : GD.RandRange(1.8, 5.2);
            Lids = new Vector2(LidsOf(browTo), wink < 0 ? (float)Math.Clamp(1.6 * Math.Sin(-wink / 0.17 * Math.PI), 0, 1) : 0);
        }

        void Move(double dt)
        {
            var fade = (float)Math.Clamp(1.25 - gestured, 0, 1);
            var held = felt > 0 ? 1f : 0f;
            var to = aim + new Vector3((float)(Math.Sin(clock * 0.43) * 0.022 + Math.Sin(clock * 1.07) * 0.008), (float)(Math.Sin(clock * 0.61) * 0.012), (float)(Math.Sin(clock * 0.37) * 0.010));
            var near = Now == Feeling.Anger ? 0.015f : 0f;
            switch (gesture)
            {
                case Gesture.Nod: to.Y += 0.13f * fade * (float)Math.Sin(gestured * 10.5); break;
                case Gesture.Shake: to.X += 0.15f * fade * (float)Math.Sin(gestured * 11.5); break;
                case Gesture.Tilt: to += new Vector3(0.05f, 0, 0.055f) * held; break;
                case Gesture.Lean: (to.Y, near) = (to.Y + 0.05f * held, near + 0.05f * held); break;
                case Gesture.Startle: (to.Y, near) = (to.Y - 0.09f * fade, near - 0.03f * fade); break;
            }
            var pull = 1 - (float)Math.Exp(-dt * (gestured < 1.3 ? 16 : 5));
            turn += (to - turn) * pull;
            lean += (near - lean) * (1 - (float)Math.Exp(-dt * 6));
        }
    }
}
