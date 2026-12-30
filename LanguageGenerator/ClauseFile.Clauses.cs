namespace LanguageGenerator;

//a clause with its verb and what fills its roles, on its own or in brackets, and the gaps in one that's relative or a standard
public static partial class ClauseFile
{
    /*
      the gaps in a statement outside its relative clauses, wherever they are: in its roles, in noun
      phrases, joined to others, or in clauses inside it. A complement's shared subject is no gap of
      its own, even where the main clause's is one
     */
    private static int Gaps(Sentence statement) => ClauseVocabulary.ArgumentsOf(statement).Sum(Gaps);

    private static int Gaps(Argument argument) => argument switch
    {
        Gap => 1,
        NounPhrase { Head.Value: Noun noun } => ClauseVocabulary.Given(noun.Possessor).Sum(Gaps) + noun.Adjectives.SelectMany(a => a.Arguments).Sum(Gaps),
        NounPhrase => 0,
        Argument.Partitive p => Gaps(p.Whole.Argument),
        Coordination c => c.Items.Sum(Gaps),
        Complement c => ClauseVocabulary.ArgumentsOf(c).Sum(Gaps),
        Quotation q => ClauseVocabulary.ArgumentsOf(q.Utterance).Sum(Gaps),
        Pronoun or DemonstrativePronoun or QuestionWord or DemonstrativePlace or RelativeWord or Shared or Impersonal or Promoted or Itself or EachOther or ReflexivePronoun or Unspecified => 0,
    };

    //a clause that isn't relative has no gap, which marks only where a relative clause's noun goes,
    //and no degree gap, which goes only in a standard
    private static Sentence Ungapped(Sentence statement, int number) => Gaps(statement) == 0 ? WithoutDegreeGap(statement, number)
        : throw new ClauseFormatException("_ marks the role a relative clause's noun fills in it, so it goes only inside relative:[...], as in object:(net.DEF relative:[mend.PST  subject:3SG.F  object:_]).", number);

    //the degree gaps in a statement's own events, outside the clauses inside it, which are read on their own
    private static int DegreeGaps(Sentence statement) => statement switch
    {
        Clause c => c.StateOfAffairs.Events.Sum(e => e.Adjectives.Count(a => a.Grade is { Value: DegreeGap })),
        Coordinated<Sentence> c => DegreeGaps(c.First) + DegreeGaps(c.Second),
        Subordinated s => DegreeGaps(s.Main),
    };

    private static Sentence WithoutDegreeGap(Sentence statement, int number) => DegreeGaps(statement) == 0 ? statement : throw DegreeGapOutsideStandard(number);

    private static ClauseFormatException DegreeGapOutsideStandard(int number) =>
        new($"_ as an adjective: or manner: goes only in a clause in standard:[...], where it stands for what's compared, as in {TokenParser.StandardExample}.", number);

    /*
      a clause a comparison is with, as in 'warmer than it should be': a clause of its own that says
      something, with _ as its one adjective: or manner:, where its degree goes. The clause it's in
      gives _ its word
     */
    private static Propositional ParseStandard(SyntaxClause written, int number)
    {
        if (written.Items.Count == 0)
        {
            throw new ClauseFormatException($"A standard:[...] needs a clause inside its brackets, as in {TokenParser.StandardExample}.", number);
        }
        var clause = ParseClause(written, number, null, "A standard can't be said to someone: say who's addressed in the main clause.");
        return clause.Value switch
        {
            Clause { Value: Directive } => throw new ClauseFormatException("A standard can't be a command.", number),
            Clause { Value: Interrogative } => throw new ClauseFormatException("A standard can't be a question.", number),
            Clause c when c.StateOfAffairs.Events.Skip(1).Any() => throw new ClauseFormatException("A standard can't join events yet.", number),
            _ when Gaps(clause) > 0 => throw new ClauseFormatException($"A standard's _ is its adjective: or manner:, not one of its roles, as in {TokenParser.StandardExample}.", number),
            _ when DegreeGaps(clause) != 1 => throw new ClauseFormatException($"A standard:[...] has one _, as its adjective: or manner:, as in {TokenParser.StandardExample}.", number),
            Clause { Value: Declarative stated } => stated.Propositional,
            _ => throw new ClauseFormatException("A standard is one clause.", number),
        };
    }

    //a standard's clause with the word its degree gap stands for
    private static Propositional Gapped(Propositional clause, string meaning) => clause.Rebuilt(p => p with
    {
        StateOfAffairs = p.StateOfAffairs.Rebuilt(e => e with
        {
            Predicate = e.Predicate.Value is Being { Attribute.Value: Adjective { Grade.Value: DegreeGap } gap } being ? being with { Attribute = gap with { Meaning = meaning } } : e.Predicate,
            Adverbs = [.. e.Adverbs.Select(a => a.Value is Manner { Adjective: { Grade.Value: DegreeGap } gap } ? new Manner(gap with { Meaning = meaning }) : a)],
        }),
    });

    //a standard that's an argument: anything but a question word, yet
    private static Argument StandardArgument(SyntaxValue value, int number) => ParseArgument(value, number) is var standard && standard.Value is QuestionWord
        ? throw new ClauseFormatException("A comparison can't ask about its standard yet.", number)
        : Binding.Bound(standard).Cast<Argument?>().FirstOrDefault() is { } bound ? throw new ClauseFormatException($"A comparison can't compare with {Binding.Written(bound)} yet, as 'taller than himself' would.", number)
        : standard;

    /*
      the roles of a relative clause's own that its gap is in. It can be its subject, its object, the
      agent of a passive or an oblique, but not what it compares something with
     */
    private static IEnumerable<string> GapRoles(Sentence statement)
    {
        return statement switch
        {
            Clause c => [.. c.StateOfAffairs.Events.SelectMany(e => e.Fillers).Where(f => f.Argument.Value is Gap).Select(NameOf),
                .. c.StateOfAffairs.Events.Any(e => e.Predicate.Value is Being { Attribute.Value: Adjective { Grade.Value: Comparative { Standard.Value: Argument { Value: Gap } } } }) ? ["standard"] : Array.Empty<string>()],
            Coordinated<Sentence> or Subordinated => [],
        };

        //an oblique's role is written as its name, as a location be says its subject is in is
        static string NameOf(Filler filler) => filler switch
        {
            { Oblique: { } oblique } => oblique.Role.ToString().ToLowerInvariant(),
            { Role: Role.IntransitiveSubject or Role.TransitiveSubject } => "subject",
            { Role: Role.DirectObject } => "object",
            { Role: Role.Agent } => "agent",
            { Role: Role.Experiencer } => "experiencer",
            { Role: var role } => throw new ArgumentOutOfRangeException(nameof(filler), role, null),
        };
    }

    /*
      a relative clause: a clause of its own with one gap, in one of its own roles rather than in a
      noun phrase or a clause inside it, where its noun goes. It says something of its noun, so it
      can't be a command, a question or said to someone
     */
    private static Propositional ParseRelative(SyntaxValue value, int number)
    {
        const string Example = "relative:[mend.PST  subject:3SG.F  object:_]";
        if (value.Value is not SyntaxClause written || written.Items.Count == 0)
        {
            throw new ClauseFormatException($"relative: is a clause in brackets with _ where its noun goes, as in (net.DEF {Example}), not '{value.Text}'.", number);
        }
        var clause = ParseClause(written, number, null, "A relative clause can't be said to someone: say who's addressed in the main clause.");
        var roles = GapRoles(clause).ToList();
        return clause.Value switch
        {
            Clause { Value: Directive } => throw new ClauseFormatException("A relative clause can't be a command: it says something of its noun.", number),
            Clause { Value: Interrogative } => throw new ClauseFormatException("A relative clause can't be a question.", number),
            Clause c when c.StateOfAffairs.Events.Skip(1).Any() => throw new ClauseFormatException("A relative clause can't join events yet.", number),
            _ when roles.Count == 0 && Gaps(clause) == 0 => throw new ClauseFormatException($"A relative clause needs _ in the role its noun fills in it, as in {Example}.", number),
            _ when roles.Count != 1 || Gaps(clause) != 1 => throw new ClauseFormatException("A relative clause has one _, in a role of its own, not inside a noun phrase or another clause in it.", number),
            _ when roles[0] == "standard" => throw new ClauseFormatException("A relative clause's noun can't be what it compares something with yet.", number),
            _ when DegreeGaps(clause) > 0 => throw DegreeGapOutsideStandard(number),
            Clause { Value: Declarative stated } => stated.Propositional,
            _ => throw new ClauseFormatException("A relative clause is one clause.", number),
        };
    }

    //a clause that can't be said to anyone, as one inside another can't, with what to say where it is
    private static Sentence ParseClause(SyntaxClause written, int number, Argument? impliedSubject, string unaddressable)
    {
        var statement = ParseClause(written, number, impliedSubject, told: false, out var said);
        return said is { Hearer: null, Addressee: null } ? statement : throw new ClauseFormatException(unaddressable, number);
    }

    //a clause, and who it's said to, if it says. A subject that isn't said is the given one, if there
    //is one. One of a command's joined events is told, though only the conjunction has IMP
    private static Sentence ParseClause(SyntaxClause written, int number, Argument? impliedSubject, bool told, out Spoken said)
    {
        if (written.Items is not [{ Role: null, Value.Value: SyntaxWord head }, ..])
        {
            throw written.Items.Count == 0
                ? new ClauseFormatException("A clause needs a verb.", number)
                : new ClauseFormatException($"A clause starts with its verb, not with '{written.Items[0].Text}'.", number);
        }
        var (verb, glosses) = TokenParser.ParseWord(head.Text, number);
        if (Conjunctions.TryGetValue(verb, out var conjunction))
        {
            return ParseJoined(conjunction, verb, glosses, written, number, impliedSubject, told, out said);
        }
        var features = VerbParser.ParseVerbFeatures(verb, glosses, told, number);
        //why and how fill no role, so they're written on their own
        static bool IsAdverb(SyntaxItem item) => item is { Role: null, Value.Value: SyntaxWord { Text: var text } } && TokenParser.QuestionAdverbs.ContainsKey(text);
        var adverb = written.Items.Skip(1).Where(IsAdverb).ToList() switch
        {
            [] => (QuestionAdverb?)null,
            [var one] => TokenParser.QuestionAdverbs[one.Text],
            _ => throw new ClauseFormatException("A question can only ask one thing yet: one why or how.", number),
        };
        var roles = ParseRoles(verb, written.Items.Skip(1).Where(i => !IsAdverb(i)), features.Imperative, impliedSubject, number);
        Binding.CheckBound(roles, features, number);
        var addressee = roles.Arguments.TryGetValue("addressee", out var called) ? ToAddressee(called, number) : null;
        said = new Spoken(roles.Hearer, addressee);
        var copula = CopulaOf(verb, roles);
        //a copula says what its subject is with a word of the grammar's own, so it names no meaning
        if (copula is null)
        {
            TokenParser.CheckMeaning(verb, PartOfSpeech.Verb, number);
        }
        CheckRoles(verb, copula, features, roles, number);
        CheckCommand(features, roles, number);
        CheckComparison(copula, features, roles, number);
        var asked = CheckQuestion(features, roles, adverb, number);

        var subject = features.Imperative ? ToDirectiveSubject(verb, features, roles, impliedSubject, addressee, number) : ToSubject(roles, impliedSubject, number);
        var predicate = features.Causative is { } causation ? ToCausing(verb, copula, features, roles, causation, number) : ToPredicate(verb, copula, features, roles, number);
        IReadOnlyList<Adverbial> adverbs = roles.Adverbs;
        if (roles.ComparedAlone)
        {
            //not in a command, which the checks above make sure of, and in a causative, of what's caused
            predicate = predicate.Value is Causing causing
                ? causing with { Caused = causing.Caused with { Predicate = ToCompared((Being)causing.Caused.Predicate.Value!, roles.Standard, features, number) } }
                : ToCompared((Being)predicate.Value!, roles.Standard, features, number);
        }
        else if (roles.Standard is { } standard)
        {
            //the one comparative manner, which the checks above make sure of
            adverbs = [.. adverbs.Select((a, i) => i == roles.ComparedManners[0] ? new Manner(Compared(((Manner)a.Value!).Adjective, standard)) : a)];
        }
        var @event = new Event(predicate, subject, EventObliques(predicate, roles),
            [.. adverbs, .. adverb is { } why ? [new QuestionAdverbial(why)] : Array.Empty<Adverbial>()]);
        //a negative indefinite says the clause is negated, and a language whose verb takes negation
        //beside one adds it itself
        if (features.Negated && @event.Arguments.Any(Indefinites.IsNegative))
        {
            throw new ClauseFormatException("A clause with nobody, nothing, nowhere or no already says 'not', so its verb takes no NEG, as in come.PST subject:nobody for 'nobody came'.", number);
        }
        return ToClause(@event, features, asked, number);
    }

    //whether an event joined with others has the subject they share, or joins any that do
    private static bool LeavesSubject(SyntaxClause @event) => @event.Items.All(i => i.Role != "subject")
        && (@event.Items is not [{ Role: null, Value.Value: SyntaxWord verb }, ..] || !Conjunctions.ContainsKey(verb.Text.Split('.')[0])
            || @event.Items.Any(i => i is { Role: null, Value.Value: SyntaxClause inner } && LeavesSubject(inner)));

    /*
      states of affairs joined under one tense and sentence type, as in 'she turns and walks away':
      the conjunction heads them, glossed with what they share, the tense, the mood and any aspect
      over them all, with the subject they share, if they do, and who's addressed, and each event
      goes in brackets with its own roles and its own negation, modal, aspect or passive. An event
      with no subject has the shared one, or a command's 'you'. A negation, a modal or a question
      over them all can't be said yet, since saying it on each changes what it says, and but joins
      only clauses
     */
    private static Sentence ParseJoined(Conjunction conjunction, string word, IReadOnlyList<Grammeme> glosses, SyntaxClause written, int number, Argument? impliedSubject, bool told, out Spoken said)
    {
        const string Example = "and.PST  subject:3SG.F  [turn]  [walk  goal:away]";
        //a verb after it is a clause joined to the one above, which the line can't follow when it's first
        if (written.Items.Skip(1).FirstOrDefault() is { Role: null, Value.Value: SyntaxWord })
        {
            throw new ClauseFormatException($"A line starting with '{word}' joins a clause to the one above it, so it can't come first.", number);
        }
        if (conjunction == Conjunction.But)
        {
            throw new ClauseFormatException("but joins only clauses, on a line of its own starting with but.", number);
        }
        var features = VerbParser.ParseVerbFeatures(word, glosses, told, number);
        if (features.Question || features.Modality is not null || features.Negated)
        {
            throw new ClauseFormatException("A negation, a modal or Q over joined events can't be said yet, since saying it on each changes what it says: "
                + "write it on each event, or join whole clauses on lines of their own.", number);
        }
        if (features.Imperative && features.Aspect is not null || features.Passive || features.Causative is not null)
        {
            throw new ClauseFormatException(features.Passive ? "PASS goes on the event that's passive, not on the conjunction."
                : features.Causative is not null ? "CAUS goes on the event that's caused, not on the conjunction."
                : "A command has no aspect.", number);
        }
        List<SyntaxClause> events = [];
        Argument? subject = impliedSubject;
        NounPhrase? addressee = null;
        Hearer? heard = null;
        foreach (var item in written.Items.Skip(1))
        {
            switch (item)
            {
                case { Role: null, Value.Value: SyntaxClause @event }:
                    events.Add(@event);
                    break;
                case { Role: "subject" }:
                    subject = ParseArgument(item.Value, number);
                    break;
                case { Role: "addressee" }:
                    addressee = ToAddressee(ParseArgument(item.Value, number), number);
                    break;
                case { Role: "hearer" }:
                    heard = ParseHearer(item.Value, number);
                    break;
                default:
                    throw new ClauseFormatException($"Joined events share only their subject: and who they're said to, addressee: and hearer:, on the conjunction; '{item.Text}' goes in the brackets of the event it's part of.", number);
            }
        }
        said = new Spoken(heard, addressee);
        if (events.Count < 2)
        {
            throw new ClauseFormatException($"A conjunction heading a clause joins two events or more, each in brackets, as in {Example}.", number);
        }
        if (written.Items.FirstOrDefault(i => i.Role == "subject") is { } unused && !events.Any(LeavesSubject))
        {
            throw new ClauseFormatException($"Every event joined has a subject of its own, so none has '{unused.Text}': leave it out, or leave out the subject of the events that share it.", number);
        }
        var shared = features.Imperative ? Told(subject, addressee, number) : subject;
        StateOfAffairs? layers = null;
        foreach (var @event in events)
        {
            if (@event.Items is [{ Role: null, Value.Value: SyntaxWord verb }, ..]
                && TokenParser.ParseWord(verb.Text, number).Features.FirstOrDefault(f => f is Tense or EpistemicModality || f == Mood.Imperative || f == Mood.Interrogative) is { } whole)
            {
                throw new ClauseFormatException($"{whole.Gloss} is what joined events share, so it goes on the conjunction, as in and.{whole.Gloss}, not on one of them.", number);
            }
            var clause = ParseClause(@event, number, shared, features.Imperative, out var spoken);
            if (spoken is not { Hearer: null, Addressee: null })
            {
                throw new ClauseFormatException("Who's addressed goes on the conjunction, not on one of the events it joins.", number);
            }
            var joined = clause.Value switch
            {
                Clause { Value: Declarative { Propositional.Value: Proposition proposition } } => proposition.StateOfAffairs,
                Clause { Value: Directive directive } => directive.StateOfAffairs,
                _ => throw new ClauseFormatException("An event in brackets says something, and can't ask yet.", number),
            };
            layers = layers is { } before ? new Coordinated<StateOfAffairs>(conjunction, before, joined) : joined;
        }
        //a recurrence or relative tense on the conjunction is over them all, and a viewpoint goes on each
        return ToClause(layers!.Value, features, asked: false, number);
    }

    //what a verb says, with its glosses around it: the operators, and then whether it's a command, a statement or a question
    private static Clause ToClause(StateOfAffairs layers, VerbFeatures features, bool asked, int number)
    {
        //each operator wraps what's written before it, as glosses put a morpheme outside what it scopes over
        foreach (var @operator in features.Operators)
        {
            layers = @operator switch
            {
                Polarity => new Negated(layers),
                SituationalModality modal => new Modalized(modal, layers),
                Viewpoint viewpoint => VerbParser.Seen(viewpoint, layers, number),
                Recurrence recurrence => new Repeated(recurrence, layers),
                RelativeTense relative => new Related(relative, layers),
                _ => throw new InvalidOperationException($"{@operator.Gloss} scopes over nothing here."),
            };
        }
        if (features.Imperative)
        {
            return new Directive(layers);
        }
        //a judgment wraps the proposition, and a negation written after it denies the judgment
        Propositional proposition = new Proposition(layers, features.Tense ?? Tense.Present);
        if (features.Epistemic is { } epistemic)
        {
            proposition = new Judged(epistemic, proposition);
            proposition = features.Denied ? new Denied(proposition) : proposition;
        }
        return asked ? new Interrogative(proposition) : new Declarative(proposition);
    }

    //the roles only some verbs take: a passive's agent, a causative's causee, and the experiencer of seem
    private static void CheckRoles(string verb, Copula? copula, VerbFeatures features, ClauseRoles roles, int number)
    {
        if (roles.Arguments.ContainsKey("agent") && !features.Passive)
        {
            throw new ClauseFormatException($"Only a passive verb takes an agent:, as in {verb}.PASS subject:light agent:figure for 'the light is {verb}ed by a figure'.", number);
        }
        if (roles.Arguments.ContainsKey("causee") && features.Causative is null)
        {
            throw new ClauseFormatException($"Only a causative verb takes a causee:, who or what it causes to {verb}, as in {verb}.CAUS  subject:3SG.M  causee:dog.PL.DEF.", number);
        }
        if (roles.Arguments.ContainsKey("experiencer") && copula is not { Value: Appearing })
        {
            throw new ClauseFormatException($"Only seem and the verbs for how something seems to a sense take an experiencer:, saying who it seems so to, as in seem  subject:3SG.N  adjective:strange  experiencer:1SG for 'it seems strange to me'. Whoever feels is the subject of any other verb, as in like  subject:1SG  object:3SG.N.", number);
        }
    }

    //what a command can't say, or can't say yet
    private static void CheckCommand(VerbFeatures features, ClauseRoles roles, int number)
    {
        if (!features.Imperative)
        {
            return;
        }
        if (features.Passive)
        {
            throw new ClauseFormatException("A command can't be passive yet.", number);
        }
        if (features.Operators.Count(o => o is Polarity) > 1)
        {
            throw new ClauseFormatException($"A command takes one {Polarity.Negative.Gloss} yet, not one over another, as in 'don't not go'.", number);
        }
        if (roles.Compared || roles.Standard.HasValue)
        {
            throw new ClauseFormatException("A command can't compare yet.", number);
        }
        if (features.Modality is { } modality)
        {
            throw new ClauseFormatException($"A command can't take {modality.Gloss}: it already says what to do.", number);
        }
    }

    /*
      a standard: goes with the clause's one comparative, be's adjective: or a manner:. A comparison
      of the clause, be's or a manner's with a standard, can't take a modal or be negated yet, or be a
      command, which CheckCommand refuses, since a language that compares with two clauses would have
      to say each
     */
    private static void CheckComparison(Copula? copula, VerbFeatures features, ClauseRoles roles, int number)
    {
        var standard = roles.Standard;
        var manners = roles.ComparedManners;
        if (standard.HasValue && !roles.ComparedAlone && manners.Count == 0)
        {
            throw new ClauseFormatException(roles.Attribute switch
            {
                { Value: Adjective adjective } => $"A standard: compares a comparative adjective:, as in adjective:{adjective.Meaning}.CMPR for 'more {adjective.Meaning} than'.",
                { Value: AdjectiveCoordination } when roles.Compared => "Adjectives joined can't share a standard: yet, as in 'older and wiser than his brother'.",
                _ when copula is not null => "A standard: compares an adjective:, as in adjective:tall.CMPR standard:(man.PL) for 'taller than the men'.",
                _ => "A standard: compares a comparative adjective: or manner:, as in manner:slow.CMPR standard:cat for 'more slowly than the cat'.",
            }, number);
        }
        if (standard.HasValue && (roles.ComparedAlone ? 1 : 0) + manners.Count > 1)
        {
            throw new ClauseFormatException("A standard: goes with one comparative, and this clause has more than one.", number);
        }
        if (standard.HasValue && !roles.ComparedAlone && features.Negated)
        {
            throw new ClauseFormatException("A comparison can't be negated yet.", number);
        }
        if (features.Modality is { } modality && (roles.Compared || standard.HasValue))
        {
            throw new ClauseFormatException($"A comparison can't take {modality.Gloss} yet.", number);
        }
    }

    /*
      whether the clause is a question: a yes-no question with Q, or a content question with one
      question word in a role, or why or how. Where asks about a place, so it's only where, to where
      or from where, when asks about a time, so it's only in time:, and a question word can't be a
      standard yet
     */
    private static bool CheckQuestion(VerbFeatures features, ClauseRoles roles, QuestionAdverb? adverb, int number)
    {
        var questioned = roles.Arguments.Select(a => (a.Key, a.Value)).Concat(roles.Obliques.Select(o => (Key: o.Role, o.Oblique.Argument)))
            .Where(a => a.Item2.Value is QuestionWord).ToList();
        if (!features.Question && adverb is null && questioned.Count == 0)
        {
            return false;
        }
        if (features.Imperative)
        {
            throw new ClauseFormatException("A command can't be a question.", number);
        }
        if (questioned.Count + (adverb is null ? 0 : 1) > 1)
        {
            throw new ClauseFormatException("A question can only ask one thing yet: one who, what, where, when, why or how.", number);
        }
        if (features.Question && (adverb is not null || questioned.Count > 0))
        {
            throw new ClauseFormatException($"A question with {(adverb is { } a ? a.ToString().ToLowerInvariant() : WordOf(questioned[0].Item2))} needs no Q: Q is only for a yes-no question.", number);
        }
        if (questioned is [var (role, argument)])
        {
            var word = ((QuestionWord)argument.Value!).Word;
            if (role == "like")
            {
                throw new ClauseFormatException($"A question can't ask what something is like yet, as in like:{WordOf(argument)}.", number);
            }
            if (role == "duration")
            {
                throw new ClauseFormatException($"A question can't ask for how long yet, as in duration:{WordOf(argument)}.", number);
            }
            if (word == InterrogativeWord.Where && role is not ("location" or "goal" or "source"))
            {
                throw new ClauseFormatException($"where asks about a place, so it's location:where, goal:where for 'where to' or source:where for 'where from', not {role}:where.", number);
            }
            if ((word == InterrogativeWord.When) != (role == "time"))
            {
                throw new ClauseFormatException(word == InterrogativeWord.When
                    ? $"when asks about a time, so it's time:when, not {role}:when."
                    : $"A question asking when is time:when, not time:{WordOf(argument)}.", number);
            }
            if (roles.Obliques.Any(o => o.Oblique.Argument.Value is QuestionWord && o.Oblique.Configuration != Configuration.At))
            {
                throw new ClauseFormatException($"A question word can't take a configuration yet, as in 'under what?'.", number);
            }
        }
        return true;

        static string WordOf(Argument argument) => ((QuestionWord)argument.Value!).Word.ToString().ToLowerInvariant();
    }

    /*
      the subject and addressee are read first, whatever order they're written in, so that a clause
      in brackets can share the subject, which a command's is 'you'. The obliques and adverbs keep
      the order they're written in
     */
    private static ClauseRoles ParseRoles(string verb, IEnumerable<SyntaxItem> items, bool imperative, Argument? impliedSubject, int number)
    {
        var arguments = new Dictionary<string, Argument>();
        var obliques = new List<(string Role, Oblique Oblique)>();
        var adverbs = new List<Adverbial>();
        Attribute? attribute = null;
        Standard? standard = null;
        Hearer? hearer = null;
        var quoted = false;
        foreach (var item in items.OrderBy(i => i.Role is "subject" or "addressee" ? 0 : 1))
        {
            if (item.Role is not { } written)
            {
                throw new ClauseFormatException($"'{item.Text}' needs a role, as in subject:{item.Text}.", number);
            }
            var (role, configuration) = ParseConfiguration(written, number);
            var value = item.Value;
            if (role == "adverb")
            {
                throw new ClauseFormatException($"Say what an adverb says: when:{value.Text} for when, often:{value.Text} for how often or whether still, or manner: with an adjective for how, as manner:careful is 'carefully'.", number);
            }
            if (role == "possessor")
            {
                throw new ClauseFormatException($"A possessor goes inside its noun's parentheses, as in object:(house possessor:{value.Text}).", number);
            }
            if (role == "standing")
            {
                throw new ClauseFormatException($"A standing goes inside the parentheses of the noun or pronoun it's for, as in subject:(king.DEF standing:{value.Text}).", number);
            }
            if (!Roles.Contains(role))
            {
                throw new ClauseFormatException($"'{role}' isn't a role. The roles are {string.Join(", ", Roles)}.", number);
            }
            if (arguments.ContainsKey(role) || obliques.Any(o => o.Role == role) || role is "noun" or "adjective" && attribute.HasValue)
            {
                throw new ClauseFormatException(role is "noun" or "adjective" ? "The clause has more than one noun or adjective." : $"The clause has more than one {role}.", number);
            }
            if (role == "hearer")
            {
                hearer = hearer.HasValue ? throw new ClauseFormatException("The clause has more than one hearer.", number) : ParseHearer(value, number);
                continue;
            }
            //a standard is an argument or a clause, which the clause's comparative takes
            if (role == "standard")
            {
                if (standard.HasValue)
                {
                    throw new ClauseFormatException("The clause has more than one standard.", number);
                }
                standard = value.Value is SyntaxClause than ? ParseStandard(than, number) : StandardArgument(value, number);
                continue;
            }
            if (AttributeRoles(verb) is { Count: > 0 } said && said.Contains(role) && (attribute.HasValue || obliques.Any(o => said.Contains(o.Role))))
            {
                throw new ClauseFormatException($"{verb} says one thing of its subject: {Listed(said)}.", number);
            }
            if (role is "object" or "quote" && (quoted || role == "quote" && arguments.ContainsKey("object")))
            {
                throw new ClauseFormatException("The clause has more than one object: a quote: is what's said, in place of an object:.", number);
            }
            if (value.Value is SyntaxClause embedded)
            {
                arguments["object"] = role is "object" or "quote" ? ParseEmbedded(role, embedded, number)
                    : throw Misplaced($"{role}:", number);
                quoted |= role == "quote";
                continue;
            }
            if (role == "quote")
            {
                throw new ClauseFormatException($"quote: is what someone said, word for word, as a clause in brackets, as in quote:[be  subject:2SG  adjective:late], not '{value.Text}'.", number);
            }
            switch (role)
            {
                case var name when AdverbRoles.TryGetValue(name, out var kind):
                    adverbs.Add(TokenParser.ParseAdverb(value, kind, number));
                    break;
                case "manner":
                    adverbs.Add(value.Text == "_" ? new Manner(DegreeGapped) : TokenParser.ParseManner(value, number));
                    break;
                case "noun":
                    attribute = ParseArgument(value, number).Value switch
                    {
                        NounPhrase noun => noun,
                        QuestionWord => throw new ClauseFormatException($"be can't ask what its subject is yet, as in noun:{value.Text} for '{value.Text} are you?'.", number),
                        _ => throw new ClauseFormatException($"be can't say its subject is {value.Text} yet: the noun has to be a noun, not a pronoun.", number),
                    };
                    break;
                case "adjective" when value.Value is SyntaxGroup together:
                    attribute = ParseAdjectiveCoordination(together, number);
                    break;
                case "adjective":
                    attribute = value.Text == "_" ? DegreeGapped : TokenParser.ParseAdjective(value.Text, number);
                    break;
                case var name when ObliqueRoles.TryGetValue(name, out var oblique):
                    if (configuration != Configuration.At && !Oblique.Spatial.Contains(oblique))
                    {
                        throw new ClauseFormatException($"Only a role saying where can say in, on or under, as location., goal., source. and route. do, not {role}.", number);
                    }
                    obliques.Add((role, new Oblique(oblique, ParseObliqueArgument(value, oblique, configuration, number), configuration)));
                    break;
                case var _ when configuration != Configuration.At:
                    throw new ClauseFormatException($"Only a role saying where can say in, on or under, as location., goal., source. and route. do, not {role}.", number);
                default:
                    arguments[role] = ParseArgument(value, number);
                    break;
            }
        }
        return new ClauseRoles(arguments, obliques, attribute, adverbs, standard, hearer);
    }

    private static (string Role, Configuration Configuration) ParseConfiguration(string written, int number)
    {
        var parts = written.Split('.');
        return parts switch
        {
            [var role] => (role, Configuration.At),
            [var role, "at"] => throw new ClauseFormatException($"{role}:, with nothing after it, already means at, so {role}.at: is just {role}:.", number),
            [var role, var name] when Configurations.TryGetValue(name, out var configuration) => (role, configuration),
            [var role, var name] => throw new ClauseFormatException($"'{name}' isn't a configuration. After {role}. can come {string.Join(", ", Configurations.Keys)}.", number),
            _ => throw new ClauseFormatException($"A role takes one configuration, as in goal.in: for 'into', not {written}.", number),
        };
    }

    private static Argument ToDirectiveSubject(string verb, VerbFeatures features, ClauseRoles roles, Argument? impliedSubject, NounPhrase? addressee, int number)
    {
        if (features.Tense is not null || features.Aspect is not null)
        {
            throw new ClauseFormatException($"'{verb}' can't take {(features.Tense as Grammeme ?? features.Aspect)!.Gloss}: a command has no tense or aspect.", number);
        }
        return Told(roles.Arguments.TryGetValue("subject", out var subject) ? subject : impliedSubject, addressee, number);
    }

    //a clause that isn't a command needs a subject
    private static Argument ToSubject(ClauseRoles roles, Argument? impliedSubject, int number) =>
        (roles.Arguments.TryGetValue("subject", out var said) ? said : impliedSubject) is { } subject
            ? subject
            : throw new ClauseFormatException("The clause needs a subject, as in subject:dog.", number);

    /*
      who a command would have do it: its subject, any person, as 'let's go' has us and 'let him go'
      him, or else 'you', as many as its addressee is, as 'children, come' tells several
     */
    private static Argument Told(Argument? subject, NounPhrase? addressee, int number) => subject
        ?? (Pronoun)new SecondPerson(addressee?.Head.Value is Noun { Number: var called } && called != Number.Singular ? Number.Plural : Number.Singular, null);

    //a clause in brackets anywhere but an object: or quote:, which can come up wherever a value is
    //read: in a role, among a noun phrase's parts, or joined to others
    private static ClauseFormatException Misplaced(string where, int number) => new($"Only object: and quote: take a clause in brackets, not {where}.", number);

    //the words that start a complement clause, and what each says
    private static readonly Dictionary<string, ComplementKind> Complementizers = new()
    {
        ["that"] = ComplementKind.Proposition,
        ["to"] = ComplementKind.Event,
    };

    /*
      an object: or quote: in brackets. A quotation is said as it was said, so it can be anything a
      clause can, and takes nothing from the clause around it. A complement starts with that, for
      what's said, known or seen, which has a time of its own, or to, for what's wanted, tried or
      begun, whose time the main verb sets, so it has no tense or aspect; and only an event can leave
      out its subject, which is then the main clause's, as in 'they want to go home'
     */
    private static Argument ParseEmbedded(string role, SyntaxClause embedded, int number)
    {
        if (role == "quote")
        {
            if (embedded.Items.Count == 0)
            {
                throw new ClauseFormatException("A quote: needs what was said inside its brackets.", number);
            }
            var said = ParseUtterance(embedded, number);
            return said.Value is Message { Content.Value: Fragment { Value: Heading } }
                ? throw new ClauseFormatException("A heading isn't said, so it can't be quoted: quote: takes a clause or a fragment.", number)
                : new Quotation(said);
        }
        if (embedded.Items is not [{ Role: null, Value.Value: SyntaxWord { Text: var first } }, _, ..] || !Complementizers.TryGetValue(first, out var kind))
        {
            throw new ClauseFormatException("A clause in object: starts with that, for what's said, known or seen, or to, for what's wanted, tried or begun, " +
                "as in object:[that  be.PST  subject:2SG  adjective:late] or object:[to  go  goal:home]. What's said word for word is a quote:[...].", number);
        }
        var rest = embedded with { Items = [.. embedded.Items.Skip(1)] };
        if (kind == ComplementKind.Event && rest.Items[0].Value.Value is SyntaxWord verb
            && TokenParser.ParseWord(verb.Text, number).Features.FirstOrDefault(f => f is Tense || VerbParser.IsAspect(f)) is { } time)
        {
            throw new ClauseFormatException($"A clause starting with to can't take {time.Gloss}: the verb it's the object of says when.", number);
        }
        var shares = kind == ComplementKind.Event && !rest.Items.Any(i => i.Role == "subject");
        var clause = WithoutDegreeGap(ParseClause(rest, number, shares ? new Shared() : (Argument?)null, "Say who's addressed in the main clause, not in one inside it, unless it's quoted with quote:[...]."), number);
        return clause.Value switch
        {
            Clause { Value: Directive } => throw new ClauseFormatException($"A clause in object: can't be a command: write {(kind == ComplementKind.Event ? "to" : "that")} with a subject, or quote the command with quote:[...].", number),
            Clause { Value: Interrogative } => throw new ClauseFormatException("A question inside another clause can't be said yet, unless it's quoted with quote:[...].", number),
            Clause { Value: Declarative { Propositional: var said } } when kind == ComplementKind.Proposition => (Complement)new Said(said),
            Clause { Value: Declarative { Propositional.Value: Proposition wanted } } => (Complement)new Wanted(wanted.StateOfAffairs),
            Clause { Value: Declarative } => throw new ClauseFormatException("A clause starting with to can't take an epistemic modal: what's wanted isn't judged so or not.", number),
            _ => throw new ClauseFormatException("A clause in object: is one clause.", number),
        };
    }
}
