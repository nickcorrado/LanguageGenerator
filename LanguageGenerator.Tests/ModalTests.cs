using static LanguageGenerator.Tests.Phrases;
using static LanguageGenerator.Tests.Clauses;
using static LanguageGenerator.Tests.Sentences;

namespace LanguageGenerator.Tests;

public class ModalTests
{
    private static Sentence Parsed(string gloss) => Stated(Assert.Single(ClauseFile.Parse($"x\n  {gloss}")).Utterance);

    private static Rendering Realized(Language language, Sentence statement) => Syntax.Realize(language, Hearers.Familiar, statement, "x");

    //where the modal's marker is in a sentence: the modal verb's word, or the word with its affix or particle
    private static int ModalAt(Rendering sentence) => sentence.Words.ToList().FindIndex(w => w.Word.Morphemes.Any(m => m switch
    {
        Root r => r.Meaning is "can" or "may" or "must" or "should" or "might",
        Modifier => false,
        Affix a => a.Grammemes.Any(g => g is Modality),
        Particle p => p.Grammemes.Any(g => g is Modality),
        Reduplicant r => r.Grammemes.Any(g => g is Modality),
    }));

    private static bool IsNegated(Word word) => word.Morphemes.Any(m => m.Value is Affix { Grammemes: var g } && g.Contains(Polarity.Negative));

    private static IReadOnlyList<Modals> Drawn(Language language, int count)
    {
        var rand = new Random(1);
        return [.. Enumerable.Range(0, count).Select(_ => Generator.GenerateModals(rand, language.MorphologicalProfile, language.WordOrder, language.Predication, language.Phonology))];
    }

    [Fact]
    public void Generate_IsolatingLanguages_HaveNoModalAffixes() =>
        Assert.All(GeneratedLanguages.Sample.Where(l => l.MorphologicalProfile.Fusion == Fusion.Isolating),
            l => Assert.DoesNotContain(l.Modals.Markers.Values, m => m.Value is Bound));

    [Fact]
    public void Generate_ModalVerbs_AreGlossedByWhatTheyMeanInEachUse() =>
        Assert.All(GeneratedLanguages.Sample, l =>
        {
            foreach (var (modality, marking) in l.Modals.Markers)
            {
                if (marking.Value is ModalMarking.Verb verb)
                {
                    Assert.Equal(ModalityMap.VerbGloss(modality), verb.Word.Root.Meaning);
                }
            }
        });

    [Fact]
    public void Realize_EveryModalInEveryLanguage_SaysIt()
    {
        var clauses = new Clause[]
        {
            DogEatsFish,
            Declared(new Event(new Done(new Doing("eat", (Argument)new Promoted()), Dog), Fish, [], []), Tense.Past, Viewpoint.Perfective, false),
            Declared(new Event(new Being(new Adjective("big", null), new Plain()), Dog, [], []), Tense.Present, null, false),
            Declared(new Event(new Being(new Oblique(Role.Location, BareNoun("house", Number.Singular), Configuration.At), new Plain()), Dog, [], []), Tense.Present, null, false),
        };
        Assert.All(GeneratedLanguages.Sample, l =>
        {
            foreach (var modality in ModalityMap.Modalities)
            {
                foreach (var clause in clauses)
                {
                    var modal = modality is SituationalModality situational ? WithModal(clause, situational, false) : Judging(clause, (EpistemicModality)modality, false);
                    Assert.True(ModalAt(Realized(l, modal)) >= 0);
                }
            }
        });
    }

    [Fact]
    public void Realize_ModalVerb_GoesBeforeTheVerbInVOAndAfterItInOV()
    {
        var languages = GeneratedLanguages.Sample.Where(l => l.Modals.Markers[SituationalModality.Obligation].Value is ModalMarking.Verb).ToList();
        Assert.NotEmpty(languages);
        Assert.All(languages, l =>
        {
            var sentence = Realized(l, WithModal(DogEatsFish, SituationalModality.Obligation, false));
            var before = ModalAt(sentence) < IndexOf(sentence, l.WordCoiner.Verb("eat").Root);
            Assert.Equal(l.WordOrder.VerbPhraseDirectionality == HeadDirectionality.Initial, before);
        });
    }

    [Fact]
    public void Realize_ModalVerb_TakesTheTenseAndLeavesTheVerbBare()
    {
        var languages = GeneratedLanguages.Sample.Where(l => l.Modals.Markers[SituationalModality.Ability].Value is ModalMarking.Verb).ToList();
        Assert.All(languages, l =>
        {
            var clause = DogEatsFish.At(Tense.Past, null);
            var sentence = Realized(l, WithModal(clause, SituationalModality.Ability, false));
            var plain = Realized(l, clause);
            var eat = l.WordCoiner.Verb("eat").Root;

            Assert.Equal([eat], sentence.Words[IndexOf(sentence, eat)].Word.Morphemes.Select(m => m.Value as Root));
            //the modal verb says what the plain verb said, though its conjugation may say it otherwise, as can\PST beside eat-PST
            Assert.Equal(plain.Words.Count, sentence.Words.Count - 1);
            Assert.Equal(plain.Words[IndexOf(plain, eat)].Gloss.Replace("eat", "can").GlossParts().Order().Distinct(), sentence.Words[ModalAt(sentence)].Gloss.GlossParts().Order().Distinct());
        });
    }

    [Fact]
    public void Realize_ModalAffix_GoesNextToTheRootOutsideThePassive()
    {
        var languages = GeneratedLanguages.Sample.Where(l => l.Modals.Markers[SituationalModality.Ability].Value is Bound && l.Passive is { Exponent.Value: Bound }).ToList();
        Assert.NotEmpty(languages);
        Assert.All(languages, l =>
        {
            var sentence = Realized(l, WithModal(Declared(new Event(new Done(new Doing("eat", (Argument)new Promoted()), null), Fish, [], []), Tense.Past, Viewpoint.Perfective, false), SituationalModality.Ability, false));
            var morphemes = sentence.Words[ModalAt(sentence)].Word.Morphemes.Select(m => m.Value).ToList();
            var root = morphemes.FindIndex(m => m is Root);
            var prefix = ((Bound)l.Modals.Markers[SituationalModality.Ability].Value!).Side == Side.Before;
            var passivePrefix = l.Passive!.Exponent.Side == Side.Before;

            var modal = morphemes.FindIndex(m => m is Affix { Grammemes: [Modality] });
            Assert.Equal(prefix ? root - (passivePrefix ? 2 : 1) : root + (passivePrefix ? 1 : 2), modal);
        });
    }

    [Fact]
    public void Realize_NegatedModalVerb_NegatesTheModalAndNotTheVerb()
    {
        var languages = GeneratedLanguages.Sample.Where(l => l.Modals.Markers[SituationalModality.Ability].Value is ModalMarking.Verb
            && l.Negation.Strategy is NegationStrategy.Prefix or NegationStrategy.Suffix).ToList();
        Assert.NotEmpty(languages);
        Assert.All(languages, l =>
        {
            var eat = l.WordCoiner.Verb("eat").Root;
            var cannot = Realized(l, WithModal(DogEatsFish, SituationalModality.Ability, true));
            var mustNot = Realized(l, WithModal(DogEatsFish.Not(), SituationalModality.Ability, false));

            Assert.True(IsNegated(cannot.Words[ModalAt(cannot)].Word));
            Assert.False(IsNegated(cannot.Words[IndexOf(cannot, eat)].Word));
            Assert.False(IsNegated(mustNot.Words[ModalAt(mustNot)].Word));
            Assert.True(IsNegated(mustNot.Words[IndexOf(mustNot, eat)].Word));
        });
    }

    [Fact]
    public void Realize_CopulaWithAModal_IsNeverDropped()
    {
        var languages = GeneratedLanguages.Sample.Where(l => l.Predication is { ZeroCopula: true, Adjectives: PredicativeAdjectives.Nonverbal }).ToList();
        Assert.NotEmpty(languages);
        Assert.All(languages, l =>
        {
            var big = Declared(new Event(new Being(new Adjective("big", null), new Plain()), Dog, [], []), Tense.Present, null, false);
            var sentence = Realized(l, WithModal(big, SituationalModality.Obligation, false));

            Assert.True(IndexOf(sentence, l.Predication.Copula.Root) >= 0);
        });
    }

    [Fact]
    public void Realize_ModalClauseUnderASuffix_PutsTheSuffixOnTheModalVerb()
    {
        var spec = LanguageSpec.Free.Fix(Settings.ModalOf(SituationalModality.Ability), ModalKind.Verb)
            .Fix(Settings.SubordinatorOf(Subordinator.If), ExponentPosition.Suffix).Fix(Settings.TemporalBalance, BalanceKind.Balanced);

        Assert.All(Enumerable.Range(0, 5).Select(seed => Generator.Generate(seed, spec)), l =>
        {
            var main = Declared(new Event(new Doing("sleep", null), BareNoun("cat", Number.Singular), [], []), Tense.Present, null, false);
            var sentence = Realized(l, Under(main, Subordinator.If, WithModal(DogEatsFish, SituationalModality.Ability, false), false));
            var marker = l.Subordination.Markers[Subordinator.If].Marker.Marker;

            Assert.Contains(marker, sentence.Words[ModalAt(sentence)].Word.Morphemes);
        });
    }

    [Theory]
    [InlineData("swim.ABIL.NEG  subject:2SG  hearer:below.close", true, false)]
    [InlineData("sing.NEG.OBLIG  subject:2SG  hearer:below.close", false, true)]
    [InlineData("find.OBLIG  subject:2SG  object:key.DEF  hearer:below.close", false, false)]
    [InlineData("follow.NEG.ADVS  subject:2SG  object:3PL  hearer:below.close", false, true)]
    public void Parse_Modal_NegatesWhatTheNegationFollows(string gloss, bool modalNegative, bool verbNegative)
    {
        var layers = PropositionOf(Parsed(gloss)).StateOfAffairs;
        var modalized = Assert.IsType<Modalized>((layers.Value is Negated negated ? negated.StateOfAffairs : layers).Value);

        Assert.Equal(modalNegative, layers.Value is Negated);
        Assert.Equal(verbNegative, modalized.StateOfAffairs.Value is Negated);
    }

    [Fact]
    public void Parse_ModalWithBe_IsAModalCopularClause()
    {
        var statement = Parsed("be.OBLIG  subject:2SG  adjective:careful  hearer:below.close");

        Assert.Equal(SituationalModality.Obligation, Assert.IsType<Modalized>(PropositionOf(statement).StateOfAffairs.Value).Modality);
        PredicateOf<Being>(statement);
    }

    [Fact]
    public void Parse_ModalPassiveWithAnAddressee_KeepsTheAddresseeOutside()
    {
        var addressed = Addressed(Line("carry.PASS.PERM  subject:box.DEF  addressee:marta  hearer:below.close"));

        Assert.IsType<Modalized>(PropositionOf(SentenceOf(addressed)).StateOfAffairs.Value);
        PredicateOf<Done>(SentenceOf(addressed));
    }

    [Theory]
    [InlineData("go.IMP.ABIL  hearer:below.close", "A command can't take ABIL")]
    [InlineData("be.OBLIG  subject:marta  adjective:tall.CMPR  standard:man.PL  hearer:below.close", "A comparison can't take OBLIG")]
    [InlineData("go.DUB.ABIL  subject:2SG  hearer:below.close", "ABIL goes before DUB")]
    [InlineData("go.DUB.PRSM  subject:2SG  hearer:below.close", "more than one epistemic modal")]
    [InlineData("go.NEG.DUB.NEG.NEG  subject:2SG  hearer:below.close", "denied once")]
    public void Parse_BadModals_SayWhy(string gloss, string message) =>
        Assert.Contains(message, Assert.Throws<ClauseFormatException>(() => ClauseFile.Parse($"x\n  {gloss}")).Message);

    [Fact]
    public void Parse_StackedModals_NestInTheOrderWritten()
    {
        var swim = new Event(new Doing("swim", null), (Pronoun)new SecondPerson(Number.Singular, null), [], []);
        StateOfAffairs layers = new Negated(new Modalized(SituationalModality.Obligation, new Negated(new Modalized(SituationalModality.Ability, swim))));

        Assert.Equal(layers, ClauseOf(Parsed("swim.ABIL.NEG.OBLIG.NEG  subject:2SG  hearer:below.close")).StateOfAffairs);
    }

    [Fact]
    public void Parse_EpistemicOverASituationalModal_JudgesIt()
    {
        var leave = new Event(new Doing("leave", null), (Pronoun)new ThirdPerson(Number.Singular, Gender.Masculine, new Unregarded()), [], []);
        var judged = new Judged(EpistemicModality.Dubitative, new Proposition(new Modalized(SituationalModality.Obligation, leave), Tense.Present));

        Assert.Equal<Clause>(new Declarative(judged), ClauseOf(Parsed("leave.OBLIG.DUB  subject:3SG.M  hearer:below.close")));
    }

    //whether a word says a modal: as a modal verb glossed by what it means here, or an affix or particle glossed by it
    private static bool Says(Word word, Modality modality) => word.Morphemes.Any(m => m switch
    {
        Root r => r.Meaning == ModalityMap.VerbGloss(modality),
        Modifier => false,
        Affix a => a.Grammemes.Contains(modality),
        Particle p => p.Grammemes.Contains(modality),
        Reduplicant r => r.Grammemes.Contains(modality),
    });

    [Fact]
    public void Realize_EpistemicOverASituationalModal_SaysBoth() =>
        Assert.All(GeneratedLanguages.Sample, l =>
        {
            var said = Realized(l, Parsed("eat.OBLIG.DUB  subject:3SG.M  object:fish  hearer:below.close"));
            Assert.Contains(said.Words, w => Says(w.Word, SituationalModality.Obligation));
            Assert.Contains(said.Words, w => Says(w.Word, EpistemicModality.Dubitative));
        });

    //the glosses of the word with the verb's root, in order
    private static IReadOnlyList<string> VerbGlosses(Rendering sentence, Language language, string verb) =>
        sentence.Words.First(w => w.Word.Realizes(language.WordCoiner.Verb(verb).Root)).Word.Gloss.Split('-');

    [Fact]
    public void Realize_NegationUnderAModalAffix_GoesInsideIt()
    {
        var languages = GeneratedLanguages.Sample.Where(l => l.Modals.Markers[SituationalModality.Obligation].Value is Bound { Side: var side }
            && l.Negation.Markers is [{ Value: Bound { Side: var negated } }] && negated == side).ToList();
        Assert.NotEmpty(languages);
        Assert.All(languages, l =>
        {
            var mustNot = VerbGlosses(Realized(l, Parsed("eat.NEG.OBLIG  subject:2SG  hearer:below.close")), l, "eat");
            var needNot = VerbGlosses(Realized(l, Parsed("eat.OBLIG.NEG  subject:2SG  hearer:below.close")), l, "eat");
            int Nearer(IReadOnlyList<string> glosses) => glosses.ToList().IndexOf("NEG") - glosses.ToList().IndexOf("OBLIG");
            //suffixes say a stack left to right, and prefixes right to left
            Assert.True(Nearer(mustNot) * Nearer(needNot) < 0);
        });
    }

    //a few languages marking an epistemic modal as this says, each generated for the test
    private static IEnumerable<Language> Epistemic(Modality modality, ModalKind kind, Func<LanguageSpec, LanguageSpec> more) =>
        Enumerable.Range(0, 4).Select(seed => Generator.Generate(seed, more(LanguageSpec.Free.Fix(Settings.ModalOf(modality), kind))));

    [Theory]
    [InlineData("Dubitative", false)]
    [InlineData("Presumptive", false)]
    [InlineData("Dubitative", true)]
    public void Realize_EpistemicModalVerb_IsImpersonalAndLeavesTheClauseItsTense(string modality, bool negative) =>
        Assert.All(Epistemic(ClauseFile.ValuesOf<Modality>().Single(m => m.Name == modality), ModalKind.Verb,
            //a complementizer that's a suffix would go on the verb whose gloss is compared
            s => s.Fix(Settings.PropositionBalance, BalanceKind.Balanced)
                .Fix(Settings.PropositionComplementizer, ComplementizerPosition.None, ComplementizerPosition.Initial, ComplementizerPosition.Final)
                .Fix(Settings.Negation, NegationStrategy.Prefix, NegationStrategy.Suffix)), l =>
        {
            var epistemic = ClauseFile.ValuesOf<Modality>().Single(m => m.Name == modality);
            var clause = DogEatsFish.At(Tense.Past, null);
            var sentence = Realized(l, Judging(clause, (EpistemicModality)epistemic, negative));
            var plain = Realized(l, clause);
            var eat = l.WordCoiner.Verb("eat").Root;
            var modal = sentence.Words[ModalAt(sentence)];

            //what's judged keeps its own tense and agreement, and the judgment is the speaker's now, about 'it'
            Assert.Equal(plain.Words[IndexOf(plain, eat)].Gloss, sentence.Words[IndexOf(sentence, eat)].Gloss);
            Assert.Equal(ModalityMap.VerbGloss(epistemic), modal.Word.Root!.Meaning);
            Assert.DoesNotContain(Tense.Past.Gloss, modal.Gloss);
            Assert.Equal(negative, IsNegated(modal.Word));
        });

    [Theory]
    [InlineData(ModalKind.Affix)]
    [InlineData(ModalKind.Particle)]
    public void Realize_EpistemicAffixOrParticle_LeavesTheVerbItsTense(ModalKind kind) =>
        Assert.All(Epistemic(EpistemicModality.Presumptive, kind, s => kind == ModalKind.Affix ? s.Inflecting() : s), l =>
        {
            var clause = DogEatsFish.At(Tense.Past, RelativeTense.Perfect);
            var sentence = Realized(l, Judging(clause, EpistemicModality.Presumptive, false));
            var plain = Realized(l, clause);
            var eat = l.WordCoiner.Verb("eat").Root;

            Assert.Equal(plain.Words[IndexOf(plain, eat)].Gloss,
                sentence.Words[IndexOf(sentence, eat)].Gloss.Replace($"-{EpistemicModality.Presumptive.Gloss}", "").Replace($"{EpistemicModality.Presumptive.Gloss}-", ""));
            Assert.Equal(kind == ModalKind.Particle ? plain.Words.Count + 1 : plain.Words.Count, sentence.Words.Count);
        });

    [Theory]
    [InlineData("leave.PRF.PRSM  subject:3SG.M  hearer:below.close", "Presumptive", "Perfect")]
    [InlineData("wait.PROG.DUB  subject:3PL  object:1PL  hearer:below.close", "Dubitative", "Progressive")]
    public void Parse_EpistemicModal_JudgesThePerfectOrProgressive(string gloss, string modality, string aspect)
    {
        var statement = Parsed(gloss);

        Assert.Equal(modality, JudgmentOf(statement)?.Name);
        Assert.Equal(aspect, AspectOf(statement)?.Name);
    }
}
