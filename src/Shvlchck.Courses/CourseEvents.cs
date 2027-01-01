// 270101_code
// 270101_documentation
namespace Shvlchck.Courses;

/// <summary>What happened on a course in one step of the game, such as for a sound or a message. Several things can happen at once.</summary>
[Flags]
public enum CourseEvents
{
    /// <summary>Nothing.</summary>
    None = 0,

    /// <summary>A checkpoint counted that was not the finish of a round or of the course.</summary>
    Checkpoint = 1,

    /// <summary>A round ended. <see cref="CourseClock.LastLapSeconds"/> has its time.</summary>
    Lap = 2,

    /// <summary>The course ended at its finish.</summary>
    Finish = 4,

    /// <summary>A checkpoint was left out that has to come first.</summary>
    Missed = 8,

    /// <summary>The time ran out.</summary>
    TimeIsUp = 16,

    /// <summary>A clock with a limit shows another whole second, such as for a sound near the end.</summary>
    NewSecond = 32,
}
