# Addressee honorifics: a design

A proposal for marking on the verb how the speaker stands to the hearer, whether or not the hearer is in the sentence: Japanese *taberu* beside polite *tabemasu* 'eats', Korean's speech levels from plain *-da* to deferential *-seumnida*, Tagalog's *po* and Thai's *khrap* at the end of a sentence. These are the roadmap's registers, and the first of the [politeness](politeness.md#still-to-build) items still to build. They need no change to the clause file and no new glossing, since every line already says its hearer. Nothing here is built yet.

## Why

The polite 'you' shows a hearer's standing only where the hearer is mentioned. *The gate stands open*, said to a stranger, comes out the same as said to a child, in every language here, though a Japanese speaker would say *mon wa aite imasu* to the stranger and *mon wa aite iru* to the child. Comrie divides honorifics by whose relation to the speaker they mark: the hearer's, someone spoken of's, or a bystander's. The polite 'you' is the first only where the hearer is a referent too; this design marks it everywhere, as Comrie's speaker-to-hearer axis has it.

Hollow is glossed with a hearer on every line already, so the languages that draw these would show the narrator's standing to the player on every one of its 190 sentences, the old woman's to the stranger on all of hers, and nothing changes in the glosses.

## Principles

- **Meaning, not form, again.** The standing is already the utterance's. Whether a language marks it on the verb, how many degrees it tells apart and what each looks like are the language's.
- **One way of weighing a standing per language.** A culture that gives *vous* to strangers gives its polite verb to them too, as Korean speech levels and Korean address terms both follow age and rank. So the rule that decides which standings are polite, by distance, by power or by both, becomes the language's, and every honorific device follows it: the polite 'you' now, the polite verb here, and referent honorifics later. What each device has is its own: a language can have a polite verb and one 'you', as Japanese does, or a polite 'you' and no polite verb, as French does.
- **It's the utterance's, so it goes on what the utterance says.** Antonov finds allocutive markers in main clauses, and Korean and Japanese put their speech levels on the verb that ends the sentence. A clause inside another, subordinate, relative or a complement, isn't said to anyone, and takes none; a quote is an utterance of its own, with its own.

## The language's side

```
enum AddressRule { ByDistance, ByPower, ByBoth }        // how two degrees divide standings, one per language
record Politeness(AddressRule Rule, PoliteYous Pronouns, PoliteVerbs Verbs, bool PredicatesByMeaning)
union PoliteYous(OneYou, TwoYous, ThreeYous)            // the polite 'you', as built, without its own rule
union PoliteVerbs(PlainVerbs, TwoRegisters, ThreeRegisters)
record PlainVerbs                                        // no marker for the hearer, as in most languages
record TwoRegisters(RegisterMarker Polite)               // plain and polite, as Japanese -masu
record ThreeRegisters(RegisterMarker Polite, RegisterMarker Honorific)
union RegisterMarker(Bound, RegisterParticle)            // an affix on the finite verb, or a word of its own
record RegisterParticle(Particle Particle, Side Side)    // at the sentence's edge, as Thai khrap and Tagalog po
```

- **The rule moves up** from the polite 'you' to the language, where both devices read it. The three-degree table stays as it is, since it already weighs power and distance together.
- **Degrees are counted per device.** Two registers are plain and polite, glossed `POL`, as Japanese has them; three add a deferential one, glossed `HON`, as Korean's levels come to when its six are grouped by who gets them. The plain register is unmarked, as Japanese *taberu* and Korean *-da* are bare beside their polite forms.
- **No one in particular gets the plain register,** as Korean books and newspapers are written in plain *-da* and Japanese narration in plain *da* and *dearu*. This differs from the polite 'you', where a sign's reader gets a distant equal's, as German notices say *Sie*: a verb's register says how a text is addressed, and text addressed to no one is plain.

## Which register a standing gets

As the polite 'you' does, by the language's rule where there are two, and by the three-degree table where there are three:

| Hearer | Distance | By distance | By power | By both | Three registers |
| --- | --- | --- | --- | --- | --- |
| Above | Distant | Polite | Polite | Polite | Honorific |
| Above | Close | Plain | Polite | Polite | Honorific |
| Equal | Distant | Polite | Plain | Polite | Honorific |
| Equal | Close | Plain | Plain | Plain | Polite |
| Below | Distant | Polite | Plain | Plain | Polite |
| Below | Close | Plain | Plain | Plain | Plain |
| No one in particular | | Plain | Plain | Plain | Plain |

Nobody counts addressee honorifics: WALS has no chapter on them, and they cluster in East and South-East Asia, with Basque, Tibetan and a few others. Most languages draw none, and the share that do, and how many degrees they have, are guesses.

## Where the marker goes

- **An affix goes on the finite verb of each main clause,** at the edge, outside tense and aspect, as Korean's endings are, and inside a question's own affix, as Japanese *-masu-ka* has the question after it. A command's verb takes it too, as Japanese *tabe-nasai* and Korean *meog-euseyo* 'eat' are polite imperatives. Clauses joined as sentences each take it, since each is said as a clause of its own; a subordinate, relative or complement clause, or a deranked one, takes none.
- **A particle goes once, at the sentence's edge,** after a question's particle where both are final, as Thai *mai khrap* puts *khrap* last. It goes on a fragment too, as Tagalog *opo* is a polite 'yes' and Thai answers with *khrap* alone.
- **A copula with an affix is never dropped,** as Japanese polite *desu* stands where plain *da* can go, which is how a modal already keeps a copula. A copular clause with no copula takes a particle, or the affix on its last word, as a question's affix goes where there's no verb.
- **A fragment with no verb takes no affix,** since there's nothing for it to go on.

These follow how a yes-no question's marker goes already, the finite verb's affix or a particle at the edge, through what `ClauseWords.Finite` says.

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

## How it's read and said

- **The clause file** doesn't change: `hearer:` already says everything this needs.
- **The politeness stage** draws the language's rule once, then the polite 'you' as now and the polite verb: none, two or three registers, and an affix or a particle, with a particle mostly last in the sentence, as most of these languages put them, which is a guess.
- **Settings** change shape: `politeness` becomes `address-rule` and `polite-pronouns`, of `None`, `Two` or `ThreeDegrees`, beside `polite-source` and `polite-predicates-by-meaning` as they are, and `polite-verbs` and `polite-verb-marker` are new.
- **Syntax** marks each main clause's finite verb, or the sentence's edge, as the utterance's `Speech` says, after its words and inside a question's marker, and keeps a copula that takes the affix.
- **The description** has a line for the registers and an example said at each.
- **The output** changes on every line, in languages with registers. Hollow and the story aren't glossed again.
- **The docs** move with it: grammar.md has registers under Verbs, politeness.md loses the item and says the rule is the language's, spec-format.md has the settings, and the roadmap's registers item keeps the referent honorifics.

## Open

- **Signs and books.** Korean books are plain, but Korean signs are often in the semi-formal *-o* style, as *deureogaji masio* 'do not enter' is; whether no one in particular is always plain, or plain only in narration, wants a look at more languages.
- **How rare,** and how often three registers come up beside two.
- **Whether the three-degree table should follow the rule too,** where a language with three registers and a by-power rule would give a distant equal the middle one.
- **The names:** `AddressRule`, `PoliteVerbs`, `RegisterMarker` and the settings'.
