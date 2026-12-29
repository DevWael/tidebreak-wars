#!/usr/bin/env python3
"""Development only: one picture with the course of many matches, to judge whether the turning point is the right one.
  dotnet run -c Release --project src/SpeedTest -- story FOLDER      first, then
  python3 tools/story_sheet.py FOLDER OUT.png [--blind] [--only=100,101]
Above: what each side has with its money, in thousands. Below: how likely the winner was to win. Bars: fights, by what each side lost in them.
--blind leaves out what the game found and the line of the chances, for somebody who judges for himself first."""
import json, sys, glob, os
from PIL import Image, ImageDraw
INK = [(90, 169, 238), (239, 107, 87), (233, 209, 26), (123, 87, 230), (66, 230, 181), (43, 107, 72), (204, 41, 121), (149, 103, 9)]
WIDE, HIGH, COLS = 760, 300, 2

def chance(own, enemy):
    if own + enemy <= 0: return .5
    if enemy <= 0: return 1
    t = (own / enemy) ** 4
    return t / (1 + t)

def main(folder, out, *rest):
    blind = '--blind' in rest
    only = next((r[7:].split(',') for r in rest if r.startswith('--only=')), None)
    files = [f for f in sorted(glob.glob(folder + '/*.json')) if not only or os.path.basename(f).split('.')[0] in only]
    rows = (len(files) + COLS - 1) // COLS
    sheet = Image.new('RGB', (WIDE * COLS, HIGH * rows), (12, 20, 28))
    d = ImageDraw.Draw(sheet)
    for n, file in enumerate(files):
        m = json.load(open(file)); x0, y0 = n % COLS * WIDE + 34, n // COLS * HIGH + 22
        s, w = m['worth'], m['winner']
        wide, top, foot = WIDE - 50, 150, 90
        at = lambda tick: x0 + wide * tick / m['ticks']
        most = max(max(r) for r in s) or 1
        d.text((x0, y0 - 18), f"{m['name']}  {m['map']}  {m['ticks'] / 1200:.1f} min  winner {w}", fill=(230, 230, 230))
        for minute in range(0, m['ticks'] // 1200 + 1):
            d.line([(at(minute * 1200), y0), (at(minute * 1200), y0 + top + foot + 10)], fill=(34, 46, 58))
            d.text((at(minute * 1200) + 2, y0 + top + foot + 10), str(minute), fill=(130, 140, 150))
        for f in m['fights']:
            for side, lost in enumerate(f['Lost']):
                if lost: d.rectangle([at(f['From']) + side * 2, y0 + top - top * lost / most, max(at(f['Until']), at(f['From']) + 2) + side * 2, y0 + top], outline=INK[side])
        for b in m['blows']: d.line([(at(b['Hits']), y0), (at(b['Hits']), y0 + top)], fill=(255, 255, 255)); d.text((at(b['Hits']) + 2, y0), f"strike {b['Side']}", fill=(255, 255, 255))
        for side in range(m['sides']): d.line([(at((i + 1) * 20), y0 + top - top * r[side] / most) for i, r in enumerate(s)], fill=INK[side], width=2)
        low = y0 + top + 8
        d.line([(x0, low + foot / 2), (x0 + wide, low + foot / 2)], fill=(60, 72, 84))
        if w >= 0 and not blind: d.line([(at((i + 1) * 20), low + foot - foot * chance(r[w], max(v for k, v in enumerate(r) if k != w))) for i, r in enumerate(s)], fill=(240, 240, 240))
        if m['point'] and not blind:
            p = m['point']
            d.rectangle([at(p['From']), y0, at(p['Until']), low + foot], outline=(255, 190, 60))
            d.line([(at(p['Tick']), y0), (at(p['Tick']), low + foot)], fill=(255, 190, 60), width=2)
    sheet.save(out)

if __name__ == '__main__':
    if len(sys.argv) < 3: sys.exit(__doc__)
    main(*sys.argv[1:])
