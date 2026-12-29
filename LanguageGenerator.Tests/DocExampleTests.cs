namespace LanguageGenerator.Tests;

//the examples in the README and docs/clause-format.md, which readers copy, so each has to parse
public class DocExampleTests
{
    private const string Readme = "README.md";
    private const string ClauseFormat = "clause-format.md";

    //the columns of clause-format.md's tables that list names the format has, not examples of it
    private static readonly string[] NameColumns = ["Gloss", "Role", "Starts with"];

    private record Block(int Line, string Heading, string Text);

    //with the line each is at in its file, to find one that fails
    public static TheoryData<string, int, string> ClauseBlocks => Data([.. ClauseBlocksIn(Readme), .. ClauseBlocksIn(ClauseFormat)]);
    public static TheoryData<string, int, string> TableExamples => Data([.. CellsIn(ClauseFormat)]);

    [Fact]
    public void Docs_EachHaveClauseExamples()
    {
        Assert.NotEmpty(ClauseBlocksIn(Readme));
        Assert.NotEmpty(ClauseBlocksIn(ClauseFormat));
    }

    [Theory]
    [MemberData(nameof(ClauseBlocks))]
    public void Parse_BlockInTheDocs_ReadsItAsWritten(string file, int line, string example)
    {
        Assert.True(ClauseFile.Parse(example).Count > 0, $"{file} line {line} has no clauses.");
    }

    [Theory]
    [MemberData(nameof(TableExamples))]
    public void Parse_TableExampleInTheDocs_ReadsIt(string file, int line, string example)
    {
        Assert.True(ClauseFile.Parse($"x\n  {Heard(Whole(example))}").Count == 1, $"{file} line {line} isn't one clause.");
    }

    [Fact]
    public void Parse_NounFileInTheDocs_ReadsIt() => NounFile.Parse(BlockUnder("Noun files"));

    [Fact]
    public void Parse_VerbFileInTheDocs_ReadsIt() => Assert.NotEmpty(VerbFile.Parse(BlockUnder("Verb files")));

    //an example of what fills a role, in a clause with the rest of what it needs. Any other is a line of its own
    private static string Whole(string example) =>
        example.StartsWith("subject:") ? $"sleep  {example}"
        : example.StartsWith("object:") ? $"see  subject:cat  {example}"
        : example.StartsWith("adjective:") ? $"be  subject:cat  {example}"
        : example;

    //with the hearer the tables leave out to keep their examples short, as clause-format.md says
    private static string Heard(string clause) => clause.Contains("hearer:") ? clause : $"{clause}  hearer:equal.close";

    private static TheoryData<string, int, string> Data(IReadOnlyList<(string File, int Line, string Text)> examples)
    {
        var data = new TheoryData<string, int, string>();
        foreach (var (file, line, text) in examples)
        {
            data.Add(file, line, text);
        }
        return data;
    }

    private static string[] LinesOf(string file) => File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, file));

    private static string BlockUnder(string heading) => Assert.Single(BlocksIn(ClauseFormat), b => b.Heading == heading).Text;

    //the blocks of clauses, which are the only ones with glosses indented under a line
    private static IEnumerable<(string File, int Line, string Text)> ClauseBlocksIn(string file) =>
        BlocksIn(file).Where(b => b.Text.Contains("\n  ")).Select(b => (file, b.Line, b.Text));

    //each fenced block, with the line it starts at and the heading it's under
    private static List<Block> BlocksIn(string file)
    {
        var lines = LinesOf(file);
        List<Block> blocks = [];
        var heading = "";
        for (var i = 0; i < lines.Length; i++)
        {
            if (lines[i].StartsWith("```"))
            {
                var end = Array.IndexOf(lines, "```", i + 1);
                blocks.Add(new(i + 2, heading, string.Join('\n', lines[(i + 1)..end])));
                i = end;
            }
            else if (lines[i].StartsWith('#'))
            {
                heading = lines[i].TrimStart('#').Trim();
            }
        }
        return blocks;
    }

    //the table cells that are code and nothing else, but for the columns of names
    private static IEnumerable<(string File, int Line, string Text)> CellsIn(string file)
    {
        var lines = LinesOf(file);
        string[] headers = [];
        for (var i = 0; i < lines.Length; i++)
        {
            if (!lines[i].StartsWith('|'))
            {
                headers = [];
                continue;
            }
            var cells = lines[i].Trim('|').Split('|', StringSplitOptions.TrimEntries);
            if (headers.Length == 0)
            {
                headers = cells;
                continue;
            }
            foreach (var (header, cell) in headers.Zip(cells))
            {
                if (!NameColumns.Contains(header) && cell.Length > 1 && cell.IndexOf('`', 1) == cell.Length - 1 && cell[0] == '`')
                {
                    yield return (file, i + 1, cell.Trim('`'));
                }
            }
        }
    }
}
