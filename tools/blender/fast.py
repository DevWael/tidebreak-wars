"""Calls fast.c. It needs a C compiler (cc), once a run."""
import ctypes
import subprocess
import tempfile
from pathlib import Path

import numpy as np

with tempfile.TemporaryDirectory() as _folder:
    _file = Path(_folder) / "fast.so"
    for _threads in (["-fopenmp"], []):    # not every compiler can use all processors
        if subprocess.run(["cc", "-O3", *_threads, "-shared", "-fPIC", str(Path(__file__).with_name("fast.c")), "-o", str(_file), "-lm"], capture_output=True).returncode == 0:
            break
    _library = ctypes.CDLL(str(_file))
_numbers = np.ctypeslib.ndpointer("f8", flags="C")
_library.noise.argtypes = [_numbers, ctypes.c_long, ctypes.c_double, ctypes.c_long, ctypes.c_int, _numbers]
_library.draw.argtypes = [_numbers, _numbers, ctypes.c_long, ctypes.c_int, ctypes.c_int, np.ctypeslib.ndpointer("f4", flags="C"), np.ctypeslib.ndpointer("u1", flags="C")]
_library.noise.restype = _library.draw.restype = None


def noise(at, size, seed, octaves=3):
    at = np.ascontiguousarray(at, "f8")
    out = np.empty(at.shape[:-1])
    _library.noise(at, out.size, float(size), int(seed), octaves, out)
    return out


def draw(uv, values, side):
    """Writes numbers that belong to the corners of triangles into a picture. Returns it, and where it is covered."""
    values = np.ascontiguousarray(values, "f8")
    picture, known = np.zeros((side, side, values.shape[2]), "f4"), np.zeros((side, side), "u1")
    _library.draw(np.ascontiguousarray(uv * side, "f8"), values, len(values), values.shape[2], side, picture, known)
    return picture, known > 0
