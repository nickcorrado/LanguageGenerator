using LanguageGenerator;

namespace LanguageGenerator.Cli;

/// <summary>
/// What the program prints about a language: its features, its paradigms, and a few sentences in
/// it.
/// </summary>
public static partial class LanguageDescription
{
    //phonetic adds how each example sentence is said beneath it
    public static void Write(Language lang, TextWriter output, bool phonetic)
    {
        //a copy that knows the examples' nouns and verbs, which leaves the language given as it was
        lang = lang.Classified(ExampleNouns, ExampleVerbs);
        new Features(lang, output).Write();
        WriteParadigms(lang, output);
        WriteExamples(lang, output, phonetic);
    }

    //English's ending for an ordinal written in digits, as in 1st, 12th or 22nd
    private static string OrdinalEnding(int n) => (n % 100 / 10 == 1 ? 0 : n % 10) switch
    {
        1 => "st",
        2 => "nd",
        3 => "rd",
        _ => "th",
    };

    private static string Ordinal(InflectionClass @class) => $"{@class.Number}{OrdinalEnding(@class.Number)}";

    //what a paradigm's classes are called: declensions for nouns, conjugations for verbs
    private static string ClassName(Paradigm paradigm) => paradigm.PartOfSpeech switch
    {
        PartOfSpeech.Noun => "declension",
        PartOfSpeech.Verb => "conjugation",
        var other => throw new ArgumentException($"A {other} paradigm has one class, so it has no name for them.", nameof(paradigm)),
    };

    //a word's class, where its paradigm has more than one, as in ", 2nd declension"
    private static string ClassNote(Language lang, Lexeme lexeme) => lexeme.PartOfSpeech switch
    {
        PartOfSpeech.Noun when lang.Paradigms.Nouns.Classes.Count > 1 => $", {Ordinal(lang.DeclensionOf(lexeme.Root.Meaning))} declension",
        PartOfSpeech.Verb when lang.Paradigms.Verbs.Classes.Count > 1 => $", {Ordinal(lang.ConjugationOf(lexeme))} conjugation",
        PartOfSpeech.Noun or PartOfSpeech.Verb or PartOfSpeech.Adjective or PartOfSpeech.Pronoun or PartOfSpeech.Adposition or PartOfSpeech.Numeral or PartOfSpeech.Conjunction or PartOfSpeech.Adverb or PartOfSpeech.Interjection => "",
        _ => throw new InvalidOperationException(),
    };

    /*
      the stems a word keeps, as in "PST stem went, suppletive", and whether it keeps a class,
      which its class note already names, each after this separator
     */
    private static string Kept(Lexeme lexeme, Orthography orthography, string separator)
    {
        var kept = lexeme.Irregularity.Stems.Select(s => $"{s.Slot} stem {s.Stem.Morphemes.Aggregate("", (spelled, m) => spelled + m.Spell(orthography))}, {(s.Kind == StoredStemKind.Suppletive ? "suppletive" : "its own vowel")}").ToList();
        if (lexeme.Irregularity.Class is not null)
        {
            kept.Add("its class against its shape");
        }
        return string.Concat(kept.Select(k => $"{separator}{k}"));
    }

    //what sorts a paradigm's words into its classes, as in "by gender: M 1st, F 2nd"
    private static string Sorting(InflectionClasses classes) => classes switch
    {
        InflectionClasses.One => "one class",
        InflectionClasses.ByGender byGender => $"by gender: {string.Join(", ", byGender.Classes.Select(c => $"{c.Key.Gloss} {Ordinal(c.Value)}"))}",
        InflectionClasses.ByShape { Count: 2 } => "by the sound a stem ends in: a front or open vowel 1st, anything else 2nd",
        InflectionClasses.ByShape => "by the sound a stem ends in: a front or open vowel 1st, another vowel 2nd, a consonant 3rd",
        InflectionClasses.Lexical => "each word its own",
    };

    private static void WriteParadigms(Language lang, TextWriter output)
    {
        var phonology = lang.Phonology;
        var orthography = lang.Orthography;
        var pronouns = lang.Pronouns;
        /*
          each paradigm's classes, each shown on the first word in its vocabulary in that class, or
          the first in its paradigm where none is, and the pronouns' on 1SG. Spelled surface forms come
          first, with the underlying form after them in IPA wherever a sound change or cluster repair
          changed something. Where stress is free, each form's transcription shows where its stress
          falls, on the first such word whose root stores no accent, if any, so its affixes' accents
          decide
         */
        var free = phonology.Stress.Free;
        InflectionClass ClassOf(Lexeme lexeme) => lexeme.PartOfSpeech == PartOfSpeech.Noun ? lang.DeclensionOf(lexeme.Root.Meaning) : lang.ConjugationOf(lexeme);
        Lexeme Shown(Paradigm paradigm, InflectionClass @class)
        {
            var words = lang.Lexicon.Words.Where(l => l.PartOfSpeech == paradigm.PartOfSpeech).OrderBy(l => l.Root.Accent is null ? 0 : 1).ToList();
            return words.FirstOrDefault(l => paradigm.Classes.Count == 1 || ClassOf(l) == @class) ?? words.First();
        }
        var shown = lang.Paradigms.All.SelectMany(p => p.Classes.All.Select(c => (Paradigm: p, Class: c, Lexeme: Shown(p, c))))
            .Append((pronouns.Paradigm, InflectionClass.First, pronouns.For(new FirstPerson(Number.Singular, null, null))));
        foreach (var (paradigm, @class, lexeme) in shown)
        {
            output.WriteLine();
            var slots = paradigm.Slots.Count == 0 ? "no inflection" : string.Join(", ", paradigm.Slots);
            var processes = Processes(paradigm, @class, orthography);
            if (paradigm.Classes.Count == 1)
            {
                output.WriteLine($"{paradigm.PartOfSpeech} paradigm: {slots}{processes}");
            }
            else
            {
                if (@class == InflectionClass.First)
                {
                    output.WriteLine($"{paradigm.PartOfSpeech} paradigm: {slots}, in {paradigm.Classes.Count} {ClassName(paradigm)}s, {Sorting(paradigm.Classes)}");
                }
                output.WriteLine($"  {Ordinal(@class)} {ClassName(paradigm)}{processes}{(ClassOf(lexeme) == @class ? "" : ", on a word of another, since the vocabulary has none of its own")}:");
            }
            foreach (var cell in paradigm.Cells)
            {
                var forms = paradigm.Inflect(lexeme, @class, cell).Select(phonology.Realize).ToList();
                var surface = string.Join(" ", forms.Select(f => f.Segmented(orthography)));
                var changed = forms.Any(f => !f.Phonemes.SequenceEqual(f.Word.Morphemes.SelectMany(m => m.Form)));
                var underlying = string.Join(" ", forms.Select(f => f.Word.Segmented(Orthography.Ipa)));
                var gloss = string.Join(" ", forms.Select(f => f.Gloss));
                var stress = free ? $" [{string.Join(" ", forms.Select(f => f.Transcribed()))}]" : "";
                output.WriteLine($"  {surface,-24} {gloss,-20}{stress}{(changed ? $" /{underlying}/" : "")}");
            }
        }
    }

    //a spelled marker as an affix shows it, with a hyphen on the side its stem goes, and a particle as it is
    private static string Placed(ExponentPosition position, string spelled) => position switch
    {
        ExponentPosition.Prefix => $"{spelled}-",
        ExponentPosition.Suffix => $"-{spelled}",
        ExponentPosition.PrecedingParticle or ExponentPosition.FollowingParticle => spelled,
        _ => throw new ArgumentOutOfRangeException(nameof(position), position, null),
    };

    /*
      what a class's cells do to the stem besides their markers, as "; PL by ablaut (→a, a→e)": an
      ablaut by the vowel it puts in the root and the one it puts in where the root has that one
      already, and a mutation by each consonant it changes
     */
    private static string Processes(Paradigm paradigm, InflectionClass @class, Orthography orthography)
    {
        string Said(Process process) => process switch
        {
            Reduplication r => $"{(r.Extent == ReduplicationExtent.Full ? "full" : "partial")} reduplication {(r.Side == Side.Before ? "before" : "after")} the stem",
            Ablaut a => a.Vowels.Values.GroupBy(v => v).MaxBy(g => g.Count())!.Key is var to
                ? $"ablaut (→{orthography.Spell(to)}, {orthography.Spell(to)}→{orthography.Spell(a.Vowels[to])})"
                : throw new InvalidOperationException("An ablaut maps every vowel."),
            Mutation m => $"mutation ({string.Join(", ", m.Consonants.Select(c => $"{orthography.Spell(c.Key)}→{orthography.Spell(c.Value)}"))})",
        };
        var said = paradigm.Slots.SelectMany(s => s.Exponents).Where(e => e.Class == @class).SelectMany(e => e.Processes)
            .Distinct().Select(p => $"{Grammeme.JoinGlosses(p.Grammemes)} by {Said(p)}").Distinct().ToList();
        //and each stem besides the plain one, by how this class builds it, as "; PST stem with -ka"
        foreach (var slot in paradigm.StemSpace.Slots.Skip(1))
        {
            if (paradigm.StemSpace.FormationOf(@class, slot) is not { } formation)
            {
                said.Add($"{slot} stem the plain one");
                continue;
            }
            var built = formation.Building switch
            {
                Formative f => $"with {(f.Side == Side.Before ? $"{orthography.Spell(f.Form)}-" : $"-{orthography.Spell(f.Form)}")}",
                Reduplication r => $"by {Said(r)}",
                Ablaut a => $"by {Said(a)}",
            };
            said.Add($"{slot} stem {built}");
        }
        return said.Count == 0 ? "" : $"; {string.Join("; ", said)}";
    }

    /*
      the sentences the description shows, in the clause format, and what their nouns and verbs mean,
      in files embedded beside this one, so a sentence is written as a clause file writes it
     */
    private static readonly NounList ExampleNouns = NounFile.Parse(Embedded("examples.nouns.txt"));
    private static readonly IReadOnlyDictionary<string, VerbClass> ExampleVerbs = VerbFile.Parse(Embedded("examples.verbs.txt"));
    private static readonly IReadOnlyList<ClauseFile.Entry> Examples = ClauseFile.Parse(Embedded("examples.clauses.txt"));

    private static string Embedded(string name)
    {
        using var stream = typeof(LanguageDescription).Assembly.GetManifestResourceStream(name) ?? throw new InvalidOperationException($"{name} isn't embedded.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    //a few sentences, glossed
    private static void WriteExamples(Language lang, TextWriter output, bool phonetic)
    {
        foreach (var example in Examples)
        {
            output.WriteLine();
            output.WriteLine(Syntax.Realize(lang, example.Utterance, example.Translation).Interlinear(phonetic));
        }
    }
}
