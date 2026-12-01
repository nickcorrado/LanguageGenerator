# Politeness

How each line says how its hearer stands to its speaker, or that it's for no one in particular, and how a language says 'you' by it: French *vous* beside *tu*, German *Sie* beside *du*, Hindi's *tū*, *tum* and *āp*. Each language decides which 'you' a standing gets, what that 'you' is made from, and what agrees with it. Honorifics on the verb and the rest of what the roadmap calls registers are [still to build](#still-to-build).

English never shows any of this, so the clause file says what English can't: who's speaking to whom, and how they stand. That's a judgment of the story, not of the sentence, which [Glossing the hearer](#glossing-the-hearer) describes.

## Principles

- **Meaning, not form.** The clause says how the hearer stands to the speaker. Whether that standing gets *tu* or *vous* is the language's choice, as which pronouns there are is. Brown and Gilman trace European address from a semantic of power, where superiors got *vous* and gave *tu*, to one of solidarity, where strangers exchange *vous* and intimates *tu*. Swedish now says *du* to nearly everyone. The same standing gets different forms in different languages, and in the same language at different times.
- **The hearer belongs to the speech act.** Hengeveld and Mackenzie make the speaker and the addressee participants of every discourse act, and Brown and Levinson make relative power and social distance properties of every speaker and hearer. So the hearer goes on the utterance, beside who's addressed, and every utterance has one, whether or not anything in it shows it: someone in particular, who stands to the speaker some way, or no one in particular, as a sign's readers are.
- **A polite 'you' is borrowed, and agrees as what it borrows.** *Vous* is the second person plural, *Sie* the third person plural, and Italian *Lei* the third person singular feminine, and the verb agrees with each as with what it was. Comrie finds the finite verb agreeing with the form nearly everywhere, and predicate adjectives and nouns splitting: French *vous êtes gentil* 'you are kind' has a plural verb and a singular adjective.

## The hearer

```
record Message(Content Content, Hearer Hearer)
record Call(NounPhrase Addressee, Standing Standing)   // whoever's called is someone in particular
union Hearer(Particular, General)
record Particular(Standing Standing, NounPhrase? Addressee)   // someone in particular, as the stranger is to the old woman, called or not
record General                          // no one in particular, as a sign, a notice or a heading is to its readers
record Standing(Power Power, SocialDistance SocialDistance)   // the hearer's, against the speaker
enum Power { Above, Equal, Below }                 // the hearer above the speaker, as an elder or a lord is to most
enum SocialDistance { Close, Distant }             // close as family and friends are, distant as strangers are
```

- **Someone called is someone in particular,** so the addressee is a `Particular`'s, and the types can't call someone said to no one in particular. `SocialDistance` is named apart from the demonstratives' `Distance`.
- **No one in particular is a hearer of its own,** not a missing one. Text for whoever reads it, as a sign on a gate, a notice or a heading like *Item: Crow Feather* is, is said in a register of its own in some languages: Korean books and newspapers use a plain written style, *-n-da*, that's neither polite nor intimate, since nobody in particular is addressed, and Japanese written narration uses the plain *da* and *dearu* style rather than *desu* and *masu*. A narrator speaking to the player, as Hollow's does, has someone in particular.
- **A hearer is never unknown.** Where the story leaves how they stand unclear, the glosser judges it as a reader would; uncertainty isn't a meaning a language can say.
- **These are Brown and Levinson's P and D,** relative power and social distance, in as few steps as the languages here need. Their third variable, how much the act imposes, decides how indirectly a request is put, which no language here does yet.
- **The hearer may be several people,** as 'you' in the plural is, and then the standing is the group's as the speaker sees it.
- **A quote has its own,** since it's an utterance of its own, said by the quoting verb's subject. In *"You're late," she says*, the narrator speaks to the player and the old woman to the stranger, and each 'you' gets its form from its own standing.
- **Indirect speech has the line's.** In *I told you that you were late*, both 'you's are the hearer of the line.
- **Syntax says a line in a `Speech`,** the language and the line's hearer, and a quote starts one of its own, since the hearer is each line's, not the language's.

## Which 'you' a standing gets

A language with a distinction has a familiar 'you', its ordinary second person, and one or two polite ones. Each standing gets one of them by the language's rule, where there are two, which is the language's and not the pronoun's, since a culture that gives *vous* to strangers weighs every honorific it has the same way, as Korean speech levels and Korean address terms both follow age and rank:

| Hearer | Distance | By distance | By power | By both | Three degrees |
| --- | --- | --- | --- | --- | --- |
| Above | Distant | Polite | Polite | Polite | Honorific |
| Above | Close | Familiar | Polite | Polite | Honorific |
| Equal | Distant | Polite | Familiar | Polite | Honorific |
| Equal | Close | Familiar | Familiar | Familiar | Polite |
| Below | Distant | Polite | Familiar | Familiar | Polite |
| Below | Close | Familiar | Familiar | Familiar | Familiar |

- **By distance** is Brown and Gilman's semantic of solidarity, as most of Europe has it now: a stranger gets *vous*, whatever their rank, and a parent *tu*.
- **By power** is their semantic of power, where only those above get *vous*.
- **By both** is the two at once, as nineteenth-century Europe had it: a stranger or a superior gets *vous*, and a child gives one to a parent.
- **Three degrees** follow the same two dimensions further, as Hindi gives *tū* to children and intimates below, *tum* to friends and equals, and *āp* to elders and strangers.

A 'you' said to no one in particular, as on a sign, gets what a distant equal does, as German notices say *Sie* and French ones *vous*.

WALS 45A counts 136 of 207 languages with no politeness distinction in their pronouns, 49 with two degrees and 15 with more, whose proportions the degrees follow, leaving out the 7 that avoid pronouns. Helmbrecht notes that the sample leans toward Europe and South and East Asia, where these distinctions cluster. Nobody counts the rules, so each language draws one evenly, as a guess, whether or not it has two degrees of anything for it to divide.

## Where the polite 'you' comes from

| Source | Polite 'you' | To several | Agrees as | As in |
| --- | --- | --- | --- | --- |
| The second person plural | 2PL | 2PL | 2PL | French *vous*, Russian *vy*, Turkish *siz* |
| The third person plural | 3PL | 3PL | 3PL | German *Sie* |
| The third person singular | 3SG, feminine where third persons have gender | 3PL | 3SG, or 3PL to several | Italian *Lei* |
| A pronoun of its own | A new form | Another | 3SG, or 3PL to several | Spanish *usted* and *ustedes*, Hungarian *ön* |

- **A pronoun of its own** stands for the sources whose history isn't modeled: a noun, as *usted* comes from *vuestra merced* 'your grace', and a reflexive, as Hungarian *maga* and Hindi *āp* are. It's coined as the other pronouns are, short and kept apart from them, and takes the pronouns' case markers.
- **Three degrees** have the second person plural as their middle one, as Helmbrecht finds South Asian languages using it for the first step up, and one of the other three as their highest, as Marathi's highest is *āpaṇ*, a reflexive.
- **A borrowed form is the same word** as what it's borrowed from, which is the point: *vous* to one person is the word for 'you all'. It's glossed by what it means where it's said, `2SG.POL`, and the highest of three `2SG.HON`, not by what it's borrowed from.

Head's survey of respect in pronouns finds the plural the commonest source and the third person the next. The odds are guesses in that order, with a pronoun of its own between them.

## Agreement

The polite 'you' agrees as its source: the verb, a possessive affix and a relative word agree with *Sie* as a third person plural, and with *vous* as a second person plural, and so do things joined, as German *Sie und er* 'you and he' are a third person plural. A form with a gender, as *Lei* is feminine, agrees in it.

A predicate adjective agrees in number, and in gender where it has one, either with the form or with who's meant, as Comrie finds:

- **By form,** as the Russian short adjective *vy dobry* 'you are kind' is plural.
- **By meaning,** as French *vous êtes gentil* is singular, and Italian *Lei è stanco* 'you are tired', said to a man, is masculine, though *Lei* is feminine.

Corbett's agreement hierarchy has a predicate agree by meaning more readily than an attributive adjective and less readily than a pronoun. Each language draws one or the other, evenly, as a guess.

## Commands

A command to a polite 'you' is said as its agreement goes:

- **Agreeing as the second person plural,** it's the plural imperative, as French *asseyez-vous* 'sit down' is, or the second person plural present where the language has none, as any plural command is.
- **Agreeing as a third person,** it's the jussive, as Spanish *siéntese* and Italian *si sieda* are third person subjunctives, and German *setzen Sie sich* has *Sie* as the subject of a third person plural. Its subject is said as any subject is, so German says *Sie* and Spanish, which drops its pronouns, leaves *usted* unsaid.

A prohibitive goes the same way.

## Glossing the hearer

The glosser judges a hearer for every line, and for every quote inside one: who's speaking, who to, and how the hearer stands to the speaker, or that the line is for no one in particular. No one in particular is for what has no particular hearer, as a heading or a sign hasn't, and never for a hearer whose standing is hard to judge. A person reading the story would judge it from what the story shows: age, rank and office, as an elder, a lord or a king's soldier have them; whether the two have met; how they talk to each other; and the conventions of the kind of text, as a narrator speaking to a player is. A standing can change over a story, and each line says it as it stands then.

It's less certain than most of the glosser's judgments, and two careful readers could disagree on Marta and the stranger. A defensible choice matters less than a consistent one, since a reader notices a character switching between *tu* and *vous* more than either choice. Two things make it consistent:

- **The whole text as context.** Every request has the whole text in its system prompt, after the instructions, which a provider that caches reuses; Hollow is about 1,400 words.
- **A cast, judged once.** Before the sentences, the glosser judges the cast: each speaker, who they speak to, and how each hearer stands, with a few words saying why. Every request is given it, so the same pair is judged the same way across batches. It's kept at the top of the clause file as `# cast:` lines, so a re-gloss keeps it, and deleting it has it judged again.

No measure of Hollow changes, since English says nothing that's lost. It's checked by reading the cast and the lines: that each pair is judged as a reader would, the same way throughout, and that the narrator's lines agree.

## Still to build

| Item | Where it goes | Still to build |
| --- | --- | --- |
| Honorifics for the hearer on the verb, as Korean speech levels and Japanese *-masu* are, the roadmap's registers | The hearer, which every utterance has already | The markers, their degrees by the same rules, and a plain style for no one in particular, as Korean *-n-da* is |
| Honorifics for whoever's spoken of, as Korean *-si-* is for a king, and Hindi *ve* for a respected 'he' | A standing on a third person, against the speaker | Judging one for each noun phrase |
| Avoiding pronouns, as Japanese and Thai address with titles and kin terms, WALS 45A's 7 | The hearer | A noun for the hearer where the line has no vocative |
| A humble 'I', as Japanese *watakushi*, and Classical Chinese 'your servant' | The speaker's side of the standing | Their forms |
| Speech levels in the lexicon, as Javanese *ngoko* and *krama* | The hearer | Vocabularies of their own, with colexification |
| Requests put indirectly, as 'could you' for 'please' | Brown and Levinson's third variable, the imposition | The variable, and what each language does with it |
| More steps, as Hindi's *tū* is for the closest of all | A third distance, or more of power | A language that needs them |
| A polite pronoun of its own that agrees as a plural even for one person, as Hindi *āp* does | Its source | Its agreement |
| A polite 'you' kept where pronouns are dropped, as Spanish says *usted* more often than *tú*, whose verb already shows who's meant | Pronoun dropping | Odds for it |

The odds of the sources follow Head's order but are guesses; his counts would set them.
