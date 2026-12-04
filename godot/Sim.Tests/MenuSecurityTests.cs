// The security pass on the menus' rework (2026-12-04): the load screen shows the latest save's map
// as it opens, and the home screen and the list of saves name every save. Each test proves a fix:
// a forged file no longer freezes them, nor leaves the home screen empty, nor fills them with text.
using System.Text.Json.Nodes;
using SandboxShip.Sim.Data;
using SandboxShip.Sim.Net;
using Xunit;

namespace SandboxShip.Sim.Tests;

public class MenuSecurityTests
{
    /// <summary>A campaign saved in a folder of its own, its file rewritten as `forge` says; the folder is gone after `check`.</summary>
    static void Written(Galaxy g, Func<JsonObject, string> forge, Action<string> check)
    {
        var root = Directory.CreateTempSubdirectory("menu-security").FullName;
        try
        {
            var dir = Path.Combine(root, "saves");
            var path = SaveSlots.PathOf(dir, SaveSlots.SaveAs(g, dir, "Sauvegarde")!);
            File.WriteAllText(path, forge(JsonNode.Parse(File.ReadAllText(path))!.AsObject()));
            check(path);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    static void Forged(Galaxy g, Action<JsonObject> change, Action<string> check) => Written(g, save =>
    {
        change(save);
        return save.ToJsonString();
    }, check);

    static Galaxy Small() => Galaxies.CreateGalaxy(Faction.Klaed, [Faction.Nairan], false, 3, GalaxyGen.GenerateLayout(3, 2, MapSize.Small));

    [Fact]
    public void A_save_with_more_sides_than_a_galaxy_holds_is_refused_before_its_promises_are_checked()
    {
        // Each promise was checked against every side: thousands of both froze the load for minutes.
        Forged(Small(), save =>
        {
            var factions = save["factions"]!.AsArray();
            var promises = save["promises"]!.AsArray();
            for (var i = 0; i < 2000; i++)
            {
                factions.Add(new JsonObject());
                promises.Add(new JsonObject { ["planet"] = 0, ["asker"] = 99, ["helper"] = 0 });
            }
        }, path => Assert.Null(GalaxySave.Load(path)));

        // The most a galaxy holds still loads: six seats (the Errants hold their planets without a side of their own).
        Slot[] six =
        [
            new(Faction.Klaed, Faction.Klaed), new(Faction.Nairan, Faction.Nairan, 0, Difficulty.Normal), new(Faction.Nautolan, Faction.Nautolan, 0, Difficulty.Normal),
            new(new Side(4), Faction.Klaed, 0, Difficulty.Normal), new(new Side(5), Faction.Nairan, 0, Difficulty.Normal), new(new Side(6), Faction.Nautolan, 0, Difficulty.Normal),
        ];
        var full = Galaxies.CreateGalaxy(six, 5, GalaxyGen.GenerateLayout(5, six.Length, MapSize.Immense));
        Assert.Equal(Lobby.MaxSeats, full.Factions.Count);
        Forged(full, _ => { }, path => Assert.Equal(full.Factions.Count, GalaxySave.Load(path)?.Factions.Count));
    }

    [Fact]
    public void The_list_of_saves_never_trips_on_a_side_without_a_race_nor_on_a_date_no_calendar_holds()
    {
        // A side the save has no faction for: its race was the number itself, which the list could not name.
        Forged(Small(), save => save["player"] = 9, path => Assert.Null(GalaxySave.Info(path)));

        // Year 292 million, or before 1970: the date the list writes stays one a calendar holds.
        foreach (var (written, read) in new[] { (long.MaxValue, Replays.SaneTime(long.MaxValue)), (-5L, 0L) })
        {
            Forged(Small(), save => save["savedAt"] = written, path =>
            {
                var info = GalaxySave.Info(path)!;
                Assert.Equal(read, info.SavedAt);
                Assert.True(DateTimeOffset.FromUnixTimeMilliseconds(info.SavedAt).ToLocalTime().Year is >= 1969 and < 10000);
            });
        }

        var w = BattleSaveTests.Battle(BattleMode.Standard, 2);
        var root = Directory.CreateTempSubdirectory("menu-security").FullName;
        try
        {
            var head = new BattleSaveHead(Faction.Klaed, BattleSaves.NewBattleId(), false, new BattleView(1, 2, 1, new Dictionary<int, int[]>()), "test", long.MaxValue, "Nom");
            using (var file = File.Create(Path.Combine(root, "loin" + BattleSaves.Extension))) BattleSaves.Write(file, w, head);
            var slot = Assert.Single(BattleSaves.List(root));
            Assert.Equal(Replays.SaneTime(long.MaxValue), slot.Info!.SavedAt);
            Assert.Equal(slot.Info.SavedAt, slot.SavedAt);
        }
        finally
        {
            Directory.Delete(root, true);
        }

        using var replay = new MemoryStream();
        Replays.Write(replay, new Replay
        {
            Options = new SkirmishOptions { Seed = 3, Size = MapSize.Small, Slots = [new Slot(Faction.Klaed, Faction.Klaed), new Slot(Faction.Nairan, Faction.Nairan, 0, Difficulty.Normal)] },
            Player = Faction.Klaed, Version = "1.0.0", Length = 120, SavedAt = long.MaxValue,
        });
        Assert.Equal(Replays.SaneTime(long.MaxValue), Replays.Read(new MemoryStream(replay.ToArray()), true).SavedAt);
    }

    [Fact]
    public void What_the_list_shows_of_a_save_is_no_longer_than_the_game_writes_it_and_a_huge_file_is_not_read()
    {
        var g = Small();
        for (var i = 0; i < 50; i++) g.Humans[new Side(10 + i)] = new string('B', 1000);
        Forged(g, save => save["name"] = new string('A', 10_000), path =>
        {
            var info = GalaxySave.Info(path)!;
            Assert.Equal(BattleSaves.MaxName, info.Name!.Length);
            Assert.True(info.Others.Length <= (Lobby.MaxSeats - 1) * (LobbyRoom.MaxName + 2), $"{info.Others.Length} letters");
        });

        // Past the weight a save may have, nothing is read: the list and the home screen read every save whole.
        Written(Small(), save => save.ToJsonString() + new string(' ', (int)GalaxySave.MaxBytes), path =>
        {
            Assert.Null(GalaxySave.Info(path));
            Assert.Null(GalaxySave.Load(path));
        });
    }
}
