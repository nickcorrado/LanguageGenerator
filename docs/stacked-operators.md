# Stacked operators

How the realizer says any stack of the operators the [clause model](clause-model.md) nests around an event: negations, situational modals, a viewpoint, the habitual and the perfect, with an epistemic modal over them, and the inceptive, cessative and desiderative that 'begin', 'stop' and 'want' fold into. Each is said where its scope puts it, so *must be able to swim*, *has had to leave*, *used to be singing* and *he may have to leave* are all said, and Turkish *git-me-meli* 'go-NEG-OBLIG', 'must not go', is told apart from 'doesn't have to go'.

## Principles

- **The Mirror Principle, and only it.** Baker's Mirror Principle has a verb's markers mirror their scope: what scopes over more goes further from the root. Hyman finds templates in Bantu that order suffixes whatever their scope, and Rice finds Athabaskan's templates mostly following scope after all; templates aren't modeled. Every language orders its markers by scope, and differs in what each marker is, an affix, a particle or a verb of its own, and on which side.
- **Meaning, not form.** The layers say what scopes over what. Which markers a language has, and whether a stack's form shows its scope, are the language's.
- **The gloss order is the scope order.** `swim.ABIL.OBLIG` is 'must be able to swim': the glosses on a verb, innermost first.
- **The types say what can stack.** A stack that means nothing can't be built, rather than built and refused.

## Aspect, the habitual and the perfect

Read by Comrie's classification, what was one aspect is three kinds of operator:

- **A viewpoint** sees a situation whole, as the perfective does, or from inside, as the imperfective does. The progressive is a kind of the imperfective, a situation seen as going on, and still a viewpoint: a state of affairs has one, so a perfective over a progressive contradicts itself, and an imperfective over a progressive says nothing more.
- **The habitual says a state of affairs recurs,** each time seen its own way, so it goes over a viewpoint: *used to be singing* is a habitual over a progressive. Comrie counts it a kind of the imperfective, but finds it combining with the progressive as no two viewpoints do; Bybee, Perkins and Pagliuca count it a gram of its own, and Hengeveld and Mackenzie put the quantifying of occasions a layer above the viewpoint.
- **The perfect isn't an aspect.** Comrie has it relate a state to a situation before it, Bybee, Perkins and Pagliuca call it the anterior, a relative tense, and Hengeveld and Mackenzie put relative tense a layer above aspect. So it goes over a viewpoint: *has been singing* is the perfect over the progressive, and *has lived here for years*, Comrie's perfect of a persistent situation, the perfect over an imperfective. It stays apart from an absolute clause's taxis, `Taxis.Anterior`, though both are relative: a taxis orders one clause's time against another's, and the perfect gives a past situation's relevance to a later state, which Comrie keeps apart from a relative past.

```
union StateOfAffairs(Event, Coordinated<StateOfAffairs>, Negated, Modalized, Viewed, Repeated, Related)
record Viewed(Viewpoint Viewpoint, Viewable StateOfAffairs)    // perfective, imperfective, aorist, progressive
union Viewable(Event, Modalized)
record Repeated(Recurrence Recurrence, StateOfAffairs StateOfAffairs)    // the habitual
record Related(RelativeTense RelativeTense, StateOfAffairs StateOfAffairs)    // the perfect
```

- **One viewpoint to a state of affairs.** A viewpoint holds an event or a modal, so one over a viewpoint can't be built, nor one over the habitual or the perfect, which are above it. A modal starts a state of affairs of its own, with its own viewpoint: *managed to be waiting* is a perfective over an ability over a progressive, as Russian *smog*, the perfective of 'be able', is 'managed to', and *is having to work late* a progressive over an obligation.
- **Not over a negation.** A not-singing seen whole isn't what a negated perfective says: Russian *ne spel* 'didn't sing it through' is the negation over the perfective, as `sing.PFV.NEG` writes it.
- **Not over joined events.** A viewpoint goes on each verb, as Russian *poel i popil* 'ate and drank' has a perfective on each, so one written on a conjunction goes on each event. The habitual and the perfect can still go over joined events, as *had eaten and drunk* has.
- **The habitual and the perfect stack either way.** *Has been walking to work for years* is the perfect over a habitual, and *used to have finished by noon* a habitual over the perfect. The perfect can go over itself, as the double perfects of French *il a eu mangé* and German *er hat gegessen gehabt* do.
- **A written `IPFV` is a viewpoint like any other.** It says what a state of affairs with none would mostly be said as, but under a perfect it's what keeps the perfect persistent, as `live.IPFV.PRF` does.

`Viewpoint`, `Recurrence` and `RelativeTense` are the grammemes, glossed `PFV`, `IPFV`, `AOR` and `PROG`, `HAB`, and `PRF`; a language's `Aspects` marks the progressive, the habitual and the perfect, the `Aspectual`s, and says the rest by inflection.

## The verb's operators

```
union Operator(Polarity, SituationalModality, Viewpoint, Recurrence, RelativeTense, Phase, Volition, EpistemicModality)
record Spine(Event Event, Tense? Tense, ValueList<Operator> Operators)   // innermost first
```

A clause's verb says its event, its tense, and its operators in scope order, innermost first, as the glosses write them: each `Negated`, `Modalized`, `Viewed`, `Repeated` and `Related` from the event out, then what's folded into the verb, then an epistemic modal that isn't a verb and its denial, outermost, since a judgment is over a proposition. The tense isn't in the list: it's the outermost verb's inflection, with agreement where the language's paradigm puts it.

## Saying a stack

The verb's layers are its operators in order, after the passive, which stays innermost as voice nearly always does. Each operator is the language's marker for it:

| Marker | Where it goes |
| --- | --- |
| An affix | Next to what's inside it: the innermost nearest the root, on its side, so suffixes say a stack left to right and prefixes right to left |
| A particle | Beside the verb on its side, the innermost nearest |
| A verb of its own, a modal verb or an aspect's auxiliary | Outside what's inside it: it takes the layers outside it, the tense and the agreement, and what's inside goes bare beside it, as *must be able to swim* has two modal verbs and *has had to leave* a perfect's auxiliary over a modal verb |

**A negation** goes outside the verb's other markers, as it does in most languages, but where it's under an affix or a particle on its own side of the same verb, it goes inside it, next to what it negates. So Turkish *git-me-meli* 'must not go' has its negation inside the modal and *gid-eme-z* 'cannot go' outside. A negation and a modal on different sides, or a negation particle and a modal affix, can't show their scope by order, and don't. Two negations, as in 'didn't not go', each take their own place.

**A form that doesn't show scope,** as English *mustn't* puts 'not' on the modal it scopes under, isn't modeled, as no template is.

**Two identical markers** on one word, as two negations or two perfects are, are each their own morpheme, segmented and glossed apart, and their sounds tracked apart through sound changes.

### The verb's viewpoint

A verb inflects for one viewpoint, the language's perfective or imperfective, which is also how it says a perfect, progressive or habitual it has no marker for. The viewpoint decides the inflection, and the habitual and the perfect only their markers:

- **A verb inflects for the outermost viewpoint said on it,** the one in the state of affairs its tense is said with, as Romance fuses a past with its perfective or imperfective. A modal verb or an aspect's auxiliary has its own, and the verb bare beside it doesn't inflect, so a viewpoint inside an auxiliary is said only by a marker.
- **With no viewpoint said on it,** it takes the default of the innermost habitual or perfect on it: the imperfective for a habitual, as WALS 65A finds imperfectives covering habituals, and the perfective for a perfect, its completed reading, as *nobody has repaired it* has. With neither, it's the imperfective. An aspect's auxiliary says a state, having done or being at it, so it's an imperfective to what's outside it.
- **A perfect or habitual the language marks** adds its marker beside the inflection, so *has been singing* has the perfect's marker, the progressive's and the imperfective.
- **A perfect the language doesn't mark** is said over a perfective in the past where it's present, so *nobody has repaired it* is 'nobody repaired it', and *has had to leave*, with a modal affix, 'had to leave'. Over an imperfective it goes unsaid, as Russian says 'he has been singing for an hour' with the present imperfective, *on uže čas poët* 'he already hour sings': a perfective past, *spel*, would say he sang it through.
- **A habitual the language doesn't mark** goes unsaid, with the imperfective it defaults to.

### Epistemic over situational

*He may have to leave* is an epistemic modal over an obligation, written `leave.OBLIG.DUB`: a situational modal goes before the epistemic one, which judges it. Where the epistemic modal is a marker, it's the list's outermost operator, outside the situational one; where it's a verb, it's said impersonally over a clause that keeps its own modal, as 'it might be that he must leave'.

## Folding 'want', 'begin' and 'stop'

Where a language marks 'want' on the verb with a desiderative, or 'begin' or 'stop' with an inceptive or cessative, what's wanted or begun takes the marker over its own operators, and the folding clause's operators over that, with its tense, subject and modifiers. So *wants to start singing* is `sing.INCEP.DESID`, *doesn't want to be able to swim* `swim.ABIL.DESID.NEG`, *stopped not caring* `care.NEG.CESS`, and *they might want to go home*, with an epistemic modal over 'want', `go.DESID.DUB`. Folding goes as deep as the verbs do, and a deranked clause folds as a balanced one does. A clause keeps its verb where the language has one instead, where what's wanted or begun has a subject of its own, and where what's begun is said with be, as *started being careful*.

## What else reads the spine

- **Dropping the copula,** which a modal of any kind, or a marker of an aspect, anywhere in the list keeps.
- **Negative concord,** which takes a negation anywhere in the list as the clause's own, and otherwise adds its negation outermost, over any modal, as Russian *nikto ne možet* 'nobody not can' negates the modal. A negation under a modal, as in *must not*, still negates the event, so this reads it as negated, as before.
- **A conjoined comparison,** whose second clause says the opposite of the first: without its outermost negation where the first is negated, and with one outermost where it isn't.
- **Deranking,** which keeps a clause with a situational modal balanced, and says a deranked verb's negations and what's folded into it, but not its aspects, which it loses with its tense.
- **Commands,** which still take no modal, aspect, phase or more than one negation; that's the directive's own limit, not a stack's.

## Still to build

| Item | Where it goes | Still to build |
| --- | --- | --- |
| An epistemic modal said personally, as *he must have left* | The list, with the epistemic outermost | Keeping the clause's tense on a bare verb, as English does with *have* |
| A modal or aspect on a command, as *be singing when I come back* | A directive's state of affairs, already | The directive's own words for them |
| Stacks over joined events, as *you can't eat and drink here* | The layers over a `Coordinated`, already | Saying one operator over several verbs |
| The prospective, as *is about to leave*, Comrie's mirror of the perfect | A relative tense beside the perfect, over a viewpoint | Its markers, and its fallback where a language has none |
| The iterative and other ways of counting occasions, as *kept knocking* | Beside the habitual, over a viewpoint | Their markers |

Templatic languages, whose markers don't mirror their scope, and negation whose form doesn't show its scope, as English *mustn't*, are ruled out.
