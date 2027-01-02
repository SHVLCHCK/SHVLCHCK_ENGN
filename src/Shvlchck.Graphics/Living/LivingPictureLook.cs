// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>What moves in a <see cref="LivingPicture"/>, and how much. Everything that is left out stands still.</summary>
public sealed record LivingPictureLook
{
    /// <summary>A picture in which nothing moves.</summary>
    internal static readonly LivingPictureLook Still = new();

    /// <summary>Gets how the view moves over the picture.</summary>
    [DataValue("How the view moves over the picture. It never shows anything beside it. Left out, one sees all of the picture, and the view stands still.")]
    public LivingView? View { get; init; }

    /// <summary>Gets how the picture bends.</summary>
    [DataValue("How the picture bends, such as in water. Left out, it does not.")]
    public LivingRipple? Ripple { get; init; }

    /// <summary>Gets the soft light that breathes in the picture.</summary>
    [DataValue("A soft light that gets stronger and weaker. It is all that is left when movements are calm. Left out, there is none.")]
    public LivingGlow? Glow { get; init; }

    /// <summary>Gets the small things that drift by.</summary>
    [DataValue("Small things that drift by, such as embers. Left out, there are none.")]
    public LivingBits? Bits { get; init; }

    /// <summary>Gets the color of glowing eyes that have none of their own, or null when they do not glow.</summary>
    [DataValue("The color of glowing eyes that have none of their own. Left out, those do not glow.")]
    public Color? EyeColor { get; init; }

    internal void ThrowIfImpossible()
    {
        View?.ThrowIfImpossible();
        Ripple?.ThrowIfImpossible();
        Glow?.ThrowIfImpossible();
        Bits?.ThrowIfImpossible();
    }
}

/// <summary>How the view of a <see cref="LivingPicture"/> moves over it.</summary>
public sealed record LivingView
{
    internal const float HighestZoom = 4f;

    /// <summary>Gets how large the picture is when one sees the most of it. 1 shows all of it, and leaves no room to move.</summary>
    [DataValue("How large the picture is when one sees the most of it. 1 shows all of it, and then leaves no room to move.", Minimum = 1, Maximum = HighestZoom)]
    public required float LeastZoom { get; init; }

    /// <summary>Gets how large the picture is when one sees the least of it.</summary>
    [DataValue("How large the picture is when one sees the least of it. It is never less than 'leastZoom'.", Minimum = 1, Maximum = HighestZoom)]
    public required float GreatestZoom { get; init; }

    /// <summary>Gets how fast the view moves. At 1, it takes about 20 seconds to the side and back.</summary>
    [DataValue("How fast the view moves. At 1, it takes about 20 seconds to the side and back.", Minimum = 0, Maximum = 10)]
    public required float Speed { get; init; }

    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfOutside(LeastZoom, 1f, HighestZoom, nameof(LeastZoom));
        NumberCheck.ThrowIfOutside(GreatestZoom, 1f, HighestZoom, nameof(GreatestZoom));
        NumberCheck.ThrowIfOutside(Speed, 0f, 10f, nameof(Speed));
    }
}

/// <summary>How a <see cref="LivingPicture"/> bends.</summary>
public sealed record LivingRipple
{
    internal const float MostStrength = 0.1f;

    /// <summary>Gets in which way it bends.</summary>
    [DataValue("In which way the picture bends.")]
    public required LivingRippleForm Form { get; init; }

    /// <summary>Gets how far it bends, as a part of the picture.</summary>
    [DataValue("How far it bends, as a part of the picture. 0.01 is easy to see, and a face stands it.", Minimum = 0, Maximum = MostStrength)]
    public required float Strength { get; init; }

    /// <summary>Gets how many waves are on the picture from the top to the bottom.</summary>
    [DataValue("How many waves are on the picture from the top to the bottom.", Minimum = 0, Maximum = 40)]
    public required float Waves { get; init; }

    /// <summary>Gets how many waves go by in a second.</summary>
    [DataValue("How many waves go by in a second.", Minimum = 0, Maximum = 10)]
    public required float Speed { get; init; }

    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfOutside(Strength, 0f, MostStrength, nameof(Strength));
        NumberCheck.ThrowIfOutside(Waves, 0f, 40f, nameof(Waves));
        NumberCheck.ThrowIfOutside(Speed, 0f, 10f, nameof(Speed));
    }
}

/// <summary>In which way a <see cref="LivingPicture"/> bends. LivingPicture.frag.hlsl uses the same numbers.</summary>
[JsonConverter(typeof(DataEnumConverter<LivingRippleForm>))]
public enum LivingRippleForm
{
    /// <summary>Waves that cross each other, as if one looked through water.</summary>
    Water = 0,

    /// <summary>Uneven waves that rise, like the air above a fire.</summary>
    Heat = 1,

    /// <summary>The upper part swings from side to side, and the lower edge stands still, like grass in the wind.</summary>
    Sway = 2,
}

/// <summary>A soft light that breathes in a <see cref="LivingPicture"/>.</summary>
public sealed record LivingGlow
{
    /// <summary>Gets its color.</summary>
    [DataValue("The color of the light.")]
    public required Color Color { get; init; }

    /// <summary>Gets how strong it is when it is weakest, from 0 to 1.</summary>
    [DataValue("How strong the light is when it is weakest.", Minimum = 0, Maximum = 1)]
    public required float Least { get; init; }

    /// <summary>Gets how strong it is when it is strongest, from 0 to 1.</summary>
    [DataValue("How strong the light is when it is strongest.", Minimum = 0, Maximum = 1)]
    public required float Most { get; init; }

    /// <summary>Gets how long one breath takes, in seconds.</summary>
    [DataValue("How long one breath takes, in seconds.", Minimum = 0.5, Maximum = 60)]
    public required float Seconds { get; init; }

    /// <summary>Gets how far it reaches, as a part of the height of the picture.</summary>
    [DataValue("How far it reaches from the middle of the picture, as a part of the height of the picture.", Minimum = 0.05, Maximum = 2)]
    public required float Reach { get; init; }

    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotPart(Least, nameof(Least));
        NumberCheck.ThrowIfNotPart(Most, nameof(Most));
        NumberCheck.ThrowIfOutside(Seconds, 0.5f, 60f, nameof(Seconds));
        NumberCheck.ThrowIfOutside(Reach, 0.05f, 2f, nameof(Reach));
    }
}

/// <summary>Small things that drift over a <see cref="LivingPicture"/>.</summary>
public sealed record LivingBits
{
    /// <summary>The shader has room for this many.</summary>
    internal const int MostBits = 16;

    /// <summary>Gets what they look like.</summary>
    [DataValue("What they look like.")]
    public required LivingBitForm Form { get; init; }

    /// <summary>Gets where they go.</summary>
    [DataValue("Where they go.")]
    public required LivingBitWay Way { get; init; }

    /// <summary>Gets their color.</summary>
    [DataValue("Their color, or the color in their middle.")]
    public required Color Color { get; init; }

    /// <summary>Gets the color at their edge, or null for the same.</summary>
    [DataValue("The color at their edge. Left out, it is the same.")]
    public Color? EdgeColor { get; init; }

    /// <summary>Gets how many there are at the same time.</summary>
    [DataValue("How many there are at the same time.", Minimum = 1, Maximum = MostBits)]
    public required int Count { get; init; }

    /// <summary>Gets how large they are, as a part of the height of the picture.</summary>
    [DataValue("How large they are from the middle to the edge, as a part of the height of the picture. Each is a little larger or smaller.", Minimum = 0.001, Maximum = 0.5)]
    public required float Size { get; init; }

    /// <summary>Gets how fast they are, in heights of the picture in a second.</summary>
    [DataValue("How many heights of the picture they go in a second. Each is a little faster or slower.", Minimum = 0.001, Maximum = 5)]
    public required float Speed { get; init; }

    /// <summary>Gets how much one sees of them, from 0 to 1.</summary>
    [DataValue("How much one sees of them.", Minimum = 0, Maximum = 1)]
    public required float Strength { get; init; }

    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfOutside(Count, 1, MostBits, nameof(Count));
        NumberCheck.ThrowIfOutside(Size, 0.001f, 0.5f, nameof(Size));
        NumberCheck.ThrowIfOutside(Speed, 0.001f, 5f, nameof(Speed));
        NumberCheck.ThrowIfNotPart(Strength, nameof(Strength));
    }
}

/// <summary>What the small things in a <see cref="LivingPicture"/> look like. LivingPicture.frag.hlsl uses the same numbers.</summary>
[JsonConverter(typeof(DataEnumConverter<LivingBitForm>))]
public enum LivingBitForm
{
    /// <summary>A point of light with a soft edge, such as an ember, a firefly or dust in the sun.</summary>
    Spark = 0,

    /// <summary>A thin ring with a bright spot.</summary>
    Bubble = 1,

    /// <summary>A leaf that tumbles. It gives no light.</summary>
    Leaf = 2,

    /// <summary>A soft flame with a tail, such as a ghost light.</summary>
    Wisp = 3,
}

/// <summary>Where the small things in a <see cref="LivingPicture"/> go.</summary>
[JsonConverter(typeof(DataEnumConverter<LivingBitWay>))]
public enum LivingBitWay
{
    /// <summary>From the lower edge to the upper one.</summary>
    Up,

    /// <summary>From the upper edge to the lower one.</summary>
    Down,

    /// <summary>From the left to the right.</summary>
    Aside,

    /// <summary>In a spiral toward the middle.</summary>
    Inward,
}

/// <summary>A band of light that sweeps over a <see cref="LivingPicture"/> from time to time, such as on a rare card.</summary>
public sealed record LivingShine
{
    /// <summary>Gets its color.</summary>
    [DataValue("The color of the light.")]
    public required Color Color { get; init; }

    /// <summary>Gets how strong it is, from 0 to 1.</summary>
    [DataValue("How strong the light is.", Minimum = 0, Maximum = 1)]
    public required float Strength { get; init; }

    /// <summary>Gets how wide it is, as a part of the height of the picture.</summary>
    [DataValue("How wide the band is, as a part of the height of the picture.", Minimum = 0.01, Maximum = 1)]
    public required float Width { get; init; }

    /// <summary>Gets how long it takes from one side to the other, in seconds.</summary>
    [DataValue("How long it takes from one side to the other, in seconds.", Minimum = 0.1, Maximum = 60)]
    public required float Seconds { get; init; }

    /// <summary>Gets how long it takes until the next one begins, in seconds.</summary>
    [DataValue("How long it takes from the beginning of one to the beginning of the next, in seconds.", Minimum = 0.5, Maximum = 600)]
    public required float SecondsBetween { get; init; }

    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotPart(Strength, nameof(Strength));
        NumberCheck.ThrowIfOutside(Width, 0.01f, 1f, nameof(Width));
        NumberCheck.ThrowIfOutside(Seconds, 0.1f, 60f, nameof(Seconds));
        NumberCheck.ThrowIfOutside(SecondsBetween, 0.5f, 600f, nameof(SecondsBetween));
    }
}

/// <summary>A place in a <see cref="LivingPicture"/> that glows and pulses, such as an eye or a gem.</summary>
public sealed record LivingEye
{
    /// <summary>The shader has room for this many on one picture.</summary>
    internal const int MostEyes = 4;

    /// <summary>Gets how far it is from the left side, as a part of the width of the picture.</summary>
    [DataValue("How far it is from the left side, as a part of the width of the picture.", Minimum = 0, Maximum = 1)]
    public required float X { get; init; }

    /// <summary>Gets how far it is from the top, as a part of the height of the picture.</summary>
    [DataValue("How far it is from the top, as a part of the height of the picture.", Minimum = 0, Maximum = 1)]
    public required float Y { get; init; }

    /// <summary>Gets how large it is from the middle to the edge, as a part of the height of the picture.</summary>
    [DataValue("How large it is from the middle to the edge, as a part of the height of the picture.", Minimum = 0.002, Maximum = 0.5)]
    public required float Size { get; init; }

    /// <summary>Gets its color, or null for the one of the look.</summary>
    [DataValue("Its color. Left out, it is the 'eyeColor' of the look.")]
    public Color? Color { get; init; }

    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotPart(X, nameof(X));
        NumberCheck.ThrowIfNotPart(Y, nameof(Y));
        NumberCheck.ThrowIfOutside(Size, 0.002f, 0.5f, nameof(Size));
    }
}
