namespace LanguageGenerator;

//noun phrases and everything in them, marked for their role, and the obliques and adverbs of a clause
public static partial class Syntax
{
    //what fills a role as its clause says it, with the role's case and adposition
    private static IReadOnlyList<Word> Phrase(Speech speech, Filler filler) =>
        filler.Oblique is { } oblique ? Oblique(speech, oblique)
        : filler.Role is Role.Agent or Role.Experiencer ? Marked(speech, filler.Argument, filler.Role)
        : Inflect(speech, filler.Argument, filler.Role);

    //a clause's adverbs and obliques, each with how near the verb it goes
    //the oblique is said before it's ranked, so that a role that's no oblique's says so
    private static IReadOnlyList<(Closeness Rank, IReadOnlyList<Word> Words)> Adverbials(Speech speech, ValueList<Adverbial> adverbs, ValueList<Oblique> obliques) =>
        [.. adverbs.Select(a => (ModifierOrder.Of(a), Adverbial(speech, a))), .. obliques.Select(o =>
        {
            var words = Oblique(speech, o);
            return (ModifierOrder.Of(o.Role), words);
        })];

    //what goes where obliques go, nearest the verb first after it, and mirrored before it, so that the
    //nearest is beside the verb, or the object where the object comes between
    private static IReadOnlyList<Word> WhereObliquesGo(Speech speech, IEnumerable<(Closeness Rank, IReadOnlyList<Word> Words)> modifiers) =>
        ModifierOrder.Arranged(modifiers, beforeHead: speech.Language.WordOrder.ObliquePosition != ObliquePosition.AfterVerbAndObject);

    /*
      an adverb is its own root, uninflected. One saying how is made from its adjective as the
      language makes them, with 'very' beside the adjective if it has it, outside the adverb's marker,
      as in 'very slowly'
     */
    private static IReadOnlyList<Word> Adverbial(Speech speech, Adverbial adverbial)
    {
        switch (adverbial)
        {
            case Adverb adverb:
                return [new Word([speech.Language.WordCoiner.Adverb(adverb.Meaning).Root])];
            //a standard's manner is left out where it's the comparison's, as in 'than they started before'
            case Manner { Adjective.Grade.Value: DegreeGap }:
                return [];
            case Manner manner:
            {
                //made from the graded adjective, as Hungarian gyors-abb-an 'quick-CMPR-ADV' is, so its marker goes outside the grade's
                var root = speech.Language.WordCoiner.Adjective(manner.Adjective.Meaning).Root;
                var graded = Graded(speech, [new Word([root])], root, manner.Adjective);
                var words = speech.Language.Manner is { } marker ? marker.Place(graded, graded.ToList().FindIndex(w => w.Realizes(root)), Reach.Edge) : graded;
                return WithStandards(speech, words, Standards(manner.Adjective));
            }
            //a question asks with it, and moves it where questions move their words
            case QuestionAdverbial asked:
                return [new Word([speech.Language.Questions.Adverbs[asked.Word].Root])];
            default:
                throw new InvalidOperationException();
        }
    }

    /*
      an oblique takes its role's case, and its adposition, if the role has one, before or after it,
      and its configuration's marker, if it has one the language tells apart from At. A gap leaves
      nothing of its role behind, adposition and all, since stranding one, as English 'the house I
      live in' does, is rare outside Germanic
     */
    private static IReadOnlyList<Word> Oblique(Speech speech, Oblique oblique)
    {
        if (oblique.Argument.Value is Gap)
        {
            return [];
        }
        if (!LanguageGenerator.Oblique.Roles.Contains(oblique.Role))
        {
            throw new ArgumentException($"{oblique.Role} isn't an oblique role.", nameof(oblique));
        }
        if (oblique.Configuration != Configuration.At && !LanguageGenerator.Oblique.Spatial.Contains(oblique.Role))
        {
            throw new ArgumentException($"Only a role saying where takes a configuration, not {oblique.Role}.", nameof(oblique));
        }
        return speech.Language.Configurations.Markers.TryGetValue(oblique.Configuration, out var marker)
            ? Placed(speech, oblique.Argument, oblique.Role, marker)
            : Marked(speech, oblique.Argument, oblique.Role);
    }

    /*
      a place with its configuration and its role's marker together.
      A relational noun is possessed by the place and takes the role's marker itself, as Turkish
      masa-nın alt-ın-da is 'table-GEN bottom-3SG-LOC' for 'under the table'.
      An adposition goes beside the place with the role's case, if the role has one, as Latin sub
      mensā 'under the table' has the ablative, and the case it governs otherwise. A role marked by an
      adposition keeps it outside, as English says 'from under the table', except a location, whose
      plain 'at' the configuration's word replaces.
      A localization goes in the noun beside the role's case, and the role's adposition, if it has one,
      outside it
     */
    private static IReadOnlyList<Word> Placed(Speech speech, Argument place, Role role, ConfigurationMarker marker)
    {
        var path = speech.Language.RoleMarkers[role];
        switch (marker.Value)
        {
            case RelationalNoun noun:
                return Marked(speech, new NounPhrase(new Noun(noun.Meaning, [], null, Recasting.One(place), place), null, new Unregarded()), role);
            case SpatialAdposition adposition:
            {
                var @case = (path.Adposition is null ? path.Case : adposition.Governs) ?? Citation(speech);
                var phrase = WithAdposition(Inflect(speech, place, @case, Localization.None), adposition.Adposition);
                return role == Role.Location ? phrase : WithAdposition(phrase, path.Adposition);
            }
            case SpatialCase spatial:
                return WithAdposition(Inflect(speech, place, CaseFor(speech, path), spatial.Localization), path.Adposition);
            default:
                throw new InvalidOperationException();
        }
    }

    //a phrase marked for a role: its case, and its adposition, if the role has one, before or after it
    private static IReadOnlyList<Word> Marked(Speech speech, Argument argument, Role role)
    {
        if (argument.Value is Gap)
        {
            return [];
        }
        if (role == Role.Similative)
        {
            return Likened(speech, argument);
        }
        return WithAdposition(Inflect(speech, argument, role), speech.Language.RoleMarkers[role].Adposition);
    }

    private static IReadOnlyList<Word> WithAdposition(IReadOnlyList<Word> phrase, Adposition? adposition) => adposition switch
    {
        null => phrase,
        { Type: AdpositionType.Preposition } a => [new Word([a.Lexeme.Root]), .. phrase],
        { } a => [.. phrase, new Word([a.Lexeme.Root])],
    };

    //what something is likened to, in the plain case a subject takes, with the language's word for
    //'like' on its side of the phrase, or its affix on the phrase's edge, outside everything else
    private static IReadOnlyList<Word> Likened(Speech speech, Argument argument)
    {
        var phrase = Inflect(speech, argument, Role.IntransitiveSubject);
        return speech.Language.Similative switch
        {
            Similative.Word word => word.BeforeStandard ? [new Word([word.Like.Root]), .. phrase] : [.. phrase, new Word([word.Like.Root])],
            Similative.Affix affix => ((Exponent)affix.Marker).Place(phrase, affix.Marker.Side == Side.Before ? 0 : phrase.Count - 1, Reach.Edge),
        };
    }

    //the word a noun phrase is of: its noun, its kind's noun, as 'somebody' is a person, or its name, said with the language's sounds
    private static Lexeme LexemeOf(Speech speech, Nominal nominal) => nominal switch
    {
        Noun noun => speech.Language.NounFor(noun.Meaning),
        IndefinitePronoun pronoun => speech.Language.NounFor(pronoun.AsNoun.Meaning),
        Name name => speech.Language.NameFor(name),
    };

    private static IReadOnlyList<Word> Inflect(Speech speech, Argument argument, Role role) =>
        Inflect(speech, argument, CaseFor(speech, speech.Language.RoleMarkers[role]), Localization.None);

    //a phrase on its own, in the case a noun is cited in, as in a dictionary or a name
    public static IReadOnlyList<Word> Cited(Language language, Hearer hearer, Argument phrase) => Cited(new Speech(language, hearer, true), phrase);
    private static IReadOnlyList<Word> Cited(Speech speech, Argument phrase) => Inflect(speech, phrase, Citation(speech), Localization.None);

    //a localization is None for anything that isn't a place with a configuration in the noun
    private static IReadOnlyList<Word> Inflect(Speech speech, Argument argument, Case @case, Localization localization)
    {
        var nouns = speech.Language.Paradigms.Nouns;
        var pronouns = speech.Language.Pronouns.Paradigm;
        return argument switch
        {
            NounPhrase phrase => Phrase(speech, phrase, null, @case, localization),
            //a portion of a noun phrase goes with its noun's quantifiers, and of anything else beside it
            Argument.Partitive { Whole.Value: NounPhrase { Head.Value: Noun } phrase } partitive => Phrase(speech, phrase, partitive.Portion, @case, localization),
            Argument.Partitive partitive => speech.Language.Indefinites.QuantifiersBeforeNoun
                ? [.. PortionWords(speech, partitive.Portion), .. Inflect(speech, partitive.Whole.Argument, @case, localization)]
                : [.. Inflect(speech, partitive.Whole.Argument, @case, localization), .. PortionWords(speech, partitive.Portion)],
            Pronoun pronoun => pronouns.Inflect(FormOf(speech, pronoun), InflectionClass.First, GrammemeFallback.Features(pronouns, [@case, localization])),
            ReflexivePronoun reflexive => Adjoined(pronouns.Inflect(FormOf(speech, reflexive.Pronoun), InflectionClass.First, GrammemeFallback.Features(pronouns, [@case, localization])), reflexive.Adjunct),
            //a demonstrative standing alone, or 'here' or 'there', inflects as a noun does
            DemonstrativePronoun demonstrative => Declined(nouns, speech.Language.Demonstratives.Pronoun(demonstrative.Distance), GrammemeFallback.Features(nouns, [demonstrative.Number, @case, localization])),
            DemonstrativePlace place => Declined(nouns, speech.Language.Demonstratives.Place(place.Distance), GrammemeFallback.Features(nouns, [Number.Singular, @case, localization])),
            Coordination coordination => Joined(speech, coordination, @case, localization),
            QuestionWord question => Declined(nouns, speech.Language.Questions.Words[question.Word], GrammemeFallback.Features(nouns, [Number.Singular, @case, localization])),
            Complement or Quotation => throw new ArgumentException("A clause or a quotation can only be an object, which Object says.", nameof(argument)),
            Shared _ => throw new ArgumentException("A shared subject is the main clause's, which is said in its place.", nameof(argument)),
            Promoted _ => throw new ArgumentException("What a passive promotes is its subject, which is said in its place.", nameof(argument)),
            Itself or EachOther or Unspecified => throw new ArgumentException("A reflexive, a reciprocal or an unsaid object is recast before anything's said.", nameof(argument)),
            //a gap and nobody say nothing; a relative pronoun inflects as a noun does, in its noun's number
            Gap or Impersonal => [],
            RelativeWord word => Declined(nouns, word.Word, GrammemeFallback.Features(nouns, [Agreement.AgreementOf(speech, word.Head).Number, @case, localization])),
        };
    }

    /*
      a noun phrase's words, with a partitive's portion if it's the whole of one. A relative clause
      that says its comparison goes inside its own, as the adjective it stands for would, as in 'arms
      that are strong, exceed yours, that I saw'
     */
    private static IReadOnlyList<Word> Phrase(Speech speech, NounPhrase phrase, Portion? portion, Case @case, Localization localization)
    {
        var (plain, comparing, denial) = ComparedByClause(speech, phrase) ?? (phrase, null, null);
        var compared = Relativized(speech, plain, comparing, Headed(speech, plain, portion, @case, localization));
        return [.. Relativized(speech, plain, plain.Relative, compared), .. denial is { } denied ? Words(speech, denied).Words : []];
    }

    //a noun phrase's words without its relative clause
    private static IReadOnlyList<Word> Headed(Speech speech, NounPhrase phrase, Portion? portion, Case @case, Localization localization)
    {
        var nouns = speech.Language.Paradigms.Nouns;
        return phrase.Head switch
        {
            IndefinitePronoun pronoun => Indefinite(speech, pronoun, @case, localization),
            Noun noun => Possessed(speech, noun, Determined(speech, noun, Honorific(speech, phrase, LexemeOf(speech, noun),
                Compounded(speech, noun, Modified(speech, noun, GrammemeFallback.Features(nouns, [Agreement.NumberOf(speech, noun), @case, localization]), portion))))),
            //a name is one particular person or place, so it's singular, and takes no article
            Name name => Named(name, LexemeOf(speech, name)),
        };
        IReadOnlyList<Word> Named(Name name, Lexeme said) => Honorific(speech, phrase, said,
            nouns.Inflect(said, nouns.ClassOf(said.Stem, speech.Language.GenderOf(name)), GrammemeFallback.Features(nouns, [Number.Singular, @case, localization])));
    }

    //a word inflected as a noun that has no gender of its own, as a demonstrative or a question word has none
    private static IReadOnlyList<Word> Declined(Paradigm nouns, Lexeme word, IReadOnlyList<Grammeme> features) => nouns.Inflect(word, nouns.ClassOf(word.Stem, null), features);

    /*
      a pronoun's words with its reflexive adjunct right after the pronoun, inside its case: an affix
      next to its root, as Japanese kare-jishin-o 'he-REFL-ACC' has it, or a word leaning on it
     */
    private static IReadOnlyList<Word> Adjoined(IReadOnlyList<Word> words, Exponent adjunct)
    {
        var at = Exponent.Host(words);
        return adjunct switch
        {
            Bound bound => [.. words.Take(at), bound.On(words[at], Reach.Root), .. words.Skip(at + 1)],
            Free free => [.. words.Take(at + 1), Word.Marker(free.Particle, Lean.Back), .. words.Skip(at + 1)],
        };
    }

    //the word a pronoun is said with: a polite 'you' to a hearer the language honors, an honored 'he' for
    //someone it honors, a humble 'I' to a hearer it honors, and otherwise the plain one
    private static Lexeme FormOf(Speech speech, Pronoun pronoun) =>
        Agreement.PoliteFor(speech, pronoun) is { } polite ? polite.For(pronoun.Number)
        : Agreement.HonoredFor(speech, pronoun) is { } honored ? honored.For(pronoun.Number)
        : Agreement.HumbleFor(speech, pronoun) is { } humble ? humble.For(pronoun.Number)
        : speech.Language.Pronouns.For(pronoun.Form);

    /*
      an honored person's noun with its mark: an affix next to its root, inside its case, as Korean
      seonsaeng-nim-i 'teacher-HON-NOM' has it, or a title beside it, inside its determiners, as Thai
      khun Somchai and Burmese U Aung have one before a name. Who's called is honored as the hearer
      stands, so a call takes it too
     */
    private static IReadOnlyList<Word> Honorific(Speech speech, NounPhrase phrase, Lexeme noun, IReadOnlyList<Word> words)
    {
        var marker = speech.Language.Politeness.Honoring.Noun;
        if (marker.Value is NounHonorific.None || !Agreement.Honors(speech, phrase.Regard))
        {
            return words;
        }
        var at = words.ToList().FindIndex(w => w.Realizes(noun.Root));
        return marker switch
        {
            Bound bound => [.. words.Take(at), bound.On(words[at], Reach.Root), .. words.Skip(at + 1)],
            NounHonorific.Title { Side: Side.Before } title => [.. words.Take(at), Word.Marker(title.Particle, Lean.Forward), .. words.Skip(at)],
            NounHonorific.Title title => [.. words.Take(at + 1), Word.Marker(title.Particle, Lean.Back), .. words.Skip(at + 1)],
            NounHonorific.None => words,
        };
    }

    /*
      an indefinite pronoun, as the language makes one of its kind: a word of its own; the question
      word for its kind with its series' marker, which goes on it as a demonstrative goes on a noun,
      inside its case, as in Japanese dare-ka-ni 'who-INDF-DAT'; or the noun for its kind with its
      series' quantifier, as 'some person'. Each inflects as a singular noun
     */
    private static IReadOnlyList<Word> Indefinite(Speech speech, IndefinitePronoun pronoun, Case @case, Localization localization)
    {
        var indefinites = speech.Language.Indefinites;
        var nouns = speech.Language.Paradigms.Nouns;
        var features = GrammemeFallback.Features(nouns, [Number.Singular, @case, localization]);
        IReadOnlyList<Word> Marked(Exponent marker)
        {
            var word = speech.Language.Questions.Words[Indefinites.QuestionWordFor(pronoun.Kind)];
            return Articles.Mark(Declined(nouns, word, features), word.Root, marker.Marker, marker.Position);
        }
        return indefinites.SourceOf(pronoun.Kind) switch
        {
            IndefiniteSource.Special special => Declined(nouns, special.Words[(pronoun.Series, pronoun.Kind)], features),
            IndefiniteSource.Interrogative interrogative => Marked(interrogative.Markers[pronoun.Series]),
            IndefiniteSource.GenericNoun => Modified(speech, pronoun.AsNoun, features, null),
        };
    }

    /*
      a noun phrase's words with its article and demonstrative, agreeing with the noun's gender and
      with how many things there are. A demonstrative makes the phrase definite, so it takes the
      definite article only where the language keeps one beside a demonstrative, outside the article.
      A possessor takes the article's place, as English's does, so 'my dog' has none. 'Some', 'no'
      and 'every' take its place too, and Modified says them
     */
    private static IReadOnlyList<Word> Determined(Speech speech, Noun noun, IReadOnlyList<Word> words)
    {
        var lexeme = speech.Language.NounFor(noun.Meaning);
        var gender = speech.Language.GenderOf(noun.Meaning);
        IReadOnlyList<Word> Article(Definiteness? definiteness) => speech.Language.Articles.Apply(words, lexeme.Root, definiteness, noun.Number, gender);
        return noun.Determination switch
        {
            Determination.Indefinite => Article(Definiteness.Indefinite),
            Determination.Definite { Distance: { } distance } =>
                speech.Language.Demonstratives.Apply(Article(speech.Language.Articles.WithDemonstrative ? Definiteness.Definite : null), lexeme.Root, distance, noun.Number, gender),
            Determination.Definite when noun.Possessor.HasValue => Article(null),
            Determination.Definite => Article(Definiteness.Definite),
            Determination.Bare or Determination.Some or Determination.No or Determination.Every => Article(null),
        };
    }

    /*
      each part in the case, with the language's 'and' or 'or' between each two, or for 'and' in a
      language whose 'and' is 'with', every part after the first marked as a companion. An adposition
      for the whole is said once, outside it all
     */
    private static IReadOnlyList<Word> Joined(Speech speech, Coordination coordination, Case @case, Localization localization)
    {
        var conjunctions = speech.Language.Conjunctions;
        var parts = coordination.Items.Select(item => Inflect(speech, item, @case, localization)).ToList();
        return (coordination.Conjunction, conjunctions.NounAnd.Value) switch
        {
            (Conjunction.Or, _) => Join(parts, conjunctions.Or),
            (Conjunction.And, NounAnd.With) => [.. parts[0], .. coordination.Items.Skip(1).SelectMany(item => Marked(speech, item, Role.Companion))],
            (Conjunction.And, NounAnd.Own and) => Join(parts, and.Word),
            (Conjunction.And, _) => Join(parts, null),
            _ => throw new ArgumentException("Only 'and' and 'or' join noun phrases.", nameof(coordination)),
        };
    }

    /*
      a phrase with its possessor, if it has one, before or after it all, as the language puts them.
      The possessor takes the possessive role's case or adposition where the language marks it, and
      is plain otherwise. Where the language marks the possessed noun, the noun takes an affix
      agreeing with the possessor, and where it marks only that, the affix is all a pronoun possessor
      needs, as in Hungarian ház-am 'my house'
     */
    private static IReadOnlyList<Word> Possessed(Speech speech, Noun noun, IReadOnlyList<Word> words)
    {
        if (!noun.Possessor.HasValue)
        {
            return words;
        }
        var possessor = noun.Possessor.GetValueOrDefault();
        var possession = speech.Language.Possession;
        List<Word> possessed = [.. words];
        if (possession.Agreement is { } agreement)
        {
            var root = speech.Language.NounFor(noun.Meaning).Root;
            var at = possessed.FindIndex(w => w.Realizes(root));
            var (person, number) = Agreement.AgreementOf(speech, possessor);
            possessed[at] = agreement.Agree(possessed[at], person, number);
        }
        if (!possession.MarksPossessor && possession.MarksPossessed && possessor.Value is Pronoun)
        {
            return possessed;
        }
        var owner = possession.MarksPossessor ? Marked(speech, possessor, Role.Possessor) : Inflect(speech, possessor, Citation(speech), Localization.None);
        return possession.PossessorFirst ? [.. owner, .. possessed] : [.. possessed, .. owner];
    }

    /*
      a compound said as a phrase: its head with the noun that modifies it said as a possessor, right
      beside the head, inside its adjectives, as French tour de guet 'tower of watch' and Turkish göz
      doktor-u 'eye doctor-3SG.POSS' have it. Where the language marks the possessed noun, the head
      agrees with its modifier as third person singular, unless the phrase has a possessor of its own,
      whom it agrees with instead, as in Turkish benim göz doktor-um 'my eye doctor-1SG', and the
      modifier is plain, as göz is
     */
    private static IReadOnlyList<Word> Compounded(Speech speech, Noun noun, IReadOnlyList<Word> words)
    {
        if (speech.Language.PhraseModifier(noun.Meaning) is not { } meaning)
        {
            return words;
        }
        var possession = speech.Language.Possession;
        List<Word> compound = [.. words];
        var root = speech.Language.NounFor(noun.Meaning).Root;
        var at = compound.FindIndex(w => w.Realizes(root));
        Argument modifier = new NounPhrase(new Noun(meaning, [], null, new Determination.Bare(Number.Singular), null), null, new Unregarded());
        IReadOnlyList<Word> said;
        if (possession.Agreement is { } agreement)
        {
            if (!noun.Possessor.HasValue)
            {
                compound[at] = agreement.Agree(compound[at], Person.Third, Number.Singular);
            }
            said = Inflect(speech, modifier, Citation(speech), Localization.None);
        }
        else
        {
            said = possession.MarksPossessor ? Marked(speech, modifier, Role.Possessor) : Inflect(speech, modifier, Citation(speech), Localization.None);
        }
        compound.InsertRange(possession.PossessorFirst ? at : at + 1, said);
        return compound;
    }

    //the quantifier word a determination says beside its noun: 'some', 'no' or 'every', or its amount's 'many' or 'few'
    private static Quantifier? QuantifierOf(Determination determination) => determination switch
    {
        Determination.Some => Quantifier.Some,
        Determination.No => Quantifier.No,
        Determination.Every => Quantifier.Every,
        Determination.Bare bare => QuantifierOf(bare.Amount),
        Determination.Definite definite => QuantifierOf(definite.Amount),
        Determination.Indefinite => null,
    };

    private static Quantifier? QuantifierOf(Amount amount) => amount switch
    {
        Many => Quantifier.Many,
        Few => Quantifier.Few,
        Number or Cardinal => null,
    };

    private static IReadOnlyList<Word> QuantifierWord(Speech speech, Quantifier quantifier) => [new Word([speech.Language.Indefinites.Quantifiers[quantifier].Root])];

    private static IReadOnlyList<Word> Numeral(Speech speech, Cardinal cardinal) => [.. speech.Language.Numerals.Say(cardinal.Count).Select(n => new Word([n.Root]))];

    //a partitive's portion: its numeral or its quantifier word, 'each' being every's
    private static IReadOnlyList<Word> PortionWords(Speech speech, Portion portion) => portion switch
    {
        Cardinal cardinal => Numeral(speech, cardinal),
        Many => QuantifierWord(speech, Quantifier.Many),
        Few => QuantifierWord(speech, Quantifier.Few),
        Portion.Some => QuantifierWord(speech, Quantifier.Some),
        Portion.No => QuantifierWord(speech, Quantifier.No),
        Portion.Every => QuantifierWord(speech, Quantifier.Every),
        Portion.All => QuantifierWord(speech, Quantifier.All),
        Portion.Most => QuantifierWord(speech, Quantifier.Most),
    };

    /*
      the noun's words with its adjectives placed around it: after the noun in a language whose noun
      phrases are head-initial, before it in one whose are head-final, nearest the noun as
      ModifierOrder says.
      A numeral goes outside them, before or after, as the language puts numerals, so that 'three big
      wolves' is either three big wolf or wolf big three. An ordinal goes like the outermost
      adjective, inside the numeral, as in 'the first three big wolves', but never agrees, even where
      adjectives do. A quantifier goes outside the numeral, before or after as the language puts
      quantifiers, as in 'some wolves' and 'many wolves', and doesn't agree either. A partitive's
      portion goes outside that, as in 'all three wolves' and 'most of the wolves'. The noun's
      particles stay outside it all
     */
    private static IReadOnlyList<Word> Modified(Speech speech, Noun noun, IReadOnlyList<Grammeme> features, Portion? portion)
    {
        var nounLexeme = speech.Language.NounFor(noun.Meaning);
        var inflected = speech.Language.Paradigms.Nouns.Inflect(nounLexeme, speech.Language.DeclensionOf(noun.Meaning), features);
        var amount = noun.Determination.Amount;
        //innermost first: the determination's quantifier, then the portion
        List<IReadOnlyList<Word>> quantifiers = [];
        if (QuantifierOf(noun.Determination) is { } quantifier)
        {
            quantifiers.Add(QuantifierWord(speech, quantifier));
        }
        if (portion is { } part)
        {
            quantifiers.Add(PortionWords(speech, part));
        }
        if (noun.Adjectives.Count == 0 && amount is not { Value: Cardinal } && noun.Ordinal is null && quantifiers.Count == 0)
        {
            return inflected;
        }
        var main = inflected.ToList().FindIndex(w => w.Root is not null);
        var head = inflected[main];
        var agreement = speech.Language.AdjectiveAgreement;

        var headFirst = speech.Language.WordOrder.NounPhraseDirectionality == HeadDirectionality.Initial;
        //written in English order, which is outermost first before the noun, and so mirrored after
        //it where the language mirrors them
        var written = headFirst && speech.Language.WordOrder.MirrorsAdjectives ? noun.Adjectives.Reverse() : noun.Adjectives;
        var adjectives = written.SelectMany(a =>
        {
            var lexeme = speech.Language.WordCoiner.Adjective(a.Meaning);
            return Graded(speech, [agreement == AdjectiveAgreement.Agreement
                ? Agreement.AgreeingAdjective(speech, lexeme, features, speech.Language.GenderOf(noun.Meaning))
                : new Word([lexeme.Root])], lexeme.Root, a);
        }).ToList();

        IReadOnlyList<Word> ordinal = noun.Ordinal is { } nth ? speech.Language.Numerals.SayOrdinal(nth) : [];
        List<Word> words = headFirst ? [head, .. adjectives, .. ordinal] : [.. ordinal, .. adjectives, head];
        var at = headFirst ? 0 : words.Count - 1;
        if (amount is { Value: Cardinal cardinal })
        {
            var numeral = Numeral(speech, cardinal);
            words = speech.Language.Numerals.BeforeNoun ? [.. numeral, .. words] : [.. words, .. numeral];
            at += speech.Language.Numerals.BeforeNoun ? numeral.Count : 0;
        }
        if (quantifiers.Count > 0)
        {
            //the outermost is said farthest from the noun, on whichever side
            var before = speech.Language.Indefinites.QuantifiersBeforeNoun;
            List<Word> said = [.. (before ? Enumerable.Reverse(quantifiers) : quantifiers).SelectMany(q => q)];
            words = before ? [.. said, .. words] : [.. words, .. said];
            at += before ? said.Count : 0;
        }
        if (agreement == AdjectiveAgreement.Phrasal)
        {
            //the noun's affixes move to the edges of the phrase, and its stem stays
            var stem = head.Stem;
            var prefixes = head.Morphemes.Take(stem.Start.Value).ToList();
            var suffixes = head.Morphemes.Skip(stem.End.Value).ToList();
            words[at] = head with { Morphemes = [.. head.Morphemes.Take(stem)] };
            words[0] = words[0] with { Morphemes = [.. prefixes, .. words[0].Morphemes] };
            words[^1] = words[^1] with { Morphemes = [.. words[^1].Morphemes, .. suffixes] };
        }
        return [.. inflected.Take(main), .. WithStandards(speech, words, noun.Adjectives.SelectMany(Standards)), .. inflected.Skip(main + 1)];
    }

    //the case a noun takes for a role, which is the plain citation case where the role has none
    private static Case CaseFor(Speech speech, RoleMarker marker) => marker.Case ?? Citation(speech);

    //the plain case a noun is cited in
    private static Case Citation(Speech speech) => speech.Language.MorphosyntacticAlignment switch
    {
        MorphosyntacticAlignment.NominativeAccusative => Case.Nominative,
        MorphosyntacticAlignment.ErgativeAbsolutive => Case.Absolutive,
        MorphosyntacticAlignment.None => Case.Direct,
        var alignment => throw new InvalidOperationException($"{alignment} isn't an alignment."),
    };
}
