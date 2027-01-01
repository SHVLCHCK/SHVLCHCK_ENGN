// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Graphics;
using Shvlchck.Physics;

namespace Shvlchck.ChaseCameras;

/// <summary>
/// Follows something that drives, such as a car, from behind, and turns with it. It stays in front of walls and above the ground, but a
/// wall that is closer than half a meter to the thing can end up between them.
/// </summary>
/// <remarks>
/// Call <see cref="Follow"/> in each step, and <see cref="GetCamera"/> when drawing. When the thing is put somewhere else, call
/// <see cref="JumpTo"/>, or the camera flies there.
/// </remarks>
public sealed class ChaseCamera
{
    /// <summary>Below this speed, in meters per second, the camera looks where the thing points, and not where it goes.</summary>
    private const float SlowSpeed = 5f;

    /// <summary>Two directions whose share is below this point nearly the opposite way. It is the cosine of the angle.</summary>
    private const float MostlyOpposite = -0.98f;

    /// <summary>The camera stays this far away from walls and from the ground.</summary>
    private const float WallMargin = 0.5f;

    private readonly Camera camera = new() { View = CameraView.Perspective };
    private ChaseCameraSettings settings;
    private Pose previous;
    private Pose current;
    private float distance;

    /// <summary>Creates a camera that looks at something from behind.</summary>
    /// <param name="settings">How the camera follows.</param>
    /// <param name="place">Where the thing is.</param>
    /// <param name="heading">Which way it points.</param>
    /// <exception cref="ArgumentException">Thrown when a number is outside of its range.</exception>
    public ChaseCamera(ChaseCameraSettings settings, Vector3 place, Vector3 heading)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.ThrowIfWrong();
        this.settings = settings;
        JumpTo(place, heading);
    }

    /// <summary>Gets the place in the middle of the picture.</summary>
    public Vector3 Target => current.Target;

    /// <summary>Gets the flat direction that is right on the screen, with the length 1.</summary>
    public Vector3 RightOnScreen => new(-Heading.Z, 0f, Heading.X);

    /// <summary>Gets where the camera itself is.</summary>
    public Vector3 Position => current.Position;

    /// <summary>Gets the way on the ground in which the camera looks. Its length is 1.</summary>
    public Vector3 Heading { get; private set; }

    /// <summary>Changes to another view at once, without flying there.</summary>
    /// <param name="newSettings">How the camera follows from now on.</param>
    /// <param name="place">Where the thing is.</param>
    /// <exception cref="ArgumentException">Thrown when a number is outside of its range.</exception>
    public void ChangeView(ChaseCameraSettings newSettings, Vector3 place)
    {
        ArgumentNullException.ThrowIfNull(newSettings);
        newSettings.ThrowIfWrong();
        settings = newSettings;
        JumpTo(place, Heading);
    }

    /// <summary>Looks at a place from behind right away.</summary>
    /// <param name="place">Where the thing is.</param>
    /// <param name="heading">Which way it points.</param>
    public void JumpTo(Vector3 place, Vector3 heading)
    {
        Heading = LayFlat(heading) ?? -Vector3.UnitZ;
        distance = settings.Distance;
        Vector3 target = place + (Vector3.UnitY * settings.LookAbove);
        current = new Pose(target, GetWantedPosition(target));
        previous = current;
    }

    /// <summary>Moves the camera a part of the way to where it should be. Call it once in each step.</summary>
    /// <param name="place">Where the thing is.</param>
    /// <param name="heading">Which way it points. Up and down do not count.</param>
    /// <param name="velocity">How fast it moves, and where to.</param>
    /// <param name="world">What can be between the camera and the thing.</param>
    /// <param name="stepSeconds">How much time has passed.</param>
    /// <exception cref="ArgumentException">Thrown when the time is not above 0 and at most 1.</exception>
    public void Follow(Vector3 place, Vector3 heading, Vector3 velocity, PhysicsWorld world, float stepSeconds)
    {
        ArgumentNullException.ThrowIfNull(world);
        NumberCheck.ThrowIfOutside(stepSeconds, 0.00001f, 1f, nameof(stepSeconds));
        previous = current;
        float speed = velocity.Length();
        Turn(heading, velocity, stepSeconds);

        float wantedHeight = place.Y + settings.LookAbove;
        float height = current.Target.Y + ((wantedHeight - current.Target.Y) * GetShare(settings.SecondsToRise, stepSeconds));
        Vector3 target = place with { Y = height };

        float wantedDistance = settings.Distance + (settings.DistancePerSpeed * speed);
        distance += (wantedDistance - distance) * GetShare(settings.SecondsToTurn, stepSeconds);
        current = new Pose(target, KeepInFrontOfWalls(place, GetWantedPosition(target), world));
    }

    /// <summary>Gets the camera for drawing.</summary>
    /// <param name="blend">How far the drawn moment is between the last two steps, from <see cref="Frame.Blend"/>.</param>
    /// <returns>The camera for <see cref="Frame.UseCamera"/>. It is the same one each time.</returns>
    public Camera GetCamera(float blend)
    {
        Vector3 target = Vector3.Lerp(previous.Target, current.Target, blend);
        camera.FieldOfView = float.DegreesToRadians(settings.DegreesOfView);
        camera.LookFrom(Vector3.Lerp(previous.Position, current.Position, blend), target);
        return camera;
    }

    private void Turn(Vector3 heading, Vector3 velocity, float seconds)
    {
        if (LayFlat(heading) is not Vector3 wanted)
        {
            return;
        }

        // In a slide the car points into the corner, but the player has to see where it goes. Backward, it still looks ahead.
        if (LayFlat(velocity) is Vector3 way && velocity.Length() > SlowSpeed && Vector3.Dot(way, wanted) > 0f)
        {
            wanted = LayFlat(Vector3.Lerp(wanted, way, settings.LookAlongWay)) ?? wanted;
        }

        // Toward the opposite direction there is no shorter side, so the camera first turns to one of them.
        if (Vector3.Dot(Heading, wanted) < MostlyOpposite)
        {
            wanted = new Vector3(-Heading.Z, 0f, Heading.X);
        }

        Heading = LayFlat(Vector3.Lerp(Heading, wanted, GetShare(settings.SecondsToTurn, seconds))) ?? wanted;
    }

    private Vector3 GetWantedPosition(Vector3 target)
    {
        return target - (Heading * distance) + (Vector3.UnitY * settings.Height);
    }

    /// <summary>Looks from the thing back to the camera, and moves the camera closer when something is between them.</summary>
    private static Vector3 KeepInFrontOfWalls(Vector3 place, Vector3 position, PhysicsWorld world)
    {
        Vector3 way = position - place;
        float length = way.Length();

        if (world.LookAlong(place, way, length + WallMargin) is not LineHit hit)
        {
            return position;
        }

        return place + (way / length * MathF.Max(hit.Distance - WallMargin, WallMargin));
    }

    private static Vector3? LayFlat(Vector3 direction)
    {
        Vector3 flat = direction with { Y = 0f };
        float length = flat.Length();
        return length > 0.001f ? flat / length : null;
    }

    /// <summary>The part of the way that the camera goes in one step.</summary>
    private static float GetShare(float secondsNeeded, float seconds)
    {
        return seconds / (secondsNeeded + seconds);
    }

    /// <param name="Target">What the camera looks at.</param>
    /// <param name="Position">Where the camera is.</param>
    private readonly record struct Pose(Vector3 Target, Vector3 Position);
}
