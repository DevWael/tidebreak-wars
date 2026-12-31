"""Counts habits in the words of the wiki that make it sound like a machine: see docs/wiki-style.md. tools/wiki.py --check calls look()."""
import re

SHORT, SHARE, ALLOWED = 5, 7, 2  # a sentence under five words; one in seven at most; two are always free
STIFF = ["from near", "the one of", "for others", "of the enemy", "for somebody", "somebody who", "whoever", "the other side of the", "it is time to", "has never played", "a friend of", "nobody waits",
         "makes the difference", "is a gift", "make sure", "remember that", "remember to", "crucial", "devastating", "formidable", "excels", "shines", "game-changer", "at its best when", "comes into its own", "packs a punch",
         "force to be reckoned", "when it comes to", "whether you", "in short,", "worth noting", "worth its weight", "a must", "truly", "seamless", "versatile", "powerhouse", "the art of", "tells its own story", "goes a long way", "the trick is"]


def sentences(text):
    """The sentences of a text without its tables, headings, lists of links and marks."""
    out = []
    for block in text.split("\n"):
        line = block.strip()
        if not line or line[0] in "|#<!" or line.startswith("**") and line.endswith("**"):
            continue
        line = re.sub(r"^(?:[-*]|\d+\.) ", "", line)
        line = re.sub(r"\[\[([^\]|]+\|)?([^\]]+)\]\]", r"\2", line)
        line = re.sub(r"\{[^}]+\}", "9", re.sub(r"\*\*?", "", line))
        out += [s.strip(' "') for s in re.split(r"(?<=[.!?])[\"']?\s+(?=[\"'A-Z0-9])", line) if s.strip(' "')]
    return out


def look(folder):
    found, seen = [], {}
    for path in sorted(folder.glob("*.md")):
        text, name = path.read_text(encoding="utf8"), f"wiki/words/{path.name}"
        said = sentences(text)
        few = [s for s in said if len(s.split()) < SHORT]
        if len(few) > max(ALLOWED, len(said) / SHARE) and path.stem != "Questions":  # there "No." is an answer
            found.append(f"{name}: {len(few)} of {len(said)} sentences are very short: {' / '.join(few[:4])}")
        low = re.sub(r"\s+", " ", text.lower())
        found += [f"{name}: stiff: '{phrase}'" for phrase in STIFF if re.search(rf"\b{re.escape(phrase)}", low)]
        if re.search(r"\w ?[—–] ?\w| - ", re.sub(r"^\|.*$|<<.*>>", "", text, flags=re.M)):
            found.append(f"{name}: a dash between words")
        for s in {s.lower() for s in said if len(s.split()) >= 6}:
            if s in seen:
                found.append(f"{name}: the same sentence as in {seen[s]}: {s}")
            seen.setdefault(s, path.name)
    return found
