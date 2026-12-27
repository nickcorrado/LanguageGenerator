namespace LanguageGenerator;

/// <summary>
/// A rule about what one setting implies for another, or for what an earlier stage draws: a coda
/// restriction implies a template with a coda, and a dative case implies a recipient heading its
/// region. Each holds of every language the generator makes, so applying one before drawing never
/// changes which languages meet a spec: it only keeps a value written in from contradicting what was
/// drawn before it, refuses a spec that contradicts itself, and says what a frontend should grey out.
/// </summary>
public abstract record SpecRule
{
    /// <summary>
    /// Two choice settings whose values have to go together: each is narrowed to the values that go
    /// with some value the spec allows for the other, a free setting allowing all.
    /// </summary>
    public static SpecRule Together<TStageA, TA, TStageB, TB>(Setting<TStageA, TA> first, Setting<TStageB, TB> second, Func<TA, TB, bool> together, string says)
        where TA : notnull where TB : notnull => new Narrowing(says, spec =>
        {
            var firsts = (spec.Allowed(first) ?? first.AllValues!).Cast<TA>().ToList();
            var seconds = (spec.Allowed(second) ?? second.AllValues!).Cast<TB>().ToList();
            List<TA> keptFirsts = [.. firsts.Where(a => seconds.Any(b => together(a, b)))];
            List<TB> keptSeconds = [.. seconds.Where(b => firsts.Any(a => together(a, b)))];
            if (keptFirsts.Count == 0 || keptSeconds.Count == 0)
            {
                return null;
            }
            var narrowed = keptFirsts.Count < firsts.Count ? spec.With(first, [.. keptFirsts.Cast<object>()]) : spec;
            return keptSeconds.Count < seconds.Count ? narrowed.With(second, [.. keptSeconds.Cast<object>()]) : narrowed;
        });

    /// <summary>
    /// Several choice settings whose values have to go together, given the rest of the spec: each is
    /// narrowed to the values in some combination that goes together of those the spec allows.
    /// </summary>
    public static SpecRule Together(IReadOnlyList<ISetting> settings, Func<LanguageSpec, IReadOnlyList<object>, bool> together, string says) => new Narrowing(says, spec =>
    {
        List<IReadOnlyList<object>> allowed = [.. settings.Select(s => spec.Allowed(s) ?? s.AllValues!)];
        List<HashSet<object>> kept = [.. settings.Select(_ => new HashSet<object>())];
        void Try(IReadOnlyList<object> values)
        {
            //most specs keep every value within a few combinations, so the rest needn't be tried
            if (kept.Zip(allowed).All(k => k.First.Count == k.Second.Count))
            {
                return;
            }
            if (values.Count < settings.Count)
            {
                foreach (var value in allowed[values.Count])
                {
                    Try([.. values, value]);
                }
            }
            else if (together(spec, values))
            {
                foreach (var (set, value) in kept.Zip(values))
                {
                    set.Add(value);
                }
            }
        }
        Try([]);
        return kept[0].Count == 0 ? null : settings.Select((setting, i) => (Setting: setting, Index: i)).Where(s => kept[s.Index].Count < allowed[s.Index].Count)
            .Aggregate(spec, (narrowed, s) => narrowed.With(s.Setting, [.. allowed[s.Index].Where(kept[s.Index].Contains)]));
    });

    /// <summary>The conditions a spec puts on what a stage draws.</summary>
    public static SpecRule On<T>(Stage<T> stage, Func<LanguageSpec, IEnumerable<Condition<T>>> conditions) =>
        new Conditions(spec => conditions(spec));

    /// <summary>
    /// A rule that narrows the values settings can take. Narrow gives the spec narrowed, the same
    /// spec if there's nothing to narrow, or null if a setting is left no value at all.
    /// </summary>
    public sealed record Narrowing(string Says, Func<LanguageSpec, LanguageSpec?> Narrow) : SpecRule;

    /// <summary>A rule that puts conditions on what stages draw.</summary>
    public sealed record Conditions(Func<LanguageSpec, IEnumerable<ICondition>> Implied) : SpecRule;
}

/// <summary>
/// What a spec comes to once its rules are applied: the spec with each setting narrowed to the values
/// the others leave it, the conditions they put on what stages draw, and what can't be met at all.
/// </summary>
public sealed class Implications(LanguageSpec spec, IReadOnlyList<ICondition> conditions, IReadOnlyList<string> problems)
{
    public LanguageSpec Spec { get; } = spec;
    public IReadOnlyList<ICondition> Conditions { get; } = conditions;
    public IReadOnlyList<string> Problems { get; } = problems;

    public IReadOnlyList<Condition<T>> For<T>(Stage<T> stage) => [.. Conditions.OfType<Condition<T>>().Where(c => c.Stage == stage)];
}

/// <summary>The rules a spec has to keep to, besides each setting's own values.</summary>
public static class SpecRules
{
    //what sound changes need of the inventories, which come before the rules, since they use them
    private static readonly IReadOnlyList<SoundNeed<Vowel>> VowelNeeds =
    [
        SoundNeed<Vowel>.Of(Settings.CompensatoryLengthening, on => on ? HasLong : null, "compensatory-lengthening needs long vowels."),
        SoundNeed<Vowel>.Of(Settings.OpenSyllableLengthening, on => on ? HasLong : null, "open-syllable-lengthening needs long vowels."),
        SoundNeed<Vowel>.Of(Settings.UnstressedShortening, on => on ? HasLong : null, "unstressed-shortening needs long vowels."),
        SoundNeed<Vowel>.Of(Settings.DiphthongFormation, on => on ? HasDiphthong : null, "diphthong-formation needs a diphthong."),
        SoundNeed<Vowel>.Of(Settings.UnstressedMonophthongization, on => on ? HasDiphthong : null, "unstressed-monophthongization needs a diphthong."),
        SoundNeed<Vowel>.Of(Settings.UnstressedVowels, kind => kind switch
            {
                UnstressedVowels.Reduction => vowels => vowels.Contains(Vowel.ə),
                UnstressedVowels.Raising => vowels => vowels.Any(v => v.Height is VowelHeight.CloseMid or VowelHeight.OpenMid) && vowels.Contains(Vowel.i) && vowels.Contains(Vowel.u),
                _ => null,
            },
            "Unstressed reduction needs ə, and unstressed raising a mid vowel besides i and u."),
        //an ablaut puts one plain vowel in the root, and another where the root has that one already
        SoundNeed<Vowel>.Of(Settings.PluralProcess, kind => kind == ProcessKind.Ablaut ? vowels => Ablaut.Possible(vowels, 1) : null,
            "A plural said by ablaut puts another vowel in the root, so it needs two short vowels that aren't diphthongs."),
        SoundNeed<Vowel>.Of(Settings.VowelHarmony, kind => SoundChange.Harmonies.Single(h => h.Kind == kind).Change is { } harmony ? harmony.CanApplyTo : null,
            "Vowel harmony needs a pair of vowels it can match: front-back harmony a front vowel and its back partner, like i and u, and tongue-root harmony e and ɛ or o and ɔ."),
    ];

    private static readonly IReadOnlyList<SoundNeed<Consonant>> ConsonantNeeds =
    [
        SoundNeed<Consonant>.Of(Settings.GlideFormation, on => on ? HasGlide : null, "glide-formation needs j or w."),
        SoundNeed<Consonant>.Of(Settings.VernersLaw, on => on ? SoundChange.HasFricativePair : null,
            "verners-law needs a voiceless fricative and its voiced counterpart, like s and z or f and v."),
        SoundNeed<Consonant>.Of(Settings.HiatusResolution, kind => kind switch
            {
                HiatusResolution.GlideInsertion => HasGlide,
                HiatusResolution.GlottalInsertion => consonants => consonants.Contains(Consonant.ʔ) || consonants.Contains(Consonant.h),
                _ => null,
            },
            "Glide insertion needs j or w, and glottal insertion ʔ or h."),
        SoundNeed<Consonant>.Of(Settings.PluralProcess, kind => kind == ProcessKind.Mutation ? consonants => Mutation.Among(consonants).Count > 0 : null,
            "A plural said by mutation needs two consonants that can change the same way to others the language has, like p and t to b and d."),
    ];

    public static IReadOnlyList<SpecRule> All { get; } =
    [
        .. InventoryRules(Settings.VowelInventory),
        .. InventoryRules(Settings.ConsonantInventory),
        //a restriction is only ever drawn for a template with a coda, and means nothing without one
        SpecRule.Together(Settings.SyllableTemplate, Settings.CodaRestriction,
            (template, codas) => codas == CodaRestriction.Any || template.Slots.Contains(Slot.Final),
            $"A coda restriction needs a syllable template with a coda: {CodaTemplates}."),
        //with the verb before its object, between them is just before the verb, which WALS has no
        //languages with obliques in either
        SpecRule.Together(Settings.ConstituentOrder, Settings.ObliquePosition,
            (order, position) => position != ObliquePosition.BetweenObjectAndVerb || WordOrder.ObjectPrecedesVerb(order),
            "Obliques can only go between the object and the verb where the object comes first: SOV, OVS or OSV."),

        //a case is named for the head of the region it marks, so a role whose region another heads
        //has none of its own: a recipient joined to the possessor is marked by the genitive
        .. RoleMap.Roles.Where(r => RoleMap.CaseFor(r) is not null).Select(role => SpecRule.On(Settings.RoleRegionStage, spec =>
            spec.Allowed(Settings.HasCase(RoleMap.CaseFor(role)!)) is [true]
                ? [new Condition<RoleRegions>(Settings.RoleRegionStage,
                    $"A {RoleMap.CaseFor(role)!.Name.ToLowerInvariant()} case needs the {Settings.Kebab(role)} to head its region, joined to no role above it on the role map.",
                    (regions, _) => regions.Regions.First(r => r.Contains(role)).Head == role, null)]
                : [])),

        //a localization goes with the case of the location's region, as Finnish -ssa is IN with the
        //locative, in a noun that inflects
        .. Settings.ConfigurationMarkers.Append(Settings.ConfigurationMarking).Select(marker => SpecRule.Together(Settings.Fusion, marker,
            (fusion, strategy) => strategy != ConfigurationStrategy.Case || fusion != Fusion.Isolating,
            $"{marker.Name} can only be Case where nouns inflect, so fusion can't be Isolating.")),
        /*
          a configuration can only be marked in a way some arrangement of the map's edges allows,
          given the spec's other markers and edges: against, which reaches at only through on, can't
          be said like at where on has a marker of its own. Narrowing it to what's left lets the rules
          for spatial cases see a case the spec only implies
         */
        new SpecRule.Narrowing("No arrangement of the configuration map's edges fits the markers the spec fixes.", NarrowMarkersToTheMap),
        SpecRule.On(Settings.RoleRegionStage, spec => NeedsSpatialCase(spec)
            ? [new Condition<RoleRegions>(Settings.RoleRegionStage, "A spatial case needs a case on the location's region, and the spec rules out the case it would have.",
                (regions, _) => spec.Allowed(Settings.HasCase(LocationCase(regions.Regions))) is not [false], null)]
            : []),
        SpecRule.On(Settings.CaseStage, spec => NeedsSpatialCase(spec)
            ? [new Condition<CaseSystem>(Settings.CaseStage, "A spatial case needs a case on the location's region.",
                (system, _) => system.Cases.Contains(LocationCase(system.Regions)),
                (system, _) => system with { Cases = CaseSystem.Ordered([.. system.Cases, LocationCase(system.Regions)]) })]
            : []),

        //'have' says that something is or makes a perfect only where it says what someone has
        SpecRule.Together(Settings.PredicativePossession, Settings.ExistentialVerb,
            (possession, verb) => verb != ExistentialVerbKind.Have || possession == PredicativePossession.Have,
            "An existential with 'have' needs a language that says what someone has with 'have', so predicative-possession has to be Have."),
        SpecRule.Together(Settings.PredicativePossession, Settings.Perfect,
            (possession, perfect) => perfect != AspectKind.Have || possession == PredicativePossession.Have,
            "A perfect with 'have' needs a language that says what someone has with 'have', so predicative-possession has to be Have."),
        //'have' takes what's said to be as its object, so it isn't in the subject's place and isn't agreed with
        SpecRule.Together(Settings.ExistentialVerb, Settings.ExistentialSubject,
            (verb, subject) => verb != ExistentialVerbKind.Have || subject != ExistentialSubjectKind.Pivot,
            "An existential with 'have' takes what's said to be as its object, so existential-subject can't be Pivot."),
        SpecRule.Together(Settings.ExistentialVerb, Settings.ExistentialAgreement,
            (verb, agrees) => verb != ExistentialVerbKind.Have || !agrees,
            "An existential with 'have' takes what's said to be as its object, so it can't agree with it."),
        SpecRule.Together(Settings.ExistentialSubject, Settings.ExistentialAgreement,
            (subject, agrees) => subject != ExistentialSubjectKind.Pivot || agrees,
            "An existential with what's said to be in the subject's place agrees with it, as with any subject, so existential-agreement can't be false."),

        //an isolating language has no affixes, so it marks with words what another might with affixes
        SpecRule.Together(Settings.Fusion, Settings.Negation,
            (fusion, negation) => fusion != Fusion.Isolating || negation is not (NegationStrategy.Prefix or NegationStrategy.Suffix),
            "Negation can only be a prefix or suffix where words take affixes, so fusion can't be Isolating."),
        //classes differ in their affixes, so an isolating language has one of each
        SpecRule.Together(Settings.Fusion, Settings.Declensions, (fusion, count) => fusion != Fusion.Isolating || count == 1,
            "Declensions differ in their affixes, so more than one needs words that take affixes, and fusion can't be Isolating."),
        SpecRule.Together(Settings.Fusion, Settings.Conjugations, (fusion, count) => fusion != Fusion.Isolating || count == 1,
            "Conjugations differ in their affixes, so more than one needs words that take affixes, and fusion can't be Isolating."),
        SpecRule.Together(Settings.NounNumber, Settings.PluralProcess, (number, process) => process == ProcessKind.None || number != NounNumber.None,
            "A plural said by its stem needs a plural, so noun-number can't be None."),
        SpecRule.Together(Settings.Reduplication, Settings.PluralProcess, (reduplication, process) => process != ProcessKind.Reduplication || reduplication != ProductiveReduplication.None,
            "A plural said by reduplication needs reduplication, so it can't be None."),
        SpecRule.Together(Settings.InitialMutation, Settings.PluralProcess, (mutation, process) => process != ProcessKind.Mutation || mutation,
            "A plural said by mutation needs mutation."),
        SpecRule.Together(Settings.Reduplication, Settings.ImperfectiveReduplication, (reduplication, reduplicated) => !reduplicated || reduplication != ProductiveReduplication.None,
            "An imperfective said by reduplication needs reduplication, so it can't be None."),
        SpecRule.Together(Settings.Viewpoint, Settings.ImperfectiveReduplication, (aspect, reduplicated) => !reduplicated || aspect,
            "An imperfective said by reduplication needs aspect."),
        SpecRule.Together(Settings.Fusion, Settings.VerbStems, (fusion, stems) => fusion != Fusion.Isolating || stems == VerbStems.None,
            "Verbs keep a stem besides the plain one only where words inflect, so fusion can't be Isolating."),
        SpecRule.Together(Settings.Tenses, Settings.VerbStems, (tenses, stems) => stems is not (VerbStems.Tense or VerbStems.TenseAndAspect) || tenses != Tenses.None,
            "A past stem needs a past, so tense can't be None."),
        SpecRule.Together(Settings.Viewpoint, Settings.VerbStems, (aspect, stems) => stems is not (VerbStems.Aspect or VerbStems.TenseAndAspect) || aspect,
            "A perfective stem needs aspect."),
        SpecRule.Together(Settings.Fusion, Settings.PluralStem, (fusion, stem) => fusion != Fusion.Isolating || !stem,
            "Nouns keep a plural stem only where words inflect, so fusion can't be Isolating."),
        SpecRule.Together(Settings.NounNumber, Settings.PluralStem, (number, stem) => !stem || number != NounNumber.None,
            "A plural stem needs a plural, so noun-number can't be None."),
        SpecRule.Together(Settings.Declensions, Settings.DeclensionBasis, ClassesSorted,
            "declension-basis is None just where there's one declension, and Shape sorts nouns into three at most."),
        SpecRule.Together([Settings.SyllableTemplate, Settings.Declensions, Settings.DeclensionBasis], ShapeSortsClasses,
            "Shape sorts words into three classes only where a syllable can have a coda, and otherwise into two."),
        SpecRule.Together([Settings.SyllableTemplate, Settings.Conjugations, Settings.ConjugationBasis], ShapeSortsClasses,
            "Shape sorts words into three classes only where a syllable can have a coda, and otherwise into two."),
        SpecRule.Together(Settings.Conjugations, Settings.ConjugationBasis, ClassesSorted,
            "conjugation-basis is None just where there's one conjugation, and Shape sorts verbs into three at most."),
        SpecRule.Together(Settings.Genders, Settings.DeclensionBasis, (genders, basis) => basis != InflectionClassBasis.Gender || genders != NounGenders.None,
            "Declensions can only follow gender where nouns have one, so genders can't be None."),
        SpecRule.Together([Settings.Genders, Settings.Declensions, Settings.DeclensionBasis],
            (_, values) => values is not [NounGenders genders, int count, InflectionClassBasis basis] || basis != InflectionClassBasis.Gender || count <= GenderCount(genders),
            "Declensions that follow gender can't outnumber the genders."),
        //the genders are drawn before the declensions, so ones that follow gender need enough of them, unless shape can sort them instead
        SpecRule.On(Settings.GenderStage, spec => spec.Allowed(Settings.DeclensionBasis) is { } bases && bases.Contains(InflectionClassBasis.Gender)
            && bases.All(b => b is InflectionClassBasis.Gender or InflectionClassBasis.Shape) && Allowed(spec, Settings.Declensions).Min() is var least
            ? [new Condition<GenderSystem>(Settings.GenderStage, $"Declensions that follow gender need {least} genders or more.", (genders, earlier) => genders.Values.Count >= least
                || bases.Contains(InflectionClassBasis.Shape) && earlier.Of(Settings.SyllableStage) is { } shape && least <= InflectionClasses.ByShape.Most(shape.Template), null)]
            : []),
        //the syllables are drawn before the classes, so three by shape need a template with a coda
        SpecRule.On(Settings.SyllableStage, spec => spec.Allowed(Settings.DeclensionBasis) is [InflectionClassBasis.Shape] && spec.Allowed(Settings.Declensions) is [3]
            || spec.Allowed(Settings.ConjugationBasis) is [InflectionClassBasis.Shape] && spec.Allowed(Settings.Conjugations) is [3]
            ? [new Condition<SyllableShape>(Settings.SyllableStage, "Three classes by shape need a syllable template with a coda, so that a root can end in a consonant.",
                (shape, _) => InflectionClasses.ByShape.Most(shape.Template) == 3, null)]
            : []),
        /*
          classes differ in their affixes, so more than one needs an affix left once a change to the
          stem has taken the place of the markers it does. Each stage before the classes has to leave
          one possible for those after it
         */
        SpecRule.Together([Settings.Alignment, Settings.NounNumber, Settings.PluralProcess, Settings.ZeroSingular, Settings.Declensions], DeclensionsHaveAnAffix,
            "More than one declension needs an affix to differ in: one for a case, or for a number that no copy of the stem says in its place."),
        SpecRule.Together([Settings.Fusion, Settings.ZeroPresent, Settings.Tenses, Settings.Viewpoint, Settings.VerbAgreement, Settings.ImperfectiveReduplication, Settings.Conjugations],
            ConjugationsHaveAnAffix,
            "More than one conjugation needs an affix to differ in: one for agreement, or for a tense or an aspect that no change to the stem says in its place."),
        new SpecRule.Conditions(DeclensionConditions),
        new SpecRule.Conditions(ConjugationConditions),
        //where every process a spec allows the plural needs the language to have it, the morphology has to have one
        SpecRule.On(Settings.MorphologyStage, spec => spec.Allowed(Settings.PluralProcess) is { Count: > 1 } processes && !processes.Contains(ProcessKind.None)
            ? [new Condition<MorphologicalProfile>(Settings.MorphologyStage, "A plural said by reduplication or mutation needs a language that has it.",
                (morphology, earlier) => processes.Cast<ProcessKind>().Any(p => CanSayPlural(p, morphology, earlier)), null)]
            : []),
        SpecRule.Together(Settings.Fusion, Settings.CompoundLinker,
            (fusion, linker) => fusion != Fusion.Isolating || !linker,
            "A compound's linker is an affix, so it needs words that take affixes, and fusion can't be Isolating."),
        SpecRule.Together(Settings.Compound, Settings.CompoundLinker,
            (compounds, linker) => compounds is CompoundForm.ModifierHead or CompoundForm.HeadModifier || !linker,
            "A linker joins a compound's two roots in one word, so compounds can't be Phrase or Root."),
        SpecRule.Together(Settings.Compound, Settings.AgentNoun,
            (compounds, agent) => compounds is CompoundForm.ModifierHead or CompoundForm.HeadModifier || agent != AgentNounForm.Compound,
            "An agent noun as a compound with 'person' needs compounds that are words, since a verb can't be a possessor, so compounds can't be Phrase or Root."),
        SpecRule.Together(Settings.Fusion, Settings.AgentNoun,
            (fusion, agent) => fusion != Fusion.Isolating || agent != AgentNounForm.Affix,
            "An agent noun can only be made with an affix where words take affixes, so fusion can't be Isolating."),
        //the morphology is drawn before the compounds, so where agent nouns can't be roots, a language without affixes needs compounds that are words
        SpecRule.On(Settings.CompoundStage, spec => spec.Allowed(Settings.AgentNoun) is { } agents && !agents.Contains(AgentNounForm.Root)
            ? [new Condition<Compounds>(Settings.CompoundStage, "Agent nouns that aren't roots of their own need affixes, or compounds that are words.",
                (compounds, earlier) => compounds is Compounds.Words || earlier.Of(Settings.MorphologyStage) is not { Fusion: Fusion.Isolating }, null)]
            : []),
        SpecRule.Together(Settings.Fusion, Settings.Causative,
            (fusion, causative) => fusion != Fusion.Isolating || causative != CausativeMarking.Affix,
            "A causative can only be an affix where words take affixes, so fusion can't be Isolating."),
        SpecRule.Together(Settings.Fusion, Settings.Middle,
            (fusion, middle) => fusion != Fusion.Isolating || !middle,
            "A middle is an affix, so it needs words that take affixes, and fusion can't be Isolating."),
        SpecRule.Together(Settings.Fusion, Settings.Alternation,
            (fusion, lean) => fusion != Fusion.Isolating || lean is not (AlternationLean.Causative or AlternationLean.Anticausative),
            "Leaning toward marking one side of a pair needs its affix, so fusion can't be Isolating."),
        SpecRule.Together(Settings.Fusion, Settings.Reciprocal,
            (fusion, reciprocal) => fusion != Fusion.Isolating || reciprocal != ReciprocalForm.Affix,
            "An isolating language has no affixes, so no reciprocal affix."),
        SpecRule.Together(Settings.Fusion, Settings.HasAntipassive,
            (fusion, antipassive) => fusion != Fusion.Isolating || !antipassive,
            "An isolating language has no affixes, so no antipassive."),
        SpecRule.Together(Settings.Causative, Settings.Alternation,
            (causative, lean) => causative == CausativeMarking.Affix || lean != AlternationLean.Causative,
            "Leaning toward marking the caused side needs a causative affix, so causative can't be Periphrastic."),
        SpecRule.Together(Settings.Middle, Settings.Alternation,
            (middle, lean) => middle || lean != AlternationLean.Anticausative,
            "Leaning toward marking the uncaused side needs a middle, so middle can't be false."),
        SpecRule.Together(Settings.Fusion, Settings.Becoming,
            (fusion, becoming) => fusion != Fusion.Isolating || becoming != BecomingMarking.Affix,
            "Becoming can only be an affix where words take affixes, so fusion can't be Isolating."),
        SpecRule.Together(Settings.Fusion, Settings.PolarQuestions,
            (fusion, polar) => fusion != Fusion.Isolating || polar is not (PolarQuestion.Prefix or PolarQuestion.Suffix),
            "Polar questions can only be marked by a prefix or suffix where words take affixes, so fusion can't be Isolating."),
        SpecRule.Together(Settings.Fusion, Settings.PossessiveMarking,
            (fusion, marking) => fusion != Fusion.Isolating || marking is not (PossessiveMarking.Head or PossessiveMarking.Double),
            "Possession can only be marked on the possessed noun where words take affixes, so fusion can't be Isolating."),
        SpecRule.Together(Settings.Fusion, Settings.Comparative,
            (fusion, kind) => fusion != Fusion.Isolating || kind != MarkerKind.Affix,
            "A comparative can only be an affix where words take affixes, so fusion can't be Isolating."),
        SpecRule.Together(Settings.Fusion, Settings.Similative,
            (fusion, kind) => fusion != Fusion.Isolating || kind != MarkerKind.Affix,
            "A similative can only be an affix where words take affixes, so fusion can't be Isolating."),
        .. Settings.ModalMarkers.Select(marker => SpecRule.Together(Settings.Fusion, marker,
            (fusion, kind) => fusion != Fusion.Isolating || kind != ModalKind.Affix,
            $"{marker.Name} can only be an affix where words take affixes, so fusion can't be Isolating.")),
        .. Settings.AspectMarkers.Select(marker => SpecRule.Together(Settings.Fusion, marker,
            (fusion, kind) => fusion != Fusion.Isolating || kind != AspectKind.Affix,
            $"{(marker.Name.StartsWith('i') ? "An" : "A")} {marker.Name} can only be an affix where words take affixes, so fusion can't be Isolating.")),
        SpecRule.Together(Settings.Fusion, Settings.DefiniteArticle,
            (fusion, kind) => fusion != Fusion.Isolating || kind != DefiniteArticleKind.Affix,
            "A definite article can only be an affix where words take affixes, so fusion can't be Isolating."),
        SpecRule.Together(Settings.Fusion, Settings.IndefiniteArticle,
            (fusion, kind) => fusion != Fusion.Isolating || kind != IndefiniteArticleKind.Affix,
            "An indefinite article can only be an affix where words take affixes, so fusion can't be Isolating."),
        //a polite 'you' comes from somewhere just where there is one, and the highest of three degrees
        //is never the second person plural, which is the middle one
        SpecRule.Together(Settings.PolitePronouns, Settings.PoliteSource,
            (degrees, source) => (degrees == PoliteDegrees.None) == (source == PoliteSource.None) && !(degrees == PoliteDegrees.Three && source == PoliteSource.SecondPlural),
            "A polite-source is None just where polite-pronouns is None, and isn't SecondPlural with Three, whose middle degree that is."),
        //a register is marked just where there's one beside the plain, and only by an affix where words take them
        SpecRule.Together(Settings.PoliteVerbs, Settings.PoliteVerbMarker, (degrees, marking) => (degrees == PoliteDegrees.None) == (marking == RegisterMarking.None),
            "A polite-verb-marker is None just where polite-verbs is None."),
        SpecRule.Together(Settings.Fusion, Settings.PoliteVerbMarker, (fusion, marking) => fusion != Fusion.Isolating || marking != RegisterMarking.Affix,
            "A polite-verb-marker can only be an Affix where words take affixes, so fusion can't be Isolating."),
        //an honored subject's or noun's mark is an affix only where words take them
        SpecRule.Together(Settings.Fusion, Settings.SubjectHonorific, (fusion, marking) => fusion != Fusion.Isolating || marking != SubjectHonorificMarking.Affix,
            "A subject-honorific can only be an Affix where words take affixes, so fusion can't be Isolating."),
        SpecRule.Together(Settings.Fusion, Settings.NounHonorific, (fusion, marking) => fusion != Fusion.Isolating || marking != NounHonorificMarking.Affix,
            "A noun-honorific can only be an Affix where words take affixes, so fusion can't be Isolating."),
        //an act toward someone honored takes an affix only beside one for an honored subject, as Middle Korean's did
        SpecRule.Together(Settings.Fusion, Settings.TargetHonorific, (fusion, marking) => fusion != Fusion.Isolating || marking != TargetHonorificMarking.Affix,
            "A target-honorific can only be an Affix where words take affixes, so fusion can't be Isolating."),
        SpecRule.Together(Settings.SubjectHonorific, Settings.TargetHonorific, (subject, target) => subject == SubjectHonorificMarking.Affix || target != TargetHonorificMarking.Affix,
            "A target-honorific can only be an Affix beside one for an honored subject, so subject-honorific has to be Affix."),
        SpecRule.Together(Settings.Imperatives, Settings.ProhibitiveUsesImperative, (imperatives, uses) => !uses || imperatives != ImperativeKind.None,
            "A prohibitive can only use the imperative where there is one, so imperatives can't be None."),
        //hortatives like the imperative are like it in both numbers, which needs an imperative for both
        SpecRule.Together(Settings.Imperatives, Settings.Hortatives,
            (imperatives, hortatives) => hortatives != HortativeForms.LikeImperative || imperatives is ImperativeKind.SingularAndPlural or ImperativeKind.OneForBoth,
            "Hortatives can only be LikeImperative where there's an imperative for both numbers, so imperatives has to be SingularAndPlural or OneForBoth."),
        //an article agreeing in gender needs genders to agree in, and an article of its own: 'one'
        //agrees in nothing
        SpecRule.Together(Settings.Genders, Settings.ArticleGenderAgreement, (genders, agrees) => !agrees || genders != NounGenders.None,
            "An article can only agree in gender where nouns have genders, so genders can't be None."),
        new SpecRule.Narrowing("An article can only agree in gender where there's one that can: a definite article, or an indefinite one that isn't the word for 'one'.", spec =>
        {
            var definites = (spec.Allowed(Settings.DefiniteArticle) ?? Settings.DefiniteArticle.AllValues!).Cast<DefiniteArticleKind>().ToList();
            var indefinites = (spec.Allowed(Settings.IndefiniteArticle) ?? Settings.IndefiniteArticle.AllValues!).Cast<IndefiniteArticleKind>().ToList();
            var agreeing = (spec.Allowed(Settings.ArticleGenderAgreement) ?? Settings.ArticleGenderAgreement.AllValues!).Cast<bool>().ToList();
            var noDefinite = definites is [DefiniteArticleKind.None];
            var noIndefinite = indefinites.All(i => i is IndefiniteArticleKind.None or IndefiniteArticleKind.One);
            //each narrowing returns the same spec once there's nothing left to narrow, so closing reaches a fixpoint
            List<object> agreeingIndefinites = [.. indefinites.Where(i => i is IndefiniteArticleKind.Word or IndefiniteArticleKind.Affix).Cast<object>()];
            List<object> someDefinite = [.. definites.Where(d => d != DefiniteArticleKind.None).Cast<object>()];
            if (!agreeing.Contains(false))
            {
                return noDefinite && noIndefinite ? null
                    : noDefinite && agreeingIndefinites.Count < indefinites.Count ? spec.With(Settings.IndefiniteArticle, agreeingIndefinites)
                    : noIndefinite && someDefinite.Count < definites.Count ? spec.With(Settings.DefiniteArticle, someDefinite)
                    : spec;
            }
            return noDefinite && noIndefinite && agreeing.Count > 1 ? spec.With(Settings.ArticleGenderAgreement, [false]) : spec;
        }),
        SpecRule.Together(Settings.Fusion, Settings.DemonstrativePosition,
            (fusion, position) => fusion != Fusion.Isolating || position is not (ExponentPosition.Prefix or ExponentPosition.Suffix),
            "A demonstrative can only be an affix where words take affixes, so fusion can't be Isolating."),
        SpecRule.Together(Settings.Genders, Settings.DemonstrativeGenderAgreement, (genders, agrees) => !agrees || genders != NounGenders.None,
            "A demonstrative can only agree in gender where nouns have genders, so genders can't be None."),
        //an affix can't stand alone for a noun
        SpecRule.Together(Settings.DemonstrativePosition, Settings.DemonstrativePronounsOwnStem,
            (position, own) => own || position is not (ExponentPosition.Prefix or ExponentPosition.Suffix),
            "A demonstrative that's an affix can't stand alone, so demonstrative-pronouns-own-stem can't be false."),
        //an article that's the demonstrative can't go beside it again
        SpecRule.Together(Settings.DefiniteArticle, Settings.ArticleWithDemonstrative,
            (kind, with) => !with || kind is DefiniteArticleKind.Word or DefiniteArticleKind.Affix,
            "Only a definite article of its own, a word or an affix, can stay beside a demonstrative."),
        //and with 'with' joins only nouns, never clauses
        SpecRule.Together(Settings.AndIsWith, Settings.ClauseAnd, (with, clauses) => !with || clauses != ClauseAnd.SameAsNouns,
            "Clauses can only be joined like nouns where 'and' between nouns isn't 'with', which doesn't join clauses."),
        .. Settings.SubordinatorPositions.Select(position => SpecRule.Together(Settings.Fusion, position,
            (fusion, at) => fusion != Fusion.Isolating || at != ExponentPosition.Suffix,
            $"{position.Name} can only be a suffix where words take affixes, so fusion can't be Isolating.")),
        SpecRule.Together(Settings.Fusion, Settings.PropositionComplementizer,
            (fusion, at) => fusion != Fusion.Isolating || at != ComplementizerPosition.Suffix,
            "proposition-complementizer can only be a suffix where words take affixes, so fusion can't be Isolating."),
        SpecRule.Together(Settings.Fusion, Settings.EventComplementizer,
            (fusion, at) => fusion != Fusion.Isolating || at != ComplementizerPosition.Suffix,
            "event-complementizer can only be a suffix where words take affixes, so fusion can't be Isolating."),
        SpecRule.Together(Settings.Fusion, Settings.Desiderative,
            (fusion, kind) => fusion != Fusion.Isolating || kind != DesiderativeKind.Affix,
            "'Want' can only be an affix where words take affixes, so fusion can't be Isolating."),
        SpecRule.Together(Settings.Fusion, Settings.Relativizer,
            (fusion, kind) => fusion != Fusion.Isolating || kind != RelativizerKind.Affix,
            "A relativizer can only be an affix where words take affixes, so fusion can't be Isolating."),
        SpecRule.Together(Settings.PropositionComplementizer, Settings.Quotative,
            (position, quotative) => quotative != QuotativeKind.Complementizer || position != ComplementizerPosition.None,
            "A quotation can only be marked with the complementizer where a proposition has one, so proposition-complementizer can't be None."),
        //subordinators joined by an edge share a marker, and so its position
        .. SubordinatorMap.Edges.Select(e => (e.First, e.Second)).Select(edge => new SpecRule.Narrowing(
            $"Subordinators joined by an edge share a marker, so {edge.First.ToString().ToLowerInvariant()} and {edge.Second.ToString().ToLowerInvariant()} can't be joined when they're marked in different places.",
            spec => SharedMarker(spec, Settings.SubordinatorOf(edge.First), Settings.SubordinatorOf(edge.Second), Settings.SubordinatorEdge(edge.First, edge.Second)))),
        /*
          and where an edge is left free, a draw that joins subordinators the spec allows different
          positions has to give their region one they all allow, or writing each position in turn
          would move the whole region to the last one written
         */
        SpecRule.On(Settings.SubordinationStage, spec => SubordinatorMap.Subordinators.Any(s => spec.Allowed(Settings.SubordinatorOf(s)) is not null)
            ? [new Condition<Subordination>(Settings.SubordinationStage, "Subordinators that share a marker need a position the spec allows each of them.",
                (subordination, _) => SubordinatorMap.Subordinators.All(s => spec.Allowed(Settings.SubordinatorOf(s)) is not { } allowed || allowed.Contains(subordination.Markers[s].Marker.Position)),
                (subordination, _) => WithSharedPositions(spec, subordination))]
            : []),
        //modalities joined by an edge share a marker, so an edge fixed joined narrows them to the
        //kinds they can share, and two that can't share one can't be joined
        .. ModalityMap.Edges.Select(e => (e.First, e.Second)).Select(edge => new SpecRule.Narrowing(
            $"Modalities joined by an edge share a marker, so {edge.First.Name.ToLowerInvariant()} and {edge.Second.Name.ToLowerInvariant()} can't be joined when they're marked differently.",
            spec => SharedMarker(spec, Settings.ModalOf(edge.First), Settings.ModalOf(edge.Second), Settings.ModalityEdge(edge.First, edge.Second)))),
        //only an affix on the possessed noun has a side
        SpecRule.Together(Settings.PossessiveMarking, Settings.PossessiveAffixes,
            (marking, position) => position == ExponentPosition.Suffix || marking is PossessiveMarking.Head or PossessiveMarking.Double,
            "Possessive affixes can only be prefixes where possession is marked on the possessed noun: Head or Double."),

        //a configuration's marker belongs to its region, and a region with At in it has none
        SpecRule.On(Settings.ConfigurationRegionStage, ConfigurationConditions),

        //a change that works on codas needs syllables that have them, and devoicing or weakening a
        //coda needs one that can be an obstruent
        .. new[] { Settings.FinalDevoicing, Settings.CodaDevoicing, Settings.CodaWeakening, Settings.CompensatoryLengthening, Settings.ClosedSyllableLaxing, Settings.Syncope, Settings.PretonicSyncope,
            Settings.Apocope }
            .Select(change => SpecRule.Together(Settings.SyllableTemplate, change, (template, on) => !on || HasCodas(template),
                $"{change.Name} needs a syllable template with a coda: {CodaTemplates}.")),
        .. new[] { Settings.CodaDevoicing, Settings.CodaWeakening }.Select(change => SpecRule.Together(Settings.CodaRestriction, change,
            (codas, on) => !on || codas == CodaRestriction.Any, $"{change.Name} needs codas that can be any consonant, so coda-restriction must be Any.")),
        //only a stored accent retracts, so retraction needs accents to store
        SpecRule.Together(Settings.FreeStress, Settings.AccentRetraction, (free, on) => !on || free,
            "accent-retraction needs free stress, since only an accent a root stores moves."),
        //syllable contact only matters across a coda, and a language repairs only the contacts it restricts
        SpecRule.Together(Settings.SyllableTemplate, Settings.SyllableContact, (template, contact) => contact == SyllableContact.Any || HasCodas(template),
            $"A syllable contact restriction needs a syllable template with a coda: {CodaTemplates}."),
        SpecRule.Together(Settings.SyllableContact, Settings.ContactRepair, (contact, repair) => repair == ContactRepair.None || contact != SyllableContact.Any,
            "A contact repair needs a syllable contact restriction, so syllable-contact can't be Any."),
        //a change applies across words only where the language has it within them
        .. Settings.ChangesAcrossWords.Select(c => SpecRule.Together(c.Has, c.Across, (has, across) => !across || has,
            $"{c.Across.Name} needs the change within words too, so {c.Has.Name} must be true.")),
        //final consonant loss silences obstruents closing a word, which needs codas that can be one
        SpecRule.Together(Settings.SyllableTemplate, Settings.FinalConsonantLoss, (template, on) => !on || HasCodas(template),
            $"final-consonant-loss needs a syllable template with a coda: {CodaTemplates}."),
        SpecRule.Together(Settings.CodaRestriction, Settings.FinalConsonantLoss, (codas, on) => !on || codas == CodaRestriction.Any,
            "final-consonant-loss needs codas that can be any consonant, so coda-restriction must be Any."),
        //and a change needs the sounds it works with
        .. VowelNeeds.SelectMany(need => NeedRules(need, Settings.VowelInventory)),
        .. ConsonantNeeds.SelectMany(need => NeedRules(need, Settings.ConsonantInventory)),

        //how many sounds an inventory has, last, so that a count written in keeps every sound the
        //spec requires and needs
        .. CountRules(Settings.VowelInventory, VowelNeeds),
        .. CountRules(Settings.ConsonantInventory, ConsonantNeeds),
    ];

    //a basis sorts just where there's more than one class, and shape three kinds of sound at most
    private static bool ClassesSorted(int count, InflectionClassBasis basis) =>
        (count == 1) == (basis == InflectionClassBasis.None) && (basis != InflectionClassBasis.Shape || count <= 3);

    //shape tells three classes apart only where a root can end in a consonant
    private static bool ShapeSortsClasses(LanguageSpec spec, IReadOnlyList<object> values) =>
        values is not [SyllableTemplate template, int count, InflectionClassBasis basis] || basis != InflectionClassBasis.Shape || count <= InflectionClasses.ByShape.Most(template);

    private static int GenderCount(NounGenders genders) => genders switch
    {
        NounGenders.None => 0,
        NounGenders.MasculineFeminine or NounGenders.AnimateInanimate => 2,
        NounGenders.MasculineFeminineNeuter => 3,
        _ => throw new ArgumentOutOfRangeException(nameof(genders), genders, null),
    };

    //whether a word inflecting for these has an affix left where changes to its stem replace these values' markers, each category having an affix of its own
    private static bool KeepsAnAffix(IReadOnlyList<InflectionalCategory> categories, ZeroMarking zeroMarking, IReadOnlyList<Grammeme> replaced) =>
        new InflectionalTemplate([.. categories.Select(c => new TemplateSlot([c], ExponentPosition.Suffix))]).HasAffix(zeroMarking, replaced);

    private static IEnumerable<T> Allowed<TStage, T>(LanguageSpec spec, Setting<TStage, T> setting) where T : notnull => (spec.Allowed(setting) ?? setting.AllValues!).Cast<T>();

    private static bool NeedsClasses<TStage>(LanguageSpec spec, Setting<TStage, int> classes) => !Allowed(spec, classes).Contains(1);

    private static bool HasNoObliqueCase(LanguageSpec spec) => Settings.CaseSettings.All(c => spec.Allowed(c) is [false]);

    //with an alignment, nouns have its core cases, and without one, they have a case only where they have one besides
    private static bool DeclensionsHaveAnAffix(LanguageSpec spec, IReadOnlyList<object> values) =>
        values is not [MorphosyntacticAlignment alignment, NounNumber number, ProcessKind process, bool zeroSingular, int count]
        || count == 1 || alignment != MorphosyntacticAlignment.None || !HasNoObliqueCase(spec)
        || KeepsAnAffix(Generator.NumberCategories(number), new ZeroMarking(zeroSingular, true, true, ThirdPersonZero.All), PluralProcess.Keeping(process).Replaced);

    //whether a language with this morphology, and the sounds drawn before it, can say its plural this way
    private static bool CanSayPlural(ProcessKind process, MorphologicalProfile morphology, Earlier earlier) => process switch
    {
        ProcessKind.None => true,
        ProcessKind.Reduplication => morphology.Reduplication != ProductiveReduplication.None,
        ProcessKind.Ablaut => earlier.Of(Settings.VowelStage) is not { } vowels || Ablaut.Possible(vowels, 1),
        ProcessKind.Mutation => morphology.InitialMutation && (earlier.Of(Settings.ConsonantStage) is not { } consonants || Mutation.Among(consonants).Count > 0),
        _ => throw new ArgumentOutOfRangeException(nameof(process), process, null),
    };

    /*
      what several declensions need of the stages before them. Nouns with no case have only number's
      affixes for them to differ in, which the spec can rule out, or allow only by a process the
      language lacks, or leave to a singular the language may not mark
     */
    private static IEnumerable<ICondition> DeclensionConditions(LanguageSpec spec)
    {
        if (!NeedsClasses(spec, Settings.Declensions))
        {
            yield break;
        }
        const string says = "More than one declension needs an affix to differ in: a case's, or a number's that no copy of the stem says in its place.";
        var numbers = Allowed(spec, Settings.NounNumber).ToList();
        var processes = Allowed(spec, Settings.PluralProcess).ToList();
        bool NumberKeepsOne(MorphologicalProfile morphology, Earlier earlier) => numbers.Any(number => processes.Any(process =>
            CanSayPlural(process, morphology, earlier) && KeepsAnAffix(Generator.NumberCategories(number), morphology.ZeroMarking, PluralProcess.Keeping(process).Replaced)));

        //a dual always keeps its affix, and so does a plural with no process, so there's something to check only where the spec allows neither
        if (!numbers.Contains(NounNumber.SingularDualPlural) && !(numbers.Contains(NounNumber.SingularPlural) && processes.Contains(ProcessKind.None)))
        {
            var noObliqueCase = HasNoObliqueCase(spec);
            if (noObliqueCase && spec.Allowed(Settings.Alignment) is [MorphosyntacticAlignment.None])
            {
                yield return new Condition<MorphologicalProfile>(Settings.MorphologyStage, says, NumberKeepsOne, null);
            }
            else if (noObliqueCase)
            {
                yield return new Condition<MorphosyntacticAlignment>(Settings.AlignmentStage, says,
                    (alignment, earlier) => alignment != MorphosyntacticAlignment.None || earlier.Of(Settings.MorphologyStage) is not { } morphology || NumberKeepsOne(morphology, earlier), null);
            }
            else
            {
                yield return new Condition<CaseSystem>(Settings.CaseStage, says,
                    (system, earlier) => system.Cases.Count > 0 || earlier.Of(Settings.MorphologyStage) is not { } morphology || NumberKeepsOne(morphology, earlier), null);
            }
        }
        yield return new Condition<NounTemplate>(Settings.NounTemplateStage, says, (nouns, earlier) => earlier.Of(Settings.MorphologyStage) is not { } morphology
            || processes.Any(process => CanSayPlural(process, morphology, earlier) && nouns.Template.HasAffix(morphology.ZeroMarking, PluralProcess.Keeping(process).Replaced)), null);
        yield return new Condition<PluralProcess>(Settings.PluralProcessStage, says, (plural, earlier) => earlier.Of(Settings.MorphologyStage) is not { } morphology
            || earlier.Of(Settings.NounTemplateStage) is not { } nouns || nouns.Template.HasAffix(morphology.ZeroMarking, plural.Replaced), null);
    }

    /*
      whether verbs like these have an affix left. An ablaut needs enough vowels, or its values keep
      their markers, so what a spec says of vowels matters: an exact inventory is what it is, and
      any other could be as small as the spec's count, or the two vowels of the smallest drawn
     */
    private static bool ConjugationsHaveAnAffix(LanguageSpec spec, IReadOnlyList<object> values) =>
        values is not [Fusion fusion, bool zeroPresent, Tenses tenses, bool aspect, bool agrees, bool reduplicates, int count]
        || count == 1 || (spec.Allowed(Settings.Vowels)?.Cast<IReadOnlyList<Vowel>>() ?? [[.. Ablaut.Targets(Vowel.All).Take(spec.Allowed(Settings.VowelCount)?.Cast<int>().Min() ?? 2)]])
            .Any(vowels => VerbsKeepAnAffix(fusion, new ZeroMarking(true, true, zeroPresent, ThirdPersonZero.All), vowels, tenses, aspect, agrees, reduplicates));

    private static bool VerbsKeepAnAffix(Fusion fusion, ZeroMarking zeroMarking, IReadOnlyList<Vowel> vowels, Tenses tenses, bool aspect, bool agrees, bool reduplicates)
    {
        var categories = Generator.VerbCategories(tenses, aspect, agrees);
        return (aspect || !reduplicates) && KeepsAnAffix(categories, zeroMarking, new VerbProcesses([.. Generator.AblautedIn(categories, fusion, vowels)], reduplicates).Replaced);
    }

    //what several conjugations need of the stages before them, as several declensions do
    private static IEnumerable<ICondition> ConjugationConditions(LanguageSpec spec)
    {
        if (!NeedsClasses(spec, Settings.Conjugations))
        {
            yield break;
        }
        const string says = "More than one conjugation needs an affix to differ in: one for agreement, or for a tense or an aspect that no change to the stem says in its place.";
        bool KeepOne(Fusion fusion, ZeroMarking zeroMarking, IReadOnlyList<Vowel> vowels) => Allowed(spec, Settings.Tenses).Any(tenses => Allowed(spec, Settings.Viewpoint).Any(aspect =>
            Allowed(spec, Settings.VerbAgreement).Any(agrees => Allowed(spec, Settings.ImperfectiveReduplication).Any(reduplicates =>
                VerbsKeepAnAffix(fusion, zeroMarking, vowels, tenses, aspect, agrees, reduplicates)))));

        //only an ablaut can leave none, and least where nothing else is marked, so there's something to check only where it would there
        var least = new ZeroMarking(true, true, true, ThirdPersonZero.All);
        if (!KeepOne(Fusion.Ablaut, least, Vowel.All))
        {
            if (!Allowed(spec, Settings.Fusion).Any(fusion => Allowed(spec, Settings.ZeroPresent).Any(zero => KeepOne(fusion, least with { Present = zero }, Vowel.All))))
            {
                yield return new Condition<IReadOnlyList<Vowel>>(Settings.VowelStage, says,
                    (vowels, _) => Allowed(spec, Settings.Fusion).Any(fusion => Allowed(spec, Settings.ZeroPresent).Any(zero => KeepOne(fusion, least with { Present = zero }, vowels))), null);
            }
            yield return new Condition<MorphologicalProfile>(Settings.MorphologyStage, says,
                (morphology, earlier) => earlier.Of(Settings.VowelStage) is not { } vowels || KeepOne(morphology.Fusion, morphology.ZeroMarking, vowels), null);
        }
        yield return new Condition<VerbTemplate>(Settings.VerbTemplateStage, says, (verbs, earlier) => earlier.Of(Settings.MorphologyStage) is not { } morphology
            || earlier.Of(Settings.VowelStage) is not { } vowels || Allowed(spec, Settings.ImperfectiveReduplication).Any(reduplicates => verbs.Template.HasAffix(morphology.ZeroMarking,
                new VerbProcesses([.. Generator.AblautedIn([.. verbs.Template.Categories], morphology.Fusion, vowels)], reduplicates).Replaced)), null);
        yield return new Condition<VerbProcesses>(Settings.VerbProcessStage, says, (processes, earlier) => earlier.Of(Settings.MorphologyStage) is not { } morphology
            || earlier.Of(Settings.VerbTemplateStage) is not { } verbs || verbs.Template.HasAffix(morphology.ZeroMarking, processes.Replaced), null);
    }

    /// <summary>
    /// The spec with its rules applied: each setting narrowed until no rule narrows any further, and
    /// the conditions the narrowed spec puts on what stages draw, with anything that can't be met.
    /// </summary>
    public static Implications Close(LanguageSpec spec)
    {
        var narrowed = spec;
        List<string> problems = [];
        /*
          a rule returns the spec it was given when it has nothing to narrow. One that returns a new
          spec every time would keep this going forever, so a few hundred passes, far more than any
          spec needs, means a rule is at fault
         */
        SpecRule.Narrowing? lastChanged = null;
        for (var (changed, pass) = (true, 0); changed && problems.Count == 0; pass++)
        {
            if (pass == 500)
            {
                throw new InvalidOperationException($"The spec's rules never settled: this one kept changing it. {lastChanged?.Says}");
            }
            changed = false;
            foreach (var rule in All.OfType<SpecRule.Narrowing>())
            {
                switch (rule.Narrow(narrowed))
                {
                    case null:
                        problems.Add(rule.Says);
                        break;
                    case var next when next != narrowed:
                        (narrowed, changed, lastChanged) = (next, true, rule);
                        break;
                }
            }
        }
        if (problems.Count > 0)
        {
            return new Implications(narrowed, [], [.. problems.Distinct()]);
        }
        List<ICondition> conditions = [.. All.OfType<SpecRule.Conditions>().SelectMany(r => r.Implied(narrowed))];
        problems.AddRange(conditions.GroupBy(c => c.Stage).Select(g => g.Key.Unmet(narrowed, [.. g])).OfType<string>());
        return new Implications(narrowed, conditions, problems);
    }

    /*
      each region of joined subordinators moved to the first position the spec allows all of them,
      where its own isn't one. A region with no such position is parted along the edges the spec
      leaves free, which its rules make sure leaves regions that have one, and the parts keep the
      region's form, homophones as languages have them
     */
    private static Subordination WithSharedPositions(LanguageSpec spec, Subordination subordination)
    {
        foreach (var region in SemanticMap.Regions(SubordinatorMap.Subordinators, subordination.Joined))
        {
            var setting = Settings.SubordinatorOf(region[0]);
            var allowed = region.Select(s => spec.Allowed(Settings.SubordinatorOf(s))).OfType<IReadOnlyList<object>>()
                .Aggregate((IEnumerable<object>)setting.AllValues!, (all, some) => all.Intersect(some)).ToList();
            if (allowed.Count == 0)
            {
                bool Kept((Subordinator First, Subordinator Second) edge) =>
                    !region.Contains(edge.First) || spec.Allowed(Settings.SubordinatorEdge(edge.First, edge.Second)) is [true];
                var parted = subordination with { Joined = [.. subordination.Joined.Where(Kept)] };
                return parted.Joined.Count < subordination.Joined.Count ? WithSharedPositions(spec, parted) : subordination;
            }
            if (!allowed.Contains(subordination.Markers[region[0]].Marker.Position))
            {
                subordination = setting.Write(subordination, [allowed[0]]);
            }
        }
        return subordination;
    }

    //two nodes of a semantic map joined by an edge share a marker, so an edge fixed joined narrows
    //them to the values they can share, and two that can't share one can't be joined
    private static LanguageSpec? SharedMarker(LanguageSpec spec, ISetting first, ISetting second, ISetting joined)
    {
        var firsts = spec.Allowed(first) ?? first.AllValues!;
        var seconds = spec.Allowed(second) ?? second.AllValues!;
        List<object> shared = [.. firsts.Intersect(seconds)];
        if (spec.Allowed(joined) is [true])
        {
            if (shared.Count == 0)
            {
                return null;
            }
            var narrowed = shared.Count < firsts.Count ? spec.With(first, shared) : spec;
            return shared.Count < seconds.Count ? narrowed.With(second, shared) : narrowed;
        }
        return shared.Count == 0 && spec.Allowed(joined) is null or [_, _] ? spec.With(joined, [false]) : spec;
    }

    //whether the spec has some configuration marked by a localization, or prefers them
    private static bool NeedsSpatialCase(LanguageSpec spec) =>
        Settings.ConfigurationMarkers.Append(Settings.ConfigurationMarking).Any(s => spec.Allowed(s) is [ConfigurationStrategy.Case]);

    /*
      each value a marker allows is tried with every arrangement of the map's edges, assuming the
      best of the stages before them, as a spec is checked. A spec fixing nothing about the map has
      nothing to narrow, which keeps checking it quick. It never refuses a spec itself.

      Trying markers one at a time finds every case the map forces, not just those it forces on one
      marker: configurations joined by edges the spec fixes share a marker, so a value that fits one
      of them fits them all, and an edge left free can always be left unjoined, keeping a group in a
      region of its own. A group said like at reaches it only through groups that are said like at
      too, which any value that fits has to allow already. So where every marker that allows a case
      has some other value that fits, those values all fit together, and no case is needed. Random
      specs bear this out. A map with edges that join groups some other way would need checking anew
     */
    private static LanguageSpec? NarrowMarkersToTheMap(LanguageSpec spec)
    {
        if (!Settings.ConfigurationMarkers.Concat<ISetting>(Settings.ConfigurationEdges).Any(s => spec.Allowed(s) is not null))
        {
            return spec;
        }
        static bool Fits(LanguageSpec spec) => Settings.ConfigurationRegionStage.Unmet(spec, [.. ConfigurationConditions(spec)]) is null;
        var narrowed = spec;
        foreach (var marker in Settings.ConfigurationMarkers)
        {
            var allowed = narrowed.Allowed(marker) ?? marker.AllValues!;
            List<object> possible = [.. allowed.Where(value => Fits(narrowed.With(marker, [value])))];
            //where no value fits, the conditions on the map refuse the spec, saying why
            if (possible.Count > 0 && possible.Count < allowed.Count)
            {
                narrowed = narrowed.With(marker, possible);
            }
        }
        return narrowed;
    }

    private static bool HasCodas(SyllableTemplate template) => template.Slots.Contains(Slot.Final);

    //the templates with a coda, as CVF, CLVF or SCLVF. A property and not a field, so the rules
    //above, which are built first, can read it
    private static string CodaTemplates
    {
        get
        {
            var names = SyllableTemplates.All.Where(HasCodas).Select(t => t.Name).ToList();
            return $"{string.Join(", ", names[..^1])} or {names[^1]}";
        }
    }

    private static bool HasLong(IReadOnlyCollection<Vowel> vowels) => vowels.Any(v => v.Long);
    private static bool HasDiphthong(IReadOnlyCollection<Vowel> vowels) => vowels.Any(v => v.IsDiphthong);

    private static bool HasGlide(IReadOnlyCollection<Consonant> consonants) => consonants.Contains(Consonant.j) || consonants.Contains(Consonant.w);

    //a setting whose values need certain sounds, given as what each needs, or null for one that needs
    //none. What a value needs only gets likelier to hold as sounds are added
    private sealed record SoundNeed<TPhoneme>(ISetting Setting, Func<object, Func<IReadOnlyCollection<TPhoneme>, bool>?> Needs, string Says,
        Func<Stage<IReadOnlyList<TPhoneme>>, SpecRule> KeptToWhatWasDrawn) where TPhoneme : Phoneme
    {
        public static SoundNeed<TPhoneme> Of<T, TValue>(Setting<T, TValue> setting, Func<TValue, Func<IReadOnlyCollection<TPhoneme>, bool>?> needs, string says)
            where TValue : notnull
        {
            bool Allows(object value, IReadOnlyCollection<TPhoneme> phonemes) => needs((TValue)value) is not { } has || has(phonemes);

            /*
              where a spec allows several values and the inventory drawn has the sounds for only some,
              the setting has to be one of those. A draw always is, so this only matters where none
              has an allowed value and one is written in
             */
            return new(setting, value => needs((TValue)value), says, inventory =>
            {
                var stage = Settings.Stages.OfType<Stage<T>>().Single(s => s.Settings.Contains(setting));
                return SpecRule.On(stage, spec => spec.Allowed(setting) is { Count: > 1 } values && values.Any(v => needs((TValue)v) is not null)
                    ? [new Condition<T>(stage, says, (drawn, earlier) => earlier.Of(inventory) is not { } phonemes || Allows(setting.Get(drawn), phonemes),
                        (drawn, earlier) => setting.Write(drawn, [.. values.Where(v => Allows(v, earlier.Of(inventory)!))]))]
                    : []);
            });
        }

        public bool Allows(object value, IReadOnlyCollection<TPhoneme> phonemes) => Needs(value) is not { } has || has(phonemes);

        /// <summary>What a spec makes an inventory have, where the setting allows only values that need sounds.</summary>
        public Func<IReadOnlyCollection<TPhoneme>, bool>? In(LanguageSpec spec) =>
            spec.Allowed(Setting) is { } values && values.All(v => Needs(v) is not null) ? phonemes => values.Any(v => Allows(v, phonemes)) : null;
    }

    /*
      an inventory can meet a need exactly when every sound the spec doesn't forbid, all together,
      does. Where the inventory is fixed exactly, or sounds forbidden, a value no inventory the spec
      allows can have is narrowed away, and if every value left needs sounds, exact inventories are
      narrowed to those that have them. Where the setting allows only values that need sounds, the
      inventory is drawn again until it has the sounds of one of them, and failing that, has the
      commonest sounds the spec allows added until it does
     */
    private static IEnumerable<SpecRule> NeedRules<TPhoneme>(SoundNeed<TPhoneme> need, InventorySettings<TPhoneme> inventory) where TPhoneme : Phoneme
    {
        var (setting, says) = (need.Setting, need.Says);
        bool Allows(object value, IReadOnlyList<TPhoneme> phonemes) => need.Allows(value, phonemes);
        Func<IReadOnlyCollection<TPhoneme>, bool>? needs(object value) => need.Needs(value);
        yield return new SpecRule.Narrowing(says, spec =>
        {
            var exact = spec.Allowed(inventory.Exact);
            if (exact is null && inventory.Sounds.All(s => spec.Allowed(s.Has) is not [false]))
            {
                return spec;
            }
            IReadOnlyList<object> inventories = exact ?? [inventory.Allowed(spec)];
            var values = spec.Allowed(setting) ?? setting.AllValues!;
            List<object> kept = [.. values.Where(v => inventories.Any(i => Allows(v, (IReadOnlyList<TPhoneme>)i)))];
            if (kept.Count == 0)
            {
                return null;
            }
            var narrowed = kept.Count < values.Count ? spec.With(setting, kept) : spec;
            if (exact is not null && kept.All(v => needs(v) is not null))
            {
                List<object> having = [.. exact.Where(i => kept.Any(v => Allows(v, (IReadOnlyList<TPhoneme>)i)))];
                narrowed = having.Count < exact.Count ? narrowed.With(inventory.Exact, having) : narrowed;
            }
            return narrowed;
        });
        yield return SpecRule.On(inventory.Stage, spec => spec.Allowed(setting) is { } values && values.All(v => needs(v) is not null)
            ? [new Condition<IReadOnlyList<TPhoneme>>(inventory.Stage, says, (phonemes, _) => values.Any(v => Allows(v, phonemes)),
                (phonemes, _) => inventory.Allowed(spec).Aggregate(phonemes, (added, sound) => values.Any(v => Allows(v, added)) ? added : SettingWrites.WithSound(added, sound, true)))]
            : []);
        yield return need.KeptToWhatWasDrawn(inventory.Stage);
    }

    /*
      an inventory needs a sound, and an exact one has to keep to the sounds the spec requires and
      forbids, which it then says all there is to say about. Where some sounds are forbidden and none
      required, a draw with the forbidden ones taken out could be left with none, so the commonest
      sound allowed is put back
     */
    private static IEnumerable<SpecRule> InventoryRules<T>(InventorySettings<T> inventory) where T : Phoneme
    {
        yield return new SpecRule.Narrowing($"An inventory needs at least one sound, so not every {inventory.Noun} can be forbidden.",
            spec => inventory.Sounds.All(s => spec.Allowed(s.Has) is [false]) ? null : spec);
        yield return new SpecRule.Narrowing($"An exact list of {inventory.Noun}s can't lack a sound the spec requires or have one it forbids.", spec =>
        {
            var fixedSounds = inventory.Sounds.Where(s => spec.Allowed(s.Has) is [bool]).ToList();
            if (spec.Allowed(inventory.Exact) is not { } exact || fixedSounds.Count == 0)
            {
                return spec;
            }
            List<object> fitting = [.. exact.Where(i => fixedSounds.All(s => ((IReadOnlyList<T>)i).Contains(s.Sound) == (bool)spec.Allowed(s.Has)![0]))];
            if (fitting.Count == 0)
            {
                return null;
            }
            return fixedSounds.Aggregate(fitting.Count < exact.Count ? spec.With(inventory.Exact, fitting) : spec, (narrowed, s) => narrowed.Unfix(s.Has));
        });
        yield return SpecRule.On(inventory.Stage, spec => spec.Allowed(inventory.Exact) is null && inventory.Sounds.Any(s => spec.Allowed(s.Has) is [false])
            && !inventory.Sounds.Any(s => spec.Allowed(s.Has) is [true])
            ? [new Condition<IReadOnlyList<T>>(inventory.Stage, $"An inventory needs at least one sound.", (sounds, _) => sounds.Count > 0,
                (_, _) => [inventory.Allowed(spec)[0]])]
            : []);
    }

    /*
      a count has to leave room for the sounds the spec requires and its sound changes need, and can't
      be more than the sounds it allows; an exact inventory says what its count is. A count no draw
      gives is written in by cutting the rarest sounds the spec and its needs can spare, or adding the
      commonest it allows
     */
    private static IEnumerable<SpecRule> CountRules<T>(InventorySettings<T> inventory, IReadOnlyList<SoundNeed<T>> needs) where T : Phoneme
    {
        var name = inventory.Count.Name;
        yield return new SpecRule.Narrowing($"An exact list of {inventory.Noun}s has to have as many as {name} allows.", spec =>
        {
            if (spec.Allowed(inventory.Count) is not { } counts || spec.Allowed(inventory.Exact) is not { } exact)
            {
                return spec;
            }
            List<object> fitting = [.. exact.Where(i => counts.Contains(((IReadOnlyList<T>)i).Count))];
            return fitting.Count == 0 ? null : (fitting.Count < exact.Count ? spec.With(inventory.Exact, fitting) : spec).Unfix(inventory.Count);
        });
        yield return new SpecRule.Narrowing($"{name} has to leave room for the {inventory.Noun}s the spec requires and its sound changes need, and can't be more than it allows.", spec =>
        {
            if (spec.Allowed(inventory.Count) is not { } counts || spec.Allowed(inventory.Exact) is not null
                || Smallest(inventory, spec, AllNeeds(needs, spec)) is not { } smallest)
            {
                return spec;
            }
            var most = inventory.Allowed(spec).Count;
            List<object> kept = [.. counts.Where(c => (int)c >= smallest.Count && (int)c <= most)];
            return kept.Count == 0 ? null : kept.Count < counts.Count ? spec.With(inventory.Count, kept) : spec;
        });
        yield return SpecRule.On(inventory.Stage, spec =>
        {
            if (spec.Allowed(inventory.Count) is not { } allowed || spec.Allowed(inventory.Exact) is not null)
            {
                return [];
            }
            List<int> counts = [.. allowed.Cast<int>()];
            var (required, sounds, need) = (inventory.Required(spec), inventory.Allowed(spec), AllNeeds(needs, spec));
            bool Fits(IReadOnlyList<T> drawn) => counts.Contains(drawn.Count) && need(drawn) && required.All(drawn.Contains) && drawn.All(sounds.Contains);
            return [new Condition<IReadOnlyList<T>>(inventory.Stage, $"{name} is one the spec allows.", (drawn, _) => Fits(drawn),
                (drawn, _) => Fit(drawn, inventory, spec, counts, need))];
        });
    }

    //what every need the spec makes of an inventory asks of it
    private static Func<IReadOnlyCollection<T>, bool> AllNeeds<T>(IReadOnlyList<SoundNeed<T>> needs, LanguageSpec spec) where T : Phoneme
    {
        List<Func<IReadOnlyCollection<T>, bool>> active = [.. needs.Select(n => n.In(spec)).OfType<Func<IReadOnlyCollection<T>, bool>>()];
        return phonemes => active.All(a => a(phonemes));
    }

    /*
      the fewest sounds the spec allows that keep the ones it requires and meet its needs, commonest
      first, or null if even every sound it allows doesn't. The needs ask for a few sounds at most, so
      trying the smaller sets first ends quickly
     */
    private static IReadOnlyList<T>? Smallest<T>(InventorySettings<T> inventory, LanguageSpec spec, Func<IReadOnlyCollection<T>, bool> needs) where T : Phoneme
    {
        var required = inventory.Required(spec);
        List<T> others = [.. inventory.Allowed(spec).Except(required)];
        if (!needs([.. required, .. others]))
        {
            return null;
        }
        for (int size = 0; size <= others.Count; size++)
        {
            foreach (var chosen in Combinations(others, size))
            {
                List<T> candidate = [.. required, .. chosen];
                if (candidate.Count > 0 && needs(candidate))
                {
                    return [.. candidate.OrderBy(p => p.Rank)];
                }
            }
        }
        return null;
    }

    private static IEnumerable<IReadOnlyList<T>> Combinations<T>(IReadOnlyList<T> items, int size, int from = 0)
    {
        if (size == 0)
        {
            yield return [];
            yield break;
        }
        for (int i = from; i <= items.Count - size; i++)
        {
            foreach (var rest in Combinations(items, size - 1, i + 1))
            {
                yield return [items[i], .. rest];
            }
        }
    }

    /*
      an inventory brought to a count the spec allows, the nearest to what it has, keeping the sounds
      the spec requires and meeting its needs: the rarest sounds it can spare are cut, and the
      commonest it allows added. Cutting one at a time can leave more than the count where a need
      has two ways to be met, as ə or else a mid vowel with i and u, so then it starts over from the
      fewest sounds that meet it
     */
    private static IReadOnlyList<T> Fit<T>(IReadOnlyList<T> drawn, InventorySettings<T> inventory, LanguageSpec spec, IReadOnlyList<int> counts, Func<IReadOnlyCollection<T>, bool> needs)
        where T : Phoneme
    {
        var (required, sounds) = (inventory.Required(spec), inventory.Allowed(spec));
        IReadOnlyList<T> result = required.Aggregate((IReadOnlyList<T>)[.. drawn.Where(sounds.Contains)], (added, sound) => SettingWrites.WithSound(added, sound, true));
        result = sounds.Aggregate(result, (added, sound) => needs(added) ? added : SettingWrites.WithSound(added, sound, true));
        var target = counts.MinBy(c => Math.Abs(c - result.Count));
        while (result.Count > target && result.LastOrDefault(s => !required.Contains(s) && needs([.. result.Where(r => r != s)])) is { } spare)
        {
            result = [.. result.Where(r => r != spare)];
        }
        if (result.Count > target)
        {
            result = Smallest(inventory, spec, needs)!;
        }
        return sounds.Aggregate(result, (added, sound) => added.Count >= target ? added : SettingWrites.WithSound(added, sound, true));
    }

    private static Case LocationCase(IReadOnlyList<RoleRegion> regions) => regions.First(r => r.Contains(Role.Location)).Case!;

    /*
      a configuration can be said like at only in a region with at, have a marker of its own only in
      a region without, and be marked by case only where the language can have spatial cases, which
      is assumed when nothing's been drawn yet
     */
    private static bool Possible(ConfigurationStrategy strategy, ConfigurationRegion region, Earlier earlier) => strategy switch
    {
        ConfigurationStrategy.At => region.Contains(Configuration.At),
        ConfigurationStrategy.Case => !region.Contains(Configuration.At) && (earlier.Of(Settings.MorphologyStage) is not { } morphology
            || earlier.Of(Settings.CaseStage) is not { } system || ConfigurationPlan.CasesAllowedIn(morphology, system.Regions, system.Cases)),
        _ => !region.Contains(Configuration.At),
    };

    private static IEnumerable<Condition<ConfigurationRegions>> ConfigurationConditions(LanguageSpec spec)
    {
        var stage = Settings.ConfigurationRegionStage;
        Dictionary<Configuration, IReadOnlyList<ConfigurationStrategy>> allowed = ConfigurationMap.Configurations.Skip(1)
            .Where(c => spec.Allowed(Settings.MarkerOf(c)) is not null)
            .ToDictionary(c => c, c => (IReadOnlyList<ConfigurationStrategy>)[.. spec.Allowed(Settings.MarkerOf(c))!.Cast<ConfigurationStrategy>()]);
        foreach (var (configuration, strategies) in allowed)
        {
            var name = Settings.Kebab(configuration);
            var says = strategies.All(s => s == ConfigurationStrategy.At) ? $"{name} is said like at, so it needs edges joining it to at."
                : !strategies.Contains(ConfigurationStrategy.At) ? $"{name} has a marker of its own, so no edges can join it to at."
                : $"{name} needs edges joining it to at, or a marker of its own that it can have.";
            yield return new Condition<ConfigurationRegions>(stage, says,
                (map, earlier) => strategies.Any(s => Possible(s, map.Regions.First(r => r.Contains(configuration)), earlier)), null);
        }
        //configurations in one region share its marker, so they need a strategy they can all have
        if (allowed.Count > 1)
        {
            yield return new Condition<ConfigurationRegions>(stage,
                "Configurations joined into one region share its marker, so no edges can join configurations fixed to markers that can't be the same.",
                (map, earlier) => map.Regions.All(region => Enum.GetValues<ConfigurationStrategy>()
                    .Where(s => region.Configurations.All(c => !allowed.TryGetValue(c, out var strategies) || strategies.Contains(s)))
                    .Any(s => Possible(s, region, earlier))), null);
        }
    }
}
