using static LanguageGenerator.Tests.Clauses;
using static LanguageGenerator.Tests.Phrases;
namespace LanguageGenerator.Tests;

//the registers a verb says to its hearer, as Japanese -masu and Thai khrap mark them
public class RegisterTests
{
    private static readonly Hearer Stranger = new Particular(new Standing(Power.Equal, SocialDistance.Distant), null);
    private static readonly Hearer Elder = new Particular(new Standing(Power.Above, SocialDistance.Distant), null);
    private static readonly Hearer Friend = new Particular(new Standing(Power.Equal, SocialDistance.Close), null);

    private static LanguageSpec Registers(LanguageSpec spec, PoliteDegrees degrees, RegisterMarking marking) =>
        spec.Fix(Settings.AddressRule, AddressRule.ByDistance).Fix(Settings.PoliteVerbs, degrees).Fix(Settings.PoliteVerbMarker, marking);

    private static Language With(PoliteDegrees degrees, RegisterMarking marking, Func<LanguageSpec, LanguageSpec>? more = null) =>
        GeneratedLanguages.With(s => (more ?? (x => x))(Registers(s, degrees, marking)));

    //the first of a few languages with these settings that also has what no setting says, as a particle last
    private static Language FirstWith(PoliteDegrees degrees, RegisterMarking marking, Func<LanguageSpec, LanguageSpec> more, Func<Language, bool> keep) =>
        Enumerable.Range(0, 40).Select(seed => Generator.Generate(seed, more(Registers(LanguageSpec.Free, degrees, marking)))).First(keep);

    private static string Glosses(Language language, Hearer hearer, Clause clause) =>
        string.Join(" ", Syntax.Realize(language, hearer, clause, "").Words.Select(w => w.Gloss));

    private static int Count(string glosses, string gloss) => glosses.Split([' ', '-', '=', '.', '[', ']'], StringSplitOptions.RemoveEmptyEntries).Count(g => g == gloss);

    [Fact]
    public void Realize_Register_IsWhatTheHearersStandingGets()
    {
        var language = With(PoliteDegrees.Two, RegisterMarking.Affix);

        Assert.Contains("POL", Glosses(language, Stranger, DogSleeps));
        Assert.DoesNotContain("POL", Glosses(language, Hearers.Familiar, DogSleeps));
        Assert.DoesNotContain("POL", Glosses(language, new General(), DogSleeps));
    }

    [Fact]
    public void Realize_ThreeRegisters_GiveEachStandingItsOwn()
    {
        var language = With(PoliteDegrees.Three, RegisterMarking.Affix);

        Assert.Contains("FORM", Glosses(language, Elder, DogSleeps));
        Assert.Contains("POL", Glosses(language, Friend, DogSleeps));
        Assert.DoesNotContain("POL", Glosses(language, Hearers.Familiar, DogSleeps));
        Assert.DoesNotContain("FORM", Glosses(language, Hearers.Familiar, DogSleeps));
    }

    [Fact]
    public void Realize_Register_GoesOnlyOnTheLinesOwnClause()
    {
        var language = With(PoliteDegrees.Two, RegisterMarking.Affix);
        var knows = Declared(new Event(new Doing("know", Complementing(ComplementKind.Proposition, CatEatsFish, false)), Dog, [], []), Tense.Present, null, false);

        Assert.Equal(1, Count(Glosses(language, Stranger, knows), "POL"));
        Assert.Equal(1, Count(string.Join(" ", Syntax.Realize(language, Stranger, Under(DogSleeps, Subordinator.When, CatEatsFish, false), "").Words.Select(w => w.Gloss)), "POL"));
    }

    [Fact]
    public void Realize_Command_TakesTheRegister()
    {
        var language = With(PoliteDegrees.Two, RegisterMarking.Affix);
        var eat = Told(new Event(new Doing("eat", Fish), (Pronoun)new SecondPerson(Number.Singular, null), [], []), false);

        Assert.Contains("POL", Glosses(language, Stranger, eat));
    }

    [Fact]
    public void Realize_QuestionAffix_GoesOutsideTheRegister()
    {
        var language = With(PoliteDegrees.Two, RegisterMarking.Affix, s => s.Fix(Settings.PolarQuestions, PolarQuestion.Prefix, PolarQuestion.Suffix));

        var verb = Syntax.Realize(language, Stranger, Asked(DogSleeps, null), "").Words.Single(w => w.Word.Root == language.WordCoiner.Verb("sleep").Root).Word;
        var glosses = verb.Morphemes.Select(m => m.Gloss).ToList();
        var (root, register, question) = (verb.Morphemes.ToList().FindIndex(m => m.Value is Root), glosses.FindIndex(g => g.Contains("POL")), glosses.FindIndex(g => g.Contains('Q')));

        Assert.True(question == 0 || question == glosses.Count - 1);
        Assert.True((register < root) != (question < root) || (question < root ? question < register : question > register));
    }

    [Fact]
    public void Realize_CopulaWithTheRegister_IsKeptWhereThePresentDropsIt()
    {
        var language = With(PoliteDegrees.Two, RegisterMarking.Affix, s => s.Fix(Settings.ZeroCopula, true).Fix(Settings.PredicativeAdjectives, PredicativeAdjectives.Nonverbal));
        var copula = language.Predication.Copula.Root;

        Assert.Contains(Syntax.Realize(language, Stranger, DogIsBig, "").Words, w => w.Word.Root == copula);
        Assert.DoesNotContain(Syntax.Realize(language, Hearers.Familiar, DogIsBig, "").Words, w => w.Word.Root == copula);
    }

    [Fact]
    public void Realize_RegisterParticle_GoesLastAfterAQuestionsParticle()
    {
        var language = FirstWith(PoliteDegrees.Two, RegisterMarking.Particle, s => s.Fix(Settings.PolarQuestions, PolarQuestion.FinalParticle),
            l => l.Politeness.Verbs.Value is TwoRegisters { Polite.Value: RegisterParticle { Side: Side.After } });

        var words = Syntax.Realize(language, new Message((Sentence)Asked(DogSleeps, null), Stranger), "").Words;

        Assert.Equal("POL", words[^1].Gloss);
        Assert.Equal("Q", words[^2].Gloss);
    }

    [Fact]
    public void Realize_RegisterParticle_GoesOnAFragmentToo()
    {
        var language = With(PoliteDegrees.Two, RegisterMarking.Particle);

        Assert.Contains(Syntax.Realize(language, new Message((Fragment)new Answer(Polarity.Affirmative), Stranger), "").Words, w => w.Gloss == "POL");
        Assert.DoesNotContain(Syntax.Realize(language, new Message((Fragment)new Answer(Polarity.Affirmative), Hearers.Familiar), "").Words, w => w.Gloss == "POL");
    }

    [Fact]
    public void Realize_Quote_TakesItsOwnRegister()
    {
        var language = With(PoliteDegrees.Two, RegisterMarking.Affix);
        var line = Assert.Single(ClauseFile.Parse("x\n  say  subject:3SG.F  quote:[sleep  subject:dog  hearer:equal.distant]  hearer:below.close")).Utterance;

        Assert.Equal(1, Count(string.Join(" ", Syntax.Realize(language, line, "x").Words.Select(w => w.Gloss)), "POL"));
    }

    [Fact]
    public void Realize_NoRegisters_SaysTheSameToEveryone()
    {
        var language = GeneratedLanguages.With(s => s.Fix(Settings.PoliteVerbs, PoliteDegrees.None));

        Assert.Equal(Glosses(language, Hearers.Familiar, DogSleeps), Glosses(language, Elder, DogSleeps));
    }

    [Fact]
    public void Write_PoliteVerbs_DropsThemButMakesNoMarkers()
    {
        var two = With(PoliteDegrees.Two, RegisterMarking.Affix).Politeness;
        var none = GeneratedLanguages.With(s => s.Fix(Settings.PoliteVerbs, PoliteDegrees.None)).Politeness;

        Assert.IsType<PlainVerbs>(Settings.PoliteVerbs.Write(two, [PoliteDegrees.None]).Verbs.Value);
        Assert.Contains("can't be written in", Assert.Throws<NoFormException>(() => Settings.PoliteVerbs.Write(none, [PoliteDegrees.Two])).Message);
    }

    [Theory]
    [InlineData("""{ "polite-verbs": "Two", "polite-verb-marker": "None" }""", "polite-verb-marker is None")]
    [InlineData("""{ "polite-verbs": "None", "polite-verb-marker": "Particle" }""", "polite-verb-marker is None")]
    [InlineData("""{ "fusion": "Isolating", "polite-verb-marker": "Affix" }""", "fusion can't be Isolating")]
    public void Problems_ContradictoryRegisters_SayWhy(string json, string problem)
    {
        var spec = SpecFile.Parse(json);

        Assert.Contains(spec.Problems(), p => p.Contains(problem));
        Assert.Throws<SpecException>(() => Generator.Generate(1, spec));
    }
}
