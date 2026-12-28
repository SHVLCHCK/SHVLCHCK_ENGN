// 261227_code
// 261227_documentation
using System.Diagnostics.CodeAnalysis;

namespace Shvlchck.Voices.Speaking;

/// <summary>A sound of a word whose pronunciation somebody wrote down.</summary>
internal readonly record struct PronouncedSound(SpeechSound Sound, Stress Stress);

/// <summary>The words whose sounds somebody wrote down, because the spelling rules get them wrong.</summary>
internal sealed class Pronunciations
{
    /// <summary>The editor allows no more, and a line reserves its room for them.</summary>
    private const int MostSoundsPerLetter = 2;

    private readonly Dictionary<string, PronouncedSound[]> soundsByWord = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, PronouncedSound[]>.AlternateLookup<ReadOnlySpan<char>> lookup;

    public Pronunciations()
    {
        lookup = soundsByWord.GetAlternateLookup<ReadOnlySpan<char>>();
    }

    /// <summary>Returns why a word cannot be used, or null. The sounds must have the right form.</summary>
    public static string? FindMistake(string word, string sounds)
    {
        if (!SpeechTranslator.IsOneWord(word))
        {
            return "is no single word, so it would never be found. Use only letters and the straight apostrophe ', and begin with a "
                + "letter.";
        }

        int count = SplitSounds(sounds).Length;
        int mostSounds = word.Length * MostSoundsPerLetter;
        return count > mostSounds
            ? $"has {count} sounds, but a word with {word.Length} letters can have at most {mostSounds}. Leave some out."
            : null;
    }

    /// <summary>Adds words, or replaces those that are there already. They must be free of mistakes.</summary>
    public void Add(IReadOnlyDictionary<string, string> words)
    {
        foreach ((string word, string sounds) in words)
        {
            soundsByWord[word] = [.. SplitSounds(sounds).Select(ReadSound)];
        }
    }

    public bool TryFind(ReadOnlySpan<char> word, [NotNullWhen(true)] out PronouncedSound[]? sounds)
    {
        return lookup.TryGetValue(word, out sounds);
    }

    private static string[] SplitSounds(string sounds)
    {
        return sounds.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }

    private static PronouncedSound ReadSound(string text)
    {
        char last = text[^1];
        string name = char.IsAsciiDigit(last) ? text[..^1] : text;
        Stress stress = last switch
        {
            '0' => Stress.Weak,
            '1' => Stress.Strong,
            _ => Stress.Normal,
        };
        return new PronouncedSound(Enum.Parse<SpeechSound>(name, ignoreCase: true), stress);
    }
}
