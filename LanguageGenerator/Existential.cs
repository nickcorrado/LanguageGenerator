namespace LanguageGenerator;

/// <summary>
/// What a language says 'there is' with, after Creissels' types of existential predicators, and
/// where each puts what's said to be. WALS doesn't count them.
/// </summary>
public union ExistentialVerb(ExistentialVerb.Locational, ExistentialVerb.Have, ExistentialVerb.Own)
{
    /// <summary>The existential is the verb that says where something is, as Japanese aru and Finnish olla say both.</summary>
    public record Locational(ExistentialPivot Pivot);

    /// <summary>
    /// The existential is 'have', as Mandarin yǒu, Spanish hay and Greek éxei are, which takes what's
    /// said to be as its object, never agreeing with it, and has its subject's place filled otherwise.
    /// </summary>
    public record Have(ExistentialSubject Subject);

    /// <summary>The existential is a word of its own, as Turkish var and Hebrew yesh are.</summary>
    public record Own(Lexeme Word, ExistentialPivot Pivot);

    /// <summary>Where what's said to be goes, which with 'have' is out of the subject's place, unagreed with.</summary>
    public ExistentialPivot Pivot => this switch
    {
        Locational locational => locational.Pivot,
        Have have => new ExistentialPivot.Demoted(have.Subject, false),
        Own own => own.Pivot,
    };
}

/// <summary>Where what's said to be goes in a clause saying that it is, when its verb isn't 'have'.</summary>
public union ExistentialPivot(ExistentialPivot.Subject, ExistentialPivot.Demoted)
{
    /// <summary>
    /// In the subject's place, as in a clause saying where it is, which some languages tell apart
    /// from it only by definiteness, and agreed with, as any subject is.
    /// </summary>
    public record Subject;

    /// <summary>
    /// In the object's place, with something else or nothing in the subject's, and agreed with or
    /// not, as English there are agrees and French il y a doesn't, though it keeps the subject's
    /// case.
    /// </summary>
    public record Demoted(ExistentialSubject Subject, bool Agrees);

    /// <summary>Whether the verb agrees with what's said to be.</summary>
    public bool Agrees => this switch
    {
        Subject => true,
        Demoted demoted => demoted.Agrees,
    };
}

/// <summary>What goes in the subject's place in a clause saying that something is, when what's said to be doesn't.</summary>
public enum ExistentialSubject
{
    /// <summary>
    /// The place, the inverse of a clause saying where something is, as Russian v dome sobaka 'in
    /// house dog' and Japanese tsukue ni hon ga aru 'desk at book is' have it.
    /// </summary>
    Location,
    /// <summary>Nothing, as Spanish hay un mapa 'has a map' has it.</summary>
    None,
    /// <summary>The language's 'there', as English there, French y and Italian ci are.</summary>
    There,
    /// <summary>A dummy 'it', as French il and German es are, unsaid where pronouns are dropped.</summary>
    It,
}

/// <summary>Which verb a language says 'there is' with, as a spec names it.</summary>
public enum ExistentialVerbKind
{
    Locational,
    Have,
    Own,
}

/// <summary>What goes in the subject's place in a clause saying that something is, as a spec names it, with what's said to be its Pivot.</summary>
public enum ExistentialSubjectKind
{
    Pivot,
    Location,
    None,
    There,
    It,
}

/// <summary>
/// How a language says that something is, or is somewhere, as in 'there is a map in the
/// watchtower': its verb, with where it puts what's said to be, and its word for 'there isn't', if
/// it has one, as Turkish yok, Hebrew eyn and Mandarin méiyǒu are, which Croft's negative
/// existential cycle has languages gain and lose.
/// </summary>
public record Existential(ExistentialVerb Verb, Lexeme? Negative)
{
    /// <summary>The meaning whose honorific and humble words say that someone honored, or the humble speaker, is somewhere.</summary>
    public const string Meaning = "exist";

    /// <summary>Whether what's said to be is the verb's object, as it is of 'have'.</summary>
    public bool PivotIsObject => Verb.Value is ExistentialVerb.Have;

    /// <summary>Which verb it is, as a spec names it.</summary>
    public ExistentialVerbKind Kind => Verb switch
    {
        ExistentialVerb.Locational => ExistentialVerbKind.Locational,
        ExistentialVerb.Have => ExistentialVerbKind.Have,
        ExistentialVerb.Own => ExistentialVerbKind.Own,
    };

    /// <summary>What goes in the subject's place, as a spec names it.</summary>
    public ExistentialSubjectKind SubjectKind => Verb.Pivot switch
    {
        ExistentialPivot.Subject => ExistentialSubjectKind.Pivot,
        ExistentialPivot.Demoted demoted => demoted.Subject switch
        {
            ExistentialSubject.Location => ExistentialSubjectKind.Location,
            ExistentialSubject.None => ExistentialSubjectKind.None,
            ExistentialSubject.There => ExistentialSubjectKind.There,
            ExistentialSubject.It => ExistentialSubjectKind.It,
            _ => throw new InvalidOperationException($"No spec name for {demoted.Subject}."),
        },
    };

    /// <summary>What a spec's name puts in the subject's place, or null when it names what's said to be.</summary>
    public static ExistentialSubject? SubjectFor(ExistentialSubjectKind kind) => kind switch
    {
        ExistentialSubjectKind.Pivot => null,
        ExistentialSubjectKind.Location => ExistentialSubject.Location,
        ExistentialSubjectKind.None => ExistentialSubject.None,
        ExistentialSubjectKind.There => ExistentialSubject.There,
        ExistentialSubjectKind.It => ExistentialSubject.It,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };
}
