using Godot;
using SandboxShip.Core;
using SandboxShip.Sim.Data;

namespace SandboxShip.Render;

public static partial class Envoy
{
    const string Code = """
        shader_type canvas_item;
        render_mode unshaded;
        uniform int race = 0;
        uniform vec3 tint = vec3(0.9, 0.3, 0.2);
        uniform float war = 0.0;
        uniform float talk = 0.0;
        uniform float clock = 0.0;
        uniform float seat = 0.5;
        uniform float zoom = 1.0;
        uniform vec2 size = vec2(960.0, 280.0);

        float hash(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
        float noise(vec2 p) {
            vec2 i = floor(p), f = fract(p);
            f = f * f * (3.0 - 2.0 * f);
            return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
        }
        float grain(vec2 p) { return noise(p) * 0.55 + noise(p * 2.3) * 0.3 + noise(p * 5.1) * 0.15; }
        float join(float a, float b, float k) { float h = max(k - abs(a - b), 0.0) / k; return min(a, b) - h * h * k * 0.25; }
        float cut(float a, float b, float k) { return -join(-a, b, k); }
        float ball(vec3 p, vec3 r) { float k = length(p / r); return k * (k - 1.0) / max(length(p / (r * r)), 0.001); }
        float slab(vec3 p, vec3 b, float r) { vec3 q = abs(p) - b + r; return length(max(q, 0.0)) + min(max(q.x, max(q.y, q.z)), 0.0) - r; }
        float rod(vec3 p, vec3 a, vec3 b, float ra, float rb) {
            vec3 pa = p - a, ba = b - a;
            float h = clamp(dot(pa, ba) / dot(ba, ba), 0.0, 1.0);
            return length(pa - ba * h) - mix(ra, rb, h);
        }
        vec2 pick(vec2 a, vec2 b) { return a.x < b.x ? a : b; }

        vec2 iron(vec3 p, vec3 q, vec3 w) {
            float skull = slab(p - vec3(0.0, 0.12, 0.0), vec3(0.47, 0.56, 0.5), 0.2);
            skull = join(skull, slab(p - vec3(0.0, 0.52, 0.02), vec3(0.38, 0.24, 0.44), 0.14), 0.08);
            skull = cut(skull, slab(p - vec3(0.0, 0.17, 0.56), vec3(0.41, 0.075, 0.2), 0.03), 0.03);
            vec3 j = p - vec3(0.0, -0.36 - 0.05 * talk, 0.16);
            float jaw = slab(j, vec3(0.31 + 0.06 * j.y, 0.22, 0.36), 0.08);
            jaw = cut(jaw, slab(vec3(abs(q.x - 0.1) - 0.05, j.y + 0.01, j.z - 0.36), vec3(0.022, 0.13, 0.08), 0.01), 0.015);
            float brow = slab(p - vec3(0.0, 0.33, 0.44), vec3(0.45, 0.07, 0.12), 0.03);
            float crest = slab(p - vec3(0.0, 0.62, -0.02), vec3(0.075, 0.24, 0.45), 0.04);
            float pipe = rod(q, vec3(0.53, -0.2, -0.05), vec3(0.6, 0.58, -0.24), 0.1, 0.085);
            pipe = cut(pipe, rod(q, vec3(0.6, 0.5, -0.24), vec3(0.62, 0.8, -0.25), 0.05, 0.05), 0.02);
            float ear = max(length(q.yz - vec2(0.1, 0.02)) - 0.2, abs(q.x - 0.48) - 0.07);
            float neck = rod(p, vec3(0.0, -0.4, -0.05), vec3(0.0, -1.1, -0.1), 0.32, 0.36) + 0.02 * sin(p.y * 40.0);
            float chest = slab(w - vec3(0.0, -1.55, -0.1), vec3(0.95, 0.62, 0.46), 0.2);
            vec3 s = vec3(abs(w.x), w.yz) - vec3(1.12, -1.02, -0.12);
            s.xy = mat2(vec2(0.93, -0.36), vec2(0.36, 0.93)) * s.xy;
            float pad = slab(s, vec3(0.5, 0.17, 0.5), 0.1);
            pad = min(pad, slab(s + vec3(0.04, 0.2, 0.0), vec3(0.52, 0.09, 0.46), 0.05));
            float studs = length(vec3(abs(abs(s.x) - 0.2) - 0.17, s.y - 0.17, abs(s.z) - 0.4)) - 0.035;
            float glow = min(slab(p - vec3(0.0, 0.17, 0.4), vec3(0.39, 0.05, 0.03), 0.01), slab(j - vec3(0.0, 0.0, 0.27), vec3(0.2, 0.12, 0.02), 0.01));
            glow = min(glow, slab(vec3(abs(w.x) - 0.3, w.y + 1.32 - 0.03 * sin(w.y), w.z - 0.36), vec3(0.17, 0.03, 0.03), 0.01));
            vec2 d = vec2(min(min(min(skull, jaw), min(ear, neck)), min(chest, studs)), 1.0);
            d = pick(d, vec2(min(crest, pad), 2.0));
            d = pick(d, vec2(min(pipe, brow), 4.0));
            return pick(d, vec2(glow, 3.0));
        }

        vec2 silver(vec3 p, vec3 q, vec3 w) {
            vec3 h = p - vec3(0.0, 0.3, -0.12);
            h.z += 0.22 * h.y;
            float head = ball(h, vec3(0.43, 0.66, 0.5));
            head = join(head, ball(p - vec3(0.0, -0.2, 0.12), vec3(0.27, 0.37, 0.3)), 0.24);
            head = join(head, rod(q, vec3(0.2, -0.02, 0.27), vec3(0.32, 0.08, 0.05), 0.09, 0.06), 0.1);
            vec3 e = q - vec3(0.2, 0.06, 0.35);
            e.xy = mat2(vec2(0.89, 0.45), vec2(-0.45, 0.89)) * e.xy;
            float shut = 1.0 - 0.93 * smoothstep(0.985, 1.0, sin(clock * 1.3) * 0.5 + 0.5);
            float eye = ball(e, vec3(0.165, 0.088 * shut + 0.004, 0.1));
            head = cut(head, ball(e, vec3(0.185, 0.105, 0.13)), 0.05);
            head = join(head, rod(p, vec3(0.0, 0.1, 0.43), vec3(0.0, -0.1, 0.45), 0.022, 0.03), 0.09);
            head = cut(head, slab(p - vec3(0.0, -0.305, 0.44), vec3(0.085, 0.006 + 0.022 * talk, 0.08), 0.004), 0.025);
            vec3 f = q - vec3(0.4, 0.42, -0.2);
            float fin = slab(vec3(f.x - 0.1 * f.y, f.y, f.z + 0.5 * f.y), vec3(0.028, 0.5, 0.13), 0.02);
            fin = max(fin, length(q - vec3(0.36, 0.42, -0.25)) - 0.52);
            float neck = rod(p, vec3(0.0, -0.42, -0.06), vec3(0.0, -1.1, -0.12), 0.14, 0.2);
            vec3 c = w - vec3(0.0, -0.98, -0.1);
            float collar = abs(length(c.xz * vec2(1.0, 1.12)) - (0.42 + 0.34 * (c.y + 0.1))) - 0.03;
            collar = max(collar, abs(c.y - 0.2 * smoothstep(0.0, 0.6, abs(c.x)) + 0.02) - 0.24);
            float chest = ball(w - vec3(0.0, -1.78, -0.14), vec3(1.15, 0.86, 0.5));
            float pad = ball(vec3(abs(w.x), w.yz) - vec3(0.98, -1.17, -0.16), vec3(0.46, 0.2, 0.4));
            pad = cut(pad, ball(vec3(abs(w.x), w.yz) - vec3(0.98, -1.32, -0.16), vec3(0.5, 0.2, 0.44)), 0.03);
            float gem = ball(w - vec3(0.0, -1.24, 0.29), vec3(0.075, 0.12, 0.06));
            vec2 d = vec2(join(head, neck, 0.12), 5.0);
            d = pick(d, vec2(min(min(collar, pad), fin), 4.0));
            d = pick(d, vec2(chest, 2.0));
            d = pick(d, vec2(eye, 6.0));
            return pick(d, vec2(gem, 3.0));
        }

        vec2 shell(vec3 p, vec3 q, vec3 w) {
            float head = ball(p - vec3(0.0, 0.2, -0.06), vec3(0.5, 0.56, 0.56));
            head = join(head, ball(p - vec3(0.0, -0.12, 0.2), vec3(0.34, 0.32, 0.34)), 0.2);
            float ridge = abs(fract(p.y * 3.6 - 0.9 * q.x + 0.2) - 0.5);
            head -= 0.028 * smoothstep(0.1, 0.5, ridge) * smoothstep(0.1, 0.4, p.y + 0.1);
            head = join(head, rod(p, vec3(0.0, 0.18, 0.5), vec3(0.0, 0.78, 0.12), 0.05, 0.09), 0.12);
            float horn = rod(q, vec3(0.34, 0.42, -0.1), vec3(0.68, 0.74, -0.2), 0.15, 0.1);
            horn = join(horn, rod(q, vec3(0.68, 0.74, -0.2), vec3(0.66, 1.12, -0.06), 0.1, 0.018), 0.08);
            float eyes = length(q - vec3(0.17, 0.1, 0.47)) - 0.082;
            eyes = min(eyes, length(q - vec3(0.31, 0.22, 0.36)) - 0.062);
            eyes = min(eyes, length(q - vec3(0.13, 0.28, 0.48)) - 0.042);
            head = cut(head, eyes - 0.028, 0.04);
            float feel = 10.0;
            for (int i = 0; i < 3; i++) {
                float k = float(i);
                vec3 a = vec3(0.05 + 0.1 * k, -0.28, 0.42 - 0.08 * k);
                float sway = sin(clock * 1.4 + k * 1.7 + (p.x > 0.0 ? 0.6 : 0.0)) * (0.035 + 0.05 * talk);
                vec3 b = a + vec3(0.05 + 0.03 * k + sway, -0.26, 0.07);
                vec3 c = b + vec3(-0.03 + 2.0 * sway, -0.26 + 0.05 * k, -0.06);
                feel = min(feel, join(rod(q, a, b, 0.07, 0.055), rod(q, b, c, 0.055, 0.02), 0.04));
            }
            head = join(head, feel, 0.07);
            float neck = rod(p, vec3(0.0, -0.3, -0.1), vec3(0.0, -1.1, -0.15), 0.27, 0.42);
            neck -= 0.02 * sin(p.y * 26.0);
            float chest = ball(w - vec3(0.0, -1.7, -0.15), vec3(1.1, 0.8, 0.56));
            float band = abs(fract(w.y * 3.4 + 0.6 * abs(w.x)) - 0.5);
            chest -= 0.035 * smoothstep(0.08, 0.5, band);
            vec3 s = vec3(abs(w.x), w.yz) - vec3(1.0, -1.08, -0.16);
            float pad = ball(s, vec3(0.5, 0.3, 0.46)) - 0.03 * smoothstep(0.08, 0.5, abs(fract(s.x * 4.0 + s.y * 2.0) - 0.5));
            pad = join(pad, rod(s, vec3(0.1, 0.2, 0.0), vec3(0.34, 0.56, -0.05), 0.11, 0.012), 0.12);
            float spots = length(vec3(abs(w.x) - 0.26, w.y + 1.2, w.z - 0.3)) - 0.05;
            spots = min(spots, length(vec3(abs(w.x) - 0.42, w.y + 1.33, w.z - 0.29)) - 0.038);
            vec2 d = vec2(join(head, neck, 0.1), 7.0);
            d = pick(d, vec2(min(chest, min(pad, horn)), 8.0));
            return pick(d, vec2(min(eyes, spots), 3.0));
        }

        vec2 scene(vec3 w) {
            float breath = sin(clock * 0.9) * 0.012;
            w.y -= breath;
            float yaw = 0.34 + sin(clock * 0.31) * 0.09, nod = sin(clock * 0.47) * 0.03 + 0.03 * talk;
            float up = smoothstep(-1.0, -0.6, w.y);
            float a = -0.16 - yaw * up * 0.7;
            w.xz = mat2(vec2(cos(-0.16), sin(-0.16)), vec2(-sin(-0.16), cos(-0.16))) * w.xz;
            vec3 p = w;
            a += 0.16;
            p.xz = mat2(vec2(cos(a), sin(a)), vec2(-sin(a), cos(a))) * p.xz;
            p.yz = mat2(vec2(cos(nod), sin(nod)), vec2(-sin(nod), cos(nod))) * p.yz;
            vec3 q = vec3(abs(p.x), p.yz);
            return race == 0 ? iron(p, q, w) : race == 1 ? silver(p, q, w) : shell(p, q, w);
        }

        vec3 facing(vec3 p) {
            vec2 e = vec2(0.0025, -0.0025);
            return normalize(e.xyy * scene(p + e.xyy).x + e.yyx * scene(p + e.yyx).x + e.yxy * scene(p + e.yxy).x + e.xxx * scene(p + e.xxx).x);
        }

        vec3 ember() { return race == 0 ? vec3(1.0, 0.43, 0.09) : race == 1 ? vec3(0.3, 0.72, 1.0) : vec3(0.42, 1.0, 0.3); }

        vec3 bridge(vec2 p) {
            vec3 mood = mix(tint, vec3(1.0, 0.16, 0.08), war * 0.6);
            vec3 c = mix(vec3(0.018, 0.024, 0.036), vec3(0.05, 0.065, 0.09), smoothstep(-1.2, 1.2, p.y));
            vec2 v = p * vec2(0.9, 1.0) + vec2(0.0, -0.1);
            float slant = v.x + 0.22 * v.y;
            float cell = fract(slant / 1.5 + 0.5) - 0.5;
            float bar = abs(abs(cell) - 0.5) * 1.5;
            float pane = smoothstep(0.045, 0.065, bar) * smoothstep(-0.68, -0.655, v.y) * smoothstep(0.98, 0.955, v.y);
            vec3 sky = vec3(0.006, 0.009, 0.018) + mood * 0.09 * pow(grain(p * 0.9 + 4.0), 2.0) + vec3(0.03, 0.05, 0.1) * grain(p * 1.4 + 11.0);
            vec2 g = p * 26.0;
            float star = hash(floor(g));
            sky += vec3(0.85, 0.92, 1.0) * step(0.965, star) * smoothstep(0.32, 0.0, length(fract(g) - 0.5)) * (star - 0.94) * 14.0;
            vec2 o = p - vec2(2.6, -1.15);
            float far = length(o), world = smoothstep(1.262, 1.25, far);
            float day = smoothstep(-0.5, 1.0, dot(normalize(vec3(o, sqrt(max(0.0, 1.6 - far * far)))), normalize(vec3(-0.7, 0.65, 0.25))));
            vec3 land = mix(vec3(0.1, 0.17, 0.24), mood * 0.35 + 0.12, grain(o * 3.0)) + 0.18 * smoothstep(0.55, 0.75, grain(o * vec2(2.0, 6.0) + 7.0));
            sky = mix(sky + vec3(0.25, 0.5, 0.9) * 0.35 * smoothstep(1.5, 1.24, far) * day, land * (0.05 + 1.3 * day), world);
            c = mix(c * (0.75 + 0.35 * noise(p * vec2(3.0, 60.0))), sky, pane);
            float lip = smoothstep(0.02, 0.0, abs(bar - 0.05)) * step(-0.68, v.y) * step(v.y, 0.98);
            c += mood * 0.1 * lip + vec3(0.07, 0.09, 0.12) * smoothstep(0.012, 0.0, abs(v.y + 0.7)) ;
            float lamps = smoothstep(0.035, 0.0, abs(v.y + 0.82)) * step(0.35, fract(v.x * 2.2)) ;
            c += ember() * lamps * (0.35 + 0.12 * sin(clock * 2.0 + floor(v.x * 2.2)));
            return c;
        }

        void fragment() {
            float ratio = size.x / size.y;
            vec2 p = vec2((UV.x - seat) * ratio, 0.5 - UV.y) * 2.0;
            vec2 b = vec2((UV.x - 0.3) * ratio, 0.5 - UV.y) * 2.0;
            vec3 c = bridge(b);
            vec3 mood = mix(tint, vec3(1.0, 0.16, 0.08), war * 0.6);
            c += mood * 0.13 * exp(-1.1 * dot(p - vec2(0.2, 0.1), p - vec2(0.2, 0.1)));
            vec3 ro = vec3(0.0, -0.05, 5.2 / zoom), rd = normalize(vec3(p * 0.27 + vec2(0.0, 0.004), -1.0));
            float near = 10.0, t = 5.2 / zoom - 1.7, stop = t + 3.4, m = 0.0, pixel = 0.54 / size.y;
            if (abs(p.x) < 1.75 * zoom) {
                for (int i = 0; i < 56; i++) {
                    vec2 d = scene(ro + rd * t);
                    near = min(near, d.x / t);
                    if (d.x < 0.0018) { m = d.y; break; }
                    t += d.x * 0.82;
                    if (t > stop) break;
                }
            }
            if (m > 0.0) {
                vec3 at = ro + rd * t, n = facing(at);
                float occ = clamp(0.35 + 4.2 * scene(at + n * 0.09).x + 1.3 * scene(at + n * 0.24).x, 0.0, 1.0);
                vec3 sun = normalize(vec3(-0.62, 0.62, 0.6)), back = normalize(vec3(0.9, 0.28, -0.42));
                float wear = grain(at.xy * 7.0 + at.z * 5.0), fine = noise(at.xy * vec2(70.0, 18.0) + at.z * 30.0);
                vec3 skin = vec3(0.2);
                float gloss = 30.0, shine = 0.5, lit = 0.0;
                if (m < 1.5) { skin = mix(vec3(0.17, 0.155, 0.145), vec3(0.24, 0.12, 0.065), smoothstep(0.5, 0.75, wear)) * (0.75 + 0.5 * fine); gloss = 22.0; shine = 0.55; }
                else if (m < 2.5) { skin = mix(tint * 0.42, vec3(0.13), smoothstep(0.56, 0.68, wear) * (race == 0 ? 1.0 : 0.15)) * (0.8 + 0.3 * fine); gloss = 34.0; shine = 0.5; }
                else if (m < 3.5) { lit = 1.0; }
                else if (m < 4.5) { skin = (race == 1 ? vec3(0.5, 0.56, 0.63) : vec3(0.26, 0.25, 0.24)) * (0.85 + 0.25 * fine); gloss = 70.0; shine = 1.1; }
                else if (m < 5.5) {
                    skin = vec3(0.4, 0.47, 0.56) * (0.94 + 0.12 * wear);
                    gloss = 46.0; shine = 0.6;
                }
                else if (m < 6.5) { skin = vec3(0.012, 0.03, 0.055); gloss = 190.0; shine = 2.6; lit = 0.1; }
                else if (m < 7.5) { skin = mix(vec3(0.13, 0.19, 0.1), vec3(0.06, 0.085, 0.06), wear) * (0.85 + 0.3 * fine); gloss = 26.0; shine = 0.7; }
                else { skin = mix(vec3(0.085, 0.1, 0.075), tint * 0.24, 0.45 * smoothstep(0.45, 0.7, wear)) * (0.85 + 0.3 * fine); gloss = 40.0; shine = 0.85; }
                float key = max(dot(n, sun), 0.0), rim = max(dot(n, back), 0.0), edge = pow(1.0 - max(dot(n, -rd), 0.0), 3.0);
                float shade = clamp(0.25 + 5.0 * scene(at + sun * 0.18).x, 0.25, 1.0);
                vec3 light = vec3(1.0, 0.95, 0.87) * 2.5 * key * shade + mood * 2.1 * rim + vec3(0.2, 0.26, 0.36) * (0.55 + 0.45 * n.y);
                vec3 col = skin * light * occ;
                col += shine * vec3(1.0, 0.96, 0.9) * pow(max(dot(reflect(rd, n), sun), 0.0), gloss) * shade * 0.6;
                col += shine * mood * pow(max(dot(reflect(rd, n), back), 0.0), gloss * 0.4) * 0.6;
                col += (mood * 0.4 + 0.06) * edge * occ;
                float pulse = 0.85 + 0.15 * sin(clock * 2.1) + 0.5 * talk;
                col += ember() * lit * (race == 0 ? 2.0 : 1.7) * pulse;
                if (lit > 0.5) col += vec3(0.5) * pow(max(dot(n, -rd), 0.0), 3.0) * pulse;
                if (race == 0) col += ember() * skin * 1.6 * pulse * smoothstep(0.32, 0.0, length((at - vec3(0.0, 0.14, 0.62)) * vec3(0.55, 1.0, 0.8)));
                float haze = smoothstep(-0.6, -1.4, at.y);
                c = mix(col, c * 0.5 + col * 0.35, haze * 0.75);
            } else {
                    c *= mix(0.35, 1.0, smoothstep(0.0, 6.0 * pixel, near));
                c += mood * 0.12 * exp(-near * 34.0);
            }
            c = c / (1.0 + 0.32 * c);
            c *= 1.0 - 0.055 * step(0.5, fract(UV.y * size.y / 3.0));
            c += mood * 0.025 * smoothstep(0.04, 0.0, abs(fract(UV.y - clock * 0.06) - 0.5));
            vec2 k = UV - 0.5;
            c *= 1.0 - 0.9 * dot(k, k);
            c += (hash(UV * size + fract(clock)) - 0.5) * 0.018;
            COLOR = vec4(pow(max(c, 0.0), vec3(0.86)), 1.0);
        }
        """;

    const string Smooth = """
        shader_type canvas_item;
        float luma(vec3 c) { return dot(c, vec3(0.3, 0.59, 0.11)); }
        void fragment() {
            vec2 e = TEXTURE_PIXEL_SIZE;
            vec3 m = texture(TEXTURE, UV).rgb;
            float a = luma(texture(TEXTURE, UV + e * vec2(-0.5, -0.5)).rgb), b = luma(texture(TEXTURE, UV + e * vec2(0.5, -0.5)).rgb);
            float c = luma(texture(TEXTURE, UV + e * vec2(-0.5, 0.5)).rgb), d = luma(texture(TEXTURE, UV + e * vec2(0.5, 0.5)).rgb), o = luma(m);
            float low = min(o, min(min(a, b), min(c, d))), high = max(o, max(max(a, b), max(c, d)));
            vec2 along = vec2(-((a + b) - (c + d)), (a + c) - (b + d));
            float soft = max((a + b + c + d) * 0.03, 0.008);
            along = clamp(along / (min(abs(along.x), abs(along.y)) + soft), -6.0, 6.0) * e;
            vec3 near = 0.5 * (texture(TEXTURE, UV - along * 0.1667).rgb + texture(TEXTURE, UV + along * 0.1667).rgb);
            vec3 far = near * 0.5 + 0.25 * (texture(TEXTURE, UV - along * 0.5).rgb + texture(TEXTURE, UV + along * 0.5).rgb);
            float l = luma(far);
            vec3 out_color = l < low || l > high ? near : far;
            COLOR = vec4(high - low < 0.025 ? m : out_color, 1.0);
        }
        """;

    static readonly StringName Race = "race", Tint = "tint", War = "war", Talk = "talk", Clock = "clock", Seat = "seat", Zoom = "zoom", Extent = "size";
    static Shader? shader;
    static ShaderMaterial? smooth;

    static (SubViewport View, ShaderMaterial Paint) Stage(Faction race, Color tint, Vector2I size, float seat, float zoom)
    {
        shader ??= new Shader { Code = Code };
        var paint = new ShaderMaterial { Shader = shader };
        paint.SetShaderParameter(Race, race == Faction.Errant ? 0 : (int)race);
        paint.SetShaderParameter(Tint, new Vector3(tint.R, tint.G, tint.B));
        paint.SetShaderParameter(Seat, seat);
        paint.SetShaderParameter(Zoom, zoom);
        paint.SetShaderParameter(Extent, (Vector2)size);
        var view = new SubViewport { Size = size, Disable3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Once };
        view.AddChild(new ColorRect { Size = size, Material = paint });
        return (view, paint);
    }

    public static Control Thumb(Faction race, Color tint, int side)
    {
        var (view, _) = Stage(race, tint, new Vector2I(side * 2, side * 2), 0.5f, 1.12f);
        var pic = Picture(view, TextureRect.StretchModeEnum.Scale);
        pic.CustomMinimumSize = new Vector2(side, side);
        return pic;
    }

    static TextureRect Picture(SubViewport view, TextureRect.StretchModeEnum fit)
    {
        smooth ??= new ShaderMaterial { Shader = new Shader { Code = Smooth } };
        var pic = new TextureRect
        {
            Material = smooth, Texture = view.GetTexture(), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = fit,
            TextureFilter = CanvasItem.TextureFilterEnum.Linear, MouseFilter = Control.MouseFilterEnum.Ignore, ClipContents = true,
        };
        pic.AddChild(view);
        return pic;
    }

    public sealed partial class Live : Control
    {
        static double Beat => Settings.Current.Effects == EffectsAmount.Light ? 1 / 12.0 : 1 / 24.0;
        SubViewport view = null!;
        ShaderMaterial paint = null!;
        double clock, due, talk;
        bool war;

        public static Live Of(Faction race, Color tint, Vector2I size, float seat)
        {
            var live = new Live { MouseFilter = MouseFilterEnum.Ignore, ClipContents = true };
            (live.view, live.paint) = Stage(race, tint, size, seat, 1);
            var pic = Picture(live.view, TextureRect.StretchModeEnum.KeepAspectCovered);
            pic.SetAnchorsPreset(LayoutPreset.FullRect);
            live.AddChild(pic);
            return live;
        }

        public void Speak() => talk = 1.6;

        public void Mood(bool atWar)
        {
            if (atWar == war) return;
            war = atWar;
            paint.SetShaderParameter(War, war ? 1f : 0f);
            view.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
        }

        public override void _Process(double dt)
        {
            if (!IsVisibleInTree() || Settings.Current.ReduceMotion) return;
            clock += dt;
            talk = Math.Max(0, talk - dt);
            if ((due -= dt) > 0) return;
            due = Beat;
            paint.SetShaderParameter(Clock, (float)(clock % 3600));
            paint.SetShaderParameter(Talk, talk > 0 ? (float)(Math.Min(1, talk * 2) * (0.5 + 0.5 * Math.Sin(clock * 19) * Math.Sin(clock * 7.3))) : 0f);
            view.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
        }
    }
}
