// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>
/// Something flat with a raised edge, such as the metal frame of a card, a gem or a crest. Draw it with <see cref="Frame.Draw(in Relief)"/>.
/// </summary>
/// <remarks>
/// The graphics card draws it from numbers, so it needs no picture and is sharp at every size. Light plays on it when it is tilted and when
/// <see cref="LightPlace"/> moves. It does not take the light of the world, and the haze does not change it. Something solid in front of it hides it.<br/>
/// Draw things that belong together, such as all parts of a card, between <see cref="Frame.BeginTogether"/> and <see cref="Frame.EndTogether"/>.
/// </remarks>
/// <param name="Look">What it is made of and what form it has.</param>
/// <param name="Size">How wide and high it is, in units of the world.</param>
public readonly record struct Relief(ReliefLook Look, Vector2 Size)
{
    /// <summary>Gets where its center is.</summary>
    public Vector3 Position { get; init; }

    /// <summary>Gets how it is turned. Without this, it faces the positive Z direction.</summary>
    public Quaternion Rotation { get; init; } = Quaternion.Identity;

    /// <summary>Gets how many units of the world one unit of the <see cref="Look"/> is.</summary>
    public float Scale { get; init; } = 1f;

    /// <summary>Gets its color.</summary>
    public Color Color { get; init; } = Color.White;

    /// <summary>Gets the color of its pattern, or the dark part of a gem.</summary>
    public Color SecondColor { get; init; } = Color.Black;

    /// <summary>Gets the color in which its pattern glows.</summary>
    public Color GlowColor { get; init; } = Color.White;

    /// <summary>Gets the signs that <see cref="Sign"/> is one of.</summary>
    public SignSheet? Signs { get; init; }

    /// <summary>Gets the name of the sign whose shape it has, for <see cref="ReliefShape.Sign"/>.</summary>
    public string? Sign { get; init; }

    /// <summary>Gets where the light is that plays on it, such as above the mouse, or null for one that is up to the left.</summary>
    public Vector3? LightPlace { get; init; }

    /// <summary>Gets the band of light that lies over it now, or null for none.</summary>
    public LightBand? Band { get; init; }

    /// <summary>Gets how much time went by, in seconds, for what glows and runs.</summary>
    public float Seconds { get; init; }

    /// <summary>Gets a number from 0 to 1. Things with different numbers have different cracks and scratches.</summary>
    public float Seed { get; init; }

    /// <summary>Gets how much one sees of it, from 0 to 1.</summary>
    public float Strength { get; init; } = 1f;

    /// <summary>Gets how bright its light is by itself. More than 1 counts only in a picture with <see cref="BrightLight"/>.</summary>
    public float Brightness { get; init; } = 1f;

    /// <summary>Gets how strong the soft light around its light is, from 0 to 1. It needs <see cref="WorldEffects"/> or <see cref="BrightLight"/>.</summary>
    public float Halo { get; init; }

    /// <summary>Gets the draw layer.</summary>
    public int Layer { get; init; }

    /// <summary>Gives the same thing for a picture whose Y goes up, when its places are on the screen, where Y goes down.</summary>
    internal Relief FlipUpright()
    {
        return this with
        {
            Position = Flip(Position),
            LightPlace = LightPlace is Vector3 light ? Flip(light) : null,
            Band = Band is LightBand band ? band with { Place = Flip(band.Place), Direction = Flip(band.Direction) } : null,
        };
    }

    internal void ThrowIfImpossible()
    {
        if (Look is null)
        {
            throw new ArgumentException("The relief has no look. Create it with new Relief(look, size).", nameof(Look));
        }

        if (Look.Shape == ReliefShape.Sign && (Signs is null || Sign is null))
        {
            throw new ArgumentException("The relief has the shape of a sign, so it needs Signs and the name of a Sign.", nameof(Sign));
        }

        Look.ThrowIfImpossible();
        NumberCheck.ThrowIfNotFinite(Size, nameof(Size));
        NumberCheck.ThrowIfNotFinite(Position, nameof(Position));
        NumberCheck.ThrowIfNotRotation(Rotation, nameof(Rotation));
        NumberCheck.ThrowIfNotAboveZero(Scale, nameof(Scale));
        NumberCheck.ThrowIfNotFinite(LightPlace ?? default, nameof(LightPlace));
        NumberCheck.ThrowIfNotFinite(Seconds, nameof(Seconds));
        NumberCheck.ThrowIfNotPart(Seed, nameof(Seed));
        NumberCheck.ThrowIfNotPart(Strength, nameof(Strength));
        NumberCheck.ThrowIfNotPart(Halo, nameof(Halo));
        BrightLight.ThrowIfNotBrightness(Brightness, nameof(Brightness));
    }

    private static Vector3 Flip(Vector3 place)
    {
        return place with { Y = -place.Y };
    }
}

/// <summary>A band of light that lies over things, such as the shine that sweeps over a rare card.</summary>
/// <param name="Place">A point in the middle of the band.</param>
/// <param name="Direction">The direction across the band, with a length of 1.</param>
/// <param name="Width">How far it reaches to each side, in units of the world.</param>
/// <param name="Color">Its color.</param>
/// <param name="Strength">How strong it is, from 0 to 1.</param>
public readonly record struct LightBand(Vector3 Place, Vector3 Direction, float Width, Color Color, float Strength);
