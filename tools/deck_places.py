#!/usr/bin/env python3
"""Measures a finished model, for game/Dressing.Places.cs: how high its decks are, how wide its rotors, and where its parts lie.

  tools/deck_places.py NAME            a map of the decks from above, in m, one number for each metre
  tools/deck_places.py NAME X,Z ...    how high the deck is at these places, and which part it belongs to
  tools/deck_places.py --rotors NAME ...    the radius of each part that spins
"""
import json, pathlib, re, struct, sys
import numpy as np

assets = pathlib.Path(__file__).resolve().parent.parent / 'game/assets'


def triangles(name, level=0):
    file = next(assets / k / f'{name}.glb' for k in ('units', 'buildings') if (assets / k / f'{name}.glb').exists())
    data = file.read_bytes()
    size = struct.unpack('<I', data[12:16])[0]
    head, body = json.loads(data[20:20 + size]), data[28 + size:]

    def read(n):
        a, v = head['accessors'][n], head['bufferViews'][head['accessors'][n]['bufferView']]
        kind = {5126: '<f4', 5125: '<u4', 5123: '<u2'}[a['componentType']]
        wide = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}[a['type']]
        return np.frombuffer(body, kind, a['count'] * wide, v.get('byteOffset', 0) + a.get('byteOffset', 0)).reshape(-1, wide)
    nodes = {n['name'][-1]: n['mesh'] for n in head['nodes'] if 'mesh' in n}
    mesh = head['meshes'][nodes[min(k for k in nodes if k >= str(level))]]['primitives'][0]    # a file without the finest one begins later
    order = read(mesh['indices']).reshape(-1)
    return read(mesh['attributes']['POSITION'])[order].reshape(-1, 3, 3), read(mesh['attributes']['TEXCOORD_1'])[order].reshape(-1, 3, 2)[:, 0, 0]


def height(tris, part, x, z, below=99):
    """The highest surface at a place that is not above a height."""
    a, b, c = (tris[:, k][:, [0, 2]] for k in range(3))
    cross = lambda p, q: p[:, 0] * q[:, 1] - p[:, 1] * q[:, 0]
    p, area = np.array([x, z]), cross(b - a, c - a)
    good = np.abs(area) > 1e-6
    safe = np.where(good, area, 1)
    u, v = cross(p - a, c - a) / safe, cross(b - a, p - a) / safe
    inside = good & (u >= -1e-4) & (v >= -1e-4) & (u + v <= 1.0001)
    y = tris[:, 0, 1] + u * (tris[:, 1, 1] - tris[:, 0, 1]) + v * (tris[:, 2, 1] - tris[:, 0, 1])
    y = np.where(inside & (y < below), y, -99)
    n = int(y.argmax())
    return float(y[n]), int(part[n])


def main():
    words = [w for w in sys.argv[1:] if not w.startswith('--')]
    if '--rotors' in sys.argv:
        for name in words:
            tris, part = triangles(name, 0)
            line = re.search(rf'\("{name}",.*', (assets.parent / 'UnitModels.cs').read_text())[0]
            place = lambda text: np.array([float(n.strip('f ')) for n in text.split(',')])
            masts = [place(t) for t in re.findall(r'new\(([^()]*)\)', re.search(r'Joints = \[(.*?)\]', line)[1])] if 'Joints' in line else []
            axle = re.search(r'Axle = new\(([^()]*)\)', line)
            flat = [0, 1] if 'SpinForward' in line else [0, 2]    # how it lies
            for p in sorted(set(part.astype(int)) & {3, *range(8, 16)}):
                mast = masts[p - 8] if p > 7 else place(axle[1]) if axle else np.zeros(3)
                off = tris[part.astype(int) == p].reshape(-1, 3) - mast
                print(f'["{name}"] part {p} at {mast.tolist()} wide {np.hypot(*off[:, flat].T).max():.2f}, along {off[:, 3 - sum(flat)].min():.2f} to {off[:, 3 - sum(flat)].max():.2f}')
        return
    name, places = words[0], [tuple(map(float, w.split(','))) for w in words[1:]]
    tris, part = triangles(name, 0)
    if places:
        for x, z, *below in places:
            print(x, z, '-> %.2f, part %d' % height(tris, part, x, z, *below))
        return
    low, top = tris.reshape(-1, 3).min(0), tris.reshape(-1, 3).max(0)
    print('from', low.round(1), 'to', top.round(1))
    xs = np.arange(np.floor(low[0]), top[0] + 1)
    print('   z\\x' + ''.join(f'{x:6.0f}' for x in xs))
    for z in np.arange(np.ceil(top[2]), low[2] - 1, -1):
        row = [height(tris, part, x, z) for x in xs]
        print(f'{z:6.0f}' + ''.join(f'{y:5.1f}{"" if y < -90 else "·tb" [min(p, 3)] if p < 3 else "s"}' if y > -90 else '     .' for y, p in row))


if __name__ == '__main__':
    main()
