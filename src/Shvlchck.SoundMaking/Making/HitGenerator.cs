// 261229_code
// 261229_documentation
using Shvlchck.Effects;

namespace Shvlchck.SoundMaking;

/// <summary>One thing that hits another one. It rings as its material does, and small pieces fly off.</summary>
internal sealed class HitGenerator : SoundGenerator
{
    private const int MostGrains = 96;
    private const float UsualCrumbSeconds = 0.28f;
    private readonly GrainCloud grains = new(MostGrains);
    private NoiseLayer rush;
    private EventClock clock;
    private GroundSound sound;
    private SoundGround ground;
    private float height;
    private float force;
    private float crumbSeconds;

    protected override float KindLoudness => 1.35f;

    protected override float Prepare(ref Chance chance)
    {
        grains.Clear();
        rush.Clear();
        clock = new EventClock(ref chance);
        ground = Settings.Ground ?? SoundGround.Stone;
        sound = GroundSound.Get(ground);

        // A material without a tone of its own is dull, and 'pitch' then moves what there is.
        float usualHertz = sound.Hertz > 0f ? sound.Hertz : 1000f;
        float wanted = Settings.Pitch > 0f ? Settings.Pitch / usualHertz : 1f;
        height = Math.Clamp(wanted * MathF.Pow(Settings.Size, -0.5f) * FromHalfTones(Variation * 3f), 0.1f, 8f);
        force = (0.25f + (0.75f * Strength)) * (1f - (0.2f * MathF.Abs(Variation)));
        float ring = MathF.Pow(16f, Settings.Tone - 0.4f) * MathF.Min(3f, MathF.Pow(Settings.Size, 0.5f));
        crumbSeconds = UsualCrumbSeconds * MathF.Min(2f, MathF.Sqrt(Settings.Size));
        sound.Strike(grains, ref chance, ground, height, ring, force * 1.15f, pan: 0f, wait: 24);
        float ringing = sound.RingLoudness > 0f ? sound.RingSeconds * ring * 1.2f : 0f;
        float usual = MathF.Max(MathF.Max(ringing, crumbSeconds + 0.15f), 0.2f);
        return Settings.Seconds > 0f ? Settings.Seconds : MathF.Min(usual, 12f);
    }

    protected override void Make(Span<float> left, Span<float> right)
    {
        // Pieces fly off at once and land a little later, fewer and fewer of them.
        float progress = FindProgress(crumbSeconds);
        float amount = (1f - progress) * (1f - progress);
        clock.BeginBlock(Settings.Grains * amount * (0.4f + (1.6f * Strength)));

        while (clock.TryNext(ref Chance, out int sample))
        {
            sound.AddCrumb(grains, ref Chance, ground, height, force * (0.35f + (0.65f * amount)), Chance.Signed() * 0.3f, sample);
        }

        grains.AddTo(left, right, ref Chance);

        if (sound.RushLoudness > 0f)
        {
            rush.SetBand(sound.CrumbLow * 0.7f * height, sound.CrumbHigh * height);
            rush.AddTo(left, right, ref Chance, sound.RushLoudness * 1.6f * force * amount * amount * MathF.Min(1f, Time * 400f), width: 0.3f);
        }
    }
}
