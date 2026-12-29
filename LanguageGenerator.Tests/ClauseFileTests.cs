using static LanguageGenerator.Tests.Phrases;
using static LanguageGenerator.Tests.Clauses;
namespace LanguageGenerator.Tests;

public class ClauseFileTests
{
    private static ClauseFile.Entry Single(string text) => Assert.Single(ClauseFile.Parse(text));

    //the clause an entry says, which most of these tests expect to be a verb's
    private static Clause Verbal(ClauseFile.Entry entry) => Assert.IsType<Clause>(Stated(entry.Utterance).Value);

    private static ClauseFormatException Error(string text) => Assert.Throws<ClauseFormatException>(() => ClauseFile.Parse(text));

    [Fact]
    public void Parse_Command_NeedsNoSubject()
    {
        var entry = Single("drink the wine\n  drink.IMP  object:wine  location:house  hearer:below.close");

        Assert.Equal(Told(new Event(new Doing("drink", BareNoun("wine", Number.Singular)), (Pronoun)new SecondPerson(Number.Singular, null), [new(Role.Location, BareNoun("house", Number.Singular), Configuration.At)], []), false), Stated(entry.Utterance).Value);
    }

    [Fact]
    public void Parse_NegativeCommand_IsNegative()
    {
        Assert.Equal(Told(new Event(new Doing("go", null), (Pronoun)new SecondPerson(Number.Singular, null), [], []), true), Stated(Single("don't go\n  go.IMP.NEG  hearer:below.close").Utterance).Value);
    }

    [Fact]
    public void Parse_CommandToSeveralPeople_TakesTheirNumber()
    {
        Assert.Equal(Told(new Event(new Doing("go", null), (Pronoun)new SecondPerson(Number.Plural, null), [], []), false), Stated(Single("go, all of you\n  go.IMP  subject:2PL  hearer:below.close").Utterance).Value);
    }

    [Fact]
    public void Parse_CommandToAnyoneElse_HasThemDoIt()
    {
        Assert.Equal(Told(new Event(new Doing("go", null), (Pronoun)new FirstPerson(Number.Plural, Clusivity.Inclusive, null), [], []), false),
            Stated(Single("let's go\n  go.IMP  subject:1PL.INCL  hearer:below.close").Utterance).Value);
        Assert.Equal(Told(new Event(new Doing("sleep", null), new NounPhrase(new Noun("dog", [], null, new Determination.Definite(null, Number.Singular), null), null, new Unregarded()), [], []), true),
            Stated(Single("don't let the dog sleep\n  sleep.IMP.NEG  subject:dog.DEF  hearer:below.close").Utterance).Value);
    }

    [Fact]
    public void Parse_CommandToAWoman_KeepsHerGender()
    {
        Assert.Equal(Told(new Event(new Doing("go", null), (Pronoun)new SecondPerson(Number.Singular, Gender.Feminine), [], []), false),
            Stated(Single("go\n  go.IMP  subject:2SG.F  hearer:below.close").Utterance).Value);
    }

    [Theory]
    [InlineData("go.IMP.PST  hearer:below.close", "no tense or aspect")]
    [InlineData("go.IMP.PFV  hearer:below.close", "no tense or aspect")]
    [InlineData("go.IMP.IMP  hearer:below.close", "more than one mood")]
    [InlineData("go.IMP.NEG.NEG  hearer:below.close", "A command takes one NEG yet")]
    [InlineData("be.IMP  hearer:below.close", "be needs a noun:, an adjective:, a location: or a like:")]
    [InlineData("be.IMP  object:fool  hearer:below.close", "be has no object")]
    [InlineData("go.IMP  noun:fool  hearer:below.close", "Only be and the verbs like it")]
    [InlineData("go.PROH  hearer:below.close", "go.IMP.NEG")]
    [InlineData("go.SBJV  subject:dog  hearer:below.close", "can't take SBJV")]
    public void Parse_BadCommand_SaysWhatsWrong(string gloss, string message)
    {
        Assert.Contains(message, Error($"go\n  {gloss}").Message);
    }

    [Fact]
    public void Parse_Hearer_SaysHowTheyStandOrThatItsNoOneInParticular()
    {
        Assert.Equal(new Particular(new Standing(Power.Below, SocialDistance.Distant), null), Assert.IsType<Message>(Line("sleep  subject:dog  hearer:below.distant").Value).Hearer.Value);
        Assert.IsType<General>(Assert.IsType<Message>(Line("label:item  noun:key  hearer:general").Value).Hearer.Value);
    }

    [Fact]
    public void Parse_HearerCalled_IsWhoTheLineCalls()
    {
        //who's called is regarded as the hearer stands
        var above = new Standing(Power.Above, SocialDistance.Close);
        var equal = new Standing(Power.Equal, SocialDistance.Distant);

        Assert.Equal(new Particular(above, BareNoun("marta", Number.Singular) with { Regard = above }), Assert.IsType<Message>(Line("sleep  subject:dog  addressee:marta  hearer:above.close").Value).Hearer.Value);
        Assert.Equal(new Call(BareNoun("marta", Number.Singular) with { Regard = equal }, equal), Line("addressee:marta  hearer:equal.distant").Value);
    }

    [Fact]
    public void Parse_Quote_HasAHearerOfItsOwn()
    {
        var said = Assert.IsType<Message>(Line("say  subject:3SG.F  quote:[be  subject:2SG  adjective:late  hearer:below.distant]  hearer:equal.distant").Value);
        var saying = Assert.IsType<Doing>(Assert.IsType<Clause>(Stated(said).Value).Event.Predicate.Value);
        var quote = Assert.IsType<Quotation>(saying.Object!.Value.Value);

        Assert.Equal(new Particular(new Standing(Power.Equal, SocialDistance.Distant), null), said.Hearer.Value);
        Assert.Equal(new Particular(new Standing(Power.Below, SocialDistance.Distant), null), Assert.IsType<Message>(quote.Utterance.Value).Hearer.Value);
    }

    [Theory]
    [InlineData("sleep  subject:dog", "Every line says who it's said to")]
    [InlineData("noun:key", "Every line says who it's said to")]
    [InlineData("say  subject:3SG.F  quote:[sleep  subject:dog]  hearer:general", "Every line says who it's said to")]
    [InlineData("sleep  subject:dog  hearer:high.far", "isn't a hearer")]
    [InlineData("sleep  subject:dog  hearer:above", "isn't a hearer")]
    [InlineData("sleep  subject:dog  addressee:marta  hearer:general", "not general")]
    [InlineData("sleep  subject:dog  hearer:general  hearer:general", "more than one hearer")]
    [InlineData("hearer:general", "hearer: alone says nothing")]
    [InlineData("sleep  subject:dog  hearer:general\n  when  wake  subject:cat  hearer:general", "in the main clause")]
    public void Parse_BadHearers_SayWhy(string gloss, string message)
    {
        Assert.Contains(message, Error($"x\n  {gloss}").Message);
    }

    [Fact]
    public void Parse_VerbWithoutImperative_StillNeedsASubject()
    {
        Assert.Contains("needs a subject", Error("go\n  go  hearer:below.close").Message);
    }

    [Fact]
    public void Parse_TransitiveClause_ReadsEveryPart()
    {
        var entry = Single("the dog saw the cats\n  see.PST.PFV  subject:dog  object:cat.PL  hearer:below.close\n");

        Assert.Equal("the dog saw the cats", entry.Translation);
        Assert.Equal(Declared(new Event(new Doing("see", BareNoun("cat", Number.Plural)), BareNoun("dog", Number.Singular), [], []), Tense.Past, Viewpoint.Perfective, false), Verbal(entry));
        Assert.Equal(2, entry.Line);
    }

    [Fact]
    public void Parse_Obliques_KeepTheirRolesInTheOrderGiven()
    {
        var clause = Verbal(Single("we went from the village to the river with you\n  walk.PST  source:village  subject:1PL  goal:(river big)  companion:2SG  hearer:below.close"));

        Assert.Equal(Declared(new Event(new Doing("walk", null), (Pronoun)new FirstPerson(Number.Plural, null, null), [
            new(Role.Source, BareNoun("village", Number.Singular), Configuration.At),
            new(Role.Goal, new NounPhrase(new Noun("river", [new("big", null)], null, new Determination.Bare(Number.Singular), null), null, new Unregarded()), Configuration.At),
            new(Role.Companion, (Pronoun)new SecondPerson(Number.Singular, null), Configuration.At),
        ], []), Tense.Past, null, false), clause);
        Assert.NotEqual(clause.WithEvent(e => e with { Obliques = [.. clause.Event.Obliques.Reverse()] }), clause);
    }

    [Theory]
    [InlineData("recipient", Role.Recipient)]
    [InlineData("location", Role.Location)]
    [InlineData("goal", Role.Goal)]
    [InlineData("source", Role.Source)]
    [InlineData("companion", Role.Companion)]
    [InlineData("instrument", Role.Instrument)]
    [InlineData("beneficiary", Role.Beneficiary)]
    public void Parse_ObliqueRole_IsTheRoleOfThatName(string name, Role role)
    {
        Assert.Equal(role, Assert.Single(Verbal(Single($"x\n  see subject:dog object:cat {name}:stone  hearer:below.close")).Event.Obliques).Role);
    }

    [Fact]
    public void Parse_Possessor_IsANounOrPronounInsideThePhrase()
    {
        var clause = Verbal(Single("the king's old dogs saw her cat\n  see.PST  subject:(dog.PL old(aged) possessor:king)  object:(cat possessor:3SG.F)  hearer:below.close"));

        Assert.Equal(new NounPhrase(new Noun("dog", [new("old(aged)", null)], null, new Determination.Definite(null, Number.Plural), BareNoun("king", Number.Singular)), null, new Unregarded()), clause.Event.Subject.Value);
        Assert.Equal(new NounPhrase(new Noun("cat", [], null, new Determination.Definite(null, Number.Singular), (Pronoun)new ThirdPerson(Number.Singular, Gender.Feminine, new Unregarded())), null, new Unregarded()), PredicateOf<Doing>(clause).Object.GetValueOrDefault().Value);
        Assert.NotEqual(new NounPhrase(new Noun("cat", [], null, new Determination.Definite(null, Number.Singular), BareNoun("king", Number.Singular)), null, new Unregarded()), PredicateOf<Doing>(clause).Object.GetValueOrDefault().Value);
    }

    [Theory]
    [InlineData("(wolf 1)", 1, "Singular")]
    [InlineData("(wolf 2)", 2, "Dual")]
    [InlineData("(wolf 3 gray)", 3, "Paucal")]
    [InlineData("(wolf big 12)", 12, "Plural")]
    [InlineData("(wolf.DU 2)", 2, "Dual")]
    public void Parse_Number_CountsTheNounAndGivesItANumber(string phrase, int count, string number)
    {
        var subject = NounOf(Verbal(Single($"x\n  sleep subject:{phrase}  hearer:below.close")).Event.Subject);

        Assert.Equal(new Cardinal(count), subject.Determination.Amount?.Value);
        Assert.Equal(number, subject.Number.Name);
    }

    [Theory]
    [InlineData("x\n  sleep subject:(wolf three)  hearer:below.close", "Write numbers in digits")]
    [InlineData("x\n  see  subject:1SG  object:subject:cat  hearer:below.close", "'subject:cat' isn't a word")]
    [InlineData("x\n  see  subject:1SG  object:3  hearer:below.close", "'3' isn't a word")]
    [InlineData("x\n  see  subject:1SG  object:cat-.PL  hearer:below.close", "'cat-' isn't a word")]
    [InlineData("x\n  see  subject:1SG  object:da:y(not-night)  hearer:below.close", "'da:y' isn't a word")]
    [InlineData("x\n  see  subject:1SG  object:(cat big,)  hearer:below.close", "'big,' isn't a word")]
    [InlineData("x\n  see!  subject:1SG  hearer:below.close", "'see!' isn't a word")]
    [InlineData("x\n  see  subject:1SG  time:now?  hearer:below.close", "'now?' isn't a word")]
    [InlineData("x\n  interjection:oh!  hearer:below.close", "'oh!' isn't a word")]
    [InlineData("x\n  sleep subject:(wolf 2 3)  hearer:below.close", "more than one number")]
    [InlineData("x\n  sleep subject:(wolf 0)  hearer:below.close", "from 1 to 999")]
    [InlineData("x\n  sleep subject:(wolf 1000)  hearer:below.close", "from 1 to 999")]
    [InlineData("x\n  sleep subject:(wolf.PL 2)  hearer:below.close", "2 makes 'wolf' DU")]
    [InlineData("x\n  sleep subject:(wolf.NDF 2)  hearer:below.close", "NDF is one")]
    public void Parse_BadNumbers_SayWhy(string text, string message)
    {
        Assert.Contains(message, Error(text).Message);
    }

    [Theory]
    [InlineData("dog.DEF", "Definite")]
    [InlineData("dog.NDF", "Indefinite")]
    [InlineData("(dog.DEF big 3)", "Definite")]
    [InlineData("dog", "Bare")]
    [InlineData("(dog possessor:1SG)", "Definite")]
    [InlineData("(dog.NDF possessor:1SG)", "Indefinite")]
    public void Parse_Definiteness_IsItsDetermination(string phrase, string determination)
    {
        var subject = NounOf(Verbal(Single($"x\n  sleep subject:{phrase}  hearer:below.close")).Event.Subject);

        Assert.Equal(determination, subject.Determination.Value!.GetType().Name);
    }

    [Theory]
    [InlineData("dog.DEF.NDF", "either DEF or NDF")]
    [InlineData("dog.PL.NDF", "NDF is one")]
    public void Parse_BadDefiniteness_SaysWhy(string phrase, string message) =>
        Assert.Contains(message, Error($"x\n  sleep subject:{phrase}  hearer:below.close").Message);

    [Theory]
    [InlineData("(door 2nd)", 2, "Singular")]
    [InlineData("(door.PL 3rd old(aged))", 3, "Plural")]
    [InlineData("(door 21st)", 21, "Singular")]
    public void Parse_Ordinal_LeavesTheNounsNumberAlone(string phrase, int ordinal, string number)
    {
        var subject = NounOf(Verbal(Single($"x\n  sleep subject:{phrase}  hearer:below.close")).Event.Subject);

        Assert.Equal(ordinal, subject.Ordinal);
        Assert.IsNotType<Cardinal>(subject.Determination.Amount?.Value);
        Assert.Equal(number, subject.Number.Name);
    }

    [Fact]
    public void Parse_OrdinalAndNumber_BothCount()
    {
        var subject = NounOf(Verbal(Single("x\n  sleep subject:(wolf 1st 3)  hearer:below.close")).Event.Subject);

        Assert.Equal((1, (object)new Cardinal(3)), (subject.Ordinal, subject.Determination.Amount?.Value));
    }

    [Theory]
    [InlineData("x\n  sleep subject:(wolf third)  hearer:below.close", "Write ordinals in digits")]
    [InlineData("x\n  sleep subject:(wolf 1st 2nd)  hearer:below.close", "more than one ordinal")]
    [InlineData("x\n  sleep subject:(wolf 0th)  hearer:below.close", "from 1st to 999th")]
    [InlineData("x\n  sleep subject:(wolf 1000th)  hearer:below.close", "from 1st to 999th")]
    public void Parse_BadOrdinals_SayWhy(string text, string message)
    {
        Assert.Contains(message, Error(text).Message);
    }

    [Fact]
    public void Parse_NegativeVerb_NegatesTheClause()
    {
        Assert.True(Verbal(Single("the dog didn't sleep\n  sleep.PST.NEG subject:dog  hearer:below.close")).StateOfAffairs.Value is Negated);
        Assert.False(Verbal(Single("the dog slept\n  sleep.PST subject:dog  hearer:below.close")).StateOfAffairs.Value is Negated);
    }

    [Fact]
    public void Parse_Be_IsACopularClause()
    {
        Assert.Equal(Declared(new Event(new Being(new Adjective("locked", null), new Plain()), BareNoun("gate", Number.Singular), [], []), Tense.Past, null, false),
            Stated(Single("the gate was locked\n  be.PST subject:gate adjective:locked  hearer:below.close").Utterance).Value);
        Assert.Equal(Declared(new Event(new Being(BareNoun("fool", Number.Plural), new Plain()), (Pronoun)new SecondPerson(Number.Plural, null), [], []), Tense.Present, null, true),
            Stated(Single("you aren't fools\n  be.NEG subject:2PL noun:fool.PL  hearer:below.close").Utterance).Value);
    }

    [Fact]
    public void Parse_BeWithALocation_SaysWhereItsSubjectIs()
    {
        Assert.Equal(Declared(new Event(new Being(new Oblique(Role.Location, new NounPhrase(new Noun("house", [new("big", null)], null, new Determination.Bare(Number.Singular), null), null, new Unregarded()), Configuration.At), new Plain()), BareNoun("dog", Number.Singular), [], []), Tense.Past, null, true),
            Stated(Single("the dog wasn't in the big house\n  be.PST.NEG location:(house big) subject:dog  hearer:below.close").Utterance).Value);
    }

    [Theory]
    [InlineData("x\n  be subject:dog  hearer:below.close","be needs a noun:, an adjective:, a location: or a like:")]
    [InlineData("x\n  be subject:dog noun:cat location:house  hearer:below.close", "be says one thing of its subject")]
    [InlineData("x\n  be subject:dog location:house adjective:big  hearer:below.close", "be says one thing of its subject")]
    [InlineData("x\n  be subject:dog object:cat  hearer:below.close", "be has no object")]
    [InlineData("x\n  be subject:dog noun:cat adjective:big  hearer:below.close", "more than one noun or adjective")]
    [InlineData("x\n  be subject:dog noun:1SG  hearer:below.close", "has to be a noun, not a pronoun")]
    [InlineData("x\n  be subject:dog adjective:big.PL  hearer:below.close", "adjectives have no features but CMPR and INTS yet")]
    [InlineData("x\n  sleep subject:dog adjective:big  hearer:below.close", "Only be and the verbs like it")]
    public void Parse_CopulaMistakes_SayWhat(string text, string message)
    {
        Assert.Contains(message, Error(text).Message);
    }

    [Fact]
    public void Parse_Exist_SaysThatItsSubjectIs_AndWhere()
    {
        Assert.Equal(Declared(new Event(new Existing(new Oblique(Role.Location, BareNoun("house", Number.Singular), Configuration.In)), BareNoun("dog", Number.Singular), [], []), Tense.Past, null, true),
            Stated(Single("there wasn't a dog in the house\n  exist.PST.NEG  subject:dog  location.in:house  hearer:below.close").Utterance).Value);
        Assert.Equal(Declared(new Event(new Existing(null), BareNoun("village", Number.Singular), [], []), Tense.Present, null, false),
            Stated(Single("the village exists\n  exist  subject:village  hearer:below.close").Utterance).Value);
    }

    [Fact]
    public void Parse_Exist_KeepsWhenButNotOtherObliques()
    {
        var clause = Verbal(Single("there was a dog in the house at night\n  exist.PST  subject:dog  location:house  time:night  hearer:below.close"));

        Assert.Equal(Role.Time, Assert.Single(clause.Event.Obliques).Role);
        Assert.Equal(Role.Location, PredicateOf<Existing>(clause).Location!.Role);
    }

    [Theory]
    [InlineData("x\n  exist subject:dog object:cat  hearer:below.close", "what's there is its subject")]
    [InlineData("x\n  exist subject:dog noun:cat  hearer:below.close", "what's there is its subject")]
    [InlineData("x\n  exist subject:dog adjective:big  hearer:below.close", "what's there is its subject")]
    [InlineData("x\n  exist subject:dog goal:house  hearer:below.close", "exist can't take a goal yet")]
    [InlineData("x\n  exist subject:dog like:cat  hearer:below.close", "exist can't take")]
    [InlineData("x\n  exist.PASS subject:dog  hearer:below.close", "exist can't be passive")]
    [InlineData("x\n  exist.IMP subject:dog  hearer:below.close", "let there be light")]
    public void Parse_ExistMistakes_SayWhat(string text, string message)
    {
        Assert.Contains(message, Error(text).Message);
    }

    [Fact]
    public void Parse_Have_SaysWhatItsSubjectHas_KeepingWhen()
    {
        var clause = Verbal(Single("the woman had no bread at night\n  have.PST.NEG  subject:woman  object:bread  time:night  hearer:below.close"));

        Assert.Equal(BareNoun("woman", Number.Singular), clause.Event.Subject.Value);
        Assert.Equal(BareNoun("bread", Number.Singular), PredicateOf<Having>(clause).Possessed.Value);
        Assert.Equal(Role.Time, Assert.Single(clause.Event.Obliques).Role);
    }

    [Theory]
    [InlineData("x\n  have subject:dog  hearer:below.close", "have says what its subject has")]
    [InlineData("x\n  have subject:dog object:UNSP  hearer:below.close", "have says what its subject has")]
    [InlineData("x\n  have subject:dog object:[that  sleep  subject:cat]  hearer:below.close", "have says what its subject has")]
    [InlineData("x\n  have subject:dog noun:cat  hearer:below.close", "Only be and the verbs like it")]
    [InlineData("x\n  have subject:dog object:cat location:house  hearer:below.close", "have can't take a location yet")]
    [InlineData("x\n  have.PASS subject:dog  hearer:below.close", "have can't be passive")]
    [InlineData("x\n  have.IMP object:bread  hearer:below.close", "A command can't say what someone has yet")]
    public void Parse_HaveMistakes_SayWhat(string text, string message)
    {
        Assert.Contains(message, Error(text).Message);
    }

    [Fact]
    public void Parse_NounWithAdjectives_KeepsThemInOrder()
    {
        var clause = Verbal(Single("the big old dogs saw the cat\n  see.PST  subject:(dog.PL big old(aged))  object:(cat)  hearer:below.close"));

        Assert.Equal(new NounPhrase(new Noun("dog", [new("big", null), new("old(aged)", null)], null, new Determination.Bare(Number.Plural), null), null, new Unregarded()), clause.Event.Subject.Value);
        Assert.Equal(BareNoun("cat", Number.Singular), PredicateOf<Doing>(clause).Object!.Value.Value);
    }

    [Theory]
    [InlineData("x\n  sleep subject:(dog big", "isn't closed")]
    [InlineData("x\n  sleep subject:dog big)  hearer:below.close", "without a ( before it")]
    [InlineData("x\n  sleep subject:(dog (big))  hearer:below.close", "Only a possessor")]
    [InlineData("x\n  sleep subject:()  hearer:below.close", "needs a noun")]
    [InlineData("x\n  sleep subject:(1SG big)  hearer:below.close", "a pronoun goes in parentheses only with its standing:")]
    [InlineData("x\n  sleep subject:(cat owner:king)  hearer:below.close", "can't have an owner yet")]
    [InlineData("x\n  sleep subject:(cat possessor:king possessor:queen)  hearer:below.close", "more than one possessor")]
    [InlineData("x\n  sleep subject:cat possessor:king  hearer:below.close", "goes inside its noun's parentheses")]
    [InlineData("x\n  sleep subject:(dog big.PL)  hearer:below.close", "adjectives have no features but CMPR and INTS yet")]
    [InlineData("x\n  sleep subject:(dog.ACC big)  hearer:below.close", "case comes from its role")]
    public void Parse_NounPhraseMistakes_SayWhat(string text, string message)
    {
        Assert.Contains(message, Error(text).Message);
    }

    [Fact]
    public void Parse_Standing_IsHowTheSpeakerRegardsWhoeverItIs()
    {
        var king = Verbal(Single("the king sleeps\n  sleep  subject:(king.DEF standing:above.distant)  hearer:below.close")).Event.Subject.Value;
        var she = Verbal(Single("she sleeps\n  sleep  subject:(3SG.F standing:equal.close)  hearer:below.close")).Event.Subject.Value;
        var house = Verbal(Single("I see the king's house\n  see  subject:1SG  object:(house.DEF possessor:(king.DEF standing:above.distant))  hearer:below.close"));

        Assert.Equal(new Standing(Power.Above, SocialDistance.Distant), Assert.IsType<NounPhrase>(king).Regard.Value);
        Assert.Equal((Pronoun)new ThirdPerson(Number.Singular, Gender.Feminine, new Standing(Power.Equal, SocialDistance.Close)), she);
        Assert.Equal(new Standing(Power.Above, SocialDistance.Distant), Assert.IsType<NounPhrase>(NounOf(PredicateOf<Doing>(house).Object!.Value).Possessor!.Value.Value).Regard.Value);
    }

    [Fact]
    public void Parse_NoStanding_IsUnregarded()
    {
        var dog = Verbal(Single("the dog sleeps\n  sleep  subject:dog.DEF  hearer:below.close")).Event.Subject.Value;

        Assert.IsType<Unregarded>(Assert.IsType<NounPhrase>(dog).Regard.Value);
    }

    [Theory]
    [InlineData("x\n  sleep subject:(1SG standing:above.close)  hearer:below.close", "the speaker never stands some way to themselves")]
    [InlineData("x\n  sleep subject:(2SG standing:above.close)  hearer:below.close", "as the line's hearer: says")]
    [InlineData("x\n  sleep subject:(3SG)  hearer:below.close", "only with its standing:")]
    [InlineData("x\n  sleep subject:(3SG standing:above.close big)  hearer:below.close", "only with its standing:")]
    [InlineData("x\n  sleep subject:dog  addressee:(marta standing:above.close)  hearer:above.close", "takes no standing: of its own")]
    [InlineData("x\n  sleep subject:(king standing:above.close standing:below.close)  hearer:below.close", "more than one standing")]
    [InlineData("x\n  sleep subject:(king standing:high)  hearer:below.close", "isn't a standing")]
    [InlineData("x\n  sleep subject:king  standing:above.close  hearer:below.close", "goes inside the parentheses")]
    public void Parse_StandingMistakes_SayWhat(string text, string message)
    {
        Assert.Contains(message, Error(text).Message);
    }

    [Fact]
    public void Parse_PossessorOfAPossessor_Nests()
    {
        var subject = NounOf(Verbal(Single("my sister's son came home\n  walk.PST  subject:(son possessor:(sister possessor:1SG))  hearer:below.close")).Event.Subject);

        var sister = NounOf(subject.Possessor!.Value);
        Assert.Equal("sister", sister.Meaning);
        Assert.Equal((Pronoun)new FirstPerson(Number.Singular, null, null), sister.Possessor!.Value.Value);
    }

    [Fact]
    public void Parse_FeaturesLeftOut_AreTheUnmarkedValues()
    {
        var entry = Single("the bird sleeps\n  sleep subject:bird  hearer:below.close");

        Assert.Equal(Declared(new Event(new Doing("sleep", null), BareNoun("bird", Number.Singular), [], []), Tense.Present, null, false), Verbal(entry));
    }

    [Fact]
    public void Parse_RolesInAnyOrder_MeanTheSame()
    {
        Assert.Equal(Verbal(Single("x\n  see subject:dog object:cat  hearer:below.close")), Verbal(Single("x\n  see object:cat subject:dog  hearer:below.close")));
    }

    [Fact]
    public void Parse_CommentsBlankLinesAndWindowsLineEndings_AreSkipped()
    {
        var entries = ClauseFile.Parse("# a scene\r\n\r\nthe dog sleeps\r\n  # not this\r\n  sleep subject:dog  hearer:below.close\r\n\r\nthe cat sleeps\r\n\tsleep subject:cat  hearer:below.close\r\n");

        Assert.Equal(["dog", "cat"], entries.Select(e => Verbal(e).Event.Subject.Value is NounPhrase { Head.Value: Noun n } ? n.Meaning : null));
    }

    [Theory]
    [InlineData("the dog sleeps\n", 1, "needs an indented clause")]
    [InlineData("the dog sleeps\nthe cat sleeps\n  sleep subject:cat  hearer:below.close", 1, "needs an indented clause")]
    [InlineData("  sleep subject:dog", 1, "on an unindented line above it")]
    [InlineData("x\n  sleep object:dog  hearer:below.close", 2, "needs a subject")]
    [InlineData("x\n  subject:dog sleep  hearer:below.close", 2, "starts with its verb")]
    [InlineData("x\n  sleep dog  hearer:below.close", 2, "needs a role")]
    [InlineData("x\n  sleep subject:dog subject:cat  hearer:below.close", 2, "more than one subject")]
    [InlineData("x\n  sleep patient:dog  hearer:below.close", 2, "'patient' isn't a role")]
    [InlineData("x\n  sleep agent:dog  hearer:below.close", 2, "Only a passive verb takes an agent:")]
    [InlineData("x\n  walk subject:dog goal:house goal:tree  hearer:below.close", 2, "more than one goal")]
    [InlineData("x\n  be subject:dog goal:house  hearer:below.close", 2, "be can't take a goal yet")]
    [InlineData("x\n  sleep subject:dog location:house.ACC  hearer:below.close", 2, "case comes from its role")]
    [InlineData("x\n  sleep.PST.FUT subject:dog  hearer:below.close", 2, "more than one tense")]
    [InlineData("x\n  sleep.PL subject:dog  hearer:below.close", 2, "agrees with its subject")]
    [InlineData("x\n  sleep.SBJV subject:dog  hearer:below.close", 2, "only tense, aspect, polarity, the imperative, Q for a question, the passive, CAUS for a causing and the modals")]
    [InlineData("x\n  sleep.PST.FUT subject:dog  hearer:below.close", 2, "more than one tense")]
    [InlineData("x\n  sleep subject:dog.NEG  hearer:below.close", 2, "the verb that's negated")]
    [InlineData("x\n  sleep subject:dog.ACC  hearer:below.close", 2, "case comes from its role")]
    [InlineData("x\n  sleep subject:dog.SG.PL  hearer:below.close", 2, "more than one number")]
    [InlineData("x\n  sleep subject:.PL  hearer:below.close", 2, "needs a word")]
    public void Parse_Mistakes_SayWhatAndWhere(string text, int line, string message)
    {
        var error = Error(text);

        Assert.Equal(line, error.Line);
        Assert.Contains(message, error.Message);
        Assert.StartsWith($"Line {line}:", error.Message);
    }

    [Fact]
    public void Parse_Pronouns_ArePersonAndNumber()
    {
        var entry = Single("we see you\n  see subject:1PL.INCL object:2SG  hearer:below.close");

        Assert.Equal((Pronoun)new FirstPerson(Number.Plural, Clusivity.Inclusive, null), Verbal(entry).Event.Subject.Value);
        Assert.Equal((Pronoun)new SecondPerson(Number.Singular, null), PredicateOf<Doing>(Verbal(entry)).Object!.Value.Value);
    }

    [Theory]
    [InlineData("x\n  sleep subject:3PL.INCL  hearer:below.close", "only 'we' includes or excludes")]
    [InlineData("x\n  sleep subject:1SG.EXCL  hearer:below.close", "only 'we' includes or excludes")]
    [InlineData("x\n  sleep subject:1PL.INCL.EXCL  hearer:below.close", "more than one clusivity")]
    [InlineData("x\n  sleep subject:1SG.NOM  hearer:below.close", "a pronoun's case comes from its role")]
    [InlineData("x\n  sleep subject:3SG.DEF  hearer:below.close", "pronouns have only person, number, clusivity and gender")]
    [InlineData("x\n  sleep subject:3SG.ANM  hearer:below.close", "a pronoun's gender is masculine, feminine or neuter")]
    [InlineData("x\n  sleep subject:3SG.M.F  hearer:below.close", "more than one gender")]
    public void Parse_PronounMistakes_SayWhat(string text, string message)
    {
        Assert.Contains(message, Error(text).Message);
    }

    [Fact]
    public void Parse_GenderedPronoun_KeepsItsGender()
    {
        Assert.Equal((Pronoun)new ThirdPerson(Number.Singular, Gender.Feminine, new Unregarded()), Verbal(Single("she sleeps\n  sleep subject:3SG.F  hearer:below.close")).Event.Subject.Value);
    }

    [Theory]
    [InlineData("PAST", "PST")]
    [InlineData("pst", "PST")]
    [InlineData("PERF", "PFV")]
    [InlineData("plural", "PL")]
    public void Parse_UnknownGloss_SuggestsTheOneMeant(string gloss, string suggested)
    {
        var error = Error($"x\n  sleep.{gloss} subject:dog  hearer:below.close");

        Assert.Contains($"'{gloss}' isn't a gloss. Did you mean {suggested}", error.Message);
    }

    [Fact]
    public void Parse_EveryGlossTheGeneratorPrints_CanBeWritten()
    {
        //the input vocabulary is the output's: any tense, aspect or number a paradigm uses reads back
        var values = GeneratedLanguages.Sample.SelectMany(l => l.Paradigms.All).SelectMany(p => p.Categories)
            .Where(c => c.Is<Tense>() || c.Is<Viewpoint>() || c.Is<Number>()).SelectMany(c => c.Values).Distinct();

        Assert.All(values, value =>
        {
            var clause = Verbal(Single(value is Number ? $"x\n  sleep subject:dog.{value.Gloss}  hearer:below.close" : $"x\n  sleep.{value.Gloss} subject:dog  hearer:below.close"));
            Assert.Contains(value, (Grammeme?[])[PropositionOf(clause).Tense, AspectOf(clause), NounOf(clause.Event.Subject).Number]);
        });
    }

    [Fact]
    public void ExampleScene_ParsesAndTranslatesInEveryLanguage()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "scene.txt");
        var entries = ClauseFile.Parse(File.ReadAllText(path));

        Assert.NotEmpty(entries);
        foreach (var seed in Enumerable.Range(0, 20))
        {
            var language = Generator.Generate(seed, LanguageSpec.Free);
            Assert.All(entries, e => Assert.NotEmpty(Syntax.Realize(language, e.Utterance, e.Translation).Text));
        }
    }

    //what's nested in what is read before what it means, so a bracket that doesn't close or a part
    //that runs on past its closing bracket is refused for what it is, wherever it's written
    [Theory]
    [InlineData("sleep  subject:(dog big  hearer:below.close", "There's a ( that isn't closed")]
    [InlineData("sleep  subject:dog big)  hearer:below.close", "There's a ) without a ( before it")]
    [InlineData("sleep  subject:(dog]  hearer:below.close", "There's a ] where a ) should close what's open")]
    [InlineData("say  subject:dog  object:[that  sleep  subject:(cat]  hearer:below.close", "There's a ] where a ) should close what's open")]
    [InlineData("sleep  subject:(dog)big  hearer:below.close", "'(dog)big' has to end at its )")]
    [InlineData("say  subject:dog  object:[that  sleep  subject:cat]x  hearer:below.close", "'[that  sleep  subject:cat]x' has to end at its ]")]
    [InlineData("sleep  subject:dog.(big)  hearer:below.close", "'dog.(big)' has a ( in the middle of it")]
    [InlineData("be  subject:dog  adjective:(and warm (big))  hearer:below.close", "Adjectives in parentheses are joined")]
    [InlineData("sleep  subject:(and dog possessor:cat)  hearer:below.close", "has none of its own")]
    [InlineData("sleep  subject:(possessor:cat dog)  hearer:below.close", "starts with its noun")]
    public void Parse_BadNesting_SaysWhatsWrong(string gloss, string message) => Assert.Contains(message, Error($"x\n  {gloss}").Message);

    [Fact]
    public void Parse_SubjectWrittenAfterAClauseThatSharesIt_IsShared()
    {
        var complement = Assert.IsType<Complement>(PredicateOf<Doing>(Verbal(Single("x\n  want  object:[to  go  goal:home]  subject:3PL  hearer:below.close"))).Object.GetValueOrDefault().Value);

        Assert.IsType<Shared>(EventOf(complement).Subject.Value);
    }

    [Fact]
    public void Parse_ObliquesAroundTheSubject_KeepTheOrderWritten()
    {
        var clause = Verbal(Single("x\n  go  goal:river  subject:dog  source:house  hearer:below.close"));

        Assert.Equal([Role.Goal, Role.Source], clause.Event.Obliques.Select(o => o.Role));
    }
}
