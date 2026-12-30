// 261229_code
// 261229_documentation
namespace Shvlchck.Audio;

/// <summary>One way through a room, from wall to wall. Each time a sound has gone along it, less is left, above all of the high tones.</summary>
/// <param name="longestLength">The most samples that are on the way at once.</param>
internal sealed class RoomWay(int longestLength)
{
    private readonly float[] samples = new float[longestLength];
    private int place;
    private float left;
    private float softness;
    private float softened;

    /// <summary>Gets how many samples are on the way.</summary>
    public int Length { get; private set; } = 1;

    /// <summary>Begins anew with another way.</summary>
    /// <param name="length">How many samples are on the way.</param>
    /// <param name="shareLeft">How much is left of low tones at the end of the way, below 1.</param>
    /// <param name="shareOfHighLeft">How much is left of tones of <see cref="RoomAcoustics.HighTone"/>, not more than of low ones.</param>
    public void Begin(int length, float shareLeft, float shareOfHighLeft)
    {
        Length = Math.Clamp(length, 1, samples.Length);
        left = shareLeft;
        softness = FindSoftness(shareOfHighLeft / shareLeft);
        samples.AsSpan(0, Length).Clear();
        softened = 0f;
        place = 0;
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

    /// <summary>
    /// Finds how much of each sample has to stay behind for the next one, so that a certain share of the high tone is left. This is the
    /// loudness of such a filter at that tone, solved for its softness.
    /// </summary>
    private static float FindSoftness(float shareOfHigh)
    {
        float square = MathF.Min(shareOfHigh * shareOfHigh, 0.9999f);
        float turn = MathF.Cos(MathF.Tau * RoomAcoustics.HighTone / SoundMixer.SamplesPerSecond);
        float half = (1f - (square * turn)) / (1f - square);
        return half - MathF.Sqrt((half * half) - 1f);
    }
}
