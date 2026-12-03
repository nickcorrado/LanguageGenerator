namespace LanguageGenerator.Tests;

//honorific and humble verbs, as Korean jumusida is 'sleep' for someone honored and deurida 'give' to them
public class HonorificVerbTests
{
    //by power, so someone above the speaker is honored and anyone else isn't
    private static Language With(Func<LanguageSpec, LanguageSpec> more) =>
        GeneratedLanguages.With(s => more(s.Fix(Settings.AddressRule, AddressRule.ByPower).Fix(Settings.PolitePronouns, PoliteDegrees.None).Fix(Settings.PoliteVerbs, PoliteDegrees.None)));

    private static Language Honorific(int words) => With(s => s.Fix(Settings.HonorificVerbs, words).Fix(Settings.HumbleVerbs, 0)
        .Fix(Settings.SubjectHonorific, SubjectHonorificMarking.Affix).Fix(Settings.NounHonorific, NounHonorificMarking.None));

    private static Language Humble(HumbleReach reach) => With(s => s.Fix(Settings.HonorificVerbs, 0).Fix(Settings.HumbleVerbs, Politeness.HumbleMeanings.Count)
        .Fix(Settings.HumbleReach, reach).Fix(Settings.TargetHonorific, TargetHonorificMarking.None).Fix(Settings.NounHonorific, NounHonorificMarking.None));

    private static IReadOnlyList<Word> Words(Language language, string gloss) =>
        [.. Syntax.Realize(language, Assert.Single(ClauseFile.Parse($"x\n  {gloss}")).Utterance, "x").Words.Select(w => w.Word)];

    private static IReadOnlyList<string> Roots(Language language, string gloss) => [.. Words(language, gloss).Select(w => w.Root?.Meaning).OfType<string>()];

    private static IReadOnlyList<string> Affixes(Language language, string gloss) =>
        [.. Words(language, gloss).SelectMany(w => w.Morphemes).Where(m => m.Value is not Root).Select(m => m.Gloss)];

    [Fact]
    public void Realize_HonoredSubject_TakesTheHonorificWordAndNoAffix()
    {
        var language = Honorific(Politeness.HonorificMeanings.Count);
        var honored = "sleep  subject:(woman.DEF standing:above.distant)  hearer:below.close";

        Assert.Contains("sleep.HON", Roots(language, honored));
        Assert.DoesNotContain("HON", Affixes(language, honored));
        Assert.Contains("sleep", Roots(language, "sleep  subject:woman.DEF  hearer:below.close"));
        Assert.Contains("sleep", Roots(language, "sleep  subject:(woman.DEF standing:below.distant)  hearer:below.close"));
    }

    [Fact]
    public void Realize_VerbWithNoWordOfItsOwn_TakesTheAffix()
    {
        //only 'eat', the first on the list, has one
        var language = Honorific(1);
        var sleeps = "sleep  subject:(woman.DEF standing:above.distant)  hearer:below.close";

        Assert.Contains("sleep", Roots(language, sleeps));
        Assert.Contains("HON", Affixes(language, sleeps));
        Assert.Contains("eat.HON", Roots(language, "eat  subject:(woman.DEF standing:above.distant)  object:bread  hearer:below.close"));
    }

    [Fact]
    public void Realize_You_TakesTheHonorificWordAsTheHearerStands_AndINever()
    {
        var language = Honorific(Politeness.HonorificMeanings.Count);

        Assert.Contains("sleep.HON", Roots(language, "sleep  subject:2SG  hearer:above.distant"));
        Assert.Contains("sleep", Roots(language, "sleep  subject:2SG  hearer:below.close"));
        Assert.Contains("sleep", Roots(language, "sleep  subject:1SG  hearer:above.distant"));
        Assert.Contains("sleep.HON", Roots(language, "sleep.IMP  hearer:above.distant"));
    }

    [Fact]
    public void Realize_RelativeClause_TakesTheHonorificWordThroughItsGap()
    {
        var language = Honorific(Politeness.HonorificMeanings.Count);

        Assert.Contains("sleep.HON", Roots(language, "see  subject:1SG  object:(man.DEF standing:above.distant relative:[sleep  subject:_])  hearer:below.close"));
        Assert.Contains("sleep", Roots(language, "see  subject:1SG  object:(man.DEF relative:[sleep  subject:_])  hearer:below.close"));
    }

    [Fact]
    public void Realize_Passive_KeepsItsPlainVerb()
    {
        var language = With(s => s.Fix(Settings.HonorificVerbs, Politeness.HonorificMeanings.Count).Fix(Settings.HumbleVerbs, 0).Fix(Settings.HasPassive, true));

        var roots = Roots(language, "see.PASS  subject:(king.DEF standing:above.distant)  hearer:below.close");

        Assert.Contains("see", roots);
        Assert.DoesNotContain("see.HON", roots);
    }

    [Fact]
    public void Realize_WantFoldedIntoTheVerb_KeepsTheHonorificWord()
    {
        var language = With(s => s.Inflecting().Fix(Settings.Desiderative, DesiderativeKind.Affix).Fix(Settings.HonorificVerbs, Politeness.HonorificMeanings.Count).Fix(Settings.HumbleVerbs, 0));

        var words = Words(language, "want  subject:(woman.DEF standing:above.distant)  object:[to  sleep]  hearer:below.close");

        Assert.Contains(words, w => w.Root?.Meaning == "sleep.HON" && w.Gloss.Contains("DESID"));
    }

    [Theory]
    [InlineData("give  subject:1SG  object:bread  recipient:(woman.DEF standing:above.distant)  hearer:below.close", "give.HUMB")]
    [InlineData("see  subject:1SG  object:(king.DEF standing:above.distant)  hearer:below.close", "see.HUMB")]
    [InlineData("go  subject:1SG  goal:(king.DEF standing:above.distant)  hearer:below.close", "go.HUMB")]
    [InlineData("give  subject:(brother possessor:1SG standing:equal.close)  object:bread  recipient:(grandmother possessor:1SG standing:above.close)  hearer:below.close", "give.HUMB")]
    [InlineData("give  subject:1SG  object:bread  recipient:(woman.DEF standing:below.distant)  hearer:below.close", "give")]
    [InlineData("give  subject:(king.DEF standing:above.distant)  object:bread  recipient:(queen.DEF standing:above.distant)  hearer:below.close", "give")]
    public void Realize_ActTowardSomeoneHonored_TakesTheHumbleWord_UnlessItsSubjectIsHonoredToo(string gloss, string root)
    {
        Assert.Contains(root, Roots(Humble(HumbleReach.Target), gloss));
    }

    [Theory]
    [InlineData(HumbleReach.TargetOrHearer, "come  subject:1SG  hearer:above.distant", "come.HUMB")]
    [InlineData(HumbleReach.Target, "come  subject:1SG  hearer:above.distant", "come")]
    [InlineData(HumbleReach.TargetOrHearer, "come  subject:1SG  hearer:below.close", "come")]
    [InlineData(HumbleReach.TargetOrHearer, "come  subject:1SG  hearer:general", "come")]
    [InlineData(HumbleReach.TargetOrHearer, "come  subject:1PL.INCL  hearer:above.distant", "come")]
    [InlineData(HumbleReach.TargetOrHearer, "come  subject:3SG.F  hearer:above.distant", "come")]
    public void Realize_HumbleWordsThatDeferToTheHearer_GoOnTheSpeakersOwnActs(HumbleReach reach, string gloss, string root)
    {
        Assert.Contains(root, Roots(Humble(reach), gloss));
    }

    [Fact]
    public void Realize_TargetAffix_GoesOnAVerbWithNoHumbleWord_TowardATargetOnly()
    {
        //only 'give', the first on the list, has a word
        var language = With(s => s.Inflecting().Fix(Settings.HonorificVerbs, 0).Fix(Settings.HumbleVerbs, 1).Fix(Settings.HumbleReach, HumbleReach.TargetOrHearer)
            .Fix(Settings.SubjectHonorific, SubjectHonorificMarking.Affix).Fix(Settings.TargetHonorific, TargetHonorificMarking.Affix).Fix(Settings.NounHonorific, NounHonorificMarking.None));
        var seesTheKing = "see  subject:1SG  object:(king.DEF standing:above.distant)  hearer:below.close";
        var givesTheKing = "give  subject:1SG  object:bread  recipient:(king.DEF standing:above.distant)  hearer:below.close";

        Assert.Contains("see", Roots(language, seesTheKing));
        Assert.Contains("HUMB", Affixes(language, seesTheKing));
        Assert.Contains("give.HUMB", Roots(language, givesTheKing));
        Assert.DoesNotContain("HUMB", Affixes(language, givesTheKing));
        Assert.DoesNotContain("HUMB", Affixes(language, "see  subject:1SG  object:dog.DEF  hearer:above.distant"));
    }

    [Fact]
    public void Write_VerbWords_FromAnyDraw_ButTheAffixMakesNoForm()
    {
        var none = With(s => s.Fix(Settings.HonorificVerbs, 0).Fix(Settings.HumbleVerbs, 0).Fix(Settings.TargetHonorific, TargetHonorificMarking.None)).Politeness;

        Assert.Equal(["eat", "sleep"], Settings.HonorificVerbs.Write(none, [2]).Honoring.Words);
        Assert.Equal(["give"], Settings.HumbleVerbs.Write(none, [1]).Humbling.Words);
        Assert.Equal(HumbleReach.TargetOrHearer, Settings.HumbleReach.Write(none, [HumbleReach.TargetOrHearer]).Humbling.Reach);
        Assert.Throws<NoFormException>(() => Settings.TargetHonorific.Write(none, [TargetHonorificMarking.Affix]));
    }

    [Theory]
    [InlineData("""{ "fusion": "Isolating", "target-honorific": "Affix" }""", "target-honorific can only be an Affix where")]
    [InlineData("""{ "subject-honorific": "Plural", "target-honorific": "Affix" }""", "target-honorific can only be an Affix beside")]
    public void Problems_TargetAffixWithoutItsPlace_SaysWhy(string json, string problem)
    {
        var spec = SpecFile.Parse(json);

        Assert.Contains(spec.Problems(), p => p.Contains(problem));
        Assert.Throws<SpecException>(() => Generator.Generate(1, spec));
    }
}
