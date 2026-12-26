using static LanguageGenerator.Tests.Clauses;
using static LanguageGenerator.Tests.Sentences;

namespace LanguageGenerator.Tests;

//reduplication, ablaut and mutation: what a paradigm's cell does to the stem besides its marker
public class ProcessTests
{
    private static readonly Lexeme Dog = new(new Stem([new Root([Consonant.k, Vowel.a, Consonant.b, Vowel.a], "dog", null, false, false)]), PartOfSpeech.Noun, Irregularity.None);
    private static readonly Lexeme Eye = new(new Stem([new Root([Vowel.a, Consonant.k, Vowel.u], "eye", null, false, false)]), PartOfSpeech.Noun, Irregularity.None);
    private static readonly InflectionalCategory NumberCategory = new("Number", [Number.Singular, Number.Plural]);
    private static readonly InflectionalCategory CaseCategory = new("Case", [Case.Nominative]);

    //a noun with a number suffix, zero in the singular and either zero or -ti in the plural, said by
    //this process too, and a nominative suffix -no
    private static Paradigm Nouns(Process process, bool pluralSuffix) => new()
    {
        PartOfSpeech = PartOfSpeech.Noun,
        Categories = [NumberCategory, CaseCategory],
        Slots =
        [
            new ExponentSlot
            {
                Categories = [NumberCategory],
                Position = ExponentPosition.Suffix,
                Exponents =
                [
                    new(InflectionClass.First, [Number.Singular], new Affix([], [Number.Singular], AffixAccent.None), []),
                    new(InflectionClass.First, [Number.Plural], new Affix(pluralSuffix ? [Consonant.t, Vowel.i] : [], [Number.Plural], AffixAccent.None), [process]),
                ],
            },
            new ExponentSlot
            {
                Categories = [CaseCategory],
                Position = ExponentPosition.Suffix,
                Exponents = [new(InflectionClass.First, [Case.Nominative], new Affix([Consonant.n, Vowel.o], [Case.Nominative], AffixAccent.None), [])],
            },
        ],
        Classes = new InflectionClasses.One(),
        StemSpace = StemSpace.Plain,
    };

    private static Word Plural(Paradigm paradigm, Lexeme noun) => paradigm.Inflect(noun, InflectionClass.First, [Number.Plural, Case.Nominative]).Single();

    private static readonly Phonology Plain = TestData.Phonology(SyllableTemplates.CVF, ClusterRepair.Epenthesis);

    private static string Said(Word word) => Plain.Realize(word).Segmented(Orthography.Ipa);

    [Theory]
    [InlineData(Side.Before, ReduplicationExtent.Partial, "ka~kaba-no", "PL~dog-NOM")]
    [InlineData(Side.After, ReduplicationExtent.Partial, "kaba~ba-no", "dog~PL-NOM")]
    [InlineData(Side.Before, ReduplicationExtent.Full, "kaba~kaba-no", "PL~dog-NOM")]
    public void Inflect_Reduplication_CopiesTheStemBesideIt(Side side, ReduplicationExtent extent, string segmented, string gloss)
    {
        var word = Plural(Nouns(new Reduplication(side, extent, [Number.Plural]), pluralSuffix: false), Dog);

        Assert.Equal((segmented, gloss), (word.Segmented(Orthography.Ipa), word.Gloss));
    }

    [Fact]
    public void Inflect_PartialReduplicationOfAVowelFirstStem_CopiesTheVowel()
    {
        var word = Plural(Nouns(new Reduplication(Side.Before, ReduplicationExtent.Partial, [Number.Plural]), pluralSuffix: false), Eye);

        Assert.Equal("a~aku-no", word.Segmented(Orthography.Ipa));
    }

    [Fact]
    public void Realize_Ablaut_ChangesTheRootsLastVowelAndGlossesItOnTheStem()
    {
        var ablaut = new Ablaut(new Dictionary<Vowel, Vowel> { [Vowel.a] = Vowel.i, [Vowel.i] = Vowel.a, [Vowel.u] = Vowel.i }, [Number.Plural]);

        var word = Plural(Nouns(ablaut, pluralSuffix: false), Dog);

        Assert.Equal(("kaba-no", "dog\\PL-NOM"), (word.Segmented(Orthography.Ipa), word.Gloss));
        Assert.Equal("kabi-no", Said(word));
    }

    [Fact]
    public void Realize_AblautWithItsMarker_GlossesBoth()
    {
        var ablaut = new Ablaut(new Dictionary<Vowel, Vowel> { [Vowel.a] = Vowel.i }, [Number.Plural]);

        var word = Plural(Nouns(ablaut, pluralSuffix: true), Dog);

        Assert.Equal("dog\\PL-PL-NOM", word.Gloss);
        Assert.Equal("kabi-ti-no", Said(word));
    }

    [Fact]
    public void Realize_Mutation_ChangesTheStemsFirstConsonantOnly()
    {
        var mutation = new Mutation(new Dictionary<Consonant, Consonant> { [Consonant.k] = Consonant.g, [Consonant.b] = Consonant.m }, [Number.Plural]);
        var paradigm = Nouns(mutation, pluralSuffix: true);

        Assert.Equal("gaba-ti-no", Said(Plural(paradigm, Dog)));
        //a stem starting with a vowel has nothing to mutate, as a Welsh word starting with a vowel doesn't soften
        Assert.Equal("aku-ti-no", Said(Plural(paradigm, Eye)));
    }

    [Theory]
    [InlineData(ProcessKind.Reduplication)]
    [InlineData(ProcessKind.Ablaut)]
    [InlineData(ProcessKind.Mutation)]
    public void Generate_PluralProcessFixed_SaysThePluralSo(ProcessKind kind)
    {
        var spec = LanguageSpec.Free.Fix(Settings.PluralProcess, kind);

        Assert.All(Enumerable.Range(0, 5).Select(seed => Generator.Generate(seed, spec)), l => Assert.Equal(kind, Settings.PluralProcess.Get(l.Paradigms.Nouns)));
    }

    //a random spec found that these threw, where nothing could mutate
    [Fact]
    public void Problems_PluralByMutationWithNothingToMutate_AreRefused()
    {
        var spec = LanguageSpec.Free.Fix(Settings.PluralProcess, ProcessKind.Mutation);

        Assert.NotEmpty(spec.Fix(Settings.Consonants, [Consonant.w]).Problems());
        //three are enough, as p and b both become m
        Assert.NotEmpty(spec.Fix(Settings.ConsonantCount, 2).Problems());
    }

    [Fact]
    public void Generate_PluralByMutationWithFewConsonants_HasOnesThatMutate()
    {
        var spec = LanguageSpec.Free.Fix(Settings.PluralProcess, ProcessKind.Mutation).Fix(Settings.ConsonantCount, 3);

        Assert.All(Enumerable.Range(0, 3), seed => SpecTests.AssertMeets(Generator.Generate(seed, spec), spec));
    }

    [Fact]
    public void Generate_ImperfectiveReduplicationFixed_CopiesTheStemInTheImperfective()
    {
        var spec = LanguageSpec.Free.Fix(Settings.ImperfectiveReduplication, true);

        Assert.All(Enumerable.Range(0, 5).Select(seed => Generator.Generate(seed, spec)), l =>
        {
            var verbs = l.Paradigms.Verbs;
            var see = l.Lexicon.Words.First(w => w.PartOfSpeech == PartOfSpeech.Verb);
            var cell = verbs.Cells.First(c => c.Contains(Viewpoint.Imperfective));
            Assert.Contains(verbs.Inflect(see, l.ConjugationOf(see), cell).SelectMany(w => w.Morphemes), m => m.Value is Reduplicant);
        });
    }

    /*
      an ablaut's every vowel becomes another, and where a class says several values by ablaut, as
      the past and the future, no vowel becomes the same one in two of them, so each form differs
      from the plain one and from each other
     */
    [Fact]
    public void Generate_Ablauts_ChangeEveryVowelAndTellValuesApart()
    {
        var languages = Enumerable.Range(0, 5).Select(seed => Generator.Generate(seed, LanguageSpec.Free.Fix(Settings.Fusion, Fusion.Ablaut).Fix(Settings.Tenses, Tenses.PresentPastFuture)))
            .Concat(GeneratedLanguages.Sample).ToList();

        var checkedAny = false;
        Assert.All(languages, l => Assert.All(l.Paradigms.All, paradigm => Assert.All(paradigm.Classes.All, @class =>
        {
            var ablauts = paradigm.Slots.SelectMany(s => s.Exponents).Where(e => e.Class == @class).SelectMany(e => e.Processes)
                .Select(p => p.Value).OfType<Ablaut>().Distinct().ToList();
            checkedAny |= ablauts.Count > 0;
            Assert.All(ablauts, a => Assert.All(a.Vowels, v => Assert.NotEqual(v.Key, v.Value)));
            Assert.All(l.Phonology.Vowels, v => Assert.Equal(ablauts.Count, ablauts.Select(a => a.Vowels[v]).Distinct().Count()));
        })));
        Assert.True(checkedAny);
    }

    //as Tagalog maganda 'beautiful' has magaganda and Arabic kabīr 'big' has kibār
    [Fact]
    public void Realize_AgreeingAdjective_CopiesOrChangesItsStemAsTheNounDoes()
    {
        foreach (var kind in new[] { ProcessKind.Reduplication, ProcessKind.Ablaut })
        {
            var l = GeneratedLanguages.With(s => s.Fix(Settings.PluralProcess, kind).Fix(Settings.AdjectiveAgreement, AdjectiveAgreement.Agreement));
            var dogs = new NounPhrase(new Noun("dog", [new("big", null)], null, new Determination.Bare(Number.Plural), null), null, new Unregarded());

            var sentence = Syntax.Realize(l, Hearers.Familiar, Declared(new Event(new Doing("sleep", null), dogs, [], []), Tense.Present, null, false), "the big dogs are sleeping");

            var dog = sentence.Words[IndexOf(sentence, "dog")].Word;
            var big = sentence.Words[IndexOf(sentence, "big")].Word;
            Assert.Equal(dog.Morphemes.Any(m => m.Value is Reduplicant), big.Morphemes.Any(m => m.Value is Reduplicant));
            Assert.Equal(dog.Changes.Count > 0, big.Changes.Count > 0);
            Assert.True(dog.Morphemes.Any(m => m.Value is Reduplicant) || dog.Changes.Count > 0);
        }
    }
}
