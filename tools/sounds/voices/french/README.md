# The French voices

`Tidebreak-Voices-French.md` is the one file for the sound agent. Give it that file alone. It gives back `tidebreak-voices-french.zip`; `python3 ../put.py ZIP` brings it into the game. The machine is in [../world/](../world/README.md).

- **The game has no French voices yet.** `put` makes the folder `game/sounds/fr`; from then on the settings offer French by themselves, and whoever reads the game in French hears it at once. So `put` refuses a package in which more than one line in twenty is missing (`--part` takes it all the same).
- **Frenchy's own people speak plain French without an accent,** all others bring the colour of their country. The eight shared crews have a light colour of a corner of the French-speaking countries: Ruhr, Berlin, Hamburg, Bavaria, Rhineland, Vienna, the North Sea coast.
- **Announcers, crews and rivals say "Sie" to the player;** in the story friends say "du" and Station Nine "Sie", as in the game's table.
- **The first word tells which sea warning it is:** "Flut" or "Ebbe".
- `changed-words.csv` has all other words; [round-1.md](round-1.md) to [round-4.md](round-4.md) what the judges found.
- **France's own people speak native French without an accent,** all others bring the colour of their country. The eight shared crews have a light colour of a corner of France: the north, Marseille, Bordeaux, Toulouse, Brittany, the Riviera, Normandy.
- **Everybody says "vous" to the player;** "tu" stands only where the game's table has it: between friends, to a machine, to Station Ten.
- **The first word tells which sea warning it is:** "L'eau" or "La mer".
- In French a blank that does not break stands before ? ! : ; on the screen; `put` and `changed-words.csv` see to it.
- `changed-words.csv` has all other words; the files `round-N.md` what the judges found.
