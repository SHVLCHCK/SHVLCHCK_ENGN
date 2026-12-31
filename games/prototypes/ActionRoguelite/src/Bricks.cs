// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite.Digging;
using Shvlchck.Games.ActionRoguelite.Files;

namespace Shvlchck.Games.ActionRoguelite;

/// <summary>The bricks of one room: who leaves one, and how many she picked up.</summary>
/// <param name="settings">How often bricks lie around.</param>
/// <param name="enemies">Where they are dropped, because they fly to her as hearts do.</param>
/// <param name="random">Decides whether there is one.</param>
internal sealed class Bricks(BrickSettings settings, EnemyGroup enemies, RandomNumbers random)
{
    private int dugCount;

    /// <summary>How often bricks lie around. It changes with what she wears.</summary>
    public BrickSettings Settings { get; set; } = settings;

    /// <summary>How many she picked up in this room.</summary>
    public int Count { get; private set; }

    /// <summary>Counts one that she picked up.</summary>
    public void PickUp()
    {
        Count++;
    }

    /// <summary>Lets an enemy leave one by chance.</summary>
    public void LeaveFrom(Fighter enemy)
    {
        DropByChance(Settings.EnemyChances.GetValueOrDefault(enemy.Name ?? ""), enemy.Feet);
    }

    /// <summary>Lets the soft walls that broke in this step leave some.</summary>
    public void LeaveFrom(SoftWalls walls)
    {
        foreach (SoftWallHit hit in walls.Hits)
        {
            if (hit.IsBroken)
            {
                DropByChance(Settings.WallChance, new Vector2(walls.Tiles[hit.Tile].Column + 0.5f, walls.Tiles[hit.Tile].Row + 0.5f));
            }
        }
    }

    /// <summary>Lets a new hole give one by chance, but only a few in each room.</summary>
    public void LeaveFrom(DugHole hole)
    {
        if (dugCount < Settings.MostFromDigging && DropByChance(Settings.DigChance, hole.Place))
        {
            dugCount++;
        }
    }

    private bool DropByChance(float chance, Vector2 place)
    {
        bool isThere = random.NextBool(chance);

        if (isThere)
        {
            _ = enemies.Drop(RoomVisit.Brick, place);
        }

        return isThere;
    }
}
