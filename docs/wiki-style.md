# How the wiki sounds

For whoever writes in `wiki/words/`. The brief is [next/wiki-words.md](next/wiki-words.md), how the pages are made is in [wiki.md](wiki.md).

## The voice

A player who knows the game well explains it to a friend who has just started. British English, contractions welcome, "you" for the reader. The page answers what the reader came for: what is this, should I build it, how do I use it, what kills it.

- **Lead with what matters.** The first paragraph says what the thing is and when you'd want it.
- **Give the reason.** A tip says why, or what goes wrong without it. If there is no reason worth giving, the tip goes.
- **Let sentences lean on each other.** "because", "so", "which", "but". Long and short ones come as the content wants.
- **Have an opinion** where a table or a counted match carries it: "rarely worth it before the second factory".
- **Stop when it's said.** A power plant may have 60 words. Nobody has to fill a heading.
- **Headings fit the page.** Two or three are enough, none is fine. The page of a tank and that of a drone need not look alike.
- **Lists are for things one looks up** or steps in an order. Advice goes in sentences.
- **Looks:** one detail by which one recognises it on the field, if at all. The photo shows the rest.

## Habits to avoid

| Habit | Instead |
| --- | --- |
| Fragments for effect: "Heavy, slow, straight ahead." | A sentence with a verb |
| Threes: "cheap, quick and useful" | The one or two that are true and matter |
| "Not X, but Y", "It isn't X. It's Y." | Say Y |
| A last line that sums up or sounds deep | End on the last fact |
| A small joke per paragraph, machines with feelings | At most a dry remark, rarely |
| Colon and dash as a drum roll | A full stop, or "because" |
| "Good together with" as a list of names | Say with whom and what for, in the text where it belongs |
| The same tip in the same words on many pages | Say it once where it belongs and link there, or say what is special here |
| Every page opening "The X is a Y that Z" | Vary it among neighbours |
| "remember", "make sure", "key", "crucial", "excels", "shines", "devastating", "formidable" | Plain words |

| A short verdict at the start of a paragraph, then its explanation: "Tanks need company." | Begin with the situation or the detail |
| Announcing the point: "The catch is", "What you have is", "The thing people forget is" | The point itself |
| Pairs that mirror each other: "slow to arrive and slow to get away" | One half |
| A reason behind every tip | Only where the reader could not guess it. Some tips stay bare |
| "it", "that", "they" pointing two nouns back | The noun |
| Sections and paragraphs all of the same length | Go long on what decides fights with this unit, one line for the rest |
| A short sentence as the punchline after a long one: "Lock Down does." | Join it to the sentence before |
| Every rule with its exception and its remedy, in the same order | The case that comes up in play. The rest may be missing |
| Three numbers in one sentence and the sum done for the reader | The one number that changes a decision. The table has the others |
| Reassurance: "that's all right", "it isn't your fault" | Nothing |
| Openers without a verb: "Rocket soldiers." | A full sentence |

**Experience we do have:** thousands of matches between computers were counted, and `docs/` says how they went (middle-game.md, characters.md, countries.md, ten-countries.md, fleet.md, sea-power.md, economy.md, arsenal.md and more). "In test matches between computers, ..." is honest and worth more than another tip. Check that the number still belongs to today's rules.

## Facts

Numbers come from the tables: `{halberd.range}`, `{halberd.longrange}` with its ability switched on. Rules come from `src/Rules` or `docs/`. What cannot be found there is left out. No invented matches, players, quotes or experiences, and nothing about who writes. Names of things are those of [wording.md](wording.md): vent, low water, high water, sea legs, main building, big weapon, soldiers. Quotes of commanders come from `data/commanders/lines.csv`.

What the old pages had wrong, and new ones easily repeat:

- Repairs of vehicles, ships and aircraft at the factory, dock or airfield are **free** (within 28 m, after 5 s without a hit). Only buildings cost money to repair, by hand (C). Engineers repair for nothing.
- Tanks have **no thicker front**. Reversing keeps the gun on the enemy, at half speed.
- New units **wait at the factory** until a rally point is set.
- Too little power: building goes at half speed, and only defences that *use* power stop. Pillbox, Siege Mortar, Fire Gate, Tunnel Gun and Windmill Coil keep shooting.
- Building is allowed within 120 m of a main building of your side. Extractors go on any vent you hold, a gold refinery up to 60 m outside beside gold.
- Engineers take a building below half its health, a main building below a quarter, in 5 s.
- Big weapons are announced when they are **finished**, the first shot comes 5 minutes later at the earliest. The computer aims at what is worth most.
- When a transport is shot down over land, every second passenger gets out with at most half his health.
- Tanks wade to 1.2 m, then lose 3% a second. On the lowest ground that is 70 s after the tide turns. Ships need 1.1 m. Soldiers swim.
- The Crossing Rig carries nobody: tanks within 17 m of it do not drown. Static has no weapon and jams drones and missiles, not jets.
- `needs` and `made_by` in `units.csv` name the NATO building; the page's box shows the Soviet one.
- The Halberd's page has the numbers of a one-on-one with the Bulwark. Don't repeat them elsewhere.

## Words

"At low water", "at high water", "the tide turns / comes in / goes out". The clock's own labels "Sea comes" and "Sea leaves" only in its table. Rally point. Engineers, not crew. Rocket soldiers. Anti-air turret. Money, or "in the bank". A Bulwark is "it", people are "they".

## Before and after

1. *Humpback.* "Two of them bring an army. Fly home at once. Nobody waits with an open mouth." → "Bring it straight home, since it has no weapon and is no use once it is empty."
2. *Command Bastion.* "The main building of the Soviet Union, and the strongest house on any coast." → "The Command Bastion is the Soviet main building. You begin the match with one, and every other building is ordered from it."
3. *Humpback.* "It is larger, tougher and slower than the one of NATO, and it carries six squads or three vehicles." → "It holds six squads or three vehicles, which is two squads more than NATO's Haversack can take."
4. *Russia.* "Where others go around, Russia goes through." → "Its tanks hit a little harder than anyone else's and its turrets are tougher."
5. *Russia.* "Everything comes on one road. Put it all there: mines, turrets, artillery." → "His attack will come down one road, so you can put everything there: mines, turrets, artillery, and soldiers with rockets in the houses along the way."
6. *Halberd.* "One tank alone is a gift for soldiers with missiles." → "A squad of Grenadiers costs 300 and your tank costs 1,100, so they only need to win now and then to come out ahead."
7. *The sea.* "Whoever knows the clock wins twice." → "The clock at the top of the screen tells you which it is and how long it will last."
8. *Tips.* "Power plants in two places." → "Split your power plants between two places. If they are all in one corner, a single raid turns off your turrets as well."
9. *Questions.* "Too little power, or the sea has it." → "Check the number next to the lightning symbol first. If you're short of power, turrets stop."
10. *Coral Isles.* "Ships that did not leave in time lie in them like fish in a bucket." → "They never dry up, so ships that leave it too late are trapped there until the water returns."

## What the tool counts

`python3 tools/wiki.py --check` complains about a page where more than one sentence in seven has under five words, a sentence of six words or more that stands on two pages, a stiff phrase from the list `STIFF` in `tools/wiki_style.py`, and dashes between words.
