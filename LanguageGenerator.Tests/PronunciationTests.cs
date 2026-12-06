namespace LanguageGenerator.Tests;

//how a word from outside the language is said where it comes from, read from its IPA
public class PronunciationTests
{
    private static string Sounds(Pronunciation pronunciation) => string.Concat(pronunciation.Sounds.Select(s => s.IpaSymbol));

    [Theory]
    [InlineData("/ˈmɑɹtə/", "mɑɹtə", 0)]
    [InlineData("/'mɑɹtə/", "mɑɹtə", 0)]
    [InlineData("/ʃɑɹˈlɒt/", "ʃɑɹlɒt", 1)]
    [InlineData("/ˈdʒeɪn/", "ʤein", 0)]
    [InlineData("/ˈtʃɑɹlz/", "ʧɑɹlz", 0)]
    [InlineData("/ˈbʌtn̩/", "bʌtən", 0)]
    [InlineData("/ˈpiːtɚ/", "piːtəɹ", 0)]
    [InlineData("/ˈæn.əˌbɛl/", "ænəbɛl", 0)]
    [InlineData("/ˈɡɹeɪs/", "gɹeis", 0)]
    [InlineData("/ˈɔːlə/", "ɔlə", 0)]
    [InlineData("/ˈanna/", "anna", 0)]
    [InlineData("/ˈanːa/", "anna", 0)]
    [InlineData("/mɑɹtə/", "mɑɹtə", null)]
    public void Parse_ReadsTheSoundsAndWhichVowelIsStressed(string ipa, string sounds, int? stressed)
    {
        var pronunciation = Pronunciation.Parse(ipa, 1);

        Assert.Equal(sounds, Sounds(pronunciation));
        Assert.Equal(stressed, pronunciation.Stressed);
        Assert.Equal(ipa, pronunciation.ToString());
    }

    [Theory]
    [InlineData("mɑɹtə", "between slashes")]
    [InlineData("/ˈmɑˈɹtə/", "more than one stress")]
    [InlineData("/mɑɹtəˈ/", "ends with ˈ")]
    [InlineData("/ːmɑ/", "starts with ː")]
    [InlineData("/ɹ/", "no vowel")]
    [InlineData("/mɑ#tə/", "'#'")]
    [InlineData("/mɑ̩/", "isn't a consonant")]
    public void Parse_BadIpa_SaysWhatsWrong(string ipa, string message)
    {
        var error = Assert.Throws<ClauseFormatException>(() => Pronunciation.Parse(ipa, 4));

        Assert.Contains(message, error.Message);
        Assert.Contains("Line 4", error.Message);
    }
}
