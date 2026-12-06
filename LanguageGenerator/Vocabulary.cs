namespace LanguageGenerator;

/*
  the words a language has whatever a text says: its basic words, so there are words to show, and
  the ones its grammar uses, as a relational noun or an aspect's auxiliary, in the order they were
  coined. A word coined for a text is never added, so what's here depends on nothing a text asks for
 */
public record Vocabulary(IReadOnlyList<Lexeme> Words);
