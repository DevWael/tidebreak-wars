# Field orders: missions that the game makes itself

A wish of the owner, January 2, 2027, for version 0.38 or 1.0. Read [rules.md](rules.md) first, then [../missions.md](../missions.md), [../mission-pace.md](../mission-pace.md), [../missions-together.md](../missions-together.md), [../daily.md](../daily.md), [../wording.md](../wording.md) and [../arabic.md](../arabic.md).

There are about twenty missions written by hand. Somebody who likes them is through in a few evenings. From now on the game makes new ones, without an end, and they must not feel as if a machine had made them.

**The danger is well known:** games with endless missions mostly have one mission a thousand times, "go there, destroy that, come back". Ten that somebody tells a friend about are worth more than a million. So build less, but so that the parts change each other.

## What a player sees

- **MISSIONS** gets one more entry: three orders lie on the table, each with a picture of its coast, a name, one sentence what is wanted, how long (10, 20 or 30 minutes), how hard, and what makes it special. He takes one. When he comes back three new ones lie there, and they know how the last one went.
- **He can keep one** and give it to a friend as a short number: the same number gives the same mission on every computer with the same version.
- Together with a friend, as the other missions.

## How one is made

1. **A situation, not a list of goals.** Write some twelve by hand, each with a beginning, a turn in the middle and an end that looks back at the beginning. Examples to begin with, find better ones: hold a pier until the last ship has left, and the last ship is late; steal a prototype and get it home over the sea floor before the water comes; two enemies fight each other and you must not let either win; a fortress that is yours for one tide only; a convoy whose way you choose; you begin with everything and lose one building each tide; a friend who lies.
2. **The place decides.** The coast, the tide, the hour and the weather are not wallpaper: the turn of each situation uses what its coast has (the ice of the fjords, the cracks of Ember Island, the wrecks of the Coral Isles, the dam). A situation says what ground it needs, and the game looks for it on the map.
3. **Who stands there:** countries with their own units, one of the ten commanders as the opponent, in his own manner and with his own words, also about the last time.
4. **One thing that is different** in each: what one has too much of, or what is missing. No tanks. Money without end for four minutes. The enemy sees you all the time. Night.
5. **It is checked before it is offered:** the pilot of the missions plays it, without drawing and beside the menu, or its numbers say that it can be won, in the time that stands on it, on that level. What cannot be won or is over in two minutes is never shown.
6. **It is the file of a mission like all others** (`docs/missions.md`), made from a number. So saving, loading, replay, stars, playing together and the tests work as they do.

## Words

Names, the sentence of the order and what people say are put together from whole sentences that somebody has written, never from single words, because that breaks in twelve languages, in Arabic first. Enough of them that nobody hears one twice in an evening. They need no voices: text only. The other eleven languages come later.

## Little by little

- **How hard the next ones are** follows from how the last ones went, without saying so.
- **They remember:** who was beaten twice comes back once with a better army and says so. Three in a row on one coast, and the coast looks like it: wrecks, a broken fort.
- A hundred orders leave a small row of signs in the record, nothing to buy and nothing to collect every day.

## Tests

- Two thousand made without drawing: none without a way to win, none with goals under the sea at all times, none twice the same. The pilot plays 200 to the end: how many are won, how long they take, a table for each situation.
- Play eight yourself by hand (`tools/hand.py`), from the menu to the end, and write the diary as in [../twenty-missions.md](../twenty-missions.md): what did one want and could not do, where did one wait, what would one tell a friend? **Throw away each situation that has no answer to the last question.**
- A fresh judge plays or reads ten orders and ten missions written by hand without knowing which is which.

Another thread (`twenty-missions`) repairs the missions written by hand now: what it has learned about waiting and about rings that are too small holds here too. Take its work in when it is on the shared branch.

**First sign of life:** three orders of three different situations, each played to its end by the pilot, with a picture of the turn in the middle.
