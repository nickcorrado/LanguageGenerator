# LanguageGenerator

## Documentation

- [docs/phonology.md](docs/phonology.md) and [docs/grammar.md](docs/grammar.md) describe in full what each generation stage does. A feature PR updates the section it belongs to, adding a subsection where none fits.
- The README's "How a language is generated" keeps one short bullet per stage, linking into those docs. Change a bullet only when what it summarizes changes, like a new stage or a new kind of choice, not for each feature within a stage.
- New grammar that real text still needs goes in [docs/roadmap.md](docs/roadmap.md) until it's built, then moves into the docs above.

## Code

- A union's cases that belong to it alone are records nested inside it, named without the union's name repeated (`Reflexive.Own`, not `OwnReflexive`). Cases shared by several unions (`Bound`, `Free`) stay top-level.
- Leave a case top-level when the code mostly passes it around as a type of its own rather than matching it in switches.
- A nested case's fields can't share its name (`Comparison.Exceed` holds `Verb`, not `Exceed`).
- When a name fits both a domain type and a type in a layer built on it, such as the spec's settings or the CLI, the domain type gets it and the other layer's type is renamed, as `ExistentialVerb` is the model and `ExistentialVerbKind` the spec's value. Clarity pays off most in the domain, and the layers above are measured by how well they fit it.
