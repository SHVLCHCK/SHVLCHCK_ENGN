// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>
/// A painting with depth: what is near moves more than what is far when the view moves, clouds drift, water falls, fog lies between the things, and lights
/// breathe. Draw it with <see cref="Frame.Draw(in DeepPicture)"/>.
/// </summary>
/// <remarks>
/// It needs two pictures. One is the painting. The other is its guide, which can be much smaller: red says how near each place is, green how much the
/// clouds drift there, and blue where water falls. Black means far away and still.<br/>
/// To put something into the painting, such as a moon behind a tower, draw the picture twice: first with a <see cref="To"/> that is the depth of the moon,
/// then the moon, and then the picture again with a <see cref="From"/> that is the same depth. Only what is nearer covers the moon.<br/>
/// It does not take the light of the world, and the haze does not change it.
/// </remarks>
/// <param name="Texture">The painting. Load it with <see cref="TextureFilter.Smooth"/> and a few smaller copies.</param>
/// <param name="Guide">What the shader has to know about each place of it. Load it with <see cref="TextureFilter.Smooth"/>.</param>
/// <param name="Size">How wide and high it is, in units of the world.</param>
public readonly record struct DeepPicture(Texture Texture, Texture Guide, Vector2 Size)
{
    /// <summary>The farthest that <see cref="Shift"/> can be to each side, in heights of the picture.</summary>
    public const float MostShift = 0.1f;

    /// <summary>Gets where its center is.</summary>
    public Vector3 Position { get; init; }

    /// <summary>Gets a color that everything in it is multiplied by. Its alpha makes it see-through.</summary>
    public Color Tint { get; init; } = Color.White;

    /// <summary>Gets the draw layer.</summary>
    public int Layer { get; init; }

    /// <summary>Gets what moves in it. Without this, only the depth is there.</summary>
    public DeepPictureLook? Look { get; init; }

    /// <summary>
    /// Gets how far the nearest things are moved against the farthest ones, to the right and up, in heights of the picture. It can be 0.1 at most. About 0.01
    /// looks like a small step to the side.
    /// </summary>
    public Vector2 Shift { get; init; }

    /// <summary>Gets the depth from which on one sees the painting, from 0 for all of it to 1 for nothing. The edge of what one sees is soft.</summary>
    public float From { get; init; }

    /// <summary>Gets the depth up to which its fog lies, from 0 to 1. Fog that is nearer belongs to the next part.</summary>
    public float To { get; init; } = 1f;

    /// <summary>Gets how much time went by, in seconds.</summary>
    public float Seconds { get; init; }

    /// <summary>Gets whether only the lights breathe, slowly and without flashes, for players who do not want much to move.</summary>
    public bool IsCalm { get; init; }

    /// <summary>Gets how bright its lights are by themselves. More than 1 counts only in a picture with <see cref="BrightLight"/>.</summary>
    public float Brightness { get; init; } = 1f;

    /// <summary>Gets how strong the soft light around its lights is, from 0 to 1. It needs <see cref="WorldEffects"/> or <see cref="BrightLight"/>.</summary>
    public float Halo { get; init; }

    /// <summary>Finds where a place of the painting is in the world now, for something that belongs to it, such as sparks above a fire.</summary>
    /// <param name="place">The place in the painting, from (0, 0) for its upper left corner to (1, 1) for its lower right one.</param>
    /// <param name="depth">How near it is, from 0 to 1.</param>
    /// <returns>The place in the world.</returns>
    public Vector3 FindPlace(Vector2 place, float depth)
    {
        Vector2 shift = IsCalm ? default : Shift * (depth - (Look?.Still ?? 0f)) * Size.Y;
        return Position + new Vector3(((place.X - 0.5f) * Size.X) + shift.X, ((0.5f - place.Y) * Size.Y) + shift.Y, 0f);
    }

    internal void ThrowIfImpossible()
    {
        if (Texture is null || Guide is null)
        {
            throw new ArgumentException("The deep picture needs two textures. Create it with new DeepPicture(texture, guide, size).", nameof(Texture));
        }

        NumberCheck.ThrowIfNotFinite(Size, nameof(Size));
        NumberCheck.ThrowIfNotAboveZero(Size.X, nameof(Size));
        NumberCheck.ThrowIfNotAboveZero(Size.Y, nameof(Size));
        NumberCheck.ThrowIfNotFinite(Position, nameof(Position));
        NumberCheck.ThrowIfNotFinite(Seconds, nameof(Seconds));
        NumberCheck.ThrowIfOutside(Shift.X, -MostShift, MostShift, nameof(Shift));
        NumberCheck.ThrowIfOutside(Shift.Y, -MostShift, MostShift, nameof(Shift));
        NumberCheck.ThrowIfNotPart(From, nameof(From));
        NumberCheck.ThrowIfNotPart(To, nameof(To));
        NumberCheck.ThrowIfNotPart(Halo, nameof(Halo));
        BrightLight.ThrowIfNotBrightness(Brightness, nameof(Brightness));
        Look?.ThrowIfImpossible();
    }
}
