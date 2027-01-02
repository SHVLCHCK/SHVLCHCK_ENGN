// 270102_code
// 270102_documentation
using Shvlchck.CardMatches;
using Shvlchck.Core;
using Shvlchck.Effects;

namespace Shvlchck.CardMatchViews;

/// <summary>The effects of a match with cards, ready to be played. Load them once, and give them to the <see cref="MatchShow"/> of each match.</summary>
public sealed class MatchEffects
{
    private readonly Dictionary<(string Name, string Group), Effect> effects = [];
    private readonly Dictionary<MatchEventKind, MatchBeat> events = [];
    private readonly Dictionary<CardKeyword, MatchBeat> keywords = [];
    private readonly Dictionary<CardKeyword, string> keywordNames = [];

    private MatchEffects(MatchEffectsReader read, CardRulesFile rules, ArtStyle? style)
    {
        File = read.File;
        Dictionary<EffectFile, Effect> ready = new(ReferenceEqualityComparer.Instance);

        foreach (((string Name, string Group) key, EffectFile file) in read.Effects)
        {
            if (!ready.TryGetValue(file, out Effect? effect))
            {
                effect = new Effect(file, style ?? ArtStyle.Get(file.Style));
                ready.Add(file, effect);
            }

            effects.Add(key, effect);
        }

        foreach (MatchEventKind kind in Enum.GetValues<MatchEventKind>())
        {
            if (File.Events.TryGetValue(MatchEffectsReader.WriteName(kind), out MatchBeat? beat))
            {
                events.Add(kind, beat);
            }
        }

        foreach ((string name, CardKeyword keyword) in rules.Keywords ?? new Dictionary<string, CardKeyword>())
        {
            keywordNames[keyword] = char.ToUpperInvariant(name[0]) + name[1..];

            if (File.Keywords?.TryGetValue(name, out MatchBeat? beat) == true)
            {
                keywords[keyword] = beat;
            }
        }

        ShardSpent = File.Events.GetValueOrDefault(MatchEffectsReader.ShardSpent);
        ShardReady = File.Events.GetValueOrDefault(MatchEffectsReader.ShardReady);
    }

    /// <summary>Gets what the file says.</summary>
    public MatchEffectsFile File { get; }

    internal MatchBeat? ShardSpent { get; }

    internal MatchBeat? ShardReady { get; }

    /// <summary>Every effect once, such as to prepare them.</summary>
    internal IEnumerable<Effect> All => effects.Values.Distinct();

    /// <summary>Reads the file, and every effect that it names for every group of cards.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="rules">The rules of the cards, which have the kinds and the keywords.</param>
    /// <param name="fileName">The file, such as <c>match-effects.json</c>.</param>
    /// <param name="style">The style in which all effects are drawn, or null for the one of each effect.</param>
    /// <returns>The effects.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when a file is missing or has mistakes, such as the name of an effect that does not exist. The message lists all of them with their
    /// lines and columns.
    /// </exception>
    public static MatchEffects Load(GameData data, CardRulesFile rules, string fileName, ArtStyle? style = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(rules);
        return new MatchEffects(MatchEffectsReader.Read(data, rules, fileName, style?.Name), rules, style);
    }

    /// <summary>Gives an effect as it is for a group.</summary>
    internal Effect Find(string name, string? group)
    {
        return group is not null && effects.TryGetValue((name, group), out Effect? effect) ? effect : effects[(name, File.UsualGroup)];
    }

    /// <summary>Gives what is shown for an event itself.</summary>
    internal MatchBeat? FindBeat(in MatchEvent happened)
    {
        return happened.Kind == MatchEventKind.KeywordWorked ? null : events.GetValueOrDefault(happened.Kind);
    }

    /// <summary>Gives what is shown because a keyword did something. Two keywords have an event of their own.</summary>
    internal MatchBeat? FindKeywordBeat(in MatchEvent happened)
    {
        return FindKeyword(happened) is CardKeyword keyword ? keywords.GetValueOrDefault(keyword) : null;
    }

    internal static CardKeyword? FindKeyword(in MatchEvent happened)
    {
        return happened.Kind switch
        {
            MatchEventKind.DamageStopped => CardKeyword.Shielded,
            MatchEventKind.Survived => CardKeyword.SurvivesOnce,
            MatchEventKind.KeywordWorked => happened.Keyword,
            _ => null,
        };
    }

    internal string FindName(CardKeyword keyword)
    {
        return keywordNames.GetValueOrDefault(keyword, "");
    }
}
