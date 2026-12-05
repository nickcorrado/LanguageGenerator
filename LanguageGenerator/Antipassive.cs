namespace LanguageGenerator;

/// <summary>An object that's there but not said, as in 'the hunter is eating', where something is eaten and nobody says what.</summary>
public record Unspecified;

/// <summary>
/// A language's antipassive: an affix on a transitive verb whose object goes unsaid, as Chukchi
/// ine- is, glossed ANTIP. A language without one leaves the object out, as English does.
/// </summary>
//WALS 108A also counts antipassives that keep the object as an oblique, which are for what nothing models yet
public record Antipassive(Bound Affix);
