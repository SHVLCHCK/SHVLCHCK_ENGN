// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Games.ActionRoguelite.Rooms;
using Shvlchck.Graphics;
using Shvlchck.TileMaps;
using Shvlchck.Tests.Shared;

namespace Shvlchck.ActionRoguelite.Tests.Rooms;

/// <summary>The 3D shapes that are made from a map. No game and no graphics card is needed for them.</summary>
public sealed class RoomShapesTests
{
    private const float Wall = 2f;
    private const float FrontWall = 0.5f;
    private const float Pillar = 3f;
    private const float Depth = 1.5f;
    private const float RimHeight = 0.1f;

    /// <summary>Colors and places are rounded in the last digit.</summary>
    private const float Tolerance = 0.001f;

    private static readonly RoomLook Look = new()
    {
        WallHeight = Wall,
        FrontWallHeight = FrontWall,
        Pictures = new RoomPictures { Ground = "ground", Sides = "sides", Top = "top" },
        TilesPerPicture = 2f,
        Corners = new RoomCorners { Darkness = 0.5f, Reach = 0.5f, DarknessOutside = 0.8f },
        Edges = new RoomEdges { Width = 0.1f, DarknessInside = 0.3f },
        Kinds = new Dictionary<string, RoomKind>
        {
            ["pillar"] = new() { Height = Pillar, Sides = "pillar" },
            ["soft"] = new() { Patch = new RoomPatch { Picture = "soft", Unevenness = 0f, RimWidth = 0f, RimDarkness = 0f } },
            ["hole"] = new() { Hole = new RoomHole { Depth = Depth, RoundRim = new RoomRim { Width = 0.2f, Height = RimHeight, Picture = "rim" } } },
            ["pit"] = new() { Hole = new RoomHole { Depth = Depth }, Sides = "pit" },
        },
    };

    [Fact]
    public void WallsTowardTheViewerAreLowAndTheOthersAreHigh()
    {
        RoomTiles tiles = new(MapDrawing.Read("####", "#..#", "####"), Look);

        Assert.Equal([FrontWall, 0f, Wall], Enumerable.Range(0, 3).Select(row => tiles.Get(1, row).Height));

        // Nothing is behind the walls at the sides, so they stay high down to the first row.
        Assert.Equal([Wall, Wall, Wall], Enumerable.Range(0, 3).Select(row => tiles.Get(0, row).Height));
    }

    [Fact]
    public void AWallInTheMiddleOfTheRoomIsHigh()
    {
        RoomTiles tiles = new(MapDrawing.Read("###", "#.#", "###", "#.#", "###"), Look);

        Assert.Equal([FrontWall, 0f, Wall, 0f, Wall], Enumerable.Range(0, 5).Select(row => tiles.Get(1, row).Height));
    }

    [Fact]
    public void TheMapLiesOnTheGroundWithItsFirstRowNearestToTheViewer()
    {
        MeshData ground = Build(MapDrawing.Read("...", "...")).Single(surface => surface.Picture == "ground").Shape;

        (Vector3 lowest, Vector3 highest) = FindCorners(ground);

        Assert.Equal(new Vector3(0f, 0f, -2f), lowest);
        Assert.Equal(new Vector3(3f, 0f, 0f), highest);
        Assert.Equal(6f, MeasureArea(ground), Tolerance);
        Assert.Equal(new Vector3(1f, 5f, -2f), RoomShapes.ToWorld(new Vector2(1f, 2f), 5f));
    }

    /// <summary>A triangle that is turned the wrong way is dark in the light, or not drawn at all.</summary>
    [Fact]
    public void EveryLevelSideLooksUpAndEveryUprightSideLooksOutward()
    {
        IReadOnlyList<RoomSurface> surfaces = Build(MapDrawing.Read("...", ".#.", "..."));
        Vector3 middle = new(1.5f, 0f, -1.5f);

        foreach ((Vector3 First, Vector3 Second, Vector3 Third) triangle in surfaces.SelectMany(surface => ListTriangles(surface.Shape)))
        {
            Vector3 normal = GetNormal(triangle);
            Vector3 fromMiddle = ((triangle.First + triangle.Second + triangle.Third) / 3f) - middle;

            Assert.True(
                normal.Y > 0.99f || (MathF.Abs(normal.Y) < 0.01f && Vector3.Dot(normal, fromMiddle) > 0f), $"{triangle} looks to {normal}.");
        }
    }

    [Fact]
    public void OnlySidesThatCanBeSeenAreMade()
    {
        // Two tiles beside each other have 6 sides that are open, and a front wall is low.
        MeshData sides = Build(MapDrawing.Read("....", ".##.", "....")).Single(surface => surface.Picture == "sides").Shape;

        Assert.Equal(6f * Wall, MeasureArea(sides), Tolerance);
    }

    [Fact]
    public void AMarkChangesTheHeightAndThePicture()
    {
        MeshData pillar = Build(DrawMarked("...", ".P.", "...")).Single(surface => surface.Picture == "pillar").Shape;

        Assert.Equal(Pillar, FindCorners(pillar).Highest.Y);
        Assert.Equal(4f * Pillar, MeasureArea(pillar), Tolerance);
    }

    [Fact]
    public void ARoundHoleHasARimAboveTheGroundAndABlackBottom()
    {
        IReadOnlyList<RoomSurface> surfaces = Build(DrawMarked("....", ".oo.", ".oo.", "...."));
        MeshData depth = surfaces.Single(surface => surface.Picture == "sides").Shape;
        MeshData rim = surfaces.Single(surface => surface.Picture == "rim").Shape;

        Assert.Equal(-Depth, FindCorners(depth).Lowest.Y);
        Assert.Equal(RimHeight, FindCorners(rim).Highest.Y);
        Assert.All(depth.Vertices.ToArray().Where(vertex => vertex.Position.Y == -Depth), vertex => Assert.Equal(0f, vertex.Color.Red));

        // The ground must end at the hole, or it would lie over it like a lid.
        MeshData ground = surfaces.Single(surface => surface.Picture == "ground").Shape;
        Assert.DoesNotContain(ListTriangles(ground), triangle => Covers(triangle, new Vector2(2f, -2f)));
        Assert.InRange(MeasureArea(ground), 16f - MathF.PI, 16f - MathF.PI + 0.2f);
    }

    [Fact]
    public void EverySideOfARoundHoleLooksIntoItOrUp()
    {
        IReadOnlyList<RoomSurface> surfaces = Build(DrawMarked("....", ".oo.", ".oo.", "...."));
        MeshData depth = surfaces.Single(surface => surface.Picture == "sides").Shape;
        Vector3 middle = new(2f, 0f, -2f);

        foreach ((Vector3 First, Vector3 Second, Vector3 Third) triangle in ListTriangles(depth))
        {
            Vector3 normal = GetNormal(triangle);
            Vector3 toMiddle = middle - ((triangle.First + triangle.Second + triangle.Third) / 3f);

            Assert.True(normal.Y > 0.99f || Vector3.Dot(normal, toMiddle with { Y = 0f }) > 0f, $"{triangle} looks to {normal}.");
        }

        Assert.All(
            surfaces.Where(surface => surface.Picture is "ground" or "rim").SelectMany(surface => ListTriangles(surface.Shape)),
            triangle => Assert.True(GetNormal(triangle).Y > 0f, $"{triangle} looks down."));
    }

    [Fact]
    public void ARoundHoleThatIsNoRectangleIsExplained()
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(() => Build(DrawMarked("....", ".oo.", ".o..", "....")));

        Assert.Contains("'hole'", exception.Message);
        Assert.Contains("rectangle", exception.Message);
    }

    [Fact]
    public void AHoleWithCornersHasSidesBelowTheGround()
    {
        MeshData pit = Build(DrawMarked("...", ".x.", "...")).Single(surface => surface.Picture == "pit").Shape;

        (Vector3 lowest, Vector3 highest) = FindCorners(pit);

        Assert.Equal((-Depth, 0f), (lowest.Y, highest.Y));
        Assert.Equal(4f * Depth, MeasureArea(pit), Tolerance);
    }

    [Fact]
    public void APatchIsRoundAtItsCornersAndLiesJustAboveTheGround()
    {
        MeshData soft = Build(DrawMarked("....", ".ss.", ".ss.", "....")).Single(surface => surface.Picture == "soft").Shape;

        (Vector3 lowest, Vector3 highest) = FindCorners(soft);

        Assert.InRange(lowest.Y, 0.001f, 0.02f);
        Assert.InRange(MeasureArea(soft), 3f, 3.99f);
        Assert.Equal(1f, lowest.X, Tolerance);
        Assert.Equal(3f, highest.X, Tolerance);
        Assert.All(ListTriangles(soft), triangle => Assert.True(GetNormal(triangle).Y > 0f, $"{triangle} looks down."));
    }

    [Fact]
    public void TheGroundIsDarkerNearAWall()
    {
        MeshData ground = Build(MapDrawing.Read("#....", "#....", "#....")).Single(surface => surface.Picture == "ground").Shape;
        MeshVertex[] corners = ground.Vertices.ToArray();

        Assert.All(corners.Where(corner => corner.Position.X == 1f), corner => Assert.Equal(0.5f, corner.Color.Red, Tolerance));
        Assert.All(corners.Where(corner => corner.Position.X >= 2f), corner => Assert.Equal(1f, corner.Color.Red, Tolerance));
    }

    [Fact]
    public void ThePictureGoesOnWithoutASeamFromTileToTile()
    {
        MeshData ground = Build(MapDrawing.Read("....", "....")).Single(surface => surface.Picture == "ground").Shape;

        Assert.All(
            ground.Vertices.ToArray().GroupBy(vertex => vertex.Position), corners => Assert.Single(corners.Select(corner => corner.TextureCoordinates).Distinct()));
        Assert.All(ground.Vertices.ToArray(), corner => Assert.Equal(corner.Position.X / 2f, corner.TextureCoordinates.X, Tolerance));
    }

    private static IReadOnlyList<RoomSurface> Build(TileMap map)
    {
        return RoomShapes.Build(map, Look);
    }

    /// <summary>Reads a map with these marks: P is a pillar, o a round hole, x a hole with corners, and s soft ground.</summary>
    private static TileMap DrawMarked(params string[] rows)
    {
        Dictionary<char, (string Name, char Shape)> legend = new()
        {
            ['P'] = ("pillar", '#'), ['o'] = ("hole", '#'), ['x'] = ("pit", '#'), ['s'] = ("soft", '.'),
        };
        List<TileMark> marks = [];

        for (int index = 0; index < rows.Length; index++)
        {
            for (int column = 0; column < rows[index].Length; column++)
            {
                if (legend.TryGetValue(rows[index][column], out (string Name, char Shape) mark))
                {
                    marks.Add(new TileMark(mark.Name, column, rows.Length - 1 - index));
                }
            }
        }

        string[] plain = [.. rows.Select(row => string.Concat(row.Select(letter => legend.TryGetValue(letter, out (string Name, char Shape) mark) ? mark.Shape : letter)))];
        return new TileMap(MapDrawing.ReadShapes(plain), marks);
    }

    private static IEnumerable<(Vector3 First, Vector3 Second, Vector3 Third)> ListTriangles(MeshData shape)
    {
        MeshVertex[] vertices = shape.Vertices.ToArray();
        return shape.Indices.ToArray().Chunk(3)
            .Select(corners => (vertices[corners[0]].Position, vertices[corners[1]].Position, vertices[corners[2]].Position))
            .Where(triangle => MeasureArea(triangle) > 0.000001f);
    }

    private static Vector3 GetNormal((Vector3 First, Vector3 Second, Vector3 Third) triangle)
    {
        return Vector3.Normalize(Vector3.Cross(triangle.Second - triangle.First, triangle.Third - triangle.First));
    }

    private static float MeasureArea((Vector3 First, Vector3 Second, Vector3 Third) triangle)
    {
        return Vector3.Cross(triangle.Second - triangle.First, triangle.Third - triangle.First).Length() / 2f;
    }

    private static float MeasureArea(MeshData shape)
    {
        return ListTriangles(shape).Sum(MeasureArea);
    }

    private static (Vector3 Lowest, Vector3 Highest) FindCorners(MeshData shape)
    {
        Vector3[] places = [.. shape.Vertices.ToArray().Select(vertex => vertex.Position)];
        return (places.Aggregate(Vector3.Min), places.Aggregate(Vector3.Max));
    }

    /// <summary>Whether a place on the ground, as X and Z, is inside a triangle.</summary>
    private static bool Covers((Vector3 First, Vector3 Second, Vector3 Third) triangle, Vector2 place)
    {
        Vector3 point = new(place.X, triangle.First.Y, place.Y);
        return Vector3.Cross(triangle.Second - triangle.First, point - triangle.First).Y >= 0f
            && Vector3.Cross(triangle.Third - triangle.Second, point - triangle.Second).Y >= 0f
            && Vector3.Cross(triangle.First - triangle.Third, point - triangle.Third).Y >= 0f;
    }
}
