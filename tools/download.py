#!/usr/bin/env python3
"""Says what is in a package of the game, and whether it has grown.

  tools/download.py table PACKAGE [--files=N]     what is in it, by kind and by folder, and the N largest files
  tools/download.py check FOLDER                  compares the packages of tools/release.sh with docs/download.json: more than 5 % is a FAIL, with the reason
  tools/download.py keep FOLDER                   writes the sizes of these packages into docs/download.json. Only when the growth is wanted

PACKAGE is a .zip of tools/release.sh, a program with the game in it, or a .pck. "Packed" is what a file takes in the .zip. See docs/download.md.
"""
import collections, io, json, os, struct, sys, zipfile, zlib
from concurrent.futures import ProcessPoolExecutor

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
KNOWN = os.path.join(ROOT, "docs/download.json")
LIMIT = 1.05
KINDS = {"ctex": "Pictures", "ctexarray": "Pictures", "webp": "Pictures", "png": "Pictures", "scn": "Models", "res": "Models", "glb": "Models", "bin": "Movement of soldiers", "plant": "Models",
         "sample": "Short sounds", "oggvorbisstr": "Speech and music", "ogv": "Film", "view": "Maps", "card": "Maps", "fontdata": "Fonts", "json": "Tables", "gdshader": "Shaders", "gdshaderinc": "Shaders"}


def entries(pack):
    """Name, place and size of everything in a .pck, or in a program with one inside."""
    start = 0
    if pack[:4] != b"GDPC":
        if pack[-4:] != b"GDPC": return None
        start = len(pack) - 12 - struct.unpack("<Q", pack[-12:-4])[0]
    version, _, _, _, flags = struct.unpack("<5I", pack[start + 4:start + 24])
    base, = struct.unpack("<Q", pack[start + 24:start + 32])
    if flags & 2: base += start
    at = start + 96
    if version >= 3: at = start + struct.unpack("<Q", pack[start + 32:start + 40])[0]
    count, = struct.unpack("<I", pack[at:at + 4])
    at += 4
    found = []
    for _ in range(count):
        length, = struct.unpack("<I", pack[at:at + 4])
        name = pack[at + 4:at + 4 + length].rstrip(b"\0").decode()
        at += 4 + length
        place, size = struct.unpack("<QQ", pack[at:at + 16])
        at += 36
        found.append((name.removeprefix("res://"), base + place, size))
    return start, found


def packed(data): return len(zlib.compress(data, 6))


def group(name, sources):
    """Kind and folder. A file that Godot has made counts for the file it was made from."""
    end = name.rsplit(".", 1)[-1]
    if ".godot/mono/" in name or "/data_" in name or name.startswith("data_"):
        file = name.rsplit("/", 1)[-1]
        return ("Code of the game" if file.startswith(("Tidebreak", "GodotSharp")) else ".NET"), ("Apple processors" if "arm64" in name else "Intel processors" if "_x86_64/" in name else "")
    own = sources.get(name, name)
    kind = KINDS.get(end, "Other")
    folder = os.path.dirname(own)
    if own.startswith("sounds/") and kind == "Speech and music":
        first = os.path.basename(own).split("_")[0]
        if folder == "sounds": folder = "sounds: " + {"music": "music", "a": "English speech", "v": "English speech", "e": "English speech"}.get(first, "loops and long sounds")
    if kind == "Pictures" and folder.startswith("assets/"):
        folder += next((f": {what}" for what in ("colour", "detail") if f"_{what}." in own), "")
    if end in ("import", "remap", "uid", "cache", "cfg", "binary"): kind, folder = "Lists of Godot", ""
    return kind, folder


def contents(path):
    """[(name, kind, folder, size, packed)] and the size of the whole file."""
    whole, raw, rows = os.path.getsize(path), [], []
    if zipfile.is_zipfile(path) and path.endswith(".zip"):
        with zipfile.ZipFile(path) as box:
            for item in box.infolist():
                if item.is_dir(): continue
                inside = box.read(item) if item.filename.endswith((".pck", ".exe", ".x86_64")) else None
                if inside is not None and entries(inside): raw.append((item.filename, inside))
                else: rows.append((item.filename, item.file_size, item.compress_size))
    else: raw.append((os.path.basename(path), open(path, "rb").read()))
    out = []
    for name, size, small in rows:
        kind, folder = group(name, {})
        out.append((name, "Engine" if "/MacOS/" in name else kind, folder, size, small))
    for name, pack in raw:
        start, found = entries(pack)
        if start: out.append((name, "Engine", "", start, packed(pack[:start])))
        sources = {}
        for file, place, size in found:
            if file.endswith(".import"):
                for line in pack[place:place + size].decode().splitlines():
                    if line.startswith("path"): sources[line.split('"')[1].removeprefix("res://")] = file[:-7]
        view = [pack[place:place + size] for _, place, size in found]
        with ProcessPoolExecutor() as many: small = list(many.map(packed, view, chunksize=64))
        for (file, _, size), less in zip(found, small): out.append((sources.get(file, file), *group(file, sources), size, less))
    return whole, out


def sums(rows):
    table = collections.defaultdict(lambda: [0, 0, 0])
    for _, kind, folder, size, less in rows:
        for key in ((kind, ""), (kind, folder)) if folder else ((kind, ""),):
            for n, more in enumerate((1, size, less)): table[key][n] += more
    return table


def show(path, most):
    whole, rows = contents(path)
    table = sums(rows)
    print(f"{os.path.basename(path)}: {whole / 1e6:.0f} MB\n\n| What | Files | MB | Packed | Part |\n| --- | ---: | ---: | ---: | ---: |")
    everything = sum(r[4] for r in rows)
    for kind in sorted({k for k, _ in table}, key=lambda k: -table[k, ""][2]):
        for key in sorted((k for k in table if k[0] == kind), key=lambda k: (k[1] != "", -table[k][2])):
            files, size, less = table[key]
            if key[1] and less < 5e5: continue
            print(f"| {'**' + kind + '**' if not key[1] else '... ' + key[1]} | {files} | {size / 1e6:.1f} | {less / 1e6:.1f} | {100 * less / everything:.1f} % |")
    if most: print()
    for name, kind, _, size, less in sorted(rows, key=lambda r: -r[4])[:most]: print(f"{less / 1e6:7.2f} of {size / 1e6:7.2f} MB  {name}")


def boxes(folder):
    found = {n[n.index("-mac") + 1:-4] if "-mac" in n else n.rsplit("-", 1)[-1][:-4]: os.path.join(folder, n) for n in sorted(os.listdir(folder)) if n.endswith(("-mac.zip", "-mac-apple.zip", "-mac-intel.zip", "-windows.zip", "-linux.zip"))}
    if not found: sys.exit(f"FAIL no packages of tools/release.sh in {folder}")
    return found


def weigh(path):
    whole, rows = contents(path)
    return {"whole": whole, "groups": {" / ".join(k): v[2] for k, v in sorted(sums(rows).items()) if k[1] or not any(o[0] == k[0] and o[1] for o in sums(rows))}, "files": {r[0]: r[4] for r in rows if r[4] > 3e5}}


def check(folder):
    if not os.path.exists(KNOWN): sys.exit("DOWNLOAD FAIL: docs/download.json is missing, so nothing can be compared")
    known, bad = json.load(open(KNOWN)), False
    for system, path in boxes(folder).items():
        now, before = weigh(path), known.get(system)
        if not before: print(f"??   {system}: not in docs/download.json"); continue
        times = now["whole"] / before["whole"]
        good = times <= LIMIT
        bad |= not good
        print(f"{'ok  ' if good else 'FAIL'} {system}: {now['whole'] / 1e6:.0f} MB, before {before['whole'] / 1e6:.0f} ({100 * times - 100:+.1f} %)")
        if good: continue
        more = {k: v - before["groups"].get(k, 0) for k, v in now["groups"].items()}
        for key in sorted(more, key=lambda k: -more[k])[:6]:
            if more[key] > 5e5: print(f"       {more[key] / 1e6:+7.1f} MB  {key}")
        files = {k: v - before["files"].get(k, 0) for k, v in now["files"].items()}
        for key in sorted(files, key=lambda k: -files[k])[:8]:
            if files[key] > 3e5: print(f"       {files[key] / 1e6:+7.1f} MB  {key}")
    if bad: print("DOWNLOAD FAIL: more than 5 % larger. If that is wanted, say why in docs/download.md and run tools/download.py keep FOLDER"); sys.exit(1)
    print("DOWNLOAD PASS")


if __name__ == "__main__":
    words = [w for w in sys.argv[1:] if not w.startswith("--")]
    most = next((int(w[8:]) for w in sys.argv if w.startswith("--files=")), 0)
    if len(words) != 2 or words[0] not in ("table", "check", "keep"): sys.exit(__doc__)
    if words[0] == "table": show(words[1], most)
    elif words[0] == "check": check(words[1])
    else:
        json.dump({system: weigh(path) for system, path in boxes(words[1]).items()}, open(KNOWN, "w"), indent=1)
        print(f"Written: {KNOWN}")
