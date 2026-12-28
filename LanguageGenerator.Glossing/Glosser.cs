using System.Text.RegularExpressions;

namespace LanguageGenerator.Glossing;

/// <summary>
/// Turns English text into a clause file, with a language model doing the glossing and ClauseFile
/// checking it.
/// </summary>
/*
  tokens go only where they're needed:
  - sentences go in batches, so the instructions are paid for once per batch, not per sentence
  - a sentence already glossed in an earlier output file is kept, so editing a text and glossing it
    again sends only what changed
  - a gloss that doesn't parse is sent back alone with the parser's error, not the whole batch

  Each sentence's clauses follow a "# > " comment quoting it, which is how a later run finds them.
  If a request fails partway, what was glossed before it is still returned, and the rest is left
  out, so the next run picks up where this one stopped. Glossing a text afresh, a sentence it didn't
  get to keeps its earlier gloss instead, so a failure never loses one.

  Every request has the whole text, and the cast, who speaks to whom and how they stand, and how
  each speaker regards whoever they speak of, judged once from it and kept at the top of the file
  as "# cast: " lines, so the same pair gets the same hearer: and standing: in every batch and on
  every run, until the cast is deleted to have it judged again
 */
public sealed partial class Glosser(IChatModel model, int batchSize = 20, int retries = 2)
{
    public const string SentenceMarker = "# > ";
    public const string CouldNotGloss = "# couldn't gloss";
    public const string CastMarker = "# cast: ";
    private const string CastHeading = "# The cast, judged once from the whole text, which every sentence's hearer: and standing: follow. Delete these lines to have it judged again.";

    /*
      Reused counts the sentences that keep an earlier gloss, and Missing the ones left out because a
      request failed with Error. Advanced is whether Text has anything new, a gloss or a cast: if a
      request failed before there was any, the earlier output is still the one to keep
     */
    public record Result(string Text, TokenUsage Usage, int Sentences, int Reused, int Unexpressible, int Failed, int Missing, bool Advanced, Exception? Error);

    //again glosses every sentence and judges the cast afresh, where the earlier output's are otherwise kept
    public async Task<Result> Gloss(string english, string? previousOutput, bool again, Action<string>? progress = null, CancellationToken cancellationToken = default)
    {
        var sentences = Sentences(english);
        var earlier = previousOutput is null ? [] : Blocks(previousOutput);
        IReadOnlyList<string> earlierCast = previousOutput is null ? [] : Cast(previousOutput);
        var cast = again ? [] : earlierCast;
        var glossed = new Dictionary<string, string>();
        var usage = TokenUsage.None;

        //each distinct sentence still to gloss, in order
        var pending = sentences.Select((s, i) => (Rendering: s, Index: i))
            .Where(p => again || !earlier.ContainsKey(p.Rendering))
            .DistinctBy(p => p.Rendering)
            .ToList();

        Exception? interrupted = null;
        try
        {
            if (cast.Count == 0)
            {
                progress?.Invoke("Judging who speaks to whom...");
                (cast, var judging) = await JudgeCast(english, cancellationToken);
                usage += judging;
            }
            var system = GlossPrompt.For(english, cast);
            foreach (var batch in pending.Chunk(batchSize))
            {
                progress?.Invoke($"Glossing sentences {batch[0].Index + 1}-{batch[^1].Index + 1} of {sentences.Count}...");
                usage += await GlossBatch(system, [.. batch.Select(b => b.Rendering)], glossed, progress, cancellationToken);
            }
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            interrupted = e;
        }

        //with nothing glossed by a new cast, the earlier glosses keep the one they followed
        if (interrupted is not null && glossed.Count == 0 && earlierCast.Count > 0)
        {
            cast = earlierCast;
        }
        var blocks = sentences.Where(s => glossed.ContainsKey(s) || earlier.ContainsKey(s))
            .Select(s => (Rendering: s, Block: glossed.TryGetValue(s, out var g) ? g : earlier[s])).ToList();
        var castLines = cast.Count == 0 ? "" : string.Join("\n", [CastHeading, .. cast.Select(c => CastMarker + c)]) + "\n\n";
        var text = castLines + string.Join("\n\n", blocks.Select(b => $"{SentenceMarker}{b.Rendering}\n{b.Block}")) + "\n";
        return new Result(text, usage, sentences.Count,
            Reused: sentences.Count(s => !glossed.ContainsKey(s) && earlier.ContainsKey(s)),
            Unexpressible: blocks.Count(b => b.Block.StartsWith(GlossPrompt.CantExpress)),
            Failed: blocks.Count(b => b.Block.StartsWith(CouldNotGloss)),
            Missing: sentences.Count - blocks.Count,
            Advanced: glossed.Count > 0 || !cast.SequenceEqual(earlierCast),
            interrupted);
    }

    //Error is what stopped it, and then Nouns is only what was already known
    public record NounResult(NounList Nouns, TokenUsage Usage, int Asked, Exception? Error);

    /*
      a noun file for these clauses: everything in known, which is kept so that a word's class can't
      change from one run to the next, and the nouns it doesn't have yet. A noun the model leaves out
      is a thing, but a reply that leaves out a name is retried, since only the model can say how a
      name is said
     */
    public async Task<NounResult> ClassifyNouns(IEnumerable<ClauseFile.Entry> clauses, NounList known,
        Action<string>? progress = null, CancellationToken cancellationToken = default)
    {
        var classes = new Dictionary<string, SemanticClass>(known.Classes);
        var pronunciations = new Dictionary<string, Pronunciation>(known.Pronunciations);
        var formations = new Dictionary<string, Formation>(known.Formations);
        var usage = TokenUsage.None;
        var pending = ClauseVocabulary.Nouns(clauses).Where(n => !known.Classes.ContainsKey(n.Noun)).ToList();
        if (pending.Count == 0)
        {
            return new NounResult(known, usage, 0, null);
        }

        progress?.Invoke($"Sorting {pending.Count} nouns...");
        try
        {
            var request = GlossPrompt.Nouns(pending);
            for (int round = 0; ; round++)
            {
                var reply = await model.Complete(GlossPrompt.NounSystem, request, cancellationToken);
                usage += reply.Usage;
                var error = ReadNouns(reply.Text, pending, out var classified);
                if (error is null)
                {
                    foreach (var (noun, _) in pending)
                    {
                        classes[noun] = classified.Classes.GetValueOrDefault(noun, SemanticClass.Thing);
                        if (classified.Pronunciations.TryGetValue(noun, out var said))
                        {
                            pronunciations[noun] = said;
                        }
                        if (classified.Formations.TryGetValue(noun, out var formation))
                        {
                            formations[noun] = formation;
                        }
                    }
                    return new NounResult(new(classes, pronunciations, formations), usage, pending.Count, null);
                }
                if (round >= retries)
                {
                    throw new ChatModelException($"The nouns couldn't be sorted: {error}");
                }
                progress?.Invoke("Retrying the nouns...");
                request = GlossPrompt.NounRetry(pending, reply.Text, error);
            }
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            return new NounResult(known, usage, pending.Count, e);
        }
    }

    //Error is what stopped it, and then Verbs is only what was already known
    public record VerbResult(IReadOnlyDictionary<string, VerbClass> Verbs, TokenUsage Usage, int Asked, Exception? Error);

    /*
      a verb file for these clauses, as ClassifyNouns makes a noun file: everything in known, which is
      kept, and the verbs it doesn't have yet. A verb the model leaves out has no class
     */
    public async Task<VerbResult> ClassifyVerbs(IEnumerable<ClauseFile.Entry> clauses, IReadOnlyDictionary<string, VerbClass> known,
        Action<string>? progress = null, CancellationToken cancellationToken = default)
    {
        var verbs = new Dictionary<string, VerbClass>(known);
        var usage = TokenUsage.None;
        var pending = ClauseVocabulary.Verbs(clauses).Where(v => !known.ContainsKey(v.Verb)).ToList();
        if (pending.Count == 0)
        {
            return new VerbResult(verbs, usage, 0, null);
        }

        progress?.Invoke($"Sorting {pending.Count} verbs...");
        try
        {
            var request = GlossPrompt.Verbs(pending);
            for (int round = 0; ; round++)
            {
                var reply = await model.Complete(GlossPrompt.VerbSystem, request, cancellationToken);
                usage += reply.Usage;
                var error = ReadVerbs(reply.Text, pending, out var classified);
                if (error is null)
                {
                    foreach (var (verb, _) in pending)
                    {
                        verbs[verb] = classified.GetValueOrDefault(verb, new VerbClass(null, null, false));
                    }
                    return new VerbResult(verbs, usage, pending.Count, null);
                }
                if (round >= retries)
                {
                    throw new ChatModelException($"The verbs couldn't be sorted: {error}");
                }
                progress?.Invoke("Retrying the verbs...");
                request = GlossPrompt.VerbRetry(pending, reply.Text, error);
            }
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            return new VerbResult(known, usage, pending.Count, e);
        }
    }

    //what's wrong with a reply listing verbs, if anything
    private static string? ReadVerbs(string reply, IReadOnlyList<(string Verb, string Translation)> asked, out Dictionary<string, VerbClass> verbs)
    {
        verbs = [];
        var lines = reply.ReplaceLineEndings("\n").Split('\n').Where(l => !l.TrimStart().StartsWith("```"));
        var text = string.Join("\n", lines);
        if (text.Trim() == "NONE")
        {
            return null;
        }
        try
        {
            verbs = VerbFile.Parse(text);
        }
        catch (ClauseFormatException e)
        {
            return e.Message;
        }
        return verbs.Keys.FirstOrDefault(v => !asked.Any(a => a.Verb == v)) is { } stray ? $"'{stray}' wasn't one of the verbs."
            : verbs.FirstOrDefault(v => v.Value is { Experience: null, Spontaneity: null, Bodily: false }).Key is { } untagged ? $"'{untagged}' has no tag: leave out a verb that has none."
            : null;
    }

    //what's wrong with a reply listing nouns, if anything
    private static string? ReadNouns(string reply, IReadOnlyList<(string Noun, string Translation)> asked, out NounList nouns)
    {
        nouns = NounList.None;
        var lines = reply.ReplaceLineEndings("\n").Split('\n').Where(l => !l.TrimStart().StartsWith("```"));
        var text = string.Join("\n", lines);
        if (text.Trim() != "NONE")
        {
            try
            {
                nouns = NounFile.Parse(text);
            }
            catch (ClauseFormatException e)
            {
                return e.Message;
            }
        }
        var listed = nouns;
        return listed.Classes.Keys.FirstOrDefault(n => !asked.Any(a => a.Noun == n)) is { } stray ? $"'{stray}' wasn't one of the nouns."
            : asked.FirstOrDefault(a => Name.LooksLike(a.Noun) && !listed.Pronunciations.ContainsKey(a.Noun)).Noun is { } unsaid
                ? $"{unsaid} is a name, so it needs a line with its tag and how it's said, as in Marta F /ˈmɑɹtə/."
            : null;
    }

    //a text's cast, one line for each speaker and hearer, and what judging it cost
    private async Task<(IReadOnlyList<string> Cast, TokenUsage Usage)> JudgeCast(string english, CancellationToken cancellationToken)
    {
        var usage = TokenUsage.None;
        var request = GlossPrompt.Cast(english);
        for (int round = 0; ; round++)
        {
            var reply = await model.Complete(GlossPrompt.CastSystem, request, cancellationToken);
            usage += reply.Usage;
            var error = ReadCast(reply.Text, out var cast);
            if (error is null)
            {
                return (cast, usage);
            }
            if (round >= retries)
            {
                throw new ChatModelException($"The cast couldn't be judged: {error}");
            }
            request = GlossPrompt.CastRetry(english, reply.Text, error);
        }
    }

    //what's wrong with a reply judging the cast, if anything: each line has to say a standing
    public static string? ReadCast(string reply, out List<string> cast)
    {
        cast = [.. reply.ReplaceLineEndings("\n").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith("```"))];
        if (cast.Count == 0)
        {
            return "There was no cast.";
        }
        return cast.FirstOrDefault(l => !Standing().IsMatch(l)) is { } line
            ? $"'{line}' says no standing: each line is 'speaker to hearer: standing, why' or 'speaker of person: standing, why', with a standing like below.distant, or general for a hearer."
            : null;
    }

    //the cast an earlier output kept, if it kept one
    public static List<string> Cast(string output) =>
        [.. output.ReplaceLineEndings("\n").Split('\n').TakeWhile(l => !l.StartsWith(SentenceMarker)).Where(l => l.StartsWith(CastMarker)).Select(l => l[CastMarker.Length..])];

    [GeneratedRegex(@"\b((above|equal|below)\.(close|distant)|general)\b")]
    private static partial Regex Standing();

    //one batch's glosses, into glossed, with the ones that don't parse retried on their own and
    //left as comments if they still don't. Returns what it cost
    private async Task<TokenUsage> GlossBatch(string system, IReadOnlyList<string> batch, Dictionary<string, string> glossed,
        Action<string>? progress, CancellationToken cancellationToken)
    {
        var reply = await model.Complete(system, GlossPrompt.Batch(batch), cancellationToken);
        var usage = reply.Usage;
        var failures = Keep(batch, Numbered(reply.Text), glossed);

        for (int round = 0; round < retries && failures.Count > 0; round++)
        {
            progress?.Invoke($"Retrying {failures.Count} that didn't parse...");
            var retry = await model.Complete(system, GlossPrompt.Retry(failures), cancellationToken);
            usage += retry.Usage;
            failures = Keep([.. failures.Select(f => f.Rendering)], Numbered(retry.Text), glossed);
        }
        //what still doesn't parse is left as a comment, so the file still does
        foreach (var failure in failures)
        {
            glossed[failure.Rendering] = $"{CouldNotGloss} ({failure.Error.ReplaceLineEndings(" ")})";
        }
        return usage;
    }

    /*
      the numbered answers that parse go into glossed, and the rest come back with what's wrong. An
      answer has to repeat its sentence, since a model that splits one sentence in two or skips one
      shifts every answer after it, and the shifted glosses all still parse
     */
    private static List<(string Rendering, string Attempt, string Error)> Keep(IReadOnlyList<string> asked,
        Dictionary<int, Answer> answers, Dictionary<string, string> glossed)
    {
        var failures = new List<(string Rendering, string Attempt, string Error)>();
        foreach (var (sentence, i) in asked.Select((s, i) => (s, i)))
        {
            var answer = answers.GetValueOrDefault(i + 1, new Answer("", ""));
            var error = !Repeats(answer.Echo, sentence)
                ? answer.Echo.Length == 0
                    ? $"The answer didn't repeat its sentence after [{i + 1}]."
                    : $"The answer numbered [{i + 1}] repeated \"{answer.Echo}\", not its own sentence, so the answers may have been out of step."
                : Check(answer.Block);
            if (error is not null)
            {
                failures.Add((sentence, answer.Block, error));
            }
            else
            {
                glossed[sentence] = answer.Block;
            }
        }
        return failures;
    }

    //whether an answer's echo is its sentence, whatever its spacing, case and punctuation
    private static bool Repeats(string echo, string sentence) => Letters(echo) == Letters(sentence) && Letters(echo).Length > 0;

    private static string Letters(string text) => string.Concat(text.Where(char.IsLetterOrDigit)).ToLowerInvariant();

    /// <summary>One numbered answer: the sentence as the model repeated it, and its lines.</summary>
    public record Answer(string Echo, string Block);

    //null if a sentence's lines are a usable gloss: clauses that parse, or a note that it can't be
    //expressed yet, and otherwise what's wrong
    public static string? Check(string block)
    {
        if (string.IsNullOrWhiteSpace(block))
        {
            return "There was no gloss for this sentence.";
        }
        if (block.Split('\n').Any(l => l.TrimStart().StartsWith(SentenceMarker.TrimEnd())))
        {
            return $"Lines can't start with '{SentenceMarker.TrimEnd()}'.";
        }
        try
        {
            var entries = ClauseFile.Parse(block);
            return entries.Count > 0 || block.TrimStart().StartsWith(GlossPrompt.CantExpress) ? null
                : $"There were no clauses, and no '{GlossPrompt.CantExpress}' line either.";
        }
        catch (ClauseFormatException e)
        {
            return e.Message;
        }
    }

    //a reply's answers by the number in brackets before them, each with the sentence repeated after
    //its number and its lines trimmed of blank lines at either end
    public static Dictionary<int, Answer> Numbered(string reply)
    {
        var answers = new Dictionary<int, Answer>();
        int? current = null;
        var echo = "";
        var lines = new List<string>();
        void Flush()
        {
            if (current is { } n && !answers.ContainsKey(n))
            {
                answers[n] = new Answer(echo, string.Join("\n", lines.SkipWhile(string.IsNullOrWhiteSpace).Reverse().SkipWhile(string.IsNullOrWhiteSpace).Reverse()));
            }
            lines.Clear();
        }
        foreach (var line in reply.ReplaceLineEndings("\n").Split('\n'))
        {
            var number = NumberLine().Match(line);
            if (number.Success)
            {
                Flush();
                current = int.Parse(number.Groups[1].Value);
                echo = number.Groups[2].Value;
            }
            else if (current is not null && !line.TrimStart().StartsWith("```"))
            {
                lines.Add(line.TrimEnd());
            }
        }
        Flush();
        return answers;
    }

    //the blocks of an earlier output, by the sentence each glosses, leaving out the ones that failed
    public static Dictionary<string, string> Blocks(string output)
    {
        var blocks = new Dictionary<string, string>();
        string? sentence = null;
        var lines = new List<string>();
        void Flush()
        {
            var block = string.Join("\n", lines).Trim('\n');
            if (sentence is not null && !block.StartsWith(CouldNotGloss) && Check(block) is null)
            {
                blocks.TryAdd(sentence, block);
            }
            lines.Clear();
        }
        foreach (var line in output.ReplaceLineEndings("\n").Split('\n'))
        {
            if (line.StartsWith(SentenceMarker))
            {
                Flush();
                sentence = line[SentenceMarker.Length..];
            }
            else
            {
                lines.Add(line.TrimEnd());
            }
        }
        Flush();
        return blocks;
    }

    /*
      a text's sentences, split after ., ! or ? (and any closing quote or bracket) where the next
      starts with a capital, a digit or an opening quote. Paragraph breaks always end one, and other
      line breaks are spaces. Abbreviations like 'Mr.' will split wrongly; models cope with that
     */
    public static List<string> Sentences(string text) =>
        [.. ParagraphBreak().Split(text.ReplaceLineEndings("\n"))
            .Select(p => Whitespace().Replace(p, " ").Trim())
            .Where(p => p.Length > 0)
            .SelectMany(p => SentenceBreak().Split(p))
            .Select(s => s.Trim())
            .Where(s => s.Length > 0)];

    [GeneratedRegex(@"^\s*\[(\d+)\]\s*(.*?)\s*$")]
    private static partial Regex NumberLine();
    [GeneratedRegex(@"\n\s*\n")]
    private static partial Regex ParagraphBreak();
    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
    [GeneratedRegex(@"(?<=[.!?][""'”’)\]]*)\s+(?=[\p{Lu}\d""'“‘(\[])")]
    private static partial Regex SentenceBreak();
}
