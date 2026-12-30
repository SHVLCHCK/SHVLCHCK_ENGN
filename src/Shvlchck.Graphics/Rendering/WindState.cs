// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Rendering;

/// <summary>What a <see cref="Wind"/> remembers from one step to the next. It counts in double, so that it is still exact after days.</summary>
internal record struct WindState
{
    /// <summary>How fast it blows on average along X and Z.</summary>
    public Vector2 Velocity;

    /// <summary>How uneven it is.</summary>
    public float Gusts;

    /// <summary>How far it has carried its gusts.</summary>
    public double CarriedX;
    public double CarriedZ;

    /// <summary>How far it has blown, whatever the direction was.</summary>
    public double Way;

    /// <summary>How far things have gone to and fro, in radians.</summary>
    public double Flutter;

    public static WindState Mix(in WindState before, in WindState after, float share)
    {
        return new WindState
        {
            Velocity = Vector2.Lerp(before.Velocity, after.Velocity, share),
            Gusts = float.Lerp(before.Gusts, after.Gusts, share),
            CarriedX = double.Lerp(before.CarriedX, after.CarriedX, share),
            CarriedZ = double.Lerp(before.CarriedZ, after.CarriedZ, share),
            Way = double.Lerp(before.Way, after.Way, share),
            Flutter = double.Lerp(before.Flutter, after.Flutter, share),
        };
    }
}
