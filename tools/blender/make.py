#!/usr/bin/env python3
"""Makes models with Blender. Only for those who change a model: the finished files are in game/assets.

    python3 -m venv /opt/blender && /opt/blender/bin/pip install bpy numpy pillow scipy      once: Blender 5 as a module of Python, 1 GB
    /opt/blender/bin/python tools/blender/make.py [--quick] [--out=FOLDER] NAME ...     the models of tools/blender/models/*.py
    ... --paint NAME ...          only new paint, on what was baked the last time
    /opt/blender/bin/python tools/blender/make.py --old NAME ...                        a model of tools/models as it is, with the new light
"""
import importlib.util
import sys
from pathlib import Path

here = Path(__file__).resolve().parent
sys.path[:0] = [str(here), str(here.parent), str(here / "models")]
import bake  # noqa: E402
import furnish  # noqa: E402
import kit  # noqa: E402
import shapes  # noqa: E402
import wear  # noqa: E402
from pack_models import OUT, write_import_settings  # noqa: E402


def main():
    words = [a for a in sys.argv[1:] if not a.startswith("--")]
    out = next((Path(a[6:]) for a in sys.argv if a.startswith("--out=")), OUT)
    old = "--old" in sys.argv
    if old:
        shapes.Fine = kit.Forge
    for file in sorted((here.parent / "models" if old else here / "models").glob("*.py")):
        if file.stem == "forts":
            continue    # scenery, and a program of its own
        spec = importlib.util.spec_from_file_location(file.stem, file)
        module = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(module)
        for name, (make, folder, *larger) in getattr(module, "MODELS", {}).items():    # some files only have paints
            if name in words or not words and not old:
                made = make()
                if name in furnish.PLAN and "--plain" not in sys.argv:
                    made.told = made.stood = True
                    furnish.furnish(made, *furnish.PLAN[name][:2], name, *furnish.PLAN[name][2:])
                if getattr(made, "stood", False) and getattr(made, "recast", False) and not hasattr(made, "clean"):
                    made.clean, made.gain = 0.35, 1.08    # the light walls of NATO take less dirt, or they would be darker than before
                made.worn = getattr(made, "worn", None) or (None if getattr(made, "told", False) else wear.WORN.get(name))
                how = (made, out / folder / name, getattr(make, "ground", True) and folder != "powers", *larger)
                if "--paint" in sys.argv:
                    bake.repaint(*how)
                else:
                    bake.build(*how, quick="--quick" in sys.argv)
    if out == OUT:
        write_import_settings()


if __name__ == "__main__":
    main()
