# Shots and hits

What every weapon looks like from the barrel to where it lands. All of it is only for the eye: no rule knows of it, and fingerprints, saves and balance are the same as before.

![Before and after](../design/shots/firepower-day.jpg)

![At night, before and after](../design/shots/firepower-night.jpg)

## What one sees

- **Each family has one look that one knows from far.** Before, tank guns, machine guns, lances of light, flak and even the frost cannon were the same thin white line.
- **Each union has its manner.** NATO shoots clean, white and blue, with thin smoke. The Soviet Union shoots heavy and orange, with brown smoke, and empty brass cases fly out. A country adds its colour to what flies: China red, Egypt gold, Pakistan green, Germany pale, France violet.
- **The first light has a form of its own**, and is gone after a tenth of a second, so it never hides who shoots or who is hit: a long tongue at guns, splinters on steel, petals of fire on the ground, a cross of light at lances and rays, a crooked star at lightning, a crystal at frost.
- **At the barrel:** a tongue of fire, a light on the ground at night, smoke, and dust or a ring on the water under great guns. The barrel goes back, as before.
- **On the way:** a tracer is at its target in the tick in which the rules let it land. Missiles leave the tube itself, bombs fall out of the aircraft, and what is meant for an aircraft climbs up to it. Before, all of these flew over the ground. The rockets of a salvo fan out and meet again.
- **Where it lands** it matters what is hit: steel gives sparks that fly back and a plate that glows, stone gives pale dust and chips, the ground a spout of earth in the colour of that ground, wet sand mud, water a column and a ring, an aircraft a burst up there. People: only dust. There is no blood in this game.
- **Great is great:** from a blast of 7 m on there are a front of light, a ring of dust, clods and streaks of earth. Great guns and very strong hits shake the view a little, within the setting "Camera shake".
- **Many small hits stay calm:** small dots and pops, and nothing that stays. From the usual height the lines of rifles and machine guns are wider and longer, so one sees who shoots at whom in a battle of 60 against 60.
- **Fire or force:** what burns runs wide and low over the ground, what only bursts throws a short fire and then a spout of earth and black smoke.
- **A ship against a building** (`Effects.Broadside.cs`): fire back out of the wall, bricks, a place that burns on, black smoke for three seconds, and a thicker shell with a line of air behind it. See [sea-power.md](sea-power.md).
- **Upgraded vehicles** have a ring of light in the colour of the upgrade at the barrel, a line that stays a moment, and a second flash where they hit.

## All weapons

Marks from 1 to 10 by a strict judge who compares with the best games of this kind, from pictures of the shooting range. The marks before were given by the thread that made the shots. Those in the last column come from a second reader who had not made them, except where it says "own". A star: made clearer after that mark, and not marked again. Rifles and machine guns stay calm on purpose. **Below 8, so still to do:** the burn after a ray, the tiles of ice under a frost bomb, the front of the pulse, the ring of flames, blades.

![Four sheets of the shooting range, each from the barrel to the hit](../design/shots/firepower-families.jpg)

| Family | Weapons, and who has them | Before | Mark | Now | Mark |
| --- | --- | --- | --- | --- | --- |
| **Rifles** | Assault rifles (Riflemen), Assault rifles (Conscripts), Machine gun (Gold Crawler) | Three hair-thin white lines, the same on both sides | 4 | A squad fires nearly at once: blue or orange lines from each man, a spark at the rifle, dust where they hit. Calm on purpose | 6.5 * |
| **Single rifles** | Long rifle (Longshot), Marking rifles (Summit Guard) | Like a rifle | 3 | One hair of light over the whole way and air that trembles after it; the marking rifle with a line in its colour | 8 (own) |
| **Machine guns and autocannons** | 30 mm autocannon (Mule), Field gun (Field Turret), Wagon guns (Wagon Fort), Riot gun (Shield Bearer), Twin autocannons (Strider), Skipping guns (Ricochet), Rail of guns (Seawall), 35 mm gun (Coxswain), Side guns (Cloudbreaker), Guns of the dragon (Dragon Kite), Sharp feathers (Simurgh), Gun of a drone | The white line of a tank gun | 3 | A row of three dots in the colour of the country, a rattling flash, small pops; brass falls out on the Soviet side | 7 * |
| **Tank guns** | 130 mm cannon (Panther), Twin 125 mm guns (Bulwark), 105 mm gun (Cuirassier), 125 mm cannon (Indus), Mirror lance (Mirror Tank), Hidden cannon (Chameleon), Boarding guns and charges (Sea Tigers), Shoulder cannon (Exo Ranger) | A small flash, a white line, a spark | 4 | A tongue of fire and two to the sides, smoke, dust under the barrel. Steel: white splinters, sparks that fly back, a glowing plate | 8 |
| **Long guns** | 190 mm shells (Vanishing Gun), Three 180 mm guns (Colossus), 88 mm gun (Pillbox, Fort Gun), Four 57 mm guns (Iron Watch), 105 mm gun (Tunnel Gun), 76 mm deck gun (Lamplighter), Deck gun (Pike), Keep guns (Saltkeep), Chain of guns (Ninelink), Link gun (Link) | Like a tank gun | 4 | Twice the flash, a long slug one can follow, a line of hot air behind it, an empty case | 8 |
| **Lances of light** | Lance cannon (Halberd), Twin lance guns (Skiff Lancer), Twin lance (Sentinel Turret), Lance carbines (Sky Trooper) | The white line of a tank gun | 3 | A blue cross of light without smoke, a glowing slug, arcs where it lands | 8 |
| **Mortars and long salvos** | 320 mm shells (Siege Mortar), 305 mm guns (Groundswell) | Good fire at the mortar, small hits | 6 | The pit blows a ring of dust, glowing shells that one can follow and avoid, a ball of fire with a front, clods and black smoke | 8 |
| **Rockets** | Rocket battery (Thunderhead), Furnace rockets (Furnace), 155 mm guided shells (Gun Truck), Rocket grenades (Grenadiers), Rockets (Boar), Deck rockets (Lenj), Boat rockets (Lenj boat), Thrown charge (Wind Rider), Digging charge (Mole), Diving charge (Fledgling) | A few grey dots | 4 | A salvo fans out; each rocket draws a band of smoke that hangs in the wind, shorter and clearer in a great battle | 8 |
| **Missiles** | Guided rockets (Missile Team), Guided missiles (Steppe Raider), Top-attack missile (Shrike), Hypersonic missile (Carrier Hunter), Ship missiles (Splinter), Cliff missiles (Hammerhead), Small missiles (Wren), Swallow missiles (Swallow) | A dot, nearly unseen | 3 | They leave the tube itself. A thin white trail and a blue flame, or a brown one and an orange flame | 8 |
| **Missiles for aircraft** | Air missiles (Kestrel), Skyguard missiles (Skyguard Battery), Sea missiles (Lamplighter), Shield missiles (Markhor), Heavy air missiles (Comet), Vulture missiles (Lammergeier) | They flew and burst on the ground below the aircraft | 2 | They climb to the aircraft and burst at it | 8 |
| **Flak** | Flak guns (Flak Tower), Six flak guns (Colossus), Forty barrels (Bristler), Deck guns (Sky Carrier) | One white line for the whole volley, puffs on the ground | 2 | Every shot is seen, and black flowers hang around the aircraft for two seconds or more | 8 |
| **Torpedoes** | Torpedoes (Pike), Homing torpedoes (Moray), Night torpedoes (Night Net), Harpoons (Harpoon Pier), Rocket charges (Coxswain), Snare (Snare) | White beads, a small splash | 4 | A splash at the tube, a light under water, one line of foam; the sea stands up as high as a mast | 8 |
| **Drones** | Attack drones (Drone Truck), Explosive charge (Hornets), Falcon drones (Falcon Loft), Robot falcon (Falconer), Dive drones (Dovecote), Drones of the keep | A white dot | 3 | A body with wings, a lamp and a thin trail in the colour of the country | 8 |
| **Bombs** | Guided bombs (Nightjar, Ghost Bomber), Bomb bay (Iron Zeppelin), Silent bombs (Night Owl), Hand bombs (Night Crane), Arrow bomb (Arrow) | Began on the ground under the aircraft | 4 | They fall out of the aircraft, faster and faster. Front, ring of dust, clods, streaks of earth | 8 |
| **Frost bombs and lances of ice** | Frost bombs (Blizzard), Frost cannon (Icebreaker), Ice lance (Black Ice) | The white line of a tank gun; the ship had snow | 4 | A pale blue slug, snow falls out of its way, needles fly, cold mist stays on the ground | 7.5 |
| **Streams of cold** | Stream of cold (Winter Tower), Gun of cold (Frost Walker) | Small white balls in a row | 5 | A closed stream of breath with needles in it, mist where it ends | 8 |
| **Flame** | Flame thrower (Stoker), Jets of flame (Fire Gate), Flames on all sides (Turtle) | Small balls of fire in a row, a ring of single flames | 5 | A closed tongue that rolls over the ground, black smoke at its end; the ring is a wall | 8, the ring 7.5 |
| **Lightning** | Lightning (Storm Coil), Lightning (Windmill Coil), Lightning (Volt Trooper), Lightning (Coil Crawler), Lightning (Storm Glider) | Good | 7 | Thicker, with crooked stars at both ends, and it runs away over the ground | 8.5 |
| **Rays** | Lens beam (Lens Tower), Breaking beam (Refractor), Defence laser (Lightkeeper), Burning mirror (Pharos), Noon mirror (Noonday), Beam of the sun (Sun Chariot), Lantern ray (Longlight) | Good, but plain | 6 | Light runs along them, a cross at the lens and splinters where they burn, and what they burnt glows on. The small ones stay thin | 7.5 |
| **Rails** | Rail gun (Longhorn), Line gun (Beeline) | Strong, with white balls in a row | 7 | One line of torn air instead of the balls | 9 |
| **Magnet and pulse** | Magnet (Magnet Crane), Pulse (Pulse Array) | A ray, and a ring of dots | 6 | A closed front of light that runs exactly as far as the pulse works | 8, the pulse 7.5 * |
| **Fireworks** | Firework rockets (Firework Battery) | Two green dots | 5 | Globes of sparks in two colours each, higher in the sky | 8.5 |
| **Blades and crossbows** | Blade of light (Blade Dancer), Clay crossbows (Clay Guard) | A shot of a rifle; a tank gun | 2 | Two sickles of light. A pair of shafts with a thread of clay dust, and no fire | 7 * |
| **Slag and hammer** | Burning slag (Domna), Burning rock, Steam hammer | Very good: made with the giants | 8 | As before; the drops glow on their way | 8 (own) |
| **Mines and burning things** | Land mine, Sea mine, Burning ground, Burning wreck, Falling airship | Good: made with the mines and with destruction | 8 | As before | 8 (own) |

## The second round: every shot tells what it is

January 1, 2027. A fresh judge looked at all weapons as large as a player sees them from the usual height (`tools/range.py FOLDER all --zoom=205 --size=640x1080 --crop=640x420`) and named the weakest. Three faults were shared by nearly all: muzzle fire looked like petals cut out of white paper, every hit was the same white star, and an orange ball lay on every tank that was hit. So the forms in the shader came first, and then the twelve.

**Forms that all share** (`shots.gdshader`; no new list, no new shader, no new number for the graphics card):

| What | Now |
| --- | --- |
| Muzzle fire | A torn ball that leaves the barrel: white only close to it, then the colour of who shoots, with holes where it goes out. The ground below is lit, also by day |
| Bullets | Round in front, thin behind, white only at the tip |
| Shells | A glowing slug with a long thin tail |
| Lances | A spindle with beads of light in it. The Sentinel Turret fires two, one from each barrel |
| Ice | A cut splinter with a bright and a dark side, and no glow |
| Rockets from a vehicle | Their fire comes out behind the launcher, low over the ground, and no longer hides it |
| Steel that is hit | A shell that goes through leaves less fire and a fan of white sparks on the far side; what bursts on the plate makes more fire and smoke. Where it went in, a torn spot glows and cools |
| Ground that is hit | Nearly black soil and pale dust: one of the two is seen on every ground. Before, brown dust flew over brown fields |

**The twelve weakest**, with the marks of that judge, and what they do now (`Effects.Shots.cs`, `Effects.Hands.cs`):

| | Weapon | Before | The fault | Now |
| --- | --- | --- | --- | --- |
| 1 | Thrown charge (Wind Rider) | 1 | A hair, no charge to see | A fuse that glows, a band of smoke, and a crown of earth around a short hard blast |
| 2 | Digging charge (Mole) | 2 | The same hair, a dark hit | It goes off under the target: a greater fire than the thrown charge, then a column of brown earth higher than a house, a skirt of it to all sides, and clods that fall last |
| 3 | Long rifle (Longshot) | 2 | A grey line that stays, no hit | A broad stroke of light that is gone at once, and a hard spark where it strikes |
| 4 | Machine gun (Gold Crawler) | 2.5 | One thin dash | Three rounds one sees, and a flash for each |
| 5 | Riot gun (Shield Bearer) | 3 | A dotted line | Seven pellets fan out, and dust is kicked up in a row |
| 6 | Island flak | 3 | Tiny sparks | Large black flowers |
| 7 | Island guns | 3 | Like a medium tank | The fire and the blow of a fortress |
| 8 | Lance carbine (Sky Trooper) | 3.5 | A tiny dash | A spindle of light and a thread of glowing air from barrel to target |
| 9 | Noon mirror (Noonday) | 3.5 | A thread | Rays from the whole rim of the mirror meet at the target: a wedge of gold. The spot melts and grows the longer it holds |
| 10 | Burning mirror (Pharos), Beam of the sun (Sun Chariot) | 4 | A wire | The same, smaller |
| 11 | Guided missiles (Steppe Raider) | 4 | Their own blast hides the car | It stays behind the car |
| 12 | Side guns (Cloudbreaker) | 4 | Three loose dashes | A close stream, and a line of dirt that runs up to the target |

And these, because they looked like something else: the broken beam of the Refractor has three colours, the pulse is a row of rings that open, the clay crossbow breaks in red dust without fire, the guns of the Ricochet skip over the water, and each dome of the Bristler fires in its turn.

![Before and now, by day, as large as a player sees it](../design/shots/shots-two-day.jpg)

![Before and now, at night](../design/shots/shots-two-night.jpg)

The first three of the list, before and now: [shots-two-first.jpg](long-run/shots-two-first.jpg).

**What a second judge said,** who saw seven pairs of sheets, mixed and without knowing which is which: by day from above and from near, at night, and shots that miss. 28 comparisons: the new one preferred in 23, none in 2, the old one in 3. Marks on average 5.4 before and 7.2 now. The three were the rifle from above (its line was too short), and the autocannon and the lance where they hit the ground (too faint, and soil that glowed orange). They were repaired after that, and nobody has judged them again.

**After the judge:** the least width of a streak was repaired (below), and the twelve were looked at again with it, near, from 205 m and at night: none is too wide. The hit of the Mole was made greater than the thrown charge. In a battle of 200 units each unit and its side can be told as before, by day and at night; at night the flashes and rockets are less white than they were. Health was not in these pictures: its bars are painted over the battle, so no shot can cover them. None of this was shown to a judge.

![A battle of 200 units at the same moment, left before, right now: by day and at night](long-run/shots-two-battle.jpg)

**Still to do:** a rifle over a field of crops is nearly lost from the middle height (2 of 10, before and now). Missiles of soldiers, cars and jets still look much alike. Hits on buildings were not judged.

**What it costs:** the battle of 300 units on Storm Coast (`--speedtest --heavy`, 24 seconds, without a picture): three runs of each in turns, a whole picture takes 7.1 ms on average, before and now (single runs differ by 0.7). There is less over each other: 0.33 layers on average, before 0.37. About as many pieces are alive as before. Not measured: a real graphics card.

## Decisions

- The colour of a shot tells the union and the country, not friend or foe: units and rings have the colours of the sides already, and an army is known by how it shoots.
- In the second round nothing of damage, range, speed or place changed. Giants, big weapons and the fall of units were left alone.
- No new sounds, and those that are there stay as they are: each follows its shot already.
- The burst of a rifle is three to five lines although the rules count one shot. The first is the one that counts.
- What an earlier thread made well stays: slag, the hammer, mines, burning wrecks, great explosions.
- At night many fires in one place no longer add up to white: from a point on the light grows slowly and keeps its colour (`night.gdshaderinc`), so one still sees who stands in it.
- Smoke of great salvos is thinner than that of single rockets, or nobody would see who stands below.
- What the camera does not see is not drawn, so the smoke of the last seconds is missing when one jumps to another place.

## How it works

1. **`Battle.Firing`** finds each shot of a volley in what the rules have in the air (`Snapshot.Shots`), so it knows where and when it lands. It remembers the barrel, the target and the look of slow ones, and what was hit.
2. **`Effects.Guns`** is the barrel and the way, **`Effects.Hits`** the ground and what is hit, **`Effects.Special`** the weapons that look like no other. A new weapon gets its look by its kind of flight, its damage, its blast and its army, so it needs no line anywhere.
3. **`Effects.Engine`** writes each puff, streak and ring once, when it is born, into one of two lists. **`shots.gdshader`** moves it. Before, the game moved each puff in each picture.
4. **`tools/range.py`** is the shooting range: every weapon fires in a lane, and a sheet shows the moments from the barrel to the hit. `tools/range.py FOLDER rifle,rocket-rack` or `all`.

`PARTS=firepower tools/selftest.sh` fires every weapon, compares the time of each flight with the rules, looks whether every shot of a volley is found although the unit has moved on, and whether nothing is added while the match stands still.

What bursts with a wide enough blast also tells the soldiers (`Effects.Felt`), so that whoever falls beside it is thrown aside.

## Never thinner than a point

A streak of light far away is thinner than one point of the picture, and then only pieces of it are drawn. So the shots, the flashes, the embers and the wires between the poles each have a least width in points. **It never worked**: the picture is drawn standing on its head, so the number for the lens is below 0, and the least width came out below 0 too. The four programs now take that number without its sign.

![Left before, right now: bullets of the rifle and the machine gun from near, the lance's trail at night from 205 m, the wires from 205 m and from 70 m](long-run/width-repair.jpg)

- Looked at from 205 m and from near, by day and at night: a bullet can be seen all the way, the trail of the lance is a line and not five dashes, and the wires are thin even lines and no longer rows of dots. Nothing became too wide, so the numbers stay as they were.
- The embers after a nuclear strike were not seen in a picture. By calculation they stay as they are up to about 250 m, and grow a little beyond.

## Limits

| What | At most |
| --- | --- |
| Puffs, spray, bands of smoke and small pieces | 2,400. The oldest makes place |
| Lights, fire, tracers, rays, rings | 2,400. So a flash is never missing. Before, all shared 1,400 places, and what came late was left out |
| What is not important | 35% of it when most places are taken, 60% from far away |
| Lights on the ground at night | 700 of them, in the picture of all lights as before |

The numbers of a great battle: [speed.md](speed.md#shots-and-hits).
