# Brief: storms, evenings and nights one feels

Read [rules.md](rules.md) first, then [../long-run/coasts.md](../long-run/coasts.md) (marks of all 13 coasts and what looks like a mistake), the section "The coasts" in [../long-run/inspection.md](../long-run/inspection.md), [light.md](light.md), [sea-sky.md](sea-sky.md) and [../speed.md](../speed.md).

Two judges looked at 416 pictures: eight places of each coast at noon, in the evening, at night and in bad weather. The sea and the land by day are good. **Storms are the worst thing in the game (5.0 of 10), evenings are brown and nights one dark tone.**

1. **Mistakes first.** Dust and mist lie on the sea as solid brown clouds (Sunken, Salt Coast, Nile Delta, White Sea): one sees neither water nor shore, and a player cannot fight there. On the Fjords the light of windows is torn into yellow patches over walls and roofs, in the evening and at night. Then the hard ends of lighthouse beams, the burnt-out bright spots on dry land at low sun, and the straight edges of shallow water (Bay, Nile Delta, Wadden Sea).
2. **Bad weather has force and stays readable.** Rain in slanting streaks and gusts, wet dark ground that shines, puddles that mirror the sky with rings of rain, bent trees, cloud shadows that cross the land, lightning. Sand flies in ribbons and bands with gaps, over the water only as a thin veil. Snow drives in streaks of many sizes with blue shadows and drifts. Never a flat grey or orange veil over everything: a unit, its side, the shore and deep water are known at once at 205 m, in all weathers. Playing comes before looks.
3. **Evenings are golden:** a low sun, long clear shadows, warm bright edges and cool shade, not brown.
4. **Nights have shape:** cool moonlight on slopes, edges and wet mud, warm lamps in forts and villages, the darkest shades lifted, so that one knows a slope from flat ground.

Rules of this work:

- Only for the eye: what weather does to units and to sight does not change.
- The cost: no weather may ask more of the graphics card than now (`tools/costs.py`, [../speed.md](../speed.md)); less is better, because whole layers can go. The way with one round (`swift`) must draw it as well.
- `great-third` works on the great storms (Monsoon, Black Ice, Ash Storm) and on how a front comes in: talk to that thread before you touch the same shader.
- The same places again with `tools/inspect_coasts.py`, and a fresh judge who does not know which is which. The goal: storm 7, light 7.5, clear 7, on every coast; no mistake left on the list.

**First sign of life:** Salt Coast and Nile Delta in the sandstorm, Fjords in the evening, one coast in rain, before and now, as `docs/long-run/storms-first.jpg`. Tell the coordinating session the hash. The page of this work is `docs/storms.md`.
