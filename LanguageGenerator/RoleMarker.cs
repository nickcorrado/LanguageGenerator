namespace LanguageGenerator;

/// <summary>
/// A word before or after a noun phrase saying its role, glossed by its English meaning.
/// </summary>
public record Adposition(Lexeme Lexeme, AdpositionType Type)
{
    public string Gloss => Lexeme.Root.Meaning;

    public override string ToString() => $"{Type} '{Gloss}'";
}

/// <summary>
/// How a language marks one role: the case its noun takes, and the adposition beside it, if it has
/// one. An adposition governs the case beside it, as German mit takes the dative, and a role with
/// neither is recovered from word order, as English's core arguments are, or from context.
/// </summary>
//a null case is the plain one a noun is cited in
public record RoleMarker(Case? Case, Adposition? Adposition)
{
    public override string ToString() => (Case, Adposition) switch
    {
        (null, null) => "unmarked",
        ({ } c, null) => c.Gloss,
        (null, { } a) => a.ToString(),
        ({ } c, { } a) => $"{a} + {c.Gloss}",
    };
}
