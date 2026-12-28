namespace LanguageGenerator;

/*
  a verb's glosses: its tense, its mood, the passive and its modal, if it has one, and the
  operators over its event, negation, a situational modal, a viewpoint, a recurrence and a
  relative tense, innermost first, as glosses put a morpheme outside what it scopes over:
  swim.ABIL.NEG is 'can't swim', sing.NEG.OBLIG 'must not sing' and swim.ABIL.OBLIG 'must be
  able to swim'. Its modal and aspect are the first written, if any, for what refuses one
 */
//a negation after an epistemic modal denies the judgment, as leave.PRF.DUB.NEG is 'can't have left'
//a causative's CAUS is its first gloss, and its INDIR right after, so everything else is over the causing
internal record VerbFeatures(Tense? Tense, Grammeme? Aspect, bool Imperative, bool Question, bool Passive, Causation? Causative, Modality? Modality, EpistemicModality? Epistemic, IReadOnlyList<Grammeme> Operators, bool Denied)
{
    public bool Negated => Operators.Contains(Polarity.Negative) || Denied;
}

//a verb's glosses, checked against each other and sorted into what each says of its clause
internal static class VerbParser
{
    //whether a gloss is an aspect: a viewpoint, a recurrence or a relative tense
    public static bool IsAspect(Grammeme gloss) => gloss is Viewpoint or Recurrence or RelativeTense;

    /*
      a viewpoint over what's written before it, which sees an event or a modal: over joined events,
      it goes on each. One over another viewpoint, a recurrence, a relative tense or a negation is
      refused, since those are above it or contradict it
     */
    public static StateOfAffairs Seen(Viewpoint viewpoint, StateOfAffairs layers, int number) => layers switch
    {
        Event happening => new Viewed(viewpoint, happening),
        Modalized modalized => new Viewed(viewpoint, modalized),
        Coordinated<StateOfAffairs> joined => joined with { First = Seen(viewpoint, joined.First, number), Second = Seen(viewpoint, joined.Second, number) },
        Viewed viewed => throw new ClauseFormatException($"{viewpoint.Gloss} can't go over {viewed.Viewpoint.Gloss}: what's seen is seen one way, as {Viewpoint.Perfective.Gloss}, {Viewpoint.Imperfective.Gloss}, {Viewpoint.Aorist.Gloss} or {Viewpoint.Progressive.Gloss}.", number),
        Repeated repeated => throw new ClauseFormatException($"{viewpoint.Gloss} goes before {repeated.Recurrence.Gloss}, which says how often what's seen recurs, as sing.PROG.HAB is 'used to be singing'.", number),
        Related related => throw new ClauseFormatException($"{viewpoint.Gloss} goes before {related.RelativeTense.Gloss}, which is over what's seen, as live.IPFV.PRF is 'has lived'.", number),
        Negated => throw new ClauseFormatException($"{viewpoint.Gloss} goes before {Polarity.Negative.Gloss}, which denies what's seen, as sing.PFV.NEG is 'didn't sing it through'.", number),
    };

    public static VerbFeatures ParseVerbFeatures(string verb, IReadOnlyList<Grammeme> glosses, bool told, int number)
    {
        if (glosses.FirstOrDefault(g => g is not (Tense or Viewpoint or Recurrence or RelativeTense or Polarity or Modality or Directness) && g != Mood.Imperative && g != Mood.Interrogative && g != Voice.Passive && g != Voice.Causative) is { } unsupported)
        {
            throw Unsupported(verb, unsupported, number);
        }
        //any number of negations, situational modals and aspects stack, in the order they're written, but a verb has one of anything else, and a passive can be of a causative
        if (glosses.Where(g => g is not (Polarity or SituationalModality or Voice) && !IsAspect(g)).GroupBy(g => g.GetType()).FirstOrDefault(g => g.Count() > 1) is { } repeated)
        {
            throw new ClauseFormatException($"'{verb}' has more than one {(repeated.Key == typeof(EpistemicModality) ? "epistemic modal" : repeated.Key.Name.ToLowerInvariant())}.", number);
        }
        if (glosses.Count(g => g == Voice.Passive) > 1)
        {
            throw new ClauseFormatException($"'{verb}' has more than one {Voice.Passive.Gloss}.", number);
        }
        CheckCausative(verb, glosses, number);
        //an epistemic modal judges what's possible or necessary, as leave.OBLIG.DUB is 'he may have to leave', so a situational one goes before it
        var epistemic = glosses.OfType<EpistemicModality>().SingleOrDefault();
        var order = glosses.ToList();
        var judged = epistemic is null ? order.Count : order.IndexOf(epistemic);
        if (order.Skip(judged).OfType<SituationalModality>().FirstOrDefault() is { } situational)
        {
            throw new ClauseFormatException($"{situational.Gloss} goes before {epistemic!.Gloss}, which judges what's possible or necessary, as leave.{situational.Gloss}.{epistemic.Gloss} is 'he may have to leave'.", number);
        }
        //a negation after an epistemic modal denies the judgment, and one before it is an operator over the event
        var denials = order.Skip(judged).Count(g => g == Polarity.Negative);
        if (denials > 1)
        {
            throw new ClauseFormatException($"A judgment is denied once yet: write one {Polarity.Negative.Gloss} after {epistemic!.Gloss}.", number);
        }
        return new VerbFeatures(
            glosses.OfType<Tense>().SingleOrDefault(),
            glosses.FirstOrDefault(IsAspect),
            told || glosses.Contains(Mood.Imperative),
            glosses.Contains(Mood.Interrogative),
            glosses.Contains(Voice.Passive),
            glosses.Contains(Voice.Causative) ? (glosses.Contains(Directness.Indirect) ? Causation.Indirect : Causation.Direct) : null,
            glosses.OfType<Modality>().FirstOrDefault(),
            epistemic,
            [.. order.Where((g, i) => g == Polarity.Negative && i < judged || g is SituationalModality || IsAspect(g))],
            denials == 1);
    }

    /*
      CAUS makes a verb of its own, so it goes right after its verb, with everything else over the
      causing, and INDIR, saying it's brought about through what the causee does, right after it. A
      causing of a causing, or of a passive, can't be written with CAUS yet
     */
    private static void CheckCausative(string verb, IReadOnlyList<Grammeme> glosses, int number)
    {
        var at = glosses.ToList().IndexOf(Voice.Causative);
        if (glosses.Count(g => g == Voice.Causative) > 1)
        {
            throw new ClauseFormatException($"'{verb}' has more than one {Voice.Causative.Gloss}: a causing of a causing, as Turkish öl-dür-t 'have killed', can't be written yet.", number);
        }
        if (at > 0 && glosses.Take(at).Contains(Voice.Passive))
        {
            throw new ClauseFormatException($"A causing of a passive, as in 'had the fish eaten', can't be written with {Voice.Causative.Gloss} yet: write it with make, as in make  subject:3SG.M  object:[{verb}.{Voice.Passive.Gloss}  subject:fish.DEF].", number);
        }
        if (at > 0)
        {
            throw new ClauseFormatException($"{Voice.Causative.Gloss} makes a verb of its own, so it goes right after its verb, before everything over the causing, as in {verb}.{Voice.Causative.Gloss}.{glosses[0].Gloss}.", number);
        }
        var indirect = glosses.ToList().IndexOf(Directness.Indirect);
        if (indirect >= 0 && (at < 0 || indirect != at + 1))
        {
            throw new ClauseFormatException($"{Directness.Indirect.Gloss} says a causing is brought about through what the causee does, so it goes right after {Voice.Causative.Gloss}, as in {verb}.{Voice.Causative.Gloss}.{Directness.Indirect.Gloss}.", number);
        }
    }

    private static ClauseFormatException Unsupported(string verb, Grammeme feature, int number) => feature switch
    {
        Voice v when v == Voice.Middle => new($"{v.Gloss} is a language's to say: write a change with no cause given as the plain verb, as in {verb}  subject:key.DEF, and the caused one with {Voice.Causative.Gloss}, as in {verb}.{Voice.Causative.Gloss}  subject:3SG.F  causee:key.DEF.", number),
        Mood m when m == Mood.Prohibitive => new($"Write a command not to do something as {verb}.IMP.NEG, not {verb}.{m.Gloss}.", number),
        Person or Number => new($"'{verb}' can't take {feature.Gloss}: a verb agrees with its subject.", number),
        Phase p => new($"Write {verb}.{p.Gloss} as {(p == Phase.Inceptive ? "begin" : "stop")} object:[to  {verb}], which a language with {(p == Phase.Inceptive ? "an" : "a")} {p.Name.ToLowerInvariant()} says with {p.Gloss} on its verb.", number),
        _ => new($"'{verb}' can't take {feature.Gloss} ({feature.Name}) yet: verbs have only tense, aspect, polarity, the imperative, Q for a question, the passive, CAUS for a causing and the modals {string.Join(", ", TokenParser.Glosses.Values.OfType<Modality>().Select(m => m.Gloss))}.", number),
    };
}
