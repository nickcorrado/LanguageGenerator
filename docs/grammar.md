# Grammar

How a language orders and marks its words, from the shape of its phrases to the clauses it can build. Each part draws on the [phonology](phonology.md) for the forms of its words, and `Syntax.Realize` uses all of it to turn a clause into words.

## Word order

Constituent order, the head directionality of each phrase type, and where obliques go: almost always after the verb and object in VO languages, and before them, between them or after them in OV ones, in WALS's proportions.

## Morphology

How fusional or isolating the language is, and whether it says things by ablaut, whether it prefixes or suffixes, which category values are zero-marked, and paradigms of exponents for nouns and verbs. Inflection goes outside a word's stem, its root with any derivational affixes on it, as Greenberg's universal 28 has it, so a marker that goes next to the root goes next to the stem, as an [agent noun](phonology.md#agent-nouns)'s plural goes outside its AGT.

### Inflection classes

A noun or verb paradigm can split into declensions or conjugations, up to five, as Latin's nouns fall into five declensions and its verbs into four conjugations. A class shares most of its exponents with the first and has its own in some cells, each overt affix's cell at even odds and at least one, as Latin's third and fourth declensions share the dative and ablative plural *-ibus*. Classes differ in their affixes: a zero stays zero in every class, and a particle, which belongs to its phrase, is the same in all of them, so an isolating language has one class of each. A class can also have an [ablaut](#reduplication-ablaut-and-mutation) of its own, 15% of the time where the first class says none of those values by one, as English's strong verbs say the past by *sang* where the rest add *-ed*; its ablaut cells don't count among its own affix cells, and it needs none of those. The ablaut takes the place of the cell's affix half the time, but never of a particle. How many there are is a guess, since neither WALS nor Grambank counts them: often several where a slot fuses categories, as Latin's and Russian's case and number endings do, and mostly one where each category has a slot of its own, as Turkish's do.

What puts a word in its class is one of three things, which each language draws:

- **Its gender,** for nouns, each gender's in one declension, as Russian's *-a* nouns are mostly feminine. Where there are more genders than declensions, the genders after the first ones share one, as Latin's neuters share the second declension with its masculines. An agreeing adjective takes the declension of the gender it agrees with, as Latin *bon-us domin-us* and *bon-a fēmin-a* do, and a word with no gender of its own, like a demonstrative, takes the first.
- **The sound its stem ends in,** by the kinds of sound a gender that follows form goes by: a front or open vowel, another vowel, or a consonant, the last two together where there are two classes. A third needs a syllable template with a coda, or no root would end in a consonant.
- **Nothing but the word,** as Latin's conjugations are, drawn from its meaning, with each class two thirds as common as the one before.

A derivational affix fixes the class of what it makes, as every Latin *-tor* noun is third declension: a derived stem's class follows its outermost derivational affix, by its last sound or its own draw, so every [agent noun](phonology.md#agent-nouns) made with an affix is in one class. A [compound](phonology.md#compounds)'s class is its head's, as its gender is. Pronouns have one class, and take the first declension's case markers where they take the nouns'.

### Reduplication, ablaut and mutation

A cell of a paradigm can say its values by doing something to the stem, beside its marker or in its place:

- **Reduplication** copies the stem or part of it: all of it, as Indonesian *rumah-rumah* 'houses' does, or, before the stem, its first consonant and vowel, as Tagalog *su-sulat* 'will write' does, or, after it, its last syllable. How a language uses it follows WALS 27A: not productively in 55 of 368 languages, full alone in 35 and full and partial in 278. A copy goes before the stem 80% of the time, and where partial is productive it's partial 60% of the time. Where there's any, a noun's plural takes it rarely, 1% of the time, and a verb's imperfective 15%, as Rubino finds continued or repeated action among what reduplication says of verbs. The copy replaces the cell's marker, and is glossed with a tilde, `PL~dog`, by Leipzig's rule 10.
- **Ablaut** changes the root's last vowel, as *sing* has *sang*. WALS 20A's ablaut beside concatenation is a kind of fusion here, 1 of 79 OV languages and 3 of 63 VO ones in its counts. Such a language says a verb's every tense but the present by one, or its perfective where there's no tense, as Hebrew and Arabic do, in place of the marker, and a noun's plural by one half the time, as Arabic's broken plurals are, beside the marker half the time, as German *Gäst-e* is. Elsewhere a noun's plural takes one rarely, 0.6% of the time. Each value puts a vowel of its own in the root, one of the plain short vowels with commoner ones likelier, and a root that already has that vowel takes a second, which is no other value's, so every form differs from the plain one and from each other. A diphthong or a long vowel changes by its quality, and a long vowel stays long where the language has the long one. It applies before the sound changes, which treat the result as any other form, and is glossed with a backslash on the stem, `sing\PST`, by rule 4D.
- **Mutation** changes the stem's first consonant, where it starts with one, as Fula marks number on its nouns. 3% of languages have it, and they mark the plural by it 80% of the time, beside the marker. It's one of four kinds, each kept where it pairs at least two consonants the language has: voicing, plosives to fricatives, plosives to voiced nasals, and fricatives to plosives. It applies before the sound changes and is glossed as ablaut is.

An agreeing adjective copies or changes its stem as a noun of its declension would, as Tagalog *maganda* 'beautiful' has *magaganda* and Arabic *kabīr* 'big' has *kibār*. The language description names each process on the paradigm or class it's in.

### Stem slots and irregular words

A paradigm can have a stem besides the plain one, which some of its cells are built on, as Latin's perfects are built on *amāv-*, *monu-* and *scrīps-*. Stems are kept by slot, as Aronoff and Bonami and Boyé argue, since what picks a stem needn't share features with what else picks it:

- **A verb paradigm** has a past stem, a perfective stem or both, about as often as WALS 79A finds verbs suppletive by tense or aspect: of 193 languages, 36 by tense, 10 by aspect, 24 by both and 123 by neither, drawn among what the paradigm has. With both, a cell that's past and perfective is built on the perfective's. An isolating language has none, as Veselinova finds none in Southeast Asia.
- **A noun paradigm** has a plural stem 15% of the time where nouns have a plural and words inflect, a guess, as no survey counts noun suppletion, set below the verbs' since Veselinova finds verbs supplete more.
- **Each class builds each stem its own way:** with a formative on the side affixes go, 35% of the time, as Latin's perfects take *-v-*, *-u-* or *-s-*; by a copy of the stem, 10% where the language reduplicates, as *mo-mord-* 'bit'; by an [ablaut](#reduplication-ablaut-and-mutation), 20% where its cells don't already say the stem's values by one; or not at all, using the plain stem. What builds a stem says nothing its cells don't, so it's part of the stem, glossed by the root's meaning, as *amāv-it* is 'love-3SG.PRF'.
- **An agent noun** made with an affix goes on another verb stem 20% of the time, as Latin *-tor* goes on the stem of the perfect participle.

A common word can keep what its class wouldn't give it, as Bybee finds common words keep what rarer ones level away, with chances falling with its rank in [frequency](word-model.md#frequency) and nothing past the thousandth:

- **A suppletive stem,** a root of its own in a slot, as *go* has *went*: for a verb 60% of the time at the top, falling by a factor of e every 25 ranks, so a language with a past stem has a few suppletive verbs, the commonest likeliest, as Veselinova finds one to ten; for a noun 15%, falling by a factor of e every 40 ranks, as *person* has *people*.
- **A stem with a vowel of its own,** as *sing* has *sang* where its class makes the past some other way: for a verb 25%, falling by a factor of e every 200 ranks, and for a noun 10%, every 150, as *foot* has *feet*.
- **A suppletive comparative,** for an adjective, only where the comparative is an affix, as Bobaljik finds no suppletive comparative that's a word: 60%, falling by a factor of e every 50 ranks, so 'good' and 'many' are likeliest. It keeps its affix, as *bett-er* and Latin *mel-ior* do.
- **A class against its stem's shape,** 15% of the time, falling by a factor of e every 200 ranks, where classes go by shape.
- **The copula** keeps stems as 'be', the commonest verb, would, as English *is* has *was* and Latin *est* has *fuit*, each a syllable, as the copula is.

A stored stem is glossed as a portmanteau with its slot's values where nothing else in the word says them, `go.PST`, or with a backslash where only its vowel differs, `sing\PST`; where an affix says them, as Latin *tul-ī* 'carry-1SG.PRF' has one, by its meaning alone, so each value is glossed once. A word records the lexeme it realizes, so syntax finds *went* as *go*'s. A compound keeps its head's stems, each with its modifier on it, as *firemen* has *men*. The language description gives each class's way of building each stem and each word's kept stems.

## Alignment and cases

Nominative–accusative, ergative–absolutive or neither, in WALS's proportions, which cases exist, and whether each semantic role is marked by a case, an adposition or nothing.

The oblique roles sit on a semantic map, a graph whose edges are the ways languages mark two roles alike: recipients with goals, as English *to* does, goals with locations, as Japanese *ni* does, possessors with sources, as Romance *de* does, companions with instruments, as English *with* does in about a quarter of languages, beneficiaries with recipients, as the Latin dative does, and a few more. Each language divides the map into connected regions, one marker apiece, so a role without a marker of its own takes its neighbors'.

How many regions get a case follows WALS's counts of case inventories, favoring the genitive, dative and locative as Blake's case hierarchy does, and the rest get an adposition, a short word of its own, before or after its noun as the language's adpositional phrases go.

## Noun phrases

### Gender

None, masculine and feminine, those and a neuter, or animate and inanimate, in WALS's proportions, assigned by meaning (people by sex, as a noun file says) and, in about half the languages with gender, by the root's last sound too. Agreeing adjectives, and in some languages verbs, take a marker for their noun's gender.

### Pronouns

One short form per person and number, with inclusive and exclusive 'we' in some languages, and none at all in others; masculine and feminine (and sometimes neuter) forms in the third person, or the second and third, in about a third of languages; case markers shared with nouns where nouns have a case slot of their own; and whether subject pronouns are usually dropped, leaving the verb's agreement to say who.

### The polite 'you'

A 'you' for the hearer's standing, as every line says it: one for everyone in about two thirds of languages, as WALS 45A counts them, and otherwise a familiar one and a polite one, which a distant hearer gets, or one above the speaker, or either, or three degrees, as Hindi has *tū*, *tum* and *āp*. The polite one is the second person plural, as French *vous* is, a third person, as German *Sie* and Italian *Lei* are, or a word of its own, as Spanish *usted* is, and the verb agrees with it as with what it's borrowed from, while a predicate adjective agrees with it either by its form or by who's meant, as French *vous êtes gentil* is singular. [politeness.md](politeness.md) has the whole of it.

### Honorifics for whoever's spoken of

How a language honors the people a line speaks of, by the standing the clause gives each, and lowers the speaker before a hearer they defer to, by the same rule as its polite 'you'. Each is the language's own choice, and likelier where it already says its hearer's standing:

- **An honored pronoun:** the third person plural said of one, as Hindi *ve* is, or a word of its own.
- **A mark on the verb of an honored subject:** an affix next to the root, as Korean *-si-* is, or plural agreement, as Hindi has.
- **A mark on an honored person's noun:** an affix, as Korean *-nim* and Nahuatl *-tzin* are, or a title beside it, as Thai *khun* is.
- **A humble 'I':** said to a hearer the rule honors, a word of its own, as Korean *jeo* is, or one from a noun that agrees as a third person, as Spanish *su servidor* does.

Respect is an agreement feature, so the verb's mark goes in every clause whose subject is honored, not only the line's own, as a register's does; the hearer is honored as they stand, and the speaker never. [referent-honorifics.md](referent-honorifics.md) has the whole of it, and [honorific and humble verbs](#honorific-and-humble-verbs) do the same with words.

### Numerals

Decimal, vigesimal with tens below twenty (Basque *hogeita hamazazpi*, 'twenty and seventeen', is 37), or words for only the first few numbers and then 'many', in WALS's proportions, before or after the noun as WALS has them. Compound numbers mostly put the largest part first, and in some languages a noun after a numeral stays singular, as in Turkish *üç kurt* 'three wolf'.

Ordinals follow WALS's types too: most languages have a word of their own for 'first', some for 'second' as well, and build the rest from cardinals with a marker on the whole numeral (*thirty-seven-th*), a prefix, a suffix or, in isolating languages, a word, as Mandarin puts *dì* before *sān* for 'third'; others build every ordinal, and some just use the cardinal.

### Possessors

Marked on the possessor with a genitive case or an adposition, on the possessed noun with an affix agreeing with the possessor (Hungarian *a király ház-a* 'the king house-3SG'), on both (Turkish *kral-ın ev-i*), or on neither, in WALS's proportions. Possessors go where the language's adpositions put their objects, per Greenberg's Universal 2, and where only the possessed noun is marked, the affix alone says 'my' or 'his'.

A possessed noun is definite, as 'my dog' is, unless it's said to be indefinite, as 'a dog of mine' is. Every language puts its possessor in the article's place, as English does, so a definite possessed noun takes no article, which makes it what Lyons calls a determiner-genitive language. A language that keeps the article beside a possessor, as Italian *il mio amico* 'the my friend' does, is on the [roadmap](roadmap.md#noun-phrases).

### Articles

A definite article, an indefinite one, both or neither, in WALS's proportions. Each is a word at the edge of the noun phrase or an affix on the noun, and an indefinite article is often the word for 'one', for one thing only, so 'dogs' stays bare.

In most languages with gender, articles agree with their noun's gender, and in some a definite article agrees in number too, as Spanish has *el*, *la*, *los* and *las*. In some languages the definite article is the demonstrative.

### Demonstratives

'This' and 'that', telling apart two distances, three, as Spanish *este*, *ese* and *aquel* do, or none, in WALS 41A's proportions, before or after the noun or, rarely, an affix on it, as WALS 88A counts them, agreeing with it as articles do.

Standing alone, a demonstrative is mostly the same word, as WALS 42A counts, and *here* and *there* are mostly the demonstratives marked as places, as Japanese *koko-ni* 'this place-LOC' is, or else words of their own. Some languages keep the definite article beside a demonstrative, as Greek *aftó to spíti* 'this the house' does.

### Quantifiers and indefinites

*All*, *every*, *some*, *many*, *few*, *most* and *no*, each a word before or after its noun, outside its numeral, as the [noun phrase model](noun-phrase-model.md) lays out. *Some*, *no* and *every* take an article's place, so none goes with one, and *many* and *few* say how many, as a numeral does. A part of something, as in 'most of the men', 'three of the dogs' or 'all of us', has its portion's word outside the whole it's a part of, which is a noun phrase, a pronoun or a demonstrative, and *every* there is 'each'. 'All dogs' and 'most dogs' are a part of dogs in general. A part agrees as its whole does, except that 'each of them' agrees as one and 'two of them' as two.

*Someone*, *nothing*, *everywhere*, *never* and the rest are made from question words, as Japanese *dare-ka* 'who-INDF' is, from nouns for 'person', 'thing', 'place' and 'time', as English *some-body* is, or from words of their own, in WALS 46A's proportions. In most languages *nobody* takes the verb's negation too, as Russian *nikto ne prišël* 'nobody not came' does, as WALS 115A counts them.

### Adjectives

Before or after the noun, as each language's noun phrases go, and either bare, agreeing with the noun in number and case, or with the whole phrase marked once at its edges.

### Names

A name is a noun of its own, carried over from the text in the language's own sounds (see [Names](phonology.md#names)). It's already singular and definite, so it takes no article, number or demonstrative, and nothing else that describes it. It does take case, a relative clause, and the standing a line gives its bearer, so an honored name gets the honorific affix or title any honored noun does. Its gender follows what the noun file says it names, as any noun's does, so *Marta* is feminine where the language has gender by sex. A gloss shows it as written.

## Verbs

### Negation

A word before or after the verb, a prefix or suffix on it, or a word on each side, like French *ne … pas*, in WALS's proportions, with isolating languages using words where others would use affixes.

### Commands

An imperative with its own form for singular and plural, for only one of them or for both alike, often a bare stem, or none at all, leaving the ordinary second person, in WALS's proportions. Prohibitives use the imperative, where there is one, or the second person, with ordinary negation or a negator of their own, like Latin *nē*.

A command can have someone besides 'you' do something: 'let's go' and 'let me go' are hortatives, and 'let him go' and 'let the dog sleep' jussives, which WALS 72A calls hortatives alike. In some languages these are like the imperative, as Hungarian *várj* 'wait', *várjunk* 'let's wait' and *várjon* 'let him wait' are, with a marker of the imperative's kind in its place, one for the first person and one for the third, and no tense or agreement. Elsewhere they're the ordinary present with a particle of its own beside it, as English *let*, Hungarian *hadd* and Russian *pust'* are, one word for both persons, before or after the verb as the language's particles go. WALS counts the first kind in 154 of 375 languages, whose singular imperative is like their plural, so it's drawn only where there's an imperative for both numbers, as often as gives 154 of 375 overall. Some languages use a subjunctive instead of a particle, which WALS doesn't tell apart from it, and which there isn't yet. Whoever's to do it is said as any subject is, as the dog is in 'let the dog sleep', where a command to 'you' says no subject. A command to a polite 'you' goes as its agreement does: the plural imperative where it agrees as the second person plural, as French *asseyez-vous* is, and the jussive where it agrees as a third person, as Spanish *siéntese* and German *setzen Sie sich* are. A negated one takes the prohibitive's negator, where there is one, as Latin *nē* goes with the jussive too, and the ordinary present where the language doesn't forbid with its imperative.

### Registers

A marker on the verb saying how the speaker stands to the hearer, whoever the sentence is about, as Japanese *tabemasu* is a polite *taberu* 'eats', in about one language in ten, as a guess, since nobody counts them. A language has two registers, plain and polite, or three, as Korean's levels come to when grouped, and gives them by the same rule as its polite 'you', with text said to no one in particular plain. The marker is an affix on the finite verb of each clause of the line's own, outermost, as Korean's endings are, keeping a copula that would otherwise drop, or a particle at the edge of the sentence, as Thai *khrap* and Tagalog *po* are. A clause inside another takes none, and a quote takes its own. [addressee-honorifics.md](addressee-honorifics.md) has the whole of it, and [honorifics for whoever's spoken of](#honorifics-for-whoevers-spoken-of) go on the verb too.

### Honorific and humble verbs

Words of their own for a few everyday verbs, by the same rule as the polite 'you', each the language's own choice:

- **Honorific words,** for an honored subject's act, as Korean *jumusida* is 'sleep' and Japanese *meshiagaru* 'eat'. One takes the place of the honorific affix, never goes beside it, so a verb is honored once. They're likelier where the language honors whoever it speaks of some other way.
- **Humble words,** for an act toward someone honored by a subject who isn't, as Korean *deurida* is 'give' to them: an act whose object, recipient or goal is honored. Some languages also use them for the speaker's own acts said to an honored hearer, as Japanese *mairu* 'come' is. They're likelier where the language has honorific words.
- **An affix for an act toward someone honored,** as Middle Korean *-zop-* was, on a verb with no humble word, beside an affix for an honored subject.

Each language has words for the first three to all of a list of everyday meanings, eating, sleeping, saying, going and coming among them, and they're roots, glossed `sleep.HON` and `give.HUMB`. They go wherever the verb's honor does, in every clause, but not in a passive, which keeps its plain verb. [honorific-verbs.md](honorific-verbs.md) has the whole of it.

### Passives

A passive marked on the verb, next to its root, in WALS's proportions for each alignment: most nominative-accusative languages have one, but few ergative ones, whose patients already take the intransitive subject's case.

The agent is a role on the [semantic map](#alignment-and-cases), marked like an instrument, a source or a place, or by a word of its own like English *by*. A language without a passive says the active, with the agent as subject, or 'they' where nobody says who.

A passive is of a predicate, a verb or a causing, so *the wolf was killed* is the passive of causing it to die, which Turkish says *öl-dür-ül-dü* 'die-CAUS-PASS-PST', the passive outside the causative as Baker's Mirror Principle has it. Which of a causing's arguments became the subject the clause says, the causee in *the dogs were fed* and what it ate in *the fish was fed to the dogs*, and whichever wasn't stays where it was.

### Causatives and the alternation

What someone brings about, as in *the cold killed the crops*, *he fed the dogs* and *she made him wait*, is causing a whole event, its causee the subject of what's caused, as the [predicate model](predicate-model.md#causing) lays out, and so is the caused side of a pair like *she turns the key*, which causes *the key turns*.

A direct causing of a verb is said as one verb, as Haiman and Dixon find direct causation said compactly: with the language's causative affix, glossed CAUS, as Turkish *ye-dir* 'eat-CAUS' is, which WALS 111A finds in 278 of 310 languages and an isolating language never has. Comrie's hierarchy places the causee: the object where what's caused has none, as Turkish *köpek-ler-i ye-dir-di* 'fed the dogs' has it, a recipient where it has one, as French *il a fait manger la soupe aux enfants* 'he made the children eat the soup' marks it, and marked as an agent where a recipient is taken too. An indirect causing, as in *she made him wait*, a causing of anything but a verb, as in *make it thicker*, and any causing in a language without the affix, are said with a verb 'make', whose complement is what's caused, with the causee as its subject, as WALS 110A counts. A passive of one with its causee promoted is the passive 'make', as in *he was made to wait*.

A verb that pairs a change with its causing, which the [verb file](clause-format.md#verb-files) says with its place on Haspelmath's scale, takes a form of its own in each language, drawn for the meaning: the caused side marked, a causative, as Turkish *öl-dür* 'die-CAUS' is; the uncaused side marked, an anticausative, as Russian *dver' otkryla-s'* 'the door opened-MID' is; both, as Japanese *ag-ar-u* 'rise' and *ag-e-ru* 'raise' are, which a language says with its middle and its causative, since it has no markers of their own for them; neither, a labile verb, as English *break* is; or a root of its own for the caused side, glossed as what it causes, as *die.CAUS* is 'kill'. What happens most on its own, as *boil* does, is likeliest causative, and what's mostly brought about, as *break* is, likeliest anticausative. A verb that doesn't pair is never anticausative, and its causing takes the affix.

The uncaused side's marker is Kemmer's middle, which so often marks both a change with no cause given and a reflexive, as Russian *-sja* and Spanish *se* do, an affix on the side the language's others go, which a little over half of languages with affixes have, a guess. Each language leans, as Nichols, Peterson and Barnes find: toward marking the caused side, as Turkish and Indonesian do, the uncaused one, as Russian and the Romance languages do, neither, as English mostly doesn't, or no side much more than another, which makes its form four times as likely for each verb. The odds by band and lean are guesses after Haspelmath's scale.

### Reflexives, reciprocals and the antipassive

Who's in a role the clause's subject already fills, as in *she saw herself*, is a reflexive, and each of the subject's doing it to the others, as in *they saw each other*, a reciprocal, each an argument bound to its clause's subject, as the [predicate model](predicate-model.md#reflexives-and-reciprocals) has them. A causee is bound to the causer, as in *she made herself eat*, and what's caused to the causee, as in *she made him wash himself*.

A language says a reflexive in one of the shapes Faltz and Schladt find:

- **A word of its own,** the same for every person, as Russian *sebja* and Mandarin *zìjǐ* 'self' are.
- **A word of its own for the third person alone,** as German *sich* and French *se* are, with the plain pronoun in the first and second, as in *ich wasche mich* 'I wash me', since those can't mean anyone but the speaker or the hearer anyway.
- **A noun with the subject as its possessor,** 'body' or 'head', as Basque *bere burua* 'his head' and Hausa *kansa* 'his head' are, which is where Schladt finds reflexives most often come from.
- **The subject's pronoun with a marker after it,** glossed `REFL`, which Faltz calls an adjunct, so the reflexive changes for person as the pronoun does. It's a suffix, as in English *him-self*, Dutch *zich-zelf* and Japanese *kare-jishin*, inside the pronoun's case, as *kare-jishin-o* 'he-REFL-ACC' has it, or in an isolating language a word of its own, as Irish *é féin* is. Every one Faltz gives follows its pronoun.
- **Rarely, the subject's plain pronoun,** as Old English *hine* 'him' was.

The odds among them are guesses. A verb of an act on one's own body, which the [verb file](clause-format.md#verb-files) tags `BODY`, takes the [middle](#causatives-and-the-alternation) in place of a reflexive object where the language has one, as Kemmer finds languages with a light reflexive and a heavy one use the light one for grooming, moving the body and changing posture, as Russian *my-t'-sja* 'wash-REFL' does beside *videt' sebja* 'see self'.

A reciprocal is said as the reflexive is, as French *se* and German *sich* are both; with a word of its own, as English *each other* and Russian *drug druga* are; or with an affix on the verb in place of its object, as Swahili *pend-an-a* 'love-RECP-FV' and Turkish *gör-üş* 'see each other' are, which an isolating language can't have. WALS 106A finds 44 of 175 languages saying it as their reflexive and 115 with a form of their own, which is split evenly between a word and an affix, a guess. In any role but the object, as in *they talked to each other*, a reciprocal the language says with an affix is said as its reflexive.

An object that's there but not said, as in *the hunter is eating*, is an antipassive's to say, where the language has one: an affix on the verb, glossed ANTIP, as Chukchi *ine-* is, after which the verb is intransitive, so its subject takes an intransitive subject's case. WALS 108A finds one in 48 of 194 languages, mostly ergative, and an isolating language has none; the odds by alignment are guesses. A language without one leaves the object out, as English does. A causee whose act has its object unsaid is the object, as in *he fed the dogs*.

### Perfect, progressive and habitual

'Has gone', 'is waiting' and 'used to go', each by an affix, a word of its own, or an auxiliary verb that takes the tense and agreement, as a [modal verb](#modals) does. The progressive is a viewpoint, as the perfective and imperfective are, the habitual says what's seen recurs, and the perfect is a relative tense, as Comrie, Bybee and Hengeveld and Mackenzie have them, so 'has been waiting' and 'used to be waiting' each say both.

A perfect follows WALS 68A: none in about half of languages, which say it as a perfective past, or over an imperfective as that imperfective, as Russian does, and otherwise from 'have', as English does, from 'finish', as in much of Southeast Asia, or another way, as French *est venu* uses the copula.

A progressive is mostly the copula that says where, as Spanish *está esperando* is, or 'sit', as Dutch *zit te wachten* is, and where there's none it's an imperfective, as a habitual is in most languages.

Beginning and ceasing to do something are verbs, 'begin' and 'stop', in most languages, and an inceptive or cessative on the verb in some, as Russian *za-pel* 'started singing' is.

### Modals

'Can', 'may', 'must' and 'should', each by an affix on the verb, as Turkish *-ebil*, a word of its own, or a verb, as French *pouvoir*, in WALS 74A's proportions. A modal verb takes the tense and agreement and leaves the verb bare beside it, before it in VO languages and after it in OV ones, as auxiliaries go.

Ability and permission often share a marker, as English *can* does, and so do 'must' and 'should', as French *devoir* does, along a semantic map like the [subordinators'](#subordinate-clauses), and a shared marker is glossed by what it means in each use.

Epistemic 'might' and 'must', the speaker's judgment of the whole clause, as in 'he must have left', are an affix, a particle or an impersonal verb with the clause as its complement, as Greek *borí na éfige* 'it may that he left' is, in WALS 75A's proportions, and share the situational markers as often as WALS 76A counts.

### Stacked operators

Any number of negations, modals and aspects, each said where its scope puts it, as Baker's Mirror Principle has it: an affix or a particle next to what it's over, and a modal verb or an auxiliary outside it, taking the tense, with what's inside bare beside it. So 'must be able to swim', 'has had to leave' and 'he may have to leave' are each said, and a negation under a modal affix goes inside it, as Turkish *git-me-meli* 'must not go' has it, apart from *gid-eme-z* 'cannot go'. A verb inflects for the outermost viewpoint on it, and 'want', 'begin' and 'stop' fold onto what's already there, as Japanese *tabe-taku-nai* 'eat-DESID-NEG' is 'doesn't want to eat'. [Stacked operators](stacked-operators.md) has the details.

## Clauses

### Copular clauses

A short copula, glossed COP, which some languages leave out in the present, and adjectives that either take it or inflect like verbs themselves, as in Mandarin *māo dà* 'the cat is big', each in WALS's proportions. Most languages say where something is with a verb of their own, glossed be.at, like Spanish *estar* beside *ser*, and the rest with the copula. What something is like, as in *she is like her mother*, takes the copula, with the similative's marker on the likeness.

### Copula-like verbs

Dixon's copula-like verbs say what their subject is as the copula does, with a meaning of their own, as the [predicate model](predicate-model.md#copula-like-verbs) lays out: becoming, as in *the moss grows thicker*; remaining, as in *you will remain in the circle*; and appearing, as in *it seems strange*, or to a sense, with the subject what's perceived, as in *you look terrible*, which Viberg calls source-based perception. Each is a verb in the copula's place, never dropped as the copula can be, which takes the honorific affix as the copula does.

Becoming with an adjective is a verb of its own, as German *werden* and Japanese *naru* are, or an affix, glossed INCH, that makes a verb of the adjective, as Turkish *kalın-laş* 'thick-INCH' does, and a noun or a place takes the verb either way. Remaining is a verb of its own. Appearing has a verb for 'seem', and one for each sense the language tells apart, which Viberg's hierarchy, sight, hearing, touch, then smell and taste, says goes from the top: a language with a verb for a sense has one for each sense above it, and the senses below share the lowest one's, as Swahili *-sikia* is both 'hear' and 'feel', but for sight's, which Viberg finds rarely stretched to the others, so where only sight has a verb, 'seem' says the rest. In a language whose adjectives are verbs, the adjective after any of these but an inchoative is said bare beside it, as Mandarin *biàn dà* 'become big' has it.

Nobody counts these, so the odds are guesses: an affix for becoming in three languages in ten that have affixes, and verbs for the senses most often for sight alone or sight and hearing, and for all five in one language in ten.

### Existentials

'There is a map in the watchtower' says that something is, and where, which many languages say unlike 'the map is in the watchtower', as Creissels' survey of inverse-locational predication finds. Its verb is the one that says where, as Japanese *aru* and Finnish *olla* are, 'have', as Mandarin *yǒu* and Spanish *hay* are, or a word of its own, glossed EXIST, as Turkish *var* and Hebrew *yesh* are.

In the subject's place goes what's said to be, so the clause is ordered as one saying where it is; the place, with what's said to be in the object's place, as Russian *v dome sobaka* 'in house dog' and Japanese *tsukue ni hon ga aru* 'desk at book is' have it; nothing, with it in the object's place too, as Spanish *hay un mapa* has it; or a word standing in, the language's 'there', as English *there*, French *y* and Italian *ci* are, or a dummy 'it', as French *il* and German *es* are, left unsaid where pronouns are dropped. What's said to be is the object of 'have', in the object's case, and the subject otherwise, wherever it goes. In the subject's place it's agreed with as any subject is, and elsewhere the verb agrees with it, as Russian and English do, or stays third person singular, as Finnish *on* and French *il y a* do, as 'have' always does. The verb that says where is left out where the copula that says where would be, as Russian *v dome sobaka* has none; a word of its own and 'have' are always said.

Many languages have a word of their own for 'there isn't', glossed NEG.EXIST, as Turkish *yok*, Hebrew *eyn* and Mandarin *méiyǒu* are, which Croft finds languages gaining and losing in a cycle. Where there's one, a negation right over the verb takes it in place of both, which then takes the tense and agreement the verb would, as Turkish *yok-tu* 'there wasn't' takes the past, and so does the negation a negative indefinite brings, as in Turkish *kimse yok* 'nobody is there'. An honored subject takes the honorific word for 'exist', where the language has one, as Korean *gyesida* and Japanese *irassharu* are, in place of any of these, and the humble speaker the humble one, as Japanese *orimasu* is.

Nobody counts these, so the odds are guesses: the verb that says where most often, then a word of its own, and 'have', which is mostly areal, only in a language that says what someone has with 'have', half of those; the place in the subject's place most often, and an expletive least; and a word for 'there isn't' in two languages in five.

### Predicative possession

'I have a book' is said in one of the five ways Stassen finds, in WALS 117A's proportions: with a verb for owning, as English *have* and Mandarin *yǒu* are, in 63 of 240 languages; with what's had as the owner's companion, 'I am with a book', as Swahili *ni-na kitabu* has it, said with the copula that says where, in 59; with the owner as a topic, 'as for me, a book is', in 48; as a place, 'at me is a book', in 48; and with a genitive, 'my book is', as Turkish *kitab-ım var* has it, in 22. Of those that say it as a place, some mark the owner as a place is marked, as Russian *u menja kniga* and Finnish *minulla on kirja* do, and some as a recipient is, as Latin *mihi est liber* and Hungarian *nekem van* do; WALS doesn't split them, so how many do which is a guess.

A place, a genitive and a topic are each said with the language's [existential](#existentials), with what's had as what's said to be, so they take its verb, its order and its word for 'there isn't', as Turkish *param yok* 'money-1SG NEG.EXIST' says 'I have no money'. The topic goes first, in the case a subject takes, and is said even where pronouns are dropped, since the verb agrees with what's had. What can't take the owner as its possessor, a pronoun, things joined, or a noun with a possessor already, and an owner a relative clause or a question takes out, are said as a place where the language would use a genitive, as Turkish says a definite thing had as *kitap sen-de* 'the book is at you'.

Each is a clause of the kind it's said as, before anything reads its roles, so a relative clause on the owner relativizes a place where the language says it as one, as Russian *u kotorogo* 'at whom' does, and a relative pronoun for a person is 'who' in any role.

A language says that something is with 'have', or makes a perfect with it, only where 'have' says what someone has, as Spanish *hay* comes from *haber* and the European 'have' perfects from the verb for owning.

### Experiencers

Who feels, wants, knows or perceives something is the subject of its verb, as English says *I like it*, in a language Bossong calls generalizing, but many languages say some of these verbs with the experiencer marked and what's felt as the subject, which the verb agrees with, as Spanish *me gusta el pan* 'to me pleases the bread' does, as the [predicate model](predicate-model.md#experiencers) lays out. Which verbs these are is a fact about their meaning, which a [verb file](clause-format.md#verb-files) gives: emotion, wanting, knowing or perceiving. A language inverts none of them, as English, some, as Spanish says *gustar* so and *amar* not, or many, as Icelandic and the Celtic languages do, and draws for each verb whether it does from its kind, emotion likeliest and perceiving least, as Haspelmath finds 'like' marked so most often in Europe and 'see' and 'know' least.

An experiencer that isn't the subject is marked as the language marks one other role: a recipient, as Spanish and Hindi mark it; a place, as Irish *tá eagla orm* 'fear is on me' does; a possessor, as Bengali *amar bhalo lage* 'my good feels' does; or an object, as Latin *me pudet* 'me shames' does. It goes where a subject would, as Hindi *mujhe roṭī pasand hai* 'to me bread pleasing is' has it, with what's felt where an object would, in the case a subject takes, and is honored as a subject is. Where what's felt is a clause, or nothing, the verb has no subject and agrees as a third person singular, as Russian *mne nužno idti* 'to me needed to go' and *mne strašno* 'to me fearful' do, and a clause it takes shares its subject with the experiencer. The clause is recast so before anything reads its roles, so a relative clause on the experiencer relativizes the role it's said in. Who something seems so to, as in *it seems strange to me*, is marked the same way, as French *il me semble* has it.

Nobody counts these, so the odds are guesses: marked as a recipient in seven languages in ten, and inverting none in nearly half, some in a third and many in a fifth.

### Questions

Yes-no questions by a particle, first, last or after the first word, as Mandarin *ma* and Russian *li* go, by an affix on the verb, by putting the verb first, as German does, or by intonation alone, in WALS 116A's and 92A's proportions.

Questions with 'who', 'what', 'where', 'when', 'why' and 'how' put their question word first, as in English, or leave it in its place, as in Mandarin, in the share WALS 93A counts for each word order. A question word takes its role's case, as Turkish *nere-den* 'where from' does.

### Coordination

'And', 'or' and 'but' between noun phrases, adjectives and clauses. 'And' between nouns is the word for 'with' in nearly half of languages, as WALS 63A counts them, so 'the dog with the cat slept', and the same word joins clauses in some languages and not others, or none at all, as WALS 64A has it. Things joined by 'and' are plural to what agrees with them, or dual where the language has one, and 'you and I' is 'we'.

Events joined under one tense and sentence type, as in 'she turns and walks away', are each said as a clause at the shared tense, with a subject the one before shares left unsaid.

### Subordinate clauses

Clauses saying if, when, before, after, until, because and in order to, each marked by a word at the start of the clause, a word at its end or a suffix on its verb, as WALS 94A counts them by word order. In OV languages they nearly always come first; in VO languages conditionals do, as Greenberg's Universal 14 has it, and reason and purpose clauses mostly follow.

Some languages strip a subordinate verb of its tense and agreement, as WALS 125A to 127A count for purpose, 'when' and reason clauses, and leave out a subject the two clauses share. The three are drawn together, from the 143 languages counted for all of them, since a language strips purpose clauses first: nearly every one that never does so there never does so in the others either, as Cristofaro's hierarchy has it.

Subordinators share markers along a semantic map of their own, as German *wenn* is both 'if' and 'when' and English *since* both 'after' and 'because', and a reduced clause can be marked like a role on the [role map](#alignment-and-cases), as a purpose clause is 'for drinking' with a dative or English *to drink* with its 'to'.

### Relative clauses

Before or after their noun, as WALS 96A counts them for each order of verb and object, at the edge of the noun phrase.

The noun's role in one is left empty, as Turkish *kitab-ı al-an öğrenci* 'the student who bought the book' leaves it, said by a relative pronoun at its start in that role's case, as German *der*, *den* and *dem* are, which is mostly the language's question word, or by an ordinary pronoun in its place, for subjects, objects and obliques each, in WALS 122A's and 123A's proportions and following Keenan and Comrie's Accessibility Hierarchy.

A relative clause is marked by a word beside its noun, as English *that* and Mandarin *de* are, by an affix that makes its verb a participle, as Turkish *-an* does, or by nothing.

### Complement clauses

Clauses as the objects of verbs, split as Noonan splits them by time reference: what's said, known or seen, with a time of its own, and what's wanted, tried or begun, whose time the main verb sets.

Each kind is marked by a complementizer at its start, as English *that*, at its end, as Japanese *to*, or as a suffix on its verb, or by nothing, as in Mandarin, and its verb may be deranked, as Turkish *git-mek* 'go-INF' is, and then marked like an object or a goal, as English *to go* is.

How 'want' is said follows WALS 124A: a verb whose complement leaves its subject implicit or expresses it, as Greek *thélo na páo* 'I want that I go' does, or an affix or a word on the verb of what's wanted, as Japanese *tabe-ta-i* 'eat-DESID-PRS' is 'wants to eat'.

A complement that keeps its verb goes last in its clause or where the object goes, as its complementizer leans, and what someone says word for word is a quotation, marked with the complementizer, as Japanese *to* is, with a word of its own, as Turkish *diye* 'saying', or not at all.

### Comparison

'Marta is taller than the men' as WALS 121A's types have it: with the standard marked like a place, mostly 'from', as in Turkish ('tall from the men'), with a particle like English *than*, as the object of a verb meaning 'exceed', as in Yoruba ('she is tall, exceeds the men'), or as two clauses, 'Marta is tall, the men are not tall'.

A comparison is a grade of any adjective, what *be* says, a noun's or a manner's, as the [degree model](degree-model.md) lays out, and the language's type says it wherever it is. In a noun phrase or a manner, the standard goes on the side the language puts standards, outside the noun and its adjectives, as English *stronger arms than yours* has it. Exceeding and two clauses are clause constructions, so a language comparing that way says a noun phrase's comparison as a relative clause, 'arms that are strong, exceed yours', or 'arms that are strong' with 'yours are not strong' after them, and a manner's with 'exceed' beside it or with a second clause denying it. A noun phrase with a relative clause of its own has both, the comparison's nearer the noun, where its adjective would be: 'arms that are strong, exceed yours, that I saw'.

The standard can be a clause, as in 'warmer than it should be': balanced after a particle, as English and Russian *čem* have it, deranked in the standard's role, as Turkish *bekle-diğ-im-den* 'expect-NMLZ-1SG-ABL' is 'than I expected', or as the object of 'exceed', and in two clauses, 'it is warm, it should not be warm', where the language compares that way or can't derank the clause yet, as a copular one or one with a modal can't be. The clause leaves out its word where it's the comparison's, as comparative deletion has it, unless it's the verb.

Every language can say 'taller' with no standard, by a word like Turkish *daha* 'more', before or after the adjective as the language's adjective phrases go, which leans with its order of verb and object as WALS 83A and 91A count together, or an affix like English *-er*, and some mark the adjective beside a standard too, as English does and most languages of the other types don't. In a manner, the marker goes inside the one that makes the adverb. 'Much', as in 'much taller', is said with the language's 'very' for now.

Similes, 'it shines like water', take a word for 'like' or an affix on what something is like.

### Adverbs

Words of their own like 'now' and 'again'; manner adverbs made from adjectives, as the adjective itself, with an affix like English *-ly*, or with a word beside it like Mandarin *de*; times marked like places in most languages, as English *at night* and Turkish *gece-de* 'night-LOC' are; durations marked like an object, like a time or by a word for 'for'; and a word for 'very' on the same side as other degree words.

Adverbs and obliques go nearer the verb by what they say, manner nearest and time furthest, mirrored before the verb, and adjectives after the noun mirror the English order in most languages.

## Fragments

Lines with no verb, as game text is full of: a noun phrase on its own, as in 'an old iron key', in the case a noun is cited in; an oblique on its own, as in 'for your ears', marked as it is in a clause; a heading, as in 'Item: Rusty Key', its label and title each cited, with a pause between them written as a colon; an interjection, as in 'hello', a short root of its own, and 'yes' and 'no', words of their own as in English; and an addressee alone, as in 'stranger!', in the vocative where the language has one. Any of them but a heading can be said to someone, who comes first, as before a clause, but after an interjection or an answer.
