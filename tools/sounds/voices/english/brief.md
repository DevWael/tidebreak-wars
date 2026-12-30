# Tidebreak Wars: the English voices

You are the sound agent for a computer game. You turn text into speech. This one file has everything: the world, the people, every line, how to say it, and a script that tests your work. You need no other document. You know nothing about the game yet, and that is fine.

**You give back one zip, `tidebreak-voices-english.zip`, with @@COUNT@@ sound files.** You work in one go. Nobody answers questions, and nobody listens before you are done.

**This file is very long. Never load it whole.** Read parts 0 to 5 once (up to the heading "6. All lines"). The script needs Python 3.9 or newer, ffmpeg and numpy. Take it out with this command, and let it hand you the lines in packs:

```
python3 -c "import re;t=open('Tidebreak-Voices-English.md',encoding='utf-8').read();open('check.py','w',encoding='utf-8').write(re.search(r'^\`\`\`python\n(.*?)^\`\`\`',t,re.S|re.M)[1])"
python3 check.py list                       # all lines as a table: lines.csv
python3 check.py show announcer-egypt 1     # the person, the card, and lines 1 to 50
```

**Why this job exists.** The game has English voices already. They are clean, correct and dull: read, not lived. For another language the voices were made anew with directions like the ones below, and the owner confirmed that they have feeling now. We measured the difference. It was not a bigger melody inside each line. **The people changed from line to line** (high, low, close, loud, slow, quick), and they spoke at the speed of real talk.

> **RULE ONE. A line that is only read is a mistake,** also when every word is right. Play the moment. Rather a take that is a little rough and alive than one that is clean and flat.
>
> **RULE TWO. Every line of a person has another melody than the line before.** Same person, same voice, another height, speed and loudness.
>
> **RULE THREE. Everybody is a real person who speaks English well.** One hears a little where he comes from, and nobody laughs about it. Never a comic accent, never broken English.
>
> **RULE FOUR. Nobody may be missing.** Last time the tool refused all lines of four people. Part 5 says what to do: small packs, short mild instructions, single lines, the spare words, a second tool.

And four small ones:

1. **Do not stop and do not ask.** When something is unclear, take the best way and write it into `notes.txt`.
2. **Say the words exactly as they are written.** Add none. A breath, a short laugh or a sigh only where `play` asks for it. The only other words you may use are those in `spare`, and only after a refusal.
3. **Never invent lines and never change file names.**
4. **There is always a zip at the end** (`pack FOLDER --anyway` when nothing else helps; only `notes.txt` must be there).

---

## 0. The card for your wall

Read it before each person and after every 50 lines.

1. **Who?** What does this person want, fear, laugh about? How does he breathe?
2. **What has just happened, and what does he want from whom?** `moment` and `to`. Say it to yourself in one short sentence before you make a sound.
3. **How strong?** `feeling` 1 to 5. One word is hit. `play` is one movement of the voice, not a row of effects.
4. **Other than the line before:** another start, height, speed.
5. **Refuse a take** that is flat, too slow, too clean, sounds like the line before, like an advertisement, a newsreader or a telephone menu, or has another accent than the person.
6. **After every 50 lines stop.** Take five by chance and ask: *Does somebody live here, or does somebody read? Would I know who it is with my eyes shut?* What fails is made again. Write it into `progress.csv`.

---

## 1. The world in ten lines

1. A strategy game with humour: the player looks down on a coast, builds a base and leads vehicles, ships, aircraft and people on foot.
2. **The sea is the hero.** Every few minutes the water leaves and vehicles drive over the seabed. Then it comes back, and whoever is still down there is lost.
3. So two lines matter most: `flood_soon` ("Water...", up to **high ground**!) and `ebb_soon` ("The sea...", ships to **deep water**!). The first begins with **Water** and mostly climbs, the second begins with **The sea** and falls. (The announcers of the USA and Russia go lower with every danger: with them only the first word tells.) By the first word one knows which.
4. A ship that is **aground** (uh-GROUND) sits on the sand.
5. A **vent** (rhymes with "sent") is a hot spring in the seabed that earns money. Everybody wants it.
6. The **weapon** is the big thing that each side can build once. When a **strike** is on its way, the player has 11 to 15 seconds to leave the **red** circle.
7. "Power" in `low_power` is electricity.
8. The voices answer the player all evening. What he hears often (feeling 1 and 2) is fresh and light. The big show belongs to the few lines with feeling 5.
9. It is an adventure with warmth, like a good family film with ships. Nobody hates anybody. All people are invented, and every one has dignity, also when he is funny.
10. The game adds radio, wind and noise itself. You deliver dry, close voices.

---

## 2. Who speaks

| Group | Files | Names | When one hears them |
|---|---|---|---|
| Announcers, the voice of the harbour: one for each country that the player can choose | @@ANNOUNCERS@@ | `a_COUNTRY_LINE` | Something has happened. One of them all evening, so each must be good company |
| Crews | @@CREWS@@ | `v_CREW_ACTION` | The player clicks (`select`), sends (`move`), lets them start (`attack`), uses their trick (`ability`), calls them back (`retreat`). One answer in ten seconds at most |
| Rivals | @@RIVALS@@ | `e_COUNTRY_EVENT` | At the start of a match and when all is over |
| Story | @@MISSIONS@@ | `m_MISSION_EVENT` | People who like each other talk while he plays. Each line answers the one before it |

`# name | voice | accent | who`. "Hz" is the usual middle of the pitch, 15% more or less is fine.

```people
@@PEOPLE@@
```

In front of the lines of each person in part 6 stand his melody and his **card**: what he wants and fears, how he sounds when he is happy, angry, afraid, how he laughs, and his habit. `check.py show` prints them. Not each habit in each line.

### How to cast

For each person make three candidates. Each says one calm line, one strong line and one funny line of that person. Refuse a voice that has the same melody in all three. Of the rest take the one that you would know again after one word. Write tool, voice, settings and seed into `cast.json`. **Tool and voice never change for that person;** stability, speed and seed may.

One entry: `{"unit-tank": {"tool": "...", "voice": "...", "settings": {"stability": 0.4, "speed": 1.0}, "seed": 7}}`.

- **No two announcers share a voice,** no two rivals, and no two people who talk with each other in the story. The last way when there are not enough voices: one voice for two people of different groups, clearly different in height and speed. Write it into `notes.txt`.
- **The accent is light.** Choose a voice that has it by nature. When you must ask for it: "speaks fluent English with a light French accent". Test: a child understands every word at once, and a listener can still guess where the person comes from. **Too much is worse than too little.** Never write words in a funny spelling to get an accent.
- The announcer, the crew and the rival of the USA are Americans. The crews `tank`, `hover`, `ship`, `infantry`, `engineer`, `pilot`, `drone` and `sub` have the colours of the list, light.
- **Low people must be low. Lively does not mean higher.** We measured the lively voices of the other language: feeling had pushed nearly everybody up, the bass of `unit-redtank` from 78 to 193 Hz, the calm uncle `announcer-usa` from 95 to 189. So everybody came near to everybody. Choose voices that are low by nature, and let feeling go into length, weight, breath and speed as well. The middle of a person has to stay within a third of his Hz (`check.py alive` tests it).
- Station Ten is played by an adult.

---

## 3. How to direct

### The row

Part 6 has one row for each file, twelve parts between ` | `:

`file | words | say | moment | feeling | to | loud | speed | hit | spare | longest | play`

| Part | What it is |
|---|---|
| words | What stands on the screen. Compare your result with this |
| say | **Give this to the tool.** `=` means: the same as `words` |
| moment | A little scene for the mood: what has just happened to this person, and what he wants. Crews often get a picture (a bus stop, a match) that is not in the game: it is only there so that you feel it. "You" is the player with the crews, the rivals and in the story; in the scenes of the announcers it can also be you, the actor. **It is for you, not for the tool** |
| feeling | 1 calm, 2 warm or amused, 3 clear feeling, 4 strong, 5 everything |
| to | Who listens |
| loud | whisper, low, normal, loud, shout. A shout is a real shout into the wind, brought to level afterwards |
| speed | slow, normal, quick, rush |
| hit | The word that gets the weight: longer and stronger, higher or lower. `play` says how, and which one when the word is there twice |
| spare | Milder words for the same moment. **Only when the tool has refused the line.** `-` means that there are none |
| longest | Seconds of the finished file, with the 0.13 s of silence around it. Never more. Shorter is nearly always better |
| play | **The acting.** Before each piece of the words stands in square brackets what the voice does on it. What is in brackets is never spoken |

### From a row to an instruction

Take the file `v_tank_select1`: *"Engine's warm. Coffee isn't."*, feeling 2, normal, hit "Coffee".

> Deep, rough man of 45, light northern English accent. Grumbling, half amused. First sentence warm and proud, then a drop: "Coffee" low and long. Normal speed.

**One to three short sentences: voice, mood, path of the melody, speed.** That is all a tool can use, and all it should get. Take voice and accent from the list in part 2, mood and path from `play`, `loud` and `speed`.

### How to use `play`

1. Read it as one movement before the first take. Where does the line start, where is the summit, where does it turn, how does it end?
2. **The tool hides directions in brackets** (try one line with speech recognition)? Then take 1 has one tag for the whole line, take 2 the two most important directions in their places, in words that the tool knows (`[whispers]`, `[sighs]`, `[laughs softly]`, `[shouting]`), take 3 all of them, only for lines over three seconds.
3. **It has a field for style?** One sentence of the whole path, as above.
4. **Neither?** Shape the text for the tool: "..." where the voice turns, "!" on the summit, speed and stability changed.
5. **A bracket is never a pause.** Only "..." and the end of a sentence are one. In lines under three seconds let the voice run through.
6. Check it against the take: is there something to hear on the hit word and on the turn? The rest is colour.
7. **Noises of things are never made:** no cup, no paper, no door. `play` often has a picture beside the voice. Send only what is for the voice, never objects, gestures or children: a tool plays them or says them. "leans over the map, low" becomes "closer and lower"; "arm across the door, polite" becomes "firm, polite, on one height"; "tossed back while walking off" becomes "light, quick, falling"; "cartwheel in the voice" becomes "up, down and up again, very fast"; "roars, stamping on the table" becomes "roaring, short hard beats"; "wipes the glass, on small" becomes "calm, weight on small".

### What the feelings mean in the voice

| Feeling | Pitch from the lowest to the highest | Sounds like |
|---|---|---|
| 1 | at least 5 half tones | At work, awake, a cup in the hand |
| 2 | at least 6 | One hears a smile, a sigh, an eyebrow |
| 3 | at least 7 | He leans forward. It matters |
| 4 | at least 8.5 | Alarm, triumph, real annoyance |
| 5 | at least 10 | The peak of the evening |
| Dry people | never more than 7.5 needed | Longer, closer, a stop; not higher |

**These are the least for a single line. Aim four half tones above them,** because each person needs 9 on average (dry people 7.5) and everything together 10.5. The voices that the owner likes move **10.7** on average, and the lines of one person lie **3.1** half tones apart, so a calm line lies clearly lower than a warning. Dry people: the announcer, the crew and the commander of Russia, the commander of North Korea, `unit-drone`, `unit-redtank`, `unit-redboat`, Station Nine and Eleven.

### What each kind of line needs

| Lines | What is happening | What the voice has to do |
|---|---|---|
| `flood_soon` `ebb_soon` `strike`, all `..._risk` | A siren howls, he looks somewhere else and has 5 to 15 seconds | Full speed from the first sound, in one breath. The first word is a hand on his arm. Clearest: the danger, the order, the place, the number. (`announcer-russia` does not shout: close, hard, no run-up) |
| `attacked` `base_attacked` `hq_danger` `capturing` `vent_threat` `air_raid` `submarine` `hacked` | It happens where he does not look | A pull at the sleeve. One hears a ladder: a unit, the base, the main building. Make these three of a person one after the other and compare |
| `..._lost` `bridge_down` `tank_drowned` `ice_broken` `sea_stopped` | Too late already | One breath, then on. No funeral. Only `command_lost` may stop the heart |
| `ready` `sold` `bad_place` `no_money` and the like | He builds and has a plan in his head | Light, over the shoulder. The tenth time must not hurt. Only `low_power` matters |
| `welcome` `winning` `losing` `victory` `defeat` | Once in a match | Here is room. Victory is the peak of the evening, defeat an arm around the shoulder |
| Crews | He has clicked and already looks at the next thing | One second, and one knows who it is. **When `longest` is 1.6, the file must not be longer than 1.6 s:** the game plays longer ones only every fourth time |
| `v_..._attack` | Off to work | Energy that goes forward, also in quiet people. Joy, never hate |
| `v_..._ability`, `v_..._retreat` | The own trick; back home | Pride. Relief or grumbling, quick, no shame |
| Rivals | Start, and all is over | No hurry. A person one wants to beat and likes at once |
| Story, `briefing` | He looks at a picture and reads along | Talk between people. Each line answers the one before it |
| Story, everything else | While he plays; the last scenes when the game is quiet | Orders at once and clear. In the summits rather too little than too much: a stop, a small voice, one word |

In the story `check.py show` prints the line that is heard before. Numbers in file names may jump.

### Ways of speaking

- **Funny lines** are said in full earnest. The one who speaks does not know that it is funny. Before the turn a tiny stop, then the last part falls: lower, drier, a little faster. Never laugh about your own joke.
- **Returning phrases** ("Coffee's on.", "I have seen worse.", "Officially.", "Did I do well?") have been said for thirty years: thrown away, no wink.
- **"Shh", "Zzz", "Ahem"** and the like are sounds, not letters: make the sound.
- **Whispered lines** (`unit-sub`, much of `unit-redboat`) stay close and still have a melody: some words are longer, some almost vanish.
- **Talk like people talk:** "I have been" may run together, small words are light, ends of words that matter ("lost", "sold", "built", "vent") are clear.
- **Names:** Hatem HAH-tem, Loretta, Gleb, Henning Brinkwerth BRINK-vairt, Stepovenko ste-po-VEN-ko, Ryu ree-YOO in one beat, Golnar gol-NAHR, Teta Anisa TEH-ta ah-NEE-sa, Rayes RAH-yes, Karima ka-REE-ma, Sesame SEH-sa-mee.

---

## 4. The work, step by step

Which program is best changes every month, so **read the maker's page of today first.** What it needs: many different English voices, a way to give feeling, the same voice every time, and results that may be used in a game that is sold. Try two with one warning, one joke and one whisper. Where to begin (from documents, not from listening): ElevenLabs v4 or v3 (stability 0.3 to 0.5, one or two tags before the words), Google Gemini speech or OpenAI speech (a field for style: one to three short sentences). In general: **stability down, expression up.**

| Step | What | Done when |
|---|---|---|
| 1 | Save this file as `Tidebreak-Voices-English.md`, take out the script, `python3 check.py list` | `lines.csv` has @@COUNT@@ rows |
| 2 | Cast all @@PERSONS@@ people, part 2 | `cast.json` is complete |
| 3 | Make these first and judge them as if you hated us: @@FIRST@@ | None of them is a reading, nobody was refused |
| 4 | Everything, person by person: `check.py show PERSON FIRST_LINE`. **3 takes for each line, 5 for feeling 4, 8 for feeling 5.** Change the direction, the stability or the speed between them, not only the seed. `check.py takes FOLDER PERSON`, choose, finish, `progress.csv`, part 0 | `check.py todo FOLDER` shows nothing |
| 5 | After each person `check.py alive FOLDER PERSON`. Make again what is FLAT, and the lines it names when a person has one height only | At most 5 of 100 stay flat, named in `notes.txt` |
| 6 | Write down with speech recognition what each file says (`heard.csv`: file,text), `check.py heard FOLDER`. Listen again to every difference. Numbers written as digits are no fault | Only other spellings are left. `pack` wants a row for every file. No speech recogniser? Never invent rows: say so in `notes.txt` and use `--anyway` |
| 7 | `check.py check FOLDER`, repair, write `notes.txt`, `check.py pack FOLDER` (up to 8 minutes on a small machine: give it a long time limit) | The zip is there |

**Where things are.** FOLDER is one working folder of your choice, for example `work`:

```
Tidebreak-Voices-English.md  check.py  lines.csv      here you run the script, and here the zip appears
work/takes/a_usa_ready0-1.wav  a_usa_ready0-2.wav     all takes
work/sounds/a_usa_ready0.ogg                          the chosen one, finished
work/cast.json  progress.csv  heard.csv  notes.txt    progress: person,lines_done,five_tested,made_again,next_file
work/missing.csv  dialogue.csv                        only when something was refused, part 5
```

After an interruption run `todo`, and `check FOLDER PERSON` for the last person (it finds half files), and go on.

**How much it is.** About 5,000 takes. That is a lot of small requests, so work on in one line and save as you go. **When your quota is small,** do this: two takes for each line and three for feeling 4 and 5, everybody complete; then use what is left for more takes of the announcers, and after them of the story. Rather all people with two takes than half of them with eight.

**Short lines** lose their life when they are made alone. Make them in a little scene of the same person: three to five lines with a second of silence between them, then cut. The lines of one scene should be of different feeling. Never cut a sound.

**Choosing the liveliest take, not the cleanest.** Throw away wrong words. `check.py takes` puts the rest in order of movement: FLAT is out, WILD is often broken. Of the two best take the one whose feeling is nearest to `moment`. When a model that understands sound is there, ask it: "What does this person feel? Which word matters most? Is it read or lived?" When in doubt, the bolder one.

**A line stays flat?** In this order: other words in the instruction (a wish, not a feeling: "make him run", not "be urgent"); a scene around it; stability lower; speed 5 to 10% up; another tool for the whole person. Six more takes at most, then keep the best and name it.

**Finishing a file:** OGG Vorbis, quality 5 or better, mono, 44,100 Hz. 0.03 s of silence before, 0.1 s after. Loudness -16 LUFS, 1 more or less is fine; true peak below -1 dBTP. Change only the volume of the whole file; a small limiter for single peaks is allowed (`alimiter=limit=0.75:attack=2:release=50:level=disabled`). When the limiter has to take away more than 3 dB, take another take. Measure the finished OGG with its silence, not the WAV. No compressor, no noise filter, no echo, no radio. Too long: shorten the pauses, then `atempo` up to 1.08, else a quicker take.

**Limits that the script tests:** each line by its feeling; each person 9 half tones (dry people 7.5) and 20.5 dB of energy on average (dry people 18.5: the distance between light small words and the hit word); the middle of each person within a third of the Hz in part 2; the lines of one person at least 2.0 half tones apart (dry people 1.4) and not more than 6; everything together 10.5. **By ear:** a line that sounds like somebody else is made again, whatever the numbers say. Do not trick the numbers by bending the pitch afterwards: one hears it at once.

---

## 5. When the tool refuses

This has cost the most until now, so do it from the start. All lines of a man who leads a walking group, of a gentle ferryman, of a lady with a timetable and of a polite host were refused, though nearly all their words were harmless. We believe that the reason was the long description that went along with every line, and packs in which one line pulled the others down.

1. **Send little.** The instruction of one to three short sentences from part 3, and the words. Never this file, a file name, a card, a `moment`, a rank or the name of the game, and no country except in the word for the accent ("light French accent"). Describe only a voice and a mood.
2. **Small packs:** at most five lines in one request. In a pack with an `attack`, `strike` or weapon line at most two.
3. **A pack is refused:** send the same lines one by one. Nearly always most of them pass.
4. **One line is refused:** a shorter, calmer instruction. Then the words in `spare`, with the same feeling (`-`: there are none, go on to 5). Write what you used into `dialogue.csv` (`file,dialogue`): the text on the screen follows it.
5. **Still refused:** another tool that you may use, if it can keep the voice of this person or if you make the whole person there.
6. Then `missing.csv` (`file,reason`), with the exact message of the tool. Do not try to outwit a tool with strange spellings.
7. **"Failed" is not "refused":** try the same words again later, up to three times.
8. **A person of whom more than one line in seven is missing is a fault,** and `pack` stops. Go back to number 1 with another voice or another tool for this whole person. Last time nobody noticed that four people had disappeared.

**`notes.txt`:** the tools, what was hard, what was refused and what helped, which lines you are not happy with, the best line of each person.

---

## 6. All lines

**Before you begin, and after every 50 lines: part 0.** `@` begins a person, `#` is about him and is not spoken. A row has the twelve parts of part 3.

```lines
@@LINES@@
```

---

## 7. The order of the story, and the script

Each mission with its lines in the order of the story (`...two` are the few other lines when two people play it). The script uses it. `m_xii5_all0` and `m_xii5_some0` are two endings of the same scene.

```story
@@STORY@@
```


The command at the top of this file saves it as `check.py`.

```python
@@SCRIPT@@
```

---

## 8. Before you send it

- [ ] Twenty lines, chosen by chance, tested again with other eyes: does somebody live here?
- [ ] Every one of the @@PERSONS@@ people is there, with nearly all lines (`check.py todo`).
- [ ] No two people can be mistaken for each other, and nobody changes the voice in the middle.
- [ ] The two sea warnings of each announcer cannot be mixed up.
- [ ] No accent is a joke, and every word is understood at once.
- [ ] `check.py check FOLDER` has no faults, and at most 5 of 100 flat lines, named in `notes.txt`.
- [ ] `check.py pack FOLDER` has made `tidebreak-voices-english.zip`.
