# Phonology, spelling and the lexicon

How a language's sounds are chosen, how they change from underlying to surface forms, how they're spelled, and how its roots are built from them. Each part depends on the ones before it. The [grammar](grammar.md) has the rest of what `Generator.Generate` chooses.

## Inventories

Inventories are built rather than pruned. The commonest sounds come first in a ranking that decides how often each turns up in words.

### Vowels

A vowel system takes its size from WALS's counts and one of the spread-out shapes real systems have (*a i u*, *a e i o u*, the seven vowels of Italian, ...), with length for all of its vowels, all but the mid ones as in Classical Arabic, or none.

About three languages in ten have diphthongs too (*ai*, *au*, *ei*, *ou*, *oi*, *ui*), each only beside both of its vowels. A diphthong is one sound and one syllable's nucleus, and in a language with them a glide closing a syllable merges with the vowel before it into the diphthong they make (*kaj* → *kai*), since a vowel gliding toward *i* or *u* is a diphthong.

### Consonants

Consonants come in series, so a language that voices its stops has *b d g* together, as does one with aspirates (*pʰ tʰ kʰ*). A marked sound comes only with the sounds it implies (*z* with *s*, *ŋ* with *k*, *gʷ* with *kʷ*, *ʎ* with *l*), though the softened *β* and *ɣ* of Spanish *lobo* and *lago* come on their own, at odds near its share of [PHOIBLE](https://phoible.org/)'s inventories. Most languages have one rhotic, a trill or tap far more often than English *ɹ*.

## Syllables

A syllable template (CV, CVF, SCLVF, ...) is as simple or complex as WALS's counts have them, with an optional restriction on codas, and a strategy for repairing illegal clusters: epenthesis or deletion.

### Onsets

Onset clusters rise in sonority, so *pl* and *kw* but not *nr*, and some languages allow only a glide after the first consonant, as Korean, Mandarin and Swahili do (*kwa*, *pja*, but no *pla*). A root's later syllables always have an onset, so vowels meet only where morphemes do.

### Codas

In some complex languages two consonants may close a root's last syllable, as in English *hand*, *felt* or *best*, falling in sonority and limited to the easy clusters: a nasal before a stop shares its place (*mp*, *nt*, *ŋk*), and a fricative before one is voiceless (*st*, *ft*).

### Syllable contact

Where a coda meets the next onset, many languages limit how far sonority may rise across the boundary, per Vennemann's Syllable Contact Law: some allow a small rise (*s.n* but not *t.l*), others none (*l.t* but not *n.l*), and their roots keep to it. Suffixes can still make contacts the law forbids, which some languages [repair](#syllable-contact-repairs).

## Stress

Each word with a root has one stressed syllable, counted over the whole word so that it moves as suffixes are added. In WALS's proportions, it falls at a fixed place, like the first syllable or the second-to-last, or is drawn to heavy syllables, those with a long vowel, a diphthong or a coda, as in Latin.

In about one language in twenty stress is free, as in Russian:

- each root may store which of its vowels is stressed and keep it however it's inflected;
- an affix may store one of its own, or stress the syllable before it, as Turkish negative *-mA* does;
- the first accent in the word wins, so a root that stores none takes its stress from its endings, and from the rule where they have none.

That makes stress move through a paradigm, as Russian *ruk-á* 'hand' has *rúk-u* in the accusative.

Words without a root, like articles and other particles, have no stress, so their vowels weaken where unstressed vowels do, as English *the* is [ðə].

## Sound changes

Each language has an ordered list of regular changes from underlying to surface forms, so that a morpheme sounds different in different words. Each change is a value: which sounds, in what surroundings, becoming what, or what goes in between.

### Assimilation and lenition

- Nasal and voicing assimilation, and degemination.
- Voicing and lenition between vowels: *b* and *g* weakening to *β* and *ɣ* as Spanish's do, aspirates to fricatives as Greek's did.
- Final devoicing.
- In a language with a labialized velar, a velar and *w* in one onset merging into it, as Latin *qu* was one sound, *kʷ*.

### Vowel harmony

Front-back, as in Finnish, or tongue-root, as in Akan.

### Vowels that meet

Every language merges the same vowel twice into a long one, and has one way with vowels that meet at a morpheme boundary:

- eliding the first;
- coalescing them, as Sanskrit does (*a + i* → *e*);
- contracting them, as Attic Greek does (*e + o* → *ō*);
- putting a glide or a glottal stop between them;
- or leaving them be.

Close vowels often become glides first (*i + a* → *ya*), and a language with diphthongs often makes one of a vowel and a close vowel after it (*a + i* → *ai*), as Greek did.

### Changes that follow syllables

These run once a word has its syllables: coda devoicing, the weakening of *s* to *h* in codas, compensatory lengthening, and the laxing of vowels in closed syllables.

### Changes that follow the stress

- Unstressed vowels weakening to schwa, as in English, or rising, as in Portuguese (*o* → *u*).
- Long vowels shortening away from the stress.
- Diphthongs becoming single vowels away from the stress, as Latin *ae* and *au* became Romance *e* and *o*.
- Stressed vowels lengthening in open syllables, as in Italian.
- Verner's law, which voices a fricative unless the stress falls just before it, as Germanic's did.
- Where stress is free, accent retraction, which moves a stored accent off a word's last syllable, as Neo-Štokavian Serbo-Croatian's did.

### Losing unstressed vowels

- Syncope just after the stress, as Latin *calidus* became Italian *caldo*, or just before it, as *verecundia* became Spanish *vergüenza*.
- Apocope at the end of a word, as *mare* became *mar*.
- Aphaeresis at the start, as English *esquire* became *squire*.

### Syllable contact repairs

A language that restricts [syllable contact](#syllable-contact) may repair the contacts its suffixes make:

- a coda doubling the onset after it (Korean *sin-la* → *silla*);
- a sonorant onset hardening into a stop (the Kazakh plural *-lar* is *-dar* after a nasal and *-tar* after a voiceless stop);
- or a stop becoming a nasal before one (Korean *kuk-mul* → *kuŋmul*).

### Phonemes and allophones

A change that makes another of the language's phonemes merges the two. One that makes a sound the language lacks makes an allophone, which is spelled as its phoneme and shows only in the IPA: intervocalic voicing gives a language without *b d g* its *p t k* said as [b d g] between vowels, as Korean does. Changes that merge or insert sounds, and harmony, make only phonemes. The lax vowels *ɪ* and *ʊ* and the bilabial *ɸ* are only ever allophones.

## Where words meet

`Phonology.RealizePhrase` turns a sentence's words into the sentence as it's said: each word with the clitics leaning on it, through sound changes, cluster repair and syllabification, and then what happens where words meet.

Some of a language's changes also apply between words, as Spanish lenition does in *la boca* [laˈβoka], changing how words are said but never how they're spelled. A language may also lose its final consonants except before a vowel, as French did, which keeps them in spelling and says them in liaison (*petit ami* [pətit‿ami]).

Particles are clitics, said as one word with the word they lean on, so they can lose a vowel to it or take its harmony. They take their stress either with it by the rule, as Latin *virúmque* does, or from it alone, as Spanish *dígamelo* does.

## Orthography

Each phoneme has a spelling, from one consistent style per language:

- háček or digraph postalveolars;
- macron or acute long vowels;
- *ai* or Tagalog's *ay* for diphthongs;
- *ph* or Wade–Giles *p'* for aspirates;
- *ñ* or *ny*, with *ll* or *ly* beside them for *ʎ*;
- and so on.

No two phonemes are spelled alike. A convention that would clash in a language, like Pinyin's *b* for a plain *p* in one that also has a voiced *b*, is drawn again. Spellings may run together, as in English "mishap".

A language with free stress marks it where its rule wouldn't put it, as Spanish writes *teléfono* but *casa*, with an acute or a grave that none of its vowels already uses.

## Lexicon

Roots are built from legal syllables, and how long a root runs depends on how common its word is, as Zipf's law of abbreviation has it in nearly every language. Each meaning is ranked in a table of how often English words are used, from Google Books Ngram, and a root's length follows a displaced Poisson whose mean is a line in the log of that rank, rising as English's own words do, about half a syllable for each tenfold drop. Where the line sits is set by sampling surface forms for the commonest thousand words until they rarely sound alike, so languages with simple syllables, or sound changes that merge a lot, have longer words. The commonest words sound alike more often than rare ones, as they do in real languages.

Any meaning has a word: asking for one the language has no word for yet coins a root, seeded from the language and the meaning alone, so a word comes out the same however much other text has been translated. A language calls itself by its word for 'people', the plural of 'person', as *Bantu* and *Inuit* do.

The words a language has whatever a text says are its lexicon: a few basic words, so there are words to show, as 'dog', 'see' and 'big', with the honorific and humble words for the basic verbs, and the words its grammar uses, as a relational noun for 'under', the nouns its indefinites are made from, an aspect's auxiliary, 'make', and 'have' where it says what someone has. A word coined for a text is never added to it, so which words a text has asked for can't be seen, and translating changes nothing about the language. Neither do a text's noun and verb files, which are said with a copy of the language that knows them.

Which meanings share a word follows [colexification](#colexification).

A root is redrawn if it would sound like a closed-class word that fills the same slot (a noun like a pronoun, an adjective like a numeral, a verb like a copula), since those would be confused. Homophones in different slots, like English *there* and *their*, are left alone, as languages leave them.

### Borrowed words

A word from outside the language comes with how it's said where it comes from, in broad IPA, and the language says it with its own sounds, as languages adapt loanwords:

- **The nearest phoneme for each sound.** Loanwords keep what a consonant is over its exact place or manner, as Paradis and LaCharité find: whether it's a sonorant, whether it's a nasal, and which part of the mouth makes it, the lips, the front of the tongue or its back. So a language without *ŋ* says *n*, not *k*, one without *f* says *p*, not *s*, and one without *θ* says *s*, or *t* if it lacks *s*. A vowel keeps its height and backness before its rounding, so English *ɒ* is *o* in a five-vowel language and *ʌ* is *a*. Of two phonemes as near as each other, the language's commoner one is used.
- **A diphthong the language lacks becomes its two vowels,** which the language's own changes for vowels that meet then deal with, as they would in any word.
- **Stress is kept only where it's free,** as Russian keeps a loanword's. Elsewhere the language's rule places it.
- **Every sound is kept.** A language that drops consonants from clusters it can't say breaks up a borrowed word's clusters with its epenthetic vowel instead, since loanwords are repaired by adding sounds far more than by losing them. So *Marta* might be *mareta* but never *mata*.

Nothing here is random. A borrowed word depends only on the language and its pronunciation, so it's the same in every text.

### Names

A name in a text is carried over, never translated, so it's borrowed: the noun file says how it's said, as an English speaker says it, and each language says it as [any borrowed word](#borrowed-words). Names are the only words borrowed so far.

A name is spelled with a capital on its first sound, after any prefix, as Irish writes *i nGaillimh* 'in Galway'. The IPA has no capitals.

### Agent nouns

A noun for one who does what a verb says, as *hunter* is one who hunts, is made from the verb in a language with an affix for it, glossed AGT, as Latin *vēnā-tor* 'hunt-AGT' and Turkish *oku-yucu* 'read-AGT' are. The [noun file](clause-format.md#noun-files) says which nouns are made so, as `hunter HUM hunt-AGT`, since that's what the word means, and each language says it its own way:

- **With an affix** on the verb's stem, a prefix or a suffix as the language's affixation leans, coined as its other affixes are. So *hunter* is the language's word for *hunt* with the affix, glossed `hunt-AGT`, and *the hunters* `hunt-AGT-PL`.
- **As a compound with 'person',** the verb's root modifying the language's word for 'person', on the side its [compounds](#compounds) put a modifier, as Mandarin *liè-rén* 'hunt-person' is. This needs compounds that are one word, since a verb can't be a possessor.
- **With a root of its own,** coined from the noun's meaning as any word is.

Nothing like WALS counts how languages make agent nouns, so the odds are guesses: an affix in 85% of languages that are concatenative and 60% of mixed ones, none in an isolating one, which has no affixes, and a compound with 'person' in 60% of the rest whose compounds are one word. Štekauer, Valera and Körtvélyessy's survey of word formation is where better ones would come from.

A word's stem is its root with the derivational affixes on it, and a compound's other root, and everything that inflects the word goes outside the stem, as Greenberg's universal 28 has it: a noun's number, case, possessor and article, and a verb's tense and agreement. Features with no form of their own are glossed in brackets after the stem, as in `hunt-AGT[SG]`. Where a noun's gender follows its form, it follows how its stem ends, the affix included, or for a compound, how its head ends.

### Compounds

A noun made of two words whose meanings still make up its own, as *watchtower* is a tower for watching, is said as the language says compounds. The [noun file](clause-format.md#noun-files) gives the two words in English order, the head last, as `watchtower THING watch.V+tower` and `lockpick THING lock+pick` do, and each language draws one way to say them all:

- **As one word,** the modifier's root beside the head's stem: before it, as English *watch-tower* and Mandarin *huǒ-chē* 'fire-vehicle' put it, or after it, as Indonesian *kamar tidur* 'room sleep', 'bedroom', does. The word is its head with the modifier on it: it inflects outside both, as in `watch-tower-PL`, its gender follows how the head ends, as French *timbre-poste* 'stamp-post' is masculine for *timbre*, and stress counts over the whole word. Some languages put a linker between the two, coined as an affix and glossed LNK, as German *Liebe-s-brief* 'love-LNK-letter' has *-s-*.
- **As a phrase,** the head with the modifier said as its possessor, with no article or number of its own, right beside the head and inside its adjectives, as French *tour de guet* 'tower of watch' is. Where the language marks the possessed noun, the head agrees with its modifier as third person singular and the modifier is plain, as in Turkish *göz doktor-u* 'eye doctor-3SG'. A possessor of the phrase's own takes that agreement over, as in *benim göz doktor-um* 'my eye doctor-1SG'. A verb or an adjective can't be a possessor, so a compound with one is a root of its own in such a language.
- **With a root of its own** for each, coined from the compound's meaning as any word is.

Bauer finds the modifier first in 9 of the 10 languages of his sample with adjectives before the noun, but in only 11 of the 21 with them after it, so its side follows the noun phrase's. Nothing counts the rest, so they're guesses: compounds are one word in 75% of languages, a phrase in 15% and roots of their own in 10%, and a quarter of the languages that take affixes and make them one word have a linker, as Germanic, Slavic and Greek do.

### Colexification

Languages divide meaning differently: Russian *ruka* is both 'hand' and 'arm', and many languages have one word for 'tree' and 'wood', or 'moon' and 'month'. So each language draws which meanings it says with one word, from CLICS⁴, which counts the meanings languages colexify across some 3,400 of them. Its concepts are Concepticon's concept sets, and those that are nouns, verbs or adjectives are the meanings that can be shared; any other meaning has a word of its own, as most of a text's do.

Each pair of concepts languages of three or more families colexify is drawn at how often they do: the share of each family's languages that do, averaged over the families with words for both, so that a family CLICS has many languages of counts as one with few. That puts 'hand' and 'arm' together a third of the time, 'moon' and 'month' two thirds of it, and 'think' as reflecting and as believing nearly always. Four pairs follow WALS instead: 'hand' and 'arm' (129A, 228 of 617 languages), 'finger' and 'hand' (130A, 72 of 593), 'green' and 'blue' (134A, 85 of 118) and 'red' and 'yellow' (135A, 15 of 117). CLICS's own rates for the first two come within a few points of WALS's, and its colours come from wordlists rather than studies of colour naming. The most often colexified pairs are drawn first, and a pair joins two groups only if CLICS counts every concept of one with every concept of the other, so drawing 'tree' with 'wood' and 'wood' with 'forest' makes 'tree' and 'forest' one word only if some languages say those two with one word too. Meanings the grammar says with closed-class words of its own, as 'be' is the copula and 'be able' a modal, share no word, since the lexicon never coins one for them.

Meanings that share a word get one root, coined from the commonest of them as it would have been anyway, and as long as its rank says; any other root is as it was. Each is glossed by what the sentence means, as `hand` in one sentence and `arm` in another, as a grammar glosses a root. A clause names a meaning by its word, with a sense in parentheses where a word has more than one of its part of speech, as `day(not-night)` (see [Words](clause-format.md#words)); the gloss leaves the sense out.
