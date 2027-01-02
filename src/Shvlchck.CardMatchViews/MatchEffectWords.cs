// 270102_code
// 270102_documentation
using Shvlchck.CardMatches;

namespace Shvlchck.CardMatchViews;

/// <summary>Writes what the words of effects say. Each text is made once.</summary>
internal sealed class MatchEffectWords(MatchEffects effects)
{
    private readonly Dictionary<(MatchEffectWord Word, int Amount, int Health), string> numbers = [];

    /// <summary>Gives the text, or null for the keyword of something that has none. The effect then says what is in its file.</summary>
    public string? Write(MatchEffectWord word, in MatchEvent happened)
    {
        if (word == MatchEffectWord.Keyword)
        {
            // A card can also get a keyword, and then the keyword did nothing yet.
            return (MatchEffects.FindKeyword(happened) ?? happened.Keyword) is CardKeyword keyword ? effects.FindName(keyword) : null;
        }

        (MatchEffectWord, int, int) key = (word, happened.Amount, word == MatchEffectWord.Numbers ? happened.HealthAmount : 0);

        if (!numbers.TryGetValue(key, out string? text))
        {
            text = WriteNumber(word, happened.Amount, happened.HealthAmount);
            numbers.Add(key, text);
        }

        return text;
    }

    private static string WriteNumber(MatchEffectWord word, int amount, int health)
    {
        return word switch
        {
            MatchEffectWord.Loss => FormattableString.Invariant($"-{Math.Abs(amount)}"),
            MatchEffectWord.Gain => FormattableString.Invariant($"+{Math.Abs(amount)}"),
            MatchEffectWord.Numbers => FormattableString.Invariant($"{amount:+0;-0;+0}/{health:+0;-0;+0}"),
            _ => FormattableString.Invariant($"{amount}"),
        };
    }
}
