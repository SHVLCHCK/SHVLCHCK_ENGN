// 261227_code
// 261227_documentation
namespace Shvlchck.Voices.Speaking;

/// <summary>Turns a text into the sounds and pauses of real words, and gives them their rhythm.</summary>
internal static class SpeechTranslator
{
    private const char Apostrophe = '\'';

    /// <summary>Replaces the steps by those of a text.</summary>
    public static void Translate(ReadOnlySpan<char> text, Pronunciations pronunciations, ReusableList<SpeechStep> steps)
    {
        steps.Clear();
        int word = 0;
        int phraseStart = 0;
        int place = 0;

        while (place < text.Length)
        {
            char character = text[place];

            if (char.IsLetter(character))
            {
                int end = FindWordEnd(text, place);
                AddWord(text, place, end, word, pronunciations, steps);
                word++;
                place = end;
                continue;
            }

            if (char.IsWhiteSpace(character))
            {
                steps.Add(CreatePause(StepKind.WordGap, word, place));
            }
            else if (IsPhraseMark(character))
            {
                ShapePhrase(steps, phraseStart, word - 1, FindEnding(character));
                steps.Add(CreatePause(StepKind.SentenceGap, word, place));
                phraseStart = steps.Count;
            }

            place++;
        }

        ShapePhrase(steps, phraseStart, word - 1, PhraseEnding.Statement);
    }

    /// <summary>Whether a character ends a phrase, and is a longer pause.</summary>
    public static bool IsPhraseMark(char character)
    {
        return character is '.' or ',' or ';' or ':' or '!' or '?';
    }

    /// <summary>Whether a text is a single word, as the translation splits a line into words.</summary>
    public static bool IsOneWord(string text)
    {
        return text.Length > 0 && char.IsLetter(text[0]) && FindWordEnd(text, 0) == text.Length;
    }

    /// <summary>Finds the place after the last letter of the word that begins somewhere.</summary>
    public static int FindWordEnd(ReadOnlySpan<char> text, int start)
    {
        int end = start;

        while (end < text.Length && (char.IsLetter(text[end]) || text[end] == Apostrophe))
        {
            end++;
        }

        return end;
    }

    /// <summary>Whether only the spelling rules say how a word sounds, so that it can be wrong.</summary>
    public static bool IsGuessed(ReadOnlySpan<char> word, Pronunciations pronunciations)
    {
        return !pronunciations.TryFind(word, out _) && !ShortWords.TryFind(word, out _);
    }

    private static SpeechStep CreatePause(StepKind kind, int word, int place)
    {
        return new SpeechStep { Kind = kind, Sound = SpeechSound.AH, Stress = Stress.Normal, Word = word, TextStart = place };
    }

    private static PhraseEnding FindEnding(char mark)
    {
        return mark switch
        {
            '?' => PhraseEnding.Question,
            ',' or ';' or ':' => PhraseEnding.Continue,
            _ => PhraseEnding.Statement,
        };
    }

    private static void AddWord(
        ReadOnlySpan<char> text, int start, int end, int word, Pronunciations pronunciations, ReusableList<SpeechStep> steps)
    {
        SpeechStep pattern = new()
        {
            Kind = StepKind.Sound,
            Stress = Stress.Normal,
            Word = word,
            TextStart = start,
            IsQuestion = end < text.Length && text[end] == '?',
        };
        int first = steps.Count;
        AddSounds(text[start..end], pronunciations, steps, pattern);
        int soundCount = steps.Count - first;

        for (int index = 0; index < soundCount; index++)
        {
            steps[first + index].WordProgress = soundCount > 1 ? (float)index / (soundCount - 1) : 1;
        }
    }

    private static void AddSounds(
        ReadOnlySpan<char> word, Pronunciations pronunciations, ReusableList<SpeechStep> steps, SpeechStep pattern)
    {
        if (pronunciations.TryFind(word, out PronouncedSound[]? pronounced))
        {
            foreach (PronouncedSound sound in pronounced)
            {
                steps.Add(pattern with { Sound = sound.Sound, Stress = sound.Stress });
            }

            return;
        }

        int first = steps.Count;

        if (ShortWords.TryFind(word, out SpeechSound[]? sounds))
        {
            foreach (SpeechSound sound in sounds!)
            {
                steps.Add(pattern with { Sound = sound });
            }
        }
        else
        {
            SpellingRules.AddSounds(word, steps, pattern);
        }

        StressSyllables(steps, first);
    }

    /// <summary>
    /// Gives a word the stress that most English words have: the first vowel is strong, and a short "uh" or "ih" in the other
    /// syllables is weak. Vowels in a row are one syllable.
    /// </summary>
    private static void StressSyllables(ReusableList<SpeechStep> steps, int first)
    {
        bool hasStrongSyllable = false;
        bool isInSyllable = false;
        Stress stress = Stress.Normal;

        for (int index = first; index < steps.Count; index++)
        {
            if (!steps[index].Sound.IsVowel())
            {
                isInSyllable = false;
                continue;
            }

            if (!isInSyllable)
            {
                bool isAlone = index + 1 >= steps.Count || !steps[index + 1].Sound.IsVowel();
                bool isShort = steps[index].Sound is SpeechSound.AH or SpeechSound.IH && isAlone;
                stress = !hasStrongSyllable ? Stress.Strong : isShort ? Stress.Weak : Stress.Normal;
                hasStrongSyllable = true;
                isInSyllable = true;
            }

            steps[index].Stress = stress;
        }
    }

    /// <summary>Tells all steps since the last mark how far through their phrase they are, and how it ends.</summary>
    private static void ShapePhrase(ReusableList<SpeechStep> steps, int start, int lastWord, PhraseEnding ending)
    {
        int count = steps.Count - start;

        for (int index = 0; index < count; index++)
        {
            ref SpeechStep step = ref steps[start + index];
            step.PhraseProgress = count > 1 ? (float)index / (count - 1) : 0;
            step.Ending = ending;
            step.IsPhraseEnd = step.Kind == StepKind.Sound && step.Word == lastWord;
        }
    }
}
