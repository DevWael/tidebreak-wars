#!/usr/bin/env python3
"""The sounds of a new building, cut and pitched out of sounds that are there: servo and latch for NATO, hammer and steam for the Soviet Union. See docs/working-buildings.md.
  python3 tools/sounds/site.py"""
import subprocess
from pathlib import Path
OUT = Path(__file__).resolve().parents[2] / 'game' / 'sounds'
# name: from which file, from which second, how long, how much higher, what else is done to it
MADE = {
    'site_servo0': ('raise0.ogg', 0, 0.9, 1.35, 'highpass=f=180'), 'site_servo1': ('raise0.ogg', 0.15, 0.8, 1.55, 'highpass=f=180'),
    'site_latch0': ('lock0.wav', 0, 0.34, 1.25, 'highpass=f=250'), 'site_latch1': ('lock1.wav', 0, 0.34, 1.4, 'highpass=f=250'),
    'site_slam0': ('giant_hammer.ogg', 0, 0.42, 1.6, 'lowpass=f=5200'), 'site_slam1': ('giant_hammer.ogg', 0, 0.38, 1.9, 'lowpass=f=5200'), 'site_slam2': ('giant_hammer.ogg', 0, 0.45, 1.4, 'lowpass=f=5200'),
    'site_steam0': ('freeze0.ogg', 0, 1.1, 0.8, 'lowpass=f=6000'), 'site_steam1': ('freeze1.ogg', 0, 1.0, 0.9, 'lowpass=f=6000'),
}
for name, (of, start, lasts, pitch, more) in MADE.items():
    quiet = f'silenceremove=start_periods=1:start_threshold=-40dB,atrim={start}:{start + lasts * pitch},asetpts=PTS-STARTPTS,asetrate=44100*{pitch},aresample=44100,{more},afade=t=in:d=0.004,afade=t=out:st={lasts * 0.45:.3f}:d={lasts * 0.55:.3f}'
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', OUT / of, '-af', 'aresample=44100,' + quiet, '-ac', '1', '-ar', '44100', '-c:a', 'pcm_s16le', OUT / f'{name}.wav'], check=True)
print(len(MADE), 'sounds; now tools/sounds/level.py')
