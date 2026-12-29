// 261229_code
// 261229_documentation
using Shvlchck.Effects;

namespace Shvlchck.SoundMaking;

/// <summary>How a material sounds when a foot or a thing hits it.</summary>
/// <param name="Hertz">The lowest tone in which it rings, for something of the usual size.</param>
/// <param name="RingSeconds">How long that tone rings.</param>
/// <param name="RingLoudness">How loud its tones are.</param>
/// <param name="ThumpHertz">The dull tone of the push into it.</param>
/// <param name="ThumpLoudness">How loud that is.</param>
/// <param name="ClickHertz">The tones of the first moment.</param>
/// <param name="ClickLoudness">How loud that is.</param>
/// <param name="CrumbLow">The lowest tones of its crumbs, such as grains of sand or leaves.</param>
/// <param name="CrumbHigh">The highest tones of its crumbs.</param>
/// <param name="CrumbSeconds">How long each crumb is heard.</param>
/// <param name="CrumbLoudness">How loud the crumbs are.</param>
/// <param name="RushLoudness">How loud the many crumbs are that nobody hears one by one.</param>
internal readonly record struct GroundSound(
    float Hertz,
    float RingSeconds,
    float RingLoudness,
    float ThumpHertz,
    float ThumpLoudness,
    float ClickHertz,
    float ClickLoudness,
    float CrumbLow,
    float CrumbHigh,
    float CrumbSeconds,
    float CrumbLoudness,
    float RushLoudness)
{
    /// <summary>Things ring in several tones at once. These are how much higher each one is than the lowest, and what makes metal sound like metal.</summary>
    private static readonly float[] metalTones = [1f, 1.58f, 2.24f, 2.92f, 4.07f, 5.41f, 7.13f, 9.36f, 12.2f, 15.7f];
    private static readonly float[] glassTones = [1f, 1.86f, 2.71f, 4.13f, 5.6f];
    private static readonly float[] woodTones = [1f, 2.06f, 3.42f, 5.13f];
    private static readonly float[] stoneTones = [1f, 1.71f, 2.63f];

    public static GroundSound Get(SoundGround ground)
    {
        return ground switch
        {
            SoundGround.Leaves => new(0f, 0f, 0f, 95f, 0.16f, 2600f, 0.1f, 1300f, 6800f, 0.02f, 0.34f, 0.09f),
            SoundGround.Grass => new(0f, 0f, 0f, 90f, 0.2f, 1800f, 0.06f, 1500f, 5200f, 0.022f, 0.12f, 0.07f),
            SoundGround.Stone => new(1150f, 0.045f, 0.5f, 120f, 0.24f, 3200f, 0.7f, 2500f, 7000f, 0.006f, 0.08f, 0.012f),
            SoundGround.Wood => new(185f, 0.13f, 0.5f, 85f, 0.4f, 1700f, 0.26f, 900f, 2600f, 0.01f, 0.05f, 0f),
            SoundGround.Metal => new(390f, 0.55f, 0.2f, 105f, 0.24f, 3600f, 0.34f, 2500f, 6500f, 0.012f, 0.05f, 0f),
            SoundGround.Cloth => new(0f, 0f, 0f, 125f, 0.6f, 750f, 0.35f, 500f, 1800f, 0.03f, 0.08f, 0.06f),
            SoundGround.Water => new(0f, 0f, 0f, 100f, 0.2f, 1500f, 0.3f, 450f, 2600f, 0.03f, 0.26f, 0.2f),
            SoundGround.Gravel => new(0f, 0f, 0f, 100f, 0.18f, 2300f, 0.2f, 1500f, 6000f, 0.013f, 0.4f, 0.04f),
            SoundGround.Sand => new(0f, 0f, 0f, 85f, 0.24f, 2200f, 0.05f, 2600f, 8200f, 0.006f, 0.1f, 0.09f),
            SoundGround.Mud => new(0f, 0f, 0f, 75f, 0.38f, 420f, 0.2f, 170f, 620f, 0.05f, 0.28f, 0.03f),
            SoundGround.Snow => new(0f, 0f, 0f, 100f, 0.22f, 1100f, 0.08f, 750f, 2900f, 0.012f, 0.3f, 0.05f),
            _ => new(1900f, 0.4f, 0.34f, 140f, 0.08f, 5200f, 0.4f, 2600f, 8500f, 0.07f, 0.22f, 0f),
        };
    }

    /// <summary>Adds the push, the click and the ringing of one hit. The crumbs come from somewhere else, because they take longer.</summary>
    /// <param name="grains">Gets them.</param>
    /// <param name="chance">Makes each hit a little different.</param>
    /// <param name="ground">The material.</param>
    /// <param name="height">How much higher than usual it sounds.</param>
    /// <param name="ring">How much longer than usual it rings.</param>
    /// <param name="loudness">How hard it is hit.</param>
    /// <param name="pan">From -1 for left to 1 for right.</param>
    /// <param name="wait">After how many samples it happens.</param>
    public void Strike(
        GrainCloud grains, ref Chance chance, SoundGround ground, float height, float ring, float loudness, float pan, int wait)
    {
        // Something that is hit harder also gets brighter.
        float brightness = 0.6f + (0.5f * loudness);
        float deep = MathF.Sqrt(height);
        grains.AddRing(ThumpHertz * deep, 0.09f / deep, ThumpLoudness * loudness, pan, wait, rise: -2.5f, attackSeconds: 0.002f);
        grains.AddBurst(ClickHertz * brightness * height, 0.7f, 0.012f, ClickLoudness * loudness, pan, wait, attackSeconds: 0.0002f);

        if (RingLoudness == 0f)
        {
            return;
        }

        float[] tones = ground switch
        {
            SoundGround.Metal => metalTones,
            SoundGround.Wood => woodTones,
            SoundGround.Stone => stoneTones,
            _ => glassTones,
        };

        for (int index = 0; index < tones.Length; index++)
        {
            // Where it is hit decides how loud each of its tones is.
            float share = chance.Between(0.35f, 1f) / (1f + (index * (1.2f - brightness)));
            float hertz = Hertz * height * tones[index] * chance.Between(0.985f, 1.015f);
            float seconds = RingSeconds * ring / (1f + (HighToneLoss(ground) * index));
            grains.AddRing(hertz, seconds, RingLoudness * loudness * share, pan, wait);

            if (ground == SoundGround.Metal)
            {
                // No sheet or pipe is quite even, so each tone has a second one close to it, and both together shimmer.
                grains.AddRing(hertz * chance.Between(1.003f, 1.009f), seconds, RingLoudness * loudness * share * 0.6f, pan, wait);
            }
        }
    }

    /// <summary>In wood and stone, high tones die away much sooner than low ones. In metal and glass, they ring almost as long.</summary>
    private static float HighToneLoss(SoundGround ground)
    {
        return ground is SoundGround.Metal or SoundGround.Glass ? 0.18f : 0.5f;
    }

    /// <summary>Adds one crumb.</summary>
    public void AddCrumb(GrainCloud grains, ref Chance chance, SoundGround ground, float height, float loudness, float pan, int wait)
    {
        float hertz = chance.Tone(CrumbLow, CrumbHigh) * height;
        float crumbLoudness = CrumbLoudness * loudness * chance.Softness();

        switch (ground)
        {
            case SoundGround.Mud:
                grains.AddRing(hertz, CrumbSeconds * chance.Between(0.6f, 1.6f), crumbLoudness * 1.6f, pan, wait, rise: 6f, attackSeconds: 0.002f);
                break;
            case SoundGround.Water:
                Bubble.AddTo(grains, ref chance, hertz, crumbLoudness * 1.6f, pan, wait);
                break;
            case SoundGround.Glass:
                grains.AddRing(hertz, CrumbSeconds * chance.Between(0.6f, 2f), crumbLoudness, pan, wait);
                break;
            default:
                float sharpness = ground is SoundGround.Gravel or SoundGround.Snow ? 2.2f : 1.1f;
                grains.AddBurst(hertz, sharpness, CrumbSeconds * chance.Between(0.5f, 1.8f), crumbLoudness, pan, wait);
                break;
        }
    }
}
