// 261229_code
// 261229_documentation
namespace Shvlchck.SoundMaking;

/// <summary>One tone whose height and loudness can change all the time, such as the whistle of a rocket.</summary>
internal struct SweepingTone
{
    private float phase;
    private float turn;
    private float loudnessLeft;
    private float loudnessRight;

    /// <summary>Adds the next block. Height, loudness and side glide there from the ones of the last block.</summary>
    /// <param name="left">The left side.</param>
    /// <param name="right">The right side.</param>
    /// <param name="hertz">How high it is at the end of the block.</param>
    /// <param name="loudness">How loud it is at the end of the block.</param>
    /// <param name="pan">From -1 for left to 1 for right.</param>
    /// <param name="overtone">How loud the tone one octave higher is, compared to this one.</param>
    public void AddTo(Span<float> left, Span<float> right, float hertz, float loudness, float pan, float overtone = 0f)
    {
        float wantedTurn = MathF.Min(hertz / SoundGenerator.SamplesPerSecond, 0.24f);
        turn = turn == 0f ? wantedTurn : turn;
        float turnChange = (wantedTurn - turn) / left.Length;
        float wantedLeft = loudness * MathF.Min(1f, 1f - pan);
        float wantedRight = loudness * MathF.Min(1f, 1f + pan);
        float changeLeft = (wantedLeft - loudnessLeft) / left.Length;
        float changeRight = (wantedRight - loudnessRight) / left.Length;

        for (int index = 0; index < left.Length; index++)
        {
            turn += turnChange;
            loudnessLeft += changeLeft;
            loudnessRight += changeRight;
            phase += turn;
            phase -= MathF.Floor(phase);
            float angle = phase * (2f * MathF.PI);
            float sample = MathF.Sin(angle) + (overtone * MathF.Sin(2f * angle));
            left[index] += sample * loudnessLeft;
            right[index] += sample * loudnessRight;
        }

        turn = wantedTurn;
        loudnessLeft = wantedLeft;
        loudnessRight = wantedRight;
    }
}
