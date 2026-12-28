// 261227_code
// 261227_documentation
namespace Shvlchck.Audio;

/// <summary>One way through the place of an echo, from the sound to a wall and back.</summary>
/// <param name="longestLength">The most samples that are on the way at once.</param>
internal sealed class EchoWay(int longestLength)
{
    /// <summary>
    /// The most of each sample that stays behind for the next one. Walls swallow high tones more than low ones.
    /// </summary>
    private const float MostSoftness = 0.35f;

    /// <summary>
    /// On a shorter way a sound comes to a wall more often, so each time less is swallowed. Otherwise a small place would sound muffled.
    /// </summary>
    private const float ShortestSoftWay = 0.015f * SoundMixer.SamplesPerSecond;

    private readonly float[] samples = new float[longestLength];
    private int place;
    private float left;
    private float softness;
    private float softened;

    /// <summary>Gets how many samples are on the way.</summary>
    public int Length { get; private set; } = 1;

    /// <summary>Changes the way. When its length changes, call <see cref="Clear"/> too.</summary>
    /// <param name="length">How many samples are on the way.</param>
    /// <param name="shareLeft">How much of the loudness is left at the end of the way.</param>
    public void Change(int length, float shareLeft)
    {
        Length = Math.Clamp(length, 1, samples.Length);
        left = shareLeft;
        softness = MostSoftness * MathF.Min(1f, Length / ShortestSoftWay);
        place = Math.Min(place, Length - 1);
    }

    /// <summary>Gives the sample that has come to the end of the way.</summary>
    public float Arrive()
    {
        softened = float.Lerp(samples[place] * left, softened, softness);
        return softened;
    }

    /// <summary>Sends a sample on the way, in the place of the one that arrived.</summary>
    public void Send(float sample)
    {
        samples[place] = sample;
        place = place + 1 == Length ? 0 : place + 1;
    }

    public void Clear()
    {
        samples.AsSpan().Clear();
        softened = 0f;
        place = 0;
    }
}
