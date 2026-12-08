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
    private readonly Func<string, PartOfSpeech, Root> coin;
    //what a word with this meaning, part of speech and plain stem keeps that its class wouldn't give it
    private readonly Func<string, PartOfSpeech, Stem, Irregularity> irregularity;
    /*
      the roots coined so far, which threads can share: two asking for a new meaning at once coin the
      same root, and the one stored first is the one both get
     */
    private readonly ConcurrentDictionary<(string Meaning, PartOfSpeech PartOfSpeech), Lexeme> lexemes = new();

    public WordCoiner(Func<string, PartOfSpeech, Root> coin, Func<string, PartOfSpeech, Stem, Irregularity> irregularity)
    {
        this.coin = coin;
        this.irregularity = irregularity;
    }

    //the lexeme with this meaning, like "dog", coining it if it's new. A meaning that's more than
    //one part of speech, like fire, is a separate lexeme for each
    public Lexeme this[string meaning, PartOfSpeech partOfSpeech] =>
        lexemes.GetOrAdd((meaning, partOfSpeech), key =>
        {
            var stem = new Stem([coin(key.Meaning, key.PartOfSpeech)]);
            return new Lexeme(stem, key.PartOfSpeech, irregularity(key.Meaning, key.PartOfSpeech, stem));
        });

    public Lexeme Noun(string meaning) => this[meaning, PartOfSpeech.Noun];
    public Lexeme Verb(string meaning) => this[meaning, PartOfSpeech.Verb];
    //a verb's word of its own for a respect, as Korean jumusida is 'sleep' for someone honored, glossed sleep.HON
    //as a portmanteau root is. A clause's verb has no dot in it, so this never takes a plain one's place
    public Lexeme Verb(string meaning, Respect respect) => this[$"{meaning}.{respect.Gloss}", PartOfSpeech.Verb];
    public Lexeme Adjective(string meaning) => this[meaning, PartOfSpeech.Adjective];
    public Lexeme Adverb(string meaning) => this[meaning, PartOfSpeech.Adverb];
    public Lexeme Interjection(string meaning) => this[meaning, PartOfSpeech.Interjection];
}
