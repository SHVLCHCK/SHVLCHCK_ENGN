// 261226_code
// 261226_documentation
namespace Shvlchck.Games.Roadworks.Driving;

/// <summary>Turns the pedals into a pull and a braking, and changes the gears.</summary>
internal sealed class Gearbox(EngineSettings settings)
{
    /// <summary>A car that is slower than this may change between forward and backward, in meters per second.</summary>
    private const float StandingSpeed = 0.5f;

    private float secondsUntilPull;

    /// <summary>The gear from 1, or 0 while the car drives backward.</summary>
    public int Gear { get; private set; } = 1;

    /// <summary>How much faster the car gets forward in one second. Below 0, it is pulled backward.</summary>
    public float Pull { get; private set; }

    /// <summary>How strongly the car brakes, from 0 to 1.</summary>
    public float Braking { get; private set; }

    /// <summary>True when no pedal is down.</summary>
    public bool IsCoasting { get; private set; }

    public void Reset()
    {
        Gear = 1;
        Pull = 0f;
        Braking = 0f;
        secondsUntilPull = 0f;
    }

    /// <param name="controls">What the driver does.</param>
    /// <param name="forwardSpeed">How fast the car drives forward. Below 0, it drives backward.</param>
    /// <param name="seconds">How much time has passed.</param>
    public void Step(in CarControls controls, float forwardSpeed, float seconds)
    {
        secondsUntilPull = MathF.Max(secondsUntilPull - seconds, 0f);
        IsCoasting = controls is { Throttle: <= 0f, Brake: <= 0f };
        bool drivesBackward = controls is { Throttle: <= 0f, Brake: > 0f } && forwardSpeed < StandingSpeed;
        bool rollsBackward = forwardSpeed < -StandingSpeed;

        if (drivesBackward)
        {
            Gear = 0;
            Pull = -controls.Brake * GetPull(settings.Reverse, -forwardSpeed);
            Braking = 0f;
            return;
        }

        // Backward, the throttle is the brake, until the car stands still.
        Braking = rollsBackward ? MathF.Max(controls.Throttle, controls.Brake) : controls.Brake;

        if (rollsBackward)
        {
            Pull = 0f;
            return;
        }

        ChangeGear(forwardSpeed);
        Pull = secondsUntilPull > 0f ? 0f : controls.Throttle * GetPull(settings.Gears[Gear - 1], forwardSpeed);
    }

    private void ChangeGear(float speed)
    {
        if (Gear == 0)
        {
            Gear = 1;
            return;
        }

        if (Gear < settings.Gears.Count && speed > settings.ShiftUpAt * settings.Gears[Gear - 1].TopSpeed)
        {
            Gear++;
            secondsUntilPull = settings.ShiftSeconds;
        }
        else if (Gear > 1 && speed < settings.ShiftDownAt * settings.Gears[Gear - 2].TopSpeed)
        {
            Gear--;
        }
    }

    /// <summary>A gear pulls nearly the same up to half of its top speed, then less and less, and not at all at the top.</summary>
    private static float GetPull(GearSettings gear, float speed)
    {
        float share = Math.Clamp(speed / gear.TopSpeed, 0f, 1f);
        return gear.Pull * (1f - (share * share * share));
    }
}
