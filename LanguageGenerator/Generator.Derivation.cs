namespace LanguageGenerator;

//derivation and compounding: words made from other words
public static partial class Generator
{
    /*
      nothing like WALS counts how languages say compounds, so these are guesses: nearly every
      language compounds, mostly as one word, some as a phrase with the modifier as a possessor, as
      the Romance languages do, and a few keep a root for each
     */
    private static readonly (CompoundKind Value, int Weight)[] CompoundWeights =
        [(CompoundKind.Word, 75), (CompoundKind.Phrase, 15), (CompoundKind.Root, 10)];

    private enum CompoundKind { Word, Phrase, Root }

    /*
      Bauer finds the modifier first in 9 of the 10 languages of his sample with adjectives before
      the noun, but in only 11 of the 21 with them after it
     */
    private static double ModifierFirstChance(WordOrder wordOrder) => wordOrder.NounPhraseDirectionality switch
    {
        HeadDirectionality.Final => 9.0 / 10,
        HeadDirectionality.Initial => 11.0 / 21,
        _ => throw new ArgumentOutOfRangeException(nameof(wordOrder), wordOrder.NounPhraseDirectionality, null),
    };

    //nobody counts linkers either: Germanic, Slavic and Greek have them, so it's a guess, and an isolating language has no affixes
    private const double LinkerChance = 0.25;

    //how a language says compounds: as one word, with the modifier on a side and maybe a linker, as a phrase, or not at all
    public static Compounds GenerateCompounds(Random rand, MorphologicalProfile morphology, WordOrder wordOrder, Phonology phonology) =>
        Sampling.Categorical(rand, CompoundWeights) switch
        {
            CompoundKind.Word => new Compounds.Words(rand.NextDouble() < ModifierFirstChance(wordOrder),
                morphology.Fusion != Fusion.Isolating && rand.NextDouble() < LinkerChance ? CoinAffix(rand, phonology, MarkerForm(rand, true, phonology), [Linking.Linker]) : null),
            CompoundKind.Phrase => new Compounds.Phrases(),
            CompoundKind.Root => new Compounds.OwnRoots(),
            var kind => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };

    /*
      nothing like WALS counts how languages make agent nouns, so these are guesses, and Štekauer,
      Valera and Körtvélyessy's survey of word formation is where better ones would come from. A
      language without an affix often compounds the verb with 'person', as Mandarin liè-rén
      'hunt-person' does, where its compounds are words
     */
    private static double AgentAffixChance(MorphologicalProfile morphology) => morphology.Fusion switch
    {
        Fusion.Concatenative or Fusion.Ablaut => 0.85,
        Fusion.Mixed => 0.6,
        Fusion.Isolating => 0,
        _ => throw new ArgumentOutOfRangeException(nameof(morphology), morphology.Fusion, null),
    };

    private const double AgentCompoundChance = 0.6;

    /*
      an agent affix is built on the verb's plain stem mostly, and now and then on another of its
      stems, as Latin -tor is on the stem of the perfect participle, a guess. A stem that only one
      derivation is built on would be no different from that derivation's own form, so a stem of the
      agent's own waits for a second derivation to share it, as Latin's action nouns in -tiō do
     */
    private const double AgentOtherStemChance = 0.2;

    //how a language makes agent nouns: an affix on the side its other affixes go, on one of the verb's stems, a compound with 'person', or neither
    public static AgentNouns GenerateAgentNouns(Random rand, MorphologicalProfile morphology, Compounds compounds, Paradigm verbs, Phonology phonology)
    {
        if (rand.NextDouble() < AgentAffixChance(morphology))
        {
            var affix = new Bound(CoinAffix(rand, phonology, MarkerForm(rand, true, phonology), [Derivation.Agent]), rand.NextDouble() < PrefixChance(morphology) ? Side.Before : Side.After);
            var others = verbs.StemSpace.Slots.Skip(1).ToList();
            return new AgentNouns.Affix(affix, others.Count > 0 && rand.NextDouble() < AgentOtherStemChance ? others[rand.Next(others.Count)] : StemSlot.Plain);
        }
        return compounds is Compounds.Words && rand.NextDouble() < AgentCompoundChance ? new AgentNouns.Compound() : new AgentNouns.Own();
    }
}
