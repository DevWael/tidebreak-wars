# The faces of the commanders

The ten commanders of the enemy and the two machines of the missions have a portrait of their own. All of them are made by us, by code: no picture from outside, no picture generator, and nobody who looks like a real person. [Respect](countries.md#respect) holds for each of them: they are people whom one would like to meet.

![All ten](faces/commanders.jpg)

## Who they are

| Country | Name | In the face | What belongs only to this person | Behind |
| --- | --- | --- | --- | --- |
| United States | Loretta Tarbrook | Warm, nearly 60, has seen everything | A headset that she mended with tape | A carrier in the first sun |
| France | Solène Courvallon | Cool, one eyebrow higher than the other | The pencil behind her ear: she draws each coast | White cliffs in the evening |
| Germany | Henning Brinkwerth | Exact, and secretly kind | A folding rule and a pencil in the pocket | The hall where his tanks are repaired |
| Pakistan | Sarmad Tanoli | Patient, the oldest | A piece of salt from the mine of his grandfather | Salt mountains under the monsoon |
| Ukraine | Nazar Stepovenko | Under 30, wind in his hair | A radio that he repaired himself | Sunflowers and a windmill |
| Russia | Gleb Zalivnov | Heavy, says little | The scarf from his sister | Firs, ice and snow |
| China | Qiao Ruolan | Calm, three moves ahead | The shears for her plum trees, and a pin of jade | Her shipyard in the mist |
| Egypt | Hatem Elgisrawy | Round, loud, glad about everybody | A hard hat with wet paint, and paint on his cheek | A bridge over the river |
| North Korea | Ryu Hae-sol | Young, awake, sees everything | The whistle for her boats | The sea at four in the morning |
| Iran | Golnar Karvandi | Clever, has a riddle ready | A feather of a white pigeon | Mountains, and birds that come home |
| | Station Nine | Old and polite | What has grown on it since 1961 | The hall under the sea |
| | Station Ten | Young and eager | The ribbon of its parcel | The morning when it was opened |

The people of the missions are Loretta, Hatem, Gleb and Henning and the two machines, so everybody who speaks there has a face now.

The four of the village in [Station Twelve](station-twelve.md) are no commanders and have no country: Teta Anisa, her sister Karima, Rayes Awadein and Sesame. They are made the same way, in `tools/faces/village.py`. Awadein's mouth is under his moustache, so one hardly sees him talk.

## Where they are seen

| Place | What it shows |
| --- | --- |
| Loading screen, one enemy | A poster above the card of the enemy, with the name (`game/CommanderPoster.cs`) |
| Loading screen, more teams | A small face for each enemy. With the largest letters and more than four teams it takes the place of the flag |
| The card of who speaks, in a match and in a mission | The face, and it moves its mouth while the voice is heard |
| The last word on the result | A small face beside one line, that is glad or beaten |
| The briefing of a mission, the keys of the allies | A small face |

**They live a little.** `game/FaceArt.cs` lets them breathe and blink, move the mouth while they speak, and change to glad or beaten. The mood of a line comes from its event (defeat is beaten, victory is glad), in a mission from the note for the speaker in its file ("warm, laughing"). A commander begins calm, and the face follows the words. Each of the three faces has its own open mouth and closed eyes. The screens of the machines are drawn by the game on their picture, so they never rest. All of it is only drawing: rules, saves and fingerprints know nothing of it.

## How they are made

`tools/faces` makes them with Blender (Cycles) as a module of Python. It is only for whoever changes one.

| File | What it does |
| --- | --- |
| `sculpt.py` | Words for sculpting: forms that melt into each other like clay |
| `head.py` | One head for everybody with 48 knobs, for its shape and for what the face does |
| `hair.py`, `cloth.py` | Hair, brows, beards and lashes that grow on it; uniforms, collars, scarves, caps |
| `people.py`, `machines.py` | The ten people and the two machines: the knobs, and what they wear |
| `places.py` | What lies behind them |
| `stage.py`, `bust.py` | Materials, eyes, lamps, camera. The rim light is blue for NATO and red for the Soviet Union |
| `paint.py` | Turns the render into a painting: strokes that follow the forms |
| `make.py` | The program: see its first lines |

    /opt/blender/bin/python tools/faces/make.py --look russia          half a minute, to look at
    /opt/blender/bin/python tools/faces/make.py russia                 all moods in full quality, about five minutes
    /opt/blender/bin/python tools/faces/make.py --pack                 into the game, then: godot --headless --path game --import

The calm picture is whole (640 x 800). Of the moods, the open mouth and the closed eyes only the part that changes is kept, with soft edges, and `game/FaceMap.cs` says where it belongs.

## What was decided

| Question | Answer | Why |
| --- | --- | --- |
| Which style? | Sculpted busts, a little larger than life, with a painted finish | Half real faces look dead. Paint takes away what is false in a render and fits the box of a strategy game |
| How do ten in a row not look like passports? | Each holds shoulders and head in an own way, and the skulls, brows and noses differ, not only the hair | The first version had four women who were nearly one |
| Whom do they look at? | The player, always | That made more of a difference than anything else |
| Do they wear medals? | No. Three plain stars on each shoulder, for all ten | No real medals and no party signs |
| Does Golnar cover her hair? | A loose shawl in her own way, with hair to be seen | Many women in Iran wear it like that. It is also the scarf of somebody who stands in the wind with her birds |
| Does the head move with the mood? | Yes: up when glad, down when beaten | On a card of 100 pixels one sees the head before the mouth |
