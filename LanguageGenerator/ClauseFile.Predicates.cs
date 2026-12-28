namespace LanguageGenerator;

//the predicate a verb and its roles make: a copula's, an existential's, a causing, a comparison or an ordinary verb's
public static partial class ClauseFile
{
    /*
      'Marta is taller than the men': be's comparative adjective, said of the subject more than of the
      standard, or with no standard, 'Marta is taller', more than of something already known
     */
    private static Being ToCompared(Being being, Standard? standard, VerbFeatures features, int number)
    {
        if (features.Negated)
        {
            throw new ClauseFormatException("A comparison can't be negated yet.", number);
        }
        return standard is { } than ? being with { Attribute = Compared((Adjective)being.Attribute.Value!, than) } : being;
    }

    //a comparative adjective compared with this standard, whose degree gap, if it's a clause, stands for the adjective
    private static Adjective Compared(Adjective adjective, Standard standard) => adjective.Grade is { Value: Comparative compared }
        ? adjective with { Grade = compared with { Standard = standard.Value is Propositional clause ? Gapped(clause, adjective.Meaning) : standard } }
        : throw new ArgumentException("Only a comparative adjective takes a standard.", nameof(adjective));

    //the word a standard's clause compares, written _, until the clause it's in gives it its own
    private static Adjective DegreeGapped => new("_", new DegreeGap());

    /*
      the verbs that say what their subject is, as be does, each with its copula: be, and Dixon's
      copula-like verbs, the change into it, its staying, and how it seems, to no sense or to one.
      Grow and get are written become, and stay remain
     */
    private static readonly Dictionary<string, Copula> CopularVerbs = new()
    {
        ["be"] = new Plain(),
        ["become"] = new Becoming(),
        ["remain"] = new Remaining(),
        ["seem"] = new Appearing(null, null),
        ["look"] = new Appearing(Sense.Sight, null),
        ["sound"] = new Appearing(Sense.Hearing, null),
        ["feel"] = new Appearing(Sense.Touch, null),
        ["smell"] = new Appearing(Sense.Smell, null),
        ["taste"] = new Appearing(Sense.Taste, null),
    };

    //the verbs a location can be what they say of their subject, as in 'you will remain in the circle'
    private static readonly string[] LocatingVerbs = ["be", "become", "remain"];

    //the roles that say what one of these verbs says its subject is
    private static List<string> AttributeRoles(string verb) => !CopularVerbs.ContainsKey(verb) ? []
        : ["noun", "adjective", .. LocatingVerbs.Contains(verb) ? ["location"] : Array.Empty<string>(), "like"];

    private static string Listed(List<string> roles) => string.Join(", ", roles.SkipLast(1).Select(r => $"{A(r)}:")) + $" or {A(roles[^1])}:";

    /*
      the copula a clause's verb says what its subject is with, if it says one: be always, and a
      copula-like verb where it says what its subject is, so look with an object, as in 'look at the
      map', or with nothing, as in 'you look down', is a verb like any other
     */
    private static Copula? CopulaOf(string verb, ClauseRoles roles)
    {
        if (!CopularVerbs.TryGetValue(verb, out var copula))
        {
            return null;
        }
        var said = AttributeRoles(verb);
        return verb == "be" || roles.Attribute.HasValue || roles.Obliques.Any(o => said.Contains(o.Role)) ? copula : (Copula?)null;
    }

    /*
      what a clause says of its subject: with be or a copula-like verb, what or where it is, or told,
      what or where to be; with exist, that it is, and where, if anywhere; with have, what it has. Only
      a verb that does something can be passive, since none of the others has a patient to make its
      subject, and a passive's subject is its patient, so it has no object
     */
    private static Predicate ToPredicate(string verb, Copula? copula, VerbFeatures features, ClauseRoles roles, int number)
    {
        if (copula is { } said)
        {
            return features.Passive
                ? throw Unpassivable(verb, copula, number)
                : new Being(CopularAttribute(verb, roles, number),
                    said.Value is Appearing appearing && roles.Arguments.TryGetValue("experiencer", out var to) ? appearing with { Experiencer = to } : said);
        }
        if (verb == "exist")
        {
            return features switch
            {
                { Imperative: true } => throw new ClauseFormatException("A command can't say that something is yet, as in 'let there be light'.", number),
                { Passive: true } => throw Unpassivable(verb, copula, number),
                _ => new Existing(ExistentialLocation(roles, number)),
            };
        }
        if (verb == "have")
        {
            return features switch
            {
                { Imperative: true } => throw new ClauseFormatException("A command can't say what someone has yet, as in 'have some bread'.", number),
                { Passive: true } => throw Unpassivable(verb, copula, number),
                _ => new Having(Possessed(roles, number)),
            };
        }
        RejectAttribute(verb, roles, number);
        if (!features.Passive)
        {
            return new Doing(verb, roles.Object);
        }
        if (roles.Object.HasValue)
        {
            throw new ClauseFormatException($"A passive has no object: what's done to is its subject, as in {verb}.PASS subject:light.", number);
        }
        return new Done(new Doing(verb, (Argument)new Promoted()), Agent(roles));
    }

    //a verb that does nothing has no patient a passive could make its subject
    private static ClauseFormatException Unpassivable(string verb, Copula? copula, int number) =>
        new($"{verb} can't be passive{(copula is { Value: not Plain } ? " where it says what its subject is" : "")}.", number);

    private static Argument? Agent(ClauseRoles roles) => roles.Arguments.TryGetValue("agent", out var by) ? by : (Argument?)null;

    /*
      a causative's predicate: causing what its verb says, with its causee as that event's subject,
      and everything else the clause writes but its subject in it, as eat.CAUS  subject:3SG.M
      causee:dog.PL.DEF  object:fish.DEF is causing the dogs to eat the fish. Its obliques and
      adverbs are the causing's, as the clause says them once. A passive one promotes what it
      doesn't write, its object where it writes its causee, as 'the fish was fed to the dogs', and
      otherwise its causee, as 'the dogs were fed' and 'the wolf was killed'
     */
    private static Predicate ToCausing(string verb, Copula? copula, VerbFeatures features, ClauseRoles roles, Causation causation, int number)
    {
        var causee = roles.Arguments.TryGetValue("causee", out var caused) ? caused : (Argument?)null;
        var plain = features with { Passive = false, Causative = null, Imperative = false };
        if (!features.Passive)
        {
            var subject = causee ?? throw new ClauseFormatException($"A causative says who or what it causes to {verb} as its causee:, as in {verb}.CAUS  subject:3SG.M  causee:dog.PL.DEF.", number);
            return new Causing(new Event(ToPredicate(verb, copula, plain, roles, number), subject, [], []), causation);
        }
        //only causing a verb that does something can be passive, as only that verb can be
        var active = ToPredicate(verb, copula, plain, roles, number);
        if (active is not Doing)
        {
            throw Unpassivable(verb, copula, number);
        }
        if (causee is { } written)
        {
            if (roles.Object.HasValue)
            {
                throw new ClauseFormatException($"A passive causative's subject is what it promotes, its causee or its object, so it writes the other: {verb}.CAUS.PASS  subject:fish.DEF  causee:dog.PL.DEF for 'the fish was fed to the dogs', or {verb}.CAUS.PASS  subject:dog.PL.DEF  object:fish.DEF for 'the dogs were fed the fish'.", number);
            }
            return new Done(new Causing(new Event(new Doing(verb, (Argument)new Promoted()), written, [], []), causation), Agent(roles));
        }
        return new Done(new Causing(new Event(active, (Argument)new Promoted(), [], []), causation), Agent(roles));
    }

    //the only obliques be, exist and have take besides what they say of their subject: when, and for how long
    private static readonly string[] TemporalRoles = ["time", "duration"];

    /*
      the obliques the event keeps: all of them for a verb that does something, and for the others
      only when and for how long, since where something is or what it's like is the predicate itself.
      A causative keeps what the verb it causes would
     */
    private static ValueList<Oblique> EventObliques(Predicate predicate, ClauseRoles roles) => predicate switch
    {
        Doing or Done => roles.AllObliques,
        Being or Existing or Having => [.. roles.Obliques.Where(o => TemporalRoles.Contains(o.Role)).Select(o => o.Oblique)],
        Causing causing => EventObliques(causing.Caused.Predicate, roles),
    };

    //what be or a copula-like verb says its subject is, where it is, or what it's like
    private static Attribute CopularAttribute(string verb, ClauseRoles roles, int number)
    {
        var said = AttributeRoles(verb);
        if (roles.Arguments.ContainsKey("object"))
        {
            throw new ClauseFormatException($"{verb} has no object where it says what its subject is. Say that with {Listed(said)}, as in noun:fool.", number);
        }
        //where its subject is, as in location:house, or what it's like, as in like:water
        var attribute = roles.Attribute;
        if (roles.Obliques.Find(o => said.Contains(o.Role)) is { Oblique: { } oblique })
        {
            attribute = oblique;
        }
        if (roles.Obliques.Find(o => !said.Contains(o.Role) && !TemporalRoles.Contains(o.Role)) is { Role: { } other })
        {
            throw new ClauseFormatException($"{verb} can't take {A(other)} yet where it says what its subject is, only {Listed(said)} saying it, and time: or duration:.", number);
        }
        if (!attribute.HasValue)
        {
            throw new ClauseFormatException($"{verb} needs {Listed(said)} saying what its subject is, as in noun:fool, adjective:big or like:water.", number);
        }
        return attribute.GetValueOrDefault();
    }

    //where exist says its subject is, if anywhere, as in location.in:watchtower
    private static Oblique? ExistentialLocation(ClauseRoles roles, int number)
    {
        if (roles.Arguments.ContainsKey("object") || roles.Attribute.HasValue)
        {
            throw new ClauseFormatException("exist says that its subject is, and where: what's there is its subject, as in exist  subject:map.NDF  location.in:watchtower.DEF for 'there is a map in the watchtower'.", number);
        }
        if (roles.Obliques.Find(o => o.Role != "location" && !TemporalRoles.Contains(o.Role)) is { Role: { } other })
        {
            throw new ClauseFormatException($"exist can't take {A(other)} yet, only a location: saying where its subject is, and time: or duration:.", number);
        }
        return roles.Obliques.Find(o => o.Role == "location") is { Oblique: { } location } ? location : null;
    }

    //what have says its subject has, which is its object
    private static Argument Possessed(ClauseRoles roles, int number)
    {
        RejectAttribute("have", roles, number);
        if (roles.Object is not { } possessed || possessed.Value is Complement or Quotation or Unspecified)
        {
            throw new ClauseFormatException("have says what its subject has, as its object:, as in have  subject:1SG  object:boat.NDF for 'I have a boat'.", number);
        }
        if (roles.Obliques.Find(o => !TemporalRoles.Contains(o.Role)) is { Role: { } other })
        {
            throw new ClauseFormatException($"have can't take {A(other)} yet, only time: or duration:, since a language may say what's had as being somewhere.", number);
        }
        return possessed;
    }

    private static void RejectAttribute(string verb, ClauseRoles roles, int number)
    {
        if (roles.Attribute.HasValue)
        {
            throw new ClauseFormatException($"Only be and the verbs like it, {string.Join(", ", CopularVerbs.Keys.Skip(1))}, take a noun: or adjective:. '{verb}' takes an object:.", number);
        }
    }

    //a role with its article, as in 'an instrument'
    private static string A(string role) => ("aeiou".Contains(role[0]) ? "an " : "a ") + role;
}
