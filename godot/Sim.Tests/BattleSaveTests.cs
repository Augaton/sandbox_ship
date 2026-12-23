// Battle saves, a feature of this version only: a battle saved in the middle and read back plays
// on exactly as the one left running would, AIs, research, reserve, modes, fog, veterans and the
// random generator included.
using SandboxShip.Sim.Data;
using Xunit;
using Xunit.Abstractions;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Sim.Tests;

public class BattleSaveTests(ITestOutputHelper output)
{
    static readonly Side Player = Faction.Klaed;

    /// <summary>A battle of `mode` where every side plays on the AI, the player's too, so that a lot happens.</summary>
    internal static World Battle(BattleMode mode, int seed, MapSize size = MapSize.Small, TerrainDensity terrain = TerrainDensity.Light)
    {
        var o = new SkirmishOptions
        {
            Mode = mode, Seed = seed, Size = size, Raid = mode is BattleMode.Standard or BattleMode.Regicide, AssaultMinutes = 6, ZoneTarget = 100, Terrain = terrain,
            Slots = mode switch
            {
                BattleMode.Assault => [new(Faction.Klaed, Faction.Klaed, Assault.Defenders, Difficulty.Normal), new(Faction.Nairan, Faction.Nairan, Assault.Attackers, Difficulty.Hard)],
                BattleMode.Survival => [new(Faction.Klaed, Faction.Klaed, 1, Difficulty.Normal), new(Faction.Nautolan, Faction.Nautolan, 1, Difficulty.Hard)],
                BattleMode.Standard => [new(Faction.Klaed, Faction.Klaed, 0, Difficulty.Normal, Personality: Personality.Technological), new(Faction.Nairan, Faction.Nairan, 0, Difficulty.Normal, Personality: Personality.Aggressive), new(Faction.Nautolan, Faction.Nautolan, 0, Difficulty.Hard)],
                _ => [new(Faction.Klaed, Faction.Klaed, 0, Difficulty.Normal), new(Faction.Nairan, Faction.Nairan, 0, Difficulty.Hard)],
            },
        };
        var w = Scenario.CreateSkirmish(o);
        Assert.True(Replays.Record(w));
        return w;
    }

    static void Run(World w, double seconds)
    {
        var steps = (int)Math.Round(seconds / Steps.Step);
        for (var i = 0; i < steps; i++)
        {
            Steps.StepWorld(w);
            w.Events.Clear();
        }
    }

    /// <summary>
    /// The strong test: N seconds played, the battle written and read back, then M more seconds on
    /// the original and on the copy: both come to the very same state, byte for byte.
    /// </summary>
    [Theory]
    [InlineData(BattleMode.Standard, 3, 420, 120)]
    [InlineData(BattleMode.Survival, 4, 330, 90)]
    [InlineData(BattleMode.Zones, 5, 300, 90)]
    [InlineData(BattleMode.Assault, 6, 240, 90)]
    [InlineData(BattleMode.Regicide, 7, 300, 90)]
    public void A_battle_read_back_plays_on_exactly_as_the_one_left_running(BattleMode mode, int seed, double before, double after)
    {
        var w = Battle(mode, seed);
        Run(w, before);
        // What the save must carry, there to be carried: a veteran, a ship in hyperspace. Any side's ship: what each AI
        // has afloat at a given time shifts with every change to how it builds.
        var ship = w.Entities.First(e => e.Kind == EntityKind.Ship && !e.Launched);
        Veterans.Promote(w, ship, 2, news: false);
        var bytes = StateWire.Write(w);
        var copy = StateWire.Read<World>(bytes);
        Assert.Equal(bytes, StateWire.Write(copy));
        Assert.Null(Diff(w, copy));
        Run(w, after);
        Run(copy, after);
        Assert.Null(Diff(w, copy));
        Assert.Equal(Replays.Digest(w), Replays.Digest(copy));
    }

    static readonly BattleView View = new(1234.5, 987.25, 0.75, new Dictionary<int, int[]> { [1] = [5, 6, 7], [4] = [12] });

    static byte[] File(World w, string name = "", string battle = "0123456789abcdef", long savedAt = 1_800_000_000_000, bool sandbox = false)
    {
        using var ms = new MemoryStream();
        BattleSaves.Write(ms, w, new BattleSaveHead(Player, battle, sandbox, View, "test", savedAt, name));
        return ms.ToArray();
    }

    [Fact]
    public void A_save_file_holds_its_head_its_view_and_the_battle_as_it_stood()
    {
        var w = Battle(BattleMode.Zones, 11);
        Run(w, 150);
        var bytes = File(w, "Avant l'assaut");
        var info = BattleSaves.ReadInfo(new MemoryStream(bytes));
        Assert.Equal(("test", 1_800_000_000_000L, "Avant l'assaut", "0123456789abcdef", Player, false), (info.Version, info.SavedAt, info.Name, info.Battle, info.Player, info.Sandbox));
        Assert.Equal((BattleMode.Zones, 11, MapSize.Small), (info.Options.Mode, info.Options.Seed, info.Options.Size));
        Assert.Equal(w.Origin!.Slots, info.Options.Slots);
        Assert.Equal(w.Time, info.Seconds);
        var save = BattleSaves.Read(new MemoryStream(bytes));
        Assert.Null(Diff(w, save.World));
        Assert.Equal((View.X, View.Y, View.Zoom), (save.View.X, save.View.Y, save.View.Zoom));
        Assert.Equal(View.Groups[1], save.View.Groups[1]);
        Assert.Equal(View.Groups[4], save.View.Groups[4]);
        // Read back, the battle goes on as the one left running.
        Run(w, 30);
        Run(save.World, 30);
        Assert.Null(Diff(w, save.World));
    }

    [Fact]
    public void The_sandbox_saves_too_with_what_its_tools_made()
    {
        var w = Scenario.CreateSkirmish(new SkirmishOptions { Seed = 21, Size = MapSize.Small, Credits = 50000, Fog = false, Slots = [new(Faction.Klaed, Faction.Klaed), new(Faction.Nairan, Faction.Nairan)] });
        w.SandboxTools = true;
        Assert.True(Replays.Record(w));
        Assert.True(Commands.Apply(w, Player, new Command.Spawn(Faction.Nairan, "dreadnought", 1500, 1500, 0)).Ok);
        Assert.True(Commands.Apply(w, Player, new Command.SetAI(Faction.Nairan, Difficulty.Hard)).Ok);
        Run(w, 20);
        var save = BattleSaves.Read(new MemoryStream(File(w, sandbox: true)));
        Assert.True(save.Info.Sandbox && save.World.SandboxTools);
        Run(w, 20);
        Run(save.World, 20);
        Assert.Null(Diff(w, save.World));
    }

    /// <summary>
    /// The battle's replay goes on in the saved one: its commands from the very start are in the save,
    /// and the battle read back, played on with more commands, is the one its replay plays again.
    /// </summary>
    [Fact]
    public void The_replay_being_recorded_goes_on_in_the_battle_read_back()
    {
        var w = Battle(BattleMode.Standard, 8);
        Assert.True(Commands.Apply(w, Player, new Command.EnqueueShip(ShipClass.Frigate, 2)).Ok);
        Run(w, 60);
        var save = BattleSaves.Read(new MemoryStream(File(w))).World;
        Assert.Single(save.Log!.Commands);
        var ships = save.Entities.Where(e => e.Side == Player && e.Kind == EntityKind.Ship).Select(e => e.Id).ToArray();
        Assert.True(Commands.Apply(save, Player, new Command.Move(ships, save.Width / 2, save.Height / 2, true)).Ok);
        Run(save, 60);
        var replay = Replays.Of(save, Player, "test", 1)!;
        Assert.Equal(2, replay.Commands.Count);
        var player = new ReplayPlayer(replay);
        player.SkipTo(long.MaxValue);
        Assert.True(player.Faithful);
    }

    [Fact]
    public void A_damaged_cut_or_stranger_file_is_refused_with_the_reason()
    {
        var w = Battle(BattleMode.Standard, 9);
        Run(w, 30);
        var bytes = File(w);
        string Refusal(byte[] b)
        {
            var e = Record.Exception(() => BattleSaves.Read(new MemoryStream(b)));
            Assert.True(e is InvalidDataException or EndOfStreamException, e?.ToString());
            return e is InvalidDataException ? e.Message : BattleSaves.Damaged;
        }
        // A byte changed in the packed world: its digest no longer matches.
        var flipped = (byte[])bytes.Clone();
        flipped[^100] ^= 0x10;
        Assert.Equal(BattleSaves.Damaged, Refusal(flipped));
        Assert.Equal(BattleSaves.Damaged, Refusal(bytes[..^1]));
        Assert.Equal(BattleSaves.NotASave, Refusal([1, 2, 3, 4, 5, 6, 7, 8, 9, 10]));
        var other = (byte[])bytes.Clone();
        other[4]++;
        Assert.Equal(BattleSaves.OtherVersion, Refusal(other));
        Assert.Throws<InvalidDataException>(() => BattleSaves.ReadInfo(new MemoryStream(other)));
    }

    [Fact]
    public void A_save_with_more_terrain_than_any_map_has_is_refused()
    {
        // Every shot is checked against each well every step: a forged save with thousands of
        // pieces would hold the game in its trial steps.
        var w = Battle(BattleMode.Standard, 9);
        w.Terrain.Clear();
        for (var i = 0; i < Terrains.MaxPieces; i++)
            w.Terrain.Add(new TerrainPatch(i + 1, TerrainKind.Well, 500 + i % 16 * 10, 500 + i / 16 * 10, 50));
        BattleSaves.Read(new MemoryStream(File(w)));
        w.Terrain.Add(new TerrainPatch(Terrains.MaxPieces + 1, TerrainKind.Well, 500, 500, 50));
        var e = Record.Exception(() => BattleSaves.Read(new MemoryStream(File(w))));
        Assert.Equal(BattleSaves.Damaged, Assert.IsType<InvalidDataException>(e).Message);
    }

    [Fact]
    public void A_save_with_a_level_out_of_the_tables_or_a_shell_bursting_off_the_map_is_refused()
    {
        void Refused(World w)
        {
            var e = Record.Exception(() => BattleSaves.Read(new MemoryStream(File(w))));
            Assert.Equal(BattleSaves.Damaged, Assert.IsType<InvalidDataException>(e).Message);
        }
        // A level indexes the tables of levels: a platform at level 0 got through its trial second,
        // then brought down its panel, its next level's card and its upgrade order (tiers[-1]).
        var w = Battle(BattleMode.Standard, 9);
        var station = StationOf(w, Player)!;
        var platform = SpawnStructure(w, Player, BuildableType.Platform, station.X + 400, station.Y);
        BattleSaves.Read(new MemoryStream(File(w)));
        foreach (var (e, level) in new[] { (platform, 0), (platform, -3), (platform, 99), (station, 0), (station, Data.Station.Levels.Count + 1) })
        {
            var was = e.Level;
            e.Level = level;
            Refused(w);
            e.Level = was;
        }
        var ship = SpawnShip(w, Player, ShipClass.Frigate, station.X + 600, station.Y);
        ship.Level = 2;
        Refused(w);
        ship.Level = 0;
        // A shell fired at a spot bursts there: on the map, of a blast that is a number.
        var shell = new Projectile { Id = w.NextId++, Side = Player, Kind = WeaponKind.Bullet, From = ship.Id, X = ship.X, Y = ship.Y, Vx = 380, Speed = 380, Ttl = 2, Blast = Combat.ShellBlast, Gx = double.NaN, Gy = ship.Y };
        w.Projectiles.Add(shell);
        Refused(w);
        shell.Gx = ship.X + 760;
        shell.Blast = double.PositiveInfinity;
        Refused(w);
        shell.Blast = Combat.ShellBlast;
        BattleSaves.Read(new MemoryStream(File(w)));
    }

    [Fact]
    public void A_save_with_an_ability_or_an_effect_of_no_seconds_left_is_refused()
    {
        void Refused(World w)
        {
            var e = Record.Exception(() => BattleSaves.Read(new MemoryStream(File(w))));
            Assert.Equal(BattleSaves.Damaged, Assert.IsType<InvalidDataException>(e).Message);
        }
        // The view draws a running ability's look, and a stun's or a rust's, from their seconds left.
        var w = Battle(BattleMode.Standard, 9);
        var station = StationOf(w, Player)!;
        var ship = SpawnShip(w, Player, ShipClass.Frigate, station.X + 600, station.Y);
        var ability = new AbilityState(AbilityId.Sprint);
        ship.Abilities = [ability];
        BattleSaves.Read(new MemoryStream(File(w)));
        foreach (var bad in new[] { double.NaN, double.PositiveInfinity, -1 })
        {
            ability.Active = bad;
            Refused(w);
            ability.Active = 0;
            ability.Cooldown = bad;
            Refused(w);
            ability.Cooldown = 0;
            ship.Effects.Stunned = bad;
            Refused(w);
            ship.Effects.Stunned = 0;
            ship.Effects.Corroded = bad;
            Refused(w);
            ship.Effects.Corroded = 0;
            ship.Effects.Jammed = bad;
            Refused(w);
            ship.Effects.Jammed = 0;
        }
        (ability.Active, ship.Effects.Marked) = (2, 3);
        BattleSaves.Read(new MemoryStream(File(w)));
    }

    [Fact]
    public void A_save_with_a_hull_bonus_that_is_no_share_is_refused()
    {
        var w = Battle(BattleMode.Standard, 9);
        BattleSaves.Read(new MemoryStream(File(w)));
        // Every ship built after the load is born with it: not a number, or under nothing, or past a whole hull more.
        foreach (var bad in new[] { double.NaN, double.PositiveInfinity, -2, 1e300 })
        {
            w.Factions[Player].HullBonus = bad;
            var e = Record.Exception(() => BattleSaves.Read(new MemoryStream(File(w))));
            Assert.Equal(BattleSaves.Damaged, Assert.IsType<InvalidDataException>(e).Message);
        }
        w.Factions[Player].HullBonus = Galaxies.AlloysHull;
        BattleSaves.Read(new MemoryStream(File(w)));
    }

    [Fact]
    public void A_save_with_an_order_off_the_map_or_a_queue_of_no_number_is_refused()
    {
        void Refused(World w)
        {
            var e = Record.Exception(() => BattleSaves.Read(new MemoryStream(File(w))));
            Assert.Equal(BattleSaves.Damaged, Assert.IsType<InvalidDataException>(e).Message);
        }
        var w = Battle(BattleMode.Standard, 9);
        var station = StationOf(w, Player)!;
        var ship = SpawnShip(w, Player, ShipClass.Frigate, station.X + 600, station.Y);
        // Where a ship is ordered, along its patrol and in the orders queued after it: on the map.
        foreach (var order in new[] { Order.Bombard(double.NaN, 100), new Order(OrderType.Move, 1e12, 100), Order.Patrol([new Point(100, 100), new Point(double.PositiveInfinity, 5)]) })
        {
            ship.Order = order;
            Refused(w);
        }
        ship.Order = null;
        ship.Queue = [new Order(OrderType.Move, 100, double.NaN)];
        Refused(w);
        ship.Queue = null;
        var f = w.Factions[Player];
        var rally = (f.RallyX, f.RallyY);
        f.RallyX = double.NaN;
        Refused(w);
        (f.RallyX, f.RallyY) = rally;
        // A queue's seconds and credits: the view draws a site's progress from them, a refund adds them up.
        var work = new QueueItem { Kind = QueueKind.Upgrade, Remaining = -1e30, Total = 60, Cost = 1000 };
        f.BuildQueue.Add(work);
        Refused(w);
        (work.Remaining, work.Cost) = (30, double.NaN);
        Refused(w);
        f.BuildQueue.Remove(work);
        var research = f.Researching;
        f.Researching = new ResearchJob { Tech = TechId.Weapons, Remaining = double.PositiveInfinity, Total = 30, Cost = 100 };
        Refused(w);
        f.Researching = research;
        BattleSaves.Read(new MemoryStream(File(w)));
    }

    /// <summary>A world's bytes taken apart: its table (each type's name and fields, name and type), then the values.</summary>
    static (List<(string Type, List<(string Name, string Type)> Fields)> Table, byte[] Values) Apart(byte[] raw)
    {
        var r = new BinaryReader(new MemoryStream(raw));
        var table = new List<(string, List<(string, string)>)>();
        for (var n = r.Read7BitEncodedInt(); n > 0; n--)
        {
            var type = r.ReadString();
            var fields = new List<(string, string)>();
            for (var f = r.Read7BitEncodedInt(); f > 0; f--) fields.Add((r.ReadString(), r.ReadString()));
            table.Add((type, fields));
        }
        return (table, raw[(int)r.BaseStream.Position..]);
    }

    /// <summary>The bytes again, from a copy of the table changed as `change` says, and the values given.</summary>
    static byte[] Together(List<(string Type, List<(string Name, string Type)> Fields)> table, Action<Dictionary<string, List<(string Name, string Type)>>> change, byte[] values)
    {
        var copy = table.Select(t => (t.Type, Fields: t.Fields.ToList())).ToList();
        change(copy.ToDictionary(t => t.Type, t => t.Fields));
        using var ms = new MemoryStream();
        using (var bw = new BinaryWriter(ms, System.Text.Encoding.UTF8, true))
        {
            bw.Write7BitEncodedInt(copy.Count);
            foreach (var (type, fields) in copy)
            {
                bw.Write(type);
                bw.Write7BitEncodedInt(fields.Count);
                foreach (var (name, of) in fields)
                {
                    bw.Write(name);
                    bw.Write(of);
                }
            }
            bw.Write(values);
        }
        return ms.ToArray();
    }

    /// <summary>A field of a type in a table, renamed or retyped.</summary>
    static void Rename(List<(string Name, string Type)> fields, string name, string? to = null, string? type = null)
    {
        var i = fields.FindIndex(f => f.Name == name);
        Assert.True(i >= 0, name);
        fields[i] = (to ?? name, type ?? fields[i].Type);
    }

    /// <summary>A save of `w` whose world's bytes are `raw`, sealed with a digest that matches, read back as the game reads a file.</summary>
    static BattleSave ReadSealed(World w, byte[] raw)
    {
        using var file = new MemoryStream();
        BattleSaves.Write(file, w, new BattleSaveHead(Player, "0123456789abcdef", false, new BattleView(0, 0, 1, new Dictionary<int, int[]>()), "test", 1));
        var bytes = file.ToArray();
        var stream = new MemoryStream(bytes);
        BattleSaves.ReadInfo(stream);
        using var packed = new MemoryStream();
        using (var z = new System.IO.Compression.BrotliStream(packed, System.IO.Compression.CompressionLevel.Fastest, true)) z.Write(raw);
        using var sealedFile = new MemoryStream();
        using (var bw = new BinaryWriter(sealedFile, System.Text.Encoding.UTF8, true))
        {
            bw.Write(bytes.AsSpan(0, (int)stream.Position));
            bw.Write7BitEncodedInt(raw.Length);
            bw.Write(System.Security.Cryptography.SHA256.HashData(raw));
            bw.Write7BitEncodedInt((int)packed.Length);
            bw.Write(packed.ToArray());
        }
        sealedFile.Position = 0;
        return BattleSaves.Read(sealedFile);
    }

    [Fact]
    public void A_save_of_a_version_with_a_field_less_or_more_reads_and_one_with_a_field_retyped_is_refused()
    {
        const string world = "SandboxShip.Sim.World", entity = "SandboxShip.Sim.Entity";
        var w = Battle(BattleMode.Standard, 9);
        Run(w, 90);
        // The world comes first in the table and in the values: its last field's value ends the bytes. No history: a null, one byte.
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
        Assert.Equal(nameof(World.History), typeof(World).GetFields(flags).MaxBy(f => f.MetadataToken)!.Name);
        w.History = null;
        var (table, values) = Apart(StateWire.Write(w));
        Assert.Equal((world, ("History", "SandboxShip.Sim.BattleHistory")), (table[0].Type, table[0].Fields[^1]));
        Assert.Equal(0, values[^1]);
        // Saved by a version without the history: neither in the table nor in the values. It is what a new world has.
        var read = ReadSealed(w, Together(table, t => t[world].RemoveAt(t[world].Count - 1), values[..^1])).World;
        Assert.NotNull(read.History);
        w.History = read.History;
        Assert.Null(Diff(w, read));
        w.History = null;
        // Saved by a version with a field since gone: read as the table types it, and dropped.
        read = ReadSealed(w, Together(table, t => t[world].Add(("Fanfare", "System.Double")), [.. values, .. BitConverter.GetBytes(2.5)])).World;
        Assert.Null(Diff(w, read));
        // Renamed, both at once: the old name dropped, the new one as an entity is made; the battle plays on.
        Assert.Contains(w.Entities, e => e.ShieldRegen > 0);
        read = ReadSealed(w, Together(table, t => Rename(t[entity], nameof(Entity.ShieldRegen), to: "ShieldRecharge"), values)).World;
        Assert.All(read.Entities, e => Assert.Equal(0, e.ShieldRegen));
        Run(read, 10);
        // Saved before elite doctrines (the field under another name, dropped): every ship reads without one, and plays on.
        var elite = w.Entities.First(e => e.Kind == EntityKind.Ship && e.Hero is null && EliteDoctrines.Of(e.Cls) is not null);
        Veterans.Promote(w, elite, Veterans.MaxRank, news: false);
        Veterans.Doctrine(w, elite, EliteDoctrines.Of(elite.Cls)!.Value.Offense);
        (table, values) = Apart(StateWire.Write(w));
        read = ReadSealed(w, Together(table, t => Rename(t[entity], nameof(Entity.Doctrine), to: "Bygone"), values)).World;
        Assert.All(read.Entities, e => Assert.Equal(EliteDoctrine.None, e.Doctrine));
        Run(read, 10);
        // Retyped: refused, saying which field, rather than read into it.
        var e = Assert.Throws<InvalidDataException>(() => ReadSealed(w, Together(table, t => Rename(t[entity], nameof(Entity.ShieldRegen), type: "System.Single"), values)));
        Assert.Equal("Sauvegarde d'une autre version du jeu : le champ SandboxShip.Sim.Entity.ShieldRegen a changé de type.", e.Message);
        // And the save as written reads as before, to the byte.
        var raw = StateWire.Write(w);
        Assert.Equal(raw, StateWire.Write(ReadSealed(w, raw).World));
    }

    [Fact]
    public void A_save_keeps_pods_and_rescued_crews_and_one_from_before_them_reads_without()
    {
        const string faction = "SandboxShip.Sim.FactionState", entity = "SandboxShip.Sim.Entity";
        var w = Battle(BattleMode.Standard, 9);
        Run(w, 30);
        w.History = null;
        // An elite of the player's shot down far from home, its pod on its way; a crew already rescued.
        var elite = SpawnShip(w, Player, ShipClass.Battlecruiser, w.Width / 2, w.Height / 2);
        Veterans.Promote(w, elite, Veterans.MaxRank, news: false);
        elite.Hull = 0;
        Run(w, 1);
        w.Factions[Player].Crews.Add(ShipClass.Frigate, Rescues.CrewRank);
        var pod = w.Entities.Single(e => e.Pod);
        var read = ReadSealed(w, StateWire.Write(w)).World;
        Assert.Null(Diff(w, read));
        Assert.Equal(ShipClass.Battlecruiser, read.Entities.Get(pod.Id)!.Crew);
        Assert.Equal(1, read.Factions[Player].Crews.Of(ShipClass.Frigate, Rescues.CrewRank));
        // Saved before rescued crews (the fields under other names, dropped): no crew waits, and the battle plays on.
        var (table, values) = Apart(StateWire.Write(w));
        read = ReadSealed(w, Together(table, t =>
        {
            Rename(t[faction], nameof(FactionState.Crews), to: "Bygone");
            Rename(t[entity], nameof(Entity.Crew), to: "Bygone");
        }, values)).World;
        Assert.All(read.Factions.Values, f => Assert.Empty(f.Crews));
        Run(read, 10);
    }

    [Fact]
    public void A_save_keeps_a_bombardment_and_its_shells_in_flight_and_one_from_before_them_reads_without()
    {
        const string projectile = "SandboxShip.Sim.Projectile";
        var w = Battle(BattleMode.Standard, 9);
        Run(w, 30);
        w.History = null;
        // A siege gun of the player's shelling a spot, a shell on its way.
        var gun = SpawnShip(w, Player, ShipClass.Artillery, w.Width / 2, w.Height / 2);
        gun.Weapons[0].Cooldown = 0;
        Assert.True(Commands.Apply(w, Player, new Command.Bombard([gun.Id], gun.X + 900, gun.Y)).Ok);
        Run(w, 1);
        var shell = Assert.Single(w.Projectiles, p => p.Blast > 0);
        var read = ReadSealed(w, StateWire.Write(w)).World;
        Assert.Null(Diff(w, read));
        Assert.Equal(OrderType.Bombard, read.Entities.Get(gun.Id)!.Order?.Type);
        Assert.Equal(shell.Blast, read.Projectiles.Single(p => p.Id == shell.Id).Blast);
        // It plays on as the battle left running.
        var copy = ReadSealed(w, StateWire.Write(w)).World;
        Run(w, 8);
        Run(copy, 8);
        Assert.Equal(Replays.Digest(w), Replays.Digest(copy));
        // Saved before shells fired at a spot (the fields under other names, dropped): a plain shot, the battle plays on.
        var (table, values) = Apart(StateWire.Write(read));
        var old = ReadSealed(read, Together(table, t =>
        {
            Rename(t[projectile], nameof(Projectile.Blast), to: "Bygone1");
            Rename(t[projectile], nameof(Projectile.Gx), to: "Bygone2");
            Rename(t[projectile], nameof(Projectile.Gy), to: "Bygone3");
        }, values)).World;
        Assert.All(old.Projectiles, p => Assert.Equal(0, p.Blast));
        Run(old, 10);
    }

    [Fact]
    public void A_table_forged_to_lack_every_field_makes_no_more_than_its_bytes_allow()
    {
        // Entities the table gives no field: each one byte of the file, which its constructor would make whole.
        const int count = 200_000;
        using var ms = new MemoryStream();
        using (var bw = new BinaryWriter(ms, System.Text.Encoding.UTF8, true))
        {
            bw.Write7BitEncodedInt(2);
            bw.Write("List<SandboxShip.Sim.Entity>");
            bw.Write7BitEncodedInt(0);
            bw.Write("SandboxShip.Sim.Entity");
            bw.Write7BitEncodedInt(0);
            // A new list (the table's first type), then as many new entities (its second).
            bw.Write7BitEncodedInt(1 << 1 | 1);
            bw.Write7BitEncodedInt(count);
            for (var i = 0; i < count; i++) bw.Write7BitEncodedInt(2 << 1 | 1);
        }
        var raw = ms.ToArray();
        var allocated = GC.GetAllocatedBytesForCurrentThread();
        var e = Assert.Throws<InvalidDataException>(() => StateWire.Read<List<Entity>>(raw));
        Assert.Contains("trop d'objets à construire", e.Message);
        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - allocated, 0, 80L * raw.Length + (8 << 20));
    }

    /// <summary>The bytes of a list of sides, a side as `fields` gives it in the table: `count` items, then `items`.</summary>
    static byte[] Sides((string Name, string Type)[] fields, int count, byte[] items)
    {
        using var ms = new MemoryStream();
        using (var bw = new BinaryWriter(ms, System.Text.Encoding.UTF8, true))
        {
            bw.Write7BitEncodedInt(2);
            bw.Write("List<SandboxShip.Sim.Side>");
            bw.Write7BitEncodedInt(0);
            bw.Write("SandboxShip.Sim.Side");
            bw.Write7BitEncodedInt(fields.Length);
            foreach (var (name, type) in fields)
            {
                bw.Write(name);
                bw.Write(type);
            }
            bw.Write7BitEncodedInt(1 << 1 | 1);
            bw.Write7BitEncodedInt(count);
            bw.Write(items);
        }
        return ms.ToArray();
    }

    [Fact]
    public void A_struct_the_table_makes_hold_itself_or_read_from_no_byte_is_refused()
    {
        const string side = "SandboxShip.Sim.Side", id = "<Id>k__BackingField";
        // A save whose sides hold one more side, a field since gone, and nothing else: the reading
        // went down into each side, no byte read, until the stack overflowed, which ended the game
        // whatever caught what. A file of a few kilobytes did it.
        var w = Battle(BattleMode.Standard, 9);
        Run(w, 30);
        var (table, values) = Apart(StateWire.Write(w));
        var e = Assert.Throws<InvalidDataException>(() => ReadSealed(w, Together(table, t =>
        {
            t[side].Clear();
            t[side].Add(("Again", side));
        }, values)));
        Assert.Contains("trop imbriqués", e.Message);
        // As written, a side reads as its number.
        Assert.Equal([new Side(3)], StateWire.Read<List<Side>>(Sides([(id, "System.Int32")], 1, [6])));
        // A side holding its nullable: a byte each time, and some hundreds of kilobytes overflowed the stack as well.
        var chain = Enumerable.Repeat(new byte[] { 0, 1 }, 200_000).SelectMany(b => b).ToArray();
        e = Assert.Throws<InvalidDataException>(() => StateWire.Read<List<Side>>(Sides([(id, "System.Int32"), ("Again", $"Nullable<{side}>")], 1, chain)));
        Assert.Contains("trop imbriqués", e.Message);
        // A side the table gives no field, read from no byte: a count as long as what is left made
        // as many from nothing, and list after list of them, 8 Kio made 225 Mio.
        e = Assert.Throws<InvalidDataException>(() => StateWire.Read<List<Side>>(Sides([], 1000, new byte[1000])));
        Assert.Contains("sans champ", e.Message);
    }

    [Fact]
    public void A_collection_takes_no_more_room_than_its_bytes_allow_whatever_its_items()
    {
        // A struct of 8 Kio, doubles four by four five deep, as a field since gone may be typed:
        // each item of the list its nullable, none, read from one byte. A file of 40 Kio made
        // 165 Mio of them, one of a few megabytes all the memory there is.
        var big = "System.Double";
        for (var i = 0; i < 5; i++) big = $"ValueTuple`4<{big},{big},{big},{big}>";
        byte[] Nones(int count)
        {
            using var ms = new MemoryStream();
            using (var bw = new BinaryWriter(ms, System.Text.Encoding.UTF8, true))
            {
                bw.Write7BitEncodedInt(1);
                bw.Write($"List<Nullable<{big}>>");
                bw.Write7BitEncodedInt(0);
                bw.Write7BitEncodedInt(1 << 1 | 1);
                bw.Write7BitEncodedInt(count);
                bw.Write(new byte[count]);
            }
            return ms.ToArray();
        }
        var raw = Nones(20_000);
        var allocated = GC.GetAllocatedBytesForCurrentThread();
        var e = Assert.Throws<InvalidDataException>(() => StateWire.Read<object>(raw));
        Assert.Contains("collections trop grandes", e.Message);
        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - allocated, 0, 80L * raw.Length + (8 << 20));
        // As many as its bytes pay for, it reads: a battle's collections take some 0.3 times its bytes (0.16 to 0.35, 2026-11-25).
        Assert.Equal(100, ((System.Collections.IList)StateWire.Read<object>(Nones(100))).Count);
    }

    [Fact]
    public void A_field_the_save_lacks_keeps_the_value_its_object_is_made_with_and_one_the_game_lacks_is_dropped()
    {
        const string own = "SandboxShip.Sim.DiploEntry", side = "SandboxShip.Sim.Side";
        var entry = new DiploEntry { Time = 12, Kind = ChronicleKind.Signed, Deal = DealKind.Truce, A = Faction.Nairan, B = Faction.Nautolan, Amount = 300, Extra = 4 };
        var (table, values) = Apart(StateWire.Write(entry));
        DiploEntry Read(Action<Dictionary<string, List<(string Name, string Type)>>> change, byte[] bytes) => StateWire.Read<DiploEntry>(Together(table, change, bytes));
        static (double, ChronicleKind, DealKind, Side, Side, Side?, double) Rest(DiploEntry d) => (d.Time, d.Kind, d.Deal, d.A, d.B, d.By, d.Amount);
        // Its last field, 4 written as one byte: a save of before it has the initial value, not zero.
        Assert.Equal(("Extra", "System.Int32"), table.Single(t => t.Type == own).Fields[^1]);
        Assert.Equal(8, values[^1]);
        var older = Read(t => t[own].RemoveAt(t[own].Count - 1), values[..^1]);
        Assert.Equal(-1, older.Extra);
        Assert.Equal(Rest(entry), Rest(older));
        // Fields since gone, a text, a number and a read-only list (none): read, and dropped.
        var note = System.Text.Encoding.UTF8.GetBytes("trêve");
        var newer = Read(t => t[own].AddRange([("Note", "System.String"), ("Weight", "System.Double"), ("Route", "IReadOnlyList<SandboxShip.Sim.Point>")]),
            [.. values, (byte)(note.Length + 1), .. note, .. BitConverter.GetBytes(0.5), 0]);
        Assert.Equal((Rest(entry), 4), (Rest(newer), newer.Extra));
        // A struct's field gone: the struct as it is made, its value dropped.
        var sides = Read(t => Rename(t[side], "<Id>k__BackingField", to: "<Number>k__BackingField"), values);
        Assert.Equal((default(Side), default(Side)), (sides.A, sides.B));
        // Retyped: refused, saying which field.
        var e = Assert.Throws<InvalidDataException>(() => Read(t => Rename(t[own], nameof(DiploEntry.Amount), type: "System.Single"), values));
        Assert.Equal("Sauvegarde d'une autre version du jeu : le champ SandboxShip.Sim.DiploEntry.Amount a changé de type.", e.Message);
        // A field since gone whose type the game no longer knows: refused, as any unknown type.
        Assert.Throws<InvalidDataException>(() => Read(t => t[own].Add(("Gone", "SandboxShip.Sim.Gone")), [.. values, 0]));
        // A record (positional) lacking a field: the default its constructor gives it, 1 more ship here.
        const string enqueue = "SandboxShip.Sim.Command+EnqueueShip";
        var (orders, ordered) = Apart(StateWire.Write(new Command.EnqueueShip(ShipClass.Frigate, 2)));
        Assert.Equal(("<Count>k__BackingField", 4), (orders.Single(t => t.Type == enqueue).Fields[^1].Name, (int)ordered[^1]));
        var queued = StateWire.Read<Command.EnqueueShip>(Together(orders, t => t[enqueue].RemoveAt(1), ordered[..^1]));
        Assert.Equal(new Command.EnqueueShip(ShipClass.Frigate), queued);
        // Lacking a field its constructor sets from an argument without a default: refused, saying which.
        // Its values: the line's tag, no speaker, an empty text, no offer.
        var (lines, said) = Apart(StateWire.Write(new TalkLine(null, "")));
        Assert.Equal([0, 1, 0], said[1..]);
        e = Assert.Throws<InvalidDataException>(() => StateWire.Read<TalkLine>(Together(lines, t => t["SandboxShip.Sim.TalkLine"].RemoveAt(1), [said[0], 0, 0])));
        Assert.Equal("Sauvegarde d'une autre version du jeu : le champ SandboxShip.Sim.TalkLine.<Text>k__BackingField y manque.", e.Message);
        Assert.Null(StateWire.Read<TalkLine>(Together(lines, t => t["SandboxShip.Sim.TalkLine"].RemoveAt(2), said[..^1])).Offer);
    }

    /// <summary>How deep a type's name nests, as StateWire reads it: one level per collection's items and per array.</summary>
    static int Depth(string name)
    {
        int deepest = 0, open = 0;
        foreach (var c in name)
        {
            if (c == '<') deepest = Math.Max(deepest, ++open);
            else if (c == '>') open--;
        }
        return deepest + (name.Length - name.Replace("[]", "").Length) / 2;
    }

    /// <summary>A world's bytes whose table holds one type, named so, and nothing after it.</summary>
    static byte[] Table(string name)
    {
        using var ms = new MemoryStream();
        using (var bw = new BinaryWriter(ms, System.Text.Encoding.UTF8, true))
        {
            bw.Write7BitEncodedInt(1);
            bw.Write(name);
        }
        return ms.ToArray();
    }

    [Fact]
    public void A_type_name_nested_past_the_bound_is_refused_before_the_stack_overflows()
    {
        // The names the battle state really writes go three deep at most: well within the bound.
        var raw = StateWire.Write(Battle(BattleMode.Regicide, 4));
        var r = new BinaryReader(new MemoryStream(raw));
        var names = new List<string>();
        for (var n = r.Read7BitEncodedInt(); n > 0; n--)
        {
            names.Add(r.ReadString());
            for (var f = r.Read7BitEncodedInt(); f > 0; f--) names.Add(r.ReadString() + " " + r.ReadString());
        }
        Assert.InRange(names.Max(Depth), 1, 3);
        static string Lists(int depth) => string.Concat(Enumerable.Repeat("List<", depth)) + "System.Int32" + new string('>', depth);
        // Forged within the 64 Kio a name may take: ten thousand lists, or thirty thousand arrays, one inside the other.
        string[] forged = [Lists(10_000), "System.Int32" + string.Concat(Enumerable.Repeat("[]", 30_000)), Lists(StateWire.MaxNameDepth + 1)];
        foreach (var name in forged)
        {
            Assert.True(name.Length < 1 << 16);
            var e = Assert.Throws<InvalidDataException>(() => StateWire.Read<World>(Table(name)));
            Assert.Contains("trop imbriqué", e.Message);
        }
        // At the bound, the name reads (the bytes then end, which is another refusal).
        var atBound = Record.Exception(() => StateWire.Read<World>(Table(Lists(StateWire.MaxNameDepth))));
        Assert.True(atBound is EndOfStreamException or InvalidDataException && !atBound.Message.Contains("trop imbriqué"), atBound?.ToString());
        // A name the assembly would read by a grammar of its own is no type of the table.
        Assert.Throws<InvalidDataException>(() => StateWire.Read<World>(Table("SandboxShip.Sim.World, System.Private.CoreLib")));
        Assert.Throws<InvalidDataException>(() => StateWire.Read<World>(Table("SandboxShip.Sim.Order[[System.Int32]]")));
    }

    [Fact]
    public void Only_a_battle_made_from_a_lobby_and_undecided_is_saved()
    {
        Assert.False(BattleSaves.CanSave(CreateWorld(2000, 2000)));
        var w = Battle(BattleMode.Standard, 9);
        Assert.True(BattleSaves.CanSave(w));
        w.Winner = Player;
        Assert.False(BattleSaves.CanSave(w));
        Assert.Throws<ArgumentException>(() => File(w));
    }

    [Fact]
    public void The_folder_keeps_named_saves_one_automatic_save_a_battle_and_never_another_file()
    {
        var dir = Directory.CreateTempSubdirectory("battle-saves").FullName;
        try
        {
            var w = Battle(BattleMode.Standard, 9);
            Run(w, 5);
            // A campaign's save next to them is never listed nor touched.
            System.IO.File.WriteAllText(Path.Combine(dir, "autosave.json"), "{}");
            var first = BattleSaves.SaveAs(dir, w, new BattleSaveHead(Player, "aaaa", false, View, "test", 1000, "Ma bataille"));
            var second = BattleSaves.SaveAs(dir, w, new BattleSaveHead(Player, "aaaa", false, View, "test", 2000, "Ma bataille"));
            Assert.Equal(("ma-bataille", "ma-bataille-2"), (first, second));
            // A name that looks like an automatic save's never takes its place.
            Assert.Equal("bataille-auto-aaaa", BattleSaves.SaveAs(dir, w, new BattleSaveHead(Player, "aaaa", false, View, "test", 2500, "auto aaaa")));
            Assert.True(BattleSaves.SaveAuto(dir, w, new BattleSaveHead(Player, "aaaa", false, View, "test", 3000)));
            Assert.True(BattleSaves.SaveAuto(dir, w, new BattleSaveHead(Player, "aaaa", false, View, "test", 4000)));
            var slots = BattleSaves.List(dir);
            Assert.Equal(["auto-aaaa", "bataille-auto-aaaa", "ma-bataille-2", "ma-bataille"], slots.Select(s => s.Id));
            Assert.True(slots[0].IsAuto && slots[0].Info!.SavedAt == 4000);
            // Each battle left has its automatic save; past the last few, the oldest go.
            for (var i = 0; i < BattleSaves.AutosKept + 2; i++) Assert.True(BattleSaves.SaveAuto(dir, w, new BattleSaveHead(Player, $"b{i}", false, View, "test", 5000 + i)));
            var autos = BattleSaves.List(dir).Where(s => s.IsAuto).Select(s => s.Id).ToList();
            Assert.Equal(BattleSaves.AutosKept, autos.Count);
            Assert.DoesNotContain("auto-aaaa", autos);
            // A battle that ends loses its automatic save; the named ones stay.
            BattleSaves.DeleteAuto(dir, "b6");
            Assert.DoesNotContain(BattleSaves.List(dir), s => s.Id == "auto-b6");
            Assert.Contains(BattleSaves.List(dir), s => s.Id == "ma-bataille");
            // A broken file is listed, with why.
            System.IO.File.WriteAllBytes(BattleSaves.PathOf(dir, "cassee"), [1, 2, 3]);
            var broken = BattleSaves.List(dir).Single(s => s.Id == "cassee");
            Assert.Equal((null, BattleSaves.NotASave), (broken.Info, broken.Problem));
            Assert.Null(BattleSaves.Load(BattleSaves.PathOf(dir, "cassee"), out var problem));
            Assert.Equal(BattleSaves.NotASave, problem);
            Assert.NotNull(BattleSaves.Load(BattleSaves.PathOf(dir, "ma-bataille"), out _));
            Assert.Equal("{}", System.IO.File.ReadAllText(Path.Combine(dir, "autosave.json")));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void A_battle_has_one_quick_save_written_over_each_time_that_no_automatic_save_nor_name_touches()
    {
        var dir = Directory.CreateTempSubdirectory("battle-saves").FullName;
        try
        {
            var w = Battle(BattleMode.Standard, 9);
            Run(w, 5);
            Assert.True(BattleSaves.SaveQuick(dir, w, new BattleSaveHead(Player, "aaaa", false, View, "test", 1000, "ignoré")));
            Run(w, 5);
            Assert.True(BattleSaves.SaveQuick(dir, w, new BattleSaveHead(Player, "aaaa", false, View, "test", 2000)));
            Assert.True(BattleSaves.SaveQuick(dir, w, new BattleSaveHead(Player, "bbbb", false, View, "test", 1500)));
            // A name that looks like a quick save's never takes its place; automatic saves past the last few leave it be.
            Assert.Equal("bataille-quick-aaaa", BattleSaves.SaveAs(dir, w, new BattleSaveHead(Player, "aaaa", false, View, "test", 2500, "quick aaaa")));
            for (var i = 0; i < BattleSaves.AutosKept + 2; i++) Assert.True(BattleSaves.SaveAuto(dir, w, new BattleSaveHead(Player, $"c{i}", false, View, "test", 5000 + i)));
            var quick = BattleSaves.List(dir).Where(s => s.Id.StartsWith(BattleSaves.QuickPrefix, StringComparison.Ordinal)).ToList();
            Assert.Equal(["quick-aaaa", "quick-bbbb"], quick.Select(s => s.Id).Order());
            var mine = quick.Single(s => s.Id == BattleSaves.QuickId("aaaa"));
            Assert.Equal((BattleSaves.QuickName, 2000L, false), (mine.Info!.Name, mine.Info.SavedAt, mine.IsAuto));
            var back = BattleSaves.Load(mine.Path, out _)!;
            Assert.Equal(w.StepCount, back.World.StepCount);
            Assert.Equal("aaaa", back.Info.Battle);
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void A_saved_battle_counts_once_and_not_at_all_once_taken_back()
    {
        var p = new Profile();
        // Saved at 600, left at 900 (its automatic save, then the mark as it goes), taken up again at 900: it still counts.
        Profiles.MarkBattle(p, "aa", 600);
        Profiles.MarkBattle(p, "aa", 900);
        Profiles.MarkBattle(p, "aa", 900, save: false, left: true);
        Assert.True(Profiles.ResumeBattle(p, "aa", 900));
        // Going on, it moves its mark (a minute at a time, and when left); a save from before that is a second try.
        Profiles.MarkBattle(p, "aa", 1500, save: false);
        Assert.False(Profiles.ResumeBattle(p, "aa", 900));
        // Rewound for good: even its furthest save no longer counts.
        Assert.False(Profiles.ResumeBattle(p, "aa", 1500));
        // Saved, then the game killed before the battle was left: it may have gone on a while, past all its saves.
        Profiles.MarkBattle(p, "ee", 600);
        Profiles.MarkBattle(p, "ee", 900, save: false);
        Assert.False(Profiles.ResumeBattle(p, "ee", 900));
        // Taken up, it is open again until left.
        Profiles.MarkBattle(p, "ff", 600);
        Profiles.MarkBattle(p, "ff", 600, save: false, left: true);
        Assert.True(Profiles.ResumeBattle(p, "ff", 600));
        Assert.False(Profiles.ResumeBattle(p, "ff", 600));
        // A battle whose end was counted never counts again.
        Profiles.MarkBattle(p, "bb", 300);
        Profiles.EndBattle(p, "bb");
        Assert.False(Profiles.ResumeBattle(p, "bb", 300));
        // One this profile never saw saved: another profile's, or a file from elsewhere.
        Assert.False(Profiles.ResumeBattle(p, "cc", 10));
        // Going on never makes a mark for a battle never saved; ending one leaves none either.
        Profiles.MarkBattle(p, "dd", 50, save: false);
        Profiles.EndBattle(p, "dd");
        Assert.DoesNotContain(p.Battles, m => m.Id == "dd");
        for (var i = 0; i < Profiles.MarksKept + 10; i++) Profiles.MarkBattle(p, $"{i:x}0", i);
        Assert.Equal(Profiles.MarksKept, p.Battles.Count);
        Assert.DoesNotContain(p.Battles, m => m.Id == "aa");
    }

    [Fact]
    public void The_profile_reads_its_battle_marks_bounded()
    {
        var p = new Profile();
        Profiles.MarkBattle(p, "0123abcd", 600);
        Profiles.ResumeBattle(p, "0123abcd", 100);
        var read = Profiles.Parse(Profiles.Serialize(p));
        Assert.Equal(("0123abcd", 600L, true, false, true), (read.Battles[0].Id, read.Battles[0].Step, read.Battles[0].Rewound, read.Battles[0].Ended, read.Battles[0].Open));
        var forged = """{"Version":1,"Battles":[null,{"Id":"../../x","Step":5},{"Id":"ab","Step":-9},{"Id":"ab","Step":7,"Ended":true}]}""";
        var marks = Profiles.Parse(forged).Battles;
        Assert.Equal(("ab", 7L, true), (marks.Single().Id, marks.Single().Step, marks.Single().Ended));
    }

    /// <summary>
    /// What a long battle costs, played again from its start against read from its save (a measure,
    /// not a check, run when asked): BATTLESAVE=1 dotnet test Sim.Tests -c Release --filter Measures_a_long_battle_s_save
    /// --logger "console;verbosity=detailed". MINUTES=60 by default.
    /// </summary>
    [Fact]
    public void Measures_a_long_battle_s_save()
    {
        if (Environment.GetEnvironmentVariable("BATTLESAVE") is null) return;
        var minutes = double.Parse(Environment.GetEnvironmentVariable("MINUTES") ?? "60", System.Globalization.CultureInfo.InvariantCulture);
        Slot Seat(int side, Faction race, Difficulty d) => new(new Side(side), race, 0, d);
        var w = Scenario.CreateSkirmish(new SkirmishOptions
        {
            Seed = 11, Size = MapSize.Immense, Terrain = TerrainDensity.Light, Raid = true,
            Slots = [Seat(0, Faction.Klaed, Difficulty.Normal), Seat(1, Faction.Nairan, Difficulty.Normal), Seat(2, Faction.Nautolan, Difficulty.Normal),
                Seat(4, Faction.Klaed, Difficulty.Hard), Seat(5, Faction.Nairan, Difficulty.Hard), Seat(6, Faction.Nautolan, Difficulty.Hard)],
        });
        Replays.Record(w);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (w.Time < minutes * 60 && w.Winner is null)
        {
            Steps.StepWorld(w);
            w.Events.Clear();
        }
        var played = clock.Elapsed.TotalSeconds;
        Measure(w, $"6 IA, carte immense, {w.Time / 60:0} min", played);
        // The measuring battle (Stress): three fleets of more than a thousand entities in a fight, made as a lobby's would be.
        var stress = Stress.Create(7, TerrainDensity.None);
        stress.Origin = new SkirmishOptions { Slots = [new(Faction.Klaed, Faction.Klaed), new(Faction.Nairan, Faction.Nairan)] };
        Run(stress, 15);
        Measure(stress, "bataille de mesure à 15 s", double.NaN);
    }

    void Measure(World w, string what, double played)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var bytes = File(w);
        var write = clock.Elapsed.TotalMilliseconds;
        var raw = StateWire.Write(w).Length;
        // The best of three reads: the first pays for the code compiled on the way.
        var read = double.MaxValue;
        for (var i = 0; i < 3; i++)
        {
            clock.Restart();
            BattleSaves.Read(new MemoryStream(bytes));
            read = Math.Min(read, clock.Elapsed.TotalMilliseconds);
        }
        output.WriteLine($"{what} : {w.Entities.Count} entités, {w.Projectiles.Count} tirs, {w.Log?.Commands.Count ?? 0} ordres ; fichier {bytes.Length / 1024.0:0} Kio "
            + $"({raw / 1024.0:0} Kio avant compression) ; écriture {write:0} ms, lecture complète (vérifications et essai compris) {read:0} ms"
            + (double.IsNaN(played) ? "" : $" ; rejouée depuis le début : {played:0} s"));
    }

    /// <summary>
    /// Where two states first differ, as a path of fields ("Entities.order[12].Hull: 40 / 38"); null
    /// when they do not. Lists in their order; dictionaries and sets by their keys: a dictionary that
    /// lost entries fills their places with the next ones, and one read back has no such places, so
    /// the two may list their keys apart without the battle being any different. Were the battle to
    /// walk such a dictionary in its order, the values would part, and that shows.
    /// </summary>
    internal static string? Diff(object a, object b)
    {
        var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
        string? Walk(object? x, object? y, string path, int depth)
        {
            if (x is null || y is null) return x is null && y is null ? null : $"{path}: {x ?? "null"} / {y ?? "null"}";
            var t = x.GetType();
            if (t.IsPrimitive || t.IsEnum || x is string) return x.Equals(y) ? null : $"{path}: {x} / {y}";
            if (!t.IsValueType && !seen.Add(x)) return null;
            if (depth > 60) return null;
            if (x is System.Collections.IDictionary dx && y is System.Collections.IDictionary dy)
            {
                if (dx.Count != dy.Count) return $"{path}.Count: {dx.Count} / {dy.Count}";
                foreach (var k in dx.Keys)
                {
                    if (!dy.Contains(k)) return $"{path}[{k}]: absent de la copie";
                    if (Walk(dx[k], dy[k], $"{path}[{k}]", depth + 1) is { } d) return d;
                }
                return null;
            }
            if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(HashSet<>))
            {
                var sx = ((System.Collections.IEnumerable)x).Cast<object>().ToHashSet();
                var sy = ((System.Collections.IEnumerable)y).Cast<object>().ToHashSet();
                return sx.SetEquals(sy) ? null : $"{path}: {string.Join(",", sx.Except(sy))} / {string.Join(",", sy.Except(sx))}";
            }
            // A read-only sequence comes back as a list (StateWire.AsList): compared item by item.
            if (x is System.Collections.IEnumerable ex && y is System.Collections.IEnumerable ey && (t.Assembly != typeof(World).Assembly || t != y.GetType()))
            {
                var lx = ex.Cast<object?>().ToList();
                var ly = ey.Cast<object?>().ToList();
                if (lx.Count != ly.Count) return $"{path}.Count: {lx.Count} / {ly.Count}";
                for (var i = 0; i < lx.Count; i++)
                {
                    if (Walk(lx[i], ly[i], $"{path}[{i}]", depth + 1) is { } d) return d;
                }
                return null;
            }
            if (t != y.GetType()) return $"{path}: {t.Name} / {y.GetType().Name}";
            for (var bt = t; bt is not null && bt != typeof(object); bt = bt.BaseType)
            {
                foreach (var f in bt.GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly))
                {
                    if (Walk(f.GetValue(x), f.GetValue(y), $"{path}.{f.Name}", depth + 1) is { } d) return d;
                }
            }
            return null;
        }
        return Walk(a, b, "world", 0);
    }

    [Fact]
    public void A_save_whose_fleet_heading_is_not_a_number_is_refused()
    {
        // A short move takes its heading from the fleet's last one: a NaN there would send every ship nowhere.
        var w = Battle(BattleMode.Standard, 9);
        var station = StationOf(w, Player)!;
        var ship = SpawnShip(w, Player, ShipClass.Frigate, station.X + 600, station.Y);
        ship.Order = Order.Move(ship.X + 100, ship.Y, new MoveGroup(50, 1, 0));
        BattleSaves.Read(new MemoryStream(File(w)));
        foreach (var group in new[] { new MoveGroup(50, double.NaN, 0), new MoveGroup(50, 1, double.PositiveInfinity), new MoveGroup(double.NaN, 1, 0) })
        {
            ship.Order = Order.Move(ship.X + 100, ship.Y, group);
            var e = Record.Exception(() => BattleSaves.Read(new MemoryStream(File(w))));
            Assert.Equal(BattleSaves.Damaged, Assert.IsType<InvalidDataException>(e).Message);
        }
    }

}
