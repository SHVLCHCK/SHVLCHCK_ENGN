// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.CardMatches;

/// <summary>What a card can do in a fight without a text of its own. A game gives each one that it uses a name in its rules.</summary>
[JsonConverter(typeof(DataEnumConverter<CardKeyword>))]
public enum CardKeyword
{
    /// <summary>It can attack in the turn in which it came.</summary>
    AttacksAtOnce,

    /// <summary>Only a card that flies or blocks flying can block it.</summary>
    Flies,

    /// <summary>It can block a card that flies.</summary>
    BlocksFlying,

    /// <summary>What its blockers do not need to die hits the player behind them.</summary>
    Pierces,

    /// <summary>The damage that it deals gives its player as much life.</summary>
    HealsPlayer,

    /// <summary>The other side cannot choose it as a target.</summary>
    CannotBeChosen,

    /// <summary>Any damage that it deals to a card destroys that card.</summary>
    Deadly,

    /// <summary>Once in a turn, it is not destroyed, but has all of its health again and is exhausted.</summary>
    SurvivesOnce,

    /// <summary>It takes 1 less damage each time.</summary>
    Armored,

    /// <summary>It deals its damage in the first round of a fight and not in the second one.</summary>
    StrikesFirst,

    /// <summary>It deals its damage in both rounds of a fight.</summary>
    StrikesTwice,

    /// <summary>Nobody can block it.</summary>
    CannotBeBlocked,

    /// <summary>The first damage in each turn does nothing to it. Damage that armor stops already does not count.</summary>
    Shielded,
}
