// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Games.Roadworks.Roads;

namespace Shvlchck.Roadworks.Tests.Roads;

public sealed class RoadGateTests
{
    /// <summary>Across the left straight, which goes to the far side at X 0. It is at Z -50 and reaches 7 meters to each side.</summary>
    private static readonly RoadGate Gate = new(new RoadPlace(0f, new Vector3(0f, 2f, -50f), -Vector3.UnitZ, HalfWidth: 5f), Reach: 7f);

    [Theory]
    [InlineData(0f, -49f, -52f, true)]
    [InlineData(6.9f, -49f, -52f, true)]
    [InlineData(-7.1f, -49f, -52f, false)]
    [InlineData(0f, -52f, -49f, false)]
    [InlineData(0f, -47f, -49f, false)]
    [InlineData(0f, -51f, -53f, false)]
    public void OnlyTheWayForwardThroughTheGateCounts(float x, float zBefore, float zAfter, bool isCrossed)
    {
        Assert.Equal(isCrossed, Gate.IsCrossed(new Vector3(x, 2.5f, zBefore), new Vector3(x, 2.5f, zAfter), out _));
    }

    [Fact]
    public void ItKnowsWhenInTheStepItWasCrossed()
    {
        Assert.True(Gate.IsCrossed(new Vector3(0f, 2f, -49f), new Vector3(0f, 2f, -53f), out float share));
        Assert.Equal(0.25f, share, 0.0001f);
    }

    /// <summary>A car that ends a step exactly on the line is counted once, and not again in the next step.</summary>
    [Fact]
    public void ACarThatStopsOnTheLineCountsOnce()
    {
        Vector3 onLine = new(0f, 2f, -50f);

        Assert.True(Gate.IsCrossed(new Vector3(0f, 2f, -49f), onLine, out _));
        Assert.False(Gate.IsCrossed(onLine, new Vector3(0f, 2f, -51f), out _));
    }

    [Fact]
    public void GatesAreEvenlySpacedFromTheFirstOne()
    {
        RoadLine line = new(RoadPlans.Rectangle.Points, pieceLength: 2f);

        IReadOnlyList<RoadGate> gates = RoadGate.CreateEvenly(line, firstDistance: 50f, count: 4, reachBeside: 3f);

        Assert.Equal(50f, gates[0].Place.Distance, 0.001f);
        Assert.Equal(8f, gates[0].Reach);

        for (int index = 0; index < gates.Count; index++)
        {
            float way = line.GetWayAhead(gates[index].Place.Distance, gates[(index + 1) % gates.Count].Place.Distance);
            Assert.Equal(line.Length / 4f, way, 0.01f);
        }
    }
}
