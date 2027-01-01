// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Graphics;

namespace Shvlchck.CardViews;

/// <summary>
/// How a card looks from straight above, for a game that draws flat pictures. While a card turns over, it gets narrow and wide again.
/// </summary>
/// <param name="Middle">The middle of the card. Y points up, as everywhere in a flat picture.</param>
/// <param name="Scale">How wide and how high it looks, compared with its usual size.</param>
/// <param name="Turn">How far it is turned, in radians against the clock. It is right for <see cref="Sprite.Rotation"/>.</param>
/// <param name="IsFrontUp">Whether the printed side can be seen.</param>
public readonly record struct FlatCard(Vector2 Middle, Vector2 Scale, float Turn, bool IsFrontUp)
{
    /// <summary>Looks at a card from above.</summary>
    /// <param name="pose">Where the card is on its table.</param>
    /// <returns>How it looks.</returns>
    public static FlatCard From(in Pose pose)
    {
        Vector3 right = Vector3.Transform(Vector3.UnitX, pose.Rotation) * pose.Scale;
        Vector3 down = Vector3.Transform(Vector3.UnitZ, pose.Rotation) * pose.Scale;
        bool isFrontUp = Vector3.Transform(Vector3.UnitY, pose.Rotation).Y >= 0f;

        // The lower edge never vanishes while a card turns over, so it says how the card is turned.
        float turn = MathF.Atan2(down.X, down.Z);
        return new FlatCard(
            new Vector2(pose.Position.X, -pose.Position.Z),
            new Vector2(new Vector2(right.X, right.Z).Length(), new Vector2(down.X, down.Z).Length()),
            turn,
            isFrontUp);
    }
}
