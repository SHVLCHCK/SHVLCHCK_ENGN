// 261227_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Area;
using Shvlchck.Games.Roadworks.Drawing;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Games.Roadworks.Roads;
using Shvlchck.Games.Roadworks.Tracks;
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
    public void AStartLineLiesJustAboveTheRoadAndFacesUp()
    {
        Track track = new(TestFiles.Game.Tracks[0], TestFiles.Game.Roads, TestFiles.Game.Rules);

        MeshVertex[] vertices = StartLineMesh.Create(track, Look).Vertices.ToArray();

        RoadPlace place = track.Gates[0].Place;
        Assert.All(vertices, vertex => Assert.InRange(vertex.Position.Y - place.Middle.Y, 0.01f, 0.1f));
        Assert.Equal(place.HalfWidth, vertices.Max(vertex => Vector3.Dot(vertex.Position - place.Middle, place.ToRight)), 0.05f);
        Assert.Equal(2, vertices.Select(vertex => vertex.Color).Distinct().Count());
        Assert.All(vertices.Chunk(3), triangle => Assert.True(
            Vector3.Cross(triangle[1].Position - triangle[0].Position, triangle[2].Position - triangle[0].Position).Y > 0f));
    }

    [Fact]
    public void ATrackHasTheColorsOfItsSurfaces()
    {
        TrackEntry entry = TestFiles.Game.Tracks[1];
        Track track = new(entry, TestFiles.Game.Roads, TestFiles.Game.Rules);

        MeshVertex[] vertices = LandMesh.Create(track.Land, TestFiles.Game.Roads.Surfaces).Vertices.ToArray();

        Assert.Equal((track.Land.Ground.Count + track.Land.Walls.Count) * 3, vertices.Length);
        HashSet<Color> colors = [.. vertices.Select(vertex => vertex.Color)];

        foreach (string name in new[] { "asphalt", "gravel", "curb", "grass", "concrete", "slate" })
        {
            Assert.Contains(TestFiles.Game.Roads.Surfaces[name].LightColor, colors);
        }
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
