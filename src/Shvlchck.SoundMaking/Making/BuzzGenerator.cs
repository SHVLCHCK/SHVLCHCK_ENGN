// 261229_code
// 261229_documentation
using Shvlchck.Audio;

namespace Shvlchck.SoundMaking;

/// <summary>An insect that flies. Its wings beat, a little faster when it hurries, and never quite evenly.</summary>
internal sealed class BuzzGenerator : SoundGenerator
{
    private readonly float[] tone = new float[BlockLength];
    private PulseTone wings;
    private NoiseLayer air;
    private ToneFilter body;
    private Wander slowHaste;
    private Wander quickHaste;
    private Wander turning;
    private Wander shiver;

    protected override float KindLoudness => 0.7f;

    protected override float Prepare(ref Chance chance)
    {
        wings.Clear();
        air.Clear();
        body = default;
        slowHaste = new Wander(ref chance);
        quickHaste = new Wander(ref chance);
        turning = new Wander(ref chance);
        shiver = new Wander(ref chance);
        return 0f;
    }

    protected override void Make(Span<float> left, Span<float> right)
    {
        slowHaste.MoveOn(ref Chance, seconds: 0.9f);
        quickHaste.MoveOn(ref Chance, seconds: 0.17f);
        turning.MoveOn(ref Chance, seconds: 0.45f);
        shiver.MoveOn(ref Chance, seconds: 0.012f);
        float haste = (0.65f * slowHaste.Value) + (0.35f * quickHaste.Value) - 0.5f;
        float beats = Settings.Pitch * MathF.Pow(Settings.Size, -0.6f) * (0.9f + (0.2f * Strength));
        beats *= 1f + (Settings.Gusts * 0.32f * haste) + (0.012f * (shiver.Value - 0.5f));

        // In a turn, the wings are heard from another side, so that the buzz gets weaker and duller for a moment.
        float side = 1f - (Settings.Gusts * 0.75f * turning.Value * turning.Value);
        float loudness = (0.25f + (0.75f * Strength)) * side;
        tone.AsSpan().Clear();
        wings.AddTo(tone, beats, (0.5f + (0.38f * Settings.Tone)) * (0.85f + (0.15f * side)), loudness * 0.17f);
        body.Set(beats * 5.5f, 1.2f);

        for (int index = 0; index < BlockLength; index++)
        {
            float sample = tone[index] + (body.TakeBand(tone[index]) * 0.9f);
            left[index] += sample;
            right[index] += sample;
        }

        body.Settle();
        air.SetBand(beats * 6f, beats * 20f, fallsGently: true);
        air.AddTo(left, right, ref Chance, Settings.Rush * loudness * 0.035f, width: 0f);
    }
}
