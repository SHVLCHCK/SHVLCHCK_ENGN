// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Numbers;

/// <summary>What one upgrade or one thing does to one number, for data files.</summary>
public sealed record NumberChange
{
    /// <summary>Gets the name of the number that it changes.</summary>
    [DataValue("The name of the number that it changes.")]
    public required string Number { get; init; }

    /// <summary>Gets what it adds, or null when it only multiplies.</summary>
    [DataValue("What it adds, such as 1, or -1 to take something away. Leave it out when it only multiplies.")]
    public float? Add { get; init; }

    /// <summary>Gets what it multiplies by, or null when it only adds.</summary>
    [DataValue("What it multiplies by, such as 1.1 for a tenth more. All that is added counts first. Leave it out when it only adds.", Minimum = 0)]
    public float? Times { get; init; }

    /// <summary>Gets whether it does nothing at all, which is always a mistake.</summary>
    [JsonIgnore]
    public bool IsIdle => (Add ?? 0f) == 0f && (Times ?? 1f) == 1f;
}
