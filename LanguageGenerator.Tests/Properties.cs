using FsCheck;
using FsCheck.Fluent;
using Microsoft.FSharp.Collections;
using Microsoft.FSharp.Core;
using Xunit.Abstractions;

namespace LanguageGenerator.Tests;

/// <summary>Runs a property over random cases, shrinking one that fails to the least that still does.</summary>
internal static class Properties
{
    /*
      the variable that turns the usual run into an exploratory one: how many cases to try, drawn
      afresh each time, where the usual run always tries the same few
     */
    private const string Explore = "LANGUAGEGENERATOR_EXPLORE";

    //cases the property refuses don't count toward how many are tried, and it fails if it refuses nearly all
    private const int RefusedAtMostPerCase = 10;

    public static void Check(ITestOutputHelper output, int cases, Property property)
    {
        var explored = Environment.GetEnvironmentVariable(Explore) is { Length: > 0 } count ? int.Parse(count) : (int?)null;
        var tried = explored ?? cases;
        var config = Config.Default.WithMaxTest(tried).WithMaxRejected(tried * RefusedAtMostPerCase)
            .WithParallelRunConfig(new ParallelRunConfig(Environment.ProcessorCount))
            .WithRunner(new Reporter(output));
        property.Check(explored is null ? config.WithReplay(2026, 1) : config);
    }

    //says how the cases fell in the test's output, and fails the test with the shrunk case alone,
    //since the one it was shrunk from is long and says no more
    private sealed class Reporter(ITestOutputHelper output) : IRunner
    {
        public void OnStartFixture(Type fixture) { }
        public void OnArguments(int test, FSharpList<object> arguments, FSharpFunc<int, FSharpFunc<FSharpList<object>, string>> format) { }
        public void OnShrink(FSharpList<object> arguments, FSharpFunc<FSharpList<object>, string> format) { }

        public void OnFinished(string name, TestResult result)
        {
            switch (result)
            {
                case TestResult.Passed passed:
                    output.WriteLine($"{passed.Item1.NumberOfTests} cases passed.");
                    foreach (var (share, labels) in passed.Item1.Stamps)
                    {
                        output.WriteLine($"{share,3}% {string.Join(", ", labels)}");
                    }
                    break;
                case TestResult.Failed failed:
                    var why = failed.Item4 is Outcome.Failed { Item: var e } ? e.ToString() : failed.Item4.ToString();
                    Assert.Fail($"""
                        Failed on case {failed.Item1.NumberOfTests}, shrunk {failed.Item1.NumberOfShrinks} times to:

                        {string.Join(Environment.NewLine, failed.Item3)}

                        {why}
                        """);
                    break;
                case TestResult.Exhausted exhausted:
                    Assert.Fail($"Only {exhausted.Item.NumberOfTests} cases weren't refused, too few to say the property holds.");
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(result), result, null);
            }
        }
    }
}
