using LanguageGenerator;
using LanguageGenerator.Cli;

/*
  pass a seed to regenerate the same language; without one, a fresh seed is picked and printed.
  "translate <file> [seed]" translates a file of clauses (see ClauseFile) instead of describing
  the language, with the noun file (see NounFile) that --nouns names or else the one beside it, and
  the verb file (see VerbFile) that --verbs names or else the one beside it, and
  "gloss <english.txt>" writes such files from English (see Glosser). Either of the first two takes
  --spec with a JSON file fixing some of the language's settings (see SpecFile), and --phonetic, which
  adds how each sentence is said beneath it
 */
//IPA is outside Windows' usual code pages, which would write each of its letters as '?'
Console.OutputEncoding = System.Text.Encoding.UTF8;
if (args is ["gloss", .. var glossArguments])
{
    return await GlossCommand.Run(glossArguments);
}
const string Usage = "Usage: LanguageGenerator.Cli [seed] [--spec file] [--phonetic], or LanguageGenerator.Cli translate <file> [seed] [--nouns file] [--verbs file] [--spec file] [--phonetic], where the seed is an integer, or LanguageGenerator.Cli gloss <english.txt>. --phonetic adds how each sentence is said.";
//an option and the file after it, taken out of the arguments
string? Option(string name)
{
    if (Array.IndexOf(args, name) is not (>= 0 and var at))
    {
        return null;
    }
    var value = at + 1 < args.Length ? args[at + 1] : null;
    args = [.. args[..at], .. args[Math.Min(at + 2, args.Length)..]];
    return value ?? "";
}
//a flag with no value, taken out of the arguments
bool Flag(string name)
{
    var at = Array.IndexOf(args, name);
    if (at >= 0)
    {
        args = [.. args[..at], .. args[(at + 1)..]];
    }
    return at >= 0;
}
var phonetic = Flag("--phonetic");
var nounsArgument = Option("--nouns");
var verbsArgument = Option("--verbs");
var specArgument = Option("--spec");
if (nounsArgument == "" || verbsArgument == "" || specArgument == "")
{
    Console.Error.WriteLine(Usage);
    return 1;
}
var translating = args.Length > 0 && args[0] == "translate";
if (translating && args.Length < 2)
{
    Console.Error.WriteLine(Usage);
    return 1;
}
var seedArgument = translating ? args.ElementAtOrDefault(2) : args.ElementAtOrDefault(0);
int seed;
if (seedArgument is null)
{
    seed = Random.Shared.Next();
}
else if (!int.TryParse(seedArgument, out seed))
{
    Console.Error.WriteLine($"{Usage} Got '{seedArgument}'.");
    return 1;
}

IReadOnlyList<ClauseFile.Entry> script = [];
NounList nouns = NounList.None;
IReadOnlyDictionary<string, VerbClass> verbs = new Dictionary<string, VerbClass>();
if (translating)
{
    var path = args[1];
    var nounsPath = nounsArgument ?? GlossCommand.NounsPathFor(path);
    var verbsPath = verbsArgument ?? GlossCommand.VerbsPathFor(path);
    try
    {
        script = ClauseFile.Parse(File.ReadAllText(path));
        path = nounsPath;
        if (nounsArgument is not null || File.Exists(nounsPath))
        {
            nouns = NounFile.Parse(File.ReadAllText(nounsPath));
        }
        path = verbsPath;
        if (verbsArgument is not null || File.Exists(verbsPath))
        {
            verbs = VerbFile.Parse(File.ReadAllText(verbsPath));
        }
    }
    catch (Exception e) when (e is IOException or UnauthorizedAccessException or ClauseFormatException)
    {
        Console.Error.WriteLine($"{path}: {e.Message}");
        return 1;
    }
    //a name is said from its pronunciation, which only the noun file can give
    if (ClauseVocabulary.Nouns(script).FirstOrDefault(n => Name.LooksLike(n.Noun) && !nouns.Pronunciations.ContainsKey(n.Noun)) is ({ } unsaid, _))
    {
        Console.Error.WriteLine($"{nounsPath}: {unsaid} is a name, so it needs a line saying how it's said, in IPA, as in Marta F /ˈmɑɹtə/.");
        return 1;
    }
}

var spec = LanguageSpec.Free;
if (specArgument is not null)
{
    try
    {
        spec = SpecFile.Parse(File.ReadAllText(specArgument));
    }
    catch (Exception e) when (e is IOException or UnauthorizedAccessException or SpecException)
    {
        Console.Error.WriteLine($"{specArgument}: {e.Message}");
        return 1;
    }
    if (spec.Problems() is [_, ..] problems)
    {
        Console.Error.WriteLine($"{specArgument} can't be met:");
        foreach (var problem in problems)
        {
            Console.Error.WriteLine($"  {problem}");
        }
        return 1;
    }
    foreach (var warning in spec.Warnings())
    {
        Console.Error.WriteLine($"{specArgument}: {warning}");
    }
}

Console.WriteLine($"Seed: {seed}");

var lang = Generator.Generate(seed, spec);

if (translating)
{
    lang = lang.Classified(nouns, verbs);
    foreach (var entry in script)
    {
        Console.WriteLine();
        Console.WriteLine(Syntax.Realize(lang, entry.Utterance, entry.Translation).Interlinear(phonetic));
    }
    return 0;
}

LanguageDescription.Write(lang, Console.Out, phonetic);
return 0;
