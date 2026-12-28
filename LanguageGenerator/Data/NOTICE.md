# Where the data comes from

## frequencies.tsv

`frequencies.tsv` counts how often each of the commonest ten thousand English lemmas is used, for how long a language's roots run (see [Frequency](../../docs/word-model.md#frequency)). `tools/Frequencies.cs` makes it from two sources.

### Google Books Ngram

The counts are from the English 1-grams of the Google Books Ngram Viewer's 2020 release (20200217), tagged with their part of speech and summed from 1980 on. The data is licensed under the [Creative Commons Attribution 3.0 Unported License](https://creativecommons.org/licenses/by/3.0/).

Google Books Ngram Viewer, https://books.google.com/ngrams. Jean-Baptiste Michel et al., "Quantitative Analysis of Culture Using Millions of Digitized Books," *Science* 331 (2011). Yuri Lin et al., "Syntactic Annotations for the Google Books Ngram Corpus," *Proceedings of the ACL 2012 System Demonstrations* (2012).

### WordNet

Forms are summed into lemmas by WordNet 3.0's exception lists and index, which the table uses but doesn't include. Its license asks that this notice go with what's made from it:

```
WordNet Release 3.0

This software and database is being provided to you, the LICENSEE, by
Princeton University under the following license.  By obtaining, using
and/or copying this software and database, you agree that you have
read, understood, and will comply with these terms and conditions.:

Permission to use, copy, modify and distribute this software and
database and its documentation for any purpose and without fee or
royalty is hereby granted, provided that you agree to comply with
the following copyright notice and statements, including the disclaimer,
and that the same appear on ALL copies of the software, database and
documentation, including modifications that you make for internal
use or for distribution.

WordNet 3.0 Copyright 2006 by Princeton University.  All rights reserved.

THIS SOFTWARE AND DATABASE IS PROVIDED "AS IS" AND PRINCETON
UNIVERSITY MAKES NO REPRESENTATIONS OR WARRANTIES, EXPRESS OR
IMPLIED.  BY WAY OF EXAMPLE, BUT NOT LIMITATION, PRINCETON
UNIVERSITY MAKES NO REPRESENTATIONS OR WARRANTIES OF MERCHANT-
ABILITY OR FITNESS FOR ANY PARTICULAR PURPOSE OR THAT THE USE
OF THE LICENSED SOFTWARE, DATABASE OR DOCUMENTATION WILL NOT
INFRINGE ANY THIRD PARTY PATENTS, COPYRIGHTS, TRADEMARKS OR
OTHER RIGHTS.

The name of Princeton University or Princeton may not be used in
advertising or publicity pertaining to distribution of the software
and/or database.  Title to copyright in this software, database and
any associated documentation shall at all times remain with
Princeton University and LICENSEE agrees to preserve same.
```

## concepts.tsv and colexifications.tsv

`concepts.tsv` lists the concepts colexification knows, and `colexifications.tsv` how often each pair of them shares a word, for which meanings each language joins (see [Colexification](../../docs/word-model.md#colexification)). `tools/Colexifications.cs` makes both from two sources, each licensed under the [Creative Commons Attribution 4.0 International License](https://creativecommons.org/licenses/by/4.0/).

### CLICS⁴

The concepts and the pairs, with which languages colexify each pair, are from version 1.0 of CLICS⁴. Here each pair's rate is averaged over families, and pairs fewer than three families colexify are left out.

Annika Tjuka, Robert Forkel, Christoph Rzymski and Johann-Mattis List (2026), *CLICS⁴: An Improved Database of Cross-Linguistic Colexifications* (Dataset, Version 1.0), Passau: MCL Chair at the University of Passau, https://doi.org/10.5281/zenodo.16900179.

### Concepticon

Each concept's ID and gloss, and the ontological category its part of speech is taken from, are from version 3.4.0 of Concepticon, the version CLICS⁴ maps its concepts to.

Johann Mattis List, Annika Tjuka, Frederic Blum, Alžběta Kučerová, Carlos Barrientos Ugarte, Christoph Rzymski, Simon Greenhill and Robert Forkel (eds.) (2025), *Concepticon v3.4.0: A Resource for the Linking of Concept Lists*, Leipzig: Max Planck Institute for Evolutionary Anthropology, https://concepticon.clld.org.

## The odds and counts in the code

No table of these is bundled, but many of the odds a language is drawn with, and the counts quoted beside them in the code and the docs, come from three databases, each licensed under the [Creative Commons Attribution 4.0 International License](https://creativecommons.org/licenses/by/4.0/). The counts are adapted to the features and sounds generated here: some are merged, rounded or leave out what isn't generated.

### WALS

How many languages have each value of a grammatical or phonological feature, and of two features together. Each place that uses a count names its chapter, as WALS 81A.

Matthew S. Dryer and Martin Haspelmath (eds.) (2013), *The World Atlas of Language Structures Online*, Leipzig: Max Planck Institute for Evolutionary Anthropology, https://wals.info.

### PHOIBLE

What share of phoneme inventories have each sound.

Steven Moran and Daniel McCloy (eds.) (2019), *PHOIBLE 2.0*, Jena: Max Planck Institute for the Science of Human History, https://doi.org/10.5281/zenodo.2626687, https://phoible.org.

### NorthEuraLex

How unevenly words use their language's sounds, fitted from its word lists.

Johannes Dellert, Thora Daneyko, Alla Münch et al. (2020), "NorthEuraLex: A Wide-Coverage Lexical Database of Northern Eurasia," *Language Resources and Evaluation* 54, https://doi.org/10.1007/s10579-019-09480-6, http://www.northeuralex.org.
