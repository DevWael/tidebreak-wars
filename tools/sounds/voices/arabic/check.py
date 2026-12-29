"""python3 check.py list [PERSON]           writes lines.csv: every file with person, words, text for the tool, direction, longest seconds
python3 check.py show PERSON [N]         prints the person, the card and 50 lines from line N on: one pack of work
python3 check.py todo FOLDER             what is still missing in FOLDER/sounds, person by person
python3 check.py alive FOLDER [PERSON]   range of pitch and energy, speed and pauses of every file; which are FLAT and must be made again
python3 check.py takes FOLDER [PERSON]   for takes/FILE-1.wav, -2.wav ...: how alive each take is, the liveliest first
python3 check.py check FOLDER            names, format, length, loudness, silence, copies and alive together; writes faults.txt, list.csv
python3 check.py pack FOLDER [--anyway]  check, and then the zip. FOLDER/notes.txt must be there. Files in FOLDER/missing.csv (file, reason) may be missing.
Needs Python 3.9, ffmpeg and numpy. It reads the lines from Tidebreak-Voices-Arabic.md beside it."""
import csv, hashlib, json, re, statistics, subprocess, sys, zipfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
import numpy as np

HERE = Path(__file__).resolve().parent
TEXT = (HERE / "Tidebreak-Voices-Arabic.md").read_text(encoding="utf-8")
HEAD = ["file", "person", "words", "say", "moment", "feeling", "to", "loud", "speed", "hit", "breath", "longest", "play", "who"]
# Range of the pitch (half tones, 5% to 95%) that a line needs, by its feeling 1 to 5. Under it the line is flat.
FLOOR = {1: 5.0, 2: 6.0, 3: 7.0, 4: 8.5, 5: 10.0}
PERSON_PITCH, PERSON_ENERGY, ALL_PITCH, SPREAD = 9.0, 20.5, 10.5, 0.9
# Dry or whispering people may move less, but never less than this. Their life is in the breath and in the stops.
DRY, DRY_PITCH = {"announcer-russia", "unit-russia", "commander-russia", "unit-drone", "unit-redboat", "unit-redtank", "machine-nine", "machine-eleven", "commander-north-korea"}, 7.5

def block(name):
    found = re.search(rf"^```{name}\n(.*?)^```", TEXT, re.S | re.M) or sys.exit(f"The block '{name}' is not in the file")
    return [[p.strip() for p in row.split(" | ")] for row in found[1].splitlines() if row.strip()]

def rows():
    out = []; person = who = None
    for r in block("lines"):
        if r[0].startswith("#"): who = who or " | ".join(r)[2:]; continue
        if r[0].startswith("@"): person, who = r[0][1:], None; continue
        if len(r) != 12: sys.exit(f"The file is damaged at {r[0]}: {len(r)} parts instead of 12")
        out.append(dict(zip(HEAD, [r[0] + ".ogg", person, *r[1:], who])))
    return out

def run(*command): return subprocess.run(command, capture_output=True)

def sound(path):
    return np.frombuffer(run("ffmpeg", "-v", "error", "-i", str(path), "-ac", "1", "-ar", "16000", "-f", "s16le", "-").stdout, dtype=np.int16).astype(np.float32) / 32768

def alive(a):
    """Seconds, middle of the pitch (Hz), range of the pitch (half tones), range of the energy (dB), pauses."""
    if len(a) < 3000: return None
    f = np.lib.stride_tricks.sliding_window_view(np.pad(a, (0, 1024)), 1024)[::160]; f = f - f.mean(1, keepdims=True); w = np.hanning(1024)
    ac = lambda x: np.fft.irfft(np.abs(np.fft.rfft(x, 2048)) ** 2)[..., :1024]
    r, rw = ac(f * w), ac(w); r = r / np.maximum(r[:, :1], 1e-9) / np.maximum(rw / rw[0], 1e-3)
    part = r[:, 32:266] - 0.02 * np.log2(np.arange(32, 266) / 32); k = part.argmax(1); best = part[np.arange(len(k)), k]; rms = np.sqrt((f ** 2).mean(1))
    v = 12 * np.log2(16000 / (k + 32) / 100)[(best > 0.5) & (rms > rms.max() * 0.05)]
    if len(v) > 8: v = v[np.abs(v - np.median(v)) < 10]
    db = 20 * np.log10(np.sqrt((a[: len(a) // 320 * 320].reshape(-1, 320) ** 2).mean(1)) + 1e-5); loud = db > db.max() - 35; at = np.flatnonzero(loud); said = db[loud]
    pauses = run_ = 0
    for x in loud[at[0]: at[-1] + 1]:
        if x: pauses += run_ >= 6; run_ = 0
        else: run_ += 1
    return dict(seconds=round((at[-1] - at[0] + 1) * .02, 2), pitch=round(100 * 2 ** (float(np.median(v)) / 12)) if len(v) > 8 else 0,
        pitch_range=round(float(np.percentile(v, 95) - np.percentile(v, 5)), 1) if len(v) > 8 else 0.0,
        energy_range=round(float(np.percentile(said, 95) - np.percentile(said, 10)), 1), pauses=int(pauses))

def flat(m, r):
    """Why a line is flat, or nothing. Whispered lines have no pitch, and very short ones have no room for a melody."""
    if r["loud"] == "whisper": return "" if m["energy_range"] >= 14 else f"whispered without life: energy {m['energy_range']} dB, at least 14"
    need = FLOOR[int(r["feeling"])] - (2 if m["seconds"] < 0.9 else 0)
    if r["person"] in DRY: need = min(need, DRY_PITCH)
    return "" if m["pitch_range"] >= need else f"FLAT: pitch moves {m['pitch_range']} half tones, feeling {r['feeling']} needs {need}"

def test_alive(top, wanted, show=True):
    names = [n for n in wanted if (top / "sounds" / n).is_file()]
    with ThreadPoolExecutor() as pool: got = {n: m for n, m in zip(names, pool.map(lambda n: alive(sound(top / "sounds" / n)), names))}
    faults = [f"{n}: cannot be measured, too short or not a sound" for n, m in got.items() if not m]; got = {n: m for n, m in got.items() if m}
    faults += [f"{n}: {why}" for n, m in got.items() if (why := flat(m, wanted[n]))]; people = {}
    for n, m in got.items(): people.setdefault(wanted[n]["person"], []).append((n, m))
    for person, own in people.items():
        loud = [m for n, m in own if wanted[n]["loud"] != "whisper" and m["pitch"]]
        if len(loud) < 5: continue
        p, e = statistics.mean(m["pitch_range"] for m in loud), statistics.mean(m["energy_range"] for m in loud); s = statistics.pstdev([12 * np.log2(m["pitch"] / 100) for m in loud])
        if show: print(f"{person}: pitch moves {p:.1f} half tones, energy {e:.1f} dB, lines differ by {s:.1f} half tones")
        least = DRY_PITCH if person in DRY else PERSON_PITCH
        if p < least: faults.append(f"{person}: the whole person is flat, {p:.1f} half tones, at least {least}")
        if e < PERSON_ENERGY: faults.append(f"{person}: the energy hardly moves, {e:.1f} dB, at least {PERSON_ENERGY}")
        if s < SPREAD and len(loud) > 9: faults.append(f"{person}: every line has the same height, {s:.1f} half tones, at least {SPREAD}: a calm line must lie lower than a warning")
    spoken = [m["pitch_range"] for n, m in got.items() if wanted[n]["loud"] != "whisper"]
    if len(spoken) > 50:
        print(f"All together: {statistics.mean(spoken):.1f} half tones (wanted {ALL_PITCH} or more)")
        if statistics.mean(spoken) < ALL_PITCH: faults.append(f"everything together: {statistics.mean(spoken):.1f} half tones, at least {ALL_PITCH}")
    with open(top / "alive.csv", "w", newline="", encoding="utf-8-sig") as f:
        w = csv.writer(f); w.writerow(["file", "person", "feeling", "seconds", "pitch", "pitch_range", "energy_range", "pauses", "flat"])
        w.writerows([n, wanted[n]["person"], wanted[n]["feeling"], *m.values(), flat(m, wanted[n])] for n, m in got.items())
    return faults

def look(path, longest):
    bad, name = [], path.name; info = json.loads(run("ffprobe", "-v", "error", "-show_streams", "-show_format", "-of", "json", str(path)).stdout or "{}")
    if not info.get("streams") or "duration" not in info["format"]: return None, [f"{name}: cannot be read as sound"], name
    s, seconds = info["streams"][0], float(info["format"]["duration"])
    if (s["codec_name"], int(s["channels"]), int(s["sample_rate"])) != ("vorbis", 1, 44100): bad.append(f"{name}: {s['codec_name']}, {s['channels']} channels, {s['sample_rate']} Hz instead of vorbis, 1, 44100")
    if seconds > float(longest) + (0 if name.startswith("v_") and float(longest) <= 1.6 else .05) or seconds < .4: bad.append(f"{name}: {seconds:.2f} s, at most {longest} s")
    said = run("ffmpeg", "-hide_banner", "-nostats", "-i", str(path), "-af", "silencedetect=n=-45dB:d=0.12,loudnorm=print_format=json", "-f", "null", "-").stderr.decode("utf-8", "replace")
    m = json.loads(re.search(r"\{[^{}]*\"input_i\"[^{}]*\}", said)[0]); lufs, peak = float(m["input_i"]), float(m["input_tp"])
    if abs(lufs + 16) > 1: bad.append(f"{name}: {lufs} LUFS instead of -16")
    if peak > -1: bad.append(f"{name}: true peak {peak} dB, has to be below -1")
    starts, ends = ([float(x) for x in re.findall(rf"silence_{w}: (-?[\d.]+)", said)] for w in ("start", "end"))
    if starts and starts[0] <= .02 and ends and ends[0] > .15: bad.append(f"{name}: {ends[0]:.2f} s of silence at the start, about 0.03 is right")
    if starts and (len(ends) < len(starts) or ends[-1] > seconds - .03) and seconds - starts[-1] > .35: bad.append(f"{name}: {seconds - starts[-1]:.2f} s of silence at the end, about 0.1 is right")
    return [name, f"{seconds:.2f}", lufs, peak], bad, hashlib.md5(sound(path).tobytes()).hexdigest()

def made(top, name):
    """Is there a real file? An empty one from an interruption does not count."""
    f = top / "sounds" / name
    return f.is_file() and f.stat().st_size > 1000

def without(top):
    """Files that cannot be made, from missing.csv: file, reason. A row without a reason does not count."""
    gaps = top / "missing.csv"
    return {r[0].strip().removesuffix(".ogg") + ".ogg" for r in csv.reader(open(gaps, encoding="utf-8-sig")) if len(r) > 1 and r[1].strip() and r[0].strip() != "file"} if gaps.is_file() else set()

def check(top, wanted):
    every = {r["file"] for r in rows()}
    given_up = without(top)
    if not (top / "sounds").is_dir(): sys.exit(f"{top / 'sounds'} is not there")
    there = {f.name: f for f in (top / "sounds").iterdir() if f.is_file()}
    faults = [f"{n}: missing" for n in wanted if n not in there and n not in given_up] + [f"{n}: not in the list, take it out" for n in there if n not in every]
    names, seen = sorted(n for n in there if n in wanted), {}
    with ThreadPoolExecutor() as pool: got = list(pool.map(lambda n: look(there[n], wanted[n]["longest"]), names))
    for n, (_, bad, print_) in zip(names, got): faults += bad + ([f"{n}: the same recording as {seen[print_]}"] if print_ in seen else []); seen.setdefault(print_, n)
    dead = test_alive(top, wanted, False); lines = [d for d in dead if ".ogg:" in d]; most = int(len(wanted) * .05)
    with open(top / "list.csv", "w", newline="", encoding="utf-8") as f: w = csv.writer(f); w.writerow(["file", "seconds", "lufs", "true_peak"]); w.writerows(g[0] for g in got if g[0])
    (top / "faults.txt").write_text("\n".join(sorted(faults) + sorted(dead)), encoding="utf-8")
    print("\n".join((sorted(faults) + sorted(dead))[:40])); print(f"{len(names)} of {len(wanted)} files, {len(faults)} faults, {len(lines)} flat lines (at most {most} may stay), {len(dead) - len(lines)} flat people" + ("" if faults or dead else ": ALL GOOD"))
    return not faults, len(lines), given_up, len(dead) - len(lines)

if __name__ == "__main__":
    anyway = "--anyway" in sys.argv; order, *rest = [a for a in sys.argv[1:] if a != "--anyway"] or [""]
    if order not in ("list", "show", "todo", "alive", "takes", "check", "pack") or (order != "list" and not rest): sys.exit(__doc__)
    found = rows(); top = Path(rest[0]) if order not in ("list", "show") else None; person = (rest[0] if order in ("list", "show") and rest else rest[1] if len(rest) > 1 else "")
    wanted = {r["file"]: r for r in found if not person or r["person"] == person}
    if not wanted: sys.exit("No such person: " + ", ".join(dict.fromkeys(r["person"] for r in found)))
    if order == "list":
        with open("lines.csv", "w", newline="", encoding="utf-8-sig") as f: w = csv.DictWriter(f, HEAD); w.writeheader(); w.writerows(wanted.values())
        print(f"lines.csv: {len(wanted)} rows")
    if order == "show":
        own, first = list(wanted.values()), max(1, int(rest[1]) if len(rest) > 1 and rest[1].isdigit() else 1); pack = own[first - 1: first + 49]
        print("Born Egyptian, Cairo today. Nobody reads. Meaning before words. (Part 0 of the file, before every pack.)")
        print("\n".join(l for l in re.search(rf"^@{re.escape(person)}\n((?:#.*\n)+)", TEXT, re.M)[1].splitlines()[:2]) + "\n")
        every = {r["file"][:-4]: r for r in found}
        def before(name):  # in the story: what another person has just said, so that this line can answer it
            stem, number = re.fullmatch(r"(.*?)(\d+)", name).groups()
            last = next((every[f"{stem}{n}"] for n in range(int(number) - 1, -1, -1) if f"{stem}{n}" in every), None) if name.startswith("m_") else None
            return f"  answers {last['person']}: {last['words']}\n" if last else ""
        for r in pack: print(f"{r['file'][:-4]}\n{before(r['file'][:-4])}  words   {r['words']}\n  say     {r['say']}\n  moment  {r['moment']}\n  feeling {r['feeling']}, to {r['to']}, {r['loud']}, {r['speed']}, hit {r['hit']}, at most {r['longest']} s\n  breath  {r['breath']}\n  play    {r['play']}")
        print(f"\n{person}: lines {first} to {first + len(pack) - 1} of {len(own)}." + (f" Next pack: check.py show {person} {first + 50}" if first + 49 < len(own) else " This was the last pack."))
    if order == "todo":
        gone = without(top)
        for p in dict.fromkeys(r["person"] for r in found):
            missing = [r["file"] for r in found if r["person"] == p and r["file"] in wanted and r["file"] not in gone and not made(top, r["file"])]
            if missing: print(f"{p}: {len(missing)} open, next {missing[0]}")
        print(f"{sum(made(top, n) for n in wanted)} of {len(wanted)} are there")
    if order == "alive": print("\n".join(test_alive(top, wanted)))
    if order == "takes":
        groups = {}
        for f in sorted((top / "takes").glob("*-*.*")): groups.setdefault(f.stem.rsplit("-", 1)[0], []).append(f)
        if not any(name + ".ogg" in wanted for name in groups): print(f"No takes found in {top / 'takes'}" + (f" for {person}" if person else "") + ": they are called FILE-1.wav, FILE-2.wav (mp3 is fine too)")
        for name, files in groups.items():
            if name + ".ogg" not in wanted: continue
            got = [(f.name, alive(sound(f))) for f in files]; got = sorted(((n, m) for n, m in got if m), key=lambda x: -((0 if wanted[name + ".ogg"]["loud"] == "whisper" else x[1]["pitch_range"]) + x[1]["energy_range"] / 3))
            for f in files:
                if f.name not in [n for n, _ in got]: print(f"{f.name}: cannot be read, make it again")
            print(name, "feeling", wanted[name + ".ogg"]["feeling"], " ; ".join(f"{n} pitch {m['pitch_range']} energy {m['energy_range']} {m['seconds']}s" + (" FLAT" if flat(m, wanted[name + ".ogg"]) else " WILD, listen for breaks" if m["pitch_range"] > 18 else "") for n, m in got))
    if order == "check": good, dead, _, people = check(top, wanted); sys.exit(0 if good and dead <= len(wanted) * .05 and not people else 1)
    if order == "pack":
        if person: sys.exit("pack takes everybody, not one person")
        good, dead, given_up, people = check(top, wanted)
        if not good and not anyway: sys.exit("Not packed: repair the faults first, or name what cannot be made in missing.csv")
        if not anyway and people: sys.exit(f"Not packed: {people} people (or everything together) are flat, see faults.txt. This is the old complaint. Make their flattest lines again (part 6). Only when six more takes did not help: name them in notes.txt and use pack FOLDER --anyway")
        if not anyway and len(given_up) > 40: sys.exit(f"Not packed: {len(given_up)} files are given up, at most 40 may be. Try another tool, or as the last way: pack FOLDER --anyway")
        if not anyway and dead > len(wanted) * .05: sys.exit(f"Not packed: {dead} flat readings. Make them again (part 6), at most {int(len(wanted) * .05)} may stay, named in notes.txt")
        if not (top / "notes.txt").is_file(): sys.exit("Not packed: notes.txt is missing")
        target = Path("tidebreak-voices-arabic.zip")
        with zipfile.ZipFile(target, "w", zipfile.ZIP_STORED) as z:
            for n in ["list.csv", "alive.csv", "faults.txt", "notes.txt", *(["missing.csv"] if given_up else []), *(f"sounds/{n}" for n in sorted(wanted) if made(top, n))]: z.write(top / n, n)
        print(f"{target} is ready: {target.stat().st_size / 1e6:.1f} MB")
