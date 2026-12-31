# Soldiers

Everybody who walks: 27 kinds, from the riflemen to the guards of clay. They are made with Blender like the buildings ([models.md](models.md)), but they have bones, and they move like people. Nothing here changes a rule: a squad is one unit, and what each man of it does is only for the eye.

## What a player should see

1. **What he does, at once.** A fat white tube is a missile, a red pointed rocket is a rocket, a case and a bright vest is an engineer, a dish or a loop of brass is somebody who listens, a tall shield is a wall that walks.
2. **Which union.** NATO: white plates, dark glass, blue light, short smooth weapons. Soviet Union: long coats, leather, brass, wood and warm steel, round helmets. The four kinds that all Soviet countries share keep half of their khaki under the coat of the country, or a Russian in snow colours would look like NATO.
3. **Whose he is.** The colour of the side lies on the helmet, the shoulders and the back: that is what one sees from 205 m.
4. **Heads, hands and weapons are a little too large,** and all soldiers are drawn 1.65 to 2.6 times larger than life, much as before.

## Files

| File | What it has |
| --- | --- |
| `tools/soldiers/rig.py` | The 24 bones, and how a pose is put together: feet and hands are given, knees and elbows follow |
| `tools/soldiers/moves.py` | Every movement of every style, worked out in Python. Writes `game/assets/units/moves/STYLE.bin` |
| `tools/soldiers/body.py`, `gear.py`, `paint.py` | Bodies, heads, cloth with folds, boots; weapons and packs; cloth, leather, brass, skin |
| `tools/soldiers/nato.py`, `soviet.py`, `countries.py` | The soldiers themselves, one function each |
| `tools/soldiers/recruit.py` | Makes them: shape, bake, paint, bones |
| `tools/soldiers/look.py` | Shows them in seconds, in any moment of any movement, without the game |
| `game/SoldierMoves.cs` | Reads a style. The same numbers tell where a barrel ends and where a pack sits |
| `game/UnitModels.Soldiers.cs` | What each man does now |
| `game/Battle.Soldiers.cs` | What the squad does: it works, swims, flies, lies low, uses its ability, has won |
| `game/soldier.gdshader` | Bends the body and paints it |

```sh
python3 tools/soldiers/moves.py [STYLE ...]                                        # a second for each style
/opt/blender/bin/python tools/soldiers/recruit.py --quick --out=/tmp/q riflemen    # a rough one, 40 seconds
/opt/blender/bin/python tools/soldiers/look.py /tmp/q out.png riflemen:rifle/run/0.3 riflemen:rifle/kneel/0
/opt/blender/bin/python tools/soldiers/recruit.py riflemen                         # the finished one, one to three minutes
MODELS=riflemen tools/portraits.sh                                                 # its picture
```

How they came to look as they do from near and from above, and what judges said: [men-near.md](men-near.md).

A new soldier needs:

1. A function in `nato.py`, `soviet.py` or `countries.py`, and its name in the list `MEN` at the end of that file.
2. A line in `Models` of `game/UnitModels.cs`: `Soldier(...)` or `Warrior(...)` with its style.
3. That name as `model` in its row of `data/game/units.csv`.
4. A portrait.

A new way to hold something needs a class in `moves.py` and its name in `STYLES` there. Afterwards run `$GODOT --headless --path game --import` once.

**From the normal height** the shader makes a man a little stouter (up to 4.5 cm on each side of the model) and his colours stronger. Without this the new, slimmer bodies were harder to see than the old blocks.

## How they move

**A style is what the hands do:** rifle, old (the long rifle with a drum), long (the sniper), launcher, rocket, tool, sneak (the spies), pad, staff, disc, fan, gloves, lance, drill, exo, sword, shield, rider, drums, bird, clay. Each has 20 to 24 movements: standing in three ways (he breathes, looks around, puts his helmet right), walk, run, ahead with the weapon at the shoulder, aim and fire standing, on a knee, lying, and up at aircraft, work, swim, fly, jump down from a ship, slide down a rope, cheer, four ways to fall, and going under.

**Nobody slides.** A foot on the ground goes back exactly as fast as the man goes ahead: the game counts his way in m, not in seconds, so his steps fit every speed.

**Nobody is like his neighbour.** Each man follows his own place in the squad, a little closer or farther behind; he has his own pace, his own size (4% more or less), his own moment to look around, and half of them kneel to shoot. In a squad the first has the radio, the second and third carry something else. Men stand where the squad put them and do not run around each other when it turns.

**Out of a helicopter they slide down ropes,** one after another, and the helicopter stays 8 m over the ground until the last one is down. The rules put a squad on the ground right under it; before, the helicopter came down on their heads. With a vehicle aboard it still lands. Only the picture is different: in the rules a squad is out as soon as before.

**After a leap they land on bent knees,** and get up again.

**Spies** go on their toes with one hand on the collar, look over both shoulders when they stand, hold their hat when they run, and kneel before a lock (`work`, and the same as `special`). When it is won they bow.

**Engineers** move the tool along the seam, look up now and then, and sparks fly from the end of the tool.

**Nobody stands in a wall.** Beside a house a squad is drawn a step away from it, and who would stand in the wall goes around to the free side.

**They fall in their own way:** back, on the knees and then the face, turned aside, and thrown through the air when something goes up beside them (`Effects.Felt` tells where). They lie there for 11 seconds, 220 at most.

## What it costs

- **The processor** moves no bones. For each man in sight it works out one place and four numbers.
- **The graphics card** draws all men of one kind and one level of detail in one call, as before. The movements of a style are one picture of 64 x 500 points; each corner of a body reads it 2 to 8 times.
- **Triangles** are fewer than before: from the normal height a man has about 1200, before 1500 to 1800; from near 3000 to 5400, before 4400 to 5700.
- **The download** gets about 34 MB smaller: the finished files of all soldiers were 150 MB and are 116 MB. All of `moves` is 5 MB, and 2 MB when packed.
- **Measured** with 890 men in sight, without waiting for the graphics card: 0.55 ms for each picture, before 0.70 ms.

## The file of a style

`MOVE`, the length of the head, the head as JSON (each movement: first row, rows, seconds, whether it goes round, how far one round goes), then half numbers: a row for each moment, two points for each bone. The first is its turn as a quaternion, the second where a point at the origin comes to. Neighbouring rows are mixed by the graphics card itself. In a model, UV2 says which two bones a corner follows, how much, what the face is made of and which man of a squad has it (see the head of `soldier.gdshader`).

## Decisions

- **Sappers have a body of their own.** Before, both unions had the same engineers. Only the name of the model changed in `units.csv`.
- **Skin** is a little different on each man, around what is common in his country: people of all kinds serve everywhere.
- **Bodies are baked with their arms a little away** and with weapons far from the body, so nothing throws a shade that would be wrong in the next pose.
- **Hits come from the barrel that fires:** a squad lets its men shoot in turn.

### The third round (for the version after 0.30)

- **Coats swing.** Each half of a coat has a bone of its own (`PANEL_L`, `PANEL_R` in `rig.py`): it goes ahead with the leg, but not back with it, and the leg behind pushes the back of the coat out. Below the knee `soldier.gdshader` lets it hang, fall in and swing a little. All 14 kinds with a coat or an apron were baked again.
- **Three ways to run,** each man of three another one: what he fires before him, upright before his shoulder, or pointing to the ground. Under fire every second man holds his helmet. This is for all who carry a rifle, an old rifle or a long one; the others still have one way.
- **Signs from afar:** the pilot flame of the Stoker, the cold breath at the Frost Walker's gun, the charges on the backs of Sappers.
- **Seen in the game for the first time:** men wave at a tank that comes by, stamp their feet on the White Sea, and leave prints. That they lean into a slope is there, but so little that one hardly sees it. The hand on the helmet under fire was seen only outside the game (`look.py`). In sand nobody could see a print, and in a shadow it was lighter than the ground: now it darkens what lies there, and it appears when the boot has left it.

![Before and now: Conscripts, Riflemen, and from 205 m](long-run/men-in-coats.jpg)

A first judge preferred the new one in only 4 of 7 rows: the coat was a tube with a black hole in it, one rifle hung loose at the hip, and the signs from afar were too big. That was repaired, and a second judge, who knew nothing of the first, saw new pictures of the same seven scenes. Before is the state after the second round.

| | Before | Now | Better |
| --- | --- | --- | --- |
| Conscripts on the move | 3 | 5 | now |
| Grenadiers on the move | 3 | 5 | now |
| Riflemen run | 4 | 6 | now |
| Conscripts at rest | 4 | 5 | now |
| Prints in snow | 4 | 5 | now |
| Four kinds from 205 m | 5 | 6 | now |
| Four kinds from 120 m | 4 | 5 | now |

**The goal of 7 is still not reached.** After this judge only one thing was changed: the inside of a coat takes the colour of its cloth, because the grey he saw there also washed out the camouflage of the Falconer and the Summit Guard. Marks of different judges cannot be compared with each other, only before with now.

What the second and the third round cost together, against the shared branch without them, seven times each: the median goes from 6.87 to 6.98 ms (+1.6 %), the mean from 6.96 to 7.13 ms (+2.4 %), layers 0.075 → 0.074. That is below the 3 % allowed, but single runs differ by more than that. **Not measured:** a real graphics card.

Still open, the worst first: the Frost Walker hardly shows his side from 120 m, and red Sappers look like others there; the flame of the Stoker looks like a loose ball of light; a coat is still a little stiff and has no folds that move; what they carry hardly swings when they run; prints have no real depth; the lamp on a helmet does not light the ground.

## To look at it from near

`tools/strips.sh FOLDER SCENE` plays a scene in a real match, follows one squad and puts the pictures side by side: `leap`, `transport`, `ship`, `house`, `walk`, `aim`, `work`, `shots` (game/Stage.Strips.cs). `--who=grenadiers,sappers` takes other soldiers. A flash of a rifle lasts 0.05 s: take `FPS=60` and `--every=1` for it.

The pictures: `design/shots/39-leap.jpg`, `39-transport.jpg`, `39-house.jpg`, `39-aim.jpg`, `39-work.jpg`, `39-shots.jpg`.

# Men and shots (for 0.30)

Everything here is for the eye only. Ranges, hits and times are those of the rules.

![Before and after](long-run/men-first.jpg)

## Men, not pieces

- **Nobody in a squad has a twin.** One man is made of what all have and of what only he has: face, beard, glasses, cloth before the mouth, cap of fur, sleeves, packs, tools. `m.just(1)` to `m.just(7)` in `tools/soldiers` says whose it is; 6 is the first and the fourth, 7 the fourth. From far away (levels 2 and 3) all are alike, so nothing is lost for the eye and nothing is paid.
- **While they are baked, the things of one man stand 8 m behind those of the next** (`aside` in `recruit.py`). Otherwise the cap of one throws its shade on the face of another.
- **Cloth and plates are worn:** mud on hems and knees, splashes, pale ridges on folds, scratches (`soiled`, `shell` in `paint.py`). From near the game shows them darker than before, or white cloth would burn out and hide all of it.
- **Bodies** are up to 3.5 % taller or smaller and up to 8 % broader or 5 % thinner.

## What they do when nobody tells them anything

`tools/soldiers/rest.py` makes the movements, `game/UnitModels.Rest.cs` chooses them, `game/Battle.Rest.cs` says what is around them.

| When | What |
| --- | --- |
| At rest | They stand on one leg, look around, put the helmet right. After 3 s some smoke, after 10 s some sit down. Never more than half of a squad |
| An enemy within 62 m, in sight | Most go down on one knee, and share the land between them |
| Something bursts beside them | They duck with a hand on the helmet, then watch for some seconds |
| Something bursts very near | The nearest man is thrown on his back. A friend goes to him, pulls him up and claps him on the shoulder |
| They are shot at | Who fires kneels or lies down, who runs runs bent |
| An aircraft of their own above | They look up, a hand over the eyes |
| A tank of their own drives by | Some wave |

Heroes and special soldiers keep what they hold as they always did; they stand easy, duck and look up in their own bearing.

## What they carry away from the ground

Water as high as they stood in it, mud, sand and snow. It dries in 45 to 80 s. **The graphics card gets no new number for it:** how much deeper than broad a man is, in 1/10,000, is a number that the shader takes apart (`Build`). Nobody can see the difference of at most 2.5 %.

Near the camera boots leave prints in mud, sand and snow (`Steps.cs`), throw up a little dust, or splash. In the cold, in snow and at night one sees their breath.

## From the usual height

From 205 m a man is some 15 points high. There pale and grey cloth and armour on his helmet, shoulders and back takes the colour of his side, and his head and what he holds grow by a third (`soldier.gdshader`, `high`). It begins at 110 m and is complete at about 190; near, nothing changes. What has a strong colour of its own keeps it: brass, lamps, a red cape.

## Shots

`game/Effects.Hands.cs` has all that a man holds.

- **A flash is as long as an arm,** white at the barrel, orange and torn outside, each time different, with a wisp of smoke after it, and it comes out of the barrel of the man who fires. With rifles the others of the squad follow at once, each from his own barrel. NATO fires three quick shots, the East one larger.
- **A line is as thin as a thread,** and not every shot has one. From the usual height the shader never lets it get thinner than about three points of the screen.
- Cases fly, small dust jumps where shots end, sparks on steel.
- **A rocket** leaves with a short flame at the rear of the tube and a cone of smoke and dust. A bright point flies ahead of its smoke.
- **What is thrown** (Wind Rider, Mole) has a fuse that glows and no muzzle flash.
- **Light no longer ends in a straight line at the ground:** a flash knows how high the ground is and ends softly there (`shots.gdshader`).

## What men and shots cost

`--speedtest --heavy --headless --fixed-fps 30 --army=riflemen,conscripts,missile-team,riflemen,grenadiers`: 300 squads and nothing else, old and new in turns, eight times each, December 31, 2026.

| | Before | Now |
| --- | --- | --- |
| A picture of the game, without the graphics card, the middle of all | 5.49 ms | 5.22 ms |
| Layers of transparency over the picture | 0.112 | 0.078 (-30 %) |

"Before" is the shared branch without this work. One run differs from the next by about 5 %, so the first line says only that no cost can be seen, not that it became quicker. The first version cost 8 to 10 % more. All of that was in `DrawSquad`: each man looks up his movements by name, about 15 times in each picture. Now a name is found by the object and not by its letters (`SoldierMoves.Find`). **Not measured:** the time of a real graphics card.

## Marks

December 31, 2026. A judge who had not seen the game before got two sheets of each, in an order by chance, and was not told which was which. Before → now, from 0 to 10.

| | Near | From 205 m | At rest | Moves | In the world | Shot | Better |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Riflemen | 5 → 6 | 4 → 5 | 5 → 5 | 4 → 4 | 5 → 5 | 2.5 → 4.5 | now |
| Conscripts | 5 → 6.5 | 4.5 → 5 | 5 → 4 | 4.5 → 4.5 | 5 → 5 | 2.5 → 4 | now |
| Missile Team | 5 → 5.5 | 4.5 → 6 | 4 → 4.5 | 4 → 4 | 5 → 5 | 4 → 6 | now |
| Grenadiers | 5.5 → 6 | 4.5 → 5 | 3.5 → 5 | 4.5 → 4.5 | 5 → 5 | 3 → 5.5 | now |
| Engineers | 5.5 → 6 | 5 → 5 | 5.5 → 4.5 | 4 → 4 | 5 → 5 | – → – | now |
| Sappers | 6 → 6.5 | 4.5 → 5 | 5.5 → 4.5 | 4.5 → 4 | 5 → 5 | – → – | now |
| Volt Trooper | 6.5 → 6.5 | 5.5 → 5.5 | 3.5 → 3.5 | 4 → 4 | 5 → 5 | 7.5 → 7.5 | the same |
| Stoker | 6 → 6 | 4 → 4.5 | 5.5 → 4.5 | 4.5 → 4.5 | 5 → 5 | 8 → 8 | the same |
| Frost Walker | 6 → 6.5 | 4.5 → 6 | 3 → 3 | 4 → 4 | 5 → 5 | 6.5 → 6.5 | now |
| Shield Bearer | 6.5 → 6.5 | 4 → 5.5 | 4.5 → 4.5 | 4.5 → 4.5 | 5 → 5 | 2.5 → 5.5 | now |
| Exo Ranger | 5.5 → 6 | 5 → 6 | 5.5 → 4.5 | 6.5 → 6.5 | 5 → 5 | 4.5 → 6.5 | now |
| Mole | 6 → 6.5 | 4 → 5 | 5 → 5 | 5 → 5 | 5 → 5 | 3 → 4.5 | now |
| Wind Rider | 6 → 6.5 | 5 → 5.5 | 5.5 → 6 | 4.5 → 4.5 | 5 → 5 | 2.5 → 4.5 | now |
| Summit Guard | 6 → 6.5 | 5 → 5.5 | 4 → 4 | 4.5 → 4.5 | 5 → 5 | 2.5 → 4.5 | now |
| **All** | **5.8 → 6.2** | **4.6 → 5.3** | **4.6 → 4.5** | **4.5 → 4.5** | **5.0 → 5.0** | **4.1 → 5.6** | **now 12, the same 2** |

**The goal of 7 is not reached,** except for lightning and flame, which were good before. The marks for the shot are older than the last repair: the judge found that flashes hang in the air above the barrel. That was so for everybody who watched on one knee when he had to fire. Since then he fires from his knee, and flash, back flame and line begin at the weapon. Nobody has judged that yet.

What the judge still finds poor, the worst first:

- At rest single men stand like statues: no sparks between the coils of the Volt Trooper, no cold mist at the Frost Walker. Two stills show little of what is done in between.
- They walk without dust, and nobody sees their prints.
- The drill of the Mole floated loose beside its handle, and so did the fan and the disc of others a little. Repaired after him: what turns by itself turns once in each movement (`moves.py`), because the game mixes two rows number by number.
- Two men of a squad lie or stand in each other (Engineers, Sappers, Exo-Ranger).
- From 205 m one knows the side now, but not always who it is.

### The second round (for the version after 0.30)

Another judge, who also did not know which was which, got rows of pictures instead of single ones, or he could not see what men do between two of them. Before is 0.30.

| | Before | Now | Better |
| --- | --- | --- | --- |
| Riflemen at rest | 5.5 | 6.5 | now |
| Conscripts at rest | 5.5 | 7 | now |
| Stoker at rest | 4.5 | 6.5 | now |
| Frost Walker at rest | 4.5 | 5.5 | now |
| Volt Trooper at rest | 4 | 4 | the same |
| Riflemen set off | 5.5 | 6.5 | now |
| Conscripts set off | 5.5 | 6.5 | now |
| 16 kinds from 205 m | 5 | 6 | now |

![At rest now: Volt Trooper, Frost Walker, Riflemen, Stoker](long-run/men-at-rest.jpg)

- **Each man of a squad has something of his own to do** after 1 to 5 s (`Task` in `UnitModels.Rest.cs`): one looks out over the land, one sees to his weapon, one sits down, one smokes. On a coast with snow some stamp their feet.
- **Specialists live too** (`DrawOwnLife` in `Battle.Rest.cs`): sparks between coils, cold mist, smoke of a chimney, lamps that blink.
- **They set off one after another,** need half a second until they are at full speed, and lean into the start, the stop and a slope (`Tips`).
- **From afar the sign of a man grows:** the dish of the Hacker, the hat of the Understudy, the disc of the Mesmer (`Signs` in `UnitModels.Soldiers.cs`).

What it costs, measured as above against 0.30, seven times each: 7.17 → 7.06 ms, layers 0.078 → 0.078. No cost can be seen.

Repaired after that judge, and judged by nobody yet: seated men hovered up to 14 cm above the ground, the Stoker smoked through his mask, the Volt Trooper did nothing.

Open after that round: stiff coats, one pose for all who run, small red blots from afar, prints that nobody saw. The third round is about these.

![Before and now](long-run/men-and-shots.jpg)

## To look at it

`tools/strips.sh FOLDER SCENE` has five more: `rest` (`--after=SECONDS`), `knock`, `wade`, `home`, `fight` (`--who=riflemen,conscripts`). `--on=snow` or `--on=sand` looks for such ground, `--hill` for the steepest way up, and `--tell` writes down what each man does. `look.py` shows the second man of a squad with `riflemen@2:rifle/smoke/0.6`.

