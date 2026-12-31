// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.MapRooms;

/// <summary>What makes some pieces look alike, so that they can be one shape on the graphics card.</summary>
/// <param name="Picture">The picture on them, or null for plain colors.</param>
/// <param name="Glows">Whether they shine by themselves.</param>
/// <param name="IsLine">Whether they are the dark line around other pieces.</param>
public readonly record struct ModelSurfaceKind(string? Picture, bool Glows, bool IsLine);

/// <summary>A shape made of all pieces that look alike.</summary>
/// <param name="Kind">What makes them look alike.</param>
/// <param name="Shape">The shape, in its place in the world.</param>
public sealed record ModelSurface(ModelSurfaceKind Kind, MeshData Shape);

/// <summary>
/// Makes shapes from models. Many models can go into the same builder, for example everything that stands in a room, and then need only a few shapes on the
/// graphics card together.
/// </summary>
/// <remarks>
/// The dark line around a piece is the same piece a little larger and inside out. The card never draws the back of a shape, so only what looks out
/// behind the piece is seen.
/// </remarks>
/// <param name="usualLine">How wide the dark line around a piece is when its model does not say it.</param>
/// <param name="lineColor">Its color.</param>
/// <param name="tilesPerPicture">How many tiles wide and high one picture is.</param>
public sealed class ModelBuilder(float usualLine, Color lineColor, float tilesPerPicture)
{
    private const int SidesOfRound = 14;
    private const int SidesOfBall = 18;
    private const int RowsOfBall = 9;

    /// <summary>Near the ground, things are a little darker. That puts them onto the ground instead of above it.</summary>
    private const float DarkBelow = 0.45f;
    private const float DarknessAtGround = 0.38f;

    private readonly Dictionary<ModelSurfaceKind, (List<MeshVertex> Vertices, List<int> Indices)> surfaces = [];

    /// <summary>Adds a model.</summary>
    /// <param name="model">The model.</param>
    /// <param name="place">Where the middle of its lower side is in the world.</param>
    /// <param name="degrees">How far it is turned to the left, seen from above.</param>
    /// <param name="size">How large it is. 1 is as large as in its file.</param>
    public void Add(PieceModel model, Vector3 place, float degrees = 0f, float size = 1f)
    {
        ArgumentNullException.ThrowIfNull(model);
        Matrix4x4 placing = Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(float.DegreesToRadians(degrees)) * Matrix4x4.CreateTranslation(place);
        float line = model.Line ?? usualLine;

        foreach (ModelPiece piece in model.Pieces)
        {
            bool glows = piece.Glows == true;
            Add(piece, 0f, new ModelSurfaceKind(piece.Picture, glows, IsLine: false), placing);

            if (line > 0f)
            {
                Add(piece, line, new ModelSurfaceKind(null, Glows: false, IsLine: true), placing);
            }
        }
    }

    /// <summary>Gives one shape for each kind of surface.</summary>
    /// <returns>The shapes. A <see cref="ModelShelf"/> puts them onto the graphics card.</returns>
    public IReadOnlyList<ModelSurface> Create()
    {
        return [.. surfaces.Select(surface => new ModelSurface(surface.Key, new MeshData([.. surface.Value.Vertices], [.. surface.Value.Indices])))];
    }

    private void Add(ModelPiece piece, float line, ModelSurfaceKind kind, in Matrix4x4 placing)
    {
        if (!surfaces.TryGetValue(kind, out (List<MeshVertex> Vertices, List<int> Indices) surface))
        {
            surface = ([], []);
            surfaces.Add(kind, surface);
        }

        Vector3 size = new Vector3(piece.Size[0], piece.Size[1], piece.Size[2]) + new Vector3(line * 2f);
        PieceWriter writer = new(surface.Vertices, surface.Indices)
        {
            Placing = CreateTurn(piece) * Matrix4x4.CreateTranslation(piece.At[0], piece.At[1], -piece.At[2]) * placing,
            Color = kind.IsLine ? lineColor : piece.Color,
            TilesPerPicture = tilesPerPicture,
            IsInsideOut = kind.IsLine,
            GroundDarkness = kind.IsLine || kind.Glows ? 0f : DarknessAtGround,
            Below = line,
            Ground = placing.Translation.Y,
        };

        switch (piece.Shape)
        {
            case PieceShape.Ball:
                AddBall(writer, size);
                break;

            case PieceShape.Roof:
                AddRoof(writer, size);
                break;

            case PieceShape.Round:
                AddRound(writer, size, piece.TopShare ?? 1f);
                break;

            default:
                AddBox(writer, size, piece.TopShare ?? 1f);
                break;
        }
    }

    private static Matrix4x4 CreateTurn(ModelPiece piece)
    {
        return piece.Turned is IReadOnlyList<float> turned
            ? Matrix4x4.CreateFromYawPitchRoll(
                float.DegreesToRadians(turned[1]), -float.DegreesToRadians(turned[0]), float.DegreesToRadians(turned[2]))
            : Matrix4x4.Identity;
    }

    /// <summary>Each side has corners of its own, so that the light makes it flat.</summary>
    private static void AddBox(PieceWriter writer, Vector3 size, float topShare)
    {
        Vector3 half = size / 2f;
        Vector3 top = half * topShare;
        ReadOnlySpan<Vector2> around = [new(-1f, 1f), new(1f, 1f), new(1f, -1f), new(-1f, -1f)];
        Span<Vector3> upper = stackalloc Vector3[4];
        Span<Vector3> lower = stackalloc Vector3[4];

        for (int corner = 0; corner < around.Length; corner++)
        {
            lower[corner] = new Vector3(around[corner].X * half.X, 0f, around[corner].Y * half.Z);
            upper[corner] = new Vector3(around[corner].X * top.X, size.Y, around[corner].Y * top.Z);
        }

        for (int side = 0; side < around.Length; side++)
        {
            int next = (side + 1) % around.Length;
            writer.AddSide([lower[side], lower[next], upper[next], upper[side]]);
        }

        if (topShare > 0f)
        {
            writer.AddSide([upper[0], upper[1], upper[2], upper[3]]);
        }

        writer.AddSide([lower[3], lower[2], lower[1], lower[0]]);
    }

    private static void AddRoof(PieceWriter writer, Vector3 size)
    {
        Vector3 half = size / 2f;
        Vector3 frontLeft = new(-half.X, 0f, half.Z);
        Vector3 frontRight = new(half.X, 0f, half.Z);
        Vector3 backLeft = new(-half.X, 0f, -half.Z);
        Vector3 backRight = new(half.X, 0f, -half.Z);
        Vector3 ridgeLeft = new(-half.X, size.Y, 0f);
        Vector3 ridgeRight = new(half.X, size.Y, 0f);
        writer.AddSide([frontLeft, frontRight, ridgeRight, ridgeLeft]);
        writer.AddSide([backRight, backLeft, ridgeLeft, ridgeRight]);
        writer.AddSide([frontRight, backRight, ridgeRight]);
        writer.AddSide([backLeft, frontLeft, ridgeLeft]);
        writer.AddSide([backLeft, backRight, frontRight, frontLeft]);
    }

    /// <summary>The sides share their corners, so that the light makes them round.</summary>
    private static void AddRound(PieceWriter writer, Vector3 size, float topShare)
    {
        Vector3 half = size / 2f;
        Span<Vector3> upper = stackalloc Vector3[SidesOfRound];
        Span<Vector3> lower = stackalloc Vector3[SidesOfRound];
        writer.BeginGrid(SidesOfRound + 1);

        for (int row = 0; row < 2; row++)
        {
            for (int side = 0; side <= SidesOfRound; side++)
            {
                (float sine, float cosine) = FindAround(side, SidesOfRound);
                float share = row == 0 ? 1f : MathF.Max(topShare, 0.001f);
                Vector3 corner = new(sine * half.X * share, row * size.Y, cosine * half.Z * share);
                float along = side * MathF.PI * MathF.Max(size.X, size.Z) / SidesOfRound;
                writer.AddToGrid(corner, new Vector2(along, -corner.Y));

                if (side < SidesOfRound)
                {
                    (row == 0 ? lower : upper)[side] = corner;
                }
            }
        }

        writer.EndGrid();

        if (topShare > 0f)
        {
            writer.AddSide(upper);
        }

        lower.Reverse();
        writer.AddSide(lower);
    }

    private static void AddBall(PieceWriter writer, Vector3 size)
    {
        Vector3 half = size / 2f;
        writer.BeginGrid(SidesOfBall + 1);

        for (int row = 0; row <= RowsOfBall; row++)
        {
            (float around, float up) = MathF.SinCos((1f - ((float)row / RowsOfBall)) * MathF.PI);

            for (int side = 0; side <= SidesOfBall; side++)
            {
                (float sine, float cosine) = FindAround(side, SidesOfBall);
                Vector3 corner = new Vector3(sine * around, 1f + up, cosine * around) * half;
                writer.AddToGrid(corner, new Vector2(side * MathF.PI * size.X / SidesOfBall, -corner.Y));
            }
        }

        writer.EndGrid();
    }

    /// <summary>The first side is at the back, because the light shows a faint seam where the last one meets it.</summary>
    private static (float Sine, float Cosine) FindAround(int side, int sides)
    {
        return MathF.SinCos((side % sides * MathF.Tau / sides) + MathF.PI);
    }

    /// <summary>Writes the corners of one piece.</summary>
    private sealed class PieceWriter(List<MeshVertex> vertices, List<int> indices)
    {
        private int gridStart;
        private int gridWidth;

        public required Matrix4x4 Placing { get; init; }

        public required Color Color { get; init; }

        public required float TilesPerPicture { get; init; }

        public required bool IsInsideOut { get; init; }

        public required float GroundDarkness { get; init; }

        /// <summary>How far the lower side is below that of the piece, because the piece is larger for its line.</summary>
        public required float Below { get; init; }

        public required float Ground { get; init; }

        /// <summary>Adds a flat side. Seen from outside, its corners go counterclockwise.</summary>
        public void AddSide(ReadOnlySpan<Vector3> corners)
        {
            Vector3 outward = Vector3.Normalize(Vector3.Cross(corners[1] - corners[0], corners[2] - corners[0]));

            // The picture stands upright on a side, and lies like on the ground on something level.
            Vector3 toRight = MathF.Abs(outward.Y) > 0.99f ? Vector3.UnitX : Vector3.Normalize(Vector3.Cross(Vector3.UnitY, outward));
            Vector3 down = Vector3.Cross(toRight, outward);
            int first = vertices.Count;

            foreach (Vector3 corner in corners)
            {
                AddCorner(corner, new Vector2(Vector3.Dot(corner, toRight), Vector3.Dot(corner, down)));
            }

            for (int corner = 2; corner < corners.Length; corner++)
            {
                AddTriangle(first, first + corner - 1, first + corner);
            }
        }

        /// <summary>Begins a round surface, whose corners come in rows from below.</summary>
        public void BeginGrid(int width)
        {
            gridStart = vertices.Count;
            gridWidth = width;
        }

        public void AddToGrid(Vector3 corner, Vector2 onPicture)
        {
            AddCorner(corner, onPicture);
        }

        public void EndGrid()
        {
            int rows = (vertices.Count - gridStart) / gridWidth;

            for (int row = 0; row < rows - 1; row++)
            {
                for (int side = 0; side < gridWidth - 1; side++)
                {
                    int lower = gridStart + (row * gridWidth) + side;
                    int upper = lower + gridWidth;
                    AddTriangle(lower, lower + 1, upper + 1);
                    AddTriangle(lower, upper + 1, upper);
                }
            }
        }

        private void AddCorner(Vector3 corner, Vector2 onPicture)
        {
            Vector3 place = Vector3.Transform(corner - (Vector3.UnitY * Below), Placing);
            float closeness = Math.Clamp(1f - ((place.Y - Ground) / DarkBelow), 0f, 1f);
            float brightness = 1f - (GroundDarkness * closeness * closeness);
            Color color = new(Color.Red * brightness, Color.Green * brightness, Color.Blue * brightness);
            vertices.Add(new MeshVertex(place, onPicture / TilesPerPicture, color));
        }

        private void AddTriangle(int first, int second, int third)
        {
            // At the tip of a ball, a triangle has no size and would confuse the light.
            if (Vector3.Cross(vertices[second].Position - vertices[first].Position, vertices[third].Position - vertices[first].Position).LengthSquared() > 1e-14f)
            {
                indices.AddRange(IsInsideOut ? [first, third, second] : [first, second, third]);
            }
        }
    }
}
