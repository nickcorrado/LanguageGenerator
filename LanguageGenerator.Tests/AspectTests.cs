using static LanguageGenerator.Tests.Phrases;
using static LanguageGenerator.Tests.Clauses;
using static LanguageGenerator.Tests.Sentences;

namespace LanguageGenerator.Tests;

public class AspectTests
{
    private static Sentence Parsed(string gloss) => Stated(Assert.Single(ClauseFile.Parse($"x\n  {gloss}")).Utterance);


    private static Rendering Realized(Language language, Sentence statement) => Syntax.Realize(language, Hearers.Familiar, statement, "x");

    //a few languages marking the perfect and the progressive as these say, each generated for the test
    private static IEnumerable<Language> Languages(AspectKind perfect, AspectKind progressive, Func<LanguageSpec, LanguageSpec>? more = null) =>
        Enumerable.Range(0, 4).Select(seed => Generator.Generate(seed, (more ?? (s => s))(LanguageSpec.Free.Fix(Settings.Perfect, perfect).Fix(Settings.Progressive, progressive))));

    private static IReadOnlyList<string> Glosses(Rendering sentence) => [.. sentence.Words.Select(w => w.Gloss)];

    [Fact]
    public void Generate_IsolatingLanguages_HaveNoAspectAffixes() =>
        Assert.All(GeneratedLanguages.Sample.Where(l => l.MorphologicalProfile.Fusion == Fusion.Isolating),
            l => Assert.DoesNotContain(l.Aspects.All, m => m?.Value is Bound));

    [Fact]
    public void Generate_PerfectAndProgressiveParticles_SoundDifferent() =>
        Assert.All(Languages(AspectKind.Particle, AspectKind.Particle), l =>
            Assert.False(Assert.IsType<Free>(l.Aspects.Perfect?.Value).Particle.Form.SequenceEqual(Assert.IsType<Free>(l.Aspects.Progressive?.Value).Particle.Form)));

    [Fact]
    public void Realize_UnmarkedPerfect_IsAPerfectivePast() =>
        Assert.All(Languages(AspectKind.None, AspectKind.None), l =>
            Assert.Equal(Glosses(Realized(l, DogEatsFish.At(Tense.Past, Viewpoint.Perfective))), Glosses(Realized(l, DogEatsFish.At(Tense.Present, RelativeTense.Perfect)))));

    [Fact]
    public void Realize_UnmarkedPastPerfect_StaysPast() =>
        Assert.All(Languages(AspectKind.None, AspectKind.None), l =>
            Assert.Equal(Glosses(Realized(l, DogEatsFish.At(Tense.Future, Viewpoint.Perfective))), Glosses(Realized(l, DogEatsFish.At(Tense.Future, RelativeTense.Perfect)))));

    public static TheoryData<Aspectual> ProgressiveAndHabitual => [Viewpoint.Progressive, Recurrence.Habitual];

    [Theory]
    [MemberData(nameof(ProgressiveAndHabitual))]
    public void Realize_UnmarkedProgressiveOrHabitual_IsAnImperfective(Aspectual aspect) =>
        Assert.All(Languages(AspectKind.None, AspectKind.None, s => s.Fix(Settings.Habitual, AspectKind.None)), l =>
            Assert.Equal(Glosses(Realized(l, DogEatsFish.At(Tense.Past, null))), Glosses(Realized(l, DogEatsFish.At(Tense.Past, aspect)))));

    [Fact]
    public void Realize_HabitualBe_IsTheCopulaThatSaysWhat() =>
        Assert.All(Languages(AspectKind.None, AspectKind.None, s => s.Fix(Settings.Habitual, AspectKind.Be).Fix(Settings.LocationalCopula, true)), l =>
        {
            var habitual = Realized(l, DogEatsFish.At(Tense.Past, Recurrence.Habitual));
            Assert.True(IndexOf(habitual, l.Predication.Copula.Root) >= 0);
            Assert.Equal([l.WordCoiner.Verb("eat").Root], habitual.Words[IndexOf(habitual, l.WordCoiner.Verb("eat").Root)].Word.Morphemes.Select(m => m.Value as Root));
        });

    [Theory]
    [InlineData(AspectKind.Have, "have")]
    [InlineData(AspectKind.Finish, "finish")]
    public void Realize_PerfectAuxiliary_TakesTheTenseAndLeavesTheVerbBare(AspectKind kind, string meaning) =>
        Assert.All(Languages(kind, AspectKind.None), l =>
        {
            var perfect = Realized(l, DogEatsFish.At(Tense.Past, RelativeTense.Perfect));
            var plain = Realized(l, DogEatsFish.At(Tense.Past, null));
            var eat = l.WordCoiner.Verb("eat").Root;

            Assert.Equal([eat], perfect.Words[IndexOf(perfect, eat)].Word.Morphemes.Select(m => m.Value as Root));
            //the auxiliary is inflected just as the plain verb was
            Assert.Equal(plain.Words.Count, perfect.Words.Count - 1);
            Assert.Equal(plain.Words[IndexOf(plain, eat)].Gloss.Replace("eat", meaning), perfect.Words[IndexOf(perfect, meaning)].Gloss);
        });

    [Fact]
    public void Realize_FinishAuxiliary_FollowsTheVerbInVOAndOV() =>
        Assert.All((bool[])[true, false], objectFirst => Assert.All(Languages(AspectKind.Finish, AspectKind.None, s => s.ObjectFirst(objectFirst)), l =>
        {
            var perfect = Realized(l, DogEatsFish.At(Tense.Present, RelativeTense.Perfect));
            Assert.True(IndexOf(perfect, "finish") > IndexOf(perfect, l.WordCoiner.Verb("eat").Root));
        }));

    [Fact]
    public void Realize_HaveAuxiliary_GoesBeforeTheVerbInVOAndAfterItInOV() =>
        Assert.All((bool[])[true, false], objectFirst => Assert.All(Languages(AspectKind.Have, AspectKind.None, s => s.ObjectFirst(objectFirst)), l =>
        {
            var perfect = Realized(l, DogEatsFish.At(Tense.Present, RelativeTense.Perfect));
            var before = IndexOf(perfect, "have") < IndexOf(perfect, l.WordCoiner.Verb("eat").Root);
            Assert.Equal(l.WordOrder.VerbPhraseDirectionality == HeadDirectionality.Initial, before);
        }));

    [Fact]
    public void Realize_ProgressiveBe_IsTheCopulaThatSaysWhere() =>
        Assert.All(Languages(AspectKind.None, AspectKind.Be, s => s.Fix(Settings.LocationalCopula, true)), l =>
        {
            var progressive = Realized(l, DogEatsFish.At(Tense.Present, Viewpoint.Progressive));
            Assert.True(IndexOf(progressive, l.Predication.LocationalCopula!.Root) >= 0);
        });

    [Fact]
    public void Realize_NegatedPerfectAuxiliary_NegatesTheAuxiliaryAndNotTheVerb() =>
        Assert.All(Languages(AspectKind.Have, AspectKind.None, s => s.Fix(Settings.Negation, NegationStrategy.Prefix, NegationStrategy.Suffix)), l =>
        {
            var hasNot = Realized(l, DogEatsFish.At(Tense.Present, RelativeTense.Perfect).Not());
            static bool Negated(Word word) => word.Morphemes.Any(m => m.Value is Affix { Grammemes: var g } && g.Contains(Polarity.Negative));

            Assert.True(Negated(hasNot.Words[IndexOf(hasNot, "have")].Word));
            Assert.False(Negated(hasNot.Words[IndexOf(hasNot, l.WordCoiner.Verb("eat").Root)].Word));
        });

    [Fact]
    public void Realize_AspectAffix_GoesNextToTheRootOutsideThePassive()
    {
        var languages = Languages(AspectKind.Affix, AspectKind.None, s => s.Fix(Settings.HasPassive, true).Inflecting()).Where(l => l.Passive is { Exponent.Value: Bound }).ToList();
        Assert.NotEmpty(languages);
        Assert.All(languages, l =>
        {
            var sentence = Realized(l, Declared(new Event(new Done(new Doing("eat", (Argument)new Promoted()), null), Fish, [], []), Tense.Past, RelativeTense.Perfect, false));
            var morphemes = sentence.Words[IndexOf(sentence, l.WordCoiner.Verb("eat").Root)].Word.Morphemes.Select(m => m.Value).ToList();
            var root = morphemes.FindIndex(m => m is Root);
            var prefix = Assert.IsType<Bound>(l.Aspects.Perfect?.Value).Side == Side.Before;
            var passivePrefix = l.Passive!.Exponent.Side == Side.Before;

            var perfect = morphemes.FindIndex(m => m is Affix { Grammemes: [var g] } && g == RelativeTense.Perfect);
            Assert.Equal(prefix ? root - (passivePrefix ? 2 : 1) : root + (passivePrefix ? 1 : 2), perfect);
        });
    }

    [Fact]
    public void Realize_AspectParticle_GoesBesideTheVerb() =>
        Assert.All(Languages(AspectKind.None, AspectKind.Particle), l =>
        {
            var sentence = Realized(l, DogEatsFish.At(Tense.Present, Viewpoint.Progressive));
            var at = sentence.Words.ToList().FindIndex(w => w.Word.Morphemes.Any(m => m.Value is Particle { Grammemes: [var g] } && g == Viewpoint.Progressive));
            var eat = IndexOf(sentence, l.WordCoiner.Verb("eat").Root);
            Assert.True(at >= 0);
            Assert.Equal(Assert.IsType<Free>(l.Aspects.Progressive?.Value).Side == Side.Before ? eat - 1 : eat + 1, at);
        });

    [Fact]
    public void Realize_CopulaWithAnAspectMarker_IsNeverDropped() =>
        Assert.All(Languages(AspectKind.Particle, AspectKind.None, s => s.Fix(Settings.ZeroCopula, true).Fix(Settings.PredicativeAdjectives, PredicativeAdjectives.Nonverbal)), l =>
        {
            var big = Declared(new Event(new Being(new Adjective("big", null), new Plain()), Dog, [], []), Tense.Present, RelativeTense.Perfect, false);
            Assert.True(IndexOf(Realized(l, big), l.Predication.Copula.Root) >= 0);
        });

    [Fact]
    public void Realize_PerfectAuxiliaryUnderASuffix_PutsTheSuffixOnTheAuxiliary() =>
        Assert.All(Languages(AspectKind.Have, AspectKind.None, s => s.Fix(Settings.SubordinatorOf(Subordinator.If), ExponentPosition.Suffix).Fix(Settings.TemporalBalance, BalanceKind.Balanced)), l =>
        {
            var main = Declared(new Event(new Doing("sleep", null), BareNoun("cat", Number.Singular), [], []), Tense.Present, null, false);
            var sentence = Realized(l, Under(main, Subordinator.If, DogEatsFish.At(Tense.Present, RelativeTense.Perfect), false));

            Assert.Contains(l.Subordination.Markers[Subordinator.If].Marker.Marker, sentence.Words[IndexOf(sentence, "have")].Word.Morphemes);
        });

    [Fact]
    public void Realize_EveryAspectInEveryLanguage_SaysIt()
    {
        var clauses = new Func<Aspectual, Sentence>[]
        {
            aspect => DogEatsFish.At(Tense.Present, aspect),
            aspect => Declared(new Event(new Done(new Doing("eat", (Argument)new Promoted()), Dog), Fish, [], []), Tense.Past, aspect, false),
            aspect => Declared(new Event(new Being(new Adjective("big", null), new Plain()), Dog, [], []), Tense.Present, aspect, false),
            aspect => Asked(DogEatsFish.At(Tense.Past, aspect), null),
        };
        Assert.All(GeneratedLanguages.Sample, l =>
        {
            foreach (var clause in clauses)
            {
                Assert.NotEmpty(Realized(l, clause(RelativeTense.Perfect)).Words);
                Assert.NotEmpty(Realized(l, clause(Viewpoint.Progressive)).Words);
                Assert.NotEmpty(Realized(l, clause(Recurrence.Habitual)).Words);
            }
        });
    }

    [Theory]
    [InlineData("repair  subject:nobody  object:3SG.N  hearer:below.close", null)]
    [InlineData("repair.PRF  subject:nobody  object:3SG.N  hearer:below.close", "Perfect")]
    [InlineData("mend.PST.PROG  subject:3SG.F  object:net.NDF  hearer:below.close", "Progressive")]
    [InlineData("walk.PST.HAB  subject:3SG.F  hearer:below.close", "Habitual")]
    public void Parse_PerfectProgressiveAndHabitual_AreAspects(string gloss, string? aspect) =>
        Assert.Equal(aspect, AspectOf(Parsed(gloss))?.Name);

    [Theory]
    [InlineData("go.IMP.PRF  hearer:below.close", "a command has no tense or aspect")]
    [InlineData("sing.PFV.PROG  subject:3SG.F  hearer:below.close", "PROG can't go over PFV")]
    [InlineData("sing.HAB.PROG  subject:3SG.F  hearer:below.close", "PROG goes before HAB")]
    [InlineData("go.PRF.PFV  subject:2SG  hearer:below.close", "PFV goes before PRF")]
    [InlineData("sing.NEG.PFV  subject:3SG.F  hearer:below.close", "PFV goes before NEG")]
    public void Parse_BadAspects_SayWhy(string gloss, string message) =>
        Assert.Contains(message, Assert.Throws<ClauseFormatException>(() => ClauseFile.Parse($"x\n  {gloss}")).Message);

    [Fact]
    public void Parse_StackedAspects_NestInTheOrderWritten()
    {
        var sing = new Event(new Doing("sing", null), (Pronoun)new ThirdPerson(Number.Singular, Gender.Feminine, new Unregarded()), [], []);
        StateOfAffairs layers = new Repeated(Recurrence.Habitual, new Related(RelativeTense.Perfect, new Viewed(Viewpoint.Progressive, sing)));

        Assert.Equal(layers, ClauseOf(Parsed("sing.PROG.PRF.HAB  subject:3SG.F  hearer:below.close")).StateOfAffairs);
    }

    [Fact]
    public void Realize_UnmarkedPerfectOverAnImperfective_GoesUnsaid() =>
        Assert.All(Languages(AspectKind.None, AspectKind.None), l =>
            Assert.Equal(Glosses(Realized(l, Parsed("live.IPFV  subject:3SG.M  hearer:below.close"))), Glosses(Realized(l, Parsed("live.IPFV.PRF  subject:3SG.M  hearer:below.close")))));

    [Fact]
    public void Realize_UnmarkedPerfectOverAProgressiveAuxiliary_LeavesItPresent() =>
        Assert.All(Languages(AspectKind.None, AspectKind.Be), l =>
            Assert.Equal(Glosses(Realized(l, Parsed("sing.PROG  subject:3SG.M  hearer:below.close"))), Glosses(Realized(l, Parsed("sing.PROG.PRF  subject:3SG.M  hearer:below.close")))));

    public static TheoryData<string, string> Impossible => new()
    {
        { """{ "perfect": "Affix", "fusion": "Isolating" }""", "A perfect can only be an affix" },
        { """{ "progressive": "Affix", "fusion": "Isolating" }""", "A progressive can only be an affix" },
        { """{ "progressive": "Have" }""", "progressive takes one of" },
        { """{ "habitual": "Affix", "fusion": "Isolating" }""", "A habitual can only be an affix" },
        { """{ "inceptive": "Affix", "fusion": "Isolating" }""", "An inceptive can only be an affix" },
        { """{ "cessative": "Sit" }""", "cessative takes one of" },
    };

    [Theory]
    [MemberData(nameof(Impossible))]
    public void Problems_ContradictorySpec_SaysWhy(string json, string problem) =>
        Assert.Contains(problem, Assert.IsType<SpecException>(Record.Exception(() => Generator.Generate(1, SpecFile.Parse(json)))).Message);
}
