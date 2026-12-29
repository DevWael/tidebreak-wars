# Writing Egyptian (Cairo) Arabic for speech programs: spelling, programs, emotion

Research date: 29 December 2026. No audio was generated or heard: every ranking below comes from a cited test or a maker's page, not from my ear.
Evidence marks: **[Sn]** = page or paper I opened (list at the end). **[snippet]** = seen only in a search result. **[own]** = own knowledge or judgement, to be checked with a native listener.

## 0. The seven things that matter most

1. **"Arabic supported" does not mean Egyptian.** In a blind test with 18 native listeners, the open model with one of the lowest word-error scores was rated 1.96 of 5 for sounding Egyptian; the better one got 3.83. The bad one said ج as "g" in only 20% of cases (real Egyptian speech: 92%) and often kept q for ق. [S1]
2. **An automatic transcript check cannot hear the dialect.** Per clip, character error had no link with the Egyptian rating (correlation 0.03). A transcript check finds missing words. It does not find a Gulf or formal accent, nor a number read the formal way. [S1]
3. **Write real Egyptian, not formal Arabic.** The voice reads what is written; an Egyptian voice given formal text gives formal speech with an Egyptian colour. [S2, S3]
4. **Write numbers as Egyptian words.** Digits were the largest error source for every system tested. [S1]
5. **Add vowel signs only where a word can be read two ways,** then listen. [S3] (section 1.3 for the evidence on both sides)
6. **Best-supported order to audition:** ElevenLabs v4 with a library voice tagged Egyptian; Gemini 3.8 Flash TTS (Egyptian Arabic listed by Google); then Fish S3 Pro and HAMSA (`egy`). The order is my judgement [own]: no independent test of these current versions against each other was found.
7. **Liveliness needs several takes and a selection.** Pitch variance is a documented selector for the more expressive take, but it does not judge whether the acting is right. [S20, S21]

## 1. Spelling

### 1.1 Rules, sound by sound

CODA* is the scholarly spelling convention for Arabic dialects [S4]. It keeps the etymological letter where the change is regular. It was made for language processing, **not tested as TTS input**. Popular Egyptian spelling differs in places. For TTS I recommend popular spelling where the two differ, because models learn mostly from ordinary online text and automatic transcripts [own].

| Matter | What the sources say | Advice for TTS |
|---|---|---|
| **ق** | Cairo says a glottal stop; CODA still writes ق: قالوا, بيقولوا, برتقان [S4]. The q stays in religious words and in the root th-q-f (culture) [S5] | Write **ق**. Do not write ء by default. Two everyday exceptions: **أوي** ("very") is normal popular spelling. If one voice keeps saying q in one word, try the ladder in 1.4 |
| ق that stays q | القرآن, ثقافة [S5]; القاهرة with q [S5]; قانون 'law' said with q, against 'anuun, the instrument, with a glottal stop [S5] | Keep a word list; a listener must check these in the other direction (the machine may wrongly drop the q) |
| **ج** | Cairo "g", written ج [S4] | Write ج. Do not write غ or ق, and avoid گ. If the voice says "j", **change the voice**, not the text [own]. Foreign "j" as in jacket exists in loanwords [S5] |
| **ث** | Old words: t; later learned borrowings: s [S5]. CODA keeps ث for ثورة = sawra [S4] | Write **ت** where people say t (تلاتة, تاني, تعلب, اتنين). Keep ث in learned words; if the voice gives English "th", write س for that word |
| **ذ** | same split: d or z [S5]. CODA spells ده, دي, دول with د [S4] | Write **د** when said d (ده, دهب, ياخد); keep ذ in learned words (لذيذ, أستاذ); fall back to ز |
| **ظ / ض** | inherited: D; borrowed: Z [S5] | الضهر, ضلمة with ض; ظابط, ظروف with ظ (Z) |
| **Future ه / ح** | CODA has both, ha- as هـ and Ha- as ح, as two real pronunciations [S4] | Pick **هـ** and use it in all lines: هنروح, هعمل. Never write سـ or سوف |
| **Present بـ** | always بـ, whatever the sound change [S4] | بيقول, بنلعب, بتحب joined to the verb |
| **Negation** | CODA writes ما separate: ما قالش; but مفيش and مانيش joined [S4] | Joined popular form: **ماقالش, مفيش, ماتخافش / متخافش**. Final ش always. Separate ما invites a long "maa" [own] |
| **ة** | always written, also when said "t" before a possessive [S4]: here people usually write ت (عربيتي) | Noun end = ة. Never ه for a feminine noun |
| **ـه "him / his"** | one spelling for several sounds, incl. -u [S4] | شفته = shuftu. Do not write شفتو by default; it is a fallback if the voice says "-hu" |
| **ى / ي** | Egyptians often write final ى for ي; a machine may take على for علي [own] | Write final **ي** with dots for ii: فيّ, علي (the name), إلي; **ى** only for a: على, مشى |
| **Hamza** | hamza follows the sound; no hamza in انا, احنا [S4]. Words that start with a vowel run into the previous word; words with a true glottal stop (e.g. 'awi) keep it [S5] | انا / أنا both fine; stay constant. Write إيه, أهو, أيوه where the first vowel is unclear |
| **Shortened long vowels** | Long vowels shorten before two consonants and when unstressed; "he told me" 'aal + li → 'alli [S5]. The stress shift with -sh shortens too: shaafit → mashafitsh [S5]. CODA keeps the long letter [S4] | Keep the long letter: قالي, عايزة, ماشفتش. A machine may over-lengthen; then respell that word only (قلّي) |
| **Loanwords** | On one open model, writing English words in Arabic letters raised the Egyptian share from 71% to 79% on tuning lines; the later ablation showed no gain [S1] | Write names and English words in Arabic letters as Egyptians say them [S3] |
| **Doubling (shadda)** | an ordinary vowel sign, optional [S4] | The most useful sign: it separates وقف / وقّف, كلم / كلّم, درس / درّس [own] |

### 1.2 Numbers
- 7:30 is "seven and a half" in Cairo; the formal reading sounds foreign. "In most systems the number is not said the Egyptian way" [S1].
- Write: واحد, اتنين, تلاتة, أربعة, خمسة, ستة, سبعة, تمانية, تسعة, عشرة; حداشر, اتناشر, تلتاشر, أربعتاشر, خمستاشر, ستاشر, سبعتاشر, تمنتاشر, تسعتاشر; عشرين, تلاتين; مية, ميتين, تلتمية, ربعمية, خمسمية; ألف, ألفين [own; the same type of form is recommended in S1 and S4].
- Before a counted noun the short form: تلات بنات, خمس دقايق, عشر جنيه; after ten the noun is singular: خمستاشر يوم [own].
- Never leave digits, %, or the pound sign to the program's normaliser.

### 1.3 Vowel signs: help or harm?
**For signs**
- *Formal* Arabic, one model trained both ways: pronunciation 3.95 with signs, 2.53 without (5-point scale) [S6]. This is about a model trained on signed text, not about typing signs into a commercial program.
- An Egyptian open model, KemeTone: character error 11.10% with signs against about 14 to 15% without, on 12 lines, still marked as pending by its author [S7].

**Against full signs**
- Habibi was built to speak dialects without signs [S8].
- The automatic sign-adders are mostly for formal Arabic; on Gulf text one made a line worse [S7]. They will put formal vowels and case endings on Egyptian words [own].
- Microsoft's ar-EG voices already predict the vowels by themselves (maker claims 78% fewer word errors, Dec 2024) [S9].

**Rule:** plain text first. Add one sign, two at most, to a word that is truly ambiguous. Never add case endings (tanwin, final u/a/i) to Egyptian words, except fixed ones such as طبعًا, شكرًا, جدًا. Never use an automatic sign-adder without a human check. How ElevenLabs v4 and Gemini 3.8 treat signs in Egyptian text: **no test found**.

**Words machines are likely to misread without help [own]:** انت (inta / inti), كل (kull "all" / kul "eat"), وقف (wi'if / wa''af), جه (geh), بره (barra), لسه (lissa), كده (kida), حب (Habb / Hubb), علم (3ilm / 3alam / 3allim), درس, كلم, بقى (ba'a), ملك (malik / milk), شعر, قدم, عدى (3adda), يلا (yalla).

### 1.4 When one word stays wrong: repair ladder [own order; steps documented where marked]
1. Generate again (another take or seed).
2. Put it in a more Egyptian sentence (add ده, أوي, بقى, يا عم), or use another word.
3. Add one vowel sign or a shadda.
4. Respell that one word by sound: أهوة for قهوة, سقافة for ثقافة.
5. ElevenLabs **v4 accepts IPA between slashes**, e.g. `/ʔaːl/`; the maker says results vary by voice and phrase [S10]. No Arabic test found. Fish has phoneme markers [S14]; use for Arabic not confirmed.
6. Pronunciation dictionary with alias rules for names [S10].

**Do not respell ق as ء everywhere.** A hamza spelling is unusual (ءال, ألب), it creates new words (ألم "pain" for قلم "pen"), and it hides the word from the model. This is judgement; no published A/B test was found. Test it on 20 words before deciding.

Keep **two columns** in the list of lines: normal Egyptian text for the screen, and the text sent to the program.

## 2. Speech programs (state on 29 Dec 2026)

### 2.1 Services

| Program | Egyptian? | Controls for expression | Known weak points |
|---|---|---|---|
| **ElevenLabs v4** (`eleven_v4`; launched 28 Sept 2026 [S2b, S3]) | "Arabic" without a dialect setting; accent comes from the **voice** and the text [S2]. Library has Egyptian accents [S11] | Tags in `[ ]`: `[whispering]`, `[shouting]`, `[laughing]`, `[sighs]`, free descriptions such as `[low, gravelly voice]`; "..." for pauses. Only **stability** (default 0.5) and **similarity** (0.75); maker's preset for drama: **0.3 / 0.8** [S10, S12]. `seed` is best effort only; `previous_text` / `next_text` give context [S13]; the stitching page shows v4 and excludes v3 [S13b] | No style or speed slider, no SSML [S12]. A tag may be made into a sound effect [S10]. CAPITALS for emphasis do not exist in Arabic script [own]. In another language than the voice's own, v4 gives the native accent of the target language [S12b]: choose a truly Egyptian voice |
| **ElevenLabs v3** | Same. In the Habibi paper's listener test on Egyptian, v3 alpha **beat** Habibi: dialect 4.21 against 3.92, naturalness 3.99 against 3.68 [S8] (the paper's general "we beat it" claim does not hold for Egyptian here) | same tags; stability modes Creative / Natural / Robust, Robust follows directions less [snippet] | Very short prompts more unstable; maker advised over 250 characters for v3 [snippet] |
| **Gemini 3.8 Flash TTS** (`gemini-3.8-flash-tts`; release given as 22-23 Sept or 28 Oct 2026 [snippet, sources differ]) | **"Egyptian Arabic" is in Google's list**, also for Flash-Lite [S15]. Google points to Flash, not Lite, for regional dialects and acting [S15] | `speech_metadata.style` = short phrase for the whole turn ("angry tone", "speaking rapidly"); `<laugh>`, `<sigh>`, `<gasp>`, `<breath>`, `<short pause>` in the text. Text is read **word for word**. 30 ready voices, larger library, voice design from a description [S15] | Long "Director's Notes" from older models are now "the most common cause of voice drift" [S15]. Do not write "keep the same voice" [S15]. No Egyptian quality test of 3.8 found. A hint only: NotebookLM (Google) Egyptian audio had 0.27 q per ق against 0.07 in real speech, though ج was 93% right [S1] |
| Google Cloud TTS (older Gemini 2.5 / 3.1) | **ar-EG, GA** [S16] | `[shouting]`, `[whispering]`, `[short pause]`... | `[scared]`, `[curious]`, `[bored]` may be **spoken aloud** [S16]. Note: the older API uses `[ ]`, 3.8 uses `< >` |
| **Azure** | `ar-EG-SalmaNeural` (f), `ar-EG-ShakirNeural` (m), and in **preview** `ar-EG-Hoda:DragonLatestNeural` (f) [S17] | Style column for all three: **None** [S17]. HD voices have `temperature` 0 to 1, default 1.0 [S18] | HD style tags are stated for English content [S18]. Safe Egyptian reading, little acting. MAI-Voice-2.1: no Arabic voice in its table [S19] |
| **Fish Audio S3 Pro** | Arabic in the top language tier [S14]; Egyptian not stated | free `[ ]` directions, 64+ listed cues; place at sentence start; put real "ha ha" text after `[laughing]` [S14b] | Temperature and top_p have **no effect** on S3 Pro [S14]. Dialect depends on the voice [own] |
| **HAMSA** | dialect code **`egy`**, voices **Mariam, Samir** [S22] | v3 route: `emotion` = neutral, happy, excited, calm, sympathetic, sad, frustrated, angry, surprised, hesitant, tired, whispering; `casual: true`; `<pause_short>`. **Set `autoEmotion: false`**, or your choice can be overridden [S22b] | Which voices accept the style fields is not stated. No quality test found |
| **Munsit (Faseeh)** | voice filter has `egyptian`; but the synthesis `dialect` hint is only auto / emirati / fusha [S23] | `[excited] [happy] [calm] [serious] [sad] [fearful] [angry] [neutral]`; `<break time="500ms"/>`; stability, speed 0.7 to 1.2 [S23b] | Any other tag is **read aloud** [S23b]. Whether an Egyptian voice is in the catalogue: not confirmed |
| **Telnyx Bayan** | Egyptian speakers, e.g. Ahmed [S24] | speed only [S24] | 16 kHz sound, no emotion control [S24] |
| **Lahajati** | dialect list incl. Egyptian and performance styles, custom prompt mode [snippet; the docs page returned 404 to me] | same | not checked |
| **MiniMax 2.8** | Arabic, no dialect [S25] | emotion: happy, sad, angry, fearful, disgusted, surprised, calm, fluent, whisper; `(laughs)`, `(sighs)` in 2.8 only [S25] | dialect cannot be chosen |
| **Cartesia Sonic 3.6** | Arabic, no dialect found [S26] | reads feeling from the text | emotion tags **English only** [S26b] |
| **OpenAI** | Arabic in the list; voices optimised for English; `gpt-4o-mini-tts` takes instructions [S27] | instructions | **Shuts down 6 January 2027** [S27, S27b]. Do not start with it |
| **Hume Octave** | Arabic [snippet] | | API access ended 13 Nov 2026 [snippet]; Hume's current docs index lists no TTS [S28]. Do not use |
| Gradium | an Egyptian male voice, Amr [snippet] | unclear | not checked |

A vendor's own test (Luel, July 2026) put its Egyptian voice ahead of ElevenLabs v2/v3, Azure and NileTTS by automatic character error [S29]. It is the seller's test and uses the measure that S1 shows to be blind to dialect.

### 2.2 Open models

| Model | Finding |
|---|---|
| **VoxCPM2** (Apache-2.0, April 2026; 48 kHz) | Best **unmodified** open base in S1: ج 94% right, 0.09 q per ق, 3.83 of 5. Style in round brackets before the text, "(slightly faster, cheerful tone)"; voice design from a description [S30]. The **BA** package adds Egyptian numbers (non-commercial licence) [S1] |
| **NAMAA-Egyptian** (MIT, Chatterbox base) | 3.85 of 5; ج 95% [S1]. Its card admits missed ق and wrong numbers [S31] |
| Plain **Chatterbox** multilingual V2 / V3 | Reject for Egyptian: 9% / 20% correct ج [S1] |
| **voicetut-egyptian-emotion** | One voice, 20 emotions, `[laughs]`, `[sighs]`, `<whisper>`. Pitch span across emotions 109 Hz against 23 Hz in its base (own test) [S32]. **Licence risk:** S1 says the parent of VoiceTut is non-commercial despite the Apache label; the training audio is synthetic |
| **Habibi EGY** | dialect flag `EGY`, needs a reference clip [S8b]. Licences conflict per file [S7] |
| **NileTTS** | 38 h synthetic data, word error 18.8% against 26.8% for its base; no listener test [S33]. XTTS family licence is non-commercial [S1] |
| EGTTS V0.1 (2024) | XTTS fine-tune, non-commercial [S34] |

Habibi, NAMAA and most others are *reference-clip* systems. An agent that cannot use a recording should prefer programs with ready voices or voice design.

## 3. Emotion instead of flat reading

### 3.1 What the makers' pages agree on
- **The words must carry the feeling.** Google: evocative text consistent with the style is more reliable than neutral text [S16]. Fish: match the cue to the words [S14b]. Rewrite a flat line before adding tags: يا نهار أبيض!, إيه ده؟!, الحق!, يا سلام!
- **One direction per line.** Short, about the voice and body: "out of breath", "angry, holding it back". Put it where the feeling starts.
- **Voice first.** Tags work best when the delivery is already in the voice's material [S10]. Audition with a shout, a whisper, a laugh and a joke, not with a neutral sample.
- **Split lines** where the feeling changes; Google and Munsit handle each part separately [S15, S23b].
- **Hesitations** make speech natural [S15]: آه, أمم, طب, يعني, بقى, يا عم.
- **Punctuation:** "..." = weight or hesitation, "!" = energy, "؟" = question tune, comma = breath. Use Arabic ، ؟. No rows of "!!!!". Elongation (يلاااا) is untested; use rarely and listen [own].

### 3.2 Short lines
Short prompts are less stable (stated for ElevenLabs v3) [snippet]. Three remedies:
1. Context fields that are not spoken: `previous_text` / `next_text` (ElevenLabs) [S13]. Fill with an **Egyptian** sentence of the same feeling.
2. Several lines of the **same person and mood** in one request with clear pauses, then cut [own]. Risk: a flat list tune; mix the line types.
3. A spoken lead-in before the line, cut off afterwards [own].
Never put stage directions as plain text in programs that read word for word.

### 3.3 Takes and choice
- Ensemble study: choosing the version with the highest pitch variance closed **31%** of the gap to the listeners' choice [S20]. Real, but far from a full judge.
- A second study: best-of-16 by pitch variance gave 22.5 Hz and best-of-64 26.6 Hz, with almost no change of speaker similarity [S21]. A third-party guide reports ElevenLabs' own figure that a new take fixes about half the problems [S2b].
- **Practical plan [own numbers]:** 4 takes for normal lines, 8 for key lines. Vary seed; for two of them lower stability (0.5 → 0.3). Reject wrong words first, then wrong accent, then compare liveliness, then let a person choose from the best two. **Do not take the maximum blindly**: a voice crack or a pitch-tracking error also gives high variance.

### 3.4 Measurable signs of flat speech
No numbers for *Egyptian* acted speech were found; an Egyptian study reports only that pitch, intensity and rate mark anger and happiness more than fear or sadness [snippet]. Other languages:

| Measure | Source values | Use |
|---|---|---|
| Pitch SD / mean pitch, ten-second windows | Under **0.15** generally judged monotone; seen range 0.06 to 0.34 (non-native English speakers, presentations) [S35]. In semitones, 0.15 is about **2.4 to 2.6 st SD** (my conversion) | warning line, best over several joined lines of one voice |
| Pitch range per utterance, semitones | Thai, 2 radio performers: neutral **5.4**, anger **7.1**, happiness **7.5**, sadness 5.5, surprise 5.5 [S36] | expect about +2 st for anger or joy |
| Pitch range against neutral | Estonian synthesis models: joy **+1.5 to +3.6 st**, anger **+2.1 to +3.1**, sadness **-0.9 to -1.4** [S37] | same |
| Mean pitch against neutral | joy +1.5 to +3.5 st; sadness -3 to -5; anger -4 to -6 in Estonian [S37]. In other languages hot anger raises it [S38, S39] | direction for anger is not universal |
| Hot anger range, male speakers | G 139, J 128, E 170 Hz against neutral 90, 92, 40 Hz [S38] | large differences between speakers |
| Rate against neutral | joy 1.1 to 1.2; anger 1.24 to 1.56; sadness 0.7 to 0.9 [S37] | |
| Loudness against neutral | Thai: anger **+9 to +10 dB**, happiness +4 to +5, sadness about -4 [S36]. In Estonian read speech neutral was loudest [S37] | measure **before** loudness normalisation; levelling removes this |
| Pauses | no usable values found | listen; watch for equal pauses everywhere |

A caution: in a 2026 four-corpus study Korean and Japanese actors showed almost no wider range for anger or joy [S39]. So compare **the same voice against its own neutral line**, never against a fixed number for all.

**Suggested check [own thresholds]:** per voice, record 10 neutral lines as a baseline. For lines meant to be excited or angry, flag when the 5-95% pitch range is less than 1.5 st above that baseline **and** the rate is within 5% of it. For sad or whispered lines, low range is correct: do not flag. Ignore pitch values for clips under about 1 second. Track pitch with limits that suit the voice (e.g. 70-350 Hz man, 120-600 Hz woman or child).

### 3.5 Same voice across about 1000 lines
- Fix voice ID, model name (no "latest" alias if a dated one exists), similarity, sample rate. Write them, with seed and take number, in the line list.
- One speaker = one voice ID. Gemini: design the voice once, keep `style` empty or short, reuse the same string, no long character text per request [S15]. A Gemini custom voice is kept one year [S15].
- Produce all lines of one speaker in a short period: ElevenLabs says v4 is still changing [S12b]. A seed does not guarantee the same result [S13].
- Vary stability only within a small band per speaker [own].
- Keep 3 approved reference lines per speaker (neutral, excited, angry). Compare each batch with them by speaker similarity and by ear. For scale: two clips of the same real Egyptian gave 0.870, different people 0.184 (ECAPA) [S1]. Shouts and whispers score lower naturally [own].
- Same loudness target per *class* (talk, shout, whisper), not one level for everything [own; reason in S32: levelling erases emotion].

## 4. Gaps
- **No independent comparison of ElevenLabs v4, Gemini 3.8, Fish S3, HAMSA and Azure Hoda in Egyptian.** Tawzin's index (Dec 2026) keeps its ranking private [S40]. The SIRAJ dialect benchmark could not be opened.
- No published test of ق against ء, هـ against حـ, or signs against no signs in Egyptian on commercial programs.
- No acoustic values for Egyptian acted speech; no pause values.
- Prices and licences for game use were not researched.

---

## 5. TO PUT INTO THE BRIEF

**Language.** Cairo street Arabic. Never formal Arabic, Gulf or Levantine. ج = g. ق = a catch in the throat ('), except in the listed q-words. No "th" sounds.

**Text rules**
1. Speak the words as written; do not "correct" to formal Arabic.
2. ق stays ق in writing. Repair single words only.
3. Future هـ, present بـ, negation ما/مـ...ش, all joined. No سوف, لن, ليس, هذا.
4. ة for feminine nouns, ـه for "him/his", ي with dots for ii, ى only for a.
5. All numbers in Egyptian words. Foreign words in Arabic letters.
6. Signs only on ambiguous words. No case endings. No automatic sign-adder.

**Before mass production: a gate.** Take 3 to 5 candidate voices; let each say 12 test lines (below, table words in sentences) plus one shout, one whisper, one laugh, one joke. An Egyptian listener scores: Egyptian? words right? alive? Reject any voice that says "j" for ج or "q" in قال. Then 30 pilot lines. Then the rest.

**Per line:** speaker, scene, one feeling, one short direction, text for the screen, text for the program. 4 takes, 8 for key lines. Check in this order: words → accent → feeling → sound quality. Save model, voice ID, settings, seed.

**Flatness alarm:** an excited or angry line whose pitch range is less than 1.5 semitones above the same voice's neutral lines and whose speed is the same. Then: rewrite the line livelier → give context → change direction → lower stability → change voice.

**Test sentences** [own]
- قال لي قلبه بيدق أوي. = 'alli 'albu biydu'' 'awi
- الجو جميل النهارده، يلا نخرج! = ig-gaww gamiil in-naharda, yalla nukhrug
- تلاتة جنيه؟! لا، ده كتير! = talaata gneeh?! la', da ktiir
- ماتخافش، أنا هاجي بعد خمس دقايق. = matkhafsh, ana haagi ba3d khamas da'aayi'
- القاهرة فيها ثقافة وموسيقى. = il-qahira fiiha saqaafa w musiiqa

### Spelling table (40)
Letters: ' = glottal stop (hamza), 3 = ع, H = ح, kh = خ, gh = غ, sh = ش, q = deep q; T D S Z = heavy ط ض ص ظ; aa ii uu ee oo = long. Readings are **[own]** unless they repeat a cited example, and a Cairo speaker must approve them.

| # | Write | Spoken | Risk |
|---|---|---|---|
| 1 | قال | 'aal | said with q |
| 2 | قلبي | 'albi | q; if written ألبي it is hidden from the model |
| 3 | دقيقة | di'ii'a | two q in one word |
| 4 | دلوقتي | dilwa'ti | q; wrong stress |
| 5 | أوي | 'awi | formal spelling قوي may give "qawi" (strong) |
| 6 | قهوة | 'ahwa | q |
| 7 | القاهرة | il-qahira | q must **stay** |
| 8 | القرآن | il-qur'aan | q must stay |
| 9 | ثقافة | saqaafa | "th", or q dropped |
| 10 | قانون | qanuun | with ' it means the instrument |
| 11 | جميل | gamiil | j instead of g |
| 12 | جنيه | gineeh | j; ending read "-ih" |
| 13 | تلاتة | talaata | ثلاثة brings formal "th" |
| 14 | تاني | taani | ثاني brings formal "th" |
| 15 | ثورة | sawra | "th"; fallback سورة is also another word |
| 16 | ده / دي | da / di | ده read "dah" or "dih" |
| 17 | كده | kida | "kadah", "kadda"; help: كِده |
| 18 | لذيذ | laziiz | English "th" as in "this"; fallback لزيز |
| 19 | الضهر | iD-Duhr | الظهر gives formal Z or "back" |
| 20 | ظابط | ZaabiT | formal ضابط gives D |
| 21 | هنروح | hanruuH | first h swallowed; do not mix with حنروح |
| 22 | بيقول | biy'uul | q; "bayaquul" |
| 23 | بنلعب | binil3ab | formal vowels put in |
| 24 | ماتخافش | matkhafsh | long "maa"; final sh lost |
| 25 | مفيش | mafiish | split into two words |
| 26 | معرفش | ma3rafsh | read as noun "ma3rifa..."; help: مَعرفش |
| 27 | مش | mish (also mush) | "mashsh" |
| 28 | عربية | 3arabiyya | meaning "car", read with formal ending "-tun" |
| 29 | عربيتي | 3arabiyyiti | stress and the t |
| 30 | شفته | shuftu | "shuftuhu", "shaffatahu" |
| 31 | على / علي | 3ala / 3ali | dots decide: "on" or the name |
| 32 | إيه / ليه / فين | eeh / leeh / feen | ay or ii instead of ee |
| 33 | النهارده | in-naharda | split "an-nahaar da" |
| 34 | عايزة | 3ayza | over-long first vowel |
| 35 | قالي | 'alli | read "qaali"; fallback قلّي |
| 36 | إنتَ / إنتِ | inta / inti | without the sign the gender is a guess |
| 37 | كُل / كُلّ | kul (eat!) / kull (all) | confused |
| 38 | وقِف / وقّف | wi'if (he stopped) / wa''af (he made stop) | confused; q |
| 39 | خمستاشر | khamasTaashar | digits 15 give the formal number |
| 40 | سبعة ونص | sab3a w nuSS | 7:30 gives the formal time |

**Ready settings**

| Program | Start with |
|---|---|
| ElevenLabs v4 | Egyptian library voice; stability 0.3 to 0.5, similarity 0.75 to 0.8; at most one or two tags; `previous_text` in Egyptian; 4 seeds |
| Gemini 3.8 Flash | designed or library Egyptian voice; `style` empty first, then 2 to 5 words; `<laugh>`, `<gasp>`, `<sigh>` in the text; no long role description |
| Fish S3 Pro | Egyptian-sounding library voice; `[...]` at sentence start |
| HAMSA v3 | `dialect: egy`; `emotion` set; `casual: true`; `autoEmotion: false` |
| Azure | Hoda (preview), temperature about 0.8 to 1.0; Salma / Shakir only for calm lines |

---

## 6. Sources
Opened on 29 Dec 2026 unless marked.

- S1 BA: Right Words, Wrong Dialect (M. Alyosify, 1 Dec 2026; one author, not peer reviewed; the author builds a system on VoxCPM2): https://arxiv.org/pdf/2612.01343
- S2 Vocla on ElevenLabs dialects (competitor; upd. 24 Dec 2026): https://voclalabs.com/en/blog/elevenlabs-arabic-dialects
- S2b v4 review (30 Sept 2026, upd. 6 Dec): https://www.oguzhan.co/elevenlabs-v4-review-best-practices/
- S3 M. Metwally, Arabic voice-over guide (upd. 3 Dec 2026): https://www.mohamedmetwally.art/en/blog/arabic-ai-voice-over
- S4 CODA* v0.5 guidelines: https://camel-guidelines.readthedocs.io/en/latest/orthography/
- S5 Egyptian Arabic phonology (cites Watson 2002, Woidich 2006, Mitchell 1978; originals not opened): https://en.wikipedia.org/wiki/Egyptian_Arabic_phonology ; for -sh: https://en.wikipedia.org/wiki/Egyptian_Arabic
- S6 SawtArabi, Interspeech 2025: https://www.isca-archive.org/interspeech_2025/lodagala25_interspeech.pdf
- S7 Multi-dialect survey: https://github.com/elsayedelmandoh/arabic-multidialect-tts
- S8 Habibi paper: https://arxiv.org/pdf/2601.13802 ; S8b code: https://github.com/SWivid/Habibi-TTS
- S9 Microsoft on Arabic voices (24 Dec 2024): https://techcommunity.microsoft.com/blog/azure-ai-foundry-blog/azure-ai-voices-in-arabic-improved-pronunciation/4360306
- S10 ElevenLabs prompting (v4/v3): https://elevenlabs.io/docs/best-practices/prompting/eleven-v3
- S11 ElevenLabs Egyptian page (marketing, upd. 3 Nov 2026): https://elevenlabs.io/blog/egyptian-accent-text-to-speech
- S12 Voice settings: https://github.com/elevenlabs/skills/blob/main/text-to-speech/references/voice-settings.md ; S12b https://elevenlabs.io/docs/overview/capabilities/text-to-speech/eleven-v4
- S13 API: https://elevenlabs.io/docs/api-reference/text-to-speech/convert ; S13b https://elevenlabs.io/docs/eleven-api/guides/how-to/text-to-speech/request-stitching
- S14 Fish S3 Pro: https://docs.fish.audio/developer-guide/models-pricing/models/s3-pro ; S14b https://docs.fish.audio/developer-guide/core-features/emotions
- S15 Gemini TTS: https://aistudio.google.com/docs/speech-generation (moved from ai.google.dev)
- S16 Google Cloud Gemini-TTS: https://docs.cloud.google.com/text-to-speech/docs/gemini-tts
- S17 Azure languages (17 Dec 2026): https://learn.microsoft.com/en-us/azure/ai-services/speech-service/language-support?tabs=tts
- S18 Azure HD voices: https://learn.microsoft.com/en-us/azure/ai-services/speech-service/high-definition-voices
- S19 MAI voices (1 Oct 2026): https://learn.microsoft.com/azure/ai-services/speech-service/mai-voices
- S20 Ensemble prosody prediction (2023): https://arxiv.org/pdf/2304.00714
- S21 DPO for speech models (2025): https://arxiv.org/pdf/2509.18928
- S22 HAMSA voices: https://docs.tryhamsa.com/text-to-speech/voices ; S22b https://docs.tryhamsa.com/api-reference/endpoint/rt-generate-tts-v3
- S23 Munsit voices: https://docs.munsit.com/text-to-speech/voices ; S23b https://docs.munsit.com/text-to-speech/synthesize
- S24 Telnyx Bayan: https://developers.telnyx.com/docs/voice/tts/providers/telnyx/bayan
- S25 MiniMax API: https://platform.minimax.io/docs/api-reference/speech-t2a-http
- S26 Cartesia: https://docs.cartesia.ai/build-with-cartesia/tts-models/latest ; S26b (Sonic 3 page) https://docs.cartesia.ai/build-with-cartesia/sonic-3/volume-speed-emotion
- S27 OpenAI TTS: https://developers.openai.com/api/docs/guides/text-to-speech ; S27b https://developers.openai.com/api/docs/deprecations
- S28 Hume index: https://dev.hume.ai/llms.txt
- S29 Luel vendor test (2026): https://www.luel.ai/lab/benchmarks/egyptian-arabic-tts
- S30 VoxCPM: https://github.com/OpenBMB/VoxCPM
- S31 NAMAA card: https://huggingface.co/NAMAA-Space/NAMAA-Egyptian-TTS
- S32 Emotion model card: https://huggingface.co/masterofaudio2077/voicetut-egyptian-emotion
- S33 NileTTS: https://arxiv.org/pdf/2602.15675
- S34 Arabic Speech Handbook (Aug 2026): https://github.com/h9-tec/Arabic-Speech-Handbook
- S35 Hincks 2005: https://www.isca-archive.org/interspeech_2005/hincks05_interspeech.pdf
- S36 Thai emotional speech 2006: https://assta.org/proceedings/sst/2006/sst2006-21.pdf
- S37 Estonian emotional synthesis 2015: https://ojs.utlib.ee/index.php/jeful/article/download/jeful.2015.6.3.06/10148/14883
- S38 Braun & Katerbow 2005 (dubbed speech): https://www.cs.columbia.edu/~julia/papers/braun&katerbow05.pdf
- S39 J. de Jonge, MA thesis, Amsterdam 2026: https://www.fon.hum.uva.nl/archive/2026/2026-MA-JonathanDeJonge.pdf
- S40 Tawzin Index v1.5 (Dec 2026): https://tawzinlabs.com/tawzin-index/

**Snippet only (not opened, or page failed):** Lahajati docs https://lahajati.ai/en/docs ; ElevenLabs v3 "250 characters" and modes https://cdntest.elevenlabs.io/docs/best-practices/prompting ; Hume shutdown https://dev.hume.ai/voice/docs/voice/overview (opened, text no longer there) ; Gradium https://gradium.ai/voices/languages/arabic ; Gemini release dates https://docs.cloud.google.com/gemini/platform/models/gemini/3-8-flash-tts ; Egyptian emotional speech, IEEE Access 2020 https://doaj.org/article/31d1a2f633b441ad8630af613daef319 ; SIRAJ https://openreview.net/pdf/d8f51d0821b7e2d3d7d6d2b86cdb0d7fe5f660a3.pdf
