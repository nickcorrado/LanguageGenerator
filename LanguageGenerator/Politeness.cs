namespace LanguageGenerator;

/*
  how a language weighs a hearer's standing, the same for every honorific it has: a culture that
  gives vous to strangers gives them its polite verb too, as Korean speech levels and Korean address
  terms both follow age and rank. These are Brown and Gilman's semantics of address
 */
/// <summary>Which hearers get the polite one where a language has two degrees of politeness.</summary>
public enum AddressRule
{
    //a distant hearer, whatever their rank, as most of Europe gives vous now: the semantic of solidarity
    ByDistance,
    //only a hearer above the speaker: the semantic of power
    ByPower,
    //a hearer above the speaker or a distant equal, as nineteenth-century Europe had it
    ByBoth,
}

/// <summary>How many degrees of politeness a language's 'you' or verb tells apart.</summary>
public enum PoliteDegrees
{
    //one for every hearer, as English has
    None,
    //a familiar one and a polite one, as French tu and vous are
    Two,
    //a familiar one, a polite one and an honorific one, as Hindi has tū, tum and āp
    Three,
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

/// <summary>How many 'you's a language has.</summary>
//WALS 45A, leaving out its 7 languages that avoid pronouns for politeness, which need a title or a
//kin term for the hearer that a line without a vocative doesn't have
public union PoliteYous(PoliteYous.One, PoliteYous.Two, PoliteYous.Three)
{
    /// <summary>One 'you' for every hearer.</summary>
    public record One;

    /// <summary>A familiar 'you' and a polite one, which some hearers get as the language's rule says.</summary>
    public record Two(PoliteYou Polite);

    /// <summary>
    /// A familiar 'you', a polite one, which is the second person plural, as Helmbrecht finds South
    /// Asian languages using it for the first step up, and an honorific one above it, as Hindi has tū,
    /// tum and āp.
    /// </summary>
    public record Three(PoliteYou Polite, PoliteYou Honorific);
}

/*
  how a language's verb says how its hearer stands, whether or not the hearer is in the sentence,
  as Japanese tabemasu is a polite taberu 'eats', and Comrie's speaker-to-hearer axis has it. Nobody
  counts these, and they cluster in East and South-East Asia
 */
/// <summary>How many registers a language's verb tells apart, beside the plain one.</summary>
public union PoliteVerbs(PoliteVerbs.Plain, PoliteVerbs.Two, PoliteVerbs.Three)
{
    /// <summary>No marker for the hearer, as in most languages.</summary>
    public record Plain;

    /// <summary>A plain register and a polite one, as Japanese has taberu and tabemasu.</summary>
    public record Two(RegisterMarker Polite);

    /// <summary>A plain register, a polite one and a formal one, as Korean's levels come to when grouped by who gets them.</summary>
    public record Three(RegisterMarker Polite, RegisterMarker Formal);
}

/// <summary>
/// What marks a register: an affix on the finite verb, outside everything else on it, as Korean's
/// endings are, or a word of its own at the sentence's edge, as Thai khrap and Tagalog po are.
/// </summary>
public union RegisterMarker(Bound, RegisterParticle);

/// <summary>A word marking a register, first or last in the sentence.</summary>
public record RegisterParticle(Particle Particle, Side Side);

/// <summary>How a language marks a register, as a spec names it.</summary>
public enum RegisterMarking
{
    //a language with no registers marks none
    None,
    Affix,
    Particle,
}

/*
  how a language honors whoever it speaks of, Comrie's speaker-to-referent axis: with a pronoun of
  their own, as Hindi says ve 'they' of one respected person, with a mark on the verb their subject
  agrees by, as Korean -si- is, and with a mark on their noun, as Korean -nim and Nahuatl -tzin are.
  Respect is an agreement feature, as Corbett counts it, so the verb's mark goes in every clause
  whose subject is honored, not only the line's own. Nobody counts these, and WALS has no chapter
 */
/// <summary>
/// How a language honors someone it speaks of: by their pronoun, by their verb and by their noun,
/// each if at all, and the verbs with a word of their own for an honored subject's act, the first
/// few of <see cref="Politeness.HonorificMeanings"/>.
/// </summary>
public record Honoring(HonoredThirds Pronoun, SubjectHonorific Verb, NounHonorific Noun, IReadOnlyList<string> Words);

/// <summary>Whether a language has a third person for someone honored.</summary>
public union HonoredThirds(HonoredThirds.Plain, HonoredThirds.Honored)
{
    /// <summary>The same 'he', 'she' and 'they' for everyone.</summary>
    public record Plain;

    /// <summary>A third person for someone honored: its forms for one and for several, each glossed by what it means, and where they come from.</summary>
    public record Honored(HonoredSource Source, Lexeme Singular, Lexeme Plural)
    {
        //the number it agrees as: the plural it's borrowed from, as Hindi ve takes a plural verb said of one, or its own
        public (Person Person, Number Number) AgreesAs(Number number) => Source switch
        {
            HonoredSource.ThirdPlural => (Person.Third, Number.Plural),
            HonoredSource.OwnForm => (Person.Third, number == Number.Singular ? Number.Singular : Number.Plural),
            _ => throw new ArgumentOutOfRangeException(nameof(Source), Source, null),
        };

        public Lexeme For(Number number) => number == Number.Singular ? Singular : Plural;
    }
}

/// <summary>What a language's honored third person is: the third person plural, borrowed, or a word of its own.</summary>
public enum HonoredSource
{
    //a language with no honored third person
    None,
    //as Hindi ve and Persian išān 'they' are said of one respected person, agreeing as plural
    ThirdPlural,
    //as Japanese ano kata 'that person' and Thai thân are: a pronoun of its own, agreeing in the number it's said in
    OwnForm,
}

/*
  what the verb does with an honored subject: nothing, an affix of its own, as Korean ga-si-eoss-da
  'went' has -si- inside the past -eoss-, or plural agreement, as Hindi pitā-jī ā rahe haiṁ 'father
  is coming' has a plural verb for one father
 */
/// <summary>How a language's verb agrees with an honored subject, if it does.</summary>
public union SubjectHonorific(SubjectHonorific.None, Bound, SubjectHonorific.Plural)
{
    /// <summary>A verb said the same for any subject.</summary>
    public record None;

    /// <summary>Plural agreement with an honored subject, as Hindi has, whose noun stays singular.</summary>
    public record Plural;
}

/// <summary>How a language's verb marks an honored subject, as a spec names it.</summary>
public enum SubjectHonorificMarking
{
    None,
    Affix,
    Plural,
}

/// <summary>
/// What marks an honored person's noun: nothing, an affix, as Korean -nim and Nahuatl -tzin are, or
/// a title, a word of its own, as Thai khun and Burmese U come before a name.
/// </summary>
public union NounHonorific(NounHonorific.None, Bound, NounHonorific.Title)
{
    /// <summary>Every noun said the same, whoever it names.</summary>
    public record None;

    /// <summary>A word beside an honored person's noun, before it or after it.</summary>
    public record Title(Particle Particle, Side Side);
}

/// <summary>How a language marks an honored person's noun, as a spec names it.</summary>
public enum NounHonorificMarking
{
    None,
    Affix,
    Title,
}

/*
  the speaker's side of the hearer's standing: an 'I' that lowers the speaker before a hearer they
  defer to, as Korean jeo and jeohui are beside na and uri, and Japanese watakushi beside watashi.
  The hearer decides it, not whoever's spoken of, so it follows the rule as the polite 'you' does
 */
/// <summary>Whether a language has a humble 'I'.</summary>
public union HumbleIs(HumbleIs.Plain, HumbleIs.Humble)
{
    /// <summary>The same 'I' to everyone.</summary>
    public record Plain;

    /// <summary>A humble 'I': its forms for the speaker alone and with others, each glossed by what it means, and where they come from.</summary>
    public record Humble(HumbleSource Source, Lexeme Singular, Lexeme Plural)
    {
        //the person it agrees as: the first, or the third where it's a noun, as 'your servant will go' is
        public (Person Person, Number Number) AgreesAs(Number number) => Source switch
        {
            HumbleSource.OwnForm => (Person.First, number == Number.Singular ? Number.Singular : Number.Plural),
            HumbleSource.Noun => (Person.Third, number == Number.Singular ? Number.Singular : Number.Plural),
            _ => throw new ArgumentOutOfRangeException(nameof(Source), Source, null),
        };

        public Lexeme For(Number number) => number == Number.Singular ? Singular : Plural;
    }
}

/// <summary>What a language's humble 'I' is: a word of its own, or one from a noun.</summary>
public enum HumbleSource
{
    //a language with no humble 'I'
    None,
    //as Korean jeo and Japanese watakushi are, agreeing as the first person
    OwnForm,
    //as Spanish su servidor 'your servant' and Classical Malay hamba 'servant' are, agreeing as a third person
    Noun,
}

/*
  the speaker's side: the humble 'I', and lowering an act toward someone honored, as Korean deurida
  is 'give' to someone honored, by a word of its own for the first few of the humble meanings, or by
  an affix on any other verb, as Middle Korean -zop- was. Comrie places these on the speaker-to-
  referent axis, with the referent the act's target, not its subject
 */
/// <summary>How a language lowers the speaker: its humble 'I', its affix and words for an act toward someone honored, and whether those words also defer to an honored hearer.</summary>
public record Humbling(HumbleIs Pronoun, TargetHonorific Verb, IReadOnlyList<string> Words, HumbleReach Reach);

/// <summary>Whether a language's verb takes an affix for an act toward someone honored.</summary>
public union TargetHonorific(TargetHonorific.None, Bound)
{
    /// <summary>A verb said the same whoever its act is toward.</summary>
    public record None;
}

/// <summary>How a language marks an act toward someone honored, as a spec names it.</summary>
public enum TargetHonorificMarking
{
    None,
    Affix,
}

/*
  whom humble words answer to: only the act's target, as Korean's do, or also an honored hearer, so
  that the speaker's own acts said to them are humble whoever they're toward, as Japanese mairu
  'go, come' and itasu 'do' are, Kikuchi's kenjōgo II
 */
/// <summary>Whether a language's humble words go only on acts toward someone honored, or also on the speaker's own acts said to an honored hearer.</summary>
public enum HumbleReach
{
    Target,
    TargetOrHearer,
}

/// <summary>
/// How a language says how a hearer stands to the speaker: the rule it weighs a standing by, which
/// 'you' each hearer gets, whether a predicate adjective agrees with a polite one by its form or by
/// who's meant, which register its verb says to each hearer, how it honors whoever it speaks of,
/// and how the speaker lowers themselves, with a humble 'I' and humble verbs.
/// </summary>
/*
  Comrie finds the finite verb agreeing with a polite 'you' as its form, and predicate adjectives
  and nouns splitting: French vous êtes gentil 'you are kind' is singular, by who's meant, and the
  Russian short adjective in vy dobry plural, by form. Corbett's agreement hierarchy has a predicate
  agree by meaning more readily than an attributive adjective and less than a pronoun
 */
public record Politeness(AddressRule Rule, PoliteYous Pronouns, bool PredicatesByMeaning, PoliteVerbs Verbs, Honoring Honoring, Humbling Humbling)
{
    /*
      the verbs a language may have honorific and humble words for, in the order it takes them,
      everyday acts all of them, as Korean, Japanese, Javanese, Tibetan, Thai and Samoan share them.
      Nobody ranks them across languages, so the order is a guess from which they share most
     */
    public static IReadOnlyList<string> HonorificMeanings { get; } = ["eat", "sleep", "say", "go", "come", "exist", "die", "give", "see", "drink", "know", "do", "sit", "tell"];
    public static IReadOnlyList<string> HumbleMeanings { get; } = ["give", "say", "ask(inquire)", "see", "meet", "go", "come", "exist", "do", "know", "tell", "receive"];

    public HonoredSource HonoredSource => Honoring.Pronoun switch
    {
        HonoredThirds.Plain => HonoredSource.None,
        HonoredThirds.Honored third => third.Source,
    };

    public SubjectHonorificMarking SubjectMarking => Honoring.Verb switch
    {
        SubjectHonorific.None => SubjectHonorificMarking.None,
        Bound => SubjectHonorificMarking.Affix,
        SubjectHonorific.Plural => SubjectHonorificMarking.Plural,
    };

    public NounHonorificMarking NounMarking => Honoring.Noun switch
    {
        NounHonorific.None => NounHonorificMarking.None,
        Bound => NounHonorificMarking.Affix,
        NounHonorific.Title => NounHonorificMarking.Title,
    };

    public HumbleSource HumbleSource => Humbling.Pronoun switch
    {
        HumbleIs.Plain => HumbleSource.None,
        HumbleIs.Humble humble => humble.Source,
    };

    public TargetHonorificMarking TargetMarking => Humbling.Verb switch
    {
        TargetHonorific.None => TargetHonorificMarking.None,
        Bound => TargetHonorificMarking.Affix,
    };

    //whether someone who stands this way to the speaker is honored, as the rule says for two degrees
    public bool Honors(Standing standing) => Level(standing, PoliteDegrees.Two) == 1;

    /*
      whether the speaker lowers themselves before this hearer: one the rule honors, and never no one
      in particular, as Korean books say na in their plain style
     */
    public bool DefersTo(Hearer hearer) => hearer switch
    {
        Particular particular => Honors(particular.Standing),
        General => false,
    };

    //the humble 'I' a speaker says to this hearer, or null for the plain one
    public HumbleIs.Humble? HumbleFor(Hearer hearer) => Humbling.Pronoun switch
    {
        HumbleIs.Humble humble when DefersTo(hearer) => humble,
        HumbleIs.Humble or HumbleIs.Plain => null,
    };

    public PoliteDegrees VerbDegrees => Verbs switch
    {
        PoliteVerbs.Plain => PoliteDegrees.None,
        PoliteVerbs.Two => PoliteDegrees.Two,
        PoliteVerbs.Three => PoliteDegrees.Three,
    };

    public RegisterMarking VerbMarking => Verbs switch
    {
        PoliteVerbs.Plain => RegisterMarking.None,
        PoliteVerbs.Two two => Marking(two.Polite),
        PoliteVerbs.Three three => Marking(three.Polite),
    };

    private static RegisterMarking Marking(RegisterMarker marker) => marker switch
    {
        Bound => RegisterMarking.Affix,
        RegisterParticle => RegisterMarking.Particle,
    };

    /*
      the marker of the register a hearer gets, or null for the plain one, which is unmarked. No one
      in particular gets the plain one, as Korean books are written in plain -da and Japanese
      narration in plain da and dearu: text addressed to no one is plain
     */
    public RegisterMarker? RegisterFor(Hearer hearer) => hearer switch
    {
        General => (RegisterMarker?)null,
        Particular particular => (Verbs.Value, Level(particular.Standing, VerbDegrees)) switch
        {
            (_, 0) => (RegisterMarker?)null,
            (PoliteVerbs.Two two, 1) => two.Polite,
            (PoliteVerbs.Three three, 1) => three.Polite,
            (PoliteVerbs.Three three, 2) => three.Formal,
            var (verbs, level) => throw new InvalidOperationException($"{verbs} has no register {level}."),
        },
    };

    public PoliteDegrees PronounDegrees => Pronouns switch
    {
        PoliteYous.One => PoliteDegrees.None,
        PoliteYous.Two => PoliteDegrees.Two,
        PoliteYous.Three => PoliteDegrees.Three,
    };

    public PoliteSource Source => Pronouns switch
    {
        PoliteYous.One => PoliteSource.None,
        PoliteYous.Two two => two.Polite.Source,
        PoliteYous.Three three => three.Honorific.Source,
    };

    /*
      the 'you' a hearer gets, or null for the familiar one, which is the ordinary second person. No
      one in particular, as a sign's readers are, gets what a distant equal does, as German notices
      say Sie and French ones vous
     */
    public PoliteYou? For(Hearer hearer) => (Pronouns.Value, Level(hearer switch
    {
        Particular particular => particular.Standing,
        General => new Standing(Power.Equal, SocialDistance.Distant),
    }, PronounDegrees)) switch
    {
        (_, 0) => null,
        (PoliteYous.Two two, 1) => two.Polite,
        (PoliteYous.Three three, 1) => three.Polite,
        (PoliteYous.Three three, 2) => three.Honorific,
        var (yous, level) => throw new InvalidOperationException($"{yous} has no degree {level}."),
    };

    /*
      the degree of politeness a standing gets, the familiar one 0: with two degrees, the polite one
      as the rule says; with three, a hearer above the speaker or a distant equal gets the honorific,
      a close equal or a distant inferior the polite one, and a close inferior the familiar one, as
      Hindi gives āp to elders and strangers, tum to friends and tū to children
     */
    private int Level(Standing standing, PoliteDegrees degrees)
    {
        var (power, distance) = (standing.Power, standing.SocialDistance);
        return degrees switch
        {
            PoliteDegrees.None => 0,
            PoliteDegrees.Two => Rule switch
            {
                AddressRule.ByDistance => distance == SocialDistance.Distant,
                AddressRule.ByPower => power == Power.Above,
                AddressRule.ByBoth => power == Power.Above || power == Power.Equal && distance == SocialDistance.Distant,
                _ => throw new ArgumentOutOfRangeException(nameof(Rule), Rule, null),
            } ? 1 : 0,
            PoliteDegrees.Three => (power, distance) switch
            {
                (Power.Above, _) or (Power.Equal, SocialDistance.Distant) => 2,
                (Power.Equal, SocialDistance.Close) or (Power.Below, SocialDistance.Distant) => 1,
                (Power.Below, SocialDistance.Close) => 0,
                _ => throw new ArgumentOutOfRangeException(nameof(standing), standing, null),
            },
            _ => throw new ArgumentOutOfRangeException(nameof(degrees), degrees, null),
        };
    }

    /// <summary>Every polite 'you', honored third person and humble 'I' the language has, for one and for several.</summary>
    public IEnumerable<Lexeme> Forms =>
    [
        .. Pronouns switch
        {
            PoliteYous.One => [],
            PoliteYous.Two two => [two.Polite.Singular, two.Polite.Plural],
            PoliteYous.Three three => (IEnumerable<Lexeme>)[three.Polite.Singular, three.Polite.Plural, three.Honorific.Singular, three.Honorific.Plural],
        },
        .. Honoring.Pronoun switch
        {
            HonoredThirds.Plain => [],
            HonoredThirds.Honored third => (IEnumerable<Lexeme>)[third.Singular, third.Plural],
        },
        .. Humbling.Pronoun switch
        {
            HumbleIs.Plain => [],
            HumbleIs.Humble humble => (IEnumerable<Lexeme>)[humble.Singular, humble.Plural],
        },
    ];
}
