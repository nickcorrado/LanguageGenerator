using static LanguageGenerator.Tests.Phrases;
using static LanguageGenerator.Tests.Clauses;
using static LanguageGenerator.Tests.Sentences;
namespace LanguageGenerator.Tests;

public class CompoundTests
{
    private static Language Classified(Language language) =>
        language.Classified(NounFile.Parse("watchtower THING watch.V+tower\nlockpick THING lock+pick\nhunter HUM hunt-AGT"), new Dictionary<string, VerbClass>());

    private static Rendering Sleeping(Language language, string noun) =>
        Syntax.Realize(language, Hearers.Familiar, DogSleeps.WithEvent(e => e with { Subject = BareNoun(noun, Number.Plural) }), "x");

    [Theory]
    [InlineData(CompoundForm.ModifierHead)]
    [InlineData(CompoundForm.HeadModifier)]
    public void NounFor_AWordCompound_IsTheHeadsStem_WithTheModifierOnItsSide(CompoundForm form)
    {
        var language = Classified(GeneratedLanguages.With(s => s.Fix(Settings.Compound, form).Fix(Settings.CompoundLinker, false)));
        Morpheme watch = new Modifier(language.WordCoiner.Verb("watch").Root);
        var tower = language.WordCoiner.Noun("tower").Stem.Morphemes;

        IReadOnlyList<Morpheme> expected = form == CompoundForm.ModifierHead ? [watch, .. tower] : [.. tower, watch];
        Assert.Equal(expected, language.NounFor("watchtower").Stem.Morphemes);
    }

    //the compound is one stem, so its inflection goes outside both roots and the linker between them
    [Fact]
    public void Realize_AWordCompound_InflectsOutsideItsWholeStem()
    {
        var language = Classified(GeneratedLanguages.With(s => s.Inflecting().Fix(Settings.Compound, CompoundForm.ModifierHead).Fix(Settings.CompoundLinker, true)));
        var sentence = Sleeping(language, "watchtower");
        var word = sentence.Words[IndexOf(sentence, language.WordCoiner.Noun("tower").Root)].Word;

        Assert.Contains("watch-LNK-tower", word.Gloss);
        Assert.Equal(language.NounFor("watchtower").Stem.Morphemes, word.Morphemes.Take(word.Stem));
    }

    //a compound's gender follows its head, so it's never decided by how a modifier after the head ends
    [Fact]
    public void GenderOf_AWordCompound_IsItsHeads()
    {
        var languages = GeneratedLanguages.Sample.Where(l => l.Compounds is Compounds.Words && l.Genders.Assignment == GenderAssignment.SemanticAndFormal).Select(Classified).ToList();
        Assert.NotEmpty(languages);
        Assert.All(languages, l => Assert.Equal(l.GenderOf("tower"), l.GenderOf("watchtower")));
    }

    [Fact]
    public void Final_IsTheHeadsLastSound_PastALinkerAndAModifier()
    {
        var tower = new Root([Consonant.k, Vowel.a], "tower", null, false, false);
        var watch = new Root([Consonant.s, Vowel.i, Consonant.k], "watch", null, false, false);
        var linker = new Affix([Consonant.s], [Linking.Linker], AffixAccent.None);

        Assert.Equal<Phoneme?>(Vowel.a, new Stem([tower, linker, new Modifier(watch)]).Final);
        Assert.Equal<Phoneme?>(Vowel.a, new Stem([new Modifier(watch), linker, tower]).Final);
    }

    /*
      the modifier is said as a possessor, beside the head and on the side possessors go, and a head
      that agrees with its possessor agrees with it
     */
    [Fact]
    public void Realize_APhraseCompound_SaysItsModifierAsAPossessor()
    {
        var spec = LanguageSpec.Free.Fix(Settings.Compound, CompoundForm.Phrase);
        Assert.All(Enumerable.Range(0, 20).Select(seed => Classified(Generator.Generate(seed, spec))), language =>
        {
            var sentence = Sleeping(language, "lockpick");
            var pick = IndexOf(sentence, language.WordCoiner.Noun("pick").Root);
            var @lock = IndexOf(sentence, language.WordCoiner.Noun("lock").Root);

            Assert.InRange(Math.Abs(@lock - pick), 1, 2);
            Assert.Equal(language.Possession.PossessorFirst, @lock < pick);
            Assert.Equal(language.Possession.MarksPossessed, sentence.Words[pick].Gloss.Contains("3SG"));
        });
    }

    //a verb can't be a possessor, so a compound with one has a root of its own where compounds are phrases
    [Fact]
    public void NounFor_APhraseCompoundOfAVerb_IsARootOfItsOwn()
    {
        var language = Classified(GeneratedLanguages.With(s => s.Fix(Settings.Compound, CompoundForm.Phrase)));

        Assert.Equal(language.WordCoiner.Noun("watchtower"), language.NounFor("watchtower"));
        Assert.Equal(language.WordCoiner.Noun("pick"), language.NounFor("lockpick"));
    }

    [Fact]
    public void NounFor_WithoutCompounds_IsARootOfItsOwn()
    {
        var language = Classified(GeneratedLanguages.With(s => s.Fix(Settings.Compound, CompoundForm.Root)));

        Assert.Equal(language.WordCoiner.Noun("lockpick"), language.NounFor("lockpick"));
    }

    [Fact]
    public void NounFor_AnAgentCompound_IsItsVerbCompoundedWithPerson()
    {
        var language = Classified(GeneratedLanguages.With(s => s.Fix(Settings.AgentNoun, AgentNounForm.Compound)));
        var words = Assert.IsType<Compounds.Words>(language.Compounds.Value);

        Assert.Equal(words.Join(language.WordCoiner.Verb("hunt").Root, language.WordCoiner.Noun(Language.PersonMeaning).Stem).Morphemes,
            language.NounFor("hunter").Stem.Morphemes);
    }

    public static TheoryData<string, string> Impossible => new()
    {
        { """{ "compound-linker": true, "fusion": "Isolating" }""", "A compound's linker is an affix" },
        { """{ "compound-linker": true, "compounds": "Phrase" }""", "A linker joins a compound's two roots" },
        { """{ "agent-nouns": "Compound", "compounds": "Root" }""", "An agent noun as a compound" },
    };

    [Theory]
    [MemberData(nameof(Impossible))]
    public void Problems_ContradictorySpec_SaysWhy(string json, string problem)
    {
        var spec = SpecFile.Parse(json);

        Assert.Contains(spec.Problems(), p => p.Contains(problem));
        Assert.Throws<SpecException>(() => Generator.Generate(1, spec));
    }
}
