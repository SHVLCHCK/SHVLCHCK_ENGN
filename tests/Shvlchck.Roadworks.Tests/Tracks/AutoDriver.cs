// 261227_code
// 261227_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Games.Roadworks.Driving;
using Shvlchck.Games.Roadworks.Roads;
using Shvlchck.Games.Roadworks.Tracks;

namespace Shvlchck.Roadworks.Tests.Tracks;

/// <summary>A driver for the tests that follows the middle of the road, and brakes before corners.</summary>
/// <remarks>It knows only the road and what the car is doing, and never the numbers of the car. A weaker car just takes longer.</remarks>
internal sealed class AutoDriver(Track track, Car car)
{
    /// <summary>How far ahead it looks for corners, in meters, and how far apart it looks.</summary>
    private const float BrakingView = 120f;
    private const float ViewStep = 4f;

    /// <summary>How strongly it wants to be pushed to the side in a corner, and how strongly it brakes.</summary>
    private const float SidePush = 8f;
    private const float Braking = 6f;

    /// <summary>What the driver does now.</summary>
    public CarControls Decide()
    {
        float distance = track.Line.FindNearest(car.Body.Position).Place.Distance;
        float speed = MathF.Max(car.ForwardSpeed, 0f);
        float allowedSpeed = GetAllowedSpeed(distance);
        float throttle = speed < allowedSpeed ? 1f : 0f;
        float brake = speed > allowedSpeed + 1f ? 0.7f : 0f;
        return new CarControls(throttle, brake, GetSteering(distance, speed));
    }

    /// <summary>Writes controls as one step of an input script, so that they can go through the keys of the game.</summary>
    public static string WriteScript(in CarControls controls)
    {
        (string Action, float Strength)[] actions =
        [
            ("throttle", controls.Throttle), ("brake", controls.Brake),
            ("steer-right", controls.Steering), ("steer-left", -controls.Steering),
        ];
        string[] pressed =
        [
            .. actions.Where(action => action.Strength > 0.01f)
                .Select(action => string.Create(CultureInfo.InvariantCulture, $"{action.Action} at {action.Strength:0.##}")),
        ];
        return pressed.Length == 0 ? "wait 1 step" : $"hold {string.Join(" and ", pressed)} for 1 step";
    }

    /// <summary>Steers toward a place on the road a little ahead, farther away when the car is fast.</summary>
    private float GetSteering(float distance, float speed)
    {
        Vector3 way = track.Line.GetPlace(distance + 5f + (speed * 0.4f)).Middle - car.Body.Position;
        Vector3 toRight = Vector3.Normalize(new Vector3(-car.Forward.Z, 0f, car.Forward.X));
        float angle = MathF.Atan2(Vector3.Dot(way, toRight), Vector3.Dot(way, car.Forward));
        return Math.Clamp(angle * 3f, -1f, 1f);
    }

    /// <summary>The speed from which the car can still slow down for every corner that it sees.</summary>
    private float GetAllowedSpeed(float distance)
    {
        float allowed = float.PositiveInfinity;

        for (float ahead = 0f; ahead < BrakingView; ahead += ViewStep)
        {
            RoadPlace place = track.Line.GetPlace(distance + ahead);
            RoadPlace next = track.Line.GetPlace(distance + ahead + ViewStep);
            float turn = MathF.Acos(Math.Clamp(Vector3.Dot(place.Forward, next.Forward), -1f, 1f));
            float cornerSpeedSquared = SidePush * ViewStep / MathF.Max(turn, 0.0001f);
            allowed = MathF.Min(allowed, MathF.Sqrt(cornerSpeedSquared + (2f * Braking * ahead)));
        }

        return allowed;
    }
}
