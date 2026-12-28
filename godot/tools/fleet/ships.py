import math
import random
import sys

import bpy
import bmesh
import numpy as np
from mathutils import Vector
from PIL import Image
from scipy.ndimage import gaussian_filter


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def metal(name, color, rough, metallic=0.85, scale=6.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    t = m.node_tree
    b = t.nodes["Principled BSDF"]
    b.inputs["Metallic"].default_value = metallic
    where = t.nodes.new("ShaderNodeTexCoord")
    wear = t.nodes.new("ShaderNodeTexNoise")
    wear.inputs["Scale"].default_value = scale
    wear.inputs["Detail"].default_value = 9
    wear.inputs["Roughness"].default_value = 0.68
    streak = t.nodes.new("ShaderNodeMapping")
    streak.inputs["Scale"].default_value = (1.0, 0.22, 1.0)
    t.links.new(where.outputs["Object"], streak.inputs[0])
    t.links.new(streak.outputs[0], wear.inputs["Vector"])
    tone = t.nodes.new("ShaderNodeMapRange")
    tone.inputs["From Min"].default_value = 0.3
    tone.inputs["From Max"].default_value = 0.7
    tone.inputs["To Min"].default_value = 0.5
    tone.inputs["To Max"].default_value = 1.15
    t.links.new(wear.outputs[0], tone.inputs[0])
    mix = t.nodes.new("ShaderNodeVectorMath")
    mix.operation = "SCALE"
    mix.inputs[0].default_value = color
    t.links.new(tone.outputs[0], mix.inputs["Scale"])
    t.links.new(mix.outputs[0], b.inputs["Base Color"])
    gloss = t.nodes.new("ShaderNodeMapRange")
    gloss.inputs["From Min"].default_value = 0.3
    gloss.inputs["From Max"].default_value = 0.7
    gloss.inputs["To Min"].default_value = rough + 0.16
    gloss.inputs["To Max"].default_value = rough - 0.08
    t.links.new(wear.outputs[0], gloss.inputs[0])
    t.links.new(gloss.outputs[0], b.inputs["Roughness"])
    return m


def light(name, color, power):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (0, 0, 0, 1)
    b.inputs["Emission Color"].default_value = (*color, 1)
    b.inputs["Emission Strength"].default_value = power
    return m


STRETCH = 1.4
HULL, DARK, PALE, TRIM, FIRE, CORE, LAMP, BEACON = range(8)


class Ship:
    def __init__(self, seed):
        self.r = random.Random(seed)
        self.bm = bmesh.new()

    def face(self, pts, mat):
        f = self.bm.faces.new([self.bm.verts.new(p) for p in pts])
        f.material_index = mat
        return f

    def tone(self):
        return self.r.choices([HULL, DARK, PALE], [0.6, 0.26, 0.14])[0]

    def slab(self, quad, lift, inset, mat, base=0.0):
        a, b, c, d = [Vector(p) for p in quad]
        n = (c - a).cross(d - b)
        if n.length < 1e-9:
            return
        n.normalize()
        mid = (a + b + c + d) / 4
        size = min((b - a).length, (d - a).length)
        k = 1 - min(0.8, 2 * inset / max(size, 1e-6))
        k2 = max(0.1, k - min(0.3, 1.1 * abs(lift) / max(size, 1e-6)))
        low = [mid + (p - mid) * k + n * base for p in (a, b, c, d)]
        top = [mid + (p - mid) * k2 + n * (base + lift) for p in (a, b, c, d)]
        self.face(top, mat)
        for i in range(4):
            j = (i + 1) % 4
            self.face([low[i], low[j], top[j], top[i]], mat)

    def plate(self, quad, depth, scale, lift):
        a, b, c, d = [Vector(p) for p in quad]
        u, v = max((b - a).length, (c - d).length), max((d - a).length, (c - b).length)
        if depth > 0 and max(u, v) > scale and self.r.random() < 0.94:
            t = self.r.uniform(0.32, 0.68)
            if u > v:
                e, f = a.lerp(b, t), d.lerp(c, t)
                self.plate((a, e, f, d), depth - 1, scale, lift)
                self.plate((e, b, c, f), depth - 1, scale, lift)
            else:
                e, f = a.lerp(d, t), b.lerp(c, t)
                self.plate((a, b, f, e), depth - 1, scale, lift)
                self.plate((e, f, c, d), depth - 1, scale, lift)
            return
        size = min(u, v)
        rise = lift * self.r.choice([0.3, 0.5, 0.7, 1.0, 1.5])
        self.slab(quad, rise, 0.006, self.tone())
        if size > scale * 0.3 and self.r.random() < 0.3:
            n = (c - a).cross(d - b).normalized() * rise
            for i in range(self.r.randint(1, 4)):
                s, t = self.r.uniform(0.12, 0.7), self.r.uniform(0.12, 0.7)
                w, h = self.r.uniform(0.06, 0.24), self.r.uniform(0.06, 0.24)
                at = lambda x, y: a.lerp(b, x).lerp(d.lerp(c, x), y) + n
                self.slab((at(s, t), at(s + w, t), at(s + w, t + h), at(s, t + h)), lift * self.r.uniform(0.6, 2.2), 0, self.r.choice([DARK, HULL, PALE]))

    def loft(self, sections, scale=0.3, lift=0.02, depth=9, caps=True):
        for (ya, ring_a), (yb, ring_b) in zip(sections, sections[1:]):
            count = len(ring_a)
            for i in range(count):
                j = (i + 1) % count
                quad = [(ring_a[i][0], ya, ring_a[i][1]), (ring_a[j][0], ya, ring_a[j][1]), (ring_b[j][0], yb, ring_b[j][1]), (ring_b[i][0], yb, ring_b[i][1])][::-1]
                self.face(quad, DARK)
                self.plate(quad, depth, scale, lift)
        if caps:
            for (y, ring), turn in ((sections[0], 1), (sections[-1], -1)):
                self.face([(x, y, z) for x, z in ring][::-turn], DARK)

    def box(self, at, size, mat=HULL, taper=1.0, plated=0.0, lift=0.015):
        x, y, z = at
        w, l, h = size[0] / 2, size[1] / 2, size[2]
        lo = [(x - w, y - l, z), (x + w, y - l, z), (x + w, y + l, z), (x - w, y + l, z)]
        hi = [(x + (p[0] - x) * taper, y + (p[1] - y) * taper, z + h) for p in lo]
        for i in range(4):
            j = (i + 1) % 4
            q = (lo[i], lo[j], hi[j], hi[i])
            self.face(q, mat)
            if plated:
                self.plate(q, 6, plated, lift)
        self.face(hi, mat)
        self.face(lo[::-1], mat)
        if plated:
            self.plate(hi, 6, plated, lift)

    def tube(self, at, r0, r1, length, mat, sides=28, closed=False):
        x, y, z = at
        ring = lambda r, yy: [(x + r * math.cos(2 * math.pi * i / sides), yy, z + r * math.sin(2 * math.pi * i / sides)) for i in range(sides)]
        a, b = ring(r0, y), ring(r1, y + length)
        for i in range(sides):
            j = (i + 1) % sides
            self.face([a[i], a[j], b[j], b[i]], mat)
        if closed:
            self.face(a, mat)

    def engine(self, x, y, z, r):
        y -= r * 0.5
        self.tube((x, y - r * 0.55, z), r * 1.02, r * 1.18, r * 0.5, DARK)
        self.tube((x, y - r * 0.05, z), r * 1.2, r * 1.2, r * 0.9, HULL)
        self.tube((x, y - r * 0.55, z), r * 0.92, r * 0.62, r * 1.1, TRIM)
        self.tube((x, y - r * 0.55, z), r * 1.02, r * 0.92, 0.0001, PALE)
        self.tube((x, y + r * 0.35, z), r * 0.66, r * 0.66, 0.001, FIRE, closed=True)
        self.tube((x, y + r * 0.3, z), r * 0.36, r * 0.36, 0.001, CORE, closed=True)
        for i in range(10):
            a = 2 * math.pi * i / 10
            c, s = math.cos(a), math.sin(a)
            p = [Vector((x + c * k * r - s * o * r, y - 0.42 * r + (0.5 * r if deep else 0), z + s * k * r + c * o * r)) for k, o, deep in ((1.04, -0.06, 0), (1.04, 0.06, 0), (1.22, 0.06, 1), (1.22, -0.06, 1))]
            self.slab(p, 0.09 * r, 0, HULL)

    def windows(self, a, b, up, rows, count, size, chance=0.6):
        a, b, up = Vector(a), Vector(b), Vector(up)
        along = (b - a).normalized()
        for row in range(rows):
            for i in range(count):
                if self.r.random() > chance:
                    continue
                p = a.lerp(b, (i + 0.5) / count) + up * row
                h = up.normalized() * size
                w = along * size * self.r.choice([1, 1, 2.4])
                self.face([p, p + w, p + w + h, p + h], LAMP)

    def turret(self, x, y, z, s):
        self.tube_up(x, y, z, 0.17 * s, 0.05 * s, DARK)
        self.box((x, y, z + 0.05 * s), (0.27 * s, 0.32 * s, 0.11 * s), PALE, 0.8)
        for o in (-0.06, 0.06):
            self.tube((x + o * s, y + 0.1 * s, z + 0.11 * s), 0.017 * s, 0.014 * s, 0.42 * s, DARK, 8)

    def tube_up(self, x, y, z, r, h, mat, sides=18):
        a = [(x + r * math.cos(2 * math.pi * i / sides), y + r * math.sin(2 * math.pi * i / sides), z) for i in range(sides)]
        b = [(p[0], p[1], z + h) for p in a]
        for i in range(sides):
            j = (i + 1) % sides
            self.face([a[i], a[j], b[j], b[i]], mat)
        self.face(b, mat)

    def blade(self, root, tip, chord0, chord1, thick, sweep):
        root, tip = Vector(root), Vector(tip)
        span = tip - root
        n = span.cross(Vector((0, 1, 0))).normalized()
        steps = 5
        for i in range(steps):
            s, t = i / steps, (i + 1) / steps
            def rib(k):
                mid = root.lerp(tip, k) + Vector((0, sweep * k * k, 0))
                c = chord0 + (chord1 - chord0) * k
                h = thick * (1 - 0.75 * k)
                return [mid + Vector((0, -c * 0.5, 0)) - n * h * 0.4, mid + Vector((0, -c * 0.5, 0)) + n * h * 0.4, mid + Vector((0, c * 0.1, 0)) + n * h, mid + Vector((0, c * 0.6, 0)), mid + Vector((0, c * 0.1, 0)) - n * h]
            a, b = rib(s), rib(t)
            for q in range(5):
                j = (q + 1) % 5
                quad = [a[q], a[j], b[j], b[q]]
                if (quad[2] - quad[0]).cross(quad[3] - quad[1]).dot((quad[0] + quad[2]) / 2 - root.lerp(tip, (s + t) / 2)) < 0:
                    quad = quad[::-1]
                self.face(quad, DARK)
                self.plate(quad, 4, chord0 * 0.3, thick * 0.14)
        end = tip + Vector((0, sweep, 0))
        self.box((end.x, end.y - chord1 * 0.2, end.z - 0.02), (0.04, 0.05, 0.04), BEACON)

    def build(self, name):
        mesh = bpy.data.meshes.new(name)
        bmesh.ops.scale(self.bm, vec=(1, STRETCH, 1), verts=self.bm.verts)
        self.bm.to_mesh(mesh)
        for m in (metal("hull", (0.24, 0.27, 0.32), 0.4), metal("dark", (0.07, 0.08, 0.105), 0.5), metal("pale", (0.42, 0.45, 0.5), 0.34), metal("trim", (0.36, 0.22, 0.12), 0.3),
                  light("fire", (0.05, 0.3, 1.0), 2.6), light("core", (0.45, 0.78, 1.0), 9), light("lamp", (1.0, 0.72, 0.38), 5), light("beacon", (1.0, 0.07, 0.03), 7)):
            mesh.materials.append(m)
        o = bpy.data.objects.new(name, mesh)
        bpy.context.scene.collection.objects.link(o)
        return o


def ring(w, top, low, chine=0.0, crown=0.45, keel=0.4):
    return [(w * keel, -low), (w, chine - low * 0.18), (w, chine + top * 0.22), (w * crown, top), (-w * crown, top), (-w, chine + top * 0.22), (-w, chine - low * 0.18), (-w * keel, -low)]


def flagship():
    s = Ship(7)
    s.loft([(-3.3, ring(0.98, 0.52, 0.5)), (-2.6, ring(1.12, 0.62, 0.58)), (-0.8, ring(1.05, 0.6, 0.55)), (0.9, ring(0.8, 0.46, 0.45)), (3.2, ring(0.46, 0.26, 0.3)), (4.8, ring(0.12, 0.06, 0.1))], 0.34, 0.022)
    for x in (-1, 1):
        shift = lambda rr: [(p[0] + x * 1.42, p[1] - 0.12) for p in rr]
        s.loft([(-3.6, shift(ring(0.36, 0.36, 0.38, 0, 0.55, 0.55))), (-2.7, shift(ring(0.42, 0.42, 0.44, 0, 0.55, 0.55))), (-0.4, shift(ring(0.36, 0.34, 0.36, 0, 0.5, 0.5))), (1.5, shift(ring(0.1, 0.09, 0.1)))], 0.24, 0.02)
        s.box((x * 1.05, -2.2, -0.22), (0.5, 1.5, 0.3), DARK, 0.92, 0.16)
        s.engine(x * 1.42, -3.62, -0.12, 0.27)
        s.blade((x * 1.7, -2.2, 0.02), (x * 3.05, -2.7, 0.62), 1.7, 0.45, 0.09, -0.55)
        s.blade((x * 1.66, -2.4, -0.26), (x * 2.55, -2.9, -0.86), 1.25, 0.35, 0.07, -0.4)
        s.blade((x * 0.62, -2.55, 0.62), (x * 0.98, -3.05, 1.42), 1.1, 0.35, 0.06, -0.3)
        s.windows((x * 1.13, -2.5, 0.0), (x * 1.08, -0.7, 0.0), (0, 0, 0.07), 2, 26, 0.02)
        s.engine(x * 0.62, -3.32, 0.05, 0.29)
        s.engine(x * 0.31, -3.32, -0.3, 0.13)
        s.engine(x * 0.31, -3.32, 0.36, 0.11)
        for y in (-1.9, -1.2, 0.2, 1.1):
            s.turret(x * (0.52 - 0.05 * (y + 2)), y, 0.6 if y < -0.5 else 0.52 - 0.09 * y, 0.95)
    s.engine(0, -3.32, 0.03, 0.27)
    s.box((0, -1.75, 0.58), (0.78, 1.9, 0.22), HULL, 0.86, 0.17)
    s.box((0, -1.85, 0.8), (0.54, 1.25, 0.2), PALE, 0.86, 0.13)
    s.box((0, -1.95, 1.0), (0.32, 0.7, 0.3), HULL, 0.8, 0.1)
    s.box((0, -1.9, 1.28), (0.62, 0.32, 0.12), PALE, 0.85, 0.09)
    s.windows((-0.26, -2.07, 1.31), (0.26, -2.07, 1.31), (0, 0, 0.034), 2, 16, 0.014, 0.8)
    s.windows((-0.13, -2.305, 1.04), (0.13, -2.305, 1.04), (0, 0.012, 0.05), 4, 8, 0.013, 0.55)
    s.windows((-0.22, -2.49, 0.83), (0.22, -2.49, 0.83), (0, 0.01, 0.05), 3, 14, 0.013, 0.5)
    s.windows((-0.33, -2.71, 0.61), (0.33, -2.71, 0.61), (0, 0.01, 0.05), 3, 20, 0.013, 0.5)
    for x, h in ((-0.2, 0.42), (0.02, 0.62), (0.22, 0.34)):
        s.tube_up(x, -1.88, 1.4, 0.012, h, DARK, 6)
    s.box((0.02, -1.88, 2.0), (0.03, 0.03, 0.03), BEACON)
    return s


def cruiser():
    s = Ship(21)
    s.loft([(-2.1, ring(0.5, 0.34, 0.34)), (-1.5, ring(0.62, 0.42, 0.4)), (0.0, ring(0.5, 0.34, 0.32)), (1.7, ring(0.26, 0.17, 0.2)), (2.8, ring(0.07, 0.04, 0.06))], 0.22, 0.018)
    for x in (-1, 1):
        s.blade((x * 0.56, -1.2, 0.04), (x * 1.75, -1.8, -0.34), 1.25, 0.35, 0.07, -0.4)
        s.blade((x * 0.36, -1.35, 0.38), (x * 0.72, -1.85, 0.98), 0.8, 0.25, 0.045, -0.2)
        shift = lambda rr: [(p[0] + x * 0.84, p[1] - 0.08) for p in rr]
        s.loft([(-2.0, shift(ring(0.17, 0.17, 0.17, 0, 0.55, 0.55))), (-1.2, shift(ring(0.2, 0.2, 0.2, 0, 0.55, 0.55))), (0.3, shift(ring(0.06, 0.05, 0.05)))], 0.16, 0.013)
        s.engine(x * 0.84, -2.02, -0.08, 0.13)
        s.engine(x * 0.27, -2.12, 0.02, 0.19)
        s.windows((x * 0.625, -1.4, 0.0), (x * 0.54, -0.2, 0.0), (0, 0, 0.05), 2, 18, 0.016)
        for y in (-0.6, 0.3):
            s.turret(x * 0.2, y, 0.36 - 0.06 * y, 0.62)
    s.engine(0, -2.12, -0.2, 0.1)
    s.box((0, -1.15, 0.4), (0.44, 1.0, 0.14), HULL, 0.86, 0.12)
    s.box((0, -1.25, 0.54), (0.24, 0.5, 0.2), PALE, 0.8, 0.08)
    s.box((0, -1.22, 0.73), (0.38, 0.2, 0.07), PALE, 0.85)
    s.windows((-0.16, -1.325, 0.75), (0.16, -1.325, 0.75), (0, 0, 0.025), 1, 12, 0.012, 0.8)
    s.windows((-0.1, -1.505, 0.57), (0.1, -1.505, 0.57), (0, 0.012, 0.045), 3, 7, 0.011, 0.6)
    s.tube_up(0.05, -1.2, 0.8, 0.009, 0.36, DARK, 6)
    return s


def frigate():
    s = Ship(33)
    s.loft([(-1.2, ring(0.3, 0.2, 0.2)), (-0.8, ring(0.36, 0.25, 0.23)), (0.2, ring(0.26, 0.18, 0.17)), (1.7, ring(0.05, 0.03, 0.04))], 0.17, 0.014)
    for x in (-1, 1):
        s.blade((x * 0.32, -0.7, 0.02), (x * 1.0, -1.15, 0.24), 0.8, 0.2, 0.045, -0.25)
        s.blade((x * 0.28, -0.7, -0.12), (x * 0.68, -1.05, -0.42), 0.6, 0.16, 0.035, -0.2)
        s.engine(x * 0.155, -1.22, 0.0, 0.115)
        s.windows((x * 0.365, -0.75, 0.0), (x * 0.3, 0.0, 0.0), (0, 0, 0.04), 1, 10, 0.013)
    s.box((0, -0.65, 0.23), (0.2, 0.5, 0.13), PALE, 0.8, 0.07)
    s.windows((-0.07, -0.905, 0.27), (0.07, -0.905, 0.27), (0, 0.01, 0.04), 2, 6, 0.01, 0.8)
    s.turret(0, -0.1, 0.2, 0.45)
    return s


def fighter():
    s = Ship(5)
    s.loft([(-0.5, ring(0.13, 0.09, 0.08)), (-0.2, ring(0.16, 0.12, 0.1)), (0.8, ring(0.03, 0.02, 0.02))], 0.1, 0.008)
    for x in (-1, 1):
        s.blade((x * 0.12, -0.25, 0.0), (x * 0.55, -0.5, 0.12), 0.5, 0.14, 0.028, -0.12)
        s.blade((x * 0.12, -0.25, -0.02), (x * 0.4, -0.45, -0.2), 0.36, 0.1, 0.02, -0.1)
        s.engine(x * 0.07, -0.5, 0.0, 0.06)
    return s


SHIPS = {"flagship": (flagship, 6.4, 1400), "cruiser": (cruiser, 3.75, 900), "frigate": (frigate, 2.2, 560), "fighter": (fighter, 1.25, 256)}


def lamp(name, power, color, angle, way):
    l = bpy.data.lights.new(name, "SUN")
    l.energy, l.color, l.angle = power, color, angle
    o = bpy.data.objects.new(name, l)
    o.rotation_euler = Vector(way).to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.collection.objects.link(o)


def shoot(name, out, samples, share):
    make, wide, side = SHIPS[name]
    reset()
    s = bpy.context.scene
    ship = make().build(name)
    s.render.engine = "CYCLES"
    s.cycles.samples = samples
    s.cycles.use_denoising = True
    s.cycles.max_bounces = 5
    s.render.film_transparent = True
    s.render.resolution_x = side
    s.render.resolution_y = int(side * 0.62)
    s.render.resolution_percentage = int(share * 100)
    s.view_settings.view_transform = "AgX"
    s.view_settings.exposure = 0.35
    w = bpy.data.worlds.new("sky")
    s.world = w
    w.use_nodes = True
    t = w.node_tree
    where = t.nodes.new("ShaderNodeTexCoord")
    parts = t.nodes.new("ShaderNodeSeparateXYZ")
    ramp = t.nodes.new("ShaderNodeValToRGB")
    t.links.new(where.outputs["Generated"], parts.inputs[0])
    rise = t.nodes.new("ShaderNodeMapRange")
    rise.inputs["From Min"].default_value = -1
    t.links.new(parts.outputs[2], rise.inputs[0])
    t.links.new(rise.outputs[0], ramp.inputs[0])
    ramp.color_ramp.elements[0].color = (0.05, 0.12, 0.3, 1)
    ramp.color_ramp.elements[1].color = (0.012, 0.016, 0.03, 1)
    e = ramp.color_ramp.elements.new(0.47)
    e.color = (0.16, 0.3, 0.62, 1)
    e = ramp.color_ramp.elements.new(0.54)
    e.color = (0.03, 0.045, 0.09, 1)
    t.links.new(ramp.outputs[0], t.nodes["Background"].inputs[0])
    t.nodes["Background"].inputs[1].default_value = 1.1
    lamp("sun", 4.2, (1.0, 0.8, 0.56), 0.02, (-0.34, -1, -0.42))
    lamp("rim", 1.6, (0.55, 0.72, 1.0), 0.3, (0.9, -0.35, -0.35))
    lamp("fill", 0.55, (0.45, 0.6, 1.0), 0.6, (0.35, 1, -0.5))
    cam = bpy.data.cameras.new("eye")
    cam.lens = 62
    eye = bpy.data.objects.new("eye", cam)
    s.collection.objects.link(eye)
    s.camera = eye
    reach = wide / 36 * cam.lens * 1.4
    at = Vector((0, -0.3 * wide, 0.01 * wide))
    way = Vector((-0.2, -1, 0.3)).normalized()
    eye.location = at + way * reach
    eye.rotation_euler = (-way).to_track_quat("-Z", "Y").to_euler()
    s.render.filepath = f"{out}/{name}.png"
    bpy.ops.render.render(write_still=True)
    Image.open(s.render.filepath).save(f"{out}/{name}.webp", quality=90, method=6, alpha_quality=95)
    for o in [o for o in s.objects if o.type == "LIGHT"]:
        bpy.data.objects.remove(o)
    t.nodes["Background"].inputs[1].default_value = 0
    s.render.filepath = f"{out}/{name}-light.png"
    bpy.ops.render.render(write_still=True)
    glow(f"{out}/{name}-light.png")


def glow(path):
    a = np.asarray(Image.open(path).convert("RGBA"), np.float32) / 255
    c = a[..., :3] * a[..., 3:]
    hot = np.clip(c - 0.25, 0, 1)
    wide = c.shape[1]
    bloom = sum(k * gaussian_filter(hot, (wide * r, wide * r, 0)) for r, k in ((0.004, 0.6), (0.014, 0.8), (0.04, 0.9)))
    y, x = np.mgrid[0:c.shape[0], 0:wide]
    edge = np.minimum.reduce([x, y, wide - 1 - x, c.shape[0] - 1 - y]) / (0.06 * wide)
    c = np.clip(c * 0.45 + bloom * np.array([0.7, 0.95, 1.25]), 0, 1) * np.clip(edge, 0, 1)[..., None]
    Image.fromarray((c * 255 + 0.5).astype(np.uint8)).save(path.replace(".png", ".webp"), quality=90, method=6)


if __name__ == "__main__":
    out, names = sys.argv[1], sys.argv[2].split(",")
    for n in names:
        shoot(n, out, int(sys.argv[3]), float(sys.argv[4]))
