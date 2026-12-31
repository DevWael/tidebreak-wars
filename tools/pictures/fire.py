#!/usr/bin/env python3
"""Works out fire and smoke once, as gas in a box, and writes game/assets/fire/fire.webp for blaze.gdshaderinc. Needs numpy, scipy, numba and Pillow.
    python3 tools/pictures/fire.py [ONE ...] [--draft]     ball, burst, flame, smoke. Each is worked out beside the others and kept in /tmp/tidebreak-fire; then all are put together.
Four films of 64 pictures of 128 points, two beside two: ball | burst over flame | smoke. Red is how hot it is, green how thick, blue how much light comes
from the right and alpha how much from above. The colours are made by the shader, so all films burn and smoke in the same ones."""
import sys, time
from pathlib import Path
import numpy as np
import numba as nb
from scipy.fft import dctn, idctn
from PIL import Image

KEEP, OUT = Path("/tmp/tidebreak-fire"), Path(__file__).resolve().parents[2] / "game/assets/fire/fire.webp"
CELL, FRAMES = 128, 64
rng = np.random.default_rng(5)

@nb.njit(parallel=True, fastmath=True, cache=True)
def pull(f, u, v, w, dt):
    """What was up the stream a moment ago."""
    X, Y, Z = f.shape
    out = np.empty_like(f)
    for i in nb.prange(X):
        for j in range(Y):
            for k in range(Z):
                x = min(max(i - dt * u[i, j, k], 0.0), X - 1.001); y = min(max(j - dt * v[i, j, k], 0.0), Y - 1.001); z = min(max(k - dt * w[i, j, k], 0.0), Z - 1.001)
                a, b, c = int(x), int(y), int(z); fx, fy, fz = x - a, y - b, z - c
                out[i, j, k] = ((f[a, b, c] * (1 - fx) + f[a + 1, b, c] * fx) * (1 - fy) + (f[a, b + 1, c] * (1 - fx) + f[a + 1, b + 1, c] * fx) * fy) * (1 - fz) + \
                    ((f[a, b, c + 1] * (1 - fx) + f[a + 1, b, c + 1] * fx) * (1 - fy) + (f[a, b + 1, c + 1] * (1 - fx) + f[a + 1, b + 1, c + 1] * fx) * fy) * fz
    return out

def carry(f, u, v, w, dt, sharp=True):
    """There and back again, so that small folds stay."""
    there = pull(f, u, v, w, dt)
    if not sharp: return there
    back = pull(there, u, v, w, -dt)
    out = there + 0.5 * (f - back)
    from scipy.ndimage import maximum_filter, minimum_filter
    return np.clip(out, minimum_filter(there, 3), maximum_filter(there, 3))

def grid(X, Y, Z):
    lam = [2 * np.cos(np.pi * np.arange(n) / n) - 2 for n in (X, Y, Z)]
    whole = lam[0][:, None, None] + lam[1][None, :, None] + lam[2][None, None, :]
    whole[0, 0, 0] = 1
    return whole.astype(np.float32)

def project(u, v, w, lam, spread):
    div = np.zeros_like(u)
    div[1:-1] += (u[2:] - u[:-2]) / 2; div[:, 1:-1] += (v[:, 2:] - v[:, :-2]) / 2; div[:, :, 1:-1] += (w[:, :, 2:] - w[:, :, :-2]) / 2
    p = idctn(dctn(div - spread, workers=2) / lam, workers=2).astype(np.float32)
    u[1:-1] -= (p[2:] - p[:-2]) / 2; v[:, 1:-1] -= (p[:, 2:] - p[:, :-2]) / 2; w[:, :, 1:-1] -= (p[:, :, 2:] - p[:, :, :-2]) / 2

def curls(u, v, w, much):
    d = lambda f, a: np.gradient(f, axis=a)
    cx, cy, cz = d(w, 1) - d(v, 2), d(u, 2) - d(w, 0), d(v, 0) - d(u, 1)
    size = np.sqrt(cx * cx + cy * cy + cz * cz)
    gx, gy, gz = d(size, 0), d(size, 1), d(size, 2)
    long = np.sqrt(gx * gx + gy * gy + gz * gz) + 1e-4
    gx, gy, gz = gx / long, gy / long, gz / long
    return much * (gy * cz - gz * cy), much * (gz * cx - gx * cz), much * (gx * cy - gy * cx)

@nb.njit(parallel=True, fastmath=True, cache=True)
def shade(thick, lx, ly, lz, deep):
    """How much light reaches each place from one side."""
    X, Y, Z = thick.shape
    out = np.empty_like(thick)
    for i in nb.prange(X):
        for j in range(Y):
            for k in range(Z):
                x, y, z, s, step = float(i), float(j), float(k), 0.0, 1.0
                for n in range(26):
                    x += lx * step; y += ly * step; z += lz * step
                    if x < 0 or y < 0 or z < 0 or x > X - 1 or y > Y - 1 or z > Z - 1: break
                    s += thick[int(x), int(y), int(z)] * step
                    step *= 1.09
                out[i, j, k] = np.exp(-deep * s)
    return out

@nb.njit(parallel=True, fastmath=True, cache=True)
def look(heat, thick, right, top, tilt, size, reach, up0, deep, shines):
    """One picture from the side, a little from above."""
    X, Y, Z = thick.shape
    out = np.zeros((size, size, 4), np.float32)
    c, s = np.cos(tilt), np.sin(tilt)
    for r in nb.prange(size):
        for q in range(size):
            a, b = ((q + 0.5) / size - 0.5) * reach, up0 + (1 - (r + 0.5) / size) * reach
            left, warm, wsum, lr, lt, cover = 1.0, 0.0, 0.0, 0.0, 0.0, 0.0
            far = Z * 1.1
            n = int(far / 0.8)
            for m in range(n):
                t = far / 2 - m * 0.8
                x = X / 2 + a; y = b * c + t * s + (Y * 0.30) * (1 - c); z = Z / 2 - b * s + t * c + Y * 0.30 * s
                if x < 0 or y < 0 or z < 0 or x > X - 1.01 or y > Y - 1.01 or z > Z - 1.01: continue
                i, j, k = int(x), int(y), int(z); fx, fy, fz = x - i, y - j, z - k
                w000 = (1 - fx) * (1 - fy) * (1 - fz); w100 = fx * (1 - fy) * (1 - fz); w010 = (1 - fx) * fy * (1 - fz); w110 = fx * fy * (1 - fz)
                w001 = (1 - fx) * (1 - fy) * fz; w101 = fx * (1 - fy) * fz; w011 = (1 - fx) * fy * fz; w111 = fx * fy * fz
                d = thick[i, j, k] * w000 + thick[i+1, j, k] * w100 + thick[i, j+1, k] * w010 + thick[i+1, j+1, k] * w110 + thick[i, j, k+1] * w001 + thick[i+1, j, k+1] * w101 + thick[i, j+1, k+1] * w011 + thick[i+1, j+1, k+1] * w111
                h = heat[i, j, k] * w000 + heat[i+1, j, k] * w100 + heat[i, j+1, k] * w010 + heat[i+1, j+1, k] * w110 + heat[i, j, k+1] * w001 + heat[i+1, j, k+1] * w101 + heat[i, j+1, k+1] * w011 + heat[i+1, j+1, k+1] * w111
                stops = 1 - np.exp(-(deep * d + shines * max(h - 0.12, 0.0)) * 0.8)
                if stops < 1e-4: continue
                here = left * stops
                warm += here * h; lr += here * right[i, j, k]; lt += here * top[i, j, k]
                left *= 1 - stops
                if left < 0.01: break
            cover = 1 - left
            if cover > 1e-3: out[r, q, 0] = warm / cover; out[r, q, 1] = cover; out[r, q, 2] = lr / cover; out[r, q, 3] = lt / cover
    return out

def noise(shape, coarse):
    from scipy.ndimage import zoom
    small = rng.normal(size=[max(2, int(np.ceil(n / coarse)) + 2) for n in shape])
    return zoom(small, [n / s for n, s in zip(shape, small.shape)], order=3).astype(np.float32)

def lumps(shape, balls):
    X, Y, Z = np.meshgrid(*[np.arange(n, dtype=np.float32) for n in shape], indexing="ij")
    out = np.zeros(shape, np.float32)
    for x, y, z, r in balls: out = np.maximum(out, np.clip((r - np.sqrt((X - x) ** 2 + (Y - y) ** 2 + (Z - z) ** 2)) / 2.5 + 0.5, 0, 1))
    return out

def film(name, draft):
    k = 0.6 if draft else 1.0
    X, Y, Z = int(96 * k), int(116 * k), int(96 * k)
    lam = grid(X, Y, Z)
    u, v, w, heat, smoke, fuel = (np.zeros((X, Y, Z), np.float32) for _ in range(6))
    mx, mz = X / 2, Z / 2
    size = 64 if draft else CELL
    tilt, pictures = np.deg2rad(32), []
    begun = time.time()
    def step(dt, rise, cools, burns, wild, thins, puff, yields, drag=0.0):
        nonlocal u, v, w, heat, smoke, fuel
        fast = max(np.abs(u).max(), np.abs(v).max(), np.abs(w).max()) * dt
        parts = max(1, int(np.ceil(fast / 3.0)))
        dt /= parts
        for _ in range(parts):
            burnt = fuel * (1 - np.exp(-burns * dt)); fuel -= burnt
            heat += burnt * 2.0; smoke += burnt * yields
            heat *= np.exp(-cools * dt * (0.35 + heat)) ; smoke *= np.exp(-thins * dt)
            a, b, c = curls(u, v, w, wild)
            u += dt * a; v += dt * (b + rise * heat - drag * smoke); w += dt * c
            project(u, v, w, lam, burnt * puff / dt)
            v[:, 0] = np.maximum(v[:, 0], 0)
            old = (u, v, w)
            u, v, w = (carry(f, *old, dt, False) for f in old)
            heat, smoke, fuel = (np.maximum(carry(f, *old, dt), 0) for f in (heat, smoke, fuel))
    def shot(reach, up0, deep, shines, dark):
        right, top = shade(smoke, 0.93, 0.25, 0.28, dark), shade(smoke, 0.05, 0.95, 0.30, dark)
        pictures.append(look(np.minimum(heat, 2) / 2, smoke, right, top, tilt, size, reach, up0, deep, shines))
    if name in ("ball", "burst"):
        # Fuel in some lumps that is lit at once: it throws itself apart, rolls up and goes out as smoke.
        many, wide = (26, 9) if name == "ball" else (30, 12)
        balls = [(mx, Y * 0.27, mz, 5 * k)] + [(mx + rng.normal() * wide * k * 0.65, Y * 0.27 + rng.normal() * 5 * k, mz + rng.normal() * wide * k * 0.65, rng.uniform(1.9, 4.2) * k) for _ in range(many)]
        fuel = lumps(fuel.shape, balls) * (0.58 + 0.42 * noise(fuel.shape, 7 * k) + 0.45 * noise(fuel.shape, 3.2 * k)).clip(0, 2.4)
        smoke = lumps(fuel.shape, balls) * (0.9 * noise(fuel.shape, 3.6 * k)).clip(0, 2)
        kick = [noise(fuel.shape, 9 * k) * 120 * k for _ in range(3)]
        for f, g in zip((u, v, w), kick): f += g * (fuel > 0.05)
        for f in (u, v, w): f += noise(fuel.shape, 4.5 * k) * 90 * k * (fuel > 0.05)
        v += (35 if name == "ball" else 90) * k * (fuel > 0.05)
        stirs = [noise(fuel.shape, c * k) for c in (11, 11, 11, 6, 6, 6)]
        last, lasts = 0.0, 3.0
        for n in range(FRAMES):
            to = lasts * ((n + 1) / FRAMES) ** 1.6
            while last < to - 1e-5:
                dt = min(to - last, 1 / 40)
                step(dt, 55 * k, 0.9 if last < 0.3 else 1.9, 26 if last < 0.12 else 9, 17, 0.12, 2.4 if name == "ball" else 2.1, 2.4)
                last += dt
                if last < 0.7:
                    # The gas is wild while it burns, or it would be a smooth balloon.
                    turn = int(last * 9)
                    for a, f in enumerate((u, v, w)): f += dt * k * np.minimum(heat, 1) * (620 * np.roll(stirs[a], turn * 17, a) + 620 * np.roll(stirs[3 + a], turn * 29, (a + 1) % 3))
                damp = np.exp(-dt * (2.6 if last < 0.5 else 0.8)); u *= damp; v *= damp; w *= damp
            shot(X * 0.98, -Y * 0.02, 0.20 / k, 0.35 / k, 0.16 / k)
            if n % 16 == 0: print(name, n, f"{time.time() - begun:.0f} s, hot {heat.max():.2f}", flush=True)
    elif name == "flame":
        seed = lumps(fuel.shape, [(mx, 3 * k, mz, 9 * k), (mx - 10 * k, 1 * k, mz + 5 * k, 5 * k), (mx + 10 * k, 1 * k, mz - 5 * k, 6 * k)])
        waves = [noise(fuel.shape, 8 * k) for _ in range(8)]
        def feed(t, dt):
            nonlocal fuel
            a = t * 5 % 8; n = int(a); f = a - n
            blow = waves[n] * (1 - f) + waves[(n + 1) % 8] * f
            fuel += seed * dt * 6.0 * (0.45 + 1.15 * blow).clip(0, 3.5)
            u[:] += dt * 260 * k * waves[(n + 3) % 8] * seed; w[:] += dt * 260 * k * waves[(n + 5) % 8] * seed
        t = 0.0
        blend = 14
        for n in range(-70, FRAMES + blend):
            for _ in range(2):
                dt = 1 / 56
                feed(t, dt); t += dt
                step(dt, 100 * k, 4.4, 11, 24, 1.5, 0.35, 0.5)
                damp = np.exp(-dt * 1.0); u *= damp; v *= damp; w *= damp
            heat[:, -int(12 * k):] *= 0.6; smoke[:, -int(12 * k):] *= 0.6
            if n >= 0: shot(X * 0.98, -Y * 0.05, 0.05 / k, 0.75 / k, 0.05 / k)
            if n % 16 == 0: print(name, n, f"{time.time() - begun:.0f} s, hot {heat.max():.2f}", flush=True)
        for n in range(blend):
            f = (n + 1) / (blend + 1)
            pictures[n] = pictures[n] * f + pictures[FRAMES + n] * (1 - f)
        pictures = pictures[:FRAMES]
    else:
        # A puff that rises and rolls up as it goes: the pieces of a column.
        smoke = lumps(fuel.shape, [(mx + rng.normal() * 9 * k, Y * 0.24 + rng.normal() * 6 * k, mz + rng.normal() * 9 * k, rng.uniform(9, 14) * k) for _ in range(7)]) * (1.0 + 0.25 * noise(fuel.shape, 6 * k)).clip(0.3, 2)
        heat = smoke * 0.5
        for f in (u, v, w): f += noise(fuel.shape, 10 * k) * 13 * k * (smoke > 0.05)
        for n in range(FRAMES):
            for _ in range(2):
                step(1 / 30, 42 * k, 0.55, 1, 8.5, 0.05, 0, 0)
                # The picture goes up with it.
            spread = 1
            m = smoke.sum(axis=(0, 2)); high = (m * np.arange(Y)).sum() / m.sum()
            shot(X * 0.98, high - X * 0.49 , 0.14 / k, 0.0, 0.15 / k)
            if n % 16 == 0: print(name, n, f"{time.time() - begun:.0f} s", flush=True)
    np.save(KEEP / f"{name}.npy", np.stack(pictures).astype(np.float32))

def together():
    whole = np.zeros((CELL * 16, CELL * 16, 4), np.uint8)
    for at, name in enumerate(("ball", "burst", "flame", "smoke")):
        file = KEEP / f"{name}.npy"
        if not file.exists(): continue
        all_ = np.load(file)
        if name == "smoke": all_[..., 0] = 0
        rim = np.minimum(np.arange(all_.shape[2]), np.arange(all_.shape[2])[::-1]) / (0.07 * all_.shape[2])
        all_[..., 1] *= np.minimum(1, rim)[None, None, :] * np.minimum(1, rim)[None, :, None]
        for n, one in enumerate(all_):
            picture = Image.merge("RGBA", [Image.fromarray((np.clip(one[..., c], 0, 1) * 255).astype(np.uint8)) for c in range(4)])
            if picture.width != CELL: picture = Image.merge("RGBA", [c.resize((CELL, CELL), Image.BICUBIC) for c in picture.split()])
            y, x = (at // 2) * 8 + n // 8, (at % 2) * 8 + n % 8
            whole[y * CELL:(y + 1) * CELL, x * CELL:(x + 1) * CELL] = np.asarray(picture)
    OUT.parent.mkdir(exist_ok=True)
    Image.fromarray(whole, "RGBA").save(OUT, lossless=True, quality=80, exact=True, method=6) # four numbers, not colours: whatever saves on colours makes squares of them
    print(OUT, OUT.stat().st_size)

if __name__ == "__main__":
    KEEP.mkdir(exist_ok=True)
    draft, names = "--draft" in sys.argv, [a for a in sys.argv[1:] if a[0] != "-"]
    for name in names: rng = np.random.default_rng(["ball", "burst", "flame", "smoke"].index(name) + 11); film(name, draft)
    if not names: together()
