namespace LanguageGenerator;

/// <summary>
/// A list of what nouns name, one noun to a line, as in "crow ANIM", of how names are said, as in
/// "Marta F /ˈmɑɹtə/", and of what nouns are made from, as in "hunter HUM hunt-AGT": the format
/// between the front end and the generator, like <see cref="ClauseFile"/>.
/// </summary>
/*
  it says what a noun means, not what gender it has: a clause file can be translated into any
  language, and each language decides what to make of this, if anything. It's a list of its own
  because a noun's meaning belongs to the word, not to any one sentence, and several texts can share
  one. Tags say what the word itself entails, so 'mother' is F but 'hunter' is HUM, even of a woman.
  A name, written with a capital as a clause file writes it, takes its pronunciation too, which
  each language says with its own sounds. A noun made from a verb takes the verb and its derivation,
  which each language says its own way, if it has one. Lines starting with # are comments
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

    //the derivations a noun can be made with, by their glosses
    private static readonly Dictionary<string, Derivation> Derivations = new()
    {
        [Derivation.Agent.Gloss] = Derivation.Agent,
    };

    public static NounList Parse(string text)
    {
        var classes = new Dictionary<string, SemanticClass>();
        var pronunciations = new Dictionary<string, Pronunciation>();
        var derivations = new Dictionary<string, Derived>();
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
            if (!named && parts is [_, _, var third] && third.StartsWith('/'))
            {
                throw new ClauseFormatException($"'{line}' has a pronunciation, which only a name takes, written with a capital, as in Marta F /ˈmɑɹtə/.", number);
            }
            //a third field that follows no tag is a noun of two words, which a noun file can't have
            if (!named && (parts is not ([_, _] or [_, _, _]) || parts is [_, var second, _] && !Tags.ContainsKey(second)))
            {
                throw new ClauseFormatException($"'{line}' should be a noun and a tag, as in crow ANIM, and what it's made from, if anything, as in hunter HUM hunt-AGT.", number);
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
            else if (parts is [_, _, var madeFrom])
            {
                var derived = ParseDerived(madeFrom, number);
                if (derivations.TryGetValue(noun, out var before) && before != derived)
                {
                    throw new ClauseFormatException($"'{noun}' is made both from {before} and from {derived}.", number);
                }
                derivations[noun] = derived;
            }
        }
        return new(classes, pronunciations, derivations);
    }

    //what a noun is made from, as in hunt-AGT: a verb, and the derivation's gloss after its last hyphen
    private static Derived ParseDerived(string text, int number)
    {
        var hyphen = text.LastIndexOf('-');
        if (hyphen <= 0)
        {
            throw new ClauseFormatException($"'{text}' should be a verb and a derivation, as in hunt-AGT.", number);
        }
        if (!Derivations.TryGetValue(text[(hyphen + 1)..], out var derivation))
        {
            throw new ClauseFormatException($"'{text[(hyphen + 1)..]}' isn't a derivation. The derivations are {string.Join(", ", Derivations.Keys)}.", number);
        }
        return new(text[..hyphen].ToLowerInvariant(), derivation);
    }

    //alphabetical, so a file changes only where its nouns do
    public static string Write(NounList nouns) =>
        string.Concat(nouns.Classes.OrderBy(n => n.Key, StringComparer.Ordinal).Select(n =>
            $"{n.Key} {Tags.First(t => t.Value == n.Value).Key}{Rest(nouns, n.Key)}\n"));

    //what follows a noun's tag: a name's pronunciation, or what a noun is made from
    private static string Rest(NounList nouns, string noun) =>
        nouns.Pronunciations.TryGetValue(noun, out var said) ? $" {said}"
        : nouns.Derivations.TryGetValue(noun, out var derived) ? $" {derived}"
        : "";
}

/// <summary>
/// What a noun file says: what each noun names, how each name is said, and what each noun made
/// from a verb is made from.
/// </summary>
public record NounList(IReadOnlyDictionary<string, SemanticClass> Classes, IReadOnlyDictionary<string, Pronunciation> Pronunciations,
    IReadOnlyDictionary<string, Derived> Derivations)
{
    public static NounList None { get; } = new(new Dictionary<string, SemanticClass>(), new Dictionary<string, Pronunciation>(), new Dictionary<string, Derived>());
}

/// <summary>A noun made from a verb, as 'hunter' is made from 'hunt' as its agent, written hunt-AGT.</summary>
public record Derived(string Base, Derivation Derivation)
{
    public override string ToString() => $"{Base}-{Derivation.Gloss}";
}
