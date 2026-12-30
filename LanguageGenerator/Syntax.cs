namespace LanguageGenerator;

/*
  a line as it's being said: in a language, to a hearer. The language is the same for every line,
  and the hearer is each line's own, and a quote's own inside it, which is why it's here and not
  on the language
 */
/// <summary>
/// A language, who what's being said in it is said to, and whether what's being said is the line's
/// own clause, as opposed to one inside another.
/// </summary>
public record Speech(Language Language, Hearer Hearer, bool Main)
{
    /// <summary>The same, for a clause inside another, which isn't said to anyone and takes no register.</summary>
    public Speech Within => this with { Main = false };

    /// <summary>What marks the register a clause of the line's own takes, if any: none for the plain register or a clause inside another.</summary>
    public RegisterMarker? Register => Main ? Language.Politeness.RegisterFor(Hearer) : null;
}

/*
  realizing a sentence in a language is where all of that language's choices (word order, role
  markers, paradigms, phonology) come together
 */
public static partial class Syntax
{
    public static Rendering Realize(Language language, Hearer hearer, Sentence statement, string translation) => Realize(new Speech(language, hearer, true), statement, translation);
    private static Rendering Realize(Speech speech, Sentence statement, string translation) => Rendering(speech, Registered(speech, Words(speech, statement).Words), translation);

    /*
      a heading is its label, then its title, each as a noun is cited, said apart as phrases of their
      own, as a pause comes between them, which is written as a colon, and is said to no one by name.
      Anything else is said as one phrase
     */
    public static Rendering Realize(Language language, Utterance utterance, string translation)
    {
        if (utterance.Value is not Message { Content.Value: Fragment { Value: Heading heading } } message)
        {
            return Rendering(new Speech(language, HearerOf(utterance), true), Words(language, utterance).Words, translation);
        }
        if (message.Addressee is not null)
        {
            throw new ArgumentException("A heading is said to no one by name.", nameof(utterance));
        }
        var speech = new Speech(language, message.Hearer, true);
        var phonology = language.Phonology;
        return new(phonology.RealizePhrase(Cited(speech, heading.Label)), phonology.RealizePhrase(Cited(speech, heading.Title)), translation, language.Orthography);
    }

    //who an utterance is said to: a message's hearer, or whoever a call calls
    private static Hearer HearerOf(Utterance utterance) => utterance switch
    {
        Message message => message.Hearer,
        Call call => new Particular(call.Standing, call.Addressee),
    };

    /*
      an utterance's words, as a sentence of its own or quoted, each said to its own hearer: who it
      calls first, in the addressee's case, the vocative where the language has one, and otherwise
      the case a noun is cited in, then what it says. Where a vocative goes is a matter of discourse
      more than grammar, which WALS doesn't count, and first is the commonest place. An interjection
      or an answer goes before who it calls instead, as in 'hello, Marta' and 'no, Marta', which is a
      guess, since nobody counts it either. A register's particle goes once, at the edge of all of
      it, after a question's particle, as Thai mai khrap has khrap last, and on a fragment too, as
      Tagalog opo is a polite 'yes'
     */
    private static ClauseWords Words(Language language, Utterance utterance)
    {
        var speech = new Speech(language, HearerOf(utterance), true);
        switch (utterance)
        {
            case Call call:
                return new(Marked(speech, call.Addressee, Role.Addressee), null);
            case Message { Addressee: null } message:
                var plain = Words(speech, message.Content);
                return plain with { Words = Registered(speech, plain.Words) };
            case Message { Addressee: { } addressee } message:
                var called = Marked(speech, addressee, Role.Addressee);
                var said = Words(speech, message.Content);
                //no one finite verb of its own, so a suffix marking it goes on its last word
                return new(Registered(speech, message.Content.Value is Fragment { Value: Interjection or Answer } ? [.. said.Words, .. called] : [.. called, .. said.Words]), null);
            default:
                throw new ArgumentOutOfRangeException(nameof(utterance), utterance, null);
        }
    }

    //an utterance's words with its register's particle at their edge, where the language marks its register with one
    private static IReadOnlyList<Word> Registered(Speech speech, IReadOnlyList<Word> words) => speech.Register switch
    {
        RegisterParticle particle => particle.Side switch
        {
            Side.Before => [Word.Marker(particle.Particle, Lean.Forward), .. words],
            Side.After => [.. words, Word.Marker(particle.Particle, Lean.Back)],
            _ => throw new ArgumentOutOfRangeException(nameof(speech), particle.Side, null),
        },
        //an affix is on the verb already
        null or Bound => words,
    };

    private static ClauseWords Words(Speech speech, Content content) => content switch
    {
        Sentence statement => Words(speech, statement),
        Fragment fragment => new(Words(speech, fragment), null),
    };

    /*
      what a fragment says: a phrase as a noun is cited, an oblique marked as its role is in a
      clause, or an interjection or an answer, each a word of its own. It has no verb, so a marker of
      the whole goes on its last word. A heading is said only as a sentence of its own, since its
      label is said apart
     */
    private static IReadOnlyList<Word> Words(Speech speech, Fragment fragment) => fragment switch
    {
        Standalone standalone => Cited(speech, standalone.Argument),
        Oblique oblique => Oblique(speech, oblique),
        Interjection interjection => [new Word([speech.Language.WordCoiner.Interjection(interjection.Meaning).Root])],
        Answer answer => [new Word([speech.Language.WordCoiner.Interjection(answer.Meaning).Root])],
        Heading => throw new ArgumentException("A heading is said only as a sentence of its own.", nameof(fragment)),
    };

    /// <summary>
    /// A clause's words, and the root of its finite verb where one is said, for what goes on that
    /// verb: a question's affix, the verb a question moves, or a suffix marking the whole clause.
    /// </summary>
    private record ClauseWords(IReadOnlyList<Word> Words, Root? Finite);

    //a statement's words, before they're sounded out, and its finite verb, so that a statement
    //inside another can be marked as one
    private static ClauseWords Words(Speech speech, Sentence statement) => statement switch
    {
        Clause c => Words(speech, c),
        Coordinated<Sentence> c => Words(speech, c),
        Subordinated s => Words(speech, s),
    };

    public static Rendering Realize(Language language, Hearer hearer, Clause clause, string translation) => Realize(new Speech(language, hearer, true), (Sentence)clause, translation);

    //a clause's words: a proposition stated or asked, or a state of affairs someone's told to bring about
    private static ClauseWords Words(Speech speech, Clause clause) => clause switch
    {
        Declarative stated => Words(speech, stated.Propositional, []),
        Interrogative asked => Words(speech, asked),
        Directive told => Recasting.JoinsEvents(told.StateOfAffairs)
            ? Joined(speech, told.StateOfAffairs, null)
            : Words(speech, Recasting.Recast(speech, Recasting.Collected(told.StateOfAffairs, null)), new Balanced([], false)),
    };

    /// <summary>Who or what a statement is about: its first clause's subject, which is 'you' for most commands.</summary>
    public static Argument SubjectOf(Sentence statement) => statement switch
    {
        Clause c => c.Event.Subject,
        Coordinated<Sentence> c => SubjectOf(c.First),
        Subordinated s => SubjectOf(s.Main),
    };

    private static Rendering Rendering(Speech speech, IReadOnlyList<Word> words, string translation) =>
        new([], speech.Language.Phonology.RealizePhrase(words), translation, speech.Language.Orthography);
}

/// <summary>
/// A line rendered in a language: its words in groups, each a word with a root and the clitics leaning
/// on it, said as one word, or a clitic with nothing to lean on. A heading's label comes first,
/// said apart from the rest, as a phrase of its own, and written with a colon after it; any other
/// sentence has none.
/// </summary>
public record Rendering(IReadOnlyList<SurfaceForm> Label, IReadOnlyList<SurfaceForm> Said, string Translation, Orthography Orthography)
{
    /// <summary>Every group of the sentence, its label's first.</summary>
    public IReadOnlyList<SurfaceForm> Groups => [.. Label, .. Said];

    /// <summary>Every word of the sentence, in order, with the group it's said in.</summary>
    public IReadOnlyList<RenderedWord> Words => [.. Groups.SelectMany(g => g.Words.Select(w => new RenderedWord(g, w)))];

    //clitics are written as words of their own, as French and Greek write theirs, and a word that
    //lost every sound to its host, as a clitic's vowel can, isn't written at all
    public string Text => Label.Count == 0 ? Spelled(Said) : $"{Spelled(Label)}: {Spelled(Said)}";

    private string Spelled(IReadOnlyList<SurfaceForm> groups) =>
        string.Join(" ", groups.SelectMany(g => g.Words.Select(w => g.Spell(Orthography, w))).Where(s => s.Length > 0));

    /// <summary>
    /// The IPA of the sentence as it's said, a group at a time, with ‿ where a silent consonant is
    /// said before the next word's vowel, as in [pəˈtit‿aˈmi], and | for the pause after a label.
    /// </summary>
    public string Transcribed() => Label.Count == 0 ? $"[{Transcribed(Said)}]" : $"[{Transcribed(Label)} | {Transcribed(Said)}]";

    private static string Transcribed(IReadOnlyList<SurfaceForm> groups) =>
        string.Concat(groups.Select((g, i) => g.Transcribed() + (i == groups.Count - 1 ? "" : g.LinksToNext ? "‿" : " ")));

    /*
       https://www.eva.mpg.de/lingua/resources/glossing-rules.php
      the sentence, then, if asked for, how it's said, then its morphemes and their glosses aligned
      group by group, with = between a host and its clitics, then a free translation. How it's said
      is left out unless asked for, since most uses only want the language as it's written. A
      label's colon is written after its last group, as it is in the sentence
     */
    public string Interlinear(bool phonetic)
    {
        var groups = Groups;
        string Segmented(int i) => groups[i].Segmented(Orthography) + (i == Label.Count - 1 ? ":" : "");
        var widths = groups.Select((g, i) => Math.Max(Segmented(i).Length, g.Gloss.Length)).ToList();
        string Aligned(Func<int, string> line) =>
            string.Join("  ", groups.Select((_, i) => line(i).PadRight(widths[i]))).TrimEnd();
        return string.Join(Environment.NewLine,
            [Text, .. phonetic ? [Transcribed()] : Array.Empty<string>(), Aligned(Segmented), Aligned(i => groups[i].Gloss), $"'{Translation}'"]);
    }
}

/// <summary>One word of a sentence, and the group it's said in.</summary>
public record RenderedWord(SurfaceForm Group, Word Word)
{
    public string Gloss => Word.Gloss;

    public string Spell(Orthography orthography) => Group.Spell(orthography, Word);
}
