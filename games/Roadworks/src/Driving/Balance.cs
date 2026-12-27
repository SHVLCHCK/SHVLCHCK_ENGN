// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Physics;

namespace Shvlchck.Games.Roadworks.Driving;

/// <summary>Keeps a car on its wheels. It works only on how the car turns, so a wall can still stop it.</summary>
internal sealed class Balance(Body body, BalanceSettings settings)
{
    /// <summary>How fast a car that leans too far comes back, in radians per second.</summary>
    private const float ReturnSpeed = 1.5f;

    private readonly float leastUpright = (float)Math.Round(Math.Cos(double.DegreesToRadians(settings.MostDegrees)), 5);

    /// <param name="wheelsOnGround">How many wheels are on the ground.</param>
    /// <param name="seconds">How much time has passed.</param>
    public void Step(int wheelsOnGround, float seconds)
    {
        if (wheelsOnGround <= 1)
        {
            TurnLevel(seconds);
        }
        else
        {
            CalmTurning(seconds);
        }

        StopLeaning();
    }

    /// <summary>Turns a flying car level, so that it lands on its wheels.</summary>
    private void TurnLevel(float seconds)
    {
        Vector3 up = body.GetDirection(Vector3.UnitY);

        // Its length is the sine of the angle between the car and level, and turning around it brings the car back.
        Vector3 wayBack = Directions.GetSquareTo(up, Vector3.UnitY);
        Vector3 leaning = body.Spin - (Vector3.UnitY * body.Spin.Y);
        float strength = settings.Leveling;
        body.Spin += ((wayBack * strength * strength) - (leaning * 2f * strength)) * MathF.Min(seconds, 0.1f / MathF.Max(strength, 1f));
    }

    private void CalmTurning(float seconds)
    {
        Vector3 up = body.GetDirection(Vector3.UnitY);
        float turning = Directions.GetShare(body.Spin, up);
        body.Spin -= up * turning * MathF.Min(settings.Steadiness * seconds, 1f);
    }

    /// <summary>Whatever pushes the car, it leans no further than its limit.</summary>
    private void StopLeaning()
    {
        Vector3 up = body.GetDirection(Vector3.UnitY);

        if (up.Y >= leastUpright)
        {
            return;
        }

        // Upside down, every way back is as short as the others, so it turns around its own length.
        Vector3 axis = Directions.Normalize(Directions.GetSquareTo(up, Vector3.UnitY)) ?? body.GetDirection(Vector3.UnitZ);
        float speedBack = Directions.GetShare(body.Spin, axis);

        if (speedBack < ReturnSpeed)
        {
            body.Spin += axis * (ReturnSpeed - speedBack);
        }
    }
}
