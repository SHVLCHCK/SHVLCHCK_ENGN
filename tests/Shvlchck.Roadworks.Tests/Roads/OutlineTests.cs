// 261227_code
// 261227_documentation
using Shvlchck.Games.Roadworks.Roads;

namespace Shvlchck.Roadworks.Tests.Roads;

public sealed class OutlineTests
{
    /// <summary>An L, clockwise, with a corner in the middle of a straight side.</summary>
    private static readonly IReadOnlyList<ExactPoint> Angle =
        Prepare((0f, 0f), (0f, -20f), (10f, -20f), (10f, -10f), (30f, -10f), (30f, 0f), (15f, 0f));

    [Fact]
    public void TheCornersRunCounterclockwiseWithoutTheOnesThatAreNoCorners()
    {
        Assert.Equal(6, Angle.Count);
        Assert.All(
            Outline.DivideIntoTriangles(Angle),
            triangle => Assert.True(ExactPoint.GetDoubleArea(triangle.First, triangle.Second, triangle.Third) > 0));
    }

    [Fact]
    public void TheTrianglesHaveTheAreaOfTheOutline()
    {
        long doubleArea = Outline.DivideIntoTriangles(Angle)
            .Sum(triangle => ExactPoint.GetDoubleArea(triangle.First, triangle.Second, triangle.Third));

        Assert.Equal(2L * 400 * 1024 * 1024, doubleArea);
    }

    [Theory]
    [InlineData(5, -15, 0)]
    [InlineData(25, -5, 0)]
    [InlineData(20, -15, 5)]
    [InlineData(-3, -10, 3)]
    [InlineData(33, 4, 5)]
    public void TheDistanceIsZeroInsideAndCountsFromTheClosestSide(double x, double z, double expected)
    {
        Assert.Equal(expected, Outline.GetDistance(Angle, new FlatVector(x, z)), 6);
    }

    [Fact]
    public void AnOutlineThatCrossesItselfIsFound()
    {
        Assert.False(Outline.IsCrossingItself(Angle));
        Assert.True(Outline.IsCrossingItself(Prepare((0f, 0f), (10f, -10f), (10f, 0f), (0f, -12f))));
    }

    private static IReadOnlyList<ExactPoint> Prepare(params (float X, float Z)[] corners)
    {
        return Outline.Prepare(corners.Select(corner => new OutlineCorner { X = corner.X, Z = corner.Z }));
    }
}
