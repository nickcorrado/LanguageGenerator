namespace LanguageGenerator;

//what a noun's parentheses say of it besides what part of it is meant, as ClauseRoles is what a
//clause says besides its verb. The standard goes with whichever adjective is a comparative
internal record NounModifiers(int? Count, int? Ordinal, Quantifier? Quantifier, Argument? Possessor, Standard? Standard, Propositional? Relative, Regard Regard, IReadOnlyList<Adjective> Adjectives);
