# Who is who in a crowd

Does one know the vehicles apart from the height at which people play? `tools/apart.py` measures it.

## How it is measured

- `--apart=FOLDER --plan=FILE` (`game/KnownApart.cs`) puts up a mixed battle on a real coast, lets both sides fight for 2.5 seconds and takes the picture at 205 m and at 130 m, 1920 × 1080, High. It writes down where each unit stands in the picture.
- Six battles: 20, 40 and 80 units by day, 40 by night, in snow and in a storm. All 35 vehicles come equally often, with some men and aircraft. Any kind fights on either side, so nobody can guess the side from the kind.
- `tools/apart.py sheets` marks up to 20 units in each picture with four corners. A fresh judge has seen only the pictures of the menu, and says for each mark which kind it is and which side. One judge for each height, so that the nearer picture does not help.
- `tools/apart.py count` compares.

## First measurement

| | Marks | Kind right | Side right |
| --- | --- | --- | --- |
| Vehicles, 205 m | 89 | 87 % | 99 % |
| Vehicles, 130 m | 89 | 84 % | 100 % |
| Men, 205 m | 17 | 59 % | 94 % |
| Men, 130 m | 17 | 94 % | 100 % |
| Aircraft, 205 m | 11 | 82 % | 100 % |
| Aircraft, 130 m | 11 | 73 % | 100 % |

The goal (kind 80 %, side 95 % at 205 m) is reached for vehicles before anything is changed. Each kind was marked only one to three times at each height, so the share of a single kind says little.

![All 39 wrong answers](long-run/apart-wrong-1.jpg)

What was wrong for vehicles, 26 answers of 178, sorted by looking at each picture:

- **Something lies over it, about 21**: flames on its own roof (Markhor, Skiff Lancer, Chameleon), an explosion or thick smoke (Refractor, Lightkeeper, Mirror Tank, Sun Chariot, Halberd, Panther), the Zeppelin (Mule, Colossus, Base Carrier), trees (Gold Crawler), another unit (Crossing Rig, Gold Runner).
- **It looks like another, about 5**: Halberd for Bulwark, Halberd for Panther, Thunderhead for Drone Truck, Lightkeeper for Chameleon (the star of its own shot covers its lens), Mule for Lightkeeper.
