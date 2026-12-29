// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Rendering;

/// <summary>How the world is seen on one picture: through the camera, or in the mirror of water.</summary>
/// <param name="Scene">What places things on the picture.</param>
/// <param name="Sky">Which way the viewer looks at each place of the picture.</param>
/// <param name="Eye">Where the viewer is, or null for a flat view.</param>
/// <param name="HasSun">Whether the sky shows the sun. Water has its own way to do that.</param>
internal readonly record struct WorldView(SceneUniforms Scene, SkyViewUniforms Sky, Vector3? Eye, bool HasSun)
{
    /// <summary>Gives what the player sees.</summary>
    public static WorldView Through(in CameraPose camera, float aspectRatio)
    {
        return new WorldView(
            SceneUniforms.ForCamera(camera, aspectRatio), SkyViewUniforms.From(camera, aspectRatio), camera.Eye, HasSun: true);
    }

    /// <summary>
    /// Gives what a level mirror shows, or null when nothing above it can be seen in it. On the picture, a thing is where the player sees it
    /// in the mirror, but left and right are swapped, so that the front of a triangle stays its front. What is below the mirror is cut off.
    /// </summary>
    /// <param name="camera">The camera, which must be above the mirror and have a perspective view.</param>
    /// <param name="aspectRatio">The shape of the picture.</param>
    /// <param name="height">The Y of the mirror.</param>
    public static WorldView? InMirror(in CameraPose camera, float aspectRatio, float height)
    {
        SkyViewUniforms sky = SkyViewUniforms.From(camera, aspectRatio);
        sky.Middle.Y = -sky.Middle.Y;
        sky.ToRightEdge = new Vector4(-sky.ToRightEdge.X, sky.ToRightEdge.Y, -sky.ToRightEdge.Z, 0f);
        sky.ToTopEdge.Y = -sky.ToTopEdge.Y;

        // How far up the steepest way on the picture goes on each unit of the distance.
        float steepest = sky.Middle.Y + MathF.Abs(sky.ToRightEdge.Y) + MathF.Abs(sky.ToTopEdge.Y);

        if (steepest <= 0f)
        {
            return null;
        }

        Matrix4x4 mirroring = Matrix4x4.CreateScale(1f, -1f, 1f) * Matrix4x4.CreateTranslation(0f, 2f * height, 0f);
        SceneUniforms scene = SceneUniforms.ForCamera(camera, aspectRatio);
        Matrix4x4 worldToClip = mirroring * scene.WorldToClip;
        scene.WorldToClip = CutOffBelow(SwapSides(worldToClip), height, 1f / steepest);

        Vector3 eye = camera.Eye!.Value;
        return new WorldView(scene, sky, eye with { Y = (2f * height) - eye.Y }, HasSun: false);
    }

    private static Matrix4x4 SwapSides(Matrix4x4 worldToClip)
    {
        return worldToClip * Matrix4x4.CreateScale(-1f, 1f, 1f);
    }

    /// <summary>
    /// The graphics card cuts off what is nearer than a depth of 1. This gives that depth to all places at the height of the mirror, and less
    /// to those above it. The farther up a way leads for its distance, the less it is, and it reaches 0 only for the steepest way.
    /// </summary>
    private static Matrix4x4 CutOffBelow(Matrix4x4 worldToClip, float height, float scale)
    {
        // The third column is the depth before it is divided by the distance, which is the fourth one.
        worldToClip.M13 = worldToClip.M14;
        worldToClip.M23 = worldToClip.M24 - scale;
        worldToClip.M33 = worldToClip.M34;
        worldToClip.M43 = worldToClip.M44 + (scale * height);
        return worldToClip;
    }
}
