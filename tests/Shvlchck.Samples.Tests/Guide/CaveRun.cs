// 270101_code
// 270101_documentation
using Shvlchck.Courses;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Somebody runs through a cave with flags, and has to be at the exit before the time is up. It shows the clock without a car.</summary>
internal sealed class CaveRun
{
    private static readonly CourseRules Rules = new() { Kind = CourseKind.Forward, SecondsAllowed = 60f };

    private readonly float[] flags;

    /// <param name="flags">Where the flags stand, from left to right. The last one is the exit.</param>
    public CaveRun(params float[] flags)
    {
        this.flags = flags;
        Clock = new CourseClock(Rules, flags.Length);
        Clock.Start();
    }

    public CourseClock Clock { get; }

    /// <summary>Gets where the runner is.</summary>
    public float Runner { get; private set; }

    public void Step(float speed, float seconds)
    {
        Clock.Step(seconds);
        Runner += speed * seconds;

        for (int flag = 0; flag < flags.Length; flag++)
        {
            if (MathF.Abs(flags[flag] - Runner) < 0.5f)
            {
                Clock.Pass(flag);
            }
        }
    }

    public void Fall()
    {
        Runner = Clock.Return() is int flag ? flags[flag] : 0f;
    }
}
