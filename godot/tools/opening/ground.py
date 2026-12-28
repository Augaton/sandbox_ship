import math
import sys

import numba as nb
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter

from noise import fbm, ridged, step

SPAN = 2.0
TALL = 0.5


@nb.njit(parallel=True, fastmath=True)
def relief(w, h):
    land = np.zeros((h, w), np.float32)
    cloud = np.zeros((h, w), np.float32)
    dry = np.zeros((h, w), np.float32)
    for j in nb.prange(h):
        for i in range(w):
            x, y = (i + 0.5) / w * SPAN, (j + 0.5) / h * TALL
            u = fbm(x * 4, y * 4, 0.5, 5, 7, 0.5, 8)
            v = fbm(x * 4, y * 4, 3.5, 5, 19, 0.5, 8)
            a, b = x + 0.10 * u, y + 0.10 * v
            base = fbm(a * 4, b * 4, 1.5, 11, 101, 0.54, 8)
            peaks = ridged((x + 0.012 * u) * 12, (y + 0.012 * v) * 12, 2.5, 8, 151, 0.52, 24)
            land[j, i] = base * 1.5 + 0.05 + 0.10 * (peaks - 0.45)
            dry[j, i] = 0.5 + fbm(a * 7, b * 7, 9.5, 6, 171, 0.5, 14)
            a, b = x + 0.20 * u + 0.05 * fbm(x * 12, y * 12, 5.5, 3, 61, 0.5, 24), y + 0.16 * v
            front = fbm(a * 3, b * 5, 4.5, 5, 201, 0.5, 6)
            m, n = x + 0.022 * u, y + 0.022 * v
            puff = ridged(m * 16, n * 18, 6.5, 8, 251, 0.62, 32)
            cell = 0.6 - ridged(m * 40, n * 44, 7.5, 6, 281, 0.55, 80)
            cover = step(-0.10, 0.42, front)
            cloud[j, i] = max(0.0, cover * 0.95 + (puff - 0.60) * 0.85 * (0.40 + cover) + cell * 0.75 * (0.30 + cover) - 0.26)
    return land, cloud, dry


@nb.njit(parallel=True, fastmath=True)
def shade(height, dx, dy, slope, reach):
    h, w = height.shape
    out = np.zeros((h, w), np.float32)
    for j in nb.prange(h):
        for i in range(w):
            dark = 0.0
            for k in range(1, 25):
                d = reach * (k / 24) ** 1.6
                b = int(j + dy * d)
                if b < 0 or b >= h:
                    break
                dark = max(dark, height[b, int(i + dx * d) % w] - height[j, i] - slope * d)
            out[j, i] = dark
    return out


def lamps(land, w, h, seed):
    r = np.random.default_rng(seed)
    img = np.zeros((h, w), np.float32)
    unit = w / SPAN
    ground = land > 0.012
    near = gaussian_filter(ground.astype(np.float32), unit * 0.012, mode=("nearest", "wrap"))
    coast = ground * np.exp(-((near - 0.6) / 0.28) ** 2)
    region = gaussian_filter(r.standard_normal((h // 16, w // 16)), (h / 16 * 0.10, w / 16 * 0.03), mode="wrap")
    region = np.clip(0.55 + region / region.std() * 0.45, 0.04, 1.6)
    odds = (coast + 0.12 * ground) * np.kron(region, np.ones((16, 16)))[:h, :w] ** 2
    flat = np.cumsum(odds.ravel())
    spots = np.searchsorted(flat, r.uniform(0, flat[-1], 5200))
    cy, cx = np.divmod(spots, w)
    size = np.minimum(0.25 + 0.16 * r.pareto(1.15, len(cx)), 9)

    def drop(x, y, v):
        x, y = np.round(x).astype(int) % w, np.round(y).astype(int)
        ok = (y >= 0) & (y < h)
        x, y, v = x[ok], y[ok], np.broadcast_to(v, ok.shape)[ok]
        ok = ground[y, x]
        np.add.at(img, (y[ok], x[ok]), v[ok])

    scale = unit / 4096
    for x, y, s in zip(cx, cy, size):
        n = int(26 * s ** 1.5) + 3
        spread = 5.0 * s ** 0.62 * scale
        turn, arms = r.uniform(0, math.pi), r.integers(2, 5)
        d = np.abs(r.standard_normal(n)) ** 1.35 * spread
        ray = r.random(n) < 0.42
        a = np.where(ray, turn + r.integers(0, arms, n) * math.pi / arms + math.pi * r.integers(0, 2, n), r.uniform(0, 2 * math.pi, n))
        d = np.where(ray, d * 2.1, d)
        drop(x + np.cos(a) * d, y + np.sin(a) * d, r.uniform(0.25, 1.0, n) * min(1.4, 0.55 + 0.2 * s))
    big = np.argsort(-size)[:1500]
    px, py = cx[big].astype(float), cy[big].astype(float)
    for n in range(len(big)):
        d = np.hypot(px - px[n], py - py[n])
        d[d < 1] = 1e9
        for m in np.argsort(d)[:2]:
            if d[m] > unit * 0.05:
                continue
            count = int(d[m] / scale / 3.2) + 2
            t = np.linspace(0, 1, count) + r.uniform(-0.3, 0.3, count) / count
            bow = np.sin(t * math.pi) * r.uniform(-0.14, 0.14) * d[m]
            ux, uy = (px[m] - px[n]) / d[m], (py[m] - py[n]) / d[m]
            drop(px[n] + (px[m] - px[n]) * t - uy * bow, py[n] + (py[m] - py[n]) * t + ux * bow, r.uniform(0.05, 0.34, count))
    mode = ("nearest", "wrap")
    return gaussian_filter(img, 0.55 * scale, mode=mode) * 1.5 + gaussian_filter(img, 3 * scale, mode=mode) * 0.55 + gaussian_filter(img, 11 * scale, mode=mode) * 0.5


def mix(a, b, t):
    return a + (b - a) * t[..., None]


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def main(out, w):
    h = round(w * TALL / SPAN)
    unit = w / SPAN
    land, cloud, dry = relief(w, h)
    toward = np.array([0.35, -0.94])
    c = lambda *v: np.array(v, np.float32)
    depth = smooth(-0.22, 0.0, land)
    sea = mix(c(0.010, 0.030, 0.075), c(0.022, 0.095, 0.150), depth ** 3)
    soil = mix(c(0.060, 0.085, 0.040), c(0.230, 0.165, 0.095), smooth(0.35, 0.7, dry))
    soil = mix(soil, c(0.17, 0.15, 0.13), smooth(0.20, 0.42, land))
    soil = mix(soil, c(0.80, 0.84, 0.90), smooth(0.40, 0.52, land))
    hill = np.maximum(land, 0) * unit * 0.055
    gy, gx = np.gradient(hill)
    soil *= np.clip(1 + (gx * -toward[0] + gy * -toward[1]) * 0.6, 0.3, 2.2)[..., None]
    face = mix(sea, soil, smooth(-0.003, 0.004, land))
    mass = np.where(cloud > 0.9, 0.9 + (cloud - 0.9) * 0.6, cloud)
    veil = smooth(0.0, 0.75, cloud)
    body = gaussian_filter(mass, unit / 4096 * 1.0, mode=("nearest", "wrap")) * unit * 0.0075
    cast = np.minimum(shade(body, toward[0], toward[1], 0.14, unit * 0.022) / (unit * 0.0028), 1)
    gy, gx = np.gradient(body)
    lit = np.clip(0.74 + (gx * -toward[0] + gy * -toward[1]) * 1.5, 0.16, 1.35) * (1 - 0.55 * cast)
    face *= (1 - 0.62 * cast)[..., None]
    face = mix(face, c(0.74, 0.79, 0.86) * lit[..., None], veil * 0.97)
    glow = lamps(land, w, h, 3) * (1 - 0.93 * smooth(0.05, 0.5, cloud))
    glow = 1 - np.exp(-glow * 1.1)
    rgba = np.dstack([np.clip(face, 0, 1) ** (1 / 2.2), np.clip(glow, 0, 1) ** 0.5])
    Image.fromarray((rgba * 255 + 0.5).astype(np.uint8)).save(out, quality=86, alpha_quality=90, exact=True, method=6)


if __name__ == "__main__":
    main(sys.argv[1], int(sys.argv[2]))
