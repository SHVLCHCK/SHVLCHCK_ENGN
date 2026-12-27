// 261226_code
// 261226_documentation
namespace Shvlchck.Games.Roadworks.Driving;

/// <summary>Turns the front wheels bit by bit, and less far the faster the car is.</summary>
internal sealed class SteeringGear(SteeringSettings settings)
{
    private readonly float slowTurn = GetTurn(settings.SlowDegrees);
    private readonly float fastTurn = GetTurn(settings.FastDegrees);

    /// <summary>Where the steering wheel is now, from -1 for the left to 1 for the right.</summary>
    public float Position { get; private set; }

    /// <summary>
    /// How far a front wheel points to the right for each meter that it points forward. It is the tangent of the angle.
    /// </summary>
    public float Turn { get; private set; }

    public void Reset()
    {
        Position = 0f;
        Turn = 0f;
    }

    /// <param name="wanted">Where the driver wants the steering wheel, from -1 to 1.</param>
    /// <param name="speed">How fast the car is, forward or backward.</param>
    /// <param name="seconds">How much time has passed.</param>
    public void Step(float wanted, float speed, float seconds)
    {
        bool goesToMiddle = MathF.Abs(wanted) < MathF.Abs(Position) || (wanted * Position) < 0f;
        float secondsNeeded = goesToMiddle ? settings.SecondsToMiddle : settings.SecondsToSide;
        float mostChange = secondsNeeded > 0f ? seconds / secondsNeeded : 2f;
        Position += Math.Clamp(wanted - Position, -mostChange, mostChange);
        float fastShare = Math.Clamp(speed / settings.FastSpeed, 0f, 1f);
        Turn = Position * (slowTurn + ((fastTurn - slowTurn) * fastShare));
    }

    /// <summary>Rounded to a few digits, so that it is the same on every computer.</summary>
    private static float GetTurn(float degrees)
    {
        return (float)Math.Round(Math.Tan(double.DegreesToRadians(degrees)), 5);
    }
}
