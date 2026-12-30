// 261229_code
// 261229_documentation
namespace Shvlchck.SoundMaking;

/// <summary>A few notes one after another, as on small bars of metal or wood.</summary>
internal sealed class RewardGenerator : SoundGenerator
{
    private const int MostTones = 96;
    private readonly GrainCloud tones = new(MostTones);
    private EventClock clock;
    private float height;
    private float lastNoteAt;

    protected override float KindLoudness => 0.95f;

    protected override float Prepare(ref Chance chance)
    {
        tones.Clear();
        clock = new EventClock(ref chance);
        height = MathF.Pow(Settings.Size, -0.5f) * FromHalfTones(Variation * 0.3f);
        float[] steps = Settings.Notes;
        float seconds = Settings.Seconds;

        // The last note rings for as long as all of them took to come.
        float beat = steps.Length > 1 ? seconds * 0.5f / (steps.Length - 1) : 0f;
        lastNoteAt = beat * (steps.Length - 1);
        float force = 0.4f + (0.6f * Strength);

        for (int index = 0; index < steps.Length; index++)
        {
            bool isLast = index == steps.Length - 1;
            float start = (beat * index) + (index > 0 && !isLast ? beat * 0.06f * chance.Signed() * Settings.Variety * 2f : 0f);
            float length = isLast ? seconds - lastNoteAt : MathF.Min(seconds - start, MathF.Max(beat * 3.5f, 0.12f));
            float loudness = 0.36f * force * (isLast ? 1f : chance.Between(1f - (0.35f * Settings.Variety), 1f) * 0.85f);
            float pan = chance.Signed() * Settings.Width * 0.6f;
            AddNote(ref chance, Settings.Pitch * height * FromHalfTones(steps[index]), length, loudness, pan, (int)(start * SamplesPerSecond));
        }

        return seconds;
    }

    protected override void Make(Span<float> left, Span<float> right)
    {
        float since = Time - lastNoteAt;
        float amount = since > 0f ? 1f - FindProgress(Settings.Seconds) : 0f;
        clock.BeginBlock(Settings.Grains * amount * 2f);

        while (clock.TryNext(ref Chance, out int sample))
        {
            float hertz = Settings.Pitch * height * FromHalfTones(Settings.Notes[(int)(Chance.Next() * Settings.Notes.Length)] + 24f);
            tones.AddRing(MathF.Min(hertz, 9000f), Chance.Between(0.1f, 0.3f), 0.09f * (0.3f + Chance.Softness()), FindPan(), sample);
        }

        tones.AddTo(left, right, ref Chance);
    }

    private void AddNote(ref Chance chance, float hertz, float seconds, float loudness, float pan, int wait)
    {
        // 'Tone' decides whether the bar is of soft wood or of bright metal.
        float brightness = Settings.Tone * (0.7f + (0.6f * Strength));
        tones.AddRing(hertz, seconds, loudness * 0.75f, pan, wait, attackSeconds: 0.0015f);
        tones.AddRing(hertz * 2f, seconds * 0.55f, loudness * 0.34f * brightness, pan, wait, attackSeconds: 0.001f);
        tones.AddRing(hertz * 3.98f, seconds * 0.22f, loudness * 0.3f * brightness, pan, wait);
        tones.AddRing(hertz * 6.2f, seconds * 0.1f, loudness * 0.16f * brightness * brightness, pan, wait);
        tones.AddBurst(MathF.Min(hertz * 5f, 8000f), 0.8f, 0.006f, loudness * 0.18f * chance.Between(0.6f, 1f), pan, wait);
    }
}
