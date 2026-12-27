// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Graphics;

namespace Shvlchck.Games.Roadworks.Cameras;

/// <summary>Puts the engine's camera somewhere by its own place, and not only by what it looks at.</summary>
internal static class CameraPlacing
{
    /// <param name="camera">The camera, with a perspective view.</param>
    /// <param name="eye">Where it is.</param>
    /// <param name="target">What is in the middle of the picture. It must be somewhere else.</param>
    /// <param name="degreesOfView">The angle between the bottom and the top of the picture.</param>
    public static void Place(Camera camera, Vector3 eye, Vector3 target, float degreesOfView)
    {
        Vector3 way = target - eye;
        float length = way.Length();
        Vector3 direction = way / length;
        float fieldOfView = float.DegreesToRadians(degreesOfView);
        camera.FieldOfView = fieldOfView;

        // The engine places a camera by its target and by how much it shows there. This height puts it at the eye.
        camera.ViewHeight = 2f * length * MathF.Tan(fieldOfView / 2f);
        camera.Target = target;
        camera.Rotation = Quaternion.CreateFromYawPitchRoll(
            MathF.Atan2(-direction.X, -direction.Z), MathF.Asin(Math.Clamp(direction.Y, -1f, 1f)), 0f);
    }
}
