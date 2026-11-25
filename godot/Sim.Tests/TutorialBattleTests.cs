// The guided first battle (TutorialBattle.cs, Game/scripts/Ui/Tutorial.cs) played through as its
// card asks: each command a step asks for is taken and teaches that step, in order, and the battle
// is won with what it gives. The view, the selection and the groups are the screen's own: checked
// in the game, step by step. A rule of this version only.
using SandboxShip.Sim.Data;
using Xunit;

namespace SandboxShip.Sim.Tests;

public class TutorialBattleTests
{
    static readonly Side Player = TutorialBattle.Race, Foe = TutorialBattle.Foe;

    static List<Entity> ShipsOf(World w, Side side) => [.. w.Entities.Where(e => e.Kind == EntityKind.Ship && e.Side == side && !e.Launched)];

    /// <summary>A command sent as the screen sends it: taken, and teaching what its step waits for.</summary>
    static void Do(World w, Command c, string step)
    {
        var r = Commands.Apply(w, Player, c);
        Assert.True(r.Ok, $"{step} : {r.Reason}");
        Assert.Equal(step, TutorialBattle.Taught(c));
    }

    [Fact]
    public void Its_battle_is_the_player_s_few_ships_against_a_station_nobody_plays()
    {
        var w = TutorialBattle.Create();
        Assert.Equal(TutorialBattle.Credits, w.Factions[Player].Credits);
        Assert.Null(w.Factions[Foe].AI);
        Assert.False(w.Fog);
        Assert.DoesNotContain(w.Entities, e => e.Type == "platform");
        Assert.Equal(6, ShipsOf(w, Player).Count);
        Assert.Empty(ShipsOf(w, Foe));
        Assert.NotNull(Worlds.StationOf(w, Foe));
    }

    [Fact]
    public void Every_step_its_card_asks_for_can_be_done_in_order_and_the_battle_won()
    {
        var w = TutorialBattle.Create();
        // As the screen does: the player's ships use their abilities by themselves, the default.
        Assert.True(Commands.Apply(w, Player, new Command.SetAutoAbilities(true)).Ok);
        var station = Worlds.StationOf(w, Player)!;
        var foe = Worlds.StationOf(w, Foe)!;
        var (dx, dy) = (foe.X - station.X, foe.Y - station.Y);
        var length = Worlds.Hypot(dx, dy);
        (double X, double Y) Ahead(double d) => (station.X + dx / length * d, station.Y + dy / length * d);
        int[] Fleet() => [.. ShipsOf(w, Player).Select(e => e.Id)];

        // 1 and 2, the view and the selection: the screen's. 3, a move to a free point.
        var free = Ahead(900);
        Do(w, new Command.Move(Fleet(), free.X, free.Y), "move");
        // 4, a mine on the asteroid field nearest the station.
        var field = w.Fields.Where(f => f.MineId is null).MinBy(f => Worlds.Hypot(f.X - station.X, f.Y - station.Y))!;
        Do(w, new Command.PlaceStructure(BuildableType.Mine, field.X, field.Y), "mine");
        // 5, a frigate, which waits in the reserve once built; 6, called in near the station.
        Do(w, new Command.EnqueueShip(ShipClass.Frigate), "frigate");
        Steps.Run(w, Ships.Defs[ShipClass.Frigate].BuildTime + 1);
        Assert.Contains(new ReserveShip(ShipClass.Frigate), w.Factions[Player].Reserve);
        var call = Ahead(450);
        Do(w, new Command.Deploy(ShipClass.Frigate, null, call.X, call.Y), "deploy");
        Steps.Run(w, Reserves.JumpTimeOf(ShipClass.Frigate) + 0.5);
        Assert.Equal(7, ShipsOf(w, Player).Count);
        // 7, an attack on the enemy station; 8, a stance; 9, an order after it; 10, a frigate's ability.
        Do(w, new Command.Attack(Fleet(), foe.Id), "attack");
        Do(w, new Command.SetStance(Fleet(), Stance.Aggressive), "stance");
        Do(w, new Command.Attack(Fleet(), foe.Id, Queued: true), "orders");
        var frigate = ShipsOf(w, Player).First(e => e.Cls == ShipClass.Frigate);
        Do(w, new Command.UseAbility(frigate.Id, frigate.Ability!.Id), "ability");
        // 11, a group: the screen's. 12, the victory, with what the tutorial gives and nothing more.
        for (var t = 0.0; t < 12 * 60 && w.Winner is null; t += Steps.Step) Steps.StepWorld(w);
        Assert.True(Worlds.Won(w, Player), $"pas gagnée en 12 min : station ennemie à {foe.Hull:0} de coque, {ShipsOf(w, Player).Count} vaisseaux");
    }

    [Fact]
    public void Commands_that_teach_nothing_complete_no_step()
    {
        Assert.Null(TutorialBattle.Taught(new Command.Stop([1])));
        Assert.Null(TutorialBattle.Taught(new Command.EnqueueShip(ShipClass.Scout)));
        Assert.Null(TutorialBattle.Taught(new Command.PlaceStructure(BuildableType.Platform, 0, 0)));
        Assert.Equal("orders", TutorialBattle.Taught(new Command.Move([1], 0, 0, Queued: true)));
        Assert.Equal("attack", TutorialBattle.Taught(new Command.Move([1], 0, 0, AttackMove: true)));
        // The stances and the orders are two steps.
        Assert.Equal("stance", TutorialBattle.Taught(new Command.SetStance([1], Stance.Passive)));
        Assert.Equal("orders", TutorialBattle.Taught(new Command.Patrol([1], [new Point(0, 0)])));
        Assert.Equal("orders", TutorialBattle.Taught(new Command.Guard([1], 2)));
    }

    [Fact]
    public void The_ability_key_does_its_step_while_the_ability_recharges()
    {
        var w = TutorialBattle.Create();
        Assert.True(Commands.Apply(w, Player, new Command.SetAutoAbilities(true)).Ok);
        var frigate = ShipsOf(w, Player).First(e => e.Cls == ShipClass.Frigate);
        // Gone off already, as it does by itself in a fight: the command the key would send is refused.
        Do(w, new Command.UseAbility(frigate.Id, frigate.Ability!.Id), "ability");
        Steps.Run(w, 1);
        Assert.True(frigate.Ability.Cooldown > 0);
        Assert.False(Commands.Apply(w, Player, new Command.UseAbility(frigate.Id, frigate.Ability.Id)).Ok);
        // The key pressed with it selected is the right move all the same.
        Assert.Equal("ability", TutorialBattle.TaughtByKey([frigate]));
        Assert.Equal("ability", TutorialBattle.TaughtByKey(ShipsOf(w, Player)));
        // Nothing selected, or nothing with an ability (the station): nothing learnt.
        Assert.Null(TutorialBattle.TaughtByKey([]));
        var station = Worlds.StationOf(w, Player)!;
        Assert.Empty(station.Abilities);
        Assert.Null(TutorialBattle.TaughtByKey([station]));
    }
}
