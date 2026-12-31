// 261230_code
// 261230_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Battles;

/// <summary>One of the two sides of a battle, for data files.</summary>
[JsonConverter(typeof(DataEnumConverter<BattleSide>))]
public enum BattleSide
{
    /// <summary>The side that has the first turn, and that the aim of the battle is about.</summary>
    Heroes,

    /// <summary>The other side.</summary>
    Enemies,
}

/// <summary>How hard a battle is, for data files.</summary>
[JsonConverter(typeof(DataEnumConverter<BattleLevel>))]
public enum BattleLevel
{
    /// <summary>For the first try.</summary>
    Easy,

    /// <summary>For most people.</summary>
    Normal,

    /// <summary>For those who want to think.</summary>
    Hard,
}

/// <summary>Small questions about sides.</summary>
internal static class BattleSides
{
    public static BattleSide GetOther(this BattleSide side)
    {
        return side == BattleSide.Heroes ? BattleSide.Enemies : BattleSide.Heroes;
    }
}
