using static LanguageGenerator.Tests.Phrases;
using static LanguageGenerator.Tests.Clauses;
using static LanguageGenerator.Tests.Sentences;
namespace LanguageGenerator.Tests;

public class AgentNounTests
{
    private static Language Classified(Language language) =>
        language.Classified(NounFile.Parse("hunter HUM hunt-AGT"), new Dictionary<string, VerbClass>());

    private static Rendering HuntersSleep(Language language) =>
        Syntax.Realize(language, Hearers.Familiar, DogSleeps.WithEvent(e => e with { Subject = BareNoun("hunter", Number.Plural) }), "x");

    /*
      the noun is the verb's stem with the language's affix beside it, and its inflection goes outside
      both. A stem the noun's class builds for some cells can fuse a formative into the affix, so the
      affix is found by what it says
     */
    [Fact]
    public void Realize_AnAgentNoun_IsItsVerbWithTheAffix_InsideItsInflection()
    {
        var languages = GeneratedLanguages.Sample.Where(l => l.AgentNouns is AgentNouns.Affix).ToList();
        Assert.NotEmpty(languages);
        Assert.All(languages, l =>
        {
            var language = Classified(l);
            var affix = Assert.IsType<AgentNouns.Affix>(language.AgentNouns.Value).Marker;
            var sentence = HuntersSleep(language);
            var word = sentence.Words[IndexOf(sentence, "hunt")];
            var morphemes = word.Word.Morphemes.ToList();
            var root = morphemes.FindIndex(m => m.Value is Root);

            Assert.Equal(affix.Affix.Grammemes, Assert.IsType<Affix>(morphemes[affix.Side == Side.Before ? root - 1 : root + 1].Value).Grammemes);
            Assert.Contains(affix.Side == Side.Before ? "AGT-hunt" : "hunt-AGT", word.Gloss);
            var stem = word.Word.Stem;
            Assert.Equal(2, stem.End.Value - stem.Start.Value);
            Assert.All(morphemes.Take(stem.Start.Value).Concat(morphemes.Skip(stem.End.Value)), m => Assert.False(m.Value is Affix { Grammemes: [Derivation, ..] }));
        });
    }

    [Fact]
    public void NounFor_WithoutTheAffix_IsARootOfItsOwn()
    {
        var language = Classified(GeneratedLanguages.With(s => s.Fix(Settings.AgentNoun, AgentNounForm.Root)));

        Assert.Equal(language.WordCoiner.Noun("hunter"), language.NounFor("hunter"));
    }

    [Fact]
    public void NounFor_ANounTheFileDoesntDerive_IsARootOfItsOwn()
    {
        var language = Classified(GeneratedLanguages.With(s => s.Fix(Settings.AgentNoun, AgentNounForm.Affix)));

        Assert.Equal(language.WordCoiner.Noun("soldier"), language.NounFor("soldier"));
        Assert.NotEqual(language.WordCoiner.Noun("hunter"), language.NounFor("hunter"));
    }

    //an isolating language has no affix, so ruling out a root leaves it only a compound, which has to be a word
    [Fact]
    public void Generate_AgentNounsThatArentRoots_AreCompoundsInAnIsolatingLanguage()
    {
        var spec = LanguageSpec.Free.Fix(Settings.AgentNoun, AgentNounForm.Affix, AgentNounForm.Compound);

        var languages = Enumerable.Range(0, 60).AsParallel().AsOrdered().Select(seed => Generator.Generate(seed, spec)).ToList();

        Assert.All(languages, l => SpecTests.AssertMeets(l, spec));
        var isolating = languages.Where(l => l.MorphologicalProfile.Fusion == Fusion.Isolating).ToList();
        Assert.NotEmpty(isolating);
        Assert.All(isolating, l => Assert.IsType<AgentNouns.Compound>(l.AgentNouns.Value));
    }

    //Leipzig rule 6 puts what has no form of its own on the stem, so after its derivation
    [Fact]
    public void Gloss_CovertFeatures_GoAfterTheStem()
    {
        var hunt = new Root([Consonant.k, Vowel.a], "hunt", null, false, false);
        var agent = new Affix([Vowel.i], [Derivation.Agent], AffixAccent.None);
        var plural = new Affix([Consonant.s], [Number.Plural], AffixAccent.None);

        Assert.Equal("hunt-AGT[SG]", new Word([hunt, agent], [Number.Singular]).Gloss);
        Assert.Equal("AGT-hunt[NOM]-PL", new Word([agent, hunt, plural], [Case.Nominative]).Gloss);
    }
}
