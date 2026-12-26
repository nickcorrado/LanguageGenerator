namespace LanguageGenerator.Tests;

//the settings of imperatives and prohibitives, and how an imperative is written in from the forms
//a draw has
public class CommandSettingTests
{
    [Theory]
    [InlineData(ImperativeKind.None)]
    [InlineData(ImperativeKind.SingularOnly)]
    [InlineData(ImperativeKind.PluralOnly)]
    [InlineData(ImperativeKind.OneForBoth)]
    public void Write_ImperativesFromTwoOfTheirOwn_ReuseTheirForms(ImperativeKind forms)
    {
        var drawn = GeneratedLanguages.Sample.Select(l => l.Commands).First(c => Settings.Imperatives.Get(c) == ImperativeKind.SingularAndPlural);

        var written = Settings.Imperatives.Write(drawn, [forms]);

        Assert.Equal(forms, Settings.Imperatives.Get(written));
        static IReadOnlyList<Phoneme>[] Forms(Commands commands) => [.. new[] { commands.Imperatives.Singular, commands.Imperatives.Plural }
            .OfType<ImperativeMarker>().Select(m => m.Value is Exponent e ? e.Marker.Form : [])];
        Assert.All(Forms(written), form => Assert.Contains(Forms(drawn), f => f.SequenceEqual(form)));
    }

    [Fact]
    public void Write_TwoImperativesFromOne_SaysItCant()
    {
        var drawn = GeneratedLanguages.Sample.Select(l => l.Commands).First(c => Settings.Imperatives.Get(c) == ImperativeKind.OneForBoth);

        Assert.Contains("can't be written in", Assert.Throws<NoFormException>(() => Settings.Imperatives.Write(drawn, [ImperativeKind.SingularAndPlural])).Message);
    }

    [Fact]
    public void Problems_ProhibitiveUsingAnImperativeThatsMissing_SaysWhy()
    {
        var spec = SpecFile.Parse("""{ "imperatives": "None", "prohibitive-uses-imperative": true }""");

        Assert.Contains(spec.Problems(), p => p.Contains("imperatives can't be None"));
    }

    [Theory]
    [InlineData("SingularOnly")]
    [InlineData("None")]
    public void Problems_HortativesLikeAnImperativeThatsMissing_SayWhy(string imperatives)
    {
        var spec = SpecFile.Parse($$"""{ "imperatives": "{{imperatives}}", "hortatives": "LikeImperative" }""");

        Assert.Contains(spec.Problems(), p => p.Contains("imperative for both numbers"));
        Assert.Throws<SpecException>(() => Generator.Generate(1, spec));
    }
}
