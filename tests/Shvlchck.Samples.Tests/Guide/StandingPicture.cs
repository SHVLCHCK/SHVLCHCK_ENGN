// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Graphics;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Draws a picture that stands on the ground and keeps its right shape, however steeply the camera looks down.</summary>
internal static class StandingPicture
{
    public static void Draw(Frame frame, Camera camera, SpriteSheet pictures, Vector3 placeOnGround, Vector2 size)
    {
        float height = size.Y * camera.GetUprightStretch(placeOnGround, frame.ScreenSize);
        frame.Draw(new Sprite(pictures)
        {
            Position = placeOnGround + new Vector3(0f, height / 2f, 0f),
            Size = new Vector2(size.X, height),
            Facing = SpriteFacing.Upright,
        });
    }
}
