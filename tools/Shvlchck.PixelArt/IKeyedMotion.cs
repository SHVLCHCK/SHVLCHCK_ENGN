// 270101_code
// 270101_documentation
namespace Shvlchck.PixelArt;

/// <summary>A movement that is made from key poses of a whole body, whether it is seen from above or from the side.</summary>
internal interface IKeyedMotion : IMotionTiming
{
    /// <summary>Gets the movement that usually comes before, or null.</summary>
    string? After { get; }

    /// <summary>Gets every list with key poses. Each list has an order of its own.</summary>
    IReadOnlyList<IReadOnlyList<IKeyPose>> KeyLists { get; }
}

/// <summary>What every key pose of a whole body has.</summary>
internal interface IKeyPose
{
    /// <summary>Gets the picture.</summary>
    float At { get; }

    /// <summary>Gets the movement that it copies a pose from, or null.</summary>
    string? CopiedMotion { get; }
}
