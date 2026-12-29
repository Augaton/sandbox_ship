// Sprites and looks. assets/looks.json was written by the web version (`npm run fixtures`, tag web-final):
// which pack sprite each ship, structure, part and shot wears. At start, this class loads
// those sprites, draws the classes the packs lack (ShipForge) and, for every race, its stations,
// their parts and its buildings (ShipForge.Structures, in place of the web version's Space
// Breaker parts recolored), and makes the effect textures (render/placeholders.ts).
using System.Collections.Concurrent;
using System.Text.Json;
using Godot;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;

namespace SandboxShip.Render;

/// <summary>A sprite of a look: its key, its visible size against the entity's diameter, and its offset in radii.</summary>
public sealed record Layer(string Key, double Size, double X = 0, double Y = 0);

/// <summary>
/// How an entity is drawn: its layers, its engine flames (ships), whether it takes its
/// side's color. Drawn structures add a part that turns over them (`Gun`: aimed where
/// they shoot, or `Spin`ning, a mine's drill), a `Rig` that moves on its own (ShipForge.BuildingRig),
/// and lamps that live in battle (`Lamps`, their places and `LampSize` in radii of the entity).
/// </summary>
public sealed record Look(IReadOnlyList<Layer> Layers, string? Engine, bool Tint,
    Layer? Gun = null, bool Spin = false, IReadOnlyList<ShipForge.Lamp>? Lamps = null, double LampSize = 0, Layer? Rig = null);

public static class Assets
{
    /// <summary>
    /// A sprite's frames in a texture: in a row from its corner, or once packed (Pack), from (X, Y)
    /// in rows of `Columns` frames.
    /// </summary>
    sealed record Strip(Texture2D Texture, int FrameW, int FrameH, int Frames, int X = 0, int Y = 0, int Columns = 0, Rect2I? Inked = null)
    {
        public Rect2I Ink => Inked ?? new Rect2I(0, 0, FrameW, FrameH);

        public AtlasTexture FrameTexture(int i)
        {
            var row = Columns > 0 ? Columns : Frames;
            var ink = Ink;
            return new AtlasTexture
            {
                Atlas = Texture,
                Region = new Rect2(X + i % row * ink.Size.X, Y + i / row * ink.Size.Y, ink.Size.X, ink.Size.Y),
                Margin = new Rect2(ink.Position.X, ink.Position.Y, FrameW - ink.Size.X, FrameH - ink.Size.Y),
            };
        }
    }

    static readonly Dictionary<string, Strip> strips = [];
    /// <summary>
    /// The sprites' pixels, only while the game loads: the faction copies and the opaque sizes
    /// are made from them, then they are let go; the textures alone stay, on the graphics card.
    /// </summary>
    static readonly Dictionary<string, Image> pixels = [];
    static readonly Dictionary<string, Texture2D> frame0 = [];
    /// <summary>Animations by strip, looping and pace: a key with no string to build, as a shot asks for one when it is fired.</summary>
    static readonly Dictionary<(string Key, bool Loop, double Fps), SpriteFrames> anims = [];
    static readonly Dictionary<string, double> opaque = [];
    static readonly Dictionary<string, Rect2I> boxes = [];
    static readonly Dictionary<string, Flame> flames = [];
    static readonly Dictionary<string, HullField> fields = [];
    static readonly Dictionary<(Faction, ShipClass), Look> ships = [];
    static readonly Dictionary<string, Look> structures = [];
    static readonly Dictionary<string, Look> hardpoints = [];
    /// <summary>Each faction's star lance, drawn by ShipForge.</summary>
    static readonly Dictionary<Faction, Look> lances = [];
    /// <summary>Drawn by ShipForge for every race: stations by level, parts by role and gun, buildings by type and level.</summary>
    static readonly Dictionary<(Faction, int), Look> stations = [];
    static readonly Dictionary<(Faction, HardpointRole, GunShape), Look> parts = [];
    static readonly Dictionary<(Faction, BuildableType, int), Look> buildings = [];
    static readonly Dictionary<(Faction, WeaponKind), (string Key, bool Tint)> projectiles = [];
    static readonly Dictionary<(Faction, Tackle), Look> tackles = [];

    public static Layer? TackleOf(Faction f, Tackle t) => tackles.TryGetValue((f, t), out var look) ? look.Layers[0] : null;

    public static IReadOnlyList<string> Asteroids { get; private set; } = [];
    public static string Planet { get; private set; } = "";

    static bool loaded;
    static readonly HashSet<Faction> wanted = [], made = [];
    static Task forge = Task.CompletedTask;

    /// <summary>Share of the loading done, 0 to 1, for the loading screen.</summary>
    public static double Progress { get; private set; }

    /// <summary>
    /// Loads the sprites and draws the ones of our own. These, the longest part, are drawn on
    /// every core while the main thread loads the rest and the loading screen keeps moving.
    /// </summary>
    public static async Task Load()
    {
        if (loaded) return;
        loaded = true;
        var tree = (SceneTree)Engine.GetMainLoop();
        async Task NextFrame() => await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        var batch = new Batch(tree, Factions.Founders.Append(Faction.Errant));
        // The battle's fire and smoke too (Sim/FxFrames.cs).
        var fire = Task.Run(() => FxFrames.Sheet(Smooth));
        var globe = Task.Run(() => Smooth ? Globe.Map() : []);
        var root = JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://assets/looks.json")).RootElement;
        var sprites = root.GetProperty("sprites").EnumerateObject().ToList();
        for (var i = 0; i < sprites.Count; i++)
        {
            var s = sprites[i];
            var file = s.Value.GetProperty("file").GetString()!;
            if (file.Length == 0) continue;
            var tex = GD.Load<Texture2D>($"res://assets/{file}");
            var img = tex.GetImage();
            img.Convert(Image.Format.Rgba8);
            strips[s.Name] = new Strip(tex, s.Value.GetProperty("frameW").GetInt32(), s.Value.GetProperty("frameH").GetInt32(), s.Value.GetProperty("frames").GetInt32());
            pixels[s.Name] = img;
            if (i % 16 != 15) continue;
            Progress = 0.3 * i / sprites.Count + 0.6 * batch.Share;
            await NextFrame();
        }
        foreach (var f in root.GetProperty("ships").EnumerateObject())
        {
            foreach (var c in f.Value.EnumerateObject()) ships[(Parse<Faction>(f.Name), Parse<ShipClass>(c.Name))] = ReadLook(c.Value);
        }
        foreach (var s in root.GetProperty("structures").EnumerateObject()) structures[s.Name] = ReadLook(s.Value);
        foreach (var h in root.GetProperty("hardpoints").EnumerateObject()) hardpoints[h.Name] = ReadLook(h.Value);
        foreach (var f in root.GetProperty("projectiles").EnumerateObject())
        {
            foreach (var k in f.Value.EnumerateObject())
            {
                projectiles[(Parse<Faction>(f.Name), Parse<WeaponKind>(k.Name))] = (k.Value.GetProperty("key").GetString()!, k.Value.GetProperty("tint").GetBoolean());
            }
        }
        Asteroids = root.GetProperty("asteroids").EnumerateArray().Select(a => a.GetString()!).ToList();
        Planet = root.GetProperty("planet").GetString()!;
        MakeEffects();
        while (!batch.Work.IsCompleted)
        {
            Progress = 0.3 + 0.6 * batch.Share;
            await NextFrame();
        }
        SpriteBatch.Load(await fire);
        if (Smooth) PlanetView.Load(await globe);
        await Register(batch, NextFrame, first: true);
        Progress = 1;
    }

    sealed class Batch
    {
        const long Crowded = 800L << 20;
        public readonly Faction[] Races;
        public readonly (Faction F, ShipClass C)[] Jobs, Hulls;
        public readonly List<Work> Works;
        public readonly ShipForge.Sprites?[] Forged;
        public readonly (Warship Ship, byte[] Flames)[] Laid;
        public readonly ShipForge.Built?[] Built;
        public readonly Task Work;
        public readonly System.Collections.Concurrent.ConcurrentDictionary<Faction, Stronghold?> Lances = [];
        readonly SceneTree tree;
        readonly int total;
        int done;
        bool quitting;

        public Batch(SceneTree tree, IEnumerable<Faction> races)
        {
            this.tree = tree;
            Races = [.. races];
            Jobs = [.. Races.SelectMany(f => ShipForge.Classes(f).Where(c => !Laying(f, c)).Select(c => (f, c)))];
            Hulls = [.. Races.SelectMany(f => Ships.All.Where(c => Laying(f, c)).Select(c => (f, c))).OrderByDescending(h => Ships.Defs[h.c].Radius)];
            Works = [.. StructureWorks(Races).OrderByDescending(w => w.Kind == "station" ? w.Level : 0)];
            Forged = new ShipForge.Sprites?[Jobs.Length];
            Laid = new (Warship, byte[])[Hulls.Length];
            Built = new ShipForge.Built?[Works.Count];
            total = Jobs.Length + Works.Count + Hulls.Length + Races.Length;
            var order = Partitioner.Create(Enumerable.Range(0, total), EnumerablePartitionerOptions.NoBuffering);
            Work = Task.Run(() => Parallel.ForEach(order, (i, loop) =>
            {
                if (Volatile.Read(ref quitting))
                {
                    loop.Stop();
                    return;
                }
                if (i < Hulls.Length)
                {
                    var (f, c) = Hulls[i];
                    var ship = Warships.Build(f, c);
                    Laid[i] = (ship, Warships.Flames(ship, f, JetFrames));
                }
                else if ((i -= Hulls.Length) < Jobs.Length) Forged[i] = ShipForge.Forge(Jobs[i].C, Jobs[i].F);
                else if ((i -= Jobs.Length) < Works.Count) Built[i] = Works[i].Make();
                else Lances[Races[i - Works.Count]] = Fortified(Races[i - Works.Count]) ? Warships.StarLance(Races[i - Works.Count]) : null;
                Interlocked.Increment(ref done);
                if (GC.GetTotalMemory(false) > Crowded) GC.Collect();
            }));
            tree.Root.TreeExiting += Stop;
        }

        public double Share => (double)done / total;

        void Stop()
        {
            Volatile.Write(ref quitting, true);
            Work.Wait();
        }

        public void Release() => tree.Root.TreeExiting -= Stop;
    }

    static bool Laying(Faction f, ShipClass c) => (Military || f > Faction.Errant) && Warships.Has(f, c);

    public static bool Ready(Faction race) => made.Contains(race);

    public static Task Need(IEnumerable<Faction> races)
    {
        var missing = races.Where(f => Factions.Defs.ContainsKey(f) && wanted.Add(f)).ToArray();
        if (missing.Length > 0) forge = More(forge, missing);
        return forge;
    }

    static async Task More(Task before, Faction[] races)
    {
        var tree = (SceneTree)Engine.GetMainLoop();
        async Task NextFrame() => await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        await before;
        while (!loaded || Progress < 1) await NextFrame();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var batch = new Batch(tree, races);
        while (!batch.Work.IsCompleted) await NextFrame();
        await Register(batch, NextFrame, first: false);
        if (Core.Dev.Measure || Core.Dev.Start == "stress") GD.Print($"races: {string.Join(", ", races)} in {clock.ElapsedMilliseconds} ms");
    }

    static async Task Register(Batch batch, Func<Task> nextFrame, bool first)
    {
        await batch.Work;
        batch.Release();
        if (first) GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
        var (jobs, hulls, works, forged, laid, built) = (batch.Jobs, batch.Hulls, batch.Works, batch.Forged, batch.Laid, batch.Built);
        // Textures are made here, on the main thread; they replace the packs' looks of those classes.
        for (var i = 0; i < jobs.Length; i++) Forged(jobs[i].F, jobs[i].C, forged[i]);
        for (var i = 0; i < hulls.Length; i++) Launched(hulls[i].F, hulls[i].C, laid[i].Ship, laid[i].Flames);
        foreach (var f in batch.Races)
        {
            var key = $"gen-{f.ToString().ToLowerInvariant()}-starlance";
            if (batch.Lances[f] is { } lance)
            {
                Add(key, Image.CreateFromData(lance.W, lance.H, false, Image.Format.Rgba8, lance.Sprite), lance.W, lance.H, 1);
                if (Smooth) drawn[key] = (lance.Color, lance.Facing);
                lances[f] = new Look([new Layer(key, OpaqueSize(key) / (lance.PerUnit * 2 * Buildables.Defs[BuildableType.StarLance].Radius))], null, false);
                continue;
            }
            var img = ShipForge.ForgeLance(f);
            Add(key, img, img.GetWidth(), img.GetHeight(), 1);
            lances[f] = new Look([new Layer(key, 1.15)], null, false);
        }
        for (var i = 0; i < works.Count; i++)
        {
            if (built[i] is not { } made) continue;
            Add(works[i].Key, made.Image, made.Image.GetWidth(), made.Image.GetHeight(), 1);
            if (Smooth && made.Fine is { } fine) drawn[works[i].Key] = fine;
            if (Core.Dev.Dump is string into) made.Image.SavePng($"{into}/{works[i].Key}.png");
        }
        foreach (var key in strips.Keys) OpaqueSize(key);
        StructureLooks(works, built);
        await HullFields(nextFrame);
        Flames();
        await Reliefs(nextFrame);
        foreach (var ((f, _), look) in ships) if (f != Faction.Errant) Icon(look, f);
        // Drawn in each race's own colors: none of these takes a side's.
        foreach (var look in stations.Values.Concat(buildings.Values).Concat(lances.Values)) Icon(look, Faction.Errant);
        if (Smooth && first) SoftShots();
        Pack();
        if (first)
        {
            rock = structures["mine"].Layers[0].Key;
            pixels.Remove(rock, out rockImage);
            rockFine = fines.GetValueOrDefault(rock).Color;
        }
        reliefs.Clear();
        fines.Clear();
        drawn.Clear();
        // The pixels and the reliefs are of no more use: .NET would keep their room reserved (as Music does after its render).
        if (first) GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
        foreach (var img in pixels.Values) img.Dispose();
        pixels.Clear();
        foreach (var f in batch.Races)
        {
            wanted.Add(f);
            made.Add(f);
        }
    }

    static string? rock;
    static Image? rockImage;
    static byte[]? rockFine;

    static Image? PixelsOf(string key) => pixels.GetValueOrDefault(key) ?? (key == rock ? rockImage : null);

    static byte[]? FineOf(string key) => fines.TryGetValue(key, out var f) ? f.Color : key == rock ? rockFine : null;

    static T Parse<T>(string s) where T : struct, Enum => Enum.Parse<T>(s, true);

    /// <summary>A drawing to make while the game loads: its key, how to make it, and what its look is built from.</summary>
    sealed record Work(string Key, Func<ShipForge.Built?> Make, Faction F, string Kind, int Level = 0, HardpointRole Role = default, GunShape Gun = default, BuildableType Type = default, Tackle Tackle = default);

    static bool Fortified(Faction f) => f != Faction.Errant && (Military || f > Faction.Errant);

    static ShipForge.Built? Fort(Faction f, Func<Stronghold?> modern, Func<ShipForge.Built?> classic)
    {
        return !Fortified(f) || modern() is not { } s ? classic() : Dressed(f, s);
    }

    static ShipForge.Built Dressed(Faction f, Stronghold s)
    {
        var hue = Warships.LiveryOf(f).Lamp;
        var color = new Color(hue.R, hue.G, hue.B);
        return new(Image.CreateFromData(s.W, s.H, false, Image.Format.Rgba8, s.Sprite),
            [.. s.Lanterns.Select((l, i) => new ShipForge.Lamp((float)(l.X * s.PerUnit), (float)(l.Y * s.PerUnit), color, i * 0.618f % 1, l.Blink))], 1 / s.PerUnit, (s.Color, s.Facing));
    }

    static List<Work> StructureWorks(IEnumerable<Faction> races)
    {
        var works = new List<Work>();
        foreach (var f in races)
        {
            var race = f.ToString().ToLowerInvariant();
            for (var level = 1; level <= Station.Levels.Count; level++)
            {
                var l = level;
                works.Add(new($"gen-{race}-station-{l}", () => Fort(f, () => Warships.Station(f, l), () => ShipForge.Station(f, l)), f, "station", l));
            }
            foreach (var role in Enum.GetValues<HardpointRole>())
            {
                var armed = role is HardpointRole.Turret or HardpointRole.HeavyTurret;
                foreach (var gun in armed ? Enum.GetValues<GunShape>() : [default(GunShape)])
                {
                    var (r, g) = (role, gun);
                    works.Add(new($"gen-{race}-{r.ToString().ToLowerInvariant()}{(armed ? "-" + g.ToString().ToLowerInvariant() : "")}", () => Fort(f, () => r == HardpointRole.Arm ? null : Warships.Part(f, r, g), () => ShipForge.Part(f, r, g)), f, "part", Role: r, Gun: g));
                }
            }
            foreach (var type in Buildables.All)
            {
                if (type == BuildableType.StarLance || Buildables.Defs[type].Race is Faction only && only != f) continue;
                for (var level = 1; level <= 1 + (Buildables.Defs[type].Tiers?.Count ?? 0); level++)
                {
                    var (t, l) = (type, level);
                    var key = $"gen-{race}-{Ids.Of(t).ToLowerInvariant()}-{l}";
                    works.Add(new(key, () => Fort(f, () => Warships.Building(f, t, l), () => ShipForge.Building(f, t, l)), f, "building", l, Type: t));
                    works.Add(new($"{key}-gun", () => Fort(f, () => Warships.BuildingGun(f, t, l), () => ShipForge.BuildingGun(f, t, l)), f, "gun", l, Type: t));
                    works.Add(new($"{key}-rig", () => Fort(f, () => Warships.BuildingRig(f, t, l), () => ShipForge.BuildingRig(f, t, l)), f, "rig", l, Type: t));
                }
            }
            if (f == Faction.Errant) continue;
            foreach (var tackle in Enum.GetValues<Tackle>())
                works.Add(new($"gen-{race}-works-{tackle.ToString().ToLowerInvariant()}", () => Dressed(f, Warships.Scaffold(f, tackle)), f, "tackle", Tackle: tackle));
        }
        return works;
    }

    /// <summary>
    /// The looks of what was drawn, each layer sized so that a drawn pixel stands for
    /// ShipForge.StructurePixel world units at the radius it was designed for; its lamps in radii.
    /// </summary>
    static void StructureLooks(List<Work> works, ShipForge.Built?[] built)
    {
        Layer Sized(string key, double radius, double pixel) => new(key, OpaqueSize(key) * pixel / (2 * radius));
        List<ShipForge.Lamp> InRadii(ShipForge.Built b, double radius) =>
            [.. b.Lamps.Select(l => l with { X = (float)(l.X * b.Pixel / radius), Y = (float)(l.Y * b.Pixel / radius) })];
        for (var i = 0; i < works.Count; i++)
        {
            var w = works[i];
            if (built[i] is not { } b || w.Kind is "gun" or "rig") continue;
            var radius = w.Kind switch
            {
                "station" => Station.Radius,
                "part" => Hardpoints.Defs[w.Role].Radius,
                "tackle" => Scaffolds.Radius(w.Tackle),
                _ => Buildables.Defs[w.Type].Radius,
            };
            var size = ShipForge.StructurePixel / radius;
            switch (w.Kind)
            {
                case "station":
                    stations[(w.F, w.Level)] = new Look([Sized(w.Key, radius, b.Pixel)], null, false, Lamps: InRadii(b, radius), LampSize: size);
                    break;
                case "part":
                    parts[(w.F, w.Role, w.Gun)] = new Look([Sized(w.Key, radius, b.Pixel)], null, false, Lamps: InRadii(b, radius), LampSize: size);
                    break;
                case "tackle":
                    tackles[(w.F, w.Tackle)] = new Look([Sized(w.Key, radius, b.Pixel)], null, false);
                    break;
                default:
                    var gun = strips.ContainsKey($"{w.Key}-gun") ? Sized($"{w.Key}-gun", radius, b.Pixel) : null;
                    var rig = strips.ContainsKey($"{w.Key}-rig") ? Sized($"{w.Key}-rig", radius, b.Pixel) with { Y = ShipForge.RigAt(w.Type) } : null;
                    // A mine stays on its rock: the pack's asteroid under the rig.
                    List<Layer> layers = w.Type == BuildableType.Mine && structures.TryGetValue("mine", out var mine) ? [mine.Layers[0], Sized(w.Key, radius, b.Pixel)] : [Sized(w.Key, radius, b.Pixel)];
                    buildings[(w.F, w.Type, w.Level)] = new Look(layers, null, false, gun, w.Type == BuildableType.Mine, InRadii(b, radius), size, rig);
                    break;
            }
        }
    }

    /// <summary>
    /// The first weapon of a part's slot, from its parent's data: a player's replica of a battle
    /// over the network knows its parts' places but not their weapons.
    /// </summary>
    static WeaponDef? SlotWeapon(World world, Entity e, HardpointRole role)
    {
        var parent = world.Entities.Get(e.ParentId);
        IEnumerable<HardpointSlot> slots = parent?.Kind == EntityKind.Ship ? Ships.Defs[parent.Cls].Hardpoints ?? []
            : parent?.Type == "station" ? Station.Levels.SelectMany(l => l.Hardpoints) : [];
        var slot = slots.FirstOrDefault(s => s.Role == role && Math.Abs(s.X - e.Ox) < 0.5 && Math.Abs(s.Y - e.Oy) < 0.5);
        return (slot?.Weapons ?? Hardpoints.Defs[role].Weapons).FirstOrDefault();
    }

    static Look ReadLook(JsonElement j) => new(
        j.GetProperty("layers").EnumerateArray().Select(l => new Layer(l.GetProperty("key").GetString()!, l.GetProperty("size").GetDouble())).ToList(),
        j.GetProperty("engine").ValueKind == JsonValueKind.String ? j.GetProperty("engine").GetString() : null,
        j.GetProperty("tint").GetBoolean());

    public static Look LookFor(World world, Entity e) => e.Kind switch
    {
        EntityKind.Ship => ShipLook(e.Race, e.Cls),
        EntityKind.Hardpoint when Enum.TryParse<HardpointRole>(e.Type, true, out var role)
            && parts.TryGetValue((e.Race, role, ShipForge.GunOf(SlotWeapon(world, e, role), role)), out var part) => part,
        EntityKind.Hardpoint => hardpoints.GetValueOrDefault(e.Type) ?? hardpoints["heavyTurret"],
        _ when e.Type == "station" && (stations.TryGetValue((e.Race, Math.Clamp(e.Level, 1, Station.Levels.Count)), out var station) || stations.TryGetValue((Faction.Klaed, Math.Clamp(e.Level, 1, Station.Levels.Count)), out station)) => station,
        _ when Ids.IsBuildable(e.Type, out var type) && (buildings.TryGetValue((e.Race, type, Math.Max(1, e.Level)), out var building) || buildings.TryGetValue((Faction.Klaed, Buildables.Defs[type].Race is null ? type : BuildableType.Platform, 1), out building)) => building,
        _ when e.Type == "starLance" && (lances.TryGetValue(e.Race, out var lance) || lances.TryGetValue(Faction.Klaed, out lance)) => lance,
        _ => structures[e.Type],
    };

    /// <summary>
    /// A shot's sprite. This version's kinds borrow the packs': a missile flies as a small
    /// torpedo, an ion bolt as a laser bolt the view tints (BattleScreen.SyncShots).
    /// </summary>
    public static (string Key, bool Tint) Projectile(Faction f, WeaponKind k)
    {
        k = k switch { WeaponKind.Missile => WeaponKind.Torpedo, WeaponKind.Ion or WeaponKind.Beam => WeaponKind.Laser, _ => k };
        return projectiles.TryGetValue((f, k), out var p) ? p : projectiles[(Faction.Nairan, k)];
    }

    /// <summary>Side of a production button's picture, in pixels.</summary>
    public const int IconSize = 32;
    /// <summary>The production buttons' pictures, by look, made as the game loads: no button draws or scales one.</summary>
    static readonly Dictionary<Look, Texture2D> icons = [];

    public static Texture2D? ShipIcon(Faction f, ShipClass c) => ships.TryGetValue((f, c), out var l) ? icons.GetValueOrDefault(l) : null;

    public static Texture2D? StationIcon(Faction f, int level) =>
        stations.TryGetValue((f, Math.Clamp(level, 1, Station.Levels.Count)), out var l) ? icons.GetValueOrDefault(l) : null;

    /// <summary>A building's picture at a level (its first if it has no such level); the star lance's for it.</summary>
    public static Texture2D? BuildingIcon(Faction f, BuildableType type, int level = 1)
    {
        var top = 1 + (Buildables.Defs[type].Tiers?.Count ?? 0);
        var look = type == BuildableType.StarLance ? lances.GetValueOrDefault(f) : buildings.GetValueOrDefault((f, type, Math.Clamp(level, 1, top)));
        return look is not null ? icons.GetValueOrDefault(look) : null;
    }

    /// <summary>
    /// A look's picture for the production buttons: the first frames of its layers laid as in
    /// battle, cropped to what shows, then brought near IconSize at a whole scale (each pixel
    /// repeated, or each block of them averaged) so that the pixel art stays sharp; from the smooth
    /// drawings, at whatever scale fits. A look that takes its side's color takes its race's.
    /// </summary>
    static void Icon(Look look, Faction race)
    {
        if (icons.ContainsKey(look)) return;
        var main = look.Layers[^1];
        List<Layer> layers = [.. look.Layers];
        if (look.Rig is { } rig) layers.Add(rig);
        if (look.Gun is { } gun) layers.Add(gun);
        if (layers.Any(l => PixelsOf(l.Key) is null)) return;
        // Each layer's texture pixels against the main one's, as LayerScale sizes them in battle.
        var unit = main.Size / OpaqueSize(main.Key);
        var placed = new List<(Image Image, int X, int Y)>();
        var smoothed = layers.All(l => FineOf(l.Key) is not null);
        // The images' pixels per pixel of the sprites.
        var density = smoothed ? Refine.Fineness : 1;
        foreach (var l in layers)
        {
            var s = strips[l.Key];
            using var whole = smoothed ? Image.CreateFromData(PixelsOf(l.Key)!.GetWidth() * density, PixelsOf(l.Key)!.GetHeight() * density, false, Image.Format.Rgba8, FineOf(l.Key)!) : null;
            var (fw, fh) = (s.FrameW * density, s.FrameH * density);
            var img = (whole ?? PixelsOf(l.Key)!).GetRegion(new Rect2I(0, 0, fw, fh));
            var k = l.Size / OpaqueSize(l.Key) / unit;
            if (Math.Abs(k - 1) > 0.01) img.Resize(Math.Max(1, (int)Math.Round(fw * k)), Math.Max(1, (int)Math.Round(fh * k)), smoothed ? Image.Interpolation.Bilinear : Image.Interpolation.Nearest);
            // Offsets are in radii; a main texture pixel is 2 * main.Size / OpaqueSize radii.
            placed.Add((img, (int)Math.Round(l.X / (2 * unit) * density), (int)Math.Round(l.Y / (2 * unit) * density)));
        }
        var w = placed.Max(p => p.Image.GetWidth() + 2 * Math.Abs(p.X));
        var h = placed.Max(p => p.Image.GetHeight() + 2 * Math.Abs(p.Y));
        using var canvas = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        foreach (var (img, x, y) in placed)
        {
            var (iw, ih) = (img.GetWidth(), img.GetHeight());
            canvas.BlendRect(img, new Rect2I(0, 0, iw, ih), new Vector2I((w - iw) / 2 + x, (h - ih) / 2 + y));
            img.Dispose();
        }
        var used = canvas.GetUsedRect();
        if (used.Size.X == 0 || used.Size.Y == 0) return;
        var icon = canvas.GetRegion(used);
        if (look.Tint) Tint(icon, Core.Palette.Hex(Factions.Defs[race].Color));
        var side = Math.Max(icon.GetWidth(), icon.GetHeight());
        if (smoothed)
        {
            // What is clear is black: its color comes from what is round it, or the shrunk edges would darken.
            icon.FixAlphaEdges();
            var fit = IconSize / (double)side;
            icon.Resize(Math.Max(1, (int)Math.Round(icon.GetWidth() * fit)), Math.Max(1, (int)Math.Round(icon.GetHeight() * fit)), Image.Interpolation.Lanczos);
        }
        else if (side <= IconSize)
        {
            var up = IconSize / side;
            if (up > 1) icon.Resize(icon.GetWidth() * up, icon.GetHeight() * up, Image.Interpolation.Nearest);
        }
        else icon = Shrink(icon, (side + IconSize - 1) / IconSize);
        if (Core.Dev.Dump is string into) icon.SavePng($"{into}/icon-{main.Key}{(look.Tint ? "-" + race.ToString().ToLowerInvariant() : "")}.png");
        icons[look] = ImageTexture.CreateFromImage(icon);
        icon.Dispose();
    }

    static void Tint(Image img, Color c)
    {
        var data = img.GetData();
        for (var i = 0; i < data.Length; i += 4)
        {
            data[i] = (byte)(data[i] * c.R);
            data[i + 1] = (byte)(data[i + 1] * c.G);
            data[i + 2] = (byte)(data[i + 2] * c.B);
        }
        img.SetData(img.GetWidth(), img.GetHeight(), false, Image.Format.Rgba8, data);
    }

    /// <summary>An image `d` times smaller: each block of d × d pixels averaged, weighed by how opaque each is.</summary>
    static Image Shrink(Image img, int d)
    {
        var (w, h) = (img.GetWidth(), img.GetHeight());
        var (sw, sh) = ((w + d - 1) / d, (h + d - 1) / d);
        var src = img.GetData();
        var dst = new byte[sw * sh * 4];
        for (var y = 0; y < sh; y++)
        {
            for (var x = 0; x < sw; x++)
            {
                double r = 0, g = 0, b = 0, a = 0;
                for (var j = y * d; j < Math.Min(h, y * d + d); j++)
                {
                    for (var i = x * d; i < Math.Min(w, x * d + d); i++)
                    {
                        var o = (j * w + i) * 4;
                        double alpha = src[o + 3];
                        r += src[o] * alpha;
                        g += src[o + 1] * alpha;
                        b += src[o + 2] * alpha;
                        a += alpha;
                    }
                }
                var q = (y * sw + x) * 4;
                if (a > 0)
                {
                    dst[q] = (byte)(r / a);
                    dst[q + 1] = (byte)(g / a);
                    dst[q + 2] = (byte)(b / a);
                }
                dst[q + 3] = (byte)(a / (d * d));
            }
        }
        img.Dispose();
        return Image.CreateFromData(sw, sh, false, Image.Format.Rgba8, dst);
    }

    /// <summary>The pack sprite of a ship class, for pictures outside the battle (the menu); null for a placeholder.</summary>
    /// <summary>How a class of a race looks: a jump's hologram shows it before the ship is there.</summary>
    public static Look ShipLook(Faction f, ShipClass c) => ships.TryGetValue((f, c), out var look) ? look : ships.TryGetValue((Faction.Klaed, c), out look) ? look : ships[(Faction.Errant, c)];

    /// <summary>How a race's station, or one of its buildings, looks at a level; null where none was drawn.</summary>
    public static Look? StationLook(Faction f, int level) => stations.GetValueOrDefault((f, level));
    public static Look? BuildingLook(Faction f, BuildableType type, int level) => type == BuildableType.StarLance ? lances.GetValueOrDefault(f) : buildings.GetValueOrDefault((f, type, level));

    /// <summary>How a ship's part looks outside the battle (the codex): its race's, by its role and its first weapon; null if none was drawn.</summary>
    public static Look? PartLook(Faction f, HardpointRole role, WeaponDef? weapon) => parts.GetValueOrDefault((f, role, ShipForge.GunOf(weapon, role)));

    public static string? ShipSprite(Faction f, ShipClass c) => ships.TryGetValue((f, c), out var look) && !look.Tint ? look.Layers[0].Key : null;

    public static bool Has(string key) => strips.ContainsKey(key);

    public static int Frames(string key) => strips.TryGetValue(key, out var s) ? s.Frames : 1;

    /// <summary>The smooth drawing of each hull, part and building, as a texture of its sprite's size (CoverPage).</summary>
    static readonly Dictionary<string, AtlasTexture> smooth = [];
    /// <summary>
    /// Whether the smooth drawings were made: with Settings.SmoothHulls off as the game starts, they are
    /// not, which spares a modest machine their time and 110 MB; turned on then, it takes a new start.
    /// </summary>
    static readonly bool Smooth = Core.Settings.Current.SmoothHulls;
    public static readonly bool Military = Core.Settings.Current.Ships == Core.ShipStyle.Military;
    const int JetFrames = 6;
    static readonly Dictionary<string, (byte[] Color, byte[] Facing)> drawn = [];
    /// <summary>Whether hulls are drawn smooth now.</summary>
    public static bool SmoothNow => Smooth && Core.Settings.Current.SmoothHulls;

    /// <summary>The first frame of a sprite, alone: a hull's smooth drawing, unless the player wants pixels.</summary>
    public static Texture2D Frame(string key) =>
        SmoothNow && smooth.TryGetValue(key, out var t) ? t : Plated(key);

    /// <summary>How a sprite is best read when it is not drawn at its own size: a smooth hull between its pixels, pixel art one pixel at a time.</summary>
    public static CanvasItem.TextureFilterEnum Filter(string key) =>
        SmoothNow && smooth.ContainsKey(key) ? CanvasItem.TextureFilterEnum.LinearWithMipmaps : CanvasItem.TextureFilterEnum.Nearest;

    /// <summary>The first frame of a sprite on its page, for what is drawn with the page's material (Plate): it finds the smooth drawing by itself.</summary>
    public static Texture2D Plated(string key)
    {
        if (frame0.TryGetValue(key, out var t)) return t;
        var s = strips[key];
        t = s.Frames > 1 || s.Columns > 0 ? s.FrameTexture(0) : s.Texture;
        frame0[key] = t;
        return t;
    }

    /// <summary>The frames of a strip as an animation, at 12 frames a second unless told otherwise.</summary>
    public static SpriteFrames Anim(string key, bool loop, double fps = 12)
    {
        var name = (key, loop, fps);
        if (anims.TryGetValue(name, out var a)) return a;
        var s = strips[key];
        a = new SpriteFrames();
        a.SetAnimationLoopMode("default", loop ? SpriteFrames.LoopMode.Linear : SpriteFrames.LoopMode.None);
        a.SetAnimationSpeed("default", fps);
        for (var i = 0; i < s.Frames; i++) a.AddFrame("default", s.FrameTexture(i));
        anims[name] = a;
        return a;
    }

    /// <summary>The shots drawn soft (Sim/Bolts.cs), by the key of their strip, all on one texture.</summary>
    static readonly Dictionary<string, SpriteFrames> softShots = [];

    /// <summary>A shot's frames, as the drawing style wants them, and how they are read.</summary>
    public static (SpriteFrames Frames, CanvasItem.TextureFilterEnum Filter) Shot(string key) =>
        SmoothNow && softShots.TryGetValue(key, out var soft) ? (soft, CanvasItem.TextureFilterEnum.LinearWithMipmaps) : (Anim(key, true), CanvasItem.TextureFilterEnum.Nearest);

    /// <summary>
    /// Every shot's strip drawn soft, one under the other on a texture of their own, which passes
    /// for one of the strips' scale (SetSizeOverride): a shot keeps its size and its middle.
    /// </summary>
    static void SoftShots()
    {
        const int K = Bolts.Fineness, Room = 2 * Bolts.Margin;
        var drawn = new List<(string Key, Strip Strip, Image Img)>();
        foreach (var ((_, kind), (key, _)) in projectiles)
        {
            if (!pixels.TryGetValue(key, out var img) || drawn.Exists(d => d.Key == key)) continue;
            var st = strips[key];
            if (img.GetFormat() != Image.Format.Rgba8) img.Convert(Image.Format.Rgba8);
            using var strip = img.GetRegion(new Rect2I(0, 0, st.FrameW * st.Frames, st.FrameH));
            var shape = kind switch { WeaponKind.Torpedo => BoltShape.Torpedo, WeaponKind.Ray => BoltShape.Ray, _ => BoltShape.Drop };
            drawn.Add((key, st, Image.CreateFromData((st.FrameW + Room) * st.Frames * K, (st.FrameH + Room) * K, false, Image.Format.Rgba8,
                Bolts.Build(strip.GetData(), st.FrameW, st.FrameH, st.Frames, shape, drawn.Count))));
        }
        using var sheet = Image.CreateEmpty(drawn.Max(d => d.Img.GetWidth()), drawn.Sum(d => d.Img.GetHeight()), false, Image.Format.Rgba8);
        var texture = new ImageTexture();
        var top = 0;
        foreach (var (key, st, img) in drawn)
        {
            sheet.BlitRect(img, new Rect2I(Vector2I.Zero, img.GetSize()), new Vector2I(0, top * K));
            var frames = softShots[key] = new SpriteFrames();
            frames.SetAnimationLoopMode("default", SpriteFrames.LoopMode.Linear);
            frames.SetAnimationSpeed("default", 12);
            for (var i = 0; i < st.Frames; i++)
                frames.AddFrame("default", new AtlasTexture { Atlas = texture, Region = new Rect2(i * (st.FrameW + Room), top, st.FrameW + Room, st.FrameH + Room) });
            top += st.FrameH + Room;
            img.Dispose();
        }
        if (Core.Dev.Dump is string into) sheet.SavePng($"{into}/shots.png");
        sheet.GenerateMipmaps();
        texture.SetImage(sheet);
        texture.SetSizeOverride(sheet.GetSize() / K);
    }

    /// <summary>A hull's distance field (Sim/DistanceField.cs) and its texture, one byte a pixel.</summary>
    public sealed record HullField(DistanceField Field, ImageTexture Texture);

    /// <summary>Room round a hull's field, in its sprite's pixels: past the shield's line at any zoom.</summary>
    public const int FieldMargin = 16;

    /// <summary>The distance field of a look's first sprite, for the shield along its hull (BattleScreen.Shields.cs).</summary>
    public static HullField? Field(string key) => fields.GetValueOrDefault(key);

    /// <summary>
    /// The fields of the first sprite of every look that may carry a shield: ships, stations,
    /// buildings, star lances, structures. Their pixels read here while they are at hand, the
    /// fields worked out on the other cores as the loading screen goes on, their textures made
    /// back on the main thread.
    /// </summary>
    static async Task HullFields(Func<Task> nextFrame)
    {
        var sprites = new List<(string Key, byte[] Rgba, int W, int H)>();
        var seen = new HashSet<string>();
        foreach (var look in ships.Values.Concat(stations.Values).Concat(buildings.Values).Concat(lances.Values).Concat(structures.Values))
        {
            var key = look.Layers[0].Key;
            if (!seen.Add(key) || !pixels.TryGetValue(key, out var img)) continue;
            var s = strips[key];
            using var frame = img.GetRegion(new Rect2I(0, 0, s.FrameW, s.FrameH));
            sprites.Add((key, frame.GetData(), s.FrameW, s.FrameH));
        }
        var built = new DistanceField[sprites.Count];
        var work = Task.Run(() => Parallel.For(0, sprites.Count, i => built[i] = DistanceField.Build(sprites[i].Rgba, sprites[i].W, sprites[i].H, FieldMargin)));
        while (!work.IsCompleted) await nextFrame();
        await work;
        for (var i = 0; i < sprites.Count; i++)
        {
            using var bytes = Image.CreateFromData(built[i].Width, built[i].Height, false, Image.Format.L8, built[i].Bytes);
            fields[sprites[i].Key] = new HullField(built[i], ImageTexture.CreateFromImage(bytes));
        }
    }

    /// <summary>The relief of the sprites of hulls, parts and buildings (Sim/Relief.cs), kept until Pack lays them on their page.</summary>
    static readonly Dictionary<string, byte[]> reliefs = [];
    /// <summary>The same sprites drawn smooth, and the way they face (Sim/Refine.cs), kept as long.</summary>
    static readonly Dictionary<string, (byte[] Color, byte[] Facing)> fines = [];

    /// <summary>
    /// The relief of every sprite of one frame that ships, parts and structures are drawn with, but
    /// not their flames, and their smooth drawing; worked out on the other cores. The forge draws its
    /// hulls lit from the sun, the packs draw theirs lit from above.
    /// </summary>
    static async Task Reliefs(Func<Task> nextFrame)
    {
        var sprites = new List<(string Key, byte[] Rgba, int W, int H)>();
        var seen = new HashSet<string>();
        foreach (var look in ships.Values.Concat(parts.Values).Concat(hardpoints.Values).Concat(stations.Values).Concat(buildings.Values).Concat(lances.Values).Concat(structures.Values).Concat(tackles.Values).Concat(Rocks()))
        {
            foreach (var key in look.Layers.Select(l => l.Key).Append(look.Gun?.Key).Append(look.Rig?.Key))
            {
                if (key is null || !strips.TryGetValue(key, out var st) || st.Frames != 1 || !pixels.TryGetValue(key, out var img) || !seen.Add(key)) continue;
                if (img.GetFormat() != Image.Format.Rgba8) img.Convert(Image.Format.Rgba8);
                sprites.Add((key, img.GetData(), img.GetWidth(), img.GetHeight()));
            }
        }
        var built = new byte[sprites.Count][];
        var fine = new (byte[] Color, byte[] Facing)[Smooth ? sprites.Count : 0];
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var work = Task.Run(() => Parallel.For(0, sprites.Count, i =>
        {
            var (key, rgba, w, h) = sprites[i];
            var lit = key.StartsWith("gen-", StringComparison.Ordinal);
            built[i] = Relief.Build(rgba, w, h, lit, i);
            if (Smooth) fine[i] = drawn.TryGetValue(key, out var own) ? own : Refine.Build(rgba, w, h, lit, i);
        }));
        while (!work.IsCompleted) await nextFrame();
        await work;
        for (var i = 0; i < sprites.Count; i++)
        {
            reliefs[sprites[i].Key] = built[i];
            if (Smooth) fines[sprites[i].Key] = fine[i];
            Plating.KeepBurn(sprites[i].Key, built[i], sprites[i].W);
        }
        if (Core.Dev.Measure || Core.Dev.Start == "stress") GD.Print($"hulls: relief{(Smooth ? " and smooth drawing" : "")} of {sprites.Count} sprites in {clock.ElapsedMilliseconds} ms");
    }

    /// <summary>The material a sprite of a battle is drawn with, lit and charred (Plating): its page's.</summary>
    public static Material? Plate(string key) => strips.TryGetValue(key, out var s) ? Plating.Of(s.Texture) : null;

    public static Material? StillPlate(string key) => strips.TryGetValue(key, out var s) ? Plating.Still(s.Texture) : null;

    public static Material? PartPlate(string key) => strips.TryGetValue(key, out var s) ? Plating.Part(s.Texture) : null;

    public static Material? ShadowPlate(string key) => strips.TryGetValue(key, out var s) ? Plating.Shadow(s.Texture) : null;

    /// <summary>The texture a sprite's first frame is in (Frame), and its corner there, in pixels.</summary>
    public static (Texture2D Page, Vector2 Corner)? PageOf(string key) =>
        !strips.TryGetValue(key, out var s) ? null : (Frame(key) is AtlasTexture a ? a.Atlas : s.Texture, new Vector2(s.X, s.Y));

    /// <summary>A frame's size, in pixels.</summary>
    public static int? FrameHeight(string key) => strips.TryGetValue(key, out var s) ? s.FrameH : null;
    public static int? FrameWidth(string key) => strips.TryGetValue(key, out var s) ? s.FrameW : null;

    /// <summary>
    /// Longest side of the opaque part of a sprite's first frame, in texture pixels. Pack
    /// sprites leave a lot of empty room around the ship, so sizes are matched on this. Worked
    /// out for every sprite as the game loads, while their pixels are at hand.
    /// </summary>
    public static double OpaqueSize(string key)
    {
        if (opaque.TryGetValue(key, out var hit)) return hit;
        var s = strips[key];
        if (!pixels.TryGetValue(key, out var img)) return opaque[key] = Math.Max(s.FrameW, s.FrameH);
        using var frame = img.GetRegion(new Rect2I(0, 0, s.FrameW, s.FrameH));
        var data = frame.GetData();
        var stride = s.FrameW;
        int minX = s.FrameW, minY = s.FrameH, maxX = -1, maxY = -1;
        for (var y = 0; y < s.FrameH; y++)
        {
            for (var x = 0; x < s.FrameW; x++)
            {
                if (data[(y * stride + x) * 4 + 3] <= 16) continue;
                minX = Math.Min(minX, x);
                maxX = Math.Max(maxX, x);
                minY = Math.Min(minY, y);
                maxY = Math.Max(maxY, y);
            }
        }
        double size = maxX < 0 ? Math.Max(s.FrameW, s.FrameH) : Math.Max(maxX - minX + 1, maxY - minY + 1);
        opaque[key] = size;
        if (maxX >= 0) boxes[key] = new Rect2I(minX, minY, maxX - minX + 1, maxY - minY + 1);
        return size;
    }

    /// <summary>The opaque part of a sprite's first frame, in texture pixels: a turret's barrels are the front half of it (BattleScreen.Abilities.cs).</summary>
    public static Rect2I? OpaqueBox(string key) => boxes.TryGetValue(key, out var b) ? b : null;

    /// <summary>
    /// Where a ship's engine flames leave its hull, in the pixels of its sprite: each nozzle's
    /// middle and width, the row its flames start from (Top) and the row past the last one any frame
    /// draws (End). An afterburner draws what lies under Top longer (BattleScreen.Abilities.cs).
    /// </summary>
    public sealed record Flame(int Top, int End, IReadOnlyList<(double X, double W)> Nozzles);

    /// <summary>The flames of an engine strip, by its key; none when it is not drawn over a hull of its size.</summary>
    public static Flame? FlameOf(string engineKey) => flames.GetValueOrDefault(engineKey);

    /// <summary>
    /// Each ship's engine flames found while the pixels are at hand: the pixels its strip draws,
    /// in any frame, where its hull draws nothing; each nozzle a run of columns, its top where its
    /// flame first shows. With Smooth, the strip is then drawn again (Sim/Plume.cs).
    /// </summary>
    static void Flames()
    {
        foreach (var look in ships.Values)
        {
            if (look.Engine is not string ek || flames.ContainsKey(ek) || !pixels.TryGetValue(ek, out var eng) || !pixels.TryGetValue(look.Layers[0].Key, out var hullImg)) continue;
            var (es, hs) = (strips[ek], strips[look.Layers[0].Key]);
            var (w, h) = (hs.FrameW, hs.FrameH);
            if (es.FrameW != w || es.FrameH != h) continue;
            if (eng.GetFormat() != Image.Format.Rgba8) eng.Convert(Image.Format.Rgba8);
            if (hullImg.GetFormat() != Image.Format.Rgba8) hullImg.Convert(Image.Format.Rgba8);
            using var hullFrame = hullImg.GetRegion(new Rect2I(0, 0, w, h));
            var hull = hullFrame.GetData();
            var lit = new bool[w * h];
            var end = -1;
            for (var f = 0; f < es.Frames; f++)
            {
                using var frame = eng.GetRegion(new Rect2I(f * w, 0, w, h));
                var px = frame.GetData();
                for (var i = 0; i < w * h; i++)
                {
                    if (px[i * 4 + 3] > 40) end = Math.Max(end, i / w + 1);
                    if (px[i * 4 + 3] > 60 && hull[i * 4 + 3] < 40) lit[i] = true;
                }
            }
            var tops = new int[w];
            for (var x = 0; x < w; x++)
            {
                tops[x] = -1;
                for (var y = 0; y < h; y++)
                {
                    if (!lit[y * w + x]) continue;
                    tops[x] = y;
                    break;
                }
            }
            var nozzles = new List<(double X, double W)>();
            var top = int.MaxValue;
            for (var x = 0; x < w;)
            {
                if (tops[x] < 0)
                {
                    x++;
                    continue;
                }
                var x1 = x;
                var t = tops[x];
                while (x1 + 1 < w && tops[x1 + 1] >= 0) t = Math.Min(t, tops[++x1]);
                nozzles.Add(((x + x1 + 1) / 2.0, x1 - x + 1));
                top = Math.Min(top, t);
                x = x1 + 1;
            }
            if (nozzles.Count == 0 || end <= top) continue;
            flames[ek] = new Flame(top, end, nozzles);
            // Drawn again as jets, before Pack lays them on their page.
            if (Smooth) eng.SetData(eng.GetWidth(), h, false, Image.Format.Rgba8, Plume.Build(eng.GetData(), w, h, eng.GetWidth() / w, tops));
        }
    }


    /// <summary>Width of the textures Pack fills; their height is what they hold.</summary>
    const int PageSize = 4096;
    /// <summary>Transparent pixels between two sprites of a page.</summary>
    const int PagePadding = 2;

    static IEnumerable<Look> Rocks() => [new Look([.. Asteroids.Select(k => new Layer(k, 1))], null, false)];

    /// <summary>
    /// What a battle draws by the hundred, gathered into a few large textures: the layers, engine
    /// flames and guns of every ship, part and structure, and the shots. The renderer draws a run
    /// of sprites of one texture at once, but a battle's draw order mixes them: each ship's engine
    /// flames, then its hull, then the next ship's, each of its own texture, made a thousand-ship
    /// battle 2 400 draw calls. Each sprite keeps its frames' pixels as they were, laid out in rows
    /// when a strip is wider than a page, with room around it: drawn, it looks the same.
    /// </summary>
    static void Pack()
    {
        var keys = new List<string>();
        var seen = new HashSet<string>();
        var engines = new HashSet<string>();
        void Want(string? key)
        {
            if (key is not null && strips.TryGetValue(key, out var st) && pixels.TryGetValue(key, out var img) && (st.Frames == 1 ? img.GetWidth() : st.FrameW) + 2 * PagePadding <= PageSize && seen.Add(key)) keys.Add(key);
        }
        foreach (var look in ships.Values.Concat(parts.Values).Concat(hardpoints.Values).Concat(stations.Values).Concat(buildings.Values).Concat(lances.Values).Concat(structures.Values).Concat(tackles.Values).Concat(Rocks()))
        {
            foreach (var l in look.Layers) Want(l.Key);
            Want(look.Engine);
            if (look.Engine is not null) engines.Add(look.Engine);
            Want(look.Gun?.Key);
            Want(look.Rig?.Key);
        }
        foreach (var (key, _) in projectiles.Values) Want(key);
        // The tallest first, each as high up as it finds room: each strip a block of rows of frames. A
        // sprite of one frame was drawn whole, whatever frame size it declares: it goes whole. Those
        // with a relief before the others, on rows of their own: the relief's texture stops after them.
        var blocks = keys.Select(k =>
        {
            var st = strips[k];
            if (st.Frames == 1) st = st with { FrameW = pixels[k].GetWidth(), FrameH = pixels[k].GetHeight() };
            else if (engines.Contains(k)) st = st with { Inked = InkOf(pixels[k], st) };
            var ink = st.Ink.Size;
            var columns = Math.Min(st.Frames, (PageSize - 2 * PagePadding) / ink.X);
            var rows = (st.Frames + columns - 1) / columns;
            return (Key: k, Strip: st, Columns: columns, W: columns * ink.X + 2 * PagePadding, H: rows * ink.Y + 2 * PagePadding);
        }).Where(b => b.H <= PageSize).OrderByDescending(b => reliefs.ContainsKey(b.Key)).ThenByDescending(b => b.H).ThenBy(b => b.Key, StringComparer.Ordinal).ToList();
        var pages = new List<List<(string Key, Strip Strip, int Columns, int X, int Y)>>();
        var heights = new List<int>();
        // How far down the page is taken, by columns of `Grain` pixels.
        const int Grain = 4;
        var taken = new int[PageSize / Grain];
        var raised = true;
        foreach (var b in blocks)
        {
            if (raised && !reliefs.ContainsKey(b.Key))
            {
                raised = false;
                Array.Fill(taken, taken.Max());
            }
            var wide = (b.W + Grain - 1) / Grain;
            var (at, y) = (0, int.MaxValue);
            for (var i = 0; i + wide <= taken.Length; i++)
            {
                var top = taken.AsSpan(i, wide);
                var under = 0;
                foreach (var t in top) under = Math.Max(under, t);
                if (under < y) (at, y) = (i, under);
            }
            if (pages.Count == 0 || y + b.H > PageSize)
            {
                pages.Add([]);
                heights.Add(0);
                Array.Clear(taken);
                (at, y) = (0, 0);
            }
            pages[^1].Add((b.Key, b.Strip, b.Columns, at * Grain + PagePadding, y + PagePadding));
            heights[^1] = Math.Max(heights[^1], y + b.H);
            Array.Fill(taken, y + b.H, at, wide);
        }
        var replaced = blocks.Select(b => b.Strip.Texture).ToHashSet();
        for (var p = 0; p < pages.Count; p++)
        {
            using var page = Image.CreateEmpty(PageSize, heights[p], false, Image.Format.Rgba8);
            foreach (var (key, st, columns, px, py) in pages[p])
            {
                var img = pixels[key];
                if (img.GetFormat() != Image.Format.Rgba8) img.Convert(Image.Format.Rgba8);
                for (var i = 0; i < st.Frames; i++)
                    page.BlitRect(img, new Rect2I(i * st.FrameW + st.Ink.Position.X, st.Ink.Position.Y, st.Ink.Size), new Vector2I(px + i % columns * st.Ink.Size.X, py + i / columns * st.Ink.Size.Y));
            }
            var texture = ImageTexture.CreateFromImage(page);
            CoverPage(texture, pages[p].Where(b => reliefs.ContainsKey(b.Key)).Select(b => (b.Key, b.Strip.FrameW, b.Strip.FrameH, b.X, b.Y)).ToList());
            foreach (var (key, st, columns, px, py) in pages[p])
            {
                strips[key] = st with { Texture = texture, X = px, Y = py, Columns = columns };
                // Whatever was handed out of the old texture while loading is made again from the page.
                frame0.Remove(key);
                foreach (var name in anims.Keys.Where(n => n.Key == key).ToList()) anims.Remove(name);
            }
        }
        // The textures they came from are let go now, rather than whenever the garbage collector gets
        // to them: on the graphics card they doubled the sprites. Not one another sprite still uses.
        foreach (var s in strips.Values) replaced.Remove(s.Texture);
        foreach (var t in replaced) t.Dispose();
        if (Core.Dev.Measure || Core.Dev.Start == "stress")
            GD.Print($"atlas: {blocks.Count} sprites of {keys.Count}, {blocks.Sum(b => (double)b.W * b.H) / 1e6:F1} Mpx, in {pages.Count} pages of {PageSize} x {string.Join(", ", heights)}; {replaced.Count} textures let go");
    }

    static Rect2I InkOf(Image strip, Strip st)
    {
        var whole = new Rect2I(0, 0, st.FrameW, st.FrameH);
        Rect2I? ink = null;
        for (var i = 0; i < st.Frames; i++)
        {
            using var frame = strip.GetRegion(new Rect2I(i * st.FrameW, 0, st.FrameW, st.FrameH));
            var used = frame.GetUsedRect();
            if (used.HasArea()) ink = ink?.Merge(used) ?? used;
        }
        return ink?.Grow(1).Intersection(whole) ?? new Rect2I(0, 0, 1, 1);
    }

    /// <summary>
    /// The reliefs of a page's sprites and their smooth drawings, laid out as they are on it, down to
    /// the last one and a row of flat below. The smooth ones pass for textures of the page's scale
    /// (SetSizeOverride): what is drawn with them keeps its size.
    /// </summary>
    static void CoverPage(Texture2D page, List<(string Key, int W, int H, int X, int Y)> sprites)
    {
        const int K = Refine.Fineness;
        var rows = sprites.Count == 0 ? 1 : sprites.Max(s => s.Y + s.H) + 1;
        ImageTexture Fine(Color empty, Image.Format format, Func<string, byte[]> of)
        {
            using var img = Image.CreateEmpty(PageSize * K, rows * K, false, format);
            img.Fill(empty);
            foreach (var (key, w, h, x, y) in sprites)
            {
                using var one = Image.CreateFromData(w * K, h * K, false, format, of(key));
                img.BlitRect(one, new Rect2I(0, 0, w * K, h * K), new Vector2I(x * K, y * K));
            }
            img.GenerateMipmaps();
            return ImageTexture.CreateFromImage(img);
        }
        var bumps = new byte[PageSize * rows * 4];
        for (var i = 0; i < bumps.Length; i += 4) Relief.Flat.CopyTo(bumps, i);
        foreach (var (key, w, h, x, y) in sprites)
            for (var row = 0; row < h; row++) Array.Copy(reliefs[key], row * w * 4, bumps, ((y + row) * PageSize + x) * 4, w * 4);
        // When a hull burns, carried a pixel past its edge: read between pixels, it must not turn there
        // into what never burns. Nothing is drawn there, so nothing else sees it.
        var turns = (byte[])bumps.Clone();
        for (var i = PageSize + 1; i < PageSize * (rows - 1) - 1; i++)
        {
            if (turns[i * 4 + 3] < 255) continue;
            var near = Math.Min(Math.Min(turns[i * 4 - 1], turns[i * 4 + 7]), Math.Min(turns[(i - PageSize) * 4 + 3], turns[(i + PageSize) * 4 + 3]));
            bumps[i * 4 + 3] = near;
        }
        using var relief = Image.CreateFromData(PageSize, rows, false, Image.Format.Rgba8, bumps);
        if (!Smooth)
        {
            Plating.Cover(page, relief);
            return;
        }
        var fine = Fine(Colors.Transparent, Image.Format.Rgba8, key => fines[key].Color);
        Plating.Cover(page, relief, fine, Fine(Color.Color8(128, 128, 0), Image.Format.Rg8, key => fines[key].Facing));
        fine.SetSizeOverride(new Vector2I(PageSize, rows));
        foreach (var (key, w, h, x, y) in sprites) smooth[key] = new AtlasTexture { Atlas = fine, Region = new Rect2(x, y, w, h) };
    }

    static void Add(string key, Image img, int frameW, int frameH, int frames)
    {
        strips[key] = new Strip(ImageTexture.CreateFromImage(img), frameW, frameH, frames);
        pixels[key] = img;
    }

    /// <summary>
    /// The classes the packs lack, and all of the Errants', drawn from scratch in the packs' style
    /// (ShipForge): hull and engine flames, registered as the class's look for that faction.
    /// </summary>
    static void Forged(Faction f, ShipClass c, ShipForge.Sprites? sprites)
    {
        if (sprites is not { } s) return;
        var key = $"gen-{f.ToString().ToLowerInvariant()}-{c.ToString().ToLowerInvariant()}";
        var (w, h) = (s.Hull.GetWidth(), s.Hull.GetHeight());
        Add($"{key}-base", s.Hull, w, h, 1);
        Add($"{key}-engine", s.Engine, w, h, s.EngineFrames);
        if (Core.Dev.Dump is string dir)
        {
            foreach (var part in new[] { "base", "engine" }) pixels[$"{key}-{part}"].SavePng($"{dir}/{key}-{part}.png");
        }
        ships[(f, c)] = new Look([new Layer($"{key}-base", 1.25)], $"{key}-engine", false);
    }

    static void Launched(Faction f, ShipClass c, Warship s, byte[] flames)
    {
        var key = $"gen-{f.ToString().ToLowerInvariant()}-{c.ToString().ToLowerInvariant()}-hull";
        Add($"{key}-base", Image.CreateFromData(s.W, s.H, false, Image.Format.Rgba8, s.Sprite), s.W, s.H, 1);
        Add($"{key}-engine", Image.CreateFromData(s.W * JetFrames, s.H, false, Image.Format.Rgba8, flames), s.W, s.H, JetFrames);
        if (Smooth) drawn[$"{key}-base"] = (s.Color, s.Facing);
        if (Core.Dev.Dump is string dir) pixels[$"{key}-base"].SavePng($"{dir}/{key}-base.png");
        ships[(f, c)] = new Look([new Layer($"{key}-base", OpaqueSize($"{key}-base") / (s.PerUnit * 2 * Ships.Defs[c].Radius))], $"{key}-engine", false);
    }

    // Effect textures, white or colored, drawn once.

    static Image Radial(int size, params (double At, Color Color)[] stops)
    {
        var img = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        var r = size / 2.0;
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var t = Math.Min(1, Math.Sqrt((x + 0.5 - r) * (x + 0.5 - r) + (y + 0.5 - r) * (y + 0.5 - r)) / r);
                var k = 1;
                while (k < stops.Length - 1 && stops[k].At < t) k++;
                var (a, b) = (stops[k - 1], stops[k]);
                img.SetPixel(x, y, a.Color.Lerp(b.Color, (float)Math.Clamp((t - a.At) / (b.At - a.At), 0, 1)));
            }
        }
        return img;
    }

    static Image Shot(int w, int h)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        var r = Math.Min(w, h) / 2.0;
        for (var y = 0; y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                // A rounded rectangle: the corners outside their quarter circle stay clear.
                var cx = Math.Clamp(x + 0.5, r, w - r);
                var cy = Math.Clamp(y + 0.5, r, h - r);
                if ((x + 0.5 - cx) * (x + 0.5 - cx) + (y + 0.5 - cy) * (y + 0.5 - cy) <= r * r) img.SetPixel(x, y, Colors.White);
            }
        }
        return img;
    }

    static void MakeEffects()
    {
        var white = Colors.White;
        var clear = new Color(1, 1, 1, 0);
        Add("fog-brush", Radial(256, (0, white), (0.8, white), (1, clear)), 256, 256, 1);
        Add("ph-spark", Radial(8, (0, white), (1, clear)), 8, 8, 1);
        // The terrain's clouds (Battle/BattleScreen.Terrain.cs), tinted and drawn smoothed.
        Add("ph-cloud", Radial(96, (0, white), (0.45, new Color(1, 1, 1, 0.55f)), (1, clear)), 96, 96, 1);
        Add("ph-boom", Radial(64, (0, new Color(1, 1, 230 / 255f, 1)), (0.35, new Color(1, 190 / 255f, 90 / 255f, 0.9f)), (1, new Color(1, 80 / 255f, 20 / 255f, 0))), 64, 64, 1);
        Add("ph-shot-bullet", Shot(3, 6), 3, 6, 1);
        Add("ph-shot-laser", Shot(2, 14), 2, 14, 1);
        Add("ph-shot-torpedo", Shot(5, 10), 5, 10, 1);
        Add("ph-shot-ray", Shot(4, 24), 4, 24, 1);
    }
}
