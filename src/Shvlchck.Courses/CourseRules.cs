// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Courses;

/// <summary>The rules of a course with checkpoints, for data files. A game puts them into a file of its own.</summary>
public sealed record CourseRules
{
    /// <summary>Gets how the checkpoints lead to the finish.</summary>
    [DataValue(
        "How the checkpoints lead to the finish. \"rounds\": again and again through all of them in turn. \"eachInTurn\": once through "
            + "all of them in turn. \"forward\": some can be left out. \"anyOrder\": they can be touched in any order.")]
    public required CourseKind Kind { get; init; }

    /// <summary>Gets how many rounds lead to the finish, or null for rounds without an end.</summary>
    [DataValue("How many rounds lead to the finish. Left out, the rounds have no end. Other courses do not use it.", Minimum = 1, Maximum = 1000)]
    public int? Laps { get; init; }

    /// <summary>Gets how long the course may take, or null for no limit.</summary>
    [DataValue("How many seconds there are to reach the finish. Left out, there is no limit.", Minimum = 1, Maximum = 100000)]
    public float? SecondsAllowed { get; init; }

    /// <summary>A file was checked by its schema already, but rules can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(Laps ?? 1, 1f, 1000f, nameof(Laps));
        NumberCheck.ThrowIfOutside(SecondsAllowed ?? 1f, 1f, 100000f, nameof(SecondsAllowed));
    }
}
