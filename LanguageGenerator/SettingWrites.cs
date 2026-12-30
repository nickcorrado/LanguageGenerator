namespace LanguageGenerator;

/// <summary>
/// How a morphosyntax setting's value is written into what its stage drew, where no draw gave it.
/// These stages coin their markers along with what they decide, so a write reuses the forms the
/// draw already has, as a negative particle's form becomes a prefix's. A value that needs a form
/// where the draw has none, as a passive where it drew none, can't be written; but every such value
/// is drawn at least 2% of the time, so redrawing gives it long before the limit, and where no draw
/// meets the whole spec, the draw that's kept is one whose missing values can all be written. A
/// stage whose values coin their forms in separate parts, as politeness and the aspects do, takes a
/// missing value with its part from another draw instead (see Part), so those values aren't written
/// here, and a spec fixing several of them needs each drawn now and then, not all in one draw.
/// </summary>
internal static class SettingWrites
{
    //an inventory with a sound added where its rank puts it, or taken away
    public static IReadOnlyList<T> WithSound<T>(IReadOnlyList<T> inventory, T sound, bool on) where T : Phoneme =>
        !on ? [.. inventory.Where(p => p != sound)]
        : inventory.Contains(sound) ? inventory
        : [.. inventory.TakeWhile(p => p.Rank <= sound.Rank), sound, .. inventory.SkipWhile(p => p.Rank <= sound.Rank)];

    //an inventory cut to its commonest sounds, or with the commonest of the rest added, as they rank
    public static IReadOnlyList<T> WithCount<T>(IReadOnlyList<T> inventory, IReadOnlyList<T> all, int count) where T : Phoneme =>
        inventory.Count >= count ? [.. inventory.Take(count)]
        : all.Except(inventory).OrderBy(p => p.Rank).Take(count - inventory.Count).Aggregate(inventory, (added, sound) => WithSound(added, sound, true));

    //a language's changes with one added or taken away, kept in the order changes apply
    public static IReadOnlyList<SoundChange> WithChange(IReadOnlyList<SoundChange> changes, IReadOnlyList<SoundChange> order, SoundChange change, bool on) =>
        [.. order.Where(c => c == change ? on : changes.Contains(c))];

    //which of a set of changes, at most one of which a language has, it has
    public static TKind ChangeKindOf<TKind>(IReadOnlyList<SoundChange> changes, IReadOnlyList<(TKind Kind, SoundChange? Change)> kinds) =>
        kinds.FirstOrDefault(k => k.Change is { } change && changes.Contains(change)) is { Change: not null } found ? found.Kind : kinds.Single(k => k.Change is null).Kind;

    public static IReadOnlyList<SoundChange> WithChangeKind<TKind>(IReadOnlyList<SoundChange> changes, IReadOnlyList<SoundChange> order,
        IReadOnlyList<(TKind Kind, SoundChange? Change)> kinds, TKind kind) where TKind : notnull =>
        [.. order.Where(c => kinds.FirstOrDefault(k => k.Change == c) is { Change: not null } k ? k.Kind.Equals(kind) : changes.Contains(c))];

    //a setting whose values each need forms a draw may not have, so it's only ever drawn
    public static Func<T, TValue, T> Unwritable<T, TValue>(string value) => (_, _) => throw NoForm(value);

    public static NounNumber NounNumberOf(NounTemplate nouns) => nouns.Template.Categories.FirstOrDefault(c => c.Is<Number>())?.Values.Count switch
    {
        null => NounNumber.None,
        2 => NounNumber.SingularPlural,
        _ => NounNumber.SingularDualPlural,
    };

    public static Tenses TensesOf(VerbTemplate verbs) => verbs.Template.Categories.FirstOrDefault(c => c.Is<Tense>())?.Values.Count switch
    {
        null => Tenses.None,
        2 => Tenses.PresentPast,
        _ => Tenses.PresentPastFuture,
    };

    public static NounStems NounStemsOf(StemSpace nouns) => nouns.Slots.Any(s => s.Values.Contains(Number.Plural)) ? NounStems.Plural : NounStems.None;

    public static VerbStems VerbStemsOf(StemSpace verbs) =>
        (verbs.Slots.Any(s => s.Values.Contains(Tense.Past)), verbs.Slots.Any(s => s.Values.Contains(Viewpoint.Perfective))) switch
        {
            (false, false) => VerbStems.None,
            (true, false) => VerbStems.Tense,
            (false, true) => VerbStems.Aspect,
            (true, true) => VerbStems.TenseAndAspect,
        };

    public static PronounSystem WithDropsSubjects(PronounSystem drawn, bool drops) => new()
    {
        FirstPersonPlural = drawn.FirstPersonPlural,
        GenderedPronouns = drawn.GenderedPronouns,
        Genders = drawn.Genders,
        Forms = drawn.Forms,
        Paradigm = drawn.Paradigm,
        DropsSubjects = drops,
    };

    public static Predication WithLocationalCopula(Predication drawn, bool has) =>
        has ? (drawn.LocationalCopula is not null ? drawn : throw NoForm("A locational copula")) : drawn with { LocationalCopula = null };

    /*
      'have' takes what's said to be as its object, so it never agrees with it or has it in the
      subject's place, and a draw that does can't have 'have' written in. Another verb written over
      'have' keeps what's said to be where 'have' put it. A word of its own needs its form
     */
    public static Existential WithExistentialVerb(Existential drawn, ExistentialVerbKind kind) => kind switch
    {
        ExistentialVerbKind.Locational => drawn with { Verb = new ExistentialVerb.Locational(drawn.Verb.Pivot) },
        ExistentialVerbKind.Have => drawn with
        {
            Verb = drawn.Verb.Pivot switch
            {
                ExistentialPivot.Subject => throw Unfit("'have' as the existential", "what's said to be is its subject"),
                ExistentialPivot.Demoted { Agrees: true } => throw Unfit("'have' as the existential", "the existential agrees with what's said to be"),
                ExistentialPivot.Demoted demoted => new ExistentialVerb.Have(demoted.Subject),
            },
        },
        ExistentialVerbKind.Own => drawn.Verb.Value is ExistentialVerb.Own ? drawn : throw NoForm("An existential word of its own"),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    //what's said to be in the subject's place is agreed with, as any subject is, and what's put there instead keeps the verb's agreement
    public static Existential WithExistentialSubject(Existential drawn, ExistentialSubjectKind kind) => drawn with
    {
        Verb = (drawn.Verb, Existential.SubjectFor(kind)) switch
        {
            (ExistentialVerb.Have, null) => throw Unfit("What's said to be in the subject's place", "the existential is 'have'"),
            (ExistentialVerb.Have have, { } subject) => (ExistentialVerb)(have with { Subject = subject }),
            (var verb, null) => verb.Pivot.Agrees ? WithPivot(verb, new ExistentialPivot.Subject()) : throw Unfit("What's said to be in the subject's place", "the existential doesn't agree with it"),
            (var verb, { } subject) => WithPivot(verb, new ExistentialPivot.Demoted(subject, verb.Pivot.Agrees)),
        },
    };

    public static Existential WithExistentialAgreement(Existential drawn, bool agrees) => drawn with
    {
        Verb = drawn.Verb switch
        {
            ExistentialVerb.Have when agrees => throw Unfit("An existential that agrees", "the existential is 'have'"),
            ExistentialVerb.Have have => have,
            ExistentialVerb.Locational or ExistentialVerb.Own => drawn.Verb.Pivot switch
            {
                ExistentialPivot.Subject when !agrees => throw Unfit("An existential that doesn't agree", "what's said to be is in the subject's place"),
                ExistentialPivot.Subject => drawn.Verb,
                ExistentialPivot.Demoted demoted => WithPivot(drawn.Verb, demoted with { Agrees = agrees }),
            },
        },
    };

    private static ExistentialVerb WithPivot(ExistentialVerb verb, ExistentialPivot pivot) => verb switch
    {
        ExistentialVerb.Locational => new ExistentialVerb.Locational(pivot),
        ExistentialVerb.Own own => own with { Pivot = pivot },
        ExistentialVerb.Have => throw new ArgumentException("'have' takes what's said to be as its object.", nameof(verb)),
    };

    private static bool IsAffix(Article article) => article.Position is ExponentPosition.Prefix or ExponentPosition.Suffix;

    public static DefiniteArticleKind DefiniteOf(Articles articles) => articles.Definite switch
    {
        null => DefiniteArticleKind.None,
        { Value: DefiniteArticle.Demonstrative } => DefiniteArticleKind.Demonstrative,
        { Value: DefiniteArticle.Own own } => IsAffix(own.Article) ? DefiniteArticleKind.Affix : DefiniteArticleKind.Word,
    };

    public static IndefiniteArticleKind IndefiniteOf(Articles articles) => articles.Indefinite switch
    {
        null => IndefiniteArticleKind.None,
        var article when IsAffix(article) => IndefiniteArticleKind.Affix,
        var article when article.Forms.Values.Any(m => m.Value is Root) => IndefiniteArticleKind.One,
        _ => IndefiniteArticleKind.Word,
    };

    //an article can be taken away, but one of another kind needs forms where it goes
    public static Articles WithDefinite(Articles drawn, DefiniteArticleKind kind) =>
        kind == DefiniteOf(drawn) ? drawn : kind == DefiniteArticleKind.None ? drawn with { Definite = null } : throw NoForm($"A definite article that's a {kind}");

    public static Articles WithIndefinite(Articles drawn, IndefiniteArticleKind kind) =>
        kind == IndefiniteOf(drawn) ? drawn : kind == IndefiniteArticleKind.None ? drawn with { Indefinite = null } : throw NoForm($"An indefinite article that's {kind}");

    //an article stops agreeing in gender by keeping its first gender's forms for every noun
    public static Articles WithArticleGenderAgreement(Articles drawn, bool agrees)
    {
        static Article Ungendered(Article article)
        {
            if (!article.AgreesInGender)
            {
                return article;
            }
            var first = article.Forms.Keys.First().Gender;
            return article with
            {
                Forms = article.Forms.Where(f => f.Key.Gender == first).ToDictionary(f => ((Gender?)null, f.Key.Number), f => f.Value switch
                {
                    Affix a => (Morpheme)(a with { Grammemes = [.. a.Grammemes.Where(g => g is not Gender)] }),
                    Particle p => new Particle(p.Form, [.. p.Grammemes.Where(g => g is not Gender)]),
                    Root or Modifier or Reduplicant => f.Value,
                }),
            };
        }
        var agreesNow = drawn.Definite?.Article.AgreesInGender == true || drawn.Indefinite?.AgreesInGender == true;
        return agrees == agreesNow ? drawn
            : agrees ? throw NoForm("An article agreeing in gender")
            : drawn with
            {
                Definite = drawn.Definite switch
                {
                    null => null,
                    { Value: DefiniteArticle.Own own } => own with { Article = Ungendered(own.Article) },
                    { Value: DefiniteArticle.Demonstrative demonstrative } => demonstrative with { Article = Ungendered(demonstrative.Article) },
                },
                Indefinite = drawn.Indefinite is { } indefinite ? Ungendered(indefinite) : null,
            };
    }

    //only an article of its own can stay beside a demonstrative, and one that's the demonstrative never does
    public static Articles WithArticleWithDemonstrative(Articles drawn, bool with) => drawn.Definite switch
    {
        { Value: DefiniteArticle.Own own } => drawn with { Definite = own with { WithDemonstrative = with } },
        _ when !with => drawn,
        _ => throw Unfit("A definite article beside a demonstrative", "there's no definite article of its own"),
    };

    /*
      a demonstrative moves between a word and an affix keeping its forms, which are a syllable
      either way, and an affix can't stand alone, so its pronouns need stems of their own, and a
      draw without them is passed over
     */
    public static Demonstratives WithDemonstrativePosition(Demonstratives drawn, ExponentPosition position)
    {
        var affix = position is ExponentPosition.Prefix or ExponentPosition.Suffix;
        return drawn with
        {
            Position = position,
            Forms = drawn.Forms.ToDictionary(f => f.Key, f => affix ? (Morpheme)new Affix(f.Value.Form, Glosses(f.Value), AccentOf(f.Value)) : new Particle(f.Value.Form, Glosses(f.Value))),
            Pronouns = affix && drawn.Pronouns.Value is PronominalDemonstratives.Shared ? throw NoForm("A demonstrative affix, whose pronouns need stems of their own") : drawn.Pronouns,
        };

        static IReadOnlyList<Grammeme> Glosses(Morpheme m) => m.Value switch
        {
            Affix a => a.Grammemes,
            Particle p => p.Grammemes,
            _ => throw new ArgumentException("A demonstrative is an affix or a word.", nameof(m)),
        };
    }

    //a demonstrative's pronouns and words for places are what was drawn, as each has its own words or none
    public static Demonstratives WithOwnStems(Demonstratives drawn, bool own) => own == drawn.Pronouns.Value is PronominalDemonstratives.Own ? drawn
        : throw NoForm(own ? "Demonstrative pronouns with stems of their own" : "Demonstrative pronouns that are the words beside a noun");

    public static Demonstratives WithPlacesFromDemonstratives(Demonstratives drawn, bool from) => from ? drawn with { Places = new PlaceDemonstratives.Shared() }
        : drawn.Places.Value is PlaceDemonstratives.Own ? drawn : throw NoForm("Words of their own for 'here' and 'there'");

    //a demonstrative stops agreeing in gender by keeping its first gender's forms for every noun,
    //which are the forms its pronouns' stems were taken from
    public static Demonstratives WithDemonstrativeGenderAgreement(Demonstratives drawn, bool agrees)
    {
        if (agrees == drawn.AgreesInGender)
        {
            return drawn;
        }
        if (agrees)
        {
            throw NoForm("A demonstrative agreeing in gender");
        }
        var first = drawn.Forms.Keys.First().Gender;
        return drawn with
        {
            Forms = drawn.Forms.Where(f => f.Key.Gender == first).ToDictionary(f => (f.Key.Distance, (Gender?)null, f.Key.Number), f => f.Value switch
            {
                Affix a => (Morpheme)(a with { Grammemes = [.. a.Grammemes.Where(g => g is not Gender)] }),
                Particle p => new Particle(p.Form, [.. p.Grammemes.Where(g => g is not Gender)]),
                Root or Modifier or Reduplicant => f.Value,
            }),
        };
    }

    public static ImperativeKind ImperativesOf(Commands commands) => commands.Imperatives switch
    {
        Imperatives.None => ImperativeKind.None,
        Imperatives.Own own => own.Forms switch
        {
            ImperativeForms.SingularOnly => ImperativeKind.SingularOnly,
            ImperativeForms.PluralOnly => ImperativeKind.PluralOnly,
            ImperativeForms.OneForBoth => ImperativeKind.OneForBoth,
            ImperativeForms.SingularAndPlural => ImperativeKind.SingularAndPlural,
        },
    };

    //an imperative written in reuses the form of one the draw has, glossed for its new numbers, though
    //a plural of its own always has a form, and two imperatives need two
    public static Commands WithImperatives(Commands drawn, ImperativeKind kind)
    {
        if (ImperativesOf(drawn) == kind)
        {
            return drawn;
        }
        static ImperativeMarker Glossed(ImperativeMarker marker, params Grammeme[] values) => marker switch
        {
            ImperativeMarker.BareStem => new ImperativeMarker.BareStem(values),
            Exponent exponent => exponent switch
            {
                Bound b => (Exponent)(b with { Affix = b.Affix with { Grammemes = values } }),
                Free f => (Exponent)(f with { Particle = new Particle(f.Particle.Form, values) }),
            },
        };
        if (kind == ImperativeKind.None)
        {
            return drawn with { Imperatives = new Imperatives.None() };
        }
        if (drawn.Imperatives.Value is not Imperatives.Own own)
        {
            throw NoForm($"An imperative for {kind}");
        }
        var (singular, plural) = (own.Forms.Singular, own.Forms.Plural);
        var any = (singular ?? plural)!.Value;
        ImperativeMarker? sounded = plural is { Value: Exponent } ? plural : singular is { Value: Exponent } ? singular : null;
        ImperativeForms forms = kind switch
        {
            ImperativeKind.SingularOnly => new ImperativeForms.SingularOnly(Glossed(any, Mood.Imperative, Number.Singular)),
            ImperativeKind.PluralOnly => new ImperativeForms.PluralOnly(Glossed(sounded ?? throw NoForm("An imperative for only the plural"), Mood.Imperative, Number.Plural)),
            ImperativeKind.OneForBoth => new ImperativeForms.OneForBoth(Glossed(any, Mood.Imperative)),
            ImperativeKind.SingularAndPlural => throw NoForm("An imperative for each number"),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };
        return drawn with { Imperatives = own with { Forms = forms } };
    }

    public static Commands WithProhibitiveUsingImperative(Commands drawn, bool uses) => drawn.Imperatives switch
    {
        Imperatives.None => uses ? throw NoForm("A prohibitive using the imperative") : drawn,
        Imperatives.Own own => drawn with { Imperatives = own with { Forbids = uses } },
    };

    //honorific and humble verbs written in, from any draw, since their words are coined as they're needed
    public static Politeness WithHonorificVerbs(Politeness drawn, int count) =>
        drawn with { Honoring = drawn.Honoring with { Words = [.. Politeness.HonorificMeanings.Take(count)] } };

    public static Politeness WithHumbleVerbs(Politeness drawn, int count) =>
        drawn with { Humbling = drawn.Humbling with { Words = [.. Politeness.HumbleMeanings.Take(count)] } };

    public static HortativeForms HortativesOf(Commands commands) => commands.Hortatives switch
    {
        Hortatives.Markers => HortativeForms.LikeImperative,
        Hortatives.Particles => HortativeForms.WithParticle,
    };

    public static ClauseAnd ClauseAndOf(Conjunctions conjunctions) => conjunctions switch
    {
        { ClauseAnd: null } => ClauseAnd.Juxtaposition,
        { NounAnd.Value: NounAnd.Own word } when word.Word == conjunctions.ClauseAnd => ClauseAnd.SameAsNouns,
        _ => ClauseAnd.OwnWord,
    };

    //nouns joined by 'with' need no word; nouns joined otherwise take the clauses' word, or none
    //where clauses have none
    public static Conjunctions WithAndIsWith(Conjunctions drawn, bool with) =>
        (drawn.NounAnd.Value is NounAnd.With) == with ? drawn
        : with ? drawn with { NounAnd = new NounAnd.With() }
        : drawn with { NounAnd = drawn.ClauseAnd is { } word ? new NounAnd.Own(word) : new NounAnd.Juxtaposed() };

    //clauses set side by side take nouns along, unless they're joined by 'with'; clauses joined like
    //nouns take the nouns' word; and a word of their own needs one apart from the nouns'
    public static Conjunctions WithClauseAnd(Conjunctions drawn, ClauseAnd kind) => (kind, drawn.NounAnd.Value) switch
    {
        _ when ClauseAndOf(drawn) == kind => drawn,
        (ClauseAnd.Juxtaposition, NounAnd.With) => drawn with { ClauseAnd = null },
        (ClauseAnd.Juxtaposition, _) => drawn with { NounAnd = new NounAnd.Juxtaposed(), ClauseAnd = null },
        (ClauseAnd.SameAsNouns, NounAnd.Own word) => drawn with { ClauseAnd = word.Word },
        _ => throw NoForm($"Clauses joined {kind}"),
    };

    //a subordinator's region keeps its form in its new position, each subordinator with its own meaning
    private static Subordination WithRegion(Subordination subordination, Subordinator subordinator, Morpheme kept, ExponentPosition position)
    {
        var markers = new Dictionary<Subordinator, SubordinatorMarking>(subordination.Markers);
        foreach (var s in subordination.RegionOf(subordinator))
        {
            markers[s] = markers[s] with { Marker = Exponent.At(position, kept.Form, [Linkage.For(s)], AccentOf(kept)) };
        }
        return subordination with { Markers = markers };
    }

    public static Subordination WithSubordinatorPosition(Subordination drawn, Subordinator subordinator, ExponentPosition position) =>
        drawn.Markers[subordinator].Marker is var marker && marker.Position == position ? drawn : WithRegion(drawn, subordinator, marker.Marker, position);

    //joining two regions gives them the first one's marker; parting them would need a form for the second
    public static Subordination WithSubordinatorEdge(Subordination drawn, (Subordinator First, Subordinator Second) edge, bool joined)
    {
        if (drawn.Joined.Contains(edge) == joined)
        {
            return drawn;
        }
        if (!joined)
        {
            throw NoForm($"{edge.First} apart from {edge.Second}");
        }
        var kept = drawn.Markers[edge.First].Marker;
        var result = drawn with { Joined = [.. SubordinatorMap.Edges.Select(e => (e.First, e.Second)).Where(e => e == edge || drawn.Joined.Contains(e))] };
        return WithRegion(result, edge.First, kept.Marker, kept.Position);
    }

    /*
      a clause deranked always or only sometimes keeps the role it's marked like when it's made the
      other. A balanced one doesn't say what role it would have, or whether it would have one, so
      deranking it needs another draw
     */
    private static Balance WithKind(Balance drawn, BalanceKind kind) => drawn switch
    {
        Balance.Balanced when kind != BalanceKind.Balanced => throw Unfit("Deranking", "nothing says what the clause would be marked like"),
        Balance.Balanced or Balance.Deranked or Balance.Either => Balance.Of(kind, drawn.MarkedAs),
    };

    public static Subordination WithBalance(Subordination drawn, IReadOnlyList<Subordinator> subordinators, BalanceKind kind) =>
        drawn with { Markers = drawn.Markers.ToDictionary(m => m.Key, m => subordinators.Contains(m.Key) ? m.Value with { Balance = WithKind(m.Value.Balance, kind) } : m.Value) };

    public static ComplementMarking WithBalance(ComplementMarking drawn, BalanceKind kind) => drawn with { Balance = WithKind(drawn.Balance, kind) };

    /*
      a complementizer keeps its form in its new position. One that goes unsaid can't mark a
      quotation, which keeps the complementizer's word as a word of its own on the side it was on,
      as Ewe bé marks a quotation where it's no complementizer
     */
    public static Complementation WithComplementizer(Complementation drawn, ComplementKind kind, ComplementizerPosition position)
    {
        var marking = drawn.MarkingOf(kind);
        if (marking.Position == position)
        {
            return drawn;
        }
        /*
          a complementizer keeps its form wherever it goes. One said where the draw left it unsaid
          takes the other kind's, as Romance que serves both, or else the quotative word's, as words
          for 'say' so often become complementizers, and with neither the draw is passed over
         */
        var other = drawn.MarkingOf(kind == ComplementKind.Proposition ? ComplementKind.Event : ComplementKind.Proposition).Marker;
        var source = marking.Marker?.Marker ?? other?.Marker ?? (drawn.Quotative is { Value: Free word } ? (Morpheme?)word.Particle : null);
        var marker = position == ComplementizerPosition.None ? null
            : source is { } kept ? Complementation.Complementizer(kept.Form, position, AccentOf(kept))
            : throw NoForm($"A complementizer for {(kind == ComplementKind.Proposition ? "a proposition" : "an event")}");
        var written = kind == ComplementKind.Proposition ? drawn with { Proposition = marking with { Marker = marker } } : drawn with { Event = marking with { Marker = marker } };
        return kind == ComplementKind.Proposition && marker is null && drawn.QuotativeKind == QuotativeKind.Complementizer && marking.Marker is { } unsaid
            ? written with { Quotative = QuotativeWord(unsaid) }
            : written;
    }

    //a quotative word made from a complementizer, on its side of the clause
    private static Free QuotativeWord(Exponent complementizer) =>
        new(new Particle(complementizer.Marker.Form, [Linkage.Quotative]), complementizer.Value is Free { Side: Side.Before } ? Side.Before : Side.After);

    /*
      a quotation marked with the complementizer needs one that's said, so a proposition's unsaid one
      is said at the clause's start, as most are. A word of its own is the complementizer's, where the
      quotation was marked with that, on its side, and there's none to give it otherwise
     */
    public static Complementation WithQuotative(Complementation drawn, QuotativeKind kind)
    {
        if (drawn.QuotativeKind == kind)
        {
            return drawn;
        }
        var proposition = drawn.Proposition;
        return kind switch
        {
            QuotativeKind.None => drawn with { Quotative = null },
            QuotativeKind.Word when drawn.QuotativeKind == QuotativeKind.Complementizer && proposition.Marker is { } complementizer =>
                drawn with { Quotative = QuotativeWord(complementizer) },
            QuotativeKind.Word => throw NoForm("A quotative word"),
            //written before the quotative changes, so that a quotative word's form can be the complementizer's
            QuotativeKind.Complementizer when proposition.Position == ComplementizerPosition.None =>
                WithComplementizer(drawn, ComplementKind.Proposition, ComplementizerPosition.Initial) with { Quotative = new Quotative.Complementizer() },
            QuotativeKind.Complementizer => drawn with { Quotative = new Quotative.Complementizer() },
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };
    }

    //a relativizer keeps its form between an affix and a word; an affix made from a word is a suffix, as most are
    public static Relativization WithRelativizer(Relativization drawn, RelativizerKind kind) => drawn.RelativizerKind == kind ? drawn : drawn with
    {
        Relativizer = (kind, drawn.Relativizer?.Value) switch
        {
            (RelativizerKind.None, _) => null,
            (RelativizerKind.Affix, Particle p) => new Bound(new Affix(p.Form, [Linkage.Relative], AffixAccent.None), Side.After),
            (RelativizerKind.Particle, Bound b) => new Particle(b.Affix.Form, [Linkage.Relative]),
            (RelativizerKind.Affix or RelativizerKind.Particle, _) => throw NoForm($"A relativizer {kind.ToString().ToLowerInvariant()}"),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        },
    };

    //'want' keeps its marker's form and side between an affix and a word of its own; a verb has no form to give either
    public static Complementation WithDesiderative(Complementation drawn, DesiderativeKind kind) => drawn.DesiderativeKind == kind ? drawn : drawn with
    {
        Desiderative = kind switch
        {
            DesiderativeKind.Verb => null,
            DesiderativeKind.Affix => AsAffix(drawn.Desiderative, [Volition.Desiderative], "A desiderative affix"),
            DesiderativeKind.Particle => AsParticle(drawn.Desiderative, [Volition.Desiderative], "A desiderative particle"),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        },
    };


    //a value that doesn't go with another the draw has, which a draw without it may
    private static NoFormException Unfit(string value, string because) =>
        new($"{value} can't be written in, since {because} in what was drawn. Another draw gives it.");

    private static NoFormException NoForm(string value) =>
        new($"{value} can't be written in, since what was drawn has no form to reuse, and no draw gave it. A draw gives it at least 2% of the time, so this shouldn't happen.");

    private static IReadOnlyList<Grammeme> GrammemesOf(Morpheme morpheme) => morpheme.Value switch
    {
        Affix a => a.Grammemes,
        Particle p => p.Grammemes,
        _ => throw new ArgumentException("A marker is an affix or a particle.", nameof(morpheme)),
    };

    //each new marker takes the form of the drawn marker in its place, or of the last one, so a
    //double negation written over a single one has the same form twice
    public static Negation WithNegation(Negation drawn, NegationStrategy strategy)
    {
        var grammemes = GrammemesOf(drawn.Markers[0].Marker);
        var markers = drawn.Markers.Select(m => m.Marker).ToList();
        return new Negation(strategy, [.. Negation.PositionsFor(strategy).Select((position, i) =>
        {
            var kept = markers[Math.Min(i, markers.Count - 1)];
            return Exponent.At(position, kept.Form, grammemes, AccentOf(kept));
        })]);
    }

    /// <summary>The type ordinals are, as a spec names it.</summary>
    public static OrdinalType TypeOf(Ordinals ordinals) => ordinals switch
    {
        Ordinals.Cardinal => OrdinalType.Cardinal,
        Ordinals.FirstThenCardinal => OrdinalType.FirstThenCardinal,
        Ordinals.Derived => OrdinalType.Derived,
        Ordinals.FirstThenDerived => OrdinalType.FirstThenDerived,
        Ordinals.FirstSecondThenDerived => OrdinalType.FirstSecondThenDerived,
    };

    /// <summary>Which noun possession is marked on, as a spec names it.</summary>
    public static PossessiveMarking MarkingOf(Possession possession) => (possession.MarksPossessor, possession.MarksPossessed) switch
    {
        (true, false) => PossessiveMarking.Dependent,
        (false, true) => PossessiveMarking.Head,
        (true, true) => PossessiveMarking.Double,
        (false, false) => PossessiveMarking.None,
    };

    //marking the possessed noun needs the affixes it was drawn with, and marking only the possessor,
    //or nothing, has none
    public static Possession WithPossession(Possession drawn, PossessiveMarking marking) => marking switch
    {
        PossessiveMarking.Head or PossessiveMarking.Double when drawn.Agreement is null => throw NoForm($"{marking} possession"),
        PossessiveMarking.Head or PossessiveMarking.Double => drawn with { MarksPossessor = marking == PossessiveMarking.Double },
        PossessiveMarking.Dependent or PossessiveMarking.None => drawn with { MarksPossessor = marking == PossessiveMarking.Dependent, Agreement = null },
        _ => throw new ArgumentOutOfRangeException(nameof(marking), marking, null),
    };

    //the side of the possessed noun its affixes go on, which is a suffix's where it has none
    public static ExponentPosition PossessiveAffixesOf(Possession possession) =>
        possession.Agreement is { Side: Side.Before } ? ExponentPosition.Prefix : ExponentPosition.Suffix;

    public static Possession WithPossessiveAffixes(Possession drawn, ExponentPosition position) => (drawn.Agreement, position) switch
    {
        ({ } agreement, ExponentPosition.Prefix or ExponentPosition.Suffix) => drawn with { Agreement = agreement with { Side = position == ExponentPosition.Prefix ? Side.Before : Side.After } },
        (null, ExponentPosition.Suffix) => drawn,
        (null, ExponentPosition.Prefix) => throw NoForm("A possessive prefix"),
        _ => throw new ArgumentOutOfRangeException(nameof(position), position, null),
    };

    //a gender system's first gender has no marker, and the rest reuse the drawn markers' forms in
    //turn. Where nothing was drawn, as in an isolating language, the genders have no markers
    public static GenderSystem WithGenders(GenderSystem drawn, NounGenders genders)
    {
        var system = new GenderSystem
        {
            Genders = genders,
            Assignment = drawn.Assignment,
            Markers = null,
            VerbsAgree = genders != NounGenders.None && drawn.VerbsAgree,
        };
        if (drawn.Markers is null || genders == NounGenders.None)
        {
            return system;
        }
        List<Affix> kept = [.. drawn.Values.Skip(1).Select(g => drawn.Markers.Affixes[g])];
        return new GenderSystem
        {
            Genders = genders,
            Assignment = system.Assignment,
            Markers = new GenderMarkers(system.Values.Select((gender, i) => (gender, i)).ToDictionary(g => g.gender,
                g => g.i == 0 ? new Affix([], [g.gender], AffixAccent.None) : kept[(g.i - 1) % kept.Count] with { Grammemes = [g.gender] }), drawn.Markers.Side),
            VerbsAgree = system.VerbsAgree,
        };
    }

    public static GenderSystem WithAssignment(GenderSystem drawn, GenderAssignment assignment) => new()
    {
        Genders = drawn.Genders,
        Assignment = assignment,
        Markers = drawn.Markers,
        VerbsAgree = drawn.VerbsAgree,
    };

    public static PolarQuestion PolarQuestionOf(Questions questions) => questions.Polar switch
    {
        PolarQuestionMarking.ByParticle { Position: QuestionParticlePosition.Initial } => PolarQuestion.InitialParticle,
        PolarQuestionMarking.ByParticle { Position: QuestionParticlePosition.Final } => PolarQuestion.FinalParticle,
        PolarQuestionMarking.ByParticle => PolarQuestion.SecondParticle,
        PolarQuestionMarking.ByAffix { Marker.Side: Side.Before } => PolarQuestion.Prefix,
        PolarQuestionMarking.ByAffix => PolarQuestion.Suffix,
        PolarQuestionMarking.ByInversion => PolarQuestion.Inversion,
        PolarQuestionMarking.ByIntonation => PolarQuestion.Intonation,
    };

    public static Questions WithPolarQuestion(Questions drawn, PolarQuestion polar)
    {
        IReadOnlyList<Phoneme>? form = drawn.Polar switch
        {
            PolarQuestionMarking.ByParticle p => p.Marker.Form,
            PolarQuestionMarking.ByAffix a => a.Marker.Affix.Form,
            PolarQuestionMarking.ByInversion or PolarQuestionMarking.ByIntonation => null,
        };
        var accent = drawn.Polar.Value is PolarQuestionMarking.ByAffix { Marker.Affix: var marker } ? marker.Accent : AffixAccent.None;
        IReadOnlyList<Phoneme> Form() => form ?? throw NoForm($"{polar} for polar questions");
        PolarQuestionMarking marking = polar switch
        {
            PolarQuestion.InitialParticle => new PolarQuestionMarking.ByParticle(new Particle(Form(), [Mood.Interrogative]), QuestionParticlePosition.Initial),
            PolarQuestion.FinalParticle => new PolarQuestionMarking.ByParticle(new Particle(Form(), [Mood.Interrogative]), QuestionParticlePosition.Final),
            PolarQuestion.SecondParticle => new PolarQuestionMarking.ByParticle(new Particle(Form(), [Mood.Interrogative]), QuestionParticlePosition.Second),
            PolarQuestion.Prefix => new PolarQuestionMarking.ByAffix(new Bound(new Affix(Form(), [Mood.Interrogative], accent), Side.Before)),
            PolarQuestion.Suffix => new PolarQuestionMarking.ByAffix(new Bound(new Affix(Form(), [Mood.Interrogative], accent), Side.After)),
            PolarQuestion.Inversion => new PolarQuestionMarking.ByInversion(),
            PolarQuestion.Intonation => new PolarQuestionMarking.ByIntonation(),
            _ => throw new ArgumentOutOfRangeException(nameof(polar), polar, null),
        };
        return drawn with { Polar = marking };
    }

    public static ComparisonKind ComparisonKindOf(Comparison comparison) => comparison switch
    {
        Comparison.Locational => ComparisonKind.Locational,
        Comparison.Exceed => ComparisonKind.Exceed,
        Comparison.Conjoined => ComparisonKind.Conjoined,
        Comparison.Particle => ComparisonKind.Particle,
    };

    //a locational comparison marks the standard as a source, as most do; 'than' and 'exceed' can
    //only take each other's form
    public static Comparison WithComparison(Comparison drawn, ComparisonKind kind)
    {
        var root = drawn switch
        {
            Comparison.Particle p => p.Than.Root,
            Comparison.Exceed e => e.Verb.Root,
            Comparison.Locational or Comparison.Conjoined => null,
        };
        return kind switch
        {
            ComparisonKind.Locational => new Comparison.Locational(Role.Source),
            ComparisonKind.Conjoined => new Comparison.Conjoined(),
            ComparisonKind.Exceed => new Comparison.Exceed(new Lexeme(new Stem([(root ?? throw NoForm("Exceed comparison")) with { Meaning = "exceed" }]), PartOfSpeech.Verb, Irregularity.None)),
            ComparisonKind.Particle => drawn.Value is Comparison.Particle ? drawn
                : throw NoForm("Particle comparison"),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };
    }

    //a word written over an affix would need the side of the adjective it goes on, which only the
    //word order says, so only an affix can be written over a word
    public static DegreeMarking WithComparative(DegreeMarking drawn, MarkerKind kind) => (kind, drawn.Marker.Value) switch
    {
        (MarkerKind.Affix, Free word) => drawn with { Marker = new Bound(new Affix(word.Particle.Form, word.Particle.Grammemes, AffixAccent.None), Side.After) },
        (MarkerKind.Word, Bound) => throw NoForm("A comparative word"),
        (MarkerKind.Affix, Bound) or (MarkerKind.Word, Free) => drawn,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    public static Similative WithSimilative(Similative drawn, MarkerKind kind) => (kind, drawn.Value) switch
    {
        (MarkerKind.Affix, Similative.Word word) => new Similative.Affix(new Bound(new Affix(word.Like.Root.Form, [Case.Similative], AccentOf(word.Like.Root)), Side.After)),
        (MarkerKind.Word, Similative.Affix) => throw NoForm("A similative word"),
        (MarkerKind.Affix, Similative.Affix) or (MarkerKind.Word, Similative.Word) => drawn,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    public static Passive? WithPassive(Passive? drawn, bool has) => has ? drawn ?? throw NoForm("A passive") : null;

    //compounds as words are drawn with their linker, so only a draw that has them can keep them, and turn them around
    public static Compounds WithCompounds(Compounds drawn, CompoundForm form) => form switch
    {
        CompoundForm.ModifierHead => drawn is Compounds.Words words ? words with { ModifierFirst = true } : throw NoForm("Compounds as words"),
        CompoundForm.HeadModifier => drawn is Compounds.Words words ? words with { ModifierFirst = false } : throw NoForm("Compounds as words"),
        CompoundForm.Phrase => new Compounds.Phrases(),
        CompoundForm.Root => new Compounds.OwnRoots(),
        _ => throw new ArgumentOutOfRangeException(nameof(form), form, null),
    };

    public static Compounds WithLinker(Compounds drawn, bool has) =>
        has ? (drawn is Compounds.Words { Linker: not null } ? drawn : throw NoForm("A compound linker"))
        : drawn is Compounds.Words words ? words with { Linker = null } : drawn;

    //an affix is drawn, and a compound only where compounds are words, so only a draw that has one can keep it
    public static AgentNouns WithAgentNouns(AgentNouns drawn, AgentNounForm form) => form switch
    {
        AgentNounForm.Affix => drawn is AgentNouns.Affix ? drawn : throw NoForm("An agent affix"),
        AgentNounForm.Compound => drawn is AgentNouns.Compound ? drawn : throw NoForm("An agent compound"),
        AgentNounForm.Root => new AgentNouns.Own(),
        _ => throw new ArgumentOutOfRangeException(nameof(form), form, null),
    };

    //a language can't lose the marker of the side it leans toward marking
    public static Causatives WithCausative(Causatives drawn, CausativeMarking marking) => marking switch
    {
        CausativeMarking.Affix => drawn.Causative is not null ? drawn : throw NoForm("A causative affix"),
        CausativeMarking.Periphrastic => Causatives.CanLean(drawn.Lean, null, drawn.Middle) ? drawn with { Causative = null }
            : throw Unfit("A causative said with 'make'", "the language leans toward marking the caused side"),
        _ => throw new ArgumentOutOfRangeException(nameof(marking), marking, null),
    };

    public static Causatives WithMiddle(Causatives drawn, bool has) =>
        has ? (drawn.Middle is not null ? drawn : throw NoForm("A middle"))
        : Causatives.CanLean(drawn.Lean, drawn.Causative, null) ? drawn with { Middle = null }
        : throw Unfit("No middle", "the language leans toward marking the uncaused side");

    public static Antipassive? WithAntipassive(Antipassive? drawn, bool has) => has ? drawn ?? throw NoForm("An antipassive") : null;

    public static Causatives WithAlternation(Causatives drawn, AlternationLean lean) =>
        Causatives.CanLean(lean, drawn.Causative, drawn.Middle) ? drawn with { Lean = lean } : throw NoForm($"A lean toward {lean}");

    //a marker as an affix, keeping the form and side of the word it was, if it was one
    private static Bound AsAffix(Exponent? drawn, IReadOnlyList<Grammeme> grammemes, string value) => drawn?.Value switch
    {
        Bound b => b with { Affix = b.Affix with { Grammemes = grammemes } },
        Free f => new Bound(new Affix(f.Particle.Form, grammemes, AffixAccent.None), f.Side),
        _ => throw NoForm(value),
    };

    //a marker as a word of its own, keeping the form and side of the affix it was, if it was one
    private static Free AsParticle(Exponent? drawn, IReadOnlyList<Grammeme> grammemes, string value) => drawn?.Value switch
    {
        Free f => f with { Particle = f.Particle with { Grammemes = grammemes } },
        Bound b => new Free(new Particle(b.Affix.Form, grammemes), b.Side),
        _ => throw NoForm(value),
    };

    /// <summary>The kind a marking is, as a spec names it.</summary>
    public static AspectKind KindOf(AspectMarking? marking) => marking is not { } m ? AspectKind.None : m switch
    {
        Bound => AspectKind.Affix,
        Free => AspectKind.Particle,
        AspectMarking.Auxiliary { Verb: AspectVerb.Have } => AspectKind.Have,
        AspectMarking.Auxiliary { Verb: AspectVerb.Be } => AspectKind.Be,
        AspectMarking.Auxiliary { Verb: AspectVerb.Finish } => AspectKind.Finish,
        AspectMarking.Auxiliary { Verb: AspectVerb.Sit } => AspectKind.Sit,
        AspectMarking.Auxiliary a => throw new ArgumentOutOfRangeException(nameof(marking), a.Verb, null),
    };

    public static ModalKind KindOf(ModalMarking marking) => marking switch
    {
        Bound => ModalKind.Affix,
        ModalMarking.Verb => ModalKind.Verb,
        Free => ModalKind.Particle,
    };

    /*
      the accent a marker written in as an affix carries over from the morpheme it's made from: an
      affix's own, a root's stored accent as its own, and none from a particle, which has no stress
      to give. A written-in marker can't draw one, since writing in never draws
     */
    private static AffixAccent AccentOf(Morpheme source) => source switch
    {
        Root r => r.Accent is { } vowel ? AffixAccent.Own(vowel) : AffixAccent.None,
        Affix a => a.Accent,
        Particle => AffixAccent.None,
        Modifier => throw new ArgumentException("A compound's modifier can't be a marker.", nameof(source)),
        Reduplicant => throw new ArgumentException("A reduplicant can't be a marker.", nameof(source)),
    };

    //and back, for a root made from an affix: only an accent on its own vowel is one a root can store
    private static int? RootAccentOf(AffixAccent accent) => accent.Kind switch
    {
        AffixAccentKind.Own => accent.Vowel,
        AffixAccentKind.None or AffixAccentKind.Before => null,
        _ => throw new ArgumentOutOfRangeException(nameof(accent), accent.Kind, null),
    };

    //a marker's form, and its accent as an affix would carry it
    private static (IReadOnlyList<Phoneme> Form, AffixAccent Accent) FormOf(ModalMarking marking) => marking switch
    {
        Bound b => (b.Affix.Form, b.Affix.Accent),
        ModalMarking.Verb v => (v.Word.Root.Form, AccentOf(v.Word.Root)),
        Free f => (f.Particle.Form, AffixAccent.None),
    };

    private static bool? BeforeVerbOf(ModalMarking marking) => marking switch
    {
        ModalMarking.Verb v => v.BeforeVerb,
        Free f => f.Side == Side.Before,
        Bound => null,
    };

    //each modality of a region has a marker of the region's kind and form, glossed for itself, as
    //the generator gives them
    private static Modals WithRegion(Modals modals, Modality modality, ModalKind kind, (IReadOnlyList<Phoneme> Form, AffixAccent Accent) form, Side affixSide, bool beforeVerb)
    {
        var markers = new Dictionary<Modality, ModalMarking>(modals.Markers);
        foreach (var m in modals.RegionOf(modality))
        {
            markers[m] = kind switch
            {
                ModalKind.Affix => new Bound(new Affix(form.Form, [m], form.Accent), affixSide),
                ModalKind.Verb => new ModalMarking.Verb(new Lexeme(new Stem([new Root([.. form.Form], ModalityMap.VerbGloss(m), RootAccentOf(form.Accent), false, false)]), PartOfSpeech.Verb, Irregularity.None), beforeVerb),
                ModalKind.Particle => new Free(new Particle(form.Form, [m]), beforeVerb ? Side.Before : Side.After),
                _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
            };
        }
        return modals with { Markers = markers };
    }

    /*
      a modality's region keeps its form in its new kind. An affix goes where the language's other
      modal affixes go, or last; a verb or particle on the side the language's other modal words
      go, which only the word order says when it has none
     */
    public static Modals WithModalKind(Modals drawn, Modality modality, ModalKind kind)
    {
        var marker = drawn.Markers[modality];
        if (KindOf(marker) == kind)
        {
            return drawn;
        }
        var affixSide = drawn.Markers.Values.Select(m => m.Value).OfType<Bound>().Select(b => (Side?)b.Side).FirstOrDefault() ?? Side.After;
        var beforeVerb = drawn.Markers.Values.Select(BeforeVerbOf).FirstOrDefault(b => b is not null)
            ?? (kind == ModalKind.Affix ? false : throw NoForm($"A modal {kind.ToString().ToLowerInvariant()} where every modal is an affix"));
        return WithRegion(drawn, modality, kind, FormOf(marker), affixSide, beforeVerb);
    }

    //joining two regions gives them the first one's marker; parting them would need a form for
    //the second
    public static Modals WithModalEdge(Modals drawn, (Modality First, Modality Second) edge, bool joined)
    {
        if (drawn.Joined.Contains(edge) == joined)
        {
            return drawn;
        }
        if (!joined)
        {
            throw NoForm($"{edge.First.Name} apart from {edge.Second.Name}");
        }
        var kept = drawn.Markers[edge.First];
        var result = drawn with { Joined = [.. ModalityMap.Edges.Select(e => (e.First, e.Second)).Where(e => e == edge || drawn.Joined.Contains(e))] };
        return WithRegion(result, edge.First, KindOf(kept), FormOf(kept),
            kept.Value is Bound affix ? affix.Side : Side.After, BeforeVerbOf(kept) ?? false);
    }

    /*
      indefinite pronouns move between kinds keeping the forms the draw has, and a kind needing forms
      it lacks passes the draw over. A mixed one that wasn't drawn mixed makes persons from nouns and
      things from question words, as Semelai does
     */
    public static Indefinites WithIndefinitePronouns(Indefinites drawn, IndefinitePronouns type)
    {
        if (type == drawn.Type)
        {
            return drawn;
        }
        //question words' markers serve persons and things alike, but words of their own are a kind's, and a generic noun needs none
        var markers = drawn.Persons.Value as IndefiniteSource.Interrogative ?? drawn.Things.Value as IndefiniteSource.Interrogative;
        IndefiniteSource InterrogativeWord() => markers ?? throw NoForm("Indefinites made from question words");
        IndefiniteSource Special(IndefiniteSource source) => source.Value as IndefiniteSource.Special ?? throw NoForm("Indefinites of their own");
        return type switch
        {
            IndefinitePronouns.InterrogativeBased => drawn with { Persons = InterrogativeWord(), Things = InterrogativeWord() },
            IndefinitePronouns.GenericNounBased => drawn with { Persons = new IndefiniteSource.GenericNoun(), Things = new IndefiniteSource.GenericNoun() },
            IndefinitePronouns.Special => drawn with { Persons = Special(drawn.Persons), Things = Special(drawn.Things) },
            IndefinitePronouns.Mixed => drawn with { Persons = new IndefiniteSource.GenericNoun(), Things = InterrogativeWord() },
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
        };
    }
}

/// <summary>
/// Thrown where a value can't be written into what a stage drew, since the draw has no form for it,
/// so a draw missing it has to be passed over for one that has it.
/// </summary>
public sealed class NoFormException(string message) : InvalidOperationException(message);
