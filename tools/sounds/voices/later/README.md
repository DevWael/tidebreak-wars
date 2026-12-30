# Voices: what is still to do

The first voices for six languages came on December 27, 2026. They are good enough to play with, and the owner decided to start with them and to finish them later. This folder is the list for that day.

- [missing.md](missing.md): every line that is not there yet, by language and speaker. Written by `gaps.py`.
- [weak.md](weak.md): voices that are there but should become better.
- [missions.md](missions.md): the lines of the missions, which nobody has spoken yet, and one new voice. Written by `missions.py`.
- [spies.md](spies.md): lines for the two spies and the announcer, which nobody has spoken yet.
- `../results/LANGUAGE/`: the notes and the list of gaps that came with each pack, unchanged.

## How to go on

1. **Failed lines, and blocked lines with harmless words:** record them again with the same words, in small groups. The newest `Tidebreak-Voices.md` says how.
2. **Lines about shooting that were blocked:** write milder words for them (`narr.txt`, `crews.txt`, `langs/`), and change `game/languages/voices/` with them. What is blocked again stays out. Do not look for ways around the tool's rules.
3. **One small file for all languages:** only the missing lines and the weak voices, so that each chat has little to do.
4. When a pack arrives: `python3 voices.py check LANGUAGE FOLDER`, then the files into `game/sounds/`, the lines out of `missing.csv`, and `python3 gaps.py`.

In the game, a gap is filled with another line of the same speaker in the same language, or the line stays silent and only the text is shown. This rule comes with the languages (`docs/languages.md`).

## Languages without voices

German, French, Russian, Ukrainian, Korean, Japanese and Persian.
