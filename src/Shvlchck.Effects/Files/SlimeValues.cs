// 261229_code
// 261229_documentation
using Shvlchck.Core;

namespace Shvlchck.Effects;

/// <summary>The values of slime in the file of an effect. <see cref="EffectSlime"/> uses them.</summary>
public sealed record SlimeValues
{
    /// <summary>So many drops can be in the puddle. The rest of those that a slime can have hang and fall.</summary>
    internal const int MostInPuddle = 32;

    /// <summary>Gets the name of the color of the slime.</summary>
    [DataValue("The name of the color of the slime.")]
    public required string Color { get; init; }

    /// <summary>Gets the name of the color of its edge, or null for a dark green.</summary>
    [DataValue("The name of the color of its edge. Without it, this is a dark green.")]
    public string? EdgeColor { get; init; }

    /// <summary>Gets the name of the color of the light on it, or null for a pale green.</summary>
    [DataValue("The name of the color of the light on it, and of its hottest places when it has 'heat'. Without it, this is a pale green.")]
    public string? ShineColor { get; init; }

    /// <summary>Gets of how many drops the puddle is made.</summary>
    [DataValue("Of how many drops the puddle is made. They flow into each other, so more of them make it fuller.", Minimum = 1, Maximum = MostInPuddle)]
    public required int Drops { get; init; }

    /// <summary>Gets how large the drops are.</summary>
    [DataValue("How large the drops are from the middle to the edge, in units.", Minimum = 0.02, Maximum = 100)]
    public required float DropSize { get; init; }

    /// <summary>Gets how wide the puddle is.</summary>
    [DataValue("How wide the puddle is, in units.", Minimum = 0.1, Maximum = 1000)]
    public required float Width { get; init; }

    /// <summary>Gets how high lumps rise out of it, or null for 0.6.</summary>
    [DataValue("How high lumps rise out of the puddle, in units. When they rise high enough, they come off for a moment. Without it, this is 0.6.", Minimum = 0, Maximum = 100)]
    public float? Rise { get; init; }

    /// <summary>Gets after how many seconds a drop falls from the ceiling, or null for never.</summary>
    [DataValue("After about how many seconds the next drop falls, when the game gives the slime a ceiling. Without it, none falls.", Minimum = 0.5, Maximum = 600)]
    public float? DripSeconds { get; init; }

    /// <summary>Gets how far one can see through it, or null for 0.2.</summary>
    [DataValue("How well one sees through it. 0 is not at all, and 1 leaves only its edge and its light. Without it, this is 0.2.", Minimum = 0, Maximum = 1)]
    public float? Clearness { get; init; }

    /// <summary>Gets how wide its edge is, or null for 0.06.</summary>
    [DataValue("How wide its edge is, in units. In pixel art, this is at least one pixel. Without it, this is 0.06.", Minimum = 0, Maximum = 10)]
    public float? EdgeWidth { get; init; }

    /// <summary>Gets how strong the light on it is, or null for 0.8.</summary>
    [DataValue("How strong the light on it is. Without it, this is 0.8.", Minimum = 0, Maximum = 1)]
    public float? Shine { get; init; }

    /// <summary>Gets how much of it glows, or null for none.</summary>
    [DataValue("How much of it glows, as lava does. Without it, none does.", Minimum = 0, Maximum = 1)]
    public float? Heat { get; init; }

    /// <summary>Gets how bright what glows is, or null for 1.</summary>
    [DataValue("How bright the glowing places are. More than 1 needs the bright light of a game. Without it, this is 1.", Minimum = 0, Maximum = 20)]
    public float? Brightness { get; init; }

    /// <summary>Gets how strong the soft light around what glows is, or null for none.</summary>
    [DataValue("How strong the soft light around the glowing places is. Without it, there is none.", Minimum = 0, Maximum = 1)]
    public float? Halo { get; init; }

    internal IEnumerable<(string ValueName, string? Color)> GetColorNames()
    {
        return [("color", Color), ("edgeColor", EdgeColor), ("shineColor", ShineColor)];
    }
}
