# Brief: the fifty worst pages and panels

Read [rules.md](rules.md) first, then [../wording.md](../wording.md), [../design-system.md](../design-system.md), [../long-run/pages.md](../long-run/pages.md) (the marks) and "The pages and panels" in [../long-run/inspection.md](../long-run/inspection.md). 172 pages were looked at by fresh judges: clear 6.9, lean 6.2, fits 6.6, Arabic 7.6, picture 6.8. Lean is the weakest: too much on one page, and the same thing said twice.

**Whose taste counts.** The owner plays Red Alert 3, wants few words, no helper lines, no news cards, nothing that says what one sees anyway. He has approved the words of the cards in the build menu and the upright power bar; both stay as they are in kind. The judges do not know this: where their wish is against it, his word holds. Nothing new to read comes in.

1. **What everybody sees in every match, first:** the panel of a chosen unit, a chosen building and a giant (health and orders lead, the small facts step back or go), the tip of a building that needs another one, pictures in the build menu (larger, brighter, one tells them apart at a glance), a chosen group against orders and menu, lack of power, the countdown of a strike, the alarm that covers the tide.
2. **The best moment is large:** a victory with new medals, a commander who is beaten, the end page. Few things, large, with a picture.
3. **Empty boxes:** no saves, no replays, no coasts of your own: a fine picture and one button.
4. **The set-up and loading pages:** nothing is said twice, no words behind a window, the chosen coast is marked in the grid, names of coasts in the language of the player where they have a name there.
5. **Settings, keys and controller:** groups instead of walls, a picture of the controller that can be used, four large choices for the picture quality with the rest folded away.
6. **Survival and waves:** each attack in one line: where, what, how strong.
7. **Rules for all pages:** never one word alone on the last line; signs for "play" and "back" point where one reads; whole rows only.

Rules of this work:

- Each page at 1920x1080, 1280x720 with the largest letters, on the MacBook's wide screen and at 3840x2160, in English and Arabic, and no text cut in any of the twelve languages (parts `languages`, `languages2`, `languages3`, `menus`, `pad`, `padmenus`).
- With mouse, keyboard and controller each page works as before; nobody has to press more often than before for what he does often.
- A page is changed only when it comes out better: tools/inspect_pages.py before and after, a fresh judge who does not know which is which. The goal: no page below 7, those of every match 8.
- Small steps, each pushed when it is good. Pictures of the menus come from inspection (tools/portraits.sh), the panels in the battle must not cost more to draw than now (tools/costs.py).

**First sign of life:** the panel of a chosen unit and the build menu, before and now, in the middle of a battle, as `docs/long-run/pages-first.jpg`. Tell the coordinating session the hash. The page of this work is `docs/pages.md`.
