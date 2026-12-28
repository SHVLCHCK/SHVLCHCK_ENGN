// 261228_code
// 261228_documentation
using Shvlchck.Games.WellSpoken.Files;

namespace Shvlchck.Games.WellSpoken.Showing;

/// <summary>Hair that stays behind when the head moves, swings past it when the head stops, and comes to rest.</summary>
internal sealed class Swinging(SwingingNumbers numbers, int stepsPerSecond)
{
    private float speed;

    /// <summary>How far it is to the side, from -1 for left to 1 for right.</summary>
    public float Value { get; private set; }

    /// <param name="headSpeed">How fast the head goes to the right, in pixels each second.</param>
    public void Step(float headSpeed)
    {
        float seconds = 1f / stepsPerSecond;
        float strength = MathF.Tau / numbers.SecondsPerSwing;
        float goal = Math.Clamp(-headSpeed / numbers.FullSpeed, -1f, 1f);

        // The speed changes first and moves the value then, so the swinging never grows by itself.
        speed += ((goal - Value) * strength * strength * seconds) - (2f * numbers.Friction * strength * speed * seconds);
        Value = Math.Clamp(Value + (speed * seconds), -1f, 1f);
    }

    public void Stop()
    {
        Value = 0f;
        speed = 0f;
    }
}
