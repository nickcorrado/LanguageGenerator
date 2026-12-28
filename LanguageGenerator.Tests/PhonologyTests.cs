using static LanguageGenerator.Tests.Clauses;

namespace LanguageGenerator.Tests;

public class PhonologyTests
{
    private static readonly Phoneme[] Kabak = [Consonant.k, Vowel.a, Consonant.b, Vowel.a, Consonant.k];
    private static readonly Phoneme[] Kaba = [Consonant.k, Vowel.a, Consonant.b, Vowel.a];
    private static readonly Phoneme[] S = [Consonant.s];

    [Fact]
    public void Realize_IllegalFinalClusterWithEpenthesis_BreaksItWithAVowel()
    {
        var surface = TestData.Phonology(SyllableTemplates.CVF, ClusterRepair.Epenthesis).Realize(TestData.Word(Kabak, S));

        Assert.Equal("kabak-əs", surface.Segmented(Orthography.Ipa));
        Assert.Equal("ka.ba.kəs", surface.Syllabified(Orthography.Ipa));
    }

    [Fact]
    public void Realize_IllegalFinalClusterWithDeletion_DropsTheFirstConsonant()
    {
        var surface = TestData.Phonology(SyllableTemplates.CVF, ClusterRepair.Deletion).Realize(TestData.Word(Kabak, S));

        Assert.Equal("kaba-s", surface.Segmented(Orthography.Ipa));
        Assert.Equal("ka.bas", surface.Syllabified(Orthography.Ipa));
    }

    //a borrowed word keeps every sound, so its clusters take a vowel even where the language's own lose a consonant
    [Fact]
    public void Realize_IllegalClusterInABorrowedRootWithDeletion_BreaksItWithAVowel()
    {
        var borrowed = new Word([new Root([.. Kabak], "kabak", null, true, false), new Affix(S, [Number.Plural], AffixAccent.None)]);

        var surface = TestData.Phonology(SyllableTemplates.CVF, ClusterRepair.Deletion).Realize(borrowed);

        Assert.Equal("kabak-əs", surface.Segmented(Orthography.Ipa));
    }

    //kabak-s ends in ks, a stop before s, which no coda allows; kaban-t ends in nt, which CVFF does
    [Fact]
    public void Realize_FinalClusterInCVFF_StaysOnlyIfItFalls()
    {
        var phonology = TestData.Phonology(SyllableTemplates.CVFF, ClusterRepair.Epenthesis);

        Assert.Equal("ka.ba.kəs", phonology.Realize(TestData.Word(Kabak, S)).Syllabified(Orthography.Ipa));
        Assert.Equal("ka.bant", phonology.Realize(TestData.Word([.. Kaba, Consonant.n], [Consonant.t])).Syllabified(Orthography.Ipa));
    }

    //between vowels, the onset takes as much of a cluster as it can, so nt-a is n.ta
    [Fact]
    public void Realize_CodaClusterBeforeAVowel_GivesTheOnsetItsLastConsonant()
    {
        var phonology = TestData.Phonology(SyllableTemplates.CVFF, ClusterRepair.Epenthesis);

        Assert.Equal("ka.ban.ta", phonology.Realize(TestData.Word([.. Kaba, Consonant.n, Consonant.t], [Vowel.a])).Syllabified(Orthography.Ipa));
    }

    [Fact]
    public void Realize_FinalConsonantInLanguageWithoutCodas_AddsAVowelAfterIt()
    {
        var surface = TestData.Phonology(SyllableTemplates.CV, ClusterRepair.Epenthesis).Realize(TestData.Word(Kaba, S));

        Assert.Equal("kaba-sə", surface.Segmented(Orthography.Ipa));
        Assert.Equal("ka.ba.sə", surface.Syllabified(Orthography.Ipa));
    }

    [Fact]
    public void Realize_FinalConsonantOutsideTheCodaRestriction_IsRepaired()
    {
        var phonology = new Phonology
        {
            Vowels = TestData.Vowels,
            Consonants = TestData.Consonants,
            SyllableRule = new SyllableRule(SyllableTemplates.CVF, TestData.Vowels, TestData.Consonants, CodaRestriction.Nasals),
            SoundChanges = [],
            ClusterRepair = ClusterRepair.Epenthesis,
            EpentheticVowel = Vowel.ə,
            Stress = new StressSystem(Stress.Penultimate, false),
            Dropoff = new Dropoff(0.15, 0.15),
            SyllableContact = SyllableContact.Any,
            Allophones = Generator.SelectAllophones(TestData.Vowels, TestData.Consonants),
            Sandhi = TestData.NoSandhi,
        };

        //a nasal can close a syllable, but a stop needs a vowel after it, as with Japanese batto 'bat'
        Assert.Equal("kaba-n", phonology.Realize(TestData.Word(Kaba, [Consonant.n])).Segmented(Orthography.Ipa));
        Assert.Equal("ka.ba.tə", phonology.Realize(TestData.Word(Kaba, [Consonant.t])).Syllabified(Orthography.Ipa));
    }

    [Fact]
    public void Realize_ConsonantLegalNowhere_IsDeletedEvenWithEpenthesis()
    {
        //VF has no onsets, so with only nasal codas a t can't go anywhere, and no inserted vowel helps
        var phonology = new Phonology
        {
            Vowels = TestData.Vowels,
            Consonants = TestData.Consonants,
            SyllableRule = new SyllableRule(Templates.Onsetless, TestData.Vowels, TestData.Consonants, CodaRestriction.Nasals),
            SoundChanges = [],
            ClusterRepair = ClusterRepair.Epenthesis,
            EpentheticVowel = Vowel.ə,
            Stress = new StressSystem(Stress.Penultimate, false),
            Dropoff = new Dropoff(0.15, 0.15),
            SyllableContact = SyllableContact.Any,
            Allophones = Generator.SelectAllophones(TestData.Vowels, TestData.Consonants),
            Sandhi = TestData.NoSandhi,
        };

        Assert.Equal("a.an", phonology.Realize(TestData.Word([Vowel.a, Consonant.t, Vowel.a, Consonant.n])).Syllabified(Orthography.Ipa));
    }

    [Fact]
    public void Realize_AffixDeletedEntirely_ShowsAsEmpty()
    {
        var surface = TestData.Phonology(SyllableTemplates.CV, ClusterRepair.Deletion).Realize(TestData.Word(Kaba, S));

        Assert.Equal("kaba-∅", surface.Segmented(Orthography.Ipa));
        Assert.Equal("dog-PL", surface.Gloss);
    }

    [Fact]
    public void Realize_InitialConsonantInLanguageWithoutOnsets_AddsAVowelBeforeIt()
    {
        var surface = TestData.Phonology(Templates.Onsetless, ClusterRepair.Epenthesis).Realize(TestData.Word([Consonant.t, Vowel.a]));

        Assert.Equal("ət.a", surface.Syllabified(Orthography.Ipa));
    }

    [Fact]
    public void Realize_LegalCodaAndOnset_NeedsNoRepair()
    {
        var surface = TestData.Phonology(SyllableTemplates.CVF, ClusterRepair.Epenthesis).Realize(TestData.Word(Kabak, [Consonant.s, Vowel.a]));

        Assert.Equal("kabak-sa", surface.Segmented(Orthography.Ipa));
        Assert.Equal("ka.bak.sa", surface.Syllabified(Orthography.Ipa));
    }

    [Fact]
    public void Realize_ConsonantsBetweenVowels_GiveTheOnsetAllItCanTake()
    {
        var surface = TestData.Phonology(SyllableTemplates.CLVF, ClusterRepair.Epenthesis).Realize(TestData.Word([Consonant.k, Vowel.a, Consonant.p, Consonant.l, Vowel.a]));

        Assert.Equal("ka.pla", surface.Syllabified(Orthography.Ipa));
    }

    [Fact]
    public void Realize_GeminateWithoutDegemination_IsRepaired()
    {
        var surface = TestData.Phonology(SyllableTemplates.CVF, ClusterRepair.Epenthesis).Realize(TestData.Word([Consonant.k, Vowel.a, Consonant.t], [Consonant.t]));

        Assert.Equal("kat-ət", surface.Segmented(Orthography.Ipa));
    }

    [Fact]
    public void Realize_GeminateWithDegemination_MergesIntoTheFirstMorpheme()
    {
        var surface = TestData.Phonology(SyllableTemplates.CVF, ClusterRepair.Epenthesis, SoundChange.Degemination).Realize(TestData.Word([Consonant.k, Vowel.a, Consonant.t], [Consonant.t]));

        Assert.Equal("kat-∅", surface.Segmented(Orthography.Ipa));
    }

    [Fact]
    public void Realize_NasalBeforeStopWithAssimilation_TakesTheStopsPlace()
    {
        var surface = TestData.Phonology(SyllableTemplates.CVF, ClusterRepair.Epenthesis, SoundChange.NasalAssimilation).Realize(TestData.Word([Consonant.k, Vowel.a, Consonant.n], [Consonant.p, Vowel.a]));

        Assert.Equal("kam-pa", surface.Segmented(Orthography.Ipa));
    }

    [Fact]
    public void Realize_UnvoicedBetweenVowelsAcrossABoundary_IsVoiced()
    {
        var surface = TestData.Phonology(SyllableTemplates.CV, ClusterRepair.Epenthesis, SoundChange.IntervocalicVoicing).Realize(TestData.Word(Kaba, [Consonant.t, Vowel.a]));

        Assert.Equal("kaba-da", surface.Segmented(Orthography.Ipa));
    }

    [Fact]
    public void Realize_VoicingWithNoVoicedCounterpartInInventory_LeavesTheConsonant()
    {
        var noD = TestData.Consonants.Where(c => c != Consonant.d).ToList();

        var surface = TestData.Phonology(SyllableTemplates.CV, ClusterRepair.Epenthesis, noD, SoundChange.IntervocalicVoicing).Realize(TestData.Word(Kaba, [Consonant.t, Vowel.a]));

        Assert.Equal("kaba-ta", surface.Segmented(Orthography.Ipa));
    }

    [Fact]
    public void Realize_EpenthesisCreatingAVowelContext_DoesNotFeedVoicing()
    {
        var surface = TestData.Phonology(SyllableTemplates.CVF, ClusterRepair.Epenthesis, SoundChange.IntervocalicVoicing).Realize(TestData.Word([Consonant.k, Vowel.a, Consonant.b, Vowel.ə, Consonant.k], S));

        //sound changes run before repair, so the k wasn't between vowels yet when voicing applied
        Assert.Equal("kabək-əs", surface.Segmented(Orthography.Ipa));
    }

    /*
      segments tell morphemes apart by comparing them, so a morpheme that came twice in a word would
      have no boundary between its two copies, and each would be segmented as both. One with no sounds
      has no segments to confuse. Sentences are here because some affixes only join a word there
     */
    [Fact]
    public void GeneratedLanguages_NoWordHasTheSameSoundedMorphemeTwice()
    {
        static bool Repeats(Word word)
        {
            var sounded = word.Morphemes.Where(m => m.Form.Count > 0).ToList();
            return sounded.Distinct().Count() != sounded.Count;
        }

        //the example doesn't give any commands
        Sentence[] commands =
        [
            Told(new Event(new Doing("see", null), (Pronoun)new SecondPerson(Number.Singular, null), [], []), false),
            Told(new Event(new Doing("see", null), (Pronoun)new SecondPerson(Number.Plural, null), [], []), false),
            Told(new Event(new Doing("see", null), (Pronoun)new SecondPerson(Number.Singular, null), [], []), true),
            Told(new Event(new Doing("see", null), (Pronoun)new SecondPerson(Number.Plural, null), [], []), true),
        ];
        var example = ClauseFile.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "scene.txt")));
        var utterances = example.Select(e => e.Utterance).Concat(commands.Select(c => (Utterance)new Message(c, Hearers.Familiar))).ToList();
        foreach (var language in Enumerable.Range(0, 100).Select(seed => Generator.Generate(seed, LanguageSpec.Free)))
        {
            var said = utterances.SelectMany(u => Syntax.Realize(language, u, "").Words.Select(w => w.Word));
            Assert.Empty(GeneratedLanguages.AllWords(language).Concat(said).Where(Repeats).Select(w => w.Gloss));
        }
    }

    [Fact]
    public void Realize_GeneratedLanguages_ProducesOnlySyllablesTheirRulesAllow()
    {
        foreach (var language in GeneratedLanguages.Sample)
        {
            var rule = language.Phonology.SyllableRule;
            foreach (var word in GeneratedLanguages.AllWords(language))
            {
                var surface = language.Phonology.Realize(word);
                Assert.All(surface.Syllables, s =>
                {
                    Assert.True(rule.IsLegalOnset(s.Onset), $"{surface.Syllabified(Orthography.Ipa)} has an illegal onset under {rule}");
                    Assert.True(rule.IsLegalCoda(s.Coda), $"{surface.Syllabified(Orthography.Ipa)} has an illegal coda under {rule}");
                });
            }
        }
    }

    [Fact]
    public void Realize_GeneratedLanguages_SegmentsAndSyllablesRejoinToTheSpelling()
    {
        foreach (var language in GeneratedLanguages.Sample)
        {
            var orthography = language.Orthography;
            foreach (var surface in GeneratedLanguages.AllWords(language).Select(language.Phonology.Realize))
            {
                Assert.Equal(surface.Spell(orthography), surface.Segmented(orthography).Replace("-", "").Replace("~", "").Replace("∅", ""));
                Assert.Equal(surface.Spell(orthography), surface.Syllabified(orthography).Replace(".", ""));
                Assert.Equal(surface.Realized, surface.Syllables.SelectMany(s => s.Phonemes));
            }
        }
    }

    //every generated language has some sound change, at least identical vowel fusion, so seeing what
    //repair alone does means taking them away, and final consonant loss with them
    private static Phonology WithoutSoundChanges(Language language) =>
        language.Phonology with { SoundChanges = [], SyllableChanges = [], Sandhi = language.Phonology.Sandhi with { FinalConsonantLoss = false } };

    [Fact]
    public void Realize_RootsWithoutSoundChanges_AreUnchanged()
    {
        //roots are built from legal syllables, so only morpheme boundaries can need repair
        Assert.All(GeneratedLanguages.Sample, language =>
        {
            var phonology = WithoutSoundChanges(language);
            Assert.All(language.Lexicon.Words, lexeme => Assert.Equal(lexeme.Root.Form, phonology.Realize(new Word([lexeme.Root])).Phonemes));
        });
    }

    [Fact]
    public void Realize_WithoutSoundChanges_EachRepairStrategyChangesSomeWords()
    {
        var changedBy = GeneratedLanguages.Sample
            .SelectMany(l => GeneratedLanguages.AllWords(l).Select(w =>
                (l.Phonology.ClusterRepair, Changed: !WithoutSoundChanges(l).Realize(w).Phonemes.SequenceEqual(w.Morphemes.SelectMany(m => m.Form)))))
            .Where(x => x.Changed)
            .Select(x => x.ClusterRepair)
            .Distinct();

        Assert.Equal([ClusterRepair.Epenthesis, ClusterRepair.Deletion], changedBy.Order());
    }

    //five vowels and a few consonants, as many languages have, commonest first as a generated inventory is
    private static readonly List<Vowel> FiveVowels = [Vowel.a, Vowel.e, Vowel.i, Vowel.o, Vowel.u];
    private static readonly List<Consonant> Few = [Consonant.t, Consonant.n, Consonant.k, Consonant.m, Consonant.s, Consonant.p, Consonant.l, Consonant.r, Consonant.h];

    private static Phonology Small(bool freeStress) =>
        TestData.Phonology(SyllableTemplates.CVF, ClusterRepair.Epenthesis, Few) with
        {
            Vowels = FiveVowels,
            SyllableRule = new SyllableRule(SyllableTemplates.CVF, FiveVowels, Few),
            Allophones = Generator.SelectAllophones(FiveVowels, Few),
            Stress = new StressSystem(Stress.Penultimate, freeStress),
        };

    private static Phoneme Sound(string symbol) => Phoneme.Every.Concat(Vowel.SourceOnly).Single(p => p.IpaSymbol == symbol);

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
        Assert.Equal(nearest, Small(false).Nearest(Sound(sound)).IpaSymbol);
    }

    [Fact]
    public void Nearest_IsAlwaysAPhoneme()
    {
        var phonology = Small(false);

        Assert.All(Phoneme.Every.Concat(Vowel.SourceOnly), sound => Assert.True(phonology.IsPhoneme(phonology.Nearest(sound)), sound.IpaSymbol));
    }

    [Fact]
    public void BorrowedRoot_SaysEachSoundAsTheNearestPhoneme_AndADiphthongItLacksAsTwoVowels()
    {
        var root = Small(false).BorrowedRoot("hollow", Pronunciation.Parse("/ˈhɒloʊ/", 1));

        Assert.Equal("holou", string.Concat(root.Form.Select(p => p.IpaSymbol)));
        Assert.Equal("hollow", root.Meaning);
        Assert.True(root.Borrowed);
        Assert.False(root.IsName);
    }

    [Fact]
    public void BorrowedRoot_KeepsADiphthongTheLanguageHas()
    {
        var root = TestData.Phonology(SyllableTemplates.CVF, ClusterRepair.Epenthesis).BorrowedRoot("hollow", Pronunciation.Parse("/ˈhɒloʊ/", 1));

        Assert.Equal(Vowel.ou, root.Form[^1]);
    }

    //the stress is kept only where a root can store one, and on the vowel it was on, counting a split diphthong as two
    [Theory]
    [InlineData(true, 2)]
    [InlineData(false, null)]
    public void BorrowedRoot_KeepsTheStressOnlyWhereStressIsFree(bool free, int? accent)
    {
        var root = Small(free).BorrowedRoot("rowena", Pronunciation.Parse("/roʊˈinə/", 1));

        Assert.Equal("rouina", string.Concat(root.Form.Select(p => p.IpaSymbol)));
        Assert.Equal(accent, root.Accent);
    }

    [Fact]
    public void BorrowedRoot_TheSameWordTwice_IsTheSameRoot()
    {
        var phonology = Small(false);

        Assert.Equal(phonology.BorrowedRoot("marta", Pronunciation.Parse("/ˈmɑɹtə/", 1)), phonology.BorrowedRoot("marta", Pronunciation.Parse("/ˈmɑɹtə/", 1)));
    }
}
