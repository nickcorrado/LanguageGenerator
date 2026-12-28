namespace LanguageGenerator;

//what a language says for a value it doesn't distinguish
internal static class GrammemeFallback
{
    /*
      each category the paradigm inflects for takes whichever wanted value it distinguishes. A value
      the language doesn't have falls back on the nearest one it does, and failing that on the
      category's first value
     */
    public static List<Grammeme> Features(Paradigm paradigm, IReadOnlyList<Grammeme> wanted) =>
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
}
