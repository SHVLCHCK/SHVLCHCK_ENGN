// 261229_code
// 261229_documentation
namespace Shvlchck.SoundMaking;

/// <summary>Water that runs. A trickle is a few clear bubbles, and rapids are thousands of them, which become rushing.</summary>
internal sealed class StreamGenerator : SoundGenerator
{
    private const int MostBubbles = 72;
    private readonly GrainCloud bubbles = new(MostBubbles);
    private NoiseLayer rush;
    private NoiseLayer hiss;
    private NoiseLayer rumble;
    private EventClock clock;
    private Wander swirl;
    private Wander slowSwirl;

    protected override float KindLoudness => 1.1f;

    protected override float Prepare(ref Chance chance)
    {
        bubbles.Clear();
        rush.Clear();
        hiss.Clear();
        rumble.Clear();
        clock = new EventClock(ref chance);
        swirl = new Wander(ref chance);
        slowSwirl = new Wander(ref chance);
        return 0f;
    }

    protected override void Make(Span<float> left, Span<float> right)
    {
        swirl.MoveOn(ref Chance, seconds: 0.35f);
        slowSwirl.MoveOn(ref Chance, seconds: 2.5f);
        float calm = Settings.Gusts * ((0.5f * swirl.Value) + (0.5f * slowSwirl.Value));
        float strength = Strength * (1f - (0.6f * calm));
        float depth = MathF.Pow(Settings.Size, -0.6f);
        clock.BeginBlock(Settings.Grains * (0.06f + (0.94f * strength)) * MathF.Min(1f, strength * 12f));

        while (clock.TryNext(ref Chance, out int sample))
        {
            // The more water there is, the larger are its largest bubbles.
            float hertz = Chance.Tone(750f - (450f * strength), 3400f) * depth;
            float loudness = (0.16f + (0.14f * strength)) * Chance.Softness() * MathF.Pow(1000f / hertz, 0.35f);
            Bubble.AddTo(bubbles, ref Chance, hertz, loudness, FindPan(), sample);
        }

        bubbles.AddTo(left, right, ref Chance);
        float amount = 0.75f * Settings.Rush * MathF.Pow(strength, 1.3f);
        rush.SetBand(260f * depth, (900f + (1300f * strength)) * depth, fallsGently: true);
        rush.AddTo(left, right, ref Chance, amount * 0.32f * (0.85f + (0.15f * swirl.Value)), Settings.Width);
        hiss.SetBand(2200f * depth, 7000f, fallsGently: true);
        hiss.AddTo(left, right, ref Chance, amount * strength * 0.12f, Settings.Width);
        rumble.SetBand(50f, 190f * depth, fallsGently: true);
        rumble.AddTo(left, right, ref Chance, amount * strength * strength * 0.3f, Settings.Width * 0.5f);
    }
}
