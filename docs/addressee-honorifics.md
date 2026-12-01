# Addressee honorifics

How a language marks on the verb how the speaker stands to the hearer, whether or not the hearer is in the sentence: Japanese *taberu* beside polite *tabemasu* 'eats', Korean's speech levels from plain *-da* to deferential *-seumnida*, Tagalog's *po* and Thai's *khrap* at the end of a sentence. These are registers, and they need nothing of the clause file beyond the `hearer:` every line has.

The polite 'you' shows a hearer's standing only where the hearer is mentioned. Comrie divides honorifics by whose relation to the speaker they mark: the hearer's, someone spoken of's, or a bystander's. A register marks the first everywhere, so *the gate stands open* said to a stranger isn't what it is said to a child, as Japanese *mon wa aite imasu* isn't *mon wa aite iru*.

## Principles

- **Meaning, not form, again.** The standing is the utterance's already. Whether a language marks it on the verb, how many registers it tells apart and what each looks like are the language's.
- **One way of weighing a standing per language.** A culture that gives *vous* to strangers gives its polite verb to them too, as Korean speech levels and Korean address terms both follow age and rank. So the rule that decides which standings are polite, by distance, by power or by both, is the language's, and every honorific device follows it: the polite 'you' and the polite verb. What each device has is its own: a language can have a polite verb and one 'you', as Japanese does, or a polite 'you' and no polite verb, as French does.
- **It's the utterance's, so it goes on what the utterance says.** Antonov finds allocutive markers in main clauses, and Korean and Japanese put their speech levels on the verb that ends the sentence. A clause inside another, subordinate, relative, a complement or a standard, isn't said to anyone, and takes none; a quote is an utterance of its own, with its own.

## The language's side

```
enum AddressRule { ByDistance, ByPower, ByBoth }        // how two degrees divide standings, one per language
record Politeness(AddressRule Rule, PoliteYous Pronouns, bool PredicatesByMeaning, PoliteVerbs Verbs)
union PoliteVerbs(PlainVerbs, TwoRegisters, ThreeRegisters)
record PlainVerbs                                        // no marker for the hearer, as in most languages
record TwoRegisters(RegisterMarker Polite)               // plain and polite, as Japanese -masu
record ThreeRegisters(RegisterMarker Polite, RegisterMarker Formal)
union RegisterMarker(Bound, RegisterParticle)            // an affix on the finite verb, or a word of its own
record RegisterParticle(Particle Particle, Side Side)    // at the sentence's edge, as Thai khrap and Tagalog po
```

- **Registers are counted apart from the 'you'.** Two are plain and polite, glossed `POL`, as Japanese has them; three add a formal one, glossed `FORM`, as Korean's levels come to when its six are grouped by who gets them; it honors no one, only says how formally the line is put, so it keeps apart from `HON`, which honors someone. The plain register is unmarked, as Japanese *taberu* and Korean *-da* are bare beside their polite forms.
- **No one in particular gets the plain register,** as Korean books and newspapers are written in plain *-da* and Japanese narration in plain *da* and *dearu*. This differs from the polite 'you', where a sign's reader gets a distant equal's, as German notices say *Sie*: a verb's register says how a text is addressed, and text addressed to no one is plain.
- **Syntax says a line in a `Speech`** whose `Main` says it's the line's own clause; a clause inside another is said `Within`, which takes no register.

## Which register a standing gets

By the language's rule where there are two, and by the three-degree table where there are three, as the polite 'you' has them:

| Hearer | Distance | By distance | By power | By both | Three registers |
| --- | --- | --- | --- | --- | --- |
| Above | Distant | Polite | Polite | Polite | Formal |
| Above | Close | Plain | Polite | Polite | Formal |
| Equal | Distant | Polite | Plain | Polite | Formal |
| Equal | Close | Plain | Plain | Plain | Polite |
| Below | Distant | Polite | Plain | Plain | Polite |
| Below | Close | Plain | Plain | Plain | Plain |
| No one in particular | | Plain | Plain | Plain | Plain |

Nobody counts addressee honorifics: WALS has no chapter on them, and they cluster in East and South-East Asia, with Basque, Tibetan and a few others. So the odds are guesses: nine languages in ten have none, and of the rest, two in three have two registers. A register is a particle in an isolating language, and otherwise an affix seven times in ten, a prefix as often as the language's affixes are, and a particle the rest, as Tagalog *po* is beside its affixes; a particle goes last four times in five.

## Where the marker goes

- **An affix goes on the finite verb of each clause of the line's own,** outermost, outside tense, aspect and negation, as Korean's endings are, and inside a question's own affix, which goes on after, as Japanese *-masu-ka* has the question last. A command's verb takes it too, as Japanese *tabe-nasai* and Korean *meog-euseyo* 'eat' are polite imperatives, and so does a verb said impersonally over a clause, as an epistemic modal can be. Clauses joined as sentences and joined events each take it, since each is said as a clause of its own.
- **A particle goes once, at the edge of the whole utterance,** after a question's particle where both are last, as Thai *mai khrap* puts *khrap* last, and after who's called. It goes on a fragment too, as Tagalog *opo* is a polite 'yes' and Thai answers with *khrap* alone. A call takes none.
- **A copula with an affix is never dropped,** as Japanese polite *desu* stands where plain *da* can go, which is how a modal already keeps a copula.
- **A fragment with no verb takes no affix,** since there's nothing for it to go on, and a heading, which is said to no one by name, takes neither.

## Still to build

| Item | Where it goes | Still to build |
| --- | --- | --- |
| Allocutive agreement, as Basque *hika* marks the gender of a close hearer on every verb | A register that agrees | The hearer's gender, which a standing doesn't have |
| Particles that say the speaker's gender too, as Thai *khrap* and *kha* do | The particle | The speaker, which the utterance doesn't have |
| Registers fused with sentence type, as Korean has *-seumnida* for statements, *-seumnikka* for questions and *-sipsio* for commands | One marker for each register and sentence type | The fused markers |
| More registers, as Korean's six are | More degrees | A finer standing, as intimacy beside distance |
| A register in a clause under another, as very formal Japanese puts *-masu* there | The clauses that take one | When they do |
| A second-position particle, as Tagalog *po* follows the first word | The particle's place | What a question particle's second position already does, for this |
| Referent honorifics, as Korean *-si-* honors a subject | A standing for each person spoken of | Its own design |

Open still: Korean books are plain, but Korean signs are often in the semi-formal *-o* style, as *deureogaji masio* 'do not enter' is, so whether no one in particular is always plain, or plain only in narration, wants a look at more languages; and whether the three-degree table should follow the rule too.
