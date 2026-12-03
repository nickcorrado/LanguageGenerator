namespace LanguageGenerator;

/*
  the discourse level, above the sentence: what a line says, and who it's said to. The hearer is
  the utterance's, as Hengeveld and Mackenzie make the addressee a participant of the discourse act
  rather than part of what it says, so a sentence and a fragment are said to someone alike, and
  nothing inside a sentence can be
 */
/// <summary>What a line of text says: a message, to its hearer, or a call to someone with nothing else.</summary>
public union Utterance(Message, Call);

/// <summary>
/// Something said, as in 'the wolves are coming' or 'an old iron key', and who it's said to: someone
/// in particular, called by name or not, as in 'Marta, the wolves are coming', or no one in
/// particular, as a sign is.
/// </summary>
public record Message(Content Content, Hearer Hearer)
{
    /// <summary>Who it calls, if it calls anyone, as 'Marta' is in 'Marta, the wolves are coming'.</summary>
    public NounPhrase? Addressee => Hearer.Value is Particular { Addressee: { } addressee } ? addressee : null;
}

/// <summary>Someone called with nothing else said, as in 'stranger!', and how they stand to whoever calls.</summary>
//the addressee is a noun phrase, never a pronoun, and bare, since a vocative takes no article in
//nearly every language
public record Call(NounPhrase Addressee, Standing Standing);

/// <summary>What a message says: a sentence, or a fragment, which has no clause.</summary>
public union Content(Sentence, Fragment);

/*
  who a message is said to. Every speech act has a hearer, as Brown and Levinson make how speaker
  and hearer stand to each other part of every one, whether or not what's said shows it: the polite
  'you' does, and so would an honorific on the verb. No one in particular is a hearer of its own,
  not a missing one, as Korean says books and notices in a plain style, -n-da, that's neither
  polite nor intimate
 */
/// <summary>Who a message is said to: someone in particular, or no one in particular.</summary>
public union Hearer(Particular, General);

/// <summary>
/// Someone in particular, as the stranger is to the old woman, and how they stand to the speaker,
/// with who they're called, if they are, as 'Marta' is in 'Marta, the wolves are coming'.
/// </summary>
public record Particular(Standing Standing, NounPhrase? Addressee);

/// <summary>No one in particular, as a sign, a notice or a heading is said to whoever reads it.</summary>
public record General;

/// <summary>
/// How a hearer stands to the speaker: above them, their equal or below them, and close to them or
/// distant, Brown and Levinson's power and social distance.
/// </summary>
public record Standing(Power Power, SocialDistance SocialDistance);

/*
  how the speaker regards someone a line speaks of, as Korean honors a grandmother spoken of with
  -si- on her verb: a standing, judged as a hearer's is, or none. None is a meaning of its own, not a
  standing missing: a thing has none, and neither do people nobody in particular is meant by, as
  'nobody' and 'few travelers' are
 */
/// <summary>How the speaker regards someone spoken of: how they stand to the speaker, or no way in particular.</summary>
public union Regard(Standing, Unregarded);

/// <summary>Something, or people, the speaker regards no way in particular, as a gate, 'nobody' or 'few travelers' are.</summary>
public record Unregarded;

/// <summary>The hearer's power against the speaker's.</summary>
public enum Power
{
    //as an elder, a lord or a master is to most
    Above,
    Equal,
    //as a child or a servant is to most
    Below,
}

/// <summary>How close the hearer is to the speaker.</summary>
public enum SocialDistance
{
    //as family and friends are
    Close,
    //as strangers are
    Distant,
}
