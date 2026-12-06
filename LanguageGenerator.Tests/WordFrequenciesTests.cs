namespace LanguageGenerator.Tests;

public class WordFrequenciesTests
{
    private static readonly WordFrequencies English = WordFrequencies.English;

    [Fact]
    public void RankOf_TheCommonestWord_IsOne()
    {
        var (lemma, partOfSpeech) = English.Commonest[0];

        Assert.Equal(1, English.RankOf(lemma, partOfSpeech));
    }

    [Fact]
    public void RankOf_AMeaningWithAGloss_IsItsPlainMeanings()
    {
        Assert.Equal(English.RankOf("sleep", PartOfSpeech.Verb), English.RankOf("sleep.HON", PartOfSpeech.Verb));
    }

    [Fact]
    public void RankOf_AWordCountedOnlyAsAnotherPartOfSpeech_TakesThatRank()
    {
        var adjectives = English.Commonest.Where(w => w.PartOfSpeech == PartOfSpeech.Adjective).Select(w => w.Lemma);
        var onlyAdjective = adjectives.First(lemma => !English.Commonest.Contains((lemma, PartOfSpeech.Noun)));

        Assert.Equal(English.RankOf(onlyAdjective, PartOfSpeech.Adjective), English.RankOf(onlyAdjective, PartOfSpeech.Noun));
    }

    [Fact]
    public void RankOf_AWordTheTableLacks_IsRankedByItsLength()
    {
        Assert.True(English.RankOf("xq", PartOfSpeech.Noun) < English.RankOf("xqxqxqxqxqxqxq", PartOfSpeech.Noun));
        Assert.Equal(English.RankOf("xqxqxqxqx", PartOfSpeech.Noun), English.RankOf("each.other", PartOfSpeech.Noun));
    }
}
