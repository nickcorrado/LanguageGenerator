using System.Reflection;

namespace LanguageGenerator;

/*
  one written token with its glosses, as in dog.PL, 3SG.F or tired.INTS: what it means, and which
  kinds of word it can and can't be
 */
internal static class TokenParser
{
    public const string StandardExample = "adjective:warm.CMPR  standard:[be.ADVS  subject:3SG.N  adjective:_] for 'warmer than it should be'";

    //the question words, in the roles they ask about
    public static readonly Dictionary<string, InterrogativeWord> QuestionWords = Enum.GetValues<InterrogativeWord>().ToDictionary(w => w.ToString().ToLowerInvariant());

    //the question words that fill no role, written on their own
    public static readonly Dictionary<string, QuestionAdverb> QuestionAdverbs = Enum.GetValues<QuestionAdverb>().ToDictionary(w => w.ToString().ToLowerInvariant());

    //what to write for a question word that fills no role, written where it can't go
    public static string OnItsOwn(string word) => $"{word} fills no role, so it's written on its own, as in leave.PST subject:3SG {word}.";

    /*
      an adjective, maybe with INTS for 'very' or CMPR for 'more', or both for 'much more', as
      small.CMPR.INTS is 'much smaller'. A standard is the phrase's or the clause's to give it
     */
    public static Adjective ParseAdjective(string token, int number)
    {
        var (meaning, features) = ParseWord(token, number);
        if (QuestionWords.ContainsKey(meaning) || QuestionAdverbs.ContainsKey(meaning))
        {
            throw new ClauseFormatException($"{meaning} isn't an adjective: a question word goes in the role it asks about, as in subject:who.", number);
        }
        if (meaning == "_")
        {
            throw new ClauseFormatException($"_ stands for what's compared only as a standard's own adjective: or manner:, bare, as in {StandardExample}.", number);
        }
        if (features.Contains(Derivation.Adverbial))
        {
            throw new ClauseFormatException($"'{meaning}' can't take ADV: an adverb made from an adjective is written manner:{meaning}, as in climb subject:2SG manner:careful for 'you climb carefully'.", number);
        }
        if (features.Find(f => f != Degree.Intensive && f != Degree.Comparative) is { } other)
        {
            throw new ClauseFormatException($"'{meaning}' can't take {other.Gloss}: adjectives have no features but CMPR and INTS yet.", number);
        }
        if (features.GroupBy(f => f).FirstOrDefault(g => g.Count() > 1) is { } repeated)
        {
            throw new ClauseFormatException($"'{meaning}' has more than one {repeated.Key.Gloss}.", number);
        }
        var intensive = features.Contains(Degree.Intensive);
        Grade? grade = features.Contains(Degree.Comparative) ? new Comparative(null, intensive ? new Much() : (Differential?)null)
            : intensive ? new Intensified()
            : (Grade?)null;
        return new Adjective(CheckMeaning(meaning, PartOfSpeech.Adjective, number), grade);
    }

    //how something is done, as an adjective: manner:careful is 'carefully', and manner:slow.INTS
    //'very slowly'
    public static Manner ParseManner(SyntaxValue value, int number)
    {
        if (value.Value is not SyntaxWord { Text: var token })
        {
            throw new ClauseFormatException($"manner: takes one adjective, as in manner:careful, not '{value.Text}'. Write manner: again for another.", number);
        }
        return new Manner(ParseAdjective(token, number));
    }

    //words for where besides here, there and the indefinites wait on spatial adpositions, which most
    //languages make them from
    private static readonly HashSet<string> PlaceAdverbs =
        ["inside", "outside", "above", "below", "upstairs", "downstairs", "away", "upstream", "downstream"];

    //'here' and 'there', which say a place by how far it is, as demonstratives do
    public static readonly Dictionary<string, Distance> PlaceDemonstratives = new()
    {
        ["here"] = Distance.Proximal,
        ["there"] = Distance.Distal,
    };

    public static readonly string PlaceRoles = "location:here, goal:here for 'to here' or source:here for 'from here'";

    //the indefinite pronouns, each its series and kind
    public static readonly Dictionary<string, (Series Series, Ontology Kind)> IndefiniteWords = new()
    {
        ["someone"] = (Series.Some, Ontology.Person),
        ["something"] = (Series.Some, Ontology.Thing),
        ["somewhere"] = (Series.Some, Ontology.Place),
        ["nobody"] = (Series.No, Ontology.Person),
        ["nothing"] = (Series.No, Ontology.Thing),
        ["nowhere"] = (Series.No, Ontology.Place),
        ["everyone"] = (Series.Every, Ontology.Person),
        ["everything"] = (Series.Every, Ontology.Thing),
        ["everywhere"] = (Series.Every, Ontology.Place),
        ["sometime"] = (Series.Some, Ontology.Time),
        ["never"] = (Series.No, Ontology.Time),
        ["always"] = (Series.Every, Ontology.Time),
    };

    //what an indefinite that only some roles take says, and the roles it goes in, for an error to suggest
    public static string Placed(string word, Ontology kind) =>
        $"{word} says {(kind == Ontology.Place ? "a place" : "a time")}, so it's {Joined(Indefinites.RolesOf(kind)!.Select(r => $"{r.ToString().ToLowerInvariant()}:{word}"), "or")}";

    private static string Joined(IEnumerable<string> items, string conjunction) => items.ToList() switch
    {
        [var one] => one,
        var many => $"{string.Join(", ", many[..^1])} {conjunction} {many[^1]}",
    };

    //other English words for them, and what to write instead
    private static readonly Dictionary<string, string> IndefiniteSpellings = new()
    {
        ["somebody"] = "someone",
        ["everybody"] = "everyone",
        ["noone"] = "nobody",
        ["anyone"] = "nobody in a negated clause, or someone in a question",
        ["anybody"] = "nobody in a negated clause, or someone in a question",
        ["anything"] = "nothing in a negated clause, or something in a question",
        ["anywhere"] = "nowhere in a negated clause, or somewhere in a question",
        ["ever"] = "never in a negated clause, or sometime in a question",
    };

    public static readonly Dictionary<string, Quantifier> QuantifierWords = Enum.GetValues<Quantifier>().ToDictionary(q => q.ToString().ToLowerInvariant());

    //an indefinite pronoun, which takes no glosses, or null if the word isn't one
    public static IndefinitePronoun? ParseIndefinite(string meaning, IReadOnlyList<Grammeme> features, int number)
    {
        if (IndefiniteSpellings.TryGetValue(meaning, out var instead))
        {
            throw new ClauseFormatException($"Write {instead}, not {meaning}.", number);
        }
        if (!IndefiniteWords.TryGetValue(meaning, out var indefinite))
        {
            return null;
        }
        return features.Count == 0 ? new IndefinitePronoun(indefinite.Series, indefinite.Kind)
            : throw new ClauseFormatException($"{meaning} can't take {features[0].Gloss}: an indefinite pronoun takes no glosses.", number);
    }

    /*
      a demonstrative standing alone, as in PROX for 'this' or DIST.PL for 'those', with a number and
      nothing else, or null if the token doesn't start with a distance
     */
    public static DemonstrativePronoun? ParseDemonstrativePronoun(string token, int number)
    {
        var parts = token.Split('.');
        if (!Glosses.TryGetValue(parts[0], out var first) || first is not Distance distance)
        {
            return null;
        }
        Number? count = null;
        foreach (var gloss in parts.Skip(1))
        {
            var feature = Glosses.TryGetValue(gloss, out var grammeme) ? grammeme
                : throw new ClauseFormatException($"'{gloss}' isn't a gloss.{Suggestion(gloss)}", number);
            count = feature switch
            {
                Number n when count is null => n,
                Number => throw new ClauseFormatException($"{parts[0]} has more than one number.", number),
                Case => throw new ClauseFormatException($"{parts[0]} can't take {feature.Gloss}: a demonstrative's case comes from its role.", number),
                _ => throw new ClauseFormatException($"{parts[0]} can't take {feature.Gloss} ({feature.Name}): a demonstrative standing alone has only a distance and a number.", number),
            };
        }
        return new DemonstrativePronoun(distance, count ?? Number.Singular);
    }

    //a word of its own saying when or how often, with no glosses
    public static Adverb ParseAdverb(SyntaxValue value, AdverbKind kind, int number)
    {
        var role = kind.ToString().ToLowerInvariant();
        if (value.Value is not SyntaxWord { Text: var token })
        {
            throw new ClauseFormatException($"An adverb is one word, as in {role}:{(kind == AdverbKind.When ? "now" : "again")}, not '{value.Text}'. Write {role}: again for another.", number);
        }
        var (meaning, features) = ParseWord(token, number);
        if (QuestionAdverbs.ContainsKey(meaning))
        {
            throw new ClauseFormatException(OnItsOwn(meaning), number);
        }
        if (QuestionWords.TryGetValue(meaning, out var asked))
        {
            throw new ClauseFormatException(asked == InterrogativeWord.When
                ? $"when asks about a time, so it's time:when, not {role}:when."
                : $"{meaning} isn't an adverb: a question word goes in the role it asks about, as in subject:who.", number);
        }
        if (meaning is "very" or "much")
        {
            throw new ClauseFormatException($"{meaning} goes on an adjective as INTS, as in adjective:tired.INTS or manner:slow.INTS.", number);
        }
        if (meaning == "not")
        {
            throw new ClauseFormatException("not is NEG on the verb, as in see.NEG.", number);
        }
        if (PlaceDemonstratives.ContainsKey(meaning))
        {
            throw new ClauseFormatException($"{meaning} says a place, so it's {PlaceRoles}, not {role}:{meaning}.", number);
        }
        if (IndefiniteWords.TryGetValue(meaning, out var indefinite))
        {
            throw new ClauseFormatException(Indefinites.RolesOf(indefinite.Kind) is not null
                ? $"{Placed(meaning, indefinite.Kind)}, not {role}:{meaning}."
                : $"{meaning} isn't an adverb: it fills a role, as in subject:{meaning}.", number);
        }
        if (PlaceAdverbs.Contains(meaning))
        {
            throw new ClauseFormatException($"'{meaning}' can't be said yet: words for where besides here, there and somewhere, like inside and upstream, wait on spatial adpositions.", number);
        }
        if (features.Count > 0)
        {
            throw new ClauseFormatException($"'{meaning}' can't take {features[0].Gloss}: an adverb takes no glosses. For 'very slowly', write manner:slow.INTS.", number);
        }
        return new Adverb(CheckMeaning(meaning, PartOfSpeech.Adverb, number), kind);
    }

    //a person and number, as in 3PL, and maybe a clusivity after them. Null if it isn't a pronoun
    public static Pronoun? ParsePronoun(string token, int number)
    {
        var parts = token.Split('.');
        if (parts[0].Length < 2 || !Glosses.TryGetValue(parts[0][..1], out var p) || p is not Person person
            || !Glosses.TryGetValue(parts[0][1..], out var n) || n is not Number count)
        {
            return null;
        }

        Clusivity? clusivity = null;
        Gender? gender = null;
        foreach (var gloss in parts.Skip(1))
        {
            var feature = Glosses.TryGetValue(gloss, out var grammeme) ? grammeme
                : throw new ClauseFormatException($"'{gloss}' isn't a gloss.{Suggestion(gloss)}", number);
            switch (feature)
            {
                case Clusivity when person != Person.First || count == Number.Singular:
                    throw new ClauseFormatException($"{parts[0]} can't take {feature.Gloss}: only 'we' includes or excludes the hearer.", number);
                case Clusivity c when clusivity is null:
                    clusivity = c;
                    break;
                case Clusivity:
                    throw new ClauseFormatException($"{parts[0]} has more than one clusivity.", number);
                //whether the language's pronouns have a gender for this person is up to the language
                case Gender g when g != Gender.Masculine && g != Gender.Feminine && g != Gender.Neuter:
                    throw new ClauseFormatException($"{parts[0]} can't take {g.Gloss}: a pronoun's gender is masculine, feminine or neuter.", number);
                case Gender g when gender is null:
                    gender = g;
                    break;
                case Gender:
                    throw new ClauseFormatException($"{parts[0]} has more than one gender.", number);
                case Case:
                    throw new ClauseFormatException($"{parts[0]} can't take {feature.Gloss}: a pronoun's case comes from its role.", number);
                default:
                    throw new ClauseFormatException($"{parts[0]} can't take {feature.Gloss} ({feature.Name}) yet: pronouns have only person, number, clusivity and gender.", number);
            }
        }
        return person == Person.First ? new FirstPerson(count, clusivity, gender)
            : person == Person.Second ? new SecondPerson(count, gender)
            : new ThirdPerson(count, gender, new Unregarded());
    }

    /*
      a name, written with a capital as Marta is, or null for anything else. It takes no glosses,
      since it's one particular person or place, and it's one word, letters with any hyphens and
      apostrophes between them, as Jean-Luc and O'Brien are
     */
    public static Name? ParseName(string token, int number)
    {
        var word = token.Split('.')[0];
        if (!Name.LooksLike(word))
        {
            return null;
        }
        if (token.Contains('.'))
        {
            throw new ClauseFormatException($"{word} is a name, so it takes no glosses: it's one particular person or place, and singular and definite already.", number);
        }
        return new Name(CheckName(word, number));
    }

    //a name, which has to be written as a word is
    public static string CheckName(string name, int number) => IsWord(name) ? name
        : throw new ClauseFormatException($"'{name}' isn't a name: a name is one word, letters with hyphens or apostrophes between them, as Jean-Luc and O'Brien are.", number);

    //a word, without its sense or its glosses, which has to be written as one
    public static string CheckWord(string word, int number) => IsWord(word) ? word
        : throw new ClauseFormatException($"'{word}' isn't a word: a word is letters, with hyphens or apostrophes between them, as well-being and o'clock are.", number);

    //letters, with any hyphens or apostrophes each between two of them
    private static bool IsWord(string text) => text.Split('-', '\'').All(part => part.Length > 0 && part.All(char.IsLetter));

    /*
      a word's meaning as this part of speech, which has to be one the word can have: one of its
      senses where it has more than one, as day(not-night) is, and otherwise the word alone
     */
    public static string CheckMeaning(string meaning, PartOfSpeech partOfSpeech, int number)
    {
        CheckWord(meaning.Split('(')[0], number);
        try
        {
            Concepts.Clics.MeaningOf(meaning, partOfSpeech);
        }
        catch (FormatException e)
        {
            throw new ClauseFormatException(e.Message, number);
        }
        return meaning;
    }

    //a meaning and the glosses after it, as in dog.PL. Case doesn't matter in a meaning, so dog and
    //Dog are one word, but where a noun goes, a capital makes a name, as ParseName reads it
    public static (string Meaning, List<Grammeme> Features) ParseWord(string token, int number)
    {
        var parts = token.Split('.');
        var meaning = parts[0].ToLowerInvariant();
        if (meaning.Length == 0)
        {
            throw new ClauseFormatException($"'{token}' needs a word before its glosses.", number);
        }
        return (meaning, [.. parts.Skip(1).Select(gloss => Glosses.TryGetValue(gloss, out var grammeme) ? grammeme
            : throw new ClauseFormatException($"'{gloss}' isn't a gloss.{Suggestion(gloss)}", number))]);
    }

    //every value of every category, by its gloss, a category being a kind of grammeme, or a kind of one, as a situational modality is
    public static readonly Dictionary<string, Grammeme> Glosses = typeof(Grammeme).Assembly.GetTypes()
        .Where(t => t.IsSubclassOf(typeof(Grammeme)))
        .SelectMany(t => t.GetProperties(BindingFlags.Public | BindingFlags.Static).Where(p => p.PropertyType == t))
        .Select(p => (Grammeme)p.GetValue(null)!)
        .ToDictionary(t => t.Gloss);

    //a guess at the gloss meant, from its name: PAST or past for PST, PERFECTIVE for PFV
    private static string Suggestion(string gloss)
    {
        var meant = Glosses.Values.FirstOrDefault(t => t.Name.StartsWith(gloss, StringComparison.OrdinalIgnoreCase))
            ?? Glosses.Values.FirstOrDefault(t => t.Gloss.Equals(gloss, StringComparison.OrdinalIgnoreCase));
        return meant is null ? "" : $" Did you mean {meant.Gloss}, for {meant.Name.ToLowerInvariant()}?";
    }
}
