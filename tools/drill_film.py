#!/usr/bin/env python3
"""What a drill looks like from above: a film (webp, gif) or a sheet of moments (jpg, png). See docs/drills.md.
  dotnet run -c Release --project src/SpeedTest -- drills drill=bridge unit=halberd n=60 track=/tmp/a.txt
  tools/drill_film.py /tmp/a.txt film.webp [box=20,100,90,190] [from=0] [to=60] [with=/tmp/b.txt] [names=before,after] [every=2] [scale=6]
Blue and red are the two directions or sides. A tail shows where somebody was in the last three seconds: when it is a knot, he goes back and forth."""
import sys
from PIL import Image, ImageDraw, ImageFont

def read(path):
    lines = open(path).read().split('\n')
    _, wide, high = lines[0].split()
    ground = [[int(v) for v in line.split()] for line in lines[1:1 + int(high)]]
    ticks = []
    for line in lines[1 + int(high):]:
        p = line.split()
        if not p: continue
        if p[0] == 'tick': ticks.append((int(p[1]), int(p[2]), {}, []))
        elif p[0] == 'wall': ticks[-1][3].append([int(v) for v in p[1:]])
        else: ticks[-1][2][int(p[0])] = [int(v) for v in p[1:]]
    return ground, ticks

def main():
    words = dict(a.split('=', 1) for a in sys.argv[3:])
    tracks = [read(sys.argv[1])] + ([read(words['with'])] if 'with' in words else [])
    names = words.get('names', 'before,after' if len(tracks) > 1 else '').split(',')
    scale, every = int(words.get('scale', 6)), int(words.get('every', 2))
    start, end = float(words.get('from', 0)), float(words.get('to', 1e9))
    first = [t for t in tracks[0][1]]
    if 'box' in words: box = [int(v) for v in words['box'].split(',')]
    else:
        xs = [u[1] / 2000 for _, _, all_, _ in first for u in all_.values()]; ys = [u[2] / 2000 for _, _, all_, _ in first for u in all_.values()]
        box = [int(max(0, min(xs) - 8)), int(max(0, min(ys) - 8)), int(max(xs) + 8), int(max(ys) + 8)]
    font = ImageFont.load_default(18)
    lands = []
    for ground, ticks in tracks:
        land = Image.new('RGB', (box[2] - box[0], box[3] - box[1]))
        for y in range(box[1], box[3]):
            for x in range(box[0], box[2]):
                h = ground[y][x] if y < len(ground) and x < len(ground[0]) else -80
                land.putpixel((x - box[0], y - box[1]), (38, 66, 92) if h < -10 else (120, 108, 84) if h > 130 else (92 + h // 4, 112 + h // 5, 72 + h // 5))
        lands.append(land.resize((land.width * scale, land.height * scale), Image.NEAREST))
    frames = []
    count = max(len(t[1]) for t in tracks)
    for n in range(0, count, every):
        if not start <= first[min(n, len(first) - 1)][0] / 20 + max(0, n - len(first) + 1) / 5 <= end: continue
        sheet = Image.new('RGB', (sum(l.width for l in lands) + 6 * (len(lands) - 1), lands[0].height), 'white')
        for k, (ground, ticks) in enumerate(tracks):
            now = min(n, len(ticks) - 1)
            image = lands[k].copy(); draw = ImageDraw.Draw(image)
            at = lambda x, y: ((x / 2000 - box[0]) * scale, (y / 2000 - box[1]) * scale)
            for x, y, gate in ticks[now][3]:
                a, b = at(x, y); draw.rectangle((a - scale, b - scale, a + scale, b + scale), fill=(205, 190, 120) if gate else (70, 70, 70))
            begin = ticks[0][2]
            for i, u in ticks[now][2].items():
                player, x, y, fx, fy, radius, reach, bw, bd, moves, aims = u
                a, b = at(x, y)
                if bw: draw.rectangle((a - bw * scale / 2, b - bd * scale / 2, a + bw * scale / 2, b + bd * scale / 2), fill=(150, 140, 130), outline=(40, 40, 40)); continue
                back = begin.get(i, u); red = player == 1 or back[4] < -500 or back[3] < -500
                colour = (225, 92, 70) if red else (90, 165, 245)
                tail = [at(*ticks[m][2][i][1:3]) for m in range(max(0, now - 15), now + 1) if i in ticks[m][2]]
                if len(tail) > 1: draw.line(tail, fill=tuple(c // 2 + 60 for c in colour), width=1)
                long = max(reach, radius) / 2000 * scale; side = radius / 2000 * scale
                fx, fy = fx / 1000, fy / 1000
                draw.polygon([(a + fx * p * long - fy * q * side, b + fy * p * long + fx * q * side) for p, q in ((1, .5), (1, -.5), (.6, -1), (-1, -1), (-1, 1), (.6, 1))], fill=colour, outline='white' if moves else (20, 20, 20))
            draw.text((8, 6), f"{names[k] if k < len(names) else ''}  {ticks[now][0] / 20:.0f} s", fill='white', font=font, stroke_width=2, stroke_fill='black')
            sheet.paste(image, (sum(l.width for l in lands[:k]) + 6 * k, 0))
        frames.append(sheet)
    if sys.argv[2].endswith(('.webp', '.gif')): frames[0].save(sys.argv[2], save_all=True, append_images=frames[1:], duration=200 * every // 2, loop=0, quality=70)
    else:
        most = int(words.get('moments', 6)); chosen = [frames[round(n * (len(frames) - 1) / max(1, most - 1))] for n in range(min(most, len(frames)))]
        across = int(words.get('across', 3)); rows = -(-len(chosen) // across)
        out = Image.new('RGB', (chosen[0].width * across + 4 * (across - 1), chosen[0].height * rows + 4 * (rows - 1)), 'white')
        for n, f in enumerate(chosen): out.paste(f, (n % across * (f.width + 4), n // across * (f.height + 4)))
        out.save(sys.argv[2], quality=82)
    print(f"{sys.argv[2]}: {len(frames)} pictures")

main()
