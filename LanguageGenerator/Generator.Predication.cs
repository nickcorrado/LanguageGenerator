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

    public static Predication GeneratePredication(Random rand, Phonology phonology) => new(
        Sampling.Categorical(rand, PredicativeAdjectiveCounts),
        Sampling.Categorical(rand, ZeroCopulaCounts),
        new Lexeme(CoinRoot(rand, phonology, GenerateForm(rand, phonology, 0, maxSyllables: 1), "COP"), PartOfSpeech.Verb));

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
        return predication with { LocationalCopula = new Lexeme(CoinRoot(rand, phonology, form, "be.at"), PartOfSpeech.Verb) };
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
    private static readonly (ExistentialSubject Value, int Weight)[] ExistentialSubjectWeights =
        [(ExistentialSubject.Location, 40), (ExistentialSubject.Pivot, 25), (ExistentialSubject.None, 20), (ExistentialSubject.There, 10), (ExistentialSubject.It, 5)];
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
        var subject = Sampling.Categorical(rand, kind == ExistentialVerbKind.Have ? HaveExistentialSubjectWeights : ExistentialSubjectWeights);
        var agrees = kind != ExistentialVerbKind.Have && (subject == ExistentialSubject.Pivot || rand.NextDouble() < 0.5);
        var forms = new DistinctForms(draws: 11);
        forms.Take(predication.Copula.Root.Form);
        if (predication.LocationalCopula is { } locational)
        {
            forms.Take(locational.Root.Form);
        }
        Lexeme Coin(string gloss) => new(CoinRoot(rand, phonology, forms.Draw(() => GenerateForm(rand, phonology, 0, maxSyllables: 1)), gloss), PartOfSpeech.Verb);
        ExistentialVerb verb = kind switch
        {
            ExistentialVerbKind.Locational => new LocationalExistential(),
            ExistentialVerbKind.Have => new HaveExistential(),
            ExistentialVerbKind.Own => new OwnExistential(Coin("EXIST")),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };
        var negative = rand.NextDouble() < NegativeExistentialShare ? Coin("NEG.EXIST") : null;
        return new Existential(verb, subject, agrees, negative);
    }
}
