namespace LanguageGenerator;

//which meanings share a word
public static partial class Generator
{
    /*
      WALS counts four of CLICS's pairs itself: 129A 'hand' and 'arm', one word in 228 of 617
      languages; 130A 'finger' and 'hand', in 72 of 593; 134A 'green' and 'blue', in 85 of the 118
      with a word for either, with or without black or yellow too; and 135A 'red' and 'yellow', in 15
      of 117. CLICS's rates for the first two, averaged over families, are within a few points of
      these, and its colour words come from wordlists rather than studies of colour naming, so WALS's
      stand for all four
     */
    private static readonly Dictionary<(string A, string B), double> WalsRates = new()
    {
        [("ARM", "HAND")] = 228 / 617.0,
        [("FINGER", "HAND")] = 72 / 593.0,
        [("BLUE", "GREEN")] = 85 / 118.0,
        [("RED", "YELLOW")] = 15 / 117.0,
    };

    /*
      meanings the grammar says with closed-class words of their own, coined apart from the lexicon:
      'be' as the copula, 'become', 'remain' and 'seem' as copula-like verbs, 'be able' as a modal,
      and 'surpass' as a comparison's 'exceed'. A lexical word joined with one would share no word
      with it, so they're left out of what's shared
     */
    private static readonly HashSet<string> ClosedClassConcepts = ["BE", "BE ABLE", "BECOME", "REMAIN", "SEEM", "SURPASS"];

    /// <summary>The pairs CLICS counts but for the grammar's own words, with WALS's rates where it counts them too, the most often colexified first.</summary>
    public static IReadOnlyList<Colexified> ColexificationRates { get; } = [.. Concepts.Clics.Colexified
        .Where(c => !ClosedClassConcepts.Contains(c.A.Gloss) && !ClosedClassConcepts.Contains(c.B.Gloss))
        .Select(c => WalsRates.TryGetValue((c.A.Gloss, c.B.Gloss), out var rate) ? c with { Rate = rate } : c)
        .OrderByDescending(c => c.Rate)];

    /*
      which concepts the language says with one word: each pair is drawn at its rate, the most often
      colexified first, and joins the two concepts' groups, unless that would put together two
      concepts no family is counted colexifying, as 'tree' with 'wood' and 'wood' with 'forest'
      would put 'tree' with 'forest'. So every two concepts in a group are a pair some languages say
      with one word
     */
    public static Colexification GenerateColexification(Random rand)
    {
        var groups = new Dictionary<Concept, List<Concept>>();
        List<Concept> GroupOf(Concept concept) => groups.GetValueOrDefault(concept) ?? [concept];
        foreach (var pair in ColexificationRates)
        {
            if (rand.NextDouble() >= pair.Rate)
            {
                continue;
            }
            var (a, b) = (GroupOf(pair.A), GroupOf(pair.B));
            if (a.Contains(pair.B) || !a.All(x => b.All(y => Concepts.Clics.Paired(x, y))))
            {
                continue;
            }
            List<Concept> joined = [.. a, .. b];
            foreach (var concept in joined)
            {
                groups[concept] = joined;
            }
        }
        return new([.. groups.Values.Distinct().Select(g => g.OrderBy(c => c.Gloss, StringComparer.Ordinal).ToList())]);
    }
}
