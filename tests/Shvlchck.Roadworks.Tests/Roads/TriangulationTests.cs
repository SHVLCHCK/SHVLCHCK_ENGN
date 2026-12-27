// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Roads;

namespace Shvlchck.Roadworks.Tests.Roads;

public sealed class TriangulationTests
{
    private const int Size = 1000;

    /// <summary>
    /// The triangles must have the area of the whole rectangle, and each side must have a neighbor or lie on the border. Both
    /// together mean that there is no hole and no overlap.
    /// </summary>
    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 40)]
    [InlineData(3, 400)]
    public void AnyPointsCoverTheRectangleExactly(int seed, int count)
    {
        RandomNumbers random = new(seed);
        Triangulation triangulation = CreateEmpty();

        for (int number = 0; number < count; number++)
        {
            triangulation.AddPoint(new ExactPoint(random.NextInteger(0, Size), random.NextInteger(0, Size)));
        }

        AssertIsWhole(triangulation);
        AssertIsEven(triangulation);
    }

    /// <summary>In a grid, four points are always on one circle, and many are on the border and on one line.</summary>
    [Fact]
    public void AGridCoversTheRectangleExactly()
    {
        Triangulation triangulation = CreateEmpty();

        for (int row = 0; row <= 10; row++)
        {
            for (int column = 0; column <= 10; column++)
            {
                triangulation.AddPoint(new ExactPoint(column * Size / 10, row * Size / 10));
            }
        }

        Assert.Equal(200, triangulation.GetTriangles().Count);
        AssertIsWhole(triangulation);
    }

    [Fact]
    public void APointThatIsThereAlreadyKeepsItsNumber()
    {
        Triangulation triangulation = CreateEmpty();
        int number = triangulation.AddPoint(new ExactPoint(300, 400));
        triangulation.AddPoint(new ExactPoint(500, 100));

        Assert.Equal(number, triangulation.AddPoint(new ExactPoint(300, 400)));
        Assert.Equal(2, triangulation.AddPoint(new ExactPoint(Size, Size)));
        Assert.Equal(6, triangulation.Points.Count);
    }

    [Fact]
    public void APartCanBeCutOut()
    {
        Triangulation triangulation = CreateEmpty();
        int[] square =
        [
            .. new[] { new ExactPoint(400, 400), new ExactPoint(600, 400), new ExactPoint(600, 600), new ExactPoint(400, 600) }
                .Select(triangulation.AddPoint),
        ];
        triangulation.AddPoint(new ExactPoint(500, 500));

        triangulation.RemovePart(square.Select((from, index) => (from, square[(index + 1) % square.Length])));

        Assert.Equal((2L * Size * Size) - (2L * 200 * 200), GetDoubleArea(triangulation));
        Assert.False(triangulation.HasSide(square[0], square[1]));
        Assert.True(triangulation.HasSide(square[1], square[0]));
    }

    private static Triangulation CreateEmpty()
    {
        return new Triangulation(new ExactPoint(0, 0), new ExactPoint(Size, Size));
    }

    private static void AssertIsWhole(Triangulation triangulation)
    {
        Assert.Equal(2L * Size * Size, GetDoubleArea(triangulation));

        foreach ((int first, int second, int third) in triangulation.GetTriangles())
        {
            foreach ((int from, int to) in new[] { (first, second), (second, third), (third, first) })
            {
                Assert.True(triangulation.HasSide(to, from) || AreOnBorder(triangulation.Points[from], triangulation.Points[to]));
            }
        }
    }

    /// <summary>No point is in the circle around a triangle that it does not belong to.</summary>
    private static void AssertIsEven(Triangulation triangulation)
    {
        IReadOnlyList<ExactPoint> points = triangulation.Points;

        foreach ((int first, int second, int third) in triangulation.GetTriangles())
        {
            Assert.DoesNotContain(points, point => ExactPoint.IsInCircle(points[first], points[second], points[third], point));
        }
    }

    private static bool AreOnBorder(ExactPoint first, ExactPoint second)
    {
        return (first.X == second.X && first.X is 0 or Size) || (first.Y == second.Y && first.Y is 0 or Size);
    }

    private static long GetDoubleArea(Triangulation triangulation)
    {
        IReadOnlyList<ExactPoint> points = triangulation.Points;
        return triangulation.GetTriangles().Sum(triangle =>
        {
            long area = ExactPoint.GetDoubleArea(points[triangle.First], points[triangle.Second], points[triangle.Third]);
            Assert.True(area > 0, "A triangle has no area, or its corners run the wrong way.");
            return area;
        });
    }
}
