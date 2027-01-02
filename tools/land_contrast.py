#!/usr/bin/env python3
"""How well units stand out from the ground: the same views with and without units, made with tools/land_views.py FOLDER --more=--meet and without --more.
  tools/land_contrast.py NAME:WITH:WITHOUT ...    a name and two folders for each state of the game, and it says for each coast and view how far units are from the ground around them
What differs between the two pictures is a unit or its shadow. Its colour is compared with the ground within 14 points around it, in the steps of CIE Lab (2 is just to be seen).
rest is how restless the ground itself is there: the mean difference from its own blurred picture."""
import pathlib, sys
import numpy as np
from PIL import Image, ImageFilter


def lab(picture):
    c = np.asarray(picture, dtype=np.float32) / 255
    c = np.where(c > 0.04045, ((c + 0.055) / 1.055) ** 2.4, c / 12.92) @ np.array([[0.4124, 0.2126, 0.0193], [0.3576, 0.7152, 0.1192], [0.1805, 0.0722, 0.9505]], dtype=np.float32) / np.array([0.9505, 1, 1.089], dtype=np.float32)
    f = np.where(c > 0.008856, np.cbrt(c), 7.787 * c + 16 / 116)
    return np.stack([116 * f[..., 1] - 16, 500 * (f[..., 0] - f[..., 1]), 200 * (f[..., 1] - f[..., 2])], -1)


def soft(v, far=14):
    """The mean of the square around each point."""
    for axis in (0, 1):
        pad = [(0, 0)] * 3
        pad[axis] = (far + 1, far)
        sum_ = np.cumsum(np.pad(v.astype(np.float64), pad, mode='edge'), axis=axis)
        wide, n = 2 * far + 1, v.shape[axis]
        v = (np.take(sum_, range(wide, wide + n), axis) - np.take(sum_, range(n), axis)) / wide
    return v


def measure(having, bare):
    a, b = Image.open(having).convert('RGB'), Image.open(bare).convert('RGB')
    la, lb = lab(a), lab(b)
    unit = np.linalg.norm(la - lb, axis=-1) > 9
    unit = np.asarray(Image.fromarray((unit * 255).astype(np.uint8)).filter(ImageFilter.MedianFilter(3))) > 127
    if unit.sum() < 150: return None
    mask = Image.fromarray((unit * 255).astype(np.uint8))
    around = (np.asarray(mask.filter(ImageFilter.MaxFilter(29))) > 127) & ~unit
    ground = soft(lb) # the ground that would be there
    far = np.linalg.norm(la - ground, axis=-1)[unit]
    rest = np.linalg.norm(lb - ground, axis=-1)[around]
    return far.mean(), rest.mean(), far.mean() / max(rest.mean(), 1)


if __name__ == '__main__':
    states = [s.split(':') for s in sys.argv[1:]]
    if not states: sys.exit(__doc__)
    seen = sorted(str(f.relative_to(states[0][1])) for f in pathlib.Path(states[0][1]).glob('*/*.png'))
    print('place'.ljust(38), *(f'{s[0]}: far rest far/rest'.ljust(30) for s in states))
    total = [[] for _ in states]
    for name in seen:
        row = []
        for n, (_, having, bare) in enumerate(states):
            one = measure(pathlib.Path(having) / name, pathlib.Path(bare) / name) if all((pathlib.Path(f) / name).exists() for f in (having, bare)) else None
            if one: total[n].append(one)
            row.append(('%5.1f %5.1f %6.2f' % one if one else '-').ljust(30))
        print(name.ljust(38), *row)
    print('mean'.ljust(38), *(('%5.1f %5.1f %6.2f' % tuple(np.mean(t, 0)) if t else '-').ljust(30) for t in total))
