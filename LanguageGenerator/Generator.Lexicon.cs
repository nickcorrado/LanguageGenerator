namespace LanguageGenerator;

//roots, and how long they run
public static partial class Generator
{
    //basic meanings to fill the lexicon with, glossed the way the Leipzig rules gloss roots
    private static readonly string[] NounMeanings = ["person", "dog", "cat", "fish", "bird", "tree", "stone", "water", "fire", "sun", "house"];
    private static readonly string[] VerbMeanings = ["see", "eat", "drink", "sleep", "walk", "give", "know", "hear"];
    private static readonly string[] AdjectiveMeanings = ["big", "small", "good", "old"];
    private static readonly string[] AdverbMeanings = ["now", "again"];

    /*
      a word coiner that coins each root from its own Random, seeded by the language and the meaning,
      so that a root never depends on which other words were coined, or in what order. A root is
      redrawn from that same Random, a few times at most, if it sounds like a closed-class word that
      fills the same slot, as a pronoun does a noun's, a numeral an adjective's and a copula a verb's:
      'the person saw' and 'you saw' shouldn't sound alike. Homophones in different slots, like
      English there and their, are left alone, as languages leave them. How long a root runs depends
      on how common its word is
     */
    public static WordCoiner GenerateWordCoiner(int seed, RootLength rootLength, Phonology phonology, IReadOnlyDictionary<PartOfSpeech, IEnumerable<Lexeme>> closedClasses)
    {
        //sounding alike takes in the stress, which tells words apart where it's free
        string Surface(Root root) => phonology.Realize(new Word([root])).Transcribed();
        var taken = closedClasses.ToDictionary(c => c.Key, c => c.Value.Select(l => Surface(l.Root)).ToHashSet());
        var coiner = new WordCoiner((meaning, partOfSpeech) =>
        {
            var rand = Sampling.For(seed, $"{partOfSpeech}:{meaning}");
            //an interjection is a syllable, now and then two, as interjections mostly are, however
            //long roots run; how often two is a guess
            List<Phoneme> Form() => partOfSpeech == PartOfSpeech.Interjection ? GenerateForm(rand, phonology, 0.3, maxSyllables: 2)
                : GenerateForm(rand, phonology, rootLength.ExtraSyllables(WordFrequencies.English.RankOf(meaning, partOfSpeech)));
            var root = CoinRoot(rand, phonology, Form(), meaning);
            for (int attempt = 0; attempt < 10 && taken.TryGetValue(partOfSpeech, out var forms) && forms.Contains(Surface(root)); attempt++)
            {
                root = CoinRoot(rand, phonology, Form(), meaning);
            }
            return root;
        });
        return coiner;
    }

    /*
      the words the language has whatever a text says: the basic meanings, so there are words to
      show, with the honorific and humble words for the basic verbs, and the words its grammar uses,
      which it has whether or not a text says them
     */
    public static Lexicon GenerateLexicon(WordCoiner coiner, Configurations configurations, Aspects aspects, Reflexives reflexives, PredicativePossession predicativePossession, Politeness politeness)
    {
        List<Lexeme> words = [.. NounMeanings.Select(coiner.Noun), .. VerbMeanings.Select(coiner.Verb), .. AdjectiveMeanings.Select(coiner.Adjective), .. AdverbMeanings.Select(coiner.Adverb)];
        //a relational noun is an ordinary noun, so 'the top of the hill' and 'on the hill' can share a word
        words.AddRange(configurations.Markers.Values.Select(m => m.Value).OfType<RelationalNoun>().Select(n => coiner.Noun(n.Meaning)));
        //so are the nouns indefinite pronouns can be made from, as 'some person' is 'someone'
        words.AddRange(Indefinites.Kinds.Select(kind => coiner.Noun(Indefinites.NounFor(kind))));
        //and the verbs an aspect's auxiliary is, as English 'has gone' needs 'have'
        foreach (var marking in (AspectMarking?[])[aspects.Perfect, aspects.Progressive, aspects.Habitual])
        {
            if (marking?.Value is AspectAuxiliary auxiliary && Language.AuxiliaryMeaning(auxiliary.Verb) is { } meaning)
            {
                words.Add(coiner.Verb(meaning));
            }
        }
        //and 'make', which says a causing the language can't say compactly
        words.Add(coiner.Verb(Language.MakeMeaning));
        //and the nouns it says reflexives and reciprocals with
        words.AddRange(reflexives.Nouns.Select(coiner.Noun));
        //and 'have' where it says what someone has, which is the only place it says that something is or makes a perfect
        if (predicativePossession == PredicativePossession.Have)
        {
            words.Add(coiner.Verb(Language.HaveMeaning));
        }
        words.AddRange(VerbMeanings.Where(politeness.Honoring.Words.Contains).Select(meaning => coiner.Verb(meaning, Respect.Honorific)));
        words.AddRange(VerbMeanings.Where(politeness.Humbling.Words.Contains).Select(meaning => coiner.Verb(meaning, Respect.Humble)));
        //a word asked for twice, as a reflexive's 'head' may be a relational noun too, is listed where it was first
        return new Lexicon([.. words.Distinct()]);
    }

    public const int MaxRootSyllables = 5;

    //how much languages differ in root length around what they need
    public static double SelectRootLengthNoise(Random rand) => 0.75 + 0.5 * rand.NextDouble();

    public const double RootCollisionRate = 3.4e-4;
    private const int RootsToSample = 400;

    /*
      how many more syllables a root has on average for each tenfold drop in how common its word is,
      per Zipf's law of abbreviation, which Bentz and Ferrer-i-Cancho find in nearly every language
      they test. They give no slope to copy, so this is English's own: its commonest ten thousand
      lemmas in the frequency table rise by 0.46 syllables a decade, counting a syllable for each
      run of vowel letters, though derived words like 'application' make that a little steeper than
      roots alone would be
     */
    public const double SyllablesPerDecade = 0.46;

    /*
      how many of the commonest words root length is set by. It trades short common words against
      homophones among them: set by the commonest 250, those have as few homophones as any 250 words
      had when length didn't follow frequency, and are hardly shorter than rare ones; by the
      commonest 4000, they're half a syllable shorter but have three times the homophones, so that
      'eat' and 'go' can sound alike. A thousand sits between, with the commonest 250 having about
      16 homophone pairs, where English's have a handful
     */
    public const int CommonestWords = 1000;

    /*
      how long roots run: SyllablesPerDecade for the slope, and for where the line sits, the shortest
      at which two roots for words drawn from the commonest CommonestWords sound alike about
      RootCollisionRate of the time, which is about 10 homophones among 250 words. Languages with
      little to work with need longer words, so Hawaiian's roots run longer than English's. It samples
      real surface forms because counting what's possible says little: common phonemes make for far
      fewer likely syllables than possible ones, and sound changes merge some of what's left. The
      target trades homophones for length, and WALS has nothing on word length to settle it: halving
      it halves the homophones and makes roots longer. Short common words collide more than long
      rare ones, as they do in real languages
     */
    public static RootLength SelectRootLength(double noise, int seed, Phonology phonology)
    {
        double CollisionRate(double commonest)
        {
            var line = new RootLength(commonest, SyllablesPerDecade);
            var rand = Sampling.For(seed, "root length");
            var forms = Enumerable.Range(0, RootsToSample)
                .Select(_ => phonology.Realize(new Word([CoinRoot(rand, phonology, GenerateForm(rand, phonology, line.ExtraSyllables(rand.Next(1, CommonestWords + 1))), "")])).Transcribed());
            var pairs = forms.GroupBy(form => form).Sum(same => same.Count() * (same.Count() - 1L) / 2);
            return pairs / (RootsToSample * (RootsToSample - 1) / 2.0);
        }

        //from a line whose every word in the vocabulary has one syllable to one whose commonest has the most
        var (low, high) = (-SyllablesPerDecade * Math.Log10(CommonestWords), RootLength.Most);
        for (int step = 0; step < 6; step++)
        {
            var middle = (low + high) / 2;
            (low, high) = CollisionRate(middle) > RootCollisionRate ? (middle, high) : (low, middle);
        }
        return new RootLength(high * noise, SyllablesPerDecade * noise);
    }

    //how many times a syllable is drawn again for a contact the language doesn't allow. One with a
    //stop for its onset always fits, so this only runs out in an inventory with no stops left
    private const int ContactDraws = 20;

    public static List<Phoneme> GenerateForm(Random rand, Phonology phonology, double extraSyllables, int maxSyllables = MaxRootSyllables)
    {
        var form = new List<Phoneme>();
        var numberOfSyllables = Sampling.DisplacedPoisson(rand, extraSyllables, maxSyllables);

        /*
          only the first syllable can go without an onset, as in aloha: vowels meeting inside a
          root are rare in real languages, which mostly get hiatus where morphemes meet. A syllable
          after a coda is drawn again until the two meet as the language allows, so roots keep to
          its syllable contact
         */
        Consonant? coda = null;
        for (int i = 0; i < numberOfSyllables; i++)
        {
            var last = i == numberOfSyllables - 1;
            var syllable = GenerateSyllable(rand, phonology.SyllableRule, phonology.Dropoff, needsOnset: i > 0, codaCluster: last);
            for (int draw = 1; draw < ContactDraws && coda is not null && syllable.Onset.Count > 0
                && !phonology.SyllableContact.Allows(coda, syllable.Onset[0]); draw++)
            {
                syllable = GenerateSyllable(rand, phonology.SyllableRule, phonology.Dropoff, needsOnset: true, codaCluster: last);
            }
            form.AddRange(syllable.Phonemes);
            coda = syllable.Closed ? syllable.Coda[^1] : null;
        }
        return form;
    }
}
