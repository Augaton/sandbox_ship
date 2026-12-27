// The battle's terrain on screen (Sim/Terrain.cs): nebulae as drifts of cloud, belts as packed
// rocks, gravity wells as threads of dust spiralling into a dark heart. What never moves is drawn
// once, on two canvases (the clouds smoothed, the rocks left crisp), again only if the terrain
// changes (a replica's arrives with its first whole snapshot). A well is a sprite of its own with
// a shader that reads what is drawn under it (the backdrop, clouds, rocks): it bends that light a
// little, dims it toward the heart and lays the moving threads over it, with no line anywhere
// (the user's pick in the "Puits gravitationnel" workshop, direction D, at its starting values).
// All of it lies under the fog of war, dimmed there. Not in the web version.
using Godot;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using static SandboxShip.Sim.Worlds;

namespace SandboxShip.Battle;

public partial class BattleScreen
{
    public static readonly Color NebulaTint = Palette.Hex(0x9a78e6), NebulaEdge = Palette.Hex(0x4fb8cc);
    public static readonly Color RockTint = Palette.Hex(0x8a7f70), WellTint = Palette.Hex(0x6fa8ff);

    /// <summary>
    /// A well, on its square (UV across it, `radius` in world units). The screen under it is read
    /// back: bent toward the heart (a point lens, tapered to nothing at the rim) and turned a
    /// little, shimmering faintly along the rim, dimmed and reddened toward the heart; threads of
    /// dust run in along trailing spirals over it, and the heart is black with a thin ring of light.
    /// The zoom comes from the square itself (how fast UV runs across a screen pixel), so nothing
    /// is set per frame. No `pow` of a negative and no reversed `smoothstep`: both are undefined.
    /// The noise is read from `noise_tex` (WellNoise), two slices a sample, rather than worked out
    /// from eight hashes. Opaque within its circle and discarded outside it, the well is not blended:
    /// on an HD 620, most of what it costs is memory traffic (the copy of the screen, its square).
    /// </summary>
    const string WellShader = """
        shader_type canvas_item;
        render_mode blend_disabled;
        uniform sampler2D screen_texture : hint_screen_texture, filter_linear, repeat_disable;
        uniform float radius = 300.0;
        uniform sampler2D noise_tex : filter_linear, repeat_enable;
        const vec3 HOT = vec3(0.894, 0.925, 1.0);
        const vec3 MID = vec3(0.435, 0.659, 1.0);
        const vec3 DUST = vec3(0.2, 0.255, 0.369);

        // Value noise in 3D: the texture holds one tiling slice of 32 cells; each whole z is that
        // slice shifted by whole cells (37, 17), so two neighbouring z hold unrelated values.
        float noise3(vec3 x) {
            float z = mod(floor(x.z), 32.0), f = fract(x.z);
            f = f * f * (3.0 - 2.0 * f);
            float a = texture(noise_tex, (x.xy + z * vec2(37.0, 17.0)) / 32.0).r;
            float b = texture(noise_tex, (x.xy + (z + 1.0) * vec2(37.0, 17.0)) / 32.0).r;
            return mix(a, b, f);
        }
        vec2 turn(vec2 v, float a) { float c = cos(a), s = sin(a); return vec2(c * v.x - s * v.y, s * v.x + c * v.y); }
        float down(float lo, float hi, float x) { return 1.0 - smoothstep(lo, hi, x); }
        float sq(float x) { return x * x; }

        void fragment() {
            // UV and the screen's UV per screen pixel: world units per pixel, screen UV per world unit.
            vec2 duv = vec2(dFdx(UV.x), dFdy(UV.y));
            vec2 dsuv = vec2(dFdx(SCREEN_UV.x), dFdy(SCREEN_UV.y));
            float R = radius;
            vec2 d = (UV - 0.5) * 2.0 * R;
            float r = length(d), q = r / R;
            if (q >= 1.0) discard;
            float px = 2.0 * R * abs(duv.x);
            vec2 to_screen = dsuv / (2.0 * R * duv);
            vec2 dir = d / max(r, 1e-4);
            float rc = 0.07 * R;
            float fall = 1.0 - q * q;
            fall *= fall;
            float t = TIME;

            vec2 src = d - dir * (sq(0.05 * R) / max(r, rc * 0.5 + px)) * fall;
            src = turn(src, 0.28 * fall * fall);
            // The rim's shimmer, only where it shows (the band is under 1 % inside 0.88).
            if (q > 0.88) {
                float band = exp(-sq((q - 0.955) / 0.035));
                vec2 jit = vec2(noise3(vec3(d * 0.05, t * 0.6)), noise3(vec3(d * 0.05 + 17.0, t * 0.6))) - 0.5;
                src += jit * band * 2.1 * px;
            }
            vec3 col = texture(screen_texture, SCREEN_UV + (src - d) * to_screen).rgb;

            float inner = 1.0 - q;
            col *= mix(vec3(1.0), vec3(0.4, 0.29, 0.25), 0.3 * (0.25 + 0.75 * inner * inner) * down(0.9, 1.0, q));
            col *= 1.0 - 0.036 * down(0.975, 1.0, q);

            // Along a thread, the angle less 1.6 times log(q) holds: its cosine and sine are the
            // direction turned back by that much (no atan to take).
            float lq = log(max(q, 1e-3));
            float k = 1.6 * lq, ck = cos(k), sk = sin(k);
            vec3 p = vec3((dir.x * ck + dir.y * sk) * 4.0, (dir.y * ck - dir.x * sk) * 4.0, lq * 1.4 + t * 0.35);
            float n = 0.65 * noise3(p) + 0.35 * noise3(p * 2.1 + 5.0);
            float ridge = 1.0 - abs(2.0 * n - 1.0), ridge2 = ridge * ridge;
            float line = ridge2 * ridge2 * ridge;
            // Threads too fine for the screen fade to a haze.
            line = mix(0.16, line, smoothstep(3.0, 8.0, 0.251327 * r / px));
            float prof = down(0.7, 1.0, q) * smoothstep(0.07, 0.15, q);
            col += mix(DUST * 1.7, MID, inner) * line * prof * (0.35 + 0.65 * inner) * 0.55;
            col *= 1.0 - 0.25 * prof * (1.0 - line) * inner;

            float aa = 1.2 * px;
            if (r < rc * 1.6 + 4.0 * aa) {
                col *= smoothstep(rc - aa, rc + aa, r);
                col += HOT * exp(-sq((r - rc * 1.12) / max(aa, rc * 0.05))) * 0.34;
            }
            COLOR = vec4(col, 1.0);
        }
        """;

    DrawCanvas clouds = null!, rocks = null!;
    /// <summary>The terrain the static canvases and the wells show: drawn again when the world's changes.</summary>
    int terrainDrawn = -1;
    readonly List<Sprite2D> wells = [];
    static Shader? wellShader;
    static ImageTexture? wellQuad, wellNoise;
    static readonly StringName NoiseParam = "noise_tex";

    void BuildTerrainView()
    {
        clouds = new DrawCanvas { ZIndex = Depth.Z(Depth.Field) - 2, TextureFilter = CanvasItem.TextureFilterEnum.Linear, OnDraw = PaintClouds };
        rocks = new DrawCanvas { ZIndex = Depth.Z(Depth.Field) - 1, TextureFilter = Assets.Filter(Assets.Asteroids[0]), OnDraw = PaintRocks };
        worldRoot.AddChild(clouds);
        worldRoot.AddChild(rocks);
    }

    void RedrawTerrain()
    {
        var signature = World.Terrain.Count == 0 ? 0 : World.Terrain.Count * 31 + World.Terrain[^1].Id;
        if (signature == terrainDrawn) return;
        terrainDrawn = signature;
        clouds.QueueRedraw();
        rocks.QueueRedraw();
        PlaceWells();
    }

    /// <summary>One sprite a well, its square: the shader works out the zoom from it, and Godot leaves it out when out of view.</summary>
    void PlaceWells()
    {
        foreach (var s in wells) s.QueueFree();
        wells.Clear();
        foreach (var p in World.Terrain)
        {
            if (p.Kind != TerrainKind.Well) continue;
            wellQuad ??= ImageTexture.CreateFromImage(Image.CreateEmpty(4, 4, false, Image.Format.Rgba8));
            var material = new ShaderMaterial { Shader = wellShader ??= new Shader { Code = WellShader } };
            material.SetShaderParameter(RadiusParam, (float)p.Radius);
            material.SetShaderParameter(NoiseParam, wellNoise ??= WellNoise());
            var sprite = new Sprite2D
            {
                Texture = wellQuad, Material = material, ZIndex = Depth.Z(Depth.Field + 0.5),
                Position = new Vector2((float)p.X, (float)p.Y), Scale = Vector2.One * (float)(2 * p.Radius / 4),
            };
            worldRoot.AddChild(sprite);
            wells.Add(sprite);
        }
    }

    /// <summary>
    /// The wells' noise: a lattice of 32 x 32 random values that tiles, eased between its points
    /// as smoothstep does, 8 texels a cell, in half floats (eight bits would band the thin threads).
    /// </summary>
    static ImageTexture WellNoise()
    {
        const int Cells = 32, Per = 8, Size = Cells * Per;
        var lattice = new float[Cells * Cells];
        var seed = 0x2F6E2Bu;
        for (var i = 0; i < lattice.Length; i++)
        {
            seed = seed * 1664525 + 1013904223;
            lattice[i] = (seed >> 8) / 16777216f;
        }
        static float Ease(float f) => f * f * (3 - 2 * f);
        var bytes = new byte[Size * Size * 2];
        for (var y = 0; y < Size; y++)
        {
            var cy = (y + 0.5f) / Per;
            var (y0, fy) = ((int)cy, Ease(cy - (int)cy));
            for (var x = 0; x < Size; x++)
            {
                var cx = (x + 0.5f) / Per;
                var (x0, fx) = ((int)cx, Ease(cx - (int)cx));
                float At(int i, int j) => lattice[j % Cells * Cells + i % Cells];
                var top = At(x0, y0) + (At(x0 + 1, y0) - At(x0, y0)) * fx;
                var bottom = At(x0, y0 + 1) + (At(x0 + 1, y0 + 1) - At(x0, y0 + 1)) * fx;
                System.Buffers.Binary.BinaryPrimitives.WriteHalfLittleEndian(bytes.AsSpan((y * Size + x) * 2), (Half)(top + (bottom - top) * fy));
            }
        }
        return ImageTexture.CreateFromImage(Image.CreateFromData(Size, Size, false, Image.Format.Rh, bytes));
    }

    /// <summary>The draws of a piece's look: its own, from its id, the same at every drawing.</summary>
    static Func<double> Draws(TerrainPatch p)
    {
        long seed = 7919L * p.Id + 17;
        return () => (seed = seed * 16807 % 2147483647) / 2147483647.0;
    }

    void PaintClouds(DrawCanvas g)
    {
        var cloud = Assets.Frame("ph-cloud");
        var size = cloud.GetWidth();
        foreach (var p in World.Terrain)
        {
            var rnd = Draws(p);
            switch (p.Kind)
            {
                case TerrainKind.Nebula:
                    // Overlapping drifts, denser toward the middle, violet shading to teal; few and
                    // broad, each a screenful of blending for the graphics card.
                    var n = (int)Math.Clamp(p.Radius / 28, 10, 22);
                    for (var i = 0; i < n; i++)
                    {
                        var a = rnd() * Math.Tau;
                        var d = Math.Sqrt(rnd()) * p.Radius * 0.65;
                        var r = p.Radius * (0.34 + rnd() * 0.3);
                        var tint = NebulaTint.Lerp(NebulaEdge, (float)rnd()) with { A = (float)(0.1 + rnd() * 0.08) };
                        Draw.Sprite(g, cloud, p.X + Math.Cos(a) * d, p.Y + Math.Sin(a) * d, rnd() * Math.Tau, r * 2 / size, tint);
                    }
                    break;
                case TerrainKind.Belt:
                    // A haze of dust along the band, under its rocks.
                    var (len, ux, uy) = Spine(p);
                    for (var t = 0.0; t <= len; t += p.Radius)
                    {
                        Draw.Sprite(g, cloud, p.X + ux * t, p.Y + uy * t, 0, p.Radius * 2.6 / size, RockTint with { A = 0.13f });
                    }
                    break;
            }
        }
    }

    void PaintRocks(DrawCanvas g)
    {
        var keys = Assets.Asteroids;
        // The rocks of every band, then drawn texture by texture: the renderer sends each run in one call.
        var laid = new List<(int Key, double X, double Y, double Rotation, double Size, float Shade)>();
        foreach (var p in World.Terrain)
        {
            switch (p.Kind)
            {
                case TerrainKind.Belt when keys.Count > 0:
                    var rnd = Draws(p);
                    var (len, ux, uy) = Spine(p);
                    var count = (int)Math.Round((len + 2 * p.Radius) * 2 * p.Radius / 1000);
                    for (var i = 0; i < count; i++)
                    {
                        // Along the band and across it, kept inside its rounded ends.
                        var t = -p.Radius + rnd() * (len + 2 * p.Radius);
                        var s = (rnd() * 2 - 1) * p.Radius * 0.95;
                        var (x, y) = (p.X + ux * t - uy * s, p.Y + uy * t + ux * s);
                        var big = rnd() < 0.12;
                        var shade = (float)(0.6 + rnd() * 0.4);
                        if (p.Distance(x, y) > p.Radius * 0.95) continue;
                        laid.Add(((int)(rnd() * keys.Count) % keys.Count, x, y, rnd() * Math.Tau, big ? 48 + rnd() * 26 : 16 + rnd() * 26, shade));
                    }
                    break;
            }
        }
        foreach (var rock in laid.OrderBy(r => r.Key))
        {
            var key = keys[rock.Key];
            Draw.Sprite(g, Assets.Frame(key), rock.X, rock.Y, rock.Rotation, rock.Size / Assets.OpaqueSize(key), new Color(rock.Shade, rock.Shade * 0.97f, rock.Shade * 0.94f));
        }
    }

    /// <summary>A band's length and the way it runs, from its first end.</summary>
    static (double Length, double Ux, double Uy) Spine(TerrainPatch p)
    {
        var len = Hypot(p.X2 - p.X, p.Y2 - p.Y);
        return len > 0 ? (len, (p.X2 - p.X) / len, (p.Y2 - p.Y) / len) : (0, 1, 0);
    }

    /// <summary>
    /// The terrain on a small map (the minimap, the lobby's preview), `sx` and `sy` pixels to the
    /// world's unit: clouds, bands, rings.
    /// </summary>
    public static void DrawTerrainMap(CanvasItem g, IReadOnlyList<TerrainPatch> terrain, double sx, double sy)
    {
        foreach (var p in terrain)
        {
            var at = new Vector2((float)(p.X * sx), (float)(p.Y * sy));
            var r = (float)Math.Max(2, p.Radius * sx);
            switch (p.Kind)
            {
                case TerrainKind.Nebula:
                    g.DrawCircle(at, r, NebulaTint with { A = 0.22f }, true, -1, true);
                    break;
                case TerrainKind.Belt:
                    var to = new Vector2((float)(p.X2 * sx), (float)(p.Y2 * sy));
                    var width = Math.Max(2, r * 1.6f);
                    g.DrawLine(at, to, RockTint with { A = 0.85f }, width, true);
                    g.DrawCircle(at, width / 2, RockTint with { A = 0.85f }, true, -1, true);
                    g.DrawCircle(to, width / 2, RockTint with { A = 0.85f }, true, -1, true);
                    break;
                case TerrainKind.Well:
                    g.DrawArc(at, r, 0, Mathf.Tau, 24, WellTint with { A = 0.6f }, 1, true);
                    g.DrawArc(at, r * 0.5f, 0, Mathf.Tau, 16, WellTint with { A = 0.8f }, 1, true);
                    break;
            }
        }
    }
}
