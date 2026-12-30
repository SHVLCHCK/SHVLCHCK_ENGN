// 261228_code
// 261228_documentation
namespace Shvlchck.Graphics;

/// <summary>Lets the light in the world be brighter than white, and says how a screen shows it. Use it with <see cref="Frame.UseBrightLight"/>.</summary>
/// <remarks>
/// Without it, every color ends at white. With it, a fire, a lamp or the sun can be many times brighter than that, light adds up and
/// see-through things mix the way real light does, and a last pass turns the result into colors for a screen.<br/>
/// A color of a file looks the same as before while none of its three parts is above 203 out of 255. Brighter ones get a little darker, to
/// leave room for what is brighter than white. With a <see cref="WhiteFrom"/> of 1, all of them stay as they are, and everything brighter
/// is cut off. What is drawn on the screen always keeps its exact colors.
/// </remarks>
public sealed class BrightLight
{
    /// <summary>The largest number for how bright something is.</summary>
    internal const float MostBrightness = 1000f;

    /// <summary>Gets or sets how bright the picture is, like the exposure of a camera. 1 changes nothing, and 2 is twice as much light.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when it is not a number from 0 to 1000.</exception>
    public float Brightness
    {
        get;
        set
        {
            ThrowIfNotBrightness(value, nameof(Brightness));
            field = value;
        }
    } = 1f;

    /// <summary>Gets or sets what makes the picture slowly brighter in the dark and darker in bright light, or null for nothing.</summary>
    /// <remarks>It multiplies <see cref="Brightness"/>.</remarks>
    public EyeAdaptation? Eyes { get; set; }

    /// <summary>Gets or sets the brightness at which a color becomes the brightest that a screen can show. 1 is the white of a file.</summary>
    /// <remarks>A higher number shows more differences between bright things, but makes bright colors of files a little darker.</remarks>
    /// <exception cref="ArgumentException">Thrown when it is not a number from 1 to 1000.</exception>
    public float WhiteFrom
    {
        get;
        set
        {
            NumberCheck.ThrowIfOutside(value, 1f, MostBrightness, nameof(WhiteFrom));
            field = value;
        }
    } = 6f;

    /// <summary>Gets or sets how much very bright things glare, as they do in the eye and in a camera. 0 is none.</summary>
    /// <remarks>
    /// It is light that spreads far over the picture. A <see cref="Glow.Halo"/> belongs to one thing, but this happens to everything bright.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when it is not a number from 0 to 1.</exception>
    public float GlareStrength
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(GlareStrength));
            field = value;
        }
    } = 0.1f;

    /// <summary>Gets or sets how bright something must be to glare. 1 is the white of a file.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when it is not a number from 0 to 1000.</exception>
    public float GlareFrom
    {
        get;
        set
        {
            ThrowIfNotBrightness(value, nameof(GlareFrom));
            field = value;
        }
    } = 1f;

    /// <summary>Gets or sets how bright the sun in the sky is, or 0 for no sun.</summary>
    /// <remarks>
    /// It stands where the light of <see cref="Frame.UseLight"/> comes from and has its color. It also needs a perspective camera and a
    /// <see cref="Frame.UseSky"/>. Everything in front covers it, and then it does not glare either. Above 100, it glares no more than at 100.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when it is not a number from 0 to 1000.</exception>
    public float SunBrightness
    {
        get;
        set
        {
            ThrowIfNotBrightness(value, nameof(SunBrightness));
            field = value;
        }
    }

    /// <summary>Gets or sets how wide the sun is, in degrees. The real one has half a degree, but looks larger because it glares.</summary>
    /// <exception cref="ArgumentException">Thrown when it is not a number from 0.1 to 90.</exception>
    public float SunDegrees
    {
        get;
        set
        {
            NumberCheck.ThrowIfOutside(value, 0.1f, 90f, nameof(SunDegrees));
            field = value;
        }
    } = 2f;

    /// <summary>For how bright something is by itself.</summary>
    internal static void ThrowIfNotBrightness(float value, string name)
    {
        // This is false also for something that is not a number.
        if (!(value >= 0f && value <= MostBrightness))
        {
            throw new ArgumentOutOfRangeException(
                name, value, FormattableString.Invariant($"{name} must be a number from 0 to {MostBrightness}."));
        }
    }
}
