# Arabic, written again

The owner's words: the Arabic voice "is like just saying the words without feelings", and "the translation is very poor". Both were right: the lines were English sentences with Arabic words. So the words come first, then the voices.

## Decided

- The crews and the announcer speak Egyptian. The enemy commanders speak a living, dramatic Standard Arabic; Hatem Elgisrawy speaks Egyptian. The texts on the screen are simple Standard Arabic.
- A line is written from the moment (who speaks, to whom, what has just happened), never from the English words.
- Nothing vulgar, religious or about nations, no oaths. Expressions are taken from daily speech, never whole lines from a film or song.
- New spoken lines wait outside the game until their recordings are there: text and voice must agree.

## Research, December 29, 2026

| Page | What it holds |
| --- | --- |
| [military.md](../tools/sounds/voices/arabic/military.md) | 204 expressions of soldiers, sailors and daily life, each with its source or "own knowledge" |
| [dubbing.md](../tools/sounds/voices/arabic/dubbing.md) | Why Arabic dubbing and game voices are loved or hated, rules for lines, casting and screen texts |
| [tts.md](../tools/sounds/voices/arabic/tts.md) | How to write Egyptian for a speech program, the programs, feeling, signs of flat speech |
| [words.md](../tools/sounds/voices/arabic/words.md) | The words for our figures, checked by a second editor: 80 of 100, then corrected as asked |

What mattered most:

- The first word is the answer, the address carries the feeling: يا فندم, يا ريس, يا أسطى, يا ولاد.
- Feeling sits in the body and in food, not in the name of the feeling.
- Dialect is rarely what people dislike. They dislike flat reading, jokes translated word by word, and a "proper" Egyptian that nobody speaks.
- In one survey of 613 players two thirds preferred Standard Arabic voices. The owner chose Egyptian.
- Not found: Egyptian slang of hovercraft, submarines and pilots; how radio talk really goes. Those lines borrow from boats, minibuses and engines. Everything was read, nothing heard.

## How lines are judged

Six marks from 1 to 10: a real person says it; the feeling is in the words; right for the character; understood at once in noise; funny or touching where it should be; no smell of translation. The whole is never above the middle of the two lowest. 9 means: on air as it is. Judges are fresh each round and do not know who wrote a line. They are programs too, so the owner's ear decides.

| Round | Lines | Average | 9 or more |
| --- | --- | --- | --- |
| The old lines, mixed in blind | 14 | 3.2 | 0 |
| First examples | 14 | 8.0 | 5 |
| The nine weak ones, written again | 9 | 8.0 | 2 |

After the second round seven were changed once more; nobody has judged those yet.

## How flat the recordings are

`tools/sounds/voices/alive.py` measures them; 839 lines that all four languages have:

| | English | Arabic | Chinese | Spanish |
| --- | --- | --- | --- | --- |
| Range of the pitch, half tones | 10.7 | **9.4** | 10.5 | 10.3 |
| The same in warnings | 11.5 | **8.3** | 11.5 | 10.1 |
| The same at victory | 12.4 | **10.5** | 12.2 | 12.1 |
| Range of the energy, dB | 24.1 | 22.0 | 20.6 | 22.7 |

Arabic has the smallest range of pitch in every group, and most of all in warnings, where feeling is needed most. The difference is real but not huge: the words are the larger part of the fault.
