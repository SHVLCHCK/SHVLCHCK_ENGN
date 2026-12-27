// 261227_code
// 261227_documentation
namespace Shvlchck.Cars;

/// <summary>What a car can hit with its body. Its wheels only roll, and hit nothing.</summary>
public enum HitKind
{
    /// <summary>Another car, or another body of the physics world.</summary>
    OtherBody,

    /// <summary>Something that pushes the car more sideways than up.</summary>
    Wall,

    /// <summary>Something that pushes the car up more than sideways.</summary>
    Ground,
}
