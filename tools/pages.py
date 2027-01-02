#!/usr/bin/env python3
"""How long each page of the menu takes from the press to its first picture, each in a fresh program: game/PageTimes.cs.

tools/pages.py [PAGE ...] [--after 3] [--at-once 3] [--drawn] [--to FILE] [--before FILE] [-- WORDS FOR THE GAME]

--after: seconds on the first screen before the press. --drawn: with a renderer (needs xvfb-run here), which also counts shaders; else the work of the program alone.
--before: a FILE that --to has written, for a table with both. GODOT is the path of the Godot program, and the game has to be built.
"""
import argparse, json, os, re, subprocess, sys, tempfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
FIELDS = ["clock", "work", "built", "translated", "tidied", "pieces", "asked", "shaders", "files", "later", "later_work", "later_translated", "later_shaders", "at"]


def names():
    source = (ROOT / "game/PageTimes.cs").read_text()
    tabs = re.search(r"enum Tab \{(.*?)\}", (ROOT / "game/SettingsScreen.cs").read_text())[1].split(",")
    found = re.findall(r'new\("([a-z-]+)", "', source)
    at = found.index("settings") + 1
    return found[:at] + [f"settings-{t.strip().lower()}" for t in tabs if t.strip() != "Graphics"] + found[at:]


def measure(page, how, more):
    with tempfile.TemporaryDirectory() as home:
        command = [os.environ["GODOT"], "--path", str(ROOT / "game"), "--audio-driver", "Dummy"]
        command = ["xvfb-run", "-a", "-s", "-screen 0 1600x900x24", *command, "--windowed", "--resolution", "1600x900"] if how.drawn else [*command, "--headless"]
        # As tools/play.sh starts it, and as a download does by its own file.
        env = {**os.environ, "XDG_DATA_HOME": home, "DOTNET_TC_QuickJit": "0", "DOTNET_GCGen0MaxBudget": "400000"}
        try: said = subprocess.run([*command, "--", f"--pages={page}", f"--after={how.after}", *more], env=env, capture_output=True, text=True, timeout=how.after + 240).stdout
        except subprocess.TimeoutExpired as late: said = (late.stdout or b"").decode(errors="replace")
    lines = {}
    for line in said.splitlines():
        if line.startswith("PAGE|"):
            _, name, turn, *numbers = line.split("|")
            lines[f"{name} {turn}"] = dict(zip(FIELDS, map(float, numbers)))
    if not lines: print(f"{page}: nothing measured\n{said[-600:]}", file=sys.stderr)
    return lines


def cell(one): return "-" if one is None else f"{one['clock']:.0f} / {one['later']:.0f}"


def main():
    words, more = (sys.argv[1:sys.argv.index("--")], sys.argv[sys.argv.index("--") + 1:]) if "--" in sys.argv else (sys.argv[1:], [])
    ask = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ask.add_argument("page", nargs="*"); ask.add_argument("--after", type=float, default=3); ask.add_argument("--at-once", type=int, default=3)
    ask.add_argument("--drawn", action="store_true"); ask.add_argument("--to"); ask.add_argument("--before")
    how = ask.parse_args(words)
    pages = how.page or names()
    found = {}
    with ThreadPoolExecutor(how.at_once) as side:
        for one in side.map(lambda p: measure(p, how, more), pages): found.update(one)
    if how.to: Path(how.to).write_text(json.dumps(found, indent=0))
    old = json.loads(Path(how.before).read_text()) if how.before else None
    print("ms: the first picture / the longest one of the second after it.\n")
    print("| Page |" + (" First time before |" if old else "") + " First time | of it translating | building the page | pieces | files | shaders | Second time | Back, first time |")
    print("| --- |" + " --- |" * (9 if old else 8))
    for page in pages:
        first = found.get(f"{page} 1")
        if first is None: continue
        print(f"| {page} |" + (f" {cell(old.get(f'{page} 1'))} |" if old else "") + f" {cell(first)} | {first['translated']:.0f} | {first['built']:.0f} | {first['pieces']:.0f} | {first['files']:.0f} | {first['shaders'] + first['later_shaders']:.0f} | {cell(found.get(f'{page} 2'))} | {cell(found.get(f'home after {page} 1'))} |")


if __name__ == "__main__": main()
