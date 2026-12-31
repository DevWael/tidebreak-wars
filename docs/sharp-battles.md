# Sharp battles

Twelve small battles of three to eight minutes. Each has one situation, a fixed army, one aim, and a trick that one finds by playing. All are open from the start. They stand on the missions page, beside the campaigns.

![The page, for somebody who has won nothing yet](../design/shots/sharp-new.jpg)

## The twelve, from easy to hard

| | Battle | Where and when | In one sentence | The trick |
| --- | --- | --- | --- | --- |
| 1 | Six Trucks (`bait`) | Bay of the Mount, day | Six trucks are on the sand, the raiders are faster, and the sea is coming for everybody. | Hovercraft wave from the water. The raiders wait for them on the last sand until it is gone |
| 2 | Give and Take (`mortars`) | Storm Coast, rain | Hold a fort for four minutes, while a big mortar takes it apart. | Engineers go out and take both mortars: now they fire for you |
| 3 | Low Water (`reef`) | Coral Isles, day | Five frigates, and you have two old ships with flat bottoms. | Settle on the reef and let the sea go: on the ground the old ships are forts |
| 4 | The Last Bridge (`bridge`) | Nile Delta, dusk | Thirteen tanks want to cross the river, and you have four guns. | Shoot at the bridge and not at the tanks, when it is full |
| 5 | The Quiet Wood (`wood`) | Strait of Malacca, fog | Six trucks drive through a wood in which some trees are not trees. | Do nothing until the trucks are in the middle |
| 6 | Heavy Luggage (`lift`) | Amber Estuary, day | Eight long guns shell your camp, and your two aircraft have no bombs. | Lift the guns and let them go over the water |
| 7 | Slow Airships (`airships`) | Wadden Sea, day | Three slow airships have to pass nine flak guns. | Wait for high water: guns that stand in the sea do not shoot |
| 8 | A Road of Ice (`ice`) | White Sea, snow | Your tanks stand on a rock in the sea, and warships are on their way. | The icebreaker makes a road where the sea is |
| 9 | Twelve Soldiers (`soldiers`) | Northern Fjords, night | A walking furnace goes to the town, and twelve soldiers are in its way. | An old lighthouse sleeps beside the road. Wake it |
| 10 | No Noise (`quiet`) | Ember Island, night | Take a harbour and let nobody hear a shot. | Hackers switch off three power plants one after the other. The guns are dark, and the engineers walk in |
| 11 | Under the Wall (`wall`) | Salt Coast, sandstorm | A fortress with four guns, and six teams who like to dig. | Dig under the wall and come up inside |
| 12 | Twenty to One (`twenty`) | Great Delta, night | Twenty vehicles come down one road, and you have two engineers, four tanks and money for mines. | Mines across the road, and closed again after each wave |

## How they work

- **Before:** a picture, the place on a small map, one line of a commander, the aim as a sign with a number, and what the other two stars are for. Nothing else.
- **It stands still until your first order.** The goal and the stars are there after two ticks. So there is time to look, and none is lost.
- **Three stars:** done; done with little loss; and one that is only reached with a trick: the one of the table, or a better one. It says what was reached and never how, so nothing on the screen gives the trick away. During the battle they stand below the goal with what they count now. A star that is won stays, also when the next ones come in another try.
- **One key begins it anew:** `R`, in the battle and on the result. It is the key of the defences, which these battles do not have; whoever gave that another key uses that one.
- **Two pictures.** The page shows the situation. Whoever has won the third star sees the moment of the trick there from then on.
- **No level, no cards, no vents.** The same battle for everybody, with the same chance every time.

![At the beginning](../design/shots/sharp-battle.jpg)

![The end](../design/shots/sharp-won.jpg)

## What was decided, and why

| Question | Answer | Why |
| --- | --- | --- |
| Why does the time wait for the first order? | The pilot of the tests won everything when it began in the first second, and lost its trucks when it began two seconds late | Nobody may lose because he looks |
| And who is slow after that? | Every trick has to win three stars, and the obvious way has to win one, also when it begins 5 and 8 seconds late | A trick that needs luck is no trick |
| What is the third star for? | What was reached: no raider is left, nobody in the fort, 9 gone in a minute | At first it was "the sea takes 4" or "12 on mines". That told the trick, and a better one would not have counted |
| Why no loading screen on `R`? | The ground, the models and the sounds are still there. Only the match and its world are made again, and what the last try left is thrown away | A second is short enough to try something silly |
| Why is nothing saved on `R`, and no replay kept? | Who presses it wants to be rid of it | Twenty tries would push out every replay of a real match |
| Which stars does the end show? | Those of this try in gold, and only the edge of one from before | Else a lost battle would show three gold stars |
| Are the stars kept one by one? | Yes, each stays once it is won | A careful try and a clever try are both worth something |
| Does the sea have another speed here? | No, each file says its own | The trick is often the hour of the sea |
| Why did number 3 change? | It was "lure them over the reef". Computers never go over ground that will soon be dry, so the ships would not come | Now your own ships use the reef |
| Why does it end at once when it is decided? | There is no story to tell afterwards | The next try is what one wants |

## What was measured

Medium for everybody, there is no other. Time until the end, with the pilot of the tests (`dotnet run -c Release --project src/SpeedTest -- sharp`, words: ids, `Trick`, `Plain`, `Nothing`, `sea=Slow`, `late=5`, `story`, `trace=5`).

| Battle | With the trick: three stars | The obvious way: one star | Nothing: lost |
| --- | --- | --- | --- |
| 1 Six Trucks | 3:34 | 3:53 | 1:01 |
| 2 Give and Take | 4:00 | 4:00 | 1:55 |
| 3 Low Water | 3:01 | 1:10 | 5:40 |
| 4 The Last Bridge | 3:20 | 3:20 | 1:45 |
| 5 The Quiet Wood | 2:54 | 3:02 | 3:02 |
| 6 Heavy Luggage | 2:59 | 3:01 | 3:21 |
| 7 Slow Airships | 3:15 | 2:18 | 5:20 |
| 8 A Road of Ice | 2:56 | 5:26 | 6:35 |
| 9 Twelve Soldiers | 2:53 | 3:35 | 3:01 |
| 10 No Noise | 2:55 | 4:06 | 6:00 |
| 11 Under the Wall | 3:35 | 4:29 | 5:30 |
| 12 Twenty to One | 3:57 | 3:55 | 3:59 |

**Changed on December 31, 2026,** because the countries have other numbers since 0.28. Number 4: the tanks have a little more health, the first line of the player a little less, and it is lost when three tanks are in the town and no longer at two. With two it tipped between two lost and all lost for one percent of health. Number 5: the trucks have 44% of their health and no longer 50%. Number 8: the ships shoot for 35 seconds and no longer 45, and the battle waits 16 seconds for the last tanks and no longer 12.

A person needs some minutes more, because he tries things. Those with a sea of the normal speed (1, 3, 4, 7 to 11) end in the same way at the other two speeds, only later: up to 17:40.

**Beginning anew** takes 0.4 to 0.6 s on the Bay of the Mount and 1.0 to 1.2 s on the Coral Isles, one of the largest maps, until the first picture. That was measured without a window on a computer with four processors; the graphics card is not in it. The memory stays the same after the second try.

## The code

| | |
| --- | --- |
| `data/sharp/*.json` | The battles. Written like a mission ([missions.md](missions.md)), with `seaFrom`, `look`, `aim` and `stars` |
| `src/Rules/MissionStars.cs` | What can be counted, and which stars are met |
| `src/Rules/SharpPilot*.cs` | Plays each battle in three ways, for tests and pictures |
| `game/MissionScreen.Sharp.cs`, `SharpStars.cs` | The page, and the stars on it, in the battle and at the end |
| `game/Main.Missions.cs` (`Retry`), `Battle.AwaitFirstOrder` | One key begins anew, and the time waits |
| `game/Campaign.cs` | Which stars are won: `user://missions.cfg` |
| `tests/Rules.Tests/SharpTests.cs`, `game/SelfTest.Sharp.cs` | `PARTS=sharp tools/selftest.sh` |
| `tools/menu_art.sh FOLDER sharp` | The pictures: twelve situations, twelve tricks |

## Not proven

- No person has played them. Whether somebody finds the tricks, and in which order, is a guess.
- 9: the obvious way (rockets for one leg, from the shore) is hard, and only just wins.
- 10: whether shooting from afar wins two stars was not tried.
- 12: who does nothing stops 15 of the 16 that are needed. A small change of the balance can turn that into a win; the test then says so.
- The lines of the commanders are text: nobody has spoken them. They stand in `tools/sounds/voices/later/missions.md`.
