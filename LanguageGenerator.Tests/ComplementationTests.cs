using static LanguageGenerator.Tests.Phrases;
using static LanguageGenerator.Tests.Clauses;
using static LanguageGenerator.Tests.Sentences;

namespace LanguageGenerator.Tests;

//complement clauses and quotations: how they're written, how languages draw their marking, and
//how a clause says them
public class ComplementationTests
{
    private static Sentence Parsed(string text) => Stated(Assert.Single(ClauseFile.Parse(text)).Utterance);

    private static ClauseFormatException Error(string text) => Assert.Throws<ClauseFormatException>(() => ClauseFile.Parse(text));

    private static T ObjectOf<T>(Sentence statement) => Assert.IsType<T>(PredicateOf<Doing>(statement).Object.GetValueOrDefault().Value);

    [Fact]
    public void Parse_ThatInBrackets_IsAPropositionWithItsOwnSubject()
    {
        var complement = ObjectOf<Complement>(Parsed("x\n  tell.PST  subject:1SG  recipient:2SG  object:[that  be.PST  subject:2SG  adjective:late]  hearer:below.close"));

        Assert.Equal(ComplementKind.Proposition, complement.Kind);
        Assert.IsType<Being>(EventOf(complement).Predicate.Value);
        Assert.Equal(Tense.Past, Assert.IsType<Said>(complement.Value).Propositional.Proposition.Tense);
        Assert.Equal((Pronoun)new SecondPerson(Number.Singular, null), EventOf(complement).Subject.Value);
    }

    [Fact]
    public void Parse_ToWithoutASubject_IsAnEventSharingTheMainClauses()
    {
        var complement = ObjectOf<Complement>(Parsed("x\n  want  subject:3PL  object:[to  go  goal:home]  hearer:below.close"));

        Assert.Equal(ComplementKind.Event, complement.Kind);
        Assert.IsType<Shared>(EventOf(complement).Subject.Value);
    }

    [Fact]
    public void Parse_ToInACommand_SharesYou()
    {
        var command = Parsed("x\n  try.IMP  subject:2PL  object:[to  sleep]  hearer:below.close");
        ForceOf<Directive>(command);
        var complement = Assert.IsType<Complement>(PredicateOf<Doing>(command).Object.GetValueOrDefault().Value);

        Assert.IsType<Shared>(EventOf(complement).Subject.Value);
    }

    [Fact]
    public void Parse_Quote_KeepsWhatWasSaidAsItWas()
    {
        var quotation = ObjectOf<Quotation>(Parsed("x\n  say  subject:3SG.F  quote:[go.IMP  goal:inn.DEF  addressee:marta  hearer:below.close]  hearer:below.close"));

        var addressed = Addressed(quotation.Utterance);
        ForceOf<Directive>(SentenceOf(addressed));
    }

    [Fact]
    public void Parse_ClauseInsideAClauseInsideAClause_Nests()
    {
        var outer = ObjectOf<Complement>(Parsed("x\n  say  subject:3SG.F  object:[that  know  subject:1SG  object:[that  come.PST  subject:(man.DEF old(aged))]]  hearer:below.close"));
        var inner = Assert.IsType<Complement>(Assert.IsType<Doing>(EventOf(outer).Predicate.Value).Object.GetValueOrDefault().Value);

        Assert.Equal("come", Assert.IsType<Doing>(EventOf(inner).Predicate.Value).Verb);
    }

    [Fact]
    public void Parse_QuestionAboutAClause_AsksTheMainOne()
    {
        var question = Parsed("x\n  tell.PST  subject:who  recipient:2SG  object:[that  come.PST  subject:1SG]  hearer:below.close");

        ForceOf<Interrogative>(question);
        Assert.IsType<Complement>(PredicateOf<Doing>(question).Object.GetValueOrDefault().Value);
    }

    [Theory]
    [InlineData("x\n  say  subject:1SG  object:[sleep  subject:dog]  hearer:below.close", "starts with that")]
    [InlineData("x\n  want  subject:1SG  object:[to  sleep.PST]  hearer:below.close", "can't take PST")]
    [InlineData("x\n  want  subject:1SG  object:[to  sleep.DUB]  hearer:below.close", "can't take an epistemic modal")]
    [InlineData("x\n  say  subject:1SG  object:[that  go.IMP]  hearer:below.close", "can't be a command")]
    [InlineData("x\n  see.PST  subject:1SG  object:[that  sleep.Q  subject:dog]  hearer:below.close", "A question inside another clause")]
    [InlineData("x\n  say  subject:1SG  object:[that  sleep  subject:dog  addressee:marta]  hearer:below.close", "Say who's addressed")]
    [InlineData("x\n  say  subject:1SG  object:[that  sleep]  hearer:below.close", "needs a subject")]
    [InlineData("x\n  sleep  subject:1SG  location:[that  sleep  subject:dog]  hearer:below.close", "Only object: and quote:")]
    [InlineData("x\n  say  subject:1SG  quote:dog  hearer:below.close", "word for word")]
    [InlineData("x\n  tell  subject:1SG  object:dog  quote:[sleep  subject:dog  hearer:below.close]  hearer:below.close", "more than one object")]
    [InlineData("x\n  be  subject:1SG  object:[that  sleep  subject:dog]  hearer:below.close", "be has no object")]
    [InlineData("x\n  say  subject:1SG  object:[that  sleep  subject:dog  hearer:below.close", "isn't closed")]
    [InlineData("x\n  say  subject:1SG  object:(dog]  hearer:below.close", "should close")]
    [InlineData("x\n  sleep  subject:(dog [that])  hearer:below.close", "Only object: and quote:")]
    public void Parse_BadClausesInBrackets_SayWhy(string text, string message) => Assert.Contains(message, Error(text).Message);

    [Fact]
    public void Nouns_IncludeTheClausesInside() =>
        Assert.Equal(["woman", "dog", "cat"], ClauseVocabulary.Nouns(ClauseFile.Parse("x\n  say  subject:woman.DEF  object:[that  see.PST  subject:dog  object:cat]  hearer:below.close")).Select(n => n.Noun));

    private static List<Complementation> Draws(Func<LanguageSpec, LanguageSpec> fix)
    {
        var language = GeneratedLanguages.With(fix);
        var rand = new Random(1);
        return [.. Enumerable.Range(0, 4000).Select(_ => Generator.GenerateComplementation(rand, language.MorphologicalProfile, language.WordOrder, language.Phonology))];
    }

    [Fact]
    public void GenerateComplementation_DesiderativeMarker_SaysVolition()
    {
        Assert.All(Draws(s => s.Inflecting()), c => Assert.True(c.Desiderative?.Value is null or Bound { Affix.Grammemes: [Volition] } or Free { Particle.Grammemes: [Volition] }));
    }

    [Fact]
    public void GenerateComplementation_ManyDraws_MarkQuotationsWithTheComplementizerOnlyWhereThereIsOne() =>
        Assert.All(Draws(s => s), c => Assert.False(c.QuotativeKind == QuotativeKind.Complementizer && c.Proposition.Position == ComplementizerPosition.None));

    [Fact]
    public void GenerateComplementation_IsolatingLanguage_UsesNoAffixes() =>
        Assert.All(Draws(s => s.Fix(Settings.Fusion, Fusion.Isolating)), c =>
        {
            Assert.NotEqual(ComplementizerPosition.Suffix, c.Proposition.Position);
            Assert.NotEqual(ComplementizerPosition.Suffix, c.Event.Position);
            Assert.NotEqual(DesiderativeKind.Affix, c.DesiderativeKind);
        });

    private static readonly Clause DogSlept = DogSleeps.At(Tense.Past, null);

    private static Clause Says(Argument said) => Declared(new Event(new Doing("say", said), BareNoun("woman", Number.Singular), [], []), Tense.Past, Viewpoint.Perfective, false);

    private static Clause Wants(Argument wanter, Clause wanted, bool shares) =>
        Declared(new Event(new Doing("want", Complementing(ComplementKind.Event, wanted, shares)), wanter, [], []), Tense.Present, null, false);

    [Fact]
    public void Realize_PropositionWithItsComplementizerFirst_PutsItBetweenTheClauses()
    {
        var language = GeneratedLanguages.With(s => s.Fix(Settings.PropositionComplementizer, ComplementizerPosition.Initial)
            .Fix(Settings.PropositionBalance, BalanceKind.Balanced).Fix(Settings.ComplementsLast, true));
        var sentence = Syntax.Realize(language, Hearers.Familiar, Says(Complementing(ComplementKind.Proposition, DogSlept, false)), "x");
        var complementizer = sentence.Words.ToList().FindIndex(w => w.Gloss == "COMP");

        Assert.True(IndexOf(sentence, "say") < complementizer);
        Assert.True(complementizer < IndexOf(sentence, "dog"));
        Assert.True(complementizer < IndexOf(sentence, "sleep"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Realize_PropositionInAnOVLanguage_GoesLastOrWhereTheObjectGoes(bool last)
    {
        var language = GeneratedLanguages.With(s => s.ObjectFirst(true).Fix(Settings.PropositionBalance, BalanceKind.Balanced).Fix(Settings.ComplementsLast, last));
        var sentence = Syntax.Realize(language, Hearers.Familiar, Says(Complementing(ComplementKind.Proposition, DogSlept, false)), "x");

        Assert.Equal(last, IndexOf(sentence, "sleep") > IndexOf(sentence, "say"));
    }

    [Fact]
    public void Realize_BalancedEvent_KeepsItsVerbsOrdinaryForm()
    {
        var language = GeneratedLanguages.With(s => s.Fix(Settings.EventBalance, BalanceKind.Balanced).Fix(Settings.Desiderative, DesiderativeKind.Verb)
            .Fix(Settings.EventComplementizer, ComplementizerPosition.None).Fix(Settings.ComplementsLast, true));
        var it = (Pronoun)new ThirdPerson(Number.Singular, null, new Unregarded());
        var alone = Syntax.Realize(language, Hearers.Familiar, CatEatsFish.WithEvent(e => e with { Subject = it }), "x");
        var wanted = Syntax.Realize(language, Hearers.Familiar, Wants(BareNoun("cat", Number.Singular), CatEatsFish, true), "x");

        Assert.Equal(alone.Words[IndexOf(alone, "eat")].Gloss, wanted.Words[IndexOf(wanted, "eat")].Gloss);
    }

    [Fact]
    public void Realize_DerankedEventSharingTheSubject_LeavesItUnsaid()
    {
        var language = GeneratedLanguages.With(s => s.Fix(Settings.EventBalance, BalanceKind.Deranked).Fix(Settings.Desiderative, DesiderativeKind.Verb));
        var sentence = Syntax.Realize(language, Hearers.Familiar, Wants(BareNoun("cat", Number.Singular), CatEatsFish, true), "x");

        Assert.Single(sentence.Words, w => w.Word.Root?.Meaning == "cat");
        Assert.True(IndexOf(sentence, "want") >= 0);
    }

    [Theory]
    [InlineData(DesiderativeKind.Affix)]
    [InlineData(DesiderativeKind.Particle)]
    public void Realize_WantAsAMarker_GoesOnTheVerbOfWhatsWanted(DesiderativeKind kind)
    {
        var language = GeneratedLanguages.With(s => s.Inflecting().Fix(Settings.Desiderative, kind));
        var sentence = Syntax.Realize(language, Hearers.Familiar, Wants(BareNoun("cat", Number.Singular), CatEatsFish, true), "x");

        Assert.Equal(-1, IndexOf(sentence, "want"));
        Assert.Single(sentence.Words, w => w.Word.Root?.Meaning == "cat");
        if (kind == DesiderativeKind.Affix)
        {
            Assert.Contains("DESID", sentence.Words[IndexOf(sentence, "eat")].Gloss);
        }
        else
        {
            Assert.Contains(sentence.Words, w => w.Gloss == "DESID");
        }
    }

    [Theory]
    [InlineData("want.OBLIG  subject:cat  object:[to  eat  object:fish]  hearer:below.close", "OBLIG")]
    [InlineData("want  subject:cat  object:[to  eat.ABIL  object:fish]  hearer:below.close", "ABIL")]
    public void Realize_WantWithAModal_StillGoesOnTheVerb(string gloss, string modal)
    {
        var language = GeneratedLanguages.With(s => s.Inflecting().Fix(Settings.Desiderative, DesiderativeKind.Affix));
        var sentence = Syntax.Realize(language, Hearers.Familiar, Stated(Line(gloss)), "x");

        //on the modal's own verb where it's one, as it's outside it
        Assert.Equal(-1, IndexOf(sentence, "want"));
        Assert.Contains(sentence.Words, w => w.Gloss.Contains("DESID"));
        Assert.Contains(sentence.Words, w => w.Gloss.Contains(modal) || w.Word.Root?.Meaning == ModalityMap.VerbGloss(ClauseFile.ValuesOf<SituationalModality>().Single(m => m.Gloss == modal)));
    }

    [Fact]
    public void Realize_WantingSomeoneElseToDoIt_NeedsTheVerb()
    {
        var language = GeneratedLanguages.With(s => s.Inflecting().Fix(Settings.Desiderative, DesiderativeKind.Affix));
        var sentence = Syntax.Realize(language, Hearers.Familiar, Wants(BareNoun("dog", Number.Singular), CatEatsFish, false), "x");

        Assert.True(IndexOf(sentence, "want") >= 0);
        Assert.DoesNotContain(sentence.Words, w => w.Gloss.Contains("DESID"));
    }

    [Fact]
    public void Realize_UnmarkedQuotationLast_IsSaidAsItWouldBeAlone()
    {
        var language = GeneratedLanguages.With(s => s.Fix(Settings.Quotative, QuotativeKind.None).Fix(Settings.ComplementsLast, true));
        var command = Told(new Event(new Doing("walk", null), (Pronoun)new SecondPerson(Number.Singular, null), [new(Role.Goal, BareNoun("house", Number.Singular), Configuration.At)], []), false);
        var alone = Syntax.Realize(language, Hearers.Familiar, command, "x").Words.Select(w => w.Gloss);
        var quoted = Syntax.Realize(language, Hearers.Familiar, Says(new Quotation(new Message((Sentence)command, Hearers.Familiar))), "x").Words.Select(w => w.Gloss);

        Assert.Equal(alone, quoted.TakeLast(alone.Count()));
    }

    [Theory]
    [InlineData(QuotativeKind.Word)]
    [InlineData(QuotativeKind.Complementizer)]
    public void Realize_MarkedQuotation_TakesTheQuotative(QuotativeKind kind)
    {
        var language = GeneratedLanguages.With(s => s.Fix(Settings.Quotative, kind).Fix(Settings.PropositionComplementizer, ComplementizerPosition.Initial, ComplementizerPosition.Final));
        var sentence = Syntax.Realize(language, Hearers.Familiar, Says(new Quotation(new Message((Sentence)DogSlept, Hearers.Familiar))), "x");
        var quotative = Assert.Single(sentence.Words, w => w.Gloss == "QUOT");

        if (kind == QuotativeKind.Complementizer)
        {
            Assert.Equal(language.Complementation.Proposition.Marker?.Marker.Form, quotative.Word.Morphemes[0].Form);
        }
    }

    [Fact]
    public void Generate_ComplementationSettingsFixed_HaveThem()
    {
        var spec = SpecFile.Parse("""
            {
              "proposition-complementizer": "Final",
              "event-complementizer": "Suffix",
              "proposition-balance": "Either",
              "event-balance": "Balanced",
              "quotative": "Complementizer",
              "complements-last": false,
              "desiderative": "Particle"
            }
            """);

        Assert.All(Enumerable.Range(0, 10).Select(seed => Generator.Generate(seed, spec)), l =>
        {
            var c = l.Complementation;
            Assert.True(c.Proposition is { Position: ComplementizerPosition.Final, Balance.Kind: BalanceKind.Either });
            Assert.True(c.Event is { Position: ComplementizerPosition.Suffix, Balance.Kind: BalanceKind.Balanced });
            Assert.Equal(QuotativeKind.Complementizer, c.QuotativeKind);
            Assert.False(c.Last);
            Assert.IsType<Free>(c.Desiderative?.Value);
            Assert.NotEqual(Fusion.Isolating, l.MorphologicalProfile.Fusion);
            RelatedStageTests.AssertKeepsTheRules(l);
        });
    }

    [Fact]
    public void Generate_RareComplementizerInAVerbObjectLanguage_IsWrittenIn()
    {
        var spec = LanguageSpec.Free.ObjectFirst(false).Inflecting().Fix(Settings.PropositionComplementizer, ComplementizerPosition.Suffix);

        Assert.All(Enumerable.Range(0, 5).Select(seed => Generator.Generate(seed, spec)), l =>
            Assert.Equal(ComplementizerPosition.Suffix, l.Complementation.Proposition.Position));
    }

    [Fact]
    public void Write_QuotativeComplementizerWhereThereIsNone_SaysOneWithTheEventsForm()
    {
        var drawn = Draws(s => s).First(c => c.Proposition.Position == ComplementizerPosition.None && c.Event.Marker is not null);
        var written = Settings.Quotative.Write(drawn, [QuotativeKind.Complementizer]);

        Assert.Equal(ComplementizerPosition.Initial, written.Proposition.Position);
        Assert.Equal(drawn.Event.Marker?.Marker.Form, written.Proposition.Marker?.Marker.Form);
    }

    [Fact]
    public void Write_ComplementizerWithNoFormToReuse_PassesTheDrawOver()
    {
        var drawn = Draws(s => s).First(c => c.Proposition.Marker is null && c.Event.Marker is null && c.Quotative is not { Value: Free });

        Assert.Throws<NoFormException>(() => Settings.PropositionComplementizer.Write(drawn, [ComplementizerPosition.Initial]));
    }

    public static TheoryData<string, string> Impossible => new()
    {
        { """{ "proposition-complementizer": "Suffix", "fusion": "Isolating" }""", "proposition-complementizer can only be a suffix" },
        { """{ "event-complementizer": "Suffix", "fusion": "Isolating" }""", "event-complementizer can only be a suffix" },
        { """{ "desiderative": "Affix", "fusion": "Isolating" }""", "'Want' can only be an affix" },
        { """{ "quotative": "Complementizer", "proposition-complementizer": "None" }""", "can't be None" },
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
