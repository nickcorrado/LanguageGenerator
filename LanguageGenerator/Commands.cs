namespace LanguageGenerator;

/// <summary>Which numbers have an imperative of their own.</summary>
//WALS 70A
public enum ImperativeKind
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

/// <summary>What makes a verb a command: nothing but its bare stem, or a marker on it or beside it.</summary>
public union ImperativeMarker(ImperativeMarker.BareStem, Exponent)
{
    /// <summary>The stem alone, as the imperative of many languages is, and what it means said so.</summary>
    public record BareStem(IReadOnlyList<Grammeme> Grammemes);

    //an imperative, a hortative or a jussive like it takes no tense or agreement, so it's only the stem and its marker
    public IReadOnlyList<Word> On(Lexeme verb) => this switch
    {
        BareStem bare => [new Word([.. verb.Stem.Morphemes], bare.Grammemes)],
        Exponent exponent => exponent.Place([new Word([.. verb.Stem.Morphemes])], 0, Reach.Root),
    };
}

/// <summary>The imperatives of a language that has any, by how many people each is said to.</summary>
//WALS 70A
public union ImperativeForms(ImperativeForms.SingularOnly, ImperativeForms.PluralOnly, ImperativeForms.OneForBoth, ImperativeForms.SingularAndPlural)
{
    public record SingularOnly(ImperativeMarker Marker);
    public record PluralOnly(ImperativeMarker Marker);
    /// <summary>One imperative, whoever it's said to.</summary>
    public record OneForBoth(ImperativeMarker Marker);
    public record SingularAndPlural(ImperativeMarker Singular, ImperativeMarker Plural);

    //a null here has to say its type: without it, it's converted to a marker that's neither case
    public ImperativeMarker? Singular => this switch
    {
        SingularOnly only => only.Marker,
        PluralOnly => (ImperativeMarker?)null,
        OneForBoth one => one.Marker,
        SingularAndPlural two => two.Singular,
    };

    public ImperativeMarker? Plural => this switch
    {
        SingularOnly => (ImperativeMarker?)null,
        PluralOnly only => only.Marker,
        OneForBoth one => one.Marker,
        SingularAndPlural two => two.Plural,
    };
}

/*
  whether a language has an imperative at all. Where it has none, or none for a number, it says the
  ordinary second person present instead, and with none there's nothing for a prohibitive to use
 */
public union Imperatives(Imperatives.None, Imperatives.Own)
{
    public record None;

    /// <summary>
    /// Imperatives of the language's own, and whether 'don't' uses them too. Where it doesn't, the
    /// language forbids with the ordinary present.
    /// </summary>
    //WALS 71A
    public record Own(ImperativeForms Forms, bool Forbids);

    /// <summary>What marks a command to one person, or null where the language has no form of its own for it.</summary>
    public ImperativeMarker? Singular => this switch
    {
        None => (ImperativeMarker?)null,
        Own own => own.Forms.Singular,
    };

    /// <summary>What marks a command to more than one, or null where the language has no form of its own for it.</summary>
    public ImperativeMarker? Plural => this switch
    {
        None => (ImperativeMarker?)null,
        Own own => own.Forms.Plural,
    };

    /// <summary>Whether a prohibitive uses the imperative, which it can't where there isn't one.</summary>
    public bool Forbid => this switch
    {
        None => false,
        Own own => own.Forbids,
    };

    /// <summary>What marks a command to this many people. Anything but one person is plural here.</summary>
    public ImperativeMarker? MarkerFor(Number number) => number == Number.Singular ? Singular : Plural;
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
    public record Markers(Exponent Hortative, Exponent Jussive);

    /// <summary>
    /// A particle of its own, beside a verb in the ordinary present, with its subject's agreement, as
    /// English let, Hungarian hadd and Russian pust' are. It's one word for both, glossed for the
    /// person it's said with.
    /// </summary>
    public record Particles(Particle Hortative, Particle Jussive, Side Side);
}

/// <summary>How a language tells someone to do something, or not to.</summary>
/*
  Prohibitive is the negator a language keeps for commands, as Latin has nē and Greek μή, and without
  one it uses its ordinary negation. Hortatives says how it tells anyone but 'you'
 */
public record Commands(Imperatives Imperatives, Negation? Prohibitive, Hortatives Hortatives);
