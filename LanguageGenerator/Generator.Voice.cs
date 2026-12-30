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
        MorphosyntacticAlignment.None => 42.0 / 97,
        _ => throw new ArgumentOutOfRangeException(nameof(alignment), alignment, null),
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

    /*
      guesses after Faltz and Schladt, who find a word of its own, often for the third person alone
      in Europe, and a possessed noun, most often 'body' or 'head', the commonest reflexives, a
      pronoun with an adjunct common too, and the subject's own pronoun rare. Nobody counts them
      across a sample
     */
    private static readonly (ReflexiveForm Value, int Weight)[] ReflexiveWeights =
        [(ReflexiveForm.Own, 25), (ReflexiveForm.ThirdPerson, 15), (ReflexiveForm.Possessed, 30), (ReflexiveForm.Adjunct, 20), (ReflexiveForm.Plain, 10)];

    private static readonly string[] ReflexiveNouns = ["body", "head"];

    /*
      WALS 106A: of 175 languages, 44 say a reciprocal as their reflexive and 115 with a form of
      their own, everywhere or in some uses, which is split evenly between a word and an affix, a
      guess. Its 16 with no reciprocal say one as 'they saw him', which is left out
     */
    private static readonly (ReciprocalForm Value, int Weight)[] ReciprocalWeights =
        [(ReciprocalForm.Reflexive, 44), (ReciprocalForm.Own, 58), (ReciprocalForm.Affix, 57)];

    /*
      how a language says reflexives and reciprocals, with no affix in an isolating language, whose
      adjunct is a word of its own. An adjunct follows its pronoun, as every one Faltz gives does
     */
    public static Reflexives GenerateReflexives(Random rand, MorphologicalProfile morphology, Phonology phonology)
    {
        var affixes = morphology.Fusion != Fusion.Isolating;
        Reflexive reflexive = Sampling.Categorical(rand, ReflexiveWeights) switch
        {
            ReflexiveForm.Own => new Reflexive.Own(),
            ReflexiveForm.ThirdPerson => new Reflexive.ThirdPerson(),
            ReflexiveForm.Possessed => new Reflexive.Possessed(ReflexiveNouns[rand.Next(ReflexiveNouns.Length)]),
            ReflexiveForm.Adjunct => new Reflexive.Adjunct(affixes
                ? new Bound(CoinAffix(rand, phonology, MarkerForm(rand, true, phonology), [Reflexivity.Reflexive]), Side.After)
                : new Free(new Particle(MarkerForm(rand, false, phonology), [Reflexivity.Reflexive]), Side.After)),
            ReflexiveForm.Plain => new Reflexive.Plain(),
            var form => throw new ArgumentOutOfRangeException(nameof(rand), form, null),
        };
        Reciprocal reciprocal = Sampling.Categorical(rand, [.. ReciprocalWeights.Where(w => affixes || w.Value != ReciprocalForm.Affix)]) switch
        {
            ReciprocalForm.Reflexive => new Reciprocal.LikeReflexive(),
            ReciprocalForm.Own => new Reciprocal.Own(),
            ReciprocalForm.Affix => new Reciprocal.Affix(new Bound(CoinAffix(rand, phonology, MarkerForm(rand, true, phonology), [Voice.Reciprocal]),
                rand.NextDouble() < PrefixChance(morphology) ? Side.Before : Side.After)),
            var form => throw new ArgumentOutOfRangeException(nameof(rand), form, null),
        };
        return new Reflexives(reflexive, reciprocal);
    }

    /*
      WALS 108A finds an antipassive in 48 of 194 languages, mostly ergative ones, whose transitive
      subjects it lets take the case an intransitive subject does. Its split by alignment isn't
      given, so these are guesses that come to about its share
     */
    private static double AntipassiveChance(MorphosyntacticAlignment alignment) => alignment switch
    {
        MorphosyntacticAlignment.ErgativeAbsolutive => 0.6,
        MorphosyntacticAlignment.NominativeAccusative or MorphosyntacticAlignment.None => 0.15,
        _ => throw new ArgumentOutOfRangeException(nameof(alignment), alignment, null),
    };

    //an antipassive is an affix on the side the language puts its others, and an isolating language has none
    public static Antipassive? GenerateAntipassive(Random rand, MorphosyntacticAlignment alignment, MorphologicalProfile morphology, Phonology phonology)
    {
        if (morphology.Fusion == Fusion.Isolating || rand.NextDouble() >= AntipassiveChance(alignment))
        {
            return null;
        }
        var side = rand.NextDouble() < PrefixChance(morphology) ? Side.Before : Side.After;
        return new Antipassive(new Bound(CoinAffix(rand, phonology, MarkerForm(rand, true, phonology), [Voice.Antipassive]), side));
    }
}
