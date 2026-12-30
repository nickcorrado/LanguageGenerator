namespace LanguageGenerator;

/// <summary>
/// A category a part of speech inflects for, with the values this language distinguishes, such as
/// Number with SG, DU and PL.
/// </summary>
//Name is for display; Is says which category it is, by its values' type
public record InflectionalCategory(string Name, IReadOnlyList<Grammeme> Values)
{
    public bool Is<T>() where T : Grammeme => Values is [T, ..];
}

public static class InflectionalCategories
{
    //whether any of these is the category whose values are T, as in paradigm.Categories.Has<Person>()
    public static bool Has<T>(this IEnumerable<InflectionalCategory> categories) where T : Grammeme => categories.Any(c => c.Is<T>());
}

/// <summary>Which numbers a language's nouns inflect for.</summary>
public enum NounNumber
{
    None,
    SingularPlural,
    SingularDualPlural,
}

/// <summary>Which tenses a language's verbs inflect for.</summary>
public enum Tenses
{
    None,
    PresentPast,
    PresentPastFuture,
}

/// <summary>
/// Where a marker of grammatical features, its exponent, goes relative to the word it marks: an
/// affix on it or a particle beside it, before it or after it.
/// </summary>
//what a paradigm's cell does to the stem besides, as reduplication and ablaut do, is a Process
public enum ExponentPosition
{
    Prefix,
    Suffix,
    //particles stand as separate words before or after the inflected one
    PrecedingParticle,
    FollowingParticle,
}

/// <summary>One place where a word's features are marked: the categories its markers say, several together where they're fused, and where the markers go.</summary>
public record TemplateSlot(ValueList<InflectionalCategory> Categories, ExponentPosition Position)
{
    /// <summary>Whether its markers are affixes, rather than particles beside the word.</summary>
    public bool IsAffix => Position is ExponentPosition.Prefix or ExponentPosition.Suffix;
}

/// <summary>What a part of speech inflects for and where each marker goes, before any marker has a form.</summary>
public record InflectionalTemplate(ValueList<TemplateSlot> Slots)
{
    /// <summary>Innermost first, as the slots are.</summary>
    public IEnumerable<InflectionalCategory> Categories => Slots.SelectMany(s => s.Categories);

    /// <summary>
    /// Whether some cell has an affix with a form, where these values are said by a change to the stem
    /// in place of the marker they'd have in a slot of their own.
    /// </summary>
    public bool HasAffix(ZeroMarking zeroMarking, IReadOnlyCollection<Grammeme> replaced) => Slots.Where(s => s.IsAffix).Any(slot =>
        Paradigm.Combinations(slot.Categories).Any(values => !zeroMarking.IsZero(values) && !(slot.Categories.Count == 1 && values.Any(replaced.Contains))));
}

/// <summary>What nouns inflect for, and where each marker goes.</summary>
public record NounTemplate(InflectionalTemplate Template);

/// <summary>What verbs inflect for, and where each marker goes.</summary>
public record VerbTemplate(InflectionalTemplate Template);

/// <summary>
/// One of a paradigm's inflection classes, the words that inflect alike, numbered from the first, as
/// Latin's first declension is.
/// </summary>
public readonly record struct InflectionClass(int Number)
{
    public static InflectionClass First { get; } = new(1);
}

/// <summary>
/// What puts a word in one of a paradigm's inflection classes: its gender, the sound its stem ends
/// in, or nothing but the word itself; or None, where the paradigm has one class.
/// </summary>
public enum InflectionClassBasis
{
    None,
    Gender,
    Shape,
    Lexical,
}

/// <summary>
/// A paradigm's inflection classes, as Latin's nouns fall into five declensions and its verbs into
/// four conjugations, and what puts a word in one.
/// </summary>
/*
  a derivational affix fixes the class of what it makes, as every Latin -tor noun is third
  declension, so a derived stem's class follows its outermost derivational affix, and a compound's
  follows its head. Where classes follow gender, a derived noun's gender already decides it
 */
public union InflectionClasses(InflectionClasses.One, InflectionClasses.ByGender, InflectionClasses.ByShape, InflectionClasses.Lexical)
{
    public int Count => this switch
    {
        One => 1,
        ByGender byGender => byGender.Classes.Values.Distinct().Count(),
        ByShape byShape => byShape.Count,
        Lexical lexical => lexical.Count,
    };

    public InflectionClassBasis Basis => this switch
    {
        One => InflectionClassBasis.None,
        ByGender => InflectionClassBasis.Gender,
        ByShape => InflectionClassBasis.Shape,
        Lexical => InflectionClassBasis.Lexical,
    };

    /// <summary>Every class, from the first.</summary>
    public IEnumerable<InflectionClass> All => Enumerable.Range(1, Count).Select(n => new InflectionClass(n));

    /// <summary>
    /// The class of a word with this stem and gender. A word with no gender of its own, as a
    /// demonstrative or a verb has none, is in the first where classes follow gender.
    /// </summary>
    public InflectionClass Of(Stem stem, Gender? gender) => this switch
    {
        One => InflectionClass.First,
        ByGender byGender => gender is { } g ? byGender.Classes[g] : InflectionClass.First,
        ByShape byShape => byShape.Of(stem.OutermostDerivation is { Form: [.., var last] } ? last : stem.Final),
        Lexical lexical => lexical.Of(stem.OutermostDerivation is { } derivation ? Grammeme.JoinGlosses(derivation.Grammemes) : stem.Root.Meaning),
    };

    /// <summary>One class, where every word inflects alike, as Turkish's nouns do.</summary>
    public record One;

    /// <summary>
    /// Classes by gender, each gender's nouns in one, as Russian's -a nouns are mostly feminine. An
    /// adjective that agrees takes the class of the gender it agrees with, as Latin bon-us and bon-a do.
    /// </summary>
    public record ByGender(IReadOnlyDictionary<Gender, InflectionClass> Classes);

    /// <summary>
    /// Classes by the sound a stem ends in, as Latin's are named for their stems' vowels: a front or open
    /// vowel, another vowel, or a consonant, the last two together where there are two.
    /// </summary>
    public record ByShape(int Count)
    {
        /// <summary>How many classes shape can sort roots into: three, or two where no syllable has a coda, so no root ends in a consonant.</summary>
        public static int Most(SyllableTemplate template) => template.Slots.Contains(Slot.Final) ? 3 : 2;

        public InflectionClass Of(Phoneme? final) => (Endings.Of(final), Count) switch
        {
            (Ending.FrontOrOpenVowel, _) => new(1),
            (_, 2) => new(2),
            (Ending.OtherVowel, _) => new(2),
            (Ending.Consonant, _) => new(3),
            _ => throw new InvalidOperationException($"Classes by shape come in two or three, not {Count}."),
        };
    }

    /// <summary>
    /// Classes that are each word's own, as Latin's conjugations are, from the word's meaning and the
    /// language's seed, so a word's class depends on nothing else. Each is half again as common as the
    /// one after it, a guess, as nobody counts how words spread over classes.
    /// </summary>
    public record Lexical(int Count, int Seed)
    {
        //each two thirds of the one before
        private static readonly int[] Weights = [81, 54, 36, 24, 16];

        public InflectionClass Of(string meaning) =>
            new(Sampling.Categorical(Sampling.For(Seed, $"class {meaning}"), [.. Weights.Take(Count).Select((w, i) => (i + 1, w))]));
    }
}

/// <summary>The classes nouns fall into.</summary>
public record Declensions(InflectionClasses Classes);

/// <summary>The classes verbs fall into.</summary>
public record Conjugations(InflectionClasses Classes);

/// <summary>
/// What one cell of a slot is in one class: its marker, an affix or a particle with no form at all
/// where the cell is unmarked, and anything it does to the stem besides, as English sang is sing
/// with its vowel changed and German Gäst-e is Gast with its vowel changed and a suffix.
/// </summary>
public record CellExponent(InflectionClass Class, IReadOnlyList<Grammeme> Values, Morpheme Exponent, IReadOnlyList<Process> Processes);

/// <summary>One place where a word's features are expressed.</summary>
//a slot covering several categories is fusional: each of its exponents expresses a whole
//combination of their values at once
public class ExponentSlot
{
    public required IReadOnlyList<InflectionalCategory> Categories { get; init; }
    /// <summary>Where its markers go: every one of them is an affix or a particle, on one side.</summary>
    public required ExponentPosition Position { get; init; }
    /// <summary>One exponent for every combination of the categories' values in every class of the paradigm.</summary>
    public required IReadOnlyList<CellExponent> Exponents { get; init; }

    public CellExponent CellFor(InflectionClass @class, IReadOnlyList<Grammeme> features) =>
        Exponents.First(e => e.Class == @class && e.Values.All(features.Contains));

    public Morpheme ExponentFor(InflectionClass @class, IReadOnlyList<Grammeme> features) => CellFor(@class, features).Exponent;

    public override string ToString() => $"{Position} ({string.Join(" + ", Categories.Select(c => c.Name))})";
}

/// <summary>
/// The paradigms a language's lexical words inflect by. Pronouns have their own, with the rest of
/// the pronoun system.
/// </summary>
public record Paradigms(Paradigm Nouns, Paradigm Verbs)
{
    public IEnumerable<Paradigm> All => [Nouns, Verbs];
}

/// <summary>How one part of speech inflects.</summary>
/*
  the morphological type of the language shows up here only as a tendency in how the slots were
  built: many categories per slot reads as fusional, one per slot as agglutinative, and particles as
  analytic, and a language can mix all three
 */
public class Paradigm
{
    public required PartOfSpeech PartOfSpeech { get; init; }
    public required IReadOnlyList<InflectionalCategory> Categories { get; init; }
    /// <summary>Innermost first: the first slot sits closest to the root.</summary>
    public required IReadOnlyList<ExponentSlot> Slots { get; init; }
    /// <summary>Its inflection classes, its declensions or conjugations, and what puts a word in one.</summary>
    public required InflectionClasses Classes { get; init; }
    /// <summary>Its stem slots, which its cells and derivations are built on, and how each class builds each.</summary>
    public required StemSpace StemSpace { get; init; }

    /// <summary>What it inflects for and where each marker goes, apart from their forms.</summary>
    public InflectionalTemplate Template => new([.. Slots.Select(s => new TemplateSlot([.. s.Categories], s.Position))]);

    /// <summary>Every combination of feature values, one per cell of the paradigm table.</summary>
    public IEnumerable<IReadOnlyList<Grammeme>> Cells => Combinations(Categories);

    public static IEnumerable<IReadOnlyList<Grammeme>> Combinations(IEnumerable<InflectionalCategory> categories)
    {
        IEnumerable<IReadOnlyList<Grammeme>> cells = [[]];
        foreach (var category in categories)
        {
            cells = cells.SelectMany(cell => category.Values.Select(value => (IReadOnlyList<Grammeme>)[.. cell, value]));
        }
        return cells;
    }

    /// <summary>The class of a word with this stem and gender, or none, as Classes puts it.</summary>
    public InflectionClass ClassOf(Stem stem, Gender? gender) => Classes.Of(stem, gender);

    /// <summary>The stem a word of this class has in a slot: the one it keeps, if any, or the one its class builds.</summary>
    public Stem StemOf(Lexeme lexeme, InflectionClass @class, StemSlot slot) =>
        lexeme.Irregularity.StemIn(slot) is { } stored ? stored.Stem : StemSpace.Regular(lexeme.Stem, @class, slot);

    //the inflected word, plus any particles, in order, inflected as its class inflects
    public IReadOnlyList<Word> Inflect(Lexeme lexeme, InflectionClass @class, IReadOnlyList<Grammeme> features)
    {
        if (lexeme.PartOfSpeech != PartOfSpeech)
        {
            throw new ArgumentException($"A {lexeme.PartOfSpeech} can't be inflected with the {PartOfSpeech} paradigm.", nameof(lexeme));
        }
        if (@class.Number < 1 || @class.Number > Classes.Count)
        {
            throw new ArgumentException($"The {PartOfSpeech} paradigm has {Classes.Count} classes, so none is number {@class.Number}.", nameof(@class));
        }
        foreach (var category in Categories)
        {
            if (category.Values.Count(features.Contains) != 1)
            {
                throw new ArgumentException($"Inflecting a {PartOfSpeech} needs exactly one {category.Name} value.", nameof(features));
            }
        }

        var stemSlot = StemSpace.SlotFor(features);
        var stem = StemOf(lexeme, @class, stemSlot);
        List<Morpheme> morphemes = [.. stem.Morphemes];
        var covert = new List<Grammeme>();
        var changes = new List<StemChange>();
        var before = new List<Word>();
        var after = new List<Word>();
        //the values something in the word says, besides its stem
        var said = new List<Grammeme>();
        //each slot goes outside the ones before it, and a copy of the stem inside its slot's marker
        foreach (var slot in Slots)
        {
            var cell = slot.CellFor(@class, features);
            foreach (var process in cell.Processes)
            {
                switch (process)
                {
                    case Reduplication reduplication when reduplication.Side == Side.Before:
                        morphemes.Insert(0, reduplication.Of(stem));
                        break;
                    case Reduplication reduplication:
                        morphemes.Add(reduplication.Of(stem));
                        break;
                    case Ablaut ablaut:
                        changes.Add(ablaut);
                        break;
                    case Mutation mutation:
                        changes.Add(mutation);
                        break;
                }
            }
            var exponent = cell.Exponent;
            if (exponent.Form.Count > 0 || cell.Processes.Count > 0)
            {
                said.AddRange(cell.Values);
            }
            //a zero exponent adds nothing to say, only features to gloss, unless its process says them
            if (exponent.Form.Count == 0)
            {
                if (cell.Processes.Count == 0)
                {
                    covert.AddRange(exponent switch
                    {
                        Affix a => a.Grammemes,
                        Particle p => p.Grammemes,
                        Root => [],
                        Modifier => throw new InvalidOperationException("A compound's modifier can't be an exponent."),
                        Reduplicant => throw new InvalidOperationException("A reduplicant is made by a cell's process, never its exponent."),
                    });
                }
                continue;
            }
            switch (slot.Position)
            {
                case ExponentPosition.Prefix:
                    morphemes.Insert(0, exponent);
                    break;
                case ExponentPosition.Suffix:
                    morphemes.Add(exponent);
                    break;
                case ExponentPosition.PrecedingParticle:
                    before.Insert(0, Word.Marker(exponent, Lean.Forward));
                    break;
                case ExponentPosition.FollowingParticle:
                    after.Add(Word.Marker(exponent, Lean.Back));
                    break;
            }
        }
        if (lexeme.Irregularity.StemIn(stemSlot) is { } stored)
        {
            StoredStemSays(stored, features, said, morphemes, covert);
        }
        return [.. before, new Word(morphemes, covert) { Changes = changes, Lexeme = lexeme }, .. after];
    }

    /*
      a stem a word keeps says its slot's values where nothing else in the word does, as went says
      the past, so it's glossed as a portmanteau, go.PST, or sing\PST for a vowel of its own, Leipzig
      rules 4 and 4D, and they're no longer glossed as said by nothing. Where an affix says them, as
      Latin tul-ī 'carry-1SG.PRF' has one, the stem is glossed by its meaning alone
     */
    private static void StoredStemSays(StoredStem stored, IReadOnlyList<Grammeme> features, List<Grammeme> said, List<Morpheme> morphemes, List<Grammeme> covert)
    {
        List<Grammeme> values = [.. stored.Slot.Values.Where(v => features.Contains(v) && !said.Contains(v))];
        if (values.Count == 0)
        {
            return;
        }
        var at = morphemes.FindIndex(m => m.Value is Root);
        var root = morphemes.Select(m => m.Value).OfType<Root>().Single();
        var joiner = stored.Kind switch
        {
            StoredStemKind.Suppletive => ".",
            StoredStemKind.Ablaut => "\\",
            _ => throw new ArgumentOutOfRangeException(nameof(stored), stored.Kind, null),
        };
        morphemes[at] = root with { Meaning = $"{root.Meaning}{joiner}{Grammeme.JoinGlosses(values)}" };
        covert.RemoveAll(values.Contains);
    }
}
