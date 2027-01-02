// 270102_code
// 270102_documentation
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>
/// What moves in a <see cref="DeepPicture"/>, and how much. Everything that is left out stands still. Places go from 0, 0 for the upper left corner of the
/// painting to 1, 1 for the lower right one, and sizes are parts of its height.
/// </summary>
public sealed record DeepPictureLook
{
    /// <summary>How many fogs a picture can have.</summary>
    public const int MostFogs = 4;

    /// <summary>How many lights a picture can have.</summary>
    public const int MostLights = 8;

    /// <summary>How many parts of a picture can float.</summary>
    public const int MostFloats = 16;

    /// <summary>A picture in which nothing moves.</summary>
    internal static readonly DeepPictureLook Empty = new();

    /// <summary>Gets the depth that stays where it is when the view moves.</summary>
    [DataValue("The depth that stays where it is when the view moves, from 0 for the farthest to 1 for the nearest. Left out, it is 0.", Minimum = 0, Maximum = 1)]
    public float? Still { get; init; }

    /// <summary>Gets how the clouds drift.</summary>
    [DataValue("How the clouds drift where the guide has green. Left out, they stand still.")]
    public DeepClouds? Clouds { get; init; }

    /// <summary>Gets how the water falls.</summary>
    [DataValue("How the water falls where the guide has blue. Left out, it stands still.")]
    public DeepFalls? Falls { get; init; }

    /// <summary>Gets the fog, from the back to the front.</summary>
    [DataValue("The fog between the things, from the back to the front. There can be 4.")]
    public IReadOnlyList<DeepFog>? Fogs { get; init; }

    /// <summary>Gets the lights that breathe.</summary>
    [DataValue("The lights that breathe, such as a window or a fire. There can be 8.")]
    public IReadOnlyList<DeepLight>? Lights { get; init; }

    /// <summary>Gets the parts of the painting that float a little.</summary>
    [DataValue("The parts of the painting that float a little, such as a rock in the air. There can be 16.")]
    public IReadOnlyList<DeepFloat>? Floats { get; init; }

    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotPart(Still ?? 0f, nameof(Still));
        Clouds?.ThrowIfImpossible();
        Falls?.ThrowIfImpossible();
        ThrowIfTooMany(Fogs?.Count ?? 0, MostFogs, nameof(Fogs));
        ThrowIfTooMany(Lights?.Count ?? 0, MostLights, nameof(Lights));
        ThrowIfTooMany(Floats?.Count ?? 0, MostFloats, nameof(Floats));

        // Counting does not make garbage, as going through an interface would.
        for (int index = 0; index < (Fogs?.Count ?? 0); index++)
        {
            Fogs![index].ThrowIfImpossible();
        }

        for (int index = 0; index < (Lights?.Count ?? 0); index++)
        {
            Lights![index].ThrowIfImpossible();
        }

        for (int index = 0; index < (Floats?.Count ?? 0); index++)
        {
            Floats![index].ThrowIfImpossible();
        }
    }

    private static void ThrowIfTooMany(int count, int most, string name)
    {
        if (count > most)
        {
            throw new ArgumentException($"{name} has {count} entries, but a picture can have at most {most}.", name);
        }
    }
}

/// <summary>How the clouds of a <see cref="DeepPicture"/> drift.</summary>
public sealed record DeepClouds
{
    /// <summary>Gets how far they drift to the right in a second, as a part of the height of the painting.</summary>
    [DataValue("How far they drift to the right in a second, as a part of the height of the painting. Below 0, they drift to the left. 0.004 is calm.", Minimum = -0.1, Maximum = 0.1)]
    public required float Aside { get; init; }

    /// <summary>Gets how far they rise in a second.</summary>
    [DataValue("How far they rise in a second, in the same way. Below 0, they sink.", Minimum = -0.1, Maximum = 0.1)]
    public required float Up { get; init; }

    /// <summary>Gets how much they whirl, from 0 for all the same way to 1.</summary>
    [DataValue("How much they whirl, from 0 for all the same way to 1.", Minimum = 0, Maximum = 1)]
    public required float Whirl { get; init; }

    /// <summary>Gets how long a cloud drifts before it is mixed with one that begins anew, in seconds.</summary>
    [DataValue("How long a cloud drifts before it is softly mixed with one that begins anew, in seconds. The longer, the more the painting is stretched.", Minimum = 0.5, Maximum = 60)]
    public required float Seconds { get; init; }

    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfOutside(Aside, -0.1f, 0.1f, nameof(Aside));
        NumberCheck.ThrowIfOutside(Up, -0.1f, 0.1f, nameof(Up));
        NumberCheck.ThrowIfNotPart(Whirl, nameof(Whirl));
        NumberCheck.ThrowIfOutside(Seconds, 0.5f, 60f, nameof(Seconds));
    }
}

/// <summary>How the water of a <see cref="DeepPicture"/> falls.</summary>
public sealed record DeepFalls
{
    /// <summary>Gets how far it falls in a second, as a part of the height of the painting.</summary>
    [DataValue("How far it falls in a second, as a part of the height of the painting.", Minimum = 0, Maximum = 2)]
    public required float Speed { get; init; }

    /// <summary>Gets how long a drop falls before it is mixed with one that begins anew, in seconds.</summary>
    [DataValue("How long a part of it falls before it is softly mixed with one that begins anew, in seconds.", Minimum = 0.1, Maximum = 10)]
    public required float Seconds { get; init; }

    /// <summary>Gets the color of the bright streaks that run down.</summary>
    [DataValue("The color of the bright streaks that run down in it.")]
    public required Color Color { get; init; }

    /// <summary>Gets how strong the streaks are.</summary>
    [DataValue("How strong the streaks are.", Minimum = 0, Maximum = 1)]
    public required float Strength { get; init; }

    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfOutside(Speed, 0f, 2f, nameof(Speed));
        NumberCheck.ThrowIfOutside(Seconds, 0.1f, 10f, nameof(Seconds));
        NumberCheck.ThrowIfNotPart(Strength, nameof(Strength));
    }
}

/// <summary>A bank of fog in a <see cref="DeepPicture"/>. Things that are nearer stand in front of it.</summary>
public sealed record DeepFog
{
    /// <summary>Gets how near it is, from 0 to 1.</summary>
    [DataValue("How near it is, from 0 for behind everything to 1 for in front of everything.", Minimum = 0, Maximum = 1)]
    public required float Depth { get; init; }

    /// <summary>Gets where its middle is, from the top.</summary>
    [DataValue("Where its middle is, from 0 for the top of the painting to 1 for the lower edge.", Minimum = -1, Maximum = 2)]
    public required float Y { get; init; }

    /// <summary>Gets how far it reaches up and down from there.</summary>
    [DataValue("How far it reaches up and down from there, as a part of the height of the painting.", Minimum = 0.01, Maximum = 2)]
    public required float Reach { get; init; }

    /// <summary>Gets its color.</summary>
    [DataValue("Its color.")]
    public required Color Color { get; init; }

    /// <summary>Gets how much it hides where it is thickest.</summary>
    [DataValue("How much it hides where it is thickest, from 0 to 1.", Minimum = 0, Maximum = 1)]
    public required float Strength { get; init; }

    /// <summary>Gets how large its swathes are, as a part of the height of the painting.</summary>
    [DataValue("How large its swathes are, as a part of the height of the painting.", Minimum = 0.02, Maximum = 5)]
    public required float Size { get; init; }

    /// <summary>Gets how far it drifts to the right in a second. Below 0, it drifts to the left.</summary>
    [DataValue("How far it drifts to the right in a second, as a part of the height of the painting. Below 0, it drifts to the left.", Minimum = -1, Maximum = 1)]
    public required float Speed { get; init; }

    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotPart(Depth, nameof(Depth));
        NumberCheck.ThrowIfOutside(Y, -1f, 2f, nameof(Y));
        NumberCheck.ThrowIfOutside(Reach, 0.01f, 2f, nameof(Reach));
        NumberCheck.ThrowIfNotPart(Strength, nameof(Strength));
        NumberCheck.ThrowIfOutside(Size, 0.02f, 5f, nameof(Size));
        NumberCheck.ThrowIfOutside(Speed, -1f, 1f, nameof(Speed));
    }
}

/// <summary>A light in a <see cref="DeepPicture"/> that breathes. It makes what is bright in the painting brighter, and a little the air around it.</summary>
public sealed record DeepLight
{
    /// <summary>Gets how far its middle is from the left side, from 0 to 1.</summary>
    [DataValue("How far its middle is from the left side, as a part of the width of the painting.", Minimum = 0, Maximum = 1)]
    public required float X { get; init; }

    /// <summary>Gets how far its middle is from the top, from 0 to 1.</summary>
    [DataValue("How far its middle is from the top, as a part of the height of the painting.", Minimum = 0, Maximum = 1)]
    public required float Y { get; init; }

    /// <summary>Gets how far it reaches to the left and to the right, as a part of the height of the painting.</summary>
    [DataValue("How far it reaches to the left and to the right, as a part of the height of the painting.", Minimum = 0.005, Maximum = 3)]
    public required float Width { get; init; }

    /// <summary>Gets how far it reaches up and down, as a part of the height of the painting.</summary>
    [DataValue("How far it reaches up and down, as a part of the height of the painting.", Minimum = 0.005, Maximum = 3)]
    public required float Height { get; init; }

    /// <summary>Gets how far it is turned to the left, in degrees.</summary>
    [DataValue("How far it is turned to the left, in degrees, such as for a slanting crack. Left out, it is upright.", Minimum = -180, Maximum = 180)]
    public float? Turn { get; init; }

    /// <summary>Gets its color.</summary>
    [DataValue("Its color.")]
    public required Color Color { get; init; }

    /// <summary>Gets how strong it is when it is weakest.</summary>
    [DataValue("How strong it is when it is weakest.", Minimum = 0, Maximum = 2)]
    public required float Least { get; init; }

    /// <summary>Gets how strong it is when it is strongest.</summary>
    [DataValue("How strong it is when it is strongest.", Minimum = 0, Maximum = 2)]
    public required float Most { get; init; }

    /// <summary>Gets how long one breath takes, in seconds.</summary>
    [DataValue("How long one breath takes, in seconds.", Minimum = 0.5, Maximum = 60)]
    public required float Seconds { get; init; }

    /// <summary>Gets how much of it is in the air, where the painting is dark, from 0 to 1.</summary>
    [DataValue("How much of it is also in the air, where the painting is dark. Left out, it is 0.15.", Minimum = 0, Maximum = 1)]
    public float? Air { get; init; }

    /// <summary>Gets the flashes that it has from time to time, or null for none.</summary>
    [DataValue("The flashes that it has from time to time, such as lightning. Players with calm pictures never see them. Left out, there are none.")]
    public DeepFlash? Flash { get; init; }

    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotPart(X, nameof(X));
        NumberCheck.ThrowIfNotPart(Y, nameof(Y));
        NumberCheck.ThrowIfOutside(Width, 0.005f, 3f, nameof(Width));
        NumberCheck.ThrowIfOutside(Height, 0.005f, 3f, nameof(Height));
        NumberCheck.ThrowIfOutside(Turn ?? 0f, -180f, 180f, nameof(Turn));
        NumberCheck.ThrowIfOutside(Least, 0f, 2f, nameof(Least));
        NumberCheck.ThrowIfOutside(Most, 0f, 2f, nameof(Most));
        NumberCheck.ThrowIfOutside(Seconds, 0.5f, 60f, nameof(Seconds));
        NumberCheck.ThrowIfNotPart(Air ?? 0f, nameof(Air));
        Flash?.ThrowIfImpossible();
    }
}

/// <summary>Flashes that a <see cref="DeepLight"/> has from time to time, such as lightning in a cloud.</summary>
public sealed record DeepFlash
{
    /// <summary>Gets how much stronger the light is in such a moment.</summary>
    [DataValue("How much stronger the light is in such a moment.", Minimum = 0, Maximum = 2)]
    public required float Strength { get; init; }

    /// <summary>Gets how long one takes, in seconds.</summary>
    [DataValue("How long one takes, in seconds.", Minimum = 0.2, Maximum = 10)]
    public required float Seconds { get; init; }

    /// <summary>Gets how much time there is for each one. When it comes in this time is different each time.</summary>
    [DataValue("How much time there is for each one, in seconds. The moment in it is different each time.", Minimum = 2, Maximum = 600)]
    public required float SecondsBetween { get; init; }

    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfOutside(Strength, 0f, 2f, nameof(Strength));
        NumberCheck.ThrowIfOutside(Seconds, 0.2f, 10f, nameof(Seconds));
        NumberCheck.ThrowIfOutside(SecondsBetween, 2f, 600f, nameof(SecondsBetween));
    }
}

/// <summary>A part of a <see cref="DeepPicture"/> that floats a little. What is around it gives way softly, so nobody sees an edge.</summary>
public sealed record DeepFloat
{
    /// <summary>Gets how far its middle is from the left side, from 0 to 1.</summary>
    [DataValue("How far its middle is from the left side, as a part of the width of the painting.", Minimum = 0, Maximum = 1)]
    public required float X { get; init; }

    /// <summary>Gets how far its middle is from the top, from 0 to 1.</summary>
    [DataValue("How far its middle is from the top, as a part of the height of the painting.", Minimum = 0, Maximum = 1)]
    public required float Y { get; init; }

    /// <summary>Gets how large it is from its middle to its edge, as a part of the height of the painting.</summary>
    [DataValue("How large it is from its middle to its edge, as a part of the height of the painting. What gives way around it is as wide again.", Minimum = 0.005, Maximum = 1)]
    public required float Size { get; init; }

    /// <summary>Gets how far it moves from its place at most, as a part of the height of the painting.</summary>
    [DataValue("How far it moves from its place at most, as a part of the height of the painting. A tenth of 'size' looks good.", Minimum = 0, Maximum = 0.1)]
    public required float Way { get; init; }

    /// <summary>Gets how long it takes up and down again, in seconds.</summary>
    [DataValue("How long it takes up and down again, in seconds.", Minimum = 1, Maximum = 120)]
    public required float Seconds { get; init; }

    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotPart(X, nameof(X));
        NumberCheck.ThrowIfNotPart(Y, nameof(Y));
        NumberCheck.ThrowIfOutside(Size, 0.005f, 1f, nameof(Size));
        NumberCheck.ThrowIfOutside(Way, 0f, 0.1f, nameof(Way));
        NumberCheck.ThrowIfOutside(Seconds, 1f, 120f, nameof(Seconds));
    }
}
