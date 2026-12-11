# Honorific and humble verbs

How a language uses separate verbs for the acts of someone honored, and for acts done toward them. Some examples:

- Korean *halmeoni-kkeseo jumusi-n-da* 'grandmother is sleeping' uses *jumusida* where anyone else *ja-n-da*. Japanese has *meshiagaru* 'eat' for someone honored where anyone else *taberu*.
- Korean *seonsaengnim-kke chaek-eul deuryeoss-da* 'I gave the teacher a book' uses *deurida* 'give' toward someone honored, where *juda* would do for anyone else.
- Japanese *ashita mairimasu* 'I'll come tomorrow', said to a customer, uses *mairu* for the speaker's own coming. Nobody honored is spoken of; *mairu* defers to the hearer.

[referent-honorifics.md](referent-honorifics.md) covers how a language honors whoever it speaks of: a pronoun, the verb's affix or plural, and the noun's mark. This doc covers the words that do the same job: an honorific verb for an honored subject's act, and a humble verb that lowers an act toward someone honored. It also covers the affix some languages humble an act with.

## Principles

- **Nothing new in the clause.** A subject's standing, an object's, a recipient's and the hearer's are all written already. Which verb they call for is the language's choice, by the address rule the other honorifics follow.
- **Honorific words agree with the subject, as the affix does.** Korean *gyesida* 'be (honored)' and *jumusida* 'sleep (honored)' carry *-si-* inside them. Japanese *irassharu* and *meshiagaru* stand where *o-V-ni naru* would, not beside it. An honorific word takes the place of the affix: one mark of honor on a verb, never two.
- **Humble words honor the act's target, not its subject.** Comrie places them on the speaker–referent axis, with the referent the object, not the subject. Korean *deurida* is for giving to someone honored, *boepda* for seeing or meeting them. Japanese *sashiageru*, *ukagau* and *o-V-suru* are Kikuchi's first kind of humble form, *kenjōgo* I. Middle Korean marked the same thing with a suffix, *-zop-*, and Maithili's verb agrees with how its object is honored, as Bickel, Bisang and Yādava describe. So a target honored is to the humble verb what a subject honored is to the honorific one.
- **Some humble words defer to the hearer instead.** Japanese *mairu* 'go, come', *oru* 'be', *mōsu* 'say' and *itasu* 'do' lower the speaker's own acts before an honored hearer, whoever the act is aimed at. Kikuchi calls these *kenjōgo* II, or *teichōgo*. They answer to the hearer, as the humble 'I' does, and follow the rule the same way.
- **A short list of common verbs.** Every language with these has them for a handful of everyday acts: eating, sleeping, going and coming, being somewhere, saying, dying, giving, seeing, knowing, doing. This holds for Korean, Japanese, Javanese *krama inggil* and *krama andhap*, Tibetan *zhesa*, the royal vocabularies of Thai and Khmer, and the chiefly words of Samoan and Pohnpeian. Anything else takes the affix if the language has one, or nothing. A whole vocabulary of polite words, nouns included, as Javanese *krama* has, is something else: a speech level in the lexicon.

## The language's side

```
record Politeness(AddressRule Rule, PoliteYous Pronouns, bool PredicatesByMeaning, PoliteVerbs Verbs, Honoring Honoring, Humbling Humbling)
record Honoring(HonoredThirds Pronoun, SubjectHonorific Verb, NounHonorific Noun, IReadOnlyList<string> Words)  // Words: the first few honorific meanings, empty for none
record Humbling(HumbleIs Pronoun, TargetHonorific Verb, IReadOnlyList<string> Words, HumbleReach Reach)         // the speaker's side: the humble 'I', and lowering an act
union TargetHonorific(TargetHonorific.None, Bound)         // an affix on a verb whose target is honored, as Middle Korean -zop-
enum HumbleReach { Target, TargetOrHearer }                // whether humble words also defer to an honored hearer
```

- **`Humbling` takes over `Politeness.Humble`.** The humble 'I' moves into it, beside the humble verb and its affix. The speaker's side then mirrors `Honoring`, the honored person's side.
- **A word of its own is a root, not a marker.** It's coined the way the lexicon coins any root: on demand, from a Random seeded by the language, the meaning and the respect, so it's as long as the language's verbs and it doesn't depend on what else was coined. Its gloss is `eat.HON` or `give.HUMB`, the way Leipzig glosses a portmanteau root. So the language holds which meanings have one, and the lexicon holds the words, asked for as `Verb(meaning, respect)`.
- **Each meaning gets its own word.** Japanese *irassharu* covers 'be', 'go' and 'come' alike, and *meshiagaru* both 'eat' and 'drink'. One honorific word for several plain ones is colexification of honorific meanings, which the lexicon's colexification, joining meanings whoever is spoken of, doesn't make.
- **The target affix goes where the subject affix does,** next to the root and outside only the passive. The two never meet, since a humble verb's subject isn't honored.

| Device | Kinds | As in |
| --- | --- | --- |
| Honorific words, for an honored subject's act | None; words of their own for the first few verbs on the list | Korean *jumusida* 'sleep', *japsusida* 'eat', *gyesida* 'be', *dolagasida* 'die'; Japanese *meshiagaru*, *ossharu* 'say', *nasaru* 'do'; Javanese *dhahar* 'eat', *tindak* 'go'; Tibetan *phebs* 'go, come' |
| Humble words, for an act toward someone honored | None; words of their own for the first few verbs on the list | Korean *deurida* 'give', *yeojjupda* 'ask', *boepda* 'see, meet'; Japanese *sashiageru* 'give', *ukagau* 'ask, visit'; Javanese *caos* 'give', *matur* 'say' |
| The target affix | None; an affix | Middle Korean *-zop-*; Maithili's object agreement; Japanese *o-V-suru*, a prefix with a light verb |
| Humble words before an honored hearer | Only toward a target; for the speaker's own acts before an honored hearer too | Japanese *mairu* 'go, come', *oru* 'be', *itasu* 'do' |

## Which verbs have a word

The list, in the order a language takes its words from it:

- **Honorific:** eat, sleep, say, go, come, exist, die, give, see, drink, know, do, sit, tell.
- **Humble:** give, say, ask, see, meet, go, come, exist, do, know, tell, receive.

A language with honorific words has them for the first several meanings on the list, three to all of them. A language with humble words does the same with that list. Nobody has ranked these meanings across languages, so the order is a guess from which ones the languages above share most. The count follows Korean's handful at the low end and Japanese's dozen at the high end.

The list uses the meanings English clause files use. *Exist* is the existential, of *there is* and *this village exists*, whose honorific word takes the place of whatever the language says it with, as Korean *gyesida* does (see [Existentials](grammar.md#existentials)). Where a known thing is, as in *the teacher is at home*, is said with the copula, which takes the affix as built, as Korean *seonsaengnim-i-si-da* does.

## When each is said

- **An honorific word goes on a verb whose subject is honored,** by the same rule as the affix:
  - a third person by their standing;
  - 'you' by the hearer's;
  - 'I' never.

  So it goes in every clause the affix goes in: relative, subordinate and complement clauses, and commands to an honored hearer, as Korean *deuseyo* 'please eat' is. A verb with no word of its own takes the affix, if the language has one.
- **Only in the active.** A passive's subject is what the act was done to, and nothing honors an act by who it was done to. So a passive keeps its plain verb, and the affix goes by its subject as built.
- **A humble word goes on a verb whose target is honored and whose subject isn't.** The target is the act's recipient, its object, or a goal that's a person, as in 'I visited the king'. Any of them honored is enough. Korean uses *deurida* for 'give' by the recipient and *boepda* for 'see' by the object, and nobody counts which wins where they differ. The subject needn't be the speaker: 'my brother gave grandmother a book' takes *deurida* too, since the subject isn't honored and the recipient is.
- **With `TargetOrHearer`, a humble word also goes on the speaker's own acts said to an honored hearer,** with no target needed. The subject is 'I' or an exclusive 'we'. This is the hearer the humble 'I' answers to, and the same rule decides it, so a line has both or neither: Japanese *watakushi ga mairimasu* 'I will come'. A hearer who's no one in particular is never deferred to.
- **The target affix goes where a humble word would,** on a verb with no word of its own, toward a target only. Japanese *o-V-suru* needs one: its hearer-facing kind is lexical, *mairu* and the rest.
- **What folds into the verb keeps it,** as 'want' and 'begin' already do with the event's verb. So *grandmother wants to sleep* is `sleep.HON-DESID` where the language marks wanting on the verb.

## The odds

Nobody counts honorific or humble verbs, and WALS has no chapter on them. Every language known to have them also honors whoever it speaks of in some other way: Korean and Japanese with a verb affix, Javanese and Tibetan with nouns and pronouns, Thai and Samoan with titles. So the odds are guesses, set high where the language already honors someone spoken of and low where it doesn't:

- **Honorific words:** three times in ten where the language has an honored pronoun, a verb mark or a noun mark, and three in a hundred where it has none.
- **Humble words:** six times in ten where it has honorific words, as Korean, Japanese, Javanese, Tibetan and Pohnpeian do, and three in a hundred where it doesn't.
- **The target affix:** one time in ten where the language marks an honored subject with an affix, since Middle Korean's and Maithili's sit beside one, and never in an isolating language.
- **Humble words before the hearer:** a quarter of the languages with humble words. Japanese is the clear case, and Korean's humble words all need a target.

The new draws come after the politeness stage's existing ones, so today's languages keep everything they have. A spec sets them with four settings:

- **`honorific-verbs` and `humble-verbs`:** how many meanings from each list have a word. Words are coined on demand, so any count can be written in, whatever was drawn. The words for the lexicon's basic verbs are coined up front, as those verbs are, so the description has them to show.
- **`humble-reach`:** whether humble words also defer to the hearer. It can be written in anywhere.
- **`target-honorific`:** the affix, only beside an affix for an honored subject. It's coined with what it decides, so a draw without it takes it from another draw that has it, as the other politeness values are taken (see [Parts taken from another draw](configuration.md#drawing-a-stage-to-match)).

## Glosses

- **An honorific word is glossed `eat.HON`,** in the same `HON` an honored person gets everywhere else.
- **A humble word is glossed `give.HUMB`,** in the same `HUMB` as the humble 'I'.
- **The target affix is `HUMB`,** since it humbles the act as the words do, as *o-V-suru* is Japanese's humble form.

## Glossing and Hollow

The clause file and the glosser need nothing new. The standings written for Hollow's people and its hearers are what these words read. Hollow would show:

- **Honorific words:** the king who doesn't *know*, and the honored hearer who *does* and *gives*, in the player's lines to the old woman. The forest that *wants* and *takes* gets the affix instead, where the language has one, since neither verb is on the list.
- **A humble word before the hearer:** *who told you I was coming?*, the player's own coming before the old woman, where the language defers to the hearer.
- **Little toward a target,** since Hollow has few acts done to someone honored: one is said in the passive, and an active is needed.

## Description

The command line's description has two lines in the same form as the others:
- honorific words with their meanings;
- humble words with their meanings, their reach, and the affix.

Its examples show both. 'The old woman sleeps', unregarded and honored, already shows the honorific word. 'I give the old woman the fish', with her unregarded and honored, shows the humble one.
