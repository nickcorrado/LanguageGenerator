using static LanguageGenerator.Tests.Phrases;
using static LanguageGenerator.Tests.Clauses;
using static LanguageGenerator.Tests.Sentences;

namespace LanguageGenerator.Tests;

//stem slots and the words that keep stems or a class of their own in them
public class IrregularWordTests
{
    private static readonly Root GoRoot = new([Consonant.k, Vowel.a, Consonant.b, Vowel.a], "go", null, false, false);
    private static readonly Stem Went = new([new Root([Consonant.m, Vowel.i, Consonant.t], "go", null, false, false)]);
    private static readonly InflectionalCategory TenseCategory = new("Tense", [Tense.Present, Tense.Past]);
    private static readonly StemSlot Past = new([Tense.Past]);

    /*
      a verb with a tense suffix, zero in the present and -no or zero in the past, in two classes,
      the first building its past stem with a formative -v, the second on the plain stem
     */
    private static Paradigm Verbs(bool pastSuffix, StemBuilding? firstClassPast) => new()
    {
        PartOfSpeech = PartOfSpeech.Verb,
        Categories = [TenseCategory],
        Slots =
        [
            new ExponentSlot
            {
                Categories = [TenseCategory],
                Position = ExponentPosition.Suffix,
                Exponents = [.. new[] { InflectionClass.First, new InflectionClass(2) }.SelectMany(c => new CellExponent[]
                {
                    new(c, [Tense.Present], new Affix([], [Tense.Present], AffixAccent.None), []),
                    new(c, [Tense.Past], new Affix(pastSuffix ? [Consonant.n, Vowel.o] : [], [Tense.Past], AffixAccent.None), []),
                })],
            },
        ],
        Classes = new InflectionClasses.Lexical(2, 0),
        StemSpace = new([StemSlot.Plain, Past], firstClassPast is { } building ? [new SlotFormation(InflectionClass.First, Past, building)] : []),
    };

    private static Lexeme Go(Irregularity irregularity) => new(new Stem([GoRoot]), PartOfSpeech.Verb, irregularity);

    private static Word Inflected(Paradigm paradigm, Lexeme verb, Tense tense, InflectionClass? @class = null) =>
        paradigm.Inflect(verb, @class ?? InflectionClass.First, [tense]).Single();

    private static readonly Phonology Plain = TestData.Phonology(SyllableTemplates.CVF, ClusterRepair.Epenthesis);

    private static string Said(Word word) => Plain.Realize(word).Segmented(Orthography.Ipa);

    //went, not goved: a stem the word keeps takes the place of the one its class builds, in its slot's cells alone
    [Fact]
    public void Inflect_StoredStem_TakesThePlaceOfTheClasssStemInItsSlot()
    {
        var verbs = Verbs(pastSuffix: true, new Formative([Consonant.v], Side.After));
        var go = Go(new Irregularity([new StoredStem(Past, Went, StoredStemKind.Suppletive)], null));

        Assert.Equal(("mit-no", "kaba"), (Said(Inflected(verbs, go, Tense.Past)), Said(Inflected(verbs, go, Tense.Present))));
        Assert.Equal("kabav-no", Said(Inflected(verbs, Go(Irregularity.None), Tense.Past)));
    }

    //the word knows it's go's, so a text looking for go finds it whatever its stem
    [Fact]
    public void Inflect_StoredStem_RealizesItsLexeme()
    {
        var go = Go(new Irregularity([new StoredStem(Past, Went, StoredStemKind.Suppletive)], null));

        var word = Inflected(Verbs(pastSuffix: true, null), go, Tense.Past);

        Assert.Equal(go, word.Lexeme);
        Assert.True(word.Realizes(GoRoot));
    }

    /*
      a stored stem's gloss says its slot's values only where nothing else in the word does, as
      went is go.PST but Latin tul-ī is carry-1SG.PRF, and a vowel of its own is glossed as an
      ablaut is
     */
    [Theory]
    [InlineData(false, StoredStemKind.Suppletive, "go.PST")]
    [InlineData(true, StoredStemKind.Suppletive, "go-PST")]
    [InlineData(false, StoredStemKind.Ablaut, "go\\PST")]
    [InlineData(true, StoredStemKind.Ablaut, "go-PST")]
    public void Inflect_StoredStem_GlossesItsSlotWhereNothingElseSaysIt(bool pastSuffix, StoredStemKind kind, string gloss)
    {
        var go = Go(new Irregularity([new StoredStem(Past, Went, kind)], null));

        Assert.Equal(gloss, Inflected(Verbs(pastSuffix, null), go, Tense.Past).Gloss);
    }

    //a regular stem is glossed by its root alone, since what built it says nothing its cells don't
    [Theory]
    [InlineData(1, "kabav-no")]
    [InlineData(2, "kaba-no")]
    public void Inflect_FormativeStem_IsBuiltByItsClassAlone(int @class, string said)
    {
        var word = Inflected(Verbs(pastSuffix: true, new Formative([Consonant.v], Side.After)), Go(Irregularity.None), Tense.Past, new InflectionClass(@class));

        Assert.Equal((said, "go-PST"), (Said(word), word.Gloss));
    }

    [Fact]
    public void Inflect_ReduplicatedOrAblautedStem_IsTheWholeStem()
    {
        var copied = Inflected(Verbs(pastSuffix: true, new Reduplication(Side.Before, ReduplicationExtent.Partial, [Tense.Past])), Go(Irregularity.None), Tense.Past);
        var ablauted = Inflected(Verbs(pastSuffix: true, new Ablaut(new Dictionary<Vowel, Vowel> { [Vowel.a] = Vowel.u }, [Tense.Past])), Go(Irregularity.None), Tense.Past);

        Assert.Equal(("kakaba-no", "go-PST"), (Said(copied), copied.Gloss));
        Assert.Equal(("kabu-no", "go-PST"), (Said(ablauted), ablauted.Gloss));
    }

    [Theory]
    [InlineData(VerbStems.None)]
    [InlineData(VerbStems.Tense)]
    [InlineData(VerbStems.Aspect)]
    [InlineData(VerbStems.TenseAndAspect)]
    public void Generate_VerbStemsFixed_AreMet(VerbStems stems)
    {
        var spec = LanguageSpec.Free.Fix(Settings.VerbStems, stems);

        Assert.All(Enumerable.Range(0, 3).Select(seed => Generator.Generate(seed, spec)), l => Assert.Equal(stems, Settings.VerbStems.Get(l.Paradigms.Verbs)));
    }

    [Fact]
    public void Generate_PluralStemFixed_IsMet()
    {
        var spec = LanguageSpec.Free.Fix(Settings.PluralStem, true);

        Assert.All(Enumerable.Range(0, 3).Select(seed => Generator.Generate(seed, spec)), l => Assert.True(Settings.PluralStem.Get(l.Paradigms.Nouns)));
    }

    /*
      only common words keep anything, each stem in a slot its paradigm has, a comparative only
      where the comparative is an affix, and a class only where a stem's shape would have put it
      in another
     */
    [Fact]
    public void Generate_Irregularity_KeptByCommonWordsInSlotsTheyHave()
    {
        var kept = GeneratedLanguages.Sample.SelectMany(l => l.Lexicon.Words.Where(w => w.Irregularity != Irregularity.None).Select(w => (Language: l, Word: w))).ToList();

        Assert.Contains(kept, k => k.Word.Irregularity.Stems.Count > 0);
        Assert.All(kept, k =>
        {
            var (l, word) = k;
            //a word is as common as the commonest meaning it's said for
            Assert.InRange(Names.Glossed(word.Root.Meaning, word.PartOfSpeech).Min(name => Concepts.Clics.MeaningOf(name, word.PartOfSpeech) switch
            {
                Concept concept => l.WordCoiner.Colexification.With(concept).Min(c => WordFrequencies.English.RankOf(c.RootGloss, c.PartOfSpeech)),
                EnglishWord english => WordFrequencies.English.RankOf(english.Name, word.PartOfSpeech),
            }), 1, 1000);
            var paradigm = word.PartOfSpeech == PartOfSpeech.Noun ? l.Paradigms.Nouns : l.Paradigms.Verbs;
            Assert.All(word.Irregularity.Stems, s => Assert.Contains(s.Slot, word.PartOfSpeech == PartOfSpeech.Adjective
                ? l.Degree.Marker.Value is Bound ? [StemSlot.Comparative] : []
                : paradigm.StemSpace.Slots.Skip(1)));
            if (word.Irregularity.Class is { } @class)
            {
                Assert.IsType<InflectionClasses.ByShape>(paradigm.Classes.Value);
                Assert.NotEqual(paradigm.ClassOf(word.Stem, null), @class);
            }
        });
    }

    //this language with a word that keeps a stem of its own, whatever it kept before
    private static Language Keeping(Language l, string meaning, PartOfSpeech partOfSpeech, StemSlot slot, Stem stem) => l with
    {
        WordCoiner = new WordCoiner(l.WordCoiner.Colexification, (s, p, gloss) => l.WordCoiner[s.Name, p].Root with { Meaning = gloss },
            (s, p, _) => (s.Name, p) == (meaning, partOfSpeech) ? new Irregularity([new StoredStem(slot, stem, StoredStemKind.Suppletive)], null) : l.WordCoiner[s.Name, p].Irregularity),
    };

    private static Stem Suppletive(string meaning) => new([new Root([Consonant.m, Vowel.i, Consonant.t], meaning, null, false, false)]);

    private static bool IsSuppletive(Morpheme morpheme) => morpheme.Value is Root root && root.Form.SequenceEqual([Consonant.m, Vowel.i, Consonant.t]);

    //'the dogs sleep', with dogs a stem of their own, found as 'dog' all the same
    [Fact]
    public void Realize_SuppletivePlural_IsTheNounsWord()
    {
        var l = Keeping(GeneratedLanguages.With(s => s.Fix(Settings.PluralStem, true)), "dog", PartOfSpeech.Noun, new([Number.Plural]), Suppletive("dog"));

        var sentence = Syntax.Realize(l, Hearers.Familiar, DogSleeps.WithEvent(e => e with { Subject = BareNoun("dog", Number.Plural) }), "x");

        Assert.Contains(sentence.Words[IndexOf(sentence, "dog")].Word.Morphemes, IsSuppletive);
    }

    //'the dog is bigger', with a comparative of its own only where the comparative is an affix, as Bobaljik finds
    [Theory]
    [InlineData(MarkerKind.Affix, true)]
    [InlineData(MarkerKind.Word, false)]
    public void Realize_SuppletiveComparative_OnlyWhereTheComparativeIsAnAffix(MarkerKind marker, bool suppletive)
    {
        var l = Keeping(GeneratedLanguages.With(s => s.Inflecting().Fix(Settings.Comparative, marker)), "big", PartOfSpeech.Adjective, StemSlot.Comparative, Suppletive("big"));

        var sentence = Syntax.Realize(l, Hearers.Familiar, Comparing(DogIsBig, null), "x");

        Assert.Equal(suppletive, sentence.Words.SelectMany(w => w.Word.Morphemes).Any(IsSuppletive));
    }

    //firemen, as men is man's: a compound keeps its head's stems, each with the modifier joined to it
    [Fact]
    public void NounFor_AWordCompound_KeepsItsHeadsStems()
    {
        var towers = Suppletive("tower");
        var l = Keeping(GeneratedLanguages.With(s => s.Fix(Settings.Compound, CompoundForm.ModifierHead).Fix(Settings.CompoundLinker, false).Fix(Settings.PluralStem, true)),
            "tower", PartOfSpeech.Noun, new([Number.Plural]), towers);
        l = l.Classified(NounFile.Parse("watchtower THING watch.V+tower"), new Dictionary<string, VerbClass>());

        var stored = l.NounFor("watchtower").Irregularity.StemIn(new([Number.Plural]));

        Assert.NotNull(stored);
        Assert.Equal([new Modifier(l.WordCoiner.Verb("watch").Root), .. towers.Morphemes], stored.Stem.Morphemes);
    }
}
