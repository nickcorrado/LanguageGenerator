namespace LanguageGenerator;

/// <summary>
/// How long a language's roots run: how many syllables past the first a root has on average, by
/// how common its word is, as a line in the log of the word's rank, so that common words are short,
/// per Zipf's law of abbreviation. Commonest is where the line starts, at the commonest word, before
/// it's held to at least none, and PerDecade how much it rises for each tenfold drop in commonness.
/// </summary>
public record RootLength(double Commonest, double PerDecade)
{
    /// <summary>The most syllables past the first a root has on average, however rare its word.</summary>
    public const double Most = 3;

    /// <summary>The average syllables past the first of a root whose word has this rank, the commonest being 1.</summary>
    public double ExtraSyllables(int rank) => Math.Clamp(Commonest + PerDecade * Math.Log10(rank), 0, Most);
}
