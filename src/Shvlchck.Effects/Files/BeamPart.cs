// 261228_code
// 261228_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Effects;

/// <summary>A line from the place of the effect to another one, such as a beam or lightning. Both can move.</summary>
/// <remarks>The game says with <see cref="PlayingEffect.ReachTo"/> where it ends, and with <see cref="PlayingEffect.ReachAlong"/> over which places it jumps.</remarks>
public sealed record BeamPart : EffectPart
{
    /// <summary>The longest list of places over which it jumps.</summary>
    internal const int MostJumps = 8;

    /// <summary>The most forks.</summary>
    internal const int MostForks = 12;

    /// <summary>Gets what way it takes.</summary>
    [DataValue("What way it takes: 'straight', 'bent' to one side, or ragged as 'lightning'.")]
    public required BeamForm Form { get; init; }

    /// <summary>Gets the name of the color of its soft edge.</summary>
    [DataValue("The name of the color of its soft edge.")]
    public required string Color { get; init; }

    /// <summary>Gets the name of the color of its middle, or null for the same.</summary>
    [DataValue("The name of the color of its bright middle. Without it, it has one color.")]
    public string? HotColor { get; init; }

    /// <summary>Gets how wide it is.</summary>
    [DataValue("How wide it is with its soft edge. A curve goes on for 'seconds'.", Minimum = 0, Maximum = 100, CanUseCurve = true)]
    public required Amount Width { get; init; }

    /// <summary>Gets how wide its middle is, or null for 0.35.</summary>
    [DataValue("How wide its bright middle is, as a part of the width. Without it, this is 0.35.", Minimum = 0, Maximum = 1)]
    public float? Core { get; init; }

    /// <summary>Gets how solid it is, or null for fully.</summary>
    [DataValue("How solid it is. A curve goes on for 'seconds'.", Minimum = 0, Maximum = 1, CanUseCurve = true)]
    public Amount? Opacity { get; init; }

    /// <summary>Gets for how long it is there, in seconds, or null.</summary>
    [DataValue("For how long it is there, in seconds. Without it, it is there until the game ends the effect.", Minimum = 0.02, Maximum = 600)]
    public float? Seconds { get; init; }

    /// <summary>Gets how long it takes from one end to the other, in seconds, or null for at once.</summary>
    [DataValue("How long it takes until it reaches its other end, in seconds. Without it, it is there at once.", Minimum = 0.01, Maximum = 60)]
    public float? GrowSeconds { get; init; }

    /// <summary>Gets how long it is when the game does not say where it ends, or null for 6.</summary>
    [DataValue("How long it is when the game does not say where it ends. It then goes in the direction of the effect. Without it, this is 6.", Minimum = 0.1, Maximum = 1000)]
    public float? Reach { get; init; }

    /// <summary>Gets the pattern that runs along it, or null for none.</summary>
    [DataValue("The pattern that runs along a straight or bent one, such as 'pulses', 'strands', 'waves' or 'crosses'. Without it, it is even.")]
    public EffectPattern? Pattern { get; init; }

    /// <summary>Gets how often the pattern comes in one unit of the world, or null for 1.</summary>
    [DataValue("How often the pattern comes in one unit of the world. Without it, this is 1.", Minimum = 0.05, Maximum = 50)]
    public float? Repeat { get; init; }

    /// <summary>Gets how fast the pattern runs to the other end, in units each second, or null for not at all.</summary>
    [DataValue("How fast the pattern runs to the other end, in units each second. Below 0 it runs back, as if the beam sucked something in.", Minimum = -100, Maximum = 100)]
    public float? Flow { get; init; }

    /// <summary>Gets how far the middle of a bent one is aside, as a part of its length, or null for 0.2.</summary>
    [DataValue("How far up the middle of a bent one is, as a part of its length. Below 0 it hangs down. Without it, this is 0.2.", Minimum = -2, Maximum = 2)]
    public float? Bend { get; init; }

    /// <summary>Gets how much it swings like a rope, or null for not at all.</summary>
    [DataValue("How much a straight or bent one swings like a rope.", Minimum = 0, Maximum = 1)]
    public float? Wobble { get; init; }

    /// <summary>Gets how wide it is at its start, or null for 1.</summary>
    [DataValue("How wide it is at its start, as a part of its width. Without it, this is 1, and 0 is a point.", Minimum = 0, Maximum = 10)]
    public float? StartWidth { get; init; }

    /// <summary>Gets how wide it is at its end, or null for 1.</summary>
    [DataValue("How wide it is at its end, as a part of its width. Without it, this is 1, and 0 is a point.", Minimum = 0, Maximum = 10)]
    public float? EndWidth { get; init; }

    /// <summary>Gets how large the light at its start is, or null for none.</summary>
    [DataValue("How large the round light at its start is.", Minimum = 0, Maximum = 100)]
    public float? StartGlow { get; init; }

    /// <summary>Gets how large the light at its end is, or null for none.</summary>
    [DataValue("How large the round light at its end is, and at each place where lightning jumps on.", Minimum = 0, Maximum = 100)]
    public float? EndGlow { get; init; }

    /// <summary>Gets how ragged lightning is, or null for 0.5.</summary>
    [DataValue("How ragged lightning is. Without it, this is 0.5.", Minimum = 0, Maximum = 2)]
    public float? Jagged { get; init; }

    /// <summary>Gets how many forks lightning has, or null for none.</summary>
    [DataValue("How many forks lightning has.", Minimum = 0, Maximum = MostForks)]
    public int? Forks { get; init; }

    /// <summary>Gets how often lightning takes another way in one second, or null for never.</summary>
    [DataValue("How often lightning takes another way in one second. Without it, it stays as it is.", Minimum = 0.1, Maximum = 5)]
    public float? WaysPerSecond { get; init; }

    /// <summary>Gets how long it waits before it jumps on, in seconds, or null for not at all.</summary>
    [DataValue("How many seconds it takes until it jumps on from each place to the next, when the game gives several.", Minimum = 0, Maximum = 10)]
    public float? JumpSeconds { get; init; }

    /// <summary>Gets how much of its light can go away while it flickers, or null for a steady one.</summary>
    [DataValue("How much of its light can go away while it flickers. Without it, it is steady.", Minimum = 0, Maximum = 1)]
    public float? Flicker { get; init; }

    /// <summary>Gets how often its brightness changes in one second, or null for 3.</summary>
    [DataValue("How often its brightness changes in one second while it flickers. Without it, this is 3. More than 5 can make people ill.", Minimum = 0.1, Maximum = 5)]
    public float? ChangesPerSecond { get; init; }

    /// <summary>Gets how bright it is, or null for 1.</summary>
    [DataValue("How bright it is. 1 is as bright as by day, which also counts without this value. More than 1 is brighter than white, which only a game with bright light can show.", Minimum = 0, Maximum = 100)]
    public float? Shine { get; init; }

    /// <summary>Gets how strong the soft light around it is, or null for none.</summary>
    [DataValue("How strong the soft light around it is, in a game with effects of light.", Minimum = 0, Maximum = 1)]
    public float? Halo { get; init; }

    internal override PartImportance UsualImportance => PartImportance.High;

    internal override IEnumerable<(string ValueName, string? Color)> GetColorNames()
    {
        return [("color", Color), ("hotColor", HotColor)];
    }

    internal override IEnumerable<(string ValueName, Amount? Amount)> GetCurvedAmounts()
    {
        return [("width", Width), ("opacity", Opacity)];
    }
}

/// <summary>What way a <see cref="BeamPart"/> takes.</summary>
[JsonConverter(typeof(DataEnumConverter<BeamForm>))]
public enum BeamForm
{
    /// <summary>The shortest way.</summary>
    Straight,

    /// <summary>A round way to one side.</summary>
    Bent,

    /// <summary>A ragged way that can have forks.</summary>
    Lightning,
}
