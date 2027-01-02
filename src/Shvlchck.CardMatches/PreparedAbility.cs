// 270101_code
// 270101_documentation
namespace Shvlchck.CardMatches;

/// <summary>An ability as a match needs it. It was checked and looked up once, so that a match never looks for a name.</summary>
internal sealed record PreparedAbility
{
    /// <summary>Which one of its card it is, from 0.</summary>
    public required int Number { get; init; }

    /// <summary>When it begins, or null for one that is used or that always holds.</summary>
    public AbilityMoment? Moment { get; init; }

    public AbilityCondition? If { get; init; }

    /// <summary>What it takes to use it, or null for one that nobody uses.</summary>
    public UsedAbility? Use { get; init; }

    public bool IsLasting { get; init; }

    public required PreparedEffect[] Effects { get; init; }

    /// <summary>
    /// The first effect with a chosen target, or null. All others with one have the same target, so it is as strict as all of them together.
    /// </summary>
    public PreparedEffect? Chosen { get; init; }
}

/// <summary>What an effect does.</summary>
internal enum EffectAction
{
    Damage,
    Heal,
    Strengthen,
    GiveKeyword,
    Destroy,
    Sacrifice,
    ReturnToHand,
    Exhaust,
    Freeze,
    LeaveFight,
    TakeOver,
    Copy,
    Fight,
    MakeTokens,
    Draw,
    Discard,
    PutAwayFromDeck,
    FindInDeck,
    BringBackToHand,
    BringBackToTable,
    AddExtraShards,
    AddShardsFromDeck,
    ChangeCost,
}

/// <summary>Everything that the targets of the data files can be, with the same names. The ones to choose are the last ones.</summary>
internal enum TargetGroup
{
    ThisCard,
    You,
    OtherPlayer,
    Newcomer,
    AllAllies,
    OtherAllies,
    AllEnemies,
    AllOthers,
    AllCards,
    RandomEnemy,
    RandomOtherAlly,
    ChosenAnybody,
    ChosenEnemyOrPlayer,
    ChosenEnemy,
    ChosenAlly,
    ChosenCard,
    ChosenAttacker,
    ChosenEnemyOfKind,
}

/// <summary>An effect as a match needs it. Which of its values mean something depends on what it does.</summary>
internal sealed record PreparedEffect
{
    public required EffectAction Action { get; init; }

    public TargetGroup Target { get; init; }

    public int Amount { get; init; } = 1;

    /// <summary>How much the health changes. The attack is the <see cref="Amount"/>.</summary>
    public int Health { get; init; }

    public AbilityCount? ForEach { get; init; }

    public bool IsForThisTurn { get; init; }

    public bool HealsYou { get; init; }

    public CardKeyword Keyword { get; init; }

    public PrintedCard? Token { get; init; }

    /// <summary>For each kind of the rules whether it fits, or null when all do.</summary>
    public bool[]? Kinds { get; init; }

    public int? MostCost { get; init; }

    public bool NeedsSameGroup { get; init; }

    /// <summary>Whether a card that cannot be copied is no target.</summary>
    public bool NeedsCopyable { get; init; }

    public bool IsChosen => IsChosenTarget(Target);

    public static bool IsChosenTarget(TargetGroup target)
    {
        return target >= TargetGroup.ChosenAnybody;
    }

    /// <summary>Says whether a card has one of the kinds, and does not cost too much.</summary>
    public bool Fits(PrintedCard printed)
    {
        return (Kinds is null || Kinds[printed.KindNumber]) && !(printed.Cost > MostCost);
    }

    /// <summary>Says whether a card on the table can be a target at all, whoever chooses it.</summary>
    public bool CanReach(PrintedCard printed)
    {
        return !NeedsCopyable || printed.KindRules.CannotBeCopied != true;
    }
}
