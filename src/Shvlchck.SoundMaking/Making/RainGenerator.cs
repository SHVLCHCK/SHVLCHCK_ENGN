// 261229_code
// 261229_documentation
using Shvlchck.Effects;

namespace Shvlchck.SoundMaking;

/// <summary>Rain. Drops that are near are heard one by one, and the many farther ones as rushing.</summary>
internal sealed class RainGenerator : SoundGenerator
{
    private const int MostDrops = 72;
    private readonly GrainCloud drops = new(MostDrops);
    private NoiseLayer rush;
    private NoiseLayer deepRush;
    private EventClock clock;
    private Wander gust;
    private Wander slowGust;

    protected override float KindLoudness => 0.95f;

    protected override float Prepare(ref Chance chance)
    {
        drops.Clear();
        rush.Clear();
        deepRush.Clear();
        clock = new EventClock(ref chance);
        gust = new Wander(ref chance);
        slowGust = new Wander(ref chance);
        return 0f;
    }

    protected override void Make(Span<float> left, Span<float> right)
    {
        gust.MoveOn(ref Chance, seconds: 1.3f);
        slowGust.MoveOn(ref Chance, seconds: 5f);
        float lull = Settings.Gusts * ((0.4f * gust.Value) + (0.6f * slowGust.Value));
        float strength = Strength * (1f - (0.75f * lull));
        clock.BeginBlock(Settings.Grains * MathF.Pow(strength, 1.8f));

        while (clock.TryNext(ref Chance, out int sample))
        {
            AddDrop(sample, 0.3f + (0.2f * strength));
        }

        drops.AddTo(left, right, ref Chance);
        (float low, float high, float loudness) = FindRush();
        float depth = MathF.Pow(Settings.Size, -0.4f);
        rush.SetBand(low * depth, high * MathF.Min(1f, depth) * (0.75f + (0.25f * strength)), fallsGently: true);
        float amount = Settings.Rush * MathF.Pow(strength, 1.5f) * loudness;
        rush.AddTo(left, right, ref Chance, amount * 0.42f, Settings.Width);

        // A downpour also has a deep part, from all that hits the ground far away.
        deepRush.SetBand(120f * depth, 700f * depth, fallsGently: true);
        deepRush.AddTo(left, right, ref Chance, amount * strength * 0.16f, Settings.Width);
    }

    /// <summary>Gives the tones of the many drops together, and how loud they are.</summary>
    private (float Low, float High, float Loudness) FindRush()
    {
        return Settings.Ground switch
        {
            SoundGround.Leaves => (900f, 5200f, 0.9f),
            SoundGround.Grass => (1700f, 7000f, 0.65f),
            SoundGround.Stone => (800f, 8500f, 1f),
            SoundGround.Wood => (250f, 2400f, 0.9f),
            SoundGround.Metal => (900f, 5500f, 1.1f),
            SoundGround.Cloth => (180f, 1700f, 1f),
            SoundGround.Water => (1300f, 9500f, 0.9f),
            _ => (600f, 5200f, 0.9f),
        };
    }

    private void AddDrop(int wait, float loudness)
    {
        float height = MathF.Pow(Settings.Size, -0.6f);
        float dropLoudness = loudness * Chance.Softness();
        float pan = FindPan();

        switch (Settings.Ground)
        {
            case SoundGround.Leaves:
                drops.AddBurst(Chance.Tone(1500f, 5500f) * height, 1.2f, Chance.Between(0.008f, 0.022f), dropLoudness, pan, wait);
                drops.AddRing(Chance.Tone(260f, 700f) * height, 0.018f, dropLoudness * 0.35f, pan, wait);
                break;
            case SoundGround.Grass:
                drops.AddBurst(Chance.Tone(2200f, 6500f) * height, 0.8f, Chance.Between(0.006f, 0.014f), dropLoudness * 0.6f, pan, wait, 0.001f);
                break;
            case SoundGround.Stone:
                drops.AddBurst(Chance.Tone(2500f, 8000f) * height, 1.3f, Chance.Between(0.004f, 0.01f), dropLoudness, pan, wait);
                AddBubble(2500f, 6500f, share: 0.25f, dropLoudness * 0.4f);
                break;
            case SoundGround.Wood:
                drops.AddRing(Chance.Tone(320f, 1000f) * height, Chance.Between(0.02f, 0.045f), dropLoudness, pan, wait);
                drops.AddBurst(Chance.Tone(1200f, 2800f) * height, 1.2f, 0.005f, dropLoudness * 0.7f, pan, wait);
                break;
            case SoundGround.Metal:
                float metalTone = Chance.Tone(750f, 2300f) * height;
                float ringSeconds = Chance.Between(0.05f, 0.16f);
                drops.AddRing(metalTone, ringSeconds, dropLoudness * 0.5f, pan, wait);
                drops.AddRing(metalTone * Chance.Between(2.3f, 2.9f), ringSeconds * 0.6f, dropLoudness * 0.3f, pan, wait);
                drops.AddBurst(Chance.Tone(3000f, 7000f) * height, 1f, 0.004f, dropLoudness * 0.8f, pan, wait);
                break;
            case SoundGround.Cloth:
                drops.AddRing(Chance.Tone(130f, 300f) * height, Chance.Between(0.03f, 0.06f), dropLoudness, pan, wait);
                drops.AddBurst(Chance.Tone(700f, 2000f) * height, 0.8f, 0.01f, dropLoudness * 0.8f, pan, wait);
                break;
            case SoundGround.Water:
                drops.AddBurst(Chance.Tone(3500f, 8000f) * height, 1f, 0.004f, dropLoudness * 0.35f, pan, wait);
                AddBubble(1100f, 5000f, share: 0.8f, dropLoudness * 0.8f);
                break;
            default:
                drops.AddBurst(Chance.Tone(900f, 3800f) * height, 0.9f, Chance.Between(0.006f, 0.014f), dropLoudness * 0.9f, pan, wait);
                break;
        }

        void AddBubble(float lowest, float highest, float share, float bubbleLoudness)
        {
            if (Chance.IsLikely(share))
            {
                float hertz = Chance.Tone(lowest, highest) * height;
                Bubble.AddTo(drops, ref Chance, hertz, bubbleLoudness, pan, wait + (int)(0.004f * SamplesPerSecond));
            }
        }
    }
}
