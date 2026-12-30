using LanguageGenerator;

namespace LanguageGenerator.Cli;

public static partial class LanguageDescription
{
    /// <summary>What the program prints of a language's features, a topic at a time.</summary>
    private sealed class Features(Language lang, TextWriter output)
    {
        //how many of its groups of meanings said with one word the description shows
        private const int SharedShown = 12;

        private readonly Phonology phonology = lang.Phonology;
        private readonly Orthography orthography = lang.Orthography;

        public void Write()
        {
            output.WriteLine($"{lang.Name}, 'the people' ({lang.Endonym.Gloss})");
            WriteSoundSystem();
            WriteSpelling();
            WriteVocabulary();
            WriteWordOrder();
            WriteArticles();
            WriteDemonstratives();
            WriteIndefinites();
            WriteCases();
            WriteConfigurations();
            WritePronouns();
            WritePolitePronouns();
            WriteNegation();
            WriteCommands();
            WriteRegisters();
            WriteHonorifics();
            WriteHumbleVerbs();
            WriteGenders();
            WriteAdjectives();
            WriteCopula();
            WriteExistential();
            WritePredicativePossession();
            WriteCopulaLikeVerbs();
            WriteExperiencers();
            WritePassive();
            WriteCompounds();
            WriteAgentNouns();
            WriteCausatives();
            WriteReflexives();
            WriteConjunctions();
            WriteSubordinateClauses();
            WriteComplementClauses();
            WriteRelativeClauses();
            WriteComparison();
            WriteAdverbs();
            WriteModals();
            WriteAspects();
            WriteQuestions();
            WriteNumerals();
            WriteOrdinals();
            WritePossessors();
        }

        private void WriteSoundSystem()
        {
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
        }

        private void WriteSpelling()
        {
            var unusual = orthography.Spellings.Where(s => s.Value != s.Key.IpaSymbol).Select(s => $"{s.Key.IpaSymbol} = {s.Value}");
            var stressMark = orthography.Stress switch
            {
                StressSpelling.Unmarked => "",
                StressSpelling.Acute or StressSpelling.Grave => $", {orthography.Stress} where the stress breaks its rule",
                _ => throw new ArgumentOutOfRangeException(nameof(orthography.Stress), orthography.Stress, null),
            };
            output.WriteLine($"Spelling: {orthography.Style?.ToString() ?? "IPA"}{stressMark}");
            output.WriteLine($"  {string.Join(", ", unusual)}");
        }

        private void WriteVocabulary()
        {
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
        }

        private void WriteWordOrder()
        {
            var order = lang.WordOrder;
            output.WriteLine($"{lang.MorphologicalType} ({lang.MorphologicalProfile})");
            output.WriteLine(order.ConstituentWordOrder);
            output.WriteLine($"{order.HeadDirectionality}, {order.VerbPhraseDirectionality}, {order.NounPhraseDirectionality}, {order.AdjectivePhraseDirectionality}, {order.AdpositionalPhraseDirectionality}");
        }

        private void WriteArticles()
        {
            //each form with what it agrees in, as in "ta (M), la (F)"
            string Forms(Article article, string prefix, string suffix) => string.Join(", ", article.Forms.Select(f =>
            {
                var agreement = string.Join(".", new Grammeme?[] { f.Key.Gender, f.Key.Number }.OfType<Grammeme>().Select(g => g.Gloss));
                return $"{prefix}{f.Value.Spell(orthography)}{suffix}{(agreement.Length > 0 ? $" ({agreement})" : "")}";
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
        }

        private void WriteDemonstratives()
        {
            var demonstratives = lang.Demonstratives;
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
                ? $"stems of their own standing alone ({string.Join(", ", demonstratives.Distances.Select(d => $"{d.Gloss} {SpelledWord(demonstratives.Pronoun(d))}"))})"
                : "the same standing alone";
            var places = demonstratives.Places.Value is PlaceDemonstratives.Shared ? "made from the demonstratives"
                : $"words of their own ({string.Join(", ", demonstratives.Distances.Select(d => $"{demonstratives.Place(d).Root.Meaning} {SpelledWord(demonstratives.Place(d))}"))})";
            output.WriteLine($"Demonstratives: {demonstratives.Contrast}, {adnominal}, {where}; {standing}; 'here' and 'there' {places}");
        }

        private void WriteIndefinites()
        {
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
            var quantifiers = string.Join(", ", indefinites.Quantifiers.Select(q => $"{q.Key.ToString().ToLowerInvariant()} {SpelledWord(q.Value)}"));
            output.WriteLine($"Indefinites: {made}{indefiniteMarking}; {negated}; quantifiers {quantifiers}, {(indefinites.QuantifiersBeforeNoun ? "before" : "after")} the noun");
        }

        private void WriteCases()
        {
            output.WriteLine(lang.MorphosyntacticAlignment);
            output.WriteLine($"Cases: {string.Join(", ", lang.Cases.Select(c => c.Gloss))}");
            foreach (var (role, marker) in lang.RoleMarkers)
            {
                var spelled = marker.Adposition is { } a ? $" ({SpelledWord(a.Lexeme)})" : "";
                output.WriteLine($"{role}: {marker}{spelled}");
            }
            output.WriteLine($"Obliques: {lang.WordOrder.ObliquePosition}");
        }

        private void WriteConfigurations()
        {
            //each region of the configuration map with its marker, or none where it's said like 'at'
            foreach (var region in lang.Configurations.Regions)
            {
                var names = string.Join("/", region.Configurations);
                var described = lang.Configurations.Markers.TryGetValue(region.Head, out var marker)
                    ? marker.Value is SpatialAdposition a ? $"{marker} ({SpelledWord(a.Adposition.Lexeme)})"
                        : marker.Value is RelationalNoun n ? $"{marker} ({SpelledWord(lang.WordCoiner.Noun(n.Meaning))})"
                        : marker.ToString()
                    : "unmarked, like at";
                output.WriteLine($"{names}: {described}");
            }
        }

        private void WritePronouns()
        {
            var pronouns = lang.Pronouns;
            var gender = pronouns.GenderedPronouns == PronounGender.None ? "" : $", gender ({string.Join("/", pronouns.Genders.Select(g => g.Gloss))}) in {pronouns.GenderedPronouns}";
            output.WriteLine($"Pronouns ({pronouns.FirstPersonPlural} 'we'{gender}{(pronouns.DropsSubjects ? ", subjects usually dropped" : "")}):");
            output.WriteLine("  " + string.Join(", ", pronouns.Forms.Values.Distinct().Select(p =>
                $"{p.Root.Meaning} {SpelledWord(p)}")));
        }

        private void WritePolitePronouns()
        {
            var politeness = lang.Politeness;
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
        }

        private void WriteNegation()
        {
            output.WriteLine($"Negation: {Negator(lang.Negation)}");
        }

        private void WriteCommands()
        {
            var commands = lang.Commands;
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
        }

        private void WriteRegisters()
        {
            var politeness = lang.Politeness;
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
        }

        private void WriteHonorifics()
        {
            var politeness = lang.Politeness;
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
            if (honoring.Words.Count > 0)
            {
                output.WriteLine($"Honorific verbs ({politeness.Rule}): {Verbs(honoring.Words, Respect.Honorific)}");
            }
        }

        private void WriteHumbleVerbs()
        {
            var politeness = lang.Politeness;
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
        }

        private void WriteGenders()
        {
            var genders = lang.Genders;
            if (genders.Genders != NounGenders.None)
            {
                var markerSpellings = genders.Markers is null ? "no markers to agree with"
                    : string.Join(", ", genders.Values.Select(g => $"{g.Gloss} {(genders.Markers.Affixes[g].Form.Count == 0 ? "∅" : ((Morpheme)genders.Markers.Affixes[g]).Spell(orthography))}"));
                var by = genders.Assignment == GenderAssignment.Semantic ? "by meaning" : "by meaning and form";
                output.WriteLine($"Genders: {string.Join("/", genders.Values.Select(g => g.Gloss))}, {by} ({markerSpellings}){(genders.VerbsAgree ? "; verbs agree" : "")}");
            }
        }

        private void WriteAdjectives()
        {
            var adjectivePlace = lang.WordOrder.NounPhraseDirectionality == HeadDirectionality.Initial ? "after" : "before";
            output.WriteLine(lang.AdjectiveAgreement switch
            {
                AdjectiveAgreement.Agreement => $"Adjectives go {adjectivePlace} the noun and agree with it",
                AdjectiveAgreement.Phrasal => $"Adjectives go {adjectivePlace} the noun, and the phrase is marked at its edges",
                AdjectiveAgreement.None => $"Adjectives go {adjectivePlace} the noun, uninflected",
                _ => throw new InvalidOperationException(),
            });
        }

        private void WriteCopula()
        {
            var predication = lang.Predication;
            var copula = SpelledWord(predication.Copula);
            output.WriteLine($"Copula: {copula}{Kept(predication.Copula, orthography, ", ")}{(predication.ZeroCopula ? ", dropped in the present" : "")}; adjectives {(predication.Adjectives == PredicativeAdjectives.Verbal ? "are verbs" : "take the copula")}");
            output.WriteLine(predication.LocationalCopula is { } locational
                ? $"Locational copula: {SpelledWord(locational)}"
                : "Locations take the copula too");
        }

        private void WriteExistential()
        {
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
        }

        private void WritePredicativePossession()
        {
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
        }

        private void WriteCopulaLikeVerbs()
        {
            var copulaLike = lang.CopulaLikeVerbs;
            var senses = copulaLike.Senses.Count == 0 ? "no sense has a verb of its own"
                : string.Join(", ", copulaLike.Senses.Select((verb, i) => $"'{verb.Root.Meaning}' {SpelledWord(verb)}"))
                    + (copulaLike.Senses.Count == Enum.GetValues<Sense>().Length ? "" : copulaLike.Senses.Count > 1 ? ", the rest sharing the last" : ", the rest with 'seem'");
            output.WriteLine($"Copula-like verbs: 'become' {SpelledWord(copulaLike.Become)}"
                + (copulaLike.Inchoative is { } inchoative ? $", or {OnAdjective(inchoative)}" : "")
                + $"; 'remain' {SpelledWord(copulaLike.Remain)}; 'seem' {SpelledWord(copulaLike.Seem)}; {senses}");
        }

        private void WriteExperiencers()
        {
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
        }

        private void WritePassive()
        {
            output.WriteLine(lang.Passive switch
            {
                null => "No passive",
                { Exponent.Position: ExponentPosition.Prefix } p => $"Passive: prefix {p.Exponent.Marker.Spell(orthography)}-",
                { Exponent.Position: ExponentPosition.Suffix } p => $"Passive: suffix -{p.Exponent.Marker.Spell(orthography)}",
                { Exponent.Position: ExponentPosition.PrecedingParticle } p => $"Passive: {p.Exponent.Marker.Spell(orthography)} before the verb",
                { Exponent.Position: ExponentPosition.FollowingParticle } p => $"Passive: {p.Exponent.Marker.Spell(orthography)} after the verb",
                var p => throw new ArgumentOutOfRangeException(nameof(lang), p.Exponent.Position, null),
            });
        }

        private void WriteCompounds()
        {
            output.WriteLine("Compounds, as 'watchtower': " + lang.Compounds switch
            {
                Compounds.Words words => $"one word, the modifier {(words.ModifierFirst ? "before" : "after")} its head{(words.Linker is { } linker ? $", linked with {Spelled(ExponentPosition.Suffix, linker)}-" : "")}",
                Compounds.Phrases => "a phrase, the modifier said as a possessor",
                Compounds.OwnRoots => "a root of their own",
            });
        }

        private void WriteAgentNouns()
        {
            output.WriteLine("Agent nouns, as 'hunter': " + lang.AgentNouns switch
            {
                AgentNouns.Affix agent => $"{OnVerb(agent.Marker)} on the verb",
                AgentNouns.Compound => $"a compound with 'person', {SpelledWord(lang.WordCoiner.Noun(Language.PersonMeaning))}",
                AgentNouns.Own => "a root of their own",
            });
        }

        private void WriteCausatives()
        {
            var causatives = lang.Causatives;
            var make = $"'make' {SpelledWord(lang.WordCoiner.Verb(Language.MakeMeaning))}";
            output.WriteLine((causatives.Causative is { } causative ? $"Causatives: {OnVerb(causative)}, or {make} where indirect" : $"Causatives: {make}")
                + (causatives.Middle is { } middle ? $"; middle {OnVerb(middle)}" : "; no middle")
                + $"; {LeanOf(causatives.Lean)}, as " + string.Join(", ", ExampleVerbs.Where(v => v.Value.Spontaneity is not null)
                    .Select(v => $"'{v.Key}' {FormName(causatives.FormOf(v.Key, v.Value).GetValueOrDefault())}")));
        }

        private void WriteReflexives()
        {
            var causatives = lang.Causatives;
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
        }

        private void WriteConjunctions()
        {
            var conjunctions = lang.Conjunctions;
            var nounAnd = conjunctions.NounAnd switch
            {
                NounAnd.Own and => SpelledWord(and.Word),
                NounAnd.With => "the word for 'with'",
                NounAnd.Juxtaposed => "nothing, side by side",
            };
            var clauseAnd = conjunctions.ClauseAnd is { } word ? SpelledWord(word) : "nothing, side by side";
            output.WriteLine($"Conjunctions: 'and' {nounAnd} between nouns and {clauseAnd} between clauses; 'or' {SpelledWord(conjunctions.Or)}; 'but' {SpelledWord(conjunctions.But)}");
        }

        private void WriteSubordinateClauses()
        {
            var subordinators = string.Join(", ", lang.Subordination.Markers.Select(m =>
                $"{m.Key.ToString().ToLowerInvariant()} {AtClauseEdge(m.Value.Marker)} ({(m.Value.BeforeMain ? "first" : "after")}{Balanced(m.Value.Balance)})"));
            output.WriteLine($"Subordinate clauses: {subordinators}");
        }

        private void WriteComplementClauses()
        {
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
        }

        private void WriteRelativeClauses()
        {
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
        }

        private void WriteComparison()
        {
            output.WriteLine("Comparison: " + lang.Comparison switch
            {
                Comparison.Locational l => $"the standard is marked like a place, as the {l.Role.ToString().ToLowerInvariant()} is",
                Comparison.Particle p => $"the particle {SpelledWord(p.Than)} {(p.BeforeStandard ? "before" : "after")} the standard",
                Comparison.Conjoined => "two clauses, 'X is big, Y is not big'",
                Comparison.Exceed e => $"the verb {SpelledWord(e.Verb)} 'exceed' with the standard as its object",
            });
            output.WriteLine($"Comparatives: {OnAdjective(lang.Degree.Marker)}, {(lang.Degree.WithStandard ? "with or without a standard" : "only without a standard")}");
            output.WriteLine("Similes: " + lang.Similative switch
            {
                Similative.Word w => $"the word {SpelledWord(w.Like)} {(w.BeforeStandard ? "before" : "after")} what something is like",
                Similative.Affix a => $"{On(a.Marker, "what something is like")} on what something is like",
            });
        }

        private void WriteAdverbs()
        {
            output.WriteLine($"Very: {On(lang.Intensifier, "the adjective")}");
            output.WriteLine($"Manner adverbs: {(lang.Manner is { } manner ? OnAdjective(manner) : "the adjective itself")}");
        }

        private void WriteModals()
        {
            string Modal(Modality modality, ModalMarking marking) => marking switch
            {
                Bound b => OnVerb(b),
                Free f => OnVerb(f),
                ModalMarking.Verb v when modality is EpistemicModality => $"the verb {SpelledWord(v.Word)} said impersonally, with the clause as its complement",
                ModalMarking.Verb v => $"the verb {SpelledWord(v.Word)} {(v.BeforeVerb ? "before" : "after")} the bare verb",
            };
            output.WriteLine($"Modals: {string.Join(", ", lang.Modals.Markers.Select(m => $"{m.Key.Gloss} {Modal(m.Key, m.Value)}"))}");
        }

        private void WriteAspects()
        {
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
        }

        private void WriteQuestions()
        {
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
        }

        private void WriteNumerals()
        {
            var numerals = lang.Numerals;
            string Say(int n) => string.Join(" ", numerals.Say(n).Select(SpelledWord));
            var counting = numerals.Base == NumeralBase.Restricted
                ? $"up to {numerals.Limit}, then 'many'"
                : $"{numerals.Base.ToString().ToLowerInvariant()}, {(numerals.LargestFirst ? "largest" : "units")} first";
            output.WriteLine($"Numerals ({counting}; {(numerals.BeforeNoun ? "before" : "after")} the noun{(numerals.NounStaysSingular ? ", which stays singular" : "")}):");
            output.WriteLine("  " + string.Join(", ", ((int[])[1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 12, 20, 37, 100]).Select(n => $"{n} {Say(n)}")));
        }

        private void WriteOrdinals()
        {
            var numerals = lang.Numerals;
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
        }

        private void WritePossessors()
        {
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

        //a word as it's said on its own, spelled
        private string SpelledWord(Lexeme word) => phonology.Realize(new Word([word.Root])).Spell(orthography);

        private string Pronoun(Lexeme form) => $"{form.Root.Meaning} {SpelledWord(form)}";

        //spelled as they're written, not realized: an affix can be a lone consonant, which isn't a word
        private string Spelled(ExponentPosition position, Morpheme marker) => marker.Form.Count == 0 ? "∅" : Placed(position, marker.Spell(orthography));

        private string SpelledExponent(Exponent exponent) => Spelled(exponent.Position, exponent.Marker);

        private string Negator(Negation negation) => $"{negation} ({string.Join(" ... ", negation.Markers.Select(m => Spelled(m.Position, m.Marker)))})";

        private string Verbs(IReadOnlyList<string> meanings, Respect respect) =>
            string.Join(", ", meanings.Select(m => $"{m} {SpelledWord(lang.WordCoiner.Verb(m, respect))}"));

        //an affix as Spelled spells it, or a word with the side of what it marks it goes on
        private string On(Exponent exponent, string host) => exponent.Value is Bound
            ? Spelled(exponent.Position, exponent.Marker)
            : $"{exponent.Marker.Spell(orthography)} {(exponent.Side == Side.Before ? "before" : "after")} {host}";

        private string OnVerb(Exponent exponent) => On(exponent, "the verb");

        private string OnAdjective(Exponent exponent) => exponent.Value is Bound ? $"{On(exponent, "the adjective")} on the adjective" : On(exponent, "the adjective");

        //a spelled marker of a whole clause, with … for the clause it goes before or after
        private string AtClauseEdge(Exponent marker) => marker.Position switch
        {
            ExponentPosition.Prefix => $"{marker.Marker.Spell(orthography)}-",
            ExponentPosition.Suffix => $"-{marker.Marker.Spell(orthography)}",
            ExponentPosition.PrecedingParticle => $"{marker.Marker.Spell(orthography)} …",
            ExponentPosition.FollowingParticle => $"… {marker.Marker.Spell(orthography)}",
            _ => throw new ArgumentOutOfRangeException(nameof(marker), marker, null),
        };

        private static string WhenBare(Role? markedAs) => markedAs is { } role ? $", marked like the {(role == Role.DirectObject ? "object" : role.ToString().ToLowerInvariant())} when bare" : "";

        private static string Balanced(Balance balance) => balance switch
        {
            Balance.Balanced => "",
            Balance.Deranked deranked => $", bare verb{WhenBare(deranked.MarkedAs)}",
            Balance.Either either => $", bare verb if the subject is shared{WhenBare(either.MarkedAs)}",
        };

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
    }
}
