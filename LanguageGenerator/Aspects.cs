namespace LanguageGenerator;

/// <summary>
/// How a language marks an aspect, as a spec names it: not at all, by an affix or a word of its
/// own, or by an auxiliary verb, named for the verb it is, which takes the clause's tense and
/// agreement with the verb bare beside it.
/// </summary>
public enum AspectKind
{
    None,
    Affix,
    Particle,
    /// <summary>'Have', as English 'has gone' and Spanish ha ido have it.</summary>
    Have,
    /// <summary>
    /// 'Be': the copula for a perfect, as French est venu has it, or for a habitual, as Hindi jātā
    /// hai 'goes, habitually' has it, and for a progressive the copula that says where, as Spanish
    /// estar is in está esperando.
    /// </summary>
    Be,
    /// <summary>'Finish', after the verb, as Yoruba and many languages of Southeast Asia have it.</summary>
    Finish,
    /// <summary>'Sit', as Dutch zit te wachten 'sits waiting' is 'is waiting'.</summary>
    Sit,
}

/// <summary>The verb an aspect's auxiliary is, as AspectKind describes each.</summary>
public enum AspectVerb
{
    Have,
    Be,
    Finish,
    Sit,
}

/// <summary>
/// How a language marks an aspect: an affix next to the verb's root, outside only a passive, glossed
/// as the aspect, a word of its own beside the verb, as Mandarin zài is, or an auxiliary.
/// </summary>
public union AspectMarking(Bound, Free, AspectMarking.Auxiliary)
{
    /// <summary>
    /// An aspect as an auxiliary verb, which takes the clause's tense, agreement and negation, with the
    /// clause's verb bare beside it, as modal verbs do.
    /// </summary>
    public record Auxiliary(AspectVerb Verb, bool BeforeVerb)
    {
        /// <summary>The auxiliary for this verb, on the side of the verb the language puts its words, but for 'finish'.</summary>
        //a completive 'finish' follows its verb in VO and OV languages alike, as Thai kin lɛ́ɛw 'eat
        //finish' and Japanese tabe-te shimau 'eat-CONV finish' do
        public static Auxiliary Of(AspectVerb verb, bool beforeVerb) => new(verb, verb != AspectVerb.Finish && beforeVerb);
    }
}

/// <summary>
/// An aspect a language can mark beside the verb's inflection, or say by it: a viewpoint, how often
/// a state of affairs recurs, or a relative tense.
/// </summary>
public union Aspectual(Viewpoint, Recurrence, RelativeTense);

/// <summary>
/// How a language marks the perfect, as in 'nobody has repaired it', the progressive, as in 'a
/// woman is waiting', and the habitual, as in 'she used to walk there', and whether it marks
/// beginning or ceasing to do something on the verb, as an inceptive or a cessative. A language
/// that marks none says a perfect as a perfective past, a progressive or habitual as an
/// imperfective, as Russian does, and beginning and ceasing with verbs of their own, as English
/// does.
/// </summary>
//each is null where the language doesn't mark it
public record Aspects(AspectMarking? Perfect, AspectMarking? Progressive, AspectMarking? Habitual, AspectMarking? Inceptive, AspectMarking? Cessative)
{
    /// <summary>Each aspect's and phase's marking, in the order of the settings for them.</summary>
    public IReadOnlyList<AspectMarking?> All => [Perfect, Progressive, Habitual, Inceptive, Cessative];

    /// <summary>
    /// The tense and viewpoint a verb inflects for, from the aspects said on it, innermost first. The
    /// viewpoint decides, the outermost where there's more than one, and the habitual and the perfect
    /// decide only their markers; a progressive is an imperfective. With no viewpoint, it's the
    /// default of the innermost habitual or perfect: the imperfective for a habitual, as WALS 65A
    /// finds imperfectives covering habituals, and the perfective for a perfect, its completed
    /// reading; with neither, the imperfective. A perfect the language doesn't mark is said in the
    /// past where it's present over a perfective, as 'nobody has repaired it' is 'nobody repaired
    /// it', and goes unsaid over an imperfective, as Russian says 'he has been singing for an hour'
    /// in the present imperfective.
    /// </summary>
    public (Tense Tense, Viewpoint Viewpoint) Inflection(Tense tense, IReadOnlyList<Aspectual> aspects)
    {
        var seen = aspects.Select(a => a.Value).OfType<Viewpoint>().LastOrDefault();
        var viewpoint = seen is not null ? Inflected(seen) : Default(aspects.Where(a => a.Value is Recurrence or RelativeTense).Select(a => (Aspectual?)a).FirstOrDefault());
        var perfective = viewpoint == Viewpoint.Perfective || viewpoint == Viewpoint.Aorist;
        var unmarkedPerfect = aspects.Any(a => a.Value is RelativeTense && MarkingOf(a) is null);
        return (perfective && unmarkedPerfect && tense == Tense.Present ? Tense.Past : tense, viewpoint);
    }

    //the viewpoint a verb inflects for, which for the progressive is the imperfective it's a kind of
    private static Viewpoint Inflected(Viewpoint viewpoint) =>
        viewpoint == Viewpoint.Progressive ? Viewpoint.Imperfective
        : viewpoint == Viewpoint.Perfective || viewpoint == Viewpoint.Imperfective || viewpoint == Viewpoint.Aorist ? viewpoint
        : throw new ArgumentOutOfRangeException(nameof(viewpoint), viewpoint, null);

    //the viewpoint a habitual or perfect gives what it's over where nothing in it says one, or the imperfective with neither
    private static Viewpoint Default(Aspectual? over) => over?.Value switch
    {
        null => Viewpoint.Imperfective,
        Recurrence r when r == Recurrence.Habitual => Viewpoint.Imperfective,
        RelativeTense t when t == RelativeTense.Perfect => Viewpoint.Perfective,
        _ => throw new ArgumentOutOfRangeException(nameof(over), over, null),
    };

    /// <summary>
    /// The marker of an aspect beside the verb's inflection, or null where the language has none for
    /// it or it's the inflection itself, as the perfective and imperfective are.
    /// </summary>
    public AspectMarking? MarkingOf(Aspectual aspect) => aspect switch
    {
        Viewpoint v => v == Viewpoint.Progressive ? Progressive
            : v == Viewpoint.Perfective || v == Viewpoint.Imperfective || v == Viewpoint.Aorist ? null
            : throw new ArgumentOutOfRangeException(nameof(aspect), v, null),
        Recurrence r => r == Recurrence.Habitual ? Habitual : throw new ArgumentOutOfRangeException(nameof(aspect), r, null),
        RelativeTense t => t == RelativeTense.Perfect ? Perfect : throw new ArgumentOutOfRangeException(nameof(aspect), t, null),
    };

    /// <summary>The marking of beginning or ceasing on the verb, or null where the language says it with a verb.</summary>
    public AspectMarking? MarkingOf(Phase phase) =>
        phase == Phase.Inceptive ? Inceptive
        : phase == Phase.Cessative ? Cessative
        : throw new ArgumentOutOfRangeException(nameof(phase), phase, null);

    /// <summary>The phase a verb says, begin the inceptive and stop the cessative, or null for any other verb.</summary>
    public static Phase? PhaseOf(string verb) => verb switch
    {
        "begin" => Phase.Inceptive,
        "stop" => Phase.Cessative,
        _ => null,
    };
}
