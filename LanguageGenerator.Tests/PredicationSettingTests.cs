namespace LanguageGenerator.Tests;

//the settings of copulas and of how adjectives predicate and agree
public class PredicationSettingTests
{
    [Fact]
    public void Generate_PredicationSettingsFixed_HaveThem()
    {
        var spec = SpecFile.Parse("""{ "predicative-adjectives": "Nonverbal", "zero-copula": true, "locational-copula": false, "adjective-agreement": "Phrasal" }""");

        Assert.All(Enumerable.Range(0, 10).Select(seed => Generator.Generate(seed, spec)), l =>
        {
            Assert.Equal(PredicativeAdjectives.Nonverbal, l.Predication.Adjectives);
            Assert.True(l.Predication.ZeroCopula);
            Assert.Null(l.Predication.LocationalCopula);
            Assert.Equal(AdjectiveAgreement.Phrasal, l.AdjectiveAgreement);
        });
    }

    [Fact]
    public void Generate_AgreeingVerbalAdjectives_AreWrittenIn()
    {
        //verbal adjectives never agree in a draw, but nothing stops them, so agreement is written in
        var spec = LanguageSpec.Free.Fix(Settings.PredicativeAdjectives, PredicativeAdjectives.Verbal).Fix(Settings.AdjectiveAgreement, AdjectiveAgreement.Agreement);

        Assert.All(Enumerable.Range(0, 5).Select(seed => Generator.Generate(seed, spec)), l =>
        {
            Assert.Equal(PredicativeAdjectives.Verbal, l.Predication.Adjectives);
            Assert.Equal(AdjectiveAgreement.Agreement, l.AdjectiveAgreement);
        });
    }

    [Fact]
    public void Generate_LocationalCopulaFixed_HasOneApartFromTheCopula()
    {
        Assert.All(Enumerable.Range(0, 10).Select(seed => Generator.Generate(seed, LanguageSpec.Free.Fix(Settings.LocationalCopula, true))), l =>
        {
            Assert.NotNull(l.Predication.LocationalCopula);
            Assert.NotEqual(l.Predication.Copula.Root.Form, l.Predication.LocationalCopula.Root.Form);
        });
    }

    [Fact]
    public void Generate_ExistentialSettingsFixed_HaveThem()
    {
        var spec = SpecFile.Parse("""{ "existential": "Own", "existential-subject": "Location", "existential-agreement": false, "negative-existential": true }""");

        Assert.All(Enumerable.Range(0, 10).Select(seed => Generator.Generate(seed, spec)), l =>
        {
            var word = Assert.IsType<OwnExistential>(l.Existential.Verb.Value).Word;
            Assert.Equal(ExistentialSubject.Location, l.Existential.Subject);
            Assert.False(l.Existential.Agrees);
            Assert.NotNull(l.Existential.Negative);
            Assert.NotEqual(l.Predication.Copula.Root.Form, word.Root.Form);
        });
    }

    [Fact]
    public void Generate_CopulaLikeVerbSettingsFixed_HaveThem()
    {
        var spec = SpecFile.Parse("""{ "becoming": "Affix", "sense-verbs": 3 }""");

        Assert.All(Enumerable.Range(0, 10).Select(seed => Generator.Generate(seed, spec)), l =>
        {
            Assert.NotNull(l.CopulaLikeVerbs.Inchoative);
            Assert.Equal(3, l.CopulaLikeVerbs.Senses.Count);
            static string Sounds(Lexeme word) => string.Join(" ", word.Root.Form.Select(p => p.IpaSymbol));
            Assert.DoesNotContain(Sounds(l.Predication.Copula), l.CopulaLikeVerbs.Words.Select(Sounds));
        });
    }

    [Theory]
    [InlineData(PredicativePossession.Have)]
    [InlineData(PredicativePossession.Genitive)]
    public void Generate_PredicativePossessionFixed_HasIt_AndHaveOnlyWithIt(PredicativePossession possession)
    {
        Assert.All(Enumerable.Range(0, 10).Select(seed => Generator.Generate(seed, LanguageSpec.Free.Fix(Settings.PredicativePossession, possession))), l =>
        {
            Assert.Equal(possession, l.PredicativePossession);
            Assert.Equal(possession == PredicativePossession.Have, l.Vocabulary.Words.Any(x => x.Root.Meaning == Language.HaveMeaning));
        });
    }

    [Fact]
    public void Write_Existential_KeepsHaveFromWhatsSaidToBeAsItsSubject()
    {
        var have = new Existential(new HaveExistential(), ExistentialSubject.None, false, null);
        var pivot = new Existential(new LocationalExistential(), ExistentialSubject.Pivot, true, null);

        Assert.Throws<NoFormException>(() => Settings.ExistentialVerb.Write(pivot, [ExistentialVerbKind.Have]));
        Assert.Throws<NoFormException>(() => Settings.ExistentialSubject.Write(have, [ExistentialSubject.Pivot]));
        Assert.Throws<NoFormException>(() => Settings.ExistentialAgreement.Write(have, [true]));
        Assert.Throws<NoFormException>(() => Settings.ExistentialAgreement.Write(pivot, [false]));
        Assert.Equal(ExistentialVerbKind.Have, Settings.ExistentialVerb.Write(pivot with { Subject = ExistentialSubject.Location, Agrees = false }, [ExistentialVerbKind.Have]).Kind);
    }

    [Fact]
    public void Write_ExistentialWords_AreTakenAwayButNeverMade()
    {
        var with = GeneratedLanguages.Sample.Select(l => l.Existential).First(e => e.Verb.Value is OwnExistential && e.Negative is not null);
        var without = with with { Verb = new LocationalExistential(), Negative = null };

        Assert.Equal(ExistentialVerbKind.Locational, Settings.ExistentialVerb.Write(with, [ExistentialVerbKind.Locational]).Kind);
        Assert.Null(Settings.NegativeExistential.Write(with, [false]).Negative);
        Assert.Throws<NoFormException>(() => Settings.ExistentialVerb.Write(without, [ExistentialVerbKind.Own]));
        Assert.Throws<NoFormException>(() => Settings.NegativeExistential.Write(without, [true]));
    }

    [Fact]
    public void Write_LocationalCopula_IsTakenAwayButNeverMade()
    {
        var with = GeneratedLanguages.Sample.Select(l => l.Predication).First(p => p.LocationalCopula is not null);
        var without = with with { LocationalCopula = null };

        Assert.Null(Settings.LocationalCopula.Write(with, [false]).LocationalCopula);
        Assert.Contains("can't be written in", Assert.Throws<NoFormException>(() => Settings.LocationalCopula.Write(without, [true])).Message);
    }
}
