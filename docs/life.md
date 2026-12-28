# Life in the world

A war is told by what it passes. People live on every map: they fish, plough, meet at the market and hang out their washing. When the war comes they run home, and when it has been quiet for a while they come back carefully.

It is only for the eye. No rule knows of it, no fingerprint changes, and nothing of it is saved. The computers do not know it, so there is nothing that they could use or fall into.

## What lives

| What | What it does | What the tide does | When the war comes |
| --- | --- | --- | --- |
| People | Come out of a house, walk to a neighbour, the market, the shore, along the road or to a field, work there, and go home | Who picks shells on the sand is back before the sea | Run home. Doors stay shut |
| Fishing boats | Go out to the fish and back to their mooring, with people on board and a lamp at night | Leave when the water carries them, and lie on the sand at Ebb | Flee to sea, or home, whichever is quiet |
| Cars, carts, tractors | From village to village, or up and down a field | Wait until a low road is dry | Turn around, and stay where it is quiet without lamps |
| Herds and a dog | Graze and wander | | Crowd together |
| Waders and herons | Stand where the sea ends | Walk with the edge of the water | Fly up, circle, and land again |
| A small train (Amber Estuary, Storm Coast, Salt Coast) | Between two halts | | Waits at a halt |
| A cable car (Northern Fjords) | Over the water | | Stands still |
| Bases | Each building shows its work: a kitchen at the command building, a forklift and sparks at the factory, runners around the barracks, fuel and helpers for an aircraft that has landed, welders at a new or damaged building | | Everybody goes inside |

**And what one only finds by chance** (`LifePlan.Scenes.cs`, `LifeView.Scenes.cs`). Few of each on a map, far from each other, and each only now and then:

| What | Where | When |
| --- | --- | --- |
| A whale: it blows three times, lifts its tail and is gone for minutes | Deep water of Northern Fjords and Ember Island | Every six and a half minutes |
| Five dolphins that leap one after the other | Coral Isles, Strait of Malacca, Salt Coast, Storm Coast | A minute and a half of every four |
| Seals: they lie at the edge of the sea, swim when it rises, and slip into it when somebody comes | Northern coasts | Always |
| A wedding boat with garlands and guests | Coral Isles, Great Delta, Nile Delta | Five minutes of every twelve |
| A child with a kite | On the shore near a village | By day, not in rain |
| A painter with an easel who looks at the sea | On the shore near a village | By day, not in rain |
| A fire on the beach where people of a village dance and tell stories | Near villages of three houses or more | In matches at dusk and at night |
| The keeper of a lighthouse on his gallery. He waves when somebody comes by | On the lighthouses that one can take | A minute of every three |

All of them follow the time of the match, and all are gone when there is war near them. The whale has long white arms, a pale head and its breath, so that nobody takes it for a submarine.

At night most people sleep, lamps are lit, and who is out carries a light. In rain, snow and sand everybody stays in, and the washing is taken down.

**Each map has its own life** (`LifeStyle.cs`): what people wear, drive, sail and keep. Fjords have wool coats, cutters and racks of fish; Great Delta has straw hats, slim long boats, buffaloes and carts. The rule is Respect in [countries.md](countries.md): people at work and at home, no signs of a faith, no poverty as a picture, many kinds of people on every map.

## Decisions

- **Nobody is ever hurt or shown hurt.** They run when an enemy is in sight or a shot falls within about 100 m of them. Who is still outside when it hits keeps running home, and nothing happens to him.
- **Nobody gives away what the player does not know.** Only what the player sees frightens them. An enemy in the clouds does not, and people in the clouds are not drawn.
- **Own soldiers are friends.** People step aside for tanks and some wave.
- **It is quiet for 110 seconds** before the first ones look out of the door, one after the other.
- **A bell, once and softly**, and only for who looks at the village (`tools/sounds/life.py`). It is no message.
- **Calm colours.** No strong blue and red, no weapons, no signs of a side. People are 1.3 times as large as life, as the soldiers are, or nobody would find them. From the normal height of a match people, animals and cars grow by up to 40 percent more, so that one still notices that something moves. Boats and things keep their size.
- **Coasts without houses are not empty.** On Strait of Malacca, Wadden Sea and White Sea fishermen come from far away: two or three boats lie together on the sands and leave with the Flood.
- **Boats make room for ships,** and a large one that lies high on the sand goes with the top of the Flood.
- **Things stand in nobody's way.** What drives over a stall or builds there flattens it.
- **The setting Scenery** thins people and animals too. There is no setting of its own.
- **In a base** they fear the enemies of that base and not their own army, whoever looks at it.
- **Nobody may look armed.** Hoes and hammers are only seen while somebody bends over his work.
- **Lamps of the armies go first.** Life lights its own only while there is room, and only where the player sees them.
- **Gulls belong to sky and sea,** another part of the game.
- **Practice maps are empty.**

## How it works

- `LifePlan*.cs` works out who lives where, from the map alone: villages out of the houses that stand there, ways with `LifeSearch.cs`, moorings, fishing grounds, roads, pastures. So it is the same in every match, film and replay. No map file changes. It is done once for a map, beside the loading.
- `LifeView*.cs` moves them, by the time of the match: life stands still with it. When the time jumps (a loaded match, a replay), everybody is put where he could be then.
- `LifeFear.cs` keeps for each piece of 32 m when there was trouble last.
- `LifeNear.cs` keeps units and buildings by place, so that nobody looks at whole armies.
- `LifeCrowd.cs` draws: one call for each kind and level of detail in view. Nothing is drawn that is smaller than 4 points, and nothing outside of the view is worked out in detail.
- `LifeModels*.cs` makes the models in code out of `LifeShape.cs`, without pictures. `life.gdshader` moves arms, legs, wings, wheels and cloth by four numbers for each.
- `LifePlan.Scenes.cs` and `LifeView.Scenes.cs` hold what is rare. A new scene of people is a `LifeTask`: then they walk there and home, and run when the war comes, without another word.
- `Battle.Life.cs` ties it to the battle.

**A new map** gets its life by itself when it has houses of the kinds in `LifePlan.IsHome`. Without houses it still gets boats and birds. Give it a line in `LifeStyle.Of` if it is no temperate coast.

Look at it: `godot --headless --path game -- --lifemap=FOLDER [--map=NAME]` draws a plan of each map with all ways and counts, and tells where the rare things are. `--times` with `tools/look.sh` says which of them can be seen now. `--lifegallery=FOLDER` all models, `--no-life` leaves everything out to compare. The self-test is the part `life`.
