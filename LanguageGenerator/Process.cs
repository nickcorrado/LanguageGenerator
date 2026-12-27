namespace LanguageGenerator;

/// <summary>
/// How much of a stem a reduplication copies: a syllable's worth, as Tagalog su-sulat 'will write'
/// does, or all of it, as Indonesian rumah-rumah 'houses' does.
/// </summary>
public enum ReduplicationExtent
{
    Partial,
    Full,
}

/// <summary>
/// Which reduplication a language has, as WALS 27A counts it: none that's productive, only full
/// reduplication, or partial as well, since a language with partial reduplication has full too, as
/// Moravcsik finds.
/// </summary>
public enum ProductiveReduplication
{
    None,
    FullOnly,
    FullAndPartial,
}

/// <summary>What says a plural besides its marker, if anything: a copy of the stem, or a change to one of its sounds.</summary>
public enum ProcessKind
{
    None,
    Reduplication,
    Ablaut,
    Mutation,
}

/// <summary>
/// What nouns do to the stem in the plural besides marking it, and whether that takes the marker's
/// place where the plural has a slot of its own: a copy always does, as Indonesian rumah-rumah
/// 'houses' has nothing but the copy, a mutation never does, and an ablaut may, as German Gäst-e
/// keeps its suffix.
/// </summary>
public record PluralProcess(ProcessKind Kind, bool ReplacesMarker)
{
    /// <summary>The plural said this way, with its marker kept wherever it can be.</summary>
    public static PluralProcess Keeping(ProcessKind kind) => new(kind, ReplacesMarker: kind == ProcessKind.Reduplication);

    /// <summary>The values said in place of a marker.</summary>
    public IReadOnlyList<Grammeme> Replaced => ReplacesMarker ? [Number.Plural] : [];

    /// <summary>What a paradigm's plural does.</summary>
    //the first declension's: a later one's ablaut, as English strong verbs have theirs, is its class's own
    public static PluralProcess Of(Paradigm nouns)
    {
        var plurals = nouns.Slots.SelectMany(s => s.Exponents).Where(e => e.Class == InflectionClass.First && e.Values.Contains(Number.Plural)).ToList();
        return plurals.SelectMany(e => e.Processes).ToList() switch
        {
            [] => new(ProcessKind.None, false),
            [var process, ..] => process switch
            {
                Reduplication => new(ProcessKind.Reduplication, true),
                Ablaut => new(ProcessKind.Ablaut, plurals.All(e => e.Exponent.Form.Count == 0)),
                Mutation => new(ProcessKind.Mutation, false),
            },
        };
    }
}

/// <summary>
/// What verbs do to the stem in place of a marker: the values they say by an ablaut, as Hebrew says
/// its tenses, and whether they say the imperfective by a copy of the stem, as Tagalog does.
/// </summary>
public record VerbProcesses(ValueList<Grammeme> Ablauted, bool ReduplicatesImperfective)
{
    /// <summary>The values said in place of a marker.</summary>
    public IReadOnlyList<Grammeme> Replaced => ReduplicatesImperfective ? [.. Ablauted, Viewpoint.Imperfective] : Ablauted;

    /// <summary>What a paradigm's verbs do.</summary>
    //the first conjugation's, as a noun's plural is the first declension's
    public static VerbProcesses Of(Paradigm verbs)
    {
        var processes = verbs.Slots.SelectMany(s => s.Exponents).Where(e => e.Class == InflectionClass.First).SelectMany(e => e.Processes).ToList();
        return new([.. processes.Where(p => p.Value is Ablaut).SelectMany(p => p.Grammemes).Distinct()],
            processes.Any(p => p.Value is Reduplication && p.Grammemes.Contains(Viewpoint.Imperfective)));
    }
}

/// <summary>
/// A cell said by copying part of the stem or all of it, before or after it, as Tagalog su-sulat
/// 'will write' copies the first consonant and vowel of sulat.
/// </summary>
public record Reduplication(Side Side, ReduplicationExtent Extent, IReadOnlyList<Grammeme> Grammemes)
{
    /*
      a partial copy before the stem is its first consonant, if it starts with one, and its first
      vowel, as Tagalog ta-trabaho 'will work' copies one consonant of a cluster; after it, the last
      vowel with the consonant before it and any after it, the stem's last syllable. Copied from the
      underlying stem, before any sound change, as any morpheme's form is
     */
    public Reduplicant Of(Stem stem)
    {
        var sounds = stem.Morphemes.SelectMany(m => m.Form).ToList();
        IReadOnlyList<Phoneme> copied = (Extent, Side) switch
        {
            (ReduplicationExtent.Full, _) => sounds,
            (ReduplicationExtent.Partial, Side.Before) => [.. sounds.Take(1).OfType<Consonant>(), sounds.First(s => s is Vowel)],
            (ReduplicationExtent.Partial, Side.After) => sounds[LastSyllable(sounds)..],
            _ => throw new InvalidOperationException($"No reduplication copies {Extent} {Side}."),
        };
        return new Reduplicant(new ValueList<Phoneme>(copied), Grammemes, Side);
    }

    //where the last syllable starts: at the consonant before the last vowel, if there is one
    private static int LastSyllable(List<Phoneme> sounds)
    {
        var last = sounds.FindLastIndex(s => s is Vowel);
        return last > 0 && sounds[last - 1] is Consonant ? last - 1 : last;
    }
}

/// <summary>
/// A change to the vowel of a stem's root that says a cell's features, as English sing has sang:
/// the root's last vowel becomes the one this maps it to, and any vowel it doesn't map stays.
/// </summary>
/*
  each cell puts a vowel of its own in the root, as sing, ring and drink all take a in the past
  and Hebrew's templates put their own vowels in, and a root that already has that vowel takes
  another, so the change always shows. A long vowel stays long where the language has the long one
 */
public record Ablaut(IReadOnlyDictionary<Vowel, Vowel> Vowels, IReadOnlyList<Grammeme> Grammemes)
{
    /// <summary>The vowels an ablaut can put in a root: the short ones that aren't diphthongs.</summary>
    public static IReadOnlyList<Vowel> Targets(IEnumerable<Vowel> vowels) => [.. vowels.Where(v => !v.Long && !v.IsDiphthong)];

    /// <summary>
    /// Whether a language with these vowels can say this many values by ablaut: each needs a vowel of
    /// its own, and they need another for a root that already has one's.
    /// </summary>
    public static bool Possible(IEnumerable<Vowel> vowels, int values) => Targets(vowels).Count > values;
}

/// <summary>
/// A change to the first consonant of a stem that says a cell's features, as Fula pullo 'Fula
/// person' has fulɓe in the plural: the stem's first sound becomes the one this maps it to, and a
/// sound it doesn't map stays, as Welsh words starting with n never mutate.
/// </summary>
public record Mutation(IReadOnlyDictionary<Consonant, Consonant> Consonants, IReadOnlyList<Grammeme> Grammemes)
{
    /*
      what a mutation can do to any consonant with a counterpart: voicing, as Welsh's soft mutation
      makes p, t and k b, d and g; spirantization, as Fula's plural makes p f; nasalization, as
      Welsh's nasal mutation makes p m; or hardening, as Fula's singular makes f p
     */
    private static readonly IReadOnlyList<IReadOnlyDictionary<Consonant, Consonant>> Kinds =
    [
        .. new Func<Consonant, Consonant?>[]
        {
            c => c.IsObstruent && !c.Voiced ? c.With(voiced: true) : null,
            c => c.Manner == ConsonantManner.Plosive ? c.With(manner: ConsonantManner.Fricative) : null,
            c => c.Manner == ConsonantManner.Plosive ? c.With(manner: ConsonantManner.Nasal, voiced: true) : null,
            c => c.Manner == ConsonantManner.Fricative ? c.With(manner: ConsonantManner.Plosive) : null,
        }.Select(kind => Consonant.All.Select(c => (From: c, To: kind(c))).Where(m => m.To is not null).ToDictionary(m => m.From, m => m.To!)),
    ];

    /// <summary>
    /// What each mutation a language with these consonants can have does to them: it changes those
    /// the language has a counterpart for, of which there have to be two or more.
    /// </summary>
    public static IReadOnlyList<IReadOnlyDictionary<Consonant, Consonant>> Among(IReadOnlyCollection<Consonant> consonants) =>
    [
        .. Kinds.Select(kind => consonants.Where(c => kind.TryGetValue(c, out var to) && consonants.Contains(to)).ToDictionary(c => c, c => kind[c]))
            .Where(changes => changes.Count >= 2),
    ];
}

/// <summary>
/// What a paradigm's cell does to the stem besides putting its marker on it: copies some of it, or
/// changes one of its sounds.
/// </summary>
public union Process(Reduplication, Ablaut, Mutation)
{
    public IReadOnlyList<Grammeme> Grammemes => this switch
    {
        Reduplication r => r.Grammemes,
        Ablaut a => a.Grammemes,
        Mutation m => m.Grammemes,
    };
}

/// <summary>
/// A change to a word's stem that says some of its features, which Phonology makes before any sound
/// change, so the sound changes apply to it as to any form.
/// </summary>
public union StemChange(Ablaut, Mutation)
{
    public IReadOnlyList<Grammeme> Grammemes => this switch
    {
        Ablaut a => a.Grammemes,
        Mutation m => m.Grammemes,
    };
}
