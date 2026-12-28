namespace LanguageGenerator;

//a verb, and the markers next to its root: those it's derived with, its passive and its affix for respect, if any
internal record Respectful(Lexeme Verb, IReadOnlyList<VerbLayer> Layers);

/*
  the verb of a clause as words: which verb says it, the markers and auxiliaries stacked on it in
  their scope order, and what's outermost inflected
 */
internal static class VerbRealization
{
    //a verb inflected as a singular noun in a case, as a nominalized verb is, with its zero markers
    //unglossed, as an agreeing adjective's are
    private static IReadOnlyList<Word> AsNoun(Speech speech, Lexeme verb, Case @case)
    {
        var nouns = speech.Language.Paradigms.Nouns;
        var words = nouns.Inflect(verb with { PartOfSpeech = PartOfSpeech.Noun }, nouns.ClassOf(verb.Stem, null), GrammemeFallback.Features(nouns, [Number.Singular, @case])).ToList();
        var main = words.FindIndex(w => w.Root is not null);
        words[main] = words[main] with { Covert = null };
        return words;
    }

    /*
      the verb takes the language's imperative for 'you', and for anyone else its hortative or
      jussive, as its subject's person is, where these are like the imperative. Where the language
      has none for this number, or doesn't use them to forbid, it's the ordinary present, as Latin
      forbids with nē and the subjunctive; a hortative particle goes beside the ordinary present,
      outside any negation, as in 'let's not go'. Only the prohibitive negator says 'don't', if
      there is one, as Latin nē goes with the jussive too
     */
    public static VerbComplex Commanded(Speech speech, Respectful verb, Argument subject, bool negative)
    {
        var commands = speech.Language.Commands;
        var (person, number) = Agreement.AgreementOf(speech, subject);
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
    public static VerbComplex Complex(Speech speech, Respectful verb, Tense tense, ValueList<Operator> operators, Argument subject)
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
    public static IEnumerable<VerbLayer> RegisterLayers(Speech speech) =>
        speech.Register is { Value: Bound bound } ? [new VerbMarker(bound, Reach.Edge)] : [];

    /*
      the affix for an honored subject, next to the root, outside only the passive, as Korean
      ga-si-eoss-da 'went' has -si- inside the past -eoss-. It's agreement, so it goes in any clause
      whose subject is honored, not only the line's own, as Korean o-si-n bun 'the person who came'
      has it in a relative clause. A shared subject's honor isn't known where it's left out
     */
    public static IEnumerable<VerbLayer> HonorLayers(Speech speech, Argument subject) =>
        speech.Language.Politeness.Honoring.Verb.Value is Bound bound && Agreement.Honored(speech, subject) ? [new VerbMarker(bound, Reach.Root)] : [];

    /*
      the verb a clause says, with the markers it's derived with innermost, then its passive, as
      Turkish öl-dür-ül-dü 'die-CAUS-PASS-PST' has it after Baker's Mirror Principle, then its
      affix for respect
     */
    public static Respectful Said(Speech speech, Spine spine, string meaning, Event @event, Passive? passive)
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
        if (plain || Agreement.Honored(speech, subject))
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
        return targets.Any(t => Agreement.Honored(speech, t));
    }

    //whether a humble word goes on this subject's act for the hearer's sake: the speaker's own, 'I' or an exclusive 'we', said to a hearer they defer to
    public static bool DefersBefore(Speech speech, Argument subject) =>
        speech.Language.Politeness.Humbling.Reach == HumbleReach.TargetOrHearer
        && subject.Value is Pronoun { Value: FirstPerson first } && first.Clusivity != Clusivity.Inclusive
        && speech.Language.Politeness.DefersTo(speech.Hearer);

    //a verb's layers, in scope order, and the aspects said on its outermost verb, which each auxiliary starts again
    public static (IReadOnlyList<VerbLayer> Layers, IReadOnlyList<Aspectual> Outermost) Layers(Speech speech, ValueList<Operator> operators, IReadOnlyList<VerbLayer> own)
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
    public static IEnumerable<VerbLayer> NegationLayers(Negation negation, bool negative) =>
        negative ? negation.Markers.Select(m => (VerbLayer)new VerbMarker(m, Reach.Edge)) : [];

    /*
      a verb's words. Where it has an auxiliary, the outermost one takes its inflection and the
      markers outside it, beside everything inside it said bare, so a modal verb goes outside an
      aspect's auxiliary and the verb they share, as Thai tɔ̂ŋ kin sèt 'must eat finish' has it.
      Otherwise it's the verb inflected, with the markers that reach its root put there from the
      outermost in, so each goes nearer the root than the one before, and those that reach the edge
      from the innermost out, so each goes outside the one before
     */
    public static IReadOnlyList<Word> Linearized(Speech speech, VerbComplex complex)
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
        var (person, number) = Agreement.AgreementOf(speech, subject);
        var paradigm = speech.Language.Paradigms.Verbs;
        var words = paradigm.Inflect(verb, speech.Language.ConjugationOf(verb), GrammemeFallback.Features(paradigm, [tense, aspect, person, number])).ToList();
        var genders = speech.Language.Genders;
        var gender = genders.VerbsAgree ? Agreement.GenderOf(speech, subject) : null;
        if (gender is not null)
        {
            var main = words.FindIndex(w => w.Root is not null);
            words[main] = genders.Agree(words[main], gender, nextToRoot: false);
        }
        return words;
    }
}
