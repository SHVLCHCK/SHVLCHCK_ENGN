// 261229_code
// 261229_documentation
using Shvlchck.Audio;

namespace Shvlchck.SoundMaking;

/// <summary>A car: a motor that fires evenly, but each time a little differently, and tires that rush over the street.</summary>
/// <remarks>Of a car that drives faster than about 40 kilometers in an hour, one hears mostly the tires. They are loudest near 1000 hertz.</remarks>
internal sealed class MotorGenerator : SoundGenerator
{
    private readonly float[] tone = new float[BlockLength];
    private PulseTone firing;
    private PulseTone turning;
    private NoiseLayer intake;
    private NoiseLayer tires;
    private NoiseLayer deepTires;
    private ToneFilter pipe;
    private ToneFilter muffler;
    private Wander load;
    private Wander street;
    private float unevenness;
    private int lastPulse;

    protected override float KindLoudness => 0.85f;

    protected override float Prepare(ref Chance chance)
    {
        firing.Clear();
        turning.Clear();
        intake.Clear();
        tires.Clear();
        deepTires.Clear();
        pipe = default;
        muffler = default;
        load = new Wander(ref chance);
        street = new Wander(ref chance);
        unevenness = 1f;
        lastPulse = 0;
        return 0f;
    }

    protected override void Make(Span<float> left, Span<float> right)
    {
        load.MoveOn(ref Chance, seconds: 1.4f);
        street.MoveOn(ref Chance, seconds: 0.35f);
        float depth = MathF.Pow(Settings.Size, -0.4f);
        float fires = Settings.Pitch * depth * (0.75f + (0.5f * Strength)) * (1f + (Settings.Gusts * 0.16f * (load.Value - 0.5f)));
        float force = 0.3f + (0.7f * Strength);
        AddMotor(left, right, fires, force, depth);
        float rolling = Settings.Rush * MathF.Pow(Strength, 1.2f) * (1f - (Settings.Gusts * 0.35f * street.Value));
        tires.SetBand(420f * depth, (900f + (900f * Strength)) * depth, fallsGently: true);
        tires.AddTo(left, right, ref Chance, rolling * 0.46f, Settings.Width);
        deepTires.SetBand(55f * depth, 210f * depth, fallsGently: true);
        deepTires.AddTo(left, right, ref Chance, rolling * 0.2f, Settings.Width * 0.5f);
    }

    private void AddMotor(Span<float> left, Span<float> right, float fires, float force, float depth)
    {
        if (firing.Pulses != lastPulse)
        {
            lastPulse = firing.Pulses;
            unevenness = Chance.Between(0.82f, 1.18f);
        }

        float loudness = force * Settings.Tone * 0.3f;
        tone.AsSpan().Clear();
        firing.AddTo(tone, fires, 0.62f + (0.22f * Strength), loudness * unevenness);

        // Not every cylinder is like the others, so that a deeper beat is heard under the even one.
        turning.AddTo(tone, fires * 0.5f, 0.55f, loudness * 0.45f);
        pipe.Set(150f * depth, 1.1f);
        muffler.Set((500f + (1700f * Strength)) * depth, ToneFilter.Even);

        for (int index = 0; index < BlockLength; index++)
        {
            float sample = muffler.TakeLow(tone[index] + (pipe.TakeBand(tone[index]) * 0.8f));
            left[index] += sample;
            right[index] += sample;
        }

        pipe.Settle();
        muffler.Settle();
        intake.SetBand(180f * depth, 700f * depth, fallsGently: true);
        intake.AddTo(left, right, ref Chance, loudness * 0.3f * unevenness, width: 0f);
    }
}
