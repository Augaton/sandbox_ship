// When the battle view leaves the ships' turrets out (Settings.Turrets), counting the medium and
// large ships on screen, those that carry them. Measured at 1920x1080 and the usual zoom: about 85
// in a campaign battle under the normal fleet cap, 150 to 190 under the high cap and in the measuring
// battle, 300 without a cap, where their 800 turrets cost a frame about 1 ms of the main thread.
// Game/scripts/Battle/BattleScreen.Draw.cs counts them; Game/scripts/Core/Settings.cs keeps the choice.
namespace SandboxShip.Sim;

public static class Crowd
{
    /// <summary>More ships than this on screen, and their turrets go.</summary>
    public const int Hide = 120;
    /// <summary>Fewer than this, and they come back: a crowd hovering about one line would make them flicker.</summary>
    public const int Show = 90;

    /// <summary>Whether the screen is crowded now, from the ships on it and whether it was crowded before.</summary>
    public static bool Dense(bool was, int ships) => was ? ships >= Show : ships > Hide;
}
