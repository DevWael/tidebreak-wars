#!/usr/bin/env python3
"""Finds Standard Arabic in lines that must be Egyptian. python3 native.py FILE.json [...]: {"file": "words"}. Without a file: next.json and the story."""
import csv, json, re, sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
FORMAL = """سوف لقد قد نحن ليس ليست لست لسنا هذا هذه هؤلاء ذلك تلك أيها أيتها أيّها الذي التي الذين لن لم لماذا ماذا متى أين كيف الآن جدا جدًا أيضا أيضًا أريد نريد تريد انظر اذهب هيا هيّا ثم فقط سنكون سيكون يجب ينبغي حسنا حسنًا رائع
نحو لدي لدينا عندما حينما إذن كما ثلاثة ثلاث ثانية ثوان ثوانٍ اثنان مرتان لا_تقلق منذ حيث لكن إنه إنها إننا إنهم أجل نعم سنصل أحد أيّ ليتني كأن""".split()
ALLOWED = {"ثانية", "نعم", "متى", "لكن", "لم", "قد", "ثم", "كأن", "أحد"}  # Egyptian too, or another word (لمّ, قدّ)
ENDINGS = re.compile(r"[\u064b-\u064d\u064f\u0650](?=[\s.!؟،]|$)")  # endings of cases that Egyptian does not have

def faults(line):
    plain = re.sub("[\u064b-\u0652]", "", line); words = re.findall(r"[\w]+", plain)
    out = [w for w in words if w in {re.sub("[\u064b-\u0652]", "", f) for f in FORMAL} - ALLOWED]
    out += [w for w in words if re.fullmatch(r"(س[نيتأ])\w{3,}", w) and w not in ("سيادتك", "سيبها", "سيبوا", "سيبه", "سيبني", "سيبوني", "سيبهم", "سيرته", "سينما", "سيستم", "ستات", "ستين")]
    return out + [m for m in ENDINGS.findall(line) if "ًا" not in line and m != "\u0650"]

if __name__ == "__main__":
    lines = {}
    for f in sys.argv[1:] or [HERE / "next.json"]: lines |= json.loads(Path(f).read_text(encoding="utf-8"))
    if len(sys.argv) == 1:
        with open(HERE.parent / "later/missions.csv", encoding="utf-8-sig") as f: lines |= {r["file"]: r["arabic"] for r in csv.DictReader(f) if r["speaker"] != "machine-eleven"}
    bad = {n: found for n, w in lines.items() if (found := faults(w))}
    for n, found in bad.items(): print(f"{n}: {', '.join(found)} | {lines[n]}")
    print(f"{len(bad)} of {len(lines)} lines may be Standard Arabic")
