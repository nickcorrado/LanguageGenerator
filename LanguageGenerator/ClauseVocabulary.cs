namespace LanguageGenerator;

/// <summary>The nouns and verbs a file's clauses use, at any depth, for a glosser to ask about each.</summary>
public static class ClauseVocabulary
{
    //each noun these clauses use, with the English of the first clause to use it
    public static IReadOnlyList<(string Noun, string Translation)> Nouns(IEnumerable<ClauseFile.Entry> entries) =>
        [.. entries.SelectMany(e => ArgumentsOf(e.Utterance).SelectMany(NounsIn).Select(n => (Noun: n, e.Translation))).DistinctBy(n => n.Noun)];

    //each verb these clauses use, with the English of the first clause to use it, as Nouns has each noun
    public static IReadOnlyList<(string Verb, string Translation)> Verbs(IEnumerable<ClauseFile.Entry> entries) =>
        [.. entries.SelectMany(e => VerbsOf(e.Utterance).Select(v => (Verb: v, e.Translation))).DistinctBy(v => v.Verb)];

    //the verbs an utterance says, in its own clauses and in the clauses inside what it says
    private static IEnumerable<string> VerbsOf(Utterance utterance) =>
        [.. utterance is Message { Content.Value: Sentence statement } ? EventsOf(statement).SelectMany(VerbsOf) : [], .. ArgumentsOf(utterance).SelectMany(VerbsIn)];

    private static IEnumerable<Event> EventsOf(Sentence statement) => statement switch
    {
        Clause c => c.StateOfAffairs.Events,
        Coordinated<Sentence> c => [.. EventsOf(c.First), .. EventsOf(c.Second)],
        Subordinated s => [.. EventsOf(s.Main), .. s.Clause switch
        {
            Purpose purpose => purpose.StateOfAffairs.Events,
            Circumstance circumstance => circumstance.Propositional.Proposition.StateOfAffairs.Events,
        }],
    };

    //an event's verb, which only a verb's own clause has, and those of the clauses its adjectives are compared with
    private static IEnumerable<string> VerbsOf(Event @event) => [.. VerbsOf(@event.Predicate), .. @event.Adjectives.SelectMany(a => a.Clauses).SelectMany(VerbsOf)];

    //a passive's is what it's the passive of's, and a causing's what it causes'
    private static IEnumerable<string> VerbsOf(Predicate predicate) => predicate switch
    {
        Doing doing => [doing.Verb],
        Done done => VerbsOf(done.Active.AsPredicate),
        Causing causing => VerbsOf(causing.Caused),
        Being or Existing or Having => [],
    };

    private static IEnumerable<string> VerbsOf(Propositional propositional) =>
        [.. propositional.Proposition.StateOfAffairs.Events.SelectMany(VerbsOf), .. ArgumentsOf(propositional).SelectMany(VerbsIn)];

    private static IEnumerable<string> VerbsIn(Argument argument) => argument switch
    {
        NounPhrase n => [.. n.Head.Value is Noun noun ? [.. Given(noun.Possessor).SelectMany(VerbsIn), .. noun.Adjectives.SelectMany(a => a.Arguments).SelectMany(VerbsIn),
            .. noun.Adjectives.SelectMany(a => a.Clauses).SelectMany(VerbsOf)] : Array.Empty<string>(), .. n.Relative is { } relative ? VerbsOf(relative) : []],
        Argument.Partitive p => VerbsIn(p.Whole.Argument),
        Coordination c => c.Items.SelectMany(VerbsIn),
        Complement { Value: Said said } => VerbsOf(said.Propositional),
        Complement { Value: Wanted wanted } => [.. wanted.StateOfAffairs.Events.SelectMany(VerbsOf), .. ArgumentsOf(wanted.StateOfAffairs).SelectMany(VerbsIn)],
        Quotation q => VerbsOf(q.Utterance),
        Pronoun or DemonstrativePronoun or QuestionWord or DemonstrativePlace or Gap or RelativeWord or Shared or Impersonal or Promoted or Itself or EachOther or ReflexivePronoun or Unspecified => [],
    };

    //what an utterance says, then who it's said to
    internal static IEnumerable<Argument> ArgumentsOf(Utterance utterance) => utterance switch
    {
        Message message => [.. ArgumentsOf(message.Content), .. message.Addressee is { } addressee ? [addressee] : Array.Empty<Argument>()],
        Call call => [call.Addressee],
    };

    private static IEnumerable<Argument> ArgumentsOf(Content content) => content switch
    {
        Sentence statement => ArgumentsOf(statement),
        Fragment fragment => ArgumentsOf(fragment),
    };

    private static IEnumerable<Argument> ArgumentsOf(Fragment fragment) => fragment switch
    {
        Standalone standalone => [standalone.Argument],
        Oblique oblique => [oblique.Argument],
        Heading heading => [heading.Label, heading.Title],
        Interjection or Answer => [],
    };

    internal static IEnumerable<Argument> ArgumentsOf(Sentence statement) => statement switch
    {
        Clause c => c.StateOfAffairs.Events.SelectMany(ArgumentsOf),
        Coordinated<Sentence> c => [.. ArgumentsOf(c.First), .. ArgumentsOf(c.Second)],
        Subordinated s => [.. ArgumentsOf(s.Main), .. ArgumentsOf(s.Clause)],
    };

    private static IEnumerable<Argument> ArgumentsOf(AdverbialClause clause) => clause switch
    {
        Purpose purpose => ArgumentsOf(purpose.StateOfAffairs),
        Circumstance circumstance => ArgumentsOf(circumstance.Propositional),
    };

    internal static IEnumerable<Argument> ArgumentsOf(Complement complement) => complement switch
    {
        Said said => ArgumentsOf(said.Propositional),
        Wanted wanted => ArgumentsOf(wanted.StateOfAffairs),
    };

    private static IEnumerable<Argument> ArgumentsOf(Propositional propositional) => ArgumentsOf(propositional.Proposition.StateOfAffairs);

    private static IEnumerable<Argument> ArgumentsOf(StateOfAffairs layers) => layers.Events.SelectMany(ArgumentsOf);

    //an event's arguments, with those of the clauses its adjectives and manners are compared with
    private static IEnumerable<Argument> ArgumentsOf(Event @event) => [.. @event.Arguments, .. @event.Adjectives.SelectMany(a => a.Clauses).SelectMany(ArgumentsOf)];

    internal static IEnumerable<Argument> Given(Argument? argument) => argument.HasValue ? [argument.GetValueOrDefault()] : [];

    private static IEnumerable<string> NounsIn(Argument argument) => argument switch
    {
        //an indefinite pronoun's noun is the language's to say, and no noun of the text's
        NounPhrase { Head.Value: IndefinitePronoun } n => n.Relative is { } relative ? ArgumentsOf(relative).SelectMany(NounsIn) : [],
        NounPhrase { Head.Value: Name name } n => [name.Written, .. n.Relative is { } relative ? ArgumentsOf(relative).SelectMany(NounsIn) : []],
        NounPhrase { Head.Value: Noun noun } n => [noun.Meaning, .. Given(noun.Possessor).SelectMany(NounsIn), .. noun.Adjectives.SelectMany(a => a.Arguments).SelectMany(NounsIn),
            .. noun.Adjectives.SelectMany(a => a.Clauses).SelectMany(ArgumentsOf).SelectMany(NounsIn),
            .. n.Relative is { } relative ? ArgumentsOf(relative).SelectMany(NounsIn) : []],
        Pronoun => [],
        QuestionWord or DemonstrativePronoun or DemonstrativePlace => [],
        Argument.Partitive p => NounsIn(p.Whole.Argument),
        Coordination c => c.Items.SelectMany(NounsIn),
        Complement c => ArgumentsOf(c).SelectMany(NounsIn),
        Quotation q => ArgumentsOf(q.Utterance).SelectMany(NounsIn),
        Gap or RelativeWord or Shared or Impersonal or Promoted or Itself or EachOther or ReflexivePronoun or Unspecified => [],
    };
}
