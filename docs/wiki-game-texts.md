# Texts of the game that the wiki's writers stumbled over

Found on December 31, 2026 while every page of the wiki was held against the tables and the code ([wiki-style.md](wiki-style.md)), and **repaired the same evening** in `data/game` and `data/maps`, with their lines in all twelve other languages. None of them is spoken by a recorded voice. The tables below say what stood there and why it changed; the words in the game are sometimes shorter than the column "Better".

Decided on the way:

- The Lammergeier flies at 18 m, so "soldiers with rifles" was wrong there too.
- "One in a match" of the giants became "You can build only one in a match". The other languages said it well already.
- A unit that everybody can shoot at says "All enemies" on every card now. The Stork had a word of its own.
- Not changed: `stork` and `hearthlight` job ("near it" is plain enough).
- Texts in the code that say "in high water" (a hint while it loads, the medals, How to play, building on low ground) are still so. They are not on this list, and tests look for some of them.
- What `data/maps` says about the land is only shown in the wiki, so it has no other languages.

## Wrong: the card says something the rules do not

| Where | Says | True | Source |
| --- | --- | --- | --- |
| words.txt `hush` weak | Soldiers with rifles | It flies at 14 m, rifles reach 12 m up. "Anti-air, fighters" | units.csv, weapons.csv `ceiling_m` |
| words.txt `simurgh` weak | many soldiers with rifles | It flies at 23 m. "Anti-air, fighters, jammers" | the same |
| words.txt `fledgling` weak | soldiers with rifles | It flies at 17 m. "Anti-air, jammers" | the same |
| words.txt `black-ice` strong | hovercraft | The ice only takes ships | effects.csv `rime`: hull |
| words.txt `missile-silo` job | Everybody sees when you build it | Everybody is told when it is finished | Match.Bases.cs, Battle.Powers.cs |

## Easy to misunderstand

| Where | Says | Better |
| --- | --- | --- |
| words.txt `static`, `hush` job | half of all enemy missiles miss | half of the guided missiles fired at units near it miss (rockets are not affected) |
| words.txt `ash-storm` job | Enemies inside cannot aim and lose health | Nobody inside can shoot, and everybody loses health, your own units too |
| words.txt `panther` job | The best tank in a one-to-one fight. It shoots down one missile every 9 seconds | Up close the Bulwark is ahead. "one guided missile": rocket grenades get through |
| words.txt `arrow` job | Every second shot misses it | Half of all shots miss it |
| words.txt `rusalka` sea | nobody sees her in deep water | hard to find in deep water |

## Stiff English

| Where | Says | Better |
| --- | --- | --- |
| words.txt `haversack`, `humpback` weak | Turrets against aircraft, fighters | Anti-air turrets, fighters |
| words.txt `stork` weak | Everybody | Anything that shoots |
| words.txt `stork`, `hearthlight` job | near it | nearby |
| words.txt `field-hospital` job | wherever they are in peace | wherever they are, once nobody shoots at them |
| words.txt `oil-refinery`, `oil-works` job | Each further one in the same base earns less. It burns everything near it when it falls | Each extra one in the same base earns less. It explodes when it is destroyed |
| words.txt `deep-cradle`, `casting-pit` job | in the open. Everybody hears it | Everybody is told, and can see it |
| words.txt `siege-mortar` job | shoots 185 m far | reaches 185 m |
| words.txt `longshot` job | Shoots 105 m far | Reaches 105 m |
| words.txt `storm-glider` sea | Half again as strong over water | 50% more damage over water |
| words.txt `crossing-rig` job | takes enemy buildings that are badly damaged | captures badly damaged enemy buildings |
| words.txt `lammergeier` sea | At high water what it drops into the water is gone | Vehicles dropped into deep water are lost |
| words.txt `workshop-walker` job | also in a fight | even in a fight |
| words.txt `steppe-raider` job | when nobody shoots at it | when it isn't under fire |
| words.txt `dovecote` job | They hit one target from very far away and fly back | They attack one target from long range, then return |
| words.txt `longlight`, `domna` | One in a match | You can build only one in a match |
| effects.csv `icebound` | Stands fast in the ice but can shoot | Stuck in the ice but can shoot |
| effects.csv `salt` | slows everybody near it | slows nearby enemies |
| upgrades.csv `sun-dishes` | Who is hit by a vehicle shoots 40% slower | Units hit by a vehicle shoot 40% slower |
| data/maps `about`, `lands` | In low water, In high water | At low water, At high water |
| data/maps/coral.json, ember.json `lands` | Nobody gets up there; They never fall dry | Nobody can climb them; They never dry out |
| data/maps/fjords.json `lands` | who is on it sinks | anyone on it sinks |

## Documents that are older than the rules

- docs/arsenal.md: mines pass under the Ricochet (no such rule in `World.Mines.cs`).
- docs/rules.md: a Hacker outreaches every turret (Falcon Loft, Firework Battery and Vanishing Gun reach further).
- docs/characters.md: Stepovenko sends twice as many vehicles, Tarbrook builds twice as many drones (`characters.csv` says otherwise on most levels).
- docs/countries.md: hypersonic missiles are too fast to shoot down (a laser stops those of the Carrier Hunter).
- The links of a Ninelink have no `made_by`, so a dock does not repair them. Perhaps an oversight.
