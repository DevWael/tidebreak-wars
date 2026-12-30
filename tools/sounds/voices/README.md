# The voices, in every language

The sources of `Tidebreak-Voices.md`, the one file that a sound agent gets together with the name of a language.

- `python3 build.py` in this folder writes `out/Tidebreak-Voices.md`.
- `tpl.md` is the text, `people.txt` the 42 people, `directions.txt`, `colours.txt` and `tempers.txt` say how each line is spoken.
- `langs/` has the lines, accents and notes of each language, `extra/` the last changes of lines, jokes and directions. English lines are in `narr.txt`, `ends.txt`, `cmd.txt` and `crews.txt`.
- `voices.py` is the script that goes into the file. Beside the built file it lists, measures, checks and packs the recordings of a language: `python3 voices.py check arabic FOLDER`.
- `arabic/` and `english/` are the newer way, with one file of their own for each language: people with a character, and the acting for every line.
- `game/languages/voices/*.json` has the same words for the texts under the voices.
- `later/` is the list of what is still missing or weak, `results/` what came with each pack, `gaps.py` writes the list of missing lines. `missions.py` writes the lines of the missions from `data/missions/`, with who says them and how: `later/missions.md`.
