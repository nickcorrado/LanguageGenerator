namespace LanguageGenerator;

/// <summary>
/// A list of what nouns name, one noun to a line, as in "crow ANIM", of how names are said, as in
/// "Marta F /ˈmɑɹtə/", and of what nouns are made from, as in "hunter HUM hunt-AGT" and
/// "watchtower THING watch.V+tower": the format between the front end and the generator, like
/// <see cref="ClauseFile"/>.
/// </summary>
/*
  it says what a noun means, not what gender it has: a clause file can be translated into any
  language, and each language decides what to make of this, if anything. It's a list of its own
  because a noun's meaning belongs to the word, not to any one sentence, and several texts can share
  one. Tags say what the word itself entails, so 'mother' is F but 'hunter' is HUM, even of a woman.
  A name, written with a capital as a clause file writes it, takes its pronunciation too, which
  each language says with its own sounds. A noun made from a verb takes the verb and its derivation,
  and a compound its two words, which each language says its own way, if it has one. Lines starting
  with # are comments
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

    //the parts of speech a compound's modifier can be besides a noun, by their tags
    private static readonly Dictionary<string, PartOfSpeech> MemberTags = new()
    {
        ["V"] = PartOfSpeech.Verb,
        ["ADJ"] = PartOfSpeech.Adjective,
    };

    public static NounList Parse(string text)
    {
        var classes = new Dictionary<string, SemanticClass>();
        var pronunciations = new Dictionary<string, Pronunciation>();
        var formations = new Dictionary<string, Formation>();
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
                throw new ClauseFormatException($"'{line}' should be a noun and a tag, as in crow ANIM, and what it's made from, if anything, as in hunter HUM hunt-AGT or watchtower THING watch.V+tower.", number);
            }
            if (!Tags.TryGetValue(parts[1], out var meaning))
            {
                throw new ClauseFormatException($"'{parts[1]}' isn't a tag. The tags are {string.Join(", ", TagNames)}.", number);
            }
            //as in a clause file, case doesn't matter in a noun, but a capital makes a name
            var noun = named ? TokenParser.CheckName(parts[0], number) : TokenParser.CheckMeaning(parts[0].ToLowerInvariant(), PartOfSpeech.Noun, number);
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
                Formation formation = madeFrom.Contains('+') ? ParseCompounded(madeFrom, number) : ParseDerived(madeFrom, number);
                if (formations.TryGetValue(noun, out var before) && !before.Equals(formation))
                {
                    throw new ClauseFormatException($"'{noun}' is made both from {before.Written} and from {formation.Written}.", number);
                }
                formations[noun] = formation;
            }
        }
        return new(classes, pronunciations, formations);
    }

    //a compound's two words, as in watch.V+tower: a modifier, tagged if it isn't a noun, and the noun it modifies
    private static Compounded ParseCompounded(string text, int number)
    {
        if (text.Split('+') is not [var modifier, var head] || modifier.Length == 0 || head.Length == 0)
        {
            throw new ClauseFormatException($"'{text}' should be a compound's two words joined with +, as in watch.V+tower.", number);
        }
        if (head.Contains('.'))
        {
            throw new ClauseFormatException($"'{head}' is a compound's head, which is a noun, so it takes no tag.", number);
        }
        var dot = modifier.IndexOf('.');
        var compoundHead = TokenParser.CheckMeaning(head.ToLowerInvariant(), PartOfSpeech.Noun, number);
        if (dot < 0)
        {
            return new(new(TokenParser.CheckMeaning(modifier.ToLowerInvariant(), PartOfSpeech.Noun, number), PartOfSpeech.Noun), compoundHead);
        }
        if (!MemberTags.TryGetValue(modifier[(dot + 1)..], out var partOfSpeech))
        {
            throw new ClauseFormatException($"'{modifier[(dot + 1)..]}' isn't a part of speech a compound's modifier can be. The tags are {string.Join(", ", MemberTags.Keys)}, and a noun takes none.", number);
        }
        return new(new(TokenParser.CheckMeaning(modifier[..dot].ToLowerInvariant(), partOfSpeech, number), partOfSpeech), compoundHead);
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
        return new(TokenParser.CheckMeaning(text[..hyphen].ToLowerInvariant(), PartOfSpeech.Verb, number), derivation);
    }

    //alphabetical, so a file changes only where its nouns do
    public static string Write(NounList nouns) =>
        string.Concat(nouns.Classes.OrderBy(n => n.Key, StringComparer.Ordinal).Select(n =>
            $"{n.Key} {Tags.First(t => t.Value == n.Value).Key}{Rest(nouns, n.Key)}\n"));

    //what follows a noun's tag: a name's pronunciation, or what a noun is made from
    private static string Rest(NounList nouns, string noun) =>
        nouns.Pronunciations.TryGetValue(noun, out var said) ? $" {said}"
        : nouns.Formations.TryGetValue(noun, out var formation) ? $" {formation.Written}"
        : "";
}

/// <summary>
/// What a noun file says: what each noun names, how each name is said, and what each noun made
/// from other words is made from.
/// </summary>
public record NounList(IReadOnlyDictionary<string, SemanticClass> Classes, IReadOnlyDictionary<string, Pronunciation> Pronunciations,
    IReadOnlyDictionary<string, Formation> Formations)
{
    public static NounList None { get; } = new(new Dictionary<string, SemanticClass>(), new Dictionary<string, Pronunciation>(), new Dictionary<string, Formation>());
}

/// <summary>
/// What a noun is made from, as its meaning has it: a verb with a derivation, as 'hunter' is, or a
/// compound's two words, as 'watchtower' is. Each language says it its own way.
/// </summary>
public union Formation(Derived, Compounded)
{
    /// <summary>How a noun file writes it: hunt-AGT, watch.V+tower.</summary>
    public string Written => this switch
    {
        Derived d => $"{d.Base}-{d.Derivation.Gloss}",
        Compounded c => $"{c.Modifier.Written}+{c.Head}",
    };
}

/// <summary>A noun made from a verb, as 'hunter' is made from 'hunt' as its agent, written hunt-AGT.</summary>
public record Derived(string Base, Derivation Derivation);

/// <summary>
/// A compound: a noun, its head, with a word that modifies it, in English order, as 'watchtower' is
/// a tower for watching, written watch.V+tower.
/// </summary>
public record Compounded(Member Modifier, string Head);

/// <summary>A compound's modifier: a noun, a verb, written watch.V, or an adjective, written black.ADJ.</summary>
public record Member(string Meaning, PartOfSpeech PartOfSpeech)
{
    public string Written => PartOfSpeech switch
    {
        PartOfSpeech.Noun => Meaning,
        PartOfSpeech.Verb => $"{Meaning}.V",
        PartOfSpeech.Adjective => $"{Meaning}.ADJ",
        _ => throw new InvalidOperationException($"A compound's modifier can't be a {PartOfSpeech}."),
    };
}
