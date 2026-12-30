namespace LanguageGenerator;

//the person, number, gender and honor that words agree with an argument in
internal static class Agreement
{
    //the number a noun takes: its own, unless a numeral leaves it singular, as in Turkish üç kurt
    //'three wolf'
    public static Number NumberOf(Speech speech, Noun noun) =>
        noun.Determination.Amount is { Value: Cardinal } && speech.Language.Numerals.NounStaysSingular ? Number.Singular : noun.Number;

    /*
      what a verb or adjective agrees with: a noun is third person, in the number of its word, so
      that a verb is singular with 'three wolf' too, as in Hungarian. Things joined by 'and' are
      plural, or dual if there are two and the language has a dual, as Slovene's are, in the first
      person if any of them is, else the second if any is, so 'you and I' is 'we'; 'or' agrees with
      its last, as English 'either the dogs or the cat is'
     */
    public static (Person Person, Number Number) AgreementOf(Speech speech, Argument argument) => Honorified(speech, argument, Unhonored(speech, argument));

    /*
      what something honored agrees as where the language agrees with it as a plural, as Hindi
      pitā-jī ā rahe haiṁ 'father is coming' has a plural verb for one father: a third person plural,
      though its noun stays singular
     */
    private static (Person Person, Number Number) Honorified(Speech speech, Argument argument, (Person Person, Number Number) agreement) =>
        agreement.Person == Person.Third && speech.Language.Politeness.Honoring.Verb.Value is SubjectHonorific.Plural && Honored(speech, argument)
            ? (Person.Third, Number.Plural)
            : agreement;

    //what something agrees as, before any honor's plural
    public static (Person Person, Number Number) Unhonored(Speech speech, Argument argument) => argument switch
    {
        NounPhrase n => AgreementOf(speech, n.Head),
        //a polite 'you' agrees as what it's borrowed from, as vous does as a second person plural, and so do a
        //humble 'I' and an honored 'he', as 'your servant' is a third person and Hindi ve a plural
        Pronoun p when PoliteFor(speech, p) is { } polite => polite.AgreesAs(p.Number),
        Pronoun p when HumbleFor(speech, p) is { } humble => humble.AgreesAs(p.Number),
        Pronoun p when HonoredFor(speech, p) is { } honored => honored.AgreesAs(p.Number),
        Pronoun p => (p.Person, p.Number),
        ReflexivePronoun reflexive => Unhonored(speech, reflexive.Pronoun),
        DemonstrativePronoun d => (Person.Third, d.Number),
        //a part agrees as its whole does, but each of it as one, as 'each of the dogs is' does, and a count of it as that many
        Argument.Partitive { Portion.Value: Portion.Every } p => (AgreementOf(speech, p.Whole.Argument).Person, Number.Singular),
        Argument.Partitive { Portion.Value: Cardinal cardinal } p => (AgreementOf(speech, p.Whole.Argument).Person, cardinal.Number),
        Argument.Partitive p => AgreementOf(speech, p.Whole.Argument),
        QuestionWord or DemonstrativePlace => (Person.Third, Number.Singular),
        //a gap or relative pronoun agrees as its noun does, as in 'the dogs that sleep'
        Gap { Head: { } head } => AgreementOf(speech, head),
        Gap => (Person.Third, Number.Singular),
        RelativeWord word => AgreementOf(speech, word.Head),
        //a clause is agreed with as a third person singular, as English 'that he came is strange' is
        Complement or Quotation or Impersonal => (Person.Third, Number.Singular),
        Shared _ => throw new ArgumentException("A shared subject is the main clause's, which is said in its place.", nameof(argument)),
        Promoted _ => throw new ArgumentException("What a passive promotes is its subject, which is said in its place.", nameof(argument)),
        Itself or EachOther or Unspecified => throw new ArgumentException("A reflexive, a reciprocal or an unsaid object is recast before anything's said.", nameof(argument)),
        Coordination { Conjunction: Conjunction.Or } c => AgreementOf(speech, c.Items[^1]),
        Coordination c => (c.Items.Select(i => AgreementOf(speech, i).Person).MinBy(p => p == Person.First ? 0 : p == Person.Second ? 1 : 2)!,
            c.Items.Count == 2 ? Number.Dual : Number.Plural),
    };

    //an indefinite pronoun is singular, as 'everybody is here' is, and so is a name
    private static (Person Person, Number Number) AgreementOf(Speech speech, Nominal nominal) => nominal switch
    {
        Noun noun => (Person.Third, NumberOf(speech, noun)),
        IndefinitePronoun or Name => (Person.Third, Number.Singular),
    };

    /*
      the gender something agrees with: a noun's own, or a pronoun's, if the language has that gender.
      A pronoun with no gender given has none to agree with, since what it refers to isn't known
      Things joined by 'or' take their last's gender; things joined by 'and' share it if they all have
      one, and otherwise take the masculine, or the animate, as real gender systems mostly resolve them
     */
    public static Gender? GenderOf(Speech speech, Argument argument) => argument switch
    {
        NounPhrase n => GenderOf(speech, n.Head),
        //a polite 'you' whose form has a gender agrees in it, as Italian Lei is feminine
        Pronoun p when PoliteFor(speech, p) is { Gender: { } g } && speech.Language.Genders.Values.Contains(g) => g,
        Pronoun { Gender: { } g } when speech.Language.Genders.Values.Contains(g) => g,
        ReflexivePronoun reflexive => GenderOf(speech, reflexive.Pronoun),
        Argument.Partitive partitive => GenderOf(speech, partitive.Whole.Argument),
        Gap { Head: { } head } => GenderOf(speech, head),
        RelativeWord word => GenderOf(speech, word.Head),
        Coordination { Conjunction: Conjunction.Or } c => GenderOf(speech, c.Items[^1]),
        Coordination c => Resolved([.. c.Items.Select(i => GenderOf(speech, i))]),
        Pronoun or DemonstrativePronoun or QuestionWord or DemonstrativePlace or Complement or Quotation or Gap or Shared or Impersonal
            or Promoted or Itself or EachOther or Unspecified => null,
    };

    private static Gender? GenderOf(Speech speech, Nominal nominal) => nominal switch
    {
        Noun noun => speech.Language.GenderOf(noun.Meaning),
        IndefinitePronoun pronoun => speech.Language.GenderOf(pronoun.AsNoun.Meaning),
        Name name => speech.Language.GenderOf(name),
    };

    //the polite 'you' a second person pronoun is, said to this hearer, or null for the familiar one
    public static PoliteYou? PoliteFor(Speech speech, Pronoun pronoun) =>
        pronoun.Person == Person.Second ? speech.Language.Politeness.For(speech.Hearer) : null;

    //the honored 'he', 'she' or 'they' a third person is, said of someone the language honors, or null for the plain one
    public static HonoredThirds.Honored? HonoredFor(Speech speech, Pronoun pronoun) =>
        pronoun.Value is ThirdPerson third && Honors(speech, third.Regard) && speech.Language.Politeness.Honoring.Pronoun.Value is HonoredThirds.Honored honored ? honored : null;

    //the humble 'I' a first person is, said to a hearer the language honors, or null for the plain one. An
    //inclusive 'we' is never humble, since it includes the hearer, as Korean jeohui is only exclusive
    public static HumbleIs.Humble? HumbleFor(Speech speech, Pronoun pronoun) =>
        pronoun.Value is FirstPerson first && first.Clusivity != Clusivity.Inclusive ? speech.Language.Politeness.HumbleFor(speech.Hearer) : null;

    /*
      whether the language honors what an argument refers to: someone spoken of by how the speaker
      regards them, the hearer by how they stand, and the speaker never, as nothing a speaker says of
      themselves honors them. What refers back is honored as what it refers to is, things joined by
      'and' if every one of them is, which is a guess, since nobody counts what languages do with
      'the king and his soldiers', and things joined by 'or' as the last is, as they agree
     */
    public static bool Honored(Speech speech, Argument argument) => argument switch
    {
        NounPhrase phrase => Honors(speech, phrase.Regard),
        Pronoun { Value: ThirdPerson third } => Honors(speech, third.Regard),
        Pronoun { Value: SecondPerson } => speech.Hearer.Value is Particular particular && speech.Language.Politeness.Honors(particular.Standing),
        Pronoun { Value: FirstPerson } => false,
        ReflexivePronoun reflexive => Honored(speech, reflexive.Pronoun),
        Argument.Partitive partitive => Honored(speech, partitive.Whole.Argument),
        Gap { Head: { } head } => Honored(speech, head),
        Gap => false,
        RelativeWord word => Honored(speech, word.Head),
        Coordination { Conjunction: Conjunction.Or } c => Honored(speech, c.Items[^1]),
        Coordination c => c.Items.All(i => Honored(speech, i)),
        DemonstrativePronoun or QuestionWord or DemonstrativePlace or Complement or Quotation or Shared or Impersonal or Promoted or Itself or EachOther or Unspecified => false,
    };

    public static bool Honors(Speech speech, Regard regard) => regard.Value is Standing standing && speech.Language.Politeness.Honors(standing);

    /*
      the number and gender a predicate adjective takes from its subject: what agreement says, but
      with a polite 'you' in a language whose predicates agree with it by who's meant, theirs, as
      French vous êtes gentil, said to one man, is singular and masculine
     */
    //so is one with an honored 'he', and one with an honored subject a language agrees with as a plural, as
    //Hindi's predicate can be singular for one respected man
    public static (Number Number, Gender? Gender) PredicateAgreementOf(Speech speech, Argument subject)
    {
        var byMeaning = speech.Language.Politeness.PredicatesByMeaning;
        if (byMeaning && subject.Value is Pronoun pronoun && (PoliteFor(speech, pronoun) is not null || HonoredFor(speech, pronoun) is not null))
        {
            return (pronoun.Number, pronoun.Gender is { } g && speech.Language.Genders.Values.Contains(g) ? g : null);
        }
        return (byMeaning ? Unhonored(speech, subject).Number : AgreementOf(speech, subject).Number, GenderOf(speech, subject));
    }

    private static Gender? Resolved(IReadOnlyList<Gender?> genders) =>
        genders.Distinct().Count() == 1 ? genders[0]
        : genders.Contains(Gender.Masculine) ? Gender.Masculine
        : genders.Contains(Gender.Animate) ? Gender.Animate
        : genders.FirstOrDefault(g => g is not null);

    /*
      an adjective agreeing with a noun: it takes the noun's markers for these features, but only its
      affixes, since a particle belongs to the phrase and is said once, and a marker for its gender.
      It copies or changes its stem as a noun of its declension would, as Tagalog maganda
      'beautiful' has magaganda and Arabic kabīr 'big' has kibār.
      It's in a declension of its own, by its stem or its meaning, or the one its gender is in where
      declensions follow gender, as Latin bon-us is second declension and bon-a first. Its zero
      markers go unglossed, since the noun's gloss already shows them
     */
    public static Word AgreeingAdjective(Speech speech, Lexeme adjective, IReadOnlyList<Grammeme> features, Gender? gender)
    {
        var nouns = speech.Language.Paradigms.Nouns;
        var inflected = nouns.Inflect(adjective with { PartOfSpeech = PartOfSpeech.Noun }, nouns.ClassOf(adjective.Stem, gender), features);
        var word = inflected.First(w => w.Root is not null) with { Covert = null };
        return gender is null ? word : speech.Language.Genders.Agree(word, gender, nextToRoot: true);
    }
}
