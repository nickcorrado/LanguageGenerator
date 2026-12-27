using static LanguageGenerator.Tests.Clauses;
using static LanguageGenerator.Tests.Phrases;
namespace LanguageGenerator.Tests;

public class GenderTests
{
    private static Lexeme Noun(string meaning, params Phoneme[] form) => new(new Stem([new Root([.. form], meaning, null, false, false)]), PartOfSpeech.Noun, Irregularity.None);

    private static GenderSystem System(NounGenders genders, GenderAssignment assignment) =>
        new() { Genders = genders, Assignment = assignment, Markers = null, VerbsAgree = false };

    //which gender markers a word has, by gloss
    private static List<string> GenderGlosses(Word word) =>
        [.. word.Morphemes.Where(m => m.Value is Affix { Grammemes: [Gender] }).Select(m => m.Gloss)];

    [Theory]
    [InlineData("woman", "F")]
    [InlineData("king", "M")]
    [InlineData("person", "M")]
    public void Of_People_AreBySex(string meaning, string gloss)
    {
        foreach (var assignment in Enum.GetValues<GenderAssignment>())
        {
            foreach (var genders in new[] { NounGenders.MasculineFeminine, NounGenders.MasculineFeminineNeuter })
            {
                Assert.Equal(gloss, System(genders, assignment).Of(Noun(meaning, Consonant.t, Vowel.i))!.Gloss);
            }
        }
    }

    [Theory]
    [InlineData("stone", "NANM")]
    [InlineData("dog", "ANM")]
    [InlineData("hunter", "ANM")]
    public void Of_SemanticAnimacy_MakesLivingThingsAnimate(string meaning, string gloss)
    {
        Assert.Equal(gloss, System(NounGenders.AnimateInanimate, GenderAssignment.Semantic).Of(Noun(meaning, Consonant.t, Vowel.a, Consonant.k))!.Gloss);
    }

    [Fact]
    public void Of_SemanticAssignment_PutsEverythingButPeopleInOneGender()
    {
        var three = System(NounGenders.MasculineFeminineNeuter, GenderAssignment.Semantic);
        var two = System(NounGenders.MasculineFeminine, GenderAssignment.Semantic);

        Assert.All(new[] { Noun("stone", Vowel.i), Noun("dog", Vowel.a), Noun("tree", Consonant.k) }, n =>
        {
            Assert.Equal(Gender.Neuter, three.Of(n));
            Assert.Equal(Gender.Masculine, two.Of(n));
        });
    }

    [Theory]
    [InlineData(NounGenders.MasculineFeminineNeuter, "F", "M", "N")]
    [InlineData(NounGenders.MasculineFeminine, "F", "M", "M")]
    [InlineData(NounGenders.AnimateInanimate, "NANM", "NANM", "ANM")]
    public void Of_FormalAssignment_GoesByTheRootsLastSound(NounGenders genders, string frontVowel, string otherVowel, string consonant)
    {
        var system = System(genders, GenderAssignment.SemanticAndFormal);

        Assert.Equal(frontVowel, system.Of(Noun("stone", Consonant.t, Vowel.e))!.Gloss);
        //a is central, but open, and goes with the front vowels, as Latin and Spanish -a does
        Assert.Equal(frontVowel, system.Of(Noun("stone", Consonant.t, Vowel.a))!.Gloss);
        Assert.Equal(otherVowel, system.Of(Noun("stone", Consonant.t, Vowel.o))!.Gloss);
        Assert.Equal(otherVowel, system.Of(Noun("stone", Consonant.t, Vowel.ɨ))!.Gloss);
        Assert.Equal(consonant, system.Of(Noun("stone", Consonant.t, Vowel.a, Consonant.k))!.Gloss);
    }

    [Fact]
    public void Of_LanguageWithoutGender_IsNothing()
    {
        Assert.Null(System(NounGenders.None, GenderAssignment.SemanticAndFormal).Of(Noun("woman", Vowel.a)));
    }

    [Fact]
    public void Generate_GenderMarkers_AreDistinctWithTheFirstGenderUnmarked()
    {
        Assert.All(GeneratedLanguages.Sample.Where(l => l.Genders.Markers is not null), l =>
        {
            var markers = l.Genders.Values.Select(g => l.Genders.Markers!.Affixes[g]).ToList();
            Assert.Empty(markers[0].Form);
            Assert.All(markers.Skip(1), m => Assert.NotEmpty(m.Form));
            Assert.Equal(markers.Count, markers.Select(m => string.Join(" ", m.Form.Select(p => p.IpaSymbol))).Distinct().Count());
        });
    }

    [Fact]
    public void Generate_IsolatingLanguages_HaveNoGenderMarkers()
    {
        Assert.All(GeneratedLanguages.Sample.Where(l => l.MorphologicalProfile.Fusion == Fusion.Isolating), l => Assert.Null(l.Genders.Markers));
    }

    [Fact]
    public void Realize_AgreeingAdjective_TakesItsNounsGender()
    {
        //sun, as a thing, is neuter in a semantic system; whatever the gender, the adjective shows it
        foreach (var language in GeneratedLanguages.Sample.Where(l => l.Genders.Markers is not null && l.AdjectiveAgreement == AdjectiveAgreement.Agreement))
        {
            foreach (var noun in new[] { "sun", "person", "dog" })
            {
                var gender = language.GenderOf(noun)!;
                var sentence = Syntax.Realize(language, Hearers.Familiar, Declared(new Event(new Doing("sleep", null), new NounPhrase(new Noun(noun, [new("big", null)], null, new Determination.Bare(Number.Singular), null), null, new Unregarded()), [], []), Tense.Present, null, false), "x");
                var big = sentence.Words.Single(w => w.Word.Root?.Meaning == "big").Word;

                Assert.Equal(language.Genders.Markers!.Affixes[gender].Form.Count == 0 ? [] : [gender.Gloss], GenderGlosses(big));
            }
        }
    }

    [Fact]
    public void Realize_NonagreeingAdjectives_ShowNoGender()
    {
        foreach (var language in GeneratedLanguages.Sample.Where(l => l.Genders.Markers is not null && l.AdjectiveAgreement != AdjectiveAgreement.Agreement))
        {
            var sentence = Syntax.Realize(language, Hearers.Familiar, Declared(new Event(new Doing("sleep", null), new NounPhrase(new Noun("sun", [new("big", null)], null, new Determination.Bare(Number.Singular), null), null, new Unregarded()), [], []), Tense.Present, null, false), "x");

            //the verb may agree in gender, but the adjective doesn't
            var big = sentence.Words.Single(w => w.Word.Root?.Meaning == "big").Word;
            Assert.Empty(GenderGlosses(big));
        }
    }

    [Fact]
    public void Realize_VerbThatAgreesInGender_TakesItsSubjects()
    {
        var agreeing = GeneratedLanguages.Sample.Where(l => l.Genders.VerbsAgree).ToList();

        Assert.NotEmpty(agreeing);
        Assert.All(agreeing, l =>
        {
            foreach (var subject in new Argument[] { BareNoun("person", Number.Singular), BareNoun("sun", Number.Singular), (Pronoun)new ThirdPerson(Number.Singular, l.Genders.Values[^1], new Unregarded()) })
            {
                var gender = subject.Value is NounPhrase n ? l.GenderOf(n.Head.Meaning)! : l.Genders.Values[^1];
                var sentence = Syntax.Realize(l, Hearers.Familiar, Declared(new Event(new Doing("sleep", null), subject, [], []), Tense.Present, null, false), "x");
                var sleep = sentence.Words.Single(w => w.Word.Root?.Meaning == "sleep").Word;

                Assert.Equal(l.Genders.Markers!.Affixes[gender].Form.Count == 0 ? [] : [gender.Gloss], GenderGlosses(sleep));
            }
        });
    }

    [Fact]
    public void Generate_VerbsAgreeInGender_OnlyWhereTheyAgreeWithTheirSubject()
    {
        Assert.All(GeneratedLanguages.Sample.Where(l => l.Genders.VerbsAgree), l =>
            Assert.Contains(l.Paradigms.Verbs.Categories, c => c.Is<Person>()));
    }
}

//what these tests mostly ask: the gender of a noun, going by the test nouns
internal static class GenderSystemExtensions
{
    public static Gender? Of(this GenderSystem system, Lexeme noun) => system.Of(noun, TestNouns.Of(noun.Root.Meaning));
}
