namespace LanguageGenerator;

/*
  what a sentence means, independent of any language: words are meanings, like "dog", which each
  language's word coiner turns into its own roots. Syntax realizes it in a language
 */
/// <summary>
/// A noun or an indefinite pronoun, a relative clause saying more of it, if it has one, as in 'the
/// net she was mending' or 'nobody who goes into the forest', and how the speaker regards whoever
/// it is, as someone above them, say, or no way in particular.
/// </summary>
public record NounPhrase(Nominal Head, Propositional? Relative, Regard Regard);

/// <summary>What a noun phrase is of: a noun with what modifies it, an indefinite pronoun, or a name.</summary>
public union Nominal(Noun, IndefinitePronoun, Name)
{
    /// <summary>
    /// The word whose class it takes: its noun, its kind's noun, as 'somebody' is a person, or the
    /// name itself.
    /// </summary>
    public string Meaning => this switch
    {
        Noun noun => noun.Meaning,
        IndefinitePronoun pronoun => pronoun.AsNoun.Meaning,
        Name name => name.Written,
    };
}

/// <summary>
/// A name, as Marta is a person's and Hollow a village's, written with its capital. Each language
/// says it with its own nearest sounds, from the pronunciation the text's noun file gives it.
/// </summary>
//it's one particular person or place, so it's singular and definite, and takes no article
public record Name(string Written)
{
    /// <summary>Whether a word is written as a name: with a capital and then a lowercase letter, as Marta is and DEF isn't.</summary>
    public static bool LooksLike(string word) => word.Length > 0 && char.IsUpper(word[0]) && word.Any(char.IsLower);
}

/// <summary>
/// A noun with any adjectives modifying it, in English order, which one it is, as in 'the third',
/// its determination, saying which of what it names it picks out and how many, and whose it is, as
/// in 'the king's house'.
/// </summary>
public record Noun(string Meaning, ValueList<Adjective> Adjectives, int? Ordinal, Determination Determination, Argument? Possessor)
{
    /// <summary>How many of it there are, as its grammar says, which its determination fixes.</summary>
    public Number Number => Determination.Number;
}

/// <summary>
/// Which of what a noun names its phrase picks out, the work of its determiner: none, as in 'dogs'
/// and 'three dogs', 'a', the definite article or a demonstrative, as in 'the dogs' and 'these
/// dogs', or 'some', 'no' or 'every', which take the determiner's place, so none of them has an
/// article, a demonstrative or an amount.
/// </summary>
public union Determination(Determination.Bare, Determination.Indefinite, Determination.Definite, Determination.Some, Determination.No, Determination.Every)
{
    /// <summary>
    /// How many there are, as its noun's grammar says: its amount's, a number of its own, or singular
    /// for 'a' and 'every'.
    /// </summary>
    public Number Number => this switch
    {
        Bare bare => bare.Amount.Number,
        Definite definite => definite.Amount.Number,
        Some some => some.Number,
        No no => no.Number,
        Indefinite or Every => Number.Singular,
    };

    /// <summary>The amount said beside the noun, where the determination takes one.</summary>
    public Amount? Amount => this switch
    {
        Bare bare => (Amount?)bare.Amount,
        Definite definite => definite.Amount,
        Indefinite or Some or No or Every => null,
    };

    /// <summary>No determiner, as 'dogs', 'water', 'three dogs' and 'many dogs' have.</summary>
    public record Bare(Amount Amount);

    /// <summary>One that counts, which the hearer can't pick out, as 'a dog' is.</summary>
    public record Indefinite;

    /// <summary>
    /// What the hearer can pick out: which one it is, the identifiability Lyons takes as
    /// definiteness's core, or all there is of it in the scene, as 'the dogs' can be. A distance
    /// makes it a demonstrative, as in 'these dogs', and with none it's the article's.
    /// </summary>
    public record Definite(Distance? Distance, Amount Amount);

    /// <summary>
    /// Any other indefinite, as unstressed 'some' is: 'some dogs', 'some water', or 'some guy', one
    /// in particular the speaker can't or won't say.
    /// </summary>
    public record Some(Number Number);

    /// <summary>None of it, as in 'no traveler' and 'no dogs'.</summary>
    public record No(Number Number);

    /// <summary>Every one of it, taken one at a time, as in 'every light', so it's singular.</summary>
    public record Every;
}

/// <summary>
/// How many there are, Milsark's weak, cardinal reading: a grammatical number, the vaguest amount,
/// a count, as in 'three dogs', or 'many' or 'few'.
/// </summary>
public union Amount(Number, Cardinal, Many, Few)
{
    /// <summary>The noun's number for it: the number itself, a count's, or plural for 'many' and 'few'.</summary>
    public Number Number => this switch
    {
        Number number => number,
        Cardinal cardinal => cardinal.Number,
        Many or Few => Number.Plural,
    };
}

/// <summary>A count of something, as 'three' is, from 1 to the largest numeral a language says.</summary>
public record Cardinal(int Count)
{
    /// <summary>One is singular, two dual, a few paucal and more plural, each falling back as the language needs.</summary>
    public Number Number => Count switch
    {
        1 => Number.Singular,
        2 => Number.Dual,
        <= 5 => Number.Paucal,
        _ => Number.Plural,
    };
}

/// <summary>Many of something, as an amount, 'many dogs', or a portion, 'many of the dogs'.</summary>
public record Many;

/// <summary>Few of something, as an amount, 'few dogs', or a portion, 'few of the dogs'.</summary>
public record Few;

/// <summary>
/// How much of its whole a partitive is: a count, 'many' or 'few', as in 'three of the dogs', or a
/// share of it, as in 'some of', 'none of', 'each of', 'all' and 'most'. It takes no number of its
/// own, since its whole says how many it's a part of.
/// </summary>
public union Portion(Cardinal, Many, Few, Portion.Some, Portion.No, Portion.Every, Portion.All, Portion.Most)
{
    /// <summary>Some of it, as in 'some of the dogs'.</summary>
    public record Some;

    /// <summary>None of it, as in 'none of the travelers'.</summary>
    public record No;

    /// <summary>Each of it, taken one at a time, as in 'each of the lights', which is singular.</summary>
    public record Every;

    /// <summary>All of it, as in 'all the dogs', 'all of us' and 'all dogs'.</summary>
    public record All;

    /// <summary>Most of it, as in 'most of the men' and 'most dogs'.</summary>
    public record Most;
}

/// <summary>
/// What a partitive is a part of: a noun phrase, as in 'most of the men', or a kind, as 'dogs' is in
/// 'all dogs', a pronoun, as in 'all of us', or a demonstrative, as in 'some of these'.
/// </summary>
public union Whole(NounPhrase, Pronoun, DemonstrativePronoun)
{
    /// <summary>It as what fills a role.</summary>
    public Argument Argument => this switch
    {
        NounPhrase phrase => phrase,
        Pronoun pronoun => pronoun,
        DemonstrativePronoun demonstrative => demonstrative,
    };
}

/// <summary>
/// An indefinite pronoun: a series, as 'some', 'no' or 'every', of a kind, as a person, a thing, a
/// place or a time, so that 'nobody' is the no series of persons, said as the language says its
/// indefinite pronouns.
/// </summary>
public record IndefinitePronoun(Series Series, Ontology Kind)
{
    /// <summary>It as a singular noun of its kind with its series' determination, as 'some person' is 'somebody'.</summary>
    public Noun AsNoun => new(Indefinites.NounFor(Kind), [], null, Series switch
    {
        Series.Some => new Determination.Some(Number.Singular),
        Series.No => new Determination.No(Number.Singular),
        Series.Every => new Determination.Every(),
        _ => throw new InvalidOperationException($"No series {Series}."),
    }, null);
}

/// <summary>
/// What fills a role: a noun phrase, a pronoun, a demonstrative standing alone, a part of one of
/// them, several of them joined by 'and' or 'or', a question word asking what fills it, 'here' or 'there' saying a
/// place, or, as an object, a clause or a quotation. In a relative clause, a gap is the role its
/// noun fills, and a relative word what Syntax says in its place; in a dependent clause, a shared
/// subject is the subject of the clause it depends on. An impersonal one is nobody, the subject of
/// a clause that has none, as Syntax says one where nothing else can be. Beside the subject, a
/// reflexive is the subject again and a reciprocal each of the subject's to the others, and an
/// object can be unspecified, there but not said.
/// </summary>
//what agrees with one depends on the language, so that's Agreement.AgreementOf's to say
public union Argument(NounPhrase, Pronoun, DemonstrativePronoun, Argument.Partitive, Coordination, QuestionWord, DemonstrativePlace, Complement, Quotation, Gap, RelativeWord, Shared, Impersonal,
    Promoted, Itself, EachOther, ReflexivePronoun, Unspecified)
{
    /// <summary>
    /// A part of a whole, as in 'most of the men', 'three of the dogs', 'each of them' and 'all of
    /// us', or of a kind, as in 'all dogs'. English says 'all the dogs' and 'all dogs' without 'of'.
    /// </summary>
    public record Partitive(Portion Portion, Whole Whole);
}
/// <summary>
/// Nobody: the subject of a clause with none, as Russian mne strašno 'to me fearful' has, whose verb
/// agrees as a third person singular. Nothing is said in its place.
/// </summary>
public record Impersonal;

/// <summary>
/// A phrase saying where, to where, from where, which way, to whom, with whom or with what something
/// happened, what it was like, when it happened or for how long. A spatial one says where relative
/// to its place too, so 'into the river' is a goal In the river.
/// </summary>
public record Oblique(Role Role, Argument Argument, Configuration Configuration)
{
    public static IReadOnlyList<Role> Roles { get; } =
        [Role.Recipient, Role.Experiencer, Role.Location, Role.Goal, Role.Source, Role.Route, Role.Companion, Role.Instrument, Role.Beneficiary, Role.Similative, Role.Time, Role.Duration, Role.Agent];

    /// <summary>The roles that say where, which can take a configuration.</summary>
    public static IReadOnlyList<Role> Spatial { get; } = [Role.Location, Role.Goal, Role.Source, Role.Route];
}
