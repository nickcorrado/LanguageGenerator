using static LanguageGenerator.Tests.Phrases;
using static LanguageGenerator.Tests.Clauses;
using static LanguageGenerator.Tests.Sentences;

namespace LanguageGenerator.Tests;

public class FragmentTests
{
    private static Message Parse(string gloss) => Assert.IsType<Message>(Line(gloss).Value);

    private static Fragment FragmentOf(Message message) => Assert.IsType<Fragment>(message.Content.Value);

    private static ClauseFormatException Error(string text) => Assert.Throws<ClauseFormatException>(() => ClauseFile.Parse(text));

    private static NounPhrase Definite(string meaning) => new(new Noun(meaning, [], null, new Determination.Definite(null, Number.Singular), null), null, new Unregarded());

    [Fact]
    public void Parse_NounAlone_StandsAlone()
    {
        var fragment = Parse("noun:(key.NDF old(aged) iron)  hearer:below.close");

        var standing = Assert.IsType<Standalone>(FragmentOf(fragment).Value);
        Assert.Equal(["old(aged)", "iron"], NounOf(standing.Argument).Adjectives.Select(a => a.Meaning));
        Assert.Null(fragment.Addressee);
    }

    [Fact]
    public void Parse_ObliqueAlone_KeepsItsRoleAndConfiguration()
    {
        var fragment = Parse("goal.in:river.DEF  addressee:marta  hearer:below.close");

        Assert.Equal(new Oblique(Role.Goal, Definite("river"), Configuration.In), FragmentOf(fragment).Value);
        Assert.Equal(BareNoun("marta", Number.Singular) with { Regard = Hearers.Close }, fragment.Addressee);
    }

    [Fact]
    public void Parse_LabelAndNoun_IsAHeading()
    {
        var heading = Assert.IsType<Heading>(FragmentOf(Parse("label:item  noun:(key rusty)  hearer:below.close")).Value);

        Assert.Equal(BareNoun("item", Number.Singular), heading.Label.Value);
        Assert.Equal("key", NounOf(heading.Title).Meaning);
    }

    [Fact]
    public void Parse_AddresseeAlone_CallsThem()
    {
        var call = Assert.IsType<Call>(Line("addressee:stranger  hearer:below.close").Value);

        Assert.Equal(BareNoun("stranger", Number.Singular) with { Regard = Hearers.Close }, call.Addressee);
    }

    [Fact]
    public void Parse_Interjection_IsItsMeaning()
    {
        var fragment = Parse("interjection:hello  addressee:marta  hearer:below.close");

        Assert.Equal(new Interjection("hello"), FragmentOf(fragment).Value);
        Assert.Equal(BareNoun("marta", Number.Singular) with { Regard = Hearers.Close }, fragment.Addressee);
    }

    [Theory]
    [InlineData("yes", "Affirmative")]
    [InlineData("no", "Negative")]
    public void Parse_Answer_IsItsPolarity(string word, string polarity)
    {
        var answer = Assert.IsType<Answer>(FragmentOf(Parse($"answer:{word}  hearer:below.close")).Value);

        Assert.Equal(polarity, answer.Polarity.Name);
        Assert.Equal(word, answer.Meaning);
    }

    [Fact]
    public void Parse_QuotedAnswer_IsWhatWasSaid()
    {
        var said = Stated(Assert.Single(ClauseFile.Parse("x\n  say  subject:3SG.F  quote:[answer:no  hearer:below.close]  manner:quiet  hearer:below.close")).Utterance);

        var quotation = Assert.IsType<Quotation>(PredicateOf<Doing>(said).Object.GetValueOrDefault().Value);
        Assert.Equal(new Answer(Polarity.Negative), FragmentOf(Assert.IsType<Message>(quotation.Utterance.Value)).Value);
    }

    [Fact]
    public void Parse_QuotedFragment_IsWhatWasSaid()
    {
        var said = Stated(Assert.Single(ClauseFile.Parse("x\n  say  subject:3SG.M  quote:[beneficiary:(ear.PL possessor:2SG)  hearer:below.close]  hearer:below.close")).Utterance);

        var quotation = Assert.IsType<Quotation>(PredicateOf<Doing>(said).Object.GetValueOrDefault().Value);
        var fragment = FragmentOf(Assert.IsType<Message>(quotation.Utterance.Value));
        Assert.Equal(Role.Beneficiary, Assert.IsType<Oblique>(fragment.Value).Role);
    }

    [Fact]
    public void Parse_FragmentNouns_AreTheTextsNouns()
    {
        var entries = ClauseFile.Parse("x\n  label:item  noun:(key rusty)  hearer:below.close\ny\n  beneficiary:ear.PL  addressee:stranger  hearer:below.close");

        Assert.Equal(["item", "key", "ear", "stranger"], ClauseVocabulary.Nouns(entries).Select(n => n.Noun));
    }

    [Theory]
    [InlineData("x\n  subject:dog  hearer:below.close", "not subject:")]
    [InlineData("x\n  noun:dog  goal:house  hearer:below.close", "not both")]
    [InlineData("x\n  label:item  hearer:below.close", "needs its title")]
    [InlineData("x\n  label:item  noun:key  addressee:marta  hearer:below.close", "said to no one")]
    [InlineData("x\n  noun:dog  noun:cat  hearer:below.close", "more than one noun")]
    [InlineData("x\n  goal:house  source:river  hearer:below.close", "one oblique")]
    [InlineData("x\n  beneficiary.in:house  hearer:below.close", "Only a role saying where")]
    [InlineData("x\n  noun:what  hearer:below.close", "can't ask")]
    [InlineData("x\n  noun:(dog relative:[see  subject:_  object:cat])  goal:_  hearer:below.close", "_ marks")]
    [InlineData("x\n  say  subject:3SG  quote:[label:item  noun:key  hearer:below.close]  hearer:below.close", "can't be quoted")]
    [InlineData("x\n  noun:dog.DEF  hearer:below.close\n  and  sleep  subject:cat", "which a fragment with no verb isn't")]
    [InlineData("x\n  interjection:oh  noun:dog  hearer:below.close", "said on its own")]
    [InlineData("x\n  interjection:hello.PL  hearer:below.close", "with no glosses")]
    [InlineData("x\n  interjection:(hello big)  hearer:below.close", "with no glosses")]
    [InlineData("x\n  interjection:oh  interjection:hello  hearer:below.close", "one interjection: or answer:")]
    [InlineData("x\n  interjection:oh  answer:no  hearer:below.close", "one interjection: or answer:")]
    [InlineData("x\n  interjection:no  hearer:below.close", "so it's answer:no")]
    [InlineData("x\n  answer:maybe  hearer:below.close", "answer:yes or answer:no")]
    [InlineData("x\n  answer:no  goal:house  hearer:below.close", "said on its own")]
    public void Parse_BadFragments_SayWhy(string text, string message) => Assert.Contains(message, Error(text).Message);

    [Fact]
    public void Realize_Standalone_IsThePhraseAsItsCited()
    {
        Assert.All(GeneratedLanguages.Sample, l =>
        {
            var dog = Definite("dog");
            var sentence = Syntax.Realize(l, new Message((Fragment)new Standalone(dog), Hearers.Familiar), "the dog");

            Assert.Equal(Syntax.Cited(l, Hearers.Familiar, dog).Select(w => w.Gloss), sentence.Words.Select(w => w.Gloss));
            Assert.Empty(sentence.Label);
        });
    }

    [Fact]
    public void Realize_Oblique_IsMarkedAsInAClause()
    {
        Assert.All(GeneratedLanguages.Sample, l =>
        {
            var oblique = new Oblique(Role.Beneficiary, Definite("dog"), Configuration.At);
            var clause = Syntax.Realize(l, Hearers.Familiar, Declared(new Event(new Doing("sleep", null), BareNoun("person", Number.Singular), [oblique], []), Tense.Present, null, false), "x");
            var fragment = Syntax.Realize(l, new Message((Fragment)oblique, Hearers.Familiar), "x");

            //the fragment is the oblique's words, together in the clause as they are on their own
            var (said, alone) = (clause.Words.Select(w => w.Gloss).ToList(), fragment.Words.Select(w => w.Gloss).ToList());
            Assert.Contains(Enumerable.Range(0, said.Count - alone.Count + 1), at => said.Skip(at).Take(alone.Count).SequenceEqual(alone));
            Assert.Contains(fragment.Words, w => w.Word.Root?.Meaning == "dog");
        });
    }

    [Fact]
    public void Realize_AddresseeAlone_IsTheVocative()
    {
        Assert.All(GeneratedLanguages.Sample, l =>
        {
            var sentence = Syntax.Realize(l, new Call(BareNoun("person", Number.Singular), Hearers.Close), "x");

            Assert.Equal(l.RoleMarkers[Role.Addressee].Case is { Name: "Vocative" }, sentence.Words.Any(w => w.Gloss.Contains("VOC")));
            Assert.Equal("person", Assert.Single(sentence.Words, w => w.Word.Root is not null).Word.Root!.Meaning);
        });
    }

    [Fact]
    public void Realize_AddresseeWithAPhrase_ComesFirst()
    {
        Assert.All(GeneratedLanguages.Sample, l =>
        {
            var sentence = Syntax.Realize(l, new Message((Fragment)new Standalone(Definite("dog")), Hearers.Calling(BareNoun("person", Number.Singular))), "x");

            Assert.True(IndexOf(sentence, "person") < IndexOf(sentence, "dog"));
        });
    }

    [Fact]
    public void Realize_Heading_IsItsLabelThenItsTitleWithAColon()
    {
        Assert.All(GeneratedLanguages.Sample, l =>
        {
            var (item, dog) = (BareNoun("house", Number.Singular), Definite("dog"));
            var sentence = Syntax.Realize(l, new Message((Fragment)new Heading(item, dog), Hearers.Familiar), "house: the dog");

            Assert.Equal(Syntax.Cited(l, Hearers.Familiar, item).Select(w => w.Gloss), sentence.Label.SelectMany(g => g.Words).Select(w => w.Gloss));
            Assert.Equal(Syntax.Cited(l, Hearers.Familiar, dog).Select(w => w.Gloss), sentence.Said.SelectMany(g => g.Words).Select(w => w.Gloss));
            Assert.Contains(": ", sentence.Text);
            Assert.Contains(" | ", sentence.Transcribed());
            Assert.Contains(":", sentence.Interlinear(false).Split(Environment.NewLine)[1]);
        });
    }

    [Fact]
    public void Realize_Interjection_IsAShortWordBeforeWhoItsSaidTo()
    {
        //languages of the test's own, since the sample's have no interjections
        Assert.All(Enumerable.Range(0, 30).Select(seed => Generator.Generate(seed, LanguageSpec.Free)), l =>
        {
            var sentence = Syntax.Realize(l, new Message((Fragment)new Interjection("hello"), Hearers.Calling(BareNoun("person", Number.Singular))), "x");

            var hello = l.WordCoiner.Interjection("hello");
            Assert.True(IndexOf(sentence, hello.Root) < IndexOf(sentence, "person"));
            Assert.InRange(l.Phonology.Realize(new Word([hello.Root])).Syllables.Count, 1, 2);
        });
    }

    [Fact]
    public void Realize_Answer_IsAWordOfItsOwnBeforeWhoItsSaidTo()
    {
        //languages of the test's own, since the sample's have no answers
        Assert.All(Enumerable.Range(0, 30).Select(seed => Generator.Generate(seed, LanguageSpec.Free)), l =>
        {
            var sentence = Syntax.Realize(l, new Message((Fragment)new Answer(Polarity.Negative), Hearers.Calling(BareNoun("person", Number.Singular))), "no, person");

            Assert.True(IndexOf(sentence, "no") < IndexOf(sentence, "person"));
        });
    }

    [Fact]
    public void Realize_QuotedFragment_IsSaid()
    {
        //languages of the test's own, since the sample's have no word for 'say'
        Assert.All(Enumerable.Range(0, 10).Select(seed => Generator.Generate(seed, LanguageSpec.Free)), l =>
        {
            var said = new Quotation(new Message((Fragment)new Oblique(Role.Goal, Definite("house"), Configuration.At), Hearers.Familiar));
            var sentence = Syntax.Realize(l, Hearers.Familiar, Declared(new Event(new Doing("say", said), BareNoun("person", Number.Singular), [], []), Tense.Past, Viewpoint.Perfective, false), "x");

            Assert.True(IndexOf(sentence, "house") >= 0);
        });
    }
}
