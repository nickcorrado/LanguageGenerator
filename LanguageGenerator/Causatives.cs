namespace LanguageGenerator;

/// <summary>How a language says a causing compactly where nothing else decides it: with an affix on the verb, glossed CAUS, or not at all, so it says it with 'make'.</summary>
public enum CausativeMarking
{
    Affix,
    Periphrastic,
}

/// <summary>
/// Which side of a pair like 'the key turns' and 'she turns the key' a language marks, as
/// Haspelmath sorts them: the caused one, with a causative, as Turkish öl-dür 'die-CAUS' is; the
/// uncaused one, with an anticausative, as Russian dver' otkryla-s' 'the door opened-MID' is; both,
/// each with a marker, as Japanese ag-ar-u 'rise' and ag-e-ru 'raise' are; neither, a labile verb,
/// as English break is; or each with a root of its own, as die and kill are.
/// </summary>
//a language with both markers says a pair marked on both sides with its middle and its causative,
//since it has no markers of its own for those
public enum AlternationForm
{
    Causative,
    Anticausative,
    Equipollent,
    Labile,
    Suppletive,
}

/// <summary>
/// Which side of its pairs a language marks most, as Nichols, Peterson and Barnes find languages
/// lean: the caused one, as Turkish and Indonesian do; the uncaused one, as Russian and the Romance
/// languages do; neither, as English mostly doesn't; or no side much more than another.
/// </summary>
public enum AlternationLean
{
    Causative,
    Anticausative,
    Labile,
    Mixed,
}

/// <summary>
/// How a language says causing: its causative affix, if it has one, its middle, the marker it puts
/// on a change with no cause given, if it has one, which side of its pairs it leans toward marking,
/// and each pair's form, drawn for each meaning from <see cref="Seed"/>, so a verb doesn't depend on
/// which others were asked about first, as a root doesn't. A causing it can't say compactly it says
/// with 'make'.
/// </summary>
public record Causatives(Bound? Causative, Bound? Middle, AlternationLean Lean, int Seed)
{
    /*
      guesses after Haspelmath's scale: what happens most on its own, as 'boil' does, is likeliest
      caused with a causative, and what's mostly done, as 'break' is, likeliest made uncaused with an
      anticausative, with both marked about as often across the scale and roots of their own rare
     */
    private static readonly IReadOnlyDictionary<Spontaneity, (AlternationForm Form, int Weight)[]> FormWeights = new Dictionary<Spontaneity, (AlternationForm, int)[]>
    {
        [Spontaneity.High] = [(AlternationForm.Causative, 45), (AlternationForm.Anticausative, 10), (AlternationForm.Equipollent, 15), (AlternationForm.Labile, 20), (AlternationForm.Suppletive, 10)],
        [Spontaneity.Mid] = [(AlternationForm.Causative, 25), (AlternationForm.Anticausative, 25), (AlternationForm.Equipollent, 20), (AlternationForm.Labile, 25), (AlternationForm.Suppletive, 5)],
        [Spontaneity.Low] = [(AlternationForm.Causative, 10), (AlternationForm.Anticausative, 45), (AlternationForm.Equipollent, 15), (AlternationForm.Labile, 25), (AlternationForm.Suppletive, 5)],
    };

    //how much more likely a language makes the form it leans toward, a guess
    private const int LeanWeight = 4;

    /// <summary>The form a verb whose caused and uncaused senses pair takes, or null for one that doesn't pair.</summary>
    public AlternationForm? FormOf(string verb, VerbClass? meaning)
    {
        if (meaning is not { Spontaneity: { } spontaneity })
        {
            return null;
        }
        (AlternationForm Value, int Weight)[] weights = [.. FormWeights[spontaneity].Select(w => (w.Form, Has(w.Form) ? w.Weight * (Leans(w.Form) ? LeanWeight : 1) : 0))];
        return Sampling.Categorical(Sampling.For(Seed, verb), weights);
    }

    //whether the language has the markers a form needs
    public bool Has(AlternationForm form) => form switch
    {
        AlternationForm.Causative => Causative is not null,
        AlternationForm.Anticausative => Middle is not null,
        AlternationForm.Equipollent => Causative is not null && Middle is not null,
        AlternationForm.Labile or AlternationForm.Suppletive => true,
        _ => throw new ArgumentOutOfRangeException(nameof(form), form, null),
    };

    private bool Leans(AlternationForm form) => Lean switch
    {
        AlternationLean.Causative => form == AlternationForm.Causative,
        AlternationLean.Anticausative => form == AlternationForm.Anticausative,
        AlternationLean.Labile => form == AlternationForm.Labile,
        AlternationLean.Mixed => false,
        _ => throw new ArgumentOutOfRangeException(nameof(Lean), Lean, null),
    };

    /// <summary>Whether the language has what it leans toward: the marker of the side it leans toward marking.</summary>
    public static bool CanLean(AlternationLean lean, Bound? causative, Bound? middle) => lean switch
    {
        AlternationLean.Causative => causative is not null,
        AlternationLean.Anticausative => middle is not null,
        AlternationLean.Labile or AlternationLean.Mixed => true,
        _ => throw new ArgumentOutOfRangeException(nameof(lean), lean, null),
    };
}
