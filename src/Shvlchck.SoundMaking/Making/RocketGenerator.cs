// 261229_code
// 261229_documentation
namespace Shvlchck.SoundMaking;

/// <summary>A rocket on its way up. It hisses away, whistles higher and higher, and gets softer. The bang is a sound of its own.</summary>
internal sealed class RocketGenerator : SoundGenerator
{
    private const int MostSparks = 32;
    private readonly GrainCloud sparks = new(MostSparks);
    private SweepingTone whistle;
    private NoiseTone breath;
    private NoiseLayer hiss;
    private NoiseLayer thrust;
    private EventClock clock;
    private Wander shake;
    private Wander slowShake;
    private float highest;
    private float height;

    protected override float KindLoudness => 0.95f;

    protected override float Prepare(ref Chance chance)
    {
        sparks.Clear();
        whistle = default;
        breath.Clear();
        hiss.Clear();
        thrust.Clear();
        clock = new EventClock(ref chance);
        shake = new Wander(ref chance);
        slowShake = new Wander(ref chance);
        highest = Math.Clamp(14_000f / (1f + (Distance / 180f)), 150f, 14_000f);
        height = MathF.Pow(Settings.Size, -0.4f) * FromHalfTones(Variation * 4f);
        return Settings.Seconds;
    }

    protected override void Make(Span<float> left, Span<float> right)
    {
        shake.MoveOn(ref Chance, seconds: 0.06f);
        slowShake.MoveOn(ref Chance, seconds: 0.3f);
        float progress = FindProgress(Settings.Seconds);
        float beginning = MathF.Min(1f, (Time + BlockSeconds) / 0.05f);
        float ending = MathF.Min(1f, (1f - progress) / 0.18f);

        // It flies away, so all of it gets softer and duller.
        float near = (1f - (0.65f * progress)) / (1f + (Distance / 400f));
        float force = (0.35f + (0.65f * Strength)) * near * beginning * ending * ending;
        float wobble = ((shake.Value - 0.5f) * 0.5f) + ((slowShake.Value - 0.5f) * 1.2f);
        float climb = 1f - ((1f - progress) * (1f - progress));
        float hertz = MathF.Min(Settings.Pitch * height * FromHalfTones((Settings.Rise * climb) + wobble), 9000f);
        float edge = MathF.Min(highest, 9000f) * (1f - (0.5f * progress));

        // What lies above the edge of the far air is not heard.
        float heard = 1f / (1f + MathF.Pow(hertz / highest, 4f));
        whistle.AddTo(left, right, hertz, Settings.Tone * 0.34f * force * heard * (0.75f + (0.25f * shake.Value)), pan: 0f, overtone: 0.12f);
        breath.SetTone(hertz, 7f);
        breath.AddTo(left, right, ref Chance, (0.3f + (0.7f * Settings.Tone)) * 0.13f * force * heard, pan: 0f);
        hiss.SetBand(MathF.Min(1500f * height, edge * 0.5f), edge, fallsGently: true);
        hiss.AddTo(left, right, ref Chance, Settings.Rush * 0.3f * force, width: 0.4f);

        // The first moment, when it leaves the ground.
        float leaving = MathF.Exp(-Time / 0.16f) * beginning;
        thrust.SetBand(180f * height, MathF.Min(2200f * height, highest), fallsGently: true);
        thrust.AddTo(left, right, ref Chance, leaving * 0.34f * (0.35f + (0.65f * Strength)) * near, width: 0.4f);
        clock.BeginBlock(Settings.Grains * ending);

        while (clock.TryNext(ref Chance, out int sample))
        {
            float loudness = 0.3f * force * Chance.Softness();
            sparks.AddBurst(MathF.Min(Chance.Tone(2000f, 7000f), highest), 1f, 0.006f, loudness, Chance.Signed() * 0.3f, sample);
        }

        sparks.AddTo(left, right, ref Chance);
    }
}
