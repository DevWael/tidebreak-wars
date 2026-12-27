# Prompt 4: thirty more lines for the narrators of Tidebreak Wars

**Cancelled on December 27, 2026: do not record these.** The owner found that the game talks too much ([docs/wording.md](../../docs/wording.md)). The file stays as a record.

The game has a new kind of match, survival: one player against waves of enemies that land, drive and fly at his base, with a break to build after each. The panel on the screen says what comes. The narrators say nothing about it yet. Please make **3 more lines for each of the 10 countries: 30 files.**

- **The voices are the ones you already made.** Role, voice, character and accent of each country stand in `Narrator-Voice-Prompt.md`. Use the finished files of that country as the reference: the new lines must sound like the same person on the same day.
- **All rules of that file hold:** exactly these words, dry and clean, OGG Vorbis, mono, 44,100 Hz, -16 LUFS, true peak below -1 dB, shorter than 5 s, 0.03 s of silence before and 0.1 s after.
- **Check as before:** turn each file back into text and compare it. Listen to it directly after `base_attacked0` and `victory0` of the same country.

| End of the name | What happens in the game | Mood |
|---|---|---|
| `wave_coming0` | The break is over and the next wave starts. This is heard up to twenty times in a match, so it is short and not loud | awake, ready |
| `great_wave0` | Every fifth wave is a great one, and it starts now | serious, but not afraid |
| `goal_reached0` | Twenty waves are beaten: the player has won, and may go on | proud and relieved |

No line says a number other than twenty, and none says from where they come: the same line is used for every wave.

## The lines

```
a_egypt_wave_coming0.ogg | They come again! To your places, my captains!
a_egypt_great_wave0.ogg | This one is the great one. Hold your ground, all of you!
a_egypt_goal_reached0.ogg | Twenty waves, and we still stand! What a day, my captains!
a_usa_wave_coming0.ogg | Next wave inbound. Everybody, eyes on your sector.
a_usa_great_wave0.ogg | Big one coming. This is what we trained for.
a_usa_goal_reached0.ogg | That was wave twenty. The base is ours, and it stays ours.
a_france_wave_coming0.ogg | The next act begins. Everybody on stage.
a_france_great_wave0.ogg | Now comes the great scene. Do not miss it.
a_france_goal_reached0.ogg | Twenty waves, and the curtain falls for them. Bravo.
a_germany_wave_coming0.ogg | The next wave is here. It is on time.
a_germany_great_wave0.ogg | This wave is larger than planned. We stay with the plan.
a_germany_goal_reached0.ogg | Twenty waves are done. Everything is in order. Well done.
a_pakistan_wave_coming0.ogg | The next wave is on its way. Stay together, everybody.
a_pakistan_great_wave0.ogg | A very large wave is coming. Take care of each other.
a_pakistan_goal_reached0.ogg | Twenty waves, and we are all still here. I am proud of you.
a_ukraine_wave_coming0.ogg | Here they come again! Ready, Commander!
a_ukraine_great_wave0.ogg | That is a huge one! Good, then we cannot miss!
a_ukraine_goal_reached0.ogg | Twenty waves! Twenty! Did you see that, Commander?
a_russia_wave_coming0.ogg | Guests again. Put the kettle away.
a_russia_great_wave0.ogg | This time they have brought the whole family.
a_russia_goal_reached0.ogg | Twenty waves. Now we can drink the tea. It is still warm.
a_china_wave_coming0.ogg | The next wave has made its move. We answer.
a_china_great_wave0.ogg | This is their strongest move. Stay calm.
a_china_goal_reached0.ogg | Twenty waves have broken on our wall. The wall stands.
a_north-korea_wave_coming0.ogg | The next wave is on the map, Commander. All posts are ready.
a_north-korea_great_wave0.ogg | The largest wave so far. I have sharpened all pencils.
a_north-korea_goal_reached0.ogg | Twenty waves are crossed out. The report will be short: we won.
a_iran_wave_coming0.ogg | The sea writes its next line. We are ready to read it.
a_iran_great_wave0.ogg | Now comes the longest verse. Hold your breath.
a_iran_goal_reached0.ogg | Twenty waves have come and gone. The shore remembers who stood here.
```

## The zip

`tidebreak-sounds-8-narrators-survival.zip`, with the same four things inside as before: `sounds/`, `list.csv`, `SHA256SUMS.txt`, `notes.txt`.

## Putting them into the game

Copy the 30 files into `game/sounds`, run `godot --headless --path game --import` once, and commit them together with their `.import` files. Take the three names out of `later` in `tests/Rules.Tests/NarratorTests.cs`. No other code has to be changed: the game looks for these names. Until they are there it only plays a sound, and `victory0` when the goal is reached.
