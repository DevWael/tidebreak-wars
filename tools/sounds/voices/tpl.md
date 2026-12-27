# Tidebreak Wars: all voices, in every language

You are the sound agent for a computer game. This one file has everything: what the game is, who speaks, how each person sounds, and every line in every language that is ready. You need no other document and no access to the game.

**You are given this file and the name of a language. You give back one finished zip file.** It is one job in one go:

| The request | What to make | Name of the zip |
|---|---|---|
| "Arabic" | All **922 voice files** of that language, finished and checked | `tidebreak-voices-arabic.zip` |
| Several languages | One zip for each, one language after the other | `tidebreak-voices-arabic.zip`, `tidebreak-voices-german.zip` |
| Only a group, for example "Arabic units" | Announcers (520), units (372) or commanders (30) | `tidebreak-voices-arabic-units.zip` |

Five rules stand above everything else:

1. **Do not stop and do not ask.** Nobody will answer, and nobody listens in between. You are the director and the judge yourself. When something is unclear, take the best way and write the decision into `notes.txt`.
2. **Work only on the language you are asked for.** Its lines are in part 9. When no language is named, take English.
3. **Use the lines exactly as they are written.** Translate nothing, add nothing, leave nothing out. The same words stand on the screen of the game.
4. **Never invent lines.** When the language is not in part 9, say so and name the languages that are ready.
5. **There is always a zip at the end.** The goal is all files, with all checks of part 7 passed. When some lines are really impossible (the tool refuses them, or they stay wrong after all steps of part 6), finish everything else first, name those lines in `missing.csv` and deliver the zip with the rest. **A zip with 900 good files is a success. No zip is a failure.** If your work is interrupted, go on where you stopped (part 6 says how) and do not begin again.

**How to read this file.** It is long because it holds every language. Read parts 1 to 8, and in part 9 only the chapter of your language. The other chapters are for other jobs.

**You only turn text into speech.** There is no sound to copy or to imitate. Every voice is new and is described in words.

**What the maker of the game wants, in short.** Everything below explains it:

- **All** voices of the game in the chosen language: announcers, all units, all commanders. Nothing stays in another language.
- It must feel **local**: as if the game had been made in that country, never like a translation.
- Each country speaks the chosen language **with the accent of its own mother tongue**: when a Russian speaks Arabic, one hears the Russian.
- Every line has its **mood**: calm, warning, joy, sadness, humour.
- Lines are **short**. The game talked too much before.
- The quality of a big studio production.

---

## 1. What makes this a masterpiece

Most games have voices that read words. These voices should be **people**. A player should be able to close his eyes and know: that is the old Russian lady, the sea is coming, and she is not afraid.

- **42 people, not 42 settings.** Each has an age, a home, a temper and a private joke. Know the person before you make the first line.
- **They are busy.** Nobody recites. They have a hand on a lever, an eye on the water, a cup that is getting cold. They speak because something has just happened.
- **The first word already carries the feeling.** Most lines last one or two seconds. There is no time to warm up.
- **The humour is dry.** The one who says a funny line does not know that it is funny. Never a wink, never a comic voice.
- **Every line has its own direction.** The table of the script says for each file how this person says exactly this line. Follow it. It is the difference between acting and reading.
- **Contrast.** The same announcer is warm at the start, sharp when the sea comes and quiet when a ship is lost. When all lines of a person have the same melody, they are not finished.
- **The accent is part of the person,** a sign of home, and never the joke.
- **Clear at the first hearing,** over engines, guns and music. A beautiful line that nobody understands is a bad line.

---

## 2. The game

**Tidebreak Wars** is a real-time strategy game for the computer, in the tradition of the great strategy games of the years around 2000. The player looks down on a coast from above, builds a base, earns money, makes soldiers, tanks, ships and aircraft, and fights against computer opponents. A match takes 10 to 40 minutes.

**The special idea is the sea.** Every few minutes the water rises and falls over the whole map. At **low water** the seabed is dry: tanks drive over it, and ships are stuck in the deep channels. At **high water** ships sail over the same ground, and tanks that are still there drown. So the warnings about the sea are the most important lines in the game.

**The world:** the year is 2035, in an invented history. NATO with its partners (United States, France, Germany, Pakistan, Ukraine) stands against a Soviet Union that never fell, with its allies (Russia, China, Egypt, North Korea, Iran). The player chooses one of these ten countries.

**The mood:** an adventure with colour, tension and warmth, not a report about a real war. No country is the villain. All people are invented, and every one of them has dignity.

| Word of the game | What it means |
|---|---|
| Vent | A hot spring in the seabed. Whoever holds it earns money |
| Main building | The most important building of a base |
| Unit | A group of soldiers, a tank, a ship or an aircraft |
| Engineers | Soldiers without weapons who repair and who take over enemy buildings |
| Weapon, strike | A weapon of mass destruction. Everybody gets a warning before it hits |
| Commander | How everybody addresses the player |

---

## 3. Who speaks

| Group | People | Files | Names of the files |
|---|---|---|---|
| **Announcers** | 10, one for each country | 520 | `a_<country>_<line>.ogg` |
| **Shared units** | 12 kinds of crews | 252 | `v_<crew>_<action><number>.ogg` |
| **Country units** | 10, one for each country | 120 | `v_<country>_<action><number>.ogg` |
| **Enemy commanders** | 10, one for each country | 30 | `e_<country>_<event>0.ogg` |
| **Together** | **42** | **922** | |

The countries in file names: `usa`, `france`, `germany`, `pakistan`, `ukraine`, `russia`, `china`, `egypt`, `north-korea`, `iran`. The names of the files are the same in every language. The last sign is a number, never a letter.

**The announcer** is called Harbour Control: the voice in the control room of the player's own harbour. In a match the player hears only the one of his own country. Two to five words, once, while he is busy with a hundred other things. Some lines come ten times in a match, so they must be plain and never dramatic.

**The units** answer when the player clicks them. They are the humour and the heart of the game. There are five actions:

| Action | When it is heard | How it is said |
|---|---|---|
| `select` | The player clicks the unit | Awake, in character, a little curious: "Yes, what is it?" |
| `move` | It was sent somewhere | On the way already, with the body in motion |
| `attack` | It was sent to fight | Full energy and quick, never hateful |
| `ability` | It uses its special trick | Concentrated and proud |
| `retreat` | It was called back | In a hurry, with humour, never in panic |

A player hears each line dozens of times in a week. So say it fresh and light: a line that is played too big gets annoying the third time.

Shared crews may name their own trade: a tank crew speaks of the engine, a pilot of the sky. Country units never do, because soldiers, tanks, ships and aircraft of that country all use the same voice.

**The enemy commander** speaks to the player, who is his opponent: one greeting at the start, one sentence at the end. These are the longest lines and small scenes: strong, polite, a little theatrical. `greeting` opens the match, `defeat` means that **he himself lost**, `victory` means that **he himself won**.

---

## 4. Accents

**Every person speaks the chosen language with the accent of the mother tongue.** A Russian who speaks Arabic sounds like a Russian who speaks Arabic. A German who speaks English sounds German. This is wished for, and it should be **clearly heard**.

- **How strong:** on a scale from 0 (native) to 10 (hard to understand), aim at **6 for announcers and commanders** and **7 for country units**. The script writes the number into every instruction. After one sentence a listener should be able to name the country. In earlier work the accents were too weak, and some people sounded British or American. That is the most common mistake, so check it on purpose.
- **Only the sound changes.** Words and grammar stay exactly as written. No dropped words, no broken language.
- **Whose own language it is, speaks natively.** In English that is the United States, in German Germany, in Arabic Egypt (which there speaks its own dialect: its lines are written in Egyptian). In Spanish, Portuguese, Turkish and Japanese nobody is native except the shared units of NATO. The accents in part 9 say it for each language, and they decide when something here is different.
- **Shared units of NATO** (`tank`, `hover`, `ship`, `infantry`, `engineer`, `pilot`, `drone`, `sub`): no accent, the clean standard form of the language. They belong to many countries.
- **Shared units of the Soviet Union** (`redfoot`, `redtank`, `redboat`, `redpilot`): a light Russian accent, about 4. In Russian they are native.
- **Respect:** an accent is a melody from home, never a caricature. No silly voice, no fake words of another language, nothing slow or stupid.
- **When accent and clarity are in conflict,** keep the melody and the rhythm of the accent and make the difficult sound clearer.

**How to get an accent out of a speech tool,** in this order:

1. Look for a voice that is native in the *mother tongue* and can speak many languages (a Russian voice for Russia), and let it speak the target language. This gives the most honest accent.
2. If there is none, describe the accent with the exact sounds from part 9, not only with its name. "Rolls every r, the h is a rough kh" works better than "Russian accent".
3. If it is still weak, write the words for the tool in the way they should sound (for example "ze sea" for "the sea" in English), as a help for the tool only. Change one or two sounds in a word, not all. The notes of some languages have a list for this. Then check with speech recognition that the real words are still understood. In languages with signs for whole words (Chinese, Japanese) use steps 1 and 2.

---

## 5. The people

Each text is ready for your speech tool. It describes the person. The accent for the chosen language is in part 9, and the script in part 8 puts both together.

"Hz" is the usual pitch, 15% more or less is fine. An announcer, a commander and a unit of the same country are three different people: never use one voice for two of them.

@@PEOPLE@@

---

## 6. How to work

### The tool

Choose it before anything else, because no later work repairs a wrong one. It needs all of this:

- It speaks the chosen language really well. Make one line of a shared NATO unit and judge it as a native speaker would. For Arabic it must speak Standard Arabic with all marks *and* have an Egyptian voice (often called `ar-EG`).
- It gives the same voice every time, from a saved voice, a number (seed) or a voice identity.
- It can follow a direction such as "tired and warm", or react to a sample or a setting for the feeling.
- You may use its results in a game that could be sold.

You may take two tools, for example one for the accents and one for the native people. One person always stays with one tool.

**When a mother tongue has fewer voices than people** (Iran needs two women and a man, Egypt two men and a woman): give the native voice to the announcer first, then to the commander, then to the unit. For the others take a second tool. If there is none, take a voice of a related language with the right age and pitch, and write its words for the tool with the sounds of part 9. Moving one voice by two half tones does not make a second person.

| Your tool can | How to cast | How to direct |
|---|---|---|
| **Make a voice from a description** (voice design) | Give it `person_text` and `language_and_accent` from the cast table | Put `direction` into the field for style or instruction |
| **Choose from a library of voices** | Look for the mother tongue, the age, man or woman and the pitch. Let that voice speak the chosen language. Move the pitch a little (at most 2 half tones) if it is needed | Settings for style and speed, a different sample of the same voice for calm and for loud, or tags such as `[warmly]` if this tool really hides them |
| **Only speak, without any direction** | As above | Speed from the direction, punctuation for the tool only ("!" for energy, "..." for a pause), and more takes to choose from |

**Never put a direction into the field for the spoken words,** unless the tool has tags for it. Otherwise it is read aloud. The words come from the column `words`. What the tool gets may differ from it only by the help that part 4 and the notes of the language name: marks for vowels, a spelling for the accent, a sign for a pause. Keep this in `spelling.csv` (file, text for the tool), and always compare the result with `words`.

**For voice design leave out what a person is *not*.** Many tools make exactly what is named, even after "never". So the table keeps those sentences apart, in the column `never`. Use that column only to judge the result.

The tables are UTF-8 with a signature. In Python open them with `encoding="utf-8-sig"`, or the first column is not found.

### The order of work

Write a small program of your own that reads the table and calls the tool. Nothing is typed or copied by hand. **Do not print the whole table:** 922 rows would fill your memory. Look at one person at a time.

| Step | What to do | Finished when |
|---|---|---|
| 1. Read | Parts 1 to 8 and the chapter of your language in part 9, to the end | |
| 2. Tables | If this file is not on your disk, save it first, complete and unchanged, as `Tidebreak-Voices.md`, and beside it the script of part 8. Then `list` and `cast` | 922 rows, 42 rows |
| 3. Cast | Three candidates for each person, each with one calm and one urgent line. Choose the one that sounds most like a real human being with that story, not the most beautiful one. Write tool, voice, settings and seed into `cast.json` at once. When a voice for this person exists from another language, use it again: the old Russian lady is the same old lady everywhere | 42 fixed voices |
| 4. Compare | The same line of all ten announcers side by side, then one `select` of each crew, then the ten greetings. Whoever can be mistaken for somebody else is cast again | No two alike |
| 5. Ten lines | Part 9 names ten lines that show early whether accents, warnings and jokes work. Make them, judge them as hard as a stranger would, correct the voices | These ten are excellent |
| 6. All lines | Person by person: announcers first, then units, then commanders. At least two takes of each line, at least four of the great moments (below) | `todo` shows nothing open |
| 7. Test | Part 7, once after each person and once with everything together | `ALL GOOD` and every test passed |
| 8. Pack | Write `notes.txt`, then `pack` | One zip |

The ten lines are only for you. Do not send them and do not wait.

**Save your state all the time.** Keep every take as `takes/<file>-<number>.wav`, put the chosen and finished one into `FOLDER/sounds/`, and write one line for each finished file into `progress.csv` (file, person, take, result of the test). After an interruption read `cast.json`, run `todo`, and go on with the first open file. Files that are there and passed are not made again.

**When something fails:**

- **Speech is distorted, or words are missing.** This nearly always comes from too much instruction for a short line. Go down one step at a time until it is clean: (1) leave out the special spelling, (2) give only the voice and a direction of at most eight words, (3) lower the strength of the accent to 3, (4) speak the line without the accent instruction, with a voice whose mother tongue gives a little colour by itself. The right words come first, then the person, then the accent.
- A line is wrong three times: change the settings, then try it inside a longer sentence of the same voice and cut it out cleanly.
- A person stays wrong after three castings: change the tool for this **whole** person, and make all of their lines there.
- **The tool refuses to make or to save a voice,** because its filter misunderstands a description: this is a game with invented people, and a voice needs no story of battles. Describe only man or woman, age, pitch, tone, pace and temper, without a name, a rank or a weapon, and use a calm sample text such as the `welcome0` line. If it is refused again, respect that and take a ready voice from the library that fits, or the second tool. Write it into `notes.txt` and go on with the next person. **One refused voice never ends the job.**
- The tool refuses a line, or has a limit: wait and try again, then use the second tool for that person. Never change the words. If no tool wants to say it, go on, and write the file and the exact answer of the tool into `missing.csv` (two columns: file, reason).
- **A line is longer than allowed:** first shorten the pauses inside it to 0.15 s, then make it again a little faster, then speed up the finished file with the ffmpeg filter `atempo`, at most 1.10. Never cut a word.
- A command of yours needs very long: let it run in the background, or person by person.
- Time or money gets short: fewer takes for `select` and `move`, never fewer files and never fewer tests of the words. Say so in `notes.txt`.

**Record in small groups,** never a whole person in one recording: one action of a unit (two to five lines), or at most eight lines of an announcer with the same mood, with a clear pause between the lines. Long recordings lose the acting, run lines into each other, and one problem costs all of them.

A very short line can fail alone. Then make it inside a longer sentence and cut it out. When a tool makes one long recording, cut it into single files and check that no word is damaged.

### How to direct

- **Read the direction as an actor would.** It says what the person wants or feels, not how to form the sound. "Offended, he takes it personally" is a man, "voice 10% lower" is not.
- **The answers of one action are different moments,** not copies. In the table the first half of a direction is the person in this action, and after "Here:" comes what happens in exactly this line. They follow each other in a match, so they must not sound alike.
- **Dry jokes** ("Engine's warm. Coffee isn't."): say the first part seriously, stop for about a quarter of a second, and let the last part fall, flatter and lower. Never stress the funny word. The table marks these lines with "Dry joke". All other lines with two sentences flow on without this.
- **Warnings about the sea** ("The sea returns! High water in ten seconds!"): the first half is the news, the second says how much time is left or what to do. The second half is faster and firmer, and the number is very clear. When a language has only one sentence, say it in one breath.
- **Choose the best take** in this order: right words, clear, alive, accent, mood. When you cannot hear: first the take that both recognisers understand, then the one nearest to its person in the speaker model, then the one whose speed and movement of the pitch fit the direction best.

**The great moments.** These files are heard at the peak of a match. Give them the most takes and the most care:

| File | What it needs |
|---|---|
| `welcome0` | The first voice of the match. Somebody is glad that you are here, and has been awake since four |
| `flood_soon0`, `ebb_soon0` | A hand on your shoulder. The danger is real, the voice already knows the way out |
| `strike0` | The only moment when all routine is gone. Lower and faster, not louder |
| `unit_lost0` | One breath of regret, then back to work. It comes often, so it stays small |
| `victory0` | Ten hours of tension fall away. Let it come from the belly, each in the way of the country and the person |
| `defeat0` | Quiet, upright, thankful. The player should want to try again |
| First `select` of each crew | The handshake: after this second the player knows who sits in there |
| `greeting0` of the commanders | An opponent who looks forward to you. Polite on top, a blade below |
| `defeat0` and `victory0` of the commanders | The end of a small play. A pause before the last three words is allowed |

---

## 7. Rules, format and checks

**Rules**

- Dry and clean: no radio effect, no echo, no room, no noise, no music, no beep. The game adds its own effects.
- No added breaths, "uh", laughs or words. A smile may be heard inside the voice.
- Warnings are firm and quick, never screamed.
- No imitation of a real person, living or dead, and nothing copied from another game or film. Use only voices and tools whose results may be used in a game that could be sold.

**Format**

| | |
|---|---|
| Type | OGG Vorbis, quality 5 or better, mono, 44,100 Hz |
| Loudness | -16 LUFS over the whole file, 1 LU more or less is fine |
| True peak | below -1 dBTP |
| Silence | about 0.03 s before the first sound and 0.1 s after the last. The first sound is never cut |
| Longest | Announcers 3 s (the two sea warnings 4 s, other long warnings 3.5 s, victory and defeat 4.5 s). Units 3.5 s. Commanders 7 s. The table has the exact number for each file. These are limits, not goals: shorter is nearly always better |

Cut the silence first: `silenceremove=start_periods=1:start_threshold=-45dB:start_silence=0.03,areverse,silenceremove=start_periods=1:start_threshold=-45dB:start_silence=0.1,areverse`. Then set the loudness, then make the OGG.

To reach the loudness, measure with ffmpeg `loudnorm=I=-16:TP=-1.5:print_format=json` and change the volume of the whole file by the difference with the filter `volume`. If the peak is then above -1.5 dBTP, use `alimiter=limit=0.84:attack=2:release=50:level=disabled`, measure again and correct the volume once more. This small limiter is allowed. A compressor that makes the voice pump is not. Measure the finished OGG file, not only the WAV. If you cannot process sound files, send WAV or MP3 with the same names and say so in `notes.txt`. Loudness and format can be corrected later. Words, names and voices cannot.

**Your own test, in place of a person**

Nobody listens before the zip goes into the game. So you test everything yourself, and you repair what fails without asking. Most agents cannot hear. So every test has a way that measures. Where a model that understands sound (one that takes audio and answers questions about it) or a person's ear is available to you, use that too.

| Test | How to measure it | Passed when |
|---|---|---|
| 1. Words | Turn every file back into text with speech recognition *set to that language*. Compare without signs, capital letters and vowel marks, and with numbers written as words. Where it differs, ask a second, different recogniser | One of the two gives the same words. For a strong accent, or the Egyptian dialect, a word that only is spelled differently is right. After three failures make the line again with a clearer sound. If the best one still fails, keep it and name it in `notes.txt` |
| 2. Same person | `measure` of the script for the pitch. A speaker model (such as ECAPA-TDNN or CAM++) for the voice: compare each file with the middle of all files of this person | The middle pitch is within 15% of the "Hz" in part 5, and no file stands far outside its own person: look at the lowest 3% of each person and make those again that are really different |
| 3. Different people | The same speaker model: every person against every other | Every file is nearer to its own person than to any other. Announcer, unit and commander of one country are three people |
| 4. Accent | Give an audio model three lines of each country, without the file name, and ask: "Which mother tongue has this speaker, how strong is the accent from 0 to 10, and which sounds show it?" Without such a model use a classifier for accents, or compare how a recogniser set to the *mother tongue* reacts. If you have nothing, trust only voices that are native in the mother tongue | The right language or its closest neighbour, at 4 or more. "British", "American" or "native" is a failure everywhere except for the people whom part 9 calls native |
| 5. Mood | For `welcome0`, `flood_soon0`, `strike0`, `unit_lost0` and `victory0` of each announcer, and for one `select`, `attack` and `retreat` of each unit, make one extra take of the same words with the direction "neutral, calm, no feeling". Keep it outside of `sounds`. Compare it with the finished file: length, middle pitch and movement of the pitch as in `measure`. If you have an audio model, also ask it: "What does this person feel?" | The finished file differs by at least 10% in length, or 1.5 half tones in the middle pitch, or 2 half tones in the movement, and in the way the direction asks for. If not, the person only reads: make it again |
| 6. Native ear | An audio model asked as a strict native speaker, or two recognisers without one error, on the native people and the shared NATO units | No wrong stress, no wrong vowel, no foreign melody |
| 7. Not annoying | `unit_lost0`, `attacked0` and three `select` lines of each person: length and loudness against the others | Not longer and not more dramatic than the neighbours |
| 8. Technique | The script: `check` and one question that it cannot answer, to an audio model: "Is there an echo, a room, or the sound of a telephone or radio?" Without such a model compare each file with the others of its person | It says `ALL GOOD`. A tail that fades slowly after the last word, or far less sound above 4 kHz than the others, means make it again |

Write in `notes.txt` for each test **what was measured, and with what**, what was judged by a model, and what could not be tested. Never write that you listened if you did not.

Repair in this order: wrong words, unclear words, wrong person, weak accent, flat mood, technique. Test every repaired file again from the beginning. Go through the whole table twice: after each person, and at the end with all files together. Stop when a second full round finds nothing new, or when a file did not get better in five new takes: then the best one stays and is named in the notes.

**What went wrong in earlier work.** Look for these on purpose:

- The accents were too weak, and several people sounded British or American.
- The announcers of Germany and Russia sounded alike. One is a clear, level voice of 50, the other a very low, slow, dark one of 62.
- All lines of a person had the same melody, whatever happened.
- The voice of Commander Hatem was too high in his greeting and his victory. He is a baritone in every line.
- Very short lines lost their first or last sound: "Vent lost!" was heard as "Went lost", and "Ship aground!" as "Shipper ground". The first and the last sound of every short line must be clear.
- Some lines of one person had another tone than the rest, above all the first lines that were made. When the voice is fixed, make the early lines again.

**What to give back:** one zip with the name from the first table, once, when everything is finished.

```
sounds/          all files in one folder, with exactly the names from the list
list.csv         made by the script
SHA256SUMS.txt   made by the script
missing.csv      only when there are gaps: file, reason
notes.txt        one page in simple English, written by you
```

`notes.txt` begins with the result of your own test: the eight tests, passed or not, and how many files you made again. Then it says which tool and which voice or settings each person has, under which terms the results may be used, what you decided yourself, and which lines are not perfect. If a line could not be made well, send the best version and name it. Leave a file out only when it cannot be made at all, and then name it in `missing.csv` with the reason.

---

## 8. The script

Save this as `voices.py` beside this file. It reads the lines from this file, so nothing has to be typed. It needs Python 3.9 or newer and ffmpeg; only `measure` also needs numpy.

| Command | What it does |
|---|---|
| `python3 voices.py list arabic` | Writes `arabic.csv`: every file with person, words, direction, longest time, text of the person, what the person never is, language and accent, and one complete instruction for tools that take everything in one field. **Use this table for the work** |
| `python3 voices.py cast arabic` | Writes `arabic-cast.csv`: the 42 people, one row each |
| `python3 voices.py todo arabic FOLDER` | What is still missing in `FOLDER/sounds`, person by person |
| `python3 voices.py measure arabic FOLDER` | Pitch, movement of the pitch and speed of every file (`measure.csv`), who sounds unlike himself or far from the wanted pitch, and where words may be missing |
| `python3 voices.py check arabic FOLDER` | Tests format, length, loudness, silence, cut sounds, noise, copies and names. Writes `list.csv`, `SHA256SUMS.txt` and `faults.txt` |
| `python3 voices.py pack arabic FOLDER` | Checks again and makes the finished zip. `notes.txt` has to be in `FOLDER`. Files that are named in `FOLDER/missing.csv` may be missing |

Put `announcers`, `units`, `commanders`, `first` (the ten lines) or one person, for example `announcer-egypt`, at the end of a command for only that part.

```python
@@SCRIPT@@
```

If you cannot run it, work by hand from the blocks. A line that begins with `a_*` is for every announcer who has no line of their own with that ending. An accent such as `egypt-unit` is for that one person, an accent such as `russia` for all three people of the country.

**Moods and meaning of the announcer lines,** in every language (`name | longest seconds | kind | mood | when it is heard | words in English`):

```moods
@@MOODS@@
```

**Tempers** of the announcers (`country | in danger | after a loss | good news | routine | our own great weapon`). The script adds the right one to the mood of every line that has no direction of its own:

```tempers
@@TEMPERS@@
```

**What happens in each unit line,** in the order of the numbers 0, 1, 2 …, separated by ` / `. Part 9 has other ones where a language says something else:

```colours
@@COLOURS@@
```

**Directions** for the great moments of the announcers, for units and for commanders, the same in every language. A direction for a unit is for all lines of that action:

```directions
@@DIRECTIONS@@
```

---

## 9. The languages

Ready: @@READY@@. That is @@COUNT@@ languages.

@@LANGS@@
