namespace LanguageGenerator;

//comparison and the other degrees: what marks an adjective's grade, and its standard, in one clause or two
public static partial class Syntax
{
    /*
      a noun phrase whose adjective is compared with a standard, in a language that compares by
      exceeding or with two clauses, which are clause constructions: the phrase without the adjective,
      and a relative clause to go in its place. Exceeding, the relative clause compares, as in 'arms that
      are strong, exceed yours'; with two clauses, it says the adjective plainly, and the clause
      denying it of the standard follows the phrase, as in 'arms that are strong, yours are not
      strong'. Both are at the present, since a noun phrase has no time of its own, which the clause
      it's in would say more truly. Null for any other phrase
     */
    private static (NounPhrase Plain, Propositional? Comparing, Sentence? Denial)? ComparedByClause(Speech speech, NounPhrase phrase)
    {
        bool ByClause(Adjective adjective) => Standards(adjective).Any(s => speech.Language.Comparison.Value is Comparison.Exceed || InTwoClauses(speech, s));
        if (phrase.Head.Value is not Noun noun || noun.Adjectives.ToList().FindIndex(ByClause) is var at && at < 0)
        {
            return null;
        }
        if (noun.Adjectives.Skip(at + 1).Any(a => a.Grade is { Value: Comparative { Standard: not null } }))
        {
            throw new ArgumentException("A noun phrase that compares by a relative clause can't have another comparison yet.", nameof(phrase));
        }
        var compared = noun.Adjectives[at];
        var standard = Standards(compared).Single();
        var conjoined = InTwoClauses(speech, standard);
        var comparing = new Proposition(new Event(new Being(conjoined ? Uncompared(compared) : compared, new Plain()), new Gap(null), [], []), Tense.Present);
        Sentence? denial = conjoined ? Denial(Uncompared(compared), standard) : (Sentence?)null;
        return (phrase with { Head = noun with { Adjectives = [.. noun.Adjectives.Where((_, i) => i != at)] } }, comparing, denial);
    }

    /*
      a standard of comparison goes right before the adjective in an OV language, as Japanese Taroo
      yori takai 'Taro-from tall' and Turkish kedi-den büyük 'cat-from big' have it, which Dryer finds
      follows the order of object and verb as degree words don't. In a VO language it stays nearest
      the verb where obliques go, which comes after the adjective in all but the few VO languages whose
      obliques go first. An exceeded standard goes the same way, though whether an OV language puts
      its 'exceed' phrase first is a guess
     */
    private static bool StandardBeforeAdjective(Speech speech) => speech.Language.WordOrder.VerbPhraseDirectionality == HeadDirectionality.Final;

    /*
      a locational standard takes its role's case or adposition, and a particle's standard the plain
      case a subject takes, with the particle on its side. A standard that's exceeded is the object
      of a bare verb 'exceed', on the side of it the language puts objects. A conjoined comparison is
      two clauses, the second denying the property of the standard, as in 'Marta is tall, the men
      are not tall'. The adjective is comparative where the language marks it so alongside a
      standard, and always with no standard, which is 'more' than something already known
     */
    private static ClauseWords ComparativeWords(Speech speech, Spine spine, Being being, Comparative compared, Rank rank)
    {
        if (spine.Tense is null || spine.HasModal || rank.Value is not Balanced)
        {
            throw new ArgumentException("Only a clause that states something compares, with no modal yet.", nameof(spine));
        }
        if (!compared.Standard.HasValue)
        {
            return Copular(speech, spine, being, rank, []);
        }
        var standard = compared.Standard.GetValueOrDefault();
        if (!InTwoClauses(speech, standard))
        {
            return Copular(speech, spine, being, rank, StandardWords(speech, standard));
        }
        var plain = Uncompared((Adjective)being.Attribute.Value!);
        var first = Copular(speech, spine, being with { Attribute = plain }, rank, []);
        return Conjoined(first, standard switch
        {
            Argument phrase => Copular(speech, Recasting.Contrary(spine with { Event = spine.Event with { Subject = phrase, Obliques = [], Adverbs = [] } }),
                being with { Attribute = plain }, new Balanced([], false), []),
            Propositional => Words(speech, Denial(plain, standard)),
        });
    }

    //the two clauses of a conjoined comparison. Both say the same verb, so either's will do, where the first dropped its copula and the second didn't
    private static ClauseWords Conjoined(ClauseWords first, ClauseWords second) => new([.. first.Words, .. second.Words], first.Finite ?? second.Finite);

    //an adjective as each clause of a conjoined comparison says it, plainly, with the 'very' that says 'much' if it has one
    private static Adjective Uncompared(Adjective adjective) =>
        new(adjective.Meaning, adjective.Grade is { Value: Comparative { Differential.Value: Much } } ? new Intensified() : (Grade?)null);

    /*
      a clause whose manner is compared with a standard, in a language that compares with two
      clauses: the clause with its manner said plainly, then the clause again of the standard,
      denying it, with only that manner, as in 'the dog walks fast, the cat doesn't walk fast'. It's
      said balanced and states something, with no modal or phase, as be's comparison is. Null for any
      other clause
     */
    private static ClauseWords? ConjoinedManner(Speech speech, Spine spine, Rank rank)
    {
        var adverbs = spine.Event.Adverbs;
        var at = adverbs.ToList().FindIndex(a => InTwoClauses(speech, a));
        if (at < 0)
        {
            return null;
        }
        if (spine.Tense is null || spine.IsNegated || spine.HasModal || spine.HasPhase || rank.Value is not Balanced)
        {
            throw new ArgumentException("A conjoined comparison of a manner is said only of a clause that states something, not negated and with no modal or phase yet.", nameof(spine));
        }
        var manner = ((Manner)adverbs[at].Value!).Adjective;
        var standard = Standards(manner).Single();
        Adverbial plain = new Manner(Uncompared(manner));
        var first = Words(speech, spine with { Event = spine.Event with { Adverbs = [.. adverbs.Select((a, i) => i == at ? plain : a)] } }, rank);
        var second = standard switch
        {
            Argument phrase => Words(speech, Recasting.Denied(spine with { Event = spine.Event with { Subject = phrase, Obliques = [], Adverbs = [plain] } }), new Balanced([], false)),
            Propositional => Words(speech, Denial(Uncompared(manner), standard)),
        };
        return Conjoined(first, second);
    }

    //whether an adverb is a manner compared in two clauses, as InTwoClauses says
    private static bool InTwoClauses(Speech speech, Adverbial adverbial) =>
        adverbial.Value is Manner { Adjective.Grade.Value: Comparative { Standard: { } standard } } && InTwoClauses(speech, standard);

    //'exceed' and its object, on the side of it the language puts objects
    private static IReadOnlyList<Word> Exceeding(Speech speech, Comparison.Exceed exceed, IReadOnlyList<Word> @object)
    {
        IReadOnlyList<Word> verb = [new Word([exceed.Verb.Root])];
        return speech.Language.WordOrder.VerbPhraseDirectionality == HeadDirectionality.Initial ? [.. verb, .. @object] : [.. @object, .. verb];
    }

    /*
      an adjective's words with its grade said, wherever the adjective is: 'very' beside it if it's
      intensified, and a comparative's marker where the language marks one, which is always with no
      standard, and with one only where the language marks it alongside a standard. A comparative by
      much takes the language's 'very' until a language has a word of its own for 'much', as Turkish
      çok is both. 'Very' goes on first, so that the comparative's marker is the nearer, as in 'much
      bigger'
     */
    private static IReadOnlyList<Word> Graded(Speech speech, IReadOnlyList<Word> words, Root root, Adjective adjective) => adjective.Grade switch
    {
        null => words,
        { Value: Intensified } => WithMarker(words, root, speech.Language.Intensifier),
        //a standard's own adjective, said where it's the verb, as other degrees of it are
        { Value: DegreeGap } => words,
        { Value: Comparative compared } => Compared(speech, WithMarker(words, root, compared.Differential is { Value: Much } ? speech.Language.Intensifier : (Exponent?)null), root, adjective,
            compared.Standard.HasValue && !speech.Language.Degree.WithStandard ? null : (Exponent?)speech.Language.Degree.Marker),
    };

    //an adjective's words with a marker of degree, if it has one: an affix next to its root, inside
    //any agreement or tense, or a word beside it
    private static IReadOnlyList<Word> WithMarker(IReadOnlyList<Word> words, Root adjective, Exponent? degree) =>
        degree is { } marker ? marker.Place(words, words.ToList().FindIndex(w => w.Realizes(adjective)), Reach.Root) : words;

    /*
      an adjective's words with the comparative's marker, and under an affix, the comparative stem the
      adjective keeps, if any, as good has bett- in bett-er and Latin bonus mel- in mel-ior: Bobaljik
      finds only an affixed comparative ever suppletive. The affix says the comparative, so the stem
      is glossed by its meaning alone, good-CMPR
     */
    private static IReadOnlyList<Word> Compared(Speech speech, IReadOnlyList<Word> words, Root root, Adjective adjective, Exponent? marker)
    {
        var marked = WithMarker(words, root, marker);
        var lexeme = speech.Language.WordCoiner.Adjective(adjective.Meaning);
        if (marker?.Value is not Bound || lexeme.Irregularity.StemIn(StemSlot.Comparative) is not { } stored)
        {
            return marked;
        }
        var at = marked.ToList().FindIndex(w => w.Realizes(root));
        var word = marked[at];
        var stem = word.Stem;
        Word compared = word with { Morphemes = [.. word.Morphemes.Take(stem.Start.Value), .. stored.Stem.Morphemes, .. word.Morphemes.Skip(stem.End.Value)], Lexeme = word.Lexeme ?? lexeme };
        return [.. marked.Take(at), compared, .. marked.Skip(at + 1)];
    }

    /*
      a standard of comparison beside what's compared, marked as the language marks one: in its
      role's case or adposition, in the plain case a subject takes with the particle on its side, or
      as the object of 'exceed'. A clause as the standard is balanced after a particle, as English
      'than it should be' and Russian čem have it, and deranked in the standard's role or as the
      object of 'exceed', as Turkish bekle-diğ-im-den 'expect-NMLZ-1SG-ABL' is 'than I expected'. A
      comparison said in two clauses has its standard in a clause of its own, which InTwoClauses
      says
     */
    private static IReadOnlyList<Word> StandardWords(Speech speech, Standard standard) => standard switch
    {
        Argument phrase => speech.Language.Comparison switch
        {
            Comparison.Locational locational => Marked(speech, phrase, locational.Role),
            Comparison.Particle particle => Than(particle, Inflect(speech, phrase, Role.IntransitiveSubject)),
            Comparison.Exceed exceed => Exceeding(speech, exceed, Inflect(speech, phrase, Role.DirectObject)),
            Comparison.Conjoined => throw new ArgumentException("A conjoined comparison's standard is said in a clause of its own.", nameof(standard)),
        },
        Propositional clause => speech.Language.Comparison switch
        {
            Comparison.Particle particle => Than(particle, Words(speech.Within, (Clause)new Declarative(clause)).Words),
            Comparison.Locational => DerankedWords(speech, clause),
            Comparison.Exceed exceed => Exceeding(speech, exceed, DerankedWords(speech, clause)),
            Comparison.Conjoined => throw new ArgumentException("A conjoined comparison's standard is said in a clause of its own.", nameof(standard)),
        },
    };

    //a clause as a standard is deranked where the language deranks it, which InTwoClauses checks first
    private static IReadOnlyList<Word> DerankedWords(Speech speech, Propositional clause) =>
        (DerankedStandard(speech, clause) ?? throw new ArgumentException("A standard that can't be deranked is said in a clause of its own.", nameof(clause))).Words;

    //a clause as a standard, deranked in the standard's role or as the object of 'exceed', or null
    //where it can't be, as a copular clause or one with a modal can't be yet
    private static ClauseWords? DerankedStandard(Speech speech, Propositional clause) => speech.Language.Comparison switch
    {
        Comparison.Locational locational => AsDeranked(speech, (Clause)new Declarative(clause), dropSubject: false, markedAs: locational.Role),
        Comparison.Exceed => AsDeranked(speech, (Clause)new Declarative(clause), dropSubject: false, markedAs: Role.DirectObject),
        Comparison.Particle or Comparison.Conjoined => null,
    };

    /*
      whether a comparison with this standard is said in two clauses: in a language that compares
      that way, or with a clause as the standard that the language would derank and can't, which
      every language can say in two clauses instead, as in 'it is warm, it should not be warm'
     */
    private static bool InTwoClauses(Speech speech, Standard standard) => speech.Language.Comparison switch
    {
        Comparison.Conjoined => true,
        Comparison.Particle => false,
        Comparison.Locational or Comparison.Exceed => standard.Value is Propositional clause && DerankedStandard(speech, clause) is null,
    };

    //the clause of a comparison said in two clauses that denies the property of its standard: a noun
    //phrase's, said of it, or a clause's own, with its degree said plainly
    private static Sentence Denial(Adjective plain, Standard standard) => standard switch
    {
        Argument phrase => (Clause)new Declarative(new Proposition(new Negated(new Event(new Being(plain, new Plain()), phrase, [], [])), Tense.Present)),
        Propositional clause => (Clause)new Declarative(clause.Rebuilt(p => p with { StateOfAffairs = new Negated(p.StateOfAffairs.Rebuilt(Ungapped)) })),
    };

    //an event with its degree gap said plainly, as a clause denying it says it
    private static Event Ungapped(Event @event) => @event with
    {
        Predicate = @event.Predicate.Value is Being { Attribute.Value: Adjective { Grade.Value: DegreeGap } gapped } being
            ? being with { Attribute = gapped with { Grade = null } }
            : @event.Predicate,
        Adverbs = [.. @event.Adverbs.Select(a => a.Value is Manner { Adjective: { Grade.Value: DegreeGap } gapped } ? new Manner(gapped with { Grade = null }) : a)],
    };

    //the standard an adjective's compared with, if it has one
    private static IEnumerable<Standard> Standards(Adjective adjective) => adjective.Grade is { Value: Comparative { Standard: { } standard } } ? [standard] : [];

    private static IReadOnlyList<Word> Than(Comparison.Particle particle, IReadOnlyList<Word> standard) =>
        particle.BeforeStandard ? [new Word([particle.Than.Root]), .. standard] : [.. standard, new Word([particle.Than.Root])];

    //words with a standard's words on the side of them the language puts standards
    private static IReadOnlyList<Word> WithStandards(Speech speech, IReadOnlyList<Word> words, IEnumerable<Standard> standards)
    {
        var said = standards.SelectMany(s => StandardWords(speech, s)).ToList();
        return said.Count == 0 ? words : StandardBeforeAdjective(speech) ? [.. said, .. words] : [.. words, .. said];
    }
}
