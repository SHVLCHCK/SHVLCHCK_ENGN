// 261229_code
// 261229_documentation
namespace Shvlchck.SoundMaking;

/// <summary>Waves on a beach. Each one swells, breaks and runs back over the ground, and the next one may begin before that.</summary>
internal sealed class WavesGenerator : SoundGenerator
{
    private const int MostWaves = 4;
    private const int MostPebbles = 48;
    private readonly GrainCloud pebbles = new(MostPebbles);
    private readonly BreakingWave[] waves = new BreakingWave[MostWaves];
    private NoiseLayer sea;
    private EventClock clock;
    private Wander swell;
    private float untilNext;
    private int nextWave;

    protected override float KindLoudness => 1.3f;

    protected override float Prepare(ref Chance chance)
    {
        pebbles.Clear();
        sea.Clear();
        clock = new EventClock(ref chance);
        swell = new Wander(ref chance);

        for (int index = 0; index < waves.Length; index++)
        {
            waves[index] = new BreakingWave { Progress = 1f };
        }

        // Nobody wants to wait for the first wave, so one is on its way already.
        nextWave = 0;
        AddWave(ref chance);
        waves[0].Progress = 0.1f;
        untilNext = Settings.Seconds * chance.Between(0.6f, 0.9f);
        return 0f;
    }

    protected override void Make(Span<float> left, Span<float> right)
    {
        swell.MoveOn(ref Chance, seconds: 4f);
        untilNext -= BlockSeconds;

        if (untilNext <= 0f)
        {
            AddWave(ref Chance);
            untilNext = Settings.Seconds * Chance.Between(1f - (0.45f * Settings.Gusts), 1f + (0.45f * Settings.Gusts));
        }

        float depth = 1f / Settings.Size;
        sea.SetBand(60f, 420f * MathF.Pow(depth, 0.6f), fallsGently: true);
        sea.AddTo(left, right, ref Chance, Strength * (0.045f + (0.03f * swell.Value)), Settings.Width);
        float returning = 0f;

        for (int index = 0; index < waves.Length; index++)
        {
            if (waves[index].Progress < 1f)
            {
                returning = MathF.Max(returning, MakeWave(ref waves[index], left, right));
            }
        }

        clock.BeginBlock(Settings.Grains * returning * MathF.Sqrt(Strength));

        while (clock.TryNext(ref Chance, out int sample))
        {
            float loudness = 0.07f * Chance.Softness() * (0.4f + (0.6f * Strength));
            Bubble.AddTo(pebbles, ref Chance, Chance.Tone(900f, 5200f) * MathF.Pow(depth, 0.3f), loudness, FindPan(), sample);
        }

        pebbles.AddTo(left, right, ref Chance);
    }

    private void AddWave(ref Chance chance)
    {
        waves[nextWave] = new BreakingWave
        {
            Seconds = Settings.Seconds * chance.Between(1.15f, 1.5f),
            Loudness = 1f - (Settings.Gusts * 0.6f * chance.Next()),
            Pan = chance.Signed() * 0.5f * Settings.Width,
            BreakAt = chance.Between(0.26f, 0.36f),
        };
        nextWave = (nextWave + 1) % MostWaves;
    }

    /// <summary>Adds a block of one wave.</summary>
    /// <returns>How much of its water runs back, from 0 to 1.</returns>
    private float MakeWave(ref BreakingWave wave, Span<float> left, Span<float> right)
    {
        wave.Progress += BlockSeconds / wave.Seconds;
        float progress = MathF.Min(wave.Progress, 1f);
        float before = Math.Clamp(progress / wave.BreakAt, 0f, 1f);
        float after = Math.Clamp((progress - wave.BreakAt) / (1f - wave.BreakAt), 0f, 1f);
        float strength = Strength * wave.Loudness;

        // It swells slowly, breaks within a moment, and dies away slowly.
        float swelling = before * before * before;
        float breaking = after == 0f ? 0.25f * MathF.Pow(before, 8f) : MathF.Min(1f, 0.25f + (after * 14f)) * MathF.Exp(-4.2f * after) * (1f - after);
        float returning = MathF.Min(1f, after * 5f) * MathF.Pow(1f - after, 1.6f);
        float depth = 1f / Settings.Size;

        // Waves of about a meter are even up to some 1600 hertz, larger ones only up to some hundred, and lose 6 decibels with each octave above.
        float edge = Math.Clamp(1700f * depth * (0.5f + (0.8f * strength)) * (0.55f + (0.45f * (1f - after))), 180f, 6000f);
        wave.Body.SetBand(90f * MathF.Min(1f, depth), edge, fallsGently: true);
        wave.Body.AddTo(left, right, ref Chance, 0.4f * MathF.Pow(strength, 1.2f) * MathF.Max(breaking, 0.22f * swelling * (1f - after)), Settings.Width);
        wave.Foam.SetBand(1600f, 5000f - (2200f * after), fallsGently: true);
        wave.Foam.AddTo(left, right, ref Chance, 0.24f * Settings.Rush * strength * returning, Settings.Width);
        return returning;
    }

    private struct BreakingWave
    {
        public float Seconds;
        public float Progress;
        public float Loudness;
        public float Pan;
        public float BreakAt;
        public NoiseLayer Body;
        public NoiseLayer Foam;
    }
}
