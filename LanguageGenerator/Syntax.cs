namespace LanguageGenerator;

/*
  a line as it's being said: in a language, to a hearer. The language is the same for every line,
  and the hearer is each line's own, and a quote's own inside it, which is why it's here and not
  on the language
 */
/// <summary>
/// A language, who what's being said in it is said to, and whether what's being said is the line's
/// own clause, as opposed to one inside another.
/// </summary>
public record Speech(Language Language, Hearer Hearer, bool Main)
{
    /// <summary>The same, for a clause inside another, which isn't said to anyone and takes no register.</summary>
    public Speech Within => this with { Main = false };

    /// <summary>What marks the register a clause of the line's own takes, if any: none for the plain register or a clause inside another.</summary>
    public RegisterMarker? Register => Main ? Language.Politeness.RegisterFor(Hearer) : null;
}

/*
  realizing a sentence in a language is where all of that language's choices (word order, role
  markers, paradigms, phonology) come together
 */
public static class Syntax
{
    public static Rendering Realize(Language language, Hearer hearer, Sentence statement, string translation) => Realize(new Speech(language, hearer, true), statement, translation);
    private static Rendering Realize(Speech speech, Sentence statement, string translation) => Rendering(speech, Registered(speech, Words(speech, statement).Words), translation);

    /*
      a heading is its label, then its title, each as a noun is cited, said apart as phrases of their
      own, as a pause comes between them, which is written as a colon, and is said to no one by name.
      Anything else is said as one phrase
     */
    public static Rendering Realize(Language language, Utterance utterance, string translation)
    {
        if (utterance.Value is not Message { Content.Value: Fragment { Value: Heading heading } } message)
        {
            return Rendering(new Speech(language, HearerOf(utterance), true), Words(language, utterance).Words, translation);
        }
        if (message.Addressee is not null)
        {
            throw new ArgumentException("A heading is said to no one by name.", nameof(utterance));
        }
        var speech = new Speech(language, message.Hearer, true);
        var phonology = language.Phonology;
        return new(phonology.RealizePhrase(Cited(speech, heading.Label)), phonology.RealizePhrase(Cited(speech, heading.Title)), translation, language.Orthography);
    }

    //who an utterance is said to: a message's hearer, or whoever a call calls
    private static Hearer HearerOf(Utterance utterance) => utterance switch
    {
        Message message => message.Hearer,
        Call call => new Particular(call.Standing, call.Addressee),
    };

    /*
      an utterance's words, as a sentence of its own or quoted, each said to its own hearer: who it
      calls first, in the addressee's case, the vocative where the language has one, and otherwise
      the case a noun is cited in, then what it says. Where a vocative goes is a matter of discourse
      more than grammar, which WALS doesn't count, and first is the commonest place. An interjection
      or an answer goes before who it calls instead, as in 'hello, Marta' and 'no, Marta', which is a
      guess, since nobody counts it either. A register's particle goes once, at the edge of all of
      it, after a question's particle, as Thai mai khrap has khrap last, and on a fragment too, as
      Tagalog opo is a polite 'yes'
     */
    private static ClauseWords Words(Language language, Utterance utterance)
    {
        var speech = new Speech(language, HearerOf(utterance), true);
        switch (utterance)
        {
            case Call call:
                return new(Marked(speech, call.Addressee, Role.Addressee), null);
            case Message { Addressee: null } message:
                var plain = Words(speech, message.Content);
                return plain with { Words = Registered(speech, plain.Words) };
            case Message { Addressee: { } addressee } message:
                var called = Marked(speech, addressee, Role.Addressee);
                var said = Words(speech, message.Content);
                //no one finite verb of its own, so a suffix marking it goes on its last word
                return new(Registered(speech, message.Content.Value is Fragment { Value: Interjection or Answer } ? [.. said.Words, .. called] : [.. called, .. said.Words]), null);
            default:
                throw new ArgumentOutOfRangeException(nameof(utterance), utterance, null);
        }
    }

    //an utterance's words with its register's particle at their edge, where the language marks its register with one
    private static IReadOnlyList<Word> Registered(Speech speech, IReadOnlyList<Word> words) => speech.Register switch
    {
        { Value: RegisterParticle { Side: Side.Before } particle } => [Word.Marker(particle.Particle, Lean.Forward), .. words],
        { Value: RegisterParticle { Side: Side.After } particle } => [.. words, Word.Marker(particle.Particle, Lean.Back)],
        _ => words,
    };

    private static ClauseWords Words(Speech speech, Content content) => content switch
    {
        Sentence statement => Words(speech, statement),
        Fragment fragment => new(Words(speech, fragment), null),
    };

    /*
      what a fragment says: a phrase as a noun is cited, an oblique marked as its role is in a
      clause, or an interjection or an answer, each a word of its own. It has no verb, so a marker of
      the whole goes on its last word. A heading is said only as a sentence of its own, since its
      label is said apart
     */
    private static IReadOnlyList<Word> Words(Speech speech, Fragment fragment) => fragment switch
    {
        Standalone standalone => Cited(speech, standalone.Argument),
        Oblique oblique => Oblique(speech, oblique),
        Interjection interjection => [new Word([speech.Language.WordCoiner.Interjection(interjection.Meaning).Root])],
        Answer answer => [new Word([speech.Language.WordCoiner.Interjection(answer.Meaning).Root])],
        Heading => throw new ArgumentException("A heading is said only as a sentence of its own.", nameof(fragment)),
    };

    /// <summary>
    /// A clause's words, and the root of its finite verb where one is said, for what goes on that
    /// verb: a question's affix, the verb a question moves, or a suffix marking the whole clause.
    /// </summary>
    private record ClauseWords(IReadOnlyList<Word> Words, Root? Finite);

    //a statement's words, before they're sounded out, and its finite verb, so that a statement
    //inside another can be marked as one
    private static ClauseWords Words(Speech speech, Sentence statement) => statement switch
    {
        Clause c => Words(speech, c),
        Coordinated<Sentence> c => Words(speech, c),
        Subordinated s => Words(speech, s),
    };

    public static Rendering Realize(Language language, Hearer hearer, Clause clause, string translation) => Realize(new Speech(language, hearer, true), (Sentence)clause, translation);

    //a clause's words: a proposition stated or asked, or a state of affairs someone's told to bring about
    private static ClauseWords Words(Speech speech, Clause clause) => clause switch
    {
        Declarative stated => Words(speech, stated.Propositional, []),
        Interrogative asked => Words(speech, asked),
        Directive told => JoinsEvents(told.StateOfAffairs)
            ? Joined(speech, told.StateOfAffairs, null)
            : Words(speech, Recast(speech, Collected(told.StateOfAffairs, null)), new Balanced([], false)),
    };

    /// <summary>Who or what a statement is about: its first clause's subject, which is 'you' for most commands.</summary>
    public static Argument SubjectOf(Sentence statement) => statement switch
    {
        Clause c => c.Event.Subject,
        Coordinated<Sentence> c => SubjectOf(c.First),
        Subordinated s => SubjectOf(s.Main),
    };

    /*
      a clause as its verb says it: its event, its tense, where it states something, and the
      operators the layers around it have the verb say, innermost first, as glosses write them. A
      directive has no tense, and its subject is who's told. Once it's recast, a causing has the
      markers its verb is derived with, innermost of all, as a change marked with the middle has,
      and says it's a causing
     */
    private record Spine(Event Event, Tense? Tense, ValueList<Operator> Operators, ValueList<VerbLayer> Derived, bool Caused)
    {
        //its aspects, innermost first
        public IReadOnlyList<Aspectual> Aspects => [.. Operators.Select(AspectualOf).OfType<Aspectual>()];

        //whether it has a negation anywhere, a modal of any kind, situational, epistemic or 'want' folded into it, and a phase
        public bool IsNegated => Operators.Any(o => o.Value is Polarity);
        public bool HasModal => Operators.Any(o => o.Value is SituationalModality or EpistemicModality or Volition);
        public bool HasPhase => Operators.Any(o => o.Value is Phase);
    }

    /*
      what a verb says of what's over its event: a negation, a situational modal, a viewpoint, a
      recurrence or a relative tense, and what's folded into it, beginning or ceasing for 'begin' or
      'stop', the desiderative for 'want', and an epistemic modal that isn't a verb
     */
    private union Operator(Polarity, SituationalModality, Viewpoint, Recurrence, RelativeTense, Phase, Volition, EpistemicModality);

    //an operator that's an aspect, or null for one that isn't
    private static Aspectual? AspectualOf(Operator @operator) => @operator switch
    {
        Viewpoint viewpoint => viewpoint,
        Recurrence recurrence => recurrence,
        RelativeTense relative => relative,
        Polarity or SituationalModality or Phase or Volition or EpistemicModality => null,
    };

    //a clause negated over everything it says
    private static Spine Denied(Spine spine) => spine with { Operators = [.. spine.Operators, Polarity.Negative] };

    /*
      a clause saying the opposite of what it says, as a conjoined comparison's second clause does:
      without its outermost negation where it's denied, and denied where it's affirmed, as a
      negation over a negation is
     */
    private static Spine Contrary(Spine spine)
    {
        var negations = spine.Operators.Select((o, i) => (o, i)).Where(n => n.o.Value is Polarity).Select(n => n.i).ToList();
        return negations.Count % 2 == 1
            ? spine with { Operators = [.. spine.Operators.Where((_, i) => i != negations[^1])] }
            : Denied(spine);
    }

    //what a state of affairs has its verb say, at this tense, or none for a directive
    private static Spine Collected(StateOfAffairs layers, Tense? tense)
    {
        //from the outermost in, as the layers are walked
        List<Operator> operators = [];
        var at = layers;
        while (at.Value is not Event)
        {
            switch (at)
            {
                case Negated negated:
                    operators.Add(Polarity.Negative);
                    at = negated.StateOfAffairs;
                    break;
                case Modalized modalized:
                    operators.Add(modalized.Modality);
                    at = modalized.StateOfAffairs;
                    break;
                case Viewed viewed:
                    operators.Add(viewed.Viewpoint);
                    at = viewed.StateOfAffairs.AsStateOfAffairs;
                    break;
                case Repeated repeated:
                    operators.Add(repeated.Recurrence);
                    at = repeated.StateOfAffairs;
                    break;
                case Related related:
                    operators.Add(related.RelativeTense);
                    at = related.StateOfAffairs;
                    break;
                case Coordinated<StateOfAffairs>:
                    throw new ArgumentException("Joined states of affairs are said one at a time, as Joined says them.", nameof(layers));
                case Event:
                    throw new InvalidOperationException("The loop ends at the event.");
            }
        }
        operators.Reverse();
        var @event = (Event)at.Value!;
        var spine = new Spine(@event, tense, [.. operators], [], false);
        if (tense is null && (spine.HasModal || spine.HasPhase || spine.Aspects.Count > 0 || operators.Count(o => o.Value is Polarity) > 1))
        {
            throw new ArgumentException("A directive can't take a modal, an aspect or a negation over a negation yet.", nameof(layers));
        }
        return spine;
    }

    //a proposition with its judgments, and each event in it what this makes of it
    private static Propositional Rebuilt(Propositional propositional, Func<Event, Event> rebuild) =>
        propositional.Rebuilt(p => p with { StateOfAffairs = p.StateOfAffairs.Rebuilt(rebuild) });

    //whether a state of affairs joins events, anywhere in it
    private static bool JoinsEvents(StateOfAffairs layers) => layers.Events.Skip(1).Any();

    /*
      what's joined at the top of a state of affairs, under the recurrences and relative tenses over
      it all, outermost first, or null where nothing's joined there. A viewpoint goes on each of
      them, as the clause file has it. A negation or a modal over joined states of
      affairs can't be said yet, since saying it on each changes what it says: 'can't eat and
      drink', 'not both', isn't 'can't eat and can't drink'
     */
    private static (IReadOnlyList<StateOfAffairs> Over, Coordinated<StateOfAffairs> Joined)? JoinedUnder(StateOfAffairs layers)
    {
        List<StateOfAffairs> over = [];
        var at = layers;
        while (true)
        {
            switch (at)
            {
                case Coordinated<StateOfAffairs> joined:
                    return (over, joined);
                case Repeated repeated:
                    over.Add(repeated);
                    at = repeated.StateOfAffairs;
                    break;
                case Related related:
                    over.Add(related);
                    at = related.StateOfAffairs;
                    break;
                case Negated or Modalized or Viewed:
                    return JoinsEvents(at)
                        ? throw new ArgumentException("A negation or a modal over joined states of affairs can't be said yet.", nameof(layers))
                        : null;
                case Event:
                    return null;
            }
        }
    }

    //a recurrence or relative tense from over joined states of affairs, over one of them
    private static StateOfAffairs Over(StateOfAffairs inner, StateOfAffairs layer) => layer switch
    {
        Repeated repeated => repeated with { StateOfAffairs = inner },
        Related related => related with { StateOfAffairs = inner },
        _ => throw new ArgumentException("Only a recurrence or a relative tense is over joined states of affairs and said on each.", nameof(layer)),
    };

    //the states of affairs joined, each with the conjunction before it, none for the first, and with
    //the recurrences and relative tenses over any it's joined with
    private static IEnumerable<(StateOfAffairs Conjunct, Conjunction? Before)> Conjuncts(StateOfAffairs layers, Conjunction? before) =>
        JoinedUnder(layers) is var (over, joined)
            ? new[] { (joined.First, before), (joined.Second, joined.Conjunction) }.SelectMany(c => Conjuncts(over.Reverse().Aggregate(c.Item1, Over), c.Item2))
            : [(layers, before)];

    /*
      states of affairs joined under one tense and sentence type, each said as a clause of its own
      at that tense, or told, with the recurrences and relative tenses over them all on each, as 'had eaten and drunk' has
      its perfect on both, and the language's word for the conjunction between, as clauses are
      joined. A subject the one before it has isn't said again, as in 'she turns and walks away'
     */
    private static ClauseWords Joined(Speech speech, StateOfAffairs joined, Tense? tense)
    {
        List<Word> words = [];
        Argument? previous = null;
        foreach (var (conjunct, before) in Conjuncts(joined, null))
        {
            var spine = Collected(conjunct, tense);
            //the subject as the clause is said, as 'at you is a purse' has none to share
            var subject = Recast(speech, spine).Event.Subject;
            var drop = previous is { } said && said.Equals(subject);
            if (before is { } conjunction && speech.Language.Conjunctions.BetweenClauses(conjunction) is { } between)
            {
                words.Add(new Word([between.Root]));
            }
            words.AddRange(tense is null
                ? Words(speech, Recast(speech, spine), new Balanced([], drop)).Words
                : Words(speech, spine, [], drop).Words);
            previous = subject;
        }
        //each has a finite verb of its own, so a suffix marking them together goes on the last word
        return new(words, null);
    }

    //a clause with each event in it what this makes of it
    private static Clause Rebuilt(Clause clause, Func<Event, Event> rebuild) => clause switch
    {
        Declarative stated => stated with { Propositional = Rebuilt(stated.Propositional, rebuild) },
        Interrogative asked => asked with { Propositional = Rebuilt(asked.Propositional, rebuild) },
        Directive told => told with { StateOfAffairs = told.StateOfAffairs.Rebuilt(rebuild) },
    };

    public static Rendering Realize(Language language, Hearer hearer, Subordinated subordinated, string translation) => Realize(new Speech(language, hearer, true), (Sentence)subordinated, translation);

    /*
      the subordinate clause, marked by its word or suffix, before or after the main one as the language
      puts that kind. Its verb is deranked, bare of tense and agreement, where the language derank
      this kind, or does either and the two clauses share a subject, which a deranked clause then
      leaves unsaid; only a verb's clause can be deranked here, and a copular one is always balanced.
      A balanced clause whose subject was taken from the main clause says it as a pronoun. A deranked
      clause the language marks like a role takes that role's case on its verb, or its adposition, in
      place of the subordinator, as a noun in that role would
     */
    private static ClauseWords Words(Speech speech, Subordinated subordinated)
    {
        var marking = speech.Language.Subordination.Markers[subordinated.Clause.Subordinator];
        var main = SubjectOf(subordinated.Main);
        var dependent = Stated(subordinated.Clause);
        var shares = SharesSubject(dependent);
        var shared = shares || SubjectOf(dependent).Equals(main);
        var deranked = marking.Balance.Deranks(shared) ? AsDeranked(speech, shares ? WithSubject(dependent, main) : dependent, shared, marking.Balance.MarkedAs) : null;
        var clause = deranked ?? Words(speech.Within, shares ? WithSubject(dependent, Pronominal(speech, main)) : dependent);
        var marked = deranked is not null && marking.Balance.MarkedAs is not null
            ? deranked.Words
            : Subordinate(clause, marking.Marker);
        var said = Words(speech, subordinated.Main).Words;
        //its finite verb is its main clause's, so a suffix marking it goes on its last word
        return new(marking.BeforeMain ? [.. marked, .. said] : [.. said, .. marked], null);
    }

    /*
      a dependent clause said as a clause that states it, which is how Syntax says one, at its own
      time where it has one, and at the present where its time is set by the clause it's in
     */
    private static Sentence Stated(AdverbialClause clause) => clause switch
    {
        Purpose purpose => (Clause)new Declarative(new Proposition(purpose.StateOfAffairs, Tense.Present)),
        Circumstance circumstance => (Clause)new Declarative(circumstance.Propositional),
    };

    private static Sentence Stated(Complement complement) => complement switch
    {
        Said said => (Clause)new Declarative(said.Propositional),
        Wanted wanted => (Clause)new Declarative(new Proposition(wanted.StateOfAffairs, Tense.Present)),
    };

    //a clause with its marker: a word at its start or end, or a suffix outside everything on its verb,
    //or on its last word where it has no verb, as a copular clause that drops its copula doesn't
    private static IReadOnlyList<Word> Subordinate(ClauseWords clause, Exponent marker)
    {
        var host = clause.Words.ToList().FindLastIndex(w => w.Root is { } r && r == clause.Finite);
        return marker.Place(clause.Words, host < 0 ? clause.Words.Count - 1 : host, Reach.Edge);
    }

    /*
      a noun phrase whose adjective is compared with a standard, in a language that compares by
      exceeding or with two clauses, which are clause constructions: the phrase without the adjective,
      and a relative clause to go in its place. Exceeding, the relative clause compares, as in 'arms that
      are strong, exceed yours'; with two clauses, it says the adjective plainly, and the clause
      denying it of the standard follows the phrase, as in 'arms that are strong, yours are not
      strong'. Both are at the present, since a noun phrase has no time of its own, which the clause
      it's in would say more truly. Null for any other phrase
     */
    private static (NounPhrase Plain, Propositional? Comparing, Sentence? Denial)? ComparedByClause(Speech speech, NounPhrase phrase)
    {
        bool ByClause(Adjective adjective) => Standards(adjective).Any(s => speech.Language.Comparison.Value is Comparison.Exceed || InTwoClauses(speech, s));
        if (phrase.Head.Value is not Noun noun || noun.Adjectives.ToList().FindIndex(ByClause) is var at && at < 0)
        {
            return null;
        }
        if (noun.Adjectives.Skip(at + 1).Any(a => a.Grade is { Value: Comparative { Standard: not null } }))
        {
            throw new ArgumentException("A noun phrase that compares by a relative clause can't have another comparison yet.", nameof(phrase));
        }
        var compared = noun.Adjectives[at];
        var standard = Standards(compared).Single();
        var conjoined = InTwoClauses(speech, standard);
        var comparing = new Proposition(new Event(new Being(conjoined ? Uncompared(compared) : compared, new Plain()), new Gap(null), [], []), Tense.Present);
        Sentence? denial = conjoined ? Denial(Uncompared(compared), standard) : (Sentence?)null;
        return (phrase with { Head = noun with { Adjectives = [.. noun.Adjectives.Where((_, i) => i != at)] } }, comparing, denial);
    }

    //a noun phrase's words with a relative clause, if there is one, before or after them all
    private static IReadOnlyList<Word> Relativized(Speech speech, NounPhrase phrase, Propositional? clause, IReadOnlyList<Word> words)
    {
        if (clause is not { } stated)
        {
            return words;
        }
        var relative = RelativeClause(speech, (Clause)new Declarative(stated), phrase);
        return speech.Language.Relativization.BeforeNoun ? [.. relative, .. words] : [.. words, .. relative];
    }

    /*
      a relative clause, with its noun said in the gap as the language says the gap's role: not at
      all, as an ordinary pronoun, or as a relative pronoun, which goes first in the clause with the
      rest of its phrase, as German den in der Mann, den ich sah. A relativizer that's an affix goes
      on the clause's verb, which it leaves bare of tense and agreement, as a participle is, and one
      that's a word goes at the clause's edge beside its noun
     */
    private static IReadOnlyList<Word> RelativeClause(Speech speech, Sentence clause, NounPhrase head)
    {
        //a relative clause is inside the line, so it takes no register
        speech = speech.Within;
        var relativization = speech.Language.Relativization;
        var (role, oblique) = GapSlot(speech, Filled(clause, new Gap(head)));
        //a relative pronoun goes first and leaves the gap where it would be
        var (filler, pronoun) = relativization.StrategyFor(role) switch
        {
            RelativeStrategy.Gap => ((Argument)new Gap(head), (Argument?)null),
            RelativeStrategy.Resumptive => (Pronominal(speech, head), null),
            RelativeStrategy.Pronoun => (new Gap(head), new RelativeWord(RelativePronounFor(speech, head.Head, role), head)),
            var strategy => throw new ArgumentOutOfRangeException(nameof(clause), strategy, null),
        };
        var filled = Filled(clause, filler);
        var relativizer = relativization.Relativizer?.Value;
        var words = relativizer is Bound affix
            ? Subordinate(AsDeranked(speech, filled, dropSubject: false, markedAs: null) ?? Words(speech, filled), affix)
            : Words(speech, filled).Words;
        if (pronoun is { } said)
        {
            words = [.. Phrase(speech, new Filler(said, role, oblique is { } o ? o with { Argument = said } : null)), .. words];
        }
        return relativizer is not Particle particle ? words
            : relativization.BeforeNoun ? [.. words, Word.Marker(particle, Lean.Back)]
            : [Word.Marker(particle, Lean.Forward), .. words];
    }

    //the role a relative clause's gap is in, as the language says the clause, and the oblique it's
    //in, if it's one. A passive in a language without one is said as the active
    private static (Role Role, Oblique? Oblique) GapSlot(Speech speech, Sentence clause) =>
        Roles(speech, clause).FirstOrDefault(f => f.Argument.Value is Gap) is { } gap
            ? (gap.Role, gap.Oblique)
            : throw new ArgumentException("A relative clause needs a gap in one of its roles.", nameof(clause));

    //a relative clause with this in its gap's place
    private static Sentence Filled(Sentence clause, Argument filler)
    {
        Argument Fill(Argument argument) => argument.Value is Gap ? filler : argument;
        return clause.Value is Clause c ? Rebuilt(c, e => e.Refilled(Fill)) : clause;
    }

    /*
      a relative pronoun: the question word for 'who' where its noun names a person, as an owner
      said as a place does, as Russian u kotorogo 'at whom' has it, for 'where' in another role
      saying where, and otherwise for 'what', or the language's word of its own
     */
    private static Lexeme RelativePronounFor(Speech speech, Nominal head, Role role)
    {
        if (speech.Language.Relativization.Pronoun.Value is RelativePronoun.Own own)
        {
            return own.Word;
        }
        var words = speech.Language.Questions.Words;
        return head.Value is IndefinitePronoun { Kind: Ontology.Person } || speech.Language.Classes.ClassOf(head.Meaning) is SemanticClass.Male or SemanticClass.Female or SemanticClass.Human
                ? words[InterrogativeWord.Who]
            : role is Role.Location or Role.Goal or Role.Source ? words[InterrogativeWord.Where]
            : words[InterrogativeWord.What];
    }

    //what fills a role as its clause says it, with the role's case and adposition
    private static IReadOnlyList<Word> Phrase(Speech speech, Filler filler) =>
        filler.Oblique is { } oblique ? Oblique(speech, oblique)
        : filler.Role is Role.Agent or Role.Experiencer ? Marked(speech, filler.Argument, filler.Role)
        : Inflect(speech, filler.Argument, filler.Role);

    //an object as its clause says it: in the object's place, or last in the clause, where it's a
    //quotation or a complement that keeps its verb and the language puts those last
    private static (IReadOnlyList<Word>? InPlace, IReadOnlyList<Word> Last) Object(Speech speech, Argument? @object, Argument subject)
    {
        if (!@object.HasValue)
        {
            return (null, []);
        }
        var argument = @object.GetValueOrDefault();
        var last = speech.Language.Complementation.Last;
        switch (argument.Value)
        {
            case Complement complement:
            {
                var (words, balanced) = ComplementWords(speech, complement, subject);
                return balanced && last ? (null, words) : (words, []);
            }
            case Quotation quotation:
            {
                var words = Quoted(speech, quotation);
                return last ? (null, words) : (words, []);
            }
            default:
                return (Inflect(speech, argument, Role.DirectObject), []);
        }
    }

    /*
      a complement, and whether it kept its verb. It's marked as the language marks its kind: its verb
      deranked where the language deranks that kind, or does either and the two clauses share a
      subject, which a deranked complement then leaves unsaid, as subordinate clauses are. A deranked
      complement the language marks like a role takes that role's case or adposition in place of the
      complementizer, as Turkish puts a nominalized clause in the accusative. A balanced one whose
      subject was taken from the main clause says it as a pronoun, as Greek thélo na páo 'I want
      that I go' says it in the verb
     */
    //subject is the main clause's, or null where it has none the complement could share, as an impersonal verb's 'it' isn't
    private static (IReadOnlyList<Word> Words, bool Balanced) ComplementWords(Speech speech, Complement complement, Argument? subject)
    {
        //a complement is inside the line, so it takes no register
        speech = speech.Within;
        var marking = speech.Language.Complementation.MarkingOf(complement.Kind);
        var dependent = Stated(complement);
        var shares = SharesSubject(dependent);
        Argument Main() => subject ?? throw new ArgumentException("A complement that shares its subject needs the main clause's.", nameof(subject));
        var shared = shares || subject is { } main && SubjectOf(dependent).Equals(main);
        var deranked = marking.Balance.Deranks(shared) ? AsDeranked(speech, shares ? WithSubject(dependent, Main()) : dependent, shared, marking.Balance.MarkedAs) : null;
        if (deranked is not null && marking.Balance.MarkedAs is not null)
        {
            return (deranked.Words, false);
        }
        var clause = deranked ?? Words(speech, shares ? WithSubject(dependent, Pronominal(speech, Main())) : dependent);
        var marked = marking.Marker is { } complementizer ? Subordinate(clause, complementizer) : clause.Words;
        return (marked, deranked is null);
    }

    //what was said, as it was said, with the language's quotative, if it has one
    private static IReadOnlyList<Word> Quoted(Speech speech, Quotation quotation)
    {
        var said = Words(speech.Language, quotation.Utterance);
        return speech.Language.Complementation.QuotativeMarker is { } marker ? Subordinate(said, marker) : said.Words;
    }

    /*
      a clause with 'want', 'begin' or 'stop' folded into its verb where the language marks it there:
      what's wanted, begun or stopped, with the desiderative, inceptive or cessative over its own
      operators, and the folding clause's over those, as Japanese tabe-taku-nai 'eat-DESID-NEG' is
      'doesn't want to eat' and Russian za-pel 'started singing' has no verb for 'start'. So
      'wants to start singing' is sing.INCEP.DESID, 'doesn't want to be able to swim'
      swim.ABIL.DESID.NEG and 'stopped not caring' care.NEG.CESS. It takes the folding clause's
      tense, subject and modifiers too. A clause keeps its verb where the language has a verb for
      it instead, or what's begun or stopped is said with be, which keeps its own
     */
    private static Spine Fold(Speech speech, Spine spine)
    {
        if (Embedded(spine) is not var (verb, embedded) || FoldedInto(speech, verb, spine, embedded) is not { } folded)
        {
            return spine;
        }
        return Fold(speech, embedded with { Operators = [.. embedded.Operators, folded, .. spine.Operators] });
    }

    /*
      the operator a verb folds into what it takes where the language marks it on the verb, or null
      where it keeps its verb: with a comparison, which can't be said with a modal or a phase yet,
      and where a phase, its own or one already folded into it, would go on be
     */
    private static Operator? FoldedInto(Speech speech, string verb, Spine spine, Spine embedded)
    {
        var phase = Aspects.PhaseOf(verb);
        if ((phase is not null || spine.HasPhase) && embedded.Event.Predicate.Value is not (Doing or Done))
        {
            return null;
        }
        if (embedded.Event.Predicate.Value is Being { Attribute.Value: Adjective { Grade.Value: Comparative } } || embedded.Event.Adverbs.Any(a => InTwoClauses(speech, a)))
        {
            return null;
        }
        if (verb == "want")
        {
            return speech.Language.Complementation.DesiderativeMarking is null ? null : (Operator?)Volition.Desiderative;
        }
        return phase is not null && speech.Language.Aspects.MarkingOf(phase) is not null ? (Operator?)phase : null;
    }

    /*
      what a clause's verb takes as an event its own subject does, as 'want' and 'begin' take one,
      with that verb: the event as a clause that states something, timed as this one is, with its
      own operators and this one's subject, and with this one's modifiers after its own. Null for a
      clause that takes no such event
     */
    private static (string Verb, Spine Event)? Embedded(Spine spine)
    {
        if (spine is not { Event.Predicate.Value: Doing { Object: { Value: Complement { Value: Wanted embedded } } } doing, Tense: { } tense }
            || embedded.StateOfAffairs.Event.Subject is var own && !(own.Value is Shared || own.Equals(spine.Event.Subject))
            || JoinsEvents(embedded.StateOfAffairs))
        {
            return null;
        }
        var wanted = Collected(embedded.StateOfAffairs, tense);
        return (doing.Verb, wanted with
        {
            Event = wanted.Event with
            {
                Subject = spine.Event.Subject,
                Obliques = [.. wanted.Event.Obliques, .. spine.Event.Obliques],
                Adverbs = [.. wanted.Event.Adverbs, .. spine.Event.Adverbs],
            },
        });
    }

    //whether a clause says anything besides its copula, which stays where it would leave nothing said, as in
    //'the king that is', whose relative clause leaves its subject out
    private static bool SaysMore(IEnumerable<IReadOnlyList<Word>> constituents) => constituents.Any(c => c.Count > 0);

    //whether a clause's copula can be dropped: not with a modal or an aspect's marker, which go with
    //it, and only in the tense its verb is said in, as a perfect the language lacks is a past
    private static bool DropsCopula(Speech speech, Spine spine, Tense tense, bool locational)
    {
        var (said, _) = speech.Language.Aspects.Inflection(tense, spine.Aspects);
        //a copula with a register's affix stays, as Japanese polite desu stands where plain da can go, and so
        //does one with an honored subject's, as Korean seonsaengnim-isi-da 'is a teacher' keeps i- for -si-
        return !spine.HasModal && spine.Aspects.All(a => speech.Language.Aspects.MarkingOf(a) is null) && speech.Register is not { Value: Bound }
            && !HonorLayers(speech, spine.Event.Subject).Any()
            && speech.Language.Predication.Drops(said, spine.IsNegated, locational);
    }

    /*
      a verb's clause with its verb bare of tense and agreement, keeping negation and the passive,
      and without its subject where it shares the main clause's. Marked like a role, its verb takes
      that role's case, or the whole clause its adposition. Null for any other kind of clause,
      including one with a modal, which stays balanced. One that begins or stops something, where
      the language marks that on the verb, is what's begun with its inceptive or cessative, as one
      that wants something is what's wanted with its desiderative
     */

    private static ClauseWords? AsDeranked(Speech speech, Sentence statement, bool dropSubject, Role? markedAs)
    {
        if (statement.Value is not Clause { Value: Declarative { Propositional.Value: Proposition proposition } } || JoinsEvents(proposition.StateOfAffairs))
        {
            return null;
        }
        var spine = Collected(proposition.StateOfAffairs, proposition.Tense);
        if (spine.HasModal)
        {
            return null;
        }
        var folded = Fold(speech, spine);
        var recast = Recast(speech, folded);
        //a clause that compares its manner with two clauses says both, and keeps its verb
        if (recast is not { Event.Predicate.Value: Doing or Done }
            || recast.Event.Adverbs.Any(a => InTwoClauses(speech, a)))
        {
            return null;
        }
        //a passive said as the active has the agent as its subject, which isn't the main clause's, and
        //an inverted verb's experiencer is what was
        var dropped = dropSubject && (Experiencer(recast)?.Argument ?? recast.Event.Subject).Equals(folded.Event.Subject);
        var marker = markedAs is { } role ? speech.Language.RoleMarkers[role] : null;
        return Words(speech, recast, new Deranked(dropped, marker));
    }

    /*
      a statement recast as the language says it, before anything reads its roles, so that what a
      relative clause or a question takes out of it is in the role it has there: a passive in a
      language without one as the active, a causing, or its passive, as the language says it, what
      someone has as the language says it, a verb of feeling the language says with its experiencer
      marked, with what's felt as its subject, and a change with no cause given with the middle,
      where the language marks it. A command is recast only for a causing or a change, since it
      can't say the rest yet. A reflexive or a reciprocal is said first, while its subject is the
      one it was written with, and an unsaid object last, once nothing moves it
     */
    private static Spine Recast(Speech speech, Spine spine) => Unsaid(speech, Reshaped(speech, Reflected(speech, spine)));

    private static Spine Reshaped(Speech speech, Spine spine) => spine switch
    {
        { Event.Predicate.Value: Done done, Tense: not null } when speech.Language.Passive is null => Recast(speech, Active(spine, done)),
        { Event.Predicate.Value: Done { Active.Value: Causing causing } done } => CausedPassive(speech, spine, done, causing),
        { Event.Predicate.Value: Causing causing } => Caused(speech, spine, causing),
        { Event.Predicate.Value: Having having, Tense: not null } => Possessed(speech, spine, having),
        { Event.Predicate.Value: Doing doing, Tense: not null, Caused: false } when Inverts(speech, doing.Verb) => Inverted(spine, doing),
        { Event.Predicate.Value: Doing { Object: null } doing, Derived.Count: 0, Caused: false } when Uncaused(speech, doing.Verb) is { } middle => spine with { Derived = [middle] },
        _ => spine,
    };

    /*
      a clause with its reflexives and reciprocals said as the language says them, bound to its
      subject. One that's the object of a verb of an act on one's own body takes the middle, where
      the language has one, as Russian my-t'-sja 'wash oneself' does, and a reciprocal object the
      language's reciprocal affix, where it has one, each in place of the object. A causee is bound
      to the causer, and what's caused is bound to its causee when it's said. One whose subject is
      shared is said once the main clause's subject has taken its place
     */
    private static Spine Reflected(Speech speech, Spine spine)
    {
        var subject = spine.Event.Subject;
        if (subject.Value is Shared)
        {
            return spine;
        }
        if (spine is { Event.Predicate.Value: Doing { Object: { } @object } doing, Derived.Count: 0, Caused: false } && OnVerb(speech, doing.Verb, @object) is { } marker)
        {
            spine = spine with { Event = spine.Event with { Predicate = doing with { Object = (Argument?)null } }, Derived = [marker] };
        }
        return spine with { Event = Reflected(speech, spine.Event, subject) };
    }

    //an event with its reflexives and reciprocals said as words, bound to this: a causing's causee, but
    //not the rest of what it causes, which the causee binds
    private static Event Reflected(Speech speech, Event @event, Argument bound)
    {
        Argument Bind(Argument argument) => ReflexiveFor(speech, argument, bound);
        Causing WithCausee(Causing causing) => causing with { Caused = causing.Caused with { Subject = Bind(causing.Caused.Subject) } };
        return @event with
        {
            Predicate = @event.Predicate switch
            {
                Causing causing => WithCausee(causing),
                Done { Active.Value: Causing causing } done => done with { Active = WithCausee(causing) },
                Doing or Done or Being or Existing or Having => @event.Predicate.Refilled(Bind),
            },
            Obliques = [.. @event.Obliques.Select(o => o with { Argument = Bind(o.Argument) })],
        };
    }

    //the marker a verb takes in place of a reflexive or a reciprocal object, or null where it's said as a word
    private static VerbLayer? OnVerb(Speech speech, string verb, Argument @object)
    {
        var middle = speech.Language.Classes.VerbClassOf(verb) is { Bodily: true } && speech.Language.Causatives.Middle is { } bound ? new VerbMarker(bound, Reach.Root) : (VerbLayer?)null;
        return @object switch
        {
            Itself => middle,
            EachOther => speech.Language.Reflexives.Reciprocal switch
            {
                Reciprocal.Affix affix => new VerbMarker(affix.Marker, Reach.Root),
                Reciprocal.LikeReflexive => middle,
                Reciprocal.Own => null,
            },
            NounPhrase or Pronoun or DemonstrativePronoun or Argument.Partitive or Coordination or QuestionWord or DemonstrativePlace or Complement or Quotation or Gap or RelativeWord or Shared or Impersonal
                or Promoted or ReflexivePronoun or Unspecified => null,
        };
    }

    /*
      a reflexive or a reciprocal as the language says it as a word, bound to this: its reflexive
      word, a noun with what it's bound to as its possessor, or what it's bound to's pronoun, and a
      reciprocal with its word, or as its reflexive where it has none, as a language with a
      reciprocal affix says one that's no object
     */
    private static Argument ReflexiveFor(Speech speech, Argument argument, Argument bound) => argument switch
    {
        Itself => ReflexiveFor(speech, bound),
        EachOther => speech.Language.Reflexives.Reciprocal switch
        {
            Reciprocal.Own => Own(Language.EachOtherMeaning, null),
            Reciprocal.LikeReflexive or Reciprocal.Affix => ReflexiveFor(speech, bound),
        },
        Coordination coordination => coordination with { Items = [.. coordination.Items.Select(i => ReflexiveFor(speech, i, bound))] },
        NounPhrase or Pronoun or DemonstrativePronoun or Argument.Partitive or QuestionWord or DemonstrativePlace or Complement or Quotation or Gap or RelativeWord or Shared or Impersonal or Promoted
            or ReflexivePronoun or Unspecified => argument,
    };

    private static Argument ReflexiveFor(Speech speech, Argument bound) => speech.Language.Reflexives.Reflexive switch
    {
        Reflexive.Own => Own(Language.SelfMeaning, null),
        Reflexive.ThirdPerson => Pronominal(speech, bound) is { Value: ThirdPerson } ? Own(Language.SelfMeaning, null) : Pronominal(speech, bound),
        Reflexive.Possessed possessed => Own(possessed.Noun, Pronominal(speech, bound)),
        Reflexive.Adjunct adjunct => new ReflexivePronoun(Pronominal(speech, bound), adjunct.Marker),
        Reflexive.Plain => Pronominal(speech, bound),
    };

    private static Argument Own(string noun, Argument? possessor) => new NounPhrase(new Noun(noun, [], null, One(possessor), possessor), null, new Unregarded());

    //one of something, definite where it has a possessor, as a possessed noun is
    private static Determination One(Argument? possessor) => possessor is null ? new Determination.Bare(Number.Singular) : new Determination.Definite(null, Number.Singular);

    /*
      a verb with its object unsaid, as an antipassive where the language has one, as Chukchi ine-
      is, and otherwise left out, as English 'the hunter is eating' leaves it
     */
    private static Spine Unsaid(Speech speech, Spine spine) => spine.Event.Predicate.Value is Doing { Object.Value: Unspecified } doing
        ? spine with
        {
            Event = spine.Event with { Predicate = doing with { Object = (Argument?)null } },
            Derived = speech.Language.Antipassive is { } antipassive ? [.. spine.Derived, new VerbMarker(antipassive.Affix, Reach.Root)] : spine.Derived,
        }
        : spine;

    //the middle on a verb whose uncaused sense the language marks, as Russian dver' otkryla-s' 'the door opened-MID', or null where it doesn't
    private static VerbLayer? Uncaused(Speech speech, string verb)
    {
        var causatives = speech.Language.Causatives;
        return causatives.FormOf(verb, speech.Language.Classes.VerbClassOf(verb)) is AlternationForm.Anticausative or AlternationForm.Equipollent && causatives.Middle is { } middle
            ? (VerbLayer)new VerbMarker(middle, Reach.Root)
            : (VerbLayer?)null;
    }

    //a causing as the language says it: compactly, as one verb, where it can, and otherwise with 'make'
    private static Spine Caused(Speech speech, Spine spine, Causing causing) =>
        Compact(speech, causing) is { } compact ? Flattened(speech, spine, causing.Caused, compact.Verb, compact.Derived) : Periphrastic(spine, causing);

    /*
      the verb and the markers a causing is said with as one verb, or null where it isn't. Only a
      direct causing of a verb is, as Haiman and Dixon find indirect causation said with a verb like
      'make'. A verb whose caused and uncaused senses pair takes the form the language gives it:
      the causative affix, nothing, as a labile verb or one whose uncaused sense is marked has, or a
      root of its own, glossed as what it causes, as die.CAUS is 'kill'. Any other verb takes the
      causative affix, where there is one. A causing of anything but a verb, as in 'make it
      thicker', or of a causing, is said with 'make'
     */
    private static (string Verb, ValueList<VerbLayer> Derived)? Compact(Speech speech, Causing causing)
    {
        if (causing.Causation == Causation.Indirect || causing.Caused.Predicate.Value is not Doing doing)
        {
            return null;
        }
        var causatives = speech.Language.Causatives;
        ValueList<VerbLayer> affix = causatives.Causative is { } causative ? [new VerbMarker(causative, Reach.Root)] : [];
        return causatives.FormOf(doing.Verb, speech.Language.Classes.VerbClassOf(doing.Verb)) switch
        {
            AlternationForm.Causative or AlternationForm.Equipollent => (doing.Verb, affix),
            AlternationForm.Anticausative or AlternationForm.Labile => (doing.Verb, []),
            AlternationForm.Suppletive => ($"{doing.Verb}.{Voice.Causative.Gloss}", []),
            null => causatives.Causative is null ? null : (doing.Verb, affix),
            var form => throw new ArgumentOutOfRangeException(nameof(causing), form, null),
        };
    }

    /*
      a causing said as one verb, the causer its subject. The causee is its object where what's
      caused has none, as Turkish köpek-ler-i ye-dir-di 'fed the dogs' has it, a recipient where it
      has one, as French il a fait manger la soupe aux enfants 'he made the children eat the soup'
      marks it, and marked as an agent where a recipient is taken too, as Comrie's hierarchy has it.
      What's caused keeps its object, obliques and adverbs, with the causing's after, with its
      reflexives bound to the causee, or to the subject where a passive promoted the causee, and an
      unsaid object left out, so the causee is the object
     */
    private static Spine Flattened(Speech speech, Spine spine, Event caused, string verb, ValueList<VerbLayer> derived)
    {
        caused = Reflected(speech, caused, caused.Subject.Value is Promoted ? spine.Event.Subject : caused.Subject);
        var doing = (Doing)caused.Predicate.Value!;
        ValueList<Oblique> obliques = [.. caused.Obliques, .. spine.Event.Obliques];
        var causee = caused.Subject;
        var (@object, marked) = doing.Object is { Value: not Unspecified } kept
            ? (kept, new Oblique(obliques.Any(o => o.Role == Role.Recipient) ? Role.Agent : Role.Recipient, causee, Configuration.At))
            : (causee, (Oblique?)null);
        return spine with
        {
            Event = spine.Event with
            {
                Predicate = new Doing(verb, @object),
                Obliques = [.. marked is { } said ? [said] : Array.Empty<Oblique>(), .. obliques],
                Adverbs = [.. caused.Adverbs, .. spine.Event.Adverbs],
            },
            Derived = derived,
            Caused = true,
        };
    }

    //a causing said with 'make', whose complement is what's caused, with the causee as its own subject
    private static Spine Periphrastic(Spine spine, Causing causing) => spine with
    {
        Event = spine.Event with { Predicate = new Doing(Language.MakeMeaning, (Argument)(Complement)new Wanted(causing.Caused)) },
        Caused = true,
    };

    /*
      a passive of a causing, in a language with a passive. Said as one verb, it's that verb's
      passive, its subject what was promoted, so the causee stays a recipient or an agent where what
      was caused had an object that was promoted, as in 'the fish was fed to the dogs', and the object
      stays where the causee was, as in 'the dogs were fed the fish'. Said with 'make', a promoted
      causee is the subject of the passive 'make', sharing it with what's caused, as in 'he was made
      to wait', and an object promoted out of what's caused is said in the active, as a language
      without a passive says it
     */
    private static Spine CausedPassive(Speech speech, Spine spine, Done done, Causing causing)
    {
        if (Compact(speech, causing) is { } compact)
        {
            var flat = Flattened(speech, spine, causing.Caused, compact.Verb, compact.Derived);
            return flat with
            {
                Event = flat.Event with
                {
                    Predicate = new Done((Doing)flat.Event.Predicate.Value!, done.Agent),
                    Obliques = [.. flat.Event.Obliques.Where(o => o.Argument.Value is not Promoted)],
                },
            };
        }
        return causing.Caused.Subject.Value is Promoted
            ? spine with
            {
                Event = spine.Event with { Predicate = new Done(new Doing(Language.MakeMeaning, (Argument)(Complement)new Wanted(causing.Caused with { Subject = new Shared() })), done.Agent) },
                Caused = true,
            }
            : Recast(speech, Active(spine, done));
    }

    //whether the language says this verb with its experiencer marked, as Spanish says gustar 'please'
    private static bool Inverts(Speech speech, string verb) => speech.Language.Experiencers.Inverts(verb, speech.Language.Classes.VerbClassOf(verb));

    /*
      a verb of feeling with its experiencer marked as the language marks one, and what's felt as
      the subject, which the verb agrees with, as Spanish me gusta el pan 'to me pleases the bread'
      has it. Where what's felt is a clause, or nothing, the verb has no subject and agrees as a
      third person singular, as Russian mne nužno idti 'to me needed to go' and mne strašno 'to me
      fearful' do, and the clause stays its object
     */
    private static Spine Inverted(Spine spine, Doing doing)
    {
        var @event = spine.Event;
        var felt = doing.Object is { Value: not (Complement or Quotation or Unspecified) } phrase ? phrase : (Argument?)null;
        return spine with
        {
            Event = @event with
            {
                Predicate = new Doing(doing.Verb, felt is null ? doing.Object : null),
                Subject = felt ?? new Impersonal(),
                Obliques = [new Oblique(Role.Experiencer, @event.Subject, Configuration.At), .. @event.Obliques],
            },
        };
    }

    //an inverted verb's experiencer, which only Inverted puts among a verb's obliques
    private static Oblique? Experiencer(Spine spine) =>
        spine.Event.Predicate.Value is Doing ? spine.Event.Obliques.FirstOrDefault(o => o.Role == Role.Experiencer) : null;

    /*
      what someone has, said as the language says it: with 'have', which takes what's had as its
      object; as a place, with what's had said to be at the owner, marked as a place is, as Russian
      u menja kniga 'at me book' has it, or as a recipient is, as Latin mihi est liber 'to me is a
      book' does; with what's had said to be and the owner as its possessor, as Turkish kitab-ım
      var 'book-my is' has it; or as the owner's companion, said with the copula that says where,
      as Swahili ni-na kitabu 'I-with book' has it, though which copula is a guess. A topic is said
      as it's written, since nothing else has a place for one. What can't take the owner as its
      possessor, a pronoun, things joined, a noun that has a possessor already or an owner a
      relative clause or a question takes out, is said as a place, as Turkish says kitap sen-de
      'the book is at you' beside kitab-ın var 'you have a book'
     */
    private static Spine Possessed(Speech speech, Spine spine, Having having)
    {
        var @event = spine.Event;
        var owner = @event.Subject;
        var had = having.Possessed;
        Spine Existing(Argument pivot, Oblique? at) => spine with { Event = @event with { Predicate = new Existing(at), Subject = pivot } };
        Spine AtOwner(Role role) => Existing(had, new Oblique(role, owner, Configuration.At));
        return speech.Language.PredicativePossession switch
        {
            PredicativePossession.Have => spine with { Event = @event with { Predicate = new Doing(Language.HaveMeaning, had) } },
            PredicativePossession.At => AtOwner(Role.Location),
            PredicativePossession.To => AtOwner(Role.Recipient),
            PredicativePossession.Genitive => owner.Value is not (Gap or QuestionWord)
                && had.Value is NounPhrase { Head.Value: Noun { Possessor: null } noun } phrase
                    ? Existing(phrase with { Head = noun with { Possessor = owner } }, null)
                    : AtOwner(Role.Location),
            PredicativePossession.Topic => spine,
            PredicativePossession.With => spine with { Event = @event with { Predicate = new Being(new Oblique(Role.Companion, had, Configuration.At), new Plain()) } },
            _ => throw new ArgumentOutOfRangeException(nameof(speech), speech.Language.PredicativePossession, null),
        };
    }

    //a verb inflected as a singular noun in a case, as a nominalized verb is, with its zero markers
    //unglossed, as an agreeing adjective's are
    private static IReadOnlyList<Word> AsNoun(Speech speech, Lexeme verb, Case @case)
    {
        var nouns = speech.Language.Paradigms.Nouns;
        var words = nouns.Inflect(verb with { PartOfSpeech = PartOfSpeech.Noun }, nouns.ClassOf(verb.Stem, null), Features(nouns, [Number.Singular, @case])).ToList();
        var main = words.FindIndex(w => w.Root is not null);
        words[main] = words[main] with { Covert = null };
        return words;
    }

    //the pronoun that refers back to something already said, as a resumptive one does to its relative
    //clause's noun, regarded as what it refers back to is
    private static Pronoun Pronominal(Speech speech, Argument argument)
    {
        if (argument.Value is Pronoun pronoun)
        {
            return pronoun;
        }
        var (person, number) = Unhonored(speech, argument);
        var gender = GenderOf(speech, argument);
        return person == Person.First ? new FirstPerson(number, null, gender)
            : person == Person.Second ? new SecondPerson(number, gender)
            : new ThirdPerson(number, gender, RegardOf(argument));
    }

    /*
      how the speaker regards what an argument refers to: a noun phrase's own regard, or a third
      person's, what a gap or a relative word stands for, and what things joined share, if they all
      share one. Anything else is regarded no way in particular, as a clause or a question word is
     */
    private static Regard RegardOf(Argument argument) => argument.Value switch
    {
        NounPhrase phrase => phrase.Regard,
        Pronoun { Value: ThirdPerson third } => third.Regard,
        ReflexivePronoun reflexive => RegardOf(reflexive.Pronoun),
        Argument.Partitive partitive => RegardOf(partitive.Whole.Argument),
        Gap { Head: { } head } => head.Regard,
        RelativeWord word => word.Head.Regard,
        Coordination c when c.Items.Select(RegardOf).Distinct().Count() == 1 => RegardOf(c.Items[0]),
        _ => new Unregarded(),
    };

    //whether a clause, or any of the events it joins, leaves its subject to the main clause
    private static bool SharesSubject(Sentence statement) => statement.Value is Clause clause && clause.StateOfAffairs.Events.Any(e => e.Subject.Value is Shared);

    //a clause with this as the subject it shares, which an event joined in it with a subject of its own
    //doesn't. A command is never under another clause, so it never shares one's subject
    private static Sentence WithSubject(Sentence statement, Argument subject) => statement.Value switch
    {
        Clause { Value: Directive } => statement,
        Clause c => Rebuilt(c, e => e.Subject.Value is Shared ? e with { Subject = subject } : e),
        _ => statement,
    };

    //each statement as it would be said alone, with the language's word for the conjunction between,
    //or nothing where it sets clauses side by side
    public static Rendering Realize(Language language, Hearer hearer, Coordinated<Sentence> coordinated, string translation) => Realize(new Speech(language, hearer, true), (Sentence)coordinated, translation);

    private static ClauseWords Words(Speech speech, Coordinated<Sentence> coordinated)
    {
        IReadOnlyList<Word> between = speech.Language.Conjunctions.BetweenClauses(coordinated.Conjunction) is { } word ? [new Word([word.Root])] : [];
        //each clause has a finite verb of its own, so a suffix marking the two together goes on the last word
        return new([.. Words(speech, coordinated.First).Words, .. between, .. Words(speech, coordinated.Second).Words], null);
    }

    //parts said one after another, with a word between each two, if there is one
    private static IReadOnlyList<Word> Join(IEnumerable<IReadOnlyList<Word>> parts, Lexeme? between) =>
        [.. parts.SelectMany((part, i) => i == 0 || between is null ? part : [new Word([between.Root]), .. part])];

    //an adjective joined to others, which can be compared but can't take a standard of its own yet
    private static Adjective Unstandarded(Adjective adjective) => adjective.Grade is { Value: Comparative { Standard: not null } }
        ? throw new ArgumentException("Adjectives joined can't be compared with standards of their own yet.", nameof(adjective))
        : adjective;

    //a predicate's adjectives and how they're joined: one alone, or several said of the subject
    //together, joined as clauses are, since a predicate is what a clause says
    private static (IReadOnlyList<Adjective> Adjectives, Lexeme? Between)? PredicateAdjectives(Speech speech, Attribute attribute) => attribute.Value switch
    {
        Adjective adjective => ([adjective], null),
        AdjectiveCoordination together => ([.. together.Adjectives.Select(Unstandarded)], speech.Language.Conjunctions.BetweenClauses(together.Conjunction)),
        _ => null,
    };

    /*
      the verb takes the language's imperative for 'you', and for anyone else its hortative or
      jussive, as its subject's person is, where these are like the imperative. Where the language
      has none for this number, or doesn't use them to forbid, it's the ordinary present, as Latin
      forbids with nē and the subjunctive; a hortative particle goes beside the ordinary present,
      outside any negation, as in 'let's not go'. Only the prohibitive negator says 'don't', if
      there is one, as Latin nē goes with the jussive too
     */
    private static VerbComplex Commanded(Speech speech, Respectful verb, Argument subject, bool negative)
    {
        var commands = speech.Language.Commands;
        var (person, number) = AgreementOf(speech, subject);
        IReadOnlyList<VerbLayer> negation = [.. NegationLayers(commands.Prohibitive ?? speech.Language.Negation, negative)];
        var told = person == Person.Second;
        var marker = negative && !commands.Imperatives.Forbid ? null
            : told ? commands.Imperatives.MarkerFor(number)
            : commands.Hortatives switch
            {
                Hortatives.Markers markers => person == Person.First ? markers.Hortative : markers.Jussive,
                Hortatives.Particles => (ImperativeMarker?)null,
            };
        if (marker.HasValue)
        {
            return new VerbComplex(verb.Verb, [.. verb.Layers, .. negation, .. RegisterLayers(speech)], new Finiteness.Imperative(marker.GetValueOrDefault()));
        }
        Finiteness present = new Finiteness.Finite(Tense.Present, Viewpoint.Imperfective, subject);
        return !told && commands.Hortatives.Value is Hortatives.Particles particle
            ? new VerbComplex(verb.Verb, [.. verb.Layers, .. negation, new VerbMarker(new Free(person == Person.First ? particle.Hortative : particle.Jussive, particle.Side), Reach.Edge), .. RegisterLayers(speech)], present)
            : new VerbComplex(verb.Verb, [.. verb.Layers, .. negation, .. RegisterLayers(speech)], present);
    }

    //a clause that states something, with what's folded into its verb, and with words said where its obliques go, before them
    private static ClauseWords Words(Speech speech, Spine spine, IReadOnlyList<Word> adverbs, bool dropSubject) => spine.Tense is not null
        ? Words(speech, Recast(speech, Fold(speech, spine)), new Balanced(adverbs, dropSubject))
        : throw new ArgumentException("A command folds nothing into its verb.", nameof(spine));

    /*
      a clause's rank: balanced, its verb as it would be in a clause of its own, which for a
      statement is finite, with its tense and its operators, and words said where its obliques go,
      before them, and for a command is its imperative; or deranked, its verb bare of tense and
      agreement, or a noun in the case of the role it's marked as, without its subject where it
      shares the main clause's, and the whole clause in the role's adposition
     */
    private union Rank(Balanced, Deranked);
    //a balanced clause leaves out its subject where the one joined before it has said it
    private record Balanced(IReadOnlyList<Word> Adverbs, bool DropSubject);
    private record Deranked(bool DropSubject, RoleMarker? Marker);

    /*
      a clause said at its rank, with its predicate's own words. Only a statement is deranked, and a
      passive one is said only in a language with a passive
     */
    private static ClauseWords Words(Speech speech, Spine spine, Rank rank)
    {
        if (spine.Tense is null && rank.Value is not Balanced)
        {
            throw new ArgumentException("A command is said balanced.", nameof(rank));
        }
        if (ConjoinedManner(speech, spine, rank) is { } conjoined)
        {
            return conjoined;
        }
        return spine.Event.Predicate switch
        {
            //an inverted verb honors its experiencer, as Korean honors a dative experiencer as it does a subject
            Doing doing => Verbal(speech, spine, Said(speech, spine, doing.Verb, Experiencer(spine) is { } felt ? spine.Event with { Subject = felt.Argument } : spine.Event, null),
                doing.Object, null, rank),
            Done when spine.Tense is null => throw new ArgumentException("A command can't be passive yet.", nameof(spine)),
            //a passive of a causing keeps the object or the causee that wasn't promoted
            Done { Active.Value: Doing doing } done => Verbal(speech, spine, Said(speech, spine, doing.Verb, spine.Event,
                speech.Language.Passive ?? throw new ArgumentException("A language without a passive says it as the active.", nameof(spine))),
                doing.Object is { Value: not Promoted } kept ? kept : (Argument?)null, done.Agent, rank),
            Done => throw new ArgumentException("A passive of a causing is recast as one verb's or 'make''s before it's said.", nameof(spine)),
            Causing => throw new ArgumentException("A causing is recast before it's said.", nameof(spine)),
            Being { Attribute.Value: Adjective { Grade.Value: Comparative compared } } being => ComparativeWords(speech, spine, being, compared, rank),
            Being being => Copular(speech, spine, being, rank, []),
            Existing existing => Existential(speech, spine, existing, null, rank),
            Having when spine.Tense is null => throw new ArgumentException("A command can't say what someone has yet.", nameof(spine)),
            Having having => Topical(speech, spine, having, rank),
        };
    }

    /*
      what someone has said with the owner as its topic, 'as for me, a book is': the owner first,
      in the case a subject takes, as there's no topic marker yet, then a clause saying that what's
      had is. A pronoun is said even where subjects are dropped, since the verb agrees with what's
      had and not with it, and only a topic the clause before has said is left out. Only a
      language whose possession is a topic says it so, since the others' are recast as a clause
      they say
     */
    private static ClauseWords Topical(Speech speech, Spine spine, Having having, Rank rank)
    {
        if (rank.Value is not Balanced balanced || speech.Language.PredicativePossession != PredicativePossession.Topic)
        {
            throw new ArgumentException("Only a balanced clause in a language whose possession is a topic says what someone has with its owner as a topic.", nameof(rank));
        }
        IReadOnlyList<Word> topic = balanced.DropSubject ? [] : Inflect(speech, spine.Event.Subject, Role.IntransitiveSubject);
        var said = Existential(speech, spine with { Event = spine.Event with { Predicate = new Existing(null), Subject = having.Possessed } }, new Existing(null), spine.Event.Subject, balanced with { DropSubject = false });
        return new([.. topic, .. said.Words], said.Finite);
    }

    /*
      a clause's subject's words, unsaid in a command to 'you', even in a language that says its
      pronouns, as in English, and in a deranked clause that shares its subject. Anyone else a
      command has do something is said as any subject is, as 'let the dog sleep' says the dog, and
      so is a polite 'you' that agrees as a third person, whose command is a jussive, as German
      setzen Sie sich says Sie and Spanish siéntese leaves usted unsaid as it does any pronoun
     */
    private static IReadOnlyList<Word> SubjectWords(Speech speech, Spine spine, Rank rank, Role role) =>
        spine.Tense is null && spine.Event.Subject.Value is Pronoun && AgreementOf(speech, spine.Event.Subject).Person == Person.Second
            || rank.Value is Deranked { DropSubject: true } or Balanced { DropSubject: true } ? [] : Subject(speech, spine.Event.Subject, role);

    //the words said where a statement's obliques go, before them, as a question's 'why' or 'how' is
    private static IReadOnlyList<Word> AdverbsOf(Rank rank) => rank.Value is Balanced balanced ? balanced.Adverbs : [];

    /*
      a verb as a clause says it at its rank, with its passive and its operators. A deranked verb
      has no auxiliary to take its place, so it's the clause's verb, without its aspects, which it
      loses with its tense. A command's is said to its subject's person and number
     */
    private static VerbComplex Complex(Speech speech, Respectful verb, Spine spine, Rank rank) => rank switch
    {
        Balanced => spine.Tense is { } tense
            ? Complex(speech, verb, tense, spine.Operators, spine.Event.Subject)
            : Commanded(speech, verb, spine.Event.Subject, spine.IsNegated),
        Deranked deranked => new VerbComplex(verb.Verb, Layers(speech, [.. spine.Operators.Where(o => AspectualOf(o) is null)], verb.Layers).Layers,
            deranked.Marker is { Case: { } @case, Adposition: null } ? new Finiteness.Nominalized(@case) : new Finiteness.Bare()),
    };

    /*
      a clause with a verb: its subject, its verb and its object, if it has one, in the language's
      order. In a passive one, its patient is the subject and takes the case of an intransitive one,
      which in an ergative language is the one it had already, and the verb agrees with it; the
      agent, if there is one, goes before the other obliques, marked for its role. A language
      without a passive says the active instead, as real ones do, with the agent as its subject, or
      'they' where nobody says who.
      An inverted verb's experiencer goes where a subject would, as it does in Spanish a mí me
      gusta el pan and Hindi mujhe roṭī pasand hai 'to me bread pleasing is', unsaid where a
      subject would be, and shares its subject with a clause it takes, as Russian mne nužno idti
      'to me needed to go' does. What's felt goes where an object would, in a subject's case
     */
    private static ClauseWords Verbal(Speech speech, Spine spine, Respectful verb, Argument? @object, Argument? agent, Rank rank)
    {
        var @event = spine.Event;
        var subject = @event.Subject;
        var experiencer = Experiencer(spine);
        var concorded = Concord(speech, spine, subject, @object, [.. Given(agent), .. ObliqueArguments(@event.Obliques)]);
        var complex = Complex(speech, verb, concorded, rank);
        var (inPlace, last) = Object(speech, @object, experiencer?.Argument ?? subject);
        var role = @object is null || @event.Predicate.Value is Done ? Role.IntransitiveSubject : Role.TransitiveSubject;
        var (first, second) = experiencer is null
            ? (SubjectWords(speech, spine, rank, role), inPlace)
            : (rank.Value is Deranked { DropSubject: true } or Balanced { DropSubject: true } ? [] : Oblique(speech, experiencer),
                Subject(speech, subject, role) is [_, ..] felt ? [.. felt, .. inPlace ?? []] : inPlace);
        ValueList<Oblique> obliques = [.. @event.Obliques.Where(o => o != experiencer)];
        IReadOnlyList<Word> agentWords = agent.HasValue ? Marked(speech, agent.GetValueOrDefault(), Role.Agent) : [];
        IReadOnlyList<Word> words = [.. Flat(Order(speech.Language.WordOrder, first, Linearized(speech, complex), second,
            WhereObliquesGo(speech, [(Closeness.Reason, AdverbsOf(rank)), (Closeness.Complement, agentWords), .. Adverbials(speech, @event.Adverbs, obliques)]))), .. last];
        return new(rank.Value is Deranked { Marker: { } marker } ? WithAdposition(words, marker.Adposition) : words, complex.Outermost.Root);
    }

    //a passive said as the active, with its subject where it was promoted from and its agent as the subject, or 'they' where nobody says who
    private static Spine Active(Spine spine, Done done) => spine with
    {
        Event = spine.Event with
        {
            Predicate = done.Active.Refilled(a => a.Value is Promoted ? spine.Event.Subject : a).AsPredicate,
            Subject = done.Agent.HasValue ? done.Agent.GetValueOrDefault() : (Pronoun)new ThirdPerson(Number.Plural, null, new Unregarded()),
        },
    };

    //a clause's adverbs and obliques, each with how near the verb it goes
    //the oblique is said before it's ranked, so that a role that's no oblique's says so
    private static IReadOnlyList<(Closeness Rank, IReadOnlyList<Word> Words)> Adverbials(Speech speech, ValueList<Adverbial> adverbs, ValueList<Oblique> obliques) =>
        [.. adverbs.Select(a => (ModifierOrder.Of(a), Adverbial(speech, a))), .. obliques.Select(o =>
        {
            var words = Oblique(speech, o);
            return (ModifierOrder.Of(o.Role), words);
        })];

    //what goes where obliques go, nearest the verb first after it, and mirrored before it, so that the
    //nearest is beside the verb, or the object where the object comes between
    private static IReadOnlyList<Word> WhereObliquesGo(Speech speech, IEnumerable<(Closeness Rank, IReadOnlyList<Word> Words)> modifiers) =>
        ModifierOrder.Arranged(modifiers, beforeHead: speech.Language.WordOrder.ObliquePosition != ObliquePosition.AfterVerbAndObject);

    /*
      an adverb is its own root, uninflected. One saying how is made from its adjective as the
      language makes them, with 'very' beside the adjective if it has it, outside the adverb's marker,
      as in 'very slowly'
     */
    private static IReadOnlyList<Word> Adverbial(Speech speech, Adverbial adverbial)
    {
        switch (adverbial)
        {
            case Adverb adverb:
                return [new Word([speech.Language.WordCoiner.Adverb(adverb.Meaning).Root])];
            //a standard's manner is left out where it's the comparison's, as in 'than they started before'
            case Manner { Adjective.Grade.Value: DegreeGap }:
                return [];
            case Manner manner:
            {
                //made from the graded adjective, as Hungarian gyors-abb-an 'quick-CMPR-ADV' is, so its marker goes outside the grade's
                var root = speech.Language.WordCoiner.Adjective(manner.Adjective.Meaning).Root;
                var graded = Graded(speech, [new Word([root])], root, manner.Adjective);
                var words = speech.Language.Manner is { } marker ? marker.Place(graded, graded.ToList().FindIndex(w => w.Realizes(root)), Reach.Edge) : graded;
                return WithStandards(speech, words, Standards(manner.Adjective));
            }
            //a question asks with it, and moves it where questions move their words
            case QuestionAdverbial asked:
                return [new Word([speech.Language.Questions.Adverbs[asked.Word].Root])];
            default:
                throw new InvalidOperationException();
        }
    }

    /*
      an oblique takes its role's case, and its adposition, if the role has one, before or after it,
      and its configuration's marker, if it has one the language tells apart from At. A gap leaves
      nothing of its role behind, adposition and all, since stranding one, as English 'the house I
      live in' does, is rare outside Germanic
     */
    private static IReadOnlyList<Word> Oblique(Speech speech, Oblique oblique)
    {
        if (oblique.Argument.Value is Gap)
        {
            return [];
        }
        if (!LanguageGenerator.Oblique.Roles.Contains(oblique.Role))
        {
            throw new ArgumentException($"{oblique.Role} isn't an oblique role.", nameof(oblique));
        }
        if (oblique.Configuration != Configuration.At && !LanguageGenerator.Oblique.Spatial.Contains(oblique.Role))
        {
            throw new ArgumentException($"Only a role saying where takes a configuration, not {oblique.Role}.", nameof(oblique));
        }
        return speech.Language.Configurations.Markers.TryGetValue(oblique.Configuration, out var marker)
            ? Placed(speech, oblique.Argument, oblique.Role, marker)
            : Marked(speech, oblique.Argument, oblique.Role);
    }

    /*
      a place with its configuration and its role's marker together.
      A relational noun is possessed by the place and takes the role's marker itself, as Turkish
      masa-nın alt-ın-da is 'table-GEN bottom-3SG-LOC' for 'under the table'.
      An adposition goes beside the place with the role's case, if the role has one, as Latin sub
      mensā 'under the table' has the ablative, and the case it governs otherwise. A role marked by an
      adposition keeps it outside, as English says 'from under the table', except a location, whose
      plain 'at' the configuration's word replaces.
      A localization goes in the noun beside the role's case, and the role's adposition, if it has one,
      outside it
     */
    private static IReadOnlyList<Word> Placed(Speech speech, Argument place, Role role, ConfigurationMarker marker)
    {
        var path = speech.Language.RoleMarkers[role];
        switch (marker.Value)
        {
            case RelationalNoun noun:
                return Marked(speech, new NounPhrase(new Noun(noun.Meaning, [], null, One(place), place), null, new Unregarded()), role);
            case SpatialAdposition adposition:
            {
                var @case = (path.Adposition is null ? path.Case : adposition.Governs) ?? Citation(speech);
                var phrase = WithAdposition(Inflect(speech, place, @case, Localization.None), adposition.Adposition);
                return role == Role.Location ? phrase : WithAdposition(phrase, path.Adposition);
            }
            case SpatialCase spatial:
                return WithAdposition(Inflect(speech, place, CaseFor(speech, path), spatial.Localization), path.Adposition);
            default:
                throw new InvalidOperationException();
        }
    }

    //a phrase marked for a role: its case, and its adposition, if the role has one, before or after it
    private static IReadOnlyList<Word> Marked(Speech speech, Argument argument, Role role)
    {
        if (argument.Value is Gap)
        {
            return [];
        }
        if (role == Role.Similative)
        {
            return Likened(speech, argument);
        }
        return WithAdposition(Inflect(speech, argument, role), speech.Language.RoleMarkers[role].Adposition);
    }

    private static IReadOnlyList<Word> WithAdposition(IReadOnlyList<Word> phrase, Adposition? adposition) => adposition switch
    {
        null => phrase,
        { Type: AdpositionType.Preposition } a => [new Word([a.Lexeme.Root]), .. phrase],
        { } a => [.. phrase, new Word([a.Lexeme.Root])],
    };

    //what something is likened to, in the plain case a subject takes, with the language's word for
    //'like' on its side of the phrase, or its affix on the phrase's edge, outside everything else
    private static IReadOnlyList<Word> Likened(Speech speech, Argument argument)
    {
        var phrase = Inflect(speech, argument, Role.IntransitiveSubject);
        return speech.Language.Similative switch
        {
            Similative.Word word => word.BeforeStandard ? [new Word([word.Like.Root]), .. phrase] : [.. phrase, new Word([word.Like.Root])],
            Similative.Affix affix => ((Exponent)affix.Marker).Place(phrase, affix.Marker.Side == Side.Before ? 0 : phrase.Count - 1, Reach.Edge),
        };
    }


    /*
      a copular clause's complement goes where an object would, so it precedes the copula in an OV
      language, as in Turkish and Japanese, and follows it in a VO one. Where adjectives are verbal,
      the adjective takes the verb's place instead, with no copula. A standard of comparison, if the
      clause has one, goes as Standing says, and a comparative's marker, if it has one, goes on the
      adjective, whether it's verbal or not. A copula with a modal is never dropped, since the modal
      goes with it, as Russian has no copula in ty ostorožen 'you are careful' but has one in ty
      dolžen byt' ostorožen 'you must be careful', and neither is one with a perfect's or a
      progressive's marker
      A command keeps its copula even in a language that drops it in the present, since a command
      isn't a statement about the present: Russian has no copula in 'you are careful' but has one
      in bud' ostorozhen 'be careful'. Its verbal adjective takes the imperative itself, and its
      predicate noun or adjective is what it would be said of its subject
      A copula-like verb is said in the copula's place, and never dropped, since it says something
      be doesn't. Its adjective is its complement even where adjectives are verbs, said bare beside
      it as Mandarin biàn dà 'become big' has it, but for becoming in a language that says it with
      an affix, which makes a verb of the adjective, as Turkish kalın-laş 'thick-INCH' does
     */
    private static ClauseWords Copular(Speech speech, Spine spine, Being being, Rank rank, IReadOnlyList<Word> standard)
    {
        if (rank.Value is not Balanced balanced || spine.HasPhase)
        {
            throw new ArgumentException("Only a clause with a verb is deranked or said with a phase.", nameof(rank));
        }
        var predication = speech.Language.Predication;
        var copulaLike = speech.Language.CopulaLikeVerbs;
        var @event = spine.Event;
        var subject = @event.Subject;
        IEnumerable<Argument> placed = being.Attribute.Value is Oblique at ? [at.Argument] : [];
        //who it seems so to, marked as the language marks an experiencer, as French il me semble 'it seems to me' has it
        var experiencer = being.Copula.Value is Appearing { Experiencer: { } to } ? new Oblique(Role.Experiencer, to, Configuration.At) : null;
        var concorded = Concord(speech, spine, subject, null, [.. placed, .. Given(experiencer?.Argument), .. ObliqueArguments(@event.Obliques)]);
        var subjectWords = SubjectWords(speech, spine, rank, Role.IntransitiveSubject);
        var beforeAdjective = StandardBeforeAdjective(speech);
        IReadOnlyList<(Closeness Rank, IReadOnlyList<Word> Words)> modifiers =
            [(Closeness.Reason, balanced.Adverbs), .. Adverbials(speech, @event.Adverbs, @event.Obliques), (Closeness.Complement, beforeAdjective ? [] : standard),
                .. experiencer is null ? [] : new[] { (ModifierOrder.Of(Role.Experiencer), Oblique(speech, experiencer)) }];
        IReadOnlyList<Word> Standing(IReadOnlyList<Word> adjective) => beforeAdjective ? [.. standard, .. adjective] : adjective;
        VerbComplex Be(Lexeme copula, IReadOnlyList<VerbLayer> derived) => Complex(speech, new Respectful(copula, [.. derived, .. HonorLayers(speech, subject)]), concorded, rank);
        //the copula-like verb, which is null for be itself
        var verb = being.Copula switch
        {
            Plain => null,
            Becoming => copulaLike.Become,
            Remaining => copulaLike.Remain,
            Appearing appearing => copulaLike.Appear(appearing.Sense),
        };
        bool Drops(bool locational) => verb is null && spine.Tense is { } tense && DropsCopula(speech, concorded, tense, locational);
        var inchoative = being.Copula.Value is Becoming ? copulaLike.Inchoative : null;
        if (PredicateAdjectives(speech, being.Attribute) is var (adjectives, between)
            && (inchoative is not null || verb is null && predication.Adjectives == PredicativeAdjectives.Verbal))
        {
            /*
              a property word inflects as a verb in a language whose adjectives are verbs, or with the
              inchoative's affix, which makes it one, next to its root, and the last one's is the
              finite verb
             */
            IReadOnlyList<VerbLayer> derived = inchoative is { } affix ? [new VerbMarker(affix, Reach.Root)] : [];
            var lexemes = adjectives.Select(a => speech.Language.WordCoiner.Adjective(a.Meaning)).ToList();
            var verbs = lexemes.Select(lexeme => Be(lexeme with { PartOfSpeech = PartOfSpeech.Verb }, derived)).ToList();
            var predicate = Join(adjectives.Select((a, i) => Graded(speech, Linearized(speech, verbs[i]), lexemes[i].Root, a)), between);
            return new(Flat(Order(speech.Language.WordOrder, subjectWords, Standing(predicate), null, WhereObliquesGo(speech, modifiers))), verbs[^1].Outermost.Root);
        }

        /*
          a location is an oblique, and goes where obliques go, with the language's locational copula,
          and so does a companion, which says what its subject has where the language says it so, as
          Swahili ni-na kitabu 'I-with book' does. A likeness, as in 'it tastes like a wet boot', goes
          nearest the verb, as what the verb calls for, with the copula, since it says what something
          is like rather than where
         */
        if (being.Attribute.Value is Oblique oblique)
        {
            if (oblique.Role is not (Role.Location or Role.Companion or Role.Similative))
            {
                throw new ArgumentException($"A copular clause can say where its subject is, what it has or what it's like, but not its {oblique.Role}.", nameof(being));
            }
            if (standard.Count > 0)
            {
                throw new ArgumentException("Only an adjective can be compared.", nameof(being));
            }
            var locational = oblique.Role != Role.Similative;
            modifiers = [(locational ? Closeness.Place : Closeness.Complement, Oblique(speech, oblique)), .. modifiers];
            var be = Drops(locational) && SaysMore([subjectWords, .. modifiers.Select(m => m.Words)]) ? null : Be(verb ?? predication.CopulaFor(locational), []);
            return new(Flat(Order(speech.Language.WordOrder, subjectWords, be is null ? [] : Linearized(speech, be), null, WhereObliquesGo(speech, modifiers))), be?.Outermost.Root);
        }

        /*
          a predicate noun takes the same case as an intransitive subject. A predicate adjective, in a
          language whose adjectives agree, agrees with the subject in number, gender and that case,
          as in Latin canis magnus est 'the dog is big'; otherwise it's just its root
         */
        var complement = being.Attribute.Value is Adjective adjective
            ? Standing(PredicateComplement(speech, adjective, subject))
            : PredicateComplement(speech, being.Attribute, subject);
        var copula = Drops(locational: false) ? null : Be(verb ?? predication.Copula, []);
        return new(Flat(Order(speech.Language.WordOrder, subjectWords, copula is null ? [] : Linearized(speech, copula), complement, WhereObliquesGo(speech, modifiers))), copula?.Outermost.Root);
    }

    /*
      a clause saying that something is, with the language's existential: the verb that says where,
      'have' or a word of its own, which an honored pivot's honorific word for 'exist' takes the
      place of, as Korean gyesida does, and the speaker's humble one, as Japanese orimasu does.
      What goes in the subject's place is the pivot, as a clause saying where it is has it; the
      place, with the pivot in the object's place, as Russian v dome sobaka 'in house dog' and
      Japanese tsukue ni hon ga aru 'desk at book is' have it; nothing, with the pivot there too, as
      Spanish hay un mapa does; or 'there' or 'it', with the place among the obliques. The pivot is
      the object of 'have', in the object's case, and otherwise the subject in whichever place, so
      it takes the subject's case and, where the language's existential agrees, the verb's
      agreement; a verb that doesn't agrees as with 'it'. A negation right over the verb, the
      negation a negative indefinite brings included, takes the negative existential, where there is
      one, in place of both, as Turkish yok-tu 'there wasn't' takes the past. The verb that says
      where is left out as it is in a clause saying where something is, as Russian v dome sobaka has
      none, and its other words never are
     */
    private static ClauseWords Existential(Speech speech, Spine spine, Existing existing, Argument? topic, Rank rank)
    {
        if (rank.Value is not Balanced balanced || spine.HasPhase)
        {
            throw new ArgumentException("Only a clause with a verb is deranked or said with a phase.", nameof(rank));
        }
        if (spine.Tense is not { } tense)
        {
            throw new ArgumentException("A command can't say that something is yet.", nameof(spine));
        }
        //a recipient is who has it, as in Latin mihi est liber 'to me is a book'
        if (existing.Location is { Role: not (Role.Location or Role.Recipient) } other)
        {
            throw new ArgumentException($"A clause saying that something is can say where it is or who has it, but not its {other.Role}.", nameof(existing));
        }
        var language = speech.Language;
        var existential = language.Existential;
        var @event = spine.Event;
        var pivot = @event.Subject;
        var location = existing.Location;
        Pronoun it = new ThirdPerson(Number.Singular, null, new Unregarded());

        var respectful = RespectfulExistential(speech, pivot);
        var pivotRole = PivotRole(speech, pivot);
        var pivotIsObject = pivotRole == Role.DirectObject;
        //what goes in the subject's place when what's said to be doesn't
        ExistentialSubject? standIn = existential.Verb.Pivot switch
        {
            ExistentialPivot.Subject => null,
            ExistentialPivot.Demoted demoted => demoted.Subject,
        };

        Argument? subject = standIn switch
        {
            null => pivot,
            ExistentialSubject.Location => location?.Argument,
            ExistentialSubject.It => it,
            ExistentialSubject.None or ExistentialSubject.There => null,
            _ => throw new ArgumentOutOfRangeException(nameof(existing), standIn, null),
        };
        var @object = standIn is null ? null : (Argument?)pivot;
        var placed = standIn == ExistentialSubject.Location ? null : location;
        //a topic said before it, as an owner is, brings its negation too, as 'nobody has bread' does
        var concorded = Concord(speech, spine, subject, @object,
            [.. topic is { } owner ? [owner] : Array.Empty<Argument>(), .. placed is { } at ? [at.Argument] : Array.Empty<Argument>(), .. ObliqueArguments(@event.Obliques)]);

        var negated = respectful is null && existential.Negative is not null && concorded.Operators is [{ Value: Polarity }, ..];
        var said = negated ? concorded with { Operators = [.. concorded.Operators.Skip(1)] } : concorded;
        var verb = negated ? existential.Negative! : respectful ?? existential.Verb switch
        {
            ExistentialVerb.Locational => language.Predication.CopulaFor(locational: true),
            ExistentialVerb.Have => language.WordCoiner.Verb(Language.HaveMeaning),
            ExistentialVerb.Own own => own.Word,
        };
        var pivotWords = pivotIsObject ? Inflect(speech, pivot, pivotRole) : SubjectWords(speech, spine, rank, pivotRole);
        var subjectWords = standIn switch
        {
            null => pivotWords,
            ExistentialSubject.Location => location is { } where ? Oblique(speech, where) : [],
            ExistentialSubject.None => [],
            ExistentialSubject.There => Oblique(speech, new Oblique(Role.Location, new DemonstrativePlace(Distance.Distal), Configuration.At)),
            ExistentialSubject.It => Subject(speech, it, Role.IntransitiveSubject),
            _ => throw new ArgumentOutOfRangeException(nameof(existing), standIn, null),
        };
        IReadOnlyList<(Closeness Rank, IReadOnlyList<Word> Words)> modifiers =
            [(Closeness.Reason, balanced.Adverbs), .. placed is { } there ? [(Closeness.Place, Oblique(speech, there))] : Array.Empty<(Closeness, IReadOnlyList<Word>)>(),
                .. Adverbials(speech, @event.Adverbs, @event.Obliques)];

        var drops = !negated && respectful is null && existential.Verb.Value is ExistentialVerb.Locational && DropsCopula(speech, said, tense, locational: true)
            && SaysMore([subjectWords, .. standIn is null ? [] : new[] { pivotWords }, .. modifiers.Select(m => m.Words)]);
        IReadOnlyList<VerbLayer> honor = respectful is null && !pivotIsObject ? [.. HonorLayers(speech, pivot)] : [];
        var agreesWith = !pivotIsObject && existential.Verb.Pivot.Agrees ? pivot : it;
        var complex = drops ? null : Complex(speech, new Respectful(verb, honor), said with { Event = said.Event with { Subject = agreesWith } }, rank);
        return new(Flat(Order(language.WordOrder, subjectWords, complex is null ? [] : Linearized(speech, complex),
            standIn is null ? null : pivotWords, WhereObliquesGo(speech, modifiers))), complex?.Outermost.Root);
    }

    //the honorific or humble word that says something is, where it's said of what takes one, or null for the plain one
    private static Lexeme? RespectfulExistential(Speech speech, Argument pivot)
    {
        var politeness = speech.Language.Politeness;
        var honored = Honored(speech, pivot);
        return honored && politeness.Honoring.Words.Contains(LanguageGenerator.Existential.Meaning) ? speech.Language.WordCoiner.Verb(LanguageGenerator.Existential.Meaning, Respect.Honorific)
            : !honored && politeness.Humbling.Words.Contains(LanguageGenerator.Existential.Meaning) && DefersBefore(speech, pivot) ? speech.Language.WordCoiner.Verb(LanguageGenerator.Existential.Meaning, Respect.Humble)
            : null;
    }

    //the role whose case what's said to be takes: the object of 'have', and otherwise the subject, as an
    //honorific or humble word says it as a word of its own does
    private static Role PivotRole(Speech speech, Argument pivot) =>
        RespectfulExistential(speech, pivot) is null && speech.Language.Existential.PivotIsObject ? Role.DirectObject : Role.IntransitiveSubject;

    /*
      a standard of comparison goes right before the adjective in an OV language, as Japanese Taroo
      yori takai 'Taro-from tall' and Turkish kedi-den büyük 'cat-from big' have it, which Dryer finds
      follows the order of object and verb as degree words don't. In a VO language it stays nearest
      the verb where obliques go, which comes after the adjective in all but the few VO languages whose
      obliques go first. An exceeded standard goes the same way, though whether an OV language puts
      its 'exceed' phrase first is a guess
     */
    private static bool StandardBeforeAdjective(Speech speech) => speech.Language.WordOrder.VerbPhraseDirectionality == HeadDirectionality.Final;

    /*
      a locational standard takes its role's case or adposition, and a particle's standard the plain
      case a subject takes, with the particle on its side. A standard that's exceeded is the object
      of a bare verb 'exceed', on the side of it the language puts objects. A conjoined comparison is
      two clauses, the second denying the property of the standard, as in 'Marta is tall, the men
      are not tall'. The adjective is comparative where the language marks it so alongside a
      standard, and always with no standard, which is 'more' than something already known
     */
    private static ClauseWords ComparativeWords(Speech speech, Spine spine, Being being, Comparative compared, Rank rank)
    {
        if (spine.Tense is null || spine.HasModal || rank.Value is not Balanced)
        {
            throw new ArgumentException("Only a clause that states something compares, with no modal yet.", nameof(spine));
        }
        if (!compared.Standard.HasValue)
        {
            return Copular(speech, spine, being, rank, []);
        }
        var standard = compared.Standard.GetValueOrDefault();
        if (!InTwoClauses(speech, standard))
        {
            return Copular(speech, spine, being, rank, StandardWords(speech, standard));
        }
        var plain = Uncompared((Adjective)being.Attribute.Value!);
        var first = Copular(speech, spine, being with { Attribute = plain }, rank, []);
        return Conjoined(first, standard switch
        {
            Argument phrase => Copular(speech, Contrary(spine with { Event = spine.Event with { Subject = phrase, Obliques = [], Adverbs = [] } }),
                being with { Attribute = plain }, new Balanced([], false), []),
            Propositional => Words(speech, Denial(plain, standard)),
        });
    }

    //the two clauses of a conjoined comparison. Both say the same verb, so either's will do, where the first dropped its copula and the second didn't
    private static ClauseWords Conjoined(ClauseWords first, ClauseWords second) => new([.. first.Words, .. second.Words], first.Finite ?? second.Finite);

    //an adjective as each clause of a conjoined comparison says it, plainly, with the 'very' that says 'much' if it has one
    private static Adjective Uncompared(Adjective adjective) =>
        new(adjective.Meaning, adjective.Grade is { Value: Comparative { Differential.Value: Much } } ? new Intensified() : (Grade?)null);

    /*
      a clause whose manner is compared with a standard, in a language that compares with two
      clauses: the clause with its manner said plainly, then the clause again of the standard,
      denying it, with only that manner, as in 'the dog walks fast, the cat doesn't walk fast'. It's
      said balanced and states something, with no modal or phase, as be's comparison is. Null for any
      other clause
     */
    private static ClauseWords? ConjoinedManner(Speech speech, Spine spine, Rank rank)
    {
        var adverbs = spine.Event.Adverbs;
        var at = adverbs.ToList().FindIndex(a => InTwoClauses(speech, a));
        if (at < 0)
        {
            return null;
        }
        if (spine.Tense is null || spine.IsNegated || spine.HasModal || spine.HasPhase || rank.Value is not Balanced)
        {
            throw new ArgumentException("A conjoined comparison of a manner is said only of a clause that states something, not negated and with no modal or phase yet.", nameof(spine));
        }
        var manner = ((Manner)adverbs[at].Value!).Adjective;
        var standard = Standards(manner).Single();
        Adverbial plain = new Manner(Uncompared(manner));
        var first = Words(speech, spine with { Event = spine.Event with { Adverbs = [.. adverbs.Select((a, i) => i == at ? plain : a)] } }, rank);
        var second = standard switch
        {
            Argument phrase => Words(speech, Denied(spine with { Event = spine.Event with { Subject = phrase, Obliques = [], Adverbs = [plain] } }), new Balanced([], false)),
            Propositional => Words(speech, Denial(Uncompared(manner), standard)),
        };
        return Conjoined(first, second);
    }

    //whether an adverb is a manner compared in two clauses, as InTwoClauses says
    private static bool InTwoClauses(Speech speech, Adverbial adverbial) =>
        adverbial.Value is Manner { Adjective.Grade.Value: Comparative { Standard: { } standard } } && InTwoClauses(speech, standard);

    //'exceed' and its object, on the side of it the language puts objects
    private static IReadOnlyList<Word> Exceeding(Speech speech, Comparison.Exceed exceed, IReadOnlyList<Word> @object)
    {
        IReadOnlyList<Word> verb = [new Word([exceed.Verb.Root])];
        return speech.Language.WordOrder.VerbPhraseDirectionality == HeadDirectionality.Initial ? [.. verb, .. @object] : [.. @object, .. verb];
    }

    /*
      an adjective's words with its grade said, wherever the adjective is: 'very' beside it if it's
      intensified, and a comparative's marker where the language marks one, which is always with no
      standard, and with one only where the language marks it alongside a standard. A comparative by
      much takes the language's 'very' until a language has a word of its own for 'much', as Turkish
      çok is both. 'Very' goes on first, so that the comparative's marker is the nearer, as in 'much
      bigger'
     */
    private static IReadOnlyList<Word> Graded(Speech speech, IReadOnlyList<Word> words, Root root, Adjective adjective) => adjective.Grade switch
    {
        null => words,
        { Value: Intensified } => WithMarker(words, root, speech.Language.Intensifier),
        //a standard's own adjective, said where it's the verb, as other degrees of it are
        { Value: DegreeGap } => words,
        { Value: Comparative compared } => Compared(speech, WithMarker(words, root, compared.Differential is { Value: Much } ? speech.Language.Intensifier : (Exponent?)null), root, adjective,
            compared.Standard.HasValue && !speech.Language.Degree.WithStandard ? null : (Exponent?)speech.Language.Degree.Marker),
    };

    //an adjective's words with a marker of degree, if it has one: an affix next to its root, inside
    //any agreement or tense, or a word beside it
    private static IReadOnlyList<Word> WithMarker(IReadOnlyList<Word> words, Root adjective, Exponent? degree) =>
        degree is { } marker ? marker.Place(words, words.ToList().FindIndex(w => w.Realizes(adjective)), Reach.Root) : words;

    /*
      an adjective's words with the comparative's marker, and under an affix, the comparative stem the
      adjective keeps, if any, as good has bett- in bett-er and Latin bonus mel- in mel-ior: Bobaljik
      finds only an affixed comparative ever suppletive. The affix says the comparative, so the stem
      is glossed by its meaning alone, good-CMPR
     */
    private static IReadOnlyList<Word> Compared(Speech speech, IReadOnlyList<Word> words, Root root, Adjective adjective, Exponent? marker)
    {
        var marked = WithMarker(words, root, marker);
        var lexeme = speech.Language.WordCoiner.Adjective(adjective.Meaning);
        if (marker?.Value is not Bound || lexeme.Irregularity.StemIn(StemSlot.Comparative) is not { } stored)
        {
            return marked;
        }
        var at = marked.ToList().FindIndex(w => w.Realizes(root));
        var word = marked[at];
        var stem = word.Stem;
        Word compared = word with { Morphemes = [.. word.Morphemes.Take(stem.Start.Value), .. stored.Stem.Morphemes, .. word.Morphemes.Skip(stem.End.Value)], Lexeme = word.Lexeme ?? lexeme };
        return [.. marked.Take(at), compared, .. marked.Skip(at + 1)];
    }

    /*
      a standard of comparison beside what's compared, marked as the language marks one: in its
      role's case or adposition, in the plain case a subject takes with the particle on its side, or
      as the object of 'exceed'. A clause as the standard is balanced after a particle, as English
      'than it should be' and Russian čem have it, and deranked in the standard's role or as the
      object of 'exceed', as Turkish bekle-diğ-im-den 'expect-NMLZ-1SG-ABL' is 'than I expected'. A
      comparison said in two clauses has its standard in a clause of its own, which InTwoClauses
      says
     */
    private static IReadOnlyList<Word> StandardWords(Speech speech, Standard standard) => standard switch
    {
        Argument phrase => speech.Language.Comparison switch
        {
            Comparison.Locational locational => Marked(speech, phrase, locational.Role),
            Comparison.Particle particle => Than(particle, Inflect(speech, phrase, Role.IntransitiveSubject)),
            Comparison.Exceed exceed => Exceeding(speech, exceed, Inflect(speech, phrase, Role.DirectObject)),
            Comparison.Conjoined => throw new ArgumentException("A conjoined comparison's standard is said in a clause of its own.", nameof(standard)),
        },
        Propositional clause => speech.Language.Comparison switch
        {
            Comparison.Particle particle => Than(particle, Words(speech.Within, (Clause)new Declarative(clause)).Words),
            Comparison.Locational => DerankedWords(speech, clause),
            Comparison.Exceed exceed => Exceeding(speech, exceed, DerankedWords(speech, clause)),
            Comparison.Conjoined => throw new ArgumentException("A conjoined comparison's standard is said in a clause of its own.", nameof(standard)),
        },
    };

    //a clause as a standard is deranked where the language deranks it, which InTwoClauses checks first
    private static IReadOnlyList<Word> DerankedWords(Speech speech, Propositional clause) =>
        (DerankedStandard(speech, clause) ?? throw new ArgumentException("A standard that can't be deranked is said in a clause of its own.", nameof(clause))).Words;

    //a clause as a standard, deranked in the standard's role or as the object of 'exceed', or null
    //where it can't be, as a copular clause or one with a modal can't be yet
    private static ClauseWords? DerankedStandard(Speech speech, Propositional clause) => speech.Language.Comparison switch
    {
        Comparison.Locational locational => AsDeranked(speech, (Clause)new Declarative(clause), dropSubject: false, markedAs: locational.Role),
        Comparison.Exceed => AsDeranked(speech, (Clause)new Declarative(clause), dropSubject: false, markedAs: Role.DirectObject),
        Comparison.Particle or Comparison.Conjoined => null,
    };

    /*
      whether a comparison with this standard is said in two clauses: in a language that compares
      that way, or with a clause as the standard that the language would derank and can't, which
      every language can say in two clauses instead, as in 'it is warm, it should not be warm'
     */
    private static bool InTwoClauses(Speech speech, Standard standard) => speech.Language.Comparison switch
    {
        Comparison.Conjoined => true,
        Comparison.Particle => false,
        Comparison.Locational or Comparison.Exceed => standard.Value is Propositional clause && DerankedStandard(speech, clause) is null,
    };

    //the clause of a comparison said in two clauses that denies the property of its standard: a noun
    //phrase's, said of it, or a clause's own, with its degree said plainly
    private static Sentence Denial(Adjective plain, Standard standard) => standard switch
    {
        Argument phrase => (Clause)new Declarative(new Proposition(new Negated(new Event(new Being(plain, new Plain()), phrase, [], [])), Tense.Present)),
        Propositional clause => (Clause)new Declarative(clause.Rebuilt(p => p with { StateOfAffairs = new Negated(p.StateOfAffairs.Rebuilt(Ungapped)) })),
    };

    //an event with its degree gap said plainly, as a clause denying it says it
    private static Event Ungapped(Event @event) => @event with
    {
        Predicate = @event.Predicate.Value is Being { Attribute.Value: Adjective { Grade.Value: DegreeGap } gapped } being
            ? being with { Attribute = gapped with { Grade = null } }
            : @event.Predicate,
        Adverbs = [.. @event.Adverbs.Select(a => a.Value is Manner { Adjective: { Grade.Value: DegreeGap } gapped } ? new Manner(gapped with { Grade = null }) : a)],
    };

    //the standard an adjective's compared with, if it has one
    private static IEnumerable<Standard> Standards(Adjective adjective) => adjective.Grade is { Value: Comparative { Standard: { } standard } } ? [standard] : [];

    private static IReadOnlyList<Word> Than(Comparison.Particle particle, IReadOnlyList<Word> standard) =>
        particle.BeforeStandard ? [new Word([particle.Than.Root]), .. standard] : [.. standard, new Word([particle.Than.Root])];

    //words with a standard's words on the side of them the language puts standards
    private static IReadOnlyList<Word> WithStandards(Speech speech, IReadOnlyList<Word> words, IEnumerable<Standard> standards)
    {
        var said = standards.SelectMany(s => StandardWords(speech, s)).ToList();
        return said.Count == 0 ? words : StandardBeforeAdjective(speech) ? [.. said, .. words] : [.. words, .. said];
    }

    //a predicate noun or adjective, said of this subject
    private static IReadOnlyList<Word> PredicateComplement(Speech speech, Attribute attribute, Argument subject) => attribute.Value switch
    {
        //a standard's adjective is left out where it's the comparison's, as in 'than it should be', unless it's the verb
        Adjective { Grade.Value: DegreeGap } => [],
        NounPhrase noun => Inflect(speech, noun, Role.IntransitiveSubject),
        AdjectiveCoordination together => Join(together.Adjectives.Select(a => PredicateComplement(speech, Unstandarded(a), subject)), speech.Language.Conjunctions.BetweenClauses(together.Conjunction)),
        Adjective adjective when speech.Language.AdjectiveAgreement == AdjectiveAgreement.Agreement && PredicateAgreementOf(speech, subject) is var (number, gender) =>
            Graded(speech, [AgreeingAdjective(speech, speech.Language.WordCoiner.Adjective(adjective.Meaning),
                Features(speech.Language.Paradigms.Nouns, [number, CaseFor(speech, speech.Language.RoleMarkers[Role.IntransitiveSubject])]),
                gender)], speech.Language.WordCoiner.Adjective(adjective.Meaning).Root, adjective),
        Adjective adjective => Graded(speech, [new Word([speech.Language.WordCoiner.Adjective(adjective.Meaning).Root])], speech.Language.WordCoiner.Adjective(adjective.Meaning).Root, adjective),
        _ => throw new ArgumentException("A predicate is a noun or an adjective.", nameof(attribute)),
    };

    //a language that drops subject pronouns leaves the verb's agreement, if any, to say who
    private static IReadOnlyList<Word> Subject(Speech speech, Argument subject, Role role) =>
        subject.Value is Pronoun && speech.Language.Pronouns.DropsSubjects ? [] : Inflect(speech, subject, role);

    /*
      a proposition's words, with words said where its obliques go, before them: its verb with its
      operators, or, where an epistemic modal is a verb, as the complement of that verb, which keeps
      its own. An epistemic modal that isn't a verb is marked on the verb outside everything else
      there, since it judges the whole proposition, as 'he may have to leave' judges an obligation
     */
    private static ClauseWords Words(Speech speech, Propositional propositional, IReadOnlyList<Word> adverbs)
    {
        var (proposition, epistemic, denied) = Judgment(propositional);
        if (JoinsEvents(proposition.StateOfAffairs))
        {
            return epistemic is null && adverbs.Count == 0
                ? Joined(speech, proposition.StateOfAffairs, proposition.Tense)
                : throw new ArgumentException("A judgment or a question over joined states of affairs can't be said yet.", nameof(propositional));
        }
        var spine = Collected(proposition.StateOfAffairs, proposition.Tense);
        if (epistemic is null)
        {
            return Words(speech, spine, adverbs, false);
        }
        var marking = speech.Language.Modals.Markers[epistemic];
        return marking.Value is ModalMarking.Verb verb
            ? ImpersonalModal(speech, verb, proposition, denied, adverbs)
            : Words(speech, spine with { Operators = [.. spine.Operators, epistemic, .. denied ? [Polarity.Negative] : Array.Empty<Operator>()] }, adverbs, false);
    }

    //a proposition, its judgment, if it has one, and whether that's denied, which is as much as is said yet
    private static (Proposition Proposition, EpistemicModality? Epistemic, bool Denied) Judgment(Propositional propositional) => propositional switch
    {
        Proposition proposition => (proposition, null, false),
        Judged { Propositional.Value: Proposition proposition } judged => (proposition, judged.Modality, false),
        Denied { Propositional.Value: Judged { Propositional.Value: Proposition proposition } judged } => (proposition, judged.Modality, true),
        _ => throw new ArgumentException("A proposition is said with one judgment, denied or not, yet.", nameof(propositional)),
    };

    /*
      an epistemic modal verb is said impersonally, with what it judges as the 'that' clause of its
      verb, which keeps its own tense, as Greek borí na éfige 'it-may that he-left' and Hungarian
      lehet, hogy elment 'it may be that he left' do; the same verb said personally is the
      situational modal, as Greek boró na fíjo 'I can leave' is. The modal verb is present, since
      the judgment is the speaker's now, takes 'it' as its subject, which a language that drops its
      pronouns leaves unsaid, and the judgment's denial. Its complement is marked as a proposition,
      and goes last or where the object goes, as one does; a language that deranks propositions
      loses the clause's tense, as it does in any complement
     */
    private static ClauseWords ImpersonalModal(Speech speech, ModalMarking.Verb modal, Proposition judged, bool denied, IReadOnlyList<Word> adverbs)
    {
        Pronoun it = new ThirdPerson(Number.Singular, null, new Unregarded());
        var subject = Subject(speech, it, Role.IntransitiveSubject);
        var verb = new VerbComplex(modal.Word, [.. NegationLayers(speech.Language.Negation, denied), .. RegisterLayers(speech)], new Finiteness.Finite(Tense.Present, Viewpoint.Imperfective, it));
        var (complement, balanced) = ComplementWords(speech, new Said(judged), null);
        var last = balanced && speech.Language.Complementation.Last;
        return new([.. Flat(Order(speech.Language.WordOrder, subject, Linearized(speech, verb), last ? null : complement, WhereObliquesGo(speech, [(Closeness.Reason, adverbs)]))), .. last ? complement : []],
            verb.Outermost.Root);
    }

    /*
      a content question puts its question word first, with the rest of its phrase, where the
      language fronts them, as English does, and otherwise leaves it in its role's own place, as
      Mandarin and Japanese do; 'why' and 'how' go first too, or else where obliques go, as a phrase
      saying why or how would. It needs no other marking. A yes-no question takes the language's
      particle, its affix on the finite verb, or the finite verb first, or nothing but intonation. A
      language that puts the verb first in a yes-no question puts it right after a fronted question
      word in a content one, as German does
     */
    private static ClauseWords Words(Speech speech, Interrogative question)
    {
        var questions = speech.Language.Questions;
        var adverbial = question.Propositional.Proposition.StateOfAffairs.Event.Adverbs.Select(a => a.Value).OfType<QuestionAdverbial>().FirstOrDefault();
        var stated = Rebuilt(question.Propositional, e => e with { Adverbs = [.. e.Adverbs.Where(a => a.Value is not QuestionAdverbial)] });
        var asked = Asked(speech, stated.Proposition);
        if (asked is null && adverbial is null)
        {
            var said = Words(speech, stated, []);
            return new(Polar(speech, said.Words, said.Finite), said.Finite);
        }
        IReadOnlyList<Word> adverb = adverbial is { } which ? [new Word([questions.Adverbs[which.Word].Root])] : [];
        if (!questions.FrontsQuestionWords)
        {
            return Words(speech, stated, adverb);
        }
        //a fronted phrase leaves a gap where it would be
        var (words, finite) = Words(speech, Rebuilt(stated, e => e.Refilled(a => a.Value is QuestionWord ? new Gap(null) : a)), []);
        return new([.. adverb, .. asked ?? [], .. questions.Polar.Value is PolarQuestionMarking.ByInversion ? Inverted(words, finite) : words], finite);
    }

    /*
      a yes-no question's marker: a particle first, last or after the first word, or an affix on the
      finite verb outside everything else on it, or on the last word where there's no verb, as a
      copular clause that drops its copula has none, the way Turkish puts mi on the predicate
     */
    private static IReadOnlyList<Word> Polar(Speech speech, IReadOnlyList<Word> clause, Root? finite) => speech.Language.Questions.Polar switch
    {
        PolarQuestionMarking.ByParticle { Position: QuestionParticlePosition.Initial } p => [Word.Marker(p.Marker, Lean.Forward), .. clause],
        PolarQuestionMarking.ByParticle { Position: QuestionParticlePosition.Final } p => [.. clause, Word.Marker(p.Marker, Lean.Back)],
        //a particle in second place leans on the first word, as Latin -ne does
            PolarQuestionMarking.ByParticle p => [.. clause.Take(1), Word.Marker(p.Marker, Lean.Back), .. clause.Skip(1)],
        PolarQuestionMarking.ByAffix a => Affixed(clause, a, finite),
        PolarQuestionMarking.ByInversion => Inverted(clause, finite),
        PolarQuestionMarking.ByIntonation => clause,
    };

    private static IReadOnlyList<Word> Affixed(IReadOnlyList<Word> clause, PolarQuestionMarking.ByAffix affix, Root? finite)
    {
        List<Word> words = [.. clause];
        var at = words.FindLastIndex(w => w.Root is { } r && r == finite);
        at = at < 0 ? words.Count - 1 : at;
        words[at] = affix.Marker.On(words[at], Reach.Edge);
        return words;
    }

    //the finite verb first, leaving any negation or other verb behind, as German hast du ihn nicht
    //gesehen? 'didn't you see him?' does. A clause that drops its copula has nothing to move
    private static IReadOnlyList<Word> Inverted(IReadOnlyList<Word> clause, Root? finite)
    {
        List<Word> words = [.. clause];
        var at = words.FindIndex(w => w.Root is { } r && r == finite);
        if (at < 0)
        {
            return words;
        }
        var verb = words[at];
        words.RemoveAt(at);
        return [verb, .. words];
    }

    //the phrase a statement asks with, if it has one: its question word, with the role's case and adposition
    private static IReadOnlyList<Word>? Asked(Speech speech, Proposition proposition) =>
        FillersOf(speech, proposition).FirstOrDefault(f => f.Argument.Value is QuestionWord) is { } filler ? Phrase(speech, filler) : null;

    //what fills each of a clause's roles, as the language says it once it's recast
    private static IEnumerable<Filler> Roles(Speech speech, Sentence statement) => statement.Value switch
    {
        Clause { Value: Declarative stated } => FillersOf(speech, stated.Propositional.Proposition),
        _ => [],
    };

    private static IEnumerable<Filler> FillersOf(Speech speech, Proposition proposition) =>
        FillersOf(speech, Recast(speech, Fold(speech, Collected(proposition.StateOfAffairs, proposition.Tense))));

    /*
      what fills each of a recast clause's roles, and where it says a causing with 'make', those of
      what's caused too, which 'make' takes as a clause. What's said to be is in the role its
      existential puts it in, and an owner that's still a subject is a topic, as Topical says one
     */
    private static IEnumerable<Filler> FillersOf(Speech speech, Spine spine)
    {
        var made = spine.Event.Predicate.Value is Done { Active.Value: Doing passive } ? passive : spine.Event.Predicate.Value as Doing;
        return spine.Caused && made is { Object: { Value: Complement { Value: Wanted wanted } } }
            ? [.. spine.Event.Fillers, .. FillersOf(speech, Recast(speech, Collected(wanted.StateOfAffairs, spine.Tense ?? Tense.Present)))]
            : spine.Event.Predicate.Value switch
            {
                Existing => Existentially(spine.Event.Subject),
                Having having => Existentially(having.Possessed),
                _ => spine.Event.Fillers,
            };
        IEnumerable<Filler> Existentially(Argument pivot) => spine.Event.Fillers.Select(f =>
            f.Oblique is not null ? f : f with { Role = f.Argument.Equals(pivot) ? PivotRole(speech, pivot) : Role.IntransitiveSubject });
    }

    /*
      a verb with its passive and the operators over its event in their scope order, innermost first,
      as the Mirror Principle has it, and outside them a modal folded into it, as 'want' or an
      epistemic marker is, with that modal's own negation. Each marker goes next to what's inside
      it: an affix nearer the root, a particle nearer the verb. A modal verb or an aspect's auxiliary
      takes the layers outside it, the tense and the agreement, and what's inside it goes bare beside
      it, as in French il ne peut pas nager 'he can't swim' and English 'must have gone'. The passive
      goes nearest the root, as voice nearly always does, and an inceptive or cessative next, as
      'begin to be seen' begins what's passive.
      The outermost verb inflects for the tense and viewpoint the aspects said on it give, as
      Aspects.Inflection has them. An aspect's auxiliary says a state, having done or being at it,
      so it's an imperfective to what's outside it
     */
    private static VerbComplex Complex(Speech speech, Respectful verb, Tense tense, ValueList<Operator> operators, Argument subject)
    {
        var (layers, outermost) = Layers(speech, operators, verb.Layers);
        var (said, inflected) = speech.Language.Aspects.Inflection(tense, outermost);
        return new VerbComplex(verb.Verb, [.. layers, .. RegisterLayers(speech)], new Finiteness.Finite(said, inflected, subject));
    }

    /*
      the register's affix, outermost on the verb of a clause of the line's own, outside tense,
      aspect and negation, as Korean's endings are, and inside a question's affix, which goes on
      after, as Japanese -masu-ka has the question last
     */
    private static IEnumerable<VerbLayer> RegisterLayers(Speech speech) =>
        speech.Register is { Value: Bound bound } ? [new VerbMarker(bound, Reach.Edge)] : [];

    /*
      the affix for an honored subject, next to the root, outside only the passive, as Korean
      ga-si-eoss-da 'went' has -si- inside the past -eoss-. It's agreement, so it goes in any clause
      whose subject is honored, not only the line's own, as Korean o-si-n bun 'the person who came'
      has it in a relative clause. A shared subject's honor isn't known where it's left out
     */
    private static IEnumerable<VerbLayer> HonorLayers(Speech speech, Argument subject) =>
        speech.Language.Politeness.Honoring.Verb.Value is Bound bound && Honored(speech, subject) ? [new VerbMarker(bound, Reach.Root)] : [];

    //a verb, and the markers next to its root: those it's derived with, its passive and its affix for respect, if any
    private record Respectful(Lexeme Verb, IReadOnlyList<VerbLayer> Layers);

    /*
      the verb a clause says, with the markers it's derived with innermost, then its passive, as
      Turkish öl-dür-ül-dü 'die-CAUS-PASS-PST' has it after Baker's Mirror Principle, then its
      affix for respect
     */
    private static Respectful Said(Speech speech, Spine spine, string meaning, Event @event, Passive? passive)
    {
        var respected = Respected(speech, meaning, @event, passive is not null || spine.Caused);
        return respected with { Layers = [.. spine.Derived, .. PassiveLayers(passive), .. respected.Layers] };
    }

    /*
      the verb a clause says for its meaning, and its affix for respect. An honored subject's act
      takes the language's honorific word, as Korean jumusida is 'sleep' for someone honored, in
      place of the affix it would otherwise take, since the word carries the honor, as gyesida has
      -si- inside it. An act toward someone honored by a subject who isn't takes the humble word, as
      Korean deurida is 'give' to someone honored, or otherwise the affix for it, as Middle Korean
      -zop- was. Humble words that defer to the hearer go on the speaker's own acts said to an honored
      hearer too, as Japanese mairu 'come' does, but an affix needs a target. A passive keeps its
      plain verb, since nothing honors an act by who it was done to, and so does a causing, whose
      verb says what the causee does
     */
    private static Respectful Respected(Speech speech, string meaning, Event @event, bool plain)
    {
        var politeness = speech.Language.Politeness;
        var coiner = speech.Language.WordCoiner;
        var subject = @event.Subject;
        if (plain || Honored(speech, subject))
        {
            return !plain && politeness.Honoring.Words.Contains(meaning)
                ? new(coiner.Verb(meaning, Respect.Honorific), [])
                : new(coiner.Verb(meaning), [.. HonorLayers(speech, subject)]);
        }
        var toward = TowardHonored(speech, @event);
        if (politeness.Humbling.Words.Contains(meaning) && (toward || DefersBefore(speech, subject)))
        {
            return new(coiner.Verb(meaning, Respect.Humble), []);
        }
        return new(coiner.Verb(meaning), politeness.Humbling.Verb.Value is Bound bound && toward ? [new VerbMarker(bound, Reach.Root)] : []);
    }

    //whether an act is toward someone honored: its object, its recipient, or a person it goes to, as in 'I visited the king'
    private static bool TowardHonored(Speech speech, Event @event)
    {
        IEnumerable<Argument> targets = [.. @event.Predicate.Value is Doing { Object: { } target } ? [target] : Array.Empty<Argument>(),
            .. @event.Obliques.Where(o => o.Role is Role.Recipient or Role.Goal).Select(o => o.Argument)];
        return targets.Any(t => Honored(speech, t));
    }

    //whether a humble word goes on this subject's act for the hearer's sake: the speaker's own, 'I' or an exclusive 'we', said to a hearer they defer to
    private static bool DefersBefore(Speech speech, Argument subject) =>
        speech.Language.Politeness.Humbling.Reach == HumbleReach.TargetOrHearer
        && subject.Value is Pronoun { Value: FirstPerson first } && first.Clusivity != Clusivity.Inclusive
        && speech.Language.Politeness.DefersTo(speech.Hearer);

    //a verb's layers, in scope order, and the aspects said on its outermost verb, which each auxiliary starts again
    private static (IReadOnlyList<VerbLayer> Layers, IReadOnlyList<Aspectual> Outermost) Layers(Speech speech, ValueList<Operator> operators, IReadOnlyList<VerbLayer> own)
    {
        List<VerbLayer> layers = [.. own];
        List<Aspectual> outermost = [];
        void Add(VerbLayer layer)
        {
            layers.Add(layer);
            if (layer.Value is Auxiliary)
            {
                outermost.Clear();
            }
        }
        void Aspect(Aspectual aspect)
        {
            switch (speech.Language.Aspects.MarkingOf(aspect)?.Value)
            {
                case null:
                    outermost.Add(aspect);
                    break;
                case Bound b:
                    Add(new VerbMarker(b, Reach.Root));
                    outermost.Add(aspect);
                    break;
                case Free f:
                    Add(new VerbMarker(f, Reach.Root));
                    outermost.Add(aspect);
                    break;
                case AspectMarking.Auxiliary a:
                    Add(new Auxiliary(speech.Language.AuxiliaryVerb(a, aspect), a.BeforeVerb ? Side.Before : Side.After));
                    outermost.Add(Viewpoint.Imperfective);
                    break;
            }
        }
        foreach (var @operator in operators)
        {
            switch (@operator)
            {
                case Polarity:
                    layers.AddRange(NegationLayers(speech.Language.Negation, true));
                    break;
                case SituationalModality modality:
                    Add(ModalLayer(speech.Language.Modals.Markers[modality]));
                    break;
                case EpistemicModality modality:
                    Add(speech.Language.Modals.Markers[modality].Value is ModalMarking.Verb
                        ? throw new ArgumentException("An epistemic modal verb is said impersonally, over its clause.", nameof(operators))
                        : ModalLayer(speech.Language.Modals.Markers[modality]));
                    break;
                case Volition:
                    Add(ModalLayer(speech.Language.Complementation.DesiderativeMarking ?? throw new ArgumentException("'Want' folds into a verb only where the language marks it there.", nameof(operators))));
                    break;
                case Phase phase:
                    Add(PhaseLayer(speech.Language.Aspects.MarkingOf(phase) ?? throw new ArgumentException("'Begin' and 'stop' fold into a verb only where the language marks them there.", nameof(operators))));
                    break;
                case Viewpoint viewpoint:
                    Aspect(viewpoint);
                    break;
                case Recurrence recurrence:
                    Aspect(recurrence);
                    break;
                case RelativeTense relative:
                    Aspect(relative);
                    break;
            }
        }
        return (Scoped(layers), outermost);
    }

    //a modal as a layer of the verb: a verb of its own, an affix next to the root or a particle beside the verb
    private static VerbLayer ModalLayer(ModalMarking marking) => marking switch
    {
        ModalMarking.Verb m => new Auxiliary(m.Word, m.BeforeVerb ? Side.Before : Side.After),
        Bound m => new VerbMarker(m, Reach.Root),
        Free m => new VerbMarker(m, Reach.Edge),
    };

    /*
      the layers, with a marker that goes outside the verb's other markers, as a negation does,
      brought in next to what's inside it where something outside it, on the same side of the same
      verb, goes nearer the root or the verb: so a negation goes inside a modal affix it's under, as
      Turkish git-me-meli 'must not go' has it, and outside one it's over, as gid-eme-z 'cannot go'
     */
    private static IReadOnlyList<VerbLayer> Scoped(IReadOnlyList<VerbLayer> layers)
    {
        List<VerbLayer> scoped = [.. layers];
        HashSet<(bool Bound, Side Side)> nearer = [];
        for (var i = scoped.Count - 1; i >= 0; i--)
        {
            switch (scoped[i])
            {
                case Auxiliary:
                    nearer.Clear();
                    break;
                case VerbMarker { Reach: Reach.Root } marker:
                    nearer.Add(SideOf(marker.Exponent));
                    break;
                case VerbMarker { Reach: Reach.Edge } marker:
                    if (nearer.Contains(SideOf(marker.Exponent)))
                    {
                        scoped[i] = marker with { Reach = Reach.Root };
                    }
                    break;
            }
        }
        return scoped;
    }

    //whether a marker is an affix or a word of its own, and on which side
    private static (bool Bound, Side Side) SideOf(Exponent exponent) => exponent switch
    {
        Bound b => (true, b.Side),
        Free f => (false, f.Side),
    };

    //voice sits closer to the root than tense or agreement, as it nearly always does
    private static IEnumerable<VerbLayer> PassiveLayers(Passive? passive) => passive is null ? [] : [new VerbMarker(passive.Exponent, Reach.Root)];

    //an inceptive's or cessative's marker, never an auxiliary, since a language without one says it with a verb
    private static VerbLayer PhaseLayer(AspectMarking phase) => phase switch
    {
        Bound b => new VerbMarker(b, Reach.Root),
        Free f => new VerbMarker(f, Reach.Root),
        AspectMarking.Auxiliary => throw new ArgumentException("A phase isn't marked by an auxiliary.", nameof(phase)),
    };

    //a negation's markers go outside the verb's other affixes, and its words outside its other words
    private static IEnumerable<VerbLayer> NegationLayers(Negation negation, bool negative) =>
        negative ? negation.Markers.Select(m => (VerbLayer)new VerbMarker(m, Reach.Edge)) : [];

    /*
      a verb's words. Where it has an auxiliary, the outermost one takes its inflection and the
      markers outside it, beside everything inside it said bare, so a modal verb goes outside an
      aspect's auxiliary and the verb they share, as Thai tɔ̂ŋ kin sèt 'must eat finish' has it.
      Otherwise it's the verb inflected, with the markers that reach its root put there from the
      outermost in, so each goes nearer the root than the one before, and those that reach the edge
      from the innermost out, so each goes outside the one before
     */
    private static IReadOnlyList<Word> Linearized(Speech speech, VerbComplex complex)
    {
        var layers = complex.Layers;
        var at = layers.ToList().FindLastIndex(l => l.Value is Auxiliary);
        if (at >= 0 && layers[at].Value is Auxiliary auxiliary)
        {
            var inside = Linearized(speech, complex with { Layers = [.. layers.Take(at)], Finiteness = new Finiteness.Bare() });
            var outside = Linearized(speech, new VerbComplex(auxiliary.Verb, [.. layers.Skip(at + 1)], complex.Finiteness));
            return auxiliary.Side == Side.Before ? [.. outside, .. inside] : [.. inside, .. outside];
        }
        var markers = layers.Select(l => (VerbMarker)l.Value!).ToList();
        var words = Inflected(speech, complex.Verb, complex.Finiteness);
        foreach (var marker in markers.Where(m => m.Reach == Reach.Root).Reverse())
        {
            words = marker.Exponent.Place(words, Exponent.Host(words), Reach.Root);
        }
        foreach (var marker in markers.Where(m => m.Reach == Reach.Edge))
        {
            words = marker.Exponent.Place(words, Exponent.Host(words), Reach.Edge);
        }
        return words;
    }

    //a verb's own words, inflected as its finiteness says, before any of its markers
    private static IReadOnlyList<Word> Inflected(Speech speech, Lexeme verb, Finiteness finiteness) => finiteness switch
    {
        Finiteness.Finite f => Verb(speech, verb, f.Tense, f.Viewpoint, f.Subject),
        Finiteness.Imperative i => i.Marker.On(verb),
        Finiteness.Nominalized n => AsNoun(speech, verb, n.Case),
        Finiteness.Bare => [new Word([verb.Root])],
    };

    //the verb agrees with its subject
    private static IReadOnlyList<Word> Verb(Speech speech, Lexeme verb, Tense tense, Viewpoint aspect, Argument subject)
    {
        var (person, number) = AgreementOf(speech, subject);
        var paradigm = speech.Language.Paradigms.Verbs;
        var words = paradigm.Inflect(verb, speech.Language.ConjugationOf(verb), Features(paradigm, [tense, aspect, person, number])).ToList();
        var genders = speech.Language.Genders;
        var gender = genders.VerbsAgree ? GenderOf(speech, subject) : null;
        if (gender is not null)
        {
            var main = words.FindIndex(w => w.Root is not null);
            words[main] = genders.Agree(words[main], gender, nextToRoot: false);
        }
        return words;
    }

    //the number a noun takes: its own, unless a numeral leaves it singular, as in Turkish üç kurt
    //'three wolf'
    private static Number NumberOf(Speech speech, Noun noun) =>
        noun.Determination.Amount is { Value: Cardinal } && speech.Language.Numerals.NounStaysSingular ? Number.Singular : noun.Number;

    /*
      what a verb or adjective agrees with: a noun is third person, in the number of its word, so
      that a verb is singular with 'three wolf' too, as in Hungarian. Things joined by 'and' are
      plural, or dual if there are two and the language has a dual, as Slovene's are, in the first
      person if any of them is, else the second if any is, so 'you and I' is 'we'; 'or' agrees with
      its last, as English 'either the dogs or the cat is'
     */
    private static (Person Person, Number Number) AgreementOf(Speech speech, Argument argument) => Honorified(speech, argument, Unhonored(speech, argument));

    /*
      what something honored agrees as where the language agrees with it as a plural, as Hindi
      pitā-jī ā rahe haiṁ 'father is coming' has a plural verb for one father: a third person plural,
      though its noun stays singular
     */
    private static (Person Person, Number Number) Honorified(Speech speech, Argument argument, (Person Person, Number Number) agreement) =>
        agreement.Person == Person.Third && speech.Language.Politeness.Honoring.Verb.Value is SubjectHonorific.Plural && Honored(speech, argument)
            ? (Person.Third, Number.Plural)
            : agreement;

    //what something agrees as, before any honor's plural
    private static (Person Person, Number Number) Unhonored(Speech speech, Argument argument) => argument switch
    {
        NounPhrase n => AgreementOf(speech, n.Head),
        //a polite 'you' agrees as what it's borrowed from, as vous does as a second person plural, and so do a
        //humble 'I' and an honored 'he', as 'your servant' is a third person and Hindi ve a plural
        Pronoun p when PoliteFor(speech, p) is { } polite => polite.AgreesAs(p.Number),
        Pronoun p when HumbleFor(speech, p) is { } humble => humble.AgreesAs(p.Number),
        Pronoun p when HonoredFor(speech, p) is { } honored => honored.AgreesAs(p.Number),
        Pronoun p => (p.Person, p.Number),
        ReflexivePronoun reflexive => Unhonored(speech, reflexive.Pronoun),
        DemonstrativePronoun d => (Person.Third, d.Number),
        //a part agrees as its whole does, but each of it as one, as 'each of the dogs is' does, and a count of it as that many
        Argument.Partitive { Portion.Value: Portion.Every } p => (AgreementOf(speech, p.Whole.Argument).Person, Number.Singular),
        Argument.Partitive { Portion.Value: Cardinal cardinal } p => (AgreementOf(speech, p.Whole.Argument).Person, cardinal.Number),
        Argument.Partitive p => AgreementOf(speech, p.Whole.Argument),
        QuestionWord or DemonstrativePlace => (Person.Third, Number.Singular),
        //a gap or relative pronoun agrees as its noun does, as in 'the dogs that sleep'
        Gap { Head: { } head } => AgreementOf(speech, head),
        Gap => (Person.Third, Number.Singular),
        RelativeWord word => AgreementOf(speech, word.Head),
        //a clause is agreed with as a third person singular, as English 'that he came is strange' is
        Complement or Quotation or Impersonal => (Person.Third, Number.Singular),
        Shared _ => throw new ArgumentException("A shared subject is the main clause's, which is said in its place.", nameof(argument)),
        Promoted _ => throw new ArgumentException("What a passive promotes is its subject, which is said in its place.", nameof(argument)),
        Itself or EachOther or Unspecified => throw new ArgumentException("A reflexive, a reciprocal or an unsaid object is recast before anything's said.", nameof(argument)),
        Coordination { Conjunction: Conjunction.Or } c => AgreementOf(speech, c.Items[^1]),
        Coordination c => (c.Items.Select(i => AgreementOf(speech, i).Person).MinBy(p => p == Person.First ? 0 : p == Person.Second ? 1 : 2)!,
            c.Items.Count == 2 ? Number.Dual : Number.Plural),
    };

    //an indefinite pronoun is singular, as 'everybody is here' is, and so is a name
    private static (Person Person, Number Number) AgreementOf(Speech speech, Nominal nominal) => nominal switch
    {
        Noun noun => (Person.Third, NumberOf(speech, noun)),
        IndefinitePronoun or Name => (Person.Third, Number.Singular),
    };

    /*
      the gender something agrees with: a noun's own, or a pronoun's, if the language has that gender.
      A pronoun with no gender given has none to agree with, since what it refers to isn't known
      Things joined by 'or' take their last's gender; things joined by 'and' share it if they all have
      one, and otherwise take the masculine, or the animate, as real gender systems mostly resolve them
     */
    private static Gender? GenderOf(Speech speech, Argument argument) => argument.Value switch
    {
        NounPhrase n => GenderOf(speech, n.Head),
        //a polite 'you' whose form has a gender agrees in it, as Italian Lei is feminine
        Pronoun p when PoliteFor(speech, p) is { Gender: { } g } && speech.Language.Genders.Values.Contains(g) => g,
        Pronoun { Gender: { } g } when speech.Language.Genders.Values.Contains(g) => g,
        ReflexivePronoun reflexive => GenderOf(speech, reflexive.Pronoun),
        Argument.Partitive partitive => GenderOf(speech, partitive.Whole.Argument),
        Gap { Head: { } head } => GenderOf(speech, head),
        RelativeWord word => GenderOf(speech, word.Head),
        Coordination { Conjunction: Conjunction.Or } c => GenderOf(speech, c.Items[^1]),
        Coordination c => Resolved([.. c.Items.Select(i => GenderOf(speech, i))]),
        _ => null,
    };

    private static Gender? GenderOf(Speech speech, Nominal nominal) => nominal switch
    {
        Noun noun => speech.Language.GenderOf(noun.Meaning),
        IndefinitePronoun pronoun => speech.Language.GenderOf(pronoun.AsNoun.Meaning),
        Name name => speech.Language.GenderOf(name),
    };

    //the word a noun phrase is of: its noun, its kind's noun, as 'somebody' is a person, or its name, said with the language's sounds
    private static Lexeme LexemeOf(Speech speech, Nominal nominal) => nominal switch
    {
        Noun noun => speech.Language.NounFor(noun.Meaning),
        IndefinitePronoun pronoun => speech.Language.NounFor(pronoun.AsNoun.Meaning),
        Name name => speech.Language.NameFor(name),
    };

    //the polite 'you' a second person pronoun is, said to this hearer, or null for the familiar one
    private static PoliteYou? PoliteFor(Speech speech, Pronoun pronoun) =>
        pronoun.Person == Person.Second ? speech.Language.Politeness.For(speech.Hearer) : null;

    //the honored 'he', 'she' or 'they' a third person is, said of someone the language honors, or null for the plain one
    private static HonoredThirds.Honored? HonoredFor(Speech speech, Pronoun pronoun) =>
        pronoun.Value is ThirdPerson third && Honors(speech, third.Regard) && speech.Language.Politeness.Honoring.Pronoun.Value is HonoredThirds.Honored honored ? honored : null;

    //the humble 'I' a first person is, said to a hearer the language honors, or null for the plain one. An
    //inclusive 'we' is never humble, since it includes the hearer, as Korean jeohui is only exclusive
    private static HumbleIs.Humble? HumbleFor(Speech speech, Pronoun pronoun) =>
        pronoun.Value is FirstPerson first && first.Clusivity != Clusivity.Inclusive ? speech.Language.Politeness.HumbleFor(speech.Hearer) : null;

    /*
      whether the language honors what an argument refers to: someone spoken of by how the speaker
      regards them, the hearer by how they stand, and the speaker never, as nothing a speaker says of
      themselves honors them. What refers back is honored as what it refers to is, things joined by
      'and' if every one of them is, which is a guess, since nobody counts what languages do with
      'the king and his soldiers', and things joined by 'or' as the last is, as they agree
     */
    private static bool Honored(Speech speech, Argument argument) => argument switch
    {
        NounPhrase phrase => Honors(speech, phrase.Regard),
        Pronoun { Value: ThirdPerson third } => Honors(speech, third.Regard),
        Pronoun { Value: SecondPerson } => speech.Hearer.Value is Particular particular && speech.Language.Politeness.Honors(particular.Standing),
        Pronoun { Value: FirstPerson } => false,
        ReflexivePronoun reflexive => Honored(speech, reflexive.Pronoun),
        Argument.Partitive partitive => Honored(speech, partitive.Whole.Argument),
        Gap { Head: { } head } => Honored(speech, head),
        Gap => false,
        RelativeWord word => Honored(speech, word.Head),
        Coordination { Conjunction: Conjunction.Or } c => Honored(speech, c.Items[^1]),
        Coordination c => c.Items.All(i => Honored(speech, i)),
        DemonstrativePronoun or QuestionWord or DemonstrativePlace or Complement or Quotation or Shared or Impersonal or Promoted or Itself or EachOther or Unspecified => false,
    };

    private static bool Honors(Speech speech, Regard regard) => regard.Value is Standing standing && speech.Language.Politeness.Honors(standing);

    /*
      the number and gender a predicate adjective takes from its subject: what agreement says, but
      with a polite 'you' in a language whose predicates agree with it by who's meant, theirs, as
      French vous êtes gentil, said to one man, is singular and masculine
     */
    //so is one with an honored 'he', and one with an honored subject a language agrees with as a plural, as
    //Hindi's predicate can be singular for one respected man
    private static (Number Number, Gender? Gender) PredicateAgreementOf(Speech speech, Argument subject)
    {
        var byMeaning = speech.Language.Politeness.PredicatesByMeaning;
        if (byMeaning && subject.Value is Pronoun pronoun && (PoliteFor(speech, pronoun) is not null || HonoredFor(speech, pronoun) is not null))
        {
            return (pronoun.Number, pronoun.Gender is { } g && speech.Language.Genders.Values.Contains(g) ? g : null);
        }
        return (byMeaning ? Unhonored(speech, subject).Number : AgreementOf(speech, subject).Number, GenderOf(speech, subject));
    }

    private static Gender? Resolved(IReadOnlyList<Gender?> genders) =>
        genders.Distinct().Count() == 1 ? genders[0]
        : genders.Contains(Gender.Masculine) ? Gender.Masculine
        : genders.Contains(Gender.Animate) ? Gender.Animate
        : genders.FirstOrDefault(g => g is not null);

    /*
      an adjective agreeing with a noun: it takes the noun's markers for these features, but only its
      affixes, since a particle belongs to the phrase and is said once, and a marker for its gender.
      It copies or changes its stem as a noun of its declension would, as Tagalog maganda
      'beautiful' has magaganda and Arabic kabīr 'big' has kibār.
      It's in a declension of its own, by its stem or its meaning, or the one its gender is in where
      declensions follow gender, as Latin bon-us is second declension and bon-a first. Its zero
      markers go unglossed, since the noun's gloss already shows them
     */
    private static Word AgreeingAdjective(Speech speech, Lexeme adjective, IReadOnlyList<Grammeme> features, Gender? gender)
    {
        var nouns = speech.Language.Paradigms.Nouns;
        var inflected = nouns.Inflect(adjective with { PartOfSpeech = PartOfSpeech.Noun }, nouns.ClassOf(adjective.Stem, gender), features);
        var word = inflected.First(w => w.Root is not null) with { Covert = null };
        return gender is null ? word : speech.Language.Genders.Agree(word, gender, nextToRoot: true);
    }

    //each constituent keeps its own particles with it
    private static IReadOnlyList<Word> Flat(IEnumerable<IReadOnlyList<Word>> constituents) => [.. constituents.SelectMany(c => c)];

    private static Rendering Rendering(Speech speech, IReadOnlyList<Word> words, string translation) =>
        new([], speech.Language.Phonology.RealizePhrase(words), translation, speech.Language.Orthography);

    private static IReadOnlyList<Word> Inflect(Speech speech, Argument argument, Role role) =>
        Inflect(speech, argument, CaseFor(speech, speech.Language.RoleMarkers[role]), Localization.None);

    //a phrase on its own, in the case a noun is cited in, as in a dictionary or a name
    public static IReadOnlyList<Word> Cited(Language language, Hearer hearer, Argument phrase) => Cited(new Speech(language, hearer, true), phrase);
    private static IReadOnlyList<Word> Cited(Speech speech, Argument phrase) => Inflect(speech, phrase, Citation(speech), Localization.None);

    //a localization is None for anything that isn't a place with a configuration in the noun
    private static IReadOnlyList<Word> Inflect(Speech speech, Argument argument, Case @case, Localization localization)
    {
        var nouns = speech.Language.Paradigms.Nouns;
        var pronouns = speech.Language.Pronouns.Paradigm;
        return argument switch
        {
            NounPhrase phrase => Phrase(speech, phrase, null, @case, localization),
            //a portion of a noun phrase goes with its noun's quantifiers, and of anything else beside it
            Argument.Partitive { Whole.Value: NounPhrase { Head.Value: Noun } phrase } partitive => Phrase(speech, phrase, partitive.Portion, @case, localization),
            Argument.Partitive partitive => speech.Language.Indefinites.QuantifiersBeforeNoun
                ? [.. PortionWords(speech, partitive.Portion), .. Inflect(speech, partitive.Whole.Argument, @case, localization)]
                : [.. Inflect(speech, partitive.Whole.Argument, @case, localization), .. PortionWords(speech, partitive.Portion)],
            Pronoun pronoun => pronouns.Inflect(FormOf(speech, pronoun), InflectionClass.First, Features(pronouns, [@case, localization])),
            ReflexivePronoun reflexive => Adjoined(pronouns.Inflect(FormOf(speech, reflexive.Pronoun), InflectionClass.First, Features(pronouns, [@case, localization])), reflexive.Adjunct),
            //a demonstrative standing alone, or 'here' or 'there', inflects as a noun does
            DemonstrativePronoun demonstrative => Declined(nouns, speech.Language.Demonstratives.Pronoun(demonstrative.Distance), Features(nouns, [demonstrative.Number, @case, localization])),
            DemonstrativePlace place => Declined(nouns, speech.Language.Demonstratives.Place(place.Distance), Features(nouns, [Number.Singular, @case, localization])),
            Coordination coordination => Joined(speech, coordination, @case, localization),
            QuestionWord question => Declined(nouns, speech.Language.Questions.Words[question.Word], Features(nouns, [Number.Singular, @case, localization])),
            Complement or Quotation => throw new ArgumentException("A clause or a quotation can only be an object, which Object says.", nameof(argument)),
            Shared _ => throw new ArgumentException("A shared subject is the main clause's, which is said in its place.", nameof(argument)),
            Promoted _ => throw new ArgumentException("What a passive promotes is its subject, which is said in its place.", nameof(argument)),
            Itself or EachOther or Unspecified => throw new ArgumentException("A reflexive, a reciprocal or an unsaid object is recast before anything's said.", nameof(argument)),
            //a gap and nobody say nothing; a relative pronoun inflects as a noun does, in its noun's number
            Gap or Impersonal => [],
            RelativeWord word => Declined(nouns, word.Word, Features(nouns, [AgreementOf(speech, word.Head).Number, @case, localization])),
        };
    }

    /*
      a noun phrase's words, with a partitive's portion if it's the whole of one. A relative clause
      that says its comparison goes inside its own, as the adjective it stands for would, as in 'arms
      that are strong, exceed yours, that I saw'
     */
    private static IReadOnlyList<Word> Phrase(Speech speech, NounPhrase phrase, Portion? portion, Case @case, Localization localization)
    {
        var (plain, comparing, denial) = ComparedByClause(speech, phrase) ?? (phrase, null, null);
        var compared = Relativized(speech, plain, comparing, Headed(speech, plain, portion, @case, localization));
        return [.. Relativized(speech, plain, plain.Relative, compared), .. denial is { } denied ? Words(speech, denied).Words : []];
    }

    //a noun phrase's words without its relative clause
    private static IReadOnlyList<Word> Headed(Speech speech, NounPhrase phrase, Portion? portion, Case @case, Localization localization)
    {
        var nouns = speech.Language.Paradigms.Nouns;
        return phrase.Head switch
        {
            IndefinitePronoun pronoun => Indefinite(speech, pronoun, @case, localization),
            Noun noun => Possessed(speech, noun, Determined(speech, noun, Honorific(speech, phrase, LexemeOf(speech, noun),
                Compounded(speech, noun, Modified(speech, noun, Features(nouns, [NumberOf(speech, noun), @case, localization]), portion))))),
            //a name is one particular person or place, so it's singular, and takes no article
            Name name when LexemeOf(speech, name) is var said => Honorific(speech, phrase, said, nouns.Inflect(said, nouns.ClassOf(said.Stem, speech.Language.GenderOf(name)), Features(nouns, [Number.Singular, @case, localization]))),
        };
    }

    //a word inflected as a noun that has no gender of its own, as a demonstrative or a question word has none
    private static IReadOnlyList<Word> Declined(Paradigm nouns, Lexeme word, IReadOnlyList<Grammeme> features) => nouns.Inflect(word, nouns.ClassOf(word.Stem, null), features);

    /*
      a pronoun's words with its reflexive adjunct right after the pronoun, inside its case: an affix
      next to its root, as Japanese kare-jishin-o 'he-REFL-ACC' has it, or a word leaning on it
     */
    private static IReadOnlyList<Word> Adjoined(IReadOnlyList<Word> words, Exponent adjunct)
    {
        var at = Exponent.Host(words);
        return adjunct switch
        {
            Bound bound => [.. words.Take(at), bound.On(words[at], Reach.Root), .. words.Skip(at + 1)],
            Free free => [.. words.Take(at + 1), Word.Marker(free.Particle, Lean.Back), .. words.Skip(at + 1)],
        };
    }

    //the word a pronoun is said with: a polite 'you' to a hearer the language honors, an honored 'he' for
    //someone it honors, a humble 'I' to a hearer it honors, and otherwise the plain one
    private static Lexeme FormOf(Speech speech, Pronoun pronoun) =>
        PoliteFor(speech, pronoun) is { } polite ? polite.For(pronoun.Number)
        : HonoredFor(speech, pronoun) is { } honored ? honored.For(pronoun.Number)
        : HumbleFor(speech, pronoun) is { } humble ? humble.For(pronoun.Number)
        : speech.Language.Pronouns.For(pronoun.Form);

    /*
      an honored person's noun with its mark: an affix next to its root, inside its case, as Korean
      seonsaeng-nim-i 'teacher-HON-NOM' has it, or a title beside it, inside its determiners, as Thai
      khun Somchai and Burmese U Aung have one before a name. Who's called is honored as the hearer
      stands, so a call takes it too
     */
    private static IReadOnlyList<Word> Honorific(Speech speech, NounPhrase phrase, Lexeme noun, IReadOnlyList<Word> words)
    {
        var marker = speech.Language.Politeness.Honoring.Noun;
        if (marker.Value is NounHonorific.None || !Honors(speech, phrase.Regard))
        {
            return words;
        }
        var at = words.ToList().FindIndex(w => w.Realizes(noun.Root));
        return marker switch
        {
            Bound bound => [.. words.Take(at), bound.On(words[at], Reach.Root), .. words.Skip(at + 1)],
            NounHonorific.Title { Side: Side.Before } title => [.. words.Take(at), Word.Marker(title.Particle, Lean.Forward), .. words.Skip(at)],
            NounHonorific.Title title => [.. words.Take(at + 1), Word.Marker(title.Particle, Lean.Back), .. words.Skip(at + 1)],
            NounHonorific.None => words,
        };
    }

    /*
      an indefinite pronoun, as the language makes one of its kind: a word of its own; the question
      word for its kind with its series' marker, which goes on it as a demonstrative goes on a noun,
      inside its case, as in Japanese dare-ka-ni 'who-INDF-DAT'; or the noun for its kind with its
      series' quantifier, as 'some person'. Each inflects as a singular noun
     */
    private static IReadOnlyList<Word> Indefinite(Speech speech, IndefinitePronoun pronoun, Case @case, Localization localization)
    {
        var indefinites = speech.Language.Indefinites;
        var nouns = speech.Language.Paradigms.Nouns;
        var features = Features(nouns, [Number.Singular, @case, localization]);
        IReadOnlyList<Word> Marked(Exponent marker)
        {
            var word = speech.Language.Questions.Words[Indefinites.QuestionWordFor(pronoun.Kind)];
            return Articles.Mark(Declined(nouns, word, features), word.Root, marker.Marker, marker.Position);
        }
        return indefinites.SourceOf(pronoun.Kind) switch
        {
            IndefiniteSource.Special special => Declined(nouns, special.Words[(pronoun.Series, pronoun.Kind)], features),
            IndefiniteSource.Interrogative interrogative => Marked(interrogative.Markers[pronoun.Series]),
            IndefiniteSource.GenericNoun => Modified(speech, pronoun.AsNoun, features, null),
        };
    }

    /*
      a noun phrase's words with its article and demonstrative, agreeing with the noun's gender and
      with how many things there are. A demonstrative makes the phrase definite, so it takes the
      definite article only where the language keeps one beside a demonstrative, outside the article.
      A possessor takes the article's place, as English's does, so 'my dog' has none. 'Some', 'no'
      and 'every' take its place too, and Modified says them
     */
    private static IReadOnlyList<Word> Determined(Speech speech, Noun noun, IReadOnlyList<Word> words)
    {
        var lexeme = speech.Language.NounFor(noun.Meaning);
        var gender = speech.Language.GenderOf(noun.Meaning);
        IReadOnlyList<Word> Article(Definiteness? definiteness) => speech.Language.Articles.Apply(words, lexeme.Root, definiteness, noun.Number, gender);
        return noun.Determination switch
        {
            Determination.Indefinite => Article(Definiteness.Indefinite),
            Determination.Definite { Distance: { } distance } =>
                speech.Language.Demonstratives.Apply(Article(speech.Language.Articles.WithDemonstrative ? Definiteness.Definite : null), lexeme.Root, distance, noun.Number, gender),
            Determination.Definite when noun.Possessor.HasValue => Article(null),
            Determination.Definite => Article(Definiteness.Definite),
            Determination.Bare or Determination.Some or Determination.No or Determination.Every => Article(null),
        };
    }

    /*
      each part in the case, with the language's 'and' or 'or' between each two, or for 'and' in a
      language whose 'and' is 'with', every part after the first marked as a companion. An adposition
      for the whole is said once, outside it all
     */
    private static IReadOnlyList<Word> Joined(Speech speech, Coordination coordination, Case @case, Localization localization)
    {
        var conjunctions = speech.Language.Conjunctions;
        var parts = coordination.Items.Select(item => Inflect(speech, item, @case, localization)).ToList();
        return (coordination.Conjunction, conjunctions.NounAnd.Value) switch
        {
            (Conjunction.Or, _) => Join(parts, conjunctions.Or),
            (Conjunction.And, NounAnd.With) => [.. parts[0], .. coordination.Items.Skip(1).SelectMany(item => Marked(speech, item, Role.Companion))],
            (Conjunction.And, NounAnd.Own and) => Join(parts, and.Word),
            (Conjunction.And, _) => Join(parts, null),
            _ => throw new ArgumentException("Only 'and' and 'or' join noun phrases.", nameof(coordination)),
        };
    }

    /*
      a phrase with its possessor, if it has one, before or after it all, as the language puts them.
      The possessor takes the possessive role's case or adposition where the language marks it, and
      is plain otherwise. Where the language marks the possessed noun, the noun takes an affix
      agreeing with the possessor, and where it marks only that, the affix is all a pronoun possessor
      needs, as in Hungarian ház-am 'my house'
     */
    private static IReadOnlyList<Word> Possessed(Speech speech, Noun noun, IReadOnlyList<Word> words)
    {
        if (!noun.Possessor.HasValue)
        {
            return words;
        }
        var possessor = noun.Possessor.GetValueOrDefault();
        var possession = speech.Language.Possession;
        List<Word> possessed = [.. words];
        if (possession.Agreement is { } agreement)
        {
            var root = speech.Language.NounFor(noun.Meaning).Root;
            var at = possessed.FindIndex(w => w.Realizes(root));
            var (person, number) = AgreementOf(speech, possessor);
            possessed[at] = agreement.Agree(possessed[at], person, number);
        }
        if (!possession.MarksPossessor && possession.MarksPossessed && possessor.Value is Pronoun)
        {
            return possessed;
        }
        var owner = possession.MarksPossessor ? Marked(speech, possessor, Role.Possessor) : Inflect(speech, possessor, Citation(speech), Localization.None);
        return possession.PossessorFirst ? [.. owner, .. possessed] : [.. possessed, .. owner];
    }

    /*
      a compound said as a phrase: its head with the noun that modifies it said as a possessor, right
      beside the head, inside its adjectives, as French tour de guet 'tower of watch' and Turkish göz
      doktor-u 'eye doctor-3SG.POSS' have it. Where the language marks the possessed noun, the head
      agrees with its modifier as third person singular, unless the phrase has a possessor of its own,
      whom it agrees with instead, as in Turkish benim göz doktor-um 'my eye doctor-1SG', and the
      modifier is plain, as göz is
     */
    private static IReadOnlyList<Word> Compounded(Speech speech, Noun noun, IReadOnlyList<Word> words)
    {
        if (speech.Language.PhraseModifier(noun.Meaning) is not { } meaning)
        {
            return words;
        }
        var possession = speech.Language.Possession;
        List<Word> compound = [.. words];
        var root = speech.Language.NounFor(noun.Meaning).Root;
        var at = compound.FindIndex(w => w.Realizes(root));
        Argument modifier = new NounPhrase(new Noun(meaning, [], null, new Determination.Bare(Number.Singular), null), null, new Unregarded());
        IReadOnlyList<Word> said;
        if (possession.Agreement is { } agreement)
        {
            if (!noun.Possessor.HasValue)
            {
                compound[at] = agreement.Agree(compound[at], Person.Third, Number.Singular);
            }
            said = Inflect(speech, modifier, Citation(speech), Localization.None);
        }
        else
        {
            said = possession.MarksPossessor ? Marked(speech, modifier, Role.Possessor) : Inflect(speech, modifier, Citation(speech), Localization.None);
        }
        compound.InsertRange(possession.PossessorFirst ? at : at + 1, said);
        return compound;
    }

    //the quantifier word a determination says beside its noun: 'some', 'no' or 'every', or its amount's 'many' or 'few'
    private static Quantifier? QuantifierOf(Determination determination) => determination switch
    {
        Determination.Some => Quantifier.Some,
        Determination.No => Quantifier.No,
        Determination.Every => Quantifier.Every,
        Determination.Bare bare => QuantifierOf(bare.Amount),
        Determination.Definite definite => QuantifierOf(definite.Amount),
        Determination.Indefinite => null,
    };

    private static Quantifier? QuantifierOf(Amount amount) => amount switch
    {
        Many => Quantifier.Many,
        Few => Quantifier.Few,
        Number or Cardinal => null,
    };

    private static IReadOnlyList<Word> QuantifierWord(Speech speech, Quantifier quantifier) => [new Word([speech.Language.Indefinites.Quantifiers[quantifier].Root])];

    private static IReadOnlyList<Word> Numeral(Speech speech, Cardinal cardinal) => [.. speech.Language.Numerals.Say(cardinal.Count).Select(n => new Word([n.Root]))];

    //a partitive's portion: its numeral or its quantifier word, 'each' being every's
    private static IReadOnlyList<Word> PortionWords(Speech speech, Portion portion) => portion switch
    {
        Cardinal cardinal => Numeral(speech, cardinal),
        Many => QuantifierWord(speech, Quantifier.Many),
        Few => QuantifierWord(speech, Quantifier.Few),
        Portion.Some => QuantifierWord(speech, Quantifier.Some),
        Portion.No => QuantifierWord(speech, Quantifier.No),
        Portion.Every => QuantifierWord(speech, Quantifier.Every),
        Portion.All => QuantifierWord(speech, Quantifier.All),
        Portion.Most => QuantifierWord(speech, Quantifier.Most),
    };

    /*
      the noun's words with its adjectives placed around it: after the noun in a language whose noun
      phrases are head-initial, before it in one whose are head-final, nearest the noun as
      ModifierOrder says.
      A numeral goes outside them, before or after, as the language puts numerals, so that 'three big
      wolves' is either three big wolf or wolf big three. An ordinal goes like the outermost
      adjective, inside the numeral, as in 'the first three big wolves', but never agrees, even where
      adjectives do. A quantifier goes outside the numeral, before or after as the language puts
      quantifiers, as in 'some wolves' and 'many wolves', and doesn't agree either. A partitive's
      portion goes outside that, as in 'all three wolves' and 'most of the wolves'. The noun's
      particles stay outside it all
     */
    private static IReadOnlyList<Word> Modified(Speech speech, Noun noun, IReadOnlyList<Grammeme> features, Portion? portion)
    {
        var nounLexeme = speech.Language.NounFor(noun.Meaning);
        var inflected = speech.Language.Paradigms.Nouns.Inflect(nounLexeme, speech.Language.DeclensionOf(noun.Meaning), features);
        var amount = noun.Determination.Amount;
        //innermost first: the determination's quantifier, then the portion
        List<IReadOnlyList<Word>> quantifiers = [];
        if (QuantifierOf(noun.Determination) is { } quantifier)
        {
            quantifiers.Add(QuantifierWord(speech, quantifier));
        }
        if (portion is { } part)
        {
            quantifiers.Add(PortionWords(speech, part));
        }
        if (noun.Adjectives.Count == 0 && amount is not { Value: Cardinal } && noun.Ordinal is null && quantifiers.Count == 0)
        {
            return inflected;
        }
        var main = inflected.ToList().FindIndex(w => w.Root is not null);
        var head = inflected[main];
        var agreement = speech.Language.AdjectiveAgreement;

        var headFirst = speech.Language.WordOrder.NounPhraseDirectionality == HeadDirectionality.Initial;
        //written in English order, which is outermost first before the noun, and so mirrored after
        //it where the language mirrors them
        var written = headFirst && speech.Language.WordOrder.MirrorsAdjectives ? noun.Adjectives.Reverse() : noun.Adjectives;
        var adjectives = written.SelectMany(a =>
        {
            var lexeme = speech.Language.WordCoiner.Adjective(a.Meaning);
            return Graded(speech, [agreement == AdjectiveAgreement.Agreement
                ? AgreeingAdjective(speech, lexeme, features, speech.Language.GenderOf(noun.Meaning))
                : new Word([lexeme.Root])], lexeme.Root, a);
        }).ToList();

        IReadOnlyList<Word> ordinal = noun.Ordinal is { } nth ? speech.Language.Numerals.SayOrdinal(nth) : [];
        List<Word> words = headFirst ? [head, .. adjectives, .. ordinal] : [.. ordinal, .. adjectives, head];
        var at = headFirst ? 0 : words.Count - 1;
        if (amount is { Value: Cardinal cardinal })
        {
            var numeral = Numeral(speech, cardinal);
            words = speech.Language.Numerals.BeforeNoun ? [.. numeral, .. words] : [.. words, .. numeral];
            at += speech.Language.Numerals.BeforeNoun ? numeral.Count : 0;
        }
        if (quantifiers.Count > 0)
        {
            //the outermost is said farthest from the noun, on whichever side
            var before = speech.Language.Indefinites.QuantifiersBeforeNoun;
            List<Word> said = [.. (before ? Enumerable.Reverse(quantifiers) : quantifiers).SelectMany(q => q)];
            words = before ? [.. said, .. words] : [.. words, .. said];
            at += before ? said.Count : 0;
        }
        if (agreement == AdjectiveAgreement.Phrasal)
        {
            //the noun's affixes move to the edges of the phrase, and its stem stays
            var stem = head.Stem;
            var prefixes = head.Morphemes.Take(stem.Start.Value).ToList();
            var suffixes = head.Morphemes.Skip(stem.End.Value).ToList();
            words[at] = head with { Morphemes = [.. head.Morphemes.Take(stem)] };
            words[0] = words[0] with { Morphemes = [.. prefixes, .. words[0].Morphemes] };
            words[^1] = words[^1] with { Morphemes = [.. words[^1].Morphemes, .. suffixes] };
        }
        return [.. inflected.Take(main), .. WithStandards(speech, words, noun.Adjectives.SelectMany(Standards)), .. inflected.Skip(main + 1)];
    }

    //the case a noun takes for a role, which is the plain citation case where the role has none
    private static Case CaseFor(Speech speech, RoleMarker marker) => marker.Case ?? Citation(speech);

    //the plain case a noun is cited in
    private static Case Citation(Speech speech) => speech.Language.MorphosyntacticAlignment switch
    {
        MorphosyntacticAlignment.NominativeAccusative => Case.Nominative,
        MorphosyntacticAlignment.ErgativeAbsolutive => Case.Absolutive,
        _ => Case.Direct,
    };

    /*
      each category the paradigm inflects for takes whichever wanted value it distinguishes. A value
      the language doesn't have falls back on the nearest one it does, and failing that on the
      category's first value
     */
    private static List<Grammeme> Features(Paradigm paradigm, IReadOnlyList<Grammeme> wanted) =>
        [.. paradigm.Categories.Select(category =>
            wanted.Where(w => w.GetType() == category.Values[0].GetType())
                .Select(w => Nearest(w, category.Values))
                .FirstOrDefault(v => v is not null) ?? category.Values[0])];

    //the value itself if it's available, or else the nearest available one it falls back on
    public static Grammeme? Nearest(Grammeme wanted, IReadOnlyCollection<Grammeme> available) =>
        ((Grammeme[])[wanted, .. Fallbacks.GetValueOrDefault(wanted, [])]).FirstOrDefault(available.Contains);

    /*
      what a value turns into in a language that doesn't distinguish it, nearest first: a dual or a
      paucal is still more than one, a language without a future speaks of it in the present, as
      English often does, and an aorist is a perfective. A middle distance is far in a language with
      only near and far, as English 'that' points near the hearer too, a demonstrative that says no
      distance is the far one, as English uses 'that', and any distance is the one demonstrative of
      a language that tells none apart
     */
    private static readonly Dictionary<Grammeme, Grammeme[]> Fallbacks = new()
    {
        [Number.Dual] = [Number.Paucal, Number.Plural],
        [Number.Paucal] = [Number.Plural],
        [Number.Collective] = [Number.Plural],
        [Tense.Future] = [Tense.Present],
        [Viewpoint.Aorist] = [Viewpoint.Perfective],
        [Mood.Subjunctive] = [Mood.Indicative],
        [Mood.Imperative] = [Mood.Subjunctive, Mood.Indicative],
        [Distance.Proximal] = [Distance.Neutral],
        [Distance.Medial] = [Distance.Distal, Distance.Neutral],
        [Distance.Distal] = [Distance.Neutral],
        [Distance.Neutral] = [Distance.Distal],
    };

    //the order's own letters say where each constituent goes; an intransitive clause just has no O.
    //Obliques go together, as X, before or after the verb and object, or just before the verb
    private static IEnumerable<IReadOnlyList<Word>> Order(WordOrder order, IReadOnlyList<Word> subject, IReadOnlyList<Word> verb, IReadOnlyList<Word>? @object, IReadOnlyList<Word> obliques) =>
        Letters(order, @object is not null, obliques.Count > 0).Select(letter => letter switch
        {
            'S' => subject,
            'V' => verb,
            'X' => obliques,
            _ => @object!,
        });

    private static List<char> Letters(WordOrder order, bool hasObject, bool hasObliques)
    {
        var letters = order.ConstituentWordOrder.ToString().Where(letter => letter != 'O' || hasObject).ToList();
        if (hasObliques)
        {
            var verbAndObject = letters.Select((letter, i) => (letter, i)).Where(p => p.letter != 'S').Select(p => p.i).ToList();
            letters.Insert(order.ObliquePosition switch
            {
                ObliquePosition.BeforeVerbAndObject => verbAndObject.Min(),
                ObliquePosition.BetweenObjectAndVerb => letters.IndexOf('V'),
                _ => verbAndObject.Max() + 1,
            }, 'X');
        }
        return letters;
    }

    /*
      a clause's operators as its verb says them. A negative indefinite
      in it, as in 'nobody came', negates the verb too where the language has it do so: always,
      never, or only where the indefinite comes after the verb, as Spanish has no vino nadie but
      nadie vino. Where it comes is where its role goes in the clause's order; a question word or
      relative pronoun put first doesn't move it. A clause with a negation anywhere already has its
      own. The negation goes over everything else, so with a modal it's the modal that's negated,
      as in Russian nikto ne možet 'nobody not can'
     */
    private static Spine Concord(Speech speech, Spine spine, Argument? subject, Argument? @object, IReadOnlyList<Argument> obliques)
    {
        if (spine.IsNegated)
        {
            return spine;
        }
        var letters = Letters(speech.Language.WordOrder, @object is not null, obliques.Count > 0);
        bool After(char letter) => letters.IndexOf(letter) > letters.IndexOf('V');
        IEnumerable<(Argument Argument, char Letter)> roles =
            [.. Given(subject).Select(a => (a, 'S')), .. Given(@object).Select(a => (a, 'O')), .. obliques.Select(a => (a, 'X'))];
        var negated = speech.Language.Indefinites.Negation switch
        {
            NegativeIndefiniteNegation.Always => roles.Any(r => Indefinites.IsNegative(r.Argument)),
            NegativeIndefiniteNegation.AfterVerb => roles.Any(r => Indefinites.IsNegative(r.Argument) && After(r.Letter)),
            _ => false,
        };
        return negated ? Denied(spine) : spine;
    }

    private static IEnumerable<Argument> Given(Argument? argument) => argument.HasValue ? [argument.GetValueOrDefault()] : [];

    private static IReadOnlyList<Argument> ObliqueArguments(ValueList<Oblique> obliques) => [.. obliques.Select(o => o.Argument)];
}

/// <summary>
/// A line rendered in a language: its words in groups, each a word with a root and the clitics leaning
/// on it, said as one word, or a clitic with nothing to lean on. A heading's label comes first,
/// said apart from the rest, as a phrase of its own, and written with a colon after it; any other
/// sentence has none.
/// </summary>
public record Rendering(IReadOnlyList<SurfaceForm> Label, IReadOnlyList<SurfaceForm> Said, string Translation, Orthography Orthography)
{
    /// <summary>Every group of the sentence, its label's first.</summary>
    public IReadOnlyList<SurfaceForm> Groups => [.. Label, .. Said];

    /// <summary>Every word of the sentence, in order, with the group it's said in.</summary>
    public IReadOnlyList<RenderedWord> Words => [.. Groups.SelectMany(g => g.Words.Select(w => new RenderedWord(g, w)))];

    //clitics are written as words of their own, as French and Greek write theirs, and a word that
    //lost every sound to its host, as a clitic's vowel can, isn't written at all
    public string Text => Label.Count == 0 ? Spelled(Said) : $"{Spelled(Label)}: {Spelled(Said)}";

    private string Spelled(IReadOnlyList<SurfaceForm> groups) =>
        string.Join(" ", groups.SelectMany(g => g.Words.Select(w => g.Spell(Orthography, w))).Where(s => s.Length > 0));

    /// <summary>
    /// The IPA of the sentence as it's said, a group at a time, with ‿ where a silent consonant is
    /// said before the next word's vowel, as in [pəˈtit‿aˈmi], and | for the pause after a label.
    /// </summary>
    public string Transcribed() => Label.Count == 0 ? $"[{Transcribed(Said)}]" : $"[{Transcribed(Label)} | {Transcribed(Said)}]";

    private static string Transcribed(IReadOnlyList<SurfaceForm> groups) =>
        string.Concat(groups.Select((g, i) => g.Transcribed() + (i == groups.Count - 1 ? "" : g.LinksToNext ? "‿" : " ")));

    /*
       https://www.eva.mpg.de/lingua/resources/glossing-rules.php
      the sentence, then, if asked for, how it's said, then its morphemes and their glosses aligned
      group by group, with = between a host and its clitics, then a free translation. How it's said
      is left out unless asked for, since most uses only want the language as it's written. A
      label's colon is written after its last group, as it is in the sentence
     */
    public string Interlinear(bool phonetic)
    {
        var groups = Groups;
        string Segmented(int i) => groups[i].Segmented(Orthography) + (i == Label.Count - 1 ? ":" : "");
        var widths = groups.Select((g, i) => Math.Max(Segmented(i).Length, g.Gloss.Length)).ToList();
        string Aligned(Func<int, string> line) =>
            string.Join("  ", groups.Select((_, i) => line(i).PadRight(widths[i]))).TrimEnd();
        return string.Join(Environment.NewLine,
            [Text, .. phonetic ? [Transcribed()] : Array.Empty<string>(), Aligned(Segmented), Aligned(i => groups[i].Gloss), $"'{Translation}'"]);
    }
}

/// <summary>One word of a sentence, and the group it's said in.</summary>
public record RenderedWord(SurfaceForm Group, Word Word)
{
    public string Gloss => Word.Gloss;

    public string Spell(Orthography orthography) => Group.Spell(orthography, Word);
}
