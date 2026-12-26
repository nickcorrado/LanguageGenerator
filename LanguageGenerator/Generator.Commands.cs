namespace LanguageGenerator;

//commands
public static partial class Generator
{
    // https://wals.info/feature/70A
    private static readonly (ImperativeKind Value, int Languages)[] ImperativeCounts =
    [
        (ImperativeKind.SingularAndPlural, 292),
        (ImperativeKind.SingularOnly, 43),
        (ImperativeKind.PluralOnly, 2),
        (ImperativeKind.OneForBoth, 89),
        (ImperativeKind.None, 122),
    ];

    /*
       https://wals.info/feature/71A: whether a prohibitive uses the imperative's verb form, and whether
      its negator is one that declaratives don't use. Where it doesn't use the imperative, Spanish and
      others use a subjunctive; with no such form here, it's the ordinary second person present
     */
    private static readonly ((bool UsesImperative, bool OwnNegator) Value, int Languages)[] ProhibitiveCounts =
    [
        ((true, false), 113),
        ((true, true), 182),
        ((false, false), 55),
        ((false, true), 146),
    ];

    /*
      WALS counts a bare stem as an imperative of its own, and says that many languages use one,
      especially for the singular, but gives no figure, so the half is a guess. A plural is marked,
      like the plural everywhere else here
     */
    public static Commands GenerateCommands(Random rand, MorphologicalProfile morphology, WordOrder wordOrder, Phonology phonology)
    {
        var affix = rand.NextDouble() >= ParticleChance(morphology);
        var side = affix
            ? rand.NextDouble() < PrefixChance(morphology) ? Side.Before : Side.After
            : wordOrder.VerbPhraseDirectionality == HeadDirectionality.Initial ? Side.Before : Side.After;
        var markers = new DistinctForms();

        //every marker is of one kind and goes in one place
        Exponent Marked(params Grammeme[] values)
        {
            var form = markers.Draw(() => MarkerForm(rand, affix, phonology));
            return affix ? new Bound(CoinAffix(rand, phonology, form, values), side) : new Free(new Particle(form, values), side);
        }
        ImperativeMarker Unmarkable(params Grammeme[] values) => rand.NextDouble() < 0.5 ? new ImperativeMarker.BareStem(values) : Marked(values);

        ImperativeForms? forms = Sampling.Categorical(rand, ImperativeCounts) switch
        {
            ImperativeKind.SingularAndPlural => new ImperativeForms.SingularAndPlural(Unmarkable(Mood.Imperative, Number.Singular), Marked(Mood.Imperative, Number.Plural)),
            ImperativeKind.SingularOnly => new ImperativeForms.SingularOnly(Unmarkable(Mood.Imperative, Number.Singular)),
            ImperativeKind.PluralOnly => new ImperativeForms.PluralOnly(Marked(Mood.Imperative, Number.Plural)),
            ImperativeKind.OneForBoth => new ImperativeForms.OneForBoth(Unmarkable(Mood.Imperative)),
            ImperativeKind.None => (ImperativeForms?)null,
            var other => throw new ArgumentOutOfRangeException(nameof(other), other, null),
        };

        var (usesImperative, ownNegator) = Sampling.Categorical(rand, ProhibitiveCounts);
        Imperatives imperatives = forms is { } own ? new Imperatives.Own(own, usesImperative) : new Imperatives.None();
        var prohibitive = ownNegator ? GenerateNegation(rand, morphology, phonology, Mood.Prohibitive) : null;

        Hortatives hortatives = Sampling.Categorical(rand, HortativeImperatives(imperatives) ? HortativeCounts : ParticleHortatives) switch
        {
            HortativeForms.LikeImperative => new Hortatives.Markers(Marked(Mood.Hortative), Marked(Mood.Jussive)),
            HortativeForms.WithParticle => Particles(markers.Draw(() => MarkerForm(rand, false, phonology)),
                wordOrder.VerbPhraseDirectionality == HeadDirectionality.Initial ? Side.Before : Side.After),
            var other => throw new ArgumentOutOfRangeException(nameof(other), other, null),
        };
        return new Commands(imperatives, prohibitive, hortatives);

        static Hortatives.Particles Particles(List<Phoneme> form, Side side) => new(new Particle(form, [Mood.Hortative]), new Particle(form, [Mood.Jussive]), side);
    }

    /*
      WALS 72A: whether a language's hortatives are like its imperative, in its maximal systems (133
      languages) and those with both kinds (21), or not, in its minimal ones (20) and those with
      neither (201). A maximal system has the singular imperative like the plural, so it needs an
      imperative for both numbers, and the 375 languages are spread over all of WALS 70A, where 381 of
      548 have that. Drawn only among those, 154 of 375 is 59%, which these weights give
     */
    private static readonly (HortativeForms Value, int Languages)[] HortativeCounts =
    [
        (HortativeForms.LikeImperative, 154),
        (HortativeForms.WithParticle, 107),
    ];

    //whether the imperatives leave hortatives like them possible: a form for both numbers, one or the same
    public static bool HortativeImperatives(Imperatives imperatives) => imperatives.Singular is not null && imperatives.Plural is not null;

    private static readonly (HortativeForms Value, int Languages)[] ParticleHortatives = [(HortativeForms.WithParticle, 1)];
}
