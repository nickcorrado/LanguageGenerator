namespace LanguageGenerator;

/// <summary>
/// How a language marks an experiencer that isn't its clause's subject: as it marks a recipient, as
/// Spanish me gusta 'to me pleases' and German mir ist kalt do; a place, as Irish tá eagla orm 'fear
/// is on me' does; a possessor, as Bengali amar bhalo lage 'my good feels' does; or an object, as
/// Latin me pudet 'me shames' and Icelandic mig langar 'me longs' do.
/// </summary>
public enum ExperiencerMarking
{
    Recipient,
    Location,
    Possessor,
    Object,
}

/// <summary>
/// How many of its verbs of feeling a language says with the experiencer marked as other than a
/// subject, as Bossong sorts languages: none, as English, whose 'I like it' is a subject and an
/// object; some, as Spanish, which says gustar so and amar not; or many, as Icelandic and the Celtic
/// languages.
/// </summary>
public enum Inversion
{
    None,
    Some,
    Many,
}

/// <summary>
/// What a language does with who feels or perceives something: how it marks them where they aren't
/// the subject, and which verbs it says so, drawn for each meaning from <see cref="Seed"/>, so a verb
/// doesn't depend on which others were asked about first, as a root doesn't.
/// </summary>
public record Experiencers(ExperiencerMarking Marking, Inversion Inversion, int Seed)
{
    /// <summary>The role whose marker an experiencer takes.</summary>
    public Role Like => Marking switch
    {
        ExperiencerMarking.Recipient => Role.Recipient,
        ExperiencerMarking.Location => Role.Location,
        ExperiencerMarking.Possessor => Role.Possessor,
        ExperiencerMarking.Object => Role.DirectObject,
        _ => throw new ArgumentOutOfRangeException(nameof(Marking), Marking, null),
    };

    /*
      whether a verb is said with its experiencer marked and what's felt as the subject. Haspelmath
      finds 'like' so most often among European languages and 'see' and 'know' least, so each kind
      has its own chance, all guesses, since WALS doesn't count them. One draw serves every level, so
      a verb a language with some inverts is inverted by one with many too
     */
    public bool Inverts(string verb, VerbClass? meaning)
    {
        if (meaning is not { Experience: { } experience } || Inversion == Inversion.None)
        {
            return false;
        }
        var chance = (Inversion, experience) switch
        {
            (Inversion.Some, Experience.Emotion) => 0.5,
            (Inversion.Some, Experience.Desire) => 0.35,
            (Inversion.Some, Experience.Cognition) => 0.15,
            (Inversion.Some, Experience.Perception) => 0.1,
            (Inversion.Many, Experience.Emotion) => 0.9,
            (Inversion.Many, Experience.Desire) => 0.75,
            (Inversion.Many, Experience.Cognition) => 0.45,
            (Inversion.Many, Experience.Perception) => 0.3,
            _ => throw new ArgumentOutOfRangeException(nameof(meaning), (Inversion, experience), null),
        };
        return Sampling.For(Seed, verb).NextDouble() < chance;
    }
}
