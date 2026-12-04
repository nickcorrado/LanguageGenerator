using static LanguageGenerator.Tests.Clauses;
using static LanguageGenerator.Tests.Sentences;

namespace LanguageGenerator.Tests;

//Dixon's copula-like verbs, which say what their subject is as be does, as in 'the moss grows thicker' and 'you look terrible'
public class CopulaLikeVerbTests
{
    private static Sentence Parsed(string gloss) => Stated(Assert.Single(ClauseFile.Parse($"x\n  {gloss}  hearer:below.close")).Utterance);

    private static ClauseFormatException Error(string gloss) => Assert.Throws<ClauseFormatException>(() => ClauseFile.Parse($"x\n  {gloss}  hearer:below.close"));

    private static Rendering Say(Language language, string gloss) => Syntax.Realize(language, Assert.Single(ClauseFile.Parse($"x\n  {gloss}  hearer:below.close")).Utterance, "x");

    private static IReadOnlyList<string> Roots(Rendering sentence) => [.. sentence.Words.Select(w => w.Word.Root?.Meaning).OfType<string>()];

    private static IReadOnlyList<string> Glosses(Rendering sentence) => [.. sentence.Words.SelectMany(w => w.Gloss.Split('-', '.', '=', '[', ']'))];

    public static TheoryData<string, object, Type> Copular => new()
    {
        { "become  subject:moss.DEF  adjective:thick.CMPR", new Becoming(), typeof(Adjective) },
        { "remain.FUT  subject:2SG  location.in:circle.DEF", new Remaining(), typeof(Oblique) },
        { "seem  subject:3SG.N  noun:fool", new Appearing(null, null), typeof(NounPhrase) },
        { "look  subject:2SG  adjective:terrible", new Appearing(Sense.Sight, null), typeof(Adjective) },
        { "taste  subject:3SG.N  like:(boot.NDF wet)", new Appearing(Sense.Taste, null), typeof(Oblique) },
        { "be  subject:3SG.F  like:(mother possessor:3SG.F)", new Plain(), typeof(Oblique) },
    };

    [Theory]
    [MemberData(nameof(Copular))]
    public void Parse_CopularVerb_SaysWhatItsSubjectIsWithItsCopula(string gloss, object copula, Type attribute)
    {
        var being = PredicateOf<Being>(Parsed(gloss));

        Assert.Equal(copula, being.Copula.Value);
        Assert.IsType(attribute, being.Attribute.Value);
    }

    [Fact]
    public void Parse_Likeness_IsTheSimilative()
    {
        var likeness = Assert.IsType<Oblique>(PredicateOf<Being>(Parsed("smell  subject:3SG.M  like:beer")).Attribute.Value);

        Assert.Equal(Role.Similative, likeness.Role);
    }

    [Theory]
    [InlineData("look  subject:2SG  object:map.DEF")]
    [InlineData("look  subject:2SG")]
    [InlineData("smell  subject:dog.DEF  object:bread")]
    [InlineData("remain  subject:3PL")]
    public void Parse_CopulaLikeVerbSayingNothingOfItsSubject_IsAVerbLikeAnyOther(string gloss)
    {
        PredicateOf<Doing>(Parsed(gloss));
    }

    [Theory]
    [InlineData("look  subject:2SG  adjective:pale  location:house", "look can't take a location yet")]
    [InlineData("become  subject:dog  adjective:big  location:house", "become says one thing of its subject")]
    [InlineData("taste  subject:3SG.N  adjective:bad  like:boot", "taste says one thing of its subject")]
    [InlineData("remain  subject:dog  adjective:big  instrument:stick", "remain can't take an instrument yet")]
    [InlineData("seem.PASS  subject:dog  adjective:big", "seem can't be passive where it says what its subject is")]
    [InlineData("seem  subject:dog  object:cat  adjective:big", "seem has no object where it says what its subject is")]
    public void Parse_CopulaLikeMistakes_SayWhat(string gloss, string message)
    {
        Assert.Contains(message, Error(gloss).Message);
    }

    [Fact]
    public void Realize_CopulaLikeVerb_IsNeverDropped()
    {
        var language = GeneratedLanguages.With(s => s.Fix(Settings.ZeroCopula, true).Fix(Settings.PredicativeAdjectives, PredicativeAdjectives.Nonverbal)
            .Fix(Settings.Becoming, BecomingMarking.Verb).Fix(Settings.LocationalCopula, false));

        Assert.DoesNotContain("COP", Roots(Say(language, "be  subject:dog  adjective:big")));
        Assert.Contains("become", Roots(Say(language, "become  subject:dog  adjective:big")));
        Assert.Contains("remain", Roots(Say(language, "remain  subject:dog  location:house")));
        Assert.Contains("seem", Roots(Say(language, "seem  subject:dog  like:cat")));
    }

    [Fact]
    public void Realize_InchoativeAffix_MakesAVerbOfTheAdjectiveButNotOfANoun()
    {
        var language = GeneratedLanguages.With(s => s.Inflecting().Fix(Settings.Becoming, BecomingMarking.Affix));

        var adjective = Say(language, "become.PST  subject:dog  adjective:big");
        var noun = Say(language, "become.PST  subject:dog  noun:person");

        Assert.DoesNotContain("become", Roots(adjective));
        Assert.Contains("INCH", Glosses(adjective));
        Assert.Contains("become", Roots(noun));
        Assert.DoesNotContain("INCH", Glosses(noun));
    }

    [Fact]
    public void Realize_VerbalAdjectiveAfterACopulaLikeVerb_IsSaidBesideIt()
    {
        var language = GeneratedLanguages.With(s => s.Fix(Settings.PredicativeAdjectives, PredicativeAdjectives.Verbal).Fix(Settings.SenseVerbs, 1));
        var sentence = Say(language, "look.PST  subject:dog  adjective:big");
        var big = sentence.Words[IndexOf(sentence, "big")];

        Assert.Contains("look", Roots(sentence));
        //the copula-like verb takes the tense, and the adjective nothing
        Assert.Equal(big.Word.Root!.Meaning, big.Gloss);
    }

    [Fact]
    public void Appear_SensesBelowTheVerbs_ShareTheLowestButSights()
    {
        var verbs = GeneratedLanguages.With(s => s.Fix(Settings.SenseVerbs, 5)).CopulaLikeVerbs;
        CopulaLikeVerbs With(int count) => verbs with { Senses = [.. verbs.Senses.Take(count)] };
        string Meaning(int count, Sense? sense) => With(count).Appear(sense).Root.Meaning;

        Assert.Equal(["look", "sound", "feel", "smell", "taste"], Enum.GetValues<Sense>().Select(s => Meaning(5, s)));
        Assert.Equal(["look", "sound", "sound", "sound", "sound"], Enum.GetValues<Sense>().Select(s => Meaning(2, s)));
        Assert.Equal(["look", "seem", "seem", "seem", "seem"], Enum.GetValues<Sense>().Select(s => Meaning(1, s)));
        Assert.All(Enum.GetValues<Sense>(), s => Assert.Equal("seem", Meaning(0, s)));
        Assert.Equal("seem", Meaning(5, null));
    }

    [Fact]
    public void Realize_ComparisonWithACopulaLikeVerb_SaysTheVerb()
    {
        const string warmer = "feel  subject:3SG.N  adjective:warm.CMPR  standard:[feel.ADVS  subject:3SG.N  adjective:_]";

        Assert.All(Enumerable.Range(0, 10).Select(seed => Generator.Generate(seed, LanguageSpec.Free)), l =>
            Assert.Contains(l.CopulaLikeVerbs.Appear(Sense.Touch).Root.Meaning, Roots(Say(l, warmer))));
    }
}
