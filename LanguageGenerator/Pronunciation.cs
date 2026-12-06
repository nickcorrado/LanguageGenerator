namespace LanguageGenerator;

/// <summary>
/// How a word from outside the language is said where it comes from, in broad IPA between slashes,
/// as /ˈmɑɹtə/ is Marta: its sounds, and which of its vowels is stressed, if the IPA marks one. A
/// language says it with its nearest sounds, as Phonology.BorrowedRoot does.
/// </summary>
/*
  it's read into the sounds this generator knows, with the vowels of English father, hot, cup and
  bird besides, which no language here has but a borrowed word can, so that each language finds
  its own nearest vowel for them rather than one picked here for all. English diphthongs are
  written as English IPA writes them, aɪ for the ai of eye, and two vowels written side by side
  are two vowels. A long vowel with no long counterpart here, as in British ɔː, is read short, and a long
  consonant is read as two
 */
public sealed record Pronunciation
{
    /// <summary>The IPA as written, slashes and all.</summary>
    public string Written { get; }
    public ValueList<Phoneme> Sounds { get; }
    /// <summary>Which of the vowels is stressed, counting from 0, or null if the IPA marks none.</summary>
    public int? Stressed { get; }

    private Pronunciation(string written, ValueList<Phoneme> sounds, int? stressed) => (Written, Sounds, Stressed) = (written, sounds, stressed);

    public override string ToString() => Written;

    private const char Stress = 'ˈ', Length = 'ː', Syllabic = '̩';

    //every single sound by its symbol, but the diphthongs and long vowels, which are written as English
    //IPA writes them and with a length mark
    private static readonly Dictionary<string, IReadOnlyList<Phoneme>> Sounded = new List<Phoneme>(
        [.. Vowel.All, .. Vowel.AllophonesOnly, .. Vowel.SourceOnly, .. Consonant.All, .. Consonant.AllophonesOnly])
        .Where(p => p is not Vowel { Heavy: true })
        .ToDictionary(p => p.IpaSymbol, p => (IReadOnlyList<Phoneme>)[p]);

    //how else IPA writes them: English's diphthongs, the affricates as two letters, the g of most
    //fonts, dark l and the voiceless w, and the vowels with r-coloring, as a vowel and an ɹ
    private static readonly Dictionary<string, IReadOnlyList<Phoneme>> Aliases = new()
    {
        ["aɪ"] = [Vowel.ai], ["aʊ"] = [Vowel.au], ["eɪ"] = [Vowel.ei], ["oʊ"] = [Vowel.ou], ["əʊ"] = [Vowel.ou], ["ɔɪ"] = [Vowel.oi],
        ["tʃ"] = [Consonant.ʧ], ["dʒ"] = [Consonant.ʤ], ["ɡ"] = [Consonant.g], ["ɫ"] = [Consonant.l], ["ʍ"] = [Consonant.w],
        ["ɚ"] = [Vowel.ə, Consonant.ɹ], ["ɝ"] = [Vowel.ɜ, Consonant.ɹ],
    };

    private static readonly Dictionary<string, IReadOnlyList<Phoneme>> Symbolized = Sounded.Concat(Aliases).ToDictionary();
    private static readonly int LongestSymbol = Symbolized.Keys.Max(s => s.Length);

    /// <summary>Every symbol a pronunciation can be written with, besides ˈ for stress and ː for length.</summary>
    public static IReadOnlyList<string> Symbols { get; } = [.. Symbolized.Keys.Order(StringComparer.Ordinal)];

    //the IPA between slashes, read into sounds, with what's wrong with it naming the line it's on
    public static Pronunciation Parse(string written, int line)
    {
        if (written.Length < 3 || written[0] != '/' || written[^1] != '/')
        {
            throw new ClauseFormatException($"'{written}' should be IPA between slashes, as in /ˈmɑɹtə/.", line);
        }
        var ipa = written[1..^1].Normalize(System.Text.NormalizationForm.FormC);
        var sounds = new List<Phoneme>();
        int? stressed = null;
        var stressNext = false;
        for (int at = 0; at < ipa.Length;)
        {
            var c = ipa[at];
            if (c is Stress or '\'')
            {
                if (stressed is not null || stressNext)
                {
                    throw new ClauseFormatException($"{written} marks more than one stress: mark only the main one, with ˈ.", line);
                }
                stressNext = true;
                at++;
                continue;
            }
            //secondary stress and syllable breaks say nothing a language here keeps
            if (c is 'ˌ' or '.')
            {
                at++;
                continue;
            }
            if (c == Length)
            {
                switch (sounds.LastOrDefault())
                {
                    case null:
                        throw new ClauseFormatException($"{written} starts with ː, which goes after the sound it lengthens.", line);
                    case Vowel vowel:
                        sounds[^1] = vowel.With(@long: true) ?? vowel;
                        break;
                    case Consonant consonant:
                        sounds.Add(consonant);
                        break;
                }
                at++;
                continue;
            }
            //a syllabic consonant, as in English button, is said with a vowel before it
            if (c == Syllabic)
            {
                if (sounds.LastOrDefault() is not Consonant)
                {
                    throw new ClauseFormatException($"{written} marks something that isn't a consonant as syllabic.", line);
                }
                sounds.Insert(sounds.Count - 1, Vowel.ə);
                at++;
                continue;
            }
            var length = Enumerable.Range(1, Math.Min(LongestSymbol, ipa.Length - at)).Reverse().FirstOrDefault(n => Symbolized.ContainsKey(ipa.Substring(at, n)));
            if (length == 0)
            {
                throw new ClauseFormatException($"{written} has '{c}', which isn't a sound this reads. Write it with these: {string.Join(" ", Symbols)}.", line);
            }
            foreach (var sound in Symbolized[ipa.Substring(at, length)])
            {
                if (stressNext && sound is Vowel)
                {
                    stressed = sounds.Count(s => s is Vowel);
                    stressNext = false;
                }
                sounds.Add(sound);
            }
            at += length;
        }
        if (!sounds.Any(s => s is Vowel))
        {
            throw new ClauseFormatException($"{written} has no vowel, and every syllable here has one.", line);
        }
        if (stressNext)
        {
            throw new ClauseFormatException($"{written} ends with ˈ, which goes before the syllable it stresses.", line);
        }
        return new(written, [.. sounds], stressed);
    }
}
