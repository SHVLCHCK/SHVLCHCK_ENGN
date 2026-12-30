// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>A flag on a pole. It hangs down without wind, and waves faster and flatter in a strong one. Draw it with <see cref="Frame.Draw(in Flag)"/>.</summary>
/// <remarks>
/// A formula gives its shape, and nothing is simulated. So it hits nothing, does not wrap around its pole, and turns with the wind at once. The
/// cloth never gets longer. It has no pole of its own.
/// </remarks>
/// <param name="Texture">The picture on it. Its left side is at the pole. It is always solid.</param>
/// <param name="Position">Where the upper corner at the pole is.</param>
/// <param name="Size">How long it is away from the pole, and then how high, in units.</param>
public readonly record struct Flag(Texture Texture, Vector3 Position, Vector2 Size)
{
    /// <summary>Gets the wind, or null for none. The one at the <see cref="Position"/> counts, so a gust lifts the flag when it arrives.</summary>
    public Wind? Wind { get; init; }

    /// <summary>Gets how heavy the cloth is. 1 is ordinary, and 2 needs twice as fast a wind to rise.</summary>
    public float Weight { get; init; } = 1f;

    /// <summary>Gets the color that it is multiplied by. White changes nothing. The alpha makes no difference.</summary>
    public Color Tint { get; init; } = Color.White;

    /// <summary>Gets how much light comes through from behind, from 0 for thick cloth to 1.</summary>
    public float LightFromBehind { get; init; } = 0.35f;

    /// <summary>Gets whether a light changes it. Without <see cref="Frame.UseLight"/> it makes no difference.</summary>
    public bool IsLit { get; init; } = true;

    /// <summary>Gets whether it throws a shadow.</summary>
    public bool ThrowsShadow { get; init; } = true;

    /// <summary>Gets the draw layer. A higher layer always covers a lower one, whatever their positions are.</summary>
    public int Layer { get; init; }
}
