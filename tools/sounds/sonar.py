"""Makes the sonar ping of the game out of nothing: a pure tone that fades, and its echo from the seabed. Usage: sonar.py FILE.wav"""
import sys
import numpy as np
import soundfile as sf

RATE = 44100
t = np.arange(int(RATE * 1.7)) / RATE


def ping(start, loud, low):
    age = np.clip(t - start, 0, None)
    tone = np.sin(2 * np.pi * (1180 - low) * age + 0.4 * np.sin(2 * np.pi * 5 * age)) + 0.25 * np.sin(2 * np.pi * 2 * (1180 - low) * age)
    return loud * tone * np.minimum(age / 0.012, 1) * np.exp(-age * 4.2)


left = ping(0, 1, 0) + ping(0.42, 0.22, 14) + ping(0.78, 0.08, 25)
right = ping(0.004, 1, 0) + ping(0.45, 0.20, 14) + ping(0.83, 0.07, 25)
both = np.stack([left, right], 1) * np.minimum((t[-1] - t) / 0.2, 1)[:, None]
sf.write(sys.argv[1], both / np.abs(both).max() * 0.5, RATE, subtype="PCM_16")
