namespace LanguageGenerator;

//clauses joined, put under others and put inside phrases, and questions and judgments, which are of whole clauses
public static partial class Syntax
{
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
        foreach (var (conjunct, before) in Recasting.Conjuncts(joined, null))
        {
            var spine = Recasting.Collected(conjunct, tense);
            //the subject as the clause is said, as 'at you is a purse' has none to share
            var subject = Recasting.Recast(speech, spine).Event.Subject;
            var drop = previous is { } said && said.Equals(subject);
            if (before is { } conjunction && speech.Language.Conjunctions.BetweenClauses(conjunction) is { } between)
            {
                words.Add(new Word([between.Root]));
            }
            words.AddRange(tense is null
                ? Words(speech, Recasting.Recast(speech, spine), new Balanced([], drop)).Words
                : Words(speech, spine, [], drop).Words);
            previous = subject;
        }
        //each has a finite verb of its own, so a suffix marking them together goes on the last word
        return new(words, null);
    }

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
        var clause = deranked ?? Words(speech.Within, shares ? WithSubject(dependent, Recasting.Pronominal(speech, main)) : dependent);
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
            RelativeStrategy.Resumptive => (Recasting.Pronominal(speech, head), null),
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
        return clause.Value is Clause c ? Recasting.Rebuilt(c, e => e.Refilled(Fill)) : clause;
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
        var clause = deranked ?? Words(speech, shares ? WithSubject(dependent, Recasting.Pronominal(speech, Main())) : dependent);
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
            || Recasting.JoinsEvents(embedded.StateOfAffairs))
        {
            return null;
        }
        var wanted = Recasting.Collected(embedded.StateOfAffairs, tense);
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
        if (statement.Value is not Clause { Value: Declarative { Propositional.Value: Proposition proposition } } || Recasting.JoinsEvents(proposition.StateOfAffairs))
        {
            return null;
        }
        var spine = Recasting.Collected(proposition.StateOfAffairs, proposition.Tense);
        if (spine.HasModal)
        {
            return null;
        }
        var folded = Fold(speech, spine);
        var recast = Recasting.Recast(speech, folded);
        //a clause that compares its manner with two clauses says both, and keeps its verb
        if (recast is not { Event.Predicate.Value: Doing or Done }
            || recast.Event.Adverbs.Any(a => InTwoClauses(speech, a)))
        {
            return null;
        }
        //a passive said as the active has the agent as its subject, which isn't the main clause's, and
        //an inverted verb's experiencer is what was
        var dropped = dropSubject && (Recasting.Experiencer(recast)?.Argument ?? recast.Event.Subject).Equals(folded.Event.Subject);
        var marker = markedAs is { } role ? speech.Language.RoleMarkers[role] : null;
        return Words(speech, recast, new Deranked(dropped, marker));
    }

    //whether a clause, or any of the events it joins, leaves its subject to the main clause
    private static bool SharesSubject(Sentence statement) => statement.Value is Clause clause && clause.StateOfAffairs.Events.Any(e => e.Subject.Value is Shared);

    //a clause with this as the subject it shares, which an event joined in it with a subject of its own
    //doesn't. A command is never under another clause, so it never shares one's subject
    private static Sentence WithSubject(Sentence statement, Argument subject) => statement switch
    {
        Clause { Value: Directive } => statement,
        Clause c => Recasting.Rebuilt(c, e => e.Subject.Value is Shared ? e with { Subject = subject } : e),
        Coordinated<Sentence> or Subordinated => statement,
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

    /*
      a proposition's words, with words said where its obliques go, before them: its verb with its
      operators, or, where an epistemic modal is a verb, as the complement of that verb, which keeps
      its own. An epistemic modal that isn't a verb is marked on the verb outside everything else
      there, since it judges the whole proposition, as 'he may have to leave' judges an obligation
     */
    private static ClauseWords Words(Speech speech, Propositional propositional, IReadOnlyList<Word> adverbs)
    {
        var (proposition, epistemic, denied) = Judgment(propositional);
        if (Recasting.JoinsEvents(proposition.StateOfAffairs))
        {
            return epistemic is null && adverbs.Count == 0
                ? Joined(speech, proposition.StateOfAffairs, proposition.Tense)
                : throw new ArgumentException("A judgment or a question over joined states of affairs can't be said yet.", nameof(propositional));
        }
        var spine = Recasting.Collected(proposition.StateOfAffairs, proposition.Tense);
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
        var verb = new VerbComplex(modal.Word, [.. VerbRealization.NegationLayers(speech.Language.Negation, denied), .. VerbRealization.RegisterLayers(speech)], new Finiteness.Finite(Tense.Present, Viewpoint.Imperfective, it));
        var (complement, balanced) = ComplementWords(speech, new Said(judged), null);
        var last = balanced && speech.Language.Complementation.Last;
        return new([.. Flat(Order(speech.Language.WordOrder, subject, VerbRealization.Linearized(speech, verb), last ? null : complement, WhereObliquesGo(speech, [(Closeness.Reason, adverbs)]))), .. last ? complement : []],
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
        var stated = Recasting.Rebuilt(question.Propositional, e => e with { Adverbs = [.. e.Adverbs.Where(a => a.Value is not QuestionAdverbial)] });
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
        var (words, finite) = Words(speech, Recasting.Rebuilt(stated, e => e.Refilled(a => a.Value is QuestionWord ? new Gap(null) : a)), []);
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
    private static IEnumerable<Filler> Roles(Speech speech, Sentence statement) => statement switch
    {
        Clause clause => clause switch
        {
            Declarative stated => FillersOf(speech, stated.Propositional.Proposition),
            Interrogative or Directive => [],
        },
        Coordinated<Sentence> or Subordinated => [],
    };

    private static IEnumerable<Filler> FillersOf(Speech speech, Proposition proposition) =>
        FillersOf(speech, Recasting.Recast(speech, Fold(speech, Recasting.Collected(proposition.StateOfAffairs, proposition.Tense))));

    /*
      what fills each of a recast clause's roles, and where it says a causing with 'make', those of
      what's caused too, which 'make' takes as a clause. What's said to be is in the role its
      existential puts it in, and an owner that's still a subject is a topic, as Topical says one
     */
    private static IEnumerable<Filler> FillersOf(Speech speech, Spine spine)
    {
        var made = spine.Event.Predicate.Value is Done { Active.Value: Doing passive } ? passive : spine.Event.Predicate.Value as Doing;
        return spine.Caused && made is { Object: { Value: Complement { Value: Wanted wanted } } }
            ? [.. spine.Event.Fillers, .. FillersOf(speech, Recasting.Recast(speech, Recasting.Collected(wanted.StateOfAffairs, spine.Tense ?? Tense.Present)))]
            : spine.Event.Predicate switch
            {
                Existing => Existentially(spine.Event.Subject),
                Having having => Existentially(having.Possessed),
                Doing or Done or Being or Causing => spine.Event.Fillers,
            };
        IEnumerable<Filler> Existentially(Argument pivot) => spine.Event.Fillers.Select(f =>
            f.Oblique is not null ? f : f with { Role = f.Argument.Equals(pivot) ? PivotRole(speech, pivot) : Role.IntransitiveSubject });
    }
}
