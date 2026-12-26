# Prompt 5: thirty more lines for the narrators of Tidebreak Wars

Players can now earn money with gold that trucks fetch and with oil refineries, and a vehicle can become a new base. The narrators say nothing about it yet. Please make **3 more lines for each of the 10 countries: 30 files.**

- **The voices are the ones you already made.** Role, voice, character and accent of each country stand in `Narrator-Voice-Prompt.md`. Use the finished files of that country as the reference: the new lines must sound like the same person on the same day.
- **All rules of that file hold:** exactly these words, dry and clean, OGG Vorbis, mono, 44,100 Hz, -16 LUFS, true peak below -1 dB, shorter than 5 s, 0.03 s of silence before and 0.1 s after.
- **Check as before:** turn each file back into text and compare it. Listen to it directly after `base_attacked0` and `victory0` of the same country.

| End of the name | What happens in the game | Mood |
|---|---|---|
| `truck_hit0` | A gold truck of the player is shot at and drives home by itself. It can happen often, so it is short and quiet | a little worried, not an alarm |
| `base_unfolded0` | A base vehicle has unfolded: the player has one more base | content |
| `oil_burns0` | An oil refinery of the player has fallen, and the fire hurts what stands beside it | serious |

No line says a number, a place or a name.

## The lines

```
a_egypt_truck_hit0.ogg | They shoot at our gold! The truck runs home.
a_egypt_base_unfolded0.ogg | A new house for all of us! We build here now, my captains.
a_egypt_oil_burns0.ogg | The oil burns! Keep everybody away from it!
a_usa_truck_hit0.ogg | Truck under fire. It is heading home.
a_usa_base_unfolded0.ogg | New base is up. We can build here.
a_usa_oil_burns0.ogg | We lost a refinery. Stay clear of that fire.
a_france_truck_hit0.ogg | Somebody is rude to our truck. It goes home.
a_france_base_unfolded0.ogg | A second address. I like the view.
a_france_oil_burns0.ogg | The refinery burns. Please, nobody stands beside it.
a_germany_truck_hit0.ogg | A truck is under fire. It returns to the refinery.
a_germany_base_unfolded0.ogg | The new base stands. Construction can begin.
a_germany_oil_burns0.ogg | The refinery is lost, and it burns. Keep your distance.
a_pakistan_truck_hit0.ogg | Our truck is being shot at. It is coming home.
a_pakistan_base_unfolded0.ogg | We have a new home. Let us build it well.
a_pakistan_oil_burns0.ogg | The oil is burning. Move away from it, all of you.
a_ukraine_truck_hit0.ogg | Hey, that is our gold! The truck is coming back!
a_ukraine_base_unfolded0.ogg | New base, new neighbours! Let us build!
a_ukraine_oil_burns0.ogg | The refinery is burning! Get away from there!
a_russia_truck_hit0.ogg | They bother our driver. He comes home for tea.
a_russia_base_unfolded0.ogg | The house has arrived. Now it needs walls.
a_russia_oil_burns0.ogg | The oil burns. It is warm, but do not stand there.
a_china_truck_hit0.ogg | They reach for our gold. The truck withdraws.
a_china_base_unfolded0.ogg | A new stone lies on the board. We build around it.
a_china_oil_burns0.ogg | The refinery has fallen. Its fire takes its neighbours too.
a_north-korea_truck_hit0.ogg | A truck reports fire, Commander. It returns.
a_north-korea_base_unfolded0.ogg | The new base is on the map. I have marked it in red.
a_north-korea_oil_burns0.ogg | The refinery is burning, Commander. The posts beside it must move.
a_iran_truck_hit0.ogg | The gold is hunted. It hurries home.
a_iran_base_unfolded0.ogg | A new page is open. We may write on it.
a_iran_oil_burns0.ogg | The oil sings in the fire. Do not go near to listen.
```

## The zip

`tidebreak-sounds-9-narrators-economy.zip`, with the same four things inside as before: `sounds/`, `list.csv`, `SHA256SUMS.txt`, `notes.txt`.

## Putting them into the game

Copy the 30 files into `game/sounds`, run `godot --headless --path game --import` once, and commit them together with their `.import` files. Take the three names out of `later` in `tests/Rules.Tests/NarratorTests.cs`. No other code has to be changed: the game looks for these names. Until they are there it only shows the news.
