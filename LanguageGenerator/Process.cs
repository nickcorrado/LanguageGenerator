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
public record Ablaut(IReadOnlyDictionary<Vowel, Vowel> Vowels, IReadOnlyList<Grammeme> Grammemes);

/// <summary>
/// A change to the first consonant of a stem that says a cell's features, as Fula pullo 'Fula
/// person' has fulɓe in the plural: the stem's first sound becomes the one this maps it to, and a
/// sound it doesn't map stays, as Welsh words starting with n never mutate.
/// </summary>
public record Mutation(IReadOnlyDictionary<Consonant, Consonant> Consonants, IReadOnlyList<Grammeme> Grammemes);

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
