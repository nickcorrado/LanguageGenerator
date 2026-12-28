namespace LanguageGenerator;

/// <summary>
/// Who feels or perceives what a verb says, as Bossong and Haspelmath sort experiencers: emotion, as
/// 'like' and 'fear'; wanting and needing; knowing and thinking; and perceiving, as 'see' and 'hear'.
/// </summary>
//in the order of how often Haspelmath finds European languages mark the experiencer as other than a subject
public enum Experience
{
    Emotion,
    Desire,
    Cognition,
    Perception,
}

/// <summary>
/// Where a verb whose caused and uncaused senses pair, as 'the key turns' and 'she turns the key'
/// do, sits on Haspelmath's scale of how likely its change is to happen on its own: high, as
/// 'boil', 'freeze' and 'dry', which languages most often cause with a causative; middling, as
/// 'turn', 'roll' and 'change'; or low, as 'break', 'open' and 'split', which they most often make
/// uncaused with an anticausative.
/// </summary>
public enum Spontaneity
{
    High,
    Mid,
    Low,
}

/// <summary>
/// What a verb's meaning is, as far as its grammar cares, as a verb file says: whether it's one of
/// feeling, and which kind, whether its caused and uncaused senses pair, and where on Haspelmath's
/// scale, and whether it's an act on one's own body, as 'wash', 'dress' and 'sit down' are, which
/// Kemmer finds languages say reflexively with their middle, as Russian my-t'-sja 'wash oneself'
/// does, where they say other reflexives with a word, as videt' sebja 'see oneself' is. Most verbs
/// are none of these.
/// </summary>
public record VerbClass(Experience? Experience, Spontaneity? Spontaneity, bool Bodily);

/// <summary>
/// A list of what verbs mean, as far as their grammar cares, one verb to a line with its tags, if it
/// has any, as in "like EMO", "turn ALT.MID" or "walk": the format between the front end and the
/// generator, beside <see cref="NounFile"/>.
/// </summary>
/*
  it says what a verb means, not what any language does with it: Spanish says gustar 'please' with
  who likes it in the dative and amar 'love' with who loves as the subject, and each language draws
  its own. A verb with no tag is listed too, as the noun file lists things, so the glosser knows
  it's asked about it. A verb has at most one tag of each kind. Lines starting with # are comments
 */
public static class VerbFile
{
    private static readonly Dictionary<string, Experience> Experiences = new()
    {
        ["EMO"] = Experience.Emotion,
        ["DESID"] = Experience.Desire,
        ["COG"] = Experience.Cognition,
        ["PERC"] = Experience.Perception,
    };

    private static readonly Dictionary<string, Spontaneity> Bands = new()
    {
        ["ALT.HIGH"] = Spontaneity.High,
        ["ALT.MID"] = Spontaneity.Mid,
        ["ALT.LOW"] = Spontaneity.Low,
    };

    private const string Body = "BODY";

    public static IReadOnlyCollection<string> TagNames => [.. Experiences.Keys, .. Bands.Keys, Body];

    public static Dictionary<string, VerbClass> Parse(string text)
    {
        var verbs = new Dictionary<string, VerbClass>();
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
            Experience? experience = null;
            Spontaneity? spontaneity = null;
            var bodily = false;
            foreach (var tag in parts.Skip(1))
            {
                if (Experiences.TryGetValue(tag, out var felt))
                {
                    experience = experience is null ? felt : throw TwoOfAKind(line, "kinds of feeling", number);
                }
                else if (Bands.TryGetValue(tag, out var band))
                {
                    spontaneity = spontaneity is null ? band : throw TwoOfAKind(line, "places on Haspelmath's scale", number);
                }
                else if (tag == Body)
                {
                    bodily = !bodily ? true : throw new ClauseFormatException($"'{line}' gives BODY twice.", number);
                }
                else
                {
                    throw new ClauseFormatException($"'{tag}' isn't a tag. The tags are {string.Join(", ", TagNames)}.", number);
                }
            }
            //as in a clause file, case doesn't matter
            var verb = TokenParser.CheckMeaning(parts[0].ToLowerInvariant(), PartOfSpeech.Verb, number);
            var meaning = new VerbClass(experience, spontaneity, bodily);
            if (verbs.TryGetValue(verb, out var earlier) && earlier != meaning)
            {
                throw new ClauseFormatException($"'{verb}' is listed as both {Tags(earlier)} and {Tags(meaning)}.", number);
            }
            verbs[verb] = meaning;
        }
        return verbs;
    }

    private static ClauseFormatException TwoOfAKind(string line, string kind, int number) =>
        new($"'{line}' gives two {kind}. A verb has at most one tag of each kind, as in learn COG ALT.HIGH.", number);

    //alphabetical, so a file changes only where its verbs do
    public static string Write(IReadOnlyDictionary<string, VerbClass> verbs) =>
        string.Concat(verbs.OrderBy(v => v.Key, StringComparer.Ordinal).Select(v => TagsOf(v.Value) is [] ? $"{v.Key}\n" : $"{v.Key} {Tags(v.Value)}\n"));

    private static IReadOnlyList<string> TagsOf(VerbClass meaning) =>
    [
        .. meaning.Experience is { } experience ? [Experiences.First(t => t.Value == experience).Key] : Array.Empty<string>(),
        .. meaning.Spontaneity is { } band ? [Bands.First(t => t.Value == band).Key] : Array.Empty<string>(),
        .. meaning.Bodily ? [Body] : Array.Empty<string>(),
    ];

    private static string Tags(VerbClass meaning) => TagsOf(meaning) is [] ? "no tag" : string.Join(" ", TagsOf(meaning));
}
