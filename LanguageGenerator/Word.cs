namespace LanguageGenerator;

/// <summary>
/// A word as a sequence of morphemes, in its underlying form; Phonology.Realize gives the surface
/// form. Covert holds features the word has but no morpheme expresses, like the singular of most
/// nouns, and Changes the changes to its stem that express others, as English sang is sing with
/// its vowel changed for the past.
/// </summary>
public record Word(IReadOnlyList<Morpheme> Morphemes, IReadOnlyList<Grammeme>? Covert = null)
{
    /// <summary>
    /// What's changed in its stem's sounds to say some of its features, which Phonology makes before
    /// any sound change. Only inflection changes a stem, so a word made any other way has none.
    /// </summary>
    public IReadOnlyList<StemChange> Changes { get; init; } = [];

    /// <summary>
    /// The lexeme it was inflected from, or null for a word that wasn't, as a particle or a marker
    /// isn't. A word in a slot it keeps a stem for has a root of its own, as went has, so this is how
    /// it's found as its lexeme.
    /// </summary>
    public Lexeme? Lexeme { get; init; }

    /// <summary>The word's root, if it has one: a particle's word doesn't. A compound's is its head.</summary>
    public Root? Root => Morphemes.Select(m => m.Value).OfType<Root>().FirstOrDefault();

    /// <summary>
    /// Whether this is a word of the lexeme with this root: its lexeme's, where it was inflected from
    /// one, since went is a word of go, and otherwise its own.
    /// </summary>
    public bool Realizes(Root root) => (Lexeme?.Root ?? Root) == root;

    /// <summary>
    /// Where the word's stem is among its morphemes: its root and the derivational affixes beside
    /// it, and a compound's modifier and linker, which inflection goes outside of.
    /// </summary>
    /*
      Greenberg's universal 28: where derivation and inflection are on the same side of the root,
      derivation is nearer it. So the stem is found from the derivational affixes next to the root
      or to another one, whoever put them there, and a compound's other root and what links them are
      inside it too. An adverb made from a graded adjective, as Hungarian gyors-abb-an
      'quick-CMPR-ADV' is, has its derivation outside the grade, and its stem is the root
     */
    public Range Stem
    {
        get
        {
            var root = Morphemes.ToList().FindIndex(m => m.Value is Root);
            if (root < 0)
            {
                throw new InvalidOperationException("A word with no root has no stem.");
            }
            var start = root;
            while (start > 0 && InStem(Morphemes[start - 1]))
            {
                start--;
            }
            var end = root + 1;
            while (end < Morphemes.Count && InStem(Morphemes[end]))
            {
                end++;
            }
            return start..end;
        }
    }

    private static bool InStem(Morpheme morpheme) => morpheme switch
    {
        Modifier => true,
        Affix affix => affix.Grammemes.All(g => g is Derivation or Linking),
        Root _ or Particle _ or Reduplicant _ => false,
    };

    /// <summary>
    /// Which way a word without a root leans for its stress and sound, as a clitic: onto the word
    /// after it or the one before. A word with a root never leans.
    /// </summary>
    /*
      only a word without a root leans, and every such word has to, which Phonology.RealizePhrase
      checks: syntax knows which side of its head it put a particle on, and nothing else does
     */
    public Lean? Leans { get; init; }

    /// <summary>
    /// A word of one morpheme that marks the word next to it this way: a clitic leaning on it, unless
    /// the morpheme is a root, which stands on its own, as an indefinite article that's 'one' does.
    /// </summary>
    public static Word Marker(Morpheme morpheme, Lean leans) => morpheme.Value is Root ? new([morpheme]) : new([morpheme]) { Leans = leans };

    public string Spell(Orthography orthography) => string.Concat(Morphemes.Select(m => m.Spell(orthography)));

    /*
       https://www.eva.mpg.de/lingua/resources/glossing-rules.php
      I'm going to give every grammatical feature its own gloss. In-morpheme features are separated by
      periods and in-word features are separated by hyphens. Meaning is first, separated by hyphen if
      it's a stem or by period if it's all one morpheme. Person and number labels are not separated by
      periods
      Segmented and Gloss are the second and third lines of an interlinear gloss, and line up
      morpheme for morpheme
     */
    public string Segmented(Orthography orthography) => Joined(Morphemes, Morphemes.Select(m => m.Spell(orthography)));

    /*
      Leipzig rule 6: features with no form of their own go in brackets on the stem, as in boy[NOM.SG],
      so after its last morpheme, as in hunt-er[SG]; and rule 4D: features a change to the stem says
      go after a backslash there, as in sing\PST for sang, before any in brackets
     */
    public string Gloss
    {
        get
        {
            var last = Covert is { Count: > 0 } || Changes.Count > 0 ? Stem.End.Value - 1 : -1;
            var changed = string.Concat(Changes.Select(c => $"\\{Grammeme.JoinGlosses(c.Grammemes)}"));
            var covert = Covert is { Count: > 0 } ? $"[{Grammeme.JoinGlosses(Covert)}]" : "";
            return Joined(Morphemes, Morphemes.Select((m, i) => i == last ? $"{m.Gloss}{changed}{covert}" : m.Gloss));
        }
    }

    /*
      a word's morphemes, or what stands for each, with a hyphen between two, or Leipzig rule 10's
      tilde between a reduplicant and the stem it copies, as in su~sulat 'FUT~write'
     */
    internal static string Joined(IReadOnlyList<Morpheme> morphemes, IEnumerable<string> parts) =>
        string.Concat(parts.Select((part, i) => i == 0 ? part : Joiner(morphemes[i - 1], morphemes[i]) + part));

    private static string Joiner(Morpheme left, Morpheme right) =>
        left.Value is Reduplicant { Side: Side.Before } || right.Value is Reduplicant { Side: Side.After } ? "~" : "-";
}

/// <summary>Which word a clitic leans on: the one after it, a proclitic, or the one before, an enclitic.</summary>
public enum Lean
{
    Forward,
    Back,
}

/// <summary>
/// A dictionary entry: a stem, what it can be inflected as, and anything it keeps that its class
/// wouldn't give it, as English go keeps went.
/// </summary>
public record Lexeme(Stem Stem, PartOfSpeech PartOfSpeech, Irregularity Irregularity)
{
    /// <summary>The root its stem is made from.</summary>
    public Root Root => Stem.Root;
}

/// <summary>
/// What a word is inflected from: a root, with any derivational affixes on it, as English hunt-er
/// is made from hunt, and with a compound's modifier, as watch-tower is made from tower.
/// </summary>
public record Stem(ValueList<Morpheme> Morphemes)
{
    /// <summary>The root the stem is about: a compound's head.</summary>
    public Root Root => Morphemes.Select(m => m.Value).OfType<Root>().Single();

    /// <summary>
    /// The sound its head ends in, which a gender that follows form follows: its last, unless a
    /// compound's modifier comes after its head, as French timbre-poste 'stamp-post' has it.
    /// </summary>
    public Phoneme? Final => Morphemes.Reverse().SkipWhile(m => m is Modifier or Affix { Grammemes: [Linking] }).SelectMany(m => m.Form.Reverse()).FirstOrDefault();

    /// <summary>
    /// The derivational affix farthest from its root, which made the stem what it is, as -er made
    /// hunt-er a noun; null where nothing derives it.
    /// </summary>
    public Affix? OutermostDerivation
    {
        get
        {
            var morphemes = Morphemes.Select(m => m.Value).ToList();
            var root = morphemes.FindIndex(m => m is Root);
            return morphemes.Select((m, i) => (Morpheme: m, Distance: Math.Abs(i - root)))
                .Where(m => m.Morpheme is Affix { Grammemes: [Derivation] })
                .OrderByDescending(m => m.Distance).Select(m => (Affix)m.Morpheme).FirstOrDefault();
        }
    }
}

/// <summary>
/// The kind of sound a stem ends in, which a gender or an inflection class that follows form
/// follows, as Spanish -a nouns are feminine and Latin's declensions are named for their stems'
/// vowels.
/// </summary>
public enum Ending
{
    //a front vowel or an open one, as -a and -e are
    FrontOrOpenVowel,
    OtherVowel,
    //any consonant, or nothing at all
    Consonant,
}

public static class Endings
{
    public static Ending Of(Phoneme? final) => final switch
    {
        Vowel { Backness: VowelFrontness.Front } or Vowel { Height: VowelHeight.Open } => Ending.FrontOrOpenVowel,
        Vowel => Ending.OtherVowel,
        Consonant or null => Ending.Consonant,
    };
}

public enum PartOfSpeech
{
    Noun,
    Verb,
    Adjective,
    Pronoun,
    Adposition,
    Numeral,
    Conjunction,
    Adverb,
    //a word said on its own, as 'hello' or 'oh', with no part in a clause
    Interjection,
}

public enum AdpositionType
{
    Preposition,
    Postposition,
}
