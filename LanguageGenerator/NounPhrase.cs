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
/// A noun with any adjectives modifying it, in English order, how many of it there are if a numeral
/// says, as in 'three wolves', which one it is, as in 'the third', a quantifier, as in 'every dog',
/// an article or a demonstrative, as 'the dog' and 'this dog' have, and whose it is, as in 'the
/// king's house'.
/// </summary>
//no determiner is a bare noun, as English has for 'dogs', 'water' or 'my dog'
public record Noun(string Meaning, Number Number, ValueList<Adjective> Adjectives, int? Count, int? Ordinal, Quantifier? Quantifier, Determiner? Determiner,
    Argument? Possessor);

/// <summary>
/// An indefinite pronoun: a series, as 'some', 'no' or 'every', of a kind, as a person, a thing, a
/// place or a time, so that 'nobody' is the no series of persons, said as the language says its
/// indefinite pronouns.
/// </summary>
public record IndefinitePronoun(Quantifier Series, Ontology Kind)
{
    /// <summary>It as a noun of its kind with its series' quantifier, as 'some person' is 'somebody'.</summary>
    public Noun AsNoun => new(Indefinites.NounFor(Kind), Number.Singular, [], null, null, Series, null, null);
}

/// <summary>
/// What determines a noun: whether it's definite, as 'the dog' is and 'a dog' isn't, or a
/// demonstrative pointing it out, as in 'this dog', which makes it definite, so a noun has one or
/// the other.
/// </summary>
public union Determiner(Definiteness, Distance);
/// <summary>
/// What fills a role: a noun phrase, a pronoun, a demonstrative standing alone, several of them
/// joined by 'and' or 'or', a question word asking what fills it, 'here' or 'there' saying a
/// place, or, as an object, a clause or a quotation. In a relative clause, a gap is the role its
/// noun fills, and a relative word what Syntax says in its place; in a dependent clause, a shared
/// subject is the subject of the clause it depends on. An impersonal one is nobody, the subject of
/// a clause that has none, as Syntax says one where nothing else can be. Beside the subject, a
/// reflexive is the subject again and a reciprocal each of the subject's to the others, and an
/// object can be unspecified, there but not said.
/// </summary>
//what agrees with one depends on the language, so that's Syntax.AgreementOf's to say
public union Argument(NounPhrase, Pronoun, DemonstrativePronoun, Coordination, QuestionWord, DemonstrativePlace, Complement, Quotation, Gap, RelativeWord, Shared, Impersonal, Promoted, Itself, EachOther, ReflexivePronoun, Unspecified);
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
