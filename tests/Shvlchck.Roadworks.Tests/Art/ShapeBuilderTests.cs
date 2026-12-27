// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Art;
using Shvlchck.Graphics;

namespace Shvlchck.Roadworks.Tests.Art;

public sealed class ShapeBuilderTests
{
    private static readonly Color Gray = new(0.5f, 0.5f, 0.5f);

    [Fact]
    public void ABoxEnclosesItsSpace()
    {
        ShapeBuilder shape = new();

        shape.AddBox(new Vector3(5f, 0f, 0f), new Vector3(2f, 3f, 4f), Gray);

        Assert.Equal(24f, ShapeAssert.GetVolume(shape.ToVertices()), 0.001f);
    }

    [Theory]
    [InlineData(0f, 1f, 0f)]
    [InlineData(0f, -1f, 0f)]
    [InlineData(1f, 0f, 0f)]
    [InlineData(0.3f, 0.4f, -2f)]
    public void ABarFacesOutwardInEveryDirection(float x, float y, float z)
    {
        ShapeBuilder shape = new();

        shape.AddBar(Vector3.One, Vector3.One + new Vector3(x, y, z), 0.2f, Gray, sides: 24);

        float expected = MathF.PI * 0.04f * new Vector3(x, y, z).Length();
        Assert.Equal(expected, ShapeAssert.GetVolume(shape.ToVertices()), expected * 0.03f);
        ShapeAssert.TrianglesFaceWhereTheirNormalsPoint(shape.ToVertices());
    }

    [Fact]
    public void ABallAndAConeFaceOutward()
    {
        ShapeBuilder ball = new();
        ball.AddBall(Vector3.UnitX, new Vector3(1f, 2f, 1f), Gray, Gray, sides: 24);
        ShapeBuilder cone = new();
        cone.AddCone(Vector3.Zero, new Vector3(0f, 3f, 0f), 1f, 0f, Gray, sides: 24);

        Assert.Equal(MathF.PI * 8f / 3f, ShapeAssert.GetVolume(ball.ToVertices()), 0.5f);
        Assert.Equal(MathF.PI, ShapeAssert.GetVolume(cone.ToVertices()), 0.1f);
        ShapeAssert.TrianglesFaceWhereTheirNormalsPoint(ball.ToVertices());
        ShapeAssert.TrianglesFaceWhereTheirNormalsPoint(cone.ToVertices());
    }

    /// <summary>A mirror turns every triangle inside out, so the builder must turn them back.</summary>
    [Fact]
    public void AMirroredShapeStillFacesOutward()
    {
        ShapeBuilder box = new();
        box.AddBox(Vector3.UnitX, Vector3.One, Gray);
        ShapeBuilder shape = new();

        shape.AddShape(box.ToVertices(), Matrix4x4.CreateScale(-2f, 2f, 2f));

        MeshVertex[] vertices = shape.ToVertices();
        Assert.Equal(8f, ShapeAssert.GetVolume(vertices), 0.001f);
        Assert.Equal(-3f, vertices.Min(vertex => vertex.Position.X), 0.001f);
        ShapeAssert.TrianglesFaceWhereTheirNormalsPoint(vertices);
    }
}
