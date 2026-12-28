# The sea and the sky

Everything here is for the eye. The rules, the fingerprint and the saves know nothing of it. What looks dry is dry for the rules, and what looks deep is deep.

## What one sees

- **Swell.** Waves come from the open sea, get slower in shallow water, turn towards the beach, run around islands and die in lagoons. Over shallow ground they break in lines, with a trail of foam behind them.
- **The edge of the sea.** Each wave sends a tongue of water up the beach that slides back and leaves foam. It is a film of at most 26 cm above the level of the rules.
- **Low water.** The sand is dark and dries in patches. Only what lies low shines: hollows, rills and pools mirror the sky, and ridges are dull, so that units stay the first thing one sees. When the sea comes back it fills the rills first. A broken line of weed and shells marks the last high water.
- **Cliffs, rocks and forts.** Spray flies up at the moment when a crest arrives.
- **Things in the water.** Tanks, walkers and soldiers have rings around them when they stand and a small bow wave when they move. Ships keep the bow waves of `Sailing.cs`.
- **Storm.** Rows of crests break far out, dark valleys lie between them, the wind tears shreds of foam off, and lightning far away shines in the sea and on wet ground.
- **Sky.** Shadows of clouds go slowly over land, sea, trees and units (units get 60% of it, so that the colours of the sides stay clear). Sea and wet sand mirror the sky and the clouds. The sun glitters by day, the moon lays a path of light by night, and lamps lie drawn out on wet ground and water.
- **Morning and evening.** A match by day begins with a low warm sun and thin mist on the sea. After three minutes the mist is gone, after six it is a usual day. After 24 minutes the light slowly turns to evening. The rules call all of it day. A match with a dusk, a night or changing hours keeps the light it had.
- **Gulls** rest near the water, take a turn now and then, and fly up when a gun fires near. Only shots that the player may see frighten them, so they give nothing away.

## Where it is

| File | What |
| --- | --- |
| `game/SeaField.cs` | Works out the swell, the rills and pools and the steep shores of a map from its heights. Less than a second in the background while a map loads; a second match on the map does not need it again |
| `game/sea.gdshaderinc` | What sea, ground and spray share: swell, tongues, the mirror of the sky |
| `game/cloud_shade.gdshaderinc` | The shadows of clouds |
| `game/water.gdshader`, `ground.gdshader` | The sea, and the wet ground |
| `game/Terrain.Sea.cs` | Gives the shaders the time, the sky, the sun and the clouds; the morning |
| `game/SeaLife.cs`, `surf.gdshader`, `wade.gdshader`, `gull.gdshader` | Spray, who wades, gulls |
| `game/Battle.Sea.cs` | Who wades |
| `game/SelfTest.Sea.cs` | The part `sea` of the self-test |

`godot --headless --path game -- --sea-field=FOLDER --map=coral` saves what `SeaField` knows as pictures. A new map needs nothing: all of it comes from its heights.

## Decided

- The waves do not lift the surface. From the height of the camera nobody sees 30 cm, and it would cost many triangles. Light, colour and foam show them.
- No bolts of lightning far away: they would look like the lightning strike, which is a weapon. One sees their light in the sea.
- Wet and dry sand change in large, calm areas with a soft edge. Many small patches with a hard edge look like camouflage and hide the units.
- A low field is no pool, or it would look like a lake while tanks can drive on it again: only hollows of less than about 40 cm keep water.
- With the setting Water on Simple there are no rills, no lace, no clouds in the mirror and no shadows of clouds. The swell, the breakers and the tongues stay, because they need only two looks.

- When the sea falls, a crest needs longer to the beach. Taken as it is, the waves would stand still or run backwards on wide reefs. So the time between two heights of the sea differs only by the shape of the crests: `SeaField.KeepTime`.
- The sun of the morning moves in steps of two seconds, because Godot works out the light of the sky again whenever it moves.

## What it costs

See "The sea and the sky" in [speed.md](speed.md#the-sea-and-the-sky).
