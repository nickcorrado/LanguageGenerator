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
      Whether a predicate agrees with it by its form or by who's meant is a guess, even, and so is
      whether its registers are marked by an affix or a particle, a particle in an isolating language
     */
    public static Politeness GeneratePoliteness(Random rand, PronounSystem pronouns, MorphologicalProfile morphology, Phonology phonology)
    {
        var rule = Sampling.Categorical(rand, AddressRuleCounts);
        var degrees = Sampling.Categorical(rand, PoliteYouCounts);
        var distinct = new DistinctForms();
        foreach (var form in pronouns.Forms.Values)
        {
            distinct.Take(form.Root.Form);
        }

        //the form the language's own pronoun has, for one borrowed from it
        IReadOnlyList<Phoneme> FormOf(PronounForm pronoun) => pronouns.For(pronoun).Root.Form;
        PoliteYou Polite(PoliteSource source, Respect respect)
        {
            var feminine = PronounSystem.Distinguishes(pronouns.GenderedPronouns, Person.Third, Number.Singular) ? Gender.Feminine : (Gender?)null;
            var (singular, plural) = source switch
            {
                PoliteSource.SecondPlural => (FormOf(new SecondPerson(Number.Plural, null)), FormOf(new SecondPerson(Number.Plural, null))),
                PoliteSource.ThirdPlural => (FormOf(new PronounForm.ThirdPerson(Number.Plural, null)), FormOf(new PronounForm.ThirdPerson(Number.Plural, null))),
                PoliteSource.ThirdSingular => (FormOf(new PronounForm.ThirdPerson(Number.Singular, feminine)), FormOf(new PronounForm.ThirdPerson(Number.Plural, feminine))),
                PoliteSource.OwnForm => (Own(), Own()),
                _ => throw new ArgumentOutOfRangeException(nameof(source), source, null),
            };
            Lexeme Coined(IReadOnlyList<Phoneme> form, Number number) =>
                new(new Stem([CoinRoot(rand, phonology, form, $"{((PronounForm)new SecondPerson(number, null)).Gloss}.{respect.Gloss}")]), PartOfSpeech.Pronoun, Irregularity.None);
            return new PoliteYou(source, Coined(singular, Number.Singular), Coined(plural, Number.Plural), source == PoliteSource.ThirdSingular ? feminine : null);
        }
        IReadOnlyList<Phoneme> Own() => distinct.Draw(() => GenerateForm(rand, phonology, 0.15, maxSyllables: 2));

        PoliteYous yous = degrees switch
        {
            PoliteDegrees.None => new PoliteYous.One(),
            PoliteDegrees.Two => new PoliteYous.Two(Polite(Sampling.Categorical(rand, PoliteSourceCounts), Respect.Polite)),
            PoliteDegrees.Three => new PoliteYous.Three(Polite(PoliteSource.SecondPlural, Respect.Polite),
                Polite(Sampling.Categorical(rand, HonorificSourceCounts), Respect.Honorific)),
            _ => throw new ArgumentOutOfRangeException(nameof(degrees), degrees, null),
        };
        var byMeaning = rand.NextDouble() < 0.5;

        var markers = new DistinctForms();
        //a word of its own in an isolating language, and otherwise now and then, as Tagalog po is in a language
        //with affixes, which is a guess
        var marking = morphology.Fusion == Fusion.Isolating || rand.NextDouble() < 0.3 ? RegisterMarking.Particle : RegisterMarking.Affix;
        //a prefix as often as the language's affixes are prefixes, and a particle mostly last
        var side = marking == RegisterMarking.Affix
            ? rand.NextDouble() < PrefixChance(morphology) ? Side.Before : Side.After
            : rand.NextDouble() < 0.8 ? Side.After : Side.Before;
        RegisterMarker Register(Respect respect)
        {
            var form = markers.Draw(() => MarkerForm(rand, marking == RegisterMarking.Affix, phonology));
            return marking == RegisterMarking.Affix
                ? new Bound(CoinAffix(rand, phonology, form, [respect]), side)
                : new RegisterParticle(new Particle(form, [respect]), side);
        }
        PoliteVerbs verbs = Sampling.Categorical(rand, PoliteVerbCounts) switch
        {
            PoliteDegrees.None => new PoliteVerbs.Plain(),
            PoliteDegrees.Two => new PoliteVerbs.Two(Register(Respect.Polite)),
            PoliteDegrees.Three => new PoliteVerbs.Three(Register(Respect.Polite), Register(Respect.Formal)),
            var other => throw new ArgumentOutOfRangeException(nameof(other), other, null),
        };

        /*
          how it honors whoever it speaks of, and whether it has a humble 'I'. Nobody counts these,
          and they cluster where the polite 'you' and registers do, so they're guesses, likelier in a
          language that already says its hearer's standing. An honored pronoun borrowed from the
          third person plural is that plural coined again with the gloss of what it means, as the
          polite 'you' is; one of its own, and a humble 'I', are short and kept apart from the other
          pronouns
         */
        var addressing = yous.Value is not PoliteYous.One || verbs.Value is not PoliteVerbs.Plain;
        bool Has(double odds) => rand.NextDouble() < (addressing ? odds : 0.03);
        Lexeme Coined(IReadOnlyList<Phoneme> form, PronounForm meaning, Respect respect) =>
            new(new Stem([CoinRoot(rand, phonology, form, $"{meaning.Gloss}.{respect.Gloss}")]), PartOfSpeech.Pronoun, Irregularity.None);
        Bound Affix(Respect respect) => new(CoinAffix(rand, phonology, markers.Draw(() => MarkerForm(rand, true, phonology)), [respect]),
            rand.NextDouble() < PrefixChance(morphology) ? Side.Before : Side.After);
        HonoredThirds.Honored Honored()
        {
            //borrowed from the plural two times in three, as Hindi ve and Persian išān are
            var source = rand.NextDouble() < 2.0 / 3 ? HonoredSource.ThirdPlural : HonoredSource.OwnForm;
            var they = FormOf(new PronounForm.ThirdPerson(Number.Plural, null));
            var (singular, plural) = source == HonoredSource.ThirdPlural ? (they, they) : (Own(), Own());
            return new HonoredThirds.Honored(source, Coined(singular, new PronounForm.ThirdPerson(Number.Singular, null), Respect.Honorific),
                Coined(plural, new PronounForm.ThirdPerson(Number.Plural, null), Respect.Honorific));
        }

        HonoredThirds honored = Has(0.5) ? Honored() : new HonoredThirds.Plain();
        //an affix as often as the plural, and the plural where words take no affixes
        SubjectHonorific verb = !Has(0.25) ? new SubjectHonorific.None()
            : morphology.Fusion == Fusion.Isolating || rand.NextDouble() < 0.5 ? new SubjectHonorific.Plural()
            : Affix(Respect.Honorific);
        //a title in an isolating language, and otherwise now and then, as a register's particle is, mostly first
        NounHonorific noun = !Has(0.25) ? new NounHonorific.None()
            : morphology.Fusion == Fusion.Isolating || rand.NextDouble() < 0.3
                ? new NounHonorific.Title(new Particle(markers.Draw(() => MarkerForm(rand, false, phonology)), [Respect.Honorific]), rand.NextDouble() < 0.7 ? Side.Before : Side.After)
                : Affix(Respect.Honorific);
        //a word of its own as often as one from a noun
        HumbleIs humble = !Has(1.0 / 3) ? new HumbleIs.Plain()
            : new HumbleIs.Humble(rand.NextDouble() < 0.5 ? HumbleSource.OwnForm : HumbleSource.Noun,
                Coined(Own(), new FirstPerson(Number.Singular, null, null), Respect.Humble), Coined(Own(), new FirstPerson(Number.Plural, null, null), Respect.Humble));

        /*
          honorific and humble verbs, words of their own for the first few of each list of meanings,
          three to all of them, from Korean's handful to Japanese's dozen. Nobody counts these either.
          Every language known to have them honors whoever it speaks of some other way too, so
          honorific words are likelier where it does, and humble words where it has honorific ones,
          as Korean, Japanese, Javanese, Tibetan and Pohnpeian have both. An affix for an act toward
          someone honored, as Middle Korean -zop- was, sits beside one for an honored subject, and
          Japanese is the clear case of humble words that defer to the hearer too. The words
          themselves are roots, coined as they're needed
         */
        var honoring = honored.Value is not HonoredThirds.Plain || verb.Value is not SubjectHonorific.None || noun.Value is not NounHonorific.None;
        IReadOnlyList<string> First(IReadOnlyList<string> meanings) => [.. meanings.Take(rand.Next(3, meanings.Count + 1))];
        IReadOnlyList<string> honorificWords = rand.NextDouble() < (honoring ? 0.3 : 0.03) ? First(Politeness.HonorificMeanings) : [];
        IReadOnlyList<string> humbleWords = rand.NextDouble() < (honorificWords.Count > 0 ? 0.6 : 0.03) ? First(Politeness.HumbleMeanings) : [];
        TargetHonorific target = verb.Value is Bound && rand.NextDouble() < 0.1 ? Affix(Respect.Humble) : new TargetHonorific.None();
        var reach = rand.NextDouble() < 0.25 ? HumbleReach.TargetOrHearer : HumbleReach.Target;
        return new Politeness(rule, yous, byMeaning, verbs, new Honoring(honored, verb, noun, honorificWords), new Humbling(humble, target, humbleWords, reach));
    }

    /*
      how many registers a language's verb tells apart. Nobody counts these: WALS has no chapter on
      them, and they cluster in East and South-East Asia, with Basque, Tibetan and a few others, so
      these odds are guesses, most languages having none
     */
    private static readonly (PoliteDegrees Value, int Languages)[] PoliteVerbCounts =
    [
        (PoliteDegrees.None, 90),
        (PoliteDegrees.Two, 7),
        (PoliteDegrees.Three, 3),
    ];
}
