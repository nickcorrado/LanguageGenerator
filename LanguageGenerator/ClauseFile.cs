namespace LanguageGenerator;

/// <summary>
/// A file of clauses to translate, each the English it means followed by an indented line saying
/// what it means in glosses.
/// </summary>
/*
  for example:

    # a comment
    the dog didn't see the cat
      see.PST.PFV.NEG  subject:dog.DEF  object:cat.DEF  hearer:equal.close

  docs/clause-format.md describes the format. A gloss line is read in two steps: ClauseSyntax reads
  what's nested in what, words, groups in parentheses and clauses in brackets, each with the role
  it's written with, and this builds what that means into a Sentence, refusing whatever the
  generator can't express yet, never dropping it
 */
public static partial class ClauseFile
{
    public record Entry(string Translation, Utterance Utterance, int Line);

    public static IReadOnlyList<Entry> Parse(string text)
    {
        var entries = new List<Entry>();
        (string Text, int Line)? translation = null;
        //whether the last clause read can be joined by a line starting with a conjunction or a subordinator
        var continuing = false;
        var lines = text.ReplaceLineEndings("\n").Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var number = i + 1;
            if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith('#'))
            {
                continue;
            }

            if (!char.IsWhiteSpace(line[0]))
            {
                if (translation is { } pending)
                {
                    throw new ClauseFormatException($"'{pending.Text}' needs an indented clause under it saying what it means.", pending.Line);
                }
                translation = (line.Trim(), number);
                continuing = false;
            }
            //an entry's first gloss line can be headed by a conjunction, joining events, but never by a subordinator
            else if (SubordinatorOf(line) is not null || translation is null && ConjunctionOf(line) is not null)
            {
                //a line starting with a conjunction joins its clause to the ones above it, and one
                //starting with a subordinator puts its clause under them
                if (!continuing)
                {
                    throw new ClauseFormatException($"A line starting with '{line.Trim().Split(' ')[0]}' joins a clause to the one above it, so it can't come first.", number);
                }
                var previous = entries[^1];
                var message = previous.Utterance.Value is Message { Content.Value: Sentence } said ? said
                    : throw new ClauseFormatException($"A line starting with '{line.Trim().Split(' ')[0]}' joins a clause to the one above it, which a fragment with no verb isn't.", number);
                var main = (Sentence)message.Content.Value!;
                var rest = line.Trim()[(line.Trim().IndexOf(' ') + 1)..];
                Sentence joined = ConjunctionOf(line) is { } conjunction
                    ? ToCoordinated(conjunction, main, Ungapped(ParseClause(ClauseSyntax.Read(rest, number), number, null,
                        "Say who's addressed on the first line, not on one joined to it: the whole sentence is said to them."), number), number)
                    : ToSubordinated(main, SubordinatorOf(line).GetValueOrDefault(), ClauseSyntax.Read(rest, number), number);
                entries[^1] = previous with { Utterance = message with { Content = joined } };
            }
            else if (translation is { } english)
            {
                entries.Add(new Entry(english.Text, ParseUtterance(ClauseSyntax.Read(line, number), number), number));
                translation = null;
                continuing = true;
            }
            else
            {
                throw new ClauseFormatException("A clause needs the English it translates on an unindented line above it.", number);
            }
        }
        if (translation is { } last)
        {
            throw new ClauseFormatException($"'{last.Text}' needs an indented clause under it saying what it means.", last.Line);
        }
        return entries;
    }

    //'and', 'or' and 'but', written as words of their own
    private static readonly Dictionary<string, Conjunction> Conjunctions = new()
    {
        ["and"] = Conjunction.And,
        ["or"] = Conjunction.Or,
        ["but"] = Conjunction.But,
    };

    //the conjunction an indented line starts with, if it starts with one
    private static Conjunction? ConjunctionOf(string line) =>
        line.Trim().Split(' ', 2) is [var first, _] && Conjunctions.TryGetValue(first, out var conjunction) ? conjunction : null;

    //the words that start a subordinate clause's line
    private static readonly Dictionary<string, Subordinator> Subordinators = Enum.GetValues<Subordinator>().ToDictionary(s => s.ToString().ToLowerInvariant());

    private static Subordinator? SubordinatorOf(string line) =>
        line.Trim().Split(' ', 2) is [var first, _] && Subordinators.TryGetValue(first, out var subordinator) ? subordinator : null;

    /*
      a clause under the ones above it. Only a purpose clause can leave out its subject, which is then
      the main clause's, as in 'to cross the river, you need a rope'. It can't be a command, or be said
      to someone, since the main clause is
     */
    private static Subordinated ToSubordinated(Sentence main, Subordinator subordinator, SyntaxClause line, int number)
    {
        var purpose = subordinator == Subordinator.Purpose;
        var shares = purpose && !line.Items.Any(i => i.Role == "subject");
        //a purpose clause's time is the main clause's
        if (purpose && line.Items is [{ Role: null, Value.Value: SyntaxWord verb }, ..]
            && TokenParser.ParseWord(verb.Text, number).Features.FirstOrDefault(f => f is Tense or EpistemicModality) is { } time)
        {
            throw new ClauseFormatException($"A purpose clause can't take {time.Gloss}: the clause it's under says when.", number);
        }
        var clause = Ungapped(ParseClause(line, number, shares ? new Shared() : (Argument?)null, "Say who's addressed in the main clause, not in one under it."), number);
        return clause.Value switch
        {
            Clause { Value: Directive } => throw new ClauseFormatException($"A clause under another can't be a command: {subordinator.ToString().ToLowerInvariant()} takes a clause with a subject.", number),
            Clause { Value: Interrogative } => throw new ClauseFormatException("A clause under another can't be a question: ask it in the main clause.", number),
            Clause { Value: Declarative { Propositional: var said } } => new Subordinated(main, purpose
                ? new Purpose(said.Proposition.StateOfAffairs)
                : new Circumstance(Relations[subordinator], said)),
            _ => throw new ClauseFormatException("A clause under another is one clause.", number),
        };
    }

    //how a circumstance bears on the clause it's under, by the subordinator that says it
    private static readonly Dictionary<Subordinator, Relation> Relations = new()
    {
        [Subordinator.If] = Relation.If,
        [Subordinator.When] = Relation.When,
        [Subordinator.Before] = Relation.Before,
        [Subordinator.After] = Relation.After,
        [Subordinator.Until] = Relation.Until,
        [Subordinator.Because] = Relation.Because,
    };

    //clauses joined by a conjunction, neither of them a question yet
    private static Coordinated<Sentence> ToCoordinated(Conjunction conjunction, Sentence first, Sentence second, int number) =>
        IsQuestion(first) || IsQuestion(second)
            ? throw new ClauseFormatException("A question can't be joined to another clause yet.", number)
            : new Coordinated<Sentence>(conjunction, first, second);

    private static bool IsQuestion(Sentence statement) => statement.Value switch
    {
        Clause { Value: Interrogative } => true,
        Coordinated<Sentence> c => IsQuestion(c.First) || IsQuestion(c.Second),
        Subordinated s => IsQuestion(s.Main),
        _ => false,
    };

    /*
      the roles a clause can have. An oblique role is written as its name in lowercase, but for the
      similative, which is like:. A noun or adjective is what be says its subject is, a standard what
      an adjective compares it with, an addressee who the clause calls, and a hearer how whoever
      it's said to stands to the speaker. An adverb fills no role, but is written as one named for
      what it says, and a clause can have any number of them
     */
    /*
      an experiencer is no oblique a clause writes: it's who something seems so to, written
      experiencer:, and one a language marks in place of a subject is Syntax's. Nor is an agent,
      which only a passive takes, written agent:, and a causee marked as one is Syntax's too
     */
    private static readonly Dictionary<string, Role> ObliqueRoles = Oblique.Roles.Where(r => r is not (Role.Experiencer or Role.Agent)).ToDictionary(r => r == Role.Similative ? "like" : r.ToString().ToLowerInvariant());
    private static readonly Dictionary<string, AdverbKind> AdverbRoles = Enum.GetValues<AdverbKind>().ToDictionary(k => k.ToString().ToLowerInvariant());
    private static readonly string[] Roles = ["subject", "object", "quote", "noun", "adjective", "standard", .. ObliqueRoles.Keys, "agent", "causee", "experiencer", "addressee", "hearer", .. AdverbRoles.Keys, "manner"];

    //what the format can say, for describing it elsewhere, as the glosser's prompt does
    public static IReadOnlyList<string> RoleNames => Roles;
    public static IReadOnlyList<T> ValuesOf<T>() where T : Grammeme => [.. TokenParser.Glosses.Values.OfType<T>()];

    //where relative to a place a spatial role says, written after the role with a period, as in
    //goal.in:river for 'into the river'. A role with none is At, which is never written
    private static readonly Dictionary<string, Configuration> Configurations = Enum.GetValues<Configuration>()
        .Where(c => c != Configuration.At)
        .ToDictionary(c => c == Configuration.InFront ? "front" : c.ToString().ToLowerInvariant());

    public static IReadOnlyList<string> ConfigurationNames => [.. Configurations.Keys];

    public static IReadOnlyList<string> QuantifierNames => [.. TokenParser.QuantifierWords.Keys];
}

public class ClauseFormatException(string message, int line) : FormatException($"Line {line}: {message}")
{
    public int Line { get; } = line;
}
