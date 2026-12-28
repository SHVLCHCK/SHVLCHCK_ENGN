// 261227_code
// 261227_documentation
namespace Shvlchck.Voices.Speaking;

/// <summary>Lists the words of a text that a voice can only guess.</summary>
internal static class GuessedWords
{
    public static IReadOnlyList<string> Find(string text, Pronunciations pronunciations)
    {
        List<string> words = [];
        int place = 0;

        while (place < text.Length)
        {
            int end = FindEnd(text, place);

            if (end == place)
            {
                place++;
                continue;
            }

            string word = text[place..end];
            bool isGuessed = char.IsDigit(word[0]) || SpeechTranslator.IsGuessed(word, pronunciations);

            if (isGuessed && !words.Contains(word, StringComparer.OrdinalIgnoreCase))
            {
                words.Add(word);
            }

            place = end;
        }

        return words;
    }

    /// <summary>Finds the end of the word or number that begins at a place. It is the place itself when there is none.</summary>
    private static int FindEnd(string text, int start)
    {
        if (char.IsLetter(text[start]))
        {
            return SpeechTranslator.FindWordEnd(text, start);
        }

        int end = start;

        while (end < text.Length && char.IsDigit(text[end]))
        {
            end++;
        }

        return end;
    }
}
