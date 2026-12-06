using System.Collections.Concurrent;

namespace LanguageGenerator;

/// <summary>
/// A language's word for any meaning. It isn't a list: asking for a meaning gives the root the
/// language has for it, coined the first time it's asked for.
/// </summary>
/*
  each root depends only on the language and the meaning, so asking for words in any order, or for
  any number of other words first, gives the same roots, and which have been coined can't be seen:
  the words a language has whatever a text says are its Vocabulary. That means accidental homophones
  are possible, as they are in real languages; avoiding them would make each root depend on the
  others. Generator does keep roots from sounding like closed-class words in the same slot, which
  are all known before any root is coined
 */
public class Lexicon
{
    private readonly Func<string, PartOfSpeech, Root> coin;
    /*
      the roots coined so far, which threads can share: two asking for a new meaning at once coin the
      same root, and the one stored first is the one both get
     */
    private readonly ConcurrentDictionary<(string Meaning, PartOfSpeech PartOfSpeech), Lexeme> lexemes = new();
    private readonly Dictionary<string, SemanticClass> classes = [];
    private readonly Dictionary<string, VerbClass> verbClasses = [];
    //languages are shared between threads, as in the tests, and classifying adds to these
    private readonly Lock gate = new();

    public Lexicon(Func<string, PartOfSpeech, Root> coin)
    {
        this.coin = coin;
    }

    //the lexeme with this meaning, like "dog", coining it if it's new. A meaning that's more than
    //one part of speech, like fire, is a separate lexeme for each
    public Lexeme this[string meaning, PartOfSpeech partOfSpeech] =>
        lexemes.GetOrAdd((meaning, partOfSpeech), key => new Lexeme(coin(key.Meaning, key.PartOfSpeech), key.PartOfSpeech));

    //what these nouns name, as a noun file says. This never touches a root, only what a language
    //makes of it. Texts can each bring their own list, as long as they agree
    public void Classify(IReadOnlyDictionary<string, SemanticClass> nouns)
    {
        lock (gate)
        {
            foreach (var (noun, meaning) in nouns)
            {
                if (classes.TryGetValue(noun, out var earlier) && earlier != meaning)
                {
                    throw new ArgumentException($"'{noun}' is already {earlier}, so it can't be {meaning} too.", nameof(nouns));
                }
            }
            foreach (var (noun, meaning) in nouns)
            {
                classes[noun] = meaning;
            }
        }
    }

    //what a noun names, which is a thing unless a noun file says otherwise
    public SemanticClass ClassOf(string meaning)
    {
        lock (gate)
        {
            return classes.GetValueOrDefault(meaning, SemanticClass.Thing);
        }
    }

    //what these verbs mean, as a verb file says, which like a noun file's classes never touches a root
    public void ClassifyVerbs(IReadOnlyDictionary<string, VerbClass> verbs)
    {
        lock (gate)
        {
            foreach (var (verb, meaning) in verbs)
            {
                if (verbClasses.TryGetValue(verb, out var earlier) && earlier != meaning)
                {
                    throw new ArgumentException($"'{verb}' is already {earlier}, so it can't be {meaning} too.", nameof(verbs));
                }
            }
            foreach (var (verb, meaning) in verbs)
            {
                verbClasses[verb] = meaning;
            }
        }
    }

    //what a verb means as far as its grammar cares, or null for one with no class, as most have none
    public VerbClass? VerbClassOf(string meaning)
    {
        lock (gate)
        {
            return verbClasses.GetValueOrDefault(meaning);
        }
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
