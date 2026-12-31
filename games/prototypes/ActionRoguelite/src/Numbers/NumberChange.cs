// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Games.ActionRoguelite.Numbers;

/// <summary>What one thing or upgrade does to one number.</summary>
internal sealed record NumberChange
{
    [DataValue("The number that it changes, which is one of the 'numbers' of this file.")]
    public required string Number { get; init; }

    [DataValue("What it adds, such as 1, or -1 to take something away. Leave it out when it only multiplies.")]
    public float? Add { get; init; }

    [DataValue("What it multiplies by, such as 1.1 for a tenth more. All that is added counts first. Leave it out when it only adds.", Minimum = 0)]
    public float? Times { get; init; }

    /// <summary>Gets whether it does nothing at all, which is always a mistake.</summary>
    [JsonIgnore]
    public bool IsIdle => (Add ?? 0f) == 0f && (Times ?? 1f) == 1f;
}
