namespace LanguageGenerator;

/// <summary>
/// A plain description of a language: everything Generator chose, and nothing about how.
/// </summary>
/*
  except that its word coiner can coin roots for new meanings the way Generator would have, which
  changes nothing anyone can see, and that a text's noun and verb classes make a copy of it that
  knows them
 */
public record Language
{
    public required Phonology Phonology { get; init; }
    public required Orthography Orthography { get; init; }
    public required WordCoiner WordCoiner { get; init; }
    /// <summary>The words the language has whatever a text says. Its word coiner coins a root for any other.</summary>
    public required Lexicon Lexicon { get; init; }
    /// <summary>What a text's nouns name and its verbs mean, which Generator knows nothing of.</summary>
    public required WordClasses Classes { get; init; }
    /// <summary>How each part of speech inflects.</summary>
    public required Paradigms Paradigms { get; init; }
    public required MorphologicalProfile MorphologicalProfile { get; init; }
    public required WordOrder WordOrder { get; init; }
    public required Articles Articles { get; init; }
    /// <summary>How 'this' and 'that' are said: beside a noun, standing alone, and as 'here' and 'there'.</summary>
    public required Demonstratives Demonstratives { get; init; }
    public required Indefinites Indefinites { get; init; }
    public required MorphosyntacticAlignment MorphosyntacticAlignment { get; init; }
    public required RoleRegions RoleRegions { get; init; }
    public required IReadOnlyList<Case> Cases { get; init; }
    public required IReadOnlyDictionary<Role, RoleMarker> RoleMarkers { get; init; }
    /// <summary>How the language says in, on, under and the rest, beside the role a place is in.</summary>
    public required Configurations Configurations { get; init; }
    public required PronounSystem Pronouns { get; init; }
    /// <summary>Which 'you' each hearer gets, and how a predicate agrees with a polite one.</summary>
    public required Politeness Politeness { get; init; }
    public required Negation Negation { get; init; }
    public required Predication Predication { get; init; }
    /// <summary>How the language says that something is, as in 'there is a map in the watchtower'.</summary>
    public required Existential Existential { get; init; }
    /// <summary>How the language says the verbs like be, as in 'it grows thicker' or 'you look terrible'.</summary>
    public required CopulaLikeVerbs CopulaLikeVerbs { get; init; }
    public required Experiencers Experiencers { get; init; }
    /// <summary>How the language says that someone has something, as in 'I have a book'.</summary>
    public required PredicativePossession PredicativePossession { get; init; }
    public required AdjectiveAgreement AdjectiveAgreement { get; init; }
    public required GenderSystem Genders { get; init; }
    public required NumeralSystem Numerals { get; init; }
    public required Possession Possession { get; init; }
    public required Commands Commands { get; init; }
    public required Comparison Comparison { get; init; }
    public required DegreeMarking Degree { get; init; }
    public required Similative Similative { get; init; }
    /// <summary>The word for 'very', beside the adjective.</summary>
    public required Free Intensifier { get; init; }
    /// <summary>
    /// How an adverb saying how something is done is made from an adjective: with an affix, as
    /// English -ly and Turkish -ce make them, or a word beside it, as Mandarin de follows it in
    /// man-man de 'slowly' and Japanese ni in shizuka ni 'quietly'. Null where it's the adjective
    /// itself, as German schnell is 'quick' and 'quickly'.
    /// </summary>
    public required Exponent? Manner { get; init; }
    /// <summary>How the language marks a passive verb, or null where it has no passive.</summary>
    public required Passive? Passive { get; init; }
    /// <summary>How the language says a compound, as 'watchtower': as one word, as a phrase, or as a root of its own.</summary>
    public required Compounds Compounds { get; init; }
    /// <summary>How the language makes a noun for one who does something, as 'hunter', from its verb.</summary>
    public required AgentNouns AgentNouns { get; init; }
    public required Causatives Causatives { get; init; }
    public required Reflexives Reflexives { get; init; }
    public required Antipassive? Antipassive { get; init; }
    public required Conjunctions Conjunctions { get; init; }
    public required Subordination Subordination { get; init; }
    /// <summary>How clauses are marked as objects, and quotations as what was said.</summary>
    public required Complementation Complementation { get; init; }
    /// <summary>How relative clauses are made: where they go, how their noun's role is said, and what marks them.</summary>
    public required Relativization Relativization { get; init; }
    public required Modals Modals { get; init; }
    /// <summary>How the language marks the perfect, the progressive and the habitual, and beginning and ceasing.</summary>
    public required Aspects Aspects { get; init; }
    public required Questions Questions { get; init; }

    /// <summary>
    /// The verb an aspect's auxiliary is: the language's own 'have', 'finish' or 'sit', or its copula,
    /// which for a progressive is the one that says where, as Spanish estar is, and otherwise the
    /// one that says what.
    /// </summary>
    //'have', 'finish' and 'sit' are in the vocabulary, since the grammar uses them
    public Lexeme AuxiliaryVerb(AspectMarking.Auxiliary auxiliary, Aspectual aspect) => auxiliary.Verb switch
    {
        AspectVerb.Have or AspectVerb.Finish or AspectVerb.Sit => WordCoiner.Verb(AuxiliaryMeaning(auxiliary.Verb)!),
        AspectVerb.Be => Predication.CopulaFor(locational: aspect.Value is Viewpoint viewpoint && viewpoint == Viewpoint.Progressive),
        _ => throw new ArgumentOutOfRangeException(nameof(auxiliary), auxiliary.Verb, null),
    };

    /// <summary>
    /// The meaning of the lexicon's verb for owning, which a language has where it says possession
    /// with one, and which only then says that something is or makes a perfect.
    /// </summary>
    public const string HaveMeaning = "have";

    /// <summary>The meaning of the lexicon's verb for causing, as in 'made him wait', which every language has for a causing it can't say compactly.</summary>
    public const string MakeMeaning = "make";

    /// <summary>The meaning of the lexicon's reflexive noun, as Mandarin zìjǐ 'self' is, where the language has a reflexive word of its own.</summary>
    public const string SelfMeaning = "self";

    /// <summary>The meaning of the lexicon's reciprocal noun, as English 'each other' is, where the language has a reciprocal word of its own.</summary>
    public const string EachOtherMeaning = "each.other";

    /// <summary>The meaning of the lexicon's verb an auxiliary is, or null for the copula.</summary>
    public static string? AuxiliaryMeaning(AspectVerb verb) => verb switch
    {
        AspectVerb.Have => HaveMeaning,
        AspectVerb.Finish => "finish",
        AspectVerb.Sit => "sit",
        AspectVerb.Be => null,
        _ => throw new ArgumentOutOfRangeException(nameof(verb), verb, null),
    };

    /// <summary>The meaning of the noun an agent noun is a compound with, where the language makes them so.</summary>
    public const string PersonMeaning = "person";

    /// <summary>
    /// The language's noun for a meaning: made from other words where a noun file says it's made
    /// from them and the language makes it so, as 'hunter' is hunt-AGT and 'watchtower' watch-tower,
    /// and otherwise a root of its own. A compound said as a phrase is its head, which Syntax says
    /// with its modifier.
    /// </summary>
    public Lexeme NounFor(string meaning) => Classes.FormationOf(meaning) is { } formation
        ? formation switch
        {
            Derived derived => Derive(meaning, derived),
            Compounded compounded => Compound(meaning, compounded),
        }
        : WordCoiner.Noun(meaning);

    /*
      an agent noun as the language makes them: the verb's stem in the slot the affix is built on,
      with the affix outside anything already deriving it, a compound with 'person', or a root of
      its own. A derived noun keeps nothing irregular, as Bybee finds irregularity in simple common
      words; a compound with 'person' keeps what 'person' does, as below
     */
    private Lexeme Derive(string meaning, Derived derived) => derived.Derivation == Derivation.Agent
        ? AgentNouns switch
        {
            AgentNouns.Affix agent => new(new Stem([.. agent.Marker.On(new Word([.. VerbStem(WordCoiner.Verb(derived.Base), agent.Base).Morphemes]), Reach.Root).Morphemes]), PartOfSpeech.Noun, Irregularity.None),
            AgentNouns.Compound => Joined(CompoundWords,WordCoiner.Verb(derived.Base).Root, WordCoiner.Noun(PersonMeaning)),
            AgentNouns.Own => WordCoiner.Noun(meaning),
        }
        : throw new ArgumentException($"A noun can't be made with {derived.Derivation.Name}.", nameof(derived));

    //a verb's stem in a slot: the one it keeps, or the one its conjugation builds
    private Stem VerbStem(Lexeme verb, StemSlot slot) => Paradigms.Verbs.StemOf(verb, ConjugationOf(verb), slot);

    //a compound as the language says it: one word, its head for a phrase, which needs a noun as its modifier, or a root of its own
    private Lexeme Compound(string meaning, Compounded compounded) => Compounds switch
    {
        Compounds.Words words => Joined(words, WordCoiner[compounded.Modifier.Meaning, compounded.Modifier.PartOfSpeech].Root, WordCoiner.Noun(compounded.Head)),
        Compounds.Phrases => compounded.Modifier.PartOfSpeech == PartOfSpeech.Noun ? WordCoiner.Noun(compounded.Head) : WordCoiner.Noun(meaning),
        Compounds.OwnRoots => WordCoiner.Noun(meaning),
    };

    /*
      a compound keeps what its head keeps, joined to its modifier as its plain stem is, as English
      fireman has firemen as man has men
     */
    private static Lexeme Joined(Compounds.Words words, Root modifier, Lexeme head) =>
        new(words.Join(modifier, head.Stem), PartOfSpeech.Noun,
            head.Irregularity with { Stems = [.. head.Irregularity.Stems.Select(s => s with { Stem = words.Join(modifier, s.Stem) })] });

    //the language's compounds as words, which an agent compound needs
    private Compounds.Words CompoundWords =>Compounds is Compounds.Words words ? words
        : throw new InvalidOperationException("An agent noun can only be a compound where compounds are words.");

    /// <summary>
    /// The noun that modifies a compound's head as its possessor, where the language says this
    /// noun as a phrase, as French tour de guet 'tower of watch' has guet, or null where it doesn't.
    /// </summary>
    public string? PhraseModifier(string noun) =>
        Compounds is Compounds.Phrases && Classes.FormationOf(noun) is { } formation && formation is Compounded { Modifier: { PartOfSpeech: PartOfSpeech.Noun } modifier }
            ? modifier.Meaning
            : null;

    //a noun's gender, from what it names and from its stem, as the noun file and the language make it
    public Gender? GenderOf(string noun) => Genders.Of(NounFor(noun), Classes.ClassOf(noun));

    public Gender? GenderOf(Name name) => Genders.Of(NameFor(name), Classes.ClassOf(name.Written));

    /// <summary>
    /// A noun's inflection class, its declension: the one it keeps, if any, or else the one its
    /// gender, its stem or its meaning puts it in, as the language sorts its nouns.
    /// </summary>
    public InflectionClass DeclensionOf(string noun) => NounFor(noun).Irregularity.Class ?? Paradigms.Nouns.ClassOf(NounFor(noun).Stem, GenderOf(noun));

    public InflectionClass DeclensionOf(Name name) => Paradigms.Nouns.ClassOf(NameFor(name).Stem, GenderOf(name));

    /// <summary>A verb's inflection class, its conjugation: the one it keeps, if any, or else the one its stem or its meaning puts it in.</summary>
    public InflectionClass ConjugationOf(Lexeme verb) => verb.Irregularity.Class ?? Paradigms.Verbs.ClassOf(verb.Stem, null);

    //this language, knowing what a text's nouns name, how its names are said, what its nouns are made from and what its verbs mean, as its noun and verb files say
    public Language Classified(NounList nouns, IReadOnlyDictionary<string, VerbClass> verbs) =>
        this with { Classes = Classes.With(nouns, verbs) };

    /// <summary>A name as the language says it: its pronunciation, from the text's noun file, said with the language's nearest sounds.</summary>
    public Lexeme NameFor(Name name) => new(new Stem([Phonology.NameRoot(name.Written, Classes.PronunciationOf(name.Written))]), PartOfSpeech.Noun, Irregularity.None);

    /// <summary>
    /// What the language calls itself: its word for 'people', spelled its own way and capitalized
    /// like a name.
    /// </summary>
    /*
      the plural of 'person', as Bantu is the plural of -ntu 'person' and Inuit of inuk. A language
      that doesn't mark the plural calls itself just 'person', as many do. It's read off the
      word coiner, so it's always the word the language itself would say
     */
    public string Name => Orthography.Capitalized(Endonym.Spell(Orthography));

    /// <summary>The word Name spells, for its gloss, said with the clitics its phrase leans on it, and to no one in particular.</summary>
    public RenderedWord Endonym => Phonology.RealizePhrase(Syntax.Cited(this, new General(), new NounPhrase(new Noun(PersonMeaning, [], null, new Determination.Bare(Number.Plural), null), null, new Unregarded())))
        .SelectMany(g => g.Words.Select(w => new RenderedWord(g, w))).First(w => w.Word.Root is not null);

    /// <summary>
    /// The classic three-way label, for display only, read off what the paradigms actually do.
    /// </summary>
    //analytic if markers stand alone, fusional if any marker expresses more than one category
    //(person and number together don't count, since nearly every language fuses those), or if any
    //changes the stem, as ablaut does, which is fusion of a marker with its host
    public MorphologicalType MorphologicalType =>
        MorphologicalProfile.Fusion == Fusion.Isolating ? MorphologicalType.Analytic
        : Paradigms.All.SelectMany(p => p.Slots).Any(s => s.Categories.Count(c => !(c.Is<Number>() && s.Categories.Has<Person>())) > 1
            || s.Exponents.Any(e => e.Processes.Any(p => p.Value is Ablaut or Mutation))) ? MorphologicalType.Fusional
        : MorphologicalType.Agglutinative;
}

//WALS doesn't use these labels, because they lump together properties that vary independently;
//MorphologicalProfile holds those properties
public enum MorphologicalType
{
    Analytic,
    Fusional,
    Agglutinative,
}

/// <summary>
/// Whether grammatical markers are bound to words or stand alone, or change the word's stem, as
/// ablaut does. Not to be confused with fusional morphology, which is about exponence.
/// </summary>
//WALS 20A, whose values pairing tone with another strategy count as that strategy, since tone isn't modeled
public enum Fusion
{
    Concatenative,
    //concatenative, with tense said by changing the stem's vowel as well, as Hebrew and Beja do,
    //which WALS 20A calls ablaut/concatenative
    Ablaut,
    Mixed,
    Isolating,
}

/// <summary>
/// How much of a language's inflection goes before the stem rather than after it.
/// </summary>
//WALS 26A
public enum Affixation
{
    StronglySuffixing,
    WeaklySuffixing,
    Equal,
    WeaklyPrefixing,
    StronglyPrefixing,
}

/// <summary>Which categories share a single marker.</summary>
//WALS 21A and 21B. Person and number agreement aren't here because they always do
public record Exponence(bool CaseWithNumber, bool TamWithAgreement, bool TenseWithAspect, bool CaseWithLocalization);

/// <summary>Whether third person agreement is marked at all.</summary>
//WALS 103A
public enum ThirdPersonZero
{
    None,
    //zero in the third person singular only, as in Hungarian lát 'sees'
    Singular,
    //zero throughout the third person
    All,
}

/// <summary>Which values a language leaves unmarked, expressed by no form at all.</summary>
public record ZeroMarking(bool Singular, bool CoreCase, bool Present, ThirdPersonZero ThirdPerson)
{
    /*
      whether this combination of values, all in one slot, has no form. Every value in it has to be
      one the language leaves unmarked, so a fused SG.NOM is zero only if both singular and the core
      case are, and a plural is never zero except as part of a zero third person
     */
    public bool IsZero(IReadOnlyList<Grammeme> values)
    {
        var agreement = values.Any(v => v is Person);
        var thirdPersonZero = values.Contains(Person.Third) && ThirdPerson switch
        {
            ThirdPersonZero.Singular => values.Contains(Number.Singular),
            ThirdPersonZero.All => true,
            ThirdPersonZero.None => false,
            _ => throw new InvalidOperationException($"{ThirdPerson} isn't a way to leave out the third person."),
        };
        return values.All(v => v switch
        {
            Person => thirdPersonZero,
            //number in agreement goes with the person it's fused with
            Number n => agreement ? thirdPersonZero : Singular && n == Number.Singular,
            //the case for the intransitive subject: nominative, absolutive, or direct
            Case c => CoreCase && (c == Case.Nominative || c == Case.Absolutive || c == Case.Direct),
            Tense t => Present && t == Tense.Present,
            //a noun that isn't spatial has no localization to mark
            Localization l => l == Localization.None,
            //no aspect, mood or voice value is reliably the unmarked one
            _ => false,
        });
    }

    public override string ToString()
    {
        (bool Zero, string Name)[] values = [(Singular, "SG"), (CoreCase, "core case"), (Present, "PRS"), (ThirdPerson == ThirdPersonZero.Singular, "3SG"), (ThirdPerson == ThirdPersonZero.All, "3rd person")];
        var zero = values.Where(v => v.Zero).Select(v => v.Name).ToList();
        return zero.Count == 0 ? "marks everything" : $"leaves {string.Join(", ", zero)} unmarked";
    }
}

/// <summary>
/// How a language builds words, along the dimensions typologists actually measure, and whether it
/// can mark a word by changing its first consonant, as Fula and the Celtic languages do, which
/// nobody counts.
/// </summary>
public record MorphologicalProfile(Fusion Fusion, Exponence Exponence, Affixation Affixation, ZeroMarking ZeroMarking, ProductiveReduplication Reduplication, bool InitialMutation)
{
    public override string ToString()
    {
        (bool Fused, string Name)[] pairs = [(Exponence.CaseWithNumber, "case+number"), (Exponence.TamWithAgreement, "TAM+agreement"), (Exponence.TenseWithAspect, "tense+aspect")];
        var fused = pairs.Where(p => p.Fused).Select(p => p.Name).ToList();
        return $"{Fusion}, {Affixation}, fuses {(fused.Count == 0 ? "nothing" : string.Join(", ", fused))}, {ZeroMarking}, reduplication {Reduplication}{(InitialMutation ? ", initial mutation" : "")}";
    }
}
