# Tidebreak Wars: the Arabic voices

You are the sound agent for a computer game. You turn text into speech. This one file has everything: the world, the people, every line, how to say it, and a script that tests your work. You need no other document. You know nothing about the game yet, and that is fine.

**You give back one zip, `tidebreak-voices-arabic.zip`, with @@COUNT@@ sound files.** You work in one go. Nobody answers questions, and nobody listens before you are done.

**How to read this file. It is nearly a million signs long: never load it whole.** Read parts 0 to 6 once, about 400 lines, up to the heading "7. All lines". **To keep in mind: parts 0 and 3. To look up when you need it: the people and cards of part 2 (`show` brings them again), the tables of parts 4 and 5, the limits of part 6.** Then take out the script of part 8 with this command, and let it hand you the lines in packs:

```
python3 -c "import re;t=open('Tidebreak-Voices-Arabic.md',encoding='utf-8').read();open('check.py','w',encoding='utf-8').write(re.search(r'^\`\`\`python\n(.*?)^\`\`\`',t,re.S|re.M)[1])"
python3 check.py list                       # all lines as a table: lines.csv
python3 check.py show announcer-egypt 1     # the person, the card, and the lines 1 to 50
```

**The order of work:** choose the tool, cast the people, make the first test lines, then person by person in packs of 50, then `alive`, `check`, `pack`. Part 6 has it step by step.

**Why this job exists.** There were Arabic voices already. The owner of the game is Egyptian and said about them: "It is awful. It is like just saying the words without feelings." Those files were clean, correct and dead. We measured them: the pitch moved least of all languages, and in warnings, where it matters most, it moved 8.3 half tones where the English voices move 11.5. So three rules stand above all others. Agents forget them after some hundred lines, so they come back.

> **RULE ONE. Every voice is a born Egyptian,** from Cairo or Alexandria, and speaks as people there talk today, with feeling. All of them: also the "Russian" and the "Chinese". No Standard Arabic pronunciation, no Gulf or Levantine accent, no foreign accent, no reading voice.
>
> **القاعدة الأولى: كل الأصوات مصرية ١٠٠٪، من القاهرة أو إسكندرية، بتتكلم زي الناس في الشارع النهارده، وبإحساس. لا فصحى، ولا لهجة تانية، ولا صوت حد بيقرا.**
>
> **RULE TWO. A line that is only read is a mistake, also when every word is right.** Play the moment, do not read the words. Rather a take that is a little rough and alive than one that is clean and flat.

> **RULE THREE. Meaning before words.** Before you make a sound, say to yourself in one short sentence what this person means and wants: "Get your boots out of my kitchen, and thank heaven you are alive." Then say the line so that a listener who catches only half of the words still understands that. The lines were written in Egyptian from the moment, not translated: never look for an English sentence behind them.

Five more rules:

1. **Do not stop and do not ask.** When something is unclear, take the best way and write it into `notes.txt`.
2. **Say the words exactly as they are written.** Never "correct" Egyptian into Standard Arabic. Add no words. (The spelling for the tool may help: "!", "..." or one stretched vowel, as parts 3 and 6 say.) A breath, a short laugh or a sigh is allowed only where the line asks for it.
3. **Never invent lines and never change file names.**
4. **There is always a zip at the end** (`pack FOLDER --anyway` when nothing else helps). Files that are really impossible go into `missing.csv` with the reason. @@NINETY@@ good files or more are a success. No zip is a failure.
5. **Do not print the whole table.** @@COUNT@@ rows fill your memory. Work person by person, in packs of 50 (`check.py show PERSON FIRST_LINE`), and **after each pack read part 0 again.**

---

## 0. The card for your wall

Read it before each person and after every 50 lines.

1. **Egyptian.** ج is g (gamal). ق is a stop of the breath ('alb), except in القاعدة, قائد, القيادة and the other learned words of part 4. No "th".
2. **Who?** The card of this person: wants, fears, laughs, breath.
3. **What has just happened, what does he want?** `moment` and `to`.
4. **How strong?** `feeling` 1 to 5. One word is hit. `play` is the path of the voice: one movement, not a string of effects.
5. **Different from the line before:** another start, height, speed.
6. **Refuse a take** that is flat; too clean; too slow; has one sound of Standard Arabic; sounds like the line before; sounds like an announcement.
7. **After every 50 lines stop.** Take five of them by chance and ask of each: *Is this an Egyptian who feels it, or somebody who reads?* What fails is made again, and its neighbours are tested too, before you go on. Write the result into `progress.csv`.

---

## 1. The world in ten lines

1. A strategy game: the player looks down on a coast, builds a base and leads tanks, soldiers, ships and aircraft.
2. **The sea is the hero.** Every few minutes the water leaves and tanks drive over the seabed. Then it comes back, and whoever is still down there drowns.
3. So the two sea warnings are the most important lines: `flood_soon`, **المية هتعلى** (up to high ground!), and `ebb_soon`, **البحر هينزل** (ships to deep water!). The first begins with **المية** and its voice climbs; the second begins with **البحر** and its voice falls. By the first word one knows which.
4. **العالي** is high ground, **الواطي** low ground, **الغويط** deep water. A ship that **شحطت** is stuck on the ground.
5. **النبع** is a hot spring in the seabed that earns money. Everybody wants it.
6. **السلاح** is a weapon of mass destruction. When it is on its way, the player has only seconds, mostly 11 to 15, to leave **الأحمر**, the red area on the map.
7. The voices answer the player all evening. What he hears often (feeling 1 and 2) is fresh and light. The big show belongs to the few lines with feeling 5. Part 3 says when each kind is heard.
8. It is an adventure with humour and warmth, like a good film comedy with ships. Nobody hates anybody.
9. All people are invented. Every one has dignity, also when he is funny.
10. The game adds radio, wind and guns itself. You deliver dry, close voices.

---

## 2. Who speaks

| Group | Files | Names | Language |
|---|---|---|---|
| Announcers: the voice of the harbour, one for each country the player can choose | 520 | `a_COUNTRY_LINE` | Egyptian |
| Crews that answer when the player clicks, sends, attacks, uses the trick or calls back | 372 | `v_CREW_ACTION` | Egyptian |
| Enemy commanders, at the start and the end | 30 | `e_COUNTRY_EVENT` | Egyptian |
| Lines of the story | @@MISSIONS@@ | `m_MISSION_EVENT` | Egyptian |

The names of countries in files only say who is meant. **Everybody is Egyptian, as in the great Egyptian dubbing of films:** there kings and dragons from far away speak like people from Cairo, and everybody loves them for it. `announcer-russia` is an old Egyptian grandmother, `unit-germany` an exact Egyptian who measures everything, the commander with the Russian name a tired old Egyptian captain. They differ in temper, words, breath and rhythm, never in accent.

### The cast

Look for a **person**, not for a beautiful voice. "Hz" is the usual middle of the pitch, 15% more or less is fine. Two people of this list do not share a voice, unless there is really no other way (below).

```people
@@PEOPLE@@
```

### Who they are inside

A voice alone is not a person. Read the card before you cast, before you begin with somebody, and whenever a take sounds like anybody. **Wants** is what drives each line of this person, also the smallest. **Fears** is what one hears under a warning. The rest is how joy, anger, fear and laughter sound with *him* and with nobody else.

```cards
@@CARDS@@
```

**Three things make them real, more than any effect:**

1. **They want something from somebody, now.** Nobody informs. A mother does not report that the water comes: she gets her children off the beach.
2. **They have a body.** One hears that somebody stands up, carries a tray, has a stiff back, turns away, swallows. Breath in before a big word, breath out after bad news. Breaths and noises that one really hears: at most two in a line. What `play` says beyond that only colours the voice.
3. **They change inside a line.** A thought comes, and the voice turns with it. Whoever ends as he began has read.

**How to cast.** Only voices from Egypt: the locale `ar-EG` where the program has one, or a voice that passes the four sentences of part 4. **A voice that is not Egyptian is not used, whatever its quality.** 

**Not enough Egyptian voices?** Then in this order: (a) design one, "native of Cairo, Cairene dialect", with the age and the temper of the person; (b) a voice without a country that is told to speak Cairene and passes the four sentences of part 4 and one warning; (c) one voice for two people of different groups, clearly different in height, speed and temper. Never two announcers with one voice. Write it into `notes.txt`.

For each person make three candidates (Station Eleven: three with its one word). Each says one calm line, one warning or attack and one funny line of that person. Refuse a candidate that

- says **ج** as "j" in Egyptian (it is g as in "go") or **ق** as "q" in قال, قلب, دلوقتي;
- sounds like a newsreader, a telephone menu or an advertisement, or has the same melody in all three lines.

Of the rest take the one that you would recognise after one word. Write tool, voice, settings and seed into `cast.json`, and never change them for that person.

---

## 3. How to direct

### What is a flat reading?

It is refused, whatever its sound quality. You know it by these signs:

- All words are equally loud and equally long.
- The voice starts in the middle, falls a little and stops: every line has the same melody.
- The pause is where the comma is and not where the thought is.
- A warning is as slow as a greeting.
- "!" is only a little louder.
- One could swap the lines of two people and nobody would notice.

A living line has **one word that is hit**, a melody that goes somewhere, a change of speed inside, and a person who wants something from somebody.

### How each line is written

The list in part 7 has one row for each file, with twelve parts between ` | `:

`file | words | say | moment | feeling | to | loud | speed | hit | breath | longest | play`

| Part | What it is |
|---|---|
| words | What is said, as it stands on the screen. Compare your result with this |
| say | **Give this to the tool.** The same words with vowel signs where a machine could go wrong, and "..." where the thought turns |
| moment | What has just happened, and what the person wants. This is your direction. Read it like an actor |
| feeling | 1 calm, 2 warm or amused, 3 clear feeling, 4 strong, 5 everything |
| to | Who listens: player, crew, enemy, self, all |
| loud | whisper, low, normal, loud, shout. A shout is a real shout into the wind, kept in level afterwards |
| speed | slow, normal, quick, rush |
| hit | The word that gets the weight. It stands out: longer and stronger, mostly higher, sometimes lower; `play` says which |
| breath | Where the breath, the stop, the smile or the laugh is; "-" when there is none |
| longest | Seconds, never more. Shorter is nearly always better |
| play | **The acting, word by word.** The words of `say`, cut into small pieces, and before each piece in square brackets what the voice, the breath or the body does on it |

### How to use `play`

`[grabs your arm, top speed] المية جاية [voice flies over the beach] يا ولاد! [pushes them uphill] اطلعوا [highest and longest, open throat] ع العالي! [hard, two hammer blows] عشر سواني!`

1. **Noises of things are never made:** no chair, no tray, no paper. They only tell you the mood. What counts is height, length, loudness, speed, breath.
2. **Read it as a score, before the first take.** Say the line in your head with it: where does it start, where is the summit, where does it turn, how does it end? Then read `moment` once more. The directions belong to one single movement; they are not beads on a string.
3. **Does the tool hide directions in brackets** (ElevenLabs v4 and v3, test it with one line and speech recognition)? Then make the takes in different ways: take 1 with `say` and one tag for the whole line; take 2 with the **two most important** directions of `play` in their places, in the words the tool knows (`[whispers]`, `[sighs]`, `[laughs softly]`, `[shouting]`, or short ones of your own); take 3 with all of them (only for lines over three seconds). Many tags make some voices restless: keep what lives and is not broken.
4. **Does it have a field for style?** Make one sentence of the whole path: "starts at top speed, flies up to العالي, ends with two hard blows".
5. **Does it have neither?** Shape the text: "..." where the voice turns, "!" on the summit, a stretched vowel in the hit word, speed and stability changed. Or make two halves in one scene and choose the take in which they are one.
6. **A bracket is never a pause.** Only "..." is one. In a line under three seconds take one or two directions at most and let the voice run through: a warning in four little pieces is worse than one that is only shouted.
7. **Check it against the take.** Go through the pieces one by one: does the voice *do* something on this word? The summit and the turn must be heard, however many tags you gave to the tool; the rest is colour. If each word gets the same weight, it is a reading, whatever the numbers of `check.py` say.
8. **Never let a direction be spoken.** Nothing in brackets is ever heard.

### What the feelings mean in the voice

| Feeling | Pitch from the lowest to the highest | Sounds like |
|---|---|---|
| 1 | at least 5 half tones | At work, awake, a cup in the hand |
| 2 | at least 6 | One hears a smile, a sigh, an eyebrow |
| 3 | at least 7 | He leans forward. It matters |
| 4 | at least 8.5 | Alarm, triumph, real annoyance |
| 5 | at least 10 | The peak of the evening: victory, the strike, the sea at the door |
| Dry people, all feelings | never more than 7.5 needed | Longer and closer, not higher |

These are the least. Good English voices of this game move 10.7 half tones on average, 11.5 in warnings and 12.4 at victory. **Aim there.** Everything together has to reach 10.5. **Dry people** (the announcer, the crew and the commander of Russia, the commander of North Korea, `unit-drone`, `unit-redtank`, `unit-redboat`, Station Nine and Eleven) never need more than 7.5: also with feeling 4 and 5: there it means a longer stop, a longer word, a breath that catches, not a higher voice. Do not make them act.

### When each kind of line is heard

This is taken from the code of the game. `longest` already knows it.

| Lines | What is happening | What the voice has to do |
|---|---|---|
| `flood_soon` `ebb_soon` `strike`, all `..._risk` | A siren howls, he looks at a fight somewhere else, and has 5 to 15 seconds | Full speed from the first sound, over in two to three seconds, **in one breath: the pieces of `play` are one single movement, without gaps, gasps or coughs between them.** Where `breath` asks for one, it is a snatch under 0.1 s; when in doubt leave it out. (`announcer-russia` does not shout: close, hard, no run-up.) The first word is a hand on his arm. Danger, order (**اخرجوا**, **ابعد**), place (**العالي**, **الغويط**, **الأحمر**) and number (**عشر ثواني**) are the clearest words |
| `attacked` `base_attacked` `hq_danger` `air_raid` `capturing` `vent_threat` `hacked` | It happens where he does not look, up to six times in a match | A pull at the sleeve. One must hear a ladder: `attacked` (a unit), `base_attacked`, `hq_danger` (the main building). Make these three of a person one after the other and compare them |
| `..._lost` `bridge_down` `tank_drowned` | Too late already | One breath, then back to work. No funeral. How it hurts is a matter of temper: not all ten get low and slow. Only `command_lost` may stop the heart |
| `ready` `sold` `bad_place` `no_money` and the like | He builds and has a plan in his head | Light, thrown over the shoulder. The tenth time must not hurt. Only `low_power` matters: the whole base gets slow, and he has to do something |
| `welcome` `winning` `losing` `victory` `defeat` | Once in a match | Here is room. Victory is the peak of the evening, defeat an arm around the shoulder |
| Crews (`v_...`) | He has clicked and already looks at the next thing. One crew answers every ten seconds at most, and anything important cuts it off | One second, and one knows who it is. **When `longest` is 1.6 or less, the finished file must not be longer than 1.6 s:** the game plays longer ones only every fourth time. Stops in them are very short, also with people who like to wait. The few longer lines are treats |
| `v_..._attack` | They drive into the fight | Energy that goes forward, also in quiet people. Joy, never hate |
| Rivals (`e_...`) | At the start, and when all is over | No hurry. A person one wants to beat and likes at once |
| Story, `..._briefing` | He looks at a picture and reads along. The next line follows after a third of a second | People who like each other talk. Each line answers the one before it |
| Story, everything else | While he plays. Orders: at once and clear. The last scenes: the game becomes quiet | In the summits rather too little than too much: a stop, a small voice, one word |

### Ways of speaking

- **Funny lines** are said in full earnest. The one who speaks does not know that it is funny. At "..." stop for a quarter of a second, then let the last part fall: lower, drier, a little faster. Never laugh about your own joke. **Where a long funny line has no "...", do the opposite:** one breath, no pause, quite serious, and the joke passes by as if it were nothing.
- **Returning phrases.** Each announcer and commander, and the smuggler (`unit-redboat`), has a few words that come back in about one line of six: والقهوة سخنة, على حساب المحل, أنا قايلة, لو ماعندكش مانع, شغل إيدي, شُفت أوحش, هتيجي في الامتحان, كلتوا ولا لسه؟, بصفة رسمية, على رواقة, اتغطّى كويس. The person has said them for thirty years and does not notice. Always the same little melody, thrown away, no wink: they are funny because they return.
- **A silence is always inside a line,** between two words. Silence before or after it belongs to the game and not into the file.
- **Whispered lines** (all of the submarine) stay whispered and close, and still have a melody: some words are longer, some almost vanish.
- **Repeated or stretched letters** (كسبنااا) are stretched. **"يوووه"** gets longer, not louder.

---

## 4. Egyptian for a machine

**Again rule one: this is Cairo, today.** The coast (Alexandria, Port Said, a fishing village) may be heard a little in the announcer of Egypt, the ship's captain, `unit-egypt` and the people of the village; the sounds of this part stay the same for them. Nobody in this file speaks Standard Arabic.

### Wrong and right

| Word | Wrong reading | Right |
|---|---|---|
| جاهزين | jaahi-ZEEN | gah-ZEEN |
| قلبي | QAL-bi | 'AL-bi |
| قدّامكم | qud-DAA-ma-kum | 'ud-DAM-kum |
| ثانية, ثواني | THAA-ni-ya | SAN-ya, sa-WAA-ni |
| هنكسب | sa-NAK-sib, ha-na-KSAB | ha-NIK-sab |
| بيضربوا | yaD-ri-BOO-na | bi-yiD-RA-boo |
| المبنى راح | al-mab-NAA RAA-Ha | el-MAB-na RAAH |
| عشر ثواني | 'ash-ru tha-waa-nin | 'A-shar sa-WAA-ni |
| النهارده | an-na-haar haa-dhaa | en-na-HAR-da |
| مافيش | maa-fee-shay' | ma-FEESH |

### The sounds

| Write | Say | Watch out |
|---|---|---|
| ج | g: جاهز = GAA-hiz, الجزمة = eg-GAZ-ma | never j |
| ق | a catch in the throat: قلب = 'alb, دقايق = da-'AA-yi', فوق = foo', القلعة = el-'AL-'a, على رواقة = ra-WAA-'a, القميص = el-'a-MEES, قايلة = 'AY-la | stays q in القاعدة (the base), القيادة, القاهرة, انطلق, القافية, القاع (the seabed), قائد and قادة, رقم, القارئ, قوات, القرار, مستقيم, اخترق, الموسيقى and other learned words: there both are right, never refuse a take for it. But قاعد, قاعدة = "sitting" has the catch: 'AA-'id, 'A'-da |
| ث, ذ | t or s, d or z. In `say` they are already written so: سواني, تلاتة, زوق, دي. The column `words` keeps the usual spelling | never "th" |
| هـ before a verb | the future: هنكسب = ha-NIK-sab, هتغرق = ha-TIGH-ra' | the h is heard |
| بـ before a verb | now: بيضربوا = bi-yid-RA-boo | not "bay" |
| ما...ش | not: ماتتأخروش = ma-tit-akh-kha-ROOSH, مافيش = ma-FEESH | the stress is on the end, the sh is clear |
| ده, دي, كده, إيه, ليه, فين | da, di, KI-da, eh, leh, fehn | not "dah", not "ay" |
| المية | el-MAY-ya, the water | not "mi'a" |
| مِيّة, رُبعُمِيّة, تُسعُمِيّة | MIY-ya, rub-u-MIY-ya, tus-u-MIY-ya: a hundred, 400, 900 | not the water |
| ع الـ | 'al: ع العالي = 'al-'AA-li | one word |
| عشر ثواني | 'a-shar sa-WAA-ni | never thawaanin |
| إنتَ / إنتِ | EN-ta to a man, EN-ti to a woman | |
| يا | short and thrown at the name: ya-w-LAAD, ya-FAN-dim | |
| اللي | EL-li | |
| أيوه, لأ | AY-wa, la' with a hard stop | |
| بقى, دلوقتي, أوي | BA-'a, dil-WA'-ti, 'A-wi | |

- **Signs or no signs? Test it once for each voice.** The column `say` has signs, `words` has none. Some programs need them, others stumble and get stiff. Make these five both ways: `a_usa_base_attacked0`, `a_germany_ship_aground0`, `a_pakistan_ship_lost0`, `v_ukraine_move0`, `m_nine2_asks1`. Take for the whole person what sounds more like Cairo, and with `words` keep only the signs of a word that goes wrong. Write the choice into `cast.json`. (Numbers written as digits always come from `say`.)
- **Do not add vowel signs yourself** and do not run the text through a program that adds them: it makes Standard Arabic out of Egyptian. The column `say` has the signs that are needed. When one word still comes out wrong, one more sign on this word is allowed; write it into `spelling.csv`.
- **When a word stays wrong,** respell only this word for the tool (قال as ءال), and note it in `spelling.csv`. The spoken word must stay the same.
- Numbers are written out in the column `say`.

**Sentences to test a voice.** Can it say them like somebody in a Cairo street?

- قال لي قلبه بيدق أوي. ('AL-li 'AL-bu bi-yi-DU'' 'A-wi)
- الجو جميل النهارده، يلا نخرج! (eg-gaww ga-MEEL en-na-HAR-da, YAL-la NUKH-rug)
- تلاتة جنيه؟! لأ، ده كتير! (ta-LAA-ta geh-NEH?! la', da ki-TEER)
- ماتخافش، هاجي بعد خمس دقايق. (mat-KHAFSH, HAA-gi ba'd kha-mas da-'AA-yi')

---

## 5. The tool

Nobody can tell you today which program is best when you read this. What it needs: a **real Egyptian voice** (one that passes the four sentences of part 4, not just any Arabic voice with Egyptian text), a way to give feeling, the same voice every time, and results that may be used in a game that is sold. Try at least two with the four sentences above, one warning and one joke. Our research of December 2026, from documents and not from listening:

| Program | Begin with |
|---|---|
| ElevenLabs v4, then v3 | A voice from Egypt in the library. Stability low, 0.3 to 0.5; similarity 0.75 to 0.8. One or two tags before the words: `[shouting]`, `[whispers]`, `[sighs]`, `[laughs softly]`, `[excited]`. v4: the line before it as context (`previous_text`), in Egyptian. v3: the mode Creative or Natural instead of a number, never Robust, and no context field: put two or three lines of the person into one text and cut |
| Google Gemini speech | Egyptian Arabic. The direction in the field for style: short, 2 to 12 words, from the parts moment, loud and speed. The path of `play` in one sentence. Without such a field: the direction before the text, and test that it is not spoken |
| Fish Audio S-series | A voice that sounds Egyptian, feeling in brackets at the start |
| Hamsa | dialect `egy`, a feeling for each line, casual |
| Azure `ar-EG` | Only for calm lines: these voices list no styles |

Programs change every month: **read the maker's page of today first,** it stands above this table. General: **stability down, expression up.** Speed and volume of the tool are used too. Take one tool for one person. Never write a direction into the text field unless the tool really hides it: check with speech recognition that no "excited" is spoken.

**From a row to an instruction.** For `المية جاية يا ولاد! اطلعوا ع العالي! عشر ثواني!` with feeling 5, to all, shout, rush, hit "العالي":

> A mother of 45 in the control room of a harbour. She sees the wave, and her children play down there. She shouts out of the window, fast, no fear for herself. The first word like a hand on your arm, "العالي" highest and longest, the number hard and clear.

---

## 6. The work, step by step

| Step | What | Done when |
|---|---|---|
| 1 | Save this file as `Tidebreak-Voices-Arabic.md`, take out the script (the command at the top), run `python3 check.py list` | `lines.csv` has @@COUNT@@ rows |
| 2 | Choose the tool with the test sentences | It passes for a man and a woman |
| 3 | Cast all people, part 2 | `cast.json` is complete |
| 4 | Make these first and judge them as if you hated us: @@FIRST@@ | None of them is a reading |
| 5 | Everything, person by person, in packs of at most 50 lines: `check.py show PERSON FIRST_LINE`, read the card, read `play`, make the takes (**3 for each line, 5 for feeling 4, 8 for feeling 5**; change the direction, the stability or the speed between them, not only the seed), `check.py takes FOLDER PERSON`, choose (below), finish the files, part 0, five lines tested, a row in `progress.csv` | `todo` shows nothing |
| 6 | After each person `check.py alive FOLDER PERSON`; make again what is FLAT | Aim for none. At most 5 of 100 may stay, named in `notes.txt` |
| 7 | `check.py check` for everything, repair, write `notes.txt`, `check.py pack` | The zip is there |

Save every take as `FOLDER/takes/FILE-1.wav`, `FILE-2.wav`, the chosen one as `FOLDER/sounds/FILE.ogg`. `progress.csv` has the columns `person,lines_done,five_tested,failed,made_again,next_file`. `missing.csv` has `file,reason`; delete a bad file from `sounds` before you name it there. After an interruption run `todo` and go on. Files that are there and good are not made again.

**Short lines** lose their life when they are made alone. Make them inside a little scene of the same person: the line before, this line, the line after, then cut it out. Never cut a sound.

**Refused at once:** what stands in part 0, number 6. One sound of Standard Arabic is enough: j, th, an ending -un or -in, a q in everyday words such as قال, قلب, فوق, دلوقتي, دقيقة.

**Choosing the liveliest take, not the cleanest:**

1. Throw away takes with wrong, missing or added words (speech recognition set to Arabic; a different spelling of the same sound is right). It does not notice a wrong dialect, so look for "j" and "q" as well.
2. `python3 check.py takes FOLDER PERSON` puts the rest in order of movement. FLAT ones are out. WILD ones are often broken. Look at the two best of the others: the widest is not always the best.
3. If a model that understands sound is there, ask it about each: "What does this person feel? Which word is most important? Is it read or lived?" Take the one whose answer is nearest to `moment` and `hit`. Then go through `play` with it, piece by piece: "What does the voice do on this word?"
4. When in doubt, take the bolder one. But a take that jumps wildly in pitch without a reason is broken and not alive.
5. Hear or measure all lines of one action one after the other. Two with the same melody: make one again.

**When a line stays flat,** in this order: a new direction in other words (a wish instead of a feeling: "make him run", not "be urgent"); a scene around it; stability lower; speed 5 to 10% up; the hit word with a stretched vowel or "!" in the tool's text; another tool for the whole person. Six more takes at most, then keep the best and name it in `notes.txt`.

**When a tool refuses a line** because of a word like "strike": try once with a calmer direction, then the second tool. Never change the words. Then `missing.csv`.

**Finishing a file:** OGG Vorbis, quality 5 or better, mono, 44,100 Hz. 0.03 s of silence before, 0.1 s after. Loudness -16 LUFS for the whole file, 1 more or less is fine; true peak below -1 dBTP. Change only the volume of the whole file; a small limiter for single peaks is allowed (`alimiter=limit=0.84:attack=2:release=50:level=disabled`). No compressor, no noise filter, no echo, no radio: they iron the life out. Too long: shorten the pauses, then `atempo` up to 1.08, else a quicker take.

**Limits that the script tests:** each line by its feeling (table in part 3); each person 9 half tones (dry and whispering people 7.5) and 20.5 dB of energy on average; the lines of one person differ by at least 0.9 half tones in height, and 1.8 is much better, so a calm line lies lower than a warning; everything together 10.5. At most 5 of 100 lines may stay under their limit, **and no person: `pack` refuses while a whole person is flat.** When every line only just passes, the person is still too flat, so aim high. The last way, after six more takes and with the names in `notes.txt`: `pack FOLDER --anyway`. It packs whatever is there, together with `faults.txt`, and it is also the only way to pack with more than 40 files in `missing.csv`. Do not trick the numbers by bending the pitch afterwards: one hears it at once.

**`notes.txt`:** the tools, what was hard, which lines you are not happy with, and the best line of each person.

---

## 7. All lines

**Before you begin, and after every 50 lines: part 0.** Rule one: born Egyptians, Cairo today. Rule two: nobody reads. Each person has a reminder at the head and every 15 rows, `#` begins it. It is not spoken.

`@` begins a person. A row has the twelve parts of part 3; the last one, `play`, is the acting word by word.

```lines
@@LINES@@
```

---

## 8. The script

The command at the top of this file saves it as `check.py`.

```python
@@SCRIPT@@
```

---

## 9. Before you send it

- [ ] Twenty lines, chosen by chance, tested again with other eyes: would somebody in Cairo laugh, jump up or feel warm?
- [ ] No two people can be mistaken for each other.
- [ ] Every single voice is Egyptian, also the commanders: no "j", no "q" in everyday words.
- [ ] The two sea warnings of each announcer cannot be mixed up.
- [ ] `python3 check.py check FOLDER` has no faults, and at most 5 of 100 flat lines, named in `notes.txt`.
- [ ] `notes.txt` is written, and `python3 check.py pack FOLDER` has made `tidebreak-voices-arabic.zip`.
