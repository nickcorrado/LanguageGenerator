namespace LanguageGenerator;

/// <summary>The existential is the verb that says where something is, as Japanese aru and Finnish olla say both.</summary>
public record LocationalExistential;

/// <summary>
/// The existential is 'have', as Mandarin yǒu, Spanish hay and Greek éxei are, which takes what's
/// said to be as its object.
/// </summary>
public record HaveExistential;

/// <summary>The existential is a word of its own, as Turkish var and Hebrew yesh are.</summary>
public record OwnExistential(Lexeme Word);

/// <summary>
/// What a language says 'there is' with, after Creissels' types of existential predicators. WALS
/// doesn't count them.
/// </summary>
public union ExistentialVerb(LocationalExistential, HaveExistential, OwnExistential);

/// <summary>Which verb a language says 'there is' with, as a spec names it.</summary>
public enum ExistentialVerbKind
{
    Locational,
    Have,
    Own,
}

/// <summary>What goes in the subject's place in a clause saying that something is.</summary>
public enum ExistentialSubject
{
    /// <summary>What's said to be, as in a clause saying where it is, which some languages tell apart from it only by definiteness.</summary>
    Pivot,
    /// <summary>
    /// The place, with what's said to be in the object's place, the inverse of a clause saying
    /// where something is, as Russian v dome sobaka 'in house dog' and Japanese tsukue ni hon ga aru
    /// 'desk at book is' have it.
    /// </summary>
    Location,
    /// <summary>Nothing, with what's said to be in the object's place, as Spanish hay un mapa 'has a map' has it.</summary>
    None,
    /// <summary>The language's 'there', as English there, French y and Italian ci are.</summary>
    There,
    /// <summary>A dummy 'it', as French il and German es are, unsaid where pronouns are dropped.</summary>
    It,
}

/// <summary>
/// How a language says that something is, or is somewhere, as in 'there is a map in the
/// watchtower': its verb, what goes in its subject's place, whether the verb agrees with what's
/// said to be, and its word for 'there isn't', if it has one, as Turkish yok, Hebrew eyn and
/// Mandarin méiyǒu are, which Croft's negative existential cycle has languages gain and lose.
/// </summary>
/*
  what's said to be is the verb's object with 'have', which never agrees with it, and its subject
  otherwise, which goes in the object's place unless it's in the subject's own, where it's agreed
  with as any subject is
 */
public record Existential(ExistentialVerb Verb, ExistentialSubject Subject, bool Agrees, Lexeme? Negative)
{
    /// <summary>The meaning of the lexicon's verb 'have', which says that something is where the language says it so.</summary>
    public const string HaveMeaning = "have";

    /// <summary>The meaning whose honorific and humble words say that someone honored, or the humble speaker, is somewhere.</summary>
    public const string Meaning = "exist";

    /// <summary>Whether what's said to be is the verb's object, as it is of 'have'.</summary>
    public bool PivotIsObject => Verb.Value is HaveExistential;

    /// <summary>Which verb it is, as a spec names it.</summary>
    public ExistentialVerbKind Kind => Verb switch
    {
        LocationalExistential => ExistentialVerbKind.Locational,
        HaveExistential => ExistentialVerbKind.Have,
        OwnExistential => ExistentialVerbKind.Own,
    };
}
