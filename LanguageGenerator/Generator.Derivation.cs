namespace LanguageGenerator;

//derivation: words made from other words
public static partial class Generator
{
    /*
      nothing like WALS counts how languages make agent nouns, so these are guesses, and Štekauer,
      Valera and Körtvélyessy's survey of word formation is where better ones would come from. A
      language without an affix might compound the verb with 'person', as Mandarin liè-rén
      'hunt-person' does, which isn't built, so it has a root for each, as an isolating one does
     */
    private static double AgentAffixChance(MorphologicalProfile morphology) => morphology.Fusion switch
    {
        Fusion.Concatenative => 0.85,
        Fusion.Mixed => 0.6,
        Fusion.Isolating => 0,
        _ => throw new ArgumentOutOfRangeException(nameof(morphology), morphology.Fusion, null),
    };

    //how a language makes agent nouns: an affix on the side its other affixes go, or none
    public static AgentNouns GenerateAgentNouns(Random rand, MorphologicalProfile morphology, Phonology phonology) =>
        new(rand.NextDouble() < AgentAffixChance(morphology)
            ? new Bound(CoinAffix(rand, phonology, MarkerForm(rand, true, phonology), [Derivation.Agent]), rand.NextDouble() < PrefixChance(morphology) ? Side.Before : Side.After)
            : null);
}
