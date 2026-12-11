namespace LanguageGenerator;

/// <summary>
/// How a language says a noun for one who does what a verb says, as 'hunter' is one who hunts:
/// with an affix on the verb, glossed AGT, as a compound of the verb with 'person', or with a root
/// of its own for each.
/// </summary>
public enum AgentNounForm
{
    Affix,
    Compound,
    Root,
}

/// <summary>
/// How a language makes agent nouns: with an affix on the verb, as a compound of the verb with
/// 'person', or not at all, so each is a root of its own.
/// </summary>
public union AgentNouns(AgentNouns.Affix, AgentNouns.Compound, AgentNouns.Own)
{
    public AgentNounForm Form => this switch
    {
        Affix => AgentNounForm.Affix,
        Compound => AgentNounForm.Compound,
        Own => AgentNounForm.Root,
    };

    /// <summary>
    /// An affix on one of the verb's stems, as Turkish -(y)IcI is on its plain stem and Latin -tor on
    /// the stem of its perfect participle, scrīp-tor 'writer' beside scrīp-tus 'written'.
    /// </summary>
    public record Affix(Bound Marker, StemSlot Base);

    /// <summary>
    /// A compound of the verb with the word for 'person', built as the language builds compounds, as
    /// Mandarin liè-rén 'hunt-person' is. It needs compounds that are words, since a verb can't be a
    /// possessor.
    /// </summary>
    public record Compound;

    /// <summary>A root of its own for each, coined from its meaning as any word is.</summary>
    public record Own;
}

