// 261229_code
// 261229_documentation
namespace Shvlchck.SoundMaking;

/// <summary>A fire: a deep flutter of the flames, a soft hiss, and the crackles of wood, which often come in groups.</summary>
internal sealed class FireGenerator : SoundGenerator
{
    private const int MostCrackles = 48;
    private readonly GrainCloud crackles = new(MostCrackles);
    private NoiseLayer roar;
    private NoiseLayer flames;
    private NoiseLayer hiss;
    private EventClock clock;
    private EventClock popClock;
    private Wander flutter;
    private Wander quickFlutter;
    private Wander breath;

    protected override float KindLoudness => 0.85f;

    protected override float Prepare(ref Chance chance)
    {
        crackles.Clear();
        roar.Clear();
        flames.Clear();
        hiss.Clear();
        clock = new EventClock(ref chance);
        popClock = new EventClock(ref chance);
        flutter = new Wander(ref chance);
        quickFlutter = new Wander(ref chance);
        breath = new Wander(ref chance);
        return 0f;
    }

    protected override void Make(Span<float> left, Span<float> right)
    {
        flutter.MoveOn(ref Chance, seconds: 0.16f);
        quickFlutter.MoveOn(ref Chance, seconds: 0.05f);
        breath.MoveOn(ref Chance, seconds: 1.8f);
        float depth = MathF.Pow(Settings.Size, -0.6f);
        float shaking = 1f - (Settings.Gusts * ((0.45f * flutter.Value) + (0.25f * quickFlutter.Value) + (0.3f * breath.Value)));
        float heat = MathF.Pow(Strength, 1.3f) * shaking;
        roar.SetBand(40f * MathF.Min(1f, depth), (130f + (150f * Strength)) * depth, fallsGently: true);
        roar.AddTo(left, right, ref Chance, heat * 0.38f * MathF.Min(1.6f, MathF.Pow(Settings.Size, 0.3f)), Settings.Width * 0.6f);
        flames.SetBand(260f * depth, (600f + (700f * Strength)) * depth);
        flames.AddTo(left, right, ref Chance, heat * 0.13f, Settings.Width);
        hiss.SetBand(2600f, 7500f, fallsGently: true);
        hiss.AddTo(left, right, ref Chance, Settings.Rush * MathF.Pow(Strength, 0.8f) * (0.6f + (0.4f * breath.Value)) * 0.06f, Settings.Width);
        AddCrackles(depth);
        crackles.AddTo(left, right, ref Chance);
    }

    private void AddCrackles(float depth)
    {
        float amount = 0.15f + (0.85f * Strength);
        clock.BeginBlock(Settings.Grains * amount * 0.6f);

        while (clock.TryNext(ref Chance, out int sample))
        {
            int inGroup = Chance.IsLikely(0.3f) ? 2 + (int)(Chance.Next() * 4f) : 1;
            float pan = FindPan();

            for (int index = 0; index < inGroup; index++)
            {
                AddCrackle(sample, pan);
                sample += (int)(Chance.Between(0.006f, 0.06f) * SamplesPerSecond);
            }
        }

        // Now and then a piece of wood bursts.
        popClock.BeginBlock(Settings.Grains * amount * 0.05f);

        while (popClock.TryNext(ref Chance, out int sample))
        {
            float pan = FindPan();
            float loudness = Chance.Between(0.2f, 0.5f);
            crackles.AddRing(Chance.Tone(260f, 700f) * depth, 0.03f, loudness, pan, sample, attackSeconds: 0.0004f);
            crackles.AddBurst(Chance.Tone(1100f, 2600f), 0.7f, 0.02f, loudness, pan, sample);
        }
    }

    private void AddCrackle(int wait, float pan)
    {
        float loudness = 0.5f * Chance.Softness();
        crackles.AddBurst(Chance.Tone(1500f, 7500f), 1f, Chance.Between(0.002f, 0.009f), loudness, pan, wait, attackSeconds: 0.0001f);

        if (Chance.IsLikely(0.4f))
        {
            crackles.AddRing(Chance.Tone(900f, 2600f), 0.007f, loudness * 0.6f, pan, wait);
        }
    }
}
