// 261230_code
// 261230_documentation
using System.Globalization;
using System.Numerics;

namespace Shvlchck.Effects;

/// <summary>One word that flies.</summary>
internal struct EffectWord
{
    public ReadyWord Part;
    public string Text;
    public Vector3 Place;
    public Vector3 PreviousPlace;
    public Vector3 Velocity;
    public float Gravity;
    public float Size;
    public float Opacity;
    public float Age;

    /// <summary>How fast its time goes by.</summary>
    public float Speed;

    /// <summary>Which place beside the others it has, so that they do not cover each other. 0 is its own place.</summary>
    public int Lane;

    /// <summary>The place in the player of the effect that said it, and the number of that effect, which has the place only for a while.</summary>
    public int Slot;
    public long EffectNumber;

    public readonly float Share => Math.Clamp(Age / Part.Seconds, 0f, 1f);
}

/// <summary>Keeps words in the order in which they came, in a fixed number of places. When all are taken, the oldest one goes.</summary>
internal sealed class WordStore
{
    /// <summary>More at once could not be read.</summary>
    public const int MostWords = 48;

    /// <summary>The texts of these numbers are kept, so that a number makes garbage only once.</summary>
    private const int MostTexts = 1000;

    private readonly EffectWord[] words = new EffectWord[MostWords];
    private readonly string?[] texts = new string?[MostTexts];
    private int count;

    /// <summary>The words, from the oldest to the newest.</summary>
    public Span<EffectWord> Words => words.AsSpan(0, count);

    public string GetText(int number)
    {
        if (number is < 0 or >= MostTexts)
        {
            return number.ToString(CultureInfo.InvariantCulture);
        }

        return texts[number] ??= number.ToString(CultureInfo.InvariantCulture);
    }

    public void Add(in EffectWord word)
    {
        if (count == words.Length)
        {
            Array.Copy(words, 1, words, 0, count - 1);
            count--;
        }

        words[count] = word;
        count++;
    }

    public void Step(float seconds)
    {
        int kept = 0;

        for (int index = 0; index < count; index++)
        {
            ref EffectWord word = ref words[index];
            float ownSeconds = seconds * word.Speed;
            word.Age += ownSeconds;
            word.PreviousPlace = word.Place;
            word.Velocity.Y -= word.Gravity * ownSeconds;
            word.Place += word.Velocity * ownSeconds;

            if (word.Age < word.Part.Seconds)
            {
                words[kept] = word;
                kept++;
            }
        }

        count = kept;
    }

    /// <summary>Removes the words of one effect, and keeps the order of the others.</summary>
    public void Remove(int slot, long effectNumber)
    {
        int kept = 0;

        for (int index = 0; index < count; index++)
        {
            if (words[index].Slot != slot || words[index].EffectNumber != effectNumber)
            {
                words[kept] = words[index];
                kept++;
            }
        }

        count = kept;
    }

    public void Clear()
    {
        count = 0;
    }
}
