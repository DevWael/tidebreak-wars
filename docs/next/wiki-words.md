# Brief: the wiki in natural words

Read [rules.md](rules.md), [../wording.md](../wording.md) and [wiki.md](wiki.md) first. Branch `wiki-words`.

**The owner's wish (Dec 31):** the wiki must read like text that a person wrote. A thread with its own reviewers goes over it. The repository is public now and the wiki goes online soon, so these are the first pages a stranger reads.

**What is wrong today** (212 pages, 78,000 words; facts and pictures are good):

- Every page has the same skeleton and the same rhythm: short statement, short statement, small joke. After three pages one hears the machine.
- Stiff English: "the strongest house on any coast", "the one of NATO", "the harbour of the enemy", "from near", "6 places for others", "for somebody who has never played". A native speaker says "the enemy's harbour", "up close", "carries six squads".
- Fragments as style: "Heavy, slow, straight ahead." "Two of them bring an army." Good once, not on every page.
- Threes everywhere, neat contrasts ("not X, but Y"), closing lines that sum up, lines that sound deep and say nothing.
- Lists where a player would tell it in two sentences, and the same tip on many pages in the same words.

**How it should sound:** like a player with 300 hours who writes for a friend. Plain, exact, relaxed British English. Sentences of different length that follow from each other. The reason behind a tip, and what happens when one does it wrong. An opinion now and then ("rarely worth it before the second harbour"), if tables or matches carry it. A page about something simple may be short. Sections that have nothing to say go away; the headings need not be the same on each page. No praise, no advertising, no dramatic last lines, no dashes in place of commas everywhere.

**Never:** invent facts, matches, players, quotes or experiences ("I once lost…"). Numbers come from the tables as today (`{halberd.range}`), and what is not known stays out. Nothing is copied from other wikis. Do not say anywhere who or what wrote the text, and do not claim it was somebody it was not.

**Where:** `wiki/words/*.md` and the fixed phrases in `tools/wiki_pages.py` and `tools/wiki.py`. Never edit `wiki/*.md` by hand; `python3 tools/wiki.py` makes them. The game's own texts are not part of this; if a line on a card is stiff English too, make a list of it for the coordinating session.

**The way**

1. Write the style sheet first (one page, `docs/wiki-style.md`): the voice, ten pairs of before and after from our own pages, the habits to avoid. Count some habits with a small script in `tools/wiki.py --check` (sentences under five words, the same sentence on two pages, stiff phrases from a list).
2. Rewrite ten pages of different kinds: Home, First match, The sea, Russia, Command Bastion, Humpback, Halberd, one coast, Tips, Questions.
3. Fresh reviewers judge them (subagents who get only the pages, not this brief's opinion of them): (a) a native editor who marks each sentence nobody would write; (b) a strategy player who says what is useless, missing or wrong; (c) one who gets pages of ours mixed with pages people wrote for other game wikis, without the names, and says which sound made by a machine and by which line; (d) one who checks each fact against the tables. Repeat until (c) no longer picks ours out more often than the others, or two rounds bring nothing.
4. **First sign:** push the ten pages and tell the coordinating session the hash with three before-and-after pairs. Then go on without waiting.
5. Then all the others, in groups by kind, several writers at once, each with the style sheet and with the pages of its neighbours, so that they do not repeat each other. Every group passes (a) and (d); a sample of 15 pages from all groups passes (b) and (c) at the end.

**Finished when:** `python3 tools/wiki.py --check` and `python3 tools/check.py` say 0, all pages are gone over, the numbers of the last round are in `docs/wiki-style.md`. Versions change: 0.31 brings other prices and looks, so take the shared branch in from time to time.

**Quota:** save and push after each group; pause when the coordinating session asks.
