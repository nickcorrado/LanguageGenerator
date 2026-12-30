namespace LanguageGenerator;

//comparison
public static partial class Generator
{
    private enum ComparisonType { Locational, Exceed, Conjoined, Particle }

    // https://wals.info/feature/121A, of 167 languages: 78 locational, 33 with a verb meaning
    //'exceed', 34 conjoined and 22 with a particle
    private static readonly (ComparisonType Value, int Languages)[] ComparisonCounts =
        [(ComparisonType.Locational, 78), (ComparisonType.Exceed, 33), (ComparisonType.Conjoined, 34), (ComparisonType.Particle, 22)];

    //which place a locational standard is marked as. Stassen finds 'from', the separative, the
    //commonest by far, then 'to' and 'at', but WALS doesn't split them, so the odds are guesses
    private static readonly (Role Value, int Weight)[] LocationalRoles = [(Role.Source, 60), (Role.Goal, 20), (Role.Location, 20)];

    //a particle is a one-syllable word, like the language's adpositions, and goes on their side of
    //the standard, as English than does. The verb 'exceed' is short, as common verbs are
    public static Comparison GenerateComparison(Random rand, WordOrder wordOrder, Phonology phonology) =>
        Sampling.Categorical(rand, ComparisonCounts) switch
        {
            ComparisonType.Locational => new Comparison.Locational(Sampling.Categorical(rand, LocationalRoles)),
            ComparisonType.Particle => new Comparison.Particle(
                new Lexeme(new Stem([CoinRoot(rand, phonology, GenerateForm(rand, phonology, 0, maxSyllables: 1), "than")]), PartOfSpeech.Adposition, Irregularity.None),
                wordOrder.AdpositionalPhraseDirectionality == HeadDirectionality.Initial),
            ComparisonType.Exceed => new Comparison.Exceed(
                new Lexeme(new Stem([CoinRoot(rand, phonology, GenerateForm(rand, phonology, 0.5, maxSyllables: 2), "exceed")]), PartOfSpeech.Verb, Irregularity.None)),
            ComparisonType.Conjoined => new Comparison.Conjoined(),
            var type => throw new InvalidOperationException($"{type} isn't a comparison."),
        };

    /*
      a degree word goes before the adjective in a language whose adjective phrases are head-final,
      and after it in one whose are head-initial, which word order draws from WALS 83A and 91A
      together, so that it leans the way the language's verb and object go
     */
    private static Side DegreeWordSide(WordOrder wordOrder) => wordOrder.AdjectivePhraseDirectionality == HeadDirectionality.Final ? Side.Before : Side.After;

    /*
      WALS doesn't count how a comparative adjective is marked, so these are guesses: most languages
      say 'more' with a word of its own, as Turkish daha and Mandarin geng, and fewer with an affix,
      as English -er and Finnish -mpi do. An isolating language uses a word in place of an affix
     */
    private const double DegreeAffixChance = 0.25;

    /*
      Stassen finds a comparative adjective alongside a standard mostly among particle comparatives,
      as in English and the rest of Europe; elsewhere the adjective is usually plain, as in Turkish
      evden büyük 'big from the house'. The odds are guesses. A conjoined comparison says 'big' and
      'not big', so it never says 'bigger'
     */
    private static double DegreeWithStandardChance(Comparison comparison) => comparison switch
    {
        Comparison.Particle => 0.6,
        Comparison.Conjoined => 0,
        Comparison.Locational or Comparison.Exceed => 0.15,
    };

    public static DegreeMarking GenerateDegree(Random rand, Comparison comparison, MorphologicalProfile morphology, WordOrder wordOrder, Phonology phonology)
    {
        var affix = morphology.Fusion != Fusion.Isolating && rand.NextDouble() < DegreeAffixChance;
        Exponent marker = affix
            ? new Bound(CoinAffix(rand, phonology, MarkerForm(rand, true, phonology), [Degree.Comparative]),
                rand.NextDouble() < PrefixChance(morphology) ? Side.Before : Side.After)
            : new Free(new Particle(MarkerForm(rand, false, phonology), [Degree.Comparative]), DegreeWordSide(wordOrder));
        return new DegreeMarking(marker, rand.NextDouble() < DegreeWithStandardChance(comparison));
    }

    /*
      WALS doesn't count similatives either. Haspelmath finds 'like' most often a word, an adposition
      or a particle, as English like, Turkish gibi and Russian kak are, and less often an affix, as
      Quechua -hina is, so the odds are guesses. A word goes on the side the language's adpositions
      go, and isn't the comparative's than, though some languages do use one word for both
     */
    private const double SimilativeAffixChance = 0.3;

    public static Similative GenerateSimilative(Random rand, Comparison comparison, MorphologicalProfile morphology, WordOrder wordOrder, Phonology phonology)
    {
        if (morphology.Fusion != Fusion.Isolating && rand.NextDouble() < SimilativeAffixChance)
        {
            return new Similative.Affix(new Bound(CoinAffix(rand, phonology, MarkerForm(rand, true, phonology), [Case.Similative]),
                rand.NextDouble() < PrefixChance(morphology) ? Side.Before : Side.After));
        }
        var forms = new DistinctForms();
        if (comparison.Value is Comparison.Particle particle)
        {
            forms.Take(particle.Than.Root.Form);
        }
        return new Similative.Word(new Lexeme(new Stem([CoinRoot(rand, phonology, forms.Draw(() => GenerateForm(rand, phonology, 0, maxSyllables: 1)), "like")]), PartOfSpeech.Adposition, Irregularity.None),
            wordOrder.AdpositionalPhraseDirectionality == HeadDirectionality.Initial);
    }
}
