namespace LanguageGenerator;

/*
  a clause as its verb says it: its event, its tense, where it states something, and the
  operators the layers around it have the verb say, innermost first, as glosses write them. A
  directive has no tense, and its subject is who's told. Once it's recast, a causing has the
  markers its verb is derived with, innermost of all, as a change marked with the middle has,
  and says it's a causing
 */
internal record Spine(Event Event, Tense? Tense, ValueList<Operator> Operators, ValueList<VerbLayer> Derived, bool Caused)
{
    //its aspects, innermost first
    public IReadOnlyList<Aspectual> Aspects => [.. Operators.Select(Recasting.AspectualOf).OfType<Aspectual>()];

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
internal union Operator(Polarity, SituationalModality, Viewpoint, Recurrence, RelativeTense, Phase, Volition, EpistemicModality);

/*
  what a clause's verb says before any of it is words: the layers around its event collected into a
  spine, and the spine recast as the language says it, with a causing, a passive, a reflexive, what
  someone has and a verb of feeling each made the kind of clause the language has for it
 */
internal static class Recasting
{
    //an operator that's an aspect, or null for one that isn't
    public static Aspectual? AspectualOf(Operator @operator) => @operator switch
    {
        Viewpoint viewpoint => viewpoint,
        Recurrence recurrence => recurrence,
        RelativeTense relative => relative,
        Polarity or SituationalModality or Phase or Volition or EpistemicModality => null,
    };

    //a clause negated over everything it says
    public static Spine Denied(Spine spine) => spine with { Operators = [.. spine.Operators, Polarity.Negative] };

    /*
      a clause saying the opposite of what it says, as a conjoined comparison's second clause does:
      without its outermost negation where it's denied, and denied where it's affirmed, as a
      negation over a negation is
     */
    public static Spine Contrary(Spine spine)
    {
        var negations = spine.Operators.Select((o, i) => (o, i)).Where(n => n.o.Value is Polarity).Select(n => n.i).ToList();
        return negations.Count % 2 == 1
            ? spine with { Operators = [.. spine.Operators.Where((_, i) => i != negations[^1])] }
            : Denied(spine);
    }

    //what a state of affairs has its verb say, at this tense, or none for a directive
    public static Spine Collected(StateOfAffairs layers, Tense? tense)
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
    public static Propositional Rebuilt(Propositional propositional, Func<Event, Event> rebuild) =>
        propositional.Rebuilt(p => p with { StateOfAffairs = p.StateOfAffairs.Rebuilt(rebuild) });

    //whether a state of affairs joins events, anywhere in it
    public static bool JoinsEvents(StateOfAffairs layers) => layers.Events.Skip(1).Any();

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
    public static IEnumerable<(StateOfAffairs Conjunct, Conjunction? Before)> Conjuncts(StateOfAffairs layers, Conjunction? before) =>
        JoinedUnder(layers) is var (over, joined)
            ? new[] { (joined.First, before), (joined.Second, joined.Conjunction) }.SelectMany(c => Conjuncts(over.Reverse().Aggregate(c.Item1, Over), c.Item2))
            : [(layers, before)];

    //a clause with each event in it what this makes of it
    public static Clause Rebuilt(Clause clause, Func<Event, Event> rebuild) => clause switch
    {
        Declarative stated => stated with { Propositional = Rebuilt(stated.Propositional, rebuild) },
        Interrogative asked => asked with { Propositional = Rebuilt(asked.Propositional, rebuild) },
        Directive told => told with { StateOfAffairs = told.StateOfAffairs.Rebuilt(rebuild) },
    };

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
    public static Spine Recast(Speech speech, Spine spine) => Unsaid(speech, Reshaped(speech, Reflected(speech, spine)));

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
    public static Determination One(Argument? possessor) => possessor is null ? new Determination.Bare(Number.Singular) : new Determination.Definite(null, Number.Singular);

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
    public static Oblique? Experiencer(Spine spine) =>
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

    //the pronoun that refers back to something already said, as a resumptive one does to its relative
    //clause's noun, regarded as what it refers back to is
    public static Pronoun Pronominal(Speech speech, Argument argument)
    {
        if (argument.Value is Pronoun pronoun)
        {
            return pronoun;
        }
        var (person, number) = Agreement.Unhonored(speech, argument);
        var gender = Agreement.GenderOf(speech, argument);
        return person == Person.First ? new FirstPerson(number, null, gender)
            : person == Person.Second ? new SecondPerson(number, gender)
            : new ThirdPerson(number, gender, RegardOf(argument));
    }

    /*
      how the speaker regards what an argument refers to: a noun phrase's own regard, or a third
      person's, what a gap or a relative word stands for, and what things joined share, if they all
      share one. Anything else is regarded no way in particular, as a clause or a question word is
     */
    private static Regard RegardOf(Argument argument) => argument switch
    {
        NounPhrase phrase => phrase.Regard,
        Pronoun { Value: ThirdPerson third } => third.Regard,
        ReflexivePronoun reflexive => RegardOf(reflexive.Pronoun),
        Argument.Partitive partitive => RegardOf(partitive.Whole.Argument),
        Gap { Head: { } head } => head.Regard,
        RelativeWord word => word.Head.Regard,
        Coordination c when c.Items.Select(RegardOf).Distinct().Count() == 1 => RegardOf(c.Items[0]),
        Pronoun or DemonstrativePronoun or Coordination or QuestionWord or DemonstrativePlace or Complement or Quotation or Gap or Shared or Impersonal
            or Promoted or Itself or EachOther or Unspecified => new Unregarded(),
    };

    //a passive said as the active, with its subject where it was promoted from and its agent as the subject, or 'they' where nobody says who
    private static Spine Active(Spine spine, Done done) => spine with
    {
        Event = spine.Event with
        {
            Predicate = done.Active.Refilled(a => a.Value is Promoted ? spine.Event.Subject : a).AsPredicate,
            Subject = done.Agent.HasValue ? done.Agent.GetValueOrDefault() : (Pronoun)new ThirdPerson(Number.Plural, null, new Unregarded()),
        },
    };
}
