namespace LanguageGenerator.Tests;

//honorifics for whoever's spoken of, as Korean -si- and Hindi's plural for one respected person mark them, and the humble 'I'
public class ReferentHonorificTests
{
    //by power, so someone above the speaker is honored and anyone else isn't, with no verbs' words of their own, which take the affix's place
    private static Language With(Func<LanguageSpec, LanguageSpec> more) =>
        GeneratedLanguages.With(s => more(s.Fix(Settings.AddressRule, AddressRule.ByPower).Fix(Settings.PolitePronouns, PoliteDegrees.None).Fix(Settings.PoliteVerbs, PoliteDegrees.None)
            .Fix(Settings.HonorificVerbs, 0).Fix(Settings.HumbleVerbs, 0)));

    private static Language WithVerbAffix() => With(s => s.Fix(Settings.SubjectHonorific, SubjectHonorificMarking.Affix).Fix(Settings.NounHonorific, NounHonorificMarking.None));

    private static IReadOnlyList<Word> Words(Language language, string gloss) =>
        [.. Syntax.Realize(language, Assert.Single(ClauseFile.Parse($"x\n  {gloss}")).Utterance, "x").Words.Select(w => w.Word)];

    private static string Glosses(Language language, string gloss) =>
        string.Join(" ", Syntax.Realize(language, Assert.Single(ClauseFile.Parse($"x\n  {gloss}")).Utterance, "x").Words.Select(w => w.Gloss));

    private static int Count(string glosses, string gloss) => glosses.Split([' ', '-', '=', '.', '[', ']'], StringSplitOptions.RemoveEmptyEntries).Count(g => g == gloss);

    private static Word WordOf(Language language, string gloss, Root root) => Words(language, gloss).Single(w => w.Root == root);

    private static string VerbGloss(Language language, string gloss, string verb) => WordOf(language, gloss, language.WordCoiner.Verb(verb).Root).Gloss;

    [Fact]
    public void Realize_HonoredSubject_TakesTheVerbsAffixNextToItsRoot()
    {
        var language = WithVerbAffix();

        var verb = WordOf(language, "sleep.PST  subject:(woman.DEF standing:above.distant)  hearer:below.close", language.WordCoiner.Verb("sleep").Root);
        var morphemes = verb.Morphemes.ToList();

        Assert.Equal(1, Math.Abs(morphemes.FindIndex(m => m.Gloss == "HON") - morphemes.FindIndex(m => m.Value is Root)));
        Assert.Equal(0, Count(Glosses(language, "sleep.PST  subject:woman.DEF  hearer:below.close"), "HON"));
        Assert.Equal(0, Count(Glosses(language, "sleep.PST  subject:(woman.DEF standing:below.distant)  hearer:below.close"), "HON"));
    }

    [Fact]
    public void Realize_You_IsHonoredAsTheHearerStands_AndINever()
    {
        var language = WithVerbAffix();

        Assert.Equal(1, Count(Glosses(language, "sleep  subject:2SG  hearer:above.distant"), "HON"));
        Assert.Equal(0, Count(Glosses(language, "sleep  subject:2SG  hearer:below.close"), "HON"));
        Assert.Equal(0, Count(Glosses(language, "sleep  subject:1SG  hearer:above.distant"), "HON"));
    }

    [Fact]
    public void Realize_ClauseInsideAnother_TakesItsOwnSubjectsHonor()
    {
        var language = WithVerbAffix();

        Assert.Equal(1, Count(Glosses(language, "see  subject:1SG  object:(man.DEF standing:above.distant relative:[sleep  subject:_])  hearer:below.close"), "HON"));
        Assert.Equal(1, Count(Glosses(language, "sleep.PST  subject:1SG  hearer:below.close\n  when  walk.PST  subject:(woman.DEF standing:above.distant)"), "HON"));
    }

    [Fact]
    public void Realize_ThingsJoined_AreHonoredIfEveryOneIs()
    {
        var language = WithVerbAffix();

        Assert.Equal(1, Count(Glosses(language, "sleep  subject:(and (king.DEF standing:above.distant) (queen.DEF standing:above.distant))  hearer:below.close"), "HON"));
        Assert.Equal(0, Count(Glosses(language, "sleep  subject:(and (king.DEF standing:above.distant) dog.DEF)  hearer:below.close"), "HON"));
    }

    [Fact]
    public void Realize_HonorificPlural_AgreesAsAPluralWithASingularNoun()
    {
        var language = With(s => s.Fix(Settings.SubjectHonorific, SubjectHonorificMarking.Plural).Fix(Settings.NounHonorific, NounHonorificMarking.None)
            .Fix(Settings.VerbAgreement, true).Fix(Settings.NounNumber, NounNumber.SingularPlural));
        var honored = "sleep  subject:(woman.DEF standing:above.distant)  hearer:below.close";

        Assert.Equal(VerbGloss(language, "sleep  subject:woman.PL.DEF  hearer:below.close", "sleep"), VerbGloss(language, honored, "sleep"));
        Assert.NotEqual(VerbGloss(language, "sleep  subject:woman.DEF  hearer:below.close", "sleep"), VerbGloss(language, honored, "sleep"));
        Assert.DoesNotContain("PL", WordOf(language, honored, language.WordCoiner.Noun("woman").Root).Gloss);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void Realize_PredicateOfAnHonoredSubject_AgreesByFormOrMeaning(bool byMeaning, bool plural)
    {
        var language = With(s => s.Fix(Settings.SubjectHonorific, SubjectHonorificMarking.Plural).Fix(Settings.NounHonorific, NounHonorificMarking.None)
            .Fix(Settings.PolitePredicatesByMeaning, byMeaning).Fix(Settings.AdjectiveAgreement, AdjectiveAgreement.Agreement)
            .Fix(Settings.PredicativeAdjectives, PredicativeAdjectives.Nonverbal).Fix(Settings.NounNumber, NounNumber.SingularPlural));

        var big = WordOf(language, "be  subject:(woman.DEF standing:above.distant)  adjective:big  hearer:below.close", language.WordCoiner.Adjective("big").Root);

        //the singular is often unmarked, so only the plural shows
        Assert.Equal(plural, big.Gloss.Contains("PL"));
    }

    [Fact]
    public void Realize_HonoredPronounFromThePlural_IsThePluralsFormGlossedForOne()
    {
        var language = With(s => s.Fix(Settings.HonoredPronoun, HonoredSource.ThirdPlural).Fix(Settings.SubjectHonorific, SubjectHonorificMarking.None)
            .Fix(Settings.DropsSubjects, false).Fix(Settings.VerbAgreement, true));
        var honored = "sleep  subject:(3SG.F standing:above.distant)  hearer:below.close";

        var pronoun = Words(language, honored).Single(w => w.Root?.Meaning == "3SG.HON");
        Assert.Equal(language.Pronouns.For(new PronounForm(Person.Third, Number.Plural)).Root.Form, pronoun.Root!.Form);
        Assert.Equal(VerbGloss(language, "sleep  subject:3PL  hearer:below.close", "sleep"), VerbGloss(language, honored, "sleep"));
        Assert.DoesNotContain(Words(language, "sleep  subject:3SG.F  hearer:below.close"), w => w.Root?.Meaning == "3SG.HON");
    }

    [Fact]
    public void Realize_HonoredPronounOfItsOwn_AgreesAsOne()
    {
        var language = With(s => s.Fix(Settings.HonoredPronoun, HonoredSource.OwnForm).Fix(Settings.SubjectHonorific, SubjectHonorificMarking.None)
            .Fix(Settings.DropsSubjects, false).Fix(Settings.VerbAgreement, true));
        var honored = "sleep  subject:(3SG.F standing:above.distant)  hearer:below.close";

        Assert.Contains(Words(language, honored), w => w.Root?.Meaning == "3SG.HON");
        Assert.Equal(VerbGloss(language, "sleep  subject:3SG.F  hearer:below.close", "sleep"), VerbGloss(language, honored, "sleep"));
    }

    [Fact]
    public void Realize_NounsAffix_GoesOnTheHonored_AndOnWhosCalled()
    {
        var language = With(s => s.Fix(Settings.NounHonorific, NounHonorificMarking.Affix).Fix(Settings.SubjectHonorific, SubjectHonorificMarking.None));

        Assert.Contains("HON", WordOf(language, "sleep  subject:(woman.DEF standing:above.distant)  hearer:below.close", language.WordCoiner.Noun("woman").Root).Gloss);
        Assert.Equal(1, Count(Glosses(language, "sleep  subject:(dog.DEF possessor:(king.DEF standing:above.distant))  hearer:below.close"), "HON"));
        Assert.Contains("HON", WordOf(language, "sleep  subject:dog.DEF  addressee:marta  hearer:above.distant", language.WordCoiner.Noun("marta").Root).Gloss);
        Assert.Equal(0, Count(Glosses(language, "sleep  subject:dog.DEF  addressee:marta  hearer:below.close"), "HON"));
    }

    [Fact]
    public void Realize_Title_IsAWordBesideTheHonoredNoun()
    {
        var language = With(s => s.Fix(Settings.NounHonorific, NounHonorificMarking.Title).Fix(Settings.SubjectHonorific, SubjectHonorificMarking.None));
        var words = Words(language, "sleep  subject:(woman.DEF standing:above.distant)  hearer:below.close").ToList();

        var title = words.FindIndex(w => w.Gloss == "HON");
        var woman = words.FindIndex(w => w.Root == language.WordCoiner.Noun("woman").Root);
        Assert.Equal(1, Math.Abs(title - woman));
    }

    [Fact]
    public void Realize_HumbleI_IsSaidToAnHonoredHearerOnly()
    {
        var language = With(s => s.Fix(Settings.HumblePronoun, HumbleSource.OwnForm).Fix(Settings.DropsSubjects, false));

        Assert.Contains(Words(language, "sleep  subject:1SG  hearer:above.distant"), w => w.Root?.Meaning == "1SG.HUMB");
        Assert.DoesNotContain(Words(language, "sleep  subject:1SG  hearer:below.close"), w => w.Root?.Meaning == "1SG.HUMB");
        Assert.DoesNotContain(Words(language, "sleep  subject:1SG  hearer:general"), w => w.Root?.Meaning == "1SG.HUMB");
        Assert.Contains(Words(language, "sleep  subject:1PL  hearer:above.distant"), w => w.Root?.Meaning == "1PL.HUMB");
        Assert.DoesNotContain(Words(language, "sleep  subject:1PL.INCL  hearer:above.distant"), w => w.Root?.Meaning == "1PL.HUMB");
    }

    [Fact]
    public void Realize_HumbleIFromANoun_AgreesAsAThirdPerson()
    {
        var language = With(s => s.Fix(Settings.HumblePronoun, HumbleSource.Noun).Fix(Settings.DropsSubjects, false).Fix(Settings.VerbAgreement, true));

        Assert.Equal(VerbGloss(language, "sleep  subject:3SG  hearer:above.distant", "sleep"), VerbGloss(language, "sleep  subject:1SG  hearer:above.distant", "sleep"));
    }

    [Fact]
    public void Realize_NoHonorifics_SaysEveryoneTheSame()
    {
        var language = With(s => s.Fix(Settings.HonoredPronoun, HonoredSource.None).Fix(Settings.SubjectHonorific, SubjectHonorificMarking.None)
            .Fix(Settings.NounHonorific, NounHonorificMarking.None).Fix(Settings.HumblePronoun, HumbleSource.None));

        Assert.Equal(Glosses(language, "sleep  subject:(3SG.F standing:above.distant)  hearer:above.distant"), Glosses(language, "sleep  subject:3SG.F  hearer:above.distant"));
        Assert.Equal(Glosses(language, "sleep  subject:(woman.DEF standing:above.distant)  hearer:above.distant"), Glosses(language, "sleep  subject:woman.DEF  hearer:above.distant"));
        Assert.Equal(Glosses(language, "sleep  subject:1SG  hearer:above.distant"), Glosses(language, "sleep  subject:1SG  hearer:below.close"));
    }

    [Fact]
    public void Write_Honorifics_DropsThemButMakesNoForms()
    {
        var all = With(s => s.Fix(Settings.HonoredPronoun, HonoredSource.ThirdPlural).Fix(Settings.SubjectHonorific, SubjectHonorificMarking.Affix)
            .Fix(Settings.NounHonorific, NounHonorificMarking.Affix).Fix(Settings.HumblePronoun, HumbleSource.OwnForm)).Politeness;
        var none = With(s => s.Fix(Settings.HonoredPronoun, HonoredSource.None).Fix(Settings.SubjectHonorific, SubjectHonorificMarking.None)
            .Fix(Settings.NounHonorific, NounHonorificMarking.None).Fix(Settings.HumblePronoun, HumbleSource.None)).Politeness;

        Assert.IsType<PlainThird>(Settings.HonoredPronoun.Write(all, [HonoredSource.None]).Honoring.Pronoun.Value);
        Assert.IsType<NoSubjectHonorific>(Settings.SubjectHonorific.Write(all, [SubjectHonorificMarking.None]).Honoring.Verb.Value);
        Assert.IsType<NoNounHonorific>(Settings.NounHonorific.Write(all, [NounHonorificMarking.None]).Honoring.Noun.Value);
        Assert.IsType<PlainI>(Settings.HumblePronoun.Write(all, [HumbleSource.None]).Humbling.Pronoun.Value);
        //the plural needs no form, so it can be written into anything
        Assert.IsType<HonorificPlural>(Settings.SubjectHonorific.Write(none, [SubjectHonorificMarking.Plural]).Honoring.Verb.Value);
        Assert.Throws<NoFormException>(() => Settings.HonoredPronoun.Write(none, [HonoredSource.ThirdPlural]));
        Assert.Throws<NoFormException>(() => Settings.SubjectHonorific.Write(none, [SubjectHonorificMarking.Affix]));
        Assert.Throws<NoFormException>(() => Settings.NounHonorific.Write(none, [NounHonorificMarking.Title]));
        Assert.Throws<NoFormException>(() => Settings.HumblePronoun.Write(none, [HumbleSource.Noun]));
    }

    [Theory]
    [InlineData("""{ "fusion": "Isolating", "subject-honorific": "Affix" }""", "subject-honorific can only be an Affix")]
    [InlineData("""{ "fusion": "Isolating", "noun-honorific": "Affix" }""", "noun-honorific can only be an Affix")]
    public void Problems_AffixesWithoutAffixes_SayWhy(string json, string problem)
    {
        var spec = SpecFile.Parse(json);

        Assert.Contains(spec.Problems(), p => p.Contains(problem));
        Assert.Throws<SpecException>(() => Generator.Generate(1, spec));
    }
}
