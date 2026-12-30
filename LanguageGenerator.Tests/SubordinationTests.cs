using static LanguageGenerator.Tests.Phrases;
using static LanguageGenerator.Tests.Clauses;
using static LanguageGenerator.Tests.Sentences;

namespace LanguageGenerator.Tests;

public class SubordinationTests
{
    private static Sentence Parsed(string text) => Stated(Assert.Single(ClauseFile.Parse(text)).Utterance);

    private static ClauseFormatException Error(string text) => Assert.Throws<ClauseFormatException>(() => ClauseFile.Parse(text));

    //purpose clauses are the first a language deranks, so one that never does so deranks no other kind always
    [Fact]
    public void Generate_BalancedPurposeClauses_LeaveNoOtherClauseAlwaysDeranked()
    {
        var balanced = GeneratedLanguages.Sample.Select(l => l.Subordination.Markers).Where(m => m[Subordinator.Purpose].Balance.Kind == BalanceKind.Balanced).ToList();

        Assert.NotEmpty(balanced);
        Assert.All(balanced, markers => Assert.All(markers.Values, m => Assert.NotEqual(BalanceKind.Deranked, m.Balance.Kind)));
    }

    [Fact]
    public void Parse_LineStartingWithASubordinator_PutsItsClauseUnderTheMainOne()
    {
        var subordinated = Assert.IsType<Subordinated>(Parsed("x\n  cover.IMP  object:ear.PL  hearer:below.close\n  if  hear  subject:2SG  object:song.DEF").Value);

        ForceOf<Directive>(subordinated.Main);
        Assert.Equal(Subordinator.If, subordinated.Clause.Subordinator);
        Assert.Equal("hear", Assert.IsType<Doing>(EventOf(subordinated.Clause).Predicate.Value).Verb);
        Assert.Equal((Pronoun)new SecondPerson(Number.Singular, null), EventOf(subordinated.Clause).Subject.Value);
    }

    [Fact]
    public void Parse_PurposeWithoutASubject_TakesTheMainClauses()
    {
        var subordinated = Assert.IsType<Subordinated>(Parsed("x\n  need  subject:2SG  object:rope.NDF  hearer:below.close\n  purpose  cross  object:river.DEF").Value);

        Assert.IsType<Purpose>(subordinated.Clause.Value);
        Assert.IsType<Shared>(EventOf(subordinated.Clause).Subject.Value);
    }

    [Fact]
    public void Parse_PurposeWithASubject_KeepsIt() =>
        Assert.Equal((Pronoun)new ThirdPerson(Number.Singular, Gender.Masculine, new Unregarded()), EventOf(Assert.IsType<Subordinated>(Parsed("x\n  shout  subject:1SG  hearer:below.close\n  purpose  hear  subject:3SG.M").Value).Clause).Subject.Value);

    [Fact]
    public void Parse_JoinedAndSubordinateLines_NestInTheOrderWritten()
    {
        var subordinated = Assert.IsType<Subordinated>(Parsed("x\n  sit  subject:dog  hearer:below.close\n  and  eat  subject:dog\n  until  sleep  subject:cat").Value);

        Assert.IsType<Coordinated<Sentence>>(subordinated.Main.Value);
        Assert.Equal(Subordinator.Until, subordinated.Clause.Subordinator);
    }

    [Theory]
    [InlineData("x\n  sleep  subject:dog  hearer:below.close\n  if  go.IMP", "can't be a command")]
    [InlineData("x\n  sleep  subject:dog  hearer:below.close\n  when  sleep  subject:cat  addressee:marta", "in the main clause")]
    [InlineData("x\n  sleep  subject:dog  hearer:below.close\n  because  sleep", "needs a subject")]
    [InlineData("x\n  if  sleep  subject:dog  hearer:below.close", "can't come first")]
    [InlineData("x\n  need.PST  subject:2SG  object:rope  hearer:below.close\n  purpose  cross.PST  object:river", "the clause it's under says when")]
    public void Parse_BadSubordinateClauses_SayWhy(string text, string message) => Assert.Contains(message, Error(text).Message);

    [Fact]
    public void Nouns_IncludeTheSubordinateClauses() =>
        Assert.Equal(["dog", "cat"], ClauseVocabulary.Nouns(ClauseFile.Parse("x\n  sleep  subject:dog  hearer:below.close\n  because  eat  subject:cat")).Select(n => n.Noun));

    private static List<Subordination> Draws(Func<LanguageSpec, LanguageSpec> fix)
    {
        var language = GeneratedLanguages.With(fix);
        var rand = new Random(1);
        return [.. Enumerable.Range(0, 3000).Select(_ => Generator.GenerateSubordination(rand, language.MorphologicalProfile, language.WordOrder, language.Phonology))];
    }

    [Fact]
    public void GenerateSubordination_OtherTemporalAndConditionalClauses_BalanceAsWhenDoes()
    {
        var drawn = Draws(s => s);

        Assert.All(drawn, d => Assert.All(new[] { Subordinator.If, Subordinator.Before, Subordinator.After, Subordinator.Until },
            s => Assert.Equal(d.Markers[Subordinator.When].Balance.Kind, d.Markers[s].Balance.Kind)));
    }

    [Fact]
    public void GenerateSubordination_ManyDraws_ShareMarkersOnlyAcrossTheMapsEdges()
    {
        var drawn = Draws(s => s);
        bool Share(Subordination s, Subordinator a, Subordinator b) =>
            s.Markers[a].Marker.Marker.Form.SequenceEqual(s.Markers[b].Marker.Marker.Form) && s.Markers[a].Marker.Position == s.Markers[b].Marker.Position;

        Assert.Contains(drawn, d => Share(d, Subordinator.When, Subordinator.If));
        //'if' and 'before' have no path between them but through 'when' and 'after' and 'because'... and
        //none at all to 'until', so those never share
        Assert.DoesNotContain(drawn, d => Share(d, Subordinator.If, Subordinator.Until));
        //each keeps its own meaning in its gloss
        Assert.All(drawn, d => Assert.All(d.Markers, m => Assert.Equal(Linkage.For(m.Key), Assert.Single(m.Value.Marker switch
        {
            Bound b => b.Affix.Grammemes,
            Free f => f.Particle.Grammemes,
        }))));
    }

    [Fact]
    public void GenerateSubordination_ConditionalAndTemporalClauses_AreNeverMarkedLikeARole()
    {
        var drawn = Draws(s => s);

        Assert.Contains(drawn, d => d.Markers[Subordinator.Purpose].Balance.MarkedAs is not null);
        Assert.All(drawn, d =>
        {
            Assert.Null(d.Markers[Subordinator.If].Balance.MarkedAs);
            Assert.Null(d.Markers[Subordinator.Before].Balance.MarkedAs);
        });
    }

    [Fact]
    public void Realize_DerankedClauseMarkedLikeARole_TakesItsCaseOrAdposition()
    {
        var marked = GeneratedLanguages.Sample.Where(l => l.Subordination.Markers[Subordinator.Purpose].Balance.MarkedAs is not null).ToList();

        Assert.NotEmpty(marked);
        Assert.All(marked, l =>
        {
            var sentence = Syntax.Realize(l, Hearers.Familiar, Under(DogEatsFish, Subordinator.Purpose, DogSleeps, true), "x");
            var sleep = IndexOf(sentence, "sleep");

            Assert.DoesNotContain(sentence.Words, w => w.Word.Morphemes.Any(IsMarker));
            switch (l.RoleMarkers[l.Subordination.Markers[Subordinator.Purpose].Balance.MarkedAs!.Value])
            {
                //a case particle can come before the verb, and the main clause has only core cases
                case { Case: { } c, Adposition: null }:
                    Assert.Contains(c.Gloss, string.Join(" ", sentence.Words.Select(w => w.Gloss)).GlossParts());
                    break;
                case { Adposition: { } a }:
                    Assert.InRange(IndexOf(sentence, a.Lexeme.Root), sleep - 1, sleep + 1);
                    break;
            }
        });
    }

    [Fact]
    public void Generate_IsolatingLanguages_MarkClausesWithWords() =>
        Assert.All(GeneratedLanguages.Sample.Where(l => l.MorphologicalProfile.Fusion == Fusion.Isolating),
            l => Assert.DoesNotContain(l.Subordination.Markers.Values, m => m.Marker.Position == ExponentPosition.Suffix));

    private static bool IsMarker(Morpheme m) => m.Value is Affix { Grammemes: [Linkage] } or Particle { Grammemes: [Linkage] };

    [Fact]
    public void Realize_SubordinateClause_GoesWhereTheLanguagePutsItWithItsMarker()
    {
        Assert.All(GeneratedLanguages.Sample, l =>
        {
            foreach (var subordinator in Enum.GetValues<Subordinator>())
            {
                var marking = l.Subordination.Markers[subordinator];
                var sentence = Syntax.Realize(l, Hearers.Familiar, Under(CatEatsFish, subordinator, DogSleeps, false), "x");
                var (dog, cat, sleep) = (IndexOf(sentence, "dog"), IndexOf(sentence, "cat"), IndexOf(sentence, "sleep"));
                var marker = sentence.Words.ToList().FindIndex(w => w.Word.Morphemes.Any(IsMarker));

                Assert.Equal(marking.BeforeMain, dog < cat);
                //the clauses don't share a subject, so only a clause the language always deranks can be
                //marked like a role in place of its subordinator
                if (marking.Balance is Balance.Deranked { MarkedAs: not null })
                {
                    Assert.Equal(-1, marker);
                    continue;
                }
                Assert.True(marking.Marker.Position switch
                {
                    ExponentPosition.PrecedingParticle => marker < Math.Min(dog, sleep),
                    ExponentPosition.FollowingParticle => marker > Math.Max(dog, sleep),
                    ExponentPosition.Prefix or ExponentPosition.Suffix => marker == sleep,
                    _ => throw new InvalidOperationException($"{marking.Marker.Position} isn't a place for a marker."),
                });
            }
        });
    }

    [Fact]
    public void Realize_DerankedClause_HasABareVerb()
    {
        Assert.All(GeneratedLanguages.Sample.Where(l => l.Subordination.Markers[Subordinator.If].Balance is Balance.Deranked), l =>
        {
            var sentence = Syntax.Realize(l, Hearers.Familiar, Under(CatEatsFish, Subordinator.If, DogSleeps, false), "x");
            var verb = sentence.Words[IndexOf(sentence, "sleep")].Word;

            Assert.All(verb.Morphemes, m => Assert.True(m.Value is Root || IsMarker(m)));
            Assert.Null(verb.Covert);
        });
    }

    [Fact]
    public void Realize_SharedSubject_IsSaidOnlyOnce()
    {

        Assert.All(GeneratedLanguages.Sample, l =>
        {
            var sentence = Syntax.Realize(l, Hearers.Familiar, Under(DogEatsFish, Subordinator.Purpose, DogSleeps, true), "x");

            Assert.Single(sentence.Words, w => w.Word.Root?.Meaning == "dog");
        });
    }

    [Fact]
    public void Realize_BalancedClause_IsAsItWouldBeAlone()
    {
        Assert.All(GeneratedLanguages.Sample.Where(l => l.Subordination.Markers[Subordinator.When] is { Balance.Kind: BalanceKind.Balanced, Marker.Position: not ExponentPosition.Suffix }), l =>
        {
            var sentence = Syntax.Realize(l, Hearers.Familiar, Under(CatEatsFish, Subordinator.When, DogSleeps, false), "x");
            var alone = Syntax.Realize(l, Hearers.Familiar, DogSleeps, "x").Words.Select(w => w.Gloss);

            Assert.Contains(string.Join(" ", alone), string.Join(" ", sentence.Words.Select(w => w.Gloss)));
        });
    }
}
