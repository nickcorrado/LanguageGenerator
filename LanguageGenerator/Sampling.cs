using System.Text;

namespace LanguageGenerator;

/// <summary>
/// The distributions the generator draws from, each used where it fits the feature.
/// </summary>
public static class Sampling
{
    /*
      a Random for one key, like a word, that depends only on the seed and the key, so drawing for
      one key never shifts what's drawn for another. It hashes with FNV-1a because .NET randomizes
      string.GetHashCode per process, and these have to come out the same on every run
     */
    public static Random For(int seed, string key)
    {
        const ulong Offset = 14695981039346656037, Prime = 1099511628211;
        var hash = Offset;
        foreach (var b in Encoding.UTF8.GetBytes($"{seed}:{key}"))
        {
            hash = (hash ^ b) * Prime;
        }
        return new Random((int)(hash ^ (hash >> 32)));
    }

    //a value, with probability proportional to its weight: usually how many languages in a WALS
    //sample have it
    public static T Categorical<T>(Random rand, (T Value, int Weight)[] weights)
    {
        var roll = rand.Next(weights.Sum(w => w.Weight));
        foreach (var (value, weight) in weights)
        {
            if (roll < weight)
            {
                return value;
            }
            roll -= weight;
        }
        throw new System.Diagnostics.UnreachableException();
    }

    /*
      an index below max, where 0 is likeliest and each index after it is (1 - p) times as likely:
      a geometric distribution truncated at max. An index is at most r with probability
      (1 - (1 - p)^(r + 1)) / (1 - (1 - p)^max), and solving that for r turns one uniform draw into
      an index
     */
    public static int TruncatedGeometric(Random rand, int max, double p)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(max);
        //with p = 0 no index would be likelier than another, which isn't a dropoff at all
        if (!(p > 0 && p <= 1))
        {
            throw new ArgumentOutOfRangeException(nameof(p), p, "The probability must be in (0, 1].");
        }

        var uniform = rand.NextDouble();
        var ratio = 1 - p;
        return ratio switch
        {
            //only 0 is possible, and the logarithm below would be of 0
            0 => 0,
            //a p too small for a double to tell the ratio from 1 leaves every index as likely
            1 => (int)(uniform * max),
            //rounding could take a draw close to 1 up to max itself
            _ => Math.Min((int)(Math.Log(1 - uniform * (1 - Math.Pow(ratio, max))) / Math.Log(ratio)), max - 1),
        };
    }

    /*
      1 plus a Poisson count with mean lambda, redrawn until it's at most max. The usual model of
      word length in syllables: a small lambda is commonest at 1, like English, and a larger one
      peaks at 2 or 3, like Hawaiian or Japanese
     */
    public static int DisplacedPoisson(Random rand, double lambda, int max)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(max);
        if (!(lambda >= 0 && double.IsFinite(lambda)))
        {
            throw new ArgumentOutOfRangeException(nameof(lambda), lambda, "The mean must be finite and not negative.");
        }

        while (true)
        {
            //Knuth's: count uniform draws until their product falls below e^-lambda
            var limit = Math.Exp(-lambda);
            var count = 0;
            for (var product = rand.NextDouble(); product > limit; product *= rand.NextDouble())
            {
                count++;
            }
            if (1 + count <= max)
            {
                return 1 + count;
            }
        }
    }
}

/// <summary>
/// How steeply sounds get rarer down an inventory, which is ordered commonest first: each consonant
/// is (1 - Consonants) times as likely as the one before it, and each vowel (1 - Vowels) times.
/// </summary>
//apart, because real languages lean on their commonest vowels far harder than on their commonest
//consonants: one or two vowels make up most of a word's, while consonants spread out
public record Dropoff(double Consonants, double Vowels);
