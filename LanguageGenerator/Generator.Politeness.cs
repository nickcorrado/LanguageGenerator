namespace LanguageGenerator;

//the polite 'you'
public static partial class Generator
{
    //nobody counts which hearers get the polite one where there are two, so the rules are even, as a guess
    private static readonly (AddressRule Value, int Languages)[] AddressRuleCounts =
    [
        (AddressRule.ByDistance, 1),
        (AddressRule.ByPower, 1),
        (AddressRule.ByBoth, 1),
    ];

    //WALS 45A counts 136 of its 207 languages with no politeness distinction in their pronouns, 49
    //with two degrees and 15 with more, leaving out the 7 that avoid pronouns
    private static readonly (PoliteDegrees Value, int Languages)[] PoliteYouCounts =
    [
        (PoliteDegrees.None, 136),
        (PoliteDegrees.Two, 49),
        (PoliteDegrees.Three, 15),
    ];

    /*
      where a polite 'you' comes from. Head's survey of respect in pronouns finds the plural the
      commonest source and the third person the next, but these odds are guesses in that order, and
      a word of its own, from a noun or a reflexive, between them. The highest of three degrees is
      never the second person plural, which is the middle one
     */
    private static readonly (PoliteSource Value, int Languages)[] PoliteSourceCounts =
    [
        (PoliteSource.SecondPlural, 4),
        (PoliteSource.ThirdPlural, 2),
        (PoliteSource.ThirdSingular, 1),
        (PoliteSource.OwnForm, 2),
    ];
    private static readonly (PoliteSource Value, int Languages)[] HonorificSourceCounts =
    [
        (PoliteSource.ThirdPlural, 2),
        (PoliteSource.ThirdSingular, 1),
        (PoliteSource.OwnForm, 2),
    ];

    /*
      how a language says a hearer's standing: the rule it weighs one by, and its polite 'you', if
      it has one. A borrowed one is the same word as what it's
      borrowed from, coined again with the gloss of what it means, as a gendered pronoun reuses the
      masculine's form. One of its own is short and kept apart from the other pronouns, as they are
      from each other, and its plural is a word of its own too, as Spanish ustedes is beside usted.
      Whether a predicate agrees with it by its form or by who's meant is a guess, even
     */
    public static Politeness GeneratePoliteness(Random rand, PronounSystem pronouns, Phonology phonology)
    {
        var rule = Sampling.Categorical(rand, AddressRuleCounts);
        var degrees = Sampling.Categorical(rand, PoliteYouCounts);
        var distinct = new DistinctForms();
        foreach (var form in pronouns.Forms.Values)
        {
            distinct.Take(form.Root.Form);
        }

        PoliteYou Polite(PoliteSource source, Respect respect)
        {
            var feminine = PronounSystem.Distinguishes(pronouns.GenderedPronouns, Person.Third, Number.Singular) ? Gender.Feminine : (Gender?)null;
            var (singular, plural) = source switch
            {
                PoliteSource.SecondPlural => (pronouns.For(new(Person.Second, Number.Plural)).Root.Form, pronouns.For(new(Person.Second, Number.Plural)).Root.Form),
                PoliteSource.ThirdPlural => (pronouns.For(new(Person.Third, Number.Plural)).Root.Form, pronouns.For(new(Person.Third, Number.Plural)).Root.Form),
                PoliteSource.ThirdSingular => (pronouns.For(new(Person.Third, Number.Singular, Gender: feminine)).Root.Form, pronouns.For(new(Person.Third, Number.Plural, Gender: feminine)).Root.Form),
                PoliteSource.OwnForm => (Own(), Own()),
                _ => throw new ArgumentOutOfRangeException(nameof(source), source, null),
            };
            Lexeme Coined(IReadOnlyList<Phoneme> form, Number number) =>
                new(CoinRoot(rand, phonology, form, $"{new Pronoun(Person.Second, number).Gloss}.{respect.Gloss}"), PartOfSpeech.Pronoun);
            return new PoliteYou(source, Coined(singular, Number.Singular), Coined(plural, Number.Plural), source == PoliteSource.ThirdSingular ? feminine : null);
        }
        IReadOnlyList<Phoneme> Own() => distinct.Draw(() => GenerateForm(rand, phonology, 0.15, maxSyllables: 2));

        PoliteYous yous = degrees switch
        {
            PoliteDegrees.None => new OneYou(),
            PoliteDegrees.Two => new TwoYous(Polite(Sampling.Categorical(rand, PoliteSourceCounts), Respect.Polite)),
            PoliteDegrees.Three => new ThreeYous(Polite(PoliteSource.SecondPlural, Respect.Polite),
                Polite(Sampling.Categorical(rand, HonorificSourceCounts), Respect.Honorific)),
            _ => throw new ArgumentOutOfRangeException(nameof(degrees), degrees, null),
        };
        return new Politeness(rule, yous, rand.NextDouble() < 0.5);
    }
}
