# The ground

December 31, 2026. Step F1 and D4 of [the long run](long-run.md): the ground is painted once and then only read, and the room that this gives goes into what lies on it.

![Storm Coast before and after, from 15 m and from 205 m](long-run/ground-first.jpg)

## Painted once

What does not change while one plays is the colour of the map, the grains of up to three materials, and their bumps. The ground worked that out anew for each point of each picture. Now the graphics card paints it into **pages** when a part of the ground comes into view, and the ground only reads them.

| Part | Where |
| --- | --- |
| Which pages are needed, which are there, and where they lie | `game/GroundPages.cs` |
| Paints one page, on the graphics card | `game/ground_paint.glsl` |
| What is painted, one text for both ways | `game/ground_paint.gdshaderinc` |
| Stones, shells, leaves, blades, cracks, ripples | `game/ground_near.gdshaderinc` |
| Reads the pages | `game/pages.gdshaderinc` |
| The ground as a battle shows it | `game/ground_pages.gdshader`, and what both have in common in `ground_whole.gdshaderinc` |
| The ground worked out for each point, as before | `game/ground.gdshader`: the simple renderer, a camera under water, and `--live` |

- **A page** has 256 x 256 points and a second picture of half the size. The finest has 128 points for each m and covers 2 m, the next 4 m, and so on over ten levels.
- **A coarser page lies under each finer one.** So there is always something to show. After a jump of the camera the ground is soft for some pictures and then sharp.
- **A few pages for each picture:** 12, or 6 of those from near, which are dearer. What lies beside the view is painted before one gets there.
- **What changes stays outside:** the sea, wet sand, pools, tracks, snow, ash, clouds, lamps, fog. Burnt ground was always a thing of its own (`Scars.cs`).
- **No program is made in a battle.** The one that paints is made in the menu, at the latest while the match loads.

### Counted here

| What | Before | Now |
| --- | --- | --- |
| Looks into pictures for one point, every branch taken (`--budget`) | 45 | 23, limit 26, with [the light from around](ground-light.md) |
| Dry ground in sight, one material | 17 | 13 |
| The border of three materials between two patches | 27 | 13 |
| Memory of the graphics card: up to 1100 lines, 1440, 2160 | | 165 MB, 227 MB, 330 MB |
| Pages that a view needs, Storm Coast with 1440 lines: 205 m, 55 m, 330 m | | 202, 262, 260 of 352 |
| The same with 2160 lines: 205 m, 55 m | | 374, 444 of 512 |
| Pictures until all is sharp after a jump, 1440 lines | | about 17 from 205 m, up to 44 from 55 m |

**The same picture:** before anything was added, four places of Storm Coast (205, 60 and 12 m, and a shore) were 1.0 to 1.5 of 255 apart on average.

The same in all weathers, `--live` against `--bare-ground` (the pages without what was added), 960 × 540, average distance of 255:

| | from 205 m | from 60 m |
|---|---|---|
| Shore while the water falls (tick 8500) | 0.50 | 1.09 |
| Night | 0.76 | 1.38 |
| Rain (its drops fall elsewhere in each run) | 0.38 | 0.99 |
| Snow, White Sea | 0.37 | 0.52 |
| Before a jump of the camera over 1.2 km, and the five views after it, with `--bit-by-bit` | 1.26, then 1.01 to 1.06 | |

Single points differ by up to 176, where a drop, a wave or a unit is elsewhere. The first pictures right after a jump are softer than that, because only the coarse page is there yet; there are no holes.

The brief hoped for about 6 looks. 4 of the 12 that were left are the soft edge of the fog, and one each goes to the form of the ground, the list, two pages, two large swells, tracks, and the shadow of clouds.

The processor needs 0.4 to 0.8 ms for a picture in which pages are painted, with 2160 lines on the machine of the cloud, and nothing while the camera stands still and all is there. The first picture of a match took 46 ms, behind the loading screen. A match loads as quickly as before.

**Seen on** Storm Coast, Northern Fjords, White Sea and Nile Delta, near and from the usual height. `tools/shaders.sh 2` finds no shader made in a battle at High.

### The usual view, and the grass

![Before and now](long-run/grass-and-usual.jpg)

`game/ground_wide.gdshaderinc` gives the ground what one sees from 205 m. It is worked out once for each page (37 more looks at pictures for each point of a page), so a picture costs no more than before:

- Open meadows are fresh green with bluish drifts, some houses wide. Dry grass has a cause: it stands on slopes and near what is bare, and its border is made of tufts. The brightness changes by some hundredths only.
- Where the green ends, at a way, a yard or a beach, there is a trodden strip and a narrow dark seam on the green side. The ways themselves stay as light as they were. Each map builds its ways of another material, so the end of the green is what counts, not the name of the material.
- The foot of a slope is darker, its upper edge lighter.
- The highest water leaves a torn line of weed on open ground, and an older, thinner one above it.
- Tracks (`Trails.cs`): each pass of a tank leaves about 20 of 255 for good (5 for each tick, about four ticks over a point), 88 at most, so ways that an army takes again and again are seen for the whole match. Not below the highest water: there the sea takes them. The trodden yards around buildings were there already.

The simple renderer and a camera under water show the ground without these things.

The tufts (`tools/blender/nature/others.py`, `meadow`, `bent`, `flowers`) were single triangles, 20 cm wide, and the flowers 30 cm stars. Now a leaf is two triangles with a narrow foot, a bow and a thin tip; the flowers have five petals, an eye and a stem, and are 17 cm wide. All of grass and flowers has 176,000 triangles; it had 177,000. `undergrowth.gdshader` gives the tufts the same kinds of green as the ground, a dark foot in the colour of the ground, and a wind that bends the tip and not the foot.

A judge who did not know which picture was new gave the grass 6 (before: 3.5) and the usual view 6.5 (before: 6.5). What the judge named was repaired after that: tufts now grow from one root with a foot in the colour of the soil, the brown patches in open fields are gone. Nobody has judged that again; the goal is 8.

**For who changes the painter:** Godot does not notice a change in a `.gdshaderinc` that `ground_paint.glsl` includes. Change the `.glsl` too, or delete its import. If it does not compile, the game shows the old ground without a word; the self-test (`wild`) looks for that now.

### The fog in one look

Ground and sea looked four times into the picture of the fog for each point, so that its borders are round. `FogSmooth.cs` lets the graphics card mix these four once, into a picture with one point for each 2 m, and only when the fog has changed. Ground and sea now look once. With a border of clouds, land seen before and land in sight, the two ways are 0.08 (205 m) and 0.13 (110 m) of 255 apart on average. The simple renderer, and a card on which the program cannot be made, look four times as before. `--fog-each-point` does that too, to compare. The budget counts the one look beside the four, though no point takes both, so its limits for `ground` and `water` went up by one.

### If painting does not work, and how to compare

The game goes back to the old ground by itself when the painter does not compile, when it cannot be made ready, when the graphics card does not give the memory, and when it takes every order and yet paints nothing (the first page is looked at once for that). It writes one line about it and never tries again until the next start. Each of the four was forced here on Storm Coast with `--fail-paint=shader`, `pipeline`, `memory` and `empty`: each picture is the same as with the old ground, 0.00 of 255. What this does not find is a painter that paints something wrong.

**On the Mac, in one minute:** `tools/play.sh -- --old-ground` plays with the old ground, `tools/play.sh` with the new one. Only the ground changes; the grass and the light are the same in both.

### Only the Mac can tell

- How many ms the ground costs now: the row "ground" in [the table of the speed test](speed.md#the-table).
- What painting costs while the camera moves: in the same report "a jump of the camera: new ground is painted". Should it be too much, lower `EachPicture`.
- That it runs with Metal at all. It has only run with Vulkan and a renderer without a graphics card.

## From near

Each material has its own mix of six kinds of things, in the tables at the end of `ground_near.gdshaderinc`: stones with broken sides in three sizes, shells, leaves, blades of grass, plates of dry ground with cracks, and ripples. Each has a height and leans, so the sun lies on one side of it.

- **Water knows how high they are.** It stays in ripples and cracks, stones stand out of pools and dry first.
- **The last waves leave lines of foam** that break up and go.
- **From the usual height it is calm:** what is smaller than about two points fades out.
- **It costs nothing for each picture,** only when a page is painted.
