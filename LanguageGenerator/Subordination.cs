namespace LanguageGenerator;

/// <summary>How a subordinate clause relates to the clause it goes with.</summary>
public enum Subordinator
{
    If,
    When,
    Before,
    After,
    Until,
    Because,
    //'in order to', as in 'to cross the river, you need a rope'
    Purpose,
}

/// <summary>
/// Whether the verb of a subordinate or complement clause keeps its ordinary form, as WALS 125A to
/// 127A ask, and what a clause whose verb doesn't is marked like.
/// </summary>
/*
  a clause that's deranked is much like a noun phrase, so it can take a role's case or adposition in
  place of its own marker, as Turkish puts a nominalized complement in the accusative and a purpose
  clause can be 'for drinking'. MarkedAs is that role, or null where it keeps its marker
 */
public union Balance(Balance.Balanced, Balance.Deranked, Balance.Either)
{
    /// <summary>The verb is as it would be in a clause of its own.</summary>
    public record Balanced;

    /// <summary>The verb loses its tense and agreement, as a converb or a nominalization does.</summary>
    public record Deranked(Role? MarkedAs);

    /// <summary>Either, and here the verb is deranked where the two clauses share a subject, as it usually is.</summary>
    public record Either(Role? MarkedAs);

    /// <summary>The balance a spec names, with the role a deranked clause is marked like, which a balanced one has no use for.</summary>
    public static Balance Of(BalanceKind kind, Role? markedAs) => kind switch
    {
        BalanceKind.Balanced => new Balanced(),
        BalanceKind.Deranked => new Deranked(markedAs),
        BalanceKind.Either => new Either(markedAs),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    /// <summary>Which balance it is, as a spec names it.</summary>
    public BalanceKind Kind => this switch
    {
        Balanced => BalanceKind.Balanced,
        Deranked => BalanceKind.Deranked,
        Either => BalanceKind.Either,
    };

    /// <summary>The role whose case or adposition marks the clause when it's deranked, or null where its own marker does or it never is.</summary>
    public Role? MarkedAs => this switch
    {
        Balanced => null,
        Deranked deranked => deranked.MarkedAs,
        Either either => either.MarkedAs,
    };

    /// <summary>Whether a clause's verb is deranked, given whether it shares its subject with the clause it's in.</summary>
    public bool Deranks(bool sharesSubject) => this switch
    {
        Balanced => false,
        Deranked => true,
        Either => sharesSubject,
    };
}

/// <summary>Whether a clause's verb keeps its ordinary form, as a spec names it.</summary>
public enum BalanceKind
{
    Balanced,
    Deranked,
    Either,
}

/// <summary>
/// How a language marks one kind of subordinate clause: a word at its start, as English if, a
/// word at its end, or a suffix on its verb, as Turkish -sA; whether its verb is deranked; and
/// whether it comes before the main clause or after it.
/// </summary>
public record SubordinatorMarking(Exponent Marker, Balance Balance, bool BeforeMain);

/// <summary>
/// A semantic map of the subordinators: which share a marker in languages, as German wenn is both
/// 'if' and 'when' and English since both 'after' and 'because', and which roles' markers a reduced
/// clause of each kind takes, as the ways languages grammaticalize them go.
/// </summary>
/*
  a subordinator sharing a marker keeps its own meaning in the gloss, so wenn is COND in one use and
  TEMP in the other, and its own balance and order. The paths are Heine and Kuteva's: a temporal
  marker becoming conditional or causal, 'after' becoming 'because', an allative becoming a purpose
  marker, an ablative a cause and a locative a time. WALS counts none of this, so every weight is a
  guess
 */
public static class SubordinatorMap
{
    /// <summary>The subordinators, in no order that matters but the edges'.</summary>
    public static IReadOnlyList<Subordinator> Subordinators { get; } = Enum.GetValues<Subordinator>();

    public static IReadOnlyList<(Subordinator First, Subordinator Second, double Weight)> Edges { get; } =
    [
        //German wenn, Dutch als, Indonesian kalau
        (Subordinator.When, Subordinator.If, 0.4),
        //a general 'when' that covers 'after'
        (Subordinator.When, Subordinator.After, 0.25),
        //English since, German nachdem, French puisque from puis 'then'
        (Subordinator.After, Subordinator.Because, 0.2),
        //Turkish için, for both 'in order to' and 'because'
        (Subordinator.Purpose, Subordinator.Because, 0.2),
        //'until' as 'before' with a negation, as in Romance
        (Subordinator.Before, Subordinator.Until, 0.2),
        //Latin cum, temporal and causal
        (Subordinator.When, Subordinator.Because, 0.15),
    ];

    /// <summary>
    /// The roles whose marker a deranked clause of each kind can take, and how often, with null for
    /// none: purpose like a goal, recipient or beneficiary ('for drinking', English to drink), a
    /// reason like a source or instrument ('from his drinking'), 'when' like a place, 'after' like a
    /// source, and 'until' like a goal, as English till and Latin usque ad.
    /// </summary>
    public static (Role? Role, int Weight)[] AttachmentsOf(Subordinator subordinator) => subordinator switch
    {
        Subordinator.Purpose => [(Role.Goal, 25), (Role.Recipient, 10), (Role.Beneficiary, 10), (null, 55)],
        Subordinator.Because => [(Role.Source, 25), (Role.Instrument, 10), (null, 65)],
        Subordinator.When => [(Role.Location, 20), (null, 80)],
        Subordinator.After => [(Role.Source, 15), (null, 85)],
        Subordinator.Until => [(Role.Goal, 20), (null, 80)],
        Subordinator.If or Subordinator.Before => [(null, 1)],
        _ => throw new ArgumentOutOfRangeException(nameof(subordinator), subordinator, null),
    };
}

/// <summary>
/// How a language marks each kind of subordinate clause, and which edges of the subordinator map it
/// joins, so that the subordinators in each region share a marker.
/// </summary>
public record Subordination(IReadOnlyDictionary<Subordinator, SubordinatorMarking> Markers, IReadOnlyList<(Subordinator First, Subordinator Second)> Joined)
{
    /// <summary>The subordinators that share this one's marker, itself among them.</summary>
    public IReadOnlyList<Subordinator> RegionOf(Subordinator subordinator) =>
        SemanticMap.Regions(SubordinatorMap.Subordinators, Joined).First(r => r.Contains(subordinator));
}

/// <summary>A sentence with an adverbial clause under it, as in 'if you hear the song, cover your ears'.</summary>
public record Subordinated(Sentence Main, AdverbialClause Clause);

/// <summary>
/// A clause saying more of the one it's under: what it's for, or a circumstance of it, after
/// Thompson, Longacre and Hwang's adverbial clauses. Being under another, it does nothing of its
/// own, so it has no sentence type.
/// </summary>
public union AdverbialClause(Purpose, Circumstance)
{
    /// <summary>What the language marks it as.</summary>
    public Subordinator Subordinator => this switch
    {
        Purpose => Subordinator.Purpose,
        Circumstance circumstance => circumstance.Relation switch
        {
            Relation.If => Subordinator.If,
            Relation.When => Subordinator.When,
            Relation.Before => Subordinator.Before,
            Relation.After => Subordinator.After,
            Relation.Until => Subordinator.Until,
            Relation.Because => Subordinator.Because,
            var relation => throw new ArgumentOutOfRangeException(nameof(relation), relation, null),
        },
    };
}

/// <summary>
/// What the clause it's under is for, as in 'to cross the river, you need a rope'. It has no time
/// of its own, since the main clause's sets it, and its subject is often the main clause's, which
/// it then leaves unsaid.
/// </summary>
public record Purpose(StateOfAffairs StateOfAffairs);

/// <summary>A circumstance of the clause it's under, as in 'if you hear the song' or 'when the bell rings'.</summary>
public record Circumstance(Relation Relation, Propositional Propositional);

/// <summary>How a circumstance bears on the clause it's under: every subordinator but purpose.</summary>
public enum Relation
{
    If,
    When,
    Before,
    After,
    Until,
    Because,
}
