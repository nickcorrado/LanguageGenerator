/*
  Builds LanguageGenerator/Data/concepts.tsv, the concepts colexification knows, and
  LanguageGenerator/Data/colexifications.tsv, how often each pair of them shares a word, from CLICS⁴
  (version 1.0) and Concepticon (version 3.4.0, the one CLICS⁴ maps its concepts to). Run it from the
  repository's root:

    dotnet run tools/Colexifications.cs -- <work folder> LanguageGenerator/Data

  It downloads CLICS⁴'s concept, colexification, value and language tables, about 50 MB zipped, and
  Concepticon's list of concept sets into the work folder, and reuses them on a later run. See
  LanguageGenerator/Data/NOTICE.md for both sources' terms
 */
using System.Globalization;
using System.IO.Compression;
using System.Text;

if (args is not [var work, var output])
{
    Console.Error.WriteLine("usage: dotnet run tools/Colexifications.cs -- <work folder> <data folder>");
    return 1;
}

const string Clics = "https://raw.githubusercontent.com/clics/clics4/v1.0/cldf";
const string Concepticon = "https://raw.githubusercontent.com/concepticon/concepticon-data/v3.4.0/concepticondata/concepticon.tsv";
/*
  a pair is kept only if languages of this many families colexify it, as CLICS's own networks are
  drawn, which leaves out what one family's history or one source's error joined
 */
const int FewestFamilies = 3;

//Concepticon's ontological categories for the parts of speech roots are coined for
var parts = new Dictionary<string, string>
{
    ["Person/Thing"] = "noun",
    ["Action/Process"] = "verb",
    ["Property"] = "adjective",
};

Directory.CreateDirectory(work);
using var http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };

//a file in the work folder, downloaded the first time, and unzipped if it comes zipped
async Task<string> Fetch(string url)
{
    var name = Path.GetFileName(new Uri(url).AbsolutePath);
    var path = Path.Combine(work, name.EndsWith(".zip") ? name[..^4] : name);
    if (File.Exists(path))
    {
        return path;
    }
    var bytes = await http.GetByteArrayAsync(url);
    if (name.EndsWith(".zip"))
    {
        using var zip = new ZipArchive(new MemoryStream(bytes));
        zip.Entries.Single().ExtractToFile(path + ".partial", overwrite: true);
    }
    else
    {
        await File.WriteAllBytesAsync(path + ".partial", bytes);
    }
    File.Move(path + ".partial", path);
    Console.WriteLine($"downloaded {name}");
    return path;
}

//a CSV file's rows as fields by column name, fields in quotes holding commas or doubled quotes
IEnumerable<Dictionary<string, string>> Rows(string path)
{
    string[]? header = null;
    foreach (var line in File.ReadLines(path))
    {
        var fields = Fields(line);
        if (header is null)
        {
            header = fields;
            continue;
        }
        yield return header.Zip(fields).ToDictionary(f => f.First, f => f.Second);
    }
}

static string[] Fields(string line)
{
    var fields = new List<string>();
    var field = new StringBuilder();
    var quoted = false;
    for (var i = 0; i < line.Length; i++)
    {
        var c = line[i];
        if (quoted)
        {
            if (c == '"' && i + 1 < line.Length && line[i + 1] == '"')
            {
                field.Append('"');
                i++;
            }
            else if (c == '"')
            {
                quoted = false;
            }
            else
            {
                field.Append(c);
            }
        }
        else if (c == '"')
        {
            quoted = true;
        }
        else if (c == ',')
        {
            fields.Add(field.ToString());
            field.Clear();
        }
        else
        {
            field.Append(c);
        }
    }
    fields.Add(field.ToString());
    return [.. fields];
}

var categories = File.ReadLines(await Fetch(Concepticon)).Skip(1).Select(l => l.Split('\t'))
    .ToDictionary(f => f[1], f => f[4]);

/*
  CLICS's concepts that are nouns, verbs or adjectives, by Concepticon's gloss, but for those that
  are two concepts some wordlist didn't tell apart, as BRAID (VERB) OR WEAVE (BASKET) is, which are
  each concept's colexification rather than a concept
 */
var concepts = new List<(string Id, string Gloss, string Part)>();
foreach (var row in Rows(await Fetch($"{Clics}/concepts.csv.zip")))
{
    var gloss = row["Concepticon_Gloss"];
    if (parts.TryGetValue(categories[gloss], out var part) && !gloss.Contains(" OR "))
    {
        concepts.Add((row["Concepticon_ID"], gloss, part));
    }
}
var partOf = concepts.ToDictionary(c => c.Gloss, c => c.Part);

//the pairs of concepts of one part of speech that enough families colexify
var pairs = new Dictionary<string, (string A, string B)>();
foreach (var row in Rows(await Fetch($"{Clics}/colexifications.csv.zip")))
{
    var (a, b) = (row["Source_Concept"], row["Target_Concept"]);
    if (int.Parse(row["Family_Count"]) >= FewestFamilies && partOf.TryGetValue(a, out var part) && partOf.GetValueOrDefault(b) == part)
    {
        pairs[row["ID"]] = string.CompareOrdinal(a, b) < 0 ? (a, b) : (b, a);
    }
}

var families = Rows(await Fetch($"{Clics}/languages.csv")).ToDictionary(r => r["ID"], r => r["Family"]);

/*
  a pair's values are a row for each language with words for both concepts, 0, and another, 1, for
  each one that colexifies them, so a language colexifies a pair if it has a 1 for it
 */
var colexifies = pairs.Keys.ToDictionary(id => id, _ => new Dictionary<string, bool>());
foreach (var row in Rows(await Fetch($"{Clics}/values.csv.zip")))
{
    if (colexifies.TryGetValue(row["Parameter_ID"], out var languages))
    {
        languages[row["Language_ID"]] = languages.GetValueOrDefault(row["Language_ID"]) || row["Value"] == "1";
    }
}

/*
  how often a pair is colexified: the share of each family's languages that do, averaged over the
  families with words for both, so a family with many languages in CLICS counts as one with few
 */
var rates = pairs.Select(p =>
{
    var byFamily = colexifies[p.Key].GroupBy(l => families[l.Key]).ToList();
    return (p.Value.A, p.Value.B, Rate: byFamily.Average(f => f.Count(l => l.Value) / (double)f.Count()), Families: byFamily.Count);
}).OrderByDescending(r => r.Rate).ThenBy(r => r.A, StringComparer.Ordinal).ThenBy(r => r.B, StringComparer.Ordinal).ToList();

Directory.CreateDirectory(output);
await File.WriteAllLinesAsync(Path.Combine(output, "concepts.tsv"), [
    "# The concepts CLICS⁴ counts colexifications of that are nouns, verbs or adjectives, but for those",
    "# joining two: each one's Concepticon ID, its Concepticon gloss and its part of speech, by",
    "# Concepticon's ontological category. Made by tools/Colexifications.cs; see NOTICE.md beside this",
    "# file for both sources' terms.",
    .. concepts.OrderBy(c => c.Gloss, StringComparer.Ordinal).Select(c => $"{c.Id}\t{c.Gloss}\t{c.Part}"),
]);
await File.WriteAllLinesAsync(Path.Combine(output, "colexifications.tsv"), [
    $"# Each pair of concepts in concepts.tsv of one part of speech that languages of {FewestFamilies} or more families",
    "# colexify in CLICS⁴: the two glosses, the share of languages that colexify them, averaged over",
    "# families, and how many families have words for both. Made by tools/Colexifications.cs; see",
    "# NOTICE.md beside this file for both sources' terms.",
    .. rates.Select(r => $"{r.A}\t{r.B}\t{r.Rate.ToString("0.####", CultureInfo.InvariantCulture)}\t{r.Families}"),
]);
Console.WriteLine($"{concepts.Count:N0} concepts, {rates.Count:N0} pairs");
return 0;
