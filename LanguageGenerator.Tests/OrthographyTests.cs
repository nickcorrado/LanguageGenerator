namespace LanguageGenerator.Tests;

public class OrthographyTests
{
    [Theory]
    [InlineData(new[] { "e", "e" }, false)]
    [InlineData(new[] { "a", "e", "a" }, false)]
    [InlineData(new[] { "s", "sh" }, true)]
    [InlineData(new[] { "a", "ä", "e", "ë" }, true)]
    //spellings may run together, so long as each is its own
    [InlineData(new[] { "s", "h", "sh" }, true)]
    [InlineData(new[] { "k", "kh", "h" }, true)]
    public void AreDistinct_RejectsOnlyRepeatedSpellings(string[] spellings, bool distinct)
    {
        Assert.Equal(distinct, Orthography.AreDistinct(spellings));
    }

    [Fact]
    public void Ipa_SpellsEveryPhonemeWithItsIpaSymbol()
    {
        Assert.Equal("ʃiːk", Orthography.Ipa.Spell([Consonant.ʃ, Vowel.iː, Consonant.k]));
        Assert.True(Orthography.AreDistinct(Orthography.Ipa.Spellings.Values));
    }

    [Fact]
    public void Constructor_TwoPhonemesSpelledAlike_Throws()
    {
        Assert.Throws<ArgumentException>(() => new Orthography(new Dictionary<Phoneme, string> { [Vowel.a] = "a", [Vowel.æ] = "a" }, StressSpelling.Unmarked, capitalizesNames: true));
    }

    [Fact]
    public void Constructor_SpellingsThatRunTogether_AreAllowed()
    {
        var orthography = new Orthography(new Dictionary<Phoneme, string> { [Consonant.s] = "s", [Consonant.h] = "h", [Consonant.ʃ] = "sh" }, StressSpelling.Unmarked, capitalizesNames: true);

        Assert.Equal(orthography.Spell([Consonant.s, Consonant.h]), orthography.Spell([Consonant.ʃ]));
    }

    [Fact]
    public void WithMark_ComposesWhereUnicodeCan_AndStacksOtherwise()
    {
        Assert.Equal("á", Orthography.WithMark("a", StressSpelling.Acute));
        Assert.Equal("è", Orthography.WithMark("e", StressSpelling.Grave));
        Assert.Equal("ý", Orthography.WithMark("y", StressSpelling.Acute));
        //on the first letter of a digraph or a doubled vowel
        Assert.Equal("áa", Orthography.WithMark("aa", StressSpelling.Acute));
        //and on top of a mark the letter already has
        Assert.Equal("ā́", Orthography.WithMark("ā", StressSpelling.Acute));
    }

    [Fact]
    public void Constructor_AStressedVowelSpelledLikeAnother_Throws()
    {
        var spellings = new Dictionary<Phoneme, string> { [Vowel.a] = "a", [Vowel.aː] = "á" };

        Assert.Throws<ArgumentException>(() => new Orthography(spellings, StressSpelling.Acute, capitalizesNames: true));
        Assert.Equal("à", new Orthography(spellings, StressSpelling.Grave, capitalizesNames: true).SpellStressed(Vowel.a));
    }

    [Fact]
    public void SelectOrthography_FreeStress_MarksWithAMarkNoVowelUses()
    {
        var free = GeneratedLanguages.With(spec => spec.Fix(Settings.FreeStress, true));

        Assert.NotEqual(StressSpelling.Unmarked, free.Orthography.Stress);
        Assert.DoesNotContain(free.Phonology.Vowels, v =>
            free.Orthography.Spell(v).Normalize(System.Text.NormalizationForm.FormD).Contains(Orthography.CombiningMark(free.Orthography.Stress)));
        Assert.All(GeneratedLanguages.Sample.Where(l => !l.Phonology.Stress.Free), l => Assert.Equal(StressSpelling.Unmarked, l.Orthography.Stress));
    }

    [Fact]
    public void Spell_PhonemeOutsideTheOrthography_Throws()
    {
        var orthography = new Orthography(new Dictionary<Phoneme, string> { [Vowel.a] = "a" }, StressSpelling.Unmarked, capitalizesNames: true);

        Assert.Throws<ArgumentException>(() => orthography.Spell(Vowel.i));
    }

    private static readonly List<Phoneme> FullInventory = [.. Vowel.All.Concat<Phoneme>(Consonant.All)];

    private static IEnumerable<OrthographicStyle> EveryStyle() =>
        from postalveolars in Enum.GetValues<PostalveolarSpelling>()
        from longVowels in Enum.GetValues<LongVowelSpelling>()
        from midVowels in Enum.GetValues<MidVowelSpelling>()
        from schwa in OrthographicStyle.SchwaOptions
        from nearOpenFront in OrthographicStyle.NearOpenFrontOptions
        from velarStop in OrthographicStyle.VelarStopOptions
        from palatalGlide in OrthographicStyle.PalatalGlideOptions
        from voicedVelarFricative in OrthographicStyle.VoicedVelarFricativeOptions
        from bilabialFricative in OrthographicStyle.BilabialFricativeOptions
        from palatalFricative in OrthographicStyle.PalatalFricativeOptions
        from diphthongs in Enum.GetValues<DiphthongSpelling>()
        from dentalFricatives in Enum.GetValues<DentalFricativeSpelling>()
        from velarNasal in OrthographicStyle.VelarNasalOptions
        from velarFricative in OrthographicStyle.VelarFricativeOptions
        from dentalAffricates in Enum.GetValues<DentalAffricateSpelling>()
        from aspiration in Enum.GetValues<AspirationSpelling>()
        from glottalStop in OrthographicStyle.GlottalStopOptions
        from palatalNasal in OrthographicStyle.PalatalNasalOptions
        select new OrthographicStyle(postalveolars, longVowels, midVowels, schwa, nearOpenFront, velarStop, palatalGlide, voicedVelarFricative, bilabialFricative, palatalFricative, diphthongs, dentalFricatives, velarNasal, velarFricative,
            dentalAffricates, aspiration, glottalStop, palatalNasal);

    [Fact]
    public void Spell_EveryStyle_SpellsTheWholeInventory()
    {
        Assert.Null(EveryStyle().AsParallel().FirstOrDefault(style => style.Spell(FullInventory).Count != FullInventory.Count));
    }

    [Fact]
    public void Spell_HacekMacronGrave_AppliesEachConventionToAllItsSounds()
    {
        var style = new OrthographicStyle(PostalveolarSpelling.Hacek, LongVowelSpelling.Macron, MidVowelSpelling.GraveOnOpen, "ë", "ä", "k", "y", "gh", "bh", "ç", DiphthongSpelling.Vowels);

        var spellings = style.Spell(FullInventory);

        Assert.Equal(["š", "ž"], [spellings[Consonant.ʃ], spellings[Consonant.ʒ]]);
        Assert.Equal(["ī", "ō"], [spellings[Vowel.iː], spellings[Vowel.oː]]);
        Assert.Equal(["e", "è", "o", "ò"], [spellings[Vowel.e], spellings[Vowel.ɛ], spellings[Vowel.o], spellings[Vowel.ɔ]]);
        Assert.Equal(["ë", "ä", "k", "y"], [spellings[Vowel.ə], spellings[Vowel.æ], spellings[Consonant.k], spellings[Consonant.j]]);
        Assert.Equal(["ph", "th", "kh", "kw", "gw"], [spellings[Consonant.pʰ], spellings[Consonant.tʰ], spellings[Consonant.kʰ], spellings[Consonant.kʷ], spellings[Consonant.gʷ]]);
        Assert.Equal(["ts", "dz", "'", "ñ"], [spellings[Consonant.ʦ], spellings[Consonant.ʣ], spellings[Consonant.ʔ], spellings[Consonant.ɲ]]);
        Assert.True(Orthography.AreDistinct(spellings.Values));
    }

    [Fact]
    public void Spell_PalatalStopAndCloseCentralVowel_TakeEachOfTheirSpellings()
    {
        var spelled = from palatalStop in OrthographicStyle.PalatalStopOptions
                      from closeCentral in OrthographicStyle.CloseCentralOptions
                      let style = new OrthographicStyle(PostalveolarSpelling.Digraph, LongVowelSpelling.Macron, MidVowelSpelling.GraveOnOpen, "ë", "ä", "k", "j", "gh", "bh", "ç", DiphthongSpelling.Vowels,
                          PalatalStop: palatalStop, CloseCentral: closeCentral)
                      let spellings = style.Spell([Vowel.a, Vowel.ɨ, Consonant.c, Consonant.q, Consonant.t])
                      select (palatalStop, closeCentral, spellings);

        Assert.All(spelled, s =>
        {
            Assert.Equal([s.palatalStop, s.closeCentral, "q"], [s.spellings[Consonant.c], s.spellings[Vowel.ɨ], s.spellings[Consonant.q]]);
            Assert.True(Orthography.AreDistinct(s.spellings.Values));
        });
    }

    [Theory]
    [InlineData("ty", "ñ", "dy", "ll")]
    [InlineData("ķ", "ny", "ģ", "ly")]
    [InlineData("c", "nh", "gj", "lh")]
    public void Spell_VoicedPalatalStopAndPalatalLateral_FollowTheirPartners(string palatalStop, string palatalNasal, string voicedStop, string lateral)
    {
        var style = new OrthographicStyle(PostalveolarSpelling.Digraph, LongVowelSpelling.Macron, MidVowelSpelling.GraveOnOpen, "ë", "ä", "k", "y", "gh", "bh", "ç", DiphthongSpelling.Vowels,
            PalatalNasal: palatalNasal, PalatalStop: palatalStop);

        var spellings = style.Spell([Vowel.a, Consonant.c, Consonant.ɟ, Consonant.ɲ, Consonant.ʎ, Consonant.l]);

        Assert.Equal([voicedStop, lateral], [spellings[Consonant.ɟ], spellings[Consonant.ʎ]]);
        Assert.True(Orthography.AreDistinct(spellings.Values));
    }

    [Theory]
    [InlineData("gh", "bh", "ç")]
    [InlineData("ğ", "v", "hy")]
    public void Spell_VoicedVelarBilabialAndPalatalFricatives_TakeTheirSpellings(string velar, string bilabial, string palatal)
    {
        var style = new OrthographicStyle(PostalveolarSpelling.Digraph, LongVowelSpelling.Macron, MidVowelSpelling.GraveOnOpen, "ë", "ä", "k", "y", velar, bilabial, palatal, DiphthongSpelling.Vowels);

        var spellings = style.Spell([Vowel.a, Consonant.ɣ, Consonant.β, Consonant.ç]);

        Assert.Equal([velar, bilabial, palatal], [spellings[Consonant.ɣ], spellings[Consonant.β], spellings[Consonant.ç]]);
    }

    [Fact]
    public void Spell_BilabialFricativeAsV_ClashesWithV()
    {
        var style = new OrthographicStyle(PostalveolarSpelling.Digraph, LongVowelSpelling.Macron, MidVowelSpelling.GraveOnOpen, "ë", "ä", "k", "y", "gh", "v", "ç", DiphthongSpelling.Vowels);

        Assert.False(Orthography.AreDistinct(style.Spell([Vowel.a, Consonant.β, Consonant.v]).Values));
    }

    [Theory]
    [InlineData("r", "r")]
    [InlineData("ɾ", "r")]
    [InlineData("ɹ", "r")]
    [InlineData("r ɾ", "rr r")]
    public void Spell_Rhotics_AreROnTheirOwnAndRrForATrillBesideATap(string rhotics, string expected)
    {
        var style = new OrthographicStyle(PostalveolarSpelling.Digraph, LongVowelSpelling.Macron, MidVowelSpelling.GraveOnOpen, "ë", "ä", "k", "y", "gh", "bh", "ç", DiphthongSpelling.Vowels);
        var present = rhotics.Split(' ').Select(ipa => Consonant.All.Single(c => c.IpaSymbol == ipa)).ToList();

        var spellings = style.Spell([Vowel.a, Consonant.t, .. present]);

        Assert.Equal(expected, string.Join(" ", present.Select(r => spellings[r])));
    }

    [Theory]
    [InlineData(AspirationSpelling.H, "p ph t th c ch")]
    [InlineData(AspirationSpelling.Apostrophe, "p p' t t' c c'")]
    [InlineData(AspirationSpelling.VoicedLetters, "b p d t g c")]
    public void Spell_Aspirates_FollowTheConventionAndVoicedLettersOnlyWorkWithoutVoicedStops(AspirationSpelling aspiration, string expected)
    {
        var style = new OrthographicStyle(PostalveolarSpelling.Digraph, LongVowelSpelling.Macron, MidVowelSpelling.GraveOnOpen, "ë", "ä", "c", "y", "gh", "bh", "ç", DiphthongSpelling.Vowels, Aspiration: aspiration);
        List<Phoneme> stops = [Consonant.p, Consonant.pʰ, Consonant.t, Consonant.tʰ, Consonant.k, Consonant.kʰ];

        var plain = style.Spell([Vowel.a, .. stops]);
        var withVoiced = style.Spell([Vowel.a, .. stops, Consonant.b, Consonant.d, Consonant.g]);

        Assert.Equal(expected, string.Join(" ", stops.Select(s => plain[s])));
        Assert.True(Orthography.AreDistinct(plain.Values));
        Assert.Equal(aspiration != AspirationSpelling.VoicedLetters, Orthography.AreDistinct(withVoiced.Values));
    }

    [Theory]
    [InlineData(MidVowelSpelling.GraveOnOpen)]
    [InlineData(MidVowelSpelling.AcuteOnClose)]
    [InlineData(MidVowelSpelling.CircumflexOnOpen)]
    public void Spell_MidVowelWithoutItsPartner_NeedsNoMark(MidVowelSpelling midVowels)
    {
        var style = new OrthographicStyle(PostalveolarSpelling.Digraph, LongVowelSpelling.Macron, midVowels, "ë", "ä", "k", "y", "gh", "bh", "ç", DiphthongSpelling.Vowels);

        var spellings = style.Spell(FullInventory.Where(p => p != Vowel.e && p != Vowel.o).ToList());

        Assert.Equal("e", spellings[Vowel.ɛ]);
        Assert.Equal("o", spellings[Vowel.ɔ]);
    }

    [Theory]
    [InlineData(DiphthongSpelling.Vowels, "y", "ai au ei")]
    [InlineData(DiphthongSpelling.Glides, "y", "ay aw ey")]
    [InlineData(DiphthongSpelling.Glides, "j", "aj aw ej")]
    public void Spell_Diphthongs_WriteTheirCloseVowelAsAVowelOrAsItsGlide(DiphthongSpelling diphthongs, string palatalGlide, string expected)
    {
        var style = new OrthographicStyle(PostalveolarSpelling.Digraph, LongVowelSpelling.Macron, MidVowelSpelling.GraveOnOpen, "ë", "ä", "k", palatalGlide, "gh", "bh", "ç", diphthongs);

        var spellings = style.Spell([Vowel.a, Vowel.e, Vowel.i, Vowel.u, Vowel.ai, Vowel.au, Vowel.ei, Consonant.t]);

        Assert.Equal(expected, string.Join(" ", new[] { Vowel.ai, Vowel.au, Vowel.ei }.Select(d => spellings[d])));
        Assert.True(Orthography.AreDistinct(spellings.Values));
    }

    [Fact]
    public void Spell_ADiphthong_StartsWithItsFirstVowelsSpelling()
    {
        //beside ɛ, e is marked é, and so is the e of ei
        var style = new OrthographicStyle(PostalveolarSpelling.Digraph, LongVowelSpelling.Macron, MidVowelSpelling.AcuteOnClose, "ë", "ä", "k", "y", "gh", "bh", "ç", DiphthongSpelling.Vowels);

        Assert.Equal("éi", style.Spell([Vowel.a, Vowel.e, Vowel.ɛ, Vowel.i, Vowel.ei])[Vowel.ei]);
    }

    [Fact]
    public void Spell_ClashingConventions_SpellTwoPhonemesAlike()
    {
        //acute long vowels and acute close vowels both write oː and o as ó
        var style = new OrthographicStyle(PostalveolarSpelling.Hacek, LongVowelSpelling.Acute, MidVowelSpelling.AcuteOnClose, "ë", "ä", "k", "y", "gh", "bh", "ç", DiphthongSpelling.Vowels);

        Assert.False(Orthography.AreDistinct(style.Spell(FullInventory).Values));
    }

    [Fact]
    public void SelectOrthography_GeneratedLanguages_ApplyEachConventionConsistently()
    {
        Assert.All(GeneratedLanguages.Sample.Where(l => l.Orthography.Style is not null), l =>
        {
            var spellings = l.Orthography.Spellings;
            //both postalveolars, when present, follow the same convention
            if (spellings.TryGetValue(Consonant.ʃ, out var sh) && spellings.TryGetValue(Consonant.ʒ, out var zh))
            {
                Assert.Contains((sh, zh), new[] { ("š", "ž"), ("sh", "zh"), ("x", "j") });
            }
            //and so do both long vowels
            if (spellings.TryGetValue(Vowel.iː, out var ii) && spellings.TryGetValue(Vowel.oː, out var oo))
            {
                Assert.Contains((ii, oo), new[] { ("ī", "ō"), ("í", "ó"), ("ii", "oo") });
            }
            Assert.Equal(l.Orthography.Style!.Spell([.. spellings.Keys]), spellings);
        });
    }

    [Fact]
    public void SelectOrthography_GeneratedLanguages_UseEveryPostalveolarAndSeveralLongVowelStyles()
    {
        var styles = GeneratedLanguages.Sample.Select(l => l.Orthography.Style).OfType<OrthographicStyle>().ToList();

        Assert.Equal(Enum.GetValues<PostalveolarSpelling>().Length, styles.Select(s => s.Postalveolars).Distinct().Count());
        Assert.True(styles.Select(s => s.LongVowels).Distinct().Count() >= 2);
        Assert.Equal(Enum.GetValues<MidVowelSpelling>().Length, styles.Select(s => s.MidVowels).Distinct().Count());
    }

    [Fact]
    public void SelectOrthography_GeneratedLanguages_SpellTheirWholeInventoryDistinctly()
    {
        Assert.All(GeneratedLanguages.Sample, l =>
        {
            Assert.True(Orthography.AreDistinct(l.Orthography.Spellings.Values));
            Assert.All(l.Phonology.Vowels.Concat<Phoneme>(l.Phonology.Consonants), p => Assert.Contains(p, l.Orthography.Spellings.Keys));
        });
    }

    [Fact]
    public void SelectOrthography_GeneratedLanguages_RarelySpellTwoDifferentWordsTheSame()
    {
        /*
          spellings can run together, so s + h can meet sh, but it should take a rare coincidence of
          words. Spelling goes by phoneme, so words told apart only by allophones, as stress can make
          them, aren't homographs of the spelling's making
         */
        bool HasHomographs(Language language) =>
            GeneratedLanguages.AllWords(language).Select(language.Phonology.Realize)
                .GroupBy(surface => surface.Spell(language.Orthography))
                .Any(forms => forms.Select(f => string.Join(" ", f.Realized.Select(p => p.IpaSymbol))).Distinct().Count() > 1);

        var count = GeneratedLanguages.Sample.Count(HasHomographs);

        Assert.True(count <= GeneratedLanguages.Sample.Count / 50, $"{count} of {GeneratedLanguages.Sample.Count} languages have homographs");
    }

    [Fact]
    public void SelectOrthography_GeneratedLanguages_UseDigraphsBesideTheirOwnLetters()
    {
        Assert.Contains(GeneratedLanguages.Sample, l =>
            l.Orthography.Spellings.Values.Contains("sh") && l.Orthography.Spellings.ContainsKey(Consonant.s) && l.Orthography.Spellings.ContainsKey(Consonant.h));
    }

    [Fact]
    public void SelectOrthography_GeneratedLanguages_SpellTheSameSoundDifferently()
    {
        var shSpellings = GeneratedLanguages.Sample.Where(l => l.Orthography.Spellings.ContainsKey(Consonant.ʃ))
            .Select(l => l.Orthography.Spell(Consonant.ʃ)).Distinct().ToList();

        Assert.True(shSpellings.Count >= 3, $"ʃ was only ever spelled {string.Join(", ", shSpellings)}");
    }

    private static readonly Orthography Capitalizing = new(Phoneme.Every.ToDictionary(p => p, p => p.IpaSymbol), StressSpelling.Unmarked, capitalizesNames: true);

    //a mark before the first letter, as an apostrophe for a glottal stop, stays as it is
    [Theory]
    [InlineData("marta", "Marta")]
    [InlineData("'itina", "'Itina")]
    [InlineData("'", "'")]
    public void Capitalized_CapitalizesTheFirstLetter(string spelling, string expected)
    {
        Assert.Equal(expected, Capitalizing.Capitalized(spelling));
        Assert.Equal(spelling, Orthography.Ipa.Capitalized(spelling));
    }

    [Fact]
    public void Spell_ANameStartsWithACapital_AfterAnyPrefix()
    {
        var phonology = TestData.Phonology(SyllableTemplates.CVF, ClusterRepair.Epenthesis);
        var name = new Root([Consonant.m, Vowel.a, Consonant.r, Consonant.t, Vowel.a], "Marta", null, true, true);
        var prefix = new Affix([Consonant.k, Vowel.o], [Case.Accusative], AffixAccent.None);
        var suffix = new Affix([Consonant.n], [Case.Accusative], AffixAccent.None);

        Assert.Equal("Marta", phonology.Realize(new Word([name])).Spell(Capitalizing));
        Assert.Equal("koMartan", phonology.Realize(new Word([prefix, name, suffix])).Spell(Capitalizing));
        Assert.Equal("marta", phonology.Realize(new Word([name])).Spell(Orthography.Ipa));
        Assert.Equal("marta", phonology.Realize(new Word([name with { IsName = false }])).Spell(Capitalizing));
    }
}
