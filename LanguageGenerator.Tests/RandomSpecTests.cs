using FsCheck;
using FsCheck.Fluent;
using Xunit.Abstractions;

namespace LanguageGenerator.Tests;

//random specs, each refused or met, in a class of their own since it's the longest test there is,
//and xUnit runs a class's tests one after another
public class RandomSpecTests(ITestOutputHelper output)
{
    /*
      any spec is either refused, or met: a spec that's neither is missing a rule, or a value is
      written in wrongly. One that isn't met is shrunk to the few settings that matter
     */
    [Fact]
    public void Generate_RandomSpecs_AreEachRefusedOrMet()
    {
        var refused = 0;
        bool Refused(LanguageSpec spec)
        {
            if (spec.Problems().Count == 0)
            {
                return false;
            }
            Interlocked.Increment(ref refused);
            return true;
        }

        Properties.Check(output, 230, Prop.ForAll(SeededSpec.Any, seeded => Prop.When(!Refused(seeded.Spec), () =>
        {
            var language = Generator.Generate(seeded.Seed, seeded.Spec);
            SpecTests.AssertMeets(language, seeded.Spec);
            RelatedStageTests.AssertKeepsTheRules(language);
        }).Collect($"fixing {seeded.Spec.Fixed.Count / 10 * 10} settings or more")));
        output.WriteLine($"{refused} more were refused.");
    }

    //a random spec written as JSON reads back as the same spec, so a failing one can be reproduced
    //from what the test above reports
    [Fact]
    public void Format_RandomSpecs_ParseBackToTheSameSpec()
    {
        Properties.Check(output, 300, Prop.ForAll(SeededSpec.Any, seeded =>
        {
            var json = SpecFile.Format(seeded.Spec);
            Assert.Equal(json, SpecFile.Format(SpecFile.Parse(json)));
        }));
    }

    /*
      nothing else says when shrinking stops working, since it only runs once a spec fails. Here
      'failing' takes two settings and one value of each, whatever else a spec fixes
     */
    [Fact]
    public void Smaller_SpecsFailingForTwoSettings_ShrinkToThoseTwo()
    {
        static bool Fails(LanguageSpec spec) =>
            spec.Allowed(Settings.PluralProcess)?.Contains(ProcessKind.Mutation) == true
            && spec.Allowed(Settings.Consonants) is [IReadOnlyList<Consonant> consonants] && consonants.Contains(Consonant.w);
        var least = SpecFile.Format(LanguageSpec.Free.Fix(Settings.Consonants, [Consonant.w]).Fix(Settings.PluralProcess, ProcessKind.Mutation));

        Assert.All(SeededSpec.Any.Generator.Sample(20), seeded =>
        {
            var failing = seeded with
            {
                Spec = seeded.Spec.Fix(Settings.Consonants, [Consonant.p, Consonant.w, Consonant.t]).Fix(Settings.PluralProcess, ProcessKind.None, ProcessKind.Mutation),
            };
            while (SeededSpec.Smaller(failing).FirstOrDefault(s => Fails(s.Spec)) is { } smaller)
            {
                failing = smaller;
            }
            Assert.Equal(least, SpecFile.Format(failing.Spec));
        });
    }
}
