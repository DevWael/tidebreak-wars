# Every picture of the pages

What each picture shows, whether it shows the game of today, and how it is taken anew. The task: [next/shots.md](next/shots.md).

```sh
tools/shots.py --old           # which are older than the last change of a look
tools/shots.py ebb flood       # takes these two anew. --try=FOLDER lays them there first
tools/shots.py '[Menus]'       # a whole group
tools/shots.py --page          # writes the list below anew
```

The table is `tools/shots.txt`: a line for each file, with the looks it shows and the command that takes it. "Look" means the files of the game behind it, such as the shaders of the sea or the models of the units. When one of them has a newer commit than the picture, `--old` names it.

## Decisions

- **A picture either shows the game of today or it is a record.** Before and after, the sheets of a judge, a fault that was repaired and the diary of an evening stay as they were: a new picture there would tell something that never happened.
- **All of today are taken with High,** with smooth edges, at 1600 x 900, and are never wider than 1920.
- **What no page showed went:** 12 pictures of versions up to 0.24, and a black one in the main folder.
- **Low and high water of the first page are on Storm Coast now.** The old ones were on Wadden Sea, which nobody can choose any more.
- **The wiki borrows** the pictures of the menus and the cards from the game (`tools/wiki.py`), so they are as new as those in the game.


<!-- Below this line: tools/shots.py --page -->

### README

| Picture | Page | What it shows | Which one | How, or why it stays |
| --- | --- | --- | --- | --- |
| [cover.jpg](../design/shots/cover.jpg) | [README](../README.md) | Tidebreak Wars: a warship and hovercraft run into a bay, and a walking giant waits on the beach | stays | the cover: the coordinating thread takes it with tools/cover.sh |
| [trailer-still.jpg](../design/shots/trailer-still.jpg) | a tool or a folder |  | stays | the title picture of the trailer, for whoever shows it somewhere |
| [ebb.jpg](../design/shots/ebb.jpg) | [README](../README.md) and 1 more | Tanks on the dry sand before an old sea fort | old | `stage.sh` |
| [flood.jpg](../design/shots/flood.jpg) | [README](../README.md) and 1 more | Warships at the same place | old | `stage.sh` |
| [fleet-day.jpg](../design/shots/fleet-day.jpg) | [README](../README.md) and 1 more | A fleet runs into a bay | old | `stage.sh` |
| [camera-airship.jpg](../design/shots/camera-airship.jpg) | [README](../README.md) and 1 more | An airship over an old fortress | old | `stage.sh` |
| [isle-rises.jpg](../design/shots/isle-rises.jpg) | [README](../README.md) and 1 more | The walking island stands up out of the sea | old | `stage.sh` |
| [rivals-page.jpg](../design/shots/rivals-page.jpg) | [README](../README.md) and 1 more | The ten commanders | old | `screens.sh` |

### For those who build the game

| Picture | Page | What it shows | Which one | How, or why it stays |
| --- | --- | --- | --- | --- |
| [battle-rising-tide.jpg](../design/art/battle-rising-tide.jpg) | [developers](developers.md) | Concord tanks cross a sandbar while the tide rises | stays | a sketch that set the look, no picture of the game |
| [battle-flood.jpg](../design/art/battle-flood.jpg) | a tool or a folder |  | stays | a sketch that set the look, no picture of the game |
| [icon-small.png](../design/icon/icon-small.png) | a tool or a folder |  | stays | the icon |
| [icon.png](../design/icon/icon.png) | a tool or a folder |  | stays | the icon |
| [base-ebb.jpg](../design/shots/base-ebb.jpg) | [developers](developers.md) | A base on high ground, ships at the naval yard, an extractor on legs on the dry shore | old | `stage.sh` |
| [base-flood.jpg](../design/shots/base-flood.jpg) | [developers](developers.md) | The same base when the sea has come in | old | `stage.sh` |
| [hidden.jpg](../design/shots/hidden.jpg) | [developers](developers.md) | The first seconds of a match: the own shore, a place for the first plant, and clouds over everything else | old | `screens.sh` |
| [start.jpg](../design/shots/start.jpg) | [developers](developers.md) | The match set-up: ten countries, the shores, the computer and the rules of the match | old | `screens.sh` |
| [countries.jpg](../design/shots/countries.jpg) | [developers](developers.md) | Dark tanks of Egypt against French ones in camouflage | old | `stage.sh` |
| [launch.jpg](../design/shots/launch.jpg) | [developers](developers.md) | A missile leaves its silo | old | `xvfb-run` |
| [nuclear.jpg](../design/shots/nuclear.jpg) | [developers](developers.md) | The fireball and the shock wave over the enemy's base | old | `xvfb-run` |
| [weapons.jpg](../design/shots/weapons.jpg) | [developers](developers.md) | The ten national weapons at work | old | `cp` |
| [base.jpg](../design/shots/base.jpg) | [developers](developers.md) | A base with the build menu, and a Foundry making a Mule | old | `screens.sh` |
| [record-page.jpg](../design/shots/record-page.jpg) | [developers](developers.md) | Your record: totals, a table by country, and the last matches | old | `screens.sh` |
| [medals-page.jpg](../design/shots/medals-page.jpg) | [developers](developers.md) | The medals: four ranks of six, some won and some with a bar for what is still missing | old | `screens.sh` |

### The armoury

| Picture | Page | What it shows | Which one | How, or why it stays |
| --- | --- | --- | --- | --- |
| [ARMOURY-hall.jpg](../design/shots/ARMOURY-hall.jpg) | [armoury](armoury.md) |  | old | `armoury.sh` |
| [ARMOURY-near.jpg](../design/shots/ARMOURY-near.jpg) | [armoury](armoury.md) |  | old | `armoury.sh` |
| [ARMOURY-range.jpg](../design/shots/ARMOURY-range.jpg) | [armoury](armoury.md) |  | old | `armoury.sh` |

### The camera

| Picture | Page | What it shows | Which one | How, or why it stays |
| --- | --- | --- | --- | --- |
| [camera-giant.jpg](../design/shots/camera-giant.jpg) | [camera](camera.md) | the giant at sunset | old | `stage.sh` |
| [camera-army.jpg](../design/shots/camera-army.jpg) | [camera](camera.md) | an army on its way | old | `stage.sh` |
| [camera-rain.jpg](../design/shots/camera-rain.jpg) | [camera](camera.md) | a giant in the rain | old | `stage.sh` |
| [camera-night.jpg](../design/shots/camera-night.jpg) | [camera](camera.md) | a base at night | old | `stage.sh` |
| [camera-snow.jpg](../design/shots/camera-snow.jpg) | [camera](camera.md) | snow | old | `stage.sh` |
| [camera-row.jpg](../design/shots/camera-row.jpg) | [camera](camera.md) | the row of signs | old | `echo` |

### Powers, plans and allies

| Picture | Page | What it shows | Which one | How, or why it stays |
| --- | --- | --- | --- | --- |
| [POINT-15-choose.jpg](../design/shots/POINT-15-choose.jpg) | [powers](powers.md) | A choice is open | old | `stage.sh` |
| [POINT-15-fight.jpg](../design/shots/POINT-15-fight.jpg) | [powers](powers.md) | Repair drop, smoke and a power cut | old | `stage.sh` |
| [POINT-15-held.jpg](../design/shots/POINT-15-held.jpg) | [powers](powers.md) | The sea is held | old | `stage.sh` |
| [abilities-before.jpg](../design/shots/abilities-before.jpg) | [abilities](abilities.md) | Six abilities before and now | stays | six abilities before and after the work of docs/abilities.md |
| [abilities-day.jpg](../design/shots/abilities-day.jpg) | [abilities](abilities.md) | All abilities by day | old | `abilities.py` |
| [abilities-night.jpg](../design/shots/abilities-night.jpg) | [abilities](abilities.md) | All abilities by night | old | `abilities.py` |
| [POINT-33-asks.jpg](../design/shots/POINT-33-asks.jpg) | [teams](teams.md) | An ally who asks for help | old | `screens.sh` |
| [POINT-33-coming.jpg](../design/shots/POINT-33-coming.jpg) | [teams](teams.md) | Two allies on their way | old | `screens.sh` |
| [POINT-33-there.jpg](../design/shots/POINT-33-there.jpg) | [teams](teams.md) | An ally who is there | old | `screens.sh` |
| [plan-arrow.jpg](../design/shots/plan-arrow.jpg) | [war-plan](war-plan.md) | An arrow over a flat waits for the sea | old | `plan-loading` |
| [plan-moment.jpg](../design/shots/plan-moment.jpg) | [war-plan](war-plan.md) | The sea has gone | old | `plan-loading` |
| [plan-ring.jpg](../design/shots/plan-ring.jpg) | [war-plan](war-plan.md) | Two allies hold what is ringed | old | `plan-loading` |
| [plan-snow.jpg](../design/shots/plan-snow.jpg) | [war-plan](war-plan.md) | The two lightest colours on snow | old | `plan-loading` |
| [plan-loading.jpg](../design/shots/plan-loading.jpg) | [war-plan](war-plan.md) | While the world is built | old | `plan-loading` |
| [place-and-colour-setup.jpg](../design/shots/place-and-colour-setup.jpg) | [teams](teams.md) | Eight players with places and colours | old | `screens.sh` |
| [place-and-colour-battle.jpg](../design/shots/place-and-colour-battle.jpg) | [teams](teams.md) | Chosen colours in a battle and on its small map | old | `screens.sh` |
| [place-and-colour-switch.jpg](../design/shots/place-and-colour-switch.jpg) | [teams](teams.md) | The same with the switch on | old | `screens.sh` |

### Menus

| Picture | Page | What it shows | Which one | How, or why it stays |
| --- | --- | --- | --- | --- |
| [rivals-loading.jpg](../design/shots/rivals-loading.jpg) | [rivals](rivals.md) | Before a match | old | `screens.sh` |
| [rivals-page-arabic.jpg](../design/shots/rivals-page-arabic.jpg) | [rivals](rivals.md) | The page in Arabic | old | `screens.sh` |
| [rivals-result.jpg](../design/shots/rivals-result.jpg) | [rivals](rivals.md) | After it | old | `screens.sh` |
| [evenings-rivals.jpg](../design/shots/evenings-rivals.jpg) | [evenings](evenings.md) | Ten rivals and the cup | old | `screens.sh` |
| [ten-countries-rivals.jpg](../design/shots/ten-countries-rivals.jpg) | [ten-countries](ten-countries.md) | Rivals | old | `screens.sh` |
| [ten-countries-now.jpg](../design/shots/ten-countries-now.jpg) | [ten-countries](ten-countries.md) | Now | old | `screens.sh` |
| [ten-countries-armies.jpg](../design/shots/ten-countries-armies.jpg) | [ten-countries](ten-countries.md) | The ten armies | today | `cp` |
| [evenings-war.jpg](../design/shots/evenings-war.jpg) | [evenings](evenings.md) | The map says what is attacked meanwhile | old | `screens.sh` |
| [whole-war-last.jpg](../design/shots/whole-war-last.jpg) | [whole-war](whole-war.md) | The last battle | old | `screens.sh` |
| [whole-war-won.jpg](../design/shots/whole-war-won.jpg) | [whole-war](whole-war.md) | The coast is yours | old | `screens.sh` |
| [tidy-last-page.jpg](../design/shots/tidy-last-page.jpg) | [whole-war](whole-war.md) | The last page | old | `screens.sh` |
| [own-name-pennants.jpg](../design/shots/own-name-pennants.jpg) | [own-name](own-name.md) | Two who lead the same country | old | by hand: PARTS=names-battle tools/screens.sh {to} 1600x900 --quality=High, a cut of 800 x 760 out of names-base-0 and names-base-1 beside each other |
| [own-name-home.jpg](../design/shots/own-name-home.jpg) | [own-name](own-name.md) | The first screen | old | `screens.sh` |
| [own-name-window.jpg](../design/shots/own-name-window.jpg) | [own-name](own-name.md) | One window for name and crest | old | `screens.sh` |
| [own-name-table.jpg](../design/shots/own-name-table.jpg) | [own-name](own-name.md) | The table | old | `screens.sh` |
| [own-name-victory.jpg](../design/shots/own-name-victory.jpg) | [own-name](own-name.md) | The page of the victory | old | `screens.sh` |
| [sharp-new.jpg](../design/shots/sharp-new.jpg) | [sharp-battles](sharp-battles.md) | The page, for somebody who has won nothing yet | old | `screens.sh` |
| [sharp-battle.jpg](../design/shots/sharp-battle.jpg) | [sharp-battles](sharp-battles.md) | At the beginning | old | `screens.sh` |
| [sharp-won.jpg](../design/shots/sharp-won.jpg) | [sharp-battles](sharp-battles.md) | The end | old | `screens.sh` |
| [survival-together-table.jpg](../design/shots/survival-together-table.jpg) | [survival](survival.md) | The table before the match | old | `screens.sh` |
| [own-coast-page.jpg](../design/shots/own-coast-page.jpg) | [own-coast](own-coast.md) | The page: a coast on it, with everything that stands there | old | `screens.sh` |
| [arabic.jpg](controls/arabic.jpg) | [controls](controls.md) | The controller in Arabic | old | `screens.sh` |
| [settings.jpg](controls/settings.jpg) | [controller](controller.md) and 1 more | The settings with both layouts | old | `screens.sh` |
| [commanders.jpg](faces/commanders.jpg) | [faces](faces.md) | All ten | today | `cp` |
| [station-twelve-covers.jpg](../design/shots/station-twelve-covers.jpg) | [station-twelve](station-twelve.md) | The five missions and the campaign | old | `cp` |
| [station-twelve-faces.jpg](../design/shots/station-twelve-faces.jpg) | [station-twelve](station-twelve.md) | Teta Anisa, Rayes Awadein, Sesame and Karima | stays | the faces of the story have not changed since |

### Survival and the walking island

| Picture | Page | What it shows | Which one | How, or why it stays |
| --- | --- | --- | --- | --- |
| [survival-break.jpg](../design/shots/survival-break.jpg) | [survival](survival.md) | The break before a wave | old | `stage.sh` |
| [survival-great-wave.jpg](../design/shots/survival-great-wave.jpg) | [survival](survival.md) | A great wave comes to the base | stays | a moment of a match of the tenth wave: a new one needs such a match |
| [survival-together-break.jpg](../design/shots/survival-together-break.jpg) | [survival](survival.md) | The break before a wave, with the sides shared out | old | `screens.sh` |
| [survival-together-side.jpg](../design/shots/survival-together-side.jpg) | [survival](survival.md) | A side that two have taken, on the ground | old | `screens.sh` |
| [survival-together-host.jpg](../design/shots/survival-together-host.jpg) | [survival](survival.md) | Two computers, the same plan: the host | old | `together.sh` |
| [survival-together-guest.jpg](../design/shots/survival-together-guest.jpg) | [survival](survival.md) | and the guest, who is ready | old | `together.sh` |
| [evenings-wave.jpg](../design/shots/evenings-wave.jpg) | [evenings](evenings.md) | A beaten wave | stays | the words of a beaten wave, from an evening that was played |
| [isle-kneels.jpg](../design/shots/isle-kneels.jpg) | [walking-island](walking-island.md) | It kneels: ramps on the mud, and the sign at the upper left | old | `screens.sh` |
| [isle-film.jpg](../design/shots/isle-film.jpg) | [walking-island](walking-island.md) | Six pictures from the film of a match that was really played | old | `film.sh` |
| [island-idea-a-fortress.jpg](../design/shots/island-idea-a-fortress.jpg) | [walking-island](walking-island.md) | A | stays | the three sketches that were compared before it was made |
| [island-idea-b-torn-coast.jpg](../design/shots/island-idea-b-torn-coast.jpg) | [walking-island](walking-island.md) | B | stays | the three sketches that were compared before it was made |
| [island-idea-c-old-one.jpg](../design/shots/island-idea-c-old-one.jpg) | [walking-island](walking-island.md) | C | stays | the three sketches that were compared before it was made |

### The power bar

| Picture | Page | What it shows | Which one | How, or why it stays |
| --- | --- | --- | --- | --- |
| [power-bar-states.jpg](../design/shots/power-bar-states.jpg) | [power-bar](power-bar.md) | Its six states, by day: enough, the mouse on a factory, the mouse on a plant, nearly at the end, too little, cut by a spy | old | `screens.sh` |
| [power-bar-arabic.jpg](../design/shots/power-bar-arabic.jpg) | [power-bar](power-bar.md) | In Arabic, at night, 1280 x 720 with the largest letters | old | `screens.sh` |
| [power-bar-drafts.jpg](../design/shots/power-bar-drafts.jpg) | [power-bar](power-bar.md) | The three designs | stays | the three designs that were compared |

### Things break

| Picture | Page | What it shows | Which one | How, or why it stays |
| --- | --- | --- | --- | --- |
| [destruction-buildings.jpg](../design/shots/destruction-buildings.jpg) | [destruction](destruction.md) | A command building, a plant and a foundry, 0.4 to 11 seconds | old | `stage.sh` |
| [destruction-wounds.jpg](../design/shots/destruction-wounds.jpg) | [destruction](destruction.md) | Hit twice, then lost | old | `stage.sh` |
| [destruction-vehicles.jpg](../design/shots/destruction-vehicles.jpg) | [destruction](destruction.md) | Tanks, trucks and two aircraft | old | `stage.sh` |
| [destruction-ships.jpg](../design/shots/destruction-ships.jpg) | [destruction](destruction.md) | Five ships | old | `stage.sh` |
| [destruction-new-models.jpg](../design/shots/destruction-new-models.jpg) | [destruction](destruction.md) | New vehicles, ships and aircraft | old | `stage.sh` |
| [destruction-docks.jpg](../design/shots/destruction-docks.jpg) | [destruction](destruction.md) | The docks of the giants, with an unfinished one in them | old | `stage.sh` |
| [destruction-battle.jpg](../design/shots/destruction-battle.jpg) | [destruction](destruction.md) | A battle from the normal height | old | `stage.sh` |
| [destruction-nuclear.jpg](../design/shots/destruction-nuclear.jpg) | [destruction](destruction.md) | The nuclear blast at night | old | `xvfb-run` |
| [destruction-beam.jpg](../design/shots/destruction-beam.jpg) | [destruction](destruction.md) | The beam, and a bridge behind it | old | `xvfb-run` |
| [destruction-wave.jpg](../design/shots/destruction-wave.jpg) | [destruction](destruction.md) | The wall of water | old | `xvfb-run` |
| [destruction-bridge.jpg](../design/shots/destruction-bridge.jpg) | [destruction](destruction.md) | A bridge | old | `xvfb-run` |
| [destruction-houses.jpg](../design/shots/destruction-houses.jpg) | [destruction](destruction.md) | Houses inside an old fort | old | `xvfb-run` |
| [destruction-splash.jpg](../design/shots/destruction-splash.jpg) | [destruction](destruction.md) | A giant falls into the sea | old | `stage.sh` |

### Wild land, ground and sea

| Picture | Page | What it shows | Which one | How, or why it stays |
| --- | --- | --- | --- | --- |
| [wild-volcano-1-smoke.jpg](../design/shots/wild-volcano-1-smoke.jpg) | [wild](wild.md) | First signs | old | `xvfb-run` |
| [wild-volcano-2-wakes.jpg](../design/shots/wild-volcano-2-wakes.jpg) | [wild](wild.md) | The volcano wakes | old | `xvfb-run` |
| [wild-volcano-3-sea.jpg](../design/shots/wild-volcano-3-sea.jpg) | [wild](wild.md) | Lava covers the hill | old | `xvfb-run` |
| [wild-volcano-4-new-ground.jpg](../design/shots/wild-volcano-4-new-ground.jpg) | [wild](wild.md) | The new ground | old | `xvfb-run` |
| [wild-rockfall.jpg](../design/shots/wild-rockfall.jpg) | [wild](wild.md) | A mountain falls | old | `xvfb-run` |
| [wild-rockfall-after.jpg](../design/shots/wild-rockfall-after.jpg) | [wild](wild.md) | The new way | old | `xvfb-run` |
| [wild-whirlwind.jpg](../design/shots/wild-whirlwind.jpg) | [wild](wild.md) | A whirlwind | old | `xvfb-run` |
| [wild-sand.jpg](../design/shots/wild-sand.jpg) | [wild](wild.md) | A wall of sand | old | `xvfb-run` |
| [wild-ghost-ship.jpg](../design/shots/wild-ghost-ship.jpg) | [wild](wild.md) | A ghost ship | old | `xvfb-run` |
| [wild-ghost-ship-ashore.jpg](../design/shots/wild-ghost-ship-ashore.jpg) | [wild](wild.md) | She has run aground, and her cargo lies on the shore | old | `xvfb-run` |
| [wild-forest-fire.jpg](../design/shots/wild-forest-fire.jpg) | [wild](wild.md) | A wood burns | old | `xvfb-run` |
| [wild-great-delta.jpg](../design/shots/wild-great-delta.jpg) | [wild](wild.md) | A whirlwind on the river | old | `xvfb-run` |
| [wild-new-coast.jpg](../design/shots/wild-new-coast.jpg) | [wild](wild.md) | A whirlwind before a new coast | old | `xvfb-run` |
| [nature-usual.jpg](../design/shots/nature-usual.jpg) | [nature](nature.md) | The usual height, Great Delta | old | `look.sh` |
| [nature-small.jpg](../design/shots/nature-small.jpg) | [nature](nature.md) | Driftwood, weed and flowers on Great Delta, rocks on Storm Coast | old | `look.sh` |
| [nature-weather.jpg](../design/shots/nature-weather.jpg) | [nature](nature.md) | Snow on the White Sea, and the heath of the fjords at the end of winter | old | `look.sh` |
| [under-sea-attack.jpg](../design/shots/under-sea-attack.jpg) | [under-sea](under-sea.md) | The first attack of a submarine on the range of the armoury | old | `armoury.sh` |
| [under-sea-floor.jpg](../design/shots/under-sea-floor.jpg) | [under-sea](under-sea.md) | A reef with light from above, and a ship of this battle at its first and at its second Ebb | old | `under.sh` |
| [places-to-capture.jpg](../design/shots/places-to-capture.jpg) | [rules](rules.md) | Free places on the left, held ones on the right | old | by hand: tools/look.sh with --places; --home=yes of tools/stage.sh says where they are |
| [places-fortress.jpg](../design/shots/places-fortress.jpg) | [rules](rules.md) | The fortress of Storm Coast in the hands of Germany | old | by hand: tools/look.sh --places --hud |
| [station-twelve-low-water.jpg](../design/shots/station-twelve-low-water.jpg) | [station-twelve](station-twelve.md) | Sunken Harbour at the lowest water | old | `sea.sh` |
| [station-twelve-rising.jpg](../design/shots/station-twelve-rising.jpg) | [station-twelve](station-twelve.md) | The sea comes back: only the great street is left | old | `sea.sh` |

### Coasts

| Picture | Page | What it shows | Which one | How, or why it stays |
| --- | --- | --- | --- | --- |
| [bay-of-the-mount.jpg](../design/shots/bay-of-the-mount.jpg) | [maps](maps.md) | Bay of the Mount at Ebb and at Flood | old | `sea.sh` |
| [big-maps-coral.jpg](../design/shots/big-maps-coral.jpg) | [maps](maps.md) | Coral Isles: three places at Ebb on the left, three at Flood on the right | old | `sea.sh` |
| [big-maps-ember.jpg](../design/shots/big-maps-ember.jpg) | [maps](maps.md) | Ember Island: the crater at Ebb and at Flood, a lava ridge over the black beach, Sulphur Battery, and a headland at Ebb and at Flood | old | `sea.sh` |
| [big-maps-estuary.jpg](../design/shots/big-maps-estuary.jpg) | [maps](maps.md) | Amber Estuary: the shipyard and the mouth at Ebb and at Flood, woods, marsh and the gate of ice | old | `sea.sh` |
| [big-maps-fjords.jpg](../design/shots/big-maps-fjords.jpg) | [maps](maps.md) | Northern Fjords at Ebb and at Flood, and four of its places | old | `sea.sh` |
| [big-maps-great-delta.jpg](../design/shots/big-maps-great-delta.jpg) | [maps](maps.md) | Great Delta at Ebb and at Flood, and four of its places | old | `sea.sh` |
| [big-maps-salt-coast.jpg](../design/shots/big-maps-salt-coast.jpg) | [maps](maps.md) | Salt Coast at Ebb and at Flood, and four of its places | old | `sea.sh` |
| [big-maps-storm-coast.jpg](../design/shots/big-maps-storm-coast.jpg) | [maps](maps.md) | Storm Coast at Ebb and at Flood, Tempest Fort and three other places | old | `sea.sh` |
| [big-maps-ember-night.jpg](../design/shots/big-maps-ember-night.jpg) | [maps](maps.md) | At night: Crater Fortress, and Pearl Fortress on Coral Isles | old | `sea.sh` |
| [big-maps-estuary-night.jpg](../design/shots/big-maps-estuary-night.jpg) | [maps](maps.md) | Amber Estuary at night: the shipyard, and the gate of ice under the moon | old | `sea.sh` |
| [nile-delta.jpg](../design/shots/nile-delta.jpg) | [maps](maps.md) | Nile Delta at Ebb and at Flood | old | `sea.sh` |
| [malacca.jpg](../design/shots/malacca.jpg) | [maps](maps.md) | Strait of Malacca | old | `sea.sh` |
| [white-sea.jpg](../design/shots/white-sea.jpg) | [maps](maps.md) | White Sea at Ebb, when the ice cracks, when it breaks, and at Flood | old | `sea.sh` |
| [fair-starts-fjords.jpg](../design/shots/fair-starts-fjords.jpg) | [maps](maps.md) | The land around start 2 of Northern Fjords, at low and at high water | old | `sea.sh` |
| [POINT-32-storm-near.jpg](../design/shots/POINT-32-storm-near.jpg) | [maps](maps.md) | The bay, Gull Island and the fords, at Ebb and at Flood | old | `sea.sh` |
| [new-coast-isles.jpg](../design/shots/new-coast-isles.jpg) | [new-coast](new-coast.md) | A chain of islands at Ebb | old | `sea.sh` |
| [new-coast-plans.jpg](../design/shots/new-coast-plans.jpg) | [new-coast](new-coast.md) | Six coasts, each at Ebb and at Flood | stays | the coasts as the tool for new land paints them, and that paints them the same today |
| [own-coast-first.jpg](../design/shots/own-coast-first.jpg) | [own-coast](own-coast.md) | Ten rough strokes, and the coast that the game made of them at low water and at high water | stays | strokes on paper and the plan of the coast: painted the same today |
| [own-coast-repair.jpg](../design/shots/own-coast-repair.jpg) | [own-coast](own-coast.md) | Islands without a way between them, and what Repair makes of them | stays | two plans of a coast: painted the same today |
| [own-coast-3-battle.jpg](../design/shots/own-coast-3-battle.jpg) | [own-coast](own-coast.md) | A battle on that coast, north of its citadel at low water | old | by hand: tools/look.sh with --map= and the code of an own coast |

### Soldiers at work

| Picture | Page | What it shows | Which one | How, or why it stays |
| --- | --- | --- | --- | --- |
| [39-battle.jpg](../design/shots/39-battle.jpg) | a tool or a folder |  | stays | a pull request links it by the name of a branch |
| [39-aim.jpg](../design/shots/39-aim.jpg) | a tool or a folder |  | old | `strips.sh` |
| [39-shots.jpg](../design/shots/39-shots.jpg) | a tool or a folder |  | old | `strips.sh` |
| [39-work.jpg](../design/shots/39-work.jpg) | a tool or a folder |  | old | `strips.sh` |
| [39-house.jpg](../design/shots/39-house.jpg) | a tool or a folder |  | old | `strips.sh` |
| [39-leap.jpg](../design/shots/39-leap.jpg) | a tool or a folder |  | old | `strips.sh` |
| [39-transport.jpg](../design/shots/39-transport.jpg) | a tool or a folder |  | old | `strips.sh` |

### Ships and fleets

| Picture | Page | What it shows | Which one | How, or why it stays |
| --- | --- | --- | --- | --- |
| [fleet-night.jpg](../design/shots/fleet-night.jpg) | [fleet](fleet.md) | at night | old | `stage.sh` |
| [main-tanks-nile.jpg](../design/shots/main-tanks-nile.jpg) | [main-tanks](main-tanks.md) | An attack of Egypt on the Nile Delta: two Bulwarks at the bridge, Thunderheads and Sun Chariots behind them | stays | the moment of an attack in a match that was measured on that day |
| [main-tanks-storm.jpg](../design/shots/main-tanks-storm.jpg) | [main-tanks](main-tanks.md) | An attack of Egypt on Storm Coast: five Bulwarks on the road, Thunderheads behind them | stays | the moment of an attack in a match that was measured on that day |
| [sea-power-hand.jpg](../design/shots/sea-power-hand.jpg) | [sea-power](sea-power.md) | The second match by hand, 15:09: the fleet meets that of the enemy in the strait at high water | stays | the diary of a match that was played by hand |
| [sea-power-landing.jpg](../design/shots/sea-power-landing.jpg) | [sea-power](sea-power.md) | At high water a fleet fires over the sea wall into a base | stays | the diary of one match, with its seed |
| [sea-power-reach.jpg](../design/shots/sea-power-reach.jpg) | [sea-power](sea-power.md) | Five Lamplighters at high water: the line around all of them, and what they hit | stays | the diary of a match that was played by hand |
| [fourth-evening-dusk.jpg](../design/shots/fourth-evening-dusk.jpg) | [fourth-evening](fourth-evening.md) | A base at dusk on Northern Fjords, before and now | stays | the diary of an evening that was played, with before and now |
| [fourth-evening-find.jpg](../design/shots/fourth-evening-find.jpg) | [fourth-evening](fourth-evening.md) | Mint ships in mint water, and a fight in the fog | stays | the diary of an evening that was played, with before and now |
| [fourth-evening-fog.jpg](../design/shots/fourth-evening-fog.jpg) | [fourth-evening](fourth-evening.md) | Fog at dusk, before and now | stays | the diary of an evening that was played, with before and now |
| [fourth-evening-fogday.jpg](../design/shots/fourth-evening-fogday.jpg) | [fourth-evening](fourth-evening.md) | Fog by day, before and now | stays | the diary of an evening that was played, with before and now |
| [fourth-evening-goal.jpg](../design/shots/fourth-evening-goal.jpg) | [fourth-evening](fourth-evening.md) | The mark of a goal, before and now | stays | the diary of an evening that was played, with before and now |
| [fourth-evening-ice.jpg](../design/shots/fourth-evening-ice.jpg) | [fourth-evening](fourth-evening.md) | Ice: drive around | stays | the diary of an evening that was played, with before and now |
| [fourth-evening-rice.jpg](../design/shots/fourth-evening-rice.jpg) | [fourth-evening](fourth-evening.md) | Flooded rice plots, before and now | stays | the diary of an evening that was played, with before and now |
| [fourth-evening-truck.jpg](../design/shots/fourth-evening-truck.jpg) | [fourth-evening](fourth-evening.md) | One shot at the truck: the income at 4:56 and at 7:00 | stays | the diary of an evening that was played, with before and now |
| [strongholds-first.jpg](../design/shots/strongholds-first.jpg) | [strongholds](strongholds.md) | Six guns before and now | stays | before and now, of the work on guns and walls |
| [strongholds-strips.jpg](../design/shots/strongholds-strips.jpg) | [strongholds](strongholds.md) | Every gun from its rest to its end | stays | before and now, of the work on guns and walls |
| [strongholds-walls.jpg](../design/shots/strongholds-walls.jpg) | [strongholds](strongholds.md) | Walls of both sides before and now | stays | before and now, of the work on guns and walls |
| [sea-power-arrival.jpg](../design/shots/sea-power-arrival.jpg) | [sea-power](sea-power.md) | The small ship on the clock: this fleet will be there in the middle of the high water | old | by hand: choose warships and point at water far away, then cut the clock out |
| [sea-power-hits.jpg](../design/shots/sea-power-hits.jpg) | [sea-power](sea-power.md) | A building that ships hit: fire out of the wall, pieces that fly, black smoke | old | `stage.sh` |

### Shots, stories and other pages

| Picture | Page | What it shows | Which one | How, or why it stays |
| --- | --- | --- | --- | --- |
| [firepower-families.jpg](../design/shots/firepower-families.jpg) | [firepower](firepower.md) | Four sheets of the shooting range, each from the barrel to the hit | old | by hand: tools/range.py, and four of its sheets one below the other |
| [spies-models.jpg](../design/shots/spies-models.jpg) | [spies](spies.md) | The two spies | old | `stage.sh` |
| [spies-power.jpg](../design/shots/spies-power.jpg) | [spies](spies.md) |  | old | by hand: a match with a spy at the door of a building |
| [spies-slip.jpg](../design/shots/spies-slip.jpg) | [spies](spies.md) |  | old | by hand: a match with a spy at the door of a building |
| [spies-watched.jpg](../design/shots/spies-watched.jpg) | [spies](spies.md) |  | old | by hand: a match with a spy at the door of a building |
| [mission-pace-arms.jpg](../design/shots/mission-pace-arms.jpg) | [mission-pace](mission-pace.md) | Nine Arms: the day manager comes through the south gate | old | `look.sh` |
| [mission-pace-mount.jpg](../design/shots/mission-pace-mount.jpg) | [mission-pace](mission-pace.md) | The Mount at high water: the ships are yours | old | `look.sh` |
| [mission-pace-parcel.jpg](../design/shots/mission-pace-parcel.jpg) | [mission-pace](mission-pace.md) | The first seconds of The Parcel: the goal, the crate and the army in one picture | old | `look.sh` |
| [mission-pace-shift.jpg](../design/shots/mission-pace-shift.jpg) | [mission-pace](mission-pace.md) | First Shift: the last wave stands on the sand, and the sea comes in | old | `look.sh` |
| [story-lost.jpg](../design/shots/story-lost.jpg) | [story](story.md) | The page, at the moment where it was lost | old | `story.sh` |
| [story-run.jpg](../design/shots/story-run.jpg) | [story](story.md) | A lost match from its beginning to its end, six moments of the twenty seconds | old | `story.sh` |
| [story-sides.jpg](../design/shots/story-sides.jpg) | [story](story.md) | Three sides in one match: the own one, in blue, falls behind in the second half | old | `story.sh` |
| [35-film-giant.jpg](../design/shots/35-film-giant.jpg) | [film](film.md) | A giant is shot at, staggers, and falls into the sea | old | `film.sh` |
| [arabic-together.jpg](../design/shots/arabic-together.jpg) | [arabic](arabic.md) | One match on two computers | old | `together.sh` |
| [whole-war-battle.jpg](../design/shots/whole-war-battle.jpg) | [whole-war](whole-war.md) | In the leader's base | stays | the diary of a war that was played |
| [whole-war-yours.jpg](../design/shots/whole-war-yours.jpg) | [whole-war](whole-war.md) | The moment of the victory | stays | the diary of a war that was played |
| [tidy-downfall.jpg](../design/shots/tidy-downfall.jpg) | [whole-war](whole-war.md) | The leader's main building falls | stays | the end of a war that a tool prepared for 0.27 |
| [wiki-page.jpg](../design/shots/wiki-page.jpg) | [wiki](wiki.md) | A page | old | `python3` |
| [wiki-coast.jpg](../design/shots/wiki-coast.jpg) | [wiki](wiki.md) | A coast from above | old | `python3` |

### Comparisons, judges' sheets and faults: they stay

| Picture | Page | What it shows | Which one | How, or why it stays |
| --- | --- | --- | --- | --- |
| [arabic-build-menu.jpg](../design/shots/arabic-build-menu.jpg) | [arabic](arabic.md) | The build menu before and after | stays | before and after, of the day when it was changed |
| [arabic-daily.jpg](../design/shots/arabic-daily.jpg) | [arabic](arabic.md) | The daily challenge before and after | stays | before and after, of the day when it was changed |
| [arabic-keyboard.jpg](../design/shots/arabic-keyboard.jpg) | [arabic](arabic.md) | The keyboard before and after | stays | before and after, of the day when it was changed |
| [arabic-keys-strip.jpg](../design/shots/arabic-keys-strip.jpg) | [arabic](arabic.md) | The strip with the keys before and after | stays | before and after, of the day when it was changed |
| [alive-1.jpg](../design/shots/alive-1.jpg) | [alive](alive.md) | Halberd, bulwark and mule, before and now: at rest, starting, on sand, on snow | stays | before and now, of December 31, 2026 |
| [alive-2.jpg](../design/shots/alive-2.jpg) | [alive](alive.md) | Gold runner, thunderhead and furnace, before and now | stays | before and now, of December 31, 2026 |
| [arrive-fallen.jpg](../design/shots/arrive-fallen.jpg) | [arrive-together](arrive-together.md) | Before and now | stays | before and after a repair |
| [arrive-short.jpg](../design/shots/arrive-short.jpg) | [arrive-together](arrive-together.md) | The Mule gets the money, the Sun Chariot waits | stays | before and after a repair |
| [clever-at-the-door.jpg](../design/shots/clever-at-the-door.jpg) | [clever](clever.md) |  | stays | moments of matches that were measured on that day |
| [clever-feint.jpg](../design/shots/clever-feint.jpg) | [clever](clever.md) |  | stays | moments of matches that were measured on that day |
| [clever-meets.jpg](../design/shots/clever-meets.jpg) | [clever](clever.md) |  | stays | moments of matches that were measured on that day |
| [clever-retreat.jpg](../design/shots/clever-retreat.jpg) | [clever](clever.md) |  | stays | moments of matches that were measured on that day |
| [clever-trap.jpg](../design/shots/clever-trap.jpg) | [clever](clever.md) |  | stays | moments of matches that were measured on that day |
| [close-ups-coat.jpg](../design/shots/close-ups-coat.jpg) | a tool or a folder |  | stays | before and after the ten worst from near |
| [close-ups-second-round.jpg](../design/shots/close-ups-second-round.jpg) | [close-ups](close-ups.md) | close-ups-second-round.jpg | stays | before and after the ten worst from near |
| [close-ups-worst-ten.jpg](../design/shots/close-ups-worst-ten.jpg) | [close-ups](close-ups.md) | close-ups-worst-ten.jpg | stays | before and after the ten worst from near |
| [drills-bridge.jpg](../design/shots/drills-bridge.jpg) | [drills](drills.md) | Thirty tanks over a bridge in each direction | stays | plans out of a measurement, before and now |
| [drills-gap.jpg](../design/shots/drills-gap.jpg) | [drills](drills.md) | Twelve tanks through a gap of two cells | stays | plans out of a measurement, before and now |
| [drills-harbour.jpg](../design/shots/drills-harbour.jpg) | [drills](drills.md) | Four large ships out of the harbour and four into it | stays | plans out of a measurement, before and now |
| [drills-standing.jpg](../design/shots/drills-standing.jpg) | [drills](drills.md) | Before and now: a bay, a dock and the yard of a factory | stays | plans out of a measurement, before and now |
| [evening30-clock.jpg](../design/shots/evening30-clock.jpg) | [whole-evening](whole-evening.md) | Before: the time of the sea is covered | stays | what was found in evenings that were played: faults and their repair |
| [evening30-helicopters.jpg](../design/shots/evening30-helicopters.jpg) | [whole-evening](whole-evening.md) | A heap of helicopters, before | stays | what was found in evenings that were played: faults and their repair |
| [evening30-jetty.jpg](../design/shots/evening30-jetty.jpg) | [whole-evening](whole-evening.md) | A jetty in the meadow, before | stays | what was found in evenings that were played: faults and their repair |
| [evening30-ships.jpg](../design/shots/evening30-ships.jpg) | [whole-evening](whole-evening.md) | Thirty ships | stays | what was found in evenings that were played: faults and their repair |
| [evening30-watching.jpg](../design/shots/evening30-watching.jpg) | [whole-evening](whole-evening.md) | Out and watching, before and now | stays | what was found in evenings that were played: faults and their repair |
| [evening30-water.jpg](../design/shots/evening30-water.jpg) | [whole-evening](whole-evening.md) | A straight line in the water | stays | what was found in evenings that were played: faults and their repair |
| [evening31-base-flat.jpg](../design/shots/evening31-base-flat.jpg) | [whole-evening](whole-evening.md) | After 34 seconds | stays | what was found in evenings that were played: faults and their repair |
| [evening31-fleet-pile.jpg](../design/shots/evening31-fleet-pile.jpg) | [whole-evening](whole-evening.md) | Sixty ships in a small bay | stays | what was found in evenings that were played: faults and their repair |
| [evening31-night-battle.jpg](../design/shots/evening31-night-battle.jpg) | [whole-evening](whole-evening.md) | Fleets at night | stays | what was found in evenings that were played: faults and their repair |
| [evening31-reason-covered.jpg](../design/shots/evening31-reason-covered.jpg) | [whole-evening](whole-evening.md) | The reason is covered, before | stays | what was found in evenings that were played: faults and their repair |
| [evening32-arabic-victory.jpg](../design/shots/evening32-arabic-victory.jpg) | [whole-evening](whole-evening.md) | The victory in Arabic | stays | what was found in evenings that were played: faults and their repair |
| [evening32-fog-edge.jpg](../design/shots/evening32-fog-edge.jpg) | [whole-evening](whole-evening.md) | Seen and unseen land in fog: the clouds of the unknown are dark | stays | what was found in evenings that were played: faults and their repair |
| [evening32-survival-end.jpg](../design/shots/evening32-survival-end.jpg) | [whole-evening](whole-evening.md) | Survival: its last page, and the clock in the last minute | stays | what was found in evenings that were played: faults and their repair |
| [evening32-two-players.jpg](../design/shots/evening32-two-players.jpg) | [whole-evening](whole-evening.md) | Two people: what is seen brings its ground with it | stays | what was found in evenings that were played: faults and their repair |
| [evening33-bay.jpg](../design/shots/evening33-bay.jpg) | [whole-evening](whole-evening.md) | New ships at about 8:00, and the same fleet after a click into the bay | stays | what was found in evenings that were played: faults and their repair |
| [evening33-fort.jpg](../design/shots/evening33-fort.jpg) | [whole-evening](whole-evening.md) | Waiting in the riverbed, and the four behind the wall | stays | what was found in evenings that were played: faults and their repair |
| [evening33-yard.jpg](../design/shots/evening33-yard.jpg) | [whole-evening](whole-evening.md) | The yard at 4:18 and at 8:12 | stays | what was found in evenings that were played: faults and their repair |
| [evening34-computer.jpg](../design/shots/evening34-computer.jpg) | [whole-evening](whole-evening.md) | The computer: an army that waits, and its fleet at the dock | stays | what was found in evenings that were played: faults and their repair |
| [evening34-gathering.jpg](../design/shots/evening34-gathering.jpg) | [whole-evening](whole-evening.md) | A gathering point | stays | what was found in evenings that were played: faults and their repair |
| [evening34-two-columns.jpg](../design/shots/evening34-two-columns.jpg) | [whole-evening](whole-evening.md) | Two columns in one gap | stays | what was found in evenings that were played: faults and their repair |
| [third-evening-autumn.jpg](../design/shots/third-evening-autumn.jpg) | [third-evening](third-evening.md) | A base on the autumn coast, before and now | stays | the third evening: what was found in 0.33 and how it looks after its repair |
| [third-evening-dragon.jpg](../design/shots/third-evening-dragon.jpg) | [third-evening](third-evening.md) | The dragon over violet soldiers, before and now | stays | the third evening: what was found in 0.33 and how it looks after its repair |
| [third-evening-ground.jpg](../design/shots/third-evening-ground.jpg) | [third-evening](third-evening.md) | The ground of a fight of 50: 0.32, 0.33, now | stays | the third evening: what was found in 0.33 and how it looks after its repair |
| [third-evening-sides.jpg](../design/shots/third-evening-sides.jpg) | [third-evening](third-evening.md) | Missile teams and guards of clay, before and now | stays | the third evening: what was found in 0.33 and how it looks after its repair |
| [third-evening-signs.jpg](../design/shots/third-evening-signs.jpg) | [third-evening](third-evening.md) | A fight of 500, 0.33 and now | stays | the third evening: what was found in 0.33 and how it looks after its repair |
| [fifth-evening-first.jpg](../design/shots/fifth-evening-first.jpg) | [fifth-evening](fifth-evening.md) | Minute 7:27, minute 8:34, the end | stays | the diary of an evening that was played, with what was repaired |
| [fifth-evening-ford.jpg](../design/shots/fifth-evening-ford.jpg) | [fifth-evening](fifth-evening.md) | Match 9, match 10 three times, match 11 twice | stays | the diary of an evening that was played, with what was repaired |
| [fifth-evening-lost.jpg](../design/shots/fifth-evening-lost.jpg) | [fifth-evening](fifth-evening.md) | Matches 2, 3, 4, 5, 6 and 8 | stays | the diary of an evening that was played, with what was repaired |
| [fifth-evening-missions.jpg](../design/shots/fifth-evening-missions.jpg) | [fifth-evening](fifth-evening.md) | The Parcel, The Wrong Light, This Seat Is Taken | stays | the diary of an evening that was played, with what was repaired |
| [fifth-evening-repairs.jpg](../design/shots/fifth-evening-repairs.jpg) | [fifth-evening](fifth-evening.md) | The sign for a missing truck, the gate, the vent of one's own | stays | the diary of an evening that was played, with what was repaired |
| [first-hour-now-1.jpg](../design/shots/first-hour-now-1.jpg) | [first-hour](first-hour.md) |  | stays | what a stranger saw in the first hour, then and after the repair |
| [first-hour-now-2.jpg](../design/shots/first-hour-now-2.jpg) | [first-hour](first-hour.md) |  | stays | what a stranger saw in the first hour, then and after the repair |
| [first-hour-now-3.jpg](../design/shots/first-hour-now-3.jpg) | [first-hour](first-hour.md) |  | stays | what a stranger saw in the first hour, then and after the repair |
| [first-hour-now-4.jpg](../design/shots/first-hour-now-4.jpg) | [first-hour](first-hour.md) |  | stays | what a stranger saw in the first hour, then and after the repair |
| [first-hour-was-1.jpg](../design/shots/first-hour-was-1.jpg) | [first-hour](first-hour.md) |  | stays | what a stranger saw in the first hour, then and after the repair |
| [first-hour-was-10.jpg](../design/shots/first-hour-was-10.jpg) | [first-hour](first-hour.md) |  | stays | what a stranger saw in the first hour, then and after the repair |
| [first-hour-was-2.jpg](../design/shots/first-hour-was-2.jpg) | [first-hour](first-hour.md) |  | stays | what a stranger saw in the first hour, then and after the repair |
| [first-hour-was-3.jpg](../design/shots/first-hour-was-3.jpg) | [first-hour](first-hour.md) |  | stays | what a stranger saw in the first hour, then and after the repair |
| [first-hour-was-4.jpg](../design/shots/first-hour-was-4.jpg) | [first-hour](first-hour.md) |  | stays | what a stranger saw in the first hour, then and after the repair |
| [first-hour-was-5.jpg](../design/shots/first-hour-was-5.jpg) | [first-hour](first-hour.md) |  | stays | what a stranger saw in the first hour, then and after the repair |
| [first-hour-was-6.jpg](../design/shots/first-hour-was-6.jpg) | [first-hour](first-hour.md) |  | stays | what a stranger saw in the first hour, then and after the repair |
| [first-hour-was-7.jpg](../design/shots/first-hour-was-7.jpg) | [first-hour](first-hour.md) |  | stays | what a stranger saw in the first hour, then and after the repair |
| [first-hour-was-8.jpg](../design/shots/first-hour-was-8.jpg) | [first-hour](first-hour.md) |  | stays | what a stranger saw in the first hour, then and after the repair |
| [first-hour-was-9.jpg](../design/shots/first-hour-was-9.jpg) | [first-hour](first-hour.md) |  | stays | what a stranger saw in the first hour, then and after the repair |
| [first-hour-was-mission.jpg](../design/shots/first-hour-was-mission.jpg) | [first-hour](first-hour.md) |  | stays | what a stranger saw in the first hour, then and after the repair |
| [second-stranger-defeat.jpg](../design/shots/second-stranger-defeat.jpg) | [second-stranger](second-stranger.md) | Medium, again: the page says what broke me | stays | what a stranger saw on that day |
| [second-stranger-first-match.jpg](../design/shots/second-stranger-first-match.jpg) | [second-stranger](second-stranger.md) | The first match behind PLAY, now | stays | what a stranger saw on that day |
| [second-stranger-soldiers.jpg](../design/shots/second-stranger-soldiers.jpg) | [second-stranger](second-stranger.md) | Above: the soldiers at the end of a match before. Below: now | stays | what a stranger saw on that day |
| [third-stranger-end.jpg](../design/shots/third-stranger-end.jpg) | [third-stranger](third-stranger.md) | 48:44, my ally's drones in her base, shortly before the end | stays | what a stranger saw on that day |
| [third-stranger-stolen.jpg](../design/shots/third-stranger-stolen.jpg) | [third-stranger](third-stranger.md) | 8:40, three spies at the refinery: stolen, 800 | stays | what a stranger saw on that day |
| [third-stranger-visit.jpg](../design/shots/third-stranger-visit.jpg) | [third-stranger](third-stranger.md) | 6:11, the visit: two of her ships, and the boats of my ally are there already | stays | what a stranger saw on that day |
| [fourth-stranger-again.jpg](../design/shots/fourth-stranger-again.jpg) | [fourth-stranger](fourth-stranger.md) | Mona is back in it. It stands still until somebody presses play | stays | what two strangers saw on that day |
| [fourth-stranger-both.jpg](../design/shots/fourth-stranger-both.jpg) | [fourth-stranger](fourth-stranger.md) | Both have opened a match. Mona, in Arabic, gets the key that leads to Karim | stays | what two strangers saw on that day |
| [fourth-stranger-fallen.jpg](../design/shots/fourth-stranger-fallen.jpg) | [fourth-stranger](fourth-stranger.md) | Mona has no base any more. Both are told what helps, and she plays on | stays | what two strangers saw on that day |
| [fourth-stranger-money.jpg](../design/shots/fourth-stranger-money.jpg) | [fourth-stranger](fourth-stranger.md) | More money for the weaker friend | stays | what two strangers saw on that day |
| [fourth-stranger-saved.jpg](../design/shots/fourth-stranger-saved.jpg) | [fourth-stranger](fourth-stranger.md) | A saved match with friends: together, or alone | stays | what two strangers saw on that day |
| [great-first.jpg](../design/shots/great-first.jpg) | [great-moments](great-moments.md) | Six of the ten pictures of each moment, before | stays | the sheets of the judge, before and after |
| [great-now.jpg](../design/shots/great-now.jpg) | [great-moments](great-moments.md) | Six of the ten pictures of each moment, before above and now below | stays | the sheets of the judge, before and after |
| [hits-buildings-0.jpg](../design/shots/hits-buildings-0.jpg) | [hits-buildings](hits-buildings.md) | round 0 | stays | the rounds of the judge |
| [hits-buildings-1.jpg](../design/shots/hits-buildings-1.jpg) | [hits-buildings](hits-buildings.md) | 1 | stays | the rounds of the judge |
| [hits-buildings-2.jpg](../design/shots/hits-buildings-2.jpg) | [hits-buildings](hits-buildings.md) | 2 | stays | the rounds of the judge |
| [hits-buildings-3.jpg](../design/shots/hits-buildings-3.jpg) | [hits-buildings](hits-buildings.md) | 3 | stays | the rounds of the judge |
| [hits-buildings-4.jpg](../design/shots/hits-buildings-4.jpg) | [hits-buildings](hits-buildings.md) | 4 | stays | the rounds of the judge |
| [hits-buildings-5.jpg](../design/shots/hits-buildings-5.jpg) | [hits-buildings](hits-buildings.md) | 5 | stays | the rounds of the judge |
| [hits-buildings.jpg](../design/shots/hits-buildings.jpg) | [hits-buildings](hits-buildings.md) | Before and now | stays | the rounds of the judge |
| [hits-units-round-5.jpg](../design/shots/hits-units-round-5.jpg) | [hits-units](hits-units.md) | Before and now | stays | the rounds of the judge |
| [look-before-now.jpg](../design/shots/look-before-now.jpg) | [battle-look](battle-look.md) | Before on the left, now on the right | stays | the rounds of the judge, and before and after |
| [look-crowds.jpg](../design/shots/look-crowds.jpg) | [battle-look](battle-look.md) | Without it on the left, with it on the right, after 8 seconds | stays | the rounds of the judge, and before and after |
| [look-now.jpg](../design/shots/look-now.jpg) | [battle-look](battle-look.md) | The twelve moments at the end of the climb | stays | the rounds of the judge, and before and after |
| [look-round-0.jpg](../design/shots/look-round-0.jpg) | [battle-look](battle-look.md) | Round 0 | stays | the rounds of the judge, and before and after |
| [look-smoke-night.jpg](../design/shots/look-smoke-night.jpg) | [battle-look](battle-look.md) | Before on the left, now on the right | stays | the rounds of the judge, and before and after |
| [light-enlarge.jpg](../design/shots/light-enlarge.jpg) | [light](light.md) | The full picture, Fsr as now, Fsr2: the rotors fall apart | stays | a comparison of ways to draw |
| [light-gather.jpg](../design/shots/light-gather.jpg) | [light](light.md) | The full picture, as now, gathered over several pictures; the camera moves | stays | a comparison of ways to draw |
| [light-hdr.jpg](../design/shots/light-hdr.jpg) | [light](light.md) | Left without HDR, in the middle with it, right only what is brighter than white | stays | a comparison of ways to draw |
| [light-mirror.jpg](../design/shots/light-mirror.jpg) | [light](light.md) | The sea without it, the first try, the second try | stays | a comparison of ways to draw |
| [firepower-day.jpg](../design/shots/firepower-day.jpg) | [firepower](firepower.md) | Before and after | stays | before and after |
| [firepower-night.jpg](../design/shots/firepower-night.jpg) | [firepower](firepower.md) | At night, before and after | stays | before and after |
| [shots-two-day.jpg](../design/shots/shots-two-day.jpg) | [firepower](firepower.md) | Before and now, by day, as large as a player sees it | stays | before and after |
| [shots-two-night.jpg](../design/shots/shots-two-night.jpg) | [firepower](firepower.md) | Before and now, at night | stays | before and after |
| [fleet-before-after.jpg](../design/shots/fleet-before-after.jpg) | [fleet](fleet.md) | all before and after | stays | before and after |
| [interface-battle.jpg](../design/shots/interface-battle.jpg) | [ui-review](ui-review.md) | interface-battle.jpg | stays | before and after |
| [interface-missions.jpg](../design/shots/interface-missions.jpg) | [ui-review](ui-review.md) | interface-missions.jpg | stays | before and after |
| [middle-falls-1.jpg](../design/shots/middle-falls-1.jpg) | [middle-game](middle-game.md) | The base of a beaten computer goes up from the middle outward | stays | before, and what the repair looked like |
| [middle-falls-2.jpg](../design/shots/middle-falls-2.jpg) | [middle-game](middle-game.md) | Two seconds later | stays | before, and what the repair looked like |
| [middle-was-waits.jpg](../design/shots/middle-was-waits.jpg) | [middle-game](middle-game.md) | Minute 7: the army has to wait until minute 15 | stays | before, and what the repair looked like |
| [drafts-0.22.jpg](../design/shots/drafts-0.22.jpg) | a tool or a folder |  | stays | two versions between which a judge chose |
| [round-5-0.22.jpg](../design/shots/round-5-0.22.jpg) | a tool or a folder |  | stays | the rounds of the judge |
| [round-6-0.23.jpg](../design/shots/round-6-0.23.jpg) | a tool or a folder |  | stays | the rounds of the judge |
| [round-7-0.23.jpg](../design/shots/round-7-0.23.jpg) | a tool or a folder |  | stays | the rounds of the judge |
| [ways-to-play-0.24.jpg](../design/shots/ways-to-play-0.24.jpg) | a tool or a folder |  | stays | the way of the first screen in 0.24 |
| [nature-before-after.jpg](../design/shots/nature-before-after.jpg) | [nature](nature.md) | Great Delta, Storm Coast and Amber Estuary, before and after | stays | before and after |
| [player-base-calls.jpg](../design/shots/player-base-calls.jpg) | [player](player.md) | The base is hit while the tanks explore elsewhere | stays | a fault and its repair |
| [player-base-falls.jpg](../design/shots/player-base-falls.jpg) | [player](player.md) | The base falls and the picture shows nothing of it | stays | a fault and its repair |
| [set-up-short-en.jpg](../design/shots/set-up-short-en.jpg) | [interface](interface.md) |  | stays | before and after |
| [ten-countries-before.jpg](../design/shots/ten-countries-before.jpg) | [ten-countries](ten-countries.md) | Before | stays | before |
| [ten-countries-companies.jpg](../design/shots/ten-countries-companies.jpg) | [ten-countries](ten-countries.md) | Before and after, from the normal height | stays | before and after |
| [veteran-front.jpg](../design/shots/veteran-front.jpg) | [veteran](veteran.md) | 16 tanks and their escort now | stays | what a player who knows such games saw, before and after |
| [veteran-single-file.jpg](../design/shots/veteran-single-file.jpg) | [veteran](veteran.md) | An army of 55 on its way, before | stays | what a player who knows such games saw, before and after |
| [weight-others.jpg](../design/shots/weight-others.jpg) | [weight](weight.md) | A light truck, the magnet crane and a helicopter | stays | before and after |
| [weight-tank.jpg](../design/shots/weight-tank.jpg) | [weight](weight.md) | One tank before and after | stays | before and after |
| [POINT-27-weapons.jpg](../design/shots/POINT-27-weapons.jpg) | [models](models.md) | All 31 before and after | stays | before and after |
| [battle-music-line.jpg](../design/shots/battle-music-line.jpg) | [battle-music](battle-music.md) | battle-music-line.jpg | stays | a drawing of a measurement |
| [own-sounds.jpg](../design/shots/own-sounds.jpg) | [own-sounds](next/own-sounds.md) | Each sound before and now | stays | sounds as pictures |
| [pictures-near.jpg](../design/shots/download/pictures-near.jpg) | [download](download.md) | The worst places, before and now | stays | measurements, before and now |
| [sound-short.jpg](../design/shots/download/sound-short.jpg) | [download-sound](download-sound.md) | Spectra of the worst short sounds | stays | measurements, before and now |
| [sound-speech.jpg](../design/shots/download/sound-speech.jpg) | [download-sound](download-sound.md) | Spectra of the worst speech | stays | measurements, before and now |
| [sound-spread.jpg](../design/shots/download/sound-spread.jpg) | [download-sound](download-sound.md) | How the files are spread | stays | measurements, before and now |
| [trailer-sheet.jpg](../design/shots/trailer-sheet.jpg) | [trailer](trailer.md) | The long one, two pictures of each shot | stays | the trailer as it is: a new one gets a new sheet |
| [clear-two-grounds.jpg](../design/shots/clear-two-grounds.jpg) | [clear-two](clear-two.md) | Armies on five grounds, before and now | stays | before and now, of the thread that made units stand out from the ground |
| [clear-two-river.jpg](../design/shots/clear-two-river.jpg) | [clear-two](clear-two.md) | High water, a fight of 500 and the night, before and now | stays | before and now, of the thread that made units stand out from the ground |
| [castle.jpg](lighter/castle.jpg) | [lighter](lighter.md) | A battle around a castle, version 0.33 above and the lighter one below | stays | version 0.33 and the lighter one beside each other |
| [storm.jpg](lighter/storm.jpg) | [lighter](lighter.md) | A battle at sea in a storm at night, version 0.33 above and the lighter one below | stays | version 0.33 and the lighter one beside each other |
| [battle.jpg](lighter-two/battle.jpg) | [lighter-two](lighter-two.md) | A battle at sea, without this work above and with it below | stays | the same moment without the lighter work and with it |
| [storm.jpg](lighter-two/storm.jpg) | [lighter-two](lighter-two.md) | The same in a storm at night, without this work above and with it below | stays | the same moment without the lighter work and with it |
| [pairs-1.jpg](open-mistakes/pairs-1.jpg) | [open-mistakes](open-mistakes.md) | 1 | stays | before and now, of the thread that repaired them |
| [pairs-2.jpg](open-mistakes/pairs-2.jpg) | [open-mistakes](open-mistakes.md) | 2 | stays | before and now, of the thread that repaired them |
| [pairs-3.jpg](open-mistakes/pairs-3.jpg) | [open-mistakes](open-mistakes.md) | 3 | stays | before and now, of the thread that repaired them |
| [worst.jpg](open-mistakes/worst.jpg) | [open-mistakes](open-mistakes.md) | Above how it was, below how it is | stays | before and now, of the thread that repaired them |
| [alive-first.jpg](long-run/alive-first.jpg) | a tool or a folder |  | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [apart-airship.jpg](long-run/apart-airship.jpg) | [apart](apart.md) | Nothing chosen, and the Markhor below it chosen | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [apart-flames.jpg](long-run/apart-flames.jpg) | [apart](apart.md) | Left as it is, right what was tried | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [apart-wrong-1.jpg](long-run/apart-wrong-1.jpg) | [apart](apart.md) | All 39 wrong answers | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [apart-wrong-2.jpg](long-run/apart-wrong-2.jpg) | [apart](apart.md) | All 28 wrong answers with the new effects | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [bases-work-base.jpg](long-run/bases-work-base.jpg) | [bases-work](bases-work.md) | A base of each side at work, and the lorry | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [bases-work-first.jpg](long-run/bases-work-first.jpg) | [bases-work](bases-work.md) | Brine Extractor, Extractor Bunker and Dragon Battery, before and now | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [building-skins-first.jpg](long-run/building-skins-first.jpg) | a tool or a folder |  | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [building-skins.jpg](long-run/building-skins.jpg) | [building-skins](building-skins.md) | Six buildings before and now: from the front, from behind and from 205 m | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [buildings-first.jpg](long-run/buildings-first.jpg) | [working-buildings](working-buildings.md) | Before and a first state | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [buildings-now.jpg](long-run/buildings-now.jpg) | [working-buildings](working-buildings.md) | New buildings at six moments, then at night and in snow | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [coast-sheet.jpg](long-run/coast-sheet.jpg) | [inspection](long-run/inspection.md) | The two mistakes, the two things that come back most, and the best coast | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [crews-first.jpg](long-run/crews-first.jpg) | [crews](crews.md) | Before and now: three crews and two walls | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [crews-pairs.jpg](long-run/crews-pairs.jpg) | [crews](crews.md) | Before above, now below: Flak Tower, Iron Watch, Winter Tower, Lenj boat, Pulse Array, and the workers of a Gold Refinery before (left) and now | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [crews-walls-first.jpg](long-run/crews-walls-first.jpg) | [crews-walls](long-run/crews-walls.md) | Skyguard Battery and Oil Rig, before and now | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [crews-walls-load.jpg](long-run/crews-walls-load.jpg) | [crews-walls](long-run/crews-walls.md) | The Ash Mast loaded to a tenth, half and nine tenths | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [daylight.jpg](long-run/daylight.jpg) | [ground-light](ground-light.md) | 0.28 and now | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [drills.jpg](long-run/drills.jpg) | [drills](drills.md) | Before a knot, now two columns | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [first.jpg](long-run/first.jpg) | [inspection](long-run/inspection.md) | first.jpg | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [giants-two-1.jpg](long-run/giants-two-1.jpg) | [giants-two](giants-two.md) | Domna walks, wades and falls, the Longlight walks and fires at night | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [giants-two-2.jpg](long-run/giants-two-2.jpg) | [giants-two](giants-two.md) | High Dam, Tsar Bomb, submarine, Sunflower and Thousand Wings | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [giants-two-3.jpg](long-run/giants-two-3.jpg) | [giants-two](giants-two.md) | The heart of the island and a giant, before and now | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [giants-two-4.jpg](long-run/giants-two-4.jpg) | [giants-two](giants-two.md) | Six bases that fire, before and now | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [grass-and-usual.jpg](long-run/grass-and-usual.jpg) | [ground](ground.md) | Before and now | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [great-first.jpg](long-run/great-first.jpg) | a tool or a folder |  | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [great-third-1.jpg](long-run/great-third-1.jpg) | [great-moments](great-moments.md) | The tide and the Longlight, before and now | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [great-third-2.jpg](long-run/great-third-2.jpg) | [great-moments](great-moments.md) | A main building and the Hammer from Orbit at night, before and now | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [ground-first.jpg](long-run/ground-first.jpg) | [ground](ground.md) | Storm Coast before and after, from 15 m and from 205 m | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [guns-first.jpg](long-run/guns-first.jpg) | [air-sea-guns](air-sea-guns.md) | Before and after: Pike, Hammerhead, Refractor, Fort Gun, Lightkeeper, Snare | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [guns-ships.jpg](long-run/guns-ships.jpg) | [air-sea-guns](air-sea-guns.md) | Each time the old one above the new one: Lamplighter, Snare, Groundswell; Hammerhead, Vanishing Gun at night, Coxswain | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [guns-third.jpg](long-run/guns-third.jpg) | [air-sea-guns](air-sea-guns.md) | A salvo of the Groundswell, the Lens Tower fires, the Winter Tower closed behind; the repaired canopies of Hush and Stork, the engines of a Kestrel | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [home-first.jpg](long-run/home-first.jpg) | a tool or a folder |  | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [home-near.jpg](long-run/home-near.jpg) | [home-ground](home-ground.md) | Four coasts from near, before and now | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [home-now.jpg](long-run/home-now.jpg) | [home-ground](home-ground.md) | Five coasts from 205 m, before and now | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [land-coasts.jpg](long-run/land-coasts.jpg) | [rich-land](rich-land.md) | Amber Estuary, Ember Island, Coral Isles and Bay of the Mount | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [land-first.jpg](long-run/land-first.jpg) | [rich-land](rich-land.md) | Storm Coast before and after, from 205 m and from 60 m | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [land-now.jpg](long-run/land-now.jpg) | [rich-land](rich-land.md) | Four coasts before and now | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [land-tanks.jpg](long-run/land-tanks.jpg) | [rich-land](rich-land.md) | Tanks and a barracks in the fields, and the village at night | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [land-two-first.jpg](long-run/land-two-first.jpg) | [land-two](land-two.md) | 0.33 on the left, now on the right: Amber Estuary, Salt Coast, Northern Fjords, Storm Coast | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [land-two-places.jpg](long-run/land-two-places.jpg) | [land-two](land-two.md) | The places of Bay, Storm Coast, Estuary, Coral, Malacca and Nile Delta from the height of play | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [light-and-fire-hulls.jpg](long-run/light-and-fire-hulls.jpg) | [light-and-fire](light-and-fire.md) | Four that burn, before and now | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [light-and-fire-jets.jpg](long-run/light-and-fire-jets.jpg) | [light-and-fire](light-and-fire.md) | Five that fire, before and now | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [light-and-fire-lamps.jpg](long-run/light-and-fire-lamps.jpg) | [light-and-fire](light-and-fire.md) | Lamps at night and in rain, before and now | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [light-and-fire-stores.jpg](long-run/light-and-fire-stores.jpg) | [light-and-fire](light-and-fire.md) | What hangs there, and what is gone | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [light-around.jpg](long-run/light-around.jpg) | [ground-light](ground-light.md) | Storm Coast without and with it: noon, dusk and night | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [men-and-shots.jpg](long-run/men-and-shots.jpg) | [soldiers](soldiers.md) | Before and now | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [men-at-rest.jpg](long-run/men-at-rest.jpg) | [soldiers](soldiers.md) | At rest now: Volt Trooper, Frost Walker, Riflemen, Stoker | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [men-first.jpg](long-run/men-first.jpg) | [soldiers](soldiers.md) | Before and after | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [men-in-coats.jpg](long-run/men-in-coats.jpg) | [soldiers](soldiers.md) | Before and now: Conscripts, Riflemen, and from 205 m | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [men-near-above.jpg](long-run/men-near-above.jpg) | [men-near](men-near.md) | The same battle from 205 m, before and now | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [men-near-first.jpg](long-run/men-near-first.jpg) | [men-near](men-near.md) | Before and now: Riflemen, Conscripts, Engineers and the Longshot, from near and from 205 m | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [men-near-pairs.jpg](long-run/men-near-pairs.jpg) | [men-near](men-near.md) | Conscripts, Codebreaker, Falconer, Wind Rider, Longshot and Clay Guard, before and now | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [menu-pictures.jpg](long-run/menu-pictures.jpg) | [inspection](long-run/inspection.md) | Before and now, as the build menu shows them | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [mistakes-first.jpg](long-run/mistakes-first.jpg) | [coast-mistakes](coast-mistakes.md) | Before and now: banks, white grass, rock | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [mistakes-ice-creek.jpg](long-run/mistakes-ice-creek.jpg) | [coast-mistakes](coast-mistakes.md) | Before and now: creek, ice from high up, weed in the low sun | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [mistakes-middles.jpg](long-run/mistakes-middles.jpg) | [coast-mistakes](coast-mistakes.md) | Before and now: the middle of Ember Island, Amber Estuary and Sunken Harbour | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [mistakes-rain.jpg](long-run/mistakes-rain.jpg) | [coast-mistakes](coast-mistakes.md) | Before and now in the rain: Ember Island, Bay of the Mount, Great Delta | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [mistakes-sea-rain.jpg](long-run/mistakes-sea-rain.jpg) | [coast-mistakes](coast-mistakes.md) | Before and now: Coral Isles, Ember Island and Great Delta in the rain, White Sea in a snowstorm | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [motion-two-first.jpg](long-run/motion-two-first.jpg) | [motion-two](motion-two.md) | Skiff Lancer, Wind Rider and Wagon Fort before and now | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [motion-two-more.jpg](long-run/motion-two-more.jpg) | [motion-two](motion-two.md) | Boar, Hammerhead, Workshop Walker, Strider and Colossus before and now | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [page-sheet.jpg](long-run/page-sheet.jpg) | [inspection](long-run/inspection.md) | One sheet: a building is placed while the pointer rests on another one | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [pages-first.jpg](long-run/pages-first.jpg) | a tool or a folder |  | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [pages-match.jpg](long-run/pages-match.jpg) | [pages](pages.md) | In a match | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [pages-menus.jpg](long-run/pages-menus.jpg) | [pages](pages.md) | The menus | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [sea-first.jpg](long-run/sea-first.jpg) | a tool or a folder |  | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [sea-low.jpg](long-run/sea-low.jpg) | [living-sea](living-sea.md) | Before and after from a low camera: morning, day, storm, evening; spray and the pools of Great Delta | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [sea-pairs.jpg](long-run/sea-pairs.jpg) | [living-sea](living-sea.md) | Before and after: day, shore, storm, ships, low water, lagoon, night, dusk, the turned tide, the simple renderer, the rising sea | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [sea-rising.jpg](long-run/sea-rising.jpg) | [living-sea](living-sea.md) | The sea rises over a lagoon of Coral Isles | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [second-first.jpg](long-run/second-first.jpg) | [second](long-run/second.md) | Fifteen pieces then and now | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [second-jobs.jpg](long-run/second-jobs.jpg) | [second](long-run/second.md) | Left and middle: rest, curve and start as the judges saw them. Right: fire, lamp and missile | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [second-repairs.jpg](long-run/second-repairs.jpg) | [second](long-run/second.md) | Above before, below now | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [ships-below.jpg](long-run/ships-below.jpg) | [ships](ships.md) | Pike from near, and from 205 m by day and at night, before and now | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [ships-first.jpg](long-run/ships-first.jpg) | [ships](ships.md) | Groundswell, Sea Tigers and Moray, before and now | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [ships-sail.jpg](long-run/ships-sail.jpg) | [ships](ships.md) | Sea Tigers, Groundswell and Splinter under way, before and now | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [shots-two-battle.jpg](long-run/shots-two-battle.jpg) | [firepower](firepower.md) | A battle of 200 units at the same moment, left before, right now: by day and at night | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [shots-two-first.jpg](long-run/shots-two-first.jpg) | [firepower](firepower.md) | shots-two-first.jpg | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [skins-first.jpg](long-run/skins-first.jpg) | [vehicle-skins](vehicle-skins.md) | Mule, Wagon Fort and Gold Runner, before and now | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [skins-ground.jpg](long-run/skins-ground.jpg) | [vehicle-skins](vehicle-skins.md) | Sand and snow: Colossus, Mule, Halberd, Panther, Wagon Fort, Gun Truck, Base Carrier | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [skins-shapes.jpg](long-run/skins-shapes.jpg) | [vehicle-skins](vehicle-skins.md) | Before and now: Longhorn, Sea Tigers, Icebreaker, Indus | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [skins-shots.jpg](long-run/skins-shots.jpg) | [vehicle-skins](vehicle-skins.md) | The Thunderhead raises its launcher, and the beams of the Skiff Lancer and the Halberd leave their own barrels | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [sky-alive-each.jpg](long-run/sky-alive-each.jpg) | [sky-alive](sky-alive.md) | Six more, before and now | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [sky-alive-first.jpg](long-run/sky-alive-first.jpg) | [sky-alive](sky-alive.md) | Kestrel, Hammerhead and Lammergeier before and now | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [soldiers-two-above.jpg](long-run/soldiers-two-above.jpg) | [soldiers-two](soldiers-two.md) | From 205 m, true to size and five times larger: before on the left, now on the right | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [soldiers-two-dog.jpg](long-run/soldiers-two-dog.jpg) | [soldiers-two](soldiers-two.md) | Robot dog and paper dragon, before above and now below | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [soldiers-two-first.jpg](long-run/soldiers-two-first.jpg) | [soldiers-two](soldiers-two.md) | Conscripts and Riflemen, before and now | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [soldiers-two-heavy.jpg](long-run/soldiers-two-heavy.jpg) | [soldiers-two](soldiers-two.md) | Before and now: Grenadiers, Shield Bearer, Understudy | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [storms-first.jpg](long-run/storms-first.jpg) | [storms](storms.md) | Four places, before and now | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [storms-hours.jpg](long-run/storms-hours.jpg) | [storms](storms.md) | Evening and night of the same places | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [storms-weather.jpg](long-run/storms-weather.jpg) | [storms](storms.md) | Sand, snow and rain now | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [two-friends-against.jpg](long-run/two-friends-against.jpg) | [two-friends](two-friends.md) | Against each other | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [two-friends-eight.jpg](long-run/two-friends-eight.jpg) | [two-friends](two-friends.md) | Four against four after seven and a half minutes | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [two-friends-first.jpg](long-run/two-friends-first.jpg) | [two-friends](two-friends.md) | The same moment of a battle, left Nour, right Sami | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [two-friends-survival.jpg](long-run/two-friends-survival.jpg) | [two-friends](two-friends.md) | Survival: both begin beside each other | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [two-friends-table.jpg](long-run/two-friends-table.jpg) | [two-friends](two-friends.md) | One of them has given up. He is at the table already, and the other one still reads | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [two-friends-war.jpg](long-run/two-friends-war.jpg) | [two-friends](two-friends.md) | The war for the coast: both point at the same town | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [villages-all.jpg](long-run/villages-all.jpg) | [villages](villages.md) | All 13 villages on one sheet | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [villages-before-now.jpg](long-run/villages-before-now.jpg) | [villages](villages.md) | Six villages from 60 m, before on the left and now on the right | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [villages-evening.jpg](long-run/villages-evening.jpg) | [villages](villages.md) | Evening on Storm Coast, the same street 15 seconds after a shot, evening on the Nile, and the signs of a bakery and a grocer | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [villages-high.jpg](long-run/villages-high.jpg) | [villages](villages.md) | Six villages from 205 m | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [width-repair.jpg](long-run/width-repair.jpg) | [firepower](firepower.md) | Left before, right now: bullets of the rifle and the machine gun from near, the lance's trail at night from 205 m, the wires from 205 m and from 70 m | stays | before and now, of the thread that changed it, and the sheets of its judge |
| [first.jpg](wind-and-leaves/first.jpg) | [wind-and-leaves](wind-and-leaves.md) | Wheat on Storm Coast, rice on Coral Isles, young corn on the Salt Coast and a wood of Storm Coast: before on the left, now on the right | stays | before and now, of the thread that made the wind |
| [gust.jpg](wind-and-leaves/gust.jpg) | [wind-and-leaves](wind-and-leaves.md) | A gust goes over a field of Storm Coast, half a second from picture to picture | old | by hand: python3 tools/wind_strip.py {to} storm-coast X,Z,ZOOM 6, over a field of ripe corn; strip.jpg is the picture |
| [amber.jpg](wind-and-leaves/amber.jpg) | [wind-and-leaves](wind-and-leaves.md) | Amber Estuary: the village, and people at a washing place | old | by hand: tools/look.sh on Amber Estuary, the village and a washing place beside each other |
| [army-after.jpg](ui-review/army-after.jpg) | a tool or a folder |  | stays | before and after the first review of the screens: the page links the folder |
| [army-before.jpg](ui-review/army-before.jpg) | a tool or a folder |  | stays | before and after the first review of the screens: the page links the folder |
| [base-after.jpg](ui-review/base-after.jpg) | a tool or a folder |  | stays | before and after the first review of the screens: the page links the folder |
| [base-before.jpg](ui-review/base-before.jpg) | a tool or a folder |  | stays | before and after the first review of the screens: the page links the folder |
| [controls-after.jpg](ui-review/controls-after.jpg) | a tool or a folder |  | stays | before and after the first review of the screens: the page links the folder |
| [controls-before.jpg](ui-review/controls-before.jpg) | a tool or a folder |  | stays | before and after the first review of the screens: the page links the folder |
| [gameplay-after.jpg](ui-review/gameplay-after.jpg) | a tool or a folder |  | stays | before and after the first review of the screens: the page links the folder |
| [graphics-after.jpg](ui-review/graphics-after.jpg) | a tool or a folder |  | stays | before and after the first review of the screens: the page links the folder |
| [graphics-before.jpg](ui-review/graphics-before.jpg) | a tool or a folder |  | stays | before and after the first review of the screens: the page links the folder |
| [help-after.jpg](ui-review/help-after.jpg) | a tool or a folder |  | stays | before and after the first review of the screens: the page links the folder |
| [help-before.jpg](ui-review/help-before.jpg) | a tool or a folder |  | stays | before and after the first review of the screens: the page links the folder |
| [home-after.jpg](ui-review/home-after.jpg) | a tool or a folder |  | stays | before and after the first review of the screens: the page links the folder |
| [loading-after.jpg](ui-review/loading-after.jpg) | a tool or a folder |  | stays | before and after the first review of the screens: the page links the folder |
| [loading-before.jpg](ui-review/loading-before.jpg) | a tool or a folder |  | stays | before and after the first review of the screens: the page links the folder |
| [new-countries.jpg](ui-review/new-countries.jpg) | a tool or a folder |  | stays | before and after the first review of the screens: the page links the folder |
| [pause-after.jpg](ui-review/pause-after.jpg) | a tool or a folder |  | stays | before and after the first review of the screens: the page links the folder |
| [pause-before.jpg](ui-review/pause-before.jpg) | a tool or a folder |  | stays | before and after the first review of the screens: the page links the folder |
| [place-after.jpg](ui-review/place-after.jpg) | a tool or a folder |  | stays | before and after the first review of the screens: the page links the folder |
| [place-before.jpg](ui-review/place-before.jpg) | a tool or a folder |  | stays | before and after the first review of the screens: the page links the folder |
| [start-after.jpg](ui-review/start-after.jpg) | a tool or a folder |  | stays | before and after the first review of the screens: the page links the folder |
| [start-before.jpg](ui-review/start-before.jpg) | a tool or a folder |  | stays | before and after the first review of the screens: the page links the folder |
| [strike-after.jpg](ui-review/strike-after.jpg) | a tool or a folder |  | stays | before and after the first review of the screens: the page links the folder |
| [strike-before.jpg](ui-review/strike-before.jpg) | a tool or a folder |  | stays | before and after the first review of the screens: the page links the folder |
| [unit-after.jpg](ui-review/unit-after.jpg) | a tool or a folder |  | stays | before and after the first review of the screens: the page links the folder |
| [unit-before.jpg](ui-review/unit-before.jpg) | a tool or a folder |  | stays | before and after the first review of the screens: the page links the folder |
| [victory-after.jpg](ui-review/victory-after.jpg) | a tool or a folder |  | stays | before and after the first review of the screens: the page links the folder |
| [victory-before.jpg](ui-review/victory-before.jpg) | a tool or a folder |  | stays | before and after the first review of the screens: the page links the folder |

### The wiki

| Picture | Page | What it shows | Which one | How, or why it stays |
| --- | --- | --- | --- | --- |
| [card-airfield.webp](../wiki/images/card-airfield.webp) | [Airfield](../wiki/Airfield.md) and 1 more | Airfield | today | `python3` |
| [card-arrow.webp](../wiki/images/card-arrow.webp) | [Arrow](../wiki/Arrow.md) and 1 more | Arrow | today | `python3` |
| [card-ash-storm.webp](../wiki/images/card-ash-storm.webp) | [Ash-Mast](../wiki/Ash-Mast.md) and 1 more | Ash Mast | today | `python3` |
| [card-barracks.webp](../wiki/images/card-barracks.webp) | [Barracks](../wiki/Barracks.md) and 1 more | Barracks | today | `python3` |
| [card-base-carrier.webp](../wiki/images/card-base-carrier.webp) | [Base-Carrier](../wiki/Base-Carrier.md) and 1 more | Base Carrier | today | `python3` |
| [card-bastion.webp](../wiki/images/card-bastion.webp) | [Command-Bastion](../wiki/Command-Bastion.md) and 2 more | Command Bastion | today | `python3` |
| [card-beeline.webp](../wiki/images/card-beeline.webp) | [Beeline](../wiki/Beeline.md) and 1 more | Beeline | today | `python3` |
| [card-black-ice.webp](../wiki/images/card-black-ice.webp) | [Black-Ice](../wiki/Black-Ice.md) and 1 more | Black Ice | today | `python3` |
| [card-blade-dancer.webp](../wiki/images/card-blade-dancer.webp) | [Blade-Dancer](../wiki/Blade-Dancer.md) and 1 more | Blade Dancer | today | `python3` |
| [card-blizzard.webp](../wiki/images/card-blizzard.webp) | [Blizzard](../wiki/Blizzard.md) and 1 more | Blizzard | today | `python3` |
| [card-boar.webp](../wiki/images/card-boar.webp) | [Boar](../wiki/Boar.md) and 1 more | Boar | today | `python3` |
| [card-brine-extractor.webp](../wiki/images/card-brine-extractor.webp) | [Brine-Extractor](../wiki/Brine-Extractor.md) and 1 more | Brine Extractor | today | `python3` |
| [card-bristler.webp](../wiki/images/card-bristler.webp) | [Bristler](../wiki/Bristler.md) and 1 more | Bristler | today | `python3` |
| [card-bulwark.webp](../wiki/images/card-bulwark.webp) | [Bulwark](../wiki/Bulwark.md) and 2 more | Bulwark | today | `python3` |
| [card-bunker-extractor.webp](../wiki/images/card-bunker-extractor.webp) | [Extractor-Bunker](../wiki/Extractor-Bunker.md) and 1 more | Extractor Bunker | today | `python3` |
| [card-carrier-hunter.webp](../wiki/images/card-carrier-hunter.webp) | [Carrier-Hunter](../wiki/Carrier-Hunter.md) and 1 more | Carrier Hunter | today | `python3` |
| [card-casting-pit.webp](../wiki/images/card-casting-pit.webp) | [Casting-Pit](../wiki/Casting-Pit.md) and 1 more | Casting Pit | today | `python3` |
| [card-chameleon.webp](../wiki/images/card-chameleon.webp) | [Chameleon](../wiki/Chameleon.md) and 1 more | Chameleon | today | `python3` |
| [card-clay-guard.webp](../wiki/images/card-clay-guard.webp) | [China](../wiki/China.md) and 1 more | Clay Guard | today | `python3` |
| [card-cloudbreaker.webp](../wiki/images/card-cloudbreaker.webp) | [Cloudbreaker](../wiki/Cloudbreaker.md) and 1 more | Cloudbreaker | today | `python3` |
| [card-codebreaker.webp](../wiki/images/card-codebreaker.webp) | [Codebreaker](../wiki/Codebreaker.md) and 1 more | Codebreaker | today | `python3` |
| [card-coil-crawler.webp](../wiki/images/card-coil-crawler.webp) | [Coil-Crawler](../wiki/Coil-Crawler.md) and 1 more | Coil Crawler | today | `python3` |
| [card-colossus.webp](../wiki/images/card-colossus.webp) | [Colossus](../wiki/Colossus.md) and 1 more | Colossus | today | `python3` |
| [card-comet.webp](../wiki/images/card-comet.webp) | [Comet](../wiki/Comet.md) and 1 more | Comet | today | `python3` |
| [card-conscripts.webp](../wiki/images/card-conscripts.webp) | [Conscripts](../wiki/Conscripts.md) and 1 more | Conscripts | today | `python3` |
| [card-coxswain.webp](../wiki/images/card-coxswain.webp) | [Coxswain](../wiki/Coxswain.md) and 1 more | Coxswain | today | `python3` |
| [card-crawling-bastion.webp](../wiki/images/card-crawling-bastion.webp) | [Crawling-Bastion](../wiki/Crawling-Bastion.md) and 1 more | Crawling Bastion | today | `python3` |
| [card-crossing-rig.webp](../wiki/images/card-crossing-rig.webp) | [Crossing-Rig](../wiki/Crossing-Rig.md) and 1 more | Crossing Rig | today | `python3` |
| [card-crystal-spire.webp](../wiki/images/card-crystal-spire.webp) | [Crystal-Spire](../wiki/Crystal-Spire.md) and 1 more | Crystal Spire | today | `python3` |
| [card-cuirassier.webp](../wiki/images/card-cuirassier.webp) | [Cuirassier](../wiki/Cuirassier.md) and 1 more | Cuirassier | today | `python3` |
| [card-deep-cradle.webp](../wiki/images/card-deep-cradle.webp) | [Deep-Cradle](../wiki/Deep-Cradle.md) and 1 more | Deep Cradle | today | `python3` |
| [card-domna.webp](../wiki/images/card-domna.webp) | [Domna](../wiki/Domna.md) and 1 more | Domna | today | `python3` |
| [card-dovecote.webp](../wiki/images/card-dovecote.webp) | [Dovecote](../wiki/Dovecote.md) and 1 more | Dovecote | today | `python3` |
| [card-dragon-kite.webp](../wiki/images/card-dragon-kite.webp) | [China](../wiki/China.md) and 1 more | Dragon Kite | today | `python3` |
| [card-dragon-rain.webp](../wiki/images/card-dragon-rain.webp) | [China](../wiki/China.md) and 1 more | Dragon Battery | today | `python3` |
| [card-drawbridge.webp](../wiki/images/card-drawbridge.webp) | [Drawbridge](../wiki/Drawbridge.md) and 1 more | Drawbridge | today | `python3` |
| [card-drill-hall.webp](../wiki/images/card-drill-hall.webp) | [Drill-Hall](../wiki/Drill-Hall.md) and 1 more | Drill Hall | today | `python3` |
| [card-drone-truck.webp](../wiki/images/card-drone-truck.webp) | [Drone-Truck](../wiki/Drone-Truck.md) and 1 more | Drone Truck | today | `python3` |
| [card-dry-dock.webp](../wiki/images/card-dry-dock.webp) | [Dry-Dock](../wiki/Dry-Dock.md) and 1 more | Dry Dock | today | `python3` |
| [card-engineers.webp](../wiki/images/card-engineers.webp) | [Engineers](../wiki/Engineers.md) and 1 more | Engineers | today | `python3` |
| [card-exo-ranger.webp](../wiki/images/card-exo-ranger.webp) | [Exo-Ranger](../wiki/Exo-Ranger.md) and 1 more | Exo Ranger | today | `python3` |
| [card-falcon-loft.webp](../wiki/images/card-falcon-loft.webp) | [Falcon-Loft](../wiki/Falcon-Loft.md) and 1 more | Falcon Loft | today | `python3` |
| [card-falconer.webp](../wiki/images/card-falconer.webp) | [Falconer](../wiki/Falconer.md) and 1 more | Falconer | today | `python3` |
| [card-field-hospital.webp](../wiki/images/card-field-hospital.webp) | [Field-Hospital](../wiki/Field-Hospital.md) | Field Hospital | today | `python3` |
| [card-field-turret.webp](../wiki/images/card-field-turret.webp) | [Field-Turret](../wiki/Field-Turret.md) | Field Turret | today | `python3` |
| [card-fire-gate.webp](../wiki/images/card-fire-gate.webp) | [Fire-Gate](../wiki/Fire-Gate.md) and 1 more | Fire Gate | today | `python3` |
| [card-firework-battery.webp](../wiki/images/card-firework-battery.webp) | [China](../wiki/China.md) and 1 more | Firework Battery | today | `python3` |
| [card-flak-tower.webp](../wiki/images/card-flak-tower.webp) | [Flak-Tower](../wiki/Flak-Tower.md) and 1 more | Flak Tower | today | `python3` |
| [card-fort-gun.webp](../wiki/images/card-fort-gun.webp) | [Fort-Gun](../wiki/Fort-Gun.md) | Fort Gun | today | `python3` |
| [card-foundry.webp](../wiki/images/card-foundry.webp) | [Foundry](../wiki/Foundry.md) and 1 more | Foundry | today | `python3` |
| [card-frost-walker.webp](../wiki/images/card-frost-walker.webp) | [Frost-Walker](../wiki/Frost-Walker.md) and 1 more | Frost Walker | today | `python3` |
| [card-furnace.webp](../wiki/images/card-furnace.webp) | [Furnace](../wiki/Furnace.md) and 1 more | Furnace | today | `python3` |
| [card-fusion-plant.webp](../wiki/images/card-fusion-plant.webp) | [Fusion-Plant](../wiki/Fusion-Plant.md) and 1 more | Fusion Plant | today | `python3` |
| [card-ghost.webp](../wiki/images/card-ghost.webp) | [Ghost-Bomber](../wiki/Ghost-Bomber.md) and 1 more | Ghost Bomber | today | `python3` |
| [card-gold-crawler.webp](../wiki/images/card-gold-crawler.webp) | [Gold-Crawler](../wiki/Gold-Crawler.md) and 1 more | Gold Crawler | today | `python3` |
| [card-gold-refinery.webp](../wiki/images/card-gold-refinery.webp) | [Gold-Refinery](../wiki/Gold-Refinery.md) and 1 more | Gold Refinery | today | `python3` |
| [card-gold-runner.webp](../wiki/images/card-gold-runner.webp) | [Gold-Runner](../wiki/Gold-Runner.md) and 1 more | Gold Runner | today | `python3` |
| [card-gold-smelter.webp](../wiki/images/card-gold-smelter.webp) | [Gold-Smelter](../wiki/Gold-Smelter.md) and 1 more | Gold Smelter | today | `python3` |
| [card-grenadiers.webp](../wiki/images/card-grenadiers.webp) | [Grenadiers](../wiki/Grenadiers.md) and 1 more | Grenadiers | today | `python3` |
| [card-groundswell.webp](../wiki/images/card-groundswell.webp) | [Groundswell](../wiki/Groundswell.md) and 2 more | Groundswell | today | `python3` |
| [card-gull.webp](../wiki/images/card-gull.webp) | [Gull-Drone](../wiki/Gull-Drone.md) and 1 more | Gull Drone | today | `python3` |
| [card-gun-truck.webp](../wiki/images/card-gun-truck.webp) | [France](../wiki/France.md) and 1 more | Gun Truck | today | `python3` |
| [card-hacker.webp](../wiki/images/card-hacker.webp) | [Hacker](../wiki/Hacker.md) and 1 more | Hacker | today | `python3` |
| [card-halberd.webp](../wiki/images/card-halberd.webp) | [Halberd](../wiki/Halberd.md) and 2 more | Halberd | today | `python3` |
| [card-hammerhead.webp](../wiki/images/card-hammerhead.webp) | [Hammerhead](../wiki/Hammerhead.md) and 1 more | Hammerhead | today | `python3` |
| [card-harbour-command.webp](../wiki/images/card-harbour-command.webp) | [Harbour-Command](../wiki/Harbour-Command.md) and 2 more | Harbour Command | today | `python3` |
| [card-harpoon-pier.webp](../wiki/images/card-harpoon-pier.webp) | [Harpoon-Pier](../wiki/Harpoon-Pier.md) and 1 more | Harpoon Pier | today | `python3` |
| [card-haversack.webp](../wiki/images/card-haversack.webp) | [Haversack](../wiki/Haversack.md) and 1 more | Haversack | today | `python3` |
| [card-hearthlight.webp](../wiki/images/card-hearthlight.webp) | [Hearthlight](../wiki/Hearthlight.md) and 1 more | Hearthlight | today | `python3` |
| [card-heat-plant.webp](../wiki/images/card-heat-plant.webp) | [Heat-Plant](../wiki/Heat-Plant.md) and 1 more | Heat Plant | today | `python3` |
| [card-high-dam.webp](../wiki/images/card-high-dam.webp) | [Egypt](../wiki/Egypt.md) and 1 more | High Dam Sluice | today | `python3` |
| [card-hornets.webp](../wiki/images/card-hornets.webp) | [Hornets](../wiki/Hornets.md) and 1 more | Hornets | today | `python3` |
| [card-humpback.webp](../wiki/images/card-humpback.webp) | [Humpback](../wiki/Humpback.md) and 1 more | Humpback | today | `python3` |
| [card-hush.webp](../wiki/images/card-hush.webp) | [Hush](../wiki/Hush.md) and 1 more | Hush | today | `python3` |
| [card-icebreaker.webp](../wiki/images/card-icebreaker.webp) | [Icebreaker](../wiki/Icebreaker.md) and 1 more | Icebreaker | today | `python3` |
| [card-illusionist.webp](../wiki/images/card-illusionist.webp) | [Illusionist](../wiki/Illusionist.md) and 1 more | Illusionist | today | `python3` |
| [card-indus.webp](../wiki/images/card-indus.webp) | [Indus](../wiki/Indus.md) and 1 more | Indus | today | `python3` |
| [card-iron-watch.webp](../wiki/images/card-iron-watch.webp) | [Germany](../wiki/Germany.md) and 1 more | Iron Watch | today | `python3` |
| [card-kestrel.webp](../wiki/images/card-kestrel.webp) | [Home](../wiki/Home.md) and 2 more | Kestrel | today | `python3` |
| [card-lammergeier.webp](../wiki/images/card-lammergeier.webp) | [Lammergeier](../wiki/Lammergeier.md) and 1 more | Lammergeier | today | `python3` |
| [card-lamplighter.webp](../wiki/images/card-lamplighter.webp) | [Home](../wiki/Home.md) and 2 more | Lamplighter | today | `python3` |
| [card-lenj.webp](../wiki/images/card-lenj.webp) | [Iran](../wiki/Iran.md) and 1 more | Lenj | today | `python3` |
| [card-lens-tower.webp](../wiki/images/card-lens-tower.webp) | [Home](../wiki/Home.md) and 2 more | Lens Tower | today | `python3` |
| [card-lighthouse.webp](../wiki/images/card-lighthouse.webp) | [Lighthouse](../wiki/Lighthouse.md) | Lighthouse | today | `python3` |
| [card-lightkeeper.webp](../wiki/images/card-lightkeeper.webp) | [Lightkeeper](../wiki/Lightkeeper.md) and 1 more | Lightkeeper | today | `python3` |
| [card-longhorn.webp](../wiki/images/card-longhorn.webp) | [Longhorn](../wiki/Longhorn.md) and 1 more | Longhorn | today | `python3` |
| [card-longlight.webp](../wiki/images/card-longlight.webp) | [Longlight](../wiki/Longlight.md) and 1 more | Longlight | today | `python3` |
| [card-longshot.webp](../wiki/images/card-longshot.webp) | [Longshot](../wiki/Longshot.md) and 1 more | Longshot | today | `python3` |
| [card-magnet-crane.webp](../wiki/images/card-magnet-crane.webp) | [Magnet-Crane](../wiki/Magnet-Crane.md) and 1 more | Magnet Crane | today | `python3` |
| [card-markhor.webp](../wiki/images/card-markhor.webp) | [Markhor](../wiki/Markhor.md) and 1 more | Markhor | today | `python3` |
| [card-mast.webp](../wiki/images/card-mast.webp) | [Airship-Mast](../wiki/Airship-Mast.md) and 1 more | Airship Mast | today | `python3` |
| [card-mesmer.webp](../wiki/images/card-mesmer.webp) | [Mesmer](../wiki/Mesmer.md) and 1 more | Mesmer | today | `python3` |
| [card-mirror-tank.webp](../wiki/images/card-mirror-tank.webp) | [Iran](../wiki/Iran.md) and 1 more | Mirror Tank | today | `python3` |
| [card-missile-silo.webp](../wiki/images/card-missile-silo.webp) | [Missile-Silo](../wiki/Missile-Silo.md) | Missile Silo | today | `python3` |
| [card-missile-team.webp](../wiki/images/card-missile-team.webp) | [Home](../wiki/Home.md) and 2 more | Missile Team | today | `python3` |
| [card-mole.webp](../wiki/images/card-mole.webp) | [Mole](../wiki/Mole.md) and 1 more | Mole | today | `python3` |
| [card-monsoon.webp](../wiki/images/card-monsoon.webp) | [Monsoon-Tower](../wiki/Monsoon-Tower.md) and 1 more | Monsoon Tower | today | `python3` |
| [card-moray.webp](../wiki/images/card-moray.webp) | [Moray](../wiki/Moray.md) and 1 more | Moray | today | `python3` |
| [card-mule.webp](../wiki/images/card-mule.webp) | [Mule](../wiki/Mule.md) and 1 more | Mule | today | `python3` |
| [card-naval-yard.webp](../wiki/images/card-naval-yard.webp) | [NATO](../wiki/NATO.md) and 1 more | Naval Yard | today | `python3` |
| [card-night-crane.webp](../wiki/images/card-night-crane.webp) | [Night-Crane](../wiki/Night-Crane.md) and 1 more | Night Crane | today | `python3` |
| [card-night-net.webp](../wiki/images/card-night-net.webp) | [Night-Net](../wiki/Night-Net.md) and 1 more | Night Net | today | `python3` |
| [card-night-owl.webp](../wiki/images/card-night-owl.webp) | [Germany](../wiki/Germany.md) and 1 more | Night Owl | today | `python3` |
| [card-nightjar.webp](../wiki/images/card-nightjar.webp) | [NATO](../wiki/NATO.md) and 1 more | Nightjar | today | `python3` |
| [card-ninelink.webp](../wiki/images/card-ninelink.webp) | [China](../wiki/China.md) and 1 more | Ninelink | today | `python3` |
| [card-noonday.webp](../wiki/images/card-noonday.webp) | [Egypt](../wiki/Egypt.md) and 1 more | Noonday | today | `python3` |
| [card-oil-refinery.webp](../wiki/images/card-oil-refinery.webp) | [NATO](../wiki/NATO.md) and 1 more | Oil Refinery | today | `python3` |
| [card-oil-rig.webp](../wiki/images/card-oil-rig.webp) | [Oil-Rig](../wiki/Oil-Rig.md) | Oil Rig | today | `python3` |
| [card-oil-works.webp](../wiki/images/card-oil-works.webp) | [Oil-Works](../wiki/Oil-Works.md) and 1 more | Oil Works | today | `python3` |
| [card-orbital-hammer.webp](../wiki/images/card-orbital-hammer.webp) | [Orbital-Uplink](../wiki/Orbital-Uplink.md) and 1 more | Orbital Uplink | today | `python3` |
| [card-oxcart.webp](../wiki/images/card-oxcart.webp) | [Oxcart](../wiki/Oxcart.md) and 1 more | Oxcart | today | `python3` |
| [card-panther.webp](../wiki/images/card-panther.webp) | [Germany](../wiki/Germany.md) and 1 more | Panther | today | `python3` |
| [card-pharos.webp](../wiki/images/card-pharos.webp) | [Egypt](../wiki/Egypt.md) and 1 more | Pharos | today | `python3` |
| [card-pike.webp](../wiki/images/card-pike.webp) | [Pike](../wiki/Pike.md) and 1 more | Pike | today | `python3` |
| [card-pillbox.webp](../wiki/images/card-pillbox.webp) | [Pillbox](../wiki/Pillbox.md) and 1 more | Pillbox | today | `python3` |
| [card-pulse-array.webp](../wiki/images/card-pulse-array.webp) | [Pulse-Array](../wiki/Pulse-Array.md) and 1 more | Pulse Array | today | `python3` |
| [card-radar-uplink.webp](../wiki/images/card-radar-uplink.webp) | [NATO](../wiki/NATO.md) and 1 more | Radar Uplink | today | `python3` |
| [card-radio-mast.webp](../wiki/images/card-radio-mast.webp) | [Radio-Mast](../wiki/Radio-Mast.md) | Radio Mast | today | `python3` |
| [card-refractor.webp](../wiki/images/card-refractor.webp) | [NATO](../wiki/NATO.md) and 1 more | Refractor | today | `python3` |
| [card-ricochet.webp](../wiki/images/card-ricochet.webp) | [France](../wiki/France.md) and 1 more | Ricochet | today | `python3` |
| [card-riflemen.webp](../wiki/images/card-riflemen.webp) | [NATO](../wiki/NATO.md) and 1 more | Riflemen | today | `python3` |
| [card-rusalka.webp](../wiki/images/card-rusalka.webp) | [Rusalka](../wiki/Rusalka.md) and 1 more | Rusalka | today | `python3` |
| [card-saltkeep.webp](../wiki/images/card-saltkeep.webp) | [Pakistan](../wiki/Pakistan.md) and 1 more | Saltkeep | today | `python3` |
| [card-sand-conjurer.webp](../wiki/images/card-sand-conjurer.webp) | [Egypt](../wiki/Egypt.md) and 1 more | Sand Conjurer | today | `python3` |
| [card-sappers.webp](../wiki/images/card-sappers.webp) | [Sappers](../wiki/Sappers.md) and 1 more | Sappers | today | `python3` |
| [card-sea-tigers.webp](../wiki/images/card-sea-tigers.webp) | [North-Korea](../wiki/North-Korea.md) and 1 more | Sea Tigers | old | `python3` |
| [card-seawall.webp](../wiki/images/card-seawall.webp) | [Germany](../wiki/Germany.md) and 1 more | Seawall | today | `python3` |
| [card-sentinel-turret.webp](../wiki/images/card-sentinel-turret.webp) | [NATO](../wiki/NATO.md) and 1 more | Sentinel Turret | today | `python3` |
| [card-shield-bearer.webp](../wiki/images/card-shield-bearer.webp) | [Germany](../wiki/Germany.md) and 1 more | Shield Bearer | today | `python3` |
| [card-shield-dome.webp](../wiki/images/card-shield-dome.webp) | [NATO](../wiki/NATO.md) and 1 more | Shield Dome | today | `python3` |
| [card-shrike.webp](../wiki/images/card-shrike.webp) | [NATO](../wiki/NATO.md) and 1 more | Shrike | today | `python3` |
| [card-siege-mortar.webp](../wiki/images/card-siege-mortar.webp) | [Siege-Mortar](../wiki/Siege-Mortar.md) and 1 more | Siege Mortar | today | `python3` |
| [card-simurgh.webp](../wiki/images/card-simurgh.webp) | [Iran](../wiki/Iran.md) and 1 more | Simurgh | today | `python3` |
| [card-skiff-lancer.webp](../wiki/images/card-skiff-lancer.webp) | [NATO](../wiki/NATO.md) and 1 more | Skiff Lancer | today | `python3` |
| [card-sky-carrier.webp](../wiki/images/card-sky-carrier.webp) | [Sky-Carrier](../wiki/Sky-Carrier.md) and 1 more | Sky Carrier | today | `python3` |
| [card-sky-trooper.webp](../wiki/images/card-sky-trooper.webp) | [NATO](../wiki/NATO.md) and 1 more | Sky Trooper | today | `python3` |
| [card-skyguard.webp](../wiki/images/card-skyguard.webp) | [NATO](../wiki/NATO.md) and 1 more | Skyguard Battery | today | `python3` |
| [card-solar-ibis.webp](../wiki/images/card-solar-ibis.webp) | [Egypt](../wiki/Egypt.md) and 1 more | Solar Ibis | today | `python3` |
| [card-sparrow.webp](../wiki/images/card-sparrow.webp) | [Soviet-Union](../wiki/Soviet-Union.md) and 1 more | Sparrow Drone | today | `python3` |
| [card-splinter.webp](../wiki/images/card-splinter.webp) | [Soviet-Union](../wiki/Soviet-Union.md) and 1 more | Splinter | today | `python3` |
| [card-static.webp](../wiki/images/card-static.webp) | [Soviet-Union](../wiki/Soviet-Union.md) and 1 more | Static | today | `python3` |
| [card-steppe-raider.webp](../wiki/images/card-steppe-raider.webp) | [Steppe-Raider](../wiki/Steppe-Raider.md) and 1 more | Steppe Raider | today | `python3` |
| [card-stoker.webp](../wiki/images/card-stoker.webp) | [Soviet-Union](../wiki/Soviet-Union.md) and 1 more | Stoker | today | `python3` |
| [card-stork.webp](../wiki/images/card-stork.webp) | [Stork](../wiki/Stork.md) and 1 more | Stork | today | `python3` |
| [card-storm-coil.webp](../wiki/images/card-storm-coil.webp) | [Home](../wiki/Home.md) and 2 more | Storm Coil | today | `python3` |
| [card-storm-glider.webp](../wiki/images/card-storm-glider.webp) | [Soviet-Union](../wiki/Soviet-Union.md) and 1 more | Storm Glider | today | `python3` |
| [card-strider.webp](../wiki/images/card-strider.webp) | [NATO](../wiki/NATO.md) and 1 more | Strider | today | `python3` |
| [card-strike-submarine.webp](../wiki/images/card-strike-submarine.webp) | [France](../wiki/France.md) and 1 more | Submarine Pen | today | `python3` |
| [card-summit-guard.webp](../wiki/images/card-summit-guard.webp) | [Pakistan](../wiki/Pakistan.md) and 1 more | Summit Guard | today | `python3` |
| [card-sun-chariot.webp](../wiki/images/card-sun-chariot.webp) | [Egypt](../wiki/Egypt.md) and 1 more | Sun Chariot | today | `python3` |
| [card-sunflower.webp](../wiki/images/card-sunflower.webp) | [Sunflower-Array](../wiki/Sunflower-Array.md) and 1 more | Sunflower Array | today | `python3` |
| [card-swallow.webp](../wiki/images/card-swallow.webp) | [France](../wiki/France.md) and 1 more | Swallow | today | `python3` |
| [card-tech-works.webp](../wiki/images/card-tech-works.webp) | [Soviet-Union](../wiki/Soviet-Union.md) and 1 more | Tech Works | today | `python3` |
| [card-thousand-wings.webp](../wiki/images/card-thousand-wings.webp) | [Drone-Hive](../wiki/Drone-Hive.md) and 1 more | Drone Hive | today | `python3` |
| [card-thunder-drummer.webp](../wiki/images/card-thunder-drummer.webp) | [China](../wiki/China.md) and 1 more | Thunder Drummer | today | `python3` |
| [card-thunder-gun.webp](../wiki/images/card-thunder-gun.webp) | [Germany](../wiki/Germany.md) and 1 more | Thunder Gun | today | `python3` |
| [card-thunderhead.webp](../wiki/images/card-thunderhead.webp) | [Soviet-Union](../wiki/Soviet-Union.md) and 1 more | Thunderhead | today | `python3` |
| [card-tsar-bomb.webp](../wiki/images/card-tsar-bomb.webp) | [Bomber-Base](../wiki/Bomber-Base.md) and 1 more | Bomber Base | today | `python3` |
| [card-tunnel-gun.webp](../wiki/images/card-tunnel-gun.webp) | [North-Korea](../wiki/North-Korea.md) and 1 more | Tunnel Gun | today | `python3` |
| [card-turtle.webp](../wiki/images/card-turtle.webp) | [North-Korea](../wiki/North-Korea.md) and 1 more | Turtle | today | `python3` |
| [card-understudy.webp](../wiki/images/card-understudy.webp) | [NATO](../wiki/NATO.md) and 1 more | Understudy | today | `python3` |
| [card-vanishing-gun.webp](../wiki/images/card-vanishing-gun.webp) | [France](../wiki/France.md) and 1 more | Vanishing Gun | today | `python3` |
| [card-volt-trooper.webp](../wiki/images/card-volt-trooper.webp) | [Home](../wiki/Home.md) and 2 more | Volt Trooper | today | `python3` |
| [card-wagon-fort.webp](../wiki/images/card-wagon-fort.webp) | [Ukraine](../wiki/Ukraine.md) and 1 more | Wagon Fort | today | `python3` |
| [card-war-hangar.webp](../wiki/images/card-war-hangar.webp) | [NATO](../wiki/NATO.md) and 1 more | War Hangar | today | `python3` |
| [card-wind-rider.webp](../wiki/images/card-wind-rider.webp) | [Ukraine](../wiki/Ukraine.md) and 1 more | Wind Rider | today | `python3` |
| [card-windmill-coil.webp](../wiki/images/card-windmill-coil.webp) | [Ukraine](../wiki/Ukraine.md) and 1 more | Windmill Coil | today | `python3` |
| [card-winter-tower.webp](../wiki/images/card-winter-tower.webp) | [Russia](../wiki/Russia.md) and 1 more | Winter Tower | today | `python3` |
| [card-workshop-walker.webp](../wiki/images/card-workshop-walker.webp) | [Germany](../wiki/Germany.md) and 1 more | Workshop Walker | today | `python3` |
| [card-zeppelin.webp](../wiki/images/card-zeppelin.webp) | [Home](../wiki/Home.md) and 2 more | Iron Zeppelin | today | `python3` |
| [army-china.webp](../wiki/images/army-china.webp) | [China](../wiki/China.md) | The army of China | today | `python3` |
| [army-egypt.webp](../wiki/images/army-egypt.webp) | [Egypt](../wiki/Egypt.md) | The army of Egypt | today | `python3` |
| [army-france.webp](../wiki/images/army-france.webp) | [France](../wiki/France.md) | The army of France | today | `python3` |
| [army-germany.webp](../wiki/images/army-germany.webp) | [Germany](../wiki/Germany.md) | The army of Germany | today | `python3` |
| [army-iran.webp](../wiki/images/army-iran.webp) | [Iran](../wiki/Iran.md) | The army of Iran | today | `python3` |
| [army-north-korea.webp](../wiki/images/army-north-korea.webp) | [North-Korea](../wiki/North-Korea.md) | The army of North Korea | today | `python3` |
| [army-pakistan.webp](../wiki/images/army-pakistan.webp) | [Pakistan](../wiki/Pakistan.md) | The army of Pakistan | today | `python3` |
| [army-russia.webp](../wiki/images/army-russia.webp) | [Russia](../wiki/Russia.md) | The army of Russia | today | `python3` |
| [army-ukraine.webp](../wiki/images/army-ukraine.webp) | [Ukraine](../wiki/Ukraine.md) | The army of Ukraine | today | `python3` |
| [army-usa.webp](../wiki/images/army-usa.webp) | [United-States](../wiki/United-States.md) | The army of United States | today | `python3` |
| [mission-bridge.webp](../wiki/images/mission-bridge.webp) | [Ways-to-play](../wiki/Ways-to-play.md) | The Last Bridge | today | `python3` |
| [mission-nine1.webp](../wiki/images/mission-nine1.webp) | [Missions](../wiki/Missions.md) | The Mount | today | `python3` |
| [mission-nine2.webp](../wiki/images/mission-nine2.webp) | [Missions](../wiki/Missions.md) | The Toll | today | `python3` |
| [mission-nine3.webp](../wiki/images/mission-nine3.webp) | [Missions](../wiki/Missions.md) | Cold Post | today | `python3` |
| [mission-nine4.webp](../wiki/images/mission-nine4.webp) | [Missions](../wiki/Missions.md) | Nine Arms | today | `python3` |
| [mission-nine5.webp](../wiki/images/mission-nine5.webp) | [Missions](../wiki/Missions.md) | Relieved | today | `python3` |
| [mission-ten1.webp](../wiki/images/mission-ten1.webp) | [Missions](../wiki/Missions.md) | The Parcel | today | `python3` |
| [mission-ten2.webp](../wiki/images/mission-ten2.webp) | [Missions](../wiki/Missions.md) | Half a Handbook | today | `python3` |
| [mission-ten3.webp](../wiki/images/mission-ten3.webp) | [Missions](../wiki/Missions.md) | Trial Day | today | `python3` |
| [mission-ten4.webp](../wiki/images/mission-ten4.webp) | [Missions](../wiki/Missions.md) | Hide and Seek | today | `python3` |
| [mission-ten5.webp](../wiki/images/mission-ten5.webp) | [Missions](../wiki/Missions.md) | First Shift | today | `python3` |
| [mission-xi1.webp](../wiki/images/mission-xi1.webp) | [Missions](../wiki/Missions.md) | The Wrong Light | today | `python3` |
| [mission-xi2.webp](../wiki/images/mission-xi2.webp) | [Missions](../wiki/Missions.md) | The Stove | today | `python3` |
| [mission-xi3.webp](../wiki/images/mission-xi3.webp) | [Missions](../wiki/Missions.md) | This Way, Please | today | `python3` |
| [mission-xi4.webp](../wiki/images/mission-xi4.webp) | [Missions](../wiki/Missions.md) | Return to Sender | today | `python3` |
| [mission-xi5.webp](../wiki/images/mission-xi5.webp) | [Missions](../wiki/Missions.md) | The Last One Home | today | `python3` |
| [mission-xii1.webp](../wiki/images/mission-xii1.webp) | [Missions](../wiki/Missions.md) | This Seat Is Taken | today | `python3` |
| [mission-xii2.webp](../wiki/images/mission-xii2.webp) | [Missions](../wiki/Missions.md) | Hush! | today | `python3` |
| [mission-xii3.webp](../wiki/images/mission-xii3.webp) | [Missions](../wiki/Missions.md) | Tea Break | today | `python3` |
| [mission-xii4.webp](../wiki/images/mission-xii4.webp) | [Missions](../wiki/Missions.md) | Sit! | today | `python3` |
| [mission-xii5.webp](../wiki/images/mission-xii5.webp) | [Missions](../wiki/Missions.md) | After You | today | `python3` |
| [rule-night.webp](../wiki/images/rule-night.webp) | [Weather](../wiki/Weather.md) | Night | today | `python3` |
| [rule-places.webp](../wiki/images/rule-places.webp) | [Places-to-capture](../wiki/Places-to-capture.md) | A fort on the shore | today | `python3` |
| [rule-storm.webp](../wiki/images/rule-storm.webp) | [Weather](../wiki/Weather.md) | Rough sea in a storm | today | `python3` |
| [tide-ebb.webp](../wiki/images/tide-ebb.webp) | [The-sea](../wiki/The-sea.md) | Low water | today | `python3` |
| [tide-flood.webp](../wiki/images/tide-flood.webp) | [The-sea](../wiki/The-sea.md) | The same coast at high water | today | `python3` |
| [home.webp](../wiki/images/home.webp) | [Home](../wiki/Home.md) | The sea comes in: a tank on the last wet sand, and the warship that takes over | today | `python3` |
| [defeat.webp](../wiki/images/defeat.webp) | [Ways-to-play](../wiki/Ways-to-play.md) | A base falls | today | `python3` |
| [commander-china.webp](../wiki/images/commander-china.webp) | [China](../wiki/China.md) | Qiao Ruolan | today | `python3` |
| [commander-egypt.webp](../wiki/images/commander-egypt.webp) | [Egypt](../wiki/Egypt.md) | Hatem Elgisrawy | today | `python3` |
| [commander-france.webp](../wiki/images/commander-france.webp) | [France](../wiki/France.md) | Solène Courvallon | today | `python3` |
| [commander-germany.webp](../wiki/images/commander-germany.webp) | [Germany](../wiki/Germany.md) | Henning Brinkwerth | today | `python3` |
| [commander-iran.webp](../wiki/images/commander-iran.webp) | [Iran](../wiki/Iran.md) | Golnar Karvandi | today | `python3` |
| [commander-north-korea.webp](../wiki/images/commander-north-korea.webp) | [North-Korea](../wiki/North-Korea.md) | Ryu Hae-sol | today | `python3` |
| [commander-pakistan.webp](../wiki/images/commander-pakistan.webp) | [Pakistan](../wiki/Pakistan.md) | Sarmad Tanoli | today | `python3` |
| [commander-russia.webp](../wiki/images/commander-russia.webp) | [Russia](../wiki/Russia.md) | Gleb Zalivnov | today | `python3` |
| [commander-ukraine.webp](../wiki/images/commander-ukraine.webp) | [Ukraine](../wiki/Ukraine.md) | Nazar Stepovenko | today | `python3` |
| [commander-usa.webp](../wiki/images/commander-usa.webp) | [United-States](../wiki/United-States.md) | Loretta Tarbrook | today | `python3` |
| [shot-ARMOURY-hall.jpg](../wiki/images/shot-ARMOURY-hall.jpg) | [Ways-to-play](../wiki/Ways-to-play.md) | The hall | today | `python3` |
| [shot-evenings-war.jpg](../wiki/images/shot-evenings-war.jpg) | [Ways-to-play](../wiki/Ways-to-play.md) | The map of the war | today | `python3` |
| [shot-hidden.jpg](../wiki/images/shot-hidden.jpg) | [First-match](../wiki/First-match.md) | The first minute of a match. Your main building, a green place for the first plant, the build menu on the right | today | `python3` |
| [shot-isle-rises.jpg](../wiki/images/shot-isle-rises.jpg) | [Ways-to-play](../wiki/Ways-to-play.md) | The island stands up | today | `python3` |
| [shot-new-coast-plans.jpg](../wiki/images/shot-new-coast-plans.jpg) | [Coasts](../wiki/Coasts.md) | Six new coasts, each at low and at high water | today | `python3` |
| [shot-own-coast-first.jpg](../wiki/images/shot-own-coast-first.jpg) | [Coasts](../wiki/Coasts.md) | Ten strokes, and the coast the game made of them | today | `python3` |
| [shot-places-to-capture.jpg](../wiki/images/shot-places-to-capture.jpg) | [Places-to-capture](../wiki/Places-to-capture.md) | Free on the left, taken on the right | today | `python3` |
| [shot-wild-forest-fire.jpg](../wiki/images/shot-wild-forest-fire.jpg) | [Amber-Estuary](../wiki/Amber-Estuary.md) | A forest fire | today | `python3` |
| [shot-wild-ghost-ship.jpg](../wiki/images/shot-wild-ghost-ship.jpg) | [Storm-Coast](../wiki/Storm-Coast.md) and 1 more | A ghost ship | today | `python3` |
| [shot-wild-great-delta.jpg](../wiki/images/shot-wild-great-delta.jpg) | [Great-Delta](../wiki/Great-Delta.md) | A whirlwind | today | `python3` |
| [shot-wild-rockfall-after.jpg](../wiki/images/shot-wild-rockfall-after.jpg) | [Wild-land](../wiki/Wild-land.md) | The new causeway on the Northern Fjords | today | `python3` |
| [shot-wild-rockfall.jpg](../wiki/images/shot-wild-rockfall.jpg) | [Northern-Fjords](../wiki/Northern-Fjords.md) | A rockfall | today | `python3` |
| [shot-wild-sand.jpg](../wiki/images/shot-wild-sand.jpg) | [Salt-Coast](../wiki/Salt-Coast.md) | A sandstorm | today | `python3` |
| [shot-wild-volcano-2-wakes.jpg](../wiki/images/shot-wild-volcano-2-wakes.jpg) | [Ember-Island](../wiki/Ember-Island.md) and 1 more | The volcano wakes up | today | `python3` |
| [shot-wild-whirlwind.jpg](../wiki/images/shot-wild-whirlwind.jpg) | [Coral-Isles](../wiki/Coral-Isles.md) | A whirlwind | today | `python3` |
| [flag-china.webp](../wiki/images/flag-china.webp) | [China](../wiki/China.md) and 2 more | China | stays | a flag |
| [flag-egypt.webp](../wiki/images/flag-egypt.webp) | [Egypt](../wiki/Egypt.md) and 2 more | Egypt | stays | a flag |
| [flag-france.webp](../wiki/images/flag-france.webp) | [France](../wiki/France.md) and 2 more | France | stays | a flag |
| [flag-germany.webp](../wiki/images/flag-germany.webp) | [Germany](../wiki/Germany.md) and 2 more | Germany | stays | a flag |
| [flag-iran.webp](../wiki/images/flag-iran.webp) | [Home](../wiki/Home.md) and 2 more | Iran | stays | a flag |
| [flag-north-korea.webp](../wiki/images/flag-north-korea.webp) | [Home](../wiki/Home.md) and 2 more | North Korea | stays | a flag |
| [flag-pakistan.webp](../wiki/images/flag-pakistan.webp) | [Home](../wiki/Home.md) and 2 more | Pakistan | stays | a flag |
| [flag-russia.webp](../wiki/images/flag-russia.webp) | [Home](../wiki/Home.md) and 2 more | Russia | stays | a flag |
| [flag-ukraine.webp](../wiki/images/flag-ukraine.webp) | [Home](../wiki/Home.md) and 2 more | Ukraine | stays | a flag |
| [flag-usa.webp](../wiki/images/flag-usa.webp) | [Home](../wiki/Home.md) and 2 more | United States | stays | a flag |
| [first.jpg](../wiki/images/first.jpg) | a tool or a folder |  | stays | the first drafts of the wiki, for whoever works on it |
| [plan-airfield.webp](../wiki/images/plan-airfield.webp) | [Airfield](../wiki/Airfield.md) | Airfield from the side, the front and above | today | `python3` |
| [plan-arrow.webp](../wiki/images/plan-arrow.webp) | [Arrow](../wiki/Arrow.md) | Arrow from the side, the front and above | old | `python3` |
| [plan-ash-storm.webp](../wiki/images/plan-ash-storm.webp) | [Ash-Mast](../wiki/Ash-Mast.md) | Ash Mast from the side, the front and above | today | `python3` |
| [plan-barracks.webp](../wiki/images/plan-barracks.webp) | [Barracks](../wiki/Barracks.md) | Barracks from the side, the front and above | today | `python3` |
| [plan-base-carrier.webp](../wiki/images/plan-base-carrier.webp) | [Base-Carrier](../wiki/Base-Carrier.md) | Base Carrier from the side, the front and above | today | `python3` |
| [plan-bastion.webp](../wiki/images/plan-bastion.webp) | [Command-Bastion](../wiki/Command-Bastion.md) | Command Bastion from the side, the front and above | today | `python3` |
| [plan-beeline.webp](../wiki/images/plan-beeline.webp) | [Beeline](../wiki/Beeline.md) | Beeline from the side, the front and above | today | `python3` |
| [plan-black-ice.webp](../wiki/images/plan-black-ice.webp) | [Black-Ice](../wiki/Black-Ice.md) | Black Ice from the side, the front and above | today | `python3` |
| [plan-blade-dancer.webp](../wiki/images/plan-blade-dancer.webp) | [Blade-Dancer](../wiki/Blade-Dancer.md) | Blade Dancer from the side, the front and above | today | `python3` |
| [plan-blizzard.webp](../wiki/images/plan-blizzard.webp) | [Blizzard](../wiki/Blizzard.md) | Blizzard from the side, the front and above | old | `python3` |
| [plan-boar.webp](../wiki/images/plan-boar.webp) | [Boar](../wiki/Boar.md) | Boar from the side, the front and above | today | `python3` |
| [plan-brine-extractor.webp](../wiki/images/plan-brine-extractor.webp) | [Brine-Extractor](../wiki/Brine-Extractor.md) | Brine Extractor from the side, the front and above | today | `python3` |
| [plan-bristler.webp](../wiki/images/plan-bristler.webp) | [Bristler](../wiki/Bristler.md) | Bristler from the side, the front and above | today | `python3` |
| [plan-bulwark.webp](../wiki/images/plan-bulwark.webp) | [Bulwark](../wiki/Bulwark.md) | Bulwark from the side, the front and above | today | `python3` |
| [plan-bunker-extractor.webp](../wiki/images/plan-bunker-extractor.webp) | [Extractor-Bunker](../wiki/Extractor-Bunker.md) | Extractor Bunker from the side, the front and above | today | `python3` |
| [plan-carrier-hunter.webp](../wiki/images/plan-carrier-hunter.webp) | [Carrier-Hunter](../wiki/Carrier-Hunter.md) | Carrier Hunter from the side, the front and above | today | `python3` |
| [plan-casting-pit.webp](../wiki/images/plan-casting-pit.webp) | [Casting-Pit](../wiki/Casting-Pit.md) | Casting Pit from the side, the front and above | today | `python3` |
| [plan-chameleon.webp](../wiki/images/plan-chameleon.webp) | [Chameleon](../wiki/Chameleon.md) | Chameleon from the side, the front and above | today | `python3` |
| [plan-clay-guard.webp](../wiki/images/plan-clay-guard.webp) | [Clay-Guard](../wiki/Clay-Guard.md) | Clay Guard from the side, the front and above | today | `python3` |
| [plan-cloudbreaker.webp](../wiki/images/plan-cloudbreaker.webp) | [Cloudbreaker](../wiki/Cloudbreaker.md) | Cloudbreaker from the side, the front and above | old | `python3` |
| [plan-codebreaker.webp](../wiki/images/plan-codebreaker.webp) | [Codebreaker](../wiki/Codebreaker.md) | Codebreaker from the side, the front and above | today | `python3` |
| [plan-coil-crawler.webp](../wiki/images/plan-coil-crawler.webp) | [Coil-Crawler](../wiki/Coil-Crawler.md) | Coil Crawler from the side, the front and above | today | `python3` |
| [plan-colossus.webp](../wiki/images/plan-colossus.webp) | [Colossus](../wiki/Colossus.md) | Colossus from the side, the front and above | today | `python3` |
| [plan-comet.webp](../wiki/images/plan-comet.webp) | [Comet](../wiki/Comet.md) | Comet from the side, the front and above | old | `python3` |
| [plan-conscripts.webp](../wiki/images/plan-conscripts.webp) | [Conscripts](../wiki/Conscripts.md) | Conscripts from the side, the front and above | today | `python3` |
| [plan-coxswain.webp](../wiki/images/plan-coxswain.webp) | [Coxswain](../wiki/Coxswain.md) | Coxswain from the side, the front and above | today | `python3` |
| [plan-crawling-bastion.webp](../wiki/images/plan-crawling-bastion.webp) | [Crawling-Bastion](../wiki/Crawling-Bastion.md) | Crawling Bastion from the side, the front and above | today | `python3` |
| [plan-crossing-rig.webp](../wiki/images/plan-crossing-rig.webp) | [Crossing-Rig](../wiki/Crossing-Rig.md) | Crossing Rig from the side, the front and above | today | `python3` |
| [plan-crystal-spire.webp](../wiki/images/plan-crystal-spire.webp) | [Crystal-Spire](../wiki/Crystal-Spire.md) | Crystal Spire from the side, the front and above | today | `python3` |
| [plan-cuirassier.webp](../wiki/images/plan-cuirassier.webp) | [Cuirassier](../wiki/Cuirassier.md) | Cuirassier from the side, the front and above | today | `python3` |
| [plan-deep-cradle.webp](../wiki/images/plan-deep-cradle.webp) | [Deep-Cradle](../wiki/Deep-Cradle.md) | Deep Cradle from the side, the front and above | today | `python3` |
| [plan-domna.webp](../wiki/images/plan-domna.webp) | [Domna](../wiki/Domna.md) | Domna from the side, the front and above | today | `python3` |
| [plan-dovecote.webp](../wiki/images/plan-dovecote.webp) | [Dovecote](../wiki/Dovecote.md) | Dovecote from the side, the front and above | today | `python3` |
| [plan-dragon-kite.webp](../wiki/images/plan-dragon-kite.webp) | [Dragon-Kite](../wiki/Dragon-Kite.md) | Dragon Kite from the side, the front and above | today | `python3` |
| [plan-dragon-rain.webp](../wiki/images/plan-dragon-rain.webp) | [Dragon-Battery](../wiki/Dragon-Battery.md) | Dragon Battery from the side, the front and above | today | `python3` |
| [plan-drawbridge.webp](../wiki/images/plan-drawbridge.webp) | [Drawbridge](../wiki/Drawbridge.md) | Drawbridge from the side, the front and above | today | `python3` |
| [plan-drill-hall.webp](../wiki/images/plan-drill-hall.webp) | [Drill-Hall](../wiki/Drill-Hall.md) | Drill Hall from the side, the front and above | today | `python3` |
| [plan-drone-truck.webp](../wiki/images/plan-drone-truck.webp) | [Drone-Truck](../wiki/Drone-Truck.md) | Drone Truck from the side, the front and above | today | `python3` |
| [plan-dry-dock.webp](../wiki/images/plan-dry-dock.webp) | [Dry-Dock](../wiki/Dry-Dock.md) | Dry Dock from the side, the front and above | today | `python3` |
| [plan-engineers.webp](../wiki/images/plan-engineers.webp) | [Engineers](../wiki/Engineers.md) | Engineers from the side, the front and above | today | `python3` |
| [plan-exo-ranger.webp](../wiki/images/plan-exo-ranger.webp) | [Exo-Ranger](../wiki/Exo-Ranger.md) | Exo Ranger from the side, the front and above | today | `python3` |
| [plan-falcon-loft.webp](../wiki/images/plan-falcon-loft.webp) | [Falcon-Loft](../wiki/Falcon-Loft.md) | Falcon Loft from the side, the front and above | today | `python3` |
| [plan-falconer.webp](../wiki/images/plan-falconer.webp) | [Falconer](../wiki/Falconer.md) | Falconer from the side, the front and above | today | `python3` |
| [plan-field-hospital.webp](../wiki/images/plan-field-hospital.webp) | [Field-Hospital](../wiki/Field-Hospital.md) | Field Hospital from the side, the front and above | today | `python3` |
| [plan-field-turret.webp](../wiki/images/plan-field-turret.webp) | [Field-Turret](../wiki/Field-Turret.md) | Field Turret from the side, the front and above | today | `python3` |
| [plan-fire-gate.webp](../wiki/images/plan-fire-gate.webp) | [Fire-Gate](../wiki/Fire-Gate.md) | Fire Gate from the side, the front and above | old | `python3` |
| [plan-firework-battery.webp](../wiki/images/plan-firework-battery.webp) | [Firework-Battery](../wiki/Firework-Battery.md) | Firework Battery from the side, the front and above | today | `python3` |
| [plan-flak-tower.webp](../wiki/images/plan-flak-tower.webp) | [Flak-Tower](../wiki/Flak-Tower.md) | Flak Tower from the side, the front and above | today | `python3` |
| [plan-fort-gun.webp](../wiki/images/plan-fort-gun.webp) | [Fort-Gun](../wiki/Fort-Gun.md) | Fort Gun from the side, the front and above | today | `python3` |
| [plan-foundry.webp](../wiki/images/plan-foundry.webp) | [Foundry](../wiki/Foundry.md) | Foundry from the side, the front and above | today | `python3` |
| [plan-frost-walker.webp](../wiki/images/plan-frost-walker.webp) | [Frost-Walker](../wiki/Frost-Walker.md) | Frost Walker from the side, the front and above | today | `python3` |
| [plan-furnace.webp](../wiki/images/plan-furnace.webp) | [Furnace](../wiki/Furnace.md) | Furnace from the side, the front and above | today | `python3` |
| [plan-fusion-plant.webp](../wiki/images/plan-fusion-plant.webp) | [Fusion-Plant](../wiki/Fusion-Plant.md) | Fusion Plant from the side, the front and above | today | `python3` |
| [plan-ghost.webp](../wiki/images/plan-ghost.webp) | [Ghost-Bomber](../wiki/Ghost-Bomber.md) | Ghost Bomber from the side, the front and above | old | `python3` |
| [plan-gold-crawler.webp](../wiki/images/plan-gold-crawler.webp) | [Gold-Crawler](../wiki/Gold-Crawler.md) | Gold Crawler from the side, the front and above | today | `python3` |
| [plan-gold-refinery.webp](../wiki/images/plan-gold-refinery.webp) | [Gold-Refinery](../wiki/Gold-Refinery.md) | Gold Refinery from the side, the front and above | today | `python3` |
| [plan-gold-runner.webp](../wiki/images/plan-gold-runner.webp) | [Gold-Runner](../wiki/Gold-Runner.md) | Gold Runner from the side, the front and above | today | `python3` |
| [plan-gold-smelter.webp](../wiki/images/plan-gold-smelter.webp) | [Gold-Smelter](../wiki/Gold-Smelter.md) | Gold Smelter from the side, the front and above | today | `python3` |
| [plan-grenadiers.webp](../wiki/images/plan-grenadiers.webp) | [Grenadiers](../wiki/Grenadiers.md) | Grenadiers from the side, the front and above | today | `python3` |
| [plan-groundswell.webp](../wiki/images/plan-groundswell.webp) | [Groundswell](../wiki/Groundswell.md) | Groundswell from the side, the front and above | today | `python3` |
| [plan-gull.webp](../wiki/images/plan-gull.webp) | [Gull-Drone](../wiki/Gull-Drone.md) | Gull Drone from the side, the front and above | today | `python3` |
| [plan-gun-truck.webp](../wiki/images/plan-gun-truck.webp) | [Gun-Truck](../wiki/Gun-Truck.md) | Gun Truck from the side, the front and above | today | `python3` |
| [plan-hacker.webp](../wiki/images/plan-hacker.webp) | [Hacker](../wiki/Hacker.md) | Hacker from the side, the front and above | today | `python3` |
| [plan-halberd.webp](../wiki/images/plan-halberd.webp) | [Halberd](../wiki/Halberd.md) | Halberd from the side, the front and above | today | `python3` |
| [plan-hammerhead.webp](../wiki/images/plan-hammerhead.webp) | [Hammerhead](../wiki/Hammerhead.md) | Hammerhead from the side, the front and above | today | `python3` |
| [plan-harbour-command.webp](../wiki/images/plan-harbour-command.webp) | [Harbour-Command](../wiki/Harbour-Command.md) | Harbour Command from the side, the front and above | today | `python3` |
| [plan-harpoon-pier.webp](../wiki/images/plan-harpoon-pier.webp) | [Harpoon-Pier](../wiki/Harpoon-Pier.md) | Harpoon Pier from the side, the front and above | today | `python3` |
| [plan-haversack.webp](../wiki/images/plan-haversack.webp) | [Haversack](../wiki/Haversack.md) | Haversack from the side, the front and above | today | `python3` |
| [plan-hearthlight.webp](../wiki/images/plan-hearthlight.webp) | [Hearthlight](../wiki/Hearthlight.md) | Hearthlight from the side, the front and above | today | `python3` |
| [plan-heat-plant.webp](../wiki/images/plan-heat-plant.webp) | [Heat-Plant](../wiki/Heat-Plant.md) | Heat Plant from the side, the front and above | today | `python3` |
| [plan-high-dam.webp](../wiki/images/plan-high-dam.webp) | [High-Dam-Sluice](../wiki/High-Dam-Sluice.md) | High Dam Sluice from the side, the front and above | today | `python3` |
| [plan-hornets.webp](../wiki/images/plan-hornets.webp) | [Hornets](../wiki/Hornets.md) | Hornets from the side, the front and above | today | `python3` |
| [plan-humpback.webp](../wiki/images/plan-humpback.webp) | [Humpback](../wiki/Humpback.md) | Humpback from the side, the front and above | today | `python3` |
| [plan-hush.webp](../wiki/images/plan-hush.webp) | [Hush](../wiki/Hush.md) | Hush from the side, the front and above | today | `python3` |
| [plan-icebreaker.webp](../wiki/images/plan-icebreaker.webp) | [Icebreaker](../wiki/Icebreaker.md) | Icebreaker from the side, the front and above | today | `python3` |
| [plan-illusionist.webp](../wiki/images/plan-illusionist.webp) | [Illusionist](../wiki/Illusionist.md) | Illusionist from the side, the front and above | today | `python3` |
| [plan-indus.webp](../wiki/images/plan-indus.webp) | [Indus](../wiki/Indus.md) | Indus from the side, the front and above | today | `python3` |
| [plan-iron-watch.webp](../wiki/images/plan-iron-watch.webp) | [Iron-Watch](../wiki/Iron-Watch.md) | Iron Watch from the side, the front and above | today | `python3` |
| [plan-kestrel.webp](../wiki/images/plan-kestrel.webp) | [Kestrel](../wiki/Kestrel.md) | Kestrel from the side, the front and above | old | `python3` |
| [plan-lammergeier.webp](../wiki/images/plan-lammergeier.webp) | [Lammergeier](../wiki/Lammergeier.md) | Lammergeier from the side, the front and above | old | `python3` |
| [plan-lamplighter.webp](../wiki/images/plan-lamplighter.webp) | [Lamplighter](../wiki/Lamplighter.md) | Lamplighter from the side, the front and above | today | `python3` |
| [plan-lenj.webp](../wiki/images/plan-lenj.webp) | [Lenj](../wiki/Lenj.md) | Lenj from the side, the front and above | today | `python3` |
| [plan-lens-tower.webp](../wiki/images/plan-lens-tower.webp) | [Lens-Tower](../wiki/Lens-Tower.md) | Lens Tower from the side, the front and above | old | `python3` |
| [plan-lighthouse.webp](../wiki/images/plan-lighthouse.webp) | [Lighthouse](../wiki/Lighthouse.md) | Lighthouse from the side, the front and above | today | `python3` |
| [plan-lightkeeper.webp](../wiki/images/plan-lightkeeper.webp) | [Lightkeeper](../wiki/Lightkeeper.md) | Lightkeeper from the side, the front and above | today | `python3` |
| [plan-longhorn.webp](../wiki/images/plan-longhorn.webp) | [Longhorn](../wiki/Longhorn.md) | Longhorn from the side, the front and above | today | `python3` |
| [plan-longlight.webp](../wiki/images/plan-longlight.webp) | [Longlight](../wiki/Longlight.md) | Longlight from the side, the front and above | today | `python3` |
| [plan-longshot.webp](../wiki/images/plan-longshot.webp) | [Longshot](../wiki/Longshot.md) | Longshot from the side, the front and above | today | `python3` |
| [plan-magnet-crane.webp](../wiki/images/plan-magnet-crane.webp) | [Magnet-Crane](../wiki/Magnet-Crane.md) | Magnet Crane from the side, the front and above | today | `python3` |
| [plan-markhor.webp](../wiki/images/plan-markhor.webp) | [Markhor](../wiki/Markhor.md) | Markhor from the side, the front and above | today | `python3` |
| [plan-mast.webp](../wiki/images/plan-mast.webp) | [Airship-Mast](../wiki/Airship-Mast.md) | Airship Mast from the side, the front and above | today | `python3` |
| [plan-mesmer.webp](../wiki/images/plan-mesmer.webp) | [Mesmer](../wiki/Mesmer.md) | Mesmer from the side, the front and above | today | `python3` |
| [plan-mirror-tank.webp](../wiki/images/plan-mirror-tank.webp) | [Mirror-Tank](../wiki/Mirror-Tank.md) | Mirror Tank from the side, the front and above | today | `python3` |
| [plan-missile-silo.webp](../wiki/images/plan-missile-silo.webp) | [Missile-Silo](../wiki/Missile-Silo.md) | Missile Silo from the side, the front and above | today | `python3` |
| [plan-missile-team.webp](../wiki/images/plan-missile-team.webp) | [Missile-Team](../wiki/Missile-Team.md) | Missile Team from the side, the front and above | today | `python3` |
| [plan-mole.webp](../wiki/images/plan-mole.webp) | [Mole](../wiki/Mole.md) | Mole from the side, the front and above | today | `python3` |
| [plan-monsoon.webp](../wiki/images/plan-monsoon.webp) | [Monsoon-Tower](../wiki/Monsoon-Tower.md) | Monsoon Tower from the side, the front and above | today | `python3` |
| [plan-moray.webp](../wiki/images/plan-moray.webp) | [Moray](../wiki/Moray.md) | Moray from the side, the front and above | today | `python3` |
| [plan-mule.webp](../wiki/images/plan-mule.webp) | [Mule](../wiki/Mule.md) | Mule from the side, the front and above | today | `python3` |
| [plan-naval-yard.webp](../wiki/images/plan-naval-yard.webp) | [Naval-Yard](../wiki/Naval-Yard.md) | Naval Yard from the side, the front and above | today | `python3` |
| [plan-night-crane.webp](../wiki/images/plan-night-crane.webp) | [Night-Crane](../wiki/Night-Crane.md) | Night Crane from the side, the front and above | old | `python3` |
| [plan-night-net.webp](../wiki/images/plan-night-net.webp) | [Night-Net](../wiki/Night-Net.md) | Night Net from the side, the front and above | today | `python3` |
| [plan-night-owl.webp](../wiki/images/plan-night-owl.webp) | [Night-Owl](../wiki/Night-Owl.md) | Night Owl from the side, the front and above | old | `python3` |
| [plan-nightjar.webp](../wiki/images/plan-nightjar.webp) | [Nightjar](../wiki/Nightjar.md) | Nightjar from the side, the front and above | old | `python3` |
| [plan-ninelink.webp](../wiki/images/plan-ninelink.webp) | [Ninelink](../wiki/Ninelink.md) | Ninelink from the side, the front and above | today | `python3` |
| [plan-noonday.webp](../wiki/images/plan-noonday.webp) | [Noonday](../wiki/Noonday.md) | Noonday from the side, the front and above | today | `python3` |
| [plan-oil-refinery.webp](../wiki/images/plan-oil-refinery.webp) | [Oil-Refinery](../wiki/Oil-Refinery.md) | Oil Refinery from the side, the front and above | today | `python3` |
| [plan-oil-rig.webp](../wiki/images/plan-oil-rig.webp) | [Oil-Rig](../wiki/Oil-Rig.md) | Oil Rig from the side, the front and above | today | `python3` |
| [plan-oil-works.webp](../wiki/images/plan-oil-works.webp) | [Oil-Works](../wiki/Oil-Works.md) | Oil Works from the side, the front and above | today | `python3` |
| [plan-orbital-hammer.webp](../wiki/images/plan-orbital-hammer.webp) | [Orbital-Uplink](../wiki/Orbital-Uplink.md) | Orbital Uplink from the side, the front and above | today | `python3` |
| [plan-oxcart.webp](../wiki/images/plan-oxcart.webp) | [Oxcart](../wiki/Oxcart.md) | Oxcart from the side, the front and above | today | `python3` |
| [plan-panther.webp](../wiki/images/plan-panther.webp) | [Panther](../wiki/Panther.md) | Panther from the side, the front and above | today | `python3` |
| [plan-pharos.webp](../wiki/images/plan-pharos.webp) | [Pharos](../wiki/Pharos.md) | Pharos from the side, the front and above | old | `python3` |
| [plan-pike.webp](../wiki/images/plan-pike.webp) | [Pike](../wiki/Pike.md) | Pike from the side, the front and above | today | `python3` |
| [plan-pillbox.webp](../wiki/images/plan-pillbox.webp) | [Pillbox](../wiki/Pillbox.md) | Pillbox from the side, the front and above | today | `python3` |
| [plan-pulse-array.webp](../wiki/images/plan-pulse-array.webp) | [Pulse-Array](../wiki/Pulse-Array.md) | Pulse Array from the side, the front and above | old | `python3` |
| [plan-radar-uplink.webp](../wiki/images/plan-radar-uplink.webp) | [Radar-Uplink](../wiki/Radar-Uplink.md) | Radar Uplink from the side, the front and above | today | `python3` |
| [plan-radio-mast.webp](../wiki/images/plan-radio-mast.webp) | [Radio-Mast](../wiki/Radio-Mast.md) | Radio Mast from the side, the front and above | today | `python3` |
| [plan-refractor.webp](../wiki/images/plan-refractor.webp) | [Refractor](../wiki/Refractor.md) | Refractor from the side, the front and above | today | `python3` |
| [plan-ricochet.webp](../wiki/images/plan-ricochet.webp) | [Ricochet](../wiki/Ricochet.md) | Ricochet from the side, the front and above | today | `python3` |
| [plan-riflemen.webp](../wiki/images/plan-riflemen.webp) | [Riflemen](../wiki/Riflemen.md) | Riflemen from the side, the front and above | today | `python3` |
| [plan-rusalka.webp](../wiki/images/plan-rusalka.webp) | [Rusalka](../wiki/Rusalka.md) | Rusalka from the side, the front and above | today | `python3` |
| [plan-saltkeep.webp](../wiki/images/plan-saltkeep.webp) | [Saltkeep](../wiki/Saltkeep.md) | Saltkeep from the side, the front and above | today | `python3` |
| [plan-sand-conjurer.webp](../wiki/images/plan-sand-conjurer.webp) | [Sand-Conjurer](../wiki/Sand-Conjurer.md) | Sand Conjurer from the side, the front and above | today | `python3` |
| [plan-sappers.webp](../wiki/images/plan-sappers.webp) | [Sappers](../wiki/Sappers.md) | Sappers from the side, the front and above | today | `python3` |
| [plan-sea-tigers.webp](../wiki/images/plan-sea-tigers.webp) | [Sea-Tigers](../wiki/Sea-Tigers.md) | Sea Tigers from the side, the front and above | today | `python3` |
| [plan-seawall.webp](../wiki/images/plan-seawall.webp) | [Seawall](../wiki/Seawall.md) | Seawall from the side, the front and above | today | `python3` |
| [plan-sentinel-turret.webp](../wiki/images/plan-sentinel-turret.webp) | [Sentinel-Turret](../wiki/Sentinel-Turret.md) | Sentinel Turret from the side, the front and above | today | `python3` |
| [plan-shield-bearer.webp](../wiki/images/plan-shield-bearer.webp) | [Shield-Bearer](../wiki/Shield-Bearer.md) | Shield Bearer from the side, the front and above | today | `python3` |
| [plan-shield-dome.webp](../wiki/images/plan-shield-dome.webp) | [Shield-Dome](../wiki/Shield-Dome.md) | Shield Dome from the side, the front and above | today | `python3` |
| [plan-shrike.webp](../wiki/images/plan-shrike.webp) | [Shrike](../wiki/Shrike.md) | Shrike from the side, the front and above | today | `python3` |
| [plan-siege-mortar.webp](../wiki/images/plan-siege-mortar.webp) | [Siege-Mortar](../wiki/Siege-Mortar.md) | Siege Mortar from the side, the front and above | today | `python3` |
| [plan-simurgh.webp](../wiki/images/plan-simurgh.webp) | [Simurgh](../wiki/Simurgh.md) | Simurgh from the side, the front and above | old | `python3` |
| [plan-skiff-lancer.webp](../wiki/images/plan-skiff-lancer.webp) | [Skiff-Lancer](../wiki/Skiff-Lancer.md) | Skiff Lancer from the side, the front and above | today | `python3` |
| [plan-sky-carrier.webp](../wiki/images/plan-sky-carrier.webp) | [Sky-Carrier](../wiki/Sky-Carrier.md) | Sky Carrier from the side, the front and above | today | `python3` |
| [plan-sky-trooper.webp](../wiki/images/plan-sky-trooper.webp) | [Sky-Trooper](../wiki/Sky-Trooper.md) | Sky Trooper from the side, the front and above | today | `python3` |
| [plan-skyguard.webp](../wiki/images/plan-skyguard.webp) | [Skyguard-Battery](../wiki/Skyguard-Battery.md) | Skyguard Battery from the side, the front and above | old | `python3` |
| [plan-solar-ibis.webp](../wiki/images/plan-solar-ibis.webp) | [Solar-Ibis](../wiki/Solar-Ibis.md) | Solar Ibis from the side, the front and above | old | `python3` |
| [plan-sparrow.webp](../wiki/images/plan-sparrow.webp) | [Sparrow-Drone](../wiki/Sparrow-Drone.md) | Sparrow Drone from the side, the front and above | today | `python3` |
| [plan-splinter.webp](../wiki/images/plan-splinter.webp) | [Splinter](../wiki/Splinter.md) | Splinter from the side, the front and above | today | `python3` |
| [plan-static.webp](../wiki/images/plan-static.webp) | [Static](../wiki/Static.md) | Static from the side, the front and above | today | `python3` |
| [plan-steppe-raider.webp](../wiki/images/plan-steppe-raider.webp) | [Steppe-Raider](../wiki/Steppe-Raider.md) | Steppe Raider from the side, the front and above | old | `python3` |
| [plan-stoker.webp](../wiki/images/plan-stoker.webp) | [Stoker](../wiki/Stoker.md) | Stoker from the side, the front and above | today | `python3` |
| [plan-stork.webp](../wiki/images/plan-stork.webp) | [Stork](../wiki/Stork.md) | Stork from the side, the front and above | today | `python3` |
| [plan-storm-coil.webp](../wiki/images/plan-storm-coil.webp) | [Storm-Coil](../wiki/Storm-Coil.md) | Storm Coil from the side, the front and above | today | `python3` |
| [plan-storm-glider.webp](../wiki/images/plan-storm-glider.webp) | [Storm-Glider](../wiki/Storm-Glider.md) | Storm Glider from the side, the front and above | today | `python3` |
| [plan-strider.webp](../wiki/images/plan-strider.webp) | [Strider](../wiki/Strider.md) | Strider from the side, the front and above | today | `python3` |
| [plan-strike-submarine.webp](../wiki/images/plan-strike-submarine.webp) | [Submarine-Pen](../wiki/Submarine-Pen.md) | Submarine Pen from the side, the front and above | today | `python3` |
| [plan-summit-guard.webp](../wiki/images/plan-summit-guard.webp) | [Summit-Guard](../wiki/Summit-Guard.md) | Summit Guard from the side, the front and above | today | `python3` |
| [plan-sun-chariot.webp](../wiki/images/plan-sun-chariot.webp) | [Sun-Chariot](../wiki/Sun-Chariot.md) | Sun Chariot from the side, the front and above | today | `python3` |
| [plan-sunflower.webp](../wiki/images/plan-sunflower.webp) | [Sunflower-Array](../wiki/Sunflower-Array.md) | Sunflower Array from the side, the front and above | today | `python3` |
| [plan-swallow.webp](../wiki/images/plan-swallow.webp) | [Swallow](../wiki/Swallow.md) | Swallow from the side, the front and above | old | `python3` |
| [plan-tech-works.webp](../wiki/images/plan-tech-works.webp) | [Tech-Works](../wiki/Tech-Works.md) | Tech Works from the side, the front and above | today | `python3` |
| [plan-thousand-wings.webp](../wiki/images/plan-thousand-wings.webp) | [Drone-Hive](../wiki/Drone-Hive.md) | Drone Hive from the side, the front and above | today | `python3` |
| [plan-thunder-drummer.webp](../wiki/images/plan-thunder-drummer.webp) | [Thunder-Drummer](../wiki/Thunder-Drummer.md) | Thunder Drummer from the side, the front and above | today | `python3` |
| [plan-thunder-gun.webp](../wiki/images/plan-thunder-gun.webp) | [Thunder-Gun](../wiki/Thunder-Gun.md) | Thunder Gun from the side, the front and above | today | `python3` |
| [plan-thunderhead.webp](../wiki/images/plan-thunderhead.webp) | [Thunderhead](../wiki/Thunderhead.md) | Thunderhead from the side, the front and above | today | `python3` |
| [plan-tsar-bomb.webp](../wiki/images/plan-tsar-bomb.webp) | [Bomber-Base](../wiki/Bomber-Base.md) | Bomber Base from the side, the front and above | today | `python3` |
| [plan-tunnel-gun.webp](../wiki/images/plan-tunnel-gun.webp) | [Tunnel-Gun](../wiki/Tunnel-Gun.md) | Tunnel Gun from the side, the front and above | today | `python3` |
| [plan-turtle.webp](../wiki/images/plan-turtle.webp) | [Turtle](../wiki/Turtle.md) | Turtle from the side, the front and above | today | `python3` |
| [plan-understudy.webp](../wiki/images/plan-understudy.webp) | [Understudy](../wiki/Understudy.md) | Understudy from the side, the front and above | today | `python3` |
| [plan-vanishing-gun.webp](../wiki/images/plan-vanishing-gun.webp) | [Vanishing-Gun](../wiki/Vanishing-Gun.md) | Vanishing Gun from the side, the front and above | today | `python3` |
| [plan-volt-trooper.webp](../wiki/images/plan-volt-trooper.webp) | [Volt-Trooper](../wiki/Volt-Trooper.md) | Volt Trooper from the side, the front and above | today | `python3` |
| [plan-wagon-fort.webp](../wiki/images/plan-wagon-fort.webp) | [Wagon-Fort](../wiki/Wagon-Fort.md) | Wagon Fort from the side, the front and above | today | `python3` |
| [plan-war-hangar.webp](../wiki/images/plan-war-hangar.webp) | [War-Hangar](../wiki/War-Hangar.md) | War Hangar from the side, the front and above | today | `python3` |
| [plan-wind-rider.webp](../wiki/images/plan-wind-rider.webp) | [Wind-Rider](../wiki/Wind-Rider.md) | Wind Rider from the side, the front and above | today | `python3` |
| [plan-windmill-coil.webp](../wiki/images/plan-windmill-coil.webp) | [Windmill-Coil](../wiki/Windmill-Coil.md) | Windmill Coil from the side, the front and above | today | `python3` |
| [plan-winter-tower.webp](../wiki/images/plan-winter-tower.webp) | [Winter-Tower](../wiki/Winter-Tower.md) | Winter Tower from the side, the front and above | old | `python3` |
| [plan-workshop-walker.webp](../wiki/images/plan-workshop-walker.webp) | [Workshop-Walker](../wiki/Workshop-Walker.md) | Workshop Walker from the side, the front and above | today | `python3` |
| [plan-zeppelin.webp](../wiki/images/plan-zeppelin.webp) | [Iron-Zeppelin](../wiki/Iron-Zeppelin.md) | Iron Zeppelin from the side, the front and above | old | `python3` |
| [near-airfield.webp](../wiki/images/near-airfield.webp) | [Airfield](../wiki/Airfield.md) | Airfield up close | old | `python3` |
| [near-arrow.webp](../wiki/images/near-arrow.webp) | [Arrow](../wiki/Arrow.md) | Arrow up close | old | `python3` |
| [near-ash-storm.webp](../wiki/images/near-ash-storm.webp) | [Ash-Mast](../wiki/Ash-Mast.md) | Ash Mast up close | old | `python3` |
| [near-barracks.webp](../wiki/images/near-barracks.webp) | [Barracks](../wiki/Barracks.md) | Barracks up close | old | `python3` |
| [near-base-carrier.webp](../wiki/images/near-base-carrier.webp) | [Base-Carrier](../wiki/Base-Carrier.md) | Base Carrier up close | old | `python3` |
| [near-bastion.webp](../wiki/images/near-bastion.webp) | [Command-Bastion](../wiki/Command-Bastion.md) | Command Bastion up close | old | `python3` |
| [near-beeline.webp](../wiki/images/near-beeline.webp) | [Beeline](../wiki/Beeline.md) | Beeline up close | old | `python3` |
| [near-black-ice.webp](../wiki/images/near-black-ice.webp) | [Black-Ice](../wiki/Black-Ice.md) | Black Ice up close | old | `python3` |
| [near-blade-dancer.webp](../wiki/images/near-blade-dancer.webp) | [Blade-Dancer](../wiki/Blade-Dancer.md) | Blade Dancer up close | old | `python3` |
| [near-blizzard.webp](../wiki/images/near-blizzard.webp) | [Blizzard](../wiki/Blizzard.md) | Blizzard up close | old | `python3` |
| [near-boar.webp](../wiki/images/near-boar.webp) | [Boar](../wiki/Boar.md) | Boar up close | old | `python3` |
| [near-brine-extractor.webp](../wiki/images/near-brine-extractor.webp) | [Brine-Extractor](../wiki/Brine-Extractor.md) | Brine Extractor up close | old | `python3` |
| [near-bristler.webp](../wiki/images/near-bristler.webp) | [Bristler](../wiki/Bristler.md) | Bristler up close | old | `python3` |
| [near-bulwark.webp](../wiki/images/near-bulwark.webp) | [Bulwark](../wiki/Bulwark.md) | Bulwark up close | old | `python3` |
| [near-bunker-extractor.webp](../wiki/images/near-bunker-extractor.webp) | [Extractor-Bunker](../wiki/Extractor-Bunker.md) | Extractor Bunker up close | old | `python3` |
| [near-carrier-hunter.webp](../wiki/images/near-carrier-hunter.webp) | [Carrier-Hunter](../wiki/Carrier-Hunter.md) | Carrier Hunter up close | old | `python3` |
| [near-casting-pit.webp](../wiki/images/near-casting-pit.webp) | [Casting-Pit](../wiki/Casting-Pit.md) | Casting Pit up close | old | `python3` |
| [near-chameleon.webp](../wiki/images/near-chameleon.webp) | [Chameleon](../wiki/Chameleon.md) | Chameleon up close | old | `python3` |
| [near-clay-guard.webp](../wiki/images/near-clay-guard.webp) | [Clay-Guard](../wiki/Clay-Guard.md) | Clay Guard up close | old | `python3` |
| [near-cloudbreaker.webp](../wiki/images/near-cloudbreaker.webp) | [Cloudbreaker](../wiki/Cloudbreaker.md) | Cloudbreaker up close | old | `python3` |
| [near-codebreaker.webp](../wiki/images/near-codebreaker.webp) | [Codebreaker](../wiki/Codebreaker.md) | Codebreaker up close | old | `python3` |
| [near-coil-crawler.webp](../wiki/images/near-coil-crawler.webp) | [Coil-Crawler](../wiki/Coil-Crawler.md) | Coil Crawler up close | old | `python3` |
| [near-colossus.webp](../wiki/images/near-colossus.webp) | [Colossus](../wiki/Colossus.md) | Colossus up close | old | `python3` |
| [near-comet.webp](../wiki/images/near-comet.webp) | [Comet](../wiki/Comet.md) | Comet up close | old | `python3` |
| [near-conscripts.webp](../wiki/images/near-conscripts.webp) | [Conscripts](../wiki/Conscripts.md) | Conscripts up close | old | `python3` |
| [near-coxswain.webp](../wiki/images/near-coxswain.webp) | [Coxswain](../wiki/Coxswain.md) | Coxswain up close | old | `python3` |
| [near-crawling-bastion.webp](../wiki/images/near-crawling-bastion.webp) | [Crawling-Bastion](../wiki/Crawling-Bastion.md) | Crawling Bastion up close | old | `python3` |
| [near-crossing-rig.webp](../wiki/images/near-crossing-rig.webp) | [Crossing-Rig](../wiki/Crossing-Rig.md) | Crossing Rig up close | old | `python3` |
| [near-crystal-spire.webp](../wiki/images/near-crystal-spire.webp) | [Crystal-Spire](../wiki/Crystal-Spire.md) | Crystal Spire up close | old | `python3` |
| [near-cuirassier.webp](../wiki/images/near-cuirassier.webp) | [Cuirassier](../wiki/Cuirassier.md) | Cuirassier up close | old | `python3` |
| [near-deep-cradle.webp](../wiki/images/near-deep-cradle.webp) | [Deep-Cradle](../wiki/Deep-Cradle.md) | Deep Cradle up close | old | `python3` |
| [near-domna.webp](../wiki/images/near-domna.webp) | [Domna](../wiki/Domna.md) | Domna up close | old | `python3` |
| [near-dovecote.webp](../wiki/images/near-dovecote.webp) | [Dovecote](../wiki/Dovecote.md) | Dovecote up close | old | `python3` |
| [near-dragon-kite.webp](../wiki/images/near-dragon-kite.webp) | [Dragon-Kite](../wiki/Dragon-Kite.md) | Dragon Kite up close | old | `python3` |
| [near-dragon-rain.webp](../wiki/images/near-dragon-rain.webp) | [Dragon-Battery](../wiki/Dragon-Battery.md) | Dragon Battery up close | old | `python3` |
| [near-drawbridge.webp](../wiki/images/near-drawbridge.webp) | [Drawbridge](../wiki/Drawbridge.md) | Drawbridge up close | old | `python3` |
| [near-drill-hall.webp](../wiki/images/near-drill-hall.webp) | [Drill-Hall](../wiki/Drill-Hall.md) | Drill Hall up close | old | `python3` |
| [near-drone-truck.webp](../wiki/images/near-drone-truck.webp) | [Drone-Truck](../wiki/Drone-Truck.md) | Drone Truck up close | old | `python3` |
| [near-dry-dock.webp](../wiki/images/near-dry-dock.webp) | [Dry-Dock](../wiki/Dry-Dock.md) | Dry Dock up close | old | `python3` |
| [near-engineers.webp](../wiki/images/near-engineers.webp) | [Engineers](../wiki/Engineers.md) | Engineers up close | old | `python3` |
| [near-exo-ranger.webp](../wiki/images/near-exo-ranger.webp) | [Exo-Ranger](../wiki/Exo-Ranger.md) | Exo Ranger up close | old | `python3` |
| [near-falcon-loft.webp](../wiki/images/near-falcon-loft.webp) | [Falcon-Loft](../wiki/Falcon-Loft.md) | Falcon Loft up close | old | `python3` |
| [near-falconer.webp](../wiki/images/near-falconer.webp) | [Falconer](../wiki/Falconer.md) | Falconer up close | old | `python3` |
| [near-field-hospital.webp](../wiki/images/near-field-hospital.webp) | [Field-Hospital](../wiki/Field-Hospital.md) | Field Hospital up close | old | `python3` |
| [near-field-turret.webp](../wiki/images/near-field-turret.webp) | [Field-Turret](../wiki/Field-Turret.md) | Field Turret up close | old | `python3` |
| [near-fire-gate.webp](../wiki/images/near-fire-gate.webp) | [Fire-Gate](../wiki/Fire-Gate.md) | Fire Gate up close | old | `python3` |
| [near-firework-battery.webp](../wiki/images/near-firework-battery.webp) | [Firework-Battery](../wiki/Firework-Battery.md) | Firework Battery up close | old | `python3` |
| [near-flak-tower.webp](../wiki/images/near-flak-tower.webp) | [Flak-Tower](../wiki/Flak-Tower.md) | Flak Tower up close | old | `python3` |
| [near-fort-gun.webp](../wiki/images/near-fort-gun.webp) | [Fort-Gun](../wiki/Fort-Gun.md) | Fort Gun up close | old | `python3` |
| [near-foundry.webp](../wiki/images/near-foundry.webp) | [Foundry](../wiki/Foundry.md) | Foundry up close | old | `python3` |
| [near-frost-walker.webp](../wiki/images/near-frost-walker.webp) | [Frost-Walker](../wiki/Frost-Walker.md) | Frost Walker up close | old | `python3` |
| [near-furnace.webp](../wiki/images/near-furnace.webp) | [Furnace](../wiki/Furnace.md) | Furnace up close | old | `python3` |
| [near-fusion-plant.webp](../wiki/images/near-fusion-plant.webp) | [Fusion-Plant](../wiki/Fusion-Plant.md) | Fusion Plant up close | old | `python3` |
| [near-ghost.webp](../wiki/images/near-ghost.webp) | [Ghost-Bomber](../wiki/Ghost-Bomber.md) | Ghost Bomber up close | old | `python3` |
| [near-gold-crawler.webp](../wiki/images/near-gold-crawler.webp) | [Gold-Crawler](../wiki/Gold-Crawler.md) | Gold Crawler up close | old | `python3` |
| [near-gold-refinery.webp](../wiki/images/near-gold-refinery.webp) | [Gold-Refinery](../wiki/Gold-Refinery.md) | Gold Refinery up close | old | `python3` |
| [near-gold-runner.webp](../wiki/images/near-gold-runner.webp) | [Gold-Runner](../wiki/Gold-Runner.md) | Gold Runner up close | old | `python3` |
| [near-gold-smelter.webp](../wiki/images/near-gold-smelter.webp) | [Gold-Smelter](../wiki/Gold-Smelter.md) | Gold Smelter up close | old | `python3` |
| [near-grenadiers.webp](../wiki/images/near-grenadiers.webp) | [Grenadiers](../wiki/Grenadiers.md) | Grenadiers up close | old | `python3` |
| [near-groundswell.webp](../wiki/images/near-groundswell.webp) | [Groundswell](../wiki/Groundswell.md) | Groundswell up close | old | `python3` |
| [near-gull.webp](../wiki/images/near-gull.webp) | [Gull-Drone](../wiki/Gull-Drone.md) | Gull Drone up close | old | `python3` |
| [near-gun-truck.webp](../wiki/images/near-gun-truck.webp) | [Gun-Truck](../wiki/Gun-Truck.md) | Gun Truck up close | old | `python3` |
| [near-hacker.webp](../wiki/images/near-hacker.webp) | [Hacker](../wiki/Hacker.md) | Hacker up close | old | `python3` |
| [near-halberd.webp](../wiki/images/near-halberd.webp) | [Halberd](../wiki/Halberd.md) | Halberd up close | old | `python3` |
| [near-hammerhead.webp](../wiki/images/near-hammerhead.webp) | [Hammerhead](../wiki/Hammerhead.md) | Hammerhead up close | old | `python3` |
| [near-harbour-command.webp](../wiki/images/near-harbour-command.webp) | [Harbour-Command](../wiki/Harbour-Command.md) | Harbour Command up close | old | `python3` |
| [near-harpoon-pier.webp](../wiki/images/near-harpoon-pier.webp) | [Harpoon-Pier](../wiki/Harpoon-Pier.md) | Harpoon Pier up close | old | `python3` |
| [near-haversack.webp](../wiki/images/near-haversack.webp) | [Haversack](../wiki/Haversack.md) | Haversack up close | old | `python3` |
| [near-hearthlight.webp](../wiki/images/near-hearthlight.webp) | [Hearthlight](../wiki/Hearthlight.md) | Hearthlight up close | old | `python3` |
| [near-heat-plant.webp](../wiki/images/near-heat-plant.webp) | [Heat-Plant](../wiki/Heat-Plant.md) | Heat Plant up close | old | `python3` |
| [near-high-dam.webp](../wiki/images/near-high-dam.webp) | [High-Dam-Sluice](../wiki/High-Dam-Sluice.md) | High Dam Sluice up close | old | `python3` |
| [near-hornets.webp](../wiki/images/near-hornets.webp) | [Hornets](../wiki/Hornets.md) | Hornets up close | old | `python3` |
| [near-humpback.webp](../wiki/images/near-humpback.webp) | [Humpback](../wiki/Humpback.md) | Humpback up close | old | `python3` |
| [near-hush.webp](../wiki/images/near-hush.webp) | [Hush](../wiki/Hush.md) | Hush up close | old | `python3` |
| [near-icebreaker.webp](../wiki/images/near-icebreaker.webp) | [Icebreaker](../wiki/Icebreaker.md) | Icebreaker up close | old | `python3` |
| [near-illusionist.webp](../wiki/images/near-illusionist.webp) | [Illusionist](../wiki/Illusionist.md) | Illusionist up close | old | `python3` |
| [near-indus.webp](../wiki/images/near-indus.webp) | [Indus](../wiki/Indus.md) | Indus up close | old | `python3` |
| [near-iron-watch.webp](../wiki/images/near-iron-watch.webp) | [Iron-Watch](../wiki/Iron-Watch.md) | Iron Watch up close | old | `python3` |
| [near-kestrel.webp](../wiki/images/near-kestrel.webp) | [Kestrel](../wiki/Kestrel.md) | Kestrel up close | old | `python3` |
| [near-lammergeier.webp](../wiki/images/near-lammergeier.webp) | [Lammergeier](../wiki/Lammergeier.md) | Lammergeier up close | old | `python3` |
| [near-lamplighter.webp](../wiki/images/near-lamplighter.webp) | [Lamplighter](../wiki/Lamplighter.md) | Lamplighter up close | old | `python3` |
| [near-lenj.webp](../wiki/images/near-lenj.webp) | [Lenj](../wiki/Lenj.md) | Lenj up close | old | `python3` |
| [near-lens-tower.webp](../wiki/images/near-lens-tower.webp) | [Lens-Tower](../wiki/Lens-Tower.md) | Lens Tower up close | old | `python3` |
| [near-lighthouse.webp](../wiki/images/near-lighthouse.webp) | [Lighthouse](../wiki/Lighthouse.md) | Lighthouse up close | old | `python3` |
| [near-lightkeeper.webp](../wiki/images/near-lightkeeper.webp) | [Lightkeeper](../wiki/Lightkeeper.md) | Lightkeeper up close | old | `python3` |
| [near-longhorn.webp](../wiki/images/near-longhorn.webp) | [Longhorn](../wiki/Longhorn.md) | Longhorn up close | old | `python3` |
| [near-longlight.webp](../wiki/images/near-longlight.webp) | [Longlight](../wiki/Longlight.md) | Longlight up close | old | `python3` |
| [near-longshot.webp](../wiki/images/near-longshot.webp) | [Longshot](../wiki/Longshot.md) | Longshot up close | old | `python3` |
| [near-magnet-crane.webp](../wiki/images/near-magnet-crane.webp) | [Magnet-Crane](../wiki/Magnet-Crane.md) | Magnet Crane up close | old | `python3` |
| [near-markhor.webp](../wiki/images/near-markhor.webp) | [Markhor](../wiki/Markhor.md) | Markhor up close | old | `python3` |
| [near-mast.webp](../wiki/images/near-mast.webp) | [Airship-Mast](../wiki/Airship-Mast.md) | Airship Mast up close | old | `python3` |
| [near-mesmer.webp](../wiki/images/near-mesmer.webp) | [Mesmer](../wiki/Mesmer.md) | Mesmer up close | old | `python3` |
| [near-mirror-tank.webp](../wiki/images/near-mirror-tank.webp) | [Mirror-Tank](../wiki/Mirror-Tank.md) | Mirror Tank up close | old | `python3` |
| [near-missile-silo.webp](../wiki/images/near-missile-silo.webp) | [Missile-Silo](../wiki/Missile-Silo.md) | Missile Silo up close | old | `python3` |
| [near-missile-team.webp](../wiki/images/near-missile-team.webp) | [Missile-Team](../wiki/Missile-Team.md) | Missile Team up close | old | `python3` |
| [near-mole.webp](../wiki/images/near-mole.webp) | [Mole](../wiki/Mole.md) | Mole up close | old | `python3` |
| [near-monsoon.webp](../wiki/images/near-monsoon.webp) | [Monsoon-Tower](../wiki/Monsoon-Tower.md) | Monsoon Tower up close | old | `python3` |
| [near-moray.webp](../wiki/images/near-moray.webp) | [Moray](../wiki/Moray.md) | Moray up close | old | `python3` |
| [near-mule.webp](../wiki/images/near-mule.webp) | [Mule](../wiki/Mule.md) | Mule up close | old | `python3` |
| [near-naval-yard.webp](../wiki/images/near-naval-yard.webp) | [Naval-Yard](../wiki/Naval-Yard.md) | Naval Yard up close | old | `python3` |
| [near-night-crane.webp](../wiki/images/near-night-crane.webp) | [Night-Crane](../wiki/Night-Crane.md) | Night Crane up close | old | `python3` |
| [near-night-net.webp](../wiki/images/near-night-net.webp) | [Night-Net](../wiki/Night-Net.md) | Night Net up close | old | `python3` |
| [near-night-owl.webp](../wiki/images/near-night-owl.webp) | [Night-Owl](../wiki/Night-Owl.md) | Night Owl up close | old | `python3` |
| [near-nightjar.webp](../wiki/images/near-nightjar.webp) | [Nightjar](../wiki/Nightjar.md) | Nightjar up close | old | `python3` |
| [near-ninelink.webp](../wiki/images/near-ninelink.webp) | [Ninelink](../wiki/Ninelink.md) | Ninelink up close | old | `python3` |
| [near-noonday.webp](../wiki/images/near-noonday.webp) | [Noonday](../wiki/Noonday.md) | Noonday up close | old | `python3` |
| [near-oil-refinery.webp](../wiki/images/near-oil-refinery.webp) | [Oil-Refinery](../wiki/Oil-Refinery.md) | Oil Refinery up close | old | `python3` |
| [near-oil-rig.webp](../wiki/images/near-oil-rig.webp) | [Oil-Rig](../wiki/Oil-Rig.md) | Oil Rig up close | old | `python3` |
| [near-oil-works.webp](../wiki/images/near-oil-works.webp) | [Oil-Works](../wiki/Oil-Works.md) | Oil Works up close | old | `python3` |
| [near-orbital-hammer.webp](../wiki/images/near-orbital-hammer.webp) | [Orbital-Uplink](../wiki/Orbital-Uplink.md) | Orbital Uplink up close | old | `python3` |
| [near-oxcart.webp](../wiki/images/near-oxcart.webp) | [Oxcart](../wiki/Oxcart.md) | Oxcart up close | old | `python3` |
| [near-panther.webp](../wiki/images/near-panther.webp) | [Panther](../wiki/Panther.md) | Panther up close | old | `python3` |
| [near-pharos.webp](../wiki/images/near-pharos.webp) | [Pharos](../wiki/Pharos.md) | Pharos up close | old | `python3` |
| [near-pike.webp](../wiki/images/near-pike.webp) | [Pike](../wiki/Pike.md) | Pike up close | old | `python3` |
| [near-pillbox.webp](../wiki/images/near-pillbox.webp) | [Pillbox](../wiki/Pillbox.md) | Pillbox up close | old | `python3` |
| [near-pulse-array.webp](../wiki/images/near-pulse-array.webp) | [Pulse-Array](../wiki/Pulse-Array.md) | Pulse Array up close | old | `python3` |
| [near-radar-uplink.webp](../wiki/images/near-radar-uplink.webp) | [Radar-Uplink](../wiki/Radar-Uplink.md) | Radar Uplink up close | old | `python3` |
| [near-radio-mast.webp](../wiki/images/near-radio-mast.webp) | [Radio-Mast](../wiki/Radio-Mast.md) | Radio Mast up close | old | `python3` |
| [near-refractor.webp](../wiki/images/near-refractor.webp) | [Refractor](../wiki/Refractor.md) | Refractor up close | old | `python3` |
| [near-ricochet.webp](../wiki/images/near-ricochet.webp) | [Ricochet](../wiki/Ricochet.md) | Ricochet up close | old | `python3` |
| [near-riflemen.webp](../wiki/images/near-riflemen.webp) | [Riflemen](../wiki/Riflemen.md) | Riflemen up close | old | `python3` |
| [near-rusalka.webp](../wiki/images/near-rusalka.webp) | [Rusalka](../wiki/Rusalka.md) | Rusalka up close | old | `python3` |
| [near-saltkeep.webp](../wiki/images/near-saltkeep.webp) | [Saltkeep](../wiki/Saltkeep.md) | Saltkeep up close | old | `python3` |
| [near-sand-conjurer.webp](../wiki/images/near-sand-conjurer.webp) | [Sand-Conjurer](../wiki/Sand-Conjurer.md) | Sand Conjurer up close | old | `python3` |
| [near-sappers.webp](../wiki/images/near-sappers.webp) | [Sappers](../wiki/Sappers.md) | Sappers up close | old | `python3` |
| [near-sea-tigers.webp](../wiki/images/near-sea-tigers.webp) | [Sea-Tigers](../wiki/Sea-Tigers.md) | Sea Tigers up close | old | `python3` |
| [near-seawall.webp](../wiki/images/near-seawall.webp) | [Seawall](../wiki/Seawall.md) | Seawall up close | old | `python3` |
| [near-sentinel-turret.webp](../wiki/images/near-sentinel-turret.webp) | [Sentinel-Turret](../wiki/Sentinel-Turret.md) | Sentinel Turret up close | old | `python3` |
| [near-shield-bearer.webp](../wiki/images/near-shield-bearer.webp) | [Shield-Bearer](../wiki/Shield-Bearer.md) | Shield Bearer up close | old | `python3` |
| [near-shield-dome.webp](../wiki/images/near-shield-dome.webp) | [Shield-Dome](../wiki/Shield-Dome.md) | Shield Dome up close | old | `python3` |
| [near-shrike.webp](../wiki/images/near-shrike.webp) | [Shrike](../wiki/Shrike.md) | Shrike up close | old | `python3` |
| [near-siege-mortar.webp](../wiki/images/near-siege-mortar.webp) | [Siege-Mortar](../wiki/Siege-Mortar.md) | Siege Mortar up close | old | `python3` |
| [near-simurgh.webp](../wiki/images/near-simurgh.webp) | [Simurgh](../wiki/Simurgh.md) | Simurgh up close | old | `python3` |
| [near-skiff-lancer.webp](../wiki/images/near-skiff-lancer.webp) | [Skiff-Lancer](../wiki/Skiff-Lancer.md) | Skiff Lancer up close | old | `python3` |
| [near-sky-carrier.webp](../wiki/images/near-sky-carrier.webp) | [Sky-Carrier](../wiki/Sky-Carrier.md) | Sky Carrier up close | old | `python3` |
| [near-sky-trooper.webp](../wiki/images/near-sky-trooper.webp) | [Sky-Trooper](../wiki/Sky-Trooper.md) | Sky Trooper up close | old | `python3` |
| [near-skyguard.webp](../wiki/images/near-skyguard.webp) | [Skyguard-Battery](../wiki/Skyguard-Battery.md) | Skyguard Battery up close | old | `python3` |
| [near-solar-ibis.webp](../wiki/images/near-solar-ibis.webp) | [Solar-Ibis](../wiki/Solar-Ibis.md) | Solar Ibis up close | old | `python3` |
| [near-sparrow.webp](../wiki/images/near-sparrow.webp) | [Sparrow-Drone](../wiki/Sparrow-Drone.md) | Sparrow Drone up close | old | `python3` |
| [near-splinter.webp](../wiki/images/near-splinter.webp) | [Splinter](../wiki/Splinter.md) | Splinter up close | old | `python3` |
| [near-static.webp](../wiki/images/near-static.webp) | [Static](../wiki/Static.md) | Static up close | old | `python3` |
| [near-steppe-raider.webp](../wiki/images/near-steppe-raider.webp) | [Steppe-Raider](../wiki/Steppe-Raider.md) | Steppe Raider up close | old | `python3` |
| [near-stoker.webp](../wiki/images/near-stoker.webp) | [Stoker](../wiki/Stoker.md) | Stoker up close | old | `python3` |
| [near-stork.webp](../wiki/images/near-stork.webp) | [Stork](../wiki/Stork.md) | Stork up close | old | `python3` |
| [near-storm-coil.webp](../wiki/images/near-storm-coil.webp) | [Storm-Coil](../wiki/Storm-Coil.md) | Storm Coil up close | old | `python3` |
| [near-storm-glider.webp](../wiki/images/near-storm-glider.webp) | [Storm-Glider](../wiki/Storm-Glider.md) | Storm Glider up close | old | `python3` |
| [near-strider.webp](../wiki/images/near-strider.webp) | [Strider](../wiki/Strider.md) | Strider up close | old | `python3` |
| [near-strike-submarine.webp](../wiki/images/near-strike-submarine.webp) | [Submarine-Pen](../wiki/Submarine-Pen.md) | Submarine Pen up close | old | `python3` |
| [near-summit-guard.webp](../wiki/images/near-summit-guard.webp) | [Summit-Guard](../wiki/Summit-Guard.md) | Summit Guard up close | old | `python3` |
| [near-sun-chariot.webp](../wiki/images/near-sun-chariot.webp) | [Sun-Chariot](../wiki/Sun-Chariot.md) | Sun Chariot up close | old | `python3` |
| [near-sunflower.webp](../wiki/images/near-sunflower.webp) | [Sunflower-Array](../wiki/Sunflower-Array.md) | Sunflower Array up close | old | `python3` |
| [near-swallow.webp](../wiki/images/near-swallow.webp) | [Swallow](../wiki/Swallow.md) | Swallow up close | old | `python3` |
| [near-tech-works.webp](../wiki/images/near-tech-works.webp) | [Tech-Works](../wiki/Tech-Works.md) | Tech Works up close | old | `python3` |
| [near-thousand-wings.webp](../wiki/images/near-thousand-wings.webp) | [Drone-Hive](../wiki/Drone-Hive.md) | Drone Hive up close | old | `python3` |
| [near-thunder-drummer.webp](../wiki/images/near-thunder-drummer.webp) | [Thunder-Drummer](../wiki/Thunder-Drummer.md) | Thunder Drummer up close | old | `python3` |
| [near-thunder-gun.webp](../wiki/images/near-thunder-gun.webp) | [Thunder-Gun](../wiki/Thunder-Gun.md) | Thunder Gun up close | old | `python3` |
| [near-thunderhead.webp](../wiki/images/near-thunderhead.webp) | [Thunderhead](../wiki/Thunderhead.md) | Thunderhead up close | old | `python3` |
| [near-tsar-bomb.webp](../wiki/images/near-tsar-bomb.webp) | [Bomber-Base](../wiki/Bomber-Base.md) | Bomber Base up close | old | `python3` |
| [near-tunnel-gun.webp](../wiki/images/near-tunnel-gun.webp) | [Tunnel-Gun](../wiki/Tunnel-Gun.md) | Tunnel Gun up close | old | `python3` |
| [near-turtle.webp](../wiki/images/near-turtle.webp) | [Turtle](../wiki/Turtle.md) | Turtle up close | old | `python3` |
| [near-understudy.webp](../wiki/images/near-understudy.webp) | [Understudy](../wiki/Understudy.md) | Understudy up close | old | `python3` |
| [near-vanishing-gun.webp](../wiki/images/near-vanishing-gun.webp) | [Vanishing-Gun](../wiki/Vanishing-Gun.md) | Vanishing Gun up close | old | `python3` |
| [near-volt-trooper.webp](../wiki/images/near-volt-trooper.webp) | [Volt-Trooper](../wiki/Volt-Trooper.md) | Volt Trooper up close | old | `python3` |
| [near-wagon-fort.webp](../wiki/images/near-wagon-fort.webp) | [Wagon-Fort](../wiki/Wagon-Fort.md) | Wagon Fort up close | old | `python3` |
| [near-war-hangar.webp](../wiki/images/near-war-hangar.webp) | [War-Hangar](../wiki/War-Hangar.md) | War Hangar up close | old | `python3` |
| [near-wind-rider.webp](../wiki/images/near-wind-rider.webp) | [Wind-Rider](../wiki/Wind-Rider.md) | Wind Rider up close | old | `python3` |
| [near-windmill-coil.webp](../wiki/images/near-windmill-coil.webp) | [Windmill-Coil](../wiki/Windmill-Coil.md) | Windmill Coil up close | old | `python3` |
| [near-winter-tower.webp](../wiki/images/near-winter-tower.webp) | [Winter-Tower](../wiki/Winter-Tower.md) | Winter Tower up close | old | `python3` |
| [near-workshop-walker.webp](../wiki/images/near-workshop-walker.webp) | [Workshop-Walker](../wiki/Workshop-Walker.md) | Workshop Walker up close | old | `python3` |
| [near-zeppelin.webp](../wiki/images/near-zeppelin.webp) | [Iron-Zeppelin](../wiki/Iron-Zeppelin.md) | Iron Zeppelin up close | old | `python3` |
| [battle-arrow.webp](../wiki/images/battle-arrow.webp) | [Arrow](../wiki/Arrow.md) | Arrow in battle | old | `python3` |
| [battle-base-carrier.webp](../wiki/images/battle-base-carrier.webp) | [Base-Carrier](../wiki/Base-Carrier.md) | Base Carrier in battle | old | `python3` |
| [battle-bastion.webp](../wiki/images/battle-bastion.webp) | [Command-Bastion](../wiki/Command-Bastion.md) | Command Bastion in battle | old | `python3` |
| [battle-beeline.webp](../wiki/images/battle-beeline.webp) | [Beeline](../wiki/Beeline.md) | Beeline in battle | old | `python3` |
| [battle-black-ice.webp](../wiki/images/battle-black-ice.webp) | [Black-Ice](../wiki/Black-Ice.md) | Black Ice in battle | old | `python3` |
| [battle-blade-dancer.webp](../wiki/images/battle-blade-dancer.webp) | [Blade-Dancer](../wiki/Blade-Dancer.md) | Blade Dancer in battle | old | `python3` |
| [battle-blizzard.webp](../wiki/images/battle-blizzard.webp) | [Blizzard](../wiki/Blizzard.md) | Blizzard in battle | old | `python3` |
| [battle-boar.webp](../wiki/images/battle-boar.webp) | [Boar](../wiki/Boar.md) | Boar in battle | old | `python3` |
| [battle-bristler.webp](../wiki/images/battle-bristler.webp) | [Bristler](../wiki/Bristler.md) | Bristler in battle | old | `python3` |
| [battle-bulwark.webp](../wiki/images/battle-bulwark.webp) | [Bulwark](../wiki/Bulwark.md) | Bulwark in battle | old | `python3` |
| [battle-carrier-hunter.webp](../wiki/images/battle-carrier-hunter.webp) | [Carrier-Hunter](../wiki/Carrier-Hunter.md) | Carrier Hunter in battle | old | `python3` |
| [battle-chameleon.webp](../wiki/images/battle-chameleon.webp) | [Chameleon](../wiki/Chameleon.md) | Chameleon in battle | old | `python3` |
| [battle-clay-guard.webp](../wiki/images/battle-clay-guard.webp) | [Clay-Guard](../wiki/Clay-Guard.md) | Clay Guard in battle | old | `python3` |
| [battle-cloudbreaker.webp](../wiki/images/battle-cloudbreaker.webp) | [Cloudbreaker](../wiki/Cloudbreaker.md) | Cloudbreaker in battle | old | `python3` |
| [battle-codebreaker.webp](../wiki/images/battle-codebreaker.webp) | [Codebreaker](../wiki/Codebreaker.md) | Codebreaker in battle | old | `python3` |
| [battle-coil-crawler.webp](../wiki/images/battle-coil-crawler.webp) | [Coil-Crawler](../wiki/Coil-Crawler.md) | Coil Crawler in battle | old | `python3` |
| [battle-colossus.webp](../wiki/images/battle-colossus.webp) | [Colossus](../wiki/Colossus.md) | Colossus in battle | old | `python3` |
| [battle-comet.webp](../wiki/images/battle-comet.webp) | [Comet](../wiki/Comet.md) | Comet in battle | old | `python3` |
| [battle-conscripts.webp](../wiki/images/battle-conscripts.webp) | [Conscripts](../wiki/Conscripts.md) | Conscripts in battle | old | `python3` |
| [battle-coxswain.webp](../wiki/images/battle-coxswain.webp) | [Coxswain](../wiki/Coxswain.md) | Coxswain in battle | old | `python3` |
| [battle-crawling-bastion.webp](../wiki/images/battle-crawling-bastion.webp) | [Crawling-Bastion](../wiki/Crawling-Bastion.md) | Crawling Bastion in battle | old | `python3` |
| [battle-crossing-rig.webp](../wiki/images/battle-crossing-rig.webp) | [Crossing-Rig](../wiki/Crossing-Rig.md) | Crossing Rig in battle | old | `python3` |
| [battle-cuirassier.webp](../wiki/images/battle-cuirassier.webp) | [Cuirassier](../wiki/Cuirassier.md) | Cuirassier in battle | old | `python3` |
| [battle-domna.webp](../wiki/images/battle-domna.webp) | [Domna](../wiki/Domna.md) | Domna in battle | old | `python3` |
| [battle-dovecote.webp](../wiki/images/battle-dovecote.webp) | [Dovecote](../wiki/Dovecote.md) | Dovecote in battle | old | `python3` |
| [battle-dragon-kite.webp](../wiki/images/battle-dragon-kite.webp) | [Dragon-Kite](../wiki/Dragon-Kite.md) | Dragon Kite in battle | old | `python3` |
| [battle-drawbridge.webp](../wiki/images/battle-drawbridge.webp) | [Drawbridge](../wiki/Drawbridge.md) | Drawbridge in battle | old | `python3` |
| [battle-drone-truck.webp](../wiki/images/battle-drone-truck.webp) | [Drone-Truck](../wiki/Drone-Truck.md) | Drone Truck in battle | old | `python3` |
| [battle-engineers.webp](../wiki/images/battle-engineers.webp) | [Engineers](../wiki/Engineers.md) | Engineers in battle | old | `python3` |
| [battle-exo-ranger.webp](../wiki/images/battle-exo-ranger.webp) | [Exo-Ranger](../wiki/Exo-Ranger.md) | Exo Ranger in battle | old | `python3` |
| [battle-falcon-loft.webp](../wiki/images/battle-falcon-loft.webp) | [Falcon-Loft](../wiki/Falcon-Loft.md) | Falcon Loft in battle | old | `python3` |
| [battle-falconer.webp](../wiki/images/battle-falconer.webp) | [Falconer](../wiki/Falconer.md) | Falconer in battle | old | `python3` |
| [battle-field-turret.webp](../wiki/images/battle-field-turret.webp) | [Field-Turret](../wiki/Field-Turret.md) | Field Turret in battle | old | `python3` |
| [battle-fire-gate.webp](../wiki/images/battle-fire-gate.webp) | [Fire-Gate](../wiki/Fire-Gate.md) | Fire Gate in battle | old | `python3` |
| [battle-firework-battery.webp](../wiki/images/battle-firework-battery.webp) | [Firework-Battery](../wiki/Firework-Battery.md) | Firework Battery in battle | old | `python3` |
| [battle-flak-tower.webp](../wiki/images/battle-flak-tower.webp) | [Flak-Tower](../wiki/Flak-Tower.md) | Flak Tower in battle | old | `python3` |
| [battle-fort-gun.webp](../wiki/images/battle-fort-gun.webp) | [Fort-Gun](../wiki/Fort-Gun.md) | Fort Gun in battle | old | `python3` |
| [battle-frost-walker.webp](../wiki/images/battle-frost-walker.webp) | [Frost-Walker](../wiki/Frost-Walker.md) | Frost Walker in battle | old | `python3` |
| [battle-furnace.webp](../wiki/images/battle-furnace.webp) | [Furnace](../wiki/Furnace.md) | Furnace in battle | old | `python3` |
| [battle-ghost.webp](../wiki/images/battle-ghost.webp) | [Ghost-Bomber](../wiki/Ghost-Bomber.md) | Ghost Bomber in battle | old | `python3` |
| [battle-gold-crawler.webp](../wiki/images/battle-gold-crawler.webp) | [Gold-Crawler](../wiki/Gold-Crawler.md) | Gold Crawler in battle | old | `python3` |
| [battle-gold-runner.webp](../wiki/images/battle-gold-runner.webp) | [Gold-Runner](../wiki/Gold-Runner.md) | Gold Runner in battle | old | `python3` |
| [battle-grenadiers.webp](../wiki/images/battle-grenadiers.webp) | [Grenadiers](../wiki/Grenadiers.md) | Grenadiers in battle | old | `python3` |
| [battle-groundswell.webp](../wiki/images/battle-groundswell.webp) | [Groundswell](../wiki/Groundswell.md) | Groundswell in battle | old | `python3` |
| [battle-gull.webp](../wiki/images/battle-gull.webp) | [Gull-Drone](../wiki/Gull-Drone.md) | Gull Drone in battle | old | `python3` |
| [battle-gun-truck.webp](../wiki/images/battle-gun-truck.webp) | [Gun-Truck](../wiki/Gun-Truck.md) | Gun Truck in battle | old | `python3` |
| [battle-hacker.webp](../wiki/images/battle-hacker.webp) | [Hacker](../wiki/Hacker.md) | Hacker in battle | old | `python3` |
| [battle-halberd.webp](../wiki/images/battle-halberd.webp) | [Halberd](../wiki/Halberd.md) | Halberd in battle | old | `python3` |
| [battle-hammerhead.webp](../wiki/images/battle-hammerhead.webp) | [Hammerhead](../wiki/Hammerhead.md) | Hammerhead in battle | old | `python3` |
| [battle-harbour-command.webp](../wiki/images/battle-harbour-command.webp) | [Harbour-Command](../wiki/Harbour-Command.md) | Harbour Command in battle | old | `python3` |
| [battle-harpoon-pier.webp](../wiki/images/battle-harpoon-pier.webp) | [Harpoon-Pier](../wiki/Harpoon-Pier.md) | Harpoon Pier in battle | old | `python3` |
| [battle-haversack.webp](../wiki/images/battle-haversack.webp) | [Haversack](../wiki/Haversack.md) | Haversack in battle | old | `python3` |
| [battle-hearthlight.webp](../wiki/images/battle-hearthlight.webp) | [Hearthlight](../wiki/Hearthlight.md) | Hearthlight in battle | old | `python3` |
| [battle-hornets.webp](../wiki/images/battle-hornets.webp) | [Hornets](../wiki/Hornets.md) | Hornets in battle | old | `python3` |
| [battle-humpback.webp](../wiki/images/battle-humpback.webp) | [Humpback](../wiki/Humpback.md) | Humpback in battle | old | `python3` |
| [battle-hush.webp](../wiki/images/battle-hush.webp) | [Hush](../wiki/Hush.md) | Hush in battle | old | `python3` |
| [battle-icebreaker.webp](../wiki/images/battle-icebreaker.webp) | [Icebreaker](../wiki/Icebreaker.md) | Icebreaker in battle | old | `python3` |
| [battle-illusionist.webp](../wiki/images/battle-illusionist.webp) | [Illusionist](../wiki/Illusionist.md) | Illusionist in battle | old | `python3` |
| [battle-indus.webp](../wiki/images/battle-indus.webp) | [Indus](../wiki/Indus.md) | Indus in battle | old | `python3` |
| [battle-iron-watch.webp](../wiki/images/battle-iron-watch.webp) | [Iron-Watch](../wiki/Iron-Watch.md) | Iron Watch in battle | old | `python3` |
| [battle-kestrel.webp](../wiki/images/battle-kestrel.webp) | [Kestrel](../wiki/Kestrel.md) | Kestrel in battle | old | `python3` |
| [battle-lammergeier.webp](../wiki/images/battle-lammergeier.webp) | [Lammergeier](../wiki/Lammergeier.md) | Lammergeier in battle | old | `python3` |
| [battle-lamplighter.webp](../wiki/images/battle-lamplighter.webp) | [Lamplighter](../wiki/Lamplighter.md) | Lamplighter in battle | old | `python3` |
| [battle-lenj.webp](../wiki/images/battle-lenj.webp) | [Lenj](../wiki/Lenj.md) | Lenj in battle | old | `python3` |
| [battle-lens-tower.webp](../wiki/images/battle-lens-tower.webp) | [Lens-Tower](../wiki/Lens-Tower.md) | Lens Tower in battle | old | `python3` |
| [battle-lightkeeper.webp](../wiki/images/battle-lightkeeper.webp) | [Lightkeeper](../wiki/Lightkeeper.md) | Lightkeeper in battle | old | `python3` |
| [battle-longhorn.webp](../wiki/images/battle-longhorn.webp) | [Longhorn](../wiki/Longhorn.md) | Longhorn in battle | old | `python3` |
| [battle-longlight.webp](../wiki/images/battle-longlight.webp) | [Longlight](../wiki/Longlight.md) | Longlight in battle | old | `python3` |
| [battle-longshot.webp](../wiki/images/battle-longshot.webp) | [Longshot](../wiki/Longshot.md) | Longshot in battle | old | `python3` |
| [battle-magnet-crane.webp](../wiki/images/battle-magnet-crane.webp) | [Magnet-Crane](../wiki/Magnet-Crane.md) | Magnet Crane in battle | old | `python3` |
| [battle-markhor.webp](../wiki/images/battle-markhor.webp) | [Markhor](../wiki/Markhor.md) | Markhor in battle | old | `python3` |
| [battle-mesmer.webp](../wiki/images/battle-mesmer.webp) | [Mesmer](../wiki/Mesmer.md) | Mesmer in battle | old | `python3` |
| [battle-mirror-tank.webp](../wiki/images/battle-mirror-tank.webp) | [Mirror-Tank](../wiki/Mirror-Tank.md) | Mirror Tank in battle | old | `python3` |
| [battle-missile-team.webp](../wiki/images/battle-missile-team.webp) | [Missile-Team](../wiki/Missile-Team.md) | Missile Team in battle | old | `python3` |
| [battle-mole.webp](../wiki/images/battle-mole.webp) | [Mole](../wiki/Mole.md) | Mole in battle | old | `python3` |
| [battle-moray.webp](../wiki/images/battle-moray.webp) | [Moray](../wiki/Moray.md) | Moray in battle | old | `python3` |
| [battle-mule.webp](../wiki/images/battle-mule.webp) | [Mule](../wiki/Mule.md) | Mule in battle | old | `python3` |
| [battle-night-crane.webp](../wiki/images/battle-night-crane.webp) | [Night-Crane](../wiki/Night-Crane.md) | Night Crane in battle | old | `python3` |
| [battle-night-net.webp](../wiki/images/battle-night-net.webp) | [Night-Net](../wiki/Night-Net.md) | Night Net in battle | old | `python3` |
| [battle-night-owl.webp](../wiki/images/battle-night-owl.webp) | [Night-Owl](../wiki/Night-Owl.md) | Night Owl in battle | old | `python3` |
| [battle-nightjar.webp](../wiki/images/battle-nightjar.webp) | [Nightjar](../wiki/Nightjar.md) | Nightjar in battle | old | `python3` |
| [battle-ninelink.webp](../wiki/images/battle-ninelink.webp) | [Ninelink](../wiki/Ninelink.md) | Ninelink in battle | old | `python3` |
| [battle-noonday.webp](../wiki/images/battle-noonday.webp) | [Noonday](../wiki/Noonday.md) | Noonday in battle | old | `python3` |
| [battle-oxcart.webp](../wiki/images/battle-oxcart.webp) | [Oxcart](../wiki/Oxcart.md) | Oxcart in battle | old | `python3` |
| [battle-panther.webp](../wiki/images/battle-panther.webp) | [Panther](../wiki/Panther.md) | Panther in battle | old | `python3` |
| [battle-pharos.webp](../wiki/images/battle-pharos.webp) | [Pharos](../wiki/Pharos.md) | Pharos in battle | old | `python3` |
| [battle-pike.webp](../wiki/images/battle-pike.webp) | [Pike](../wiki/Pike.md) | Pike in battle | old | `python3` |
| [battle-pillbox.webp](../wiki/images/battle-pillbox.webp) | [Pillbox](../wiki/Pillbox.md) | Pillbox in battle | old | `python3` |
| [battle-pulse-array.webp](../wiki/images/battle-pulse-array.webp) | [Pulse-Array](../wiki/Pulse-Array.md) | Pulse Array in battle | old | `python3` |
| [battle-refractor.webp](../wiki/images/battle-refractor.webp) | [Refractor](../wiki/Refractor.md) | Refractor in battle | old | `python3` |
| [battle-ricochet.webp](../wiki/images/battle-ricochet.webp) | [Ricochet](../wiki/Ricochet.md) | Ricochet in battle | old | `python3` |
| [battle-riflemen.webp](../wiki/images/battle-riflemen.webp) | [Riflemen](../wiki/Riflemen.md) | Riflemen in battle | old | `python3` |
| [battle-rusalka.webp](../wiki/images/battle-rusalka.webp) | [Rusalka](../wiki/Rusalka.md) | Rusalka in battle | old | `python3` |
| [battle-saltkeep.webp](../wiki/images/battle-saltkeep.webp) | [Saltkeep](../wiki/Saltkeep.md) | Saltkeep in battle | old | `python3` |
| [battle-sand-conjurer.webp](../wiki/images/battle-sand-conjurer.webp) | [Sand-Conjurer](../wiki/Sand-Conjurer.md) | Sand Conjurer in battle | old | `python3` |
| [battle-sappers.webp](../wiki/images/battle-sappers.webp) | [Sappers](../wiki/Sappers.md) | Sappers in battle | old | `python3` |
| [battle-sea-tigers.webp](../wiki/images/battle-sea-tigers.webp) | [Sea-Tigers](../wiki/Sea-Tigers.md) | Sea Tigers in battle | old | `python3` |
| [battle-seawall.webp](../wiki/images/battle-seawall.webp) | [Seawall](../wiki/Seawall.md) | Seawall in battle | old | `python3` |
| [battle-sentinel-turret.webp](../wiki/images/battle-sentinel-turret.webp) | [Sentinel-Turret](../wiki/Sentinel-Turret.md) | Sentinel Turret in battle | old | `python3` |
| [battle-shield-bearer.webp](../wiki/images/battle-shield-bearer.webp) | [Shield-Bearer](../wiki/Shield-Bearer.md) | Shield Bearer in battle | old | `python3` |
| [battle-shrike.webp](../wiki/images/battle-shrike.webp) | [Shrike](../wiki/Shrike.md) | Shrike in battle | old | `python3` |
| [battle-siege-mortar.webp](../wiki/images/battle-siege-mortar.webp) | [Siege-Mortar](../wiki/Siege-Mortar.md) | Siege Mortar in battle | old | `python3` |
| [battle-simurgh.webp](../wiki/images/battle-simurgh.webp) | [Simurgh](../wiki/Simurgh.md) | Simurgh in battle | old | `python3` |
| [battle-skiff-lancer.webp](../wiki/images/battle-skiff-lancer.webp) | [Skiff-Lancer](../wiki/Skiff-Lancer.md) | Skiff Lancer in battle | old | `python3` |
| [battle-sky-carrier.webp](../wiki/images/battle-sky-carrier.webp) | [Sky-Carrier](../wiki/Sky-Carrier.md) | Sky Carrier in battle | old | `python3` |
| [battle-sky-trooper.webp](../wiki/images/battle-sky-trooper.webp) | [Sky-Trooper](../wiki/Sky-Trooper.md) | Sky Trooper in battle | old | `python3` |
| [battle-skyguard.webp](../wiki/images/battle-skyguard.webp) | [Skyguard-Battery](../wiki/Skyguard-Battery.md) | Skyguard Battery in battle | old | `python3` |
| [battle-solar-ibis.webp](../wiki/images/battle-solar-ibis.webp) | [Solar-Ibis](../wiki/Solar-Ibis.md) | Solar Ibis in battle | old | `python3` |
| [battle-sparrow.webp](../wiki/images/battle-sparrow.webp) | [Sparrow-Drone](../wiki/Sparrow-Drone.md) | Sparrow Drone in battle | old | `python3` |
| [battle-splinter.webp](../wiki/images/battle-splinter.webp) | [Splinter](../wiki/Splinter.md) | Splinter in battle | old | `python3` |
| [battle-static.webp](../wiki/images/battle-static.webp) | [Static](../wiki/Static.md) | Static in battle | old | `python3` |
| [battle-steppe-raider.webp](../wiki/images/battle-steppe-raider.webp) | [Steppe-Raider](../wiki/Steppe-Raider.md) | Steppe Raider in battle | old | `python3` |
| [battle-stoker.webp](../wiki/images/battle-stoker.webp) | [Stoker](../wiki/Stoker.md) | Stoker in battle | old | `python3` |
| [battle-stork.webp](../wiki/images/battle-stork.webp) | [Stork](../wiki/Stork.md) | Stork in battle | old | `python3` |
| [battle-storm-coil.webp](../wiki/images/battle-storm-coil.webp) | [Storm-Coil](../wiki/Storm-Coil.md) | Storm Coil in battle | old | `python3` |
| [battle-storm-glider.webp](../wiki/images/battle-storm-glider.webp) | [Storm-Glider](../wiki/Storm-Glider.md) | Storm Glider in battle | old | `python3` |
| [battle-strider.webp](../wiki/images/battle-strider.webp) | [Strider](../wiki/Strider.md) | Strider in battle | old | `python3` |
| [battle-summit-guard.webp](../wiki/images/battle-summit-guard.webp) | [Summit-Guard](../wiki/Summit-Guard.md) | Summit Guard in battle | old | `python3` |
| [battle-sun-chariot.webp](../wiki/images/battle-sun-chariot.webp) | [Sun-Chariot](../wiki/Sun-Chariot.md) | Sun Chariot in battle | old | `python3` |
| [battle-swallow.webp](../wiki/images/battle-swallow.webp) | [Swallow](../wiki/Swallow.md) | Swallow in battle | old | `python3` |
| [battle-thunder-drummer.webp](../wiki/images/battle-thunder-drummer.webp) | [Thunder-Drummer](../wiki/Thunder-Drummer.md) | Thunder Drummer in battle | old | `python3` |
| [battle-thunderhead.webp](../wiki/images/battle-thunderhead.webp) | [Thunderhead](../wiki/Thunderhead.md) | Thunderhead in battle | old | `python3` |
| [battle-tunnel-gun.webp](../wiki/images/battle-tunnel-gun.webp) | [Tunnel-Gun](../wiki/Tunnel-Gun.md) | Tunnel Gun in battle | old | `python3` |
| [battle-turtle.webp](../wiki/images/battle-turtle.webp) | [Turtle](../wiki/Turtle.md) | Turtle in battle | old | `python3` |
| [battle-understudy.webp](../wiki/images/battle-understudy.webp) | [Understudy](../wiki/Understudy.md) | Understudy in battle | old | `python3` |
| [battle-vanishing-gun.webp](../wiki/images/battle-vanishing-gun.webp) | [Vanishing-Gun](../wiki/Vanishing-Gun.md) | Vanishing Gun in battle | old | `python3` |
| [battle-volt-trooper.webp](../wiki/images/battle-volt-trooper.webp) | [Volt-Trooper](../wiki/Volt-Trooper.md) | Volt Trooper in battle | old | `python3` |
| [battle-wagon-fort.webp](../wiki/images/battle-wagon-fort.webp) | [Wagon-Fort](../wiki/Wagon-Fort.md) | Wagon Fort in battle | old | `python3` |
| [battle-wind-rider.webp](../wiki/images/battle-wind-rider.webp) | [Wind-Rider](../wiki/Wind-Rider.md) | Wind Rider in battle | old | `python3` |
| [battle-windmill-coil.webp](../wiki/images/battle-windmill-coil.webp) | [Windmill-Coil](../wiki/Windmill-Coil.md) | Windmill Coil in battle | old | `python3` |
| [battle-winter-tower.webp](../wiki/images/battle-winter-tower.webp) | [Winter-Tower](../wiki/Winter-Tower.md) | Winter Tower in battle | old | `python3` |
| [battle-workshop-walker.webp](../wiki/images/battle-workshop-walker.webp) | [Workshop-Walker](../wiki/Workshop-Walker.md) | Workshop Walker in battle | old | `python3` |
| [battle-zeppelin.webp](../wiki/images/battle-zeppelin.webp) | [Iron-Zeppelin](../wiki/Iron-Zeppelin.md) | Iron Zeppelin in battle | old | `python3` |
| [coast-coral-high.webp](../wiki/images/coast-coral-high.webp) | [Coral-Isles](../wiki/Coral-Isles.md) | Coral Isles at high water | today | `python3` |
| [coast-coral-low.webp](../wiki/images/coast-coral-low.webp) | [Coasts](../wiki/Coasts.md) and 1 more | Coral Isles at low water | today | `python3` |
| [coast-ember-high.webp](../wiki/images/coast-ember-high.webp) | [Ember-Island](../wiki/Ember-Island.md) | Ember Island at high water | today | `python3` |
| [coast-ember-low.webp](../wiki/images/coast-ember-low.webp) | [Coasts](../wiki/Coasts.md) and 1 more | Ember Island at low water | today | `python3` |
| [coast-estuary-high.webp](../wiki/images/coast-estuary-high.webp) | [Amber-Estuary](../wiki/Amber-Estuary.md) | Amber Estuary at high water | today | `python3` |
| [coast-estuary-low.webp](../wiki/images/coast-estuary-low.webp) | [Amber-Estuary](../wiki/Amber-Estuary.md) and 1 more | Amber Estuary at low water | today | `python3` |
| [coast-fjords-high.webp](../wiki/images/coast-fjords-high.webp) | [Northern-Fjords](../wiki/Northern-Fjords.md) | Northern Fjords at high water | today | `python3` |
| [coast-fjords-low.webp](../wiki/images/coast-fjords-low.webp) | [Coasts](../wiki/Coasts.md) and 1 more | Northern Fjords at low water | today | `python3` |
| [coast-great-delta-high.webp](../wiki/images/coast-great-delta-high.webp) | [Great-Delta](../wiki/Great-Delta.md) | Great Delta at high water | today | `python3` |
| [coast-great-delta-low.webp](../wiki/images/coast-great-delta-low.webp) | [Coasts](../wiki/Coasts.md) and 1 more | Great Delta at low water | today | `python3` |
| [coast-salt-coast-high.webp](../wiki/images/coast-salt-coast-high.webp) | [Salt-Coast](../wiki/Salt-Coast.md) | Salt Coast at high water | today | `python3` |
| [coast-salt-coast-low.webp](../wiki/images/coast-salt-coast-low.webp) | [Coasts](../wiki/Coasts.md) and 1 more | Salt Coast at low water | today | `python3` |
| [coast-storm-coast-high.webp](../wiki/images/coast-storm-coast-high.webp) | [Storm-Coast](../wiki/Storm-Coast.md) | Storm Coast at high water | today | `python3` |
| [coast-storm-coast-low.webp](../wiki/images/coast-storm-coast-low.webp) | [Coasts](../wiki/Coasts.md) and 1 more | Storm Coast at low water | today | `python3` |
| [coast-sunken-high.webp](../wiki/images/coast-sunken-high.webp) | [Sunken-Harbour](../wiki/Sunken-Harbour.md) | Sunken Harbour at high water | today | `python3` |
| [coast-sunken-low.webp](../wiki/images/coast-sunken-low.webp) | [Coasts](../wiki/Coasts.md) and 1 more | Sunken Harbour at low water | today | `python3` |
| [strike-ash-storm.webp](../wiki/images/strike-ash-storm.webp) | [Ash-Mast](../wiki/Ash-Mast.md) and 1 more | Ash Mast at work | old | `python3` |
| [strike-dragon-rain.webp](../wiki/images/strike-dragon-rain.webp) | [Big-weapons](../wiki/Big-weapons.md) and 1 more | Sixty rockets | old | `python3` |
| [strike-high-dam.webp](../wiki/images/strike-high-dam.webp) | [Big-weapons](../wiki/Big-weapons.md) and 1 more | A wall of water crosses the low ground | old | `python3` |
| [strike-missile-silo.webp](../wiki/images/strike-missile-silo.webp) | [Big-weapons](../wiki/Big-weapons.md) and 1 more | The nuclear missile lands on a base | old | `python3` |
| [strike-monsoon.webp](../wiki/images/strike-monsoon.webp) | [Big-weapons](../wiki/Big-weapons.md) and 1 more | Lightning over one spot | old | `python3` |
| [strike-orbital-hammer.webp](../wiki/images/strike-orbital-hammer.webp) | [Big-weapons](../wiki/Big-weapons.md) and 1 more | Ten glowing rods come down in a line | old | `python3` |
| [strike-strike-submarine.webp](../wiki/images/strike-strike-submarine.webp) | [Big-weapons](../wiki/Big-weapons.md) and 1 more | Three smaller explosions, one after another | old | `python3` |
| [strike-sunflower.webp](../wiki/images/strike-sunflower.webp) | [Big-weapons](../wiki/Big-weapons.md) and 1 more | All that sunlight on one spot | old | `python3` |
| [strike-thousand-wings.webp](../wiki/images/strike-thousand-wings.webp) | [Big-weapons](../wiki/Big-weapons.md) and 1 more | A swarm of small drones | old | `python3` |
| [strike-thunder-gun.webp](../wiki/images/strike-thunder-gun.webp) | [Big-weapons](../wiki/Big-weapons.md) and 1 more | A shell from the Thunder Gun | old | `python3` |
| [strike-tsar-bomb.webp](../wiki/images/strike-tsar-bomb.webp) | [Big-weapons](../wiki/Big-weapons.md) and 1 more | One aircraft with one bomb | old | `python3` |
| [giant-domna.webp](../wiki/images/giant-domna.webp) | [Giants](../wiki/Giants.md) | Domna wakes up | old | `python3` |
| [giant-longlight.webp](../wiki/images/giant-longlight.webp) | [Giants](../wiki/Giants.md) | Longlight gets up out of its dock | old | `python3` |
| [scene-powers.webp](../wiki/images/scene-powers.webp) | [Powers](../wiki/Powers.md) | Smoke in front of the turrets, and a repair drop behind it | old | `python3` |
| [far-armies.jpg](../design/shots/far-armies.jpg) | [far-friends](far-friends.md) | Who comes late chooses an army | today | no row |
| [far-knock.jpg](../design/shots/far-knock.jpg) | [far-friends](far-friends.md) | Somebody knocks | today | no row |
| [far-table.jpg](../design/shots/far-table.jpg) | [far-friends](far-friends.md) | The code at the table, and who may join | today | no row |
| [before.jpg](night-and-colour/before.jpg) | [night-and-colour](night-and-colour.md) | Morning, noon, evening, night, storm and storm at night, before | today | no row |
| [hours.jpg](night-and-colour/hours.jpg) | [night-and-colour](night-and-colour.md) | Eight steps on the Salt Coast | today | no row |
| [night.jpg](night-and-colour/night.jpg) | [night-and-colour](night-and-colour.md) | Four nights, before on the left and now on the right | today | no row |
| [now.jpg](night-and-colour/now.jpg) | [night-and-colour](night-and-colour.md) | The same moment, now | today | no row |
| [battle.jpg](pages-two/battle.jpg) | [pages-two](pages-two.md) | Before and now | today | no row |
| [conquest.jpg](pages-two/conquest.jpg) | [pages-two](pages-two.md) | Before and now | today | no row |
| [loading.jpg](pages-two/loading.jpg) | [pages-two](pages-two.md) | Before and now | today | no row |
| [menus.jpg](pages-two/menus.jpg) | [pages-two](pages-two.md) | Before and now | today | no row |
| [today-home.jpg](skirmish/today-home.jpg) | [skirmish](next/skirmish.md) | The home page today | today | no row |
| [today-setup.jpg](skirmish/today-setup.jpg) | [skirmish](next/skirmish.md) | The set-up page today: one against one, and four against four | today | no row |
