// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics.Tests;

/// <summary>Where water comes in the order, and what is found out about it without a graphics card.</summary>
public sealed class WaterPlanTests
{
    [Fact]
    public void WaterIsBetweenWhatIsBehindItsSurfaceAndWhatIsInFront()
    {
        ulong[] order =
        [
            SortEntry.CreateSolidKey(layer: 0),
            SortEntry.CreateSeeThroughKey(layer: 0, distance: 90f),
            SortEntry.CreateSeeThroughKey(layer: 0, distance: 0f),
            SortEntry.CreateWaterKey(layer: 0),
            SortEntry.CreateKeyAfterWater(layer: 0, distance: 1e30f),
            SortEntry.CreateKeyAfterWater(layer: 0, distance: 4f),
            SortEntry.CreateKeyAfterWater(layer: 0, distance: 0.01f),
            SortEntry.CreateBendKey(layer: 0),
            SortEntry.CreateSolidKey(layer: 1),
        ];

        Assert.Equal(order.Order(), order);
        Assert.Equal(order.Length, order.Distinct().Count());
    }

    [Fact]
    public void OnlyAFlatAndLevelShapeHasAnArea()
    {
        LevelArea? area = LevelArea.Find(new MeshData([Corner(-2f, 1f, 3f), Corner(4f, 1f, 3f), Corner(4f, 1f, -5f)], [0, 1, 2]));

        Assert.Equal(new LevelArea(new Vector2(-2f, -5f), new Vector2(4f, 3f), 1f), area);
        Assert.Null(LevelArea.Find(new MeshData([Corner(-2f, 1f, 3f), Corner(4f, 1.1f, 3f), Corner(4f, 1f, -5f)], [0, 1, 2])));
        Assert.Equal(new LevelArea(new Vector2(-1f, -2f), new Vector2(5f, 6f), 3f), area!.Value.Move(new Vector3(1f, 2f, 3f)));
    }

    [Fact]
    public void NumbersThatAreNotPossibleAreRefused()
    {
        WaterLook look = new();

        Assert.ThrowsAny<ArgumentException>(() => look.ClearDistance = 0f);
        Assert.ThrowsAny<ArgumentException>(() => look.Mirror = -0.1f);
        Assert.ThrowsAny<ArgumentException>(() => look.Mirror = 1.1f);
        Assert.ThrowsAny<ArgumentException>(() => look.MirrorSize = 0f);
        Assert.ThrowsAny<ArgumentException>(() => look.RippleStrength = float.NaN);
        Assert.ThrowsAny<ArgumentException>(() => look.RippleSize = 0f);
        Assert.ThrowsAny<ArgumentException>(() => look.RippleSpeed = -1f);
        Assert.ThrowsAny<ArgumentException>(() => look.Gusts = 2f);
        Assert.ThrowsAny<ArgumentException>(() => look.GustSize = 0f);
        Assert.ThrowsAny<ArgumentException>(() => look.Bending = -1f);
        Assert.ThrowsAny<ArgumentException>(() => look.Glitter = float.PositiveInfinity);
        Assert.ThrowsAny<ArgumentException>(() => look.ShoreDepth = -1f);
    }

    /// <summary>After any time, the waves start between half a turn before and after 0, so a long game does not make them rough.</summary>
    [Fact]
    public void RipplesStayFineInALongGame()
    {
        WaterRipples ripples = WaterRipples.At(new WaterLookPose(new WaterLook()), seconds: 100000.0);
        float squares = 0f;

        foreach (Vector4 ripple in ripples)
        {
            Assert.InRange(ripple.Z, -MathF.PI, MathF.PI);
            squares += ripple.W * ripple.W / 2f;
        }

        Assert.Equal(0.2f * 0.3f, MathF.Sqrt(squares), 0.0001f);
    }

    private static MeshVertex Corner(float x, float y, float z)
    {
        return new MeshVertex(new Vector3(x, y, z), Vector2.Zero, Color.White);
    }
}
