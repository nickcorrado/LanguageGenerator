namespace LanguageGenerator;

/*
  what a text's nouns name and its verbs mean, as its noun and verb files say. This never touches a
  root, only what a language makes of it, as a gender or a verb said with its experiencer marked.
  Texts can each bring their own, and joining them refuses a word two of them disagree about
 */
public record WordClasses(IReadOnlyDictionary<string, SemanticClass> Nouns, IReadOnlyDictionary<string, VerbClass> Verbs)
{
    public static WordClasses None { get; } = new(new Dictionary<string, SemanticClass>(), new Dictionary<string, VerbClass>());

    //what a noun names, which is a thing unless a noun file says otherwise
    public SemanticClass ClassOf(string noun) => Nouns.GetValueOrDefault(noun, SemanticClass.Thing);

    //what a verb means as far as its grammar cares, or null for one with no class, as most have none
    public VerbClass? VerbClassOf(string verb) => Verbs.GetValueOrDefault(verb);

    //these and the ones given, which must agree where they overlap
    public WordClasses With(IReadOnlyDictionary<string, SemanticClass> nouns, IReadOnlyDictionary<string, VerbClass> verbs) =>
        new(Joined(Nouns, nouns, nameof(nouns)), Joined(Verbs, verbs, nameof(verbs)));

    private static Dictionary<string, T> Joined<T>(IReadOnlyDictionary<string, T> earlier, IReadOnlyDictionary<string, T> later, string name) where T : notnull
    {
        var joined = new Dictionary<string, T>(earlier);
        foreach (var (word, meaning) in later)
        {
            if (joined.TryGetValue(word, out var before) && !before.Equals(meaning))
            {
                throw new ArgumentException($"'{word}' is already {before}, so it can't be {meaning} too.", name);
            }
            joined[word] = meaning;
        }
        return joined;
    }
}
