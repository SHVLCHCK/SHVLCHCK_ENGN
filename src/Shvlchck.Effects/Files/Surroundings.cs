// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Effects;

/// <summary>The values of a mood in the file of an effect. <see cref="EffectMood"/> uses them.</summary>
public sealed record MoodValues
{
    /// <summary>Gets the name of the color of the light that is everywhere, or null for full white light.</summary>
    [DataValue("The name of the color of the light that is everywhere. Something white looks exactly like it. Without it, there is full light.")]
    public string? Light { get; init; }

    /// <summary>Gets the name of the color by which every color is multiplied, or null for none.</summary>
    [DataValue("The name of a color by which all others are multiplied, such as a pale orange for something warm.")]
    public string? Tint { get; init; }

    /// <summary>Gets how strong the colors are, or null for 1.</summary>
    [DataValue("How strong the colors are. 0 is gray, 1 changes nothing, and more is stronger.", Minimum = 0, Maximum = 5)]
    public float? Colorfulness { get; init; }

    /// <summary>Gets how far bright and dark are apart, or null for 1.</summary>
    [DataValue("How far bright and dark are apart. 1 changes nothing.", Minimum = 0, Maximum = 5)]
    public float? Contrast { get; init; }

    /// <summary>Gets how much darker the corners of the picture are, or null for not at all.</summary>
    [DataValue("How much darker the corners of the picture are. 1 makes them black.", Minimum = 0, Maximum = 1)]
    public float? DarkCorners { get; init; }

    internal IEnumerable<(string ValueName, string? Color)> GetColorNames()
    {
        return [("light", Light), ("tint", Tint)];
    }
}

/// <summary>The values of a sky in the file of an effect. <see cref="EffectSky"/> uses them.</summary>
public sealed record SkyValues
{
    /// <summary>Gets the name of the color straight up.</summary>
    [DataValue("The name of the color straight up.")]
    public required string Top { get; init; }

    /// <summary>Gets the name of the color at the horizon.</summary>
    [DataValue("The name of the color at the horizon. The haze has it too.")]
    public required string Horizon { get; init; }

    /// <summary>Gets the name of the color below the horizon.</summary>
    [DataValue("The name of the color below the horizon.")]
    public required string Below { get; init; }

    /// <summary>Gets how high the color of the horizon reaches, in degrees.</summary>
    [DataValue("How high the color of the horizon reaches, in degrees.", Minimum = 0.1, Maximum = 90)]
    public required float HorizonDegrees { get; init; }

    /// <summary>Gets how much the haze hides far away, or null for no haze.</summary>
    [DataValue("How much the haze hides very far away. 1 hides everything there, and without it there is no haze.", Minimum = 0, Maximum = 1)]
    public float? Haze { get; init; }

    /// <summary>Gets where the haze begins, or null for right at the camera.</summary>
    [DataValue("How far from the camera the haze begins.", Minimum = 0, Maximum = 100000)]
    public float? HazeStart { get; init; }

    /// <summary>Gets how much farther half of everything is hidden, or null for 100.</summary>
    [DataValue("How much farther away half is hidden. Without it, this is 100.", Minimum = 0.01, Maximum = 100000)]
    public float? HazeHalf { get; init; }

    /// <summary>Gets the name of the color of the sun.</summary>
    [DataValue("The name of the color of the sun.")]
    public required string Sun { get; init; }

    /// <summary>Gets how strong the sun is.</summary>
    [DataValue("How strong the sun is.", Minimum = 0, Maximum = 10)]
    public required float SunStrength { get; init; }

    /// <summary>Gets how high the sun stands, in degrees.</summary>
    [DataValue("How high the sun stands above the horizon, in degrees.", Minimum = 1, Maximum = 90)]
    public required float SunDegrees { get; init; }

    /// <summary>Gets the name of the color in the shade.</summary>
    [DataValue("The name of the color of the light in the shade.")]
    public required string Shade { get; init; }

    /// <summary>Gets how much light there is in the shade.</summary>
    [DataValue("How much light there is in the shade.", Minimum = 0, Maximum = 10)]
    public required float ShadeStrength { get; init; }

    internal IEnumerable<(string ValueName, string? Color)> GetColorNames()
    {
        return [("top", Top), ("horizon", Horizon), ("below", Below), ("sun", Sun), ("shade", Shade)];
    }
}
