namespace LanguageGenerator;

/// <summary>Which numbers have an imperative of their own.</summary>
//WALS 70A
public enum ImperativeForms
{
    SingularAndPlural,
    SingularOnly,
    PluralOnly,
    //one imperative, whoever it's said to
    OneForBoth,
    None,
}

/// <summary>How a language says 'let's go' and 'let him go'.</summary>
//WALS 72A
public enum HortativeForms
{
    //like its imperative, with a marker of the same kind in the same place, as Hungarian várj 'wait', várjunk 'let's wait' and várjon 'let him wait' are
    LikeImperative,
    //with a particle and the ordinary present, as English let and Russian pust' are
    WithParticle,
}

/*
  how a language has someone other than 'you' bring something about: the first person, as in 'let's
  go' and 'let me go', which is a hortative, or the third, as in 'let him go', which is a jussive.
  WALS 72A calls both hortatives, and asks whether they're said like the imperative
 */
public union Hortatives(Hortatives.Markers, Hortatives.Particles)
{
    /// <summary>
    /// A marker of the imperative's kind, in its place, for the first person and another for the
    /// third, which take no tense or agreement, as the imperative doesn't.
    /// </summary>
    //WALS counts the inclusive 'we' and the third persons, and finds 'let me' the least often like the
    //imperative of them all; one marker for each person, whatever its number, is a guess
    public record Markers(Morpheme Hortative, Morpheme Jussive);

    /// <summary>
    /// A particle of its own, beside a verb in the ordinary present, with its subject's agreement, as
    /// English let, Hungarian hadd and Russian pust' are. It's one word for both, glossed for the
    /// person it's said with.
    /// </summary>
    public record Particles(Particle Hortative, Particle Jussive, Side Side);
}

/// <summary>How a language tells someone to do something, or not to.</summary>
/*
  WALS 70A and 71A. Singular and Plural mark the imperative; where one is missing, the language has
  no form of its own for that number, and says the ordinary second person present instead. A marker
  with no form is a bare stem, the imperative of many languages. Prohibitive is the negator a language
  keeps for commands, as Latin has nē and Greek μή, and without one it uses its ordinary negation.
  Hortatives says how it tells anyone but 'you'
 */
public record Commands(Morpheme? Singular, Morpheme? Plural, ExponentPosition Position, bool ProhibitiveUsesImperative, Negation? Prohibitive, Hortatives Hortatives)
{
    /// <summary>What marks a command to this many people. Anything but one person is plural here.</summary>
    public Morpheme? MarkerFor(Number number) => number == Number.Singular ? Singular : Plural;

    //an imperative, a hortative or a jussive like it takes no tense or agreement, so it's only the stem and its marker
    public IReadOnlyList<Word> Imperative(Lexeme verb, Morpheme marker) => marker.Form.Count == 0
        ? [new Word([.. verb.Stem.Morphemes], marker switch
        {
            Affix a => a.Grammemes,
            Particle p => p.Grammemes,
            Root => [],
            Modifier => throw new ArgumentException("A compound's modifier can't mark a command.", nameof(marker)),
            Reduplicant => throw new ArgumentException("A reduplicant can't mark a command.", nameof(marker)),
        })]
        : Position switch
        {
            ExponentPosition.Prefix => [new Word([marker, .. verb.Stem.Morphemes])],
            ExponentPosition.Suffix => [new Word([.. verb.Stem.Morphemes, marker])],
            ExponentPosition.PrecedingParticle => [Word.Marker(marker, Lean.Forward), new Word([.. verb.Stem.Morphemes])],
            ExponentPosition.FollowingParticle => [new Word([.. verb.Stem.Morphemes]), Word.Marker(marker, Lean.Back)],
            _ => throw new InvalidOperationException($"No command is marked at {Position}."),
        };
}
