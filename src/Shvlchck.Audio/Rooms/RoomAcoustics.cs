// 270101_code
// 261229_documentation
namespace Shvlchck.Audio;

/// <summary>What follows from the size and the walls of a room.</summary>
/// <param name="Seconds">How long it takes until a thousandth of the loudness of low tones is left.</param>
/// <param name="HighSeconds">The same for tones of <see cref="HighTone"/>.</param>
internal readonly record struct RoomAcoustics(float Seconds, float HighSeconds)
{
    /// <summary>Walls and air swallow tones this high faster than low ones.</summary>
    public const float HighTone = 4000f;

    private const float ShortestSeconds = 0.05f;
    private const float LongestSeconds = 12f;

    /// <summary>What the softest and the hardest walls swallow each time a sound comes to them.</summary>
    private const float MostSwallowed = 0.7f;
    private const float LeastSwallowed = 0.03f;

    /// <summary>In the largest place with the hardest walls, air alone ends a tone of <see cref="HighTone"/> after about this time.</summary>
    private const float SecondsInAir = 6f;

    /// <summary>
    /// Uses the formula of Eyring, which is the one of Sabine for rooms that also may have soft walls: the more space there is for each
    /// piece of wall, and the less the walls swallow, the longer the echo.
    /// </summary>
    public static RoomAcoustics Create(SoundRoomSettings settings)
    {
        float width = settings.Size;
        float length = settings.Length ?? width;
        float space = width * width * length;
        float walls = (2f * width * width) + (4f * width * length);
        float swallowed = MostSwallowed * MathF.Pow(LeastSwallowed / MostSwallowed, settings.Hardness);
        float seconds = Math.Clamp(0.161f * space / (walls * -MathF.Log(1f - swallowed)), ShortestSeconds, LongestSeconds);
        float highSeconds = 1f / ((1f / (seconds * float.Lerp(0.25f, 0.65f, settings.Hardness))) + (1f / SecondsInAir));
        return new RoomAcoustics(seconds, highSeconds);
    }
}
