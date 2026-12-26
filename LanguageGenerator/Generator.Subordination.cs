using static LanguageGenerator.BalanceKind;

namespace LanguageGenerator;

//subordinate clauses
public static partial class Generator
{
    /*
      WALS 94A crossed with 83A: how a subordinate clause is marked, in OV and VO languages. A word at
      its start in 61 OV and 304 VO languages, at its end in 91 and 2, and a suffix on its verb in 56
      and 1; the 3 and 3 with a word inside the clause are left out. 58 OV and 31 VO languages mix
      these, so each of their subordinators is drawn on its own
     */
    private static readonly (ExponentPosition Value, int Languages)[] OVSubordinatorCounts =
        [(ExponentPosition.PrecedingParticle, 61), (ExponentPosition.FollowingParticle, 91), (ExponentPosition.Suffix, 56)];
    private static readonly (ExponentPosition Value, int Languages)[] VOSubordinatorCounts =
        [(ExponentPosition.PrecedingParticle, 304), (ExponentPosition.FollowingParticle, 2), (ExponentPosition.Suffix, 1)];
    private const double OVMixed = 58.0 / (61 + 91 + 56 + 58);
    private const double VOMixed = 31.0 / (304 + 2 + 1 + 31);

    /*
      WALS 125A, 126A and 127A crossed: how the 143 languages Cristofaro codes for all three derank
      purpose, 'when' and reason clauses. They're drawn together since a language deranks purpose
      clauses first: of the 33 that always balance them, 32 balance the others too, all but Wari'.
      The other temporal and conditional clauses, which WALS doesn't count, follow 'when'
     */
    private static readonly ((BalanceKind Purpose, BalanceKind When, BalanceKind Reason) Value, int Languages)[] BalanceCounts =
    [
        ((Deranked, Deranked, Deranked), 25), ((Deranked, Deranked, Either), 8), ((Deranked, Deranked, Balanced), 5),
        ((Deranked, Either, Deranked), 2), ((Deranked, Either, Either), 12), ((Deranked, Either, Balanced), 5),
        ((Deranked, Balanced, Deranked), 2), ((Deranked, Balanced, Either), 3), ((Deranked, Balanced, Balanced), 20),
        ((Either, Deranked, Deranked), 1), ((Either, Deranked, Balanced), 1),
        ((Either, Either, Deranked), 1), ((Either, Either, Either), 9), ((Either, Either, Balanced), 6),
        ((Either, Balanced, Deranked), 1), ((Either, Balanced, Balanced), 9),
        ((Balanced, Either, Either), 1),
        ((Balanced, Balanced, Balanced), 32),
    ];

    /*
      how often each kind of clause comes before the main one. Guesses after Diessel's study of their
      order: in OV languages nearly all go first; in VO languages a conditional goes first, as
      Greenberg's Universal 14 has it, 'when' and 'after' clauses mostly do, and 'before', 'until',
      reason and purpose clauses mostly follow, in the order their events happen
     */
    private static double BeforeMainChance(Subordinator subordinator, bool objectFirst) => objectFirst
        ? (subordinator == Subordinator.Purpose ? 0.8 : 0.9)
        : subordinator switch
        {
            Subordinator.If => 0.85,
            Subordinator.When => 0.6,
            Subordinator.After => 0.65,
            Subordinator.Before => 0.35,
            Subordinator.Until => 0.15,
            Subordinator.Because => 0.2,
            Subordinator.Purpose => 0.15,
            _ => throw new ArgumentOutOfRangeException(nameof(subordinator), subordinator, null),
        };

    /*
      a short word or affix for each region of the subordinator map, kept from sounding alike, which
      each subordinator in the region uses with its own meaning. A language that mixes its kinds of
      marker draws one for each region. An isolating language puts a word at the clause's end where
      another would use a suffix
     */
    public static Subordination GenerateSubordination(Random rand, MorphologicalProfile morphology, WordOrder wordOrder, Phonology phonology)
    {
        var objectFirst = wordOrder.VerbPhraseDirectionality == HeadDirectionality.Final;
        var counts = objectFirst ? OVSubordinatorCounts : VOSubordinatorCounts;
        var mixed = rand.NextDouble() < (objectFirst ? OVMixed : VOMixed);
        var shared = Sampling.Categorical(rand, counts);
        var balances = Sampling.Categorical(rand, BalanceCounts);

        var forms = new DistinctForms();
        var markers = new Dictionary<Subordinator, SubordinatorMarking>();
        var joined = SemanticMap.Joined(rand, SubordinatorMap.Edges);
        foreach (var region in SemanticMap.Regions(SubordinatorMap.Subordinators, joined))
        {
            var position = mixed ? Sampling.Categorical(rand, counts) : shared;
            if (position == ExponentPosition.Suffix && morphology.Fusion == Fusion.Isolating)
            {
                position = ExponentPosition.FollowingParticle;
            }
            var affix = position == ExponentPosition.Suffix;
            var form = forms.Draw(() => affix ? MarkerForm(rand, true, phonology) : [.. GenerateSyllable(rand, phonology.SyllableRule, phonology.Dropoff, needsOnset: false, codaCluster: false).Phonemes]);
            foreach (var subordinator in region)
            {
                var marker = Exponent.At(position, form, [Linkage.For(subordinator)], affix ? CoinAffixAccent(rand, phonology, form) : AffixAccent.None);
                var beforeMain = rand.NextDouble() < BeforeMainChance(subordinator, objectFirst);
                var markedAs = Sampling.Categorical(rand, SubordinatorMap.AttachmentsOf(subordinator));
                var balance = subordinator switch
                {
                    Subordinator.Purpose => balances.Purpose,
                    Subordinator.Because => balances.Reason,
                    Subordinator.If or Subordinator.When or Subordinator.Before or Subordinator.After or Subordinator.Until => balances.When,
                    _ => throw new ArgumentOutOfRangeException(nameof(subordinator), subordinator, null),
                };
                markers[subordinator] = new SubordinatorMarking(marker, Balance.Of(balance, markedAs), beforeMain);
            }
        }
        return new Subordination(markers, joined);
    }
}
