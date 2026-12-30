# The big arsenal: many more things to build

The owner's wish of December 26, 2026: more defence buildings, wild kinds of warriors, more tanks and more aircraft, and each country with groups and types of its own. Until now a country has one unit of its own. This page is the plan. It is point 29 of [threads.md](threads.md), in five parts, one pull request each; the ships came to it on December 27.

**What it adds:** 63 types. Each union gets 11 that all its countries share. Each country gets four of its own: a defence, a warrior, a vehicle and an aircraft. The United States gets a fifth, because air power is its specialty. The special units that exist stay.

Names, prices and numbers here are a start. The thread that builds a part may change them when a test shows why, and writes it down here.

## Rules for all of them

1. **One clear idea each.** It must open something that nothing else does, and a player must see the idea at once: in the shape, in the shot and in one line of text. If two turn out alike, change one.
2. **Everything has an answer.** Each has something that beats it, and the tooltip says what.
3. **The tide counts.** Say for each what Ebb and Flood mean to it.
4. **Nothing is copied.** Red Alert is the taste, not the source: no names, looks or sounds from other games.
5. **Respect:** the chapter in [countries.md](countries.md#respect). No religion, no real people, no chemical or biological weapons, nobody who blows himself up, nothing that points to a war of today. Names of real products of real makers are out too.
6. **Stages.** Not everything at once: cheap ones after the barracks or the factory, strong ones after the Radar Uplink or the Tech Works. Those marked *one only* exist once for each player at a time.
7. **The computer builds and uses all of them,** by what the enemy has and by its level. A type that it never builds, or that is in nearly every army, is not finished: measure how often each is built.
8. **Fair:** each country wins 47% to 60% against its union without a country, and the unions 45% to 55% against each other.
9. **Looks:** a model with a silhouette of its own, a portrait, a shot and a sound that fit. The coat of the country as everywhere.
10. **Voices:** crews that exist speak for the new ones first. What needs lines of its own goes into a list for the owner's audio agent, like `tools/sounds/Narrator-Voice-Prompt-2.md`.

## 29a. Defences

| Whose | Name | The idea | What beats it |
| --- | --- | --- | --- |
| NATO | **Lens Tower** | A beam of light that hits one target and splits to others beside it. Lens Towers near each other pass their light on: the more there are, the stronger the one that shoots | Reach, and a loss of power |
| NATO | **Shield Dome** | A dome of light over a part of the base that swallows shells, bombs and rockets until it is empty, and then has to charge | Units that walk in under it |
| NATO | **Harpoon Pier** | Stands in the water on legs. Heavy harpoons for ships and submarines, and it holds a ship that it has hit for a moment | Tanks at Ebb |
| Soviet Union | **Storm Coil** | Lightning that jumps from target to target. Volt Troopers beside it charge it: more reach, and it works without power | Reach, single strong tanks |
| Soviet Union | **Siege Mortar** | Very heavy shells over a very long way, slow, and helpless against what is close. Needs somebody who sees | Anything fast, aircraft |
| Soviet Union | **Fire Gate** | Cheap, short reach: a wall of flame on a ramp or a road. Terrible for soldiers | Anything that shoots from further away |
| United States | **Pulse Array** | Switches vehicles, drones and buildings off for a few seconds and hardly hurts them | Soldiers |
| France | **Vanishing Gun** | A heavy gun that lies under the ground, unseen, and only comes up to shoot | Scouts, and soldiers beside it |
| Germany | **Iron Watch** | Four guns and an eye that shoots down missiles. Repairs itself. Expensive | Long guns, lightning, many at once |
| Pakistan | **Crystal Spire** | Rock salt that grows and glows: slows everything near it, and pays back a part of each hit it takes | Weapons that reach further |
| Ukraine | **Windmill Coil** | Makes its own power from the wind, needs none from the base, and gives some to the base. Lightning | Artillery: it stands high and breaks easily |
| Russia | **Winter Tower** | A stream of cold: units get slower and slower, then stand frozen, and frozen ones break easily | Reach, aircraft |
| China | **Firework Battery** | Dozens of small rockets into the sky and on the ground, far apart, bright and loud | One strong target: each rocket is weak |
| Egypt | **Pharos** | A lighthouse with a burning mirror: sees very far, and its beam gets hotter the longer it rests on one target | Many small targets, clouds of dust |
| North Korea | **Tunnel Gun** | A gun in a tunnel mouth. Two of them are joined: soldiers walk in here and come out there | Engineers and fire at the mouth |
| Iran | **Falcon Loft** | Small drones sit on it, rise by themselves, hunt what comes near and return to load | Lasers, jamming, rifles |

### Where 29a stands

**Without power** a defence is off, and it looks so: its lights go out, its walls get dark, its gun or its head hangs (`Sags` in `BuildingModels.cs`), and the sign of power stands over it, equally large from every height (`UnitBars.PaintUnpowered`). It is the same for an enemy's in sight. Of one in the fog nobody learns it.

**Done: all sixteen,** and the ground for the other three parts.

- **The page for defences** (and every other) has room for more than nine pictures: up to nine stand in three columns, up to sixteen in four, and after that a button MORE turns to the next leaf. Hold the key of the page and press a number to order: R and 3. Shift with a number is for 11 to 20.
- **Shared rules,** all from tables, for any later unit: lightning that jumps, a beam that splits, flames, cold and freezing, switching off, holding, a dome with a store, damage paid back, a neighbour that makes stronger, an aura, a gun that hides, a tunnel. [rules.md](rules.md) lists the traits. Taking over and decoys came with 29b.
- **The computer** (`Builder.Arsenal.cs`) asks for each type what it does to the enemies that it expects, and what they do to it. A new row in `units.csv` needs no code there. The better the level, the less it leaves to chance. Late in a match it takes one more of a sort that it does not have: a dome, something that reaches far, a pier.

**What was changed, and why**

| What | Why |
| --- | --- |
| Storm Coils are charged by Sappers as well as by Volt Troopers | 29a came before the Volt Trooper, and it does no harm |
| The burning mirror of the Pharos has no weakness for dust | Clouds do not stop beams in the rules yet. Many small targets do beat it |
| The Winter Tower is not weak against fire | Nothing thaws in the rules, so the text does not say it |
| Vanishing Gun: 220 damage over 84 m for 1,500, before 330 over 88 m for 1,250. The bonus of France: 6% more reach, before 8% | France won 83% with it, and later 62%: its bonus helps such a gun most |
| Pulse Array: 60 damage every 7 s for 900, before 24 every 8 s for 1,150 | The United States won 34%: it did nothing alone |
| Windmill Coil: 115 damage, 1,200 health, 900 | Ukraine won 38 to 41% |
| Fire Gate 600 in place of 450 | It stood in nearly every base |
| Winter Tower: 22 damage and 850, before 13 and 950 | Russia won 44% |
| Shield Dome: store 3,000, fills by 60 a second | With 2,400 and 45 the computer never built it, and it broke before anybody saw it |
| One more defence late in a match, not for every commander | Before that no dome and no pier was ever built, and a mortar in 2 of 150 matches |

**Measured** on December 26, 2026: 100 matches for each country, Medium against Medium on Wadden Sea without weapons of mass destruction, against its own union without a country (`countries 100 Medium plain why`). One result can be 5 points off. The numbers of France and Russia are from after the last changes, which also made the Fire Gate dearer for all; the other eight are from just before them.

| Country | Wins | Its own defence, in how many of 100 matches |
| --- | --- | --- |
| United States | 52% | Pulse Array 55 |
| France | 60% | Vanishing Gun 100 |
| Germany | 56% | Iron Watch 35 |
| Pakistan | 57% | Crystal Spire 99 |
| Ukraine | 49% | Windmill Coil 99 |
| Russia | 54% | Winter Tower 99 |
| China | 56% | Firework Battery 76 |
| Egypt | 57% | Pharos 61 |
| North Korea | 57% | Tunnel Gun 82 |
| Iran | 52% | Falcon Loft 61 |

- **The unions:** the Soviet Union won 49 of 100, NATO 43, and 8 were not finished.
- **How often each of the shared ones is built,** in 100 matches of one country: Lens Tower 40 to 74, Shield Dome 24 to 53 (never by Pakistan), Harpoon Pier 0 to 11, Storm Coil 21 to 76, Siege Mortar 37 to 55, Fire Gate 67 to 98. The old Sentinel Turret stands in 8 to 99 and the Pillbox in 6 to 13.
- **Not as wished:** four countries build their own defence in nearly every match. It is cheap and early, and it is what makes them different, so it stayed. The Harpoon Pier is rare, because the computers seldom send many ships; the United States never built one in this row.
- **Large matches end a little less often.** Eight teams on Salt Coast, Medium, 50 minutes at most, the same 32 seeds: 21 end, before 27; within 40 minutes 9, before 16. The first five fall as early as before, the last duel takes longer, because an attack costs more against these defences. With as many guns as in a small match it was 9 of 16, so among many players each computer now keeps to one against the ground (and those against aircraft); survival is left out of that. Two alone on the map for eight end as before: 19 of 20 within an hour both times, after 37 and 39 minutes on average.
- **Survival** goes as before: a computer with a friend on Storm Coast, both Medium, stands 16 to 19 waves, 18 in the middle of eight matches. Main stood 14 to 19, also 18.
- **Speed:** eight computers on Medium, 20 minutes with bases: 0.88 ms a tick, before 0.86. 99% stay below 3.0 ms, before 2.9.
- **Not measured:** other maps, other levels, and matches with weapons of mass destruction.

## 29b. Warriors

| Whose | Name | The idea | What beats it |
| --- | --- | --- | --- |
| NATO | **Longshot** | A sniper: one shot, one soldier, from very far. Not seen while he lies still | Vehicles, scouts |
| NATO | **Sky Trooper** | Soldiers with jet packs who jump over cliffs, walls and water | Anti-air while they fly, rifles |
| NATO | **Illusionist** | A stage magician with projectors: makes copies of your units that look real, draw fire and hurt nobody | Drones on a sweep, one hit on a copy |
| Soviet Union | **Volt Trooper** | Heavy suit and gloves of lightning. Stops a tank for a moment, charges Storm Coils, cannot be run over | Rifles from afar, snipers |
| Soviet Union | **Stoker** | Flame thrower, clears woods, houses and dug-in soldiers | Everybody who keeps away |
| Soviet Union | **Mesmer** | A hypnotist from the variety theatre: takes over one enemy unit and leads it as long as he lives and stays near | Snipers, and whatever has no crew: drones and robots do not listen |
| United States | **Exo Ranger** | Two soldiers in walking armour, a cannon on the shoulder, a great leap | Tanks |
| France | **Blade Dancer** | A fencer with a blade of light: dashes forward, cuts vehicles open, turns bullets aside for a moment | Fire, flat open ground |
| Germany | **Shield Bearer** | Walks in front with a tall shield: who walks behind is safe from shots from the front | From the side, from above |
| Pakistan | **Summit Guard** | Mountain soldiers who climb cliffs and mark a target for the guns behind them | Close fight |
| Ukraine | **Wind Rider** | Soldiers on electric bikes: fast, throw charges while they ride by | Turrets, woods |
| Russia | **Frost Walker** | A suit against any winter and a gun of cold: slows and freezes, walks over water that it freezes under its feet | Fire, snipers |
| China | **Thunder Drummer** | Great drums on his back: everybody near him walks and shoots faster while he plays | He has no weapon |
| Egypt | **Sand Conjurer** | A magician of the desert: raises a sandstorm that hides your army and blinds the enemy, or leads him after a mirage | Those who are already inside the storm |
| North Korea | **Mole** | Digs himself in and comes up somewhere else, behind the lines | Turrets at the place where the ground shakes |
| Iran | **Falconer** | A robot falcon on her arm: it scouts, strikes, comes back, and can take over enemy drones | Rifles, when the falcon is away |

### Where 29b stands

**Done: all sixteen,** with models, portraits, shots, sounds, words and a crew that exists.

- **Shared rules,** again as traits and rows of tables, for every later unit that stands on the ground: jumping, climbing and digging are one rule with three words, taking over, copies, a storm that hides, a shield that covers others, a drum that drives on, walking over water, marking a target, lying still, shooting from a ride. [rules.md](rules.md#jumps-climbs-and-tunnels) says how they work. 29c can give `climbs` to the Strider, `skates` to a walker, `loyal` to everything that exists once.
- **Fair to a person.** Whoever is about to lose a unit reads over it who does it and what to do, three seconds before it happens. The one who leads it is ringed in red and seen by its owner all the time. A copy bursts at the first hit with the words "Only a copy". The edge of an enemy storm is drawn, with the seconds that it still lasts and from how near one sees into it. The ground shakes for three seconds where a Mole comes up. None of this is news in the list, and nobody speaks.
- **The computer** (`Builder.Warriors.cs`) has no line for a type. It asks what a fighter does to the enemies that it expects, and what a helper would bring with the army that it has: something worth copying, enemy crews worth taking, enough friends for a drum. It sends diggers behind the lines, frees its own units by shooting at the one who leads them, and is fooled by copies like a person.
- **Survival:** from the third wave on each wave over land brings warriors, every time another kind.

**What was changed, and why**

| What | Why |
| --- | --- |
| The Sand Conjurer has no mirage | It was the copy of the Illusionist once more. One clear idea each: his is the storm |
| A warrior of a country comes on top of the three of its union and replaces none | Otherwise each country would have lost what its union has |
| Exo Ranger: explosive shells, good against soldiers and light vehicles | The plan says that tanks beat them |
| Volt Trooper: one arc to a second target, and a tank stands still for one second in six | Longer would have made two of them a wall |
| Mesmer: three seconds of looking, ten seconds of rest for the one who was free | The player has to be able to answer |
| Not every commander likes every helper | Before that Illusionists and Mesmers were in nearly every army |
| Volt Trooper: 430 health for 550, before 480 for 500. Stoker 400, before 350 | The Soviet Union won 58 of 100 against NATO |
| Blade Dancer 480 health for 500, Frost Walker 520 for 500, Thunder Drummer 360 for 450, Sand Conjurer 240 for 500, Exo Ranger for 650, Shield Bearer 620 health and a gun of 54 damage | France, Russia, China, Egypt, the United States and Germany won 40 to 46% |
| North Korea: boats 8% faster, before 10%. Sea Tigers 680, before 650 | It won 66%, also when it built no Moles |
| Others cannot follow the Frost Walker over his ice | That is the idea of the Icebreaker in 29c |

**Measured** on December 26, 2026, in the same way as 29a: 100 matches for each country, Medium against Medium on Wadden Sea without weapons of mass destruction, against its own union without a country (`countries 100 Medium plain why`). One result can be 5 points off, and several are from before the last changes to other countries.

| Country | Wins | Its own warrior, in how many of 100 matches |
| --- | --- | --- |
| United States | 48% | Exo Ranger 99 |
| France | 54% | Blade Dancer 99 |
| Germany | 50% | Shield Bearer 100 |
| Pakistan | 57% | Summit Guard 100 |
| Ukraine | 54% | Wind Rider 64 |
| Russia | 52% | Frost Walker 100 |
| China | 50% | Thunder Drummer 55 |
| Egypt | 54% | Sand Conjurer 68 |
| North Korea | 50% | Mole 72 |
| Iran | 52% | Falconer 83 |

- **The unions:** the Soviet Union won 51 of 100, NATO 46, and 3 were not finished. That was before the last changes to five of the countries; the shared units are the same.
- **How often each of the shared ones is built,** in 100 matches of one country: Sky Trooper 100, Longshot 19 to 65, Illusionist 60 to 63, Volt Trooper 99 to 100, Stoker 54 to 73, Mesmer 63 to 66.
- **What they do in one match:** 70 to 160 jumps and climbs of a NATO country, 5 tunnels of North Korea, 4 to 6 copies, one storm of Egypt, one crew taken over.
- **Not as wished:** Sky Troopers and Volt Troopers are in every army, as riflemen are, though only two to four at a time among 20 or more units. Six countries build their own warrior in nearly every match. A match between Soviet armies lasts about 40 minutes, one between NATO armies 34.
- **Speed:** eight computers on Medium, 20 minutes with bases: 0.56 ms a tick, 0.61 without the warriors, both measured side by side. 99% stay below 3.1 ms in both.
- **The expected fingerprint** of the crowd test did not change: nobody in it is new.
- **Not measured:** other maps, other levels, and matches with weapons of mass destruction. Nobody has listened to the new sounds yet; they were only measured.

## 29c. Tanks and vehicles

| Whose | Name | The idea | What beats it |
| --- | --- | --- | --- |
| NATO | **Chameleon** | A tank that looks like a tree, a rock or a wreck when it stands, and shoots first | Scouts, soldiers close by |
| NATO | **Refractor** | A long beam that breaks at the target and hits everybody beside it | Anything that reaches it: thin armour |
| NATO | **Strider** | Four long legs: walks up cliffs, over walls and through the Flood | Heavy tanks, missiles |
| Soviet Union | **Coil Crawler** | A tank with lightning in place of a gun, that jumps over to the next one | Reach |
| Soviet Union | **Colossus** | A land battleship on four tracks with guns against everything. *One only* | Bombers, the sea: it is slow, so watch the clock |
| Soviet Union | **Magnet Crane** | Pulls an enemy vehicle or ship to itself, over water and cliffs, and holds it | Soldiers |
| United States | **Longhorn** | A tank with a rail gun: through everything in a line, needs time to charge | Whoever comes close between two shots |
| France | **Cuirassier** | Six wheels, fast, a big gun, and a second magazine for one quick burst | Heavy tanks in a long duel |
| Germany | **Workshop Walker** | A machine on legs that repairs in battle and builds a small turret where it stands | Everybody who gets past its guards |
| Pakistan | **Indus** | A tank that swims: the only heavy one that does not fear the Flood | Torpedoes and ships while it swims, dearer than others |
| Ukraine | **Wagon Fort** | Armoured wagons that close to a ring: standing beside each other they join their armour, and soldiers behind them are safe | Artillery on the ring |
| Russia | **Icebreaker** | Freezes the shallow sea in front of it into a road. Others can follow for a while, also at Flood | Fire on the ice, and then swim |
| China | **Clay Guard** | Three walking robots of fired clay for the price of one tank. No crew, no fear, no hypnosis | Shells with a wide blast, pulses |
| Egypt | **Sun Chariot** | Light and very fast, draws a line of heat behind its beam while it drives past | Walls of guns, rifles |
| North Korea | **Turtle** | Closes its shell and is nearly safe, opens it to shoot fire on all sides. Swims slowly | Reach, when it is open |
| Iran | **Mirror Tank** | Plates of mirror work: beams, lasers and lightning go back to where they came from | Plain old shells |

### Where 29c stands

**Done: all sixteen,** with models, portraits, shots, sounds, words and a crew that exists.

- **Shared rules,** again as words in the tables, for every later unit: looking like something else, a first shot out of an ambush, a shot that charges and goes through a line, pulling and holding, a second magazine, armour that joins, a road of ice that others can follow, a closed shell that swims, throwing light back, ground that burns, flames on all sides, repairing others, putting up a building, one at a time. [rules.md](rules.md#charging-magnets-mirrors-and-fire) says how they work. Of 29a and 29b they use the splitting beam, the jumping lightning, the cold, `climbs`, `still`, `rides`, `loyal`, `stout` and `cheers`.
- **Fair to a person.** Everything shows at the place itself, in words that say what helps, and nothing of it is news in the list:
  - *Aimed at:* a red line that gets thicker, and "Longhorn aims: move aside".
  - *Pulled:* a second and a half of warning, "Magnet Crane pulls: drive away", then "Held 7 s: destroy the crane" with a red ring around the crane.
  - *Thrown back:* the beam comes back in sight, with "Thrown back: use shells".
  - *Fooled:* the tree, rock or wreck stands where none stood before, so whoever looks well sees it. After the first shot leaves fly off and it says "Ambush: it was a Chameleon". A person's screen gets the tree and nothing else, no unit and no number.
  - *On the ice:* the plates get smaller in their last seconds, and over an own tank on it stands "Ice melts in 9 s".
  - *Joined wagons* are tied by chains of light that both sides see.
- **The computer** (`Builder.Vehicles.cs`) has no line for a type. It counts what goes through or around for more when the enemy has many, takes from a beam what a mirror sends back, buys a magnet when the enemy has dear machines and a workshop when it has some itself, and shoots at the crane that holds one of its own. Whoever is best out of an ambush waits at the vent nearest to the enemy, and at Flood tanks go behind an Icebreaker.
- **Survival:** from the fifth wave on each wave over land brings vehicles, every time another kind. A Colossus comes alone, from wave 20 on there can be two.

**What was changed, and why**

| What | Why |
| --- | --- |
| Indus: ships beat it while it swims, not torpedoes | A torpedo needs deep water and a hull. To let it hit a tank would have changed every submarine |
| Wagon Fort: only direct shots do less | Else artillery, which is meant to beat it, would do less too |
| Coil Crawler: 46 m, two jumps | Its weakness is reach, so tanks have to reach further |
| A mirror throws back what the light would do to the shooter himself | Else a Coil Crawler would die of its own lightning in three shots |
| The road of ice lies only where the ground is dry at Ebb | Over deep water an army would be somewhere from where it can never come home |
| Chameleon: four seconds until it is a tree, others who lie still need two | With two it was a tree between two shots |
| A vehicle of a country comes on top of the three of its union and replaces none | As with the warriors |
| The computer wants two or three Shield Bearers, before six | Germany won 36% since every level is harder: with more money it walked slowly behind a crowd of shields |
| Russia: heavy vehicles do 12% more damage, before 30% | All of the new Soviet vehicles are heavy. Russia won 70% |
| Cuirassier 1000 health for 950, before 700 for 1050, and a gun of 134 every 2.2 s, before 120 every 2.4. Clay Guard 1500 for 1100, before 1350 for 1200, and 126. Strider for 1000, before 1150. Indus for 1400, before 1500 | The computer never or hardly ever built them |
| A Field Turret cannot be sold | It costs nothing, and a workshop would have been a mint |
| Colossus for 4400, before 4000 | It was in nine of ten Soviet armies |

**Measured** on December 27, 2026, in the same way as 29b: 100 matches for each country, Medium against Medium on Wadden Sea without weapons of mass destruction, against its own union without a country. "Before" is main with #119, before anything was added; "Now" has the vehicles and the Medium level of #121. One result can be 5 points off, so France and Germany were measured again with 300 matches, main with #121 against the same with the vehicles: these are the numbers in brackets, and they count.

| Country | Before | Now | Its own vehicle, in how many of 100 matches |
| --- | --- | --- | --- |
| United States | 52% | 56% | Longhorn 98 |
| France | 47% (55%) | 66% (60%) | Cuirassier 52 |
| Germany | 36% (50%) | 40% (49%) | Workshop Walker 60 |
| Pakistan | 57% | 49% | Indus 44 |
| Ukraine | 56% | 47% | Wagon Fort 100 |
| Russia | 49% | 57% | Icebreaker 37 |
| China | 47% | 47% | Clay Guard 19 |
| Egypt | 52% | 52% | Sun Chariot 73 |
| North Korea | 57% | 48% | Turtle 100 |
| Iran | 60% | 55% | Mirror Tank 49 |

- **The unions:** the Soviet Union won 55 of 100, before 64 with #121 and without the vehicles; 6 were not finished.
- **How often each of the shared ones is built,** in 100 matches of one country: Chameleon 63 to 87, Refractor 53 to 77, Strider 35 to 60, Coil Crawler 70 to 90, Colossus 56 to 72, Magnet Crane 34 to 58.
- **The base vehicle** of #122 changes nothing here: the last two of a match settle no second base. A base vehicle that a magnet holds does not unfold.
- **What they do in one match:** a magnet pulls about two units, a Longhorn country charges 99 shots, Germany puts up 5 Field Turrets, a mirror throws 2 shots back. An ambush succeeds only once in five to ten matches: the computer does not use Chameleons well yet.
- **Survival,** 6 matches on Storm Coast: 20 waves in the middle, the same as without them.
- **Speed:** eight computers on Medium, 20 minutes with bases: 0.75 ms a tick, 0.76 without the vehicles, measured side by side; 99% stay below 2.9 ms, before 2.7. A war of 600 units: 6.04 ms and 6.03.
- **Not as wished:** France is at the upper edge. Longhorn, Wagon Fort and Turtle are in nearly every army of their country. Ways lead over a road of ice also when the one who looks for a way has not seen it. Where the sea stands still, Medium beats Easy as often as before: 149 of 160 matches, with and without the vehicles.
- **Not measured:** other maps, other levels, and matches with weapons of mass destruction. Nobody has listened to the new sounds yet.

## 29d. Aircraft

| Whose | Name | The idea | What beats it |
| --- | --- | --- | --- |
| NATO | **Hammerhead** | An attack helicopter: stands in the air behind a cliff, comes up, shoots, goes down again | Fighters, rifles |
| NATO | **Cloudbreaker** | A gunship that circles over one place and fires down without a pause | Fighters, any anti-air |
| Soviet Union | **Boar** | A flying tank: tough, slow, rockets for the ground, lands anywhere to repair itself | Fighters |
| Soviet Union | **Storm Glider** | Hangs on a small cloud of its own and throws lightning, stronger over water | Reach: it is slow |
| United States | **Sky Carrier** | A flying aircraft carrier: launches small jets and takes them back. *One only* | Fighters in numbers |
| United States | **Arrow** | A plane too fast to shoot down: one bomb, one photo of everything on its way | Costs much for one hit, empty after it |
| France | **Swallow** | A nimble jet for both, air and ground, that throws decoys | Two at once |
| Germany | **Night Owl** | Turns its engine off and glides in without a sound: nobody hears it until the bombs fall | Radar, scouts |
| Pakistan | **Lammergeier** | A fighter of the high mountains: picks up a small vehicle and drops it where you want | Skyguards |
| Ukraine | **Stork** | A slow, friendly plane that lands anywhere: brings repairs and a crate of ammunition to the front | Everybody: it has no weapon |
| Russia | **Blizzard** | A bomber whose bombs leave a field of ice: whoever drives into it slides and freezes | Fighters |
| China | **Dragon Kite** | A long row of small jets that fly as one and turn like a dragon. Each one that falls makes it shorter | Weapons that hit many |
| Egypt | **Solar Ibis** | Wide wings of mirrors: stays up for ever, sees everything below it, and sends light to the Pharos, which then reaches further | Anything that gets up to it |
| North Korea | **Night Crane** | An old biplane of wood and cloth: radar does not see it, cheap, flies between the hills | Eyes: rifles and turrets close by |
| Iran | **Simurgh** | The great bird of the old stories: a mother drone that lets smaller ones out and calls them home | Jamming, fighters |

## 29e. Ships

The owner saw on December 27 that the Soviet page SHIPS has one picture and that of NATO two. The first plan had forgotten the ships. Now each union gets a fleet for the surface, with something from the first stage on, and each country a ship of its own that comes on top.

| Whose | Name | The idea | What beats it |
| --- | --- | --- | --- |
| Soviet Union | **Splinter** | A small, fast missile boat, from the first Dry Dock on. Cheap, thin, hunts large ships in packs | Quick small guns: Coxswains, turrets on the shore |
| Soviet Union | **Bristler** | A ship full of upright barrels. Shoots down aircraft, drones and missiles for the whole fleet around it | Shells and torpedoes: it can do nothing about ships |
| Soviet Union | **Groundswell** | A heavy gun ship: slow, tough, four long guns that reach a base from the deep channel | Submarines, small boats that come close, bombers |
| NATO | **Coxswain** | A small, fast patrol boat, from the first Naval Yard on. Hears submarines, and drops charges on them | Large guns, aircraft |
| NATO | **Dovecote** | A ship that carries drones. They rise together, strike far away and come home to load | Lasers, jamming, whoever gets close |
| United States | **Beeline** | One shot through everything in a line, over a very long way. Everybody sees the line while it charges | Whoever steps off the line, or comes from the side |
| France | **Ricochet** | A boat on wings: at speed its hull hangs over the water, and torpedoes and mines pass under it | Shots from many barrels: it is thin. When it stops it is a boat like others |
| Germany | **Seawall** | Carries a dome over the ships and the shore beside it | Torpedoes, beams, and boats that sail in under it |
| Pakistan | **Saltkeep** | A floating fort. At Ebb it sits down on the flats, digs in, and shoots faster than afloat | Aircraft, long guns: it is the slowest of all |
| Ukraine | **Hearthlight** | A workshop with a lighthouse: mends ships around it, and gives power to its base from the shore | Everybody: it has no weapon |
| Russia | **Black Ice** | The water around it freezes, and enemy ships stand fast in the ice | Long guns, aircraft, hovercraft |
| China | **Ninelink** | One long ship out of joined parts. When it breaks, its parts sail and fight on by themselves | Weapons that hit many |
| Egypt | **Noonday** | A barge with a burning mirror, hotter the longer it looks at one target | Many small targets, long guns |
| North Korea | **Night Net** | Nobody hears it lay its traps in the lanes. From near everybody sees them, and can shoot them | Drones on a sweep, small boats that go first |
| Iran | **Lenj** | A wooden mother boat with small fast boats around it. She builds new ones as long as she lives | Whoever goes for the mother |

### The sea of the maps

Measured with `dotnet run -c Release --project src/SpeedTest -- seas`, for every start place, only on water with room for a hull of 9 m:

| Map | Places for a yard, the worst start | Harbours joined at Ebb | Narrowest lane at Ebb, at Flood | Enemy bases in reach at Ebb with 62, 80, 105 m |
| --- | --- | --- | --- | --- |
| Northern Fjords | 51 | all 8 | 14 m, 42 m | 2, 7, all 7 |
| Great Delta | 12 | all 8 | 14 m, 30 m | 0, 0, all 7 |
| Salt Coast | 12 | all 8 | 14 m, 46 m | 0, 3, all 7 |
| Storm Coast (for eight, December 27, 2026) | 8 | all 8 | 26 m, 30 m | 0, 0, all 7 |
| Wadden Sea, White Sea, Malacca | 28 | no | only at Flood: 30 to 58 m | none |

- **On the large maps a fleet can sail to every enemy at every tide,** slow, still and low seas too. The computers did not know: they only sent ships at Flood.
- **A gun of 70 m reaches almost no base from the water, one of 105 m reaches every one.** That is what the Lamplighter and the Pike lacked, and what the Groundswell and the Dovecote are for.
- **No hull is wider than 9 m,** so that all fit through a lane of 14 m, one behind the other.

### Stages

First yard: Splinter and Coxswain. After the Drill Hall: Bristler. After the Tech Works or the Radar Uplink: Groundswell, Dovecote and the ships of the countries.

### Where 29e stands

**Done: the five shared ships,** with models, portraits, shots, sounds, words and crews that exist. The ten ships of the countries followed: see [below](#the-ten-ships-of-the-countries).

- **Shared rules,** as traits and rows of tables: `Role.Vessel`, a weapon that does more to what dives (`hunts`), and a light over the enemy (`flare`). [rules.md](rules.md#ships) says how they work.
- **Fair to a person.** Whoever stands under a star shell sees it hang in the air, with its edge drawn in the colour of an enemy, also when the ship is out of sight. The shell does not show where the ship is.
- **The computer** (`Builder.Fleet.cs`) has no line for a type. It asks the map what the sea is worth, builds its yard earlier where that is much, buys more of what reaches far, and gives a fleet an escort. A fleet sails when it is stronger than what waits for it, stands as far from its target as its guns allow, and goes home to be mended. Ships in front of its own base are answered by everybody who gets there, and by one of its defences that reaches them. Easy builds no ships, as before.
- **Survival:** from the third wave on, waves over the sea bring ships of the arsenal, the dear ones later.
### Where 29d stands

**Done: all fifteen,** with models, portraits, shots, sounds, words and a crew that exists.

- **Shared rules,** as traits and rows of tables: hiding behind a cliff, circling, gliding in, dodging, a photo of the way, small ones that fly out and come home, lifting a vehicle, landing anywhere to repair, a crate, a field of ice, one plane made of many. [rules.md](rules.md#aircraft-of-the-big-arsenal) says how they work.
- **Useful by themselves.** A Hammerhead looks for its cliff. A Cloudbreaker and a Solar Ibis stay over the place where they are sent. The small ones attack what comes near their mother. A hurt Boar lands away from the fight, repairs itself and takes off again. A Stork lands where it is sent, repairs everybody near it, and drops its crate when friends beside it fight.
- **Fair to a person.** Whoever is about to lose a vehicle reads "Lammergeier: drive away" over it, two seconds before it happens, and then "Shoot down the Lammergeier". A friend who gets off the hook lands softly. The ice shows its edge and its seconds. What hides or glides in is found by radar, scouts and whoever is near. None of this is news in the list.
- **The computer** (`Builder.Flyers.cs`) has no line for a type. It asks what an aircraft would hit, how much of it comes home from the anti-air that it has seen, and what a helper would bring. It sends bombers only at what they can reach, lifts vehicles, brings crates, and orders anti-air as soon as it has seen aircraft that bite.
- **Survival:** aircraft of this chapter come with the waves by air from the eighth on, every time another kind.

**What was changed, and why**

| What | Why |
| --- | --- |
| Splinter 110 damage over 74 m; charges of the Coxswain do double to submarines and reach 54 m | The Splinter lost to the Lamplighter, and the Coxswain to the Pike that it is made to hunt |
| Guns of less than 60 m count little for the computer at sea | It made 26 Coxswains in a match, which hit nobody on land |
| Groundswell 2,800, before 2,600; Dovecote 1,900, before 2,100 | The Groundswell destroyed 121 to 180% of its price, the Dovecote 83 to 123% |
| The Splinter is not called strong against the Harpoon Pier | The pier reaches further and sinks it with two hits |

**Measured** on December 27, 2026, all on Medium, main beside it with the same seeds:

| | Main | With the five ships |
| --- | --- | --- |
| Salt Coast, one against one: NATO to Soviet Union | 2 to 8, 10 of 16 finished | 9 to 9, 18 of 32 finished |
| Storm Coast, four players: the same | 3 to 9, 12 of 16 finished | 7 to 6, 13 of 16 finished |
| Yards on Storm Coast, NATO and Soviet Union | in 53% and 75%, after 13 min | in 84% and 93%, after 8 min |
| Ships of what is spent on units, on Salt Coast | 19% and 10% | 26% and 24% |
| Soviet Union on Wadden Sea, 100 matches | 64% | 58% |
| Survival on Storm Coast, four matches | 17, 18, 19 and 20 waves | 20 waves each time |
| Eight computers on Salt Coast, 20 minutes, a tick | 0.55 ms, 99% below 2.6 ms | 0.60 ms, 99% below 3.1 ms |

- **The countries** (`countries 100 Medium plain why`): 46 to 54%, only North Korea 64%. In 150 other matches it won 56%, exactly as on main.
- **Which prices:** the first two rows and the yards are with the last prices. The others are from before the Groundswell became dearer and the Dovecote cheaper.
- **Not as wished:** the Harpoon Pier stays rare, in 0 to 14% of the matches, though ships come more often: ships answer ships. Survival has become a little easier, perhaps because the friend and the player now have fleets too.
- **All of this is from before** the vehicles (#124) and gold and oil (#125) came in.
- **Not measured:** other levels, other tides, the two other large maps with the last numbers, and matches with weapons of mass destruction. Nobody has listened to the new sounds yet.
| Flak Tower: 30 for each shell, before 21 | It did half the harm of a Skyguard to aircraft: a base of the Soviet Union was worse off than one of NATO |
| Cloudbreaker 3,000, before 2,400 | The Soviet Union won only 37% against NATO |
| Sky Carrier 3,600, before 3,800; its small jets 100 for each missile, before 85. Arrow 1,800, before 1,900 | The United States won 26% at first. With 3,000, 115 and 1,500 they won 54%, but 68% when the vehicles and the gold of #125 were there |
| Arrow: 50 of 100 shots miss, before 85, 45 seconds to load, before 26, and a bomb of 850, before 950 | Two of them took 4,700 from a base in 90 seconds, and not one ever fell, not even to four turrets |
| Night Owl: bombs of 420, before 360 | Germany won 46% |
| Simurgh 3,100, before 2,500 | Iran won 72% |
| Lammergeier 1,200, before 1,400, and the computer counts lifting for more | It was hardly ever built |
| More fire for Swallow and Dragon Kite | They won too little for their price |
| Blizzard 1,950, before 1,700, and bombs of 220, before 240 | With the vehicles and the gold Russia won 66% |
| Hammerhead stays up for one second | With more it never hid |
| Solar Ibis: enemies in its light take 12% more damage from everybody | So it helps the whole army, not only a Pharos |
| Night Crane: two old biplanes for one price | The first hit does not end the attack |
| Fledglings cannot be called | The Falconer called the young ones of the Simurgh |
| The pointer knows that whatever flies goes straight there | It said "no way there" for every aircraft over land, the old ones too |

**Measured** on December 27, 2026, in the same way as 29a, 29b and 29c: Medium against Medium on Wadden Sea without weapons of mass destruction, each country against its own union without a country. "First" is with the aircraft alone, 100 matches each; "Now" has the vehicles (#124) and the gold (#125) too, 100 matches each, and 200 for the United States and Russia after their last change. One result of 100 can be 5 points off, one of 200 3 points.

| Country | First | Now | Its own aircraft, in how many of 100 matches |
| --- | --- | --- | --- |
| United States | 54% | 57% | Sky Carrier 70, Arrow 68 |
| France | 58% | 58% | Swallow 85 |
| Germany | 47% | 46% | Night Owl 77 |
| Pakistan | 52% | 52% | Lammergeier 53 |
| Ukraine | 52% | 55% | Stork 37 |
| Russia | 47% | 61% | Blizzard 73 |
| China | 54% | 56% | Dragon Kite 87 |
| Egypt | 58% | 51% | Solar Ibis 48 |
| North Korea | 55% | 51% | Night Crane 25 |
| Iran | 57% | 60% | Simurgh 81 |

- **The unions:** the Soviet Union won 166 of 300, 55%. Main with #125 but without the aircraft gives 55 of 100. With the aircraft alone it was 49 of 100.
- **How often each of the shared ones is built,** in 100 matches of one country: Hammerhead 54 to 66, Cloudbreaker 23 to 66, Boar 62 to 78, Storm Glider 69 to 84.
- **A small base of a beginner:** a base building, two power plants and a factory, with nobody who commands. Aircraft for about 3,000 to 4,200 attack it for 90 seconds. What they take from it, counted in money:

| Attack | No anti-air | 2 Skyguards | 2 Flak Towers | 4 Skyguards | 4 Flak Towers |
| --- | --- | --- | --- | --- | --- |
| 4 Hammerheads | 6,100 | 540 | 1,210 | 440 | 310 |
| 1 Cloudbreaker | 6,850 | 800 | 1,640 | 120 | 780 |
| 2 Boars | 4,470 | 590 | 1,170 | 210 | 450 |
| 3 Storm Gliders | 6,800 | 450 | 730 | 530 | 0 |
| 5 Night Cranes | 2,550 | 1,150 | 1,630 | 850 | 1,040 |
| 2 Night Owls | 1,940 | 720 | 1,400 | 630 | 1,130 |
| 2 Arrows | 1,410 | 2,320 | 2,680 | 2,000 | 2,910 |

  Two turrets for 1,800 to 1,900 save the base and shoot down nearly all of them; without any, one Cloudbreaker takes it apart. Only Arrows do more when there are turrets, because they hit those; they are the answer to them. The Sky Carrier and the Simurgh stay out of reach and take nearly nothing from a base with turrets: send fighters after them.
- **Speed:** eight computers with eight countries, 20 minutes with bases, two matches: 0.77 and 0.81 ms a tick, 0.77 and 0.80 without the new aircraft, all four measured side by side. Up to 38 of them were in the air at once.
- **The expected fingerprint** of the crowd test did not change: nobody in it is new.
- **Survival:** a computer on Medium with a friend survived all 20 waves in 6 of 6 matches (measured before the vehicles and the gold).
- **Not as wished:** Russia is at the upper edge and Germany at the lower one; main gave them 57% and 50%. Flak seldom hits an Arrow. The base of a beginner, the time of a tick and the "First" numbers are from before the vehicles and the gold.
- **Not measured:** other maps, other levels, and matches with weapons of mass destruction. Nobody has listened to the new sounds yet; they were only measured.

### The ten ships of the countries

**Done**, with a model, portrait, shot and sound for each. The snare, the small boat and the part of the long ship have models too. A ship speaks with the voices of its country and its union.

- **Shared rules:** wings, a hull that sits on the ground, power for a base, breaking into parts, small boats and snares are words in `traits`, so any ship can have them: [rules.md](rules.md#ships). The dome, the ice, the repairs, the burning mirror and the shot through a line are the ones of the buildings and vehicles.
- **Fair to a person.** Both sides see how far the ice reaches, and it takes some seconds to grow. A snare has a bright ring for whoever comes within 26 m, and everybody can shoot it. A ship that is held or frozen shows what holds it, and it can still shoot. None of this makes news.
- **The computer** builds the ship of its country before more of the usual ones, and one or two of those that only help others. A torpedo ship comes first when the enemy has ships.
- **What costs nothing counts for nothing:** snares, boats and parts are no losses in the record, leave no wreck, and never take the last places on the map. Snares take no vent.

**What was changed, and why**

| What | Why |
| --- | --- |
| Beeline 2,300 and 430 damage, before 2,000 and 330 | It lost to every ship of the same price nearby, and then computers built nothing else |
| Night Net 230 damage, Black Ice 136 and 2,150 health | Both lost nearly every fight |
| Ricochet 1,000, before 1,100; Noonday 2,000, before 1,900 | The one was seldom worth its price, the other was built 14 times in a match |
| Only what is shot breaks into parts | A player who was out got three ships back when his Ninelink was removed |
| In survival, parts and boats without a mother belong to the wave | A wave counted as beaten while they still fought |
| A snare takes no orders and looks for no way | It is so slow that the search divided by zero |

**Measured** on December 27, 2026, on Medium, Salt Coast, 20 matches of one against one for each pair, before the aircraft (#131) came in and before the last small changes of prices:

| Ship | In how many matches | At once | Destroyed, of its price |
| --- | --- | --- | --- |
| Beeline | 100% | 7.5 | 97% |
| Ricochet | 85% | 3.4 | 96% |
| Seawall | 95% | 2.0 | 61% |
| Saltkeep | 100% | 3.2 | 72% |
| Hearthlight | 100% | 2.0 | no weapon |
| Black Ice | 100% | 3.6 | 50% |
| Ninelink | 100% | 1.0 | 47%, without its parts |
| Noonday | 100% | 6.3 | 72% |
| Lenj | 90% | 1.0 | 26%, without her boats |

**Measured again with the aircraft in,** on December 27, 2026, on Medium, with the same seeds on main (#131) and on main with the ten ships:

| | Main | With the ten ships |
| --- | --- | --- |
| The countries, 100 matches each on Wadden Sea: United States, France, Germany, Pakistan, Ukraine | 63, 52, 52, 62, 48% | 60, 46, 52, 54, 47% |
| Russia, China, Egypt, North Korea, Iran | 58, 52, 49, 45, 54% | 56, 50, 60, 44, 57% |
| Eight computers on Salt Coast, 20 minutes, three matches, a tick | 0.64 ms, 99% below 3.3 ms | 0.66 ms, 99% below 3.4 ms |
| Survival on Storm Coast, four matches | not measured | 20 waves each time |

- **One result can be 5 points off.** France and Egypt moved most, 6 down and 11 up. On Wadden Sea few ships are built, so this is hardly the work of the ships alone.
- **With two unions without a country,** on Salt Coast: NATO won 7 and the Soviet Union 4 of 24 matches, 13 did not end in 45 minutes.
- **Night Net:** the computer never built it at first, because its rule for torpedo ships asked only for those that dive. Now it is there in 87% of 16 matches against Germany, and destroys 111% of its price. The 44% of North Korea are with it, the other numbers are from just before.
- **Not as wished:** North Korea is under the 47% that we want, with the ships and without them, and France is now at the edge. Black Ice, Ninelink and Lenj destroy less than half of their price themselves. What the ice, the parts and the boats do is not counted there.
- **Not measured:** other levels and tides, the other large maps, and matches with weapons of mass destruction. Nobody has listened to the new sounds yet.

## All of it, weighed again

On December 28, 2026, after all parts were in, the unions stood at 58% for the Soviet Union on Wadden Sea and at about 61% for NATO on the big maps. [countries.md](countries.md) says where they stand now. The numbers of 54 units and buildings, 25 weapons and three upgrades changed; [armies.md](armies.md) has them all.

| What | Why |
| --- | --- |
| Skiff, Hammerhead and Mule cost a little more. Both extractors last longer, and the one of the Soviet Union costs 1,450, before 1,250 | They decide the opening on Wadden Sea |
| Arc Rounds 30% of the damage, before 40%. Water Jets 14% faster, before 22%. Fire Shells burn 6 seconds, before 4 | Upgrades move only the big maps, where NATO was ahead |
| Soldiers of the countries last longer or cost less: Blade Dancer, Frost Walker, Wind Rider, Mole, Volt Trooper, Stoker | They destroyed the least for their price |
| Groundswell, Black Ice, Noonday, Icebreaker and Pike cost less or last longer | They lost more than they destroyed |
| Colossus 5,600 with 5,400 health, before 4,400 with 6,500 | It was the best that money could buy |
| On Hard and Admiral the computer wants far less of what is quick | Only NATO has quick units that are also good, so the Soviet Union hardly won there |
| The bomb bay of the Zeppelin reaches 18 m, before 14 | Airships keep a distance from each other now. With 14 m only the one in the middle hit |
| In large matches a computer takes one more kind of defence after 14 minutes, before never | The special turrets were hardly ever built there |
| Each commander likes some types a little more for a whole match, and a gun without reach counts for less | It bought the same two or three units again and again |

**Matches of four ended less often with these numbers.** On Hard with a slow sea, 60 minutes, seeds 3001 to 3020, on Storm Coast 9 of 20 ended, before 18, and on Great Delta 14. One look inside such a match showed three old faults of the computers, which the new numbers only brought to light: everybody avoided an enemy whom others attacked, so three equal ones stayed for ever; a strong army that had never seen the factories of its rival took one lonely vent after the other instead of going to his base; and it attacked the last enemy with as many as he had, not with more. With these repaired 15 of 20 end on Storm Coast and 17 of 20 on Great Delta. One such count can be 2 off. Tried and taken out again: a larger army to set out with (9 and 11 of 20: it misses the Ebb), and going for the factories past the defenders of every weaker rival (7). Not the cause: turrets, upgrades and giants.

**Seldom built on the big maps,** in 441 matches one against one to four against four, counted for each player who could:

| Unit | How often | Why it stays for now |
| --- | --- | --- |
| Iron Watch, Storm Coil, Lens Tower | 0 to 3% | On Wadden Sea they stand in 30 to 84% of the matches. On a big map a turret waits where nobody comes |
| Furnace | 3% | Where it was built it destroyed 271% of its price |
| Hornets | 3% | 221% of its price, but it comes late |
| Pharos, Vanishing Gun, Falcon Loft, Tunnel Gun | 5 to 10% | As with the other turrets |

**Loses more than it destroys:** Pulse Array 12% of its price, Windmill Coil 15%, Storm Coil 20%, Shield Bearer 23%, Riflemen 23%, Mole 29%, Volt Trooper 31%, Blade Dancer 40%, Frost Walker 44%, Wind Rider 44%. Some of that is their work: a shield and a trap are not there to destroy. The rest is open.

## Order

29a comes first, because it also lays the ground for the others: room in the build menu for more pictures, own types that come on top for each country, the shared effects (lightning that jumps, freezing, switching off, taking over, a shield with a store) and a computer that chooses by what a type is good for, without a line of code for each. Then 29b, then 29c, then 29d. Two may run at the same time when the first is in. Survival waits for the first parts, because waves are better with more kinds of enemies.
