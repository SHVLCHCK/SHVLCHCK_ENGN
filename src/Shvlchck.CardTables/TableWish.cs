// 270102_code
// 270102_documentation
namespace Shvlchck.CardTables;

/// <summary>What the player wants from the game after a match, because the table cannot do it itself.</summary>
public enum TableWish
{
    /// <summary>Nothing. The match goes on.</summary>
    None,

    /// <summary>Another match. Call <see cref="CardMatchTable.Begin"/> with a new one.</summary>
    PlayAgain,

    /// <summary>Something else than a match, such as the page with the decks.</summary>
    Leave,
}
