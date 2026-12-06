namespace LanguageGenerator.Tests;

/*
  names carried over from the text: how their pronunciation is read, how each language says it with
  its own nearest sounds, and how the clause format and the sentence treat them
 */
public class ProperNameTests
{
    private static Pronunciation Said(string ipa) => Pronunciation.Parse(ipa, 1);

    private static string Sounds(Pronunciation pronunciation) => string.Concat(pronunciation.Sounds.Select(s => s.IpaSymbol));

    [Theory]
    [InlineData("/ˈmɑɹtə/", "mɑɹtə", 0)]
    [InlineData("/'mɑɹtə/", "mɑɹtə", 0)]
    [InlineData("/ʃɑɹˈlɒt/", "ʃɑɹlɒt", 1)]
    [InlineData("/ˈdʒeɪn/", "ʤein", 0)]
    [InlineData("/ˈtʃɑɹlz/", "ʧɑɹlz", 0)]
    [InlineData("/ˈbʌtn̩/", "bʌtən", 0)]
    [InlineData("/ˈpiːtɚ/", "piːtəɹ", 0)]
    [InlineData("/ˈæn.əˌbɛl/", "ænəbɛl", 0)]
    [InlineData("/ˈɡɹeɪs/", "gɹeis", 0)]
    [InlineData("/ˈɔːlə/", "ɔlə", 0)]
    [InlineData("/ˈanna/", "anna", 0)]
    [InlineData("/ˈanːa/", "anna", 0)]
    [InlineData("/mɑɹtə/", "mɑɹtə", null)]
    public void Parse_ReadsTheSoundsAndWhichVowelIsStressed(string ipa, string sounds, int? stressed)
    {
        var pronunciation = Said(ipa);

        Assert.Equal(sounds, Sounds(pronunciation));
        Assert.Equal(stressed, pronunciation.Stressed);
        Assert.Equal(ipa, pronunciation.ToString());
    }

    [Theory]
    [InlineData("mɑɹtə", "between slashes")]
    [InlineData("/ˈmɑˈɹtə/", "more than one stress")]
    [InlineData("/mɑɹtəˈ/", "ends with ˈ")]
    [InlineData("/ːmɑ/", "starts with ː")]
    [InlineData("/ɹ/", "no vowel")]
    [InlineData("/mɑ#tə/", "'#'")]
    [InlineData("/mɑ̩/", "isn't a consonant")]
    public void Parse_BadIpa_SaysWhatsWrong(string ipa, string message)
    {
        var error = Assert.Throws<ClauseFormatException>(() => Pronunciation.Parse(ipa, 4));

        Assert.Contains(message, error.Message);
        Assert.Contains("Line 4", error.Message);
    }

    //five vowels and a few consonants, as many languages have, commonest first as a generated inventory is
    private static readonly List<Vowel> FiveVowels = [Vowel.a, Vowel.e, Vowel.i, Vowel.o, Vowel.u];
    private static readonly List<Consonant> Few = [Consonant.t, Consonant.n, Consonant.k, Consonant.m, Consonant.s, Consonant.p, Consonant.l, Consonant.r, Consonant.h];

    private static Phonology Small(SyllableTemplate template, ClusterRepair repair, bool freeStress) =>
        TestData.Phonology(template, repair, Few) with
        {
            Vowels = FiveVowels,
            SyllableRule = new SyllableRule(template, FiveVowels, Few),
            Allophones = Generator.SelectAllophones(FiveVowels, Few),
            Stress = new StressSystem(Stress.Penultimate, freeStress),
        };

    [Theory]
    [InlineData("θ", "s")]
    [InlineData("ɹ", "r")]
    [InlineData("ʃ", "s")]
    [InlineData("b", "p")]
    [InlineData("ŋ", "n")]
    [InlineData("f", "p")]
    [InlineData("x", "k")]
    [InlineData("ʧ", "s")]
    [InlineData("ɒ", "o")]
    [InlineData("ɑ", "a")]
    [InlineData("ʌ", "a")]
    [InlineData("ɛ", "e")]
    [InlineData("iː", "i")]
    [InlineData("t", "t")]
    public void Nearest_IsThePhonemeClosestInItsFeatures(string sound, string nearest)
    {
        var phonology = Small(SyllableTemplates.CV, ClusterRepair.Epenthesis, false);

        Assert.Equal(nearest, phonology.Nearest(Assert.Single(Said($"/{sound}a/").Sounds.Take(1))).IpaSymbol);
    }

    [Fact]
    public void Nearest_IsAlwaysAPhoneme()
    {
        var phonology = Small(SyllableTemplates.CV, ClusterRepair.Epenthesis, false);

        Assert.All(Phoneme.Every.Concat(Vowel.SourceOnly), sound => Assert.True(phonology.IsPhoneme(phonology.Nearest(sound)), sound.IpaSymbol));
    }

    [Fact]
    public void NameRoot_SaysEachSoundAsTheNearestPhoneme_AndADiphthongItLacksAsTwoVowels()
    {
        var root = Small(SyllableTemplates.CVF, ClusterRepair.Epenthesis, false).NameRoot("Hollow", Said("/ˈhɒloʊ/"));

        Assert.Equal("holou", string.Concat(root.Form.Select(p => p.IpaSymbol)));
        Assert.Equal("Hollow", root.Meaning);
        Assert.True(root.IsName);
    }

    [Fact]
    public void NameRoot_KeepsADiphthongTheLanguageHas()
    {
        var root = TestData.Phonology(SyllableTemplates.CVF, ClusterRepair.Epenthesis).NameRoot("Hollow", Said("/ˈhɒloʊ/"));

        Assert.Equal(Vowel.ou, root.Form[^1]);
    }

    //the stress is kept only where a root can store one, and on the vowel it was on, counting a split diphthong as two
    [Theory]
    [InlineData(true, 2)]
    [InlineData(false, null)]
    public void NameRoot_KeepsTheStressOnlyWhereStressIsFree(bool free, int? accent)
    {
        var root = Small(SyllableTemplates.CVF, ClusterRepair.Epenthesis, free).NameRoot("Rowena", Said("/roʊˈinə/"));

        Assert.Equal("rouina", string.Concat(root.Form.Select(p => p.IpaSymbol)));
        Assert.Equal(accent, root.Accent);
    }

    [Fact]
    public void NameRoot_TheSameNameTwice_IsTheSameRoot()
    {
        var phonology = Small(SyllableTemplates.CVF, ClusterRepair.Epenthesis, false);

        Assert.Equal(phonology.NameRoot("Marta", Said("/ˈmɑɹtə/")), phonology.NameRoot("Marta", Said("/ˈmɑɹtə/")));
    }

    //a language that drops consonants from clusters still keeps every sound of a name, breaking its clusters up instead
    [Fact]
    public void Realize_ANameInALanguageThatDropsConsonants_IsRepairedByEpenthesis()
    {
        var phonology = Small(SyllableTemplates.CV, ClusterRepair.Deletion, false) with { EpentheticVowel = Vowel.e };
        var name = phonology.NameRoot("Marta", Said("/ˈmɑɹtə/"));
        var noun = name with { Meaning = "marta", IsName = false };

        Assert.Equal("mareta", string.Concat(phonology.Realize(new Word([name])).Phonemes.Select(p => p.IpaSymbol)));
        Assert.Equal("mata", string.Concat(phonology.Realize(new Word([noun])).Phonemes.Select(p => p.IpaSymbol)));
    }

    private static readonly Orthography Capitalizing = new(Phoneme.Every.ToDictionary(p => p, p => p.IpaSymbol), StressSpelling.Unmarked, capitalizesNames: true);

    [Fact]
    public void Spell_ANameStartsWithACapital_AfterAnyPrefix()
    {
        var phonology = Small(SyllableTemplates.CVF, ClusterRepair.Epenthesis, false);
        var name = phonology.NameRoot("Marta", Said("/ˈmɑɹtə/"));
        var prefix = new Affix([Consonant.k, Vowel.o], [Case.Accusative], AffixAccent.None);
        var suffix = new Affix([Consonant.n], [Case.Accusative], AffixAccent.None);

        Assert.Equal("Marta", phonology.Realize(new Word([name])).Spell(Capitalizing));
        Assert.Equal("koMartan",phonology.Realize(new Word([prefix, name, suffix])).Spell(Capitalizing));
        Assert.Equal("marta", phonology.Realize(new Word([name])).Spell(Orthography.Ipa));
        Assert.Equal("marta", phonology.Realize(new Word([name with { IsName = false }])).Spell(Capitalizing));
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
    [InlineData("see.PST  subject:(Marta old)  object:dog", "")]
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

        Assert.Equal(["Jean-Luc", "O'Brien"], ClauseFile.Nouns(entries).Select(n => n.Noun));
    }
}
