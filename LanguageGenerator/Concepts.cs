using System.Globalization;
using System.Text.RegularExpressions;

namespace LanguageGenerator;

/// <summary>
/// A concept CLICS counts colexifications of, a Concepticon concept set, as KNOW (SOMETHING) is: the
/// meanings a language joins or keeps apart are these.
/// </summary>
public sealed partial record Concept(int Id, string Gloss, PartOfSpeech PartOfSpeech)
{
    /*
      its name in a clause file: the gloss in lowercase, with what tells it from others in
      parentheses, as Concepticon writes it, and hyphens for spaces and commas, as day(not-night),
      tree-stump and dwell(live-reside) are, so it's one word
     */
    public string Name { get; } = Named(Gloss);

    /// <summary>The word or words it's said with, without what tells it from others: day for DAY (NOT NIGHT).</summary>
    public string Head { get; } = Named(HeadOf(Gloss));

    /// <summary>Whether its gloss has something in parentheses telling it from others, as DAY (NOT NIGHT) has.</summary>
    public bool Marked => Gloss.Contains('(');

    /*
      how a root with this meaning is glossed: its head, as Glossed writes it. A sentence says which
      of a word's senses it means, so the gloss leaves that out, as day is for both of day's
     */
    public string RootGloss => Glossed(Head);

    /*
      a word as a root's gloss: with periods between its parts, as the Leipzig rules join a gloss of
      more than one word, as in tree.stump, since a hyphen there would divide the root into morphemes
     */
    internal static string Glossed(string word) => word.Replace('-', '.');

    private static string HeadOf(string gloss) => gloss.Split(" (")[0];

    private static string Named(string gloss) => Separators().Replace(gloss.ToLowerInvariant().Replace(" (", "("), "-");

    [GeneratedRegex(",? +")]
    private static partial Regex Separators();
}

/// <summary>A meaning CLICS doesn't count, as most of a text's are, which is its English word's.</summary>
public record EnglishWord(string Name);

/// <summary>What a word in a text means: a concept colexification knows, or an English word.</summary>
public union Meaning(Concept, EnglishWord)
{
    public string Name => this switch
    {
        Concept c => c.Name,
        EnglishWord w => w.Name,
    };

    /// <summary>How a root with this meaning is glossed.</summary>
    public string RootGloss => this switch
    {
        Concept c => c.RootGloss,
        EnglishWord w => Concept.Glossed(w.Name),
    };
}

/// <summary>
/// The concepts CLICS counts colexifications of that are nouns, verbs or adjectives, and how often
/// languages colexify each pair of them, from tables bundled with the generator: Data/concepts.tsv
/// and Data/colexifications.tsv, whose NOTICE.md says where they came from.
/// </summary>
public sealed class Concepts
{
    /*
      Concepticon tells some verbs' halves apart by whether they take an object, or one that's the
      subject, as BOIL (SOMETHING) is beside BOIL (OF LIQUID) and WASH (ONESELF) beside WASH, where a
      clause says one verb, with CAUS or REFL, and its language says that as its causative
      alternation or its reflexive has it. So the halves a clause doesn't name are left out, with
      their pairs
     */
    private static readonly HashSet<string> TransitivityHalves =
        ["BEND (SOMETHING)", "BOIL (SOMETHING)", "BREAK (CLEAVE)", "HIDE (ONESELF)", "MOVE (ONESELF)", "WAKE UP (SOMEONE)", "WASH (ONESELF)"];

    //after what Load reads, which is set first
    public static Concepts Clics { get; } = Load();

    //every concept, by its gloss
    private readonly Dictionary<string, Concept> byGloss;
    //the concepts said with each word as each part of speech
    private readonly ILookup<(string Head, PartOfSpeech PartOfSpeech), Concept> byHead;
    private readonly HashSet<(Concept, Concept)> pairs;

    private Concepts(IReadOnlyList<Concept> concepts, IReadOnlyList<Colexified> colexified)
    {
        byGloss = concepts.ToDictionary(c => c.Gloss);
        byHead = concepts.ToLookup(c => (c.Head, c.PartOfSpeech));
        Colexified = colexified;
        pairs = [.. colexified.SelectMany(c => new[] { (c.A, c.B), (c.B, c.A) })];
    }

    /// <summary>Each pair of concepts of one part of speech enough families colexify, the most often colexified first.</summary>
    public IReadOnlyList<Colexified> Colexified { get; }

    public Concept this[string gloss] => byGloss[gloss];

    /// <summary>Whether CLICS counts these two as colexified, by languages of enough families.</summary>
    public bool Paired(Concept a, Concept b) => pairs.Contains((a, b));

    /// <summary>The words with more than one concept as some part of speech, and those concepts.</summary>
    public IEnumerable<IGrouping<(string Head, PartOfSpeech PartOfSpeech), Concept>> Senses => byHead.Where(h => h.Count() > 1);

    /// <summary>
    /// What a word means as this part of speech, by its name in a clause file: the concept with that
    /// name, the one said with that word that's marked by nothing, as hair is beside hair(head), or
    /// the only one said with it, as a noun's smoke is SMOKE (EXHAUST), or failing those, the English
    /// word. A sense that isn't one, or a word with senses and none marked by nothing, as day is, is
    /// an error, since what's meant can't be told.
    /// </summary>
    public Meaning MeaningOf(string name, PartOfSpeech partOfSpeech)
    {
        var head = name.Split('(')[0];
        var senses = byHead[(head, partOfSpeech)].ToList();
        if (name.Contains('('))
        {
            return senses.FirstOrDefault(c => c.Name == name) is { } concept ? concept
                : throw new FormatException(senses.Count <= 1
                    ? $"'{name}' isn't a sense of a word: {head} as {Named(partOfSpeech)} has none to tell apart, so it's just {head}."
                    : $"'{name}' isn't a sense of {head}: as {Named(partOfSpeech)} it's {Listed(senses)}.");
        }
        return senses switch
        {
            [] => new EnglishWord(name),
            [var only] => only,
            _ when senses.SingleOrDefault(c => !c.Marked) is { } plain => plain,
            _ => throw new FormatException($"'{name}' as {Named(partOfSpeech)} could be {Listed(senses)}: write the one meant."),
        };
    }

    private static string Listed(IEnumerable<Concept> senses) => string.Join(" or ", senses.Select(c => c.Name).Order(StringComparer.Ordinal));

    //a part of speech with its article, as an adjective
    private static string Named(PartOfSpeech partOfSpeech) => partOfSpeech.ToString().ToLowerInvariant() is var name && "aeiou".Contains(name[0]) ? $"an {name}" : $"a {name}";

    private static PartOfSpeech PartOf(string name) => name switch
    {
        "noun" => PartOfSpeech.Noun,
        "verb" => PartOfSpeech.Verb,
        "adjective" => PartOfSpeech.Adjective,
        _ => throw new InvalidOperationException($"concepts.tsv has {name}, which isn't a part of speech it lists."),
    };

    private static IEnumerable<string[]> Lines(string resource)
    {
        using var stream = typeof(Concepts).Assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException($"{resource} isn't embedded.");
        using var reader = new StreamReader(stream);
        while (reader.ReadLine() is { } line)
        {
            if (!line.StartsWith('#'))
            {
                yield return line.Split('\t');
            }
        }
    }

    /*
      a line of concepts.tsv is a concept's Concepticon ID, gloss and part of speech, and one of
      colexifications.tsv two glosses, how often they're colexified and over how many families,
      separated by tabs
     */
    private static Concepts Load()
    {
        var concepts = Lines("concepts.tsv").Where(f => !TransitivityHalves.Contains(f[1]))
            .Select(f => new Concept(int.Parse(f[0], CultureInfo.InvariantCulture), f[1], PartOf(f[2]))).ToList();
        var byGloss = concepts.ToDictionary(c => c.Gloss);
        var colexified = Lines("colexifications.tsv").Where(f => byGloss.ContainsKey(f[0]) && byGloss.ContainsKey(f[1]))
            .Select(f => new Colexified(byGloss[f[0]], byGloss[f[1]], double.Parse(f[2], CultureInfo.InvariantCulture), int.Parse(f[3], CultureInfo.InvariantCulture))).ToList();
        return new(concepts, colexified);
    }
}

/// <summary>Two concepts languages say with one word, and how often: the share of each family's languages that do, averaged over the families counted.</summary>
public record Colexified(Concept A, Concept B, double Rate, int Families);
