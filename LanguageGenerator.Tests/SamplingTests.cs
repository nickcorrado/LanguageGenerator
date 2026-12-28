namespace LanguageGenerator.Tests;

public class SamplingTests
{
    [Fact]
    public void Categorical_ManyDraws_FollowTheWeights()
    {
        var rand = new Random(1);
        (string Value, int Weight)[] weights = [("a", 3), ("b", 1)];

        var drawn = Enumerable.Range(0, 20000).Count(_ => Sampling.Categorical(rand, weights) == "a");

        var (least, most) = Binomial.Range(20000, 0.75, 1e-6);
        Assert.InRange(drawn, least, most);
    }

    [Fact]
    public void Categorical_ZeroWeight_IsNeverDrawn()
    {
        var rand = new Random(1);
        (string Value, int Weight)[] weights = [("a", 1), ("never", 0), ("b", 1)];

        Assert.DoesNotContain("never", Enumerable.Range(0, 2000).Select(_ => Sampling.Categorical(rand, weights)));
    }

    [Fact]
    public void TruncatedGeometric_ManyDraws_DecayByAConstantRatio()
    {
        var rand = new Random(1);
        var counts = new int[3];
        for (int i = 0; i < 30000; i++)
        {
            counts[Sampling.TruncatedGeometric(rand, 3, 0.2)]++;
        }

        //each index is 0.8 times as likely as the one before, normalized over the three: 1, 0.8, 0.64
        double[] expected = [1 / 2.44, 0.8 / 2.44, 0.64 / 2.44];
        Assert.All(Enumerable.Range(0, 3), i =>
        {
            var (least, most) = Binomial.Range(30000, expected[i], 1e-6);
            Assert.InRange(counts[i], least, most);
        });
    }

    //a random number at either end of its range, where rounding could push an index out of bounds
    [Theory]
    [InlineData(1, 0.3)]
    [InlineData(25, 0.09)]
    [InlineData(25, 0.999)]
    [InlineData(25, 1e-9)]
    [InlineData(25, 1e-300)]
    [InlineData(1000, 0.5)]
    public void TruncatedGeometric_ExtremeDraws_StayInRange(int max, double p)
    {
        Assert.Equal(0, Sampling.TruncatedGeometric(new Fixed(0), max, p));
        Assert.InRange(Sampling.TruncatedGeometric(new Fixed(Math.BitDecrement(1)), max, p), 0, max - 1);
    }

    //a Random that always gives the same number
    private sealed class Fixed(double value) : Random
    {
        public override double NextDouble() => value;
    }

    [Fact]
    public void TruncatedGeometric_ATinyProbability_IsNearlyUniform()
    {
        var rand = new Random(1);

        var zeros = Enumerable.Range(0, 30000).Count(_ => Sampling.TruncatedGeometric(rand, 4, 1e-300) == 0);

        var (least, most) = Binomial.Range(30000, 0.25, 1e-6);
        Assert.InRange(zeros, least, most);
    }

    [Fact]
    public void TruncatedGeometric_ProbabilityOne_AlwaysGivesZero()
    {
        var rand = new Random(1);

        Assert.All(Enumerable.Range(0, 100), _ => Assert.Equal(0, Sampling.TruncatedGeometric(rand, 5, 1)));
    }

    [Fact]
    public void DisplacedPoisson_ManyDraws_MatchOnePlusAPoissonCount()
    {
        var rand = new Random(1);
        var counts = new int[21];
        for (int i = 0; i < 30000; i++)
        {
            counts[Sampling.DisplacedPoisson(rand, 1, 20)]++;
        }

        //with a mean of 1, P(0) = P(1) = 1/e and P(2) = 1/2e; cutting it off at 20 changes nothing a double holds
        double[] expected = [0, 1 / Math.E, 1 / Math.E, 1 / (2 * Math.E)];
        Assert.All(Enumerable.Range(1, 3), i =>
        {
            var (least, most) = Binomial.Range(30000, expected[i], 1e-6);
            Assert.InRange(counts[i], least, most);
        });
    }

    [Fact]
    public void DisplacedPoisson_MeanZero_AlwaysGivesOne()
    {
        var rand = new Random(1);

        Assert.All(Enumerable.Range(0, 100), _ => Assert.Equal(1, Sampling.DisplacedPoisson(rand, 0, 5)));
    }

    [Fact]
    public void DisplacedPoisson_LargeMean_NeverExceedsTheMax()
    {
        var rand = new Random(1);

        Assert.All(Enumerable.Range(0, 1000), _ => Assert.InRange(Sampling.DisplacedPoisson(rand, 4, 3), 1, 3));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(3, -0.5)]
    [InlineData(3, double.NaN)]
    [InlineData(3, double.PositiveInfinity)]
    public void DisplacedPoisson_OutOfRange_Throws(int max, double lambda)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Sampling.DisplacedPoisson(new Random(1), lambda, max));
    }

    [Theory]
    [InlineData(0, 0.5)]
    [InlineData(3, 0)]
    [InlineData(3, -0.1)]
    [InlineData(3, 1.5)]
    [InlineData(3, double.NaN)]
    public void TruncatedGeometric_OutOfRange_Throws(int max, double p)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Sampling.TruncatedGeometric(new Random(1), max, p));
    }

    [Fact]
    public void For_SameSeedAndKey_GivesTheSameDrawsOnEveryRun()
    {
        //pinned, because the whole point is that this never changes: string.GetHashCode would give
        //a different number in every process
        Assert.Equal(1643044333, Sampling.For(42, "Noun:dog").Next());
    }

    [Fact]
    public void For_DifferentKeys_GiveDifferentDraws()
    {
        var draws = Enumerable.Range(0, 1000).Select(i => Sampling.For(42, $"Noun:word{i}").Next()).ToHashSet();

        Assert.Equal(1000, draws.Count);
    }
}
