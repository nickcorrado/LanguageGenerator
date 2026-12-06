namespace LanguageGenerator;

/// <summary>
/// How a language says a noun for one who does what a verb says, as 'hunter' is one who hunts:
/// with an affix on the verb, glossed AGT, or with a root of its own for each.
/// </summary>
public enum AgentNounForm
{
    Affix,
    Root,
}

/// <summary>
/// How a language makes agent nouns: its affix, as Latin -tor and Turkish -(y)IcI are, which goes
/// on the verb's stem, or null where it has none, so each agent noun is a root of its own.
/// </summary>
public record AgentNouns(Bound? Affix)
{
    public AgentNounForm Form => Affix is null ? AgentNounForm.Root : AgentNounForm.Affix;
}
