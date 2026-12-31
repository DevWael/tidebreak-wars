# Sounds of our own

Until December 31, 2026 a few files of the game were layered out of recordings from the Sonniss GDC bundles, and those had been taken from copies on archive.org. Such copies may not be passed on, and the repository may become public. Now no file of the game has any of it.

## What had it, and how that was found out

The lists were not trusted. Each sound of the game was laid over the file of the same name from before December 26, when 122 sounds were made anew, and searched for the old one inside of it. The search finds an old recording also as a layer: in a trial with an explosion one that lies 30 dB under the rest was still seen, faintly, and one at 20 dB clearly.

| File | What was in it | Now |
| --- | --- | --- |
| `gulls.ogg` | Recordings of three harbours | New, `tools/sounds/gulls.py` |
| `launch_orbital-hammer0.ogg`, `launch_thunder-gun0.ogg` | Two locks of the old game (hatches, robots, tanks) | New, `tools/sounds/launches.py` |
| `launch_sunflower0.ogg` | The old beam | New |
| `launch_monsoon0.ogg` | Old thunder, wind and rain | New |
| `launch_tsar-bomb0.ogg` | The old aircraft engine | New |
| `launch_ash-storm0.ogg` | The old gates, launch and wind | New |
| `launch_thousand-wings0.ogg` | **Nothing.** It was always calculated. Made again from its formula it is the same (0.997 of 1) | Stays as it was; the formula is in `launches.py` too |

All other files from before that day were replaced and have nothing of the old ones. The four in `tools/sounds/unused` are clean too, and so are the giants, which are made out of them. Of all that came later the scripts were read. What this cannot prove: where the 122 files themselves come from. For them the word of the list stands.

**The history still has the old files,** all of them, also the 130 from before December 26. Whoever gets a public repository gets its history with it. So before that: a new repository with one first commit, or the old sounds cut out of the history (`git filter-repo`), and a look at old releases and branches. This was not done here, because it changes the number of every commit and is for the owner to decide.

## What they are now

All have the same names, lengths, channels and loudness as before (within 0.3 dB), so nothing else in the game changed. The same script makes the same sound each time.

- **Gulls:** a throat that is calculated: overtones over a pitch that falls, louder where a throat rings, breath, a voice that breaks. Five birds with voices of their own, from 60 to 330 m away: the long laugh, the mew, the short warning, and the hoarse cry of small gulls. Between them only soft air and water. The end runs into the beginning without a seam.
- **Orbital Hammer:** the ground station calls, a clamp opens with a blow, three rods fall with a whistle that sinks, and more and more air.
- **Thunder Gun:** motors and gears turn the tower, a bolt locks, a whine climbs over the hum of the mains, and a switch falls.
- **Sunflower:** twelve petals of glass, each a step higher, and a warm chord that grows.
- **Monsoon:** a thunderclap at once, wind that turns faster and faster, thunder all around, rain.
- **Tsar Bomb:** four engines start one after another, run up, and the aircraft passes over the head and is gone.
- **Ash Storm:** steam, a heavy lid, a blow, and the breath of something large under the earth, with stones and grit.

The last three have finished files of the game under them (thunder, wind, rain, engine), all from after December 26.

![Each sound before and now](../../design/shots/own-sounds.jpg)

## How sure we are

**Nobody has heard them.** They were judged with pictures and with a program that names sounds (CLAP, in `tools/sounds/listen.py`), which had to choose among a dozen names. It is a weak judge: it called most of the old launches "a machine" too.

| Sound | What the program says, before → now | Sure |
| --- | --- | --- |
| Gulls | call by call seagulls 46% → 44%, and an eagle the rest, with the recordings as much as now; beep or synthesizer never among the first four | Rather sure. Single calls may be too clean for somebody who listens closely |
| Monsoon | thunderstorm 2% → 51% | Rather sure, better than before |
| Thunder Gun | electric machine that powers up 95% → 97% | Rather sure |
| Ash Storm | volcano 74% → 28%, storm 16% → 42% | Half. It is strong and dark, but may be more wind than earth |
| Orbital Hammer | rods that whistle down, among other names: 18% → 51%, the fall alone 81% | Half. The first two seconds are plain |
| Tsar Bomb | old propeller bomber, among engines only: 27% → 50%, the flight alone 89%; among all names still "a machine" | Half. The starters may sound made |
| Sunflower | synthesizer 67% → 72% | It is a chord, and it sounds like one. A matter of taste |

**For the owner's ear, in this order:** Tsar Bomb, Orbital Hammer, gulls.

## If one of them does not please: words for a sound generator

One channel, 44.1 kHz, no music, no voices, no silence at the start. The file goes through `tools/sounds/level.py`, then to `game/sounds` as .ogg under the same name. The length must be exact.

**`launch_tsar-bomb0`, 9.0 s.** "Four huge old turboprop engines of a giant bomber start one after another, half a second to a second apart: a short starter whine, two or three coughs of the exhaust, then each catches. From second 3 they run up together to a deep, heavy, slightly beating drone. At second 7 the aircraft passes low overhead, very loud, and its pitch falls; it fades into the distance by second 9. Heard from the ground on an open airfield. Avoid: jet engines, helicopters, small aircraft, a clean synthesizer tone, a siren."

**`launch_orbital-hammer0`, 6.5 s.** "A satellite weapon lets go of metal rods. 0 to 2 s: a large dish turns with a heavy electric motor, with a short, soft burst of radio data under it. At 2.1 s one enormous metal clamp opens with a deep blow that echoes. From 2.2 s three heavy metal rods fall from the sky: a whistle made of air that sinks slowly from high to low, and a rush that grows until second 5.5, then ends without a hit. Avoid: an explosion at the end, cartoon falling whistle, laser, loud beeps, organ tones."

**`launch_ash-storm0`, 8.5 s.** "A furnace deep under the earth is opened. 0 to 1.4 s: hard steam from valves, a stone and iron lid of many tons grinds open. At 1.5 s a deep dull blow. Then a dark volcanic rumble that swells and sinks like slow breath, three times, with falling stones and fine grit, fading from second 6.5. Avoid: fire crackle, screams, animals, whistling wind, a sharp explosion."

**`launch_sunflower0`, 7.5 s.** "Twelve large mirrors open like petals, one each quarter of a second: a soft click of glass and a clear ringing tone, each higher than the last. From second 1.5 light gathers: a warm, wide, bright shimmer that grows until second 5.5 and fades. Beautiful and a little dangerous. Avoid: a melody, bells of a church, a game jingle, harsh laser."

**`gulls`, 50 s, two channels, a loop without a seam.** "A quiet harbour coast from far away. Six short groups of herring gulls with real gaps of three to six seconds: one long laughing call at about 60 m, others at 100 to 300 m, one mew, one short warning, a few hoarse cries of small gulls, spread from left to right. Under it very soft air and far water. Avoid: a large screaming flock, surf in front, boats, people, other birds, anything that begins or ends suddenly at the seam."
