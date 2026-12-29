// 261229_code
// 261229_documentation
using Shvlchck.Core;

namespace Shvlchck.Effects;

/// <summary>The values of water in the file of an effect. <see cref="EffectWater"/> uses them.</summary>
public sealed record WaterValues
{
    /// <summary>Gets the name of the color of deep water.</summary>
    [DataValue("The name of the color of water that is so deep that nobody sees its ground. It also says which light goes first: red in blue and green water, and blue in brown water.")]
    public required string DeepColor { get; init; }

    /// <summary>Gets the way through the water on which half of the light gets lost.</summary>
    [DataValue("On which way through the water half of the light gets lost, in units. A clear lake has 2 or more, and a muddy pond 0.1.", Minimum = 0.001, Maximum = 100000)]
    public required float ClearDistance { get; init; }

    /// <summary>Gets how strongly it mirrors, or null for 1.</summary>
    [DataValue("How strongly the water mirrors. 1 is as real water does, which also counts without this value. With 0, the world is not drawn a second time.", Minimum = 0, Maximum = 1)]
    public float? Mirror { get; init; }

    /// <summary>Gets how wide and high the picture in the mirror is, or null for 0.5.</summary>
    [DataValue("How wide and high the picture in the mirror is, as a part of the whole picture. Very calm water needs more than ripples do. Without it, this is 0.5.", Minimum = 0.1, Maximum = 1)]
    public float? MirrorSize { get; init; }

    /// <summary>Gets how steep the ripples are.</summary>
    [DataValue("How steep the ripples are. 0 is water like glass, and 1 a windy day.", Minimum = 0, Maximum = 1)]
    public required float RippleStrength { get; init; }

    /// <summary>Gets how long the largest ripples are, or null for 1.2.</summary>
    [DataValue("How long the largest ripples are, in units. There are smaller ones on them. Without it, this is 1.2.", Minimum = 0.01, Maximum = 1000)]
    public float? RippleSize { get; init; }

    /// <summary>Gets how fast the ripples run, or null for 0.7.</summary>
    [DataValue("How fast the ripples run. 1 is as fast as real ones when a unit is a meter. Without it, this is 0.7.", Minimum = 0, Maximum = 100)]
    public float? RippleSpeed { get; init; }

    /// <summary>Gets how much the wind comes in gusts, or null for 0.6.</summary>
    [DataValue("How much the wind comes in gusts. With 0, the ripples are the same everywhere, and with 1, some places are quite smooth. Without it, this is 0.6.", Minimum = 0, Maximum = 1)]
    public float? Gusts { get; init; }

    /// <summary>Gets how wide a gust is, or null for 9.</summary>
    [DataValue("How wide a gust is, in units. Without it, this is 9.", Minimum = 0.1, Maximum = 10000)]
    public float? GustSize { get; init; }

    /// <summary>Gets how much the ground is bent, or null for 1.</summary>
    [DataValue("How much ripples and rings bend the ground that is seen through the water. 1 is as real water does, which also counts without this value.", Minimum = 0, Maximum = 1)]
    public float? Bending { get; init; }

    /// <summary>Gets how strongly the lights glitter, or null for 1.</summary>
    [DataValue("How strongly the sun and lamps glitter on the water. 1 is as on real water, which also counts without this value.", Minimum = 0, Maximum = 10)]
    public float? Glitter { get; init; }

    /// <summary>Gets how deep the water is where its edge has faded in, or null for 0.08.</summary>
    [DataValue("How deep the water is where its edge has faded in, in units. 0 gives the shore a hard line. Without it, this is 0.08.", Minimum = 0, Maximum = 1000)]
    public float? ShoreDepth { get; init; }

    /// <summary>Gets how fast rings run, or null for 1.5.</summary>
    [DataValue("How far rings run over the water in one second, in units. Without it, this is 1.5.", Minimum = 0.01, Maximum = 1000)]
    public float? RingSpeed { get; init; }

    /// <summary>Gets after how many seconds rings are half as high, or null for 1.2.</summary>
    [DataValue("After how many seconds rings are half as high. Mud has little, and a calm pool much. Without it, this is 1.2.", Minimum = 0.01, Maximum = 600)]
    public float? RingHalfSeconds { get; init; }

    internal IEnumerable<(string ValueName, string? Color)> GetColorNames()
    {
        return [("deepColor", DeepColor)];
    }
}
