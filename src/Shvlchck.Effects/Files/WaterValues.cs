// 261229_code
// 261229_documentation
using Shvlchck.Core;

namespace Shvlchck.Effects;

/// <summary>The values of water in the file of an effect. <see cref="EffectWater"/> uses them.</summary>
public sealed record WaterValues
{
    /// <summary>How high a wave can be for its length before it breaks. The command that checks files does not know the engine's own waves, so it is written here too.</summary>
    internal const float HighestWaveForLength = 1f / 7f;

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

    /// <summary>Gets how strong the net of light on the ground is, or null for none.</summary>
    [DataValue("How strong the net of light is that the sun throws through the ripples onto the ground. It is seen only where the sun shines and the water is not deep. 1 is as in a pool at noon. Without it, there is none, and the water costs less.", Minimum = 0, Maximum = 1)]
    public float? LightPatterns { get; init; }

    /// <summary>Gets how high the large waves are, or null for water without them.</summary>
    [DataValue("How high the large waves of a sea are, from the valley to the top, in units. A few are higher. Without it, the water has only ripples. It needs 'waveLength', and can be at most a seventh of it, because higher waves break.", Minimum = 0, Maximum = 1000)]
    public float? WaveHeight { get; init; }

    /// <summary>Gets how far it is from one large wave to the next.</summary>
    [DataValue("How far it is from the top of one large wave to the next, in units. There are smaller waves between them. Long waves run faster, as real ones do. It is needed with 'waveHeight'.", Minimum = 0.1, Maximum = 10000)]
    public float? WaveLength { get; init; }

    /// <summary>Gets how sharp the tops of the waves are, or null for 0.6.</summary>
    [DataValue("How sharp the tops of the waves are. 0 is round, and 1 is as sharp as in a storm, which also makes foam. Without it, this is 0.6.", Minimum = 0, Maximum = 1)]
    public float? WaveSteepness { get; init; }

    /// <summary>Gets where the waves run to, or null for 0.</summary>
    [DataValue("Where the waves run to, in degrees. 0 is to the right (+X), and 90 away from the viewer (-Z). Without it, this is 0.", Minimum = -360, Maximum = 360)]
    public float? WaveDegrees { get; init; }

    /// <summary>Gets how much the directions of the waves differ, or null for 60.</summary>
    [DataValue("How much the directions of the waves differ, in degrees. With 0, they are long straight lines, and with 180, the sea is without order. Without it, this is 60.", Minimum = 0, Maximum = 360)]
    public float? WaveSpread { get; init; }

    /// <summary>Gets how fast a river flows, or null for water that stands still.</summary>
    [DataValue("How fast a river flows where it is as wide as usual, in units each second. It is faster in the middle and in narrow places. A quiet river has 0.6 and rapids 3. The game brings the way of the river. Without it, the water stands still.", Minimum = 0, Maximum = 100)]
    public float? FlowSpeed { get; init; }

    /// <summary>Gets how much foam there is, or null for 1.</summary>
    [DataValue("How much foam there is on the tops of steep waves, behind rocks and below falls. Without it, this is 1.", Minimum = 0, Maximum = 3)]
    public float? Foam { get; init; }

    /// <summary>Gets the name of the color of foam, or null for nearly white.</summary>
    [DataValue("The name of the color of foam. Without it, it is nearly white.")]
    public string? FoamColor { get; init; }

    /// <summary>Gets the name of the color of the light in the tops of waves, or null for a green blue.</summary>
    [DataValue("The name of the color of the light that comes through the thin tops of waves. Without it, this is a green blue.")]
    public string? CrestColor { get; init; }

    internal IEnumerable<(string ValueName, string? Color)> GetColorNames()
    {
        return [("deepColor", DeepColor), ("foamColor", FoamColor), ("crestColor", CrestColor)];
    }
}
