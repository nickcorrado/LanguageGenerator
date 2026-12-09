# The word model

What a word is before syntax inflects it and phonology says it: how long its root runs, what it's made of, how it inflects, and which meanings share it. It covers word frequency, derivation and compounds, inflection classes, markers that aren't affixes, irregular words, and colexification. They share two pieces the code doesn't have yet, a frequency for each meaning and a stem between a root and a word, and they bear on one another: frequency decides which words are short and which irregular, and a derived word's affix decides its inflection class. So they're designed together and built in seven changes, as [The changes](#the-changes) lays out. [What's built](#whats-built) says which.

## Why

The grammar has gone a long way past the words. A word is `Lexeme(Root, PartOfSpeech)`, coined from its meaning alone and inflected by one paradigm per part of speech:

- **Common words get long roots.** Root length doesn't depend on the word, so in seed 4 *say* is `tinakumaku` and *lockpick* is `ki`, and in seed 11 *go* is `tunsjimbaksjāh`. Every language has Zipf's law of abbreviation, frequent words being shorter, as Bentz and Ferrer-i-Cancho find in nearly a thousand languages.
- **Related words share nothing.** Hollow says *hunter* 12 times, *miller* 12 and *ferryman* 7, and each is a root unrelated to *hunt*, *mill* and *ferry*. *Watchtower* is unrelated to *tower*, and *lockpick* to *lock* and *pick*.
- **Every word of a part of speech inflects alike.** There are no declensions or conjugations, so seed 11 puts the same `spas=` on nearly every present-tense verb, and no irregular words, which do as much as anything to make a language feel lived in.
- **Every marker is a form put somewhere.** Reduplication, ablaut and mutation can't be said, since `ExponentPosition` is only where a form goes.
- **Every English word gets a root of its own,** which makes every language a calque of English, where real languages divide meaning differently, with one word for 'hand' and 'arm', or 'blue' and 'green'.

## Principles

The clause model's, which this follows:

- **Meaning, not form.** That a hunter is one who hunts is meaning, and the text says it. Whether a language says it with an affix, as Latin *vēnā-tor* does, a compound, as Mandarin *liè-rén* 'hunt-person' does, or a root of its own, is its choice.
- **Each distinction once, at the level the literature puts it.** The law of abbreviation follows Zipf and Bentz and Ferrer-i-Cancho, the order of derivation and inflection Greenberg's universal 28, reduplication WALS 27A, suppletion WALS 79A and Bobaljik, irregularity's place in frequent words Bybee, and colexification CLICS and WALS 129A, 130A, 134A and 135A.

And two of its own:

- **A word's make-up is its meaning's.** That *hunter* is made from *hunt* is a fact about the word, not about any one sentence, as a noun's semantic class is. So it's said once, in the noun file, as the [verbs file](predicate-model.md#the-verbs-file) says what a verb's meaning is, and clause files keep writing `hunter`.
- **A word depends only on the language and its meaning.** As `WordCoiner` keeps a root from depending on which words were coined first, a stem, a class or an irregular form depends only on the language, the meaning and what the word is made of. A frequency table is fixed data, so it doesn't change that.

## Frequency

Each meaning has a frequency rank, from an English lemma frequency table bundled with the generator, keyed by lemma and part of speech, since *fire* the noun and *fire* the verb are counted apart:

- **A root's length follows its rank.** The average number of syllables past the first is a line in the log of the rank, in place of one average for every root: the commonest words sit near the language's shortest and the rarest run longest. The law has no slope to copy across languages, so it rises as English's own words do, 0.46 syllables for each tenfold drop in rank among the table's lemmas, with each language's noise around it as before.
- **The homophone target stays.** `SelectRootLength` bisects for `RootCollisionRate` over the table's commonest thousand words, so a language with little to work with still has longer words throughout. Which words set it trades short common words against homophones among them: the commonest 250 words have about 16 homophone pairs, against 10 when every root was as long, and about 28 if length were set by the commonest 4000, where English's commonest 250 have a handful. Short common words collide more than long rare ones, as they do in real languages.
- **A meaning the table lacks** takes its word's rank as another part of speech, as `here` the noun takes the adverb's, or failing that, the table's median rank for words as long, since English has the law too. An honorific verb's meaning, as `sleep.HON`, takes its plain meaning's rank, and an interjection keeps its own short rule.
- **The stage returns a `RootLength`,** the line, rather than a bare number.

Every root changes, but nothing in a clause file does, so nothing is glossed again. The rank is there for [irregular words](#irregular-words) too, and for a dictionary topped up from the commonest words, which the roadmap imagines.

### The table

The table is made from Google Books Ngram's English 1-grams, which are CC BY 3.0, so it needs only attribution:

- **Its counts are of forms with their part of speech,** as `went_VERB` and `fire_NOUN` are, so they're summed into lemmas once, offline: irregular forms by WordNet's exception lists, as *went* is *go* and *men* *man*, whose license lets them be used with its notice, and the rest by English's regular endings.
- **Only recent decades are counted,** as 1980 on, since books keep words like *upon* commoner than speech does.
- **What's bundled** is the commonest ten thousand or so lemmas, with part of speech and count, as an embedded resource, with a notice beside it saying where it came from, and the script that made it, so it can be made again.

The lists already by lemma and part of speech couldn't be used: Kilgarriff's and Lancaster's from the British National Corpus state no terms, SUBTLEX-US forbids derived tables and commercial use, and COCA's are commercial. wordfreq's is closer to speech but share-alike, with no part of speech.

## The stem

A word is inflected from its stem, not its root:

```
record Lexeme(Stem Stem, PartOfSpeech PartOfSpeech)
record Stem(ValueList<Morpheme> Morphemes)   // a root, with derivational affixes, and with compounds other roots
```

- **A derivational affix is an `Affix` with a `Derivation`,** as the manner adverb's ADV and the inchoative's INCH already were. Nothing that reads an affix as inflection meets one, since a paradigm coins its own affixes for its categories, and a derivational one is put on by the lexicon or by syntax. A word's stem is found from its morphemes, as its root and the derivational affixes beside it, so it doesn't matter who put them there.
- **Inflection goes outside the stem,** as Greenberg's universal 28 has it: where derivation and inflection are on the same side of the root, derivation is nearer. So `Reach.Root` means the stem's edge, and so do the places that look for a word's root to put something beside it, as articles, possessive agreement and phrasal agreement do. Features with no form go in brackets after the stem, as in `hunt-AGT[SG]`.
- **The head is the root a word is about,** the one `Word.Root` gives. A compound's other root is a `Modifier`, a morpheme that holds a root but isn't one, so everything that looks for a word's root, to inflect it, agree with it or put an article beside it, finds the head, and gender follows how the head ends. Phonology still sees the modifier's sounds, its accent and its place for harmony.
- **Stress needs nothing new.** It's counted over the whole word, and where it's free, a derivational affix has an accent as an inflectional one does, and the first accent in the word wins. An affix that overrides the root's, as English *-ity* does, is the roadmap's.

## Derivation

Starting with agent nouns, which Hollow is full of.

### The noun file

```
hunter HUM hunt-AGT
miller HUM mill-AGT
ferryman M ferry-AGT
traveler HUM travel-AGT
```

A derived noun's line ends with what it's made from, the verb it's made from and the derivation, as a name's ends with how it's said. AGT takes a verb, so the base needs no tag. The glosser writes these when it writes the line, for a meaning that's plainly one who does something, so *hunter* is `hunt-AGT` but *soldier* and *stranger* aren't derived. The tag is still the noun's own, since a derived word's gender follows its meaning as any noun's does. `WordClasses` holds the make-up beside the class and the pronunciation, and `Language` builds the lexeme from it, as `NameFor` builds a name's.

### How it's said

Each language draws how it says an agent, as a setting:

- **An affix,** glossed AGT, as Latin *-tor* and Turkish *-(y)IcI* are: a prefix or a suffix as its affixation leans, coined as an inflectional affix is, so *hunter* is `hunt-AGT` and *the hunters* `hunt-AGT-PL`.
- **A compound with its word for 'person',** as Mandarin *liè-rén* 'hunt-person' is, where its [compounds](#compounds) are one word.
- **None,** where the language has no agent nouns of its own, so *hunter* is a root of its own, coined from its meaning as any word is.

Nothing like WALS counts these across a sample, so the odds are guesses; Štekauer, Valera and Körtvélyessy's survey of word formation is the place to look for better ones.

## Compounds

Hollow's *watchtower*, *lockpick*, *footprint*, *footstep* and *doorway*.

```
watchtower THING watch.V+tower
lockpick THING lock+pick
```

A compound's line ends with its members, in English order, so the last is its head. A member is a noun unless it says it's a verb, `.V`, or an adjective, `.ADJ`. Each language draws how it builds them:

- **One word of two roots,** with the modifier before its head, as Mandarin *liè-rén* and English *watchtower* put it, or after it, as Indonesian *kamar tidur* 'room sleep', 'bedroom', does, mostly before where adjectives are, as Bauer finds. One setting says both the form and the order, since order means nothing for the others.
- **A linking element** between them, as German *Liebe-s-brief* 'love letter' has, for some of those.
- **A phrase,** as French *tour de guet* 'tower of watch' is: the head with the modifier as a genitive, as Syntax already says a possessor. A verb member can't be a genitive until there are nominalizations, so a compound with one is a root of its own there.
- **A root of its own.**

An agent noun can be a compound with 'person' where compounds are one word. The roadmap's nouns modifying nouns, as `(key small iron)` is, would take the same choice in a noun phrase.

## Inflection classes

Declensions and conjugations:

- **How many** each paradigm has is drawn, one for many languages, as Turkish has, and up to five, as Latin's declensions are.
- **A class shares most of its exponents** with the first and has its own in some cells, as Latin's third and fourth declensions share the dative and ablative plural *-ibus*. So `ExponentSlot`'s exponents are keyed by class and cell.
- **Which class a word is in** follows one of three rules, which each language draws: its gender, as Russian's *-a* nouns are mostly feminine; its stem's shape, by the same kinds of final sound a gender that follows form uses; or nothing, seeded by the meaning, as Latin's conjugations are. Gender comes from the noun file, so a noun's class is `Language.DeclensionOf(noun)`, as its gender is `GenderOf`, not a field of the lexeme. `ClassOf` was already a noun's semantic class, so a verb's is `ConjugationOf`.
- **A derivational affix fixes the class** of what it makes, as every Latin *-tor* noun is third declension, so `Paradigm.ClassOf` looks at a stem's outermost derivational affix first. A compound's class is its head's, as its gender is.
- **An agreeing adjective** takes the class of the gender it agrees with, where classes follow gender, as Latin *bon-us* and *bon-a* do, and otherwise a class of its own as a word, by its shape or its meaning, since it borrows the nouns' paradigm.

Neither WALS nor Grambank counts classes in a way that sets odds, so these are guesses. The settings are `declensions` and `conjugations`, so as not to be confused with a noun class, which is a gender, with `declension-basis` and `conjugation-basis` for the rule.

## Markers that aren't affixes

A paradigm's cell says its values by its marker and by processes on the stem, beside the marker or in its place, so a `CellExponent` holds its `Process`es beside its exponent:

```
union Process(Reduplication(Side, Extent, Grammemes), Ablaut(Vowels, Grammemes), Mutation(Consonants, Grammemes))
enum ReduplicationExtent { Partial, Full }
```

- **Reduplication** copies part of the stem or all of it, as Tagalog *su-sulat* 'will write' and Indonesian *rumah-rumah* 'houses' do, at WALS 27A's odds. The copy is a `Reduplicant`, a morpheme of its own beside the stem, glossed with a tilde.
- **Ablaut** puts a vowel in the root, as *sing* has *sang*, and **mutation** changes the stem's first consonant, as Fula marks number on nouns. Both are a `StemChange` in the word's `Changes`, which go before the sound changes and are glossed with a backslash.
- **A process belongs to a cell, not a slot,** since a slot's marker can stay beside it, as German *Gäst-e* keeps its suffix, and a class can have an ablaut of its own, as English strong verbs are a class.

So `ExponentPosition` stays where a marker goes, and the union of how a feature is said, with bound and free markers apart, isn't needed. What made the free ones a hazard was code taking a position it didn't name as a suffix or as after the verb, so those switches name every position and throw on the rest.

Tone and stress as markers wait for tone, and clitics in second place and mutation after a word, as Welsh *ei gath* 'his cat' softens *cath* after *ei*, are the roadmap's.

## Irregular words

Irregularity lives in frequent words, which keep what rarer ones level, as Bybee argues, so it uses [frequency](#frequency):

- **The commonest verbs, nouns and adjectives** may be irregular, the copula among them as 'be', with chances falling with rank and none past the first thousand. Veselinova finds a language with suppletion by tense or aspect has one to ten such verbs, most often 'be', 'go', 'come', 'say', 'see', 'give', 'take', 'do', 'eat' and 'die', which are among the commonest anyway.
- **Suppletion** gives a word a stem of its own in a slot, with nothing in common with its plain one, as *go* has *went* and Latin *ferō* has *tul-*:
  - A verb's goes by tense or aspect, as WALS 79A counts it: 36 of 193 languages by tense, 10 by aspect and 24 by both.
  - A noun's goes by number, as *person* has *people* and Russian *čelovek* has *ljudi*. No survey counts these, so the odds are guesses.
  - A suppletive stem is coined from a seed of the meaning, so it depends only on the language and the meaning.
  - It's glossed as a portmanteau with the values its slot is named for, `go.PST`, where nothing else in the word says them; where an affix does, as Latin *tul-ī* 'carry-1SG.PRF' has one, the stem is glossed by its meaning alone, so each value is glossed once.
- **An ablaut of its own** is a common word's stored stem that differs from its plain one only in its vowel, as *sing* has *sang* where its class makes the past some other way. It's glossed `sing\PST`, by the same rule as suppletion.
- **A class of its own** puts a common word in a class its stem's shape wouldn't, where shape sorts the classes. Where gender does, the odd noun is one in a declension its gender wouldn't put it in, as Latin *manus* 'hand' is feminine in a declension of masculines, but a noun's gender is known only once a text names it, after the word is coined, so which class goes against it can't be told then. Where classes are each word's own, as Latin's conjugations are, no class is odd, so there's nothing to do.
- **Comparatives** follow Bobaljik: only an affixed comparative is ever suppletive, as English *better* is but a suppletive *more good* never is, so an adjective has a comparative slot only where the comparative is an affix. A suppletive comparative keeps its affix, as *bett-er*, Latin *mel-ior* and Russian *luč-še* do, so it's glossed `good-CMPR`. His other finding, that a suppletive comparative makes a suppletive superlative, so *good*, *better*, *goodest* never comes out, waits for superlatives, which are the roadmap's.

### Stem slots

A lexeme's alternate stems are kept by slot, not by features, since what picks a stem needn't share any. Latin's third stem, Aronoff's example in *Morphology by Itself*, is the stem of the perfect participle *scrīp-tus* 'written', and the same stem takes the agent noun *scrīp-tor*, the action nouns in *-tiō* and *-tūra*, and the future participle *-tūrus*: a participle's features and an agent's derivation have nothing in common but the stem. So:

- **A paradigm has its slots,** the plain one first and others named by the values that pick them: a verb's by a tense or an aspect, as Latin's perfect stem is named by its perfect cells, a noun's by its plural, and an adjective's by the comparative. A slot named only by derivations built on it, as Latin's third stem would be without its participle, needs two of them sharing it: one alone on a stem of its own can't be told from its own form, so it waits for a second derivation.
- **A lexeme has its stems by slot,** and most lexemes in most languages store none but the plain one.
- **A derivation names the slot it's built on,** as *-tor* names the third, so `NounFor` takes that slot's stem in place of the plain one.
- **A slot's stem is regular unless the lexeme stores one,** made by the word's class: each class builds each slot in a way of its own. It can take a formative, as Latin's perfects take *-v-*, *-u-* or *-s-* in *amā-v-*, *mon-u-* and *scrip-s-*; a [process](#markers-that-arent-affixes), as *mo-mord-* reduplicates *mord-*; or nothing. A formative says nothing the cell doesn't, so it's part of the stem, not a morpheme of its own, and is glossed by the root's meaning, as *amāv-it* 'love-3SG.PRF'.
- **A stored stem is a stem,** so the word holds its morphemes: *went* has a root of its own. Code that finds a word in its phrase, to put an article or an agreement marker beside it, finds it by the lexeme it realizes rather than by its root, so a word records its lexeme.
- **How many slots a paradigm has** is drawn. A verb paradigm has a second, for a tense or an aspect, about as often as WALS 79A finds suppletion by one, a noun paradigm one for the plural less often, and an adjective one for the comparative wherever the comparative is an affix, since that's where Bobaljik's suppletion goes. A derivation is built on the plain stem mostly, and now and then on another, as *-tor* is. These are guesses past 79A.

```
record Lexeme(Stem Stem, PartOfSpeech PartOfSpeech, Irregularity Irregularity)
record Irregularity(StoredStem[] Stems, InflectionClass? Class)
record StoredStem(StemSlot Slot, Stem Stem, StoredStemKind Kind)     // Suppletive or Ablaut
record StemSpace(StemSlot[] Slots, SlotFormation[] Formations)       // on each Paradigm
record SlotFormation(InflectionClass Class, StemSlot Slot, StemBuilding Building)
union StemBuilding(Formative, Reduplication, Ablaut)
```

`Paradigm.Inflect` takes the stem in its cell's slot: the lexeme's stored one, or else the one its class makes.

## Colexification

Each language draws which meanings share a word:

- **Meanings are concepts where CLICS counts them.** The concepts are CLICS⁴'s nouns, verbs and adjectives, each a Concepticon concept set, bundled with how often each pair of them is colexified. A meaning CLICS doesn't count is its English word, as most of a text's are, which no other meaning shares.
- **A clause names a concept by its word,** and by its sense where the word has more than one of a part of speech, as `day(not-night)` and `day(24-hours)`. A bare word is the sense marked by nothing, as `hair` is beside `hair(head)`, or its only one, as a noun's `smoke` is SMOKE (EXHAUST), and with neither it can't be read. Where Concepticon tells a verb's halves apart only by whether it takes an object, as BOIL (SOMETHING) is beside BOIL (OF LIQUID), a clause says one verb, with CAUS or REFL, so the other half is left out.
- **Which concepts share a word** is drawn pair by pair, at the share of each family's languages that colexify the pair, averaged over families, for the pairs languages of three or more families colexify. WALS's counts stand in for four it counts: 129A for 'hand' and 'arm', 130A for 'finger' and 'hand', 134A for 'green' and 'blue' and 135A for 'red' and 'yellow'. Pairs are drawn the most often colexified first, and a pair joins two groups only if CLICS counts every two concepts across them, so 'tree' with 'wood' and 'wood' with 'forest' make 'tree' and 'forest' one word only if CLICS counts that pair too. Meanings the grammar says with closed-class words, as the copula says 'be', share none.
- **The coiner seeds a root by the language's sense,** named for its commonest meaning, so 'hand' and 'arm' get the same root wherever they share one, and a root still depends only on the language and the meaning. A shared sense's rank is its commonest meaning's, and so is whatever it keeps that's irregular.
- **A derived word follows its base's sense,** since it's made from its base's word.
- **A shared word is glossed by what the sentence means,** as `arm` in one and `hand` in another, as grammars gloss a root, and a sense's parentheses are left out, so `day(not-night)` is glossed `day`.

## The whole

```
Lexeme = Stem, PartOfSpeech, Irregularity: stems kept by slot, a class of its own
Meaning = Concept | EnglishWord, a clause's word read as its part of speech
Paradigm = Categories, Slots, Classes, Stem slots, with each class's way of making each
  Stem = Root | Root with derivational affixes | Roots compounded, with a head
Morpheme = Root | Modifier | Affix | Particle | Reduplicant
CellExponent = Class, Values, Exponent, Processes
  Process = Reduplication(Side, Extent) | Ablaut(Vowels) | Mutation(Consonants)
in the noun file:  hunt-AGT, an agent; watch.V+tower, a compound
in the language:   RootLength; how agents and compounds are said; its declensions and conjugations and how a word gets one; its Colexification, groups of concepts said with one word
```

## What the model provides for

| Item | Where it goes |
| --- | --- |
| Participles, *broken*, *healing* | A `Derivation` from verbs to adjectives, once adjectives have a paradigm of their own, after inflection classes |
| Nouns for a man or a woman, Latin *actor* and *actrix*, Spanish *panadero* and *panadera* | A `Derivation` for each gender, which may fall in different classes |
| Nouns from nouns, *villager*, *kingdom* | More cases of `Derivation` |
| Nouns modifying nouns, `(key small iron)` | The compound's choice, in a noun phrase |
| Place and personal names that mean something | Compounds and derivations of the lexicon's words |
| Principal parts in a dictionary, *X*, gen. *Y* | Inflection classes and stems |
| One honorific word for several plain ones, Japanese *irassharu* 'be, go, come' | Colexification of honorific meanings |
| *I'm cold* with an experiencer | A concept for the sensation beside the property, as Concepticon's COLD (FEELING COLD), which CLICS doesn't count |
| A verb in a compound said as a phrase | Nominalizations |
| An affix that moves the stress, *electrícity* | A derivational affix's accent |

## The changes

Each lands with what it says, so no type is in the code with nothing to build it.

1. **Frequency,** with this document. The table from Google Books Ngram with its notice and script, the rank of each meaning, and `RootLength`. Every root changes; nothing is glossed again.
2. **Agent nouns.** `Stem` and AGT, the noun file's make-up and the prompt that writes it, and a stage deciding between an affix and none. Hollow's agent nouns gloss again, by deleting their noun-file lines.
3. **Compounds.** A stem of two roots with a head, the noun file's members, a stage deciding how compounds are built, and an agent as a compound with 'person'. Hollow's compounds gloss again.
4. **Inflection classes.** Classes in each paradigm, how a word gets one, and a derivation fixing its class, with the `declensions` and `conjugations` settings.
5. **Markers that aren't affixes.** Reduplication, ablaut and mutation as processes on a paradigm's cells.
6. **Irregular words.** Stem slots, named by cells and derivations and made by each class; stored stems, for suppletion and a word's own ablaut; suppletive comparatives; and common words in odd classes, all by rank.
7. **Colexification.** The mapping to concepts, which concepts each language joins, and the coiner seeded by sense. It leans on nothing but frequency, so it can come any time after the first.

## What's built

Frequency: the table from Google Books Ngram, made by `tools/Frequencies.cs` with its notice, `WordFrequencies` ranking each meaning, and `RootLength`, the line root length follows.

Agent nouns: `Stem` in `Lexeme`, with inflection outside it, AGT, the noun file's `hunt-AGT` and the prompt that writes it, `Language.NounFor`, which builds a derived noun's stem, and the `agent-nouns` stage, an affix or a root of its own.

Compounds: the `Modifier` morpheme and the LNK linker, the noun file's `watch.V+tower` and the prompt that writes it, `Formation` for what a noun is made from, the `compounds` stage, one word on either side with an optional linker, a phrase that Syntax says with its modifier as a possessor, or a root of its own, and an agent noun as a compound with 'person'.

Inflection classes: `InflectionClasses` in each paradigm, one class or classes by gender, by shape or each word's own, exponents keyed by class and cell, `DeclensionOf` and `ConjugationOf`, and the `declensions`, `conjugations`, `declension-basis` and `conjugation-basis` settings.

Markers that aren't affixes: `Process` on each `CellExponent`, the `Reduplicant` morpheme, a word's `Changes`, ablaut as a kind of fusion, a class's own ablaut, and the `reduplication`, `mutation`, `plural-process` and `imperfective-reduplication` settings.

Irregular words: `StemSpace` on each paradigm, its slots named by cells and each class's `SlotFormation` by formative, reduplication or ablaut; a lexeme's `Irregularity`, with suppletive and ablauted `StoredStem`s and a class against its stem's shape, all by rank; `Word.Lexeme`, which finds a word by what it realizes; the portmanteau gloss where nothing else says a slot's values; suppletive comparatives where the comparative is an affix; a copula that keeps stems as 'be' would; an agent affix on a verb's other stem; a compound keeping its head's stems; and the `verb-stems` and `plural-stem` settings.

Colexification: CLICS⁴'s concepts and pairs, made by `tools/Colexifications.cs` with their notice; `Concepts`, which reads a clause's word as a `Concept` or an `EnglishWord`, with a sense in parentheses where a word has more than one; `Colexification`, the groups of concepts each language says with one word, drawn at CLICS's rates and WALS's for four pairs; `WordSense`, which seeds and ranks a root by its commonest meaning; the parser checking every word's sense; and the prompt listing the words that take one.

## Names

- **`Derived`,** what a noun file says a noun is made from, is a stand-in, and reads poorly beside `Derivation`.
- **`WordClasses`** holds pronunciations and make-up, so it's no longer only classes; `WordFacts` or `Glossary` might suit.
- **`RootLength`** is fine if it stays a line.
