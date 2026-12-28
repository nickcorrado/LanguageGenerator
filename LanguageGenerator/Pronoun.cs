namespace LanguageGenerator;

/*
  a personal pronoun as a clause asks for it, independent of any language, by its person, since each
  person can have what the others can't: only 'we' includes or excludes the hearer, and only someone
  spoken of has a standing of their own, as the speaker is never honored by what they say and the
  hearer's standing is the line's
 */
/// <summary>A personal pronoun as a clause asks for it: 1SG, 1PL.INCL, 2PL or 3SG.F.</summary>
public union Pronoun(FirstPerson, SecondPerson, ThirdPerson)
{
    public Person Person => Form.Person;

    public Number Number => Form.Number;

    public Gender? Gender => Form.Gender;

    /// <summary>What it is as a language's pronouns are looked up, without anything the forms don't tell apart.</summary>
    public PronounForm Form => this switch
    {
        FirstPerson first => first,
        SecondPerson second => second,
        ThirdPerson third => new PronounForm.ThirdPerson(third.Number, third.Gender),
    };

    public string Gloss => Form.Gloss;
}

/// <summary>The speaker, or a group with them: 'I' or 'we', which may include the hearer or not.</summary>
public record FirstPerson(Number Number, Clusivity? Clusivity, Gender? Gender);

/// <summary>The hearer, or a group of hearers: 'you'.</summary>
public record SecondPerson(Number Number, Gender? Gender);

/// <summary>Someone or something spoken of, and how the speaker regards them: 'he', 'she', 'it' or 'they'.</summary>
public record ThirdPerson(Number Number, Gender? Gender, Regard Regard);

/// <summary>
/// A personal pronoun as a language's forms are told apart, independent of any language: 1SG,
/// 1PL.INCL or 3SG.F.
/// </summary>
public union PronounForm(FirstPerson, SecondPerson, PronounForm.ThirdPerson)
{
    /// <summary>Someone or something spoken of, however the speaker regards them, which these forms don't tell apart.</summary>
    public record ThirdPerson(Number Number, Gender? Gender);

    public Person Person => this switch
    {
        FirstPerson => Person.First,
        SecondPerson => Person.Second,
        ThirdPerson => Person.Third,
    };

    public Number Number => this switch
    {
        FirstPerson first => first.Number,
        SecondPerson second => second.Number,
        ThirdPerson third => third.Number,
    };

    public Gender? Gender => this switch
    {
        FirstPerson first => first.Gender,
        SecondPerson second => second.Gender,
        ThirdPerson third => third.Gender,
    };

    public string Gloss => Person.Gloss + Number.Gloss + (Value is FirstPerson { Clusivity: { } c } ? $".{c.Gloss}" : "") + (Gender is { } g ? $".{g.Gloss}" : "");

    /// <summary>The same pronoun in this gender, or in none.</summary>
    public PronounForm WithGender(Gender? gender) => this switch
    {
        FirstPerson first => first with { Gender = gender },
        SecondPerson second => second with { Gender = gender },
        ThirdPerson third => third with { Gender = gender },
    };
}

/// <summary>How a language's pronouns say 'we'.</summary>
//WALS 39A
public enum FirstPersonPlural
{
    //one 'we', like English
    Plain,
    //no separate 'we' at all: the pronoun for 'I' covers it
    SameAsSingular,
    //'we' including the hearer and 'we' excluding them, like Tok Pisin yumi and mipela
    InclusiveExclusive,
}

/// <summary>Which pronouns distinguish gender.</summary>
//WALS 44A, leaving out its 2 languages with gender only in the first or second person, and 1 with
//it only in the third person plural
public enum PronounGender
{
    None,
    //he and she, but one they, like English
    ThirdSingular,
    //he and she, and masculine and feminine they, like French il, elle, ils and elles
    Third,
    //the third person, and the second too, like Arabic's masculine and feminine 'you'. WALS counts
    //languages with gender in the first person here as well, which is rarer
    ThirdAndSecond,
}

/// <summary>A language's personal pronouns, a closed set made along with the language.</summary>
//they inflect only for case, since person and number are part of the pronoun itself
public class PronounSystem
{
    public required FirstPersonPlural FirstPersonPlural { get; init; }
    public required PronounGender GenderedPronouns { get; init; }
    /// <summary>
    /// The genders gendered pronouns distinguish: masculine and feminine, and maybe a neuter, which
    /// only the third person has.
    /// </summary>
    public required IReadOnlyList<Gender> Genders { get; init; }
    /// <summary>
    /// Every pronoun the language has, by the person, number, clusivity and gender it means.
    /// </summary>
    public required IReadOnlyDictionary<PronounForm, Lexeme> Forms { get; init; }
    public required Paradigm Paradigm { get; init; }
    /// <summary>Whether a subject pronoun is usually left out, as in Spanish veo 'I see'.</summary>
    //WALS 101A
    public required bool DropsSubjects { get; init; }

    private static readonly Number[] Numbers = [Number.Singular, Number.Plural];

    /*
      the pronoun the language uses for this meaning: a dual falls back on the plural, 'we' is
      exclusive unless said otherwise, in a language that tells them apart, and a gendered pronoun
      is masculine unless said otherwise, as it is by default in most languages that have one. So
      is a gender the pronoun doesn't have, like a neuter 'you'
     */
    public Lexeme For(PronounForm pronoun)
    {
        var number = (Number)(GrammemeFallback.Nearest(pronoun.Number, Numbers) ?? Number.Plural);
        var tellsClusivity = number != Number.Singular && FirstPersonPlural == FirstPersonPlural.InclusiveExclusive;
        var gender = Distinguishes(GenderedPronouns, pronoun.Person, number) ? pronoun.Gender ?? Gender.Masculine : (Gender?)null;
        PronounForm meaning = pronoun switch
        {
            FirstPerson first => new FirstPerson(number, tellsClusivity ? first.Clusivity ?? Clusivity.Exclusive : null, gender),
            SecondPerson => new SecondPerson(number, gender),
            PronounForm.ThirdPerson => new PronounForm.ThirdPerson(number, gender),
        };
        return Forms.TryGetValue(meaning, out var form) ? form : Forms[meaning.WithGender(Gender.Masculine)];
    }

    //whether pronouns of this person and number come in genders
    public static bool Distinguishes(PronounGender gender, Person person, Number number) => gender switch
    {
        PronounGender.None => false,
        PronounGender.ThirdSingular => person == Person.Third && number == Number.Singular,
        PronounGender.Third => person == Person.Third,
        PronounGender.ThirdAndSecond => person == Person.Third || person == Person.Second,
        _ => throw new ArgumentOutOfRangeException(nameof(gender), gender, null),
    };
}
