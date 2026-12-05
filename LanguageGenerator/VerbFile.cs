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
/// What a verb's meaning is, as far as its grammar cares, as a verb file says: whether it's one of
/// feeling, and which kind, which most verbs aren't.
/// </summary>
public record VerbClass(Experience? Experience);

/// <summary>
/// A list of what verbs mean, as far as their grammar cares, one verb to a line with its tag, if it
/// has one, as in "like EMO" or "walk": the format between the front end and the generator, beside
/// <see cref="NounFile"/>.
/// </summary>
/*
  it says what a verb means, not what any language does with it: Spanish says gustar 'please' with
  who likes it in the dative and amar 'love' with who loves as the subject, and each language draws
  its own. A verb with no tag is listed too, as the noun file lists things, so the glosser knows
  it's asked about it. Lines starting with # are comments
 */
public static class VerbFile
{
    private static readonly Dictionary<string, Experience> Tags = new()
    {
        ["EMO"] = Experience.Emotion,
        ["DESID"] = Experience.Desire,
        ["COG"] = Experience.Cognition,
        ["PERC"] = Experience.Perception,
    };

    public static IReadOnlyCollection<string> TagNames => Tags.Keys;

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
            if (parts is not ([_] or [_, _]))
            {
                throw new ClauseFormatException($"'{line}' should be a verb and its tag, if it has one, as in like EMO or walk.", number);
            }
            Experience? experience = null;
            if (parts is [_, var tag])
            {
                experience = Tags.TryGetValue(tag, out var tagged)
                    ? tagged
                    : throw new ClauseFormatException($"'{tag}' isn't a tag. The tags are {string.Join(", ", TagNames)}.", number);
            }
            //as in a clause file, case doesn't matter
            var verb = parts[0].ToLowerInvariant();
            var meaning = new VerbClass(experience);
            if (verbs.TryGetValue(verb, out var earlier) && earlier != meaning)
            {
                throw new ClauseFormatException($"'{verb}' is listed as both {Tag(earlier)} and {Tag(meaning)}.", number);
            }
            verbs[verb] = meaning;
        }
        return verbs;
    }

    //alphabetical, so a file changes only where its verbs do
    public static string Write(IReadOnlyDictionary<string, VerbClass> verbs) =>
        string.Concat(verbs.OrderBy(v => v.Key, StringComparer.Ordinal).Select(v => v.Value.Experience is null ? $"{v.Key}\n" : $"{v.Key} {Tag(v.Value)}\n"));

    private static string Tag(VerbClass meaning) => meaning.Experience is { } experience ? Tags.First(t => t.Value == experience).Key : "no tag";
}
