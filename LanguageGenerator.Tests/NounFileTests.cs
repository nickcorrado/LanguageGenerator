using static LanguageGenerator.Tests.Phrases;
using static LanguageGenerator.Tests.Clauses;
namespace LanguageGenerator.Tests;

public class NounFileTests
{
    //a fresh language with these genders, since the sample's are shared and classifying changes one
    private static Language WithGenders(NounGenders genders) =>
        GeneratedLanguages.With(s => s.Fix(Settings.Genders, genders));

    [Fact]
    public void Parse_ReadsEveryTagAndSkipsComments()
    {
        var nouns = NounFile.Parse("# what they name\n\nwidow F\nking   M\nminer HUM\ncrow ANIM\nriver THING\n");

        Assert.Equal(new Dictionary<string, SemanticClass>
        {
            ["widow"] = SemanticClass.Female,
            ["king"] = SemanticClass.Male,
            ["miner"] = SemanticClass.Human,
            ["crow"] = SemanticClass.Animal,
            ["river"] = SemanticClass.Thing,
        }, nouns.Classes);
        Assert.Empty(nouns.Pronunciations);
    }

    [Fact]
    public void Parse_AName_KeepsItsCapitalAndHowItsSaid()
    {
        var nouns = NounFile.Parse("Marta F /ˈmɑɹtə/\nmiller HUM");

        Assert.Equal(SemanticClass.Female, nouns.Classes["Marta"]);
        Assert.False(nouns.Classes.ContainsKey("marta"));
        Assert.Equal("/ˈmɑɹtə/", nouns.Pronunciations["Marta"].Written);
        Assert.Equal(["Marta"], nouns.Pronunciations.Keys);
    }

    [Theory]
    [InlineData("crow", "Line 1", "a noun and a tag")]
    [InlineData("old crow ANIM", "Line 1", "a noun and a tag")]
    [InlineData("old grey crow ANIM", "Line 1", "a noun and a tag")]
    [InlineData("crow BIRD", "Line 1", "'BIRD' isn't a tag")]
    [InlineData("crow ANIM\n\ncrow F", "Line 3", "both Animal and Female")]
    [InlineData("widow F\nWIDOW M", "Line 2", "both Female and Male")]
    [InlineData("crow ANIM /kɹoʊ/", "Line 1", "only a name takes")]
    [InlineData("Marta F", "Line 1", "how the name is said")]
    [InlineData("Marta F mɑɹtə", "Line 1", "between slashes")]
    [InlineData("Marta F /ˈmɑɹtə/\nMarta M /ˈmɑɹtə/", "Line 2", "both Female and Male")]
    [InlineData("Marta F /ˈmɑɹtə/\nMarta F /ˈmɑɹtɑ/", "Line 2", "said both as")]
    [InlineData("Mar7a F /ˈmɑɹtə/", "Line 1", "'Mar7a' isn't a name")]
    [InlineData("crow: ANIM", "Line 1", "'crow:' isn't a word")]
    [InlineData("watchtower THING watch=.V+tower", "Line 1", "'watch=' isn't a word")]
    [InlineData("hunter HUM hunt", "Line 1", "a verb and a derivation")]
    [InlineData("hunter HUM hunt-DO", "Line 1", "'DO' isn't a derivation")]
    [InlineData("hunter HUM hunt-AGT\nhunter HUM chase-AGT", "Line 2", "made both from")]
    [InlineData("watchtower THING watch.V+tower\nwatchtower THING watch+tower", "Line 2", "made both from watch.V+tower and from watch+tower")]
    [InlineData("hunter HUM hunt-AGT\nhunter HUM hunt.V+man", "Line 2", "made both from hunt-AGT and from hunt.V+man")]
    [InlineData("watchtower THING watch+guard+tower", "Line 1", "two words joined with +")]
    [InlineData("watchtower THING +tower", "Line 1", "two words joined with +")]
    [InlineData("watchtower THING watch.V+tower.N", "Line 1", "takes no tag")]
    [InlineData("watchtower THING watch.VERB+tower", "Line 1", "'VERB' isn't a part of speech")]
    public void Parse_BadLines_SayWhatsWrong(string text, string line, string message)
    {
        var error = Assert.Throws<ClauseFormatException>(() => NounFile.Parse(text));

        Assert.Contains(line, error.Message);
        Assert.Contains(message, error.Message);
    }

    [Fact]
    public void Parse_TheSameLineTwice_IsFine()
    {
        Assert.Single(NounFile.Parse("crow ANIM\ncrow ANIM").Classes);
        Assert.Single(NounFile.Parse("Marta F /ˈmɑɹtə/\nMarta F /ˈmɑɹtə/").Pronunciations);
    }

    //a word with no lowercase letter isn't a name, so case is all it changes
    [Fact]
    public void Parse_IgnoresCaseInNouns()
    {
        var nouns = NounFile.Parse("WIDOW F\nwidow F");

        Assert.Equal(SemanticClass.Female, Assert.Single(nouns.Classes).Value);
        Assert.True(nouns.Classes.ContainsKey("widow"));
    }

    [Fact]
    public void Clauses_IgnoreCaseInWords_ButNotInGlosses_AndACapitalMakesAName()
    {
        var entries = ClauseFile.Parse("""
            one
              See.PST  subject:Marta  object:(WOLF.PL Big)  hearer:below.close
            two
              see.PST  subject:marta  object:wolf.PL  hearer:below.close
            three
              Be  subject:Marta  adjective:Big  hearer:below.close
            """);

        Assert.Equal(["Marta", "wolf", "marta"], ClauseVocabulary.Nouns(entries).Select(n => n.Noun));
        var (first, second) = ((Clause)Stated(entries[0].Utterance).Value!, (Clause)Stated(entries[1].Utterance).Value!);
        Assert.Equal(PredicateOf<Doing>(second).Verb, PredicateOf<Doing>(first).Verb);
        Assert.Equal(NounOf(PredicateOf<Doing>(second).Object.GetValueOrDefault()).Meaning, NounOf(PredicateOf<Doing>(first).Object.GetValueOrDefault()).Meaning);
        Assert.Equal(new Name("Marta"), Assert.IsType<NounPhrase>(first.Event.Subject.Value).Head.Value);
        Assert.Equal("marta", NounOf(second.Event.Subject).Meaning);
        Assert.Equal("big", Assert.Single(NounOf(PredicateOf<Doing>(first).Object.GetValueOrDefault()).Adjectives).Meaning);
        PredicateOf<Being>(Stated(entries[2].Utterance));
        Assert.Throws<ClauseFormatException>(() => ClauseFile.Parse("one\n  see.pst  subject:marta  hearer:below.close"));
    }

    [Fact]
    public void Write_RoundTrips_InAlphabeticalOrder_WithNamesSaid()
    {
        var nouns = NounFile.Parse("river THING\nwidow F\nMarta F /ˈmɑɹtə/\nhunter HUM Hunt-AGT\nwatchtower THING Watch.V+Tower\nlockpick THING lock+pick");

        var text = NounFile.Write(nouns);

        Assert.Equal("Marta F /ˈmɑɹtə/\nhunter HUM hunt-AGT\nlockpick THING lock+pick\nriver THING\nwatchtower THING watch.V+tower\nwidow F\n", text);
        Assert.Equal(nouns.Classes, NounFile.Parse(text).Classes);
        Assert.Equal(nouns.Pronunciations, NounFile.Parse(text).Pronunciations);
        Assert.Equal(new Derived("hunt", Derivation.Agent), NounFile.Parse(text).Formations["hunter"]);
        Assert.Equal(new Compounded(new("watch", PartOfSpeech.Verb), "tower"), NounFile.Parse(text).Formations["watchtower"]);
        Assert.Equal(new Compounded(new("lock", PartOfSpeech.Noun), "pick"), NounFile.Parse(text).Formations["lockpick"]);
    }

    [Fact]
    public void Nouns_FindsThemEverywhereTheClausesPutThem()
    {
        var entries = ClauseFile.Parse("""
            one
              see  subject:(hunter possessor:king)  object:wolf  location:(house old(aged))  hearer:below.close
            two
              be  subject:smith  noun:fool  hearer:below.close
            three
              be  subject:cat  location:barn  hearer:below.close
            four
              be  subject:3SG.F  adjective:big  hearer:below.close
            five
              drink.IMP  object:wine  source:well  hearer:below.close
            six
              see  subject:hunter  hearer:below.close
            seven
              sleep  subject:dog  addressee:Marta  hearer:below.close
            """);

        var nouns = ClauseVocabulary.Nouns(entries);

        Assert.Equal(["hunter", "king", "wolf", "house", "smith", "fool", "cat", "barn", "wine", "well", "dog", "Marta"], nouns.Select(n => n.Noun));
        Assert.Equal("one", nouns[0].Translation);
    }

    [Fact]
    public void ClassOf_IsWhatTheFileSays_OrElseAThing()
    {
        var classes = WordClasses.None.With(new NounList(new Dictionary<string, SemanticClass> { ["widow"] = SemanticClass.Female, ["dog"] = SemanticClass.Animal }, new Dictionary<string, Pronunciation>(), new Dictionary<string, Formation>()), new Dictionary<string, VerbClass>());

        Assert.Equal(SemanticClass.Female, classes.ClassOf("widow"));
        Assert.Equal(SemanticClass.Animal, classes.ClassOf("dog"));
        Assert.Equal(SemanticClass.Thing, classes.ClassOf("river"));
    }

    [Fact]
    public void Classified_ListsThatDisagree_Throw()
    {
        var language = WithGenders(NounGenders.MasculineFeminine).WithNouns(new Dictionary<string, SemanticClass> { ["widow"] = SemanticClass.Female });

        Assert.Throws<ArgumentException>(() => language.WithNouns(new Dictionary<string, SemanticClass> { ["crow"] = SemanticClass.Animal, ["widow"] = SemanticClass.Male }));
    }

    [Fact]
    public void Classified_ChangesGenderButNeverTheRoot_AndLeavesTheLanguageItCameFrom()
    {
        var language = WithGenders(NounGenders.MasculineFeminineNeuter);
        var before = language.GenderOf("widow");

        var classified = language.WithNouns(new Dictionary<string, SemanticClass> { ["widow"] = SemanticClass.Female });

        Assert.Equal(Gender.Feminine, classified.GenderOf("widow"));
        Assert.Equal(language.WordCoiner.Noun("widow").Root, classified.WordCoiner.Noun("widow").Root);
        Assert.Equal(before, language.GenderOf("widow"));
    }

    //an animal is a thing but for animacy, so only a list can tell a crow from a stone there
    [Fact]
    public void Classified_MakesAnimalsAnimate()
    {
        var language = WithGenders(NounGenders.AnimateInanimate).WithNouns(new Dictionary<string, SemanticClass> { ["crow"] = SemanticClass.Animal });

        Assert.Equal(Gender.Animate, language.GenderOf("crow"));
    }

    [Fact]
    public void Classified_ALanguageWithoutGender_StillHasNone()
    {
        var language = WithGenders(NounGenders.None).WithNouns(new Dictionary<string, SemanticClass> { ["widow"] = SemanticClass.Female });

        Assert.Null(language.GenderOf("widow"));
    }
}
