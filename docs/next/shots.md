# Brief: every picture shows the game of today

The owner's wish of December 31: "review all the screenshots in the repo, they have been took from old version of the game and need to be updated. i mean here the shots for the inner docs as well".

Read [rules.md](rules.md) first, then [../wiki.md](../wiki.md), [../camera.md](../camera.md), [../tidy.md](../tidy.md), and look at `tools/unused.py`, `tools/look.sh`, `tools/stage.sh`, `tools/photo.sh`, `tools/screens.sh`, `tools/wiki_photos.py`, `tools/portraits.sh`.

Pages show about 1,058 pictures: 746 in `wiki/images`, about 260 in `design/shots`, about 33 in `docs/long-run`, a few elsewhere. Since they were taken nearly everything has a new look: vehicles, buildings, soldiers, ships, sea, land, light, the build menu, the power bar, the panels.

1. **The list.** Look at every picture (on sheets, with names) and at the page that shows it. For each: is it still what a player sees? One row each in `docs/shots.md`: file, page, what it shows, today or old, how it was taken, what to do. Group them, so that one command takes many.
2. **What is taken anew:** every picture that shows the game as it is, in all pages: `README.md`, `docs/*.md`, the wiki. The same moment or a better one, the same file name where the page stays as it is. The words around a picture must fit the new one; what a page says about something that is gone is put right in the same step.
3. **What stays:** comparisons of before and after keep their old half (the new half is taken anew only where the page says "now" and means today), judges' sheets and pictures of a fault that was repaired, release notes, sketches. Say so in the list. A picture that no page needs any more goes, together with its place in the page.
4. **So that it does not get old again:** one script, `tools/shots.py`, with a table: file, how it is taken. `tools/shots.py --old` names those that are older than the last change of a look, `tools/shots.py NAME` takes one anew, without a name all. Pictures that cannot be taken by a script are named there with the way by hand.
5. **Good pictures:** a full screen at 1600 x 900 or more, the High setting, sharp, no numbers of the developer in it (frame rate, version), no text cut off, something going on, the side of the player in blue where it does not matter. For pages of the menus: English, and Arabic where the page is about Arabic.

**When:** the list and the script at once. The final pictures wait for the end of the looks for 0.31: the coordinating session tells you when (about 22:30 UTC on December 31). Until then take only what no thread is changing any more: vehicles, buildings, soldiers and the armoury are finished. Not finished: the build menu and pages (`pages`), ships' foam and shots (`air-sea-guns`), flames of damaged units (`vehicle-skins`), big weapons (`great-third`). The ground of the bases and storms change with 0.32: put those pictures last in the table, they are taken once more then.

The cover of `README.md` and its part about building are the coordinating session's; the other pictures of `README.md` are yours, first of all.

The repository grows by 40 MB at most; JPEG or WebP of about 85 %, no picture wider than 1920. `python3 tools/check.py` and `python3 tools/unused.py --check` say 0 at the end.

**First sign of life:** the list with its numbers, and the pictures of `README.md` before and now on one sheet. Tell the coordinating session the hash.
