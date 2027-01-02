// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Graphics;

namespace Shvlchck.CardFaces;

/// <summary>A number on a card as it is at the moment.</summary>
/// <param name="Value">The number.</param>
/// <param name="State">Whether something changed it.</param>
public readonly record struct CardNumber(int Value, CardNumberState State = CardNumberState.Usual);

/// <summary>Whether something changed a number of a card.</summary>
public enum CardNumberState
{
    /// <summary>It is as printed.</summary>
    Usual,

    /// <summary>Something made it better.</summary>
    Better,

    /// <summary>Something made it worse.</summary>
    Worse,

    /// <summary>It is lower because of damage.</summary>
    Damaged,
}

/// <summary>How a card is at the moment: where it lies, and what changed since it was printed.</summary>
/// <param name="Pose">
/// Where it is. As everywhere in the library CardViews, a card that is not turned lies on the table with its face up. <see cref="CardPainter.StandUp"/> gives
/// one that faces a flat camera.
/// </param>
/// <param name="Width">How wide the card is in units of the world, before the scale of its pose.</param>
public readonly record struct CardFaceNow(Pose Pose, float Width)
{
    /// <summary>Gets its picture, or null while there is none. Its size and place come from the face.</summary>
    public LivingPicture? Picture { get; init; }

    /// <summary>Gets its cost now, or null for the printed one.</summary>
    public CardNumber? Cost { get; init; }

    /// <summary>Gets its attack now, or null for the printed one.</summary>
    public CardNumber? Attack { get; init; }

    /// <summary>Gets its health now, or null for the printed one.</summary>
    public CardNumber? Health { get; init; }

    /// <summary>Gets the names of its signs now, or null for the printed ones.</summary>
    public IReadOnlyList<string>? Signs { get; init; }

    /// <summary>Gets the names of its marks, such as frozen, in the order in which they are drawn.</summary>
    public IReadOnlyList<string>? Marks { get; init; }

    /// <summary>Gets where the light is, such as above the mouse, or null for a light to the upper left of the card.</summary>
    public Vector3? LightPlace { get; init; }

    /// <summary>Gets the time in seconds, for what glows and runs. It stands still at the same value.</summary>
    public float Seconds { get; init; }

    /// <summary>Gets a number from 0 to 1 that makes the cracks and veins of each card different.</summary>
    public float Seed { get; init; }

    /// <summary>Gets how much one sees of it, from 0 to 1, such as while it fades away.</summary>
    public float Strength { get; init; } = 1f;

    /// <summary>Gets its draw layer.</summary>
    public int Layer { get; init; }
}
