namespace LanguageGenerator;

//one clause, by its kind of predicate: a verb, a copula or an existential, and the order its parts go in
public static partial class Syntax
{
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
        return argument switch
        {
            Complement complement => Placed(ComplementWords(speech, complement, subject)),
            Quotation quotation => Placed((Quoted(speech, quotation), true)),
            NounPhrase or Pronoun or DemonstrativePronoun or Argument.Partitive or Coordination or QuestionWord or DemonstrativePlace or Gap or RelativeWord
                or Shared or Impersonal or Promoted or Itself or EachOther or ReflexivePronoun or Unspecified => (Inflect(speech, argument, Role.DirectObject), []),
        };
        //only a clause that keeps its verb goes last
        (IReadOnlyList<Word>?, IReadOnlyList<Word>) Placed((IReadOnlyList<Word> Words, bool Balanced) clause) =>
            clause.Balanced && last ? (null, clause.Words) : (clause.Words, []);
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
            && !VerbRealization.HonorLayers(speech, spine.Event.Subject).Any()
            && speech.Language.Predication.Drops(said, spine.IsNegated, locational);
    }

    //an adjective joined to others, which can be compared but can't take a standard of its own yet
    private static Adjective Unstandarded(Adjective adjective) => adjective.Grade is { Value: Comparative { Standard: not null } }
        ? throw new ArgumentException("Adjectives joined can't be compared with standards of their own yet.", nameof(adjective))
        : adjective;

    //a predicate's adjectives and how they're joined: one alone, or several said of the subject
    //together, joined as clauses are, since a predicate is what a clause says
    private static (IReadOnlyList<Adjective> Adjectives, Lexeme? Between)? PredicateAdjectives(Speech speech, Attribute attribute) => attribute switch
    {
        Adjective adjective => ([adjective], null),
        AdjectiveCoordination together => ([.. together.Adjectives.Select(Unstandarded)], speech.Language.Conjunctions.BetweenClauses(together.Conjunction)),
        NounPhrase or LanguageGenerator.Oblique => null,
    };

    //a clause that states something, with what's folded into its verb, and with words said where its obliques go, before them
    private static ClauseWords Words(Speech speech, Spine spine, IReadOnlyList<Word> adverbs, bool dropSubject) => spine.Tense is not null
        ? Words(speech, Recasting.Recast(speech, Fold(speech, spine)), new Balanced(adverbs, dropSubject))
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
            Doing doing => Verbal(speech, spine, VerbRealization.Said(speech, spine, doing.Verb, Recasting.Experiencer(spine) is { } felt ? spine.Event with { Subject = felt.Argument } : spine.Event, null),
                doing.Object, null, rank),
            Done when spine.Tense is null => throw new ArgumentException("A command can't be passive yet.", nameof(spine)),
            //a passive of a causing keeps the object or the causee that wasn't promoted
            Done { Active.Value: Doing doing } done => Verbal(speech, spine, VerbRealization.Said(speech, spine, doing.Verb, spine.Event,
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
        spine.Tense is null && spine.Event.Subject.Value is Pronoun && Agreement.AgreementOf(speech, spine.Event.Subject).Person == Person.Second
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
            ? VerbRealization.Complex(speech, verb, tense, spine.Operators, spine.Event.Subject)
            : VerbRealization.Commanded(speech, verb, spine.Event.Subject, spine.IsNegated),
        Deranked deranked => new VerbComplex(verb.Verb, VerbRealization.Layers(speech, [.. spine.Operators.Where(o => Recasting.AspectualOf(o) is null)], verb.Layers).Layers,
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
        var experiencer = Recasting.Experiencer(spine);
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
        IReadOnlyList<Word> words = [.. Flat(Order(speech.Language.WordOrder, first, VerbRealization.Linearized(speech, complex), second,
            WhereObliquesGo(speech, [(Closeness.Reason, AdverbsOf(rank)), (Closeness.Complement, agentWords), .. Adverbials(speech, @event.Adverbs, obliques)]))), .. last];
        return new(rank.Value is Deranked { Marker: { } marker } ? WithAdposition(words, marker.Adposition) : words, complex.Outermost.Root);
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
        VerbComplex Be(Lexeme copula, IReadOnlyList<VerbLayer> derived) => Complex(speech, new Respectful(copula, [.. derived, .. VerbRealization.HonorLayers(speech, subject)]), concorded, rank);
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
            var predicate = Join(adjectives.Select((a, i) => Graded(speech, VerbRealization.Linearized(speech, verbs[i]), lexemes[i].Root, a)), between);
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
            return new(Flat(Order(speech.Language.WordOrder, subjectWords, be is null ? [] : VerbRealization.Linearized(speech, be), null, WhereObliquesGo(speech, modifiers))), be?.Outermost.Root);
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
        return new(Flat(Order(speech.Language.WordOrder, subjectWords, copula is null ? [] : VerbRealization.Linearized(speech, copula), complement, WhereObliquesGo(speech, modifiers))), copula?.Outermost.Root);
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
        IReadOnlyList<VerbLayer> honor = respectful is null && !pivotIsObject ? [.. VerbRealization.HonorLayers(speech, pivot)] : [];
        var agreesWith = !pivotIsObject && existential.Verb.Pivot.Agrees ? pivot : it;
        var complex = drops ? null : Complex(speech, new Respectful(verb, honor), said with { Event = said.Event with { Subject = agreesWith } }, rank);
        return new(Flat(Order(language.WordOrder, subjectWords, complex is null ? [] : VerbRealization.Linearized(speech, complex),
            standIn is null ? null : pivotWords, WhereObliquesGo(speech, modifiers))), complex?.Outermost.Root);
    }

    //the honorific or humble word that says something is, where it's said of what takes one, or null for the plain one
    private static Lexeme? RespectfulExistential(Speech speech, Argument pivot)
    {
        var politeness = speech.Language.Politeness;
        var honored = Agreement.Honored(speech, pivot);
        return honored && politeness.Honoring.Words.Contains(LanguageGenerator.Existential.Meaning) ? speech.Language.WordCoiner.Verb(LanguageGenerator.Existential.Meaning, Respect.Honorific)
            : !honored && politeness.Humbling.Words.Contains(LanguageGenerator.Existential.Meaning) && VerbRealization.DefersBefore(speech, pivot) ? speech.Language.WordCoiner.Verb(LanguageGenerator.Existential.Meaning, Respect.Humble)
            : null;
    }

    //the role whose case what's said to be takes: the object of 'have', and otherwise the subject, as an
    //honorific or humble word says it as a word of its own does
    private static Role PivotRole(Speech speech, Argument pivot) =>
        RespectfulExistential(speech, pivot) is null && speech.Language.Existential.PivotIsObject ? Role.DirectObject : Role.IntransitiveSubject;

    //a predicate noun or adjective, said of this subject
    private static IReadOnlyList<Word> PredicateComplement(Speech speech, Attribute attribute, Argument subject) => attribute.Value switch
    {
        //a standard's adjective is left out where it's the comparison's, as in 'than it should be', unless it's the verb
        Adjective { Grade.Value: DegreeGap } => [],
        NounPhrase noun => Inflect(speech, noun, Role.IntransitiveSubject),
        AdjectiveCoordination together => Join(together.Adjectives.Select(a => PredicateComplement(speech, Unstandarded(a), subject)), speech.Language.Conjunctions.BetweenClauses(together.Conjunction)),
        Adjective adjective when speech.Language.AdjectiveAgreement == AdjectiveAgreement.Agreement && Agreement.PredicateAgreementOf(speech, subject) is var (number, gender) =>
            Graded(speech, [Agreement.AgreeingAdjective(speech, speech.Language.WordCoiner.Adjective(adjective.Meaning),
                GrammemeFallback.Features(speech.Language.Paradigms.Nouns, [number, CaseFor(speech, speech.Language.RoleMarkers[Role.IntransitiveSubject])]),
                gender)], speech.Language.WordCoiner.Adjective(adjective.Meaning).Root, adjective),
        Adjective adjective => Graded(speech, [new Word([speech.Language.WordCoiner.Adjective(adjective.Meaning).Root])], speech.Language.WordCoiner.Adjective(adjective.Meaning).Root, adjective),
        _ => throw new ArgumentException("A predicate is a noun or an adjective.", nameof(attribute)),
    };

    //a language that drops subject pronouns leaves the verb's agreement, if any, to say who
    private static IReadOnlyList<Word> Subject(Speech speech, Argument subject, Role role) =>
        subject.Value is Pronoun && speech.Language.Pronouns.DropsSubjects ? [] : Inflect(speech, subject, role);

    //each constituent keeps its own particles with it
    private static IReadOnlyList<Word> Flat(IEnumerable<IReadOnlyList<Word>> constituents) => [.. constituents.SelectMany(c => c)];

    //the order's own letters say where each constituent goes; an intransitive clause just has no O.
    //Obliques go together, as X, before or after the verb and object, or just before the verb
    private static IEnumerable<IReadOnlyList<Word>> Order(WordOrder order, IReadOnlyList<Word> subject, IReadOnlyList<Word> verb, IReadOnlyList<Word>? @object, IReadOnlyList<Word> obliques) =>
        Letters(order, @object is not null, obliques.Count > 0).Select(letter => letter switch
        {
            'S' => subject,
            'V' => verb,
            'X' => obliques,
            'O' => @object!,
            _ => throw new ArgumentOutOfRangeException(nameof(order), letter, null),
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
                ObliquePosition.AfterVerbAndObject => verbAndObject.Max() + 1,
                _ => throw new ArgumentOutOfRangeException(nameof(order), order.ObliquePosition, null),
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
            NegativeIndefiniteNegation.Never => false,
            var negation => throw new InvalidOperationException($"{negation} isn't a way to negate with an indefinite."),
        };
        return negated ? Recasting.Denied(spine) : spine;
    }

    private static IEnumerable<Argument> Given(Argument? argument) => argument.HasValue ? [argument.GetValueOrDefault()] : [];

    private static IReadOnlyList<Argument> ObliqueArguments(ValueList<Oblique> obliques) => [.. obliques.Select(o => o.Argument)];
}
