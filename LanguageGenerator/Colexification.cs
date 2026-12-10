namespace LanguageGenerator;

/// <summary>
/// Which concepts a language says with one word, as 'hand' and 'arm' are one word in Russian: each
/// group of two or more, the rest each said with a word of its own.
/// </summary>
public sealed class Colexification
{
    private readonly Dictionary<Concept, IReadOnlyList<Concept>> groupOf;

    public Colexification(IReadOnlyList<IReadOnlyList<Concept>> groups)
    {
        Groups = groups;
        groupOf = groups.SelectMany(g => g.Select(c => (c, g))).ToDictionary(p => p.c, p => p.g);
    }

    public static Colexification None { get; } = new([]);

    /// <summary>The groups of two or more concepts the language says with one word.</summary>
    public IReadOnlyList<IReadOnlyList<Concept>> Groups { get; }

    /// <summary>The concepts said with the same word as this one, itself among them.</summary>
    public IReadOnlyList<Concept> With(Concept concept) => groupOf.GetValueOrDefault(concept) ?? [concept];
}
