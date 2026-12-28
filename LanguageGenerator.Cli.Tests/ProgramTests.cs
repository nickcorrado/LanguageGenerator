namespace LanguageGenerator.Cli.Tests;

/*
  runs the program itself, since printing a language exercises paths the library tests don't, like
  showing a negative affix on its own. Nothing else in the tests writes to the console, so taking
  it over for a moment is safe
 */
public class ProgramTests
{
    private static (int ExitCode, string Output) Run(params string[] args)
    {
        var entryPoint = typeof(GlossCommand).Assembly.EntryPoint!;
        var (originalOut, originalError) = (Console.Out, Console.Error);
        var output = new StringWriter();
        Console.SetOut(output);
        Console.SetError(output);
        try
        {
            return ((int)entryPoint.Invoke(null, [args])!, output.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    //--again takes no value, so the option after it is read as an option, and the run stops at the
    //bad provider, before it would read any file or call any model
    [Fact]
    public void Gloss_Again_IsAFlag()
    {
        var (exitCode, output) = Run("gloss", "missing.txt", "--again", "--provider", "nobody");

        Assert.Equal(1, exitCode);
        Assert.Contains("'nobody' isn't a provider", output);
    }

    //nothing listens on port 9, so no request gets through
    [Fact]
    public void Gloss_AgainWithNoServer_LeavesTheOutputAsItWas()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        var (english, clauses) = (Path.Combine(folder, "tale.txt"), Path.Combine(folder, "tale.clauses.txt"));
        File.WriteAllText(english, "The widow slept.");
        var glossed = $"# > The widow slept.\n{Clause}";
        File.WriteAllText(clauses, glossed);

        var (exitCode, output) = Run("gloss", english, "--again", "--provider", "openai", "--model", "none", "--base-url", "http://127.0.0.1:9/v1");

        Assert.Equal(1, exitCode);
        Assert.Contains("wasn't written", output);
        Assert.Equal(glossed, File.ReadAllText(clauses));
    }

    //run as a process of its own, since what's tested is the bytes it writes to a pipe
    [Fact]
    public void Main_Piped_WritesUtf8()
    {
        var start = new System.Diagnostics.ProcessStartInfo("dotnet", [typeof(GlossCommand).Assembly.Location, "11"])
        {
            RedirectStandardOutput = true,
            StandardOutputEncoding = new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true),
        };
        using var process = System.Diagnostics.Process.Start(start)!;

        var output = process.StandardOutput.ReadToEnd();

        Assert.Contains("ˈ", output);
        Assert.StartsWith("Seed: 11", output);
    }

    [Fact]
    public void Main_AnySeed_DescribesTheLanguageWithoutFailing()
    {
        foreach (var seed in Enumerable.Range(0, 100))
        {
            var (exitCode, output) = Run(seed.ToString());

            Assert.Equal(0, exitCode);
            Assert.StartsWith($"Seed: {seed}", output);
            Assert.Contains("'the dog didn't see the cat'", output);
        }
    }

    //how a sentence is said is the one line in brackets, under the sentence
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Main_Phonetic_AddsHowEachSentenceIsSaid(bool phonetic)
    {
        var (exitCode, output) = phonetic ? Run("7", "--phonetic") : Run("7");

        Assert.Equal(0, exitCode);
        Assert.Equal(phonetic, output.Split(Environment.NewLine).Any(line => line.StartsWith('[') && line.EndsWith(']')));
    }

    [Fact]
    public void Main_Spec_FixesWhatItSays()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        var spec = Path.Combine(folder, "spec.json");
        File.WriteAllText(spec, """{ "syllable-template": "CVF", "consonants": ["t", "k", "n", "s", "m", "l", "p"] }""");

        var (exitCode, output) = Run("7", "--spec", spec);

        Assert.Equal(0, exitCode);
        Assert.Contains("CVF: C[tknsmlp]", output);
    }

    [Theory]
    [InlineData("""{ "syllable-template": "CV", "coda-restriction": "Nasals" }""", "can't be met")]
    [InlineData("""{ "word-order": "SOV" }""", "isn't a setting")]
    public void Main_BadSpec_SaysWhyAndFails(string json, string message)
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        var spec = Path.Combine(folder, "spec.json");
        File.WriteAllText(spec, json);

        var (exitCode, output) = Run("7", "--spec", spec);

        Assert.Equal(1, exitCode);
        Assert.Contains(message, output);
    }

    [Fact]
    public void Main_SpecWithoutAFile_ShowsTheUsage() =>
        Assert.Contains("Usage:", Run("7", "--spec").Output);

    //a clause, and the same language with and without its noun file, whose only difference can be
    //the gender on the adjective and verb
    private static readonly string Clause = "widow slept\n  sleep.PST  subject:(widow big)  hearer:equal.distant\n";

    [Fact]
    public void Translate_FindsTheNounFileBesideTheClauses()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        var clauses = Path.Combine(folder, "tale.clauses.txt");
        File.WriteAllText(clauses, Clause);

        var seed = Enumerable.Range(0, 200).Select(s => s.ToString()).First(s =>
        {
            File.Delete(Path.Combine(folder, "tale.nouns.txt"));
            var without = Run("translate", clauses, s).Output;
            File.WriteAllText(Path.Combine(folder, "tale.nouns.txt"), "widow F");
            return without != Run("translate", clauses, s).Output;
        });

        Assert.Contains("F", Run("translate", clauses, seed).Output);
    }

    [Fact]
    public void Translate_NounsOption_NamesAnyFile_AndMustExist()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        var clauses = Path.Combine(folder, "tale.clauses.txt");
        File.WriteAllText(clauses, Clause);
        var shared = Path.Combine(folder, "world.txt");
        File.WriteAllText(shared, "widow F");

        Assert.Equal(0, Run("translate", clauses, "11", "--nouns", shared).ExitCode);
        Assert.Equal(1, Run("translate", clauses, "11", "--nouns", Path.Combine(folder, "missing.txt")).ExitCode);
    }

    [Fact]
    public void Translate_ABadNounFile_NamesItself()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        var clauses = Path.Combine(folder, "tale.clauses.txt");
        File.WriteAllText(clauses, Clause);
        var nouns = Path.Combine(folder, "tale.nouns.txt");
        File.WriteAllText(nouns, "widow WOMAN");

        var (exitCode, output) = Run("translate", clauses, "11");

        Assert.Equal(1, exitCode);
        Assert.Contains(nouns, output);
        Assert.Contains("'WOMAN' isn't a tag", output);
    }

    [Fact]
    public void Translate_AName_NeedsHowItsSaid_FromTheNounFile()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        var clauses = Path.Combine(folder, "tale.clauses.txt");
        File.WriteAllText(clauses, "Marta slept\n  sleep.PST  subject:Marta  hearer:equal.distant\n");
        var nouns = Path.Combine(folder, "tale.nouns.txt");

        var (exitCode, output) = Run("translate", clauses, "11");

        Assert.Equal(1, exitCode);
        Assert.Contains(nouns, output);
        Assert.Contains("Marta is a name", output);

        File.WriteAllText(nouns, "Marta F /ˈmɑɹtə/");
        (exitCode, output) = Run("translate", clauses, "11");

        Assert.Equal(0, exitCode);
        Assert.Contains("Marta", output);
    }

    [Theory]
    [InlineData("hollow.clauses.txt", "hollow.nouns.txt")]
    [InlineData("hollow.txt", "hollow.nouns.txt")]
    public void NounsPathFor_SitsBesideTheClauses(string clauses, string nouns)
    {
        Assert.Equal(Path.Combine("examples", nouns), GlossCommand.NounsPathFor(Path.Combine("examples", clauses)));
    }

    [Fact]
    public void Main_TranslatingTheExampleScene_GlossesEveryClause()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "scene.txt");
        var clauses = ClauseFile.Parse(File.ReadAllText(path)).Count;

        var (exitCode, output) = Run("translate", path, "11");

        Assert.Equal(0, exitCode);
        Assert.Equal(clauses, output.Split(Environment.NewLine).Count(line => line.StartsWith('\'')));
    }
}
