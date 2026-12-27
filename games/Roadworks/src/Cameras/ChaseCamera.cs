// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Graphics;
using Shvlchck.Physics;

namespace Shvlchck.Games.Roadworks.Cameras;

/// <summary>Follows something from behind, and turns with it. It does not know what it follows.</summary>
/// <remarks>Call <see cref="Follow"/> in each step, and <see cref="GetCamera"/> when drawing.</remarks>
internal sealed class ChaseCamera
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

    /// <param name="settings">How the camera follows.</param>
    /// <param name="place">Where the thing is.</param>
    /// <param name="heading">Which way it points.</param>
    public ChaseCamera(ChaseCameraSettings settings, Vector3 place, Vector3 heading)
    {
        this.settings = settings;
        JumpTo(place, heading);
    }

    /// <summary>The place in the middle of the picture.</summary>
    public Vector3 Target => current.Target;

    /// <summary>Where the camera itself is.</summary>
    public Vector3 Eye => current.Eye;

    /// <summary>The way on the ground in which the camera looks. Its length is 1.</summary>
    public Vector3 Heading { get; private set; }

    /// <summary>Changes to another view at once, without moving there.</summary>
    public void UseSettings(ChaseCameraSettings newSettings, Vector3 place)
    {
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
        current = new Pose(target, GetWantedEye(target));
        previous = current;
    }

    /// <summary>Moves the camera a part of the way to where it should be. Call it once in each step.</summary>
    /// <param name="place">Where the thing is.</param>
    /// <param name="heading">Which way it points.</param>
    /// <param name="velocity">How fast it moves, and where to.</param>
    /// <param name="world">What can be between the camera and the thing.</param>
    /// <param name="seconds">How much time has passed.</param>
    public void Follow(Vector3 place, Vector3 heading, Vector3 velocity, PhysicsWorld world, float seconds)
    {
        previous = current;
        float speed = velocity.Length();
        Turn(heading, velocity, seconds);

        float wantedHeight = place.Y + settings.LookAbove;
        float height = current.Target.Y + ((wantedHeight - current.Target.Y) * GetShare(settings.SecondsToRise, seconds));
        Vector3 target = place with { Y = height };

        float wantedDistance = settings.Distance + (settings.DistancePerSpeed * speed);
        distance += (wantedDistance - distance) * GetShare(settings.SecondsToTurn, seconds);
        current = new Pose(target, KeepInFrontOfWalls(place, GetWantedEye(target), world));
    }

    /// <summary>Gets the camera for drawing.</summary>
    /// <param name="blend">How far the drawn moment is between the last two steps, from <see cref="Frame.Blend"/>.</param>
    public Camera GetCamera(float blend)
    {
        Vector3 target = Vector3.Lerp(previous.Target, current.Target, blend);
        Vector3 way = target - Vector3.Lerp(previous.Eye, current.Eye, blend);
        float length = way.Length();
        Vector3 direction = way / length;
        float fieldOfView = float.DegreesToRadians(settings.DegreesOfView);
        camera.FieldOfView = fieldOfView;

        // The engine places a camera by its target and by how much it shows there. This height puts it at the eye.
        camera.ViewHeight = 2f * length * MathF.Tan(fieldOfView / 2f);
        camera.Target = target;
        camera.Rotation = Quaternion.CreateFromYawPitchRoll(
            MathF.Atan2(-direction.X, -direction.Z), MathF.Asin(Math.Clamp(direction.Y, -1f, 1f)), 0f);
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

    private Vector3 GetWantedEye(Vector3 target)
    {
        return target - (Heading * distance) + (Vector3.UnitY * settings.Height);
    }

    /// <summary>Looks from the thing back to the camera, and moves the camera closer when something is between them.</summary>
    private static Vector3 KeepInFrontOfWalls(Vector3 place, Vector3 eye, PhysicsWorld world)
    {
        Vector3 way = eye - place;
        float length = way.Length();

        if (world.LookAlong(place, way, length + WallMargin) is not LineHit hit)
        {
            return eye;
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
    /// <param name="Eye">Where the camera is.</param>
    private readonly record struct Pose(Vector3 Target, Vector3 Eye);
}
