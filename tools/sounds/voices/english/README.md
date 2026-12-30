# The English voices, all anew

`Tidebreak-Voices-English.md` is the one file for the sound agent. Give it that file alone. It gives back `tidebreak-voices-english.zip`; `python3 build.py put ZIP` brings it into the game.

| File | What |
|---|---|
| `build.py` | Takes the list of lines from the game's own tables, tests every row, builds the file, puts the recordings into the game |
| `brief.md` | The text of the file around the lines |
| `people.txt` `cards.txt` | 48 people and one lighthouse: voice, accent, character, melody, habit |
| `lines/` | One row for each spoken line: words, moment, feeling, loudness, speed, the word that is hit, the acting, spare words |
| `check-changes.json` | What is other here than in `../arabic/check.py`. The script of the sound agent is made from that one, so there is no second copy |
| `guide.md` `measures.md` `round-*.md` | The rules for writers, the measures, what the judges found |
| `changed-words.csv` | file, old, new: all lines whose words are other than in the game today. `put` writes them into the game together with their recording, and only then |

## Decided

- **1,464 lines:** 520 announcers, 372 crews, 30 rivals, 542 missions. Of these, 68 belong to the missions for two; no list had them, because they were made as text only. The five lines in which Station Eleven only blinks have no voice.
- **Ten announcers with ten ways to speak.** Until now all said the same words. The fact stays in the first words, the person comes after it.
- **The crews that every country shares have homes too:** Yorkshire, London, Scotland, Ireland, Australia, Canada, southern England, Norway; and the east of Europe. All light. Before, they all had to sound like nobody from nowhere.
- **The gentle ferryman** (`unit-redboat`) is no longer a menace, and `unit-infantry` leads a walking group with a clipboard. Both lost all their lines in the Arabic round.
- **Spare words** for every line about fighting. When the agent uses them, it says so in `dialogue.csv`, and the text on the screen follows.
- **Limits from what the owner likes:** the Arabic voices were measured. The pitch inside a line moves as far as in the old English ones (10.7 half tones), but the lines of one person lie 3.1 half tones apart instead of 2.3, and they are quicker.
- The words of the missions changed little: contractions, and what a mouth stumbles over.
- Rival lines stay within 80 letters and mission lines within 15 words, because tests of the game count them.

## Good to know

- The screen where two people choose a mission shows the briefing as text only (`TogetherScreen.Story.cs`). So the eight lines `m_...two_briefing...` are recorded, but nothing plays them today. The other 60 lines for two are heard as soon as their files are there.
