namespace LanguageGenerator.Tests;

public class SoundChangeTests
{
    private static readonly Phoneme[] Ka = [Consonant.k, Vowel.a];

    private static string Surface(SyllableTemplate template, SoundChange change, params Phoneme[][] morphemes) =>
        string.Concat(TestData.Phonology(template, ClusterRepair.Epenthesis, change).Realize(TestData.Word(morphemes)).Phonemes.Select(p => p.IpaSymbol));

    //a phonology that can't say these sounds, as phonemes or allophones
    private static Phonology Without(Phonology phonology, params Phoneme[] sounds) => phonology with
    {
        Vowels = [.. phonology.Vowels.Where(v => !sounds.Contains(v))],
        Consonants = [.. phonology.Consonants.Where(c => !sounds.Contains(c))],
        Allophones = [.. phonology.Allophones.Where(a => !sounds.Contains(a))],
    };

    [Theory]
    [InlineData("p", "ɸ")]
    [InlineData("b", "β")]
    [InlineData("t", "θ")]
    [InlineData("d", "ð")]
    [InlineData("k", "x")]
    [InlineData("g", "ɣ")]
    [InlineData("ʧ", "ʃ")]
    [InlineData("ʤ", "ʒ")]
    [InlineData("c", "ç")]
    [InlineData("ɟ", "j")]
    public void Lenition_BetweenVowels_WeakensAStop(string stop, string weakened)
    {
        var consonant = Consonant.All.Single(c => c.IpaSymbol == stop);

        Assert.Equal($"ka{weakened}a", Surface(SyllableTemplates.CV, SoundChange.Lenition, [.. Ka, consonant, Vowel.a]));
    }

    [Fact]
    public void Lenition_UnableToSayTheLikeliestSound_TakesTheNext()
    {
        var phonology = Without(TestData.Phonology(SyllableTemplates.CV, ClusterRepair.Epenthesis, SoundChange.Lenition), Consonant.θ);

        var surface = phonology.Realize(TestData.Word([Vowel.a, Consonant.t, Vowel.a]));

        Assert.Equal("asa", string.Concat(surface.Phonemes.Select(p => p.IpaSymbol)));
    }

    /*
      a language without θ says the t of ata as θ, as Tuscan does, but still has a t there, so it
      writes one, and the θ fills the slot t does
     */
    [Fact]
    public void Lenition_ToASoundTheLanguageLacks_MakesAnAllophone()
    {
        List<Consonant> noθ = [.. Consonant.All.Where(c => c != Consonant.θ)];
        var phonology = TestData.Phonology(SyllableTemplates.CV, ClusterRepair.Epenthesis, noθ, SoundChange.Lenition);

        var surface = phonology.Realize(TestData.Word([Vowel.a, Consonant.t, Vowel.a]));

        Assert.Equal("aθa", string.Concat(surface.Phonemes.Select(p => p.IpaSymbol)));
        Assert.Equal("ata", string.Concat(surface.Realized.Select(p => p.IpaSymbol)));
        Assert.Equal("ata", surface.Spell(Orthography.Ipa));
        Assert.Equal("ˈa.θa", surface.Transcribed());
        Assert.Equal("a.ta", surface.Syllabified(Orthography.Ipa));
    }

    //where the language has the sound as a phoneme, the stop merges into it, and is written as it
    [Fact]
    public void Lenition_ToAPhoneme_MergesIntoIt()
    {
        var surface = TestData.Phonology(SyllableTemplates.CV, ClusterRepair.Epenthesis, SoundChange.Lenition).Realize(TestData.Word([Vowel.a, Consonant.t, Vowel.a]));

        Assert.Equal("aθa", surface.Spell(Orthography.Ipa));
        Assert.Equal("aθa", string.Concat(surface.Realized.Select(p => p.IpaSymbol)));
    }

    [Fact]
    public void NasalAssimilation_BeforeAVelar_GivesAVelarNasal()
    {
        Assert.Equal("kaŋka", Surface(SyllableTemplates.CVF, SoundChange.NasalAssimilation, [.. Ka, Consonant.n], Ka));
    }

    [Theory]
    [InlineData(CodaRestriction.SingleNasal, "kanka")]
    [InlineData(CodaRestriction.Nasals, "kaŋka")]
    public void NasalAssimilation_WhereTheNewNasalCantCloseTheSyllable_KeepsTheOldOne(CodaRestriction codas, string expected)
    {
        //where only n can close a syllable, n before k stays n rather than merging into a ŋ phoneme
        //that cluster repair would delete, which made kan-ka kaka
        var phonology = TestData.Phonology(SyllableTemplates.CVF, ClusterRepair.Deletion, SoundChange.NasalAssimilation) with
        {
            SyllableRule = new SyllableRule(SyllableTemplates.CVF, TestData.Vowels, TestData.Consonants, codas),
        };

        Assert.Equal(expected, string.Concat(phonology.Realize(TestData.Word([.. Ka, Consonant.n], Ka)).Phonemes.Select(p => p.IpaSymbol)));
    }

    //Japanese has no ŋ of its own, but says its n as ŋ before k, which it still writes as n
    [Fact]
    public void NasalAssimilation_WhereOnlyNClosesASyllableAndŊIsNoPhoneme_SaysTheNAsŊ()
    {
        List<Consonant> noŊ = [.. Consonant.All.Where(c => c != Consonant.ŋ)];
        var phonology = TestData.Phonology(SyllableTemplates.CVF, ClusterRepair.Deletion, noŊ, SoundChange.NasalAssimilation) with
        {
            SyllableRule = new SyllableRule(SyllableTemplates.CVF, TestData.Vowels, noŊ, CodaRestriction.SingleNasal),
        };

        var surface = phonology.Realize(TestData.Word([.. Ka, Consonant.n], Ka));

        Assert.Equal("kaŋka", string.Concat(surface.Phonemes.Select(p => p.IpaSymbol)));
        Assert.Equal("kanka", surface.Spell(Orthography.Ipa));
    }

    [Fact]
    public void Realize_GeneratedLanguagesWithNasalAssimilation_NeverLoseANasalToIt()
    {
        //every nasal survives, assimilated or not. A nasal before another nasal can become its double
        //and merge with it, as Latin in- + m- gave imm-, so roots with two nasals together are left out
        bool IsNasal(Phoneme p) => p is Consonant { Manner: ConsonantManner.Nasal };
        int Nasals(SurfaceForm form) => form.Phonemes.Count(IsNasal);
        Assert.All(GeneratedLanguages.Sample.Where(l => l.Phonology.SoundChanges.Contains(SoundChange.NasalAssimilation)), l =>
        {
            var without = l.Phonology with { SoundChanges = [.. l.Phonology.SoundChanges.Where(c => c != SoundChange.NasalAssimilation)] };
            var roots = l.Lexicon.Words.Where(x => !x.Root.Form.Zip(x.Root.Form.Skip(1)).Any(pair => IsNasal(pair.First) && IsNasal(pair.Second)));
            Assert.All(roots, x => Assert.Equal(Nasals(without.Realize(new Word([x.Root]))), Nasals(l.Phonology.Realize(new Word([x.Root])))));
        });
    }

    [Theory]
    [InlineData("b", "β", "v")]
    [InlineData("g", "ɣ", "w")]
    public void Lenition_UnableToSayTheFricativeAtItsPlace_TakesTheNearestSound(string stop, string fricative, string weakened)
    {
        Consonant Sound(string ipa) => Consonant.All.Single(c => c.IpaSymbol == ipa);
        var phonology = Without(TestData.Phonology(SyllableTemplates.CV, ClusterRepair.Epenthesis, SoundChange.Lenition), Sound(fricative));

        var surface = phonology.Realize(TestData.Word([Vowel.a, Sound(stop), Vowel.a]));

        Assert.Equal($"a{weakened}a", string.Concat(surface.Phonemes.Select(p => p.IpaSymbol)));
    }

    [Fact]
    public void Lenition_NotBetweenVowels_LeavesAStopAlone()
    {
        Assert.Equal("pat", Surface(SyllableTemplates.CVF, SoundChange.Lenition, [Consonant.p, Vowel.a, Consonant.t]));
    }

    [Fact]
    public void Lenition_UnableToSayAnySoundItWeakensTo_LeavesAStopAlone()
    {
        var phonology = Without(TestData.Phonology(SyllableTemplates.CV, ClusterRepair.Epenthesis, SoundChange.Lenition), Consonant.ɸ, Consonant.f);

        var surface = phonology.Realize(TestData.Word([Vowel.a, Consonant.p, Vowel.a]));

        Assert.Equal("apa", string.Concat(surface.Phonemes.Select(p => p.IpaSymbol)));
    }

    [Theory]
    [InlineData("p", "d", "bd")]
    [InlineData("b", "t", "pt")]
    [InlineData("s", "d", "zd")]
    [InlineData("p", "t", "pt")]
    [InlineData("p", "n", "pn")]
    public void VoicingAssimilation_TakesTheVoicingOfTheObstruentAfter(string first, string second, string result)
    {
        Consonant Sound(string ipa) => Consonant.All.Single(c => c.IpaSymbol == ipa);

        var surface = TestData.Phonology(SyllableTemplates.CVF, ClusterRepair.Deletion, SoundChange.VoicingAssimilation);
        Morpheme morpheme = new Root([], "dog", null, false, false);
        var changed = SoundChange.VoicingAssimilation.Apply([new(Vowel.a, Vowel.a, morpheme, 0, false, false), new(Sound(first), Sound(first), morpheme, 0, false, false), new(Sound(second), Sound(second), morpheme, 0, false, false), new(Vowel.a, Vowel.a, morpheme, 0, false, false)], surface);

        Assert.Equal($"a{result}a", string.Concat(changed.Select(s => s.Phoneme.IpaSymbol)));
    }

    [Fact]
    public void FinalDevoicing_DevoicesOnlyAtTheEndOfAWord()
    {
        Assert.Equal("dap", Surface(SyllableTemplates.CVF, SoundChange.FinalDevoicing, [Consonant.d, Vowel.a, Consonant.b]));
        Assert.Equal("kaban", Surface(SyllableTemplates.CVF, SoundChange.FinalDevoicing, [.. Ka, Consonant.b, Vowel.a, Consonant.n]));
    }

    [Fact]
    public void VowelElision_AtAMorphemeBoundary_LosesTheFirstVowel()
    {
        Assert.Equal("ki", Surface(SyllableTemplates.CV, SoundChange.VowelElision, Ka, [Vowel.i]));
        //within a morpheme, the vowels stay
        Assert.Equal("kaai", Surface(SyllableTemplates.CV, SoundChange.VowelElision, [.. Ka, Vowel.a, Vowel.i]));
    }

    [Fact]
    public void VowelElision_OfAWholeMorpheme_LeavesItEmptyInTheSegmentation()
    {
        var surface = TestData.Phonology(SyllableTemplates.CV, ClusterRepair.Epenthesis, SoundChange.VowelElision).Realize(TestData.Word(Ka, [Vowel.a], [Vowel.i]));

        Assert.Equal("ki", string.Concat(surface.Phonemes.Select(p => p.IpaSymbol)));
        Assert.Contains("∅", surface.Segmented(Orthography.Ipa));
    }

    [Theory]
    [InlineData("a", "aː")]
    [InlineData("e", "eː")]
    [InlineData("i", "iː")]
    [InlineData("o", "oː")]
    [InlineData("u", "uː")]
    [InlineData("æ", null)]
    [InlineData("ɛ", null)]
    [InlineData("ɔ", null)]
    [InlineData("ə", null)]
    [InlineData("aː", null)]
    [InlineData("ai", null)]
    public void Lengthened_GivesTheSameVowelHeldLonger(string vowel, string? lengthened)
    {
        Assert.Equal(lengthened, Vowel.All.Single(v => v.IpaSymbol == vowel).Lengthened?.IpaSymbol);
    }

    [Fact]
    public void Shortened_GivesTheSameVowelHeldShorter()
    {
        Assert.Same(Vowel.a, Vowel.aː.Shortened);
        Assert.Same(Vowel.u, Vowel.uː.Shortened);
        Assert.Null(Vowel.a.Shortened);
        Assert.Null(Vowel.ai.Shortened);
    }

    [Fact]
    public void VowelWith_ChangesOnlyTheFeaturesGiven()
    {
        Assert.Same(Vowel.i, Vowel.ɛ.With(height: VowelHeight.Close));
        Assert.Same(Vowel.u, Vowel.ɔ.With(height: VowelHeight.Close));
        Assert.Same(Vowel.ɨ, Vowel.ə.With(height: VowelHeight.Close));
        //an allophone-only vowel is a sound like any other
        Assert.Same(Vowel.ɪ, Vowel.i.With(height: VowelHeight.NearClose));
        //there's no open front vowel, since a is central and æ near-open
        Assert.Null(Vowel.a.With(backness: VowelFrontness.Front));
        Assert.Null(Vowel.ai.With(@long: true));
    }

    [Fact]
    public void ConsonantWith_ChangesOnlyTheFeaturesGivenAndKeepsAspirationAndLabialization()
    {
        Assert.Same(Consonant.d, Consonant.t.With(voiced: true));
        Assert.Same(Consonant.x, Consonant.k.With(manner: ConsonantManner.Fricative));
        Assert.Same(Consonant.ɸ, Consonant.p.With(manner: ConsonantManner.Fricative));
        Assert.Null(Consonant.pʰ.With(voiced: true));
        Assert.Same(Consonant.gʷ, Consonant.kʷ.With(voiced: true));
    }

    private static string Contracted(IReadOnlyList<Vowel> vowels, params Phoneme[][] morphemes)
    {
        var phonology = TestData.Phonology(SyllableTemplates.CV, ClusterRepair.Epenthesis, SoundChange.VowelCoalescence) with { Vowels = [.. vowels] };

        return string.Concat(phonology.Realize(TestData.Word(morphemes)).Phonemes.Select(p => p.IpaSymbol));
    }

    [Theory]
    [InlineData("a", "a", "aː")]
    [InlineData("a", "i", "eː")]
    [InlineData("i", "a", "eː")]
    [InlineData("a", "u", "oː")]
    [InlineData("e", "o", "oː")]
    [InlineData("o", "e", "oː")]
    [InlineData("a", "e", "ɛ")]
    [InlineData("a", "aː", "aː")]
    [InlineData("ə", "a", "a")]
    [InlineData("a", "ə", "a")]
    [InlineData("ə", "ə", "ə")]
    public void VowelCoalescence_MergesVowelsThatMeet(string first, string second, string merged)
    {
        Vowel Sound(string ipa) => Vowel.All.Single(v => v.IpaSymbol == ipa);

        Assert.Equal($"k{merged}", Contracted(Vowel.All, [Consonant.k, Sound(first)], [Sound(second)]));
    }

    [Fact]
    public void VowelCoalescence_WithinAMorpheme_MergesToo()
    {
        Assert.Equal("keː", Contracted(Vowel.All, [.. Ka, Vowel.i]));
    }

    [Fact]
    public void VowelCoalescence_OfThreeVowels_LeavesOne()
    {
        Assert.Equal("kaː", Contracted(Vowel.All, [.. Ka, Vowel.a, Vowel.a]));
    }

    [Fact]
    public void VowelCoalescence_WithoutLongVowels_KeepsTheShortOne()
    {
        Assert.Equal("ka", Contracted([Vowel.a, Vowel.i, Vowel.u], Ka, [Vowel.a]));
    }

    [Fact]
    public void VowelCoalescence_WithoutTheHalfwayVowel_TakesTheNearest()
    {
        Assert.Equal("ki", Contracted([Vowel.i, Vowel.a, Vowel.u], [Consonant.k, Vowel.i], [Vowel.a]));
    }

    [Fact]
    public void VowelCoalescence_LeavesVowelsApartAlone()
    {
        Assert.Equal("kala", Contracted(Vowel.All, Ka, [Consonant.l, Vowel.a]));
    }

    [Fact]
    public void VowelCoalescence_OfAWholeSuffix_LeavesItEmptyInTheSegmentation()
    {
        var surface = TestData.Phonology(SyllableTemplates.CV, ClusterRepair.Epenthesis, SoundChange.VowelCoalescence).Realize(TestData.Word(Ka, [Vowel.i]));

        Assert.Contains("∅", surface.Segmented(Orthography.Ipa));
    }

    //coalescence merges whatever glide formation leaves, and a language only inserts a glottal
    //consonant if it has one, so in either, vowels never meet
    [Theory]
    [InlineData("coalescence")]
    [InlineData("glottal insertion")]
    public void Generate_LanguagesWithCoalescenceOrGlottalInsertion_NeverLetVowelsMeet(string strategy)
    {
        var change = strategy == "coalescence" ? SoundChange.VowelCoalescence : SoundChange.GlottalInsertion;
        var resolving = GeneratedLanguages.Sample.Where(l => l.Phonology.SoundChanges.Contains(change)).ToList();

        Assert.NotEmpty(resolving);
        Assert.All(resolving, l => Assert.All(GeneratedLanguages.AllWords(l).Select(l.Phonology.Realize), surface =>
        {
            var phonemes = surface.Phonemes.ToList();
            Assert.DoesNotContain(Enumerable.Range(1, phonemes.Count - 1), i => phonemes[i] is Vowel && phonemes[i - 1] is Vowel);
        }));
    }

    //p voices to b, and then b weakens to v, so one change feeds the next
    [Fact]
    public void Realize_ChangesInOrder_CanFeedEachOther()
    {
        var phonology = TestData.Phonology(SyllableTemplates.CV, ClusterRepair.Epenthesis, SoundChange.IntervocalicVoicing, SoundChange.Lenition);

        Assert.Equal("aβa", string.Concat(phonology.Realize(TestData.Word([Vowel.a, Consonant.p, Vowel.a])).Phonemes.Select(p => p.IpaSymbol)));
    }

    [Fact]
    public void Generate_AnyLanguage_OnlyDevoicesFinallyIfSyllablesCanEndInAConsonant()
    {
        Assert.All(GeneratedLanguages.Sample.Where(l => l.Phonology.SoundChanges.Contains(SoundChange.FinalDevoicing)),
            l => Assert.Contains(l.Phonology.SyllableRule.Template.Slots, s => s is Slot.Final));
    }

    [Fact]
    public void SelectSoundChanges_WithoutVowelsToPair_DrawsNoHarmony()
    {
        var rand = new Random(1);
        var rule = new SyllableRule(SyllableTemplates.CVF, TestData.Vowels, TestData.Consonants);
        var drawn = Enumerable.Range(0, 2000).SelectMany(_ => Generator.SelectSoundChanges(rand, rule, [Vowel.a, Vowel.i, Vowel.ə])).ToList();

        Assert.DoesNotContain(SoundChange.FrontBackHarmony, drawn);
        Assert.DoesNotContain(SoundChange.TongueRootHarmony, drawn);
    }

    private static readonly SoundChange[] MainHiatusResolutions =
        [SoundChange.VowelElision, SoundChange.VowelCoalescence, SoundChange.GreekContraction, SoundChange.GlideInsertion, SoundChange.GlottalInsertion];

    [Fact]
    public void Generate_AnyLanguage_ResolvesHiatusAfterHarmonyAndFusionAndGlidesBeforeTheRest()
    {
        Assert.All(GeneratedLanguages.Sample, l =>
        {
            var changes = l.Phonology.SoundChanges.ToList();
            var fusion = changes.IndexOf(SoundChange.IdenticalVowelFusion);
            var glides = changes.IndexOf(SoundChange.GlideFormation);
            var main = MainHiatusResolutions.Select(c => changes.IndexOf(c)).Max();
            Assert.True(fusion > changes.IndexOf(SoundChange.FrontBackHarmony) && fusion > changes.IndexOf(SoundChange.TongueRootHarmony));
            Assert.True(glides < 0 || glides > fusion);
            Assert.True(main < 0 || main > Math.Max(fusion, glides));
        });
    }

    [Fact]
    public void Generate_AnyLanguage_HasAtMostOneMainWayWithVowelsThatMeet()
    {
        Assert.All(GeneratedLanguages.Sample, l => Assert.True(MainHiatusResolutions.Count(l.Phonology.SoundChanges.Contains) <= 1));
    }

    [Fact]
    public void Generate_LanguagesWithCoalescence_AlwaysFormGlidesFirst()
    {
        Assert.All(GeneratedLanguages.Sample.Where(l => l.Phonology.SoundChanges.Contains(SoundChange.VowelCoalescence)
                && l.Phonology.Consonants.Any(c => c == Consonant.j || c == Consonant.w)),
            l => Assert.Contains(SoundChange.GlideFormation, l.Phonology.SoundChanges));
    }

    [Fact]
    public void GlideFormation_CloseVowelBeforeAnother_BecomesAGlideWhereTheSyllableAllowsIt()
    {
        //CLV lets k come before j; CV has room for only one consonant, so the i stays
        Assert.Equal("kja", Surface(SyllableTemplates.CLV, SoundChange.GlideFormation, [Consonant.k, Vowel.i], [Vowel.a]));
        Assert.Equal("kwe", Surface(SyllableTemplates.CLV, SoundChange.GlideFormation, [Consonant.k, Vowel.u], [Vowel.e]));
        Assert.Equal("kia", Surface(SyllableTemplates.CV, SoundChange.GlideFormation, [Consonant.k, Vowel.i], [Vowel.a]));
        //after a vowel, the glide starts the syllable alone
        Assert.Equal("ajo", Surface(SyllableTemplates.CV, SoundChange.GlideFormation, [Vowel.a, Vowel.i], [Vowel.o]));
        //before a consonant, nothing happens
        Assert.Equal("kita", Surface(SyllableTemplates.CLV, SoundChange.GlideFormation, [Consonant.k, Vowel.i], [Consonant.t, Vowel.a]));
    }

    [Fact]
    public void GlideFormation_AtTheStartOfAWord_NeedsTheWholeClusterToBeAnOnset()
    {
        //m can't come before w, and with nothing before it, m can't close a syllable instead
        Assert.Equal("mua", Surface(SyllableTemplates.CLVF, SoundChange.GlideFormation, [Consonant.m, Vowel.u], [Vowel.a]));
        //after a vowel it can, so the w starts the next syllable
        Assert.Equal("amwa", Surface(SyllableTemplates.CLVF, SoundChange.GlideFormation, [Vowel.a, Consonant.m, Vowel.u], [Vowel.a]));
    }

    [Theory]
    [InlineData("a", "e", "aː")]
    [InlineData("e", "a", "eː")]
    [InlineData("e", "o", "oː")]
    [InlineData("a", "o", "oː")]
    [InlineData("o", "a", "oː")]
    [InlineData("ə", "a", "aː")]
    public void GreekContraction_NonCloseVowels_MergeIntoTheRoundedOrTheFirst(string first, string second, string merged)
    {
        Vowel Sound(string ipa) => Vowel.All.Single(v => v.IpaSymbol == ipa);

        Assert.Equal($"k{merged}", Surface(SyllableTemplates.CV, SoundChange.GreekContraction, [Consonant.k, Sound(first)], [Sound(second)]));
    }

    [Fact]
    public void GreekContraction_CloseVowels_DontContract()
    {
        Assert.Equal("kai", Surface(SyllableTemplates.CV, SoundChange.GreekContraction, Ka, [Vowel.i]));
        Assert.Equal("kia", Surface(SyllableTemplates.CV, SoundChange.GreekContraction, [Consonant.k, Vowel.i], [Vowel.a]));
    }

    [Theory]
    [InlineData("i", "a", "kija")]
    [InlineData("e", "o", "kejo")]
    [InlineData("u", "a", "kuwa")]
    [InlineData("o", "e", "kowe")]
    [InlineData("a", "o", "kawo")]
    [InlineData("a", "e", "kaje")]
    public void GlideInsertion_PutsTheGlideThatGoesWithTheFirstVowelBetween(string first, string second, string expected)
    {
        Vowel Sound(string ipa) => Vowel.All.Single(v => v.IpaSymbol == ipa);

        Assert.Equal(expected, Surface(SyllableTemplates.CV, SoundChange.GlideInsertion, [Consonant.k, Sound(first)], [Sound(second)]));
    }

    [Fact]
    public void GlottalInsertion_PutsAGlottalStopBetweenOrHWithoutOne()
    {
        Assert.Equal("kaʔi", Surface(SyllableTemplates.CV, SoundChange.GlottalInsertion, Ka, [Vowel.i]));

        List<Consonant> noʔ = [.. Consonant.All.Where(c => c != Consonant.ʔ)];
        var phonology = TestData.Phonology(SyllableTemplates.CV, ClusterRepair.Epenthesis, noʔ, SoundChange.GlottalInsertion);
        Assert.Equal("kahi", string.Concat(phonology.Realize(TestData.Word(Ka, [Vowel.i])).Phonemes.Select(p => p.IpaSymbol)));
    }

    [Fact]
    public void GlottalInsertion_TheInsertedConsonant_BelongsToTheMorphemeAfterIt()
    {
        var surface = TestData.Phonology(SyllableTemplates.CV, ClusterRepair.Epenthesis, SoundChange.GlottalInsertion).Realize(TestData.Word(Ka, [Vowel.i]));

        Assert.Equal("ka-ʔi", surface.Segmented(Orthography.Ipa));
        Assert.Equal("ka.ʔi", surface.Syllabified(Orthography.Ipa));
    }

    //a change that depends on syllables, applied to a word of one morpheme in a CVF language
    private static SurfaceForm Syllabic(SoundChange change, params Phoneme[] sounds) =>
        (TestData.Phonology(SyllableTemplates.CVF, ClusterRepair.Epenthesis) with { SyllableChanges = [change] }).Realize(TestData.Word(sounds));

    private static string Sounds(SurfaceForm form) => string.Concat(form.Phonemes.Select(p => p.IpaSymbol));

    [Fact]
    public void CodaDevoicing_DevoicesAtTheEndOfAnySyllable()
    {
        Assert.Equal("tak", Sounds(Syllabic(SoundChange.CodaDevoicing, Consonant.t, Vowel.a, Consonant.g)));
        Assert.Equal("takma", Sounds(Syllabic(SoundChange.CodaDevoicing, Consonant.t, Vowel.a, Consonant.g, Consonant.m, Vowel.a)));
    }

    [Fact]
    public void CodaDevoicing_LeavesAnOnsetAlone()
    {
        Assert.Equal("taga", Sounds(Syllabic(SoundChange.CodaDevoicing, Consonant.t, Vowel.a, Consonant.g, Vowel.a)));
    }

    //a suffix's vowel makes the g an onset, as German Tage does
    [Fact]
    public void CodaDevoicing_AcrossAMorphemeBoundary_GoesBySyllablesNotMorphemes()
    {
        var phonology = TestData.Phonology(SyllableTemplates.CVF, ClusterRepair.Epenthesis) with { SyllableChanges = [SoundChange.CodaDevoicing] };

        Assert.Equal("taga", Sounds(phonology.Realize(TestData.Word([Consonant.t, Vowel.a, Consonant.g], [Vowel.a]))));
    }

    [Fact]
    public void CodaWeakening_WeakensAnSClosingASyllable()
    {
        Assert.Equal("pah", Sounds(Syllabic(SoundChange.CodaWeakening, Consonant.p, Vowel.a, Consonant.s)));
        Assert.Equal("pahta", Sounds(Syllabic(SoundChange.CodaWeakening, Consonant.p, Vowel.a, Consonant.s, Consonant.t, Vowel.a)));
        Assert.Equal("pasa", Sounds(Syllabic(SoundChange.CodaWeakening, Consonant.p, Vowel.a, Consonant.s, Vowel.a)));
    }

    [Fact]
    public void CodaWeakening_UnableToSayH_LeavesTheSAlone()
    {
        var phonology = Without(TestData.Phonology(SyllableTemplates.CVF, ClusterRepair.Epenthesis) with { SyllableChanges = [SoundChange.CodaWeakening] }, Consonant.h);

        Assert.Equal("pas", Sounds(phonology.Realize(TestData.Word([Consonant.p, Vowel.a, Consonant.s]))));
    }

    //Andalusian Spanish has no h of its own, but says the s of estas as one
    [Fact]
    public void CodaWeakening_WithoutHAsAPhoneme_SaysTheSAsH()
    {
        List<Consonant> noH = [.. Consonant.All.Where(c => c != Consonant.h)];
        var phonology = TestData.Phonology(SyllableTemplates.CVF, ClusterRepair.Epenthesis, noH) with { SyllableChanges = [SoundChange.CodaWeakening] };

        var surface = phonology.Realize(TestData.Word([Consonant.p, Vowel.a, Consonant.s]));

        Assert.Equal("pah", Sounds(surface));
        Assert.Equal("pas", surface.Spell(Orthography.Ipa));
    }

    [Fact]
    public void ClosedSyllableLaxing_OpensAVowelOnlyInAClosedSyllable()
    {
        Assert.Equal("pɛt", Sounds(Syllabic(SoundChange.ClosedSyllableLaxing, Consonant.p, Vowel.e, Consonant.t)));
        Assert.Equal("kɔl", Sounds(Syllabic(SoundChange.ClosedSyllableLaxing, Consonant.k, Vowel.o, Consonant.l)));
        Assert.Equal("peta", Sounds(Syllabic(SoundChange.ClosedSyllableLaxing, Consonant.p, Vowel.e, Consonant.t, Vowel.a)));
    }

    //ɪ and ʊ are never phonemes, only what i and u become
    [Fact]
    public void ClosedSyllableLaxing_OpensACloseVowelToOneThatsOnlyAnAllophone()
    {
        var form = Syllabic(SoundChange.ClosedSyllableLaxing, Consonant.p, Vowel.i, Consonant.t, Consonant.k, Vowel.u, Consonant.l);

        Assert.Equal("pɪtkʊl", Sounds(form));
        Assert.Equal("pitkul", form.Spell(Orthography.Ipa));
    }

    [Fact]
    public void ClosedSyllableLaxing_UnableToSayTheOpenVowel_LeavesTheVowelAlone()
    {
        var phonology = (TestData.Phonology(SyllableTemplates.CVF, ClusterRepair.Epenthesis) with { Vowels = [Vowel.a, Vowel.e], SyllableChanges = [SoundChange.ClosedSyllableLaxing] });

        Assert.Equal("pet", Sounds(phonology.Realize(TestData.Word([Consonant.p, Vowel.e, Consonant.t]))));
    }

    //the surface form's syllables are the ones after the change, not before it
    [Fact]
    public void Realize_SyllableChanges_LeaveSyllablesThatMatchTheSounds()
    {
        var form = Syllabic(SoundChange.CodaDevoicing, Consonant.t, Vowel.a, Consonant.g, Consonant.m, Vowel.a);

        Assert.Equal([Consonant.k], form.Syllables[0].Coda);
        Assert.Equal("tak.ma", form.Syllabified(Orthography.Ipa));
    }

    //in a language with no codas, an epenthetic vowel leaves the g an onset by the time the change runs
    [Fact]
    public void Realize_SyllableChanges_SeeTheWordAfterRepair()
    {
        var form = (TestData.Phonology(SyllableTemplates.CV, ClusterRepair.Epenthesis) with { SyllableChanges = [SoundChange.CodaDevoicing] })
            .Realize(TestData.Word([Consonant.t, Vowel.a, Consonant.g]));

        Assert.Contains(Consonant.g, form.Phonemes);
    }

    [Fact]
    public void SelectSyllableChanges_WithoutLongVowels_NeverLengthens()
    {
        var rand = new Random(1);
        var rule = new SyllableRule(SyllableTemplates.CVF, TestData.Vowels, TestData.Consonants);

        Assert.DoesNotContain(SoundChange.CompensatoryLengthening,
            Enumerable.Range(0, 500).SelectMany(_ => Generator.SelectSyllableChanges(rand, rule, [Vowel.a, Vowel.i], TestData.Consonants, SyllableContact.NoRise, TestData.Stress)));
    }

    [Fact]
    public void CompensatoryLengthening_LosesTheCodaAndLengthensTheVowel()
    {
        Assert.Equal("kaː", Sounds(Syllabic(SoundChange.CompensatoryLengthening, Consonant.k, Vowel.a, Consonant.ɹ)));
        Assert.Equal("teːta", Sounds(Syllabic(SoundChange.CompensatoryLengthening, Consonant.t, Vowel.e, Consonant.s, Consonant.t, Vowel.a)));
        Assert.Equal("koː", Sounds(Syllabic(SoundChange.CompensatoryLengthening, Consonant.k, Vowel.o, Consonant.h)));
    }

    [Fact]
    public void CompensatoryLengthening_LeavesAnOnsetAndOtherCodasAlone()
    {
        Assert.Equal("kaɹa", Sounds(Syllabic(SoundChange.CompensatoryLengthening, Consonant.k, Vowel.a, Consonant.ɹ, Vowel.a)));
        Assert.Equal("kat", Sounds(Syllabic(SoundChange.CompensatoryLengthening, Consonant.k, Vowel.a, Consonant.t)));
    }

    [Fact]
    public void CompensatoryLengthening_AfterAVowelThatCantLengthen_KeepsTheCoda()
    {
        Assert.Equal("kaːɹ", Sounds(Syllabic(SoundChange.CompensatoryLengthening, Consonant.k, Vowel.aː, Consonant.ɹ)));
        Assert.Equal("kəɹ", Sounds(Syllabic(SoundChange.CompensatoryLengthening, Consonant.k, Vowel.ə, Consonant.ɹ)));
    }

    [Fact]
    public void CompensatoryLengthening_WithoutTheLongVowel_KeepsBothHalves()
    {
        var phonology = TestData.Phonology(SyllableTemplates.CVF, ClusterRepair.Epenthesis) with { Vowels = [Vowel.a, Vowel.i], SyllableChanges = [SoundChange.CompensatoryLengthening] };

        Assert.Equal("kaɹ", Sounds(phonology.Realize(TestData.Word([Consonant.k, Vowel.a, Consonant.ɹ]))));
    }

    [Fact]
    public void CompensatoryLengthening_OfAWholeSuffix_LeavesItEmpty()
    {
        var phonology = TestData.Phonology(SyllableTemplates.CVF, ClusterRepair.Epenthesis) with { SyllableChanges = [SoundChange.CompensatoryLengthening] };

        Assert.Equal("kaː-∅", phonology.Realize(TestData.Word([Consonant.k, Vowel.a], [Consonant.ɹ])).Segmented(Orthography.Ipa));
    }

    [Fact]
    public void CompensatoryLengthening_AfterCodaWeakening_IsFedByIt()
    {
        var phonology = TestData.Phonology(SyllableTemplates.CVF, ClusterRepair.Epenthesis) with { SyllableChanges = [SoundChange.CodaWeakening, SoundChange.CompensatoryLengthening] };

        Assert.Equal("kaː", Sounds(phonology.Realize(TestData.Word([Consonant.k, Vowel.a, Consonant.s]))));
    }

    [Fact]
    public void FrontBackHarmony_LongVowels_HarmonizeToo()
    {
        Assert.Equal("keːleː", Surface(SyllableTemplates.CV, SoundChange.FrontBackHarmony, [Consonant.k, Vowel.eː], [Consonant.l, Vowel.oː]));
        Assert.Equal("kuːluː", Surface(SyllableTemplates.CV, SoundChange.FrontBackHarmony, [Consonant.k, Vowel.uː], [Consonant.l, Vowel.iː]));
    }

    [Fact]
    public void FrontBackHarmony_IAndU_ArePartners()
    {
        Assert.Equal("kili", Surface(SyllableTemplates.CV, SoundChange.FrontBackHarmony, [Consonant.k, Vowel.i], [Consonant.l, Vowel.u]));
        Assert.Equal("kulu", Surface(SyllableTemplates.CV, SoundChange.FrontBackHarmony, [Consonant.k, Vowel.u], [Consonant.l, Vowel.i]));
    }

    [Fact]
    public void CompensatoryLengthening_OfU_GivesItsLongForm()
    {
        Assert.Equal("kuː", Sounds(Syllabic(SoundChange.CompensatoryLengthening, Consonant.k, Vowel.u, Consonant.ɹ)));
    }

    [Fact]
    public void SelectSyllableChanges_WithoutCodas_DrawsNoneThatNeedThem()
    {
        var rand = new Random(1);
        var rule = new SyllableRule(SyllableTemplates.CV, TestData.Vowels, TestData.Consonants);
        SoundChange[] needCodas = [SoundChange.CodaDevoicing, SoundChange.CodaWeakening, SoundChange.CompensatoryLengthening, SoundChange.ClosedSyllableLaxing, SoundChange.Syncope, SoundChange.PretonicSyncope, SoundChange.Apocope];

        var drawn = Enumerable.Range(0, 500).SelectMany(_ => Generator.SelectSyllableChanges(rand, rule, TestData.Vowels, TestData.Consonants, SyllableContact.NoRise, TestData.Stress)).ToList();

        Assert.DoesNotContain(drawn, needCodas.Contains);
        //the changes that follow stress need no codas
        Assert.Contains(SoundChange.UnstressedReduction, drawn);
    }

    [Fact]
    public void SelectSyllableChanges_WithSonorantCodas_LaxesButNeverDevoices()
    {
        var rand = new Random(1);
        var rule = new SyllableRule(SyllableTemplates.CVF, TestData.Vowels, TestData.Consonants, CodaRestriction.Sonorants);
        var drawn = Enumerable.Range(0, 500).SelectMany(_ => Generator.SelectSyllableChanges(rand, rule, TestData.Vowels, TestData.Consonants, SyllableContact.NoRise, TestData.Stress)).ToList();

        Assert.Contains(SoundChange.ClosedSyllableLaxing, drawn);
        Assert.DoesNotContain(SoundChange.CodaDevoicing, drawn);
        Assert.DoesNotContain(SoundChange.CodaWeakening, drawn);
    }

    [Fact]
    public void IdenticalVowelFusion_SameVowelTwice_MergesIntoTheLongVowel()
    {
        Assert.Equal("kaː", Surface(SyllableTemplates.CV, SoundChange.IdenticalVowelFusion, Ka, [Vowel.a]));
        Assert.Equal("kaː", Surface(SyllableTemplates.CV, SoundChange.IdenticalVowelFusion, Ka, [Vowel.aː]));
        Assert.Equal("kaː", Surface(SyllableTemplates.CV, SoundChange.IdenticalVowelFusion, Ka, [Vowel.a, Vowel.a]));
        Assert.Equal("liuː", Surface(SyllableTemplates.CV, SoundChange.IdenticalVowelFusion, [Consonant.l, Vowel.i, Vowel.u], [Vowel.u]));
    }

    [Fact]
    public void IdenticalVowelFusion_WithoutLongVowels_LeavesOneShortVowel()
    {
        var phonology = TestData.Phonology(SyllableTemplates.CV, ClusterRepair.Epenthesis, SoundChange.IdenticalVowelFusion) with { Vowels = [Vowel.a, Vowel.i, Vowel.u] };

        Assert.Equal("ka", string.Concat(phonology.Realize(TestData.Word(Ka, [Vowel.a])).Phonemes.Select(p => p.IpaSymbol)));
    }

    [Fact]
    public void IdenticalVowelFusion_DifferentVowels_AreLeftAlone()
    {
        Assert.Equal("kai", Surface(SyllableTemplates.CV, SoundChange.IdenticalVowelFusion, Ka, [Vowel.i]));
    }

    [Fact]
    public void Lenition_AspiratesBetweenVowels_BecomeFricativesAsInGreek()
    {
        Assert.Equal("afa", Surface(SyllableTemplates.CV, SoundChange.Lenition, [Vowel.a, Consonant.pʰ, Vowel.a]));
        Assert.Equal("axa", Surface(SyllableTemplates.CV, SoundChange.Lenition, [Vowel.a, Consonant.kʰ, Vowel.a]));
    }

    [Fact]
    public void IntervocalicVoicing_Aspirate_KeepsItsAspirationAndHasNoVoicedCounterpart()
    {
        Assert.Equal("apʰa", Surface(SyllableTemplates.CV, SoundChange.IntervocalicVoicing, [Vowel.a, Consonant.pʰ, Vowel.a]));
    }

    [Fact]
    public void FinalDevoicing_LabializedVelar_StaysLabialized()
    {
        Assert.Equal("akʷ", Surface(SyllableTemplates.CVF, SoundChange.FinalDevoicing, [Vowel.a, Consonant.gʷ]).Replace("ə", ""));
    }

    private static readonly Phoneme[] La = [Consonant.l, Vowel.a];
    private static readonly Phoneme[] Læ = [Consonant.l, Vowel.æ];

    [Fact]
    public void FrontBackHarmony_SuffixTakesTheRootsSide()
    {
        Assert.Equal("kælæ", Surface(SyllableTemplates.CV, SoundChange.FrontBackHarmony, [Consonant.k, Vowel.æ], La));
        Assert.Equal("kala", Surface(SyllableTemplates.CV, SoundChange.FrontBackHarmony, Ka, Læ));
        Assert.Equal("kele", Surface(SyllableTemplates.CV, SoundChange.FrontBackHarmony, [Consonant.k, Vowel.e], [Consonant.l, Vowel.o]));
    }

    [Fact]
    public void FrontBackHarmony_RootsFirstHarmonizingVowel_RulesTheRootToo()
    {
        Assert.Equal("kala", Surface(SyllableTemplates.CV, SoundChange.FrontBackHarmony, [.. Ka, .. Læ]));
    }

    [Fact]
    public void FrontBackHarmony_NeutralVowels_StayAndLetItPass()
    {
        //ə has no partner, so it doesn't change, and doesn't stop a from deciding the word
        Assert.Equal("kəlala", Surface(SyllableTemplates.CV, SoundChange.FrontBackHarmony, [Consonant.k, Vowel.ə, .. La], Læ));
        Assert.Equal("kalə", Surface(SyllableTemplates.CV, SoundChange.FrontBackHarmony, Ka, [Consonant.l, Vowel.ə]));
        //with only neutral vowels in the root, nothing decides the word
        Assert.Equal("kəlæ", Surface(SyllableTemplates.CV, SoundChange.FrontBackHarmony, [Consonant.k, Vowel.ə], Læ));
    }

    [Fact]
    public void FrontBackHarmony_Prefix_AgreesWithTheRootToo()
    {
        var word = new Word([new Affix([Consonant.l, Vowel.æ], [Number.Plural], AffixAccent.None), new Root([.. Ka], "dog", null, false, false)]);
        var phonology = TestData.Phonology(SyllableTemplates.CV, ClusterRepair.Epenthesis, SoundChange.FrontBackHarmony);

        Assert.Equal("laka", string.Concat(phonology.Realize(word).Phonemes.Select(p => p.IpaSymbol)));
    }

    [Fact]
    public void FrontBackHarmony_WithoutThePartnerInTheInventory_LeavesTheVowelAlone()
    {
        var phonology = TestData.Phonology(SyllableTemplates.CV, ClusterRepair.Epenthesis, SoundChange.FrontBackHarmony) with { Vowels = [Vowel.a, Vowel.e] };

        //a is on the back side, but this language has no o for e to become
        Assert.Equal("kale", string.Concat(phonology.Realize(TestData.Word(Ka, [Consonant.l, Vowel.e])).Phonemes.Select(p => p.IpaSymbol)));
    }

    [Fact]
    public void TongueRootHarmony_SuffixTakesTheRootsSide()
    {
        Assert.Equal("kele", Surface(SyllableTemplates.CV, SoundChange.TongueRootHarmony, [Consonant.k, Vowel.e], [Consonant.l, Vowel.ɛ]));
        Assert.Equal("kɔlɛ", Surface(SyllableTemplates.CV, SoundChange.TongueRootHarmony, [Consonant.k, Vowel.ɔ], [Consonant.l, Vowel.e]));
    }

    [Fact]
    public void Harmony_WordWithNoRoot_IsLeftAlone()
    {
        var word = new Word([new Particle([Consonant.l, Vowel.æ, Consonant.l, Vowel.a], [Number.Plural])]);
        var phonology = TestData.Phonology(SyllableTemplates.CV, ClusterRepair.Epenthesis, SoundChange.FrontBackHarmony);

        Assert.Equal("læla", string.Concat(phonology.Realize(word).Phonemes.Select(p => p.IpaSymbol)));
    }

    [Fact]
    public void Harmony_InASegmentedWord_ShowsOnEachMorpheme()
    {
        var phonology = TestData.Phonology(SyllableTemplates.CV, ClusterRepair.Epenthesis, SoundChange.FrontBackHarmony);

        Assert.Equal("kæ-læ", phonology.Realize(TestData.Word([Consonant.k, Vowel.æ], La)).Segmented(Orthography.Ipa));
    }

    private static Phonology Labializing(SyllableTemplate template, List<Consonant> consonants) =>
        TestData.Phonology(template, ClusterRepair.Epenthesis, consonants) with { SyllableChanges = [SoundChange.Labialization] };

    [Theory]
    [InlineData(new[] { "k", "w", "a" }, "kʷa")]
    [InlineData(new[] { "g", "w", "a" }, "gʷa")]
    [InlineData(new[] { "a", "k", "w", "a" }, "a.kʷa")]
    //a w after a consonant that makes no labialized velar stays
    [InlineData(new[] { "t", "w", "a" }, "twa")]
    public void Labialization_AVelarAndAWInOneOnset_MergeIntoTheLabializedVelar(string[] sounds, string expected)
    {
        Phoneme Sound(string ipa) => Vowel.All.Concat<Phoneme>(Consonant.All).Single(p => p.IpaSymbol == ipa);

        var surface = Labializing(SyllableTemplates.CGV, TestData.Consonants).Realize(TestData.Word([.. sounds.Select(Sound)]));

        Assert.Equal(expected, surface.Syllabified(Orthography.Ipa));
    }

    [Fact]
    public void Labialization_AWStartingTheNextSyllable_Stays()
    {
        //CVF can't put k and w in one onset, so the k closes the first syllable
        var surface = Labializing(SyllableTemplates.CVF, TestData.Consonants).Realize(TestData.Word([Vowel.a, Consonant.k, Consonant.w, Vowel.a]));

        Assert.Equal("ak.wa", surface.Syllabified(Orthography.Ipa));
    }

    [Fact]
    public void Labialization_WithoutTheLabializedVelar_LeavesKw()
    {
        List<Consonant> nokʷ = [.. TestData.Consonants.Where(c => !c.Labialized)];

        Assert.Equal("kwa", Labializing(SyllableTemplates.CGV, nokʷ).Realize(TestData.Word([Consonant.k, Consonant.w, Vowel.a])).Syllabified(Orthography.Ipa));
    }

    [Fact]
    public void Labialization_AcrossAMorphemeBoundary_KeepsTheVelarsMorpheme()
    {
        var surface = Labializing(SyllableTemplates.CGV, TestData.Consonants).Realize(TestData.Word([Vowel.a, Consonant.k], [Consonant.w, Vowel.a]));

        Assert.Equal("a.kʷa", surface.Syllabified(Orthography.Ipa));
        Assert.Equal("akʷ-a", surface.Segmented(Orthography.Ipa));
    }

    [Fact]
    public void GlideFormation_InCGV_HasAnOnsetToGoTo()
    {
        Assert.Equal("kja", Surface(SyllableTemplates.CGV, SoundChange.GlideFormation, [Consonant.k, Vowel.i], [Vowel.a]));
    }

    [Fact]
    public void Generate_LanguagesThatLabialize_HaveALabializedVelarAndRoomForKw()
    {
        var labializing = GeneratedLanguages.Sample.Where(l => l.Phonology.SyllableChanges.Contains(SoundChange.Labialization)).ToList();

        Assert.NotEmpty(labializing);
        Assert.All(labializing, l =>
        {
            var (consonants, rule) = (l.Phonology.Consonants, l.Phonology.SyllableRule);
            Assert.True(consonants.Contains(Consonant.kʷ) && rule.IsLegalOnset([Consonant.k, Consonant.w])
                || consonants.Contains(Consonant.gʷ) && rule.IsLegalOnset([Consonant.g, Consonant.w]));
        });
    }

    //by syllable, since a diphthong and two vowels in hiatus are the same letters in IPA
    private static string Syllabified(Phonology phonology, params Phoneme[][] morphemes) =>
        phonology.Realize(TestData.Word(morphemes)).Syllabified(Orthography.Ipa);

    private static Phonology WithChanges(params SoundChange[] changes) => TestData.Phonology(SyllableTemplates.CV, ClusterRepair.Epenthesis, changes);

    [Theory]
    [InlineData("a", "i", "kai")]
    [InlineData("a", "u", "kau")]
    [InlineData("e", "i", "kei")]
    [InlineData("o", "i", "koi")]
    [InlineData("u", "i", "kui")]
    //a close vowel after the vowel it would glide from, or a vowel no diphthong ends on, stays in hiatus
    [InlineData("i", "a", "ki.a")]
    [InlineData("a", "e", "ka.e")]
    public void DiphthongFormation_AVowelAndACloseVowelAfterIt_MergeIntoTheDiphthong(string first, string second, string expected)
    {
        Vowel Sound(string ipa) => Vowel.All.Single(v => v.IpaSymbol == ipa);

        Assert.Equal(expected, Syllabified(WithChanges(SoundChange.DiphthongFormation), [Consonant.k, Sound(first)], [Sound(second)]));
    }

    [Fact]
    public void DiphthongFormation_WithoutTheDiphthong_LeavesTheVowelsApart()
    {
        var phonology = WithChanges(SoundChange.DiphthongFormation) with { Vowels = [Vowel.a, Vowel.i, Vowel.u, Vowel.au] };

        Assert.Equal("ka.i", Syllabified(phonology, Ka, [Vowel.i]));
    }

    [Fact]
    public void DiphthongFormation_AVowelJoinsOnlyOneDiphthong()
    {
        //o takes the u, so the u can't take the i too, though ui is a diphthong
        Assert.Equal("kou.i", Syllabified(WithChanges(SoundChange.DiphthongFormation), [Consonant.k, Vowel.o], [Vowel.u], [Vowel.i]));
    }

    [Fact]
    public void DiphthongFormation_ADiphthongMadeAcrossAMorphemeBoundary_BelongsToTheFirst()
    {
        var surface = WithChanges(SoundChange.DiphthongFormation).Realize(TestData.Word(Ka, [Vowel.i]));

        Assert.Equal("kai-∅", surface.Segmented(Orthography.Ipa));
    }

    [Fact]
    public void DiphthongFormation_AfterGlideFormation_TakesOnlyTheVowelsLeftApart()
    {
        //the i before the a has already become j, so there's no ai to make
        Assert.Equal("ka.ja", Syllabified(WithChanges(SoundChange.GlideFormation, SoundChange.DiphthongFormation), Ka, [Vowel.i], [Vowel.a]));
    }

    [Fact]
    public void IdenticalVowelFusion_ADiphthongAndItsFirstVowel_ArentAlike()
    {
        Assert.Equal("kai.a", Syllabified(WithChanges(SoundChange.IdenticalVowelFusion), [Consonant.k, Vowel.ai], [Vowel.a]));
    }

    [Fact]
    public void VowelCoalescence_ADiphthong_MeetsTheNextVowelWithItsCloseVowel()
    {
        //ai ends on i, and i + a gives e, which is never a diphthong
        Assert.Equal("keː", Syllabified(WithChanges(SoundChange.VowelCoalescence), [Consonant.k, Vowel.ai], [Vowel.a]));
        //and the vowel before it meets its first vowel, so a + ui is a + u, which gives o
        Assert.Equal("koː", Syllabified(WithChanges(SoundChange.VowelCoalescence), Ka, [Vowel.ui]));
    }

    [Fact]
    public void GreekContraction_ADiphthong_DoesntContract()
    {
        Assert.Equal("kai.e", Syllabified(WithChanges(SoundChange.GreekContraction), [Consonant.k, Vowel.ai], [Vowel.e]));
    }

    [Fact]
    public void GlideInsertion_AfterADiphthong_PutsTheGlideOfItsCloseVowel()
    {
        Assert.Equal("kai.ja", Syllabified(WithChanges(SoundChange.GlideInsertion), [Consonant.k, Vowel.ai], [Vowel.a]));
        Assert.Equal("kau.wa", Syllabified(WithChanges(SoundChange.GlideInsertion), [Consonant.k, Vowel.au], [Vowel.a]));
    }

    private static Phonology WithSyllableChanges(IReadOnlyList<Vowel> vowels, params SoundChange[] changes) =>
        TestData.Phonology(SyllableTemplates.CVF, ClusterRepair.Epenthesis) with { Vowels = vowels, SyllableChanges = changes };

    [Theory]
    [InlineData("ai", "e")]
    [InlineData("ei", "e")]
    [InlineData("oi", "e")]
    [InlineData("au", "o")]
    [InlineData("ou", "o")]
    [InlineData("ui", "i")]
    public void UnstressedMonophthongization_OutsideTheStress_GivesASingleVowel(string diphthong, string monophthong)
    {
        //stress is on the second-to-last syllable, so the first is unstressed
        var sound = Vowel.All.Single(v => v.IpaSymbol == diphthong);

        Assert.Equal($"k{monophthong}.ta.ka", Syllabified(WithSyllableChanges(TestData.Vowels, SoundChange.UnstressedMonophthongization),
            [Consonant.k, sound, Consonant.t, Vowel.a, Consonant.k, Vowel.a]));
    }

    [Fact]
    public void UnstressedMonophthongization_UnderTheStress_KeepsTheDiphthong()
    {
        Assert.Equal("pa.kai.ta", Syllabified(WithSyllableChanges(TestData.Vowels, SoundChange.UnstressedMonophthongization),
            [Consonant.p, Vowel.a, Consonant.k, Vowel.ai, Consonant.t, Vowel.a]));
    }

    [Fact]
    public void UnstressedMonophthongization_WithoutTheSingleVowel_KeepsTheOneItStartsOn()
    {
        var phonology = WithSyllableChanges([Vowel.a, Vowel.i, Vowel.u, Vowel.ai], SoundChange.UnstressedMonophthongization);

        Assert.Equal("ka.ta.ka", Syllabified(phonology, [Consonant.k, Vowel.ai, Consonant.t, Vowel.a, Consonant.k, Vowel.a]));
    }

    [Theory]
    [InlineData(new[] { "k", "a", "j" }, "kai")]
    [InlineData(new[] { "k", "a", "w" }, "kau")]
    [InlineData(new[] { "k", "a", "j", "t", "a" }, "kai.ta")]
    //a glide starting a syllable stays a glide
    [InlineData(new[] { "k", "a", "j", "a" }, "ka.ja")]
    //and so does one after a vowel it makes no diphthong with
    [InlineData(new[] { "k", "i", "j" }, "kij")]
    public void GlideVocalization_AGlideClosingASyllable_MergesIntoTheDiphthong(string[] sounds, string expected)
    {
        Phoneme Sound(string ipa) => Vowel.All.Concat<Phoneme>(Consonant.All).Single(p => p.IpaSymbol == ipa);

        Assert.Equal(expected, Syllabified(WithSyllableChanges(TestData.Vowels, SoundChange.GlideVocalization), [.. sounds.Select(Sound)]));
    }

    [Fact]
    public void GlideVocalization_WithoutTheDiphthong_LeavesTheGlide()
    {
        var phonology = WithSyllableChanges([Vowel.a, Vowel.e, Vowel.i, Vowel.u, Vowel.ai], SoundChange.GlideVocalization);

        Assert.Equal("kej", Syllabified(phonology, [Consonant.k, Vowel.e, Consonant.j]));
        Assert.Equal("kaw", Syllabified(phonology, [Consonant.k, Vowel.a, Consonant.w]));
    }

    [Fact]
    public void GlideVocalization_ASuffixOfJustAGlide_MakesTheDiphthongWithTheVowelBefore()
    {
        var surface = WithSyllableChanges(TestData.Vowels, SoundChange.GlideVocalization).Realize(TestData.Word(Ka, [Consonant.j]));

        Assert.Equal("kai", surface.Syllabified(Orthography.Ipa));
        Assert.Equal("kai-∅", surface.Segmented(Orthography.Ipa));
    }

    [Fact]
    public void ChangesOnShortVowels_LeaveADiphthongAlone()
    {
        //a diphthong is heavy, like a long vowel: the last syllable is unstressed, but it neither
        //weakens to schwa nor is lost
        Assert.Equal("pa.kai", Syllabified(WithSyllableChanges(TestData.Vowels, SoundChange.UnstressedReduction), [Consonant.p, Vowel.a, Consonant.k, Vowel.ai]));
        Assert.Equal("pa.kai", Syllabified(WithSyllableChanges(TestData.Vowels, SoundChange.Apocope), [Consonant.p, Vowel.a, Consonant.k, Vowel.ai]));
    }

    [Fact]
    public void Generate_Diphthongs_ComeOnlyWithBothTheirVowelsAndAfterEverySingleVowel()
    {
        var withDiphthongs = GeneratedLanguages.Sample.Where(l => l.Phonology.Vowels.Any(v => v.IsDiphthong)).ToList();

        Assert.NotEmpty(withDiphthongs);
        Assert.All(withDiphthongs, l =>
        {
            var vowels = l.Phonology.Vowels;
            Assert.All(vowels.Where(v => v.IsDiphthong), d => Assert.True(vowels.Contains(d.Start!) && vowels.Contains(d.Offglide!), $"{d.IpaSymbol} without its vowels"));
            Assert.True(vowels.SkipWhile(v => !v.IsDiphthong).All(v => v.IsDiphthong), $"{string.Join(" ", vowels.Select(v => v.IpaSymbol))} has a single vowel after a diphthong");
        });
    }

    [Fact]
    public void Generate_OnlyLanguagesWithDiphthongs_MakeOrUndoThem_AndEveryOneVocalizesItsGlides()
    {
        Assert.All(GeneratedLanguages.Sample, l =>
        {
            var diphthongs = l.Phonology.Vowels.Any(v => v.IsDiphthong);
            Assert.Equal(diphthongs, l.Phonology.SyllableChanges.Contains(SoundChange.GlideVocalization));
            if (!diphthongs)
            {
                Assert.DoesNotContain(SoundChange.DiphthongFormation, l.Phonology.SoundChanges);
                Assert.DoesNotContain(SoundChange.UnstressedMonophthongization, l.Phonology.SyllableChanges);
            }
        });
    }
}
