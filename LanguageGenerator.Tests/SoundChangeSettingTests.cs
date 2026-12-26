namespace LanguageGenerator.Tests;

//the settings of sound changes and syllable contact, and the rules that draw the syllables and sounds
//a change needs
public class SoundChangeSettingTests
{
    [Fact]
    public void Generate_FreeLanguages_HaveTheirChangesInTheOrderTheyApply()
    {
        //a change written in goes where the order says, so the order has to be the one drawn
        Assert.All(GeneratedLanguages.Sample, l =>
        {
            Assert.Equal(SoundChange.SoundChangeOrder.Where(l.Phonology.SoundChanges.Contains), l.Phonology.SoundChanges);
            Assert.Equal(SoundChange.SyllableChangeOrder.Where(l.Phonology.SyllableChanges.Contains), l.Phonology.SyllableChanges);
        });
    }

    /*
      with no glides formed, a language with glides but neither ʔ nor h draws neither of these, and one
      is written in, which was glottal insertion whether or not it had the sounds. A random spec
      found this
     */
    [Fact]
    public void Generate_ValuesNeedingSoundsBesideOneThatDoesnt_AreWrittenInOnlyWithTheirSounds()
    {
        var spec = LanguageSpec.Free.Fix(Settings.GlideFormation, false)
            .Fix(Settings.Consonants, [Consonant.p, Consonant.t, Consonant.k, Consonant.j])
            .Fix(Settings.HiatusResolution, HiatusResolution.GlottalInsertion, HiatusResolution.VowelCoalescence);

        Assert.Equal(HiatusResolution.VowelCoalescence, Settings.HiatusResolution.Read(Generator.Generate(0, spec)));
    }

    [Fact]
    public void Generate_FreeLanguages_MakeOnlyTheirOwnChangesAcrossWords()
    {
        Assert.All(GeneratedLanguages.Sample, l => Assert.All(l.Phonology.Sandhi.AcrossWords, c => Assert.Contains(c, l.Phonology.SoundChanges)));
    }

    [Fact]
    public void Generate_ChangeFixedOff_KeepsTheSeedsLanguageWhereItHadNone()
    {
        var spec = LanguageSpec.Free.Fix(Settings.Lenition, false);
        var pairs = Enumerable.Range(0, 30).Select(seed => (Free: Generator.Generate(seed, LanguageSpec.Free), Fixed: Generator.Generate(seed, spec))).ToList();

        Assert.All(pairs, p => Assert.DoesNotContain(SoundChange.Lenition, p.Fixed.Phonology.SoundChanges));
        Assert.Contains(pairs, p => !p.Free.Phonology.SoundChanges.Contains(SoundChange.Lenition));
        Assert.All(pairs.Where(p => !p.Free.Phonology.SoundChanges.Contains(SoundChange.Lenition)),
            p => Assert.Equal(p.Free.Phonology.SoundChanges, p.Fixed.Phonology.SoundChanges));
    }

    [Fact]
    public void Generate_ExactVowelsWithoutSchwa_NeverReduce()
    {
        //the rules narrow the free setting to what these vowels allow, which is what a draw gives anyway
        var spec = SpecFile.Parse("""{ "vowels": ["a", "e", "i", "o", "u"] }""");

        Assert.All(Enumerable.Range(0, 20).Select(seed => Generator.Generate(seed, spec)), l => Assert.NotEqual(UnstressedVowels.Reduction, Settings.UnstressedVowels.Get(l.Phonology.SyllableChanges)));
    }

    public static TheoryData<string, string> Impossible => new()
    {
        { """{ "final-devoicing": true, "syllable-template": "CV" }""", "final-devoicing needs a syllable template with a coda" },
        { """{ "coda-weakening": true, "coda-restriction": "Nasals" }""", "coda-weakening needs codas that can be any consonant" },
        { """{ "syllable-contact": "NoRise", "syllable-template": ["CV", "CLV"] }""", "A syllable contact restriction needs" },
        { """{ "contact-repair": "CodaNasalization", "syllable-contact": "Any" }""", "A contact repair needs" },
        { """{ "unstressed-vowels": "Reduction", "vowels": ["a", "i", "u"] }""", "Unstressed reduction needs ə" },
        { """{ "compensatory-lengthening": true, "vowels": ["a", "i", "u"] }""", "compensatory-lengthening needs long vowels" },
        { """{ "vowel-harmony": "TongueRoot", "vowels": ["a", "e", "i", "o", "u"] }""", "Vowel harmony needs a pair" },
        { """{ "glide-formation": true, "consonants": ["p", "t", "k", "m", "n", "s"] }""", "glide-formation needs j or w" },
        { """{ "hiatus-resolution": "GlottalInsertion", "consonants": ["p", "t", "k", "m", "n", "s"] }""", "glottal insertion ʔ or h" },
        { """{ "lenition-across-words": true, "lenition": false }""", "lenition-across-words needs the change within words too" },
        { """{ "final-consonant-loss": true, "syllable-template": "CV" }""", "final-consonant-loss needs a syllable template with a coda" },
        { """{ "final-consonant-loss": true, "coda-restriction": "Nasals" }""", "final-consonant-loss needs codas that can be any consonant" },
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
