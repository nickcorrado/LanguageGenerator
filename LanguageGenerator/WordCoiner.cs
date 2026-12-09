using System.Collections.Concurrent;

namespace LanguageGenerator;

/// <summary>
/// A language's word for any meaning. It isn't a list: asking for a meaning gives the root the
/// language has for it, coined the first time it's asked for.
/// </summary>
/*
  each root depends only on the language and the meaning, so asking for words in any order, or for
  any number of other words first, gives the same roots, and which have been coined can't be seen:
  the words a language has whatever a text says are its Lexicon. That means accidental homophones
  are possible, as they are in real languages; avoiding them would make each root depend on the
  others. Generator does keep roots from sounding like closed-class words in the same slot, which
  are all known before any root is coined
 */
public class WordCoiner
{
    //a root for this sense as this part of speech, glossed this way
    private readonly Func<WordSense, PartOfSpeech, string, Root> coin;
    //what a word for this sense, part of speech and plain stem keeps that its class wouldn't give it
    private readonly Func<WordSense, PartOfSpeech, Stem, Irregularity> irregularity;
    /*
      the roots coined so far, which threads can share: two asking for a new meaning at once coin the
      same root, and the one stored first is the one both get
     */
    private readonly ConcurrentDictionary<(string Meaning, PartOfSpeech PartOfSpeech), Lexeme> lexemes = new();

    public WordCoiner(Colexification colexification, Func<WordSense, PartOfSpeech, string, Root> coin, Func<WordSense, PartOfSpeech, Stem, Irregularity> irregularity)
    {
        Colexification = colexification;
        this.coin = coin;
        this.irregularity = irregularity;
    }

    /// <summary>Which concepts the language says with one word.</summary>
    public Colexification Colexification { get; }

    /*
      the lexeme with this meaning, like "dog", coining it if it's new. A meaning that's more than
      one part of speech, like fire, is a separate lexeme for each. Concepts the language says with
      one word get one root, glossed by the meaning each is asked for with, as Russian ruka is glossed
      hand or arm by what a sentence means
     */
    public Lexeme this[string meaning, PartOfSpeech partOfSpeech] =>
        lexemes.GetOrAdd((meaning, partOfSpeech), key =>
        {
            var (sense, gloss) = SenseOf(key.Meaning, key.PartOfSpeech);
            var stem = new Stem([coin(sense, key.PartOfSpeech, gloss)]);
            return new Lexeme(stem, key.PartOfSpeech, irregularity(sense, key.PartOfSpeech, stem));
        });

    /*
      what a meaning is said with, and how its root is glossed. A meaning with a gloss on it, as an
      honorific verb's sleep.HON is, is its plain meaning's sense with the gloss on it too, so it's
      ranked as its plain meaning is
     */
    private (WordSense Sense, string Gloss) SenseOf(string meaning, PartOfSpeech partOfSpeech)
    {
        var dot = meaning.IndexOf('.');
        var (name, glosses) = dot < 0 ? (meaning, "") : (meaning[..dot], meaning[dot..]);
        var resolved = Concepts.Clics.MeaningOf(name, partOfSpeech);
        var sense = resolved switch
        {
            Concept concept => WordSense.Of(Colexification.With(concept).Select(c => (c.Name, c.RootGloss)), partOfSpeech),
            EnglishWord word => WordSense.Of([(word.Name, word.Name)], partOfSpeech),
        };
        return (sense with { Name = sense.Name + glosses }, resolved.RootGloss + glosses);
    }

    public Lexeme Noun(string meaning) => this[meaning, PartOfSpeech.Noun];
    public Lexeme Verb(string meaning) => this[meaning, PartOfSpeech.Verb];
    //a verb's word of its own for a respect, as Korean jumusida is 'sleep' for someone honored, glossed sleep.HON
    //as a portmanteau root is. A clause's verb has no dot in it, so this never takes a plain one's place
    public Lexeme Verb(string meaning, Respect respect) => this[$"{meaning}.{respect.Gloss}", PartOfSpeech.Verb];
    public Lexeme Adjective(string meaning) => this[meaning, PartOfSpeech.Adjective];
    public Lexeme Adverb(string meaning) => this[meaning, PartOfSpeech.Adverb];
    public Lexeme Interjection(string meaning) => this[meaning, PartOfSpeech.Interjection];
}

/// <summary>
/// What a language says with one word: one meaning, or concepts it colexifies. Its word is coined
/// from its name, its commonest meaning's, so a meaning said with a word of its own keeps the root
/// it would have had anyway, and is as long as its rank says, the commonest meaning's.
/// </summary>
public record WordSense(string Name, int Rank)
{
    //the sense of these meanings, each named and glossed, as this part of speech
    public static WordSense Of(IEnumerable<(string Name, string Gloss)> meanings, PartOfSpeech partOfSpeech) => meanings
        .Select(m => new WordSense(m.Name, WordFrequencies.English.RankOf(m.Gloss, partOfSpeech)))
        .OrderBy(s => s.Rank).ThenBy(s => s.Name, StringComparer.Ordinal).First();
}
