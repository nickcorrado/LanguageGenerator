namespace LanguageGenerator.Tests;

//every value of every choice setting, fixed alone, in a class of its own since it grows with every
//setting, and xUnit runs a class's tests one after another
public class SettingValueTests
{
    [Fact]
    public void Generate_AnyChoiceSettingFixed_HasThatValue()
    {
        var cases =
            from setting in Settings.All
            where setting.AllValues is not null
            from value in setting.AllValues!
            //an inventory's sounds and counts are so many that one seed each is enough
            from seed in setting is ISetting<IReadOnlyList<Vowel>> or ISetting<IReadOnlyList<Consonant>> ? [1] : new[] { 1, 2 }
            select (Setting: setting, Value: value, Seed: seed);

        var failures = cases.ToList().AsParallel().AsOrdered().Select(c => Failure(c.Setting, c.Value, c.Seed)).OfType<string>().ToList();

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    //what went wrong fixing a setting to a value, or null if the language has it
    private static string? Failure(ISetting setting, object value, int seed)
    {
        try
        {
            var actual = setting.Read(Generator.Generate(seed, LanguageSpec.Free.With(setting, [value])));
            return value.Equals(actual) ? null : $"{setting.Name} fixed to {value} was {actual} from seed {seed}.";
        }
        catch (Exception e)
        {
            return $"{setting.Name} fixed to {value} threw from seed {seed}: {e}";
        }
    }
}
