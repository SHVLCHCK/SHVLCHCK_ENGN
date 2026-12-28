// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Voices;

/// <summary>How a feeling changes a voice, for data files. The voice itself stays as it is.</summary>
/// <remarks>A value that is left out in a file changes nothing.</remarks>
public sealed record Feeling
{
    /// <summary>The lowest and the highest that pitch and speed can be multiplied with.</summary>
    internal const float LeastFactor = 0.25f;

    internal const float MostFactor = 4f;

    /// <summary>Gets what the pitch is multiplied with. 1.1 is a little higher, and null leaves it as it is.</summary>
    [DataValue("What the pitch is multiplied with. 1.1 is a little higher than usual.", Minimum = LeastFactor, Maximum = MostFactor)]
    public float? Pitch { get; init; }

    /// <summary>Gets what the speed is multiplied with. 0.8 is slower, also in the pauses, and null leaves it as it is.</summary>
    [DataValue("What the speed is multiplied with. 0.8 is slower than usual.", Minimum = LeastFactor, Maximum = MostFactor)]
    public float? Speed { get; init; }

    /// <summary>Gets how much breath is added, from -1 to 1. The voice then has between 0 and 1. Null adds nothing.</summary>
    [DataValue("How much breath is added to the voice's own, which is from 0 to 1. 0.2 is a sigh.", Minimum = -1, Maximum = 1)]
    public float? Breath { get; init; }

    /// <summary>Gets what the loudness is multiplied with. 0.6 is quieter, and null leaves it as it is.</summary>
    [DataValue("What the loudness is multiplied with. 0.6 is quieter than usual.", Minimum = 0, Maximum = 2)]
    public float? Volume { get; init; }
}
