namespace LanguageGenerator;

/// <summary>
/// One of the stems a paradigm's words have, the plain one or another that some cells or
/// derivations are built on, as Latin's perfect stem scrīps- is the stem of scrīps-ī 'I wrote'.
/// It's named by the values whose cells are built on it, or by the derivation built on it where no
/// cell is, as Latin's third stem is named by its perfect participle and its agent noun alike.
/// </summary>
/*
  Aronoff's stems in Morphology by Itself, and Bonami and Boyé's stem space: what picks a stem
  needn't share any features with what else picks it, so a stem is kept by slot, not by features
 */
public record StemSlot(ValueList<Grammeme> Values)
{
    /// <summary>The stem a word has wherever no other slot is named, which every word has.</summary>
    public static StemSlot Plain { get; } = new([]);

    /// <summary>
    /// The stem an adjective's affixed comparative is built on, which only a suppletive comparative
    /// stores, as Bobaljik finds only an affixed comparative ever is.
    /// </summary>
    public static StemSlot Comparative { get; } = new([Degree.Comparative]);

    /// <summary>Whether a cell with these features is built on this slot: whether it has any of the values the slot is named by.</summary>
    public bool Picks(IReadOnlyList<Grammeme> features) => Values.Any(features.Contains);

    public override string ToString() => Values.Count == 0 ? "plain" : Grammeme.JoinGlosses(Values);
}

/// <summary>
/// A formative a class builds a slot's stem with, as Latin's perfects take -v-, -u- or -s- in
/// amā-v-, mon-u- and scrip-s-. It says nothing its cells don't, so it's part of the stem.
/// </summary>
public record Formative(ValueList<Phoneme> Form, Side Side);

/// <summary>
/// How a class builds a slot's stem from a word's plain stem: with a formative, a copy of part of
/// it, as Latin mo-mord- 'bit' is mord- reduplicated, or a vowel of its own.
/// </summary>
public union StemBuilding(Formative, Reduplication, Ablaut)
{
    /*
      what's added is fused into the stem's morpheme on its side, and an ablaut changes the root's
      last vowel, so the slot's stem is a stem like any other, which a cell's affixes go outside of
     */
    public Stem Build(Stem plain) => this switch
    {
        Formative formative => Stems.Fused(plain, formative.Form, formative.Side),
        Reduplication reduplication => Stems.Fused(plain, reduplication.Of(plain).Form, reduplication.Side),
        Ablaut ablaut => Stems.Ablauted(plain, ablaut.Vowels),
    };
}

/// <summary>How one class builds one slot's stem.</summary>
public record SlotFormation(InflectionClass Class, StemSlot Slot, StemBuilding Building);

/// <summary>
/// A paradigm's stem slots, the plain one first, and how each class builds each of the others; a
/// class with no way of its own for a slot uses its words' plain stems there.
/// </summary>
public record StemSpace(IReadOnlyList<StemSlot> Slots, IReadOnlyList<SlotFormation> Formations)
{
    /// <summary>One slot, the plain one, as most paradigms in most languages have.</summary>
    public static StemSpace Plain { get; } = new([StemSlot.Plain], []);

    /// <summary>The slot a cell with these features is built on: the first other one that picks it, or the plain one.</summary>
    public StemSlot SlotFor(IReadOnlyList<Grammeme> features) => Slots.Skip(1).FirstOrDefault(s => s.Picks(features)) ?? StemSlot.Plain;

    /// <summary>How a class builds a slot's stem, or null where it uses the plain one.</summary>
    public SlotFormation? FormationOf(InflectionClass @class, StemSlot slot) => Formations.FirstOrDefault(f => f.Class == @class && f.Slot == slot);

    /// <summary>The stem a word of this class with this plain stem has in a slot, where it stores none of its own.</summary>
    public Stem Regular(Stem plain, InflectionClass @class, StemSlot slot) => FormationOf(@class, slot) is { } formation ? formation.Building.Build(plain) : plain;
}

/// <summary>Which stems a language's nouns have besides the plain one: one for the plural, as English man has men, or none.</summary>
public enum NounStems
{
    None,
    Plural,
}

/// <summary>
/// Which stems a language's verbs have besides the plain one, as WALS 79A counts where verbs
/// supplete: one for the past, as went is, one for the perfective, as Latin's perfect stem is, both,
/// or none.
/// </summary>
public enum VerbStems
{
    None,
    Tense,
    Aspect,
    TenseAndAspect,
}

/// <summary>How a word's stored stem differs from its plain one: wholly, as went from go, or only in its vowel, as sang from sing.</summary>
public enum StoredStemKind
{
    Suppletive,
    Ablaut,
}

/// <summary>A stem a word keeps for a slot, in place of the one its class would build, as English go keeps went for the past.</summary>
public record StoredStem(StemSlot Slot, Stem Stem, StoredStemKind Kind);

/// <summary>
/// What a word keeps that its class and its stem wouldn't give it: stems of its own in some slots,
/// and an inflection class no rule would put it in, as Latin manus 'hand' is feminine in a
/// declension of masculines. Common words keep them, as Bybee finds rarer ones level them away.
/// </summary>
public record Irregularity(ValueList<StoredStem> Stems, InflectionClass? Class)
{
    /// <summary>Nothing of its own, as nearly every word has.</summary>
    public static Irregularity None { get; } = new([], null);

    /// <summary>The stem it keeps for a slot, or null where it keeps none.</summary>
    public StoredStem? StemIn(StemSlot slot) => Stems.FirstOrDefault(s => s.Slot == slot);
}

//building stems out of others
public static class Stems
{
    //a stem with these sounds fused into its morpheme on this side, before or after what's there
    public static Stem Fused(Stem stem, IReadOnlyList<Phoneme> sounds, Side side)
    {
        var morphemes = stem.Morphemes.ToList();
        var at = side == Side.Before ? 0 : morphemes.Count - 1;
        morphemes[at] = WithSounds(morphemes[at], sounds, side);
        return new Stem([.. morphemes]);
    }

    //a stem whose root's last vowel is this map's for it, where it maps that vowel
    public static Stem Ablauted(Stem stem, IReadOnlyDictionary<Vowel, Vowel> vowels)
    {
        var morphemes = stem.Morphemes.ToList();
        var at = morphemes.FindIndex(m => m.Value is Root);
        var root = (Root)morphemes[at].Value;
        var form = root.Form.ToList();
        var last = form.FindLastIndex(p => p is Vowel);
        if (last >= 0 && vowels.TryGetValue((Vowel)form[last], out var vowel))
        {
            form[last] = vowel;
        }
        morphemes[at] = root with { Form = [.. form] };
        return new Stem([.. morphemes]);
    }

    /*
      sounds added before a morpheme move its stored accent along by the vowels they bring, so the
      same vowel stays accented
     */
    private static Morpheme WithSounds(Morpheme morpheme, IReadOnlyList<Phoneme> sounds, Side side)
    {
        ValueList<Phoneme> With(IReadOnlyList<Phoneme> form) => side == Side.Before ? [.. sounds, .. form] : [.. form, .. sounds];
        var vowels = side == Side.Before ? sounds.Count(s => s is Vowel) : 0;
        Root Rooted(Root root) => root with { Form = With(root.Form), Accent = root.Accent + vowels };
        return morpheme switch
        {
            Root root => Rooted(root),
            Modifier modifier => new Modifier(Rooted(modifier.Root)),
            Affix affix => affix with { Form = With(affix.Form), Accent = affix.Accent.Kind == AffixAccentKind.Own ? AffixAccent.Own(affix.Accent.Vowel + vowels) : affix.Accent },
            Particle => throw new InvalidOperationException("A particle is never part of a stem."),
            Reduplicant => throw new InvalidOperationException("A reduplicant is never part of a stem."),
        };
    }
}
