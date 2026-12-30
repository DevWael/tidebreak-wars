# Arabic, written again

The owner's words: the Arabic voice "is like just saying the words without feelings", and "the translation is very poor". Both were right: the lines were English sentences with Arabic words. So the words come first, then the voices.

## Decided

- **Whoever is a person speaks Egyptian,** spoken or only written: announcers, crews, commanders, rivals, the people and machines of the story. **The voice of the game itself** (buttons, help, goals, news) is simple Standard Arabic. Each person keeps the same manner everywhere. The first plan had Standard Arabic for the commanders; the owner decided against it.
- A line is written from the moment (who speaks, to whom, what has just happened). The writers and the blind judges never see the English.
- The 90 lines of the commanders for the middle of a skirmish (group "commanders" in `game/languages/ar.json`, `Talk.Used`) are never shown today and are still Standard Arabic. Whoever switches them on makes them Egyptian first.
- Nothing vulgar, religious or about nations, no oaths. Expressions are taken from daily speech, never whole lines from a film or song.
- New spoken lines wait outside the game until their recordings are there: text and voice must agree. Lines without any recording, such as the story, are in the game at once.

## Research, December 29, 2026

| Page | What it holds |
| --- | --- |
| [military.md](../tools/sounds/voices/arabic/military.md) | 204 expressions of soldiers, sailors and daily life, each with its source or "own knowledge" |
| [dubbing.md](../tools/sounds/voices/arabic/dubbing.md) | Why Arabic dubbing and game voices are loved or hated, rules for lines, casting and screen texts |
| [tts.md](../tools/sounds/voices/arabic/tts.md) | How to write Egyptian for a speech program, the programs, feeling, signs of flat speech |
| [words.md](../tools/sounds/voices/arabic/words.md) | The words for our figures, checked by a second editor: 80 of 100, then corrected as asked |

What mattered most:

- The first word is the answer, the address carries the feeling: يا فندم, يا ريس, يا أسطى, يا ولاد.
- Feeling sits in the body and in food, not in the name of the feeling.
- Dialect is rarely what people dislike. They dislike flat reading, jokes translated word by word, and a "proper" Egyptian that nobody speaks.
- In one survey of 613 players two thirds preferred Standard Arabic voices. The owner chose Egyptian.
- Not found: Egyptian slang of hovercraft, submarines and pilots; how radio talk really goes. Those lines borrow from boats, minibuses and engines. Everything was read, nothing heard.

## How lines are judged

Six marks from 1 to 10: a real person says it; the feeling is in the words; right for the character; understood at once in noise; funny or touching where it should be; no smell of translation. The whole is never above the middle of the two lowest. 9 means: on air as it is. Judges are fresh each round and do not know who wrote a line. They are programs too, so the owner's ear decides.

| Round | Lines | Average | 9 or more |
| --- | --- | --- | --- |
| The old lines, mixed in blind | 14 | 3.2 | 0 |
| First examples | 14 | 8.0 | 5 |
| The nine weak ones, written again | 9 | 8.0 | 2 |

| Announcers, ten people, blind | 520 | 8.5 | |
| Crews and skirmish commanders, blind | 402 | 8.3 | |
| The story, blind | 372 | 8.6 | 218 |

From the third row on the average is the first mark. What had less than 8 was written again afterwards and has not been marked again. All lines with situation, mark and the old words stand in [arabic-lines](arabic-lines/).

Afterwards all lines were judged once more by the moment of the game in which they are heard: [voice-review.md](voice-review.md). About 80 lines have new words since then; `arabic-lines` shows the state before.

## How flat the recordings are

`tools/sounds/voices/alive.py` measures them; 839 lines that all four languages have:

| | English | Arabic | Chinese | Spanish |
| --- | --- | --- | --- | --- |
| Range of the pitch, half tones | 10.7 | **9.4** | 10.5 | 10.3 |
| The same in warnings | 11.5 | **8.3** | 11.5 | 10.1 |
| The same at victory | 12.4 | **10.5** | 12.2 | 12.1 |
| Range of the energy, dB | 24.1 | 22.0 | 20.6 | 22.7 |

Arabic has the smallest range of pitch in every group, and most of all in warnings, where feeling is needed most. The difference is real but not huge: the words are the larger part of the fault.

Each person by the limits that the new recordings have to keep (`check.py` in the folder of the voices): of 38 people that can be measured, 2 are too flat in English and 16 in Arabic. The feelings of the lines were only guessed from their names for this test. The worst announcers in half tones: North Korea 6.9, France 7.8, Ukraine 7.9, China 8.0, USA 8.9. Flat although it should be a cry: `a_usa_ebb_soon0` 4.3, `a_china_hq_danger0` 4.3, `a_north-korea_victory0` 4.6, `a_ukraine_ebb_soon0` 4.9, `a_north-korea_hq_danger0` 4.9, `a_france_hq_danger0` 5.1.

## From the words to the game

New spoken lines are in `tools/sounds/voices/arabic/next.json`. `python3 build.py` in that folder makes the one file for the sound agent, `Tidebreak-Voices-Arabic.md` beside it (about half a million letters; never change it by hand). When the recordings are back, `python3 build.py put ZIP` puts them and their words into the game together; a file that is missing in the zip keeps its old words and its old voice.

## Played in Arabic, December 30, 2026

Two helpers who had never seen the game played it for an evening each, only by looking at the window. A third looked at more than 200 pictures and judged nothing but the Arabic. Together about 250 notes. Played: the first mission, bases on Easy and Medium, Survival, a sharp battle, Station Twelve to its end and the first minutes of Nine, Ten and Eleven, a round of Conquest, saves, a replay, the settings, and the beginning of a match between two computers. What they found again and again:

| The worst | Now |
| --- | --- |
| The build menu began at the left, and the hole of its last row was at the right. Both players looked for the first picture at the right | Pages, tools and pictures begin at the right |
| "Left ..." in the list of keys, in English | الأسهم. It was wrong in all twelve languages |
| قضبان for rods, which makes people here laugh | رماح فولاذية |
| مستخرج for an extractor: a paper from an office | مضخّة |
| مباراة قواعد reads as a match of rules, خصم 50% as an opponent | حرب القواعد، أرخص 50% |
| الطاقة on the screen while the voices say كهربا | الكهرباء |
| Arrows of the calendar and of the harbour were turned twice and pointed the wrong way | They point outwards |
| 7/10, ≈ 15:00 and 2 : 1 are read from the wrong end | 7 من 10، نحو 15 دقيقة, the own number always at the right |
| The strip with the keys: the menu came first, and a word stood beside the wrong key | It begins at the right, first the key, then its word |
| The card of a power said the same thing twice | Once, in every language |

| "2 of 6" ran into the words beside a star of a sharp battle. It did in every language, English too | Two lines where one is too long |
| The flags of Conquest hung beside their keys, in Arabic and Persian | Inside them, and the self-test looks |
| الفنّيون on one side and المهندسون in every card; العملاق for a tank and for the walking giants | المهندسون everywhere, the tank is الجبّار |
| The own flag at the left of the battle clock, faster at the right | Own flag at the right, faster at the left, as in a replay |

![The build menu before and after](../design/shots/arabic-build-menu.jpg)
![The keyboard before and after](../design/shots/arabic-keyboard.jpg)
![The daily challenge before and after](../design/shots/arabic-daily.jpg)
![The strip with the keys before and after](../design/shots/arabic-keys-strip.jpg)
![One match on two computers](../design/shots/arabic-together.jpg)

**Decided**

- A label in front of a name never bends with it: "اكتمل البناء: {0}", "المطلوب الآن: {0}", "تحتاج أولًا إلى: {0}".
- What a unit does under an order is told about it ("تقاتل من يقترب، ثم تعود إلى مكانها"), what the player does is said to him.
- A vent is taken with سيطر على, never احتلّ.
- One English word with two meanings gets two texts (`T("Random", "place")`): "Back to normal", "No matches yet", "Random".
- The letters of the pages (E R T Y U I) now stand in the other order than on the keyboard. Whoever reads from the right looks at the picture first. `BuildMenu.FromStart` is the one place to turn it back.
- الصاري stays: the voices say it.

**The same moments in other languages.** The marker of the sea stood in the wrong phase in every mission that begins with another sea, in all languages: repaired. "Left ..." and the doubled text of a power: repaired in all. Persian has the same order of numbers and the same build menu now. Only told, not changed: "Not ready" on a key can be the state or what the key does; "Hold fire" and "cease-fire" may be one word elsewhere too; a level that stands bare in a line of facts ("Egypt, Storm Coast, Easy").

**For a player from Cairo**

1. The picture of the keyboard shows both letters of a key, as every keyboard there does. Built.
2. A word from Hatem before the first mission about why he is on the other side: a new player from Egypt shoots at the only Egyptian after half a minute. Needs a recorded line.
3. Whoever plays Egypt and meets Hatem as a rival fights himself: the same man stands on both sides. Another face for one of them.
4. The digits ١٢٣ as a choice in the settings.
5. A foul day by the sea is called نوّة in Alexandria. The announcer could say it once in a while. Needs a recorded line.

**Not mended, for others to decide**

- One click sells the main building, without a question, and the match is lost. The page after Survival then says that a wave destroyed the base.
- Conquest says too little to somebody new: what to do in the first round, who attacks which region, what the small pictures over the table count.
- The box of a speaker can lie over the place that a goal asks for (The Parcel, first minute).
- Eight recorded lines are still like the news, among them Sarmad after a victory: `tools/sounds/voices/later/weak.md`.
- Nobody has listened to the recordings here. Sound does not reach a machine without loudspeakers.
