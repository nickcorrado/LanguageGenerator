using LanguageGenerator;

namespace LanguageGenerator.Cli;

/// <summary>
/// What the program prints about a language: its features, its paradigms, and a few sentences in
/// it.
/// </summary>
public static class LanguageDescription
{
    //phonetic adds how each example sentence is said beneath it
    public static void Write(Language lang, TextWriter output, bool phonetic)
    {
        //a copy that knows the examples' nouns and verbs, which leaves the language given as it was
        lang = lang.Classified(ExampleNouns, ExampleVerbs);
        WriteFeatures(lang, output);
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
    //how many of its groups of meanings said with one word the description shows
    private const int SharedShown = 12;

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

    private static void WriteFeatures(Language lang, TextWriter output)
    {
        output.WriteLine($"{lang.Name}, 'the people' ({lang.Endonym.Gloss})");
        var phonology = lang.Phonology;
        output.WriteLine(phonology.SyllableRule);
        output.WriteLine($"Sound changes: {(phonology.SoundChanges.Count + phonology.SyllableChanges.Count == 0 ? "none" : string.Join(", ", phonology.SoundChanges.Concat(phonology.SyllableChanges)))}");
        //the allophones its vocabulary's roots are said with, under each phoneme they're said for, in the inventory's order
        List<Phoneme> inventory = [.. phonology.Vowels, .. phonology.Consonants];
        var allophones = lang.Lexicon.Words.SelectMany(l => phonology.Realize(new Word([l.Root])).Segments).Where(s => s.Phoneme != s.Realizes)
            .GroupBy(s => s.Realizes).OrderBy(g => inventory.IndexOf(g.Key))
            .Select(g => $"/{g.Key.IpaSymbol}/ [{string.Join(" ", g.Select(s => s.Phoneme.IpaSymbol).Distinct())}]").ToList();
        if (allophones.Count > 0)
        {
            output.WriteLine($"Allophones: {string.Join(", ", allophones)}");
        }
        var sandhi = phonology.Sandhi;
        List<string> acrossWords = [.. sandhi.AcrossWords.Select(c => c.ToString()!), .. sandhi.FinalConsonantLoss ? ["final consonant loss, said again before a vowel (liaison)"] : Array.Empty<string>()];
        output.WriteLine($"Across words: {(acrossWords.Count == 0 ? "none" : string.Join(", ", acrossWords))}");
        var cliticStress = sandhi.CliticStress switch
        {
            CliticStress.Group => "stressed with their host as one word",
            CliticStress.Host => "keep their host's stress",
            _ => throw new ArgumentOutOfRangeException(nameof(lang), sandhi.CliticStress, null),
        };
        output.WriteLine($"Clitics: {cliticStress}");
        var repair = phonology.ClusterRepair == ClusterRepair.Epenthesis ? $"epenthesis of {phonology.EpentheticVowel.IpaSymbol}" : "deletion";
        output.WriteLine($"Illegal clusters: {repair}");
        output.WriteLine($"Stress: {phonology.Stress.Description}");
        if (phonology.SyllableContact != SyllableContact.Any)
        {
            output.WriteLine($"Syllable contact: {phonology.SyllableContact.Description}");
        }
        var orthography = lang.Orthography;
        var unusual = orthography.Spellings.Where(s => s.Value != s.Key.IpaSymbol).Select(s => $"{s.Key.IpaSymbol} = {s.Value}");
        var stressMark = orthography.Stress switch
        {
            StressSpelling.Unmarked => "",
            StressSpelling.Acute or StressSpelling.Grave => $", {orthography.Stress} where the stress breaks its rule",
            _ => throw new ArgumentOutOfRangeException(nameof(orthography.Stress), orthography.Stress, null),
        };
        output.WriteLine($"Spelling: {orthography.Style?.ToString() ?? "IPA"}{stressMark}");
        output.WriteLine($"  {string.Join(", ", unusual)}");
        //its vocabulary's citation forms, spelled and then in IPA by syllable, with the stress marked
        foreach (var lexeme in lang.Lexicon.Words)
        {
            var form = phonology.Realize(new Word([lexeme.Root]));
            var nounGender = lexeme.PartOfSpeech == PartOfSpeech.Noun && lang.GenderOf(lexeme.Root.Meaning) is { } g ? $", {g.Gloss}" : "";
            output.WriteLine($"{lexeme.Root.Meaning} ({lexeme.PartOfSpeech}{nounGender}{ClassNote(lang, lexeme)}): {form.Spell(orthography)} [{form.Transcribed()}]{Kept(lexeme, orthography, "; ")}");
        }
        //the commonest meanings it says with one word, each group the commonest first, and how many groups there are in all
        int Rank(Concept c) => WordFrequencies.English.RankOf(c.RootGloss, c.PartOfSpeech);
        var groups = lang.WordCoiner.Colexification.Groups.Select(g => g.OrderBy(Rank).ThenBy(c => c.Name, StringComparer.Ordinal).ToList()).OrderBy(g => Rank(g[0])).ToList();
        output.WriteLine($"One word for {groups.Count} groups of meanings, the commonest: {string.Join("; ", groups.Take(SharedShown).Select(g => string.Join(", ", g.Select(c => c.Name))))}");

        var order = lang.WordOrder;
        output.WriteLine($"{lang.MorphologicalType} ({lang.MorphologicalProfile})");
        output.WriteLine(order.ConstituentWordOrder);
        output.WriteLine($"{order.HeadDirectionality}, {order.VerbPhraseDirectionality}, {order.NounPhraseDirectionality}, {order.AdjectivePhraseDirectionality}, {order.AdpositionalPhraseDirectionality}");
        //each form with what it agrees in, as in "ta (M), la (F)"
        string Forms(Article article, string prefix, string suffix) => string.Join(", ", article.Forms.Select(f =>
        {
            var agreement = string.Join(".", new Grammeme?[] { f.Key.Gender, f.Key.Number }.OfType<Grammeme>().Select(g => g.Gloss));
            return $"{prefix}{f.Value.Spell(lang.Orthography)}{suffix}{(agreement.Length > 0 ? $" ({agreement})" : "")}";
        }));
        string DescribeArticle(Article? article, string name) => article switch
        {
            null => $"no {name} article",
            _ when article.Forms.Values.Any(f => f.Value is Root) => $"'one' as the {name} article",
            { Position: ExponentPosition.Prefix } => $"{name} prefix {Forms(article, "", "-")}",
            { Position: ExponentPosition.Suffix } => $"{name} suffix {Forms(article, "-", "")}",
            { Position: ExponentPosition.PrecedingParticle } => $"{name} article {Forms(article, "", "")} before the noun",
            { Position: ExponentPosition.FollowingParticle } => $"{name} article {Forms(article, "", "")} after the noun",
            _ => throw new ArgumentOutOfRangeException(nameof(article), article.Position, null),
        };
        var articles = lang.Articles;
        var definite = articles.Definite switch
        {
            { Value: DefiniteArticle.Demonstrative demonstrative } => $"the demonstrative as the definite article, {DescribeArticle(demonstrative.Article, "definite")}",
            { Value: DefiniteArticle.Own { Article: var forms } } => DescribeArticle(forms, "definite"),
            null => DescribeArticle(null, "definite"),
        };
        output.WriteLine($"Articles: {definite}; {DescribeArticle(articles.Indefinite, "indefinite")}{(articles.WithDemonstrative ? "; the definite article stays beside a demonstrative" : "")}");

        var demonstratives = lang.Demonstratives;
        string Stem(Lexeme lexeme) => phonology.Realize(new Word([lexeme.Root])).Spell(orthography);
        var adnominal = string.Join(", ", demonstratives.Forms.Select(f =>
        {
            var spelled = f.Value.Spell(orthography);
            var form = Placed(demonstratives.Position, spelled);
            return $"{form} ({string.Join(".", new Grammeme?[] { f.Key.Distance, f.Key.Gender, f.Key.Number }.OfType<Grammeme>().Select(g => g.Gloss))})";
        }));
        var where = demonstratives.Position switch
        {
            ExponentPosition.PrecedingParticle => "before the noun",
            ExponentPosition.FollowingParticle => "after the noun",
            ExponentPosition.Prefix or ExponentPosition.Suffix => "on the noun",
            _ => throw new InvalidOperationException(),
        };
        var standing = demonstratives.Pronouns.Value is PronominalDemonstratives.Own
            ? $"stems of their own standing alone ({string.Join(", ", demonstratives.Distances.Select(d => $"{d.Gloss} {Stem(demonstratives.Pronoun(d))}"))})"
            : "the same standing alone";
        var places = demonstratives.Places.Value is PlaceDemonstratives.Shared ? "made from the demonstratives"
            : $"words of their own ({string.Join(", ", demonstratives.Distances.Select(d => $"{demonstratives.Place(d).Root.Meaning} {Stem(demonstratives.Place(d))}"))})";
        output.WriteLine($"Demonstratives: {demonstratives.Contrast}, {adnominal}, {where}; {standing}; 'here' and 'there' {places}");

        var indefinites = lang.Indefinites;
        string Kind(Ontology kind) => indefinites.SourceOf(kind) switch
        {
            IndefiniteSource.Interrogative => "question words",
            IndefiniteSource.GenericNoun => $"'{Indefinites.NounFor(kind)}'",
            IndefiniteSource.Special => "words of their own",
        };
        var made = indefinites.Persons.Value?.GetType() == indefinites.Things.Value?.GetType() ? $"made from {Kind(Ontology.Person)}"
            : $"'someone' made from {Kind(Ontology.Person)} and 'something' from {Kind(Ontology.Thing)}";
        var indefiniteMarking = "";
        if ((indefinites.Persons.Value as IndefiniteSource.Interrogative ?? indefinites.Things.Value as IndefiniteSource.Interrogative) is { } interrogative)
        {
            var markers = string.Join(", ", interrogative.Markers.Select(m =>
            {
                var spelled = m.Value.Marker.Spell(orthography);
                var form = Placed(m.Value.Position, spelled);
                return $"{form} ({m.Key.ToString().ToLowerInvariant()})";
            }));
            var markerWhere = interrogative.Markers.Values.First().Position switch
            {
                ExponentPosition.PrecedingParticle => " before them",
                ExponentPosition.FollowingParticle => " after them",
                ExponentPosition.Prefix or ExponentPosition.Suffix => "",
                _ => throw new InvalidOperationException(),
            };
            indefiniteMarking = $", marked {markers}{markerWhere}";
        }
        var negated = indefinites.Negation switch
        {
            NegativeIndefiniteNegation.Always => "'nobody' takes the verb's negation too",
            NegativeIndefiniteNegation.Never => "'nobody' leaves the verb unnegated",
            NegativeIndefiniteNegation.AfterVerb => "'nobody' takes the verb's negation too only where it follows the verb",
            _ => throw new InvalidOperationException(),
        };
        var quantifiers = string.Join(", ", indefinites.Quantifiers.Select(q => $"{q.Key.ToString().ToLowerInvariant()} {Stem(q.Value)}"));
        output.WriteLine($"Indefinites: {made}{indefiniteMarking}; {negated}; quantifiers {quantifiers}, {(indefinites.QuantifiersBeforeNoun ? "before" : "after")} the noun");

        output.WriteLine(lang.MorphosyntacticAlignment);
        output.WriteLine($"Cases: {string.Join(", ", lang.Cases.Select(c => c.Gloss))}");
        foreach (var (role, marker) in lang.RoleMarkers)
        {
            var spelled = marker.Adposition is { } a ? $" ({phonology.Realize(new Word([a.Lexeme.Root])).Spell(orthography)})" : "";
            output.WriteLine($"{role}: {marker}{spelled}");
        }
        output.WriteLine($"Obliques: {lang.WordOrder.ObliquePosition}");
        //each region of the configuration map with its marker, or none where it's said like 'at'
        foreach (var region in lang.Configurations.Regions)
        {
            var names = string.Join("/", region.Configurations);
            var described = lang.Configurations.Markers.TryGetValue(region.Head, out var marker)
                ? marker.Value is SpatialAdposition a ? $"{marker} ({phonology.Realize(new Word([a.Adposition.Lexeme.Root])).Spell(orthography)})"
                    : marker.Value is RelationalNoun n ? $"{marker} ({phonology.Realize(new Word([lang.WordCoiner.Noun(n.Meaning).Root])).Spell(orthography)})"
                    : marker.ToString()
                : "unmarked, like at";
            output.WriteLine($"{names}: {described}");
        }

        var pronouns = lang.Pronouns;
        var gender = pronouns.GenderedPronouns == PronounGender.None ? "" : $", gender ({string.Join("/", pronouns.Genders.Select(g => g.Gloss))}) in {pronouns.GenderedPronouns}";
        output.WriteLine($"Pronouns ({pronouns.FirstPersonPlural} 'we'{gender}{(pronouns.DropsSubjects ? ", subjects usually dropped" : "")}):");
        output.WriteLine("  " + string.Join(", ", pronouns.Forms.Values.Distinct().Select(p =>
            $"{p.Root.Meaning} {phonology.Realize(new Word([p.Root])).Spell(orthography)}")));
        var politeness = lang.Politeness;
        string Pronoun(Lexeme form) => $"{form.Root.Meaning} {phonology.Realize(new Word([form.Root])).Spell(orthography)}";
        if (politeness.Pronouns.Value is not PoliteYous.One)
        {
            var rule = politeness.Pronouns.Value is PoliteYous.Two ? $"{politeness.Rule}, " : "";
            output.WriteLine($"Polite 'you' ({politeness.PronounDegrees} degrees, {rule}from {politeness.Source}, predicates agreeing by {(politeness.PredicatesByMeaning ? "meaning" : "form")}):");
            IEnumerable<Lexeme> yous = politeness.Pronouns switch
            {
                PoliteYous.Two two => [two.Polite.Singular, two.Polite.Plural],
                PoliteYous.Three three => [three.Polite.Singular, three.Polite.Plural, three.Honorific.Singular, three.Honorific.Plural],
                PoliteYous.One => [],
            };
            output.WriteLine("  " + string.Join(", ", yous.Select(Pronoun)));
        }
        if (politeness.Humbling.Pronoun.Value is HumbleIs.Humble humble)
        {
            output.WriteLine($"Humble 'I' ({politeness.Rule}, from {humble.Source}): {Pronoun(humble.Singular)}, {Pronoun(humble.Plural)}");
        }

        //spelled as they're written, not realized: an affix can be a lone consonant, which isn't a word
        string Spelled(ExponentPosition position, Morpheme marker) => marker.Form.Count == 0 ? "∅" : Placed(position, marker.Spell(orthography));
        string Negator(Negation negation) => $"{negation} ({string.Join(" ... ", negation.Markers.Select(m => Spelled(m.Position, m.Marker)))})";
        output.WriteLine($"Negation: {Negator(lang.Negation)}");
        var commands = lang.Commands;
        string SpelledExponent(Exponent exponent) => Spelled(exponent.Position, exponent.Marker);
        string Imperative(ImperativeMarker? marker) => marker is not { } own ? "second person present" : own switch
        {
            ImperativeMarker.BareStem => "∅",
            Exponent exponent => SpelledExponent(exponent),
        };
        output.WriteLine($"Imperative: SG {Imperative(commands.Imperatives.Singular)}, PL {Imperative(commands.Imperatives.Plural)}");
        output.WriteLine($"Prohibitive: {(commands.Imperatives.Forbid ? "the imperative" : "the second person present")} with {(commands.Prohibitive is { } prohibitive ? Negator(prohibitive) : "ordinary negation")}");
        output.WriteLine(commands.Hortatives switch
        {
            Hortatives.Markers markers => $"Hortatives like the imperative: 1 {SpelledExponent(markers.Hortative)}, 3 {SpelledExponent(markers.Jussive)}",
            Hortatives.Particles particle => $"Hortatives with a particle {(particle.Side == Side.Before ? "before" : "after")} the present: {Spelled(particle.Side == Side.Before ? ExponentPosition.PrecedingParticle : ExponentPosition.FollowingParticle, particle.Hortative)}",
        });
        string Register(RegisterMarker marker) => marker switch
        {
            Bound bound => Spelled(((Exponent)bound).Position, bound.Affix),
            RegisterParticle particle => $"{Spelled(particle.Side == Side.Before ? ExponentPosition.PrecedingParticle : ExponentPosition.FollowingParticle, particle.Particle)} {(particle.Side == Side.Before ? "first" : "last")}",
        };
        var registers = politeness.Verbs switch
        {
            PoliteVerbs.Plain => null,
            PoliteVerbs.Two two => $"plain, POL {Register(two.Polite)}",
            PoliteVerbs.Three three => $"plain, POL {Register(three.Polite)}, FORM {Register(three.Formal)}",
        };
        if (registers is not null)
        {
            output.WriteLine($"Registers ({politeness.VerbDegrees}{(politeness.Verbs.Value is PoliteVerbs.Two ? $", {politeness.Rule}" : "")}): {registers}");
        }
        var honoring = politeness.Honoring;
        string?[] honors =
        [
            honoring.Pronoun.Value is HonoredThirds.Honored third ? $"from {third.Source} {Pronoun(third.Singular)}, {Pronoun(third.Plural)}" : null,
            honoring.Verb switch
            {
                Bound bound => $"verb {Spelled(((Exponent)bound).Position, bound.Affix)}",
                SubjectHonorific.Plural => "verb plural",
                SubjectHonorific.None => null,
            },
            honoring.Noun switch
            {
                Bound bound => $"noun {Spelled(((Exponent)bound).Position, bound.Affix)}",
                NounHonorific.Title title => $"noun {Spelled(title.Side == Side.Before ? ExponentPosition.PrecedingParticle : ExponentPosition.FollowingParticle, title.Particle)} {(title.Side == Side.Before ? "before" : "after")}",
                NounHonorific.None => null,
            },
        ];
        if (honors.Any(h => h is not null))
        {
            output.WriteLine($"Honorifics for whoever's spoken of ({politeness.Rule}): {string.Join(", ", honors.OfType<string>())}");
        }
        string Verbs(IReadOnlyList<string> meanings, Respect respect) =>
            string.Join(", ", meanings.Select(m => $"{m} {phonology.Realize(new Word([lang.WordCoiner.Verb(m, respect).Root])).Spell(orthography)}"));
        if (honoring.Words.Count > 0)
        {
            output.WriteLine($"Honorific verbs ({politeness.Rule}): {Verbs(honoring.Words, Respect.Honorific)}");
        }
        var humbling = politeness.Humbling;
        if (humbling.Words.Count > 0 || humbling.Verb.Value is Bound)
        {
            string?[] humbles =
            [
                humbling.Words.Count > 0 ? Verbs(humbling.Words, Respect.Humble) : null,
                humbling.Verb switch
                {
                    Bound bound => $"verb {Spelled(((Exponent)bound).Position, bound.Affix)}",
                    TargetHonorific.None => null,
                },
            ];
            output.WriteLine($"Humble verbs ({politeness.Rule}, toward {(humbling.Reach == HumbleReach.TargetOrHearer ? "a target or the hearer" : "a target")}): {string.Join(", ", humbles.OfType<string>())}");
        }
        var predication = lang.Predication;
        var copula = phonology.Realize(new Word([predication.Copula.Root])).Spell(orthography);
        var genders = lang.Genders;
        if (genders.Genders != NounGenders.None)
        {
            var markerSpellings = genders.Markers is null ? "no markers to agree with"
                : string.Join(", ", genders.Values.Select(g => $"{g.Gloss} {(genders.Markers.Affixes[g].Form.Count == 0 ? "∅" : ((Morpheme)genders.Markers.Affixes[g]).Spell(orthography))}"));
            var by = genders.Assignment == GenderAssignment.Semantic ? "by meaning" : "by meaning and form";
            output.WriteLine($"Genders: {string.Join("/", genders.Values.Select(g => g.Gloss))}, {by} ({markerSpellings}){(genders.VerbsAgree ? "; verbs agree" : "")}");
        }
        var adjectivePlace = lang.WordOrder.NounPhraseDirectionality == HeadDirectionality.Initial ? "after" : "before";
        output.WriteLine(lang.AdjectiveAgreement switch
        {
            AdjectiveAgreement.Agreement => $"Adjectives go {adjectivePlace} the noun and agree with it",
            AdjectiveAgreement.Phrasal => $"Adjectives go {adjectivePlace} the noun, and the phrase is marked at its edges",
            AdjectiveAgreement.None => $"Adjectives go {adjectivePlace} the noun, uninflected",
            _ => throw new InvalidOperationException(),
        });
        output.WriteLine($"Copula: {copula}{Kept(predication.Copula, orthography, ", ")}{(predication.ZeroCopula ? ", dropped in the present" : "")}; adjectives {(predication.Adjectives == PredicativeAdjectives.Verbal ? "are verbs" : "take the copula")}");
        output.WriteLine(predication.LocationalCopula is { } locational
            ? $"Locational copula: {phonology.Realize(new Word([locational.Root])).Spell(orthography)}"
            : "Locations take the copula too");
        var existential = lang.Existential;
        var existentialVerb = existential.Verb switch
        {
            ExistentialVerb.Locational => "the copula that says where",
            ExistentialVerb.Have => $"'have', {SpelledWord(lang.WordCoiner.Verb(Language.HaveMeaning))}",
            ExistentialVerb.Own existentialWord => SpelledWord(existentialWord.Word),
        };
        var existentialSubject = existential.Verb.Pivot switch
        {
            ExistentialPivot.Subject => "what's there as its subject",
            ExistentialPivot.Demoted demoted => demoted.Subject switch
            {
                ExistentialSubject.Location => "the place first",
                ExistentialSubject.None => "nothing in the subject's place",
                ExistentialSubject.There => "'there' in the subject's place",
                ExistentialSubject.It => "'it' in the subject's place",
                _ => throw new InvalidOperationException(),
            },
        };
        output.WriteLine($"Existential: {existentialVerb}, with {existentialSubject}{(existential.PivotIsObject ? " and what's there as its object" : existential.Verb.Pivot.Agrees ? ", agreeing with what's there" : "")}"
            + (existential.Negative is { } negative ? $"; 'there isn't': {SpelledWord(negative)}" : ""));
        output.WriteLine("Possession: " + lang.PredicativePossession switch
        {
            PredicativePossession.At => "'at me is a book', as a place",
            PredicativePossession.To => "'to me is a book', as a recipient",
            PredicativePossession.Genitive => "'my book is'",
            PredicativePossession.Topic => "'I, a book is', with the owner as a topic",
            PredicativePossession.With => "'I am with a book'",
            PredicativePossession.Have => $"'have', {SpelledWord(lang.WordCoiner.Verb(Language.HaveMeaning))}",
            _ => throw new InvalidOperationException(),
        });
        var copulaLike = lang.CopulaLikeVerbs;
        var senses = copulaLike.Senses.Count == 0 ? "no sense has a verb of its own"
            : string.Join(", ", copulaLike.Senses.Select((verb, i) => $"'{verb.Root.Meaning}' {SpelledWord(verb)}"))
                + (copulaLike.Senses.Count == Enum.GetValues<Sense>().Length ? "" : copulaLike.Senses.Count > 1 ? ", the rest sharing the last" : ", the rest with 'seem'");
        output.WriteLine($"Copula-like verbs: 'become' {SpelledWord(copulaLike.Become)}"
            + (copulaLike.Inchoative is { } inchoative ? $", or {OnAdjective(inchoative)}" : "")
            + $"; 'remain' {SpelledWord(copulaLike.Remain)}; 'seem' {SpelledWord(copulaLike.Seem)}; {senses}");
        var experiencers = lang.Experiencers;
        var experiencerMarking = experiencers.Marking switch
        {
            ExperiencerMarking.Recipient => "as a recipient",
            ExperiencerMarking.Location => "as a place",
            ExperiencerMarking.Possessor => "as a possessor",
            ExperiencerMarking.Object => "as an object",
            _ => throw new InvalidOperationException(),
        };
        List<string> inverted = [.. ExampleVerbs.Keys.Where(verb => experiencers.Inverts(verb, ExampleVerbs[verb])).Select(verb => $"'{verb}'")];
        output.WriteLine($"Experiencers: marked {experiencerMarking} where they aren't the subject, as with 'seem'; " + experiencers.Inversion switch
        {
            Inversion.None => "the subject of every verb of feeling",
            Inversion.Some or Inversion.Many when inverted.Count == 0 => $"{experiencers.Inversion.ToString().ToLowerInvariant()} verbs of feeling say them so, though none of {string.Join(", ", ExampleVerbs.Keys.Select(v => $"'{v}'"))}",
            Inversion.Some or Inversion.Many => $"{experiencers.Inversion.ToString().ToLowerInvariant()} verbs of feeling say them so, as {(inverted.Count == 1 ? inverted[0] : string.Join(", ", inverted.SkipLast(1)) + " and " + inverted[^1])} {(inverted.Count == 1 ? "does" : "do")}",
            _ => throw new InvalidOperationException(),
        });
        output.WriteLine(lang.Passive switch
        {
            null => "No passive",
            { Exponent.Position: ExponentPosition.Prefix } p => $"Passive: prefix {p.Exponent.Marker.Spell(orthography)}-",
            { Exponent.Position: ExponentPosition.Suffix } p => $"Passive: suffix -{p.Exponent.Marker.Spell(orthography)}",
            { Exponent.Position: ExponentPosition.PrecedingParticle } p => $"Passive: {p.Exponent.Marker.Spell(orthography)} before the verb",
            { Exponent.Position: ExponentPosition.FollowingParticle } p => $"Passive: {p.Exponent.Marker.Spell(orthography)} after the verb",
            var p => throw new ArgumentOutOfRangeException(nameof(lang), p.Exponent.Position, null),
        });
        output.WriteLine("Compounds, as 'watchtower': " + lang.Compounds switch
        {
            Compounds.Words words => $"one word, the modifier {(words.ModifierFirst ? "before" : "after")} its head{(words.Linker is { } linker ? $", linked with {Spelled(ExponentPosition.Suffix, linker)}-" : "")}",
            Compounds.Phrases => "a phrase, the modifier said as a possessor",
            Compounds.OwnRoots => "a root of their own",
        });
        output.WriteLine("Agent nouns, as 'hunter': " + lang.AgentNouns switch
        {
            AgentNouns.Affix agent => $"{OnVerb(agent.Marker)} on the verb",
            AgentNouns.Compound => $"a compound with 'person', {SpelledWord(lang.WordCoiner.Noun(Language.PersonMeaning))}",
            AgentNouns.Own => "a root of their own",
        });
        var causatives = lang.Causatives;
        var make = $"'make' {SpelledWord(lang.WordCoiner.Verb(Language.MakeMeaning))}";
        output.WriteLine((causatives.Causative is { } causative ? $"Causatives: {OnVerb(causative)}, or {make} where indirect" : $"Causatives: {make}")
            + (causatives.Middle is { } middle ? $"; middle {OnVerb(middle)}" : "; no middle")
            + $"; {LeanOf(causatives.Lean)}, as " + string.Join(", ", ExampleVerbs.Where(v => v.Value.Spontaneity is not null)
                .Select(v => $"'{v.Key}' {FormName(causatives.FormOf(v.Key, v.Value).GetValueOrDefault())}")));
        var reflexives = lang.Reflexives;
        string Noun(string meaning) => $"'{meaning}' {SpelledWord(lang.WordCoiner.Noun(meaning))}";
        output.WriteLine("Reflexives: " + reflexives.Reflexive switch
        {
            Reflexive.Own => $"a word of their own, {Noun(Language.SelfMeaning)}",
            Reflexive.ThirdPerson => $"a word of their own in the third person, {Noun(Language.SelfMeaning)}, and the plain pronoun in the first and second",
            Reflexive.Possessed possessed => $"{Noun(possessed.Noun)} with the subject as its possessor",
            Reflexive.Adjunct adjunct => $"the subject's pronoun with {On(adjunct.Marker, "it")}",
            Reflexive.Plain => "the subject's own pronoun",
        } + (causatives.Middle is not null ? ", or the middle on an act on one's own body, as 'wash'" : "") + "; reciprocals " + reflexives.Reciprocal switch
        {
            Reciprocal.LikeReflexive => "the same",
            Reciprocal.Own => $"a word of their own, {Noun(Language.EachOtherMeaning)}",
            Reciprocal.Affix affix => OnVerb(affix.Marker),
        } + (lang.Antipassive is { } antipassive ? $"; an unsaid object an antipassive, {OnVerb(antipassive.Affix)}" : "; an unsaid object left out"));
        //an affix as Spelled spells it, or a word with the side of what it marks it goes on
        string On(Exponent exponent, string host) => exponent.Value is Bound
            ? Spelled(exponent.Position, exponent.Marker)
            : $"{exponent.Marker.Spell(orthography)} {(exponent.Side == Side.Before ? "before" : "after")} {host}";
        string OnVerb(Exponent exponent) => On(exponent, "the verb");
        string OnAdjective(Exponent exponent) => exponent.Value is Bound ? $"{On(exponent, "the adjective")} on the adjective" : On(exponent, "the adjective");
        string SpelledWord(Lexeme word) => phonology.Realize(new Word([word.Root])).Spell(orthography);
        var conjunctions = lang.Conjunctions;
        var nounAnd = conjunctions.NounAnd switch
        {
            NounAnd.Own and => SpelledWord(and.Word),
            NounAnd.With => "the word for 'with'",
            NounAnd.Juxtaposed => "nothing, side by side",
        };
        var clauseAnd = conjunctions.ClauseAnd is { } word ? SpelledWord(word) : "nothing, side by side";
        output.WriteLine($"Conjunctions: 'and' {nounAnd} between nouns and {clauseAnd} between clauses; 'or' {SpelledWord(conjunctions.Or)}; 'but' {SpelledWord(conjunctions.But)}");
        string AtClauseEdge(Exponent marker) => marker.Position switch
        {
            ExponentPosition.Prefix => $"{marker.Marker.Spell(orthography)}-",
            ExponentPosition.Suffix => $"-{marker.Marker.Spell(orthography)}",
            ExponentPosition.PrecedingParticle => $"{marker.Marker.Spell(orthography)} …",
            ExponentPosition.FollowingParticle => $"… {marker.Marker.Spell(orthography)}",
            _ => throw new ArgumentOutOfRangeException(nameof(marker), marker, null),
        };
        static string WhenBare(Role? markedAs) => markedAs is { } role ? $", marked like the {(role == Role.DirectObject ? "object" : role.ToString().ToLowerInvariant())} when bare" : "";
        static string Balanced(Balance balance) => balance switch
        {
            Balance.Balanced => "",
            Balance.Deranked deranked => $", bare verb{WhenBare(deranked.MarkedAs)}",
            Balance.Either either => $", bare verb if the subject is shared{WhenBare(either.MarkedAs)}",
        };
        var subordinators = string.Join(", ", lang.Subordination.Markers.Select(m =>
            $"{m.Key.ToString().ToLowerInvariant()} {AtClauseEdge(m.Value.Marker)} ({(m.Value.BeforeMain ? "first" : "after")}{Balanced(m.Value.Balance)})"));
        output.WriteLine($"Subordinate clauses: {subordinators}");
        var complementation = lang.Complementation;
        string Complements(ComplementKind kind)
        {
            var marking = complementation.MarkingOf(kind);
            return $"{(marking.Marker is { } complementizer ? AtClauseEdge(complementizer) : "unmarked")}{Balanced(marking.Balance)}";
        }
        var quotative = complementation.QuotativeMarker is { } quote ? AtClauseEdge(quote) : "unmarked";
        var want = complementation.Desiderative is not { } desiderative ? "'want' is a verb" : desiderative switch
        {
            Bound b => $"'want' is {OnVerb(b)} on the verb",
            Free f => $"'want' is {OnVerb(f)}",
        };
        output.WriteLine($"Complement clauses: 'that' {Complements(ComplementKind.Proposition)}; 'to' {Complements(ComplementKind.Event)}; quotations {quotative}; " +
            $"{(complementation.Last ? "last in the clause" : "where the object goes")}; {want}");
        var relativization = lang.Relativization;
        static string Strategy(RelativeStrategy strategy) => strategy switch
        {
            RelativeStrategy.Gap => "a gap",
            RelativeStrategy.Pronoun => "a relative pronoun",
            RelativeStrategy.Resumptive => "a resumptive pronoun",
            _ => throw new InvalidOperationException(),
        };
        var marked = relativization.Relativizer is not { } relativizer ? "unmarked" : relativizer switch
        {
            Bound affix => $"{Spelled(((Exponent)affix).Position, affix.Affix)} on a participle",
            Particle particle => $"marked by {((Morpheme)particle).Spell(orthography)} beside the noun",
        };
        var relativePronoun = relativization.Pronoun.Value is RelativePronoun.Own own ? SpelledWord(own.Word) : "the question words";
        output.WriteLine($"Relative clauses: {(relativization.BeforeNoun ? "before" : "after")} the noun, {marked}; subjects by {Strategy(relativization.Subject)}, " +
            $"objects by {Strategy(relativization.Object)}, obliques by {Strategy(relativization.Oblique)}; relative pronoun {relativePronoun}");
        output.WriteLine("Comparison: " + lang.Comparison switch
        {
            Comparison.Locational l => $"the standard is marked like a place, as the {l.Role.ToString().ToLowerInvariant()} is",
            Comparison.Particle p => $"the particle {phonology.Realize(new Word([p.Than.Root])).Spell(orthography)} {(p.BeforeStandard ? "before" : "after")} the standard",
            Comparison.Conjoined => "two clauses, 'X is big, Y is not big'",
            Comparison.Exceed e => $"the verb {SpelledWord(e.Verb)} 'exceed' with the standard as its object",
        });
        output.WriteLine($"Comparatives: {OnAdjective(lang.Degree.Marker)}, {(lang.Degree.WithStandard ? "with or without a standard" : "only without a standard")}");
        output.WriteLine("Similes: " + lang.Similative switch
        {
            Similative.Word w => $"the word {SpelledWord(w.Like)} {(w.BeforeStandard ? "before" : "after")} what something is like",
            Similative.Affix a => $"{On(a.Marker, "what something is like")} on what something is like",
        });
        output.WriteLine($"Very: {On(lang.Intensifier, "the adjective")}");
        output.WriteLine($"Manner adverbs: {(lang.Manner is { } manner ? OnAdjective(manner) : "the adjective itself")}");
        string Modal(Modality modality, ModalMarking marking) => marking switch
        {
            Bound b => OnVerb(b),
            Free f => OnVerb(f),
            ModalMarking.Verb v when modality is EpistemicModality => $"the verb {SpelledWord(v.Word)} said impersonally, with the clause as its complement",
            ModalMarking.Verb v => $"the verb {SpelledWord(v.Word)} {(v.BeforeVerb ? "before" : "after")} the bare verb",
        };
        output.WriteLine($"Modals: {string.Join(", ", lang.Modals.Markers.Select(m => $"{m.Key.Gloss} {Modal(m.Key, m.Value)}"))}");
        //only an aspect is marked by an auxiliary, so a phase has none to name
        string Marked(Aspectual? aspect, AspectMarking? marking, string without) => marking?.Value switch
        {
            null => without,
            Bound b => OnVerb(b),
            Free f => OnVerb(f),
            AspectMarking.Auxiliary x when aspect is { } auxiliaryOf => $"the verb {SpelledWord(lang.AuxiliaryVerb(x, auxiliaryOf))} {(x.BeforeVerb ? "before" : "after")} the bare verb",
            _ => throw new InvalidOperationException("A phase isn't marked by an auxiliary."),
        };
        output.WriteLine($"Perfect: {Marked(RelativeTense.Perfect, lang.Aspects.Perfect, "none, so it's said as a perfective past")}");
        output.WriteLine($"Progressive: {Marked(Viewpoint.Progressive, lang.Aspects.Progressive, "none, so it's said as an imperfective")}");
        output.WriteLine($"Habitual: {Marked(Recurrence.Habitual, lang.Aspects.Habitual, "none, so it's said as an imperfective")}");
        output.WriteLine($"Inceptive: {Marked(null, lang.Aspects.MarkingOf(Phase.Inceptive), "none, so it's said with a verb for 'begin'")}");
        output.WriteLine($"Cessative: {Marked(null, lang.Aspects.MarkingOf(Phase.Cessative), "none, so it's said with a verb for 'stop'")}");
        var questions = lang.Questions;
        var polar = questions.Polar switch
        {
            PolarQuestionMarking.ByParticle p => $"the particle {((Morpheme)p.Marker).Spell(orthography)} {p.Position switch
            {
                QuestionParticlePosition.Initial => "first",
                QuestionParticlePosition.Final => "last",
                QuestionParticlePosition.Second => "after the first word",
                _ => throw new InvalidOperationException(),
            }}",
            PolarQuestionMarking.ByAffix a => $"{OnVerb(a.Marker)} on the verb",
            PolarQuestionMarking.ByInversion => "the verb first",
            PolarQuestionMarking.ByIntonation => "intonation alone",
        };
        var asking = string.Join(", ", [.. questions.Words.Select(w => $"{w.Value.Root.Meaning} {SpelledWord(w.Value)}"), .. questions.Adverbs.Select(a => $"{a.Value.Root.Meaning} {SpelledWord(a.Value)}")]);
        output.WriteLine($"Questions: yes-no by {polar}; question words {(questions.FrontsQuestionWords ? "first" : "in place")}: {asking}");
        var numerals = lang.Numerals;
        string Say(int n) => string.Join(" ", numerals.Say(n).Select(w => phonology.Realize(new Word([w.Root])).Spell(orthography)));
        var counting = numerals.Base == NumeralBase.Restricted
            ? $"up to {numerals.Limit}, then 'many'"
            : $"{numerals.Base.ToString().ToLowerInvariant()}, {(numerals.LargestFirst ? "largest" : "units")} first";
        output.WriteLine($"Numerals ({counting}; {(numerals.BeforeNoun ? "before" : "after")} the noun{(numerals.NounStaysSingular ? ", which stays singular" : "")}):");
        output.WriteLine("  " + string.Join(", ", ((int[])[1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 12, 20, 37, 100]).Select(n => $"{n} {Say(n)}")));
        var ordinals = numerals.Ordinals;
        var marking = ordinals.Marker switch
        {
            { Position: ExponentPosition.Prefix } m => $"{m.Marker.Spell(orthography)}- before the numeral",
            { Position: ExponentPosition.Suffix } m => $"-{m.Marker.Spell(orthography)} after the numeral",
            { Position: ExponentPosition.PrecedingParticle } m => $"{m.Marker.Spell(orthography)} before the numeral",
            { Position: ExponentPosition.FollowingParticle } m => $"{m.Marker.Spell(orthography)} after the numeral",
            null => "the cardinal",
            _ => throw new InvalidOperationException(),
        };
        string SayOrdinal(int n) => string.Join(" ", numerals.SayOrdinal(n).Select(w => phonology.Realize(w).Spell(orthography)));
        var suppletive = ordinals.Second is not null ? "words for 'first' and 'second', then "
            : ordinals.First is not null ? "a word for 'first', then "
            : "";
        output.WriteLine($"Ordinals ({suppletive}{marking}):");
        output.WriteLine("  " + string.Join(", ", ((int[])[1, 2, 3, 4, 10, 37]).Select(n => $"{n}{OrdinalEnding(n)} {SayOrdinal(n)}")));
        var possession = lang.Possession;
        var possessedMarkers = possession.Agreement is not { } agreement ? ""
            : $" ({string.Join(", ", agreement.Affixes.Select(a => $"{Grammeme.JoinGlosses(a.Value.Grammemes)} {(agreement.Side == Side.Before ? $"{((Morpheme)a.Value).Spell(orthography)}-" : $"-{((Morpheme)a.Value).Spell(orthography)}")}"))})";
        output.WriteLine($"Possessors go {(possession.PossessorFirst ? "before" : "after")} the noun, " + (possession.MarksPossessor, possession.MarksPossessed) switch
        {
            (true, false) => $"marked {lang.RoleMarkers[Role.Possessor]}",
            (false, true) => $"and the noun agrees with them{possessedMarkers}",
            (true, true) => $"marked {lang.RoleMarkers[Role.Possessor]}, and the noun agrees with them{possessedMarkers}",
            (false, false) => "unmarked",
        });
    }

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

    //a spelled marker of a whole clause, with … for the clause it goes before or after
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

    private static string LeanOf(AlternationLean lean) => lean switch
    {
        AlternationLean.Causative => "pairs like 'turn' mostly mark the caused side",
        AlternationLean.Anticausative => "pairs like 'turn' mostly mark the uncaused side",
        AlternationLean.Labile => "pairs like 'turn' mostly mark neither side",
        AlternationLean.Mixed => "pairs like 'turn' mark no side much more than another",
        _ => throw new ArgumentOutOfRangeException(nameof(lean), lean, null),
    };

    private static string FormName(AlternationForm form) => form switch
    {
        AlternationForm.Causative => "causative",
        AlternationForm.Anticausative => "anticausative",
        AlternationForm.Equipollent => "marked both ways",
        AlternationForm.Labile => "labile",
        AlternationForm.Suppletive => "with a root of its own for each",
        _ => throw new ArgumentOutOfRangeException(nameof(form), form, null),
    };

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
