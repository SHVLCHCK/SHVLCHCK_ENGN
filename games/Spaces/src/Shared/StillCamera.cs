// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Games.Spaces.Shared;

/// <summary>A camera in 3D that always looks in the same direction, as a part of a data file.</summary>
internal sealed record StillCamera
{
    [DataValue("Where the camera is.")]
    public required WorldPlace From { get; init; }

    [DataValue("The place it looks at.")]
    public required WorldPlace To { get; init; }

    [DataValue("How much it sees from top to bottom, in degrees.", Minimum = 10, Maximum = 120)]
    public required float DegreesOfView { get; init; }

    /// <param name="moved">How far the camera has moved with what it shows.</param>
    public Camera Create(Vector3 moved = default)
    {
        Camera camera = new() { View = CameraView.Perspective, FieldOfView = float.DegreesToRadians(DegreesOfView) };
        camera.LookFrom(From.ToVector() + moved, To.ToVector() + moved);
        return camera;
    }
}
