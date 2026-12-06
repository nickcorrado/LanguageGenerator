namespace LanguageGenerator;

/// <summary>
/// How a language says Dixon's copula-like verbs, which say what their subject is as the copula
/// does, with a meaning of their own: becoming, as in 'the moss grows thicker', remaining, as in
/// 'you will remain in the circle', and appearing, as in 'it seems strange' or 'you look terrible'.
/// </summary>
/*
  each is a verb of the closed class, coined as the copula is, so a sense that shares another's verb
  isn't the colexification the lexicon doesn't have yet. None is ever dropped, as the copula is in
  the present in some languages, since each says something be doesn't
 */
public record CopulaLikeVerbs(Lexeme Become, Bound? Inchoative, Lexeme Remain, Lexeme Seem, ValueList<Lexeme> Senses)
{
    /// <summary>
    /// The verb for appearing to a sense, or to none. A language with verbs for some senses has them
    /// for each sense above in Viberg's hierarchy, and the senses below share the lowest one's, as
    /// Swahili -sikia is both 'hear' and 'feel'. Sight's isn't stretched to the others, which Viberg
    /// finds rare, so where only sight has a verb, and where none has one, 'seem' says the rest.
    /// </summary>
    public Lexeme Appear(Sense? sense) => sense switch
    {
        null => Seem,
        { } s when (int)s < Senses.Count => Senses[(int)s],
        _ when Senses.Count > 1 => Senses[^1],
        _ => Seem,
    };

    /// <summary>Every word it has, for the word coiner to keep roots from sounding like.</summary>
    public IEnumerable<Lexeme> Words => [Become, Remain, Seem, .. Senses];
}

/// <summary>
/// How a language says becoming with an adjective, as in 'it grows thicker': a verb of its own, as
/// German werden and Japanese naru are, or an affix that makes a verb of the adjective, glossed
/// INCH, as Turkish kalın-laş 'thick-INCH' is.
/// </summary>
public enum BecomingMarking
{
    Verb,
    Affix,
}
