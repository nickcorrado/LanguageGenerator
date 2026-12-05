using static LanguageGenerator.Tests.Clauses;
using static LanguageGenerator.Tests.Sentences;

namespace LanguageGenerator.Tests;

//who feels or perceives something, which some languages mark as other than the subject, as Spanish me gusta 'to me pleases' does
public class ExperiencerTests
{
    private static Sentence Parsed(string gloss) => Stated(Assert.Single(ClauseFile.Parse($"x\n  {gloss}  hearer:below.close")).Utterance);

    private static ClauseFormatException Error(string gloss) => Assert.Throws<ClauseFormatException>(() => ClauseFile.Parse($"x\n  {gloss}  hearer:below.close"));

    private static Rendering Say(Language language, string gloss) => Syntax.Realize(language, Assert.Single(ClauseFile.Parse($"x\n  {gloss}  hearer:below.close")).Utterance, "x");

    private static IReadOnlyList<string> Roots(Rendering sentence) => [.. sentence.Words.Select(w => w.Word.Root?.Meaning).OfType<string>()];

    //the glosses of a word and the clitics said with it, as a case can be
    private static IReadOnlyList<string> Glosses(Rendering sentence, RenderedWord word) =>
        [.. sentence.Words.Where(w => w.Group == word.Group).SelectMany(w => w.Gloss.Split('-', '.', '=', '[', ']'))];

    //verbs of emotion, for a language to invert one of
    private static readonly string[] Emotions = ["like", "love", "fear", "hate", "enjoy", "admire"];

    /*
      languages that invert many verbs, each with an emotion verb it inverts and its verbs classified.
      A language with none of them inverted is left out, which with many inverted is rare
     */
    private static IEnumerable<(Language Language, string Verb)> Inverting(Func<LanguageSpec, LanguageSpec> fix)
    {
        foreach (var seed in Enumerable.Range(0, 10))
        {
            var language = Generator.Generate(seed, fix(LanguageSpec.Free.Fix(Settings.Inversion, Inversion.Many)));
            language.Lexicon.ClassifyVerbs(Emotions.ToDictionary(v => v, _ => new VerbClass(Experience.Emotion, null, false)));
            language.Lexicon.ClassifyVerbs(new Dictionary<string, VerbClass> { ["want"] = new(Experience.Desire, null, false) });
            if (Emotions.FirstOrDefault(v => language.Experiencers.Inverts(v, new VerbClass(Experience.Emotion, null, false))) is { } verb)
            {
                yield return (language, verb);
            }
        }
    }

    [Fact]
    public void Parse_VerbFile_TagsAVerbOfFeelingAndListsTheRest()
    {
        var verbs = VerbFile.Parse("# verbs\nlike EMO\nWant DESID\nknow COG\nsee PERC\nwalk\n");

        Assert.Equal(Experience.Emotion, verbs["like"].Experience);
        Assert.Equal(Experience.Desire, verbs["want"].Experience);
        Assert.Equal(Experience.Cognition, verbs["know"].Experience);
        Assert.Equal(Experience.Perception, verbs["see"].Experience);
        Assert.Null(verbs["walk"].Experience);
        Assert.Equal(verbs, VerbFile.Parse(VerbFile.Write(verbs)));
    }

    [Theory]
    [InlineData("like EMO\nlike COG", "'like' is listed as both EMO and COG")]
    [InlineData("like EMO\nlike", "'like' is listed as both EMO and no tag")]
    [InlineData("like FEEL", "'FEEL' isn't a tag")]
    [InlineData("like EMO COG", "gives two kinds of feeling")]
    [InlineData("turn ALT.MID ALT.LOW", "gives two places on Haspelmath's scale")]
    [InlineData("turn ALT", "'ALT' isn't a tag")]
    [InlineData("learn COG ALT.HIGH\nlearn COG", "'learn' is listed as both COG ALT.HIGH and COG")]
    public void Parse_VerbFileMistakes_SayWhat(string text, string message)
    {
        Assert.Contains(message, Assert.Throws<ClauseFormatException>(() => VerbFile.Parse(text)).Message);
    }

    [Fact]
    public void ClassifyVerbs_AVerbAlreadyClassifiedOtherwise_IsRefused()
    {
        var lexicon = new Lexicon((meaning, _) => new Root([], meaning, null));
        lexicon.ClassifyVerbs(new Dictionary<string, VerbClass> { ["like"] = new(Experience.Emotion, null, false) });

        Assert.Throws<ArgumentException>(() => lexicon.ClassifyVerbs(new Dictionary<string, VerbClass> { ["like"] = new(Experience.Cognition, null, false) }));
        Assert.Equal(new VerbClass(Experience.Emotion, null, false), lexicon.VerbClassOf("like"));
        Assert.Null(lexicon.VerbClassOf("walk"));
    }

    [Fact]
    public void Inverts_DependsOnTheInversionAndTheVerbsClass()
    {
        var verbs = Enumerable.Range(0, 200).Select(i => $"verb{i}").ToList();
        foreach (var experience in Enum.GetValues<Experience>())
        {
            var meaning = new VerbClass(experience, null, false);
            Experiencers With(Inversion inversion) => new(ExperiencerMarking.Recipient, inversion, 7);

            Assert.DoesNotContain(verbs, v => With(Inversion.None).Inverts(v, meaning));
            Assert.DoesNotContain(verbs, v => With(Inversion.Many).Inverts(v, new VerbClass(null, null, false)) || With(Inversion.Many).Inverts(v, null));
            //a verb a language with some inverts, one with many does too
            Assert.All(verbs.Where(v => With(Inversion.Some).Inverts(v, meaning)), v => Assert.True(With(Inversion.Many).Inverts(v, meaning)));
        }
    }

    [Theory]
    [InlineData(ExperiencerMarking.Recipient, Role.Recipient)]
    [InlineData(ExperiencerMarking.Location, Role.Location)]
    [InlineData(ExperiencerMarking.Possessor, Role.Possessor)]
    [InlineData(ExperiencerMarking.Object, Role.DirectObject)]
    public void Generate_ExperiencerMarkingFixed_MarksExperiencersAsThatRole(ExperiencerMarking marking, Role role)
    {
        Assert.All(Enumerable.Range(0, 5).Select(seed => Generator.Generate(seed, LanguageSpec.Free.Fix(Settings.ExperiencerMarking, marking))), l =>
        {
            Assert.Equal(marking, l.Experiencers.Marking);
            Assert.Equal(l.RoleMarkers[role], l.RoleMarkers[Role.Experiencer]);
        });
    }

    [Fact]
    public void Realize_InvertedVerb_MarksItsExperiencerAsARecipientAndWhatsFeltAsASubject()
    {
        var languages = Inverting(s => s.Fix(Settings.ExperiencerMarking, ExperiencerMarking.Recipient).Fix(Settings.DropsSubjects, false)).ToList();

        Assert.NotEmpty(languages);
        Assert.All(languages, x =>
        {
            var (language, verb) = x;
            var sentence = Say(language, $"{verb}  subject:1SG  object:fish.DEF");
            var me = sentence.Words.Single(w => w.Gloss.Split('-', '.', '=', '[', ']').Contains("1SG") && w.Word.Root?.Meaning != verb);
            var fish = sentence.Words.Single(w => w.Word.Root?.Meaning == "fish");
            switch (language.RoleMarkers[Role.Recipient])
            {
                case { Adposition: { } to }:
                    Assert.Contains(sentence.Words, w => w.Word.Root == to.Lexeme.Root);
                    break;
                case { Case: { } dative }:
                    Assert.Contains(dative.Gloss, Glosses(sentence, me));
                    break;
            }
            //what's felt takes the case an intransitive subject does, not an object's
            if (language.RoleMarkers[Role.DirectObject].Case is { } objective && objective != language.RoleMarkers[Role.IntransitiveSubject].Case)
            {
                Assert.DoesNotContain(objective.Gloss, Glosses(sentence, fish));
            }
            //the experiencer goes where a subject does, before what's felt
            Assert.True(sentence.Words.ToList().IndexOf(me) < sentence.Words.ToList().IndexOf(fish));
        });
    }

    [Fact]
    public void Realize_InvertedVerbWithNothingFelt_HasNoSubject()
    {
        Assert.All(Inverting(s => s.Fix(Settings.DropsSubjects, false)), x =>
        {
            var (language, verb) = x;

            Assert.Equal(Roots(Say(language, $"{verb}  subject:1SG  object:3SG.N")).Count - 1, Roots(Say(language, $"{verb}  subject:1SG")).Count);
        });
    }

    [Theory]
    [InlineData("want  subject:1SG  object:[to  go  goal:home]")]
    [InlineData("know  subject:1SG  object:[that  sleep  subject:dog]")]
    [InlineData("sleep  subject:(man.DEF  relative:[{0}  subject:_  object:fish.DEF])")]
    [InlineData("{0}  subject:who  object:fish.DEF")]
    [InlineData("{0}  subject:nobody  object:fish.DEF")]
    public void Realize_InvertedVerbAnywhere_IsSaid(string gloss)
    {
        Assert.All(Inverting(s => s), x =>
        {
            x.Language.Lexicon.ClassifyVerbs(new Dictionary<string, VerbClass> { ["know"] = new(Experience.Cognition, null, false) });
            Assert.NotEmpty(Say(x.Language, string.Format(gloss, x.Verb)).Words);
        });
    }

    [Fact]
    public void Parse_AppearingsExperiencer_IsWhoItSeemsTo()
    {
        var appearing = Assert.IsType<Appearing>(PredicateOf<Being>(Parsed("seem  subject:3SG.N  adjective:strange  experiencer:1SG")).Copula.Value);

        Assert.Equal((Argument)(Pronoun)new FirstPerson(Number.Singular, null, null), appearing.Experiencer);
    }

    [Theory]
    [InlineData("like  subject:1SG  object:3SG.N  experiencer:2SG")]
    [InlineData("be  subject:dog  adjective:big  experiencer:1SG")]
    [InlineData("look  subject:dog  object:cat  experiencer:1SG")]
    public void Parse_ExperiencerOfAnythingButAppearing_IsRefused(string gloss)
    {
        Assert.Contains("Only seem and the verbs for how something seems to a sense take an experiencer:", Error(gloss).Message);
    }

    [Fact]
    public void Realize_AppearingsExperiencer_IsMarkedAsTheLanguageMarksExperiencers()
    {
        Assert.All(Enumerable.Range(0, 10).Select(seed => Generator.Generate(seed, LanguageSpec.Free.Fix(Settings.ExperiencerMarking, ExperiencerMarking.Recipient))), language =>
        {
            var sentence = Say(language, "seem  subject:dog  adjective:big  experiencer:cat");
            var cat = sentence.Words.Single(w => w.Word.Root?.Meaning == "cat");
            switch (language.RoleMarkers[Role.Recipient])
            {
                case { Adposition: { } to }:
                    Assert.Contains(sentence.Words, w => w.Word.Root == to.Lexeme.Root);
                    break;
                case { Case: { } dative }:
                    Assert.Contains(dative.Gloss, Glosses(sentence, cat));
                    break;
            }
        });
    }

    [Fact]
    public void Verbs_AreEachVerbOnceWithItsFirstSentence_InClausesInsideOthersToo()
    {
        var entries = ClauseFile.Parse("""
            she wants to go
              want  subject:3SG.F  object:[to  go]  hearer:below.close
            the man who likes fish sleeps
              sleep  subject:(man.DEF  relative:[like  subject:_  object:fish])  hearer:below.close
            she is old
              be  subject:3SG.F  adjective:old  hearer:below.close
            she wants it
              want  subject:3SG.F  object:3SG.N  hearer:below.close
            """);

        Assert.Equal([("want", "she wants to go"), ("go", "she wants to go"), ("sleep", "the man who likes fish sleeps"), ("like", "the man who likes fish sleeps")], ClauseFile.Verbs(entries));
    }
}
