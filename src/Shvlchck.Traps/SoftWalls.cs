// 261231_code
// 261231_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Fights;
using Shvlchck.TileMaps;

namespace Shvlchck.Traps;

/// <summary>What a blow did to a soft wall.</summary>
/// <param name="Tile">The number of the tile, in the order of <see cref="SoftWalls.Tiles"/>.</param>
/// <param name="From">Where the blow came from, in tiles.</param>
/// <param name="IsBroken">Whether the way is open now.</param>
public readonly record struct SoftWallHit(int Tile, Vector2 From, bool IsBroken);

/// <summary>Solid tiles of a map that break when they are hit often enough.</summary>
/// <example>
/// <code>
/// SoftWalls walls = new(map, "soft-wall", healthOfEach: 3);
/// // At the beginning of each step:
/// walls.BeginStep();
/// // When a strike of the hero begins:
/// if (Fight.FindHitArea(hero) is HitArea area)
/// {
///     walls.Strike(area, damage: 1);
/// }
/// </code>
/// </example>
public sealed class SoftWalls
{
    /// <summary>A blow shows itself a little inside of the wall that it hits, so the edge of a wall also counts from there.</summary>
    private const float SmallWay = 0.01f;

    private readonly TileMap map;
    private readonly int[] health;
    private readonly List<SoftWallHit> hits = [];

    /// <summary>Finds the tiles.</summary>
    /// <param name="map">The map, which changes when a wall breaks.</param>
    /// <param name="mark">The mark of the tiles that can break.</param>
    /// <param name="healthOfEach">How much damage each tile takes until it breaks.</param>
    public SoftWalls(TileMap map, string mark, int healthOfEach)
    {
        this.map = map;
        Tiles = [.. map.Marks.Where(tile => tile.Name == mark)];
        health = [.. Tiles.Select(_ => healthOfEach)];
    }

    /// <summary>Gets all tiles that can break, also those that are broken already.</summary>
    public IReadOnlyList<TileMark> Tiles { get; }

    /// <summary>Gets what the blows of this step did.</summary>
    public ReadOnlySpan<SoftWallHit> Hits => CollectionsMarshal.AsSpan(hits);

    /// <summary>Gets how many tiles are broken.</summary>
    public int BrokenCount { get; private set; }

    /// <summary>Says whether the way through a tile is open.</summary>
    /// <param name="tile">The number of the tile, in the order of <see cref="Tiles"/>.</param>
    /// <returns>Whether it is broken.</returns>
    public bool IsBroken(int tile)
    {
        return health[tile] <= 0;
    }

    /// <summary>Forgets what the last blow did. Call it at the beginning of each step.</summary>
    public void BeginStep()
    {
        hits.Clear();
    }

    /// <summary>Lets a blow count for every wall in its area.</summary>
    /// <param name="area">The area of the blow, which is a circle or a slice.</param>
    /// <param name="damage">How strong it is.</param>
    /// <returns>Whether a way is open now that was closed before.</returns>
    public bool Strike(in HitArea area, int damage)
    {
        bool hasOpened = false;

        for (int tile = 0; tile < Tiles.Count; tile++)
        {
            if (IsBroken(tile) || !Reaches(area, Tiles[tile]))
            {
                continue;
            }

            health[tile] -= damage;

            if (IsBroken(tile))
            {
                map.SetShape(Tiles[tile].Column, Tiles[tile].Row, TileShape.Empty);
                hasOpened = true;
                BrokenCount++;
            }

            hits.Add(new SoftWallHit(tile, area.Place, IsBroken(tile)));
        }

        return hasOpened;
    }

    /// <summary>A blow reaches a wall when it reaches the nearest place of it, and nothing else is in between.</summary>
    private bool Reaches(in HitArea area, TileMark tile)
    {
        Vector2 corner = new(tile.Column, tile.Row);
        Vector2 nearest = Vector2.Clamp(area.Place, corner, corner + Vector2.One);
        Vector2 way = nearest - area.Place;
        float distance = way.Length();

        if (distance <= SmallWay)
        {
            return true;
        }

        bool isInDirection = Vector2.Dot(way / distance, area.Direction) >= MathF.Cos(float.DegreesToRadians(area.Degrees / 2f)) - SmallWay;
        return distance <= area.Tiles && isInDirection && map.IsLineFree(area.Place, nearest - (way / distance * SmallWay));
    }
}
