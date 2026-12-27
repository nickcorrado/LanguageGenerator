namespace LanguageGenerator;

/// <summary>
/// Every setting a spec can fix, by the stage of Generate that draws it. A stage with no settings
/// here is always drawn freely.
/// </summary>
//static fields initialize in the order they're written, so each stage comes before its settings
public static class Settings
{
    private const string Sounds = "Sounds";
    private const string Order = "Word order";
    private const string Morphology = "Morphology";
    private const string Roles = "Roles";
    private const string Cases = "Cases";
    private const string Places = "Places";
    private const string Clauses = "Clauses";
    private const string Nouns = "Noun phrases";
    private const string Comparing = "Comparison";
    private const string Changes = "Sound changes";

    private static Choice<bool> YesNo { get; } = Choice<bool>.Of(true, false);

    //sounds

    public static Stage<IReadOnlyList<Vowel>> VowelStage { get; } = new("vowels", l => l.Phonology.Vowels, null);
    /// <summary>The vowels, commonest first.</summary>
    public static Setting<IReadOnlyList<Vowel>, IReadOnlyList<Vowel>> Vowels { get; } =
        VowelStage.Declare("vowels", Sounds, v => v, (_, v) => v, new PhonemeList<Vowel>(Vowel.All, mayBeEmpty: false));

    public static Stage<IReadOnlyList<Consonant>> ConsonantStage { get; } = new("consonants", l => l.Phonology.Consonants, null);
    /// <summary>The consonants, commonest first.</summary>
    public static Setting<IReadOnlyList<Consonant>, IReadOnlyList<Consonant>> Consonants { get; } =
        ConsonantStage.Declare("consonants", Sounds, c => c, (_, c) => c, new PhonemeList<Consonant>(Consonant.All, mayBeEmpty: false));

    /// <summary>
    /// Whether the language has each sound: true requires it and false forbids it, leaving the rest
    /// of the inventory to be drawn. A spec gives them as "vowels": { "require": [...], "forbid": [...] }.
    /// </summary>
    public static IReadOnlyList<Setting<IReadOnlyList<Vowel>, bool>> VowelSounds { get; } =
        [.. Vowel.All.Select(v => VowelStage.Declare($"vowels:{v.IpaSymbol}", Sounds, l => l.Contains(v), (l, on) => SettingWrites.WithSound(l, v, on), YesNo))];
    public static IReadOnlyList<Setting<IReadOnlyList<Consonant>, bool>> ConsonantSounds { get; } =
        [.. Consonant.All.Select(c => ConsonantStage.Declare($"consonants:{c.IpaSymbol}", Sounds, l => l.Contains(c), (l, on) => SettingWrites.WithSound(l, c, on), YesNo))];

    /// <summary>How many vowels and consonants the language has.</summary>
    public static Setting<IReadOnlyList<Vowel>, int> VowelCount { get; } =
        VowelStage.Declare("vowel-count", Sounds, l => l.Count, (l, n) => SettingWrites.WithCount(l, Vowel.All, n), new Count(1, Vowel.All.Count));
    public static Setting<IReadOnlyList<Consonant>, int> ConsonantCount { get; } =
        ConsonantStage.Declare("consonant-count", Sounds, l => l.Count, (l, n) => SettingWrites.WithCount(l, Consonant.All, n), new Count(1, Consonant.All.Count));

    public static InventorySettings<Vowel> VowelInventory { get; } = new("vowel", VowelStage, Vowels, [.. Vowel.All.Zip(VowelSounds)], VowelCount);
    public static InventorySettings<Consonant> ConsonantInventory { get; } = new("consonant", ConsonantStage, Consonants, [.. Consonant.All.Zip(ConsonantSounds)], ConsonantCount);

    /*
      the sounds beyond the inventory a language's sound changes may make, as allophones. Nothing is
      drawn: a language may say every sound it doesn't have as a phoneme, unless a spec forbids it,
      as "allophones": { "forbid": ["θ"] }. A sound's setting for the inventory says only whether
      it's a phoneme, so it can't do this, and a locked spec, which sets it for every sound, would
      otherwise forbid every allophone
     */
    public static Stage<IReadOnlyList<Phoneme>> AllophoneStage { get; } = new("allophones", l => l.Phonology.Allophones, null);
    /// <summary>The sounds the language's sound changes may make that aren't its phonemes.</summary>
    public static Setting<IReadOnlyList<Phoneme>, IReadOnlyList<Phoneme>> Allophones { get; } =
        AllophoneStage.Declare("allophones", Sounds, a => a, (_, a) => a, new PhonemeList<Phoneme>(Phoneme.Every, mayBeEmpty: true));
    /// <summary>Whether the language's sound changes may make each sound, where it isn't a phoneme.</summary>
    public static IReadOnlyList<(Phoneme Sound, Setting<IReadOnlyList<Phoneme>, bool> Has)> AllophoneSounds { get; } =
        [.. Phoneme.Every.Select(p => (p, AllophoneStage.Declare($"allophones:{p.IpaSymbol}", Sounds, l => l.Contains(p),
            (l, on) => on ? (l.Contains(p) ? l : [.. l, p]) : [.. l.Where(a => a != p)], YesNo)))];

    /// <summary>The inventory a setting for one sound is part of, or null for any other setting.</summary>
    public static ISetting? InventoryOf(ISetting setting) =>
        VowelInventory.Sounds.Any(s => s.Has == setting) ? Vowels
        : ConsonantInventory.Sounds.Any(s => s.Has == setting) ? Consonants
        : AllophoneSounds.Any(s => s.Has == setting) ? Allophones
        : null;

    /// <summary>For an inventory's setting, its sounds and the setting for each.</summary>
    public static IReadOnlyList<(Phoneme Sound, ISetting Has)> SoundsOf(ISetting inventory) =>
        inventory == Vowels ? [.. VowelInventory.Sounds.Select(s => ((Phoneme)s.Sound, (ISetting)s.Has))]
        : inventory == Consonants ? [.. ConsonantInventory.Sounds.Select(s => ((Phoneme)s.Sound, (ISetting)s.Has))]
        : inventory == Allophones ? [.. AllophoneSounds.Select(s => (s.Sound, (ISetting)s.Has))]
        : [];

    public static Stage<SyllableShape> SyllableStage { get; } = new("syllable rule", l => new(l.Phonology.SyllableRule.Template, l.Phonology.SyllableRule.Codas), null);
    public static Setting<SyllableShape, SyllableTemplate> SyllableTemplate { get; } = SyllableStage.Declare("syllable-template", Sounds,
        s => s.Template, (s, t) => s with { Template = t },
        new Choice<SyllableTemplate>(
        [
            ("CV", SyllableTemplates.CV), ("CVF", SyllableTemplates.CVF), ("CLV", SyllableTemplates.CLV), ("CLVF", SyllableTemplates.CLVF), ("CGV", SyllableTemplates.CGV), ("CGVF", SyllableTemplates.CGVF),
            ("SCV", SyllableTemplates.SCV), ("SCVF", SyllableTemplates.SCVF), ("SCLVF", SyllableTemplates.SCLVF),
            ("CVFF", SyllableTemplates.CVFF), ("CLVFF", SyllableTemplates.CLVFF), ("SCLVFF", SyllableTemplates.SCLVFF),
        ]));
    /// <summary>Which consonants can close a syllable, where the template lets one.</summary>
    public static Setting<SyllableShape, CodaRestriction> CodaRestriction { get; } = SyllableStage.Declare("coda-restriction", Sounds,
        s => s.Codas, (s, c) => s with { Codas = c }, Choice<CodaRestriction>.Of(Enum.GetValues<CodaRestriction>()));

    public static Stage<StressSystem> StressStage { get; } = new("stress", l => l.Phonology.Stress, null);
    /// <summary>Where the rule puts stress, which free stress keeps for roots that store no accent.</summary>
    public static Setting<StressSystem, Stress> Stress { get; } = StressStage.Declare("stress", Sounds,
        s => s.Rule, (s, r) => s with { Rule = r }, Choice<Stress>.Of(Enum.GetValues<Stress>()));
    /// <summary>Whether each root stores which of its vowels is stressed, as in Russian.</summary>
    public static Setting<StressSystem, bool> FreeStress { get; } = StressStage.Declare("free-stress", Sounds,
        s => s.Free, (s, f) => s with { Free = f }, YesNo);

    public static Stage<ClusterRepair> ClusterRepairStage { get; } = new("cluster repair", l => l.Phonology.ClusterRepair, null);
    /// <summary>How a cluster the syllables can't hold, made by putting morphemes together, is fixed.</summary>
    public static Setting<ClusterRepair, ClusterRepair> ClusterRepair { get; } = ClusterRepairStage.Declare("cluster-repair", Sounds,
        r => r, (_, r) => r, Choice<ClusterRepair>.Of(Enum.GetValues<ClusterRepair>()));

    public static Stage<SyllableContact> SyllableContactStage { get; } = new("syllable contact", l => l.Phonology.SyllableContact, null);
    /// <summary>What may meet across a syllable boundary, which only matters where syllables have codas.</summary>
    public static Setting<SyllableContact, SyllableContact> SyllableContact { get; } = SyllableContactStage.Declare("syllable-contact", Sounds,
        c => c, (_, c) => c, Choice<SyllableContact>.Of(Enum.GetValues<SyllableContact>()));

    public static Stage<Dropoff> DropoffStage { get; } = new("dropoff", l => l.Phonology.Dropoff, null);
    /// <summary>
    /// How steeply consonants get rarer down the inventory: each is (1 - dropoff) times as likely
    /// as the one before it, so a higher dropoff favors the first few more. Nothing draws it; it's
    /// fixed unless a spec says otherwise.
    /// </summary>
    public static Setting<Dropoff, double> ConsonantDropoff { get; } = DropoffStage.Declare("consonant-dropoff", Sounds,
        d => d.Consonants, (d, c) => d with { Consonants = c }, new Between(0, 1));
    /// <summary>How steeply vowels get rarer down the inventory, as consonant-dropoff does for consonants.</summary>
    public static Setting<Dropoff, double> VowelDropoff { get; } = DropoffStage.Declare("vowel-dropoff", Sounds,
        d => d.Vowels, (d, v) => d with { Vowels = v }, new Between(0, 1));

    //sound changes, which apply in a fixed order, so a spec says only which a language has

    public static Stage<IReadOnlyList<SoundChange>> SoundChangeStage { get; } = new("sound changes", l => l.Phonology.SoundChanges, null);
    public static Setting<IReadOnlyList<SoundChange>, bool> NasalAssimilation { get; } = Change(SoundChangeStage, SoundChange.SoundChangeOrder, "nasal-assimilation", SoundChange.NasalAssimilation);
    public static Setting<IReadOnlyList<SoundChange>, bool> Degemination { get; } = Change(SoundChangeStage, SoundChange.SoundChangeOrder, "degemination", SoundChange.Degemination);
    public static Setting<IReadOnlyList<SoundChange>, bool> IntervocalicVoicing { get; } = Change(SoundChangeStage, SoundChange.SoundChangeOrder, "intervocalic-voicing", SoundChange.IntervocalicVoicing);
    public static Setting<IReadOnlyList<SoundChange>, bool> Lenition { get; } = Change(SoundChangeStage, SoundChange.SoundChangeOrder, "lenition", SoundChange.Lenition);
    public static Setting<IReadOnlyList<SoundChange>, bool> VoicingAssimilation { get; } = Change(SoundChangeStage, SoundChange.SoundChangeOrder, "voicing-assimilation", SoundChange.VoicingAssimilation);
    public static Setting<IReadOnlyList<SoundChange>, bool> FinalDevoicing { get; } = Change(SoundChangeStage, SoundChange.SoundChangeOrder, "final-devoicing", SoundChange.FinalDevoicing);
    public static Setting<IReadOnlyList<SoundChange>, VowelHarmony> VowelHarmony { get; } = ChangeKind(SoundChangeStage, SoundChange.SoundChangeOrder, "vowel-harmony", SoundChange.Harmonies);
    public static Setting<IReadOnlyList<SoundChange>, bool> GlideFormation { get; } = Change(SoundChangeStage, SoundChange.SoundChangeOrder, "glide-formation", SoundChange.GlideFormation);
    public static Setting<IReadOnlyList<SoundChange>, bool> DiphthongFormation { get; } = Change(SoundChangeStage, SoundChange.SoundChangeOrder, "diphthong-formation", SoundChange.DiphthongFormation);
    public static Setting<IReadOnlyList<SoundChange>, HiatusResolution> HiatusResolution { get; } = ChangeKind(SoundChangeStage, SoundChange.SoundChangeOrder, "hiatus-resolution", SoundChange.HiatusResolutions);

    public static Stage<IReadOnlyList<SoundChange>> SyllableChangeStage { get; } = new("syllable changes", l => l.Phonology.SyllableChanges, null);
    public static Setting<IReadOnlyList<SoundChange>, bool> CodaDevoicing { get; } = Change(SyllableChangeStage, SoundChange.SyllableChangeOrder, "coda-devoicing", SoundChange.CodaDevoicing);
    public static Setting<IReadOnlyList<SoundChange>, bool> CodaWeakening { get; } = Change(SyllableChangeStage, SoundChange.SyllableChangeOrder, "coda-weakening", SoundChange.CodaWeakening);
    public static Setting<IReadOnlyList<SoundChange>, bool> CompensatoryLengthening { get; } = Change(SyllableChangeStage, SoundChange.SyllableChangeOrder, "compensatory-lengthening", SoundChange.CompensatoryLengthening);
    public static Setting<IReadOnlyList<SoundChange>, bool> ClosedSyllableLaxing { get; } = Change(SyllableChangeStage, SoundChange.SyllableChangeOrder, "closed-syllable-laxing", SoundChange.ClosedSyllableLaxing);
    public static Setting<IReadOnlyList<SoundChange>, bool> OpenSyllableLengthening { get; } = Change(SyllableChangeStage, SoundChange.SyllableChangeOrder, "open-syllable-lengthening", SoundChange.OpenSyllableLengthening);
    public static Setting<IReadOnlyList<SoundChange>, bool> UnstressedShortening { get; } = Change(SyllableChangeStage, SoundChange.SyllableChangeOrder, "unstressed-shortening", SoundChange.UnstressedShortening);
    public static Setting<IReadOnlyList<SoundChange>, bool> UnstressedMonophthongization { get; } = Change(SyllableChangeStage, SoundChange.SyllableChangeOrder, "unstressed-monophthongization", SoundChange.UnstressedMonophthongization);
    public static Setting<IReadOnlyList<SoundChange>, bool> Syncope { get; } = Change(SyllableChangeStage, SoundChange.SyllableChangeOrder, "syncope", SoundChange.Syncope);
    public static Setting<IReadOnlyList<SoundChange>, bool> PretonicSyncope { get; } = Change(SyllableChangeStage, SoundChange.SyllableChangeOrder, "pretonic-syncope", SoundChange.PretonicSyncope);
    public static Setting<IReadOnlyList<SoundChange>, bool> Apocope { get; } = Change(SyllableChangeStage, SoundChange.SyllableChangeOrder, "apocope", SoundChange.Apocope);
    public static Setting<IReadOnlyList<SoundChange>, bool> Aphaeresis { get; } = Change(SyllableChangeStage, SoundChange.SyllableChangeOrder, "aphaeresis", SoundChange.Aphaeresis);
    public static Setting<IReadOnlyList<SoundChange>, bool> VernersLaw { get; } = Change(SyllableChangeStage, SoundChange.SyllableChangeOrder, "verners-law", SoundChange.VernersLaw);
    public static Setting<IReadOnlyList<SoundChange>, bool> AccentRetraction { get; } = Change(SyllableChangeStage, SoundChange.SyllableChangeOrder, "accent-retraction", SoundChange.AccentRetraction);
    public static Setting<IReadOnlyList<SoundChange>, UnstressedVowels> UnstressedVowels { get; } = ChangeKind(SyllableChangeStage, SoundChange.SyllableChangeOrder, "unstressed-vowels", SoundChange.UnstressedChanges);
    public static Setting<IReadOnlyList<SoundChange>, ContactRepair> ContactRepair { get; } = ChangeKind(SyllableChangeStage, SoundChange.SyllableChangeOrder, "contact-repair", SoundChange.ContactRepairs);

    //sandhi, what happens where words meet

    public static Stage<Sandhi> SandhiStage { get; } = new("sandhi", l => l.Phonology.Sandhi, null);
    /// <summary>Whether a sound change the language has also applies where one word meets the next.</summary>
    public static Setting<Sandhi, bool> NasalAssimilationAcrossWords { get; } = AcrossWords("nasal-assimilation", SoundChange.NasalAssimilation);
    public static Setting<Sandhi, bool> IntervocalicVoicingAcrossWords { get; } = AcrossWords("intervocalic-voicing", SoundChange.IntervocalicVoicing);
    public static Setting<Sandhi, bool> LenitionAcrossWords { get; } = AcrossWords("lenition", SoundChange.Lenition);
    public static Setting<Sandhi, bool> VoicingAssimilationAcrossWords { get; } = AcrossWords("voicing-assimilation", SoundChange.VoicingAssimilation);
    /// <summary>Whether a word's last obstruent after a vowel goes silent, unless a vowel comes next, as in French liaison.</summary>
    public static Setting<Sandhi, bool> FinalConsonantLoss { get; } = SandhiStage.Declare("final-consonant-loss", Changes,
        s => s.FinalConsonantLoss, (s, on) => s with { FinalConsonantLoss = on }, YesNo);
    /// <summary>Whether a host and its clitics are stressed by the rule over all of them, or where the host alone is.</summary>
    public static Setting<Sandhi, CliticStress> CliticStress { get; } = SandhiStage.Declare("clitic-stress", Changes,
        s => s.CliticStress, (s, c) => s with { CliticStress = c }, Choice<CliticStress>.Of(Enum.GetValues<CliticStress>()));

    /// <summary>For each change that can apply across words, the setting for whether it does.</summary>
    public static IReadOnlyList<(SoundChange Change, Setting<IReadOnlyList<SoundChange>, bool> Has, Setting<Sandhi, bool> Across)> ChangesAcrossWords { get; } =
    [
        (SoundChange.NasalAssimilation, NasalAssimilation, NasalAssimilationAcrossWords), (SoundChange.IntervocalicVoicing, IntervocalicVoicing, IntervocalicVoicingAcrossWords),
        (SoundChange.Lenition, Lenition, LenitionAcrossWords), (SoundChange.VoicingAssimilation, VoicingAssimilation, VoicingAssimilationAcrossWords),
    ];

    private static Setting<Sandhi, bool> AcrossWords(string name, SoundChange change) =>
        SandhiStage.Declare($"{name}-across-words", Changes, s => s.AcrossWords.Contains(change),
            (s, on) => s with { AcrossWords = SettingWrites.WithChange(s.AcrossWords, SoundChange.AcrossWordOrder, change, on) }, YesNo);

    private static Setting<IReadOnlyList<SoundChange>, bool> Change(Stage<IReadOnlyList<SoundChange>> stage, IReadOnlyList<SoundChange> order, string name, SoundChange change) =>
        stage.Declare(name, Changes, c => c.Contains(change), (c, on) => SettingWrites.WithChange(c, order, change, on), YesNo);

    private static Setting<IReadOnlyList<SoundChange>, TKind> ChangeKind<TKind>(Stage<IReadOnlyList<SoundChange>> stage, IReadOnlyList<SoundChange> order, string name,
        IReadOnlyList<(TKind Kind, SoundChange? Change)> kinds) where TKind : struct, Enum =>
        stage.Declare(name, Changes, c => SettingWrites.ChangeKindOf(c, kinds), (c, kind) => SettingWrites.WithChangeKind(c, order, kinds, kind), Choice<TKind>.Of(Enum.GetValues<TKind>()));

    //word order

    public static Stage<WordOrder> WordOrderStage { get; } = new("word order", l => l.WordOrder, null);
    public static Setting<WordOrder, ConstituentWordOrder> ConstituentOrder { get; } = WordOrderStage.Declare("constituent-order", Order,
        w => w.ConstituentWordOrder, (w, o) => w with { ConstituentWordOrder = o }, Choice<ConstituentWordOrder>.Of(Enum.GetValues<ConstituentWordOrder>()));
    //named as WALS names these orders, since a direction alone says little
    public static Setting<WordOrder, HeadDirectionality> AdpositionOrder { get; } = WordOrderStage.Declare("adpositions", Order,
        w => w.AdpositionalPhraseDirectionality, (w, d) => w with { AdpositionalPhraseDirectionality = d },
        new Choice<HeadDirectionality>([("Prepositions", HeadDirectionality.Initial), ("Postpositions", HeadDirectionality.Final)]));
    public static Setting<WordOrder, HeadDirectionality> AdjectiveOrder { get; } = WordOrderStage.Declare("adjective-order", Order,
        w => w.NounPhraseDirectionality, (w, d) => w with { NounPhraseDirectionality = d },
        new Choice<HeadDirectionality>([("NounAdjective", HeadDirectionality.Initial), ("AdjectiveNoun", HeadDirectionality.Final)]));
    public static Setting<WordOrder, HeadDirectionality> DegreeWordOrder { get; } = WordOrderStage.Declare("degree-word-order", Order,
        w => w.AdjectivePhraseDirectionality, (w, d) => w with { AdjectivePhraseDirectionality = d },
        new Choice<HeadDirectionality>([("AdjectiveDegree", HeadDirectionality.Initial), ("DegreeAdjective", HeadDirectionality.Final)]));
    public static Setting<WordOrder, ObliquePosition> ObliquePosition { get; } = WordOrderStage.Declare("oblique-position", Order,
        w => w.ObliquePosition, (w, p) => w with { ObliquePosition = p }, Choice<ObliquePosition>.Of(Enum.GetValues<ObliquePosition>()));
    /// <summary>Whether adjectives after the noun mirror their order before it.</summary>
    public static Setting<WordOrder, bool> MirrorsAdjectives { get; } = WordOrderStage.Declare("mirrors-adjectives", Order,
        w => w.MirrorsAdjectives, (w, m) => w with { MirrorsAdjectives = m }, YesNo);

    //morphology

    public static Stage<MorphologicalProfile> MorphologyStage { get; } = new("morphology", l => l.MorphologicalProfile, null);
    public static Setting<MorphologicalProfile, Fusion> Fusion { get; } = MorphologyStage.Declare("fusion", Morphology,
        m => m.Fusion, (m, f) => m with { Fusion = f }, Choice<Fusion>.Of(Enum.GetValues<Fusion>()));
    public static Setting<MorphologicalProfile, Affixation> Affixation { get; } = MorphologyStage.Declare("affixation", Morphology,
        m => m.Affixation, (m, a) => m with { Affixation = a }, Choice<Affixation>.Of(Enum.GetValues<Affixation>()));
    public static Setting<MorphologicalProfile, bool> CaseWithNumber { get; } = MorphologyStage.Declare("case-with-number", Morphology,
        m => m.Exponence.CaseWithNumber, (m, b) => m with { Exponence = m.Exponence with { CaseWithNumber = b } }, YesNo);
    public static Setting<MorphologicalProfile, bool> TamWithAgreement { get; } = MorphologyStage.Declare("tam-with-agreement", Morphology,
        m => m.Exponence.TamWithAgreement, (m, b) => m with { Exponence = m.Exponence with { TamWithAgreement = b } }, YesNo);
    public static Setting<MorphologicalProfile, bool> TenseWithAspect { get; } = MorphologyStage.Declare("tense-with-aspect", Morphology,
        m => m.Exponence.TenseWithAspect, (m, b) => m with { Exponence = m.Exponence with { TenseWithAspect = b } }, YesNo);
    public static Setting<MorphologicalProfile, bool> CaseWithLocalization { get; } = MorphologyStage.Declare("case-with-localization", Morphology,
        m => m.Exponence.CaseWithLocalization, (m, b) => m with { Exponence = m.Exponence with { CaseWithLocalization = b } }, YesNo);
    public static Setting<MorphologicalProfile, bool> ZeroSingular { get; } = MorphologyStage.Declare("zero-singular", Morphology,
        m => m.ZeroMarking.Singular, (m, b) => m with { ZeroMarking = m.ZeroMarking with { Singular = b } }, YesNo);
    public static Setting<MorphologicalProfile, bool> ZeroCoreCase { get; } = MorphologyStage.Declare("zero-core-case", Morphology,
        m => m.ZeroMarking.CoreCase, (m, b) => m with { ZeroMarking = m.ZeroMarking with { CoreCase = b } }, YesNo);
    public static Setting<MorphologicalProfile, bool> ZeroPresent { get; } = MorphologyStage.Declare("zero-present", Morphology,
        m => m.ZeroMarking.Present, (m, b) => m with { ZeroMarking = m.ZeroMarking with { Present = b } }, YesNo);
    public static Setting<MorphologicalProfile, ThirdPersonZero> ZeroThirdPerson { get; } = MorphologyStage.Declare("zero-third-person", Morphology,
        m => m.ZeroMarking.ThirdPerson, (m, z) => m with { ZeroMarking = m.ZeroMarking with { ThirdPerson = z } }, Choice<ThirdPersonZero>.Of(Enum.GetValues<ThirdPersonZero>()));
    /// <summary>Which reduplication the language has, which a plural or an imperfective may be said by.</summary>
    public static Setting<MorphologicalProfile, ProductiveReduplication> Reduplication { get; } = MorphologyStage.Declare("reduplication", Morphology,
        m => m.Reduplication, (m, r) => m with { Reduplication = r }, Choice<ProductiveReduplication>.Of(Enum.GetValues<ProductiveReduplication>()));
    /// <summary>Whether the language can mark a word by changing its first consonant, as Fula marks the plural.</summary>
    public static Setting<MorphologicalProfile, bool> InitialMutation { get; } = MorphologyStage.Declare("mutation", Morphology,
        m => m.InitialMutation, (m, b) => m with { InitialMutation = b }, YesNo);

    //roles

    public static Stage<MorphosyntacticAlignment> AlignmentStage { get; } = new("alignment", l => l.MorphosyntacticAlignment, null);
    public static Setting<MorphosyntacticAlignment, MorphosyntacticAlignment> Alignment { get; } = AlignmentStage.Declare("alignment", Roles,
        a => a, (_, a) => a, Choice<MorphosyntacticAlignment>.Of(Enum.GetValues<MorphosyntacticAlignment>()));

    public static Stage<RoleRegions> RoleRegionStage { get; } = new("role regions", l => l.RoleRegions, () => new RoleRegions([]));
    /// <summary>
    /// Whether each edge of the role map joins its two roles, as "roles-recipient-goal" says that
    /// recipients and goals share a marker, unless something else joins them.
    /// </summary>
    public static IReadOnlyList<Setting<RoleRegions, bool>> RoleEdges { get; } =
    [
        .. RoleMap.Edges.Select(e => (e.First, e.Second)).Select(edge => RoleRegionStage.Declare($"roles-{Kebab(edge.First)}-{Kebab(edge.Second)}", Roles,
            r => r.Joined.Contains(edge),
            (r, joined) => new RoleRegions([.. RoleMap.Edges.Select(e => (e.First, e.Second)).Where(e => e == edge ? joined : r.Joined.Contains(e))]),
            YesNo)),
    ];

    //cases

    public static Stage<CaseSystem> CaseStage { get; } = new("cases", l => new(l.RoleRegions.Regions, l.Cases), null);
    /// <summary>Whether the language has each oblique case, and the vocative. Its core cases follow its alignment.</summary>
    public static IReadOnlyList<Setting<CaseSystem, bool>> CaseSettings { get; } =
    [
        .. RoleMap.Roles.Select(RoleMap.CaseFor).OfType<Case>().Append(Case.Vocative).Select(@case => CaseStage.Declare($"{@case.Name.ToLowerInvariant()}-case", Cases,
            s => s.Cases.Contains(@case),
            (s, has) => s with { Cases = CaseSystem.Ordered(has ? [.. s.Cases, @case] : s.Cases.Where(c => c != @case)) },
            YesNo)),
    ];

    //places

    public static Stage<ConfigurationRegions> ConfigurationRegionStage { get; } = new("configuration regions", l => l.Configurations.Plan.Map, () => new ConfigurationRegions([]));
    /// <summary>
    /// Whether each edge of the configuration map joins its two configurations, so they share a
    /// marker, or for an edge to at, are said as plainly as 'at'.
    /// </summary>
    public static IReadOnlyList<Setting<ConfigurationRegions, bool>> ConfigurationEdges { get; } =
    [
        .. ConfigurationMap.Edges.Select(e => (e.First, e.Second)).Select(edge => ConfigurationRegionStage.Declare($"configurations-{Kebab(edge.First)}-{Kebab(edge.Second)}", Places,
            m => m.Joined.Contains(edge),
            (m, joined) => new ConfigurationRegions([.. ConfigurationMap.Edges.Select(e => (e.First, e.Second)).Where(e => e == edge ? joined : m.Joined.Contains(e))]),
            YesNo)),
    ];

    public static Stage<ConfigurationPlan> ConfigurationPlanStage { get; } = new("configurations", l => l.Configurations.Plan, null);
    /// <summary>
    /// How each configuration but at is marked: by its region's marker, or as plainly as at where its
    /// region has at, which only a configuration the map joins to at, by some path, can be.
    /// </summary>
    public static IReadOnlyList<Setting<ConfigurationPlan, ConfigurationStrategy>> ConfigurationMarkers { get; } =
    [
        .. ConfigurationMap.Configurations.Skip(1).Select(configuration => ConfigurationPlanStage.Declare($"{Kebab(configuration)}-marker", Places,
            p => p.StrategyFor(configuration), (p, s) => p.WithStrategy(configuration, s),
            Choice<ConfigurationStrategy>.Of([.. Enum.GetValues<ConfigurationStrategy>().Where(s => s != ConfigurationStrategy.At
                || ConfigurationMap.Regions(ConfigurationMap.Edges.Select(e => (e.First, e.Second))).First(r => r.Contains(configuration)).Contains(Configuration.At))]))),
    ];
    /// <summary>The way of marking configurations a language prefers, which most of its regions follow.</summary>
    public static Setting<ConfigurationPlan, ConfigurationStrategy> ConfigurationMarking { get; } = ConfigurationPlanStage.Declare("configuration-marking", Places,
        p => p.Preferred, (p, s) => s == ConfigurationStrategy.Case && !p.CasesAllowed ? p : p with { Preferred = s },
        Choice<ConfigurationStrategy>.Of(ConfigurationStrategy.Adposition, ConfigurationStrategy.RelationalNoun, ConfigurationStrategy.Case));

    //inflection

    /*
      a paradigm's steps, each a stage of its own that decides without coining anything: what the words
      inflect for and where each marker goes, what's said by a change to the stem, the classes, and
      the stems besides the plain one
     */
    public static Stage<NounTemplate> NounTemplateStage { get; } = new("noun template", l => new NounTemplate(l.Paradigms.Nouns.Template), null);
    /// <summary>Which numbers nouns inflect for: none, singular and plural, or a dual besides.</summary>
    public static Setting<NounTemplate, NounNumber> NounNumber { get; } = NounTemplateStage.Declare("noun-number", Morphology,
        SettingWrites.NounNumberOf, SettingWrites.Unwritable<NounTemplate, NounNumber>("Nouns with other numbers"),
        Choice<NounNumber>.Of(Enum.GetValues<NounNumber>()));

    public static Stage<PluralProcess> PluralProcessStage { get; } = new("plural process", l => LanguageGenerator.PluralProcess.Of(l.Paradigms.Nouns), null);
    /// <summary>What says the first declension's plural besides its marker: a copy of the stem, a change to its vowel or to its first consonant, or nothing.</summary>
    public static Setting<PluralProcess, ProcessKind> PluralProcess { get; } = PluralProcessStage.Declare("plural-process", Morphology,
        p => p.Kind, (_, kind) => LanguageGenerator.PluralProcess.Keeping(kind), Choice<ProcessKind>.Of(Enum.GetValues<ProcessKind>()));

    public static Stage<Declensions> DeclensionStage { get; } = new("declensions", l => new Declensions(l.Paradigms.Nouns.Classes), null);
    /// <summary>How many declensions nouns fall into, as Latin's fall into five.</summary>
    public static Setting<Declensions, int> Declensions { get; } = DeclensionStage.Declare("declensions", Morphology,
        d => d.Classes.Count, SettingWrites.Unwritable<Declensions, int>("Another number of declensions"), new Count(1, 5));
    /// <summary>What puts a noun in its declension: its gender, the sound its stem ends in, or the noun itself, or None where there's one.</summary>
    public static Setting<Declensions, InflectionClassBasis> DeclensionBasis { get; } = DeclensionStage.Declare("declension-basis", Morphology,
        d => d.Classes.Basis, SettingWrites.Unwritable<Declensions, InflectionClassBasis>("Declensions sorted another way"),
        Choice<InflectionClassBasis>.Of(Enum.GetValues<InflectionClassBasis>()));

    public static Stage<NounStems> NounStemStage { get; } = new("noun stems", l => SettingWrites.NounStemsOf(l.Paradigms.Nouns.StemSpace), null);
    /// <summary>Whether nouns have a stem of their own for the plural, as English man has men.</summary>
    public static Setting<NounStems, bool> PluralStem { get; } = NounStemStage.Declare("plural-stem", Morphology,
        s => s == NounStems.Plural, (_, plural) => plural ? NounStems.Plural : NounStems.None, YesNo);

    public static Stage<VerbTemplate> VerbTemplateStage { get; } = new("verb template", l => new VerbTemplate(l.Paradigms.Verbs.Template), null);
    /// <summary>Which tenses verbs inflect for.</summary>
    public static Setting<VerbTemplate, Tenses> Tenses { get; } = VerbTemplateStage.Declare("tense", Morphology,
        SettingWrites.TensesOf, SettingWrites.Unwritable<VerbTemplate, Tenses>("Verbs with other tenses"),
        Choice<Tenses>.Of(Enum.GetValues<Tenses>()));
    /// <summary>Whether verbs inflect for perfective and imperfective aspect.</summary>
    public static Setting<VerbTemplate, bool> Viewpoint { get; } = VerbTemplateStage.Declare("aspect", Morphology,
        v => v.Template.Categories.Has<Viewpoint>(), SettingWrites.Unwritable<VerbTemplate, bool>("Verbs with or without aspect"), YesNo);
    /// <summary>Whether verbs agree with their subject in person and number.</summary>
    public static Setting<VerbTemplate, bool> VerbAgreement { get; } = VerbTemplateStage.Declare("verb-agreement", Morphology,
        v => v.Template.Categories.Has<Person>(), SettingWrites.Unwritable<VerbTemplate, bool>("Verbs with or without agreement"), YesNo);

    public static Stage<VerbProcesses> VerbProcessStage { get; } = new("verb processes", l => VerbProcesses.Of(l.Paradigms.Verbs), null);
    /// <summary>Whether verbs say the imperfective by reduplication, as Tagalog says what's ongoing.</summary>
    public static Setting<VerbProcesses, bool> ImperfectiveReduplication { get; } = VerbProcessStage.Declare("imperfective-reduplication", Morphology,
        p => p.ReduplicatesImperfective, (p, reduplicates) => p with { ReduplicatesImperfective = reduplicates }, YesNo);

    public static Stage<Conjugations> ConjugationStage { get; } = new("conjugations", l => new Conjugations(l.Paradigms.Verbs.Classes), null);
    /// <summary>How many conjugations verbs fall into, as Latin's fall into four.</summary>
    public static Setting<Conjugations, int> Conjugations { get; } = ConjugationStage.Declare("conjugations", Morphology,
        c => c.Classes.Count, SettingWrites.Unwritable<Conjugations, int>("Another number of conjugations"), new Count(1, 5));
    /// <summary>What puts a verb in its conjugation: the sound its stem ends in, or the verb itself, or None where there's one. A verb has no gender for it to follow.</summary>
    public static Setting<Conjugations, InflectionClassBasis> ConjugationBasis { get; } = ConjugationStage.Declare("conjugation-basis", Morphology,
        c => c.Classes.Basis, SettingWrites.Unwritable<Conjugations, InflectionClassBasis>("Conjugations sorted another way"),
        Choice<InflectionClassBasis>.Of(InflectionClassBasis.None, InflectionClassBasis.Shape, InflectionClassBasis.Lexical));

    public static Stage<VerbStems> VerbStemStage { get; } = new("verb stems", l => SettingWrites.VerbStemsOf(l.Paradigms.Verbs.StemSpace), null);
    /// <summary>Which stems verbs have besides the plain one: one for the past, one for the perfective, both, or none, as English go has went.</summary>
    public static Setting<VerbStems, VerbStems> VerbStems { get; } = VerbStemStage.Declare("verb-stems", Morphology,
        s => s, (_, stems) => stems, Choice<VerbStems>.Of(Enum.GetValues<VerbStems>()));

    //pronouns

    public static Stage<PronounSystem> PronounStage { get; } = new("pronouns", l => l.Pronouns, null);
    /// <summary>How the pronouns say 'we': with one word, with the word for 'I', or apart for including the hearer.</summary>
    public static Setting<PronounSystem, FirstPersonPlural> FirstPersonPlural { get; } = PronounStage.Declare("first-person-plural", Nouns,
        p => p.FirstPersonPlural, SettingWrites.Unwritable<PronounSystem, FirstPersonPlural>("Pronouns saying 'we' another way"),
        Choice<FirstPersonPlural>.Of(Enum.GetValues<FirstPersonPlural>()));
    /// <summary>Which pronouns distinguish gender.</summary>
    public static Setting<PronounSystem, PronounGender> GenderedPronouns { get; } = PronounStage.Declare("gendered-pronouns", Nouns,
        p => p.GenderedPronouns, SettingWrites.Unwritable<PronounSystem, PronounGender>("Pronouns with gender in other persons"),
        Choice<PronounGender>.Of(Enum.GetValues<PronounGender>()));
    /// <summary>Whether a subject pronoun is usually left out.</summary>
    public static Setting<PronounSystem, bool> DropsSubjects { get; } = PronounStage.Declare("drops-subjects", Nouns,
        p => p.DropsSubjects, SettingWrites.WithDropsSubjects, YesNo);

    //politeness

    public static Stage<Politeness> PolitenessStage { get; } = new("politeness", l => l.Politeness, null);
    /*
      the parts of politeness that coin their forms along with what they decide, so a value a draw
      lacks is taken with its part from a draw that has it. They're taken apart from each other,
      since each is drawn often enough alone, while a spec fixing several rare ones at once, as three
      degrees of the polite 'you', a register particle and an affix for an act toward someone
      honored, might be met by no draw within the limit
     */
    private static readonly Part<Politeness> PoliteYousPart = new("The polite 'you'", (drawn, from) => drawn with { Pronouns = from.Pronouns });
    private static readonly Part<Politeness> RegistersPart = new("The verb's registers", (drawn, from) => drawn with { Verbs = from.Verbs });
    private static readonly Part<Politeness> HonoredThirdPart = new("The honored third person",
        (drawn, from) => drawn with { Honoring = drawn.Honoring with { Pronoun = from.Honoring.Pronoun } });
    private static readonly Part<Politeness> SubjectHonorificsPart = new("The verb's mark for an honored subject",
        (drawn, from) => drawn with { Honoring = drawn.Honoring with { Verb = from.Honoring.Verb } });
    private static readonly Part<Politeness> NounHonorificsPart = new("The mark for an honored person's noun",
        (drawn, from) => drawn with { Honoring = drawn.Honoring with { Noun = from.Honoring.Noun } });
    private static readonly Part<Politeness> HumbleIPart = new("The humble 'I'",
        (drawn, from) => drawn with { Humbling = drawn.Humbling with { Pronoun = from.Humbling.Pronoun } });
    private static readonly Part<Politeness> TargetHonorificsPart = new("The affix for an act toward someone honored",
        (drawn, from) => drawn with { Humbling = drawn.Humbling with { Verb = from.Humbling.Verb } });
    /// <summary>Which hearers get the polite one where there are two degrees: the distant, those above, or either.</summary>
    public static Setting<Politeness, AddressRule> AddressRule { get; } = PolitenessStage.Declare("address-rule", Nouns,
        p => p.Rule, (p, rule) => p with { Rule = rule }, Choice<AddressRule>.Of(Enum.GetValues<AddressRule>()));
    /// <summary>How many degrees of politeness the language's 'you' has: one, two or three.</summary>
    public static Setting<Politeness, PoliteDegrees> PolitePronouns { get; } = PolitenessStage.Declare("polite-pronouns", Nouns,
        p => p.PronounDegrees, PoliteYousPart, Choice<PoliteDegrees>.Of(Enum.GetValues<PoliteDegrees>()));
    /// <summary>What the polite 'you' is, or the highest of three: another pronoun borrowed, or a word of its own.</summary>
    public static Setting<Politeness, PoliteSource> PoliteSource { get; } = PolitenessStage.Declare("polite-source", Nouns,
        p => p.Source, PoliteYousPart, Choice<PoliteSource>.Of(Enum.GetValues<PoliteSource>()));
    /// <summary>Whether a predicate adjective agrees with a polite 'you' by who's meant, as French vous êtes gentil does, or by its form.</summary>
    public static Setting<Politeness, bool> PolitePredicatesByMeaning { get; } = PolitenessStage.Declare("polite-predicates-by-meaning", Nouns,
        p => p.PredicatesByMeaning, (p, byMeaning) => p with { PredicatesByMeaning = byMeaning }, YesNo);
    /// <summary>How many registers the language's verb says to its hearer, beside the plain one: none, two or three.</summary>
    public static Setting<Politeness, PoliteDegrees> PoliteVerbs { get; } = PolitenessStage.Declare("polite-verbs", Clauses,
        p => p.VerbDegrees, RegistersPart, Choice<PoliteDegrees>.Of(Enum.GetValues<PoliteDegrees>()));
    /// <summary>Whether a register is marked by an affix on the verb or a word at the sentence's edge.</summary>
    public static Setting<Politeness, RegisterMarking> PoliteVerbMarker { get; } = PolitenessStage.Declare("polite-verb-marker", Clauses,
        p => p.VerbMarking, RegistersPart, Choice<RegisterMarking>.Of(Enum.GetValues<RegisterMarking>()));
    /// <summary>The third person for someone honored, if there's one: the third person plural, borrowed, or a word of its own.</summary>
    public static Setting<Politeness, HonoredSource> HonoredPronoun { get; } = PolitenessStage.Declare("honored-pronoun", Nouns,
        p => p.HonoredSource, HonoredThirdPart, Choice<HonoredSource>.Of(Enum.GetValues<HonoredSource>()));
    /// <summary>How the verb agrees with an honored subject, if it does: by an affix of its own, or as a plural.</summary>
    public static Setting<Politeness, SubjectHonorificMarking> SubjectHonorific { get; } = PolitenessStage.Declare("subject-honorific", Clauses,
        p => p.SubjectMarking, SubjectHonorificsPart, Choice<SubjectHonorificMarking>.Of(Enum.GetValues<SubjectHonorificMarking>()));
    /// <summary>What marks an honored person's noun, if anything: an affix, or a title beside it.</summary>
    public static Setting<Politeness, NounHonorificMarking> NounHonorific { get; } = PolitenessStage.Declare("noun-honorific", Nouns,
        p => p.NounMarking, NounHonorificsPart, Choice<NounHonorificMarking>.Of(Enum.GetValues<NounHonorificMarking>()));
    /// <summary>The humble 'I' a speaker says to a hearer they defer to, if there's one: a word of its own, or one from a noun.</summary>
    public static Setting<Politeness, HumbleSource> HumblePronoun { get; } = PolitenessStage.Declare("humble-pronoun", Nouns,
        p => p.HumbleSource, HumbleIPart, Choice<HumbleSource>.Of(Enum.GetValues<HumbleSource>()));
    /// <summary>How many verbs have a word of their own for an honored subject's act, the first of the honorific meanings, as Korean jumusida is 'sleep'.</summary>
    public static Setting<Politeness, int> HonorificVerbs { get; } = PolitenessStage.Declare("honorific-verbs", Clauses,
        p => p.Honoring.Words.Count, SettingWrites.WithHonorificVerbs, new Count(0, Politeness.HonorificMeanings.Count));
    /// <summary>How many verbs have a word of their own for an act toward someone honored, the first of the humble meanings, as Korean deurida is 'give'.</summary>
    public static Setting<Politeness, int> HumbleVerbs { get; } = PolitenessStage.Declare("humble-verbs", Clauses,
        p => p.Humbling.Words.Count, SettingWrites.WithHumbleVerbs, new Count(0, Politeness.HumbleMeanings.Count));
    /// <summary>Whether humble words go only on acts toward someone honored, or also on the speaker's own acts said to an honored hearer.</summary>
    public static Setting<Politeness, HumbleReach> HumbleReach { get; } = PolitenessStage.Declare("humble-reach", Clauses,
        p => p.Humbling.Reach, (p, reach) => p with { Humbling = p.Humbling with { Reach = reach } }, Choice<HumbleReach>.Of(Enum.GetValues<HumbleReach>()));
    /// <summary>Whether a verb takes an affix for an act toward someone honored, as Middle Korean -zop- was.</summary>
    public static Setting<Politeness, TargetHonorificMarking> TargetHonorific { get; } = PolitenessStage.Declare("target-honorific", Clauses,
        p => p.TargetMarking, TargetHonorificsPart, Choice<TargetHonorificMarking>.Of(Enum.GetValues<TargetHonorificMarking>()));

    //predication

    public static Stage<Predication> PredicationStage { get; } = new("predication", l => l.Predication, null);
    /// <summary>Whether an adjective said of something acts like a verb, or needs a copula.</summary>
    public static Setting<Predication, PredicativeAdjectives> PredicativeAdjectives { get; } = PredicationStage.Declare("predicative-adjectives", Clauses,
        p => p.Adjectives, (p, adjectives) => p with { Adjectives = adjectives }, Choice<PredicativeAdjectives>.Of(Enum.GetValues<PredicativeAdjectives>()));
    /// <summary>Whether the copula is left out in the present, as in Russian ty durak 'you (are a) fool'.</summary>
    public static Setting<Predication, bool> ZeroCopula { get; } = PredicationStage.Declare("zero-copula", Clauses,
        p => p.ZeroCopula, (p, zero) => p with { ZeroCopula = zero }, YesNo);

    public static Stage<Predication> LocationalCopulaStage { get; } = new("locational copula", l => l.Predication, null);
    /// <summary>Whether the language has a verb of its own for where something is, like Spanish estar.</summary>
    public static Setting<Predication, bool> LocationalCopula { get; } = LocationalCopulaStage.Declare("locational-copula", Clauses,
        p => p.LocationalCopula is not null, SettingWrites.WithLocationalCopula, YesNo);

    public static Stage<PredicativePossession> PredicativePossessionStage { get; } = new("predicative possession", l => l.PredicativePossession, null);
    /// <summary>How 'I have a book' is said: as a place, 'at me' or 'to me', with a genitive, as a topic, with a companion, or with 'have'.</summary>
    public static Setting<PredicativePossession, PredicativePossession> PredicativePossession { get; } = PredicativePossessionStage.Declare("predicative-possession", Clauses,
        p => p, (_, possession) => possession, Choice<PredicativePossession>.Of(Enum.GetValues<PredicativePossession>()));

    public static Stage<Existential> ExistentialStage { get; } = new("existential", l => l.Existential, null);
    //the word for 'there isn't' is coined apart from the verb, which what goes in the subject's place and agreement depend on
    private static readonly Part<Existential> NegativeExistentialPart = new("The word for 'there isn't'", (drawn, from) => drawn with { Negative = from.Negative });
    /// <summary>What says that something is, as in 'there is a map': the verb that says where, 'have', as Spanish hay is, or a word of its own, as Turkish var is.</summary>
    public static Setting<Existential, ExistentialVerbKind> ExistentialVerb { get; } = ExistentialStage.Declare("existential", Clauses,
        e => e.Kind, SettingWrites.WithExistentialVerb, Choice<ExistentialVerbKind>.Of(Enum.GetValues<ExistentialVerbKind>()));
    /// <summary>What goes in the subject's place in a clause saying that something is: what's said to be, the place, nothing, 'there' or 'it'.</summary>
    public static Setting<Existential, ExistentialSubjectKind> ExistentialSubject { get; } = ExistentialStage.Declare("existential-subject", Clauses,
        e => e.SubjectKind, SettingWrites.WithExistentialSubject, Choice<ExistentialSubjectKind>.Of(Enum.GetValues<ExistentialSubjectKind>()));
    /// <summary>Whether the verb saying that something is agrees with it, as English there are does and French il y a doesn't.</summary>
    public static Setting<Existential, bool> ExistentialAgreement { get; } = ExistentialStage.Declare("existential-agreement", Clauses,
        e => e.Verb.Pivot.Agrees, SettingWrites.WithExistentialAgreement, YesNo);
    /// <summary>Whether the language has a word of its own for 'there isn't', as Turkish yok is.</summary>
    public static Setting<Existential, bool> NegativeExistential { get; } = ExistentialStage.Declare("negative-existential", Clauses,
        e => e.Negative is not null, NegativeExistentialPart, YesNo);

    public static Stage<CopulaLikeVerbs> CopulaLikeVerbStage { get; } = new("copula-like verbs", l => l.CopulaLikeVerbs, null);
    private static readonly Part<CopulaLikeVerbs> InchoativePart = new("The affix for becoming", (drawn, from) => drawn with { Inchoative = from.Inchoative });
    private static readonly Part<CopulaLikeVerbs> SenseVerbsPart = new("The verbs for the senses", (drawn, from) => drawn with { Senses = from.Senses });
    /// <summary>How becoming is said with an adjective, as in 'it grows thicker': a verb of its own, as German werden is, or an affix that makes a verb of the adjective, as Turkish -laş does.</summary>
    public static Setting<CopulaLikeVerbs, BecomingMarking> Becoming { get; } = CopulaLikeVerbStage.Declare("becoming", Clauses,
        c => c.Inchoative is null ? BecomingMarking.Verb : BecomingMarking.Affix, InchoativePart, Choice<BecomingMarking>.Of(Enum.GetValues<BecomingMarking>()));
    /// <summary>How many senses, down Viberg's hierarchy from sight, have a verb of their own for how something seems, as 'look' and 'sound' are.</summary>
    public static Setting<CopulaLikeVerbs, int> SenseVerbs { get; } = CopulaLikeVerbStage.Declare("sense-verbs", Clauses,
        c => c.Senses.Count, SenseVerbsPart, new Count(0, Enum.GetValues<Sense>().Length));

    public static Stage<Experiencers> ExperiencerStage { get; } = new("experiencers", l => l.Experiencers, null);
    /// <summary>How an experiencer that isn't the subject is marked, as in Spanish me gusta 'to me pleases': as a recipient, a place, a possessor or an object.</summary>
    public static Setting<Experiencers, ExperiencerMarking> ExperiencerMarking { get; } = ExperiencerStage.Declare("experiencer-marking", Clauses,
        e => e.Marking, (drawn, marking) => drawn with { Marking = marking }, Choice<ExperiencerMarking>.Of(Enum.GetValues<ExperiencerMarking>()));
    /// <summary>How many verbs of feeling are said with the experiencer marked and what's felt as the subject: none, as in English, some, as in Spanish, or many, as in Icelandic.</summary>
    public static Setting<Experiencers, Inversion> Inversion { get; } = ExperiencerStage.Declare("inversion", Clauses,
        e => e.Inversion, (drawn, inversion) => drawn with { Inversion = inversion }, Choice<Inversion>.Of(Enum.GetValues<Inversion>()));

    public static Stage<AdjectiveAgreement> AdjectiveAgreementStage { get; } = new("adjective agreement", l => l.AdjectiveAgreement, null);
    /// <summary>Whether an adjective agrees with its noun, or the phrase is marked once at its edge.</summary>
    public static Setting<AdjectiveAgreement, AdjectiveAgreement> AdjectiveAgreement { get; } = AdjectiveAgreementStage.Declare("adjective-agreement", Nouns,
        a => a, (_, agreement) => agreement, Choice<AdjectiveAgreement>.Of(Enum.GetValues<AdjectiveAgreement>()));

    //clauses

    public static Stage<Commands> CommandStage { get; } = new("commands", l => l.Commands, null);
    //the prohibitive's negator is coined apart from the imperatives, which the hortatives depend on
    private static readonly Part<Commands> ProhibitivePart = new("The prohibitive's negator", (drawn, from) => drawn with { Prohibitive = from.Prohibitive });
    /// <summary>Which numbers have an imperative of their own: both, one, the same one for both, or neither.</summary>
    public static Setting<Commands, ImperativeKind> Imperatives { get; } = CommandStage.Declare("imperatives", Clauses,
        SettingWrites.ImperativesOf, SettingWrites.WithImperatives, Choice<ImperativeKind>.Of(Enum.GetValues<ImperativeKind>()));
    /// <summary>Whether a prohibitive, 'don't eat', uses the imperative's form of the verb, which takes a language with one.</summary>
    public static Setting<Commands, bool> ProhibitiveUsesImperative { get; } = CommandStage.Declare("prohibitive-uses-imperative", Clauses,
        c => c.Imperatives.Forbid, SettingWrites.WithProhibitiveUsingImperative, YesNo);
    /// <summary>Whether a prohibitive has a negator of its own, as Latin has nē beside nōn.</summary>
    public static Setting<Commands, bool> ProhibitiveNegator { get; } = CommandStage.Declare("prohibitive-negator", Clauses,
        c => c.Prohibitive is not null, ProhibitivePart, YesNo);
    /// <summary>Whether 'let's go' and 'let him go' are said like the imperative, or with a particle.</summary>
    public static Setting<Commands, HortativeForms> Hortatives { get; } = CommandStage.Declare("hortatives", Clauses,
        SettingWrites.HortativesOf, SettingWrites.Unwritable<Commands, HortativeForms>("Hortatives said another way"),
        Choice<HortativeForms>.Of(Enum.GetValues<HortativeForms>()));

    public static Stage<Negation> NegationStage { get; } = new("negation", l => l.Negation, null);
    public static Setting<Negation, NegationStrategy> Negation { get; } = NegationStage.Declare("negation", Clauses,
        n => n.Strategy, SettingWrites.WithNegation, Choice<NegationStrategy>.Of(Enum.GetValues<NegationStrategy>()));

    public static Stage<Questions> QuestionStage { get; } = new("questions", l => l.Questions, null);
    public static Setting<Questions, PolarQuestion> PolarQuestions { get; } = QuestionStage.Declare("polar-questions", Clauses,
        SettingWrites.PolarQuestionOf, SettingWrites.WithPolarQuestion, Choice<PolarQuestion>.Of(Enum.GetValues<PolarQuestion>()));
    /// <summary>Whether a question word goes first in its clause, as English who does, or stays where what it asks for would be.</summary>
    public static Setting<Questions, bool> FrontsQuestionWords { get; } = QuestionStage.Declare("fronts-question-words", Clauses,
        q => q.FrontsQuestionWords, (q, f) => q with { FrontsQuestionWords = f }, YesNo);

    public static Stage<Passive?> PassiveStage { get; } = new("passive", l => l.Passive, null);
    public static Setting<Passive?, bool> HasPassive { get; } = PassiveStage.Declare("passive", Clauses,
        p => p is not null, SettingWrites.WithPassive, YesNo);

    public static Stage<Compounds> CompoundStage { get; } = new("compounds", l => l.Compounds, null);
    /// <summary>How a compound, as 'watchtower', is said: one word with the modifier before its head, as English watch-tower, or after it, as Indonesian kamar tidur 'room sleep'; a phrase, as French tour de guet 'tower of watch'; or a root of its own.</summary>
    public static Setting<Compounds, CompoundForm> Compound { get; } = CompoundStage.Declare("compounds", Morphology,
        c => c.Form, SettingWrites.WithCompounds, Choice<CompoundForm>.Of(Enum.GetValues<CompoundForm>()));
    /// <summary>Whether a compound's two roots have a linker between them, as German Liebe-s-brief 'love letter' has -s-.</summary>
    public static Setting<Compounds, bool> CompoundLinker { get; } = CompoundStage.Declare("compound-linker", Morphology,
        c => c is Compounds.Words { Linker: not null }, SettingWrites.WithLinker, YesNo);

    public static Stage<AgentNouns> AgentNounStage { get; } = new("agent-nouns", l => l.AgentNouns, null);
    /// <summary>How a noun for one who does something is said, as 'hunter': with an affix on the verb, as Latin vena-tor 'hunt-AGT', as a compound with 'person', as Mandarin liè-rén 'hunt-person', or with a root of its own.</summary>
    public static Setting<AgentNouns, AgentNounForm> AgentNoun { get; } = AgentNounStage.Declare("agent-nouns", Morphology,
        a => a.Form, SettingWrites.WithAgentNouns, Choice<AgentNounForm>.Of(Enum.GetValues<AgentNounForm>()));

    public static Stage<Causatives> CausativeStage { get; } = new("causatives", l => l.Causatives, null);
    /// <summary>How a causing is said compactly where nothing else decides it, as in 'he fed the dogs': with an affix on the verb, as Turkish ye-dir 'eat-CAUS', or not at all, so with 'make'.</summary>
    public static Setting<Causatives, CausativeMarking> Causative { get; } = CausativeStage.Declare("causative", Clauses,
        c => c.Causative is null ? CausativeMarking.Periphrastic : CausativeMarking.Affix, SettingWrites.WithCausative, Choice<CausativeMarking>.Of(Enum.GetValues<CausativeMarking>()));
    /// <summary>Whether the language has a middle, a marker on a change with no cause given, as Russian dver' otkryla-s' 'the door opened-MID'.</summary>
    public static Setting<Causatives, bool> Middle { get; } = CausativeStage.Declare("middle", Clauses,
        c => c.Middle is not null, SettingWrites.WithMiddle, YesNo);
    /// <summary>Which side of pairs like 'the key turns' and 'she turns the key' the language leans toward marking: the caused, the uncaused, neither, or no side much more than another.</summary>
    public static Setting<Causatives, AlternationLean> Alternation { get; } = CausativeStage.Declare("alternation", Clauses,
        c => c.Lean, SettingWrites.WithAlternation, Choice<AlternationLean>.Of(Enum.GetValues<AlternationLean>()));

    public static Stage<Reflexives> ReflexiveStage { get; } = new("reflexives", l => l.Reflexives, null);
    private static readonly Part<Reflexives> ReflexivePart = new("The reflexive", (drawn, from) => drawn with { Reflexive = from.Reflexive });
    private static readonly Part<Reflexives> ReciprocalPart = new("The reciprocal", (drawn, from) => drawn with { Reciprocal = from.Reciprocal });
    /// <summary>How a reflexive, as 'himself' in 'he saw himself', is said as a word: one of its own, as Russian sebja; a noun with the subject as its possessor, as Basque bere burua 'his head'; or the subject's own pronoun.</summary>
    public static Setting<Reflexives, ReflexiveForm> Reflexive { get; } = ReflexiveStage.Declare("reflexive", Clauses,
        r => r.Reflexive.Form, ReflexivePart, Choice<ReflexiveForm>.Of(Enum.GetValues<ReflexiveForm>()));
    /// <summary>How a reciprocal, as 'each other' in 'they saw each other', is said: as the reflexive is, with a word of its own, or with an affix on the verb, as Swahili pend-an-a 'love each other'.</summary>
    public static Setting<Reflexives, ReciprocalForm> Reciprocal { get; } = ReflexiveStage.Declare("reciprocal", Clauses,
        r => r.Reciprocal.Form, ReciprocalPart, Choice<ReciprocalForm>.Of(Enum.GetValues<ReciprocalForm>()));

    public static Stage<Antipassive?> AntipassiveStage { get; } = new("antipassive", l => l.Antipassive, null);
    /// <summary>Whether the language has an antipassive, an affix on a transitive verb whose object goes unsaid, as Chukchi ine- is.</summary>
    public static Setting<Antipassive?, bool> HasAntipassive { get; } = AntipassiveStage.Declare("antipassive", Clauses,
        a => a is not null, SettingWrites.WithAntipassive, YesNo);

    public static Stage<Modals> ModalStage { get; } = new("modals", l => l.Modals, null);
    /// <summary>Whether each edge of the modality map joins its two modalities, so they share a marker.</summary>
    public static IReadOnlyList<Setting<Modals, bool>> ModalityEdges { get; } =
    [
        .. ModalityMap.Edges.Select(e => (e.First, e.Second)).Select(edge => ModalStage.Declare(
            $"modalities-{edge.First.Name.ToLowerInvariant()}-{edge.Second.Name.ToLowerInvariant()}", Clauses,
            m => m.Joined.Contains(edge), (m, joined) => SettingWrites.WithModalEdge(m, edge, joined), YesNo)),
    ];
    /// <summary>How each modality is marked: by an affix on the verb, a modal verb or a particle.</summary>
    public static IReadOnlyList<Setting<Modals, ModalKind>> ModalMarkers { get; } =
    [
        .. ModalityMap.Modalities.Select(modality => ModalStage.Declare($"{modality.Name.ToLowerInvariant()}-modal", Clauses,
            m => SettingWrites.KindOf(m.Markers[modality]), (m, kind) => SettingWrites.WithModalKind(m, modality, kind),
            Choice<ModalKind>.Of(Enum.GetValues<ModalKind>()))),
    ];

    public static Stage<Aspects> AspectStage { get; } = new("aspects", l => l.Aspects, null);
    //each aspect's marker is coined on its own, so each is a part
    private static readonly Part<Aspects> PerfectPart = new("The perfect's marker", (drawn, from) => drawn with { Perfect = from.Perfect });
    private static readonly Part<Aspects> ProgressivePart = new("The progressive's marker", (drawn, from) => drawn with { Progressive = from.Progressive });
    private static readonly Part<Aspects> HabitualPart = new("The habitual's marker", (drawn, from) => drawn with { Habitual = from.Habitual });
    private static readonly Part<Aspects> InceptivePart = new("The inceptive's marker", (drawn, from) => drawn with { Inceptive = from.Inceptive });
    private static readonly Part<Aspects> CessativePart = new("The cessative's marker", (drawn, from) => drawn with { Cessative = from.Cessative });
    //the kinds each can be, which are the ways the generator's odds mark it
    private static readonly AspectKind[] PerfectKinds = [AspectKind.None, AspectKind.Affix, AspectKind.Particle, AspectKind.Have, AspectKind.Be, AspectKind.Finish];
    private static readonly AspectKind[] ProgressiveKinds = [AspectKind.None, AspectKind.Affix, AspectKind.Particle, AspectKind.Be, AspectKind.Sit];
    private static readonly AspectKind[] HabitualKinds = [AspectKind.None, AspectKind.Affix, AspectKind.Particle, AspectKind.Be];
    //a marker on the verb, or none, where the language says it with a verb of its own, as English does with 'begin' or 'stop'
    private static readonly AspectKind[] PhaseKinds = [AspectKind.None, AspectKind.Affix, AspectKind.Particle];
    /// <summary>How the perfect is marked: not at all, by an affix, a particle, or an auxiliary 'have', 'be' or 'finish'.</summary>
    public static Setting<Aspects, AspectKind> Perfect { get; } = AspectStage.Declare("perfect", Clauses,
        a => SettingWrites.KindOf(a.Perfect), PerfectPart, Choice<AspectKind>.Of(PerfectKinds));
    /// <summary>How the progressive is marked: not at all, by an affix, a particle, or an auxiliary 'be' or 'sit'.</summary>
    public static Setting<Aspects, AspectKind> Progressive { get; } = AspectStage.Declare("progressive", Clauses,
        a => SettingWrites.KindOf(a.Progressive), ProgressivePart, Choice<AspectKind>.Of(ProgressiveKinds));
    /// <summary>How the habitual is marked: not at all, by an affix, a particle, or an auxiliary 'be'.</summary>
    public static Setting<Aspects, AspectKind> Habitual { get; } = AspectStage.Declare("habitual", Clauses,
        a => SettingWrites.KindOf(a.Habitual), HabitualPart, Choice<AspectKind>.Of(HabitualKinds));
    /// <summary>How beginning to do something is marked on the verb: not at all, where it's said with 'begin', by an affix or by a particle.</summary>
    public static Setting<Aspects, AspectKind> Inceptive { get; } = AspectStage.Declare("inceptive", Clauses,
        a => SettingWrites.KindOf(a.Inceptive), InceptivePart, Choice<AspectKind>.Of(PhaseKinds));
    /// <summary>How ceasing to do something is marked on the verb: not at all, where it's said with 'stop', by an affix or by a particle.</summary>
    public static Setting<Aspects, AspectKind> Cessative { get; } = AspectStage.Declare("cessative", Clauses,
        a => SettingWrites.KindOf(a.Cessative), CessativePart, Choice<AspectKind>.Of(PhaseKinds));
    /// <summary>The settings of how each aspect is marked.</summary>
    public static IReadOnlyList<Setting<Aspects, AspectKind>> AspectMarkers { get; } = [Perfect, Progressive, Habitual, Inceptive, Cessative];

    //noun phrases

    public static Stage<Possession> PossessionStage { get; } = new("possession", l => l.Possession, null);
    public static Setting<Possession, PossessiveMarking> PossessiveMarking { get; } = PossessionStage.Declare("possession", Nouns,
        SettingWrites.MarkingOf, SettingWrites.WithPossession, Choice<PossessiveMarking>.Of(Enum.GetValues<PossessiveMarking>()));
    /// <summary>Which side of the possessed noun its affix agreeing with the possessor goes on, where there's one.</summary>
    public static Setting<Possession, ExponentPosition> PossessiveAffixes { get; } = PossessionStage.Declare("possessive-affixes", Nouns,
        SettingWrites.PossessiveAffixesOf, SettingWrites.WithPossessiveAffixes,
        new Choice<ExponentPosition>([("Prefix", ExponentPosition.Prefix), ("Suffix", ExponentPosition.Suffix)]));

    public static Stage<GenderSystem> GenderStage { get; } = new("genders", l => l.Genders, null);
    public static Setting<GenderSystem, NounGenders> Genders { get; } = GenderStage.Declare("genders", Nouns,
        g => g.Genders, SettingWrites.WithGenders, Choice<NounGenders>.Of(Enum.GetValues<NounGenders>()));
    public static Setting<GenderSystem, GenderAssignment> GenderAssignment { get; } = GenderStage.Declare("gender-assignment", Nouns,
        g => g.Assignment, SettingWrites.WithAssignment, Choice<GenderAssignment>.Of(Enum.GetValues<GenderAssignment>()));

    public static Stage<NumeralSystem> NumeralStage { get; } = new("numerals", l => l.Numerals, null);
    //the ordinals are coined apart from the cardinals, whose words the base decides
    private static readonly Part<NumeralSystem> OrdinalsPart = new("The ordinals", (drawn, from) => drawn with { Ordinals = from.Ordinals });
    /// <summary>How numbers are built past the first few words: on tens, on twenties, or not at all.</summary>
    public static Setting<NumeralSystem, NumeralBase> NumeralBase { get; } = NumeralStage.Declare("numeral-base", Nouns,
        n => n.Base, SettingWrites.Unwritable<NumeralSystem, NumeralBase>("Numerals on another base"), Choice<NumeralBase>.Of(Enum.GetValues<NumeralBase>()));
    /// <summary>Whether a numeral goes before its noun.</summary>
    public static Setting<NumeralSystem, bool> NumeralsBeforeNoun { get; } = NumeralStage.Declare("numerals-before-noun", Nouns,
        n => n.BeforeNoun, (n, before) => n with { BeforeNoun = before }, YesNo);
    /// <summary>How 'first', 'second' and the rest are said.</summary>
    public static Setting<NumeralSystem, OrdinalType> Ordinals { get; } = NumeralStage.Declare("ordinals", Nouns,
        n => SettingWrites.TypeOf(n.Ordinals), OrdinalsPart, Choice<OrdinalType>.Of(Enum.GetValues<OrdinalType>()));

    public static Stage<Demonstratives> DemonstrativeStage { get; } = new("demonstratives", l => l.Demonstratives, null);
    /// <summary>How many distances demonstratives tell apart, as WALS 41A has it.</summary>
    public static Setting<Demonstratives, DistanceContrast> DistanceContrast { get; } = DemonstrativeStage.Declare("distance-contrast", Nouns,
        d => d.Contrast, SettingWrites.Unwritable<Demonstratives, DistanceContrast>("Demonstratives telling apart another number of distances"),
        Choice<DistanceContrast>.Of(Enum.GetValues<DistanceContrast>()));
    /// <summary>Where a demonstrative goes: a word before or after its noun, or an affix on it, as WALS 88A has it.</summary>
    public static Setting<Demonstratives, ExponentPosition> DemonstrativePosition { get; } = DemonstrativeStage.Declare("demonstrative-position", Nouns,
        d => d.Position, SettingWrites.WithDemonstrativePosition,
        new Choice<ExponentPosition>([("Before", ExponentPosition.PrecedingParticle), ("After", ExponentPosition.FollowingParticle),
            ("Prefix", ExponentPosition.Prefix), ("Suffix", ExponentPosition.Suffix)]));
    /// <summary>Whether a demonstrative agrees with its noun's gender, as Spanish este and esta do.</summary>
    public static Setting<Demonstratives, bool> DemonstrativeGenderAgreement { get; } = DemonstrativeStage.Declare("demonstrative-gender-agreement", Nouns,
        d => d.AgreesInGender, SettingWrites.WithDemonstrativeGenderAgreement, YesNo);
    /// <summary>Whether a demonstrative standing alone has a stem of its own, rather than being the one beside a noun, as WALS 42A has it.</summary>
    public static Setting<Demonstratives, bool> DemonstrativePronounsOwnStem { get; } = DemonstrativeStage.Declare("demonstrative-pronouns-own-stem", Nouns,
        d => d.Pronouns.Value is PronominalDemonstratives.Own, SettingWrites.WithOwnStems, YesNo);
    /// <summary>Whether 'here' and 'there' are the demonstratives standing alone, marked as a place is, rather than words of their own.</summary>
    public static Setting<Demonstratives, bool> PlacesFromDemonstratives { get; } = DemonstrativeStage.Declare("here-from-demonstratives", Nouns,
        d => d.Places.Value is PlaceDemonstratives.Shared, SettingWrites.WithPlacesFromDemonstratives, YesNo);

    public static Stage<Articles> ArticleStage { get; } = new("articles", l => l.Articles, null);
    public static Setting<Articles, DefiniteArticleKind> DefiniteArticle { get; } = ArticleStage.Declare("definite-article", Nouns,
        SettingWrites.DefiniteOf, SettingWrites.WithDefinite, Choice<DefiniteArticleKind>.Of(Enum.GetValues<DefiniteArticleKind>()));
    public static Setting<Articles, IndefiniteArticleKind> IndefiniteArticle { get; } = ArticleStage.Declare("indefinite-article", Nouns,
        SettingWrites.IndefiniteOf, SettingWrites.WithIndefinite, Choice<IndefiniteArticleKind>.Of(Enum.GetValues<IndefiniteArticleKind>()));
    /// <summary>Whether an article agrees with its noun's gender, as Spanish el and la do.</summary>
    public static Setting<Articles, bool> ArticleGenderAgreement { get; } = ArticleStage.Declare("article-gender-agreement", Nouns,
        a => a.Definite?.Article.AgreesInGender == true || a.Indefinite?.AgreesInGender == true, SettingWrites.WithArticleGenderAgreement, YesNo);
    /// <summary>Whether the definite article stays beside a demonstrative, as Greek aftó to spíti 'this the house' keeps it.</summary>
    public static Setting<Articles, bool> ArticleWithDemonstrative { get; } = ArticleStage.Declare("article-with-demonstrative", Nouns,
        a => a.WithDemonstrative, SettingWrites.WithArticleWithDemonstrative, YesNo);

    public static Stage<Indefinites> IndefiniteStage { get; } = new("indefinites", l => l.Indefinites, null);
    /// <summary>What indefinite pronouns like 'someone' are made from, as WALS 46A has it.</summary>
    public static Setting<Indefinites, IndefinitePronouns> IndefinitePronouns { get; } = IndefiniteStage.Declare("indefinite-pronouns", Nouns,
        i => i.Type, SettingWrites.WithIndefinitePronouns, Choice<IndefinitePronouns>.Of(Enum.GetValues<IndefinitePronouns>()));
    /// <summary>Whether a negative indefinite like 'nobody' takes the verb's negation too, as WALS 115A has it.</summary>
    public static Setting<Indefinites, NegativeIndefiniteNegation> NegativeIndefiniteNegation { get; } = IndefiniteStage.Declare("negative-indefinite-negation", Nouns,
        i => i.Negation, (i, negation) => i with { Negation = negation }, Choice<NegativeIndefiniteNegation>.Of(Enum.GetValues<NegativeIndefiniteNegation>()));
    /// <summary>Whether a quantifier like 'all' goes before its noun.</summary>
    public static Setting<Indefinites, bool> QuantifiersBeforeNoun { get; } = IndefiniteStage.Declare("quantifiers-before-noun", Nouns,
        i => i.QuantifiersBeforeNoun, (i, before) => i with { QuantifiersBeforeNoun = before }, YesNo);

    //joining clauses and nouns

    public static Stage<Conjunctions> ConjunctionStage { get; } = new("conjunctions", l => l.Conjunctions, null);
    /// <summary>Whether 'and' between nouns is the word for 'with', as in 'the dog with the cat slept'.</summary>
    public static Setting<Conjunctions, bool> AndIsWith { get; } = ConjunctionStage.Declare("and-is-with", Clauses,
        c => c.NounAnd.Value is NounAnd.With, SettingWrites.WithAndIsWith, YesNo);
    /// <summary>How clauses are joined with 'and'.</summary>
    public static Setting<Conjunctions, ClauseAnd> ClauseAnd { get; } = ConjunctionStage.Declare("clause-and", Clauses,
        SettingWrites.ClauseAndOf, SettingWrites.WithClauseAnd, Choice<ClauseAnd>.Of(Enum.GetValues<ClauseAnd>()));

    public static Stage<Subordination> SubordinationStage { get; } = new("subordination", l => l.Subordination, null);
    //the edges come before the markers, since joining two regions gives them one marker, which a
    //marker's fixed position then goes on
    /// <summary>Whether each edge of the subordinator map joins its two subordinators, so they share a marker.</summary>
    public static IReadOnlyList<Setting<Subordination, bool>> SubordinatorEdges { get; } =
    [
        .. SubordinatorMap.Edges.Select(e => (e.First, e.Second)).Select(edge => SubordinationStage.Declare(
            $"subordinators-{Lower(edge.First)}-{Lower(edge.Second)}", Clauses,
            s => s.Joined.Contains(edge), (s, joined) => SettingWrites.WithSubordinatorEdge(s, edge, joined), YesNo)),
    ];
    /// <summary>Where each kind of subordinate clause is marked: by a word at its start or its end, or a suffix on its verb.</summary>
    public static IReadOnlyList<Setting<Subordination, ExponentPosition>> SubordinatorPositions { get; } =
    [
        .. SubordinatorMap.Subordinators.Select(subordinator => SubordinationStage.Declare($"{Lower(subordinator)}-subordinator", Clauses,
            s => s.Markers[subordinator].Marker.Position, (s, position) => SettingWrites.WithSubordinatorPosition(s, subordinator, position),
            new Choice<ExponentPosition>([("Initial", ExponentPosition.PrecedingParticle), ("Final", ExponentPosition.FollowingParticle), ("Suffix", ExponentPosition.Suffix)]))),
    ];
    /// <summary>Whether each kind of subordinate clause comes before the main clause.</summary>
    public static IReadOnlyList<Setting<Subordination, bool>> SubordinateClauseFirst { get; } =
    [
        .. SubordinatorMap.Subordinators.Select(subordinator => SubordinationStage.Declare($"{Lower(subordinator)}-clause-first", Clauses,
            s => s.Markers[subordinator].BeforeMain,
            (s, first) => s with { Markers = new Dictionary<Subordinator, SubordinatorMarking>(s.Markers) { [subordinator] = s.Markers[subordinator] with { BeforeMain = first } } },
            YesNo)),
    ];
    /// <summary>Whether a purpose clause's verb keeps its ordinary form, as WALS 125A asks.</summary>
    public static Setting<Subordination, BalanceKind> PurposeBalance { get; } = SubordinationStage.Declare("purpose-balance", Clauses,
        s => s.Markers[Subordinator.Purpose].Balance.Kind, (s, balance) => SettingWrites.WithBalance(s, [Subordinator.Purpose], balance), Choice<BalanceKind>.Of(Enum.GetValues<BalanceKind>()));
    /// <summary>Whether a reason clause's verb keeps its ordinary form, as WALS 127A asks.</summary>
    public static Setting<Subordination, BalanceKind> ReasonBalance { get; } = SubordinationStage.Declare("reason-balance", Clauses,
        s => s.Markers[Subordinator.Because].Balance.Kind, (s, balance) => SettingWrites.WithBalance(s, [Subordinator.Because], balance), Choice<BalanceKind>.Of(Enum.GetValues<BalanceKind>()));
    /// <summary>
    /// Whether the verb of a 'when' clause keeps its ordinary form, as WALS 126A asks, and so the
    /// other temporal and conditional clauses' verbs, which follow it.
    /// </summary>
    public static Setting<Subordination, BalanceKind> TemporalBalance { get; } = SubordinationStage.Declare("temporal-balance", Clauses,
        s => s.Markers[Subordinator.When].Balance.Kind,
        (s, balance) => SettingWrites.WithBalance(s, [Subordinator.If, Subordinator.When, Subordinator.Before, Subordinator.After, Subordinator.Until], balance),
        Choice<BalanceKind>.Of(Enum.GetValues<BalanceKind>()));

    private static string Lower(Subordinator subordinator) => subordinator.ToString().ToLowerInvariant();

    public static Stage<Complementation> ComplementationStage { get; } = new("complementation", l => l.Complementation, null);
    /// <summary>
    /// Where the complementizer of a clause saying what's said, known or seen goes: nowhere, a word
    /// at its start or end, or a suffix on its verb.
    /// </summary>
    public static Setting<Complementation, ComplementizerPosition> PropositionComplementizer { get; } = ComplementationStage.Declare("proposition-complementizer", Clauses,
        c => c.Proposition.Position, (c, position) => SettingWrites.WithComplementizer(c, ComplementKind.Proposition, position),
        Choice<ComplementizerPosition>.Of(Enum.GetValues<ComplementizerPosition>()));
    /// <summary>Where the complementizer of a clause saying what's wanted, tried or begun goes.</summary>
    public static Setting<Complementation, ComplementizerPosition> EventComplementizer { get; } = ComplementationStage.Declare("event-complementizer", Clauses,
        c => c.Event.Position, (c, position) => SettingWrites.WithComplementizer(c, ComplementKind.Event, position),
        Choice<ComplementizerPosition>.Of(Enum.GetValues<ComplementizerPosition>()));
    /// <summary>Whether the verb of a clause saying what's said, known or seen keeps its ordinary form.</summary>
    public static Setting<Complementation, BalanceKind> PropositionBalance { get; } = ComplementationStage.Declare("proposition-balance", Clauses,
        c => c.Proposition.Balance.Kind, (c, balance) => c with { Proposition = SettingWrites.WithBalance(c.Proposition, balance) }, Choice<BalanceKind>.Of(Enum.GetValues<BalanceKind>()));
    /// <summary>
    /// Whether the verb of a clause saying what's wanted, tried or begun keeps its ordinary form, as
    /// WALS 124A asks of 'want': deranked is its implicit subject, and balanced its overt one.
    /// </summary>
    public static Setting<Complementation, BalanceKind> EventBalance { get; } = ComplementationStage.Declare("event-balance", Clauses,
        c => c.Event.Balance.Kind, (c, balance) => c with { Event = SettingWrites.WithBalance(c.Event, balance) }, Choice<BalanceKind>.Of(Enum.GetValues<BalanceKind>()));
    /// <summary>How a quotation is marked: not at all, with the complementizer, or with a word of its own.</summary>
    public static Setting<Complementation, QuotativeKind> Quotative { get; } = ComplementationStage.Declare("quotative", Clauses,
        c => c.QuotativeKind, SettingWrites.WithQuotative, Choice<QuotativeKind>.Of(Enum.GetValues<QuotativeKind>()));
    /// <summary>Whether a complement clause that keeps its verb, or a quotation, goes last in its clause.</summary>
    public static Setting<Complementation, bool> ComplementsLast { get; } = ComplementationStage.Declare("complements-last", Clauses,
        c => c.Last, (c, last) => c with { Last = last }, YesNo);
    /// <summary>How 'want' is said: a verb, or an affix or particle on the verb of what's wanted, as WALS 124A has it.</summary>
    public static Setting<Complementation, DesiderativeKind> Desiderative { get; } = ComplementationStage.Declare("desiderative", Clauses,
        c => c.DesiderativeKind, SettingWrites.WithDesiderative, Choice<DesiderativeKind>.Of(Enum.GetValues<DesiderativeKind>()));

    public static Stage<Relativization> RelativizationStage { get; } = new("relativization", l => l.Relativization, null);
    /// <summary>Whether a relative clause goes before its noun.</summary>
    public static Setting<Relativization, bool> RelativeClausesFirst { get; } = RelativizationStage.Declare("relative-clauses-before-noun", Clauses,
        r => r.BeforeNoun, (r, before) => r with { BeforeNoun = before }, YesNo);
    /// <summary>How a relative clause says its noun as its subject, as WALS 122A has it.</summary>
    public static Setting<Relativization, RelativeStrategy> SubjectRelativization { get; } = RelativizationStage.Declare("subject-relativization", Clauses,
        r => r.Subject, (r, strategy) => r with { Subject = strategy }, Choice<RelativeStrategy>.Of(Enum.GetValues<RelativeStrategy>()));
    /// <summary>How a relative clause says its noun as its object.</summary>
    public static Setting<Relativization, RelativeStrategy> ObjectRelativization { get; } = RelativizationStage.Declare("object-relativization", Clauses,
        r => r.Object, (r, strategy) => r with { Object = strategy }, Choice<RelativeStrategy>.Of(Enum.GetValues<RelativeStrategy>()));
    /// <summary>How a relative clause says its noun in any other role, as WALS 123A has it.</summary>
    public static Setting<Relativization, RelativeStrategy> ObliqueRelativization { get; } = RelativizationStage.Declare("oblique-relativization", Clauses,
        r => r.Oblique, (r, strategy) => r with { Oblique = strategy }, Choice<RelativeStrategy>.Of(Enum.GetValues<RelativeStrategy>()));
    /// <summary>What marks a relative clause: nothing, a word at its edge beside its noun, or an affix on its verb.</summary>
    public static Setting<Relativization, RelativizerKind> Relativizer { get; } = RelativizationStage.Declare("relativizer", Clauses,
        r => r.RelativizerKind, SettingWrites.WithRelativizer, Choice<RelativizerKind>.Of(Enum.GetValues<RelativizerKind>()));

    //comparison

    public static Stage<Comparison> ComparisonStage { get; } = new("comparison", l => l.Comparison, null);
    public static Setting<Comparison, ComparisonKind> Comparison { get; } = ComparisonStage.Declare("comparison", Comparing,
        SettingWrites.ComparisonKindOf, SettingWrites.WithComparison, Choice<ComparisonKind>.Of(Enum.GetValues<ComparisonKind>()));

    public static Stage<DegreeMarking> DegreeStage { get; } = new("degree", l => l.Degree, null);
    public static Setting<DegreeMarking, MarkerKind> Comparative { get; } = DegreeStage.Declare("comparative", Comparing,
        d => d.Marker.Value is Bound ? MarkerKind.Affix : MarkerKind.Word, SettingWrites.WithComparative, Choice<MarkerKind>.Of(Enum.GetValues<MarkerKind>()));

    public static Stage<Similative> SimilativeStage { get; } = new("similative", l => l.Similative, null);
    public static Setting<Similative, MarkerKind> Similative { get; } = SimilativeStage.Declare("similative", Comparing,
        s => s.Value is Similative.Affix ? MarkerKind.Affix : MarkerKind.Word, SettingWrites.WithSimilative, Choice<MarkerKind>.Of(Enum.GetValues<MarkerKind>()));

    /// <summary>Every stage with settings, in the order they're declared.</summary>
    public static IReadOnlyList<IStage> Stages { get; } =
    [
        VowelStage, ConsonantStage, AllophoneStage, SyllableStage, StressStage, ClusterRepairStage, SyllableContactStage, DropoffStage, SoundChangeStage, SyllableChangeStage, SandhiStage, WordOrderStage, MorphologyStage, AlignmentStage,
        RoleRegionStage, CaseStage, ConfigurationRegionStage, ConfigurationPlanStage, NounTemplateStage, PluralProcessStage, DeclensionStage, NounStemStage, VerbTemplateStage, VerbProcessStage, ConjugationStage, VerbStemStage, PronounStage, PolitenessStage, PredicationStage, LocationalCopulaStage, PredicativePossessionStage, ExistentialStage, CopulaLikeVerbStage, ExperiencerStage, AdjectiveAgreementStage,
        CommandStage, NegationStage, QuestionStage, PassiveStage, CompoundStage, AgentNounStage, CausativeStage, ReflexiveStage, AntipassiveStage, ModalStage, AspectStage, PossessionStage, GenderStage, NumeralStage, DemonstrativeStage, ArticleStage, IndefiniteStage, ConjunctionStage, SubordinationStage, ComplementationStage, RelativizationStage, ComparisonStage, DegreeStage, SimilativeStage,
    ];

    /// <summary>Every setting, in the order they're declared.</summary>
    public static IReadOnlyList<ISetting> All { get; } =
    [
        .. VowelStage.Settings, .. ConsonantStage.Settings, .. AllophoneStage.Settings, .. SyllableStage.Settings, .. StressStage.Settings, .. ClusterRepairStage.Settings,
        .. SyllableContactStage.Settings, .. DropoffStage.Settings, .. SoundChangeStage.Settings, .. SyllableChangeStage.Settings, .. SandhiStage.Settings, .. WordOrderStage.Settings, .. MorphologyStage.Settings, .. AlignmentStage.Settings, .. RoleRegionStage.Settings,
        .. CaseStage.Settings, .. ConfigurationRegionStage.Settings, .. ConfigurationPlanStage.Settings, .. NounTemplateStage.Settings, .. PluralProcessStage.Settings, .. DeclensionStage.Settings, .. NounStemStage.Settings,
        .. VerbTemplateStage.Settings, .. VerbProcessStage.Settings, .. ConjugationStage.Settings, .. VerbStemStage.Settings, .. PronounStage.Settings, .. PolitenessStage.Settings, .. PredicationStage.Settings, .. LocationalCopulaStage.Settings, .. PredicativePossessionStage.Settings, .. ExistentialStage.Settings, .. CopulaLikeVerbStage.Settings, .. ExperiencerStage.Settings, .. AdjectiveAgreementStage.Settings,
        .. CommandStage.Settings, .. NegationStage.Settings, .. QuestionStage.Settings, .. PassiveStage.Settings, .. CompoundStage.Settings, .. AgentNounStage.Settings, .. CausativeStage.Settings, .. ReflexiveStage.Settings, .. AntipassiveStage.Settings, .. ModalStage.Settings, .. AspectStage.Settings, .. PossessionStage.Settings, .. GenderStage.Settings,
        .. NumeralStage.Settings, .. DemonstrativeStage.Settings, .. ArticleStage.Settings, .. IndefiniteStage.Settings, .. ConjunctionStage.Settings, .. SubordinationStage.Settings, .. ComplementationStage.Settings, .. RelativizationStage.Settings, .. ComparisonStage.Settings,
        .. DegreeStage.Settings, .. SimilativeStage.Settings,
    ];

    /// <summary>
    /// The setting a spec names this way, or null if there's none. A sound's setting has no name of
    /// its own in a spec, which gives it in its inventory's.
    /// </summary>
    public static ISetting? Named(string name) => All.FirstOrDefault(s => s.Name == name && InventoryOf(s) is null);

    /// <summary>The setting for an edge of the role map.</summary>
    public static Setting<RoleRegions, bool> RoleEdge(Role first, Role second) =>
        RoleEdges[RoleMap.Edges.Select(e => (e.First, e.Second)).ToList().IndexOf((first, second)) is var i and >= 0
            ? i : throw new ArgumentException($"The role map has no edge from {first} to {second}.")];

    /// <summary>The setting for an edge of the configuration map.</summary>
    public static Setting<ConfigurationRegions, bool> ConfigurationEdge(Configuration first, Configuration second) =>
        ConfigurationEdges[ConfigurationMap.Edges.Select(e => (e.First, e.Second)).ToList().IndexOf((first, second)) is var i and >= 0
            ? i : throw new ArgumentException($"The configuration map has no edge from {first} to {second}.")];

    /// <summary>The setting for whether a language has a case, oblique or vocative.</summary>
    public static Setting<CaseSystem, bool> HasCase(Case @case) => CaseSettings.FirstOrDefault(s => s.Name == $"{@case.Name.ToLowerInvariant()}-case")
        ?? throw new ArgumentException($"{@case.Name} has no setting: core cases follow the alignment.");

    /// <summary>The setting for how a modality is marked.</summary>
    public static Setting<Modals, ModalKind> ModalOf(Modality modality) => ModalMarkers[ModalityMap.Modalities.ToList().IndexOf(modality) is var i and >= 0
        ? i : throw new ArgumentException($"{modality.Name} isn't a modality on the map.")];

    /// <summary>The setting for an edge of the subordinator map.</summary>
    public static Setting<Subordination, bool> SubordinatorEdge(Subordinator first, Subordinator second) =>
        SubordinatorEdges[SubordinatorMap.Edges.Select(e => (e.First, e.Second)).ToList().IndexOf((first, second)) is var i and >= 0
            ? i : throw new ArgumentException($"The subordinator map has no edge from {first} to {second}.")];

    /// <summary>The setting for where a kind of subordinate clause is marked.</summary>
    public static Setting<Subordination, ExponentPosition> SubordinatorOf(Subordinator subordinator) => SubordinatorPositions[(int)subordinator];

    /// <summary>The setting for whether a kind of subordinate clause comes first.</summary>
    public static Setting<Subordination, bool> ClauseFirst(Subordinator subordinator) => SubordinateClauseFirst[(int)subordinator];

    /// <summary>The setting for an edge of the modality map.</summary>
    public static Setting<Modals, bool> ModalityEdge(Modality first, Modality second) =>
        ModalityEdges[ModalityMap.Edges.Select(e => (e.First, e.Second)).ToList().IndexOf((first, second)) is var i and >= 0
            ? i : throw new ArgumentException($"The modality map has no edge from {first.Name} to {second.Name}.")];

    /// <summary>The setting for how a configuration is marked.</summary>
    public static Setting<ConfigurationPlan, ConfigurationStrategy> MarkerOf(Configuration configuration) => configuration == Configuration.At
        ? throw new ArgumentException("At has no marker: it's what the others are said like.")
        : ConfigurationMarkers[ConfigurationMap.Configurations.ToList().IndexOf(configuration) - 1];

    /// <summary>A name as a spec writes it, as in-front for InFront.</summary>
    public static string Kebab<T>(T value) where T : struct, Enum =>
        string.Concat(value.ToString().Select((c, i) => char.IsUpper(c) && i > 0 ? $"-{char.ToLowerInvariant(c)}" : $"{char.ToLowerInvariant(c)}"));
}

/// <summary>
/// The settings of an inventory: the stage that draws it, the setting that fixes it exactly, one for
/// each sound it can have, which requires or forbids that sound, and how many sounds it has.
/// </summary>
public sealed record InventorySettings<T>(string Noun, Stage<IReadOnlyList<T>> Stage, Setting<IReadOnlyList<T>, IReadOnlyList<T>> Exact,
    IReadOnlyList<(T Sound, Setting<IReadOnlyList<T>, bool> Has)> Sounds, Setting<IReadOnlyList<T>, int> Count) where T : Phoneme
{
    /// <summary>The sounds a spec requires.</summary>
    public IReadOnlyList<T> Required(LanguageSpec spec) => [.. Sounds.Where(s => spec.Allowed(s.Has) is [true]).Select(s => s.Sound)];

    /// <summary>The sounds a spec doesn't forbid, commonest first, as they'd be written in.</summary>
    public IReadOnlyList<T> Allowed(LanguageSpec spec) => [.. Sounds.Where(s => spec.Allowed(s.Has) is not [false]).Select(s => s.Sound).OrderBy(s => s.Rank)];
}
