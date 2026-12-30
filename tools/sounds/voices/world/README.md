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
