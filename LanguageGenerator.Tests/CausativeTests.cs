using static LanguageGenerator.Tests.Phrases;
using static LanguageGenerator.Tests.Clauses;
using static LanguageGenerator.Tests.Sentences;

namespace LanguageGenerator.Tests;

//causing, as in 'the cold killed the crops', and the pairs like 'the key turns' and 'she turns the key' it makes
public class CausativeTests
{
    private static Sentence Parsed(string gloss) => Stated(Assert.Single(ClauseFile.Parse($"x\n  {gloss}  hearer:below.close")).Utterance);

    private static Rendering Say(Language language, string gloss) => Syntax.Realize(language, Assert.Single(ClauseFile.Parse($"x\n  {gloss}  hearer:below.close")).Utterance, "x");

    private static IReadOnlyList<string> Roots(Rendering sentence) => [.. sentence.Words.Select(w => w.Word.Root?.Meaning).OfType<string>()];

    //the glosses of the word whose root means this, split into its morphemes' glosses
    private static IReadOnlyList<string> GlossesOf(Rendering sentence, string meaning) =>
        [.. sentence.Words.Where(w => w.Group == sentence.Words.First(r => r.Word.Root?.Meaning == meaning).Group).SelectMany(w => w.Gloss.Split('-', '.', '=', '[', ']'))];

    //the glosses of every word but those said with the verb whose root means this
    private static IReadOnlyList<string> AllBut(Rendering sentence, string verb)
    {
        var group = sentence.Words.First(w => w.Word.Root?.Meaning == verb).Group;
        return [.. sentence.Words.Where(w => w.Group != group).Select(w => w.Gloss)];
    }

    //languages generated with something fixed, each its own, since tests here coin and classify words
    private static IEnumerable<Language> Languages(Func<LanguageSpec, LanguageSpec> fix) =>
        Enumerable.Range(0, 8).Select(seed => Generator.Generate(seed, fix(LanguageSpec.Free)));

    private static NounPhrase The(string noun) => new(new Noun(noun, Number.Singular, [], null, null, null, Definiteness.Definite, null), null, new Unregarded());

    [Fact]
    public void Parse_Causative_IsCausingWhatItsVerbSaysWithTheCauseeAsItsSubject()
    {
        var clause = Parsed("eat.CAUS.PST  subject:woman.DEF  causee:dog.DEF  object:fish.DEF  location:yard.DEF");
        var causing = PredicateOf<Causing>(clause);

        Assert.Equal(Causation.Direct, causing.Causation);
        Assert.Equal("woman", NounOf(EventOf(clause).Subject).Meaning);
        Assert.Equal("dog", NounOf(causing.Caused.Subject).Meaning);
        Assert.Equal("eat", Assert.IsType<Doing>(causing.Caused.Predicate.Value).Verb);
        Assert.Equal("fish", NounOf(Assert.IsType<Doing>(causing.Caused.Predicate.Value).Object!.Value).Meaning);
        //the clause's obliques are the causing's
        Assert.Equal(Role.Location, Assert.Single(EventOf(clause).Obliques).Role);
    }

    [Fact]
    public void Parse_IndirectCausative_SaysSo() =>
        Assert.Equal(Causation.Indirect, PredicateOf<Causing>(Parsed("wait.CAUS.INDIR.PST  subject:3SG.F  causee:3SG.M")).Causation);

    [Fact]
    public void Parse_PassiveCausative_PromotesWhatItDoesntWrite()
    {
        var killed = PredicateOf<Done>(Parsed("die.CAUS.PASS.PST  subject:wolf.DEF  agent:cold.DEF"));
        var fed = PredicateOf<Done>(Parsed("eat.CAUS.PASS.PST  subject:dog.DEF  object:fish.DEF"));
        var given = PredicateOf<Done>(Parsed("eat.CAUS.PASS.PST  subject:fish.DEF  causee:dog.DEF"));

        Assert.IsType<Promoted>(Assert.IsType<Causing>(killed.Active.Value).Caused.Subject.Value);
        Assert.Equal("cold", NounOf(killed.Agent!.Value).Meaning);
        Assert.IsType<Promoted>(Assert.IsType<Causing>(fed.Active.Value).Caused.Subject.Value);
        var caused = Assert.IsType<Causing>(given.Active.Value).Caused;
        Assert.Equal("dog", NounOf(caused.Subject).Meaning);
        Assert.IsType<Promoted>(Assert.IsType<Doing>(caused.Predicate.Value).Object!.Value.Value);
    }

    [Fact]
    public void Parse_Passive_PromotesItsObject() =>
        Assert.IsType<Promoted>(Assert.IsType<Doing>(PredicateOf<Done>(Parsed("carry.PASS  subject:light.DEF")).Active.Value).Object!.Value.Value);

    [Theory]
    [InlineData("eat  subject:woman  causee:dog", "Only a causative verb takes a causee:")]
    [InlineData("die.CAUS  subject:cold", "A causative says who or what it causes to die as its causee:")]
    [InlineData("eat.PST.CAUS  subject:woman  causee:dog", "CAUS makes a verb of its own, so it goes right after its verb")]
    [InlineData("eat.PASS.CAUS  subject:woman  causee:fish", "A causing of a passive")]
    [InlineData("eat.CAUS.CAUS  subject:woman  causee:dog", "a causing of a causing")]
    [InlineData("wait.INDIR  subject:woman", "INDIR says a causing is brought about through what the causee does")]
    [InlineData("wait.CAUS.PST.INDIR  subject:woman  causee:dog", "INDIR says a causing is brought about through what the causee does")]
    [InlineData("eat.CAUS.PASS  subject:dog  causee:cat  object:fish", "A passive causative's subject is what it promotes")]
    [InlineData("be.CAUS.PASS  subject:dog  causee:cat  noun:king", "be can't be passive")]
    [InlineData("have.CAUS.PASS  subject:dog  object:fish", "have can't be passive")]
    [InlineData("turn.MID  subject:key", "MID is a language's to say")]
    [InlineData("and.CAUS  subject:woman  [eat]  [drink]", "CAUS goes on the event that's caused")]
    public void Parse_BadCausatives_SayWhy(string gloss, string message) =>
        Assert.Contains(message, Assert.Throws<ClauseFormatException>(() => ClauseFile.Parse($"x\n  {gloss}  hearer:below.close")).Message);

    [Fact]
    public void Parse_VerbFile_GivesAPairedVerbsPlaceOnTheScaleBesideItsFeeling()
    {
        var verbs = VerbFile.Parse("boil ALT.HIGH\nturn ALT.MID\nopen ALT.LOW\nlearn COG ALT.HIGH\nwalk\n");

        Assert.Equal(new VerbClass(null, Spontaneity.High, false), verbs["boil"]);
        Assert.Equal(new VerbClass(null, Spontaneity.Mid, false), verbs["turn"]);
        Assert.Equal(new VerbClass(null, Spontaneity.Low, false), verbs["open"]);
        Assert.Equal(new VerbClass(Experience.Cognition, Spontaneity.High, false), verbs["learn"]);
        Assert.Equal(verbs, VerbFile.Parse(VerbFile.Write(verbs)));
    }

    [Fact]
    public void FormOf_AnyVerb_NeedsOnlyMarkersTheLanguageHas()
    {
        var verbs = Enumerable.Range(0, 100).Select(i => $"verb{i}").ToList();
        Assert.All(GeneratedLanguages.Sample, l => Assert.All(Enum.GetValues<Spontaneity>(), band =>
        {
            Assert.All(verbs, v => Assert.True(l.Causatives.Has(l.Causatives.FormOf(v, new VerbClass(null, band, false)).GetValueOrDefault())));
            Assert.All(verbs, v => Assert.Null(l.Causatives.FormOf(v, new VerbClass(Experience.Emotion, null, false))));
        }));
    }

    [Fact]
    public void FormOf_ALanguagesLean_MakesItsFormCommoner()
    {
        var bound = new Bound(new Affix([], [Voice.Causative], AffixAccent.None), Side.After);
        var verbs = Enumerable.Range(0, 300).Select(i => $"verb{i}").ToList();
        int Count(AlternationLean lean, AlternationForm form) =>
            verbs.Count(v => new Causatives(bound, bound, lean, 3).FormOf(v, new VerbClass(null, Spontaneity.Mid, false)) == form);

        Assert.True(Count(AlternationLean.Causative, AlternationForm.Causative) > Count(AlternationLean.Anticausative, AlternationForm.Causative));
        Assert.True(Count(AlternationLean.Anticausative, AlternationForm.Anticausative) > Count(AlternationLean.Causative, AlternationForm.Anticausative));
        Assert.True(Count(AlternationLean.Labile, AlternationForm.Labile) > Count(AlternationLean.Mixed, AlternationForm.Labile));
    }

    [Fact]
    public void Realize_DirectCausativeWithAnAffix_IsOneVerbWithTheCauseeAsItsObject()
    {
        Assert.All(Languages(s => s.Fix(Settings.Causative, CausativeMarking.Affix)), l =>
        {
            var caused = Say(l, "sleep.CAUS.PST  subject:woman.DEF  causee:dog.DEF");
            var done = Say(l, "sleep.PST  subject:woman.DEF  object:dog.DEF");

            Assert.Contains(Voice.Causative.Gloss, GlossesOf(caused, "sleep"));
            Assert.DoesNotContain(Language.MakeMeaning, Roots(caused));
            Assert.Equal(AllBut(done, "sleep"), AllBut(caused, "sleep"));
        });
    }

    [Fact]
    public void Realize_CauseeOfATransitiveVerb_IsMarkedAsARecipientOrElseAsAnAgent()
    {
        Assert.All(Languages(s => s.Fix(Settings.Causative, CausativeMarking.Affix)), l =>
        {
            Event Plain(params Oblique[] obliques) => new(new Doing("give", The("fish")), The("woman"), [.. obliques], []);
            Rendering Said(Event @event) => Syntax.Realize(l, Hearers.Familiar, Declared(@event, Tense.Past, Viewpoint.Perfective, false), "x");
            var causing = new Causing(new Event(new Doing("give", The("fish")), The("dog"), [], []), Causation.Direct);
            var toCat = new Oblique(Role.Recipient, The("cat"), Configuration.At);

            Assert.Equal(AllBut(Said(Plain(new Oblique(Role.Recipient, The("dog"), Configuration.At))), "give"),
                AllBut(Said(new Event(causing, The("woman"), [], [])), "give"));
            Assert.Equal(AllBut(Said(Plain(new Oblique(Role.Agent, The("dog"), Configuration.At), toCat)), "give"),
                AllBut(Said(new Event(causing, The("woman"), [toCat], [])), "give"));
        });
    }

    [Fact]
    public void Realize_CausativeWithoutAnAffixOrIndirect_IsSaidWithMake()
    {
        Assert.All(Languages(s => s.Fix(Settings.Causative, CausativeMarking.Periphrastic)), l =>
        {
            var said = Say(l, "sleep.CAUS.PST  subject:woman.DEF  causee:dog.DEF");
            Assert.Contains(Language.MakeMeaning, Roots(said));
            Assert.DoesNotContain(Voice.Causative.Gloss, GlossesOf(said, "sleep"));
        });
        Assert.All(Languages(s => s.Fix(Settings.Causative, CausativeMarking.Affix)), l =>
            Assert.Contains(Language.MakeMeaning, Roots(Say(l, "sleep.CAUS.INDIR.PST  subject:woman.DEF  causee:dog.DEF"))));
    }

    [Fact]
    public void Realize_CausingOfACopulaLikeVerb_IsSaidWithMake() =>
        Assert.All(Languages(s => s.Fix(Settings.Causative, CausativeMarking.Affix)), l =>
            Assert.Contains(Language.MakeMeaning, Roots(Say(l, "become.CAUS.PST  subject:sun.DEF  causee:road.DEF  adjective:dry"))));

    [Fact]
    public void Realize_PairedVerb_TakesItsForm()
    {
        var verbs = new[] { "turn", "roll", "change", "fill", "spread", "gather", "improve", "connect" };
        Assert.All(Languages(s => s), l =>
        {
            l.Lexicon.ClassifyVerbs(verbs.ToDictionary(v => v, _ => new VerbClass(null, Spontaneity.Mid, false)));
            Assert.All(verbs, verb =>
            {
                var form = l.Causatives.FormOf(verb, l.Lexicon.VerbClassOf(verb));
                var uncaused = Say(l, $"{verb}.PST  subject:key.DEF");
                var caused = Say(l, $"{verb}.CAUS.PST  subject:woman.DEF  causee:key.DEF");
                Assert.Equal(form is AlternationForm.Anticausative or AlternationForm.Equipollent, GlossesOf(uncaused, verb).Contains(Voice.Middle.Gloss));
                Assert.DoesNotContain(Language.MakeMeaning, Roots(caused));
                if (form == AlternationForm.Suppletive)
                {
                    Assert.Contains($"{verb}.{Voice.Causative.Gloss}", Roots(caused));
                }
                else
                {
                    Assert.Equal(form is AlternationForm.Causative or AlternationForm.Equipollent, GlossesOf(caused, verb).Contains(Voice.Causative.Gloss));
                }
                //a paired verb with an object is caused already, so it's never marked uncaused
                Assert.DoesNotContain(Voice.Middle.Gloss, GlossesOf(Say(l, $"{verb}.PST  subject:woman.DEF  object:key.DEF"), verb));
            });
        });
    }

    [Fact]
    public void Realize_PassiveCausative_HasThePassiveOutsideTheCausative()
    {
        Assert.All(Languages(s => s.Fix(Settings.Causative, CausativeMarking.Affix).Fix(Settings.HasPassive, true).Fix(Settings.Fusion, Fusion.Concatenative)), l =>
        {
            var said = GlossesOf(Say(l, "die.CAUS.PASS.PST  subject:wolf.DEF"), "die").ToList();
            int From(string gloss) => Math.Abs(said.IndexOf(gloss) - said.IndexOf("die"));
            Assert.Contains(Voice.Causative.Gloss, said);
            Assert.Contains(Voice.Passive.Gloss, said);
            if (said.IndexOf(Voice.Causative.Gloss) < said.IndexOf("die") == said.IndexOf(Voice.Passive.Gloss) < said.IndexOf("die"))
            {
                Assert.True(From(Voice.Causative.Gloss) < From(Voice.Passive.Gloss));
            }
        });
    }

    [Fact]
    public void Realize_PassiveCausativeWithoutAPassive_IsTheActive()
    {
        Assert.All(Languages(s => s.Fix(Settings.HasPassive, false)), l =>
            Assert.Equal(Say(l, "die.CAUS.PST  subject:cold.DEF  causee:wolf.DEF").Words.Select(w => w.Gloss),
                Say(l, "die.CAUS.PASS.PST  subject:wolf.DEF  agent:cold.DEF").Words.Select(w => w.Gloss)));
    }

    [Fact]
    public void Realize_PassiveOfMake_PromotesTheCausee()
    {
        Assert.All(Languages(s => s.Fix(Settings.Causative, CausativeMarking.Periphrastic).Fix(Settings.HasPassive, true)), l =>
        {
            var said = Say(l, "sleep.CAUS.PASS.PST  subject:dog.DEF");
            Assert.Contains(Voice.Passive.Gloss, GlossesOf(said, Language.MakeMeaning));
            Assert.Contains("sleep", Roots(said));
        });
    }

    [Theory]
    [InlineData("sleep.PST  subject:(dog.DEF  relative:[eat.CAUS.PST  subject:woman.DEF  causee:_  object:fish.DEF])")]
    [InlineData("sleep.PST  subject:(fish.DEF  relative:[eat.CAUS.PST  subject:woman.DEF  causee:dog.DEF  object:_])")]
    [InlineData("eat.CAUS.PST  subject:woman.DEF  causee:who  object:fish.DEF")]
    [InlineData("eat.CAUS.PST.Q  subject:woman.DEF  causee:dog.DEF  object:fish.DEF")]
    [InlineData("open.CAUS.IMP  causee:door.DEF")]
    [InlineData("open.CAUS.IMP.NEG  causee:door.DEF")]
    [InlineData("want.PST  subject:woman.DEF  object:[to  open.CAUS  causee:door.DEF]")]
    [InlineData("and.PST  subject:woman.DEF  [open.CAUS  causee:door.DEF]  [walk  goal:away]")]
    public void Realize_CausativeAnywhere_IsSaid(string gloss)
    {
        foreach (var marking in Enum.GetValues<CausativeMarking>())
        {
            Assert.All(Languages(s => s.Fix(Settings.Causative, marking)), l => Assert.NotEmpty(Say(l, gloss).Words));
        }
    }
}
