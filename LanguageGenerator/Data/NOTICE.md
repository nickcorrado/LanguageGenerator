# Where frequencies.tsv comes from

`frequencies.tsv` counts how often each of the commonest ten thousand English lemmas is used, for how long a language's roots run (see [Frequency](../../docs/word-model.md#frequency)). `tools/Frequencies.cs` makes it from two sources.

## Google Books Ngram

The counts are from the English 1-grams of the Google Books Ngram Viewer's 2020 release (20200217), tagged with their part of speech and summed from 1980 on. The data is licensed under the [Creative Commons Attribution 3.0 Unported License](https://creativecommons.org/licenses/by/3.0/).

Google Books Ngram Viewer, https://books.google.com/ngrams. Jean-Baptiste Michel et al., "Quantitative Analysis of Culture Using Millions of Digitized Books," *Science* 331 (2011). Yuri Lin et al., "Syntactic Annotations for the Google Books Ngram Corpus," *Proceedings of the ACL 2012 System Demonstrations* (2012).

## WordNet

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
