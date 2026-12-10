namespace LanguageGenerator;

/// <summary>The subject again, in another of its clause's roles, as 'himself' is in 'he washed himself'.</summary>
//only its own clause's subject, which needs nothing of reference across clauses
public record Itself;

/// <summary>
/// Each of the subject's to the others, in another of its clause's roles, as 'each other' is in
/// 'they saw each other', so its subject is more than one.
/// </summary>
public record EachOther;

/// <summary>
/// How a language says a reflexive as a word, as Faltz and Schladt sort them: a word of its own,
/// for every person or for the third alone, a noun with the subject as its possessor, the
/// subject's pronoun with a marker after it, or the subject's plain pronoun.
/// </summary>
public enum ReflexiveForm
{
    Own,
    ThirdPerson,
    Possessed,
    Adjunct,
    Plain,
}

/// <summary>How a language says a reflexive as a word, where its verb doesn't take the middle for it.</summary>
public union Reflexive(Reflexive.Own, Reflexive.ThirdPerson, Reflexive.Possessed, Reflexive.Adjunct, Reflexive.Plain)
{
    public ReflexiveForm Form => this switch
    {
        Own => ReflexiveForm.Own,
        ThirdPerson => ReflexiveForm.ThirdPerson,
        Possessed => ReflexiveForm.Possessed,
        Adjunct => ReflexiveForm.Adjunct,
        Plain => ReflexiveForm.Plain,
    };

    /// <summary>
    /// A reflexive word of its own, the same for every person, as Russian sebja and Mandarin zìjǐ
    /// 'self' are, marked for its role as a noun is.
    /// </summary>
    public record Own;

    /// <summary>
    /// A reflexive word of its own for the third person alone, as German sich and French se are, with
    /// the plain pronoun in the first and second, as in German ich wasche mich 'I wash me', since those
    /// can't mean anyone but the speaker or the hearer anyway.
    /// </summary>
    public record ThirdPerson;

    /// <summary>
    /// A noun with the subject as its possessor, as Basque bere burua 'his head' and Hausa kansa 'his
    /// head' are, which is where Schladt finds reflexives most often come from, 'body' and 'head' the
    /// commonest.
    /// </summary>
    public record Possessed(string Noun);

    /// <summary>
    /// The subject's pronoun with a marker after it, glossed REFL, which Faltz calls an adjunct: an
    /// affix, as in English him-self, Dutch zich-zelf and Japanese kare-jishin, or a word of its own,
    /// as in Irish é féin, so it changes for person as the pronoun does.
    /// </summary>
    public record Adjunct(Exponent Marker);

    /// <summary>The subject's own pronoun, as Old English hine 'him' was in he hine bewerede 'he defended himself'.</summary>
    public record Plain;
}

/// <summary>A pronoun with a reflexive adjunct after it, as English him-self, which is how an adjunct reflexive is said.</summary>
public record ReflexivePronoun(Pronoun Pronoun, Exponent Adjunct);

/// <summary>
/// How a language says a reciprocal, as WALS 106A sorts them: as its reflexive, a word of its own,
/// or an affix on the verb.
/// </summary>
public enum ReciprocalForm
{
    Reflexive,
    Own,
    Affix,
}

/// <summary>How a language says a reciprocal.</summary>
public union Reciprocal(Reciprocal.LikeReflexive, Reciprocal.Own, Reciprocal.Affix)
{
    public ReciprocalForm Form => this switch
    {
        LikeReflexive => ReciprocalForm.Reflexive,
        Own => ReciprocalForm.Own,
        Affix => ReciprocalForm.Affix,
    };

    /// <summary>A reciprocal said as the reflexive is, as French se and German sich are both.</summary>
    public record LikeReflexive;

    /// <summary>A reciprocal word of its own, as English 'each other' and Russian drug druga are, marked for its role as a noun is.</summary>
    public record Own;

    /// <summary>
    /// An affix on the verb in place of a reciprocal object, as Swahili -an- in pend-an-a 'love each
    /// other' and Turkish -ş- in gör-üş 'see each other' are. A reciprocal in any other role is said
    /// as the reflexive is.
    /// </summary>
    public record Affix(Bound Marker);
}

/// <summary>
/// How a language says reflexives and reciprocals. A verb of an act on one's own body takes the
/// middle for a reflexive object, where the language has one, as Kemmer finds, so that's the
/// middle's, which <see cref="Causatives"/> decides.
/// </summary>
public record Reflexives(Reflexive Reflexive, Reciprocal Reciprocal)
{
    /// <summary>The nouns it says reflexives and reciprocals with, which its lexicon has.</summary>
    public IReadOnlyList<string> Nouns =>
    [
        .. Reflexive switch
        {
            Reflexive.Own or Reflexive.ThirdPerson => [Language.SelfMeaning],
            Reflexive.Possessed possessed => [possessed.Noun],
            Reflexive.Adjunct or Reflexive.Plain => Array.Empty<string>(),
        },
        .. Reciprocal.Value is Reciprocal.Own ? [Language.EachOtherMeaning] : Array.Empty<string>(),
    ];
}
