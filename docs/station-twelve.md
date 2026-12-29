# Station Twelve: the fourth campaign

Five missions on an Egyptian shore, and the shore itself as a map for two to four. This page tells the story, why each mission is as it is, what was measured, and what is not proven. How a mission is written stands in [missions.md](missions.md).

![Sunken Harbour at the lowest water](pictures/station-twelve-low-water.jpg)

## The story

The sea goes out further than ever, and under it lies a town, and at its end stands a door. Everybody knows at once what is behind it: **Station Twelve**, a terrible weapon. **Golnar Karvandi** from Iran knows it, exquisitely politely. Both Head Offices know it. Only **Teta Anisa**, who is 82 and lives beside the beach, says from the first day what it is. "Glasses." Nobody listens.

You lead Egypt. **Rayes Awadein**, the fisherman, explains the sea to you, and is right whenever he talks long enough. **Sesame** sells tea to both armies. When Golnar stands before the door and calls "Open, Sesame!", he puts his tray down and says: "Yes? Open what? I only do the tea."

You reserve places with chairs. You steal her door handle at night, while she steals yours. You walk past her guns behind a tea tray. An island comes on six legs, and Anisa tells it to sit: up there lives her sister **Karima**, who left sixty-four years ago, with the whole island, because six of the glasses were hers. And when the door is open at last, nobody will go in first, because the guest goes first, and the elder.

Behind it is a café. On its wall stand names, two by two: everybody who ever came here to fight. The last two came in 1962, one engineer of each union. They wrote under it: "Station Twelve. Not needed." And they borrowed twelve glasses, until tomorrow.

You bring the glasses home before the sea. One goes back. "Whoever still has a glass of yours has to come back." And whoever drank, washes up.

The first campaign is about somebody old who may stop, the second about somebody young, the third about a light that is left on. This one is about people who came to fight, and were asked to sit down. Nobody is the villain.

## The five missions

| | The one idea | Why it is fun | The surprise in the middle |
| --- | --- | --- | --- |
| 1. This Seat Is Taken | Where your chair stands, that is yours. The floor of the sea, and a clock | A parasol in your colour pops open, and everybody understands | Grandma has brought her own chair, and must be home before the sea |
| 2. Hush! | A village that must not wake up. Shots near it light a window, and the fifth ends it | You go the long way round, on tiptoe, with tanks | She has robbed you while you robbed her. And Grandma was awake the whole time |
| 3. Tea Break | Where Sesame pours nobody shoots, and nobody can order him: he goes where people stand still | You drive past the guns behind an umbrella | She orders twenty-five glasses at your own gate, and her army stands there, and you may not even hit it |
| 4. Sit! | You cannot shoot your way out of a family matter | An island with curtains | It sits when she says so |
| 5. After You | The last way over the sea floor, with something that breaks | Twelve of twelve, and every blow costs one | Nobody will go through the door |

Missions 3 and 4 have a base, the others have none. Mission 2 is at night, 4 and 5 at dusk. In mission 4 Golnar is an ally with a base of her own.

## What was decided, and why

| Question | Answer | Why |
| --- | --- | --- |
| Why Egypt again? | The shore is Egyptian, and so are the four people who own the story | They are at home. The armies are the guests |
| Is it a real place? | No. No place, wreck, building or person is meant, and nothing in the door is old or valuable. It is a café | Respect. And it is funnier |
| Which came first? | The Arabic. The English was written anew from the moment, not from the words | "افتح يا سمسم" needs a man called Sesame in both, but a good cabinet is only holy in one |
| Is a chair lost when I leave? | No. It stays until the others stand there without you | The first thing that everybody tries is right |
| What does the village hear? | Every shot that is fired or falls within 130 m of its middle, of both sides. 60 light a window on Easy, 30 on Admiral | One can see the rule: a window |
| Can Sesame be shot? | No, and nobody beside him either, of whatever side, within 52 m | He would be the only victim of the campaign |
| What if he goes somewhere else? | A minute after you stand at the mark he comes to you | Waiting is a joke once |
| Must I follow the tray? | No. Who takes East Watch by force is in it too | Whoever finds a way of his own is right |
| Can the island be destroyed? | Its guns can. It never breaks up, and never goes ashore to trample a base: it turns round on the flats | The story needs it at the second low water, on every level |
| Can the glasses be lost? | Every twelfth of the cart's health is a glass. Two always stay whole. Only the sea can take them all | One shell must not end a campaign two minutes before its last word |
| What if some are broken? | "What is broken is broken. This one goes back" | She has a sentence for everything |

## The map

**Sunken Harbour** is made by `tools/maps/sunken.py`: 1600 x 1280 m, four bases, two on each arm of limestone. In low water tanks cross the bay between the old walls. In high water only the coast road through the fishing village joins the two sides. The stones of the old town close the ground for tanks and ships ("ruin" in `ground.csv`). There are two small forts, West Watch and East Watch.

## The code

| | |
| --- | --- |
| `src/Rules/Match.Missions.Village.cs` | Chairs, the quiet village, the tea, the glasses, the island that sits down |
| `game/Battle.Village.cs` | How all that looks: carts, tables with parasols, the door, the dark windows, and the way down at the end |
| `game/StoryThings.cs` | The four people: they have faces like commanders, and no country |
| `tools/models/sunken.py`, `tea.py` | The stones and the carts. `tools/faces/village.py`: the four faces |

New in the files of missions: things `chair` and `door`; `quiet` (a place, `shots` for each window, how many `windows`); `truce` (`who`, `reach`, `until`); `isle` (`at`, `harm`, `money`) with the place `isle` for the foot of its ramp; the task `Serves`; the deeds `sits` and `dive`; `model` for how a group looks; in goals `counts` with `of` and `need`; in questions `isle`, and `counts` for `Chairs`, `Windows` and `Glasses`.
