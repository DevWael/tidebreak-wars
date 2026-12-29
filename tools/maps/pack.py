"""
Writes a map into the two files that the game reads. Both start with four letters and the size.

data/maps/NAME.land     what the rules know, built into the rules: for each cell of 2 m its height in mm and its kind of ground.
game/maps/NAME.view     what the player sees: for each metre of the world height, colour and materials.

Run tools/maps/tight.sh when they are in their places: it packs both 40 % smaller, without losing anything. The game reads either form.

The rules only ever see whole numbers, so a map is the same on every computer.
"""
import gzip
import io
import json
import struct
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parents[2]
KINDS = [row.split(",")[0] for row in (ROOT / "data/game/ground.csv").read_text().splitlines()[1:] if row]
MATERIALS = ["sand", "grass", "rock", "wet", "mud", "ripples", "soil", "meadow", "snow", "ice", "forest", "paving", "desert", "gravel", "salt", "jungle"]


def zip_(data):
    """Packs with a head that does not depend on the version of Python: byte 9 names the system, and all files here have a 3."""
    packed = bytearray(gzip.compress(data, 9, mtime=0))
    packed[9] = 3
    return bytes(packed)


def squeeze(array):
    return zip_(array.tobytes())


def steps(array):
    """Each number as the difference to the one on its left: smooth land packs far better this way."""
    return np.diff(array, axis=1, prepend=np.zeros((len(array), 1), array.dtype)).astype(array.dtype)


def write_land(name, height, kind):
    """height in m and kind as a number of KINDS, one for each cell of 2 m."""
    high, wide = height.shape
    path = ROOT / "data/maps" / f"{name}.land"
    path.parent.mkdir(exist_ok=True)
    path.write_bytes(struct.pack("<4sHH", b"LAND", wide, high) + squeeze(np.frombuffer(steps(np.rint(height * 1000).astype("<i2")).tobytes() + kind.astype("u1").tobytes(), "u1")))
    return path


def write_plan(name, plan):
    """One line for each thing, so that people can read it. A sketch writes nothing: a plan without its land would break the game."""
    import land
    if land.GRID != 1:
        return
    line = lambda v: json.dumps(v, ensure_ascii=False)
    rows = [f"  {line(k)}: " + ("[\n" + ",\n".join("    " + line(e) for e in v) + "\n  ]" if isinstance(v, list) and v else line(v)) for k, v in plan.items()]
    (ROOT / "data/maps" / f"{name}.json").write_text("{\n" + ",\n".join(rows) + "\n}\n")


def list_things(things):
    """Rows of name, x, z, size, turn and how deep it stands in the ground."""
    names = sorted({t[0] for t in things})
    out = bytearray([len(names)])
    for n in names:
        out += bytes([len(n)]) + n.encode()
    out += struct.pack("<i", len(things))
    for name, *numbers in things:
        out += struct.pack("<B5f", names.index(name), *numbers)
    return bytes(out)


def write_view(name, height, colour, share, things, look=None, ice=None):
    """height in m, colour in linear light and the share of each material (a dictionary), one for each metre of the world."""
    from PIL import Image
    high, wide = height.shape
    used = [m for m in MATERIALS if m in share]
    assert len(used) <= 8, "a map can have eight materials"
    parts = np.zeros((high, wide, 8), np.float32)
    for n, m in enumerate(used):
        parts[..., n] = np.clip(share[m], 0, 1)
    parts /= np.maximum(parts.sum(-1, keepdims=True), 1e-3)
    parts = np.rint(parts * 31).astype("u1") * 8        # few steps pack well, and the shader mixes by height anyway
    picture = io.BytesIO()
    Image.fromarray((np.clip(colour, 0, 1) ** (1 / 2.2) * 255 + 0.5).astype("u1")).save(picture, "WEBP", quality=95, method=6)
    chunks = [squeeze(steps(np.rint(height * 100).astype("<i2"))), picture.getvalue(), squeeze(steps(parts[..., :4].reshape(high, -1, 4).transpose(0, 2, 1).reshape(high * 4, wide))),
              squeeze(steps(parts[..., 4:].reshape(high, -1, 4).transpose(0, 2, 1).reshape(high * 4, wide))), zip_(list_things(things)), json.dumps(look or {}).encode(),
              squeeze(steps(np.rint(np.clip(ice, 0, 1) * 63).astype("u1") * 4)) if ice is not None else b""]
    path = ROOT / "game/maps" / f"{name}.view"
    path.parent.mkdir(exist_ok=True)
    palette = bytes([MATERIALS.index(m) for m in used] + [255] * (8 - len(used)))
    path.write_bytes(struct.pack("<4sHH", b"VIEW", wide, high) + palette + b"".join(struct.pack("<I", len(c)) + c for c in chunks))
    return path, [len(c) for c in chunks]


def write_card(name, height, colour, ice=None):
    """The picture for the choice of map, one point for each cell of 2 m: the land from above, below it its heights in 1/16 m from -8 m on, and below them where the sea freezes."""
    from PIL import Image
    top = (np.clip(colour, 0, 1) ** (1 / 2.2) * 255 + 0.5).astype("u1")
    low = np.repeat(np.clip(np.rint((height + 8) * 16), 0, 255).astype("u1")[..., None], 3, -1)
    frost = np.zeros_like(low) if ice is None else np.repeat((np.clip(ice, 0, 1) * 255).astype("u1")[..., None], 3, -1)
    Image.fromarray(np.vstack([top, low, frost])).save(ROOT / "game/maps" / f"{name}.card", "WEBP", lossless=True, quality=100, method=6)
