namespace LanguageGenerator;

//how words are built: fusion, affixation, zero marking and paradigms
public static partial class Generator
{
    /*
      case and number particles on nouns behave like adpositions, so they follow the same
      directionality. What the plural does to the stem is drawn next, and the classes after the
      rest, so that the first class's exponents are what the paradigm would have with no classes
      at all, and last the stems each class builds
     */
    public static Paradigm GenerateNounParadigm(Random rand, MorphologicalProfile morphology, WordOrder wordOrder, MorphosyntacticAlignment alignment, IReadOnlyList<Case> cases,
        IReadOnlyList<Localization> localizations, GenderSystem genders, Phonology phonology)
    {
        var paradigm = GenerateParadigm(rand, PartOfSpeech.Noun, SelectNounCategories(rand, alignment, cases, localizations), morphology, wordOrder.AdpositionalPhraseDirectionality, phonology);
        paradigm = Processed(rand, paradigm, SelectPluralProcess(rand, paradigm, morphology, phonology), stemChangeReplaces: false);
        paradigm = Classed(rand, paradigm, SelectClasses(rand, paradigm, genders.Values, phonology), phonology);
        return Spaced(rand, paradigm, SelectNounStemSlots(rand, paradigm, morphology), morphology, phonology);
    }

    //a verb has no gender, so its classes can't follow one
    public static Paradigm GenerateVerbParadigm(Random rand, MorphologicalProfile morphology, WordOrder wordOrder, Phonology phonology)
    {
        var paradigm = GenerateParadigm(rand, PartOfSpeech.Verb, SelectVerbCategories(rand), morphology, wordOrder.VerbPhraseDirectionality, phonology);
        paradigm = Processed(rand, paradigm, SelectVerbProcesses(rand, paradigm, morphology, phonology), stemChangeReplaces: true);
        paradigm = Classed(rand, paradigm, SelectClasses(rand, paradigm, [], phonology), phonology);
        return Spaced(rand, paradigm, SelectVerbStemSlots(rand, paradigm, morphology), morphology, phonology);
    }

    /*
      a verb's second stem goes by tense or aspect about as often as WALS 79A finds suppletion by
      them, a stem of its own being where suppletion goes: of 193 languages, 36 by tense, 10 by aspect,
      24 by both and 123 by neither. Where the paradigm lacks a category, it's drawn from the rest.
      None in an isolating language, as Veselinova finds none in Southeast Asia. Tense's is the past,
      as went is, and aspect's the perfective, as Latin's perfect stem is; with both, a cell with
      both is built on the perfective's
     */
    private static readonly (VerbStems Value, int Weight)[] VerbStemCounts =
        [(VerbStems.None, 123), (VerbStems.Tense, 36), (VerbStems.Aspect, 10), (VerbStems.TenseAndAspect, 24)];

    private static IReadOnlyList<StemSlot> SelectVerbStemSlots(Random rand, Paradigm verbs, MorphologicalProfile morphology)
    {
        var tense = verbs.Categories.Any(c => c.Values.Contains(Tense.Past));
        var aspect = verbs.Categories.Has<Viewpoint>();
        bool Possible(VerbStems kind) => kind switch
        {
            VerbStems.None => true,
            VerbStems.Tense => tense,
            VerbStems.Aspect => aspect,
            VerbStems.TenseAndAspect => tense && aspect,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };
        var kind = morphology.Fusion == Fusion.Isolating ? VerbStems.None : Sampling.Categorical(rand, [.. VerbStemCounts.Where(k => Possible(k.Value))]);
        return kind switch
        {
            VerbStems.None => [StemSlot.Plain],
            VerbStems.Tense => [StemSlot.Plain, new([Tense.Past])],
            VerbStems.Aspect => [StemSlot.Plain, new([Viewpoint.Perfective])],
            VerbStems.TenseAndAspect => [StemSlot.Plain, new([Viewpoint.Perfective]), new([Tense.Past])],
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };
    }

    /*
      a noun's plural stem, as English man has men and person people, is a guess, since no survey
      counts noun suppletion: rarer than a verb's by tense, as Veselinova finds verbs supplete more
      than nouns do
     */
    private const double PluralStemChance = 0.15;

    private static IReadOnlyList<StemSlot> SelectNounStemSlots(Random rand, Paradigm nouns, MorphologicalProfile morphology) =>
        morphology.Fusion != Fusion.Isolating && nouns.Categories.Any(c => c.Values.Contains(Number.Plural)) && rand.NextDouble() < PluralStemChance
            ? [StemSlot.Plain, new([Number.Plural])]
            : [StemSlot.Plain];

    /*
      how each class builds each stem besides the plain one, as Latin's conjugations build their
      perfects with -v-, -u- or -s-, by reduplication, as mo-mord- 'bit', or by nothing, as vert-
      'turned': a formative on the side affixes go, a copy where the language reduplicates, a vowel
      of its own where its cells don't already say the slot's values by one, or nothing, each class
      apart. The odds are guesses
     */
    private const double FormativeChance = 0.35;
    private const double StemReduplicationChance = 0.1;
    private const double StemAblautChance = 0.2;

    private static Paradigm Spaced(Random rand, Paradigm paradigm, IReadOnlyList<StemSlot> slots, MorphologicalProfile morphology, Phonology phonology)
    {
        var formations = new List<SlotFormation>();
        foreach (var slot in slots.Skip(1))
        {
            foreach (var @class in paradigm.Classes.All)
            {
                var ablauted = paradigm.Slots.SelectMany(s => s.Exponents).Any(e => e.Class == @class && e.Values.Any(slot.Values.Contains) && e.Processes.Any(p => p.Value is Ablaut));
                var roll = rand.NextDouble();
                if (roll < FormativeChance)
                {
                    formations.Add(new SlotFormation(@class, slot, new Formative([.. MarkerForm(rand, true, phonology)], rand.NextDouble() < PrefixChance(morphology) ? Side.Before : Side.After)));
                }
                else if ((roll -= FormativeChance) < StemReduplicationChance)
                {
                    if (morphology.Reduplication != ProductiveReduplication.None)
                    {
                        formations.Add(new SlotFormation(@class, slot, ReduplicationFor(rand, morphology.Reduplication, slot.Values)));
                    }
                }
                else if (roll - StemReduplicationChance < StemAblautChance && !ablauted && Ablauts(rand, phonology, [slot.Values[0]]) is { Count: > 0 } ablauts)
                {
                    formations.Add(new SlotFormation(@class, slot, (Ablaut)ablauts[slot.Values[0]].Value));
                }
            }
        }
        return new Paradigm { PartOfSpeech = paradigm.PartOfSpeech, Categories = paradigm.Categories, Slots = paradigm.Slots, Classes = paradigm.Classes, StemSpace = new StemSpace(slots, formations) };
    }

    /*
      what the plural does to the stem besides its marker, if anything, as guesses after WALS 33A,
      which finds 8 of 1066 languages marking the plural mainly by reduplication, 6 by a change to
      the stem and 60 by several means, as German Gäst-e changes the stem and adds a suffix: a
      mutation most of the time where the language has one, since number is what Fula's marks; an
      ablaut half the time where tense is said by one, as Arabic's and Beja's broken plurals are;
      and otherwise either rarely
     */
    private static IReadOnlyDictionary<Grammeme, Process> SelectPluralProcess(Random rand, Paradigm paradigm, MorphologicalProfile morphology, Phonology phonology)
    {
        if (!paradigm.Categories.Any(c => c.Values.Contains(Number.Plural)))
        {
            return new Dictionary<Grammeme, Process>();
        }
        var kind = morphology.InitialMutation && rand.NextDouble() < 0.8 ? ProcessKind.Mutation
            : morphology.Fusion == Fusion.Ablaut && rand.NextDouble() < 0.5 ? ProcessKind.Ablaut
            : morphology.Reduplication != ProductiveReduplication.None && rand.NextDouble() < 0.01 ? ProcessKind.Reduplication
            : rand.NextDouble() < 0.006 ? ProcessKind.Ablaut
            : ProcessKind.None;
        return kind switch
        {
            ProcessKind.None => new Dictionary<Grammeme, Process>(),
            ProcessKind.Reduplication => new Dictionary<Grammeme, Process> { [Number.Plural] = ReduplicationFor(rand, morphology.Reduplication, [Number.Plural]) },
            ProcessKind.Ablaut => Ablauts(rand, phonology, [Number.Plural]),
            ProcessKind.Mutation => MutationFor(rand, phonology, [Number.Plural]) is { } mutation
                ? new Dictionary<Grammeme, Process> { [Number.Plural] = mutation }
                : new Dictionary<Grammeme, Process>(),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };
    }

    /*
      a language whose tense is said by ablaut, as Hebrew's is, says every tense but the present by
      one, or its perfective where it has no tense, as Arabic's perfect is; and one with
      reduplication says its imperfective by it some of the time, a guess, as Rubino finds aspect,
      continued or repeated action, among what reduplication says of verbs
     */
    private static IReadOnlyDictionary<Grammeme, Process> SelectVerbProcesses(Random rand, Paradigm paradigm, MorphologicalProfile morphology, Phonology phonology)
    {
        var processes = new Dictionary<Grammeme, Process>();
        if (morphology.Fusion == Fusion.Ablaut)
        {
            foreach (var (value, ablaut) in Ablauts(rand, phonology, AblautValues(paradigm)))
            {
                processes[value] = ablaut;
            }
        }
        if (morphology.Reduplication != ProductiveReduplication.None && paradigm.Categories.Has<Viewpoint>() && rand.NextDouble() < 0.15)
        {
            processes[Viewpoint.Imperfective] = ReduplicationFor(rand, morphology.Reduplication, [Viewpoint.Imperfective]);
        }
        return processes;
    }

    //the values an ablaut says where it says any: a noun's plural, and a verb's tenses but the present or, with no tense, its perfective
    private static IReadOnlyList<Grammeme> AblautValues(Paradigm paradigm) => paradigm.PartOfSpeech switch
    {
        PartOfSpeech.Noun => paradigm.Categories.Any(c => c.Values.Contains(Number.Plural)) ? [Number.Plural] : [],
        PartOfSpeech.Verb => paradigm.Categories.FirstOrDefault(c => c.Is<Tense>()) is { } tense ? [.. tense.Values.Where(v => v != Tense.Present)]
            : paradigm.Categories.Has<Viewpoint>() ? [Viewpoint.Perfective]
            : [],
        _ => throw new ArgumentException($"A {paradigm.PartOfSpeech} paradigm has no values an ablaut says.", nameof(paradigm)),
    };

    //partial reduplication more often than full where both are productive, and before the stem more
    //often than after it, as Rubino finds copies most often at the start of their base: both guesses
    private static Reduplication ReduplicationFor(Random rand, ProductiveReduplication productive, IReadOnlyList<Grammeme> grammemes) => productive switch
    {
        ProductiveReduplication.FullOnly => new(rand.NextDouble() < 0.8 ? Side.Before : Side.After, ReduplicationExtent.Full, grammemes),
        ProductiveReduplication.FullAndPartial => new(rand.NextDouble() < 0.8 ? Side.Before : Side.After, rand.NextDouble() < 0.6 ? ReduplicationExtent.Partial : ReduplicationExtent.Full, grammemes),
        ProductiveReduplication.None => throw new ArgumentException("A language without reduplication can't say anything by it.", nameof(productive)),
        _ => throw new ArgumentOutOfRangeException(nameof(productive), productive, null),
    };

    /*
      an ablaut for each of these values, each putting a vowel of its own in the root, commoner
      vowels likelier, and another where the root already has that one, which is none of the
      others' vowels, so each value's form differs from every other's and from the plain root's. A
      long vowel or a diphthong becomes the long one where the language has it. None where the
      language has too few vowels for that
     */
    private static Dictionary<Grammeme, Process> Ablauts(Random rand, Phonology phonology, IReadOnlyList<Grammeme> values)
    {
        var plain = phonology.Vowels.Where(v => !v.Long && !v.IsDiphthong).ToList();
        if (values.Count == 0 || plain.Count < values.Count + 1)
        {
            return [];
        }
        Vowel Draw(IReadOnlyList<Vowel> taken)
        {
            var left = plain.Except(taken).ToList();
            return left[Sampling.TruncatedGeometric(rand, left.Count, phonology.Dropoff.Vowels)];
        }
        var targets = new List<Vowel>();
        foreach (var _ in values)
        {
            targets.Add(Draw(targets));
        }
        return values.Select((value, i) =>
        {
            var otherwise = Draw(targets);
            var vowels = phonology.Vowels.ToDictionary(v => v, v =>
            {
                var quality = v.IsDiphthong ? v.Start! : v.Long ? v.Shortened! : v;
                var to = quality == targets[i] ? otherwise : targets[i];
                return v.Heavy && to.Lengthened is { } longer && phonology.Vowels.Contains(longer) ? longer : to;
            });
            return (Value: value, Ablaut: (Process)new Ablaut(vowels, [value]));
        }).ToDictionary(a => a.Value, a => a.Ablaut);
    }

    /*
      a mutation of a stem's first consonant: voicing, as Welsh's soft mutation makes p, t and k b,
      d and g; spirantization, as Fula's plural makes p f; nasalization, as Welsh's nasal mutation
      makes p m; or hardening, as Fula's singular makes f p. Each changes the consonants the
      language has a counterpart for, and one is drawn among those that change two or more, at even
      odds, a guess, or none where none does
     */
    private static Mutation? MutationFor(Random rand, Phonology phonology, IReadOnlyList<Grammeme> grammemes)
    {
        Func<Consonant, Consonant?>[] kinds =
        [
            c => c.IsObstruent && !c.Voiced ? c.With(voiced: true) : null,
            c => c.Manner == ConsonantManner.Plosive ? c.With(manner: ConsonantManner.Fricative) : null,
            c => c.Manner == ConsonantManner.Plosive ? c.With(manner: ConsonantManner.Nasal, voiced: true) : null,
            c => c.Manner == ConsonantManner.Fricative ? c.With(manner: ConsonantManner.Plosive) : null,
        ];
        var mutations = kinds.Select(kind => phonology.Consonants.Select(c => (From: c, To: kind(c))).Where(m => m.To is { } to && phonology.Consonants.Contains(to))
            .ToDictionary(m => m.From, m => m.To!)).Where(m => m.Count >= 2).ToList();
        return mutations.Count == 0 ? null : new Mutation(mutations[rand.Next(mutations.Count)], grammemes);
    }

    /*
      the paradigm with each of these values said by its process too, in every cell with the value:
      where it has a slot of its own, a reduplication takes the place of its marker, as Indonesian
      rumah-rumah 'houses' has nothing but the copy, and so does an ablaut where ablauts replace
      markers, as Hebrew's tense has none apart from its stem, or half the time otherwise, as English
      sang has no suffix but German Gäst-e keeps one. A mutation never does, as Fula's plural keeps
      its suffix, since it leaves every word starting with a sound it doesn't change unmarked, as
      Welsh words starting with n never mutate. In a slot it's fused in, the cell keeps its marker
      for the rest, as Latin cu-curr-ī keeps its ending
     */
    private static Paradigm Processed(Random rand, Paradigm paradigm, IReadOnlyDictionary<Grammeme, Process> processes, bool stemChangeReplaces)
    {
        var replaced = processes.Where(p => Replaces(rand, p.Value, stemChangeReplaces)).Select(p => p.Key).ToHashSet();
        var slots = paradigm.Slots.Select(slot => new ExponentSlot
        {
            Categories = slot.Categories,
            Position = slot.Position,
            Exponents = WithProcesses(slot, slot.Exponents, processes, replaced),
        }).ToList();
        return new Paradigm { PartOfSpeech = paradigm.PartOfSpeech, Categories = paradigm.Categories, Slots = slots, Classes = paradigm.Classes, StemSpace = paradigm.StemSpace };
    }

    private static bool Replaces(Random rand, Process process, bool ablautReplaces) => process switch
    {
        Reduplication => true,
        Ablaut => ablautReplaces || rand.NextDouble() < 0.5,
        Mutation => false,
    };

    private static List<CellExponent> WithProcesses(ExponentSlot slot, IEnumerable<CellExponent> cells, IReadOnlyDictionary<Grammeme, Process> processes, IReadOnlySet<Grammeme> replaced) =>
    [
        .. cells.Select(cell => cell.Values.Where(processes.ContainsKey).ToList() is { Count: > 0 } said
            ? cell with
            {
                Exponent = slot.Categories.Count == 1 && said.Any(replaced.Contains) ? Zero(slot.Position, cell.Values) : cell.Exponent,
                Processes = [.. cell.Processes, .. said.Select(v => processes[v])],
            }
            : cell),
    ];

    //a marker with no form, which only glosses what it says
    private static Morpheme Zero(ExponentPosition position, IReadOnlyList<Grammeme> values) => position switch
    {
        ExponentPosition.Prefix or ExponentPosition.Suffix => new Affix([], values, AffixAccent.None),
        ExponentPosition.PrecedingParticle or ExponentPosition.FollowingParticle => new Particle([], values),
        _ => throw new ArgumentOutOfRangeException(nameof(position), position, null),
    };

    /*
      how many classes a paradigm has is a guess, since nobody counts them in a way that sets odds,
      Grambank included: often several where a slot fuses categories, as Latin's and Russian's
      case and number endings do, and mostly one where each category has its own, as Turkish's do.
      Person fused with number alone doesn't count, since nearly every language fuses them. Classes
      differ only in their affixes, since a particle belongs to its phrase, so a paradigm with no
      overt affix has one
     */
    private static readonly (int Value, int Weight)[] FusedClassCounts = [(1, 25), (2, 25), (3, 25), (4, 15), (5, 10)];
    private static readonly (int Value, int Weight)[] SeparateClassCounts = [(1, 65), (2, 20), (3, 10), (4, 3), (5, 2)];
    //what sorts words into classes, among the bases that can sort this many, at even odds, a guess
    private static readonly (InflectionClassBasis Value, int Weight)[] ClassBasisWeights =
        [(InflectionClassBasis.Gender, 1), (InflectionClassBasis.Shape, 1), (InflectionClassBasis.Lexical, 1)];

    /*
      a paradigm's classes and what sorts words into them: gender, where there are as many genders
      as classes or more, each of the first genders getting a class and any after it sharing one,
      as Latin's neuters share the second declension with its masculines; the sound a stem ends in,
      which tells apart three kinds of sound at most, and two where no syllable has a coda, since then
      no root ends in a consonant; or each word's own
     */
    public static InflectionClasses SelectClasses(Random rand, Paradigm paradigm, IReadOnlyList<Gender> genders, Phonology phonology)
    {
        var affixes = paradigm.Slots.Where(s => s.Position is ExponentPosition.Prefix or ExponentPosition.Suffix).ToList();
        if (!affixes.Any(s => s.Exponents.Any(e => e.Exponent.Form.Count > 0)))
        {
            return new InflectionClasses.One();
        }
        var fused = affixes.Any(s => s.Categories.Count > 1 && s.Categories is not [{ Values: [Person, ..] }, { Values: [Number, ..] }]);
        var count = Sampling.Categorical(rand, fused ? FusedClassCounts : SeparateClassCounts);
        if (count == 1)
        {
            return new InflectionClasses.One();
        }
        bool Sorts(InflectionClassBasis basis) => basis switch
        {
            InflectionClassBasis.Gender => genders.Count >= count,
            InflectionClassBasis.Shape => count <= InflectionClasses.ByShape.Most(phonology.SyllableRule.Template),
            InflectionClassBasis.Lexical => true,
            InflectionClassBasis.None => false,
            _ => throw new ArgumentOutOfRangeException(nameof(basis), basis, null),
        };
        return Sampling.Categorical(rand, [.. ClassBasisWeights.Where(b => Sorts(b.Value))]) switch
        {
            InflectionClassBasis.Gender => new InflectionClasses.ByGender(genders.Select((g, i) => (g, new InflectionClass(i < count ? i + 1 : rand.Next(1, count + 1)))).ToDictionary()),
            InflectionClassBasis.Shape => new InflectionClasses.ByShape(count),
            InflectionClassBasis.Lexical => new InflectionClasses.Lexical(count, rand.Next()),
            var basis => throw new InvalidOperationException($"{basis} doesn't sort words into classes."),
        };
    }

    /*
      the paradigm with its classes: each after the first has an exponent of its own in some cells,
      each overt affix's cell at even odds and at least one, a guess, and shares the first's in the
      rest, as Latin's third and fourth declensions share the dative and ablative plural -ibus. A
      zero stays zero in every class, as the rules for zero marking say, and a particle is the same
      in every class. Where the first class says its plural or its tenses without an ablaut, a
      class after it does with one some of the time, a guess, as English strong verbs say the
      past by their vowel where the rest take -ed, with its marker or without, and then needs no
      affix of its own to be a class apart
     */
    public static Paradigm Classed(Random rand, Paradigm paradigm, InflectionClasses classes, Phonology phonology)
    {
        var overt = paradigm.Slots.SelectMany((slot, i) => slot.Position is ExponentPosition.Prefix or ExponentPosition.Suffix
            ? slot.Exponents.Select((e, j) => (Slot: i, Cell: j, e.Exponent)).Where(e => e.Exponent.Form.Count > 0).Select(e => (e.Slot, e.Cell))
            : []).ToList();
        var ablautValues = AblautValues(paradigm);
        var free = ablautValues.Count > 0 && !paradigm.Slots.Any(s => s.Exponents.Any(e => e.Processes.Count > 0 && e.Values.Any(ablautValues.Contains)));
        var ablauts = classes.All.Skip(1).ToDictionary(c => c, _ => free && rand.NextDouble() < ClassAblautChance
            ? Ablauts(rand, phonology, ablautValues) : new Dictionary<Grammeme, Process>());
        var replaced = classes.All.Skip(1).ToDictionary(c => c, c => ablauts[c].Where(a => Replaces(rand, a.Value, ablautReplaces: false)).Select(a => a.Key).ToHashSet());
        var own = classes.All.Skip(1).ToDictionary(c => c, c =>
        {
            var cells = overt.Where(_ => rand.NextDouble() < 0.5)
                .Where(cell => !paradigm.Slots[cell.Slot].Exponents[cell.Cell].Values.Any(ablauts[c].ContainsKey)).ToHashSet();
            return cells.Count > 0 || ablauts[c].Count > 0 ? cells : [overt[rand.Next(overt.Count)]];
        });
        var slots = paradigm.Slots.Select((slot, i) =>
        {
            var forms = new DistinctForms();
            foreach (var exponent in slot.Exponents)
            {
                forms.Take(exponent.Exponent.Form);
            }
            var first = slot.Exponents;
            List<CellExponent> exponents = [.. first];
            foreach (var @class in classes.All.Skip(1))
            {
                var cells = first.Select((e, j) => e with
                {
                    Class = @class,
                    Exponent = own[@class].Contains((i, j)) ? CoinAffix(rand, phonology, DrawExponentForm(rand, phonology, forms, bare: rand.NextDouble() < 0.3), e.Values) : e.Exponent,
                });
                exponents.AddRange(WithProcesses(slot, cells, ablauts[@class], replaced[@class]));
            }
            return new ExponentSlot { Categories = slot.Categories, Position = slot.Position, Exponents = exponents };
        }).ToList();
        return new Paradigm { PartOfSpeech = paradigm.PartOfSpeech, Categories = paradigm.Categories, Slots = slots, Classes = classes, StemSpace = paradigm.StemSpace };
    }

    private const double ClassAblautChance = 0.15;

    /*
      innermost first: number sits closer to the root than case, as it overwhelmingly does.
      gender isn't here because a noun doesn't inflect for it; it has one, and adjectives and
      verbs agree with it. A localization goes between number and case, as Lezgian puts it just
      inside the case that says whether anything moves, in sew-re-l-aj 'bear-OBL-SUPER-ELAT', 'from
      on the bear'
     */
    public static List<InflectionalCategory> SelectNounCategories(Random rand, MorphosyntacticAlignment alignment, IReadOnlyList<Case> cases, IReadOnlyList<Localization> localizations)
    {
        var categories = new List<InflectionalCategory>();
        if (rand.NextDouble() < 0.85)
        {
            List<Grammeme> numbers = rand.NextDouble() < 0.1 ? [Number.Singular, Number.Dual, Number.Plural] : [Number.Singular, Number.Plural];
            categories.Add(new("Number", numbers));
        }
        if (localizations.Count > 0)
        {
            categories.Add(new("Localization", [Localization.None, .. localizations]));
        }
        //with no core cases, a noun still needs a plain form for everything the peripheral cases don't cover
        if (cases.Count > 0)
        {
            categories.Add(alignment == MorphosyntacticAlignment.None ? new("Case", [Case.Direct, .. cases]) : new("Case", [.. cases]));
        }
        return categories;
    }

    //innermost first: aspect, then tense, then subject agreement, the usual order outward from the root
    public static List<InflectionalCategory> SelectVerbCategories(Random rand)
    {
        var categories = new List<InflectionalCategory>();
        if (rand.NextDouble() < 0.3)
        {
            categories.Add(new("Aspect", [Viewpoint.Imperfective, Viewpoint.Perfective]));
        }
        if (rand.NextDouble() < 0.8)
        {
            List<Grammeme> tenses = rand.NextDouble() < 0.4 ? [Tense.Present, Tense.Past, Tense.Future] : [Tense.Present, Tense.Past];
            categories.Add(new("Tense", tenses));
        }
        if (rand.NextDouble() < 0.6)
        {
            categories.Add(new("Person", [Person.First, Person.Second, Person.Third]));
            categories.Add(new("Number", [Number.Singular, Number.Plural]));
        }
        return categories;
    }

    //whether a category shares its marker with the one just inside it
    private static bool FusesWithPrevious(InflectionalCategory inner, InflectionalCategory outer, Exponence exponence) => (inner.Values[0], outer.Values[0]) switch
    {
        //person and number agreement is fused in nearly every language that has it (1SG, 3PL)
        (Person, Number) => true,
        (Number, Case) => exponence.CaseWithNumber,
        //a localization sits between number and case, so where those two are fused, it's fused
        //with them both
        (Number, Localization) => exponence.CaseWithNumber,
        (Localization, Case) => exponence.CaseWithLocalization || exponence.CaseWithNumber,
        (Tense or Viewpoint, Person) => exponence.TamWithAgreement,
        (Viewpoint, Tense) => exponence.TenseWithAspect,
        _ => false,
    };

    //how often a new marker is a separate word rather than an affix
    private static double ParticleChance(MorphologicalProfile morphology) => morphology.Fusion switch
    {
        Fusion.Concatenative or Fusion.Ablaut => 0,
        Fusion.Mixed => 0.5,
        Fusion.Isolating => 1,
        _ => throw new ArgumentOutOfRangeException(nameof(morphology), morphology.Fusion, null),
    };

    //the middle of each 26A band, which WALS defines by the share of affixes that are prefixes
    private static double PrefixChance(MorphologicalProfile morphology) => morphology.Affixation switch
    {
        Affixation.StronglySuffixing => 0.1,
        Affixation.WeaklySuffixing => 0.3,
        Affixation.Equal => 0.5,
        Affixation.WeaklyPrefixing => 0.7,
        Affixation.StronglyPrefixing => 0.9,
        _ => throw new ArgumentOutOfRangeException(nameof(morphology), morphology.Affixation, null),
    };

    public static Paradigm GenerateParadigm(Random rand, PartOfSpeech partOfSpeech, IReadOnlyList<InflectionalCategory> categories, MorphologicalProfile morphology, HeadDirectionality directionality, Phonology phonology)
    {
        var particlePosition = directionality == HeadDirectionality.Initial ? ExponentPosition.PrecedingParticle : ExponentPosition.FollowingParticle;

        var groups = new List<(List<InflectionalCategory> Categories, ExponentPosition Position)>();
        foreach (var category in categories)
        {
            if (groups.Count > 0 && FusesWithPrevious(groups[^1].Categories[^1], category, morphology.Exponence))
            {
                groups[^1].Categories.Add(category);
            }
            else if (rand.NextDouble() < ParticleChance(morphology))
            {
                groups.Add(([category], particlePosition));
            }
            else
            {
                groups.Add(([category], rand.NextDouble() < PrefixChance(morphology) ? ExponentPosition.Prefix : ExponentPosition.Suffix));
            }
        }

        var slots = new List<ExponentSlot>();
        foreach (var (slotCategories, position) in groups)
        {
            slots.Add(new ExponentSlot
            {
                Categories = slotCategories,
                Position = position,
                Exponents = GenerateExponents(rand, slotCategories, position, morphology.ZeroMarking, phonology),
            });
        }
        return new Paradigm { PartOfSpeech = partOfSpeech, Categories = categories, Slots = slots, Classes = new InflectionClasses.One(), StemSpace = StemSpace.Plain };
    }

    /*
      one exponent per combination of values, with no form at all for combinations the language
      leaves unmarked. Other forms are kept distinct within a slot where possible; if the phonology
      keeps producing repeats, the syncretism is allowed
     */
    private static List<CellExponent> GenerateExponents(Random rand, IReadOnlyList<InflectionalCategory> categories, ExponentPosition position, ZeroMarking zeroMarking, Phonology phonology)
    {
        var exponents = new List<CellExponent>();
        var forms = new DistinctForms();
        foreach (var values in Paradigm.Combinations(categories))
        {
            if (zeroMarking.IsZero(values))
            {
                exponents.Add(new(InflectionClass.First, values, Zero(position, values), []));
                continue;
            }
            //particles are words of their own, so they're always a whole syllable
            var bare = position is ExponentPosition.Prefix or ExponentPosition.Suffix && rand.NextDouble() < 0.3;
            var form = DrawExponentForm(rand, phonology, forms, bare);
            Morpheme exponent = position is ExponentPosition.Prefix or ExponentPosition.Suffix ? CoinAffix(rand, phonology, form, values) : new Particle(form, values);
            exponents.Add(new(InflectionClass.First, values, exponent, []));
        }
        return exponents;
    }

    //an exponent's form, kept apart from the slot's others where it can be: a bare consonant, as an affix often is (English -s, -t),
    //which is what gives sound changes and cluster repair work to do, or else a syllable
    private static List<Phoneme> DrawExponentForm(Random rand, Phonology phonology, DistinctForms forms, bool bare) => forms.Draw(() => bare
        ? [phonology.Consonants[Sampling.TruncatedGeometric(rand, phonology.Consonants.Count, phonology.Dropoff.Consonants)]]
        : [.. GenerateSyllable(rand, phonology.SyllableRule, phonology.Dropoff, needsOnset: false, codaCluster: false).Phonemes]);

    //WALS won't classify languages as fusional, agglutinative or analytic, but it does measure the
    //properties underneath, each drawn here in proportion to WALS's language counts

    /*
       https://wals.info/combinations/20A_83A: fusion by the order of object and verb. Isolating
      morphology is far commoner in VO languages; the OV counts are small, but 26A's languages with
      little affixation lean the same way (35 OV to 100 VO). Tone isn't modeled, so values pairing
      it with another strategy count as that strategy, and the exclusively tonal languages are left
      out, as are those with no dominant order. Ablaut/concatenative is Beja among OV languages and
      Egyptian Arabic, Middle Atlas Berber and Hebrew among VO ones
     */
    private static readonly (Fusion Value, int Languages)[] ObjectVerbFusionCounts =
    [
        (Fusion.Concatenative, 70 + 0),
        (Fusion.Ablaut, 1),
        (Fusion.Mixed, 5),
        (Fusion.Isolating, 3 + 0),
    ];
    private static readonly (Fusion Value, int Languages)[] VerbObjectFusionCounts =
    [
        (Fusion.Concatenative, 38 + 2),
        (Fusion.Ablaut, 3),
        (Fusion.Mixed, 7),
        (Fusion.Isolating, 12 + 1),
    ];

    // https://wals.info/feature/27A, of 368 languages
    private static readonly (ProductiveReduplication Value, int Languages)[] ReduplicationCounts =
    [
        (ProductiveReduplication.None, 55),
        (ProductiveReduplication.FullOnly, 35),
        (ProductiveReduplication.FullAndPartial, 278),
    ];

    //a guess: the Celtic languages, Fula, Nivkh and a few in West Africa mark words by their first consonant
    private const double InitialMutationChance = 0.03;

    /*
       https://wals.info/combinations/26A_83A: affixation by the order of object and verb, which makes
      a big difference, since OV languages strongly prefer suffixes. Languages with little or no
      affixation are left out, since fusion already decides that, and so are the 60 with no
      dominant order, since every generated language has one
     */
    private static readonly (Affixation Value, int Languages)[] ObjectVerbAffixationCounts =
    [
        (Affixation.StronglySuffixing, 269),
        (Affixation.WeaklySuffixing, 70),
        (Affixation.Equal, 49),
        (Affixation.WeaklyPrefixing, 23),
        (Affixation.StronglyPrefixing, 6),
    ];
    private static readonly (Affixation Value, int Languages)[] VerbObjectAffixationCounts =
    [
        (Affixation.StronglySuffixing, 93),
        (Affixation.WeaklySuffixing, 43),
        (Affixation.Equal, 78),
        (Affixation.WeaklyPrefixing, 61),
        (Affixation.StronglyPrefixing, 51),
    ];

    public static MorphologicalProfile SelectMorphologicalProfile(Random rand, ConstituentWordOrder order) => new(
        Sampling.Categorical(rand, WordOrder.ObjectPrecedesVerb(order) ? ObjectVerbFusionCounts : VerbObjectFusionCounts),
        new Exponence(
            // https://wals.info/chapter/21: 8 of the 87 languages with case mark it together with number
            CaseWithNumber: rand.NextDouble() < 8 / 87.0,
            //and 24 of the 156 with tense-aspect-mood inflection mark it together with agreement
            TamWithAgreement: rand.NextDouble() < 24 / 156.0,
            //a guess: WALS counts tense and aspect together as TAM, so it has no figure for this
            TenseWithAspect: rand.NextDouble() < 0.3,
            //a guess: Finnish and Hungarian fuse configuration and path into one case marker, as
            //Finnish -ssa is IN.LOC, while Lezgian and Tsez stack them
            CaseWithLocalization: rand.NextDouble() < 0.5),
        Sampling.Categorical(rand, WordOrder.ObjectPrecedesVerb(order) ? ObjectVerbAffixationCounts : VerbObjectAffixationCounts),
        new ZeroMarking(
            /*
              guesses, but grounded in Greenberg's universals: the singular can be expressed only by
              zero while the plural never is (35), and the only case that can be zero is the one for
              the intransitive subject (38). WALS has no counts for either, or for the present tense
             */
            Singular: rand.NextDouble() < 0.9,
            CoreCase: rand.NextDouble() < 0.8,
            Present: rand.NextDouble() < 0.6,
            ThirdPerson: Sampling.Categorical(rand, ThirdPersonZeroCounts)),
        Sampling.Categorical(rand, ReduplicationCounts),
        rand.NextDouble() < InitialMutationChance);

    /*
       https://wals.info/feature/103A, among the 284 languages with person marking on verbs. The 21
      with zero in only some third singular forms are left out, since a paradigm here has one form
      per cell, and so is the 1 with zero only in the third person nonsingular
     */
    private static readonly (ThirdPersonZero Value, int Languages)[] ThirdPersonZeroCounts =
    [
        (ThirdPersonZero.None, 181),
        (ThirdPersonZero.Singular, 45),
        (ThirdPersonZero.All, 36),
    ];
}
