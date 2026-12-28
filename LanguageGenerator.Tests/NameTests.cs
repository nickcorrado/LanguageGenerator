namespace LanguageGenerator.Tests;

//names carried over from the text: how the clause format reads them and how a sentence says them
public class NameTests
{
    [Fact]
    public void NameRoot_IsBorrowed_AndAName()
    {
        var phonology = TestData.Phonology(SyllableTemplates.CVF, ClusterRepair.Epenthesis);
        var said = Pronunciation.Parse("/ˈmɑɹtə/", 1);

        var root = phonology.NameRoot("Marta", said);

        Assert.Equal(phonology.BorrowedRoot("Marta", said) with { IsName = true }, root);
        Assert.True(root.Borrowed);
    }

    private static Language WithMarta(Language language) =>
        language.Classified(NounFile.Parse("Marta F /ˈmɑɹtə/"), new Dictionary<string, VerbClass>());

    private static Rendering Say(Language language, string gloss) =>
        Syntax.Realize(language, Assert.Single(ClauseFile.Parse($"x\n  {gloss}  hearer:equal.distant")).Utterance, "x");

    [Fact]
    public void Realize_AName_IsItsNameRoot_SpelledWithACapital_AndGlossedAsWritten()
    {
        Assert.All(GeneratedLanguages.Sample.Take(40).Select(WithMarta), language =>
        {
            var sentence = Say(language, "see.PST  subject:Marta  object:dog.DEF");
            var marta = sentence.Words[Sentences.IndexOf(sentence, "Marta")];

            Assert.Equal(language.NameFor(new Name("Marta")).Root, marta.Word.Root);
            Assert.Contains(marta.Spell(language.Orthography), char.IsUpper);
            Assert.Contains("Marta", marta.Gloss);
            Assert.DoesNotContain(sentence.Transcribed(), char.IsUpper);
        });
    }

    [Fact]
    public void Realize_AName_TakesAStandingAndARelativeClause()
    {
        var language = WithMarta(GeneratedLanguages.Sample[0]);

        Assert.NotEmpty(Say(language, "see.PST  subject:(Marta standing:above.distant)  object:dog.DEF").Text);
        Assert.NotEmpty(Say(language, "see.PST  subject:dog.DEF  object:(Marta relative:[sleep.PST  subject:_])").Text);
    }

    [Fact]
    public void NameFor_ANameTheNounFileDoesntSay_Throws()
    {
        Assert.Throws<ArgumentException>(() => GeneratedLanguages.Sample[0].NameFor(new Name("Marta")));
    }

    [Fact]
    public void NameFor_DependsOnlyOnTheLanguageAndThePronunciation()
    {
        var (one, two) = (WithMarta(Generator.Generate(7, LanguageSpec.Free)), WithMarta(Generator.Generate(7, LanguageSpec.Free)));

        Assert.Equal(one.NameFor(new Name("Marta")), two.NameFor(new Name("Marta")));
    }

    [Theory]
    [InlineData("see.PST  subject:Marta.PL  object:dog", "takes no glosses")]
    [InlineData("see.PST  subject:Marta.DEF  object:dog", "takes no glosses")]
    [InlineData("see.PST  subject:(Marta old(aged))  object:dog", "")]
    [InlineData("see.PST  subject:(Marta possessor:king)  object:dog", "")]
    [InlineData("see.PST  subject:Mar7a  object:dog", "isn't a name")]
    public void Parse_ANameWithWhatOnlyANounTakes_IsRefused(string gloss, string message)
    {
        var error = Assert.Throws<ClauseFormatException>(() => ClauseFile.Parse($"x\n  {gloss}  hearer:equal.distant"));

        Assert.Contains(message, error.Message);
    }

    [Fact]
    public void Parse_ANameWithHyphensAndApostrophes_IsOneName()
    {
        var entries = ClauseFile.Parse("x\n  see.PST  subject:Jean-Luc  object:O'Brien  hearer:equal.distant");

        Assert.Equal(["Jean-Luc", "O'Brien"], ClauseVocabulary.Nouns(entries).Select(n => n.Noun));
    }
}
