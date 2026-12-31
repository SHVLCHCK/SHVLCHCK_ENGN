// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Rooms;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>The camera of the village. When she arrives, it begins low, so that the evening sky is seen, and rises to its place.</summary>
internal sealed class VillageCamera
{
    /// <summary>The camera looks a little above the ground.</summary>
    private const float LooksAbove = 0.6f;

    private readonly VillageFile file;
    private readonly FollowCamera camera;
    private readonly Camera arriving = new() { View = CameraView.Perspective, MinimumViewWidth = null };
    private float secondsLeft;
    private float previousSecondsLeft;

    /// <param name="file">The village.</param>
    /// <param name="feet">Where she begins.</param>
    public VillageCamera(VillageFile file, Vector2 feet)
    {
        this.file = file;
        camera = new FollowCamera(file.Camera.Camera, FindTarget(feet));
        arriving.FieldOfView = camera.GetCamera(1f).FieldOfView;
    }

    /// <summary>The direction on the ground that goes away from the viewer.</summary>
    public Vector3 Away => camera.UpOnScreen;

    /// <summary>Whether it still rises.</summary>
    public bool IsArriving => secondsLeft > 0f;

    /// <summary>Looks at once at her when she comes into the village.</summary>
    /// <param name="feet">Where she is.</param>
    /// <param name="isCalm">Whether the player wants nothing to move that does not have to.</param>
    public void Arrive(Vector2 feet, bool isCalm)
    {
        camera.JumpTo(FindTarget(feet));
        secondsLeft = isCalm ? 0f : file.Arrival.Seconds;
        previousSecondsLeft = secondsLeft;
    }

    public void Step(Vector2 feet, float seconds)
    {
        camera.Follow(FindTarget(feet), seconds);
        previousSecondsLeft = secondsLeft;
        secondsLeft = MathF.Max(secondsLeft - seconds, 0f);
    }

    /// <summary>Gives the camera for drawing.</summary>
    /// <param name="blend">How far the drawn moment is between the last two steps.</param>
    public Camera GetCamera(float blend)
    {
        Camera there = camera.GetCamera(blend);

        if (previousSecondsLeft <= 0f)
        {
            return there;
        }

        float left = float.Lerp(previousSecondsLeft, secondsLeft, blend) / file.Arrival.Seconds;
        float share = left * left * (3f - (2f * left));
        FollowCameraSettings settings = file.Camera.Camera;
        float down = float.DegreesToRadians(float.Lerp(settings.DegreesDown, file.Arrival.DegreesDown, share));
        float distance = float.Lerp(settings.Distance, file.Arrival.Distance, share);
        Vector3 target = there.Target + (Vector3.UnitY * share * (file.Arrival.LooksAbove - LooksAbove));
        (float sine, float cosine) = MathF.SinCos(down);
        arriving.LookFrom(target + (((Vector3.UnitY * sine) - (Away * cosine)) * distance), target);
        return arriving;
    }

    /// <summary>The camera goes along with her, but never so far that much around the village is in the picture.</summary>
    private Vector3 FindTarget(Vector2 feet)
    {
        Vector2 size = new(file.Map.Rows[0].Length, file.Map.Rows.Count);
        Vector2 middle = size / 2f;
        Vector2 most = Vector2.Max((size - new Vector2(file.ShowsTiles[0], file.ShowsTiles[1])) / 2f, Vector2.Zero);
        return RoomShapes.ToWorld(Vector2.Clamp(feet, middle - most, middle + most), LooksAbove);
    }
}
