// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Courses;

/// <summary>How the checkpoints of a course lead to its finish.</summary>
[JsonConverter(typeof(DataEnumConverter<CourseKind>))]
public enum CourseKind
{
    /// <summary>Rounds, such as on a race track. Checkpoint 0 is the start line and the finish, and every checkpoint counts in turn.</summary>
    Rounds,

    /// <summary>A way from a start to the last checkpoint, which is the finish. Every checkpoint counts in turn, and none can be left out.</summary>
    EachInTurn,

    /// <summary>A way from a start to the last checkpoint, which is the finish. Others can be left out, but nobody can go back to one.</summary>
    Forward,

    /// <summary>A place where the checkpoints can be touched in any order, such as a cave. The last one is the finish.</summary>
    AnyOrder,
}
