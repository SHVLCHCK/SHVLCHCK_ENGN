// 261229_code
// 261229_documentation
using Shvlchck.Effects;

namespace Shvlchck.SoundMaking;

/// <summary>One step. The heel comes first, then the toes, and what lies on the ground moves under the foot meanwhile.</summary>
internal sealed class StepGenerator : SoundGenerator
{
    private const int MostGrains = 96;
    private readonly GrainCloud grains = new(MostGrains);
    private NoiseLayer rush;
    private NoiseTone squelch;
    private EventClock clock;
    private GroundSound sound;
    private SoundGround ground;
    private float height;
    private float force;
    private float toeAt;
    private float pressSeconds;

    protected override float KindLoudness => 1.35f;

    protected override float Prepare(ref Chance chance)
    {
        grains.Clear();
        rush.Clear();
        squelch.Clear();
        clock = new EventClock(ref chance);
        ground = Settings.Ground ?? SoundGround.Stone;
        sound = GroundSound.Get(ground);

        // Larger people sound deeper and take a little longer.
        float slow = MathF.Pow(Settings.Size, 0.3f);
        height = MathF.Pow(Settings.Size, -0.45f) * FromHalfTones(Variation * 3f);
        force = (0.3f + (0.7f * Strength)) * (1f - (0.25f * MathF.Abs(Variation))) * MathF.Min(1.3f, MathF.Pow(Settings.Size, 0.35f));
        toeAt = slow * (0.095f + (0.03f * Variation) + chance.Between(-0.012f, 0.012f));
        pressSeconds = toeAt + (0.11f * slow);
        float toeShare = chance.Between(0.35f, 0.65f);
        sound.Strike(grains, ref chance, ground, height, ring: 0.35f, force, pan: 0f, wait: 48);
        int toeWait = (int)(toeAt * SamplesPerSecond);
        sound.Strike(grains, ref chance, ground, height * chance.Between(1.08f, 1.25f), ring: 0.3f, force * toeShare, pan: 0f, toeWait);
        return pressSeconds + (ground is SoundGround.Metal or SoundGround.Water or SoundGround.Mud ? 0.3f : 0.18f);
    }

    protected override void Make(Span<float> left, Span<float> right)
    {
        float pressure = FindPressure();
        clock.BeginBlock(Settings.Grains * pressure * 2f);

        while (clock.TryNext(ref Chance, out int sample))
        {
            sound.AddCrumb(grains, ref Chance, ground, height, force * (0.4f + (0.6f * pressure)), Chance.Signed() * 0.15f, sample);
        }

        grains.AddTo(left, right, ref Chance);

        if (sound.RushLoudness > 0f)
        {
            rush.SetBand(sound.CrumbLow * 0.7f * height, sound.CrumbHigh * height);
            rush.AddTo(left, right, ref Chance, sound.RushLoudness * force * pressure, width: 0.2f);
        }

        if (ground == SoundGround.Mud)
        {
            // The foot comes out again, and air goes in after it.
            float lift = Math.Clamp((Time - toeAt) / (pressSeconds - toeAt), 0f, 1f);
            squelch.SetTone((240f + (520f * lift * lift)) * height, 4f);
            squelch.AddTo(left, right, ref Chance, 0.24f * force * MathF.Sin(MathF.PI * lift), pan: 0f);
        }
    }

    /// <summary>How hard the foot pushes now. It has two humps, one for the heel and one for the toes.</summary>
    private float FindPressure()
    {
        float heel = Hump(Time / (toeAt * 1.1f));
        float toes = Hump((Time - (toeAt * 0.8f)) / (pressSeconds - (toeAt * 0.8f)));
        return MathF.Max(heel, 0.8f * toes);
    }

    /// <summary>Goes up quickly and comes down slowly, between 0 and 1.</summary>
    private static float Hump(float progress)
    {
        return progress is > 0f and < 1f ? MathF.Min(1f, progress * 9f) * (1f - progress) * (1f - progress) * 1.25f : 0f;
    }
}
