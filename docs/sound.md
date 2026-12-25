# The sound of a battle

For builders. The code is in `game/Sounds.cs` (what is played), `game/Mixer.cs` (what gives way), `game/Voices.cs` (speech) and `game/Music.cs`.

## What gives way

Not more than 32 sounds of the map play at once. Speech, music, the sea, the tide siren, the alarm and the great blasts have players of their own and never wait for one of these. The rest has a weight, from the top:

| Weight | What |
|---|---|
| Warning | Alerts, a vent or building taken or lost |
| Own | Answers to your clicks and orders, your promotions |
| Big | Launch and hits of weapons of mass destruction |
| Near | Shots and explosions that are in the picture |
| Far | The same outside of the picture or more than 240 m away |
| Small | Bullets on armour, misses, falling soldiers, welding, sonar |

- **A sound never cuts off one that stands above it.** When there is no room, first a sound goes of which only the quiet end is left (20 dB below its loudest moment, about half of most files), then the one that matters least. One that matters as much stays, unless the new one is 18 dB louder. If nothing may go, the new sound is not played.
- **Many equal ones become one.** Equal sounds at one place in the same picture, or within the gap of that sound, are one sound that is up to 6 dB louder. When three quarters of the room is taken, equal ones within a quarter of a second and a wider circle become one too. Not more than four equal sounds play at one place.
- **What goes fades** in 0.06 s, so it does not click.
- A new sound gets its weight in `Weights` and its loudness in `Level`. The gap in `PlayAt` has to be shorter than the time between two shots of a weapon: the sound test looks at every weapon. Whoever asks in every picture says `again: true`.

A volley is heard shot by shot when it leaves, as it is where it lands. The alarm follows the strikes in the snapshot, so it lasts from the order to the hit, whatever the weapon. It loops from its end back to 6.5 s.

## Measuring without ears

```sh
. /opt/tidebreak/env.sh
$GODOT --headless --path game -- --soundtest [--soundfile=/tmp/battle.wav]
```

It takes about a minute, plays a battle of 300 units with nearly every weapon and two strikes in real time, and listens to what leaves the game: counts by weight, loudness (LUFS), peaks, the time it costs. Then it checks the rules above one by one. `tools/test_all.sh` runs it.

The same battle before and after the change of December 2026:

| | Before | After |
|---|---|---|
| Asked for | 2288 | 2950 |
| Played | 1260 | 1119 |
| Became part of an equal one | 0 | 1069 |
| Not played | 1028 | 762 |
| Cut off while still loud | 664 (53%) | 264 (24%) |
| ... of these by one that matters less | 154 | 0 |
| Big weapons cut off | 8 of 11 | 0 of 72 |
| Loudness, highest peak | -15.4 LUFS, -3.7 dB | -15.5 LUFS, -2.3 dB |
| Time in a picture | 0.036 ms | 0.035 ms |

More is asked for now, because each shot of a volley, the hits of the strikes by their weight and the warnings are counted. Before, every sound that came too soon after an equal one anywhere on the map was thrown away; that is "not played" in the first column.
