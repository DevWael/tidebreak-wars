# Controls: like Red Alert 3, and everything can be changed

**The owner's words, December 31, 2026:** "i want the exact same key control like ra3. exact same, even the mouse controls". "everything should be customizable from the game settings, + the game controllers support as well". "the game controller in the settings should match the play station layout", "or at least support both layouts". And before: "by clicking with the mouse on a unit and click t first time to select all same unit in the screen, and another t to select all in the map from the same type", "single press on o selects all units in the screen, another o should select all units in the map". The rules for all threads: [rules.md](rules.md). Branch: `controls`.

## 1. The list of the original

From its printed manual (read on December 31, 2026; the manual of Uprising says the same):

| What | Key or mouse |
| --- | --- |
| Scroll | Arrow keys |
| Rapid scroll | Right-click and drag |
| Turn the view | Keypad 4 and 6, or hold the wheel and drag |
| Zoom | Keypad 8 and 2, or the wheel |
| Reset the view | Keypad 5, or double-click the wheel |
| Home base | H |
| Make a group, go to it | Ctrl + number; the number twice |
| Pause and mission menu | Esc |
| Last event | Space |
| Waypoints | hold Alt, left-click the targets one after the other |
| Sell, repair | Z, C |
| Pages: production, support, infantry, vehicles, aircraft, navy | E, R, T, Y, U, I |
| Next, previous kind in the selection | Tab, Shift + Tab |
| Planning mode | Ctrl + Z |
| Select one, or many | Left-click; drag a box |
| Whole army | Q |
| Same type on the screen, on the map | W, or double-click a unit; W twice |
| Add a unit | Shift + click |
| Next collector | N |
| Drop one unit | Shift + click in the field, or **right-click in the selection window** |
| Move, attack, rally point, enter a house | Right-click |
| Attack-move | A, then right-click |
| Reverse | hold D and left-click |
| Force attack | hold Ctrl and left-click |
| Formation | both buttons and drag |
| Stances: aggressive, guard, hold ground, hold fire | Alt + A, S, D, F |

Compare it with ours line by line, by hand in the game, not only in `game/Keys.cs`, and repair each difference. One is known: a right-click on a picture in the selection takes the same type, there it drops the unit.

**Two keys are different on purpose, because the owner asked for them by name:** `T` takes the same type (twice: on the map) and `W` opens the soldiers; `O` takes all units on the screen (twice: on the map), a key that the manual leaves free. That is in the game already, and it is the standard.

## 2. Ready-made sets of keys

One line at the top of the page for keys: **Standard** (as above, with T and O) and **Red Alert 3 manual** (T soldiers, W same type; all else is the same). One press changes all, own changes are kept until then and the player is asked before they go. Whoever changed keys in an older version keeps them. Use the name only for this choice, as a description of the keys.

## 3. Everything can be changed

- **The mouse too.** Today its page says that it is fixed. What one can choose: orders with the right button (standard) or with the left as in the older games; scrolling with the right button held, or not; what the wheel button does; the direction of the wheel and of two fingers on a trackpad, and how fast; the double click. Groups stay on the numbers. Where a choice would make something impossible, the game offers only what works.
- **The trackpad of a MacBook:** two fingers move the map, a pinch zooms, a click with two fingers orders. He asked how to play without a mouse. The page says it in its picture when a Mac is used, in few words.
- **The controller:** each action of a match, not only the 16 on the buttons, can get a button, a held button or a place on a wheel. All units on the screen and on the map must be there.
- Everything back to standard with one press, for each page alone.

## 4. Both layouts of a controller

PlayStation (cross, circle, square, triangle, L1, R1, L2, R2, Create or Share, Options) and Xbox (A, B, X, Y, LB, RB, LT, RT, View, Menu). Kinds and signs exist (`Pad.Kind`, `PadPicture`, `tools/pad_signs.py`), and the game finds the kind by itself. New: **a choice in Settings: By itself, PlayStation, Xbox, Nintendo**, which works with no controller connected too, so that he can look at it. The picture must look like the real thing: the shape of the body, the places of sticks and cross, the touch field, the signs in the colours that people know (drawn by ourselves, no logo). The signs in the match, on the wheels and in every text change with it. PlayStation controllers on a Mac over Bluetooth: look up what Godot reports and handle it, and say what could not be tried.

## Good enough when

- A player of the original finds every key of the list above without looking (test each line in the self-test, with real events).
- Every page fits without scrolling, in Arabic too, with the largest letters too.
- Signs, texts and pictures never show a button that the player has changed.
- Parts that touch keys, menus, settings, the pad and the languages pass.

Pages: `docs/controls.md` (new, with the list and our differences), `docs/controller.md`, `docs/object-reference.md`. First to me: a picture of the settings pages with both controllers, because the owner wants to see it early. Then the hash.
