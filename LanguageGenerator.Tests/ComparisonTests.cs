using static LanguageGenerator.Tests.Phrases;
using static LanguageGenerator.Tests.Clauses;
using static LanguageGenerator.Tests.Sentences;

namespace LanguageGenerator.Tests;

public class ComparisonTests
{
    private static readonly NounPhrase Cats = BareNoun("cat", Number.Plural);

    //'the dog is bigger than the cats', in only the basic meanings, since coining new ones would add
    //to the shared sample's lexicons
    private static Rendering Bigger(Language l) => Syntax.Realize(l, Hearers.Familiar, Comparing(DogIsBig, Cats), "x");

    private static Sentence Parsed(string gloss) => Stated(Assert.Single(ClauseFile.Parse($"x\n  {gloss}")).Utterance);

    [Fact]
    public void Generate_Particles_GoOnTheirAdpositionsSide() =>
        Assert.All(GeneratedLanguages.Sample.Where(l => l.Comparison.Value is ParticleComparison), l =>
            Assert.Equal(l.WordOrder.AdpositionalPhraseDirectionality == HeadDirectionality.Initial, ((ParticleComparison)l.Comparison.Value!).BeforeStandard));

    [Fact]
    public void Parse_Standard_MakesAComparative()
    {
        var men = new NounPhrase(new Noun("man", Number.Plural, [], null, null, null, Definiteness.Definite, null), null, new Unregarded());

        Assert.Equal(new Adjective("tall", new Comparative((Argument)men, null)), PredicateOf<Being>(Parsed("be  subject:marta  adjective:tall.CMPR  standard:man.PL.DEF  hearer:below.close")).Attribute.Value);
    }

    [Fact]
    public void Parse_StandardWithAnAddressee_IsAnAddressedComparative()
    {
        var addressed = Addressed(Line("be  subject:2SG  adjective:tall.CMPR  standard:1SG  addressee:marta  hearer:below.close"));

        Assert.Equal(new Adjective("tall", new Comparative((Argument)(Pronoun)new FirstPerson(Number.Singular, null, null), null)), PredicateOf<Being>(SentenceOf(addressed)).Attribute.Value);
    }

    [Theory]
    [InlineData("see  subject:dog  standard:cat  hearer:below.close", "compares a comparative adjective: or manner:")]
    [InlineData("walk  subject:dog  manner:slow  standard:cat  hearer:below.close", "compares a comparative adjective: or manner:")]
    [InlineData("walk  subject:dog  manner:slow.CMPR  manner:quiet.CMPR  standard:cat  hearer:below.close", "goes with one comparative")]
    [InlineData("be  subject:dog  adjective:(and big.CMPR old.CMPR)  standard:cat  hearer:below.close", "can't share a standard: yet")]
    [InlineData("walk  subject:(dog big  standard:cat)  hearer:below.close", "compares its comparative adjective")]
    [InlineData("walk  subject:(dog big.CMPR old.CMPR  standard:cat)  hearer:below.close", "goes with one comparative")]
    [InlineData("walk  subject:(dog big.CMPR  standard:cat  standard:fish)  hearer:below.close", "more than one standard")]
    [InlineData("walk  subject:(dog big.CMPR  standard:what)  hearer:below.close", "can't ask about its standard yet")]
    [InlineData("be  subject:dog  noun:fool  standard:cat  hearer:below.close", "compares an adjective:")]
    [InlineData("be  subject:dog  location:house  standard:cat  hearer:below.close", "compares an adjective:")]
    [InlineData("be.NEG  subject:dog  adjective:big.CMPR  standard:cat  hearer:below.close", "can't be negated yet")]
    [InlineData("be.IMP  adjective:big.CMPR  standard:cat  hearer:below.close", "A command can't compare yet")]
    public void Parse_BadStandards_SayWhy(string gloss, string message) =>
        Assert.Contains(message, Assert.Throws<ClauseFormatException>(() => ClauseFile.Parse($"x\n  {gloss}")).Message);

    [Fact]
    public void Realize_Comparative_SaysTheDogTheCatsAndWhatTheyCompareIn()
    {
        Assert.All(GeneratedLanguages.Sample, l =>
        {
            var sentence = Bigger(l);

            Assert.All(new[] { "dog", "cat", "big" }, meaning => Assert.True(IndexOf(sentence, meaning) >= 0, meaning));
        });
    }

    [Fact]
    public void Realize_LocationalComparison_MarksTheStandardLikeItsPlace()
    {
        Assert.All(GeneratedLanguages.Sample.Where(l => l.Comparison.Value is LocationalComparison), l =>
        {
            var sentence = Bigger(l);
            var marked = l.RoleMarkers[((LocationalComparison)l.Comparison.Value!).Role] switch
            {
                { Adposition: { } a } => IndexOf(sentence, a.Lexeme.Root) >= 0,
                { Case: { } c } => sentence.Words[IndexOf(sentence, "cat")].Gloss.Split('-', '.', '[', ']').Contains(c.Gloss)
                    || sentence.Words.Any(w => w.Word.Morphemes.Any(m => m.Value is Particle { Grammemes: var g } && g.Contains(c))),
                _ => true,
            };

            Assert.True(marked);
        });
    }

    [Fact]
    public void Realize_ParticleComparison_PutsTheParticleBesideTheStandard()
    {
        Assert.All(GeneratedLanguages.Sample.Where(l => l.Comparison.Value is ParticleComparison), l =>
        {
            var particle = (ParticleComparison)l.Comparison.Value!;
            var sentence = Bigger(l);
            var (than, cat) = (IndexOf(sentence, particle.Than.Root), IndexOf(sentence, "cat"));

            Assert.True(particle.BeforeStandard ? than < cat : than > cat);
            Assert.DoesNotContain(sentence.Words, w => w.Word.Morphemes.Any(m => m.Value is Root { Meaning: "from" or "to" or "at" or "toward" }));
        });
        Assert.Contains(GeneratedLanguages.Sample, l => l.Comparison.Value is ParticleComparison);
    }

    [Fact]
    public void Realize_ConjoinedComparison_IsTheClauseThenTheStandardDenied()
    {
        Assert.All(GeneratedLanguages.Sample.Where(l => l.Comparison.Value is ConjoinedComparison), l =>
        {
            var first = Syntax.Realize(l, Hearers.Familiar, DogIsBig, "x");
            var second = Syntax.Realize(l, Hearers.Familiar, DogIsBig.WithEvent(e => e with { Subject = Cats }).Not(), "x");

            Assert.Equal(first.Words.Concat(second.Words).Select(w => w.Gloss), Bigger(l).Words.Select(w => w.Gloss));
        });
        Assert.Contains(GeneratedLanguages.Sample, l => l.Comparison.Value is ConjoinedComparison);
    }

    [Fact]
    public void Realize_ExceedComparison_PutsTheStandardAsTheVerbsObject()
    {
        var languages = GeneratedLanguages.Sample.Where(l => l.Comparison.Value is ExceedComparison).ToList();
        Assert.All(languages, l =>
        {
            var exceed = ((ExceedComparison)l.Comparison.Value!).Exceed;
            var sentence = Bigger(l);
            var (verb, cat) = (IndexOf(sentence, exceed.Root), IndexOf(sentence, "cat"));

            Assert.True(verb >= 0);
            Assert.True(l.WordOrder.VerbPhraseDirectionality == HeadDirectionality.Initial ? verb < cat : verb > cat);
            //the standard is said as an object is
            var seen = Syntax.Realize(l, Hearers.Familiar, Declared(new Event(new Doing("see", Cats), BareNoun("dog", Number.Singular), [], []), Tense.Present, null, false), "x");
            Assert.Equal(seen.Words[IndexOf(seen, "cat")].Gloss, sentence.Words[cat].Gloss);
        });
        Assert.NotEmpty(languages);
    }

    [Fact]
    public void Generate_ExceedVerb_IsAClosedClassTheLexiconAvoids() =>
        Assert.All(GeneratedLanguages.Sample.Where(l => l.Comparison.Value is ExceedComparison), l =>
        {
            var exceed = ((ExceedComparison)l.Comparison.Value!).Exceed;
            Assert.Equal(PartOfSpeech.Verb, exceed.PartOfSpeech);
            Assert.DoesNotContain(l.Vocabulary.Words.Where(x => x.PartOfSpeech == PartOfSpeech.Verb), x => x.Root.Form.SequenceEqual(exceed.Root.Form));
        });

    [Fact]
    public void GenerateDegree_ManyDraws_FollowTheAdjectivePhraseAndLeaveAConjoinedStandardAlone()
    {
        var language = GeneratedLanguages.With(s => s.Inflecting());
        var rand = new Random(1);
        DegreeMarking Draw(Comparison comparison) => Generator.GenerateDegree(rand, comparison, language.MorphologicalProfile, language.WordOrder, language.Phonology);

        var words = Enumerable.Range(0, 1000).Select(_ => Draw(new LocationalComparison(Role.Source)).Marker.Value).OfType<Free>().ToList();

        Assert.NotEmpty(words);
        Assert.All(words, w => Assert.Equal(language.WordOrder.AdjectivePhraseDirectionality == HeadDirectionality.Final ? Side.Before : Side.After, w.Side));
        Assert.DoesNotContain(Enumerable.Range(0, 500).Select(_ => Draw(new ConjoinedComparison())), d => d.WithStandard);
    }

    [Fact]
    public void Generate_IsolatingLanguages_MarkComparativesAndSimilesWithWords() =>
        Assert.All(GeneratedLanguages.Sample.Where(l => l.MorphologicalProfile.Fusion == Fusion.Isolating), l =>
        {
            Assert.IsType<Free>(l.Degree.Marker.Value);
            Assert.IsType<SimilativeWord>(l.Similative.Value);
        });

    //'the dog is bigger', with nothing it's compared with
    private static Rendering BiggerAlone(Language l) => Syntax.Realize(l, Hearers.Familiar, Comparing(DogIsBig, null), "x");

    //where the comparative's marker is in a sentence: next to the adjective's root in its word, or a
    //word right beside it. Null if it isn't there
    private static bool? Marked(Language l, Rendering sentence)
    {
        var big = IndexOf(sentence, "big");
        switch (l.Degree.Marker.Value)
        {
            case Bound affix:
            {
                var morphemes = sentence.Words[big].Word.Morphemes.ToList();
                var at = morphemes.FindIndex(m => m.Value is Affix a && a == affix.Affix);
                var root = morphemes.FindIndex(m => m.Value is Root);
                return at < 0 ? null : at == root + (affix.Side == Side.Before ? -1 : 1);
            }
            case Free word:
            {
                var at = sentence.Words.ToList().FindIndex(w => w.Word.Morphemes.Any(m => m.Value is Particle p && p == word.Particle));
                return at < 0 ? null : at == big + (word.Side == Side.Before ? -1 : 1);
            }
            default:
                throw new InvalidOperationException();
        }
    }

    [Fact]
    public void Realize_ComparativeWithoutAStandard_MarksTheAdjective() =>
        Assert.All(GeneratedLanguages.Sample, l =>
        {
            var sentence = BiggerAlone(l);

            Assert.True(Marked(l, sentence));
            Assert.Contains(sentence.Words, w => w.Gloss.Split('-', '.', '[', ']').Contains("CMPR"));
            Assert.Equal(-1, IndexOf(sentence, "cat"));
        });

    [Fact]
    public void Realize_ComparativeWithAStandard_MarksTheAdjectiveOnlyWhereTheLanguageDoes()
    {
        var languages = GeneratedLanguages.Sample.Where(l => l.Comparison.Value is not ConjoinedComparison).ToList();
        Assert.All(languages, l => Assert.Equal(l.Degree.WithStandard ? true : null, Marked(l, Bigger(l))));
        Assert.Contains(languages, l => l.Degree.WithStandard);
        Assert.Contains(languages, l => !l.Degree.WithStandard);
    }


    //'the dog walks like a cat'
    private static Rendering WalksLikeACat(Language l) => Syntax.Realize(l, Hearers.Familiar, DogWalks.WithEvent(e => e with { Obliques = [new(Role.Similative, BareNoun("cat", Number.Singular), Configuration.At)] }), "x");

    [Fact]
    public void Generate_SimilativeWords_GoOnTheirAdpositionsSide() =>
        Assert.All(GeneratedLanguages.Sample.Where(l => l.Similative.Value is SimilativeWord), l =>
            Assert.Equal(l.WordOrder.AdpositionalPhraseDirectionality == HeadDirectionality.Initial, ((SimilativeWord)l.Similative.Value!).BeforeStandard));

    [Fact]
    public void Realize_Simile_MarksWhatSomethingIsLikeAtItsEdge()
    {
        Assert.All(GeneratedLanguages.Sample, l =>
        {
            var sentence = WalksLikeACat(l);
            var words = sentence.Words.ToList();
            var cat = IndexOf(sentence, "cat");
            switch (l.Similative.Value)
            {
                case SimilativeWord word:
                {
                    //with nothing between it and the noun but the noun's own particles
                    var like = IndexOf(sentence, word.Like.Root);
                    Assert.True(word.BeforeStandard ? like < cat : like > cat);
                    Assert.All(words[(Math.Min(like, cat) + 1)..Math.Max(like, cat)], w => Assert.Null(w.Word.Root));
                    break;
                }
                case SimilativeAffix affix:
                {
                    var marked = words.FindIndex(w => w.Word.Morphemes.Any(m => m.Value is Affix a && a == affix.Marker.Affix));
                    var morphemes = words[marked].Word.Morphemes;
                    Assert.Equal(affix.Marker.Affix, (affix.Marker.Side == Side.Before ? morphemes[0] : morphemes[^1]).Value);
                    Assert.Contains("SIM", words[marked].Gloss);
                    break;
                }
            }
        });
        Assert.Contains(GeneratedLanguages.Sample, l => l.Similative.Value is SimilativeWord);
        Assert.Contains(GeneratedLanguages.Sample, l => l.Similative.Value is SimilativeAffix);
    }

    [Fact]
    public void Realize_Simile_GoesWhereObliquesGo() =>
        Assert.All(GeneratedLanguages.Sample, l =>
        {
            var simile = WalksLikeACat(l);
            var located = Syntax.Realize(l, Hearers.Familiar, DogWalks.WithEvent(e => e with { Obliques = [new(Role.Location, BareNoun("cat", Number.Singular), Configuration.At)] }), "x");

            Assert.Equal(IndexOf(located, "walk") < IndexOf(located, "cat"), IndexOf(simile, "walk") < IndexOf(simile, "cat"));
        });

    [Fact]
    public void Parse_Comparative_WithoutAStandard_HasNone()
    {
        Assert.Equal(new Adjective("tall", new Comparative(null, null)), PredicateOf<Being>(Parsed("be  subject:marta  adjective:tall.CMPR  hearer:below.close")).Attribute.Value);
    }

    [Fact]
    public void Parse_Like_IsASimile()
    {
        var clause = Assert.IsType<Clause>(Parsed("shine  subject:3SG.N  like:water  hearer:below.close").Value);

        Assert.Equal(new Oblique(Role.Similative, BareNoun("water", Number.Singular), Configuration.At), Assert.Single(clause.Event.Obliques));
    }

    [Theory]
    [InlineData("be  subject:dog  adjective:big  standard:cat  hearer:below.close", "adjective:big.CMPR")]
    [InlineData("be.IMP  adjective:big.CMPR  hearer:below.close", "A command can't compare yet")]
    [InlineData("be.ABIL  subject:dog  adjective:big.CMPR  hearer:below.close", "A comparison can't take ABIL")]
    [InlineData("be  subject:dog  adjective:big.CMPR.CMPR  hearer:below.close", "more than one CMPR")]
    [InlineData("be  subject:dog  adjective:big.PL  hearer:below.close", "adjectives have no features but CMPR")]
    [InlineData("be  subject:dog  adjective:big  like:cat  hearer:below.close", "be says one thing of its subject")]
    [InlineData("walk  subject:dog  like:what  hearer:below.close", "can't ask what something is like")]
    [InlineData("walk  subject:dog  like:cat  like:fish  hearer:below.close", "more than one like")]
    public void Parse_BadComparativesAndSimiles_SayWhy(string gloss, string message) =>
        Assert.Contains(message, Assert.Throws<ClauseFormatException>(() => ClauseFile.Parse($"x\n  {gloss}")).Message);

    private static NounPhrase DogThat(Adjective adjective) => new(new Noun("dog", Number.Singular, [adjective], null, null, null, null, null), null, new Unregarded());

    [Fact]
    public void Parse_Comparatives_GoOnAnyAdjective()
    {
        Assert.Equal(new Event(new Doing("walk", null), DogThat(new Adjective("big", new Comparative(null, null))), [], []), EventOf(Parsed("walk  subject:(dog big.CMPR)  hearer:below.close")));
        Assert.Equal(new Event(new Doing("walk", null), DogThat(new Adjective("big", new Comparative((Argument)Cat, null))), [], []), EventOf(Parsed("walk  subject:(dog big.CMPR  standard:cat)  hearer:below.close")));
        Assert.Equal(new Event(new Doing("walk", null), Dog, [], [new Manner(new Adjective("slow", new Comparative((Argument)Cat, new Much())))]),
            EventOf(Parsed("walk  subject:dog  manner:slow.CMPR.INTS  standard:cat  hearer:below.close")));
        Assert.Equal(new Event(new Being(new AdjectiveCoordination(Conjunction.And, [new("big", new Comparative(null, null)), new("old", null)]), new Plain()), Dog, [], []),
            EventOf(Parsed("be  subject:dog  adjective:(and big.CMPR old)  hearer:below.close")));
    }

    [Fact]
    public void Nouns_IncludeStandardsInNounPhrasesAndManners() =>
        Assert.Equal(["cat", "dog", "fish"], ClauseFile.Nouns(ClauseFile.Parse("x\n  walk  subject:(dog big.CMPR  standard:cat)  manner:slow.CMPR  standard:fish  hearer:below.close")).Select(n => n.Noun).Order());

    //'the bigger dog walks' and 'the dog walks bigger', with the comparative where be doesn't say it,
    //and the same with 'than the cats'
    private static Rendering BiggerDog(Language l, Argument? standard) =>
        Syntax.Realize(l, Hearers.Familiar, DogWalks.WithEvent(e => e with { Subject = DogThat(new Adjective("big", new Comparative(standard is { } than ? (Argument)than : (Standard?)null, null))) }), "x");

    private static Rendering WalksBigger(Language l, Argument? standard) =>
        Syntax.Realize(l, Hearers.Familiar, DogWalks.WithEvent(e => e with { Adverbs = [new Manner(new Adjective("big", new Comparative(standard is { } than ? (Argument)than : (Standard?)null, null)))] }), "x");

    [Fact]
    public void Realize_ComparativeOutsideBe_MarksTheAdjective() =>
        Assert.All(GeneratedLanguages.Sample, l =>
        {
            Assert.True(Marked(l, BiggerDog(l, null)));
            Assert.True(Marked(l, WalksBigger(l, null)));
        });

    [Fact]
    public void Realize_ComparativesJoined_AreEachMarked() =>
        Assert.All(GeneratedLanguages.Sample, l =>
        {
            var joined = new AdjectiveCoordination(Conjunction.And, [new("big", new Comparative(null, null)), new("old", new Comparative(null, null))]);
            var sentence = Syntax.Realize(l, Hearers.Familiar, DogIsBig.WithEvent(e => e with { Predicate = new Being(joined, new Plain()) }), "x");

            Assert.Equal(2, sentence.Words.Sum(w => w.Gloss.Split('-', '.', '[', ']').Count(g => g == "CMPR")));
        });

    [Fact]
    public void Realize_StandardOutsideBe_GoesOnTheStandardsSideOfThePhrase()
    {
        var languages = GeneratedLanguages.Sample.Where(l => l.Comparison.Value is LocationalComparison or ParticleComparison).ToList();
        Assert.All(languages, l =>
        {
            var before = l.WordOrder.VerbPhraseDirectionality == HeadDirectionality.Final;
            var dog = BiggerDog(l, Cats);
            var walks = WalksBigger(l, Cats);
            var (cat, big, noun) = (IndexOf(dog, "cat"), IndexOf(dog, "big"), IndexOf(dog, "dog"));

            //the standard goes outside the noun and its adjectives, never between them
            Assert.True(before ? cat < Math.Min(big, noun) : cat > Math.Max(big, noun));
            Assert.True(before ? IndexOf(walks, "cat") < IndexOf(walks, "big") : IndexOf(walks, "cat") > IndexOf(walks, "big"));
            Assert.Equal(l.Degree.WithStandard ? true : null, Marked(l, dog));
            Assert.Equal(l.Degree.WithStandard ? true : null, Marked(l, walks));
        });
        Assert.Contains(languages, l => l.Comparison.Value is LocationalComparison);
        Assert.Contains(languages, l => l.Comparison.Value is ParticleComparison);
    }

    //'the dog that is big' as a relative clause, compared or said plainly
    private static Sentence DogThatIs(Adjective adjective) => DogWalks.WithEvent(e => e with
    {
        Subject = new NounPhrase(new Noun("dog", Number.Singular, [], null, null, null, null, null), new Proposition(new Event(new Being(adjective, new Plain()), new Gap(null), [], []), Tense.Present), new Unregarded()),
    });

    [Fact]
    public void Realize_ExceedingInANounPhrase_IsARelativeClauseThatCompares()
    {
        var languages = GeneratedLanguages.Sample.Where(l => l.Comparison.Value is ExceedComparison).ToList();
        Assert.All(languages, l => Assert.Equal(
            Syntax.Realize(l, Hearers.Familiar, DogThatIs(new Adjective("big", new Comparative((Argument)Cats, null))), "x").Words.Select(w => w.Gloss),
            BiggerDog(l, Cats).Words.Select(w => w.Gloss)));
        Assert.NotEmpty(languages);
    }

    [Fact]
    public void Realize_TwoClausesInANounPhrase_AreARelativeClauseThenTheStandardDenied()
    {
        var languages = GeneratedLanguages.Sample.Where(l => l.Comparison.Value is ConjoinedComparison).ToList();
        Assert.All(languages, l =>
        {
            var relative = Syntax.Realize(l, Hearers.Familiar, DogThatIs(new Adjective("big", null)), "x").Words.Select(w => w.Gloss).ToList();
            var denial = Syntax.Realize(l, Hearers.Familiar, DogIsBig.WithEvent(e => e with { Subject = Cats }).Not(), "x").Words.Select(w => w.Gloss).ToList();
            var said = BiggerDog(l, Cats).Words.Select(w => w.Gloss).ToList();

            //the denial follows the noun phrase, wherever the sentence puts it
            var at = Enumerable.Range(0, said.Count - denial.Count + 1).Single(i => said.Skip(i).Take(denial.Count).SequenceEqual(denial));
            Assert.Equal(relative, [.. said.Take(at), .. said.Skip(at + denial.Count)]);
        });
        Assert.NotEmpty(languages);
    }

    [Fact]
    public void Realize_NounPhraseComparingByAClause_CantHaveAnotherRelativeClauseYet() =>
        Assert.All(GeneratedLanguages.Sample.Where(l => l.Comparison.Value is ExceedComparison or ConjoinedComparison), l =>
        {
            var sleeping = new Proposition(new Event(new Doing("sleep", null), new Gap(null), [], []), Tense.Present);
            var both = DogWalks.WithEvent(e => e with { Subject = DogThat(new Adjective("big", new Comparative((Argument)Cats, null))) with { Relative = sleeping } });
            Assert.Throws<ArgumentException>(() => Syntax.Realize(l, Hearers.Familiar, both, "x"));
        });

    [Fact]
    public void Realize_ExceededManner_PutsExceedOnTheStandardsSide()
    {
        var languages = GeneratedLanguages.Sample.Where(l => l.Comparison.Value is ExceedComparison).ToList();
        Assert.All(languages, l =>
        {
            var sentence = WalksBigger(l, Cats);
            var (exceed, big, cat) = (IndexOf(sentence, ((ExceedComparison)l.Comparison.Value!).Exceed.Root), IndexOf(sentence, "big"), IndexOf(sentence, "cat"));

            Assert.True(l.WordOrder.VerbPhraseDirectionality == HeadDirectionality.Final ? exceed < big : exceed > big);
            Assert.True(l.WordOrder.VerbPhraseDirectionality == HeadDirectionality.Initial ? exceed < cat : exceed > cat);
        });
        Assert.NotEmpty(languages);
    }

    [Fact]
    public void Realize_ConjoinedManner_IsTheClauseThenTheStandardDenied()
    {
        var languages = GeneratedLanguages.Sample.Where(l => l.Comparison.Value is ConjoinedComparison).ToList();
        Assert.All(languages, l =>
        {
            ValueList<Adverbial> plain = [new Manner(new Adjective("big", null))];
            var first = Syntax.Realize(l, Hearers.Familiar, DogWalks.WithEvent(e => e with { Adverbs = plain }), "x");
            var second = Syntax.Realize(l, Hearers.Familiar, DogWalks.WithEvent(e => e with { Subject = Cats, Adverbs = plain }).Not(), "x");

            Assert.Equal(first.Words.Concat(second.Words).Select(w => w.Gloss), WalksBigger(l, Cats).Words.Select(w => w.Gloss));
        });
        Assert.NotEmpty(languages);
    }

    [Theory]
    [InlineData("walk.NEG  subject:dog  manner:slow.CMPR  standard:cat  hearer:below.close", "can't be negated yet")]
    [InlineData("walk.ABIL  subject:dog  manner:slow.CMPR  standard:cat  hearer:below.close", "A comparison can't take ABIL")]
    [InlineData("walk.IMP  manner:slow.CMPR  standard:cat  hearer:below.close", "A command can't compare yet")]
    public void Parse_MannerComparedWithAStandard_IsAStatementYet(string gloss, string message) =>
        Assert.Contains(message, Assert.Throws<ClauseFormatException>(() => ClauseFile.Parse($"x\n  {gloss}")).Message);

    //'than the cat should be', which can't be deranked yet, and 'than the cat walked', which can
    private static Propositional CatShouldBe { get; } = new Proposition(new Modalized(SituationalModality.Advisability, new Event(new Being(new Adjective("big", new DegreeGap()), new Plain()), Cat, [], [])), Tense.Present);
    private static Propositional CatWalked { get; } = new Proposition(new Event(new Doing("walk", null), Cat, [], [new Manner(new Adjective("big", new DegreeGap()))]), Tense.Past);

    private static Rendering BiggerThan(Language l, Propositional standard) =>
        Syntax.Realize(l, Hearers.Familiar, DogIsBig.WithEvent(e => e with { Predicate = new Being(new Adjective("big", new Comparative(standard, null)), new Plain()) }), "x");

    private static Rendering WalksBiggerThan(Language l, Propositional standard) =>
        Syntax.Realize(l, Hearers.Familiar, DogWalks.WithEvent(e => e with { Adverbs = [new Manner(new Adjective("big", new Comparative(standard, null)))] }), "x");

    [Fact]
    public void Parse_ClauseStandard_HasItsComparisonsWordAsItsGap()
    {
        Propositional catIs = new Proposition(new Event(new Being(new Adjective("big", new DegreeGap()), new Plain()), Cat, [], []), Tense.Present);
        Propositional catWalked = new Proposition(new Event(new Doing("walk", null), Cat, [], [new Manner(new Adjective("slow", new DegreeGap()))]), Tense.Past);

        Assert.Equal(new Adjective("big", new Comparative(catIs, null)), PredicateOf<Being>(Parsed("be  subject:dog  adjective:big.CMPR  standard:[be  subject:cat  adjective:_]  hearer:below.close")).Attribute.Value);
        Assert.Equal(new Event(new Doing("walk", null), Dog, [], [new Manner(new Adjective("slow", new Comparative(catWalked, null)))]),
            EventOf(Parsed("walk  subject:dog  manner:slow.CMPR  standard:[walk.PST  subject:cat  manner:_]  hearer:below.close")));
        Assert.Equal(new Event(new Doing("walk", null), DogThat(new Adjective("big", new Comparative(catIs, null))), [], []),
            EventOf(Parsed("walk  subject:(dog big.CMPR  standard:[be  subject:cat  adjective:_])  hearer:below.close")));
    }

    [Fact]
    public void Nouns_IncludeAClauseStandards() =>
        Assert.Equal(["cat", "dog", "night"], ClauseFile.Nouns(ClauseFile.Parse("x\n  be  subject:dog  adjective:big.CMPR  standard:[be  subject:cat  adjective:_  time:night]  hearer:below.close")).Select(n => n.Noun).Order());

    [Theory]
    [InlineData("be  subject:dog  adjective:_  hearer:below.close", "goes only in a clause in standard:[...]")]
    [InlineData("walk  subject:dog  manner:_  hearer:below.close", "goes only in a clause in standard:[...]")]
    [InlineData("walk  subject:(dog relative:[be  subject:_  adjective:_])  hearer:below.close", "goes only in a clause in standard:[...]")]
    [InlineData("say  subject:dog  object:[that  be  subject:cat  adjective:_]  hearer:below.close", "goes only in a clause in standard:[...]")]
    [InlineData("walk  subject:(dog _)  hearer:below.close", "only as a standard's own adjective: or manner:")]
    [InlineData("be  subject:dog  adjective:big.CMPR  standard:[be  subject:cat  adjective:big]  hearer:below.close", "has one _")]
    [InlineData("be  subject:dog  adjective:big.CMPR  standard:[be  subject:cat  adjective:_.INTS]  hearer:below.close", "only as a standard's own adjective: or manner:")]
    [InlineData("be  subject:dog  adjective:big.CMPR  standard:[be  subject:_  adjective:_]  hearer:below.close", "not one of its roles")]
    [InlineData("be  subject:dog  adjective:big.CMPR  standard:[be.IMP  adjective:_]  hearer:below.close", "can't be a command")]
    [InlineData("be  subject:dog  adjective:big.CMPR  standard:[be.Q  subject:cat  adjective:_]  hearer:below.close", "can't be a question")]
    [InlineData("be  subject:dog  adjective:big.CMPR  standard:[]  hearer:below.close", "needs a clause inside its brackets")]
    [InlineData("be  subject:dog  adjective:big.CMPR  standard:cat  standard:fish  hearer:below.close", "more than one standard")]
    public void Parse_BadClauseStandards_SayWhy(string gloss, string message) =>
        Assert.Contains(message, Assert.Throws<ClauseFormatException>(() => ClauseFile.Parse($"x\n  {gloss}")).Message);

    [Fact]
    public void Realize_ClauseStandardAfterAParticle_IsTheClauseWithItsWordLeftOut()
    {
        var languages = GeneratedLanguages.Sample.Where(l => l.Comparison.Value is ParticleComparison).ToList();
        Assert.All(languages, l =>
        {
            var particle = (ParticleComparison)l.Comparison.Value!;
            var said = BiggerThan(l, CatShouldBe).Words.Select(w => w.Gloss).ToList();
            var standard = Syntax.Realize(l, Hearers.Familiar, (Clause)new Declarative(CatShouldBe), "x").Words.Select(w => w.Gloss).ToList();
            var at = Enumerable.Range(0, said.Count - standard.Count + 1).Single(i => said.Skip(i).Take(standard.Count).SequenceEqual(standard));
            var than = IndexOf(BiggerThan(l, CatShouldBe), particle.Than.Root);

            Assert.Equal(particle.BeforeStandard ? at - 1 : at + standard.Count, than);
            //the standard's 'big' is left out, unless it's the verb
            Assert.Equal(l.Predication.Adjectives == PredicativeAdjectives.Verbal ? 2 : 1, BiggerThan(l, CatShouldBe).Words.Count(w => w.Word.Root?.Meaning == "big"));
        });
        Assert.NotEmpty(languages);
    }

    [Fact]
    public void Realize_ClauseStandardThatCantBeDeranked_IsTwoClausesOutsideAParticleLanguage() =>
        Assert.All(GeneratedLanguages.Sample.Where(l => l.Comparison.Value is not ParticleComparison), l =>
        {
            var first = Syntax.Realize(l, Hearers.Familiar, DogIsBig, "x");
            var denial = new Proposition(new Negated(new Modalized(SituationalModality.Advisability, new Event(new Being(new Adjective("big", null), new Plain()), Cat, [], []))), Tense.Present);
            var second = Syntax.Realize(l, Hearers.Familiar, (Clause)new Declarative(denial), "x");

            Assert.Equal(first.Words.Concat(second.Words).Select(w => w.Gloss), BiggerThan(l, CatShouldBe).Words.Select(w => w.Gloss));
        });

    [Fact]
    public void Realize_ClauseStandardThatCanBeDeranked_IsOneClauseWhereTheLanguageDeranksIt()
    {
        var languages = GeneratedLanguages.Sample.Where(l => l.Comparison.Value is LocationalComparison or ExceedComparison).ToList();
        Assert.All(languages, l =>
        {
            var sentence = WalksBiggerThan(l, CatWalked);

            Assert.Single(sentence.Words, w => w.Word.Root?.Meaning == "big");
            Assert.True(IndexOf(sentence, "cat") >= 0);
            Assert.DoesNotContain(sentence.Words, w => w.Gloss.Split('-', '.', '=', '[', ']').Contains("NEG"));
        });
        Assert.NotEmpty(languages);
    }

    [Fact]
    public void Realize_ClauseStandardOfAManner_IsDeniedInAConjoinedLanguage()
    {
        var languages = GeneratedLanguages.Sample.Where(l => l.Comparison.Value is ConjoinedComparison).ToList();
        Assert.All(languages, l =>
        {
            var first = Syntax.Realize(l, Hearers.Familiar, DogWalks.WithEvent(e => e with { Adverbs = [new Manner(new Adjective("big", null))] }), "x");
            var denial = new Proposition(new Negated(new Event(new Doing("walk", null), Cat, [], [new Manner(new Adjective("big", null))])), Tense.Past);
            var second = Syntax.Realize(l, Hearers.Familiar, (Clause)new Declarative(denial), "x");

            Assert.Equal(first.Words.Concat(second.Words).Select(w => w.Gloss), WalksBiggerThan(l, CatWalked).Words.Select(w => w.Gloss));
        });
        Assert.NotEmpty(languages);
    }
}
