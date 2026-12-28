# Playing with a controller

A whole match and every menu can be played with a controller. Nothing has to be switched on: the first press takes it, and the first move of the mouse or a key gives everything back to the mouse. The signs on the screen change at the same moment.

**Not tried yet:** no real controller was there when this was made. All tests use made-up events of Godot. What a real one may still show: the feel of the speeds, the kind of a rare controller, and vibration.

## The buttons

Written for a controller of Xbox. Every button can be changed under Settings, Controls, Controller. Two actions change places, so nothing is ever without a button. That is for the match: in menus A always says yes and B always goes back, so nobody can lock himself out.

| Button | One press | Held |
| --- | --- | --- |
| Left stick | The pointer | Pressed: go to the base |
| Right stick | The view | Pressed: last event. Pressed and moved: turn the view, near and far |
| A | Choose. Twice: all of the kind on the screen. Three times: on the whole map | A circle grows and takes all in it. It can be moved over the units |
| X | The order of a right-click | Attack-move to this place, also on the small map |
| Y | The ability. While a building is placed: sea legs | |
| B | One step back: what waits for a click, then what is selected. In menus: back | |
| LB | The whole army | The wheel of orders |
| LB and A, LB and X | Add a unit, or drop it. Queue the order | |
| RB | Takes up the building that is ready | The wheel for building |
| LT, RT | Far, near | |
| Cross | Group 1 to 4. Twice: go there. An empty one is made of what is selected | Make the group |
| View | Pause and give orders | See what floods next |
| Menu | The menu of the match | |

**A wheel:** hold the button, point with either stick, let go. The cross turns the pages. In the wheel for building A orders one more and the wheel stays open, X takes one back. B closes it and nothing happens.

- Orders: attack-move is up and retreat is down, always. The second page has the stances, the third the match: speed, save, help of allies, the next gold truck, the next wave.
- Building: the six pages of the build menu, and a seventh with the big weapons, the powers, and the tools for walls, repair and selling. A page blinks when something on it is ready.

**In menus** the cross goes from button to button, and a golden ring shows where. It begins at the main button, and back on a screen it stands where it was. LB and RB turn the pages of Settings, How to play and the record. The right stick scrolls lists. Left and right move a slider.

## Decisions

- **The order stands on X, not on A.** With one button for both, a press beside a unit would send the army away.
- **The pointer moves, not the view under a fixed one.** Every panel and every menu can be reached with it, and it needs no second way of playing.
- **Slow near units, and it stays on them.** Near an enemy, or near an own unit while nobody is selected, the pointer slows down. With the stick at rest it goes along with the unit it stands on. A press up to 34 points beside a unit means the unit.
- **Two wheels and no third.** What is rare is on a page of a wheel, so nobody has to learn another button.
- **On a controller of Nintendo A and B change places,** because there the right button says yes.
- **When the controller loses its battery,** the match stops with the menu.
- A name for a save cannot be typed with a controller. The name that is offered is taken as it is. The cross goes past the field, and a press on it does nothing, so it catches nobody.
- In menus X is the right button of the mouse, because some texts there speak of it.
- A controller that goes away in a match pauses it, also when a building waits for its place.
- Below a fifth of its way a stick counts as still. Worn sticks drift less than that.

## How it works

| File | What it does |
| --- | --- |
| `Pad.cs` | Which button does what, the signs, the choices of the player |
| `PadHand.cs` | The pointer. `Move` and `Push` are the one place where the controller becomes a mouse |
| `PadHand.Battle.cs`, `PadHand.Menus.cs` | The buttons in a match and in menus |
| `PadMenus.cs` | Where the cross can go: whatever a click would reach. A new screen needs nothing of its own |
| `PadWheel.cs` | What stands on the wheels |
| `PadView.cs`, `PadPicture.cs` | What is drawn: pointer, ring, circle, wheel, and the picture of a controller |
| `Battle.Pad.cs` | What a mouse cannot do. It keeps nothing, so saves know nothing of it |

- **The signs are letters.** `tools/pad_signs.py` draws them into the small font `PadSigns.ttf`, which stands behind the other fonts. `Keys.Name(act)` gives the sign while the controller is in use, so every text that names a key shows it. `Keys.Typed(act)` is always the key.
- **No text says "Click" while the controller is in use.** `Pad.Words` (`Pad.Words.cs`) puts the sign of the button in the place of a click, a right-click and the mouse, in all 13 languages, at the last step before a text is shown (`Texts.Shown`). A new text needs nothing of its own. A new language needs its line of words there. Only pages about the mouse itself keep the words (`Pad.KeepMouse`): All keys in How to play, and General and Fixed keys in the settings.
- `Pad.Or(PadKey.Order, T("Right-click"))` is for a button beside a word.
- A row of buttons that turn pages gets the note `PadMenus.Tabs`, so that LB and RB find it. A button of `Menu.Kind.Main` is where the ring begins.
- The pointer of the computer goes along, hidden, because much of the game asks where the mouse is.

## Tests

`PARTS="pad padmenus" tools/selftest.sh 1600x900 --shots=FOLDER`: a match from the first screen to the result, and every menu in English and Arabic. It also checks that the cross reaches every button on every page. A replay, the saving of a match, the first mission with its goal, a drifting stick and a lost controller are in it too.
