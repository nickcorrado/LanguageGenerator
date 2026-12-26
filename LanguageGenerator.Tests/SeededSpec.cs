using FsCheck;
using FsCheck.Fluent;

namespace LanguageGenerator.Tests;

/// <summary>A spec and the seed to generate a language that meets it from, said as what reproduces it on the command line.</summary>
internal sealed record SeededSpec(LanguageSpec Spec, int Seed)
{
    public override string ToString() => $"""
        The spec below with seed {Seed}. To reproduce it, save it as a file and run
          dotnet run --project LanguageGenerator.Cli -- {Seed} --spec <file>

        {SpecFile.Format(Spec)}
        """;

    /*
      a fifth of the settings, each fixed to one value or two, an inventory to a random handful of
      its sounds in random order, and the dropoffs to random numbers. It's drawn from how the
      settings are declared, so a new one is covered without a change here
     */
    public static Arbitrary<SeededSpec> Any { get; } = Arb.From(
        from parts in Gen.CollectToList(Settings.All.Where(s => Settings.InventoryOf(s) is null), setting =>
            Gen.Frequency((4, Gen.Constant<IReadOnlyList<Fixing>>([])), (1, Fixings(setting))))
        from seed in Gen.Choose(0, int.MaxValue - 1)
        select new SeededSpec(parts.SelectMany(p => p).Aggregate(LanguageSpec.Free, (spec, f) => spec.With(f.Setting, f.Values)), seed),
        Smaller);

    private sealed record Fixing(ISetting Setting, IReadOnlyList<object> Values);

    //an inventory is given half the time exactly and half the time as a few sounds it requires or
    //forbids, as one setting, so its sounds don't swamp the rest
    private static Gen<IReadOnlyList<Fixing>> Fixings(ISetting setting)
    {
        var values = Values(setting).Select(v => (IReadOnlyList<Fixing>)[new(setting, v)]);
        return Settings.SoundsOf(setting) is not [_, ..] sounds ? values : Gen.OneOf(values,
            from some in Some(sounds, 1, 4)
            from required in Gen.ListOf(Gen.Elements(true, false), some.Count)
            select (IReadOnlyList<Fixing>)[.. some.Zip(required, (sound, required) => new Fixing(sound.Has, [required]))]);
    }

    private static Gen<IReadOnlyList<object>> Values(ISetting setting) => setting switch
    {
        { AllValues: { } all } => Gen.Frequency((7, Some(all, 1, 1)), (3, Some(all, 2, 2))),
        _ when setting == Settings.Consonants => Some(Consonant.All, 1, 14).Select(One),
        _ when setting == Settings.Vowels => Some(Vowel.All, 1, 7).Select(One),
        _ when setting == Settings.Allophones => Some(Phoneme.Every, 0, 29).Select(One),
        _ when setting == Settings.ConsonantDropoff || setting == Settings.VowelDropoff => Gen.Choose(5, 64).Select(n => One(n / 100.0)),
        _ => throw new ArgumentException($"Nothing draws values for {setting.Name}.", nameof(setting)),
    };

    private static IReadOnlyList<object> One<T>(T value) where T : notnull => [value];

    //from the least to the most of these, in random order
    private static Gen<IReadOnlyList<T>> Some<T>(IReadOnlyList<T> all, int least, int most) =>
        from shuffled in Gen.Shuffle(all.AsEnumerable())
        from count in Gen.Choose(least, most)
        select (IReadOnlyList<T>)[.. shuffled.Take(count)];

    /*
      the spec with less fixed: without a run of its settings, the longest runs first, so that what
      doesn't matter goes quickly, and then with one setting allowed a single value, or an inventory
      without one of its sounds. The seed stays, since another draws another language
     */
    public static IEnumerable<SeededSpec> Smaller(SeededSpec seeded)
    {
        List<ISetting> settings = [.. seeded.Spec.Fixed.Keys];
        for (var run = settings.Count; run > 0; run /= 2)
        {
            foreach (var dropped in settings.Chunk(run))
            {
                yield return seeded with { Spec = dropped.Aggregate(seeded.Spec, (spec, setting) => spec.Unfix(setting)) };
            }
        }
        foreach (var (setting, values) in seeded.Spec.Fixed)
        {
            foreach (var fewer in Fewer(values))
            {
                yield return seeded with { Spec = seeded.Spec.With(setting, fewer) };
            }
        }
    }

    private static IEnumerable<IReadOnlyList<object>> Fewer(IReadOnlyList<object> values) => values switch
    {
        [_, _, ..] => values.Select(One),
        [IReadOnlyList<Consonant> sounds] => Without(sounds),
        [IReadOnlyList<Vowel> sounds] => Without(sounds),
        [IReadOnlyList<Phoneme> sounds] => Without(sounds),
        _ => [],
    };

    //an inventory needs a sound, so its last stays
    private static IEnumerable<IReadOnlyList<object>> Without<T>(IReadOnlyList<T> sounds) =>
        sounds.Count < 2 ? [] : sounds.Select((_, i) => One((IReadOnlyList<T>)[.. sounds.Take(i), .. sounds.Skip(i + 1)]));
}
