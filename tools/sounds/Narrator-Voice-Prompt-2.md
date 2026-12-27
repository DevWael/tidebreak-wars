# Prompt 2: twenty more lines for the narrators of Tidebreak Wars

**Cancelled on December 27, 2026: do not record these.** The owner found that the game talks too much ([docs/wording.md](../../docs/wording.md)). The file stays as a record.

The ten narrators of `Narrator-Voice-Prompt.md` are finished. The game can now tell the player that a whole side is out of the battle while others fight on, and nobody says it yet. Please make **2 more lines for each of the 10 countries: 20 files.**

- **The voices are the ones you already made.** Role, voice, character and accent of each country stand in `Narrator-Voice-Prompt.md`. Use the finished files of that country as the reference: the new lines must sound like the same person on the same day.
- **All rules of that file hold:** exactly these words, dry and clean, OGG Vorbis, mono, 44,100 Hz, -16 LUFS, true peak below -1 dB, shorter than 5 s, 0.03 s of silence before and 0.1 s after.
- **Check as before:** turn each file back into text and compare it. Listen to it directly after `victory0` and `building_lost0` of the same country.

| End of the name | What happens in the game | Mood |
|---|---|---|
| `enemy_out0` | One of several enemies has lost everything. The battle goes on | pleased, but still at work |
| `ally_out0` | A friend who fights beside us has lost everything. We fight on | serious, warm, no despair |

Names of countries are not spoken, because the same line is used for every enemy and every ally.

## The lines

```
a_egypt_enemy_out0.ogg | One enemy has gone home. Stay awake, my captains!
a_egypt_ally_out0.ogg | Our friends are out of the battle. We carry on for them.
a_usa_enemy_out0.ogg | One enemy is out of the fight. Do not unpack yet.
a_usa_ally_out0.ogg | We have lost an ally. They fought well. Our watch now.
a_france_enemy_out0.ogg | One enemy leaves the stage. The play goes on.
a_france_ally_out0.ogg | Our ally is defeated. We continue, for both of us.
a_germany_enemy_out0.ogg | One enemy is defeated. I have crossed it off the list.
a_germany_ally_out0.ogg | Our ally is out. We take over the shift.
a_pakistan_enemy_out0.ogg | One enemy has left the battle. Very well done, everybody.
a_pakistan_ally_out0.ogg | Our ally has fallen. We will not let them down.
a_ukraine_enemy_out0.ogg | One enemy is out! Come on, who is next?
a_ukraine_ally_out0.ogg | Our ally is out! We are still here, Commander!
a_russia_enemy_out0.ogg | One enemy fewer. I had already put away their cup.
a_russia_ally_out0.ogg | Our ally is defeated. Now we do the work of two.
a_china_enemy_out0.ogg | One enemy has left the board. The game is not over.
a_china_ally_out0.ogg | Our ally is defeated. We protect what they protected.
a_north-korea_enemy_out0.ogg | One enemy is defeated. I have corrected the map, Commander.
a_north-korea_ally_out0.ogg | Our ally is out of the battle. We close the gap.
a_iran_enemy_out0.ogg | One enemy's story ends here. Ours does not.
a_iran_ally_out0.ogg | Our ally has fallen silent. We carry their verse on.
```

## The zip

`tidebreak-sounds-6-narrators-more.zip`, with the same four things inside as before: `sounds/`, `list.csv`, `SHA256SUMS.txt`, `notes.txt`.

## Putting them into the game

Copy the 20 files into `game/sounds`, run `godot --headless --path game --import` once, and commit them together with their `.import` files. No code has to be changed: the game looks for these names, and until they are there it only plays the sound.
