// 261229_code
// 261229_documentation
using Shvlchck.Core;

namespace Shvlchck.Effects;

/// <summary>The values of jelly in the file of an effect. <see cref="EffectJelly"/> uses them.</summary>
public sealed record JellyValues
{
    /// <summary>Gets how far it gives way.</summary>
    [DataValue("How far it gives way when it lands, is pushed or is hit. 1 is like jelly, 0.3 like rubber, and 0 is stiff.", Minimum = 0, Maximum = 3)]
    public required float Softness { get; init; }

    /// <summary>Gets how often it wobbles in one second, or null for 2.6.</summary>
    [DataValue("How often it wobbles to and fro in one second. Large things wobble slowly. Without it, this is 2.6.", Minimum = 0.2, Maximum = 12)]
    public float? WobblesPerSecond { get; init; }

    /// <summary>Gets after how many seconds it wobbles half as far, or null for 0.35.</summary>
    [DataValue("After how many seconds it wobbles only half as far. Without it, this is 0.35.", Minimum = 0.05, Maximum = 10)]
    public float? HalfSeconds { get; init; }

    /// <summary>Gets the name of the color in which its picture is drawn, or null for that of the picture.</summary>
    [DataValue("The name of a color that is multiplied with the picture, so a white picture gets this color. Without it, the picture stays as it is.")]
    public string? Color { get; init; }

    internal IEnumerable<(string ValueName, string? Color)> GetColorNames()
    {
        return [("color", Color)];
    }
}
