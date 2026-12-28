// 261227_code
// 261227_documentation
using static Shvlchck.Voices.Speaking.SpeechSound;

namespace Shvlchck.Voices.Speaking;

/// <summary>Guesses the sounds of an English word from its letters, with a small set of rules.</summary>
/// <remarks>Each letter makes at most two sounds.</remarks>
internal ref struct SpellingRules
{
    /// <summary>What stands before the first and after the last letter, and in the place of an apostrophe.</summary>
    private const char NoLetter = '\0';

    private readonly ReadOnlySpan<char> word;
    private readonly ReusableList<SpeechStep> steps;
    private readonly SpeechStep pattern;
    private int place;

    private SpellingRules(ReadOnlySpan<char> word, ReusableList<SpeechStep> steps, SpeechStep pattern)
    {
        this.word = word;
        this.steps = steps;
        this.pattern = pattern;
    }

    /// <summary>Adds the sounds of a word.</summary>
    /// <param name="word">Its letters and apostrophes.</param>
    /// <param name="steps">Gets the sounds.</param>
    /// <param name="pattern">What all steps of the word have in common.</param>
    public static void AddSounds(ReadOnlySpan<char> word, ReusableList<SpeechStep> steps, SpeechStep pattern)
    {
        SpellingRules rules = new(word, steps, pattern);

        while (rules.place < word.Length)
        {
            rules.ReadLetter();
            rules.place++;
        }
    }

    private void ReadLetter()
    {
        switch (GetLetter(0))
        {
            case 'a':
                ReadA();
                break;
            case 'e':
                ReadE();
                break;
            case 'i':
                ReadI();
                break;
            case 'o':
                ReadO();
                break;
            case 'u':
                ReadU();
                break;
            case 'y':
                ReadY();
                break;
            default:
                ReadConsonant();
                break;
        }
    }

    private void ReadA()
    {
        char next = GetLetter(1);

        if (next is 'i' or 'y')
        {
            AddPair(EH, IY);
            place++;
        }
        else if (next is 'u' or 'w')
        {
            Add(AA);
            place++;
        }
        else if (next == 'r')
        {
            Add(AA);
        }
        else if (IsNamed())
        {
            AddPair(EH, IY);
        }
        else
        {
            Add(IsLast() && place > 0 ? AH : AE);
        }
    }

    private void ReadE()
    {
        char next = GetLetter(1);

        if (next is 'e' or 'a')
        {
            Add(IY);
            place++;
        }
        else if (next == 'r')
        {
            Add(ER);
        }
        else if (IsLast() && place > 1 && !IsVowel(GetLetter(-1)))
        {
            // The last e of a word such as "stone" is silent.
        }
        else
        {
            Add(IsNamed() ? IY : EH);
        }
    }

    private void ReadI()
    {
        char next = GetLetter(1);

        if (next == 'g' && GetLetter(2) == 'h')
        {
            AddPair(AA, IY);
            place += 2;
        }
        else if (next == 'e')
        {
            AddPair(AA, IY);
            place++;
        }
        else if (next == 'r')
        {
            Add(ER);
        }
        else if (IsNamed())
        {
            AddPair(AA, IY);
        }
        else
        {
            Add(IH);
        }
    }

    private void ReadO()
    {
        char next = GetLetter(1);

        if (next == 'o')
        {
            Add(UW);
            place++;
        }
        else if (next == 'u' || (next == 'w' && place + 2 >= word.Length))
        {
            AddPair(AA, UW);
            place++;
        }
        else if (next is 'i' or 'y')
        {
            AddPair(OW, IY);
            place++;
        }
        else if (next is 'a' or 'w')
        {
            Add(OW);
            place++;
        }
        else
        {
            Add(next == 'r' || IsNamed() || (IsLast() && place > 0) ? OW : AA);
        }
    }

    private readonly void ReadU()
    {
        if (GetLetter(1) == 'r')
        {
            Add(ER);
        }
        else if (IsNamed())
        {
            AddPair(Y, UW);
        }
        else
        {
            Add(AH);
        }
    }

    private readonly void ReadY()
    {
        if (place == 0)
        {
            Add(Y);
        }
        else if (IsLast())
        {
            Add(word.Length <= 2 ? AA : IY);
        }
        else
        {
            Add(IH);
        }
    }

    private void ReadConsonant()
    {
        char next = GetLetter(1);

        switch (GetLetter(0))
        {
            case 'c':
                ReadC(next);
                break;
            case 'g':
                ReadG(next);
                break;
            case 'j':
                AddPair(D, ZH);
                break;
            case 'k' when place == 0 && next == 'n':
                break;
            case 'k':
                Add(K);
                break;
            case 'n':
                AddJoinedOr(next == 'g' && !IsVowel(GetLetter(2)), NG, N);
                break;
            case 'p':
                AddJoinedOr(next == 'h', F, P);
                break;
            case 'q':
                AddPair(K, W);
                place += next == 'u' ? 1 : 0;
                break;
            case 's':
                ReadS(next);
                break;
            case 't':
                AddJoinedOr(next == 'h', TH, T);
                break;
            case 'w' when place == 0 && next == 'r':
                break;
            case 'w':
                AddJoinedOr(next == 'h', W, W);
                break;
            case 'x':
                AddPair(K, S);
                break;
            default:
                ReadSimpleConsonant(next);
                break;
        }
    }

    private void ReadC(char next)
    {
        if (next == 'h')
        {
            AddPair(T, SH);
            place++;
        }
        else
        {
            AddJoinedOr(next == 'k', K, next is 'e' or 'i' or 'y' ? S : K);
        }
    }

    private void ReadG(char next)
    {
        if (next == 'h')
        {
            place++;
        }
        else if (next is 'e' or 'i' or 'y')
        {
            AddPair(D, ZH);
        }
        else
        {
            Add(G);
        }
    }

    private void ReadS(char next)
    {
        bool isSoft = IsVowel(GetLetter(-1)) && (IsVowel(next) || next == NoLetter);
        AddJoinedOr(next == 'h', SH, isSoft ? Z : S);
    }

    /// <summary>Two of the same are one sound. A letter that is not from the English alphabet is silent.</summary>
    private readonly void ReadSimpleConsonant(char next)
    {
        char letter = GetLetter(0);
        SpeechSound? sound = letter switch
        {
            'b' => B,
            'd' => D,
            'f' => F,
            'h' => H,
            'l' => L,
            'm' => M,
            'r' => R,
            'v' => V,
            'z' => Z,
            _ => null,
        };

        if (sound is SpeechSound only && next != letter)
        {
            Add(only);
        }
    }

    /// <summary>Adds the sound of two letters together and moves past the second one, or adds the sound of this letter alone.</summary>
    private void AddJoinedOr(bool isJoined, SpeechSound joined, SpeechSound alone)
    {
        Add(isJoined ? joined : alone);
        place += isJoined ? 1 : 0;
    }

    private readonly void AddPair(SpeechSound first, SpeechSound second)
    {
        Add(first);
        Add(second);
    }

    private readonly void Add(SpeechSound sound)
    {
        steps.Add(pattern with { Sound = sound });
    }

    /// <summary>Gets a letter near this one in lowercase.</summary>
    private readonly char GetLetter(int distance)
    {
        int index = place + distance;
        return index >= 0 && index < word.Length && char.IsLetter(word[index]) ? char.ToLowerInvariant(word[index]) : NoLetter;
    }

    private readonly bool IsLast()
    {
        return place == word.Length - 1;
    }

    /// <summary>
    /// Whether the vowel says its name, because one consonant and a silent e follow at the end of the word, as in "make" and "bite".
    /// </summary>
    private readonly bool IsNamed()
    {
        char next = GetLetter(1);
        return place + 3 == word.Length && GetLetter(2) == 'e' && next != NoLetter && !IsVowel(next);
    }

    private static bool IsVowel(char letter)
    {
        return letter is 'a' or 'e' or 'i' or 'o' or 'u';
    }
}
