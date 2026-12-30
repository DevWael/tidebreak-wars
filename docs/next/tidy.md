# The small open things, all of them

Many small points wait since weeks because something bigger was next. This thread finishes them. Your branch: `tidy`. The rules for all threads: [rules.md](rules.md).

**In this order:**
1. **"Start again" on the pause page** ends the match at once. A press by mistake costs an hour. It gets the same question that leaving a match has, if a match has gone on for more than two minutes. Also with friends: look at what happens there.
2. **The last battle:** the three open points in docs/whole-war.md.
3. **What nobody uses:** models, sounds, textures, texts, fields of the tables, code. First a script that finds them (`tools/unused.py`), with a list and the reason for each. A thing counts as used when the code, a table, a scene, a tool or a test names it, also when the name is put together from parts. Whatever is in doubt stays, and is listed as in doubt.
4. **225 pictures in design/ (47 MB)** that no page shows. The same: list, look at them, take away what surely nobody needs. Pull requests link pictures by the hash of a commit, so those links keep working. Sources of models, voices and music stay in any case, and so do the owner's own files.
5. **The size of the game:** what makes the download large, the ten largest things, and what each would save. Two separate Mac packages (Apple and Intel) and not one with both: `tools/release.sh` and docs/releases.md. The owner has an M1 Pro.
6. **The disk of the tests:** `tools/parts.py` keeps every picture of every part, 4 GB for a full test. Keep the pictures of parts that failed, and of the others only when asked (`--pictures`). And a part whose report could not be written because the disk is full must say so: today it looked like a failed language check.

**Must hold:** nothing that a player sees or hears is gone. After points 3 and 4 the parts armoury, sound, menus, missions, own, languages and the rules tests pass, and a new clone builds and starts.

Your page is `docs/tidy.md`: what went, what stayed and why. It comes with 0.27. Report after point 2, then at the end with the hash.
