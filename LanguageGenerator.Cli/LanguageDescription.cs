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
        lang.Lexicon.Classify(ExampleNouns);
        lang.Lexicon.ClassifyVerbs(ExampleVerbs);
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

    private static void WriteFeatures(Language lang, TextWriter output)
    {
        output.WriteLine($"{lang.Name}, 'the people' ({lang.Endonym.Gloss})");
        var phonology = lang.Phonology;
        output.WriteLine(phonology.SyllableRule);
        output.WriteLine($"Sound changes: {(phonology.SoundChanges.Count + phonology.SyllableChanges.Count == 0 ? "none" : string.Join(", ", phonology.SoundChanges.Concat(phonology.SyllableChanges)))}");
        //the allophones the roots are said with, under each phoneme they're said for, in the inventory's order
        List<Phoneme> inventory = [.. phonology.Vowels, .. phonology.Consonants];
        var allophones = lang.Lexicon.SelectMany(l => phonology.Realize(new Word([l.Root])).Segments).Where(s => s.Phoneme != s.Realizes)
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
        //citation forms, spelled and then in IPA by syllable, with the stress marked
        foreach (var lexeme in lang.Lexicon)
        {
            var form = phonology.Realize(new Word([lexeme.Root]));
            var nounGender = lexeme.PartOfSpeech == PartOfSpeech.Noun && lang.GenderOf(lexeme) is { } g ? $", {g.Gloss}" : "";
            output.WriteLine($"{lexeme.Root.Meaning} ({lexeme.PartOfSpeech}{nounGender}): {form.Spell(orthography)} [{form.Transcribed()}]");
        }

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
            _ => $"{name} article {Forms(article, "", "")} after the noun",
        };
        var articles = lang.Articles;
        var definite = articles.DefiniteFromDemonstrative ? $"the demonstrative as the definite article, {DescribeArticle(articles.Definite, "definite")}" : DescribeArticle(articles.Definite, "definite");
        output.WriteLine($"Articles: {definite}; {DescribeArticle(articles.Indefinite, "indefinite")}{(articles.WithDemonstrative ? "; the definite article stays beside a demonstrative" : "")}");

        var demonstratives = lang.Demonstratives;
        string Stem(Lexeme lexeme) => phonology.Realize(new Word([lexeme.Root])).Spell(orthography);
        var adnominal = string.Join(", ", demonstratives.Forms.Select(f =>
        {
            var spelled = f.Value.Spell(orthography);
            var form = demonstratives.Position switch { ExponentPosition.Prefix => $"{spelled}-", ExponentPosition.Suffix => $"-{spelled}", _ => spelled };
            return $"{form} ({string.Join(".", new Grammeme?[] { f.Key.Distance, f.Key.Gender, f.Key.Number }.OfType<Grammeme>().Select(g => g.Gloss))})";
        }));
        var where = demonstratives.Position switch
        {
            ExponentPosition.PrecedingParticle => "before the noun",
            ExponentPosition.FollowingParticle => "after the noun",
            _ => "on the noun",
        };
        var standing = demonstratives.Pronouns.Value is OwnStems
            ? $"stems of their own standing alone ({string.Join(", ", demonstratives.Distances.Select(d => $"{d.Gloss} {Stem(demonstratives.Pronoun(d))}"))})"
            : "the same standing alone";
        var places = demonstratives.Places.Value is SharedPlaces ? "made from the demonstratives"
            : $"words of their own ({string.Join(", ", demonstratives.Distances.Select(d => $"{demonstratives.Place(d).Root.Meaning} {Stem(demonstratives.Place(d))}"))})";
        output.WriteLine($"Demonstratives: {demonstratives.Contrast}, {adnominal}, {where}; {standing}; 'here' and 'there' {places}");

        var indefinites = lang.Indefinites;
        string Kind(Ontology kind) => indefinites.SourceOf(kind).Value switch
        {
            InterrogativeIndefinites => "question words",
            GenericNounIndefinites => $"'{Indefinites.NounFor(kind)}'",
            _ => "words of their own",
        };
        var made = indefinites.Persons.Value?.GetType() == indefinites.Things.Value?.GetType() ? $"made from {Kind(Ontology.Person)}"
            : $"'someone' made from {Kind(Ontology.Person)} and 'something' from {Kind(Ontology.Thing)}";
        var indefiniteMarking = "";
        if ((indefinites.Persons.Value as InterrogativeIndefinites ?? indefinites.Things.Value as InterrogativeIndefinites) is { } interrogative)
        {
            var markers = string.Join(", ", interrogative.Markers.Select(m =>
            {
                var spelled = m.Value.Marker.Spell(orthography);
                var form = m.Value.Position switch { ExponentPosition.Prefix => $"{spelled}-", ExponentPosition.Suffix => $"-{spelled}", _ => spelled };
                return $"{form} ({m.Key.ToString().ToLowerInvariant()})";
            }));
            var markerWhere = interrogative.Markers.Values.First().Position switch
            {
                ExponentPosition.PrecedingParticle => " before them",
                ExponentPosition.FollowingParticle => " after them",
                _ => "",
            };
            indefiniteMarking = $", marked {markers}{markerWhere}";
        }
        var negated = indefinites.Negation switch
        {
            NegativeIndefiniteNegation.Always => "'nobody' takes the verb's negation too",
            NegativeIndefiniteNegation.Never => "'nobody' leaves the verb unnegated",
            _ => "'nobody' takes the verb's negation too only where it follows the verb",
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
                    : marker.Value is RelationalNoun n ? $"{marker} ({phonology.Realize(new Word([lang.Lexicon.Noun(n.Meaning).Root])).Spell(orthography)})"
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
        if (politeness.Pronouns.Value is not OneYou)
        {
            var rule = politeness.Pronouns.Value is TwoYous ? $"{politeness.Rule}, " : "";
            output.WriteLine($"Polite 'you' ({politeness.PronounDegrees} degrees, {rule}from {politeness.Source}, predicates agreeing by {(politeness.PredicatesByMeaning ? "meaning" : "form")}):");
            IEnumerable<Lexeme> yous = politeness.Pronouns.Value switch
            {
                TwoYous two => [two.Polite.Singular, two.Polite.Plural],
                ThreeYous three => [three.Polite.Singular, three.Polite.Plural, three.Honorific.Singular, three.Honorific.Plural],
                OneYou => [],
            };
            output.WriteLine("  " + string.Join(", ", yous.Select(Pronoun)));
        }
        if (politeness.Humbling.Pronoun.Value is HumbleI humble)
        {
            output.WriteLine($"Humble 'I' ({politeness.Rule}, from {humble.Source}): {Pronoun(humble.Singular)}, {Pronoun(humble.Plural)}");
        }

        //spelled as they're written, not realized: an affix can be a lone consonant, which isn't a word
        string Spelled(ExponentPosition position, Morpheme marker) => marker.Form.Count == 0 ? "∅" : position switch
        {
            ExponentPosition.Prefix => $"{marker.Spell(orthography)}-",
            ExponentPosition.Suffix => $"-{marker.Spell(orthography)}",
            _ => marker.Spell(orthography),
        };
        string Negator(Negation negation) => $"{negation} ({string.Join(" ... ", negation.Markers.Select(m => Spelled(m.Position, m.Marker)))})";
        output.WriteLine($"Negation: {Negator(lang.Negation)}");
        var commands = lang.Commands;
        string Imperative(Morpheme? marker) => marker.HasValue ? Spelled(commands.Position, marker.GetValueOrDefault()) : "second person present";
        output.WriteLine($"Imperative: SG {Imperative(commands.Singular)}, PL {Imperative(commands.Plural)}");
        output.WriteLine($"Prohibitive: {(commands.ProhibitiveUsesImperative ? "the imperative" : "the second person present")} with {(commands.Prohibitive is { } prohibitive ? Negator(prohibitive) : "ordinary negation")}");
        output.WriteLine(commands.Hortatives switch
        {
            HortativeMarkers markers => $"Hortatives like the imperative: 1 {Spelled(commands.Position, markers.Hortative)}, 3 {Spelled(commands.Position, markers.Jussive)}",
            HortativeParticle particle => $"Hortatives with a particle {(particle.Side == Side.Before ? "before" : "after")} the present: {Spelled(particle.Side == Side.Before ? ExponentPosition.PrecedingParticle : ExponentPosition.FollowingParticle, particle.Hortative)}",
        });
        string Register(RegisterMarker marker) => marker switch
        {
            Bound bound => Spelled(((Exponent)bound).Position, bound.Affix),
            RegisterParticle particle => $"{Spelled(particle.Side == Side.Before ? ExponentPosition.PrecedingParticle : ExponentPosition.FollowingParticle, particle.Particle)} {(particle.Side == Side.Before ? "first" : "last")}",
        };
        var registers = politeness.Verbs switch
        {
            PlainVerbs => null,
            TwoRegisters two => $"plain, POL {Register(two.Polite)}",
            ThreeRegisters three => $"plain, POL {Register(three.Polite)}, FORM {Register(three.Formal)}",
        };
        if (registers is not null)
        {
            output.WriteLine($"Registers ({politeness.VerbDegrees}{(politeness.Verbs.Value is TwoRegisters ? $", {politeness.Rule}" : "")}): {registers}");
        }
        var honoring = politeness.Honoring;
        string?[] honors =
        [
            honoring.Pronoun.Value is HonoredThird third ? $"from {third.Source} {Pronoun(third.Singular)}, {Pronoun(third.Plural)}" : null,
            honoring.Verb.Value switch
            {
                Bound bound => $"verb {Spelled(((Exponent)bound).Position, bound.Affix)}",
                HonorificPlural => "verb plural",
                NoSubjectHonorific => null,
            },
            honoring.Noun.Value switch
            {
                Bound bound => $"noun {Spelled(((Exponent)bound).Position, bound.Affix)}",
                HonorificTitle title => $"noun {Spelled(title.Side == Side.Before ? ExponentPosition.PrecedingParticle : ExponentPosition.FollowingParticle, title.Particle)} {(title.Side == Side.Before ? "before" : "after")}",
                NoNounHonorific => null,
            },
        ];
        if (honors.Any(h => h is not null))
        {
            output.WriteLine($"Honorifics for whoever's spoken of ({politeness.Rule}): {string.Join(", ", honors.OfType<string>())}");
        }
        string Verbs(IReadOnlyList<string> meanings, Respect respect) =>
            string.Join(", ", meanings.Select(m => $"{m} {phonology.Realize(new Word([lang.Lexicon.Verb(m, respect).Root])).Spell(orthography)}"));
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
                humbling.Verb.Value switch
                {
                    Bound bound => $"verb {Spelled(((Exponent)bound).Position, bound.Affix)}",
                    NoTargetHonorific => null,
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
            _ => $"Adjectives go {adjectivePlace} the noun, uninflected",
        });
        output.WriteLine($"Copula: {copula}{(predication.ZeroCopula ? ", dropped in the present" : "")}; adjectives {(predication.Adjectives == PredicativeAdjectives.Verbal ? "are verbs" : "take the copula")}");
        output.WriteLine(predication.LocationalCopula is { } locational
            ? $"Locational copula: {phonology.Realize(new Word([locational.Root])).Spell(orthography)}"
            : "Locations take the copula too");
        var existential = lang.Existential;
        var existentialVerb = existential.Verb switch
        {
            LocationalExistential => "the copula that says where",
            HaveExistential => $"'have', {SpelledWord(lang.Lexicon.Verb(Language.HaveMeaning))}",
            OwnExistential existentialWord => SpelledWord(existentialWord.Word),
        };
        var existentialSubject = existential.Subject switch
        {
            ExistentialSubject.Pivot => "what's there as its subject",
            ExistentialSubject.Location => "the place first",
            ExistentialSubject.None => "nothing in the subject's place",
            ExistentialSubject.There => "'there' in the subject's place",
            ExistentialSubject.It => "'it' in the subject's place",
            _ => throw new InvalidOperationException(),
        };
        output.WriteLine($"Existential: {existentialVerb}, with {existentialSubject}{(existential.PivotIsObject ? " and what's there as its object" : existential.Agrees ? ", agreeing with what's there" : "")}"
            + (existential.Negative is { } negative ? $"; 'there isn't': {SpelledWord(negative)}" : ""));
        output.WriteLine("Possession: " + lang.PredicativePossession switch
        {
            PredicativePossession.At => "'at me is a book', as a place",
            PredicativePossession.To => "'to me is a book', as a recipient",
            PredicativePossession.Genitive => "'my book is'",
            PredicativePossession.Topic => "'I, a book is', with the owner as a topic",
            PredicativePossession.With => "'I am with a book'",
            PredicativePossession.Have => $"'have', {SpelledWord(lang.Lexicon.Verb(Language.HaveMeaning))}",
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
            _ when inverted.Count == 0 => $"{experiencers.Inversion.ToString().ToLowerInvariant()} verbs of feeling say them so, though none of {string.Join(", ", ExampleVerbs.Keys.Select(v => $"'{v}'"))}",
            _ => $"{experiencers.Inversion.ToString().ToLowerInvariant()} verbs of feeling say them so, as {(inverted.Count == 1 ? inverted[0] : string.Join(", ", inverted.SkipLast(1)) + " and " + inverted[^1])} {(inverted.Count == 1 ? "does" : "do")}",
        });
        output.WriteLine(lang.Passive switch
        {
            null => "No passive",
            { Exponent.Position: ExponentPosition.Prefix } p => $"Passive: prefix {p.Exponent.Marker.Spell(orthography)}-",
            { Exponent.Position: ExponentPosition.Suffix } p => $"Passive: suffix -{p.Exponent.Marker.Spell(orthography)}",
            { Exponent.Position: ExponentPosition.PrecedingParticle } p => $"Passive: {p.Exponent.Marker.Spell(orthography)} before the verb",
            var p => $"Passive: {p.Exponent.Marker.Spell(orthography)} after the verb",
        });
        var causatives = lang.Causatives;
        var make = $"'make' {SpelledWord(lang.Lexicon.Verb(Language.MakeMeaning))}";
        output.WriteLine((causatives.Causative is { } causative ? $"Causatives: {OnVerb(causative)}, or {make} where indirect" : $"Causatives: {make}")
            + (causatives.Middle is { } middle ? $"; middle {OnVerb(middle)}" : "; no middle")
            + $"; {LeanOf(causatives.Lean)}, as " + string.Join(", ", ExampleVerbs.Where(v => v.Value.Spontaneity is not null)
                .Select(v => $"'{v.Key}' {FormName(causatives.FormOf(v.Key, v.Value).GetValueOrDefault())}")));
        var reflexives = lang.Reflexives;
        string Noun(string meaning) => $"'{meaning}' {SpelledWord(lang.Lexicon.Noun(meaning))}";
        output.WriteLine("Reflexives: " + reflexives.Reflexive.Value switch
        {
            OwnReflexive => $"a word of their own, {Noun(Language.SelfMeaning)}",
            ThirdPersonReflexive => $"a word of their own in the third person, {Noun(Language.SelfMeaning)}, and the plain pronoun in the first and second",
            PossessedReflexive possessed => $"{Noun(possessed.Noun)} with the subject as its possessor",
            AdjunctReflexive adjunct => $"the subject's pronoun with {On(adjunct.Adjunct, "it")}",
            PlainReflexive => "the subject's own pronoun",
        } + (causatives.Middle is not null ? ", or the middle on an act on one's own body, as 'wash'" : "") + "; reciprocals " + reflexives.Reciprocal.Value switch
        {
            LikeReflexive => "the same",
            OwnReciprocal => $"a word of their own, {Noun(Language.EachOtherMeaning)}",
            AffixReciprocal affix => OnVerb(affix.Affix),
        } + (lang.Antipassive is { } antipassive ? $"; an unsaid object an antipassive, {OnVerb(antipassive.Affix)}" : "; an unsaid object left out"));
        //an affix as Spelled spells it, or a word with the side of what it marks it goes on
        string On(Exponent exponent, string host) => exponent.Value is Bound
            ? Spelled(exponent.Position, exponent.Marker)
            : $"{exponent.Marker.Spell(orthography)} {(exponent.Side == Side.Before ? "before" : "after")} {host}";
        string OnVerb(Exponent exponent) => On(exponent, "the verb");
        string OnAdjective(Exponent exponent) => exponent.Value is Bound ? $"{On(exponent, "the adjective")} on the adjective" : On(exponent, "the adjective");
        string SpelledWord(Lexeme word) => phonology.Realize(new Word([word.Root])).Spell(orthography);
        var conjunctions = lang.Conjunctions;
        var nounAnd = conjunctions.NounAnd.Value switch
        {
            AndWord and => SpelledWord(and.Word),
            AndWith => "the word for 'with'",
            _ => "nothing, side by side",
        };
        var clauseAnd = conjunctions.ClauseAnd is { } word ? SpelledWord(word) : "nothing, side by side";
        output.WriteLine($"Conjunctions: 'and' {nounAnd} between nouns and {clauseAnd} between clauses; 'or' {SpelledWord(conjunctions.Or)}; 'but' {SpelledWord(conjunctions.But)}");
        var subordinators = string.Join(", ", lang.Subordination.Markers.Select(m =>
        {
            var marker = m.Value.Marker.Spell(orthography);
            var form = m.Value.Position switch
            {
                ExponentPosition.Suffix => $"-{marker}",
                ExponentPosition.PrecedingParticle => $"{marker} …",
                _ => $"… {marker}",
            };
            var balance = m.Value.Balance switch { Balance.Deranked => ", bare verb", Balance.Either => ", bare verb if the subject is shared", _ => "" };
            var role = m.Value.MarkedAs is { } r && m.Value.Balance != Balance.Balanced ? $", marked like the {r.ToString().ToLowerInvariant()} when bare" : "";
            return $"{m.Key.ToString().ToLowerInvariant()} {form} ({(m.Value.BeforeMain ? "first" : "after")}{balance}{role})";
        }));
        output.WriteLine($"Subordinate clauses: {subordinators}");
        var complementation = lang.Complementation;
        string Complements(ComplementKind kind)
        {
            var marking = complementation.MarkingOf(kind);
            var form = marking.Marker is not { } complementizer ? "unmarked" : complementizer.Position switch
            {
                ExponentPosition.Suffix => $"-{complementizer.Marker.Spell(orthography)}",
                ExponentPosition.PrecedingParticle => $"{complementizer.Marker.Spell(orthography)} …",
                _ => $"… {complementizer.Marker.Spell(orthography)}",
            };
            var balance = marking.Balance switch { Balance.Deranked => ", bare verb", Balance.Either => ", bare verb if the subject is shared", _ => "" };
            var role = marking.MarkedAs is { } r && marking.Balance != Balance.Balanced ? $", marked like the {(r == Role.DirectObject ? "object" : r.ToString().ToLowerInvariant())} when bare" : "";
            return $"{form}{balance}{role}";
        }
        var quotative = complementation.QuotativeMarker is var (quote, at)
            ? at switch { ExponentPosition.Suffix => $"-{quote.Spell(orthography)}", ExponentPosition.PrecedingParticle => $"{quote.Spell(orthography)} …", _ => $"… {quote.Spell(orthography)}" }
            : "unmarked";
        var want = complementation.Desiderative?.Value switch
        {
            Bound b => $"'want' is {OnVerb(b)} on the verb",
            Free f => $"'want' is {OnVerb(f)}",
            _ => "'want' is a verb",
        };
        output.WriteLine($"Complement clauses: 'that' {Complements(ComplementKind.Proposition)}; 'to' {Complements(ComplementKind.Event)}; quotations {quotative}; " +
            $"{(complementation.Last ? "last in the clause" : "where the object goes")}; {want}");
        var relativization = lang.Relativization;
        static string Strategy(RelativeStrategy strategy) => strategy switch
        {
            RelativeStrategy.Gap => "a gap",
            RelativeStrategy.Pronoun => "a relative pronoun",
            _ => "a resumptive pronoun",
        };
        var marked = relativization.Relativizer?.Value switch
        {
            Bound affix => $"{Spelled(((Exponent)affix).Position, affix.Affix)} on a participle",
            Particle particle => $"marked by {((Morpheme)particle).Spell(orthography)} beside the noun",
            _ => "unmarked",
        };
        var relativePronoun = relativization.Pronoun.Value is OwnRelativePronoun own ? SpelledWord(own.Word) : "the question words";
        output.WriteLine($"Relative clauses: {(relativization.BeforeNoun ? "before" : "after")} the noun, {marked}; subjects by {Strategy(relativization.Subject)}, " +
            $"objects by {Strategy(relativization.Object)}, obliques by {Strategy(relativization.Oblique)}; relative pronoun {relativePronoun}");
        output.WriteLine("Comparison: " + lang.Comparison switch
        {
            LocationalComparison l => $"the standard is marked like a place, as the {l.Role.ToString().ToLowerInvariant()} is",
            ParticleComparison p => $"the particle {phonology.Realize(new Word([p.Than.Root])).Spell(orthography)} {(p.BeforeStandard ? "before" : "after")} the standard",
            ConjoinedComparison => "two clauses, 'X is big, Y is not big'",
            ExceedComparison e => $"the verb {SpelledWord(e.Exceed)} 'exceed' with the standard as its object",
        });
        output.WriteLine($"Comparatives: {OnAdjective(lang.Degree.Marker)}, {(lang.Degree.WithStandard ? "with or without a standard" : "only without a standard")}");
        output.WriteLine("Similes: " + lang.Similative switch
        {
            SimilativeWord w => $"the word {SpelledWord(w.Like)} {(w.BeforeStandard ? "before" : "after")} what something is like",
            SimilativeAffix a => $"{On(a.Marker, "what something is like")} on what something is like",
        });
        output.WriteLine($"Very: {On(lang.Intensifier, "the adjective")}");
        output.WriteLine($"Manner adverbs: {(lang.Manner is { } manner ? OnAdjective(manner) : "the adjective itself")}");
        string Modal(Modality modality, ModalMarking marking) => marking switch
        {
            Bound b => OnVerb(b),
            Free f => OnVerb(f),
            ModalVerb v when modality is EpistemicModality => $"the verb {SpelledWord(v.Verb)} said impersonally, with the clause as its complement",
            ModalVerb v => $"the verb {SpelledWord(v.Verb)} {(v.BeforeVerb ? "before" : "after")} the bare verb",
        };
        output.WriteLine($"Modals: {string.Join(", ", lang.Modals.Markers.Select(m => $"{m.Key.Gloss} {Modal(m.Key, m.Value)}"))}");
        //only an aspect is marked by an auxiliary, so a phase has none to name
        string Marked(Aspectual? aspect, AspectMarking? marking, string without) => marking?.Value switch
        {
            null => without,
            Bound b => OnVerb(b),
            Free f => OnVerb(f),
            AspectAuxiliary x when aspect is { } auxiliaryOf => $"the verb {SpelledWord(lang.AuxiliaryVerb(x, auxiliaryOf))} {(x.BeforeVerb ? "before" : "after")} the bare verb",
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
            QuestionParticle p => $"the particle {((Morpheme)p.Marker).Spell(orthography)} {p.Position switch
            {
                QuestionParticlePosition.Initial => "first",
                QuestionParticlePosition.Final => "last",
                _ => "after the first word",
            }}",
            QuestionAffix a => $"{OnVerb(a.Marker)} on the verb",
            QuestionInversion => "the verb first",
            QuestionIntonation => "intonation alone",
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
            _ => "the cardinal",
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
          each paradigm, shown on the first lexeme that uses it, and the pronouns' on 1SG. Spelled surface
          forms come first, with the underlying form after them in IPA wherever a sound change or cluster repair
          changed something. Where stress is free, each form's transcription shows where its stress
          falls, on the first lexeme whose root stores no accent, if any, so its affixes' accents decide
         */
        var free = phonology.Stress.Free;
        var shown = lang.Paradigms.All.Select(p => (Paradigm: p, Lexeme: lang.Lexicon.Where(l => l.PartOfSpeech == p.PartOfSpeech).OrderBy(l => l.Root.Accent is null ? 0 : 1).First()))
            .Append((pronouns.Paradigm, pronouns.For(new(Person.First, Number.Singular))));
        foreach (var (paradigm, lexeme) in shown)
        {
            output.WriteLine();
            var slots = paradigm.Slots.Count == 0 ? "no inflection" : string.Join(", ", paradigm.Slots);
            output.WriteLine($"{paradigm.PartOfSpeech} paradigm: {slots}");
            foreach (var cell in paradigm.Cells)
            {
                var forms = paradigm.Inflect(lexeme, cell).Select(phonology.Realize).ToList();
                var surface = string.Join(" ", forms.Select(f => f.Segmented(orthography)));
                var changed = forms.Any(f => !f.Phonemes.SequenceEqual(f.Word.Morphemes.SelectMany(m => m.Form)));
                var underlying = string.Join(" ", forms.Select(f => f.Word.Segmented(Orthography.Ipa)));
                var gloss = string.Join(" ", forms.Select(f => f.Gloss));
                var stress = free ? $" [{string.Join(" ", forms.Select(f => f.Transcribed()))}]" : "";
                output.WriteLine($"  {surface,-24} {gloss,-20}{stress}{(changed ? $" /{underlying}/" : "")}");
            }
        }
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

    private static readonly IReadOnlyDictionary<string, SemanticClass> ExampleNouns =
        NounFile.Parse("woman F\nperson HUM\ndog ANIM\ncat ANIM\nbird ANIM\nfish ANIM");

    private static readonly IReadOnlyDictionary<string, VerbClass> ExampleVerbs =
        VerbFile.Parse("like EMO\nwant DESID\nknow COG\nsee PERC\nboil ALT.HIGH\nturn ALT.MID\nopen ALT.LOW\nwash BODY");

    private static void WriteExamples(Language lang, TextWriter output, bool phonetic)
    {
        //a few sentences, glossed
        NounPhrase Phrase(string noun, Number number) => new NounPhrase(new Noun(noun, number, [], null, null, null, Definiteness.Definite, null), null, new Unregarded());
        NounPhrase OldWoman(Regard regard) => new NounPhrase(new Noun("woman", Number.Singular, [new("old", null)], null, null, null, Definiteness.Definite, null), null, regard);
        (Sentence Clause, string Translation)[] examples =
        [
            (Declared(new Event(new Doing("see", Phrase("cat", Number.Singular)), Phrase("dog", Number.Singular), [], []), Tense.Past, Viewpoint.Perfective, false), "the dog saw the cat"),
            (Declared(new Event(new Doing("sleep", null), Phrase("bird", Number.Plural), [], []), Tense.Present, null, false), "the birds are sleeping"),
            (Declared(new Event(new Doing("see", new NounPhrase(new Noun("cat", Number.Plural, [], null, null, null, null, null), null, new Unregarded())), new NounPhrase(new Noun("dog", Number.Singular, [], null, null, null, Definiteness.Indefinite, null), null, new Unregarded()), [], []), Tense.Past, Viewpoint.Perfective, false), "a dog saw cats"),
            (Declared(new Event(new Doing("see", Phrase("dog", Number.Plural)), Phrase("person", Number.Singular), [], []), Tense.Present, null, false), "the person sees the dogs"),
            (Declared(new Event(new Doing("see", (Pronoun)new SecondPerson(Number.Singular, null)), (Pronoun)new FirstPerson(Number.Singular, null, null), [], []), Tense.Present, null, false), "I see you"),
            (Declared(new Event(new Doing("sleep", null), (Pronoun)new FirstPerson(Number.Plural, null, null), [], []), Tense.Past, null, false), "we were sleeping"),
            (Declared(new Event(new Doing("see", Phrase("cat", Number.Singular)), Phrase("dog", Number.Singular), [], []), Tense.Past, Viewpoint.Perfective, true), "the dog didn't see the cat"),
            (Declared(new Event(new Doing("like", Phrase("fish", Number.Singular)), Phrase("woman", Number.Singular), [], []), Tense.Present, null, false), "the woman likes the fish"),
            (Declared(new Event(new Doing("want", Phrase("water", Number.Singular)), (Pronoun)new FirstPerson(Number.Singular, null, null), [], []), Tense.Present, null, false), "I want the water"),
            (Declared(new Event(new Doing("see", new NounPhrase(new Noun("cat", Number.Plural, [new("small", null)], null, null, null, Definiteness.Definite, null), null, new Unregarded())), new NounPhrase(new Noun("dog", Number.Singular, [new("big", null)], null, null, null, Definiteness.Definite, null), null, new Unregarded()), [], []), Tense.Past, Viewpoint.Perfective, false), "the big dog saw the small cats"),
            (Declared(new Event(new Doing("see", new NounPhrase(new Noun("sun", Number.Singular, [new("big", null)], null, null, null, Definiteness.Definite, null), null, new Unregarded())), new NounPhrase(new Noun("woman", Number.Singular, [new("old", null)], null, null, null, Definiteness.Definite, null), null, new Unregarded()), [], []), Tense.Past, Viewpoint.Perfective, false), "the old woman saw the big sun"),
            (Declared(new Event(new Doing("sleep", null), Phrase("dog", Number.Singular), [new(Role.Location, new NounPhrase(new Noun("house", Number.Singular, [new("big", null)], null, null, null, Definiteness.Definite, null), null, new Unregarded()), Configuration.In)], []), Tense.Past, null, false), "the dog was sleeping in the big house"),
            (Declared(new Event(new Doing("give", Phrase("fish", Number.Singular)), Phrase("person", Number.Singular), [new(Role.Recipient, Phrase("cat", Number.Plural), Configuration.At)], []), Tense.Past, Viewpoint.Perfective, false), "the person gave the fish to the cats"),
            (Declared(new Event(new Doing("walk", null), (Pronoun)new FirstPerson(Number.Singular, null, null), [new(Role.Source, Phrase("tree", Number.Singular), Configuration.At), new(Role.Goal, Phrase("water", Number.Singular), Configuration.At), new(Role.Companion, (Pronoun)new SecondPerson(Number.Singular, null), Configuration.At)], []), Tense.Past, Viewpoint.Perfective, false), "I walked from the tree to the water with you"),
            (Declared(new Event(new Doing("see", new NounPhrase(new Noun("dog", ClauseFile.NumberFor(3), [new("big", null)], 3, null, null, null, null), null, new Unregarded())), Phrase("person", Number.Singular), [], []), Tense.Past, Viewpoint.Perfective, false), "the person saw three big dogs"),
            (Declared(new Event(new Doing("sleep", null), new NounPhrase(new Noun("dog", Number.Singular, [], null, 3, null, Definiteness.Definite, null), null, new Unregarded()), [new(Role.Location, new NounPhrase(new Noun("house", Number.Singular, [], null, 1, null, Definiteness.Definite, null), null, new Unregarded()), Configuration.In)], []), Tense.Past, null, false), "the third dog was sleeping in the first house"),
            (Declared(new Event(new Doing("walk", null), Phrase("cat", Number.Singular), [new(Role.Source, Phrase("house", Number.Singular), Configuration.In), new(Role.Route, Phrase("water", Number.Singular), Configuration.Over)], []), Tense.Past, Viewpoint.Perfective, false), "the cat walked out of the house over the water"),
            (Declared(new Event(new Being(new Oblique(Role.Location, Phrase("tree", Number.Singular), Configuration.Under), new Plain()), Phrase("bird", Number.Singular), [], []), Tense.Present, null, false), "the bird is under the tree"),
            (Declared(new Event(new Doing("see", new NounPhrase(new Noun("cat", Number.Plural, [], null, null, null, null, (Pronoun)new FirstPerson(Number.Singular, null, null)), null, new Unregarded())), new NounPhrase(new Noun("dog", Number.Singular, [], null, null, null, null, Phrase("person", Number.Singular)), null, new Unregarded()), [], []), Tense.Past, Viewpoint.Perfective, false), "the person's dog saw my cats"),
        ];
        (Sentence Clause, string Translation)[] copular =
        [
            (Declared(new Event(new Being(new Adjective("big", null), new Plain()), Phrase("dog", Number.Singular), [], []), Tense.Present, null, false), "the dog is big"),
            (Declared(new Event(new Being(new NounPhrase(new Noun("bird", Number.Singular, [], null, null, null, Definiteness.Indefinite, null), null, new Unregarded()), new Plain()), (Pronoun)new SecondPerson(Number.Singular, null), [], []), Tense.Present, null, false), "you are a bird"),
            (Declared(new Event(new Being(new Oblique(Role.Location, Phrase("house", Number.Singular), Configuration.In), new Plain()), Phrase("dog", Number.Singular), [], []), Tense.Present, null, false), "the dog is in the house"),
            (Declared(new Event(new Being(new Adjective("big", new Comparative(null, null)), new Becoming()), Phrase("dog", Number.Singular), [], []), Tense.Past, null, false), "the dog grew bigger"),
            (Declared(new Event(new Being(new Oblique(Role.Location, Phrase("house", Number.Singular), Configuration.In), new Remaining()), Phrase("cat", Number.Singular), [], []), Tense.Present, null, false), "the cat stays in the house"),
            (Declared(new Event(new Being(new Adjective("old", null), new Appearing(null, null)), Phrase("person", Number.Singular), [], []), Tense.Present, null, false), "the person seems old"),
            (Declared(new Event(new Being(new Adjective("big", null), new Appearing(null, Phrase("cat", Number.Singular))), Phrase("dog", Number.Singular), [], []), Tense.Present, null, false), "the dog seems big to the cat"),
            (Declared(new Event(new Being(new Adjective("good", null), new Appearing(Sense.Sight, null)), Phrase("house", Number.Singular), [], []), Tense.Present, null, false), "the house looks good"),
            (Declared(new Event(new Being(new Oblique(Role.Similative, Phrase("fish", Number.Singular), Configuration.At), new Appearing(Sense.Taste, null)), Phrase("water", Number.Singular), [], []), Tense.Present, null, false), "the water tastes like the fish"),
        ];
        NounPhrase Some(string noun, Number number) => new(new Noun(noun, number, [], null, null, null, number == Number.Singular ? Definiteness.Indefinite : null, null), null, new Unregarded());
        (Sentence Clause, string Translation)[] existentials =
        [
            (Declared(new Event(new Existing(new Oblique(Role.Location, Phrase("house", Number.Singular), Configuration.In)), Some("dog", Number.Singular), [], []), Tense.Present, null, false), "there is a dog in the house"),
            (Declared(new Event(new Existing(null), Some("bird", Number.Plural), [], []), Tense.Present, null, false), "there are birds"),
            (Declared(new Event(new Existing(new Oblique(Role.Location, Phrase("water", Number.Singular), Configuration.In)), Some("fish", Number.Singular), [], []), Tense.Past, null, true), "there was no fish in the water"),
            (Asked(Declared(new Event(new Existing(new Oblique(Role.Location, Phrase("house", Number.Singular), Configuration.In)), Some("water", Number.Singular), [], []), Tense.Present, null, false), null), "is there water in the house?"),
        ];
        (Sentence Clause, string Translation)[] possessive =
        [
            (Declared(new Event(new Having(Some("dog", Number.Singular)), (Pronoun)new FirstPerson(Number.Singular, null, null), [], []), Tense.Present, null, false), "I have a dog"),
            (Declared(new Event(new Having(new NounPhrase(new Noun("bread", Number.Singular, [], null, null, null, null, null), null, new Unregarded())), Phrase("woman", Number.Singular), [], []), Tense.Past, null, true), "the woman had no bread"),
            (Asked(Declared(new Event(new Having(Phrase("key", Number.Singular)), new QuestionWord(InterrogativeWord.Who), [], []), Tense.Present, null, false), null), "who has the key?"),
            (Declared(new Event(new Doing("sleep", null), Phrase("person", Number.Singular) with { Relative = Relating(Declared(new Event(new Having(Some("boat", Number.Singular)), new Gap(null), [], []), Tense.Present, null, false)) }, [], []), Tense.Present, null, false),
                "the person who has a boat is sleeping"),
        ];
        (Sentence Clause, string Translation)[] commands =
        [
            (Told(new Event(new Doing("eat", Phrase("fish", Number.Singular)), (Pronoun)new SecondPerson(Number.Singular, null), [], []), false), "eat the fish"),
            (Told(new Event(new Doing("walk", null), (Pronoun)new SecondPerson(Number.Plural, null), [new(Role.Goal, Phrase("house", Number.Singular), Configuration.At)], []), false), "go to the house, all of you"),
            (Told(new Event(new Doing("eat", Phrase("fish", Number.Singular)), (Pronoun)new SecondPerson(Number.Singular, null), [], []), true), "don't eat the fish"),
            (Told(new Event(new Doing("eat", Phrase("fish", Number.Singular)), (Pronoun)new FirstPerson(Number.Plural, Clusivity.Inclusive, null), [], []), false), "let's eat the fish"),
            (Told(new Event(new Doing("eat", Phrase("fish", Number.Singular)), Phrase("bird", Number.Singular), [], []), false), "let the bird eat the fish"),
        ];
        (Sentence Clause, string Translation)[] copularCommands =
        [
            (Told(new Event(new Being(new Adjective("good", null), new Plain()), (Pronoun)new SecondPerson(Number.Singular, null), [], []), false), "be good"),
        ];
        (Utterance Said, string Translation)[] addressed =
        [
            (new Message((Sentence)Declared(new Event(new Being(new Oblique(Role.Location, Phrase("house", Number.Singular), Configuration.In), new Plain()), Phrase("dog", Number.Singular), [], []), Tense.Present, null, false),
                Calling(new NounPhrase(new Noun("woman", Number.Singular, [new("old", null)], null, null, null, null, null), null, new Unregarded()))), "old woman, the dog is in the house"),
            (new Message((Sentence)Told(new Event(new Doing("walk", null), (Pronoun)new SecondPerson(Number.Plural, null), [new(Role.Goal, Phrase("water", Number.Singular), Configuration.At)], []), false), Calling(new NounPhrase(new Noun("person", Number.Plural, [], null, null, null, null, null), null, new Unregarded()))),
                "people, go to the water"),
        ];
        //said to a stranger above the speaker, who gets the most polite 'you' the language has
        Hearer elder = new Particular(new Standing(Power.Above, SocialDistance.Distant), null);
        (Utterance Said, string Translation)[] polite =
        [
            (new Message((Sentence)Declared(new Event(new Being(new Adjective("good", null), new Plain()), (Pronoun)new SecondPerson(Number.Singular, null), [], []), Tense.Present, null, false), elder),
                "you are good, said to a stranger above the speaker"),
            (new Message((Sentence)Told(new Event(new Doing("eat", Phrase("fish", Number.Singular)), (Pronoun)new SecondPerson(Number.Singular, null), [], []), false), elder),
                "eat the fish, said to a stranger above the speaker"),
            (new Message((Sentence)Declared(new Event(new Doing("sleep", null), Phrase("dog", Number.Singular), [], []), Tense.Present, null, false), Familiar),
                "the dog sleeps, said to a child"),
            (new Message((Sentence)Declared(new Event(new Doing("sleep", null), Phrase("dog", Number.Singular), [], []), Tense.Present, null, false), new Particular(new Standing(Power.Equal, SocialDistance.Distant), null)),
                "the dog sleeps, said to a stranger"),
            (new Message((Sentence)Declared(new Event(new Doing("sleep", null), Phrase("dog", Number.Singular), [], []), Tense.Present, null, false), elder),
                "the dog sleeps, said to a stranger above the speaker"),
            (new Message((Sentence)Declared(new Event(new Doing("sleep", null), OldWoman(new Unregarded()), [], []), Tense.Present, null, false), Familiar),
                "the old woman sleeps, said of her as of anyone"),
            (new Message((Sentence)Declared(new Event(new Doing("sleep", null), OldWoman(new Standing(Power.Above, SocialDistance.Distant)), [], []), Tense.Present, null, false), Familiar),
                "the old woman sleeps, said of her by someone below her"),
            (new Message((Sentence)Declared(new Event(new Doing("give", Phrase("fish", Number.Singular)), (Pronoun)new FirstPerson(Number.Singular, null, null), [new(Role.Recipient, OldWoman(new Unregarded()), Configuration.At)], []), Tense.Present, null, false), Familiar),
                "I give the old woman the fish, said of her as of anyone"),
            (new Message((Sentence)Declared(new Event(new Doing("give", Phrase("fish", Number.Singular)), (Pronoun)new FirstPerson(Number.Singular, null, null), [new(Role.Recipient, OldWoman(new Standing(Power.Above, SocialDistance.Distant)), Configuration.At)], []), Tense.Present, null, false), Familiar),
                "I give the old woman the fish, said by someone below her"),
            (new Message((Sentence)Declared(new Event(new Doing("sleep", null), (Pronoun)new FirstPerson(Number.Singular, null, null), [], []), Tense.Present, null, false), Familiar),
                "I sleep, said to a child"),
            (new Message((Sentence)Declared(new Event(new Doing("sleep", null), (Pronoun)new FirstPerson(Number.Singular, null, null), [], []), Tense.Present, null, false), elder),
                "I sleep, said to a stranger above the speaker"),
        ];
        (Sentence Clause, string Translation)[] coordinated =
        [
            (Declared(new Event(new Doing("see", Phrase("bird", Number.Plural)), new Coordination(Conjunction.And, [Phrase("dog", Number.Singular), Phrase("cat", Number.Singular)]), [], []), Tense.Past, Viewpoint.Perfective, false),
                "the dog and the cat saw the birds"),
            (new Coordinated<Sentence>(Conjunction.But, Declared(new Event(new Doing("sleep", null), Phrase("dog", Number.Singular), [], []), Tense.Past, null, false),
                Declared(new Event(new Doing("eat", Phrase("fish", Number.Singular)), Phrase("cat", Number.Singular), [], []), Tense.Past, null, false)), "the dog was sleeping, but the cat was eating the fish"),
            (Declared(new Event(new Being(new AdjectiveCoordination(Conjunction.And, [new("big", null), new("old", null)]), new Plain()), Phrase("house", Number.Singular), [], []), Tense.Present, null, false),
                "the house is big and old"),
        ];
        (Sentence Clause, string Translation)[] subordinated =
        [
            (Under(Declared(new Event(new Doing("eat", Phrase("fish", Number.Singular)), Phrase("cat", Number.Singular), [], []), Tense.Present, null, false), Subordinator.If, Declared(new Event(new Doing("sleep", null), Phrase("dog", Number.Singular), [], []), Tense.Present, null, false), false), "if the dog sleeps, the cat eats the fish"),
            (Under(Declared(new Event(new Doing("walk", null), Phrase("dog", Number.Singular), [new(Role.Goal, Phrase("water", Number.Singular), Configuration.At)], []), Tense.Past, Viewpoint.Perfective, false), Subordinator.Purpose, Declared(new Event(new Doing("drink", null), Phrase("dog", Number.Singular), [], []), Tense.Past, Viewpoint.Perfective, false), true), "the dog walked to the water to drink"),
            (Under(Declared(new Event(new Doing("sleep", null), Phrase("cat", Number.Singular), [], []), Tense.Past, Viewpoint.Perfective, false), Subordinator.Because, Declared(new Event(new Being(new Adjective("big", null), new Plain()), Phrase("dog", Number.Singular), [], []), Tense.Past, null, false), false), "the cat slept because the dog was big"),
        ];
        (Sentence Clause, string Translation)[] passives =
        [
            (Declared(new Event(new Done(new Doing("eat", (Argument)new Promoted()), Phrase("cat", Number.Singular)), Phrase("fish", Number.Singular), [], []), Tense.Past, Viewpoint.Perfective, false), "the fish was eaten by the cat"),
            (Declared(new Event(new Done(new Doing("see", (Argument)new Promoted()), null), Phrase("dog", Number.Plural), [], []), Tense.Past, Viewpoint.Perfective, false), "the dogs were seen"),
        ];
        (Sentence Clause, string Translation)[] causatives =
        [
            (Declared(new Event(new Causing(new Event(new Doing("die", null), Phrase("bird", Number.Singular), [], []), Causation.Direct), Phrase("cat", Number.Singular), [], []), Tense.Past, Viewpoint.Perfective, false),
                "the cat killed the bird"),
            (Declared(new Event(new Causing(new Event(new Doing("eat", Phrase("fish", Number.Singular)), Phrase("dog", Number.Singular), [], []), Causation.Direct), Phrase("woman", Number.Singular), [], []), Tense.Past, Viewpoint.Perfective, false),
                "the woman fed the dog the fish"),
            (Declared(new Event(new Causing(new Event(new Doing("sleep", null), Phrase("dog", Number.Singular), [], []), Causation.Indirect), Phrase("cat", Number.Singular), [], []), Tense.Past, Viewpoint.Perfective, false),
                "the cat made the dog sleep"),
            (Declared(new Event(new Doing("open", null), Phrase("door", Number.Singular), [], []), Tense.Past, Viewpoint.Perfective, false), "the door opened"),
            (Declared(new Event(new Causing(new Event(new Doing("open", null), Phrase("door", Number.Singular), [], []), Causation.Direct), Phrase("woman", Number.Singular), [], []), Tense.Past, Viewpoint.Perfective, false),
                "the woman opened the door"),
            (Declared(new Event(new Done(new Causing(new Event(new Doing("die", null), (Argument)new Promoted(), [], []), Causation.Direct), null), Phrase("bird", Number.Singular), [], []), Tense.Past, Viewpoint.Perfective, false),
                "the bird was killed"),
        ];
        (Sentence Clause, string Translation)[] reflexives =
        [
            (Declared(new Event(new Doing("see", (Argument)new Itself()), Phrase("woman", Number.Singular), [], []), Tense.Past, Viewpoint.Perfective, false), "the woman saw herself"),
            (Declared(new Event(new Doing("wash", (Argument)new Itself()), Phrase("woman", Number.Singular), [], []), Tense.Past, Viewpoint.Perfective, false), "the woman washed herself"),
            (Declared(new Event(new Doing("see", (Argument)new EachOther()), Phrase("dog", Number.Plural), [], []), Tense.Past, Viewpoint.Perfective, false), "the dogs saw each other"),
            (Declared(new Event(new Doing("eat", (Argument)new Unspecified()), Phrase("cat", Number.Singular), [], []), Tense.Present, null, false), "the cat is eating"),
        ];
        (Sentence Clause, string Translation)[] comparatives =
        [
            (Comparing(Declared(new Event(new Being(new Adjective("big", null), new Plain()), Phrase("dog", Number.Singular), [], []), Tense.Present, null, false), Phrase("cat", Number.Plural)),
                "the dog is bigger than the cats"),
            (Comparing(Declared(new Event(new Being(new Adjective("big", null), new Plain()), Phrase("cat", Number.Singular), [], []), Tense.Present, null, false), null), "the cat is bigger"),
            (Declared(new Event(new Doing("see", new NounPhrase(new Noun("dog", Number.Singular, [new Adjective("big", new Comparative((Argument)Phrase("cat", Number.Singular), null))], null, null, null, Definiteness.Indefinite, null), null, new Unregarded())),
                Phrase("person", Number.Singular), [], []), Tense.Past, Viewpoint.Perfective, false), "the person saw a bigger dog than the cat"),
            (Declared(new Event(new Doing("walk", null), Phrase("person", Number.Singular), [], [new Manner(new Adjective("slow", new Comparative((Argument)Phrase("dog", Number.Singular), null)))]), Tense.Past, Viewpoint.Perfective, false),
                "the person walked more slowly than the dog"),
            (Declared(new Event(new Doing("sleep", null), Phrase("cat", Number.Singular), [new(Role.Similative, Phrase("dog", Number.Singular), Configuration.At)], []), Tense.Present, null, false),
                "the cat sleeps like the dog"),
        ];
        (Sentence Clause, string Translation)[] modalized =
        [
            (WithModal(Declared(new Event(new Doing("drink", Phrase("water", Number.Singular)), Phrase("dog", Number.Singular), [], []), Tense.Present, null, false), SituationalModality.Ability, true),
                "the dog can't drink the water"),
            (WithModal(Declared(new Event(new Doing("sleep", null), Phrase("cat", Number.Singular), [], []), Tense.Present, null, false), SituationalModality.Permission, false), "the cat may sleep"),
            (WithModal(Declared(new Event(new Doing("eat", Phrase("fish", Number.Singular)), Phrase("dog", Number.Plural), [], []), Tense.Present, null, true), SituationalModality.Obligation, false),
                "the dogs must not eat the fish"),
            (Judging(Declared(new Event(new Doing("eat", Phrase("fish", Number.Singular)), Phrase("cat", Number.Singular), [], []), Tense.Present, RelativeTense.Perfect, false), EpistemicModality.Presumptive, false),
                "the cat must have eaten the fish"),
            (Judging(Declared(new Event(new Doing("sleep", null), Phrase("dog", Number.Singular), [], []), Tense.Present, Viewpoint.Progressive, false), EpistemicModality.Dubitative, false), "the dog might be sleeping"),
            (WithModal(WithModal(Declared(new Event(new Doing("sleep", null), Phrase("cat", Number.Singular), [], []), Tense.Present, null, false), SituationalModality.Ability, false), SituationalModality.Obligation, false),
                "the cat must be able to sleep"),
            (Judging(WithModal(Declared(new Event(new Doing("eat", Phrase("fish", Number.Singular)), Phrase("dog", Number.Singular), [], []), Tense.Present, null, false), SituationalModality.Obligation, false), EpistemicModality.Dubitative, false),
                "the dog may have to eat the fish"),
        ];
        (Sentence Clause, string Translation)[] aspects =
        [
            (Declared(new Event(new Doing("eat", Phrase("fish", Number.Singular)), Phrase("cat", Number.Singular), [], []), Tense.Present, RelativeTense.Perfect, false), "the cat has eaten the fish"),
            (Declared(new Event(new Doing("see", Phrase("bird", Number.Plural)), Phrase("dog", Number.Singular), [], []), Tense.Past, RelativeTense.Perfect, true), "the dog hadn't seen the birds"),
            (Declared(new Event(new Doing("sleep", null), Phrase("dog", Number.Plural), [], []), Tense.Present, Viewpoint.Progressive, false), "the dogs are sleeping"),
            ((Clause)new Declarative(new Proposition(Aspected(RelativeTense.Perfect, Aspected(Viewpoint.Progressive, new Event(new Doing("sleep", null), Phrase("dog", Number.Plural), [], []))), Tense.Present)),
                "the dogs have been sleeping"),
            (Asked(Declared(new Event(new Doing("eat", Phrase("fish", Number.Singular)), Phrase("cat", Number.Singular), [], []), Tense.Past, Viewpoint.Progressive, false), null),
                "was the cat eating the fish?"),
            (Declared(new Event(new Doing("eat", new NounPhrase(new Noun("fish", Number.Singular, [], null, null, null, null, null), null, new Unregarded())), Phrase("dog", Number.Plural), [], []), Tense.Past, Recurrence.Habitual, false), "the dogs used to eat fish"),
            (Declared(new Event(new Doing("begin", Complementing(ComplementKind.Event, Declared(new Event(new Doing("sleep", null), Phrase("cat", Number.Singular), [], []), Tense.Present, null, false), true)), Phrase("cat", Number.Singular), [], []), Tense.Past, Viewpoint.Perfective, false),
                "the cat began to sleep"),
            (Declared(new Event(new Doing("stop", Complementing(ComplementKind.Event, Declared(new Event(new Doing("eat", Phrase("fish", Number.Singular)), Phrase("dog", Number.Singular), [], []), Tense.Present, null, false), true)), Phrase("dog", Number.Singular), [], []), Tense.Present, null, false),
                "the dog stops eating the fish"),
        ];
        (Sentence Clause, string Translation)[] questions =
        [
            (Asked(Declared(new Event(new Doing("see", Phrase("cat", Number.Plural)), Phrase("dog", Number.Singular), [], []), Tense.Past, Viewpoint.Perfective, false), null), "did the dog see the cats?"),
            (Asked(Declared(new Event(new Doing("eat", Phrase("fish", Number.Singular)), new QuestionWord(InterrogativeWord.Who), [], []), Tense.Present, null, false), null), "who eats the fish?"),
            (Asked(Declared(new Event(new Doing("eat", new QuestionWord(InterrogativeWord.What)), Phrase("dog", Number.Singular), [], []), Tense.Past, Viewpoint.Perfective, false), null), "what did the dog eat?"),
            (Asked(Declared(new Event(new Being(new Oblique(Role.Location, new QuestionWord(InterrogativeWord.Where), Configuration.At), new Plain()), Phrase("cat", Number.Singular), [], []), Tense.Present, null, false), null),
                "where is the cat?"),
            (Asked(Declared(new Event(new Doing("sleep", null), Phrase("dog", Number.Singular), [], []), Tense.Present, null, true), QuestionAdverb.Why), "why doesn't the dog sleep?"),
            (Asked(Declared(new Event(new Doing("walk", null), Phrase("bird", Number.Singular), [new(Role.Time, new QuestionWord(InterrogativeWord.When), Configuration.At)], []), Tense.Past, Viewpoint.Perfective, false), null),
                "when did the bird walk?"),
            (Asked(Declared(new Event(new Doing("eat", Phrase("fish", Number.Singular)), Phrase("cat", Number.Singular), [], []), Tense.Past, Viewpoint.Perfective, false), QuestionAdverb.How), "how did the cat eat the fish?"),
        ];
        (Sentence Clause, string Translation)[] complements =
        [
            (Declared(new Event(new Doing("say", Complementing(ComplementKind.Proposition, Declared(new Event(new Doing("sleep", null), Phrase("dog", Number.Singular), [], []), Tense.Past, null, false), false)), Phrase("person", Number.Singular), [], []), Tense.Past, Viewpoint.Perfective, false), "the person said that the dog was sleeping"),
            (Declared(new Event(new Doing("want", Complementing(ComplementKind.Event, Declared(new Event(new Doing("eat", Phrase("fish", Number.Singular)), Phrase("cat", Number.Singular), [], []), Tense.Present, null, false), true)), Phrase("cat", Number.Singular), [], []), Tense.Present, null, false), "the cat wants to eat the fish"),
            (Declared(new Event(new Doing("say", new Quotation(new Message((Sentence)Told(new Event(new Doing("walk", null), (Pronoun)new SecondPerson(Number.Singular, null), [new(Role.Goal, Phrase("house", Number.Singular), Configuration.At)], []), false), Familiar))), Phrase("bird", Number.Singular), [], []), Tense.Past, Viewpoint.Perfective, false), "the bird said, \"go to the house\""),
        ];
        Clause Gapped(string verb, Argument subject, Argument? @object = null, ValueList<Oblique> obliques = default) =>
            Declared(new Event(new Doing(verb, @object), subject, obliques, []), Tense.Past, Viewpoint.Perfective, false);
        (Sentence Clause, string Translation)[] relatives =
        [
            (Declared(new Event(new Doing("sleep", null), Phrase("dog", Number.Singular) with { Relative = Relating(Gapped("see", new Gap(null), Phrase("cat", Number.Plural))) }, [], []), Tense.Present, null, false),
                "the dog that saw the cats sleeps"),
            (Declared(new Event(new Doing("see", Phrase("fish", Number.Singular) with { Relative = Relating(Gapped("eat", Phrase("dog", Number.Singular), new Gap(null))) }), Phrase("cat", Number.Singular), [], []), Tense.Present, null, false),
                "the cat sees the fish that the dog ate"),
            (Declared(new Event(new Doing("walk", null), Phrase("person", Number.Singular), [new(Role.Goal, Phrase("house", Number.Singular) with { Relative = Relating(Gapped("sleep", Phrase("bird", Number.Plural), obliques: [new(Role.Location, new Gap(null), Configuration.In)])) }, Configuration.At)], []), Tense.Past, Viewpoint.Perfective, false),
                "the person walked to the house that the birds slept in"),
        ];
        (Sentence Clause, string Translation)[] demonstrated =
        [
            (Declared(new Event(new Doing("sleep", null), new NounPhrase(new Noun("dog", Number.Singular, [], null, null, null, Distance.Proximal, null), null, new Unregarded()), [], []), Tense.Present, null, false), "this dog sleeps"),
            (Declared(new Event(new Doing("see", new NounPhrase(new Noun("bird", Number.Plural, [], null, null, null, Distance.Distal, null), null, new Unregarded())), Phrase("cat", Number.Singular), [], []), Tense.Present, null, false),
                "the cat sees those birds"),
            (Declared(new Event(new Doing("eat", new DemonstrativePronoun(Distance.Distal, Number.Singular)), Phrase("dog", Number.Singular), [], []), Tense.Past, Viewpoint.Perfective, false), "the dog ate that"),
            (Declared(new Event(new Doing("sleep", null), Phrase("cat", Number.Plural), [new(Role.Location, new DemonstrativePlace(Distance.Proximal), Configuration.At)], []), Tense.Present, null, false),
                "the cats sleep here"),
        ];
        (Sentence Clause, string Translation)[] quantified =
        [
            (Declared(new Event(new Doing("see", Phrase("dog", Number.Singular)), new NounPhrase(new IndefinitePronoun(Quantifier.Some, Ontology.Person), null, new Unregarded()), [], []), Tense.Present, null, false), "someone sees the dog"),
            (Declared(new Event(new Doing("eat", new NounPhrase(new IndefinitePronoun(Quantifier.No, Ontology.Thing), null, new Unregarded())), Phrase("cat", Number.Singular), [], []), Tense.Past, Viewpoint.Perfective, false), "the cat ate nothing"),
            (Declared(new Event(new Doing("sleep", null), Phrase("dog", Number.Singular), [new(Role.Time, new NounPhrase(new IndefinitePronoun(Quantifier.No, Ontology.Time), null, new Unregarded()), Configuration.At)], []), Tense.Present, null, false),
                "the dog never sleeps"),
            (Declared(new Event(new Doing("sleep", null), new NounPhrase(new Noun("dog", Number.Plural, [], null, null, Quantifier.All, Definiteness.Definite, null), null, new Unregarded()), [], []), Tense.Present, null, false), "all the dogs sleep"),
            (Declared(new Event(new Doing("see", Phrase("fish", Number.Singular)), new NounPhrase(new Noun("bird", Number.Plural, [], null, null, Quantifier.Few, null, null), null, new Unregarded()), [], []), Tense.Past, Viewpoint.Perfective, false),
                "few birds saw the fish"),
        ];
        (Sentence Clause, string Translation)[] adverbs =
        [
            (Declared(new Event(new Doing("sleep", null), Phrase("dog", Number.Singular), [], [new Adverb("now", AdverbKind.When)]), Tense.Present, null, false), "the dog is sleeping now"),
            (Declared(new Event(new Doing("walk", null), Phrase("person", Number.Singular), [], [new Manner(new Adjective("slow", new Intensified()))]), Tense.Past, Viewpoint.Perfective, false),
                "the person walked very slowly"),
            (Declared(new Event(new Being(new Adjective("big", new Intensified()), new Plain()), Phrase("dog", Number.Singular), [], []), Tense.Present, null, false), "the dog is very big"),
            (Declared(new Event(new Doing("sleep", null), Phrase("cat", Number.Plural), [new(Role.Time, new NounPhrase(new Noun("night", Number.Singular, [], null, null, null, null, null), null, new Unregarded()), Configuration.At)], []), Tense.Present, null, false),
                "the cats sleep at night"),
            (Declared(new Event(new Doing("sleep", null), Phrase("bird", Number.Singular), [new(Role.Duration, new NounPhrase(new Noun("year", ClauseFile.NumberFor(3), [], 3, null, null, null, null), null, new Unregarded()), Configuration.At)], []), Tense.Past, Viewpoint.Perfective, false), "the bird slept for three years"),
        ];
        (Utterance Said, string Translation)[] all =
            [.. Said(examples), .. Said(copular), .. Said(existentials), .. Said(possessive), .. Said(commands), .. Said(copularCommands), .. Said(coordinated), .. Said(subordinated), .. Said(passives), .. Said(causatives), .. Said(reflexives), .. Said(comparatives),
                .. addressed, .. polite, .. Said(modalized), .. Said(aspects), .. Said(questions), .. Said(complements), .. Said(relatives), .. Said(demonstrated), .. Said(quantified), .. Said(adverbs)];
        foreach (var (said, translation) in all)
        {
            output.WriteLine();
            output.WriteLine(Syntax.Realize(lang, said, translation).Interlinear(phonetic));
        }

        //statements said to the familiar hearer
        static IEnumerable<(Utterance Said, string Translation)> Said(IEnumerable<(Sentence Clause, string Translation)> statements) =>
            statements.Select(s => ((Utterance)new Message(s.Clause, Familiar), s.Translation));
    }

    //someone close and below the speaker, who gets the familiar 'you' in every language, and one
    //called by name or by what they are
    private static readonly Hearer Familiar = new Particular(new Standing(Power.Below, SocialDistance.Close), null);
    //who's called is regarded as they stand as the hearer
    private static Hearer Calling(NounPhrase addressee)
    {
        var standing = new Standing(Power.Below, SocialDistance.Close);
        return new Particular(standing, addressee with { Regard = standing });
    }

    //a clause stating an event at a time, with an aspect, if it has one, negated or not
    private static Clause Declared(Event @event, Tense tense, Aspectual? aspect, bool negative) => new Declarative(new Proposition(Layered(@event, aspect, negative), tense));

    //a clause telling 'you' to bring an event about, or not to
    private static Clause Told(Event @event, bool negative) => new Directive(negative ? new Negated(@event) : @event);

    //an event with its aspect, then its negation, over it
    private static StateOfAffairs Layered(Event @event, Aspectual? aspect, bool negative)
    {
        var layers = Aspected(aspect, @event);
        return negative ? new Negated(layers) : layers;
    }

    //an aspect over a state of affairs, or nothing over it where there's none
    private static StateOfAffairs Aspected(Aspectual? aspect, StateOfAffairs layers) => aspect?.Value switch
    {
        null => layers,
        Viewpoint viewpoint => new Viewed(viewpoint, layers.Value switch
        {
            Event happening => happening,
            Modalized modalized => modalized,
            _ => throw new ArgumentException("A viewpoint sees an event or a modal.", nameof(layers)),
        }),
        Recurrence recurrence => new Repeated(recurrence, layers),
        RelativeTense relative => new Related(relative, layers),
        _ => throw new ArgumentOutOfRangeException(nameof(aspect), aspect, null),
    };

    //a stated clause with a situational modal over what it states, and the modal's own negation over that
    private static Clause WithModal(Clause clause, SituationalModality modality, bool negative) => clause switch
    {
        Declarative stated => stated with { Propositional = stated.Propositional.Rebuilt(p => p with { StateOfAffairs = Negating(new Modalized(modality, p.StateOfAffairs), negative) }) },
        _ => throw new ArgumentException("Only a stated clause takes a modal here.", nameof(clause)),
    };

    private static StateOfAffairs Negating(StateOfAffairs layers, bool negative) => negative ? new Negated(layers) : layers;

    //a stated clause the speaker judges possible or sure, and denies that or not
    private static Clause Judging(Clause clause, EpistemicModality modality, bool denied) => clause switch
    {
        Declarative stated => stated with { Propositional = denied ? new Denied(new Judged(modality, stated.Propositional)) : new Judged(modality, stated.Propositional) },
        _ => throw new ArgumentException("Only a stated clause is judged here.", nameof(clause)),
    };

    //a stated clause asked, with 'why' or 'how' among its adverbs if it asks either
    private static Clause Asked(Clause clause, QuestionAdverb? adverb) => clause switch
    {
        Declarative stated => new Interrogative(adverb is { } why
            ? stated.Propositional.Rebuilt(p => p with { StateOfAffairs = p.StateOfAffairs.Rebuilt(e => e with { Adverbs = [.. e.Adverbs, new QuestionAdverbial(why)] }) })
            : stated.Propositional),
        _ => throw new ArgumentException("Only a stated clause is asked here.", nameof(clause)),
    };

    //a stated clause with be and an adjective, its adjective compared with a standard, or with none
    private static Clause Comparing(Clause clause, Argument? standard) => clause switch
    {
        Declarative stated => stated with
        {
            Propositional = stated.Propositional.Rebuilt(p => p with
            {
                StateOfAffairs = p.StateOfAffairs.Rebuilt(e => e.Predicate.Value is Being { Attribute.Value: Adjective { Grade: null } adjective } being
                    ? e with { Predicate = being with { Attribute = adjective with { Grade = new Comparative(standard is { } than ? (Argument)than : (Standard?)null, null) } } }
                    : throw new ArgumentException("Only an adjective said with be, with no grade yet, is compared.", nameof(clause))),
            }),
        },
        _ => throw new ArgumentException("Only a stated clause compares here.", nameof(clause)),
    };

    //a stated clause under another, as an adverbial clause of that kind, a purpose clause sharing the main clause's subject or not
    private static Subordinated Under(Sentence main, Subordinator subordinator, Clause clause, bool sharesSubject) => (subordinator, clause) switch
    {
        (Subordinator.Purpose, Declarative stated) => new Subordinated(main, new Purpose(Sharing(stated.Propositional.Proposition.StateOfAffairs, sharesSubject))),
        (_, Declarative stated) when !sharesSubject => new Subordinated(main, new Circumstance(RelationOf(subordinator), stated.Propositional)),
        _ => throw new ArgumentException("Only a stated clause goes under another, and only a purpose clause shares its subject here.", nameof(clause)),
    };

    private static Relation RelationOf(Subordinator subordinator) => subordinator switch
    {
        Subordinator.If => Relation.If,
        Subordinator.When => Relation.When,
        Subordinator.Before => Relation.Before,
        Subordinator.After => Relation.After,
        Subordinator.Until => Relation.Until,
        Subordinator.Because => Relation.Because,
        _ => throw new ArgumentOutOfRangeException(nameof(subordinator), subordinator, "A purpose clause has no relation."),
    };

    //a stated clause as the object of a verb, what's said or what's wanted, the latter sharing the main clause's subject or not
    private static Complement Complementing(ComplementKind kind, Clause clause, bool sharesSubject) => (kind, clause) switch
    {
        (ComplementKind.Proposition, Declarative stated) when !sharesSubject => new Said(stated.Propositional),
        (ComplementKind.Event, Declarative { Propositional.Value: Proposition wanted }) => new Wanted(Sharing(wanted.StateOfAffairs, sharesSubject)),
        _ => throw new ArgumentException("Only a stated clause is an object, and only what's wanted shares its subject here.", nameof(clause)),
    };

    //a state of affairs whose events have the subject of the clause they depend on, or their own
    private static StateOfAffairs Sharing(StateOfAffairs layers, bool shares) => shares ? layers.Rebuilt(e => e with { Subject = new Shared() }) : layers;

    //a stated clause as a relative clause, with its gap where it has one
    private static Propositional Relating(Clause clause) => clause switch
    {
        Declarative stated => stated.Propositional,
        _ => throw new ArgumentException("Only a stated clause is a relative clause.", nameof(clause)),
    };
}
