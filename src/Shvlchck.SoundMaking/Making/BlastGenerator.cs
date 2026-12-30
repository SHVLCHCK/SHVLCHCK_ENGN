// 261229_code
// 261229_documentation
namespace Shvlchck.SoundMaking;

/// <summary>An explosion: a bang, a push that gets deeper, a cloud that roars, an answer from all around, and what falls down again.</summary>
internal sealed class BlastGenerator : SoundGenerator
{
    private const int MostPieces = 64;
    private const int Answers = 5;
    private readonly GrainCloud pieces = new(MostPieces);
    private NoiseLayer cloud;
    private NoiseLayer deepCloud;
    private NoiseLayer answer;
    private SweepingTone push;
    private EventClock clock;
    private Wander boiling;
    private float highest;
    private float height;
    private float force;
    private float softness;
    private float slowness;

    protected override float KindLoudness => 1.15f;

    protected override float Prepare(ref Chance chance)
    {
        pieces.Clear();
        cloud.Clear();
        deepCloud.Clear();
        answer.Clear();
        push = default;
        clock = new EventClock(ref chance);
        boiling = new Wander(ref chance);
        height = MathF.Pow(Settings.Size, -0.45f) * FromHalfTones(Variation * 3f);
        force = 0.35f + (0.65f * Strength);
        highest = Math.Clamp(13_000f / (1f + (Distance / 160f)), 120f, 13_000f);

        // Far away, a bang has no sharp beginning any more.
        softness = 0.0004f + (0.05f * MathF.Min(1f, Distance / 3000f));
        slowness = Settings.Seconds / 2.5f * (1f + (0.6f * MathF.Min(1f, Distance / 2000f)));
        AddBang(ref chance);
        return Settings.Seconds;
    }

    protected override void Make(Span<float> left, Span<float> right)
    {
        boiling.MoveOn(ref Chance, seconds: 0.07f);
        float time = Time + BlockSeconds;
        float start = MathF.Min(1f, time / MathF.Max(softness, BlockSeconds));
        float pushLoudness = start * MathF.Exp(-time / (0.17f * slowness)) * 0.62f * force;
        float pushHertz = (34f + (85f * MathF.Exp(-time / 0.075f))) * height;
        push.AddTo(left, right, pushHertz, pushLoudness, pan: 0f, overtone: 0.22f);

        float cloudEdge = MathF.Min(highest, ((4200f * MathF.Exp(-time / (0.13f * slowness))) + 260f) * height);
        cloud.SetBand(MathF.Min(70f * height, cloudEdge * 0.4f), cloudEdge, fallsGently: true);
        float cloudLoudness = start * MathF.Exp(-time / (0.24f * slowness)) * (0.7f + (0.3f * boiling.Value)) * 0.46f * force;
        cloud.AddTo(left, right, ref Chance, cloudLoudness, Settings.Width);

        deepCloud.SetBand(35f, 150f * height, fallsGently: true);
        float rumble = MathF.Min(1f, time / 0.08f) * MathF.Exp(-time / (0.5f * slowness)) * (0.5f + (0.5f * boiling.Value)) * 0.36f * force;
        deepCloud.AddTo(left, right, ref Chance, rumble, Settings.Width * 0.5f);
        AddAnswer(left, right, time);

        // Pieces of what blew up come down after a moment.
        float falling = Math.Clamp((Time - (0.22f * slowness)) / 0.12f, 0f, 1f) * MathF.Pow(1f - FindProgress(Settings.Seconds), 1.5f);
        clock.BeginBlock(Settings.Grains * falling);

        while (clock.TryNext(ref Chance, out int sample))
        {
            float loudness = 0.2f * force * Chance.Softness() / (1f + (Distance / 60f));
            pieces.AddBurst(MathF.Min(Chance.Tone(700f, 4500f) * height, highest), 1.3f, Chance.Between(0.008f, 0.035f), loudness, FindPan(), sample);
            pieces.AddRing(Chance.Tone(140f, 420f) * height, 0.04f, loudness, FindPan(), sample);
        }

        pieces.AddTo(left, right, ref Chance);
    }

    private void AddBang(ref Chance chance)
    {
        float near = 1f / (1f + (Distance / 120f));
        pieces.AddBurst(MathF.Min(2600f * height, highest), 0.5f, 0.07f, 0.75f * force * near, pan: 0f, wait: 0, softness);
        pieces.AddRing(MathF.Min(190f * height, highest), 0.1f, 0.4f * force, pan: 0f, wait: 0, rise: -4f, attackSeconds: softness);

        for (int index = 0; index < 3; index++)
        {
            // A real bang is ragged. Some more follow within a few hundredths of a second.
            int wait = (int)(chance.Between(0.008f, 0.06f) * SamplesPerSecond);
            float hertz = MathF.Min(chance.Tone(700f, 2400f) * height, highest);
            pieces.AddBurst(hertz, 0.6f, 0.06f, 0.35f * force * near * chance.Between(0.4f, 1f), chance.Signed() * 0.4f * Settings.Width, wait, softness);
        }
    }

    /// <summary>Houses and hills send the bang back, later and duller each time.</summary>
    private void AddAnswer(Span<float> left, Span<float> right, float time)
    {
        float loudness = 0f;

        for (int index = 1; index <= Answers; index++)
        {
            float since = time - (slowness * 0.13f * index * (1f + (0.17f * index)));

            if (since > 0f)
            {
                loudness += MathF.Min(1f, since / 0.02f) * MathF.Exp(-since / (0.09f * slowness)) / (index + 1f);
            }
        }

        answer.SetBand(110f * height, MathF.Min(highest, 900f * height), fallsGently: true);
        answer.AddTo(left, right, ref Chance, loudness * 0.22f * force, width: MathF.Max(Settings.Width, 0.01f));
    }
}
