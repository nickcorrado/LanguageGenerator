namespace LanguageGenerator.Tests;

//the settings of what nouns and verbs inflect for, and of pronouns: kept as the seed drew them where
//they already match, and written in only where that needs no new forms
public class InflectionSettingTests
{
    [Fact]
    public void Generate_SettingsTheSeedAlreadyHas_KeepItsLanguage()
    {
        var free = Generator.Generate(3, LanguageSpec.Free);
        var spec = LanguageSpec.Free
            .Fix(Settings.Tenses, Settings.Tenses.Get(Settings.Tenses.From(free)))
            .Fix(Settings.FirstPersonPlural, free.Pronouns.FirstPersonPlural);

        var language = Generator.Generate(3, spec);

        static string Spelled(IEnumerable<Phoneme> form) => string.Concat(form.Select(p => p.IpaSymbol));
        static IEnumerable<string> Markers(Paradigm p) => p.Slots.SelectMany(s => s.Exponents.Select(e => Spelled(e.Exponent.Form)));
        static IEnumerable<string> Pronouns(PronounSystem p) => p.Forms.Select(f => $"{f.Key.Gloss} {Spelled(f.Value.Root.Form)}");
        Assert.Equal(Markers(free.Paradigms.Verbs), Markers(language.Paradigms.Verbs));
        Assert.Equal(Pronouns(free.Pronouns), Pronouns(language.Pronouns));
    }

    [Fact]
    public void Write_DropsSubjects_KeepsTheForms()
    {
        var drawn = GeneratedLanguages.Sample[0].Pronouns;

        var written = Settings.DropsSubjects.Write(drawn, [!drawn.DropsSubjects]);

        Assert.Equal(!drawn.DropsSubjects, written.DropsSubjects);
        Assert.Same(drawn.Forms, written.Forms);
    }

    [Fact]
    public void Write_ValueNeedingNewForms_SaysItCant()
    {
        var language = GeneratedLanguages.Sample[0];
        var other = language.Pronouns.FirstPersonPlural == FirstPersonPlural.Plain ? FirstPersonPlural.InclusiveExclusive : FirstPersonPlural.Plain;

        Assert.Contains("can't be written in", Assert.Throws<NoFormException>(() => Settings.FirstPersonPlural.Write(language.Pronouns, [other])).Message);
        Assert.Contains("can't be written in", Assert.Throws<NoFormException>(() => Settings.VerbAgreement.Write(Settings.VerbAgreement.From(language), [!language.Paradigms.Verbs.Categories.Has<Person>()])).Message);
    }

    /*
      values too rare together for any draw of a whole paradigm to have them all, so its steps are
      drawn one at a time, and values that leave the classes an affix to differ in only if an earlier
      stage draws one: a case, a singular that's marked, or a language that mutates
     */
    [Theory]
    [InlineData("""{ "noun-number": "SingularDualPlural", "plural-process": "Ablaut", "declensions": 5, "plural-stem": true }""")]
    [InlineData("""{ "tense": "PresentPastFuture", "verb-agreement": true, "imperfective-reduplication": true, "conjugations": 5, "verb-stems": "TenseAndAspect" }""")]
    [InlineData("""{ "noun-number": "SingularPlural", "plural-process": "Reduplication", "declensions": 5 }""")]
    [InlineData("""{ "noun-number": "SingularPlural", "plural-process": ["Reduplication", "Mutation"], "declensions": 2, "alignment": "None" }""")]
    [InlineData("""{ "fusion": "Ablaut", "tense": "PresentPast", "aspect": false, "verb-agreement": false, "conjugations": 4 }""")]
    public void Generate_ParadigmValuesRarelyDrawnTogether_MeetsThem(string json)
    {
        var spec = SpecFile.Parse(json);

        Assert.All(Enumerable.Range(0, 12).AsParallel().AsOrdered().Select(seed => Generator.Generate(seed, spec)), language =>
        {
            SpecTests.AssertMeets(language, spec);
            RelatedStageTests.AssertKeepsTheRules(language);
        });
    }
}
