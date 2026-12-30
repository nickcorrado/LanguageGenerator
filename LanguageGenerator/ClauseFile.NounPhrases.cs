namespace LanguageGenerator;

//what fills a role: a noun phrase and everything in it, a pronoun, or several joined
public static partial class ClauseFile
{
    /*
      a noun and its adjectives, in parentheses, as in (dog.PL big old), and how the speaker regards
      whoever it is, as in (king.DEF standing:above.distant). A possessor can be a noun phrase in
      parentheses of its own, as in (son possessor:(sister possessor:1SG)) for 'my sister's son', and
      nothing else can. A pronoun goes in parentheses only with its standing
     */
    private static Argument ParseModifiedNounPhrase(SyntaxGroup group, int number)
    {
        CheckShape(group, number);
        var items = group.Items;
        var head = items[0].Text;
        //a part of a pronoun or a demonstrative, as in (1PL part:all) for 'all of us', is said of the whole
        var parts = items.Skip(1).Where(i => i.Role == "part").ToList();
        if (parts.Count > 1)
        {
            throw new ClauseFormatException($"'{head}' has more than one part:.", number);
        }
        Portion? portion = parts.Count == 1 ? ParsePortion(parts[0], head, number) : (Portion?)null;
        if (TokenParser.ParsePronoun(head, number) is { } pronoun)
        {
            List<SyntaxItem> rest = [.. items.Where(i => i.Role != "part")];
            Pronoun regarded = portion is null || rest.Count > 1 ? Regarded(pronoun, head, rest, number) : pronoun;
            return portion is { } part ? new Argument.Partitive(part, regarded) : regarded;
        }
        if (TokenParser.ParseDemonstrativePronoun(head, number) is { } demonstrative)
        {
            return portion is { } part && items.Count == 2 ? new Argument.Partitive(part, demonstrative)
                : throw new ClauseFormatException($"{head} can't take adjectives: a demonstrative goes on its noun, as in (key.{demonstrative.Distance.Gloss} small).", number);
        }
        foreach (var item in items.Skip(1).Where(i => i.Role is not (null or "possessor" or "relative" or "standard" or "standing" or "part")))
        {
            throw new ClauseFormatException($"Noun phrases can't have {A(item.Role!)} yet, only adjectives, a number, an ordinal, a quantifier, a part, a possessor, a standard, a relative clause and a standing.", number);
        }
        var parsed = ParseArgument(items[0].Value, number).Value as NounPhrase
            ?? throw new ClauseFormatException($"{head} can't take adjectives, a number or a possessor yet.", number);
        if (parsed.Head.Value is IndefinitePronoun or Name && items.Skip(1).FirstOrDefault(i => i.Role is not ("relative" or "standing")) is { } extra)
        {
            throw new ClauseFormatException($"{head} takes only a relative clause and a standing, not '{extra.Text}'.", number);
        }
        var modifiers = ParseModifiers(group, number);
        //an indefinite pronoun or a name takes nothing but its relative clause and standing
        if (parsed.Head.Value is not Noun noun)
        {
            return parsed with { Relative = modifiers.Relative, Regard = modifiers.Regard };
        }
        var adjectives = modifiers.Standard is { } than ? WithStandard(modifiers.Adjectives, than, head, number) : modifiers.Adjectives;
        var determination = Determined(noun.Determination, head, TokenParser.ParseWord(head, number).Features.OfType<Number>().FirstOrDefault(), modifiers.Count, modifiers.Quantifier, number);
        //a possessor makes its noun definite, as 'my dog' is, and takes the article's place
        if (modifiers.Possessor.HasValue && determination.Value is Determination.Bare bare)
        {
            determination = new Determination.Definite(null, bare.Amount);
        }
        var phrase = new NounPhrase(noun with
        {
            Adjectives = [.. adjectives],
            Ordinal = modifiers.Ordinal,
            Possessor = modifiers.Possessor,
            Determination = determination,
        }, modifiers.Relative, modifiers.Regard);
        return portion is { } whole ? new Argument.Partitive(whole, phrase) : phrase;
    }

    //parentheses hold a noun first, and nothing nested but a possessor, a standard or a relative clause
    private static void CheckShape(SyntaxGroup group, int number)
    {
        var items = group.Items;
        if (items.FirstOrDefault(i => i.Value.Value is SyntaxClause && i.Role is not ("relative" or "standard")) is { } clause)
        {
            throw Misplaced($"'{clause.Text}' in a noun phrase", number);
        }
        if (items.FirstOrDefault(i => i.Value.Value is SyntaxGroup && i.Role is not ("possessor" or "standard")) is { } nested)
        {
            throw new ClauseFormatException($"Only a possessor or a standard can be a noun phrase of its own inside parentheses, as in (son possessor:(sister possessor:1SG)), not '{nested.Text}'.", number);
        }
        if (items.Count == 0)
        {
            throw new ClauseFormatException("A noun phrase in parentheses needs a noun.", number);
        }
        if (items[0].Role is not null)
        {
            throw new ClauseFormatException($"A noun phrase in parentheses starts with its noun, not '{items[0].Text}'.", number);
        }
    }

    //what's written after a noun in its parentheses, less its part:, which a pronoun and a demonstrative can have too
    private static NounModifiers ParseModifiers(SyntaxGroup group, int number)
    {
        var head = group.Items[0].Text;
        int? count = null;
        int? ordinal = null;
        Quantifier? quantifier = null;
        Argument? possessor = null;
        Standard? standard = null;
        Propositional? relative = null;
        Regard regard = new Unregarded();
        var adjectives = new List<Adjective>();
        foreach (var item in group.Items.Skip(1).Where(i => i.Role != "part"))
        {
            var word = item.Value.Text;
            if (item.Role == "standing")
            {
                regard = regard.Value is Unregarded ? ParseStanding(item.Value, number)
                    : throw new ClauseFormatException($"'{head}' has more than one standing.", number);
            }
            else if (item.Role == "relative")
            {
                relative = relative is null ? ParseRelative(item.Value, number)
                    : throw new ClauseFormatException($"'{head}' has more than one relative clause.", number);
            }
            else if (item.Role == "possessor")
            {
                if (possessor.HasValue)
                {
                    throw new ClauseFormatException($"'{head}' has more than one possessor.", number);
                }
                possessor = ParseArgument(item.Value, number);
                if (possessor.GetValueOrDefault().Value is QuestionWord)
                {
                    throw new ClauseFormatException("A possessor can't be a question word yet, as in 'whose house'.", number);
                }
            }
            else if (item.Role == "standard")
            {
                if (standard.HasValue)
                {
                    throw new ClauseFormatException($"'{head}' has more than one standard.", number);
                }
                standard = item.Value.Value is SyntaxClause compared ? ParseStandard(compared, number) : StandardArgument(item.Value, number);
            }
            else if (word.All(char.IsAsciiDigit))
            {
                if (count is not null)
                {
                    throw new ClauseFormatException($"'{head}' has more than one number.", number);
                }
                count = int.Parse(word);
                if (count is < 1 or > NumeralSystem.Largest)
                {
                    throw new ClauseFormatException($"Numbers go from 1 to {NumeralSystem.Largest} for now, not {word}.", number);
                }
            }
            else if (word.Length > 2 && word[..^2].All(char.IsAsciiDigit) && word[^2..] is "st" or "nd" or "rd" or "th")
            {
                if (ordinal is not null)
                {
                    throw new ClauseFormatException($"'{head}' has more than one ordinal.", number);
                }
                ordinal = int.Parse(word[..^2]);
                if (ordinal is < 1 or > NumeralSystem.Largest)
                {
                    throw new ClauseFormatException($"Ordinals go from 1st to {NumeralSystem.Largest}th for now, not {word}.", number);
                }
            }
            else if (TokenParser.QuantifierWords.TryGetValue(word.Split('.')[0], out var q))
            {
                quantifier = word.Contains('.') ? throw new ClauseFormatException($"{q.ToString().ToLowerInvariant()} takes no glosses: its noun has them, as in ({head} {word.Split('.')[0]}).", number)
                    : quantifier is null ? q
                    : throw new ClauseFormatException($"'{head}' has more than one quantifier.", number);
            }
            else
            {
                adjectives.Add(ParseModifyingAdjective(word, group, number));
            }
        }
        return new NounModifiers(count, ordinal, quantifier, possessor, standard, relative, regard, adjectives);
    }

    //a word on its own that's none of a noun's other modifiers, so it's an adjective, unless it's one of those written another way
    private static Adjective ParseModifyingAdjective(string word, SyntaxGroup group, int number)
    {
        var head = group.Items[0].Text;
        var bare = word.Split('.')[0];
        if (bare == "each")
        {
            throw new ClauseFormatException($"Write every for each, as in ({head} every).", number);
        }
        if (Conjunctions.ContainsKey(word))
        {
            throw new ClauseFormatException($"Write {word} first, before what it joins, as in ({word} dog.DEF cat.DEF), not '{group.Text}'.", number);
        }
        if (NumberWords.Contains(bare))
        {
            throw new ClauseFormatException($"Write numbers in digits, as in ({head} 3), not '{word}'.", number);
        }
        if (OrdinalWords.Contains(bare))
        {
            throw new ClauseFormatException($"Write ordinals in digits, as in ({head} 3rd), not '{word}'.", number);
        }
        return TokenParser.ParseAdjective(word, number);
    }

    //a standard goes with the noun's one comparative adjective, as in (arm.PL strong.CMPR standard:...)
    private static IReadOnlyList<Adjective> WithStandard(IReadOnlyList<Adjective> adjectives, Standard standard, string head, int number)
    {
        var compared = adjectives.Where(a => a.Grade is { Value: Comparative }).ToList();
        if (compared.Count != 1)
        {
            throw new ClauseFormatException(compared.Count == 0
                ? $"A standard: in a noun phrase compares its comparative adjective, as in ({head} big.CMPR standard:cat) for 'a bigger {head.Split('.')[0]} than the cat'."
                : $"A standard: goes with one comparative, and '{head}' has more than one.", number);
        }
        return [.. adjectives.Select(a => a == compared[0] ? Compared(a, standard) : a)];
    }

    /*
      a noun's determination with what its parentheses add: a count, many or few as its amount, or
      some, no or every in its determiner's place. Some, no and every can't take an article, a
      demonstrative or an amount, and NDF takes no amount, being one. An amount gives the noun its
      number, so a number gloss that says another is refused, as every takes only a singular. All
      and most are always a part of something, and so are some, no and every on a definite noun, so
      each of them is written part:
     */
    private static Determination Determined(Determination determination, string head, Number? glossed, int? count, Quantifier? quantifier, int number)
    {
        var bare = head.Split('.')[0];
        var name = quantifier?.ToString().ToLowerInvariant();
        if (quantifier is Quantifier.All or Quantifier.Most
            || quantifier is Quantifier.Some or Quantifier.No or Quantifier.Every && determination.Value is Determination.Definite)
        {
            throw new ClauseFormatException($"{name} here is a part of '{head}', so write part:{name}, as in ({head} part:{name}).", number);
        }
        if (count is not null && quantifier is Quantifier.Many or Quantifier.Few)
        {
            throw new ClauseFormatException($"'{head}' takes a number or {name}, not both.", number);
        }
        if (quantifier is Quantifier.Some or Quantifier.No or Quantifier.Every)
        {
            if (determination.Value is Determination.Indefinite)
            {
                throw new ClauseFormatException($"'{head}' takes {name} or NDF, not both: write ({bare} {name}).", number);
            }
            if (count is { } n)
            {
                throw new ClauseFormatException($"'{head}' takes {name} or a number, not both: for {name} of {n}, write part:{name}, as in ({bare}.DEF {n} part:{name}).", number);
            }
            return quantifier switch
            {
                Quantifier.Some => new Determination.Some(glossed ?? Number.Singular),
                Quantifier.No => new Determination.No(glossed ?? Number.Singular),
                Quantifier.Every => glossed is null || glossed == Number.Singular ? new Determination.Every()
                    : throw new ClauseFormatException($"every is one at a time, so its noun is singular: write ({bare} every), not {head}.", number),
                _ => throw new ArgumentOutOfRangeException(nameof(quantifier), quantifier, null),
            };
        }
        Amount? amount = count is { } counted ? new Cardinal(counted)
            : quantifier == Quantifier.Many ? new Many()
            : quantifier == Quantifier.Few ? new Few()
            : (Amount?)null;
        if (amount is not { } said)
        {
            return determination;
        }
        var written = count?.ToString() ?? name;
        if (glossed is { } g && g != said.Number)
        {
            throw new ClauseFormatException($"{written} makes '{bare}' {said.Number.Gloss}, and a language without that says the nearest number it has, so write ({bare} {written}), not {g.Gloss}.", number);
        }
        return determination switch
        {
            Determination.Bare => new Determination.Bare(said),
            Determination.Definite definite => definite with { Amount = said },
            Determination.Indefinite => throw new ClauseFormatException($"NDF is one, as 'a {bare}' is, so it takes no {written}: write ({bare} {written}).", number),
            Determination.Some or Determination.No or Determination.Every => throw new InvalidOperationException("A noun's own glosses give it no quantifier."),
        };
    }

    //what part: says of its whole: a count, many or few, or a share of it, as in part:3 and part:all
    private static Portion ParsePortion(SyntaxItem part, string head, int number)
    {
        var word = part.Value.Text;
        if (part.Value.Value is not SyntaxWord || word.Contains('.'))
        {
            throw new ClauseFormatException($"part: takes a number or a quantifier, with no glosses, as in ({head} part:all), not '{word}'.", number);
        }
        if (word.All(char.IsAsciiDigit))
        {
            var count = int.Parse(word);
            return count is >= 1 and <= NumeralSystem.Largest ? new Cardinal(count)
                : throw new ClauseFormatException($"Numbers go from 1 to {NumeralSystem.Largest} for now, not {word}.", number);
        }
        return word switch
        {
            "many" => new Many(),
            "few" => new Few(),
            "some" => new Portion.Some(),
            "no" => new Portion.No(),
            "every" => new Portion.Every(),
            "all" => new Portion.All(),
            "most" => new Portion.Most(),
            "each" => throw new ClauseFormatException($"Write every for each, as in ({head} part:every).", number),
            "none" => throw new ClauseFormatException($"Write no for none, as in ({head} part:no).", number),
            _ => throw new ClauseFormatException($"part: takes a number or a quantifier, {string.Join(", ", QuantifierNames)}, as in ({head} part:all), not '{word}'.", number),
        };
    }

    //English number words, which a numeral should be written in digits instead of
    private static readonly HashSet<string> NumberWords =
    [
        "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve",
        "thirteen", "fourteen", "fifteen", "sixteen", "seventeen", "eighteen", "nineteen", "twenty", "thirty",
        "forty", "fifty", "sixty", "seventy", "eighty", "ninety", "hundred", "thousand", "dozen",
    ];

    //English ordinals, which should be written in digits too. Second isn't here, since it's also a
    //noun, and last isn't, since it's no ordinal
    private static readonly HashSet<string> OrdinalWords =
    [
        "first", "third", "fourth", "fifth", "sixth", "seventh", "eighth", "ninth", "tenth", "eleventh", "twelfth",
        "thirteenth", "fourteenth", "fifteenth", "sixteenth", "seventeenth", "eighteenth", "nineteenth", "twentieth",
        "thirtieth", "fortieth", "fiftieth", "sixtieth", "seventieth", "eightieth", "ninetieth", "hundredth",
    ];

    /*
      a coordination in parentheses, conjunction first, as in (and dog.DEF cat.DEF): the conjunction and
      the two or more things it joins, which fill no roles of their own, or null if the parentheses
      hold something else
     */
    private static (Conjunction Conjunction, List<SyntaxValue> Items)? Coordinating(SyntaxGroup group, int number)
    {
        if (group.Items is not [{ Role: null, Value.Value: SyntaxWord { Text: var first } }, ..] || !Conjunctions.TryGetValue(first, out var conjunction))
        {
            return null;
        }
        if (group.Items.Count < 3)
        {
            throw new ClauseFormatException($"'{group.Text}' joins too few things: {first} needs two or more, as in ({first} dog.DEF cat.DEF).", number);
        }
        if (group.Items.Skip(1).FirstOrDefault(i => i.Role is not null) is { } filling)
        {
            throw new ClauseFormatException($"What {first} joins fills the role the parentheses are written with, so it has none of its own, as '{filling.Text}' does.", number);
        }
        return (conjunction, [.. group.Items.Skip(1).Select(i => i.Value)]);
    }

    //adjectives said together, as in adjective:(and warm crowded)
    private static AdjectiveCoordination ParseAdjectiveCoordination(SyntaxGroup group, int number)
    {
        if (Coordinating(group, number) is not var (conjunction, items) || conjunction == Conjunction.But || items.Any(i => i.Value is not SyntaxWord))
        {
            throw new ClauseFormatException($"Adjectives in parentheses are joined with and or or first, as in adjective:(and warm crowded), not '{group.Text}'.", number);
        }
        return new AdjectiveCoordination(conjunction, [.. items.Select(item => TokenParser.ParseAdjective(item.Text, number))]);
    }

    /*
      what a role saying where, to where or from where holds: 'here' or 'there', which can't take a
      configuration, as a question's where can't, with MED on 'there' for one near the hearer or
      neither near nor far, or anything else a role holds
     */
    private static Argument ParseObliqueArgument(SyntaxValue value, Role role, Configuration configuration, int number)
    {
        if (value.Value is not SyntaxWord { Text: var token })
        {
            return ParseArgument(value, number);
        }
        var (meaning, features) = TokenParser.ParseWord(token, number);
        var restricted = TokenParser.IndefiniteWords.TryGetValue(meaning, out var indefinite) && Indefinites.RolesOf(indefinite.Kind) is not null;
        var distance = TokenParser.PlaceDemonstratives.GetValueOrDefault(meaning);
        if (distance is null && !restricted)
        {
            return ParseArgument(value, number);
        }
        if (restricted ? !Indefinites.RolesOf(indefinite.Kind)!.Contains(role) : role is not (Role.Location or Role.Goal or Role.Source))
        {
            var says = restricted ? TokenParser.Placed(meaning, indefinite.Kind) : $"{meaning} says a place, so it's {TokenParser.PlaceRoles.Replace("here", meaning)}";
            throw new ClauseFormatException($"{says}, not {role.ToString().ToLowerInvariant()}:{meaning}.", number);
        }
        if (configuration != Configuration.At)
        {
            throw new ClauseFormatException($"{meaning} can't take a configuration, as in 'under {meaning}'.", number);
        }
        //what isn't 'here' or 'there' is an indefinite
        if (distance is null)
        {
            return new NounPhrase(TokenParser.ParseIndefinite(meaning, features, number)!, null, new Unregarded());
        }
        return features switch
        {
            [] => new DemonstrativePlace(distance),
            [var medial] when medial == Distance.Medial && meaning == "there" => new DemonstrativePlace(Distance.Medial),
            [var other, ..] => throw new ClauseFormatException($"{meaning} can't take {other.Gloss}: only there takes a gloss, MED, for a place near the hearer or neither near nor far.", number),
        };
    }

    //a word, a noun phrase or a coordination; a clause in brackets is only ever an object, which
    //ParseRoles reads before it gets here
    private static Argument ParseArgument(SyntaxValue value, int number)
    {
        if (value.Value is SyntaxClause clause)
        {
            throw Misplaced($"'{clause.Text}'", number);
        }
        if (value.Value is SyntaxGroup group && Coordinating(group, number) is var (conjunction, items))
        {
            if (conjunction == Conjunction.But)
            {
                throw new ClauseFormatException("but joins only clauses, on a line of its own starting with but.", number);
            }
            var joined = items.Select(item => ParseArgument(item, number)).ToList();
            if (joined.Any(a => a.Value is QuestionWord))
            {
                throw new ClauseFormatException($"A question word can't be joined to anything with {conjunction.ToString().ToLowerInvariant()} yet.", number);
            }
            return new Coordination(conjunction, [.. joined]);
        }
        if (value.Value is SyntaxGroup phrase)
        {
            return ParseModifiedNounPhrase(phrase, number);
        }
        var token = value.Text;
        if (token == "_")
        {
            return new Gap(null);
        }
        if (Binding.Placeholders.TryGetValue(token, out var placeholder))
        {
            return placeholder;
        }
        if (TokenParser.ParsePronoun(token, number) is { } pronoun)
        {
            return pronoun;
        }
        if (TokenParser.ParseDemonstrativePronoun(token, number) is { } demonstrative)
        {
            return demonstrative;
        }
        if (TokenParser.ParseName(token, number) is { } name)
        {
            return new NounPhrase(name, null, new Unregarded());
        }
        var (noun, features) = TokenParser.ParseWord(token, number);
        if (TokenParser.QuestionAdverbs.ContainsKey(noun))
        {
            throw new ClauseFormatException(TokenParser.OnItsOwn(noun), number);
        }
        if (TokenParser.PlaceDemonstratives.ContainsKey(noun))
        {
            throw new ClauseFormatException($"{noun} says a place, so it's {TokenParser.PlaceRoles}, on its own.", number);
        }
        if (TokenParser.ParseIndefinite(noun, features, number) is { } indefinite)
        {
            return Indefinites.RolesOf(indefinite.Kind) is null ? new NounPhrase(indefinite, null, new Unregarded())
                : throw new ClauseFormatException($"{TokenParser.Placed(noun, indefinite.Kind)}, on its own.", number);
        }
        if (TokenParser.QuestionWords.TryGetValue(noun, out var asked))
        {
            return features.Count == 0 ? new QuestionWord(asked)
                : throw new ClauseFormatException($"{noun} can't take {features[0].Gloss}: a question word takes no glosses.", number);
        }
        Number? count = null;
        Definiteness? definiteness = null;
        Distance? distance = null;
        foreach (var feature in features)
        {
            switch (feature)
            {
                case Distance when distance is not null:
                    throw new ClauseFormatException($"'{noun}' has more than one demonstrative.", number);
                case Distance when definiteness is { } article:
                    throw BothDeterminers(article);
                case Definiteness article when distance is not null:
                    throw BothDeterminers(article);
                case Distance d:
                    distance = d;
                    break;
                case Number n when count is null:
                    count = n;
                    break;
                case Number:
                    throw new ClauseFormatException($"'{noun}' has more than one number.", number);
                case Definiteness d when definiteness is null:
                    definiteness = d;
                    break;
                case Definiteness:
                    throw new ClauseFormatException($"'{noun}' is either DEF or NDF, not both.", number);
                case Case:
                    throw new ClauseFormatException($"'{noun}' can't take {feature.Gloss}: a noun's case comes from its role.", number);
                case Polarity:
                    throw new ClauseFormatException($"'{noun}' can't take {feature.Gloss}: it's the verb that's negated, or for 'no {noun}', write ({noun} no).", number);
                case Quantification:
                    throw new ClauseFormatException($"'{noun}' can't take {feature.Gloss}: write NDF for 'a {noun}', and a quantifier as a word, as in ({noun} some) or ({noun} every).", number);
                default:
                    throw new ClauseFormatException($"'{noun}' can't take {feature.Gloss} ({feature.Name}) yet: nouns have only number, definiteness and a demonstrative.", number);
            }
        }
        var said = count ?? Number.Singular;
        //NDF is 'a', one thing that counts, and any other indefinite is said with some
        if (definiteness == Definiteness.Indefinite && said != Number.Singular)
        {
            throw new ClauseFormatException($"NDF is one, as 'a {noun}' is, so it takes no {said.Gloss}: for more than one, write ({noun}.{said.Gloss} some).", number);
        }
        Determination determination = distance is { } pointed ? new Determination.Definite(pointed, said)
            : definiteness == Definiteness.Definite ? new Determination.Definite(null, said)
            : definiteness == Definiteness.Indefinite ? new Determination.Indefinite()
            : new Determination.Bare(said);
        return new NounPhrase(new Noun(TokenParser.CheckMeaning(noun, PartOfSpeech.Noun, number), [], null, determination, null), null, new Unregarded());

        ClauseFormatException BothDeterminers(Definiteness article) =>
            new($"'{noun}' takes a demonstrative or {article.Gloss}, not both: a demonstrative already makes it definite.", number);
    }

    /*
      a pronoun in parentheses with how the speaker regards whoever it is, as in (3SG.F
      standing:above.distant), which only a third person has: the speaker never stands some way to
      themselves, and the hearer stands as the line's hearer: says
     */
    private static Pronoun Regarded(Pronoun pronoun, string head, IReadOnlyList<SyntaxItem> items, int number)
    {
        if (items.Skip(1).FirstOrDefault(i => i.Role != "standing") is { } other)
        {
            throw new ClauseFormatException(other.Role is null && TokenParser.QuantifierWords.ContainsKey(other.Text)
                ? $"{other.Text} here is a part of {head}, so write part:{other.Text}, as in ({head} part:{other.Text})."
                : $"{head} can't take '{other.Text}': a pronoun goes in parentheses only with its standing: or a part:, as in (3SG.F standing:above.distant) or (1PL part:all).", number);
        }
        var standings = items.Skip(1).ToList();
        if (standings.Count != 1)
        {
            throw new ClauseFormatException(standings.Count == 0
                ? $"A pronoun goes in parentheses only with its standing:, as in ({head} standing:above.distant); write {head} alone otherwise."
                : $"'{head}' has more than one standing.", number);
        }
        return pronoun switch
        {
            ThirdPerson third => third with { Regard = ParseStanding(standings[0].Value, number) },
            FirstPerson => throw new ClauseFormatException($"{head} can't take a standing: the speaker never stands some way to themselves.", number),
            SecondPerson => throw new ClauseFormatException($"{head} can't take a standing: the hearer stands to the speaker as the line's hearer: says.", number),
        };
    }
}
