/*
  Builds LanguageGenerator/Data/frequencies.tsv, how often each English lemma is used, from Google
  Books Ngram's English 1-grams (the 2020 release) and WordNet 3.0's exception lists and index.
  Run it from the repository's root:

    dotnet run tools/Frequencies.cs -- <work folder> LanguageGenerator/Data/frequencies.tsv

  It streams the shards with lowercase words in them, about 5.5 GB, never saving them, and keeps in the work folder only the
  tagged lowercase forms counted often enough since FirstYear, one file per shard, so a run that
  fails partway starts again where it stopped. It downloads WordNet's 11.5 MB release into the
  work folder too. See LanguageGenerator/Data/NOTICE.md for both sources' terms
 */
using System.Formats.Tar;
using System.IO.Compression;

if (args is not [var work, var output])
{
    Console.Error.WriteLine("usage: dotnet run tools/Frequencies.cs -- <work folder> <output file>");
    return 1;
}

//counted only from here on, since books keep words like 'upon' commoner than speech does
const int FirstYear = 1980;
//a form counted less often than this since FirstYear is dropped, which keeps OCR errors out
const long FewestUses = 1000;
//how many lemmas the table keeps, the commonest first
const int Lemmas = 10000;
/*
  the release's 24 shards are split by alphabetical range, though unsorted inside, so digits and
  capitals fill the first 15 and lowercase words start partway through the 16th
 */
const int Shards = 24, FirstLowercaseShard = 15;
IEnumerable<int> lowercaseShards = Enumerable.Range(FirstLowercaseShard, Shards - FirstLowercaseShard);

//lowercase English letters only, so no capitalized, hyphenated or misread forms
var letters = System.Buffers.SearchValues.Create("abcdefghijklmnopqrstuvwxyz");

Directory.CreateDirectory(work);
using var http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };

//Ngram's tags for the parts of speech roots are coined for, with WordNet's file suffix and the table's name
var parts = new Dictionary<string, (string WordNet, string Table)>
{
    ["NOUN"] = ("noun", "noun"),
    ["VERB"] = ("verb", "verb"),
    ["ADJ"] = ("adj", "adjective"),
    ["ADV"] = ("adv", "adverb"),
};

await Parallel.ForEachAsync(lowercaseShards, new ParallelOptions { MaxDegreeOfParallelism = 4 }, async (shard, cancel) =>
{
    var path = Path.Combine(work, $"forms-{shard:D2}.tsv");
    if (File.Exists(path))
    {
        return;
    }
    var url = $"http://storage.googleapis.com/books/ngrams/books/20200217/eng/1-{shard:D5}-of-{Shards:D5}.gz";
    using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancel);
    response.EnsureSuccessStatusCode();
    await using var gzip = new GZipStream(await response.Content.ReadAsStreamAsync(cancel), CompressionMode.Decompress);
    using var reader = new StreamReader(gzip);

    var kept = new List<string>();
    long lines = 0;
    while (await reader.ReadLineAsync(cancel) is { } line)
    {
        lines++;
        //a line is the 1-gram, then year,count,volumes for each year it's found in, separated by tabs
        var tab = line.IndexOf('\t');
        var underscore = tab < 0 ? -1 : line.LastIndexOf('_', tab);
        if (underscore <= 0 || !parts.ContainsKey(line[(underscore + 1)..tab]) || line.AsSpan(0, underscore).ContainsAnyExcept(letters))
        {
            continue;
        }
        long count = 0;
        foreach (var year in line[(tab + 1)..].Split('\t'))
        {
            var first = year.IndexOf(',');
            var second = year.IndexOf(',', first + 1);
            if (int.Parse(year.AsSpan(0, first)) >= FirstYear)
            {
                count += long.Parse(year.AsSpan(first + 1, second - first - 1));
            }
        }
        if (count >= FewestUses)
        {
            kept.Add($"{line[..underscore]}\t{line[(underscore + 1)..tab]}\t{count}");
        }
    }
    await File.WriteAllLinesAsync(path + ".partial", kept, cancel);
    File.Move(path + ".partial", path);
    Console.WriteLine($"shard {shard}: {lines:N0} lines, {kept.Count:N0} forms kept");
});

var wordNet = Path.Combine(work, "wordnet");
if (!Directory.Exists(wordNet))
{
    Directory.CreateDirectory(wordNet);
    await using var tarball = await http.GetStreamAsync("https://wordnetcode.princeton.edu/3.0/WordNet-3.0.tar.gz");
    await using var tar = new GZipStream(tarball, CompressionMode.Decompress);
    await TarFile.ExtractToDirectoryAsync(tar, wordNet, overwriteFiles: true);
}
string WordNetFile(string name) => Directory.EnumerateFiles(wordNet, name, SearchOption.AllDirectories).Single();

//each part of speech's lemmas, and its irregular forms with the lemma each is a form of
var lemmas = new Dictionary<string, HashSet<string>>();
var exceptions = new Dictionary<string, Dictionary<string, string>>();
foreach (var (wordNetPart, _) in parts.Values)
{
    //an index's license runs a few lines at its top, each starting with a space
    lemmas[wordNetPart] = File.ReadLines(WordNetFile($"index.{wordNetPart}")).Where(l => !l.StartsWith(' ')).Select(l => l[..l.IndexOf(' ')]).ToHashSet();
    exceptions[wordNetPart] = [];
    foreach (var line in File.ReadLines(WordNetFile($"{wordNetPart}.exc")))
    {
        //a form may be of more than one lemma, as axes is of ax and axis, and the first is taken
        var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        exceptions[wordNetPart].TryAdd(words[0], words[1]);
    }
}

//WordNet's own rules for taking off a regular ending, as its morphy does
var endings = new Dictionary<string, (string Off, string On)[]>
{
    ["noun"] = [("s", ""), ("ses", "s"), ("xes", "x"), ("zes", "z"), ("ches", "ch"), ("shes", "sh"), ("men", "man"), ("ies", "y")],
    ["verb"] = [("s", ""), ("ies", "y"), ("es", "e"), ("es", ""), ("ed", "e"), ("ed", ""), ("ing", "e"), ("ing", "")],
    ["adj"] = [("er", ""), ("est", ""), ("er", "e"), ("est", "e")],
    ["adv"] = [],
};

//the lemma a form is of: an irregular form's, the form itself if it's a lemma, or what's left once a regular ending is off
string? LemmaOf(string form, string part)
{
    if (exceptions[part].TryGetValue(form, out var irregular))
    {
        return irregular;
    }
    if (lemmas[part].Contains(form))
    {
        return form;
    }
    return endings[part].Where(e => form.EndsWith(e.Off) && form.Length > e.Off.Length)
        .Select(e => form[..^e.Off.Length] + e.On).FirstOrDefault(lemmas[part].Contains);
}

var counts = new Dictionary<(string Lemma, string Part), long>();
long unmatched = 0;
foreach (var file in lowercaseShards.Select(shard => Path.Combine(work, $"forms-{shard:D2}.tsv")))
{
    foreach (var line in File.ReadLines(file))
    {
        var fields = line.Split('\t');
        var (wordNetPart, tablePart) = parts[fields[1]];
        var count = long.Parse(fields[2]);
        if (LemmaOf(fields[0], wordNetPart) is { } lemma)
        {
            counts[(lemma, tablePart)] = counts.GetValueOrDefault((lemma, tablePart)) + count;
        }
        else
        {
            unmatched += count;
        }
    }
}

var table = counts.OrderByDescending(c => c.Value).ThenBy(c => c.Key.Lemma, StringComparer.Ordinal).ThenBy(c => c.Key.Part, StringComparer.Ordinal).Take(Lemmas).ToList();
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!);
await File.WriteAllLinesAsync(output, [
    "# How often each English lemma is used: its count in Google Books Ngram's English 1-grams (2020)",
    $"# since {FirstYear}, summed over its forms by WordNet 3.0's exception lists and endings. Made by",
    "# tools/Frequencies.cs; see NOTICE.md beside this file for both sources' terms.",
    .. table.Select(c => $"{c.Key.Lemma}\t{c.Key.Part}\t{c.Value}"),
]);
Console.WriteLine($"{counts.Count:N0} lemmas, {table.Count:N0} kept; {unmatched:N0} uses of forms with no WordNet lemma left out");
return 0;
