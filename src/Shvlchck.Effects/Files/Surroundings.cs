// 261229_code
// 261229_documentation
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

/// <summary>The values of a bright light in the file of an effect. <see cref="EffectBrightLight"/> uses them.</summary>
public sealed record BrightLightValues
{
    /// <summary>Gets how bright the picture is, or null for 1.</summary>
    [DataValue("How bright the picture is, like the exposure of a camera. 1 changes nothing, which also counts without this value.", Minimum = 0, Maximum = 1000)]
    public float? Brightness { get; init; }

    /// <summary>Gets at which brightness a screen shows its brightest, or null for 6.</summary>
    [DataValue("How many times brighter than white something must be to become the brightest that a screen can show. More shows more differences between bright things, but makes white a little darker. Without it, this is 6.", Minimum = 1, Maximum = 1000)]
    public float? WhiteFrom { get; init; }

    /// <summary>Gets how much bright things glare, or null for 0.1.</summary>
    [DataValue("How much very bright things glare over the picture, as they do in the eye. Without it, this is 0.1.", Minimum = 0, Maximum = 1)]
    public float? GlareStrength { get; init; }

    /// <summary>Gets how bright something must be to glare, or null for 1.</summary>
    [DataValue("How bright something must be to glare. 1 is white, which also counts without this value.", Minimum = 0, Maximum = 1000)]
    public float? GlareFrom { get; init; }

    /// <summary>Gets how bright the sun in the sky is, or null for no sun.</summary>
    [DataValue("How many times brighter than white the sun in the sky is. The game needs a sky and a light for it. Without it, no sun is seen.", Minimum = 0, Maximum = 1000)]
    public float? SunBrightness { get; init; }

    /// <summary>Gets how wide the sun is, in degrees, or null for 2.</summary>
    [DataValue("How wide the sun is, in degrees. Without it, this is 2.", Minimum = 0.1, Maximum = 90)]
    public float? SunDegrees { get; init; }

    /// <summary>Gets how much the eyes get used to the light, or null for not at all.</summary>
    [DataValue("How much the eyes get used to dark and bright places. 1 makes a night as bright as a day in the end, and without it they never change.", Minimum = 0, Maximum = 1)]
    public float? Eyes { get; init; }

    /// <summary>Gets how long the eyes need in the dark, in seconds, or null for 3.</summary>
    [DataValue("How long the eyes need until they see well in the dark, in seconds. Without it, this is 3.", Minimum = 0, Maximum = 600)]
    public float? SecondsToDark { get; init; }

    /// <summary>Gets how long the eyes need in bright light, in seconds, or null for 1.</summary>
    [DataValue("How long the eyes need until bright light does not dazzle anymore, in seconds. Without it, this is 1.", Minimum = 0, Maximum = 600)]
    public float? SecondsToBright { get; init; }

    /// <summary>Gets how many times brighter a dark picture can get, or null for 8.</summary>
    [DataValue("How many times brighter the eyes can make a dark picture. Without it, this is 8.", Minimum = 1, Maximum = 1000)]
    public float? MostBrighter { get; init; }

    /// <summary>Gets how many times darker a bright picture can get, or null for 8.</summary>
    [DataValue("How many times darker the eyes can make a bright picture. Without it, this is 8.", Minimum = 1, Maximum = 1000)]
    public float? MostDarker { get; init; }
}

/// <summary>The values of a background blur in the file of an effect. <see cref="EffectBlur"/> uses them.</summary>
public sealed record BlurValues
{
    /// <summary>Gets how far away the blur begins.</summary>
    [DataValue("How far from the camera the blur begins. Everything nearer is sharp.", Minimum = 0.01, Maximum = 100000)]
    public required float SharpUntil { get; init; }

    /// <summary>Gets how strong the blur is.</summary>
    [DataValue("How strong the blur is far away. A lot of it makes a world look like a small model.", Minimum = 0, Maximum = 1)]
    public required float Strength { get; init; }

    /// <summary>Gets where the blur begins after the focus moved, or null for a focus that stays.</summary>
    [DataValue("Where the blur begins when the game moves the focus. Without it, there is only one place for the focus.", Minimum = 0.01, Maximum = 100000)]
    public float? MovesTo { get; init; }

    /// <summary>Gets how long the focus takes to move, in seconds, or null for 1.</summary>
    [DataValue("How long the focus takes to move, in seconds. Without it, this is 1.", Minimum = 0, Maximum = 600)]
    public float? MoveSeconds { get; init; }
}
