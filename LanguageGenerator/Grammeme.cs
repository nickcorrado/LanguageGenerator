namespace LanguageGenerator;

/// <summary>
/// One value of a grammatical category, such as Past for tense or Plural for number.
/// </summary>
//closed, so a switch that handles every category below needs no discard, and adding a category
//flags it
public closed record Grammeme(string Name, string Gloss)
{
    /*
       https://www.eva.mpg.de/lingua/resources/glossing-rules.php
      person and number labels run together (3SG); everything else is
      separated by a period (3SG.PST)
     */
    public static string Separator(Grammeme left, Grammeme right) => (left, right) switch
    {
        (Person, Number) or (Number, Person) => "",
        _ => ".",
    };

    //the gloss of one morpheme expressing all of these, e.g. 3SG.PST
    public static string JoinGlosses(IReadOnlyList<Grammeme> grammemes)
    {
        //a value with no gloss, like Localization.None, says nothing a reader needs
        grammemes = [.. grammemes.Where(g => g.Gloss.Length > 0)];
        var gloss = "";
        for (int i = 0; i < grammemes.Count; i++)
        {
            if (i > 0)
            {
                gloss += Separator(grammemes[i - 1], grammemes[i]);
            }
            gloss += grammemes[i].Gloss;
        }
        return gloss;
    }
}

public record Tense(string Name, string Gloss) : Grammeme(Name, Gloss)
{
    public static Tense Present { get; } = new("Present", "PRS");
    public static Tense Past { get; } = new("Past", "PST");
    public static Tense Future { get; } = new("Future", "FUT");
}

/// <summary>
/// How a state of affairs is seen: whole, as the perfective sees it, or from inside, as the
/// imperfective does, or as going on, as the progressive, a kind of the imperfective, does, as
/// Comrie classifies them. A state of affairs is seen one way.
/// </summary>
public record Viewpoint(string Name, string Gloss) : Grammeme(Name, Gloss)
{
    public static Viewpoint Imperfective { get; } = new("Imperfective", "IPFV");
    public static Viewpoint Perfective { get; } = new("Perfective", "PFV");
    public static Viewpoint Aorist { get; } = new("Aorist", "AOR");
    /// <summary>What's going on at the time of the clause, as in 'a woman is waiting'.</summary>
    public static Viewpoint Progressive { get; } = new("Progressive", "PROG");
}

/// <summary>
/// How often a state of affairs happens, each time seen with its own viewpoint, which Bybee,
/// Perkins and Pagliuca count a gram of its own and Hengeveld and Mackenzie put a layer above the
/// viewpoint.
/// </summary>
public record Recurrence(string Name, string Gloss) : Grammeme(Name, Gloss)
{
    /// <summary>What's done habitually or customarily, as in 'she used to walk there'.</summary>
    public static Recurrence Habitual { get; } = new("Habitual", "HAB");
}

/// <summary>
/// A state of affairs placed before or after a time of its own, not an aspect: Bybee, Perkins and
/// Pagliuca's anterior, a relative tense, and Comrie's perfect, a state that a situation before it
/// is relevant to.
/// </summary>
public record RelativeTense(string Name, string Gloss) : Grammeme(Name, Gloss)
{
    /// <summary>What's done with a result that holds at the time of the clause, as in 'nobody has repaired it'.</summary>
    public static RelativeTense Perfect { get; } = new("Perfect", "PRF");
}

/// <summary>
/// Beginning or ceasing to do something, as a marker on the verb, as Russian za-pel 'started singing'.
/// A clause file says these with the verbs begin and stop, which a language with a marker for one
/// folds into the verb, as it does 'want' with a desiderative.
/// </summary>
public record Phase(string Name, string Gloss) : Grammeme(Name, Gloss)
{
    public static Phase Inceptive { get; } = new("Inceptive", "INCEP");
    public static Phase Cessative { get; } = new("Cessative", "CESS");
}

public record Mood(string Name, string Gloss) : Grammeme(Name, Gloss)
{
    public static Mood Indicative { get; } = new("Indicative", "IND");
    public static Mood Subjunctive { get; } = new("Subjunctive", "SBJV");
    public static Mood Imperative { get; } = new("Imperative", "IMP");
    /// <summary>A command in the first person, as in 'let's go' or 'let me go'.</summary>
    public static Mood Hortative { get; } = new("Hortative", "HORT");
    /// <summary>A command in the third person, as in 'let him go'.</summary>
    public static Mood Jussive { get; } = new("Jussive", "JUSS");
    /// <summary>A negative command, as in 'don't go', where a language marks it apart.</summary>
    public static Mood Prohibitive { get; } = new("Prohibitive", "PROH");
    /// <summary>A yes-no question, glossed Q as the Leipzig rules gloss a question marker.</summary>
    public static Mood Interrogative { get; } = new("Interrogative", "Q");
}

/// <summary>
/// Possibility or necessity: of a state of affairs, as a situational modal says it, or of a
/// proposition, as the speaker judges it with an epistemic one.
/// </summary>
/*
  the two are said by one marking system, as a language often shares a marker between them, as
  English must is both, so a language's markers are keyed by this. They sit at different layers,
  so what holds one names its kind
 */
public closed record Modality(string Name, string Gloss) : Grammeme(Name, Gloss);

/// <summary>
/// What's possible or necessary for a state of affairs: that its subject can do it, may do it,
/// must, or should.
/// </summary>
/*
  the Leipzig rules have no glosses for these, so they're the ones grammars commonly coin, except
  ADVS, for which there's no common one. WALS 74A counts how languages mark them
 */
public record SituationalModality(string Name, string Gloss) : Modality(Name, Gloss)
{
    /// <summary>Able to, as in 'you can swim'.</summary>
    public static SituationalModality Ability { get; } = new("Ability", "ABIL");
    /// <summary>Allowed to, as in 'you may go in the morning'.</summary>
    public static SituationalModality Permission { get; } = new("Permission", "PERM");
    /// <summary>Obliged to, as in 'you must find the key'.</summary>
    public static SituationalModality Obligation { get; } = new("Obligation", "OBLIG");
    /// <summary>Weakly obliged to, advised to, as in 'you should go' or 'you ought to go'.</summary>
    public static SituationalModality Advisability { get; } = new("Advisability", "ADVS");
}

/// <summary>
/// How sure the speaker is that a proposition is so, which judges it whole, its tense and all,
/// rather than taking the tense.
/// </summary>
public record EpistemicModality(string Name, string Gloss) : Modality(Name, Gloss)
{
    /// <summary>Possibly so, as in 'he might have left' or 'maybe it's here'.</summary>
    public static EpistemicModality Dubitative { get; } = new("Dubitative", "DUB");
    /// <summary>Surely so, as in 'he must have left' or 'she must be tired'.</summary>
    public static EpistemicModality Presumptive { get; } = new("Presumptive", "PRSM");
}

/// <summary>
/// 'Want' as a marker on the verb of what's wanted, as Japanese -tai, in a language that has no verb
/// for it.
/// </summary>
//the Leipzig rules have no gloss for it; DESID is the one grammars commonly coin. It's apart from
//Modality, since the clause format writes 'want' as a verb, not as a feature of one
public record Volition(string Name, string Gloss) : Grammeme(Name, Gloss)
{
    public static Volition Desiderative { get; } = new("Desiderative", "DESID");
}
public record Voice(string Name, string Gloss) : Grammeme(Name, Gloss)
{
    public static Voice Active { get; } = new("Active", "ACTV");
    public static Voice Passive { get; } = new("Passive", "PASS");
    /// <summary>Causing what the verb says, as Turkish -dür in öl-dür 'die-CAUS', 'kill'.</summary>
    public static Voice Causative { get; } = new("Causative", "CAUS");
    /// <summary>
    /// Kemmer's middle, a marker that's so often both a change with no cause given, as Russian
    /// dver' otkryla-s' 'the door opened', and a reflexive, as Russian -sja and Spanish se are. The
    /// Leipzig rules have no gloss for it, so it's the one grammars commonly use.
    /// </summary>
    public static Voice Middle { get; } = new("Middle", "MID");
    /// <summary>Doing to each other what the verb says, as Swahili -an- in pend-an-a 'love each other'.</summary>
    public static Voice Reciprocal { get; } = new("Reciprocal", "RECP");
    /// <summary>Doing what a transitive verb says without saying to what, as Chukchi ine- does.</summary>
    public static Voice Antipassive { get; } = new("Antipassive", "ANTIP");
}

/// <summary>
/// A causing brought about through what the causee does, as in 'made him wait', beside one
/// brought about directly, as 'fed the dogs' is, written after CAUS.
/// </summary>
//the Leipzig rules have no gloss for it, and IND is the indicative's
public record Directness(string Name, string Gloss) : Grammeme(Name, Gloss)
{
    public static Directness Indirect { get; } = new("Indirect", "INDIR");
}

public record Case(string Name, string Gloss) : Grammeme(Name, Gloss)
{
    public static Case Nominative { get; } = new("Nominative", "NOM");
    public static Case Accusative { get; } = new("Accusative", "ACC");
    public static Case Genitive { get; } = new("Genitive", "GEN");
    public static Case Dative { get; } = new("Dative", "DAT");
    public static Case Ablative { get; } = new("Ablative", "ABL");
    public static Case Vocative { get; } = new("Vocative", "VOC");
    public static Case Locative { get; } = new("Locative", "LOC");
    public static Case Instrumental { get; } = new("Instrumental", "INS");
    public static Case Comitative { get; } = new("Comitative", "COM");
    public static Case Allative { get; } = new("Allative", "ALL");
    public static Case Ergative { get; } = new("Ergative", "ERG");
    public static Case Absolutive { get; } = new("Absolutive", "ABS");
    /// <summary>The way something goes, as in 'through the forest' or 'along the river'.</summary>
    //the Leipzig rules have none; PERL is what grammars of Australian and Uralic languages use
    public static Case Perlative { get; } = new("Perlative", "PERL");
    /// <summary>Who or what something is for, as in 'made for someone' or 'for your ears'.</summary>
    public static Case Benefactive { get; } = new("Benefactive", "BEN");
    /// <summary>
    /// The plain form in a language with only peripheral cases, covering everything they don't.
    /// </summary>
    public static Case Direct { get; } = new("Direct", "DIR");
    /// <summary>
    /// What something is like, as in 'it shines like water'. It's no case of the noun paradigm here,
    /// only the gloss of a similative affix.
    /// </summary>
    public static Case Similative { get; } = new("Similative", "SIM");
}

/// <summary>
/// A role a phrase can play, which a language marks with a case, an adposition or nothing.
/// </summary>
public enum Role
{
    /*
      the subject is split in two because alignments group the core roles differently:
      nominative/accusative marks both subjects alike, while ergative/absolutive marks
      the intransitive subject like the direct object
     */
    IntransitiveSubject,
    TransitiveSubject,
    DirectObject,
    Possessor,
    Recipient,
    /*
      who feels or perceives something where the language doesn't make them the subject, as the
      dative does in Spanish me gusta 'to me pleases'. It has no place on the semantic map: a
      language marks it as it marks one of the roles that is, as Experiencers.Like says
     */
    Experiencer,
    Addressee,
    Location,
    Goal,
    Source,
    //the way something goes, as in 'through the forest', 'across the river' or 'past the mill'
    Route,
    Companion,
    Instrument,
    //who or what something is for, as in 'made for someone' or 'wax for your ears'
    Beneficiary,
    //who does what a passive verb says is done, as in 'carried by a figure'
    Agent,
    //what something is or does something like, as in 'it shines like water'. It has a marker of
    //its own, the language's Similative, rather than one from the semantic map of roles
    Similative,
    //when something happens, as in 'at night'
    Time,
    //how long it goes on, as in 'for two hundred years'. It has no place on the semantic map either:
    //a language marks it like an object, like a time, or with a word of its own
    Duration,
}

/// <summary>
/// Which core roles a language marks alike: both subjects (nominative-accusative), or the
/// intransitive subject and the object (ergative-absolutive).
/// </summary>
public enum MorphosyntacticAlignment
{
    NominativeAccusative,
    ErgativeAbsolutive,
    None
}

public record Person(string Name, string Gloss) : Grammeme(Name, Gloss)
{
    public static Person First { get; } = new("First", "1");
    public static Person Second { get; } = new("Second", "2");
    public static Person Third { get; } = new("Third", "3");
}

public record Number(string Name, string Gloss) : Grammeme(Name, Gloss)
{
    public static Number Singular { get; } = new("Singular", "SG");
    public static Number Dual { get; } = new("Dual", "DU");
    public static Number Plural { get; } = new("Plural", "PL");
    public static Number Paucal { get; } = new("Paucal", "PA");
    public static Number Collective { get; } = new("Collective", "CL");
}


/*
  there's a more general form of gender found in languages
  like Swahili, which has 20 noun classes. That will not
  be supported. Also, animacy might want to be split off
 */
public record Gender(string Name, string Gloss) : Grammeme(Name, Gloss)
{
    public static Gender Masculine { get; } = new("Masculine", "M");
    public static Gender Feminine { get; } = new("Feminine", "F");
    public static Gender Neuter { get; } = new("Neuter", "N");
    public static Gender Animate { get; } = new("Animate", "ANM");
    public static Gender Inanimate { get; } = new("Inanimate", "NANM");
}

/// <summary>
/// Whether a first person plural includes the person spoken to: 'you and I' or 'we, but not you'.
/// </summary>
//only pronouns distinguish it here
public record Clusivity(string Name, string Gloss) : Grammeme(Name, Gloss)
{
    public static Clusivity Inclusive { get; } = new("Inclusive", "INCL");
    public static Clusivity Exclusive { get; } = new("Exclusive", "EXCL");
}

/// <summary>Whether a clause is asserted or denied.</summary>
//affirmative is never marked, so it never shows in a gloss
public record Polarity(string Name, string Gloss) : Grammeme(Name, Gloss)
{
    public static Polarity Affirmative { get; } = new("Affirmative", "AFF");
    public static Polarity Negative { get; } = new("Negative", "NEG");
}

/// <summary>
/// Marks an affix as agreeing with a possessor, as in Hungarian ház-am 'house-1SG.POSS', so that it
/// isn't read as a verb's agreement.
/// </summary>
public record Possessive(string Name, string Gloss) : Grammeme(Name, Gloss)
{
    public static Possessive Possessed { get; } = new("Possessed", "POSS");
}

/// <summary>
/// Marks a subordinate clause for how it relates to the main one, glossed as converbs are: ANT for
/// one that happens before it ('after'), POST for one that happens after it ('before').
/// </summary>
public record Linkage(string Name, string Gloss) : Grammeme(Name, Gloss)
{
    public static Linkage Conditional { get; } = new("Conditional", "COND");
    public static Linkage Temporal { get; } = new("Temporal", "TEMP");
    public static Linkage Posterior { get; } = new("Posterior", "POST");
    public static Linkage Anterior { get; } = new("Anterior", "ANT");
    public static Linkage Terminative { get; } = new("Terminative", "TERM");
    public static Linkage Reason { get; } = new("Reason", "REAS");
    public static Linkage Purposive { get; } = new("Purposive", "PURP");
    /// <summary>Marks a clause as the object of a verb, as English that does.</summary>
    public static Linkage Complementizer { get; } = new("Complementizer", "COMP");
    /// <summary>Marks what someone said, word for word, as Japanese to does.</summary>
    public static Linkage Quotative { get; } = new("Quotative", "QUOT");
    /// <summary>Marks a relative clause, as English that or Mandarin de does.</summary>
    public static Linkage Relative { get; } = new("Relative", "REL");

    public static Linkage For(Subordinator subordinator) => subordinator switch
    {
        Subordinator.If => Conditional,
        Subordinator.When => Temporal,
        Subordinator.Before => Posterior,
        Subordinator.After => Anterior,
        Subordinator.Until => Terminative,
        Subordinator.Because => Reason,
        Subordinator.Purpose => Purposive,
        _ => throw new ArgumentOutOfRangeException(nameof(subordinator), subordinator, null),
    };
}

/// <summary>Marks a numeral as an ordinal, as English -th makes seventh of seven.</summary>
public record Ordinality(string Name, string Gloss) : Grammeme(Name, Gloss)
{
    public static Ordinality Ordinal { get; } = new("Ordinal", "ORD");
}

public record Definiteness(string Name, string Gloss) : Grammeme(Name, Gloss)
{
    public static Definiteness Definite { get; } = new("Definite", "DEF");
    public static Definiteness Indefinite { get; } = new("Indefinite", "NDF");
}

/// <summary>
/// How far from the speaker a demonstrative points, as 'this' and 'that' tell apart. Medial is near
/// the hearer, or neither near nor far, as Spanish ese and Japanese so- are.
/// </summary>
public record Distance(string Name, string Gloss) : Grammeme(Name, Gloss)
{
    public static Distance Proximal { get; } = new("Proximal", "PROX");
    public static Distance Medial { get; } = new("Medial", "MED");
    public static Distance Distal { get; } = new("Distal", "DIST");
    /// <summary>A demonstrative that says no distance, as French ce doesn't.</summary>
    public static Distance Neutral { get; } = new("Neutral", "DEM");
}

/// <summary>
/// What a marker makes a question word mean, as Japanese dare-ka 'who-INDF' is 'someone' and dare-mo
/// 'who-UNIV' is 'everyone'. One making it 'nobody', as Russian ni-kto, is glossed NEG.
/// </summary>
public record Quantification(string Name, string Gloss) : Grammeme(Name, Gloss)
{
    public static Quantification Existential { get; } = new("Existential", "INDF");
    /// <summary>The Leipzig rules have no gloss for it, so it's the one grammars commonly use.</summary>
    public static Quantification Universal { get; } = new("Universal", "UNIV");
}

/// <summary>How much of a property an adjective says: more of it, as English -er does.</summary>
//the plain degree is never marked, so it has no value here
public record Degree(string Name, string Gloss) : Grammeme(Name, Gloss)
{
    public static Degree Comparative { get; } = new("Comparative", "CMPR");
    /// <summary>
    /// Much of a property, as English very says. The Leipzig rules have no gloss for it, so it's the
    /// one grammars commonly use.
    /// </summary>
    public static Degree Intensive { get; } = new("Intensive", "INTS");
}

/// <summary>Marks a pronoun as the subject again, as English -self does in him-self.</summary>
public record Reflexivity(string Name, string Gloss) : Grammeme(Name, Gloss)
{
    public static Reflexivity Reflexive { get; } = new("Reflexive", "REFL");
}

/// <summary>Marks a word made from another of a different part of speech.</summary>
public record Derivation(string Name, string Gloss) : Grammeme(Name, Gloss)
{
    /// <summary>An adverb made from an adjective, as English -ly makes 'carefully'.</summary>
    public static Derivation Adverbial { get; } = new("Adverbial", "ADV");
    /// <summary>A verb of becoming made from an adjective, as Turkish -laş makes kalın-laş 'thicken'.</summary>
    public static Derivation Inchoative { get; } = new("Inchoative", "INCH");
    /// <summary>A noun for one who does what a verb says, as English -er makes 'hunter'.</summary>
    public static Derivation Agent { get; } = new("Agent", "AGT");
}

/// <summary>
/// Joins a compound's two roots and means nothing itself, as German -s- does in Liebe-s-brief
/// 'love letter', glossed LNK as grammars of compounds commonly gloss it.
/// </summary>
public record Linking(string Name, string Gloss) : Grammeme(Name, Gloss)
{
    public static Linking Linker { get; } = new("Linker", "LNK");
}

/// <summary>
/// How polite a 'you' is, as French vous is beside tu, glossed after its person and number, as in
/// 2SG.POL, or a register on the verb, as Japanese -masu is.
/// </summary>
public record Respect(string Name, string Gloss) : Grammeme(Name, Gloss)
{
    public static Respect Polite { get; } = new("Polite", "POL");
    /// <summary>A step above the polite, as Hindi āp is above tum.</summary>
    public static Respect Honorific { get; } = new("Honorific", "HON");
    /// <summary>The highest of three registers, which honors no one but says the line is put formally, as Korean -seumnida does.</summary>
    public static Respect Formal { get; } = new("Formal", "FORM");
    /// <summary>A speaker lowering themselves before their hearer, as Korean jeo is a humble 'I'.</summary>
    public static Respect Humble { get; } = new("Humble", "HUMB");
}
