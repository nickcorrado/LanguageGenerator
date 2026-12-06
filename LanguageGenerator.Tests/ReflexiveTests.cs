using static LanguageGenerator.Tests.Clauses;
using static LanguageGenerator.Tests.Sentences;

namespace LanguageGenerator.Tests;

//the subject again, as in 'she saw herself', each of the subject's to the others, as in 'they saw each other', and an object left unsaid, as in 'the hunter is eating'
public class ReflexiveTests
{
    private static Sentence Parsed(string gloss) => Stated(Assert.Single(ClauseFile.Parse($"x\n  {gloss}  hearer:below.close")).Utterance);

    private static ClauseFormatException Error(string gloss) => Assert.Throws<ClauseFormatException>(() => ClauseFile.Parse($"x\n  {gloss}  hearer:below.close"));

    private static Rendering Say(Language language, string gloss) => Syntax.Realize(language, Assert.Single(ClauseFile.Parse($"x\n  {gloss}  hearer:below.close")).Utterance, "x");

    private static IReadOnlyList<string> Roots(Rendering sentence) => [.. sentence.Words.Select(w => w.Word.Root?.Meaning).OfType<string>()];

    private static IReadOnlyList<string> Glosses(Rendering sentence) => [.. sentence.Words.Select(w => w.Gloss)];

    //the glosses of the word whose root means this, split into its morphemes' glosses
    private static IReadOnlyList<string> GlossesOf(Rendering sentence, string meaning) =>
        [.. sentence.Words.Where(w => w.Group == sentence.Words.First(r => r.Word.Root?.Meaning == meaning).Group).SelectMany(w => w.Gloss.Split('-', '.', '=', '[', ']'))];

    //the glosses of every word but those said with the verb whose root means this
    private static IReadOnlyList<string> AllBut(Rendering sentence, string verb)
    {
        var group = sentence.Words.First(w => w.Word.Root?.Meaning == verb).Group;
        return [.. sentence.Words.Where(w => w.Group != group).Select(w => w.Gloss)];
    }

    //languages generated with something fixed, each its own, since tests here classify words
    private static IEnumerable<Language> Languages(Func<LanguageSpec, LanguageSpec> fix) =>
        Enumerable.Range(0, 8).Select(seed => Generator.Generate(seed, fix(LanguageSpec.Free)));

    [Fact]
    public void Parse_ReflexiveReciprocalAndUnsaidObject_AreArgumentsOfTheirOwn()
    {
        Assert.IsType<Itself>(PredicateOf<Doing>(Parsed("wash.PST  subject:3SG.M  object:REFL")).Object!.Value.Value);
        Assert.IsType<EachOther>(PredicateOf<Doing>(Parsed("see.PST  subject:3PL  object:RECP")).Object!.Value.Value);
        Assert.IsType<Unspecified>(PredicateOf<Doing>(Parsed("eat.PROG  subject:hunter.DEF  object:UNSP")).Object!.Value.Value);
        Assert.IsType<EachOther>(Assert.Single(EventOf(Parsed("talk.PST  subject:(and man.DEF woman.DEF)  recipient:RECP")).Obliques).Argument.Value);
        Assert.IsType<Itself>(PredicateOf<Causing>(Parsed("eat.CAUS.PST  subject:3SG.F  causee:REFL  object:fish.DEF")).Caused.Subject.Value);
    }

    [Theory]
    [InlineData("wash.PST  subject:REFL", "REFL is the subject again, so it can't be the subject")]
    [InlineData("see.PST  subject:3SG.M  object:RECP", "the subject is more than one")]
    [InlineData("see.PST  subject:dog.DEF  object:RECP", "the subject is more than one")]
    [InlineData("see.CAUS.PST  subject:3PL  causee:3SG.M  object:RECP", "the subject is more than one")]
    [InlineData("see.PST  subject:3SG.M  object:(house possessor:REFL)", "REFL can't be inside a noun phrase yet")]
    [InlineData("carry.PASS.PST  subject:light.DEF  agent:REFL", "REFL can be an object:, a causee: or a role like recipient:, not agent:")]
    [InlineData("give.PST  subject:hunter.DEF  object:fish.DEF  recipient:UNSP", "UNSP is an object that's there but not said")]
    [InlineData("eat.PST  subject:hunter.DEF  object:(and UNSP fish.DEF)", "UNSP is an object that's there but not said")]
    [InlineData("be.PST  subject:3SG.M  adjective:tall.CMPR  standard:REFL", "A comparison can't compare with REFL yet")]
    public void Parse_BadReflexivesAndUnsaidObjects_SayWhy(string gloss, string message) =>
        Assert.Contains(message, Error(gloss).Message);

    [Fact]
    public void Parse_VerbFile_TagsAnActOnOnesOwnBody()
    {
        var verbs = VerbFile.Parse("wash BODY\nturn ALT.MID BODY\nsee PERC\n");

        Assert.Equal(new VerbClass(null, null, true), verbs["wash"]);
        Assert.Equal(new VerbClass(null, Spontaneity.Mid, true), verbs["turn"]);
        Assert.False(verbs["see"].Bodily);
        Assert.Equal(verbs, VerbFile.Parse(VerbFile.Write(verbs)));
        Assert.Contains("gives BODY twice", Assert.Throws<ClauseFormatException>(() => VerbFile.Parse("wash BODY BODY")).Message);
    }

    [Fact]
    public void Realize_Reflexive_IsTheLanguagesWord()
    {
        Assert.All(Languages(s => s.Fix(Settings.Reflexive, ReflexiveForm.Own)), l =>
            Assert.Contains(Language.SelfMeaning, Roots(Say(l, "see.PST  subject:woman.DEF  object:REFL"))));
        Assert.All(Languages(s => s.Fix(Settings.Reflexive, ReflexiveForm.Possessed)), l =>
        {
            var noun = Assert.IsType<PossessedReflexive>(l.Reflexives.Reflexive.Value).Noun;
            Assert.Equal(Glosses(Say(l, $"see.PST  subject:3SG.F  object:({noun} possessor:3SG.F)")), Glosses(Say(l, "see.PST  subject:3SG.F  object:REFL")));
        });
        Assert.All(Languages(s => s.Fix(Settings.Reflexive, ReflexiveForm.Plain)), l =>
            Assert.Equal(Glosses(Say(l, "see.PST  subject:1PL  object:1PL")), Glosses(Say(l, "see.PST  subject:1PL  object:REFL"))));
    }

    [Fact]
    public void Realize_ThirdPersonReflexive_IsThePlainPronounInTheFirstAndSecond()
    {
        Assert.All(Languages(s => s.Fix(Settings.Reflexive, ReflexiveForm.ThirdPerson)), l =>
        {
            Assert.Contains(Language.SelfMeaning, Roots(Say(l, "see.PST  subject:woman.DEF  object:REFL")));
            Assert.Contains(Language.SelfMeaning, Roots(Say(l, "see.PST  subject:3PL  object:REFL")));
            Assert.Equal(Glosses(Say(l, "see.PST  subject:1SG  object:1SG")), Glosses(Say(l, "see.PST  subject:1SG  object:REFL")));
            Assert.Equal(Glosses(Say(l, "see.PST  subject:2PL  object:2PL")), Glosses(Say(l, "see.PST  subject:2PL  object:REFL")));
        });
    }

    [Theory]
    [InlineData("1SG")]
    [InlineData("2PL")]
    [InlineData("3SG.F")]
    public void Realize_AdjunctReflexive_IsTheSubjectsPronounWithTheAdjunct(string person)
    {
        Assert.All(Languages(s => s.Fix(Settings.Reflexive, ReflexiveForm.Adjunct)), l =>
        {
            var reflexive = string.Join(" ", Glosses(Say(l, $"see.PST  subject:{person}  object:REFL")));
            var plain = string.Join(" ", Glosses(Say(l, $"see.PST  subject:{person}  object:{person}")));
            Assert.Contains(Reflexivity.Reflexive.Gloss, reflexive);
            Assert.Equal(plain, reflexive.Replace("-REFL", "").Replace("=REFL", "").Replace(" REFL", ""));
        });
    }

    [Fact]
    public void Realize_ReflexiveOfAnActOnOnesOwnBody_TakesTheMiddleWhereThereIsOne()
    {
        Assert.All(Languages(s => s.Fix(Settings.Middle, true)), l =>
        {
            l.Lexicon.ClassifyVerbs(new Dictionary<string, VerbClass> { ["wash"] = new(null, null, true) });
            var washed = Say(l, "wash.PST  subject:woman.DEF  object:REFL");
            Assert.Contains(Voice.Middle.Gloss, GlossesOf(washed, "wash"));
            //in place of the object, so the verb is said as intransitive
            Assert.Equal(AllBut(Say(l, "wash.PST  subject:woman.DEF"), "wash"), AllBut(washed, "wash"));
            Assert.DoesNotContain(Voice.Middle.Gloss, GlossesOf(Say(l, "see.PST  subject:woman.DEF  object:REFL"), "see"));
        });
        Assert.All(Languages(s => s.Fix(Settings.Middle, false).Fix(Settings.Reflexive, ReflexiveForm.Own)), l =>
        {
            l.Lexicon.ClassifyVerbs(new Dictionary<string, VerbClass> { ["wash"] = new(null, null, true) });
            Assert.Contains(Language.SelfMeaning, Roots(Say(l, "wash.PST  subject:woman.DEF  object:REFL")));
        });
    }

    [Fact]
    public void Realize_Reciprocal_IsTheLanguagesForm()
    {
        Assert.All(Languages(s => s.Fix(Settings.Reciprocal, ReciprocalForm.Affix)), l =>
        {
            var seen = Say(l, "see.PST  subject:dog.PL.DEF  object:RECP");
            Assert.Contains(Voice.Reciprocal.Gloss, GlossesOf(seen, "see"));
            Assert.Equal(AllBut(Say(l, "see.PST  subject:dog.PL.DEF"), "see"), AllBut(seen, "see"));
            //one that's no object is said as the reflexive
            Assert.Equal(Glosses(Say(l, "talk.PST  subject:dog.PL.DEF  recipient:REFL")), Glosses(Say(l, "talk.PST  subject:dog.PL.DEF  recipient:RECP")));
        });
        Assert.All(Languages(s => s.Fix(Settings.Reciprocal, ReciprocalForm.Own)), l =>
            Assert.Contains(Language.EachOtherMeaning, Roots(Say(l, "see.PST  subject:dog.PL.DEF  object:RECP"))));
        Assert.All(Languages(s => s.Fix(Settings.Reciprocal, ReciprocalForm.Reflexive)), l =>
            Assert.Equal(Glosses(Say(l, "see.PST  subject:dog.PL.DEF  object:REFL")), Glosses(Say(l, "see.PST  subject:dog.PL.DEF  object:RECP"))));
    }

    [Theory]
    //a causee is bound to the causer, and what's caused to the causee
    [InlineData("eat.CAUS.PST  subject:1SG  causee:{0}  object:fish.DEF", "1SG")]
    [InlineData("see.CAUS.PST  subject:1SG  causee:3PL  object:{0}", "3PL")]
    [InlineData("see.CAUS.INDIR.PST  subject:1SG  causee:3PL  object:{0}", "3PL")]
    //a shared subject is the main clause's
    [InlineData("want.PST  subject:1SG  object:[to  see  object:{0}]", "1SG")]
    [InlineData("and.PST  subject:1PL  [see  object:{0}]  [walk  goal:away]", "1PL")]
    [InlineData("give.PST  subject:2SG  object:fish.DEF  recipient:{0}", "2SG")]
    public void Realize_Reflexive_IsBoundToItsSubject(string gloss, string bound)
    {
        foreach (var marking in Enum.GetValues<CausativeMarking>())
        {
            Assert.All(Languages(s => s.Fix(Settings.Reflexive, ReflexiveForm.Plain).Fix(Settings.Causative, marking)), l =>
                Assert.Equal(Glosses(Say(l, string.Format(gloss, bound))), Glosses(Say(l, string.Format(gloss, "REFL")))));
        }
    }

    [Fact]
    public void Realize_UnsaidObject_IsAnAntipassiveOrLeftOut()
    {
        Assert.All(Languages(s => s.Fix(Settings.HasAntipassive, true)), l =>
        {
            var eating = Say(l, "eat.PST  subject:hunter.DEF  object:UNSP");
            Assert.Contains(Voice.Antipassive.Gloss, GlossesOf(eating, "eat"));
            //its subject is an intransitive one's, as an ergative language's antipassive makes it
            Assert.Equal(AllBut(Say(l, "eat.PST  subject:hunter.DEF"), "eat"), AllBut(eating, "eat"));
        });
        Assert.All(Languages(s => s.Fix(Settings.HasAntipassive, false)), l =>
        {
            Assert.Equal(Glosses(Say(l, "eat.PST  subject:hunter.DEF")), Glosses(Say(l, "eat.PST  subject:hunter.DEF  object:UNSP")));
            //a causee whose act has its object unsaid is the object, as if it had none
            Assert.Equal(Glosses(Say(l, "eat.CAUS.PST  subject:woman.DEF  causee:dog.DEF")), Glosses(Say(l, "eat.CAUS.PST  subject:woman.DEF  causee:dog.DEF  object:UNSP")));
        });
    }

    [Theory]
    [InlineData("sleep.PST  subject:(man.DEF  relative:[see.PST  subject:_  object:REFL])")]
    [InlineData("sleep.PST  subject:(man.PL.DEF  relative:[see.PST  subject:_  object:RECP])")]
    [InlineData("sleep.PST  subject:(man.DEF  relative:[eat.PROG  subject:_  object:UNSP])")]
    [InlineData("see.PST  subject:who  object:REFL")]
    [InlineData("see.PST.Q  subject:dog.PL.DEF  object:RECP")]
    [InlineData("wash.IMP  object:REFL")]
    [InlineData("help.IMP  subject:2PL  object:RECP")]
    [InlineData("eat.IMP  object:UNSP")]
    [InlineData("like.PST  subject:woman.DEF  object:REFL")]
    [InlineData("like.PST  subject:woman.DEF  object:UNSP")]
    [InlineData("carry.PASS.PST  subject:light.DEF  recipient:REFL")]
    [InlineData("see.PST  subject:(and king.DEF queen.DEF)  object:(and RECP dog.DEF)")]
    [InlineData("wash.CAUS.PASS.PST  subject:3SG.M  object:REFL")]
    public void Realize_ReflexivesAndUnsaidObjectsAnywhere_AreSaid(string gloss)
    {
        foreach (var form in Enum.GetValues<ReflexiveForm>())
        {
            Assert.All(Languages(s => s.Fix(Settings.Reflexive, form).Fix(Settings.Inversion, Inversion.Many)), l =>
            {
                l.Lexicon.ClassifyVerbs(new Dictionary<string, VerbClass> { ["wash"] = new(null, null, true), ["like"] = new(Experience.Emotion, null, false) });
                Assert.NotEmpty(Say(l, gloss).Words);
            });
        }
    }
}
