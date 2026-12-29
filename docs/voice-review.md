# The Arabic voices, judged by what the game needs

A review of `tools/sounds/voices/arabic/Tidebreak-Voices-Arabic.md` (1,396 lines) before it goes to the sound agent. Not person by person, but by the moment in which a line is heard.

## What the code does with a voice

- **One mouth at a time.** The announcer cuts off every crew. A commander is never talked over: news, small things and answers are dropped while he speaks, and for something grave he breaks off within half a second (`Voices.Announce`, `Battle.FollowCommanders`). So no line may keep its sense for the last word when that sense is needed.
- **Crews speak once in 10 seconds at most** (`Voices.BetweenCrews`): in 30 minutes 180 answers at the very most, for all crews together, and rather 60 to 100. A recording over **1.6 s** comes at most every fourth time (`Answers.Long`). So an action needs three such short lines of five, two of three or four, or one of two (then the two take turns, which is right for the rare retreat); else the long ones, or the same short one, come again and again.
- **Warnings of the sea come with the siren,** which goes on under them. They cut off all but a strike and wait 4 s at most.
- **News** comes once in 60 s and only after 20 s of silence, **small things** once in 120 s, **answers of the announcer** once in 4 s. What cannot be said soon is dropped.
- In a match of 28 minutes against a computer the announcer says 1.6 lines in a minute, 46 in all (`docs/narrator.md`). Every announcer has one line for each event (two for the vents), so **the same words come back unchanged.**

## The areas

| Area | What has just happened, and what the player does | Time left | How often in 30 minutes | What else sounds, what cuts it off | May last | What the voice has to achieve |
|---|---|---|---|---|---|---|
| **1 Sea and strikes: act now** (`flood_soon ebb_soon tide_risk ship_risk ice_risk ice_ship_risk strike`) | The siren begins, or a red circle lies on the map. He looks at a fight somewhere else | Sea: 10 s when it begins. Units that stand wrong: 5 to 30 s. Strike: 11 to 15 s, one weapon 30 s | Sea about 8 (four tides); units at risk 2 to 6; strike 0 to 4 | Siren or alarm, guns. Only a strike cuts off the sea | 2.0 to 3.5 s | In the first half second he lets go of what he does. He hears WHAT and WHERE TO without a word lost; the number is clear. High and low water cannot be mixed up. No joke that costs time |
| **2 Sea and weapons: how it stands** (`flood ebb ship_aground sea_stopped tank_drowned ice_broken enemy_power enemy_ready strike_stopped power_ready choose_target launched our_strike_stopped`) | The water has turned; a machine is gone; a great weapon is built, ready, on its way or stopped | None, or a minute | flood, ebb up to 8; the rest 0 to 3 each | Waves, guns. Sea and strike cut it off | 2 to 4 s | Calm knowledge, one clear fact. The enemy weapon is a cold hand on the neck, the own one power with weight. The fact comes first, the colour second |
| **3 Attacks** (`attacked base_attacked hq_danger vent_threat air_raid submarine capturing hacked`) | Something is hit where he does NOT look. The small map blinks | Seconds; a base minutes | base 6, attacked 4, the others 0 to 3 | Guns, engines. Sea and strike cut it off; attacked, vent_threat, air_raid and submarine are dropped soon | 1.5 to 2.8 s | A pull at the sleeve: what is hit, look there. A ladder that one can hear: units < base < main building. The hit word is what is attacked or what to do, not the joke |
| **4 Losses** (`building_lost command_lost unit_lost ship_lost air_lost bridge_down vent_lost`) | It is gone; nothing can be saved | None | building 5, unit 3 to 6, the others 0 to 3 | Explosion of the building, guns | 1.5 to 3 s, main building 3.5 | One breath of regret, then on. Never a reproach that hurts at the fifth time. Only the main building may stop the heart |
| **5 Building, money, power** (`ready special_ready no_money low_power bad_place job_cancelled sold repair_start captured vent_taken`) | He clicks in the menu and has a plan in his head | None; low power soon | ready 5, no_money 4, bad_place up to 10, others 1 to 4 | Clicks, work in the base. Everything cuts it off | 1.0 to 2.6 s | Light, in passing, over the shoulder. The fact in the first two words. Funny in such a way that the tenth time does not hurt. Low power must sound as if it mattered |
| **6 Start, near the end, victory, defeat** (`welcome winning losing victory defeat`) | The first second of the match; 85% of the points; the end | None | once each | Start: quiet. End: music, the picture stands | 3 to 5 s | The greeting makes a friend. Winning and losing push forward. Victory is the peak of the evening, defeat an arm around the shoulder. Here there is room for everything |
| **7 Crews: choose and move** (`v_*_select v_*_move`) | He has clicked and already looks for the next click | None | 40 to 70 for all crews | The sound of the click, engines. The announcer and commanders cut it off | 0.8 to 1.6 s, one treat to 3 s | One second, and one knows who it is. Awake, ready, a small smile. Each of the five lines another melody. Repeated ones must not beg for attention |
| **8 Crews: attack, ability, retreat** (`v_*_attack v_*_ability v_*_retreat`) | He has sent them into a fight, pressed the special key, or saves what is left | None | 20 to 40 for all crews | Guns at once afterwards. Cut off as above | 0.8 to 1.6 s, one treat to 3 s | Attack: energy that goes FORWARD, also when it is quiet. Ability: pride in the own trick. Retreat: relief or grumbling, quick, no shame. The three are told apart without words |
| **9 Rival commanders** (`e_*`) | Second 9 of the match; or all is over and the result stands there | None | 2 in a match | Start: after the announcer, sea. End: after the announcer's victory or defeat, music | 3.5 to 6 s | At the start a person one wants to beat and likes at once. At the end respect or triumph with charm. No hurry, a summit, a turn |
| **10 Missions: calm and dialogue** (briefings, talk between fights) | Briefing: he sits before a picture and reads along; the lines follow each other after 0.35 s. In play: he builds or drives, a face appears with the text | Briefing none; in play he goes on playing | once | Briefing: soft music. In play: small fights. Something grave of the announcer cuts it off | 3 to 7 s | Partners who like each other talk, each line answers the one before it. The joke is dry. One understands the plan without reading |
| **11 Missions: action** (orders, arrivals, alarms, guards, doors that open) | A wave comes, a task changes, somebody drives away with the prize | 5 to 60 s | once | Guns, sea, the announcer | 1.5 to 4.5 s | WHAT to do and WHERE, at once, in the temper of the person. The order has the weight; a joke may follow, and before it at most one short gasp |
| **12 Missions: the summits** (the last scenes of Nine, Ten, Eleven, Twelve and the turns before them) | Nothing must be done any more, or only one thing. The player listens | None | once in a life | The game becomes quiet | 1 to 7 s | The one moment for which somebody remembers the game. Rather too little than too much: a stop, a small voice, one word. No tears on command |

Sources: `src/Commanders/Narrator.cs` (matter, pauses), `game/Voices.cs`, `src/Commanders/Answers.cs`, `game/Battle.Events.cs`, `game/Battle.Powers.cs`, `game/Alerts.cs`, `src/Commanders/Talk.cs`, `game/Battle.Missions.cs`, `game/MissionScreen.cs`, `data/game/powers.csv`, the counts in [narrator.md](narrator.md). The numbers for crews, refused places and units at risk are estimates from the limits in the code; nobody has counted a human match.

## Points

"Before" and "after" are the marks of the reviewer of each area, who also repaired it: too friendly, and the lines without a fault got a flat mark. The two columns of the judges are the honest ones: strangers, new ones in each round, 120 lines by chance.

| Area | Lines | Before | After the repair | Round 1: director, player | Round 2: director, player |
|---|---|---|---|---|---|
| 1 Sea and strikes | 70 | 84.8 | 93.0 | 89.4, 88.2 | 91.0, 91.1 |
| 2 How it stands | 130 | 88.2 | 91.7 | 89.7, 91.5 | 92.6, 91.5 |
| 3 Attacks | 80 | 79.9 | 93.2 | 91.7, 90.9 | 92.2, 91.2 |
| 4 Losses | 80 | 86.3 | 91.9 | 90.9, 90.0 | 94.2, 92.9 |
| 5 Building, money, power | 110 | 83.1 | 90 | 91.2, 90.7 | 91.9, 90.3 |
| 6 Start and end | 50 | 89.7 | 92 | 93.3, 93.2 | 92.6, 92.8 |
| 7 Crews: choose, move | 190 | 81.7 | 90.4 | 91.9, 93.0 | 91.3, 92.5 |
| 8 Crews: attack, ability, retreat | 182 | 82.0 | 90.4 | 90.6, 91.1 | 93.6, 93.4 |
| 9 Rivals | 30 | 92.4 | 94 | 91.8, 93.7 | 93.8, 93.7 |
| 10 Missions: calm | 201 | 90.1 | 93.0 | 92.0, 92.9 | 94.0, 93.1 |
| 11 Missions: action | 154 | 86.1 | 92.7 | 90.0, 92.2 | 90.4, 90.5 |
| 12 Missions: summits | 119 | 89.4 | 93.8 | 93.6, 94.1 | 92.9, 92.5 |
| All | 1,396 | | | 91.4, 91.7 | **92.6, 92.1** |

**95 was the aim and was not reached.** Lines under 90: 24 and 19 of 120 in the first round, 20 and 13 in the second. Under 80: 4 and 1, then none. The second round brought one point, so there was no third: what the judges still found was in single lines, mostly a missing sign or a word that is not quite Cairo. All 33 of those mentions were looked at and repaired, and their classes searched for in the whole file. After that nobody judged again. By the numbers about one line in eight still has a small wish.

The brief itself, second round: clear 91, free of contradictions 80 and 83, short enough 76 and 79. The contradictions they named are repaired; it is still long.

## What changed

1. **High and low water cannot be mixed up any more.** With three announcers both warnings began with المية. Now all ten begin with المية and climb, or with البحر and fall.
2. **The weight lies on what the player needs.** In nearly every "base attacked" the strongest word was the joke (the spilled coffee). Now it is the base, the place or the order; the joke is thrown away behind it.
3. **A ladder:** a unit (feeling 3), the base (4), the main building (5). Before, unit and base sounded alike. Too little power went from 1 or 2 to 3.
4. **Crews fit into their second.** The game plays a recording over 1.6 s only every fourth time, and more than half of the groups had too few short lines. Now each has them, and nothing is longer than 3.2 s. `check.py` tests 1.6 s exactly.
5. **Orders in missions come first,** the joke after them; a line can be cut off.
6. **Fewer directions.** Both judges of the first round feared the same: four little directions in two seconds, and the sentence falls into beads. Short lines have two or three now, and none stands between a small word and its noun. On the summit there is something for the voice, not only for the hand.
7. **Signs where a machine would speak Standard Arabic** (شَحَطِت, طِفي, رُبعُمِيّة), the same in the whole file. The agent tests once for each voice whether signs help.
8. **The brief** hands out the lines in packs (`check.py show PERSON`), with the line that a line of the story answers. It says when each kind is heard. Wrong before: twelve seconds for each strike (it is 11 to 30), crews "hundreds of times" (once in ten seconds at most), the stress of قدّامكم and ماتخافش, and 1,354 good files as a success where the script asked for 1,356.

In numbers: 1,304 of 1,396 rows changed, 1,207 of them in more than vowel signs, 78 with other spoken words. No line, file name or person was added or removed.

The words before the review are in [arabic-lines](arabic-lines/); those that count are in `next.json` and `game/languages/ar.json`.

## What nobody can know before the voices exist

- Whether the program has a true voice from Cairo at all. Both judges call this the greatest danger, and `check.py` does not hear a wrong dialect.
- Whether signs help or make the voice stiff. The agent tests five lines both ways.
- Whether it hides directions in brackets, and whether it makes gaps there.
- Whether slow people can say their short lines alive in 1.6 s (`unit-redtank`, `unit-iran`).
- Whether a tool can do the small cracked voice of the summits (`m_xii4_empty0`, `m_xii4_me0`, `m_xi5_word0`).
- Whether ten people who say القاعدة بتتضرب sound like ten people. The words are nearly the same; only the voice makes the difference.
- What the owner feels. All judges here are programs, and none of them has heard anything.

Left as it is: every announcer has one line for each event, so "base attacked" comes back about six times in a match with the same words. A second line would help more than any direction.
