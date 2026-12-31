// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Graphics;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Draws a person whose body and arm are pictures of their own.</summary>
internal static class PersonOfParts
{
    /// <param name="frame">The frame.</param>
    /// <param name="camera">Its camera.</param>
    /// <param name="pictures">The pictures of the parts.</param>
    /// <param name="placeOnGround">Where the person stands.</param>
    /// <param name="parts">The parts, those that are farthest from the viewer first.</param>
    public static void Draw(Frame frame, Camera camera, SpriteSheet pictures, Vector3 placeOnGround, ReadOnlySpan<PersonPart> parts)
    {
        float stretch = camera.GetUprightStretch(placeOnGround, frame.ScreenSize);
        SpriteFigure person = new(placeOnGround, Width: 1.5f) { Stretch = stretch };

        foreach (PersonPart part in parts)
        {
            frame.Draw(new Sprite(pictures)
            {
                Region = part.Picture,
                Position = placeOnGround + new Vector3(part.Middle.X, part.Middle.Y * stretch, 0f),
                Size = part.Size,
                Rotation = part.Turn,
                Facing = SpriteFacing.Upright,
                PartOf = person,
            });
        }
    }
}

/// <summary>One part of a person.</summary>
/// <param name="Picture">Where its picture is.</param>
/// <param name="Middle">Its middle, to the right and up from where the person stands.</param>
/// <param name="Size">How large it is.</param>
/// <param name="Turn">How far it is turned, in radians.</param>
internal readonly record struct PersonPart(PixelRegion Picture, Vector2 Middle, Vector2 Size, float Turn);
