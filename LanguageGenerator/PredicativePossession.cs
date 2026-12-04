namespace LanguageGenerator;

/// <summary>
/// How a language says that someone has something, as in 'I have a book', which Stassen sorts into
/// five types, as WALS 117A counts them.
/// </summary>
public enum PredicativePossession
{
    /// <summary>
    /// As a place, with the owner marked as a location is: 'at me is a book', as Russian u menja
    /// kniga and Finnish minulla on kirja say it.
    /// </summary>
    At,
    /// <summary>
    /// As a place too, with the owner marked as a recipient is: 'to me is a book', as Latin mihi est
    /// liber and Hungarian nekem van könyvem say it.
    /// </summary>
    To,
    /// <summary>
    /// With what's had as the owner's: 'my book is', as Turkish kitab-ım var says it.
    /// </summary>
    Genitive,
    /// <summary>
    /// With the owner as the topic, said first and unmarked: 'as for me, a book is'.
    /// </summary>
    Topic,
    /// <summary>
    /// With what's had as the owner's companion: 'I am with a book', as Swahili ni-na kitabu says it.
    /// </summary>
    With,
    /// <summary>
    /// With a verb for owning, which takes what's had as its object, as English have, Spanish
    /// tener and Mandarin yǒu do.
    /// </summary>
    Have,
}
