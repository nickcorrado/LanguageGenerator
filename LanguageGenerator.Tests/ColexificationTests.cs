using static LanguageGenerator.Tests.Phrases;
using static LanguageGenerator.Tests.Sentences;
using static LanguageGenerator.Tests.Clauses;

namespace LanguageGenerator.Tests;

//which meanings a language says with one word, and how a clause names a word's senses
public class ColexificationTests
{
    private static readonly Concept Arm = Concepts.Clics["ARM"];
    private static readonly Concept Hand = Concepts.Clics["HAND"];

    private static Rendering Say(Language language, string gloss) =>
        Syntax.Realize(language, Assert.Single(ClauseFile.Parse($"x\n  {gloss}  hearer:equal.distant")).Utterance, "x");

    //'hand' and 'arm' said with one word get one root, coined for one sense, and each is glossed as it's asked for
    [Fact]
    public void Coin_ConceptsSaidWithOneWord_ShareARoot_GlossedByMeaning()
    {
        var l = GeneratedLanguages.Sample[0];
        var senses = new List<string>();
        var coiner = new WordCoiner(new Colexification([[Arm, Hand]]), (sense, p, gloss) =>
        {
            senses.Add(sense.Name);
            return l.WordCoiner[sense.Name, p].Root with { Meaning = gloss };
        }, (_, _, _) => Irregularity.None);

        var arm = coiner.Noun("arm");
        var hand = coiner.Noun("hand");

        Assert.Equal(hand.Root.Form, arm.Root.Form);
        Assert.Equal("arm", arm.Root.Meaning);
        Assert.Equal("hand", hand.Root.Meaning);
        Assert.Single(senses.Distinct());
    }

    //in a generated language, every concept of a group has its group's root
    [Fact]
    public void Coin_EachGroupsConcepts_HaveOneRoot()
    {
        Assert.All(GeneratedLanguages.Sample.Take(20), l => Assert.All(l.WordCoiner.Colexification.Groups, group =>
            Assert.Single(group.Select(c => string.Concat(l.WordCoiner[c.Name, c.PartOfSpeech].Root.Form)).Distinct())));
    }

    //a group only ever joins concepts CLICS counts as colexified, two by two, and none the grammar says with a word of its own
    [Fact]
    public void GenerateColexification_GroupsJoinOnlyPairsCounted()
    {
        Assert.All(Enumerable.Range(0, 30), seed =>
        {
            var groups = Generator.GenerateColexification(new Random(seed)).Groups;

            Assert.All(groups, g => Assert.All(g.SelectMany(a => g.Where(b => b != a).Select(b => (a, b))), p => Assert.True(Concepts.Clics.Paired(p.a, p.b), $"{p.a.Gloss} and {p.b.Gloss}")));
            Assert.All(groups, g => Assert.DoesNotContain(g, c => c.Gloss is "BE" or "BE ABLE" or "BECOME" or "REMAIN" or "SEEM" or "SURPASS"));
            Assert.Equal(groups.Sum(g => g.Count), groups.SelectMany(g => g).Distinct().Count());
        });
    }

    [Theory]
    [InlineData("day(not-night)", PartOfSpeech.Noun, "DAY (NOT NIGHT)")]
    [InlineData("hair", PartOfSpeech.Noun, "HAIR")]
    [InlineData("hair(head)", PartOfSpeech.Noun, "HAIR (HEAD)")]
    [InlineData("smoke", PartOfSpeech.Noun, "SMOKE (EXHAUST)")]
    [InlineData("smoke", PartOfSpeech.Verb, "SMOKE (INHALE)")]
    [InlineData("boil", PartOfSpeech.Verb, "BOIL (OF LIQUID)")]
    [InlineData("tree-stump", PartOfSpeech.Noun, "TREE STUMP")]
    public void MeaningOf_AWordOrItsSense_IsItsConcept(string name, PartOfSpeech partOfSpeech, string gloss)
    {
        Assert.Equal(Concepts.Clics[gloss], Concepts.Clics.MeaningOf(name, partOfSpeech).Value);
    }

    [Fact]
    public void MeaningOf_AWordCLICSDoesntCount_IsItsEnglishWord()
    {
        Assert.Equal(new EnglishWord("ferryman"), Concepts.Clics.MeaningOf("ferryman", PartOfSpeech.Noun).Value);
    }

    //a hyphen in a gloss would divide the root into morphemes
    [Theory]
    [InlineData("tree-stump", "tree.stump")]
    [InlineData("daughter-in-law", "daughter.in.law")]
    [InlineData("well-being", "well.being")]
    [InlineData("day(not-night)", "day")]
    public void RootGloss_AWordWithHyphens_HasPeriodsForThem(string name, string gloss)
    {
        Assert.Equal(gloss, Concepts.Clics.MeaningOf(name, PartOfSpeech.Noun).RootGloss);
    }

    [Theory]
    [InlineData("day", PartOfSpeech.Noun, "day(24-hours) or day(not-night)")]
    [InlineData("day(night)", PartOfSpeech.Noun, "day(24-hours) or day(not-night)")]
    [InlineData("dog(big)", PartOfSpeech.Noun, "has none")]
    [InlineData("boil(something)", PartOfSpeech.Verb, "has none")]
    public void MeaningOf_AWordWhoseSenseCantBeTold_Throws(string name, PartOfSpeech partOfSpeech, string said)
    {
        Assert.Contains(said, Assert.Throws<FormatException>(() => Concepts.Clics.MeaningOf(name, partOfSpeech)).Message);
    }

    [Fact]
    public void Parse_AWordWithItsSense_KeepsTheSenseBeforeItsGlosses()
    {
        var entry = Assert.Single(ClauseFile.Parse("x\n  see  subject:(woman.DEF old(aged))  object:day(not-night).PL  hearer:equal.distant"));
        var clause = Assert.IsType<Clause>(Stated(entry.Utterance).Value);

        Assert.Equal(new Doing("see", BareNoun("day(not-night)", Number.Plural)), clause.Event.Predicate.Value);
        var subject = Assert.IsType<Noun>(Assert.IsType<NounPhrase>(clause.Event.Subject.Value).Head.Value);
        Assert.Equal("old(aged)", subject.Adjectives.Single().Meaning);
    }

    [Fact]
    public void Parse_AWordWithSensesAndNoneMarkedByNothing_SaysWhichItCouldBe()
    {
        var error = Assert.Throws<ClauseFormatException>(() => ClauseFile.Parse("x\n  sleep  subject:child.DEF  hearer:equal.distant"));

        Assert.Contains("child(descendant) or child(young-human)", error.Message);
    }

    [Fact]
    public void Parse_ANounFilesWordWithSenses_TakesOne()
    {
        Assert.Throws<ClauseFormatException>(() => NounFile.Parse("child HUM"));
        Assert.Equal(SemanticClass.Human, NounFile.Parse("child(young-human) HUM").Classes["child(young-human)"]);
    }

    //a sense is left out of the gloss, which says what the word means in the sentence
    [Fact]
    public void Realize_AWordWithASense_IsGlossedByItsWord()
    {
        Assert.All(GeneratedLanguages.Sample.Take(20), l =>
        {
            var sentence = Say(l, "see  subject:(woman.DEF old(aged))  object:dog.DEF");

            Assert.Contains(sentence.Words, w => w.Gloss.GlossParts().Contains("old"));
            Assert.DoesNotContain(sentence.Words, w => w.Gloss.Contains('('));
        });
    }
}
