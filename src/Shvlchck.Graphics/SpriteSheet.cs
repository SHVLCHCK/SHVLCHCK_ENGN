// 270102_code
// 270102_documentation
namespace Shvlchck.Graphics;

/// <summary>A texture with one or more sprites on it, and the scale at which they are drawn.</summary>
public sealed class SpriteSheet
{
    /// <summary>Creates a sheet.</summary>
    /// <param name="texture">The texture with the sprites on it.</param>
    /// <param name="pixelsPerUnit">How many pixels of the texture are as wide as one unit of the world.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="pixelsPerUnit"/> is not an ordinary number above 0.
    /// </exception>
    public SpriteSheet(Texture texture, float pixelsPerUnit)
    {
        ArgumentNullException.ThrowIfNull(texture);
        NumberCheck.ThrowIfNotAboveZero(pixelsPerUnit, nameof(pixelsPerUnit));

        Texture = texture;
        PixelsPerUnit = pixelsPerUnit;
    }

    private SpriteSheet(Texture texture, float pixelsPerUnit, int edgeReach)
        : this(texture, pixelsPerUnit)
    {
        EdgeReach = edgeReach;
    }

    /// <summary>Gets the texture with the sprites on it.</summary>
    public Texture Texture { get; }

    /// <summary>Gets how many pixels of the texture are as wide as one unit of the world.</summary>
    public float PixelsPerUnit { get; }

    /// <summary>
    /// Gets whether its shapes stay sharp at every size and can have an outline. That is so for a <see cref="SignSheet"/> and for the letters of
    /// <see cref="Font.LoadSharp"/>.
    /// </summary>
    public bool HasSharpEdges => EdgeReach > 0;

    /// <summary>How many pixels from an edge the texture knows the distance, or 0 for a texture with an ordinary picture.</summary>
    internal int EdgeReach { get; }

    /// <summary>Makes a sheet whose texture has the distances from the edges in its alpha, from <see cref="Fonts.EdgeDistances"/>.</summary>
    internal static SpriteSheet CreateSharp(Texture texture, float pixelsPerUnit, int edgeReach)
    {
        return new SpriteSheet(texture, pixelsPerUnit, edgeReach);
    }
}
