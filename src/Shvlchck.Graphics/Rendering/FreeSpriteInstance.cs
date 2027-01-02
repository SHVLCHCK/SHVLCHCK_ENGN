// 270102_code
// 270102_documentation
using System.Numerics;
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>A sprite that is turned in any direction or has sharp edges, for FreeSprite.vert.hlsl. The fields are in the same order there.</summary>
/// <remarks>It is larger than a <see cref="SpriteInstance"/>, so ordinary sprites do not have to carry what only these need.</remarks>
[StructLayout(LayoutKind.Sequential)]
internal struct FreeSpriteInstance
{
    public Vector3 Center;

    /// <summary>The way from its left to its right edge.</summary>
    public Vector3 Right;

    /// <summary>The way from its lower to its upper edge.</summary>
    public Vector3 Up;

    /// <summary>Left, top, right and bottom on the texture, as parts of it.</summary>
    public Vector4 TextureArea;

    public PackedColor Tint;

    public PackedColor Outline;

    /// <summary>
    /// How many pixels of the texture the distances from the edge reach, or 0 for an ordinary picture, and how many pixels wide the outline is.
    /// </summary>
    public Vector2 Edge;

    public Glow Glow;

    /// <summary>Whether a sprite has to be drawn in this way.</summary>
    public static bool IsNeededFor(in Sprite sprite)
    {
        return sprite.Turn is not null || sprite.Outline is not null || sprite.Sheet?.HasSharpEdges == true;
    }

    /// <summary>Checks a sprite and prepares it.</summary>
    /// <exception cref="ArgumentException">Thrown when the sprite wants something that is only for ordinary sprites, or has an impossible number.</exception>
    public static FreeSpriteInstance Create(in Sprite sprite)
    {
        ThrowIfImpossible(sprite);
        SpriteInstance plain = SpriteInstance.Create(sprite with { Turn = null, Outline = null });
        return Create(sprite, plain);
    }

    /// <param name="sprite">The sprite, which was checked already.</param>
    /// <param name="plain">Its place, size and part of the texture, which may be cut off at an area of the screen.</param>
    public static FreeSpriteInstance Create(in Sprite sprite, in SpriteInstance plain)
    {
        Quaternion turn = sprite.Turn is Quaternion free ? Quaternion.Normalize(free) : Quaternion.Identity;
        Quaternion whole = plain.Rotation == 0f ? turn : turn * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, plain.Rotation);
        PixelRegion region = sprite.Region ?? new PixelRegion(0, 0, sprite.Sheet.Texture.Width, sprite.Sheet.Texture.Height);
        float outline = sprite.Outline is null ? 0f : MathF.Min(sprite.OutlineWidth * region.Height, sprite.Sheet.EdgeReach - 1f);

        return new FreeSpriteInstance
        {
            Center = plain.Center,
            Right = Vector3.Transform(new Vector3(plain.Size.X, 0f, 0f), whole),
            Up = Vector3.Transform(new Vector3(0f, plain.Size.Y, 0f), whole),
            TextureArea = plain.TextureArea,
            Tint = plain.Tint,
            Outline = PackedColor.From(sprite.Outline ?? sprite.Tint),
            Edge = new Vector2(sprite.Sheet.EdgeReach, outline),
            Glow = sprite.Glow,
        };
    }

    /// <exception cref="ArgumentException">Thrown when the sprite wants something that is only for ordinary sprites, or has an impossible number.</exception>
    public static void ThrowIfImpossible(in Sprite sprite)
    {
        if (sprite.IsLit || sprite.PartOf is not null || sprite.Facing != SpriteFacing.Front)
        {
            throw new ArgumentException(
                "A sprite with a Turn, an Outline or sharp edges cannot be lit, be a part of a figure or have a Facing. Leave those out.",
                nameof(sprite));
        }

        if (sprite.Turn is Quaternion turn)
        {
            NumberCheck.ThrowIfNotRotation(turn, nameof(sprite.Turn));
        }

        if (sprite.Outline is not null && sprite.Sheet?.HasSharpEdges != true)
        {
            throw new ArgumentException(
                "Only sharp shapes can have an outline, which are the signs of a SignSheet and the letters of Font.LoadSharp.", nameof(sprite));
        }

        NumberCheck.ThrowIfNotPart(sprite.OutlineWidth, nameof(sprite.OutlineWidth));
    }
}
