namespace LanguageGenerator;

//the obliques keep the role they were written with, which is how be finds its location:. The
//hearer is as hearer: writes it, before any addressee: makes them someone called
internal record ClauseRoles(Dictionary<string, Argument> Arguments, List<(string Role, Oblique Oblique)> Obliques, Attribute? Attribute, List<Adverbial> Adverbs, Standard? Standard, Hearer? Hearer)
{
    public Argument? Object => Arguments.TryGetValue("object", out var argument) ? argument : (Argument?)null;
    public ValueList<Oblique> AllObliques => [.. Obliques.Select(o => o.Oblique)];

    //whether be compares its subject, with a comparative adjective: alone, as tall.CMPR is, or joined to others
    public bool Compared => ComparedAlone || Attribute is { Value: AdjectiveCoordination together } && together.Adjectives.Any(a => a.Grade is { Value: Comparative });

    //whether it's one adjective alone, which a standard: can go with
    public bool ComparedAlone => Attribute is { Value: Adjective { Grade.Value: Comparative } };

    //the indexes of the manners that are comparative, as manner:slow.CMPR is
    public List<int> ComparedManners => [.. Adverbs.Select((a, i) => (a, i)).Where(m => m.a.Value is Manner { Adjective.Grade.Value: Comparative }).Select(m => m.i)];
}
