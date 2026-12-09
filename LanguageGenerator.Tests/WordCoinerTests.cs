namespace LanguageGenerator.Tests;

//these generate their own languages rather than use GeneratedLanguages.Sample, since they check
//how a root comes out the first time it's asked for
public class WordCoinerTests
{
    private static Language Fresh(int seed) => Generator.Generate(seed, LanguageSpec.Free);

    [Fact]
    public void Coin_SameMeaning_GivesTheSameRootWhateverWasCoinedFirst()
    {
        foreach (var seed in Enumerable.Range(0, 50))
        {
            var direct = Fresh(seed).WordCoiner.Noun("dragon");
            var afterOthers = Fresh(seed);
            foreach (var meaning in new[] { "mountain", "river", "sword", "king" })
            {
                afterOthers.WordCoiner.Noun(meaning);
            }

            Assert.Equal(direct.Root.Form, afterOthers.WordCoiner.Noun("dragon").Root.Form);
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
                .SelectMany(i => new[] { language.WordCoiner.Noun($"thing{i}"), language.WordCoiner.Adjective($"quality{i}"), language.WordCoiner.Verb($"doing{i}") }).ToList();
            var numerals = language.Numerals.Words.Values.Append(language.Numerals.Many).OfType<Lexeme>();
            var copulas = new[] { language.Predication.Copula, language.Predication.LocationalCopula }.OfType<Lexeme>();
            (PartOfSpeech PartOfSpeech, IEnumerable<Lexeme> Avoided)[] slots =
                [(PartOfSpeech.Noun, language.Pronouns.Forms.Values), (PartOfSpeech.Adjective, numerals), (PartOfSpeech.Verb, copulas)];

            foreach (var (partOfSpeech, avoided) in slots)
            {
                var taken = avoided.Select(l => Surface(language, l.Root)).ToHashSet();
                Assert.All(language.Lexicon.Words.Concat(coined).Where(l => l.PartOfSpeech == partOfSpeech), l => Assert.DoesNotContain(Surface(language, l.Root), taken));
            }
        }
    }

    [Fact]
    public void Lexicon_AnyWord_IsTheCoinersWordForItsMeaning()
    {
        var language = Fresh(3);
        language.WordCoiner.Noun("dragon");

        Assert.All(language.Lexicon.Words, word => Assert.Contains(word, Names.Glossed(word.Root.Meaning, word.PartOfSpeech).Select(name => language.WordCoiner[name, word.PartOfSpeech])));
    }

    [Fact]
    public void Lookup_SameMeaningTwice_CoinsItOnce()
    {
        var coiner = Fresh(3).WordCoiner;

        Assert.Same(coiner.Noun("dragon"), coiner.Noun("dragon"));
    }

    [Fact]
    public void Lookup_MeaningThatIsTwoPartsOfSpeech_CoinsTwoLexemes()
    {
        var coiner = Fresh(3).WordCoiner;

        var noun = coiner.Noun("fire");
        var verb = coiner.Verb("fire");

        Assert.Equal(PartOfSpeech.Noun, noun.PartOfSpeech);
        Assert.Equal(PartOfSpeech.Verb, verb.PartOfSpeech);
        Assert.NotSame(noun, verb);
    }

    [Fact]
    public void Coin_FromManyThreads_GivesTheSameRootsAsOneThread()
    {
        var meanings = Enumerable.Range(0, 200).Select(i => $"word{i}").ToList();
        var serial = Fresh(5).WordCoiner;
        var parallel = Fresh(5).WordCoiner;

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
                var root = language.WordCoiner.Noun(meaning).Root;
                Assert.InRange(root.Form.Count(p => p is Vowel), 1, Generator.MaxRootSyllables);
                Assert.All(language.Phonology.Realize(new Word([root])).Syllables, s => Assert.True(rule.IsLegalOnset(s.Onset)));
            }
        }
    }

    [Fact]
    public void Coin_CommonWords_AreShorterThanRareOnes()
    {
        var common = WordFrequencies.English.Commonest.Take(100).ToList();
        var rare = WordFrequencies.English.Commonest.Skip(3000).Take(100).ToList();
        double Syllables(Language language, List<(string Lemma, PartOfSpeech PartOfSpeech)> words) =>
            words.Average(w => language.Phonology.Realize(new Word([language.WordCoiner[Names.Of(w.Lemma, w.PartOfSpeech), w.PartOfSpeech].Root])).Syllables.Count);

        Assert.All(Enumerable.Range(0, 20).Select(Fresh), language => Assert.True(Syllables(language, common) < Syllables(language, rare)));
    }
}
