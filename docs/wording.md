# Words of the game

The owner found the game too wordy, on the screen and in the ear, and approved these rules on December 27, 2026. They hold for every text, voice and sound that a player meets. New work follows them; `tools/check.py` looks for the old names.

## Rules for texts

1. **Say only what the player can use now.** What the picture, the clock or a number shows already needs no words. No story, no praise, no jokes in menus and hints.
2. **Simple words.** Most players do not speak English as their first language. "Build", not "construct". No word that has to be looked up.
3. **Short.** Aim for 6 words in a message, 12 in a hint, 8 in the note of a setting under the mouse. If you need a second sentence, ask which one can go.
4. **What to do comes first,** then why: "Under water. Use sea legs, or wait".
5. **One name for one thing,** everywhere: see the table.
6. **A refused order always says why.** That is the one text that never goes.
7. **A text that names a key takes it from `Keys`.** Never write a letter into a text.
8. **No helper lines** (the owner, December 27, 2026: "this looks too AI"). No line under a title, no note under a setting or on a button that explains its name, no caption that repeats a value, no advice, no praise, nothing that the game says about itself. If a name needs an explanation, it needs a better name. What stays: numbers and facts of the match, warnings, errors, why an order is refused, the page How to play, the hints of the first match, and the cards that open under the mouse.
9. Numbers instead of words: "+300 a minute", not "earns some money".

## One event, one channel

An event is told **once**: by the voice, or by a text, or by a sound. The ring on the small map and the list of news come on top, they disturb nobody.

| Event | Told by |
| --- | --- |
| The sea turns in 10 seconds | The siren and the voice. The clock shows it. No text |
| Low water, high water | The voice, two words |
| Units will be lost to the sea | The voice, and the clock turns red with the key that saves them |
| A big weapon is built, ready, on its way or stopped | **Voice and text**, and an alarm until it hits. It is the one exception, because it can end a match |
| Attack, loss, vent, building ready, too little power, no money | The voice. When the voice is silent, a sound instead: `Battle.Hear(line, sound)` |
| Something cannot be built or ordered | The text, with the sound for no. The voice says "Cannot build there" only for a refused place |
| New units, buildings that were placed, a pause, planning, a promotion, an upgrade | What one sees, at most a sound |

**Who may speak, and how often.** The announcer: news once a minute, small things once in two minutes, warnings always ([narrator.md](narrator.md)). Units: one answer in ten seconds, never while somebody else speaks; the click sounds every time. Enemy commanders: at the start and at the end ([commanders.md](commanders.md)). In a mission the people of the story speak, one after the other, 15 words at most ([missions.md](missions.md)).

## Names

| Say | Not | In the code |
| --- | --- | --- |
| money | brine-fire, brine, BF, funds | `Money`, `brine` in old data |
| low water | Ebb, the flats are dry | `TidePhase.Ebb` |
| sea comes | Rising, the sea is rising | `TidePhase.Rising` |
| high water | Flood, high tide | `TidePhase.Flood` |
| sea leaves | Falling | `TidePhase.Falling` |
| low ground, high ground | flats, plateau | |
| no tide | the sea stands still for the whole match | `SeaClock.Still` |
| sea legs | stilts, legs | `Legs` |
| big weapon | great weapon, weapon of mass destruction, superweapon | `Power` |
| powers (always many, or by their names) | commander powers, support powers, abilities | `Boon` |
| points | experience, XP, command points | `BoonState.Points` |
| strike | launch, attack with a big weapon | `Strike` |
| main building | command structure, headquarters | `Role.Command` |
| vent | brine vent, hot spring | |
| soldiers | infantry, troops, men | `Mover.Foot` |
| vehicles | land units, machines | |
| unit | troop, piece | |
| wreck | salvage | `Salvage` |
| gold, gold truck, gold refinery, oil refinery | hauler, collector, smelter as a kind | `GoldTruck`, `GoldRefinery`, `OilRefinery` |
| mine, lay mines | minefield, charge, trap | `Mine`, `LayMines` |
| wall, gate | barrier, barricade, fence | `Wall` |
| place to capture | neutral object, landmark | `Landmarks` |
| the announcer | Harbour Control (he says it himself, once), the narrator | `Narrator` |
| your record | statistics, career | |
| controller, button, stick, cross | gamepad, joystick, D-pad, bumper | `Pad`, `PadKey` |
| replay | recording, playback | `Tape`, `Showing` |
| film (one or two minutes of a match, cut by the game) | movie, trailer, highlights | `FilmWork`, `FilmShow` |
| Easy, Medium, Hard, Admiral | level 1 to 4 | `BotLevel` |
| new coast; one of them by its name, and with its number where somebody may want it again: "Selvalan 24" | random map, generated map, seed | `Coast`, `CoastName`, `MapName` |

Documents for people who work on the code may say Ebb and Flood where they name the constants, and "narrator" for the announcer. Names of buildings and units are names: "Brine Extractor" stays.
