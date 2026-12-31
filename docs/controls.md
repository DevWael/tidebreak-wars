# Keys, mouse and trackpad

The owner's wish of December 31, 2026: exactly the keys and the mouse of Red Alert 3, and everything can be changed. The controller has a page of its own: [controller.md](controller.md).

![The settings](controls/settings.jpg)

## Line by line

From the printed manual of Red Alert 3. Every line is tried with real events in `--only=controls`.

| What | Key or mouse | In our game |
| --- | --- | --- |
| Scroll | Arrow keys | The same |
| Rapid scroll | Right button held and moved | The same |
| Turn the view | Keypad 4 and 6, the wheel held and moved | The same. **New:** the keys go on as long as they are held |
| Zoom | Keypad 8 and 2, the wheel | The same. **New:** held as well |
| Normal view | Keypad 5, two clicks with the wheel | The same |
| Base, last event | H, Space | The same |
| Groups | Ctrl + number, the number, twice | The same |
| Menu | Esc | The same. If an order waits for a place, Esc ends that first |
| Waypoints | Alt held, left-clicks | The same |
| Sell, repair | Z, C | The same |
| Pages of the build menu | E, R, T, Y, U, I | The same, but the soldiers are on **W** |
| Next, previous kind | Tab, Shift + Tab | The same |
| Planning | Ctrl + Z | The same |
| Whole army | Q | The same |
| Same type on the screen, on the map | W, or two clicks; W twice | **T** instead of W |
| Add a unit, drop it | Shift + click | The same |
| Next collector | N | The same |
| Drop one unit | Right-click in the selection window | **New.** It takes the one under the mouse, otherwise the one that is hurt most. With Shift the whole type goes. Before, all of the type went |
| Move, attack, rally point, enter | Right-click | The same |
| Attack-move | A, then right-click | The same, and a left-click too |
| Reverse | D held, left-click | **New:** as many places as one likes while D is held. A short press and one click works too |
| Force attack | Ctrl held, left-click | The same |
| Formation | Both buttons and a line | The same |
| Stances | Alt + A, S, D, F | The same |

**On purpose, because the owner asked for it:** T takes the same type and W opens the soldiers. O takes all units on the screen, twice all on the map; the manual leaves this key free.

## What can be changed

| Page | What |
| --- | --- |
| Mouse | Orders with the right or the left button. Scrolling with the right button. What the held wheel does: turn, move, nothing. The way of the wheel. What two clicks take. For the trackpad: what two fingers do, which way, how fast |
| Keys, six pages | Two keys for each action. On top the ready-made sets: Standard, and Red Alert 3 manual (T soldiers, W same type). Own keys are asked for before they go |
| Fixed keys | What stays: the numbers for the groups, and Shift, Ctrl and both buttons with a click |
| Controller | See [controller.md](controller.md) |

- **"Reset this page" is for the open page alone.** A key that comes free goes back to the action that had lost it, also on another page.
- **Orders with the left button** are as in the older games: a click on an own unit chooses it, a click elsewhere sends, the right button lets go or takes back an order that waits. Own transports, repairs and gold work with the left button when the selected ones can use them. To protect a friend there is the key. The small map stays as it is: left looks, right sends.
- **Three actions have no key at first:** all units on the map, same type on the map, fire at that place. The first two are the second press of O and T, the last one is Ctrl and a click.
- **The controller never follows the choices for the mouse.** It sends events of a mouse, so `MouseWays.LeftGives` and its neighbours are as usual while it is in use.

**On a MacBook:** two fingers move the map, a pinch zooms, a click with two fingers orders. The page Mouse shows it, on a Mac before the mouse.

![The controller in Arabic](controls/arabic.jpg)

## In the code

| File | What it does |
| --- | --- |
| `Keys.cs`, `Keys.Sets.cs` | All actions and their keys, and the sets. Only changes are saved, so whoever changed keys in an older version keeps them |
| `MouseWays.cs` | The choices for mouse and trackpad |
| `Battle.Input.cs` | Where clicks and keys become orders |
| `SettingsScreen.Mouse.cs`, `MousePicture.cs` | The page, the sets, the question, and the picture |

A new action needs a line in `Act`, in `Keys._info`, in `Battle.Do`, and a place in `PadWheel.Places.cs`.

## Not tried

A real trackpad: Godot reports two fingers as `InputEventPanGesture` on a Mac, and the tests send this event. On Windows most trackpads report a wheel instead, so there only the choices for the wheel count.
