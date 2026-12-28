# The predicate model

What a clause's predicate means and who takes part in it, before any language says them, as the [clause model](clause-model.md) is for the clause and the [degree model](degree-model.md) for degree. It covers what be can be besides be, the copula-like verbs; who feels or perceives, the experiencer; causing, and the alternation between *the key turns* and *she turns the key*; and the voices: the passive, reflexives and reciprocals, and the antipassive. They share one piece the code doesn't have yet, a class for a verb's meaning, and they bear on one another: becoming and causing make the same verbs from adjectives, appearing has an experiencer, and the marker a language puts on *the door opened* is often the one it puts on *he washed himself*. So they're designed together and built in four changes, as [The changes](#the-changes) lays out. [What's built](#whats-built) says which.

## Why

A predicate is `Doing(string Verb, Argument? Object)`, `Done`, the passive, `Being(Attribute)`, `Existing` or `Having`. Verbs are English strings, and nothing knows anything about one but what a clause does with it:

- **Be has no verbs but be.** *You look terrible*, *she looks young*, *your footsteps sound very loud* and *it feels warmer than it should* are each glossed with be, losing the verb. *The moss grows thicker* is glossed as `grow` with `manner:thick.CMPR`, a manner of growing, which it isn't. *He smells of beer* and *it tastes like a wet boot* are glossed as verbs of their own with a `like:`, and *you will remain in the circle* as a verb `remain`, though each says what its subject is as be does.
- **Nothing says who feels.** *Want* and *need* are a subject and an object as English has them, so every language says them as English does, where many say 'to me is needed', as Russian *mne nužno* does.
- **A voice is a kind of predicate.** `Done(string Verb, Argument? Agent)` is a passive of a verb, beside `Doing`, so it can't be a passive of anything else. Once *kill* is 'cause to die', as below, *the wolf was killed* has nowhere to go.
- **The rest of voice has nowhere to go.** Whether a verb is transitive is decided by whether its clause has an object (`Event.Fillers`), so *the key turns* can't be told from *the hunter walks*, which an anticausative needs, nor *the hunter is eating*, with what's eaten unsaid, from *the hunter sleeps*, which an antipassive needs. *Himself* and *each other* are pronouns like any other.

## Principles

The clause model's, which this follows:

- **Meaning, not form.** Whether a language says *break* with one verb for both senses, as English does, or marks one of them, as Russian *slomat'-sja* 'break-REFL' and Turkish *öl-dür* 'die-CAUS' do, whether it puts who likes something in the dative, as Spanish *me gusta* does, and whether *himself* is a pronoun or an affix, are its choices, and Syntax's to say. The model says who takes part and what happens to whom.
- **Each distinction once, at the level the literature puts it.** Copula-like verbs follow Dixon, perception Viberg, experiencers Bossong and Haspelmath, causatives Comrie, Dixon and Shibatani, the causative alternation Haspelmath and Levin and Rappaport Hovav, the middle Kemmer, and the antipassive Cooreman and Polinsky.
- **A dependency between fields is said by where the field is.**

And one of its own:

- **A verb's class is its meaning's.** Whether a verb is one of feeling, or one whose caused and uncaused senses pair, is a fact about the word, not about any one sentence, as a noun's semantic class is. So it's said once, in a verbs file beside the clause file, as the [noun file](clause-format.md#noun-files) says what each noun names, and each language draws what it makes of each meaning from its class, as Spanish says *me gusta* 'to me pleases' but *amo* 'I love'.

## The verbs file

```
# What each verb's meaning is, as far as its grammar cares.
like EMO
need DESID
turn ALT.MID
open ALT.LOW
wash BODY
walk
```

One verb to a line, with its tags, written by the glosser by asking once for every verb the clauses use, and edited freely, as the noun file is, and parsed as the noun file is, refusing a verb listed two ways. A verb with no class, as most are, has a line of its own with no tag, as the noun file lists things, so glossing again asks only about new verbs. The tags are each change's: the experiencer's kind (see [Experiencers](#experiencers)), where a verb sits on Haspelmath's scale (see [The causative alternation](#the-causative-alternation)), and whether it's an act on one's own body (see [Reflexives and reciprocals](#reflexives-and-reciprocals)). Nothing else needs a class: whether a verb is transitive is what its clause says, with an unsaid object written as one (see [The antipassive](#the-antipassive)).

The lexicon keeps each meaning's class beside its root, as it keeps a noun's, and a language's choices for a verb are drawn from a `Random` seeded by the language and the meaning, so they don't depend on which other verbs were asked for first, as roots don't.

## Copula-like verbs

Dixon's copula-like verbs say what their subject is, as be does, with a meaning of their own: *the moss grows thicker*, *you will remain in the circle*, *you look terrible*, *your footsteps sound very loud*.

```
record Being(Attribute Attribute, Copula Copula)
union Copula(Plain, Becoming, Remaining, Appearing)
record Plain                               // 'be'
record Becoming                            // 'become', 'grow', 'get'
record Remaining                           // 'remain', 'stay'
record Appearing(Sense? Sense)             // 'seem', or 'look', 'sound', 'feel', 'smell', 'taste'
enum Sense { Sight, Hearing, Touch, Smell, Taste }
```

- **Becoming and remaining** are the change into a state and its staying, *grow* and *become*, *stay* and *remain*. Each takes what be takes, a noun, an adjective or a place, as *he became a miller*, *it grows thicker* and *you will remain in the circle* do.
- **Appearing** is Viberg's source-based perception, where the subject is what's perceived, as in *it looks*, against the experiencer-based *I see it*. 'Seem' has no sense. Its attribute can be a likeness too, as *it tastes like a wet boot* and *he smells of beer* are, which `Attribute`'s oblique already holds as the similative.
- **The sense is a field of `Appearing`,** not beside the copula, since only appearing has one.
- **Appearing's experiencer,** as in *it seems to me*, is a field of `Appearing` (see [Experiencers](#experiencers)).
- **Grade is the adjective's,** as everywhere, so *grows thicker* is becoming with `thick.CMPR`, and *it feels warmer than it should* is appearing with a comparative and a clausal standard, which may be a copula-like verb's clause too.

### How it's read and said

- **The clause file** writes each with a verb of its own, `become`, `remain`, `seem`, `look`, `sound`, `feel`, `smell` and `taste`, taking be's `noun:`, `adjective:` and `location:`, and `like:` as an attribute, and nothing else but `time:` and `duration:`, as be does. *Grow* and *get* are written `become`, and *stay* `remain`. Each of the perception verbs is a plain verb where it has an object, as in `look  object:...` or `smell(perceive)  object:bread.DEF`, and a copula-like verb where it has an attribute, so `look` with neither is a plain verb too, as in *you look down*.
- **Becoming** is a verb of its own, as German *werden* and Japanese *naru* are, or an inchoative affix on the adjective, glossed INCH, as Turkish *kalın-laş* 'thick-INCH' is, which makes a verb of it, so it takes the tense. A noun or a place can't take the affix, so a language with one says them with its verb for becoming, as Turkish says *doktor ol-* 'become a doctor'.
- **Remaining** is a verb of its own, as nearly every language has.
- **Appearing** is a verb for each sense the language tells apart, and one for 'seem'. Viberg's hierarchy, sight, hearing, touch, then smell and taste, says which: a language that has a verb for a sense has one for each sense above it, and the senses below share the lowest one's, as Swahili *-sikia* is both 'hear' and 'feel'. A language with none has 'seem' for all of them. These are words of the closed class, coined as the copula is, so sharing one is the hierarchy's doing, not colexification's.
- **In a language whose adjectives are verbs,** the adjective under a copula-like verb is said bare beside it, as Mandarin *biàn dà* 'become big' has it, and an inchoative affix goes on it as on any adjective.
- **None is ever dropped,** as a copula is in the present in some languages, since each says something be doesn't. An honored subject puts the honorific affix on them as on the copula.

Nobody counts these, so the odds are guesses: a verb for becoming more often than an affix, and how far down Viberg's hierarchy a language's verbs go, mostly sight alone or sight and hearing. Each is a setting.

## Experiencers

Who feels or perceives something, as in *I like it*, *I need a rope* or *I know*, which English says as a subject and many languages as a dative, as Spanish *me gusta* 'to me pleases' and Russian *mne nužno* 'to me needed' do. Bossong calls the first kind of language generalizing, saying the experiencer as any subject, and the second inverting, saying it as a recipient, with what's felt as the subject, which the verb agrees with.

- **The experiencer is the subject in the model,** whatever the language says, as an owner is `Having`'s, and Syntax recasts the clause where the language inverts it before anything reads its roles. What's felt is the object, or a complement, as *I want to go home* has it. So *it pleases me* is written `like  subject:1SG  object:3SG.N`.
- **Whether a verb is one of feeling is its meaning's,** a tag in the verbs file: `EMO` for emotion, as *like* and *fear*, `DESID` for wanting and needing, `COG` for knowing and thinking, and `PERC` for perceiving, as *see* and *hear*.
- **Each language inverts each verb or not,** drawn for the meaning from its kind, as Spanish *gustar* is inverted and *amar* isn't. How likely a language is to invert at all is its own, from English, which inverts nothing, to Icelandic and the Celtic languages, which invert many. Haspelmath finds 'like' marked so most often in Europe, and 'see' and 'know' least, so the kinds are ranked that way. WALS doesn't count them, so the odds are guesses.
- **An inverted experiencer is in a role of its own,** `Role.Experiencer`, which a language marks as it marks one other role: a recipient, as Spanish *me gusta* and Hindi *mujhe* do; a place, as Irish *tá eagla orm* 'fear is on me' does; a possessor, as Bengali *amar bhalo lage* 'my good feels' does; or an object, as Latin *me pudet* 'me shames' and Icelandic *mig langar* 'me longs' do. It has no node on the semantic map of roles, since alone there it would need a marker of its own, which no language has. What's felt takes the subject's case and agreement.
- **Where what's felt is a clause or nothing,** as in *I want to go home* and *I'm afraid*, the verb has no subject, `Impersonal`, and agrees as a third person singular, as Russian *mne nužno idti* 'to me needed to go' and *mne strašno* 'to me fearful' do, and the clause stays its object. A clause it takes shares its subject with the experiencer.
- **Syntax recasts the clause** where the language inverts the verb, before anything reads its roles, as it recasts possession, so a relative clause or a question on the experiencer takes it out of the role it's said in. The experiencer goes where a subject would, as it does in Spanish *a mí me gusta el pan* and Hindi *mujhe roṭī pasand hai* 'to me bread pleasing is', and is honored as a subject is, as Korean honors a dative experiencer, and what's felt where an object would.
- **Appearing's experiencer** is a field, `Appearing(Sense? Sense, Argument? Experiencer)`, since its subject is what's perceived, written `experiencer:` and marked as the language marks an experiencer, as Russian *mne kažetsja* 'to me it seems' and French *il me semble* have it.

Bodily sensations, as in *I'm cold*, which German says *mir ist kalt* 'to me is cold' and Spanish *tengo frío* 'I have cold', are written as be with the same *cold* as the soup's, so every language says them as it says a property for now. Telling the two apart needs a concept for the sensation, which CLICS doesn't count (see the [roadmap](roadmap.md#words)).

## Causing

What someone or something brings about, as in *she made him wait*, *the cold killed the crops* and *he fed the dogs*.

```
record Causing(Event Caused, Causation Causation)    // the causer is the event's subject
enum Causation { Direct, Indirect }
```

- **The causer is the subject, and the caused event is a whole event,** with its own subject, the causee, as *him* in *made him wait*, and its own object and obliques, as *the dogs ate the fish in the yard* has under *he made*. Dixon's, Comrie's and Shibatani's causatives all have this shape: a causing event and a caused one.
- **A lexical causative is one,** as *kill* is causing to die, *feed* causing to eat and *show* causing to see, which Turkish says *öl-dür*, *ye-dir* and *göster*, the last a causative once. Whether a language has a root of its own for it is form.
- **Direct or indirect,** as Shibatani and Pardeshi's continuum and Dixon's parameters have it: *he fed the dogs* and *the cold killed the crops* bring the event about directly, *he made the dogs eat* through what the causee does. Haiman's iconicity and Dixon's survey find direct causation said compactly, with a root or an affix, and indirect with a verb like 'make', so the field decides form across languages.
- **A copula-like verb can be caused,** as *make it thicker* causes becoming, which Turkish says *kalın-laş-tır* 'thick-INCH-CAUS', English *thicken*.

### How it's read and said

- **The clause file** writes `CAUS` on the verb of the caused event, right after it, with the causer as `subject:` and the causee as `causee:`: `die.CAUS  subject:cold.DEF  causee:crop.PL.DEF` for *the cold killed the crops*, `eat.CAUS  subject:3SG.M  causee:dog.PL.DEF  object:fish.DEF` for *he fed the dogs the fish*. An indirect causative is `CAUS.INDIR`, as in *made him wait*, since `IND` is the indicative's. Everything else on the verb is over the causing, and so are the clause's obliques and adverbs, since it says them once.
- **Syntax** says a causative with a root of its own, an affix, glossed CAUS, or a verb 'make', with the caused event as its complement, as WALS 111A counts languages with a causative affix or compound and 110A those with a periphrastic one. A direct causing of a verb takes the most compact form the language has, and an indirect one 'make', which every language has. So does a causing of anything but a verb, as *make it thicker*, and of a causing, as Turkish *öl-dür-t* 'have killed'.
- **The causee's role** follows Comrie's hierarchy: the highest of the caused event's roles left free, the object where the caused event has none, as Turkish *köpek-ler-i yedir-di* 'dog-PL-ACC feed-PST', the recipient where it has one, as French *il a fait manger la soupe aux enfants* 'he made the children eat the soup' marks them, and the agent's marking where that's taken too, which makes the agent a role an oblique can have. A periphrastic causative says the causee as its own clause's subject, which a relative clause or a question can take out as it would the main clause's.

## The causative alternation

Many verbs pair a change that happens with that change caused, as *the key turns* and *she turns the key*, *the door opened* and *he opened the door*, *the road washed out* and *the rain washed out the road*. Levin and Rappaport Hovav find the caused one means causing the other, so the model has the change, and causing it:

- **The uncaused one is the plain verb,** `turn  subject:key.DEF`, and **the caused one is `Causing` over it,** `turn.CAUS  subject:3SG.F  causee:key.DEF`, as *kill* is over *die*.
- **Which side a language marks is form,** and Haspelmath's survey finds it differs by meaning more than by language. A language marks the caused one, as Turkish *öl-dür* 'die-CAUS' does, the uncaused one, an anticausative, as Russian *dver' otkryla-s'* 'the door opened-REFL' and Spanish *se rompió* 'it broke' do, both with markers of their own, as Japanese *ag-ar-u* 'rise' and *ag-e-ru* 'raise' do, neither, a labile verb, as English *break* is, or each with a root of its own, as *die* and *kill* are.
- **Where a meaning sits on Haspelmath's scale** says which is likeliest. What happens on its own, as *boil*, *freeze* and *dry* do, is most often caused by a causative, and what's mostly done, as *break*, *open* and *split* are, by an anticausative of the caused one. The verbs file tags each paired verb `ALT` with its band, `ALT.HIGH`, `ALT.MID` or `ALT.LOW`, after his scale, and each language draws each meaning's form from its band.
- **A verb that doesn't pair** is never anticausative, so *the hunter walks* isn't marked, and its `CAUS` is always a causative.
- **The anticausative marker is the middle's,** as Kemmer finds one marker so often both an anticausative and a reflexive, as Russian *-sja* and Spanish *se* are. A language with a middle uses it for both, which reflexives take up (see [Reflexives and reciprocals](#reflexives-and-reciprocals)). A pair marked on both sides takes the middle and the causative affix, since a language has no markers of its own for those.
- **Each language leans,** as Nichols, Peterson and Barnes find, toward marking the caused side, as Turkish and Indonesian do, the uncaused one, as Russian and the Romance languages do, neither, as English mostly doesn't, or no side much more than another. Its lean weights each meaning's draw, so the band still decides which form a verb is likeliest to take.
- **The uncaused side is intransitive,** so a paired verb written with an object, as the caused sense written the English way would be, is never marked with the middle.

## The passive

```
record Done(Voiced Active, Argument? Agent)    // the subject is what's Promoted in Active
union Voiced(Doing, Causing)
record Promoted                                // an Argument: where the passive's subject is
```

- **A passive is of a predicate, not a verb,** so it can be of a causative, as *the wolf was killed* is of causing to die, which Turkish says *öl-dür-ül-dü* 'die-CAUS-PASS-PST', the passive outside the causative as Baker's Mirror Principle has it.
- **What became the subject is marked where it was,** by `Promoted`, as a relative clause's `Gap` marks where its noun was: `Doing(carry, Promoted)` for *the light is carried*, and for *the dogs were fed* a causative whose causee is `Promoted`. Which argument of a causative a passive promotes differs across languages and verbs, as Turkish promotes the causee of an intransitive and the object of a transitive, so the model has to say it. One `Promoted` and none elsewhere is checked by the parser, as a `Gap` is.
- **The clause file doesn't change** for a passive: `carry.PASS  subject:light.DEF  agent:...` and `die.CAUS.PASS  subject:wolf.DEF`, which the parser builds with `Promoted` where the subject came from.

Considered: a voice field on the event, saying which participant is the subject. It would make every event's subject depend on its voice, where only a passive's does.

## Reflexives and reciprocals

```
record Itself                              // an Argument: the subject again, as 'himself'
record EachOther                           // an Argument: each of the subject's to the others, as 'each other'
```

- **They're arguments, not voices,** since they say who's in a role, as *he washed himself* has him in both. A language says one with a pronoun, as English *himself* and Russian *sebja*, which WALS 47A counts as the intensifier's or not, as English *himself* is both and German *sich* and *selbst* aren't, or with the middle on the verb, as Russian *myt'-sja* 'wash-REFL' does.
- **A reciprocal** is the reflexive's marker, a word of its own, or both, as WALS 106A counts them.
- **They're bound to the clause's subject,** which needs nothing of the roadmap's reference, since the subject is in the same clause. A causee is bound to the causer, and what's caused to the causee, as in *she made him wash himself*.
- **An act on one's own body takes the middle,** as Kemmer finds languages with a light reflexive and a heavy one use the light one for grooming, moving the body and changing posture, as Russian *my-t'-sja* 'wash-REFL' does beside *videt' sebja* 'see self'. So the verbs file tags those verbs `BODY`, and a language with a middle says their reflexive object with it and the rest with its word.
- **The clause file writes them `REFL` and `RECP`,** in an object, a causee or an oblique, alone or joined with others, as in `see  subject:3PL  object:RECP`.

## The antipassive

An antipassive takes away a transitive verb's object, or demotes it to an oblique, and ergative languages favor it, as WALS 108A finds. Cooreman and Polinsky find it used for two things:

- **An object left unsaid,** as in *the hunter is eating*, which is an argument, `Unspecified`, written `object:UNSP`, since `_` is a relative clause's gap, so the clause says the verb has an object and doesn't say what. A language says it with an antipassive, as Chukchi does, by leaving the object out, as English does, or with an object standing for anything of its kind, as Mandarin *chī fàn* 'eat rice' says 'eat'.
- **Relativizing or joining on a transitive subject** in a language whose syntax is ergative, as Dyirbal turns a transitive verb antipassive so its subject is the pivot a relative clause or a coordination needs. That needs pivots, which nothing models, so it stays on the [roadmap](roadmap.md).

## The whole

```
Predicate = Doing(Verb, Object?) | Done(Voiced, Agent?) | Being(Attribute, Copula) | Existing(Location?) | Having(Possessed)
          | Causing(Event, Causation)
  Voiced = Doing | Causing
  Copula = Plain | Becoming | Remaining | Appearing(Sense?, Experiencer?)
in an argument's place:  Promoted, in a passive's Voiced | Itself | EachOther | Unspecified, in an object's | Impersonal, Syntax's
in the verbs file:       EMO | DESID | COG | PERC, an experiencer's kind; ALT.HIGH | ALT.MID | ALT.LOW, a paired verb's band; BODY, an act on one's own body
```

## What the model provides for

| Item | Where it goes |
| --- | --- |
| Bodily sensations, 'I'm cold', German *mir ist kalt* | An experiencer, once a concept tells a sensation's *cold* from a property's |
| The antipassive of syntactically ergative languages | Syntax's, once relativization and coordination know pivots |
| A causative of a causative, as Turkish *öl-dür-t* 'have killed' | `Causing` over `Causing`, already |
| A passive of a reflexive or reciprocal's verb | `Done` over a `Doing` with `Itself`, already |
| Posture verbs for 'be', as Dutch *de fles staat op de tafel* 'the bottle stands on the table' | A case of `Copula`, beside `Remaining` |

## The changes

Each lands with what it says, so no type is in the code with nothing to build it, and each adds to [examples/story.txt](../examples/story.txt) the sentences that test it, since Hollow has few of them and the story is quick to gloss again.

1. **Copula-like verbs,** with this document. `Copula` on `Being`, without appearing's experiencer, and a stage deciding becoming's form and the senses' verbs. Hollow's sentences above gloss again.
2. **Experiencers.** The verbs file with the experiencer's kinds, `Role.Experiencer` and how each language marks it, each language's inverted verbs, and appearing's experiencer.
3. **Causatives and the alternation.** `Causing`, `CAUS` and `causee:`, the verbs file's bands, each meaning's form, the middle as the anticausative, and `Done` over `Voiced` with `Promoted`. Hollow's *the key turns*, *the road washed out* and *open your bag* gloss again.
4. **Reflexives, reciprocals and the antipassive.** `Itself`, `EachOther` and `Unspecified`, the middle as a reflexive, and the antipassive of an unsaid object.

## What's built

Copula-like verbs: `Copula` on `Being`, the clause file's `become`, `remain`, `seem` and the senses' verbs, `like:` as what be or one of them says, and a stage deciding becoming's form and how far down Viberg's hierarchy the senses' verbs go, with the `becoming` and `sense-verbs` settings.

Experiencers: the verbs file with `EMO`, `DESID`, `COG` and `PERC`, `Role.Experiencer`, each language's marking for it and how many verbs it inverts, with the `experiencer-marking` and `inversion` settings, the recast with `Impersonal` where nothing but a clause is felt, and appearing's experiencer, written `experiencer:`.

Causatives and the alternation: `Causing` with `Causation`, written `CAUS`, `CAUS.INDIR` and `causee:`; `Done` over `Voiced` with `Promoted`, written `CAUS.PASS` too; the verbs file's `ALT.HIGH`, `ALT.MID` and `ALT.LOW`, several tags to a line; and a stage deciding each language's causative affix, its middle and its lean, with the `causative`, `middle` and `alternation` settings, and each paired meaning's form. Syntax recasts a causing as one verb, with the causee where Comrie's hierarchy puts it, or as 'make' with a complement, and marks a paired verb's uncaused side with the middle, before anything reads its roles.

Reflexives, reciprocals and the antipassive: `Itself`, `EachOther` and `Unspecified`, written `REFL`, `RECP` and `UNSP`; the verbs file's `BODY`; a stage deciding each language's reflexive word, its reciprocal and whether it has an antipassive, with the `reflexive`, `reciprocal` and `antipassive` settings. Syntax says a reflexive or a reciprocal first, while its subject is the one it was written with, with the middle on an act on one's own body, and an unsaid object last, with the antipassive or left out. An unsaid object said as one standing for anything of its kind, as Mandarin *chī fàn* is, waits on the [roadmap](roadmap.md), and so does a reflexive in a noun phrase, as Russian *svoj* 'one's own' is.

## Names

- **`Copula`** is also `Predication.Copula`, the language's word for be, which could become `Predication.Be` once the union has the name.
- **`Plain`,** for be among the copulas, and **`Promoted`**, **`Itself`**, **`Unspecified`** and **`Impersonal`** are stand-ins.
- **`Done`** was open already, and could be settled with this: `Passive`, if the language's passive marker takes another name.
