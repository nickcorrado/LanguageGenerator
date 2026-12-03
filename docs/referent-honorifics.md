# Referent honorifics

How a language marks the standing of whoever it speaks of, and lowers the speaker before whoever it speaks to. Some examples:

- Korean *halmeoni-kkeseo ga-si-eoss-da* 'grandmother went' has *-si-* for her, where *dongsaeng-i ga-ss-da* 'my little brother went' has none.
- Hindi *ve* 'they', said of one respected person, takes a plural verb.
- Nahuatl puts *-tzin* on a respected person's name.
- Korean *jeo* 'I' is said to someone the speaker defers to, and *na* to anyone else.

[politeness.md](politeness.md) and [addressee-honorifics.md](addressee-honorifics.md) cover how the hearer's standing is said. Comrie divides honorifics by whose relation to the speaker they mark: the hearer's, the relation of someone spoken of, or a bystander's. This doc covers the second, and the speaker's own side of the first.

## Principles

- **Meaning, not form, a third time.** The clause says how the speaker regards each person it speaks of, as a standing, the same way a hearer's is said. Whether that standing gets an honorific, and what kind, is up to the language.
- **One rule, still.** The address rule that decides which hearers get the polite 'you' and the polite verb decides which people spoken of are honored, since a culture weighs a standing the same way whoever holds it. Korean honors a grandmother whether she's spoken to or spoken of.
  - Under the rule *by distance*, a stranger spoken of is honored too, as Japanese uses honorific verbs for the acts of customers and outsiders.
- **Respect is an agreement feature.** Corbett counts it beside person, number and gender: a verb agrees with an honored subject, as Korean *-si-* and Tamil *-ār* do, and as Hindi's plural verb does.
  - So it goes wherever agreement goes, in every clause and not only the line's own. A relative clause's verb agrees with an honored head, as in Korean *o-si-n bun* 'the person who came', which a register never does.
- **Only a third person needs a standing of its own.** Nothing a speaker says of themselves honors them. The hearer's standing already belongs to the line, so 'you' as a subject takes the hearer's: Korean *eodi ga-se-yo?* 'where are you going?' has *-si-* for the hearer. Only someone spoken of, who isn't speaking or spoken to, needs a standing written.
- **The humble 'I' belongs to the hearer, not to anyone spoken of.** Korean *jeo* goes to whoever the speaker defers to, whatever the sentence is about. So it needs nothing new from the clause, and it follows the rule as the polite 'you' does.

## Who's spoken of

```
union Regard(Standing, Unregarded)    // how the speaker regards someone spoken of
record Unregarded                     // a thing, or people the speaker regards no way in particular
record NounPhrase(Nominal Head, Propositional? Relative, Regard Regard)
```

- **A standing is the same record a hearer's is,** with power and social distance measured against the speaker, and it's judged the same way. A standing is also judged as things stand at that moment: Marta's standing toward the king is the one she holds when she says it.
- **Unregarded is a meaning, not a missing standing.** It covers:
  - things, as a gate or a dog is;
  - people nobody in particular is meant by, as *nobody*, *few travelers* and hunters in general are.

  It isn't for indefinites as such. An unknown visitor is someone in particular, and Korean *nugu-ga o-syeoss-eoyo?* 'who came?' honors them. The glosser writes a standing wherever the speaker has someone in mind.
- **What refers back takes its antecedent's,** as it takes its person and number. That covers a relative clause's gap and relative word, and a dependent clause's shared subject.
- **A possessor has its own,** since 'the king's house' speaks of the king.
- **A pronoun's standing can't simply be a new field on `Pronoun`.** `Pronoun` is the key a language looks its forms up by, and only a third person has a standing of its own. Giving it a field that first and second persons must leave empty would make the parser patch what the types allow. So `Pronoun` becomes a union by person instead, each case holding only what that person can have:
  - the first person takes clusivity;
  - the second person takes nothing beyond the hearer;
  - the third person takes a regard.

  The forms are looked up by a key of their own. This is the biggest churn in the work.

In the clause file, a standing goes in a noun phrase's parentheses, as anything else that goes with a noun does. A pronoun with one gets parentheses too:

```
the king does not know that this village exists
  know.NEG  subject:(king.DEF standing:above.distant)  object:[that  exist  subject:village.PROX]  hearer:equal.distant

my husband kept it before he died
  keep.PST.PFV  subject:(husband possessor:1SG standing:equal.close)  object:3SG.N  hearer:equal.distant
  before  die.PST.PFV  subject:(3SG.M standing:equal.close)
```

- **The parser can't require a standing,** since it can't tell a person from a thing: the noun file is optional and doesn't cover every noun. A noun phrase with no standing is unregarded, and the glosser is told to write one for every person in particular.
- **A first or second person with a standing is an error,** since the speaker never regards themselves and the hearer's standing is on the line.

## The language's side

```
record Politeness(AddressRule Rule, PoliteYous Pronouns, bool PredicatesByMeaning, PoliteVerbs Verbs, Honoring Honoring, HumbleIs Humble)
record Honoring(HonoredThirds Pronoun, SubjectHonorific Verb, NounHonorific Noun)
union HonoredThirds(PlainThird, HonoredThird)                              // the third person's pronoun for someone honored, if any
record HonoredThird(HonoredSource Source, Lexeme Singular, Lexeme Plural)  // borrowed from the third person plural, or its own
union SubjectHonorific(NoSubjectHonorific, Bound, HonorificPlural)
union NounHonorific(NoNounHonorific, Bound, HonorificTitle)                // on an honored person's noun: nothing, an affix, or a word of its own
record HonorificTitle(Particle Particle, Side Side)                        // as Thai khun and Burmese U come before a name
union HumbleIs(PlainI, HumbleI)
record HumbleI(HumbleSource Source, Lexeme Singular, Lexeme Plural)        // its own, or from a noun
```

An honored person gets up to three marks, each the language's choice, and the speaker gets the humble 'I'. All of them follow the rule as two degrees do, honored or not, since nothing here needs a third step yet.

| Device | Kinds | As in |
| --- | --- | --- |
| A pronoun for someone honored | None; the third person plural, agreeing as plural; a pronoun of its own, agreeing as singular | Hindi and Persian *ve* and *išān* 'they' for one person; Japanese *ano kata*, Thai *thân* |
| The verb, with an honored subject | None; an affix of its own; plural agreement | Korean *-si-*, Japanese *o-V-ni naru*; Hindi *pitā-jī ā rahe haiṁ* 'father is coming', with a plural verb |
| A mark on an honored person's noun | None; an affix; a title, a word of its own | Korean *-nim*, Nahuatl *-tzin*, Japanese *-san*; Thai *khun*, Burmese *U* and *Daw* before a name |
| The humble 'I' | None; a pronoun of its own, agreeing as the first person; one from a noun, agreeing as the third | Korean *jeo* and *jeohui*, Japanese *watakushi*; Spanish *su servidor* 'your servant', Classical Malay *hamba*, Thai *khâaphacâo* |

- **A borrowed form is the same word** as what it's borrowed from, as with the polite 'you'. *Ve* said of one person is the word for 'they', and it agrees as one.
- **Plural agreement goes as far as agreement goes.** The verb, a possessive and a relative word agree as plural, and a predicate adjective agrees by form or by meaning, by the same draw as the polite 'you', since Corbett's hierarchy is the same.
- **A pronoun or noun of its own stands for a history this doesn't model,** as with the polite 'you'. *Su servidor* and *hamba* are nouns for 'servant', and *watakushi* first meant 'private'. Each is coined short and kept apart from the other pronouns.
- **The noun's mark goes on the head of the honored person's noun phrase,** a possessor's included. An addressee gets it by the hearer's standing, so calls show it: *Marta-san!* An affix goes next to the noun's root, inside its case, as in Korean *seonsaeng-nim-i* 'teacher-HON-NOM'. A title goes beside the noun, inside its determiners, before it seven times in ten, as a guess.
- **A pronoun said for someone honored is dropped as any pronoun is** where the language drops its subjects, and so is a humble 'I'; the verb still shows them where it agrees.
- **The verb's affix goes next to the root, outside only the passive,** so inside tense, aspect and negation, as Korean *ga-si-eoss-da* has *-si-* before the past *-eoss-*. It also goes inside a register, as in Japanese *o-kaki-ni nari-masu*. It's agreement, so it goes in every clause whose subject is honored: relative, subordinate and complement clauses too, and commands, where the subject is the hearer. A copula that carries it isn't dropped, as Korean *seonsaengnim-i-si-da* 'is a teacher' keeps *i-* for *-si-*.

## Which standings are honored

By the rule, for someone spoken of and for the hearer alike:

| Standing | By distance | By power | By both |
| --- | --- | --- | --- |
| Above, distant | Honored | Honored | Honored |
| Above, close | Plain | Honored | Honored |
| Equal, distant | Honored | Plain | Honored |
| Equal, close | Plain | Plain | Plain |
| Below, distant | Honored | Plain | Plain |
| Below, close | Plain | Plain | Plain |
| Unregarded | Plain | Plain | Plain |

- **A subject is honored by its own standing.** A third person has its written regard, the hearer has theirs, and the speaker never is.
- **Things joined are honored if every one is,** as a guess, since nobody counts what languages do with *the king and his soldiers*.
- **The humble 'I'** goes to a hearer the rule honors. A hearer who's no one in particular gets the plain 'I', as Korean books say *na* in their plain style.
- **An inclusive 'we' is never humble.** It includes the hearer, and nobody lowers their hearer: Korean *jeohui* is only exclusive.

Nobody counts these, and WALS has no chapter on any of them. They look more widespread than registers: Hindi, Tamil, Persian and Nahuatl have them with no register at all. They cluster where the polite 'you' does. So the odds are guesses, set higher where a language already has a polite 'you' or registers. For a language with either, they'd be:

- an honored pronoun half the time, borrowed from the plural two times in three;
- a verb that marks an honored subject one time in four, by an affix as often as by the plural;
- a noun mark one time in four;
- a humble 'I' one time in three.

Where a language has neither, each is three in a hundred. An affix is a prefix as often as the language's affixes are. The verb's mark is the plural in an isolating language, and the noun's is a title there and three times in ten elsewhere, as a register's particle is.

## Glossing who's spoken of

The glosser writes a standing for every person in particular that a line speaks of, judged as the hearer's is: from age, rank and office, whether the two know each other, and how the speaker talks about them. Bitterness doesn't lower a king, since honorifics follow standing more than mood, but open contempt can, since an honorific can be withheld from someone scorned.

The cast keeps these consistent. Beside who speaks to whom, it says how each speaker regards each person they speak of, in lines like `# cast: Marta of the king: above.distant, a distant ruler she resents`, and every line follows it.

Every Hollow line that speaks of a person changes, so Hollow is re-glossed whole. That re-gloss needs the user's key. No measure changes, so the check is reading the cast and the standings, as it was for the hearer.

## Still to build

| Item | Where it goes | Still to build |
| --- | --- | --- |
| Honorific words, as Korean *japsusida* is 'eat' for someone honored and Japanese *meshiagaru*, with Javanese *krama inggil* and Tibetan *zhesa* as whole vocabularies | The lexicon | Words that replace others, with colexification |
| Humble verbs, as Japanese *o-V-suru* and Korean *deurida* 'give' lower the speaker's act toward someone honored | The object's standing, which this writes | An affix and words of their own |
| Honorific case markers, as Korean *-kkeseo* for an honored subject and *-kke* for an honored recipient | The case markers | A second set |
| The hearer weighing in, as Korean drops *-si-* for a father spoken of to a grandfather, and Japanese humbles its own boss before an outsider | The rule, with the hearer's standing beside the referent's | A rule for each and odds for them |
| A third degree, as Hindi *āp* is above *ve* for someone spoken of | More degrees | A language that needs them |
| Honored things, as Japanese *o-taku* 'your house' and Korean *jinji* 'meal' for someone honored | A possessor's standing on what it has | When a language honors what someone has |
| Bystander honorifics, as Dyirbal's mother-in-law language is said within earshot of certain kin | A bystander on the utterance | Who's listening, which the clause doesn't have |
| The verb's mark in a deranked clause that shares its subject, as Korean *-si-* goes on a converb | The shared subject | The main clause's subject, passed down to where it's left out |
| A question word for someone honored, as Korean *nugu-ga o-syeoss-eoyo?* 'who came?' honors an unknown visitor | A standing on a question word | Writing one |

## Glosses

- **Honoring a person is `HON` throughout:** the honored pronoun's `3SG.HON`, the verb's mark, as Korean *-si-* is usually glossed, and the noun's, as the highest polite 'you' is already `2SG.HON`.
- **The highest of three registers becomes `FORM`.** It honors no one, and only says how formally the line is put, so it no longer shares a gloss with honoring someone, and a verb can't read *sleep-HON-PST-HON*.
- **The humble 'I' is `1SG.HUMB`,** kept apart from the noun file's `HUM` for a human being.

## Narration

A narrator is a speaker like any other, so it writes a standing for each character it speaks of. Korean and Japanese novels narrate without referent honorifics, but tales told to children honor a king. That's what narration does in each language, which waits for a setting of its own; the clause says how the narrator regards them either way.
