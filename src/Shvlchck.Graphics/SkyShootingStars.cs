// 261229_code
// 261229_documentation
namespace Shvlchck.Graphics;

/// <summary>Shooting stars that cross a <see cref="Sky"/> now and then. Use them with <see cref="Sky.ShootingStars"/>.</summary>
/// <remarks>When and where they come follows from <see cref="Sky.Seconds"/> and <see cref="Chance"/>, so it is the same in each run.</remarks>
public sealed class SkyShootingStars
{
    /// <summary>The most that can come in one minute.</summary>
    public const float MostPerMinute = 120f;

    /// <summary>Gets or sets about how many come in one minute.</summary>
    /// <exception cref="ArgumentException">Thrown when the value is not from 0 to <see cref="MostPerMinute"/>.</exception>
    public float PerMinute
    {
        get;
        set
        {
            NumberCheck.ThrowIfOutside(value, 0f, MostPerMinute, nameof(PerMinute));
            field = value;
        }
    } = 12f;

    /// <summary>Gets or sets how bright they are. 1 is as bright as the brightest stars.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float Brightness
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(Brightness));
            field = value;
        }
    } = 1f;

    /// <summary>Gets or sets the number for chance. The same one gives the same shooting stars.</summary>
    public int Chance { get; set; } = 1;
}
