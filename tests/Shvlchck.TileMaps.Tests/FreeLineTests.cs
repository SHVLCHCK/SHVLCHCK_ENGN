// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.TileMaps.Tests;

/// <summary>Whether a wall is between two places.</summary>
public sealed class FreeLineTests
{
    private static readonly TileMap Map = new(MapDrawing.ReadShapes(
    [
        ".......",
        "..#....",
        "...#...",
        ".......",
    ]));

    [Theory]
    [InlineData(0.5f, 0.5f, 6.5f, 0.5f, true)]
    [InlineData(0.5f, 1.5f, 6.5f, 1.5f, false)]
    [InlineData(6.5f, 1.5f, 4.5f, 1.5f, true)]
    [InlineData(3.5f, 0.5f, 3.5f, 3.5f, false)]
    [InlineData(5.5f, 0.2f, 5.1f, 3.9f, true)]
    [InlineData(1.5f, 1.5f, 1.5f, 1.5f, true)]
    [InlineData(0.5f, 0.5f, 3.5f, 1.5f, false)]
    [InlineData(2.5f, 1.5f, 3.5f, 2.5f, false)]
    [InlineData(1.5f, 1.5f, 2.5f, 3.5f, false)]
    [InlineData(4.5f, 0.5f, 5.5f, 1.5f, true)]
    [InlineData(2.5f, 1f, 4.5f, 1f, false)]
    public void AWallIsInTheWayOrNot(float fromX, float fromY, float toX, float toY, bool isFree)
    {
        Assert.Equal(isFree, Map.IsLineFree(new Vector2(fromX, fromY), new Vector2(toX, toY)));
        Assert.Equal(isFree, Map.IsLineFree(new Vector2(toX, toY), new Vector2(fromX, fromY)));
    }

    [Fact]
    public void ItIsTheSameAsLookingAtManyPlacesOfTheLine()
    {
        Random random = new(6);
        TileShape[,] shapes = new TileShape[20, 20];

        for (int tile = 0; tile < 70; tile++)
        {
            shapes[random.Next(20), random.Next(20)] = TileShape.Solid;
        }

        TileMap map = new(shapes);
        int freeCount = 0;

        for (int attempt = 0; attempt < 2000; attempt++)
        {
            Vector2 from = new(random.NextSingle() * 20f, random.NextSingle() * 20f);
            Vector2 to = new(random.NextSingle() * 20f, random.NextSingle() * 20f);
            bool isFree = map.IsLineFree(from, to);
            freeCount += isFree ? 1 : 0;

            // Many places can miss a corner that the line only touches, so they can only prove that a wall is there.
            Assert.True(!isFree || AreManyPlacesFree(map, from, to), $"From {from} to {to} a wall is in the way.");
            Assert.True(isFree || !AreManyPlacesFree(map, from, to, wider: 0.02f), $"From {from} to {to} nothing is in the way.");
        }

        Assert.InRange(freeCount, 200, 1800);
    }

    private static bool AreManyPlacesFree(TileMap map, Vector2 from, Vector2 to, float wider = 0f)
    {
        for (int place = 0; place <= 2000; place++)
        {
            Vector2 at = Vector2.Lerp(from, to, place / 2000f);

            for (int corner = 0; corner < 4; corner++)
            {
                float x = at.X + (corner % 2 == 0 ? -wider : wider);
                float y = at.Y + (corner < 2 ? -wider : wider);

                if (map.GetShape((int)MathF.Floor(x), (int)MathF.Floor(y)) == TileShape.Solid)
                {
                    return false;
                }
            }
        }

        return true;
    }
}
