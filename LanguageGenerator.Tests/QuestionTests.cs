using static LanguageGenerator.Tests.Phrases;
using static LanguageGenerator.Tests.Clauses;
using static LanguageGenerator.Tests.Sentences;

namespace LanguageGenerator.Tests;

public class QuestionTests
{
    private static Sentence Parsed(string gloss) => Stated(Assert.Single(ClauseFile.Parse($"x\n  {gloss}")).Utterance);

    private static Clause DogEats(Argument food) => DogEatsFish.WithEvent(e => e with { Predicate = new Doing("eat", food) });

    private static Rendering Realized(Language language, Sentence statement) => Syntax.Realize(language, Hearers.Familiar, statement, "x");

    //where a yes-no question's marker is: the word with its particle or affix
    private static int MarkerAt(Rendering sentence) => sentence.Words.ToList().FindIndex(w => w.Word.Morphemes.Any(m => m switch
    {
        Root or Modifier => false,
        Affix a => a.Grammemes.Contains(Mood.Interrogative),
        Particle p => p.Grammemes.Contains(Mood.Interrogative),
        Reduplicant r => r.Grammemes.Contains(Mood.Interrogative),
    }));

    private static IReadOnlyList<Questions> Drawn(Language language, int count)
    {
        var rand = new Random(1);
        return [.. Enumerable.Range(0, count).Select(_ => Generator.GenerateQuestions(rand, language.MorphologicalProfile, language.WordOrder, language.Phonology))];
    }

    [Fact]
    public void Generate_IsolatingLanguages_HaveNoQuestionAffixes() =>
        Assert.All(GeneratedLanguages.Sample.Where(l => l.MorphologicalProfile.Fusion == Fusion.Isolating),
            l => Assert.IsNotType<PolarQuestionMarking.ByAffix>(l.Questions.Polar.Value));

    [Fact]
    public void Generate_QuestionWords_AreGlossedByWhatTheyAsk() =>
        Assert.All(GeneratedLanguages.Sample, l =>
        {
            Assert.Equal(["who", "what", "where", "when"], l.Questions.Words.Values.Select(w => w.Root.Meaning));
            Assert.Equal(["why", "how"], l.Questions.Adverbs.Values.Select(w => w.Root.Meaning));
        });

    [Fact]
    public void Realize_YesNoQuestion_IsMarkedAsTheLanguageMarksIt() =>
        Assert.All(GeneratedLanguages.Sample, l =>
        {
            var statement = Realized(l, DogEatsFish);
            var question = Realized(l, Asked(DogEatsFish, null));
            var eat = l.WordCoiner.Verb("eat").Root;
            switch (l.Questions.Polar.Value)
            {
                case PolarQuestionMarking.ByParticle p:
                    Assert.Equal(statement.Words.Count + 1, question.Words.Count);
                    Assert.Equal(p.Position switch
                    {
                        QuestionParticlePosition.Initial => 0,
                        QuestionParticlePosition.Final => question.Words.Count - 1,
                        QuestionParticlePosition.Second => 1,
                        _ => throw new InvalidOperationException($"{p.Position} isn't a place for a question particle."),
                    }, MarkerAt(question));
                    break;
                case PolarQuestionMarking.ByAffix:
                    Assert.Equal(IndexOf(question, eat), MarkerAt(question));
                    break;
                case PolarQuestionMarking.ByInversion:
                    Assert.Equal(0, IndexOf(question, eat));
                    break;
                default:
                    Assert.Equal(statement.Text, question.Text);
                    break;
            }
        });

    [Fact]
    public void Realize_QuestionAffix_GoesOutsideEverythingOnTheModalVerb()
    {
        var languages = GeneratedLanguages.Sample.Where(l => l.Questions.Polar.Value is PolarQuestionMarking.ByAffix && l.Modals.Markers[SituationalModality.Ability].Value is ModalMarking.Verb).ToList();
        Assert.NotEmpty(languages);
        Assert.All(languages, l =>
        {
            var sentence = Realized(l, Asked(WithModal(DogEatsFish, SituationalModality.Ability, false), null));
            var affix = (PolarQuestionMarking.ByAffix)l.Questions.Polar.Value!;
            var morphemes = sentence.Words[MarkerAt(sentence)].Word.Morphemes;

            Assert.Equal("can", sentence.Words[MarkerAt(sentence)].Word.Root?.Meaning);
            Assert.Equal(affix.Marker.Affix, (affix.Marker.Side == Side.Before ? morphemes[0] : morphemes[^1]).Value);
        });
    }

    [Fact]
    public void Realize_ContentQuestion_FrontsTheQuestionWordOrLeavesItInPlace() =>
        Assert.All(GeneratedLanguages.Sample, l =>
        {
            var what = l.Questions.Words[InterrogativeWord.What].Root;
            var question = Realized(l, Asked(DogEats(new QuestionWord(InterrogativeWord.What)), null));
            var statement = Realized(l, DogEatsFish);

            Assert.Equal(-1, MarkerAt(question));
            if (l.Questions.FrontsQuestionWords)
            {
                //the object's case and number are on the word itself or particles before it, if anywhere
                Assert.InRange(IndexOf(question, what), 0, l.Paradigms.Nouns.Slots.Count(s => s.Position == ExponentPosition.PrecedingParticle));
            }
            else
            {
                Assert.Equal(IndexOf(statement, l.WordCoiner.Noun("fish").Root), IndexOf(question, what));
            }
        });

    [Fact]
    public void Realize_FrontedQuestionWord_TakesItsAdpositionWithIt()
    {
        var languages = GeneratedLanguages.Sample.Where(l => l.Questions.FrontsQuestionWords && l.RoleMarkers[Role.Source].Adposition is not null).ToList();
        Assert.NotEmpty(languages);
        Assert.All(languages, l =>
        {
            var clause = DogEatsFish.WithEvent(e => e with { Obliques = [new Oblique(Role.Source, new QuestionWord(InterrogativeWord.Where), Configuration.At)] });
            var sentence = Realized(l, Asked(clause, null));
            var adposition = l.RoleMarkers[Role.Source].Adposition!;
            var where = IndexOf(sentence, l.Questions.Words[InterrogativeWord.Where].Root);
            var from = IndexOf(sentence, adposition.Lexeme.Root);

            //the phrase can have a case particle as well, as in Hindi kahāṃ se 'where from'
            Assert.InRange(where, 0, 2);
            Assert.InRange(from, 0, 2);
            Assert.Equal(adposition.Type == AdpositionType.Preposition, from < where);
        });
    }

    //'everything' is 'what' with a marker in some languages, and isn't what a question with both asks
    [Fact]
    public void Realize_QuestionSayingEverythingToo_FrontsOnlyTheQuestionWord()
    {
        var languages = GeneratedLanguages.Sample.Where(l => l.Questions.FrontsQuestionWords && l.Indefinites.SourceOf(Ontology.Thing) is IndefiniteSource.Interrogative).ToList();
        Assert.NotEmpty(languages);
        Assert.All(languages, l =>
        {
            NounPhrase everything = new(new IndefinitePronoun(Series.Every, Ontology.Thing), null, new Unregarded());
            var alone = Realized(l, Asked(DogEatsFish.WithEvent(e => e with { Subject = new QuestionWord(InterrogativeWord.What) }), null)).Words[0].Gloss;
            var both = Realized(l, Asked(DogEatsFish.WithEvent(e => e with { Subject = new QuestionWord(InterrogativeWord.What), Obliques = [new Oblique(Role.Instrument, everything, Configuration.At)] }), null)).Words[0].Gloss;
            Assert.Equal(alone, both);
        });
    }

    [Theory]
    [InlineData(QuestionAdverb.Why)]
    [InlineData(QuestionAdverb.How)]
    public void Realize_WhyOrHow_GoesFirstWhereQuestionWordsDo(QuestionAdverb adverb) =>
        Assert.All(GeneratedLanguages.Sample.Where(l => l.Questions.FrontsQuestionWords), l =>
            Assert.Equal(0, IndexOf(Realized(l, Asked(DogEatsFish, adverb)), l.Questions.Adverbs[adverb].Root)));

    [Fact]
    public void Realize_When_IsMarkedAsATimeIs()
    {
        Assert.All(GeneratedLanguages.Sample.Take(100), l =>
        {
            Clause At(Argument time) => DogEatsFish.WithEvent(e => e with { Obliques = [new Oblique(Role.Time, time, Configuration.At)] });
            var night = Realized(l, At(BareNoun("sun", Number.Singular)));
            var when = Realized(l, Asked(At(new QuestionWord(InterrogativeWord.When)), null));
            var word = l.Questions.Words[InterrogativeWord.When].Root;

            //'when' takes the time's case or adposition as any noun there would, so it says as many words
            Assert.Equal(night.Words.Count, when.Words.Count);
            Assert.Equal(night.Words[IndexOf(night, "sun")].Gloss.Replace("sun", "X"), when.Words[IndexOf(when, word)].Gloss.Replace("when", "X"));
            //fronted, it brings its whole phrase, as many words of adposition, case and article as the time has before it
            if (l.Questions.FrontsQuestionWords)
            {
                var before = IndexOf(when, word);
                var sun = IndexOf(night, "sun");
                Assert.Equal(night.Words.Skip(sun - before).Take(before).Select(w => w.Gloss), when.Words.Take(before).Select(w => w.Gloss));
            }
        });
    }

    [Fact]
    public void Realize_WhyInPlace_GoesWhereObliquesGo()
    {
        var languages = GeneratedLanguages.Sample.Where(l => !l.Questions.FrontsQuestionWords).ToList();
        Assert.NotEmpty(languages);
        Assert.All(languages, l =>
        {
            var house = BareNoun("house", Number.Singular);
            var withOblique = Realized(l, DogEatsFish.WithEvent(e => e with { Obliques = [new Oblique(Role.Location, house, Configuration.At)] }));
            var why = Realized(l, Asked(DogEatsFish, QuestionAdverb.Why));

            //where the oblique's phrase starts, before any adposition, case particle or article
            var oblique = IndexOf(withOblique, l.WordCoiner.Noun("house").Root);
            Assert.InRange(IndexOf(why, l.Questions.Adverbs[QuestionAdverb.Why].Root), oblique - 3, oblique);
        });
    }

    //none of the shared sample both inverts and fronts, so these seeds were found for it
    [Theory]
    [InlineData(1316)]
    [InlineData(1430)]
    public void Realize_InvertingLanguage_PutsTheVerbAfterAFrontedQuestionWord(int seed)
    {
        var l = Generator.Generate(seed, LanguageSpec.Free);
        Assert.True(l.Questions is { Polar.Value: PolarQuestionMarking.ByInversion, FrontsQuestionWords: true });

        var sentence = Realized(l, Asked(DogEats(new QuestionWord(InterrogativeWord.What)), null));
        var what = IndexOf(sentence, l.Questions.Words[InterrogativeWord.What].Root);

        Assert.Equal(what + 1, IndexOf(sentence, l.WordCoiner.Verb("eat").Root));
    }

    [Fact]
    public void Realize_EveryKindOfClause_CanBeAsked()
    {
        var who = new QuestionWord(InterrogativeWord.Who);
        var house = BareNoun("house", Number.Singular);
        var clauses = new Sentence[]
        {
            Asked(DogEatsFish, null),
            Asked(Declared(new Event(new Doing("eat", Fish), who, [], []), Tense.Past, Viewpoint.Perfective, false), null),
            Asked(Declared(new Event(new Done(new Doing("eat", (Argument)new Promoted()), who), Fish, [], []), Tense.Past, Viewpoint.Perfective, false), null),
            Asked(Declared(new Event(new Done(new Doing("eat", (Argument)new Promoted()), null), Fish, [], []), Tense.Past, Viewpoint.Perfective, false), QuestionAdverb.Why),
            Asked(Declared(new Event(new Being(new Adjective("big", null), new Plain()), Dog, [], []), Tense.Present, null, false), null),
            Asked(Declared(new Event(new Being(new Oblique(Role.Location, new QuestionWord(InterrogativeWord.Where), Configuration.At), new Plain()), Dog, [], []), Tense.Present, null, false), null),
            Asked(Declared(new Event(new Being(new Oblique(Role.Location, house, Configuration.At), new Plain()), who, [], []), Tense.Present, null, false), null),
            Asked(Comparing(Declared(new Event(new Being(new Adjective("big", null), new Plain()), Dog, [], []), Tense.Present, null, false), Fish), null),
            Asked(Comparing(Declared(new Event(new Being(new Adjective("big", null), new Plain()), Dog, [], []), Tense.Present, null, false), Fish), QuestionAdverb.Why),
            Asked(WithModal(DogEatsFish, SituationalModality.Obligation, true), QuestionAdverb.Why),
        };
        Assert.All(GeneratedLanguages.Sample, l =>
        {
            foreach (var clause in clauses)
            {
                Assert.NotEmpty(Realized(l, clause).Words);
            }
            Assert.NotEmpty(Syntax.Realize(l, new Message((Sentence)Asked(DogEatsFish, null), Hearers.Calling(Dog)), "x").Words);
        });
    }

    [Theory]
    [InlineData("see.PST.Q  subject:2SG  object:3PL  hearer:below.close", null, null)]
    [InlineData("want  subject:3PL  object:what  hearer:below.close", InterrogativeWord.What, null)]
    [InlineData("tell.PST  subject:who  object:2SG  hearer:below.close", InterrogativeWord.Who, null)]
    [InlineData("get.PST  subject:2SG  object:3SG.N  source:where  hearer:below.close", InterrogativeWord.Where, null)]
    [InlineData("arrive.PST  subject:3PL  time:when  hearer:below.close", InterrogativeWord.When, null)]
    [InlineData("send.PST.NEG  subject:2SG  why  object:(soldier.PL.DEF)  hearer:below.close", null, QuestionAdverb.Why)]
    [InlineData("fix.PST  subject:2SG  object:3SG.N  how  hearer:below.close", null, QuestionAdverb.How)]
    public void Parse_Question_AsksWhatItsWordsSay(string gloss, InterrogativeWord? word, QuestionAdverb? adverb)
    {
        var question = Parsed(gloss);
        ForceOf<Interrogative>(question);
        var @event = EventOf(question);
        Argument[] arguments = [@event.Subject, .. PredicateOf<Doing>(question).Object.HasValue ? [PredicateOf<Doing>(question).Object.GetValueOrDefault()] : Array.Empty<Argument>(), .. @event.Obliques.Select(o => o.Argument)];

        Assert.Equal(adverb, @event.Adverbs.Select(a => a.Value).OfType<QuestionAdverbial>().SingleOrDefault()?.Word);
        Assert.Equal(word, arguments.Select(a => a.Value).OfType<QuestionWord>().SingleOrDefault()?.Word);
    }

    [Fact]
    public void Parse_QuestionWithAModalAndAnAddressee_NestsThemInThatOrder()
    {
        var addressed = Addressed(Line("swim.ABIL.Q  subject:2SG  addressee:marta  hearer:below.close"));

        Assert.IsType<Modalized>(ForceOf<Interrogative>(SentenceOf(addressed)).Propositional.Proposition.StateOfAffairs.Value);
    }

    [Theory]
    [InlineData("see.PST  subject:where  hearer:below.close", "where asks about a place")]
    [InlineData("see.PST  subject:who  object:what  hearer:below.close", "only ask one thing")]
    [InlineData("leave.PST  subject:who  why  hearer:below.close", "only ask one thing")]
    [InlineData("see.PST.Q  subject:who  hearer:below.close", "needs no Q")]
    [InlineData("go.IMP.Q  hearer:below.close", "more than one mood")]
    [InlineData("eat.IMP  object:what  hearer:below.close", "A command can't be a question")]
    [InlineData("leave.PST  subject:3SG  reason:why  hearer:below.close", "'reason' isn't a role")]
    [InlineData("leave.PST  subject:why  hearer:below.close", "written on its own")]
    [InlineData("leave.PST  subject:how  hearer:below.close", "written on its own")]
    [InlineData("leave.PST  subject:3SG  when:how  hearer:below.close", "written on its own")]
    [InlineData("leave.PST  subject:3SG  why  how  hearer:below.close", "only ask one thing")]
    [InlineData("see.PST  subject:when  hearer:below.close", "when asks about a time")]
    [InlineData("leave.PST  subject:3SG  when:when  hearer:below.close", "time:when")]
    [InlineData("leave.PST  subject:3SG  time:what  hearer:below.close", "is time:when")]
    [InlineData("leave.PST  subject:3SG  duration:what  hearer:below.close", "for how long")]
    [InlineData("leave.PST  subject:who.PL  hearer:below.close", "a question word takes no glosses")]
    [InlineData("see.PST  subject:2SG  object:(house possessor:who)  hearer:below.close", "whose")]
    [InlineData("see.PST  subject:(and who 2SG)  hearer:below.close", "can't be joined")]
    [InlineData("be  subject:2SG  noun:who  hearer:below.close", "can't ask what its subject is")]
    [InlineData("be  subject:marta  adjective:tall.CMPR  standard:who  hearer:below.close", "standard")]
    [InlineData("be  subject:2SG  adjective:what  hearer:below.close", "isn't an adjective")]
    public void Parse_BadQuestions_SayWhy(string gloss, string message) =>
        Assert.Contains(message, Assert.Throws<ClauseFormatException>(() => ClauseFile.Parse($"x\n  {gloss}")).Message);

    [Theory]
    [InlineData("x\n  sleep subject:dog  hearer:below.close\n  if see.PST.Q subject:2SG", "can't be a question")]
    [InlineData("x\n  see.PST.Q subject:2SG  hearer:below.close\n  and sleep subject:dog", "can't be joined")]
    public void Parse_QuestionJoinedToAnotherClause_IsAnError(string text, string message) =>
        Assert.Contains(message, Assert.Throws<ClauseFormatException>(() => ClauseFile.Parse(text)).Message);
}
