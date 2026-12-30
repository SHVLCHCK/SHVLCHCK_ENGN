// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.TurnPlanning;

namespace Shvlchck.Battles;

/// <summary>How the computer plays, for data files. Whatever is left out has its usual value.</summary>
public sealed record OpponentSettings
{
    /// <summary>Gets what is good for a side, or null for the usual numbers.</summary>
    [DataValue("What is good for a side. Leave it out for the usual numbers.")]
    public BattleWorth? Worth { get; init; }

    /// <summary>Gets how it thinks on the easy level, or null for the usual way.</summary>
    [DataValue("How it thinks on the easy level. Leave it out for the usual way.")]
    public ThinkingSettings? Easy { get; init; }

    /// <summary>Gets how it thinks on the normal level, or null for the usual way.</summary>
    [DataValue("How it thinks on the normal level. Leave it out for the usual way.")]
    public ThinkingSettings? Normal { get; init; }

    /// <summary>Gets how it thinks on the hard level, or null for the usual way.</summary>
    [DataValue("How it thinks on the hard level. Leave it out for the usual way.")]
    public ThinkingSettings? Hard { get; init; }

    internal static ThinkingSettings GetThinking(OpponentSettings? settings, BattleLevel level)
    {
        return level switch
        {
            BattleLevel.Easy => settings?.Easy ?? ThinkingSettings.UsualEasy,
            BattleLevel.Normal => settings?.Normal ?? ThinkingSettings.UsualNormal,
            _ => settings?.Hard ?? ThinkingSettings.UsualHard,
        };
    }
}

/// <summary>How far the computer looks, and how careful it is, for data files.</summary>
public sealed record ThinkingSettings
{
    /// <summary>Gets how much it compares.</summary>
    [DataValue("How much it compares. More makes it stronger, and it thinks longer.")]
    public required TurnPlannerSettings Planning { get; init; }

    /// <summary>Gets how much it cares about what the others could do to its own fighters, in percent.</summary>
    [DataValue(
        "How much it cares about what the others could do to its own fighters next, in percent. 0 runs into everything. With 100, a loss that "
            + "could come is as bad as one that is there, and then it often waits.",
        Minimum = 0,
        Maximum = 100)]
    public required int CautionPercent { get; init; }

    internal static ThinkingSettings UsualEasy { get; } = new()
    {
        Planning = new TurnPlannerSettings { PlansKept = 1, PlansAnswered = 0, AnswersKept = 1, MostSituations = 12000, AlmostEqual = 25 },
        CautionPercent = 0,
    };

    internal static ThinkingSettings UsualNormal { get; } = new()
    {
        Planning = new TurnPlannerSettings { PlansKept = 12, PlansAnswered = 8, AnswersKept = 1, MostSituations = 24000, AlmostEqual = 8 },
        CautionPercent = 10,
    };

    internal static ThinkingSettings UsualHard { get; } = new()
    {
        Planning = new TurnPlannerSettings { PlansKept = 40, PlansAnswered = 30, AnswersKept = 3, MostSituations = 60000, AlmostEqual = 0 },
        CautionPercent = 25,
    };
}

/// <summary>What is good for a side, as numbers that the computer adds up, for data files. Only how they compare with each other matters.</summary>
public sealed record BattleWorth
{
    /// <summary>Gets what a fighter who is not out is worth, whatever their health.</summary>
    [DataValue("What a fighter who is not out is worth, whatever their health.", Minimum = 0, Maximum = 10000)]
    public required int Fighter { get; init; }

    /// <summary>Gets what all the health of a fighter is worth together.</summary>
    [DataValue("What all the health of a fighter is worth together. Half of the health is worth half of it.", Minimum = 0, Maximum = 10000)]
    public required int Health { get; init; }

    /// <summary>Gets what a turn is worth in which a fighter can do something.</summary>
    [DataValue("What a turn is worth in which a fighter can do something. Conditions count as much of it as they take away.", Minimum = 0, Maximum = 10000)]
    public required int Turn { get; init; }

    /// <summary>Gets what a step toward a target is worth.</summary>
    [DataValue("What a step toward a target is worth. More of it makes a side attack.", Minimum = 0, Maximum = 10000)]
    public required int Step { get; init; }

    /// <summary>Gets what it is worth to have a friend near.</summary>
    [DataValue("What it is worth when a friend is at most two steps away.", Minimum = 0, Maximum = 10000)]
    public required int FriendNear { get; init; }

    /// <summary>Gets how much a loss of the others counts compared with an own one, in percent.</summary>
    [DataValue(
        "How much a loss of the others counts compared with one of its own, in percent. With more than 100 it likes to exchange blows.",
        Minimum = 0,
        Maximum = 1000)]
    public required int TheirsPercent { get; init; }

    /// <summary>Gets how much the fighter counts who has to be kept safe, in percent.</summary>
    [DataValue("How much the fighter counts who has to be kept safe, for both sides, in percent of the others.", Minimum = 0, Maximum = 1000)]
    public required int ProtectedPercent { get; init; }

    internal static BattleWorth Usual { get; } = new()
    {
        Fighter = 220, Health = 240, Turn = 100, Step = 15, FriendNear = 20, TheirsPercent = 125, ProtectedPercent = 200,
    };
}
