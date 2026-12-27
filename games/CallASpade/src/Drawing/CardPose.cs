// 261227_code
// 261227_documentation
using System.Numerics;

namespace Shvlchck.Games.CallASpade.Drawing;

/// <summary>Where a card is in the 3D space. Without a rotation it lies flat, with its front up and its upper edge to the back.</summary>
/// <param name="Position">The middle of the card.</param>
/// <param name="Rotation">How it is turned.</param>
/// <param name="Scale">How large it is, compared with other cards.</param>
internal readonly record struct CardPose(Vector3 Position, Quaternion Rotation, float Scale)
{
    /// <summary>The same place with the back of the card up.</summary>
    public CardPose TurnOver()
    {
        return this with { Rotation = Rotation * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI) };
    }

    /// <summary>Finds a place between two others.</summary>
    /// <param name="from">The place at 0.</param>
    /// <param name="to">The place at 1.</param>
    /// <param name="amount">How far it is on the way, from 0 to 1.</param>
    public static CardPose Blend(in CardPose from, in CardPose to, float amount)
    {
        return new CardPose(
            Vector3.Lerp(from.Position, to.Position, amount),
            Quaternion.Slerp(from.Rotation, to.Rotation, amount),
            float.Lerp(from.Scale, to.Scale, amount));
    }
}
