namespace LanguageGenerator;

//voice
public static partial class Generator
{
    /*
      WALS 107A crossed with 98A: a passive in 37 of 52 nominative-accusative languages, but only 7 of
      32 ergative ones, whose patients are already in the case an intransitive subject takes, and 42
      of 97 with no core cases
     */
    private static double PassiveChance(MorphosyntacticAlignment alignment) => alignment switch
    {
        MorphosyntacticAlignment.NominativeAccusative => 37.0 / 52,
        MorphosyntacticAlignment.ErgativeAbsolutive => 7.0 / 32,
        _ => 42.0 / 97,
    };

    //a passive is marked on the side the language puts its other affixes, and an isolating language,
    //with no affixes, uses a word on that side
    public static Passive? GeneratePassive(Random rand, MorphosyntacticAlignment alignment, MorphologicalProfile morphology, Phonology phonology)
    {
        if (rand.NextDouble() >= PassiveChance(alignment))
        {
            return null;
        }
        var side = rand.NextDouble() < PrefixChance(morphology) ? Side.Before : Side.After;
        var affix = morphology.Fusion != Fusion.Isolating;
        var form = MarkerForm(rand, affix, phonology);
        return new Passive(affix ? new Bound(CoinAffix(rand, phonology, form, [Voice.Passive]), side) : new Free(new Particle(form, [Voice.Passive]), side));
    }

    /*
      WALS 111A finds a causative affix in 278 of 310 languages, the rest saying a causing with a
      compound or not compactly at all, and those are mostly isolating, which have no affixes. How
      many have a middle, Kemmer's marker of a change with no cause given, nobody counts: most of
      Haspelmath's 21 languages have an anticausative, so it's a guess a little over half
     */
    private const double CausativeAffixChance = 278.0 / 310;
    private const double MiddleChance = 0.6;

    /*
      guesses after Nichols, Peterson and Barnes, who find languages leaning toward marking the
      caused side about as often as the uncaused one, fewer mostly labile, and many leaning no way
     */
    private static readonly (AlternationLean Value, int Weight)[] LeanWeights =
        [(AlternationLean.Causative, 30), (AlternationLean.Anticausative, 25), (AlternationLean.Labile, 15), (AlternationLean.Mixed, 30)];

    /*
      how a language says causing: its causative affix and its middle, each on the side its other
      affixes go, none in an isolating language, and which side of its pairs it leans toward
      marking, drawn among those it has the marker for
     */
    public static Causatives GenerateCausatives(Random rand, MorphologicalProfile morphology, Phonology phonology)
    {
        var affixes = morphology.Fusion != Fusion.Isolating;
        Bound Affix(Grammeme meaning) =>
            new(CoinAffix(rand, phonology, MarkerForm(rand, true, phonology), [meaning]), rand.NextDouble() < PrefixChance(morphology) ? Side.Before : Side.After);
        var causative = affixes && rand.NextDouble() < CausativeAffixChance ? Affix(Voice.Causative) : null;
        var middle = affixes && rand.NextDouble() < MiddleChance ? Affix(Voice.Middle) : null;
        var lean = Sampling.Categorical(rand, [.. LeanWeights.Where(w => Causatives.CanLean(w.Value, causative, middle))]);
        return new Causatives(causative, middle, lean, rand.Next());
    }
}
