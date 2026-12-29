// 261229_code
// 261229_documentation
namespace Shvlchck.SoundMaking;

/// <summary>A spell: soft notes that flow into each other, air that moves, and sparkles that fit to the notes.</summary>
internal sealed class MagicGenerator : SoundGenerator
{
    private const int MostNotes = 96;
    private const float NotesShare = 0.45f;
    private readonly GrainCloud notes = new(MostNotes);
    private NoiseTone air;
    private NoiseLayer breath;
    private EventClock clock;
    private Wander shimmer;
    private float height;

    protected override float KindLoudness => 0.95f;

    protected override float Prepare(ref Chance chance)
    {
        notes.Clear();
        air.Clear();
        breath.Clear();
        clock = new EventClock(ref chance);
        shimmer = new Wander(ref chance);

        // Only a little, because a spell that is out of tune with the music hurts.
        height = MathF.Pow(Settings.Size, -0.5f) * FromHalfTones(Variation * 0.4f);
        float seconds = Settings.Seconds;
        float rise = (FromHalfTones(Settings.Rise) - 1f) / seconds;
        float[] steps = Settings.Notes;
        float loudness = 0.3f * MathF.Pow(steps.Length, -0.35f) * (0.35f + (0.65f * Strength)) * Settings.Tone * 2f;

        for (int index = 0; index < steps.Length; index++)
        {
            float start = seconds * NotesShare * index / steps.Length * chance.Between(1f - (0.1f * Settings.Variety), 1f);
            float length = (seconds - start) * 1.05f;
            float hertz = Settings.Pitch * height * FromHalfTones(steps[index]);
            float pan = chance.Signed() * Settings.Width * 0.7f;
            AddNote(ref chance, hertz, length, loudness, pan, (int)(start * SamplesPerSecond), rise);
        }

        return seconds;
    }

    protected override void Make(Span<float> left, Span<float> right)
    {
        shimmer.MoveOn(ref Chance, seconds: 0.12f);
        float progress = FindProgress(Settings.Seconds);
        float force = 0.35f + (0.65f * Strength);
        float swell = MathF.Sin(MathF.PI * MathF.Pow(progress, 0.6f));
        float bend = FromHalfTones(Settings.Rise * progress);

        air.SetTone(Settings.Pitch * height * bend * (2f + (2f * progress)), 5f);
        air.AddTo(left, right, ref Chance, Settings.Rush * 0.13f * swell * force, pan: (shimmer.Value - 0.5f) * Settings.Width);
        breath.SetBand(Settings.Pitch * height * 3f, 9500f, fallsGently: true);
        breath.AddTo(left, right, ref Chance, Settings.Rush * 0.055f * swell * swell * force * (0.5f + (0.5f * shimmer.Value)), Settings.Width);
        clock.BeginBlock(Settings.Grains * MathF.Min(1f, progress * 6f) * (1f - progress) * 1.6f);

        while (clock.TryNext(ref Chance, out int sample))
        {
            AddSparkle(sample, force, bend);
        }

        notes.AddTo(left, right, ref Chance);
    }

    /// <summary>Two tones that are almost the same float against each other, which makes a note shine.</summary>
    private void AddNote(ref Chance chance, float hertz, float seconds, float loudness, float pan, int wait, float rise)
    {
        float attack = chance.Between(0.02f, 0.06f);
        notes.AddRing(hertz, seconds, loudness * 0.6f, pan, wait, rise, attack);
        notes.AddRing(hertz * 1.004f, seconds * 0.9f, loudness * 0.5f, -pan, wait, rise, attack);
        notes.AddRing(hertz * 2.003f, seconds * 0.6f, loudness * 0.22f, pan, wait, rise, attack);
        notes.AddRing(hertz * 3.01f, seconds * 0.35f, loudness * 0.1f, -pan, wait, rise, attack * 0.5f);
    }

    private void AddSparkle(int wait, float force, float bend)
    {
        float[] steps = Settings.Notes;
        float step = steps[(int)(Chance.Next() * steps.Length)];
        float hertz = Settings.Pitch * height * bend * FromHalfTones(step + (Chance.IsLikely(0.5f) ? 24f : 36f));

        while (hertz > 9000f)
        {
            hertz *= 0.5f;
        }

        notes.AddRing(hertz, Chance.Between(0.12f, 0.45f), 0.085f * force * (0.3f + Chance.Softness()), FindPan(), wait, attackSeconds: 0.002f);
    }
}
