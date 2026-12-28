import math

import numba as nb
import numpy as np

F = nb.float32


@nb.njit(inline="always", fastmath=True)
def grad(ix, iy, iz, s, dx, dy, dz):
    n = (ix * 374761393 + iy * 668265263 + iz * 1440662683 + s * 1103515245) & 0xFFFFFFFF
    n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
    n = (n ^ (n >> 16)) & 15
    u = dx if n < 8 else dy
    v = dy if n < 4 else (dx if n == 12 or n == 14 else dz)
    return (u if n & 1 == 0 else -u) + (v if n & 2 == 0 else -v)


@nb.njit(inline="always", fastmath=True)
def noise(x, y, z, s, px=0):
    fx, fy, fz = math.floor(x), math.floor(y), math.floor(z)
    ix, iy, iz = int(fx), int(fy), int(fz)
    x -= fx
    y -= fy
    z -= fz
    jx = ix + 1
    if px:
        ix %= px
        jx %= px
    u = x * x * x * (x * (x * 6 - 15) + 10)
    v = y * y * y * (y * (y * 6 - 15) + 10)
    w = z * z * z * (z * (z * 6 - 15) + 10)
    a = grad(ix, iy, iz, s, x, y, z) * (1 - u) + grad(jx, iy, iz, s, x - 1, y, z) * u
    b = grad(ix, iy + 1, iz, s, x, y - 1, z) * (1 - u) + grad(jx, iy + 1, iz, s, x - 1, y - 1, z) * u
    c = grad(ix, iy, iz + 1, s, x, y, z - 1) * (1 - u) + grad(jx, iy, iz + 1, s, x - 1, y, z - 1) * u
    d = grad(ix, iy + 1, iz + 1, s, x, y - 1, z - 1) * (1 - u) + grad(jx, iy + 1, iz + 1, s, x - 1, y - 1, z - 1) * u
    return (a * (1 - v) + b * v) * (1 - w) + (c * (1 - v) + d * v) * w


@nb.njit(fastmath=True)
def fbm(x, y, z, octaves, s, gain=0.5, px=0):
    total, amp = 0.0, 0.5
    for i in range(octaves):
        total += amp * noise(x, y, z, s + i * 31, px)
        x, y, z = x * 2, y * 2, z * 2
        px *= 2
        amp *= gain
    return total


@nb.njit(fastmath=True)
def ridged(x, y, z, octaves, s, gain=0.5, px=0):
    total, amp, carry = 0.0, 0.5, 1.0
    for i in range(octaves):
        n = 1 - abs(noise(x, y, z, s + i * 31, px))
        n *= n * carry
        total += amp * n
        carry = min(1.0, max(0.0, n * 1.6))
        x, y, z = x * 2, y * 2, z * 2
        px *= 2
        amp *= gain
    return total


@nb.njit(inline="always", fastmath=True)
def step(a, b, x):
    t = min(1.0, max(0.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)
