"""All words after LANGUAGE are optional. PART is announcers, units, commanders or first (the ten lines to try first), or one person, for example announcer-egypt.
python3 voices.py list LANGUAGE [PART]             writes LANGUAGE.csv: every file with its words and direction
python3 voices.py cast LANGUAGE                    writes LANGUAGE-cast.csv: the 42 people with accent, one row each
python3 voices.py todo LANGUAGE FOLDER [PART]      what is still missing in FOLDER/sounds, person by person
python3 voices.py measure LANGUAGE FOLDER [PART]   pitch and speed of every file, and who sounds unlike himself (needs numpy)
python3 voices.py check LANGUAGE FOLDER [PART]     tests every file, writes list.csv, SHA256SUMS.txt and faults.txt
python3 voices.py pack LANGUAGE FOLDER [PART]      check, and when all is good the finished zip.
Files that cannot be made: name them in FOLDER/missing.csv (file, reason). Then check and pack leave them out."""
import array, csv, hashlib, json, re, statistics, subprocess, sys, zipfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

COUNTRIES = "usa france germany pakistan ukraine russia china egypt north-korea iran".split()
CREWS = "tank hover ship infantry engineer pilot drone sub redfoot redtank redboat redpilot".split()
ACTIONS, PARTS = "select move attack ability retreat".split(), {"": "", "announcers": "a_", "units": "v_", "commanders": "e_", "first": ""}
KINDS = {"danger": 0, "loss": 1, "good news": 2, "routine": 3, "weapon": 4}
NAMES = {"spanish": "Latin American Spanish", "portuguese": "Brazilian Portuguese", "chinese": "Mandarin Chinese", "persian": "Persian of Iran", "arabic": "Modern Standard Arabic"}
text = next((t for t in (f.read_text(encoding="utf-8") for f in sorted(Path(__file__).resolve().parent.glob("*.md"))) if "\n```moods\n" in t), None) or sys.exit("Put this script beside Tidebreak-Voices.md")

def block(name):
    found = re.search(rf"^```{re.escape(name)}\n(.*?)^```", text, re.S | re.M)
    if not found: sys.exit(f"'{name}' is not in the file. Ready languages: " + ", ".join(re.findall(r"^```lines:(\S+)", text, re.M)))
    return [[p.strip() for p in row.split(" | ")] for row in found[1].splitlines() if row.strip()]

def split(person):
    """The person, and what he or she is not: many tools for voice design make what is named, even after "never"."""
    parts = re.split(r"(?<=[.!?]) ", person); no = [p for p in parts if re.match(r"(Never|Not|No)\b", p)]
    return " ".join(p for p in parts if p not in no), " ".join(no)

def rows(language, part=""):
    """file, person, words, direction, longest seconds, person text, what he never is, accent, complete instruction"""
    lines, accents, moods = dict(block("lines:" + language)), dict(block("accents:" + language)), {r[0]: r for r in block("moods")}
    people, directions, tempers, out = dict(block("people")), dict(block("directions")), {r[0]: r[1:] for r in block("tempers")}, []
    colours = {f"{key}{n}": c for key, all_ in block("colours") for n, c in enumerate(all_.split(" / "))} | dict(block("colours:" + language)); jokes = {r[0] for r in block("jokes:" + language)}
    def add(name, role, who, words, direction, longest, land):
        accent = accents.get(f"{land}-{role}") or accents[land]
        if not accent.startswith("None"): accent += f" Strength of the accent: {4 if land == 'soviet-shared' or accent.startswith('Light') else 7 if role == 'unit' else 6} of 10, every word clear."
        spoken = "Egyptian Arabic" if (language, land) == ("arabic", "egypt") else NAMES.get(language, language.capitalize())
        person, avoid = split(re.sub(r"^[^,.]+, a (?=man|woman)", "A ", people[f"{role}-{who}"])); accent, no = split(accent); avoid = f"{avoid} {no}".strip(); voice = f"Speaks {spoken}. Accent: {accent}"
        out.append([name + ".ogg", f"{role}-{who}", words, direction, longest, person, avoid, voice, f"{person} {voice} This line: {direction}. Close and dry, studio quality, no effects."])
    for c in COUNTRIES:
        for key, longest, kind, mood, when, *_ in moods.values(): add(f"a_{c}_{key}", "announcer", c, lines.get(f"a_{c}_{key}") or lines[f"a_*_{key}"], directions.get(f"a_{c}_{key}") or key == "ebb_soon0" and directions[f"a_{c}_flood_soon0"] or f"{when}. {mood[0].upper() + mood[1:]}. In this voice: {tempers[c][KINDS[kind]]}", longest, c)
    for who in CREWS + COUNTRIES:
        for action in ACTIONS:
            for n in range(5):
                if (name := f"v_{who}_{action}{n}") in lines: add(name, "unit", who, lines[name], f"{directions[f'v_{who}_{action}']}. Here: {colours[name]}" + (". Dry joke: the first part seriously, a very short stop, then the last part falls flatter and lower" if name in jokes else ""), "3.5", who if who in COUNTRIES else "soviet-shared" if who.startswith("red") else "nato-shared")
    for c in COUNTRIES:
        for event in ("greeting", "defeat", "victory"): add(f"e_{c}_{event}0", "commander", c, lines[f"e_{c}_{event}0"], directions[f"e_{c}_{event}0"], "7.0", c)
    if len(out) != 922: sys.exit(f"The file is damaged: {len(out)} lines instead of 922")
    first = {r[0] + ".ogg" for r in block("first:" + language)} if part == "first" else None
    return [r for r in out if (r[0] in first if first else r[1] == part if part in people else r[0].startswith(PARTS[part]))]

def table(target, head, found):
    with open(target, "w", newline="", encoding="utf-8-sig") as f: w = csv.writer(f); w.writerow(head); w.writerows(found)
    print(f"{target}: {len(found)} rows")

def run(*command): return subprocess.run(command, capture_output=True)

def look(path, longest):
    """One file: its row for list.csv, its faults, and a print of its sound that is the same for a copy."""
    name, bad = path.name, []
    info = json.loads(run("ffprobe", "-v", "error", "-show_streams", "-show_format", "-of", "json", str(path)).stdout or "{}")
    if not info.get("streams") or "duration" not in info["format"] or info["streams"][0]["codec_type"] != "audio": return None, [f"{name}: cannot be read as sound"], name
    s, seconds = info["streams"][0], float(info["format"]["duration"])
    if (s["codec_name"], int(s["channels"]), int(s["sample_rate"])) != ("vorbis", 1, 44100): bad.append(f"{name}: {s['codec_name']}, {s['channels']} channels, {s['sample_rate']} Hz instead of vorbis, 1, 44100")
    if seconds > float(longest) or seconds < 0.3: bad.append(f"{name}: {seconds:.2f} s, at most {longest} s")
    said = run("ffmpeg", "-hide_banner", "-nostats", "-i", str(path), "-af", "silencedetect=n=-45dB:d=0.12,loudnorm=print_format=json", "-f", "null", "-").stderr.decode("utf-8", "replace")
    m = json.loads(re.search(r"\{[^{}]*\"input_i\"[^{}]*\}", said)[0]); lufs, peak = float(m["input_i"]), float(m["input_tp"])
    if abs(lufs + 16) > 1: bad.append(f"{name}: {lufs} LUFS instead of -16")
    if peak > -1: bad.append(f"{name}: true peak {peak} dB, has to be below -1")
    starts, ends = ([float(x) for x in re.findall(rf"silence_{w}: (-?[\d.]+)", said)] for w in ("start", "end"))
    if starts and starts[0] <= 0.02 and ends and ends[0] > 0.15: bad.append(f"{name}: {ends[0]:.2f} s of silence at the start, about 0.03 is right")
    if starts and (len(ends) < len(starts) or ends[-1] > seconds - 0.03) and seconds - starts[-1] > 0.35: bad.append(f"{name}: {seconds - starts[-1]:.2f} s of silence at the end, about 0.1 is right")
    holes = [e - b for b, e in zip(starts, ends) if b > 0.02 and e < seconds - 0.03 and e - b > 1.3]
    if holes: bad.append(f"{name}: a hole of {holes[0]:.1f} s in the middle")
    raw = run("ffmpeg", "-v", "error", "-i", str(path), "-ac", "1", "-ar", "16000", "-f", "s16le", "-").stdout; a = array.array("h", raw)
    if len(a) > 500 and max(map(abs, a[:160])) > 330: bad.append(f"{name}: begins inside a sound, the first sound may be cut")
    if len(a) > 500 and max(map(abs, a[-320:])) > 330: bad.append(f"{name}: ends inside a sound, the last sound may be cut")
    quiet = sorted(max(map(abs, a[i:i + 320])) for i in range(0, max(len(a) - 320, 1), 320)) if len(a) > 500 else [0]
    if quiet[min(1, len(quiet) - 1)] > 330: bad.append(f"{name}: never silent, there is noise behind the voice")
    return [name, f"{seconds:.2f}", s["channels"], lufs, peak], bad, hashlib.md5(raw).hexdigest()

def check(top, wanted, every):
    there = {f.name: f for f in (top / "sounds").iterdir() if f.is_file()} if (top / "sounds").is_dir() else sys.exit(f"{top / 'sounds'} is not there")
    faults = [f"{n}: missing" for n in wanted if n not in there] + [f"{n}: not in the list, take it out" for n in there if n not in every]
    names, seen = sorted(n for n in there if n in wanted), {}
    with ThreadPoolExecutor() as pool: results = list(pool.map(lambda n: look(there[n], wanted[n][4]), names))
    for name, (_, bad, sound) in zip(names, results):
        faults += bad + ([f"{name}: the same recording as {seen[sound]}"] if sound in seen else []); seen.setdefault(sound, name)
    with open(top / "list.csv", "w", newline="", encoding="utf-8") as f: w = csv.writer(f); w.writerow(["file", "seconds", "channels", "lufs", "true_peak"]); w.writerows(r[0] for r in results if r[0])
    (top / "SHA256SUMS.txt").write_text("".join(f"{hashlib.sha256(there[n].read_bytes()).hexdigest()}  sounds/{n}\n" for n in names))
    (top / "faults.txt").write_text("\n".join(sorted(faults)) + "\n" if faults else "", encoding="utf-8")
    print("\n".join(sorted(faults)[:40]) + (f"\n... and {len(faults) - 40} more in faults.txt" if len(faults) > 40 else "")); print(f"{len(names)} of {len(wanted)} files, {len(faults)} faults" + ("" if faults else ": ALL GOOD"))
    return not faults

def measure(top, wanted):
    import numpy as np
    def one(name):
        a = np.frombuffer(run("ffmpeg", "-v", "error", "-i", str(top / "sounds" / name), "-ac", "1", "-ar", "16000", "-f", "s16le", "-").stdout, dtype=np.int16).astype(float) / 32768; pitch = []
        for i in range(0, len(a) - 1024, 320):
            w = a[i:i + 1024] - a[i:i + 1024].mean()
            if np.sqrt((w ** 2).mean()) < 0.03: continue
            r = np.correlate(w, w, "full")[1023:]; k = int(r[40:267].argmax()) + 40 # 60 to 400 Hz
            if r[k] > 0.5 * r[0]: pitch.append(16000 / k)
        pitch = [p for p in pitch if abs(12 * np.log2(p / np.median(pitch))) < 7] # without jumps to the next octave
        moves = 12 * float(np.log2(np.percentile(pitch, 90) / np.percentile(pitch, 10))) if len(pitch) > 5 else 0.0
        return name, float(np.median(pitch)) if pitch else 0.0, len(a) / 16000, moves
    with ThreadPoolExecutor() as pool: got = [g for g in pool.map(one, [n for n in wanted if (top / "sounds" / n).is_file()]) if g[2]]
    table(top / "measure.csv", ["file", "person", "pitch_hz", "pitch_moves_half_tones", "seconds", "letters_per_second"], [[n, wanted[n][1], f"{p:.0f}", f"{m:.1f}", f"{s:.2f}", f"{len(wanted[n][2]) / s:.1f}"] for n, p, s, m in got])
    for person in dict.fromkeys(wanted[n][1] for n, *_ in got):
        own = [(n, p) for n, p, *_ in got if wanted[n][1] == person and p]
        speed = {n: len(wanted[n][2]) / s for n, _, s, _ in got if wanted[n][1] == person}; usual = statistics.median(speed.values())
        odd = [n for n, v in speed.items() if len(wanted[n][2]) > 7 and not 0.5 < v / usual < 1.9]
        if odd: print(f"{person}: much faster or slower than the rest, are words missing or added? {', '.join(odd)}")
        if not own: print(f"{person}: no clear pitch (right for somebody who whispers, wrong for everybody else)"); continue
        middle, goal = statistics.median(p for _, p in own), float(re.search(r"about (\d+) Hz", wanted[own[0][0]][5])[1])
        far = [f"{n} {p:.0f}" for n, p in own if abs(12 * np.log2(p / middle)) > 5]
        print(f"{person}: {middle:.0f} Hz, wanted about {goal:.0f}" + ("" if 0.85 < middle / goal < 1.15 else "  <-- TOO FAR AWAY") + (f"; listen to or make again: {', '.join(far)}" if far else ""))

if len(sys.argv) < 3 or sys.argv[1] not in ("list", "cast", "todo", "measure", "check", "pack"): sys.exit(__doc__)
order, language, rest = sys.argv[1], sys.argv[2].lower(), sys.argv[3:]
top = Path(rest.pop(0)) if order in ("todo", "measure", "check", "pack") and rest else None
part = rest[0] if rest else ""
if part not in {**PARTS, **dict(block("people"))} or (top is None and order not in ("list", "cast")): sys.exit(__doc__)
gaps = top / "missing.csv" if top else None; given_up = {r[0].strip().removesuffix(".ogg") + ".ogg" for r in csv.reader(open(gaps, encoding="utf-8-sig")) if r} if gaps and gaps.is_file() else set()
found = rows(language, part); wanted, every = {r[0]: r for r in found}, {r[0] for r in rows(language)}
if order in ("check", "pack"): wanted = {n: r for n, r in wanted.items() if n not in given_up or (top / "sounds" / n).is_file()}
if order == "list": table(language + (f"-{part}" if part else "") + ".csv", ["file", "person", "words", "direction", "longest_seconds", "person_text", "never", "language_and_accent", "complete_instruction"], found)
if order == "cast": table(language + "-cast.csv", ["person", "person_text", "never", "language_and_accent", "files"], [[p, *next(r[5:8] for r in found if r[1] == p), sum(r[1] == p for r in found)] for p in dict.fromkeys(r[1] for r in found)])
if order == "todo":
    for p in dict.fromkeys(r[1] for r in found):
        open_ = [r[0] for r in found if r[1] == p and not (top / "sounds" / r[0]).is_file()]
        if open_: print(f"{p}: {len(open_)} open, next {open_[0]}")
    print(f"{sum((top / 'sounds' / n).is_file() for n in wanted)} of {len(wanted)} files are there")
if order == "measure": measure(top, wanted)
if order == "check": sys.exit(0 if check(top, wanted, every) else 1)
if order == "pack":
    if not check(top, wanted, every): sys.exit("Not packed: repair the faults first, or name what cannot be made in missing.csv")
    if not (top / "notes.txt").is_file(): sys.exit("Not packed: notes.txt is missing")
    target = Path(f"tidebreak-voices-{language}" + (f"-{part}" if part else "") + ".zip")
    with zipfile.ZipFile(target, "w", zipfile.ZIP_STORED) as z:
        for n in ["list.csv", "SHA256SUMS.txt", "notes.txt", *(["missing.csv"] if given_up else []), *(f"sounds/{n}" for n in sorted(wanted))]: z.write(top / n, n)
    print(f"{target} is ready: {target.stat().st_size / 1e6:.1f} MB")
