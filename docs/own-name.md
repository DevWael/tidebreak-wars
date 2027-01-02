# A name that others know

Everybody can give himself a name and a crest, one of thirty small signs made for this game. Others know him by both. The task: [next/own-name.md](next/own-name.md).

![The first screen](../design/shots/own-name-home.jpg)

![One window for name and crest](../design/shots/own-name-window.jpg)

![The table](../design/shots/own-name-table.jpg)

![Two who lead the same country](../design/shots/own-name-pennants.jpg)

![The page of the victory](../design/shots/own-name-victory.jpg)

## What a player notices

| Where | What |
| --- | --- |
| First screen, settings (Gameplay), PLAY TOGETHER | The own crest and name. One press opens both. Who has no name reads YOUR NAME, and nobody is asked |
| The list of matches, the table, the knock | Crest and name; at the table the crest lies on a plate in the colour of the player |
| The battle | Crest and name in the row of the friends. Under the flag of the command building flies a pennant in the colour of the player. With the mouse over a base on the small map its card says who leads it |
| Alone against computers | The pennant too, and the name at the end, in the film, in the replay and above record and medals. The enemy has the name of his commander at the end |
| The end, the score of survival, the cups of an evening | Crest and name |

Who has chosen neither a name nor a crest plays alone as before: nothing of this is seen.

## How it works

- **The crest is the first letter of the name.** It is a letter that no language has, from U+EA00 on, and `game/fonts/Crests.ttf` draws it, as the signs of a controller are letters too. So it is there wherever a name goes, in every message, save, replay and evening, and no message got a new field. `src/Together/Called.cs` takes both apart.
- **The place of a crest in the list is what travels.** New ones go to the end of `tools/crests.py`, and none is taken out. A crest that an older game does not know is not drawn.
- **A name is plain text** of at most 20 letters on one line. Signs that nobody sees or that turn the writing, other letters of our own fonts and more than three marks on one letter are left out, on the way in from the network, from `together.cfg` and from a replay. A name is never part of a path.
- **Two equal names:** the second gets a number, whatever their crests are, because people say names aloud.
- **Who has chosen no crest has one all the same** for others, made from the print of his key. Nothing is taken from the computer or the account.
- **Commanders have no crest.** So a person who calls himself like one of them is still known as a person.
- **A name is never translated,** also when it is a word of the game.
- **The loading page still says You.** That was decided before: one finds himself there at once.
- **Letters:** behind the fonts of the game stand those for Arabic and Cyrillic. Chinese, Japanese and Korean names use the letters of the computer.
- **A replay keeps the names of then** (`ReplayHead.Persons`). One from before has none and opens as before.

| File | What is in it |
| --- | --- |
| `src/Together/Called.cs` | Name and crest in one text, cleaning, cutting, two equal names |
| `tools/crests.py` | The drawings. It writes the font and `game/Crest.Shapes.cs` |
| `game/Crest.cs`, `game/Flags.Pennant.cs` | Plates and pennants |
| `game/Identity.cs` | The own name; `Persons` says who of the players is one |
| `game/NameWindow.cs` | The window, its keys and the field |
| `game/Minimap.Names.cs` | The card over a base |

`PARTS=names tools/screens.sh FOLDER` takes all pictures, `tools/parts.py FOLDER names` is the test.
