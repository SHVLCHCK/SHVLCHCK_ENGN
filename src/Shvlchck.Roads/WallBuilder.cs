// 261227_code
// 261227_documentation
using System.Numerics;

namespace Shvlchck.Roads;

/// <summary>Builds what stands on the ground: walls beside a road, buildings and the fence around the land.</summary>
internal sealed class WallBuilder(RoadBuildSettings settings)
{
    /// <summary>How many pieces of a wall have the same shade, one after the other.</summary>
    private const int PiecesPerBand = 4;

    private List<LandTriangle> triangles = [];

    /// <summary>Builds a wall along one border of the road, from one row to a later one.</summary>
    public IReadOnlyList<LandTriangle> BuildRoadWall(RoadStrip strip, RoadLine line, int firstRow, int pieces, bool isLeft)
    {
        List<WallPost> posts = [];

        for (int row = firstRow; row <= firstRow + pieces; row++)
        {
            ExactPoint border = isLeft ? strip.GetLeftBorder(row) : strip.GetRightBorder(row);
            Vector3 outward = line.Places[row % strip.RowCount].ToRight * (isLeft ? -settings.WallThickness : settings.WallThickness);
            Vector3 inner = border.AtHeight(strip.GetHeight(row));
            posts.Add(isLeft ? new WallPost(inner + outward, inner) : new WallPost(inner, inner + outward));
        }

        AddWall(posts, settings.WallHeight, settings.WallSurface, isClosed: false);
        return TakeTriangles();
    }

    /// <summary>Builds the fence. It stands outside of the ground, so that no gap is between them.</summary>
    /// <param name="outline">The corners along the outside of the ground, counterclockwise.</param>
    public IReadOnlyList<LandTriangle> BuildFence(IReadOnlyList<Vector3> outline)
    {
        Vector3 lowest = outline.Aggregate(Vector3.Min);
        Vector3 highest = outline.Aggregate(Vector3.Max);
        List<WallPost> posts = [];

        foreach (Vector3 inner in outline)
        {
            Vector3 outward = new(GetSideOf(inner.X, lowest.X, highest.X), 0f, GetSideOf(inner.Z, lowest.Z, highest.Z));
            posts.Add(new WallPost(inner, inner + (outward * settings.WallThickness)));
        }

        AddWall(posts, settings.FenceHeight, settings.FenceSurface, isClosed: true);
        return TakeTriangles();
    }

    /// <summary>Builds a building.</summary>
    /// <param name="corners">Its corners counterclockwise, seen from above.</param>
    /// <param name="bottom">The height at which its walls begin.</param>
    /// <param name="top">The height of its roof.</param>
    /// <param name="surface">The name of the surface that it is made of.</param>
    public IReadOnlyList<LandTriangle> BuildBuilding(IReadOnlyList<ExactPoint> corners, float bottom, float top, string surface)
    {
        for (int index = 0; index < corners.Count; index++)
        {
            ExactPoint left = corners[index];
            ExactPoint right = corners[(index + 1) % corners.Count];
            AddQuad(
                left.AtHeight(bottom), right.AtHeight(bottom), right.AtHeight(top), left.AtHeight(top), surface, isDark: index % 2 == 1);
        }

        foreach ((ExactPoint first, ExactPoint second, ExactPoint third) in Outline.DivideIntoTriangles(corners))
        {
            triangles.Add(new LandTriangle(first.AtHeight(top), second.AtHeight(top), third.AtHeight(top), surface, IsDark: false));
        }

        return TakeTriangles();
    }

    /// <summary>Which of two sides a place is on: -1 for the lower one, 1 for the higher one, and 0 between them.</summary>
    private static int GetSideOf(float place, float lowest, float highest)
    {
        return place <= lowest ? -1 : place >= highest ? 1 : 0;
    }

    /// <summary>Gives what was built, and begins with something new.</summary>
    private List<LandTriangle> TakeTriangles()
    {
        List<LandTriangle> built = triangles;
        triangles = [];
        return built;
    }

    /// <summary>Adds a wall that goes from post to post: its two sides, its top and its ends.</summary>
    private void AddWall(IReadOnlyList<WallPost> posts, float height, string surface, bool isClosed)
    {
        Vector3 up = Vector3.UnitY * height;
        Vector3 down = Vector3.UnitY * -settings.WallDepth;
        int pieces = isClosed ? posts.Count : posts.Count - 1;

        for (int piece = 0; piece < pieces; piece++)
        {
            WallPost post = posts[piece];
            WallPost next = posts[(piece + 1) % posts.Count];
            bool isDark = piece / PiecesPerBand % 2 == 1;
            AddQuad(next.Left + down, post.Left + down, post.Left + up, next.Left + up, surface, isDark);
            AddQuad(post.Right + down, next.Right + down, next.Right + up, post.Right + up, surface, isDark);
            AddQuad(post.Left + up, post.Right + up, next.Right + up, next.Left + up, surface, isDark);
        }

        if (!isClosed)
        {
            (WallPost first, WallPost last) = (posts[0], posts[^1]);
            AddQuad(first.Left + down, first.Right + down, first.Right + up, first.Left + up, surface, isDark: false);
            AddQuad(last.Right + down, last.Left + down, last.Left + up, last.Right + up, surface, isDark: false);
        }
    }

    /// <summary>Adds two triangles with the same four corners, which run counterclockwise, seen from the front.</summary>
    private void AddQuad(Vector3 first, Vector3 second, Vector3 third, Vector3 fourth, string surface, bool isDark)
    {
        triangles.Add(new LandTriangle(first, second, third, surface, isDark));
        triangles.Add(new LandTriangle(first, third, fourth, surface, isDark));
    }

    /// <summary>A place along a wall: the ground on its left side and on its right side, seen along the wall.</summary>
    private readonly record struct WallPost(Vector3 Left, Vector3 Right);
}
