"""Makes the icon of the game for the Mac and for windows from the pictures in design/icon.

  python3 tools/app_icon.py      # needs pillow

icon.png is the picture, icon-small.png the same with fewer details for 16 and 32 pixels. A Mac does not round the corners of an
icon by itself: the picture gets the shape, the margin and the shadow of Apple's template (824 of 1024 pixels, radius 185.4).
game/icon/icon.ico is square, as usual on Windows, and comes ready from the artist.
"""
import io
import struct
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parent.parent
FULL, BODY, RADIUS, FINE = 1024, 824, 185.4, 4  # FINE: drawn larger, so that the edge is smooth


def corner():
    """The upper right corner of a Mac icon, which begins to bend earlier than a circle. In parts of the radius, from the corner."""
    curves = [((1.52866, 0), (1.08849, 0), (0.86841, 0), (0.63149, 0.07491)),
              ((0.63149, 0.07491), (0.37282, 0.16906), (0.16906, 0.37282), (0.07491, 0.63149)),
              ((0.07491, 0.63149), (0, 0.86841), (0, 1.08849), (0, 1.52866))]
    for a, b, c, d in curves:
        for n in range(41):
            t = n / 40
            yield tuple((1 - t) ** 3 * a[i] + 3 * (1 - t) ** 2 * t * b[i] + 3 * (1 - t) * t * t * c[i] + t ** 3 * d[i] for i in (0, 1))


def shape():
    low, high = (FULL - BODY) / 2, (FULL + BODY) / 2
    part = [(x * RADIUS, y * RADIUS) for x, y in corner()]
    points = [(high - x, low + y) for x, y in part] + [(high - x, high - y) for x, y in reversed(part)]
    points += [(low + x, high - y) for x, y in part] + [(low + x, low + y) for x, y in reversed(part)]
    mask = Image.new("L", (FULL * FINE, FULL * FINE))
    ImageDraw.Draw(mask).polygon([(x * FINE, y * FINE) for x, y in points], fill=255)
    return mask.resize((FULL, FULL), Image.LANCZOS)


def rounded(path):
    mask, low = shape(), (FULL - BODY) // 2
    icon = Image.new("RGBA", (FULL, FULL))
    shadow = Image.new("L", (FULL, FULL))
    shadow.paste(mask.point(lambda v: v // 2), (0, 12))
    icon.putalpha(shadow.filter(ImageFilter.GaussianBlur(14)))
    picture = Image.new("RGBA", (FULL, FULL))
    picture.paste(Image.open(path).convert("RGB").resize((BODY, BODY), Image.LANCZOS), (low, low))
    picture.putalpha(mask)
    return Image.alpha_composite(icon, picture)


def png(image):
    out = io.BytesIO()
    image.save(out, "PNG", optimize=True)
    return out.getvalue()


def argb(image):
    """The form that macOS wants for the two smallest sizes: each channel by itself, in runs of up to 128 bytes."""
    out = b"ARGB"
    for name in "ARGB":
        data = image.getchannel(name).tobytes()
        for n in range(0, len(data), 128):
            run = data[n:n + 128]
            out += bytes([len(run) - 1]) + run
    return out


def main():
    large, small = rounded(ROOT / "design/icon/icon.png"), rounded(ROOT / "design/icon/icon-small.png")

    def at(size):
        return (small if size <= 32 else large).resize((size, size), Image.LANCZOS)

    parts = [(b"ic04", argb(at(16))), (b"ic05", argb(at(32))), (b"ic11", png(at(32)))]
    parts += [(kind, png(at(size))) for kind, size in ((b"ic12", 64), (b"ic07", 128), (b"ic13", 256), (b"ic08", 256), (b"ic14", 512), (b"ic09", 512), (b"ic10", 1024))]
    body = b"".join(kind + struct.pack(">I", len(data) + 8) + data for kind, data in parts)
    (ROOT / "game/icon/icon.icns").write_bytes(b"icns" + struct.pack(">I", len(body) + 8) + body)
    at(256).save(ROOT / "game/icon/icon.png", optimize=True)


if __name__ == "__main__":
    main()
