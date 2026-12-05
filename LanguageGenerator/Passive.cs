namespace LanguageGenerator;

/// <summary>
/// A language's passive: a marker on the verb, an affix next to its root, as Turkish -il in
/// gör-ül-dü 'was seen', or in an isolating language a word beside it.
/// </summary>
//WALS 107A counts passives without telling them apart by form, and the generator has no
//participles, so an English-style passive with be and a participle is made this way too
public record Passive(Exponent Exponent);

/// <summary>
/// What's done to a clause's subject, as in 'each light is carried by a small figure', with who
/// does it, if anyone says. Active is the predicate it's the passive of, with
/// <see cref="Promoted"/> where the subject was in it, as 'the dogs were fed' is a passive of
/// causing the dogs to eat, its causee promoted.
/// </summary>
public record Done(Voiced Active, Argument? Agent);

/// <summary>What a passive can be of: a verb, or causing something, as 'the wolf was killed' is a passive of causing it to die.</summary>
public union Voiced(Doing, Causing)
{
    /// <summary>What it says, as a predicate.</summary>
    public Predicate AsPredicate => this switch
    {
        Doing doing => doing,
        Causing causing => causing,
    };

    /// <summary>It with each of its fillers what this makes of it.</summary>
    public Voiced Refilled(Func<Argument, Argument> fill) => this switch
    {
        Doing doing => doing with { Object = doing.Object is { } o ? fill(o) : (Argument?)null },
        Causing causing => causing with { Caused = causing.Caused.Refilled(fill) },
    };
}

/// <summary>
/// Where a passive's subject was in what it's the passive of, as a relative clause's <see cref="Gap"/>
/// marks where its noun was: the object in 'the light is carried', and in 'the dogs were fed' the
/// causee. A passive has one, and nothing else does.
/// </summary>
public record Promoted;
