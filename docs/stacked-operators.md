# Stacked operators: a design

A proposal for saying any stack of the operators the [clause model](clause-model.md) nests around an event: negation, situational modals and aspect, with an epistemic modal over them, and the inceptive, cessative and desiderative that 'begin', 'stop' and 'want' fold into. The clause model already holds them in any order; what's missing is saying them. It replaces Syntax's `Spine` and the fixed order `Complex` puts its markers in, and splits the clause model's aspect into the three operators it holds: a viewpoint, the habitual and the perfect. Nothing here is built yet.

## Why

The clause model nests each operator around what it scopes over, so *must be able to swim* is an obligation over an ability, and *has had to leave* the perfect over an obligation. The realizer collects them into a `Spine` of fixed fields, one aspect, one situational modal, and a negation inside or outside the modal, and `Complex` puts them on the verb in a fixed order: the passive, a phase, the aspect, the negation, the modal, the modal's negation. So:

- **Stacks are refused.** Two modals, two aspects, a negation over a negation, a situational modal with the perfect or progressive, and a situational modal with an epistemic one, as in *he may have to leave*, are each refused by the parser or by Syntax, though the types hold them.
- **Scope is lost where it's said.** An aspect is said the same on either side of a modal, and a negation on either side of an aspect. A negation affix goes outside every other affix, so Turkish *git-me-meli* 'go-NEG-OBLIG', 'must not go', with the negation inside the modal, can't be said: every language says 'doesn't have to go' there.
- **Folding stops at one.** 'Want' folds into a desiderative only where the clause has no modal, and 'begin' into an inceptive only where what's begun isn't negated, since the fields can't hold more.
- **Aspect is one kind where it's three.** `Aspected` holds the perfective, imperfective, perfect, progressive and habitual alike, so the types hold a perfective over a progressive, which contradicts itself, as readily as the perfect over a progressive, which is *has been singing*.

## Principles

- **The Mirror Principle, and only it.** Baker's Mirror Principle has a verb's markers mirror their scope: what scopes over more goes further from the root. Hyman finds templates in Bantu that order suffixes whatever their scope, and Rice finds Athabaskan's templates mostly following scope after all; this design doesn't model templates. Every language orders its markers by scope, and differs in what each marker is, an affix, a particle or a verb of its own, and on which side.
- **Meaning, not form.** The layers say what scopes over what. Which markers a language has, and whether a stack's form shows its scope, are the language's.
- **The gloss order is the scope order.** `swim.ABIL.OBLIG` is 'must be able to swim', as the clause file reads it now: what Syntax says on the verb is its glosses in their order.
- **The types say what can stack.** A stack that means nothing can't be built, rather than built and refused.

## Aspect, the habitual and the perfect

Read by Comrie's classification, the five aspects `Aspected` holds are three kinds of operator:

- **The perfective and imperfective are viewpoints,** a situation seen whole or from inside. The progressive is a kind of the imperfective, a situation seen as going on, and still a viewpoint: a state of affairs has one, so a perfective over a progressive contradicts itself, and an imperfective over a progressive says nothing more.
- **The habitual says a state of affairs recurs,** each time seen from its own viewpoint, so it goes over one: *used to be singing* is a habitual over a progressive. Comrie counts it a kind of the imperfective, but finds it combining with the progressive as no two viewpoints do. Bybee, Perkins and Pagliuca count it a gram of its own, and Hengeveld and Mackenzie put the quantifying of occasions a layer above the viewpoint.
- **The perfect isn't an aspect.** Comrie has it relate a state to a situation before it, Bybee, Perkins and Pagliuca call it the anterior, a relative tense, and Hengeveld and Mackenzie put relative tense a layer above aspect. So it goes over a viewpoint: *has been singing* is the perfect over the progressive, and *has lived here for years*, Comrie's perfect of a persistent situation, the perfect over an imperfective. It stays apart from an absolute clause's taxis, `Taxis.Anterior`, though both are relative: a taxis orders one clause's time against another's, and the perfect gives a past situation's relevance to a later state, which Comrie keeps apart from a relative past.

So the clause model's aspect becomes three operators:

```
union StateOfAffairs(Event, Coordinated<StateOfAffairs>, Negated, Modalized, Aspected, Habituated, Perfected)
record Aspected(Aspect Aspect, Viewed StateOfAffairs)   // perfective, imperfective, aorist, progressive
union Viewed(Event, Modalized)
record Habituated(StateOfAffairs StateOfAffairs)        // HAB
record Perfected(StateOfAffairs StateOfAffairs)         // PRF
```

`Aspect` keeps the viewpoints, the aorist, which is a perfective, and the progressive. The habitual and the perfect become grammemes of their own, `Habitual` and `Perfect`, with one value each for now, as the clause file glosses them.

- **One viewpoint to a state of affairs.** A viewpoint holds an event or a modal, so one over a viewpoint can't be built, nor one over the habitual or the perfect, which are above it. A modal starts a state of affairs of its own, with its own viewpoint: *managed to be waiting* is a perfective over an ability over a progressive, as Russian *smog*, the perfective of 'be able', is 'managed to', and *is having to work late* a progressive over an obligation.
- **Not over a negation.** A not-singing seen whole isn't what a negated perfective says: Russian *ne spel* 'didn't sing it through' is the negation over the perfective, as `sing.PFV.NEG` writes it.
- **Not over joined events.** A viewpoint goes on each verb, as Russian *poel i popil* 'ate and drank' has a perfective on each, so one written on a conjunction goes on each event, as Syntax says it now. The habitual and the perfect can still go over joined events, as *had eaten and drunk* has.
- **The habitual and the perfect stack either way.** *Has been walking to work for years* is the perfect over a habitual, and *used to have finished by noon* a habitual over the perfect. The perfect can go over itself, as the double perfects of French *il a eu mangé* and German *er hat gegessen gehabt* do, and the habitual over itself, saying no more, as a negation over a negation can.
- **A state of affairs with no viewpoint** takes the one [the verb's viewpoint](#the-verbs-viewpoint) gives it, as one without `PFV` or `IPFV` takes the imperfective now.

A language's `Aspects` keeps its markers for the perfect, the progressive and the habitual, which are still what it marks.

## The operators

```
union Operator(Polarity, SituationalModality, Aspect, Habitual, Perfect, Phase, Volition, EpistemicModality)
record Spine(Event Event, Tense? Tense, IReadOnlyList<Operator> Operators)   // innermost first
```

The spine becomes the event, its tense, and what's on the verb in scope order, innermost first, as the glosses write it. Each case is the grammeme the clause file glosses: `NEG`, a situational modal, a viewpoint, `HAB`, `PRF`, `INCEP` or `CESS` where 'begin' or 'stop' folds into the verb, `DESID` where 'want' does, and an epistemic modal, outermost, since a judgment is over a proposition. An epistemic modal said as a verb of its own stays impersonal, as now, with what it judges as its complement, which then carries its own stack.

Lowering collects the layers into the list: each `Negated`, `Modalized`, `Aspected`, `Habituated` and `Perfected` from the event out, then the judgment and its denial. Folding adds to it: 'wants to start singing' is `sing.INCEP.DESID`, the wanted clause's operators, then `DESID`, then the wanting clause's own, so 'doesn't want to be able to swim' is `swim.ABIL.DESID.NEG`.

The tense isn't in the list. It's the inflection of the outermost verb, as now, and with agreement goes where the language's paradigm puts it.

## Saying a stack

`Complex` builds the verb's layers from the list in order, after the passive, which stays innermost as voice nearly always does. Each operator becomes the language's marker for it:

| Marker | Where it goes |
| --- | --- |
| An affix | Next to what's inside it: the innermost nearest the root, on its side, so suffixes say a stack left to right and prefixes right to left |
| A particle | Beside the verb on its side, the innermost nearest |
| A verb of its own, a modal verb or an aspect's auxiliary | Outside what's inside it: it takes the layers outside it, and what's inside goes bare beside it, as *must be able to swim* has two modal verbs and *has had to leave* a perfect's auxiliary over a modal verb |

The verb that takes the tense and agreement is the outermost verb, as `Linearized` already says with any number of auxiliaries.

**A negation** goes where its scope puts it, as the other operators do. One under a modal or an aspect goes inside it, as Turkish *git-me-meli* has it, and one over everything goes outside every other marker, as negation does now. With a modal verb, a negation inside it goes on the bare verb and one outside it on the modal verb, as now. A language whose form doesn't show negation's scope, as English *mustn't* puts 'not' on the modal it scopes under, isn't modeled, as no template is.

**Two negations**, as in 'doesn't not go', each take their own place.

### The verb's viewpoint

A verb inflects for one viewpoint, the language's perfective or imperfective, which is also how it says a perfect, progressive or habitual it has no marker for. So a verb whose stack has two viewpoints, or a perfect or habitual and no marker for it, needs a rule for which it says. The rule: the viewpoint decides the inflection, and the habitual and the perfect only their markers.

- **A verb inflects for the outermost viewpoint said on it,** the one in the state of affairs its tense is said with, as Romance fuses a past with its perfective or imperfective. Each verb of its own, a modal verb or an auxiliary, has its own. A viewpoint inside a modal said on the same verb, as an affix or a particle, keeps a progressive's marker where the language has one, and otherwise goes unsaid, a loss only where one verb says two states of affairs.
- **With no viewpoint said on it,** it takes the default of the innermost habitual or perfect said on it: the imperfective for a habitual, as WALS 65A finds imperfectives covering habituals, and the perfective for a perfect, its completed reading, as *nobody has repaired it* has. With neither, it's the imperfective, as now.
- **A perfect or habitual the language marks** adds its marker beside the inflection, as now, so *has been singing* has the perfect's marker, the progressive's and the imperfective.
- **A perfect the language doesn't mark** is said over a perfective as now, a perfective in the past where it's present, so *nobody has repaired it* is 'nobody repaired it'. Over an imperfective it goes unsaid, as Russian says 'he has been singing for an hour' with the present imperfective, *on uže čas poët* 'he already hour sings': a perfective past, *spel*, would say he sang it through. A persistent perfect is written with its viewpoint, `live.IPFV.PRF`.
- **A habitual the language doesn't mark** goes unsaid, with the imperfective it defaults to, as now.
- **An aspect's auxiliary** inflects for the imperfective, as now, and the verb bare beside it doesn't inflect, so a viewpoint inside it is said only by a marker.

### Epistemic over situational

*He may have to leave* is an epistemic modal over an obligation. Where the epistemic modal is a marker, it's the list's outermost operator, outside the situational one; where it's a verb, it's said impersonally over a clause that has its own modal, which nothing stops now but Syntax's refusal.

## What else reads the spine

These read its fields today, and would read the list:

- **Folding 'want' and 'begin'**, which adds to the list instead of filling a field, so a clause that's already modal can fold 'want', and what's begun can be negated, as *stopped not caring* is.
- **Dropping the copula**, which a modal, or a marker of an aspect, the habitual or the perfect, anywhere in the list keeps, as now.
- **Negative concord**, which asks whether the clause is negated: whether the list's outermost negation is over everything, since a negation under a modal, as in *must not*, still negates the event, so this is a question to settle, not a lookup.
- **A conjoined comparison**, whose second clause adds a negation outermost.
- **Deranking**, which keeps a clause with a modal balanced, as now, and a deranked verb's viewpoint, which it loses with its tense.
- **Commands**, which still take no modal or aspect yet; that's the directive's own limit, not a stack's.

## Roadmap items

What the design takes without another redesign, beyond what it builds:

| Item | Where it goes | Still to build |
| --- | --- | --- |
| Templatic languages, whose markers don't mirror their scope | A language's order for its markers | Ruled out here |
| Negation whose form doesn't show its scope, as English *mustn't* | The same | The same |
| An epistemic modal said personally, as *he must have left* | The list, with the epistemic outermost | Keeping the clause's tense on a bare verb, as English does with *have* |
| A modal or aspect on a command, as *be singing when I come back* | A directive's state of affairs, already | The directive's own words for them |
| Stacks over joined events, as *you can't eat and drink here* | The layers over a `Coordinated`, already | Saying one operator over several verbs |
| The prospective, as *is about to leave*, Comrie's mirror of the perfect | A relative tense beside the perfect, over a viewpoint | Its markers, and its fallback where a language has none |
| The iterative and other ways of counting occasions, as *kept knocking* | Beside the habitual, over a viewpoint | Their markers |

## How it's read and said

- **The clause file** takes any number of each gloss, in scope order, as it reads them now: `swim.ABIL.OBLIG`, `leave.OBLIG.PRF`, `sing.PROG.PRF`, `sing.PROG.HAB`, `live.IPFV.PRF`, `go.NEG.NEG`. The checks that refuse a second modal, aspect or negation go. A viewpoint written over a viewpoint, the habitual, the perfect or a negation, as `sing.PROG.PFV` or `sing.NEG.PFV`, is refused because the types can't hold it, with a message saying what it would contradict; one on a conjunction goes on each event. Nothing in the example texts writes one.
- **The parser** nests them in gloss order, as now, building a `Habituated` or `Perfected` where it built an `Aspected` for the habitual or the perfect.
- **Syntax** lowers the layers into the list, folds 'want' and 'begin' onto it, and says it in order, with `Aspects.Said` giving the verb's viewpoint by the rule above. The refusals of stacks in `Collected` and of an epistemic with a situational modal go.
- **The output** changes where scope now shows: a negation affix inside a modal affix, and markers of a stack in the order of their scope where `Complex`'s fixed order put them otherwise. Everything else stays, which the same checks the earlier designs' steps had would show: a perfect or habitual alone is said as now.
- **The docs** move with it: the clause model's `Aspected`, and its note that which aspects stack is for this work to settle, and grammar.md's aspect.

## Open

- Whether a viewpoint should go over a negation after all, if a language turns up saying one.
- What negative concord asks of a negation under a modal.
- The names: `Operator`, `Spine`, which could stay, since it's still what runs through the verb, `Habituated` and `Perfected`, and whether `Aspect`, holding only viewpoints now, becomes `Viewpoint`.
