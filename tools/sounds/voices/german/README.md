# The German voices

`Tidebreak-Voices-German.md` is the one file for the sound agent. Give it that file alone. It gives back `tidebreak-voices-german.zip`; `python3 ../put.py ZIP` brings it into the game. The machine is in [../world/](../world/README.md).

- **The game has no German voices yet.** `put` makes the folder `game/sounds/de`; from then on the settings offer German by themselves, and whoever reads the game in German hears it at once. So `put` refuses a package in which more than one line in twenty is missing (`--part` takes it all the same).
- **Germany's own people speak plain German without an accent,** all others bring the colour of their country. The eight shared crews have a light colour of a corner of the German-speaking countries: Ruhr, Berlin, Hamburg, Bavaria, Rhineland, Vienna, the North Sea coast.
- **Announcers, crews and rivals say "Sie" to the player;** in the story friends say "du" and Station Nine "Sie", as in the game's table.
- **The first word tells which sea warning it is:** "Flut" or "Ebbe".
- `changed-words.csv` has all other words; [round-1.md](round-1.md) to [round-4.md](round-4.md) what the judges found.
