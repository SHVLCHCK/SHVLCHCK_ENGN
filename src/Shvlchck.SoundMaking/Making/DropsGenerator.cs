// 261229_code
// 261229_documentation
namespace Shvlchck.SoundMaking;

/// <summary>Single drops that fall into water, such as from a tap or in a cave.</summary>
internal sealed class DropsGenerator : SoundGenerator
{
    private const int MostBubbles = 32;
    private readonly GrainCloud bubbles = new(MostBubbles);
    private EventClock clock;
    private float untilNext;

    protected override float KindLoudness => 1f;

    protected override float Prepare(ref Chance chance)
    {
        bubbles.Clear();
        clock = new EventClock(ref chance);
        untilNext = 0.05f;
        return 0f;
    }

    protected override void Make(Span<float> left, Span<float> right)
    {
        // 'Gusts' of 0 is a tap that drips evenly, and 1 leaves every drop to chance.
        float perSecond = Settings.Grains * (0.25f + (1.25f * Strength));
        float byChance = Settings.Gusts;
        clock.BeginBlock(perSecond * byChance);

        while (clock.TryNext(ref Chance, out int sample))
        {
            AddDrop(sample);
        }

        untilNext -= BlockSeconds * perSecond * (1f - byChance);

        if (untilNext <= 0f)
        {
            AddDrop(wait: 0);
            untilNext += Chance.Between(0.97f, 1.03f);
        }

        bubbles.AddTo(left, right, ref Chance);
    }

    private void AddDrop(int wait)
    {
        float loudness = (0.25f + (0.35f * Strength)) * Chance.Between(0.35f, 1f);
        float hertz = Settings.Pitch * MathF.Pow(Settings.Size, -0.7f) * FromHalfTones(Chance.Between(-5f, 7f));
        float pan = FindPan();
        bubbles.AddBurst(MathF.Min(hertz * 5f, 7000f), 0.9f, 0.006f, loudness * 0.12f, pan, wait);

        // The drop itself closes over a bubble a moment later. Small drops that jump up make some more.
        int later = wait + (int)(Chance.Between(0.012f, 0.03f) * SamplesPerSecond);
        bubbles.AddRing(hertz, 0.11f, loudness, pan, later, rise: Chance.Between(3f, 7f), attackSeconds: 0.0015f);

        if (Chance.IsLikely(0.7f))
        {
            later += (int)(Chance.Between(0.05f, 0.13f) * SamplesPerSecond);
            float secondHertz = hertz * Chance.Between(1.25f, 1.9f);
            bubbles.AddRing(secondHertz, 0.06f, loudness * Chance.Between(0.2f, 0.45f), pan, later, rise: Chance.Between(3f, 9f), attackSeconds: 0.001f);
        }
    }
}
