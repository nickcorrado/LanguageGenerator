using static LanguageGenerator.Tests.Phrases;
using static LanguageGenerator.Tests.Clauses;
using static LanguageGenerator.Tests.Sentences;

namespace LanguageGenerator.Tests;

public class VocativeTests
{
    private static ClauseFormatException Error(string gloss) => Assert.Throws<ClauseFormatException>(() => ClauseFile.Parse($"x\n  {gloss}"));

    [Fact]
    public void Parse_Addressee_WrapsTheClause()
    {
        var addressed = Addressed(Line("sleep subject:dog.DEF addressee:marta  hearer:below.close"));

        Assert.Equal(BareNoun("marta", Number.Singular) with { Regard = new Standing(Power.Below, SocialDistance.Close) }, addressed.Addressee);
        Assert.IsType<Clause>(SentenceOf(addressed).Value);
    }

    [Fact]
    public void Parse_AddresseeWithAdjectives_IsANounPhrase()
    {
        var addressed = Addressed(Line("be subject:wolf.PL.DEF location:village.DEF addressee:(man old(aged))  hearer:below.close"));

        Assert.Equal("man", NounOf(addressed.Addressee!).Meaning);
        Assert.Equal(["old(aged)"], NounOf(addressed.Addressee!).Adjectives.Select(a => a.Meaning));
        PredicateOf<Being>(SentenceOf(addressed));
    }

    [Theory]
    [InlineData("walk.IMP addressee:marta  hearer:below.close", "Singular")]
    [InlineData("walk.IMP addressee:child(young-human).PL  hearer:below.close", "Plural")]
    [InlineData("walk.IMP addressee:child(young-human).DU  hearer:below.close", "Plural")]
    [InlineData("walk.IMP subject:2SG addressee:child(young-human).PL  hearer:below.close", "Singular")]
    public void Parse_CommandToAnAddressee_TellsAsManyAsItSays(string gloss, string number)
    {
        var addressed = Addressed(Line(gloss));

        Assert.Equal(number, Assert.IsType<Pronoun>(EventOf(SentenceOf(addressed)).Subject.Value).Number.Name);
    }

    [Theory]
    [InlineData("sleep subject:dog addressee:2SG  hearer:below.close", "An addressee is a noun")]
    [InlineData("sleep subject:dog addressee:man.DEF  hearer:below.close", "takes no article")]
    [InlineData("sleep subject:dog addressee:man addressee:woman  hearer:below.close", "more than one addressee")]
    [InlineData("sleep subject:dog  hearer:below.close\n  and  wake  subject:cat  addressee:marta", "on the first line")]
    public void Parse_BadAddressees_SayWhy(string gloss, string message) => Assert.Contains(message, Error(gloss).Message);

    [Fact]
    public void Realize_Addressee_ComesFirstInTheVocativeWhereThereIsOne()
    {
        Assert.All(GeneratedLanguages.Sample, l =>
        {
            var sentence = Syntax.Realize(l, new Message((Sentence)Declared(new Event(new Doing("sleep", null), BareNoun("dog", Number.Singular), [], []), Tense.Past, Viewpoint.Perfective, false),
                Hearers.Calling(BareNoun("person", Number.Singular))), "x");
            var (person, dog, sleep) = (IndexOf(sentence, "person"), IndexOf(sentence, "dog"), IndexOf(sentence, "sleep"));
            var vocative = sentence.Words.Any(w => w.Gloss.Contains("VOC"));

            Assert.True(person < dog && person < sleep);
            Assert.Equal(l.RoleMarkers[Role.Addressee].Case is { Name: "Vocative" }, vocative);
        });
    }

    [Fact]
    public void Realize_Addressed_KeepsTheClauseAsItWas()
    {
        var language = GeneratedLanguages.Sample[0];
        var clause = Declared(new Event(new Doing("sleep", null), BareNoun("dog", Number.Singular), [], []), Tense.Past, Viewpoint.Perfective, false);
        var plain = Syntax.Realize(language, Hearers.Familiar, clause, "x");
        var addressed = Syntax.Realize(language, new Message((Sentence)clause, Hearers.Calling(BareNoun("person", Number.Singular))), "x");

        Assert.Equal(plain.Words.Select(w => w.Gloss), addressed.Words.Skip(addressed.Words.Count - plain.Words.Count).Select(w => w.Gloss));
    }
}
