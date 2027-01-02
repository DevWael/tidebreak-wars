# Night, and a look of its own for each coast

Somebody who knows the game should tell the coast from one picture without its name, and a battle at night should be the picture one shows to a friend. Only for the eye: no rule, no save and no match is different. What was there before: [light.md](light.md), [light-and-fire.md](light-and-fire.md), [storms.md](storms.md).

## The start: eight coasts at six hours

The same moment of a battle, which stands still while the hour changes: `tools/hours.py`, `game/HoursRow.cs`.

![Morning, noon, evening, night, storm and storm at night, before](night-and-colour/before.jpg)

Marks of the maker, 1 to 10, before anything was changed.

| Coast | Morning | Noon | Evening | Night | Storm | Storm at night | The weakest thing |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Storm Coast | 7 | 7 | 6 | 5 | 6 | 4 | Navy sea, black land, and the moon lies on the water like torn paper |
| Salt Coast | 6 | 7 | 6 | 4 | 6 | 4 | Golden sand is grey concrete at night |
| Great Delta | 7 | 7 | 6 | 5 | 6 | 5 | The flooded fields are the brightest blue of the night |
| Northern Fjords | 6 | 6 | 5 | 5 | 6 | 6 | Brown land and a milky harbour in the evening |
| Coral Isles | 7 | 8 | 6 | 5 | 6 | 4 | Nothing at night says that this is the south |
| Amber Estuary | 7 | 7 | 7 | 4 | 6 | 6 | At night nothing is amber |
| Ember Island | 6 | 6 | 5 | 4 | 5 | 4 | A volcano, and a night as blue as everywhere |
| Sunken Harbour | 7 | 7 | 6 | 5 | 6 | 4 | Grey sand, and the shallows cannot be told from the deep |

**What they all had:** one evening and one night. The colours of the hours were the same numbers for every map, so eight nights were one navy blue. The lights of ships lay on a harbour as a pale disc. And in a match with changing hours the day began about a third darker than any other day.

## Now

![The same moment, now](night-and-colour/now.jpg)

| Coast | Evening | Night | What belongs only here |
| --- | --- | --- | --- |
| Storm Coast | Copper under a violet cloud | Petrol and moss | A pewter moon on a dark green headland |
| Salt Coast | Apricot, violet shade | Lilac sand | Lilac |
| Great Delta | Persimmon | Jade | Jade water, and red lanterns in the villages |
| Northern Fjords | Rose on brown rock | Cold blue | The green of northern lights on the waves |
| Coral Isles | Peach | Deep blue | **The surf glows,** and so does the wake of a ship |
| Amber Estuary | Honey | Amber land under a harvest moon | Amber, also at night |
| Ember Island | Embers | Black ash, ink-blue sea | A red moon on the water |
| Sunken Harbour | Saffron and teal | Grey ruins | Shallows that stay green in the dark |

- **Each coast has ten colours** in `game/Palettes.cs`: sun, shade, low sun, dusk, moon, dark, the light on the water, the sky in it, the water, the surf, and what people light. A coast that the game has drawn takes those of the map that it is like. The five maps that are only played in missions keep one night for all, in the old colours.
- **No map is darker than another.** The colours of each pair are brought to the same light, so nobody sees less because of the map.
- **Lamps carry the night.** The moon is a sixth weaker and lamps are a third stronger, so what is lit stands out from what is not.
- **The sea is a mirror.** A lamp over water was a pale disc, like a sandbank. Now it is drawn out towards the eye and broken by every wave, gold and dark side by side. The moon no longer lies there like torn paper, least of all in a storm.
- **Rain, snow and sand shine where a lamp is,** and hardly in the dark between.
- **What flies lights the ground below it,** not only where it is fired and where it lands.
- **Lighthouse beams from near** are no grey wall any more.
- **Storms at night** keep the shape of the land.

![Four nights, before on the left and now on the right](night-and-colour/night.jpg)

## From day to night

![Eight steps on the Salt Coast](night-and-colour/hours.jpg)

- It begins with the light of every other noon. Before, a match with changing hours was duller than a match by day.
- **Lamps go on one after the other:** each house when its windows light up, each torch, tank and building at a moment of its own, and in the morning they go out in the same way.
- The last light is red, and lies on the tips of the waves. Then the same lamp is the moon, as before: there is never more than one that throws shade.

## How it works

| File | What it has |
| --- | --- |
| `game/Palettes.cs` | The colours |
| `game/Terrain.Night.cs`, `Terrain.Daylight.cs` | Puts them on sun, moon, shade and sky |
| `hour_road`, `hour_sea`, `hour_surf` in `night.gdshaderinc` | The same for the water |
| `NightView.Turn` | Whose lamp is on already |
| `game/HoursRow.cs`, `tools/hours.py` | The pictures of this page, pairs of two states, and the measures below |

Nothing of it is in the rules. Saves, replays and matches together are as before.

## Two fresh judges

The same 32 moments each time (eight coasts: evening, night, night from near, storm at night), before and now side by side, drawn by lot, and no word about which is which. Marks for look and for how clear it is.

| | Pairs | Before | Now | Prefers now | Same | Prefers before |
| --- | --- | --- | --- | --- | --- | --- |
| **First judge** | 32 | 6.8 and 6.7 | 7.2 and 7.1 | 21 | 2 | 9 |
| **Second judge,** after the repairs | 32 | 6.3 and 6.2 | 7.6 and 7.9 | 29 | 1 | 2 |
| Evening | 8 | 6.9 and 6.9 | 8.1 and 8.4 | 7 | | 1 |
| Night | 8 | 6.6 and 6.5 | 7.8 and 7.9 | 7 | 1 | |
| Night from near | 8 | 5.8 and 6.1 | 8.0 and 8.5 | 7 | | 1 |
| Storm at night | 8 | 5.8 and 5.4 | 6.6 and 7.0 | 8 | | |

- **The first one helped most.** The sea of Ember Island was red like the sky, and read as mud. The low sun made every evening sea brown and the sand pink. Both are out: a sea is never warm, only what glitters on it.
- **What lost with the second:** Salt Coast from near (too violet) and Ember Island in the evening (red ground beside red tanks). Both are calmer now, and nobody has judged that again.
- **Both saw eight different coasts** without being told how many there are. At night and from near, three round bays with the same layout are still easy to confuse: Coral Isles, Amber Estuary, Ember Island.
- **Still named:** glitter in a storm is busy, blue tanks on blue snow in the Fjords are weak, and white winter coats show little of a side from near.

## Measured

`tools/hours.py --measure=1`, in steps of CIE Lab: 2 is just to be seen. Eight coasts from the usual height.

| | How far two coasts are apart in colour | How far units stand out from the ground |
| --- | --- | --- |
| Noon | 7.9 → 10.4 | 35.5 → 35.1 |
| Evening | 6.4 → 11.7 | 33.5 → 32.6 |
| Night | 5.0 → 15.2 | 30.7 → **32.7** |
| Storm at night | 7.7 → 11.3 | 26.8 → **28.3**, in the snow of the Fjords and the Estuary too |

In the evening units stand out 3 % less than before, because the sand is less yellow beside blue tanks. The judge saw it the other way round (6.9 → 8.4 for clear), because the sea is clearer.

## What it costs

`tools/costs.py`, Storm Coast, a battle of 300 and a storm at night, each state alone on the machine.

- **High, Medium and Low: nothing more.** Looks, drawn points, clear layers, corners, triangles, drawings, bytes and memory are the same within 1 %. The table of High says 19 % more looks, and that is a mistake of the count: in the state before the units were missing in it (0.02 of the picture in place of 0.40). Every other shader has the same numbers.
- **No new light, pass, picture or look for a point.** New are three colours for the shaders, and one look for each corner of a raindrop.
- **Processor,** storm at night, three times each in turns: 5.27 ms before, 5.35 ms now; battle by day 2.15 and 2.17. The runs differ by more than that (4.79 to 5.88).

## On a screen with HDR

Two coasts with the copy of the engine that believes in a screen with four times white ([light.md](light.md)): in the evening, at night and in a storm at night **0.1 to 0.4 %** of the picture is above white, the brightest point 3.6 to 4.3 times. It is lamps, fire and the glitter of sun and moon. Middle tones are 3 to 6 of 255 away from the picture without HDR. Drops in the light of a lamp and glowing surf end at white.

## Decisions

- **Lamps, not a brighter night.** Each coast has the same amount of light, and it is a little less than before.
- **The sea is never warm.** One evening with a red sea was enough: one did not see where the land ends.
- **Red lanterns stand only in villages.** On a base they would look like the enemy.
- **Villages are dark where there is a fight.** That was so before: people put out their lamps and go.

## Not proven

- **No graphics card and no HDR screen** has shown this. Costs are counted, and the pictures come from the software renderer.
- **In motion** nobody has seen it: the change of hours was judged by its maker, from eight pictures.
- **The last colours** of the Salt Coast at night and of Ember Island in the evening came after the judges.
- **The simple renderer** (`gl_compatibility`) gets the same colours, but only the tests have drawn it.
- **Coasts that the game draws** take the colours of the map that they are like. No picture of one was looked at.

## For later

- Three round bays look alike from near at night.
- Blue tanks in the snow of the Fjords.
- Nights for the five maps of the missions.
