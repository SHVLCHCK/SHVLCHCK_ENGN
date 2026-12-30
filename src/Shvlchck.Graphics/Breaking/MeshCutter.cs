// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Breaking;

/// <summary>Cuts a closed mesh without dents into closed pieces without dents.</summary>
/// <remarks>Each piece starts as the whole mesh. Everything that is nearer to the middle of another piece is cut off, and every cut is closed.</remarks>
internal static class MeshCutter
{
    /// <summary>A piece with less than this part of the whole cannot be seen, and its numbers would be too small to trust.</summary>
    private const double SmallestPart = 0.00001;

    private const int CornersPerTriangle = 3;

    /// <summary>Cuts the mesh.</summary>
    /// <param name="whole">The mesh.</param>
    /// <param name="seeds">The middles of the pieces.</param>
    /// <param name="insideColor">The color of what was inside.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when the mesh is not closed.
    /// </exception>
    public static CutPiece[] Cut(MeshData whole, SolidSeeds seeds, Color insideColor)
    {
        List<CutSide> sides = CreateSides(whole);
        double wholeVolume = Measure(sides).Volume;

        if (wholeVolume <= 0.0)
        {
            throw new ArgumentException("The mesh has no inside. Only a closed mesh such as a box or a ball can break into solid pieces.", nameof(whole));
        }

        double scale = Math.Cbrt(wholeVolume);
        List<CutPiece> pieces = [];

        for (int piece = 0; piece < seeds.Places.Length; piece++)
        {
            List<CutSide> rest = CutOut(sides, seeds, piece, insideColor, scale);
            (double volume, ExactPoint center) = Measure(rest);

            if (volume > wholeVolume * SmallestPart)
            {
                pieces.Add(new CutPiece(CreateMesh(rest, center), center.ToVector(), (float)volume));
            }
        }

        return [.. pieces];
    }

    private static List<CutSide> CreateSides(MeshData whole)
    {
        Vector3[] normals = Rendering.MeshNormals.Find(whole);
        ReadOnlySpan<MeshVertex> vertices = whole.Vertices;
        ReadOnlySpan<int> indices = whole.Indices;
        List<CutSide> sides = [];

        for (int first = 0; first < indices.Length; first += CornersPerTriangle)
        {
            CutCorner[] corners = new CutCorner[CornersPerTriangle];

            for (int corner = 0; corner < CornersPerTriangle; corner++)
            {
                int index = indices[first + corner];
                MeshVertex vertex = vertices[index];
                corners[corner] = new CutCorner(ExactPoint.From(vertex.Position), vertex.TextureCoordinates, vertex.Color, normals[index]);
            }

            sides.Add(new CutSide([.. corners]));
        }

        return sides;
    }

    private static List<CutSide> CutOut(List<CutSide> whole, SolidSeeds seeds, int piece, Color insideColor, double scale)
    {
        List<CutSide> sides = whole;
        ExactPoint own = ExactPoint.From(seeds.Places[piece]);

        for (int other = 0; other < seeds.Places.Length && sides.Count > 0; other++)
        {
            if (other != piece)
            {
                ExactPoint neighbor = ExactPoint.From(seeds.Places[other]);
                ExactPoint way = neighbor - own;
                ExactPoint direction = new(way.X * seeds.Weights.X, way.Y * seeds.Weights.Y, way.Z * seeds.Weights.Z);
                double length = Math.Sqrt(direction.LengthSquared);

                if (length > 0.0)
                {
                    direction *= 1.0 / length;
                    double border = ExactPoint.Dot(direction, (own + neighbor) * 0.5);
                    sides = CutOff(sides, direction, border, insideColor, scale);
                }
            }
        }

        return sides;
    }

    /// <summary>Keeps what is on the near side of a plane, and closes the cut.</summary>
    private static List<CutSide> CutOff(List<CutSide> sides, ExactPoint direction, double border, Color insideColor, double scale)
    {
        List<CutSide> kept = [];
        List<ExactPoint> onCut = [];
        double nearness = scale * 0.0000001;

        foreach (CutSide side in sides)
        {
            if (side.CutOff(direction, border, nearness, onCut) is CutSide rest)
            {
                kept.Add(rest);
            }
        }

        if (kept.Count > 0 && CutSide.TryClose(onCut, direction, insideColor, scale) is CutSide lid)
        {
            kept.Add(lid);
        }

        return kept;
    }

    /// <summary>Adds up the volume and the middle of the pyramids from the center of the world to each triangle.</summary>
    private static (double Volume, ExactPoint Center) Measure(List<CutSide> sides)
    {
        double volume = 0.0;
        ExactPoint sum = default;

        foreach (CutSide side in sides)
        {
            for (int corner = 2; corner < side.Corners.Count; corner++)
            {
                ExactPoint first = side.Corners[0].Position;
                ExactPoint second = side.Corners[corner - 1].Position;
                ExactPoint third = side.Corners[corner].Position;
                double part = ExactPoint.Dot(first, ExactPoint.Cross(second, third)) / 6.0;
                volume += part;
                sum += (first + second + third) * (part / 4.0);
            }
        }

        return (volume, volume > 0.0 ? sum * (1.0 / volume) : default);
    }

    private static MeshData CreateMesh(List<CutSide> sides, ExactPoint center)
    {
        List<MeshVertex> vertices = [];
        List<int> indices = [];
        ExactPoint seenCenter = ExactPoint.From(center.ToVector());

        foreach (CutSide side in sides)
        {
            int first = vertices.Count;

            foreach (CutCorner corner in side.Corners)
            {
                vertices.Add(new MeshVertex((corner.Position - seenCenter).ToVector(), corner.TextureCoordinates, corner.Color)
                {
                    Normal = corner.Normal,
                });
            }

            for (int corner = 2; corner < side.Corners.Count; corner++)
            {
                indices.AddRange([first, first + corner - 1, first + corner]);
            }
        }

        return new MeshData([.. vertices], [.. indices]);
    }
}
