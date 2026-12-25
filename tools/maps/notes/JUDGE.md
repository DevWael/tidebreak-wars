STRICT JUDGEMENT OF THE FOUR BIG MAPS

**What I judged**
- Copies are in /tmp/claude-0/s/224686293512/scratchpad/big/judge/. Crops are in its folder c/. They are named MAP-X-Z.png after the crop centre in map metres; the left half is Ebb, the right half Flood, enlarged 3 times. s1 to s3.png are fort and bridge close-ups at 100 m half-width.
- I looked at 10 crops each of fjords, great-delta and salt-coast, and 8 of storm-coast, plus wholes, plans, 1.5 pictures and small maps. I compared them with white-sea, bay-of-the-mount and nile-delta.jpg. Real aerial pictures I compared only from memory.
- Copy times: fjords 13:30, great-delta 13:35, storm-coast 13:36, salt-coast 13:39. Salt-coast-0 was half written at the first copy, so I copied that set again.
- **Fjords was rendered again at 13:41, after my copy.** I glanced at the new Ebb picture only; what it changes is noted in the fjords part.
- All places are x,z in map metres. Heights and dry shares come from the current .rules.npz files, not from the pictures.
- Bridges are not drawn in these pictures, so I cannot judge how they look. In fjords and salt-coast I see no wall line around the forts, only a plate with a ring of dots. That may be the preview and not the map; the owner of big.py should check.

**Marks (1 to 10)**

| Map | Natural | Variety | Excitement | Orientation |
|---|---|---|---|---|
| fjords | 5 | 4 | 6 | 7 |
| great-delta | 6 | 5 | 7 | 7 |
| salt-coast | 3 | 5 | 5 | 5 |
| storm-coast | 7 | 7 | 7 | 8 |

**Faults that all four share (worth one common fix)**
- Every base is a smooth, flat, textured pad about 170 to 200 m wide, at 7 to 8.6 m.
- Harbours are short inlets of even width with a round end.
- Small forts are copies of one shape per map, and nearly all sit 250 to 350 m from two neighbouring bases. That is a scheme the player will notice.

---

## 1. FJORDS (Northern Fjords)

**1. Real land?** From far away, half yes: the archipelago is believable. Close up, no.
- **Mountains are loaves.** Each is a separate sausage 150 to 250 m long with rounded ends, set down on flat heath: (170,420), (850,440), (1270,590), (1290,1490), (550,1550), (1510,1080). None has a foot, a side valley or scree. Real fjord land is one massif that the water has cut.
- **Fjords do not cut mountains.** The heads at (1625,590), (1500,1290) and (1320,1270) are round and end in flat heath. No valley leads on and no stream comes in.
- **East wall is a comb.** For x > 1810 there are parallel ridges at equal distance running straight east. Their front is a nearly straight north-south line, z 800 to 1900. It is the most mechanical thing in the picture.
- **Repeated blue-white lens lakes.** There are dozens, all of one size and one glassy texture, most lying along the same diagonal: (317,235), (227,555), (1480,570), (1577,610), (1710,433), (1743,873), (1749,1159), (1783,1267), (1563,1372). They look like stickers. The one at (1743,873) lies across a ploughed field.
- **Base pads.** There are eight grey blotched discs about 180 m wide with one texture, for example (350,420), (1690,660), (1590,1240), (250,950). They look like bald patches or car parks.
- **Ice is one pale noise.** Over about 900 x 1400 m it has no cracks, pressure ridges, snow drift or tide crack at the shore. The existing white-sea.jpg is much better. Its outer edge is a smooth curve without a reason (600,150). At (1010,930) open water pushes a round-ended tongue into it.
- **Shoals at Flood** are flat teal shapes in one colour with a hard outline: (790,690), (740,1040), (870,1110), (980,1030).
- **Rock needles** at (390,100) and the skerries all run in one stretched diagonal direction.

**2. Empty or repeated**
- Outer sea: x < 150 at all z, and z < 80. The outer islands have houses, but most hold no vent and no reason to land.
- South-east corner, x 1500 to 1800, z 1400 to 1760: one road, one loaf mountain, nothing to win.
- The ice south-west of the fortress, (600 to 850, 850 to 1200), is a flat white plain with shoals and only one vent.
- The bases on the islands (1, 2, 7, 8) are the same recipe: a disc, two or three loaves, one round harbour.

**3. Another battlefield at Flood?** In the west and middle yes, strongly: the ice road becomes sea and the bases become islands. In the east (bases 3 to 6) hardly anything changes. **At 1.5 the map already looks like Flood**: the dry share is 53% at 1.5 and 49% at 3. The tide is one switch, not three phases. In my copy bases 4 and 5 play the same map all the time.

**4. Fortresses**
- **Sound Fortress (948,842):** the right place, in the middle of the ice with bars leading to it. But it is a plain seven-sided plate with the same grey-brown as the mud flats. It has no keep, tower or shadow of a wall that I can see, and an empty court. Its island is the fortress outline and nothing else, so it does not sit on a rock. Its three ramps are identical tabs.
- **Frozen Sound Fort (328,693):** a good place, blocking the sound.
- **Kelp Fort (845,1338):** a good place.
- **Narrows Fort (1090,582):** a square stuck on the shore.
- **Pass Fort (1735,961):** a square carpet on a meadow. A road passes 20 m from it and does not enter. Its weak side was said to "open at Ebb", but no tide reached it.
- All four small forts are the same square of about 80 m.
- **In the newer picture** Narrows Fort stands on its own shoal, Pass Fort has flats at the fjord head, and the neck between bases 5 and 6 became flats. These are the right corrections. I did not check them at Flood.

**5. Orientation:** good. White ice in the middle, sea west and mountains east read at once in the small map. The great fortress is seen there only as a brown blot, and the small forts vanish. The starts split into "island" and "mainland", but inside each group they cannot be told apart.

**6. Five changes, in order of effect**
1. Tie the loaves together into massifs. On the mainland, let ridges start at the east wall and run to the sea, with each fjord between two of them and steep walls on at least one side. Give each island one mountain with side ribs, a scree foot and valleys, not two or three sausages.
2. Rebuild the ice:
   - crack plates 10 to 40 m wide, refrozen leads, drift stripes, and a broken blue-grey tide crack 4 to 8 m wide along every shore;
   - a ragged outer edge with floes;
   - ice that breaks in stages: thin channels open at 1.5, the thick middle only later.
3. Take away about three quarters of the lens lakes. Make the rest different (5 to 60 m), in hollows below cliffs, with a brook to the sea. Break the comb east of x 1810 with cross valleys and ridges of different length.
4. Give the fortresses rock and a face. Sound Fortress needs an irregular crag 20 to 40 m wider than the walls, a keep, dark walls, snow roofs and a harbour side. Each small fort needs its own plan: a tower on a skerry, a battery on a cliff, a barrier wall across the pass, a ruined star.
5. Give each start a character instead of the disc: a fishing town, a quarry, a whaling station, a farm valley, a shipyard. The pad should follow the land and be patchy. Put something to win on two outer islands and in the south-east corner.

---

## 2. GREAT DELTA

**1. Real land?** The best at first sight from far: river, fields and mud creeks are convincing. The machine shows in these places.
- **Base plateaus.** There are eight smooth lawns about 170 to 200 m wide, raised to about 7 m, with one blurred green. Each has 3 or 4 brown paths meeting in an X or star in the exact middle, and a black cut edge to the river: (630,182), (1276,196), (1730,526), (1690,1076), (1290,1510), (662,1492), (300,1086), (186,512). Among such fine fields they look like golf greens, and they are the strongest fault. A delta has no plateaus with cliffs.
- **Horseshoe lakes repeated.** I count seven of nearly one width: (540,560), (230,850), (1080,360), (1550,980), (600,1320), (1060,1040), (1290,1340). Almost every field block has one. The one at (540,560) is a perfect horseshoe.
- **River mouths outside the frame.** The dark river bed goes on under the sea as a sausage with a round end: (-100,1740), (2110,1820), (2160,810). There is no bar and no fan of sand.
- **Fords are pale rectangles** with hard straight edges across the river: (1027,600), (1240,760), (1397,1240), (1550,1347), (1417,1413). The last three lie within about 200 m. They look like glass plates.
- **Water logic**
  - The "arm" at (1790 to 2000,1110) begins at the cliff of base 4 from nothing.
  - The canal piece (1650,993) to (1723,966) has two blind ends.
  - At (1110,1348) a green plug about 25 m wide closes the whole creek, at Ebb and Flood.
- **Creek Bridge is in the wrong place.** The road ends at the cliff at (1085,1322). The plan's bridge (1118,1350 to 1163,1332) starts on that plug and runs across land with a white house. The other bridges I checked meet their roads.
- **Jungle edge** is a nearly straight diagonal from (-320,470) to (560,80), with fields hard against it.
- **Limestone rocks** at (1530,290), (1660,190) and (-90,940) stand like dropped stones with a black shadow and no foot.
- Some farm tracks run dead straight through all field borders, for example (790,400) to (1020,275).

**2. Empty or repeated**
- South coast z > 1580, x 200 to 900: mud, mangrove and dune bars, with one salvage field and no vent.
- South-east spit, x 1600 to 2000, z 1290 to 1800: nothing.
- North-east field, x 1560 to 1950, z 0 to 300: nothing apart from base 3's own things.
- West edge, x 0 to 150, z 600 to 1300: fields only.
- The field pattern has one scale everywhere. After four crops I could not say where I was without the river.

**3. Another battlefield at Flood?** Yes, the best of the four. Dry land goes from 74% to 55% to 32%. Roads become causeways, the fields become sea, and the polder (940,1140) floods already at 1.5. Weak point: at Flood the plateaus become eight equal green islands with thin roads, and the west (x < 250, z 600 to 1250) becomes one empty lake.

**4. Fortresses**
- **City of the Nine Arms (989,800):** excellent place at the fork of the river, by far the best landmark of all four maps, with two vents inside. But the double ring of equal red roofs along the wall is copied all round. The city also turns its back on its river: no quay, no harbour, no suburb at the gates. The broken northern wall (1017,672) cannot be seen as broken; it looks like one more gate path.
- **Heron Rock (394,334):** the best small fort. It stands on a rock, is seen from far and becomes an island. Its cliff is a thick black and white line like a pen stroke.
- **Stone Ferry (1563,463), Fork Fort (1506,1452) and Mouth Fort (421,1372):** the same pentagon with the same four or five red roofs, turned. Stone Ferry stands only 178 m from base 3 and belongs to it from the first minute. Fork Fort has a real reason, the point between two arms.

**5. Orientation:** good. The city, main river, forest north and sea south are clear in the small map. The small forts are weak there, and Stone Ferry is easily taken for a village. The starts differ in place but not in character: eight lawns with a cross of paths.

**6. Five changes, in order of effect**
1. Replace the eight lawns by eight kinds of dry ground: an old river bank, a tea or orchard terrace, a brick works, a market town, a temple-free village mound, a dune ridge, a cleared piece of jungle, a harbour quay. The edge should fall in terraces or a grass slope over 15 to 30 m, cut steep only on the outer bend of the river. Fields should run into the pad, and paths should follow its edge instead of meeting in a star.
2. Cut the horseshoes from seven to three with different age: one open water, one reed swamp, one only a curved field pattern. Use the freed blocks for other things: fish ponds, a wide marsh, a dyke breach with a scour pool, an orchard.
3. Repair the water. Make fords diagonal bars of sand, 30 to 60 m wide, with ragged edges. Give the mouths bars and fans. Connect or delete the blind canal and the arm at base 4. Open the plug at (1110,1348) and move Creek Bridge to the road end at (1085,1322).
4. Make the city worth the fight: a river harbour with quays on the east side, suburbs and market outside two gates, a visible rubble fan in the broken wall, a raised citadel, and blocks of different density. Rebuild Stone Ferry as a double ferry fort on the river bank, further from base 3. Give each small fort its own outline.
5. Put a reason on the coast: a vent or wreck on the bars at (550,1720), a sluice or fish station on the south-east spit at (1800,1600), a quarry between the rocks at (1600,230).

---

## 3. SALT COAST

**1. Real land?** No. This is the weakest of the four, although single parts (salt crust, canyon texture, mangrove) are the finest.
- **The land is a square.** The coast follows the frame on three sides: north at z about 75, west at x about 80, east at x about 1840, with square corners. Reefs are cut off by a ruler at z 75, x 870 to 1250. The small map shows a square biscuit. This alone ends the belief.
- **The tableland is not high; it lies in a ditch.** All mesas are surrounded by an inward trench, and at Flood a moat of water runs around and into every one: (1300,1040), (1350,1270), (1560,1550), (960,1700) and the whole south. In the file I read mesa tops at 3 to 4 m, the trench at 1.5 m, and the land around at 3 m, while the base pads stand at 7 m. The plan promises "High and dry". This is a fault in the height field, not taste.
- **Craters.** The same fault makes round pits with a lump in the middle: (305,470), (529,537), (629,537), (883,450), (937,497), (1070,520), (1123,573, heart-shaped), (1605,205). At Flood they become ring ponds without any inflow.
- **Punched circles.** At Flood there are perfect round pools in front of the breaches of Cistern Hill (1570,590) and Canyon Watch (1210,1520). They were cut so that the tide reaches a gap inland.
- **Base mesas.** Eight smooth round tables have a red-white rim line, with straight brown bars laid over as ramps. The bars show through each other: (304,936), (1010,300), (440,1450), (1480,1412).
- **Dunes.** Three patches of the same five to seven parallel diagonal waves with one spacing end as blocks: (430,730), (480,1150), (1000,480). The crescents are copies of one shape.
- **Sand tongues** are straight orange planks with square ends: (600,1570) to (760,1740), and (1180,1120).
- **Water logic**
  - The dry river at z about 940 runs from the east sea to the lake, and the one at (80 to 540,1060) from the west sea to the lake. Both have two mouths and no source.
  - The channel in the lake has an even width of about 100 m and ends round like a swimming pool at (930,1500).
  - Side inlets such as (290,1690) end in a point against rock.

**2. Empty or repeated**
- The whole south, z > 1650, x 150 to 1800: brown plates and two roads that leave the map, with one vent at (689,1675).
- The west cape (150 to 350, 200 to 400), the point at (150,720), and the north-east (1500 to 1750, 150 to 350) are bare sand with one hamlet each.
- The mangrove (1260,250) is beautiful but no fought-over vent lies in it. The "Mangrove Vent" is 250 m south at (1233,505).
- The west side of the lake (700,900) is a plain with scattered dark spots of one kind.

**3. Another battlefield at Flood?** The lake yes, and it is a great idea: a white plain becomes sea, dry land 71% to 56% to 32%. The rest becomes confused: grey half-covered film over the capes, moats and ring ponds, so one cannot see what is land. The rule "only the roads around it carry tanks" is not what the picture shows. The roads at (1160,1250 to 1390), (1180,860) and (285,1130 to 1300) lie under water at Flood. Perhaps tanks can still wade there; I did not test it, but no player will think so.

**4. Fortresses**
- **Fortress of the Salt (979,942):** a good place on a spur over the narrows, and the breach to the ford is a good idea. But it is sand on sand. In the small map it is a bump. The court is empty, with no keep and no water, and the three ramps are identical planks. A dead ditch lies around its south side.
- **Customs Rock (705,424):** the best small fort. It controls the inlet and the sill, and one understands why it stands there.
- **Cistern Hill (1578,625) and Canyon Watch (1215,1481):** pentagons on open sand with a round pool. The tide has no business there.
- **Fort of the Wells (330,1218):** a dune runs through it, and the coast road runs under its breach ramp.
- All four are the same broken pentagon with the same dots.

**5. Orientation:** the white lake and dark channel are a very strong sign, and the dunes help. Everything else is one beige: bases, forts, ramps and roads have the same colour and nearly vanish in the small map. The starts are the same table with a round pool in front. Only base 6 (at the lake) and base 2 (beside the mangrove) are different.

**6. Five changes, in order of effect**
1. Turn the tableland the right way up. Tops should be at 12 to 20 m, with cliffs falling outward to a talus slope and no trench. Fill all the ring pits. After that check that no water appears at Flood except from the sea or a wadi mouth. As a test, water at 3.0 m must be connected with the sea.
2. Redraw the coast so that it does not follow the frame: a big headland that leaves the map in the north-west, a deep bay in the east, a coast that runs diagonally out of the picture, reefs parallel to the shore and not to the edge. The south should go on as real highland with two or three large canyons.
3. Give the bases other ground than the round table: an oasis with palms, a wadi terrace, a port town on a sand spit, a canyon mouth, a salt works, a reef harbour. Build the ramps as eroded slopes of the same rock, with no transparent bars.
4. Make the forts readable. Use a darker red stone or white plaster, a keep, a palm court or cistern, and a dark shadow edge. Move Cistern Hill to a cliff edge at a wadi and Canyon Watch into the narrow place of the canyon. Let their weak side be a dry-river bed that floods, and delete the round pools. Give each its own outline.
5. Make sand and rivers natural: dune fields that fade out into sand sheets, with spacing from 30 to 90 m and crescents of three sizes; wadis that start in the canyons and fan out at one mouth. Lift the ring road clearly above the Flood. Add prizes in the south plateau, in the mangrove and on the west capes.

---

## 4. STORM COAST (4 players, 1200 x 1120 m)

**1. Real land?** Mostly yes; the only one I would take for a real place at first sight. Rock platforms, stacks, heather, hedges and tidal creeks are right, and the land goes on outside the map. What gives it away:
- **Harbours are machine-cut.** The basin of base 3 at (1000,770) is an octagon with a black rim, followed by a channel of even width to (950,1040). The inlets of bases 1 (300,300) and 4 (400,930) have even width and a round or square end.
- **Ruler edges at Ebb.** The rock platform ends in straight lines at (325, 820 to 950). The flat west of the sluice channel ends in a right angle at (820,1040). The shore at (1060, 1000 to 1120) is straight.
- **Quicksand** is drawn as onion rings like height lines: (545,470), (820,445), (855,650), (740,710). It looks like a map symbol, not ground.
- **Heather disc** about 190 m wide around Moor Redoubt (1054,412): an even circle laid on the fields. The other heather patches outside have the same hard border.
- **Polder** (740 to 930, 860 to 980): the basin is a nearly symmetric T with a matching field block left and right.
- **Dark round hole** in the channel at (465,757), clearly visible at Ebb and Flood.
- **Black V-shaped cuts** in the fortress rock at (590,625) and (625,650), and two identical beige ramps at Gun Rock. These are tools, not erosion.
- **Base greens** are smoother than their surroundings, but much better than on the other maps because hedges and field lines go through them. Base 1 (334,408) still has a clear round lawn edge.
- Small: wood edges are fringed by long diagonal shadow stripes, and the roads have hard kinks at (842,212) and (1027,680).

**2. Empty or repeated**
- Sea in the south, x 200 to 1050, z > 1040, and in the north-west, x 0 to 450, z < 50, is without content. The only fought-over sea vent is at (59,759) or (179,789).
- East strip x > 1050, z 520 to 1120: a fine wooded valley with one salvage field. The far bank of the river has no role.
- The northern bay (850,50) is a beautiful beach with one salvage field and base 2's own vent.
- The most interesting farmland lies outside the frame. The owner complains of small maps, and this one is only 1200 m wide. Every base is only 357 to 394 m from the great fort, about one minute by tank at the 6.5 m/s of the contract, so all routes lead to one point.

**3. Another battlefield at Flood?** Yes. The bay is a highway at Ebb and closed water at Flood. Both forts in the bay become islands, and the river in the east fills. Dry land goes 70% to 50% to 41%, and the 1.5 step looks different from both ends (the northern half of the bay stays dry), which is excellent. Weak point: around bases 1, 2 and 4 the land itself hardly changes. The polder floods only in single fields, like a chess board. That looks random; low fields should fill together from the sluice.

**4. Fortresses**
- **Tempest Fort (684,573):** the best fortress of all four maps. It stands on its own rock with green slopes, a visible wall, a keep and a drowned causeway to the village. One wants to have it. The break at (623,631) is hard to see: no fallen stones, only a green ramp.
- **Gun Rock (409,666):** very good, a reason and a silhouette. The two beige tabs spoil it.
- **Old Narrows Tower (568,150):** guards the narrows logically, but is hidden in the wood and is no tower. It has no weak side.
- **Moor Redoubt (1054,412):** stands clear on the heather and controls the road crossing. It has no weak side and the tide does not matter there.
- The three small ones are the same pentagon.

**5. Orientation:** the best of the four. The bay with the fort in the middle, the heather cape west, the narrows north and the polder south are all found at once in the small map. The starts have real character: storm cape, beach and village, wooded river, polder. The grey forts on grey rock are a little weak in the small map.

**6. Five changes, in order of effect**
1. Make it bigger, to about 1500 x 1400 m, by taking in the land that is already drawn east and north. Put a second and third goal away from the bay: a village at the river head at (1150,600), a mine or signal station on the far bank at (1130,950). Then the fort is not the only fight.
2. Make the harbours natural: basin 3 as a widening of the river with mud banks and one built quay wall, inlets 1 and 4 as storm gullies with uneven walls, side caves and a boulder beach at the end. Break the straight platform edges at (325,880), (820,1040) and (1060,1060).
3. Show the weak sides: a real rubble fan with fallen wall pieces at Tempest (623,631) and Gun Rock (438,672), and no black V-cuts or beige tabs. Give Old Narrows Tower a weak side at Ebb (the beach at (560,110)). Give Moor Redoubt one that is not the tide, such as a sunken lane.
4. Give the small forts three outlines: a round gun tower at the narrows, a low star of earth on the moor, a half-moon battery on Gun Rock.
5. Repaint ground signs: quicksand as wet shining patches with soft ragged borders, heather that breaks up into tongues along the slope, a polder with an asymmetric creek and fields that fill in order from the sluice at 1.5 and at 3. Give the southern sea a reef, a wreck or a vent at (650,1080).

---

**Which first:** salt-coast needs its height field repaired and its coast redrawn before any detail. For fjords, the mountains and the ice come first. For great-delta, the eight lawns and the water faults come first. Storm-coast is close, and its main lack is size and a second goal.