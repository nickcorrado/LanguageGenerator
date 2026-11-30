namespace LanguageGenerator;

/// <summary>How a language's 'you' says how its hearer stands to the speaker.</summary>
//WALS 45A, leaving out its 7 languages that avoid pronouns for politeness, which need a title or a
//kin term for the hearer that a line without a vocative doesn't have
public enum PolitenessSystem
{
    //one 'you' for every hearer, as English has
    None,
    //two, a familiar 'you' and a polite one for a distant hearer, whatever their rank, as most of
    //Europe has them now: Brown and Gilman's semantic of solidarity
    ByDistance,
    //two, the polite one only for a hearer above the speaker: their semantic of power
    ByPower,
    //two, the polite one for a hearer above the speaker or a distant equal, as nineteenth-century
    //Europe had them
    ByBoth,
    //three, as Hindi has tū, tum and āp
    ThreeDegrees,
}

/// <summary>What a language's polite 'you' is: another pronoun, borrowed, or a word of its own.</summary>
public enum PoliteSource
{
    //a language with one 'you' has no polite one
    None,
    //as French vous and Russian vy are
    SecondPlural,
    //as German Sie is
    ThirdPlural,
    //as Italian Lei is, the feminine where third persons have gender
    ThirdSingular,
    /*
      as Spanish usted is, from vuestra merced 'your grace', and Hungarian maga and Hindi āp, from
      reflexives: a pronoun of its own, standing for the sources whose history isn't modeled. It
      agrees as a third person, as usted does
     */
    OwnForm,
}

/// <summary>
/// A polite 'you': its forms for one hearer and for several, each glossed by what it means, where
/// they come from, and the gender of its form, if the form has one, as Italian Lei is feminine.
/// </summary>
public record PoliteYou(PoliteSource Source, Lexeme Singular, Lexeme Plural, Gender? Gender)
{
    /*
      the person and number it agrees as: what it's borrowed from, as the verb agrees with vous as
      a second person plural and with Sie as a third person plural, which Comrie finds the finite
      verb doing nearly everywhere. Lei and usted are third persons in the number they're said in
     */
    public (Person Person, Number Number) AgreesAs(Number number) => Source switch
    {
        PoliteSource.SecondPlural => (Person.Second, Number.Plural),
        PoliteSource.ThirdPlural => (Person.Third, Number.Plural),
        PoliteSource.ThirdSingular or PoliteSource.OwnForm => (Person.Third, number == Number.Singular ? Number.Singular : Number.Plural),
        _ => throw new ArgumentOutOfRangeException(nameof(Source), Source, null),
    };

    public Lexeme For(Number number) => number == Number.Singular ? Singular : Plural;
}

/// <summary>How many 'you's a language has, and which hearer gets which.</summary>
public union Degrees(OneDegree, TwoDegrees, ThreeDegrees);

/// <summary>One 'you' for every hearer.</summary>
public record OneDegree;

/// <summary>A familiar 'you' and a polite one, which some hearers get as the rule says.</summary>
public record TwoDegrees(PolitenessSystem Rule, PoliteYou Polite);

/// <summary>
/// A familiar 'you', a polite one, which is the second person plural, as Helmbrecht finds South
/// Asian languages using it for the first step up, and an honorific one above it, as Hindi has tū,
/// tum and āp.
/// </summary>
public record ThreeDegrees(PoliteYou Polite, PoliteYou Honorific);

/// <summary>
/// How a language's 'you' says how its hearer stands: which 'you' each hearer gets, and whether a
/// predicate adjective agrees with a polite one by its form or by who's meant.
/// </summary>
/*
  Comrie finds the finite verb agreeing with a polite 'you' as its form, and predicate adjectives
  and nouns splitting: French vous êtes gentil 'you are kind' is singular, by who's meant, and the
  Russian short adjective in vy dobry plural, by form. Corbett's agreement hierarchy has a predicate
  agree by meaning more readily than an attributive adjective and less than a pronoun
 */
public record Politeness(Degrees Degrees, bool PredicatesByMeaning)
{
    public PolitenessSystem System => Degrees switch
    {
        OneDegree => PolitenessSystem.None,
        TwoDegrees two => two.Rule,
        ThreeDegrees => PolitenessSystem.ThreeDegrees,
    };

    public PoliteSource Source => Degrees switch
    {
        OneDegree => PoliteSource.None,
        TwoDegrees two => two.Polite.Source,
        ThreeDegrees three => three.Honorific.Source,
    };

    /*
      the 'you' a hearer gets, or null for the familiar one, which is the ordinary second person. No
      one in particular, as a sign's readers are, gets what a distant equal does, as German notices
      say Sie and French ones vous. With three degrees, a hearer above the speaker or a distant
      equal gets the honorific, a close equal or a distant inferior the polite one, and a close
      inferior the familiar one, as Hindi gives āp to elders and strangers, tum to friends and tū
      to children
     */
    public PoliteYou? For(Hearer hearer)
    {
        var standing = hearer.Value switch
        {
            Particular particular => particular.Standing,
            General => new Standing(Power.Equal, SocialDistance.Distant),
        };
        var (power, distance) = (standing.Power, standing.SocialDistance);
        return Degrees.Value switch
        {
            OneDegree => null,
            TwoDegrees two => two.Rule switch
            {
                PolitenessSystem.ByDistance => distance == SocialDistance.Distant,
                PolitenessSystem.ByPower => power == Power.Above,
                PolitenessSystem.ByBoth => power == Power.Above || power == Power.Equal && distance == SocialDistance.Distant,
                _ => throw new InvalidOperationException($"Two degrees can't be {two.Rule}."),
            } ? two.Polite : null,
            ThreeDegrees three => (power, distance) switch
            {
                (Power.Above, _) or (Power.Equal, SocialDistance.Distant) => three.Honorific,
                (Power.Equal, SocialDistance.Close) or (Power.Below, SocialDistance.Distant) => three.Polite,
                (Power.Below, SocialDistance.Close) => null,
                _ => throw new ArgumentOutOfRangeException(nameof(hearer), standing, null),
            },
            _ => throw new InvalidOperationException("Degrees are one, two or three."),
        };
    }

    /// <summary>Every polite 'you' the language has, for one hearer and for several.</summary>
    public IEnumerable<Lexeme> Forms => Degrees switch
    {
        OneDegree => [],
        TwoDegrees two => [two.Polite.Singular, two.Polite.Plural],
        ThreeDegrees three => [three.Polite.Singular, three.Polite.Plural, three.Honorific.Singular, three.Honorific.Plural],
    };
}
