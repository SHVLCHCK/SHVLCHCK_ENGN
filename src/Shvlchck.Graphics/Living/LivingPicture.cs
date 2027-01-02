// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Graphics.Rendering;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>
/// A painted picture that moves a little by itself, such as on a card, behind a title or as a portrait. Draw it with
/// <see cref="Frame.Draw(in LivingPicture)"/>. <see cref="LivingPictures"/> makes it from a data file.
/// </summary>
/// <remarks>
/// It is a flat rectangle that can be turned in every direction. Nothing of it is ever outside its edges, and nobody sees what is beside the picture on
/// its texture. It does not take the light of the world, and the haze does not change it. Something solid in front of it hides it.<br/>
/// A picture that is less than about 50 pixels high on the screen shows only its view, its glow and its shine, because nobody would see the rest.
/// </remarks>
/// <param name="Texture">The picture. Load it with <see cref="TextureFilter.Smooth"/> and a few smaller copies, or it glitters while it moves.</param>
/// <param name="Size">How wide and high it is, in units of the world.</param>
public readonly record struct LivingPicture(Texture Texture, Vector2 Size)
{
    /// <summary>Gets where its center is.</summary>
    public Vector3 Position { get; init; }

    /// <summary>Gets how it is turned. Without this, it faces the positive Z direction. From behind, one sees it mirrored.</summary>
    public Quaternion Rotation { get; init; } = Quaternion.Identity;

    /// <summary>Gets which part of the texture it is, or null for all of it.</summary>
    public PixelRegion? Region { get; init; }

    /// <summary>Gets a color that everything in it is multiplied by. Its alpha makes it see-through.</summary>
    public Color Tint { get; init; } = Color.White;

    /// <summary>Gets the draw layer.</summary>
    public int Layer { get; init; }

    /// <summary>Gets what moves in it. Without this, nothing does.</summary>
    public LivingPictureLook? Look { get; init; }

    /// <summary>Gets the light that sweeps over it, or null for none.</summary>
    public LivingShine? Shine { get; init; }

    /// <summary>Gets the places that glow, or null for none. There can be four.</summary>
    public IReadOnlyList<LivingEye>? Eyes { get; init; }

    /// <summary>Gets how much time went by, in seconds.</summary>
    public float Seconds { get; init; }

    /// <summary>Gets a number from 0 to 1. Pictures with different numbers never move in step.</summary>
    public float Seed { get; init; }

    /// <summary>Gets whether only the soft light breathes, for players who do not want much to move.</summary>
    public bool IsCalm { get; init; }

    /// <summary>Gets how bright sparks, eyes and the shine are by themselves. More than 1 counts only in a picture with <see cref="BrightLight"/>.</summary>
    public float Brightness { get; init; } = 1f;

    /// <summary>Gets how strong the soft light around them is, from 0 for none to 1. It needs <see cref="WorldEffects"/> or <see cref="BrightLight"/>.</summary>
    public float Halo { get; init; }

    /// <summary>
    /// Finds where the light of <see cref="Shine"/> lies now, also beside the picture, so that it can go on over what is around it, such as the frame of
    /// a card.
    /// </summary>
    /// <param name="reach">How far beyond the edges of the picture to look, in units of the world.</param>
    /// <returns>The band of light, or null when it is farther away or there is none.</returns>
    public LightBand? FindShine(float reach)
    {
        NumberCheck.ThrowIfBelowZero(reach, nameof(reach));

        if (Shine is not LivingShine shine || IsCalm)
        {
            return null;
        }

        float height = MathF.Abs(Size.Y);
        float place = LivingPictureUniforms.FindPlaceOfShine(shine, MathF.Abs(Size.X) / MathF.Max(height, 0.0001f), LivingPictureUniforms.FindTime(this));

        // The picture itself shows the light only between its own edges. The next one is on its way before the last one is far away.
        if (MathF.Abs(place) > LivingPictureUniforms.FindReachOfShine(shine, MathF.Abs(Size.X) / MathF.Max(height, 0.0001f)) + (reach / MathF.Max(height, 0.0001f)))
        {
            return null;
        }

        Quaternion rotation = Quaternion.Normalize(Rotation);
        Vector3 direction = Vector3.Transform(new Vector3(LivingPictureUniforms.ShineDirection, 0f), rotation);
        return new LightBand(Position + (direction * (place * height)), direction, shine.Width * height, shine.Color, shine.Strength);
    }

    internal void ThrowIfImpossible()
    {
        if (Texture is null)
        {
            throw new ArgumentException("The living picture has no texture. Create it with new LivingPicture(texture, size).", nameof(Texture));
        }

        NumberCheck.ThrowIfNotFinite(Size, nameof(Size));
        NumberCheck.ThrowIfNotFinite(Position, nameof(Position));
        NumberCheck.ThrowIfNotRotation(Rotation, nameof(Rotation));
        NumberCheck.ThrowIfNotFinite(Seconds, nameof(Seconds));
        NumberCheck.ThrowIfNotPart(Seed, nameof(Seed));
        NumberCheck.ThrowIfNotPart(Halo, nameof(Halo));
        BrightLight.ThrowIfNotBrightness(Brightness, nameof(Brightness));
        ThrowIfRegionIsOutside();
        Look?.ThrowIfImpossible();
        Shine?.ThrowIfImpossible();
        ThrowIfEyesAreImpossible();
    }

    private void ThrowIfRegionIsOutside()
    {
        if (Region is PixelRegion region && !region.IsInside(Texture.Width, Texture.Height))
        {
            throw new ArgumentException($"The region {region} reaches outside the {Texture.Width} by {Texture.Height} texture.", nameof(Region));
        }
    }

    private void ThrowIfEyesAreImpossible()
    {
        if (Eyes is null)
        {
            return;
        }

        if (Eyes.Count > LivingEye.MostEyes)
        {
            throw new ArgumentException($"The picture has {Eyes.Count} glowing eyes, but there can be at most {LivingEye.MostEyes}.", nameof(Eyes));
        }

        // Counting does not make garbage, as going through an interface would.
        for (int index = 0; index < Eyes.Count; index++)
        {
            Eyes[index].ThrowIfImpossible();
        }
    }
}
