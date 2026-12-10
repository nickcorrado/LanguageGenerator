namespace LanguageGenerator;

/// <summary>
/// How a language says a compound, as 'watchtower' is a tower for watching: one word, with the
/// modifier before its head, as English watch-tower and Mandarin huǒ-chē 'fire-vehicle' put it, or
/// after, as Indonesian kamar tidur 'room sleep' does; a phrase, as French tour de guet 'tower of
/// watch' is; or a root of its own for each.
/// </summary>
public enum CompoundForm
{
    ModifierHead,
    HeadModifier,
    Phrase,
    Root,
}

/// <summary>How a language says a compound: as one word, as a phrase, or as a root of its own for each.</summary>
public union Compounds(Compounds.Words, Compounds.Phrases, Compounds.OwnRoots)
{
    public CompoundForm Form => this switch
    {
        Words { ModifierFirst: true } => CompoundForm.ModifierHead,
        Words => CompoundForm.HeadModifier,
        Phrases => CompoundForm.Phrase,
        OwnRoots => CompoundForm.Root,
    };

    /// <summary>
    /// Compounds as one word of two roots: the modifier on one side of its head, and between them a
    /// linker, if the language has one, as German -s- is in Liebe-s-brief 'love letter'.
    /// </summary>
    public record Words(bool ModifierFirst, Affix? Linker)
    {
        /// <summary>The compound's stem: the head's, with the modifier on its side and the linker between.</summary>
        public Stem Join(Root modifier, Stem head)
        {
            IReadOnlyList<Morpheme> linked = Linker is { } linker ? [linker] : [];
            return new(ModifierFirst ? [new Modifier(modifier), .. linked, .. head.Morphemes] : [.. head.Morphemes, .. linked, new Modifier(modifier)]);
        }
    }

    /// <summary>
    /// Compounds as phrases: the head with its modifier said as a possessor, as French tour de guet
    /// 'tower of watch' and Turkish göz doktor-u 'eye doctor-3SG.POSS' are. A modifier that isn't a
    /// noun can't be a possessor, so such a compound is a root of its own.
    /// </summary>
    public record Phrases;

    /// <summary>Compounds as roots of their own, each coined from its meaning as any word is.</summary>
    public record OwnRoots;
}

