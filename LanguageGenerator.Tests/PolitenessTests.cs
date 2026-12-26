using static LanguageGenerator.Tests.Clauses;
using static LanguageGenerator.Tests.Phrases;
namespace LanguageGenerator.Tests;

//the polite 'you', and how it agrees
public class PolitenessTests
{
    private static readonly Hearer Stranger = new Particular(new Standing(Power.Equal, SocialDistance.Distant), null);
    private static readonly Hearer Elder = new Particular(new Standing(Power.Above, SocialDistance.Distant), null);
    private static readonly Hearer Child = new Particular(new Standing(Power.Below, SocialDistance.Close), null);
    private static readonly Hearer Friend = new Particular(new Standing(Power.Equal, SocialDistance.Close), null);

    private static readonly Pronoun You = new SecondPerson(Number.Singular, null);
    private static readonly Clause YouSleep = Declared(new Event(new Doing("sleep", null), You, [], []), Tense.Present, null, false);
    private static readonly Clause YouAreBig = Declared(new Event(new Being(new Adjective("big", null), new Plain()), You, [], []), Tense.Present, null, false);
    private static readonly Clause Sleep = Told(new Event(new Doing("sleep", null), You, [], []), false);

    private static Language With(AddressRule rule, PoliteDegrees degrees, PoliteSource source, Func<LanguageSpec, LanguageSpec>? more = null) =>
        GeneratedLanguages.With(s => (more ?? (x => x))(s.Fix(Settings.AddressRule, rule).Fix(Settings.PolitePronouns, degrees).Fix(Settings.PoliteSource, source)));

    private static IReadOnlyList<RenderedWord> Words(Language language, Hearer hearer, Clause clause) => Syntax.Realize(language, hearer, clause, "").Words;
    private static string Glosses(Language language, Hearer hearer, Clause clause) => string.Join(" ", Words(language, hearer, clause).Select(w => w.Gloss));

    //the pronoun said, by what it means
    private static string? YouSaid(Language language, Hearer hearer, Clause clause) =>
        Words(language, hearer, clause).Select(w => w.Word.Root?.Meaning).FirstOrDefault(m => m is not null && m.StartsWith('2'));

    [Fact]
    public void Realize_PoliteYou_IsWhatTheHearersStandingGets()
    {
        var language = With(AddressRule.ByDistance, PoliteDegrees.Two, PoliteSource.SecondPlural, s => s.Fix(Settings.DropsSubjects, false));

        Assert.Equal("2SG.POL", YouSaid(language, Stranger, YouSleep));
        Assert.Equal("2SG", YouSaid(language, Hearers.Familiar, YouSleep));
        Assert.Equal("2SG.POL", YouSaid(language, new General(), YouSleep));
    }

    [Fact]
    public void Realize_PoliteYouBorrowed_IsTheSameWordAsItsSource()
    {
        var language = With(AddressRule.ByDistance, PoliteDegrees.Two, PoliteSource.ThirdPlural, s => s.Fix(Settings.DropsSubjects, false));
        var polite = Assert.IsType<PoliteYous.Two>(language.Politeness.Pronouns.Value).Polite;

        Assert.Equal(language.Pronouns.For(new PronounForm.ThirdPerson(Number.Plural, null)).Root.Form, polite.Singular.Root.Form);
        Assert.Equal("2SG.POL", polite.Singular.Root.Meaning);
    }

    [Fact]
    public void Realize_PoliteYouOfItsOwn_IsNoOtherPronoun()
    {
        var language = With(AddressRule.ByPower, PoliteDegrees.Two, PoliteSource.OwnForm);
        var polite = Assert.IsType<PoliteYous.Two>(language.Politeness.Pronouns.Value).Polite;

        Assert.DoesNotContain(language.Pronouns.Forms.Values, p => p.Root.Form.SequenceEqual(polite.Singular.Root.Form));
    }

    [Theory]
    [InlineData(PoliteSource.SecondPlural, "2PL")]
    [InlineData(PoliteSource.ThirdPlural, "3PL")]
    [InlineData(PoliteSource.ThirdSingular, "3SG")]
    [InlineData(PoliteSource.OwnForm, "3SG")]
    public void Realize_PoliteYou_AgreesAsItsSource(PoliteSource source, string agreement)
    {
        var language = With(AddressRule.ByDistance, PoliteDegrees.Two, source, s => s.Fix(Settings.VerbAgreement, true));

        Assert.Contains(agreement, Glosses(language, Stranger, YouSleep));
        Assert.Contains("2SG", Glosses(language, Hearers.Familiar, YouSleep));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void Realize_PredicateOfAPluralPoliteYou_AgreesByFormOrMeaning(bool byMeaning, bool plural)
    {
        var language = With(AddressRule.ByDistance, PoliteDegrees.Two, PoliteSource.SecondPlural, s => s
            .Fix(Settings.PolitePredicatesByMeaning, byMeaning).Fix(Settings.AdjectiveAgreement, AdjectiveAgreement.Agreement)
            .Fix(Settings.PredicativeAdjectives, PredicativeAdjectives.Nonverbal).Fix(Settings.NounNumber, NounNumber.SingularPlural));

        var big = Words(language, Stranger, YouAreBig).Single(w => w.Word.Realizes(language.WordCoiner.Adjective("big").Root));

        //the singular is often unmarked, so only the plural shows
        Assert.Equal(plural, big.Gloss.Contains("PL"));
    }

    [Fact]
    public void Realize_CommandToAPoliteYouAgreeingAsAThirdPerson_IsAJussive()
    {
        var language = With(AddressRule.ByDistance, PoliteDegrees.Two, PoliteSource.ThirdPlural, s => s
            .Fix(Settings.Hortatives, HortativeForms.LikeImperative).Fix(Settings.DropsSubjects, false));

        Assert.Contains("JUSS", Glosses(language, Stranger, Sleep));
        Assert.Equal("2SG.POL", YouSaid(language, Stranger, Sleep));
        Assert.Contains("IMP", Glosses(language, Hearers.Familiar, Sleep));
        Assert.Null(YouSaid(language, Hearers.Familiar, Sleep));
    }

    [Fact]
    public void Realize_CommandToAPoliteYouAgreeingAsAPlural_IsThePluralImperative()
    {
        var language = With(AddressRule.ByDistance, PoliteDegrees.Two, PoliteSource.SecondPlural, s => s.Fix(Settings.Imperatives, ImperativeForms.SingularAndPlural));

        Assert.Contains("IMP.PL", Glosses(language, Stranger, Sleep));
        Assert.Contains("IMP.SG", Glosses(language, Hearers.Familiar, Sleep));
    }

    [Fact]
    public void Realize_ThreeDegrees_GiveEachStandingItsOwn()
    {
        var language = With(AddressRule.ByDistance, PoliteDegrees.Three, PoliteSource.OwnForm, s => s.Fix(Settings.DropsSubjects, false));

        Assert.Equal("2SG.HON", YouSaid(language, Elder, YouSleep));
        Assert.Equal("2SG.POL", YouSaid(language, Friend, YouSleep));
        Assert.Equal("2SG", YouSaid(language, Child, YouSleep));
    }

    [Fact]
    public void Realize_NoPoliteness_SaysOneYouToEveryone()
    {
        var language = GeneratedLanguages.With(s => s.Fix(Settings.PolitePronouns, PoliteDegrees.None));

        Assert.Equal(Glosses(language, Hearers.Familiar, YouSleep), Glosses(language, Elder, YouSleep));
    }

    [Fact]
    public void Realize_Quote_SaysYouToItsOwnHearer()
    {
        var language = With(AddressRule.ByDistance, PoliteDegrees.Two, PoliteSource.SecondPlural, s => s.Fix(Settings.DropsSubjects, false));
        var line = Assert.Single(ClauseFile.Parse("x\n  say  subject:3SG.F  recipient:2SG  quote:[sleep  subject:2SG  hearer:equal.distant]  hearer:equal.close")).Utterance;

        var meanings = Syntax.Realize(language, line, "x").Words.Select(w => w.Word.Root?.Meaning).Where(m => m is not null && m.StartsWith('2')).ToList();

        Assert.Equal(["2SG", "2SG.POL"], meanings);
    }

    [Fact]
    public void Take_EachPart_GivesJustItsSettingsTheOtherDrawsValues()
    {
        var rich = GeneratedLanguages.With(s => s.Inflecting()
            .Fix(Settings.PolitePronouns, PoliteDegrees.Three).Fix(Settings.PoliteSource, PoliteSource.OwnForm)
            .Fix(Settings.PoliteVerbs, PoliteDegrees.Three).Fix(Settings.PoliteVerbMarker, RegisterMarking.Particle)
            .Fix(Settings.HonoredPronoun, HonoredSource.OwnForm).Fix(Settings.SubjectHonorific, SubjectHonorificMarking.Affix)
            .Fix(Settings.NounHonorific, NounHonorificMarking.Title).Fix(Settings.HumblePronoun, HumbleSource.Noun)
            .Fix(Settings.TargetHonorific, TargetHonorificMarking.Affix));
        var plain = GeneratedLanguages.With(s => s
            .Fix(Settings.PolitePronouns, PoliteDegrees.None).Fix(Settings.PoliteVerbs, PoliteDegrees.None)
            .Fix(Settings.HonoredPronoun, HonoredSource.None).Fix(Settings.SubjectHonorific, SubjectHonorificMarking.None)
            .Fix(Settings.NounHonorific, NounHonorificMarking.None).Fix(Settings.HumblePronoun, HumbleSource.None));
        var settings = Settings.PolitenessStage.Settings;

        foreach (var (into, from) in new[] { (plain, rich), (rich, plain) })
        {
            foreach (var part in settings.Select(s => s.Part).OfType<Part<Politeness>>().Distinct())
            {
                var taken = part.Take(into.Politeness, from.Politeness);
                Assert.All(settings, s => Assert.True(s.Matches(taken, [s.Read(s.Part == part ? from : into)]), $"{part.Name} taken, {s.Name} read"));
            }
        }
    }

    [Fact]
    public void Write_AddressRule_ChangesWhoGetsThePoliteYou()
    {
        var language = With(AddressRule.ByDistance, PoliteDegrees.Two, PoliteSource.SecondPlural);
        var byPower = Settings.AddressRule.Write(language.Politeness, [AddressRule.ByPower]);

        Assert.NotNull(language.Politeness.For(Stranger));
        Assert.Null(byPower.For(Stranger));
        Assert.NotNull(byPower.For(Elder));
    }

    [Theory]
    [InlineData("""{ "polite-pronouns": "None", "polite-source": "SecondPlural" }""")]
    [InlineData("""{ "polite-pronouns": "Two", "polite-source": "None" }""")]
    [InlineData("""{ "polite-pronouns": "Three", "polite-source": "SecondPlural" }""")]
    public void Problems_ContradictoryPoliteness_SaysWhy(string json)
    {
        var spec = SpecFile.Parse(json);

        Assert.Contains(spec.Problems(), p => p.Contains("polite-source"));
        Assert.Throws<SpecException>(() => Generator.Generate(1, spec));
    }
}
