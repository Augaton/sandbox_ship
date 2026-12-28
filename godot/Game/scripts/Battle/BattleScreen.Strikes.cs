// Strikes and charged blows (not in the web version), redone with the user in the workshop page
// "Capacités, deuxième partie" (its export of 2026-12-04): the orbital strike as a rain of shells,
// the star lance's strike as a pillar of light out of the stars, its charge running along the
// conduits of its portholes, the spinal beam climbing the titan's spine, the jammer's electronic
// snow. Cells on the world's grid, a short heat ramp dithered between its steps, and what a blow
// does painted on the pixels of what fires it or takes it: no ring, no soft halo. Since 2026-12-27,
// at the user's asking, the rays, the star lance's zone and the marks they leave on a hull are drawn
// continuous with the smooth drawing (`soft` in the shaders); the cells are what the pixel style shows.
//
// Large areas of cells (the lance's zone, its pillar, the spinal beam) are shaders on quads; the
// marks on a hull are shaders on its distance field (Assets.Field), as the rust is.
using Godot;
using SandboxShip.Core;
using SandboxShip.Render;
using SandboxShip.Sim;
using SandboxShip.Sim.Data;
using SandboxShip.Ui;

namespace SandboxShip.Battle;

public partial class BattleScreen
{
    // The user's choices, one line a blow.
    /// <summary>Orbital strike, « Pluie d'obus » with a glowing edge: how readable its zone is, its blasts, its shells.</summary>
    const double OrbitalRead = 0.55, OrbitalFlash = 1, OrbitalDebris = 0.6, OrbitalShake = 0.5;
    const int OrbitalShells = 9;
    /// <summary>
    /// The star lance's strike, « Pilier venu des étoiles », a small countdown above the zone. Its
    /// zone's fill was set to nothing: no flat light and no rain during the warning, only cells
    /// twinkling at its rim and the pilot ray.
    /// </summary>
    const double LanceEdge = 0.1, LanceGlow = 1, LanceScorch = 0.7, LanceDebris = 0.7, LanceBlind = 0.4, LanceShake = 0.6;
    const int LanceCell = 3;
    /// <summary>Its charge, « Conduits des hublots ».</summary>
    const double ChargeGlow = 1, ChargePulse = 0.5, ChargeSparks = 0.5, ChargeShot = 0.8;
    /// <summary>The spinal beam, « Le long de l'échine », aimed in dots.</summary>
    const double BeamWidth = 1, BeamGlow = 1, BeamScars = 0.7, BeamSparks = 0.6, BeamRecoil = 0.5;
    /// <summary>Jamming, « Neige électronique ».</summary>
    const double JamDensity = 0.6, JamStatic = 0.6, JamGlow = 1;

    /// <summary>Where light comes down from: slanted, from the top left, as in the workshop.</summary>
    static readonly Vector2 Up = new Vector2(-0.28f, -0.96f).Normalized();
    static readonly float UpAngle = Up.Angle();
    /// <summary>Heat as a short pixel-art ramp, dark red to white.</summary>
    static readonly Color[] Ramp = [C8(44, 18, 24), C8(112, 28, 22), C8(184, 50, 26), C8(234, 100, 34), C8(252, 164, 62), C8(255, 220, 136), C8(255, 244, 212), C8(255, 255, 255)];
    static readonly int[] Bayer = [0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5];
    /// <summary>The star lance's lens and portholes in its sprite's pixels (ShipForge.ForgeLance, 102 pixels): the lens a disc of 6 round (51, 51).</summary>
    static readonly Vector2 Lens = new(51, 51);
    static readonly Vector2[] Ports = [new(71.5f, 31), new(71.5f, 69), new(35.5f, 69), new(35, 31)];

    /// <summary>Ordered dithering (4 × 4 Bayer): a threshold in (0, 1) for each cell of the grid.</summary>
    static double Bay(int gx, int gy) => (Bayer[((gy & 3) << 2) | (gx & 3)] + 0.5) / 16;
    static Color RampAt(double h, int gx, int gy) => Ramp[Math.Clamp((int)Math.Floor(Math.Clamp(h, 0, 1) * 7 + Bay(gx, gy)), 0, 7)];

    /// <summary>The ramp without its steps, for the smooth drawing.</summary>
    static Color RampOf(double h)
    {
        var v = Math.Clamp(h, 0, 1) * 7;
        var i = Math.Min(6, (int)v);
        return Ramp[i].Lerp(Ramp[i + 1], (float)(v - i));
    }

    /// <summary>An integer hash in [0, 1): what flickers in every cell, every frame.</summary>
    static double Ih(int x, int y, int t)
    {
        unchecked
        {
            var h = (uint)(x * 374761393 + y * 668265263 + t * 1274126177);
            h = (h ^ (h >> 13)) * 1103515245u;
            return (h ^ (h >> 16)) / 4294967296.0;
        }
    }

    static double BackOut(double u)
    {
        const double c = 1.70158;
        return 1 + (c + 1) * Math.Pow(u - 1, 3) + c * (u - 1) * (u - 1);
    }

    // Shaders.

    /// <summary>
    /// The cells' helpers, as the workshop has them: the hash, the dither, the ramp. With `soft`, the
    /// smooth drawing (Assets.SmoothNow), what they draw is continuous: no cells, no dither. The shader
    /// that takes them declares it.
    /// </summary>
    const string CellLib = """
        float ih(int x, int y, int t) {
            uint h = uint(x) * 374761393u + uint(y) * 668265263u + uint(t) * 1274126177u;
            h = (h ^ (h >> 13u)) * 1103515245u;
            return float(h ^ (h >> 16u)) / 4294967296.0;
        }
        float bay(int x, int y) {
            int b[16] = int[16](0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5);
            return (float(b[((y & 3) << 2) | (x & 3)]) + 0.5) / 16.0;
        }
        vec3 ramp(int i) {
            vec3 r[8] = vec3[8](vec3(44.0, 18.0, 24.0), vec3(112.0, 28.0, 22.0), vec3(184.0, 50.0, 26.0), vec3(234.0, 100.0, 34.0),
                vec3(252.0, 164.0, 62.0), vec3(255.0, 220.0, 136.0), vec3(255.0, 244.0, 212.0), vec3(255.0, 255.0, 255.0));
            return r[clamp(i, 0, 7)] / 255.0;
        }
        int rampI(float h, int x, int y) { return clamp(int(floor(clamp(h, 0.0, 1.0) * 7.0 + bay(x, y))), 0, 7); }
        // The color of that heat: a step of the ramp, or between two.
        vec3 heated(float h, int x, int y) {
            if (!soft) return ramp(rampI(h, x, y));
            float v = clamp(h, 0.0, 1.0) * 7.0;
            return mix(ramp(int(v)), ramp(int(v) + 1), fract(v));
        }
        // The hash of a whole number, or eased between two of them.
        float eased(float v, int y, int t) {
            int i = int(floor(v));
            return mix(ih(i, y, t), ih(i + 1, y, t), smoothstep(0.0, 1.0, fract(v)));
        }
        // How much of a long strip of light is left at `along` (0 at its foot, 1 at its end): it fades, then breaks into sparse cells.
        float fadeAlong(int i, int j, float along) {
            float a = 1.0 - smoothstep(0.2, 1.0, along);
            return !soft && along > 0.55 && ih(i, j, 7) > a * 1.6 ? 0.0 : a;
        }

        """;

    /// <summary>
    /// The star lance's zone, on a square 2.1 radii wide, cells on the world's grid. Warning: cells
    /// twinkling toward its rim. After the impact: molten, cooling in patches by noise, then dark
    /// ash thinning out, its rim a little ragged. Premultiplied: the ash lays, the heat adds.
    /// </summary>
    const string ZoneShader = """
        shader_type canvas_item;
        render_mode blend_premul_alpha;
        uniform bool soft = false;
        uniform vec2 center;
        uniform float radius = 420.0;
        uniform float cell = 3.0;
        uniform float impact = 0.0;
        uniform float k = 0.0;
        uniform float since = 0.0;
        uniform float clock = 0.0;
        uniform float edge = 0.1;
        uniform float glow = 1.0;
        uniform float cool = 3.0;
        uniform float ash = 0.0;
        uniform float seed = 0.0;

        """ + CellLib + """
        float h2(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
        float vnoise(vec2 p) {
            vec2 i = floor(p), f = fract(p);
            vec2 s = f * f * (3.0 - 2.0 * f);
            return mix(mix(h2(i), h2(i + vec2(1.0, 0.0)), s.x), mix(h2(i + vec2(0.0, 1.0)), h2(i + vec2(1.0, 1.0)), s.x), s.y);
        }
        float fbm3(vec2 p) {
            return 0.55 * vnoise(p) + 0.3 * vnoise(vec2(p.x * 1.9 + p.y * 0.8 + 5.2, p.y * 1.9 - p.x * 0.8 + 1.3))
                + 0.15 * vnoise(vec2(p.x * 4.1 - p.y * 1.7, p.y * 4.1 + p.x * 1.7 + 9.1));
        }
        void fragment() {
            vec2 w = center + (UV - 0.5) * 2.1 * radius;
            ivec2 g = ivec2(floor(w / cell));
            vec2 at = soft ? w : (vec2(g) + 0.5) * cell;
            vec2 d = at - center;
            float u = length(d) / radius;
            vec4 o = vec4(0.0);
            if (impact < 0.5) {
                if (u <= 1.0) {
                    float ph = ih(g.x, g.y, 1) * 7.0;
                    float br = floor(ih(g.x, g.y, 2) * 4.0);
                    float lit = edge * (0.12 + 0.3 * k) * smoothstep(0.8, 1.0, u);
                    if (ih(g.x, g.y, int(floor(clock * 7.0 + ph))) < lit) o = vec4(vec3(1.0, 0.918, 0.769) * min(1.0, (0.6 + 0.1 * br) * glow), 0.0);
                    if (soft) o *= smoothstep(0.5, 0.05, length(fract(w / cell) - 0.5));
                }
            } else if (u <= 1.05) {
                bool inside = true;
                float rim = 1.0;
                if (u > 0.94 || (soft && u > 0.85)) {
                    float r = u * radius + 1.0;
                    float end = 0.95 + 0.09 * vnoise(d / r * 2.5 + vec2(seed, 7.0));
                    inside = u <= end;
                    if (soft) rim = 1.0 - smoothstep(end - 0.1, end, u);
                }
                if (inside) {
                    float n = fbm3(at * 0.012 + vec2(seed, 3.0));
                    float kk = clamp((n - 0.5) * 1.8 + 0.5, 0.0, 1.0);
                    float life = max(0.05, cool * (0.3 + 0.8 * kk) * (1.0 - 0.3 * u * u));
                    float h = since < 0.1 ? 1.0 : 1.0 - (since - 0.1) / life;
                    vec3 rgb = vec3(0.0);
                    float a = 0.0;
                    float laid = ash * (0.35 - max(0.0, h)) / 0.35 * 0.8;
                    if (h < 0.35 && (soft || bay(g.x, g.y) < laid)) {
                        a = soft ? 0.85 * clamp(laid, 0.0, 1.0) : 0.85;
                        rgb = vec3(30.0, 22.0, 26.0) / 255.0 * a;
                    }
                    if (h > 0.0) {
                        float flick = soft ? vnoise(at * 0.05 + clock * 2.0) : ih(g.x, g.y, int(floor(clock * 10.0)));
                        // Soft, the last of it goes out instead of stopping at the ramp's dark red.
                        rgb += heated(h * (0.92 + 0.08 * flick), g.x, g.y) * min(1.0, (since < 0.1 ? 1.0 : 0.85) * glow) * (soft ? smoothstep(0.0, 0.15, h) : 1.0);
                    }
                    o = vec4(rgb, a) * rim;
                }
            }
            COLOR = o;
        }
        """;

    /// <summary>
    /// A column of cells going up the slant of the light, on a quad laid along it from its foot:
    /// the lance's pilot ray (mode 0), its pillar (1), clear round its foot, and a lance's shot (2).
    /// </summary>
    const string ColumnShader = """
        shader_type canvas_item;
        render_mode blend_add;
        uniform bool soft = false;
        uniform int n = 100;
        uniform int m = 1;
        uniform float cell = 3.0;
        uniform int mode = 0;
        uniform float alpha = 1.0;
        uniform float hot = 1.0;
        uniform float hole = 0.0;

        """ + CellLib + """
        void fragment() {
            int i = int(floor(UV.x * float(n))), j = int(floor(UV.y * float(m)));
            float mid = float(m - 1) / 2.0;
            float u = abs(float(j) - mid) / max(1.0, mid);
            float a = alpha * fadeAlong(i, j, float(i) / float(n));
            vec3 col;
            if (soft) {
                // Its light falls away from its middle, all along; it rises out of its foot.
                float across = (UV.y - 0.5) * float(m) * cell, up = UV.x * float(n) * cell;
                u = abs(UV.y * 2.0 - 1.0);
                float core = mode == 1 ? 1.0 - smoothstep(0.35, 0.95, u) : 1.0 - smoothstep(0.08, 0.4, u);
                col = mix(mode == 1 ? vec3(1.0, 0.75, 0.4) : vec3(1.0, 0.62, 0.28), vec3(1.0, 0.98, 0.92), core);
                a = alpha * (1.0 - smoothstep(0.1, 1.0, UV.x)) * (mode == 1 ? 1.0 - smoothstep(0.55, 1.0, u) : pow(1.0 - u, 1.6));
                if (mode == 1) a *= smoothstep(hole * 0.6, hole * 1.15, up * up + across * across) * (0.8 + 0.2 * eased(across / cell, 3, 0));
                else a *= smoothstep(0.0, 4.0 * cell, up);
            } else if (mode == 0) {
                col = m == 1 || u < 0.4 ? vec3(1.0, 0.98, 0.925) : u < 0.8 ? vec3(1.0, 0.839, 0.549) : vec3(0.925, 0.502, 0.196);
            } else if (mode == 1) {
                float lx = (float(i) + 0.5) * cell, ly = (float(j) - mid) * cell;
                if (lx * lx + ly * ly < hole) a = 0.0;
                col = u < 0.55 ? vec3(1.0) : u < 0.85 ? (hot > 0.5 ? vec3(1.0, 0.965, 0.863) : vec3(1.0, 0.878, 0.588)) : vec3(1.0, 0.729, 0.353);
                a *= 0.75 + 0.25 * ih(j, 3, 0);
            } else {
                col = u < 0.5 ? vec3(1.0) : u < 0.85 ? vec3(1.0, 0.886, 0.627) : vec3(0.941, 0.588, 0.235);
            }
            COLOR = vec4(col, clamp(a, 0.0, 1.0));
        }
        """;

    /// <summary>
    /// The spinal beam, on a quad from the titan's bow: rows of cells, a white core, a fringe in the
    /// side's color; bulges racing toward the target, ragged edges that run, a white head while it
    /// reaches out; it thins row by row as it dies.
    /// </summary>
    const string BeamShader = """
        shader_type canvas_item;
        render_mode blend_add;
        uniform bool soft = false;
        uniform int n = 600;
        uniform int m = 22;
        uniform float cell = 2.0;
        uniform float halfw = 10.0;
        uniform float w = 1.0;
        uniform float since = 0.0;
        uniform float head = 0.0;
        uniform float len = 1200.0;
        uniform float glow = 1.0;
        uniform vec3 race = vec3(1.0);

        """ + CellLib + """
        void fragment() {
            int i = int(floor(UV.x * float(n))), j = int(floor(UV.y * float(m)));
            float x = float(i) * cell;
            float mid = float(m - 1) / 2.0;
            float hw = max(0.5, halfw * w * (0.84 + 0.16 * sin((x - since * 2600.0) / 90.0 * 6.2831853)));
            float u = abs(float(j) - mid) / hw;
            vec4 o = vec4(0.0);
            if (soft) {
                x = UV.x * float(n) * cell;
                float y = (UV.y - 0.5) * float(m);
                hw = max(0.5, halfw * w * (0.88 + 0.12 * sin((x - since * 2600.0) / 90.0 * 6.2831853)));
                u = abs(y) / hw;
                // Its light, ragged where it ends and running with it; its core, whiter still at its head.
                float run = eased((x - since * 1800.0) / (9.0 * cell), int(floor(y / 3.0 + 50.0)), 5);
                float body = 1.0 - smoothstep(0.55, 0.95 + 0.25 * run, u), halo = 0.4 * exp(-1.3 * u * u);
                float core = 1.0 - smoothstep(0.2, 0.7, u);
                if (head < len) core = max(core, smoothstep(head - 60.0, head, x) * body);
                float ends = smoothstep(0.0, 14.0, x) * (1.0 - smoothstep(head - 18.0, head, x));
                o = vec4(mix(race, vec3(1.0), core), max(body, halo) * glow * ends);
            } else if (x <= head && u <= 1.0) {
                bool front = head - x < 3.0 * cell && head < len;
                int run = int(floor((x - since * 1800.0) / (6.0 * cell)));
                vec3 pale = mix(race, vec3(1.0), 0.5);
                if (front) o = vec4(1.0, 1.0, 1.0, glow);
                else if (u > 0.72) o = ih(j, run, 5) >= 0.35 ? vec4(race, 0.8 * glow) : vec4(0.0);
                else o = u < 0.42 ? vec4(1.0, 1.0, 1.0, glow) : vec4(pale, glow);
            }
            COLOR = vec4(o.rgb, clamp(o.a, 0.0, 1.0));
        }
        """;

    /// <summary>The fields' pixels as the sprite's: the field has a margin of Assets.FieldMargin all round.</summary>
    static readonly string FieldCells = """
        const float MARGIN = 16.0;

        """ + CellLib;

    /// <summary>
    /// On the titan's own pixels: a trail of light running up its spine (its four middle columns)
    /// from the stern, its head white; and its bow heating, the heat ramp dithered in its pixels.
    /// </summary>
    static readonly string SpineShader = Additive(FieldCommon) + FieldCells + """
        uniform vec4 box;
        uniform float front = 100000.0;
        uniform float fade = 0.0;
        uniform float heat = 0.0;
        uniform float clock = 0.0;
        void fragment() {
            vec2 px = pixel(UV, TEXTURE_PIXEL_SIZE);
            float d = DIST(px);
            vec2 s = px - MARGIN;
            int x = int(floor(s.x)), y = int(floor(s.y));
            vec4 o = vec4(0.0);
            if (soft) {
                float middle = (box.x + box.z + 1.0) / 2.0, r0 = 4.0 + 22.0 * heat;
                float near = 1.0 - clamp(length(vec2(s.x - middle, s.y - box.y)) / r0, 0.0, 1.0);
                float line = exp(-pow((s.x - middle) / 1.5, 2.0)) * smoothstep(front - 1.5, front + 1.5, s.y) * fade;
                line *= mix(0.75 + 0.25 * sin((s.y + clock * 70.0) * 0.52), 1.0, 1.0 - smoothstep(0.0, 14.0, s.y - front));
                vec3 trail = mix(vec3(1.0, 0.925, 0.659), vec3(1.0), 1.0 - smoothstep(0.0, 14.0, s.y - front));
                o = vec4(mix(trail, heated(heat * near, x, y), step(line, near * heat)), max(line, 0.9 * smoothstep(0.0, 0.35, near * heat)));
                o.a *= 1.0 - smoothstep(-1.5, 0.0, d);
            } else if (d < 0.0) {
                bool done = false;
                if (heat > 0.01) {
                    float cx = (box.x + box.z + 1.0) / 2.0, r0 = 4.0 + 22.0 * heat;
                    float dx = float(x) + 0.5 - cx, dy = float(y) - box.y;
                    float r = sqrt(dx * dx + dy * dy) / r0;
                    if (dy >= 0.0 && dy < r0 && r < 1.0) {
                        o = vec4(ramp(rampI(heat * (1.0 - r), x, y)), 0.9);
                        done = true;
                    }
                }
                if (!done && fade > 0.0 && float(y) >= front) {
                    int c = x - (int(floor((box.x + box.z + 1.0) / 2.0)) - 1);
                    if (c >= -1 && c <= 2) {
                        bool light = c == 0 || c == 1;
                        bool run = mod(float(y) + clock * 70.0, 12.0) < 4.0;
                        if (float(y) - front < 10.0) o = vec4(1.0, 1.0, 1.0, fade);
                        else if (light) o = vec4(1.0, 0.925, 0.659, (run ? 1.0 : 0.7) * fade);
                        else if (run) o = vec4(0.941, 0.588, 0.235, 0.55 * fade);
                    }
                }
            }
            COLOR = vec4(o.rgb, clamp(o.a * amount, 0.0, 1.0));
        }
        """;

    /// <summary>The cut a beam leaves in a hull it crossed: a band along its line, white then red, cooling in the hull's pixels. `amount` is its heat.</summary>
    static readonly string CutShader = Additive(FieldCommon) + FieldCells + """
        uniform vec2 p0;
        uniform vec2 nrm = vec2(0.0, 1.0);
        uniform float hw = 2.0;
        void fragment() {
            vec2 px = pixel(UV, TEXTURE_PIXEL_SIZE);
            float d = DIST(px);
            vec2 s = px - MARGIN;
            float dd = abs(dot(s - p0, nrm));
            vec4 o = vec4(0.0);
            if (d < 0.0 && dd <= hw) {
                int x = int(floor(s.x)), y = int(floor(s.y));
                float grain = soft ? 0.5 : ih(x, y, 9);
                o = vec4(heated(amount * (1.0 - 0.5 * dd / hw) * (0.85 + 0.15 * grain), x, y), min(1.0, 1.6 * amount));
                if (soft) o.a *= (1.0 - smoothstep(0.4, 1.0, dd / hw)) * (1.0 - smoothstep(-1.5, 0.0, d));
            }
            COLOR = o;
        }
        """;

    /// <summary>A jammed hull: lines of interference along its rows of pixels, and snow, as long as it stays jammed; soft lines and round grains in the smooth drawing.</summary>
    static readonly string StaticShader = Additive(FieldCommon) + """
        uniform float clock = 0.0;
        void fragment() {
            vec2 px = pixel(UV, TEXTURE_PIXEL_SIZE);
            float d = DIST(px);
            float inside = 1.0 - smoothstep(-1.2, 0.0, d);
            float tick = floor(clock * 18.0);
            float row = floor(px.y);
            float band = step(0.84, hash(vec2(row * 0.37 + seed, tick))) * step(0.35, hash(vec2(floor(px.x / 5.0) + tick * 1.3, row)));
            float snow = step(0.95, hash(floor(px) + vec2(tick * 1.7, tick * 0.31) + seed));
            if (soft) {
                band = smoothstep(0.7, 0.92, noise(vec2(px.y * 0.9 + seed * 31.0, tick * 7.3))) * smoothstep(0.3, 0.6, noise(vec2(px.x * 0.16 + tick * 5.3, px.y * 0.35)));
                // A grain here and there, off the middle of its cell.
                vec2 spot = floor(px * 0.8), beat = vec2(tick * 1.7, tick * 0.31) + seed;
                vec2 off = fract(px * 0.8) - 0.5 - 0.5 * (vec2(hash(spot + beat + 5.3), hash(spot + beat + 9.1)) - 0.5);
                snow = step(0.93, hash(spot + beat)) * smoothstep(0.26, 0.05, length(off));
            }
            float a = inside * amount * (band * 0.85 + snow * 0.6);
            COLOR = vec4(mix(vec3(0.588, 0.784, 1.0), vec3(1.0), 0.55), clamp(a, 0.0, 1.0));
        }
        """;

    static Shader? zoneShader, columnShader, beamShader, spineShader, cutShader, staticShader;
    static readonly StringName CenterParam = "center", CellParam = "cell", ImpactParam = "impact", KParam = "k", SinceParam = "since", ClockParam = "clock",
        EdgeParam = "edge", GlowParam = "glow", CoolParam = "cool", AshParam = "ash", NParam = "n", MParam = "m", ModeParam = "mode", AlphaParam = "alpha",
        HotParam = "hot", HoleParam = "hole", HalfParam = "halfw", WParam = "w", HeadParam = "head", LenParam = "len", RaceParam = "race", BoxParam = "box",
        SoftParam = "soft", FrontParam = "front", FadeParam = "fade", HeatParam = "heat", P0Param = "p0", NrmParam = "nrm", HwParam = "hw";

    DrawCanvas strikeGround = null!, structPaint = null!;

    // State kept between frames. Strikes are known by where they fall and who called them: a
    // replica reads them again from each snapshot.

    sealed class Shell
    {
        public double X, Y, Show, Land, Seed;
        public bool Fell, Burst;
    }

    sealed class OrbitalFx
    {
        public double X, Y, R, Since, Landed = -1;
        public required Shell[] Shells;
        public double SeenAt;
    }

    sealed class LanceFx
    {
        public double X, Y, R, Since, Landed = -1, Seed, SeenAt;
        public List<int> Hit = [];
        public Sprite2D? Zone;
        public ShaderMaterial? Material;
    }

    sealed class SpinalFx
    {
        /// <summary>The ship it leaves, -1 while unknown: a replica is not told a strike's caller (SpinalOf finds it).</summary>
        public int Titan = -1;
        public int? By;
        public Side Side;
        public double X, Y, X2, Y2, Since, Fired = -1, SeenAt;
        public List<int> Hit = [];
        public Dictionary<int, double> Owed = [];
        public Sprite2D? Beam;
        public ShaderMaterial? Material;
    }

    readonly Dictionary<(double, double, int?), OrbitalFx> orbitals = [];
    readonly Dictionary<(double, double, int?), LanceFx> lanceStrikes = [];
    /// <summary>A list: a beam's line moves with its ship, it is no key.</summary>
    readonly List<SpinalFx> spinals = [];
    /// <summary>When each star lance last fired, by id, and the sparks its lens owes.</summary>
    readonly Dictionary<int, double> lanceFired = [], lensOwed = [];
    /// <summary>A lance's shot going up into the sky: its foot, when, how long, how wide and its cells.</summary>
    readonly List<(Vector2 Foot, double T0, double Life, double W, double Ps)> lanceShots = [];
    /// <summary>The electronic snow thrown over a jammed zone, for 0.8 s.</summary>
    readonly List<(double X, double Y, double R, double Seed, double T0)> snows = [];
    /// <summary>Hulls showing interference now, by id.</summary>
    readonly HashSet<int> staticShown = [];
    /// <summary>Column quads, reused from frame to frame; how many this frame took.</summary>
    readonly List<(Sprite2D Sprite, ShaderMaterial Material)> columns = [];
    int columnsUsed;
    /// <summary>How long a strike not seen in the battle any more is kept, waiting for its landing: a replica may get them apart.</summary>
    const double StrikeGrace = 0.5;

    void BuildStrikeLayers()
    {
        strikeGround = Layer(Depth.Structure - 0.5, "strikeGround", DrawStrikeGround);
        strikeGround.Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
        structPaint = Layer(Depth.Structure + 0.8, "structPaint", DrawLanceCharges);
    }

    void ClearStrikeFx()
    {
        foreach (var l in lanceStrikes.Values) l.Zone?.QueueFree();
        foreach (var s in spinals) s.Beam?.QueueFree();
        orbitals.Clear();
        lanceStrikes.Clear();
        spinals.Clear();
        lanceFired.Clear();
        lensOwed.Clear();
        lanceShots.Clear();
        snows.Clear();
        staticShown.Clear();
        // A replay's views outlive a jump back in time: nothing else would take these off their hulls.
        foreach (var v in views.Values)
        {
            if (v.Fx is not { } fx) continue;
            Shade(fx.Static, 0);
            Shade(fx.Cut, 0);
            Shade(fx.Spine, 0);
        }
    }

    static Sprite2D Quad(Node parent, Shader shader, double depth, out ShaderMaterial material)
    {
        blank ??= ImageTexture.CreateFromImage(Image.CreateEmpty(4, 4, false, Image.Format.Rgba8));
        material = new ShaderMaterial { Shader = shader };
        material.SetShaderParameter(SoftParam, Assets.SmoothNow);
        var sprite = new Sprite2D { Texture = blank, Material = material, ZIndex = Depth.Z(depth) };
        parent.AddChild(sprite);
        return sprite;
    }

    /// <summary>A column of cells this frame, `n` long and `m` wide, from `foot` up the light's slant.</summary>
    void Column(Vector2 foot, int n, int m, double cell, int mode, double alpha, double hot = 1, double hole = 0)
    {
        if (n < 1 || m < 1 || alpha <= 0.004) return;
        if (columnsUsed == columns.Count) columns.Add((Quad(worldRoot, columnShader ??= new Shader { Code = ColumnShader }, Depth.Fx - 0.05, out var made), made));
        // Drawn soft, a ray is as wide again with its glow.
        if (Assets.SmoothNow) m = mode == 1 ? m : 3 * m + 2;
        var (sprite, mat) = columns[columnsUsed++];
        var (len, wide) = ((float)(n * cell), (float)(m * cell));
        sprite.Visible = true;
        sprite.Position = foot + Up * (len / 2);
        sprite.Rotation = UpAngle;
        sprite.Scale = new Vector2(len / 4, wide / 4);
        mat.SetShaderParameter(NParam, n);
        mat.SetShaderParameter(MParam, m);
        mat.SetShaderParameter(CellParam, (float)cell);
        mat.SetShaderParameter(ModeParam, mode);
        mat.SetShaderParameter(AlphaParam, (float)alpha);
        mat.SetShaderParameter(HotParam, (float)hot);
        mat.SetShaderParameter(HoleParam, (float)hole);
    }

    /// <summary>The cells of the lance's effects: never under two pixels on screen, so that its zone still reads from afar.</summary>
    static double LanceCellAt(double z) => Math.Max(LanceCell, Js.Round(2 / z));

    /// <summary>A hull struck: a flash on a point of its edge and sparks thrown from it.</summary>
    void HitHull(Entity t, int sparks)
    {
        if (!views.TryGetValue(t.Id, out var v) || FxOf(v).Geo is not { } g || !CanSee(t)) return;
        var at = PlateOf(t, v, g).At(g.Edge[random.Next(g.Edge.Length)]);
        Fling(new Speck { Kind = SpeckKind.Flash, X = at.X, Y = at.Y, R = 7, C = C8(255, 220, 170), Life = 0.12 });
        for (var i = 0; i < sparks; i++)
        {
            var a = random.NextDouble() * Math.Tau;
            var v0 = Between(30, 120);
            Fling(new Speck { Kind = SpeckKind.Spark, X = at.X, Y = at.Y, Vx = Math.Cos(a) * v0, Vy = Math.Sin(a) * v0, Life = Between(0.25, 0.6), Ps = 1.4 });
        }
    }

    /// <summary>Foes of `side` within `r` of a point, by the edge of their hull.</summary>
    List<int> FoesWithin(Side side, double x, double y, double r)
    {
        var hit = new List<int>();
        foreach (var t in World.Entities)
        {
            if (t.Kind == EntityKind.Hardpoint || !Worlds.Foes(World, t.Side, side) || Worlds.Hypot(t.X - x, t.Y - y) - t.Radius * 0.5 > r) continue;
            hit.Add(t.Id);
        }
        return hit;
    }

    static (double X, double Y) InDisc(Random rng, double x, double y, double r)
    {
        var (rr, a) = (r * Math.Sqrt(rng.NextDouble()), rng.NextDouble() * Math.Tau);
        return (x + Math.Cos(a) * rr, y + Math.Sin(a) * rr);
    }

    // Events.

    /// <summary>A blow landing (StrikeLanded): what it does at once. A siege shell is the battle's own.</summary>
    void StrikeShown(Strike s)
    {
        switch (s.Kind)
        {
            case StrikeKind.Stellar:
                LanceLanded(s);
                return;
            case StrikeKind.Orbital:
                if (OrbitalOf(s) is { } o && o.Landed < 0)
                {
                    o.Landed = Seconds;
                    foreach (var id in FoesWithin(s.Side, s.X, s.Y, s.Radius)) if (World.Entities.Get(id) is { } t) HitHull(t, 6);
                }
                return;
            case StrikeKind.Shell:
                // A siege shell's burst; its side sees it in the fog too, its blast ringed above the veil.
                Blast(s.X, s.Y, s.Radius * 0.55, shards: false);
                Ripple(s.X, s.Y, s.Radius, Palette.Hex(0xe8a13a));
                if (Worlds.Allies(World, s.Side, Opts.Player) && !InSight(s.X, s.Y))
                {
                    var z = Zoom;
                    Add(topList, 700, (g, k) =>
                    {
                        var a = (float)(1 - k);
                        Draw.Disc(g, s.X, s.Y, s.Radius * 0.55 * (1 - 0.6 * k), Palette.Hex(0xfff2d0, 0.75f * a * a), z);
                        Draw.Ring(g, s.X, s.Y, s.Radius * (0.4 + 0.6 * k), Palette.Hex(0xe8a13a, 0.9f * a), 2.5 / z, z);
                    });
                }
                return;
            case StrikeKind.Beam:
                SpinalFired(s);
                return;
            case StrikeKind.Arm:
                ArmShown(s);
                return;
        }
    }

    OrbitalFx? OrbitalOf(Strike s)
    {
        var key = (s.X, s.Y, s.By);
        if (orbitals.TryGetValue(key, out var o)) return o;
        // Shells spread over the zone, none too near another, shown one after the other and
        // falling within half a second about the moment of the blow, in no order.
        var (n, r) = (OrbitalShells, s.Radius);
        var shells = new Shell[n];
        for (var i = 0; i < n; i++)
        {
            var p = InDisc(random, s.X, s.Y, r * 0.85);
            for (var t = 0; t < 30 && !shells.Take(i).All(q => Worlds.Hypot(q.X - p.X, q.Y - p.Y) > r * 0.28); t++) p = InDisc(random, s.X, s.Y, r * 0.85);
            shells[i] = new Shell { X = p.X, Y = p.Y, Show = 0.15 + (double)i / n * 1.7, Seed = random.NextDouble() };
        }
        var lands = Enumerable.Range(0, n).Select(i => Abilities.OrbitalDelay - 0.1 + (double)i / Math.Max(1, n - 1) * 0.5).OrderBy(_ => random.Next()).ToArray();
        for (var i = 0; i < n; i++) shells[i].Land = lands[i];
        return orbitals[key] = new OrbitalFx { X = s.X, Y = s.Y, R = r, Shells = shells, SeenAt = Seconds };
    }

    LanceFx LanceOf(Strike s)
    {
        var key = (s.X, s.Y, s.By);
        if (!lanceStrikes.TryGetValue(key, out var l)) lanceStrikes[key] = l = new LanceFx { X = s.X, Y = s.Y, R = s.Radius, Seed = random.NextDouble() * 50, SeenAt = Seconds };
        return l;
    }

    /// <summary>The star lance lands: hulls struck white, a glare over the screen, debris out of the whole zone, embers, smoke later, a strong shake.</summary>
    void LanceLanded(Strike s)
    {
        var l = LanceOf(s);
        if (l.Landed >= 0) return;
        l.Landed = Seconds;
        l.Since = Abilities.StarLanceDelay;
        l.Hit = FoesWithin(s.Side, s.X, s.Y, s.Radius);
        var (x, y, r) = (s.X, s.Y, s.Radius);
        if (!ViewRect().Grow((float)r).HasPoint(new Vector2((float)x, (float)y))) return;
        foreach (var id in l.Hit) if (World.Entities.Get(id) is { } t) HitHull(t, 8);
        if (!Settings.Current.ReduceMotion)
        {
            var a = LanceBlind * 0.8;
            Add(topList, 300, (g, k) =>
            {
                var v = ViewRect();
                Draw.Rect(g, v.Position.X, v.Position.Y, v.Size.X, v.Size.Y, C8(255, 250, 235, a * (1 - k) * (1 - k)));
            });
        }
        Shake(900, LanceShake * 0.016, true);
        if (Zoom < LodSimple) return;
        LightUp(new Vector2((float)x, (float)y), default, (float)r, 1.2);
        var ps = LanceCellAt(Zoom);
        var now = Seconds;
        for (int i = 0, n = (int)Js.Round(LanceDebris * 240); i < n; i++)
        {
            var (px, py) = InDisc(random, x, y, r * 0.95);
            var u = Worlds.Hypot(px - x, py - y) / r;
            var a = Math.Atan2(py - y, px - x) + Between(-0.25, 0.25);
            var v = Between(140, 380) * (0.3 + 0.7 * u);
            Fling(new Speck
            {
                Kind = SpeckKind.Debris, X = px, Y = py, Vx = Math.Cos(a) * v, Vy = Math.Sin(a) * v, Life = Between(0.9, 1.8), Ps = Between(ps * 0.6, ps * 1.1),
                N = random.NextDouble() < 0.6 ? 1 : 0, W = 1.3, T0 = now + Between(0.04, 0.2),
            });
        }
        for (int i = 0, n = (int)Js.Round(LanceDebris * 130); i < n; i++)
        {
            var (px, py) = InDisc(random, x, y, r);
            var v = Between(4, 14);
            Fling(new Speck { Kind = SpeckKind.Ember, X = px, Y = py, Vx = Up.X * v, Vy = Up.Y * v, Life = Between(1.6, 3.6), Ps = Between(ps * 0.5, ps * 0.8), Seed = random.NextDouble() * 100, T0 = now + Between(0.3, 1.2) });
        }
        for (int i = 0, n = (int)Js.Round(LanceDebris * 14); i < n; i++)
        {
            var (px, py) = InDisc(random, x, y, r * 0.85);
            var v = Between(14, 26);
            Smoke(px, py, Up.X * v, Up.Y * v, Between(12, 24), Between(2, 3.2), C8(70, 64, 66), Between(0.6, 2));
        }
    }

    /// <summary>How far a beam's start may be from where it was last seen, or from its ship's center, on a replica.</summary>
    const double SpinalStray = 60;

    /// <summary>What is shown of a spinal beam, its line brought to where the strike has it now.</summary>
    SpinalFx SpinalOf(Strike s)
    {
        var b = spinals.Find(q => q.Side == s.Side && q.By == s.By && (s.By is not null || Worlds.Hypot(q.X - s.X, q.Y - s.Y) < SpinalStray));
        if (b is null) spinals.Add(b = new SpinalFx { By = s.By, Side = s.Side });
        // Fired, it stays where it struck.
        if (b.Fired < 0) (b.X, b.Y, b.X2, b.Y2) = (s.X, s.Y, s.X2, s.Y2);
        if (b.Titan < 0)
        {
            var ship = World.Entities.Get(s.By) ?? World.Entities.FirstOrDefault(e => e.Kind == EntityKind.Ship && e.Side == s.Side
                && e.Abilities.Exists(a => a.Id == AbilityId.Spinal) && Worlds.Hypot(e.X - s.X, e.Y - s.Y) < SpinalStray);
            b.Titan = ship?.Id ?? -1;
        }
        return b;
    }

    /// <summary>
    /// The way a beam runs: out of its ship's bow while it charges, one with the hull as it is drawn (a
    /// replica gets the strike by jerks); once fired, or its ship unseen, as the strike has it.
    /// </summary>
    Vector2 SpinalWay(SpinalFx b)
    {
        if (b.Fired < 0 && World.Entities.Get(b.Titan) is { } ship && CanSee(ship)) return Vector2.Right.Rotated((float)ship.Angle);
        return new Vector2((float)(b.X2 - b.X), (float)(b.Y2 - b.Y)).Normalized();
    }

    /// <summary>The spinal beam fires: flashes on the hulls it crosses, smoke thrown out of the bow, a recoil, a short shake.</summary>
    void SpinalFired(Strike s)
    {
        var b = SpinalOf(s);
        if (b.Fired >= 0) return;
        (b.Fired, b.SeenAt) = (Seconds, Seconds);
        b.Since = Abilities.SpinalCharge;
        var (dx, dy) = (s.X2 - s.X, s.Y2 - s.Y);
        var len = Math.Max(1, Math.Sqrt(dx * dx + dy * dy));
        var (ux, uy) = (dx / len, dy / len);
        foreach (var t in World.Entities)
        {
            if (t.Kind == EntityKind.Hardpoint || !Worlds.Foes(World, t.Side, s.Side)) continue;
            var along = Math.Clamp((t.X - s.X) * ux + (t.Y - s.Y) * uy, 0, len);
            if (Worlds.Hypot(t.X - s.X - ux * along, t.Y - s.Y - uy * along) - t.Radius > s.Radius) continue;
            b.Hit.Add(t.Id);
            if (CanSee(t)) Fling(new Speck { Kind = SpeckKind.Flash, X = t.X - ux * t.Radius * 0.5, Y = t.Y - uy * t.Radius * 0.5, R = 12, C = C8(255, 236, 200), Life = 0.15 });
            Cut(t, b, ux, uy);
        }
        if (World.Entities.Get(b.Titan) is not { } titan || !CanSee(titan) || !ViewRect().Grow(300).HasPoint(new Vector2((float)titan.X, (float)titan.Y))) return;
        var bow = Bow(titan) ?? new Vector2((float)s.X, (float)s.Y);
        for (var side = -1; side <= 1; side += 2)
        {
            for (var i = 0; i < 2; i++)
            {
                var v = Between(20, 40);
                Smoke(bow.X, bow.Y, -uy * side * v - ux * 15, ux * side * v - uy * 15, Between(5, 9) * (0.5 + BeamRecoil), Between(0.8, 1.4));
            }
        }
        Shake(300, 0.002 + 0.005 * BeamRecoil, true);
    }

    /// <summary>The cut a beam leaves in a hull: its line in the hull's own pixels, worked out once, so that it moves with it.</summary>
    void Cut(Entity t, SpinalFx b, double ux, double uy)
    {
        if (!views.TryGetValue(t.Id, out var v) || FxOf(v) is not { Geo: { } g } fx) return;
        var p = PlateOf(t, v, g);
        Vector2 ToSprite(Vector2 w)
        {
            var d = w - p.Corner;
            return new Vector2(d.Dot(p.Ux) / p.Ux.LengthSquared(), d.Dot(p.Uy) / p.Uy.LengthSquared());
        }
        var a = ToSprite(new Vector2((float)b.X, (float)b.Y));
        var c = ToSprite(new Vector2((float)(b.X + ux * 100), (float)(b.Y + uy * 100)));
        var nrm = new Vector2(-(c.Y - a.Y), c.X - a.X).Normalized();
        fx.Cut ??= FieldSprite(t, v, cutShader ??= new Shader { Code = CutShader }, false);
        var m = (ShaderMaterial)fx.Cut.Material;
        m.SetShaderParameter(P0Param, a);
        m.SetShaderParameter(NrmParam, nrm);
        m.SetShaderParameter(HwParam, (float)Math.Max(1, 40 * BeamWidth * 0.28 / v.Scale));
        fx.CutAt = Seconds;
    }

    /// <summary>A titan's bow where its view lies now (recoil and all): the middle of its opaque box's first row.</summary>
    Vector2? Bow(Entity e)
    {
        if (!views.TryGetValue(e.Id, out var v) || FxOf(v).Geo is not { } g) return null;
        var b = g.Box;
        return PlateOf(e, v, g).At((b.Position.X + b.End.X) / 2.0, b.Position.Y + 1);
    }

    /// <summary>A star lance fires: a cross of light on its lens, a shot up into the sky, sparks, smoke out of its portholes; its lens drains.</summary>
    void LanceFired(int id)
    {
        lanceFired[id] = Seconds;
        if (World.Entities.Get(id) is not { } e || !CanSee(e) || !OnScreen(e.X, e.Y) || Zoom < LodSimple) return;
        if (!views.TryGetValue(id, out var v) || FxOf(v).Geo is not { } g) return;
        var p = PlateOf(e, v, g);
        var lens = p.At(Lens);
        var ps = p.Pixel;
        Fling(new Speck { Kind = SpeckKind.Cross, X = lens.X, Y = lens.Y, Ps = ps, N = 9, Life = 0.3, A = ChargeGlow });
        lanceShots.Add((lens, Seconds, 0.5 + 0.4 * ChargeShot, 12 * ps * (0.4 + 0.6 * ChargeShot), ps));
        for (var i = 0; i < 14; i++)
        {
            var a = random.NextDouble() * Math.Tau;
            var sp = Between(50, 140);
            Fling(new Speck { Kind = SpeckKind.Spark, X = lens.X, Y = lens.Y, Vx = Math.Cos(a) * sp, Vy = Math.Sin(a) * sp, Life = Between(0.25, 0.5), Ps = ps });
        }
        foreach (var port in Ports)
        {
            var at = p.At(port);
            Smoke(at.X, at.Y, Up.X * 14 + Between(-5, 5), Up.Y * 14 + Between(-5, 5), Between(3, 5), Between(1, 1.6), wait: 0.1);
        }
    }

    /// <summary>A jammer's blow: a bolt from its nose to the zone, a burst there, electronic snow over it, gone at once. The hulls it reached keep the interference.</summary>
    void JamCast(AbilityUsed a)
    {
        var (x, y) = (a.Tx, a.Ty);
        if (!OnScreen(x, y) && (World.Entities.Get(a.EntityId) is not { } far || !OnScreen(far.X, far.Y))) return;
        if (World.Entities.Get(a.EntityId) is { } e && CanSee(e))
        {
            var nose = new Vector2((float)(e.X + Math.Cos(e.Angle) * e.Radius), (float)(e.Y + Math.Sin(e.Angle) * e.Radius));
            Fling(new Speck { Kind = SpeckKind.Arc, Pts = Bolt(nose, new Vector2((float)x, (float)y), 0.12, 5), Life = 0.14, C = C8(150, 200, 255), G = JamGlow });
        }
        Fling(new Speck { Kind = SpeckKind.Pop, X = x, Y = y, C = C8(200, 230, 255), Life = 0.2, G = JamGlow });
        snows.Add((x, y, Abilities.Defs[AbilityId.Jam].Radius!.Value, random.NextDouble() * 100, Seconds));
    }

    // Every frame.

    /// <summary>The strikes under way and after: their state from the battle's, their quads, the marks on the hulls.</summary>
    void SyncStrikes(double delta)
    {
        var now = Seconds;
        var z = Zoom;
        var rect = ViewRect();
        columnsUsed = 0;
        foreach (var s in World.Strikes)
        {
            var since = s.Total - s.Delay;
            switch (s.Kind)
            {
                case StrikeKind.Orbital when OrbitalOf(s) is { } o:
                    (o.Since, o.SeenAt) = (since, now);
                    break;
                case StrikeKind.Stellar:
                {
                    var l = LanceOf(s);
                    (l.Since, l.SeenAt) = (since, now);
                    break;
                }
                case StrikeKind.Beam:
                {
                    var b = SpinalOf(s);
                    (b.Since, b.SeenAt) = (since, now);
                    break;
                }
            }
        }
        AimArms();
        SyncOrbitals(now, rect);
        SyncLanceStrikes(now, z, rect);
        SyncSpinals(now, delta, rect);
        SyncLanceCharges(delta, rect);
        foreach (var (foot, t0, life, w, ps) in lanceShots)
        {
            var k = (now - t0) / life;
            if (k < 0 || k >= 1) continue;
            Column(foot, (int)Math.Ceiling(1000 / ps), Math.Max(1, (int)Js.Round(w * (1 - k) / ps)), ps, 2, ChargeGlow * (1 - k * k));
        }
        lanceShots.RemoveAll(q => now - q.T0 >= q.Life);
        snows.RemoveAll(q => now - q.T0 >= 0.8);
        SyncStatic(rect);
        for (var i = columnsUsed; i < columns.Count; i++)
        {
            if (columns[i].Sprite.Visible) columns[i].Sprite.Visible = false;
        }
    }

    void SyncOrbitals(double now, Rect2 rect)
    {
        foreach (var (key, o) in orbitals)
        {
            // Gone without landing (a replay jumping back), or done.
            if (o.Landed < 0 && now - o.SeenAt > StrikeGrace)
            {
                orbitals.Remove(key);
                continue;
            }
            if (o.Landed >= 0) o.Since = Abilities.OrbitalDelay + (now - o.Landed);
            if (o.Since > Abilities.OrbitalDelay + 0.6)
            {
                orbitals.Remove(key);
                continue;
            }
            var shown = rect.Grow((float)(o.R + 600)).HasPoint(new Vector2((float)o.X, (float)o.Y));
            foreach (var q in o.Shells)
            {
                if (!q.Fell && o.Since >= q.Land - 0.2)
                {
                    q.Fell = true;
                    if (shown) Fling(new Speck { Kind = SpeckKind.Shell, X = q.X, Y = q.Y, Pt = new Vector2((float)(q.X + Up.X * 520), (float)(q.Y + Up.Y * 520)), Life = 0.2 });
                }
                if (q.Burst || o.Since < q.Land) continue;
                q.Burst = true;
                if (shown) ShellBurst(q.X, q.Y, 34);
            }
        }
    }

    /// <summary>A shell's blast in pixels: a flash, fireballs, debris thrown out, smoke left behind, a small shake.</summary>
    void ShellBurst(double x, double y, double r)
    {
        Play(Sound.Explosion, x, y, 0.35);
        if (Zoom < LodSimple) return;
        LightUp(new Vector2((float)x, (float)y), default, (float)r, 0.6);
        Fling(new Speck { Kind = SpeckKind.Blast, X = x, Y = y, R = r, W = 0.4, Life = 0.2, A = OrbitalFlash });
        for (var i = 0; i < 3; i++)
        {
            var (fx, fy) = InDisc(random, x, y, r * 0.55);
            fumes.Fire(fx, fy, Between(-12, 12), Between(-12, 12), Between(9, 16) * 2.8, Between(0.6, 1.2));
        }
        for (int i = 0, n = (int)Js.Round(OrbitalDebris * 10); i < n; i++)
        {
            var (dx, dy) = InDisc(random, x, y, r * 0.45);
            var a = Math.Atan2(dy - y, dx - x) + Between(-0.5, 0.5);
            var v = Between(70, 280) * 0.6;
            Fling(new Speck { Kind = SpeckKind.Debris, X = dx, Y = dy, Vx = Math.Cos(a) * v, Vy = Math.Sin(a) * v, Life = Between(0.8, 1.9), Ps = Between(1.5, 3), N = random.NextDouble() < 0.4 ? 1 : 0, W = 1.4 });
        }
        for (int i = 0, n = (int)Js.Round(1 + OrbitalDebris * 2); i < n; i++)
        {
            var (sx, sy) = InDisc(random, x, y, r * 0.8);
            Smoke(sx, sy, Between(-10, 10), Between(-10, 10), Between(8, 14), Between(1.6, 2.8), wait: Between(0.2, 0.6));
        }
        Shake(180, OrbitalShake * 0.004, true);
    }

    void SyncLanceStrikes(double now, double z, Rect2 rect)
    {
        var ps = LanceCellAt(z);
        var cool = 1.6 + 2.4 * LanceScorch;
        foreach (var (key, l) in lanceStrikes)
        {
            if (l.Landed < 0 && now - l.SeenAt > StrikeGrace)
            {
                l.Zone?.QueueFree();
                lanceStrikes.Remove(key);
                continue;
            }
            var t = l.Landed >= 0 ? now - l.Landed : -1;
            if (t > cool + 1.8)
            {
                l.Zone?.QueueFree();
                lanceStrikes.Remove(key);
                continue;
            }
            var shown = rect.Grow((float)(l.R + 1300)).HasPoint(new Vector2((float)l.X, (float)l.Y));
            if (l.Zone is null && shown)
            {
                l.Zone = Quad(worldRoot, zoneShader ??= new Shader { Code = ZoneShader }, Depth.Structure - 0.4, out var made);
                l.Material = made;
                l.Zone.Position = new Vector2((float)l.X, (float)l.Y);
                l.Zone.Scale = Vector2.One * (float)(2.1 * l.R / 4);
                made.SetShaderParameter(CenterParam, l.Zone.Position);
                made.SetShaderParameter(RadiusParam, (float)l.R);
                made.SetShaderParameter(EdgeParam, (float)LanceEdge);
                made.SetShaderParameter(GlowParam, (float)LanceGlow);
                made.SetShaderParameter(CoolParam, (float)cool);
                made.SetShaderParameter(SeedParam, (float)l.Seed);
            }
            if (l.Zone is null) continue;
            if (l.Zone.Visible != shown) l.Zone.Visible = shown;
            if (!shown) continue;
            var m = l.Material!;
            m.SetShaderParameter(CellParam, (float)ps);
            m.SetShaderParameter(ClockParam, (float)(now % 1000));
            if (t < 0)
            {
                var k = Math.Clamp(l.Since / Abilities.StarLanceDelay, 0, 1);
                m.SetShaderParameter(ImpactParam, 0f);
                m.SetShaderParameter(KParam, (float)k);
                // The pilot ray: one cell wide, then three, then five, fading toward the sky.
                var fl = 0.75 + 0.25 * Math.Sin(now * 31) * Math.Sin(now * 7);
                Column(new Vector2((float)l.X, (float)l.Y), (int)Math.Ceiling(1100 / ps), k < 0.4 ? 1 : k < 0.8 ? 3 : 5, ps, 0, (0.55 + 0.45 * k) * fl * LanceGlow);
                continue;
            }
            m.SetShaderParameter(ImpactParam, 1f);
            m.SetShaderParameter(SinceParam, (float)t);
            m.SetShaderParameter(AshParam, (float)((1 - Smooth(cool * 0.6, cool + 1.8, t)) * Math.Min(1, 0.3 + LanceScorch)));
            // The pillar, the zone's whole width, closing from the sides.
            if (t <= 0.7)
            {
                var w = t < 0.12 ? 1 : 1 - Smooth(0.12, 0.7, t);
                var q = ps * 2;
                var hot = 1 - Smooth(0.05, 0.5, t);
                Column(new Vector2((float)l.X, (float)l.Y), (int)Math.Ceiling(1300 / q), (int)Js.Round(2 * l.R * w / q), q, 1, (0.55 + 0.45 * hot) * LanceGlow, hot, l.R * l.R * 0.72);
            }
        }
    }

    void SyncSpinals(double now, double delta, Rect2 rect)
    {
        for (var i = spinals.Count - 1; i >= 0; i--)
        {
            var b = spinals[i];
            var titan = World.Entities.Get(b.Titan);
            var view = titan is not null ? views.GetValueOrDefault(titan.Id) : null;
            var t = b.Fired >= 0 ? now - b.Fired : -1;
            var over = (b.Fired < 0 && now - b.SeenAt > StrikeGrace) || t > 0.8 + 2 * BeamScars;
            var dir = SpinalWay(b);
            var (ux, uy) = ((double)dir.X, (double)dir.Y);
            // On the titan: the trail up its spine during the charge, the bow hot at its end and cooling after the shot.
            if (view is not null && titan is not null && FxOf(view) is { Geo: { } g } fx)
            {
                var s = t < 0 ? b.Since : Abilities.SpinalCharge + t;
                var k = s / Abilities.SpinalCharge;
                var fade = over ? 0 : t < 0 ? 1 : Math.Max(0, 1 - t / 0.3);
                var heat = over ? 0 : t < 0 ? Smooth(0.65, 1, k) : Math.Max(0, 1 - t / 1.4);
                var on = (fade > 0 || heat > 0.01) && CanSee(titan) && view.Shown;
                if (on && fx.Spine is null)
                {
                    fx.Spine = FieldSprite(titan, view, spineShader ??= new Shader { Code = SpineShader }, false);
                    var box = g.Box;
                    ((ShaderMaterial)fx.Spine.Material).SetShaderParameter(BoxParam, new Vector4(box.Position.X, box.Position.Y, box.End.X - 1, box.End.Y - 1));
                }
                Shade(fx.Spine, on ? BeamGlow : 0);
                if (on)
                {
                    var m = (ShaderMaterial)fx.Spine!.Material;
                    var box = g.Box;
                    m.SetShaderParameter(FrontParam, (float)(box.End.Y - 1 + (box.Position.Y - box.End.Y + 1) * Smooth(0, 0.8, k)));
                    m.SetShaderParameter(FadeParam, (float)fade);
                    m.SetShaderParameter(HeatParam, (float)heat);
                    m.SetShaderParameter(ClockParam, (float)(now % 1000));
                }
            }
            // The cuts, cooling over their life.
            var life = 0.8 + 2 * BeamScars;
            foreach (var id in b.Hit)
            {
                if (!views.TryGetValue(id, out var hv) || hv.Fx is not { Cut: { } cut } hfx) continue;
                var h0 = over || t < 0 ? 0 : 1 - (now - hfx.CutAt) / life;
                Shade(cut, h0 > 0 && hv.Shown ? h0 * Math.Min(1, BeamGlow) : 0);
            }
            if (over)
            {
                b.Beam?.QueueFree();
                spinals.RemoveAt(i);
                continue;
            }
            // Sparks from the hulls it crosses while it holds.
            var w = t < 0 || t >= 0.8 ? 0 : t < 0.07 ? 0.6 + 0.4 * t / 0.07 : t < 0.35 ? 1 : 1 - (t - 0.35) / 0.45;
            if (w > 0 && Zoom >= LodSimple)
            {
                foreach (var id in b.Hit)
                {
                    if (World.Entities.Get(id) is not { } e || !CanSee(e) || !OnScreen(e.X, e.Y)) continue;
                    var owed = Math.Min(b.Owed.GetValueOrDefault(id) + delta * 60 * BeamSparks, 4);
                    for (; owed >= 1; owed--)
                    {
                        var l = Between(-14, 14) * BeamWidth;
                        var back = Between(0.2, 0.6);
                        var (x, y) = (e.X - ux * e.Radius * back - uy * l, e.Y - uy * e.Radius * back + ux * l);
                        var a = Math.Atan2(-uy, -ux) + Between(-1.2, 1.2);
                        var v = Between(60, 220);
                        Fling(new Speck { Kind = SpeckKind.Spark, X = x, Y = y, Vx = Math.Cos(a) * v, Vy = Math.Sin(a) * v, Life = Between(0.2, 0.5), Ps = 1.6 });
                    }
                    b.Owed[id] = owed;
                }
            }
            // The beam itself.
            var bow = titan is not null && CanSee(titan) && Bow(titan) is { } at ? at : new Vector2((float)b.X, (float)b.Y);
            var end = new Vector2((float)b.X2, (float)b.Y2);
            var len = Math.Max(1, (end - bow).Dot(dir));
            var seen = rect.Grow(80).Intersects(new Rect2(bow, Vector2.Zero).Expand(end));
            if (w <= 0 || !seen)
            {
                if (b.Beam is { Visible: true }) b.Beam.Visible = false;
                continue;
            }
            const double ps = 2;
            var halfw = 40 * BeamWidth / 2 / ps;
            var (n, mm) = ((int)Math.Ceiling(len / ps), (int)Math.Ceiling(halfw * (Assets.SmoothNow ? 4.4 : 2)) + 2);
            if (b.Beam is null)
            {
                b.Beam = Quad(worldRoot, beamShader ??= new Shader { Code = BeamShader }, Depth.Fx - 0.05, out var made);
                b.Material = made;
                made.SetShaderParameter(CellParam, (float)ps);
                made.SetShaderParameter(HalfParam, (float)halfw);
                made.SetShaderParameter(GlowParam, (float)BeamGlow);
                var race = titan is not null ? Palette.Of(World, titan.Side) : Palette.Hex(0xe8a13a);
                made.SetShaderParameter(RaceParam, new Vector3(race.R, race.G, race.B));
            }
            b.Beam.Visible = true;
            b.Beam.Position = bow + dir * (float)(n * ps / 2);
            b.Beam.Rotation = dir.Angle();
            b.Beam.Scale = new Vector2((float)(n * ps / 4), (float)(mm * ps / 4));
            var mat = b.Material!;
            mat.SetShaderParameter(NParam, n);
            mat.SetShaderParameter(MParam, mm);
            mat.SetShaderParameter(WParam, (float)w);
            mat.SetShaderParameter(SinceParam, (float)t);
            mat.SetShaderParameter(HeadParam, (float)(len * Smooth(0, 0.07, t)));
            mat.SetShaderParameter(LenParam, (float)len);
        }
    }

    /// <summary>The ready lenses draw sparks in, one sprite pixel each.</summary>
    void SyncLanceCharges(double delta, Rect2 rect)
    {
        if (Zoom < LodSimple) return;
        foreach (var e in World.Entities)
        {
            if (e.Type != "starLance" || e.Build < 1 || e.Abilities.Count == 0 || ChargeOf(e) < 1) continue;
            if (!rect.Grow((float)e.Radius).HasPoint(new Vector2((float)e.X, (float)e.Y)) || !CanSee(e)) continue;
            if (!views.TryGetValue(e.Id, out var v) || FxOf(v).Geo is not { } g) continue;
            var owed = Math.Min(lensOwed.GetValueOrDefault(e.Id) + delta * 18 * ChargeSparks, 3);
            var p = PlateOf(e, v, g);
            var lens = p.At(Lens);
            for (; owed >= 1; owed--)
            {
                var a = random.NextDouble() * Math.Tau;
                var r = Between(30, 60) * p.Pixel;
                Fling(new Speck { Kind = SpeckKind.Pin, X = lens.X + Math.Cos(a) * r, Y = lens.Y + Math.Sin(a) * r, Pt = lens, Life = Between(0.5, 0.9), Ps = p.Pixel, A = ChargeGlow });
            }
            lensOwed[e.Id] = owed;
        }
    }

    static double ChargeOf(Entity e) => Math.Clamp(1 - e.Abilities[0].Cooldown / Abilities.Defs[AbilityId.StarLance].Cooldown, 0, 1);

    /// <summary>Jammed hulls (ships and structures) show interference while they stay jammed, coming up and going.</summary>
    void SyncStatic(Rect2 rect)
    {
        var clock = (float)(Seconds % 1000);
        foreach (var e in World.Entities)
        {
            if (e.Effects.Jammed <= 0 || e.Kind == EntityKind.Hardpoint) continue;
            if (!views.TryGetValue(e.Id, out var v)) continue;
            var since = Abilities.Jammed - e.Effects.Jammed;
            var amp = v.Shown && CanSee(e) && rect.Grow((float)e.Radius + 40).HasPoint(new Vector2((float)e.X, (float)e.Y))
                ? JamStatic * JamGlow * Smooth(0, 0.3, since) * (1 - Smooth(Abilities.Jammed - 0.8, Abilities.Jammed, since)) : 0;
            var fx = FxOf(v);
            if (amp > 0 && fx.Static is null && fx.Geo is not null) fx.Static = FieldSprite(e, v, staticShader ??= new Shader { Code = StaticShader }, false);
            Shade(fx.Static, amp);
            if (amp > 0 && fx.Static is not null)
            {
                ((ShaderMaterial)fx.Static.Material).SetShaderParameter(ClockParam, clock);
                staticShown.Add(e.Id);
            }
        }
        // Over, or gone.
        staticShown.RemoveWhere(id =>
        {
            if (World.Entities.Get(id) is { Effects.Jammed: > 0 }) return false;
            if (views.TryGetValue(id, out var v) && v.Fx is { } fx) Shade(fx.Static, 0);
            return true;
        });
    }

    // Drawing.

    /// <summary>Under the ships, added: the orbital zone's faint fill and the glow inside its rim, growing as the blow nears.</summary>
    void DrawStrikeGround(CanvasItem g)
    {
        var z = Zoom;
        var rect = ViewRect();
        var red = Palette.Hex(0xe05a4a);
        foreach (var o in orbitals.Values)
        {
            if (o.Landed >= 0 || !rect.Grow((float)o.R).HasPoint(new Vector2((float)o.X, (float)o.Y))) continue;
            var k = Math.Clamp(o.Since / Abilities.OrbitalDelay, 0, 1);
            Draw.Disc(g, o.X, o.Y, o.R, Alpha(red, OrbitalRead * 0.07 * (0.4 + 0.6 * k)), z);
            Draw.GlowRing(g, o.X, o.Y, o.R * 0.82, o.R * 0.93, o.R, Alpha(red, OrbitalRead * (0.5 + 0.5 * k) * 0.32), z);
        }
    }

    /// <summary>What the strikes light, added over the battle: the shells' aiming points, the pilot ray's foot, the struck hulls, the beam's dots, the snow.</summary>
    void StrikeLights(CanvasItem g, double z, double now)
    {
        var rect = ViewRect();
        var aim = C8(255, 52, 40);
        foreach (var o in orbitals.Values)
        {
            if (!rect.Grow((float)o.R).HasPoint(new Vector2((float)o.X, (float)o.Y))) continue;
            foreach (var q in o.Shells)
            {
                if (o.Since < q.Show || o.Since >= q.Land) continue;
                // Blinking each on its beat, then held for the last 0.7 s.
                var on = o.Since > Abilities.OrbitalDelay - 0.7 || ((o.Since - q.Show) * 3.2 + q.Seed) % 1 < 0.45;
                Strobe(g, new Vector2((float)q.X, (float)q.Y), aim, OrbitalRead * (on ? 0.95 : 0.3) + 0.05, on ? 0.8 : 0.5, on ? 6 : 3, z);
            }
        }
        var ps = LanceCellAt(z);
        foreach (var l in lanceStrikes.Values)
        {
            if (!rect.Grow((float)l.R).HasPoint(new Vector2((float)l.X, (float)l.Y))) continue;
            if (l.Landed < 0)
            {
                // The pilot ray's foot: a cross of cells on the world's grid, flickering.
                var k = Math.Clamp(l.Since / Abilities.StarLanceDelay, 0, 1);
                var fl = 0.75 + 0.25 * Math.Sin(now * 31) * Math.Sin(now * 7);
                var arm = 1 + (int)Js.Round(2 * k * fl);
                var (cx, cy) = (Math.Floor(l.X / ps), Math.Floor(l.Y / ps));
                var c = C8(255, 252, 240, fl * LanceGlow);
                if (Assets.SmoothNow) Draw.Glow(g, l.X, l.Y, (arm + 1.5) * 2.2 * ps, c, z);
                else for (var i = -arm; i <= arm; i++)
                {
                    Draw.Rect(g, (cx + i) * ps, cy * ps, ps, ps, c);
                    if (i != 0) Draw.Rect(g, cx * ps, (cy + i) * ps, ps, ps, c);
                }
                continue;
            }
            // The hulls in the zone, struck white.
            var t = now - l.Landed;
            if (t > 0.6) continue;
            var a = Math.Min(1, 1.6 * (1 - t / 0.6) * (1 - t / 0.6) * LanceGlow);
            foreach (var id in l.Hit)
            {
                if (World.Entities.Get(id) is not { } e || !views.TryGetValue(id, out var v) || !v.Shown || !CanSee(e)) continue;
                Silhouette(g, e, v, new Color(1, 1, 1, (float)a));
            }
        }
        foreach (var b in spinals)
        {
            // The warning shows to all, from where the beam was aimed when its titan is unknown or unseen.
            var titan = World.Entities.Get(b.Titan) is { } t0 && CanSee(t0) ? t0 : null;
            var dir = SpinalWay(b);
            var bow = titan is not null && Bow(titan) is { } at ? at : new Vector2((float)b.X, (float)b.Y);
            var len = Math.Max(1, (new Vector2((float)b.X2, (float)b.Y2) - bow).Dot(dir));
            var pale = Palette.Of(World, b.Side).Lerp(Colors.White, 0.5f);
            if (b.Fired < 0)
            {
                // Aimed in dots running out from the bow, brighter as the charge ends.
                var k = Math.Clamp(b.Since / Abilities.SpinalCharge, 0, 1);
                var cell = Math.Max(2, 1.5 / z);
                var n = (int)Math.Ceiling(len / cell);
                var off = (int)Math.Floor(now * 24);
                for (var i = ((off % 6) + 6) % 6; i < n; i += 6) Cell(g, bow, dir, i, cell, Alpha(pale, (0.25 + 0.45 * k) * Math.Min(1, 1 - (double)i / n * 0.6)));
                continue;
            }
            // Its last line breaks into dashes, going out from the bow toward the target.
            var t = now - b.Fired;
            if (t < 0.8 || t >= 1.1) continue;
            var u = (t - 0.8) / 0.3;
            const double ps2 = 2;
            var count = (int)Math.Ceiling(len / ps2);
            var tick = (int)Math.Floor(t * 90);
            for (var i = (int)Math.Ceiling(u * count); i < count; i++)
            {
                if ((i + tick) % 7 < 4) Cell(g, bow, dir, i, ps2, C8(255, 255, 255, (1 - u) * BeamGlow));
            }
        }
        foreach (var (x, y, r, seed, t0) in snows)
        {
            var u = (now - t0) / 0.8;
            if (u < 0 || u >= 1) continue;
            var n = (int)Js.Round(JamDensity * 900 * (1 - u));
            var tick = Math.Floor(now * 20);
            var size = Math.Max(1, 1.4 / z);
            for (var i = 0; i < n; i++)
            {
                var (h1, h2, h3) = (Fr(seed + i * 1.37 + tick * 7.13), Fr(seed + i * 2.71 + tick * 3.17), Fr(seed + i * 0.91 + tick));
                var (rr, a) = (r * Math.Pow(h1, 0.75), h2 * Math.Tau);
                var c = h3 > 0.7 ? C8(240, 246, 255, (1 - u) * JamGlow) : C8(130, 180, 255, 0.6 * (1 - u) * JamGlow);
                Draw.Bit(g, x + Math.Cos(a) * rr, y + Math.Sin(a) * rr, size, c);
            }
        }
    }

    /// <summary>One cell of a strip laid from `from` along `dir`: the i-th, `cell` wide; a spot of light, drawn smooth.</summary>
    static void Cell(CanvasItem g, Vector2 from, Vector2 dir, int i, double cell, Color c)
    {
        if (Assets.SmoothNow)
        {
            var spot = from + dir * (float)((i + 0.5) * cell);
            Draw.Glow(g, spot.X, spot.Y, cell * 1.6, c, 1);
            return;
        }
        var (ux, uy) = (dir * (float)cell, dir.Orthogonal() * (float)cell);
        var a = from + ux * i - uy * 0.5f;
        Draw.Quad(g, a, a + ux, a + ux + uy, a + uy, c);
    }

    /// <summary>A hull's sprite as a silhouette in the lights' layer, in `color`: struck white.</summary>
    static void Silhouette(CanvasItem g, Entity e, View v, Color color)
    {
        var l = v.Look.Layers[0];
        var tex = Assets.Frame(l.Key);
        var size = tex.GetSize();
        var offset = new Vector2((float)(l.X * e.Radius), (float)(l.Y * e.Radius)).Rotated(v.Rotation) * v.Root.Scale;
        g.DrawSetTransform(v.Position + offset, v.Rotation, v.Root.Scale * (float)v.Scale);
        g.DrawTexture(tex, -size / 2, color);
        g.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>The star lance's countdown, small above its zone, for whoever sees the zone.</summary>
    void DrawLanceCountdowns(DrawCanvas g, double z)
    {
        foreach (var s in World.Strikes)
        {
            if (s.Kind != StrikeKind.Stellar) continue;
            Draw.Text(g, UiTheme.Mono, $"{Math.Ceiling(s.Delay)}", s.X, s.Y - s.Radius - 12 / z, 12, Palette.Hex(0xfff2d0, 0.85f), z);
        }
    }

    /// <summary>
    /// The star lances' charge, painted on their own pixels: the lens dark after a shot, then
    /// heating along the ramp; at each quarter a porthole turns amber and its conduit carries light
    /// to the lens in dashes running inward; ready, the four flow together and the portholes blink.
    /// </summary>
    void DrawLanceCharges(CanvasItem g)
    {
        if (Zoom < LodSimple) return;
        var rect = ViewRect();
        var now = Seconds;
        foreach (var e in World.Entities)
        {
            if (e.Type != "starLance" || e.Build < 1 || e.Abilities.Count == 0) continue;
            if (!rect.Grow((float)e.Radius).HasPoint(new Vector2((float)e.X, (float)e.Y)) || !CanSee(e)) continue;
            if (!views.TryGetValue(e.Id, out var v) || !v.Shown || FxOf(v).Geo is not { } geo) continue;
            var p = PlateOf(e, v, geo);
            var c = ChargeOf(e);
            var ready = c >= 1;
            var fired = lanceFired.TryGetValue(e.Id, out var at) ? now - at : double.MaxValue;
            var drain = fired < 0.35 ? 1 - fired / 0.35 : 0;
            if (drain > 0) c = 0;
            var g1 = Math.Min(1, ChargeGlow);
            var smooth = Assets.SmoothNow;
            var lensH = ready ? 1 - 0.1 * ChargePulse * (0.5 + 0.5 * Math.Sin(now * 3)) : (c - 0.12) / 0.88 * 0.9;
            if (smooth)
            {
                // The lens, one glass: dark when spent, hotter in its middle as it heats.
                Color Glass(double h) => c < 0.12 && drain <= 0 ? C8(12, 10, 18, 0.8 * (1 - c / 0.12)) : Alpha(RampOf(h), Math.Min(1, 0.4 + c) * g1);
                var heat = drain > 0 ? 0.5 * drain : lensH;
                Draw.Dot(g, p.At(Lens), p.Ux * 6.5f, p.Uy * 6.5f, Glass(heat * 0.8), 0.85f);
                if (c >= 0.12 || drain > 0) Draw.Dot(g, p.At(Lens), p.Ux * 5, p.Uy * 5, Glass(Math.Min(1, heat * 1.15)));
            }
            else for (var y = 45; y < 57; y++)
            {
                for (var x = 45; x < 57; x++)
                {
                    if (Worlds.Hypot(x + 0.5 - Lens.X, y + 0.5 - Lens.Y) > 6) continue;
                    var col = c < 0.12 && drain <= 0 ? C8(12, 10, 18, 0.8 * (1 - c / 0.12)) : Alpha(RampAt(drain > 0 ? 0.5 * drain : lensH, x, y), Math.Min(1, 0.4 + c) * g1);
                    Pixels(g, p, x, y, 1, 1, col);
                }
            }
            var sp = ready ? 26 : 10;
            for (var q = 0; q < 4; q++)
            {
                var lit = ready || drain > 0 || c >= (q + 1) / 4.0 - 1e-6;
                var filling = !lit && c > 0 && Math.Floor(c * 4) == q;
                if (!lit && !filling) continue;
                var fill = filling ? c * 4 - q : 1;
                var blink = ready ? 1 - ChargePulse * 0.8 * (now * 1.2 % 1 < 0.5 ? 0 : 1) : 1;
                var port = Ports[q];
                var pc = Alpha(lit ? C8(255, 190, 90) : C8(170, 110, 60), blink * g1);
                if (smooth) Draw.Dot(g, p.At(port), p.Ux * 2.8f, p.Uy * 2.8f, pc, 0.7f);
                else for (var y = (int)Math.Floor(port.Y - 2.3); y <= Math.Ceiling(port.Y + 2.3); y++)
                {
                    for (var x = (int)Math.Floor(port.X - 2.3); x <= Math.Ceiling(port.X + 2.3); x++)
                    {
                        if ((x + 0.5 - port.X) * (x + 0.5 - port.X) + (y + 0.5 - port.Y) * (y + 0.5 - port.Y) <= 2.3 * 2.3) Pixels(g, p, x, y, 1, 1, pc);
                    }
                }
                var conduit = Conduits[q];
                if (smooth)
                {
                    // Its light runs in waves along it, from the porthole to the ring.
                    var way = (Lens - port).Normalized();
                    var (near, far) = (port + way * 3.6f, Lens - way * 12.4f);
                    Color At(double u)
                    {
                        var wave = 0.5 + 0.5 * Math.Cos((u * conduit.Length - now * sp) / 6 * Math.Tau);
                        return Alpha(C8(200, 110, 44).Lerp(C8(255, 236, 190), (float)wave), (0.55 + 0.4 * wave) * (drain > 0 ? drain : 1) * g1);
                    }
                    const int parts = 14;
                    for (var i = 0; i < parts * fill; i++)
                    {
                        var (u0, u1) = ((double)i / parts, Math.Min(fill, (i + 1.0) / parts));
                        var (a, b) = (p.At(near.Lerp(far, (float)u0)), p.At(near.Lerp(far, (float)u1)));
                        Draw.Band(g, a.X, a.Y, b.X, b.Y, At(u0), p.Pixel * 1.3, At(u1));
                    }
                    continue;
                }
                for (var i = 0; i < conduit.Length; i++)
                {
                    var (cx, cy, u) = conduit[i];
                    if (u > fill) continue;
                    var dash = ((u * conduit.Length - now * sp) % 4 + 4) % 4 < 1.6;
                    Pixels(g, p, cx, cy, 1, 1, Alpha(dash ? C8(255, 236, 190) : C8(200, 110, 44), (dash ? 1 : 0.8) * (drain > 0 ? drain : 1) * g1));
                }
            }
        }
    }

    /// <summary>From each porthole to the lens's ring, the pixels of its conduit; u from 0 at the porthole to 1 at the ring.</summary>
    static readonly (int X, int Y, double U)[][] Conduits = [.. Ports.Select(port =>
    {
        var (dx, dy) = (Lens.X - port.X, Lens.Y - port.Y);
        var len = Math.Sqrt(dx * dx + dy * dy);
        var (a0, a1) = (3.6, len - 12.4);
        var cells = new List<(int, int, double)>();
        var seen = new HashSet<(int, int)>();
        for (var t = a0; t <= a1; t += 0.25)
        {
            var (x, y) = ((int)Math.Floor(port.X + dx / len * t), (int)Math.Floor(port.Y + dy / len * t));
            if (seen.Add((x, y))) cells.Add((x, y, (t - a0) / (a1 - a0)));
        }
        return cells.ToArray();
    })];
}
