# One machine for the voices of every other language

`python3 build.py LANGUAGE` writes `../LANGUAGE/Tidebreak-Voices-Language.md`, the one file for the sound agent. It gives back `tidebreak-voices-LANGUAGE.zip`; `python3 ../put.py ZIP` brings that into the game (also for English and Arabic).

| File | What |
|---|---|
| `build.py` | Tests the lines and builds the file. It takes moment, feeling, listener, loudness, speed, characters and script from `../english/` |
| `brief.md` | The text around the lines, with places for what is other in each language |
| `languages.json` | Speeds, limits, first words of the two sea warnings, words that need milder ones beside them |
| `guide.md` | How a line is written |
| `../LANGUAGE/language.md` `accents.txt` `lines/` | What is own: how it is spoken, who sounds how, every line |
| `../LANGUAGE/changed-words.csv` | file, old, new. `put` writes these into the game together with the recording, and only then |
`sample.py LANGUAGE ROUND FOLDER` draws the lines that fresh judges get.

## How the file itself was tested

A judge played the sound agent twice and worked through the whole file without help. The second time (Portuguese, with a full set of 1,464 made-up sounds): clear 93, no contradictions 90, not refused 88, technically right 84; `check` and `pack` got through in under two minutes. What was found is repaired, for English too, and tried once more with a small set, but not judged again:

- the limiter of the text broke the script's own test for peaks;
- three of four lines of a small person could vanish unseen;
- a blank in the first row of a table stopped the script; `--anyway` did not always give a zip;
- `pack` looks for `notes.txt` and `heard.csv` first, not after two minutes;
- milder words for targets, helped units and buildings that somebody switched off.

Nobody has tried it with a real speech tool.
