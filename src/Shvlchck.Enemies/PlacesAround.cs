// 261230_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Enemies;

/// <summary>Places around somebody for others who appear there, so that they do not all stand on top of each other.</summary>
internal static class PlacesAround
{
    /// <summary>How much farther away each place is than the one before, in tiles.</summary>
    private const float TilesFarther = 0.08f;

    /// <summary>How far apart two places on the same side are in a view from the side, in tiles.</summary>
    private const float TilesApart = 0.6f;

    /// <summary>About 137.5 degrees. With this turn, as with the seeds of a sunflower, no place is behind another one.</summary>
    private static readonly Vector2 Turn = new(-0.7373689f, 0.6754903f);

    /// <summary>Gives one place after the other, from the inside to the outside.</summary>
    /// <param name="index">Which one, counted from 0.</param>
    /// <param name="tiles">How far away the first one is.</param>
    /// <param name="isFromTheSide">Whether they are only to the left and to the right.</param>
    /// <returns>How far it is from the middle.</returns>
    public static Vector2 Get(int index, float tiles, bool isFromTheSide)
    {
        if (isFromTheSide)
        {
            float distance = tiles + (index / 2 * TilesApart);
            return new Vector2(index % 2 == 0 ? distance : -distance, 0f);
        }

        Vector2 direction = new(1f, 0f);

        for (int turn = 0; turn < index; turn++)
        {
            direction = new Vector2((direction.X * Turn.X) - (direction.Y * Turn.Y), (direction.X * Turn.Y) + (direction.Y * Turn.X));
        }

        return direction * (tiles + (index * TilesFarther));
    }
}
