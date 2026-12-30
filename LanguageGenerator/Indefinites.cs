namespace LanguageGenerator;

/// <summary>
/// A language's word saying how much or how many of something, as 'all', 'every' or 'few' do, which
/// says a determination, an amount or a portion.
/// </summary>
public enum Quantifier
{
    All,
    /// <summary>Every one of something, taken one at a time, as 'every' and 'each' say.</summary>
    Every,
    Some,
    Many,
    Few,
    Most,
    /// <summary>None of something, as 'no' says in 'no traveler came'.</summary>
    No,
}

/// <summary>
/// What an indefinite pronoun stands for, as Haspelmath's ontological categories have it: a person,
/// as 'someone', a thing, as 'something', a place, as 'somewhere', or a time, as 'sometime' and
/// 'never'. These are the categories the question words who, what, where and when ask about.
/// </summary>
public enum Ontology
{
    Person,
    Thing,
    Place,
    Time,
}

/// <summary>How a language makes its indefinite pronouns, like 'someone' and 'nothing', as WALS 46A counts them.</summary>
public enum IndefinitePronouns
{
    /// <summary>From its question words, as Japanese dare-ka 'who-INDF' is 'someone'.</summary>
    InterrogativeBased,
    /// <summary>From nouns for 'person', 'thing' and 'place', as English some-body and some-thing.</summary>
    GenericNounBased,
    /// <summary>From words of their own, as Latin aliquis 'someone'.</summary>
    Special,
    /// <summary>
    /// Some one way and some the other, as Semelai's 'someone' is from a noun and its 'something' from
    /// a question word, and Maori's the other way around.
    /// </summary>
    Mixed,
}

/// <summary>
/// What the indefinite pronouns of persons, or of things, places and times, are made from: question
/// words, a generic noun, or words of their own.
/// </summary>
public union IndefiniteSource(IndefiniteSource.Interrogative, IndefiniteSource.GenericNoun, IndefiniteSource.Special)
{
    /// <summary>
    /// Question words, each with a marker for its series, as Japanese dare-ka 'who-INDF' and dare-mo
    /// 'who-every', which goes on the question word as an affix or a word.
    /// </summary>
    public record Interrogative(IReadOnlyDictionary<Series, Exponent> Markers);

    /// <summary>A generic noun with its series' quantifier, as 'some person' is 'somebody'.</summary>
    public record GenericNoun;

    /// <summary>A word of its own for each series of each kind, as Latin aliquis 'someone'.</summary>
    public record Special(IReadOnlyDictionary<(Series Series, Ontology Kind), Lexeme> Words);
}

/// <summary>
/// A series of indefinite pronouns, as Haspelmath calls them: 'some', as in 'someone', 'no', as in
/// 'nobody', and 'every', as in 'everyone'.
/// </summary>
public enum Series
{
    Some,
    No,
    Every,
}

/// <summary>
/// Whether a negative indefinite like 'nobody' takes the verb's negation too, as WALS 115A counts
/// languages.
/// </summary>
public enum NegativeIndefiniteNegation
{
    /// <summary>Always, as Russian nikto ne prishël 'nobody not came'.</summary>
    Always,
    /// <summary>Never, as English nobody came and German niemand kam.</summary>
    Never,
    /// <summary>Only where it comes after the verb, as Spanish no vino nadie but nadie vino.</summary>
    AfterVerb,
}

/// <summary>
/// A language's quantifiers and indefinite pronouns: what 'someone' and 'nobody' are made from, and
/// what 'something', 'nowhere' and 'never' are, places and times going as things do; a word for each
/// quantifier, which goes before or after its noun; and whether a negative indefinite takes the
/// verb's negation too.
/// </summary>
//an indefinite made from a noun is that noun with its quantifier, so its series' quantifiers are the language's quantifier words
public record Indefinites(IndefiniteSource Persons, IndefiniteSource Things, IReadOnlyDictionary<Quantifier, Lexeme> Quantifiers, bool QuantifiersBeforeNoun,
    NegativeIndefiniteNegation Negation)
{
    public static IReadOnlyList<Ontology> Kinds { get; } = Enum.GetValues<Ontology>();

    /// <summary>The noun an indefinite of this kind is made from, where it's made from one, as 'some-body' is from a noun for a person.</summary>
    public static string NounFor(Ontology kind) => kind switch
    {
        Ontology.Person => "person",
        Ontology.Thing => "thing",
        Ontology.Place => "place",
        Ontology.Time => "time",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    /// <summary>What the indefinite pronouns are made from, as a spec names it.</summary>
    public IndefinitePronouns Type => (Persons, Things) switch
    {
        (IndefiniteSource.Interrogative, IndefiniteSource.Interrogative) => IndefinitePronouns.InterrogativeBased,
        (IndefiniteSource.GenericNoun, IndefiniteSource.GenericNoun) => IndefinitePronouns.GenericNounBased,
        (IndefiniteSource.Special, IndefiniteSource.Special) => IndefinitePronouns.Special,
        (IndefiniteSource.Interrogative, IndefiniteSource.GenericNoun or IndefiniteSource.Special)
            or (IndefiniteSource.GenericNoun, IndefiniteSource.Interrogative or IndefiniteSource.Special)
            or (IndefiniteSource.Special, IndefiniteSource.Interrogative or IndefiniteSource.GenericNoun) => IndefinitePronouns.Mixed,
    };

    /// <summary>The indefinite pronouns' words of their own, where they have any.</summary>
    public IEnumerable<Lexeme> Own => new[] { Persons.Value, Things.Value }.Distinct().OfType<IndefiniteSource.Special>().SelectMany(s => s.Words.Values);

    /// <summary>
    /// The roles an indefinite of this kind can fill, or null for any a noun can: a place says where,
    /// to where or from where, as 'somewhere' does, and a time when, as 'never' does.
    /// </summary>
    public static IReadOnlyList<Role>? RolesOf(Ontology kind) => kind switch
    {
        Ontology.Place => [Role.Location, Role.Goal, Role.Source],
        Ontology.Time => [Role.Time],
        Ontology.Person or Ontology.Thing => null,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    /// <summary>What the indefinite pronouns of a kind are made from, places and times going as things do.</summary>
    public IndefiniteSource SourceOf(Ontology kind) => kind switch
    {
        Ontology.Person => Persons,
        Ontology.Thing or Ontology.Place or Ontology.Time => Things,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    /// <summary>The question word an indefinite of this kind is made from, where it's made from one.</summary>
    public static InterrogativeWord QuestionWordFor(Ontology kind) => kind switch
    {
        Ontology.Person => InterrogativeWord.Who,
        Ontology.Thing => InterrogativeWord.What,
        Ontology.Place => InterrogativeWord.Where,
        Ontology.Time => InterrogativeWord.When,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    /// <summary>
    /// Whether this is a negative indefinite, as 'nobody' and 'no traveler' are, or has one joined in
    /// it, as 'nobody and nothing' does.
    /// </summary>
    public static bool IsNegative(Argument argument) => argument switch
    {
        NounPhrase { Head.Value: Noun { Determination.Value: Determination.No } or IndefinitePronoun { Series: Series.No } } => true,
        //'none of the travelers' is as negative as 'no traveler'
        Argument.Partitive { Portion.Value: Portion.No } => true,
        Coordination c => c.Items.Any(IsNegative),
        NounPhrase or Argument.Partitive or Pronoun or DemonstrativePronoun or QuestionWord or DemonstrativePlace or Complement or Quotation or Gap or RelativeWord or Shared or Impersonal
            or Promoted or Itself or EachOther or ReflexivePronoun or Unspecified => false,
    };
}
