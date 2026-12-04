using System.Collections;

namespace LanguageGenerator;

/// <summary>
/// A language's words. It isn't a closed list: asking for a meaning it doesn't have coins a root
/// for it.
/// </summary>
/*
  each root depends only on the language and the meaning, so asking for words in any order, or for
  any number of other words first, gives the same roots. That means accidental homophones are
  possible, as they are in real languages; avoiding them would make each root depend on the others.
  Generator does keep roots from sounding like closed-class words in the same slot, which are all
  known before any root is coined. Enumerating gives the words coined so far, in the order they were
  first asked for
 */
public class Lexicon : IEnumerable<Lexeme>
{
    private readonly Func<string, PartOfSpeech, Root> coin;
    private readonly Dictionary<(string Meaning, PartOfSpeech PartOfSpeech), Lexeme> lexemes = [];
    private readonly List<Lexeme> inOrder = [];
    private readonly Dictionary<string, SemanticClass> classes = [];
    private readonly Dictionary<string, VerbClass> verbClasses = [];
    //languages are shared between threads, as in the tests, and asking for a word can add one
    private readonly Lock gate = new();
    private bool frozen;

    public Lexicon(Func<string, PartOfSpeech, Root> coin)
    {
        this.coin = coin;
    }

    //the lexeme with this meaning, like "dog", coining it if it's new. A meaning that's more than
    //one part of speech, like fire, is a separate lexeme for each
    public Lexeme this[string meaning, PartOfSpeech partOfSpeech]
    {
        get
        {
            lock (gate)
            {
                if (!lexemes.TryGetValue((meaning, partOfSpeech), out var lexeme))
                {
                    if (frozen)
                    {
                        throw new InvalidOperationException($"The lexicon is frozen, so it can't coin '{meaning}' ({partOfSpeech}).");
                    }
                    lexeme = new Lexeme(coin(meaning, partOfSpeech), partOfSpeech);
                    lexemes.Add((meaning, partOfSpeech), lexeme);
                    inOrder.Add(lexeme);
                }
                return lexeme;
            }
        }
    }

    //from now on, asking for a meaning it doesn't have throws instead of coining it, for a lexicon
    //that's shared and mustn't grow, like the tests' sample of languages
    public void Freeze()
    {
        lock (gate)
        {
            frozen = true;
        }
    }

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

    public IEnumerator<Lexeme> GetEnumerator()
    {
        lock (gate)
        {
            return inOrder.ToList().GetEnumerator();
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
