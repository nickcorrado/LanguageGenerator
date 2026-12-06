namespace LanguageGenerator;

/// <summary>
/// How common each English word is, as a rank among the commonest lemmas, from a table bundled
/// with the generator: Data/frequencies.tsv, whose NOTICE.md says where it came from.
/// </summary>
/*
  meanings are English words, so a meaning's rank is its word's. It's fixed data, so a root that
  depends on its rank still depends only on the language and the meaning
 */
public sealed class WordFrequencies
{
    public static WordFrequencies English { get; } = Load();

    private readonly Dictionary<(string Lemma, PartOfSpeech PartOfSpeech), int> ranks = [];
    //a lemma's best rank as any part of speech, for a meaning the table counts only as another
    private readonly Dictionary<string, int> anyRanks = [];
    //the median rank of the table's lemmas of each length in letters, for a meaning it lacks
    private readonly SortedDictionary<int, int> lengthRanks = [];

    private WordFrequencies(IEnumerable<(string Lemma, PartOfSpeech PartOfSpeech)> commonestFirst)
    {
        var commonest = new List<(string, PartOfSpeech)>();
        foreach (var (lemma, partOfSpeech) in commonestFirst)
        {
            commonest.Add((lemma, partOfSpeech));
            var rank = commonest.Count;
            ranks.TryAdd((lemma, partOfSpeech), rank);
            anyRanks.TryAdd(lemma, rank);
        }
        Commonest = commonest;
        foreach (var length in ranks.GroupBy(r => Letters(r.Key.Lemma)))
        {
            var sorted = length.Select(r => r.Value).Order().ToList();
            lengthRanks[length.Key] = sorted[sorted.Count / 2];
        }
    }

    /// <summary>The table's lemmas, the commonest first, so the first has rank 1.</summary>
    public IReadOnlyList<(string Lemma, PartOfSpeech PartOfSpeech)> Commonest { get; }

    /// <summary>
    /// How common a meaning is, from 1 for the commonest: its word's rank as this part of speech,
    /// or as any other, or failing both, the median rank of words as long as it, since English
    /// words are shorter the commoner they are.
    /// </summary>
    /*
      a meaning with a gloss on it, as an honorific verb's sleep.HON is, takes its plain meaning's
      rank, and one of more than one word, as each.other, is ranked by its length
     */
    public int RankOf(string meaning, PartOfSpeech partOfSpeech)
    {
        var words = meaning.Split('.');
        var plain = string.Join(' ', words.Reverse().SkipWhile(IsGloss).Reverse());
        if (ranks.TryGetValue((plain, partOfSpeech), out var rank) || anyRanks.TryGetValue(plain, out rank))
        {
            return rank;
        }
        var letters = Letters(plain);
        //the nearest length the table has, the shorter of two as near
        return lengthRanks.MinBy(l => (Math.Abs(l.Key - letters), l.Key)).Value;
    }

    //a grammatical gloss, as HON is, is in capitals, where a meaning's words aren't
    private static bool IsGloss(string word) => word.Length > 0 && word.All(c => !char.IsLetter(c) || char.IsUpper(c));

    private static int Letters(string word) => word.Count(char.IsLetter);

    private static PartOfSpeech PartOf(string name) => name switch
    {
        "noun" => PartOfSpeech.Noun,
        "verb" => PartOfSpeech.Verb,
        "adjective" => PartOfSpeech.Adjective,
        "adverb" => PartOfSpeech.Adverb,
        _ => throw new InvalidOperationException($"frequencies.tsv has {name}, which isn't a part of speech it counts."),
    };

    //a line is a lemma, its part of speech and its count, separated by tabs, the commonest first
    private static WordFrequencies Load()
    {
        using var stream = typeof(WordFrequencies).Assembly.GetManifestResourceStream("frequencies.tsv")
            ?? throw new InvalidOperationException("frequencies.tsv isn't embedded.");
        using var reader = new StreamReader(stream);
        var lemmas = new List<(string, PartOfSpeech)>();
        while (reader.ReadLine() is { } line)
        {
            if (line.StartsWith('#'))
            {
                continue;
            }
            var fields = line.Split('\t');
            lemmas.Add((fields[0], PartOf(fields[1])));
        }
        return new(lemmas);
    }
}
