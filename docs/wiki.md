# The wiki for players

212 pages in plain English, for players: every unit, building and defence, both unions and the ten countries, the sea, the coasts, the big weapons, the ways to play, and lists. The files are in `wiki/`, and `tools/wiki.sh` puts them on the wiki page of the project.

![A page](../design/shots/wiki-page.jpg)

![A coast from above](../design/shots/wiki-coast.jpg)

## Put it online

On the Mac, in the folder of the project:

1. Only the first time: open the page **Wiki** of the project on GitHub, press **Create the first page** and save it. Before that there is no wiki to send anything to.
2. `tools/wiki.sh`

It sends the pages with the rights of the person who runs it. It replaces everything that stands there, so changes belong into `wiki/words/` and not into the page on GitHub.

## Change a text

What a person has written is in `wiki/words/`: `halberd.md` for a unit, `russia.md` for a country, `The sea.md` for a page of its own. Then run `python3 tools/wiki.py`. The pages in `wiki/*.md` are made by that tool and are never changed by hand.

| In a text | Becomes |
| --- | --- |
| `[[Halberd]]`, `[[Halberd\|this tank]]` | A link. The title comes first |
| `{halberd.cost}` | A number of the game. Also `health`, `sight`, `speed`, `income`, `time`, `range`, `range2`, `longrange` (with its ability on), `warning` of a big weapon, and each trait of the unit |
| `<<weapons ships>>`, `<<keys Base>>`, `<<strikes>>` on a line of its own | A table out of the game: see `BLOCKS` in `tools/wiki_rest.py` |
| `<<shot NAME\|text>>`, `<<menu NAME\|text>>`, `<<own NAME\|text>>` | A picture from `design/shots`, from the menus of the game, or from `wiki/images`, with a line below |

## A new unit

`tools/check.py` then says what is missing. It is always the same four steps:

1. Its row in `data/game/units.csv` is there: the page makes itself.
2. A text `wiki/words/ID.md`: one or two paragraphs, then as many headings of its own as it needs, or none. How it should sound: [wiki-style.md](wiki-style.md).
3. `python3 tools/wiki_draw.py ID` for the drawing, `python3 tools/wiki_photos.py ID` for the two photos. A building without a weapon needs only the one from near.
4. `python3 tools/wiki.py`

When a number changes in the tables, step 4 alone is enough.

## The tools

| File | What it does |
| --- | --- |
| `tools/wiki.py` | Reads the tables and the texts and writes the pages. `--check` changes nothing and says what is old, missing or unused. It is a part of `tools/check.py` |
| `tools/wiki_pages.py`, `wiki_more.py`, `wiki_rest.py` | The pages of units and countries; Home, unions, lists and the bar at the side; all pages that a person has written as a whole |
| `tools/wiki_style.py` | Counts habits that make a text sound like a machine, for `--check` |
| `tools/wiki_draw.py` | The drawings: from the side, from the front, from above and at an angle, out of the model itself, with its measures. It has a small painter of its own, so it needs no graphics card |
| `tools/wiki_photos.py` | A photo from near and one in battle, with `tools/stage.sh`. `--draft` is small and goes to `/tmp/wiki-draft`; `--missing` makes only what is not there |
| `tools/wiki_moments.py` | The big weapons at work, the giants when they wake, and the powers |
| `tools/wiki_maps.py` | The coasts from above at low and at high water |
| `tools/wiki_page.py` | A picture of one page as GitHub shows it |
| `tools/wiki.sh` | Sends it to GitHub |

For the photos `game/Stage.cs` learned three things that only pictures use: a camera that follows a unit (`@NUMBER`), a height to look at for each picture (`--aims`), and units that wait for no order (`--stand`).

## Decisions

| Question | Answer | Why |
| --- | --- | --- |
| Numbers by hand? | Never in a table, and in a text only as `{unit.field}` where the tables have it | A number that is written twice is wrong after the next change |
| Which numbers did a person write? | Times and rules that stand in the code and not in a table: the parts of the tide, places to capture, wild land, weather, giants | They come from [rules.md](rules.md) and the pages about each. Whoever changes such a rule looks for it in `wiki/words/` |
| Keys and powers? | Read out of `game/Keys.cs` and `src/Rules/Boon.cs` | They are tables, only in code. When the tool can no longer read them it says so |
| Does the wiki tell how a mission ends? | No, and no trick of a sharp battle | They are made to be found |
| "Best for the money"? | Damage a second for the price, without blast and abilities, and the page says that. Aircraft that must fly home are not in it | An honest beginning. A list of winners would need whole battles |
| Where do the numbers stand on a page? | At its end, under Numbers, with the drawing. What a person wrote comes first, in its own order | One fixed skeleton made 170 pages sound the same |
| Damage to buildings? | Armour times building, as `Catalogue.cs` does it | Until 0.30 the tables left the armour out |
| Which languages? | English | One language that is right. The game itself has the short texts in all languages |
| Words from the wiki of another game? | None, and no pictures. Only the way it is built was the model: a box with numbers, what it is, how to use it, what beats it | |
