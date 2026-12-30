// 261229_code
// 261229_documentation
namespace Shvlchck.Audio;

/// <summary>
/// What changes the tones of a sound on its way, such as a wall, water or an old radio. Use one of the ready ones, or make one.
/// </summary>
/// <remarks>Going from one to another one, or to none, always glides and never clicks.</remarks>
public sealed record SoundFilter
{
    /// <summary>The deepest and the highest tones that anyone hears. A filter that ends there takes nothing away.</summary>
    internal const float LowestTone = 10f;
    internal const float HighestTone = 20_000f;

    private readonly float low = LowestTone;
    private readonly float high = HighestTone;
    private readonly float grit;
    private readonly float volume = 1f;

    /// <summary>Gets a wall between the sound and the listener. Only deep tones come through.</summary>
    public static SoundFilter BehindWall { get; } = new() { High = 420f, Volume = 0.6f };

    /// <summary>Gets water over the listener's head. It is duller than a wall, but hardly quieter.</summary>
    public static SoundFilter UnderWater { get; } = new() { Low = 60f, High = 320f, Volume = 1f };

    /// <summary>Gets a small old loudspeaker that is turned up too far.</summary>
    public static SoundFilter OldRadio { get; } = new() { Low = 350f, High = 3800f, Grit = 0.45f, Volume = 0.9f };

    /// <summary>Gets a telephone, which leaves only what speech needs.</summary>
    public static SoundFilter Telephone { get; } = new() { Low = 700f, High = 2600f, Grit = 0.15f, Volume = 1f };

    /// <summary>Gets the deepest tone that stays, in hertz, from 10, which takes nothing away, to 20000.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is outside its limits.</exception>
    public float Low
    {
        get => low;
        init => low = Check(value, LowestTone, HighestTone, nameof(Low));
    }

    /// <summary>Gets the highest tone that stays, in hertz, from 10 to 20000, which takes nothing away.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is outside its limits.</exception>
    public float High
    {
        get => high;
        init => high = Check(value, LowestTone, HighestTone, nameof(High));
    }

    /// <summary>Gets how much it scratches, as a loudspeaker that is too loud, from 0 for clean to 1.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is outside its limits.</exception>
    public float Grit
    {
        get => grit;
        init => grit = Check(value, 0f, 1f, nameof(Grit));
    }

    /// <summary>Gets how loud what is left is, from 0 to 1.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is outside its limits.</exception>
    public float Volume
    {
        get => volume;
        init => volume = Check(value, 0f, 1f, nameof(Volume));
    }

    /// <summary>Gives a weaker one of the same kind, such as for a thin wall.</summary>
    /// <param name="strength">How much of it there is, from 0 for nothing to 1 for all of it.</param>
    /// <returns>The weaker filter.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the strength is not from 0 to 1.
    /// </exception>
    public SoundFilter AtStrength(float strength)
    {
        SoundMixer.ThrowIfOutside(strength, 0f, 1f, nameof(strength));
        return new SoundFilter
        {
            Low = Math.Clamp(LowestTone * MathF.Pow(low / LowestTone, strength), LowestTone, HighestTone),
            High = Math.Clamp(HighestTone * MathF.Pow(high / HighestTone, strength), LowestTone, HighestTone),
            Grit = grit * strength,
            Volume = float.Lerp(1f, volume, strength),
        };
    }

    private static float Check(float value, float lowest, float highest, string name)
    {
        SoundMixer.ThrowIfOutside(value, lowest, highest, name);
        return value;
    }
}
