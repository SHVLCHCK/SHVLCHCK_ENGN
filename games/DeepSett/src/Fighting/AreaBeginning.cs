using System.Numerics;
using Shvlchck.Games.DeepSett.Walking;

namespace Shvlchck.Games.DeepSett.Fighting;

/// <summary>How the hero begins in an area.</summary>
/// <param name="Feet">Where her feet are, in tiles. There must be room for her.</param>
/// <param name="Facing">The side to which she looks.</param>
internal sealed record AreaBeginning(Vector2 Feet, Facing Facing)
{
    /// <summary>Gets how many hits she can still take, or null for all.</summary>
    public int? HitsLeft { get; init; }

    /// <summary>Gets the tiles of the enemies that she beat before, and that are no longer there.</summary>
    public IReadOnlySet<(int Column, int Row)> BeatenHomes { get; init; } = new HashSet<(int Column, int Row)>();

    /// <summary>Gives the beginning at the start of an area, with all hits and all enemies.</summary>
    public static AreaBeginning AtStartOf(Area area)
    {
        return new AreaBeginning(area.Start, Facing.Down);
    }
}
