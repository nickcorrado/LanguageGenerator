namespace LanguageGenerator;

/// <summary>
/// A word as a sequence of morphemes, in its underlying form; Phonology.Realize gives the surface
/// form. Covert holds features the word has but no morpheme expresses, like the singular of most
/// nouns.
/// </summary>
public record Word(IReadOnlyList<Morpheme> Morphemes, IReadOnlyList<Grammeme>? Covert = null)
{
    /// <summary>The word's root, if it has one: a particle's word doesn't.</summary>
    public Root? Root => Morphemes.Select(m => m.Value).OfType<Root>().FirstOrDefault();

    /// <summary>
    /// Where the word's stem is among its morphemes: its root and the derivational affixes beside
    /// it, which inflection goes outside of.
    /// </summary>
    /*
      Greenberg's universal 28: where derivation and inflection are on the same side of the root,
      derivation is nearer it. So the stem is found from the derivational affixes next to the root
      or to another one, whoever put them there. An adverb made from a graded adjective, as Hungarian
      gyors-abb-an 'quick-CMPR-ADV' is, has its derivation outside the grade, and its stem is the root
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
            while (start > 0 && IsDerivational(Morphemes[start - 1]))
            {
                start--;
            }
            var end = root + 1;
            while (end < Morphemes.Count && IsDerivational(Morphemes[end]))
            {
                end++;
            }
            return start..end;
        }
    }

    private static bool IsDerivational(Morpheme morpheme) => morpheme.Value is Affix affix && affix.Grammemes.All(g => g is Derivation);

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
    public string Segmented(Orthography orthography) => string.Join("-", Morphemes.Select(m => m.Spell(orthography)));
    /*
      Leipzig rule 6: features with no form of their own go in brackets on the stem, as in boy[NOM.SG],
      so after its last morpheme, as in hunt-er[SG]
     */
    public string Gloss
    {
        get
        {
            var last = Covert is { Count: > 0 } ? Stem.End.Value - 1 : -1;
            return string.Join("-", Morphemes.Select((m, i) => i == last ? $"{m.Gloss}[{Grammeme.JoinGlosses(Covert!)}]" : m.Gloss));
        }
    }
}

/// <summary>Which word a clitic leans on: the one after it, a proclitic, or the one before, an enclitic.</summary>
public enum Lean
{
    Forward,
    Back,
}

/// <summary>A dictionary entry: a stem, and what it can be inflected as.</summary>
public record Lexeme(Stem Stem, PartOfSpeech PartOfSpeech)
{
    /// <summary>The root its stem is made from.</summary>
    public Root Root => Stem.Root;
}

/// <summary>
/// What a word is inflected from: a root, with any derivational affixes on it, as English hunt-er
/// is made from hunt.
/// </summary>
public record Stem(ValueList<Morpheme> Morphemes)
{
    public Root Root => Morphemes.Select(m => m.Value).OfType<Root>().Single();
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
