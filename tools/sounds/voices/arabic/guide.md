# How to write Arabic for this game

For everybody who writes or judges. Read [words.md](words.md) as well, before a spoken line.

## Spoken lines

1. **The writer never sees the English.** He gets the situation: who, how old, which temper, what has just happened, what must be understood, how often it is heard, how long it may last. He writes three ways to say it: what would a real Egyptian in this place shout or mutter? The best is taken.
2. **The first word carries the feeling** and is the answer. No warming up.
3. **Short.** Of the four or five answers of a crew to a click at least three are two to four words, under 1.3 seconds: they are heard hundreds of times. The long funny one is the exception. Warnings begin with what matters (المية جاية!) and last 2.5 seconds at most, about 26 letters. The answers of one action sound like one person on one day. News that comes often (building ready, cancelled, unit lost) 1 to 4 words, warm but plain: it is heard ten times an evening, so no big joke.
4. **A warning says the danger, then what to do,** in words that nobody can mishear: المية, العالي, عشر ثواني.
5. **Funny through character,** not through jokes that stand alone. The best ones are half a complaint.
6. **Within one person no two lines have the same build,** and no word becomes a tic. يا ولاد belongs to the mother of Alexandria alone, يا رجالة to the sergeant.
7. **Different people, different speech.** Cover the name: one must still know who it is.
8. **Everything that is spoken is native Egyptian,** the commanders and the story too, as in the great Egyptian dubbing: a Russian admiral speaks Egyptian there as well, with an own temper, own words and an own rhythm. Would somebody in Cairo or Alexandria say exactly this, in this moment, today? No Standard Arabic with Egyptian words in it: no سوف, لقد, نحن, ليس, هذا, أيها, لا تفعل; `native.py` finds them. Solemn words only from somebody who plays at being solemn. The spelling is the usual one: ق stays ق, تلاتة, ده, كده, هـ for the future, ماتخافش in one word.
9. **"..." is a real stop** before the turn of the line, at most one in a line. "!" only where a person raises the voice.
10. **Vowel signs** only on a word that could be read wrongly, and on the gender of إنتَ / إنتِ.
11. **Never:** religion and oaths (والله, إن شاء الله, الحمد لله, يا رب, يا ساتر, ماشاء الله), curses, double meanings, nations as a joke, real wars, politics, insults for a job, a region, a woman or a man. No whole line from a film or a song.
12. No smell of translation. Test: would a person say this if the game had been made in Cairo?

**Marks** (1 to 10): a real person says it, feeling in the words, right for the character, understood at once in noise, funny or touching where it should be, no smell of translation. The whole is not above the middle of the two lowest. 9 = on air as it is. What has less is written again.

**Two blind judges.** One gets only the line and must say who speaks, what has happened and what is felt; if he cannot, the line has failed. One looks for any trace of a translation. They are of different generations, and what one of them would not say is written again.

## Texts on the screen

1. Simple, modern Standard Arabic, as in the best Arabic games and apps. Say what the text does, not what the English says. Short beats complete.
2. **Buttons and titles:** a noun or a verbal noun, one or two words, the same kind in one row (حفظ, إلغاء, متابعة). **Orders to the player:** a clean imperative (اختر, ابنِ). Never يرجى, never قم بـ, never تم with a noun when a verb is there, no passive where somebody does it.
3. The same word for the same thing: the table in docs/languages.md, chapter "Arabic". Change a word of the table only everywhere at once, so propose it, do not do it.
4. Numbers: all six forms where the entry has six (zero, one, two, few 3-10, many 11-99, other), each a right sentence: "مركبة واحدة", "مركبتان", "{0} مركبات", "{0} مركبة". No digit where Arabic says it in the word.
5. Names that are put into a sentence can be a man, a woman or many: use a colon or a form that fits all.
6. Not longer than the text that stands there now, where it is a button, a title, a name or a label: the room is small. Sentences may grow by a tenth at most.
7. {0}, {1} stay, each one exactly once, in any order. Line breaks and signs stay.
8. Arabic signs ، ؛ ؟, digits 1 2 3, hamza, ة and ى right. Vowel signs only against misreading.
9. Jokes are written anew. A joke that needs English gets another one with the same effect.
10. What is good already stays as it is. A change must be clearly better, not just different.
