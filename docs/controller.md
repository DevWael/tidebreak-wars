# Playing with a controller

A whole match and every menu can be played with a controller. Nothing has to be switched on: the first press takes it, and the first move of the mouse or a key gives everything back to the mouse. The signs on the screen change at the same moment.

**Not tried yet:** no real controller was there when this was made. All tests use made-up events of Godot. What a real one may still show: the feel of the speeds, the kind of a rare controller, vibration, and everything about Bluetooth on a Mac (below).

## The buttons

Written for a controller of Xbox. Settings, Controls has three pages for it:

![The settings with both layouts](controls/settings.jpg)

- **General: whose signs.** Automatic, PlayStation, Xbox or Nintendo. The choice works with no controller connected, and it goes before what the game finds. The picture, the wheels and every text change with it.
- **Buttons:** which button is which. Two of them change places, so nothing is ever without a button.
- **All actions:** each action of a match, in the same groups as the keys. A press opens a window: a button of the controller, pressed or held, gives the action this button; a stick and the first button, or a click, gives it a place on the wheel. With the mouse one clicks on the picture.

This is what is there at first. That is for the match: in menus A always says yes and B always goes back, so nobody can lock himself out.

| Button | One press | Held |
| --- | --- | --- |
| Left stick | The pointer | Pressed: go to the base |
| Right stick | The view | Pressed: last event. Pressed and moved: turn the view, near and far |
| A | Choose. Twice: all of the kind on the screen. Three times: on the whole map | A circle grows and takes all in it. It can be moved over the units |
| X | The order of a right-click | Attack-move to this place, also on the small map |
| Y | The ability. While a building is placed: sea legs | All units on the screen. Again: all on the map |
| B | One step back: what waits for a click, then what is selected. In menus: back | |
| LB | The whole army | The wheel of orders |
| LB and A, LB and X | Add a unit, or drop it. Queue the order | |
| RB | Takes up the building that is ready | The wheel for building |
| LT, RT | Far, near | |
| Cross | Group 1 to 4. Twice: go there. An empty one is made of what is selected | Make the group |
| View | Pause and give orders | See what floods next |
| Menu | The menu of the match | |
| Touch field (PlayStation) | All units on the map | |

**A wheel:** hold the button, point with either stick, let go. The cross turns the pages. In the wheel for building A orders one more and the wheel stays open, X takes one back. B closes it and nothing happens.

- Orders: attack-move is up and retreat is down. Then the stances, what to select (all units on the screen is up, all on the map is down), the match, and the view with the four saved views. X on a saved view saves it. What means nothing now is not there, and the others keep their places.
- Two places of the orders change with each other in the settings. So no action can be lost.
- Building: the six pages of the build menu, and a seventh with the big weapons, the powers, and the tools for walls, repair and selling. A page blinks when something on it is ready.

**In menus** the cross goes from button to button, and a golden ring shows where. It begins at the main button, and back on a screen it stands where it was. LB and RB turn the pages of Settings, How to play and the record. The right stick scrolls lists. Left and right move a slider.

## Decisions

- **Five things cannot be given away:** to choose, to order, to go back, the menu, and the two wheels. Without them nothing else could be reached.
- **A button that means something of its own when it is held** does its usual thing when it is let go, and not when it goes down. So the ability comes a moment later than before.
- **A button that loses its tap** keeps what it does when it is held. What it did is on the wheel; a group is taken with its tab on the screen.
- **All on the map has no button on Xbox and Nintendo,** because they have no touch field. It is the second press of all on the screen, and it is on the wheel.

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
| `Pad.Deeds.cs`, `PadHand.Deeds.cs` | What the player has given to the buttons, and how it is done in a match |
| `PadWheel.cs`, `PadWheel.Places.cs` | What stands on the wheels, and where each order stands |
| `PadBoard.cs` | The window that gives an action its place |
| `PadView.cs`, `PadPicture.cs` | What is drawn: pointer, ring, circle, wheel, and the picture of a controller |
| `Battle.Pad.cs` | What a mouse cannot do. It keeps nothing, so saves know nothing of it |

- **The signs are letters.** `tools/pad_signs.py` draws them into the small font `PadSigns.ttf`, which stands behind the other fonts. `Keys.Name(act)` gives the sign while the controller is in use, so every text that names a key shows it. `Keys.Typed(act)` is always the key.
- **No text says "Click" while the controller is in use.** `Pad.Words` (`Pad.Words.cs`) puts the sign of the button in the place of a click, a right-click and the mouse, in all 13 languages, at the last step before a text is shown (`Texts.Shown`). A new text needs nothing of its own. A new language needs its line of words there. Only pages about the mouse itself keep the words (`Pad.KeepMouse`): All keys in How to play, and General and Fixed keys in the settings.
- `Pad.Or(PadKey.Order, T("Right-click"))` is for a button beside a word.
- A row of buttons that turn pages gets the note `PadMenus.Tabs`, so that LB and RB find it. A button of `Menu.Kind.Main` is where the ring begins.
- The pointer of the computer goes along, hidden, because much of the game asks where the mouse is.

## PlayStation on a Mac

Read in the source of Godot 4.8 on December 31, 2026, and not tried with a real one.

- Godot asks SDL on every system, a Mac too. It gives the number of the maker (`vendor_id`, 054c for Sony) and a name, over Bluetooth and over the cable. The names differ: "PS5 Controller", "DualSense Wireless Controller", "DUALSHOCK 4 Wireless Controller", "Wireless Controller". All of them are known as PlayStation.
- If the number is missing, `Pad.MakerOf` takes it out of the long number (GUID). If everything fails, the choice in the settings stays.
- The press on the touch field is `JoyButton.Touchpad`. The small button, the microphone of PlayStation or the share button of Xbox, is `Misc1`. Paddles are `Paddle1` to `Paddle4`. The game knows them all; only the touch field has a use at first.
- Not known: whether macOS keeps the Create button for its own pictures of the screen. If a press on it does nothing in the game, give Pause another button.

`--pad=PlayStation` (or Xbox, Nintendo) starts the game with these signs, for pictures.

## Tests

`PARTS="pad padmenus controls" tools/selftest.sh 1600x900 --shots=FOLDER`: a match from the first screen to the result, and every menu in English and Arabic. It also checks that the cross reaches every button on every page. A replay, the saving of a match, the first mission with its goal, a drifting stick and a lost controller are in it too.
