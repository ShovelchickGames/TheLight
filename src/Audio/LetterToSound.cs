// 261205_code
// 261205_documentation

namespace TheLight.Audio;

/// <summary>The speech sounds (phonemes) the formant synthesizer can make, in a simplified English set.</summary>
internal enum Phoneme
{
    /// <summary>The vowel in "father".</summary>
    AA,
    /// <summary>The vowel in "cat".</summary>
    AE,
    /// <summary>The vowel in "cut".</summary>
    AH,
    /// <summary>The vowel in "bed".</summary>
    EH,
    /// <summary>The vowel in "bit".</summary>
    IH,
    /// <summary>The vowel in "feet".</summary>
    IY,
    /// <summary>The vowel in "boat".</summary>
    OW,
    /// <summary>The vowel in "book".</summary>
    UH,
    /// <summary>The vowel in "boot".</summary>
    UW,
    /// <summary>The vowel in "bird".</summary>
    ER,
    /// <summary>The m of "man".</summary>
    M,
    /// <summary>The n of "net".</summary>
    N,
    /// <summary>The ng of "sing".</summary>
    NG,
    /// <summary>The l of "lamp".</summary>
    L,
    /// <summary>The r of "red".</summary>
    R,
    /// <summary>The w of "wet".</summary>
    W,
    /// <summary>The y of "yes".</summary>
    Y,
    /// <summary>The v of "van".</summary>
    V,
    /// <summary>The z of "zoo".</summary>
    Z,
    /// <summary>The s of "vision".</summary>
    ZH,
    /// <summary>The th of "the".</summary>
    DH,
    /// <summary>The f of "fan".</summary>
    F,
    /// <summary>The s of "sun".</summary>
    S,
    /// <summary>The sh of "ship".</summary>
    SH,
    /// <summary>The th of "thin".</summary>
    TH,
    /// <summary>The h of "hat".</summary>
    H,
    /// <summary>The p of "pen".</summary>
    P,
    /// <summary>The b of "bat".</summary>
    B,
    /// <summary>The t of "top".</summary>
    T,
    /// <summary>The d of "dog".</summary>
    D,
    /// <summary>The k of "kit".</summary>
    K,
    /// <summary>The g of "go".</summary>
    G,
}

/// <summary>What a <see cref="SpeechUnit"/> is.</summary>
internal enum UnitKind : byte
{
    /// <summary>A speech sound.</summary>
    Sound,

    /// <summary>The silence between words.</summary>
    WordGap,

    /// <summary>The silence at a stop, comma or other mark that ends a phrase.</summary>
    SentenceGap,
}

/// <summary>One step of speech: a speech sound or a pause.</summary>
/// <param name="Kind">Whether it sounds or is a pause.</param>
/// <param name="Phoneme">The speech sound, when <paramref name="Kind"/> is <see cref="UnitKind.Sound"/>.</param>
/// <param name="Word">Which word of the text it belongs to, counting from 0.</param>
/// <param name="Question">True for the sounds of the word just before a question mark, which rise.</param>
/// <param name="WordProgress">How far through its word the sound is, from 0 to 1, which the rise follows.</param>
internal record struct SpeechUnit(UnitKind Kind, Phoneme Phoneme, int Word, bool Question = false, float WordProgress = 0);

/// <summary>
/// Turns written English into speech sounds with a small set of spelling rules: the common letter pairs (sh, ch, th,
/// ph, ck, ng, ee, oo, ai, ou, oi and others), a silent final e that lengthens the vowel before it, a few of the
/// commonest words that spelling gets wrong, and nothing else. It is a simple retro synthesizer's rules, not a
/// dictionary, so odd words come out odd; that is part of the sound. Digits and other marks make no sound.
/// </summary>
internal static class LetterToSound
{
    /// <summary>The most units that a text of a given length can make, so a caller can reserve room.</summary>
    /// <param name="length">The text's length in characters.</param>
    /// <returns>The most units <see cref="Translate"/> can write.</returns>
    public static int MostUnits(int length) => 2 * length + 2;

    /// <summary>Turns a text into speech sounds and pauses.</summary>
    /// <param name="text">The words.</param>
    /// <param name="units">Where the units go; it must hold at least <see cref="MostUnits"/> of them.</param>
    /// <returns>How many units were written.</returns>
    public static int Translate(ReadOnlySpan<char> text, Span<SpeechUnit> units)
    {
        int count = 0;
        int word = 0;
        int i = 0;
        while (i < text.Length)
        {
            if (char.IsLetter(text[i]))
            {
                int end = i;
                while (end < text.Length && (char.IsLetter(text[end]) || text[end] == '\''))
                    end++;
                int first = count;
                count = TranslateWord(text[i..end], word, units, count);
                // A word just before a question mark rises towards its end.
                bool question = end < text.Length && text[end] == '?';
                for (int unit = first; unit < count; unit++)
                {
                    units[unit] = units[unit] with
                    {
                        Question = question,
                        WordProgress = count - first > 1 ? (float)(unit - first) / (count - first - 1) : 1,
                    };
                }

                word++;
                i = end;
                continue;
            }

            if (char.IsWhiteSpace(text[i]))
                units[count++] = new SpeechUnit(UnitKind.WordGap, Phoneme.AH, word);
            else if (text[i] is '.' or ',' or ';' or ':' or '!' or '?')
                units[count++] = new SpeechUnit(UnitKind.SentenceGap, Phoneme.AH, word);
            i++;
        }

        return count;
    }

    /// <summary>The words that spelling rules get badly wrong, with their sounds.</summary>
    /// <param name="word">The word, in any case.</param>
    /// <returns>The sounds, or null if the word follows the rules.</returns>
    private static Phoneme[]? Special(ReadOnlySpan<char> word)
    {
        foreach ((string spelling, Phoneme[] sounds) in Specials)
        {
            if (word.Equals(spelling, StringComparison.OrdinalIgnoreCase))
                return sounds;
        }

        return null;
    }

    private static readonly (string Spelling, Phoneme[] Sounds)[] Specials =
    [
        ("the", [Phoneme.DH, Phoneme.AH]),
        ("a", [Phoneme.AH]),
        ("i", [Phoneme.AA, Phoneme.IY]),
        ("you", [Phoneme.Y, Phoneme.UW]),
        ("of", [Phoneme.AH, Phoneme.V]),
        ("to", [Phoneme.T, Phoneme.UW]),
        ("do", [Phoneme.D, Phoneme.UW]),
        ("who", [Phoneme.H, Phoneme.UW]),
        ("are", [Phoneme.AA, Phoneme.R]),
        ("he", [Phoneme.H, Phoneme.IY]),
        ("she", [Phoneme.SH, Phoneme.IY]),
        ("we", [Phoneme.W, Phoneme.IY]),
        ("me", [Phoneme.M, Phoneme.IY]),
        ("be", [Phoneme.B, Phoneme.IY]),
        ("no", [Phoneme.N, Phoneme.OW]),
        ("go", [Phoneme.G, Phoneme.OW]),
        ("so", [Phoneme.S, Phoneme.OW]),
        ("is", [Phoneme.IH, Phoneme.Z]),
        ("was", [Phoneme.W, Phoneme.AH, Phoneme.Z]),
        ("this", [Phoneme.DH, Phoneme.IH, Phoneme.S]),
        ("that", [Phoneme.DH, Phoneme.AE, Phoneme.T]),
        ("they", [Phoneme.DH, Phoneme.EH, Phoneme.IY]),
        ("them", [Phoneme.DH, Phoneme.EH, Phoneme.M]),
        ("then", [Phoneme.DH, Phoneme.EH, Phoneme.N]),
        ("there", [Phoneme.DH, Phoneme.EH, Phoneme.R]),
        ("one", [Phoneme.W, Phoneme.AH, Phoneme.N]),
        ("two", [Phoneme.T, Phoneme.UW]),
    ];

    /// <summary>Adds the sounds of one word.</summary>
    /// <param name="word">The word's letters and apostrophes.</param>
    /// <param name="index">Which word of the text it is.</param>
    /// <param name="units">Where the units go.</param>
    /// <param name="count">How many units have been written.</param>
    /// <returns>The new number of units.</returns>
    private static int TranslateWord(ReadOnlySpan<char> word, int index, Span<SpeechUnit> units, int count)
    {
        if (Special(word) is { } fixedSounds)
        {
            foreach (Phoneme sound in fixedSounds)
                units[count++] = new SpeechUnit(UnitKind.Sound, sound, index);
            return count;
        }

        for (int i = 0; i < word.Length; i++)
        {
            char c = At(word, i), next = At(word, i + 1), after = At(word, i + 2), before = At(word, i - 1);
            switch (c)
            {
                case 'a':
                    if (next is 'i' or 'y') { Put(units, ref count, index, Phoneme.EH, Phoneme.IY); i++; }
                    else if (next is 'u' or 'w') { Put(units, ref count, index, Phoneme.AA); i++; }
                    else if (next == 'r') Put(units, ref count, index, Phoneme.AA);
                    else if (Magic(word, i)) Put(units, ref count, index, Phoneme.EH, Phoneme.IY);
                    else Put(units, ref count, index, i == word.Length - 1 && i > 0 ? Phoneme.AH : Phoneme.AE);
                    break;
                case 'e':
                    if (next is 'e' or 'a') { Put(units, ref count, index, Phoneme.IY); i++; }
                    else if (next == 'r') Put(units, ref count, index, Phoneme.ER);
                    else if (i == word.Length - 1 && i > 1 && !IsVowel(before)) break;
                    else if (Magic(word, i)) Put(units, ref count, index, Phoneme.IY);
                    else Put(units, ref count, index, Phoneme.EH);
                    break;
                case 'i':
                    if (next == 'g' && after == 'h') { Put(units, ref count, index, Phoneme.AA, Phoneme.IY); i += 2; }
                    else if (next == 'e') { Put(units, ref count, index, Phoneme.AA, Phoneme.IY); i++; }
                    else if (next == 'r') Put(units, ref count, index, Phoneme.ER);
                    else if (Magic(word, i)) Put(units, ref count, index, Phoneme.AA, Phoneme.IY);
                    else Put(units, ref count, index, Phoneme.IH);
                    break;
                case 'o':
                    if (next == 'o') { Put(units, ref count, index, Phoneme.UW); i++; }
                    else if (next == 'u' || (next == 'w' && i + 2 >= word.Length)) { Put(units, ref count, index, Phoneme.AA, Phoneme.UW); i++; }
                    else if (next is 'i' or 'y') { Put(units, ref count, index, Phoneme.OW, Phoneme.IY); i++; }
                    else if (next is 'a' or 'w') { Put(units, ref count, index, Phoneme.OW); i++; }
                    else if (next == 'r' || Magic(word, i) || (i == word.Length - 1 && i > 0)) Put(units, ref count, index, Phoneme.OW);
                    else Put(units, ref count, index, Phoneme.AA);
                    break;
                case 'u':
                    if (next == 'r') Put(units, ref count, index, Phoneme.ER);
                    else if (Magic(word, i)) Put(units, ref count, index, Phoneme.Y, Phoneme.UW);
                    else Put(units, ref count, index, Phoneme.AH);
                    break;
                case 'y':
                    if (i == 0) Put(units, ref count, index, Phoneme.Y);
                    else if (i == word.Length - 1) Put(units, ref count, index, word.Length <= 2 ? Phoneme.AA : Phoneme.IY);
                    else Put(units, ref count, index, Phoneme.IH);
                    break;
                case 'c':
                    if (next == 'h') { Put(units, ref count, index, Phoneme.T, Phoneme.SH); i++; }
                    else if (next == 'k') { Put(units, ref count, index, Phoneme.K); i++; }
                    else Put(units, ref count, index, next is 'e' or 'i' or 'y' ? Phoneme.S : Phoneme.K);
                    break;
                case 'g':
                    if (next == 'h') i++;
                    else if (next is 'e' or 'i' or 'y') Put(units, ref count, index, Phoneme.D, Phoneme.ZH);
                    else Put(units, ref count, index, Phoneme.G);
                    break;
                case 'j':
                    Put(units, ref count, index, Phoneme.D, Phoneme.ZH);
                    break;
                case 'k':
                    if (!(i == 0 && next == 'n'))
                        Put(units, ref count, index, Phoneme.K);
                    break;
                case 'n':
                    if (next == 'g' && !IsVowel(after)) { Put(units, ref count, index, Phoneme.NG); i++; }
                    else Put(units, ref count, index, Phoneme.N);
                    break;
                case 'p':
                    if (next == 'h') { Put(units, ref count, index, Phoneme.F); i++; }
                    else Put(units, ref count, index, Phoneme.P);
                    break;
                case 'q':
                    Put(units, ref count, index, Phoneme.K, Phoneme.W);
                    if (next == 'u')
                        i++;
                    break;
                case 's':
                    if (next == 'h') { Put(units, ref count, index, Phoneme.SH); i++; }
                    else if (IsVowel(before) && (IsVowel(next) || next == '\0')) Put(units, ref count, index, Phoneme.Z);
                    else Put(units, ref count, index, Phoneme.S);
                    break;
                case 't':
                    if (next == 'h') { Put(units, ref count, index, Phoneme.TH); i++; }
                    else Put(units, ref count, index, Phoneme.T);
                    break;
                case 'w':
                    if (next == 'r' && i == 0)
                        break;
                    if (next == 'h')
                        i++;
                    Put(units, ref count, index, Phoneme.W);
                    break;
                case 'x':
                    Put(units, ref count, index, Phoneme.K, Phoneme.S);
                    break;
                default:
                    // A doubled consonant is one sound; a letter with no sound here is silent.
                    if (next != c && Single(c) is { } sound)
                        Put(units, ref count, index, sound);
                    break;
            }
        }

        return count;
    }

    /// <summary>Writes a speech sound, and a second one if given.</summary>
    /// <param name="units">Where the units go.</param>
    /// <param name="count">How many units have been written; raised by what is written.</param>
    /// <param name="word">Which word of the text the sounds belong to.</param>
    /// <param name="sound">The sound.</param>
    /// <param name="second">A second sound that follows, if there is one.</param>
    private static void Put(Span<SpeechUnit> units, ref int count, int word, Phoneme sound, Phoneme? second = null)
    {
        units[count++] = new SpeechUnit(UnitKind.Sound, sound, word);
        if (second is { } also)
            units[count++] = new SpeechUnit(UnitKind.Sound, also, word);
    }

    /// <summary>The lower-case letter at a place in a word.</summary>
    /// <param name="word">The word.</param>
    /// <param name="position">The place.</param>
    /// <returns>The letter, or the null character if the place is outside the word or holds an apostrophe.</returns>
    private static char At(ReadOnlySpan<char> word, int position) => position >= 0 && position < word.Length && char.IsLetter(word[position])
        ? char.ToLowerInvariant(word[position]) : ' ';

    /// <summary>True for a, e, i, o and u.</summary>
    /// <param name="letter">The lower-case letter.</param>
    /// <returns>Whether it is a vowel.</returns>
    private static bool IsVowel(char letter) => letter is 'a' or 'e' or 'i' or 'o' or 'u';

    /// <summary>
    /// True for a vowel, one consonant, then a last e: the e is silent and the vowel says its name ("make", "bite").
    /// </summary>
    /// <param name="word">The word.</param>
    /// <param name="position">The vowel's place.</param>
    /// <returns>Whether the pattern holds.</returns>
    private static bool Magic(ReadOnlySpan<char> word, int position) => At(word, position + 2) == 'e' && position + 3 == word.Length
        && At(word, position + 1) != ' ' && !IsVowel(At(word, position + 1));

    /// <summary>The sound of a consonant letter that has only one.</summary>
    /// <param name="letter">The lower-case letter.</param>
    /// <returns>Its sound, or null for a character that is none of b, d, f, h, l, m, r, v and z.</returns>
    private static Phoneme? Single(char letter) => letter switch
    {
        'b' => Phoneme.B,
        'd' => Phoneme.D,
        'f' => Phoneme.F,
        'h' => Phoneme.H,
        'l' => Phoneme.L,
        'm' => Phoneme.M,
        'r' => Phoneme.R,
        'v' => Phoneme.V,
        'z' => Phoneme.Z,
        _ => null,
    };
}
