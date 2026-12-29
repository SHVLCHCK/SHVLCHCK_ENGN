// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>What <see cref="Frame.UseEffects"/> does to the colors of the world: light, a mood, dark corners and a flash.</summary>
/// <remarks>
/// New effects change nothing. The light is 1 everywhere, so every color is exactly as in its file.<br/>
/// They count for sprites, texts and meshes of the world. What is drawn on the screen always keeps its colors.<br/>
/// Everything here can change from one picture to the next.
/// </remarks>
public sealed class WorldEffects
{
    /// <summary>Gets or sets the light that is everywhere, also where no <see cref="Lamp"/> shines. White is full light.</summary>
    /// <remarks>
    /// Something white looks exactly like this color. A dark blue makes a night, and a pale yellow an evening. The alpha makes no
    /// difference.
    /// </remarks>
    public Color LightColor { get; set; } = Color.White;

    /// <summary>Gets or sets the mood of the colors. It starts as <see cref="ColorMood.None"/>.</summary>
    /// <exception cref="ArgumentException">
    /// Thrown when the mood that is set is <c>default</c>, which was never made, or one of its numbers is not possible.
    /// </exception>
    public ColorMood Mood
    {
        get;
        set
        {
            value.ThrowIfImpossible();
            field = value;
        }
    } = ColorMood.None;

    /// <summary>Gets or sets how much darker the corners of the picture are, from 0 for no change to 1 for black corners.</summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the value is not a number from 0 to 1.
    /// </exception>
    public float DarkCorners
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(DarkCorners));
            field = value;
        }
    }

    /// <summary>Gets or sets a color over the whole world. Its alpha says how much of the world it covers, and 0 is no flash.</summary>
    /// <remarks>
    /// For a flash, set it and lower its alpha in each step. Never flash more than three times in one second, because that can make
    /// people with epilepsy ill.
    /// </remarks>
    public Color Flash { get; set; } = Color.White with { Alpha = 0f };

    /// <summary>Gets or sets how much of the world is only black and white with hard edges, from 0 for no change to 1 for nothing else.</summary>
    /// <remarks>
    /// What is brighter than the picture is on the whole gets white. It is for the moment of a heavy hit, for a few hundredths of a second. It
    /// counts as a flash: never use it more than three times in one second, and leave it out for players who want calm effects.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the value is not a number from 0 to 1.
    /// </exception>
    public float BlackAndWhite
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(BlackAndWhite));
            field = value;
        }
    }

    /// <summary>Gets or sets whether black and white change places, so that what is bright gets black.</summary>
    public bool IsBlackAndWhiteSwapped { get; set; }

    /// <summary>Gets or sets how strong all halos are. 0 turns them off, and 1 is a good start.</summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the strength is not an ordinary number of at least 0.
    /// </exception>
    public float HaloStrength
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(HaloStrength));
            field = value;
        }
    } = 1f;

    /// <summary>Gets or sets how far a halo reaches around what shines, in units of the world.</summary>
    /// <remarks>With a perspective camera, it is that far at the camera's target.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the distance is not an ordinary number above 0.
    /// </exception>
    public float HaloReach
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(HaloReach));
            field = value;
        }
    } = 1f;

    /// <summary>Gets or sets the highest draw layer that the effects change, or null for all of them.</summary>
    /// <remarks>Higher layers are drawn afterwards and keep their colors, such as health bars above people.</remarks>
    public int? LastLayer { get; set; }
}
