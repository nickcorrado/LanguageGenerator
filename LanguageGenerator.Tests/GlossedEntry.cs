using System.Text.RegularExpressions;
using FsCheck;
using FsCheck.Fluent;

namespace LanguageGenerator.Tests;

/// <summary>The gloss lines of one entry of a clause file, as the file has them.</summary>
/*
  drawn as text rather than as clauses, so that the parser decides what can be said, as it does for
  a real file, and a failing entry is shrunk by leaving out parts of its text. What's drawn is
  only likely to parse: it's looser than the format on purpose, since a line that parses but that
  nobody thought of is what it's for
 */
internal sealed partial record GlossedEntry(string Lines)
{
    public override string ToString() => $"""
        The entry below. To reproduce it, save it as a file and run
          dotnet run --project LanguageGenerator.Cli -- translate <file> <seed>

        {FileOf(Lines)}
        """;

    /// <summary>What the entry says, or null if the parser refuses it.</summary>
    public Utterance? Utterance { get; } = Parsed(Lines);

    private static string FileOf(string lines) => string.Join('\n', lines.Split('\n').Select(l => $"  {l}").Prepend("a random entry"));

    private static Utterance? Parsed(string lines)
    {
        try
        {
            return ClauseFile.Parse(FileOf(lines)).Single().Utterance;
        }
        catch (ClauseFormatException)
        {
            return null;
        }
    }

    public static Arbitrary<GlossedEntry> Any { get; } = Arb.From(Drawn.Entry.Select(lines => new GlossedEntry(lines)), Smaller);

    /*
      the entry with less in it: without a part of it, or with a part in brackets or parentheses in
      place of what holds it. The outermost come first, so that what doesn't matter goes quickly.
      Many of these don't parse, and aren't tried
     */
    private static IEnumerable<GlossedEntry> Smaller(GlossedEntry entry)
    {
        var parts = Parts(entry.Lines).ToList();
        var unwrapped = from part in parts
                        let value = entry.Lines.IndexOfAny(['(', '['], part.Start, part.End - part.Start)
                        where value >= 0
                        from inner in parts
                        where inner.Start > value && inner.End < part.End
                        select entry.Lines[..value] + entry.Lines[inner.Start..inner.End] + entry.Lines[part.End..];
        return parts.Select(p => entry.With(p, "")).Concat(unwrapped).Distinct().Select(l => new GlossedEntry(l)).Where(e => e.Utterance.HasValue);
    }

    /// <summary>The parts the parser reads and then ignores, where a file should be refused or mean something else for having them.</summary>
    /*
      what leaving out changes nothing, and what putting another in its place doesn't either: PRS can
      be left out too, but PST in its place would say something else. One that no other is known for
      should never be left out for nothing
     */
    public IEnumerable<string> Ignored() =>
        from part in Parts(Lines)
        let text = Lines[part.Start..part.End]
        where SaysTheSame(With(part, "")) && (Another(text) is not { } other || SaysTheSame(With(part, other)))
        select text;

    private bool SaysTheSame(string lines) => new GlossedEntry(lines).Utterance is { } said && said.Equals(Utterance);

    //another of the same kind as a part that can go without saying, or null for a part that can't
    private static string? Another(string part) => part switch
    {
        ".PRS" => ".PST",
        ".DEF" => ".NDF",
        ".SG" => ".PL",
        ".DU" or ".PA" or ".PL" => ".SG",
        _ when part.StartsWith("subject:") => "subject:Marta",
        _ => null,
    };

    //the lines with this in place of a part of them
    private string With((int Start, int End) part, string other) => string.Join('\n', (Lines[..part.Start] + other + Lines[part.End..]).Split('\n')
        .Select(l => string.Join("  ", l.Split("  ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))).Where(l => l.Length > 0));

    [GeneratedRegex(@"\.\w+")]
    private static partial Regex Gloss { get; }

    //where each part of an entry starts and ends: its lines where it has several, then what's in them at any
    //depth, one in brackets or parentheses before the parts in it, and then the glosses
    private static IEnumerable<(int Start, int End)> Parts(string lines)
    {
        List<(int Start, int End)> parts = [];
        Stack<int> open = [];
        int? word = null;
        void Close(int end)
        {
            if (word is { } start)
            {
                parts.Add((start, end));
                word = null;
            }
        }
        for (var i = 0; i < lines.Length; i++)
        {
            switch (lines[i])
            {
                case ' ' or '\n':
                    Close(i);
                    break;
                case '(' or '[':
                    open.Push(word ?? i);
                    word = null;
                    break;
                case ')' or ']':
                    Close(i);
                    parts.Add((open.Pop(), i + 1));
                    break;
                default:
                    word ??= i;
                    break;
            }
        }
        Close(lines.Length);
        var whole = lines.Contains('\n') ? Line.Matches(lines) : Enumerable.Empty<Match>();
        return [.. whole.Select(Span), .. parts.OrderBy(p => p.Start).ThenByDescending(p => p.End), .. Gloss.Matches(lines).Select(Span)];

        static (int Start, int End) Span(Match match) => (match.Index, match.Index + match.Length);
    }

    [GeneratedRegex(".+")]
    private static partial Regex Line { get; }

    /*
      the generators, each of some text. How deep a part nests is how many phrases or clauses it can
      still have inside it. Each is built once and drawn from many times, since building one builds
      everything inside it
     */
    private static class Drawn
    {
        private static Gen<string> Of(params IEnumerable<string> words) => Gen.Elements(words.ToArray());
        private static Gen<string> Names<T>() where T : struct, Enum => Of(Enum.GetNames<T>().Select(n => n.ToLowerInvariant()));
        private static Gen<string> Glosses<T>() where T : Grammeme => Of(ClauseFile.ValuesOf<T>().Select(g => g.Gloss));

        //this, so many times in a hundred, and otherwise nothing
        private static Gen<string> Maybe(int percent, Gen<string> text) => Gen.Frequency((percent, text), (100 - percent, Gen.Constant("")));

        //parts one after another, without those that are nothing
        private static Gen<string> Joined(string separator, params IEnumerable<Gen<string>> parts) =>
            Gen.CollectToList(parts, p => p).Select(p => string.Join(separator, p.Where(t => t.Length > 0)));

        private static Gen<string> Role(string role, Gen<string> value) => value.Select(v => $"{role}:{v}");
        private static Gen<string> Role(Gen<string> role, Gen<string> value) => from r in role from v in value select $"{r}:{v}";
        private static Gen<string> Bracketed(Gen<string> clause) => clause.Select(c => $"[{c}]");

        private static readonly Gen<string> Verb = Of("see", "eat", "give", "go", "say", "want", "begin", "stop", "make", "know", "like", "turn", "open", "boil", "wash", "sleep", "rain");
        private static readonly Gen<string> Copula = Of("be", "be", "be", "become", "remain", "seem", "look", "sound", "feel", "smell", "taste");
        private static readonly Gen<string> Noun = Of("dog", "woman", "king", "hunter", "house", "river", "water", "boat");
        private static readonly Gen<string> Quality = Of("big", "tall", "warm", "strange", "careful");
        private static readonly Gen<string> Standing = Joined(".", Names<Power>(), Names<SocialDistance>());

        private static readonly Gen<string> Adjective = Joined(".", Quality, Maybe(25, Gen.Constant("CMPR")), Maybe(15, Gen.Constant("INTS")));
        private static readonly Gen<string> Counted = Joined(".", Noun, Maybe(35, Glosses<Number>()), Maybe(45, Gen.OneOf(Glosses<Definiteness>(), Glosses<Distance>())));
        private static readonly Gen<string> Pronoun = Joined(".", Joined("", Glosses<Person>(), Glosses<Number>()), Maybe(20, Gen.OneOf(Glosses<Clusivity>(), Of("M", "F", "N"))));
        private static readonly Gen<string> Demonstrative = Joined(".", Glosses<Distance>(), Maybe(40, Glosses<Number>()));
        private static readonly Gen<string> Quantity = Gen.OneOf(Of(ClauseFile.QuantifierNames), Of("1", "2", "3", "7", "24"));
        private static readonly Gen<string> Standalone = Of("someone", "something", "nobody", "nothing", "everyone", "everything", "Marta");

        //what can fill any role, without nesting
        private static readonly Gen<string> Simple = Gen.Frequency(
            (9, Counted), (6, Pronoun), (2, Demonstrative), (3, Standalone), (1, Names<InterrogativeWord>()),
            (1, from pronoun in Pronoun from standing in Standing select $"({pronoun} standing:{standing})"));

        private static Gen<string> Argument(int depth)
        {
            if (depth <= 0)
            {
                return Simple;
            }
            var joined = Gen.ListOf(Argument(depth - 1), 2);
            return Gen.Frequency((12, Simple), (6, Phrase(depth)), (2, from conjunction in Of("and", "or") from items in joined select $"({conjunction} {string.Join(' ', items)})"));
        }

        //what can fill a role that isn't the subject, which can stand for it
        private static Gen<string> Other(int depth) => Gen.Frequency((8, Argument(depth)), (1, Of("REFL", "RECP")),
            (depth > 0 ? 1 : 0, from conjunction in Of("and", "or") from item in Simple from bound in Of("REFL", "RECP") select $"({conjunction} {item} {bound})"));

        //a noun phrase in parentheses
        private static Gen<string> Phrase(int depth)
        {
            var relative = Role("relative", Bracketed(Clause(depth - 1, Gen.Constant("_"), Inflection)));
            var regarded = Maybe(15, Role("standing", Standing));
            var part = Role("part", Quantity);
            return Gen.Frequency(
                (8, Joined(" ", Counted, Maybe(45, Adjective), Maybe(10, Adjective), Maybe(25, Quantity), Maybe(10, Of("1st", "2nd", "13th")), Maybe(15, part),
                    Maybe(25, Role("possessor", Argument(depth - 1))), Maybe(20, relative), Maybe(15, Standard(depth - 1)), regarded)),
                (1, Joined(" ", Standalone, Maybe(80, relative), regarded)),
                (1, Joined(" ", Gen.OneOf(Pronoun, Demonstrative), part))).Select(parts => $"({parts})");
        }

        private static Gen<string> Standard(int depth) => Role("standard", Gen.Frequency((3, Argument(depth)),
            (1, Bracketed(Joined("  ", Joined(".", Of("be", "seem"), Maybe(40, Glosses<Tense>()), Maybe(40, Glosses<Modality>())), Role("subject", Simple), Gen.Constant("adjective:_"))))));

        /*
          a verb's glosses: what's over its event, then its tense and its sentence type. A command has
          no tense, and seldom anything but a negation
         */
        private static readonly Gen<string> Operator = Gen.Frequency((3, Gen.Constant("NEG")), (2, Glosses<SituationalModality>()),
            (2, Gen.OneOf(Glosses<Viewpoint>(), Glosses<Recurrence>(), Glosses<RelativeTense>())));
        private static readonly Gen<string> Operators = Joined(".", Maybe(35, Operator), Maybe(15, Operator), Maybe(8, Operator));
        private static readonly Gen<string> Told = Joined(".", Gen.Constant("IMP"), Maybe(30, Gen.Constant("NEG")), Maybe(8, Operator));
        private static readonly Gen<string> Inflection = Gen.Frequency((1, Told),
            (6, Joined(".", Operators, Maybe(60, Glosses<Tense>()), Maybe(10, Glosses<EpistemicModality>()), Maybe(5, Gen.Constant("NEG")), Maybe(10, Gen.Constant("Q")))));
        private static readonly Gen<string> Untimed = Joined(".", Maybe(20, Gen.Constant("NEG")), Maybe(15, Glosses<SituationalModality>()));

        private static readonly string[] SpatialRoles = [.. Oblique.Spatial.Select(r => r.ToString().ToLowerInvariant())];
        private static readonly string[] OtherRoles = [.. ClauseFile.RoleNames.Except([.. SpatialRoles, "subject", "object", "quote", "noun", "adjective", "standard", "agent", "causee", "experiencer", "addressee", "hearer", "when", "often", "manner"])];
        private static readonly Gen<string> Spatial = Joined(".", Of(SpatialRoles), Maybe(40, Of(ClauseFile.ConfigurationNames)));
        private static readonly Gen<string> Deictic = Role(Of(SpatialRoles), Of("here", "there", "there.MED", "somewhere", "nowhere", "everywhere", "where"));
        private static readonly Gen<string> Temporal = Role("time", Gen.OneOf(Counted, Of("sometime", "never", "always", "when")));

        private static Gen<string> Obliquely(int depth) => Gen.Frequency((5, Role(Spatial, Other(depth))), (5, Role(Of(OtherRoles), Other(depth))), (1, Deictic), (1, Temporal));

        private static Gen<string> Object(int depth) => depth <= 0 ? Role("object", Gen.Frequency((9, Other(depth)), (1, Gen.Constant("UNSP")))) : Gen.Frequency(
            (6, Role("object", Other(depth))),
            (1, Gen.Constant("object:UNSP")),
            (1, Role("object", Bracketed(Joined("  ", Gen.Constant("that"), Clause(depth - 1, null, Inflection))))),
            (1, Role("object", To(depth))),
            (1, Role("quote", Bracketed(Utterance(depth - 1)))));

        private static Gen<string> To(int depth) => Bracketed(Joined("  ", Gen.Constant("to"), Clause(depth - 1, null, Untimed)));

        /*
          a clause of any kind, its verb inflected like this. A relative clause's noun fills one of its
          roles, given here: its subject or its object
         */
        private static Gen<string> Clause(int depth, Gen<string>? noun, Gen<string> inflection) => Gen.Frequency(
            (12, Doing(depth, noun, inflection)),
            (5, Being(depth, noun, inflection)),
            (1, Verbal("exist", depth, noun, inflection, Maybe(50, Role(Spatial, Other(depth))))),
            (2, Verbal("have", depth, noun, inflection, Object(depth))),
            //the verbs a language may mark on the verb of what they take
            (depth > 0 ? 2 : 0, Verbal(Of("want", "begin", "stop"), depth, noun, inflection, depth > 0 ? Role("object", To(depth)) : Gen.Constant(""))),
            (noun is null ? 3 : 0, JoinedEvents(depth)));

        private static Gen<string> Subject(int depth, Gen<string>? noun) => Maybe(90, Role("subject", noun is null ? Argument(depth) : Gen.Frequency((1, noun), (1, Argument(depth)))));

        private static Gen<string> Verbal(string verb, int depth, Gen<string>? noun, Gen<string> inflection, Gen<string> more) => Verbal(Gen.Constant(verb), depth, noun, inflection, more);
        private static Gen<string> Verbal(Gen<string> verb, int depth, Gen<string>? noun, Gen<string> inflection, Gen<string> more) => Joined("  ",
            Joined(".", verb, inflection), Subject(depth, noun), more, Maybe(10, Temporal));

        //a clause with a verb that does something: active or passive, caused or not, each with the roles it takes
        private static Gen<string> Doing(int depth, Gen<string>? noun, Gen<string> inflection)
        {
            var @object = noun is null ? Object(depth) : Gen.OneOf(Role("object", noun), Object(depth));
            var agent = Maybe(50, Role("agent", Argument(depth)));
            var causee = Role("causee", Other(depth));
            var causing = Joined(".", Verb, Of("CAUS", "CAUS.INDIR"));
            var more = Joined("  ", Maybe(30, Obliquely(depth)), Maybe(10, Obliquely(depth)), Maybe(20, Role("manner", Adjective)), Maybe(5, Joined("  ", Gen.Constant("manner:careful.CMPR"), Standard(depth))),
                Maybe(10, Of("when:now", "often:again", "often:still")), Maybe(4, Names<QuestionAdverb>()));
            Gen<string> Said(Gen<string> verb, params IEnumerable<Gen<string>> roles) => Joined("  ", [Joined(".", verb, inflection), Subject(depth, noun), .. roles, more]);
            return Gen.Frequency(
                (15, Said(Verb, Maybe(60, @object))),
                (2, Said(Joined(".", Verb, Gen.Constant("PASS")), agent)),
                (2, Said(causing, causee, Maybe(50, @object))),
                (1, Said(Joined(".", causing, Gen.Constant("PASS")), Maybe(50, Gen.OneOf(causee, @object)), agent)));
        }

        //a clause saying what its subject is, or what someone makes something
        private static Gen<string> Being(int depth, Gen<string>? noun, Gen<string> inflection)
        {
            var compared = Joined("  ", Role("adjective", Quality.Select(q => $"{q}.CMPR")), Standard(depth));
            var said = Gen.Frequency(
                (5, Role("adjective", Adjective)),
                (2, compared),
                (1, Role("adjective", from conjunction in Of("and", "or") from two in Gen.ListOf(Adjective, 2) select $"({conjunction} {string.Join(' ', two)})")),
                (3, Role("noun", depth > 0 ? Gen.OneOf(Counted, Phrase(depth)) : Counted)),
                (3, Role(Joined(".", Gen.Constant("location"), Maybe(40, Of(ClauseFile.ConfigurationNames))), Other(depth))),
                (1, Role("like", Other(depth))));
            var more = Joined("  ", said, Maybe(10, Role("experiencer", Simple)), Maybe(10, Temporal), Maybe(4, Names<QuestionAdverb>()));
            return Gen.Frequency(
                (12, Joined("  ", Joined(".", Copula, inflection), Subject(depth, noun), more)),
                (1, Joined("  ", Joined(".", Copula, Gen.Constant("CAUS"), inflection), Subject(depth, noun), Role("causee", Other(depth)), more)));
        }

        //events joined under one tense, or in one command, each with roles and operators of its own
        private static Gen<string> JoinedEvents(int depth)
        {
            var one = Gen.Frequency(
                (5, Doing(depth, null, Operators)),
                (3, Being(depth, null, Operators)),
                (1, Verbal("have", depth, null, Operators, Object(depth))),
                (1, Verbal("exist", depth, null, Operators, Gen.Constant(""))));
            var @event = Bracketed(depth > 0 ? Gen.Frequency((10, one), (1, JoinedEvents(depth - 1))) : one);
            var shared = Gen.Frequency((2, Gen.Constant("IMP")), (3, Joined(".", Maybe(15, Gen.OneOf(Glosses<Viewpoint>(), Glosses<Recurrence>())), Maybe(10, Glosses<RelativeTense>()), Maybe(60, Glosses<Tense>()))));
            return Joined("  ", Joined(".", Of("and", "or"), shared), Maybe(70, Role("subject", Argument(depth))), @event, @event, Maybe(25, @event));
        }

        //what a line or a quote says, with who it's said to
        private static Gen<string> Utterance(int depth) => SaidToSomeone(Gen.Frequency((12, Clause(depth, null, Inflection)), (2, Fragment(depth))));

        private static Gen<string> SaidToSomeone(Gen<string> said)
        {
            var addressee = Role("addressee", Gen.Frequency((2, Noun), (1, Gen.Constant("Marta")), (1, Joined(" ", Noun, Adjective).Select(p => $"({p})"))));
            var hearer = Role("hearer", Standing);
            return Gen.Frequency((5, Joined("  ", said, hearer)), (1, Joined("  ", said, addressee, hearer)), (1, Joined("  ", said, Gen.Constant("hearer:general"))));
        }

        private static Gen<string> Fragment(int depth) => Gen.OneOf(
            Role("noun", Argument(depth)),
            Obliquely(depth),
            Joined("  ", Role("label", Argument(depth)), Role("noun", Argument(depth))),
            Of("interjection:hello", "answer:yes", "answer:no", ""));

        private static Gen<string> Linked { get; } = Joined("  ", Gen.OneOf(Of("and", "or", "but"), Names<Subordinator>()), Clause(1, null, Inflection));

        //an entry's first line, and now and then lines joined to it or under it
        public static Gen<string> Entry { get; } = Gen.Frequency(
            (1, SaidToSomeone(Fragment(2))),
            (12, Joined("\n", SaidToSomeone(Clause(2, null, Inflection)), Maybe(25, Linked), Maybe(8, Linked))));
    }
}
