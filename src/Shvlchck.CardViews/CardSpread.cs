// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.CardViews;

/// <summary>
/// How the cards of one place lie: as a pile, as a row, or like a fan in a hand. It can be a part of a data file.
/// </summary>
/// <remarks>
/// The table lies flat. X goes to the right, Y comes up from the table, and Z comes toward the player, which is down in a flat picture.
/// </remarks>
public sealed record CardSpread
{
    private const float MostDistance = 1000f;
    private const float MostDegrees = 90f;

    /// <summary>How far apart cards lie on each other, compared with how thick they are, so that they never touch.</summary>
    private const float OverlapDistance = 1.2f;

    /// <summary>Gets how far to the right the middle of the place is, in units.</summary>
    [DataValue("How far to the right the middle of the place is, in units.", Minimum = -1000, Maximum = 1000)]
    public required float X { get; init; }

    /// <summary>Gets how high above the table the place is. A card that lies on the table has 0.</summary>
    [DataValue("How high above the table the place is, in units. Cards that lie on the table have 0.", Minimum = -1000, Maximum = 1000)]
    public required float Y { get; init; }

    /// <summary>Gets how far toward the player the middle of the place is. In a flat picture, that is down.</summary>
    [DataValue("How far toward the player the middle of the place is, in units. In a flat picture, that is down.", Minimum = -1000, Maximum = 1000)]
    public required float Z { get; init; }

    /// <summary>Gets how large the cards are here, compared with their usual size.</summary>
    [DataValue("How large the cards are here. 1 is their usual size.", Minimum = 0.01, Maximum = 100)]
    public required float Scale { get; init; }

    /// <summary>Gets how far apart the middles of two cards are. 0 makes a pile.</summary>
    [DataValue("How far apart the middles of two cards are, in units. 0 makes a pile.", Minimum = 0, Maximum = 1000)]
    public required float Spacing { get; init; }

    /// <summary>Gets how wide the whole row can be, or null for any width. Cards move closer together when there are too many.</summary>
    [DataValue(
        "How wide the whole row can be, in units. Cards move closer together when there are too many. Left out, the row has no limit.",
        Minimum = 0.01,
        Maximum = 1000)]
    public float? MostWidth { get; init; }

    /// <summary>Gets how far each card is turned against the one beside it, as in a hand, in degrees.</summary>
    [DataValue("How far each card is turned against the one beside it, as in a hand, in degrees. 0 is a straight row.", Minimum = -90, Maximum = 90)]
    public required float Fan { get; init; }

    /// <summary>Gets how far the cards lean toward the eye of the player, in degrees. 0 lies flat on the table.</summary>
    [DataValue("How far the cards lean toward the eye of the player, in degrees. 0 lies flat on the table.", Minimum = -90, Maximum = 90)]
    public required float Tilt { get; init; }

    /// <summary>Finds where a card of this place belongs, with its front up.</summary>
    /// <param name="index">The place of the card, from 0, from the left or from below.</param>
    /// <param name="count">How many cards are here.</param>
    /// <param name="size">How large the cards are.</param>
    /// <param name="lift">How far the card comes up and away from the player, such as because the mouse points at it.</param>
    /// <returns>The place, the turn and the size of the card.</returns>
    public Pose GetPose(int index, int count, CardSize size, float lift = 0f)
    {
        ArgumentNullException.ThrowIfNull(size);
        float spacing = FindSpacing(count, size);
        float fromMiddle = index - ((count - 1) / 2f);
        float turn = -float.DegreesToRadians(Fan) * fromMiddle;

        // Cards that are turned like a fan lie on an arc, so the outer ones are lower.
        float lower = MathF.Abs(fromMiddle * spacing * MathF.Tan(turn / 2f));
        float thickness = size.Thickness * Scale;
        float above = spacing < size.Width * Scale ? index * thickness * OverlapDistance : 0f;
        Vector3 place = new(fromMiddle * spacing, (thickness / 2f) + above + lift, lower - lift);
        Quaternion tilt = Quaternion.CreateFromAxisAngle(Vector3.UnitX, float.DegreesToRadians(Tilt));
        return new Pose(
            new Vector3(X, Y, Z) + Vector3.Transform(place, tilt),
            tilt * Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn),
            Scale);
    }

    /// <summary>Finds the middle of the place, and half the width and height of everything that lies there. An empty one is as large as a card.</summary>
    internal (Pose Middle, Vector2 HalfSize) FindArea(int count, CardSize size)
    {
        float width = (Math.Max(0, count - 1) * FindSpacing(count, size)) + (size.Width * Scale);
        Pose middle = GetPose(index: 0, count: 1, size) with { Scale = 1f };
        return (middle, new Vector2(width, size.Height * Scale) / 2f);
    }

    /// <summary>A file was checked by its schema already, but settings can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(X, -MostDistance, MostDistance, nameof(X));
        NumberCheck.ThrowIfOutside(Y, -MostDistance, MostDistance, nameof(Y));
        NumberCheck.ThrowIfOutside(Z, -MostDistance, MostDistance, nameof(Z));
        NumberCheck.ThrowIfOutside(Scale, 0.01f, 100f, nameof(Scale));
        NumberCheck.ThrowIfOutside(Spacing, 0f, MostDistance, nameof(Spacing));
        NumberCheck.ThrowIfOutside(MostWidth ?? 1f, 0.01f, MostDistance, nameof(MostWidth));
        NumberCheck.ThrowIfOutside(Fan, -MostDegrees, MostDegrees, nameof(Fan));
        NumberCheck.ThrowIfOutside(Tilt, -MostDegrees, MostDegrees, nameof(Tilt));
    }

    private float FindSpacing(int count, CardSize size)
    {
        return MostWidth is float most && count > 1
            ? MathF.Min(Spacing, MathF.Max(0f, most - (size.Width * Scale)) / (count - 1))
            : Spacing;
    }
}
