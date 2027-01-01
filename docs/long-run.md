# The long run: every piece of the game, one after the other

Written December 31, 2026, after two orders of the owner on that day:

- When the list of today is finished, test every small part of the game and improve it: every building, part, drawing, unit, movement, map and menu, and the speed. It may take long.
- Make graphics that impress on a Mac with M1 Pro. GTA 6 is the direction for care and speed, not a copy: what counts is **the level of detail in our game**.

The lists of all pieces with a place for each mark are in [long-run/pieces.md](long-run/pieces.md). This page holds the way of working, the order and the ideas. A thread that takes a piece writes its marks there.

## What a piece must pass

A piece is a unit, a building, a movement, a coast, a page or an effect. It is finished when all of these are true.

| Nr. | Question | How it is checked |
| --- | --- | --- |
| 1 | **Near:** does it hold a look from 15 m? Panels, bolts, hatches, glass, cloth, dirt where water runs, bare metal where hands and boots go | Sheet from near, judged by somebody who has not seen it before |
| 2 | **From the height of play:** does one know it in a second, and does it look like real material? | The same sheet from 205 m |
| 3 | **It lives when nothing happens:** crew, lamps, fans, flags, smoke, antennas that sway, a gun that looks around | A film of 8 seconds |
| 4 | **It moves with weight:** starts, brakes, leans, rolls, sinks into mud, throws up dust, spray or snow | A film of a start, a curve and a stop |
| 5 | **It touches the world:** its shade, tracks, wet hull after high water, dust in the desert, snow on the roof | The same piece on sand, mud, snow, in rain and at night |
| 6 | **It fires, and one sees with what** | Slow film of one shot |
| 7 | **It is hit, damaged, and falls** in its own way | [next/hits.md](next/hits.md) |
| 8 | **One hears it:** engine, shot, answer, fall | `--soundtest` and the list of sounds |
| 9 | **It is useful:** there is a reason to build it, and an answer to it | Counted matches |
| 10 | **It is clear:** picture in the menu, card, marks, name in all 13 languages | Page test |
| 11 | **It costs no more than allowed:** triangles, looks into pictures, ms in the speed test | `--budget`, and the Mac |
| 12 | **It does nothing silly:** gets stuck, turns on the spot, shoots at a wall, stands in the sea | A drill for each kind of movement |

**Marks** are 0 to 10. The goal for each picture question is 8, given by a judge who sees before and after without knowing which is which. A piece below 6 comes first. A piece that does not become clearly better keeps its old look.

**The rule of small things:** each piece gets at least three details that one finds only when one looks for them, and none that disturbs from the height of play.

## Where the time of a picture goes on the M1 Pro

What we know from the Mac of the owner: about 7 ms always, and about 9.5 ms for each million points at High, 7 at Medium, 4 at Low (version 0.13; High with 1440 lines took 28 ms in 0.18). So **points are expensive and triangles are cheap**. The game asks for more in each point than it has to: the ground looks into pictures up to 45 times for one point, the sea 32 times. More detail and more speed therefore have the same first step.

The chip has no part for light rays; the M3 is the first Mac with one. What rays would give, we work out before, in Blender, and store it.

### Foundations: they make room

| Nr. | What | Why it brings much | Proof |
| --- | --- | --- | --- |
| F1 | **Ground painted once.** The ground near the camera is put together into large pictures when it comes into view, then only read | From up to 45 looks to about 6 for each point. The room pays for everything else here | Same picture side by side, budget, speed test |
| F2 | **Light worked out in Blender.** For each coast the light that comes from the sky and from walls and cliffs, stored in a coarse grid | Soft light in yards, under bridges, between houses, as with rays, for one or two looks | Before and after at noon, in the evening, at night |
| F3 | **Shade that is kept.** What does not move throws its shade into a picture that stays; only what moves is drawn anew | Sharper shade for less | Speed test |
| F4 | **What is hidden is not drawn:** behind cliffs, below clouds, under panels | Fewer points | Count of drawings |
| F5 | **Smaller picture, sharper result.** Rotors and turrets tell the engine how they moved, then Apple's way over several pictures can be tried again ([light.md](light.md)) | The largest single gain for 4K, about half the points | No ghosts at rotors and guns, on the Mac |
| F6 | **A speed test for each part** that names ms for ground, sea, units, shade, light and smoke | Without it nobody knows what helped | Report of the owner |

**The goal in numbers:** High at 1440 lines from 28 ms to below 17 on the M1 Pro, with all details below switched on. Until the Mac has measured it, nothing is called done.

### Detail: what one sees

| Nr. | What | Notes |
| --- | --- | --- |
| D1 | **Skin of machines:** fine relief, scratches, rust in seams, oil, chalk marks, stencils, tow ropes, canvas, spare tracks | Large surfaces share pictures of small detail that show only from near |
| D2 | **Machines remember:** mud from the shore, salt after the sea, dust of the desert, snow, soot at the muzzle, dents after a battle | One picture of dirt for all, a few numbers for each unit |
| D3 | **Fire and smoke from a real flow,** worked out in Blender and played as pictures, lit from the side where the sun is | The step that games of today make; cheap, because it is only pictures |
| D4 | **Ground from near:** stones, grass, shells, puddles, tyre tracks, dry cracks, foam lines, wet sand that dries | Together with F1 |
| D5 | **The sea:** waves of all sizes, light through the crests, foam that stays and breaks up, the bottom seen through shallow water with moving light, wakes that meet | It is what only this game has |
| D6 | **Plants:** leaves that let light through, wind in gusts that one sees run over a field, bent grass where tanks went | Far trees as pictures |
| D7 | **Buildings are at work:** people on ramps, cranes that lift something, furnace light on walls, laundry, birds that fly up at a shot | Each building tells what it makes |
| D8 | **Villages:** streets with things in them, boats, nets, market, shop signs in the language of the coast, windows that go dark when the battle comes | |
| D9 | **Sky and weather:** clouds that throw shade, rain on metal, drops that jump, wet roofs, lightning that lights the sea, morning mist in valleys | |
| D10 | **Night:** each lamp lights what is near it, headlights in dust, tracer fire that lights the ground | |
| D11 | **Camera and colour:** a look of its own for each coast and hour, a little depth in films, shaking only for what is large | |
| D12 | **Soldiers:** different bodies and packs, hands that hold the weapon rightly, they take cover, help each other, look up at aircraft | |

## Order

Each update takes one foundation, one kind of pieces and one place. An update goes out when its full test has passed.

| Update | Foundation | Pieces | Place and pages |
| --- | --- | --- | --- |
| 0.29 | F6 speed test for each part; **the inspection:** a sheet and marks for every piece, worst first | Hits and falls of units and buildings, power bar | Settings for keys, mouse, controller |
| 0.30 | F1 ground painted once | The 16 vehicles and tanks one meets most, D1 and D2 | Storm Coast with D4 |
| 0.31 | F2 light from Blender | Buildings of NATO, D7 | Great Delta; match panels |
| 0.32 | D3 fire and smoke | Buildings of the Soviet Union, all shots and explosions | Northern Fjords; set-up pages |
| 0.33 | D5 sea | Ships, boats, wakes, landing | Salt Coast; home page |
| 0.34 | F3 and F4 shade and hidden things | Aircraft, D9 | Wadden Sea, White Sea; missions |
| 0.35 | F5 smaller picture | Soldiers, D12 | Nile Delta, Malacca; together |
| 0.36 | whatever costs most then | Defences and walls | Coral Isles, Amber Estuary, Ember Island |
| 0.37 | | Giants and the eleven big weapons | Sunken Harbour, Bay of the Mount, walking island |
| 0.38 | | D6 plants, D8 villages, animals | All coasts once more, side by side |
| 0.39 | | D10 night and D11 colour | All pages once more, side by side |
| 1.0 | | Everything below 8 | A whole evening of play from the first start to the last page |

Marks from the inspection may change the order: what is worst and seen most often comes first. After 0.32 everything is looked at a second time ([next/inspection-two.md](next/inspection-two.md)): the marks are older than the large rounds of December 30 and 31, and the next jobs follow the new ones. The second look is done: [long-run/second.md](long-run/second.md), with the ten jobs that would help most.

## Movement

Every way of moving gets a drill in the armoury with a film: start, curve, stop, slope, bridge, gap, crowd, and the change between land and water.

- **Land:** tracks run as fast as the ground goes by, wheels turn on their own, springs give way, the hull dips when it brakes and when it fires, dust by ground.
- **Hover:** the skirt breathes, leans into curves, spray over water and dust over sand, a soft stop.
- **Ships:** roll and pitch by the size of the wave, lean outward in curves, a wake that stays, the bow lifts at speed, they ride at anchor.
- **Aircraft:** lean before they turn, rotors that start and run down, take-off and landing with weight, contrails, shade on the ground.
- **On foot:** feet that do not slide, a run with a pack, climbing, wading, falling into cover.
- **Way-finding:** groups arrive in order, nobody turns on the spot, tanks do not block a bridge, ships do not queue in front of a harbour.
- **Every special ability** (31 of them) shows what it does without words.

## Pages and panels

For each page: does one know in 3 seconds what to do, is there anything to leave out, does every button answer with movement and sound, do keyboard, mouse and both controllers reach everything, does it fit in 13 languages and right to left, and is its picture good enough to stand alone. No helper lines.

## Rules of the game

- **Each unit has a job.** Counted in many matches: how often it is built, what it destroys for its price, what beats it. What nobody builds is changed or gets a new job.
- **The computer** uses each of them, and one sees a plan behind what it does.
- **Each coast** has a place that decides matches, and it changes with the sea.
- **First ten minutes, middle, end:** no empty minute.

## How it is done

1. **Inspection first.** One tool takes all pieces, makes the same pictures of each, and fresh judges mark them. The list of the worst fifty is the work list.
2. **Two at a time by the same hand:** the piece and its neighbour of the other union, so that they stay a family.
3. **Before and after,** always from the same place with the same light. The owner sees the best pairs of each update.
4. **Measured each time:** budget here, speed test on the Mac of the owner once for each update. What costs more than it brings goes out again.
5. **Full test before each update.** Saves of the same version stay readable.
6. **Four or five threads at once,** fewer when the quota runs low.

## What only the owner can tell

- One speed test for each update (Settings, Graphics, Speed test), and the report.
- Which before/after pairs are liked, and which are not.
- What still feels wrong in play.
