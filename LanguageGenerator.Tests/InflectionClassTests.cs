using static LanguageGenerator.Tests.Sentences;

namespace LanguageGenerator.Tests;

public class InflectionClassTests
{
    private static readonly Root Sit = new([Consonant.s, Vowel.i, Consonant.t], "sit", null, false, false);
    private static readonly Root Hunt = new([Consonant.h, Vowel.u, Consonant.n, Consonant.t], "hunt", null, false, false);
    private static readonly Affix AgentPrefix = new([Consonant.k, Vowel.a], [Derivation.Agent], AffixAccent.None);
    private static readonly Lexeme Dog = new(new Stem([new Root([Consonant.k, Vowel.a, Consonant.b, Vowel.a], "dog", null, false, false)]), PartOfSpeech.Noun, Irregularity.None);
    private static readonly InflectionalCategory NumberCategory = new("Number", [Number.Singular, Number.Plural]);

    //a noun paradigm with a zero singular and a plural -ti in the first class and -no in the second
    private static Paradigm TwoClasses()
    {
        static Affix Suffix(Phoneme[] form, Grammeme number) => new(form, [number], AffixAccent.None);
        var slot = new ExponentSlot
        {
            Categories = [NumberCategory],
            Position = ExponentPosition.Suffix,
            Exponents =
            [
                new(new(1), [Number.Singular], Suffix([], Number.Singular), []),
                new(new(1), [Number.Plural], Suffix([Consonant.t, Vowel.i], Number.Plural), []),
                new(new(2), [Number.Singular], Suffix([], Number.Singular), []),
                new(new(2), [Number.Plural], Suffix([Consonant.n, Vowel.o], Number.Plural), []),
            ],
        };
        return new Paradigm { PartOfSpeech = PartOfSpeech.Noun, Categories = [NumberCategory], Slots = [slot], Classes = new InflectionClasses.Lexical(2, 0), StemSpace = StemSpace.Plain };
    }

    private static string Segmented(IReadOnlyList<Word> words) => string.Join(" ", words.Select(w => w.Segmented(Orthography.Ipa)));

    [Fact]
    public void Inflect_EachClass_TakesItsOwnExponents()
    {
        var paradigm = TwoClasses();

        Assert.Equal("kaba-ti", Segmented(paradigm.Inflect(Dog, new(1), [Number.Plural])));
        Assert.Equal("kaba-no", Segmented(paradigm.Inflect(Dog, new(2), [Number.Plural])));
    }

    [Fact]
    public void Inflect_AClassTheParadigmLacks_Throws()
    {
        Assert.Throws<ArgumentException>(() => TwoClasses().Inflect(Dog, new(3), [Number.Plural]));
    }

    public static TheoryData<int, Phoneme, int> Endings => new()
    {
        { 3, Vowel.e, 1 },
        { 3, Vowel.a, 1 },
        { 3, Vowel.u, 2 },
        { 3, Consonant.t, 3 },
        { 2, Vowel.i, 1 },
        { 2, Vowel.o, 2 },
        { 2, Consonant.t, 2 },
    };

    [Theory]
    [MemberData(nameof(Endings))]
    public void ClassesByShape_FollowTheSoundAStemEndsIn(int count, Phoneme final, int expected)
    {
        Assert.Equal(new InflectionClass(expected), new InflectionClasses.ByShape(count).Of(final));
    }

    //a derivational affix fixes the class of what it makes, even one before the root, as a prefix is
    [Fact]
    public void Of_ADerivedStem_FollowsItsOutermostDerivation()
    {
        InflectionClasses byShape = new InflectionClasses.ByShape(3);
        Stem sitter = new([AgentPrefix, Sit]), hunter = new([AgentPrefix, Hunt]);

        Assert.Equal(new InflectionClasses.ByShape(3).Of(Vowel.a), byShape.Of(sitter, null));
        Assert.All(Enumerable.Range(0, 40), seed =>
        {
            InflectionClasses classes = new InflectionClasses.Lexical(5, seed);
            Assert.Equal(classes.Of(sitter, null), classes.Of(hunter, null));
        });
    }

    [Fact]
    public void Of_ACompound_FollowsItsHead()
    {
        var tower = new Root([Consonant.t, Vowel.a, Consonant.w, Vowel.ə, Consonant.r], "tower", null, false, false);
        Assert.All(Enumerable.Range(0, 40), seed =>
        {
            InflectionClasses classes = new InflectionClasses.Lexical(5, seed);
            Assert.Equal(classes.Of(new Stem([tower]), null), classes.Of(new Stem([new Modifier(Sit), tower]), null));
            Assert.Equal(classes.Of(new Stem([tower]), null), classes.Of(new Stem([tower, new Modifier(Hunt)]), null));
        });
    }

    //classes differ in their affixes or an ablaut of their own, the first class's being the paradigm's as it'd be with none
    [Fact]
    public void Generate_ClassesAfterTheFirst_EachHaveAnAffixOfTheirOwn_AndShareTheFirstsZerosAndParticles()
    {
        var classed = GeneratedLanguages.Sample.SelectMany(l => l.Paradigms.All).Where(p => p.Classes.Count > 1).ToList();
        Assert.NotEmpty(classed);
        Assert.All(classed, paradigm =>
        {
            Morpheme In(ExponentSlot slot, InflectionClass @class, IReadOnlyList<Grammeme> cell) => slot.ExponentFor(@class, cell);
            foreach (var @class in paradigm.Classes.All.Skip(1))
            {
                var own = paradigm.Slots.SelectMany(s => Paradigm.Combinations(s.Categories).Select(cell => (Slot: s, Cell: cell)))
                    .Where(c => !In(c.Slot, @class, c.Cell).Form.SequenceEqual(In(c.Slot, InflectionClass.First, c.Cell).Form)).ToList();
                var ownAblaut = paradigm.Slots.SelectMany(s => s.Exponents).Any(e => e.Class == @class && e.Processes.Any(p => p.Value is Ablaut)
                    && !paradigm.Slots.SelectMany(s => s.Exponents).Any(f => f.Class == InflectionClass.First && f.Processes.Any(p => p.Value is Ablaut)));
                Assert.True(own.Count > 0 || ownAblaut, $"Class {@class.Number} of a {paradigm.PartOfSpeech} paradigm has nothing of its own.");
                Assert.All(own, c =>
                {
                    Assert.True(c.Slot.Position is ExponentPosition.Prefix or ExponentPosition.Suffix, $"A {paradigm.PartOfSpeech} particle differs in class {@class.Number}.");
                    Assert.NotEmpty(In(c.Slot, InflectionClass.First, c.Cell).Form);
                });
            }
        });
    }

    [Fact]
    public void Generate_Pronouns_HaveOneClass()
    {
        Assert.All(GeneratedLanguages.Sample, l => Assert.IsType<InflectionClasses.One>(l.Pronouns.Paradigm.Classes.Value));
    }

    public static TheoryData<int, InflectionClassBasis> Declensions => new()
    {
        { 2, InflectionClassBasis.Gender },
        { 3, InflectionClassBasis.Gender },
        { 3, InflectionClassBasis.Shape },
        { 5, InflectionClassBasis.Lexical },
        { 1, InflectionClassBasis.None },
    };

    [Theory]
    [MemberData(nameof(Declensions))]
    public void Generate_FixedDeclensions_AreMet(int count, InflectionClassBasis basis)
    {
        var language = GeneratedLanguages.With(s => s.Fix(Settings.Declensions, count).Fix(Settings.DeclensionBasis, basis));

        Assert.Equal((count, basis), (language.Paradigms.Nouns.Classes.Count, language.Paradigms.Nouns.Classes.Basis));
    }

    public static TheoryData<int, InflectionClassBasis> Conjugations => new()
    {
        { 2, InflectionClassBasis.Shape },
        { 4, InflectionClassBasis.Lexical },
    };

    [Theory]
    [MemberData(nameof(Conjugations))]
    public void Generate_FixedConjugations_AreMet(int count, InflectionClassBasis basis)
    {
        var language = GeneratedLanguages.With(s => s.Fix(Settings.Conjugations, count).Fix(Settings.ConjugationBasis, basis));

        Assert.Equal((count, basis), (language.Paradigms.Verbs.Classes.Count, language.Paradigms.Verbs.Classes.Basis));
    }

    /*
      where declensions follow gender, a noun is in its gender's, and an adjective agreeing with it in
      the same one, so the two take the same markers for number and case, as Latin bon-us domin-us
      and bon-a femin-a do
     */
    [Fact]
    public void Realize_DeclensionsByGender_PutANounAndItsAdjectiveInItsGendersDeclension()
    {
        var spec = LanguageSpec.Free.Fix(Settings.DeclensionBasis, InflectionClassBasis.Gender).Fix(Settings.AdjectiveAgreement, AdjectiveAgreement.Agreement);
        static IEnumerable<string> Markers(Word word) => word.Morphemes.Select(m => m.Value).OfType<Affix>()
            .Where(a => a.Grammemes.Any(g => g is Number or Case or Localization)).Select(a => string.Concat(a.Form.Select(p => p.IpaSymbol)));
        Assert.All(Enumerable.Range(0, 10).Select(seed => Generator.Generate(seed, spec)), language =>
        {
            var byGender = Assert.IsType<InflectionClasses.ByGender>(language.Paradigms.Nouns.Classes.Value);
            foreach (var noun in new[] { "dog", "woman", "man", "stone" })
            {
                Assert.Equal(byGender.Classes[language.GenderOf(noun)!], language.DeclensionOf(noun));
                var subject = new NounPhrase(new Noun(noun, [new("big", null)], null, new Determination.Bare(Number.Plural), null), null, new Unregarded());
                var sentence = Syntax.Realize(language, Hearers.Familiar, Clauses.Declared(new Event(new Doing("sleep", null), subject, [], []), Tense.Present, null, false), "x");
                var nounWord = sentence.Words[IndexOf(sentence, language.NounFor(noun).Root)].Word;
                var adjective = sentence.Words[IndexOf(sentence, language.WordCoiner.Adjective("big").Root)].Word;
                Assert.Equal(Markers(nounWord), Markers(adjective));
            }
        });
    }

    public static TheoryData<string, string> Impossible => new()
    {
        { """{ "declensions": 2, "fusion": "Isolating" }""", "Declensions differ in their affixes" },
        { """{ "conjugations": 3, "fusion": "Isolating" }""", "Conjugations differ in their affixes" },
        { """{ "declensions": 3, "declension-basis": "None" }""", "declension-basis is None just where" },
        { """{ "declensions": 4, "declension-basis": "Shape" }""", "Shape sorts nouns into three at most" },
        { """{ "conjugations": 1, "conjugation-basis": "Lexical" }""", "conjugation-basis is None just where" },
        { """{ "declension-basis": "Gender", "genders": "None" }""", "Declensions can only follow gender" },
        { """{ "declensions": 3, "declension-basis": "Gender", "genders": "MasculineFeminine" }""", "can't outnumber the genders" },
        { """{ "conjugations": 2, "tense": "None", "aspect": false, "verb-agreement": false }""", "More than one conjugation needs" },
        { """{ "declensions": 3, "declension-basis": "Shape", "syllable-template": "CV" }""", "Shape sorts words into three classes only where" },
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
