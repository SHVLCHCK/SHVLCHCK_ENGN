// 261229_code
// 261229_documentation
using Shvlchck.Core;

namespace Shvlchck.Effects;

/// <summary>The values of a sky in the file of an effect. <see cref="EffectSky"/> uses them.</summary>
/// <remarks>Either <see cref="Hour"/> says what the sky and the light look like, or the file says it itself.</remarks>
public sealed record SkyValues
{
    /// <summary>Gets the time of the day in hours, or null for a sky whose colors the file says itself.</summary>
    [DataValue("The time of the day in hours, such as 6 for sunrise, 18 for sunset and 24 for midnight. The sky, the light and the shadows then follow from it, and the file has no colors for them. Without it, the file must have 'top', 'horizon', 'below', 'horizonDegrees', 'sun', 'sunStrength', 'sunDegrees', 'shade' and 'shadeStrength'.", Minimum = 0, Maximum = 24)]
    public float? Hour { get; init; }

    /// <summary>Gets how many seconds a whole day takes, or null when the time stands still.</summary>
    [DataValue("How many seconds a whole day takes. Without it, the time stands still. It needs 'hour', which says when the day begins.", Minimum = 1, Maximum = 86400)]
    public float? DaySeconds { get; init; }

    /// <summary>Gets the name of the color straight up.</summary>
    [DataValue("The name of the color straight up.")]
    public string? Top { get; init; }

    /// <summary>Gets the name of the color at the horizon.</summary>
    [DataValue("The name of the color at the horizon. The haze and the fog on the ground have it too.")]
    public string? Horizon { get; init; }

    /// <summary>Gets the name of the color below the horizon.</summary>
    [DataValue("The name of the color below the horizon.")]
    public string? Below { get; init; }

    /// <summary>Gets how high the color of the horizon reaches, in degrees.</summary>
    [DataValue("How high the color of the horizon reaches, in degrees.", Minimum = 0.1, Maximum = 90)]
    public float? HorizonDegrees { get; init; }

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
    public string? Sun { get; init; }

    /// <summary>Gets how strong the sun is.</summary>
    [DataValue("How strong the sun is. With 'hour', it is that at noon, and without it 0.85 then.", Minimum = 0, Maximum = 10)]
    public float? SunStrength { get; init; }

    /// <summary>Gets how high the sun stands, in degrees.</summary>
    [DataValue("How high the sun stands above the horizon, in degrees. With 'hour', it is that at noon, and without it 55 then.", Minimum = 1, Maximum = 90)]
    public float? SunDegrees { get; init; }

    /// <summary>Gets where the sun stands, or null for behind the viewer.</summary>
    [DataValue("Where the sun stands, in degrees. 0 is to the right (+X), 90 away from the viewer (-Z), and 180 to the left. With 'hour', it is that at noon. Seen from the viewer, the sun rises 90 degrees to the left of that and sets 90 degrees to the right. Without it, the sun is behind the viewer on the left.", Minimum = -360, Maximum = 360)]
    public float? SunToward { get; init; }

    /// <summary>Gets how wide the sun in the sky is, in degrees, or null for no sun to see.</summary>
    [DataValue("How wide the sun in the sky is, in degrees. The real one has 0.5, which looks small. Without it, no sun is seen, but with 'hour' it has 2.", Minimum = 0.1, Maximum = 90)]
    public float? SunWidth { get; init; }

    /// <summary>Gets how strong the glow around the sun is, or null for 1.</summary>
    [DataValue("How strong the glow in the sky around the sun is. Without it, this is 1. It needs 'sunWidth' or 'hour'.", Minimum = 0, Maximum = 5)]
    public float? SunGlow { get; init; }

    /// <summary>Gets the name of the color in the shade.</summary>
    [DataValue("The name of the color of the light in the shade.")]
    public string? Shade { get; init; }

    /// <summary>Gets how much light there is in the shade.</summary>
    [DataValue("How much light there is in the shade. With 'hour', it is that at noon, and without it 0.42 then.", Minimum = 0, Maximum = 10)]
    public float? ShadeStrength { get; init; }

    /// <summary>Gets how strong the light of the moon is, or null for 0.28.</summary>
    [DataValue("How strong the light of the moon is at midnight. Without it, this is 0.28. It needs 'hour', because a moon stands opposite the sun.", Minimum = 0, Maximum = 10)]
    public float? MoonStrength { get; init; }

    /// <summary>Gets how wide the moon is, in degrees, or null for 3.</summary>
    [DataValue("How wide the moon is, in degrees. Without it, this is 3. It needs 'hour'.", Minimum = 0.1, Maximum = 90)]
    public float? MoonWidth { get; init; }

    /// <summary>Gets the phase of the moon, or null for a full one.</summary>
    [DataValue("The phase of the moon: 0 is a new moon, 0.25 the first half, 0.5 a full moon, and 1 the next new one. Without it, the moon is full. It needs 'hour'.", Minimum = 0, Maximum = 1)]
    public float? MoonPhase { get; init; }

    /// <summary>Gets how bright the stars are, or null for the usual.</summary>
    [DataValue("How bright the stars are. 1 is a clear night. With 'hour', they are seen only at night, and this is 1 without it. Without both, there are none.", Minimum = 0, Maximum = 5)]
    public float? Stars { get; init; }

    /// <summary>Gets how many stars there are, or null for 0.6.</summary>
    [DataValue("How many stars there are. 1 is a sky far from any town. Without it, this is 0.6.", Minimum = 0, Maximum = 1)]
    public float? StarAmount { get; init; }

    /// <summary>Gets how much the stars twinkle, or null for 0.4.</summary>
    [DataValue("How much the stars twinkle. Without it, this is 0.4.", Minimum = 0, Maximum = 1)]
    public float? StarTwinkle { get; init; }

    /// <summary>Gets how bright the Milky Way is, or null for 0.4.</summary>
    [DataValue("How bright the band of the Milky Way is. Without it, this is 0.4.", Minimum = 0, Maximum = 1)]
    public float? MilkyWay { get; init; }

    /// <summary>Gets how much of the sky the clouds cover, or null for no clouds.</summary>
    [DataValue("How much of the sky the clouds cover. 0.4 is a fine day and 1 a gray one. With 'hour', many clouds take light from the sun. Without it, there are none.", Minimum = 0, Maximum = 1)]
    public float? Clouds { get; init; }

    /// <summary>Gets how large the clouds are, or null for 1.</summary>
    [DataValue("How large the clouds are. 2 is twice as wide. Without it, this is 1.", Minimum = 0.05, Maximum = 20)]
    public float? CloudSize { get; init; }

    /// <summary>Gets how soft the clouds are, or null for 0.2.</summary>
    [DataValue("How soft the clouds are. 0 is heaps with a clear edge, and 1 thin veils. Without it, this is 0.2.", Minimum = 0, Maximum = 1)]
    public float? CloudSoftness { get; init; }

    /// <summary>Gets how thick the clouds are, or null for 0.6.</summary>
    [DataValue("How thick the clouds are. With 0, one sees through them, and with 1 they are dark in their middle. Without it, this is 0.6.", Minimum = 0, Maximum = 1)]
    public float? CloudThickness { get; init; }

    /// <summary>Gets how fast the clouds move, or null for 1.</summary>
    [DataValue("How fast the clouds move. 1 is a light wind, which also counts without this value.", Minimum = 0, Maximum = 100)]
    public float? CloudSpeed { get; init; }

    /// <summary>Gets where the clouds move to, in degrees, or null for 0.</summary>
    [DataValue("Where the clouds move to, in degrees. 0 is to the right (+X), and 90 away from the viewer (-Z). Without it, this is 0.", Minimum = -360, Maximum = 360)]
    public float? CloudDegrees { get; init; }

    /// <summary>Gets the name of the color of clouds in the light, or null for white.</summary>
    [DataValue("The name of the color of the clouds where they have light. Without it, they are white. With 'hour', the time says it.")]
    public string? CloudColor { get; init; }

    /// <summary>Gets the name of the color of clouds in the shade, or null for a gray blue.</summary>
    [DataValue("The name of the color of the clouds where they have no light. Without it, this is a gray blue. With 'hour', the time says it.")]
    public string? CloudShade { get; init; }

    /// <summary>Gets how strong the northern lights are, or null for none.</summary>
    [DataValue("How strong the northern lights are. 1 is a good night for them. Without it, there are none.", Minimum = 0, Maximum = 5)]
    public float? NorthernLights { get; init; }

    /// <summary>Gets the name of the color of the lower edge of the northern lights, or null for green.</summary>
    [DataValue("The name of the color of the northern lights at their lower edge. Without it, this is a green.")]
    public string? NorthernLow { get; init; }

    /// <summary>Gets the name of the color of the northern lights high up, or null for violet.</summary>
    [DataValue("The name of the color of the northern lights high up. Without it, this is a violet.")]
    public string? NorthernHigh { get; init; }

    /// <summary>Gets about how many shooting stars come in one minute, or null for none.</summary>
    [DataValue("About how many shooting stars come in one minute. Without it, there are none.", Minimum = 0, Maximum = 120)]
    public float? ShootingStars { get; init; }

    /// <summary>Gets how strong the rainbow is, or null for none.</summary>
    [DataValue("How strong the rainbow is. It stands opposite the sun, and only as high as the sun is low. Without it, there is none. It needs 'sunWidth' or 'hour'.", Minimum = 0, Maximum = 1)]
    public float? Rainbow { get; init; }

    /// <summary>Gets how much the fog on the ground hides, or null for no fog.</summary>
    [DataValue("How much the fog on the ground hides at most. 1 hides everything in it. Without it, there is no fog.", Minimum = 0, Maximum = 1)]
    public float? GroundFog { get; init; }

    /// <summary>Gets up to which height the fog is dense, or null for 0.</summary>
    [DataValue("Up to which height the fog on the ground is dense, as a height of the world. Without it, this is 0.", Minimum = -10000, Maximum = 10000)]
    public float? FogTop { get; init; }

    /// <summary>Gets how much higher the fog is half as dense, or null for 1.</summary>
    [DataValue("How much higher than 'fogTop' the fog is half as dense, in units. Without it, this is 1.", Minimum = 0.01, Maximum = 10000)]
    public float? FogHeight { get; init; }

    /// <summary>Gets on which way through the fog half is hidden, or null for 12.</summary>
    [DataValue("On which way through the dense fog half of everything is hidden, in units. Without it, this is 12.", Minimum = 0.01, Maximum = 100000)]
    public float? FogHalf { get; init; }

    /// <summary>Gets how uneven the fog is, or null for 0.5.</summary>
    [DataValue("How uneven the fog is. 0 is the same everywhere, and 1 banks with clear air between them. Without it, this is 0.5.", Minimum = 0, Maximum = 1)]
    public float? FogLumps { get; init; }

    /// <summary>Gets how fast the fog moves, or null for 0.3.</summary>
    [DataValue("How fast the fog moves to the right, in units each second. Without it, this is 0.3.", Minimum = 0, Maximum = 1000)]
    public float? FogSpeed { get; init; }

    /// <summary>Gets the name of the color of the fog, or null for that of the horizon.</summary>
    [DataValue("The name of the color of the fog on the ground. Without it, it has that of the horizon.")]
    public string? FogColor { get; init; }

    /// <summary>Gets how bright the beams of light in the air are, or null for none.</summary>
    [DataValue("How bright the beams of light in the air are, such as below trees or behind a window. They are seen only where something throws a shadow. Without it, there are none.", Minimum = 0, Maximum = 5)]
    public float? Sunbeams { get; init; }

    /// <summary>Gets how far from the camera beams are seen, or null for 40.</summary>
    [DataValue("How far from the camera the beams are seen, in units. Less makes them finer. Without it, this is 40.", Minimum = 0.1, Maximum = 10000)]
    public float? BeamReach { get; init; }

    /// <summary>Gets how much dust hangs in the beams, or null for none.</summary>
    [DataValue("How much dust hangs in the beams. 1 is an old attic. Without it, the air is clean.", Minimum = 0, Maximum = 1)]
    public float? BeamDust { get; init; }

    internal IEnumerable<(string ValueName, string? Color)> GetColorNames()
    {
        return
        [
            ("top", Top), ("horizon", Horizon), ("below", Below), ("sun", Sun), ("shade", Shade), ("cloudColor", CloudColor),
            ("cloudShade", CloudShade), ("northernLow", NorthernLow), ("northernHigh", NorthernHigh), ("fogColor", FogColor),
        ];
    }

    /// <summary>Whether there is a sun in the sky, which the rainbow and the glow need.</summary>
    internal bool HasSun => Hour is not null || SunWidth is not null;

    /// <summary>Whether anything on the sky or in the air moves, so that a speed makes a difference.</summary>
    internal bool Moves => DaySeconds is not null || Hour is not null || Stars is not null || Clouds is not null || NorthernLights is not null
        || ShootingStars is not null || GroundFog is not null || BeamDust is not null;

    /// <summary>Whether it shows more than two colors, and so looks best in light that can be brighter than white.</summary>
    internal bool IsPainted => Moves || HasSun || Rainbow is not null || Sunbeams is not null;

    /// <summary>Whether anything is in the air that the strength of the effect can change.</summary>
    internal bool HasAir => Haze is not null || GroundFog is not null || Sunbeams is not null;
}
