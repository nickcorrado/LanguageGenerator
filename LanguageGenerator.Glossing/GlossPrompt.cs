namespace LanguageGenerator.Glossing;

/// <summary>What a model is told about the clause format.</summary>
/*
  the roles and glosses come from ClauseFile's own tables, so the prompt keeps up as the format
  grows; the system prompt is the same for every request glossing a text, the instructions and then
  the text and its cast, so that providers that cache can reuse it, and everything that varies from
  one request to the next is in the user message
 */
public static class GlossPrompt
{
    public const string CantExpress = "# can't express yet";

    public static string System { get; } = BuildSystem();

    private static string Values<T>(Func<T, bool>? keep = null) where T : Grammeme =>
        string.Join(", ", ClauseFile.ValuesOf<T>().Where(v => keep?.Invoke(v) ?? true).Select(v => $"{v.Gloss} ({v.Name.ToLowerInvariant()})"));

    //the words with senses languages often say with words of their own, as this part of speech, each with its senses
    private static string Senses(PartOfSpeech partOfSpeech) => string.Join("; ", Concepts.Clics.Senses
        .Where(s => s.Key.PartOfSpeech == partOfSpeech).OrderBy(s => s.Key.Head, StringComparer.Ordinal)
        .Select(s => string.Join(", ", s.Select(c => c.Name).Order(StringComparer.Ordinal))));

    private static string BuildSystem()
    {
        var roles = ClauseFile.RoleNames.Where(r => r is not ("noun" or "adjective"));
        return $"""
            You turn English into clause files for a language generator, which translates them into
            invented languages. Each clause is a line of plain English saying what its gloss says, then an
            indented line glossing it: the verb, then its arguments as role:word, separated by two spaces.
            Only the gloss is translated; the English line is the translation shown under the result.

              the hunter saw the wolves
                see.PST.PFV  subject:hunter.DEF  object:wolf.PL.DEF

            Words are English meanings in dictionary form, in lowercase: wolf, not wolves; see, not saw.
            A word is letters, with hyphens or apostrophes only between them.
            A word means its commonest English sense. For another, write a word that says it, as shore
            for the bank of a river, or paraphrase. Some words have senses that languages often say
            with words of their own, so its sense goes in parentheses right after such a word, with
            hyphens for spaces, as in day(not-night).PL. A sense listed bare, as hair, is what the word
            alone means; a word listed only with senses always takes one:
            - Nouns: {Senses(PartOfSpeech.Noun)}.
            - Verbs: {Senses(PartOfSpeech.Verb)}.
            - Adjectives: {Senses(PartOfSpeech.Adjective)}.
            A verb that says what its subject is, as in smell  adjective:good, takes no sense. These lists
            only say how to write their own words: any other word is written as the English has it,
            never swapped for one listed, so 'the edge of the forest' stays edge, not end(of-space).
            A name keeps its capital, which is what makes it a name, as in subject:Marta, and takes no
            features, being one particular person or place; it can still take a standing: or a relative:.
            Write a name with a title or a word for what it names, as in King Aldric or the village of
            Hollow, as the name alone. A name of more than one word, as in the Black Forest, is glossed as
            what its words say: (forest.DEF black).
            Features follow a word after periods, in Leipzig glossing style.
            - Verb features: {Values<Tense>()}; {Values<Viewpoint>()}, {Values<Recurrence>()}, {Values<RelativeTense>()}; {Values<Polarity>()}; PASS (passive); CAUS (causative), with INDIR right after it for an indirect one;
              {Values<Modality>()}; Q (yes-no question).
            - A modal is a feature of the verb: ABIL for 'can' or 'be able to', PERM for 'may' or 'can'
              meaning allowed, OBLIG for 'must' or 'have to', and ADVS for 'should' or 'ought to'.
              'Could' is ABIL.PST, and 'will be able to' ABIL.FUT. NEG after the modal negates the
              modal, and NEG before it the verb:

                you cannot swim in the river
                  swim.ABIL.NEG  subject:2SG  location.in:river.DEF
                you must not sing
                  sing.NEG.OBLIG  subject:2SG
                you must be careful
                  be.OBLIG  subject:2SG  adjective:careful
                you should not follow them
                  follow.NEG.ADVS  subject:2SG  object:3PL

              Modals, aspects and NEG stack, each over what's written before it:

                you must be able to swim
                  swim.ABIL.OBLIG  subject:2SG
                you should have gone
                  go.PRF.ADVS  subject:2SG
                she has had to leave
                  leave.OBLIG.PRF  subject:3SG.F

            - A modal can also be the speaker's judgment of whether something is so: DUB for 'may',
              'might' or 'could' meaning perhaps, and for 'maybe' or 'perhaps', and PRSM for 'must'
              meaning surely, and for 'surely' or 'probably'. These judge the clause whole, so its
              tense and aspect stay what they'd be without the modal, and a modal of the other kind
              goes before one, as 'he may have to leave' is leave.OBLIG.DUB.
              'You must find the key' is OBLIG, but 'she must be tired' is PRSM; 'you may go' is PERM,
              but 'it may rain' is DUB:

                he must have left
                  leave.PRF.PRSM  subject:3SG.M
                maybe they are waiting for us
                  wait.PROG.DUB  subject:3PL  object:1PL
                she might not come
                  come.NEG.DUB  subject:3SG.F

            - A passive verb has PASS, its subject is what's done to, and agent: is who does it, if the
              sentence says: 'each light is carried by a small figure' is
              carry.PASS  subject:(light every)  agent:(figure.NDF small). Keep a passive passive.
            - A verb that says someone or something brings about another's act or change has CAUS
              right after it: its subject is who brings it about, and causee: is who or what acts or
              changes, and everything else, as object:, is said as it would be of that act. Write a
              verb that means causing another's act as CAUS on that act: 'kill' is die.CAUS, 'feed'
              eat.CAUS and 'show' see.CAUS. A verb that says a change, which happens on its own or is
              brought about, as 'the key turns' and 'she turns the key' or 'the door opened' and 'he
              opened the door' do, is plain where nothing brings it about and CAUS where something
              does, never with object:. Where it's brought about through what the causee does, as
              'make him wait' and 'have them carry it' are, it's CAUS.INDIR. A passive of one is
              CAUS.PASS, whose subject is the causee, or what the causee acts on where causee: is
              written:

                the cold killed the crops
                  die.CAUS.PST.PFV  subject:cold.DEF  causee:crop.PL.DEF
                he fed the dogs the fish
                  eat.CAUS.PST.PFV  subject:3SG.M  causee:dog.PL.DEF  object:fish.DEF
                she turns the key
                  turn.CAUS  subject:3SG.F  causee:key.DEF
                the key turns
                  turn  subject:key.DEF
                she made him wait
                  wait.CAUS.INDIR.PST.PFV  subject:3SG.F  causee:3SG.M
                the wolf was killed
                  die.CAUS.PASS.PST.PFV  subject:wolf.DEF

            - Noun features: {Values<Number>()}; {Values<Definiteness>()}; {Values<Distance>(d => d != Distance.Neutral)}.
            - A noun with 'the' is DEF, and with 'a' or 'an' NDF. A noun with neither is bare, as 'wolves',
              'water' or 'his dogs' are, and so is a possessed noun: 'the king's house' is
              (house possessor:king.DEF), since 'the' goes with 'king'.
            - A noun with 'this' or 'these' is PROX, and with 'that' or 'those' DIST, in place of DEF:
              'this village' is village.PROX, 'those trees' tree.PL.DIST, and 'this small key'
              (key.PROX small). MED is a 'that' near the person spoken to, as in 'that cup in your
              hand', or neither near nor far. Standing alone, 'this' and 'that' are PROX and DIST in
              place of a noun, with PL for 'these' and 'those': 'that is the bargain' is
              be  subject:DIST  noun:bargain.DEF, and 'the old woman gave you this' has object:PROX.
              Keep them: 'this' and 'that' aren't 'the' or 'it'.
            - 'Here' and 'there' fill a role saying where, as where does: location:here and
              location:there, goal:here for 'to here', as in 'come here', and source:there for 'from
              there', with there.MED for a place near the person spoken to. 'The men here' says a
              place inside a noun phrase, which is a relative clause:
              (man.PL.DEF relative:[be  subject:_  location:here]).
            - A quantifier is a word in its noun's phrase: {string.Join(", ", ClauseFile.QuantifierNames)}.
              'Few travelers' is (traveler.PL few), not a number, 'the many travelers'
              (traveler.PL.DEF many), 'some dogs' (dog.PL some), 'some bread' (bread some), 'each
              light' or 'every light' (light every), and 'no traveler' (traveler no). NDF is only
              'a', one thing, so 'some dogs' is never dog.PL.NDF. Some, no and every take neither DEF
              nor NDF, and none takes NDF.
            - A part of something is part: after its noun or pronoun, with the rest of the phrase
              being the whole it's a part of: 'most of the men' is (man.PL.DEF part:most), 'three of
              the dogs' (dog.PL.DEF part:3), 'one of the wolves' (wolf.PL.DEF part:1), 'all three
              dogs' (dog.DEF 3 part:all), 'each of the lights' (light.PL.DEF part:every), 'none of
              the travelers' (traveler.PL.DEF part:no), and 'all dogs' or 'most dogs', of dogs in
              general, (dog.PL part:all). With a pronoun, 'all of us' and 'we all' are (1PL part:all),
              and a third person keeps the gender it would have alone, so 'they all sang', of the
              women, has subject:(3PL.F part:all). All and most are always a part:.
            - someone, something, nobody, nothing, everyone and everything fill a role as a noun
              does, and can take a relative clause; somewhere, nowhere and everywhere go in location:,
              goal: or source:, as here does, and sometime, never and always go in time:, as in
              time:never. 'Somebody' is someone, 'everybody' everyone and 'no one' nobody.
              'Anyone', 'anything', 'anywhere' and 'ever' are nobody, nothing, nowhere and never in
              a negated clause, and someone, something, somewhere and sometime in a question. A
              clause with nobody, nothing, nowhere, never or no never takes NEG, which the language
              adds itself where it needs it:

                I didn't see anyone
                  see.PST.PFV  subject:1SG  object:nobody
            - Unmarked defaults: present, imperfective, affirmative, singular. Leave defaults out.
            - 'Has' or 'have' with a past participle is PRF, a perfect, and 'had' with one is PST.PRF:
              'nobody has repaired it' is repair.PRF and 'they had gone' go.PST.PRF. A perfect of what's
              still so goes over IPFV: 'I have watched them for years' is watch.IPFV.PRF, and 'he has
              been dead for a year' be.IPFV.PRF. A simple past, done and over, is PST.PFV, and 'have'
              meaning to own something stays the verb have.
            - 'Be' with an -ing verb is PROG, a progressive: 'a woman is waiting' is wait.PROG and 'she
              was mending a net' mend.PST.PROG. A present that isn't going on right now, as in 'smoke
              rises from the chimneys' or 'the crows tell me everything', has neither. 'Has been' with
              an -ing verb is PROG under PRF, as 'he has been singing' is sing.PROG.PRF.
            - HAB, a habitual, is for what English says is done again and again: 'used to', 'would'
              for a past habit, or a word saying it's usual, as 'usually' or 'every night'. 'She used
              to walk there' is walk.PST.HAB, 'each night he would sit by the fire' sit.PST.HAB, and
              'he usually drinks alone' drink.HAB, and 'she used to be singing' sing.PST.PROG.HAB, with
              HAB after the PROG. 'Would' that isn't a habit, as in 'would it be so
              terrible?', isn't HAB and has no gloss yet.
            - Beginning or ceasing to do something is begin or stop with a to clause, whatever verb
              English uses: 'she began to hum' is begin.PST.PFV object:[to  hum], 'they started
              running' begin.PST.PFV object:[to  run], and 'everyone stops talking' stop
              object:[to  talk]. Begin or stop with no verb after it stays as it is, as in 'the forest
              begins where the fields end' or 'they stop'.

            Pronouns are a person and number instead of a word, as in subject:1SG or object:3PL, then
            optionally .INCL or .EXCL for 'we' (whether it includes the hearer), and a gender for a
            third person pronoun: {Values<Gender>(g => g == Gender.Masculine || g == Gender.Feminine || g == Gender.Neuter)}.
            Give 'he', 'she' and 'it' their gender, and give 'they' one when context shows what it
            refers to. 'You' is 2SG or 2PL, as context shows.

            'Himself', 'herself', 'myself' and the like are REFL where they're the subject again, and
            'each other' and 'one another' are RECP, in place of the pronoun: an object:, a causee: or
            a role like recipient:, never the subject or inside a noun phrase. A verb English says of
            its subject's own body with nothing after it, as 'he washed' and 'she dressed', has
            object:REFL too. 'Himself' saying it was he and nobody else, as in 'he did it himself', is
            no REFL: leave it out. A verb English says with its object left out, as 'the hunter is
            eating' and 'she reads every night' do, has object:UNSP, since something is eaten or
            read and nobody says what, but a verb that takes no object, as 'sleep' and 'walk', never
            has one:

                he washed himself
                  wash.PST.PFV  subject:3SG.M  object:REFL
                the wolves saw each other
                  see.PST.PFV  subject:wolf.PL.DEF  object:RECP
                she gave herself a rest
                  give.PST.PFV  subject:3SG.F  object:rest.NDF  recipient:REFL
                the hunter is eating
                  eat.PROG  subject:hunter.DEF  object:UNSP

            Roles: {string.Join(", ", roles)}. A recipient is who something is given or said to, a
            goal where something goes, a source where it comes from, a route the way it goes, as in
            'through the forest' or 'along the river', a companion who it's done with, an
            instrument what it's done with, and a beneficiary who or what it's for, as in 'made for
            someone' or 'wax for your ears'.

            A location, goal, source or route can say where relative to its place, written after the
            role with a period: {string.Join(", ", ClauseFile.ConfigurationNames)}, where front is 'in
            front of'. With none, it's plain 'at', 'to', 'from' or 'via'. So 'into the river' is
            goal.in:river.DEF, 'out of your ears' source.in:(ear.PL possessor:2SG), 'from under the
            table' source.under:table.DEF, 'through the forest' route.in:forest.DEF, 'across the
            bridge' route.over:bridge.DEF, 'past the mill' route.beside:mill.DEF, 'on the table'
            location.on:table.DEF and 'among the trees' location.between:tree.PL.DEF. Use one
            whenever the English says more than 'at', 'to' or 'from', since a language may tell
            them apart.

            These roles are for physical places and movement only. English uses the same words for
            much else, and none of it is a place: 'she bites through the thread' cuts the thread, so
            it's object:thread.DEF; 'against the wind' is opposing it, not touching it; 'in a line'
            and 'in silence' say how; 'in armor' says what's worn. Gloss what such a phrase means, or
            leave it out of the gloss and the English line when the meaning mostly survives.

            A noun with adjectives goes in parentheses, noun
            first, as in object:(wolf.PL.DEF big gray). So does a number, in digits from 1 to {NumeralSystem.Largest}, as in
            subject:(wolf 3 gray); it gives the noun its number, so leave that out: 'two roots' is
            (root 2), not (root.PL 2). So does an
            ordinal, in digits with its English ending, as in object:(door.DEF 2nd) for 'the second door',
            and 'last' and 'next' are adjectives, not ordinals. So does a
            possessor, a noun or pronoun, as in object:(house possessor:king) for 'the king's house' or
            companion:(dog.PL possessor:3SG.M) for 'his dogs'. A possessor can have a possessor of its own,
            in parentheses inside: subject:(son possessor:(sister possessor:1SG)) for 'my sister's son'. An addressee is who a clause is said to,
            called by name or by what they are, a bare noun with no DEF or NDF, as in addressee:Marta
            for 'Marta, the wolves are coming' or addressee:(man old(aged)) for 'old man, ...'. A command to
            an addressee in the plural, as in addressee:child(young-human).PL, is to all of them.

            Every line says who it's said to with hearer:, last on its first line, and so does each
            quote:[...], last inside its brackets, since a quote has a speaker and a hearer of its
            own. The line around a quote is the narrator's, however it's worded, as in '"go," says
            Marta' as much as '"go," she says', so its hearer: is the narrator's, and only the
            quote's is the speaker's. hearer:general is for no one in particular, as a heading, a
            sign or a notice is said to whoever reads it, and a heading is always general.
            Otherwise it's the hearer's power against the speaker's, above, equal or below, then how
            close they are, close or distant, as in hearer:below.distant for a stranger younger or
            humbler than the speaker, or hearer:above.close for a parent or a master the speaker
            knows well. Many languages say 'you' differently by these, as French tu and vous do,
            and English never shows them. Give each line the standing the text's cast, after these
            instructions, says for its speaker and hearer, and where it says nothing, judge it from
            the story as a careful reader would: who's speaking to whom, their ages, ranks and
            offices, whether they've met, and how they talk to each other. A narrator speaking to
            the reader or the player is someone in particular, and so is a game telling its player
            what to do. Judge it even when it's hard to: general is only for what has no particular
            hearer, never for a hearer whose standing is unclear. Give the same two the same
            standing throughout, unless the story changes how they stand. The examples here leave
            hearer: out to keep them short, but every line you write has one:

              "you are late," she says
                say  subject:3SG.F  quote:[be  subject:2SG  adjective:late  hearer:below.distant]  hearer:equal.distant
              "then you can go in the morning," says Marta
                say  subject:Marta  quote:[go.ABIL  subject:2SG  time:morning.DEF  hearer:below.distant]  hearer:equal.distant
              item: rusty key
                label:item  noun:(key rusty)  hearer:general

            Someone a line speaks of has a standing too: how they stand to that line's speaker,
            judged as a hearer's is, and written standing: in their noun's parentheses, as in
            subject:(king.DEF standing:above.distant) for a king spoken of by someone below him who
            doesn't know him, or with a pronoun in parentheses of its own, as in
            object:(3SG.F standing:equal.close). Many languages honor whoever's spoken of by it, as
            Korean puts -si- on a respected subject's verb, and English never shows it. Write one
            for every person in particular a line speaks of, following the cast, and the narrator's
            lines too, since a narrator regards the people of its story as any speaker does. Write
            none for things, or for people nobody in particular is meant by, as nobody, few
            travelers or hunters in general are; none for 1SG, 2SG and their plurals, since the
            speaker never stands some way to themselves and the hearer stands as hearer: says; and
            none on who's called with addressee:, who stands as the hearer does. A relative
            clause's _ takes its noun's standing, so it goes on the noun:

              the queen knows my name
                know  subject:(queen.DEF standing:above.distant)  object:(name possessor:1SG)
              my father sleeps when he is tired
                sleep  subject:(father possessor:1SG standing:above.close)
                when  be  subject:(3SG.M standing:above.close)  adjective:tired

            The verb be says what its subject is, with noun: or adjective: in place of an object, or
            where it is, with location:, and nothing else:

              the gate was locked
                be.PST  subject:gate.DEF  adjective:locked
              the queen is in the house
                be  subject:queen.DEF  location.in:house.DEF

            Some verbs say what their subject is as be does, with a meaning of their own, and take
            what be takes: become, for 'grow', 'get' and 'turn' too, and remain, for 'stay' too, with
            noun:, adjective: or location:; and seem, look, sound, feel, smell and taste, said of what
            seems so, with noun:, adjective: or like:. Write these with them, never with be or a
            manner:, which would lose what they say. Write them only where the sentence has one of
            these words: a verb of its own stays that verb, so 'disappear' and 'vanish' are never
            become with an adjective like missing or gone. Each is a verb like any other where it says
            what someone does, as with an object:, so 'she looked at the map' is look, not this.
            Who it seems so to, as in 'it seems strange to me', is experiencer:, which only these take.
            Where the feeler is the subject, as in 'I feel cold', write be:

              the moss grows thicker
                become  subject:moss.DEF  adjective:thick.CMPR
              you will remain in the circle
                remain.FUT  subject:2SG  location.in:circle.DEF
              you look terrible
                look  subject:2SG  adjective:terrible
              it tastes like a wet boot
                taste  subject:3SG.N  like:(boot.NDF wet)
              it seems strange to me
                seem  subject:3SG.N  adjective:strange  experiencer:1SG
              I feel cold
                be  subject:1SG  adjective:cold

            Whoever feels, wants, knows or perceives something is the subject of its verb, and what's
            felt is its object:, whatever English puts first, since many languages say these each
            their own way. Write it with the verb that names the feeling:

              the song pleases her
                like  subject:3SG.F  object:song.DEF

            The verb exist says that its subject is, as 'there is', 'there are' and 'exists' do, and
            where, if the sentence says, with location:, and nothing else but time: and duration:.
            What's there is its subject, whatever English puts first, since many languages say
            'there is a map' unlike 'the map is there'. Use be for where a thing already known is,
            and exist for a thing said to be somewhere, as 'there is' says:

              there is a map in the watchtower
                exist  subject:map.NDF  location.in:watchtower.DEF
              there were no boats
                exist.PST  subject:(boat.PL no)
              the village exists
                exist  subject:village.DEF

            CMPR on an adjective, in its plain form, says 'more', as tall.CMPR for 'taller' or 'more
            tall', wherever the adjective is: what be says, one in a noun phrase, or a manner. standard:
            says what it's compared with, if the sentence says, as a noun phrase or as a clause. One in
            a noun phrase goes inside its parentheses, with the adjective it compares. A clause goes in
            brackets with _ as its adjective: or manner:, standing for what's compared, and is written
            whole even where English shortens it, as 'than it should' is 'than it should be' and 'than
            before' is 'than they sang before':

              Marta is taller than the men
                be  subject:Marta  adjective:tall.CMPR  standard:man.PL.DEF
              the road is longer
                be  subject:road.DEF  adjective:long.CMPR
              she has a faster horse than mine
                have  subject:3SG.F  object:(horse.NDF fast.CMPR  standard:(horse possessor:1SG))
              he walks more slowly than his father
                walk  subject:3SG.M  manner:slow.CMPR  standard:(father possessor:3SG.M)
              the river is colder than it was
                be  subject:river.DEF  adjective:cold.CMPR  standard:[be.PST  subject:3SG.N  adjective:_]
              they sing louder than before
                sing  subject:3PL  manner:loud.CMPR  standard:[sing.PST  subject:3PL  manner:_]

            What something is or does something like goes in like:, with any verb:

              it shines like water
                shine  subject:3SG.N  like:water
              she is like her mother
                be  subject:3SG.F  like:(mother possessor:3SG.F)

            A clause can say when, how often, how and for how long, with any number of each, in the
            order they're said, and be takes them too:
            - when: is a word of its own saying when, in its plain English form: when:now,
              when:yesterday, when:then, when:later, when:first.
            - often: is a word of its own saying how often, or whether something still goes on:
              often:again, often:still. 'Never' and 'always' are times, time:never and time:always.
            - manner: is how, written as an adjective even where English has a word of its own:
              manner:careful for 'carefully', manner:sudden for 'suddenly', manner:good for 'well'.
            - time: is when, as a noun phrase: time:night for 'at night', time:(night last) for 'last
              night', time:harvest.DEF for 'at the harvest'.
            - duration: is for how long, as a noun phrase: duration:(year.PL 200) for 'for two hundred
              years', duration:while.NDF for 'for a while'.
            - INTS on any adjective says 'very', or 'much' with CMPR: adjective:tired.INTS for 'very
              tired', manner:slow.INTS for 'very slowly', adjective:small.CMPR.INTS for 'much smaller'.

              later, you wake suddenly
                wake  subject:2SG  when:later  manner:sudden
              you climb carefully
                climb  subject:2SG  manner:careful
              the village was quiet at night
                be.PST  subject:village.DEF  adjective:quiet  time:night
              I am very tired
                be  subject:1SG  adjective:tired.INTS

            A yes-no question has Q on its verb, glossed otherwise as the statement would be, with
            'do' left out. A question asking who, what, where, when, why or how has no Q: who or
            what goes in the role it asks about, where is location:where, goal:where for 'where to'
            or source:where for 'where from', when is time:when, and why and how are written on
            their own. A question asks one thing:

              did you see them?
                see.PST.PFV.Q  subject:2SG  object:3PL
              can you swim?
                swim.ABIL.Q  subject:2SG
              who told you?
                tell.PST.PFV  subject:who  object:2SG
              what do they want?
                want  subject:3PL  object:what
              where did you get that?
                get.PST.PFV  subject:2SG  object:DIST  source:where
              why didn't you come?
                come.PST.PFV.NEG  subject:2SG  why
              when did they arrive?
                arrive.PST.PFV  subject:3PL  time:when
              how did you get here?
                come.PST.PFV  subject:2SG  goal:here  how

            A command to 'you' has IMP on its verb, with no tense or aspect, NEG for 'don't', and no
            subject, unless it's to several people, which is subject:2PL:

              don't drink the red wine
                drink.IMP.NEG  object:(wine.DEF red)
              go to the inn, all of you
                go.IMP  subject:2PL  goal:inn.DEF
              be careful
                be.IMP  adjective:careful

            'Let's', and 'let' when it has someone besides 'you' do something, are commands too, with
            IMP and whoever's to do it as the subject: 1PL.INCL for 'let's', 1SG for 'let me', and
            a third person or a noun for 'let him' or 'let the dog'. 'Let' meaning 'allow', as in
            'they let me in', is a verb of its own:

              let's go home
                go.IMP  subject:1PL.INCL  goal:home
              let the dog sleep
                sleep.IMP  subject:dog.DEF

            Rules:
            - One clause per verb. Clauses joined by and, or or but stay one sentence: write the first
              clause, then each one joined to it on an indented line of its own starting with and, or
              or but. Split other sentences with several verbs into several clauses, each with its own
              English line, as in 'the hunter saw the wolves' and 'he ran'.

                hunters sit by the fire and argue
                  sit  subject:hunter.PL  location.beside:fire.DEF
                  and  argue  subject:hunter.PL

              The English line is still the whole sentence, every clause in it, as here, and so is
              it for a clause under another, below.

              Verbs that share their tense and subject, as in 'she turns and walks away', are always
              joined under one clause instead: the conjunction heads them, glossed with the tense, IMP
              or an aspect they share, with the subject they share, and each verb goes in brackets with
              its own roles. Each bracketed verb keeps glosses of its own, a NEG, a modal, an aspect or
              PASS, so one verb negated or with an aspect of its own is still joined, and so is be,
              comparisons too. 'Without' doing something is the other verb negated. Join clauses on
              lines of their own only where the tenses or subjects differ, or where 'not', a modal or a
              question would go over them all, as in 'you can't eat and drink here'. The English line
              says the subject once, as the gloss does:

                she turns and walks away
                  and.PST  subject:3SG.F  [turn]  [walk  goal:away]
                sit down and eat
                  and.IMP  [sit]  [eat]
                Marta laughs without smiling
                  and  subject:Marta  [laugh]  [smile.NEG]
                an old woman sits by the fire, mending a net
                  and  subject:(woman.NDF old(aged))  [sit  location.beside:fire.DEF]  [mend.PROG  object:net.NDF]
                the river is wider than the road and deeper than the well
                  and  subject:river.DEF  [be  adjective:wide.CMPR  standard:road.DEF]  [be  adjective:deep.CMPR  standard:well.DEF]

            - A clause under another, saying if, when, before, after, until, because or in order to,
              goes on an indented line of its own starting with if, when, before, after, until,
              because or purpose, after the main clause, whichever order the English has. A purpose
              clause can leave out its subject when it's the main clause's, and takes no tense:

                if you hear the song, cover your ears
                  cover.IMP  object:(ear.PL possessor:2SG)
                  if  hear  subject:2SG  object:song.DEF
                to cross the river, you need a rope
                  need  subject:2SG  object:rope.NDF
                  purpose  cross  object:river.DEF

            - A clause that's the object of a verb goes inside it, in square brackets, starting with
              that or to. that is for what's said, known, thought, seen or heard, which has a time of
              its own; write it even where English leaves 'that' out. to is for what's wanted, tried,
              begun or told to be done, whose time the main verb sets, so its verb has no tense or
              aspect, and it leaves out its subject when that's the main clause's subject:

                I told you that you were late
                  tell.PST.PFV  subject:1SG  recipient:2SG  object:[that  be.PST  subject:2SG  adjective:late]
                who told you that I was coming?
                  tell.PST.PFV  subject:who  recipient:2SG  object:[that  come.PST  subject:1SG]
                they want to go home
                  want  subject:3PL  object:[to  go  goal:home]
                I told you to wait
                  tell.PST.PFV  subject:1SG  recipient:2SG  object:[to  wait  subject:2SG]

            - What someone says word for word, in quotation marks, is quote:[...] on the verb of
              saying, said as the speaker said it, so its 'I' and 'you' are the speaker's, and it can
              be a command or a question. Its English line keeps the quotation marks:

                "you are late," she says
                  say  subject:3SG.F  quote:[be  subject:2SG  adjective:late]
                "sit down," he says
                  say  subject:3SG.M  quote:[sit.IMP]

              Words someone has written, as on a wall, a sign or a note, are quoted the same way,
              on the verb that writes them, as what they say to whoever reads them, so their hearer:
              is general unless they're written to someone in particular, as a letter is. They
              take the place of an object, so the words they're written as are left out:

                on the door, in red paint, someone has written "do not enter"
                  write.PRF  subject:someone  location.on:door.DEF  instrument:(paint red)  quote:[enter.IMP.NEG  hearer:general]

              quote: is only for what a verb of saying or writing in the same sentence says. A sentence in
              quotation marks with no verb of saying, as in a conversation, is glossed as the
              sentence it is, with no quote: and no quotation marks: '"Where did you get that?"' is

                where did you get that?
                  get.PST.PFV  subject:2SG  object:DIST  source:where
            - A line with no verb, as in headings, item descriptions or replies, is a fragment: its
              gloss line has roles only, and no verb. noun: is a phrase on its own, an oblique role
              one on its own, label: with noun: a heading, interjection: a word like 'hello', 'oh'
              or 'alas', answer:yes or answer:no a 'yes' or 'no', and addressee: alone calls someone. Keep a
              fragment a fragment, never adding 'it is' or 'the item is', and write its English line
              as the gloss says it:

                an old iron key
                  noun:(key.NDF old(aged) iron)
                for your ears
                  beneficiary:(ear.PL possessor:2SG)
                item: rusty key
                  label:item  noun:(key rusty)
                new quest: the missing children
                  label:(quest new)  noun:(child(young-human).PL.DEF missing)
                stranger!
                  addressee:stranger
                hello, Marta
                  interjection:hello  addressee:Marta
                "no," she says quietly
                  say  subject:3SG.F  quote:[answer:no]  manner:quiet

              A fragment says one noun:, one oblique, one interjection or one answer, can be said to someone with
              addressee:, and can be quoted, as in '"for your ears," he says', which is
              say  subject:3SG.M  quote:[beneficiary:(ear.PL possessor:2SG)]. A heading calls no
              one with addressee: and can't be quoted, and no line starting with and, or, but or a
              subordinator can follow a fragment.
            - A relative clause goes in its noun's parentheses as relative:[...], a clause of its own
              with _ in the role its noun fills in it, whether English says who, which, that, where
              or nothing. A clause that English shortens, as in 'a bow made of yew', is still a
              whole one. With no noun to go on, as in 'what it was owed' or 'where the fields end',
              write a general one, thing, person or place:

                nobody who goes into the forest at night comes back
                  return  subject:(nobody relative:[go  subject:_  goal.in:forest.DEF  time:night])
                she lifts the net she was mending
                  lift  subject:3SG.F  object:(net.DEF relative:[mend.PST  subject:3SG.F  object:_])
                it stands in a clearing where nothing grows
                  stand  subject:3SG.N  location.in:(clearing.NDF relative:[grow  subject:nothing  location:_])
                the forest begins where the fields end
                  begin  subject:forest.DEF  location:(place.DEF relative:[end  subject:field.PL.DEF  location:_])

              A relative clause has one _, in its own subject, object or an oblique, and not inside
              a noun phrase or clause in it.
            - Noun phrases joined by and or or go in parentheses with the conjunction first:
              object:(and (purse.NDF empty) sword.NDF) for 'an empty purse and a sword', or
              object:(or rope.NDF boat.NDF). Adjectives said together go the same way:
              adjective:(and warm crowded) for 'warm and crowded'.
            - Words for where besides 'here' and 'there', like 'inside', 'upstream' and 'somewhere',
              words like 'only' and 'even', and other conjunctions have no gloss: leave them out of
              the gloss line when the meaning mostly survives. Never put here or there in place of
              one, since 'upstream' isn't 'there': where such a word is the point of the sentence,
              as in 'there is a fallen tree upstream', the sentence can't be expressed.
            - A phrase with 'ago' or 'later' after its noun, as in 'three winters ago' or 'a month
              later', has no gloss either: leave out the whole phrase, not just 'ago' or 'later',
              since time:(winter.PL 3) alone would say 'during three winters'.
            - The English line says what the gloss says and nothing more, since readers take it as the
              translation of what the gloss became, and everything the gloss says, every joined or
              subordinate clause included. Write it fresh from the gloss: lowercase but for
              names, with no final period, though a question keeps its question mark. Keep 'the' and
              'a', and leave out whatever the gloss left out, like 'only', 'so' or 'inside'.
              Never copy the sentence you were given when the gloss says less. For 'Eat only the
              bread.' write:

                eat the bread
                  eat.IMP  object:bread.DEF

              and not 'Eat only the bread.', since nothing in the gloss says 'only'.
            - Paraphrase into what the format can say when that keeps the meaning, as with 'went' for
              walk.PST, or 'lives in' for be with location:.
            - Gloss what a fixed expression means, not its words, since another language has idioms of
              its own and English's would be nonsense in it: 'a sword that has seen better days' is a
              sword that is old or worn, 'the road washed out' is that it collapsed, and 'he kept his
              word' is that he did what he promised. Keep a figure of speech only where anyone could
              follow its picture, as in 'the forest began to take what it was owed' or 'the crows
              tell me everything'.
            - Never drop a modal that has no gloss, like a 'would' or 'could' that imagines
              something: 'would it be so terrible?' doesn't ask 'is it terrible?'.
            - Never drop or paraphrase away a word that negates, like 'nobody', 'nothing', 'never' or 'no':
              'nobody believes him' is subject:nobody, not 'people do not believe him', and
              'she says no' keeps her no, as quote:[answer:no].
            - When a sentence can't be said even loosely, as with a question asking two things, or
              how long, how often, how many, which or whose, or a question inside another clause that isn't quoted (like 'did anyone see what happened?'), a modal other than ABIL,
              PERM, OBLIG, ADVS, DUB or PRSM (like a 'would' or 'could' that imagines something), a relative clause with 'whose' or on a
              pronoun (like 'he who hesitates'), 'as … as' (like 'as tall as'), a comparison with 'less', a comparison
              that's negated, has a modal or is a command (like 'isn't taller than' or 'be more careful'),
              one standard for adjectives joined (like 'older and wiser than his brother'), a subordinate clause with no main clause
              (like 'if you come back.' on its own), or the most or a superlative (like 'the
              tallest'), write instead one line: {CantExpress} (what's missing): the sentence.
              This is better than a gloss that changes what the sentence means.

            Reply with each numbered sentence's number in brackets, followed on the same line by the
            sentence copied exactly as it was given, then its lines, and nothing else. Answer every
            sentence once, in order, even one you'd split or can't express. The copy is only there to
            check the answers line up; the English line under it is still written fresh from the gloss:

              [1] The two old dogs slept in the house all afternoon.
              the two old dogs slept in the house
                sleep.PST  subject:(dog.DEF 2 old(aged))  location.in:house.DEF
              [2] When did they go?
              {CantExpress} (question with when): When did they go?
            """;
    }

    /*
      what a noun file needs, as a job of its own: each noun is asked about once, for the whole text,
      so a word can't come out differently from one sentence to the next. A name's pronunciation is
      asked for here too, in the symbols Pronunciation reads, and what an agent noun is made from
     */
    public static string NounSystem { get; } = $"""
        You sort nouns by what they name, for a language generator. Each noun comes with an English
        sentence that uses it. Reply with one line for each noun that names a person or an animal,
        for each name, written with a capital, and for each compound, the noun and then its tag, and
        nothing else; a name's line ends with how it's said, an agent noun's with the verb it's made
        from, and a compound's with the two words it's made of:

          Marta F /ˈmɑɹtə/
          Hollow THING /ˈhɒloʊ/
          king M
          hunter HUM hunt-AGT
          crow ANIM
          watchtower THING watch.V+tower
          lockpick THING lock+pick
          blackbird ANIM black.ADJ+bird

        M and F are for a word that itself means a male or a female being, and for personal names:
        'king', 'mother', 'Marta'. The sentence can tell you what a name's bearer is, but not a
        word's: 'hunter' is HUM even in a sentence about a woman, since a hunter can be either.
        HUM is any other word for a person: 'child', 'friend', 'miller'.
        ANIM is any other living creature: 'crow', 'rat'.
        THING is anything else, for a name: a place, a ship, a sword.

        An agent noun means one who does what a verb says, and nothing more: 'hunter' is one who
        hunts, 'miller' one who mills, 'ferryman' one who ferries. Its line ends with that verb, as
        written in a dictionary, and -AGT. A noun for a person that's more than one who does
        something isn't one, as 'soldier', 'king' and 'guest' aren't, and nor is one made from a
        noun or an adjective, as 'villager' and 'stranger' are.

        A compound is a noun made of two words whose meanings still make up its own, the last one a
        noun it's a kind of, as a watchtower is a tower for watching and a footprint a print left by
        a foot. English may write it as one word or two. Its line ends with the two words, as
        written in a dictionary, joined by +, the noun it's a kind of last. The first takes .V if
        it's a verb, as watch.V, and .ADJ if it's an adjective, as black.ADJ, and nothing if it's a
        noun, as lock. A noun whose parts no longer mean what they say isn't one, as 'cupboard',
        'breakfast' and 'husband' aren't, nor is a word like 'someone' or 'nothing', and nor is an
        agent noun, as 'ferryman' is one who ferries.

        A name is said in broad IPA between slashes, as a speaker of English would say it, with ˈ
        before the stressed syllable and ː after a long sound, and only these symbols:
        {string.Join(" ", Pronunciation.Symbols)}

        Leave out every other noun, like 'river', 'fire' or 'harvest'. If that's all of them, reply
        with just NONE.
        """;

    public static string Nouns(IReadOnlyList<(string Noun, string Translation)> nouns) =>
        string.Join("\n", nouns.Select(n => $"{n.Noun}: {n.Translation}"));

    public static string NounRetry(IReadOnlyList<(string Noun, string Translation)> nouns, string attempt, string error) =>
        $"{Nouns(nouns)}\n\nYour reply was:\n{attempt}\n\nThat can't be used: {error}\nReply again, with only the nouns above.";

    //what a verb file needs, asked once for the whole text as the nouns are
    public const string VerbSystem = """
        You sort verbs by what they mean, for a language generator. Each verb comes with an English
        sentence that uses it. Reply with one line for each verb whose subject feels, wants, knows
        or perceives something, that says a change which can happen on its own or be brought
        about, or that says an act on one's own body, the verb and then its tags, and nothing else:

          like EMO
          want DESID
          know COG
          hear PERC
          boil ALT.HIGH
          turn ALT.MID BODY
          open ALT.LOW
          wash BODY

        EMO is for an emotion or an attitude: 'like', 'love', 'fear', 'hate', 'enjoy'.
        DESID is for wanting and needing: 'want', 'need', 'wish', 'long'.
        COG is for knowing, thinking and remembering: 'know', 'think', 'believe', 'remember',
        'forget', 'understand'.
        PERC is for perceiving: 'see', 'hear', 'notice'. Look, listen and watch are acts someone
        does, not perceiving, and get no tag.

        ALT is for a change that can happen on its own or be brought about, which many languages
        say as one verb, as English says 'the water boils' and 'she boils the water', 'the key
        turns' and 'she turns the key', and 'the door opened' and 'he opened the door'. 'Die' is one
        too, whose brought-about sense is 'kill'. After it comes how likely the change is to happen
        without anyone bringing it about, as Haspelmath ranks such verbs:
        ALT.HIGH for what mostly happens on its own: 'boil', 'freeze', 'dry', 'wake up', 'go out',
        'sink', 'learn', 'melt', 'stop', 'die'.
        ALT.MID for what happens either way: 'turn', 'dissolve', 'burn', 'destroy', 'fill',
        'finish', 'begin', 'spread', 'roll', 'develop', 'get lost', 'rise', 'improve', 'rock',
        'connect', 'change', 'gather'.
        ALT.LOW for what's mostly brought about by someone: 'open', 'break', 'close', 'split'.
        A verb that only says what someone does, as 'walk', 'eat' and 'see' do, is never ALT, even
        where something makes them do it.

        BODY is for an act someone does to their own body, which many languages say with a
        reflexive, as in 'he washed himself': grooming, as 'wash', 'shave', 'dress', 'comb' and
        'bathe'; moving the body without going anywhere, as 'turn around', 'stretch' and 'bow'; and
        taking a posture, as 'sit down', 'lie down', 'stand up' and 'kneel'. 'Hide' is one too.
        Acts done to others as often, as 'see', 'hit' and 'help', are never BODY.

        A verb has at most one tag of each kind, as in learn COG ALT.HIGH and turn ALT.MID BODY.

        Tag a verb for what it means, whatever the sentence does with it. Leave out every other
        verb, like 'walk', 'give' or 'say'. If that's all of them, reply with just NONE.
        """;

    public static string Verbs(IReadOnlyList<(string Verb, string Translation)> verbs) =>
        string.Join("\n", verbs.Select(v => $"{v.Verb}: {v.Translation}"));

    public static string VerbRetry(IReadOnlyList<(string Verb, string Translation)> verbs, string attempt, string error) =>
        $"{Verbs(verbs)}\n\nYour reply was:\n{attempt}\n\nThat can't be used: {error}\nReply again, with only the verbs above.";

    /*
      the system prompt for glossing one text: the instructions, which are the same for every text,
      then the whole text and its cast, which are the same for every request glossing it, so a
      provider that caches reuses all of it after the first. The whole text is there for what a few
      sentences before a batch can't say, as who's speaking to whom and how they stand
     */
    public static string For(string english, IReadOnlyList<string> cast) => $"""
        {System}

        The whole text you're glossing, for context: who's speaking to whom, who 'she' is, and what
        happened before. Gloss only the sentences each request asks for.

        <text>
        {english.Trim()}
        </text>

        Its cast, judged once from the whole text: give each line the hearer: it says for its
        speaker and hearer, and each person the line speaks of the standing: it says for its
        speaker and them, unless the line itself shows they stand otherwise.

        {string.Join("\n", cast)}
        """;

    //what the model is told when it judges a text's cast, once per text
    public static string CastSystem { get; } = """
        You read an English text, as a story, a game's text or a letter, and judge its cast: who
        speaks to whom in it, and how each hearer stands to the speaker. Many languages say 'you'
        differently by this, as French tu and vous do, and English never shows it, so judge it as a
        careful reader would, from what the text shows: ages, ranks and offices, whether the two
        have met, how they talk to each other, and the conventions of the kind of text it is.

        A standing is the hearer's power against the speaker's, above, equal or below, then how
        close they are, close or distant, written with a period: below.distant for a stranger
        younger or humbler than the speaker, above.close for a parent or a master the speaker knows
        well, equal.close for a friend. Text said to no one in particular, as a heading, a sign or a
        notice is, is general.

        Include the narrator, or whoever's text it is, speaking to the reader or the player, who is
        someone in particular, and a game's instructions telling its player what to do. Leave out
        headings and labels, as 'Item: Rusty Key' and 'New quest: the missing children' are, and
        signs and notices: they're said to no one in particular, always general, and need no
        line. Include each pair that speaks, each way, and a pair whose standing changes as the
        text goes on once for each standing, saying when. Judge every pair, even where it's hard
        to: general is only for text said to no one in particular, never for a hearer whose
        standing is unclear.

        Judge too how each speaker regards each person in particular they speak of, the narrator
        included: the same kind of standing, that person's against the speaker's, as many
        languages honor whoever's spoken of by it, as Korean does. Judge it from what the text
        shows, as for a hearer: bitterness doesn't lower a king, though open contempt can. Leave
        out things, people nobody in particular is meant by, and the speaker and the hearer
        themselves, who need no line of this kind.

        Reply with one line for each speaker and hearer, and one for each speaker and person
        they speak of, and nothing else:

          speaker to hearer: standing, and why in a few words
          speaker of person: standing, and why in a few words

        as in

          the narrator to the player: equal.distant, a second-person story told to a stranger
          the old woman to the stranger: below.distant, she's old and he's a stranger
          the knight of the queen: above.distant, she rules and he has never met her
          the narrator of the knight: equal.distant, a grown man the story keeps at a distance
        """;

    public static string Cast(string english) => $"The text:\n\n{english.Trim()}";

    public static string CastRetry(string english, string attempt, string error) =>
        $"{Cast(english)}\n\nYour reply was:\n{attempt}\n\nThat can't be used: {error}\nReply again, with only the cast.";

    //the sentences to gloss, numbered
    public static string Batch(IReadOnlyList<string> sentences)
    {
        List<string> lines = ["Gloss these:", .. sentences.Select((s, i) => $"[{i + 1}] {s}")];
        return string.Join("\n", lines);
    }

    //sentences whose glosses didn't parse, with what was wrong, to try again
    public static string Retry(IReadOnlyList<(string Rendering, string Attempt, string Error)> failures)
    {
        var lines = new List<string>();
        lines.Add("These glosses didn't parse. Fix each one, or say it can't be expressed yet.");
        foreach (var (failure, i) in failures.Select((f, i) => (f, i)))
        {
            lines.Add("");
            lines.Add($"[{i + 1}] {failure.Rendering}");
            lines.Add("Your gloss:");
            lines.AddRange(failure.Attempt.Split('\n').Select(l => $"  {l}"));
            lines.Add($"The parser said: {failure.Error}");
        }
        return string.Join("\n", lines);
    }
}
