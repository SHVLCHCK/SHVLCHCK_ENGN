// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Dragging;
using Shvlchck.Graphics;

namespace Shvlchck.Samples.Tests.Guide;

internal enum Item
{
    Shovel,
    Rope,
    Apple,
}

/// <summary>What is in each square. A thing is named by its square, because two things can be of the same kind.</summary>
internal sealed class Inventory(Camera camera) : IDragGame<int, int>
{
    public const float SquareSize = 1.6f;

    private const int FoodSquare = 4;

    private readonly List<int> things = [0, 1, 3];

    public Item?[] Items { get; } = [Item.Shovel, Item.Apple, null, Item.Rope, null];

    /// <summary>The squares with something in them.</summary>
    public IReadOnlyList<int> Things => things;

    public IReadOnlyList<int> Places { get; } = [0, 1, 2, 3, 4];

    public static Vector2 GetCenter(int square)
    {
        return new Vector2((square - 2) * 2f, 0f);
    }

    public int? FindPlace(Vector2 mouse, ScreenSize screen)
    {
        if (camera.ScreenToWorld(mouse, screen) is not Vector3 place)
        {
            return null;
        }

        foreach (int square in Places)
        {
            Vector2 way = Vector2.Abs(new Vector2(place.X, place.Y) - GetCenter(square));

            if (MathF.Max(way.X, way.Y) <= SquareSize / 2f)
            {
                return square;
            }
        }

        return null;
    }

    public int? FindThing(Vector2 mouse, ScreenSize screen)
    {
        return FindPlace(mouse, screen) is int square && Items[square] is not null ? square : null;
    }

    public bool CanDrop(int thing, int place)
    {
        return Items[place] is null && (place != FoodSquare || Items[thing] == Item.Apple);
    }

    public void Move(int from, int to)
    {
        (Items[from], Items[to]) = (null, Items[from]);
        things.Remove(from);
        things.Add(to);
        things.Sort();
    }
}
