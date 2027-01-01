# The inspection

One tool takes the same pictures of every unit and building, and judges who have never seen them give marks. It is the measure for the long run: [../long-run.md](../long-run.md).

- **The second inspection,** January 1: [second.md](second.md). What the rounds since then have brought, and the ten jobs that would help most. The numbers below are those of the first.
- **Marks:** [pieces.md](pieces.md). **The worst thing of each piece, and what would help most:** [found.md](found.md). **The worst fifty, in the order of the work:** [worst.md](worst.md).
- **What a sheet looks like:** [first.jpg](first.jpg).
- **Pages and panels:** [pages.md](pages.md), with the worst fifty first. See below.
- **Coasts:** [coasts.md](coasts.md), all marks and the worst fifty places. See below.

## How to take a sheet

```sh
. /opt/tidebreak/env.sh
tools/inspect.sh FOLDER halberd bastion       # names as in data/game/units.csv
tools/inspect.sh FOLDER                       # everything: 175 pieces, about 75 minutes
tools/inspect.sh FOLDER --missing             # goes on after a stop
QUIET=1 tools/inspect.sh FOLDER halberd --only=grass     # no build and no import, and only the pictures on grass
```

FOLDER gets one sheet for each piece, and the single pictures in FOLDER/pictures (960 x 540). Keep the folder of before: the same names from a second folder are the after.

## Rows of six, for what moves

Nobody sees life in two stills. `tools/inspect_rows.py` takes six pictures of each move:

```sh
. /opt/tidebreak/env.sh
python3 tools/inspect_rows.py FOLDER skiff-lancer foundry     # the game has to be built already
python3 tools/inspect_rows.py FOLDER --missing                # goes on after a stop
```

- **Doing nothing:** six pictures in 4 seconds. **Starts, turns, stops:** six in 1 second each. **Buildings:** six while they are put up.
- **It counts as well.** The piece stands once more alone before one plain colour. `counted.csv` says how many of its points change in those 4 seconds. A point has changed when one of its colours moves by more than 12 of 255.
- The questions for these sheets are in [judge-rows.md](judge-rows.md).
- `--game=FOLDER` takes the pictures in the game of another state, for then and now.

## What is on a sheet

| Pictures | From where | Question |
| --- | --- | --- |
| Front, behind | 15 m from its nearest side, High, with the shapes of the photo mode | 1 |
| From 205 m | The camera of the match. One point of the picture is one point of a screen with 1440 lines | 2 |
| Does nothing, 4 s later | From the side, the same place twice | 3 |
| Starts, curve | 0.35 s after it begins to move, and 1.3 s later. Buildings: how they are put up | 4 |
| At night, night from 205 m, on sand, on snow | Storm Coast, Salt Coast, White Sea. Ships lie in deep water there | 5 |
| Shot, five moments | 0.05, 0.13, 0.27, 0.5 and 1 s after the first shot, from behind it, with the target. What has no weapon is seen falling instead: 0.1, 0.4, 0.9, 1.8 and 3.5 s | 6, 7 |
| Half broken | 42% of its health, after 2.5 s. | 7 |
| In the menu | The picture of its card | 10 |

## Decided

- **Always the same place and the same light.** The tool looks for the most even open place far from trees, houses and glowing salvage, and it always finds the same one. The camera stands 30 degrees beside the sun. After each piece, craters, tracks and wrecks are taken away.
- **The coat of its own country,** and the USA and Russia for what everybody has. The companions of a country (dogs, balloons, snow) stay away.
- **Left out:** the 6 parts of the walking island, which only stand on the island, and the Boar and the Stork on the ground, which are bodies for the rules that nobody sees. A line in [pieces.md](pieces.md) is a question that does not fit, an empty place is not marked yet.
- **Enough power:** each side has four power plants more, or the big buildings would stand there with their lights off.
- **A submarine is photographed when it has gone down** to where it lies in a match: only tower and gun are seen. That is what a player sees, so it is what counts.
- **Two programs at once,** not four: each takes up to 4.3 GB, and with three the computer stopped one of them. What is lost is taken again by itself.
- **The place keeps away from fields, walls, trees and gold.** Since the second inspection the tool asks the plan of the land for them, so the place is not that of the first. It also waits until nothing burns before a piece starts.
- **The clock stands still for each picture,** so a slow computer gets the same pictures as a quick one.
- Aircraft that cannot stand still are photographed in flight; the camera turns with them.

- **A small wreck can stay beside the next piece.** Seen once after the last merge (Sun Chariot after Halberd). It does not belong to the piece.

## The marks

20 judges, each with a clean head, had nine to thirteen sheets, mixed from all kinds. They knew only the questions in [judge.md](judge.md). Each of the first twenty pieces had two judges, all others one.

What the judges wrote is in `docs/long-run/judges`. With a new file there, `tools/inspect_marks.py` writes the three lists again; marks for sound, use, hits and falls stay as they are.

**How often a player sees a piece** is counted: 16 matches of 2 against 2 with computers (Hard, Great Delta, 30 minutes), 64 players. [built.csv](built.csv) has how many one player builds. It is what computers build, on one coast, so ships and heavy tanks may be too low. The six pieces of the brief count full for that reason.

| Question | Mean of 175 | Two judges apart by |
| --- | --- | --- |
| 1 From near | 5.9 | 0.6 |
| 2 From above | 6.1 | 0.5 |
| 3 Doing nothing | **3.2** | 0.5 |
| 4 Movement, or being put up | 4.4 | 0.4 |
| 5 In the world | 4.4 | 0.3 |
| 6 Shot | 5.6 | 0.8 |
| 10 In the menu | 7.3 | 0.5 |

Two judges were never more than 2 apart. A difference under 1 therefore says nothing about a single piece.

**What the marks do not say**

- Hits and falls (7), sound (8) and use (9) are not marked. The pictures of falls and of the half broken piece are on the sheets.
- Movement is judged from two still pictures, so it is only a first mark.
- The pictures for the marks were taken before the new daylight, grass and ground came in. The marks for "in the world" are the first to look at again.
- 13 of the 16 counted matches were not finished after 30 minutes, so what is built late counts too little.

## What comes back in many pieces

One repair here helps more than ten single pieces.

| What | Where | What is known |
| --- | --- | --- |
| **Nothing moves at rest** | Nearly all, the weakest question by far | The two pictures 4 s apart are the same. Crew in the hatch, a turret that looks around, lamps, fans, aerials |
| **Buildings come down from the sky, finished** | All buildings, named for about 50 | `BuildingModels.Draw`: 22 m above, in the first moments |
| **Light at night does not reach what is near** | About 60 | Windows, fires and glowing balls shine, but not on ground and wall |
| **No snow on roofs, no dust in the desert** | All; named for about 25 | The same picture on grass, sand and snow |
| **Shots of rifles are drops as big as a man** | Riflemen, Conscripts, Summit Guard, Sky Trooper | Checked in a real fight: the same. A thrown charge of the Wind Rider makes the flash of a rocket |
| **A flash ends in a straight line at the ground** | About 20, most of them buildings that fall, 0.1 s | The sheet of light is cut by the ground. It needs a soft edge where it meets something |
| **The body leans, the wheels stay** | 11 with wheels, at the start: Mule, Steppe Raider, Markhor, Cuirassier, Sun Chariot, Gold Runner, Wagon Fort, Lightkeeper, Refractor, Gun Truck, Crossing Rig | `UnitModels.Weight.cs`: up to 11 degrees around a line 1.6 m under the ground. On wheels about half would do |
| **No line where the hull meets the water** | 17 ships and boats | No foam, no wet edge, and little wake at the start |
| **The sea at night is white from above** | 8 ships | The road of the moon in `water.gdshader`: right in the middle of the screen, where one looks |
| **The lamp shines from the air** | About 15 | The cone on the ground begins beside aircraft, and the searchlight of small towers has no lamp |

## The pages and panels

`tools/inspect_pages.py FOLDER [NAME ...]` takes every page and about 70 moments of the battle: English and Arabic at 1920 x 1080, and both at 1280 x 720 with the largest letters, on one sheet. All of them take about two hours. Eight judges with a clean head had about 22 sheets each, a ninth the nine sheets of army, fleet, patrols and replay that were taken later; all had the questions in [judge-pages.md](judge-pages.md). What they wrote is in `docs/long-run/judges-pages`, and `tools/inspect_page_marks.py` makes [pages.md](pages.md) of it.

![One sheet: a building is placed while the pointer rests on another one](page-sheet.jpg)

| What comes back | Where | What is known |
| --- | --- | --- |
| **The gold light of the guide is missing in Arabic** | All moments with a hint: base, unit, structures, short, allies | Neither the wanted picture, nor the tab, nor the vent on the small map is lit, and the arrow on the land stands beside the vent. In English all four are right. `Guide.Light` seems to draw at the places from before the page is turned round. **Repaired** |
| **The card of a building lies over the line that says how to place** | place-locked | All four pictures. Seen again by me. **Repaired** |
| **Words beside the controller are cut** | pad-actions, controls, pad-place | English, largest letters: "Hold: All on th", "Hold: attack-". In Arabic the line at Y is shrunk until nobody can read it. **Repaired** |
| **The last row of a list is cut through its words** | saves, saves-other, saves-damaged, saves-name, replays, replays-other | Largest letters. Whole rows only, or a soft edge. **Repaired** |
| **With the largest letters the countdown of a strike becomes "+1"** | late-base-night, late-army-night, shared | The 15 seconds until the bomb are what one must see. **Repaired** |
| **The top bar lies over the giant and the walking island** | isle-kneels, isle-walks, isle-wakes, late-giant | Largest letters. The camera could look a little higher |
| **The alarm picture lies over the line of the tide** | late-base-night, isle-heart | It squeezes the word for low water |
| **Arrows that point the wrong way in Arabic** | home, defeat, rival-lost (play); options, graphics, start-country, record (double arrow); own (undo) | The play sign beside words should point where one reads. Undo and redo are a matter of taste |
| **The same thing said twice** | rebuild, rebuild-place, rebuild-work, loading-teams and -eight ("You" twice), pad-buttons, sound (chart and sliders), rivals (flags three times), start-survival, start-isle | The weakest question of all |
| **Large boxes with little in them** | saves-empty, replays-empty, own-all, plan-loading, missions, base (one flag), language | |
| **The best moment is small** | victory-medal, victory-medals, victory-best | New medals are a tiny row among lines of text |
| **"Wait for me" when one is ready** | All pages of a guest | Six of eight judges stumbled over it: it reads like "you are not ready". A button that says what one is would do |
| **One lonely word on the last line** | About 30 pages, most of them what a general says | One rule in the text box could end it: never one word alone |
| **Tiny words** | Under Quick Match, version and links on the home page, sides in the wave box | The line under Quick Match is cut in Arabic with the largest letters |
| **In Arabic the needle of the tide touches the word for low water** | patrol-circle, patrol-escort, patrol-planned, patrol-there-and-back | Seen again by me |
| **In Arabic the number of buildings one has seen is tiny** | replay-team | The word beside it takes the room |
| **In Arabic the tabs of the groups run from left to right** | army | The cards below them run from right to left |
| **The mark at the end of a replay hides under the handle** | replay, replay-mark, replay-team | |
| **On the conquest map nothing says whose turn it is** | coast, coast-stand, coast-news, coast-fallen | The panel also covers the land it speaks of |

**What the marks do not say**

- Movement, sound and the way with keyboard or controller: stills cannot show it.
- A judge sees a page without having come to it. "What do I do here" is therefore a little too low on pages one reaches with a purpose.
- "Hook Island" in Arabic is no fault: it is the name a player gave to a coast of his own. "Your first victory" beside "12 wins in a row" comes from the made up numbers of the pictures.
- Not on sheets: the armoury of the countries, the photo mode, the films, the last page of an evening, and small windows that ask before something is lost.
- The four pictures of allies from far away have no marks: they show the same panels as those from near.

## The coasts

`tools/inspect_coasts.py FOLDER [COAST ...]` takes eight places of each of the 13 coasts at noon, in the evening, at night and in the worst weather it has: 416 pictures in about two hours and three quarters. The places come from the map file, so they are the same every time: home, harbour, the great place in the middle (also from near), a shore from near, all from high up, and harbour and shore once more at Flood. `--lacking` takes only what is not there. Two judges with a clean head had six and seven coasts and the questions in [judge-coasts.md](judge-coasts.md). What they wrote is in `docs/long-run/judges-coasts`, and `tools/inspect_page_marks.py` makes [coasts.md](coasts.md) of it.

Means of the marks: own 7.2, sea 6.8, light 6.7, clear 6.2, land 5.9, storm **5.0**.

![The two mistakes, the two things that come back most, and the best coast](coast-sheet.jpg)

| What comes back | Where | What is known |
| --- | --- | --- |
| **Dust and mist lie on the sea as solid clouds** | sunken, salt-coast, nile-delta (brown), white-sea (grey) | A mistake, seen again by me. One sees neither water nor shore, and ships seem to stand in a field of clouds. Seven of the worst seventeen places |
| **The light in the windows is torn into yellow patches** | fjords: fort, tower and houses, evening and night | A mistake, seen again by me. It lies over stone, planks and roofs. At noon the roof of the near house has pale patches at the same places |
| **A storm of rain is only a grey veil** | bay, coral, ember, great-delta, storm-coast, malacca, wadden-sea | It takes colour and shade away and gives nothing back. Wanted: a darker sky, wet shine, puddles that mirror, rain one sees from above |
| **The ground of the home is one wide, empty, blurred plain** | All 13, worst on ember, sunken, coral, estuary | It is what a player sees longest. Tufts, stones, tracks and small rises, without taking room to build |
| **The evening is brown and not golden** | home of bay, coral, ember, estuary, fjords, great-delta | No long shade on the plain, because nothing stands there |
| **At night the ground is one dark tone** | home of ember, coral, nile-delta, salt-coast; middle of wadden-sea and estuary | Moonlight that shows slopes and edges |
| **Forts are dark at night** | sunken, estuary | A few lamps at the gate and on the walls |
| **The yard in a fort is empty** | coral, ember, estuary, great-delta | Paths, stalls, stacks of wood |
| **Hard edges** | bay (shallow water ends in a square), great-delta (sand and field), nile-delta (cliff and ramp, white water), wadden-sea and storm-coast (ploughed field shimmers) | Look at them one by one |
| **White spots on dry land in the evening** | estuary, great-delta, storm-coast, wadden-sea, ember | The low sun shines on the ground as if it were wet |
| **The beam of the lighthouse is hard** | salt-coast, storm-coast, white-sea | It ends as if cut, and lies on the ground like a strip |
| **The ice repeats** | fjords, white-sea | Seen from high up |

**What the marks do not say**

- Stills: wind, waves, rain and the rising water move in the game. A storm is a little better than its mark.
- The pictures show the coasts as they were before the last joining with the shared branch on 31 December.
- Each coast was seen by one judge only, so one point more or less between two coasts means nothing. What several coasts share does.
- The pictures come from a renderer without a graphics card, at the quality High.
- On coral, ember and estuary seven pictures of the shore at Flood were missing for the judge, because the match had been won just before. The tool takes them earlier now; they are taken again, without marks.

## Repaired on the way

- **Units, buildings, walls and shots were gone along the eastern 90 m of a large coast** when one looked along the ground, and in a strip in the south. The box in which the engine looks for them ended before the map did (`Landscape.Field`). Found because an extractor was missing in its own picture.
- **In Arabic the gold light of the guide** lay beside what it meant. The card of the hint is turned round for Arabic, and the light was painted on the canvas that was still turned. The picture, the tab, the vent on the small map and the arrow on the land are right now, and the part `guide` looks at it in Arabic.
- **The card of a building** no longer covers the line that says how to place: it stands above it.
- **Words beside the controller** go in two lines where one is too narrow, in every language, and never get smaller than one can read.
- **Saved matches and replays** end below a whole row at every size of the letters.
- **The countdown of a strike** keeps its time where there is room for one weapon only: two weapons share the place, the own one above, the first of the enemy below with a red line.
- **The pictures in the menus** were cut off or too small, because the distance of the camera was chosen for each by hand, and the build menu then cut another third off, above and below. `tools/portraits.sh` now measures the outline of each piece and moves the camera until all of it is in the picture. The pictures are twice as wide as high, `game/PortraitFrames.cs` (written by the tool) knows where the piece stands, and every tile takes the part that shows it whole. A new model needs no numbers. All 191 are taken anew in the coat that is worn on the field. Together they are as large as before, 6.4 MB. The lava of the Casting Pit glows, and the two giants stand before the same evening as all others. After `tools/portraits.sh` the game has to be built once.

![Before and now, as the build menu shows them](menu-pictures.jpg)
