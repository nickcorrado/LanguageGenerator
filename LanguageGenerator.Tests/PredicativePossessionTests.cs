using static LanguageGenerator.Tests.Sentences;

namespace LanguageGenerator.Tests;

//saying that someone has something, as in 'I have a book', in each of Stassen's types
public class PredicativePossessionTests
{
    private static Language With(PredicativePossession possession, Func<LanguageSpec, LanguageSpec>? more = null) =>
        GeneratedLanguages.With(s => (more ?? (x => x))(s.Fix(Settings.PredicativePossession, possession)));

    private static Rendering Say(Language language, string gloss) => Syntax.Realize(language, Assert.Single(ClauseFile.Parse($"x\n  {gloss}")).Utterance, "x");

    private static IReadOnlyList<string> Glosses(Rendering sentence) => [.. sentence.Words.Select(w => w.Gloss)];

    private static IReadOnlyList<string> Roots(Rendering sentence) => [.. sentence.Words.Select(w => w.Word.Root?.Meaning).OfType<string>()];

    private static string GlossOf(Rendering sentence, string meaning) => sentence.Words[IndexOf(sentence, meaning)].Gloss;

    private const string WomanHasADog = "have.PST  subject:woman.DEF  object:dog  hearer:below.close";

    [Fact]
    public void Realize_Have_SaysItWithTheVerbForOwning_WhatsHadItsObject()
    {
        var language = With(PredicativePossession.Have, s => s.Inflecting().Fix(Settings.Alignment, MorphosyntacticAlignment.NominativeAccusative));
        var sentence = Say(language, WomanHasADog);

        Assert.Contains(Language.HaveMeaning, Roots(sentence));
        Assert.Equal(GlossOf(Say(language, "see.PST  subject:woman.DEF  object:dog  hearer:below.close"), "dog"), GlossOf(sentence, "dog"));
    }

    [Fact]
    public void Realize_At_SaysWhatsHadIsAtTheOwner()
    {
        var language = With(PredicativePossession.At);

        Assert.Equal(Glosses(Say(language, "exist.PST  subject:dog  location:woman.DEF  hearer:below.close")), Glosses(Say(language, WomanHasADog)));
    }

    [Fact]
    public void Realize_To_MarksTheOwnerAsARecipient()
    {
        var language = With(PredicativePossession.To, s => s.Inflecting());
        var sentence = Say(language, WomanHasADog);

        Assert.DoesNotContain(Language.HaveMeaning, Roots(sentence));
        Assert.Equal(GlossOf(Say(language, "give.PST  subject:cat  object:fish  recipient:woman.DEF  hearer:below.close"), "woman"), GlossOf(sentence, "woman"));
    }

    [Fact]
    public void Realize_Genitive_SaysTheOwnersThingIs()
    {
        var language = With(PredicativePossession.Genitive);

        Assert.Equal(Glosses(Say(language, "exist.PST  subject:(dog possessor:woman.DEF)  hearer:below.close")), Glosses(Say(language, WomanHasADog)));
    }

    //a pronoun can't take a possessor, so it's said as a place, as Turkish says a definite thing had
    [Fact]
    public void Realize_GenitiveWithAPronounHad_SaysItIsAtTheOwner()
    {
        var language = With(PredicativePossession.Genitive);

        Assert.Equal(Glosses(Say(language, "exist.PST  subject:3SG.N  location:woman.DEF  hearer:below.close")),
            Glosses(Say(language, "have.PST  subject:woman.DEF  object:3SG.N  hearer:below.close")));
    }

    [Fact]
    public void Realize_Topic_SaysTheOwnerFirst_ThenThatWhatsHadIs()
    {
        var language = With(PredicativePossession.Topic, s => s.Inflecting());
        var said = Glosses(Say(language, WomanHasADog));
        var exists = Glosses(Say(language, "exist.PST  subject:dog  hearer:below.close"));
        var sentence = Say(language, WomanHasADog);

        Assert.Equal(exists, said.Skip(said.Count - exists.Count));
        Assert.True(IndexOf(sentence, "woman") < said.Count - exists.Count);
        Assert.Equal(GlossOf(Say(language, "sleep.PST  subject:woman.DEF  hearer:below.close"), "woman"), GlossOf(sentence, "woman"));
    }

    //the verb agrees with what's had, so nothing else says who has it
    [Fact]
    public void Realize_TopicPronoun_IsSaidWhereSubjectsAreDropped()
    {
        var language = With(PredicativePossession.Topic, s => s.Fix(Settings.DropsSubjects, true));
        var said = Glosses(Say(language, "have.PST  subject:1SG  object:dog  hearer:below.close"));

        Assert.Equal(Glosses(Say(language, "exist.PST  subject:dog  hearer:below.close")).Count + 1, said.Count);
        Assert.StartsWith("1SG", said[0]);
    }

    [Fact]
    public void Realize_With_SaysWhatsHadIsTheOwnersCompanion()
    {
        var language = With(PredicativePossession.With, s => s.Inflecting());
        var sentence = Say(language, WomanHasADog);

        Assert.Contains(Roots(sentence), r => r is "be.at" or "COP");
        Assert.Equal(GlossOf(Say(language, "walk.PST  subject:cat  companion:dog  hearer:below.close"), "dog"), GlossOf(sentence, "dog"));
    }

    [Fact]
    public void Realize_NegatedPossessionSaidAsAPlace_TakesTheNegativeExistential()
    {
        var language = With(PredicativePossession.At, s => s.Fix(Settings.NegativeExistential, true));

        Assert.Contains("NEG.EXIST", Roots(Say(language, "have.PST.NEG  subject:woman.DEF  object:bread  hearer:below.close")));
    }

    //'nobody, bread isn't': the topic said before the clause brings its negation all the same
    [Fact]
    public void Realize_NegativeIndefiniteTopic_TakesTheNegativeExistential()
    {
        var language = With(PredicativePossession.Topic, s => s.Fix(Settings.NegativeExistential, true)
            .Fix(Settings.NegativeIndefiniteNegation, NegativeIndefiniteNegation.Always).Fix(Settings.IndefinitePronouns, IndefinitePronouns.Special));

        Assert.Contains("NEG.EXIST", Roots(Say(language, "have  subject:nobody  object:bread  hearer:below.close")));
    }

    //'you arrive and at you is a purse': the owner isn't the second clause's subject, so it's said
    [Fact]
    public void Realize_JoinedEventsSharingAnOwnerSaidAsAPlace_SayTheOwner()
    {
        var language = With(PredicativePossession.At);
        var joined = Glosses(Say(language, "and.PST  subject:woman.DEF  [arrive]  [have  object:purse]  hearer:below.close"));
        var alone = Glosses(Say(language, "have.PST  subject:woman.DEF  object:purse  hearer:below.close"));

        Assert.Equal(alone, joined.Skip(joined.Count - alone.Count));
    }

    [Fact]
    public void Realize_RelativizedOwnerSaidAsAPlace_IsWho()
    {
        var language = Enumerable.Range(1, 20)
            .Select(seed => Generator.Generate(seed, LanguageSpec.Free.Fix(Settings.PredicativePossession, PredicativePossession.At)
                .Fix(Settings.ObliqueRelativization, RelativeStrategy.Pronoun).Fix(Settings.Relativizer, RelativizerKind.None)))
            .First(l => l.Relativization.Pronoun.Value is RelativePronoun.FromQuestionWords);
        var sentence = Say(language, "noun:(someone relative:[have  subject:_  object:boat])  hearer:general");

        Assert.True(IndexOf(sentence, language.Questions.Words[InterrogativeWord.Who].Root) >= 0);
    }

    [Fact]
    public void Generate_HaveExistential_HasHaveForWhatSomeoneHas()
    {
        Assert.Equal(PredicativePossession.Have, GeneratedLanguages.With(s => s.Fix(Settings.ExistentialVerb, ExistentialVerbKind.Have)).PredicativePossession);
    }

    [Fact]
    public void Generate_HavePerfect_HasHaveForWhatSomeoneHas()
    {
        Assert.Equal(PredicativePossession.Have, GeneratedLanguages.With(s => s.Fix(Settings.Perfect, AspectKind.Have)).PredicativePossession);
    }
}
