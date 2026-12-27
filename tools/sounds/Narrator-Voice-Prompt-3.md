# Prompt 3: twenty more lines for the narrators of Tidebreak Wars

**Cancelled on December 27, 2026: do not record these.** The owner found that the game talks too much ([docs/wording.md](../../docs/wording.md)). The file stays as a record.

The large maps now have neutral places that soldiers take: oil rigs, a lighthouse, a field hospital, a radio mast, forts and a fortress. The game plays a sound when the player takes or loses one, and nobody says it yet. Please make **2 more lines for each of the 10 countries: 20 files.**

- **The voices are the ones you already made.** Role, voice, character and accent of each country stand in `Narrator-Voice-Prompt.md`. Use the finished files of that country as the reference: the new lines must sound like the same person on the same day.
- **All rules of that file hold:** exactly these words, dry and clean, OGG Vorbis, mono, 44,100 Hz, -16 LUFS, true peak below -1 dB, shorter than 5 s, 0.03 s of silence before and 0.1 s after.
- **Check as before:** turn each file back into text and compare it. Listen to it directly after `vent_taken0` and `vent_lost0` of the same country.

| End of the name | What happens in the game | Mood |
|---|---|---|
| `place_taken0` | Our soldiers have taken a neutral or an enemy place | pleased, short |
| `place_lost0` | The enemy has taken a place from us. It can be won back | alert, not in despair |

The kind of the place is not spoken, because the same line is used for all of them.

## The lines

```
a_egypt_place_taken0.ogg | A new place for the family. Make some tea there.
a_egypt_place_lost0.ogg | They took a place from us. Do not let them get comfortable.
a_usa_place_taken0.ogg | That place is ours. Hold on to it.
a_usa_place_lost0.ogg | We lost a place out there. Go get it back.
a_france_place_taken0.ogg | The place is ours. A very good address.
a_france_place_lost0.ogg | They have taken one of our places. How rude.
a_germany_place_taken0.ogg | The place is ours. It is on the list now.
a_germany_place_lost0.ogg | A place is lost. I do not like gaps in the list.
a_pakistan_place_taken0.ogg | The place is ours. Very neatly done.
a_pakistan_place_lost0.ogg | We have lost a place. Kindly bring it back.
a_ukraine_place_taken0.ogg | The place is ours! Now we keep it!
a_ukraine_place_lost0.ogg | They took our place! We take it back!
a_russia_place_taken0.ogg | The place is ours. Somebody put the kettle on.
a_russia_place_lost0.ogg | They have our place now. And our kettle.
a_china_place_taken0.ogg | The place is ours. One more stone on the board.
a_china_place_lost0.ogg | We have lost a place. A stone can be won back.
a_north-korea_place_taken0.ogg | The place is ours. The map is correct again.
a_north-korea_place_lost0.ogg | A place is lost. I will not print that map.
a_iran_place_taken0.ogg | The place is ours. A good line in our story.
a_iran_place_lost0.ogg | A place is lost. This verse is not finished.
```

## The zip

`tidebreak-sounds-7-narrators-places.zip`, with the same four things inside as before: `sounds/`, `list.csv`, `SHA256SUMS.txt`, `notes.txt`.

## Putting them into the game

Copy the 20 files into `game/sounds`, run `godot --headless --path game --import` once, and commit them together with their `.import` files. No rule has to be changed: the game looks for these names, and until they are there it only plays the sound. Then take the two names out of `later` in `game/SelfTest.Narrator.cs`.
