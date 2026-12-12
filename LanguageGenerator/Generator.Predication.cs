namespace LanguageGenerator;

//copulas, and how adjectives predicate and agree
public static partial class Generator
{
    //guesses, with no WALS chapter to go on. Languages whose adjectives are verbs, like Mandarin,
    //Japanese and Korean, don't make them agree with nouns the way Latin or Russian do
    private static readonly (AdjectiveAgreement Value, int Weight)[] AdjectiveAgreementWeights =
        [(AdjectiveAgreement.None, 40), (AdjectiveAgreement.Agreement, 40), (AdjectiveAgreement.Phrasal, 20)];
    private static readonly (AdjectiveAgreement Value, int Weight)[] VerbalAdjectiveAgreementWeights =
        [(AdjectiveAgreement.None, 65), (AdjectiveAgreement.Phrasal, 35)];

    public static AdjectiveAgreement SelectAdjectiveAgreement(Random rand, Predication predication) =>
        Sampling.Categorical(rand, predication.Adjectives == PredicativeAdjectives.Verbal ? VerbalAdjectiveAgreementWeights : AdjectiveAgreementWeights);

    //WALS 118A and 120A, drawn independently. The copula is one syllable, as frequent words are
    private static readonly (PredicativeAdjectives Value, int Languages)[] PredicativeAdjectiveCounts =
        [(PredicativeAdjectives.Verbal, 151), (PredicativeAdjectives.Nonverbal, 132)];
    private static readonly (bool Value, int Languages)[] ZeroCopulaCounts = [(false, 211), (true, 175)];

    public static Predication GeneratePredication(Random rand, Paradigm verbs, Phonology phonology)
    {
        var adjectives = Sampling.Categorical(rand, PredicativeAdjectiveCounts);
        var zero = Sampling.Categorical(rand, ZeroCopulaCounts);
        var copula = new Stem([CoinRoot(rand, phonology, GenerateForm(rand, phonology, 0, maxSyllables: 1), "COP")]);
        //it's 'be', the verb Veselinova finds supplete most, as English is and was and Latin est and fuit do, so it keeps stems as 'be' would
        var stems = StoredStems(rand, PartOfSpeech.Verb, WordFrequencies.English.RankOf("be", PartOfSpeech.Verb), copula, [.. verbs.StemSpace.Slots.Skip(1)],
            () => GenerateForm(rand, phonology, 0, maxSyllables: 1), phonology);
        return new(adjectives, zero, new Lexeme(copula, PartOfSpeech.Verb, stems.Count == 0 ? Irregularity.None : new Irregularity([.. stems], null)));
    }

    //WALS 119A
    private static readonly (bool Value, int Languages)[] LocationalCopulaCounts = [(true, 269), (false, 117)];

    //a one-syllable locational copula of its own, redrawn a few times to keep it from sounding like
    //the copula, in WALS's share of languages
    public static Predication GenerateLocationalPredication(Random rand, Predication predication, Phonology phonology)
    {
        if (!Sampling.Categorical(rand, LocationalCopulaCounts))
        {
            return predication;
        }
        var forms = new DistinctForms(draws: 11);
        forms.Take(predication.Copula.Root.Form);
        var form = forms.Draw(() => GenerateForm(rand, phonology, 0, maxSyllables: 1));
        return predication with { LocationalCopula = new Lexeme(new Stem([CoinRoot(rand, phonology, form, "be.at")]), PartOfSpeech.Verb, Irregularity.None) };
    }

    /*
      https://wals.info/feature/117A: of 240 languages, 63 say what someone has with a verb for
      owning, 59 with a companion, 48 as a topic, 48 as a place and 22 with a genitive. How the 48
      that say it as a place mark the owner, as a place, as Russian u and Finnish -lla do, or as a
      recipient, as the Latin and Hungarian datives do, WALS doesn't say, so that split is a guess
     */
    private static readonly (PredicativePossession Value, int Languages)[] PredicativePossessionCounts =
    [
        (PredicativePossession.Have, 63),
        (PredicativePossession.With, 59),
        (PredicativePossession.Topic, 48),
        (PredicativePossession.At, 26),
        (PredicativePossession.To, 22),
        (PredicativePossession.Genitive, 22),
    ];

    public static PredicativePossession GeneratePredicativePossession(Random rand) => Sampling.Categorical(rand, PredicativePossessionCounts);

    /*
      guesses, since WALS counts neither. Haspelmath's map of datives has the experiencer beside the
      recipient, and most languages that mark it so use their dative, as Spanish, German, Russian
      and Hindi do; the Celtic languages say it as a place, Bengali and some other South Asian
      languages as a possessor, and Latin, German and Icelandic say some as an object. Bossong finds
      most of Europe's west inverting a few verbs and Icelandic, the Celtic languages and South Asia
      many, and English none
     */
    private static readonly (ExperiencerMarking Value, int Weight)[] ExperiencerMarkingWeights =
        [(ExperiencerMarking.Recipient, 70), (ExperiencerMarking.Location, 12), (ExperiencerMarking.Possessor, 8), (ExperiencerMarking.Object, 10)];
    private static readonly (Inversion Value, int Weight)[] InversionWeights =
        [(Inversion.None, 45), (Inversion.Some, 35), (Inversion.Many, 20)];

    public static Experiencers GenerateExperiencers(Random rand) =>
        new(Sampling.Categorical(rand, ExperiencerMarkingWeights), Sampling.Categorical(rand, InversionWeights), rand.Next());

    /*
      guesses, since nobody counts these, after Creissels' types: most often the verb that says
      where, as across much of Africa and Eurasia; a word of its own, as Turkish var and Hebrew yesh;
      and 'have', mostly in a few areas, as Romance, the Balkans and Southeast Asia, and only where
      'have' says what someone has, as Spanish hay comes from haber, which once did. Half the
      languages that say it with 'have' is a guess that leaves about one language in eight saying
      that something is with 'have'
     */
    private static readonly (ExistentialVerbKind Value, int Weight)[] ExistentialVerbWeights =
        [(ExistentialVerbKind.Locational, 60), (ExistentialVerbKind.Own, 40)];
    private static readonly (ExistentialVerbKind Value, int Weight)[] HaveLanguageExistentialVerbWeights =
        [(ExistentialVerbKind.Locational, 30), (ExistentialVerbKind.Own, 20), (ExistentialVerbKind.Have, 50)];

    /*
      guesses too: the place first, as Russian v dome sobaka and Japanese tsukue ni hon ga aru have
      it, most often; an expletive mostly in Europe, where pronouns aren't dropped; and with 'have',
      never what's said to be, since it's the object
     */
    private static readonly (ExistentialSubjectKind Value, int Weight)[] ExistentialSubjectWeights =
        [(ExistentialSubjectKind.Location, 40), (ExistentialSubjectKind.Pivot, 25), (ExistentialSubjectKind.None, 20), (ExistentialSubjectKind.There, 10), (ExistentialSubjectKind.It, 5)];
    private static readonly (ExistentialSubject Value, int Weight)[] HaveExistentialSubjectWeights =
        [(ExistentialSubject.Location, 40), (ExistentialSubject.None, 45), (ExistentialSubject.There, 10), (ExistentialSubject.It, 5)];

    //a guess at how many languages have a word of their own for 'there isn't', which Veselinova finds common
    private const double NegativeExistentialShare = 0.4;

    /*
      how the language says that something is: its verb, what goes in the subject's place, whether
      the verb agrees with what's said to be, as 'have' never does and a verb whose subject it is
      always does, and a word for 'there isn't'. Its
      own words are one syllable, as frequent words are, and redrawn a few times to keep them from
      sounding like the copulas or each other
     */
    public static Existential GenerateExistential(Random rand, Predication predication, PredicativePossession possession, Phonology phonology)
    {
        var kind = Sampling.Categorical(rand, possession == PredicativePossession.Have ? HaveLanguageExistentialVerbWeights : ExistentialVerbWeights);
        ExistentialPivot DrawPivot() => Existential.SubjectFor(Sampling.Categorical(rand, ExistentialSubjectWeights)) is { } subject
            ? new ExistentialPivot.Demoted(subject, rand.NextDouble() < 0.5)
            : new ExistentialPivot.Subject();
        var forms = new DistinctForms(draws: 11);
        forms.Take(predication.Copula.Root.Form);
        if (predication.LocationalCopula is { } locational)
        {
            forms.Take(locational.Root.Form);
        }
        Lexeme Coin(string gloss) => new(new Stem([CoinRoot(rand, phonology, forms.Draw(() => GenerateForm(rand, phonology, 0, maxSyllables: 1)), gloss)]), PartOfSpeech.Verb, Irregularity.None);
        ExistentialVerb verb = kind switch
        {
            ExistentialVerbKind.Locational => new ExistentialVerb.Locational(DrawPivot()),
            ExistentialVerbKind.Have => new ExistentialVerb.Have(Sampling.Categorical(rand, HaveExistentialSubjectWeights)),
            //named arguments are evaluated in the order written, so the pivot is drawn before the word is coined
            ExistentialVerbKind.Own => new ExistentialVerb.Own(Pivot: DrawPivot(), Word: Coin("EXIST")),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };
        var negative = rand.NextDouble() < NegativeExistentialShare ? Coin("NEG.EXIST") : null;
        return new Existential(verb, negative);
    }

    /*
      guesses, since nobody counts these: how far down Viberg's hierarchy of the senses a language's
      verbs for how something seems go, sight, hearing, touch, smell, taste, from none, with 'seem'
      for all, to all five, as English has. Viberg finds the lower senses most often sharing a verb,
      so few have them all
     */
    private static readonly (int Value, int Weight)[] SenseVerbWeights = [(0, 15), (1, 25), (2, 25), (3, 15), (4, 10), (5, 10)];

    //a guess at how many languages say becoming with an affix on the adjective, as Turkish -laş, rather than a verb, as German werden
    private const double InchoativeShare = 0.3;

    /*
      how the language says the copula-like verbs: a verb for becoming, which an affix may say
      instead with an adjective, as one can't go on a noun or a place, a verb for remaining, one for
      'seem', and one for each sense its verbs reach. An isolating language has no affix. They're a
      syllable or two, and redrawn a few times to keep them from sounding like the copulas, the
      existential's words or each other
     */
    public static CopulaLikeVerbs GenerateCopulaLikeVerbs(Random rand, Predication predication, Existential existential, MorphologicalProfile morphology, Phonology phonology)
    {
        var forms = new DistinctForms(draws: 11);
        IEnumerable<Lexeme?> taken = [predication.Copula, predication.LocationalCopula, existential.Verb.Value is ExistentialVerb.Own own ? own.Word : null, existential.Negative];
        foreach (var lexeme in taken.OfType<Lexeme>())
        {
            forms.Take(lexeme.Root.Form);
        }
        Lexeme Coin(string gloss) => new(new Stem([CoinRoot(rand, phonology, forms.Draw(() => GenerateForm(rand, phonology, 0.3, maxSyllables: 2)), gloss)]), PartOfSpeech.Verb, Irregularity.None);
        var become = Coin("become");
        Bound? inchoative = morphology.Fusion != Fusion.Isolating && rand.NextDouble() < InchoativeShare
            ? new Bound(CoinAffix(rand, phonology, MarkerForm(rand, true, phonology), [Derivation.Inchoative]), rand.NextDouble() < PrefixChance(morphology) ? Side.Before : Side.After)
            : null;
        var remain = Coin("remain");
        var seem = Coin("seem");
        var count = Sampling.Categorical(rand, SenseVerbWeights);
        return new CopulaLikeVerbs(become, inchoative, remain, seem, [.. SenseGlosses.Take(count).Select(Coin)]);
    }

    //what each sense's verb is glossed, as English says it of what's perceived
    private static readonly string[] SenseGlosses = ["look", "sound", "feel", "smell", "taste"];
}
