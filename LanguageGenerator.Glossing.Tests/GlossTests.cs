using System.Text.RegularExpressions;
namespace LanguageGenerator.Glossing.Tests;

public partial class GlossTests
{
    //answers each numbered sentence in a request with whatever gloss answer gives it, and a request
    //for the cast with Cast, and records the requests. Throws on the request numbered failOn, counting
    //from 1, leaving out the cast
    private sealed partial class FakeModel(Func<string, int, string> answer, int? failOn = null) : IChatModel
    {
        public List<string> Requests { get; } = [];
        public List<string> Systems { get; } = [];
        public List<string> CastRequests { get; } = [];
        public string Name => "fake";

        public Task<ChatReply> Complete(string system, string user, CancellationToken cancellationToken = default)
        {
            if (system == GlossPrompt.CastSystem)
            {
                CastRequests.Add(user);
                return Task.FromResult(new ChatReply(Cast, new TokenUsage(50, 0, 10)));
            }
            Requests.Add(user);
            Systems.Add(system);
            if (Requests.Count == failOn)
            {
                throw new ChatModelException("The server went away.");
            }
            var reply = string.Join("\n", Numbered().Matches(user).Select(m => $"[{m.Groups[1].Value}] {m.Groups[2].Value}\n{answer(m.Groups[2].Value, Requests.Count)}"));
            return Task.FromResult(new ChatReply(reply, new TokenUsage(100, 10, 20)));
        }

        [GeneratedRegex(@"^\[(\d+)\] (.*)$", RegexOptions.Multiline)]
        private static partial Regex Numbered();
    }

    //a gloss for sentences like "The dog slept.": the noun, then the verb
    private static string Good(string sentence)
    {
        var words = sentence.TrimEnd('.').ToLowerInvariant().Split(' ');
        return $"{sentence}\n  sleep.PST  subject:{words[1]}  hearer:equal.distant";
    }

    private static readonly string Text = "The dog slept. The cat slept. The bird slept. The fish slept. The wolf slept.";

    //the cast the fakes judge every text to have
    private const string Cast = "the narrator to the reader: equal.distant, a story told to a stranger";

    //gives these replies to requests in turn, and records the requests, answering a request for the
    //cast with Cast
    private sealed class ScriptedModel(params string[] replies) : IChatModel
    {
        public List<string> Requests { get; } = [];
        public string Name => "fake";

        public Task<ChatReply> Complete(string system, string user, CancellationToken cancellationToken = default)
        {
            if (system == GlossPrompt.CastSystem)
            {
                return Task.FromResult(new ChatReply(Cast, new TokenUsage(50, 0, 10)));
            }
            Requests.Add(user);
            return Task.FromResult(new ChatReply(replies[Requests.Count - 1], new TokenUsage(100, 0, 20)));
        }
    }

    private static IReadOnlyList<ClauseFile.Entry> Clauses(params string[] nouns) =>
        ClauseFile.Parse(string.Join("\n", nouns.Select(n => $"the {n} slept\n  sleep.PST  subject:{n}  hearer:equal.distant")));

    private static readonly NounList NoNouns = NounList.None;

    //a noun file that says only what these nouns name, with no names in it
    private static NounList Known(Dictionary<string, SemanticClass> classes) => new(classes, new Dictionary<string, Pronunciation>(), new Dictionary<string, Formation>());

    [Fact]
    public async Task ClassifyNouns_TagsWhatTheModelListsAndTheRestAreThings()
    {
        var model = new ScriptedModel("widow F\nmiller HUM");

        var result = await new Glosser(model).ClassifyNouns(Clauses("widow", "miller", "river"), NoNouns);

        Assert.Null(result.Error);
        Assert.Equal(SemanticClass.Female, result.Nouns.Classes["widow"]);
        Assert.Equal(SemanticClass.Human, result.Nouns.Classes["miller"]);
        Assert.Equal(SemanticClass.Thing, result.Nouns.Classes["river"]);
        Assert.Contains("widow: the widow slept", model.Requests[0]);
    }

    [Fact]
    public async Task ClassifyNouns_KnownNouns_AreKeptAndNotAskedAbout()
    {
        var model = new ScriptedModel("miller HUM");
        var known = Known(new Dictionary<string, SemanticClass> { ["widow"] = SemanticClass.Male, ["old"] = SemanticClass.Thing });

        var result = await new Glosser(model).ClassifyNouns(Clauses("widow", "miller"), known);

        Assert.DoesNotContain("widow", model.Requests[0]);
        Assert.Equal(SemanticClass.Male, result.Nouns.Classes["widow"]);
        Assert.Equal(SemanticClass.Human, result.Nouns.Classes["miller"]);
        Assert.Contains("old", result.Nouns.Classes.Keys);
    }

    [Fact]
    public async Task ClassifyNouns_NothingNew_AsksNothing()
    {
        var model = new ScriptedModel();
        var known = Known(new Dictionary<string, SemanticClass> { ["widow"] = SemanticClass.Female });

        var result = await new Glosser(model).ClassifyNouns(Clauses("widow"), known);

        Assert.Empty(model.Requests);
        Assert.Equal(known, result.Nouns);
    }

    [Fact]
    public async Task ClassifyNouns_None_MeansThingsAndFences_AreIgnored()
    {
        Assert.Equal(SemanticClass.Thing, (await new Glosser(new ScriptedModel("NONE")).ClassifyNouns(Clauses("river"), NoNouns)).Nouns.Classes["river"]);
        Assert.Equal(SemanticClass.Female, (await new Glosser(new ScriptedModel("```\nwidow F\n```")).ClassifyNouns(Clauses("widow"), NoNouns)).Nouns.Classes["widow"]);
    }

    [Theory]
    [InlineData("widow WOMAN")]
    [InlineData("widow is female")]
    [InlineData("river THING\nsomeone F")]
    public async Task ClassifyNouns_ABadReply_IsRetriedWithWhatsWrong(string bad)
    {
        var model = new ScriptedModel(bad, "widow F");

        var result = await new Glosser(model).ClassifyNouns(Clauses("widow", "river"), NoNouns);

        Assert.Null(result.Error);
        Assert.Equal(2, model.Requests.Count);
        Assert.Contains(bad, model.Requests[1]);
        Assert.Equal(SemanticClass.Female, result.Nouns.Classes["widow"]);
    }

    [Fact]
    public async Task ClassifyNouns_AName_KeepsItsCapitalAndHowItsSaid()
    {
        var model = new ScriptedModel("Marta F /ˈmɑɹtə/\nriver THING");

        var result = await new Glosser(model).ClassifyNouns(Clauses("Marta", "river"), NoNouns);

        Assert.Null(result.Error);
        Assert.Equal(SemanticClass.Female, result.Nouns.Classes["Marta"]);
        Assert.Equal("/ˈmɑɹtə/", result.Nouns.Pronunciations["Marta"].Written);
        Assert.Contains("Marta: the Marta slept", model.Requests[0]);
    }

    //a name left out would be said as nothing, so unlike a noun it can't default to a thing
    [Theory]
    [InlineData("river THING")]
    [InlineData("Marta F\nriver THING")]
    public async Task ClassifyNouns_ANameWithoutHowItsSaid_IsRetried(string bad)
    {
        var model = new ScriptedModel(bad, "Marta F /ˈmɑɹtə/");

        var result = await new Glosser(model).ClassifyNouns(Clauses("Marta", "river"), NoNouns);

        Assert.Null(result.Error);
        Assert.Equal(2, model.Requests.Count);
        Assert.Equal("/ˈmɑɹtə/", result.Nouns.Pronunciations["Marta"].Written);
    }

    [Fact]
    public async Task ClassifyNouns_RepliesThatNeverParse_GiveUpAndKeepWhatWasKnown()
    {
        var known = Known(new Dictionary<string, SemanticClass> { ["king"] = SemanticClass.Male });

        var result = await new Glosser(new ScriptedModel("what", "what", "what"), retries: 2).ClassifyNouns(Clauses("widow"), known);

        Assert.NotNull(result.Error);
        Assert.Equal(known, result.Nouns);
    }

    private static IReadOnlyList<ClauseFile.Entry> VerbClauses(params string[] verbs) =>
        ClauseFile.Parse(string.Join("\n", verbs.Select(v => $"marta did it\n  {v}.PST  subject:marta  hearer:equal.distant")));

    [Fact]
    public async Task ClassifyVerbs_TagsWhatTheModelListsAndTheRestHaveNoClass()
    {
        var model = new ScriptedModel("like EMO");
        var known = new Dictionary<string, VerbClass> { ["know"] = new(Experience.Cognition, null, false) };

        var result = await new Glosser(model).ClassifyVerbs(VerbClauses("like", "walk", "know"), known);

        Assert.Null(result.Error);
        Assert.Equal(new VerbClass(Experience.Emotion, null, false), result.Verbs["like"]);
        Assert.Equal(new VerbClass(null, null, false), result.Verbs["walk"]);
        Assert.Equal(new VerbClass(Experience.Cognition, null, false), result.Verbs["know"]);
        Assert.DoesNotContain("know", model.Requests[0]);
    }

    [Theory]
    [InlineData("like")]
    [InlineData("like FEEL")]
    [InlineData("run EMO")]
    public async Task ClassifyVerbs_ABadReply_IsRetriedWithWhatsWrong(string bad)
    {
        var model = new ScriptedModel(bad, "like EMO");

        var result = await new Glosser(model).ClassifyVerbs(VerbClauses("like", "walk"), new Dictionary<string, VerbClass>());

        Assert.Equal(2, model.Requests.Count);
        Assert.Contains(bad, model.Requests[1]);
        Assert.Equal(new VerbClass(Experience.Emotion, null, false), result.Verbs["like"]);
    }

    [Fact]
    public void VerbPrompt_ShowsEveryTag()
    {
        Assert.All(VerbFile.TagNames, tag => Assert.Contains(tag, GlossPrompt.VerbSystem));
    }

    [Fact]
    public void NounPrompt_ShowsEveryTagButThing()
    {
        Assert.All(NounFile.TagNames.Where(t => t != "THING"), tag => Assert.Contains(tag, GlossPrompt.NounSystem));
    }

    [Fact]
    public void Sentences_SplitAtSentenceEndsAndParagraphs()
    {
        Assert.Equal(["The dog slept.", "Did the cat run?", "\"Yes,\" she said.", "\"It ran!\"", "Then", "A new paragraph"],
            Glosser.Sentences("The dog slept.  Did the cat run?\n\"Yes,\" she said. \"It ran!\" Then\n\n  A new\nparagraph"));
    }

    [Fact]
    public void Prompt_DescribesEveryRoleAndFeatureTheFormatHas()
    {
        var prompt = GlossPrompt.System;

        Assert.All(ClauseFile.RoleNames, role => Assert.Contains(role, prompt));
        Assert.All(ClauseFile.ValuesOf<Tense>().Concat<Grammeme>(ClauseFile.ValuesOf<Viewpoint>()).Concat(ClauseFile.ValuesOf<Polarity>()).Concat(ClauseFile.ValuesOf<Number>()).Concat(ClauseFile.ValuesOf<Modality>()),
            value => Assert.Contains($"{value.Gloss} ({value.Name.ToLowerInvariant()})", prompt));
    }

    [Fact]
    public void Prompt_SaysHowToGiveCommandsAndNotToDropModals()
    {
        Assert.Contains(".IMP", GlossPrompt.System);
        Assert.Contains("Never drop a modal", GlossPrompt.System);
    }

    [Fact]
    public void Prompt_ItsOwnExamples_Parse()
    {
        //an English line and the gloss indented under it, at the top level or inside a rule, taking
        //only a clause's first line, which parses on its own
        var examples = Regex.Matches(GlossPrompt.System, @"^( {2,})(\S.*)\n\1 {2}(\S.*)$", RegexOptions.Multiline);

        Assert.Contains(examples, m => m.Groups[3].Value.Contains(".OBLIG"));
        Assert.Contains(examples, m => m.Groups[3].Value.Contains("hearer:"));
        Assert.All(examples, m => Assert.Single(ClauseFile.Parse($"{m.Groups[2].Value}\n  {Heard(m.Groups[3].Value.TrimEnd('\r'))}")));
    }

    /*
      an example's line with the hearer the prompt leaves out to keep it short: last on the line,
      and last in each quote that has none, since a quote has a hearer of its own
     */
    private static string Heard(string line)
    {
        const string Hearer = "  hearer:equal.distant";
        var quoted = Regex.Replace(line, @"quote:\[((?:[^\[\]]|\[(?:[^\[\]]|\[[^\[\]]*\])*\])*)\]",
            m => m.Groups[1].Value.Contains("hearer:") ? m.Value : $"quote:[{m.Groups[1].Value}{Hearer}]");
        return Regex.Replace(quoted, @"\[[^\]]*\]|\([^)]*\)", "").Contains("hearer:") ? quoted : quoted + Hearer;
    }

    [Fact]
    public async Task Gloss_SentencesInBatches_WritesAFileThatParses()
    {
        var model = new FakeModel((s, _) => Good(s));

        var result = await new Glosser(model, batchSize: 2).Gloss(Text, null, again: false);

        Assert.Equal(3, model.Requests.Count);
        Assert.Equal(5, ClauseFile.Parse(result.Text).Count);
        Assert.Equal(5, result.Text.Split('\n').Count(l => l.StartsWith(Glosser.SentenceMarker)));
        //three batches and the cast
        Assert.Equal(new TokenUsage(350, 30, 70), result.Usage);
        Assert.Null(result.Error);
    }

    [Fact]
    public async Task Gloss_AGlossThatDoesntParse_IsSentBackAloneWithTheError()
    {
        var model = new FakeModel((s, request) => s.Contains("cat") && request == 1 ? $"{s}\n  sleep.PAST  subject:cat" : Good(s));

        var result = await new Glosser(model).Gloss(Text, null, again: false);

        Assert.Equal(2, model.Requests.Count);
        Assert.Contains("Did you mean PST", model.Requests[1]);
        Assert.Contains("[1] The cat slept.", model.Requests[1]);
        Assert.DoesNotContain("The dog slept.", model.Requests[1].Split("These glosses")[1]);
        Assert.Equal(5, ClauseFile.Parse(result.Text).Count);
        Assert.Equal(0, result.Failed);
    }

    [Fact]
    public async Task Gloss_AGlossThatNeverParses_IsLeftAsAComment()
    {
        var model = new FakeModel((s, _) => s.Contains("cat") ? $"{s}\n  sleep.PAST  subject:cat" : Good(s));

        var result = await new Glosser(model, retries: 2).Gloss(Text, null, again: false);

        Assert.Equal(3, model.Requests.Count);
        Assert.Equal(1, result.Failed);
        Assert.Contains($"{Glosser.CouldNotGloss} (Line 2:", result.Text);
        Assert.Equal(4, ClauseFile.Parse(result.Text).Count);
    }

    [Fact]
    public async Task Gloss_AnAnswerLeftOut_IsAskedForAgain()
    {
        var model = new FakeModel((s, request) => s.Contains("bird") && request == 1 ? "" : Good(s));

        var result = await new Glosser(model).Gloss(Text, null, again: false);

        Assert.Equal(2, model.Requests.Count);
        Assert.Contains("no gloss", model.Requests[1]);
        Assert.Equal(5, ClauseFile.Parse(result.Text).Count);
    }

    [Fact]
    public async Task Gloss_ASentenceThatCantBeExpressed_IsKeptAsSuch()
    {
        var model = new FakeModel((s, _) => s.EndsWith('?') ? $"{GlossPrompt.CantExpress} (question): {s}" : Good(s));

        var result = await new Glosser(model).Gloss("The dog slept. Where did it sleep?", null, again: false);

        Assert.Single(model.Requests);
        Assert.Equal(1, result.Unexpressible);
        Assert.Single(ClauseFile.Parse(result.Text));
    }

    [Fact]
    public async Task Gloss_AgainWithTheEarlierOutput_SendsOnlyWhatsNewOrFailed()
    {
        var edited = "the dog slept soundly\n  sleep.PST.PFV  subject:dog  hearer:equal.distant";
        var previous = $"# header\n\n{Glosser.SentenceMarker}The dog slept.\n{edited}\n\n{Glosser.SentenceMarker}The cat slept.\n{Glosser.CouldNotGloss} (whatever)\n";
        var model = new FakeModel((s, _) => Good(s));

        var result = await new Glosser(model).Gloss("The dog slept. The cat slept. The bird slept.", previous, again: false);

        var asked = Assert.Single(model.Requests).Split("Gloss these:")[1];
        Assert.DoesNotContain("dog", asked);
        Assert.Contains("[1] The cat slept.", asked);
        Assert.Contains("[2] The bird slept.", asked);
        Assert.Contains(edited, result.Text);
        Assert.Equal(1, result.Reused);
    }

    [Fact]
    public async Task Gloss_EveryBatch_SeesTheWholeTextAndItsCast()
    {
        var model = new FakeModel((s, _) => Good(s));

        await new Glosser(model, batchSize: 2).Gloss(Text, null, again: false);

        Assert.Equal(3, model.Systems.Count);
        Assert.All(model.Systems, s =>
        {
            Assert.StartsWith(GlossPrompt.System, s);
            Assert.Contains(Text, s);
            Assert.Contains(Cast, s);
        });
    }

    [Fact]
    public async Task Gloss_TheCast_IsJudgedOnceAndKeptAtTheTop()
    {
        var model = new FakeModel((s, _) => Good(s));

        var result = await new Glosser(model, batchSize: 1).Gloss(Text, null, again: false);

        Assert.Single(model.CastRequests);
        Assert.Equal([Cast], Glosser.Cast(result.Text));
        Assert.True(result.Text.IndexOf(Glosser.CastMarker) < result.Text.IndexOf(Glosser.SentenceMarker));
        Assert.Equal(5, ClauseFile.Parse(result.Text).Count);
    }

    [Fact]
    public async Task Gloss_AgainWithACast_KeepsItAndWithoutOne_JudgesItAgain()
    {
        var first = await new Glosser(new FakeModel((s, _) => Good(s))).Gloss(Text, null, again: false);
        var edited = first.Text.Replace(Cast, "the narrator to the reader: below.close, told to a child");
        var keeping = new FakeModel((s, _) => Good(s));
        var judging = new FakeModel((s, _) => Good(s));

        var kept = await new Glosser(keeping).Gloss(Text, edited, again: false);
        await new Glosser(judging).Gloss(Text, string.Join("\n", edited.Split('\n').Where(l => !l.StartsWith("# "))), again: false);

        Assert.Empty(keeping.CastRequests);
        Assert.Equal(["the narrator to the reader: below.close, told to a child"], Glosser.Cast(kept.Text));
        Assert.Single(judging.CastRequests);
    }

    [Theory]
    [InlineData("", "no cast")]
    [InlineData("the old woman to the stranger: polite", "says no standing")]
    public void ReadCast_UnusableReplies_SayWhy(string reply, string message)
    {
        Assert.Contains(message, Glosser.ReadCast(reply, out _));
    }

    [Fact]
    public void ReadCast_WhoSpeaksOfWhom_IsReadBesideWhoSpeaksToWhom()
    {
        Assert.Null(Glosser.ReadCast("the knight to the queen: below.distant, she rules\nthe knight of the queen: above.distant, she rules", out var cast));
        Assert.Equal(["the knight to the queen: below.distant, she rules", "the knight of the queen: above.distant, she rules"], cast);
    }

    [Fact]
    public void Prompt_SaysToWriteAStandingForWhoeversSpokenOf()
    {
        Assert.Contains("standing:", GlossPrompt.System);
        Assert.Contains("speaker of person", GlossPrompt.CastSystem);
    }

    [Fact]
    public async Task Gloss_ARequestThatFails_KeepsWhatWasDoneForTheNextRun()
    {
        var failing = new FakeModel((s, _) => Good(s), failOn: 2);

        var partial = await new Glosser(failing, batchSize: 2).Gloss(Text, null, again: false);

        Assert.IsType<ChatModelException>(partial.Error);
        Assert.Equal(3, partial.Missing);
        Assert.Equal(2, ClauseFile.Parse(partial.Text).Count);

        var model = new FakeModel((s, _) => Good(s));
        var result = await new Glosser(model, batchSize: 10).Gloss(Text, partial.Text, again: false);
        Assert.Single(model.Requests);
        Assert.Equal(2, result.Reused);
        Assert.Equal(5, ClauseFile.Parse(result.Text).Count);
    }

    //an earlier output of Text, its glosses and its cast told apart from the ones the fakes give
    private const string EarlierCast = "the narrator to the reader: below.close, told to a child";

    private static async Task<string> Earlier()
    {
        var first = await new Glosser(new FakeModel((s, _) => Good(s).Replace("sleep.PST", "sleep.FUT"))).Gloss(Text, null, again: false);
        return first.Text.Replace(Cast, EarlierCast);
    }

    [Fact]
    public async Task Gloss_Again_GlossesEverythingAfresh()
    {
        var model = new FakeModel((s, _) => Good(s));

        var result = await new Glosser(model).Gloss(Text, await Earlier(), again: true);

        Assert.DoesNotContain("sleep.FUT", result.Text);
        Assert.Equal([Cast], Glosser.Cast(result.Text));
        Assert.Equal(0, result.Reused);
    }

    [Fact]
    public async Task Gloss_AgainFailingPartway_KeepsTheEarlierGlossesOfTheRest()
    {
        var failing = new FakeModel((s, _) => Good(s), failOn: 2);

        var result = await new Glosser(failing, batchSize: 2).Gloss(Text, await Earlier(), again: true);

        Assert.IsType<ChatModelException>(result.Error);
        Assert.True(result.Advanced);
        Assert.Equal((3, 0), (result.Reused, result.Missing));
        Assert.Equal(2, result.Text.Split("sleep.PST").Length - 1);
        Assert.Equal(3, result.Text.Split("sleep.FUT").Length - 1);
    }

    //the cast was judged afresh before the failure, but the glosses that are kept followed the earlier one
    [Fact]
    public async Task Gloss_AgainFailingBeforeAnyGloss_ChangesNothing()
    {
        var failing = new FakeModel((s, _) => Good(s), failOn: 1);
        var earlier = await Earlier();

        var result = await new Glosser(failing).Gloss(Text, earlier, again: true);

        Assert.False(result.Advanced);
        Assert.Equal(earlier, result.Text);
        Assert.Equal([EarlierCast], Glosser.Cast(result.Text));
    }

    //with no cast before, the one just judged is worth keeping
    [Fact]
    public async Task Gloss_FailingAfterTheFirstCast_KeepsTheCast()
    {
        var result = await new Glosser(new FakeModel((s, _) => Good(s), failOn: 1)).Gloss(Text, null, again: false);

        Assert.True(result.Advanced);
        Assert.Equal([Cast], Glosser.Cast(result.Text));
    }

    [Theory]
    [InlineData("", "no gloss")]
    [InlineData("the dog slept", "needs an indented clause")]
    [InlineData("# just a comment", "no clauses")]
    [InlineData("x\n  sleep subject:dog\n# > sneaky", "can't start with")]
    public void Check_UnusableGlosses_SayWhy(string block, string message)
    {
        Assert.Contains(message, Glosser.Check(block));
    }

    [Fact]
    public void Numbered_ReadsBlocksByNumber_IgnoringFencesAndBlankEdges()
    {
        var answers = Glosser.Numbered("Sure!\n```\n[2] B slept.\n\nb\n  sleep subject:b\n\n[1]  A slept.  \na\n  sleep subject:a\n```\n");

        Assert.Equal(new Glosser.Answer("B slept.", "b\n  sleep subject:b"), answers[2]);
        Assert.Equal(new Glosser.Answer("A slept.", "a\n  sleep subject:a"), answers[1]);
    }

    //a reply that splits the first sentence in two and drops the last, so that the other answers are
    //each a sentence late, and then one that has them right
    [Fact]
    public async Task Gloss_AnswersOutOfStep_AreSentBackAndNotKept()
    {
        var shifted = "[1] The dog slept.\nthe dog slept\n  sleep.PST  subject:dog  hearer:equal.distant\n[2] The dog slept.\nit slept\n  sleep.PST  subject:3SG.N  hearer:equal.distant\n[3] The cat slept.\n" + Good("The cat slept.");
        var fixedReply = "[1] The cat slept.\n" + Good("The cat slept.") + "\n[2] The bird slept.\n" + Good("The bird slept.");
        var model = new ScriptedModel(shifted, fixedReply);

        var result = await new Glosser(model).Gloss("The dog slept. The cat slept. The bird slept.", null, again: false);

        Assert.Equal(2, model.Requests.Count);
        Assert.Contains("repeated \"The dog slept.\", not its own sentence", model.Requests[1]);
        Assert.Contains("[1] The cat slept.", model.Requests[1]);
        Assert.Contains("[2] The bird slept.", model.Requests[1]);
        Assert.Equal(["dog", "cat", "bird"], ClauseFile.Parse(result.Text).Select(e => e.Utterance is { Value: Message { Content.Value: Sentence { Value: Clause { Event.Subject.Value: NounPhrase n } } } } ? n.Head.Meaning : ""));
    }

    [Fact]
    public async Task Gloss_AnAnswerThatDoesntRepeatItsSentence_IsSentBack()
    {
        var model = new ScriptedModel("[1]\n" + Good("The dog slept."), "[1] The dog slept.\n" + Good("The dog slept."));

        var result = await new Glosser(model).Gloss("The dog slept.", null, again: false);

        Assert.Equal(2, model.Requests.Count);
        Assert.Contains("didn't repeat its sentence", model.Requests[1]);
        Assert.Single(ClauseFile.Parse(result.Text));
    }

    [Fact]
    public async Task Gloss_ARepeatWithOtherQuotesAndCase_StillLinesUp()
    {
        var model = new ScriptedModel("[1] you're late, she says\n" + Good("The dog slept."));

        await new Glosser(model).Gloss("\"You're late,\" she says.", null, again: false);

        Assert.Single(model.Requests);
    }
}
