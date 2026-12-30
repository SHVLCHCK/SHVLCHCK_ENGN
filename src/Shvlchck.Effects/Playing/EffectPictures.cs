// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Effects;

/// <summary>Paints the little pictures of all particles for one art style, side by side on one sheet.</summary>
/// <remarks>
/// Soft and hard pictures are large and get smaller when they are drawn. Pixel art would look wrong that way, so it has one picture for
/// each size from 1 to <see cref="LargestPixels"/> pixels.
/// </remarks>
internal sealed class EffectPictures
{
    /// <summary>The largest picture of pixel art. Larger things have larger pixels.</summary>
    public const int LargestPixels = 16;

    private const int CellSize = 64;

    /// <summary>Empty pixels around each picture, so that a smooth one never shows its neighbor.</summary>
    private const int Margin = 2;

    private static readonly int PictureCount = Enum.GetValues<ParticlePicture>().Length;

    private readonly SpriteSheet sheet;
    private readonly bool isPixelArt;

    public EffectPictures(GraphicsDevice graphics, ArtStyle style)
    {
        isPixelArt = style.Edges == StyleEdges.Pixels;
        Image image = isPixelArt ? PaintPixelArt() : PaintLarge(style);
        Texture texture = graphics.CreateTexture(image, isPixelArt ? TextureFilter.Pixelated : TextureFilter.Smooth, smallerCopies: isPixelArt ? 0 : 4);
        sheet = new SpriteSheet(texture, pixelsPerUnit: 1f);
    }

    public SpriteSheet Sheet => sheet;

    /// <summary>Gives where the picture is on the sheet.</summary>
    /// <param name="picture">What is wanted.</param>
    /// <param name="pixels">How many pixels of the art it is wide. Only pixel art looks at it.</param>
    public PixelRegion GetRegion(ParticlePicture picture, int pixels)
    {
        if (!isPixelArt)
        {
            return new PixelRegion(((int)picture * CellSize) + Margin, Margin, CellSize - (2 * Margin), CellSize - (2 * Margin));
        }

        int size = Math.Clamp(pixels, 1, LargestPixels);
        return new PixelRegion((size - 1) * LargestPixels, (int)picture * LargestPixels, size, size);
    }

    internal static Image PaintLarge(ArtStyle style)
    {
        Image image = new(CellSize * PictureCount, CellSize);

        for (int picture = 0; picture < PictureCount; picture++)
        {
            for (int y = Margin; y < CellSize - Margin; y++)
            {
                for (int x = Margin; x < CellSize - Margin; x++)
                {
                    Vector2 place = new Vector2(x + 0.5f - (CellSize / 2f), y + 0.5f - (CellSize / 2f)) / ((CellSize / 2f) - Margin);
                    image.SetPixel((picture * CellSize) + x, y, PaintPoint((ParticlePicture)picture, place, style));
                }
            }
        }

        return image;
    }

    internal static Image PaintPixelArt()
    {
        Image image = new(LargestPixels * LargestPixels, LargestPixels * PictureCount);

        for (int picture = 0; picture < PictureCount; picture++)
        {
            for (int size = 1; size <= LargestPixels; size++)
            {
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        Vector2 place = new Vector2(x + 0.5f - (size / 2f), y + 0.5f - (size / 2f)) / (size / 2f);
                        Color color = PaintPixel((ParticlePicture)picture, place, size);
                        image.SetPixel(((size - 1) * LargestPixels) + x, (picture * LargestPixels) + y, color);
                    }
                }
            }
        }

        return image;
    }

    /// <summary>Paints a point of a soft or hard picture. The place goes from -1 to 1.</summary>
    private static Color PaintPoint(ParticlePicture picture, Vector2 place, ArtStyle style)
    {
        const float PixelWidth = 2f / CellSize;
        float inside = GetDepth(picture, place);

        if (style.Edges == StyleEdges.Soft)
        {
            float softness = picture == ParticlePicture.Glow ? 1f : 0.16f;
            float solid = Math.Clamp(inside / softness, 0f, 1f);
            return Color.White with { Alpha = picture == ParticlePicture.Glow ? solid * solid : solid };
        }

        // The outline is black, which stays black in every color of a thing.
        float outline = picture == ParticlePicture.Glow ? 0f : (style.Outline ?? 0f) * 2f;
        float light = outline == 0f ? 1f : Math.Clamp((inside - outline) / PixelWidth, 0f, 1f);
        float shade = picture == ParticlePicture.Glow && inside < 0.35f ? 0.8f : 1f;
        return new Color(light * shade, light * shade, light * shade, Math.Clamp(inside / PixelWidth, 0f, 1f));
    }

    private static Color PaintPixel(ParticlePicture picture, Vector2 place, int size)
    {
        // Such small ones cannot have a shape, and holes in them would look like mistakes.
        if (size <= 2)
        {
            return Color.White;
        }

        float inside = GetDepth(picture, place * (1f - (0.6f / size)));

        if (inside < 0f)
        {
            return Color.White with { Alpha = 0f };
        }

        // The middle is solid and the rim is weaker, which is all that a glow needs in this style.
        return Color.White with { Alpha = picture == ParticlePicture.Glow && inside < 0.4f ? 0.45f : 1f };
    }

    /// <summary>Gives how far inside the shape a point is, from 0 at its edge to about 1 in its middle, and below 0 outside.</summary>
    private static float GetDepth(ParticlePicture picture, Vector2 place)
    {
        Vector2 side = Vector2.Abs(place);

        return picture switch
        {
            ParticlePicture.Square => 1f - MathF.Max(side.X, side.Y),
            // Its sides bend inward, so that only four points are left.
            ParticlePicture.Star => 1f - MathF.Pow(MathF.Pow(side.X, 0.6f) + MathF.Pow(side.Y, 0.6f), 1f / 0.6f),
            // Two circles that cover each other in part.
            ParticlePicture.Leaf => (1.25f - Vector2.Distance(new Vector2(place.X, side.Y), new Vector2(0f, -0.75f))) * 1.4f,
            ParticlePicture.Heart => GetDepthOfHeart(place),
            _ => 1f - place.Length(),
        };
    }

    /// <summary>Two round halves above, which come together in a point below.</summary>
    private static float GetDepthOfHeart(Vector2 place)
    {
        const float RoundRadius = 0.52f;
        // Down the picture is up here, so that the point of the heart is below.
        Vector2 side = new(MathF.Abs(place.X), -place.Y);
        Vector2 middleOfHalf = new(0.45f, 0.35f);
        Vector2 point = new(0f, -0.95f);
        float inRound = RoundRadius - Vector2.Distance(side, middleOfHalf);

        // Each side runs straight from the point to where it touches its round half.
        Vector2 touch = middleOfHalf + (new Vector2(0.77f, -0.64f) * RoundRadius);
        Vector2 along = Vector2.Normalize(touch - point);
        Vector2 outward = new(along.Y, -along.X);
        float inPoint = MathF.Min(-Vector2.Dot(side - point, outward), middleOfHalf.Y - side.Y);
        return MathF.Max(inRound, inPoint) * 2f;
    }
}
