using static LanguageGenerator.Tests.Sentences;

namespace LanguageGenerator.Tests;

//saying that something is, as in 'there is a dog in the house', with each language's existential
public class ExistentialTests
{
    private static Language With(ExistentialVerbKind verb, ExistentialSubjectKind subject, Func<LanguageSpec, LanguageSpec>? more = null) =>
        GeneratedLanguages.With(s => (more ?? (x => x))(s.Fix(Settings.ExistentialVerb, verb).Fix(Settings.ExistentialSubject, subject)));

    private static Rendering Say(Language language, string gloss) => Syntax.Realize(language, Assert.Single(ClauseFile.Parse($"x\n  {gloss}")).Utterance, "x");

    private static IReadOnlyList<string> Roots(Rendering sentence) => [.. sentence.Words.Select(w => w.Word.Root?.Meaning).OfType<string>()];

    private static string GlossOf(Rendering sentence, string meaning) => sentence.Words[IndexOf(sentence, meaning)].Gloss;

    private static int VerbIndex(Rendering sentence) => sentence.Words.ToList().FindIndex(w => w.Word.Root?.Meaning is "be.at" or "COP" or "have" or "EXIST" or "NEG.EXIST");

    private const string DogInHouse = "exist.PST  subject:dog  location:house  hearer:below.close";

    [Theory]
    [InlineData(ExistentialVerbKind.Have, "have")]
    [InlineData(ExistentialVerbKind.Own, "EXIST")]
    public void Realize_Existential_SaysItsVerb(ExistentialVerbKind verb, string meaning)
    {
        var language = With(verb, ExistentialSubjectKind.None);

        Assert.Contains(meaning, Roots(Say(language, DogInHouse)));
    }

    [Fact]
    public void Realize_LocationalExistential_IsTheVerbThatSaysWhere()
    {
        var own = With(ExistentialVerbKind.Locational, ExistentialSubjectKind.Pivot, s => s.Fix(Settings.LocationalCopula, true));
        var shared = With(ExistentialVerbKind.Locational, ExistentialSubjectKind.Pivot, s => s.Fix(Settings.LocationalCopula, false));

        Assert.Contains("be.at", Roots(Say(own, DogInHouse)));
        Assert.Contains("COP", Roots(Say(shared, DogInHouse)));
    }

    [Theory]
    [InlineData(ConstituentWordOrder.SVO)]
    [InlineData(ConstituentWordOrder.SOV)]
    public void Realize_PlaceInTheSubjectsPlace_PutsWhatIsInTheObjects(ConstituentWordOrder order)
    {
        var language = With(ExistentialVerbKind.Own, ExistentialSubjectKind.Location, s => s.Fix(Settings.ConstituentOrder, order));
        var sentence = Say(language, DogInHouse);
        var (house, dog, verb) = (IndexOf(sentence, "house"), IndexOf(sentence, "dog"), VerbIndex(sentence));

        Assert.True(house < dog && house < verb);
        Assert.Equal(order == ConstituentWordOrder.SVO, verb < dog);
    }

    [Theory]
    [InlineData(ExistentialSubjectKind.None)]
    [InlineData(ExistentialSubjectKind.There)]
    [InlineData(ExistentialSubjectKind.It)]
    public void Realize_NothingOrAnExpletiveInTheSubjectsPlace_PutsWhatIsInTheObjects(ExistentialSubjectKind subject)
    {
        var language = With(ExistentialVerbKind.Own, subject, s => s.Fix(Settings.ConstituentOrder, ConstituentWordOrder.SVO).Fix(Settings.DropsSubjects, false));
        var sentence = Say(language, "exist.PST  subject:dog  hearer:below.close");
        var verb = VerbIndex(sentence);

        Assert.True(verb < IndexOf(sentence, "dog"));
        Assert.Equal(subject == ExistentialSubjectKind.None ? 0 : 1, verb);
    }

    [Fact]
    public void Realize_WhatIsInPivotOrder_IsTheSubject()
    {
        var language = With(ExistentialVerbKind.Own, ExistentialSubjectKind.Pivot, s => s.Fix(Settings.ConstituentOrder, ConstituentWordOrder.SVO));
        var sentence = Say(language, DogInHouse);

        Assert.True(IndexOf(sentence, "dog") < VerbIndex(sentence));
    }

    [Theory]
    [InlineData(ExistentialVerbKind.Have, "see.PST  subject:cat  object:dog  hearer:below.close")]
    [InlineData(ExistentialVerbKind.Own, "sleep.PST  subject:dog  hearer:below.close")]
    public void Realize_WhatIs_TakesTheObjectsCaseWithHave_AndTheSubjectsOtherwise(ExistentialVerbKind verb, string like)
    {
        var language = With(verb, ExistentialSubjectKind.None, s => s.Inflecting().Fix(Settings.Alignment, MorphosyntacticAlignment.NominativeAccusative));
        var subject = GlossOf(Say(language, "sleep.PST  subject:dog  hearer:below.close"), "dog");
        var @object = GlossOf(Say(language, "see.PST  subject:cat  object:dog  hearer:below.close"), "dog");

        //the language tells them apart, or this would say nothing
        Assert.NotEqual(subject, @object);
        Assert.Equal(GlossOf(Say(language, like), "dog"), GlossOf(Say(language, DogInHouse), "dog"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Realize_Existential_AgreesWithWhatIsOnlyWhereItAgrees(bool agrees)
    {
        var language = With(ExistentialVerbKind.Own, ExistentialSubjectKind.None, s => s.Inflecting().Fix(Settings.VerbAgreement, true).Fix(Settings.ExistentialAgreement, agrees));
        var one = Say(language, "exist.PST  subject:dog  hearer:below.close");
        var many = Say(language, "exist.PST  subject:dog.PL  hearer:below.close");

        Assert.Equal(agrees, GlossOf(one, "EXIST") != GlossOf(many, "EXIST"));
    }

    [Fact]
    public void Realize_NegatedExistential_TakesTheNegativeExistentialInPlaceOfVerbAndNegation()
    {
        var language = With(ExistentialVerbKind.Own, ExistentialSubjectKind.None, s => s.Fix(Settings.NegativeExistential, true));
        var sentence = Say(language, "exist.PST.NEG  subject:dog  location:house  hearer:below.close");

        Assert.Contains("NEG.EXIST", Roots(sentence));
        Assert.DoesNotContain("EXIST", Roots(sentence));
        Assert.DoesNotContain(sentence.Words, w => w.Gloss.GlossParts().Contains("NEG") && w.Word.Root?.Meaning != "NEG.EXIST");
    }

    [Fact]
    public void Realize_NegatedExistentialWithNoWordOfItsOwn_IsNegatedAsAnyVerb()
    {
        var language = With(ExistentialVerbKind.Own, ExistentialSubjectKind.None, s => s.Fix(Settings.NegativeExistential, false));
        var sentence = Say(language, "exist.PST.NEG  subject:dog  location:house  hearer:below.close");

        Assert.Contains("EXIST", Roots(sentence));
        Assert.Contains(sentence.Words, w => w.Gloss.GlossParts().Contains("NEG"));
    }

    [Fact]
    public void Realize_NegativeIndefinite_TakesTheNegativeExistential()
    {
        var language = With(ExistentialVerbKind.Own, ExistentialSubjectKind.None, s => s.Fix(Settings.NegativeExistential, true)
            .Fix(Settings.NegativeIndefiniteNegation, NegativeIndefiniteNegation.Always).Fix(Settings.IndefinitePronouns, IndefinitePronouns.Special));

        Assert.Contains("NEG.EXIST", Roots(Say(language, "exist  subject:nobody  location:house  hearer:below.close")));
    }

    [Fact]
    public void Realize_LocationalExistential_IsLeftOutWhereTheCopulaThatSaysWhereIs()
    {
        var language = With(ExistentialVerbKind.Locational, ExistentialSubjectKind.Location, s => s.Fix(Settings.LocationalCopula, false).Fix(Settings.ZeroCopula, true)
            .Fix(Settings.PoliteVerbs, PoliteDegrees.None));

        Assert.Equal(-1, VerbIndex(Say(language, "exist  subject:dog  location:house  hearer:below.close")));
        Assert.NotEqual(-1, VerbIndex(Say(language, DogInHouse)));
    }

    [Fact]
    public void Realize_OwnExistential_IsNeverLeftOut()
    {
        var language = With(ExistentialVerbKind.Own, ExistentialSubjectKind.Location, s => s.Fix(Settings.ZeroCopula, true));

        Assert.Contains("EXIST", Roots(Say(language, "exist  subject:dog  location:house  hearer:below.close")));
    }

    [Theory]
    [InlineData(ExistentialVerbKind.Locational)]
    [InlineData(ExistentialVerbKind.Have)]
    [InlineData(ExistentialVerbKind.Own)]
    public void Realize_HonoredWhatIs_TakesTheHonorificWord(ExistentialVerbKind verb)
    {
        var language = With(verb, ExistentialSubjectKind.None, s => s.Fix(Settings.AddressRule, AddressRule.ByPower).Fix(Settings.PolitePronouns, PoliteDegrees.None)
            .Fix(Settings.PoliteVerbs, PoliteDegrees.None).Fix(Settings.HonorificVerbs, Politeness.HonorificMeanings.Count).Fix(Settings.HumbleVerbs, 0));

        Assert.Contains("exist.HON", Roots(Say(language, "exist  subject:(woman.DEF standing:above.distant)  location:house  hearer:below.close")));
        Assert.DoesNotContain("exist.HON", Roots(Say(language, "exist  subject:woman.DEF  location:house  hearer:below.close")));
    }
}
