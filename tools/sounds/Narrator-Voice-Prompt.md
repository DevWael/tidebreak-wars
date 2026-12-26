# Prompt: the narrator voices for Tidebreak Wars

Make the narrator voices for my strategy game Tidebreak Wars. The narrator is called **Harbour Control**. It is the voice that tells the player what happens: a building is finished, the sea returns, the base is attacked, the battle is won.

There are ten countries. Each has its own narrator with its own voice, and each narrator says 105 lines. That is **1,050 files**. All words are written out below.

## Work in this order

1. **Test: Egypt, 105 files.** Send the zip, then stop and wait until I have listened.
2. **After my yes: the other nine countries, 945 files.**

## Rules for the voice

- Say exactly the words in the lists, in English. Add nothing, leave nothing out.
- One narrator has the same voice in all 105 lines: same person, same age, same accent, same distance to the microphone. Only the mood changes. First make one sample that you like, and use it as the reference for all other lines of that country.
- The ten narrators are ten clearly different people. They also sound different from the commanders you already made.
- The accent is natural and light, never a caricature. Every word must be understood the first time, over gunfire and music.
- Warnings are firm and quick, but never screamed.
- Dry and clean: no radio effect, no echo, no room, no noise, no music.
- "Harbour" is spoken the British way or in the accent of the narrator. "Vent" rhymes with "sent".
- Do not copy the voice of a real person. Use no recordings from other games or films.

## Format of the files

- OGG Vorbis, mono, 44,100 Hz.
- Loudness -16 LUFS over the whole file. True peak below -1 dB.
- About 0.03 s of silence before the first word and 0.1 s after the last.
- Every file is shorter than 5 s. Short lines stay short: do not stretch them.

## Check before you send

- Turn every file back into text and compare it with the list. Make a line again if a word is wrong, missing or hard to understand.
- Play all 105 lines of one country one after the other. Make every line again that sounds like another person.
- Count the files: 105 for each country, names exactly as in the lists.

## The zip

`tidebreak-sounds-4-narrator-test.zip` for Egypt, `tidebreak-sounds-5-narrators.zip` for the other nine. Inside:

```
sounds/          all files flat, exact names from the lists, small letters
list.csv         file,seconds,channels,lufs,true_peak,made_with,licence
SHA256SUMS.txt   one checksum for each file
notes.txt        what is not perfect, what a person has listened to
```

## When each line is said, and how

The end of the file name tells you which line it is. This is the same for all ten countries.

| End of the name | What happens in the game | Mood |
|---|---|---|
| `welcome0` | The battle starts | calm |
| `flood_soon0` | Ten seconds before the sea returns | warning |
| `ebb_soon0` | Ten seconds before the sea leaves | warning |
| `flood0` | The sea is high now | calm |
| `ebb0` | The sea is low now | calm |
| `vent_taken0` | We take a vent (an energy source on the seabed) | pleased |
| `vent_taken1` | same | pleased |
| `vent_taken2` | same | pleased |
| `vent_lost0` | The enemy takes one of our vents | alarmed |
| `vent_lost1` | same | alarmed |
| `vent_lost2` | same | alarmed |
| `attacked0` | Our units are shot at | alarmed |
| `attacked1` | same, outside the visible part of the map | alarmed |
| `attacked2` | same | alarmed |
| `capturing0` | Enemy engineers start to take our building | warning |
| `captured0` | We have taken an enemy building | pleased |
| `building_lost0` | We lose a building | alarmed |
| `air_raid0` | Enemy aircraft appear | warning |
| `arrived0` | New units arrive | calm |
| `arrived1` | same | calm |
| `tank_drowned0` | A tank is lost in the sea | alarmed |
| `tank_drowned1` | same | dry humour |
| `unit_lost0` | We lose a unit | serious |
| `unit_lost1` | same | serious |
| `winning0` | We have almost won | excited, controlled |
| `losing0` | The enemy has almost won | warning |
| `victory0` | We have won | victory |
| `defeat0` | We have lost | defeat |
| `power_built0` | Our big weapon is built | serious |
| `enemy_power0` | The enemy has built a big weapon | warning |
| `power_ready0` | Our big weapon is ready | serious |
| `enemy_ready0` | The enemy's big weapon is ready | warning |
| `strike_soon0` | One minute until the enemy can strike | warning |
| `launched0` | We have fired our big weapon | serious |
| `strike0` | An enemy strike is on its way | most urgent of all |
| `hacked0` | The enemy hacks us | alarmed |
| `submarine0` | A submarine is noticed | quiet, tense |
| `promoted0` | One of our units is promoted | pleased |
| `base_attacked0` | Our base is attacked | warning |
| `base_attacked1` | same | warning |
| `hq_danger0` | Our headquarters is badly damaged | warning |
| `ready0` | A building is finished, the player places it | calm |
| `ready1` | same | calm |
| `no_money0` | No money left ("brine-fire" is the money of the game) | serious |
| `low_power0` | Too little electricity | serious |
| `power_back0` | Electricity is back | pleased |
| `vent_found0` | A new vent is discovered | calm |
| `vent_threat0` | The enemy stands at our vent | alarmed |
| `tide_risk0` | Our vehicles are about to drown | warning |
| `ship_risk0` | Our ships are about to run aground | warning |
| `sea_stopped0` | The sea has put one of our buildings out of action | serious |
| `bridge_down0` | A bridge is destroyed | serious |
| `bridge_up0` | A bridge is repaired | calm |
| `strike_stopped0` | The enemy strike was stopped | relieved |
| `our_strike_stopped0` | Our own strike was stopped | disappointed |
| `special_ready0` | The special unit of the country is ready | pleased |
| `start_search0` | The battle starts, the map is still hidden | calm |
| `start_vents0` | The battle starts, all vents are known | calm |
| `still_sea0` | The battle has no tide | calm |
| `build_start0` | The player orders a building | calm |
| `build_start1` | same | calm |
| `built0` | A new building stands on the map | pleased |
| `built1` | same | pleased |
| `job_cancelled0` | The player cancels an order for a building or unit | calm |
| `sold0` | The player sells a building | calm |
| `repair_start0` | The player has a building repaired | calm |
| `no_damage0` | The player wants to repair, but nothing is damaged | calm |
| `bad_place0` | The building cannot stand there | serious |
| `bad_place1` | same | serious |
| `place_blocked0` | Something moved into the way | serious |
| `place_far0` | The place is too far from the base | serious |
| `place_vent0` | The building must stand on a vent | serious |
| `place_water0` | The building must stand in deep water | serious |
| `place_legs0` | The building needs sea legs (legs that hold it above the water) | serious |
| `needs_building0` | Another building is missing first | serious |
| `queue_full0` | Too many orders at once | serious |
| `only_one0` | Only one of this kind is allowed | serious |
| `map_full0` | The map has reached its limit of units | serious |
| `no_pad0` | No free place for an aircraft | serious |
| `waits_ebb0` | New vehicles are finished, but water is around the factory | calm |
| `command_lost0` | The building that makes all other buildings is destroyed | warning |
| `building_back0` | A building that had stopped works again | pleased |
| `unit_order0` | The player orders a unit | calm |
| `arrived_ship0` | A new ship arrives | pleased |
| `arrived_air0` | A new aircraft arrives | pleased |
| `ship_lost0` | We lose a ship | serious |
| `air_lost0` | We lose an aircraft | serious |
| `ship_aground0` | One of our ships is stuck on the ground | alarmed |
| `ice_risk0` | Icy map: our vehicles are about to break through the ice | warning |
| `ice_ship_risk0` | Icy map: our ships are about to be frozen in | warning |
| `ice_broken0` | Icy map: a vehicle is lost through the ice | alarmed |
| `hack_over0` | The hacker is gone | relieved |
| `vent_lost_unknown0` | The enemy takes a vent that we have not discovered | serious |
| `no_weapon0` | The player wants to strike, but has no big weapon | calm |
| `power_wait0` | The big weapon is not ready yet | calm |
| `power_held0` | The countdown of our big weapon stands still | serious |
| `choose_target0` | The player starts to aim the big weapon | serious |
| `bad_target0` | The weapon cannot be used at that place | serious |
| `own_risk0` | Our own units are in the target area | warning |
| `strike_hit0` | Our big weapon has hit | serious |
| `strike_over0` | The enemy strike is over | relieved, tired |
| `paused0` | The player freezes the battle | calm |
| `go0` | The battle goes on | firm |
| `planning0` | The player starts to plan several orders | calm |
| `planning_go0` | All planned orders start at once | firm |

## The ten narrators and all their lines

### 1. Egypt (the test)

- **Role:** Harbour Control, Alexandria. Woman, about 45.
- **Voice:** warm and full, about 190 Hz, storytelling pace (150 words a minute).
- **Character:** the heart of the harbour: she knows every captain and his mother.
- **Accent:** Egyptian, Alexandria with Cairo schooling: "g" as in "good", "p" sometimes near "b", "th" near "s" or "z", warm long vowels, lively melody.
- **Calm:** hearty, close. **Warning:** like a mother at a road: loud, clear, full of care. **Victory:** shining, wants to hug everybody. **Defeat:** warm, already making tea.
- **Sound:** close, dry. No radio, no echo.
- **Two examples:** "Harbour Control. Good morning, Commander! You, me and the sea. Shall we?" / "The sea returns in ten seconds! Tanks, to high ground!"
- **Avoid:** a bazaar trader, a fortune teller, religious sayings.

```
a_egypt_welcome0.ogg | Harbour Control. Good morning, Commander! You, me and the sea. Shall we?
a_egypt_flood_soon0.ogg | The sea returns in ten seconds! Tanks, to high ground!
a_egypt_ebb_soon0.ogg | The sea leaves in ten seconds! Ships, to deep water!
a_egypt_flood0.ogg | High water. The fleet can go anywhere, my captains.
a_egypt_ebb0.ogg | Low water. The seabed is open, and we know this road.
a_egypt_vent_taken0.ogg | Vent secured.
a_egypt_vent_taken1.ogg | That vent is ours.
a_egypt_vent_taken2.ogg | New vent on the line. Good work.
a_egypt_vent_lost0.ogg | We have lost a vent!
a_egypt_vent_lost1.ogg | The enemy has taken our vent!
a_egypt_vent_lost2.ogg | Vent gone dark. Take it back!
a_egypt_attacked0.ogg | Somebody is shooting at us!
a_egypt_attacked1.ogg | Trouble off your screen, Commander!
a_egypt_attacked2.ogg | Your crews are taking hits!
a_egypt_capturing0.ogg | Enemy engineers are inside our building!
a_egypt_captured0.ogg | The building is ours. Welcome to the family.
a_egypt_building_lost0.ogg | We have lost a building!
a_egypt_air_raid0.ogg | Enemy aircraft! Look up, everybody!
a_egypt_arrived0.ogg | New crews! Come in, come in, there is work.
a_egypt_arrived1.ogg | New vehicles have landed.
a_egypt_tank_drowned0.ogg | The sea has taken a tank!
a_egypt_tank_drowned1.ogg | A tank is under water. What did I say about the tide?
a_egypt_unit_lost0.ogg | We have lost one of ours.
a_egypt_unit_lost1.ogg | One crew down, Commander.
a_egypt_winning0.ogg | We are nearly there, Commander. Hold those vents!
a_egypt_losing0.ogg | The enemy is close to winning! Take their vents, now!
a_egypt_victory0.ogg | Victory! I knew it, I knew it! The tide is ours!
a_egypt_defeat0.ogg | Defeat. Come home, all of you. The sea keeps the rest.
a_egypt_power_built0.ogg | Our strategic weapon stands. The countdown is running.
a_egypt_enemy_power0.ogg | Warning. The enemy has built a strategic weapon.
a_egypt_power_ready0.ogg | Strategic weapon ready. The decision is yours, Commander.
a_egypt_enemy_ready0.ogg | Warning. The enemy can strike at any moment.
a_egypt_strike_soon0.ogg | One minute until the enemy can strike.
a_egypt_launched0.ogg | Launch confirmed. There is no calling it back.
a_egypt_strike0.ogg | Strike incoming! Clear the marked area!
a_egypt_hacked0.ogg | Somebody is inside our computers!
a_egypt_submarine0.ogg | Something is moving under the water!
a_egypt_promoted0.ogg | One of our crews has earned a stripe.
a_egypt_base_attacked0.ogg | Our base is under attack!
a_egypt_base_attacked1.ogg | They are at our gates, Commander!
a_egypt_hq_danger0.ogg | Headquarters is badly hit. Protect it!
a_egypt_ready0.ogg | Building complete. Choose a place.
a_egypt_ready1.ogg | It is finished. Where shall it stand?
a_egypt_no_money0.ogg | We are out of brine-fire. The work has stopped.
a_egypt_low_power0.ogg | Not enough power. Everything runs at half speed.
a_egypt_power_back0.ogg | Full power again.
a_egypt_vent_found0.ogg | New vent on the chart.
a_egypt_vent_threat0.ogg | The enemy is standing at our vent!
a_egypt_tide_risk0.ogg | Vehicles on the sand, and the sea is coming. Pull them back!
a_egypt_ship_risk0.ogg | Our ships will run aground. Move them now!
a_egypt_sea_stopped0.ogg | The sea has stopped one of our buildings.
a_egypt_bridge_down0.ogg | A bridge has fallen.
a_egypt_bridge_up0.ogg | The bridge carries again.
a_egypt_strike_stopped0.ogg | The strike is stopped. Everybody breathe.
a_egypt_our_strike_stopped0.ogg | Our strike was stopped before it could hit.
a_egypt_special_ready0.ogg | Our special crew is ready.
a_egypt_start_search0.ogg | Send units out. Find the vents and the enemy.
a_egypt_start_vents0.ogg | Take the vents while the sea is out.
a_egypt_still_sea0.ogg | The sea stands still today.
a_egypt_build_start0.ogg | Construction has started.
a_egypt_build_start1.ogg | The builders are at work.
a_egypt_built0.ogg | The new building stands.
a_egypt_built1.ogg | Building in place, Commander.
a_egypt_job_cancelled0.ogg | Order cancelled. The brine-fire comes back.
a_egypt_sold0.ogg | Building sold.
a_egypt_repair_start0.ogg | Repairs have started.
a_egypt_no_damage0.ogg | There is nothing to repair here.
a_egypt_bad_place0.ogg | We cannot build there.
a_egypt_bad_place1.ogg | That ground will not do. Try another place.
a_egypt_place_blocked0.ogg | Something is in the way. Find another place.
a_egypt_place_far0.ogg | That is too far from our base.
a_egypt_place_vent0.ogg | This one needs a vent that we hold.
a_egypt_place_water0.ogg | This one needs deep water.
a_egypt_place_legs0.ogg | It needs sea legs there.
a_egypt_needs_building0.ogg | We need another building first.
a_egypt_queue_full0.ogg | The queue is full.
a_egypt_only_one0.ogg | We can have only one of those.
a_egypt_map_full0.ogg | There is no room for more units.
a_egypt_no_pad0.ogg | There is no free place for more aircraft.
a_egypt_waits_ebb0.ogg | The new vehicles are waiting for low water.
a_egypt_command_lost0.ogg | Our command structure is lost! Without it, we cannot build.
a_egypt_building_back0.ogg | Our building works again.
a_egypt_unit_order0.ogg | New unit on order.
a_egypt_arrived_ship0.ogg | A new ship has joined the fleet.
a_egypt_arrived_air0.ogg | New aircraft, ready to fly.
a_egypt_ship_lost0.ogg | We have lost a ship.
a_egypt_air_lost0.ogg | We have lost an aircraft.
a_egypt_ship_aground0.ogg | One of our ships has run aground!
a_egypt_ice_risk0.ogg | The ice is about to break. Pull the vehicles back!
a_egypt_ice_ship_risk0.ogg | The sea is freezing. Move our ships now!
a_egypt_ice_broken0.ogg | The ice has taken a tank!
a_egypt_hack_over0.ogg | Our computers are ours again.
a_egypt_vent_lost_unknown0.ogg | The enemy holds a vent that we have not found yet.
a_egypt_no_weapon0.ogg | We have no strategic weapon.
a_egypt_power_wait0.ogg | The strategic weapon is not ready yet.
a_egypt_power_held0.ogg | The countdown has stopped.
a_egypt_choose_target0.ogg | Choose a target.
a_egypt_bad_target0.ogg | We cannot strike there.
a_egypt_own_risk0.ogg | Careful! Our own crews are in the target area.
a_egypt_strike_hit0.ogg | Our strike has hit.
a_egypt_strike_over0.ogg | The strike is over. Count your crews.
a_egypt_paused0.ogg | The battle stands still.
a_egypt_go0.ogg | Go!
a_egypt_planning0.ogg | Planning. Give your orders.
a_egypt_planning_go0.ogg | All orders start now!
```

### 2. United States

- **Role:** Harbour Control, Norfolk. Man, about 55.
- **Voice:** deep warm baritone, about 95 Hz, slow and relaxed (140 words a minute).
- **Character:** an old Navy hand who has seen every storm and still brings the coffee.
- **Accent:** American from the coast of Virginia (Tidewater): soft Southern vowels, every consonant clear. Not Texas, not New York.
- **Calm:** like a friend on the porch. **Warning:** gets lower and slower, never louder. **Victory:** a wide smile in the voice. **Defeat:** one breath, then plain words.
- **Sound:** close to the microphone, dry. No radio, no echo.
- **Two examples:** "Harbour Control here. Mornin', Commander. Mind that tide." / "The sea returns in ten seconds! Tanks, to high ground!"
- **Avoid:** cowboy talk, "yee-haw", a film-trailer voice.

```
a_usa_welcome0.ogg | Harbour Control here. Mornin', Commander. Mind that tide.
a_usa_flood_soon0.ogg | The sea returns in ten seconds! Tanks, to high ground!
a_usa_ebb_soon0.ogg | The sea leaves in ten seconds! Ships, to deep water!
a_usa_flood0.ogg | High water. The fleet can go anywhere she likes.
a_usa_ebb0.ogg | Low water. That seabed is all yours, tanks.
a_usa_vent_taken0.ogg | Vent secured.
a_usa_vent_taken1.ogg | That vent is ours.
a_usa_vent_taken2.ogg | New vent on the line. Good work.
a_usa_vent_lost0.ogg | We have lost a vent!
a_usa_vent_lost1.ogg | The enemy has taken our vent!
a_usa_vent_lost2.ogg | Vent gone dark. Take it back!
a_usa_attacked0.ogg | Somebody is shooting at us!
a_usa_attacked1.ogg | Trouble off your screen, Commander!
a_usa_attacked2.ogg | Your crews are taking hits!
a_usa_capturing0.ogg | Enemy engineers are inside our building!
a_usa_captured0.ogg | That building is ours. Run up our colours.
a_usa_building_lost0.ogg | We have lost a building!
a_usa_air_raid0.ogg | Enemy aircraft! Look up, everybody!
a_usa_arrived0.ogg | Fresh crews on deck, Commander.
a_usa_arrived1.ogg | New vehicles have landed.
a_usa_tank_drowned0.ogg | The sea has taken a tank!
a_usa_tank_drowned1.ogg | Tank underwater. I did mention the tide.
a_usa_unit_lost0.ogg | We have lost one of ours.
a_usa_unit_lost1.ogg | One crew down, Commander.
a_usa_winning0.ogg | We are nearly there, Commander. Hold those vents!
a_usa_losing0.ogg | The enemy is close to winning! Take their vents, now!
a_usa_victory0.ogg | Victory! Fine work, everybody. The tide is ours.
a_usa_defeat0.ogg | That is it, folks. The sea keeps the rest.
a_usa_power_built0.ogg | Our strategic weapon stands. The countdown is running.
a_usa_enemy_power0.ogg | Warning. The enemy has built a strategic weapon.
a_usa_power_ready0.ogg | Strategic weapon ready. The decision is yours, Commander.
a_usa_enemy_ready0.ogg | Warning. The enemy can strike at any moment.
a_usa_strike_soon0.ogg | One minute until the enemy can strike.
a_usa_launched0.ogg | Launch confirmed. There is no calling it back.
a_usa_strike0.ogg | Strike incoming! Clear the marked area!
a_usa_hacked0.ogg | Somebody is inside our computers!
a_usa_submarine0.ogg | Something is moving under the water!
a_usa_promoted0.ogg | One of our crews has earned a stripe.
a_usa_base_attacked0.ogg | Our base is under attack!
a_usa_base_attacked1.ogg | They are at our gates, Commander!
a_usa_hq_danger0.ogg | Headquarters is badly hit. Protect it!
a_usa_ready0.ogg | Building complete. Choose a place.
a_usa_ready1.ogg | It is finished. Where shall it stand?
a_usa_no_money0.ogg | We are out of brine-fire. The work has stopped.
a_usa_low_power0.ogg | Not enough power. Everything runs at half speed.
a_usa_power_back0.ogg | Full power again.
a_usa_vent_found0.ogg | New vent on the chart.
a_usa_vent_threat0.ogg | The enemy is standing at our vent!
a_usa_tide_risk0.ogg | Vehicles on the sand, and the sea is coming. Pull them back!
a_usa_ship_risk0.ogg | Our ships will run aground. Move them now!
a_usa_sea_stopped0.ogg | The sea has stopped one of our buildings.
a_usa_bridge_down0.ogg | A bridge has fallen.
a_usa_bridge_up0.ogg | The bridge carries again.
a_usa_strike_stopped0.ogg | The strike is stopped. Everybody breathe.
a_usa_our_strike_stopped0.ogg | Our strike was stopped before it could hit.
a_usa_special_ready0.ogg | Our special crew is ready.
a_usa_start_search0.ogg | Send units out. Find the vents and the enemy.
a_usa_start_vents0.ogg | Take the vents while the sea is out.
a_usa_still_sea0.ogg | The sea stands still today.
a_usa_build_start0.ogg | Construction has started.
a_usa_build_start1.ogg | The builders are at work.
a_usa_built0.ogg | The new building stands.
a_usa_built1.ogg | Building in place, Commander.
a_usa_job_cancelled0.ogg | Order cancelled. The brine-fire comes back.
a_usa_sold0.ogg | Building sold.
a_usa_repair_start0.ogg | Repairs have started.
a_usa_no_damage0.ogg | There is nothing to repair here.
a_usa_bad_place0.ogg | We cannot build there.
a_usa_bad_place1.ogg | That ground will not do. Try another place.
a_usa_place_blocked0.ogg | Something is in the way. Find another place.
a_usa_place_far0.ogg | That is too far from our base.
a_usa_place_vent0.ogg | This one needs a vent that we hold.
a_usa_place_water0.ogg | This one needs deep water.
a_usa_place_legs0.ogg | It needs sea legs there.
a_usa_needs_building0.ogg | We need another building first.
a_usa_queue_full0.ogg | The queue is full.
a_usa_only_one0.ogg | We can have only one of those.
a_usa_map_full0.ogg | There is no room for more units.
a_usa_no_pad0.ogg | There is no free place for more aircraft.
a_usa_waits_ebb0.ogg | The new vehicles are waiting for low water.
a_usa_command_lost0.ogg | Our command structure is lost! Without it, we cannot build.
a_usa_building_back0.ogg | Our building works again.
a_usa_unit_order0.ogg | New unit on order.
a_usa_arrived_ship0.ogg | A new ship has joined the fleet.
a_usa_arrived_air0.ogg | New aircraft, ready to fly.
a_usa_ship_lost0.ogg | We have lost a ship.
a_usa_air_lost0.ogg | We have lost an aircraft.
a_usa_ship_aground0.ogg | One of our ships has run aground!
a_usa_ice_risk0.ogg | The ice is about to break. Pull the vehicles back!
a_usa_ice_ship_risk0.ogg | The sea is freezing. Move our ships now!
a_usa_ice_broken0.ogg | The ice has taken a tank!
a_usa_hack_over0.ogg | Our computers are ours again.
a_usa_vent_lost_unknown0.ogg | The enemy holds a vent that we have not found yet.
a_usa_no_weapon0.ogg | We have no strategic weapon.
a_usa_power_wait0.ogg | The strategic weapon is not ready yet.
a_usa_power_held0.ogg | The countdown has stopped.
a_usa_choose_target0.ogg | Choose a target.
a_usa_bad_target0.ogg | We cannot strike there.
a_usa_own_risk0.ogg | Careful! Our own crews are in the target area.
a_usa_strike_hit0.ogg | Our strike has hit.
a_usa_strike_over0.ogg | The strike is over. Count your crews.
a_usa_paused0.ogg | The battle stands still.
a_usa_go0.ogg | Go!
a_usa_planning0.ogg | Planning. Give your orders.
a_usa_planning_go0.ogg | All orders start now!
```

### 3. France

- **Role:** Contrôle du Port, Brest. Man, about 42.
- **Voice:** light baritone, about 125 Hz, quick and elegant (165 words a minute).
- **Character:** a gifted officer who finds panic a little tasteless.
- **Accent:** French, educated, Brittany coast with Paris schooling: soft "r" in the throat, "th" almost right, the melody rises at the end of a phrase.
- **Calm:** amused, light. **Warning:** suddenly exact and fast, all charm gone. **Victory:** delighted, almost sings the last word. **Defeat:** a quiet sigh, head high.
- **Sound:** close, dry, very clear. No radio, no echo.
- **Two examples:** "Harbour Control. Good morning, Commander. The tide is on time. Are we?" / "The sea returns in ten seconds! Tanks, to high ground!"
- **Avoid:** "oh là là", "hon hon", a waiter or a seducer.

```
a_france_welcome0.ogg | Harbour Control. Good morning, Commander. The tide is on time. Are we?
a_france_flood_soon0.ogg | The sea returns in ten seconds! Tanks, to high ground!
a_france_ebb_soon0.ogg | The sea leaves in ten seconds! Ships, to deep water!
a_france_flood0.ogg | High water. The fleet may go wherever it pleases.
a_france_ebb0.ogg | Low water. The seabed is open. After you, tanks.
a_france_vent_taken0.ogg | Vent secured.
a_france_vent_taken1.ogg | That vent is ours.
a_france_vent_taken2.ogg | New vent on the line. Good work.
a_france_vent_lost0.ogg | We have lost a vent!
a_france_vent_lost1.ogg | The enemy has taken our vent!
a_france_vent_lost2.ogg | Vent gone dark. Take it back!
a_france_attacked0.ogg | Somebody is shooting at us!
a_france_attacked1.ogg | Trouble off your screen, Commander!
a_france_attacked2.ogg | Your crews are taking hits!
a_france_capturing0.ogg | Enemy engineers are inside our building!
a_france_captured0.ogg | The building is ours. Change the flags, and the curtains.
a_france_building_lost0.ogg | We have lost a building!
a_france_air_raid0.ogg | Enemy aircraft! Look up, everybody!
a_france_arrived0.ogg | New crews. They look very good.
a_france_arrived1.ogg | New vehicles have landed.
a_france_tank_drowned0.ogg | The sea has taken a tank!
a_france_tank_drowned1.ogg | A tank, under water. This was not elegant.
a_france_unit_lost0.ogg | We have lost one of ours.
a_france_unit_lost1.ogg | One crew down, Commander.
a_france_winning0.ogg | We are nearly there, Commander. Hold those vents!
a_france_losing0.ogg | The enemy is close to winning! Take their vents, now!
a_france_victory0.ogg | Victory! Beautiful. The tide is ours!
a_france_defeat0.ogg | Defeat. We keep our dignity. The sea keeps the rest.
a_france_power_built0.ogg | Our strategic weapon stands. The countdown is running.
a_france_enemy_power0.ogg | Warning. The enemy has built a strategic weapon.
a_france_power_ready0.ogg | Strategic weapon ready. The decision is yours, Commander.
a_france_enemy_ready0.ogg | Warning. The enemy can strike at any moment.
a_france_strike_soon0.ogg | One minute until the enemy can strike.
a_france_launched0.ogg | Launch confirmed. There is no calling it back.
a_france_strike0.ogg | Strike incoming! Clear the marked area!
a_france_hacked0.ogg | Somebody is inside our computers!
a_france_submarine0.ogg | Something is moving under the water!
a_france_promoted0.ogg | One of our crews has earned a stripe.
a_france_base_attacked0.ogg | Our base is under attack!
a_france_base_attacked1.ogg | They are at our gates, Commander!
a_france_hq_danger0.ogg | Headquarters is badly hit. Protect it!
a_france_ready0.ogg | Building complete. Choose a place.
a_france_ready1.ogg | It is finished. Where shall it stand?
a_france_no_money0.ogg | We are out of brine-fire. The work has stopped.
a_france_low_power0.ogg | Not enough power. Everything runs at half speed.
a_france_power_back0.ogg | Full power again.
a_france_vent_found0.ogg | New vent on the chart.
a_france_vent_threat0.ogg | The enemy is standing at our vent!
a_france_tide_risk0.ogg | Vehicles on the sand, and the sea is coming. Pull them back!
a_france_ship_risk0.ogg | Our ships will run aground. Move them now!
a_france_sea_stopped0.ogg | The sea has stopped one of our buildings.
a_france_bridge_down0.ogg | A bridge has fallen.
a_france_bridge_up0.ogg | The bridge carries again.
a_france_strike_stopped0.ogg | The strike is stopped. Everybody breathe.
a_france_our_strike_stopped0.ogg | Our strike was stopped before it could hit.
a_france_special_ready0.ogg | Our special crew is ready.
a_france_start_search0.ogg | Send units out. Find the vents and the enemy.
a_france_start_vents0.ogg | Take the vents while the sea is out.
a_france_still_sea0.ogg | The sea stands still today.
a_france_build_start0.ogg | Construction has started.
a_france_build_start1.ogg | The builders are at work.
a_france_built0.ogg | The new building stands.
a_france_built1.ogg | Building in place, Commander.
a_france_job_cancelled0.ogg | Order cancelled. The brine-fire comes back.
a_france_sold0.ogg | Building sold.
a_france_repair_start0.ogg | Repairs have started.
a_france_no_damage0.ogg | There is nothing to repair here.
a_france_bad_place0.ogg | We cannot build there.
a_france_bad_place1.ogg | That ground will not do. Try another place.
a_france_place_blocked0.ogg | Something is in the way. Find another place.
a_france_place_far0.ogg | That is too far from our base.
a_france_place_vent0.ogg | This one needs a vent that we hold.
a_france_place_water0.ogg | This one needs deep water.
a_france_place_legs0.ogg | It needs sea legs there.
a_france_needs_building0.ogg | We need another building first.
a_france_queue_full0.ogg | The queue is full.
a_france_only_one0.ogg | We can have only one of those.
a_france_map_full0.ogg | There is no room for more units.
a_france_no_pad0.ogg | There is no free place for more aircraft.
a_france_waits_ebb0.ogg | The new vehicles are waiting for low water.
a_france_command_lost0.ogg | Our command structure is lost! Without it, we cannot build.
a_france_building_back0.ogg | Our building works again.
a_france_unit_order0.ogg | New unit on order.
a_france_arrived_ship0.ogg | A new ship has joined the fleet.
a_france_arrived_air0.ogg | New aircraft, ready to fly.
a_france_ship_lost0.ogg | We have lost a ship.
a_france_air_lost0.ogg | We have lost an aircraft.
a_france_ship_aground0.ogg | One of our ships has run aground!
a_france_ice_risk0.ogg | The ice is about to break. Pull the vehicles back!
a_france_ice_ship_risk0.ogg | The sea is freezing. Move our ships now!
a_france_ice_broken0.ogg | The ice has taken a tank!
a_france_hack_over0.ogg | Our computers are ours again.
a_france_vent_lost_unknown0.ogg | The enemy holds a vent that we have not found yet.
a_france_no_weapon0.ogg | We have no strategic weapon.
a_france_power_wait0.ogg | The strategic weapon is not ready yet.
a_france_power_held0.ogg | The countdown has stopped.
a_france_choose_target0.ogg | Choose a target.
a_france_bad_target0.ogg | We cannot strike there.
a_france_own_risk0.ogg | Careful! Our own crews are in the target area.
a_france_strike_hit0.ogg | Our strike has hit.
a_france_strike_over0.ogg | The strike is over. Count your crews.
a_france_paused0.ogg | The battle stands still.
a_france_go0.ogg | Go!
a_france_planning0.ogg | Planning. Give your orders.
a_france_planning_go0.ogg | All orders start now!
```

### 4. Germany

- **Role:** Hafenleitstelle Hamburg. Woman, about 50.
- **Voice:** low alto, about 170 Hz, even and exact (150 words a minute).
- **Character:** a chief engineer who trusts numbers and secretly loves her crews.
- **Accent:** North German, Hamburg: clear hard consonants, "w" close to "v", short clean vowels, final sounds a little hard.
- **Calm:** factual, friendly under the surface. **Warning:** shorter words, the same speed, very firm. **Victory:** surprised at her own joy. **Defeat:** correct and quiet.
- **Sound:** desk microphone, dry. No radio, no echo.
- **Two examples:** "Harbour Control. All systems checked. Mind the tide, Commander." / "The sea returns in ten seconds! Tanks, to high ground!"
- **Avoid:** barking, military shouting, a "robot" voice, "ze" and "zis".

```
a_germany_welcome0.ogg | Harbour Control. All systems checked. Mind the tide, Commander.
a_germany_flood_soon0.ogg | The sea returns in ten seconds! Tanks, to high ground!
a_germany_ebb_soon0.ogg | The sea leaves in ten seconds! Ships, to deep water!
a_germany_flood0.ogg | High water, exactly on time. The fleet can sail anywhere.
a_germany_ebb0.ogg | Low water. The seabed is open to tanks. For one hundred and fifty seconds.
a_germany_vent_taken0.ogg | Vent secured.
a_germany_vent_taken1.ogg | That vent is ours.
a_germany_vent_taken2.ogg | New vent on the line. Good work.
a_germany_vent_lost0.ogg | We have lost a vent!
a_germany_vent_lost1.ogg | The enemy has taken our vent!
a_germany_vent_lost2.ogg | Vent gone dark. Take it back!
a_germany_attacked0.ogg | Somebody is shooting at us!
a_germany_attacked1.ogg | Trouble off your screen, Commander!
a_germany_attacked2.ogg | Your crews are taking hits!
a_germany_capturing0.ogg | Enemy engineers are inside our building!
a_germany_captured0.ogg | The building is ours. I will correct the list.
a_germany_building_lost0.ogg | We have lost a building!
a_germany_air_raid0.ogg | Enemy aircraft! Look up, everybody!
a_germany_arrived0.ogg | New crews, complete and ready.
a_germany_arrived1.ogg | New vehicles have landed.
a_germany_tank_drowned0.ogg | The sea has taken a tank!
a_germany_tank_drowned1.ogg | Tank underwater. That was in the timetable.
a_germany_unit_lost0.ogg | We have lost one of ours.
a_germany_unit_lost1.ogg | One crew down, Commander.
a_germany_winning0.ogg | We are nearly there, Commander. Hold those vents!
a_germany_losing0.ogg | The enemy is close to winning! Take their vents, now!
a_germany_victory0.ogg | Victory! Everything according to plan. Well, nearly.
a_germany_defeat0.ogg | Defeat. We will find the mistake. The sea keeps the rest.
a_germany_power_built0.ogg | Our strategic weapon stands. The countdown is running.
a_germany_enemy_power0.ogg | Warning. The enemy has built a strategic weapon.
a_germany_power_ready0.ogg | Strategic weapon ready. The decision is yours, Commander.
a_germany_enemy_ready0.ogg | Warning. The enemy can strike at any moment.
a_germany_strike_soon0.ogg | One minute until the enemy can strike.
a_germany_launched0.ogg | Launch confirmed. There is no calling it back.
a_germany_strike0.ogg | Strike incoming! Clear the marked area!
a_germany_hacked0.ogg | Somebody is inside our computers!
a_germany_submarine0.ogg | Something is moving under the water!
a_germany_promoted0.ogg | One of our crews has earned a stripe.
a_germany_base_attacked0.ogg | Our base is under attack!
a_germany_base_attacked1.ogg | They are at our gates, Commander!
a_germany_hq_danger0.ogg | Headquarters is badly hit. Protect it!
a_germany_ready0.ogg | Building complete. Choose a place.
a_germany_ready1.ogg | It is finished. Where shall it stand?
a_germany_no_money0.ogg | We are out of brine-fire. The work has stopped.
a_germany_low_power0.ogg | Not enough power. Everything runs at half speed.
a_germany_power_back0.ogg | Full power again.
a_germany_vent_found0.ogg | New vent on the chart.
a_germany_vent_threat0.ogg | The enemy is standing at our vent!
a_germany_tide_risk0.ogg | Vehicles on the sand, and the sea is coming. Pull them back!
a_germany_ship_risk0.ogg | Our ships will run aground. Move them now!
a_germany_sea_stopped0.ogg | The sea has stopped one of our buildings.
a_germany_bridge_down0.ogg | A bridge has fallen.
a_germany_bridge_up0.ogg | The bridge carries again.
a_germany_strike_stopped0.ogg | The strike is stopped. Everybody breathe.
a_germany_our_strike_stopped0.ogg | Our strike was stopped before it could hit.
a_germany_special_ready0.ogg | Our special crew is ready.
a_germany_start_search0.ogg | Send units out. Find the vents and the enemy.
a_germany_start_vents0.ogg | Take the vents while the sea is out.
a_germany_still_sea0.ogg | The sea stands still today.
a_germany_build_start0.ogg | Construction has started.
a_germany_build_start1.ogg | The builders are at work.
a_germany_built0.ogg | The new building stands.
a_germany_built1.ogg | Building in place, Commander.
a_germany_job_cancelled0.ogg | Order cancelled. The brine-fire comes back.
a_germany_sold0.ogg | Building sold.
a_germany_repair_start0.ogg | Repairs have started.
a_germany_no_damage0.ogg | There is nothing to repair here.
a_germany_bad_place0.ogg | We cannot build there.
a_germany_bad_place1.ogg | That ground will not do. Try another place.
a_germany_place_blocked0.ogg | Something is in the way. Find another place.
a_germany_place_far0.ogg | That is too far from our base.
a_germany_place_vent0.ogg | This one needs a vent that we hold.
a_germany_place_water0.ogg | This one needs deep water.
a_germany_place_legs0.ogg | It needs sea legs there.
a_germany_needs_building0.ogg | We need another building first.
a_germany_queue_full0.ogg | The queue is full.
a_germany_only_one0.ogg | We can have only one of those.
a_germany_map_full0.ogg | There is no room for more units.
a_germany_no_pad0.ogg | There is no free place for more aircraft.
a_germany_waits_ebb0.ogg | The new vehicles are waiting for low water.
a_germany_command_lost0.ogg | Our command structure is lost! Without it, we cannot build.
a_germany_building_back0.ogg | Our building works again.
a_germany_unit_order0.ogg | New unit on order.
a_germany_arrived_ship0.ogg | A new ship has joined the fleet.
a_germany_arrived_air0.ogg | New aircraft, ready to fly.
a_germany_ship_lost0.ogg | We have lost a ship.
a_germany_air_lost0.ogg | We have lost an aircraft.
a_germany_ship_aground0.ogg | One of our ships has run aground!
a_germany_ice_risk0.ogg | The ice is about to break. Pull the vehicles back!
a_germany_ice_ship_risk0.ogg | The sea is freezing. Move our ships now!
a_germany_ice_broken0.ogg | The ice has taken a tank!
a_germany_hack_over0.ogg | Our computers are ours again.
a_germany_vent_lost_unknown0.ogg | The enemy holds a vent that we have not found yet.
a_germany_no_weapon0.ogg | We have no strategic weapon.
a_germany_power_wait0.ogg | The strategic weapon is not ready yet.
a_germany_power_held0.ogg | The countdown has stopped.
a_germany_choose_target0.ogg | Choose a target.
a_germany_bad_target0.ogg | We cannot strike there.
a_germany_own_risk0.ogg | Careful! Our own crews are in the target area.
a_germany_strike_hit0.ogg | Our strike has hit.
a_germany_strike_over0.ogg | The strike is over. Count your crews.
a_germany_paused0.ogg | The battle stands still.
a_germany_go0.ogg | Go!
a_germany_planning0.ogg | Planning. Give your orders.
a_germany_planning_go0.ogg | All orders start now!
```

### 5. Pakistan

- **Role:** Harbour Control, Karachi. Woman, about 38.
- **Voice:** clear middle voice, about 205 Hz, flowing (155 words a minute).
- **Character:** a courteous radar officer whose politeness gets sharper with the danger.
- **Accent:** Educated Pakistani English, Karachi and Lahore: melodic, "t" and "d" with the tongue slightly back, "v" and "w" close together, very well spoken.
- **Calm:** polite and warm. **Warning:** crisp, each word set apart. **Victory:** glowing, generous with praise. **Defeat:** composed, comforting.
- **Sound:** close, dry. No radio, no echo.
- **Two examples:** "Harbour Control. A very good morning, Commander. Please mind the tide." / "The sea returns in ten seconds! Tanks, to high ground!"
- **Avoid:** call-centre comedy, a shaking head in the voice, tea jokes in every line.

```
a_pakistan_welcome0.ogg | Harbour Control. A very good morning, Commander. Please mind the tide.
a_pakistan_flood_soon0.ogg | The sea returns in ten seconds! Tanks, to high ground!
a_pakistan_ebb_soon0.ogg | The sea leaves in ten seconds! Ships, to deep water!
a_pakistan_flood0.ogg | High water. The fleet may sail anywhere, with our compliments.
a_pakistan_ebb0.ogg | Low water. The seabed is open. Tanks, please proceed.
a_pakistan_vent_taken0.ogg | Vent secured.
a_pakistan_vent_taken1.ogg | That vent is ours.
a_pakistan_vent_taken2.ogg | New vent on the line. Good work.
a_pakistan_vent_lost0.ogg | We have lost a vent!
a_pakistan_vent_lost1.ogg | The enemy has taken our vent!
a_pakistan_vent_lost2.ogg | Vent gone dark. Take it back!
a_pakistan_attacked0.ogg | Somebody is shooting at us!
a_pakistan_attacked1.ogg | Trouble off your screen, Commander!
a_pakistan_attacked2.ogg | Your crews are taking hits!
a_pakistan_capturing0.ogg | Enemy engineers are inside our building!
a_pakistan_captured0.ogg | The building is ours. Kindly change the flags.
a_pakistan_building_lost0.ogg | We have lost a building!
a_pakistan_air_raid0.ogg | Enemy aircraft! Look up, everybody!
a_pakistan_arrived0.ogg | New crews are here, and eager.
a_pakistan_arrived1.ogg | New vehicles have landed.
a_pakistan_tank_drowned0.ogg | The sea has taken a tank!
a_pakistan_tank_drowned1.ogg | A tank is underwater. That was avoidable, Commander.
a_pakistan_unit_lost0.ogg | We have lost one of ours.
a_pakistan_unit_lost1.ogg | One crew down, Commander.
a_pakistan_winning0.ogg | We are nearly there, Commander. Hold those vents!
a_pakistan_losing0.ogg | The enemy is close to winning! Take their vents, now!
a_pakistan_victory0.ogg | Victory! Well played, all of you! The tide is ours!
a_pakistan_defeat0.ogg | Defeat. Hold your heads high. The sea keeps the rest.
a_pakistan_power_built0.ogg | Our strategic weapon stands. The countdown is running.
a_pakistan_enemy_power0.ogg | Warning. The enemy has built a strategic weapon.
a_pakistan_power_ready0.ogg | Strategic weapon ready. The decision is yours, Commander.
a_pakistan_enemy_ready0.ogg | Warning. The enemy can strike at any moment.
a_pakistan_strike_soon0.ogg | One minute until the enemy can strike.
a_pakistan_launched0.ogg | Launch confirmed. There is no calling it back.
a_pakistan_strike0.ogg | Strike incoming! Clear the marked area!
a_pakistan_hacked0.ogg | Somebody is inside our computers!
a_pakistan_submarine0.ogg | Something is moving under the water!
a_pakistan_promoted0.ogg | One of our crews has earned a stripe.
a_pakistan_base_attacked0.ogg | Our base is under attack!
a_pakistan_base_attacked1.ogg | They are at our gates, Commander!
a_pakistan_hq_danger0.ogg | Headquarters is badly hit. Protect it!
a_pakistan_ready0.ogg | Building complete. Choose a place.
a_pakistan_ready1.ogg | It is finished. Where shall it stand?
a_pakistan_no_money0.ogg | We are out of brine-fire. The work has stopped.
a_pakistan_low_power0.ogg | Not enough power. Everything runs at half speed.
a_pakistan_power_back0.ogg | Full power again.
a_pakistan_vent_found0.ogg | New vent on the chart.
a_pakistan_vent_threat0.ogg | The enemy is standing at our vent!
a_pakistan_tide_risk0.ogg | Vehicles on the sand, and the sea is coming. Pull them back!
a_pakistan_ship_risk0.ogg | Our ships will run aground. Move them now!
a_pakistan_sea_stopped0.ogg | The sea has stopped one of our buildings.
a_pakistan_bridge_down0.ogg | A bridge has fallen.
a_pakistan_bridge_up0.ogg | The bridge carries again.
a_pakistan_strike_stopped0.ogg | The strike is stopped. Everybody breathe.
a_pakistan_our_strike_stopped0.ogg | Our strike was stopped before it could hit.
a_pakistan_special_ready0.ogg | Our special crew is ready.
a_pakistan_start_search0.ogg | Send units out. Find the vents and the enemy.
a_pakistan_start_vents0.ogg | Take the vents while the sea is out.
a_pakistan_still_sea0.ogg | The sea stands still today.
a_pakistan_build_start0.ogg | Construction has started.
a_pakistan_build_start1.ogg | The builders are at work.
a_pakistan_built0.ogg | The new building stands.
a_pakistan_built1.ogg | Building in place, Commander.
a_pakistan_job_cancelled0.ogg | Order cancelled. The brine-fire comes back.
a_pakistan_sold0.ogg | Building sold.
a_pakistan_repair_start0.ogg | Repairs have started.
a_pakistan_no_damage0.ogg | There is nothing to repair here.
a_pakistan_bad_place0.ogg | We cannot build there.
a_pakistan_bad_place1.ogg | That ground will not do. Try another place.
a_pakistan_place_blocked0.ogg | Something is in the way. Find another place.
a_pakistan_place_far0.ogg | That is too far from our base.
a_pakistan_place_vent0.ogg | This one needs a vent that we hold.
a_pakistan_place_water0.ogg | This one needs deep water.
a_pakistan_place_legs0.ogg | It needs sea legs there.
a_pakistan_needs_building0.ogg | We need another building first.
a_pakistan_queue_full0.ogg | The queue is full.
a_pakistan_only_one0.ogg | We can have only one of those.
a_pakistan_map_full0.ogg | There is no room for more units.
a_pakistan_no_pad0.ogg | There is no free place for more aircraft.
a_pakistan_waits_ebb0.ogg | The new vehicles are waiting for low water.
a_pakistan_command_lost0.ogg | Our command structure is lost! Without it, we cannot build.
a_pakistan_building_back0.ogg | Our building works again.
a_pakistan_unit_order0.ogg | New unit on order.
a_pakistan_arrived_ship0.ogg | A new ship has joined the fleet.
a_pakistan_arrived_air0.ogg | New aircraft, ready to fly.
a_pakistan_ship_lost0.ogg | We have lost a ship.
a_pakistan_air_lost0.ogg | We have lost an aircraft.
a_pakistan_ship_aground0.ogg | One of our ships has run aground!
a_pakistan_ice_risk0.ogg | The ice is about to break. Pull the vehicles back!
a_pakistan_ice_ship_risk0.ogg | The sea is freezing. Move our ships now!
a_pakistan_ice_broken0.ogg | The ice has taken a tank!
a_pakistan_hack_over0.ogg | Our computers are ours again.
a_pakistan_vent_lost_unknown0.ogg | The enemy holds a vent that we have not found yet.
a_pakistan_no_weapon0.ogg | We have no strategic weapon.
a_pakistan_power_wait0.ogg | The strategic weapon is not ready yet.
a_pakistan_power_held0.ogg | The countdown has stopped.
a_pakistan_choose_target0.ogg | Choose a target.
a_pakistan_bad_target0.ogg | We cannot strike there.
a_pakistan_own_risk0.ogg | Careful! Our own crews are in the target area.
a_pakistan_strike_hit0.ogg | Our strike has hit.
a_pakistan_strike_over0.ogg | The strike is over. Count your crews.
a_pakistan_paused0.ogg | The battle stands still.
a_pakistan_go0.ogg | Go!
a_pakistan_planning0.ogg | Planning. Give your orders.
a_pakistan_planning_go0.ogg | All orders start now!
```

### 6. Ukraine

- **Role:** Harbour Control, Odesa. Woman, about 30.
- **Voice:** bright and lively, about 220 Hz, fast (175 words a minute).
- **Character:** the youngest in the room, quick, brave and impossible to discourage.
- **Accent:** Ukrainian, Odesa on the Black Sea: soft "l", rolled light "r", a breathed "h", open singing vowels.
- **Calm:** awake, with a grin. **Warning:** fast but every word sits. **Victory:** bursts out laughing with joy. **Defeat:** stubborn: next time.
- **Sound:** close, dry. No radio, no echo.
- **Two examples:** "Harbour Control! Good morning, Commander! The tide is moving, so are we!" / "The sea returns in ten seconds! Tanks, to high ground!"
- **Avoid:** sadness as a habit, any hint at a real war, a heavy "Russian" film accent.

```
a_ukraine_welcome0.ogg | Harbour Control! Good morning, Commander! The tide is moving, so are we!
a_ukraine_flood_soon0.ogg | The sea returns in ten seconds! Tanks, to high ground!
a_ukraine_ebb_soon0.ogg | The sea leaves in ten seconds! Ships, to deep water!
a_ukraine_flood0.ogg | High water! The fleet can go anywhere!
a_ukraine_ebb0.ogg | Low water! The seabed is open. Go, go, tanks!
a_ukraine_vent_taken0.ogg | Vent secured.
a_ukraine_vent_taken1.ogg | That vent is ours.
a_ukraine_vent_taken2.ogg | New vent on the line. Good work.
a_ukraine_vent_lost0.ogg | We have lost a vent!
a_ukraine_vent_lost1.ogg | The enemy has taken our vent!
a_ukraine_vent_lost2.ogg | Vent gone dark. Take it back!
a_ukraine_attacked0.ogg | Somebody is shooting at us!
a_ukraine_attacked1.ogg | Trouble off your screen, Commander!
a_ukraine_attacked2.ogg | Your crews are taking hits!
a_ukraine_capturing0.ogg | Enemy engineers are inside our building!
a_ukraine_captured0.ogg | The building is ours! Flags up!
a_ukraine_building_lost0.ogg | We have lost a building!
a_ukraine_air_raid0.ogg | Enemy aircraft! Look up, everybody!
a_ukraine_arrived0.ogg | New crews! They could not wait!
a_ukraine_arrived1.ogg | New vehicles have landed.
a_ukraine_tank_drowned0.ogg | The sea has taken a tank!
a_ukraine_tank_drowned1.ogg | Tank underwater! Please, can we not do that again?
a_ukraine_unit_lost0.ogg | We have lost one of ours.
a_ukraine_unit_lost1.ogg | One crew down, Commander.
a_ukraine_winning0.ogg | We are nearly there, Commander. Hold those vents!
a_ukraine_losing0.ogg | The enemy is close to winning! Take their vents, now!
a_ukraine_victory0.ogg | Victory! We did it! The tide is ours!
a_ukraine_defeat0.ogg | We lost this one. This one! The sea keeps the rest.
a_ukraine_power_built0.ogg | Our strategic weapon stands. The countdown is running.
a_ukraine_enemy_power0.ogg | Warning. The enemy has built a strategic weapon.
a_ukraine_power_ready0.ogg | Strategic weapon ready. The decision is yours, Commander.
a_ukraine_enemy_ready0.ogg | Warning. The enemy can strike at any moment.
a_ukraine_strike_soon0.ogg | One minute until the enemy can strike.
a_ukraine_launched0.ogg | Launch confirmed. There is no calling it back.
a_ukraine_strike0.ogg | Strike incoming! Clear the marked area!
a_ukraine_hacked0.ogg | Somebody is inside our computers!
a_ukraine_submarine0.ogg | Something is moving under the water!
a_ukraine_promoted0.ogg | One of our crews has earned a stripe.
a_ukraine_base_attacked0.ogg | Our base is under attack!
a_ukraine_base_attacked1.ogg | They are at our gates, Commander!
a_ukraine_hq_danger0.ogg | Headquarters is badly hit. Protect it!
a_ukraine_ready0.ogg | Building complete. Choose a place.
a_ukraine_ready1.ogg | It is finished. Where shall it stand?
a_ukraine_no_money0.ogg | We are out of brine-fire. The work has stopped.
a_ukraine_low_power0.ogg | Not enough power. Everything runs at half speed.
a_ukraine_power_back0.ogg | Full power again.
a_ukraine_vent_found0.ogg | New vent on the chart.
a_ukraine_vent_threat0.ogg | The enemy is standing at our vent!
a_ukraine_tide_risk0.ogg | Vehicles on the sand, and the sea is coming. Pull them back!
a_ukraine_ship_risk0.ogg | Our ships will run aground. Move them now!
a_ukraine_sea_stopped0.ogg | The sea has stopped one of our buildings.
a_ukraine_bridge_down0.ogg | A bridge has fallen.
a_ukraine_bridge_up0.ogg | The bridge carries again.
a_ukraine_strike_stopped0.ogg | The strike is stopped. Everybody breathe.
a_ukraine_our_strike_stopped0.ogg | Our strike was stopped before it could hit.
a_ukraine_special_ready0.ogg | Our special crew is ready.
a_ukraine_start_search0.ogg | Send units out. Find the vents and the enemy.
a_ukraine_start_vents0.ogg | Take the vents while the sea is out.
a_ukraine_still_sea0.ogg | The sea stands still today.
a_ukraine_build_start0.ogg | Construction has started.
a_ukraine_build_start1.ogg | The builders are at work.
a_ukraine_built0.ogg | The new building stands.
a_ukraine_built1.ogg | Building in place, Commander.
a_ukraine_job_cancelled0.ogg | Order cancelled. The brine-fire comes back.
a_ukraine_sold0.ogg | Building sold.
a_ukraine_repair_start0.ogg | Repairs have started.
a_ukraine_no_damage0.ogg | There is nothing to repair here.
a_ukraine_bad_place0.ogg | We cannot build there.
a_ukraine_bad_place1.ogg | That ground will not do. Try another place.
a_ukraine_place_blocked0.ogg | Something is in the way. Find another place.
a_ukraine_place_far0.ogg | That is too far from our base.
a_ukraine_place_vent0.ogg | This one needs a vent that we hold.
a_ukraine_place_water0.ogg | This one needs deep water.
a_ukraine_place_legs0.ogg | It needs sea legs there.
a_ukraine_needs_building0.ogg | We need another building first.
a_ukraine_queue_full0.ogg | The queue is full.
a_ukraine_only_one0.ogg | We can have only one of those.
a_ukraine_map_full0.ogg | There is no room for more units.
a_ukraine_no_pad0.ogg | There is no free place for more aircraft.
a_ukraine_waits_ebb0.ogg | The new vehicles are waiting for low water.
a_ukraine_command_lost0.ogg | Our command structure is lost! Without it, we cannot build.
a_ukraine_building_back0.ogg | Our building works again.
a_ukraine_unit_order0.ogg | New unit on order.
a_ukraine_arrived_ship0.ogg | A new ship has joined the fleet.
a_ukraine_arrived_air0.ogg | New aircraft, ready to fly.
a_ukraine_ship_lost0.ogg | We have lost a ship.
a_ukraine_air_lost0.ogg | We have lost an aircraft.
a_ukraine_ship_aground0.ogg | One of our ships has run aground!
a_ukraine_ice_risk0.ogg | The ice is about to break. Pull the vehicles back!
a_ukraine_ice_ship_risk0.ogg | The sea is freezing. Move our ships now!
a_ukraine_ice_broken0.ogg | The ice has taken a tank!
a_ukraine_hack_over0.ogg | Our computers are ours again.
a_ukraine_vent_lost_unknown0.ogg | The enemy holds a vent that we have not found yet.
a_ukraine_no_weapon0.ogg | We have no strategic weapon.
a_ukraine_power_wait0.ogg | The strategic weapon is not ready yet.
a_ukraine_power_held0.ogg | The countdown has stopped.
a_ukraine_choose_target0.ogg | Choose a target.
a_ukraine_bad_target0.ogg | We cannot strike there.
a_ukraine_own_risk0.ogg | Careful! Our own crews are in the target area.
a_ukraine_strike_hit0.ogg | Our strike has hit.
a_ukraine_strike_over0.ogg | The strike is over. Count your crews.
a_ukraine_paused0.ogg | The battle stands still.
a_ukraine_go0.ogg | Go!
a_ukraine_planning0.ogg | Planning. Give your orders.
a_ukraine_planning_go0.ogg | All orders start now!
```

### 7. Russia

- **Role:** Harbour Control, Saint Petersburg. Woman, about 62.
- **Voice:** very low and dark, about 150 Hz, slow (125 words a minute).
- **Character:** a grandmother of the fleet: nothing surprises her, and she is always right.
- **Accent:** Russian, Saint Petersburg, cultivated: dark "l", rolled "r", "h" with breath, long calm vowels. The grammar is perfect.
- **Calm:** dry as old paper. **Warning:** even slower and lower: that is what makes it frightening. **Victory:** one warm short laugh. **Defeat:** without pity and without blame.
- **Sound:** close, dry, very near. No radio, no echo.
- **Two examples:** "Harbour Control. You are awake, Commander. Good. So is the sea." / "The sea returns in ten seconds! Tanks, to high ground!"
- **Avoid:** a spy-film villain, vodka and bear jokes, shouting.

```
a_russia_welcome0.ogg | Harbour Control. You are awake, Commander. Good. So is the sea.
a_russia_flood_soon0.ogg | The sea returns in ten seconds! Tanks, to high ground!
a_russia_ebb_soon0.ogg | The sea leaves in ten seconds! Ships, to deep water!
a_russia_flood0.ogg | High water. The fleet can go anywhere. Dress warmly.
a_russia_ebb0.ogg | Low water. The seabed is open to tanks. It will not wait for you.
a_russia_vent_taken0.ogg | Vent secured.
a_russia_vent_taken1.ogg | That vent is ours.
a_russia_vent_taken2.ogg | New vent on the line. Good work.
a_russia_vent_lost0.ogg | We have lost a vent!
a_russia_vent_lost1.ogg | The enemy has taken our vent!
a_russia_vent_lost2.ogg | Vent gone dark. Take it back!
a_russia_attacked0.ogg | Somebody is shooting at us!
a_russia_attacked1.ogg | Trouble off your screen, Commander!
a_russia_attacked2.ogg | Your crews are taking hits!
a_russia_capturing0.ogg | Enemy engineers are inside our building!
a_russia_captured0.ogg | The building is ours. It was always a good building.
a_russia_building_lost0.ogg | We have lost a building!
a_russia_air_raid0.ogg | Enemy aircraft! Look up, everybody!
a_russia_arrived0.ogg | New crews. So young.
a_russia_arrived1.ogg | New vehicles have landed.
a_russia_tank_drowned0.ogg | The sea has taken a tank!
a_russia_tank_drowned1.ogg | Tank underwater. The sea did tell us.
a_russia_unit_lost0.ogg | We have lost one of ours.
a_russia_unit_lost1.ogg | One crew down, Commander.
a_russia_winning0.ogg | We are nearly there, Commander. Hold those vents!
a_russia_losing0.ogg | The enemy is close to winning! Take their vents, now!
a_russia_victory0.ogg | Victory. I was never worried. The tide is ours.
a_russia_defeat0.ogg | Defeat. Sit. Drink something hot. The sea keeps the rest.
a_russia_power_built0.ogg | Our strategic weapon stands. The countdown is running.
a_russia_enemy_power0.ogg | Warning. The enemy has built a strategic weapon.
a_russia_power_ready0.ogg | Strategic weapon ready. The decision is yours, Commander.
a_russia_enemy_ready0.ogg | Warning. The enemy can strike at any moment.
a_russia_strike_soon0.ogg | One minute until the enemy can strike.
a_russia_launched0.ogg | Launch confirmed. There is no calling it back.
a_russia_strike0.ogg | Strike incoming! Clear the marked area!
a_russia_hacked0.ogg | Somebody is inside our computers!
a_russia_submarine0.ogg | Something is moving under the water!
a_russia_promoted0.ogg | One of our crews has earned a stripe.
a_russia_base_attacked0.ogg | Our base is under attack!
a_russia_base_attacked1.ogg | They are at our gates, Commander!
a_russia_hq_danger0.ogg | Headquarters is badly hit. Protect it!
a_russia_ready0.ogg | Building complete. Choose a place.
a_russia_ready1.ogg | It is finished. Where shall it stand?
a_russia_no_money0.ogg | We are out of brine-fire. The work has stopped.
a_russia_low_power0.ogg | Not enough power. Everything runs at half speed.
a_russia_power_back0.ogg | Full power again.
a_russia_vent_found0.ogg | New vent on the chart.
a_russia_vent_threat0.ogg | The enemy is standing at our vent!
a_russia_tide_risk0.ogg | Vehicles on the sand, and the sea is coming. Pull them back!
a_russia_ship_risk0.ogg | Our ships will run aground. Move them now!
a_russia_sea_stopped0.ogg | The sea has stopped one of our buildings.
a_russia_bridge_down0.ogg | A bridge has fallen.
a_russia_bridge_up0.ogg | The bridge carries again.
a_russia_strike_stopped0.ogg | The strike is stopped. Everybody breathe.
a_russia_our_strike_stopped0.ogg | Our strike was stopped before it could hit.
a_russia_special_ready0.ogg | Our special crew is ready.
a_russia_start_search0.ogg | Send units out. Find the vents and the enemy.
a_russia_start_vents0.ogg | Take the vents while the sea is out.
a_russia_still_sea0.ogg | The sea stands still today.
a_russia_build_start0.ogg | Construction has started.
a_russia_build_start1.ogg | The builders are at work.
a_russia_built0.ogg | The new building stands.
a_russia_built1.ogg | Building in place, Commander.
a_russia_job_cancelled0.ogg | Order cancelled. The brine-fire comes back.
a_russia_sold0.ogg | Building sold.
a_russia_repair_start0.ogg | Repairs have started.
a_russia_no_damage0.ogg | There is nothing to repair here.
a_russia_bad_place0.ogg | We cannot build there.
a_russia_bad_place1.ogg | That ground will not do. Try another place.
a_russia_place_blocked0.ogg | Something is in the way. Find another place.
a_russia_place_far0.ogg | That is too far from our base.
a_russia_place_vent0.ogg | This one needs a vent that we hold.
a_russia_place_water0.ogg | This one needs deep water.
a_russia_place_legs0.ogg | It needs sea legs there.
a_russia_needs_building0.ogg | We need another building first.
a_russia_queue_full0.ogg | The queue is full.
a_russia_only_one0.ogg | We can have only one of those.
a_russia_map_full0.ogg | There is no room for more units.
a_russia_no_pad0.ogg | There is no free place for more aircraft.
a_russia_waits_ebb0.ogg | The new vehicles are waiting for low water.
a_russia_command_lost0.ogg | Our command structure is lost! Without it, we cannot build.
a_russia_building_back0.ogg | Our building works again.
a_russia_unit_order0.ogg | New unit on order.
a_russia_arrived_ship0.ogg | A new ship has joined the fleet.
a_russia_arrived_air0.ogg | New aircraft, ready to fly.
a_russia_ship_lost0.ogg | We have lost a ship.
a_russia_air_lost0.ogg | We have lost an aircraft.
a_russia_ship_aground0.ogg | One of our ships has run aground!
a_russia_ice_risk0.ogg | The ice is about to break. Pull the vehicles back!
a_russia_ice_ship_risk0.ogg | The sea is freezing. Move our ships now!
a_russia_ice_broken0.ogg | The ice has taken a tank!
a_russia_hack_over0.ogg | Our computers are ours again.
a_russia_vent_lost_unknown0.ogg | The enemy holds a vent that we have not found yet.
a_russia_no_weapon0.ogg | We have no strategic weapon.
a_russia_power_wait0.ogg | The strategic weapon is not ready yet.
a_russia_power_held0.ogg | The countdown has stopped.
a_russia_choose_target0.ogg | Choose a target.
a_russia_bad_target0.ogg | We cannot strike there.
a_russia_own_risk0.ogg | Careful! Our own crews are in the target area.
a_russia_strike_hit0.ogg | Our strike has hit.
a_russia_strike_over0.ogg | The strike is over. Count your crews.
a_russia_paused0.ogg | The battle stands still.
a_russia_go0.ogg | Go!
a_russia_planning0.ogg | Planning. Give your orders.
a_russia_planning_go0.ogg | All orders start now!
```

### 8. China

- **Role:** Harbour Control, Qingdao. Man, about 60.
- **Voice:** calm middle voice, about 115 Hz, measured (135 words a minute).
- **Character:** a patient teacher of strategy who sees three moves ahead.
- **Accent:** Mandarin speaker, educated Beijing standard: clear separate syllables, light "r" at the ends, "th" close to "s", even melody.
- **Calm:** gentle, unhurried. **Warning:** each word placed like a stone on a board. **Victory:** a quiet, deep satisfaction. **Defeat:** thoughtful: a lesson.
- **Sound:** close, dry. No radio, no echo.
- **Two examples:** "Harbour Control. Good morning, Commander. The sea makes the first move." / "The sea returns in ten seconds! Tanks, to high ground!"
- **Avoid:** fortune-cookie wisdom, mixed-up "l" and "r", kung-fu film talk.

```
a_china_welcome0.ogg | Harbour Control. Good morning, Commander. The sea makes the first move.
a_china_flood_soon0.ogg | The sea returns in ten seconds! Tanks, to high ground!
a_china_ebb_soon0.ogg | The sea leaves in ten seconds! Ships, to deep water!
a_china_flood0.ogg | High water. Every vent is open to the fleet.
a_china_ebb0.ogg | Low water. The seabed is a road again.
a_china_vent_taken0.ogg | Vent secured.
a_china_vent_taken1.ogg | That vent is ours.
a_china_vent_taken2.ogg | New vent on the line. Good work.
a_china_vent_lost0.ogg | We have lost a vent!
a_china_vent_lost1.ogg | The enemy has taken our vent!
a_china_vent_lost2.ogg | Vent gone dark. Take it back!
a_china_attacked0.ogg | Somebody is shooting at us!
a_china_attacked1.ogg | Trouble off your screen, Commander!
a_china_attacked2.ogg | Your crews are taking hits!
a_china_capturing0.ogg | Enemy engineers are inside our building!
a_china_captured0.ogg | The building is ours. It works for us now.
a_china_building_lost0.ogg | We have lost a building!
a_china_air_raid0.ogg | Enemy aircraft! Look up, everybody!
a_china_arrived0.ogg | New crews. More are on the way.
a_china_arrived1.ogg | New vehicles have landed.
a_china_tank_drowned0.ogg | The sea has taken a tank!
a_china_tank_drowned1.ogg | A tank is under water. We were one move too late.
a_china_unit_lost0.ogg | We have lost one of ours.
a_china_unit_lost1.ogg | One crew down, Commander.
a_china_winning0.ogg | We are nearly there, Commander. Hold those vents!
a_china_losing0.ogg | The enemy is close to winning! Take their vents, now!
a_china_victory0.ogg | Victory. Well thought, and well done. The tide is ours.
a_china_defeat0.ogg | Defeat. We remember every move. The sea keeps the rest.
a_china_power_built0.ogg | Our strategic weapon stands. The countdown is running.
a_china_enemy_power0.ogg | Warning. The enemy has built a strategic weapon.
a_china_power_ready0.ogg | Strategic weapon ready. The decision is yours, Commander.
a_china_enemy_ready0.ogg | Warning. The enemy can strike at any moment.
a_china_strike_soon0.ogg | One minute until the enemy can strike.
a_china_launched0.ogg | Launch confirmed. There is no calling it back.
a_china_strike0.ogg | Strike incoming! Clear the marked area!
a_china_hacked0.ogg | Somebody is inside our computers!
a_china_submarine0.ogg | Something is moving under the water!
a_china_promoted0.ogg | One of our crews has earned a stripe.
a_china_base_attacked0.ogg | Our base is under attack!
a_china_base_attacked1.ogg | They are at our gates, Commander!
a_china_hq_danger0.ogg | Headquarters is badly hit. Protect it!
a_china_ready0.ogg | Building complete. Choose a place.
a_china_ready1.ogg | It is finished. Where shall it stand?
a_china_no_money0.ogg | We are out of brine-fire. The work has stopped.
a_china_low_power0.ogg | Not enough power. Everything runs at half speed.
a_china_power_back0.ogg | Full power again.
a_china_vent_found0.ogg | New vent on the chart.
a_china_vent_threat0.ogg | The enemy is standing at our vent!
a_china_tide_risk0.ogg | Vehicles on the sand, and the sea is coming. Pull them back!
a_china_ship_risk0.ogg | Our ships will run aground. Move them now!
a_china_sea_stopped0.ogg | The sea has stopped one of our buildings.
a_china_bridge_down0.ogg | A bridge has fallen.
a_china_bridge_up0.ogg | The bridge carries again.
a_china_strike_stopped0.ogg | The strike is stopped. Everybody breathe.
a_china_our_strike_stopped0.ogg | Our strike was stopped before it could hit.
a_china_special_ready0.ogg | Our special crew is ready.
a_china_start_search0.ogg | Send units out. Find the vents and the enemy.
a_china_start_vents0.ogg | Take the vents while the sea is out.
a_china_still_sea0.ogg | The sea stands still today.
a_china_build_start0.ogg | Construction has started.
a_china_build_start1.ogg | The builders are at work.
a_china_built0.ogg | The new building stands.
a_china_built1.ogg | Building in place, Commander.
a_china_job_cancelled0.ogg | Order cancelled. The brine-fire comes back.
a_china_sold0.ogg | Building sold.
a_china_repair_start0.ogg | Repairs have started.
a_china_no_damage0.ogg | There is nothing to repair here.
a_china_bad_place0.ogg | We cannot build there.
a_china_bad_place1.ogg | That ground will not do. Try another place.
a_china_place_blocked0.ogg | Something is in the way. Find another place.
a_china_place_far0.ogg | That is too far from our base.
a_china_place_vent0.ogg | This one needs a vent that we hold.
a_china_place_water0.ogg | This one needs deep water.
a_china_place_legs0.ogg | It needs sea legs there.
a_china_needs_building0.ogg | We need another building first.
a_china_queue_full0.ogg | The queue is full.
a_china_only_one0.ogg | We can have only one of those.
a_china_map_full0.ogg | There is no room for more units.
a_china_no_pad0.ogg | There is no free place for more aircraft.
a_china_waits_ebb0.ogg | The new vehicles are waiting for low water.
a_china_command_lost0.ogg | Our command structure is lost! Without it, we cannot build.
a_china_building_back0.ogg | Our building works again.
a_china_unit_order0.ogg | New unit on order.
a_china_arrived_ship0.ogg | A new ship has joined the fleet.
a_china_arrived_air0.ogg | New aircraft, ready to fly.
a_china_ship_lost0.ogg | We have lost a ship.
a_china_air_lost0.ogg | We have lost an aircraft.
a_china_ship_aground0.ogg | One of our ships has run aground!
a_china_ice_risk0.ogg | The ice is about to break. Pull the vehicles back!
a_china_ice_ship_risk0.ogg | The sea is freezing. Move our ships now!
a_china_ice_broken0.ogg | The ice has taken a tank!
a_china_hack_over0.ogg | Our computers are ours again.
a_china_vent_lost_unknown0.ogg | The enemy holds a vent that we have not found yet.
a_china_no_weapon0.ogg | We have no strategic weapon.
a_china_power_wait0.ogg | The strategic weapon is not ready yet.
a_china_power_held0.ogg | The countdown has stopped.
a_china_choose_target0.ogg | Choose a target.
a_china_bad_target0.ogg | We cannot strike there.
a_china_own_risk0.ogg | Careful! Our own crews are in the target area.
a_china_strike_hit0.ogg | Our strike has hit.
a_china_strike_over0.ogg | The strike is over. Count your crews.
a_china_paused0.ogg | The battle stands still.
a_china_go0.ogg | Go!
a_china_planning0.ogg | Planning. Give your orders.
a_china_planning_go0.ogg | All orders start now!
```

### 9. North Korea

- **Role:** Harbour Control, Wonsan. Man, about 35.
- **Voice:** clear tenor, about 140 Hz, crisp and formal (150 words a minute).
- **Character:** a model officer: perfect posture, and once in a while a very small joke.
- **Accent:** Korean, Pyongyang standard: every syllable equally long, soft "r" and "l", "f" near "p", sentences end firmly.
- **Calm:** formal and polite. **Warning:** sharp and very exact. **Victory:** pride he can hardly hold back. **Defeat:** stands straight, voice a little lower.
- **Sound:** close, dry. No radio, no echo.
- **Two examples:** "Harbour Control, on duty. The tide table is ready, Commander." / "The sea returns in ten seconds! Tanks, to high ground!"
- **Avoid:** a state television announcer in ecstasy, any leader, slogans, robot speech.

```
a_north-korea_welcome0.ogg | Harbour Control, on duty. The tide table is ready, Commander.
a_north-korea_flood_soon0.ogg | The sea returns in ten seconds! Tanks, to high ground!
a_north-korea_ebb_soon0.ogg | The sea leaves in ten seconds! Ships, to deep water!
a_north-korea_flood0.ogg | High water. All sea roads are open.
a_north-korea_ebb0.ogg | Low water. The seabed is open to tanks. Boats, rest.
a_north-korea_vent_taken0.ogg | Vent secured.
a_north-korea_vent_taken1.ogg | That vent is ours.
a_north-korea_vent_taken2.ogg | New vent on the line. Good work.
a_north-korea_vent_lost0.ogg | We have lost a vent!
a_north-korea_vent_lost1.ogg | The enemy has taken our vent!
a_north-korea_vent_lost2.ogg | Vent gone dark. Take it back!
a_north-korea_attacked0.ogg | Somebody is shooting at us!
a_north-korea_attacked1.ogg | Trouble off your screen, Commander!
a_north-korea_attacked2.ogg | Your crews are taking hits!
a_north-korea_capturing0.ogg | Enemy engineers are inside our building!
a_north-korea_captured0.ogg | The building is ours. The new flag is straight.
a_north-korea_building_lost0.ogg | We have lost a building!
a_north-korea_air_raid0.ogg | Enemy aircraft! Look up, everybody!
a_north-korea_arrived0.ogg | New crews, present and correct.
a_north-korea_arrived1.ogg | New vehicles have landed.
a_north-korea_tank_drowned0.ogg | The sea has taken a tank!
a_north-korea_tank_drowned1.ogg | One tank is under water. It is noted.
a_north-korea_unit_lost0.ogg | We have lost one of ours.
a_north-korea_unit_lost1.ogg | One crew down, Commander.
a_north-korea_winning0.ogg | We are nearly there, Commander. Hold those vents!
a_north-korea_losing0.ogg | The enemy is close to winning! Take their vents, now!
a_north-korea_victory0.ogg | Victory! Permission to smile, Commander? The tide is ours!
a_north-korea_defeat0.ogg | Defeat. We stand straight. The sea keeps the rest.
a_north-korea_power_built0.ogg | Our strategic weapon stands. The countdown is running.
a_north-korea_enemy_power0.ogg | Warning. The enemy has built a strategic weapon.
a_north-korea_power_ready0.ogg | Strategic weapon ready. The decision is yours, Commander.
a_north-korea_enemy_ready0.ogg | Warning. The enemy can strike at any moment.
a_north-korea_strike_soon0.ogg | One minute until the enemy can strike.
a_north-korea_launched0.ogg | Launch confirmed. There is no calling it back.
a_north-korea_strike0.ogg | Strike incoming! Clear the marked area!
a_north-korea_hacked0.ogg | Somebody is inside our computers!
a_north-korea_submarine0.ogg | Something is moving under the water!
a_north-korea_promoted0.ogg | One of our crews has earned a stripe.
a_north-korea_base_attacked0.ogg | Our base is under attack!
a_north-korea_base_attacked1.ogg | They are at our gates, Commander!
a_north-korea_hq_danger0.ogg | Headquarters is badly hit. Protect it!
a_north-korea_ready0.ogg | Building complete. Choose a place.
a_north-korea_ready1.ogg | It is finished. Where shall it stand?
a_north-korea_no_money0.ogg | We are out of brine-fire. The work has stopped.
a_north-korea_low_power0.ogg | Not enough power. Everything runs at half speed.
a_north-korea_power_back0.ogg | Full power again.
a_north-korea_vent_found0.ogg | New vent on the chart.
a_north-korea_vent_threat0.ogg | The enemy is standing at our vent!
a_north-korea_tide_risk0.ogg | Vehicles on the sand, and the sea is coming. Pull them back!
a_north-korea_ship_risk0.ogg | Our ships will run aground. Move them now!
a_north-korea_sea_stopped0.ogg | The sea has stopped one of our buildings.
a_north-korea_bridge_down0.ogg | A bridge has fallen.
a_north-korea_bridge_up0.ogg | The bridge carries again.
a_north-korea_strike_stopped0.ogg | The strike is stopped. Everybody breathe.
a_north-korea_our_strike_stopped0.ogg | Our strike was stopped before it could hit.
a_north-korea_special_ready0.ogg | Our special crew is ready.
a_north-korea_start_search0.ogg | Send units out. Find the vents and the enemy.
a_north-korea_start_vents0.ogg | Take the vents while the sea is out.
a_north-korea_still_sea0.ogg | The sea stands still today.
a_north-korea_build_start0.ogg | Construction has started.
a_north-korea_build_start1.ogg | The builders are at work.
a_north-korea_built0.ogg | The new building stands.
a_north-korea_built1.ogg | Building in place, Commander.
a_north-korea_job_cancelled0.ogg | Order cancelled. The brine-fire comes back.
a_north-korea_sold0.ogg | Building sold.
a_north-korea_repair_start0.ogg | Repairs have started.
a_north-korea_no_damage0.ogg | There is nothing to repair here.
a_north-korea_bad_place0.ogg | We cannot build there.
a_north-korea_bad_place1.ogg | That ground will not do. Try another place.
a_north-korea_place_blocked0.ogg | Something is in the way. Find another place.
a_north-korea_place_far0.ogg | That is too far from our base.
a_north-korea_place_vent0.ogg | This one needs a vent that we hold.
a_north-korea_place_water0.ogg | This one needs deep water.
a_north-korea_place_legs0.ogg | It needs sea legs there.
a_north-korea_needs_building0.ogg | We need another building first.
a_north-korea_queue_full0.ogg | The queue is full.
a_north-korea_only_one0.ogg | We can have only one of those.
a_north-korea_map_full0.ogg | There is no room for more units.
a_north-korea_no_pad0.ogg | There is no free place for more aircraft.
a_north-korea_waits_ebb0.ogg | The new vehicles are waiting for low water.
a_north-korea_command_lost0.ogg | Our command structure is lost! Without it, we cannot build.
a_north-korea_building_back0.ogg | Our building works again.
a_north-korea_unit_order0.ogg | New unit on order.
a_north-korea_arrived_ship0.ogg | A new ship has joined the fleet.
a_north-korea_arrived_air0.ogg | New aircraft, ready to fly.
a_north-korea_ship_lost0.ogg | We have lost a ship.
a_north-korea_air_lost0.ogg | We have lost an aircraft.
a_north-korea_ship_aground0.ogg | One of our ships has run aground!
a_north-korea_ice_risk0.ogg | The ice is about to break. Pull the vehicles back!
a_north-korea_ice_ship_risk0.ogg | The sea is freezing. Move our ships now!
a_north-korea_ice_broken0.ogg | The ice has taken a tank!
a_north-korea_hack_over0.ogg | Our computers are ours again.
a_north-korea_vent_lost_unknown0.ogg | The enemy holds a vent that we have not found yet.
a_north-korea_no_weapon0.ogg | We have no strategic weapon.
a_north-korea_power_wait0.ogg | The strategic weapon is not ready yet.
a_north-korea_power_held0.ogg | The countdown has stopped.
a_north-korea_choose_target0.ogg | Choose a target.
a_north-korea_bad_target0.ogg | We cannot strike there.
a_north-korea_own_risk0.ogg | Careful! Our own crews are in the target area.
a_north-korea_strike_hit0.ogg | Our strike has hit.
a_north-korea_strike_over0.ogg | The strike is over. Count your crews.
a_north-korea_paused0.ogg | The battle stands still.
a_north-korea_go0.ogg | Go!
a_north-korea_planning0.ogg | Planning. Give your orders.
a_north-korea_planning_go0.ogg | All orders start now!
```

### 10. Iran

- **Role:** Harbour Control, Bandar Abbas. Man, about 48.
- **Voice:** velvet baritone, about 105 Hz, singing calm (140 words a minute).
- **Character:** a sailor who reads poetry on the night watch.
- **Accent:** Persian, educated Tehran: soft "r", "w" near "v", "th" near "t" or "s", the voice sinks gracefully at the end of a sentence.
- **Calm:** soft, picture-rich. **Warning:** the poetry stops: short, clear, hard. **Victory:** like the end of a good poem. **Defeat:** melancholy without self-pity.
- **Sound:** close, dry. No radio, no echo.
- **Two examples:** "Harbour Control. Good morning, Commander. The sea has been asking for you." / "The sea returns in ten seconds! Tanks, to high ground!"
- **Avoid:** an Arabic accent (it is a different one), a film villain, holy words.

```
a_iran_welcome0.ogg | Harbour Control. Good morning, Commander. The sea has been asking for you.
a_iran_flood_soon0.ogg | The sea returns in ten seconds! Tanks, to high ground!
a_iran_ebb_soon0.ogg | The sea leaves in ten seconds! Ships, to deep water!
a_iran_flood0.ogg | High water. The whole sea is a road for the fleet.
a_iran_ebb0.ogg | Low water. The sea has lifted its curtain. Tanks may enter.
a_iran_vent_taken0.ogg | Vent secured.
a_iran_vent_taken1.ogg | That vent is ours.
a_iran_vent_taken2.ogg | New vent on the line. Good work.
a_iran_vent_lost0.ogg | We have lost a vent!
a_iran_vent_lost1.ogg | The enemy has taken our vent!
a_iran_vent_lost2.ogg | Vent gone dark. Take it back!
a_iran_attacked0.ogg | Somebody is shooting at us!
a_iran_attacked1.ogg | Trouble off your screen, Commander!
a_iran_attacked2.ogg | Your crews are taking hits!
a_iran_capturing0.ogg | Enemy engineers are inside our building!
a_iran_captured0.ogg | The building is ours. It has chosen well.
a_iran_building_lost0.ogg | We have lost a building!
a_iran_air_raid0.ogg | Enemy aircraft! Look up, everybody!
a_iran_arrived0.ogg | New crews. The night was long without them.
a_iran_arrived1.ogg | New vehicles have landed.
a_iran_tank_drowned0.ogg | The sea has taken a tank!
a_iran_tank_drowned1.ogg | A tank sleeps under water. We should have woken it.
a_iran_unit_lost0.ogg | We have lost one of ours.
a_iran_unit_lost1.ogg | One crew down, Commander.
a_iran_winning0.ogg | We are nearly there, Commander. Hold those vents!
a_iran_losing0.ogg | The enemy is close to winning! Take their vents, now!
a_iran_victory0.ogg | Victory! Remember this morning. The tide is ours!
a_iran_defeat0.ogg | Defeat. The page turns. The sea keeps the rest.
a_iran_power_built0.ogg | Our strategic weapon stands. The countdown is running.
a_iran_enemy_power0.ogg | Warning. The enemy has built a strategic weapon.
a_iran_power_ready0.ogg | Strategic weapon ready. The decision is yours, Commander.
a_iran_enemy_ready0.ogg | Warning. The enemy can strike at any moment.
a_iran_strike_soon0.ogg | One minute until the enemy can strike.
a_iran_launched0.ogg | Launch confirmed. There is no calling it back.
a_iran_strike0.ogg | Strike incoming! Clear the marked area!
a_iran_hacked0.ogg | Somebody is inside our computers!
a_iran_submarine0.ogg | Something is moving under the water!
a_iran_promoted0.ogg | One of our crews has earned a stripe.
a_iran_base_attacked0.ogg | Our base is under attack!
a_iran_base_attacked1.ogg | They are at our gates, Commander!
a_iran_hq_danger0.ogg | Headquarters is badly hit. Protect it!
a_iran_ready0.ogg | Building complete. Choose a place.
a_iran_ready1.ogg | It is finished. Where shall it stand?
a_iran_no_money0.ogg | We are out of brine-fire. The work has stopped.
a_iran_low_power0.ogg | Not enough power. Everything runs at half speed.
a_iran_power_back0.ogg | Full power again.
a_iran_vent_found0.ogg | New vent on the chart.
a_iran_vent_threat0.ogg | The enemy is standing at our vent!
a_iran_tide_risk0.ogg | Vehicles on the sand, and the sea is coming. Pull them back!
a_iran_ship_risk0.ogg | Our ships will run aground. Move them now!
a_iran_sea_stopped0.ogg | The sea has stopped one of our buildings.
a_iran_bridge_down0.ogg | A bridge has fallen.
a_iran_bridge_up0.ogg | The bridge carries again.
a_iran_strike_stopped0.ogg | The strike is stopped. Everybody breathe.
a_iran_our_strike_stopped0.ogg | Our strike was stopped before it could hit.
a_iran_special_ready0.ogg | Our special crew is ready.
a_iran_start_search0.ogg | Send units out. Find the vents and the enemy.
a_iran_start_vents0.ogg | Take the vents while the sea is out.
a_iran_still_sea0.ogg | The sea stands still today.
a_iran_build_start0.ogg | Construction has started.
a_iran_build_start1.ogg | The builders are at work.
a_iran_built0.ogg | The new building stands.
a_iran_built1.ogg | Building in place, Commander.
a_iran_job_cancelled0.ogg | Order cancelled. The brine-fire comes back.
a_iran_sold0.ogg | Building sold.
a_iran_repair_start0.ogg | Repairs have started.
a_iran_no_damage0.ogg | There is nothing to repair here.
a_iran_bad_place0.ogg | We cannot build there.
a_iran_bad_place1.ogg | That ground will not do. Try another place.
a_iran_place_blocked0.ogg | Something is in the way. Find another place.
a_iran_place_far0.ogg | That is too far from our base.
a_iran_place_vent0.ogg | This one needs a vent that we hold.
a_iran_place_water0.ogg | This one needs deep water.
a_iran_place_legs0.ogg | It needs sea legs there.
a_iran_needs_building0.ogg | We need another building first.
a_iran_queue_full0.ogg | The queue is full.
a_iran_only_one0.ogg | We can have only one of those.
a_iran_map_full0.ogg | There is no room for more units.
a_iran_no_pad0.ogg | There is no free place for more aircraft.
a_iran_waits_ebb0.ogg | The new vehicles are waiting for low water.
a_iran_command_lost0.ogg | Our command structure is lost! Without it, we cannot build.
a_iran_building_back0.ogg | Our building works again.
a_iran_unit_order0.ogg | New unit on order.
a_iran_arrived_ship0.ogg | A new ship has joined the fleet.
a_iran_arrived_air0.ogg | New aircraft, ready to fly.
a_iran_ship_lost0.ogg | We have lost a ship.
a_iran_air_lost0.ogg | We have lost an aircraft.
a_iran_ship_aground0.ogg | One of our ships has run aground!
a_iran_ice_risk0.ogg | The ice is about to break. Pull the vehicles back!
a_iran_ice_ship_risk0.ogg | The sea is freezing. Move our ships now!
a_iran_ice_broken0.ogg | The ice has taken a tank!
a_iran_hack_over0.ogg | Our computers are ours again.
a_iran_vent_lost_unknown0.ogg | The enemy holds a vent that we have not found yet.
a_iran_no_weapon0.ogg | We have no strategic weapon.
a_iran_power_wait0.ogg | The strategic weapon is not ready yet.
a_iran_power_held0.ogg | The countdown has stopped.
a_iran_choose_target0.ogg | Choose a target.
a_iran_bad_target0.ogg | We cannot strike there.
a_iran_own_risk0.ogg | Careful! Our own crews are in the target area.
a_iran_strike_hit0.ogg | Our strike has hit.
a_iran_strike_over0.ogg | The strike is over. Count your crews.
a_iran_paused0.ogg | The battle stands still.
a_iran_go0.ogg | Go!
a_iran_planning0.ogg | Planning. Give your orders.
a_iran_planning_go0.ogg | All orders start now!
```
