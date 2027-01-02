// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.CardMatches;
using Shvlchck.Core;

namespace Shvlchck.CardTables;

/// <summary>What the painter needs to know about a moment of a match beside the match itself.</summary>
internal readonly record struct TableNow
{
    /// <summary>Begins with nothing at which the player points.</summary>
    public TableNow()
    {
    }

    /// <summary>What the player points at, or null.</summary>
    public TableSpot? Pointed { get; init; }

    /// <summary>The card that the mouse drags, or null.</summary>
    public int? Dragged { get; init; }

    /// <summary>The card that is shown large, or null.</summary>
    public PrintedCard? Reading { get; init; }

    /// <summary>The same card as it is in the match now, or null for a card that is not on the table.</summary>
    public MatchCard? ReadingNow { get; init; }

    /// <summary>Whether the large card is on the left side.</summary>
    public bool IsReadingLeft { get; init; }

    /// <summary>Where the mouse is on the table, or null while keys lead.</summary>
    public Vector3? Mouse { get; init; }

    /// <summary>How far the card at which the player points is tilted, from -1 to 1 to each side.</summary>
    public Vector2 Tilt { get; init; }

    /// <summary>The last things that happened, the newest last.</summary>
    public IReadOnlyList<string> Log { get; init; } = [];

    /// <summary>The time for what glows and runs. It stands still for players who do not want much to move.</summary>
    public float Seconds { get; init; }

    public string OwnName { get; init; } = "";

    public string OtherName { get; init; } = "";

    public float Blend { get; init; }

    public ScreenSize Screen { get; init; }
}
