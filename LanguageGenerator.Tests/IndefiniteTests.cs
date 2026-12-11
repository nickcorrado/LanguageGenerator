using static LanguageGenerator.Tests.Phrases;
using static LanguageGenerator.Tests.Clauses;
using static LanguageGenerator.Tests.Sentences;

namespace LanguageGenerator.Tests;

//quantifiers and indefinite pronouns: how they're written, how languages draw them, and how a noun
//phrase and a clause say them, with the verb's negation beside a negative one where the language
//has it
public class IndefiniteTests
{
    private static Sentence Parsed(string text) => Stated(Assert.Single(ClauseFile.Parse(text)).Utterance);

    private static ClauseFormatException Error(string text) => Assert.Throws<ClauseFormatException>(() => ClauseFile.Parse(text));

    private static Clause ClauseOf(string gloss) => Assert.IsType<Clause>(Parsed($"x\n  {gloss}").Value);

    private static NounPhrase Indefinite(Series series, Ontology kind) => new(new IndefinitePronoun(series, kind), null, new Unregarded());

    [Theory]
    [InlineData("someone", "Some", "Person")]
    [InlineData("nothing", "No", "Thing")]
    [InlineData("everyone", "Every", "Person")]
    public void Parse_IndefinitePronoun_IsAnIndefinitePhraseOfItsKind(string written, string series, string kind) =>
        Assert.Equal(Indefinite(Enum.Parse<Series>(series), Enum.Parse<Ontology>(kind)), PredicateOf<Doing>(ClauseOf($"see  subject:1SG  object:{written}  hearer:below.close")).Object.GetValueOrDefault().Value);

    [Theory]
    [InlineData("location:somewhere", "Location", "Some")]
    [InlineData("goal:nowhere", "Goal", "No")]
    [InlineData("source:everywhere", "Source", "Every")]
    [InlineData("time:sometime", "Time", "Some")]
    [InlineData("time:never", "Time", "No")]
    [InlineData("time:always", "Time", "Every")]
    public void Parse_IndefinitePlaceOrTime_IsInItsRole(string written, string role, string series)
    {
        var oblique = Assert.Single(ClauseOf($"walk  subject:3PL  {written}  hearer:below.close").Event.Obliques);

        Assert.Equal(Enum.Parse<Role>(role), oblique.Role);
        Assert.Equal(Indefinite(Enum.Parse<Series>(series), oblique.Role == Role.Time ? Ontology.Time : Ontology.Place), oblique.Argument.Value);
    }

    [Fact]
    public void Parse_IndefiniteWithARelativeClause_KeepsIt()
    {
        var nobody = Assert.IsType<NounPhrase>(ClauseOf("return  subject:(nobody relative:[go  subject:_  goal.in:forest.DEF])  hearer:below.close").Event.Subject.Value);

        Assert.Equal(new IndefinitePronoun(Series.No, Ontology.Person), nobody.Head.Value);
        Assert.NotNull(nobody.Relative);
    }

    [Theory]
    [InlineData("(traveler.PL few)", "Bare", "Plural")]
    [InlineData("(traveler.PL.DEF many)", "Definite", "Plural")]
    [InlineData("(light every)", "Every", "Singular")]
    [InlineData("(traveler no)", "No", "Singular")]
    [InlineData("(dog.PL some)", "Some", "Plural")]
    [InlineData("(dog some)", "Some", "Singular")]
    public void Parse_Quantifier_IsItsNounsDetermination(string written, string determination, string number)
    {
        var phrase = NounOf(ClauseOf($"come  subject:{written}  hearer:below.close").Event.Subject);

        Assert.Equal((determination, number), (phrase.Determination.Value!.GetType().Name, phrase.Number.Name));
    }

    [Fact]
    public void Parse_AllOfANumber_IsAPartOfIt()
    {
        var dogs = Assert.IsType<Argument.Partitive>(ClauseOf("sleep  subject:(dog.DEF 3 part:all)  hearer:below.close").Event.Subject.Value);

        Assert.Equal((new Portion.All(), new Determination.Definite(null, new Cardinal(3))), (dogs.Portion.Value, NounOf(dogs.Whole.Argument).Determination.Value));
    }

    [Fact]
    public void Parse_PartOfAPronoun_IsAPartitiveOfIt()
    {
        var us = Assert.IsType<Argument.Partitive>(ClauseOf("sleep  subject:(1PL part:all)  hearer:below.close").Event.Subject.Value);

        Assert.Equal((new Portion.All(), Number.Plural), (us.Portion.Value, Assert.IsType<Pronoun>(us.Whole.Value).Number));
    }

    [Fact]
    public void Parse_PartWithARelativeClause_GivesTheClauseToItsWhole()
    {
        var men = Assert.IsType<Argument.Partitive>(ClauseOf("come  subject:(man.PL.DEF part:most relative:[be  subject:_  location:here])  hearer:below.close").Event.Subject.Value);

        Assert.NotNull(Assert.IsType<NounPhrase>(men.Whole.Value).Relative);
    }

    [Theory]
    [InlineData("sleep  subject:nobody.PL  hearer:below.close", "takes no glosses")]
    [InlineData("sleep  subject:somewhere  hearer:below.close", "says a place")]
    [InlineData("walk  subject:1SG  route:somewhere  hearer:below.close", "not route:somewhere")]
    [InlineData("walk  subject:1SG  location.under:somewhere  hearer:below.close", "can't take a configuration")]
    [InlineData("walk  subject:1SG  when:somewhere  hearer:below.close", "says a place")]
    [InlineData("walk  subject:1SG  when:nobody  hearer:below.close", "isn't an adverb")]
    [InlineData("sleep  subject:anyone  hearer:below.close", "Write nobody in a negated clause")]
    [InlineData("sleep  subject:3SG  time:ever  hearer:below.close", "Write never in a negated clause")]
    [InlineData("sleep  subject:always  hearer:below.close", "says a time")]
    [InlineData("walk  subject:1SG  location:never  hearer:below.close", "never says a time, so it's time:never")]
    [InlineData("walk  subject:1SG  often:never  hearer:below.close", "so it's time:never")]
    [InlineData("walk  subject:1SG  when:always  hearer:below.close", "so it's time:always")]
    [InlineData("sleep.NEG  subject:3SG  time:never  hearer:below.close", "takes no NEG")]
    [InlineData("sleep  subject:somebody  hearer:below.close", "Write someone")]
    [InlineData("sleep.NEG  subject:nobody  hearer:below.close", "takes no NEG")]
    [InlineData("see.NEG  subject:1SG  object:(dog no)  hearer:below.close", "takes no NEG")]
    [InlineData("swim.ABIL.NEG  subject:nobody  hearer:below.close", "takes no NEG")]
    [InlineData("sleep  subject:(dog each)  hearer:below.close", "Write every")]
    [InlineData("sleep  subject:(dog.NDF some)  hearer:below.close", "not both")]
    [InlineData("sleep  subject:(dog.DEF every)  hearer:below.close", "write part:every")]
    [InlineData("sleep  subject:(dog.PROX no)  hearer:below.close", "write part:no")]
    [InlineData("sleep  subject:(dog.PL.DEF most)  hearer:below.close", "write part:most")]
    [InlineData("sleep  subject:(dog.PL all)  hearer:below.close", "write part:all")]
    [InlineData("sleep  subject:(dog.PL some 3)  hearer:below.close", "some or a number, not both")]
    [InlineData("sleep  subject:(dog 3 many)  hearer:below.close", "a number or many, not both")]
    [InlineData("sleep  subject:(dog.PL every)  hearer:below.close", "every is one at a time")]
    [InlineData("sleep  subject:(dog.NDF few)  hearer:below.close", "NDF is one")]
    [InlineData("sleep  subject:(dog.PL some many)  hearer:below.close", "more than one quantifier")]
    [InlineData("sleep  subject:(dog all.PL)  hearer:below.close", "takes no glosses")]
    [InlineData("sleep  subject:(dog.PL.DEF part:each)  hearer:below.close", "Write every for each")]
    [InlineData("sleep  subject:(dog.PL.DEF part:half)  hearer:below.close", "part: takes a number or a quantifier")]
    [InlineData("sleep  subject:(dog.PL.DEF part:all part:most)  hearer:below.close", "more than one part:")]
    [InlineData("sleep  subject:(nobody part:all)  hearer:below.close", "takes only a relative clause")]
    [InlineData("sleep  subject:(1PL all)  hearer:below.close", "write part:all")]
    [InlineData("sleep  subject:(nobody old(aged))  hearer:below.close", "takes only a relative clause")]
    [InlineData("sleep  subject:dog.INDF  hearer:below.close", "write NDF")]
    public void Parse_BadIndefinites_SayWhy(string gloss, string message) => Assert.Contains(message, Error($"x\n  {gloss}").Message);

    [Fact]
    public void Nouns_SkipIndefinitesButNotTheirRelativeClauses() =>
        Assert.Equal(["forest"], ClauseFile.Nouns(ClauseFile.Parse("x\n  return  subject:(nobody relative:[go  subject:_  goal.in:forest.DEF])  location:somewhere  hearer:below.close")).Select(n => n.Noun));

    private static List<Indefinites> Draws(Func<LanguageSpec, LanguageSpec> fix)
    {
        var language = GeneratedLanguages.With(fix);
        var rand = new Random(1);
        return [.. Enumerable.Range(0, 4000).Select(_ => Generator.GenerateIndefinites(rand, language.MorphologicalProfile, language.Numerals, language.Phonology))];
    }

    [Fact]
    public void GenerateIndefinites_Mixed_MakePersonsAndThingsEachFromQuestionWordsOrNouns()
    {
        var mixed = Draws(s => s).Where(i => i.Type == IndefinitePronouns.Mixed).ToList();

        Assert.NotEmpty(mixed);
        Assert.All(mixed, i => Assert.True(i is { Persons.Value: IndefiniteSource.Interrogative, Things.Value: IndefiniteSource.GenericNoun }
            or { Persons.Value: IndefiniteSource.GenericNoun, Things.Value: IndefiniteSource.Interrogative }));
    }

    [Fact]
    public void GenerateIndefinites_ManyDraws_HaveTheFormsTheirSourcesUseAndKeepThemApart()
    {
        Assert.All(Draws(s => s).Take(500), i =>
        {
            var markers = Markers(i).ToList();
            Assert.Equal(markers.Count > 0 ? Enum.GetValues<Series>().Length : 0, markers.Count);
            Assert.Equal(i.Type == IndefinitePronouns.Special ? 12 : 0, i.Own.Count());
            Assert.Equal(Enum.GetValues<Quantifier>(), i.Quantifiers.Keys.Order());
            var forms = markers.Select(m => m.Marker.Form).Concat(i.Own.Concat(i.Quantifiers.Values).Select(l => l.Root.Form)).Select(f => string.Concat(f.Select(p => p.IpaSymbol))).ToList();
            Assert.Equal(forms.Count, forms.Distinct().Count());
        });
    }

    //the markers for question words, which persons and things share where both are made from them
    private static IEnumerable<Exponent> Markers(Indefinites indefinites) =>
        new[] { indefinites.Persons.Value, indefinites.Things.Value }.OfType<IndefiniteSource.Interrogative>().Distinct().SelectMany(m => m.Markers.Values);

    private static IndefiniteSource.Interrogative FromQuestionWords(Indefinites indefinites) =>
        Assert.IsType<IndefiniteSource.Interrogative>(indefinites.Persons.Value as IndefiniteSource.Interrogative ?? indefinites.Things.Value);

    private static IndefiniteSource.Special Special(Indefinites indefinites, Ontology kind) => Assert.IsType<IndefiniteSource.Special>(indefinites.SourceOf(kind).Value);

    [Fact]
    public void GenerateIndefinites_IsolatingLanguage_MarksQuestionWordsWithWords() =>
        Assert.All(Draws(s => s.Fix(Settings.Fusion, Fusion.Isolating)), i => Assert.DoesNotContain(Markers(i), m => m.Value is Bound));

    [Fact]
    public void GenerateIndefinites_RestrictedNumerals_SayManyWithTheNumeralsWord() =>
        Assert.All(Draws(s => s.Fix(Settings.NumeralBase, NumeralBase.Restricted)), i => Assert.Equal("many", i.Quantifiers[Quantifier.Many].Root.Meaning));

    private static Clause Sees(Argument subject, Argument @object) => Declared(new Event(new Doing("see", @object), subject, [], []), Tense.Present, null, false);

    private static Language With(IndefinitePronouns type) => GeneratedLanguages.With(s => s.Fix(Settings.IndefinitePronouns, type));

    [Fact]
    public void Realize_InterrogativeBased_IsTheQuestionWordWithItsSeriesMarker()
    {
        var language = With(IndefinitePronouns.InterrogativeBased);
        var morphemes = Syntax.Realize(language, Hearers.Familiar, Sees(Indefinite(Series.Some, Ontology.Person), BareNoun("dog", Number.Singular)), "x")
            .Words.SelectMany(w => w.Word.Morphemes).ToList();

        Assert.Contains(language.Questions.Words[InterrogativeWord.Who].Root, morphemes);
        Assert.Contains(FromQuestionWords(language.Indefinites).Markers[Series.Some].Marker, morphemes);
    }

    [Fact]
    public void Realize_Special_IsItsWordOfItsOwn()
    {
        var language = With(IndefinitePronouns.Special);
        var sentence = Syntax.Realize(language, Hearers.Familiar, Sees(BareNoun("dog", Number.Singular), Indefinite(Series.Every, Ontology.Thing)), "x");

        Assert.True(IndexOf(sentence, Special(language.Indefinites, Ontology.Thing).Words[(Series.Every, Ontology.Thing)].Root) >= 0);
    }

    [Fact]
    public void Realize_GenericNounBased_IsTheNounWithItsQuantifier()
    {
        var language = With(IndefinitePronouns.GenericNounBased);
        var sentence = Syntax.Realize(language, Hearers.Familiar, Sees(Indefinite(Series.Some, Ontology.Person), BareNoun("dog", Number.Singular)), "x");

        Assert.True(IndexOf(sentence, language.WordCoiner.Noun("person").Root) >= 0);
        Assert.True(IndexOf(sentence, language.Indefinites.Quantifiers[Quantifier.Some].Root) >= 0);
    }

    [Fact]
    public void Realize_Mixed_MakesEachKindAsItsBaseSays()
    {
        var language = With(IndefinitePronouns.Mixed);
        var sentence = Syntax.Realize(language, Hearers.Familiar, Sees(Indefinite(Series.Some, Ontology.Person), Indefinite(Series.Some, Ontology.Thing)), "x");
        var (fromNoun, fromQuestion) = language.Indefinites.Persons.Value is IndefiniteSource.GenericNoun
            ? (language.WordCoiner.Noun("person"), language.Questions.Words[InterrogativeWord.What])
            : (language.WordCoiner.Noun("thing"), language.Questions.Words[InterrogativeWord.Who]);

        Assert.True(IndexOf(sentence, fromNoun.Root) >= 0);
        Assert.True(IndexOf(sentence, fromQuestion.Root) >= 0);
    }

    [Fact]
    public void Realize_EveryIndefiniteInEveryRole_SaysItsWords()
    {
        var relative = Declared(new Event(new Doing("sleep", null), new Gap(null), [], []), Tense.Present, null, false);
        Assert.All(GeneratedLanguages.Sample.Take(60), l => Assert.All(Enum.GetValues<Series>(), series =>
        {
            var sentence = Syntax.Realize(l, Hearers.Familiar, Declared(new Event(new Doing("see", Indefinite(series, Ontology.Thing)), Indefinite(series, Ontology.Person) with { Relative = Relating(relative) }, [new(Role.Location, Indefinite(series, Ontology.Place), Configuration.At)], []), Tense.Past, Viewpoint.Perfective, false), "x");

            Assert.True(sentence.Words.Count >= 4);
        }));
    }

    //whether a clause's verb is negated, by the language's own negation marker
    private static bool Negated(Language language, Sentence statement) =>
        Syntax.Realize(language, Hearers.Familiar, statement, "x").Words.SelectMany(w => w.Word.Morphemes).Any(m => language.Negation.Markers.Any(n => n.Marker.Equals(m)));

    private static Language Concording(NegativeIndefiniteNegation negation) => GeneratedLanguages.With(s => s
        .Fix(Settings.NegativeIndefiniteNegation, negation).Fix(Settings.ConstituentOrder, ConstituentWordOrder.SVO).Fix(Settings.IndefinitePronouns, IndefinitePronouns.Special));

    [Theory]
    [InlineData("Always", true, true)]
    [InlineData("Never", false, false)]
    [InlineData("AfterVerb", false, true)]
    public void Realize_NegativeIndefinite_NegatesTheVerbAsTheLanguageHasIt(string negation, bool beforeVerb, bool afterVerb)
    {
        var language = Concording(Enum.Parse<NegativeIndefiniteNegation>(negation));
        var nobody = Indefinite(Series.No, Ontology.Person);
        var dog = new NounPhrase(new Noun("dog", [], null, new Determination.Definite(null, Number.Singular), null), null, new Unregarded());

        //'nobody sees the dog' has nobody before the verb, and 'the dog sees nobody' after it
        Assert.Equal((beforeVerb, afterVerb), (Negated(language, Sees(nobody, dog)), Negated(language, Sees(dog, nobody))));
        Assert.Equal(afterVerb, Negated(language, Sees(dog, new NounPhrase(new Noun("cat", [], null, new Determination.No(Number.Singular), null), null, new Unregarded()))));
        Assert.False(Negated(language, Sees(Indefinite(Series.Some, Ontology.Person), dog)));
    }

    [Theory]
    [InlineData("Always", true)]
    [InlineData("Never", false)]
    public void Realize_Never_NegatesTheVerbAsNobodyDoes(string negation, bool negated)
    {
        var language = Concording(Enum.Parse<NegativeIndefiniteNegation>(negation));
        var sleeps = Declared(new Event(new Doing("sleep", null), BareNoun("dog", Number.Singular), [new(Role.Time, Indefinite(Series.No, Ontology.Time), Configuration.At)], []), Tense.Present, null, false);

        Assert.Equal(negated, Negated(language, sleeps));
        Assert.True(IndexOf(Syntax.Realize(language, Hearers.Familiar, sleeps, "x"), Special(language.Indefinites, Ontology.Time).Words[(Series.No, Ontology.Time)].Root) >= 0);
    }

    [Fact]
    public void Realize_InterrogativeBasedTime_IsWhenWithItsSeriesMarker()
    {
        var language = With(IndefinitePronouns.InterrogativeBased);
        var sleeps = Declared(new Event(new Doing("sleep", null), BareNoun("dog", Number.Singular), [new(Role.Time, Indefinite(Series.Every, Ontology.Time), Configuration.At)], []), Tense.Present, null, false);
        var morphemes = Syntax.Realize(language, Hearers.Familiar, sleeps, "x").Words.SelectMany(w => w.Word.Morphemes).ToList();

        Assert.Contains(language.Questions.Words[InterrogativeWord.When].Root, morphemes);
        Assert.Contains(FromQuestionWords(language.Indefinites).Markers[Series.Every].Marker, morphemes);
    }

    [Fact]
    public void Realize_NegativeIndefiniteWithAModal_NegatesItOnce()
    {
        var language = Concording(NegativeIndefiniteNegation.Always);
        var swims = Declared(new Event(new Doing("swim", null), Indefinite(Series.No, Ontology.Person), [], []), Tense.Present, null, false);
        var morphemes = Syntax.Realize(language, Hearers.Familiar, WithModal(swims, SituationalModality.Ability, false), "x").Words.SelectMany(w => w.Word.Morphemes).ToList();

        Assert.Equal(language.Negation.Markers.Count, morphemes.Count(m => language.Negation.Markers.Any(n => n.Marker.Equals(m))));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Realize_Quantifier_GoesOutsideTheNumeralOnItsSide(bool before)
    {
        var language = GeneratedLanguages.With(s => s.Fix(Settings.QuantifiersBeforeNoun, before));
        //'all three big dogs', all of the three big dogs
        Argument dogs = new Argument.Partitive(new Portion.All(), new NounPhrase(new Noun("dog", [new("big", null)], null, new Determination.Definite(null, new Cardinal(3)), null), null, new Unregarded()));
        var sentence = Syntax.Realize(language, Hearers.Familiar, Declared(new Event(new Doing("sleep", null), dogs, [], []), Tense.Present, null, false), "x");
        var all = IndexOf(sentence, language.Indefinites.Quantifiers[Quantifier.All].Root);
        var others = new[] { IndexOf(sentence, "three"), IndexOf(sentence, "big"), IndexOf(sentence, "dog") };

        Assert.True(before ? all < others.Min() : all > others.Max());
    }

    //'all of us sleep', with the word for all beside the pronoun, on the side quantifiers go
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Realize_PartOfAPronoun_SaysItsQuantifierBesideIt(bool before)
    {
        var language = GeneratedLanguages.With(s => s.Fix(Settings.QuantifiersBeforeNoun, before));
        Argument us = new Argument.Partitive(new Portion.All(), (Pronoun)new FirstPerson(Number.Plural, Clusivity.Exclusive, null));
        var words = Syntax.Cited(language, Hearers.Familiar, us);
        var all = language.Indefinites.Quantifiers[Quantifier.All].Root;

        Assert.True((before ? words[0] : words[^1]).Realizes(all));
    }

    [Fact]
    public void Generate_IndefiniteSettingsFixed_HaveThem()
    {
        var spec = SpecFile.Parse("""
            {
              "indefinite-pronouns": "Mixed",
              "negative-indefinite-negation": "AfterVerb",
              "quantifiers-before-noun": false
            }
            """);

        Assert.All(Enumerable.Range(0, 10).Select(seed => Generator.Generate(seed, spec)), l =>
        {
            Assert.True(l.Indefinites is { Type: IndefinitePronouns.Mixed, Negation: NegativeIndefiniteNegation.AfterVerb, QuantifiersBeforeNoun: false });
            RelatedStageTests.AssertKeepsTheRules(l);
        });
    }
}
