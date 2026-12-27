using System.Text.Json;
using Godot;
using SandboxShip.Sim.Net;

namespace SandboxShip.Network;

public static class ReturnKey
{
    sealed record Kept(string Game, string Key);

    static Kept? kept;
    static bool read;

    static string FilePath => ProjectSettings.GlobalizePath("user://return.json");

    public static string For(string game)
    {
        if (!read)
        {
            read = true;
            try
            {
                if (new FileInfo(FilePath) is { Exists: true, Length: < 4096 }) kept = JsonSerializer.Deserialize<Kept>(File.ReadAllText(FilePath));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
            {
                kept = null;
            }
        }
        return kept is { Key.Length: SeatKeys.Length } && kept.Game == game ? kept.Key : "";
    }

    public static void Keep(string game, string key)
    {
        if (key.Length != SeatKeys.Length) return;
        (kept, read) = (new Kept(game, key), true);
        try
        {
            File.WriteAllText(FilePath, JsonSerializer.Serialize(kept));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning(e.Message);
        }
    }
}
