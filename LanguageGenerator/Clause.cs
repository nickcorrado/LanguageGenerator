namespace LanguageGenerator;

/*
  a clause in layers, from the inside out, as docs/clause-model.md lays them out: an event, what
  happens and who takes part; a state of affairs, an event with the operators that scope over it,
  each wrapping what it scopes over; a proposition, a state of affairs placed in time; and a
  clause, which states a proposition, asks one, or tells someone to bring a state of affairs about
 */

/// <summary>
/// What happens, and who and what take part: what's said of the subject, the subject, and the
/// obliques and adverbs saying more of it.
/// </summary>
//obliques and adverbs are each in the order they're written, which ModifierOrder keeps for those
//that go equally near the verb. A directive's subject is 'you' unless it says otherwise
public record Event(Predicate Predicate, Argument Subject, ValueList<Oblique> Obliques, ValueList<Adverbial> Adverbs)
{
    /// <summary>
    /// What fills each of the event's roles, in order: its subject, then its object, a passive's
    /// agent or where be says its subject is, then its obliques.
    /// </summary>
    public IEnumerable<Filler> Fillers =>
    [
        new Filler(Subject, Predicate.Value is Doing { Object: not null } or Having or Causing ? Role.TransitiveSubject : Role.IntransitiveSubject, null),
        .. Predicate.Fillers,
        .. Obliques.Select(o => new Filler(o.Argument, o.Role, o)),
    ];

    /// <summary>
    /// Every argument the event says, in order: its fillers', with what be says its subject is after
    /// the subject, then the standards its manners are compared with.
    /// </summary>
    public IEnumerable<Argument> Arguments =>
    [
        Subject,
        .. Predicate.Arguments,
        .. Obliques.Select(o => o.Argument),
        .. Adverbs.SelectMany(a => a.Value is Manner manner ? manner.Adjective.Arguments : []),
    ];

    /// <summary>The adjectives it says outside its noun phrases: what be says its subject is, alone or joined, and its manners'.</summary>
    public IEnumerable<Adjective> Adjectives => [.. Attributed, .. Adverbs.Select(a => a.Value).OfType<Manner>().Select(m => m.Adjective)];

    private IEnumerable<Adjective> Attributed => AttributedBy(Predicate);

    //a causing's are those of what it causes, and a passive's those of what it's the passive of
    private static IEnumerable<Adjective> AttributedBy(Predicate predicate) => predicate.Value switch
    {
        Being { Attribute.Value: Adjective adjective } => [adjective],
        Being { Attribute.Value: AdjectiveCoordination together } => together.Adjectives,
        Causing causing => causing.Caused.Adjectives,
        Done done => AttributedBy(done.Active.AsPredicate),
        Doing or Being or Existing or Having => [],
    };

    /// <summary>The event with each of its roles filled with what this makes of what fills it now, and its manners' standards.</summary>
    public Event Refilled(Func<Argument, Argument> fill) => this with
    {
        Subject = fill(Subject),
        Predicate = Predicate.Refilled(fill),
        Obliques = [.. Obliques.Select(o => o with { Argument = fill(o.Argument) })],
        Adverbs = [.. Adverbs.Select(a => a.Value is Manner manner ? new Manner(manner.Adjective.Refilled(fill)) : a)],
    };
}

/// <summary>What fills one of a clause's roles, and the oblique it's in, where it's in one.</summary>
public record Filler(Argument Argument, Role Role, Oblique? Oblique);

/// <summary>
/// An event with the operators that scope over it: negation, a situational modal, a viewpoint,
/// how often it recurs and a relative tense, each wrapping the state of affairs it scopes over, so
/// the order they nest in is their scope, as in 'you must not sing', a modal over a negation, and
/// 'you don't have to sing', a negation over a modal; or states of affairs joined under one tense
/// and sentence type, as in 'she turns and walks away', which Haspelmath tells apart from clauses
/// joined. One with no viewpoint takes the one what's over it gives it, as the perfect gives the
/// perfective, and the imperfective where nothing does.
/// </summary>
public union StateOfAffairs(Event, Coordinated<StateOfAffairs>, Negated, Modalized, Viewed, Repeated, Related)
{
    /// <summary>The events the operators scope over, in order: one, or each of those joined.</summary>
    public IEnumerable<Event> Events => this switch
    {
        Event happening => [happening],
        Coordinated<StateOfAffairs> joined => [.. joined.First.Events, .. joined.Second.Events],
        Negated negated => negated.StateOfAffairs.Events,
        Modalized modalized => modalized.StateOfAffairs.Events,
        Viewed viewed => viewed.StateOfAffairs.Events,
        Repeated repeated => repeated.StateOfAffairs.Events,
        Related related => related.StateOfAffairs.Events,
    };

    /// <summary>The first event, which is the only one where nothing's joined.</summary>
    public Event Event => Events.First();

    /// <summary>The same operators over what this makes of each event.</summary>
    public StateOfAffairs Rebuilt(Func<Event, Event> rebuild) => this switch
    {
        Event happening => rebuild(happening),
        Coordinated<StateOfAffairs> joined => joined with { First = joined.First.Rebuilt(rebuild), Second = joined.Second.Rebuilt(rebuild) },
        Negated negated => negated with { StateOfAffairs = negated.StateOfAffairs.Rebuilt(rebuild) },
        Modalized modalized => modalized with { StateOfAffairs = modalized.StateOfAffairs.Rebuilt(rebuild) },
        Viewed viewed => viewed with { StateOfAffairs = viewed.StateOfAffairs.Rebuilt(rebuild) },
        Repeated repeated => repeated with { StateOfAffairs = repeated.StateOfAffairs.Rebuilt(rebuild) },
        Related related => related with { StateOfAffairs = related.StateOfAffairs.Rebuilt(rebuild) },
    };
}

/// <summary>A state of affairs that isn't so, as in 'the dog doesn't sleep'.</summary>
public record Negated(StateOfAffairs StateOfAffairs);

/// <summary>A state of affairs that's possible or necessary, as in 'you can swim' or 'you must find the key'.</summary>
public record Modalized(SituationalModality Modality, StateOfAffairs StateOfAffairs);

/// <summary>
/// A state of affairs seen with a viewpoint, as in 'the dog was eating' or 'the dog ate'. It sees
/// an event or what's possible or necessary, which starts a state of affairs of its own, as
/// 'managed to be waiting' is a perfective over an ability over a progressive, so a viewpoint is
/// never over another, nor over a recurrence or a relative tense, which are above it, or a
/// negation, as Russian ne spel 'didn't sing it through' is the negation over the perfective.
/// </summary>
public record Viewed(Viewpoint Viewpoint, Viewable StateOfAffairs);

/// <summary>What a viewpoint sees: an event, or what's possible or necessary.</summary>
public union Viewable(Event, Modalized)
{
    /// <summary>What's seen, as a state of affairs.</summary>
    public StateOfAffairs AsStateOfAffairs => this switch
    {
        Event happening => happening,
        Modalized modalized => modalized,
    };

    /// <summary>The events it scopes over: one, or each of those joined under its modal.</summary>
    public IEnumerable<Event> Events => AsStateOfAffairs.Events;

    /// <summary>The same operators over what this makes of each event.</summary>
    public Viewable Rebuilt(Func<Event, Event> rebuild) => this switch
    {
        Event happening => rebuild(happening),
        Modalized modalized => modalized with { StateOfAffairs = modalized.StateOfAffairs.Rebuilt(rebuild) },
    };
}

/// <summary>A state of affairs that recurs, as in 'she used to walk there', each time seen its own way, as in 'she used to be singing'.</summary>
public record Repeated(Recurrence Recurrence, StateOfAffairs StateOfAffairs);

/// <summary>A state of affairs before a time of its own, as in 'nobody has repaired it' and 'he has been singing for an hour'.</summary>
public record Related(RelativeTense RelativeTense, StateOfAffairs StateOfAffairs);

/// <summary>A state of affairs placed in time, which can be true or false.</summary>
public record Proposition(StateOfAffairs StateOfAffairs, Tense Tense);

/// <summary>
/// A proposition with what scopes over it: how sure the speaker is of it, as in 'he must have
/// left', and a denial of that, as in 'he can't have left', each wrapping what it scopes over, as
/// the state of affairs' operators do.
/// </summary>
public union Propositional(Proposition, Judged, Denied)
{
    /// <summary>The proposition its operators scope over.</summary>
    public Proposition Proposition => this switch
    {
        Proposition proposition => proposition,
        Judged judged => judged.Propositional.Proposition,
        Denied denied => denied.Propositional.Proposition,
    };

    /// <summary>The same operators over what this makes of the proposition.</summary>
    public Propositional Rebuilt(Func<Proposition, Proposition> rebuild) => this switch
    {
        Proposition proposition => rebuild(proposition),
        Judged judged => judged with { Propositional = judged.Propositional.Rebuilt(rebuild) },
        Denied denied => denied with { Propositional = denied.Propositional.Rebuilt(rebuild) },
    };
}

/// <summary>A proposition the speaker judges possibly or surely so, as in 'he might have left'.</summary>
public record Judged(EpistemicModality Modality, Propositional Propositional);

/// <summary>A judgment denied, as in 'he can't have left', which says it isn't possible that he left.</summary>
public record Denied(Propositional Propositional);

/// <summary>
/// What an independent clause does: state a proposition, ask about one, or tell someone to bring
/// a state of affairs about, after König and Siemund's sentence types.
/// </summary>
public union Clause(Declarative, Interrogative, Directive)
{
    /// <summary>What the clause holds below its sentence type.</summary>
    public StateOfAffairs StateOfAffairs => this switch
    {
        Declarative stated => stated.Propositional.Proposition.StateOfAffairs,
        Interrogative asked => asked.Propositional.Proposition.StateOfAffairs,
        Directive told => told.StateOfAffairs,
    };

    /// <summary>The event at the clause's heart, the first where events are joined.</summary>
    public Event Event => StateOfAffairs.Event;
}

/// <summary>A proposition stated, as in 'the dog sleeps'.</summary>
public record Declarative(Propositional Propositional);

/// <summary>
/// A proposition asked about: whether it's so, as in 'did you see them?', or, with a question word
/// in one of its roles or among its adverbs, what that is, as in 'who saw you?' or 'why didn't you
/// come?'.
/// </summary>
public record Interrogative(Propositional Propositional);

/// <summary>
/// Telling someone to bring a state of affairs about, as in 'go home' or 'don't drink the wine'. It
/// has no tense, since its time is the telling's, and its subject is whoever's told.
/// </summary>
public record Directive(StateOfAffairs StateOfAffairs);

/// <summary>
/// What a clause says of its subject: what it does, what's done to it, what or where it is, that it
/// is at all, what it has, or what it causes.
/// </summary>
public union Predicate(Doing, Done, Being, Existing, Having, Causing)
{
    /// <summary>
    /// What fills the roles it has besides the subject: an object, where be or existing says the
    /// subject is, or what it has; a passive's, what fills what it's the passive of but where its
    /// subject was, and its agent; and a causing's, what fills the roles of what it causes, its
    /// subject the causee.
    /// </summary>
    public IEnumerable<Filler> Fillers => this switch
    {
        Doing { Object: { } o } => [new Filler(o, Role.DirectObject, null)],
        Doing => [],
        Done done => [.. done.Active.AsPredicate.Fillers.Where(f => f.Argument.Value is not Promoted),
            .. done.Agent is { } agent ? [new Filler(agent, Role.Agent, null)] : Array.Empty<Filler>()],
        Causing causing => causing.Caused.Fillers,
        Being being => [.. being.Attribute.Value is Oblique location ? [new Filler(location.Argument, location.Role, location)] : Array.Empty<Filler>(),
            .. being.Copula.Value is Appearing { Experiencer: { } experiencer } ? [new Filler(experiencer, Role.Experiencer, null)] : Array.Empty<Filler>()],
        Existing { Location: { } location } => [new Filler(location.Argument, location.Role, location)],
        Existing => [],
        //what's had is had as an object is, as 'have' has it, until a language says it otherwise
        Having having => [new Filler(having.Possessed, Role.DirectObject, null)],
    };

    /// <summary>The arguments it says: its fillers', and what be says its subject is or what its comparisons' standards are.</summary>
    public IEnumerable<Argument> Arguments => this switch
    {
        Being { Attribute.Value: NounPhrase noun } => [noun, .. Fillers.Select(f => f.Argument)],
        Being { Attribute.Value: Adjective adjective } => [.. adjective.Arguments, .. Fillers.Select(f => f.Argument)],
        Being { Attribute.Value: AdjectiveCoordination together } => [.. together.Adjectives.SelectMany(a => a.Arguments), .. Fillers.Select(f => f.Argument)],
        Causing causing => causing.Caused.Arguments,
        Done done => [.. done.Active.AsPredicate.Arguments.Where(a => a.Value is not Promoted), .. done.Agent is { } agent ? [agent] : Array.Empty<Argument>()],
        Doing or Being or Existing or Having => Fillers.Select(f => f.Argument),
    };

    /// <summary>It with each of its fillers what this makes of it.</summary>
    public Predicate Refilled(Func<Argument, Argument> fill) => this switch
    {
        Doing doing => doing with { Object = doing.Object is { } o ? fill(o) : (Argument?)null },
        Done done => done with { Active = done.Active.Refilled(fill), Agent = done.Agent is { } agent ? fill(agent) : (Argument?)null },
        Causing causing => causing with { Caused = causing.Caused.Refilled(fill) },
        Being being => being with
        {
            Attribute = being.Attribute.Value switch
            {
                Oblique location => location with { Argument = fill(location.Argument) },
                Adjective adjective => adjective.Refilled(fill),
                AdjectiveCoordination together => together with { Adjectives = [.. together.Adjectives.Select(a => a.Refilled(fill))] },
                NounPhrase => being.Attribute,
            },
            Copula = being.Copula.Value is Appearing { Experiencer: { } experiencer } appearing ? appearing with { Experiencer = fill(experiencer) } : being.Copula,
        },
        Existing { Location: { } location } existing => existing with { Location = location with { Argument = fill(location.Argument) } },
        Existing existing => existing,
        Having having => having with { Possessed = fill(having.Possessed) },
    };
}

/// <summary>A verb, with its object if it has one.</summary>
public record Doing(string Verb, Argument? Object);

/// <summary>
/// What the subject brings about, as in 'the cold killed the crops', causing them to die, 'he fed
/// the dogs', causing them to eat, or 'she turns the key', causing it to turn: a whole event, with
/// its own subject, the causee, and its own object and obliques. Comrie, Dixon and Shibatani's
/// causatives all have this shape, and Levin and Rappaport Hovav find a caused change means causing
/// the uncaused one, so 'turn' with an object is causing 'turn'.
/// </summary>
public record Causing(Event Caused, Causation Causation);

/// <summary>
/// How directly a causer brings an event about, as Shibatani and Pardeshi's continuum and Dixon's
/// parameters have it: directly, as in 'he fed the dogs' or 'the cold killed the crops', or through
/// what the causee does, as in 'he made the dogs eat'. Haiman's iconicity and Dixon's survey find
/// the first said compactly and the second with a verb like 'make'.
/// </summary>
public enum Causation
{
    Direct,
    Indirect,
}

/// <summary>
/// A property, like 'big', said of something, with its grade if it has one, as 'very big' and
/// 'bigger than the house' have, wherever it is.
/// </summary>
public record Adjective(string Meaning, Grade? Grade)
{
    /// <summary>The argument it says, if it says one: a comparative's standard, where that's a noun phrase or another argument.</summary>
    public IEnumerable<Argument> Arguments => Grade is { Value: Comparative { Standard.Value: Argument standard } } ? [standard] : [];

    /// <summary>The clause it says, if it says one: a comparative's standard, where that's a clause.</summary>
    public IEnumerable<Propositional> Clauses => Grade is { Value: Comparative { Standard.Value: Propositional standard } } ? [standard] : [];

    /// <summary>It with its standard, if that's an argument, what this makes of it.</summary>
    public Adjective Refilled(Func<Argument, Argument> fill) => Grade is { Value: Comparative { Standard.Value: Argument standard } compared }
        ? this with { Grade = compared with { Standard = fill(standard) } }
        : this;
}

/// <summary>
/// What be says of its subject: a noun phrase, as in 'you are a fool', an adjective, as in 'the
/// gate is locked' or 'Marta is taller than the men', adjectives together, as in 'the inn is warm
/// and crowded', a location, as in 'the dog is in the house', or a likeness, as in 'it tastes like
/// a wet boot'.
/// </summary>
public union Attribute(NounPhrase, Adjective, AdjectiveCoordination, Oblique);

/// <summary>
/// What or where a clause's subject is, as English says with be, or told, what or where to be, as
/// in 'be careful', 'don't be a fool' or 'be in the house', with the copula that says how: be
/// itself, or a copula-like verb, as in 'the moss grows thicker' or 'you look terrible'.
/// </summary>
//a clause with one has obliques saying only when and for how long
public record Being(Attribute Attribute, Copula Copula);

/// <summary>
/// Which of Dixon's copulas says what or where something is: be, or a copula-like verb with a
/// meaning of its own, the change into it, its staying, or how it seems.
/// </summary>
public union Copula(Plain, Becoming, Remaining, Appearing);

/// <summary>Be itself, as in 'the gate is locked'.</summary>
public record Plain;

/// <summary>The change into what's said, as in 'the moss grows thicker' or 'he became a miller'.</summary>
public record Becoming;

/// <summary>What's said staying so, as in 'you will remain in the circle'.</summary>
public record Remaining;

/// <summary>
/// How something seems, as in 'it seems strange', or how it seems to a sense, with the subject
/// what's perceived, as in 'you look terrible', which Viberg calls source-based perception. Who
/// it seems so to is its experiencer, as in 'it seems strange to me', if it says.
/// </summary>
public record Appearing(Sense? Sense, Argument? Experiencer);

/// <summary>The senses, in the order of Viberg's hierarchy, which says which a language gives verbs of their own.</summary>
public enum Sense
{
    Sight,
    Hearing,
    Touch,
    Smell,
    Taste,
}

/// <summary>
/// That a clause's subject is at all, or is somewhere, as in 'there is a map in the watchtower' or
/// 'this village exists', which many languages say unlike where a thing is, as Russian v dome
/// sobaka 'in house dog' puts the place first and Spanish hay un mapa says it with 'have'. The
/// subject is what's said to be, the pivot, which a language may say as its verb's object.
/// </summary>
//a clause with one has obliques saying only when and for how long, as be's does
public record Existing(Oblique? Location);

/// <summary>
/// That a clause's subject has something, as in 'I have a book', which most languages say with no
/// verb for owning, as WALS 117A counts them: as a place, as Russian u menja kniga 'at me book'
/// does, with what's had as its possessor's, as Turkish kitab-ım var 'book-my is' does, as a
/// topic, 'as for me, a book is', or as a companion, as Swahili ni-na kitabu 'I-with book' does.
/// The subject is the owner.
/// </summary>
//a clause with one has obliques saying only when and for how long, as be's does
public record Having(Argument Possessed);

/// <summary>A clause, or clauses joined or one under another, as a line says them.</summary>
public union Sentence(Clause, Coordinated<Sentence>, Subordinated);
