# The game in other languages

The texts of the game stand in English in the code. For every other language there is one table that says the same in that language: Arabic, Spanish, Portuguese, Turkish, Chinese, German, French, Russian, Ukrainian, Japanese, Korean and Persian.

## How to write a text in the code

| In the code | In the table | For |
| --- | --- | --- |
| `T("Settings")` | `"Settings"` | A text without places |
| `T($"{won:N0} won, {lost:N0} lost")` | `"{0} won, {1} lost"` | Numbers and names in it. The places are counted from 0, and the table can put them in another order |
| `P(saves, $"{saves} save", $"{saves} saves")` | `"{0} saves"`, with one text for each form | A number of things. English has 2 forms, Arabic 6 |
| `T("Close", "door")` | `"Close#door"` | An English word that means two things. `T($"..", "door")` and `P(n, one, many, "door")` too |
| `N("Guard")` | `"Guard"` | A list that is made once, when the program starts. Whoever shows it writes `T(name)` |

- A whole sentence is one text. Never put a sentence together from pieces: other languages have another order.
- A name that is put into a sentence is looked up by itself: `T($"Order {type.Name}")`.
- What the player does not read (names of files, of nodes, of settings in the file) stays without `T`. When `tools/check.py` takes it for a text, write `// no text` behind the line.
- Texts of the libraries in `src/` and of `data/` stay as they are. The game gives them to `T` when it shows them.
- A text that is missing in a table is shown in English.

`tools/check.py` finds texts that are missing in a table, not used any more, have other places than the English, or go around `T`. `tools/languages.py missing ar` prints what is missing, ready to be filled in.

The parts `languages`, `languages2`, `languages3` and `languages4` of the self-test open every page in every language (each takes every fourth), with the usual and the largest letters, and a match with every page of the build menu. It finds texts that are missing, too long, or over each other: `PARTS=languages tools/selftest.sh 1600x900 --shots=FOLDER` keeps the pictures too.

**A woman or a man.** Five of the ten commanders are women; `data/commanders/commanders.csv` says who. Many languages have a word of their own for a woman, so a text about one commander is asked for twice: `commander.Woman ? T("Enemy commander", "woman") : T("Enemy commander")`. English and the languages without the difference give both the same words. The game does not know whether the name of a unit is "he" or "she" in a language. So the state of a single unit is written without either: "خارج الخدمة", "Fuera de servicio", "Hors service", not "معطَّل", "Apagado", "Coupé".

## How to add a language

1. A line in `Language.All` (`game/Language.cs`): its id, what its people call it, which form goes with which number, and the font when Barlow does not have its letters.
2. The table `game/languages/ID.json`. The parts in it are only for order.
3. A font with only the letters that are needed: a line in `tools/fonts.py`. Barlow stays in front of it, so digits and Latin names look the same in every language.
4. What the voices say: `game/languages/voices/ID.json`, the name of each file and its words.
5. Voices, if there are any: `game/sounds/ID/` with the same names of files as the English ones. Not all of them have to be there. Another language never stands in for a line that is missing:
   - A crew says another line for the same action. Has it none, it says one for the nearest action: `move`, else `select`.
   - The announcer takes another line for the same news, else the one that the list of announcements names for it, else he is silent. A commander is silent too. What stands on the screen stays.
   - What is written is always what is really said. The same holds for the English files.
   - English, Arabic, Spanish, Portuguese, Turkish and Chinese have voices since December 27, 2026. Which lines are still missing or weak, and how to go on, is in `tools/sounds/voices/later/`.
   - `tools/languages.py voices ID` lists what is missing. `tools/check.py` only finds a wrong name or a wrong format.
6. `Complete: true` when nothing is missing any more. From then on a new player whose computer speaks the language begins with it.

## From right to left

- **Menus** turn by themselves: Godot mirrors rows, columns and margins. What a menu draws by itself begins with `Look.Turn(this)`.
- **In a battle** every panel stays in its place, but the build menu fills from the right: pages, tools and pictures (`BuildMenu.FromStart`), because two players who did not know the game looked for the first picture there. What is inside a panel turns: `Look.Turn(this, box)`, and `Look.Straight(this)` when something else follows. Letters, icons, photos and flags are never mirrored by it. For other pictures there is `Look.Unmirrored`.
- **The battlefield and the small map are never mirrored.**
- **Numbers and Latin names** inside an Arabic line keep their own order. `T` takes care of it, also for "3 / 8", "+25%" and "1:30".
- **Digits** are 1 2 3, not ١ ٢ ٣. Keys have the names that stand on the keyboard.

## Keys

Keys count by their place, not by the letter that they write, so everything works with an Arabic layout too. Only names that are typed, for a save, use the letters.

## Arabic

**The mix**, decided by the owner: simple Standard Arabic on the screen, in short living sentences as good strategy games write them. Everything that is spoken (announcers, crews, commanders, story) is native Egyptian, and so are its written words. The new spoken lines come into the game together with their recordings; until then the old ones stand there. See [arabic.md](arabic.md).

**The font** is Cairo (OFL). It was compared with IBM Plex Sans Arabic, Noto Kufi Arabic, Tajawal, Readex Pro, Almarai and Changa at the sizes of the game. It has strong headlines beside Barlow Condensed, and it stays clear at 13 points.

**One name for one thing:**

| English | Arabic | Not |
| --- | --- | --- |
| vent | نبع، ينابيع | فتحة، منفس |
| unit | وحدة | |
| vehicle | مركبة | آلية |
| tank | دبابة | |
| ship | سفينة | مركب |
| aircraft | طائرة | |
| drone | مسيّرة | درون |
| soldiers, infantry | المشاة | العسكر |
| building | مبنى | منشأة |
| main building | المبنى الرئيسي | |
| defence, turret | دفاع، برج | |
| (big) weapon | سلاح | |
| strike | ضربة | |
| Ebb, Flood | جَزْر، مَدّ | |
| the sea rises, falls | البحر يرتفع، ينحسر | |
| a sea that stands still | مَدّ دائم، جَزْر دائم | |
| high water, low water (spoken) | ارتفع البحر، انحسر البحر. Egyptian: المية عليت، المية نزلت | |
| the four phases on the clock | جَزْر، البحر يرتفع، مَدّ، البحر ينحسر. One system with the voices: "ينحسر" while it falls, "انحسر البحر" the moment جَزْر begins; "يرتفع" while it rises, "ارتفع البحر" the moment مَدّ begins | |
| flats, low ground | القاع، قاع البحر | |
| base | القاعدة | |
| build menu | قائمة البناء | |
| small map | الخريطة الصغيرة | |
| save (a match) | حفظ | |
| match | مباراة | لعبة، مواجهة |
| Commander | أيها القائد. Egyptian: يا سيادة القائد. Crews: يا فندم | |
| Harbour Control | قيادة الميناء | |
| ally, enemy | حليف، عدو | |
| rules of a match | القوانين | قواعد, which are bases |
| survival | صمود | |
| king of the harbour | ملك الميناء | |
| daily challenge | تحدي اليوم | |
| powers (of a commander) | دعم القيادة | القدرات, which are the abilities of a unit |
| power (of the base) | الكهرباء, as the voices say كهربا | الطاقة |
| extractor (on a vent) | مضخّة | مستخرج, which is a paper from an office |
| with bases, vents only (kinds of match) | حرب القواعد، حرب الينابيع | مباراة قواعد, which reads as a match of rules |
| costs less | أرخص {0}% | خصم, which is an opponent |
| voices, sounds | الكلام، الأصوات | |
| if | إذا | إن |
| sea legs | ركائز | |
| announcer | المعلّق | |
| attack-move | تقدّم وقتال | |
| key places | المواقع الاستراتيجية | |
| medals | أوسمة | ميداليات |
| engineers, of both sides | المهندسون | الفنّيون |
| the four stances | مطاردة، حراسة، ثبات، عدم إطلاق النار | |
| graphics | الرسومات | الرسوم, which are fees |
| vents of a map | "نبع" and one or two words of the place, at most 22 letters. In the sea: "نبع الغراب البحري" | نبع بحر الغراب |
| replay | تسجيل، التسجيلات | إعادة, which is a restart |
| lighthouse | الفنار, everywhere: the place to capture, the unit Pharos and Station Eleven | المنارة |
| courier, stove, lamp (missions) | المندوب، الدفاية، اللمبة: the spoken words, one thing has one name | المراسل، المدفأة، الفانوس (stays in names of places) |
| unfold, fold up (a base) | نشر، طيّ | فتح |
| under your control (a unit) | تحت أمرك | |
| hold (a button) | ضغطة طويلة: ... | ضغط مطوّل |
| within, range (metres) | في نطاق {0} م، المدى {0} م | ضمن {0} م |

**Style**

- To the player directly, in the imperative or with "أنت": "اختر دولتك", not "يرجى اختيار الدولة". Never "قم بـ" with a noun, never "تم" with a noun when a verb is there.
- A button is one or two words. An order is a noun or an imperative, the same kind in one row.
- Names of units stand for their sense, not for the English sound, and are short: at most 15 letters. In the build menu a unit has room for about 12: the self-test says which are too long. They are quoted as they are, so a sentence around a name must be right for a man, a woman and many: "الجاهز الآن: {0}", not "{0} جاهز".
- A sentence with a name in it often needs a colon: "تحت النار عند {1}: {0}". The name always comes in the same form.
- Marks above letters only where a word could be read in two ways, and for a doubled letter where it helps.
- Punctuation is Arabic: ، ؛ ؟

**Who has read it:** the owner, who grew up with Arabic, has seen pictures and likes it. Nobody has read all of it yet.

**Still open**

- Most crews have one set of voices for all countries, so they speak Standard Arabic for a player of Egypt too. The announcer, the crews of Egypt's own units and the commander speak Egyptian.
- Names that the game suggests for a save stay in the language in which they were saved.

## The missions

They are a story, so they are written anew in each language and not translated. Read the whole mission and the `mood` of a line in `data/missions/` before you change one.

- **Station Nine** speaks like the announcements of an old railway station: complete, polite, a little out of date. It says "Sie", "usted", "vous", "вы", and in Japanese ～いたしました, also where everybody else is closer to the player. Its jokes are sentences that everybody knows from a counter: "Facilitem o troco", "Merci de faire l'appoint", "お釣りのないように".
- **Loretta and Hatem** speak as in their other lines. In Arabic Hatem speaks Egyptian, Loretta does not. In Japanese he says 俺 and she says わたし.
- **The Mount** has the name that the map has in that language: Monte, Kaya, 孤山, Klosterfels, Mont, Гора, 僧院島, 바위섬, کوه.
- **The mast** is a mast where the word fits a tower of steel. In Chinese, Japanese and Korean it is 铁塔, 鉄塔, 철탑.
- A line is at most three lines on the card, about 100 Latin letters. A goal has room for about 40 letters beside its clock.
- **Nine Arms** are the arms of a river, so the word is that of rivers where the language has one: 九河, рукава, 九つの川, 아홉 물길, شاخه.
- **Station Ten** is a child: short sentences, very proud, never rude. In Japanese it says わたし and ～だよ, in Korean 저 and ～요. It calls the player and the others "you" as a child does.
- **Gleb** says as little as possible, never "please" before the end. In Korean he speaks as older men do (～소, ～오), in Japanese he says 俺 and ～だ. **Henning** is formal and correct also when he is angry: usted, vous, вы, です. To Station Ten both say "du", "tú", "tu", "ты".
- **"Did I do well?"** comes in every mission of Station Ten, and at the end somebody says "Well done". Both must be the same words, or the end does not work:

| | The question | The answer |
| --- | --- | --- |
| Arabic | هل أحسنت؟ | أحسنتِ |
| Spanish, Portuguese | ¿Lo hice bien? Mandei bem? | Lo hiciste bien. Mandou bem |
| Turkish, Chinese | Başardım mı? 我做得好吗？ | Başardın. 你做得好 |
| German, French | Hab ich das gut gemacht? C'était bien ? | Gut gemacht. C'était bien |
| Russian, Ukrainian | Я молодец? Я молодець? | Молодец. Молодець |
| Japanese, Korean, Persian | よくできた？ 저 잘했어요? کارم خوب بود؟ | よくできた. 잘했다. کارت خوب بود |

- **"Go away"** (Trial Day) is said again in Hide and Seek, word for word. **"It begins with an S"** names the first letter of the word for "sorry" of that language, which Gleb says right after it: change both together.
- **"Exact change, please"** is what the old machine says in The Toll, and once more in its sleep.

- **Station Eleven** has one word, "Home", and Ten takes it for "good evening" or "fire". In Japanese the word is おかえり, what one says to somebody who comes home, because 家 would only be a building. In short it is "Eleven": la Once, On Bir, 十一号, 第十一, 11호.
- **Ryu** says little and keeps her distance: usted, vous, вы, です, 합니다. Hatem and Ten say "tú", "du", "tu", "ты" to her. **"It was approved"** is her old joke from `data/commanders/lines.csv`. She says it twice in Station Eleven, and the words must stay the same.
- **The label** on the box, "for whoever comes home last", comes back at the end of the last mission and in its title. It must not tell that it is a woman.
- **The stove** is one that heats a room, not one for cooking: Ofen, poêle, печка, 난로. Only Portuguese says fogão, because estufa is a greenhouse there.

**What a native reader should look at:** whether the jokes work, above all "They like walls", "It has tracks" and "Eight masts are open". After a change run `python3 tools/sounds/voices/missions.py`: it writes the list for the voices.

## Station Twelve

Everybody in it is known by the way they speak, so each language has its own words for them. Read [station-twelve.md](station-twelve.md) first.

| Language | The grandmother and her sister | The fisherman | The tea seller | The good cabinet | On the door |
| --- | --- | --- | --- | --- | --- |
| Spanish | Abuela Anisa, Karima | Patrón Awadein | Sésamo | la vitrina buena | Empuje |
| Portuguese | Vovó Anisa, Karima | Mestre Awadein | Sésamo | a cristaleira | Empurre |
| Turkish | Enise Nine, Kerime Nine | Avadin Reis | Susam | vitrin | İTİNİZ |
| Chinese | 阿妮萨奶奶, 卡丽玛奶奶 | 船老大阿瓦丁 | 芝麻 | 玻璃柜 | 推 |
| German | Oma Anisa, Karima | Käpt'n Awadein | Sesam | die gute Vitrine | Drücken |
| French | Mamie Anissa, Karima | Raïs Awadein | Sésame | le beau buffet | Poussez |
| Russian | бабушка Аниса, Карима | капитан Авадейн | Сезам | сервант | От себя |
| Ukrainian | бабуся Аніса, Каріма | капітан Авадейн | Сезам | сервант | Від себе |
| Japanese | アニサばあちゃん, カリマばあちゃん | アワディン船長 | ゴマ | とっておきの食器棚 | 押す |
| Korean | 아니사 할머니, 카리마 할머니 | 아와딘 선장 | 참깨 | 장식장 | 미시오 |
| Persian | ننه انیسه, ننه کریمه | ناخدا عوادین | سمسم | بوفه | فشار دهید |

- **The tea seller has the name of the fairy tale.** "Open, Sesame!" is answered by "Yes? How many sugars?", so his name must be the word that people there say to the cave.
- **The law of the chairs** has the custom of each country: towels do not count (German, Ukrainian), a beach cloth does not count (Portuguese), a book does not keep a seat (Chinese), a blue sheet does not count (Japanese), a bag does not count (Korean), "I was standing here" does not count (Russian).
- **What a waiter shouts** in mission five is what waiters shout there: "Heiß und fettig!", "Chaud devant !", "Değmesin! Yağlı boya!", 借过借过, 後ろ通ります, "نسوزید! آبِ جوش!".
- **The bill** goes on the "Deckel", the "ardoise", the "defter", ツケ, 외상.
- **"Sit!"** is what one says to a dog, where the language has a word for that: Sitz! Assis ! Сидеть! Сидіти! おすわり！
- **Golnar** keeps every form of politeness: taarof in Persian (بنده, قدم رنجه فرمودید), わたくし and ～ですわ in Japanese, "Aman efendim" in Turkish.
- **In Persian the villagers speak spoken Persian**, Golnar and the goals written Persian. It is the same as in Arabic.
- In Persian the fisherman is written عوادین and not عوضین, because that looks like an insult there.

**A native reader should look at:** the call "سمسم، باز شو" (many know it as "سسمی باز شو"), "jalar" in Spanish (good in America, odd in Spain), "Käpt'n" for a fisherman on the Nile coast, and the names of the springs in Russian and Ukrainian, which are very short.

A reader for each language, who had not seen the English, read the scenes once before the repair and gave points: German and Spanish 91, Ukrainian 90, Turkish, Chinese and Russian 88, Persian, Japanese and Korean 87, French and Portuguese 86. The readers are programs like the judges below. After the repair nobody has read them again.

## Sharp battles

- Each has one line, and it is a joke. It is told anew in each language. "The raiders never read the tide table", "But they can carry" and "Nobody there ever looks down" are hints: they may not say more than the English does. The trick itself stands in [sharp-battles.md](sharp-battles.md) and never in a text.
- The title is short, like that of a chess puzzle, and the list has room for about 16 letters. "Give and Take" is the saying that each language has for it: Donnant donnant, Toma y daca, Al gülüm ver gülüm, 주거니 받거니.
- What a star is for stands beside a number, so it has no word that would have to agree with it: "عودة الشاحنات", "Довести грузовики", not "four trucks".

## Matches together

The words of a table where friends meet, short and warm: the host is the one who invites (Gastgeber, anfitrión, hôte, хозяин, 房主, 방장).

- **"Ready"** of a person has a text of its own, `"Ready#person"`. The other one is about a building or a power, and that is another word in Portuguese, Japanese and German.
- **Nobody knows whether a player is a woman or a man.** So the state is written without either: "ليس بعد", "Aún no", "Noch nicht", "Ещё нет". The one who is missing is named after a colon or a verb: "بانتظار: {0}", "Falta {0}", "Ждём: {0}".
- "A COMPUTER PLAYS FOR", "IS BACK" and "HAS LEFT" stand above the name of the player and are read together with it.

## The drawn coast, and survival with friends

- **The brushes are one or two short words**, because they stand beside a picture. Russian and Ukrainian say "the deep" for the deep sea, and "start" is enough for the start place.
- **The second line of the wave panel is read in a second**, so it has no sentence where a language is long: "Main attack: Lena". Turkish, Russian, Ukrainian, Chinese and Korean put the name behind a colon, so that it needs no ending.
- **"Take this side" is what the player says to the others**, not what the game tells him: "This side is mine".
- **"Given" is "Help"** in the eleven languages, and Arabic keeps the verb.
- For a native reader: the word for the base vehicle (Russian "передвижная база", Japanese 基地車両, Persian "خودروی پایگاه"), and "Most come for one".

## Missions with a friend, and the war together

- **What each of two does** stands at the table as a few words with a noun or in the third person: "Boats and the west gate", "Holds the lever". It is not an order. The goals in the match are orders, in the same form as those of the missions for one.
- **A goal is read in two places:** in its own line, and smaller in the line of the friend. The self-test (`SelfTest.LanguagePairs.cs`) measures both beside a clock.
- **Nobody knows who the two are.** Where a language would need a woman or a man for "our friend", it says "the other half of us" or "ours at the gate". Japanese and Korean say "over there" for the other person.
- **Loretta, Hatem, Gleb and Ryu speak to each other as in the missions for one:** Hatem says "tú", "tu" or "ты" to Ryu, and stays polite with Loretta where he was before.
- For a native reader: the "walkers" of The Mount (Russian "шагоходы", Japanese 歩行兵器), and the "office gun" of First Shift (Russian "казённая пушка", Japanese お役所の大砲).

## The controller

It is called what players call it: ذراع التحكم in Arabic, Control, Controle, Oyun kolu, 手柄, Controller, Manette, Геймпад, コントローラー, 컨트롤러, دسته. The sticks are عصا, stick, analógicos, çubuk, 摇杆, стики, スティック, 스틱, آنالوگ.

While a controller is in use, `game/Pad.Words.cs` puts the sign of the button in the place of "click", in each language. A new text that names a click needs a form that this file knows; the test `padmenus` finds the ones it does not.

## Spanish, Portuguese, Turkish and Chinese

Spanish is that of Latin America, Portuguese that of Brazil, Chinese is simplified. The measure is the Arabic: short living sentences, never word for word.

| English | Spanish | Portuguese | Turkish | Chinese |
| --- | --- | --- | --- | --- |
| vent | fumarola | gêiser | kaynak | 热泉 |
| base | base | base | üs | 基地 |
| low water, high water | marea baja, marea alta | maré baixa, maré alta | sular çekik, sular yüksek | 低水位, 高水位 |
| the sea comes, leaves | sube el mar, baja el mar | maré sobe, maré desce | deniz geliyor, deniz çekiliyor | 涨潮中, 退潮中 |
| sea legs | pilotes | palafitas | deniz ayağı | 支架 |
| match | partida | partida | maç | 对局 |
| your record | historial | histórico | karne | 战绩 |
| survival | supervivencia | sobrevivência | hayatta kalma | 生存战 |
| king of the harbour | rey del puerto | rei do porto | limanın kralı | 港口之王 |
| daily challenge | desafío diario | desafio diário | günün görevi | 每日挑战 |
| powers | poderes | poderes | güçler | 能力 |
| settings | ajustes | opções | ayarlar | 设置 |
| big weapons | superarmas | superarmas | süper silahlar | 超级武器 |
| attack-move | avanzar atacando | avançar lutando | hücum | 攻击移动 |
| wall | muro | muro | duvar | 围墙 |
| lay mines | colocar minas | colocar minas | mayın döşe | 布雷 |
| escort, guard | escoltar, guardia | escoltar, guarda | eşlik et, nöbet | 护卫, 警戒 |
| ally | aliado | aliado | müttefik | 盟友 |
| to the player | tú on the screen, usted from the voices | você | siz | 你 |

The Chinese font has only the signs that the texts and the voices use. After a change of a Chinese text run `tools/fonts.py zh FOLDER` again, with the folder of the original font.

**What a native reader should look at**

- All four: names of units and of vents. They stand for the sense and were chosen freely.
- All four: names of the upgrades. They say what the upgrade does (Blast Plates is "reactive armour").
- Spanish: "tú" on the screen beside "usted" from the announcer; words that differ from country to country ("computadora", "mouse"); Perforador (Beeline), Pez volador (Ricochet), Lumbre (Hearthlight), Cepo (Snare).
- Portuguese: Lareira (Hearthlight), Laço (Snare), "Sem grana", and "{0} V, {1} D" for won and lost.
- Turkish: "karne" for the record of the player is playful, "sicil" would be the dry word; Kuş Uçuşu (Beeline) may sound like an aircraft.
- Chinese: "雷" for mines on land and in water; 九连环战舰 (Ninelink), 伦吉母船 (Lenj, by its sound).

## German, French, Russian, Ukrainian, Japanese, Korean and Persian

These have texts and no voices yet: the player hears English, and the lines are written in his language.

| English | German | French | Russian | Ukrainian |
| --- | --- | --- | --- | --- |
| vent | Quelle | geyser | гейзер | гейзер |
| base | Basis | base | база | база |
| low water, high water | Ebbe, Flut | marée basse, marée haute | отлив, прилив | низька вода, висока вода |
| the sea comes, leaves | Meer kommt, Meer geht | la mer monte, la mer descend | вода идёт, вода уходит | море прибуває, відходить |
| sea legs | Stelzen | pilotis | сваи | палі |
| match | Partie | partie | матч | матч |
| your record | Deine Bilanz | palmarès | статистика | літопис |
| survival | Überleben | survie | выживание | виживання |
| king of the harbour | König des Hafens | roi du port | царь гавани | цар гавані |
| daily challenge | Tagesaufgabe | défi du jour | задание дня | завдання дня |
| powers | Kräfte | pouvoirs | способности | здібності |
| settings | Optionen | options | настройки | налаштування |
| big weapons | Superwaffen | superarmes | сверхоружие | суперзброя |
| attack-move | Vorstoß | avance offensive | наступление | наступ |
| wall | Mauer | mur | стена | мур |
| lay mines | Minen legen | poser des mines | ставить мины | мінувати |
| escort, guard | Geleit, Wache | escorter, garde | эскорт, охрана | супровід, варта |
| ally | Verbündeter | allié | союзник | союзник |
| to the player | du | vous | вы | ви |

| English | Japanese | Korean | Persian |
| --- | --- | --- | --- |
| vent | 間欠泉 | 분출구 | چشمه |
| base | 基地 | 기지 | پایگاه |
| low water, high water | 干潮, 満潮 | 간조, 만조 | آب پایین، آب بالا |
| the sea comes, leaves | 上げ潮, 下げ潮 | 밀물, 썰물 | آب می‌آید، آب می‌رود |
| sea legs | 高床 | 지지대 | پایه‌ی دریایی |
| match | 対戦 | 게임 | نبرد |
| your record | 戦績 | 내 전적 | کارنامه |
| survival | 防衛戦 | 생존전 | بقا |
| king of the harbour | 港の王者 | 항구의 왕 | سلطان بندر |
| daily challenge | デイリーチャレンジ | 오늘의 도전 | چالش روز |
| powers | 能力 | 능력 | توانایی‌ها |
| settings | 設定 | 설정 | تنظیمات |
| big weapons | 超兵器 | 전략 무기 | ابرسلاح |
| attack-move | 攻撃移動 | 공격 이동 | پیشروی رزمی |
| wall | 防壁 | 방벽 | دیوار |
| lay mines | 地雷敷設 | 지뢰 매설 | مین‌گذاری |
| escort, guard | 護衛, 警戒 | 호위, 경계 | اسکورت، نگهبانی |
| ally | 同盟軍 | 동맹 | متحد |
| to the player | です/ます, no pronoun | 합니다/하십시오, no pronoun | شما |

The fonts: Sofia Sans for Russian and Ukrainian, with its narrow letters in titles, because it stands closest to Barlow. Noto Sans JP and KR, cut like the Chinese one: run `tools/fonts.py` again after a change of a text. Persian has the font of the Arabic.

**What a native reader should look at**

- All seven: names of units and of vents were chosen freely, for their sense.
- All seven: names of the upgrades. They say what the upgrade does (Blast Plates is "reactive armour").
- German: "Watt" for low ground on every map; Neuntöter (Shrike), Funkstille (Hush), Schneise (Beeline).
- French: Fine Lame (Blade Dancer), Boutefeu (Stoker), Collet (Snare); "Bleu" is the rank of a new crew.
- Russian: Зерцало (Mirror Tank), Тихоня (Hush), "Юнит" for unit.
- Ukrainian: "літопис" for the record is playful; Улан (Skiff Lancer), Навпростець (Beeline).
- Japanese: 地雷 for mines, also those in the water; ダウ母船 (Lenj), 兵馬俑ロボ (Clay Guard).
- Korean: "본진" for the vents at home is speech of players; 물수제비 (Ricochet), 다우 모선 (Lenj).
- Persian: "کف دریا" for low ground, also in fields; خدنگ (Mule), پارازیت (Static), چراغ خانه (Hearthlight).

## Who has read it

A judge is a fresh helper program that reads all texts of one language as a player of that country, without the English beside it. It gives points (100: a good native game writer, 90: the work of a big studio, 80: good, now and then one feels the translation, 70: understandable, 50: a machine) and names the 30 worst texts. They are repaired, it reads the repaired lines once more, and names some more. **It is no person:** nobody who grew up with one of these eleven languages has read all of it yet.

| Language | As a player of | First points | After the repair | Day |
| --- | --- | --- | --- | --- |
| Spanish | Mexico | 84 | 88, and 16 more lines repaired after that | December 29, 2026 |
| Portuguese | Brazil | 84 | 87, and about 18 more lines repaired after that | December 29, 2026 |
| Chinese | mainland China | 84 | 87, and 20 more lines repaired after that | December 29, 2026 |
| Russian | Russia | 83 | 87, and about 29 more lines repaired after that | December 29, 2026 |
| German | Germany | 88 | 90, and about 30 more lines repaired after that | December 29, 2026 |
| French | France | 85 | 88, and 19 more lines repaired after that | December 29, 2026 |
| Turkish | Turkey | 82 | 86, and 25 more lines repaired after that | December 29, 2026 |
| Ukrainian | Ukraine | 85 | 88, and 20 more lines repaired after that | December 29, 2026 |
| Japanese | Japan | 82 | 85, and about 20 more lines repaired after that | December 29, 2026 |
| Korean | South Korea | 82 | 86, and about 24 more lines repaired after that | December 29, 2026 |
| Persian | Iran | 83 | 87, and 20 more lines repaired after that | December 29, 2026 |

Arabic is not in the table: the owner reads it himself.

**What they found again and again:** the pages of the graphics test ("points of the screen" for pixels; now "resolution" in all languages), "table" for the room of an online match, one thing with two names, and jokes that lost their word (the submarine Clean Shirt is a shirt, so the word beside it is that of a shirt). In Russian the name Courvallon had a swear word in it: it is Кервалон now, in Ukrainian too. What keeps most of them below 90, say the judges: short chopped sentences of the commanders, and rivals who often use the same frame ("my report says", "I shall remember").
