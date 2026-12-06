namespace LanguageGenerator;

/// <summary>
/// A list of what nouns name, one noun to a line, as in "crow ANIM", and of how names are said, as
/// in "Marta F /ˈmɑɹtə/": the format between the front end and the generator, like
/// <see cref="ClauseFile"/>.
/// </summary>
/*
  it says what a noun means, not what gender it has: a clause file can be translated into any
  language, and each language decides what to make of this, if anything. It's a list of its own
  because a noun's meaning belongs to the word, not to any one sentence, and several texts can share
  one. Tags say what the word itself entails, so 'mother' is F but 'hunter' is HUM, even of a woman.
  A name, written with a capital as a clause file writes it, takes its pronunciation too, which
  each language says with its own sounds. Lines starting with # are comments
 */
public static class NounFile
{
    private static readonly Dictionary<string, SemanticClass> Tags = new()
    {
        ["M"] = SemanticClass.Male,
        ["F"] = SemanticClass.Female,
        ["HUM"] = SemanticClass.Human,
        ["ANIM"] = SemanticClass.Animal,
        ["THING"] = SemanticClass.Thing,
    };

    public static IReadOnlyCollection<string> TagNames => Tags.Keys;

    public static NounList Parse(string text)
    {
        var classes = new Dictionary<string, SemanticClass>();
        var pronunciations = new Dictionary<string, Pronunciation>();
        var lines = text.ReplaceLineEndings("\n").Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            var number = i + 1;
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            var parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            var named = parts.Length > 0 && Name.LooksLike(parts[0]);
            if (named && parts is not [_, _, _])
            {
                throw new ClauseFormatException($"'{line}' should be a name, a tag and how the name is said, in IPA between slashes, as in Marta F /ˈmɑɹtə/.", number);
            }
            if (!named && parts is not [_, _])
            {
                throw new ClauseFormatException(parts is [_, _, _]
                    ? $"'{line}' has a pronunciation, which only a name takes, written with a capital, as in Marta F /ˈmɑɹtə/."
                    : $"'{line}' should be a noun and a tag, as in crow ANIM.", number);
            }
            if (!Tags.TryGetValue(parts[1], out var meaning))
            {
                throw new ClauseFormatException($"'{parts[1]}' isn't a tag. The tags are {string.Join(", ", TagNames)}.", number);
            }
            //as in a clause file, case doesn't matter in a noun, but a capital makes a name
            var noun = named ? parts[0] : parts[0].ToLowerInvariant();
            if (classes.TryGetValue(noun, out var earlier) && earlier != meaning)
            {
                throw new ClauseFormatException($"'{noun}' is listed as both {earlier} and {meaning}.", number);
            }
            classes[noun] = meaning;
            if (named)
            {
                var said = Pronunciation.Parse(parts[2], number);
                if (pronunciations.TryGetValue(noun, out var before) && before != said)
                {
                    throw new ClauseFormatException($"'{noun}' is said both as {before} and as {said}.", number);
                }
                pronunciations[noun] = said;
            }
        }
        return new(classes, pronunciations);
    }

    //alphabetical, so a file changes only where its nouns do
    public static string Write(NounList nouns) =>
        string.Concat(nouns.Classes.OrderBy(n => n.Key, StringComparer.Ordinal).Select(n =>
            $"{n.Key} {Tags.First(t => t.Value == n.Value).Key}{(nouns.Pronunciations.TryGetValue(n.Key, out var said) ? $" {said}" : "")}\n"));
}

/// <summary>What a noun file says: what each noun names, and how each name is said.</summary>
public record NounList(IReadOnlyDictionary<string, SemanticClass> Classes, IReadOnlyDictionary<string, Pronunciation> Pronunciations)
{
    public static NounList None { get; } = new(new Dictionary<string, SemanticClass>(), new Dictionary<string, Pronunciation>());
}
