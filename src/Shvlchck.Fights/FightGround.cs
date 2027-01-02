// 270101_code
// 261230_documentation
using System.Numerics;
using System.Runtime.InteropServices;

namespace Shvlchck.Fights;

/// <summary>What strikes, shots and clouds ask of the fight: who is where, and what a wall is in the way of.</summary>
internal sealed class FightGround(Func<Vector2, Vector2, bool>? isLineFree)
{
    private readonly FightGrid grid = new();
    private readonly List<Fighter> found = [];

    /// <summary>Those who have moved since the grid was filled, or null when it is right.</summary>
    private List<Fighter>? moved;

    /// <summary>Notes where everybody is now, whatever happens afterward.</summary>
    public void Fill(List<Fighter> fighters)
    {
        grid.Fill(CollectionsMarshal.AsSpan(fighters));
        moved = null;
    }

    /// <summary>Notes that everybody has moved. The grid is filled only when somebody asks, because in most steps nobody attacks.</summary>
    public void FillWhenAsked(List<Fighter> fighters)
    {
        moved = fighters;
    }

    public void Collect(Rectangle area, List<Fighter> list)
    {
        if (moved is not null)
        {
            Fill(moved);
        }

        grid.Collect(area, list);
    }

    /// <summary>Finds everybody who may be in an area. The list is used again by the next call.</summary>
    public List<Fighter> FindNear(Rectangle area)
    {
        found.Clear();
        Collect(area, found);
        return found;
    }

    public bool IsLineFree(Vector2 from, Vector2 to)
    {
        return isLineFree is null || isLineFree(from, to);
    }

    /// <summary>It is enough when the middle or the nearest place of the body can be reached.</summary>
    public bool CanReach(Vector2 from, Fighter target)
    {
        return IsLineFree(from, target.Center) || IsLineFree(from, target.Rectangle.FindNearest(from));
    }

    /// <summary>Gives the direction from one place to another, one tile long.</summary>
    public static Vector2 FindDirection(Vector2 from, Vector2 to, Vector2 otherwise)
    {
        Vector2 way = to - from;
        float length = AreaCheck.GetLength(way);
        return length > 0f ? way / length : otherwise;
    }
}
