# Politeness: a design

A proposal for the polite 'you': French *vous* beside *tu*, German *Sie* beside *du*, Hindi's *tū*, *tum* and *āp*. Each line says how its hearer stands to its speaker, or that it's for no one in particular, and each language decides which 'you' that standing gets, what that 'you' is made from, and what agrees with it. It takes the roadmap's Politeness item as far as pronouns and commands; honorifics on the verb and the rest of what the roadmap calls registers are left for later, under [Roadmap items](#roadmap-items). It needs the jussive, which is still to build (see [Commands](#commands)). Nothing here is built yet.

## Why

Every language has one 'you' for each number, whoever is spoken to. WALS 45A, Helmbrecht's, counts 207 languages: 136 with no politeness distinction in their pronouns, 49 with two degrees, as *tu* and *vous* are, 15 with more, as Marathi's are, and 7 that avoid pronouns for politeness and use titles and kin terms instead, as Japanese and Thai do. Helmbrecht notes that the sample leans toward Europe and South and East Asia, where these distinctions cluster, and puts the share with none nearer three quarters in a more balanced one. Even so, a quarter of languages or more make a choice that no generated language can make.

Hollow has a 'you' in nearly every quote. The old woman, Marta and the miller each speak to a stranger, the stranger answers them, and the narrator speaks to the player throughout, so every line of a translation into a language like French would have to make the choice.

English never makes it, so the clause file has to say what it can't: who's speaking to whom, and how they stand. That's a judgment of the story, not of the sentence, and the hardest one the glosser has been asked to make; [Glossing the hearer](#glossing-the-hearer) has how it's made.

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

## Which 'you' a standing gets

A language with a distinction has a familiar 'you', its ordinary second person, and one or two polite ones. Each standing gets one of them by the language's rule:

| Hearer | Distance | By distance | By power | By both | Three degrees |
| --- | --- | --- | --- | --- | --- |
| Above | Distant | Polite | Polite | Polite | Most polite |
| Above | Close | Familiar | Polite | Polite | Most polite |
| Equal | Distant | Polite | Familiar | Polite | Most polite |
| Equal | Close | Familiar | Familiar | Familiar | Polite |
| Below | Distant | Polite | Familiar | Familiar | Polite |
| Below | Close | Familiar | Familiar | Familiar | Familiar |

- **By distance** is Brown and Gilman's semantic of solidarity, as most of Europe has it now: a stranger gets *vous*, whatever their rank, and a parent *tu*.
- **By power** is their semantic of power, where only those above get *vous*.
- **By both** is the two at once, as nineteenth-century Europe had it: a stranger or a superior gets *vous*, and a child gives one to a parent.
- **Three degrees** follow the same two dimensions further, as Hindi gives *tū* to children and intimates below, *tum* to friends and equals, and *āp* to elders and strangers.

A 'you' said to no one in particular, as on a sign, gets what a distant equal does, as German notices say *Sie* and French ones *vous*.

WALS 45A counts the degrees, which follow its proportions, leaving out the 7 languages that avoid pronouns, which are under [Roadmap items](#roadmap-items). Nobody counts the rules, so their odds are guesses.

## Where the polite 'you' comes from

| Source | Polite 'you' | To several | Agrees as | As in |
| --- | --- | --- | --- | --- |
| The second person plural | 2PL | 2PL | 2PL | French *vous*, Russian *vy*, Turkish *siz* |
| The third person plural | 3PL | 3PL | 3PL | German *Sie* |
| The third person singular | 3SG, feminine where pronouns have gender | 3PL | 3SG, or 3PL to several | Italian *Lei* |
| A pronoun of its own | A new form | Its plural | 3SG, or 3PL to several | Spanish *usted* and *ustedes*, Hungarian *ön* |

- **A pronoun of its own** stands for the sources whose history isn't modeled: a noun, as *usted* comes from *vuestra merced* 'your grace', and a reflexive, as Hungarian *maga* and Hindi *āp* are. It's coined as the other pronouns are, short and kept apart from them, and takes the pronouns' case markers.
- **Three degrees** have the second person plural as their middle one, as Helmbrecht finds South Asian languages using it for the first step up, and one of the other three as their highest, as Marathi's highest is *āpaṇ*, a reflexive.
- **A borrowed form is the same word** as what it's borrowed from, which is the point: *vous* to one person is the word for 'you all'. It's glossed by what it means where it's said, `2SG.POL`, not by what it's borrowed from.

Head's survey of respect in pronouns finds the plural the commonest source and the third person the next; the odds follow that order, with numbers still to settle (see [Open](#open)).

## Agreement

The polite 'you' agrees as its source: the verb, a possessive affix and a relative word agree with *Sie* as a third person plural, and with *vous* as a second person plural. That's what `Syntax.AgreementOf` returns for it, so they need nothing more, and joined arguments agree by it too, as German *Sie und er* 'you and he' are a third person plural.

A predicate adjective or noun agrees in number, and in gender where it has one, either with the form or with who's meant, as Comrie finds:

- **By form,** as the Russian short adjective *vy dobry* 'you are kind' is plural.
- **By meaning,** as French *vous êtes gentil* is singular, and Italian *Lei è stanco* 'you are tired', said to a man, is masculine, though *Lei* is feminine.

Corbett's agreement hierarchy has a predicate agree by meaning more readily than an attributive adjective and less readily than a pronoun, and a language here draws one or the other; how often each is drawn is a guess.

## Commands

A command to a polite 'you' is said as its agreement goes:

- **Agreeing as the second person plural,** it's the plural imperative, as French *asseyez-vous* 'sit down' is, or the second person plural present where the language has none, as any plural command is.
- **Agreeing as a third person,** it's the jussive, as Spanish *siéntese* and Italian *si sieda* are third person subjunctives, and German *setzen Sie sich* has *Sie* as the subject of a third person plural.

The second needs the jussive, WALS 72A, which the [clause model](clause-model.md#roadmap-items) already allows and no stage yet says. It comes first, or with this: a language whose polite 'you' agrees as a third person would otherwise have no way to tell that 'you' to do anything. A prohibitive goes the same way.

## Glossing the hearer

The glosser judges a hearer for every line, and for every quote inside one: who's speaking, who to, and how the hearer stands to the speaker, or that the line is for no one in particular. No one in particular is for what has no particular hearer, as a heading or a sign hasn't, and never for a hearer whose standing is hard to judge. A person reading the story would judge it from what the story shows: age, rank and office, as an elder, a lord or a king's soldier have them; whether the two have met; how they talk to each other; and the conventions of the kind of text, as a narrator speaking to a player is. A standing can change over a story, and each line says it as it stands then.

It's less certain than most of the glosser's judgments, and two careful readers could disagree on Marta and the stranger. A defensible choice matters less than a consistent one, since a reader notices a character switching between *tu* and *vous* more than either choice. Two things make it consistent:

- **The whole text as context.** Each batch now sees the three sentences before it, too few to know who's speaking, let alone how they stand. The whole text goes in the system prompt, which is cached, and Hollow is about 1,400 words.
- **A cast, judged once.** Before the sentences, the glosser judges the cast: each speaker, who they speak to, and how each hearer stands, with a line saying why. Every batch is given it, so the same pair is judged the same way across batches. It's kept at the top of the clause file as the sentences are, so a re-gloss keeps it, and deleting it has it judged again.

No measure of Hollow changes, since English says nothing that's lost. It's checked by reading the cast and the lines: that each pair is judged as a reader would, the same way throughout, and that the narrator's lines agree.

## Roadmap items

What the design takes without another redesign, beyond what it builds:

| Item | Where it goes | Still to build |
| --- | --- | --- |
| Honorifics for the hearer on the verb, as Korean speech levels and Japanese *-masu* are, the roadmap's registers | The hearer, which every utterance has already | The markers, their degrees by the same rules, and a plain style for no one in particular, as Korean *-n-da* is |
| Honorifics for whoever's spoken of, as Korean *-si-* is for a king, and Hindi *ve* for a respected 'he' | A standing on a third person, against the speaker | Judging one for each noun phrase |
| Avoiding pronouns, as Japanese and Thai address with titles and kin terms, WALS 45A's 7 | The hearer | A noun for the hearer where the line has no vocative |
| A humble 'I', as Japanese *watakushi*, and Classical Chinese 'your servant' | The speaker's side of the standing | Their forms |
| Speech levels in the lexicon, as Javanese *ngoko* and *krama* | The hearer | Vocabularies of their own, with colexification |
| Requests put indirectly, as 'could you' for 'please' | Brown and Levinson's third variable, the imposition | The variable, and what each language does with it |

## How it's read and said

- **The clause file** has a `hearer:` on the first line of every line, beside `addressee:` where there is one, and in every `quote:`: `hearer:below.distant` for someone in particular, their power against the speaker, `above`, `equal` or `below`, then their distance, `close` or `distant`, and `hearer:general` for no one in particular. A call, or a line with an addressee, is to someone in particular. Like `addressee:`, it's refused on a line joined to another and in a clause inside another unless that clause is quoted.
- **The parser** builds a `Hearer` on every `Message` and a `Standing` on every `Call`, and refuses a line without one.
- **A generator stage** after the pronouns, the commands and the jussive draws the language's degrees by WALS 45A, its rule, its sources, and whether a predicate agrees by form or by meaning, and coins a polite pronoun of its own where the source calls for one.
- **`PronounSystem`** gives a second person pronoun for a standing: its form, and the person and number it agrees as.
- **Syntax** says each message with its hearer, a quote with its own: a second person pronoun as its standing's form, or a distant equal's for no one in particular, a second person possessor and a command's 'you' with it, agreement by the form, and a predicate as the language draws. A language with no distinction says everything as now.
- **The glosser** takes the whole text as context, judges the cast first and keeps it in the clause file, and writes the hearer on every line. Hollow and the other examples are glossed again for it.
- **The output** changes on every line whose 'you' gets a polite form, in the languages with a distinction.
- **The docs** move with it: grammar.md has politeness under Pronouns, and Commands takes the polite command; clause-format.md has `hearer:`; clause-model.md's utterance has the hearer; and the roadmap's item moves out, keeping honorifics on the verb and the rest of its registers.

## Open

- **More steps,** if a language turns up that needs one: a third distance for intimates, as Hindi's *tū* is for the closest, or more of power.
- **The odds of the sources,** after Head's counts, which should be checked before they're set.
- **Pro-drop,** since Spanish says *usted* more often than *tú*, whose verb already shows who's meant, where a third person verb doesn't.
- **A pronoun of its own that agrees as a plural** even for one person, as Hindi *āp* does.
- **The names:** `Hearer`, `Particular`, `General`, `Standing`, `Power`, `SocialDistance`, `Speech`, and `hearer:` beside `addressee:`.
