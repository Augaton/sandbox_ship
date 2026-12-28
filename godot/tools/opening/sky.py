import math
import sys

import numba as nb
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, median_filter, zoom

from noise import fbm, ridged

ASPECT = 16 / 9
DEEP = 0.7
LIGHTS = np.array([[1.34, 0.72, -0.10, 1.0, 0.46, 0.20, 0.034], [0.52, 0.16, 0.62, 0.24, 0.52, 1.0, 0.046], [1.06, 0.30, 0.66, 0.34, 0.50, 1.0, 0.018], [1.62, 0.22, 0.60, 1.0, 0.30, 0.30, 0.026], [0.12, 0.62, 0.58, 0.16, 0.50, 0.90, 0.022]], np.float32)


@nb.njit(fastmath=True)
def density(x, y, z, octaves):
    wx = fbm(x * 1.5 + 3.1, y * 1.5, z * 1.5, 4, 11, 0.55)
    wy = fbm(x * 1.5, y * 1.5 + 7.7, z * 1.5, 4, 47, 0.55)
    a, b, c = x + 0.62 * wx, y + 0.62 * wy, z + 0.3 * wx
    qx = fbm(a * 5, b * 5, c * 5, 3, 211)
    qy = fbm(a * 5 + 9.2, b * 5, c * 5, 3, 257)
    a, b = a + 0.10 * qx, b + 0.10 * qy
    band = (y - (0.74 - 0.34 * x)) * 0.94
    mask = math.exp(-band * band / 0.10) + 1.0 * math.exp(-((x - 1.28) ** 2 + (y - 0.76) ** 2) / 0.08)
    body = 0.5 + fbm(a * 2.4, b * 2.4, c * 2.4, octaves, 101, 0.60) * 1.25
    vein = ridged(a * 3.1, b * 3.1, c * 3.1, octaves, 301, 0.60)
    return max(0.0, body * 0.60 + vein * 0.58 + 0.30 * mask - 0.96) * 6.0


@nb.njit(parallel=True, fastmath=True)
def shadow(w, h, d, lights):
    vol = np.zeros((d, h, w), np.float32)
    for k in nb.prange(d):
        for j in range(h):
            for i in range(w):
                vol[k, j, i] = density((i + 0.5) / w * ASPECT, (j + 0.5) / h, (k + 0.5) / d * DEEP, 4)
    out = np.zeros((len(lights), d, h, w), np.float32)
    for k in nb.prange(d):
        for j in range(h):
            for i in range(w):
                p = ((i + 0.5) / w * ASPECT, (j + 0.5) / h, (k + 0.5) / d * DEEP)
                for n in range(len(lights)):
                    dx, dy, dz = lights[n, 0] - p[0], lights[n, 1] - p[1], lights[n, 2] - p[2]
                    r = math.sqrt(dx * dx + dy * dy + dz * dz)
                    count = max(4, int(r * 60))
                    tau = 0.0
                    for q in range(count):
                        t = (q + 0.7) / count
                        a, b, c = int((p[0] + dx * t) / ASPECT * w), int((p[1] + dy * t) * h), int((p[2] + dz * t) / DEEP * d)
                        if 0 <= a < w and 0 <= b < h and 0 <= c < d:
                            tau += vol[c, b, a]
                    out[n, k, j, i] = math.exp(-tau * r / count * 7.5)
    return out


@nb.njit(fastmath=True)
def look(v, x, y, z):
    d, h, w = v.shape
    x, y, z = min(w - 1.001, max(0.0, x * w - 0.5)), min(h - 1.001, max(0.0, y * h - 0.5)), min(d - 1.001, max(0.0, z * d - 0.5))
    i, j, k = int(x), int(y), int(z)
    x, y, z = x - i, y - j, z - k
    a = (v[k, j, i] * (1 - x) + v[k, j, i + 1] * x) * (1 - y) + (v[k, j + 1, i] * (1 - x) + v[k, j + 1, i + 1] * x) * y
    b = (v[k + 1, j, i] * (1 - x) + v[k + 1, j, i + 1] * x) * (1 - y) + (v[k + 1, j + 1, i] * (1 - x) + v[k + 1, j + 1, i + 1] * x) * y
    return a * (1 - z) + b * z


@nb.njit(parallel=True, fastmath=True)
def march(w, h, steps, lights, shade):
    out = np.zeros((h, w, 3), np.float32)
    seen = np.zeros((h, w), np.float32)
    for j in nb.prange(h):
        for i in range(w):
            x, y = (i + 0.5) / w * ASPECT, (j + 0.5) / h
            jitter = (math.sin(i * 12.9898 + j * 78.233) * 43758.5453) % 1.0
            clear, r, g, b = 1.0, 0.0, 0.0, 0.0
            for k in range(steps):
                z = (k + jitter) / steps * DEEP
                rho = density(x, y, z, 8)
                if rho <= 0:
                    continue
                a = 1 - math.exp(-rho * DEEP / steps * 10.0)
                er, eg, eb = 0.006, 0.011, 0.024
                for n in range(len(lights)):
                    dx, dy, dz = lights[n, 0] - x, lights[n, 1] - y, lights[n, 2] - z
                    fall = lights[n, 6] / (dx * dx + dy * dy + dz * dz + 0.02) * look(shade[n], x / ASPECT, y, z / DEEP)
                    hot = min(1.0, fall * 0.5)
                    er += fall * (lights[n, 3] + (1 - lights[n, 3]) * hot * 0.5)
                    eg += fall * (lights[n, 4] + (1 - lights[n, 4]) * hot * 0.5)
                    eb += fall * (lights[n, 5] + (1 - lights[n, 5]) * hot * 0.5)
                r += clear * a * er
                g += clear * a * eg
                b += clear * a * eb
                clear *= 1 - a
                if clear < 0.01:
                    break
            out[j, i, 0], out[j, i, 1], out[j, i, 2] = r, g, b
            seen[j, i] = clear
    return out, seen


def stars(w, h, seed):
    r = np.random.default_rng(seed)
    img = np.zeros((h, w, 3), np.float32)
    scale = h / 2304
    count = 30000
    x, y = r.uniform(0, w, count), r.uniform(0, h, count)
    flux = 0.036 * r.pareto(1.25, count) + 0.01
    flux = np.minimum(flux, 9)
    heat = r.beta(2, 2, count)
    cold, white, blue = np.array([1.0, 0.72, 0.46]), np.array([1.0, 0.96, 0.9]), np.array([0.62, 0.77, 1.0])
    for n in range(count):
        c = cold + (white - cold) * min(1, heat[n] * 2) + (blue - white) * max(0, heat[n] * 2 - 1)
        f = flux[n]
        s = (0.95 + 0.34 * min(3, f) ** 0.6) * max(1, scale)
        k = int(4 * s + 2) if f < 1.2 else int(60 * scale)
        a, b = int(x[n]), int(y[n])
        x0, x1, y0, y1 = max(0, a - k), min(w, a + k + 1), max(0, b - k), min(h, b + k + 1)
        yy, xx = np.mgrid[y0:y1, x0:x1]
        dx, dy = xx + 0.5 - x[n], yy + 0.5 - y[n]
        d2 = dx * dx + dy * dy
        v = np.exp(-d2 / (2 * s * s)) * min(1.6, f * 1.5)
        if f >= 1.2:
            d = np.sqrt(d2) / scale
            v += min(f, 5) * (0.012 * np.exp(-d / 9) + 0.10 / (1 + d * d * 0.5) * np.exp(-d / 16))
            v += min(f, 5) * 0.045 * (np.exp(-np.abs(dx) / scale * 1.3 - np.abs(dy) / scale / 9) + np.exp(-np.abs(dy) / scale * 1.3 - np.abs(dx) / scale / 9))
        img[y0:y1, x0:x1] += v[..., None] * c
    return img


def main(out, w, thin, steps):
    h = round(w / ASPECT)
    shade = shadow(256, 144, 60, LIGHTS)
    gas, clear = march(w // thin, h // thin, steps, LIGHTS, shade)
    gas, clear = median_filter(gas, (3, 3, 1)), median_filter(clear, 3)
    fine = np.log(gas + 0.02)
    for size, force in ((1.2, 0.9), (4, 0.55), (14, 0.45), (45, 0.3)):
        fine += force * (np.log(gas + 0.02) - gaussian_filter(np.log(gas + 0.02), (size, size, 0)))
    gas = np.maximum(np.exp(fine) - 0.02, 0)
    if thin > 1:
        gas, clear = np.maximum(zoom(gas, (thin, thin, 1), order=2), 0), np.clip(zoom(clear, thin, order=2), 0, 1)
    field = stars(w, h, 4) * (0.08 + 0.92 * clear[..., None] ** 1.2)
    glow = gaussian_filter(np.clip(gas - 0.5, 0, 2), (h * 0.02, h * 0.02, 0))
    c = np.array([0.0035, 0.005, 0.011]) + gas * 0.8 + glow * 0.35 + field
    c = c * (2.51 * c + 0.03) / (c * (2.43 * c + 0.59) + 0.14)
    c = np.clip(c, 0, 1) ** (1 / 2.2)
    c += np.random.default_rng(1).uniform(-0.5, 0.5, c.shape) / 255
    Image.fromarray((np.clip(c, 0, 1) * 255 + 0.5).astype(np.uint8)).save(out, quality=92, method=6)


if __name__ == "__main__":
    main(sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), int(sys.argv[4]))
