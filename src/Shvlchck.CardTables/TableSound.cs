// 270102_code
// 270102_documentation
namespace Shvlchck.CardTables;

/// <summary>What the player did at a table that should be heard. The sounds of the match itself are in the file with the effects.</summary>
public enum TableSound
{
    /// <summary>The keys came to something else.</summary>
    Move,

    /// <summary>Something was pressed.</summary>
    Choose,

    /// <summary>The player went back.</summary>
    GoBack,

    /// <summary>What the player wanted is not possible now.</summary>
    Refuse,
}
