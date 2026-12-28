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
