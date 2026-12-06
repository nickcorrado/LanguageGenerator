namespace LanguageGenerator.Tests;

//these generate their own languages rather than use GeneratedLanguages.Sample, since they check
//how a root comes out the first time it's asked for
public class LexiconTests
{
    private static Language Fresh(int seed) => Generator.Generate(seed, LanguageSpec.Free);

    [Fact]
    public void Coin_SameMeaning_GivesTheSameRootWhateverWasCoinedFirst()
    {
        foreach (var seed in Enumerable.Range(0, 50))
        {
            var direct = Fresh(seed).Lexicon.Noun("dragon");
            var afterOthers = Fresh(seed);
            foreach (var meaning in new[] { "mountain", "river", "sword", "king" })
            {
                afterOthers.Lexicon.Noun(meaning);
            }

            Assert.Equal(direct.Root.Form, afterOthers.Lexicon.Noun("dragon").Root.Form);
        }
    }

    private static string Surface(Language l, Root root) => string.Concat(l.Phonology.Realize(new Word([root])).Phonemes.Select(p => p.IpaSymbol));

    //nouns don't sound like pronouns, adjectives like numerals, or verbs like copulas, whether
    //they're basic words or coined later
    [Fact]
    public void Coin_AnyRoot_DoesntSoundLikeAClosedClassWordInItsSlot()
    {
        foreach (var seed in Enumerable.Range(0, 100))
        {
            var language = Fresh(seed);
            var coined = Enumerable.Range(0, 30)
                .SelectMany(i => new[] { language.Lexicon.Noun($"thing{i}"), language.Lexicon.Adjective($"quality{i}"), language.Lexicon.Verb($"doing{i}") }).ToList();
            var numerals = language.Numerals.Words.Values.Append(language.Numerals.Many).OfType<Lexeme>();
            var copulas = new[] { language.Predication.Copula, language.Predication.LocationalCopula }.OfType<Lexeme>();
            (PartOfSpeech PartOfSpeech, IEnumerable<Lexeme> Avoided)[] slots =
                [(PartOfSpeech.Noun, language.Pronouns.Forms.Values), (PartOfSpeech.Adjective, numerals), (PartOfSpeech.Verb, copulas)];

            foreach (var (partOfSpeech, avoided) in slots)
            {
                var taken = avoided.Select(l => Surface(language, l.Root)).ToHashSet();
                Assert.All(language.Vocabulary.Words.Concat(coined).Where(l => l.PartOfSpeech == partOfSpeech), l => Assert.DoesNotContain(Surface(language, l.Root), taken));
            }
        }
    }

    [Fact]
    public void Vocabulary_AnyWord_IsTheLexiconsWordForItsMeaning()
    {
        var language = Fresh(3);
        language.Lexicon.Noun("dragon");

        Assert.All(language.Vocabulary.Words, word => Assert.Same(word, language.Lexicon[word.Root.Meaning, word.PartOfSpeech]));
    }

    [Fact]
    public void Lookup_SameMeaningTwice_CoinsItOnce()
    {
        var lexicon = Fresh(3).Lexicon;

        Assert.Same(lexicon.Noun("dragon"), lexicon.Noun("dragon"));
    }

    [Fact]
    public void Lookup_MeaningThatIsTwoPartsOfSpeech_CoinsTwoLexemes()
    {
        var lexicon = Fresh(3).Lexicon;

        var noun = lexicon.Noun("fire");
        var verb = lexicon.Verb("fire");

        Assert.Equal(PartOfSpeech.Noun, noun.PartOfSpeech);
        Assert.Equal(PartOfSpeech.Verb, verb.PartOfSpeech);
        Assert.NotSame(noun, verb);
    }

    [Fact]
    public void Coin_FromManyThreads_GivesTheSameRootsAsOneThread()
    {
        var meanings = Enumerable.Range(0, 200).Select(i => $"word{i}").ToList();
        var serial = Fresh(5).Lexicon;
        var parallel = Fresh(5).Lexicon;

        var expected = meanings.Select(m => serial.Noun(m).Root.Form).ToList();
        var actual = meanings.AsParallel().AsOrdered().Select(m => parallel.Noun(m).Root.Form).ToList();

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Coin_NewWords_FollowTheLanguagesRules()
    {
        foreach (var language in Enumerable.Range(0, 50).Select(Fresh))
        {
            var rule = language.Phonology.SyllableRule;
            foreach (var meaning in new[] { "dragon", "mountain", "river", "sword", "king" })
            {
                var root = language.Lexicon.Noun(meaning).Root;
                Assert.InRange(root.Form.Count(p => p is Vowel), 1, Generator.MaxRootSyllables);
                Assert.All(language.Phonology.Realize(new Word([root])).Syllables, s => Assert.True(rule.IsLegalOnset(s.Onset)));
            }
        }
    }
}
