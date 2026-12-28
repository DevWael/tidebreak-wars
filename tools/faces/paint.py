"""From a render to a painting: strokes that follow the forms, clear planes, warm light and cool shade."""
import numpy as np
from numba import njit, prange
from scipy.ndimage import gaussian_filter, map_coordinates


@njit(parallel=True, fastmath=True, cache=True)
def _strokes(im, ca, sa, stretch, radius):
    """The filter of Kuwahara with eight sectors in an ellipse along the strokes: each pixel takes the calmest sector around it."""
    h, w, _ = im.shape
    out = np.empty_like(im)
    for y in prange(h):
        m = np.empty((8, 4))
        s = np.empty(8)
        for x in range(w):
            r = radius[y, x]
            if r < 0.8:
                out[y, x] = im[y, x]
                continue
            a, b = r * stretch[y, x], r / stretch[y, x]
            c, n = ca[y, x], sa[y, x]
            big = int(np.ceil(max(a, b)))
            m[:] = 0
            s[:] = 0
            for j in range(-big, big + 1):
                yy = min(max(y + j, 0), h - 1)
                for i in range(-big, big + 1):
                    u, v = (c * i + n * j) / a, (-n * i + c * j) / b
                    q = u * u + v * v
                    if q > 1:
                        continue
                    xx = min(max(x + i, 0), w - 1)
                    g = np.exp(-2.0 * q)
                    p0, p1, p2 = im[yy, xx, 0], im[yy, xx, 1], im[yy, xx, 2]
                    e = p0 * p0 + p1 * p1 + p2 * p2
                    k = 0
                    if i != 0 or j != 0:
                        ang = np.arctan2(v, u) / (np.pi / 4)
                        k0 = int(np.floor(ang))
                        fr = ang - k0
                        for k, wt in ((k0 % 8, g * (1 - fr)), ((k0 + 1) % 8, g * fr)):
                            m[k, 0] += wt * p0; m[k, 1] += wt * p1; m[k, 2] += wt * p2; m[k, 3] += wt; s[k] += wt * e
                    else:
                        for k in range(8):
                            m[k, 0] += g / 8 * p0; m[k, 1] += g / 8 * p1; m[k, 2] += g / 8 * p2; m[k, 3] += g / 8; s[k] += g / 8 * e
            t0 = t1 = t2 = tw = 0.0
            for k in range(8):
                f = 1 / max(m[k, 3], 1e-9)
                a0, a1, a2 = m[k, 0] * f, m[k, 1] * f, m[k, 2] * f
                var = max(s[k] * f - a0 * a0 - a1 * a1 - a2 * a2, 0.0)
                wt = 1 / (1 + (420 * var) ** 4)
                wt = max(wt, 1e-12)
                t0 += wt * a0; t1 += wt * a1; t2 += wt * a2; tw += wt
            out[y, x, 0], out[y, x, 1], out[y, x, 2] = t0 / tw, t1 / tw, t2 / tw
    return out


def grain(shape, seed, sizes=(2, 5, 13)):
    rng = np.random.default_rng(seed)
    g = sum(gaussian_filter(rng.normal(size=shape), s) * s for s in sizes)
    return g / g.std()


def ways(im, soft=4.0):
    """The direction of the strokes at each pixel, and how clear it is."""
    l = gaussian_filter(im @ np.array([0.3, 0.55, 0.15]), 1.0)
    gy, gx = np.gradient(l)
    e, f, g = (gaussian_filter(v, soft) for v in (gx * gx, gx * gy, gy * gy))
    root = np.sqrt((e - g) ** 2 + 4 * f * f)
    phi = 0.5 * np.arctan2(2 * f, e - g) + np.pi / 2
    return phi, root / (e + g + 1e-7)


def bristles(phi, seed, long=22, sharp=0.8):
    """Noise that is drawn out along the strokes, as the hairs of a brush leave it."""
    h, w = phi.shape
    rng = np.random.default_rng(seed)
    n = gaussian_filter(rng.normal(size=(h, w)), sharp)
    y, x = np.mgrid[0:h, 0:w].astype(float)
    total = n.copy()
    for way in (-1, 1):
        a, b = y.copy(), x.copy()
        for _ in range(long // 2):
            t = map_coordinates(phi, [a, b], order=0, mode="nearest")
            a += way * np.sin(t) * 1.4; b += way * np.cos(t) * 1.4
            total += map_coordinates(n, [a, b], order=1, mode="nearest")
    return total / total.std()


def paint(im, radius, seed=0, stretch=1.7, texture=0.028, lie=0.0):
    """im: 0 to 1, as it is seen. radius: of the strokes, one number or one for each pixel."""
    im = im.astype(np.float64)
    phi, clear = ways(im)
    # where the form gives no direction the hand goes on across the picture
    even = np.clip((clear - 0.25) / 0.45, 0, 1)
    c, s = np.cos(2 * phi) * even + np.cos(2 * lie) * (1 - even), np.sin(2 * phi) * even + np.sin(2 * lie) * (1 - even)
    phi = 0.5 * np.arctan2(gaussian_filter(s, 3), gaussian_filter(c, 3)) + 0.10 * grain(phi.shape, seed + 9, (40,))
    r = np.broadcast_to(np.asarray(radius, float), phi.shape).copy()
    st = 1 + (stretch - 1) * clear
    out = _strokes(im, np.cos(phi), np.sin(phi), st, r)
    out = _strokes(out, np.cos(phi), np.sin(phi), st, r * 0.6)
    b = bristles(phi, seed)
    l = out @ np.array([0.3, 0.55, 0.15])
    much = np.asarray(texture) * np.clip(r / 4, 0.25, 1.4) * (0.35 + 1.3 * np.sqrt(np.clip(l, 0, 1)) * (1 - 0.5 * l))
    out = out * (1 + (much * b / np.maximum(l, 0.12))[..., None] * 0.55)
    # wet edges: a little darker where one colour ends
    fine = out - gaussian_filter(out, (2.2, 2.2, 0))
    return np.clip(out + 0.55 * fine, 0, 1)
