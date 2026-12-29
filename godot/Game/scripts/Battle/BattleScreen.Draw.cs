// What the battle view draws: ships and structures, shots, effects, overlays and the fog of
// war. Port of the drawing half of src/scenes/BattleScene.ts.
using Godot;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;
using SandboxShip.Ui;

namespace SandboxShip.Battle;

public partial class BattleScreen
{
    sealed class View
    {
        public required Node2D Root;
        public CanvasItem? Engine;
        public required Look Look;
        /// <summary>Scale of the first layer, shared by the engine's animation.</summary>
        public double Scale;
        /// <summary>Its motion and its damage (BattleScreen.Burn.cs).</summary>
        public readonly Condition Wear = new();
        /// <summary>Level it was drawn at: a platform looks its level.</summary>
        public int Level;
        /// <summary>A part of a ship (not of a station): hidden from afar, turning with its ship.</summary>
        public bool ShipPart;
        /// <summary>What turns over a building: its gun, aimed where it shoots, or a mine's drill, spinning.</summary>
        public Node2D? Gun;
        public bool Spin, Arm;
        public float GunRotation;
        /// <summary>What moves over a building on its own (ShipForge.BuildingRig), and how much of the building was last shown up.</summary>
        public Node2D? Rig;
        public float Raised = 1;
        /// <summary>Its next level going up over it (BattleScreen.Works.cs).</summary>
        public Site? Site;
        // What the nodes were last given: a write that changes nothing still costs a call into
        // the engine and a transform update, for every entity every frame. Node defaults first.
        public Vector2 Position;
        public float Rotation, Alpha = 1, Grow = 1, Stretch = 1;
        public bool Shown = true, EngineOn = true;
        /// <summary>
        /// A ship's shadow, cast aside as if lit from the top left. Craft fly high and cast it
        /// far, over the hulls they pass; the others ride low.
        /// </summary>
        public Node2D? Shadow;
        public Vector2 ShadowAt;
        public bool ShadowOn = true;
        /// <summary>What the shadow was last placed for (rotation, scale, roll, stretch, height): unchanged, it stays.</summary>
        public (float Rotation, float Grow, float Roll, float Stretch, float Lift) ShadowFor = (float.NaN, 0, 0, 0, 0);
        /// <summary>How far its shadow falls at full height, in world pixels.</summary>
        public double Height;
        /// <summary>Its turn rate, smoothed, and how far it banks at its fastest: its sprite narrows as it rolls into a turn.</summary>
        public double Turn, MaxTurn;
        public float Roll = 1, MaxRoll;
        /// <summary>The SyncViews pass it was last drawn in: one missed, its turn starts afresh.</summary>
        public int Synced;
        /// <summary>Its shield along the hull, made the first time it is struck (BattleScreen.Shields.cs).</summary>
        public ShieldFx? Shield;
        /// <summary>Its hull's sprites, which ripple as it cloaks; and its abilities' effects, made the first time one shows (BattleScreen.Abilities.cs).</summary>
        public readonly List<CanvasItem> Hull = [];
        public HullFx? Fx;
        /// <summary>How much darker it is drawn: stunned, it and its parts go dim.</summary>
        public float Dark;
        /// <summary>The opaque part of its sprites in its own frame, before it turns or banks (HullBox), for the radius it was worked out at.</summary>
        public Rect2? Box;
        public double BoxRadius = double.NaN;
    }

    /// <summary>A shot's sprite, and the frame it was last seen alive.</summary>
    sealed class Shot(AnimatedSprite2D img)
    {
        public readonly AnimatedSprite2D Img = img;
        public int Seen;
        public float Rotation = float.NaN;
        public bool Shown = true;
        /// <summary>Seconds since its motor's last puff (BattleScreen.Burn.cs).</summary>
        public double SmokeOwed;
    }

    /// <summary>When each ship of the reserve came out of hyperspace, by id: it races in to its point (BattleScreen.Reserve.cs).</summary>
    readonly Dictionary<int, double> arrivals = [];
    /// <summary>When each selected unit was picked, by id: its corners close in on it (Brackets).</summary>
    readonly Dictionary<int, double> selectedSince = [];
    /// <summary>When each launched craft took off, by id: it climbs to its height.</summary>
    readonly Dictionary<int, double> climbs = [];
    const double ClimbMs = 900;
    /// <summary>Where shadows fall, from a light at the top left, per world pixel of height.</summary>
    static readonly Vector2 ShadowFall = new Vector2(0.55f, 0.85f).Normalized();
    static readonly Color ShadowTint = new(0, 0, 0, 0.42f);
    /// <summary>Counts SyncViews passes (see View.Synced).</summary>
    int syncPass;
    /// <summary>Medium and large ships seen on screen in the last SyncViews pass, and whether that made a crowd whose turrets are left out (Crowd).</summary>
    int shipsOnScreen;
    bool crowded;

    /// <summary>Something shown for a moment: drawn every frame with its progress, 0 to 1.</summary>
    sealed record Transient(double Start, double Duration, Action<DrawCanvas, double> Paint, Action? Done = null);

    /// <summary>Sprites face up; a sim angle of 0 points right.</summary>
    const double Facing = Math.PI / 2;
    const int MaxSparks = 120;
    /// <summary>Ability names floating up at once, at most.</summary>
    const int MaxCallouts = 10;
    /// <summary>Below this share of its hull, a ship or structure smokes.</summary>
    const double Smoking = 0.35;
    /// <summary>World pixels per fog texel: drawn small and stretched with smoothing, its edges blur.</summary>
    const int FogCell = 16;
    /// <summary>The light fog's (Settings.Fog): fewer texels to draw into the mask, its edges a little softer.</summary>
    const int LightFogCell = 32;
    /// <summary>Frames between two drawings of the fog mask, fine and light.</summary>
    const int FogEvery = 2, LightFogEvery = 4;

    /// <summary>
    /// Draw order, as the web version's depths, with a band of its own for the craft flying over the ships.
    /// The craft and the shots sit above the hull of the biggest ship (the Colossus),
    /// or they would fly under it.
    /// </summary>
    static class Depth
    {
        public const double Field = 0, Structure = 10, Hardpoint = 12, Ship = 20, Craft = 34, Shot = 36, Fx = 40, Fog = 45, Overlay = 50;
        public static int Z(double depth) => (int)Math.Round(depth * 50);

        /// <summary>
        /// A ship's hull: craft over every ship, the others by size, two steps apart so that each
        /// ship's parts (one step up) sit on it and under any bigger ship.
        /// </summary>
        public static int Hull(Entity ship) => ship.Size == SizeClass.Small ? Z(Craft) : Z(Ship) + 2 * (int)Math.Round(ship.Radius);
    }

    static readonly Dictionary<WeaponKind, Sound> ShotSound = new()
    {
        [WeaponKind.Bullet] = Sound.Bullet, [WeaponKind.Laser] = Sound.Laser, [WeaponKind.Torpedo] = Sound.Torpedo, [WeaponKind.Ray] = Sound.Ray,
        // Not in the web version; a beam is heard as a held hum (SyncShots), a burst cannon's rounds by their speed.
        [WeaponKind.Missile] = Sound.Missile, [WeaponKind.Ion] = Sound.Ion, [WeaponKind.Beam] = Sound.Beam,
    };

    /// <summary>A railgun's slug, told from the other bullets by its speed, all a shot carries over the network (Weapons.RailRoundSpeed).</summary>
    static bool IsRailRound(Projectile p) =>
        p.Kind == WeaponKind.Bullet && p.Vx * p.Vx + p.Vy * p.Vy > Weapons.RailRoundSpeed * Weapons.RailRoundSpeed;

    /// <summary>A shot's sound: a railgun's slug and a burst cannon's bullet are told from flak's by their speed.</summary>
    static Sound ShotSoundOf(Projectile p) =>
        IsRailRound(p) ? Sound.Rail
        : p.Kind == WeaponKind.Bullet && p.Vx * p.Vx + p.Vy * p.Vy > Weapons.BurstRoundSpeed * Weapons.BurstRoundSpeed ? Sound.Burst
        : ShotSound[p.Kind];

    static readonly Color IonTint = Palette.Hex(0x8fe8ff);
    static readonly Color RailTint = Palette.Hex(0xd8eeff);
    Node2D worldRoot = null!;
    Node2D viewsRoot = null!;
    readonly Dictionary<int, View> views = [];
    readonly Dictionary<int, Shot> shots = [];
    /// <summary>Counts SyncShots calls: shots not stamped with the current one are gone.</summary>
    int shotFrame;
    /// <summary>One batch for the shapes of every layer, filled and sent by each in turn.</summary>
    readonly ShapeBatch shapes = new();
    readonly Stack<AnimatedSprite2D> shotPool = [];
    DrawCanvas overlay = null!, lod = null!, fx = null!, trails = null!, craftTrails = null!, jumps = null!, riftLayer = null!, heatLayer = null!, worksLayer = null!, transientsFx = null!, transientsTop = null!, lamps = null!, partLamps = null!;
    readonly List<Transient> fxList = [], topList = [];
    int callouts;
    /// <summary>
    /// Sparks of the hits, drawn from a plain list rather than as moments of their own: a big
    /// battle has a hundred a second, and a moment costs a few objects to make.
    /// </summary>
    readonly List<(double X, double Y, double Start)> sparkList = [];
    const double SparkMs = 160;
    /// <summary>The one animation of a strip's frames, named once: a string where Godot wants a StringName makes a new one at every call.</summary>
    static readonly StringName DefaultAnim = "default";
    /// <summary>Highest projectile id already heard: newer ones are new shots.</summary>
    int lastShot;
    /// <summary>Recent callouts: a group casting the same ability at once gets a single one.</summary>
    readonly List<(AbilityId Id, double X, double Y, double Time)> recent = [];
    SubViewport fogMask = null!;
    int fogFrame;
    /// <summary>World pixels per texel of the fog mask as it is now: FogCell, or LightFogCell.</summary>
    int fogCell = FogCell;
    DrawCanvas fogBrushes = null!;
    Sprite2D fogVeil = null!;

    const string FogShader = """
        shader_type canvas_item;
        uniform vec4 veil : source_color = vec4(0.0196, 0.0235, 0.0392, 0.75);
        void fragment() {
            // Past the mask, nobody sees: the veil reaches further than the map for a view zoomed out beyond it.
            float seen = all(equal(UV, clamp(UV, vec2(0.0), vec2(1.0)))) ? texture(TEXTURE, UV).a : 0.0;
            COLOR = vec4(veil.rgb, veil.a * (1.0 - seen));
        }
        """;

    /// <summary>What its layer draws, in white with its own alpha: a hull's silhouette, white-hot.</summary>
    const string HeatShader = """
        shader_type canvas_item;
        void fragment() {
            COLOR.rgb = vec3(1.0);
        }
        """;

    DrawCanvas Layer(double depth, string name, Action<DrawCanvas> paint)
    {
        var c = new DrawCanvas
        {
            ZIndex = Depth.Z(depth),
            Batch = shapes,
            OnDraw = g =>
            {
                var t = StressProbe.Start();
                paint(g);
                StressProbe.Stop(name, t);
            },
        };
        worldRoot.AddChild(c);
        return c;
    }

    void BuildWorldView()
    {
        worldRoot = new Node2D();
        AddChild(worldRoot);
        DrawFields();
        BuildTerrainView();
        viewsRoot = new Node2D();
        worldRoot.AddChild(viewsRoot);
        // A capital's rift under the ships and their trails, its heat over them.
        riftLayer = Layer(Depth.Ship - 1.5, "rifts", DrawRifts);
        // Levels under way over the structures and their parts, under the ships.
        worksLayer = Layer(Depth.Ship - 1.6, "works", DrawCrews);
        crewsRoot = new Node2D { ZIndex = Depth.Z(Depth.Ship - 1.8) };
        worldRoot.AddChild(crewsRoot);
        trails = Layer(Depth.Ship - 1, "trails", g => DrawTrails(g, false));
        jumps = Layer(Depth.Fx - 0.5, "jumps", DrawJumps);
        heatLayer = Layer(Depth.Fx - 0.5, "heat", DrawHeat);
        heatLayer.Material = new ShaderMaterial { Shader = new Shader { Code = HeatShader } };
        craftTrails = Layer(Depth.Craft - 0.1, "trails", g => DrawTrails(g, true));
        trails.TextureFilter = craftTrails.TextureFilter = SpriteBatch.Filter;
        // Over the structures and under their parts; over the parts and under the ships.
        lamps = Layer(Depth.Structure + 1, "lamps", g => DrawLamps(g, false));
        partLamps = Layer(Depth.Hardpoint + 0.5, "lamps", g => DrawLamps(g, true));
        lod = Layer(Depth.Shot, "lod", DrawLod);
        fx = Layer(Depth.Fx, "effects", DrawEffects);
        BuildAbilityLayers();
        BuildStrikeLayers();
        transientsFx = Layer(Depth.Fx, "transients", g =>
        {
            PaintTransients(g, fxList);
            PaintSparks(g);
        });
        // Hulls drawn apart from their own material: a swarm withering, a jump's hologram.
        if (Assets.SmoothNow) transientsFx.TextureFilter = jumps.TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps;
        transientsTop = Layer(Depth.Overlay, "transients", g => PaintTransients(g, topList));
        overlay = Layer(Depth.Overlay, "overlay", DrawOverlay);
        BuildModeView();
        BuildBurnLayers();
        BuildLightLayers();
        // A dark veil over the whole map, with holes where the player's units see: the holes are
        // drawn white into a small mask, which the veil's shader turns into clear spots.
        fogCell = Settings.Current.Fog == FogQuality.Light ? LightFogCell : FogCell;
        fogMask = new SubViewport
        {
            Size = FogSize(), TransparentBg = true, Disable3D = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always, CanvasItemDefaultTextureFilter = Viewport.DefaultCanvasItemTextureFilter.Linear,
        };
        fogBrushes = new DrawCanvas
        {
            OnDraw = g =>
            {
                var t = StressProbe.Start();
                DrawFogHoles(g);
                StressProbe.Stop("fog", t);
            },
        };
        fogMask.AddChild(fogBrushes);
        AddChild(fogMask);
        fogVeil = new Sprite2D
        {
            Texture = fogMask.GetTexture(), Centered = false, RegionEnabled = true,
            TextureFilter = CanvasItem.TextureFilterEnum.Linear, ZIndex = Depth.Z(Depth.Fog),
            Material = new ShaderMaterial { Shader = new Shader { Code = FogShader } },
        };
        PlaceFogVeil();
        worldRoot.AddChild(fogVeil);
    }

    /// <summary>How far past the map and its margin the veil goes, in world pixels: more than a 4K view at the widest zoom.</summary>
    const float FogBeyond = 16000;

    /// <summary>The mask over the map and its margin, the veil going on all round it.</summary>
    void PlaceFogVeil()
    {
        var beyond = FogBeyond / fogCell;
        fogVeil.Scale = new Vector2(fogCell, fogCell);
        fogVeil.Position = new Vector2((float)-Margin - FogBeyond, (float)-Margin - FogBeyond);
        fogVeil.RegionRect = new Rect2(new Vector2(-beyond, -beyond), (Vector2)FogSize() + new Vector2(2 * beyond, 2 * beyond));
    }

    /// <summary>The fog mask's size, in texels of fogCell world pixels: the map and its margin.</summary>
    Vector2I FogSize() => new((int)Math.Ceiling((World.Width + 2 * Margin) / fogCell), (int)Math.Ceiling((World.Height + 2 * Margin) / fogCell));

    /// <summary>
    /// The fog's quality changed in the middle of a battle: the mask at `cell` world pixels a texel,
    /// stretched back over the map, and drawn again at once. Resized in the tree, the mask no longer
    /// reports its GPU time to StressProbe: it is sized at its creation in BuildWorldView for that.
    /// </summary>
    void SizeFog(int cell)
    {
        fogCell = cell;
        fogMask.Size = FogSize();
        PlaceFogVeil();
        fogFrame = -1;
    }

    void RedrawLayers()
    {
        lightLayer.QueueRedraw();
        lamps.QueueRedraw();
        partLamps.QueueRedraw();
        lod.QueueRedraw();
        fx.QueueRedraw();
        trails.QueueRedraw();
        craftTrails.QueueRedraw();
        jumps.QueueRedraw();
        riftLayer.QueueRedraw();
        heatLayer.QueueRedraw();
        abilityLights.QueueRedraw();
        abilityDebris.QueueRedraw();
        strikeGround.QueueRedraw();
        structPaint.QueueRedraw();
        transientsFx.QueueRedraw();
        transientsTop.QueueRedraw();
        overlay.QueueRedraw();
        modeMarks?.QueueRedraw();
        happeningMarks?.QueueRedraw();
        RedrawTerrain();
        fogVeil.Visible = World.Fog && !Reveal;
        // The light fog, chosen in the options even in the middle of a battle.
        var light = Settings.Current.Fog == FogQuality.Light;
        if ((light ? LightFogCell : FogCell) != fogCell) SizeFog(light ? LightFogCell : FogCell);
        // Units move a few pixels a frame under 16-pixel fog texels, blurred: redrawing the mask
        // every other frame looks the same and halves its cost. In between it keeps its picture.
        if (World.Fog && !Reveal && ++fogFrame % (light ? LightFogEvery : FogEvery) == 0)
        {
            fogBrushes.QueueRedraw();
            fogMask.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
        }
        else if (!World.Fog) fogMask.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
    }

    readonly List<(Sprite2D Rock, float Spin)> driftRocks = [];

    void DrawFields()
    {
        var keys = Assets.Asteroids;
        long seed = 1;
        double Rnd() => (seed = seed * 16807 % 2147483647) / 2147483647.0;
        foreach (var f in World.Fields)
        {
            var n = (int)Js.Round(f.Radius / 14);
            for (var i = 0; i < n * 4; i++)
            {
                var grain = i >= n;
                var a = Rnd() * Math.PI * 2;
                var d = Math.Sqrt(Rnd()) * f.Radius * (grain ? 1.25 : 0.9);
                var key = keys[i % keys.Count];
                var rotation = Rnd() * Math.PI * 2;
                var scale = (grain ? 4 + Rnd() * 7 : 20 + Rnd() * 27) / Assets.OpaqueSize(key);
                var tone = (float)(grain ? 0.6 : 0.85 + Rnd() * 0.25);
                var rock = new Sprite2D
                {
                    Texture = Assets.Plated(key), Position = new Vector2((float)(f.X + Math.Cos(a) * d), (float)(f.Y + Math.Sin(a) * d)), Material = Assets.StillPlate(key),
                    Rotation = (float)rotation, Scale = new Vector2((float)scale, (float)scale), ZIndex = Depth.Z(Depth.Field), SelfModulate = new Color(tone, tone, tone),
                };
                worldRoot.AddChild(rock);
                if (!grain) driftRocks.Add((rock, (float)(Rnd() - 0.5) * 0.12f));
            }
        }
    }

    void SpinRocks()
    {
        if (flow <= 0 || Settings.Current.ReduceMotion || Zoom < LodSimple) return;
        var rect = ViewRect().Grow(40);
        foreach (var (rock, spin) in driftRocks) if (rect.HasPoint(rock.Position)) rock.Rotation += spin * (float)flow;
    }

    static CanvasItem Sprite(string key, double scale, Color? tint, bool still = false)
    {
        CanvasItem s;
        if (Assets.Frames(key) > 1)
        {
            var a = new AnimatedSprite2D { SpriteFrames = Assets.Anim(key, true) };
            a.Play();
            s = a;
        }
        else s = new Sprite2D { Texture = Assets.Plated(key) };
        s.Material = Coat(s, key, still);
        ((Node2D)s).Scale = new Vector2((float)scale, (float)scale);
        if (tint is Color c) s.Modulate = c;
        return s;
    }

    /// <summary>Scale that gives the visible part of a layer its intended size on screen.</summary>
    static double LayerScale(Entity e, string key, double size) => e.Radius * 2 * size / Assets.OpaqueSize(key);

    static Material? Coat(CanvasItem s, string key, bool still) => still || !Plating.Lease(s) ? Assets.PartPlate(key) : Assets.Plate(key);

    static bool Steady(Entity e) => e.Kind == EntityKind.Hardpoint || Plating.Scarce && e.Kind == EntityKind.Ship && e.Size == SizeClass.Small;

    View CreateView(Entity e)
    {
        var look = Assets.LookFor(World, e);
        Color? tint = look.Tint ? Palette.Of(e.Race) : null;
        var scale = LayerScale(e, look.Layers[0].Key, look.Layers[0].Size);
        // Ship parts sit on top of their ship.
        var parent = World.Entities.Get(e.ParentId);
        var z = parent?.Kind == EntityKind.Ship ? Depth.Hull(parent) + 1
            : e.Kind == EntityKind.Ship ? Depth.Hull(e)
            : Depth.Z((e.Kind == EntityKind.Hardpoint ? Depth.Hardpoint : Depth.Structure) + e.Radius / 100);
        var root = new Node2D { ZIndex = z };
        // A ship's shadow: its hull in black, one step under it, moved aside as SyncViews says.
        Node2D? shadow = null;
        if (e.Kind == EntityKind.Ship)
        {
            shadow = new Node2D { ZIndex = -1, Modulate = ShadowTint };
            foreach (var l in look.Layers)
                shadow.AddChild(new Sprite2D
                {
                    Texture = Assets.Plated(l.Key), Material = Assets.ShadowPlate(l.Key), Position = new Vector2((float)(l.X * e.Radius), (float)(l.Y * e.Radius)),
                    Scale = Vector2.One * (float)LayerScale(e, l.Key, l.Size),
                });
            root.AddChild(shadow);
        }
        var engine = look.Engine is string ek ? Sprite(ek, scale, null, Plating.Scarce) : null;
        if (engine is not null) root.AddChild(engine);
        var hull = new List<CanvasItem>();
        foreach (var l in look.Layers)
        {
            var key = l.Key;
            var s = (Node2D)Sprite(key, LayerScale(e, key, l.Size), tint, Steady(e));
            s.Position = new Vector2((float)(l.X * e.Radius), (float)(l.Y * e.Radius));
            root.AddChild(s);
            hull.Add(s);
        }
        var rig = look.Rig is { } r ? (Node2D)Sprite(r.Key, LayerScale(e, r.Key, r.Size), tint) : null;
        if (rig is not null)
        {
            rig.Position = new Vector2(0, (float)(look.Rig!.Y * e.Radius));
            root.AddChild(rig);
        }
        var gun = look.Gun is { } g ? (Node2D)Sprite(g.Key, LayerScale(e, g.Key, g.Size), tint) : null;
        if (gun is not null) root.AddChild(gun);
        viewsRoot.AddChild(root);
        var view = new View
        {
            Root = root, Engine = engine, Look = look, Scale = scale, Level = e.Level, ShipPart = e.Kind == EntityKind.Hardpoint && parent?.Kind == EntityKind.Ship,
            Arm = e.Type == Arms.Part, Rotation = e.Type == Arms.Part ? (float)(e.Angle + Arms.Rest(e.Race) + Facing) : 0, Gun = gun, Spin = look.Spin, Rig = rig, Shadow = shadow,
        };
        view.Hull.AddRange(hull);
        view.Wear.Seed = (float)(e.Id * 0.618034 % 1);
        if (e.Kind == EntityKind.Ship)
        {
            // Craft fly high and bank hard; warships ride low, and the biggest barely lean.
            (view.Height, view.MaxRoll) = e.Size switch
            {
                SizeClass.Small => (16.0, 0.38f),
                SizeClass.Medium => (6.0, 0.2f),
                _ => (4 + e.Radius * 0.06, 0.07f),
            };
            view.MaxTurn = Ships.Defs.TryGetValue(e.Cls, out var def) && def.TurnRate > 0 ? def.TurnRate : 1;
            // A craft launched from its hangar takes off from it; with a streak down the deck while its carrier's catapults run.
            if (e.Launched && e.Size == SizeClass.Small && syncPass > 1)
            {
                climbs[e.Id] = Now;
                if (Movement.CarrierOf(World, e) is { } carrier && Running(carrier, AbilityId.Launch).Amp > 0) LaunchShown(e, carrier);
            }
        }
        root.Rotation = view.Rotation;
        views[e.Id] = view;
        return view;
    }

    /// <summary>How far an entity's hull reaches above its middle on screen: a long hull's, by how it lies.</summary>
    static double Above(Entity e) => e.Beam > 0 ? Math.Abs(Math.Sin(e.Angle)) * (e.Radius - e.Beam) + e.Beam : e.Radius;

    /// <summary>A ring `pad` out round an entity's hull: round, or a capsule round a long hull.</summary>
    static void HullRing(CanvasItem g, Entity e, double pad, Color color, double width, double z)
    {
        if (e.Beam > 0) Draw.Capsule(g, e.X, e.Y, e.Angle, e.Radius - e.Beam, e.Beam + pad, color, width, z);
        else Draw.Ring(g, e.X, e.Y, e.Radius + pad, color, width, z);
    }

    /// <summary>An entity's hull filled, `pad` out (see HullRing).</summary>
    static void HullDisc(CanvasItem g, Entity e, double pad, Color color, double z)
    {
        if (e.Beam > 0) Draw.CapsuleDisc(g, e.X, e.Y, e.Angle, e.Radius - e.Beam, e.Beam + pad, color, z);
        else Draw.Disc(g, e.X, e.Y, e.Radius + pad, color, z);
    }

    /// <summary>
    /// The corners that mark a unit selected or aimed at, chosen in the workshop « Sélection des
    /// unités » (direction C): off the hull by a gap, a stroke wide, in screen pixels; once picked,
    /// they close in from further out over a fifth of a second.
    /// </summary>
    const double BracketGap = 4, BracketStroke = 1.5, BracketIn = 14, BracketInMs = 220;
    /// <summary>Which corners Brackets draws, one bit each from the top left of the sprite (its bow) clockwise.</summary>
    const int AllCorners = 0b1111, HoverCorners = 0b0101;

    /// <summary>
    /// The opaque part of a unit's sprites as its view lies now: its middle, the sprite's axes (one
    /// world unit long) and the half sizes along them. It turns with a ship, narrows as it banks and
    /// follows it out of hyperspace. A station's turret, turning on its own, gets a square.
    /// </summary>
    (Vector2 Middle, Vector2 Ux, Vector2 Uy, double Hx, double Hy) HullBox(Entity e)
    {
        if (views.TryGetValue(e.Id, out var v) && LocalBox(e, v) is { } box)
        {
            var turn = e.Kind == EntityKind.Hardpoint ? 0 : v.Rotation;
            var (ux, uy) = (Vector2.Right.Rotated(turn), Vector2.Down.Rotated(turn));
            var rs = v.Root.Scale;
            var c = box.GetCenter();
            var middle = v.Position + ux * (c.X * rs.X) + uy * (c.Y * rs.Y);
            var (hx, hy) = (box.Size.X / 2 * rs.X, box.Size.Y / 2 * rs.Y);
            if (e.Kind == EntityKind.Hardpoint) hx = hy = Math.Max(hx, hy);
            return (middle, ux, uy, hx, hy);
        }
        var a = (float)(e.Angle + Facing);
        return (new Vector2((float)e.X, (float)e.Y), Vector2.Right.Rotated(a), Vector2.Down.Rotated(a), e.Radius, e.Radius);
    }

    /// <summary>
    /// The opaque part of all a view's layers, in its root's frame: worked out once for its radius
    /// and kept on the view, which is made again when its look changes.
    /// </summary>
    static Rect2? LocalBox(Entity e, View v)
    {
        if (v.BoxRadius == e.Radius) return v.Box;
        var (x0, y0, x1, y1) = (double.MaxValue, double.MaxValue, double.MinValue, double.MinValue);
        foreach (var l in v.Look.Layers)
        {
            if (Assets.OpaqueBox(l.Key) is not { } b) continue;
            var size = Assets.Frame(l.Key).GetSize();
            var s = LayerScale(e, l.Key, l.Size);
            var (ox, oy) = (l.X * e.Radius - size.X / 2 * s, l.Y * e.Radius - size.Y / 2 * s);
            (x0, y0) = (Math.Min(x0, ox + b.Position.X * s), Math.Min(y0, oy + b.Position.Y * s));
            (x1, y1) = (Math.Max(x1, ox + b.End.X * s), Math.Max(y1, oy + b.End.Y * s));
        }
        v.BoxRadius = e.Radius;
        return v.Box = x1 > x0 ? new Rect2((float)x0, (float)y0, (float)(x1 - x0), (float)(y1 - y0)) : null;
    }

    /// <summary>
    /// Corners of a box `gap` round a unit's hull (HullBox), each arm a quarter of the shorter side,
    /// between 5 and 40 pixels on screen. One arm runs half a stroke past the corner and the other
    /// stops short of it, so the corner is filled once and a faint color does not double there.
    /// </summary>
    void Brackets(CanvasItem g, Entity e, double gap, Color color, double width, int corners, double z)
    {
        var (m, ux, uy, hx, hy) = HullBox(e);
        (hx, hy) = (hx + gap, hy + gap);
        var arm = (float)Math.Clamp(0.5 * Math.Min(hx, hy), 5 / z, 40 / z);
        var half = (float)(width / 2);
        for (var i = 0; i < 4; i++)
        {
            if ((corners & (1 << i)) == 0) continue;
            var (sx, sy) = i switch { 0 => (-1f, -1f), 1 => (1f, -1f), 2 => (1f, 1f), _ => (-1f, 1f) };
            var corner = m + ux * (float)(sx * hx) + uy * (float)(sy * hy);
            var (a, b) = (corner - ux * (sx * arm), corner + ux * (sx * half));
            var (c, d) = (corner - uy * (sy * arm), corner - uy * (sy * half));
            Draw.Line(g, a.X, a.Y, b.X, b.Y, color, width);
            Draw.Line(g, c.X, c.Y, d.X, d.Y, color, width);
        }
    }

    /// <summary>A gun's slow sweep with nothing to aim at, in radians either side of where it faces; each its own.</summary>
    double Sweep(Entity e) => 0.5 * Math.Sin(Now / 1000 * 0.35 + e.Id * 1.7);

    /// <summary>
    /// The lamps of the structures in view, or of their parts: each a small light in a faint halo,
    /// breathing on its own beat, or blinking: those are its position lights, in its side's color
    /// (two sides may be of one race). Not from afar, nor on what is not seen now.
    /// </summary>
    void DrawLamps(CanvasItem g, bool onParts)
    {
        if (Zoom < LodSimple) return;
        var now = Now / 1000;
        foreach (var e in World.Entities)
        {
            if (e.Kind == EntityKind.Ship || (e.Kind == EntityKind.Hardpoint) != onParts || e.Build < 1) continue;
            if (!views.TryGetValue(e.Id, out var v) || !v.Shown || v.ShipPart || v.Look.Lamps is not { Count: > 0 } lamps || !CanSee(e)) continue;
            var (r, size) = (e.Radius * v.Grow, v.Look.LampSize * e.Radius * v.Grow);
            var (c, s) = (Math.Cos(v.Rotation), Math.Sin(v.Rotation));
            var side = Palette.Of(World, e.Side).Lightened(0.25f);
            foreach (var l in lamps)
            {
                var color = l.Blink ? side : l.Color;
                var k = l.Blink ? ((now * 0.7 + l.Phase) % 1 < 0.5 ? 1 : 0.1) : 0.55 + 0.45 * Math.Sin((now * 0.8 + l.Phase) * Math.Tau);
                var (x, y) = (l.X * r, l.Y * r);
                var (wx, wy) = (e.X + x * c - y * s, e.Y + x * s + y * c);
                Spot(g, wx, wy, size, size * 3, color with { A = (float)(0.95 * k) }, (l.Blink ? 0.3 : 0.16) * k);
            }
        }
    }

    /// <summary>A small light, `size` across in a halo of `halo`: a lit pixel in a square, as the pixel art has them, or round and soft on smooth hulls.</summary>
    void Spot(CanvasItem g, double x, double y, double size, double halo, Color color, double faint)
    {
        if (Assets.SmoothNow)
        {
            Draw.Glow(g, x, y, halo * 0.75, color with { A = (float)Math.Min(1, faint * 2.2) }, Zoom);
            Draw.Disc(g, x, y, size * 0.5, color, Zoom);
            return;
        }
        Draw.Rect(g, x - halo / 2, y - halo / 2, halo, halo, color with { A = (float)faint });
        Draw.Rect(g, x - size / 2, y - size / 2, size, size, color);
    }

    static void Show(View v, bool shown)
    {
        if (v.Shown == shown) return;
        v.Shown = shown;
        v.Root.Visible = shown;
    }

    readonly HashSet<Faction> dressing = [];

    async void Await(Faction race)
    {
        await Assets.Need([race]);
        if (!IsInstanceValid(this) || !IsInsideTree() || IsQueuedForDeletion()) return;
        dressing.Remove(race);
        foreach (var (id, v) in views)
        {
            if (World.Entities.Get(id)?.Race != race) continue;
            v.Root.QueueFree();
            views.Remove(id);
        }
    }

    void SyncViews(double delta)
    {
        foreach (var f in World.Factions.Values) if (!Assets.Ready(f.Race) && dressing.Add(f.Race)) Await(f.Race);
        var z = Zoom;
        var rect = ViewRect();
        var simple = z < LodSimple;
        var icons = z < LodIcons;
        syncPass++;
        // Ship parts go from afar, and in a crowd if the player wants it so (counted the pass before).
        crowded = Settings.Current.Turrets == TurretsShown.NotInCrowds && Crowd.Dense(crowded, shipsOnScreen);
        var noParts = simple || crowded;
        shipsOnScreen = 0;
        foreach (var e in World.Entities)
        {
            var v = views.TryGetValue(e.Id, out var found) ? found : CreateView(e);
            if (e.Kind == EntityKind.Structure && v.Level != e.Level)
            {
                v.Root.QueueFree();
                v = CreateView(e);
            }
            // Off screen, or a detail too small to matter at this zoom: not drawn at all.
            var r = (float)e.Radius + 40;
            var onScreen = e.X + r > rect.Position.X && e.X - r < rect.End.X && e.Y + r > rect.Position.Y && e.Y - r < rect.End.Y;
            var chevron = icons && e.Kind == EntityKind.Ship && e.Size == SizeClass.Small;
            if (!onScreen || (noParts && v.ShipPart && !v.Arm) || chevron)
            {
                Show(v, false);
                continue;
            }
            // Out of hyperspace, a ship and its parts race in from behind their point.
            var arriving = arrivals.Count == 0 ? null
                : e.Kind == EntityKind.Ship ? Arriving(e)
                : v.ShipPart && World.Entities.Get(e.ParentId) is { } hull ? Arriving(hull) : null;
            var pose = summons.Count == 0 ? null : PoseOf(e, v);
            var position = (pose?.At ?? new Vector2((float)e.X, (float)e.Y)) + (arriving?.Offset ?? Vector2.Zero);
            if (position != v.Position)
            {
                v.Position = position;
                v.Root.Position = position;
            }
            var rotation = v.Rotation;
            if (e.Kind == EntityKind.Ship) rotation = (float)(e.Angle + Facing);
            else if (e.Kind == EntityKind.Hardpoint)
            {
                // Turrets track their target; ship parts otherwise turn with their ship, and a
                // station's turrets sweep slowly round the way they face.
                var t = e.Weapons.Count > 0 ? World.Entities.Get(e.TargetId) : null;
                if (v.Arm) rotation = ArmFacing(e, v.Rotation, delta);
                else if (t is not null) rotation = (float)(Math.Atan2(t.Y - e.Y, t.X - e.X) + Facing);
                else if (v.ShipPart) rotation = (float)(e.Angle + Facing);
                else if (e.Weapons.Count > 0) rotation = (float)(Math.Atan2(e.Oy, e.Ox) + Facing + Sweep(e));
            }
            if (v.Gun is not null)
            {
                // A building's gun aims where it shoots, else sweeps; a mine's drill keeps turning.
                var t = v.Spin ? null : World.Entities.Get(e.TargetId);
                var aim = v.Spin ? Now / 1000 * 2.2 + e.Id : t is not null ? Math.Atan2(t.Y - e.Y, t.X - e.X) + Facing : e.Id + Sweep(e) * 2.5;
                if ((float)aim != v.GunRotation)
                {
                    v.GunRotation = (float)aim;
                    v.Gun.Rotation = (float)aim;
                }
            }
            if (pose is { } posed) rotation = posed.Rotation;
            // Banking: the turn rate, smoothed, rolls the ship into its turn; after a pass unseen
            // (off screen, hidden) it starts afresh rather than from a stale heading.
            if (v.MaxRoll > 0)
            {
                if (v.Synced == syncPass - 1 && delta > 0)
                {
                    var turn = Math.IEEERemainder(rotation - v.Rotation, Math.Tau) / delta;
                    v.Turn += (turn - v.Turn) * Math.Min(1, delta * 6);
                }
                else v.Turn = 0;
                v.Synced = syncPass;
            }
            if (rotation != v.Rotation)
            {
                v.Rotation = rotation;
                v.Root.Rotation = rotation;
            }
            // Enemies out of sight are hidden; structures seen before stay, greyed out.
            var seen = CanSee(e);
            if (seen && e.Kind == EntityKind.Ship && e.Size != SizeClass.Small) shipsOnScreen++;
            var remembered = !seen && e.Kind != EntityKind.Ship && Vision.WasSeen(World, Opts.Player, e);
            Show(v, seen || remembered);
            if (seen && e.ShieldDown > 0) ShieldBroke(e, v);
            var cloaked = Vision.Cloaked(e);
            // A stealth cruiser that has not fired shows faint to the eyes it hides from: a foe sees it only up close.
            var veiled = !cloaked && Vision.Veiled(World, e);
            var alpha = remembered ? 0.45 : cloaked ? CloakAlpha(e) : veiled ? 0.55 : 1;
            // Stunned, a ship and its parts go dim.
            var stunned = seen && (e.Kind == EntityKind.Ship ? Stunned(e) : v.ShipPart && World.Entities.Get(e.ParentId) is { } stunHull && Stunned(stunHull));
            var dark = stunned ? (float)StunDark : 0f;
            // Out of hyperspace: stretched along its course, it brakes hard on its point. A craft
            // taking off grows a little as it climbs, its shadow drawing away.
            var grow = 1f;
            var stretch = 1f;
            var lift = 1.0;
            if (arriving is { } arrival)
            {
                if (e.Kind == EntityKind.Ship) stretch = arrival.Stretch;
                alpha *= arrival.Alpha;
            }
            else if (climbs.TryGetValue(e.Id, out var took))
            {
                var k = Math.Min(1, (Now - took) / ClimbMs);
                lift = 0.1 + 0.9 * EaseOutCubic(k);
                grow = (float)(0.72 + 0.28 * lift);
                if (k >= 1) climbs.Remove(e.Id);
            }
            if (pose is { } shape)
            {
                alpha *= shape.Alpha;
                grow *= shape.Grow;
            }
            var roll = v.MaxRoll > 0 ? Lean(e, v, delta) : 1f;
            if (grow != v.Grow || stretch != v.Stretch || Math.Abs(roll - v.Roll) > 0.004f)
            {
                (v.Grow, v.Roll, v.Stretch) = (grow, roll, stretch);
                v.Root.Scale = new Vector2(grow * roll / MathF.Sqrt(stretch), grow * stretch);
            }
            if (v.Shadow is not null) PlaceShadow(v, lift, simple);
            if ((float)alpha != v.Alpha || dark != v.Dark)
            {
                (v.Alpha, v.Dark) = ((float)alpha, dark);
                v.Root.Modulate = new Color(1 - dark, 1 - dark, 1 - dark, (float)alpha);
            }
            if (e.Kind == EntityKind.Structure) SyncRise(e, v, seen);
            // Off when stunned, or when its afterburner draws the flame instead.
            var engineOn = e.Speed > 5 && !simple && !stunned && v.Fx is not { Burning: true };
            if (v.Engine is not null && engineOn != v.EngineOn)
            {
                v.EngineOn = engineOn;
                v.Engine.Visible = engineOn;
            }
            if (simple) continue;
            if (e.Kind == EntityKind.Ship) SyncMotion(e, v, seen, engineOn);
            if (e.Kind != EntityKind.Hardpoint) SyncDamage(e, v, seen);
        }
        // Every entity has its view now: more views than entities means some lost theirs.
        if (views.Count <= World.Entities.Count) return;
        foreach (var (id, v) in views)
        {
            if (World.Entities.Has(id)) continue;
            v.Root.QueueFree();
            views.Remove(id);
        }
    }

    /// <summary>
    /// Moves a ship's shadow to where its light casts it: aside by its height, turned against its
    /// rotation and stretched against its scale, since it hangs from the ship. It only moves when
    /// the ship turns, rolls or climbs. Not drawn from afar.
    /// </summary>
    void PlaceShadow(View v, double lift, bool simple)
    {
        var on = !simple;
        if (on != v.ShadowOn)
        {
            v.ShadowOn = on;
            v.Shadow!.Visible = on;
        }
        if (!on) return;
        var key = (v.Rotation, v.Grow, v.Roll, v.Stretch, (float)lift);
        if (key == v.ShadowFor) return;
        v.ShadowFor = key;
        var height = v.Height * lift;
        var local = (ShadowFall * (float)height).Rotated(-v.Rotation);
        local = new Vector2(local.X / (v.Grow * v.Roll), local.Y / v.Grow);
        if (local.DistanceSquaredTo(v.ShadowAt) < 0.01f) return;
        v.ShadowAt = local;
        v.Shadow!.Position = local;
    }

    /// <summary>Strokes and chevrons standing in for shots and small craft when zoomed out; under the fog.</summary>
    void DrawLod(CanvasItem g)
    {
        var z = Zoom;
        if (z < LodSimple)
        {
            // Zoomed out: shots are strokes along their path, all in one batch.
            foreach (var p in World.Projectiles)
                Draw.Line(g, p.X, p.Y, p.X - p.Vx * 0.04, p.Y - p.Vy * 0.04, Palette.Of(Worlds.RaceOf(World, p.Side), 0.9f), 1.5 / z);
        }
        if (z >= LodIcons) return;
        var rect = ViewRect().Grow(40);
        foreach (var e in World.Entities)
        {
            if (e.Kind != EntityKind.Ship || e.Size != SizeClass.Small || !rect.HasPoint(new Vector2((float)e.X, (float)e.Y)) || !CanSee(e)) continue;
            // A small craft seen from afar: a chevron in its side's color, pointing where it flies.
            var s = 5 / z;
            var c = Math.Cos(e.Angle);
            var n = Math.Sin(e.Angle);
            Draw.Triangle(g,
                new Vector2((float)(e.X + c * s * 1.4), (float)(e.Y + n * s * 1.4)),
                new Vector2((float)(e.X - c * s + n * s), (float)(e.Y - n * s - c * s)),
                new Vector2((float)(e.X - c * s - n * s), (float)(e.Y - n * s + c * s)),
                Palette.Of(World, e.Side));
        }
    }

    /// <summary>
    /// Beams holding in view make one held hum, a little louder the more there are, panned toward
    /// them, quieter from afar. With none in view, the battle paused, or the fight behind the menu,
    /// it fades out: a beam is heard as long as it holds, never once a frame.
    /// </summary>
    void HumBeams()
    {
        var v = ViewRect();
        var (count, sum) = (0, 0.0);
        if (!Opts.Demo && !Paused)
        {
            foreach (var b in World.Beams)
            {
                if (World.Entities.Get(b.From) is not { } from || !CanSee(from) || !v.HasPoint(new Vector2((float)from.X, (float)from.Y))) continue;
                count++;
                sum += from.X;
            }
        }
        var level = count == 0 ? 0 : Math.Min(1, 0.45 + 0.1 * count) * Math.Min(1, 0.45 + Zoom * 0.55);
        var pan = count == 0 ? 0 : ((sum / count - v.Position.X) / v.Size.X * 2 - 1) * 0.8;
        Sfx.Hum(level, pan, GetProcessDeltaTime());
    }

    void SyncShots()
    {
        var newest = lastShot;
        foreach (var p in World.Projectiles)
        {
            if (p.Id <= lastShot) continue;
            newest = Math.Max(newest, p.Id);
            Play(ShotSoundOf(p), p.X, p.Y, p.Kind == WeaponKind.Missile ? 0.35 : 0.7, Worlds.RaceOf(World, p.Side));
            // The muzzle flashes where the shot is first seen, at the end of its gun: a cone of pixels under a firing ability.
            if (!ShotFlash(p)) Spark(p.X, p.Y);
        }
        lastShot = newest;
        HumBeams();
        var frame = ++shotFrame;
        if (Zoom >= LodSimple)
        {
            // Wide enough for the longest shot sprite to leave the screen before it is hidden.
            var rect = ViewRect().Grow(100);
            foreach (var p in World.Projectiles)
            {
                if (!shots.TryGetValue(p.Id, out var shot))
                {
                    var race = Worlds.RaceOf(World, p.Side);
                    var (key, tint) = Assets.Projectile(race, p.Kind);
                    var img = shotPool.Count > 0 ? shotPool.Pop() : NewShot();
                    img.Visible = true;
                    (img.SpriteFrames, img.TextureFilter) = Assets.Shot(key);
                    img.Play();
                    // This version's: missiles are small torpedoes, ion bolts pale blue lasers.
                    var rail = IsRailRound(p);
                    img.Modulate = p.Kind == WeaponKind.Ion ? IonTint : rail ? RailTint : tint ? Palette.Of(race) : Colors.White;
                    // A railgun's slug: the bullet drawn long and thin.
                    img.Scale = rail ? new Vector2(2.6f, 1.1f) : Vector2.One * (p.Kind == WeaponKind.Missile ? 0.6f : 1);
                    // Fired under a barrage or a broadside: heavier, hotter.
                    if (Heavy(p) is double weight)
                    {
                        img.Scale *= (float)weight;
                        img.Modulate = img.Modulate.Lerp(C8(255, 168, 90), 0.55f);
                    }
                    shots[p.Id] = shot = new Shot(img);
                }
                shot.Seen = frame;
                // Off screen, a shot is hidden and left where it was.
                var at = new Vector2((float)p.X, (float)p.Y);
                var shown = rect.HasPoint(at);
                if (shown != shot.Shown)
                {
                    shot.Shown = shown;
                    shot.Img.Visible = shown;
                }
                if (!shown) continue;
                shot.Img.Position = at;
                if (p.Kind is WeaponKind.Torpedo or WeaponKind.Missile) TrailShot(p, shot);
                // Only homing shots turn: the others keep the heading they were fired with.
                var rotation = (float)(Math.Atan2(p.Vy, p.Vx) + Facing);
                if (rotation != shot.Rotation)
                {
                    shot.Rotation = rotation;
                    shot.Img.Rotation = rotation;
                }
            }
        }
        foreach (var (id, shot) in shots)
        {
            if (shot.Seen == frame) continue;
            shots.Remove(id);
            shot.Img.Visible = false;
            shot.Img.Stop();
            shotPool.Push(shot.Img);
        }
    }

    AnimatedSprite2D NewShot()
    {
        var s = new AnimatedSprite2D { ZIndex = Depth.Z(Depth.Shot) };
        worldRoot.AddChild(s);
        return s;
    }

    // Moments: markers, ripples, booms, sparks, callouts.

    void Add(List<Transient> list, double ms, Action<DrawCanvas, double> paint, Action? done = null) => list.Add(new Transient(Now, ms, paint, done));

    static void PaintTransients(DrawCanvas g, List<Transient> list)
    {
        var now = Now;
        for (var i = list.Count - 1; i >= 0; i--)
        {
            var t = list[i];
            var k = (now - t.Start) / t.Duration;
            if (k >= 1)
            {
                list.RemoveAt(i);
                t.Done?.Invoke();
                continue;
            }
        }
        foreach (var t in list) t.Paint(g, Math.Max(0, (now - t.Start) / t.Duration));
    }

    static double EaseOutCubic(double k) => 1 - Math.Pow(1 - k, 3);
    static double EaseInCubic(double k) => k * k * k;

    /// <summary>How long an order's ring lasts on the minimap.</summary>
    public const double OrderPingMs = 900;

    /// <summary>Orders just given, for the minimap: a fleet out of view shows nothing else.</summary>
    public readonly List<(double X, double Y, Color Color, double Time)> OrderPings = [];

    /// <summary>An order taken: its ring where it went, on the battlefield and the minimap, and its sound.</summary>
    public void Marker(double x, double y, Color color)
    {
        Ring(x, y, color);
        OrderPings.RemoveAll(o => Now - o.Time >= OrderPingMs);
        OrderPings.Add((x, y, color, Now));
        Sfx.Play(Sound.Click);
    }

    /// <summary>A brief ring on the battlefield.</summary>
    public void Ring(double x, double y, Color color)
    {
        var z = Zoom;
        Add(fxList, 350, (g, k) => Draw.Ring(g, x, y, 14 / z * (1 - 0.7 * k), color with { A = (float)(1 - k) }, 2 / z, z));
    }

    void Ripple(double x, double y, double radius, Color color)
    {
        var z = Zoom;
        Add(fxList, 600, (g, k) =>
        {
            var e = EaseOutCubic(k);
            var r = radius * (0.2 + 0.8 * e);
            var a = (float)(1 - e);
            Draw.Disc(g, x, y, r, color with { A = 0.12f * a }, z);
            Draw.Ring(g, x, y, r, color with { A = 0.9f * a }, 4 / z * (0.2 + 0.8 * e), z);
        });
    }

    void Boom(double x, double y, double scale, double grow, double ms, float alpha = 1)
    {
        var tex = Assets.Frame("ph-boom");
        Add(fxList, ms, (g, k) => Draw.Sprite(g, tex, x, y, 0, scale * (1 + (grow - 1) * k), new Color(1, 1, 1, alpha * (float)(1 - k))));
    }

    /// <summary>The ability's name rises above the player's own ship, and an area ability ripples out to its reach (a repair and an EMP show their own, BattleScreen.Abilities.cs).</summary>
    void AbilityShown(Entity e, AbilityId id)
    {
        var def = Abilities.Defs[id];
        var z = Zoom;
        var now = Now;
        recent.RemoveAll(r => now - r.Time >= 600);
        var echo = recent.Exists(r => r.Id == id && Worlds.Hypot(r.X - e.X, r.Y - e.Y) < 300);
        if (!echo) recent.Add((id, e.X, e.Y, now));
        if (!echo && callouts < MaxCallouts && e.Side == Opts.Player)
        {
            callouts++;
            var (x, y) = (e.X, e.Y - Above(e) - 10 / z);
            var color = Palette.Hex(def.Color);
            // Drawn on the battlefield, not by a control: translated here.
            var name = Lang.T(def.Name);
            Add(topList, 1400, (g, k) =>
            {
                var c = EaseInCubic(k);
                Draw.Text(g, UiTheme.Mono, name, x, y - 40 / z * c, 14, color with { A = (float)(1 - c) }, z, Palette.Bg with { A = (float)(1 - c) });
            }, () => callouts--);
        }
        if (def.Target == AbilityTarget.Self && def.Radius is double radius && def.Duration == 0 && id is not (AbilityId.Repair or AbilityId.Emp)) Ripple(e.X, e.Y, radius, Palette.Hex(def.Color));
    }

    /// <summary>
    /// A promotion (Veterans.cs): a gold ring opening out round the hull for a second, for whoever
    /// sees the ship; over the player's own, "RANG 2" or "ÉLITE" rising for two seconds. Both follow it.
    /// </summary>
    void PromotionShown(Entity e, int rank)
    {
        var id = e.Id;
        Add(fxList, 1000, (g, k) =>
        {
            if (World.Entities.Get(id) is not { } s || !CanSee(s)) return;
            var z = Zoom;
            var c = EaseOutCubic(k);
            var a = (float)(1 - k);
            HullRing(g, s, (6 + 34 * c) / z, Insignia.Gold with { A = 0.9f * a }, (3 - 1.5 * k) / z, z);
            HullRing(g, s, (14 + 50 * c) / z, Insignia.Gold with { A = 0.35f * a }, 1.5 / z, z);
        });
        if (e.Side != Opts.Player) return;
        // Drawn on the battlefield, not by a control: translated here.
        var label = Lang.T(rank >= Veterans.MaxRank ? "ÉLITE" : $"RANG {rank}");
        var (x, y) = (e.X, e.Y - Above(e));
        Add(topList, 2000, (g, k) =>
        {
            if (World.Entities.Get(id) is { } s) (x, y) = (s.X, s.Y - Above(s));
            var z = Zoom;
            var a = (float)(1 - EaseInCubic(k));
            Draw.Text(g, HudKit.Bold, label, x, y - (24 + 36 * EaseOutCubic(k)) / z, 14, Insignia.Gold with { A = a }, z, Palette.Bg with { A = a });
        });
    }

    void Explode(int id, double x, double y, double radius)
    {
        var v = views.GetValueOrDefault(id);
        Blast(x, y, v?.Wear.Keel > 0 ? v.Wear.Girth : radius, v?.Wear.Velocity ?? default, v is null ? 0 : v.Rotation - Facing, v?.Wear.Keel ?? 0);
        if (v is not null) BreakUp(id, v, radius);
        if (radius >= Station.Radius) Shake(400, 0.006);
    }

    void Spark(double x, double y)
    {
        if (sparkList.Count >= MaxSparks || Zoom < LodSimple) return;
        sparkList.Add((x, y, Now));
    }

    /// <summary>Each spark shrinks and fades out; the spent ones are dropped first, keeping the others in order.</summary>
    void PaintSparks(CanvasItem g)
    {
        var now = Now;
        var kept = 0;
        for (var i = 0; i < sparkList.Count; i++)
        {
            if (now - sparkList[i].Start < SparkMs) sparkList[kept++] = sparkList[i];
        }
        sparkList.RemoveRange(kept, sparkList.Count - kept);
        if (sparkList.Count == 0) return;
        var tex = Assets.Frame("ph-spark");
        var r = tex.GetWidth() / 2f;
        foreach (var (x, y, start) in sparkList)
        {
            var k = Math.Max(0, (now - start) / SparkMs);
            if (Assets.SmoothNow) Draw.Dot(g, new Vector2((float)x, (float)y), new Vector2(r * (float)(1.5 - k), 0), new Vector2(0, r * (float)(1.5 - k)), new Color(1, 1, 1, (float)(1 - k)), 0.15f);
            else Draw.Sprite(g, tex, x, y, 0, 1.5 - k, new Color(1, 1, 1, (float)(1 - k)));
        }
    }

    // Every frame: what abilities do, where they act; overlays; trails; fog.

    /// <summary>Zones, blows charging up and effects running, so that every ability shows what it does.</summary>
    /// <summary>
    /// Beams holding on their targets: a glow in the side's color around a white core, both
    /// throbbing, and the metal melting where the beam meets the target, throwing sparks back.
    /// </summary>
    void DrawBeams(CanvasItem g, double z, double now)
    {
        foreach (var b in World.Beams)
        {
            if (World.Entities.Get(b.From) is not { } from || World.Entities.Get(b.To) is not { } to || (!CanSee(from) && !CanSee(to))) continue;
            var (kx, ky) = Worlds.Keel(to, from.X, from.Y);
            var len = Math.Max(1, Math.Sqrt((from.X - kx) * (from.X - kx) + (from.Y - ky) * (from.Y - ky)));
            var (ex, ey) = (kx + (from.X - kx) / len * to.Girth * 0.7, ky + (from.Y - ky) / len * to.Girth * 0.7);
            var throb = (float)(0.7 + 0.3 * Math.Sin(now / 40 + b.From));
            var color = Palette.Of(World, b.Side);
            if (Assets.SmoothNow)
            {
                // The air it lights, its light, its core; a flash where it leaves the gun.
                Draw.Band(g, from.X, from.Y, ex, ey, color with { A = 0.3f * throb }, Math.Max(6 / z, 9 * throb));
                Draw.Band(g, from.X, from.Y, ex, ey, color.Lerp(Colors.White, 0.25f) with { A = 0.9f * throb }, Math.Max(2.5 / z, 3.6 * throb));
                Draw.Band(g, from.X, from.Y, ex, ey, new Color(1, 1, 1, 0.95f * throb), Math.Max(1.5 / z, 1.7));
                Draw.Glow(g, from.X, from.Y, Math.Max(5 / z, 7 * throb), color.Lerp(Colors.White, 0.5f), z);
            }
            else
            {
                Draw.Line(g, from.X, from.Y, ex, ey, color with { A = 0.3f * throb }, Math.Max(2 / z, 4.5 * throb));
                Draw.Line(g, from.X, from.Y, ex, ey, new Color(1, 1, 1, 0.8f * throb), Math.Max(1 / z, 1.4));
            }
            BeamEnd(g, new Vector2((float)ex, (float)ey), to, color, Math.Atan2(from.Y - ky, from.X - kx), z);
        }
    }

    void DrawEffects(CanvasItem g)
    {
        var z = Zoom;
        var now = Now;
        DrawShards(g, z, now);
        // Domes, grafts and the abilities running on the ships show on them (BattleScreen.Abilities.cs),
        // strikes and charges in BattleScreen.Strikes.cs; an admiral's command only while the admiral
        // is selected (see the overlay).
        DrawBeams(g, z, now);
        DrawArms(g);
    }

    void DrawOverlay(DrawCanvas g)
    {
        var z = Zoom;
        var rect = ViewRect();
        var player = Opts.Player;
        var green = Palette.Hex(0x6fd08c);
        var red = Palette.Hex(0xe05a4a);
        var amber = Palette.Hex(0xe8a13a);
        // Green for the player's own, red for a foe, grey for an ally: neither to command nor to strike.
        Color Whose(Entity e) => e.Side == player ? green : Worlds.Foes(World, e.Side, player) ? red : Palette.Muted;
        planned.Clear();
        var now = Now;
        foreach (var id in Selected) selectedSince.TryAdd(id, now);
        if (selectedSince.Count > Selected.Count)
            foreach (var id in selectedSince.Keys.Where(id => !Selected.Contains(id)).ToList()) selectedSince.Remove(id);
        DrawLanceCountdowns(g, z);
        var ctl = Controls;
        // What is under the pointer shows its bars in every mode (a target is looked at before it is aimed at), its corners only when selecting.
        var pointed = ctl.PilotId is null && ctl.Box is null && ctl.PointerOver ? ctl.Hovered() : null;
        var over = ctl.Mode is SelectMode ? pointed : null;
        foreach (var e in World.Entities)
        {
            // Far enough for its sprite (up to 1.25 radii) and its corners closing in.
            var r = e.Radius * 1.3 + 30 / z;
            var sel = Selected.Contains(e.Id);
            if (e.X + r < rect.Position.X || e.X - r > rect.End.X || e.Y + r < rect.Position.Y || e.Y - r > rect.End.Y)
            {
                // A selected fleet out of view still shows where it goes.
                if (sel && e.Order is not null && CanSee(e)) DrawPlan(g, e, z, green, red, amber);
                continue;
            }
            if (!CanSee(e)) continue;
            // A hero wears its star on its hull (BattleScreen.Abilities.cs); its name shows while it is selected.
            if (e.Hero is HeroId hero && sel && (z >= LodIcons || e.Size != SizeClass.Small))
                Draw.Text(g, UiTheme.Mono, Heroes.Defs[hero].Name, e.X, e.Y - Above(e) - 14 / z, 13, amber, z);
            // A pod's edge in its side's color: its forged hull is the same pale one for every side.
            if (e.Pod) Draw.Ring(g, e.X, e.Y, e.Radius + 1 / z, Palette.Of(World, e.Side, 0.85f), 1.5 / z, z);
            if (sel)
            {
                var k = EaseOutCubic(Math.Min(1, (now - selectedSince.GetValueOrDefault(e.Id)) / BracketInMs));
                Brackets(g, e, (BracketGap + (1 - k) * BracketIn) / z, Whose(e) with { A = (float)k }, BracketStroke / z, AllCorners, z);
            }
            if (sel && e.Order is not null) DrawPlan(g, e, z, green, red, amber);
            if ((e.Rank > 0 || e.Pod) && e.Kind == EntityKind.Ship) RankMark(g, e, z);
            if (e.Mending && e.Side == player) MendMark(g, e, z);
            if (e.Ramming && e.Side == player) RamMark(g, e, z);
            // Work under way, a building going up or its next level, shows how far it is to all who see it.
            if (e.Kind == EntityKind.Structure && WorkOn(e) is double work) WorkBar(g, e, work, z);
            // Bars for what is selected or under the cursor, less on the screen; the option shows them all.
            // A pod always shows its bars: its few points of hull are all its crew has.
            if (!sel && pointed?.Id != e.Id && !Settings.Current.AlwaysBars && !e.Pod) continue;
            Bars(g, e, z);
            // With adapted colors, whose it is shows by a shape too, left of the bars; a part shows its ship's.
            if (Palette.Marked && e.Kind != EntityKind.Hardpoint)
            {
                var w = Math.Max(28 / z, e.Radius * 1.6);
                Draw.Mark(g, e.Side, e.X - w / 2 - 6 / z, e.Y - Above(e) - 6 / z, 4 / z, Palette.Of(World, e.Side), z);
            }
        }
        // Two corners under the cursor: green for your units, red for a target, grey for an ally's.
        if (over is not null && !Selected.Contains(over.Id) && CanSee(over))
            Brackets(g, over, BracketGap / z, Whose(over) with { A = 0.6f }, BracketStroke * 0.8 / z, HoverCorners, z);
        var piloted = World.Entities.Get(ctl.PilotId);
        if (piloted?.Pilot is Pilot p)
        {
            var t = Combat.AimedTarget(World, piloted, p, piloted.Range);
            Brackets(g, piloted, BracketGap / z, green with { A = 0.9f }, BracketStroke / z, AllCorners, z);
            var cross = amber with { A = 0.9f };
            Draw.Ring(g, p.AimX, p.AimY, 10 / z, cross, 1.5 / z, z);
            Draw.Line(g, p.AimX - 16 / z, p.AimY, p.AimX - 6 / z, p.AimY, cross, 1.5 / z);
            Draw.Line(g, p.AimX + 6 / z, p.AimY, p.AimX + 16 / z, p.AimY, cross, 1.5 / z);
            Draw.Line(g, p.AimX, p.AimY - 16 / z, p.AimX, p.AimY - 6 / z, cross, 1.5 / z);
            Draw.Line(g, p.AimX, p.AimY + 6 / z, p.AimX, p.AimY + 16 / z, cross, 1.5 / z);
            if (t is not null) Brackets(g, t, BracketGap / z, red with { A = p.Firing ? 1 : 0.6f }, BracketStroke / z, AllCorners, z);
        }
        if (ctl.Mode is AbilityMode am) DrawAiming(g, am.Id, z);
        else if (Hud.PointedAbility is AbilityId pointedAbility) DrawReach(g, pointedAbility, z);
        if (ctl.Mode is BombardMode) DrawBombardAim(g, z);
        // A patrol being picked: from the ships through its points so far to the pointer, and back.
        if (ctl.Mode is PatrolMode picking)
        {
            var ships = Selected.Select(id => World.Entities.Get(id)).OfType<Entity>().Where(e => e.Kind == EntityKind.Ship && e.Side == player).ToList();
            var route = (ships.Count > 0 ? [new Point(ships.Average(e => e.X), ships.Average(e => e.Y))] : new List<Point>())
                .Concat(picking.Points).Append(new Point(ctl.Hover.X, ctl.Hover.Y)).ToList();
            for (var i = 0; i < route.Count; i++)
            {
                var (from, to) = (route[i], route[(i + 1) % route.Count]);
                if (route.Count > 1) Draw.Line(g, from.X, from.Y, to.X, to.Y, amber with { A = 0.4f }, 1.5 / z);
                Draw.Ring(g, from.X, from.Y, 8 / z, amber with { A = 0.7f }, 1.5 / z, z);
            }
        }
        // An admiral's command, around the selected admirals.
        foreach (var id in Selected)
        {
            var e = World.Entities.Get(id);
            if (e?.Hero is HeroId h && h.Role == HeroRole.Admiral) Draw.Ring(g, e.X, e.Y, Abilities.CommandRadius, amber with { A = 0.3f }, 1.5 / z, z);
            if (e is { Type: "relay", Build: >= 1 }) Draw.Ring(g, e.X, e.Y, Buildables.RelayRadius, amber with { A = 0.3f }, 1.5 / z, z);
        }
        var station = Worlds.StationOf(World, player);
        var ghost = ctl.PlacementGhost();
        if (ctl.Mode is PlaceMode pm)
        {
            if (pm.Type == BuildableType.Mine) FreeFields(g, amber with { A = 0.7f }, z);
            else ZonesOutline(g, Structures.BuildZones(World, player, pm.Type), amber with { A = 0.45f }, z);
        }
        else if (station is not null && Selected.Contains(station.Id))
        {
            Draw.Ring(g, station.X, station.Y, Station.ConstructionRadius, amber with { A = 0.35f }, 1.5 / z, z);
        }
        if (station is not null && Selected.Contains(station.Id))
        {
            var f = World.Factions[player];
            Draw.Line(g, station.X, station.Y, f.RallyX, f.RallyY, green with { A = 0.6f }, 1 / z);
            Draw.Disc(g, f.RallyX, f.RallyY, 5 / z, green with { A = 0.8f }, z);
        }
        DrawDeployGhost(g, z);
        if (ghost is { } gh) DrawPlacement(g, gh, gh.Ok ? green : red, z);
        if (ctl.Box is Rect2 b)
        {
            var box = b.Abs();
            Draw.Rect(g, box.Position.X, box.Position.Y, box.Size.X, box.Size.Y, green with { A = 0.08f });
            Draw.Frame(g, box.Position.X, box.Position.Y, box.Size.X, box.Size.Y, green with { A = 0.8f }, 1 / z);
        }
    }

    const int ReachRings = 12;

    void DrawReach(CanvasItem g, AbilityId id, double z)
    {
        var def = Abilities.Defs[id];
        if ((def.Target == AbilityTarget.Self ? def.Radius : def.Range) is not double reach || reach > 1e5) return;
        var color = Palette.Hex(def.Color);
        var left = ReachRings;
        foreach (var s in Controls.Casters())
        {
            if (!s.Abilities.Exists(a => a.Id == id)) continue;
            if (left-- == 0) break;
            var ready = s.Abilities.Exists(a => a.Id == id && a.Cooldown == 0);
            if (def.Target == AbilityTarget.Self) Draw.Disc(g, s.X, s.Y, reach, color with { A = ready ? 0.07f : 0.02f }, z);
            Draw.Ring(g, s.X, s.Y, reach, color with { A = ready ? 0.7f : 0.25f }, 1.5 / z, z);
        }
    }

    void DrawAiming(CanvasItem g, AbilityId id, double z)
    {
        var def = Abilities.Defs[id];
        var color = Palette.Hex(def.Color);
        var h = Controls.Hover;
        var range = def.Range ?? 0;
        var aimer = Controls.Aimer(id, h.X, h.Y);
        var left = ReachRings;
        foreach (var s in Controls.Casters())
        {
            if (s == aimer || !s.Abilities.Exists(a => a.Id == id)) continue;
            if (left-- == 0) break;
            Draw.Ring(g, s.X, s.Y, range, color with { A = 0.15f }, 1.5 / z, z);
        }
        if (aimer is null) return;
        Draw.Ring(g, aimer.X, aimer.Y, range, color with { A = 0.5f }, 1.5 / z, z);
        var (dx, dy) = (h.X - aimer.X, h.Y - aimer.Y);
        var d = Math.Max(1, Math.Sqrt(dx * dx + dy * dy));
        if (id == AbilityId.Spinal)
        {
            Draw.Line(g, aimer.X, aimer.Y, aimer.X + dx / d * range, aimer.Y + dy / d * range, color with { A = 0.15f }, 80);
            return;
        }
        var k = def.Target == AbilityTarget.Point ? Math.Min(1, range / d) : 1;
        var (x, y) = (aimer.X + dx * k, aimer.Y + dy * k);
        Draw.Line(g, aimer.X, aimer.Y, x, y, color with { A = 0.35f }, 1.5 / z);
        if (def.Target == AbilityTarget.Point && def.Radius is double radius)
        {
            Draw.Disc(g, x, y, radius, color with { A = 0.1f }, z);
            Draw.Ring(g, x, y, radius, color with { A = 0.85f }, 2 / z, z);
        }
        if (def.Target == AbilityTarget.Enemy && Controls.Hovered() is { } t && Worlds.Foes(World, t.Side, Opts.Player))
            Brackets(g, t, BracketGap / z, color with { A = Worlds.Gap(t, aimer.X, aimer.Y) <= range ? 0.9f : 0.3f }, BracketStroke / z, AllCorners, z);
    }

    void SaturationCast(AbilityUsed a)
    {
        var def = Abilities.Defs[a.Id];
        var color = Palette.Hex(def.Color);
        var radius = def.Radius!.Value;
        if (!OnScreen(a.Tx, a.Ty) && !OnScreen(a.X, a.Y)) return;
        Add(fxList, 3500, (g, k) =>
        {
            var fade = (float)(1 - k * k);
            Draw.Disc(g, a.Tx, a.Ty, radius, color with { A = 0.08f * fade }, Zoom);
            Draw.DashedRing(g, a.Tx, a.Ty, radius, color with { A = 0.7f * fade }, 2 / Zoom, Zoom);
        });
    }

    /// <summary>
    /// Bombarding a zone under the cursor: the area reach of each selected gun; from the nearest, how
    /// far off its shells may land (dashed) and their blast; past its reach, that it will close in first.
    /// </summary>
    void DrawBombardAim(DrawCanvas g, double z)
    {
        var h = Controls.Hover;
        var guns = Controls.Gunners();
        if (guns.Count == 0) return;
        var color = Palette.Hex(0xe05a4a);
        foreach (var s in guns) Draw.Ring(g, s.X, s.Y, Combat.AreaReach(s), color with { A = 0.25f }, 1.5 / z, z);
        var gun = guns.MinBy(s => (s.X - h.X) * (s.X - h.X) + (s.Y - h.Y) * (s.Y - h.Y))!;
        var (d, reach) = (Math.Sqrt((gun.X - h.X) * (gun.X - h.X) + (gun.Y - h.Y) * (gun.Y - h.Y)), Combat.AreaReach(gun));
        var spread = Combat.ShellSpread * Math.Min(d, reach);
        Draw.Disc(g, h.X, h.Y, Combat.ShellBlast, color with { A = 0.1f }, z);
        Draw.Ring(g, h.X, h.Y, Combat.ShellBlast, color with { A = 0.6f }, 1.5 / z, z);
        Draw.DashedRing(g, h.X, h.Y, spread, color with { A = 0.9f }, 2 / z, z);
        if (d > reach)
        {
            Draw.Line(g, gun.X, gun.Y, h.X, h.Y, color with { A = 0.3f }, 1 / z);
            Draw.Text(g, UiTheme.Mono, Lang.T("hors de portée : elle s'approchera"), h.X, h.Y - Math.Max(spread, Combat.ShellBlast) - 8 / z, 14, color,
                z, Palette.Hex(0x0b0d12, 0.85f));
        }
    }

    /// <summary>The fleets whose way DrawPlan showed this frame.</summary>
    readonly HashSet<MoveGroup> planned = [];

    /// <summary>
    /// Where a selected ship of the player's is going: its order, the rest of its patrol back to
    /// the start, then the orders queued after it, each leg from the end of the one before.
    /// Faint on purpose: the way is a reminder, not a thing to read.
    /// </summary>
    void DrawPlan(CanvasItem g, Entity e, double z, Color green, Color red, Color amber)
    {
        var blue = Palette.Hex(0x5aa9e6);
        var (x, y) = (e.X, e.Y);
        void Leg(Order o, float alpha)
        {
            IPoint? t = o.Type is OrderType.Attack or OrderType.Guard ? World.Entities.Get(o.TargetId) : new Point(o.X, o.Y);
            if (t is null) return;
            var c = o.Type switch { OrderType.Move => green, OrderType.Attack or OrderType.Bombard => red, OrderType.Guard => blue, _ => amber };
            Draw.Line(g, x, y, t.X, t.Y, c with { A = alpha }, 1 / z);
            // A spot shelled: how far off the shells may land, from where the gun fires, in dashes.
            if (o.Type == OrderType.Bombard)
            {
                var from = Math.Min(Math.Sqrt((t.X - x) * (t.X - x) + (t.Y - y) * (t.Y - y)), Combat.AreaReach(e));
                Draw.DashedRing(g, t.X, t.Y, Math.Max(Combat.ShellSpread * from, Combat.ShellBlast), red with { A = alpha + 0.2f }, 1.5 / z, z);
            }
            (x, y) = (t.X, t.Y);
        }
        var order = e.Order!;
        Leg(order, 0.35f);
        // A fleet ordered together shows the rest of its way once, not once a ship.
        if (order.Group is { } group && !planned.Add(group)) return;
        if (order.Route is { Count: > 1 } route)
        {
            for (var k = 1; k <= route.Count; k++)
            {
                var p = route[(order.Leg + k) % route.Count];
                Draw.Line(g, x, y, p.X, p.Y, amber with { A = 0.18f }, 1 / z);
                (x, y) = (p.X, p.Y);
            }
        }
        foreach (var q in e.Queue ?? []) Leg(q, 0.22f);
    }

    /// <summary>A veteran's insignia on the field, in screen pixels: as large at every zoom.</summary>
    const double InsigniaPixels = 17;

    /// <summary>A veteran's rank (Veterans.cs): its insignia right of its bars, seen by all; a pod's, the elite's whose crew it carries.</summary>
    static void RankMark(CanvasItem g, Entity e, double z)
    {
        var w = Math.Max(28 / z, e.Radius * 1.6);
        var size = InsigniaPixels / z;
        Insignia.Draw(g, e.Pod ? Veterans.MaxRank : e.Rank, e.X + w / 2 + 5 / z + size / 2, e.Y - Above(e) - 10 / z, size);
    }

    /// <summary>A ship falling back by itself to be repaired (Movement.Mend): a light cross left of its bars, further with adapted colors, whose mark is there.</summary>
    static void MendMark(CanvasItem g, Entity e, double z)
    {
        var w = Math.Max(28 / z, e.Radius * 1.6);
        var x = e.X - w / 2 - (Palette.Marked ? 22 : 9) / z;
        var y = e.Y - Above(e) - 6 / z;
        var (half, thick) = (5.5 / z, 3 / z);
        var color = Palette.Hex(0xa8f5c0);
        Draw.Line(g, x - half, y, x + half, y, color, thick);
        Draw.Line(g, x, y - half, x, y + half, color, thick);
    }

    /// <summary>A ship out of turrets that rams (Movement.Ram): two orange chevrons where the cross of one falling back would be.</summary>
    static void RamMark(CanvasItem g, Entity e, double z)
    {
        var w = Math.Max(28 / z, e.Radius * 1.6);
        var x = e.X - w / 2 - (Palette.Marked ? 24 : 11) / z;
        var y = e.Y - Above(e) - 6 / z;
        var (half, thick) = (5.5 / z, 3 / z);
        var color = Palette.Hex(0xff9d4a);
        foreach (var left in new[] { x - half, x })
        {
            Draw.Line(g, left, y - half, left + half, y, color, thick);
            Draw.Line(g, left + half, y, left, y + half, color, thick);
        }
    }

    /// <summary>Hull bar (green to red), shield bar above it, the levels below.</summary>
    static void Bars(CanvasItem g, Entity e, double z)
    {
        var w = Math.Max(28 / z, e.Radius * 1.6);
        var h = 4 / z;
        var x = e.X - w / 2;
        var y = e.Y - Above(e) - 8 / z;
        var hullY = y;
        var hull = Math.Max(0, e.Hull / e.MaxHull);
        var back = Palette.Hex(0x0b0d12, 0.8f);
        Draw.Rect(g, x - 1 / z, y - 1 / z, w + 2 / z, h + 2 / z, back);
        Draw.Rect(g, x, y, w * hull, h, Palette.Hex(hull > 0.5 ? 0x6fd08cu : hull > 0.25 ? 0xe8c14au : 0xe05a4au));
        if (e.MaxShield > 0)
        {
            y -= h + 1 / z;
            Draw.Rect(g, x - 1 / z, y - 1 / z, w + 2 / z, h + 1 / z, back);
            Draw.Rect(g, x, y, w * (e.Shield / e.MaxShield), h, Palette.Hex(0x5aa9e6));
            // Knocked down: the bar shows the time before the shield starts to come back, in red.
            if (e.ShieldDown > 0) Draw.Rect(g, x, y, w * Math.Min(1, e.ShieldDown / Worlds.ShieldBreak(e.Size)), h, Palette.Hex(0xe05a4a, 0.8f));
        }
        LevelMarks(g, e, x + w / 2, hullY + h + 5 / z, z);
    }

    /// <summary>Clear spots in the fog mask, where the player's ships and structures see.</summary>
    void DrawFogHoles(CanvasItem g)
    {
        var brush = Assets.Frame("fog-brush");
        foreach (var e in World.Entities)
        {
            // Allies' eyes clear the fog as the player's own do.
            if (!Worlds.Allies(World, e.Side, Opts.Player)) continue;
            var r = Vision.VisionOf(e);
            if (r <= 0) continue;
            var size = (float)(2 * r / fogCell);
            g.DrawTextureRect(brush, new Rect2((float)((e.X + Margin) / fogCell) - size / 2, (float)((e.Y + Margin) / fogCell) - size / 2, size, size), false);
        }
    }
}
