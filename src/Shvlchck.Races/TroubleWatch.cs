// 270101_code
// 270101_documentation
namespace Shvlchck.Races;

/// <summary>Notices when a computer driver does not get on: a car at an obstacle, on its roof, behind a wall, or on a wrong way.</summary>
/// <param name="habits">How patient the driver is.</param>
internal sealed class TroubleWatch(DriverHabits habits)
{
    /// <summary>A car that is slower than this stands, in meters per second.</summary>
    private const float StandingSpeed = 1f;

    /// <summary>A car has to get this much farther than ever before, in meters, to count as getting on.</summary>
    private const float LeastGain = 2f;

    private float secondsStanding;
    private float secondsToBackUp;
    private float secondsWithoutGain;
    private float farthest = float.NegativeInfinity;

    /// <summary>Whether the driver backs up now, away from what the car stands at.</summary>
    public bool IsBackingUp => secondsToBackUp > 0f;

    /// <summary>Whether backing up did not help, and the car has to be put back on the road.</summary>
    public bool HasGivenUp => secondsWithoutGain > habits.GiveUpSeconds;

    public void Step(float speed, float progress, float seconds)
    {
        secondsWithoutGain += seconds;

        if (progress > farthest + LeastGain)
        {
            farthest = progress;
            secondsWithoutGain = 0f;
        }

        if (IsBackingUp)
        {
            secondsToBackUp -= seconds;
            return;
        }

        secondsStanding = MathF.Abs(speed) < StandingSpeed ? secondsStanding + seconds : 0f;

        if (secondsStanding > habits.StuckSeconds)
        {
            secondsStanding = 0f;
            secondsToBackUp = habits.BackSeconds;
        }
    }

    /// <summary>Forgets everything, because the car was put somewhere else.</summary>
    public void Forget()
    {
        secondsStanding = 0f;
        secondsToBackUp = 0f;
        secondsWithoutGain = 0f;
        farthest = float.NegativeInfinity;
    }
}
