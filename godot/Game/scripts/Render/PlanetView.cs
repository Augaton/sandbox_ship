// The planet, wherever it shows: the battles' sky, the campaign's map, the menus. A ball wrapped in the
// map Sim/Globe.cs lays out, turning, its clouds drifting over it, lit from the same side as the hulls,
// under a thin air. With Settings.SmoothHulls off, the pack's pixel planet, played frame by frame.
// Both fill the same frame at the same size: what places them does not tell them apart.
using Godot;
using SandboxShip.Sim;

namespace SandboxShip.Render;

public static class PlanetView
{
    public const double Radius = 31;

    /// <summary>
    /// The pack's frame is 96 pixels, its ball 31 from the middle, its halo 7 more: this ball and its air
    /// keep to them. Read at the level of detail its size on screen calls for, worked out here: the
    /// renderer's own guess breaks where the map closes on itself. TIME starts again every hour: the
    /// ball's turn (90 s) and the clouds' (600 s) fit a whole number of times in it.
    /// </summary>
    const string Code = """
        shader_type canvas_item;
        uniform sampler2D map : filter_linear_mipmap, repeat_enable;
        const vec3 SUN = vec3(-0.55, -0.62, 0.56);
        const float BALL = 31.0 / 96.0, AIR = 0.22, WIDTH = 1024.0;
        // Where it starts, in turns, and whether it turns.
        instance uniform float start = 0.0;
        instance uniform float turns = 1.0;
        varying flat vec4 tint;
        void vertex() { tint = COLOR; }
        void fragment() {
            vec2 p = (UV - 0.5) / BALL;
            float far = length(p), pixel = max(fwidth(p.x), fwidth(p.y));
            vec3 up = vec3(p, sqrt(max(0.0, 1.0 - far * far)));
            // Leaning on its axis.
            vec3 at = vec3(up.x * 0.92 - up.y * 0.39, up.x * 0.39 + up.y * 0.92, up.z);
            vec2 spot = vec2(atan(at.x, at.z) / TAU + start + turns * TIME / 90.0, asin(clamp(at.y, -1.0, 1.0)) / PI + 0.5);
            float detail = max(0.0, log2(WIDTH / TAU * pixel / max(up.z, 0.25)));
            vec2 drift = spot + vec2(turns * TIME / 600.0, 0.0);
            vec4 ground = textureLod(map, spot, detail);
            float cloud = textureLod(map, drift, detail).a;
            // A cloud's shadow falls away from the sun.
            float shade = textureLod(map, drift + SUN.xy * 0.008, detail).a;
            float day = smoothstep(-0.12, 0.95, dot(up, SUN));
            float sea = smoothstep(0.02, 0.14, ground.b - ground.r);
            vec3 c = mix(ground.rgb * (1.0 - 0.45 * shade), vec3(0.95, 0.97, 1.0), cloud) * (0.025 + 1.15 * day);
            c += vec3(1.0, 0.94, 0.82) * 0.55 * sea * (1.0 - cloud) * pow(max(0.0, dot(up, normalize(SUN + vec3(0.0, 0.0, 1.0)))), 50.0);
            c = mix(c, vec3(0.36, 0.62, 1.0) * (0.04 + day), 0.7 * pow(1.0 - up.z, 2.5));
            // Past the ball, its air, brighter on the side of the sun.
            float thin = clamp(1.0 - (far - 1.0) / AIR, 0.0, 1.0);
            float air = 0.5 * thin * thin * thin * (0.25 + 0.75 * smoothstep(-0.7, 0.8, dot(p / max(far, 0.01), SUN.xy)));
            float ball = clamp((1.0 - far) / pixel + 0.5, 0.0, 1.0);
            COLOR = vec4(mix(vec3(0.42, 0.68, 1.0), c, ball), mix(air, 1.0, ball)) * tint;
        }
        """;

    static readonly StringName StartParam = "start", TurnsParam = "turns";
    static ShaderMaterial? ball;
    static ImageTexture? blank;

    /// <summary>The map's bytes (Globe.Map) made into a texture, on the main thread (Assets.Load).</summary>
    public static void Load(byte[] map)
    {
        using var img = Image.CreateFromData(Globe.Width, Globe.Height, false, Image.Format.Rgba8, map);
        img.GenerateMipmaps();
        ball = new ShaderMaterial { Shader = new Shader { Code = Code } };
        ball.SetShaderParameter("map", ImageTexture.CreateFromImage(img));
        using var white = Image.CreateEmpty(1, 1, false, Image.Format.Rgba8);
        white.Fill(Colors.White);
        blank = ImageTexture.CreateFromImage(white);
        blank.SetSizeOverride((Vector2I)Assets.Frame(Assets.Planet).GetSize());
    }

    /// <summary>What a control draws, in place of the pack's frames, for the ball to show there; null in pixels.</summary>
    public static Texture2D? On(CanvasItem item, double start, bool turning)
    {
        if (!Assets.SmoothNow || blank is null) return null;
        item.Material = ball;
        item.SetInstanceShaderParameter(StartParam, (float)start);
        item.SetInstanceShaderParameter(TurnsParam, turning ? 1f : 0f);
        return blank;
    }

    /// <summary>A planet on a map or in a sky, `start` turns into its day.</summary>
    public static Node2D Make(double start = 0, bool turning = true)
    {
        var smooth = new Sprite2D();
        if (On(smooth, start, turning) is { } t)
        {
            smooth.Texture = t;
            return smooth;
        }
        smooth.Free();
        var key = Assets.Planet;
        var frames = Assets.Frames(key);
        if (frames <= 1) return new Sprite2D { Texture = Assets.Frame(key) };
        var a = new AnimatedSprite2D { SpriteFrames = Assets.Anim(key, true, 8) };
        if (turning) a.Play();
        a.Frame = (int)(start * frames) % frames;
        return a;
    }
}
