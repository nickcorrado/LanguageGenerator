namespace LanguageGenerator;

//what's said to someone, and lines with no verb: fragments, calls, interjections and answers
public static partial class ClauseFile
{
    //a line with a verb first is a clause, and one that starts with a role has none, so it's a fragment
    private static Utterance ParseUtterance(SyntaxClause written, int number)
    {
        if (written.Items is [{ Role: not null }, ..])
        {
            return ParseFragment(written, number);
        }
        var statement = Ungapped(ParseClause(written, number, null, told: false, out var said), number);
        return new Message(statement, ToHearer(said, number) ?? throw new ClauseFormatException(NeedsHearer, number));
    }

    private const string HearerSays = "hearer: is how whoever it's said to stands to the speaker: their power, above, equal or below, and their distance, close or distant, as in hearer:below.distant, or hearer:general for no one in particular, as a sign or a heading is said to";
    private static readonly string NeedsHearer = $"Every line says who it's said to with hearer:. {HearerSays}.";
    private static readonly Dictionary<string, Power> Powers = Enum.GetValues<Power>().ToDictionary(p => p.ToString().ToLowerInvariant());
    private static readonly Dictionary<string, SocialDistance> Distances = Enum.GetValues<SocialDistance>().ToDictionary(d => d.ToString().ToLowerInvariant());

    private const string StandingSays = "standing: is how someone a line speaks of stands to its speaker, written in their noun's parentheses: their power, above, equal or below, and their distance, close or distant, as in (king.DEF standing:above.distant) or (3SG.F standing:equal.close)";

    //who a line is said to, as hearer: writes it, before any addressee: is known
    private static Hearer ParseHearer(SyntaxValue value, int number) =>
        value.Text == "general" ? new General()
        : StandingOf(value.Text) is { } standing ? new Particular(standing, null)
        : throw new ClauseFormatException($"'{value.Text}' isn't a hearer. {HearerSays}.", number);

    //how someone spoken of stands to the speaker, as standing: writes it
    private static Standing ParseStanding(SyntaxValue value, int number) => StandingOf(value.Text)
        ?? throw new ClauseFormatException($"'{value.Text}' isn't a standing. {StandingSays}.", number);

    //a power and a distance, as in below.distant, or null if it isn't one
    private static Standing? StandingOf(string text) =>
        text.Split('.') is [var power, var distance] && Powers.TryGetValue(power, out var p) && Distances.TryGetValue(distance, out var d) ? new Standing(p, d) : null;

    //who a clause says it's said to, as hearer: and addressee: write it, which only a line's own clause can
    private record Spoken(Hearer? Hearer, NounPhrase? Addressee);

    //who a line calls, regarded as its hearer stands, which a standing: of their own would only say again
    private static NounPhrase? Regarded(NounPhrase? addressee, Standing standing, int number) => addressee switch
    {
        null => null,
        { Regard.Value: Standing } => throw new ClauseFormatException("Who's called stands to the speaker as the line's hearer: says, so an addressee takes no standing: of its own.", number),
        _ => addressee with { Regard = standing },
    };

    //who a line is said to, from its hearer: and its addressee:, if it calls someone, who is then who it's said to
    private static Hearer? ToHearer(Spoken said, int number)
    {
        var addressee = said.Addressee;
        if (said.Hearer is not { } hearer)
        {
            return addressee is null ? null : throw new ClauseFormatException(NeedsHearer, number);
        }
        return hearer switch
        {
            General when addressee is not null => throw new ClauseFormatException("A line that calls someone with addressee: is said to them, so its hearer: is how they stand to the speaker, not general.", number),
            General => hearer,
            Particular particular => particular with { Addressee = Regarded(addressee, particular.Standing, number) },
        };
    }

    /*
      a line with no verb: a phrase on its own, as noun:, or an oblique, as goal: or beneficiary:,
      either of them said to someone or not, a heading, which is its label: and its title as noun:,
      or just addressee:, calling someone. It asks nothing, and has no gap, which only a relative
      clause has
     */
    private static Utterance ParseFragment(SyntaxClause written, int number)
    {
        const string Says = "A line with no verb is a fragment, which says a noun:, an oblique such as goal: or beneficiary:, a heading's label: and noun:, an interjection:, an answer:, or who's called, as addressee:, each with its hearer:";
        NounPhrase? addressee = null;
        Hearer? heard = null;
        //an interjection or an answer, which are said alike
        Fragment? exclamation = null;
        Argument? label = null;
        Argument? noun = null;
        Oblique? oblique = null;
        foreach (var item in written.Items)
        {
            if (item.Role is not { } name)
            {
                throw new ClauseFormatException($"'{item.Text}' needs a role. {Says}. A clause starts with its verb.", number);
            }
            var (role, configuration) = ParseConfiguration(name, number);
            var isOblique = ObliqueRoles.TryGetValue(role, out var obliqueRole);
            if (configuration != Configuration.At && !(isOblique && Oblique.Spatial.Contains(obliqueRole)))
            {
                throw new ClauseFormatException($"Only a role saying where can say in, on or under, as location., goal., source. and route. do, not {role}.", number);
            }
            if (role is "addressee" && addressee is not null || role is "hearer" && heard.HasValue || role is "interjection" or "answer" && exclamation.HasValue || role is "label" && label.HasValue || role is "noun" && noun.HasValue || isOblique && oblique is not null)
            {
                throw new ClauseFormatException(isOblique ? "A fragment says one oblique."
                    : role is "interjection" or "answer" ? "A fragment says one interjection: or answer:." : $"The fragment has more than one {role}.", number);
            }
            switch (role)
            {
                case "addressee":
                    addressee = ToAddressee(ParseArgument(item.Value, number), number);
                    break;
                case "hearer":
                    heard = ParseHearer(item.Value, number);
                    break;
                case "interjection":
                    exclamation = ParseInterjection(item.Value, number);
                    break;
                case "answer":
                    exclamation = ParseAnswer(item.Value, number);
                    break;
                case "label":
                    label = Alone(ParseArgument(item.Value, number), number);
                    break;
                case "noun":
                    noun = Alone(ParseArgument(item.Value, number), number);
                    break;
                case var _ when isOblique:
                    oblique = new Oblique(obliqueRole, Alone(ParseObliqueArgument(item.Value, obliqueRole, configuration, number), number), configuration);
                    break;
                default:
                    throw new ClauseFormatException($"{Says}, not {role}:. A clause starts with its verb.", number);
            }
        }
        if (oblique is not null && (noun.HasValue || label.HasValue))
        {
            throw new ClauseFormatException("A fragment says a noun: or an oblique, not both.", number);
        }
        var hearer = ToHearer(new Spoken(heard, addressee), number);
        Message Said(Fragment fragment) => new(fragment, hearer ?? throw new ClauseFormatException(NeedsHearer, number));
        if (exclamation is { } exclaimed)
        {
            return noun.HasValue || label.HasValue || oblique is not null
                ? throw new ClauseFormatException("An interjection: or answer: is said on its own, or to someone with addressee:, not with a noun: or an oblique yet.", number)
                : Said(exclaimed);
        }
        if (label is { } heading)
        {
            return noun is { } title
                ? addressee is null ? Said(new Heading(heading, title))
                    : throw new ClauseFormatException("A heading is said to no one by name, so it takes no addressee:.", number)
                : throw new ClauseFormatException("A heading's label: needs its title as noun:, as in label:item  noun:(key rusty).", number);
        }
        if (noun is { } standing)
        {
            return Said(new Standalone(standing));
        }
        if (oblique is { } placed)
        {
            return Said(placed);
        }
        //a line with none of the others calls someone, which only hearer: alone doesn't
        return hearer?.Value is Particular { Addressee: { } called, Standing: var how }
            ? new Call(called, how)
            : throw new ClauseFormatException($"{Says}: hearer: alone says nothing.", number);
    }

    //an interjection is its meaning, a word with no glosses, as in interjection:hello, but for yes
    //and no, which answer
    private static Interjection ParseInterjection(SyntaxValue value, int number) => value.Value switch
    {
        SyntaxWord { Text: var text } when Answers.ContainsKey(text.ToLowerInvariant()) =>
            throw new ClauseFormatException($"{text} answers, so it's answer:{text.ToLowerInvariant()}, not interjection:{text}.", number),
        SyntaxWord { Text: var text } when !text.Contains('.') && text != "_" => new Interjection(TokenParser.CheckWord(text.ToLowerInvariant(), number)),
        _ => throw new ClauseFormatException($"An interjection is a word with no glosses, as in interjection:hello, not '{value.Text}'.", number),
    };

    private static readonly Dictionary<string, Polarity> Answers = new()
    {
        ["yes"] = Polarity.Affirmative,
        ["no"] = Polarity.Negative,
    };

    //an answer is yes or no
    private static Answer ParseAnswer(SyntaxValue value, int number) =>
        value.Value is SyntaxWord { Text: var text } && Answers.TryGetValue(text, out var polarity)
            ? new Answer(polarity)
            : throw new ClauseFormatException($"An answer is answer:yes or answer:no, not answer:{value.Text}.", number);

    //what a fragment says, which asks nothing yet and has no gap
    private static Argument Alone(Argument argument, int number) => argument switch
    {
        QuestionWord => throw new ClauseFormatException("A fragment can't ask anything yet, as 'where?' does.", number),
        _ when Binding.Bound(argument).Cast<Argument?>().FirstOrDefault() is { } bound => throw new ClauseFormatException($"{Binding.Written(bound)} stands in a clause's role, so a fragment can't have one.", number),
        _ when Gaps(argument) > 0 => throw new ClauseFormatException("_ marks the role a relative clause's noun fills in it, so it goes only inside relative:[...].", number),
        NounPhrase or Pronoun or DemonstrativePronoun or Argument.Partitive or Coordination or DemonstrativePlace or Complement or Quotation or Gap
            or RelativeWord or Shared or Impersonal or Promoted or Itself or EachOther or ReflexivePronoun or Unspecified => argument,
    };

    //who a clause is said to: a noun phrase, bare, since vocatives take no article
    private static NounPhrase ToAddressee(Argument argument, int number) => argument.Value switch
    {
        NounPhrase { Head.Value: Noun { Determination.Value: Determination.Definite { Distance: { } demonstrative } } noun } =>
            throw new ClauseFormatException($"An addressee takes no demonstrative yet: write addressee:{noun.Meaning}, not {demonstrative.Gloss}.", number),
        //a possessor makes its noun definite, and takes no article for it
        NounPhrase { Head.Value: Noun { Determination.Value: Determination.Definite or Determination.Indefinite } noun } when noun.Possessor is null || noun.Determination.Value is Determination.Indefinite =>
            throw new ClauseFormatException($"An addressee takes no article: write addressee:{noun.Meaning}, not {(noun.Determination.Value is Determination.Indefinite ? Definiteness.Indefinite : Definiteness.Definite).Gloss}.", number),
        NounPhrase phrase => phrase,
        _ => throw new ClauseFormatException("An addressee is a noun or a name, as in addressee:Marta. A clause said to 'you' needs none.", number),
    };
}
