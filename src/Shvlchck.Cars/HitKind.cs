// 261227_code
// 261228_documentation
namespace Shvlchck.Cars;

/// <summary>What a car can hit with its body. Its wheels only roll, and hit nothing.</summary>
public enum HitKind
{
    /// <summary>Another car, or another body of the physics world.</summary>
    OtherBody,

    /// <summary>Something that is steeper than 60 degrees from flat, and so pushes the car mostly sideways.</summary>
    Wall,

    /// <summary>Something that is tilted at most 60 degrees from flat, and so pushes the car at least half upward.</summary>
    Ground,
}
