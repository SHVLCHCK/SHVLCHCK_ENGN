// 261229_code
// 261229_documentation
using Shvlchck.Audio;

namespace Shvlchck.SoundMaking;

/// <summary>
/// Thunder. A lightning is a crooked line, several kilometers long, and all of it bangs at the same moment. Its near end is heard first
/// and its far end last, and that is why thunder rolls.
/// </summary>
/// <remarks>Each place along the line sends one wave that jumps up, falls evenly and jumps back, as every strong bang does.</remarks>
internal sealed class ThunderGenerator : SoundGenerator
{
    private const int Places = 110;
    private const float SpeedOfSound = 343f;
    private readonly Bang[] bangs = new Bang[Places];
    private readonly float[] left = new float[BlockLength];
    private readonly float[] right = new float[BlockLength];
    private NoiseLayer tearing;
    private NoiseLayer rolling;
    private NoiseLayer grumble;
    private Wander roll;
    private ToneFilter dullLeft;
    private ToneFilter dullRight;
    private float highest;
    private float nearness;
    private float tearingAmount;
    private float rollingAmount;
    private float rollSeconds;

    protected override float KindLoudness => 1f;

    protected override float Prepare(ref Chance chance)
    {
        tearing.Clear();
        rolling.Clear();
        grumble.Clear();
        roll = new Wander(ref chance);
        tearingAmount = 0f;
        rollingAmount = 0f;
        nearness = 1f / (1f + (Distance / 700f));

        // On its way through the air, a sound loses its high tones first.
        highest = Math.Clamp(9000f / (1f + (Distance / 260f)) * FromHalfTones(Variation * 3f), 90f, 9000f);
        dullLeft = default;
        dullRight = default;
        dullLeft.Set(highest, ToneFilter.Even);
        dullRight.Set(highest, ToneFilter.Even);
        float usualSeconds = PlaceBangs(ref chance);
        rollSeconds = 0.9f + (1.1f * MathF.Min(1f, Distance / 5000f));
        float stretch = Settings.Seconds > 0f ? MathF.Max(0.1f, Settings.Seconds - (2f * rollSeconds)) / usualSeconds : 1f;
        int lastStart = 0;

        for (int index = 0; index < bangs.Length; index++)
        {
            bangs[index].Start = (int)(bangs[index].Start * stretch);
            lastStart = Math.Max(lastStart, bangs[index].Start);
        }

        return Settings.Seconds > 0f ? Settings.Seconds : ((float)lastStart / SamplesPerSecond) + (3.2f * rollSeconds);
    }

    protected override void Make(Span<float> outputLeft, Span<float> outputRight)
    {
        left.AsSpan().Clear();
        right.AsSpan().Clear();
        long now = (long)(Time * SamplesPerSecond + 0.5f);
        float arriving = 0f;

        for (int index = 0; index < bangs.Length; index++)
        {
            arriving += AddBang(bangs[index], now);
        }

        // Near by, the air tears loudly. From hills and clouds the bangs come back again and again, until they are one long roll.
        float force = 0.35f + (0.65f * Strength);
        roll.MoveOn(ref Chance, seconds: 0.28f);

        // The roll comes in heavy blows with hardly anything between them.
        float blows = 0.12f + (1.15f * roll.Value * roll.Value);
        tearingAmount += (MathF.Min(1f, arriving) - tearingAmount) * (arriving > tearingAmount ? 0.35f : BlockSeconds / 0.05f);
        rollingAmount += (MathF.Min(1f, arriving * 3f) - rollingAmount) * (arriving * 3f > rollingAmount ? BlockSeconds / 0.09f : BlockSeconds / (rollSeconds * 0.55f));
        tearing.SetBand(MathF.Min(700f, highest * 0.4f), highest);
        tearing.AddTo(left, right, ref Chance, tearingAmount * nearness * force * 0.4f, Settings.Width);
        float depth = MathF.Pow(Settings.Size, -0.5f);
        rolling.SetBand(32f, MathF.Min(95f * depth, highest), fallsGently: true);
        rolling.AddTo(left, right, ref Chance, rollingAmount * force * blows * 0.5f, Settings.Width * 0.6f);
        grumble.SetBand(110f * depth, MathF.Min(420f * depth, highest), fallsGently: true);
        grumble.AddTo(left, right, ref Chance, rollingAmount * force * blows * 0.19f, Settings.Width);

        for (int index = 0; index < BlockLength; index++)
        {
            outputLeft[index] += dullLeft.TakeLow(left[index]);
            outputRight[index] += dullRight.TakeLow(right[index]);
        }

        dullLeft.Settle();
        dullRight.Settle();
    }

    /// <summary>Draws a crooked line from the cloud to the ground, and finds out when and how loudly each place of it is heard.</summary>
    /// <returns>How many seconds there are between the first and the last.</returns>
    private float PlaceBangs(ref Chance chance)
    {
        float cloud = chance.Between(2200f, 4200f) * MathF.Min(1.5f, MathF.Pow(Settings.Size, 0.3f));
        float away = Distance;
        float aside = 0f;
        float nearest = float.MaxValue;
        float direction = chance.Signed();

        for (int index = 0; index < bangs.Length; index++)
        {
            // Near the ground the places are closer to each other, because only there they are heard one by one.
            float share = (float)index / (bangs.Length - 1);
            float height = cloud * share * share;
            float crookedness = 30f + (90f * share);
            away += (chance.Signed() * crookedness) + (direction * 22f * share);
            aside += chance.Signed() * crookedness;
            float far = MathF.Sqrt((away * away) + (aside * aside) + (height * height));
            nearest = MathF.Min(nearest, far);
            bangs[index] = new Bang
            {
                Far = far,
                Loudness = chance.Between(0.25f, 1f),
                Pan = Math.Clamp(aside / MathF.Max(far, 200f) * 2f, -1f, 1f) * Settings.Width,
            };
        }

        float latest = 0f;
        float usualLength = (0.008f + (0.007f * MathF.Min(1f, Distance / 3000f))) * MathF.Pow(Settings.Size, 0.5f);

        for (int index = 0; index < bangs.Length; index++)
        {
            ref Bang bang = ref bangs[index];
            float seconds = (bang.Far - nearest) / SpeedOfSound;
            latest = MathF.Max(latest, seconds);
            bang.Start = (int)((seconds + 0.004f) * SamplesPerSecond);
            bang.Length = (int)(usualLength * chance.Between(0.7f, 1.7f) * SamplesPerSecond);
            bang.Loudness *= MathF.Pow(nearest / bang.Far, 1.2f);
        }

        EvenOut();
        return MathF.Max(latest, 0.1f);
    }

    /// <summary>Where many bangs come at once, all together must not be louder than one.</summary>
    private void EvenOut()
    {
        float loudest = 0f;

        for (int index = 0; index < bangs.Length; index++)
        {
            float together = 0f;

            for (int other = 0; other < bangs.Length; other++)
            {
                if (bangs[other].Start <= bangs[index].Start && bangs[other].Start + bangs[other].Length > bangs[index].Start)
                {
                    together += bangs[other].Loudness * bangs[other].Loudness;
                }
            }

            loudest = MathF.Max(loudest, MathF.Sqrt(together));
        }

        for (int index = 0; index < bangs.Length; index++)
        {
            bangs[index].Loudness /= MathF.Max(loudest, 0.01f);
        }
    }

    /// <summary>Adds the part of one bang that is in this block.</summary>
    /// <returns>How loud it is now, or 0 when it is not heard.</returns>
    private float AddBang(in Bang bang, long now)
    {
        long place = now - bang.Start;

        if (place <= -BlockLength || place >= bang.Length)
        {
            return 0f;
        }

        float loudness = bang.Loudness * (0.35f + (0.65f * Strength)) * 0.75f;
        float leftShare = loudness * MathF.Min(1f, 1f - bang.Pan);
        float rightShare = loudness * MathF.Min(1f, 1f + bang.Pan);
        int start = (int)Math.Max(0, -place);
        int end = (int)Math.Min(BlockLength, bang.Length - place);

        for (int index = start; index < end; index++)
        {
            float sample = 1f - (2f * (place + index) / bang.Length);
            left[index] += sample * leftShare;
            right[index] += sample * rightShare;
        }

        return bang.Loudness;
    }

    private struct Bang
    {
        public float Far;
        public float Loudness;
        public float Pan;
        public int Start;
        public int Length;
    }
}
