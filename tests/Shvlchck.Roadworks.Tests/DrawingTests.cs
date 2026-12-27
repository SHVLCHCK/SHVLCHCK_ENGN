// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Area;
using Shvlchck.Games.Roadworks.Drawing;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Games.Roadworks.Roads;
using Shvlchck.Games.Roadworks.Tracks;
using Shvlchck.Graphics;
using Shvlchck.Roadworks.Tests.Racing;

namespace Shvlchck.Roadworks.Tests;

public sealed class DrawingTests
{
    private static readonly LookFile Look = TestFiles.Game.Look;
    private static readonly RoadsFile Roads = TestFiles.Game.Roads;

    public static TheoryData<string> TrackNames => RaceLab.TrackNames;

    [Fact]
    public void AStartLineLiesJustAboveTheRoadAndFacesUp()
    {
        Track track = RaceLab.Tracks[TestFiles.Game.Tracks[0].FileName];

        MeshVertex[] vertices = StartLineMesh.Create(track, Look.Markings).Vertices.ToArray();

        RoadPlace place = track.Gates[0].Place;
        Assert.All(vertices, vertex => Assert.InRange(vertex.Position.Y - place.Middle.Y, 0.01f, 0.1f));
        Assert.Equal(place.HalfWidth, vertices.Max(vertex => Vector3.Dot(vertex.Position - place.Middle, place.ToRight)), 0.05f);
        Assert.Equal(2, vertices.Select(vertex => vertex.Color).Distinct().Count());
        Assert.All(vertices.Chunk(3), triangle => Assert.True(
            Vector3.Cross(triangle[1].Position - triangle[0].Position, triangle[2].Position - triangle[0].Position).Y > 0f));
    }

    /// <summary>
    /// The picture of the ground is as large as the ground of the physics. So nothing lies on top of something else, which would
    /// flicker, and there is no hole.
    /// </summary>
    [Theory]
    [MemberData(nameof(TrackNames))]
    public void TheRoadAndTheFieldsCoverTheGroundExactlyOnce(string fileName)
    {
        Track track = RaceLab.Tracks[fileName];
        MeshVertex[] road = CreateRoad(track);
        MeshVertex[] fields = FieldMesh.Create(track.Land, Roads.Surfaces).Vertices.ToArray();

        float area = track.Land.Ground.Sum(triangle =>
            Vector3.Cross(triangle.Second - triangle.First, triangle.Third - triangle.First).Length() / 2f);

        Assert.Equal(1f, (ShapeAssert.GetArea(road) + ShapeAssert.GetArea(fields)) / area, 0.001f);
        ShapeAssert.TrianglesFaceWhereTheirNormalsPoint(road);
        ShapeAssert.TrianglesFaceWhereTheirNormalsPoint(fields);
    }

    [Fact]
    public void OnlyAsphaltHasLinesAndTheEdgesHaveTheirTwoColors()
    {
        Track track = RaceLab.Tracks[TestFiles.Game.Tracks[1].FileName];

        MeshVertex[] vertices = CreateRoad(track);

        HashSet<Color> colors = [.. vertices.Select(vertex => vertex.Color)];
        Assert.Contains(Look.Markings.Lines, colors);
        Assert.Contains(Roads.Surfaces["curb"].LightColor, colors);
        Assert.Contains(Roads.Surfaces["curb"].DarkColor, colors);
        RoadStretches stretches = new(TestFiles.Game.Tracks[1].File.Road, track.Line);
        Assert.All(vertices.Chunk(3).Where(triangle => triangle.All(vertex => vertex.Color == Look.Markings.Lines)), triangle =>
        {
            Vector3 middle = (triangle[0].Position + triangle[1].Position + triangle[2].Position) / 3f;
            float distance = track.Line.FindNearest(middle).Place.Distance;

            // A piece of road with a border between two surfaces has the look of one of them.
            float piece = Roads.Building.PieceLength;
            Assert.Contains("asphalt", new[] { stretches.GetSurfaceAt(distance - piece), stretches.GetSurfaceAt(distance + piece) });
        });
    }

    [Fact]
    public void EveryPartOfTheAreaHasItsColor()
    {
        AreaTriangle[] triangles =
        [
            .. Enum.GetValues<AreaPart>().Select(part => new AreaTriangle(Vector3.Zero, Vector3.UnitZ, Vector3.UnitX, part)),
        ];
        AreaLook look = Look.Area;

        MeshVertex[] vertices = AreaMesh.Create(triangles, look).Vertices.ToArray();

        Assert.Equal(
            [look.LightGround, look.DarkGround, look.LightRoughGround, look.DarkRoughGround, look.Walls],
            vertices.Chunk(3).Select(triangle => triangle[0].Color));
    }

    private static MeshVertex[] CreateRoad(Track track)
    {
        return RoadMesh.Create(track.Land, Roads.Surfaces, track.EdgeSurface, Look.Markings).Vertices.ToArray();
    }
}
