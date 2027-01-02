# Ten countries, seen at one glance

What was wanted stands in [next/ten-countries.md](next/ten-countries.md).

## The choice

Before: ten flags, and three lines about one of them.

![Before](../design/shots/ten-countries-before.jpg)

Now a press on the own band opens a wide panel, on the usual page, on the short page of a new player and at the table with friends:

![Now](../design/shots/ten-countries-now.jpg)

- **Ten flags,** each with its name, one of its own units and the sign of what it is best at. So all ten can be compared without a press.
- **The army large,** in the land and light that suit it. The mouse on a flag is enough to see another one.
- **Two advantages** at most, each with its sign.
- **Everything that only this country has,** as pictures: its unit, warrior, vehicle, aircraft, ship, defence and big weapon. The weapon is away when the match has none.

![The ten armies](../design/shots/ten-countries-armies.jpg)

The pictures come from the game itself (`tools/country_art.py`, 1.4 MB together) and are loaded beside the page when it opens, the own one first. `game/CountryHall.cs` draws them, `game/Nations.cs` knows sign and advantages.

**Asked:** a fresh reader who knew nothing got both pages and ten questions, "which one would you take if you like ships?" and so on for aircraft, long guns, tanks, defence, speed, bombs, soldiers, crossing water and drones. Before: 0 of 10, always "cannot tell". Now: 10 of 10, least sure with Iran. It was one reader, a program and not a person, and without the names, which came afterwards. It gave the pages 38 and 73 points. What it still named: the map is hidden while a start place is chosen in this panel, the seven pictures do not say what each thing does, and no weakness is shown.

**Decided:** "Strong at" and "Weak at" are gone. They were words that had to be read and believed, and no number stood behind them.

## Advantages one can feel

A number below 5% is only there for the balance and is not shown, neither here nor on the loading page nor in the battle. **No number of the rules was changed**, so matches and balance are as before.

| Country | Shown |
| --- | --- |
| United States | Aircraft cost 5% less |
| France | Gun Truck shoots 103 m far (its 3% more reach is not shown) |
| Germany | Vehicles repair themselves |
| Pakistan | Markhor stops missiles nearby (its 1% more from extractors is not shown) |
| Ukraine | Light vehicles are 11% faster |
| Russia | Tanks do 7% more damage |
| China | Factories make units 10% faster (its 3% lower prices are not shown) |
| Egypt | Tanks wade at full speed, sea legs cost 50% less (its 4% on buildings is not shown) |
| North Korea | Ships and hovercraft are 7% faster |
| Iran | Drone Truck sends 4 drones at once (its 2% on hovercraft is not shown) |

So most countries have one number and not two or three. More needs new numbers together with the thread `balance`. Worth a try there: France 5% more reach, Pakistan 5% more from extractors, Iran 5% cheaper hovercraft, each with something taken away elsewhere.

**Tried for 0.27 and put off to 0.28.** The rules know five more advantages (`Bonus` in `src/Rules/Country.cs`: `defences`, `defence_taken`, `light_price`, `infantry`, `drones`), the cards can say them in all languages, and no country has one yet. A set for all ten was counted in the usual match on Hard, old against new numbers on fresh seeds:

- **Small maps, 60 matches for each country:** no fairer. The mean distance from 50% was 10.2 with the old numbers and 10.1 with the new ones. Only Pakistan came up, 40 to 50 (33 to 40 on other seeds), with defences for 10% less and buildings for 3% less.
- **Big maps, 40 matches for each country, seeds 120000 to 120049:** no worse. The mean distance from 50% was 5.3 with the old numbers and 5.7 with the new ones, which is chance. Russia was the only one outside 40 to 60: 40 before, 36 with the set.
- **Ukraine wins 72 to 87% on the small maps, and not by her bonus:** with none in speed or price she still won 80% of 30. Wind Rider, Wagon Fort and Steppe Raider carry her together, all without technology. Two of them dearer by a fifth, or one front instead of two for her computer: no effect. Without all three 60% of 10. That is for `units.csv`.
- **Counts of before 21:00 UTC on December 30 say nothing about the usual match:** they had the normal sea or began at low water. The first line of `armies` must say "The usual match".
- **40 matches for each country decide nothing.** China stood at 42% in one count and at 70% in another, with other seeds and another start.

So the set gives each country a second advantage and leaves the balance as it is, on both kinds of maps. 0.28 can start from it:

```
usa,nato,aircraft=95 sight=108
france,nato,reach=105
germany,nato,field_repair=20 repair=125
pakistan,nato,defences=90 buildings=97
ukraine,nato,light_pace=108 sight=106 vents=103
russia,soviet,heavy_damage=106 defence_taken=90 buildings=101
china,soviet,factories=106 units=95 vents=98
egypt,soviet,wading=1 legs=50 buildings=99
north-korea,soviet,boat_pace=107 infantry=90 buildings=96
iran,soviet,boat_price=92 drones=85 buildings=97
```

**0.28: one against one.** Each country has its second advantage now, and what made single countries too strong or too weak was changed in `units.csv`, `weapons.csv` and `characters.csv`. The rows of the countries above have changed since; `data/game/countries.csv` counts. The results stand in [countries.md](countries.md).

- **Ukraine:** her Wagon Fort costs more and does less damage, her Wind Rider breaks more easily. They are still the first that one meets from her, but they no longer win the match alone: 85% on the small maps on Hard became 44%. On Hard her computer likes long guns more, and its large attack lets the first low water pass; its raids do not wait.
- **United States:** Longhorn and Exo Ranger are tougher, aircraft cost 8% less.
- **Russia:** Black Ice and Icebreaker are dearer. They destroyed far more than they cost.
- **Pakistan:** on Medium her computer attacks earlier. It gathered a very large army and never came to use it.
- **North Korea:** on Hard her computer likes light vehicles a little more, so more Sea Tigers.
- **China:** no change. She seemed too strong only while the match tool put the two as far apart as possible.
- **What made no difference:** when North Korea attacks and how many ships she builds, how long Ukraine stays at one place, one extractor more for her, earlier technology (that made her much weaker on the big maps).
- **All counts on big maps of before 01:35 UTC on December 31 are void,** also the one above. The first line of `armies` must end with "neighbours".

## Nobody fights himself

- **The usual match and survival:** the own country cannot be chosen for a computer, enemy or friend. Who takes the country of a computer gives it the one he leaves, so nothing has to be chosen again. An old choice that says otherwise counts as chance (`game/MatchChoice.Self.cs`).
- **Rivals:** the own commander stands there as "You" and cannot be pressed. The cup is for the other nine. With another country he is a rival again, and then the cup counts him.
- **Together:** a computer with the country of a person gives way, and chance finds another (`Referee.PartFromPersons`). Two persons may have the same country: they are persons.
- **Conquest, the challenge of the day, missions and sharp battles** never did it: looked through, nothing to change.

![Rivals](../design/shots/ten-countries-rivals.jpg)

**Decided:** in RIVALS nobody else takes over the match of the own commander. Its map and rules are made for that person, and the lines of another one would not fit them.

## In the battle

What a friend at the table would notice. The minutes are measured: six matches for each country on Storm Coast, Medium, computers on both sides (`dotnet run -c Release --project src/SpeedTest -- face 6 Medium map="Storm Coast"`). A person can build other things.

| Country | The one thing | First own thing on the field |
| --- | --- | --- |
| Germany | The Panther, and tanks that drive home and come back whole | at once |
| North Korea | Boats out of the sea | at once |
| Ukraine | Motorcycles, everywhere | minute 2 to 3 |
| Egypt | Sun Chariots that draw a line of fire | minute 3 to 4 |
| Pakistan | Summit Guards on the cliffs, from minute 8 the Markhor | minute 2 to 8 |
| United States | Exo Rangers and the Longhorn | minute 7 to 10 |
| France | The Blade Dancer | minute 7 to 9 |
| China | The giant soldiers of clay | minute 7 to 11, once not in 12 |
| Russia | Frost Walkers, and roads of ice | minute 8 to 11, once not in 12 |
| Iran | The Mirror Tank | minute 8 to 10, once not in 12 |

**So after five minutes five of the ten have nothing of their own on the field:** the United States, France, Russia, China and Iran. Egypt and Russia are told apart then by Egypt's chariots, by the paint and by the colour of the shots, and not by anything that Russia has.

**And the computer leaves the units that the choice shows largest.** In the first 12 minutes of these matches nobody had a Gun Truck, a Furnace, a Carrier Hunter or a Ghost Bomber, and in one of six there was a Drone Truck.

**Built for 0.27: an own look for these five.** No number of the rules changes. Something goes with the units that everybody has, from the first squad on, so that one sees whose army it is before one sees what it builds:

| Country | What goes with its army | With whom |
| --- | --- | --- |
| United States | A robot dog, orange, that trots beside them | One of about four squads |
| France | A blue and golden balloon on a line | One of about four vehicles and ships |
| Russia | Snow that lies on them and sprays low behind them while they drive, in the desert too | Every vehicle and ship |
| China | A paper dragon on a line, red and golden | One of about four squads and ships |
| Iran | A falcon of bronze that circles above them | One of about four vehicles and ships |

![Before and after, from the normal height](../design/shots/ten-countries-companies.jpg)

- They are only a look: they can not be hit, see nothing, are not in the way and are in no save and no replay. Who does not see a unit does not see what goes with it either.
- Own units of the country go without: they say it by themselves. So do units under water and everything that flies.
- One for about four units, and not two close together: 22 m for balloons, 18 for dragons, 9 for the others. With the effects on Low one for eight. Who has it keeps it, and with the dead it goes.
- **In a real battle they all go.** When more than ten units of an army fight, its dogs, balloons, dragons, falcons and snow are gone within a second, and they come back when it was quiet for five. A fresh reader looked at battles of 200 units by day, by night and in rain, with them and without: the sides stayed clear, but he took the snow for smoke, and the balloons over the tanks distracted him most. He found the damaged ones more easily without. Another fresh reader saw the final state at night and in rain: sides 9 and 8 of 10, and nothing of all this was in the way. What is left to disturb was there before: explosions that look like burning tanks, beams and trails, and soldiers whose side one only knows by their place.
- A unit below 60% of its health goes alone and without snow, so that its smoke is seen.
- In an army of more than 16 vehicles less snow lies on each, so that the colour of the side stays free.
- Bars and signs are drawn over everything, so nothing hides them.
- Dogs and falcons grow a little when one looks from high above. The rest has its size.
- With 300 units in six armies it takes 0.1 ms of a picture on this computer without a graphics card.
- `game/Companions.cs` has the shapes, all made in code like the animals of the land, and `game/Battle.Companions.cs` says who gets one. The self-test is in the part `menus`.

**Decided:** the other five get none. They have something of their own by minute five, and ten looks at once would be a circus.
