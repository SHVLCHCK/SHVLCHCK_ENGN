// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Games.Roadworks.Area;
using Shvlchck.Games.Roadworks.Drawing;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Graphics;

namespace Shvlchck.Roadworks.Tests;

public sealed class DrawingTests
{
    private static readonly LookFile Look = TestFiles.Game.Look;

    /// <summary>A triangle that faces the other way cannot be seen, and the wheel would look as if it were cut open.</summary>
    [Fact]
    public void EveryPartOfAWheelFacesOutward()
    {
        MeshVertex[] vertices = WheelMesh.Create(0.4f, Look.Wheels).Vertices.ToArray();

        foreach (MeshVertex[] triangle in vertices.Chunk(3))
        {
            Vector3 facing = Vector3.Cross(
                triangle[1].Position - triangle[0].Position, triangle[2].Position - triangle[0].Position);
            Vector3 middle = (triangle[0].Position + triangle[1].Position + triangle[2].Position) / 3f;
            Assert.True(Vector3.Dot(facing, middle) > 0f, $"The triangle at {middle} faces inward.");
        }

        Assert.Equal(0.4f, vertices.Max(vertex => vertex.Position.Y), 0.0001f);
        Assert.Equal(Look.Wheels.Width / 2f, vertices.Max(vertex => vertex.Position.X), 0.0001f);
    }

    [Fact]
    public void EveryPartOfTheAreaHasItsColor()
    {
        AreaTriangle[] triangles =
        [
            .. Enum.GetValues<AreaPart>().Select(part => new AreaTriangle(Vector3.Zero, Vector3.UnitZ, Vector3.UnitX, part)),
        ];

        MeshVertex[] vertices = AreaMesh.Create(triangles, Look).Vertices.ToArray();

        Assert.Equal(
            [Look.LightGround, Look.DarkGround, Look.LightRoughGround, Look.DarkRoughGround, Look.Walls],
            vertices.Chunk(3).Select(triangle => triangle[0].Color));
    }
}
