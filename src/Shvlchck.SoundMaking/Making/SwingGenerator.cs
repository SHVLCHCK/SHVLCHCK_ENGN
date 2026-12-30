// 261229_code
// 261229_documentation
namespace Shvlchck.SoundMaking;

/// <summary>Something that swings through the air. The faster it is, the higher and louder it rushes, which is in the middle of the swing.</summary>
internal sealed class SwingGenerator : SoundGenerator
{
    private NoiseTone edge;
    private NoiseTone second;
    private NoiseLayer air;
    private float height;
    private float quickestAt;
    private float side;

    protected override float KindLoudness => 0.8f;

    protected override float Prepare(ref Chance chance)
    {
        edge.Clear();
        second.Clear();
        air.Clear();
        height = MathF.Pow(Settings.Size, -0.55f) * FromHalfTones(Variation * 3f);
        quickestAt = 0.55f + (0.08f * Variation);
        side = chance.IsLikely(0.5f) ? 0.3f : -0.3f;
        return Settings.Seconds * (1f + (0.15f * Variation));
    }

    protected override void Make(Span<float> left, Span<float> right)
    {
        float progress = FindProgress(Length);

        // Up to its quickest moment it gets faster, and then it stops sooner than it began.
        float way = progress < quickestAt ? progress / quickestAt : (1f - progress) / (1f - quickestAt);
        float quickness = MathF.Sin(way * MathF.PI / 2f);
        float speed = quickness * quickness;
        float force = 0.3f + (0.7f * Strength);
        float bend = FromHalfTones(Settings.Rise * progress);
        float hertz = Settings.Pitch * height * bend * (0.35f + (0.65f * speed)) * (0.75f + (0.4f * Strength));
        float sharpness = 1.1f + (15f * Settings.Tone * Settings.Tone);
        float loudness = speed * quickness * force;
        float pan = side * ((2f * progress) - 1f);
        edge.SetTone(hertz, sharpness);
        edge.AddTo(left, right, ref Chance, loudness * 0.42f, pan);
        second.SetTone(hertz * 2.3f, sharpness);
        second.AddTo(left, right, ref Chance, loudness * 0.17f, pan);
        air.SetBand(hertz * 0.6f, hertz * 5f, fallsGently: true);
        air.AddTo(left, right, ref Chance, loudness * 0.13f * (1f - (0.6f * Settings.Tone)), width: 0.3f);
    }
}
