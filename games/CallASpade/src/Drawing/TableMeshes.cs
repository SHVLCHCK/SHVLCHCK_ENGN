// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.CallASpade.Files;
using Shvlchck.Games.CallASpade.Rules;
using Shvlchck.Graphics;

namespace Shvlchck.Games.CallASpade.Drawing;

/// <summary>Makes the 3D shapes of the table: boards, the earth with its holes, the bottom of a hole and a piece of honey.</summary>
internal static class TableMeshes
{
    /// <summary>Into how many straight pieces a circle is cut. It must be a multiple of 8, so that some of them end at the corners of the square around it.</summary>
    private const int CirclePieces = 48;

    /// <summary>Makes everything on the table that never moves. The holes are real, so the light and the eye reach into them.</summary>
    public static MeshData CreateTable(TableFile table, LookFile look, TableLayout layout)
    {
        MeshBuilder builder = new();
        float halfWidth = table.Holes.Spacing * Duel.HoleCount / 2f;
        float halfDepth = table.Holes.Spacing / 2f;
        AddBoards(builder, table.Wood, look.Boards, halfWidth, halfDepth);
        AddFrame(builder, table.Wood, look.Frame, halfWidth, halfDepth);

        for (int hole = 0; hole < Duel.HoleCount; hole++)
        {
            AddEarth(builder, layout.GetHoleCenter(hole), halfDepth, table.Holes.Radius, look.Earth);
            AddWall(builder, layout.GetHoleCenter(hole), table.Holes, look.HoleWalls);
        }

        return builder.Build();
    }

    /// <summary>Makes the bottom of a hole, which moves down as somebody digs.</summary>
    public static MeshData CreateHoleBottom(float radius, Color color)
    {
        MeshBuilder builder = new();
        builder.AddPiece(CreateCircle(radius, height: 0f), Vector3.UnitY, color);
        return builder.Build();
    }

    /// <summary>Makes a round piece of honey around the middle.</summary>
    public static MeshData CreateHoneyPiece(float radius, float thickness, Color color)
    {
        MeshBuilder builder = new();
        Vector3[] top = CreateCircle(radius, thickness / 2f);
        Vector3[] bottom = CreateCircle(radius, -thickness / 2f);
        builder.AddPiece(top, Vector3.UnitY, color);
        AddRing(builder, top, bottom, isSeenFromOutside: true, color);
        return builder.Build();
    }

    /// <summary>The boards go from left to right, and leave out the earth.</summary>
    private static void AddBoards(MeshBuilder builder, WoodShape wood, IReadOnlyList<Color> colors, float halfWidth, float halfDepth)
    {
        float left = -wood.Width / 2f;
        float right = wood.Width / 2f;
        int count = (int)MathF.Ceiling(wood.Depth / wood.BoardWidth);

        for (int index = 0; index < count; index++)
        {
            Color color = colors[index % colors.Count];
            float back = (-wood.Depth / 2f) + (index * wood.BoardWidth);
            float front = back + wood.BoardWidth;
            builder.AddFloor(left, right, back, MathF.Min(front, -halfDepth), 0f, color);
            builder.AddFloor(left, right, MathF.Max(back, halfDepth), front, 0f, color);
            float besideBack = MathF.Max(back, -halfDepth);
            float besideFront = MathF.Min(front, halfDepth);
            builder.AddFloor(left, -halfWidth, besideBack, besideFront, 0f, color);
            builder.AddFloor(halfWidth, right, besideBack, besideFront, 0f, color);
        }
    }

    private static void AddFrame(MeshBuilder builder, WoodShape wood, Color color, float halfWidth, float halfDepth)
    {
        float width = wood.FrameWidth;
        float height = wood.FrameHeight;
        builder.AddBlock(-halfWidth - width, halfWidth + width, -halfDepth - width, -halfDepth, height, color);
        builder.AddBlock(-halfWidth - width, halfWidth + width, halfDepth, halfDepth + width, height, color);
        builder.AddBlock(-halfWidth - width, -halfWidth, -halfDepth, halfDepth, height, color);
        builder.AddBlock(halfWidth, halfWidth + width, -halfDepth, halfDepth, height, color);
    }

    /// <summary>Adds a square of earth with a round hole in it.</summary>
    private static void AddEarth(MeshBuilder builder, Vector3 center, float halfSize, float radius, Color color)
    {
        Vector3[] edge = CreateCircle(radius, height: 0f);

        for (int index = 0; index < CirclePieces; index++)
        {
            Vector3 first = edge[index];
            Vector3 second = edge[(index + 1) % CirclePieces];
            builder.AddPiece(
                [center + first, center + second, center + PushToSquare(second, halfSize), center + PushToSquare(first, halfSize)],
                Vector3.UnitY,
                color);
        }
    }

    /// <summary>Adds the wall of a hole, with a ring for each number that is dug.</summary>
    private static void AddWall(MeshBuilder builder, Vector3 center, HoleRow holes, IReadOnlyList<Color> colors)
    {
        for (int depth = 0; depth < holes.DeepestSeen; depth++)
        {
            Vector3[] top = CreateCircle(holes.Radius, -depth * holes.DepthOfOne);
            Vector3[] bottom = CreateCircle(holes.Radius, -(depth + 1) * holes.DepthOfOne);
            AddRing(
                builder,
                [.. top.Select(place => center + place)],
                [.. bottom.Select(place => center + place)],
                isSeenFromOutside: false,
                colors[depth % colors.Count]);
        }
    }

    private static void AddRing(MeshBuilder builder, Vector3[] top, Vector3[] bottom, bool isSeenFromOutside, Color color)
    {
        Vector3 center = top.Aggregate(Vector3.Zero, (sum, place) => sum + place) / top.Length;

        for (int index = 0; index < top.Length; index++)
        {
            int next = (index + 1) % top.Length;
            Vector3 outward = Vector3.Normalize(((top[index] + top[next]) / 2f) - center);
            builder.AddPiece([top[index], top[next], bottom[next], bottom[index]], isSeenFromOutside ? outward : -outward, color);
        }
    }

    private static Vector3[] CreateCircle(float radius, float height)
    {
        return
        [
            .. Enumerable.Range(0, CirclePieces).Select(index =>
            {
                (float sine, float cosine) = MathF.SinCos(index * MathF.Tau / CirclePieces);
                return new Vector3(cosine * radius, height, sine * radius);
            }),
        ];
    }

    private static Vector3 PushToSquare(Vector3 place, float halfSize)
    {
        return place * (halfSize / MathF.Max(MathF.Abs(place.X), MathF.Abs(place.Z)));
    }
}
