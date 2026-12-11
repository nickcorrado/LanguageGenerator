# The noun phrase model: a design

A proposal for what a noun phrase means before any language says it, as the [clause model](clause-model.md) is for the clause: which of what a noun names it picks out, and how much of it. It replaces `Noun`'s `Number`, `Count`, `Quantifier` and `Determiner`, the `Determiner` union, and `IndefinitePronoun`'s use of `Quantifier`, for the reasons [Why](#why) gives. Nothing here is built yet.

## Why

A noun is `Noun(Meaning, Number, Adjectives, Count?, Ordinal?, Quantifier?, Determiner?, Possessor?)`. Count, quantifier and determiner are three fields, each free of the others, but they aren't free of each other in meaning, and the parser says so. Each of these refusals exists only because the types allow what the grammar doesn't:

| Refusal | What it patches |
| --- | --- |
| A quantifier never goes with `NDF` | *Some*, *no* and *every* compete with the articles for one place, but sit in another field |
| `every` and `no` go with neither `DEF` nor a demonstrative | The same |
| Only `all` goes with a number | *Many* and *few* are amounts, as a numeral is, but are quantifiers beside it |

`ClauseFile.Single` patches a fourth: it asks `noun.Number == Number.Singular && noun.Count is null or 1`, since a count and a number can disagree. Nothing checks the others: *every* with a plural, or *many* and *few* with a singular.

Beyond the refusals:

- **One field holds three kinds of word.** `Quantifier` has *every*, *no* and *some*, which take a determiner's place; *many* and *few*, which take a numeral's; and *all* and *most*, which go outside a determiner, as in 'all the dogs'.
- **A partitive is a quantifier beside an article.** 'Most of the men' is `(man.PL.DEF most)`, a `Most` beside a `Definite`, the same shape 'the many travelers' would have. Partee finds *many* and *few* with two readings, a cardinal one, 'many dogs', and a proportional one, 'many of the dogs', and the model tells them apart only by whether there's an article. 'Each of the dogs' is refused, and 'all of us' can't be written.
- **An indefinite pronoun's series is a `Quantifier`.** `IndefinitePronoun(Quantifier Series, Ontology Kind)` allows a *most* series and a *many* one, which no language has. `Indefinites.Series` lists the three that exist.
- **A possessed noun is bare.** 'My dog' is `(dog possessor:1SG)`, with no determiner, though it's as definite as 'the dog'. English leaves the article out beside a possessor and Italian keeps it, *il mio amico* 'the my friend', and both have an indefinite one, 'a friend of mine', *un mio amico*. Whether the article is said is the language's choice, not the meaning's.

## Principles

The clause model's, which this follows:

- **Meaning, not form.** Whether a language says 'the' beside 'my', marks a partitive's whole with 'of' or a case, or has a word for 'both' is its choice, and Syntax's to say.
- **Each distinction once, at the level the literature puts it.** The layers follow Abney's determiner phrase, in the order Greenberg's Universal 20 and Cinque give. The determination follows Milsark's and Barwise and Cooper's weak and strong determiners, and definiteness Lyons's. The partitive follows Jackendoff's partitive constraint, as de Hoop, Ladusaw and Reed loosen it, and Matthewson's quantifiers, which take a noun phrase with its determiner.
- **A dependency between fields is said by where the field is.** An amount goes only in the determinations that take one, a number only where nothing else fixes it, and a partitive's whole is a noun phrase of its own.

## The layers

From the inside out, in Greenberg's order of demonstrative, numeral, adjective and noun, with *all* outside it, as in *all these three big dogs*:

### The noun

What the noun names and what narrows it: its meaning, adjectives, ordinal and possessor, as now, with its determination in place of `Number`, `Count`, `Quantifier` and `Determiner`.

```
record Noun(string Meaning, ValueList<Adjective> Adjectives, int? Ordinal,
    Determination Determination, Argument? Possessor)
{
    public Number Number => …   // its determination's, as [The amount](#the-amount) says
}
```

A noun's number is how many of it there are, as its grammar says, so it's part of its determination: an amount, or a number of its own where the determination takes no amount, or singular for *a* and *every*. A count can't disagree with it, since a count is what fixes it.

### The determination

Which of what the noun names the phrase picks out, the work of its determiner. Milsark's weak determiners, *a*, *some*, *no* and the numerals, say how many there are, and his strong ones, *the*, *every*, *all* and *most*, what share of the noun's set it is. *Many* and *few* are both, which Partee splits into a cardinal reading and a proportional one.

```
union Determination(Determination.Bare, Determination.Indefinite, Determination.Definite,
    Determination.Some, Determination.No, Determination.Every)
{
    record Bare(Amount Amount)                               // 'dogs', 'water', 'three dogs', 'many dogs'
    record Indefinite                                        // 'a dog', always singular
    record Definite(Distance? Distance, Amount Amount)   // 'the dog', 'these dogs', 'the three dogs'
    record Some(Number Number)                               // 'some dogs', 'some water', 'some guy'
    record No(Number Number)                                 // 'no traveler', 'no dogs'
    record Every                                             // 'every light', always singular
}
```

Each case is the determination's alone, so it's nested in it, as the code's unions have their cases. The prose here names a case without its union where it's clear which.

- **`Definite`** is what the hearer can pick out: which one it is, the identifiability Lyons takes as definiteness's core, or all there is of it in the scene, as 'the dogs' can be, Hawkins's inclusiveness. Lyons treats definiteness as a grammatical category that no one meaning defines. A demonstrative is definite with a distance, as the clause format already says, and with none it's the article's. 'The this dog' can't be written, and a language that keeps its article beside a demonstrative, as Greek and Hungarian do, still says both.
- **`Indefinite` is one thing that counts, and `Some` is every other indefinite.** English *some* is three words. Unstressed *sm*, as in 'I saw some dogs' and 'have some water', is the indefinite of what isn't one countable thing, as Spanish *unos perros* and French *des chiens* and *du pain* are, and that's `Some`, plural or singular. Singular with a noun that counts, it's 'some guy called', one in particular the speaker can't or won't say, the specific function Haspelmath's *some* series has. Which of the two a singular `Some` is depends on whether its noun is a mass, which is the noun's to say, not the determination's. Stressed *some*, as in 'some dogs bark and some don't', is a portion of a kind, a [partitive](#the-partitive).
- **`Some`, `No` and `Every`** take the determiner's place, so none of them can have an article, a demonstrative or an amount. The first two refusals go.
- **An amount** goes only in a bare or definite determination, so 'a three dogs' and 'every three dogs' can't be said. The third refusal goes. `Some` and `No` take a number of their own, and `Indefinite` and `Every` are singular.

### The amount

How many there are, Milsark's weak, cardinal reading. A grammatical number is the vaguest amount, what a noun says of how many when nothing else does:

```
union Amount(Number, Cardinal, Many, Few)   // 'dogs', 'three dogs', 'many dogs', 'the many travelers'

record Cardinal(int Count)
record Many
record Few
```

`Cardinal`, `Many` and `Few` are a portion's too, so they stay outside both unions.

`Number` is the grammeme it is now, as `Definiteness` is a case of today's `Determiner`. The noun's number is its amount's: the number itself, or for a count singular for one, dual for two, paucal for a few and plural for more, as the parser's `NumberFor` gives it now, or plural for *many* and *few*. Each language falls back from a number it doesn't have as Syntax does now, and Syntax still keeps a noun singular after a numeral where the language does, as Turkish *üç kurt* 'three wolf' is.

*All* and *most* are no amount, since there's no 'the all dogs'. They're always [partitives](#the-partitive), of a definite whole, as in 'all the dogs', or of a kind, as in 'all dogs bark', which Matthewson takes as *all* over a bare plural.

### The partitive

A part of a definite whole, as in 'most of the men', 'three of the dogs', 'each of them' and 'all of us', or of a kind, as in 'all dogs' and 'most water'. Jackendoff's partitive constraint says the whole is definite, so there's no 'most of men'. It isn't quite right as it stands: Abbott's 'one of some boys who were playing in the alley got arrested' has an indefinite whole, and de Hoop restates the constraint as a whole that's one particular group, an entity, rather than a definite one. Matthewson finds St'át'imcets quantifiers always taking a noun phrase with its determiner, never a bare noun, and argues that English reduces to the same pattern. Her quantifiers take an argument, and a bare plural is one, as Carlson has it naming a kind, so 'all dogs' and 'most dogs' are *all* and *most* of the kind dogs. *Every* is the case that fits her pattern worst, and it stays a determination here.

```
record Argument.Partitive(Portion Portion, Whole Whole)  // nested in Argument, whose case it is alone

union Portion(Cardinal, Many, Few, Portion.Some, Portion.No, Portion.Every, Portion.All, Portion.Most)
{
    record Some                                          // 'some of'
    record No                                            // 'none of'
    record Every                                         // 'each of'
    record All                                           // 'all', 'all of'
    record Most                                          // 'most', 'most of'
}
// with Cardinal, Many and Few: 'three of', 'many of', 'few of'

union Whole(NounPhrase, Pronoun, DemonstrativePronoun)  // 'the men', 'dogs', 'us', 'these'
```

A portion takes no number of its own, since its whole says how many it's a part of, so `Portion.Some` and `Portion.No` have no fields, where `Determination.Some` and `Determination.No` carry a number.

- **It's an argument of its own,** not a field of the noun, since its whole can be a pronoun, as in 'all of us', or a demonstrative, as in 'some of these'. A whole that's a noun phrase has its own relative clause and standing, so Hollow's 'most of the men here' is a `Most` of *the men who are here*.
- **'All the dogs' and 'all three dogs' are partitives:** all of the dogs, all of the three dogs, which English says without 'of'. So are 'all dogs' and 'most dogs', of a kind, which English says without 'of' or 'the'.
- **`Every` is *every* in a determination and *each* in a partitive,** as in 'every light' and 'each of the lights', since English *every* can't take a whole and *each* can, as Gil notes. Syntax says each with its own word where the language has two.
- **Any noun phrase can be a whole.** The partitive constraint isn't a rule of grammar: Abbott's indefinite whole is fine, and Ladusaw and Reed account for the constraint in pragmatics, not semantics. So the model checks nothing of the whole. 'Most of three dogs' is odd as an odd sentence is, the writer's to leave out. A bare whole whose amount is a number and not a count, *many* or *few* is read as a kind, as 'all dogs' is.

### Indefinite pronouns

```
record IndefinitePronoun(Series Series, Ontology Kind)
enum Series { Some, No, Every }       // Haspelmath's series
```

`AsNoun` gives the noun its kind's meaning with the series' determination, singular, as 'somebody' is 'some person': `Determination.Some(Singular)`, `Determination.No(Singular)` or `Determination.Every`. An indefinite pronoun is always singular, so its series has no number to disagree with.

`Series` is an enum, not a union, since it's a key: it takes `Quantifier`'s place in `IndefiniteSource.Interrogative`'s markers and `IndefiniteSource.Special`'s words, which have one for each series and no more.

### Possessed nouns

A possessor narrows the noun and says nothing of its determination, as Lyons finds definiteness not inherent in possessives: 'my dog' is definite with a possessor, and 'a dog of mine' indefinite with one, as Italian *il mio amico* and *un mio amico* are. Lyons divides languages into determiner-genitive ones, whose possessor takes the determiner's place, as English's does, so 'the my dog' can't be said, and adjectival-genitive ones, whose possessor goes beside it, as Italian's does. A language can have both, as Spanish has *mi casa* and *la casa mía*. A partitive needs this too: 'most of my dogs' has a definite whole.

For now every language puts its possessor in the determiner's place, as English does, so a definite possessed noun takes no article. The modifier's place, and a language with both, are on the [roadmap](roadmap.md#noun-phrases).

## The whole

```
NounPhrase(Nominal Head, Propositional? Relative, Regard Regard)         as now
  Nominal = Noun | IndefinitePronoun | Name                               as now
    Noun(Meaning, Adjectives, Ordinal?, Determination, Possessor?)      its Number from its determination
      Determination = Bare(Amount) | Indefinite | Definite(Distance?, Amount)
                    | Some(Number) | No(Number) | Every
        Amount = Number | Cardinal | Many | Few
    IndefinitePronoun(Series, Kind)
      Series = Some | No | Every
Argument.Partitive(Portion, Whole)                                        a new case of Argument
  Portion = Cardinal | Many | Few | Some | No | Every | All | Most
  Whole   = NounPhrase | Pronoun | DemonstrativePronoun
```

`Determiner`, `Noun.Count` and `Noun.Number` as a field are gone. `Quantifier` stays only as the key to a language's quantifier words, `Indefinites.Quantifiers`, which Syntax looks up for each case.

## What the model provides for

What the model has to take without another redesign, beyond what it replaces, and where each goes. The roadmap's [noun phrases](roadmap.md#noun-phrases) say what's left to build for each.

| Item | Where it goes |
| --- | --- |
| 'A few' and 'several' | Cases of `Amount` apart from `Few`, since 'a few' is some and 'few' hardly any |
| 'Both' | `All` over a whole of two, said with a word of its own where the language has one |
| 'Enough bread' | A case of `Amount`, beside the degree model's 'enough' |
| Comparing amounts, 'more bread' | A grade on an amount, Bresnan's 'much' compared, as the [degree model](degree-model.md) lists |
| A quantifier away from its noun, 'they are all smiling' | A `Partitive` whose portion Syntax says apart from its whole |
| *Any*'s series, 'anyone can come' | A case of `Series`, and of `Determination` for 'any dog' |
| Measure phrases, 'a bowl of stew' | Not a partitive: Koptjevskaja-Tamm's pseudo-partitive, an amount of a substance measured out, not a share of a whole or a kind, a type of its own |
| Numeral classifiers | Syntax's, saying a `Cardinal` |
| Quantifiers that agree with their noun, as Spanish *todos* and *todas* do | Syntax's |
| A plural indefinite article, as Spanish *unos* and French *des* are | Syntax's, saying `Some` with it where the language has one |
| A specific indefinite apart from a plain one, 'a certain man' beside 'a man', 'some guy' beside 'a guy' | A field of `Indefinite` and `Some` |
| Mass nouns, which a singular `Some` reads as 'some water' and not 'some guy' | The noun's, in the noun file, with 'much' and 'little' how Syntax says `Many` and `Few` of one |
| One word for 'all' and 'every', told apart by its noun's number, as Haslinger and others find in some languages | Syntax's, as the language's quantifier words |
| A possessor beside the article, as Italian's is, or both, as Spanish has | Syntax's, a language's choice of Lyons's place for its possessor |

## How it's read and said

### The clause file

A portion is written `part:` in its whole's parentheses, after the noun or pronoun, as the noun's other parts are. Everything else in the parentheses is the whole's own: its adjectives, its relative clause, its standing, and an unlabeled number or quantifier, which is always its amount or its determination, never a portion. So a number on a definite noun is its amount, as in 'the three dogs', and a portion of three is `part:3`.

| Written | Means | Model |
| --- | --- | --- |
| `dog.PL` | 'dogs' | `Bare(Plural)` |
| `(wolf 3)` | 'three wolves' | `Bare(Cardinal 3)`, paucal |
| `(traveler.PL few)` | 'few travelers' | `Bare(Few)`, plural |
| `dog.NDF` | 'a dog' | `Indefinite`, singular |
| `(dog.PL some)` | 'some dogs' | `Some(Plural)` |
| `(water some)` | 'some water' | `Some(Singular)` |
| `(dog.DEF 3)` | 'the three dogs' | `Definite(Amount: Cardinal 3)` |
| `(traveler.PL.DEF many)` | 'the many travelers' | `Definite(Amount: Many)` |
| `(tree.PL.DIST old)` | 'those old trees' | `Definite(Distal, Plural)` |
| `(light every)` | 'every light' | `Every`, singular |
| `(traveler no)` | 'no traveler' | `No(Singular)` |
| `(house possessor:king)` | 'the king's house' | `Definite`, with a possessor |
| `(edge.DEF possessor:(forest.DEF old))` | 'the edge of the old forest' | `Definite`, with a possessor, as without `DEF` |
| `(house.NDF possessor:king)` | 'a house of the king's' | `Indefinite`, with a possessor |
| `(dog.PL part:all)` | 'all dogs' | `Partitive(All, dogs)`, of the kind |
| `(man.PL.DEF part:most relative:[be  subject:_  location:here])` | 'most of the men here' | `Partitive(Most, the men who are here)` |
| `(dog.PL.DEF part:3)` | 'three of the dogs' | `Partitive(Cardinal 3, the dogs)` |
| `(traveler.PL.DEF part:many)` | 'many of the travelers' | `Partitive(Many, the travelers)` |
| `(dog.DEF 3 part:all)` | 'all three dogs' | `Partitive(All, the three dogs)` |
| `(dog.PL.DEF part:every)` | 'each of the dogs' | `Partitive(Every, the dogs)`, refused today |
| `(1PL part:all)` | 'all of us' | `Partitive(All, 1PL)`, refused today |

A noun's number gloss is its number where its determination takes one. Where an amount, `NDF` or *every* fixes the number, a gloss that says another is refused, as `(root.PL 2)` is, since two is dual, and a language without a dual says it as a plural. `dog.PL.NDF` is refused for `(dog.PL some)`. The clause format's "a number makes the noun dual for two and paucal for a few, unless it says otherwise" loses its "unless".

A possessed noun is definite with `DEF` or without it. `DEF` there is English's 'the edge of the forest' beside 'the forest's edge', two ways of saying one meaning, so the parser takes either.

`all` and `most` are always a portion, so the parser refuses them unlabeled and says to write `part:`. So it does for `some`, `no` and `every` on a definite noun or a pronoun, which can only be a portion there.
### Syntax

- **A determination** is said as today: an article or a demonstrative for `Definite` and `Indefinite`, the quantifier word for `Some`, `No` and `Every`, and an amount as its numeral or quantifier word, each where it goes now. An definite possessed noun takes no article in any language, since each puts its possessor in the determiner's place. That's what's said today for one written bare. One written with `DEF`, as four of Hollow's are, loses its article in a language that has one.
- **A partitive** is said as `(man.PL.DEF most)` and `(dog.PL all)` are said today: its portion's word outside its whole, so nothing a language says changes. Marking the whole, as English does with 'of', Russian with the genitive in *bol'šinstvo mužčin* 'majority man.GEN.PL', and Turkish with the ablative in *meyve-ler-den üç elma* 'fruit-PL-ABL three apple', is a change of its own. Koptjevskaja-Tamm finds the ablative a common source of partitive markers.
- **Agreement:** a partitive agrees as its whole does, except that a portion of `Every` is singular, as 'each of the dogs is' is.
- **Negation:** `Indefinites.IsNegative` takes a `No` determination or a portion of `No`, so 'none of the travelers came' takes the language's negative concord as 'no traveler came' does.

## The changes

- **`NounPhrase.cs`:** `Noun` takes its determination and derives its number, the determination's types are new, and `Determiner` goes. Each `new Noun(...)` has a parameter and two nulls fewer, and its only `int?` is its ordinal, so no two nullable parameters of one type sit side by side to be swapped.
- **`Indefinites.cs`:** `Series`, as `IndefiniteSource`'s key in `Quantifier`'s place, and `IsNegative`.
- **`ClauseFile`:** the noun phrase parser builds a determination, its three refusals go, `part:` builds a partitive, on a noun or a pronoun, and a number gloss that disagrees with an amount, `NDF` or *every* is refused. `NumberFor` moves into the model, as a count's number, and `Single` asks only the noun's number.
- **The clause files:** the lines with a partitive take `part:`, as Hollow's 'most of the men here' does, and [the clause format](clause-format.md)'s quantifier examples with them. Hollow's 'between two roots', `(root.PL 2)`, loses its `PL`. `GlossPrompt` teaches `part:` and that a count gives the noun its number, and those Hollow lines are glossed again, not edited by hand.
- **`Syntax`:** `Determined`, `Modified` and `NumberOf` read the determination, and a partitive is said and agrees.
- **Tests:** every `Noun` built by hand, about fifty, and `TestData.BareNoun`.

## Names

- **`Determination`**, for what determiners and quantifiers do together. `Reference` reads as C#'s.
- **`Determination.Definite`**, nested, so it doesn't shadow the grammeme `Definiteness.Definite` in Syntax's patterns.
- **`Amount` and `Portion`** are stand-ins: they overlap, and their names should say which place each is for.
- **`Some`, `No`, `Every`, `All`, `Most`, `Many` and `Few`**, as cases and as `Series`' members, share their names with `Quantifier`'s. If `Quantifier` is only the key to a language's words, `QuantifierWord` would say so.
- **`Cardinal`**, shared by `Amount` and `Portion`, so top-level. `Ordinals.Cardinal`, a language whose ordinals are its cardinals, is nested, and inside `Ordinals` its name hides this one. Its field is `Count`, since `Number` is the grammeme's name.
