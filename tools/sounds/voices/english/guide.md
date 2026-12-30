# How to write a line of the English voices

For whoever writes, judges or repairs. The Arabic voices were made in the same way, and the owner confirmed that they have feeling now. The English ones of today were read without direction. This is the new round.

## What we learnt from the Arabic round, measured

| | English today | Arabic, the ones the owner likes |
|---|---|---|
| How far the pitch moves inside a line | 10.7 half tones | 10.7 |
| How far the lines of one person lie from each other | 2.3 half tones | **3.1** |
| Beats of the voice in a second | 3.4 | **4.4** |

So life is not a bigger melody in each line. It is that **a person changes from line to line**, and that he talks as fast as people talk. Therefore: neighbours differ in height, speed and loudness, and short lines are quick.

**Why lines were refused.** Of the 101 Arabic lines that are missing, 87 are whole persons: every line of the infantry (21), of the red boats (21), of Ryu (39) and of Tanoli (6). The other 14 are the last lines of Brinkwerth, one after the other. Inside those groups stand quite harmless lines ("You looked so happy"). So a single word is not enough of a reason: it is what is sent along with every line of a person, and what is sent together. Ryu was described as "deadly serious", the red boats as "a little frightening, he threatens". In the old English round it was the same: whole groups fell ("Kettle's on. Guns, too." took four harmless neighbours with it). The tool gives no reasons, so this is the most likely cause and not a proven one. What we do:

1. **The direction never speaks of violence,** not even in a joke: no kill, shoot, gun, bullet, bomb, blood, dead, enemy, soldier, army, war, weapon, missile, threat, attack, explosion. Say "the other side", "the noise outside", "the crew", "work", "off he goes". `build.py` finds these words in every direction.
2. **Crews do not shout killing words.** They go to work, to a match, to a door that they knock on. Joy that goes forward, never hate. It is an adventure with humour, and this is how it always was meant.
3. **The announcers must name things** (attack, strike, weapon): that is information, and these lines were accepted.
4. **A spare line** for all that is about fighting: the same moment with milder words. The agent may take it when the first one is refused.
5. No name of a country and no "army of" in what is sent to the tool. The accent is enough.

We do not trick the tool. We write mild lines.

## The row

One row for each file, 11 parts between ` | `:

`file | words | say | moment | feeling | to | loud | speed | hit | play | spare`

| Part | How |
|---|---|
| words | What is said and what stands on the screen. See the rules below |
| say | `=` when it is the same. Only other when a machine would read it wrongly: numbers in words, "..." for a stop that must be heard, a respelled word. **The spoken words stay the same** |
| moment | 10 to 25 words, as a film director whispers it to an actor: what has just happened, what he wants from whom, what is behind the words. A wish or an action ("get them off the sand"), never a bare feeling word. Concrete and different in each line. It must be clear to somebody who knows nothing about the game |
| feeling | 1 calm, 2 warm or amused, 3 clear feeling, 4 strong, 5 everything. Spread it. A person needs contrast |
| to | player, crew, enemy (write `rival`), self, all, or a name |
| loud | whisper, low, normal, loud, shout |
| speed | slow, normal, quick, rush |
| hit | The one word that gets the weight, copied from the words |
| play | The acting, word by word, see below |
| spare | Milder words for the same moment, for the case that the tool refuses. `-` when the line is harmless. All `strike`, `enemy_power`, `enemy_ready`, `power_ready`, `launched`, `our_strike_stopped`, `air_raid`, `submarine`, `base_attacked`, `attacked` and every attack, ability and retreat of a crew have one. It keeps the facts, fits the same `play` roughly, and is no longer than the line |

### play

`[how] words [how] words`. The words are exactly those of `say` (of `words` when say is `=`), same order, same signs. Before each piece stands in brackets what the voice, the breath or the body **does**: "leans in, rising", "swallows it", "thrown away, lower", "half a breath, then soft".

- 2 to 7 words in a direction. Something that one can **hear**: height, length, loudness, speed, breath, a stop. Never a bare feeling word, never the story.
- **Few.** Under 1.7 seconds one or two directions, under three seconds two or three, longer ones up to five. The line is one movement, not beads on a string.
- The piece with the `hit` word stands first or alone, and its direction says how it is hit. What stands around it is light.
- Cut where a thought ends. No small word is parted from its noun.
- It is this person: read his row in `people.txt` and his card. Another person would play the same words differently. But not each habit in each line.
- Neighbours differ: another start, another summit, another end. No direction comes twice for one person within ten lines.
- A laugh at most in one line of ten. Dry people stay dry: their life is in length, stops and one lifted word.
- Warnings have no time for decoration: short, physical directions, one breath.
- No `|` and no brackets inside a direction.

## The words

1. **Would a real person say this, in this second?** Spoken English with contractions. "Don't cry", not "Do not cry". People who speak correctly on purpose (Ryu, Station Nine, Brinkwerth, the officer of `announcer-north-korea`) may keep the full forms: it is who they are.
2. **Simple words.** Most players did not grow up with English. No idiom that only an Englishman knows, unless the sense is clear from the moment. Short words, clear ends.
3. **The fact comes first,** colour after it. Who hears only the first half still knows what to do.
4. **Different people, different speech.** Cover the name: one must still know who it is. Each has his own words, his own length, his own way to be funny.
5. Funny through character, never through a pun that has to be explained. Half a complaint is the best joke. Lines that come often carry a small smile, not a joke that is dead at the third time.
6. **Accents only in the voice, never in the words:** no broken grammar, no "ze", no jokes about a country, its food as a cliché, its politics or its past. These are people who speak English well.
7. No religion, no oath, no curse, no real person, no line from a film, a song or another game, no slogan of a firm.
8. Names of things in the game: high water, low water, high ground, deep water, vent, main building, base, money, power (electricity), weapon (the one that is built for a strike), ship, vehicle, aircraft, unit, building. Never flood, ebb, HQ, funds, brine, superweapon.
9. No text gets longer than what fits: the limits below. `build.py` counts.

### Announcers

Ten people, one for each country that the player can choose, 52 lines each. **Never the same words for two of them** where it can be avoided. The fact must be understood in the first words, and may be the same.

| Lines | What it must do | At most |
|---|---|---|
| `flood_soon` | The sea comes back in ten seconds. Vehicles on the seabed must go to **high ground**. **Begins with "Water"** and climbs | 50 letters |
| `ebb_soon` | The sea leaves in ten seconds. Ships must go to **deep water**. **Begins with "The sea"** and falls. By the first word one knows which of the two it is. Both say "ten seconds" | 50 |
| `flood` `ebb` | High water. Low water. The fact in two words, then at most five more words | 45 |
| `tide_risk` `ship_risk` `ice_risk` `ice_ship_risk` | Vehicles will drown, ships will sit on the ground, the ice breaks under vehicles, the sea freezes around ships: what is in danger, where to | 45 |
| `strike` | The big strike of the other side is falling now. Out of the **red** circle! | 40 |
| `attacked` `base_attacked` `hq_danger` | A ladder that one can hear: a unit (3), the base (4), the main building (5). The hit word is what is attacked or what to do, not the joke | 45 |
| `capturing` `vent_threat` `air_raid` `submarine` `hacked` | He does not look there. A pull at the sleeve. `hacked`: somebody has switched one of our buildings off for a while | 45 |
| `..._lost` `tank_drowned` `ice_broken` `sea_stopped` `bridge_down` | It is gone. One breath, then on. Never a reproach that hurts at the fifth time. Only `command_lost` may stop the heart. `sea_stopped`: the water stands in a building, it stops until the water leaves | 50 |
| `ready` `special_ready` `sold` `bad_place` `job_cancelled` `repair_start` `no_money` `captured` `vent_taken` | In passing, over the shoulder, a small smile. The tenth time must not hurt | 45, `ready` 32 |
| `low_power` | Not enough electricity, the whole base gets slow: build a power plant. It matters | 45 |
| `enemy_power` `enemy_ready` | The other side has built a weapon that can end the match; it is ready now. A cold hand on the neck | 50 |
| `power_ready` `choose_target` `launched` `strike_stopped` `our_strike_stopped` | Our own is ready, where shall it go, it is on its way, theirs was stopped, ours was stopped | 50 |
| `welcome` `winning` `losing` | The match begins; we are close to winning; they are close to winning. Forward! | 60 |
| `victory` `defeat` | The peak of the evening; an arm around the shoulder. Room for everything | 75 |

About a third of the lines are only the fact with the voice of the person. The small phrase that comes back (last part in `people.txt`) stands in five or six lines of 52, thrown away as if he had said it for thirty years, never in a warning.

### Crews

`v_CREW_ACTION`. Select: he has clicked on them. Move: he sends them. Attack: go to work over there. Ability: the special trick. Retreat: come back.

- **The game plays a recording over 1.6 seconds only every fourth time.** So of four or five lines at least three are short, of three lines at least two, of two lines at least one: at most **20 letters** (spaces count), 23 when the speed is quick, 26 in a rush. One line of an action may be the treat: up to 45 letters.
- They are heard all evening: short, awake, pleasant. One second, and one knows who it is. No line begs for attention.
- The lines of one action: another melody each.
- Attack: energy that goes FORWARD, also when it is quiet. Ability: pride in the own trick. Retreat: relief or grumbling, quick, no shame. One tells the three apart without words.

### Rivals

`e_COUNTRY_greeting`, `defeat` (he has lost, the player has won), `victory` (he has won). At most 80 letters (a test of the game counts them). A person one wants to beat and likes at once. The people are the same as in the missions.

### Missions

The words are good and funny already. Change them only where they are stiff or a mouth stumbles; the joke stays. At most 15 words, and at most 5 letters longer than before. Each line answers the one before it: read them in their order. In orders WHAT and WHERE come first. In the summits rather too little than too much.
Where the same words stand in the mission for one and in the mission for two, they stay the same in both.

## What the judges taught us

[round-1.md](round-1.md) to [round-4.md](round-4.md) belong to these rules. Read them before you write.
