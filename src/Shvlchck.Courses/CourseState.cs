// 270101_code
// 270101_documentation
namespace Shvlchck.Courses;

/// <summary>Where somebody is between the start and the end of a course.</summary>
public enum CourseState
{
    /// <summary>The clock stands still and waits for <see cref="CourseClock.Start"/>.</summary>
    Ready,

    /// <summary>The clock runs.</summary>
    Running,

    /// <summary>The finish was reached.</summary>
    Finished,

    /// <summary>The time ran out before the finish.</summary>
    TimeIsUp,
}
