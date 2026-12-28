using FsCheck.Fluent;
using Xunit.Abstractions;

namespace LanguageGenerator.Tests;

//random clause file entries, each refused or said, in a class of their own since they take a while
public class RandomClauseTests(ITestOutputHelper output)
{
    //the sample, knowing what the entries' nouns and verbs mean: some nouns of each class, a derived
    //one and a name, and verbs with each kind of tag
    private static readonly Lazy<IReadOnlyList<Language>> languages = new(() =>
    {
        var nouns = NounFile.Parse("woman F\nking M\nhunter HUM hunt-AGT\ndog ANIM\nMarta F /ˈmɑɹtə/");
        var verbs = VerbFile.Parse("like EMO\nwant DESID\nknow COG\nsee PERC\nturn ALT.MID\nopen ALT.LOW\nboil ALT.HIGH\nwash BODY");
        return [.. GeneratedLanguages.Sample.Select(l => l.Classified(nouns, verbs))];
    });

    /*
      whatever the parser accepts can be said in every language: an entry that can't is one the
      parser should refuse, or something the realizer gets wrong
     */
    [Fact]
    public void Realize_RandomEntriesThatParse_AreSaidInEveryLanguage()
    {
        Properties.Check(output, 1000, Prop.ForAll(GlossedEntry.Any, entry => Prop.When(entry.Utterance.HasValue, () =>
        {
            for (var seed = 0; seed < languages.Value.Count; seed++)
            {
                try
                {
                    var said = Syntax.Realize(languages.Value[seed], entry.Utterance.GetValueOrDefault(), "");
                    Assert.NotEmpty(said.Words);
                    said.Interlinear(phonetic: true);
                }
                catch (Exception e)
                {
                    throw new InvalidOperationException($"It can't be said in the language from seed {seed}.", e);
                }
            }
        })));
    }

    //whatever the parser accepts means something: an entry with a part it ignores is one it should refuse
    [Fact]
    public void Parse_RandomEntries_IgnoresNothingInThem() =>
        Properties.Check(output, 5000, Prop.ForAll(GlossedEntry.Any, entry => Prop.When(entry.Utterance.HasValue, () => Assert.Empty(entry.Ignored()))));
}
