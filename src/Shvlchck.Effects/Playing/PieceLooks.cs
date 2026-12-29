// 261229_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Effects;

/// <summary>Makes the pieces of effects: small meshes for 3D, and pictures for 2D and for pixel art.</summary>
/// <remarks>
/// A turned picture would not keep to whole pixels. So pixel art has a picture for each of <see cref="Turns"/> ways that a piece can lie, and for
/// each size from 1 to <see cref="LargestPixels"/> pixels. The other styles have one large picture for each piece.
/// </remarks>
internal sealed class PieceLooks
{
    public const int LargestPixels = 16;

    /// <summary>In so many ways a piece of pixel art can lie.</summary>
    public const int Turns = 8;

    private const int CellSize = 64;
    private const int Margin = 2;

    /// <summary>The forms that have pictures. A crystal is too long for them, so a formula of the graphics library paints it.</summary>
    private static readonly PieceForm[] Forms = [.. Enum.GetValues<PieceForm>().Where(form => form is not (PieceForm.Crystal or PieceForm.Own))];

    private readonly SpriteSheet sheet;
    private readonly bool isPixelArt;
    private readonly Mesh[] meshes;
    private readonly Texture white;

    public PieceLooks(GraphicsDevice graphics, ArtStyle style)
    {
        isPixelArt = style.Edges == StyleEdges.Pixels;
        Texture texture = graphics.CreateTexture(
            isPixelArt ? PaintPixelArt() : PaintLarge(style),
            isPixelArt ? TextureFilter.Pixelated : TextureFilter.Smooth,
            smallerCopies: isPixelArt ? 0 : 4);
        sheet = new SpriteSheet(texture, pixelsPerUnit: 1f);
        Image pixel = new(1, 1);
        pixel.SetPixel(0, 0, Color.White);
        white = graphics.CreateTexture(pixel);
        meshes = [.. Enum.GetValues<PieceForm>().Where(form => form != PieceForm.Own).Select(form => graphics.CreateMesh(CreateMesh(form)))];
    }

    public SpriteSheet Sheet => sheet;

    /// <summary>Gives a mesh that is about 1 unit long. A crystal stands on its place, and the others are around it.</summary>
    public MeshInstance GetMesh(PieceForm form)
    {
        return new MeshInstance(meshes[(int)form], white);
    }

    /// <summary>Gives the picture of a piece.</summary>
    /// <param name="form">The piece.</param>
    /// <param name="turn">How far it is turned, in radians. Only pixel art looks at it.</param>
    /// <param name="pixels">How many pixels of the art it is long. Only pixel art looks at it.</param>
    public PixelRegion GetRegion(PieceForm form, float turn, int pixels)
    {
        if (!isPixelArt)
        {
            return new PixelRegion(((int)form * CellSize) + Margin, Margin, CellSize - (2 * Margin), CellSize - (2 * Margin));
        }

        int size = Math.Clamp(pixels, 1, LargestPixels);
        int way = (int)MathF.Round(turn / MathF.Tau * Turns) % Turns;
        int row = ((int)form * Turns) + (way < 0 ? way + Turns : way);
        return new PixelRegion((size - 1) * LargestPixels, row * LargestPixels, size, size);
    }

    internal static Image PaintLarge(ArtStyle style)
    {
        // A plank is so thin that a line as wide as that of a stone would cover all of it.
        const float WidestLineOnPlank = 0.07f;
        const float PixelWidth = 2f / CellSize;
        Image image = new(CellSize * Forms.Length, CellSize);
        float outline = (style.Outline ?? 0f) * 1.4f;

        foreach (PieceForm form in Forms)
        {
            float line = form == PieceForm.Plank ? MathF.Min(outline, WidestLineOnPlank) : outline;

            for (int y = Margin; y < CellSize - Margin; y++)
            {
                for (int x = Margin; x < CellSize - Margin; x++)
                {
                    Vector2 place = new Vector2(x + 0.5f - (CellSize / 2f), (CellSize / 2f) - y - 0.5f) / ((CellSize / 2f) - Margin);
                    float inside = GetDepth(form, place);
                    float light = line == 0f ? 1f : Math.Clamp((inside - line) / PixelWidth, 0f, 1f);
                    float shade = GetShade(form, place) * light;
                    image.SetPixel(((int)form * CellSize) + x, y, new Color(shade, shade, shade, Math.Clamp(inside / PixelWidth, 0f, 1f)));
                }
            }
        }

        return image;
    }

    internal static Image PaintPixelArt()
    {
        Image image = new(LargestPixels * LargestPixels, LargestPixels * Turns * Forms.Length);

        foreach (PieceForm form in Forms)
        {
            for (int way = 0; way < Turns; way++)
            {
                for (int size = 1; size <= LargestPixels; size++)
                {
                    PaintPixels(image, form, way, size);
                }
            }
        }

        return image;
    }

    private static void PaintPixels(Image image, PieceForm form, int way, int size)
    {
        Matrix3x2 turnBack = Matrix3x2.CreateRotation(-way * MathF.Tau / Turns);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 seen = new Vector2(x + 0.5f - (size / 2f), (size / 2f) - y - 0.5f) / (size / 2f);
                Vector2 place = Vector2.Transform(seen, turnBack);

                // Such small ones cannot have a shape, and holes in them would look like mistakes.
                bool isInside = size <= 2 || GetDepth(form, place) > -0.5f / size;

                // The light comes from above, whatever way the piece lies.
                float shade = seen.Y > 0.25f ? 1f : seen.Y > -0.35f ? 0.8f : 0.6f;
                image.SetPixel(
                    ((size - 1) * LargestPixels) + x,
                    ((((int)form * Turns) + way) * LargestPixels) + y,
                    new Color(shade, shade, shade, isInside ? 1f : 0f));
            }
        }
    }

    /// <summary>Gives how far inside a piece a point is, and below 0 outside. Its place goes from -1 to 1.</summary>
    private static float GetDepth(PieceForm form, Vector2 place)
    {
        return form switch
        {
            PieceForm.Shard => MathF.Min(
                MathF.Min((place.X * 0.2f) + (place.Y * -0.98f) + 0.45f, (place.X * -0.75f) + (place.Y * 0.66f) + 0.5f),
                (place.X * 0.45f) + (place.Y * 0.89f) + 0.4f),
            PieceForm.Plank => MathF.Min(0.96f - MathF.Abs(place.X), 0.2f - MathF.Abs(place.Y)),
            PieceForm.Ball => 0.96f - place.Length(),
            _ => GetDepthInStone(place),
        };
    }

    /// <summary>A stone is what is inside six straight sides at uneven distances.</summary>
    private static float GetDepthInStone(Vector2 place)
    {
        ReadOnlySpan<float> distances = [0.92f, 0.78f, 0.88f, 0.7f, 0.94f, 0.76f];
        float inside = float.PositiveInfinity;

        for (int side = 0; side < distances.Length; side++)
        {
            (float sine, float cosine) = MathF.SinCos((side + 0.3f) * MathF.Tau / distances.Length);
            inside = MathF.Min(inside, distances[side] - ((place.X * cosine) + (place.Y * sine)));
        }

        return inside;
    }

    private static float GetShade(PieceForm form, Vector2 place)
    {
        return form switch
        {
            PieceForm.Ball => Math.Clamp(0.78f + (Vector2.Dot(place, new Vector2(-0.2f, 0.3f)) * 0.7f), 0.5f, 1f),
            PieceForm.Plank => place.Y > 0.05f ? 1f : 0.78f,
            _ => place.Y > (place.X * 0.5f) + 0.1f ? 1f : place.X < 0.1f ? 0.82f : 0.64f,
        };
    }

    private static MeshData CreateMesh(PieceForm form)
    {
        return form switch
        {
            PieceForm.Ball => MeshData.CreateBall(0.5f, sides: 16),
            PieceForm.Plank => MeshData.CreateBox(new Vector3(1f, 0.1f, 0.22f)),
            PieceForm.Crystal => CreateCrystal(),
            PieceForm.Shard => CreateFlatSided(
                [new(-0.5f, -0.1f, 0f), new(0.5f, 0.05f, 0f), new(-0.05f, 0.35f, 0.02f), new(0f, 0.05f, 0.07f), new(0f, 0.05f, -0.07f)],
                [0, 1, 3, 1, 2, 3, 2, 0, 3, 1, 0, 4, 2, 1, 4, 0, 2, 4]),
            _ => CreateFlatSided(
                [new(0f, 0.42f, 0.06f), new(0.44f, 0.08f, -0.05f), new(0.04f, 0.02f, 0.46f), new(-0.42f, -0.05f, 0.04f), new(-0.03f, 0.06f, -0.44f), new(0.05f, -0.38f, 0f)],
                [0, 2, 1, 0, 1, 4, 0, 4, 3, 0, 3, 2, 5, 1, 2, 5, 4, 1, 5, 3, 4, 5, 2, 3]),
        };
    }

    /// <summary>Makes a column with six sides that gets a little wider, and then has a point that is not quite in the middle.</summary>
    private static MeshData CreateCrystal()
    {
        const int Sides = 6;
        const float WidthBelow = 0.13f;
        const float WidthAbove = 0.17f;
        const float BeginOfPoint = 0.68f;
        List<Vector3> corners = [new Vector3(0.03f, 1f, -0.02f)];
        List<int> triangles = [];

        for (int side = 0; side < Sides; side++)
        {
            (float sine, float cosine) = MathF.SinCos(side * MathF.Tau / Sides);

            // The shoulders are not all at the same height, as in a real crystal.
            float height = BeginOfPoint + (side % 2 == 0 ? 0.05f : -0.04f);
            corners.Add(new Vector3(cosine * WidthBelow, 0f, sine * WidthBelow));
            corners.Add(new Vector3(cosine * WidthAbove, height, sine * WidthAbove));
        }

        for (int side = 0; side < Sides; side++)
        {
            int below = 1 + (side * 2);
            int nextBelow = 1 + ((side + 1) % Sides * 2);
            triangles.AddRange([below, below + 1, nextBelow + 1, below, nextBelow + 1, nextBelow, below + 1, 0, nextBelow + 1]);
        }

        return CreateFlatSided([.. corners], [.. triangles]);
    }

    /// <summary>Makes a mesh whose triangles are all flat, so that each has a light of its own.</summary>
    private static MeshData CreateFlatSided(ReadOnlySpan<Vector3> corners, ReadOnlySpan<int> triangles)
    {
        MeshVertex[] vertices = new MeshVertex[triangles.Length];

        for (int index = 0; index < triangles.Length; index++)
        {
            vertices[index] = new MeshVertex(corners[triangles[index]], new Vector2(0.5f), Color.White);
        }

        return new MeshData(vertices, [.. Enumerable.Range(0, triangles.Length)]);
    }
}
