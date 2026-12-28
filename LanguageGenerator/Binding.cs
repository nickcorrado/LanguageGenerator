namespace LanguageGenerator;

//REFL, RECP and UNSP, and whether each is somewhere its clause's subject can bind it
internal static class Binding
{
    //what stands in a role for the subject again, each of the subject's to the others, or an object that's there but not said
    public static readonly Dictionary<string, Argument> Placeholders = new()
    {
        ["REFL"] = new Itself(),
        ["RECP"] = new EachOther(),
        ["UNSP"] = new Unspecified(),
    };

    public static string Written(Argument placeholder) => Placeholders.First(p => p.Value.Equals(placeholder)).Key;

    //the reflexives, reciprocals and unsaid objects in an argument, outside the clauses inside it, which are read on their own
    public static IEnumerable<Argument> Bound(Argument argument) => argument switch
    {
        Itself or EachOther or Unspecified => [argument],
        NounPhrase { Head.Value: Noun noun } => [.. ClauseVocabulary.Given(noun.Possessor).SelectMany(Bound), .. noun.Adjectives.SelectMany(a => a.Arguments).SelectMany(Bound)],
        NounPhrase => [],
        Argument.Partitive p => Bound(p.Whole.Argument),
        Coordination c => c.Items.SelectMany(Bound),
        Pronoun or DemonstrativePronoun or QuestionWord or DemonstrativePlace or Complement or Quotation or Gap or RelativeWord or Shared or Impersonal or Promoted or ReflexivePronoun => [],
    };

    /*
      a reflexive or a reciprocal is bound to its clause's subject, so it's in any role but the
      subject, a passive's agent, appearing's experiencer, who's addressed or what be says, and only
      as the whole of its role or one of things joined there, since one in a noun phrase, as Russian
      svoj 'one's own' is, is a form of its own. Its subject is the causee for a causing's object,
      which is what's caused's, and a reciprocal's is more than one. An unsaid object is an object
     */
    public static void CheckBound(ClauseRoles roles, VerbFeatures features, int number)
    {
        IEnumerable<(string Role, Argument Argument)> filled =
        [
            .. roles.Arguments.Select(a => (a.Key, a.Value)),
            .. roles.Obliques.Select(o => (o.Role, o.Oblique.Argument)),
            .. roles.Attribute is { Value: NounPhrase said } ? [("noun", (Argument)said)] : Array.Empty<(string, Argument)>(),
            .. roles.Attribute is { Value: Oblique like } ? [("like", like.Argument)] : Array.Empty<(string, Argument)>(),
        ];
        foreach (var (role, argument) in filled)
        {
            foreach (var bound in Bound(argument))
            {
                var whole = argument.Equals(bound) || argument.Value is Coordination c && c.Items.Contains(bound);
                var oblique = roles.Obliques.Any(o => o.Role == role);
                if (bound.Value is Unspecified)
                {
                    if (role != "object" || !argument.Equals(bound))
                    {
                        throw new ClauseFormatException("UNSP is an object that's there but not said, as what's eaten is in 'the hunter is eating', so it's object:UNSP on its own: eat  subject:hunter.DEF  object:UNSP.", number);
                    }
                    continue;
                }
                if (role == "subject")
                {
                    throw new ClauseFormatException($"{Written(bound)} is {Meant(bound)}, so it can't be the subject. Write the subject as it is, as in see  subject:3PL  object:{Written(bound)}.", number);
                }
                if (!(role is "object" or "causee" || oblique))
                {
                    throw new ClauseFormatException($"{Written(bound)} can be an object:, a causee: or a role like recipient:, not {role}:.", number);
                }
                if (!whole)
                {
                    throw new ClauseFormatException($"{Written(bound)} can't be inside a noun phrase yet, as a possessor or what an adjective says: a possessor that's the subject is the subject's pronoun, as in possessor:3SG.M.", number);
                }
                var bindsTo = role == "object" && features.Causative is not null && roles.Arguments.TryGetValue("causee", out var causee) ? causee
                    : roles.Arguments.TryGetValue("subject", out var subject) ? subject : (Argument?)null;
                if (bound.Value is EachOther && bindsTo is { } antecedent && Single(antecedent))
                {
                    throw new ClauseFormatException("RECP is each of the subject's to the others, so the subject is more than one, as in see  subject:3PL  object:RECP.", number);
                }
            }
        }
    }

    private static string Meant(Argument placeholder) => placeholder.Value is EachOther ? "each of the subject's to the others" : "the subject again";

    //whether something is one, as a reciprocal's subject can't be. What says no number is taken as more than one
    private static bool Single(Argument argument) => argument switch
    {
        Pronoun pronoun => pronoun.Number == Number.Singular,
        NounPhrase { Head.Value: Noun noun } => noun.Number == Number.Singular,
        //each of the dogs is one, and so is one of them, but all of them or most aren't
        Argument.Partitive { Portion.Value: Portion.Every } => true,
        Argument.Partitive { Portion.Value: Cardinal cardinal } => cardinal.Number == Number.Singular,
        Argument.Partitive => false,
        NounPhrase { Head.Value: Name } => true,
        //'everyone' agrees as one but means many, and the rest say no number, or are joined
        DemonstrativePronoun demonstrative => demonstrative.Number == Number.Singular,
        NounPhrase or Coordination or QuestionWord or DemonstrativePlace or Complement or Quotation or Gap or RelativeWord or Shared or Impersonal or Promoted
            or Itself or EachOther or ReflexivePronoun or Unspecified => false,
    };
}
