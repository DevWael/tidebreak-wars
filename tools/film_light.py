"""Makes tools/film_light.png: how light each place of the film behind the first screen ever is, over all its pictures.
The self-test (part kit) lays it behind the words. Run it from the root of the repository after tools/home_film.sh."""
import subprocess
import numpy as np
from PIL import Image

WIDE, HIGH = 400, 225
FILM = "game/assets/film/home"


def light(picture):
    c = picture.astype(np.float32) / 255
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4) @ np.array([0.2126, 0.7152, 0.0722], np.float32)


best = np.asarray(Image.open(FILM + ".webp").convert("RGB").resize((WIDE, HIGH), Image.BOX)).copy()
most, count = light(best), 0
film = subprocess.Popen(["ffmpeg", "-v", "error", "-i", FILM + ".ogv", "-vf", f"scale={WIDE}:{HIGH}:flags=area", "-f", "rawvideo", "-pix_fmt", "rgb24", "-"], stdout=subprocess.PIPE)
while len(part := film.stdout.read(WIDE * HIGH * 3)) == WIDE * HIGH * 3:
    picture = np.frombuffer(part, np.uint8).reshape(HIGH, WIDE, 3)
    now = light(picture)
    more = now > most
    best[more], most[more] = picture[more], now[more]
    count += 1
Image.fromarray(best).save("tools/film_light.png", optimize=True)
print(f"{count} pictures, the lightest place {most.max():.2f}")
