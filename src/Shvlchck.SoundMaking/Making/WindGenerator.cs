// 261229_code
// 261229_documentation
using Shvlchck.Effects;

namespace Shvlchck.SoundMaking;

/// <summary>Wind: deep rushing that gets higher in a gust, a howl, and the leaves or the grass that move in it.</summary>
internal sealed class WindGenerator : SoundGenerator
{
    private const int MostRustles = 40;
    private readonly GrainCloud rustles = new(MostRustles);
    private readonly NoiseTone[] howls = new NoiseTone[3];
    private readonly Wander[] howlHeights = new Wander[3];
    private readonly Wander[] howlAmounts = new Wander[3];
    private NoiseLayer rumble;
    private NoiseLayer air;
    private NoiseLayer leaves;
    private EventClock clock;
    private Wander slowGust;
    private Wander quickGust;
    private Wander flutter;

    protected override float KindLoudness => 0.8f;

    protected override float Prepare(ref Chance chance)
    {
        rustles.Clear();
        rumble.Clear();
        air.Clear();
        leaves.Clear();
        clock = new EventClock(ref chance);
        slowGust = new Wander(ref chance);
        quickGust = new Wander(ref chance);
        flutter = new Wander(ref chance);

        for (int index = 0; index < howls.Length; index++)
        {
            howls[index].Clear();
            howlHeights[index] = new Wander(ref chance);
            howlAmounts[index] = new Wander(ref chance);
        }

        return 0f;
    }

    protected override void Make(Span<float> left, Span<float> right)
    {
        slowGust.MoveOn(ref Chance, seconds: 3.2f);
        quickGust.MoveOn(ref Chance, seconds: 0.5f);
        float lull = Settings.Gusts * ((0.75f * slowGust.Value) + (0.25f * quickGust.Value));
        float force = Strength * (1f - (0.85f * lull));
        float depth = MathF.Pow(Settings.Size, -0.5f);
        float loudness = MathF.Pow(force, 1.4f);

        rumble.SetBand(35f, (110f + (260f * force)) * depth, fallsGently: true);
        rumble.AddTo(left, right, ref Chance, loudness * 0.34f, Settings.Width * 0.5f);
        air.SetBand((120f + (160f * force)) * depth, (420f + (1500f * force)) * depth);
        air.AddTo(left, right, ref Chance, loudness * 0.24f, Settings.Width);
        AddHowl(left, right, force, depth);

        if (Settings.Ground is SoundGround ground)
        {
            AddRustling(left, right, force, ground);
        }
    }

    /// <summary>Wind howls at edges and in gaps. The stronger it is, the higher, and each of the places has a height of its own.</summary>
    private void AddHowl(Span<float> left, Span<float> right, float force, float depth)
    {
        for (int index = 0; index < howls.Length; index++)
        {
            howlHeights[index].MoveOn(ref Chance, seconds: 1.7f + index);
            howlAmounts[index].MoveOn(ref Chance, seconds: 2.3f + (0.7f * index));
            float place = 1f + (0.47f * index);
            float hertz = Settings.Pitch * depth * place * (0.6f + (0.55f * force) + (0.22f * howlHeights[index].Value));
            howls[index].SetTone(hertz, 9f + (16f * Settings.Tone));
            float amount = Settings.Tone * MathF.Pow(force, 1.8f) * howlAmounts[index].Value * howlAmounts[index].Value;
            howls[index].AddTo(left, right, ref Chance, amount * 0.42f / place, (index - 1) * 0.6f * Settings.Width);
        }
    }

    /// <summary>Many leaves together rush between about 500 and 10,000 hertz, and a few near ones are heard alone.</summary>
    private void AddRustling(Span<float> left, Span<float> right, float force, SoundGround ground)
    {
        bool isGrass = ground == SoundGround.Grass;
        flutter.MoveOn(ref Chance, seconds: 0.09f);
        float amount = MathF.Pow(force, 1.5f) * (0.6f + (0.4f * flutter.Value));
        float height = MathF.Pow(Settings.Size, -0.3f);

        if (isGrass)
        {
            leaves.SetBand(1800f * height, 6500f * height, fallsGently: true);
        }
        else
        {
            leaves.SetBand(900f * height, 4200f * height, fallsGently: true);
        }

        leaves.AddTo(left, right, ref Chance, amount * (isGrass ? 0.14f : 0.26f), Settings.Width);
        clock.BeginBlock((isGrass ? 50f : 90f) * force * force);

        while (clock.TryNext(ref Chance, out int sample))
        {
            float hertz = isGrass ? Chance.Tone(3000f, 8000f) : Chance.Tone(1500f, 6500f);
            float seconds = Chance.Between(0.015f, 0.06f);
            rustles.AddBurst(hertz * height, 1.1f, seconds, 0.16f * Chance.Softness(), FindPan(), sample, attackSeconds: 0.004f);
        }

        rustles.AddTo(left, right, ref Chance);
    }
}
