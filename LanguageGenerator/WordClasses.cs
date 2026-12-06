namespace LanguageGenerator;

/*
  what a text's nouns name, how its names are said, what its nouns are made from and what its verbs
  mean, as its noun and verb files say. This never touches a coined root, only what a language makes
  of it, as a gender or a verb said with its experiencer marked; a name's root is its pronunciation
  said with the language's sounds, and a derived noun's stem or a compound's is made from the
  language's roots for its words. Texts can each bring their own, and joining them refuses a word two of them disagree about
 */
public record WordClasses(IReadOnlyDictionary<string, SemanticClass> Nouns, IReadOnlyDictionary<string, Pronunciation> Pronunciations,
    IReadOnlyDictionary<string, Formation> Formations, IReadOnlyDictionary<string, VerbClass> Verbs)
{
    public static WordClasses None { get; } = new(new Dictionary<string, SemanticClass>(), new Dictionary<string, Pronunciation>(),
        new Dictionary<string, Formation>(), new Dictionary<string, VerbClass>());

    //what a noun names, which is a thing unless a noun file says otherwise
    public SemanticClass ClassOf(string noun) => Nouns.GetValueOrDefault(noun, SemanticClass.Thing);

    //how a name is said, which a noun file has to say, since nothing else can
    public Pronunciation PronunciationOf(string name) => Pronunciations.TryGetValue(name, out var pronunciation) ? pronunciation
        : throw new ArgumentException($"{name} has no pronunciation: a noun file gives a name one, as in Marta F /ˈmɑɹtə/.", nameof(name));

    //what a noun is made from, or null for one a noun file doesn't make from other words, as most aren't
    public Formation? FormationOf(string noun) => Formations.TryGetValue(noun, out var formation) ? formation : (Formation?)null;

    //what a verb means as far as its grammar cares, or null for one with no class, as most have none
    public VerbClass? VerbClassOf(string verb) => Verbs.GetValueOrDefault(verb);

    //these and the ones given, which must agree where they overlap
    public WordClasses With(NounList nouns, IReadOnlyDictionary<string, VerbClass> verbs) =>
        new(Joined(Nouns, nouns.Classes, nameof(nouns)), Joined(Pronunciations, nouns.Pronunciations, nameof(nouns)),
            Joined(Formations, nouns.Formations, nameof(nouns)), Joined(Verbs, verbs, nameof(verbs)));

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
